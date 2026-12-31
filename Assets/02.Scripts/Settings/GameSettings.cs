using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using _02.Scripts.Manager;

namespace _02.Scripts.Settings
{
    public enum GameOption { Timing, Motion, Flash }

    public static class GameSettings
    {
        public const string SettingsFileName = "settings.json";
        private static bool _initialized;
        private static SettingData _settingsCache;
        internal static string FilePath => Path.Combine(Application.persistentDataPath, SettingsFileName);

        public static SettingData settings
        {
            get
            {
                Initialize();
                return _settingsCache;
            }
            set
            {
                _settingsCache = Checked(value);
                _initialized = true;
                try
                {
                    Directory.CreateDirectory(Application.persistentDataPath);
                    File.WriteAllText(FilePath, JsonConvert.SerializeObject(_settingsCache));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning("설정을 이번 실행에만 적용했습니다. " + ex.Message);
                }
            }
        }

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            if (!File.Exists(FilePath)) return;
            try
            {
                _settingsCache = Checked(JsonConvert.DeserializeObject<SettingData>(File.ReadAllText(FilePath)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                _settingsCache = default;
                Debug.LogWarning("저장된 설정을 읽지 못해 기본값을 씁니다. " + ex.Message);
            }
        }

        private static SettingData Checked(SettingData raw)
        {
            if (!Manager.Level.Valid(raw.audioOffset, -1, 1)) raw.audioOffset = 0;
            if (raw.bluetoothOffset is float wireless && !Manager.Level.Valid(wireless, 0, 1))
                raw.bluetoothOffset = null;
            if (!Enum.IsDefined(typeof(TimingMode), raw.timingMode)) raw.timingMode = TimingMode.Relaxed;
            if (raw.musicPercent is < 0 or > 100) raw.musicPercent = null;
            if (raw.soundPercent is < 0 or > 100) raw.soundPercent = null;
            return raw;
        }

        public static void Toggle(GameOption index)
        {
            var data = settings;
            switch (index)
            {
                case GameOption.Timing: data.timingMode = (TimingMode)(((int)data.timingMode + 1) % 3); break;
                case GameOption.Motion: data.reduceMotion = !data.reduceMotion; break;
                case GameOption.Flash: data.hideFlashes = !data.hideFlashes; break;
            }
            settings = data;
        }

        public static void SelectOutput(bool bluetooth)
        {
            var data = settings;
            data.useBluetooth = bluetooth;
            settings = data;
        }

        public static void AdjustDelay(int deltaMs)
        {
            var data = settings;
            data.SetOutputDelay(deltaMs == 0 ? 0 : data.OutputDelayMs + deltaMs);
            settings = data;
        }

        public static string Display(GameOption option) => option switch
        {
            GameOption.Timing => settings.timingMode switch
            {
                TimingMode.Precise => "판정   정밀",
                TimingMode.Standard => "판정   표준",
                _ => "판정   여유"
            },
            GameOption.Motion => settings.reduceMotion ? "움직임   줄임" : "움직임   기본",
            GameOption.Flash => settings.hideFlashes ? "섬광   끔" : "섬광   켬",
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
    }

    [Serializable]
    public struct SettingData
    {
        // 이전 설정의 audioOffset은 기본 출력용으로 유지한다. 장치가 바뀌어도 서로의 값을 덮지 않는다.
        public float audioOffset;
        public bool useBluetooth;
        public float? bluetoothOffset { get; set; }
        [JsonIgnore] public float OutputDelay => useBluetooth ? bluetoothOffset ?? 0 : audioOffset;
        [JsonIgnore] public int OutputDelayMs => Mathf.RoundToInt(OutputDelay * 1000);
        [JsonIgnore] public string OutputName => useBluetooth ? "블루투스" : "기본";

        public void SetOutputDelay(int milliseconds)
        {
            const int limit = AudioCalibration.LimitMs;
            if (useBluetooth) bluetoothOffset = Mathf.Clamp(milliseconds, 0, limit) / 1000f;
            else audioOffset = Mathf.Clamp(milliseconds, -limit, limit) / 1000f;
        }

        public TimingMode timingMode;
        public bool reduceMotion;
        public bool hideFlashes;
        // 이전 JSON에서 빠진 필드와 무음(0)을 구별한다. 설정은 Json.NET으로만 저장한다.
        public int? musicPercent { get; set; }
        public int? soundPercent { get; set; }

        [JsonIgnore] public int Music => musicPercent ?? 70;
        [JsonIgnore] public int Sound => soundPercent ?? 80;
    }
}
