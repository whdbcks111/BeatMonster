using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private string Footwork(bool moving)
        {
            if (_game.Mix.ReduceMotion) return "Idle";
            if (moving) return Score.Level.Movement == BattleMovement.Advance ? "Step" : "Run";
            return Score.Level.movement switch
            {
                BattleMovement.Duel => "Duel",
                BattleMovement.Stand or BattleMovement.Advance => "Brace",
                _ => "Idle"
            };
        }

        private void PlantFeet(string action, float impact, ref float x)
        {
            if (impact is < 0 or >= 1 || Score.Level.movement == BattleMovement.Legacy) return;
            var guard = action == "Guard";
            if (!guard && action is not ("Slash" or "Cross" or "Rise" or "Push")) return;
            // 검이 탄에 닿은 다음에만 반동을 준다. 준비 자세와 맞닿는 프레임은 원화 그대로다.
            var push = SmoothStep(0, 1, (impact - .12f) / .29f) * (1 - SmoothStep(0, 1, (impact - .41f) / .59f));
            var reach = Score.Level.Movement == BattleMovement.Duel ? 8 : 4;
            x += push * (guard ? -5 : reach);
            if (MotionDetails && impact >= .1f)
                HeelDust(x - (guard ? 92 : 25), (impact - .1f) / .9f, guard ? -1 : 1);
        }

        private void HeelDust(float heel, float age, int direction)
        {
            // 발뒤꿈치에서 떨어지는 먼지는 판정 탄보다 낮고 작게 그린다.
            var wet = OnJetty || _fx.Weather == "Rain";
            var tint = wet ? new Color(.68f, .91f, 1) : new Color(.96f, .79f, .55f);
            for (var i = 0; i < 4; ++i)
            {
                var t = Clamp01(age * 1.22f - i * .073f);
                if (t is <= 0 or >= 1) continue;
                var x = heel + direction * (6 + 7 * i) * t;
                var y = _floor - 2 - (26 + 11 * (i % 3)) * t * (1 - t);
                _canvas.Dot(x, y, wet ? 2 : 4 + 6 * t, 3 + i, Alpha(tint, .62f * (1 - t)), -50 * direction);
            }
        }

        // 조준을 시작하면 손, 입, 돌진 원점이 본래 자리로 돌아오게 한다. 노트의 비행과 판정은 건드리지 않는다.
        private void MoveRival(string id, float height, float strain, ref float x, ref float y, ref float angle)
        {
            if (Score.Level.movement == BattleMovement.Legacy) return;
            var rest = (1 - strain) * (1 - Clamp01(Max(_readyProgress, _strike)));
            if (_pressure != null && _pressure.Motion.Charges()) rest *= 1 - _readyProgress;
            var sway = Sin(_beat * PI);
            var spring = Abs(sway);
            var counter = _hitBoss * (1 - strain);
            var stride = _fx.Stride < 0 ? 0 : Sin(PI * _fx.Stride);
            var closing = Score.Level.Movement == BattleMovement.Advance ? stride : 0;

            switch (id)
            {
                case "Sparrow":
                    angle -= 6 * _strike;
                    x += 10 * rest * sway - 9 * _strike;
                    break;
                case "SlimePrince":
                    y -= 33 * closing + 10 * rest * spring;
                    angle += 7 * closing * sway;
                    break;
                case "BriarTree":
                    angle += 4 * Sin(_beat * PI * .5f) + 5 * counter;
                    x += height * .5f * Sin(angle * Deg2Rad);
                    break;
                case "Toadstool":
                    x -= rest * 22 * spring * spring;
                    y -= rest * 11 * spring;
                    angle -= 8 * rest * sway;
                    break;
                case "RiverSerpent":
                    x -= 12 * rest * sway;
                    y += _diveDepth * height * 1.03f - 9 * rest * Cos(_beat * PI) - 25 * _breach;
                    angle -= 11 * _breach;
                    break;
                case "HillColossus":
                    angle += 8 * closing + 4 * counter;
                    y -= 9 * closing;
                    break;
                case "SteamCrab":
                    // 집게가 뻗어 있는 동안에는 본체와 피스톤의 연결을 유지한다.
                    if (_fx.Stride < 0) break;
                    var crank = _fx.Travel * PI * 2;
                    x += 12 * Sin(crank) * (1 - strain);
                    y -= 13 * Abs(Sin(crank)) * (1 - strain);
                    angle += 5 * Cos(crank) * (1 - strain);
                    break;
                case "StormDrake":
                    if (_fx.Stride < 0) break;
                    var wing = _fx.Travel * PI * .5f;
                    y -= rest * (23 + 18 * Cos(wing)) * AirSpace;
                    x -= rest * (19 + 16 * Sin(wing));
                    angle -= rest * (5 + 7 * Sin(wing));
                    break;
                case "DrumBoar":
                    angle -= 8 * _strike;
                    y -= 7 * _windup;
                    break;
                case "SilkWeaver":
                    x -= 12 * rest * Sin(_beat * PI * .5f);
                    y -= 13 * rest * spring;
                    break;
                case "BeaconFox":
                    angle -= _strike * 7;
                    x -= 16 * rest * spring;
                    break;
                case "SiegeTurtle":
                    angle += 4 * closing + 6 * _strike;
                    x += 11 * _strike;
                    break;
                case "IronRam":
                    angle += 6 * counter - 4 * _windup;
                    break;
                case "MoonOwl":
                    x -= rest * (17 + 16 * Sin(_beat * PI * .5f));
                    y -= rest * (29 + 20 * Cos(_beat * PI * .5f)) * AirSpace;
                    angle += 7 * rest * sway;
                    break;
                case "MirrorShade":
                    x -= rest * (10 + 15 * sway);
                    angle -= 8 * _strike;
                    break;
                case "BellWraith":
                    y -= rest * 12 * spring;
                    angle += 4 * Sin(_beat * PI * .5f);
                    break;
            }
        }
    }
}
