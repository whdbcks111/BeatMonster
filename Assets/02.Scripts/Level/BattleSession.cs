using System;
using _02.Scripts.Manager;
using UnityEngine;

namespace _02.Scripts.Level
{
    public enum CueResult { Ready, Pending, Skipped }

    // 입력 한 번당 한 대상만 처리한다. 각 판정의 반격과 점수는 Resolved를 받은 쪽에서 한 번만 갱신한다.
    public sealed class BattleSession
    {
        public readonly BeatChart Chart;
        public readonly JudgementTimeSettings Precise;
        public TimingMode Timing;
        public Target Holding { get; private set; }
        public Target LastHit { get; private set; }
        public Target LastResolved { get; private set; }
        public int HitCount { get; private set; }
        public int Combo { get; private set; }
        internal int ClearedHolds { get; private set; }
        public bool Finished => _first >= Chart.Hits.Length && Holding == null;
        // 정확도와 분리한다. 빠르거나 늦어도 받아낸 탄은 한 번으로 인정한다.
        public bool CanFinishBoss => Finished && HitCount >= Chart.RequiredHits;
        public bool PreviewHold => Holding != null && _released && _finger == -2;
        public event Action<Target> Resolved;
        public event Action<Target> HoldStarted;
        private int _first;
        private int _finger;
        private bool _released;
        private bool _scrubbing;
        private float _resumeUntil = float.NegativeInfinity;

        public BattleSession(BeatChart chart, JudgementTimeSettings precise, TimingMode timing)
        {
            Chart = chart;
            Precise = precise;
            Timing = timing;
        }

        public void Seek(float targetBeat, bool preview, int? priorHits = null)
        {
            _first = 0;
            HitCount = ClearedHolds = 0;
            Combo = 0;
            LastHit = Holding = LastResolved = null;
            _resumeUntil = float.NegativeInfinity;
            _released = false;
            foreach (var t in Chart.Hits)
            {
                t.MissedBeforeFlag = priorHits.HasValue && t.Note.HitBeat < targetBeat - .00025f &&
                    (priorHits.Value == 0 || t.State == HitState.Missed || t.State == HitState.Skipped && t.MissedBeforeFlag);
                t.State = HitState.Waiting;
                t.InputBeat = t.ResolutionBeat = float.NegativeInfinity;
                if (t.Note.HitBeat >= targetBeat - .00025f) continue;
                if (preview && t.Note.IsHold && targetBeat < t.Note.EndBeat)
                {
                    Holding = t;
                    _finger = -2;
                    t.State = HitState.Holding;
                    t.Judgement = JudgementType.Perfect;
                    t.InputBeat = t.Note.HitBeat;
                    _released = true;
                }
                else
                {
                    t.State = HitState.Skipped;
                    HitCount++;
                    if (t.Note.IsHold && t.Cleared) ClearedHolds++;
                }
            }
            if (priorHits.HasValue) HitCount = Mathf.Clamp(priorHits.Value, 0, HitCount);
            Advance();
        }

        public void PreviewFrame(float seconds, bool fail)
        {
            // 긴 버티기와 최종 승패도 되살린다. 정지 화면 탐색 시에만 전체 입력을 소리와 점수 없이 처리한다.
            Seek(float.NegativeInfinity, false);
            _scrubbing = true;
            try { Tick(seconds, true, false, fail); }
            finally { _scrubbing = false; }
        }

        // 방패는 실제로 되돌아와 닿은 탄 수만큼 깨진다. 탐색할 때도 같은 결과를 낸다.
        public (int total, int returned, float lastImpact, float finalBeat) ShieldAt(Target first, float beat)
        {
            var total = 0;
            var returned = 0;
            var impact = float.NegativeInfinity;
            var end = first.Note.HitBeat;
            for (var t = first; t != null; t = t.NextInCast)
            {
                end = Mathf.Max(end, t.Note.HitBeat);
                if (!t.Note.IsGuard) continue;
                total++;
                var arrival = t.CounterBeat;
                if (t.State != HitState.Hit || beat < arrival) continue;
                returned++;
                impact = Mathf.Max(impact, arrival);
            }
            return (total, returned, impact, end);
        }

        // 판정창이 체크포인트를 가로지르면 이미 친 다음 구간의 탄이 점수에 들어 있을 수 있다.
        // 해당 탄은 다시 연주하므로 앞 구간에 속한 결과만 복구한다.
        public (LevelPlayerData score, int hits) Before(float beat, LevelPlayerData current)
        {
            var snapshot = current.Clone();
            var hits = HitCount;
            for (var i = Chart.Hits.Length - 1; i >= 0; i--)
            {
                var target = Chart.Hits[i];
                if (target.Note.HitBeat < beat - .00025f) break;
                if (target.State != HitState.Hit) continue;
                hits--;
                switch (target.Judgement)
                {
                    case JudgementType.Perfect: snapshot.perfectCount--; break;
                    case JudgementType.Good: snapshot.goodCount--; break;
                    case JudgementType.Early: snapshot.earlyCount--; break;
                    case JudgementType.Late: snapshot.lateCount--; break;
                }
            }
            return (snapshot, hits);
        }

        public Target Next(bool guardOnly = false)
        {
            for (var i = _first; i < Chart.Hits.Length; i++)
            {
                var t = Chart.Hits[i];
                if (t.State == HitState.Waiting && (!guardOnly || t.Note.IsGuard)) return t;
            }
            return null;
        }

        // 시작 박은 가장 이른 재생 시각이다. 늦게 친 탄의 반응은 결과가 결정된 순간부터 시작한다.
        public CueResult EvaluateCue(LevelEvent cue, out float start)
        {
            start = cue.TriggerBeat;
            if (cue.condition == CueCondition.Beat) return CueResult.Ready;
            if (cue.condition is CueCondition.Clear or CueCondition.Defeat)
            {
                if (!Finished) return CueResult.Pending;
                return (cue.condition == CueCondition.Clear) == CanFinishBoss ? CueResult.Ready : CueResult.Skipped;
            }
            var owner = Chart.TargetWithId(cue.ownerId);
            if (owner == null || owner.State == HitState.Skipped) return CueResult.Skipped;
            if (owner.State == HitState.Waiting) return CueResult.Pending;
            if (cue.condition == CueCondition.Contact)
            {
                if (!owner.Note.IsHold || float.IsNegativeInfinity(owner.InputBeat)) return CueResult.Skipped;
                start = Mathf.Max(start, owner.ContactBeat);
                return CueResult.Ready;
            }
            if (owner.State == HitState.Holding) return CueResult.Pending;
            start = Mathf.Max(start, owner.ReactionBeat);
            return (cue.condition == CueCondition.Hit) == (owner.State == HitState.Hit)
                ? CueResult.Ready : CueResult.Skipped;
        }

        public bool Press(bool guard, float seconds, int finger = 0)
        {
            if (Holding != null && guard)
            {
                if (seconds <= _resumeUntil)
                {
                    _finger = finger;
                    _resumeUntil = float.NegativeInfinity;
                    return true;
                }
                return false;
            }

            var closest = Nearest(guard, seconds);
            if (closest == null) return false;
            var window = closest.Windows(Timing, Precise);
            Begin(closest, window.Grade(seconds - closest.HitSeconds), seconds, finger);
            return true;
        }

        // 서로 다른 두 키를 한꺼번에 눌렀을 때는 가장 가까운 탄 하나만 놓친다.
        internal void MissChord(float first, float last)
        {
            var target = Nearest(null, first) ?? Nearest(null, last);
            if (target == null) return;
            target.InputBeat = Chart.Clock.BeatAt(first);
            Resolve(target, false, first);
        }

        private Target Nearest(bool? guard, float seconds)
        {
            // 밀집 구간에서 같은 버튼에 대응하는 가장 가까운 판정을 찾는다. 같은 거리면 앞의 탄이 우선이다.
            Target closest = null;
            var best = float.PositiveInfinity;
            var limit = Timing == TimingMode.Precise ? Precise.bad : Target.LongestWindowSeconds;
            for (var i = _first; i < Chart.Hits.Length; i++)
            {
                var t = Chart.Hits[i];
                var delta = t.HitSeconds - seconds;
                if (delta > limit + JudgementTimeSettings.Epsilon) break;
                if (t.State != HitState.Waiting || guard.HasValue && t.Note.IsGuard != guard.Value) continue;
                // 미리 잡은 방어가 다음 박의 베기까지 삼키지 않도록 두 손을 분리한다.
                if (Holding != null && t.BracedBy != Holding) continue;
                if (t.Note.IsHold && seconds >= t.EndSeconds) continue;
                var error = Mathf.Abs(delta);
                if (error > t.Windows(Timing, Precise).bad + JudgementTimeSettings.Epsilon || error >= best) continue;
                closest = t;
                best = error;
            }
            return closest;
        }

        private void Begin(Target target, JudgementType grade, float seconds, int finger)
        {
            target.InputBeat = Chart.Clock.BeatAt(seconds);
            target.Judgement = grade;
            if (target.Note.IsHold && seconds < target.EndSeconds)
            {
                Holding = target;
                target.State = HitState.Holding;
                _finger = finger;
                _released = false;
                _resumeUntil = float.NegativeInfinity;
                if (!_scrubbing) HoldStarted?.Invoke(target);
            }
            else
            {
                Resolve(target, true, seconds);
            }
        }

        public void PrepareResume(float seconds)
        {
            if (Holding != null && !_released) _resumeUntil = seconds + .16f;
        }

        public void Release(float seconds, int finger = 0)
        {
            if (Holding == null || _finger != finger || _released || seconds <= _resumeUntil) return;
            if (seconds >= Holding.EndSeconds - Holding.ReleaseMargin(Timing) - JudgementTimeSettings.Epsilon)
            {
                // 끝에서 손을 살짝 일찍 놓아도 반격은 음악의 끝박에 맞춘다.
                _released = true;
                if (seconds >= Holding.EndSeconds) Resolve(Holding, true, Holding.EndSeconds);
            }
            else Resolve(Holding, false, seconds);
        }

        public void Tick(float seconds, bool autoplay, bool stopOnMiss, bool previewMiss = false) =>
            Tick(seconds, autoplay, stopOnMiss ? 1 : int.MaxValue, previewMiss);

        // 한 프레임에 여러 탄의 허용 시간이 지나더라도 마지막 하트를 잃은 탄까지만 판정한다.
        internal void Tick(float seconds, bool autoplay, int missesUntilRetry, bool previewMiss)
        {
            if (previewMiss && Holding != null) Resolve(Holding, false, seconds);
            if (Holding != null && !autoplay && !_released && _resumeUntil > float.NegativeInfinity
                && seconds > _resumeUntil && _resumeUntil < Holding.EndSeconds)
            {
                Resolve(Holding, false, seconds);
                if (--missesUntilRetry == 0) return;
            }
            if (Holding != null && seconds >= Holding.EndSeconds) Resolve(Holding, true, Holding.EndSeconds);

            for (var i = _first; i < Chart.Hits.Length; i++)
            {
                var t = Chart.Hits[i];
                if (seconds < t.HitSeconds) break;
                if (t.State != HitState.Waiting) continue;
                if (previewMiss)
                {
                    Resolve(t, false, t.HitSeconds);
                }
                else if (autoplay)
                {
                    Begin(t, JudgementType.Perfect, t.HitSeconds, -1);
                    if (t == Holding && seconds >= t.EndSeconds) Resolve(t, true, t.EndSeconds);
                }
                else if (seconds - t.HitSeconds > t.Windows(Timing, Precise).bad + JudgementTimeSettings.Epsilon)
                {
                    Resolve(t, false, seconds);
                    if (--missesUntilRetry == 0) return;
                }
            }
        }

        private void Resolve(Target target, bool success, float seconds)
        {
            if (target == Holding) Holding = null;
            LastResolved = target;
            target.ResolutionBeat = Chart.Clock.BeatAt(seconds);
            target.State = success ? HitState.Hit : HitState.Missed;
            if (success)
            {
                HitCount++;
                if (target.Note.IsHold) ClearedHolds++;
                Combo++;
                LastHit = target;
            }
            else
            {
                target.Judgement = JudgementType.Miss;
                Combo = 0;
            }
            Advance();
            if (!_scrubbing) Resolved?.Invoke(target);
        }

        private void Advance()
        {
            while (_first < Chart.Hits.Length && Chart.Hits[_first].State is
                   HitState.Hit or HitState.Skipped or HitState.Missed) _first++;
        }
    }
}
