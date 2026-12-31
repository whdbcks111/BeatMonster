using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private int _dragPointer = -1;
        private float _previousCursor;
        private bool _selectOneOnRelease;
        private readonly HashSet<string> _previousSelection = new();
        private Rect SelectionRect => Rect.MinMaxRect(Min(_down.x, _pointer.x), Min(_down.y, _pointer.y),
            Max(_down.x, _pointer.x), Max(_down.y, _pointer.y));

        private void Wheel(WheelEvent e)
        {
            if (_doc == null) return;
            _ui.Sound(UiSound.Tick);
            if (e.shiftKey || e.ctrlKey) Zoom(e.delta.y < 0 ? 1.2f : 1/1.2f, e.localMousePosition.x);
            else _doc.LeftBeat = Max(-128, _doc.LeftBeat + Sign(e.delta.y) * Max(.25f, WidthInBeats * .1f));
            InvalidateTimeline();
            e.StopPropagation();
        }

        private void Zoom(float factor, float focus = -1)
        {
            if (_doc == null) return;
            if (focus < Gutter) focus = Clamp(X(Cursor), Gutter, _timeline.contentRect.width);
            var beat = At(focus);
            _doc.Zoom = Clamp(_doc.Zoom * factor, 6, 540);
            _doc.LeftBeat = beat - (focus - Gutter) / _doc.Zoom;
            InvalidateTimeline();
        }

        private Glyph? Pick(Vector2 pos)
        {
            Glyph? hit = null;
            var nearest = float.MaxValue;
            // 겹친 띠보다 실제로 보이는 아이콘을 먼저 집는다.
            foreach (var (glyph, x, size, _) in _eventMarks)
                if (!glyph.Ghost && Abs(pos.y - glyph.Y) <= size * .5f && Abs(pos.x - x) <= size * .5f) return glyph;
            foreach (var g in _glyphs)
            {
                if (g.Ghost || Abs(pos.y - g.Y) > Max(g.Height / 2 + 4, 6)) continue;
                var start = X(g.Beat);
                var end = X(g.Beat + g.Span);
                if (pos.x < start - HitRadius(g) || pos.x > end + (g.Span > 0 ? 9 : HitRadius(g))) continue;
                var distance = Min(Abs(pos.x - start), Abs(pos.x - end)) + Abs(pos.y - g.Y) * 2;
                if (distance > nearest) continue;
                if (distance == nearest && hit is { } prior && !_doc.Selection.Contains(g.Id) &&
                    (_doc.Selection.Contains(prior.Id) || prior.Beat >= g.Beat)) continue;
                hit = g;
                nearest = distance;
            }
            return hit;
        }

        private void ShowOverlaps(Vector2 pos)
        {
            if (ReadOnly || pos.y < NotesTop) return;
            var choices = new List<Glyph>();
            var visible = Pick(pos);
            foreach (var glyph in _glyphs)
            {
                if (glyph.Ghost || Abs(pos.y - glyph.Y) > Max(glyph.Height / 2 + 4, 6)) continue;
                if (glyph.Id != visible?.Id && (pos.x < X(glyph.Beat) - HitRadius(glyph) ||
                    pos.x > X(glyph.Beat + glyph.Span) + (glyph.Span > 0 ? 9 : HitRadius(glyph)))) continue;
                choices.Add(glyph);
            }
            if (choices.Count == 0) return;
            ShowWindow("겹친 항목 선택");
            foreach (var item in choices.OrderBy(g => g.Beat))
            {
                var title = MarkerTitle(item);
                var end = item.Span > 0 ? $" ~ {item.Beat + item.Span:0.###}" : "";
                var locked = item.Locked ? "   잠금" : "";
                var option = ActionButton(_modalBody, $"{title}    {item.Beat:0.###}{end}박{locked}", () =>
                {
                    HideWindow();
                    _doc.ChangeSelection(item.Id, false, false);
                    SelectionChanged();
                }, _doc.Selection.Contains(item.Id) ? "chosen" : null);
                if (item.Image) WithImage(option, SmallImage(item.Image, item.Uv, Color.white));
                else WithMarker(option, item.Icon, item.Color);
            }
        }

        private void Down(PointerDownEvent e)
        {
            if (_doc == null || _busy || _drag != Drag.None || e.target != _timeline) return;
            ClearMarkerPreview();
            _down = _pointer = e.localPosition;
            if (_down.x < Gutter)
            {
                if (!RhythmOnly && _down.y >= EventTop)
                {
                    if (StageTracks)
                    {
                        var lane = Mathf.Clamp((int)((_down.y - EventTop) / LaneHeight), 0, 5);
                        if (_artTab == ArtTab.Screen || lane == 5)
                        {
                            if (_artTab == ArtTab.Screen) _filter = FilterDefaults[lane];
                            SetArtTab(ArtTab.Screen);
                        }
                        else { _motion = (LayerProperty)lane; SetArtTab(ArtTab.Motion); }
                        _ui.Sound(UiSound.Step);
                    }
                    else
                    {
                        _ui.Press(Btn("Expand"), UiSound.Step);
                        ToggleTrackLayout();
                    }
                }
                return;
            }
            _timeline.Focus();
            _ui.Sound(e.clickCount == 2 ? UiSound.Add : UiSound.Push);
            AccentTimeline();
            _previousCursor = Cursor;
            _previousSelection.Clear();
            _previousSelection.UnionWith(_doc.Selection);
            _delta = 0;
            _moving = false;
            _dragToggle = e.ctrlKey || e.commandKey;
            _anchorId = null;
            if (e.button > 0 || e.altKey)
            {
                _leftOnDown = _doc.LeftBeat;
                _drag = Drag.Scroll;
            }
            else if (_down.y < NotesTop)
            {
                _game.Pause();
                _drag = _down.y < Ruler || _draft != null ? Drag.Seek : Drag.Range;
                Jump(Grid(At(_down.x)), false);
            }
            else if (_draft != null)
            {
                _game.Pause();
                Jump(Grid(At(_down.x)), false);
            }
            else if (Pick(_down) is { } glyph)
            {
                _game.Pause();
                // 여러 항목을 끌 때는 묶음을 유지하고, 제자리에서 놓을 때만 하나를 선택한다.
                var selected = _doc.Selection.Contains(glyph.Id);
                _selectOneOnRelease = selected && _doc.Selection.Count > 1 && !_dragToggle && !e.shiftKey;
                if (!selected || _dragToggle || e.shiftKey || glyph.Locked)
                    _doc.ChangeSelection(glyph.Id, _dragToggle, e.shiftKey);
                _anchorId = glyph.Id;
                _anchorBeat = glyph.Beat;
                var resize = glyph.Span > 0 && Abs(_down.x - X(glyph.Beat + glyph.Span)) < Min(8, DurationWidth(glyph) * .48f);
                if (_doc.Selection.Contains(glyph.Id) && !glyph.Locked)
                {
                    _drag = resize ? Drag.Resize : Drag.Move;
                    if (resize) _anchorBeat += glyph.Span;
                }
                if (e.clickCount == 2) Jump(glyph.Beat, false);
                SelectionChanged();
            }
            else if (e.clickCount == 2)
            {
                Jump(Grid(At(_down.x)), false);
                if (RhythmOnly)
                {
                    var lane = Clamp(FloorToInt((_down.y - NotesTop) / RhythmHeight), 0, 2);
                    AddNote(lane != 0, lane == 2 ? 2 : 0);
                }
                else if (_down.y < EventTop) AddNote(e.shiftKey);
                else if (StageTracks) AddInLane((int)((_down.y - EventTop) / LaneHeight));
                else if (SplitTracks) ShowCueTrack((CueTrack)Mathf.Clamp((int)((_down.y - EventTop) / LaneHeight), 0, 5));
                else ShowCues();
            }
            else
            {
                _drag = Drag.Box;
                if (!_dragToggle) _doc.Selection.Clear();
            }
            if (_drag != Drag.None)
            {
                _dragPointer = e.pointerId;
                _timeline.CapturePointer(e.pointerId);
            }
            e.StopPropagation();
        }

        private void DragPointer(PointerMoveEvent e)
        {
            if (_drag == Drag.None)
            {
                if (_doc != null && !RhythmOnly && !_busy && e.pointerType == UnityEngine.UIElements.PointerType.mouse)
                    ShowMarkerPreview(e.localPosition);
                return;
            }
            if (!_timeline.HasPointerCapture(e.pointerId)) return;
            var previous = Grid(At(_pointer.x));
            _pointer = e.localPosition;
            var change = (_pointer.x - _down.x) / _doc.Zoom;
            _moving |= (_pointer - _down).sqrMagnitude > 9;
            if (_moving && _drag != Drag.Box && !Approximately(previous, Grid(At(_pointer.x)))) _ui.Sound(UiSound.Tick);
            switch (_drag)
            {
                case Drag.Scroll:
                    _doc.LeftBeat = Max(-128, _leftOnDown - change);
                    break;
                case Drag.Seek:
                    Jump(Grid(At(_pointer.x)), false);
                    break;
                case Drag.Resize:
                case Drag.Move:
                    _delta = Grid(_anchorBeat + change) - _anchorBeat;
                    _status.text = $"{_anchorBeat + _delta:0.###}박으로 이동   ({_delta:+0.###;-0.###;0}박)";
                    break;
                case Drag.Range:
                    _status.text = $"범위   {Grid(At(_down.x)):0.###} ~ {Grid(At(_pointer.x)):0.###}박";
                    break;
            }
            InvalidateTimeline();
        }

        private void Up(PointerUpEvent e)
        {
            if (_drag == Drag.None || !_timeline.HasPointerCapture(e.pointerId)) return;
            _pointer = e.localPosition;
            var drag = _drag;
            _drag = Drag.None;
            _dragPointer = -1;
            _timeline.ReleasePointer(e.pointerId);
            if (drag == Drag.Scroll && e.button == 1 && !_moving) ShowOverlaps(_pointer);
            if (!_moving && _selectOneOnRelease && drag is Drag.Move or Drag.Resize)
            {
                _doc.ChangeSelection(_anchorId, false, false);
                SelectionChanged();
            }
            if (drag == Drag.Box)
            {
                var rect = SelectionRect;
                foreach (var g in _glyphs)
                {
                    if (g.Ghost || rect.xMax < X(g.Beat) - 4 || rect.xMin > X(g.Beat + g.Span) + 4 ||
                        g.Y < rect.yMin || g.Y > rect.yMax) continue;
                    if (_dragToggle && _doc.Selection.Contains(g.Id)) _doc.Selection.Remove(g.Id);
                    else _doc.Selection.Add(g.Id);
                }
                if (!_moving && !_dragToggle && _doc.Selection.Count == 0 && !StageTracks)
                {
                    _game.Pause();
                    Jump(Grid(At(_pointer.x)), false);
                    if (!RhythmOnly) SelectTab(Tab.Properties);
                }
                SelectionChanged(_doc.Selection.Count > 0);
            }
            if (_moving)
            {
                _ui.Sound(UiSound.Step);
                AccentTimeline();
                if (drag == Drag.Range)
                {
                    var a = Grid(At(Min(_down.x, _pointer.x)));
                    var b = Grid(At(Max(_down.x, _pointer.x)));
                    if (b - a >= .01f)
                    {
                        _doc.RangeStart = a;
                        _doc.RangeEnd = b;
                        _doc.Loop = true;
                        ApplyRange();
                    }
                }
                if (drag == Drag.Move && Abs(_delta) > .0001f)
                    Command(() => _doc.Move(Cursor, _delta));
                else if (drag == Drag.Resize && Abs(_delta) > .0001f)
                {
                    Edit("끝박 이동", (data, ids) =>
                    {
                        var n = data.pattern.Find(n => n.id == _anchorId);
                        if (n != null) n.durationBeats = Max(.05f, n.durationBeats + _delta);
                        var cue = data.events.Find(v => v.id == _anchorId);
                        if (cue != null) cue.durationBeats = Max(0, cue.durationBeats + _delta);
                    });
                }
            }
            _delta = 0;
            Status();
            InvalidateTimeline();
        }

        private void CancelPointer(PointerCancelEvent e)
        {
            if (e.pointerId == _dragPointer) CancelDrag();
        }

        private void LostCapture(PointerCaptureOutEvent e)
        {
            if (e.pointerId == _dragPointer) CancelDrag();
        }

        private void CancelDrag()
        {
            if (_drag == Drag.None) return;
            var drag = _drag;
            var pointer = _dragPointer;
            _drag = Drag.None;
            _dragPointer = -1;
            _delta = 0;
            _moving = false;
            if (pointer >= 0 && _timeline.HasPointerCapture(pointer)) _timeline.ReleasePointer(pointer);
            if (drag == Drag.Scroll) _doc.LeftBeat = _leftOnDown;
            if (drag is Drag.Range or Drag.Seek) Jump(_previousCursor, false);
            _doc.Selection.Clear();
            _doc.Selection.UnionWith(_previousSelection);
            SelectionChanged(false);
        }
    }
}
