using System;
using System.Collections.Generic;

namespace _02.Scripts.Manager
{
    // 곡의 초와 실제 재생에 걸린 초를 양방향으로 바꾼다. 안내 중에도 판정과 연출은 곡의 초만 쓴다.
    internal sealed class TutorialStep
    {
        private const double EndSpeed = .18;
        private const double MaxLeadSeconds = .62;
        internal readonly LevelEvent Cue;
        internal readonly Target Target;
        internal readonly float Stop;
        private readonly double _start, _duration, _deceleration;
        internal bool Frozen { get; set; }
        internal bool Visible(float seconds) => seconds >= _start;

        // 같은 대열에서 쏜 일반 탄은 첫 발만 가르친다. 후속 입력은 실제로 연결된 대상만 따라간다.
        internal IEnumerable<Target> MarkedInputs()
        {
            yield return Target;
            for (var cut = Target.FirstCut; cut != null; cut = cut.NextCut)
                yield return cut;
            for (var piece = Target.NextFragment; piece != null; piece = piece.NextFragment)
                yield return piece;
            if (Target.Note.mechanic == Mechanic.Armor && Target.OtherCut != null)
                yield return Target.OtherCut;
            if (Target.ReboundTo != null)
                for (var shot = Target.NextInCast; shot != null; shot = shot.NextInCast)
                    yield return shot;
        }

        private TutorialStep(LevelEvent cue, Target target, float now)
        {
            Cue = cue;
            Target = target;
            Stop = Math.Max(now, target.HitSeconds - .035f);
            _start = Math.Max(now, Stop - MaxLeadSeconds);
            _duration = 2 * (Stop - _start) / (1 + EndSpeed);
            _deceleration = _duration > 0 ? (1 - EndSpeed) / _duration : 0;
        }

        internal static TutorialStep Create(BeatChart chart, LevelEvent cue, float now)
        {
            var target = chart.TargetWithId(cue.ownerId);
            if (target == null && string.IsNullOrEmpty(cue.ownerId))
            {
                // 예전 외부 채보에는 연결한 노트 없이 Attack 또는 Defend만 들어 있다.
                foreach (var hit in chart.Hits)
                {
                    if (hit.Note.HitBeat < cue.TriggerBeat || hit.Note.IsGuard != (cue.preset == "Defend")) continue;
                    target = hit;
                    break;
                }
            }
            if (target == null || !target.Note.Required || target.BracedBy != null ||
                target.State != HitState.Waiting || target.HitSeconds <= now) return null;
            return new TutorialStep(cue, target, now);
        }

        internal double SongTime(double clock)
        {
            var elapsed = clock - _start;
            if (elapsed <= 0) return clock;
            if (elapsed >= _duration) return Stop;
            return _start + elapsed * (1 - .5 * _deceleration * elapsed);
        }

        internal double ClockTime(double song)
        {
            if (song <= _start) return song;
            if (song >= Stop) return _start + _duration;
            var delta = song - _start;
            return _start + 2 * delta / (1 + Math.Sqrt(1 - 2 * _deceleration * delta));
        }

        internal float Speed(double clock) =>
            (float)Math.Clamp(1 - (clock - _start) * _deceleration, EndSpeed, 1);

        // 기기에서 먼저 재생한 소리가 정지 지점을 넘지 않게 마지막 70ms 동안 줄인다.
        internal float Gain(double clock) => (float)Math.Clamp((_start + _duration - clock) / .07, 0, 1);
    }
}
