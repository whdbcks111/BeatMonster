using System;
using System.Collections.Generic;

namespace _02.Scripts.Manager
{
    // 에디터에서 놓은 위치가 첫 입력이다. 분열하는 순간은 그보다 앞에 있는 판정 없는 노트다.
    public static class SpellPreset
    {
        // 선곡과 자동 배치에서 쓸 기술이다. 다른 보스 기술도 편집기에서 직접 넣을 수 있다.
        private static readonly Dictionary<string, BossSpell[]> Styles = new()
        {
            ["Sparrow"] = new[] { BossSpell.FeatherFan },
            ["SlimePrince"] = new[] { BossSpell.SlimeSpring, BossSpell.JellyPunch },
            ["FlowerHare"] = new[] { BossSpell.Briar, BossSpell.SeedSling },
            ["BriarTree"] = new[] { BossSpell.Briar, BossSpell.SeedSling },
            ["Toadstool"] = new[] { BossSpell.SporePod, BossSpell.SpringCap, BossSpell.DrawBlade },
            ["LakeKoi"] = new[] { BossSpell.TidalWave, BossSpell.FryPod, BossSpell.WaterSkip },
            ["RiverSerpent"] = new[] { BossSpell.TidalWave, BossSpell.FryPod, BossSpell.WaterSkip },
            ["HillColossus"] = new[] { BossSpell.Uproot, BossSpell.WheelRoll, BossSpell.Quake },
            ["SteamCrab"] = new[] { BossSpell.Cannon, BossSpell.Shrapnel, BossSpell.GearWind, BossSpell.PincerSnap },
            ["StormDrake"] = new[] { BossSpell.Thunder, BossSpell.WindShear, BossSpell.StormLink, BossSpell.StormDive },
            ["DrumBoar"] = new[] { BossSpell.RimCall, BossSpell.DrumRoll, BossSpell.CymbalEcho, BossSpell.DrumBreak },
            ["SilkWeaver"] = new[] { BossSpell.CrossStitch, BossSpell.Shuttle, BossSpell.ThreadPull, BossSpell.RibbonKnot },
            ["BeaconFox"] = new[] { BossSpell.LampRelay, BossSpell.PaperFlock, BossSpell.LeafFall, BossSpell.NightSignal },
            ["SiegeTurtle"] = new[] { BossSpell.BoltRain, BossSpell.IronRain, BossSpell.HarpoonLine, BossSpell.Counterweight },
            ["IronRam"] = new[] { BossSpell.Phalanx, BossSpell.Bulwark, BossSpell.GateDrop, BossSpell.LockShot },
            ["MoonOwl"] = new[] { BossSpell.MoonOrbit, BossSpell.NightDive, BossSpell.Eclipse, BossSpell.Talons },
            ["MirrorJester"] = new[] { BossSpell.LookingGlass, BossSpell.GlassBreak, BossSpell.CardTrick, BossSpell.Juggle, BossSpell.HatTrick },
            ["MirrorShade"] = new[] { BossSpell.LookingGlass, BossSpell.GlassBreak, BossSpell.CardTrick, BossSpell.Juggle, BossSpell.HatTrick },
            ["BellWraith"] = new[] { BossSpell.Requiem, BossSpell.Toll, BossSpell.KnightMarch, BossSpell.Pendulum, BossSpell.Seal, BossSpell.CrownBind },
        };

        public static IReadOnlyList<BossSpell> ForBoss(string bossId) =>
            bossId != null && Styles.TryGetValue(bossId, out var set) ? set : Array.Empty<BossSpell>();

        public static BossSpell Signature(string bossId)
        {
            var spells = ForBoss(bossId);
            return spells.Count > 0 ? spells[0] : BossSpell.None;
        }

        public static int Fragments(BossSpell spell) => spell switch
        {
            BossSpell.TwinFlame or BossSpell.SporePod or BossSpell.FryPod or BossSpell.GlassBreak => 2,
            BossSpell.Shrapnel => 3,
            _ => 0
        };

        public static bool Counter(BossSpell spell) => spell is BossSpell.Bulwark or BossSpell.Seal or BossSpell.Counterweight;

        public static bool Binds(BossSpell spell) =>
            spell is BossSpell.PincerSnap or BossSpell.GateDrop or BossSpell.CrownBind
                or BossSpell.ThreadPull or BossSpell.HarpoonLine;

        // 두 박 앞서 무기를 당길 때 이미 전체 대열이 보여야 한다. 출발이 이르면 준비 시간을 더 준다.
        public static float Preparation(BeatClock clock, float hit, float lead)
        {
            var seconds = clock.BeatsBefore(hit - lead, .46f);
            return Math.Min(32, Math.Max(seconds, Target.AnticipationBeats + .625f - lead));
        }

        public static BossSpell Basic(string bossId) =>
            Signature(bossId) == BossSpell.None ? BossSpell.None : BossSpell.Bolt;

        // 편곡 도구와 에디터에서 기술을 꺼낼 때만 기본 입력과 비행 시간을 쓴다.
        private sealed class Rhythm
        {
            public string keys = null;
            public float[] beats = null;
            public bool fastEnd = false;
            public int holdIndex = -1;
            public float holdBeats = 0;
            public float leadBeats = 0;
        }

        private static Dictionary<BossSpell, Rhythm> _rhythms;

        // 리듬 분석 결과에 완전한 구절이 있을 때만 전투 기술을 붙인다. 앞뒤에 입력을 보태지 않는다.
        public static bool Matches(BossSpell spell, Target[] hits, int start)
        {
            var rhythm = Recipe(spell);
            if (start < 0 || start + rhythm.keys.Length > hits.Length) return false;
            for (var i = 0; i < rhythm.keys.Length; i++)
            {
                var target = hits[start + i];
                var note = target.Note;
                var length = i == rhythm.holdIndex ? rhythm.holdBeats : 0;
                if (Math.Abs(note.durationBeats - length) > .0001f || note.IsGuard != (rhythm.keys[i] == 'F') ||
                    (target.Path == Flight.Dart) != (rhythm.fastEnd && i == rhythm.keys.Length - 1) ||
                    Math.Abs(note.HitBeat - hits[start].Note.HitBeat - rhythm.beats[i]) > .0001f)
                    return false;
            }
            return true;
        }

        public static int HitCount(BossSpell spell) => Recipe(spell).keys.Length;

        private static Rhythm Recipe(BossSpell spell)
        {
            _rhythms ??= Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<BossSpell, Rhythm>>(
                UnityEngine.Resources.Load<UnityEngine.TextAsset>("ScoreMaps/SpellRhythms").text);
            if (!_rhythms.TryGetValue(spell, out var rhythm)) throw new ArgumentOutOfRangeException(nameof(spell));
            return rhythm;
        }

        private static float FlightBeats(Rhythm rhythm, BeatClock clock, float hit)
        {
            // 다른 템포의 곡에 넣어도 두 박 앞서 당긴 뒤에 출발한다. 속공과 분열 조각은 따로 계산한다.
            const float maxLead = Target.AnticipationBeats - .125f;
            if (rhythm.leadBeats <= 0) return Math.Min(maxLead, clock.BeatsBefore(hit, .78f));
            var shortest = clock.BeatsBefore(hit, .52f);
            var longest = clock.BeatsBefore(hit, .81f);
            return Math.Min(maxLead, Math.Clamp(rhythm.leadBeats, shortest, longest));
        }

        public static PatternBundle Create(BossSpell spell, BeatClock clock, float firstHit)
        {
            var group = Guid.NewGuid().ToString("N");
            var result = new PatternBundle();
            var rhythm = Recipe(spell);
            var split = Fragments(spell) != 0;
            if (split)
            {
                var seed = new Note { groupId = group, spell = spell, mechanic = Mechanic.Split, size = 1.92f,
                    flight = Flight.Arc, HitBeat = firstHit - Math.Max(.5f, (float)Math.Round(clock.BeatsBefore(firstHit, .46f) * 2) / 2) };
                clock.SetFlightTime(seed, .45f, .52f);
                seed.HitBeat -= firstHit;
                result.notes.Add(seed);
                result.cues.Add(new LevelEvent { kind = CueKind.Sound, TriggerBeat = seed.HitBeat, preset = spell == BossSpell.Shrapnel ? "Stone" : "CueCut",
                    value = .35f, ownerId = seed.id });
            }
            var straight = spell is BossSpell.Requiem or BossSpell.KnightMarch or BossSpell.Seal or
                BossSpell.Pendulum or BossSpell.Toll or BossSpell.CrownBind or
                BossSpell.Shuttle or BossSpell.CrossStitch or BossSpell.ThreadPull or BossSpell.RibbonKnot or
                BossSpell.BoltRain or BossSpell.HarpoonLine;
            for (var i = 0; i < rhythm.keys.Length; i++)
            {
                var guard = rhythm.keys[i] == 'F';
                var fast = rhythm.fastEnd && i == rhythm.keys.Length - 1;
                var hit = firstHit + rhythm.beats[i];
                var lead = fast ? clock.BeatsBefore(hit, BeatClock.DartSeconds)
                    : FlightBeats(rhythm, clock, hit);
                result.notes.Add(new Note
                {
                    HitBeat = rhythm.beats[i], noteType = guard ? "Defend" : "Attack",
                    durationBeats = i == rhythm.holdIndex ? rhythm.holdBeats : 0,
                    spell = spell, groupId = group, mechanic = split ? Mechanic.Fragment : Mechanic.Normal,
                    flight = fast ? Flight.Dart : straight ? Flight.Linear : guard ? Flight.Arc : Flight.Rush,
                    leadBeats = split ? rhythm.beats[i] - result.notes[0].HitBeat : lead,
                    windupBeats = split ? 0 : Preparation(clock, hit, lead), size = guard ? 1.09f : 1.22f
                });
                if (i == 0 && spell is BossSpell.Requiem or BossSpell.KnightMarch)
                    result.cues.Add(new LevelEvent { kind = CueKind.Sound, TriggerBeat = rhythm.beats[i] - Target.AnticipationBeats,
                        preset = "TollHit", value = .32f, ownerId = result.notes[i].id });
                if (spell == BossSpell.RimCall)
                    result.cues.Add(new LevelEvent { kind = CueKind.Sound, TriggerBeat = rhythm.beats[i] - Target.AnticipationBeats,
                        preset = guard ? "WarCall" : "RimTap", value = .42f, ownerId = result.notes[i].id });
            }
            return result;
        }
    }
}
