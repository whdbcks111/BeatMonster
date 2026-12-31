using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;
using StageData = _02.Scripts.Manager.Level;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private const float Gutter = 114, Ruler = 23;
        private float WaveHeight => RhythmOnly ? Max(54, (_timeline.contentRect.height - Ruler) * .46f) : 37;
        private float NotesTop => Ruler + WaveHeight;
        private enum Drag { None, Seek, Range, Scroll, Box, Move, Resize }
        private Drag _drag;
        private Vector2 _down, _pointer;
        private bool _dragToggle, _dirtyTimeline, _moving;
        private string _anchorId;
        private float _leftOnDown, _anchorBeat, _delta;
        private readonly List<Label> _labels = new();
        private readonly List<Button> _laneButtons = new();
        private readonly List<Glyph> _glyphs = new();
        private readonly List<Glyph> _eventLabels = new();
        private int _labelCount;
        private float _accentUntil;
        private VisualElement _playhead;
        private float _playheadX = float.NaN;

        // 선택 테두리와 재생 헤드만 움직여 스냅 위치와 드래그 판정은 고정한다.
        private void AccentTimeline()
        {
            _accentUntil = _ui.Reduced ? 0 : Time.unscaledTime + .145f;
        }
        private static readonly string[] LaneTitles = { "진행", "보스", "카메라", "배경", "효과", "효과음" };
        private static readonly Color32[] LaneColors =
        {
            new(124, 218, 181, 255), new(238, 140, 162, 255), new(187, 156, 255, 255),
            new(117, 194, 230, 255), new(246, 190, 108, 255), new(138, 205, 157, 255)
        };
        private static readonly Color Attack = new Color32(255, 175, 92, 255);
        private static readonly Color Defend = new Color32(100, 199, 255, 255);
        private static readonly Color Mint = new Color32(104, 233, 193, 255);
        private static readonly Color Sustain = new Color32(199, 167, 255, 255);
        private static readonly Color RangeColor = new Color32(149, 189, 235, 255);
        private static readonly Color Neutral = new Color32(173, 178, 189, 255);
        private static readonly Color Guide = new Color32(60, 63, 71, 255);
        private static readonly Color Surface = new Color32(39, 42, 47, 255);
        private static readonly Color Dark = new Color32(22, 24, 27, 255);

        private float WidthInBeats => Max(1, (_timeline.contentRect.width - Gutter) / _doc.Zoom);
        private bool SplitTracks => !RhythmOnly && (StageTracks || _doc.ExpandTracks);
        private float NoteHeight => RhythmOnly ? Max(1, _timeline.contentRect.height - NotesTop) :
            SplitTracks ? Clamp((_timeline.contentRect.height - NotesTop) * .23f, 35, 72) :
            Clamp((_timeline.contentRect.height - NotesTop) * .39f, 34, 80);
        private float EventTop => NotesTop + NoteHeight;
        private float LaneHeight => Max(1, (_timeline.contentRect.height - EventTop) / (SplitTracks ? 6 : 1));
        private float X(float beat) => Gutter + (beat - _doc.LeftBeat) * _doc.Zoom;
        private float At(float x) => _doc.LeftBeat + (x - Gutter) / _doc.Zoom;
        private float Grid(float beat) => _doc.SnapOn ? _doc.Quantize(beat) : beat;

        private readonly struct Glyph
        {
            public readonly string Id;
            public readonly float Beat, Span, Y, Height, Lead;
            public readonly Color Color;
            public readonly bool Guard, Locked, Event, Ghost, Fresh, Dart;
            public readonly string Name, Detail;
            public readonly Texture2D Image;
            public readonly Rect Uv;
            public readonly int Icon;
            public Glyph(string id, float beat, float span, float y, float height, Color color,
                bool guard, bool locked, bool cue, bool ghost, bool fresh, string name, string detail,
                int icon, Texture2D image = null, Rect uv = default, float lead = 0, bool dart = false)
            {
                Id = id;
                Beat = beat;
                Span = span;
                Y = y;
                Height = height;
                Color = color;
                Guard = guard;
                Locked = locked;
                Event = cue;
                Ghost = ghost;
                Fresh = fresh;
                Name = name;
                Detail = detail;
                Icon = icon;
                Image = image;
                Uv = uv;
                Lead = lead;
                Dart = dart;
            }
        }

        private void BindTimeline()
        {
            _markerPreview = _root.Q("MarkerPreview");
            _markerPreview.generateVisualContent += PaintMarkerPreview;
            _timeline.RegisterCallback<PointerLeaveEvent>(LeaveTimeline);
            _symbols = Resources.Load<Texture2D>("BeatArt/UI/Markers");
            _playhead = _timeline.Q("Playhead");
            _playheadX = float.NaN;
            _timeline.generateVisualContent += PaintTimeline;
            _timeline.RegisterCallback<GeometryChangedEvent>(OnTimelineSize);
            _timeline.RegisterCallback<PointerDownEvent>(Down);
            _timeline.RegisterCallback<PointerMoveEvent>(DragPointer);
            _timeline.RegisterCallback<PointerUpEvent>(Up);
            _timeline.RegisterCallback<PointerCancelEvent>(CancelPointer);
            _timeline.RegisterCallback<PointerCaptureOutEvent>(LostCapture);
            _timeline.RegisterCallback<WheelEvent>(Wheel);
            _labels.Clear();
            _laneButtons.Clear();
            for (var i = 0; i < 7; i++)
            {
                for (var k = 0; k < 3; k++)
                {
                    var row = i;
                    var mode = k;
                    var button = new Button(() => ToggleLane(row, mode));
                    button.AddToClassList("lane-control");
                    button.text = k == 0 ? "L" : k == 1 ? "M" : "S";
                    button.tooltip = k == 0 ? "편집 잠금" : k == 1 ? "미리보기 끄기" : "단독 재생";
                    _laneButtons.Add(button);
                    _timeline.Add(button);
                }
            }
        }

        private void UnbindTimeline()
        {
            if (_timeline == null) return;
            _markerPreview.generateVisualContent -= PaintMarkerPreview;
            _timeline.UnregisterCallback<PointerLeaveEvent>(LeaveTimeline);
            _hoverMark = null;
            _timeline.generateVisualContent -= PaintTimeline;
            _noteMarks.Clear();
            _eventMarks.Clear();
            _eventLabels.Clear();
            _glyphs.Clear();
            _timeline.UnregisterCallback<GeometryChangedEvent>(OnTimelineSize);
            _timeline.UnregisterCallback<PointerDownEvent>(Down);
            _timeline.UnregisterCallback<PointerMoveEvent>(DragPointer);
            _timeline.UnregisterCallback<PointerUpEvent>(Up);
            _timeline.UnregisterCallback<PointerCancelEvent>(CancelPointer);
            _timeline.UnregisterCallback<PointerCaptureOutEvent>(LostCapture);
            _timeline.UnregisterCallback<WheelEvent>(Wheel);
        }

        private void OnTimelineSize(GeometryChangedEvent e) => InvalidateTimeline();
        private void InvalidateTimeline() => _dirtyTimeline = true;

        private void ToggleLane(int row, int mode)
        {
            if (_doc == null || _busy) return;
            var bit = 1 << (row - 1);
            if (row == 0) _doc.LockNotes = !_doc.LockNotes;
            else if (mode == 0) _doc.LockedTracks ^= bit;
            else if (mode == 1) _game.Mix.Muted ^= bit;
            else _game.Mix.Solo = _game.Mix.Solo == row - 1 ? -1 : row - 1;
            _rebuild = true;
            RefreshMenu();
        }

        private void TimelineText(string text, float x, float y, float w, Color color, int size = 12)
        {
            if (w < 9 || x > _timeline.contentRect.width || x < 0) return;
            if (_labelCount >= _labels.Count)
            {
                var created = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                created.AddToClassList("marker-label");
                _labels.Add(created);
                _timeline.Add(created);
            }
            var label = _labels[_labelCount++];
            label.style.display = DisplayStyle.Flex;
            label.text = text;
            label.style.left = x;
            label.style.top = y - 9;
            label.style.height = 18;
            label.style.width = w;
            label.style.color = color;
            label.style.fontSize = size;
        }

        // 보이는 범위가 그대로일 때는 재생선의 좌표만 바꾼다. 파형, 글자와 선택 영역은 그대로 둔다.
        private void UpdatePlayhead(float width)
        {
            var x = X(Cursor);
            if (x < Gutter || x > width) x = -10;
            if (x == _playheadX) return;
            _playheadX = x;
            _playhead.style.translate = new Translate(x - 1, 0);
        }

        private void UpdateTimeline()
        {
            UpdatePlayhead(_timeline.contentRect.width);
            if (!_dirtyTimeline || _timeline.contentRect.height < 1) return;
            _dirtyTimeline = false;
            ClearMarkerPreview();
            _labelCount = 0;
            _glyphs.Clear();
            _noteMarks.Clear();
            _eventMarks.Clear();
            var w = _timeline.contentRect.width;
            var step = Data.beatsPerMeasure;
            var stride = step * Max(1, CeilToInt(83 / (_doc.Zoom * step)));
            for (var b = FloorToInt(_doc.LeftBeat / stride) * stride; b < _doc.LeftBeat + WidthInBeats; b += stride)
            {
                if (X(b) >= Gutter) TimelineText($"{b / step + 1}마디  {b}", X(b) + 4, Ruler * .5f, 120, Neutral);
            }
            TimelineText("마디와 박", 9, Ruler * .5f, 98, Neutral);
            TimelineText("파형", 9, Ruler + WaveHeight * .5f, 98, RangeColor);
            if (RhythmOnly) RhythmLabels();
            else TimelineText("노트", 9, NotesTop + NoteHeight * .5f, 50, Color.white, 13);
            if (!RhythmOnly && !SplitTracks)
                TimelineText("연출   +", 9, EventTop + LaneHeight * .5f, 96, Neutral, 13);
            for (var i = 0; i < 7; i++)
            {
                var row = (CueTrack)(i - 1);
                var center = i == 0 ? NotesTop + NoteHeight * .5f : EventTop + (i - .5f) * LaneHeight;
                if (i > 0 && SplitTracks)
                    TimelineText(StageTracks ? StageLaneTitle(i-1) : LaneTitles[i-1], 9, center, StageTracks ? 99 : 50, LaneColors[i-1]);
                for (var k = 0; k < 3; k++)
                {
                    var button = _laneButtons[i * 3 + k];
                    var show = !RhythmOnly && (i == 0 || (!StageTracks && _doc.ExpandTracks)) && (k == 0 || i > 1);
                    button.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!show) continue;
                    button.style.top = center - 9;
                    button.style.left = 54 + k * 19;
                    button.style.width = 17;
                    button.EnableInClassList("chosen", i == 0 ? _doc.LockNotes : k == 0 ? _doc.IsLocked(row) :
                        k == 1 ? (_game.Mix.Muted & (1 << (i-1))) != 0 : _game.Mix.Solo == i-1);
                }
            }

            void Add(Glyph g)
            {
                _glyphs.Add(g);
                if (!g.Event) _noteMarks.Add(g);
                else if (g.Ghost) _eventMarks.Add((g, DrawX(g), g.Height, 1));
                else if (DrawX(g) + Max(g.Height * .5f, DurationWidth(g)) > Gutter) _eventLabels.Add(g);
            }
            var left = At(Gutter - 19);
            var right = At(w + 19);
            void AddChart(StageData data, bool ghost)
            {
                foreach (var n in data.pattern)
                {
                    if (n.HitBeat > right || n.EndBeat < left || ghost && !_draft.Removed.Contains(n.id)) continue;
                    if (RhythmOnly)
                    {
                        if (!n.Required) continue;
                        var row = n.IsHold ? 2 : n.IsGuard ? 1 : 0;
                        Add(new Glyph(n.id, n.HitBeat, n.durationBeats, RhythmCenter(row), Min(36, RhythmHeight * .5f),
                            n.IsHold ? Sustain : n.IsGuard ? Defend : Attack, n.IsGuard, !_doc.CanChange(n),
                            false, false, false, n.IsHold ? "버티기" : n.IsGuard ? "방어" : "베기", null, 0));
                        continue;
                    }
                    var lane = _draft != null ? (ghost ? .24f : .7f) : .5f;
                    var image = _game.TimelineImage(n, out var uv);
                    var icon = !n.Required ? SplitIcon : n.IsGuard ? GuardIcon : CutIcon;
                    var title = !n.Required ? MechanicNames[(int)n.mechanic] :
                        n.IsHold ? "버티기" : n.IsGuard ? "방어" : "베기";
                    var motion = BossHolds.Resolve(data, n);
                    var detail = _game.Artwork.Clip(data.ArtFor(n))?.name ??
                        (motion != HoldMotion.None ? motion.Title() : n.spell != BossSpell.None ? SpellName(n.spell) :
                        n.skin != Skin.Boss ? SkinNames[(int)n.skin] : null);
                    Add(new Glyph(n.id, n.HitBeat, n.durationBeats, NotesTop + NoteHeight * lane,
                        Min(33, NoteHeight * (_draft == null ? .62f : .4f)),
                        n.Required ? n.IsHold ? Sustain : n.IsGuard ? Defend : Attack : Neutral,
                        n.IsGuard, !_doc.CanChange(n), false, ghost, _draft?.Added.Contains(n.id) == true,
                        title, detail, icon, image, uv, _game.Chart.TargetWithId(n.id)?.Lead ?? n.leadBeats, n.flight == Flight.Dart));
                }
                if (RhythmOnly) return;
                foreach (var e in data.events)
                {
                    if (e.TriggerBeat > right || e.EndBeat < left || ghost && !_draft.Removed.Contains(e.id)) continue;
                    var lane = StageLane(e);
                    if (lane < 0) continue;
                    var y = EventTop + (SplitTracks ? (lane + .5f) : (lane + .5f) / 6f) * LaneHeight;
                    var height = Clamp(SplitTracks ? LaneHeight : LaneHeight / 6, 9, 24);
                    Add(new Glyph(e.id, e.TriggerBeat, e.durationBeats, y, height, LaneColors[lane],
                        false, !_doc.CanChange(e), true, ghost, _draft?.Added.Contains(e.id) == true, MarkerName(e),
                        e.kind == CueKind.BossAnimation ? _game.Artwork.Clip(e.layerId)?.name :
                        e.condition != CueCondition.Beat ? ConditionNames[(int)e.condition] : null, Symbol(e)));
                }
            }
            _eventLabels.Clear();
            if (_draft != null) AddChart(Data, true);
            AddChart(_draft?.Preview ?? Data, false);
            _noteMarks.Sort(CompareOrder);
            DrawEventLabels(w);
            for (var i = _labelCount; i < _labels.Count; i++) _labels[i].style.display = DisplayStyle.None;
            _timeline.MarkDirtyRepaint();
        }

        // 같은 줄과 박의 복합 연출은 이름을 겹쳐 그리지 않고 선택한 항목을 대표로 표시한다.
        private void DrawEventLabels(float width)
        {
            _eventLabels.Sort(CompareOrder);
            var priorX = float.NegativeInfinity;
            var priorY = float.NegativeInfinity;
            for (var i = 0; i < _eventLabels.Count;)
            {
                var item = _eventLabels[i];
                var count = 1;
                var span = DurationWidth(item);
                i++;
                while (i < _eventLabels.Count && _eventLabels[i].Y == item.Y &&
                       Abs(DrawX(_eventLabels[i]) - DrawX(item)) < .001f)
                {
                    var other = _eventLabels[i++];
                    count++;
                    span = Max(span, DurationWidth(other));
                    if (_doc.Selection.Contains(other.Id) ||
                        (!_doc.Selection.Contains(item.Id) && other.Span > item.Span)) item = other;
                }
                var origin = DrawX(item);
                var x = origin;
                var next = i < _eventLabels.Count && _eventLabels[i].Y == item.Y
                    ? DrawX(_eventLabels[i]) : float.PositiveInfinity;
                // 시작 박이 화면 밖이어도 효과가 이어지면 왼쪽에 그림을 남긴다. 다음 표식과 끝 손잡이를 가리지 않는다.
                if (origin < Gutter && (origin + span < Gutter + item.Height + 6 || next < Gutter + item.Height * 1.6f))
                    continue;
                if (next >= Gutter + item.Height * 1.6f && (origin < Gutter || span == 0 || span > item.Height + 6))
                    x = Max(origin, Gutter + item.Height * .5f + 2);
                var space = priorY == item.Y ? x - priorX : float.PositiveInfinity;
                var size = Max(8, Min(item.Height, Min(space, next - x) + 1));
                _eventMarks.Add((item, x, size, count));
                priorX = x;
                priorY = item.Y;
                if (item.Height < 13 || _drag == Drag.Move) continue;
                var start = x + size * .5f + 2;
                var end = span <= 0 && SplitTracks ? start + 124 : origin + span;
                if (count > 1) end = Max(end, start + 22);
                end = Min(width, Min(end, next - item.Height * .5f - 2));
                if (end - start < (count > 1 ? 18 : 39)) continue;
                var label = count == 1 ? item.Name :
                    end - start < 84 ? $"+{count - 1}" : $"{item.Name} +{count - 1}";
                TimelineText(label, start, item.Y, end - start, Color.white, 11);
            }
        }

        private void DrawTimingWindow(Painter2D painter, Glyph glyph)
        {
            var target = _game.Chart.TargetWithId(glyph.Id);
            if (target == null || _draft != null) return;
            var clock = _game.Chart.Clock;
            var window = target.Windows(_game.Session.Timing, _game.Session.Precise);
            var y = glyph.Y + glyph.Height * .5f + 5;
            void Band(float tolerance, Color color)
            {
                var left = X(clock.BeatAt(target.HitSeconds - tolerance));
                var right = X(clock.BeatAt(Min(target.HitSeconds + tolerance,
                    target.Note.IsHold ? target.EndSeconds : float.PositiveInfinity)));
                RectFill(painter, left, y, right - left, 4, color);
            }
            Band(window.bad, Neutral);
            Band(window.good, Defend);
            Band(window.perfect, Mint);
            if (!target.Note.IsHold) return;
            var start = X(clock.BeatAt(target.EndSeconds - target.ReleaseMargin(_game.Session.Timing)));
            RectFill(painter, start, y, X(target.Note.EndBeat) - start, 4, Mint);
        }

        private static Color Fade(Color c, float a) { c.a = a; return c; }
        private static void RectFill(Painter2D p, float x, float y, float w, float h, Color color)
        {
            if (w <= 0 || h <= 0) return;
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(new Vector2(x,y));
            p.LineTo(new Vector2(x+w,y));
            p.LineTo(new Vector2(x+w,y+h));
            p.LineTo(new Vector2(x,y+h));
            p.ClosePath();
            p.Fill();
        }

        private void PaintTimeline(MeshGenerationContext context)
        {
            if (_doc == null || !_game || !_game.isLoaded) return;
            var p = context.painter2D;
            var w = _timeline.contentRect.width;
            var h = _timeline.contentRect.height;
            RectFill(p, 0, 0, w, h, Dark);
            RectFill(p, 0, NotesTop, w, NoteHeight, Surface);
            if (RhythmOnly)
            {
                for (var lane = 0; lane < 3; lane++)
                {
                    RectFill(p, Gutter, NotesTop + lane * RhythmHeight, w-Gutter, RhythmHeight - 1, lane == 1 ? Dark : Surface);
                    RectFill(p, Gutter, RhythmCenter(lane), w-Gutter, 1, Guide);
                }
            }
            for (var i = 0; i < (RhythmOnly ? 0 : SplitTracks ? 6 : 1); i++)
                RectFill(p, 0, EventTop + i * LaneHeight, w, LaneHeight - 1, i % 2 == 0 ? Fade(Surface,.45f) : Surface);
            var tick = _doc.SnapOn && _doc.Snap * _doc.Zoom >= 9 ? _doc.Snap : 1;
            for (var i = FloorToInt(_doc.LeftBeat / tick); i < CeilToInt(At(w) / tick); i++)
            {
                var b = i * tick;
                var x = X(b);
                if (x < Gutter) continue;
                var major = Abs(b - Round(b)) < .0001f;
                var bar = major && RoundToInt(b) % Data.beatsPerMeasure == 0;
                RectFill(p, x, bar ? 0 : Ruler, 1, h, bar ? Fade(Neutral,.55f) : major ? Guide : Fade(Guide,.52f));
            }
            var start = X(_doc.RangeStart);
            var end = X(_doc.RangeEnd);
            if (_drag == Drag.Range)
            {
                start = Min(_down.x, _pointer.x);
                end = Max(_down.x, _pointer.x);
            }
            RectFill(p, start, Ruler, end - start, WaveHeight, Fade(RangeColor, _doc.Loop ? .25f : .1f));
            RectFill(p, start, Ruler, end - start, 2, Fade(RangeColor, .8f));
            RectFill(p, start, Ruler, 2, h, Fade(RangeColor,.58f));
            RectFill(p, end, Ruler, 2, h, Fade(RangeColor,.58f));
            Waveform(p, w);
            SplitLinks(p);
            var accent = Clamp01((_accentUntil - Time.unscaledTime) / .145f);
            foreach (var g in _glyphs)
            {
                var selected = !g.Ghost && _doc.Selection.Contains(g.Id);
                var x = DrawX(g);
                var span = DurationWidth(g);
                if (RhythmOnly)
                {
                    PaintInput(p, g, x, span, selected);
                    continue;
                }
                var y = g.Y;
                var r = Max(2, g.Height * .5f);
                var c = g.Ghost ? Fade(Neutral,.52f) : g.Color;
                if (!g.Event) PaintPractice(p, g);
                if (selected)
                {
                    var pad = accent * 3;
                    RectFill(p, x-r-pad, y-r-1-pad, span+2*(r+pad), 2*r+2+2*pad,
                        Fade(Color.white, (g.Event ? .09f : .24f) + accent * .09f));
                    if (!g.Event)
                    {
                        RectFill(p, x - g.Lead * _doc.Zoom, y - 1, g.Lead * _doc.Zoom, 2, Fade(c,.55f));
                        if (_doc.Selection.Count == 1 && _drag == Drag.None) DrawTimingWindow(p, g);
                    }
                }
                if (span > 0 && !g.Event)
                    HoldLine(p, x, y, span, c, g.Ghost);
                else if (span > 0)
                {
                    RectFill(p, x, y-r*.66f, span, 1.32f*r, Fade(c, g.Ghost ? .09f : .2f));
                    RectFill(p, x, y-r*.66f, span, 1.5f, c);
                    RectFill(p, x+span-1, y-r*.72f, 2, 1.44f*r, c);
                }
                else if (g.Event && !g.Ghost && x < Gutter + r + 2)
                    RectFill(p, x, y-r*.7f, 1.5f, 1.4f*r, c);
                if (!g.Event && !g.Ghost)
                {
                    // 그림 아래 짧은 선의 가운데가 판정 박이다.
                    var mark = Min(r * .65f, _doc.Zoom * .17f);
                    RectFill(p, x - mark, y + r + 1, mark * 2, 2, c);
                    if (g.Dart)
                    {
                        RectFill(p, x - r - 6, y - 3, 7, 2, c);
                        RectFill(p, x - r - 3, y + 1, 4, 2, c);
                    }
                }
                if (g.Fresh || selected)
                    RectFill(p, x-r, y+r+1, span+2*r, 2, selected ? Color.white : Mint);
            }
            if (_drag == Drag.Box)
            {
                var box = SelectionRect;
                RectFill(p, box.x, box.y, box.width, box.height, Fade(Mint,.21f));
                RectFill(p, box.x, box.y, box.width, 1, Mint);
                RectFill(p, box.x, box.yMax, box.width, 1, Mint);
            }
            foreach (var issue in _issues)
            {
                if (RhythmOnly && !issue.Blocking) continue;
                var x = X(issue.Beat);
                if (x >= Gutter && x <= w) RectFill(p, x-2, NotesTop, 4, issue.Blocking ? 7 : 3,
                    issue.Blocking ? new Color(1,.3f,.42f) : issue.FastHalfBeat ? Mint : Attack);
            }
            if (accent > 0) RectFill(p, X(Cursor) - 6, 0, 12, h, Fade(RangeColor, .16f * accent));
            RectFill(p, 0, 0, Gutter, h, Surface);
            RectFill(p, Gutter-1, 0, 1, h, Guide);
            if (!RhythmOnly) PaintMarkers(context);
        }

        private void Waveform(Painter2D painter, float width)
        {
            if (_analysis == null) return;
            var bottom = NotesTop - 2;
            var center = Ruler + WaveHeight * .5f;
            var maxHeight = WaveHeight - 6;
            if (RhythmOnly) RectFill(painter, Gutter, center, width-Gutter, 1, Guide);
            var clock = _game.Chart.Clock;
            for (var x = Gutter; x < width; x += 2.5f)
            {
                var from = _analysis.Frame(clock.SecondsAt(At(x)) + Data.startOffset);
                if (from < 0 || from >= _analysis.Wave.Length) continue;
                var to = Min(_analysis.Wave.Length, Max(from + 1, _analysis.Frame(clock.SecondsAt(At(x+2.5f)) + Data.startOffset)));
                float peak = 0, low = 0, high = 0;
                for (var j = from; j < to; j++)
                {
                    peak = Max(_analysis.Wave[j], peak);
                    low = Max(_analysis.Bands[0][j], low);
                    high = Max(_analysis.Bands[2][j], high);
                }
                var h = Clamp01(peak) * maxHeight;
                if (RhythmOnly)
                    RectFill(painter, x, center - h * .5f, 2, h, new Color32(145, 177, 201, 199));
                else RectFill(painter, x, bottom-h, 2, h, Color.Lerp(Defend, Attack, Clamp01(.5f + (low - high) * .47f)));
            }
        }
    }
}
