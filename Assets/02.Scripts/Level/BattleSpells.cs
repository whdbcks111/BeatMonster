using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        internal const string Cog = "Journey/Cog";
        internal const string CogCore = "Journey/CogCore";

        private static bool CogPair(Target shot, string bossId) =>
            shot?.OtherCut != null && bossId == "SteamCrab" &&
            shot.Note.skin == Skin.Boss && shot.OtherCut.Note.skin == Skin.Boss;

        // 같은 그림이 전투와 타임라인, 맵에 담을 원화 목록에서 같은 행동을 뜻하게 한다.
        // 단독 속공과 한 기술 안에서 마지막 타만 빠른 경우를 구분한다.
        private static string DartKey(string bossId, bool guard) => bossId switch
        {
            "Sparrow" => guard ? "Journey/SwiftPad" : "Journey/FlashQuill",
            "SlimePrince" => guard ? "Journey/WingFist" : "Journey/DartSlime",
            "BriarTree" => guard ? "Journey/WingSeed" : "Journey/LeafDart",
            "Toadstool" when guard => "Journey/QuickSlash",
            "RiverSerpent" => guard ? "Journey/JetDart" : "Journey/ScaleDart",
            "HillColossus" => guard ? "Journey/SkimRock" : "Journey/FlintDart",
            "SteamCrab" => guard ? "Journey/RivetDart" : "Journey/CopperDrill",
            "StormDrake" when guard => "Journey/BoltSpear",
            "IronRam" => guard ? "Journey/DashBolt" : "Journey/CutBolt",
            _ => null
        };

        // 에디터에서 둘째 타를 지우거나 방어로 바꾸면 두 번 베는 모양도 함께 거둔다.
        private static string PairKey(NoteData note, BeatChart chart, string bossId)
        {
            var shot = chart.TargetWithId(note.id);
            if (shot != null && shot.OtherCut?.Note.skin != Skin.Boss) return null;
            var first = note.mechanic == Mechanic.Armor;
            return bossId switch
            {
                "SteamCrab" => first ? Cog : CogCore,
                "HillColossus" => first ? "Journey/AmberBoulder" : "Journey/StoneHeart",
                "IronRam" => first ? "Journey/GateClasp" : "Journey/GateGem",
                "BellWraith" => first ? "Journey/ShieldKnight" : "Journey/CrackedKing",
                _ => first ? "Journey/Shell" : null
            };
        }

        // 목록에 있는 새 기술은 아직 채보에 없다. 이미 놓은 탄은 실제로 이어진 경우에만 되돌아온다.
        private static bool ShowsReturn(NoteData note, BeatChart chart)
        {
            var shot = chart.TargetWithId(note.id);
            return shot == null || shot.Note.spell != note.spell || Linked(shot);
        }

        internal static string SpellKey(NoteData note, BeatChart chart)
        {
            if (note.skin != Skin.Boss) return null;
            var bossId = chart.Level.bossId;
            var guard = note.IsGuard;
            if (note.mechanic is Mechanic.Armor or Mechanic.Break)
                return PairKey(note, chart, bossId);
            if (note.mechanic == Mechanic.Split)
                return note.spell switch
                {
                    BossSpell.SporePod => "Journey/Cap",
                    BossSpell.FryPod => bossId == "LakeKoi" ? "Journey/Bubble" : "Journey/DoubleWave",
                    BossSpell.Shrapnel => "Journey/Grenade",
                    BossSpell.GlassBreak => bossId == "MirrorJester" ? "Journey/Glass" : "Journey/TwinShard",
                    _ => "Journey/Twin"
                };
            if (note.mechanic == Mechanic.Fragment && chart.TargetWithId(note.id)?.Parent == null)
                return null;
            if ((note.spell is BossSpell.None or BossSpell.Bolt) && note.flight == Flight.Dart &&
                note.mechanic == Mechanic.Normal && chart.Level.customBoss == null)
                return DartKey(bossId, guard);
            if (note.spell == BossSpell.None) return null;
            var bind = SpellPreset.Binds(note.spell) && chart.TargetWithId(note.id)?.BracedBy != null;
            return note.spell switch
            {
                BossSpell.FireFan or BossSpell.TwinFlame => guard ? "Journey/Arrow" : "Journey/Fire",
                BossSpell.FeatherFan => guard ? "Journey/PracticeBall" : "Journey/FanPlume",
                BossSpell.SlimeSpring => guard ? "Journey/JellyFist" : "Journey/JellyBounce",
                BossSpell.JellyPunch => guard ? "Journey/CoilFist" : "Journey/Glob",
                BossSpell.Briar when bossId != "FlowerHare" => guard ? "Journey/SeedShell" : "Journey/ThornVine",
                BossSpell.SeedSling when bossId != "FlowerHare" => guard ? "Journey/Chestnut" : "Journey/BriarSpike",
                BossSpell.Briar => guard ? "Journey/LeafDart" : "Journey/Thorn",
                BossSpell.SeedSling => guard ? "Journey/Chestnut" : "Journey/Carrot",
                BossSpell.SporePod => guard ? "Journey/BladeWind" : "Journey/CapSeed",
                BossSpell.SpringCap => guard ? "Journey/BladeWind" : "Journey/SpringPuff",
                BossSpell.DrawBlade => guard ? "Journey/DrawCut" : "Journey/Spore",
                BossSpell.TidalWave when bossId != "LakeKoi" => guard ? "Journey/HighBreaker" : "Journey/SurfKnife",
                BossSpell.FryPod when bossId != "LakeKoi" => guard ? "Journey/Surf" : "Journey/FoamCurl",
                BossSpell.WaterSkip when bossId != "LakeKoi" =>
                    ShowsReturn(note, chart) ? "Journey/RippleStone" : null,
                BossSpell.TidalWave => guard ? "Journey/Surf" : "Journey/Tide",
                BossSpell.FryPod or BossSpell.WaterSkip => guard ? "Journey/Icicle" : "Journey/Fry",
                BossSpell.Uproot => guard ? "Journey/RootStone" : "Journey/StoneChunk",
                BossSpell.WheelRoll => guard ? "Journey/RoundStone" : "Journey/Wheelstone",
                BossSpell.Quake => guard ? "Journey/BasaltRidge" : "Journey/Flint",
                BossSpell.Cannon => guard ? "Journey/RivetBall" : "Journey/CopperChunk",
                BossSpell.Shrapnel => guard ? "Journey/ShellPlate" : "Journey/HotSliver",
                BossSpell.GearWind => guard ? "Journey/Screw" : "Journey/QuartzBurst",
                BossSpell.PincerSnap => bind ? "Journey/SteelPin" : guard ? "Journey/Pincer" : "Journey/OreBit",
                BossSpell.Thunder => guard ? "Journey/ThunderCloud" : "Journey/CloudSpark",
                BossSpell.StormLink => guard ? "Journey/Thunderbolt" : "Journey/Spark",
                BossSpell.WindShear => guard ? "Journey/StormHail" : "Journey/WindDrill",
                BossSpell.StormDive => guard ? "Journey/DiveBolt" : "Journey/WindCurl",
                BossSpell.RimCall => guard ? "Journey/MarchHammer" : "Journey/MarchVane",
                BossSpell.DrumRoll => guard ? "Journey/RamBolt" : "Journey/RallyVane",
                BossSpell.DrumBreak => guard ? "Journey/TwinPoint" : "Journey/BlackFletch",
                BossSpell.CymbalEcho => guard ? "Journey/HeavyBolt" : "Journey/EchoFletch",
                BossSpell.CrossStitch => guard ? "Journey/CrossSting" : "Journey/CrossPod",
                BossSpell.Shuttle => guard ? "Journey/NeedleFang" : "Journey/EyePod",
                BossSpell.RibbonKnot => guard ? "Journey/BowSting" : "Journey/SilkTie",
                BossSpell.ThreadPull => guard ? "Journey/HookSting" : "Journey/ThreadHeart",
                BossSpell.LampRelay => guard ? "Journey/TwinFlare" : "Journey/Cinder",
                BossSpell.PaperFlock => guard ? "Journey/SwiftFire" : "Journey/Ember",
                BossSpell.NightSignal => guard ? "Journey/FoxMask" : "Journey/WatchCoal",
                BossSpell.LeafFall => guard ? "Journey/FoxFlame" : "Journey/MapleFlame",
                BossSpell.BoltRain => guard ? "Journey/IronBall" : "Journey/CutArrow",
                BossSpell.IronRain => guard ? "Journey/Mace" : "Journey/SawHarpoon",
                BossSpell.Counterweight => guard ? "Journey/PulleyBall" : "Journey/RedBolt",
                BossSpell.HarpoonLine => guard ? "Journey/IronBall" : "Journey/RopeKnot",
                BossSpell.GateDrop when bind => "Journey/Padlock",
                BossSpell.GateDrop when guard && !note.IsHold && bossId == "IronRam" && chart.Level.customBoss == null
                    => "Strike/IronRam",
                BossSpell.Phalanx => guard ? "Journey/TowerBolt" : "Journey/CrownArrow",
                BossSpell.Bulwark => guard ? "Journey/ShieldBolt" : "Journey/RoyalArrow",
                BossSpell.LockShot => guard ? "Journey/WallBolt" : "Journey/KeyBolt",
                BossSpell.GateDrop => guard ? "Journey/WallBolt" : "Journey/RoyalArrow",
                BossSpell.Talons => guard ? "Journey/Rake" : "Journey/NightQuill",
                BossSpell.MoonOrbit when !guard => "Journey/StarQuill",
                BossSpell.MoonOrbit => ShowsReturn(note, chart) ? "Journey/MoonReturn" : null,
                BossSpell.Eclipse => guard ? "Journey/DarkMoon" : "Journey/DuskPlume",
                BossSpell.NightDive => guard ? "Journey/MoonGust" : "Journey/DivePlumes",
                BossSpell.LookingGlass or BossSpell.GlassBreak when bossId == "MirrorJester" =>
                    guard ? "Journey/JesterKnife" : "Journey/GlassShard",
                BossSpell.CardTrick or BossSpell.Juggle or BossSpell.HatTrick when bossId == "MirrorJester" =>
                    guard ? "Journey/JesterKnife" : "Journey/DiamondCard",
                BossSpell.GlassBreak => guard ? "Journey/SplitBlade" : "Journey/SplitPrism",
                BossSpell.Juggle => guard ? "Journey/CrossShade" : "Journey/GlassStar",
                BossSpell.CardTrick => guard ? "Journey/ShadeEdge" : "Journey/ScarletPrism",
                BossSpell.HatTrick => guard ? "Journey/MirrorThrust" : "Journey/GlassEdge",
                BossSpell.LookingGlass => guard ? "Journey/Backslash" : "Journey/WatchingShard",
                BossSpell.KnightMarch => guard ? "Journey/WingThrust" : "Journey/WingCharge",
                BossSpell.Requiem => guard ? "Journey/HornThrust" : "Journey/HornCharge",
                BossSpell.CrownBind => guard ? "Journey/ChainEcho" : "Journey/CrownLink",
                BossSpell.Pendulum when !guard && chart.TargetWithId(note.id)?.ReboundFrom != null => "Journey/Cuff",
                BossSpell.Toll when !guard => "Journey/Chime",
                BossSpell.Seal => "Journey/SealEcho",
                BossSpell.Toll or BossSpell.Pendulum => guard ? "Journey/GuardMallet" : "Journey/Bell",
                _ when chart.Level.customBoss == null && BossHolds.Native(bossId) != HoldMotion.None =>
                    null,
                _ => bossId switch
                {
                    "Slime" => guard ? "Journey/JellyFist" : "Journey/Glob",
                    "FlowerHare" => guard ? "Journey/LeafDart" : "Journey/Carrot",
                    "LakeKoi" => guard ? "Journey/Icicle" : "Journey/Tide",
                    "MirrorJester" => guard ? "Journey/JesterKnife" : "Journey/DiamondCard",
                    _ => guard ? "Journey/Arrow" : "Journey/Quill"
                }
            };
        }

        private static float Charge(Target t, float beat) => SmoothStep(0, 1,
            Clamp01((beat - t.StartBeat) / Max(.01f, t.FirstRelease - t.StartBeat)));

        // 검의 접점을 기준으로 구한다. 높이가 낮은 편집기에서도 공중에 대기한 탄이 잘리지 않게 한다.
        private Vector2 SkyPoint(float x, float altitude)
        {
            var space = Min(1, Max(0, (_contact - _h * .19f) / 210));
            return new Vector2(x, _contact - (altitude > 0 ? altitude * space : altitude));
        }

        private bool TowerShot(Target shot)
        {
            if (Score.Level.customBoss != null || shot.Note.skin != Skin.Boss || !shot.Note.Required) return false;
            var spell = shot.Note.spell;
            return _game.currentBoss.bossId switch
            {
                "DrumBoar" => spell is BossSpell.RimCall or BossSpell.DrumRoll or BossSpell.CymbalEcho or BossSpell.DrumBreak,
                "IronRam" => spell is BossSpell.Phalanx or BossSpell.LockShot or BossSpell.Bulwark,
                _ => false
            };
        }

        private Vector2 NockArrow(Target shot, float beat)
        {
            // 대기 중인 화살은 발사선 아래에 둔다. 시위에서 가까운 순서대로 한 발씩 올린다.
            var i = shot.CastIndex;
            var spread = shot.Note.spell switch
            {
                BossSpell.CymbalEcho or BossSpell.DrumBreak when i >= 2 => 28,
                BossSpell.RimCall when i == 2 => 23,
                BossSpell.DrumRoll when i == 3 => 23,
                _ => 0
            };
            var ready = ArcherRelease - new Vector2(78 + i * 60 + spread, 0);
            var rack = SkyPoint(ready.x, 106 - 24 * i - .4f * spread);
            var start = DrawPosition(shot, rack, beat);
            var pull = SmoothStep(0, 1, InverseLerp(shot.ReleaseBeat - .38f, shot.ReleaseBeat, beat));
            return Vector2.Lerp(start, ArcherRelease, pull);
        }

        private Vector2 Formation(Target shot, float beat)
        {
            if (shot.Note.spell is BossSpell.KnightMarch or BossSpell.Requiem && IsKnight(shot))
            {
                // 칼을 뻗은 길이를 빼고 네 갑옷의 몸통을 일정 간격으로 세운다.
                var post = KnightPost(shot.CastIndex);
                var reach = (shot.Note.IsGuard ? 49 : 11.5f) * shot.Note.size;
                return new Vector2(post.x - reach, _contact + 13 - RoyalStep);
            }
            if (TowerShot(shot)) return NockArrow(shot, beat);
            if (shot.Note.spell == BossSpell.GateDrop && shot.BracedBy != null)
            {
                var slot = shot.BracedBy.FirstCut == shot ? 0 : 1;
                return DrawPosition(shot, SkyPoint(_hero + 216 + 95 * slot, 164 - 49 * slot), beat);
            }
            var prepared = DrawPosition(shot, GatherPosition(shot, beat), beat) + StageOffset(shot);
            if (Score.Level.customBoss != null || shot.Note.skin != Skin.Boss || !shot.Note.Required) return prepared;
            var id = _game.currentBoss.bossId;
            var spell = shot.Note.spell;
            var bow = id == "SiegeTurtle" && !shot.Note.IsGuard && spell is BossSpell.BoltRain or BossSpell.IronRain;
            if (!bow) return prepared;
            var strength = SmoothStep(0, 1, InverseLerp(shot.ReleaseBeat - .40f, shot.ReleaseBeat, beat));
            var release = new Vector2(_boss - 54, _floor - 117);
            return Vector2.Lerp(prepared, release, strength);
        }

        private Vector2 GatherPosition(Target shot, float beat)
        {
            var i = shot.CastIndex;
            var count = shot.CastSize;
            var rank = i - (count - 1) * .5f;
            var spread = rank / Max(1, (count - 1) * .5f);
            var t = Charge(shot, beat);
            var center = _source - 79;
            var fan = center + 63 * rank;
            var phase = (beat - shot.FirstRelease) * (_game.Mix.ReduceMotion ? 0 : .56f);
            var arrive = _game.Mix.ReduceMotion ? 0 : (1 - t) * 34;
            switch (shot.Note.spell)
            {
                case BossSpell.CrownBind:
                    return SkyPoint(fan - 51, i == 0 ? 47 : i == 3 ? 190 : 100 + i * 25);
                case BossSpell.Bulwark: return SkyPoint(_source - 105 + rank * 40, 138 + 76 * spread);
                case BossSpell.Shrapnel: return new Vector2(_source, _contact - 104);
                case BossSpell.SlimeSpring: return SkyPoint(fan, -21 + 46 * t);
                case BossSpell.Briar: return SkyPoint(fan, -22 + t * (81 + 46 * (i & 1)));
                case BossSpell.TidalWave: return SkyPoint(fan, -12 + t * (53 + 34 * (1 + Cos(i * 1.6f))));
                case BossSpell.Uproot: return SkyPoint(fan, -19 + t * (185 - 37 * (i & 1)));
                case BossSpell.Cannon: return SkyPoint(_source - 89 - (i & 1) * 64, 15 + i * 47);
                case BossSpell.Thunder:
                    return SkyPoint(_source - 134 + 87 * rank, 134 + 17 * (i & 1));
                case BossSpell.Toll:
                    return SkyPoint(_source - 198 + 31 * i, 63 + 46 * i - arrive);
                case BossSpell.Phalanx: return SkyPoint(_source - 123 + i * 39, 16 + 54 * i);
                case BossSpell.MoonOrbit:
                    // 첫 탄은 위쪽에서 풀려난다. 앞 기술이 지나가는 동안에도 남은 칼날은 보스 위에서 돈다.
                    var angle = 2 * PI * i / Max(1, count) + phase + .75f * PI;
                    return SkyPoint(_source + 4 + 81 * Cos(angle), 178 + 70 * Sin(angle));
                case BossSpell.LookingGlass: return SkyPoint(_source - 34 + rank * 48 + arrive, 37 + (i & 1) * 72);
                case BossSpell.Requiem:
                    return SkyPoint(_source - 112 + 79 * rank + arrive, 41 + 26 * (i & 1));
                default: return WeaponRack(shot, beat, t, fan, rank, spread);
            }
        }

        private Vector2 Prism(Target shot) => SkyPoint(Lerp(_hero, _source, .585f),
            (shot.CastIndex & 1) == 0 ? 164 : 8);

        private Vector2 Gate => SkyPoint(Lerp(_hero, _source, .61f), 95);

        // 대기 중에만 소환 위치를 갱신한다. 이미 떠난 탄이 공전하는 소환진에 끌려가지 않는다.
        private Vector2 SpellPoint(Target shot, float left)
        {
            var lead = shot.Lead;
            if (left >= lead) return Formation(shot, shot.Note.HitBeat - left);
            if (shot.BracedBy != null) return JointPosition(shot, left);
            var origin = Formation(shot, shot.ReleaseBeat);
            var goal = new Vector2(_hero, _contact);
            var u = shot.Remaining(left);
            var p = 1 - u;
            var at = Vector2.Lerp(goal, origin, u);
            if (shot.Note.spell is BossSpell.KnightMarch or BossSpell.Requiem && IsKnight(shot))
            {
                // 단 끝에서 내려와 검에 닿기 전에 발을 딛는다.
                var stride = Clamp01(p / .34f);
                var hop = _game.Mix.ReduceMotion ? 0 : 13 * Sin(PI * stride);
                at.y = Lerp(goal.y, origin.y + RoyalStep, u) - RoyalStep * (1 - stride * stride) - hop;
                return at;
            }
            var height = shot.Note.height;
            var arc = Sin(PI * p);
            switch (shot.Note.spell)
            {
                case BossSpell.SlimeSpring:
                    // 처음 솟은 점액은 한 번 지면을 짚고 더 낮게 튄다.
                    var hop = p < .54f ? p / .54f : (p - .54f) / .46f;
                    var floor = _contact + 21;
                    at.y = Lerp(p < .54f ? origin.y : floor, p < .54f ? floor : goal.y, hop) -
                        (p < .54f ? 93 : 51) * 4 * hop * (1 - hop) * height;
                    break;
                case BossSpell.Briar: at.y -= 109 * arc * height; break;
                case BossSpell.TidalWave: at.y -= 52 * Sin(3 * PI * p) * arc * height; break;
                case BossSpell.Uproot: at.y -= (origin.y - goal.y) * (u * u - u) * height; break;
                case BossSpell.Thunder:
                    at.y = Lerp(goal.y, origin.y, u * u * u * u);
                    break;
                case BossSpell.LookingGlass:
                    var mirror = Prism(shot);
                    at = p < .37f ? Vector2.Lerp(origin, mirror, p / .37f) :
                        Vector2.Lerp(mirror, goal, (p - .37f) / .63f);
                    break;
                case BossSpell.Requiem:
                    var gate = Gate;
                    at = p < .37f ? Vector2.Lerp(origin, gate, p / .37f) :
                        Vector2.Lerp(gate, goal, (p - .37f) / .63f);
                    at.y -= 36 * Sin(2 * PI * Clamp01((p - .37f) / .63f)) * u * height;
                    break;
                case BossSpell.Phalanx: case BossSpell.Cannon: case BossSpell.Bulwark: break;
                default:
                    at.y = WeaponHeight(shot, at.y, p, arc);
                    break;
            }
            return at;
        }

        internal static string PropKey(NoteData note, string bossId) => note.spell switch
        {
            BossSpell.Briar => bossId == "FlowerHare" ? "Journey/Bud" : "Journey/Vine",
            BossSpell.SlimeSpring when bossId == "SteamCrab" => "Journey/Crag",
            BossSpell.SlimeSpring when bossId == "MoonOwl" => "Journey/Spike",
            BossSpell.SlimeSpring => "Journey/Splash",
            BossSpell.TidalWave => "Journey/Wave",
            BossSpell.Uproot => "Journey/Crag",
            BossSpell.Cannon or BossSpell.Shrapnel => "Journey/Barrel",
            BossSpell.SeedSling => bossId == "FlowerHare" ? "Journey/Sling" : "Journey/Taproot",
            BossSpell.SpringCap => "Journey/SpringCap",
            BossSpell.WaterSkip => "Journey/Wave",
            BossSpell.Quake or BossSpell.WheelRoll => "Journey/Crag",
            BossSpell.GearWind => "Journey/Winder",
            BossSpell.WindShear => "Journey/WindCurl",
            BossSpell.StormDive => "Journey/Cloud",
            BossSpell.RimCall or BossSpell.DrumRoll or BossSpell.DrumBreak or BossSpell.CymbalEcho =>
                bossId == "DrumBoar" ? "Journey/BowDraw" : "Journey/WarDrum",
            BossSpell.CrossStitch or BossSpell.Shuttle or BossSpell.RibbonKnot => "Journey/SilkTie",
            BossSpell.LampRelay or BossSpell.PaperFlock or BossSpell.NightSignal or BossSpell.LeafFall => "Journey/CoalPan",
            BossSpell.Counterweight => "Journey/Winch",
            BossSpell.GateDrop => "Journey/Grille",
            BossSpell.LockShot => "Journey/Padlock",
            BossSpell.Eclipse => "Journey/Eclipse",
            BossSpell.HatTrick or BossSpell.CardTrick => bossId == "MirrorJester" ? "Journey/Hat" : "Journey/TallGlass",
            BossSpell.Pendulum => "Journey/Cuff",
            BossSpell.Toll => "Journey/Mallet",
            BossSpell.KnightMarch => "Journey/KnightRest",
            BossSpell.Thunder => "Journey/Cloud",
            BossSpell.LookingGlass => bossId == "MirrorJester" ? "Journey/Glass" : "Journey/TallGlass",
            BossSpell.Requiem => "Journey/KnightRest",
            BossSpell.Phalanx => "Journey/BowDraw",
            _ => null
        };

        private bool HasHangingBell => _game.currentBoss.bossId == "BellWraith" && Score.Level.customBoss == null;
        private Vector2 SealCenter => HasHangingBell ? Resonator + new Vector2(0, 26) : ShieldCenter;
        private Vector2 ShieldCenter => new(_boss - 61, _bossY + 11);

        private void DrawShield(Target first)
        {
            var shield = Performance.ShieldAt(first, _beat);
            if (shield.total == 0 || _beat > shield.finalBeat + 2.35f) return;
            var q = Charge(first, _beat);
            var impact = _beat - shield.lastImpact;
            var broken = shield.returned == shield.total && !_missPreview;
            var alpha = (_game.Mix.DimNotes ? .33f : 1) * q;
            var x = ShieldCenter.x;
            var y = ShieldCenter.y;
            var animate = !_game.Mix.ReduceMotion;
            if (broken)
            {
                if (impact >= .73f) return;
                if (animate && _game.Mix.Enabled(CueTrack.Effects))
                {
                    var t = Clamp01(impact / .73f);
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i * PI / 3;
                        var dx = (21 + 73 * t) * Cos(a);
                        var dy = (23 + 58 * t) * Sin(a) - 22 * t + 84 * t * t;
                        Body(Images["Journey/Shard"], x + dx, y + dy, 32 - 12 * t,
                            60 * i + t * 185, Alpha(Color.white, alpha * (1 - t * t)));
                    }
                }
                if (impact < .35f) Sparks(x, y, impact / .35f, Gold);
                alpha *= Clamp01(1 - impact / .2f);
            }
            else alpha *= Clamp01((shield.finalBeat + 2.05f - _beat) / .61f);
            if (alpha <= 0) return;
            var recoil = animate ? Sin(PI * Clamp01(impact / .28f)) : 0;
            var key = shield.returned == 0 ? "Journey/Ward" :
                shield.returned * 2 < shield.total ? "Journey/WardHit" : "Journey/WardCrack";
            Body(Images[key], x + 11 * recoil, y + (animate ? (1 - q) * 46 : 0),
                91 - 9 * recoil, -7 + 9 * recoil, Alpha(Color.white, alpha));
        }

        // 푸른 파동을 모두 되받아쳐야 봉인이 풀린다. 실패한 자물쇠는 매달린 채 사라진다.
        private void DrawSeal(Target first)
        {
            var seal = Performance.ShieldAt(first, _beat);
            if (seal.total == 0 || _beat > seal.finalBeat + 2.3f) return;
            var age = _beat - seal.lastImpact;
            var opened = seal.returned == seal.total && !_missPreview;
            var progress = _missPreview ? 0 : (float)seal.returned / seal.total;
            var q = Charge(first, _beat);
            var fade = opened ? 1 - Clamp01(age / .94f) : Clamp01((seal.finalBeat + 2 - _beat) / .6f);
            var color = Alpha(Color.white, q * fade * (_game.Mix.DimNotes ? .3f : 1));
            var swing = _game.Mix.ReduceMotion ? 0 : 17 * Sin(PI * Clamp01(age / .45f));
            var at = SealCenter;
            if (!HasHangingBell) Body(Images["Journey/Bell"], at.x, at.y - 18, 92, swing, color);
            var fall = opened && !_game.Mix.ReduceMotion ? Clamp01(age / .63f) : 0;
            Body(Images["Journey/Padlock"], at.x, at.y + 16 + 53 * fall * fall,
                56 - 25 * progress, -swing + fall * 110, color);
            if (opened && age < .38f) Sparks(at.x, at.y, age / .38f, Gold);
        }

        // 시전 도구는 탄보다 뒤에서 그린다. 동시에 같은 자리를 쓰는 문은 선두 한 장만 그린다.
        private void CastSource(Target shot)
        {
            var spell = shot.Note.spell;
            if (shot.BracedBy != null || BindHead(shot.Note) != null || shot.ReboundFrom != null ||
                shot.ReboundTo != null && spell == BossSpell.Pendulum) return;
            if (spell == BossSpell.Quake) { DrawFault(shot); return; }
            if (spell is BossSpell.GateDrop or BossSpell.Phalanx or BossSpell.KnightMarch or BossSpell.LockShot) return;
            if (spell is BossSpell.Briar or BossSpell.SeedSling && _game.currentBoss.bossId == "BriarTree")
            {
                FlexBranch(shot);
                return;
            }
            if (spell == BossSpell.JellyPunch && _game.currentBoss.bossId == "SlimePrince") return;
            if (spell == BossSpell.Thunder) { DrawThunder(shot); return; }
            if (spell == BossSpell.Toll || spell == BossSpell.CardTrick) return;
            var age = _beat - shot.ReleaseBeat;
            if (spell == BossSpell.Requiem && IsKnight(shot)) return;
            var delayed = spell is BossSpell.LookingGlass or BossSpell.Requiem;
            // 대기 중인 탄마다 같은 문을 덧그리지 않는다. 같은 줄의 마지막 탄이 지나갈 때 닫는다.
            if (spell == BossSpell.LookingGlass && shot.CastIndex + 2 < shot.CastSize) return;
            if (spell == BossSpell.Requiem && shot.CastIndex + 1 < shot.CastSize) return;
            if (age > (delayed ? shot.Lead * .68f : .44f)) return;
            var q = Charge(shot, _beat);
            var fade = 1 - Clamp01((age - (delayed ? shot.Lead * .43f : 0)) / (delayed ? .25f * shot.Lead : .44f));
            var at = Formation(shot, Min(_beat, shot.ReleaseBeat));
            var c = Alpha(Color.white, q * fade * (_game.Mix.DimNotes ? .33f : 1));
            var animated = !_game.Mix.ReduceMotion;
            var v = animated ? (1 - fade) : 0;
            var light = _game.Mix.Enabled(CueTrack.Effects) && !_game.Mix.HideFlashes;
            var size = shot.Note.size;
            if (age <= 0 && light)
            {
                var soon = SmoothStep(0, 1, Clamp01(1 + age / .55f));
                _canvas.Light(at.x, at.y, 105 * size, 91 * size,
                    Alpha(shot.Note.IsGuard ? Cold : Warm, c.a * (.24f + .7f * soon) * _glow));
            }
            if (spell is >= BossSpell.RimCall and <= BossSpell.Counterweight)
            {
                DrawCampWeapon(shot, at, c, q, fade);
                return;
            }
            var key = PropKey(shot.Note, _game.currentBoss.bossId);
            if (key == null && spell is not (BossSpell.JellyPunch or BossSpell.StormLink)) return;
            var prop = key == null ? null : Images[key];
            switch (spell)
            {
                case BossSpell.Briar:
                    var length = _floor - at.y;
                    _canvas.Line(new Vector2(at.x, _floor), at, 5, Alpha(new Color(.12f, .33f, .14f), c.a));
                    _canvas.Prop(prop, at.x, at.y + 13, 43, Min(54, length) * q, c);
                    break;
                case BossSpell.SlimeSpring:
                    _canvas.Prop(prop, at.x, _floor + 4, 62, 40 * q * fade, c, grounded: true);
                    break;
                case BossSpell.TidalWave:
                    _canvas.Prop(prop, at.x - 32 * v, _floor + 6, 93, 73 * q * fade, c, grounded: true);
                    break;
                case BossSpell.Uproot:
                    _canvas.Prop(prop, at.x, _floor + 5, 78, 46 * q * fade, c, grounded: true);
                    break;
                case BossSpell.Shrapnel:
                case BossSpell.Cannon:
                    _canvas.Prop(prop, at.x + 30 + 18 * Sin(v * PI), at.y, 72, 45, c);
                    break;
                case BossSpell.LookingGlass:
                    var prism = Prism(shot);
                    var sign = (shot.CastIndex & 1) == 0 ? -1 : 1;
                    if (_game.currentBoss.bossId == "MirrorJester")
                        _canvas.Prop(prop, prism.x, prism.y, 61, 79, c, 26 * sign);
                    else
                    {
                        var rim = new Vector2(9 * sign, 26);
                        _canvas.Line(prism - rim, prism + rim, 7, Alpha(Ink, c.a));
                        _canvas.Line(prism - rim, prism + rim, 4, Alpha(new Color(.89f, .74f, 1), c.a));
                    }
                    break;
                case BossSpell.Requiem:
                    var gate = Gate;
                    _canvas.Prop(prop, gate.x, gate.y, 103, 125, c, animated ? _beat * 18 : 0);
                    break;
                default:
                    DrawEquipment(shot, prop, at, c, q, fade);
                    break;
            }
        }

        private float FlightAngle(Target shot, float left)
        {
            if (shot.Note.spell == BossSpell.None)
                return shot.Note.IsGuard ? Cos(PI * Clamp01(left / shot.Lead)) * 13 : 4 * Sin(_beat * 6.28f);
            if (left >= shot.Lead) return 0;
            var before = Point(shot, Min(shot.Lead, left + .025f));
            var after = Point(shot, Max(0, left - .025f));
            var delta = before - after;
            return Clamp(Atan2(delta.y, Max(.01f, delta.x)) * Rad2Deg, -58, 58);
        }

        private void SpellTrail(Target t, Vector2 at, float left, float size, float alpha, StageLayer custom)
        {
            if (left <= 0 || left >= t.Lead || _game.Mix.ReduceMotion ||
                !_game.Mix.Enabled(CueTrack.Effects)) return;
            var note = t.Note;
            var tint = note.mechanic == Mechanic.Split ? new Color(.86f, .38f, 1) :
                note.IsGuard ? Cold : Warm;
            if (note.spell == BossSpell.LookingGlass || note.spell == BossSpell.Requiem && !IsKnight(t))
            {
                var impact = .63f - t.Remaining(left);
                if (impact >= 0 && impact < .16f)
                {
                    var focus = note.spell == BossSpell.LookingGlass ? Prism(t) : Gate;
                    Sparks(focus.x, focus.y, impact / .16f, tint);
                }
            }
            if (note.IsGuard || t.Path == Flight.Dart || custom != null && custom.trail != ProjectileTrail.Default) return;
            var previous = at;
            for (var i = 1; i <= 3; i++)
            {
                var time = Min(t.Lead, left + .033f * t.Lead * i);
                var p = Point(t, time);
                if ((p - previous).sqrMagnitude < .25f) break;
                _canvas.Line(previous, p, size * (16 - 4 * i), Alpha(tint, alpha * (.56f - .13f * i)));
                previous = p;
                if (time == t.Lead) break;
            }
        }
    }
}
