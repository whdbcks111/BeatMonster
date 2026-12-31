using System;
using System.Collections.Generic;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 저장하는 것은 소리 ID 하나다. 경로는 채보에서 받지 않고 게임이 가진 목록에서만 찾는다.
    internal static class StageSounds
    {
        [Serializable]
        private sealed class Library
        {
            public Entry[] sounds = Array.Empty<Entry>();
        }

        [Serializable]
        internal sealed class Entry
        {
            public string id = "", group = "", title = "", keys = "";
            public int ms = 0;
            public bool loop = false;
            [NonSerialized] public string Preset;
            [NonSerialized] public string Resource;
            [NonSerialized] public string SearchText;
        }

        private static readonly List<Entry> Choices = new();
        private static readonly Dictionary<string, Entry> ByName = new(StringComparer.Ordinal);
        internal static IReadOnlyList<Entry> All => Choices;

        static StageSounds()
        {
            // 기존 채보의 식별자와 보스별 베기, 방어음을 유지한다.
            void Game(string preset, string title, string keys = "", string resource = null, bool loop = false) =>
                Register(new Entry { id = preset, group = "전투", title = title, keys = keys, loop = loop }, preset, resource);
            Game("Click", "준비음", "카운트");
            Game("Attack", "베기", "검 공격 타격");
            Game("Defend", "방어", "막기 가드 타격");
            Game("CueCut", "베기 예고", "검 공격");
            Game("CueGuard", "방어 예고", "가드");
            Game("Clash", "검 부딪힘", "칼 맞대기 방어 받아치기");
            Game("Counter", "밀어내기", "반격");
            Game("Stone", "바위", "돌 충돌");
            Game("Jelly", "슬라임 타격", "젤리");
            Game("Break", "갑옷 깨기", "파괴");
            Game("Swing", "칼 휘두르기", "베기 검");
            Game("Finisher", "마무리 일격", "처치");
            Game("Clear", "승리 팡파르", "클리어");
            Game("Measure", "박자 안내", "메트로놈", "BeatFoley/Measure");
            Game("Grind", "검 밀기", "칼 버티기 마찰", "BeatFoley/Grind", true);
            Game("ChainRattle", "사슬 버티기", "쇠사슬 철컥", "BeatFoley/ChainRattle", true);
            Game("ScaleCrackle", "번개 버티기", "전기", "BeatFoley/ScaleCrackle", true);
            Game("ShaftDrag", "창 버티기", "나무 마찰", "BeatFoley/ShaftDrag", true);
            Game("StoneRoll", "바위 구르기", "버티기 지속", "BeatFoley/StoneRoll", true);
            Game("RiverRush", "세찬 물살", "버티기 지속", "BeatFoley/RiverRush", true);
            Game("Furnace", "화로 불길", "버티기 지속", "BeatFoley/Furnace", true);
            Game("Hooves", "엄니로 밀기", "버티기 지속", "BeatFoley/Hooves", true);
            Game("SilkPull", "팽팽한 거미줄", "버티기 지속", "BeatFoley/SilkPull", true);
            Game("GelPull", "늘어나는 점액", "버티기 지속", "BeatFoley/GelPull", true);
            Game("WingRush", "날갯바람", "버티기 지속", "BeatFoley/WingRush", true);
            Game("BellRing", "왕의 종 울림", "버티기 지속", "BeatFoley/BellRing", true);
            Game("RimTap", "북 가장자리", "예고 타격", "BeatFoley/RimTap");
            Game("WarCall", "북 한가운데", "예고 타격", "BeatFoley/WarCall");
            Game("WoodKnock", "방패 부딪힘", "예고 타격", "BeatFoley/WoodKnock");
            Game("SplashHit", "물살 부딪힘", "예고 타격", "BeatFoley/SplashHit");
            Game("TollHit", "종 치기", "예고 타격", "BeatFoley/TollHit");
            Game("BronzeFall", "왕의 종이 깨지는 소리", "마무리 갑옷", "BeatFoley/BronzeFall");
            var titles = new[] { "가리키기", "누르기", "이동", "눈금", "결정", "뒤로", "재생", "일시정지", "추가", "지우기", "경고" };
            foreach (UiSound cue in Enum.GetValues(typeof(UiSound)))
            {
                var id = "ui/" + cue;
                Register(new Entry { id = id, group = "조작", title = titles[(int)cue] }, id, "BeatFoley/UI/" + cue);
            }
            var catalog = Resources.Load<TextAsset>("BeatCues/catalog");
            if (!catalog) { Debug.LogError("내장 효과음 목록을 찾을 수 없습니다."); return; }
            foreach (var item in JsonUtility.FromJson<Library>(catalog.text).sounds)
                Register(item, "sfx/" + item.id, "BeatCues/" + item.id);
        }

        private static void Register(Entry entry, string preset, string resource)
        {
            entry.Preset = preset;
            entry.Resource = resource;
            entry.SearchText = Normalize($"{entry.group} {entry.title} {entry.id} {entry.keys}");
            ByName.Add(preset, entry);
            Choices.Add(entry);
        }

        internal static string Normalize(string text) =>
            text.Trim().ToLowerInvariant().Replace(" ", "").Replace("-", "").Replace("_", "");

        internal static bool UsesCatalog(string preset) => preset != null &&
            (preset.StartsWith("sfx/", StringComparison.Ordinal) || preset.StartsWith("ui/", StringComparison.Ordinal));
        internal static Entry Lookup(string preset) => preset != null && ByName.TryGetValue(preset, out var x) ? x : null;
        internal static string Title(string preset) => Lookup(preset)?.title ?? (UsesCatalog(preset) ? "없는 효과음" : "준비음");
    }
}
