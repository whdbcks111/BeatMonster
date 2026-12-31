using System;
using System.Collections.Generic;
using UnityEngine;

namespace _02.Scripts.Level
{
    // 원화가 놓인 사각형을 전투 좌표로 쓴다. 캔버스 가장자리에 더 그린 부분도 함께 표시한다.
    internal sealed class SpriteCanvas
    {
        [Serializable]
        private sealed class Catalog
        {
            public Entry[] frames = null;
        }

        [Serializable]
        private sealed class Entry
        {
            public string name = null;
            public int width = 0, height = 0, canvasWidth = 0, canvasHeight = 0;
            public int left = 0, bottom = 0, placedWidth = 0, placedHeight = 0, selectionPpu = 0;
        }

        private static Dictionary<string, SpriteCanvas> _catalog;
        private readonly int _canvasWidth, _canvasHeight;
        private readonly Vector2 _scale, _offset;
        private readonly Vector2 _selectionScale;
        private readonly float _selectionPpu;
        public readonly float Aspect;
        public readonly Vector4 Window;

        private SpriteCanvas(Entry entry)
        {
            _canvasWidth = entry.canvasWidth;
            _canvasHeight = entry.canvasHeight;
            var width = entry.placedWidth > 0 ? entry.placedWidth : entry.width;
            var height = entry.placedHeight > 0 ? entry.placedHeight : entry.height;
            Aspect = (float)entry.width / entry.height;
            _scale = new Vector2((float)_canvasWidth / width, (float)_canvasHeight / height);
            // PNG의 아래쪽이 UV 원점이고 전투 좌표의 아래쪽은 +Y다. 홀수 폭은 반 픽셀도 보존한다.
            _offset = new Vector2(((_canvasWidth - width) * .5f - entry.left) / width,
                (entry.bottom - (_canvasHeight - height) * .5f) / height);
            Window = new Vector4((float)entry.left / _canvasWidth, (float)entry.bottom / _canvasHeight,
                (float)width / _canvasWidth, (float)height / _canvasHeight);
            _selectionPpu = entry.selectionPpu > 0 ? entry.selectionPpu : 100;
            _selectionScale = new Vector2((float)entry.width / width, (float)entry.height / height);
        }

        // 이름은 내장 그림을 등록할 때만 읽는다. 사용자가 가져온 파일 이름으로 표를 조회하지 않는다.
        internal static SpriteCanvas Find(Texture2D image)
        {
            if (_catalog == null)
            {
                var data = Resources.Load<TextAsset>("BeatArt/CanvasFrames");
                var rows = JsonUtility.FromJson<Catalog>(data.text).frames;
                var lookup = new Dictionary<string, SpriteCanvas>(rows.Length, StringComparer.Ordinal);
                foreach (var entry in rows) lookup.Add(entry.name, new SpriteCanvas(entry));
                _catalog = lookup;
            }
            return _catalog.TryGetValue(image.name, out var layout) && layout.Matches(image) ? layout : null;
        }

        internal bool Matches(Texture2D image) =>
            image.width == _canvasWidth && image.height == _canvasHeight;

        internal Vector4 Region(Vector4 frame) => new(
            Window.x + Window.z * frame.x, Window.y + Window.w * frame.y,
            Window.z * frame.z, Window.w * frame.w);

        internal void Place(ref float x, ref float y, ref float width, ref float height, float angle)
        {
            var dx = _offset.x * width;
            var dy = _offset.y * height;
            if (angle == 0 || dx == 0 && dy == 0)
            {
                x += dx;
                y += dy;
            }
            else
            {
                var sin = Mathf.Sin(angle * Mathf.Deg2Rad);
                var cos = Mathf.Cos(angle * Mathf.Deg2Rad);
                x += dx * cos - dy * sin;
                y += dx * sin + dy * cos;
            }
            width *= _scale.x;
            height *= _scale.y;
        }

        // 선곡 화면만 SpriteRenderer의 월드 크기를 직접 쓴다. 발과 이름표는 기준 사각형에 맞춘다.
        internal void Selection(Sprite sprite, out Vector2 scale, out Vector2 offset, out float height)
        {
            scale = _selectionScale * (sprite.pixelsPerUnit / _selectionPpu);
            var foot = new Vector2((Window.x + Window.z * .5f) * _canvasWidth, Window.y * _canvasHeight);
            offset = Vector2.Scale(sprite.pivot - foot, scale) / sprite.pixelsPerUnit;
            height = Window.w * _canvasHeight * scale.y / sprite.pixelsPerUnit;
        }
    }
}
