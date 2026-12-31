using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using Stream = _02.Scripts.Level.BattleCanvas.Stream;
using Brush = _02.Scripts.Level.BattleCanvas.Brush;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private Vector2 Brazier => new(_source - 33, _floor - 61);
        private Vector2 Resonator => SkyPoint(_boss - 19, 172);

        private void DrawForce(Target t, Vector2 at, float size, float alpha, float progress, float retreat, Brush brush)
        {
            var n = t.Note;
            var picture = LongHead(n);
            var quiet = _game.Mix.ReduceMotion;
            var ripple = quiet ? 0 : Sin((_beat - n.HitBeat) * 4 * PI);
            var recoil = SmoothStep(0, 1, retreat);
            var tint = Alpha(Color.white, alpha * (1 - recoil * recoil));
            switch (t.Motion)
            {
                case HoldMotion.Jelly:
                    var press = SmoothStep(0, 1, (_beat - n.HitBeat) * 4);
                    var width = (128 - 29 * press + ripple * 5) * size;
                    var fist = Vector2.Lerp(at + new Vector2(.42f * width, 0), _actorHand, recoil);
                    var bounce = Sin(PI * retreat);
                    if (!quiet) fist.y -= bounce * 46;
                    StretchArm(_actorHand, fist, 26 * size, alpha * (1 - recoil), true);
                    Body(picture, fist.x, fist.y, width * (1 - .57f * recoil), -4 + 3 * ripple, tint, brush,
                        Lerp(1, .78f, press) + .16f * bounce);
                    break;
                case HoldMotion.Root:
                    var rise = 1 - t.Remaining(n.HitBeat - _beat);
                    var top = SmoothStep(.42f, 1, rise);
                    var root = at + new Vector2(51 * size, 17 + 23 * (1 - top) + 50 * recoil);
                    Body(Images["Journey/Crag"], root.x, _floor - 4, 127 * size, 0, tint);
                    if (retreat == 0)
                        _canvas.Draw(picture, root.x, root.y, 110 * size, 115 * size * top,
                            tint, 8 * (1 - top) + 3 * ripple, brush);
                    else
                        Fracture(picture, root, 111 * size, retreat, alpha, true);
                    KickDust(root.x, .61f, tint.a);
                    break;
                case HoldMotion.Boulder:
                    var boulder = at + new Vector2(46 * size, 0);
                    var angle = quiet ? 0 : (at.x - _hero) * 1.08f - 360 * progress;
                    if (retreat <= 0)
                    {
                        Body(picture, boulder.x, boulder.y, 98 * size, angle, tint, brush);
                        if (progress > 0) Crack(boulder, progress, alpha);
                    }
                    else Fracture(picture, boulder, 98 * size, retreat, alpha, false);
                    KickDust(boulder.x, .88f, tint.a);
                    break;
                case HoldMotion.Fire:
                case HoldMotion.Water:
                    Pour(t, at, size, alpha, retreat, brush);
                    break;
                case HoldMotion.Toll:
                    var end = Vector2.Lerp(at, Resonator, recoil);
                    var ring = 119 * size * (1 - .48f * recoil);
                    var x = end.x + ring * .42f;
                    if (MotionDetails)
                    {
                        KickDust(x + 20, .83f, tint.a);
                        // 뒤에 생기는 잔향은 바닥 먼지와 빛으로만 그려 다음 버티기와 구별한다.
                        var origin = Resonator;
                        for (var i = 0; i < 4; i++)
                        {
                            var wave = Repeat(_beat + i * .25f, 1);
                            var band = Vector2.Lerp(origin, end, wave);
                            var strength = tint.a * .56f * Sin(PI * wave);
                            var offsetY = (i % 2 == 0 ? 1 : -1) * (15 + 11 * wave);
                            _canvas.Line(band + new Vector2(5, offsetY), band + new Vector2(60 - 8 * i, offsetY - 5),
                                2.4f, Alpha(new Color(.92f, .82f, 1), strength));
                            _canvas.Dot(band.x, _floor - 3 - wave * 24, 19 + wave * 15, 6,
                                Alpha(new Color(1, .87f, .72f), strength * .83f));
                        }
                    }
                    _canvas.Draw(picture, x, end.y, ring * (1 + ripple * .049f), ring * 1.21f, tint, 0, brush);
                    break;
            }
        }

        private void StretchArm(Vector2 from, Vector2 to, float width, float alpha, bool upper)
        {
            _canvas.DrawStream(upper ? Stream.ArmUp : Stream.ArmDown, from, to, width, alpha,
                _game.Mix.ReduceMotion ? 0 : _beat);
        }

        private void Crack(Vector2 center, float progress, float alpha)
        {
            var from = center + new Vector2(-17, -42);
            for (var i = 0; i < 6; ++i)
            {
                var p = Clamp01(progress * 6 - i);
                if (p <= 0) return;
                var to = center + new Vector2((i + 1) * 5 - 17 + (i % 2 == 0 ? 12 : -4), 15 * i - 28);
                to = Vector2.Lerp(from, to, p);
                _canvas.Line(from, to, 3 + progress * 5, Alpha(Ink, alpha));
                _canvas.Line(from, to, 1 + progress * 2, Alpha(Gold, alpha));
                if (i == 2 || i == 4)
                    _canvas.Line(to, to + new Vector2(i == 2 ? -23 : 19, -9) * p, 2, Alpha(Gold, alpha));
                from = to;
            }
        }

        private void Fracture(Texture2D art, Vector2 at, float width, float age, float alpha, bool root)
        {
            for (var sign = -1; sign <= 1; sign += 2)
            {
                var flight = _game.Mix.ReduceMotion ? 0 : age;
                var x = at.x + sign * 54 * flight + (root ? 0 : 28 * flight);
                var y = at.y + flight * (149 * flight - 61) + (sign == -1 ? 17 : 0) * flight;
                Body(art, x, y, width, 61 * sign * flight, Alpha(Color.white, alpha * (1 - age * age)),
                    new Brush(1, 1, .4f * _glow, cut: sign));
            }
        }

        private void Pour(Target shot, Vector2 at, float size, float alpha, float retreat, Brush brush)
        {
            var fire = shot.Motion == HoldMotion.Fire;
            var still = _game.Mix.ReduceMotion;
            var origin = fire ? Brazier : _actorHand;
            var recoil = SmoothStep(0, 1, retreat);
            var head = at + new Vector2(49 * size, 0);
            var mid = fire ? new Color(1, .59f, .055f) : new Color(.14f, .81f, 1);
            var light = fire ? new Color(1, .97f, .59f) : new Color(.91f, .99f, 1);
            var period = still ? 0 : _beat * PI * 2;
            var fade = alpha * (1 - recoil);
            // 물은 입에서, 불꽃은 화로에서 뻗는다. 준비하는 동안 뒤집힌 줄기가 생기지 않게 한다.
            var span = origin.x - head.x;
            if (span > 0)
                _canvas.DrawStream(fire ? Stream.Fire : Stream.Water, origin, head, (fire ? 26 : 30) * size,
                    alpha * Clamp01(span / 49), still ? 0 : _beat, recoil);
            if (MotionDetails && span > 93)
            {
                // 불길에서 뜨는 불티와 아래로 떨어지는 물방울은 줄기에서 갈라져 나간다.
                for (var i = 0; i < 9; i++)
                {
                    var f = Repeat(.311f * i + _beat * .49f, 1);
                    var place = Vector2.Lerp(origin, head, f);
                    var age = Repeat(.779f * i + _beat * 1.32f, 1);
                    place.y -= 18 * Sin(PI * f);
                    place.y += fire ? -16 - 48 * age : 11 + 46 * age * age;
                    var a = .83f * fade * Sin(PI * age) * Clamp01(span / 247);
                    _canvas.Dot(place.x, place.y, fire ? 13 : 9, 4 + 3 * age,
                        Alpha(i % 3 == 1 ? light : mid, a), fire ? 27 : -39 * age);
                }
            }
            var front = 114 * size * (1 - recoil * .74f);
            Body(LongHead(shot.Note), head.x, head.y, front, 0, Alpha(Color.white, fade), brush,
                1 + .056f * Sin(period * 2));
            if (!MotionDetails || _beat < shot.Note.HitBeat) return;
            for (var i = 0; i < 12; ++i)
            {
                var t = Repeat((_beat - shot.Note.HitBeat) * 1.35f + i * .236f, 1);
                var x = at.x + 7 + (62 + i * 5) * t;
                var y = at.y + (i % 2 == 0 ? -105 : 62) * t + (fire ? -53 : 58) * t * t;
                var opacity = fade * (1 - t * t);
                _canvas.Dot(x, y, (1 - t) * 26, 9, Alpha(i % 3 == 0 ? light : mid, opacity), i % 2 == 0 ? -39 : 47);
            }
        }
    }
}
