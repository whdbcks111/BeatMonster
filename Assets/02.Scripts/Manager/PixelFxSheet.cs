using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace _02.Scripts.Manager
{
    // PixelFX의 고정 격자를 기존 레이어로 옮긴다. 저장 뒤에는 JSON이나 외부 도구가 필요 없다.
    public static class PixelFxSheet
    {
        internal const string BladeImage = "PixelFX/blade-lock";
        // 전투에서 파일을 다시 열지 않는다. 검사에서 내보낸 JSON과 대조한다.
        public static StageLayer BladeLock() => new()
        {
            source = BladeImage, name = "검을 맞댄 불씨", slot = LayerSlot.Foreground,
            columns = 4, rows = 4, frames = 16, framesPerSecond = 24, pixelArt = true,
            fit = LayerFit.Height, width = 14
        };

        internal const string HurtImage = "PixelFX/crit-hit";
        public static StageLayer Hurt() => new()
        {
            source = HurtImage, name = "피격 불꽃", slot = LayerSlot.Foreground,
            columns = 5, rows = 6, frames = 28, framesPerSecond = 30, pixelArt = true,
            fit = LayerFit.Height, width = 22, pivotX = 84f / 216, pivotY = 106f / 136,
            playback = SheetPlayback.Once
        };

        private const int JsonLimit = 2 * 1024 * 1024;

        public static StageLayer Read(string path, float beat)
        {
            var file = new FileInfo(path);
            if (!file.Exists || !file.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase) ||
                file.Length > JsonLimit || (file.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("2MB 이하의 애니메이션 시트 JSON을 선택하세요.");
            JObject data;
            try
            {
                using var stream = file.OpenText();
                using var reader = new JsonTextReader(stream) { MaxDepth = 16, DateParseHandling = DateParseHandling.None };
                data = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (reader.Read()) throw new InvalidDataException("하나의 시트만 담은 JSON을 선택하세요.");
            }
            catch (JsonException)
            {
                throw new InvalidDataException("시트의 JSON 형식을 확인하세요.");
            }
            if (data["meta"] is not JObject meta || meta["pixelfx"] is not JObject fx ||
                meta["image"]?.Type != JTokenType.String || data["frames"] is not JArray frames)
                throw new InvalidDataException("그림과 각 칸의 정보가 들어 있는 애니메이션 시트를 선택하세요.");

            // 파일이 가리키는 다른 경로나 URL을 열지 않는다.
            var name = (string)meta["image"];
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(new[] { '/', '\\', ':', '\0' }) >= 0 ||
                !name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || name != Path.GetFileName(name))
                throw new InvalidDataException("시트와 같은 폴더에 있는 PNG의 이름을 확인하세요.");

            var width = Pair(fx["frameSize"], 0, 1, 4096);
            var height = Pair(fx["frameSize"], 1, 1, 4096);
            var px = Pair(fx["pivot"], 0, 0, width);
            var py = Pair(fx["pivot"], 1, 0, height);
            var columns = Integer(fx["columns"], 1, 64);
            var count = Integer(fx["frames"], 1, columns * 64);
            var rows = (count + columns - 1) / columns;
            var fps = Number(fx["fps"], .01f, 240);
            if (fx["loop"]?.Type != JTokenType.Boolean || frames.Count != count ||
                meta["size"] is not JObject size || !Same(size["w"], columns * width) ||
                !Same(size["h"], rows * height))
                throw new InvalidDataException("시트의 전체 크기와 칸 수, 반복 설정을 확인하세요.");
            for (var i = 0; i < count; i++)
            {
                if (frames[i] is not JObject cell || cell["frame"] is not JObject rect ||
                    !Same(rect["x"], i % columns * width) || !Same(rect["y"], i / columns * height) ||
                    !Same(rect["w"], width) || !Same(rect["h"], height) ||
                    !JToken.DeepEquals(cell["rotated"], false) || !JToken.DeepEquals(cell["trimmed"], false) ||
                    !Same(cell["duration"], (int)Math.Floor(1000d / fps + .5)))
                    throw new InvalidDataException($"{i + 1}번째 칸의 위치, 회전 또는 재생 시간이 다릅니다. 같은 크기와 속도로 내보내세요.");
            }

            var source = Path.Combine(file.DirectoryName, name);
            var png = StagePackage.ReadPng(source);
            StageLayer.InspectPng(png, out var w, out var h);
            if (w != columns * width || h != rows * height)
                throw new InvalidDataException("PNG 크기가 JSON에 적힌 크기와 다릅니다.");

            var layer = new StageLayer
            {
                name = Path.GetFileNameWithoutExtension(name), slot = LayerSlot.Foreground,
                fit = LayerFit.Height, width = 24, pivotX = (float)px / width, pivotY = (float)py / height,
                columns = columns, rows = rows, frames = count, framesPerSecond = fps, startBeat = beat,
                playback = (bool)fx["loop"] ? SheetPlayback.Loop : SheetPlayback.Once, pixelArt = true
            };
            layer.ReplacePicture(png, name);
            layer.linkedPng = source;
            return layer;
        }

        private static bool Same(JToken value, int expected) =>
            value?.Type == JTokenType.Integer && int.TryParse(value.ToString(), out var n) && n == expected;

        private static int Pair(JToken value, int index, int min, int max) =>
            Integer(value is JArray { Count: 2 } items ? items[index] : null, min, max);

        private static int Integer(JToken value, int min, int max)
        {
            if (value?.Type == JTokenType.Integer && int.TryParse(value.ToString(), out var n) && n >= min && n <= max)
                return n;
            throw new InvalidDataException("시트의 칸 수와 기준점을 확인하세요. 가로와 세로는 각각 64칸까지 지원합니다.");
        }

        private static float Number(JToken value, float min, float max)
        {
            if (value?.Type is JTokenType.Float or JTokenType.Integer && Level.Valid((float)value, min, max))
                return (float)value;
            throw new InvalidDataException("초당 프레임 수는 0.01에서 240 사이여야 합니다.");
        }
    }
}
