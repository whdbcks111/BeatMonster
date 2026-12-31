using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using _02.Scripts.Manager;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 모두 현재 박에서 다시 그린다. 준비물과 속임수에는 판정이나 예약음을 만들지 않는다.
        private void DrawFault(Target t)
        {
            var left = t.Note.HitBeat - _beat;
            if (left <= 0) return;
            var q = Charge(t, _beat);
            var progress = 1 - t.Remaining(Min(left, t.Lead));
            var at = Point(t, left);
            var strength = q * SmoothStep(0, 1, left / .26f) * (_game.Mix.DimNotes ? .32f : 1);
            var rising = t.WindBack(_beat) * 16 + Min(1, progress * 6) * (t.Note.IsGuard ? 11 : 18);
            var rocks = Images["Journey/Crag"];
            var back = Min(Formation(t, t.ReleaseBeat).x - at.x, 128);
            var dust = !_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Effects);
            for (var i = dust ? 3 : 0; i >= 0; i--)
            {
                if (i > 0 && back <= (i - 1) * 34) continue;
                var height = (29 + rising - i * 9) * q;
                var x = at.x + i * 34;
                var fade = strength * (1 - .22f * i);
                if (i != 0)
                {
                    var phase = Clamp01((back - (i - 1) * 34) / 34);
                    fade *= phase;
                    var shard = 5 + (i & 1) * 3;
                    _canvas.Dot(x + 11, _floor - 22 - (38 + i * 11) * phase, shard, shard,
                        Alpha(new Color(.47f, .31f, .27f), fade));
                    _canvas.Line(new Vector2(x - 37, _floor - 4), new Vector2(x, _floor + (i % 2 == 0 ? 5 : -3)),
                        5, Alpha(Ink, fade));
                }
                _canvas.Prop(rocks, x, _floor + 3, (i % 2 == 0 ? 64 : -56) * q, height,
                    Alpha(Color.white, fade), grounded: true);
            }
        }

        private void DrawThunder(Target t)
        {
            var age = _beat - t.ReleaseBeat;
            if (age > t.Lead * .55f) return;
            var q = Charge(t, _beat);
            var ready = SmoothStep(0, 1, InverseLerp(t.TellBeat - .39f, t.TellBeat, _beat));
            var fade = 1 - SmoothStep(0, 1, age / (t.Lead * .55f));
            var origin = GatherPosition(t, t.ReleaseBeat);
            var cloud = SkyPoint(origin.x, 206 + (t.CastIndex & 1) * 19) + StageOffset(t);
            var alpha = q * fade * (_game.Mix.DimNotes ? .29f : 1);
            var color = t.Note.IsGuard ? Cold : Warm;
            var pulse = !_game.Mix.HideFlashes && _game.Mix.Enabled(CueTrack.Effects);
            if (pulse) _canvas.Light(cloud.x, cloud.y, 138, 104, Alpha(color, ready * alpha * _glow * .81f));
            _canvas.Prop(Images["Journey/Cloud"], cloud.x, cloud.y, 96 * q, 60 * q, Alpha(Color.white, alpha));
            if (ready <= .01f) return;

            // 약한 예고선은 구름과 그 아래 대기한 탄만 잇는다. 번개는 떨어지는 동안 탄 끝을 따라간다.
            var tip = Point(t, -age + t.Lead);
            var start = cloud + new Vector2(0, 11);
            var line = start;
            var direction = t.CastIndex % 2 == 0 ? 1 : -1;
            var power = alpha * ready * (age < 0 ? .54f : 1);
            for (var i = 1; i <= 5; i++)
            {
                var bend = i == 5 ? 0 : (i % 2 == 0 ? 8 : -7) * direction;
                var end = Vector2.Lerp(start, tip, i * .2f) + new Vector2(bend, 0);
                _canvas.Line(line, end, age < 0 ? 4 : 8, Alpha(color, power * .79f));
                _canvas.Line(line, end, 2, Alpha(Color.white, power));
                line = end;
            }
        }

        private void DrawSleight(Target first)
        {
            var second = first.NextInCast;
            var third = second?.NextInCast;
            if (third == null || first.CastSize != 3 || first.Note.IsGuard || second.Note.IsGuard || third.Note.IsGuard)
                return;
            var gap = third.Note.HitBeat - second.Note.HitBeat;
            // 1칸을 비우고 2칸을 연주하는 구절에서만 빈 박으로 카드를 보낸다.
            if (gap < .25f || Abs(second.Note.HitBeat - first.Note.HitBeat - gap * 2) > .012f ||
                Abs(second.ReleaseBeat - first.ReleaseBeat - gap * 2) > .012f) return;
            var age = _beat - first.ReleaseBeat - gap;
            var t = Clamp01(age / first.Lead);
            if (age < -.72f || t >= .94f) return;
            var start = Formation(first, first.ReleaseBeat) + new Vector2(27, 44);
            var original = _game.currentBoss.bossId == "MirrorJester";
            var hat = original ? SkyPoint(Lerp(_hero, start.x, .43f), 201) : LookingGlass;
            var open = SmoothStep(0, 1, (age + .72f) / .44f) * (1 - SmoothStep(0, 1, (t - .72f) / .22f));
            var alpha = open * (_game.Mix.DimNotes ? .31f : 1);
            var fold = SmoothStep(0, 1, (t - .36f) / .40f);
            if (fold < 1)
            {
                var card = Vector2.Lerp(start, new Vector2(_hero, _contact), t);
                card = Vector2.Lerp(card, hat, fold);
                var angle = _game.Mix.ReduceMotion ? 0 : -29 + 190 * t;
                Body(Art(first.Note), card.x, card.y, (44 - 27 * fold) * first.Note.size, angle,
                    new Color(.47f, .38f, .61f, alpha * .78f * (1 - fold)), note: first.Note);
            }
            if (original) Body(Images["Journey/Hat"], hat.x, hat.y, 70 * open, -96, Alpha(Color.white, alpha));
        }

        private void DrawBell(Target first, Target last)
        {
            if (_beat < first.StartBeat || _beat >= last.ReleaseBeat + .73f) return;
            var fade = 1 - SmoothStep(0, 1, (_beat - last.ReleaseBeat) / .73f);
            var enter = SmoothStep(0, 1, (_beat - first.StartBeat) / Max(.01f, first.FirstRelease - first.StartBeat));
            var alpha = enter * fade * (_game.Mix.DimNotes ? .34f : 1);
            if (alpha <= .001f) return;
            var mounted = HasHangingBell;
            var center = mounted ? Resonator : SkyPoint(_source - 25, 109) + StageOffset(first);
            var width = Min(119, _h * .29f);
            var turn = 0f;
            var hit = 0f;
            for (var s = first; s != null; s = s.NextInCast)
            {
                // 한 개의 종채가 발사 박마다 뒤로 젖혀졌다가 종에 닿는다.
                var age = _beat - s.ReleaseBeat;
                var strength = age <= 0 ? SmoothStep(0, 1, 1 + age / .32f) : 1 - SmoothStep(0, 1, age / .52f);
                turn = Max(turn, strength);
                if (age >= 0) hit = Max(hit, strength);
            }
            var still = _game.Mix.ReduceMotion;
            var swing = still ? 0 : hit * 11;
            var bell = center - new Vector2(swing, 0);
            var pivot = new Vector2(center.x, _h * .085f);
            if (!mounted) Links(pivot, bell - new Vector2(0, width * .39f), 14, alpha);
            var normal = Alpha(Color.white, alpha);
            if (!mounted) Body(Images["Journey/Bell"], bell.x, bell.y, width, swing, normal);
            var lift = (1 - turn) * (still ? 6 : 46);
            SwingMallet(center, width, lift, alpha);
            if (hit > 0 && !_game.Mix.HideFlashes && _game.Mix.Enabled(CueTrack.Effects))
                _canvas.Light(center.x + width * .38f, center.y + 10, width * 1.12f, width,
                    Alpha(Warm, alpha * hit * _glow * .82f));
        }
    }
}
