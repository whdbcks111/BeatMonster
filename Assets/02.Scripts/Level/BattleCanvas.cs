using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _02.Scripts.Level
{
    // 화면 왼쪽 위가 원점인 전투 좌표. 카메라와 편집기 프리뷰가 같은 좌표에서 판정선을 사용한다.
    internal sealed class BattleCanvas : IDisposable
    {
        internal readonly struct Brush
        {
            public readonly float Role, Thickness, Glow, Cut, HoldOpacity, HoleRadius;
            public readonly bool Armor, Downward;
            public Brush(float role, float thickness, float glow, float arrival = 0, float cut = 0,
                float holdOpacity = 1, bool armor = false, float holeRadius = 0, bool downward = false)
            {
                Role = role;
                Thickness = thickness;
                Glow = Mathf.Min(2, glow * (1 + .36f * arrival));
                Cut = cut;
                HoldOpacity = holdOpacity;
                Downward = downward;
                Armor = armor;
                HoleRadius = holeRadius;
            }

            public Vector4 EdgeAt(float beat, float width, float height, Vector2 tiles)
            {
                if (Role <= 0) return new Vector4(Role, beat, 0, 0);
                // 손에 맺힐 때와 편집기에서 비율을 바꿀 때도 한 장의 짧은 변을 기준으로 굵기를 제한한다.
                var w = Mathf.Abs(width) / Mathf.Max(1, tiles.x);
                var h = Mathf.Abs(height) / Mathf.Max(1, tiles.y);
                var limit = Role >= 3 ? .082f : Role == 2 ? .064f : .053f;
                var radius = Mathf.Min(Thickness, Mathf.Min(w, h) * limit);
                return new Vector4(Role, beat, radius / w, radius / h);
            }
        }

        private static readonly int Ink = Shader.PropertyToID("_Ink");
        private static readonly int Flow = Shader.PropertyToID("_Flow");
        private static readonly int Edge = Shader.PropertyToID("_Edge");
        private static readonly int Detail = Shader.PropertyToID("_Detail");
        private static readonly int Accent = Shader.PropertyToID("_Accent");
        private static readonly int Frame = Shader.PropertyToID("_Frame");
        private static readonly int CanvasRect = Shader.PropertyToID("_CanvasRect");
        private static readonly int HoldBox = Shader.PropertyToID("_HoldBox");
        private static readonly Vector4 Whole = new(.5f, .5f, 1, 1);
        private readonly Dictionary<Texture2D, (int columns, int rows, Vector4[] bounds)> _holdFrames = new();
        private static readonly int Window = Shader.PropertyToID("_Window");
        private static readonly int RepeatCount = Shader.PropertyToID("_RepeatCount");
        public StageLayers Layers { get; }
        private static readonly Vector4 Full = new(0, 0, 1, 1);
        private readonly Camera _camera;
        private readonly Transform _container;
        private readonly Material _material;
        private readonly MaterialPropertyBlock _properties = new();
        private readonly int _firstOrder;
        private const int InitialLayers = 144;
        private readonly Dictionary<Texture2D, Sprite> _sprites = new(128);
        private readonly List<SpriteRenderer> _renderers = new(InitialLayers);
        private readonly Texture2D _block, _dot, _flare;
        private Vector3 _origin;
        private float _unit, _beat;
        private int _index;
        private WeatherMesh _weather;
        private bool _drawingWeather;
        private Vector4 _window;
        public float Width { get; private set; }
        public float Height { get; private set; }
        public float Saturation = 1;
        public bool Monochrome;
        public float Scale = 1;
        public Vector2 Offset;
        public Vector2 Pivot;

        public BattleCanvas(Camera camera, Transform host, int firstOrder = 10, int initialLayers = InitialLayers)
        {
            _camera = camera;
            _firstOrder = firstOrder;
            Layers = new StageLayers(this);
            _container = new GameObject("Battle stage").transform;
            _container.SetParent(host, true);
            _material = new Material(Resources.Load<Shader>("BeatArt/CombatInk"));
            _block = Texture("Block");
            _dot = Texture("Dot");
            _flare = Texture("Flare");
            for (var i = 0; i < initialLayers; i++) AddRenderer().enabled = false;
        }

        public static Texture2D Texture(string name) => Resources.Load<Texture2D>("BeatArt/" + name);

        public bool Begin(Vector2 min, Vector2 max, float beat)
        {
            _index = 0;
            _drawingWeather = false;
            _beat = beat;
            Scale = Saturation = 1;
            Offset = Pivot = Vector2.zero;
            if (!_camera || min.x >= max.x || min.y >= max.y) return false;
            var depth = -_camera.transform.position.z;
            _origin = _camera.ViewportToWorldPoint(new Vector3(min.x, max.y, depth));
            var end = _camera.ViewportToWorldPoint(new Vector3(max.x, min.y, depth));
            // 너비가 긴 편집기 창에서도 낙하 지점과 궁수가 체력 표시 아래에 들어오게 한다.
            _unit = Mathf.Min((end.x - _origin.x) / 950f, (_origin.y - end.y) / 408f);
            if (_unit < .000001f) return false;
            Width = (end.x - _origin.x) / _unit;
            Height = (_origin.y - end.y) / _unit;
            _window = new Vector4(min.x, min.y, max.x, max.y);
            _properties.SetVector(Window, _window);
            return true;
        }

        private SpriteRenderer AddRenderer()
        {
            var go = new GameObject("Layer");
            go.transform.SetParent(_container, false);
            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.shadowCastingMode = ShadowCastingMode.Off;
            sprite.receiveShadows = false;
            sprite.lightProbeUsage = LightProbeUsage.Off;
            sprite.sharedMaterial = _material;
            sprite.sortingOrder = _firstOrder + 2 * _renderers.Count;
            _renderers.Add(sprite);
            return sprite;
        }

        private SpriteRenderer Next()
        {
            if (_index >= _renderers.Count) AddRenderer();
            var view = _renderers[_index++];
            if (!view.enabled) view.enabled = true;
            return view;
        }

        internal Vector2 ViewportPoint(Vector2 point)
        {
            var p = (point - Pivot) * Scale + Pivot + Offset;
            return _camera.WorldToViewportPoint(_origin + new Vector3(p.x * _unit, -p.y * _unit, 0));
        }

        internal void Prepare(Texture2D image) => Quad(image);

        // 시트를 읽을 때 칸마다 한 번만 잰다. 픽셀 전체를 보관하거나 매 프레임 GPU에서 읽지 않는다.
        internal void PrepareHold(Texture2D image, int columns, int rows)
        {
            if (image.format != TextureFormat.RGBA32 && image.format != TextureFormat.ARGB32) return;
            var pixels = image.GetPixelData<byte>(0);
            var channel = image.format == TextureFormat.RGBA32 ? 3 : 0;
            var bounds = new Vector4[columns * rows];
            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                var x0 = column * image.width / columns;
                var x1 = (column + 1) * image.width / columns;
                var y0 = row * image.height / rows;
                var y1 = (row + 1) * image.height / rows;
                int left = x1, right = x0, bottom = y1, top = y0;
                for (var y = y0; y < y1; y++)
                {
                    var offset = (y * image.width + x0) * 4 + channel;
                    for (var x = x0; x < x1; x++, offset += 4)
                    {
                        if (pixels[offset] < 24) continue;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x + 1);
                        bottom = Math.Min(bottom, y);
                        top = Math.Max(top, y + 1);
                    }
                }
                bounds[row * columns + column] = right > left && top > bottom
                    ? new Vector4((left + right - 2 * x0) * .5f / (x1 - x0), (bottom + top - 2 * y0) * .5f / (y1 - y0),
                        (float)(right - left) / (x1 - x0), (float)(top - bottom) / (y1 - y0))
                    : Whole;
            }
            _holdFrames[image] = (columns, rows, bounds);
        }

        private static Vector4 HoldFraming(Vector4 box)
        {
            // 내장 돌진과 준비 자세는 여백까지 맞춰 그렸다. 한쪽이 20%를 넘는 그림에서만
            // 조금씩 기준을 옮겨 시트의 연속된 두 칸 사이에 테두리가 갑자기 뛰지 않게 한다.
            var margin = Mathf.Max(Mathf.Abs(box.x - .5f) + .5f * (1 - box.z), Mathf.Abs(box.y - .5f) + .5f * (1 - box.w));
            if (margin <= .2f) return Whole;
            if (margin >= .35f) return box;
            return Vector4.Lerp(Whole, box, Mathf.SmoothStep(0, 1, (margin - .2f) / .15f));
        }

        private Vector4 HoldBounds(Texture2D image, Vector4 frame)
        {
            if (!_holdFrames.TryGetValue(image, out var grid)) return Whole;
            var col = Mathf.Clamp(Mathf.RoundToInt(frame.x * grid.columns), 0, grid.columns - 1);
            var row = Mathf.Clamp(Mathf.RoundToInt(frame.y * grid.rows), 0, grid.rows - 1);
            var box = grid.bounds[row * grid.columns + col];
            // 원래 그림에서 잘라 쓰던 한 부분만 교체한 경우에도 현재 표시 사각형으로 환산한다.
            if (grid.columns != 1 || grid.rows != 1 || frame == Full) return HoldFraming(box);
            var lo = Mathf.Clamp01((box.x - box.z * .5f - frame.x) / frame.z);
            var hi = Mathf.Clamp01((box.x + box.z * .5f - frame.x) / frame.z);
            var low = Mathf.Clamp01((box.y - box.w * .5f - frame.y) / frame.w);
            var high = Mathf.Clamp01((box.y + box.w * .5f - frame.y) / frame.w);
            return hi > lo && high > low ? HoldFraming(new Vector4((lo + hi) * .5f, (low + high) * .5f, hi - lo, high - low)) : Whole;
        }

        internal void Forget(Texture2D image)
        {
            _holdFrames.Remove(image);
            if (_sprites.TryGetValue(image, out var sprite))
            {
                _sprites.Remove(image);
                Object.Destroy(sprite);
            }
        }

        private Sprite Quad(Texture2D image)
        {
            if (_sprites.TryGetValue(image, out var cached)) return cached;
            // 원본의 피벗과 타이트 메시를 쓰면 그림마다 잘리는 발광 범위가 달라진다.
            var sprite = Sprite.Create(image, new Rect(0, 0, image.width, image.height),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            _sprites.Add(image, sprite);
            return sprite;
        }

        public Vector2 Fit(Texture2D image, float width, float height)
        {
            var aspect = Layers.Aspect(image);
            var h = Mathf.Min(height, Mathf.Abs(width) / aspect);
            return new Vector2(Mathf.Sign(width) * h * aspect, h);
        }

        public void Prop(Texture2D image, float x, float y, float maxWidth, float maxHeight, Color tint,
            float angle = 0, bool grounded = false)
        {
            if (!image) return;
            var size = Fit(image, maxWidth, maxHeight);
            Draw(image, x, grounded ? y - size.y * .5f : y, size.x, size.y, tint, angle);
        }

        public void Draw(Texture2D image, float x, float y, float width, float height, Color tint,
            float angle = 0, Brush brush = default, Vector4 frame = default, float hit = 0,
            Vector2 tiles = default, bool own = false)
        {
            if (!image) return;
            var canvas = own ? null : Layers.CanvasFor(image);
            if (!own && Layers.HasReplacements &&
                !Layers.Replace(ref image, ref x, ref y, ref width, ref height, ref angle, ref tint, ref frame, ref tiles)) return;
            if (tint.a <= .001f || Mathf.Abs(width) < .005f || Mathf.Abs(height) < .005f) return;
            var logicalWidth = width;
            var logicalHeight = height;
            var window = Full;
            if (frame.z == 0) frame = Full;
            if (canvas != null)
            {
                // 한 장은 새 캔버스 끝까지 그린다. 원화의 일부만 쓰는 조각은 자르는 위치만 옮긴다.
                if (frame == Full)
                {
                    window = canvas.Window;
                    canvas.Place(ref x, ref y, ref width, ref height, angle);
                }
                else frame = canvas.Region(frame);
            }
            var pos = (new Vector2(x, y) - Pivot) * Scale + Pivot + Offset;
            // 긴 탄은 앞쪽의 두 겹 테두리가 그림 여백에서 잘리지 않게 한다.
            var padding = brush.Role >= 3 ? 2f : brush.Role > 0 ? 1.5f : 1f;
            var radius = Mathf.Max(Mathf.Abs(width), Mathf.Abs(height)) * .72f * Scale * padding;
            if (pos.x < -radius || pos.x > Width + radius || pos.y < -radius || pos.y > Height + radius) return;

            var view = Next();
            var sprite = Quad(image);
            if (view.sprite != sprite) view.sprite = sprite;
            var tr = view.transform;
            tr.SetPositionAndRotation(_origin + new Vector3(pos.x * _unit, -pos.y * _unit, 0),
                Quaternion.Euler(0, 0, -angle));
            var k = 100f * Scale * _unit * padding;
            tr.localScale = new Vector3(k * width / image.width, k * height / image.height, 1);

            _properties.SetColor(Ink, tint);
            _properties.SetVector(Edge, brush.EdgeAt(_beat, logicalWidth, logicalHeight, tiles));
            _properties.SetVector(Detail, new Vector4(brush.Glow, brush.Cut, Monochrome ? 0 : Saturation, hit));
            var accent = new Vector4(0, brush.Armor ? 1 : 0, brush.HoleRadius, 0);
            _properties.SetVector(CanvasRect, window);
            if (brush.Role == 3)
            {
                _properties.SetVector(HoldBox, HoldBounds(image, window == Full ? frame : window));
                // 그림이 회전해도 검이 있는 쪽을 앞면으로 둔다. 철창은 아래가 앞면이다.
                var radians = (angle + (brush.Downward ? 90 : 0)) * Mathf.Deg2Rad;
                var dx = Mathf.Cos(radians) * logicalWidth;
                var dy = Mathf.Sin(radians) * logicalHeight;
                var span = Mathf.Abs(dx) + Mathf.Abs(dy);
                accent = new Vector4(brush.HoldOpacity, dx / span, 0, dy / span);
            }
            _properties.SetVector(Accent, accent);
            _properties.SetVector(Frame, frame);
            _properties.SetVector(RepeatCount, new Vector4(tiles.x, tiles.y, 0, 0));
            view.SetPropertyBlock(_properties);
        }

        public void Dot(float x, float y, float w, float h, Color color, float angle = 0) =>
            Draw(_dot, x, y, w, h, color, angle);

        public void Light(float x, float y, float w, float h, Color color, float angle = 0) =>
            Draw(_flare, x, y, w, h, color, angle);

        internal enum Stream { Water = -2, Fire = -3, ArmUp = -4, ArmDown = -5 }

        // 화면과 무관한 전투 좌표로 너비와 길이를 넘긴다. 원점은 오른쪽, 검 쪽은 왼쪽이다.
        internal void DrawStream(Stream type, Vector2 source, Vector2 end, float width, float alpha, float phase, float release = 0)
        {
            var axis = source - end;
            var distance = axis.magnitude;
            if (distance < 3 || alpha <= .01f) return;
            var center = (source + end) * .5f;
            _properties.SetVector(Flow, new Vector4(distance, phase, Mathf.Min(width, 41), release));
            Draw(_block, center.x, center.y, distance, 168, new Color(1, 1, 1, alpha),
                Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg, new Brush((int)type, 0, 0), own: true);
        }

        public void Line(Vector2 start, Vector2 end, float width, Color color)
        {
            var center = (start + end) / 2;
            var delta = end - start;
            Draw(_block, center.x, center.y, delta.magnitude + .5f, width, color,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        public void Fill(float x, float y, float w, float h, Color color) =>
            Draw(_block, x + w / 2, y + h / 2, w, h, color);

        // 스프라이트 사이의 홀수 순번 하나를 날씨에 쓴다. 화면 이동과 확대는 다른 그림과 같다.
        internal WeatherMesh Weather
        {
            get
            {
                if (_drawingWeather) return _weather;
                _weather ??= new WeatherMesh(_container);
                var shift = Pivot * (1 - Scale) + Offset;
                var position = _origin + new Vector3(shift.x, -shift.y, 0) * _unit;
                _weather.Begin(_firstOrder + 2 * _index - 1, position, _unit * Scale, _window,
                    Monochrome ? 0 : Saturation);
                _drawingWeather = true;
                return _weather;
            }
        }

        public void End()
        {
            _weather?.End(_drawingWeather);
            for (var i = _index; i < _renderers.Count && _renderers[i].enabled; i++) _renderers[i].enabled = false;
        }

        public void Dispose()
        {
            _weather?.Dispose();
            _holdFrames.Clear();
            if (_container) Object.Destroy(_container.gameObject);
            foreach (var sprite in _sprites.Values) Object.Destroy(sprite);
            Object.Destroy(_material);
        }
    }
}
