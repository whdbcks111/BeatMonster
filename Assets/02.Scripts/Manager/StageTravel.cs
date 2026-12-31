using System;
using System.Linq;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 이동 속도와 롱노트 접촉 시점으로 누적 거리를 미리 구한다.
    // 연출을 넣지 않고 손으로 그린 버티기와 자동 생성한 버티기도 발이 미끄러지지 않는다.
    public sealed class StageTravel
    {
        private readonly Segment[] _segments;
        private readonly float[] _starts;
        private readonly BattleMovement _movement;
        private readonly float _finish, _baseFinish;
        internal float Finish(bool speedTrack) => speedTrack ? _finish : _baseFinish;
        private readonly Target[] _barriers = Array.Empty<Target>();
        private readonly Vector2[] _steps = Array.Empty<Vector2>();
        internal const float UnitsPerBeat = 88;

        private readonly struct Segment
        {
            public readonly float Beat, DistanceAtStart, BaseAtStart;
            public readonly LevelEvent Cue;
            public readonly float InitialSpeed, TargetSpeed;
            public readonly bool Stopped;

            public Segment(float beat, float distance, LevelEvent cue, float initialSpeed, bool stopped, float baseAtStart = 0)
            {
                Beat = beat;
                DistanceAtStart = distance;
                BaseAtStart = baseAtStart;
                Cue = cue;
                InitialSpeed = initialSpeed;
                TargetSpeed = cue == null ? 1 : Mathf.Clamp(cue.value, 0, 5);
                Stopped = stopped;
            }

            public float Speed(float beat)
            {
                if (Cue == null) return 1;
                var d = beat - Cue.TriggerBeat;
                var t = Cue.durationBeats <= 0 ? 1 : Mathf.Clamp01(d / Cue.durationBeats);
                return Mathf.Lerp(InitialSpeed, TargetSpeed, Cue.Interpolate(t));
            }

            // 배경 트랙을 꺼도 검을 맞댄 동안에는 멈춘다.
            public float BasePosition(float beat) => BaseAtStart + (Stopped ? 0 : beat - Beat);

            public float Position(float beat)
            {
                if (Stopped) return DistanceAtStart;
                if (Cue == null) return DistanceAtStart + (beat - Beat);
                return DistanceAtStart + Area(beat) - Area(Beat);
            }

            private float Area(float beat) => Distance(beat - Cue.TriggerBeat, InitialSpeed, TargetSpeed,
                Cue.durationBeats, Cue.easing);
        }

        public StageTravel(BeatChart chart)
        {
            _movement = chart.Level.Movement;
            if (_movement != BattleMovement.Pursuit)
            {
                _segments = Array.Empty<Segment>();
                _starts = Array.Empty<float>();
                if (_movement == BattleMovement.Advance)
                {
                    // 1회 전진의 기준은 긴 방어의 끝박이다. 긴 방어가 없는 맵만 깃발을 쓴다.
                    _barriers = chart.Hits.Where(t => t.Note.IsHold).OrderBy(t => t.Note.EndBeat).ToArray();
                    _starts = _barriers.Length > 0
                        ? _barriers.Select(t => t.Note.EndBeat).ToArray()
                        : chart.Cues.Where(e => e.Checkpoint && e.TriggerBeat > 0)
                            .Select(e => e.TriggerBeat).Distinct().ToArray();
                    _steps = new Vector2[_starts.Length];
                    var next = 0;
                    for (var i = 0; i < _starts.Length; ++i)
                    {
                        // 반격 직후 내딛되 다음 베기나 방어를 준비하기 전에 두 발이 다시 땅에 닿는다.
                        var at = _starts[i];
                        while (next < chart.Hits.Length && chart.Hits[next].Note.HitBeat <= at) ++next;
                        var gap = next < chart.Hits.Length ? chart.Hits[next].Note.HitBeat - at : 3;
                        var end = Mathf.Clamp(gap - .34f, .25f, 1.72f);
                        if (i + 1 < _starts.Length) end = Mathf.Min(end, _starts[i + 1] - at);
                        _steps[i] = new Vector2(at + Mathf.Min(.54f, .36f * end), at + end);
                    }
                }
                return;
            }

            var speeds = chart.Cues.Where(e => e.kind == CueKind.TravelSpeed).ToArray();
            var locks = chart.Hits.Where(t => t.Note.IsHold).Select(t => t.Note).ToArray();
            _starts = speeds.Select(e => e.TriggerBeat).Concat(locks.Select(n => n.HitBeat))
                .Concat(locks.Select(n => n.EndBeat)).Distinct().OrderBy(t => t).ToArray();
            _segments = new Segment[_starts.Length];
            var prev = new Segment(0, 0, null, 1, false);
            int si = 0, li = 0;
            var lockedUntil = float.NegativeInfinity;
            for (var i = 0; i < _starts.Length; i++)
            {
                var at = _starts[i];
                var cue = prev.Cue;
                var initial = prev.InitialSpeed;
                while (si < speeds.Length && speeds[si].TriggerBeat == at)
                {
                    cue = speeds[si++];
                    initial = prev.Speed(at);
                }
                while (li < locks.Length && locks[li].HitBeat == at)
                    lockedUntil = Mathf.Max(lockedUntil, locks[li++].EndBeat);
                _segments[i] = prev = new Segment(at, prev.Position(at), cue, initial, at < lockedUntil, prev.BasePosition(at));
            }
            _finish = Sample(chart.FinisherHitBeat, null, true, out _);
            _baseFinish = Sample(chart.FinisherHitBeat, null, false, out _);
        }

        public float At(float beat) => Sample(beat, null, true, out _);

        // 보폭은 한 주기의 진행도다. 멈춰 있을 때는 달리는 원화를 한 장 고정하지 않고 대기로 돌아간다.
        internal float Sample(float beat, int? cleared, bool speedTrack, out float stride)
        {
            stride = -1;
            if (_movement is BattleMovement.Duel or BattleMovement.Stand) return 0;
            var i = Array.BinarySearch(_starts, beat);
            if (i < 0) i = ~i - 1;
            if (_movement == BattleMovement.Advance)
            {
                if (i < 0) return 0;
                var hasBarriers = _barriers.Length > 0 && cleared.HasValue;
                var steps = hasBarriers ? Mathf.Min(cleared.Value, i + 1) : i + 1;
                var accepted = !hasBarriers || _barriers[i].Cleared;
                // 다리 전체를 건너도 다음 탄을 읽을 거리가 남게 한다.
                var length = Mathf.Min(.48f, 1.5f / _starts.Length);
                if (!accepted || steps == 0) return steps * length;
                var step = _steps[i];
                var phase = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(step.x, step.y, beat));
                if (phase is > 0 and < 1) stride = phase;
                return (steps - 1 + phase) * length;
            }

            var distance = i < 0 ? beat : speedTrack ? _segments[i].Position(beat) : _segments[i].BasePosition(beat);
            if (i < 0 || !_segments[i].Stopped && (!speedTrack || _segments[i].Speed(beat) > .065f))
                stride = Mathf.Repeat(distance * .5f, 1);
            return distance;
        }

        // 속도 곡선을 박 기준으로 적분해 탐색과 순차 재생의 이동 거리를 맞춘다.
        private static float Distance(float delta, float start, float finish, float duration, Transition curve)
        {
            if (duration <= 0) return delta * finish;
            var t = Mathf.Clamp01(delta / duration);
            var area = curve switch
            {
                Transition.Linear => t * t * .5f,
                Transition.In => t * t * t / 3,
                Transition.Out => t * t * (1 - t / 3),
                Transition.Pulse => (1 - Mathf.Cos(t * Mathf.PI)) / Mathf.PI,
                _ => t * t * t * (1 - .5f * t)
            };
            return duration * (t * start + (finish - start) * area)
                   + Mathf.Max(0, delta - duration) * (curve == Transition.Pulse ? start : finish);
        }
    }
}
