using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 종의 금과 왕좌의 붕괴는 같은 열 번의 울림을 센다. 뒤에 버티기를 추가해도 앞 구간은 유지한다.
        private const int TollLimit = 10;
        private readonly List<Vector2> _dives = new();
        private readonly List<Target> _locks = new();
        private float _diveDepth, _breach, _ripples;

        private void PrepareVenue(BeatChart chart)
        {
            _dives.Clear();
            _locks.Clear();
            var level = chart.Level;
            if (level.customBoss != null || level.movement == BattleMovement.Legacy) return;
            if (level.bossId == "IronRam")
            {
                foreach (var t in chart.Hits)
                    if (t.Note.mechanic == Mechanic.Break && t.OtherCut != null)
                        _locks.Add(t);
            }
            if (level.bossId != "RiverSerpent") return;

            // 마지막 발사부터 다음 기술의 준비까지 빈 곳만 쓴다. 갈라진 물결은 이미 물 위에 나왔다.
            var free = float.NegativeInfinity;
            foreach (var t in chart.Launches)
            {
                if (t.Parent != null) continue;
                var start = free + .18f;
                var end = t.StartBeat - .08f;
                if (free >= 0 && end - start >= 1.58f) _dives.Add(new Vector2(start, end));
                free = Max(free, t.Note.IsHold ? t.Note.EndBeat + Target.ReturnBeats : t.ReleaseBeat);
            }
        }

        private void ReadVenue()
        {
            _diveDepth = _breach = _ripples = 0;
            var level = Score.Level;
            if (level.customBoss != null || level.movement == BattleMovement.Legacy) return;
            if (level.landmark == Landmark.Drawbridge && level.bossId == "SiegeTurtle")
                _fx.BridgeHinge = _source - 56;
            if (OnJetty && !_game.Mix.ReduceMotion && _fx.Animation == null)
            {
                var lo = 0;
                var hi = _dives.Count;
                while (lo < hi)
                {
                    var mid = (lo + hi) / 2;
                    if (_dives[mid].y < _beat) lo = mid + 1;
                    else hi = mid;
                }
                if (lo < _dives.Count && _beat >= _dives[lo].x)
                {
                    var t = InverseLerp(_dives[lo].x, _dives[lo].y, _beat);
                    _diveDepth = SmoothStep(0, 1, t / .32f) * (1 - SmoothStep(0, 1, (t - .42f) / .38f));
                    _breach = Sin(PI * Clamp01((t - .73f) / .27f));
                    _ripples = Clamp01((t - .55f) / .45f);
                }
            }
            if (level.landmark == Landmark.Gate && _locks.Count > 0)
            {
                // 자물쇠의 겉과 심을 모두 벴을 때만 빗장 하나를 푼다.
                _fx.GateBolts = _locks.Count;
                foreach (var t in _locks)
                {
                    if (_beat < t.Note.HitBeat) break;
                    if (!Broke(t) || !Broke(t.OtherCut)) continue;
                    var age = _beat - (t.State == HitState.Skipped ? t.Note.HitBeat + Target.ReturnBeats : t.CounterBeat);
                    _fx.GateOpened += SmoothStep(0, 1, age / .65f);
                }
            }
            if (level.landmark == Landmark.Throne && _obstacles.Count > 0)
            {
                var passed = Min(TollLimit, PassedObstacles());
                var fallen = passed / TollLimit;
                _fx.Rubble = Repeat(passed, 1);
                if (ShowEnding && Performance.CanFinishBoss && _beat >= Score.FinisherHitBeat)
                {
                    var finish = SmoothStep(0, 1, (_beat - Score.FinisherHitBeat) / 1.3f);
                    if (fallen < 1) _fx.Rubble = finish;
                    fallen = Lerp(fallen, 1, finish);
                }
                _fx.Collapse = InverseLerp(.55f, 1, fallen);
            }

            bool Broke(Target t) => t.Cleared && !_missPreview;
        }

        private void RiverFoam(float edge, float y)
        {
            if (!MotionDetails) return;
            var x = Max(edge + 23, _boss - 50);
            var tide = .5f + .5f * Sin(_beat * PI);
            var jet = _pressure?.Motion == HoldMotion.Water ? 1 - Retreat(_pressure) : 0;
            var splash = _ripples > 0 ? Sin(_ripples * PI) : 0;
            var swell = Max(Max(splash, _breach), .41f * jet);
            for (var i = 0; i < 3; ++i)
            {
                var phase = Repeat(_beat * .5f + i / 3f, 1);
                var at = x - (x - edge + 3) * phase;
                _canvas.Dot(at, y - 2 - 14 * phase + 3 * tide, 28 + 55 * phase, 4 + 3 * tide,
                    Alpha(Color.white, Sin(phase * PI) * .54f), -8);
            }
            if (swell <= .01f) return;
            for (var j = 0; j < 13; ++j)
            {
                var t = _ripples > 0 ? Clamp01(_ripples * 1.32f - .026f * j) : Repeat(_beat + j * .38f, 1);
                var across = (j % 2 == 0 ? 1 : -1) * (32 + 11 * (j % 6)) * t;
                var lift = (115 + 50 * (j % 5)) * t * (1 - t);
                _canvas.Dot(x + across, y - 9 - lift, 4 + j % 3, 9 + j % 4, Alpha(j % 2 == 0 ? Color.white :
                    new Color(.45f, .92f, 1), swell * (1 - t * t)), 24 * Sign(across) * (1 - 2 * t));
            }
        }

        private void DrawReflections(bool defeated)
        {
            if (Score.Level.movement == BattleMovement.Legacy || Score.Level.hideLandscape || defeated) return;
            var boss = _game.currentBoss;
            if (!boss.windupSprite) return;
            var glass = Images["Journey/TallGlass"];
            var cleared = PassedObstacles();
            var motion = !_game.Mix.ReduceMotion;
            var pulse = motion ? Sin(_beat * PI * .5f) : 0;
            // 두 장의 옆거울에만 보랏빛 분신을 넣는다. 실제 공격은 항상 앞줄과 가장 큰 거울에서 읽는다.
            for (var side = 0; side < 2; ++side)
            {
                var x = _boss - (side == 0 ? 307 : 164);
                var h = side == 0 ? 140f : 173f;
                var y = _floor + 1 - h * .5f;
                var breaking = Clamp01((cleared - (side == 0 ? 1 : 3)) * 1.25f);
                if (breaking >= 1) continue;
                var tint = new Color(.67f, .68f, .96f, .76f);
                if (breaking > 0 && MotionDetails)
                {
                    Fracture(glass, new Vector2(x, y), h * Layers.Aspect(glass), breaking, .71f, false);
                    continue;
                }
                _canvas.Draw(glass, x, y, h * Layers.Aspect(glass), h, tint);
                var wave = (side == 0 ? pulse : -pulse) * .5f + .5f;
                var lift = motion ? (wave + .4f * _windup) * 7 : 0;
                var pose = wave > .61f ? boss.windupSprite : boss.displaySprite;
                _canvas.Prop(pose.texture, x, y + .12f * h - lift, (side == 0 ? -1 : 1) * h * .41f, h * .64f,
                    new Color(.68f, .56f, .97f, (.36f + .48f * wave) * (1 - breaking)));
                if (cleared > side * 2 + .2f) Crack(new Vector2(x, y), Clamp01(cleared - side * 2), .55f);
            }
        }

        private void DrawWeb(bool defeated)
        {
            if (Score.Level.hideLandscape || Score.Level.movement == BattleMovement.Legacy) return;
            var retract = defeated && !_game.Mix.ReduceMotion
                ? SmoothStep(0, 1, (_beat - Score.FinisherHitBeat) / 1.2f) : 0;
            if (retract >= 1) return;
            var tug = _game.Mix.ReduceMotion ? 0 : _windup * 16 + _strike * 25;
            var center = new Vector2(_boss - 24 - tug, Lerp(_floor - 146 - tug * .58f, -38, retract));
            for (var i = 0; i < 5; ++i)
            {
                var anchor = new Vector2(_boss + 174 - 101 * i, -38);
                Strand(center, anchor, 1, .29f, true);
                if (i == 0) continue;
                for (var j = 1; j <= 3; ++j)
                {
                    var t = .23f * j;
                    var a = Vector2.Lerp(center, anchor, t);
                    var b = Vector2.Lerp(center, anchor + Vector2.right * 101, t);
                    var knot = (a + b) * .5f + Vector2.up * (4 + 3 * j);
                    _canvas.Line(a, knot, 1.5f, Alpha(Color.white, .31f));
                    _canvas.Line(knot, b, 1.5f, Alpha(Color.white, .31f));
                }
            }
        }
    }
}
