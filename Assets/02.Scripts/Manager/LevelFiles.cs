using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using _02.Scripts.Settings;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace _02.Scripts.Manager
{
    public static class LevelFiles
    {
        public static string StageExample =>
            Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, "StageExamples", "ClockForest.bmstage"));

        public static string ArtExample =>
            Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, "StageExamples", "Hare.bmstage"));

        public static bool IsExample(string path) => !string.IsNullOrEmpty(path) && !path.StartsWith("$") &&
            (string.Equals(Path.GetFullPath(path), StageExample, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(Path.GetFullPath(path), ArtExample, StringComparison.OrdinalIgnoreCase));

        private static void CheckChartPath(string path)
        {
            var full = Path.GetFullPath(path);
            const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
            if (full.Equals(Path.GetFullPath(PatternLibrary.Location), comparison) ||
                full.Equals(Path.GetFullPath(GameSettings.FilePath), comparison) ||
                full.StartsWith(Path.GetFullPath(LevelPlayerData.RecordFolder) + Path.DirectorySeparatorChar, comparison))
                throw new InvalidOperationException("게임 설정, 패턴 보관함과 플레이 기록은 레벨 파일로 사용할 수 없습니다.");
        }

        public static async UniTask<Level> Read(string source)
        {
            if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("레벨 경로가 없습니다.");
            if (!source.StartsWith("$"))
            {
                CheckChartPath(source);
                var full = Path.GetFullPath(source);
                return await UniTask.RunOnThreadPool(() => StagePackage.IsPackage(full)
                    ? StagePackage.Open(full) : StagePackage.OpenJson(full));
            }
            var asset = Resources.Load<TextAsset>(source.Substring(1));
            if (!asset) throw new FileNotFoundException("내장 레벨을 찾을 수 없습니다.", source);
            return Level.Parse(asset.text, source);
        }

        public static string AudioPath(Level level)
        {
            if (level.HasPackedSong) return level.packedSong.Key;
            var path = level.musicPath;
            if (string.IsNullOrEmpty(path) || path.StartsWith("$")) return path ?? "";
            if (Path.IsPathRooted(path)) return Path.GetFullPath(path);
            var root = string.IsNullOrEmpty(level.loadedPath) || level.loadedPath.StartsWith("$")
                ? Application.persistentDataPath : Path.GetDirectoryName(Path.GetFullPath(level.loadedPath));
            var normal = Path.GetFullPath(Path.Combine(root, path));
            if (File.Exists(normal) || string.IsNullOrEmpty(level.loadedPath)) return normal;
            // 과거 편집기는 파일명까지 포함한 경로를 상대 경로의 기준으로 썼다.
            var legacy = Path.GetFullPath(Path.Combine(level.loadedPath, path));
            return File.Exists(legacy) ? legacy : normal;
        }

        internal static string Json(Level data) => JsonConvert.SerializeObject(data, Formatting.Indented,
            new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

        public static async UniTask Save(Level level, string destination)
        {
            if (string.IsNullOrWhiteSpace(destination)) throw new ArgumentException("저장 위치를 선택하세요.");
            if (destination.StartsWith("$", StringComparison.Ordinal))
                throw new InvalidOperationException("내장 레벨은 다른 위치에 사본으로 저장하세요.");
            var copy = level.Copy();
            copy.CheckData();
            var path = Path.GetFullPath(destination);
            var package = string.Equals(Path.GetExtension(path), "." + StagePackage.Extension, StringComparison.OrdinalIgnoreCase);
            if (!package && !string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("레벨 파일은 .bmstage 또는 .json으로 저장하세요.");
            CheckChartPath(path);
            var resources = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources")) + Path.DirectorySeparatorChar;
            if (IsExample(path) || (path.StartsWith(resources, StringComparison.OrdinalIgnoreCase) && File.Exists(path)))
                throw new InvalidOperationException("내장 레벨은 다른 위치에 사본으로 저장하세요.");
            var previousMusic = level.musicPath;
            var packed = copy.packedSong;
            var audio = AudioPath(level);
            if (!copy.HasPackedSong && !string.IsNullOrEmpty(audio) && !audio.StartsWith("$"))
                copy.musicPath = Path.GetRelativePath(Path.GetDirectoryName(path), audio);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (package) packed = await UniTask.RunOnThreadPool(() => StagePackage.Write(temp, copy, audio));
                else await UniTask.RunOnThreadPool(() =>
                {
                    var contents = Json(copy);
                    var encoding = new UTF8Encoding(false);
                    if (encoding.GetByteCount(contents) > StagePackage.JsonLimit)
                        throw new InvalidDataException("JSON 용량이 256MB를 넘습니다. 무대 탭에서 묶음으로 저장하세요.");
                    File.WriteAllText(temp, contents, encoding);
                });
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            // 쓰기 도중 음악을 바꾼 경우 새 선택을 보존한다.
            level.loadedPath = path;
            if (level.musicPath == previousMusic)
            {
                level.packedSong = packed;
                level.musicPath = packed?.name ?? copy.musicPath;
            }
        }

        // 원본 MP3의 전곡 통합 음량(LUFS)을 기준으로 맞춘다. 음원 로드 때 한 번만 계산한다.
        public static float TrackGain(string audioPath)
        {
            const float target = -13.5f;
            var loudness = audioPath switch
            {
                "$HydroSlay" => -11.8f,
                "$HydroVoyage" => -12.2f,
                "$HydroRush" => -11.3f,
                "$HydroVaniaFirst" => -10.5f,
                "$HydroPlanet" => -13.5f,
                "$HydroBattle" => -11.6f,
                "$HydroDungeon" => -11.2f,
                "$HydroMission" => -10.6f,
                "$HydroMarch" => -15.0f,
                "$HydroSky" => -14.4f,
                "$HydroBeacon" => -15.9f,
                "$HydroEvil" => -15.7f,
                "$HydroVania" => -10.9f,
                "$HydroDarkness" => -11.3f,
                "$HydroJester" => -11.5f,
                "$HydroStrong" => -11.5f,
                _ => StageMusic.TryExtra(audioPath, out var extra) ? extra.loudness : target
            };
            // 기본 재생 음량 0.82에서 AudioSource의 상한을 넘지 않게 한다.
            return Mathf.Min(1.21f, Mathf.Pow(10, (target - loudness) / 20));
        }

        // 한 묶음에 든 곡은 다른 곡을 재생하는 동안에도 메모리에 남는다.
        // 미리 듣기와 편집창이 같은 곡을 쓸 수 있으므로 마지막 사용자가 닫을 때만 파형을 비운다.
        private static readonly Dictionary<AudioClip, int> AudioUsers = new();

        public static async UniTask<AudioClip> LoadAudio(Level level)
        {
            var path = AudioPath(level);
            if (string.IsNullOrEmpty(path)) return null;
            if (path.StartsWith("$"))
            {
                var handle = Addressables.LoadAssetAsync<AudioClip>("Music/" + path.Substring(1));
                AudioClip clip = null;
                try
                {
                    clip = await handle;
                    if (!clip) throw new InvalidDataException("곡을 찾지 못했습니다. " + path);
                    AudioUsers.TryGetValue(clip, out var users);
                    AudioUsers[clip] = users + 1;
                    await PrepareAudio(clip);
                    return clip;
                }
                catch
                {
                    if (clip) ReleaseAudioData(clip);
                    if (handle.IsValid()) Addressables.Release(handle);
                    throw;
                }
            }
            if (!level.HasPackedSong) return await LoadFile(path);
            var song = level.packedSong;
            song.Check();
            var temp = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + Path.GetExtension(song.name));
            var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            try
            {
                using (output) await output.WriteAsync(song.data, 0, song.data.Length);
                return await LoadFile(temp);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static async UniTask<AudioClip> LoadFile(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("음악 파일을 찾지 못했습니다.", path);
            var type = AudioTypeFinder.GetAudioTypeFromFileExtension(path);
            if (type == AudioType.UNKNOWN) throw new InvalidDataException("지원하지 않는 음원 형식입니다.");
            using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);
            var handler = (DownloadHandlerAudioClip)request.downloadHandler;
            handler.compressed = false;
            handler.streamAudio = false;
            await request.SendWebRequest();
            var audio = handler.audioClip;
            if (!audio) throw new InvalidDataException("음원을 읽을 수 없습니다.");
            try
            {
                await PrepareAudio(audio);
                return audio;
            }
            catch
            {
                UnityEngine.Object.Destroy(audio);
                throw;
            }
        }

        private static async UniTask PrepareAudio(AudioClip clip)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            await UniTask.WaitWhile(() => clip && clip.loadState == AudioDataLoadState.Loading);
            if (!clip || clip.loadState != AudioDataLoadState.Loaded)
                throw new InvalidDataException("곡을 재생할 수 없습니다. 오디오 데이터를 확인하세요.");
        }

        public static void Release(AudioClip clip, bool addressable)
        {
            if (!clip) return;
            if (!addressable)
            {
                UnityEngine.Object.Destroy(clip);
                return;
            }
            ReleaseAudioData(clip);
            Addressables.Release(clip);
        }

        private static void ReleaseAudioData(AudioClip clip)
        {
            if (!AudioUsers.TryGetValue(clip, out var users)) return;
            if (users > 1)
            {
                AudioUsers[clip] = users - 1;
                return;
            }
            AudioUsers.Remove(clip);
            if (!clip.preloadAudioData && clip.loadState == AudioDataLoadState.Loaded)
                clip.UnloadAudioData();
        }
    }
}
