using System;
using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;

namespace _02.Scripts.Level
{
    internal sealed class StageLayers
    {
        private sealed class Item
        {
            public StageLayer Layer;
            public Texture2D Texture;
            public LayerPose Pose;
            public Vector4 Frame;
            public Vector2 Center, Across, Down;
            public bool HasHandles;
            public Item Parent;
            public Vector2 Shift, Size;
            public float Angle, Alpha;
            public bool Drawn, Resolved, Hidden;
        }

        private readonly BattleCanvas _canvas;
        private readonly Dictionary<Texture2D, Item> _replace = new();
        private readonly Dictionary<Texture2D, SpriteCanvas> _canvases = new();
        private readonly Dictionary<string, Item> _ids = new();
        private readonly List<Item> _stack = new();
        private readonly List<LevelEvent> _events = new();
        private float _beat, _travel;
        private bool _still;
        private BeatClock _clock;
        private byte[] _originalCog;
        internal bool CustomCog { get; private set; }
        public string DragId;
        public Vector2 DragDelta;
        public float DragScale = 1, DragRotation;
        public float Zoom => _canvas.Scale;
        public bool Enabled { get; private set; } = true;
        public bool HasReplacements => Enabled && _replace.Count > 0;
        // 편집용 맵도 같은 자리에 둔 한 장짜리 PNG라면 기둥과 빗장을 원래대로 그린다.
        internal bool SameLayout(Texture2D image)
        {
            if (!HasReplacements || !_replace.TryGetValue(image, out var item)) return true;
            return !item.Hidden && item.Texture && item.Frame.z == 0 && item.Shift == Vector2.zero &&
                item.Size == Vector2.one && Approximately(item.Angle, 0) && item.Alpha > .99f;
        }

        public StageLayers(BattleCanvas canvas) => _canvas = canvas;

        internal void Register(Texture2D image, Texture2D original = null)
        {
            if (_canvases.ContainsKey(image)) return;
            var canvas = SpriteCanvas.Find(original ? original : image);
            if (canvas != null) _canvases.Add(image, canvas);
        }

        // 예전 맵의 PNG와 직접 만든 시트는 그 파일의 크기와 칸을 쓴다.
        // 원래 자리에 같은 규격의 PNG를 덧그렸을 때만 내장 원화의 기준점을 이어받는다.
        internal SpriteCanvas CanvasFor(Texture2D image)
        {
            if (!_canvases.TryGetValue(image, out var canvas)) return null;
            if (!HasReplacements || !_replace.TryGetValue(image, out var item) || !item.Texture)
                return canvas;
            return item.Layer.columns == 1 && item.Layer.rows == 1 && canvas.Matches(item.Texture)
                ? canvas : null;
        }

        private bool IsOriginalCog(StageLayer layer, Texture2D picture, Texture2D source)
        {
            if (layer.columns != 1 || layer.rows != 1 || !picture) return false;
            if (picture.width == source.width && picture.height == source.height)
                return layer.Picture.AsSpan().SequenceEqual(_originalCog ??= StageArtwork.Export(source));

            // 버전 20에서 내보낸 원본만 예외로 둔다. 같은 크기로 직접 그린 톱니의 중앙은 자르지 않는다.
            if (picture.width != 366 || picture.height != 368 || layer.Picture.Length != 216040) return false;
            using var hash = System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(layer.Picture)) == "oOJ43uGrX02IKZ6Wz+ZwWQpoOMQ6vTM7ckVSHpA0iRY=";
        }

        public void Bind(BeatChart chart, StageArtwork images)
        {
            _clock = chart.Clock;
            _replace.Clear();
            CustomCog = false;
            _ids.Clear();
            _events.Clear();
            foreach (var e in chart.Cues) if (e.kind == CueKind.LayerMotion) _events.Add(e);
            var index = 0;
            foreach (var l in chart.Level.layers)
            {
                if (l.IsClip) continue;
                if (index == _stack.Count) _stack.Add(new Item());
                var item = _stack[index++];
                item.Layer = l;
                item.Texture = images.Picture(l);
                item.Pose = new LayerPose(l);
                item.Drawn = false;
                _ids.Add(l.id, item);
                if (!l.IsOriginal || images.Source(l.source) is not { } source) continue;
                _replace[source.Texture] = item;
                if (l.source == BattleStage.Cog && l.Picture != null)
                    CustomCog = !IsOriginalCog(l, item.Texture, source.Texture);
            }
            // 예전 맵은 두 역할의 그림을 한꺼번에 교체했다. 새 그림을 따로 지정하면 그쪽이 우선이다.
            foreach (var (original, variant) in images.Variants)
                if (_replace.TryGetValue(original, out var replacement))
                    _replace.TryAdd(variant, replacement);
            if (index < _stack.Count) _stack.RemoveRange(index, _stack.Count - index);
            foreach (var item in _stack)
                item.Parent = string.IsNullOrEmpty(item.Layer.parentId) ? null : _ids[item.Layer.parentId];
        }

        public bool TryCenter(string id, out Vector2 center)
        {
            center = new Vector2(.5f, .5f);
            if (!Enabled || id == null || !_ids.TryGetValue(id, out var item) || !item.Drawn) return false;
            center = item.Center;
            return true;
        }

        public bool TryAxes(string id, out Vector2 across, out Vector2 down, out float direction)
        {
            across = down = Vector2.zero;
            direction = 1;
            if (!Enabled || id == null || !_ids.TryGetValue(id, out var item) || !item.Drawn || !item.HasHandles)
                return false;
            across = item.Across;
            down = item.Down;
            if (item.Parent != null && item.Parent.Size.x * item.Parent.Size.y < 0) direction = -1;
            return true;
        }

        public LayerPose Current(StageLayer layer) =>
            _ids.TryGetValue(layer.id, out var item) ? item.Pose : new LayerPose(layer);

        public void Evaluate(float beat, float travel, PreviewMix mix)
        {
            Enabled = !mix.BypassLayers && mix.Enabled(CueTrack.Background);
            if (!Enabled || _stack.Count == 0) return;
            _still = mix.ReduceMotion;
            _beat = beat;
            _travel = travel;
            foreach (var item in _stack)
            {
                item.Drawn = item.Resolved = false;
                var l = item.Layer;
                item.Pose = new LayerPose(l);
                item.Frame = default;
                var frame = l.SheetFrame(_clock, beat, _still);
                item.Hidden = l.hidden || frame < 0;
                if (l.columns * l.rows > 1 && !item.Hidden)
                {
                    var uv = l.FrameUV(frame);
                    item.Frame = new Vector4(uv.x, uv.y, uv.width, uv.height);
                }
            }
            foreach (var e in _events)
            {
                if (e.TriggerBeat > beat) break;
                if (_ids.TryGetValue(e.layerId, out var item))
                    item.Pose.Apply(e, StageEffects.Progress(e, beat), _still);
            }
            if (DragId != null && _ids.TryGetValue(DragId, out var active))
            {
                active.Pose.Position += DragDelta;
                active.Pose.Size *= DragScale;
                active.Pose.Angle += DragRotation;
            }
            foreach (var item in _stack) Resolve(item);
        }

        private static Vector2 Turn(Vector2 v, float angle)
        {
            if (angle == 0) return v;
            var a = angle * Deg2Rad;
            var s = Sin(a);
            var c = Cos(a);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        // 그리는 순서와 연결 순서를 분리한다. 자식 그림을 부모 뒤에 놓아도 같은 박의 값을 쓴다.
        private void Resolve(Item item)
        {
            if (item.Resolved) return;
            var l = item.Layer;
            var p = item.Pose;
            var elapsed = _still ? 0 : Max(0, _beat - l.startBeat);
            var x = (p.Position.x + l.velocityX * elapsed) * .01f * _canvas.Width - _travel * StageTravel.UnitsPerBeat * l.travel;
            var y = (p.Position.y + l.velocityY * elapsed) * .01f * _canvas.Height;
            item.Shift = new Vector2(x, y);
            item.Size = new Vector2(p.Size.x * (l.flipX ? -1 : 1), p.Size.y * (l.flipY ? -1 : 1));
            item.Angle = p.Angle + l.SpinAt(elapsed);
            item.Alpha = p.Tint.a;
            var parent = item.Parent;
            if (parent != null)
            {
                Resolve(parent);
                item.Shift = parent.Shift + Turn(Vector2.Scale(item.Shift, parent.Size), parent.Angle);
                item.Size = Vector2.Scale(item.Size, parent.Size);
                float Limit(float scale) => Sign(scale) * Clamp(Abs(scale), .001f, 30);
                item.Size = new Vector2(Limit(item.Size.x), Limit(item.Size.y));
                item.Angle = parent.Angle + (parent.Size.x * parent.Size.y < 0 ? -item.Angle : item.Angle);
                item.Alpha *= parent.Alpha;
                item.Hidden |= parent.Hidden;
            }
            item.Resolved = true;
        }

        public Vector2 LocalDelta(string id, Vector2 delta)
        {
            if (!_ids.TryGetValue(id, out var item) || item.Parent == null) return delta;
            var parent = item.Parent;
            var v = Turn(new Vector2(delta.x * _canvas.Width, delta.y * _canvas.Height), -parent.Angle);
            return new Vector2(v.x / (_canvas.Width * parent.Size.x), v.y / (_canvas.Height * parent.Size.y));
        }

        private void Transform(Item item, ref float x, ref float y, ref float w, ref float h, ref float angle,
            ref Color tint, ref Vector4 frame, ref Vector2 tiles, bool tiled = false)
        {
            var l = item.Layer;
            var p = item.Pose;
            var oldW = w;
            var oldH = h;
            w *= item.Size.x;
            h *= item.Size.y;
            angle += item.Angle;
            x += item.Shift.x;
            y += item.Shift.y;
            var a = angle * Deg2Rad;
            var sin = Sin(a);
            var cos = Cos(a);
            var dx = (.5f - l.pivotX) * w;
            var dy = (.5f - l.pivotY) * h;
            var pivot = new Vector2(x, y);
            if (l.IsOriginal)
            {
                x -= (.5f - l.pivotX) * oldW;
                y -= (.5f - l.pivotY) * oldH;
            }
            x += dx * cos - dy * sin;
            y += dx * sin + dy * cos;
            if (!l.keepOriginalTint) tint = new Color(1, 1, 1, tint.a);
            p.Tint.a = item.Alpha;
            tint *= p.Tint;
            if (item.Frame.z > 0) frame = item.Frame;
            RepeatTiles(tiled || l.repeatX, l.repeatY, cos, sin, ref x, ref y, ref w, ref h, ref tiles);
            if (l.IsOriginal || tiled || l.repeatX || l.repeatY) pivot = new Vector2(x, y);
            var center = (pivot - _canvas.Pivot) * _canvas.Scale + _canvas.Pivot + _canvas.Offset;
            item.Center = new Vector2(center.x / _canvas.Width, center.y / _canvas.Height);
            item.HasHandles = !l.IsOriginal && !tiled && !l.repeatX && !l.repeatY;
            if (item.HasHandles)
            {
                var sx = w * _canvas.Scale;
                var sy = h * _canvas.Scale;
                item.Across = new Vector2(sx * cos / _canvas.Width, sx * sin / _canvas.Height);
                item.Down = new Vector2(-sy * sin / _canvas.Width, sy * cos / _canvas.Height);
            }
            item.Drawn = true;
        }

        // 재생선이 움직여도 표식은 해당 노트가 닿는 박의 그림을 유지한다. 무대의 위치와 선택 영역은 건드리지 않는다.
        internal Texture2D TimelineImage(Texture2D original, float beat, ref Rect uv)
        {
            var replaced = _replace.TryGetValue(original, out var item) && item.Texture;
            if (replaced && item.Layer.columns * item.Layer.rows > 1)
                uv = item.Layer.FrameUV(Mathf.Max(0, item.Layer.SheetFrame(_clock, beat)));
            else if (_canvases.TryGetValue(original, out var canvas) && (!replaced || canvas.Matches(item.Texture)))
            {
                var region = canvas.Region(new Vector4(uv.x, uv.y, uv.width, uv.height));
                uv = new Rect(region.x, region.y, region.z, region.w);
            }
            return replaced ? item.Texture : original;
        }

        // 공식 그림을 교체했으면 새 그림의 한 칸이 기준이다. 사용자가 지정한 배율과 뒤집기는 Transform에서 따로 적용한다.
        public float Aspect(Texture2D image, Vector4 frame = default)
        {
            if (!image) return 1;
            var canvas = CanvasFor(image);
            if (HasReplacements && _replace.TryGetValue(image, out var item) && item.Texture)
            {
                image = item.Texture;
                if (item.Frame.z > 0) frame = item.Frame;
            }
            var ratio = canvas?.Aspect ?? (float)image.width / image.height;
            return frame.z > 0 && frame.w > 0 ? ratio * frame.z / frame.w : ratio;
        }

        public bool Replace(ref Texture2D image, ref float x, ref float y, ref float width, ref float height,
            ref float angle, ref Color tint, ref Vector4 frame, ref Vector2 tiles)
        {
            if (!_replace.TryGetValue(image, out var item)) return true;
            if (item.Hidden || !item.Texture) return false;
            image = item.Texture;
            Transform(item, ref x, ref y, ref width, ref height, ref angle, ref tint, ref frame, ref tiles);
            return true;
        }

        // 내장 배경도 꺼낸 PNG와 같은 사각형 안에서 반복한다. 반투명한 그림을 포개면 경계가 짙어진다.
        private void RepeatTiles(bool repeatX, bool repeatY, float cos, float sin,
            ref float x, ref float y, ref float w, ref float h, ref Vector2 tiles)
        {
            if (!repeatX && !repeatY) return;
            var cx = _canvas.Width * .5f - x;
            var cy = _canvas.Height * .5f - y;
            var band = (_canvas.Width + _canvas.Height) * 1.9f;
            if (repeatX && Abs(w) > .001f)
            {
                var offset = Round((cx * cos + cy * sin) / w) * w;
                x += offset * cos;
                y += offset * sin;
                tiles.x = 1 + 2 * Ceil(band * .5f / Abs(w));
                w *= tiles.x;
            }
            if (repeatY && Abs(h) > .001f)
            {
                var offset = Round((cy * cos - cx * sin) / h) * h;
                x -= offset * sin;
                y += offset * cos;
                tiles.y = 1 + 2 * Ceil(band * .5f / Abs(h));
                h *= tiles.y;
            }
        }

        public void DrawTile(Texture2D image, float offset, float h, float top, Color tint)
        {
            if (!image) return;
            // 반복 바닥은 PNG를 교체해도 이미 맞춰 둔 시작점과 타일의 간격을 유지한다.
            var w = Abs(h) * image.width / image.height;
            var x = w * .5f - offset;
            var y = top + h * .5f;
            var angle = 0f;
            var frame = Vector4.zero;
            var tiles = Vector2.zero;
            if (HasReplacements && _replace.TryGetValue(image, out var item))
            {
                if (item.Hidden || !item.Texture) return;
                image = item.Texture;
                Transform(item, ref x, ref y, ref w, ref h, ref angle, ref tint, ref frame, ref tiles, true);
            }
            else
            {
                RepeatTiles(true, false, 1, 0, ref x, ref y, ref w, ref h, ref tiles);
            }
            _canvas.Draw(image, x, y, w, h, tint, angle, frame: frame, tiles: tiles, own: true);
        }

        public void Draw(LayerSlot slot)
        {
            if (!Enabled || _stack.Count == 0) return;
            var scale = _canvas.Scale;
            var offset = _canvas.Offset;
            if (slot == LayerSlot.Screen)
            {
                _canvas.Scale = 1;
                _canvas.Offset = Vector2.zero;
            }
            foreach (var item in _stack)
            {
                var l = item.Layer;
                if (l.slot != slot || item.Hidden || !item.Texture) continue;
                var x = _canvas.Width * .5f;
                var y = _canvas.Height * .5f;
                var size = l.FrameSize(_canvas.Width, _canvas.Height, item.Texture.width, item.Texture.height);
                var w = size.x;
                var h = size.y;
                var tint = Color.white;
                var frame = item.Frame;
                var tiles = Vector2.zero;
                var angle = 0f;
                Transform(item, ref x, ref y, ref w, ref h, ref angle, ref tint, ref frame, ref tiles);
                _canvas.Draw(item.Texture, x, y, w, h, tint, angle, frame: frame, tiles: tiles, own: true);
            }
            _canvas.Scale = scale;
            _canvas.Offset = offset;
        }
    }
}
