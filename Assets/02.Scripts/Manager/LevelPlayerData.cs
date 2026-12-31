using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace _02.Scripts.Manager
{
    [Serializable]
    public class LevelPlayerData
    {
        public int respawnCount = 0;
        public int perfectCount = 0;
        public int goodCount = 0;
        public int lateCount = 0;
        public int earlyCount = 0;
        public int missCount = 0;

        public LevelPlayerData Clone()
        {
            return (LevelPlayerData)MemberwiseClone();
        }

        internal static string RecordFolder => Path.Combine(Application.persistentDataPath, "PlayData");

        private static string RecordPath(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("기록 ID를 확인하세요.");
            return Path.Combine(RecordFolder, id + ".json");
        }

        public static LevelPlayerData Best(string levelId)
        {
            var path = RecordPath(levelId);
            try
            {
                return File.Exists(path) ? JsonConvert.DeserializeObject<LevelPlayerData>(File.ReadAllText(path)) : null;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("이전 기록을 읽지 못했습니다. " + ex.Message);
                return null;
            }
        }

        public void SaveData(string levelId)
        {
            var previous = Best(levelId);
            if (previous != null && (previous.GetAccuracy() > GetAccuracy() ||
                (previous.GetAccuracy() == GetAccuracy() && previous.GetStarCount() >= GetStarCount()))) return;
            var path = RecordPath(levelId);
            var tmp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(tmp, JsonConvert.SerializeObject(this));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("기록을 저장하지 못했습니다. " + ex.Message);
            }
        }

        public float GetAccuracy()
        {
            var score = perfectCount + goodCount * 0.8f + (lateCount + earlyCount) * 0.5f;
            var maxScore = perfectCount + goodCount + lateCount + earlyCount + missCount;

            if (Mathf.Approximately(maxScore, 0f)) return 0f;

            return score / maxScore * 100f;
        }

        public int GetStarCount()
        {
            var acc = GetAccuracy();
            if (acc <= 0) return 0;
            var result = 0;

            if (acc >= 80f) result++;
            if (acc >= 90f) result++;
            if (acc >= 95f) result++;
            if (respawnCount == 0) result++;
            if (missCount == 0) result++;

            return result;
        }

        public bool IsPerfectClear() => GetAccuracy() >= 100f;

        public JudgementType GetJudgement(float inputTime, float originTime,
            JudgementTimeSettings judgementTimeSettings) => judgementTimeSettings.Grade(inputTime - originTime);

        public JudgementType AddJudgement(float inputTime, float originTime,
            JudgementTimeSettings judgementTimeSettings)
        {
            return AddJudgement(GetJudgement(inputTime, originTime, judgementTimeSettings));
        }

        public JudgementType AddJudgement(JudgementType result)
        {

            switch (result)
            {
                case JudgementType.Miss:
                    missCount++;
                    break;
                case JudgementType.Perfect:
                    perfectCount++;
                    break;
                case JudgementType.Good:
                    goodCount++;
                    break;
                case JudgementType.Late:
                    lateCount++;
                    break;
                case JudgementType.Early:
                    earlyCount++;
                    break;
                default:
                    missCount++;
                    break;
            }

            if (LevelManager.instance) LevelManager.instance.onAddJudgement?.Invoke(result);
            return result;
        }
    }

    [Serializable]
    public struct JudgementTimeSettings
    {
        public float miss;
        public float perfect;
        public float good;
        public float bad;

        // 초 단위 실수 연산에서 경계에 놓인 입력이 반올림만으로 다음 등급이 되지 않게 한다.
        public const float Epsilon = .00001f;

        public JudgementType Grade(float errorSeconds)
        {
            var distance = Mathf.Abs(errorSeconds);
            if (distance <= perfect + Epsilon) return JudgementType.Perfect;
            if (distance <= good + Epsilon) return JudgementType.Good;
            if (distance <= bad + Epsilon) return errorSeconds < 0 ? JudgementType.Early : JudgementType.Late;
            return JudgementType.Miss;
        }
    }

    public enum JudgementType
    {
        Miss, Perfect, Good, Late, Early
    }
}
