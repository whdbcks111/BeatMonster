using System;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using NoteData = _02.Scripts.Manager.Note;
using Stage = _02.Scripts.Manager.Level;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private Label _atLabel, _sampleReadout;
        private ScrollView _choices;
        private VisualElement _sampleTabs, _sampleTrack, _sampleCursor;
        private BeatChart _sampleChart;
        private LevelEvent[] _sampleCamera;
        private Button _chosen;
        private Action _acceptSample;
        private float _sampleFrom, _sampleTo, _sampleSeconds, _sampleBeat;
        private bool _sampleRunning, _slowSample;
        private bool Sampling => _sampleChart != null;
        private string PlacementTitle() => $"{InsertAt:0.###}박에 추가";

        private void BindSample()
        {
            _choices = _root.Q<ScrollView>("SampleChoices");
            _sampleTabs = _root.Q("SampleTabs");
            _sampleReadout = Label("SampleBeat");
            _sampleTrack = _root.Q("SampleChart");
            _sampleCursor = _root.Q("SampleCursor");
            _sampleTrack.generateVisualContent += PaintSample;
            _sampleTrack.RegisterCallback<GeometryChangedEvent>(_ => SampleLabels());
            _sampleTrack.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!Sampling || e.button != 0) return;
                _sampleTrack.CapturePointer(e.pointerId);
                ScrubSample(e.localPosition.x);
            });
            _sampleTrack.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (Sampling && _sampleTrack.HasPointerCapture(e.pointerId)) ScrubSample(e.localPosition.x);
            });
            _sampleTrack.RegisterCallback<PointerUpEvent>(e =>
            {
                if (_sampleTrack.HasPointerCapture(e.pointerId)) _sampleTrack.ReleasePointer(e.pointerId);
            });
            Wire("SampleBack", EndSample);
            Wire("SamplePlay", ToggleSample, "일시정지   Space");
            Wire("SampleRate", () =>
            {
                _slowSample = !_slowSample;
                Btn("SampleRate").text = _slowSample ? "0.5x" : "1x";
            });
            Wire("SampleApply", () =>
            {
                var apply = _acceptSample;
                EndSample();
                apply?.Invoke();
            });
            WithTool(Btn("SampleBack"), Tool.Back);
            WithTool(Btn("SampleApply"), Tool.Accept, new Color32(23, 45, 61, 255));
        }

        private static string ActionName(NoteData note) => note.mechanic switch
        {
            Mechanic.Split => "갈라짐",
            Mechanic.Decoration => "장식",
            _ => note.IsHold ? "버티기" : note.IsGuard ? "방어" : "베기"
        };

        private void InputStrip(VisualElement parent, PatternBundle bundle)
        {
            var hits = bundle.notes.Where(n => n.Required).OrderBy(n => n.HitBeat).ToArray();
            if (hits.Length == 0)
            {
                Help(parent, $"연출 {bundle.cues.Count}개", "choice-detail").pickingMode = PickingMode.Ignore;
                return;
            }
            InputSymbols(parent, hits);
        }

        private void InputSymbols(VisualElement parent, NoteData[] hits, bool releaseFirst = false)
        {
            var row = Row(parent);
            row.pickingMode = PickingMode.Ignore;
            row.AddToClassList("input-strip");
            const int limit = 4;
            foreach (var note in hits.Take(limit))
            {
                var icon = note.IsHold ? SmallImage(_tools, ToolTile(Tool.Hold), Sustain) :
                    SmallImage(_symbols, Tile(note.IsGuard ? GuardIcon : CutIcon, 6), note.IsGuard ? Defend : Attack);
                icon.AddToClassList("input-picture");
                row.Add(icon);
                Help(row, releaseFirst && note == hits[0] ? "손 떼기" : ActionName(note), "choice-detail").pickingMode = PickingMode.Ignore;
            }
            if (hits.Length > limit)
                Help(row, $"+{hits.Length - limit}", "choice-detail").pickingMode = PickingMode.Ignore;
        }

        private Button AttackChoice(VisualElement parent, string name, string title, PatternBundle bundle,
            VisualElement art, Action<Button> onClick)
        {
            return Choice(parent, name, title, null, art, onClick, bundle);
        }

        private Image Thumbnail(NoteData note)
        {
            var texture = _game.TimelineImage(note, out var uv);
            return SmallImage(texture, uv, Color.white);
        }

        private Button Choice(VisualElement parent, string name, string title, string detail, VisualElement art,
            Action<Button> onClick, PatternBundle pattern = null)
        {
            Button button = null;
            button = ActionButton(parent, "", () => onClick(button), "choice-card");
            button.name = name;
            art.AddToClassList("thumbnail");
            art.pickingMode = PickingMode.Ignore;
            button.Add(art);
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("flex");
            button.Add(body);
            Help(body, title, "choice-title").pickingMode = PickingMode.Ignore;
            if (pattern != null) InputStrip(body, pattern);
            else Help(body, detail, "choice-detail").pickingMode = PickingMode.Ignore;
            return button;
        }

        private Stage SampleBase()
        {
            var data = Data.Copy();
            data.pattern.Clear();
            data.events.RemoveAll(e => e.kind != CueKind.Tempo && e.kind != CueKind.LayerMotion);
            return data;
        }

        private void SamplePage(string heading)
        {
            HideToolHint();
            _game.Pause();
            if (_modalShown) HideWindow();
            _flightDots.Clear();
            _choices.Clear();
            _choices.scrollOffset = Vector2.zero;
            _sampleTabs.Clear();
            _sampleTabs.style.display = DisplayStyle.None;
            Label("SampleHeading").text = heading;
            _toast.style.display = DisplayStyle.None;
        }

        // 미리 듣기와 달리 이 화면은 악보를 바꾸거나 음악을 탐색하지 않는다.
        private void PlaySample(Button chosen, Stage data, string title, string hint, string summary, string accept, Action apply,
            LevelEvent[] camera = null)
        {
            try
            {
                _sampleChart = _game.BeginSample(data);
                _acceptSample = apply;
                _game.BlockEditorInput = true;
                _chosen?.RemoveFromClassList("chosen");
                _chosen = chosen;
                _chosen?.AddToClassList("chosen");
                _sampleCamera = camera;
                var from = InsertAt;
                var to = from;
                if (camera != null)
                {
                    // 모든 카메라 예시를 지금 맵의 같은 구간에서 비교한다.
                    from -= .65f;
                    to += Mathf.Max(4, ShotSpan);
                }
                else
                {
                    from = _sampleChart.Launches.Length > 0 ? _sampleChart.Launches.Min(t => t.StartBeat) : InsertAt;
                    to = _sampleChart.Launches.Length > 0 ? _sampleChart.Launches.Max(t => t.Note.EndBeat) : InsertAt;
                    foreach (var cue in data.events)
                    {
                        if (cue.kind is CueKind.Tempo or CueKind.LayerMotion) continue;
                        from = Mathf.Min(from, cue.TriggerBeat);
                        to = Mathf.Max(to, cue.EndBeat);
                    }
                }
                _sampleFrom = from - .35f;
                _sampleTo = Mathf.Max(_sampleFrom + 2, to + 1.4f);
                _sampleSeconds = _sampleChart.Clock.SecondsAt(_sampleFrom);
                _sampleBeat = _sampleFrom;
                _game.SampleAt(_sampleBeat);
                Label("SampleTitle").text = title;
                Label("SampleHint").text = hint;
                Label("SampleSummary").text = summary;
                ToolCaption("SampleApply", accept);
                Btn("SampleApply").SetEnabled(apply != null);
                _root.AddToClassList("sampling");
                _viewHint.text = "미리 보기";
                _caption.text = $"{_game.BossName}   ({60 / _sampleChart.Clock.PeriodAt(from):0.##} BPM)";
                _sampleRunning = true;
                RefreshSamplePlay();
                SampleLabels();
                _sampleTrack.MarkDirtyRepaint();
                _viewDirty = true;
            }
            catch
            {
                EndSample();
                throw;
            }
        }

        private void EndSample()
        {
            if (!Sampling) return;
            _sampleChart = null;
            _acceptSample = null;
            _sampleCamera = null;
            _chosen = null;
            _flightDots.Clear();
            _choices.Clear();
            _sampleTabs.Clear();
            _root.RemoveFromClassList("sampling");
            if (_game)
            {
                _game.EndSample();
                _game.BlockEditorInput = false;
            }
            _viewDirty = _changed = true;
            _shownTempo = 0;
            _timeline.Focus();
        }

        private void RefreshSamplePlay()
        {
            var play = Btn("SamplePlay");
            play.iconImage = _sampleRunning ? _pauseIcon : _playIcon;
            play.tooltip = _sampleRunning ? "일시정지   Space" : "재생   Space";
        }

        private void ToggleSample()
        {
            _sampleRunning = !_sampleRunning;
            RefreshSamplePlay();
        }

        private const float SampleLeft = 74f;
        private float SampleWidth => Mathf.Max(1, _sampleTrack.contentRect.width - SampleLeft - 24);
        private float SampleX(float beat) => SampleLeft + SampleWidth * (beat - _sampleFrom) / (_sampleTo - _sampleFrom);

        private void ScrubSample(float x)
        {
            if (_sampleRunning) ToggleSample();
            _sampleBeat = Mathf.Lerp(_sampleFrom, _sampleTo, (x - SampleLeft) / SampleWidth);
            _sampleSeconds = _sampleChart.Clock.SecondsAt(_sampleBeat);
            _game.SampleAt(_sampleBeat);
            UpdateSample();
        }

        private void UpdateSample()
        {
            if (_sampleRunning)
            {
                _sampleSeconds += Time.unscaledDeltaTime * (_slowSample ? .5f : 1);
                if (_sampleSeconds >= _sampleChart.Clock.SecondsAt(_sampleTo))
                    _sampleSeconds = _sampleChart.Clock.SecondsAt(_sampleFrom);
                _sampleBeat = _sampleChart.Clock.BeatAt(_sampleSeconds);
                _game.SampleAt(_sampleBeat);
            }
            MoveFlightDots();
            _sampleReadout.text = $"{_sampleBeat:0.00}박";
            _sampleCursor.style.translate = new Translate(SampleX(_sampleBeat), 0);
        }

        private float SampleY(int lane) => 23 + (_sampleTrack.contentRect.height - 27) * (lane + .5f) / 3;
        private int SampleSpacing => Mathf.Max(1, Mathf.CeilToInt(51 * (_sampleTo - _sampleFrom) / SampleWidth));
        private void SampleLabels()
        {
            if (!Sampling || !(_sampleTrack.contentRect.width > 80)) return;
            _sampleTrack.Clear();
            var spacing = SampleSpacing;
            for (var beat = Mathf.CeilToInt(_sampleFrom / spacing) * spacing; beat <= _sampleTo; beat += spacing)
            {
                var label = Help(_sampleTrack, $"{beat}박", "sample-tick");
                label.pickingMode = PickingMode.Ignore;
                label.style.left = SampleX(beat);
            }
            for (var lane = 0; lane < 3; lane++)
            {
                var first = _sampleCamera != null ? "카메라" : "준비";
                var label = Help(_sampleTrack, lane == 0 ? first : lane == 1 ? "베기" : "방어", "sample-name");
                label.pickingMode = PickingMode.Ignore;
                label.style.top = SampleY(lane);
                label.style.color = lane == 0 ? Neutral : lane == 1 ? Attack : Defend;
            }
            _sampleTrack.Add(_sampleCursor);
            _sampleCursor.style.translate = new Translate(SampleX(_sampleBeat), 0);
        }

        private void PaintSample(MeshGenerationContext context)
        {
            if (!Sampling) return;
            var p = context.painter2D;
            var h = _sampleTrack.contentRect.height;
            var w = _sampleTrack.contentRect.width;
            var spacing = SampleSpacing;
            var size = Mathf.Clamp((h - 27) / 3 - 2, 15, 35);
            for (var beat = Mathf.CeilToInt(_sampleFrom / spacing) * spacing; beat <= _sampleTo; beat += spacing)
                RectFill(p, SampleX(beat), 24, 1, h - 24, Guide);
            for (var lane = 0; lane < 3; lane++)
                RectFill(p, SampleLeft - 5, SampleY(lane), w - SampleLeft - 4, 1, Guide);
            if (_sampleCamera is { Length: > 0 })
            {
                var cue = _sampleCamera[0];
                var start = SampleX(cue.TriggerBeat);
                var end = SampleX(_sampleCamera.Max(e => e.EndBeat));
                RectFill(p, start, SampleY(0) - 3, end - start, 6, Neutral);
                Icon(context, Symbol(cue), start, SampleY(0), size, Color.white, 0);
            }
            foreach (var t in _sampleChart.Launches)
            {
                var note = t.Note;
                if (_sampleCamera != null && (!note.Required || note.EndBeat < _sampleFrom || note.HitBeat > _sampleTo)) continue;
                var x = SampleX(Mathf.Max(_sampleFrom, note.HitBeat));
                var y = SampleY(!note.Required ? 0 : note.IsGuard ? 2 : 1);
                var setup = SampleX(t.StartBeat);
                if (_sampleCamera == null && t.Parent == null)
                {
                    var release = SampleX(t.FlightStartBeat);
                    RectFill(p, setup, SampleY(0) - 2, Mathf.Max(2, release - setup), 4, Neutral);
                    RectFill(p, release, SampleY(0) - 7, 2, 14, Color.white);
                }
                if (note.IsHold)
                {
                    var end = SampleX(Mathf.Min(_sampleTo, note.EndBeat));
                    RectFill(p, x, y - 3, end - x, 6, Sustain);
                    if (note.EndBeat <= _sampleTo) Icon(context, EndIcon, end, y, size * .78f, Sustain, 0);
                }
                if (note.HitBeat < _sampleFrom) continue;
                Icon(context, !note.Required ? SplitIcon : note.IsGuard ? GuardIcon : CutIcon, x, y, size,
                    !note.Required || note.IsHold ? Sustain : note.IsGuard ? Defend : Attack, 0);
            }
        }
    }
}
