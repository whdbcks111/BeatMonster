using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using Brush = _02.Scripts.Level.BattleCanvas.Brush;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private static bool Linked(Target t) => t != null && (t.ReboundFrom != null || t.ReboundTo != null);

        private Vector2 PivotOfBell => new(_hero, Max(_h * .205f, _contact - 340));

        // 종채가 검에 닿는 곳이 원호의 최저점이다. 사슬 길이는 자세와 화면비가 바뀌어도 한 화면 안에서 일정하다.
        private Vector2 PendulumPoint(Target t, float left)
        {
            var pivot = PivotOfBell;
            var length = _contact - pivot.y;
            var restrained = _game.Mix.ReduceMotion;
            float angle;
            if (t.ReboundFrom == null)
            {
                var draw = restrained ? 0 : .17f * t.WindBack(t.Note.HitBeat - left);
                angle = (1.32f + draw) * Sin(PI * .5f * Clamp01(left / t.Lead));
            }
            else
            {
                var u = Clamp01(left / (t.Note.HitBeat - t.FlightStartBeat));
                // 가운데 고리를 끊으면 더 크게 젖혀진 뒤 마지막 일격이 온다.
                angle = (t.ReboundTo == null ? .91f : .61f) * Sin(PI * u);
                if (restrained) angle *= .7f;
            }
            return pivot + new Vector2(Sin(angle), Cos(angle)) * length;
        }

        private Vector2 ReturnPoint(Target t, float left)
        {
            if (t.Note.spell == BossSpell.Pendulum) return PendulumPoint(t, left);
            var time = t.Note.HitBeat - t.FlightStartBeat;
            var progress = Clamp01(1 - left / time);
            var distance = Min(1, (_source - _hero) / 540);
            var reach = _game.Mix.ReduceMotion ? .74f : 1;
            var arc = Sin(PI * progress);
            if (t.Note.spell == BossSpell.MoonOrbit)
            {
                // 칼바람은 위로 돌려보내고 낮은 길은 깃털에 내준다.
                var x = 246 * (1 - Cos(2 * PI * progress)) * .5f + 45 * Sin(2 * PI * progress) * arc;
                var up = Min(210, _contact - _h * .20f);
                return new Vector2(_hero + x * distance * reach, _contact - up * arc * (1 + .19f * Cos(PI * progress)));
            }
            // 물수제비의 짧은 한 번과 긴 한 번. 들어오는 마지막 구간은 같은 검 끝을 향한다.
            var span = Min(274, 247 * time) * distance * reach;
            var height = Min(153, 143 * time) * reach;
            return new Vector2(_hero + span * arc, _contact - 4 * progress * (1 - progress) * height);
        }

        private void Pendulum(Target t, Vector2 p, float size, float alpha)
        {
            var pivot = PivotOfBell;
            var d = p - pivot;
            var angle = Atan2(d.y, d.x) * Rad2Deg;
            var color = Alpha(Color.white, alpha);
            // 막던 머리와 손잡이의 고리가 반동 중에 자리를 바꾼다. 접촉 프레임은 앞 타의 끝 자세다.
            var guard = t.Note.IsGuard;
            var shift = t.ReboundFrom == null ? 1 : SmoothStep(0, 1,
                (_beat - t.FlightStartBeat) / Min(.28f, (t.Note.HitBeat - t.FlightStartBeat) * .65f));
            var scale = t.ReboundFrom == null ? size : Lerp(t.ReboundFrom.Note.size, size, shift);
            var grip = 69 * scale;
            var lead = guard ? (t.ReboundFrom == null ? 0 : 1 - shift) : shift;
            var head = p - d.normalized * (lead * grip * .69f);
            var knot = p - d.normalized * ((1 - lead) * grip * .52f);
            var glow = guard ? head : knot;
            var width = grip * (1 - lead * .21f);
            Links(pivot, head, 15, alpha);
            Body(Images["Journey/Cuff"], pivot.x, pivot.y, 38, 0, color);
            var brush = new Brush(t.Note.IsGuard ? 2 : 1, t.Note.IsGuard ? 2.9f : 2, _glow,
                Clamp01(1 - Abs(t.Note.HitBeat - _beat)));
            var tint = t.Note.IsGuard ? Cold : Warm;
            _canvas.Light(glow.x, glow.y, grip * 1.91f, grip * 1.63f, Alpha(tint, .55f * _glow * alpha));
            if (t.Note.IsGuard)
            {
                Body(Art(t.Note), head.x, head.y, width, angle - 180, color, brush, note: t.Note);
                // 첫 방어 뒤에 베는 금속 고리는 처음부터 종채 자루에 매달려 있다.
                if (t.ReboundTo != null)
                {
                    Body(Art(t.ReboundTo.Note), knot.x, knot.y, 33 * scale, angle - 90, color, note: t.ReboundTo.Note);
                }
            }
            else
            {
                Body(Art(t.ReboundFrom.Note), head.x, head.y, width, angle - 180, color,
                    note: t.ReboundFrom.Note);
                Body(Art(t.Note), knot.x, knot.y, (33 + 14 * lead) * scale, angle - 90, color, brush, note: t.Note);
            }
        }

        private void DrawReturningWeapon(Target t, Vector2 p, float left, float size, float alpha)
        {
            var note = t.Note;
            var elapsed = _beat - t.FlightStartBeat;
            if (note.spell == BossSpell.Pendulum)
            {
                Pendulum(t, p, size, alpha);
                return;
            }
            var moon = note.spell == BossSpell.MoonOrbit;
            var width = (moon ? 57 : 47) * size;
            var prev = Point(t, Max(0, left) + .015f);
            var next = Point(t, Max(0, left - .015f));
            var step = next - prev;
            var tilt = Clamp(Atan2(step.y, Max(.001f, Abs(step.x))) * Rad2Deg, -52, 52);
            var rotation = _game.Mix.ReduceMotion ? 0 : moon ? -tilt * .65f - 8 : -tilt;
            if (!moon && step.x > 0) { width *= -1; rotation *= -1; }
            var tint = note.IsGuard ? Cold : Warm;
            if (!_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Effects) && elapsed > 0)
            {
                var head = p;
                for (var j = 1; j <= 6; j++)
                {
                    var tail = Point(t, left + Min(elapsed, j * .035f));
                    _canvas.Line(head, tail, 9 - j, Alpha(moon ? Cold : Color.white, alpha * (.54f - j * .07f)));
                    head = tail;
                }
            }
            _canvas.Light(p.x, p.y, 100 * size, 88 * size, Alpha(tint, .46f * _glow * alpha));
            Body(Art(note), p.x, p.y, width, rotation, Alpha(Color.white, alpha),
                new Brush(note.IsGuard ? 2 : 1, 2.3f, _glow, Clamp01(1 - left)), note: note);
        }

        // 다음 탄이 이미 같은 자리에서 튀어 나간다. 반격을 별도 무기로 복제하지 않는다.
        private void ReboundImpact(Target t, float elapsed)
        {
            var guard = t.Note.IsGuard;
            var color = guard ? Cold : Warm;
            if (elapsed < .38f)
            {
                Sparks(_hero, _contact, elapsed / .38f, color);
                if (t.Note.spell == BossSpell.WaterSkip)
                {
                    var p = elapsed / .38f;
                    _canvas.Prop(Images["Journey/Wave"], _hero + 32 + 33 * p, _floor - 19 - 8 * Sin(PI * p), 64, 50,
                        Alpha(Color.white, (1 - p) * .94f));
                }
            }
            if (elapsed >= Target.ReturnBeats)
                Sparks(_boss, _bossY, (elapsed - Target.ReturnBeats) / .37f, color);
        }
    }
}
