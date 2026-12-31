using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 왼손은 원래 접점에서 버틴다. 같은 판정선을 지나는 이음새는 칼날 위로 띄운다.
        private float StrikeY(Target t) => t.BracedBy == null ? _contact : _contact - 49;

        internal static string BindHead(NoteData n) => !n.IsHold || n.skin != Skin.Boss ? null : n.spell switch
        {
            BossSpell.PincerSnap => "Journey/Pincer",
            BossSpell.GateDrop => "Journey/Grille",
            BossSpell.CrownBind => "Journey/Padlock",
            BossSpell.ThreadPull => "Weapon/SilkWeaver",
            BossSpell.HarpoonLine => "Weapon/SiegeTurtle",
            _ => null
        };

        private Vector2 JointPosition(Target cut, float left)
        {
            if (cut.Note.spell == BossSpell.GateDrop && left < cut.Lead)
            {
                var origin = Formation(cut, cut.ReleaseBeat);
                var lockPoint = new Vector2(_hero, StrikeY(cut));
                var q = cut.Remaining(left);
                var corner = new Vector2(_hero + 84, StrikeY(cut) - 65);
                return q < .37f ? Vector2.Lerp(lockPoint, corner, q / .37f) :
                    Vector2.Lerp(corner, origin, (q - .37f) / .63f);
            }
            var start = Formation(cut, cut.ReleaseBeat);
            var end = new Vector2(_hero, StrikeY(cut));
            var remaining = cut.Remaining(left);
            var at = Vector2.Lerp(end, start, remaining);
            var high = cut.Note.spell == BossSpell.GateDrop ? 80 : 48;
            var space = Max(0, Min(end.y, start.y) - _h * .19f);
            at.y -= Min(high * cut.Note.height, space) * Sin(PI * remaining);
            return at;
        }

        // 고리의 수를 거리에 맞춰 정한다. 화면 밖으로 이어지는 부분까지 계속 만들지 않는다.
        private void Links(Vector2 a, Vector2 b, float thickness, float opacity)
        {
            var d = b - a;
            var length = d.magnitude;
            if (length < 3 || opacity <= .001f) return;
            var image = Images["Journey/Chain"];
            var aspect = Layers.Aspect(image);
            var count = Clamp(CeilToInt(length / (thickness * 2.35f)), 1, 38);
            var width = length / count + 4;
            var angle = Atan2(d.y, d.x) * Rad2Deg;
            var color = Alpha(Color.white, opacity);
            for (var i = 0; i < count; i++)
            {
                var p = a + d * ((i + .5f) / count);
                _canvas.Draw(image, p.x, p.y, width, width / aspect, color, angle);
            }
        }

        private void DrawBinding(Target brace, Vector2 at, float size, float alpha, bool held)
        {
            var move = brace.Motion;
            var gate = move == HoldMotion.Grille;
            var silk = move == HoldMotion.Silk;
            var pincer = move == HoldMotion.Pincer;
            var rope = move == HoldMotion.Harpoon;
            var n = brace.Note;
            var elapsed = _beat - n.HitBeat;
            var progress = Clamp01(elapsed / n.durationBeats);
            var retreat = Retreat(brace);
            var pull = SmoothStep(0, 1, retreat);
            var tension = _game.Mix.ReduceMotion ? 0 : Sin(PI * elapsed * 4);
            var width = (gate ? 113 : silk || rope ? 113 : pincer ? 107 : 69) * size;
            var anchor = silk ? (_carried && _game.currentBoss.bossId == "SilkWeaver" ? _campGrip : _actorHand) :
                rope ? WinchCenter : pincer ? _actorHand : Resonator;
            var center = at + new Vector2(width * (gate ? .385f : .44f), gate ? -.40f * width : 0);
            if (gate) center.y -= pull * (_contact + 26);
            else if (pincer)
            {
                center = Vector2.Lerp(center, anchor, pull);
                center.y += Sin(PI * pull) * 22;
            }
            else
            {
                center.x += 62 * pull;
                center.y += pull * 98;
            }
            var root = center + new Vector2(width * .37f, gate ? -.29f * width : 0);
            var previous = root;
            var links = 0;
            var broken = 0;
            void Join(Vector2 from, Vector2 to, float opacity)
            {
                if (silk || rope) Strand(from, to, silk ? 4 : 6, opacity, silk);
                else if (pincer) Piston(from, to, opacity);
                else Links(from, to, 13 * size, opacity);
            }
            var fade = alpha * (1 - SmoothStep(0, 1, retreat));
            for (var cut = brace.FirstCut; cut != null; cut = cut.NextCut)
            {
                if (cut.Note.spell != n.spell || cut.Note.groupId != n.groupId) continue;
                links++;
                if (cut.State == HitState.Skipped || cut.State == HitState.Hit && _beat >= cut.ReactionBeat)
                {
                    broken++;
                    if (held && cut.State == HitState.Hit && MotionDetails)
                    {
                        var age = Score.Clock.Duration(cut.ReactionBeat, _beat);
                        if (age < .19f)
                        {
                            var d = age / .19f;
                            var loose = new Vector2(_hero + 67 * d, StrikeY(cut) - 21 * Sin(PI * d) + 53 * d * d);
                            if (pincer) Body(Images["Journey/SteelPin"], loose.x, loose.y, 31, 173 * d,
                                Alpha(Color.white, alpha * (1 - d)));
                            else Join(root, loose, alpha * (1 - d));
                        }
                    }
                    continue;
                }
                if (_beat < cut.StartBeat || cut.State == HitState.Missed) continue;
                var joint = Point(cut, cut.Note.HitBeat - _beat);
                if (joint.x < previous.x && joint.y > previous.y && !gate) continue;
                Join(previous, joint, fade * .85f);
                previous = joint;
            }
            var looseEnd = links > 0 && broken == links;
            if (gate)
            {
                for (var side = 0; side < 2; ++side)
                {
                    var top = center + new Vector2((side * 2 - 1) * width * .32f, -.34f * width);
                    var ceiling = new Vector2(top.x, -12);
                    var end = side < broken ? Vector2.Lerp(ceiling, top, .29f) : top;
                    if (end.y > 0) Links(ceiling, end, 12 * size, fade);
                    var rail = _hero + (side == 0 ? -15 : 107) * n.size;
                    _canvas.Line(new Vector2(rail, -2), new Vector2(rail, _contact - 8), 10, Alpha(Ink, .38f * fade));
                    _canvas.Line(new Vector2(rail, -2), new Vector2(rail, _contact - 8), 4, Alpha(Cold, .3f * fade));
                }
            }
            else if (!looseEnd || pincer)
            {
                if (silk && previous == root)
                {
                    var middle = Vector2.Lerp(previous, anchor, .54f);
                    middle.y += 12 * (1 - progress) + 3 * tension;
                    Join(previous, middle, fade);
                    Join(middle, anchor, fade);
                }
                else Join(previous, anchor, fade);
            }
            else
            {
                var t = Clamp01((1 - progress) * 2.5f);
                var fall = (1 - t) * 88;
                Join(root, root + new Vector2(90 * t, fall), fade * t);
                Join(anchor, anchor + new Vector2(-130 * t, fall), fade * t);
            }
            if (rope)
            {
                var wheel = anchor + new Vector2(0, 3);
                Body(Images["Journey/Winch"], wheel.x, wheel.y, 66, _game.Mix.ReduceMotion ? 0 : 16 * tension + retreat * 360,
                    Alpha(Color.white, fade));
            }
            var angle = gate ? 0 : (held ? 1.8f * tension : 0) + (pincer ? 0 : 38 * pull);
            var image = pincer ? Images[elapsed < 0 || looseEnd || retreat > .03f ? "Journey/Pincer" : "Journey/Clamp"] : Art(n);
            Body(image, center.x, center.y, width, angle, Alpha(Color.white, fade),
                HoldBrush(4.3f, HoldOpacity(brace), gate), note: n);
            if (pincer && retreat > 0 && retreat < .84f) KickDust(center.x, .56f, fade);
        }

        private void Piston(Vector2 from, Vector2 to, float alpha)
        {
            if ((to - from).sqrMagnitude < 36) return;
            var elbow = Vector2.Lerp(from, to, .6f);
            _canvas.Line(from, to, 17, Alpha(Ink, alpha));
            _canvas.Line(from, to, 13, Alpha(new Color(.62f, .7f, .8f), alpha));
            _canvas.Line(from, to, 4, Alpha(Color.white, alpha));
            _canvas.Line(elbow, to, 25, Alpha(Ink, alpha));
            _canvas.Line(elbow, to, 20, Alpha(new Color(.81f, .22f, .15f), alpha));
            _canvas.Dot(elbow.x, elbow.y, 22, 22, Alpha(Ink, alpha));
            _canvas.Dot(elbow.x, elbow.y, 12, 12, Alpha(Gold, alpha));
        }

        // 검을 맞댄 자세 위에서 빈손의 짧은 칼만 움직인다. 미리 눌러도 베는 순간은 이음새가 닿은 박이다.
        private void CutWhileBraced(Target brace)
        {
            var clock = Score.Clock;
            Target action = null;
            for (var cut = brace.FirstCut; cut != null; cut = cut.NextCut)
            {
                if (cut.State == HitState.Skipped || cut.State == HitState.Missed) continue;
                if (cut.State == HitState.Hit && cut.ReactionBeat <= _beat)
                {
                    if (clock.Duration(cut.ReactionBeat, _beat) < .174f) action = cut;
                    continue;
                }
                if (action == null && cut.HitSeconds - clock.SecondsAt(_beat) < .21f) action = cut;
                break;
            }
            if (action == null) return;
            var time = clock.Duration(action.State == HitState.Hit ? action.ReactionBeat : action.Note.HitBeat, _beat);
            var back = action.AttackIndex % 2 == 0 ? 1 : -1;
            var wind = SmoothStep(0, 1, (time + .21f) / .21f);
            var rest = SmoothStep(0, 1, time / .174f);
            var fade = wind * (1 - rest);
            var angle = -.61f + back * Lerp(-.94f, 1.04f, time < 0 ? wind * .49f : .49f + .51f * rest);
            var shoulder = new Vector2(_hero - 57, _contact - 15);
            var handle = new Vector2(_hero - 34 - 16 * (1 - fade), _contact - 24 + 8 * back * (rest - .45f));
            var tip = handle + new Vector2(Cos(angle), Sin(angle)) * 54;
            var color = Alpha(Ink, fade);
            if (time >= 0 && _game.Mix.Enabled(CueTrack.Effects) && !_game.Mix.ReduceMotion)
                _canvas.Draw(_slash, _hero - 18, StrikeY(action), 101, back * 89,
                    Alpha(Warm, (_game.Mix.HideFlashes ? .44f : .88f) * fade), back * (51 * rest - 17));
            _canvas.Line(shoulder, handle, 6, color);
            _canvas.Line(handle, tip, 8, color);
            _canvas.Line(handle, Vector2.Lerp(handle, tip, .94f), 4, Alpha(Color.white, fade));
            var hilt = new Vector2(-Sin(angle), Cos(angle)) * 8;
            _canvas.Line(handle - hilt, handle + hilt, 4, color);
        }
    }
}
