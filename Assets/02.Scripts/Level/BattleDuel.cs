using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private Target _pressure;
        private Vector2 _actorHand;
        private static readonly Color LockEdge = new(.64f, .41f, 1f);
        private bool MotionDetails => !_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Effects);
        private bool Released(Target t) => t.State is HitState.Hit or HitState.Missed && _beat >= t.ReactionBeat;
        // 다음 돌진의 출발 박이 앞 돌진의 귀환과 겹치면 한 번만 짧게 물러섰다가 다시 덮친다.
        // 이때만 화면상의 이동 거리를 줄인다. 원래의 leadBeats, 판정 박과 허용 시간은 유지한다.
        private static float TouchOff(Target t) =>
            t.State is HitState.Hit or HitState.Missed ? t.ReactionBeat : t.Note.EndBeat;

        private static float ReturnLength(Target t) => t.NextRush == null ? Target.ReturnBeats :
            Clamp((t.NextRush.Note.HitBeat - TouchOff(t)) * .44f, .01f, Target.ReturnBeats);

        private static bool FollowedByRush(Target t) => t?.NextRush != null &&
            TouchOff(t) + ReturnLength(t) > t.NextRush.ReleaseBeat;

        private float Retreat(Target t) => Released(t) ? Clamp01((_beat - t.ReactionBeat) / ReturnLength(t)) : 0;

        private static float RunTime(Target t)
        {
            var prev = t.PreviousRush;
            return FollowedByRush(prev) ? Max(.01f, t.Note.HitBeat - TouchOff(prev) - ReturnLength(prev)) : t.Lead;
        }

        private Vector2 SpringPoint(Target next)
        {
            var reach = Clamp(RunTime(next) / next.Lead, .18f, 1);
            var lift = Airborne(next.Motion) ? 149 * AirSpace : next.Motion == HoldMotion.Duel ? 27 : 1;
            return new Vector2(Lerp(_hero, _source, reach), _contact - (_game.Mix.ReduceMotion ? 0 : lift));
        }

        // 착지할 때 한 프레임에 한 자세만 보인다. 귀환 도중 대기 자세가 비치지 않는다.
        private bool AwayFromPost(Target t) => t != null && _beat >= t.ReleaseBeat && Retreat(t) < (FollowedByRush(t) ? 1 : .958f);

        private void ReadPressure(Target t)
        {
            if (t.Motion == HoldMotion.None || t.State == HitState.Skipped || Retreat(t) >= 1) return;
            // 편집 중 버티기를 겹쳐 놓아도 보스는 한 곳에만 나타난다.
            if (_pressure == null || t == Performance.Holding ||
                _pressure != Performance.Holding && _pressure.Note.HitBeat > t.Note.HitBeat)
                _pressure = t;
        }

        private static bool Airborne(HoldMotion move) => move is HoldMotion.Dive or HoldMotion.Owl;

        // 원화에서 검에 걸리는 지점. 높이 비율은 그림 위에서부터 잰다.
        private static Vector2 Grip(HoldMotion move) => move switch
        {
            HoldMotion.Shield => new Vector2(.036f, .62f),
            HoldMotion.Duel => new Vector2(.052f, .678f),
            HoldMotion.Dive => new Vector2(.041f, .705f),
            HoldMotion.Tusks => new Vector2(.041f, .695f),
            HoldMotion.Ram => new Vector2(.045f, .60f),
            HoldMotion.Owl => new Vector2(.033f, .69f),
            HoldMotion.Reflection => new Vector2(.045f, .602f),
            _ => new Vector2(.04f, .5f)
        };

        private Vector2 ChargeSize(Target target)
        {
            var picture = Images.HoldWeapon;
            var ratio = Layers.Aspect(picture);
            var height = Min(_game.currentBoss.height * .96f, 211 / ratio) *
                         Clamp(target.Note.size / 1.04f, .76f, 1.26f);
            return new Vector2(height * ratio, height);
        }

        // 화면이 낮으면 날개의 높이를 먼저 확보하고 남은 만큼만 뛰어오른다.
        private float AirSpace => Clamp01((_contact - _h * .18f - 100) / 262);

        private Vector2 ChargeOrigin(Target target)
        {
            var size = ChargeSize(target);
            var tip = Grip(target.Motion);
            var x = Min(_boss, _w - size.x * .5f - 8) - size.x * (.5f - tip.x);
            var y = _floor - size.y * (1 - tip.y);
            if (Airborne(target.Motion)) y -= AirSpace * (target.Motion == HoldMotion.Owl ? 70 : 42);
            return new Vector2(x, y);
        }

        private Vector2 PressurePoint(Target t, float left)
        {
            var move = t.Motion;
            var goal = new Vector2(_hero, _contact);
            var again = FollowedByRush(t.PreviousRush);
            var u = t.Remaining(again ? left * t.Lead / RunTime(t) : left);
            if (again) u += u * u * (1 - u);
            var p = 1 - u;
            var arc = Sin(PI * p);
            if (move.Charges())
            {
                var at = Vector2.Lerp(goal, again ? SpringPoint(t) : ChargeOrigin(t), u);
                var lift = move switch
                {
                    HoldMotion.Owl => 145f, HoldMotion.Dive => 112f,
                    HoldMotion.Duel => 58f, HoldMotion.Reflection => 32f,
                    _ => 0f
                };
                at.y -= (Airborne(move) ? AirSpace : Min(1, .42f + AirSpace)) * lift * (again ? .31f : 1) * arc * (Airborne(move) ? .35f + 1.45f * u : 1) *
                        (_game.Mix.ReduceMotion ? .35f : Clamp(t.Note.height, .65f, 1.45f));
                return at;
            }
            if (move == HoldMotion.Grille)
            {
                // 철창은 고정된 홈으로 떨어진다. 플레이어나 뒤의 성문은 움직이지 않는다.
                var q = Clamp01(1 - left / t.Lead);
                var start = Max(_h * .13f + 104 * Min(1.3f, t.Note.size), _contact - 208);
                return new Vector2(_hero, Lerp(Min(start, _contact - 37), _contact, q * q));
            }
            if (move == HoldMotion.Root) return new Vector2(Lerp(_hero, _source, u), _contact + 31 * u + 3 * arc);
            var origin = move switch
            {
                HoldMotion.Water => new Vector2(_source, _floor - 76),
                HoldMotion.Fire => Brazier,
                HoldMotion.Toll => Resonator,
                HoldMotion.Boulder => new Vector2(_source, _floor - 51),
                HoldMotion.Jelly => new Vector2(_source, _floor - 70),
                _ => t.CanGather ? Formation(t, t.ReleaseBeat) : new Vector2(_source, _contact)
            };
            if (left > t.Lead && t.CanGather) return Formation(t, t.Note.HitBeat - left);
            var point = Vector2.Lerp(goal, origin, u);
            var height = move switch
            {
                HoldMotion.Boulder => 4f, HoldMotion.Water => 15, HoldMotion.Fire => 24,
                HoldMotion.Pincer => 12, HoldMotion.Toll => 9, _ => 31
            };
            point.y -= height * arc * t.Note.height;
            return point;
        }

        private void DrawPressure(Target t)
        {
            if (t.Motion.Charges() && t != _pressure) return;
            var note = t.Note;
            var left = note.HitBeat - _beat;
            var held = t.State == HitState.Holding && _beat >= t.ContactBeat;
            var release = Released(t);
            var retreat = Retreat(t);
            var failed = release && (t.State == HitState.Missed || _missPreview);
            var at = PressurePoint(t, Max(0, left));
            var progress = Clamp01(-left / note.durationBeats);
            if (left < 0 && !held) at.x -= LateSlip(t, release ? t.ReactionBeat : _beat);
            if (retreat >= 1) return;
            var alpha = _game.Mix.DimNotes ? .38f : 1;
            if (_game.Mix.ShowPaths && left > 0)
                for (var i = 1; i < 12; i++)
                {
                    var dot = PressurePoint(t, i * t.Lead / 12);
                    _canvas.Dot(dot.x, dot.y, 4, 4, Alpha(Ink, .45f));
                }
            if (release && retreat < .48f && _game.Mix.Enabled(CueTrack.Effects))
                Sparks(at.x, at.y, retreat / .48f, failed ? Warm : Cold);
            if (failed && retreat < .65f) at.x -= (_game.Mix.ReduceMotion ? 12 : 44) * Sin(PI * Pow(retreat / .65f, .64f));
            if (t.Motion.Charges())
            {
                if (AwayFromPost(t)) DrawCharge(t, at, progress, retreat, alpha, failed);
                return;
            }
            var scale = ProjectileScale(t, _beat);
            if (t.Motion is HoldMotion.Pincer or HoldMotion.Silk or HoldMotion.Harpoon or HoldMotion.Grille or HoldMotion.Chains)
            {
                DrawBinding(t, at, scale, alpha, held);
                return;
            }
            var brush = HoldBrush(4.2f, HoldOpacity(t));
            DrawForce(t, at, scale, alpha, progress, retreat, brush);
        }

        // 접점에서 손발까지의 오프셋도 함께 회전시킨다. 누르는 동안 칼끝이 미끄러지지 않는다.
        private void DrawCharge(Target target, Vector2 at, float progress, float retreat, float alpha, bool failed)
        {
            var move = target.Motion;
            var air = Airborne(move);
            var still = _game.Mix.ReduceMotion;
            var size = ChargeSize(target);
            var onward = FollowedByRush(target);
            var origin = onward ? SpringPoint(target.NextRush) : ChargeOrigin(target);
            var launch = Clamp01((target.Note.HitBeat - _beat) / RunTime(target));
            var elapsed = Max(0, _beat - target.Note.HitBeat);
            var floatUp = still ? 0 : Sin(PI * retreat);
            var recoil = SmoothStep(0, 1, retreat);
            var press = still ? 0 : Sin(PI * elapsed * 4) * (1 - recoil);
            var jump = move switch
            {
                HoldMotion.Owl => 183f, HoldMotion.Dive => 124, HoldMotion.Duel => 95,
                HoldMotion.Tusks => 37, HoldMotion.Reflection => 52, HoldMotion.Ram => 21, _ => 11
            };
            at = Vector2.Lerp(at, origin, recoil);
            at.y -= (onward ? .43f : 1) * jump * floatUp * (air ? AirSpace : Min(1, .4f + AirSpace));
            if (!still && move == HoldMotion.Shield)
                at.y -= 15 * Abs(Sin(2 * PI * retreat));
            if (!still && launch > 0 && !air && move is HoldMotion.Shield or HoldMotion.Tusks or HoldMotion.Ram)
                at.y -= 6 * Abs(Sin(PI * launch * (move == HoldMotion.Tusks ? 6 : 4)));
            var swing = move switch
            {
                HoldMotion.Dive or HoldMotion.Owl => -23,
                HoldMotion.Shield or HoldMotion.Ram => 10,
                HoldMotion.Reflection or HoldMotion.Duel => -7,
                _ => 8
            };
            var angle = still ? 0 : Lerp(swing * Sin(launch * PI), air ? 5 * (1 - retreat) : 0, progress) + press * 1.8f +
                        (failed ? 6 : air ? 17 : 21) * floatUp;
            size.x *= 1 + .014f * press - .063f * floatUp;
            size.y *= 1 - .018f * press;
            if (!air && retreat > 0)
                at.y -= size.x * Sin(angle * Deg2Rad) * (1 - Grip(move).x) * .88f;
            var grip = Grip(move);
            var delta = new Vector2((.5f - grip.x) * size.x, (.5f - grip.y) * size.y);
            var a = angle * Deg2Rad;
            var center = at + new Vector2(delta.x * Cos(a) - delta.y * Sin(a), delta.x * Sin(a) + delta.y * Cos(a));
            var picture = Images.HoldWeapon;
            // 몸이 뜨면 그림자를 넓히고 옅게 한다. 발이 닿을 때만 땅에 짧은 그늘이 진다.
            var lift = Clamp01((_floor - center.y - .5f * size.y) / 94);
            _canvas.Light(center.x, _floor, size.x * (.97f + .23f * lift), 21 + 12 * lift,
                Alpha(Ink, alpha * Lerp(.56f, .14f, lift)));
            if (!air && lift < .9f)
                _canvas.Dot(center.x, _floor, size.x * .72f, 9, Alpha(Ink, .21f * (1 - lift) * alpha));
            if (MotionDetails) ChargeWake(target, center, size, at, launch, retreat, alpha);
            var brush = HoldBrush(3.7f, Max(HoldOpacity(target), onward ? recoil : 0));
            _canvas.Draw(picture, center.x, center.y, size.x, size.y, Alpha(Color.white, alpha), angle, brush,
                hit: failed || _game.Mix.HideFlashes ? 0 : .61f * Sin(PI * Clamp01(retreat * 3)));
        }

        private void ChargeWake(Target target, Vector2 center, Vector2 size, Vector2 at, float launch, float retreat, float alpha)
        {
            var move = target.Motion;
            var air = Airborne(move);
            if (move == HoldMotion.Dive)
            {
                var offset = new Vector2(34, -31);
                var current = Repeat(_beat * 2, 1);
                for (var i = 0; i < 3; i++)
                {
                    var p = Repeat(current + i * .34f, 1);
                    var pos = Vector2.Lerp(center + offset, at, p);
                    Body(Images["Journey/Thunderbolt"], pos.x, pos.y - 13 * Sin(PI * p),
                        31 + i * 3, -26, Alpha(Color.white, .92f * alpha));
                }
            }
            if (move == HoldMotion.Owl)
            {
                for (var i = 0; i < 4; ++i)
                {
                    var fall = Repeat(_beat * .97f + i * .29f, 1);
                    var feather = center + new Vector2(size.x * .24f + i * 19 + Sin(fall * 6) * 13, -34 + 123 * fall);
                    Body(Images["Journey/NightQuill"], feather.x, feather.y, 20, 87 * fall + i * 35,
                        Alpha(Color.white, alpha * .8f * Sin(PI * fall)));
                }
            }
            if (air || launch > 0 || retreat > 0)
            {
                var direction = retreat > 0 ? -1 : 1;
                var speed = Clamp01(launch * 5 + 1.4f * Sin(PI * retreat));
                for (var i = 0; i < 3; i++)
                {
                    var edge = center + new Vector2(direction * size.x * .19f, size.y * (i - 1) * .22f);
                    var end = edge + new Vector2(direction * (92 - 11 * i), air ? -28 : 1) * speed;
                    var centerLine = (edge + end) * .5f;
                    var length = (end - edge).magnitude;
                    var angle = Atan2(end.y - edge.y, end.x - edge.x) * Rad2Deg;
                    _canvas.Dot(centerLine.x, centerLine.y, length, 2.7f + i, Alpha(LockEdge, speed * .65f * alpha), angle);
                    _canvas.Dot(centerLine.x, centerLine.y, length * .77f, 1.35f, Alpha(Color.white, speed * .78f * alpha), angle);
                }
            }
            if (!air && center.y + size.y * .5f >= _floor - 24)
                KickDust(center.x, launch > 0 || retreat > 0 ? 1 : .6f, alpha);
        }

        private void KickDust(float x, float strength, float alpha)
        {
            if (!MotionDetails) return;
            for (var i = 0; i < 6; i++)
            {
                var age = Repeat(_beat * 2 + i * .17f, 1);
                var px = x + (i % 2 == 0 ? -1 : 1) * (32 + (51 + 7 * i) * age * strength);
                var py = _floor - 2 - Sin(PI * age) * (11 + 2 * i) * strength;
                var dust = Alpha(new Color(1, .89f, .69f), .72f * (1 - age) * alpha);
                _canvas.Light(px, py, 34 + 6 * age, 13 + 7 * age, dust, i % 2 == 0 ? 23 : -17);
                _canvas.Dot(px, py - age * 6, 9 - 6 * age, 5 - 3 * age, dust, 29 + i * 77);
            }
        }
    }
}
