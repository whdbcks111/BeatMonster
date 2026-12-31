using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _02.Scripts.UI
{
    // 한 획을 되돌릴 때 4096px 그림 전체를 복사하지 않고, 지나간 32px 정사각형만 맞바꾼다.
    internal sealed class PaintBuffer : IDisposable
    {
        private const int Edge = 32;
        private const int MaxTiles = 8192;
        private sealed class Stroke : Dictionary<int, Color32[]> { }
        private readonly List<Stroke> _history = new();
        private Stroke _stroke;
        private int _index, _tileCount;
        private bool _changed, _trimmed;

        public Texture2D Texture { get; }
        public int Width => Texture.width;
        public int Height => Texture.height;
        public bool CanUndo => _index > 0;
        public bool CanRedo => _index < _history.Count;
        public bool Dirty => _trimmed || CanUndo || (_stroke != null && _stroke.Count != 0);

        public PaintBuffer(Texture2D source, bool blank)
        {
            Texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                name = "그림 편집", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Texture.SetPixels32(blank ? new Color32[source.width * source.height] : source.GetPixels32());
            Texture.Apply(false, false);
        }

        public void Dispose() => Object.Destroy(Texture);

        public bool Contains(Vector2 p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        // 화면 위에서 아래로 센 y를 텍스처의 행 번호로 한 번만 바꾼다.
        public Color32 Sample(Vector2 p)
        {
            if (!Contains(p)) return default;
            return Texture.GetPixelData<Color32>(0)[(Height - 1 - (int)p.y) * Width + (int)p.x];
        }

        public void Begin() => _stroke = new Stroke();

        private void Swap(Stroke stroke)
        {
            var data = Texture.GetPixelData<Color32>(0);
            var width = Width;
            var height = Height;
            foreach (var area in stroke)
            {
                var x = area.Key % width;
                var y = area.Key / width;
                for (var row = 0; row < Edge && y + row < height; row++)
                for (var col = 0; col < Edge && x + col < width; col++)
                {
                    var i = (height - 1 - y - row) * width + x + col;
                    var j = row * Edge + col;
                    var current = data[i];
                    data[i] = area.Value[j];
                    area.Value[j] = current;
                }
            }
            _changed = true;
        }

        public void Finish(bool cancel = false)
        {
            var stroke = _stroke;
            _stroke = null;
            if (stroke == null || stroke.Count == 0) return;
            if (cancel)
            {
                Swap(stroke);
                return;
            }
            while (_history.Count > _index)
            {
                _tileCount -= _history[^1].Count;
                _history.RemoveAt(_history.Count - 1);
            }
            _history.Add(stroke);
            _tileCount += stroke.Count;
            _index++;
            while (_index > 1 && (_tileCount > MaxTiles || _index > 80))
            {
                _tileCount -= _history[0].Count;
                _history.RemoveAt(0);
                _index--;
                _trimmed = true;
            }
        }

        public void Step(bool redo)
        {
            if (_stroke != null || !(redo ? CanRedo : CanUndo)) return;
            Swap(_history[redo ? _index++ : --_index]);
        }

        public void Flush()
        {
            if (!_changed) return;
            Texture.Apply(false, false);
            _changed = false;
        }

        // 선분에 가장 가까운 점을 구한다. 프레임 사이에 포인터가 멀리 이동해도 선이 끊기지 않는다.
        private static float DistanceSquared(float x, float y, Vector2 from, Vector2 line, float inverse)
        {
            var v = new Vector2(x, y) - from;
            var t = Mathf.Clamp01(Vector2.Dot(v, line) * inverse);
            return (v - line * t).sqrMagnitude;
        }

        public void Line(Vector2 from, Vector2 to, int diameter, Color32 ink, bool erase)
        {
            if (_stroke == null) return;
            var width = Width;
            var height = Height;
            var radius = diameter * .5f;
            if (diameter == 1)
            {
                from = new Vector2(Mathf.Floor(from.x) + .5f, Mathf.Floor(from.y) + .5f);
                to = new Vector2(Mathf.Floor(to.x) + .5f, Mathf.Floor(to.y) + .5f);
            }
            var line = to - from;
            var inv = line.sqrMagnitude == 0 ? 0 : 1f / line.sqrMagnitude;
            var left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - radius));
            var top = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - radius));
            var right = Mathf.Min(width, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + radius));
            var bottom = Mathf.Min(height, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + radius));
            if (right <= left || bottom <= top) return;
            var data = Texture.GetPixelData<Color32>(0);
            var max = radius + Edge * .71f;
            var min = Mathf.Max(.72f, radius);
            for (var y = top / Edge * Edge; y < bottom; y += Edge)
            for (var x = left / Edge * Edge; x < right; x += Edge)
            {
                if (DistanceSquared(x + Edge * .5f, y + Edge * .5f, from, line, inv) > max * max) continue;
                var key = y * width + x;
                if (!_stroke.TryGetValue(key, out var before))
                {
                    before = new Color32[Edge * Edge];
                    for (var row = 0; row < Edge && row + y < height; row++)
                    for (var col = 0; col < Edge && col + x < width; col++)
                        before[row * Edge + col] = data[(height - 1 - row - y) * width + x + col];
                    _stroke.Add(key, before);
                }
                var xEnd = Mathf.Min(x + Edge, right);
                var yEnd = Mathf.Min(y + Edge, bottom);
                for (var py = Mathf.Max(y, top); py < yEnd; py++)
                for (var px = Mathf.Max(x, left); px < xEnd; px++)
                {
                    var d = DistanceSquared(px + .5f, py + .5f, from, line, inv);
                    if (d > min * min) continue;
                    var at = (height - 1 - py) * width + px;
                    var old = before[(py - y) * Edge + px - x];
                    data[at] = erase ? default : Over(ink, old);
                }
            }
            _changed = true;
        }

        // 같은 획에서 여러 번 지나간 부분의 농도가 진해지지 않도록 획을 시작할 때의 색 위에 얹는다.
        private static Color32 Over(Color32 ink, Color32 baseColor)
        {
            if (ink.a == 255 || baseColor.a == 0) return ink;
            var a = ink.a / 255f;
            var b = baseColor.a / 255f * (1 - a);
            var alpha = a + b;
            if (alpha <= 0) return default;
            return new Color32((byte)Mathf.RoundToInt((ink.r * a + baseColor.r * b) / alpha),
                (byte)Mathf.RoundToInt((ink.g * a + baseColor.g * b) / alpha),
                (byte)Mathf.RoundToInt((ink.b * a + baseColor.b * b) / alpha),
                (byte)Mathf.RoundToInt(255 * alpha));
        }
    }
}
