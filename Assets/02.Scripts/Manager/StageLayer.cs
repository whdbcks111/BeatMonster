using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace _02.Scripts.Manager
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum LayerSlot { Original, Sky, Horizon, Distance, Floor, BehindActors, Foreground, Screen, Projectile, Particle, BossAnimation }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum LayerFit { Width, Height, Cover }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum SheetPlayback { Always, Loop, Once }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum LayerProperty { Position, Scale, Rotation, Opacity, Color }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum ScreenFilter
    {
        Exposure, Contrast, Saturation, Color, Vignette, Pixelate, Fringe, Glow, SoftFocus, Scanlines,
        Grain, Ripple, MosaicColors, Invert
    }

    [Serializable]
    public sealed partial class StageLayer
    {
        public string id = Guid.NewGuid().ToString("N");
        public string name = "새 레이어";
        public LayerSlot slot = LayerSlot.BehindActors;
        public string source;
        public string parentId;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public LayerFit fit;
        public bool hidden, locked, repeatX, repeatY, flipX, flipY;
        public float spinInterval;
        public bool keepOriginalTint = true;
        // 중심에서 오른쪽, 아래로 떨어진 거리와 너비는 화면 크기에 대한 백분율이다.
        public float x, y, width = 50, pivotX = .5f, pivotY = .5f;
        public float scaleX = 1, scaleY = 1, angle, opacity = 1;
        public float red = 1, green = 1, blue = 1;
        public float travel, velocityX, velocityY, spin;
        public int columns = 1, rows = 1, frames = 1;
        public float framesPerBeat = 1, startBeat;
        // 기존 시트는 시작 전에도 첫 칸이 보이고 박에 맞춰 반복한다.
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public SheetPlayback playback;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public float framesPerSecond;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool pixelArt;
        public string fileName;
        // 원본 경로는 파일을 연 동안만 기억한다. 레벨을 공유할 때 PC 경로가 따라가지 않는다.
        [NonSerialized] public string linkedPng;
        // PNG는 JSON에 한 번 넣는다. 이력에서는 같은 바이트 배열을 공유하고 교체 시 새 배열을 쓴다.
        [JsonProperty("png")] private byte[] _png;
        [JsonIgnore] public byte[] Picture => _png;
        [JsonIgnore] public bool IsOriginal => slot == LayerSlot.Original;

        public StageLayer Copy() => (StageLayer)MemberwiseClone();

        public void ReplacePicture(byte[] data, string label)
        {
            if (data != null) InspectPng(data, out _, out _);
            _png = data;
            linkedPng = null;
            fileName = data == null ? null : Path.GetFileName(label ?? "그림.png");
        }

        // -1은 표시하지 않는 구간이다. 화면을 멈추거나 되감아도 같은 박에서 같은 칸을 읽는다.
        public int SheetFrame(BeatClock clock, float beat, bool still = false)
        {
            if (beat < startBeat) return playback == SheetPlayback.Always ? 0 : -1;
            if (frames == 1 && playback != SheetPlayback.Once) return 0;
            var at = framesPerSecond > 0
                ? clock.Duration(startBeat, beat) * framesPerSecond
                : (beat - startBeat) * framesPerBeat;
            if (playback == SheetPlayback.Once && at >= frames - .0001f) return -1;
            if (still) return pixelArt ? frames / 6 : 0;
            return Mathf.FloorToInt(Mathf.Repeat(at, frames));
        }

        public Rect FrameUV(int frame) => new Rect((float)(frame % columns) / columns,
            1 - (frame / columns + 1f) / rows, 1f / columns, 1f / rows);

        public Vector2 FrameSize(float screenWidth, float screenHeight, float imageWidth, float imageHeight)
        {
            var ratio = imageWidth * rows / (imageHeight * columns);
            var basis = fit switch
            {
                LayerFit.Height => screenHeight * ratio,
                LayerFit.Cover => Mathf.Max(screenWidth, screenHeight * ratio),
                _ => screenWidth
            };
            var w = basis * width * .01f;
            return new Vector2(w, w / ratio);
        }

        // 보스 기술과 동작을 포함해 내장 그림을 전부 꺼낸 맵도 같은 한도를 지킨다.
        public const int MaxLayers = 256;
        public const long MaxPixels = 72L * 1024 * 1024;
        public const int MaxFileBytes = 16 * 1024 * 1024;
        private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        public static void InspectPng(byte[] data, out int width, out int height)
        {
            if (data == null || data.Length < 45 || data.Length > MaxFileBytes)
                throw new InvalidDataException("16MB 이하의 PNG 파일을 선택하세요.");
            for (var i = 0; i < Signature.Length; i++)
                if (data[i] != Signature[i]) throw new InvalidDataException("PNG 그림을 선택하세요.");
            int Read(int i) => (data[i] << 24) | (data[i + 1] << 16) | (data[i + 2] << 8) | data[i + 3];
            if (Read(8) != 13 || Read(12) != 0x49484452)
                throw new InvalidDataException("PNG의 크기 정보를 읽지 못했습니다.");
            width = Read(16);
            height = Read(20);
            if (width < 1 || height < 1 || width > 4096 || height > 4096)
                throw new InvalidDataException("그림의 가로와 세로는 각각 4096픽셀 이하여야 합니다.");
        }

        internal static Dictionary<string, StageLayer> Validate(List<StageLayer> layers)
        {
            if (layers == null || layers.Count > MaxLayers) throw new InvalidDataException($"레이어는 {MaxLayers}개까지 넣을 수 있습니다.");
            var seen = new Dictionary<string, StageLayer>();
            var originals = new HashSet<string>();
            long pixels = 0, bytes = 0;
            foreach (var l in layers)
            {
                if (l == null || string.IsNullOrWhiteSpace(l.id) || seen.ContainsKey(l.id) ||
                    (uint)l.fit > (uint)LayerFit.Cover || (uint)l.slot > (uint)LayerSlot.BossAnimation || (l.IsOriginal && !originals.Add(l.source)) ||
                    (string.IsNullOrWhiteSpace(l.source) && (l.IsOriginal || (l._png == null && string.IsNullOrEmpty(l.fileName)))))
                    throw new InvalidDataException("레이어 이름과 원본 그림이 겹치거나 빠졌는지 확인하세요.");
                seen.Add(l.id, l);
                if (l._png != null)
                {
                    InspectPng(l._png, out var w, out var h);
                    if (l.IsClip && (w < l.columns || h < l.rows))
                        throw new InvalidDataException($"{l.name} 그림의 픽셀 수보다 칸 수가 많습니다.");
                    bytes += l._png.Length;
                    pixels += (long)w * h;
                    if (bytes > 48 * 1024 * 1024 || pixels > MaxPixels)
                        throw new InvalidDataException($"레벨에 넣은 그림은 모두 합쳐 48MB와 {MaxPixels:N0}픽셀까지 지원합니다. 큰 그림을 줄여 주세요.");
                }
                if (!Level.Valid(l.x, -2000, 2000) || !Level.Valid(l.y, -2000, 2000) ||
                    !Level.Valid(l.width, .1f, 800) || !Level.Valid(l.pivotX, 0, 1) || !Level.Valid(l.pivotY, 0, 1) ||
                    !Level.Valid(l.angle, -36000, 36000) || !Level.Valid(l.scaleX, .001f, 30) || !Level.Valid(l.scaleY, .001f, 30) ||
                    !Level.Valid(l.opacity, 0, 1) || !Level.Valid(l.red, 0, 3) || !Level.Valid(l.green, 0, 3) || !Level.Valid(l.blue, 0, 3) ||
                    !Level.Valid(l.travel, -10, 10) || !Level.Valid(l.spin, -3600, 3600) || !Level.Valid(l.spinInterval, 0, 1024) ||
                    !Level.Valid(l.velocityX, -500, 500) || !Level.Valid(l.velocityY, -500, 500) ||
                    l.columns < 1 || l.columns > 64 || l.rows < 1 || l.rows > 64 || l.frames < 1 ||
                    l.frames > l.columns * l.rows || !Level.Valid(l.framesPerBeat, 0, 128) ||
                    (uint)l.playback > (uint)SheetPlayback.Once || !Level.Valid(l.framesPerSecond, 0, 240) ||
                    (l.playback == SheetPlayback.Once && l.framesPerSecond == 0 && l.framesPerBeat == 0) ||
                    !Level.Valid(l.startBeat, -1024, 10000000))
                    throw new InvalidDataException($"{l.name} 레이어의 위치와 크기, 색, 속도와 그림 칸 수를 확인하세요.");
                if (string.IsNullOrWhiteSpace(l.name)) l.name = "레이어";
            }
            foreach (var l in layers)
            {
                if (l.IsClip || l.trail != ProjectileTrail.Default || l.particleId != null) l.CheckClip(seen);
                var node = l;
                var depth = 0;
                while (!string.IsNullOrEmpty(node.parentId))
                {
                    if (node.IsOriginal || !seen.TryGetValue(node.parentId, out var next) || next.IsOriginal || next.IsClip ||
                        (next.slot == LayerSlot.Screen) != (l.slot == LayerSlot.Screen))
                        throw new InvalidDataException("같은 좌표계를 쓰는 새 레이어끼리 연결하세요. 화면에 고정한 그림끼리도 연결할 수 있습니다.");
                    if (next == l || ++depth >= layers.Count)
                        throw new InvalidDataException("레이어가 자기 자신을 따라가게 연결할 수 없습니다.");
                    node = next;
                }
            }
            return seen;
        }

        // 간격이 있으면 박의 처음에만 돌고 다음 박까지 멈춘다. 시곗바늘처럼 보이는 동작에 쓴다.
        public float SpinAt(float elapsed)
        {
            if (spinInterval < .001f) return elapsed * spin;
            var step = elapsed / spinInterval;
            var index = Mathf.Floor(step);
            return (index + Mathf.SmoothStep(0, 1, (step - index) * 5)) * spinInterval * spin;
        }
    }

    // 현재 박에 도달하기까지 누적된 프레임 수를 참조하지 않는다. 탐색과 반복 재생도 같은 결과를 낸다.
    public struct LayerPose
    {
        public Vector2 Position, Size;
        public float Angle;
        public Color Tint;

        public LayerPose(StageLayer layer)
        {
            Position = new Vector2(layer.x, layer.y);
            Size = new Vector2(layer.scaleX, layer.scaleY);
            Angle = layer.angle;
            Tint = new Color(layer.red, layer.green, layer.blue, layer.opacity);
        }

        public void Apply(LevelEvent e, float t, bool reduceMotion)
        {
            if (reduceMotion && e.property is LayerProperty.Position or LayerProperty.Rotation or LayerProperty.Scale)
                return;
            switch (e.property)
            {
                case LayerProperty.Position:
                    Position = Vector2.Lerp(Position, new Vector2(e.value, e.secondary), t);
                    break;
                case LayerProperty.Scale:
                    Size = Vector2.Lerp(Size, new Vector2(e.value, e.secondary), t);
                    break;
                case LayerProperty.Rotation: Angle = Mathf.Lerp(Angle, e.value, t); break;
                case LayerProperty.Opacity: Tint.a = Mathf.Lerp(Tint.a, e.value, t); break;
                case LayerProperty.Color: Tint = Color.Lerp(Tint, new Color(e.value, e.secondary, e.blue, Tint.a), t); break;
            }
        }
    }
}
