using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        // Tools/Art/timeline-icons.cjs의 처음 20칸은 CueKind 순서다. 화면 효과와 레이어는 속성별로 나눈다.
        private const int CutIcon = 29, GuardIcon = 30, LockIcon = 31, EndIcon = 46, SplitIcon = 47;
        private Texture2D _symbols;
        private Glyph? _hoverMark;
        private VisualElement _markerPreview;
        private readonly List<Glyph> _noteMarks = new();
        private readonly List<(Glyph glyph, float x, float size, int count)> _eventMarks = new();

        private static int Symbol(LevelEvent e) => e.kind switch
        {
            CueKind.State when e.Checkpoint => (int)CueKind.Checkpoint,
            CueKind.Weather => e.preset switch
            {
                "Rain" => 20, "Petal" => 21, "Embers" => 22, "Mist" => 23, _ => (int)CueKind.Weather
            },
            CueKind.LayerMotion => 24 + (int)e.property,
            CueKind.PostProcess => 32 + (int)e.filter,
            CueKind.BossAnimation => (int)CueKind.BossPose,
            _ => (int)e.kind
        };

        private static string MarkerTitle(Glyph g)
        {
            var action = g.Dart ? $"속공 {g.Name}" : g.Name;
            if (string.IsNullOrEmpty(g.Detail)) return action;
            return g.Event ? $"{action} ({g.Detail})" : $"{g.Detail} ({action})";
        }

        private void LeaveTimeline(PointerLeaveEvent e) => ClearMarkerPreview();

        private void ClearMarkerPreview()
        {
            if (!_hoverMark.HasValue) return;
            _hoverMark = null;
            _markerPreview.style.display = DisplayStyle.None;
            Status();
        }

        // 크게 축소한 상태에서도 그림과 박을 읽을 수 있게 한다. 같은 항목 안에서 움직일 때는 다시 그리지 않는다.
        private void ShowMarkerPreview(Vector2 position)
        {
            if (position.x < Gutter || position.y < NotesTop || Pick(position) is not { } g)
            {
                ClearMarkerPreview();
                return;
            }
            if (_hoverMark?.Id == g.Id) return;
            _hoverMark = g;
            _markerPreview.style.display = DisplayStyle.Flex;
            _markerPreview.MarkDirtyRepaint();
            var beat = g.Span > 0 ? $"{g.Beat:0.###}~{g.Beat + g.Span:0.###}" : $"{g.Beat:0.###}";
            var hint = g.Locked ? "   [잠금]" : g.Span > 0 ? "   끝을 끌면 길이가 바뀝니다." : "";
            _status.text = $"{beat}박   {MarkerTitle(g)}{hint}";
        }

        private void PaintMarkerPreview(MeshGenerationContext context)
        {
            if (_hoverMark is not { } g) return;
            if (g.Image) Projectile(context, g, 18, 14, 28, 0);
            else Icon(context, g.Icon, 18, 14, 27, g.Color, 0);
        }

        private float DrawX(Glyph g) =>
            X(g.Beat + (_drag == Drag.Move && !g.Ghost && !g.Locked && _doc.Selection.Contains(g.Id) ? _delta : 0));

        private float DurationWidth(Glyph g) =>
            Max(0, g.Span + (_drag == Drag.Resize && g.Id == _anchorId ? _delta : 0)) * _doc.Zoom;

        // 겹친 항목 중 하나를 옮기는 동안에도 원래 자리에 남은 표식을 그린다.
        private int CompareOrder(Glyph a, Glyph b) =>
            a.Y == b.Y ? DrawX(a).CompareTo(DrawX(b)) : a.Y.CompareTo(b.Y);

        private static float HitRadius(Glyph g) => Max(9, g.Height * .5f + 1);

        private bool Stacked(Glyph a, Glyph b) => a.Y == b.Y && Abs(DrawX(a) - DrawX(b)) < 1;

        private float NoteSize(int i)
        {
            var g = _noteMarks[i];
            var size = g.Height;
            for (var j = i - 1; j >= 0 && g.Y == _noteMarks[j].Y; j--)
            {
                if (Stacked(g, _noteMarks[j])) continue;
                size = Min(size, DrawX(g) - DrawX(_noteMarks[j]));
                break;
            }
            for (var j = i + 1; j < _noteMarks.Count && g.Y == _noteMarks[j].Y; j++)
            {
                if (Stacked(g, _noteMarks[j])) continue;
                size = Min(size, DrawX(_noteMarks[j]) - DrawX(g));
                break;
            }
            return Max(6, size);
        }

        // 원본을 따라가야 하는 조각만 위쪽 선으로 잇는다. 아래쪽은 입력 박과 버티기 끝점을 위해 남긴다.
        private void SplitLinks(Painter2D p)
        {
            if (RhythmOnly || _draft != null || NoteHeight < 37) return;
            var rail = NotesTop + 5;
            foreach (var mark in _noteMarks)
            {
                var parent = _game.Chart.TargetWithId(mark.Id)?.Parent;
                if (parent?.Note.mechanic != Mechanic.Split) continue;
                var active = _doc.Selection.Contains(parent.Note.id);
                var delta = _drag == Drag.Move && active && _doc.CanChange(parent.Note) ? _delta : 0;
                var x = X(parent.Note.HitBeat + delta);
                var end = DrawX(mark);
                var left = Max(Gutter, x);
                var bright = active || _doc.Selection.Contains(mark.Id);
                var weight = bright ? 2 : 1;
                var color = Fade(Sustain, bright ? 1 : .56f);
                RectFill(p, left, rail, end - left, weight, color);
                var length = Max(4, mark.Y - rail - mark.Height * .5f);
                RectFill(p, x, rail, weight, length, color);
                RectFill(p, end, rail, weight, length, color);
                RectFill(p, end - 2, rail + length - 2, 5, 3, mark.Color);
            }
        }

        // 1/2박마다 짧은 눈금을 그린다. 길게 늘인 노트도 보이는 구간만 그린다.
        private void HoldLine(Painter2D p, float x, float y, float width, Color ink, bool ghost)
        {
            var left = Max(x, Gutter);
            var right = Min(x + width, _timeline.contentRect.width);
            RectFill(p, left, y - 4, right - left, 8, Dark);
            RectFill(p, left, y - 2, right - left, 4, ink);
            if (ghost || _doc.Zoom < 20) return;
            var interval = _doc.Zoom * .5f;
            var start = Max(1, CeilToInt((left - x) / interval));
            for (var i = start; x + i * interval < right - 5; i++)
                RectFill(p, x + i * interval - 1, y - 3, 2, 6, Color.white);
        }

        // 그림은 타임라인을 다시 그릴 때만 보낸다. 확대해도 음표 중심과 끝 손잡이의 박은 변하지 않는다.
        private void PaintMarkers(MeshGenerationContext context)
        {
            for (var i = 0; i < _noteMarks.Count; i++)
            {
                var g = _noteMarks[i];
                var start = i;
                // 같은 자리에 놓인 노트는 선택한 그림을 위에 두고 우클릭 목록에서 각각 고를 수 있다.
                while (i + 1 < _noteMarks.Count && Stacked(g, _noteMarks[i + 1]))
                {
                    var next = _noteMarks[++i];
                    if (_doc.Selection.Contains(next.Id)) g = next;
                }
                var x = DrawX(g);
                var y = g.Y;
                var size = NoteSize(i);
                var color = g.Ghost ? Fade(Neutral, .52f) : g.Color;
                if (start != i)
                {
                    var r = Min(9, size * .33f);
                    var p = context.painter2D;
                    var center = x - size * .32f;
                    var top = y - size * .52f;
                    RectFill(p, center - r, top - r, 2*r, 2*r, new Color32(178, 59, 69, 255));
                    RectFill(p, center - 1, top - r * .56f, 2, r * .74f, Color.white);
                    RectFill(p, center - 1, top + r * .38f, 2, 2, Color.white);
                }
                if (g.Span > 0)
                {
                    var length = DurationWidth(g);
                    var cap = Max(6, Min(19, Min(length * .65f, _doc.Zoom)));
                    Icon(context, EndIcon, x + length, y, cap, g.Ghost ? color : Attack);
                }

                // 좁은 곳은 무기보다 동작을 먼저 보여 준다. 분열 전 껍데기에는 베기나 방어를 붙이지 않는다.
                if (size >= 18 && g.Image)
                {
                    Projectile(context, g, x, y, size, Gutter);
                    if (size >= 19)
                        Icon(context, g.Icon, x + size * .32f, y + size * .27f, Min(16, size * .55f), color);
                }
                else Icon(context, g.Icon, x, y, size, color);
                if (g.Locked) Icon(context, LockIcon, x - size * .34f, y - size * .31f, 12, Color.white);
            }
            foreach (var (g, x, size, count) in _eventMarks)
            {
                var color = g.Ghost ? Fade(Neutral, .5f) : Color.Lerp(g.Color, Color.white, .18f);
                if (DrawX(g) < Gutter && !_doc.Selection.Contains(g.Id)) color.a = .8f;
                if (count > 1) Icon(context, g.Icon, x + 2, g.Y - 2, size, Fade(color, .45f));
                Icon(context, g.Icon, x, g.Y, size, color);
                if (g.Locked) Icon(context, LockIcon, x - size * .4f, g.Y + 3, 12, Color.white);
            }
        }

        private static void Projectile(MeshGenerationContext context, Glyph g, float x, float y, float size, float clip)
        {
            var w = g.Image.width * g.Uv.width;
            var h = g.Image.height * g.Uv.height;
            var scale = size / Max(w, h);
            Picture(context, g.Image, g.Uv, x, y, w * scale, h * scale,
                g.Ghost ? Fade(Color.white, .45f) : Color.white, clip);
        }

        private void Icon(MeshGenerationContext context, int index, float x, float y, float size, Color color, float clip = Gutter)
        {
            var uv = Tile(index, 6);
            Picture(context, _symbols, uv, x, y, size, size, color, clip);
        }

        private static void Picture(MeshGenerationContext context, Texture2D texture, Rect uv,
            float x, float y, float width, float height, Color32 color, float clip)
        {
            var left = x - width * .5f;
            var right = x + width * .5f;
            if (!texture || right <= clip || width <= 0 || height <= 0) return;
            if (left < clip)
            {
                uv.xMin = Lerp(uv.xMin, uv.xMax, (clip - left) / width);
                left = clip;
            }
            var top = y - height * .5f;
            var bottom = y + height * .5f;
#if UNITY_EDITOR
            // 그림 작업실은 파형 밑판과 그 위에 바뀔 PNG를 따로 받는다.
            if (Application.isBatchMode && context.visualElement.userData is System.Action<Texture2D, Rect, Rect, Color32> collect)
            {
                collect(texture, uv, Rect.MinMaxRect(left, top, right, bottom), color);
                return;
            }
#endif
            var data = context.Allocate(4, 6, texture);
            void Corner(float px, float py, float u, float v) => data.SetNextVertex(new Vertex
            {
                position = new Vector3(px, py, Vertex.nearZ), tint = color, uv = new Vector2(u, v)
            });
            Corner(left, top, uv.xMin, uv.yMax);
            Corner(right, top, uv.xMax, uv.yMax);
            Corner(right, bottom, uv.xMax, uv.yMin);
            Corner(left, bottom, uv.xMin, uv.yMin);
            data.SetNextIndex(0); data.SetNextIndex(1); data.SetNextIndex(2);
            data.SetNextIndex(2); data.SetNextIndex(3); data.SetNextIndex(0);
        }
    }
}
