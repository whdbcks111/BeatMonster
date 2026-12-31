using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using Brush = _02.Scripts.Level.BattleCanvas.Brush;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 짧은 방패 치기와 철창을 떨어뜨리는 동작이 한 구절에 이어진다.
        private Target _bash;

        private bool ShieldBash(Target t) => Score.Level.customBoss == null &&
            _game.currentBoss.bossId == "IronRam" && t.Note.spell == BossSpell.GateDrop &&
            t.Note.IsGuard && !t.Note.IsHold && t.Note.skin == Skin.Boss && CustomNote(t.Note) == null;

        private void FlexBranch(Target t)
        {
            var fade = 1 - Clamp01((_beat - t.ReleaseBeat) / .43f);
            if (fade <= 0) return;
            var grip = Formation(t, Min(_beat, t.ReleaseBeat));
            var trunk = new Vector2(_boss - 27, _floor - 47);
            var knot = Vector2.Lerp(trunk, grip, .62f);
            var bend = _game.Mix.ReduceMotion ? 0 : t.WindBack(_beat);
            knot.y += 28 * (1 - bend);
            var end = Vector2.Lerp(knot, grip, fade);
            var tint = Alpha(Ink, fade * .93f);
            var wood = Alpha(new Color(.61f, .31f, .15f), fade);
            _canvas.Line(trunk, knot, 13, tint);
            _canvas.Line(knot, end, 9, tint);
            _canvas.Line(trunk, knot, 9, wood);
            _canvas.Line(knot, end, 5, wood);
            Body(Images["Journey/Taproot"], knot.x, knot.y, 36, 23 * bend, Alpha(Color.white, .95f * fade));
        }

        private void DrawBash(Target t)
        {
            var back = Retreat(t);
            var left = t.Note.HitBeat - _beat;
            var thrust = 1 - t.Remaining(left);
            var at = Point(t, left);
            var tilt = _game.Mix.ReduceMotion ? 0 : Sin(PI * back);
            at = Vector2.Lerp(at, Point(t, t.Lead), SmoothStep(0, 1, back));
            at.y -= tilt * 26;
            var image = _game.currentBoss.strikeSprite.texture;
            var alpha = _game.Mix.DimNotes ? .48f : 1;
            var center = at + new Vector2(72, -26);
            _canvas.Dot(center.x, _floor, 96, 12, Alpha(Ink, alpha * .33f));
            var size = _canvas.Fit(image, 172, 149);
            _canvas.Draw(image, center.x, center.y, size.x, size.y, Alpha(Color.white, alpha), tilt * 17,
                new Brush(2, 3, _glow, thrust));
            if (!Released(t)) _canvas.Light(at.x + 8, at.y, 85, 89, Alpha(Cold, alpha * .49f));
            else if (back < .45f && _game.Mix.Enabled(CueTrack.Effects)) Sparks(at.x, at.y, back / .45f, Cold);
            KickDust(center.x, .71f, alpha);
        }

        private bool IsKnight(Target shot)
        {
            var n = shot.Note;
            if (n.skin != Skin.Boss || n.IsHold || CustomNote(n) != null) return false;
            if (n.spell is BossSpell.KnightMarch or BossSpell.Requiem) return true;
            return _game.currentBoss.bossId == "BellWraith" && Score.Level.customBoss == null &&
                   n.spell is BossSpell.None or BossSpell.Bolt;
        }

        // 바로 이어지는 두 소절은 같은 갑옷 네 벌을 쓴다. 뒷줄 기사가 나간 뒤에 빈 자리를 채운다.
        internal static string KnightAimKey(BossSpell spell) => spell switch
        {
            BossSpell.KnightMarch => "Journey/WingAim",
            BossSpell.Requiem => "Journey/HornAim",
            _ => "Journey/KnightAim"
        };

        private static float KnightRises(Target shot) => Min(shot.TellBeat, shot.StartBeat + .34f * shot.CastIndex);

        private void Knight(Target shot, Texture2D image, Vector2 p, float size, float alpha, float age)
        {
            var thrust = shot.Note.IsGuard;
            var rest = age < 0 ? 0 : Clamp01(age / .66f);
            var still = _game.Mix.ReduceMotion;
            var wake = shot.CanGather && _beat < shot.ReleaseBeat;
            // 투구와 망토는 대열을 떠나기 전부터 유지한다. 푸른 망토를 두른 기사는 칼을 겨눈다.
            var start = KnightRises(shot);
            if (wake && _beat < start) return;
            var ready = wake && _beat < shot.TellBeat ? SmoothStep(0, 1,
                InverseLerp(start, Min(shot.TellBeat, start + .28f), _beat)) : 1;
            var fast = still ? 0 : shot.WindBack(_beat);
            var advancing = Clamp01((_beat - shot.ReleaseBeat) / shot.Lead);
            var broken = rest > .4f && !thrust;
            var king = shot.OtherCut != null && _game.currentBoss.bossId == "BellWraith" &&
                       shot.OtherCut.Note.skin == Skin.Boss;
            var knight = broken ? Images[king ? "Journey/FallenKing" : "Journey/KnightFall"] :
                wake && thrust ? Images[KnightAimKey(shot.Note.spell)] : image;
            if (wake) size = shot.Note.size * (.82f + .12f * fast + .18f * InverseLerp(shot.ReleaseBeat - .24f, shot.ReleaseBeat, _beat));
            var width = (thrust ? wake ? 76 : 107 : 79) * Min(1.27f, size) * (1 - .2f * rest);
            var h = width / Layers.Aspect(knight);
            // 칼끝과 금이 간 가슴이 정확히 판정선에 닿는다.
            var offset = thrust ? .46f : king && shot.Note.mechanic == Mechanic.Armor ? .24f : .145f;
            var x = p.x + width * offset;
            var y = p.y - h * (thrust ? .047f : .098f);
            if (wake)
            {
                x = KnightPost(shot.CastIndex).x + 6 * fast;
                y = _floor - RoyalStep - .5f * h;
                if (ready < .46f)
                {
                    Body(Images["Journey/KnightRest"], x, _floor - RoyalStep - 31, 67, 0, Alpha(Color.white, alpha * .73f));
                    return;
                }
                if (!still) y += 6 * (1 - ready);
            }
            var stride = still ? 0 : Abs(Sin(PI * advancing * 5)) * 6;
            y -= stride;
            x += still ? 0 : (thrust ? 83 : 39) * rest;
            y += still ? 0 : 37 * rest * rest - 33 * Sin(PI * rest);
            if (broken) y = Min(_floor - h * .43f, y + 23);
            var shade = thrust ? Cold : Warm;
            var arm = wake ? fast : advancing;
            var opacity = (wake ? .89f : 1) * alpha * (1 - rest);
            _canvas.Dot(x, wake ? _floor - RoyalStep : _floor, width * .71f, 9, Alpha(Ink, opacity * .29f));
            var tilt = still ? 0 : 6 * fast + (thrust ? 36 : 11) * rest;
            _canvas.Draw(knight, x, y, width, h, Alpha(Color.white, opacity), tilt,
                new Brush(thrust ? 2 : 1, 2.2f, _glow * (1 - rest), arm),
                hit: _game.Mix.HideFlashes ? 0 : .52f * Sin(PI * Clamp01(3 * rest)));
            if (age < 0)
            {
                var point = wake ? new Vector2(x - width * (thrust ? .44f : offset), y + .085f * h) :
                    p - new Vector2(0, stride);
                if (!_game.Mix.HideFlashes)
                    _canvas.Light(point.x, point.y, 62, 51, Alpha(shade, .75f * opacity * _glow));
                if (thrust) _canvas.Line(point, point + new Vector2(width * .22f, 0), 2, Alpha(Cold, opacity));
            }
            else if (rest < .74f && _game.Mix.Enabled(CueTrack.Effects))
                Sparks(p.x, p.y, rest / .74f, shade);
        }

        private bool AttachedFist(Target t) => t.Note.skin == Skin.Boss && t.Note.IsGuard && !t.Note.IsHold &&
            CustomNote(t.Note) == null && (t.Note.spell is BossSpell.JellyPunch or BossSpell.SlimeSpring ||
            _game.currentBoss.bossId == "SlimePrince" && Score.Level.customBoss == null &&
            t.Note.spell is BossSpell.None or BossSpell.Bolt);

        private void DrawJoint(Target t, Vector2 p, float width, float alpha)
        {
            if (AttachedFist(t))
                StretchArm(_actorHand, p + new Vector2(width * .25f, 0), 13, .93f * alpha,
                    (t.CastIndex + t.AttackIndex & 1) == 0);
            else if (t.Note.spell == BossSpell.PincerSnap && t.Note.IsGuard && CustomNote(t.Note) == null)
                Piston(_actorHand, p + new Vector2(width * .27f, 0), .8f * alpha);
        }

        private bool RetractJoint(Target t, float elapsed, Vector2 at)
        {
            if (!AttachedFist(t) && !(t.Note.spell == BossSpell.PincerSnap && t.Note.IsGuard &&
                t.Note.skin == Skin.Boss && CustomNote(t.Note) == null)) return false;
            var r = elapsed / Target.ReturnBeats;
            if (r >= 1) return true;
            var p = Vector2.Lerp(at, _actorHand, SmoothStep(0, 1, r));
            if (!_game.Mix.ReduceMotion) p.y -= Sin(PI * r) * 37;
            var alpha = (1 - r * r) * (_game.Mix.DimNotes ? .38f : 1);
            var size = 48 * t.Note.size;
            DrawJoint(t, p, size, alpha);
            Body(Art(t.Note), p.x, p.y, size, 0, Alpha(Color.white, alpha), squash: 1 - .25f * Sin(PI * r));
            if (r < .5f && _game.Mix.Enabled(CueTrack.Effects)) Sparks(at.x, at.y, 2 * r, Cold);
            return true;
        }
    }
}
