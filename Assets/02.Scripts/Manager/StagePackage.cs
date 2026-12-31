using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using _02.Scripts.Utils;
using Newtonsoft.Json;
using AudioType = UnityEngine.AudioType;

namespace _02.Scripts.Manager
{
    // 음원을 교체하거나 레벨을 복사해도 이미 읽은 파일을 다시 찾지 않는다.
    [Serializable]
    public sealed class PackedSong
    {
        public string name;
        public byte[] data;
        [JsonIgnore] public readonly string Key = "track-" + Guid.NewGuid().ToString("N");

        public void Check()
        {
            if (data == null || data.Length == 0 || data.Length > StagePackage.SongLimit ||
                !StagePackage.SongName(name)) throw new InvalidDataException("묶음의 음악 파일을 확인하세요.");
        }
    }

    // ZIP 안의 이름을 디스크 경로로 사용하지 않는다. 채보가 지정한 파일만 크기를 확인한 뒤 읽는다.
    public static class StagePackage
    {
        public const string Extension = "bmstage";
        internal const int SongLimit = 128 * 1024 * 1024;
        private const int ChartLimit = 32 * 1024 * 1024;
        internal const long JsonLimit = 256L * 1024 * 1024;
        private const string Chart = "level.json";
        private static readonly UTF8Encoding Utf8 = new(false, true);

        public static bool IsPackage(string path) =>
            string.Equals(Path.GetExtension(path), "." + Extension, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetExtension(path), ".zip", StringComparison.OrdinalIgnoreCase);

        private static bool Under(string path, string folder)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith(folder, StringComparison.Ordinal)) return false;
            var leaf = path.Substring(folder.Length);
            return leaf.Length > 0 && leaf.Length <= 200 && leaf != "." && leaf != ".." &&
                !leaf.Contains('/') && !leaf.Contains('\\') && !leaf.Contains(':') &&
                leaf.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        internal static bool SongName(string path) => Under(path, "music/") &&
            AudioTypeFinder.GetAudioTypeFromFileExtension(path) != AudioType.UNKNOWN;

        private static byte[] Read(ZipArchive archive, string name, int limit)
        {
            var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"{name} 파일이 묶음에 없습니다.");
            if (entry.Length <= 0 || entry.Length > limit)
                throw new InvalidDataException($"{name} 파일 크기를 확인하세요.");
            var bytes = new byte[(int)entry.Length];
            using var stream = entry.Open();
            for (var n = 0; n < bytes.Length;)
            {
                var count = stream.Read(bytes, n, bytes.Length - n);
                if (count == 0) throw new InvalidDataException($"{name} 파일이 중간에 끊겼습니다.");
                n += count;
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException($"{name} 파일의 길이가 다릅니다.");
            return bytes;
        }

        private static void LoadPictures(Level level, Func<string, int, byte[]> read, string folder = null)
        {
            var left = 48 * 1024 * 1024;
            foreach (var layer in level.layers)
            {
                if (layer.Picture != null)
                {
                    left -= layer.Picture.Length;
                    continue;
                }
                var file = layer.fileName;
                if (string.IsNullOrEmpty(file)) continue;
                if (!Under(file, "images/") || !file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("레이어 그림은 images 폴더에 PNG로 넣어 주세요.");
                var bytes = read(file, Math.Min(left, StageLayer.MaxFileBytes));
                left -= bytes.Length;
                layer.ReplacePicture(bytes, file);
                if (folder != null) layer.linkedPng = Path.GetFullPath(Path.Combine(folder, file));
            }
            level.CheckData();
        }

        public static Level Open(string path)
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > 224L * 1024 * 1024) throw new InvalidDataException("레벨 묶음의 크기가 224MB를 넘습니다.");
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, false, Encoding.UTF8);
            if (archive.Entries.Count > 512) throw new InvalidDataException("묶음 안의 파일 수를 확인하세요.");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
                if (!names.Add(entry.FullName)) throw new InvalidDataException("묶음 안에 이름이 같은 파일이 있습니다.");
            var json = Utf8.GetString(Read(archive, Chart, ChartLimit)).TrimStart('\uFEFF');
            var level = Level.Parse(json, path);
            LoadPictures(level, (file, limit) => Read(archive, file, limit));
            if (!string.IsNullOrEmpty(level.musicPath) && !level.musicPath.StartsWith("$"))
            {
                if (!SongName(level.musicPath)) throw new InvalidDataException("음악 파일은 묶음의 music 폴더에 넣어 주세요.");
                level.packedSong = new PackedSong { name = level.musicPath, data = Read(archive, level.musicPath, SongLimit) };
            }
            return level;
        }

        // 묶음을 풀고 PNG만 덧그린 뒤 level.json을 열어도 같은 레이어를 사용한다.
        public static Level OpenJson(string path)
        {
            if (new FileInfo(path).Length > JsonLimit)
                throw new InvalidDataException("JSON 용량이 256MB를 넘습니다. 그림이나 음악 파일을 확인하세요.");
            var level = Level.Parse(File.ReadAllText(path), path);
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            LoadPictures(level, (name, limit) => ReadPng(Path.Combine(folder, name), limit), folder);
            return level;
        }

        internal static byte[] ReadPng(string path, int limit = StageLayer.MaxFileBytes)
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length > limit || (file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                (file.Directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"{file.Name} 그림의 위치나 크기를 확인하세요.");
            var png = File.ReadAllBytes(file.FullName);
            StageLayer.InspectPng(png, out _, out _);
            return png;
        }

        private static void Write(ZipArchive archive, string path, byte[] bytes, bool compress = false)
        {
            var entry = archive.CreateEntry(path, compress ? CompressionLevel.Optimal : CompressionLevel.NoCompression);
            using var dest = entry.Open();
            dest.Write(bytes, 0, bytes.Length);
        }

        private static string FileStem(string value)
        {
            var stem = new StringBuilder();
            foreach (var c in value)
            {
                if (stem.Length == 38) break;
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ') stem.Append(c);
            }
            return stem.Length == 0 ? "Layer" : stem.ToString().Trim();
        }

        // 대상 레벨의 복사본만 바꾼다. 원본 내장곡은 기존 주소를 사용한다.
        public static PackedSong Write(string temp, Level source, string audio)
        {
            var data = source.Copy();
            data.CheckData();
            var packed = data.packedSong;
            using var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, false, Encoding.UTF8);
            var index = 0;
            foreach (var layer in data.layers)
            {
                if (layer.Picture == null) continue;
                var entry = $"images/{++index:000}-{FileStem(layer.name)}.png";
                Write(archive, entry, layer.Picture);
                layer.ReplacePicture(null, null);
                layer.fileName = entry;
            }
            if (data.HasPackedSong)
            {
                Write(archive, data.musicPath, data.packedSong.data);
                data.packedSong = null;
            }
            else if (!string.IsNullOrEmpty(audio) && !audio.StartsWith("$"))
            {
                var song = new FileInfo(audio);
                if (!song.Exists || song.Length < 1 || song.Length > SongLimit)
                    throw new InvalidDataException("128MB 이하의 음악 파일을 선택하세요.");
                data.musicPath = "music/track" + song.Extension.ToLowerInvariant();
                if (!SongName(data.musicPath)) throw new InvalidDataException("지원하지 않는 음악 형식입니다.");
                packed = new PackedSong { name = data.musicPath, data = File.ReadAllBytes(song.FullName) };
                packed.Check();
                Write(archive, packed.name, packed.data);
            }
            var bytes = Utf8.GetBytes(LevelFiles.Json(data));
            if (bytes.Length > ChartLimit) throw new InvalidDataException("채보가 32MB를 넘습니다.");
            Write(archive, Chart, bytes, true);
            return packed;
        }
    }
}
