using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using Brush = _02.Scripts.Level.BattleCanvas.Brush;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 손으로 칠 리듬을 먼저 보여 준다. 다음 탄의 준비가 앞 탄의 발사 자세를 덮지 않게 한다.
        private float _drawBack, _fastDraw;
        private bool _fastGuard;

        private void ReadPose(Target t)
        {
            if (_beat >= t.ReleaseBeat || !t.HasTell) return;
            var pull = t.WindBack(_beat);
            _drawBack = Max(_drawBack, pull);
            if (t.Path != Flight.Dart) return;
            var lift = SmoothStep(0, 1, InverseLerp(Max(t.StartBeat, t.TellBeat - .5f), t.TellBeat, _beat));
            var fast = Max(pull, lift * .79f);
            if (fast <= _fastDraw) return;
            _fastDraw = fast;
            _fastGuard = t.Note.IsGuard;
        }

        // 같은 순간에 두 기술을 준비해도 먼저 나갈 무기를 가리지 않는다.
        // 악보와 화면이 정해질 때 대열 전체를 한 번만 옮긴다. 발사 후나 구간 이동 때 다시 줄 세우지 않는다.
        private BeatChart _stagedChart;
        private float _stagedWidth, _stagedHeight;
        private bool _still;
        private readonly Dictionary<Target, Vector2> _staging = new();
        private readonly List<(Vector2 delta, float radius, float weight)> _clearance = new();

        private Vector2 StageOffset(Target shot) => _staging.TryGetValue(shot, out var offset) ? offset : Vector2.zero;

        private void StageCasts(BeatChart chart)
        {
            if (chart == _stagedChart && Approximately(_w, _stagedWidth) && Approximately(_h, _stagedHeight) &&
                _game.Mix.ReduceMotion == _still) return;
            _stagedChart = chart;
            _stagedWidth = _w;
            _stagedHeight = _h;
            _still = _game.Mix.ReduceMotion;
            _staging.Clear();
            _obstacles.Clear();
            PrepareVenue(chart);
            var obstacle = BossHolds.Native(chart.Level.bossId);
            if (chart.Level.customBoss == null && obstacle is HoldMotion.Root or HoldMotion.Harpoon or
                HoldMotion.Reflection or HoldMotion.Toll or HoldMotion.Fire)
            {
                foreach (var t in chart.Hits)
                    if (t.Motion == obstacle) _obstacles.Add(t);
            }

            var targets = chart.Launches;
            for (var i = 0; i < targets.Length; i++)
            {
                var first = targets[i];
                if (!first.CanGather || first.CastIndex != 0) continue;
                if (TowerShot(first) || first.Note.spell == BossSpell.GateDrop) continue;
                if (first.Note.spell == BossSpell.FeatherFan && _game.currentBoss.bossId == "Sparrow") continue;
                if (first.Note.spell is BossSpell.KnightMarch or BossSpell.Requiem && IsKnight(first)) continue;
                var spell = first.Note.spell;
                var grounded = spell is BossSpell.Briar or BossSpell.SlimeSpring or BossSpell.TidalWave
                    or BossSpell.Uproot or BossSpell.SpringCap or BossSpell.WheelRoll or BossSpell.Quake;
                _clearance.Clear();
                var min = new Vector2(_w, _h);
                var max = Vector2.zero;
                var from = chart.FirstVisible(first.StartBeat);
                for (var a = first; a != null; a = a.NextInCast)
                {
                    var origin = Formation(a, a.ReleaseBeat);
                    min = Vector2.Min(min, origin);
                    max = Vector2.Max(max, origin);
                    for (var j = from; j < targets.Length && targets[j].StartBeat <= a.ReleaseBeat; j++)
                    {
                        var b = targets[j];
                        if (b.CanGather && (j >= i || first.FirstRelease == b.FirstRelease &&
                            first.Note.groupId == b.Note.groupId && b.CastSize > 1)) continue;
                        if (b.Parent != null || b.Note.mechanic == Mechanic.Decoration) continue;
                        var start = Max(first.StartBeat, b.StartBeat);
                        var stop = Min(a.ReleaseBeat, b.ReleaseBeat + .54f * b.Lead);
                        if (stop < start) continue;
                        // 뒤에 놓인 기본 탄과 분열 전의 큰 몸통도 자리 하나를 차지한다.
                        var steps = Clamp(CeilToInt((stop - start) * 8), 1, 48);
                        for (var n = 0; n <= steps; n++)
                        {
                            var beat = Lerp(start, stop, (float)n / steps);
                            var p = Formation(a, beat);
                            min = Vector2.Min(min, p);
                            max = Vector2.Max(max, p);
                            var delta = p - Point(b, b.Note.HitBeat - beat);
                            var gap = Radius(a, beat) + Radius(b, beat) + 5;
                            if (Abs(delta.x) > gap + 146 || Abs(delta.y) > gap + (grounded ? 0 : 146)) continue;
                            var accent = Abs(a.TellBeat - beat) < .1f || b.HasTell && Abs(b.TellBeat - beat) < .1f;
                            _clearance.Add((delta, gap * gap, accent ? 18 : beat <= b.ReleaseBeat ? 5 : 1));
                        }
                    }
                }
                if (_clearance.Count == 0) continue;
                // 거울과 문 뒤에 출발점을 둔다. 발톱은 앞선 탄을 추월하지 않도록 보스 쪽에 모은다.
                var left = spell switch
                {
                    BossSpell.Requiem or BossSpell.LookingGlass => Gate.x + 13,
                    BossSpell.Talons => _source - 168,
                    _ => _source - 272
                };
                var chosen = Vector2.zero;
                var best = float.MaxValue;
                // 가까운 자리부터 찾고, 사방이 찼을 때도 검 쪽을 막거나 화면 밖으로 밀지 않는다.
                for (var row = 0; row <= (grounded ? 0 : 8); row++)
                for (var col = 0; col <= 10; col++)
                {
                    if (best == 0) break;
                    var offset = new Vector2(Step(col), -Step(row));
                    if (offset.x != 0 && (min.x + offset.x < left || max.x + offset.x > _source + 117)) continue;
                    if (offset.y != 0 && (min.y + offset.y < _h * .10f || max.y + offset.y > _contact + 26)) continue;
                    var cost = offset.sqrMagnitude * .00002f;
                    if (cost >= best) continue;
                    foreach (var sample in _clearance)
                    {
                        var dx = sample.delta.x + offset.x;
                        if (dx * dx >= sample.radius) continue;
                        var dy = sample.delta.y + offset.y;
                        var d = dx * dx + dy * dy;
                        if (d < sample.radius) cost += (.2f + (1 - d / sample.radius) * 14) * sample.weight;
                        if (cost >= best) break;
                    }
                    if (cost >= best) continue;
                    chosen = offset;
                    best = cost;
                }
                if (chosen == Vector2.zero) continue;
                for (var shot = first; shot != null; shot = shot.NextInCast) _staging[shot] = chosen;
            }

            static float Step(int i) => (i % 2 == 1 ? 1 : -1) * (((i + 1) / 2) switch
            {
                1 => 62, 2 => 97, 3 => 146, 4 => 36, 5 => 115, _ => 0
            });
            float Radius(Target shot, float beat) =>
                (shot.Note.IsHold ? 35 : shot.Note.IsGuard ? 24 : 18) * Max(.5f, ProjectileScale(shot, beat));
        }

        private Vector2 DrawPosition(Target shot, Vector2 at, float beat)
        {
            if (_game.Mix.ReduceMotion) return at;
            var pull = shot.WindBack(beat);
            var fast = shot.Path == Flight.Dart;
            // 수평으로 당기는 기술은 자체 동작을 살리고 속공에만 더 큰 반동을 준다.
            var distance = (fast ? 20 : 8) * pull;
            return at + new Vector2(distance, -distance * .52f);
        }

        // 속공은 발사 전에 양쪽 공기가 탄으로 빨려 든다. 번쩍임을 꺼도 선과 실제 무기는 남긴다.
        private void QuickDraw(Target t, Vector2 at, float size, float alpha)
        {
            var strength = SmoothStep(0, 1, InverseLerp(Max(t.StartBeat, t.TellBeat - .55f), t.TellBeat, _beat));
            if (strength <= 0) return;
            var q = InverseLerp(t.TellBeat, t.ReleaseBeat, _beat);
            var ink = t.Note.IsGuard ? Cold : Gold;
            var forward = (at - new Vector2(_hero, _contact)).normalized;
            var normal = new Vector2(-forward.y, forward.x);
            var still = _game.Mix.ReduceMotion;
            var length = still ? 39 : 63 - 32 * q;
            for (var i = -1; i <= 1; i += 2)
            {
                var offset = i * normal;
                var near = at + forward * (10 * size) + offset * (size * 10);
                var bend = near + forward * (.43f * length) + offset * (size * 6);
                var far = near + forward * length + offset * (.41f * length + (i == 1 ? 3 : -3));
                var line = Alpha(Ink, .82f * alpha * strength);
                var glow = Alpha(ink, alpha * strength);
                _canvas.Line(bend, far, 3.5f, line);
                _canvas.Line(near, bend, 6, line);
                _canvas.Line(bend, far, 1.9f, glow);
                _canvas.Line(near, bend, 4, glow);
                if (still || !_game.Mix.Enabled(CueTrack.Effects)) continue;
                var air = Repeat((_beat - t.TellBeat) * 2.1f + .25f * i, 1);
                var tip = Vector2.Lerp(far, near, air) + offset * (7 - air * 5);
                _canvas.Line(tip, tip + forward * (18 * Sin(PI * air)), 1.9f, Alpha(Color.white, alpha * strength));
            }
        }

        // 시전 중에도 각 무기는 독립된 자리를 쓴다. 앞 탄이 떠나도 뒤 탄의 번호는 바뀌지 않는다.
        private Vector2 WeaponRack(Target shot, float beat, float build, float row, float rank, float spread)
        {
            var i = shot.CastIndex;
            var side = (i & 1) == 0 ? 1 : -1;
            var action = _game.Mix.ReduceMotion ? 0 : 1 - build;
            var pull = _game.Mix.ReduceMotion ? 0 : shot.WindBack(beat);
            var phase = _game.Mix.ReduceMotion ? 0 : (beat - shot.FirstRelease) * PI;
            switch (shot.Note.spell)
            {
                case BossSpell.FeatherFan:
                    if (Score.Level.customBoss == null && _game.currentBoss.bossId == "Sparrow" && shot.CastSize == 3)
                        return Nest + new Vector2(.206f * RackSize.x * rank + 9 * action, 9 * action);
                    return SkyPoint(row + 71 * action, Lerp(152 - 73 * spread * spread, 30 - 25 * spread * spread, action));
                case BossSpell.JellyPunch:
                    return SkyPoint(_source - 116 + rank * 47 + 38 * pull, 96 + spread * 58);
                case BossSpell.SeedSling:
                    return SkyPoint(row + 26 * pull, 43 + 23 * build + 54 * (i & 1));
                case BossSpell.SpringCap:
                    return SkyPoint(row, -12 + build * 31 - 10 * pull);
                case BossSpell.DrawBlade:
                    return SkyPoint(_source - 53 + 24 * rank + 30 * pull, 96 + 62 * rank);
                case BossSpell.WaterSkip:
                    return SkyPoint(row, 5 + build * 41 + 23 * Cos(phase - i));
                case BossSpell.WheelRoll:
                    return SkyPoint(row + 33 * action, -18 + 19 * pull);
                case BossSpell.Quake:
                    return SkyPoint(row, -17 + build * (shot.Note.IsGuard ? 11 : 31) + 23 * pull);
                case BossSpell.GearWind:
                    return SkyPoint(_source - 105 + rank * 59, 91 + 23 * side);
                case BossSpell.PincerSnap:
                    return SkyPoint(row - 12 * pull, 91 + (79 - 29 * pull) * side);
                case BossSpell.WindShear:
                    return SkyPoint(row, 92 + side * (67 - action * 49));
                case BossSpell.StormLink:
                    return SkyPoint(row, 119 + 46 * side + 16 * pull);
                case BossSpell.StormDive:
                    return SkyPoint(row + 44 * action, 193 - 35 * (i & 1) - 140 * action);
                case BossSpell.RimCall:
                    return SkyPoint(row - 24, shot.Note.IsGuard ? 171 + 21 * pull : 63 + 12 * pull);
                case BossSpell.DrumRoll:
                    return SkyPoint(row - 21, shot.Note.IsGuard ? 118 + side * 27 + 29 * pull : 36);
                case BossSpell.CymbalEcho:
                    // 두 번씩 쏘고 쉬는 박이 보이도록 화살 두 쌍을 위아래로 나눈다.
                    return SkyPoint(row - 22 + 7 * rank, (i < 2 ? 69 : 162) + side * 10 + 11 * pull);
                case BossSpell.DrumBreak:
                    return SkyPoint(row - 24, (i < 2 ? 52 : 144) + 34 * (i & 1) + 21 * pull);
                case BossSpell.CrossStitch:
                    return SkyPoint(row - 17 + 19 * action, 100 + side * (63 - 17 * action));
                case BossSpell.Shuttle:
                    return SkyPoint(row - 16, 92 - 76 * spread + 13 * pull);
                case BossSpell.ThreadPull:
                    return SkyPoint(row - 37, i == 0 ? 28 : 119 + side * 38);
                case BossSpell.RibbonKnot:
                    return SkyPoint(row - 27 + 18 * action, 111 - (42 + 12 * pull) * side);
                case BossSpell.LampRelay:
                    return SkyPoint(row - 9, 111 + 30 * Cos(rank * 2) + 20 * pull);
                case BossSpell.PaperFlock:
                    return SkyPoint(row - 14, 70 + 59 * i - 20 * action);
                case BossSpell.LeafFall:
                    return SkyPoint(row - 21 + 8 * Sin(phase), 164 - 63 * (i & 1) + 9 * pull);
                case BossSpell.NightSignal:
                    return SkyPoint(row - 22, shot.Note.IsGuard ? 153 + 21 * (i & 1) : 48);
                case BossSpell.BoltRain:
                    return SkyPoint(_source - 151 + 46 * rank + 17 * pull, 105 + 54 * rank);
                case BossSpell.IronRain:
                    return SkyPoint(row - 11, shot.Note.IsGuard ? 178 - 37 * (i & 1) : i == 0 ? 57 : 2);
                case BossSpell.HarpoonLine:
                    return SkyPoint(row - 47, i == 0 ? 24 : 83 + 59 * (i & 1));
                case BossSpell.Counterweight:
                    return SkyPoint(row - 41, 123 + 41 * spread - 15 * pull);
                case BossSpell.GateDrop:
                    return SkyPoint(row, 120 + 78 * action - 20 * pull);
                case BossSpell.LockShot:
                    return SkyPoint(_source - 73 + rank * 53, 85 + (47 + 18 * pull) * side);
                case BossSpell.NightDive:
                    return SkyPoint(row, 153 + 52 * spread - 86 * action);
                case BossSpell.Eclipse:
                    return SkyPoint(_source - 102 + 93 * spread, 125 + side * (51 + 12 * pull));
                case BossSpell.Talons:
                    return SkyPoint(row, 87 + 76 * side);
                case BossSpell.CardTrick:
                    return SkyPoint(row + 48 * action, 141 - 40 * spread * spread + 20 * pull - 41 * action);
                case BossSpell.HatTrick:
                    return SkyPoint(_source - 59 + 52 * action - 19 * rank, 88 + rank * 52);
                case BossSpell.Juggle:
                    return SkyPoint(row, 99 + side * 57 * Cos(phase) + 24 * pull);
                case BossSpell.KnightMarch:
                    return SkyPoint(_source - 142 + rank * 83, 4 + 26 * (i & 1));
                case BossSpell.Pendulum:
                    return SkyPoint(row + 57 * Sin(phase), 78 + 21 * (1 - Cos(2 * phase)));
                case BossSpell.Seal:
                    return SkyPoint(_source - 95 + rank * 58, 168 + 35 * side);
                default:
                    return SkyPoint(row, 180 - 71 * spread * spread);
            }
        }

        // 수평 이동은 기존 비행 곡선에 맡긴다. 높이의 처음과 끝은 항상 실제 발사점과 검이다.
        private float WeaponHeight(Target t, float y, float p, float arc)
        {
            var size = t.Note.height;
            var side = (t.CastIndex & 1) == 0 ? 1 : -1;
            var hop = Abs(Sin(2 * PI * p));
            return t.Note.spell switch
            {
                BossSpell.FeatherFan => y + 32 * arc * side * size,
                BossSpell.JellyPunch or BossSpell.DrawBlade or BossSpell.LockShot or BossSpell.Seal => y,
                BossSpell.SeedSling => y - 77 * arc * size,
                BossSpell.SpringCap => y - 145 * arc * size,
                BossSpell.WaterSkip => y + 29 * arc * size - (72 - p * 31) * hop * size,
                BossSpell.WheelRoll => y + 5 * arc * size,
                BossSpell.Quake => t.Note.IsGuard ? y - 6 * arc * size : y - (111 + 32 * (t.CastIndex & 1)) * arc * size,
                BossSpell.GearWind => y + side * 28 * arc * size,
                BossSpell.PincerSnap => y + side * 52 * arc * size,
                BossSpell.WindShear => y - side * 63 * Sin(2 * PI * p) * arc * size,
                BossSpell.StormLink => y - 25 * arc * size,
                BossSpell.StormDive => y + 51 * arc * size,
                BossSpell.RimCall or BossSpell.DrumBreak => y - (t.Note.IsGuard ? 26 : 53) * arc * size,
                BossSpell.DrumRoll => t.Note.IsGuard ? y + 22 * arc * size : y - 61 * arc * size,
                BossSpell.CymbalEcho => y - side * 32 * arc * size,
                BossSpell.CrossStitch => y + side * 74 * arc * size,
                BossSpell.Shuttle => y - side * 25 * Sin(2 * PI * p) * arc * size,
                BossSpell.RibbonKnot => y - side * 47 * arc * size,
                BossSpell.ThreadPull or BossSpell.HarpoonLine or BossSpell.BoltRain => y,
                BossSpell.LampRelay => y - (t.Note.IsGuard ? 18 : 62) * arc * size,
                BossSpell.PaperFlock => y + 51 * arc * size,
                BossSpell.LeafFall => y - side * 28 * Sin(2 * PI * p) * arc * size,
                BossSpell.NightSignal => y + (t.Note.IsGuard ? 38 : -57) * arc * size,
                BossSpell.IronRain => t.Note.IsGuard ? y - 51 * arc * size : y,
                BossSpell.Counterweight => y + 32 * arc * size,
                BossSpell.GateDrop => y + 67 * arc * size,
                BossSpell.NightDive => y - 39 * arc * size,
                BossSpell.Eclipse => y + side * 94 * arc * size,
                BossSpell.Talons => y + side * 76 * arc * size,
                BossSpell.CardTrick => y - 24 * Sin(3 * PI * p) * arc * size,
                BossSpell.HatTrick => y - side * 56 * arc * size,
                BossSpell.Juggle => y - 85 * arc * size,
                BossSpell.Toll => y - 18 * arc * size,
                BossSpell.KnightMarch => y - (29 + 28 * side) * arc * size,
                BossSpell.Pendulum => y + 55 * Sin(2 * PI * p) * arc * size,
                _ => y - (t.Path == Flight.Dart ? 0 : t.Lift((1 - p) * t.Lead) * .42f)
            };
        }

        private float WeaponAngle(Target shot, float left, float angle)
        {
            if (_game.Mix.ReduceMotion) return angle;
            var ready = left >= shot.Lead;
            var pull = shot.WindBack(_beat);
            var side = (shot.CastIndex & 1) == 0 ? 1 : -1;
            var thrown = Clamp01(1 - left / shot.Lead);
            // 대기 각도에서 비행 방향까지 돌아가는 짧은 구간을 둔다.
            var flight = Lerp(0, angle, SmoothStep(0, 1, 6 * thrown));
            var phase = (_beat - shot.FirstRelease) * PI;
            return shot.Note.spell switch
            {
                BossSpell.WheelRoll => ready ? 22 * pull : -720 * (1 - shot.Remaining(left)),
                BossSpell.GearWind => side * (phase * 9 + 46 * thrown),
                BossSpell.PincerSnap => shot.Note.IsGuard ? -9 * pull : flight,
                BossSpell.DrawBlade => ready ? -64 * (1 - InverseLerp(shot.TellBeat - .43f, shot.TellBeat, _beat)) : flight,
                BossSpell.CardTrick => -23 * (shot.CastIndex - (shot.CastSize - 1) * .5f) * (1 - thrown) + 360 * thrown,
                BossSpell.Juggle => side * ((phase / PI + 1) * 125 + 260 * thrown),
                BossSpell.Toll => ready ? 0 : flight * .54f,
                BossSpell.Pendulum => ready ? -31 * Sin(phase) :
                    Lerp(-31 * Sin((shot.ReleaseBeat - shot.FirstRelease) * PI), angle, SmoothStep(0, 1, thrown * 5)),
                BossSpell.RimCall or BossSpell.DrumRoll or BossSpell.DrumBreak or BossSpell.CymbalEcho
                    or BossSpell.Phalanx or BossSpell.LockShot or BossSpell.LeafFall => flight,
                BossSpell.CrossStitch or BossSpell.Shuttle => shot.Note.IsGuard ? flight : -330 * thrown,
                BossSpell.RibbonKnot => shot.Note.IsGuard ? flight : 21 * side * pull + 24 * Sin(PI * 3 * thrown),
                BossSpell.LampRelay or BossSpell.NightSignal => shot.Note.IsGuard ? flight : 12 * Sin(phase) * (1 - thrown),
                BossSpell.PaperFlock or BossSpell.BoltRain => flight,
                BossSpell.IronRain or BossSpell.Counterweight => shot.Note.IsGuard ? -240 * thrown : flight,
                BossSpell.GateDrop => ready ? -90 : Lerp(-90, angle, SmoothStep(0, 1, 4 * thrown)),
                _ => ready ? 21 * pull : flight
            };
        }

        private void DrawEquipment(Target shot, Texture2D prop, Vector2 at, Color tint, float q, float fade)
        {
            var beat = Min(_beat, shot.ReleaseBeat);
            var pull = _game.Mix.ReduceMotion ? 0 : shot.WindBack(beat);
            var phase = _game.Mix.ReduceMotion ? 0 : (_beat - shot.FirstRelease) * PI;
            var x = at.x;
            var y = at.y;
            var side = (shot.CastIndex & 1) == 0 ? 1 : -1;
            var offset = StageOffset(shot);
            var row = _source + offset.x - 79 + 63 * (shot.CastIndex - (shot.CastSize - 1) * .5f);
            var launch = 1 - fade;
            switch (shot.Note.spell)
            {
                case BossSpell.JellyPunch:
                    // 출발 때까지 주먹을 끌어당긴다. 날아가는 동안 늘어난 팔이 뒤늦게 끊어진다.
                    var hand = new Vector2(_source + 49, _contact - 41);
                    var punch = Point(shot, Max(.01f, shot.Note.HitBeat - _beat));
                    _canvas.Line(hand, punch, 11 * fade, Alpha(Ink, tint.a));
                    _canvas.Line(hand, punch, 7 * fade, Alpha(new Color(.31f, .89f, .62f), tint.a));
                    return;
                case BossSpell.SeedSling:
                    var fork = new Vector2(row - 18, y);
                    _canvas.Prop(prop, fork.x, y + 13, 53, 69, tint);
                    var band = new Vector2(x - launch * 25, y);
                    _canvas.Line(fork + new Vector2(-19, -12), band, 4, Alpha(Ink, tint.a));
                    _canvas.Line(fork + new Vector2(15, -12), band, 4, Alpha(Ink, tint.a));
                    return;
                case BossSpell.SpringCap:
                    var scale = (.64f + .34f * q - .24f * pull + .22f * Sin(PI * launch));
                    _canvas.Prop(prop, x, _floor + 3, 60, 45 * scale, tint, grounded: true);
                    return;
                case BossSpell.WaterSkip:
                    _canvas.Prop(prop, x, _floor + 3, 63, 37 * q * fade, tint, grounded: true);
                    return;
                case BossSpell.WheelRoll:
                    _canvas.Prop(prop, x, _floor + 4, 82, (25 + launch * 28) * q, tint, grounded: true);
                    return;
                case BossSpell.GearWind:
                    if (shot.CastIndex + 1 == shot.CastSize)
                        Body(prop, x + 27, y - 36, 52, phase * 66, tint);
                    return;
                case BossSpell.WindShear:
                    _canvas.Prop(prop, x + 22, y, 74, 37, tint, 7 * side);
                    return;
                case BossSpell.StormLink:
                    var next = shot.NextInCast;
                    var prevPoint = next == null ? SkyPoint(_source + 52, 97) : Formation(next, beat);
                    var kink = (prevPoint + at) * .5f + new Vector2(-11 * side, -6);
                    var line = Alpha(new Color(.63f, .92f, 1), tint.a);
                    _canvas.Line(prevPoint, kink, 2.4f + 4 * pull, line);
                    _canvas.Line(kink, at, 2.4f + 4 * pull, line);
                    return;
                case BossSpell.StormDive:
                    _canvas.Prop(prop, x, y - 20, 87, 43, tint);
                    return;
                case BossSpell.Eclipse:
                    if (shot.CastIndex + 1 == shot.CastSize)
                    {
                        var dark = SkyPoint(_source - 102, 125) + offset;
                        var cover = _game.Mix.ReduceMotion ? 1 : q * (1 - launch * .32f);
                        Body(prop, dark.x, dark.y, 99 * cover, phase * 8, tint);
                    }
                    return;
                case BossSpell.HatTrick:
                    if (_game.currentBoss.bossId == "MirrorJester" && shot.CastIndex + 1 == shot.CastSize)
                        Body(prop, _source + offset.x - 13, _contact + offset.y - 89, 101, -11 + pull * 19, tint);
                    return;
                case BossSpell.Pendulum:
                    var hook = SkyPoint(row, 217) + new Vector2(0, offset.y);
                    _canvas.Line(hook, at, 5, Alpha(Ink, tint.a));
                    _canvas.Line(hook, at, 2, Alpha(Gold, tint.a));
                    Body(prop, hook.x, hook.y, 28, 0, tint);
                    return;
                case BossSpell.KnightMarch:
                    _canvas.Prop(prop, x, _floor + 4, 66, 36 * fade * q, tint, grounded: true);
                    return;
            }
        }

        // 쪼개지기 전에는 몸통만 판정이 없다. 달린 조각의 무기와 빛은 실제 입력에서 읽는다.
        private void LoadedShell(Target parent, Vector2 center, float width, float alpha)
        {
            var first = parent.FirstFragment;
            if (first == null) return;
            var n = 0;
            for (var child = first; child != null && n < 5; child = child.NextFragment) n++;
            var left = parent.Note.HitBeat - _beat;
            var spread = SmoothStep(0, 1, left / .26f);
            if (spread <= 0) return;
            var i = 0;
            for (var child = first; child != null && i < n; child = child.NextFragment, ++i)
            {
                var role = child.Note.IsGuard;
                var preview = child.Note.HitBeat - Target.AnticipationBeats;
                var load = _game.Mix.ReduceMotion ? 0 : Clamp01(1 - Abs(_beat - preview) / .26f);
                var y = (i - .5f * (n - 1)) * Min(35, width * .5f) * spread;
                var x = -width * (.41f + .1f * load) * spread;
                var rim = new Brush(role ? 2 : 1, role ? 2.7f : 1.9f, _glow, load);
                var size = Min(39, width * (role ? .56f : .48f)) * (1 + .16f * load);
                Body(Art(child.Note), center.x + x, center.y + y, size, 0, Alpha(Color.white, alpha * spread), rim, note: child.Note);
            }
        }
    }
}
