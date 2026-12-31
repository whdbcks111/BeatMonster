using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private void Shortcut(string name, Action command)
        {
            var button = Btn(name);
            if (button != null && !button.enabledInHierarchy) return;
            if (button != null) _ui.Activate(button);
            command();
        }

        public void HandleKeyboard(Keyboard key)
        {
            if (_busy || _doc == null) return;
            if (Sampling)
            {
                if (key.escapeKey.wasPressedThisFrame) { _ui.Sound(UiSound.Back); EndSample(); }
                else if (key.spaceKey.wasPressedThisFrame) ToggleSample();
                return;
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                _ui.Sound(UiSound.Back);
                if (_movingArt) CancelStageDrag();
                else if (_drag != Drag.None) CancelDrag();
                else if (_modalShown && (_songs != null || _modalBody.Q<TextField>("SoundSearch") != null)) HideWindow();
                else if (TextFocused) _root.focusController.focusedElement.Blur();
                else if (_modalShown) CancelWindow();
                else if (_draft != null) RejectDraft();
                else Deselect();
                return;
            }
            if (_paint != null && !TextFocused) { PaintKeys(key); return; }
            if (BlocksShortcuts || _drag != Drag.None) return;
            if (_root.focusController.focusedElement is Button button && key.spaceKey.wasPressedThisFrame)
                button.Blur();
            var ctrl = key.ctrlKey.isPressed || key.leftMetaKey.isPressed || key.rightMetaKey.isPressed;
            var shift = key.shiftKey.isPressed;
            if (key.leftArrowKey.wasPressedThisFrame || key.rightArrowKey.wasPressedThisFrame)
            {
                var d = key.leftArrowKey.wasPressedThisFrame ? -1 : 1;
                _ui.Press(Btn(d < 0 ? "MoveLeftButton" : "MoveRightButton"), UiSound.Tick);
                if (shift && _doc.Selection.Count > 0) Nudge(d);
                else Jump(Cursor + d * (ctrl ? _doc.Snap : 1));
            }
            else if (key.homeKey.wasPressedThisFrame) { _ui.Sound(UiSound.Step); Jump(0); }
            else if (key.endKey.wasPressedThisFrame) { _ui.Sound(UiSound.Step); Jump(_game.Chart.EndBeat); }
            else if (ctrl)
            {
                if (key.zKey.wasPressedThisFrame) Shortcut(shift ? "Redo" : "Undo", () => History(shift ? 1 : -1));
                else if (key.yKey.wasPressedThisFrame) Shortcut("Redo", () => History(1));
                else if (key.sKey.wasPressedThisFrame) Shortcut(shift ? "SaveAsButton" : "SaveButton", () => Save(shift));
                else if (key.oKey.wasPressedThisFrame)
                {
                    if (shift) Shortcut("OpenButton", () => PathDialog(false));
                    else Shortcut("OpenButton", Open);
                }
                else if (key.cKey.wasPressedThisFrame) Shortcut("CopyButton", Copy);
                else if (key.vKey.wasPressedThisFrame) Shortcut("PasteButton", Paste);
                else if (key.dKey.wasPressedThisFrame)
                {
                    if (shift) Shortcut("DuplicateNoteButton", Duplicate);
                    else { _ui.Sound(UiSound.Back); Deselect(); }
                }
                else if (key.aKey.wasPressedThisFrame)
                {
                    _ui.Sound(UiSound.Step);
                    _doc.Selection.Clear();
                    if (StageTracks)
                    {
                        // 무대 편집 중에는 보이지 않는 노트와 다른 레이어까지 함께 지워지지 않게 한다.
                        foreach (var e in Data.events)
                        {
                            if (_artTab == ArtTab.Screen ? e.kind == CueKind.PostProcess :
                                e.kind == CueKind.LayerMotion && e.layerId == _layerId) _doc.Selection.Add(e.id);
                        }
                    }
                    else
                    {
                        _doc.Selection.UnionWith(Data.pattern.Where(n => !RhythmOnly || n.Required).Select(n => n.id));
                        if (!RhythmOnly) _doc.Selection.UnionWith(Data.events.Select(e => e.id));
                    }
                    SelectionChanged(_doc.Selection.Count > 0);
                }
                else if (key.nKey.wasPressedThisFrame)
                {
                    if (shift) Shortcut("AddNoteButton", () => AddNote(false));
                    else if (!RhythmOnly && key.altKey.isPressed) Shortcut("AddEventButton", ShowCues);
                }
            }
            else if (key.deleteKey.wasPressedThisFrame || key.backspaceKey.wasPressedThisFrame) Shortcut("DeleteButton", Delete);
            else if (key.spaceKey.wasPressedThisFrame) Shortcut("PlayAndPauseButton", TogglePlay);
            else if (key.commaKey.wasPressedThisFrame) { _ui.Sound(UiSound.Tick); _game.StepFrame(-1); }
            else if (key.periodKey.wasPressedThisFrame) { _ui.Sound(UiSound.Tick); _game.StepFrame(1); }
            else if (key.nKey.wasPressedThisFrame) Shortcut("SnapEnableButton", ToggleSnap);
            else if (key.oKey.wasPressedThisFrame) Shortcut("AutoPlayButton", ToggleAuto);
            else if (key.lKey.wasPressedThisFrame) Shortcut("LoopButton", ToggleLoop);
            else if (key.qKey.wasPressedThisFrame) Shortcut("QuantizeBtn", Quantize);
            else if (!RhythmOnly && key.sKey.wasPressedThisFrame) Shortcut("AddSoundButton", AddSound);
            else if (key.gKey.wasPressedThisFrame) Shortcut("AddGuard", () => AddNote(true));
            else if (key.hKey.wasPressedThisFrame) Shortcut("AddHold", () => AddNote(true, 2));
            else if (key.upArrowKey.wasPressedThisFrame) Shortcut("AddNoteButton", () => AddNote(false));
            else if (!RhythmOnly && key.downArrowKey.wasPressedThisFrame) Shortcut("AddEventButton", ShowCues);
            else if (key.tabKey.wasPressedThisFrame) { _ui.Sound(UiSound.Step); SelectNext(shift); }
            else if (key.f5Key.wasPressedThisFrame) Shortcut("PlayInGameButton", Test);
        }

        private void Deselect()
        {
            _doc.Selection.Clear();
            SelectionChanged(false);
        }

        private void SelectNext(bool previous)
        {
            var sorted = Data.pattern.Where(n => !RhythmOnly || n.Required).OrderBy(n => n.HitBeat).ToArray();
            if (sorted.Length == 0) return;
            var selected = Array.FindIndex(sorted, n => _doc.Selection.Contains(n.id));
            var current = selected < 0 ? Array.FindIndex(sorted, n => n.HitBeat >= Cursor - .0001f) :
                selected + (previous ? -1 : 1);
            if (current < 0) current = previous ? sorted.Length - 1 : 0;
            var note = sorted[current % sorted.Length];
            _doc.ChangeSelection(note.id, false, false);
            SelectionChanged();
            Jump(note.HitBeat);
        }

        private void SelectionChanged(bool tab = true)
        {
            AccentTimeline();
            if (tab && _draft == null && !SelectStageKey()) SelectTab(Tab.Properties);
            RefreshTools();
            _rebuild = true;
            InvalidateTimeline();
            Status();
        }

        private Action _returnToSheet;

        private void CancelWindow()
        {
            var back = _returnToSheet;
            if (back == null) HideWindow();
            else back();
        }

        private void ShowWindow(string title)
        {
            CloseSongPicker();
            HideToolHint();
            _returnToSheet = null;
            CancelStageDrag();
            _toastUntil = 0;
            _toast.style.display = DisplayStyle.None;
            _modal.RemoveFromClassList("file-menu");
            _modalShown = true;
            _game.Pause();
            _modal.SetEnabled(true);
            _modal.style.display = DisplayStyle.Flex;
            _ui.Reveal(_modal, y: 0);
            _ui.Reveal(_modal.Q("Panel"), y: 9);
            Label("ModalTitle").text = title;
            _modalBody.Clear();
            _modalBody.scrollOffset = Vector2.zero;
            Btn("ModalClose").Focus();
        }

        private void HideWindow()
        {
            if (ConfirmPaintClose()) return;
            CloseSongPicker();
            StopListening();
            _modalShown = false;
            _returnToSheet = null;
            _modal.SetEnabled(false);
            _ui.Hide(_modal, _modalBody.Clear);
            _timeline.Focus();
        }

        private void ConfirmReplace(Action action)
        {
            if (_doc == null || (!_doc.Dirty && _draft == null))
            {
                Run(action);
                return;
            }
            ShowWindow("저장하지 않은 변경이 있습니다");
            Help(_modalBody, "계속하면 편집한 레벨과 생성 중인 초안이 닫힙니다.");
            ActionButton(_modalBody, "편집으로 돌아가기", HideWindow, "main");
            ActionButton(_modalBody, "변경을 버리고 계속", () => { HideWindow(); action(); });
        }

        private static string HoldTitle(Target[] holds)
        {
            var move = holds[0].Motion;
            return move != HoldMotion.None && holds.All(t => t.Motion == move) ? move.Title() : "버티기";
        }

        private void FindSpells()
        {
            if (ReadOnly) return;
            ShowWindow("채보에서 공격 찾기");
            var casts = _game.Chart.Launches.Where(t => t.CanGather && t.CastIndex == 0 || t.Note.mechanic == Mechanic.Split)
                .GroupBy(t => t.Note.spell).ToArray();
            var darts = _game.Chart.Hits.Where(t => t.Path == Flight.Dart && t.HasTell).ToArray();
            // 이음새를 베는 버티기는 원래 묶음에 남기고 연속 돌진은 첫 동작부터 함께 보여 준다.
            var holds = _game.Chart.Hits.Where(t => t.Note.IsHold && !t.CanGather && t.PreviousRush == null).ToArray();
            if (casts.Length == 0 && darts.Length == 0 && holds.Length == 0)
            {
                Help(_modalBody, "아직 버티기나 속공, 묶음 공격이 없습니다.");
                return;
            }
            Help(_modalBody, "준비 동작을 보고 싶은 공격을 고르세요.");
            if (holds.Length > 0)
            {
                var hold = ActionButton(_modalBody, $"{HoldTitle(holds)}    {holds.Length}곳", () => SpellPage(holds, 0));
                WithImage(hold, Thumbnail(holds[0].Note));
                hold.name = "FindHolds";
            }
            if (darts.Length > 0)
                ActionButton(_modalBody, $"속공만 모아 보기    {darts.Length}발",
                    () => SpellPage(darts, 0, true)).name = "FindDarts";
            foreach (var cast in casts)
            {
                var label = cast.Key == BossSpell.None ? "직접 만든 분열탄" : SpellName(cast.Key);
                var button = ActionButton(_modalBody, $"{label}    {cast.Count()}회", () => SpellPage(cast.ToArray(), 0));
                WithImage(button, Thumbnail(cast.First().Note));
                button.name = "Find" + cast.Key;
            }
        }

        private void SpellPage(Target[] casts, int page, bool darts = false)
        {
            const int pageSize = 20;
            var pages = (casts.Length + pageSize - 1) / pageSize;
            var spell = casts[0].Note.spell;
            var name = spell == BossSpell.None ? "직접 만든 분열탄" : SpellName(spell);
            var holds = casts[0].Note.IsHold && !casts[0].CanGather;
            var title = holds ? $"{HoldTitle(casts)}    {casts.Length}곳" :
                darts ? $"속공    {casts.Length}발" : $"{name}    {casts.Length}회";
            ShowWindow(pages > 1 ? $"{title}    {page + 1}/{pages}" : title);
            var pagesRow = Row(_modalBody);
            ActionButton(pagesRow, "다른 공격 찾기", FindSpells);
            if (page > 0) ActionButton(pagesRow, "이전", () => SpellPage(casts, page - 1, darts));
            if (page + 1 < pages) ActionButton(pagesRow, "다음", () => SpellPage(casts, page + 1, darts));
            Help(_modalBody, holds ? "방어를 누를 박과 뗄 박입니다. 연달아 덮치는 보스는 첫 돌진부터 보여 줍니다." : darts
                ? "당기는 박, 검에 닿는 박, 누를 키와 비행 시간입니다. 구간을 고르면 준비 직전으로 이동합니다."
                : "준비를 시작하는 박과 처음 검에 닿는 박입니다. 적힌 순서대로 베거나 막으세요.");
            var fragments = _game.Chart.Hits.Where(t => t.Parent != null).ToLookup(t => t.Parent);
            foreach (var first in casts.Skip(pageSize * page).Take(pageSize))
            {
                // 같은 묶음을 멀리 옮기면 여러 번 시전할 수 있다. 화면에 함께 모이는 탄만 고른다.
                var shots = new List<Target> { first };
                if (first.Note.mechanic == Mechanic.Split) shots.AddRange(fragments[first]);
                else if (holds)
                {
                    for (var t = first.NextRush; t != null; t = t.NextRush) shots.Add(t);
                }
                else if (!darts)
                {
                    for (var t = first.NextInCast; t != null; t = t.NextInCast) shots.Add(t);
                }
                var hits = shots.Where(t => t.Note.Required).OrderBy(t => t.Note.HitBeat).ToArray();
                var label = hits.Length == 0 ? $"{first.Note.HitBeat:0.###}박    조각 없음" :
                    $"{(darts ? first.TellBeat : first.StartBeat):0.###}박 → {hits[0].Note.HitBeat:0.###}박    " +
                    string.Join(" ", hits.Select(t => t.Note.IsHold ? "F 유지" : t.Note.IsGuard ? "F" : "J"));
                if (holds) label = string.Join("    ", hits.Select(t => $"F   {t.Note.HitBeat:0.###}~{t.Note.EndBeat:0.###}박"));
                if (darts) label += $"   ({_game.Chart.Clock.Duration(first.ReleaseBeat, first.Note.HitBeat) * 1000:0}ms)";
                var row = Row(_modalBody);
                ActionButton(row, label, () => VisitSpell(shots, false)).name = "Visit" + first.Note.id;
                ActionButton(row, "반복 연주", () => VisitSpell(shots, true)).name = "Repeat" + first.Note.id;
            }
        }

        private void VisitSpell(List<Target> shots, bool repeat)
        {
            HideWindow();
            var start = Mathf.Max(-1024, shots[0].StartBeat - .5f);
            _doc.Selection.Clear();
            foreach (var shot in shots) _doc.Selection.Add(shot.Note.id);
            if (!RhythmOnly)
            {
                foreach (var cue in Data.events)
                    if (cue.ownerId != null && _doc.Selection.Contains(cue.ownerId)) _doc.Selection.Add(cue.id);
            }
            SelectionChanged();
            Jump(start);
            if (!repeat) return;
            var tail = SpellPreset.Counter(shots[0].Note.spell) ? Target.ReturnBeats + 1 : 1;
            _doc.RangeStart = start;
            _doc.RangeEnd = Mathf.Max(.5f, shots.Max(t => t.Note.EndBeat) + tail);
            _doc.Loop = true;
            ApplyRange();
            TogglePlay();
        }

        private void Review()
        {
            ValidateLevel();
            ReviewPage(true, 0);
        }

        private void ReviewPage(bool grouped, int page, bool? showHalfBeats = null)
        {
            const int pageSize = 16;
            var halfCount = _issues.Count(i => i.FastHalfBeat);
            var rapid = showHalfBeats ?? (halfCount > 0 && halfCount == _issues.Count);
            var items = (grouped ? _reviewRows : _issues).Where(i => i.FastHalfBeat == rapid)
                .OrderByDescending(i => i.Blocking).ToList();
            var pages = Mathf.Max(1, (items.Count + pageSize - 1) / pageSize);
            ShowWindow(pages > 1 ? $"채보 점검   {page + 1}/{pages}" : "채보 점검");
            if (_issues.Count == 0)
            {
                Help(_modalBody, "겹치거나 너무 가까운 입력이 없습니다.");
                return;
            }
            if (halfCount > 0 && halfCount != _issues.Count)
            {
                var tabs = Row(_modalBody);
                ActionButton(tabs, $"오류와 주의   {_issues.Count - halfCount}곳", () => ReviewPage(true, 0, false),
                    rapid ? null : "chosen", Tool.Review).name = "OtherIssues";
                ActionButton(tabs, $"반 박 연타   {halfCount}곳", () => ReviewPage(true, 0, true),
                    rapid ? "chosen" : null, Tool.Speed).name = "QuickBeats";
            }
            Help(_modalBody, rapid ? $"반 박씩 이어지는 {halfCount}곳입니다. 반복 연주로 앞뒤 박자까지 확인하세요." :
                "오류는 테스트와 저장 전에 고쳐 주세요. 주의는 연주해 보고 정해도 됩니다.");
            var canGroup = _reviewRows.Count(i => i.FastHalfBeat == rapid) != _issues.Count(i => i.FastHalfBeat == rapid);
            if (canGroup || pages > 1)
            {
                var row = Row(_modalBody);
                if (canGroup)
                    ActionButton(row, grouped ? "한 타씩 보기" : "이어진 구간 묶기",
                        () => ReviewPage(!grouped, 0, rapid)).name = "GroupWarnings";
                if (page > 0) ActionButton(row, "이전", () => ReviewPage(grouped, page - 1, rapid), icon: Tool.FrameBack).name = "ReviewPrev";
                if (page + 1 < pages) ActionButton(row, "다음", () => ReviewPage(grouped, page + 1, rapid), icon: Tool.FrameNext).name = "ReviewNext";
            }
            var canRepeat = !ReadOnly && !_issues.Any(i => i.Blocking);
            foreach (var issue in items.Skip(page * pageSize).Take(pageSize))
            {
                var first = _game.Chart.TargetWithId(issue.PreviousInput);
                var last = _game.Chart.TargetWithId(issue.LastInput);
                var interval = first != null && last != null;
                var repeat = interval && canRepeat;
                var parent = repeat ? Row(_modalBody) : _modalBody;
                var title = $"{(issue.Blocking ? "오류" : "주의")}   {issue.Beat:0.###}박    {issue.Message}";
                var inspect = ActionButton(parent, title, () =>
                {
                    HideWindow();
                    Jump(issue.Beat);
                    _doc.ChangeSelection(issue.Id, false, false);
                    SelectionChanged();
                }, issue.Blocking ? "attack" : null);
                inspect.name = "Inspect-" + issue.Id;
                if (rapid && interval)
                {
                    var next = _game.Chart.TargetWithId(issue.Id);
                    var release = first.Note.IsHold && next.BracedBy != first;
                    var from = release ? first.Note.EndBeat : first.Note.HitBeat;
                    // 손을 떼기 전에 이미 끝난 베기는 이 간격의 입력 순서에 넣지 않는다.
                    var notes = _game.Chart.Hits.Where(t => t == first ||
                        t.HitSeconds >= next.HitSeconds && t.HitSeconds <= last.HitSeconds).Select(t => t.Note).ToArray();
                    inspect.text = "";
                    inspect.AddToClassList("gap-row");
                    Help(inspect, $"{from:0.###}~{last.Note.HitBeat:0.###}박", "gap-beats").pickingMode = PickingMode.Ignore;
                    InputSymbols(inspect, notes, release);
                    Help(inspect, $"{issue.GapSeconds * 1000:0}ms", "gap-duration").pickingMode = PickingMode.Ignore;
                }
                if (!repeat) continue;
                var play = ActionButton(parent, "반복 연주", () =>
                {
                    // 버티며 베는 연타는 먼저 방어를 잡는 곳에서 시작한다.
                    var start = first.BracedBy ?? first;
                    var shots = _game.Chart.Hits.Where(t => t.HitSeconds >= start.HitSeconds && t.HitSeconds <= last.HitSeconds).ToList();
                    VisitSpell(shots, true);
                }, icon: Tool.Loop);
                play.RemoveFromClassList("flex");
                play.AddToClassList("repeat-gap");
                play.name = "RepeatGap-" + issue.Id;
            }
        }
    }
}
