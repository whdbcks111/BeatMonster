using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 곡의 0박이 0초다. 음원 파일의 앞 여백과 기기 보정은 오디오를 예약할 때만 더한다.
    public sealed class BeatClock
    {
        public const float DartSeconds = .41f;
        public const float DartPrepareSeconds = .39f;
        private readonly float[] _beats;
        private readonly double[] _seconds;
        private readonly double[] _periods;

        public BeatClock(Level level)
        {
            var tempos = level.events.Where(e => e.kind == CueKind.Tempo)
                .OrderBy(e => e.TriggerBeat).ToArray();
            _beats = new float[tempos.Length + 1];
            _seconds = new double[_beats.Length];
            _periods = new double[_beats.Length];
            _periods[0] = 60d / level.defaultBpm;
            for (var i = 1; i < _beats.Length; i++)
            {
                var e = tempos[i - 1];
                _beats[i] = e.TriggerBeat;
                _seconds[i] = _seconds[i - 1] + (_beats[i] - _beats[i - 1]) * _periods[i - 1];
                _periods[i] = 60d / e.value;
            }
        }

        private int AtBeat(float beat)
        {
            var i = _beats.Length - 1;
            while (i > 0 && beat < _beats[i]) i--;
            return i;
        }

        public float SecondsAt(float beat)
        {
            var i = AtBeat(beat);
            return (float)(_seconds[i] + (beat - _beats[i]) * _periods[i]);
        }

        public float BeatAt(double seconds)
        {
            var i = _seconds.Length - 1;
            while (i > 0 && seconds < _seconds[i]) i--;
            return _beats[i] + (float)((seconds - _seconds[i]) / _periods[i]);
        }

        public float PeriodAt(float beat) => (float)_periods[AtBeat(beat)];
        public float Duration(float fromBeat, float toBeat) => SecondsAt(toBeat) - SecondsAt(fromBeat);

        // 도착 시각에서 거꾸로 계산해야 중간에 BPM이 바뀌어도 준비와 비행 시간이 맞는다.
        public float BeatsBefore(float beat, float seconds) =>
            Mathf.Clamp(beat - BeatAt(SecondsAt(beat) - seconds), .25f, 64);

        public void SetFlightTime(Note note, float seconds, float prepare)
        {
            note.leadBeats = BeatsBefore(note.HitBeat, seconds);
            note.windupBeats = Mathf.Min(32, BeatsBefore(note.HitBeat - note.leadBeats, prepare));
        }

        // 프레임 시작과 Update 사이에 긴 대기가 끼면 DSP는 먼저 뛰고 다음 프레임 시간이 뒤늦게 뛴다.
        // 그때만 연속한 Update 사이의 실제 간격을 써서 한 번의 지연을 두 번 반영하지 않는다.
        public static double FrameSeconds(double frame, double wall) =>
            Math.Max(0, Math.Abs(frame - wall) > .03 ? wall : frame);

        // 이벤트 시각은 실제 시간, 두 끝점은 그때 표시한 곡 시간이다. 배속과 출력 보정을 또 적용하지 않는다.
        public static float InputSeconds(double eventTime, double wallFrom, double wallTo, float songFrom, float songTo)
        {
            if (!(eventTime > 0 && eventTime < wallTo && wallFrom < wallTo && songFrom < songTo))
                return songTo;
            var t = (float)((eventTime - wallFrom) / (wallTo - wallFrom));
            return Mathf.Lerp(songFrom, songTo, t);
        }

        // 48 kHz, 1024 샘플 환경에서 DSP 값은 21.33 ms 단위로 뛴다.
        // 화면은 프레임 간격으로 전진하고 두 시계의 차이만 초 단위로 천천히 좁힌다.
        public static double InterpolateDspTime(double previous, double dsp, double elapsed, double buffer)
        {
            if (elapsed <= 0) return previous;
            var predicted = previous + elapsed;
            var error = dsp - predicted;
            if (Math.Abs(error) > Math.Max(.14, 5 * buffer)) return Math.Max(previous, dsp);
            var limit = .025 * elapsed;
            var correction = error * (1 - Math.Exp(-elapsed / .55));
            return predicted + Math.Max(-limit, Math.Min(limit, correction));
        }
    }

    // 시간순 배열은 입력에, 출발순 배열은 화면에 사용한다.
    public sealed class BeatChart
    {
        public readonly Level Level;
        public readonly BeatClock Clock;
        public readonly StageTravel Travel;
        public readonly LevelEvent[] Cues;
        public readonly bool HasCheckpoint;
        internal readonly LevelEvent[] SceneCues, Decorations;
        internal readonly int[] ReactiveDecorations;
        private readonly float[] _visibleThrough, _decorationThrough;
        public readonly Target[] Hits;
        private readonly Dictionary<string, Target> _byId;
        public Target TargetWithId(string id) => id != null && _byId.TryGetValue(id, out var t) ? t : null;
        public readonly Target[] Launches;
        public readonly float LegacyTravelUnits;
        public readonly float LastBeat;
        public const float DashBeats = .7f;
        public float DashStartBeat => LastBeat + 1;
        public float FinisherHitBeat => DashStartBeat + DashBeats;
        public float ResultBeat { get; }
        public readonly float EndBeat;
        public readonly int RequiredHits;
        public readonly float MaxVisibleSpan;

        public BeatChart(Level level, float legacyTravelUnits = 41f)
        {
            level.CheckData();
            LegacyTravelUnits = legacyTravelUnits;
            Level = level;
            Clock = new BeatClock(level);
            Cues = level.events.OrderBy(e => e.TriggerBeat).ToArray();
            HasCheckpoint = Array.Exists(Cues, e => e.Checkpoint);
            // 소리, 이동, 레이어 키는 각 트랙에서 처리한다. 먼지 설정은 예전 맵의 다른 이벤트에도 붙을 수 있다.
            SceneCues = Cues.Where(e => e.playDustParticle.HasValue || e.kind is CueKind.CameraPan or
                CueKind.CameraZoom or CueKind.Shake or CueKind.Flash or CueKind.PostProcess or CueKind.Weather or
                CueKind.Palette or CueKind.Bloom or CueKind.Saturation or CueKind.BossCue or CueKind.BossPose or CueKind.BossAnimation).ToArray();
            Decorations = Cues.Where(e => e.kind is CueKind.Burst or CueKind.Barrage).ToArray();
            _decorationThrough = new float[Decorations.Length];
            var reactive = new List<int>();
            var until = float.NegativeInfinity;
            for (var i = 0; i < Decorations.Length; i++)
            {
                var e = Decorations[i];
                if (e.NeedsTarget) reactive.Add(i);
                _decorationThrough[i] = until = Mathf.Max(until, e.TriggerBeat + Mathf.Max(.4f, e.durationBeats));
            }
            ReactiveDecorations = reactive.ToArray();
            var targets = level.pattern.Select(n => new Target(n, Clock, level, legacyTravelUnits)).ToArray();
            var parents = new Dictionary<string, Target>();
            foreach (var t in targets)
                if (t.Note.mechanic is Mechanic.Split or Mechanic.Armor && !string.IsNullOrEmpty(t.Note.groupId))
                    parents[t.Note.groupId] = t;
            foreach (var t in targets)
            {
                if (string.IsNullOrEmpty(t.Note.groupId) || !parents.TryGetValue(t.Note.groupId, out var parent)) continue;
                if ((t.Note.mechanic == Mechanic.Break && parent.Note.mechanic == Mechanic.Armor) ||
                    (t.Note.mechanic == Mechanic.Fragment && parent.Note.mechanic == Mechanic.Split))
                    t.Attach(parent, Clock);
            }
            foreach (var group in targets.Where(t => t.Parent != null).GroupBy(t => t.Parent))
            {
                if (group.Key.Note.mechanic == Mechanic.Armor)
                {
                    // 편집 중 뒷타가 빠지거나 여럿 붙은 갑옷은 두 번 베기로 예고하지 않는다.
                    var core = group.First();
                    if (group.Count() == 1 && !group.Key.Note.IsGuard && !core.Note.IsGuard)
                    {
                        group.Key.OtherCut = core;
                        core.OtherCut = group.Key;
                    }
                    continue;
                }
                var lane = 0;
                Target previous = null;
                foreach (var child in group.OrderBy(t => t.Note.HitBeat))
                {
                    child.FragmentIndex = lane++;
                    if (previous == null) group.Key.FirstFragment = child;
                    else previous.NextFragment = child;
                    previous = child;
                }
            }
            // 소환은 한 번만 한다. 각 탄의 비행 시간, 판정, 소리 예약은 원래 악보를 그대로 따른다.
            foreach (var cast in targets.Where(t => t.CanGather && !string.IsNullOrEmpty(t.Note.groupId))
                         .GroupBy(t => (t.Note.groupId, t.Note.spell)))
            {
                var shots = cast.OrderBy(t => t.ReleaseBeat).ThenBy(t => t.Note.HitBeat).ToArray();
                // 구절을 복사하거나 일부를 멀리 옮겨도 예고 한 번에 온 곡의 탄이 나오지 않는다.
                for (var start = 0; start < shots.Length;)
                {
                    var end = start + 1;
                    while (end < shots.Length && end - start < 5 &&
                           shots[end].ReleaseBeat - shots[start].ReleaseBeat <= 6) end++;
                    for (var i = start; i < end; i++)
                        shots[i].Gather(shots[start], i - start, end - start, i + 1 < end ? shots[i + 1] : null);
                    if (end - start == 3)
                        Target.LinkReturns(shots[start], shots[start + 1], shots[start + 2]);
                    start = end;
                }
            }
            Hits = targets.Where(t => t.Note.Required).OrderBy(t => t.Note.HitBeat).ToArray();
            // 미리 보기, 구간 반복, 실패 직후에도 같은 박에서 같은 방향으로 벤다.
            var attack = 0;
            Target brace = null;
            Target cut = null;
            foreach (var target in Hits)
            {
                if (target.Note.IsHold)
                {
                    if (brace != null && target.Motion.Charges() && target.Motion == brace.Motion &&
                        target.Note.HitBeat > brace.Note.EndBeat && target.ReleaseBeat < brace.Note.EndBeat + Target.ReturnBeats)
                    {
                        brace.NextRush = target;
                        target.PreviousRush = brace;
                    }
                    brace = target;
                    cut = null;
                }
                if (target.Note.IsGuard) continue;
                target.AttackIndex = attack++;
                if (brace == null || target.HitSeconds <= brace.HitSeconds + .0001f ||
                    target.HitSeconds >= brace.EndSeconds - .0001f) continue;
                target.BracedBy = brace;
                if (cut == null) brace.FirstCut = target;
                else cut.NextCut = target;
                cut = target;
            }
            _byId = Hits.ToDictionary(t => t.Note.id);
            RequiredHits = (int)(((long)Hits.Length * level.clearHitPercent + 99) / 100);
            Launches = targets.OrderBy(t => t.StartBeat).ToArray();
            _visibleThrough = new float[Launches.Length];
            until = float.NegativeInfinity;
            for (var i = 0; i < Launches.Length; i++)
            {
                var target = Launches[i];
                _visibleThrough[i] = until = Mathf.Max(until, target.VisibleThrough);
                MaxVisibleSpan = Mathf.Max(MaxVisibleSpan, target.Note.EndBeat - target.StartBeat);
                if (target.Note.Required) LastBeat = Mathf.Max(LastBeat, target.Note.EndBeat);
            }
            EndBeat = Mathf.Max(LastBeat, level.endBeat);
            // 빠른 곡에서도 마무리 참격, 보스의 착지와 잔향을 끝까지 보여 준다.
            ResultBeat = Mathf.Max(EndBeat, LastBeat + 2.8f);
            if (Hits.Length > 0)
                ResultBeat = Mathf.Max(ResultBeat, Clock.BeatAt(Clock.SecondsAt(FinisherHitBeat) + 1.25));
            Travel = new StageTravel(this);
        }

        public int FirstVisible(float beat) => FirstRemaining(_visibleThrough, beat);
        internal int FirstDecoration(float beat) => FirstRemaining(_decorationThrough, beat);

        // 앞에서부터 가장 늦은 종료 박을 저장한다. 시작 순서와 종료 순서가 달라도 긴 탄을 건너뛰지 않고,
        // 아직 소환하지 않은 긴 탄 때문에 지나간 탄을 다시 검사하지 않는다. 뒤로 탐색해도 같은 범위다.
        private static int FirstRemaining(float[] through, float beat)
        {
            var low = 0;
            var high = through.Length;
            while (low < high)
            {
                var mid = (high + low) / 2;
                if (through[mid] < beat) low = mid + 1;
                else high = mid;
            }
            return low;
        }
    }

    public enum HitState { Waiting, Holding, Hit, Missed, Skipped }
    public enum TimingMode { Relaxed, Standard, Precise }

    public sealed class Target
    {
        private const float RelaxedWindow = .22f;
        private const float MaxSizeBonus = .09f;
        public const float LongestWindowSeconds = RelaxedWindow + MaxSizeBonus;
        public readonly Note Note;
        internal readonly HoldMotion Motion;
        internal Target PreviousRush { get; set; }
        internal Target NextRush { get; set; }
        public readonly float HitSeconds;
        public readonly float EndSeconds;
        public int AttackIndex { get; internal set; } = -1;
        public float Lead { get; private set; }
        public float StartBeat { get; private set; }
        public float ReleaseBeat => Note.HitBeat - Lead;
        public float FirstRelease { get; private set; }
        public int CastIndex { get; private set; }
        internal int FragmentIndex { get; set; }
        internal Target OtherCut { get; set; }
        internal Target FirstFragment { get; set; }
        internal Target NextFragment { get; set; }
        public int CastSize { get; private set; } = 1;
        internal Target NextInCast { get; private set; }
        internal Target FirstInCast { get; private set; }
        public Target ReboundFrom { get; private set; }
        public Target ReboundTo { get; private set; }
        public float FlightStartBeat => ReboundFrom?.Note.HitBeat ?? ReleaseBeat;

        // 완전한 세 타가 박 순서대로 모일 때만 같은 무기가 돌아온다.
        // 에디터에서 한 타를 삭제하거나 멀리 떼면 남은 탄은 각자 원래의 비행 시간을 쓴다.
        internal static void LinkReturns(Target a, Target b, Target c)
        {
            var spell = a.Note.spell;
            if (spell is not (BossSpell.WaterSkip or BossSpell.MoonOrbit or BossSpell.Pendulum)) return;
            if (a.Note.skin != Skin.Boss || b.Note.skin != Skin.Boss || c.Note.skin != Skin.Boss ||
                b.Note.HitBeat - a.Note.HitBeat is < .25f or > 1.5f ||
                c.Note.HitBeat - b.Note.HitBeat is < .25f or > 1.5f ||
                b.Note.IsGuard || a.Note.IsGuard != c.Note.IsGuard ||
                a.Note.IsGuard != (spell != BossSpell.WaterSkip)) return;
            if (spell == BossSpell.MoonOrbit)
            {
                // 칼바람이 한 바퀴 도는 사이 별도로 날아오는 깃털을 벤다.
                a.ReboundTo = c;
                c.ReboundFrom = a;
                return;
            }
            a.ReboundTo = b;
            b.ReboundFrom = a;
            b.ReboundTo = c;
            c.ReboundFrom = b;
        }
        // 방어를 누른 손과 별개로 베는 박이다. 같은 박에 울리는 반 박 마찰음도 여기서 구분한다.
        public Target BracedBy { get; internal set; }
        internal Target FirstCut { get; set; }
        internal Target NextCut { get; set; }

        internal bool CutAt(float beat)
        {
            for (var cut = FirstCut; cut != null && cut.Note.HitBeat <= beat + .0001f; cut = cut.NextCut)
                if (Mathf.Abs(cut.Note.HitBeat - beat) < .0001f) return true;
            return false;
        }

        public const float ReturnBeats = .8f;
        internal float VisibleThrough { get; }
        // 입력과 평가는 즉시 기록한다. 일찍 눌러도 탄은 검에 닿는 박까지 제 궤도를 따라간다.
        internal float ContactBeat => Mathf.Max(Note.HitBeat, InputBeat);
        internal float ReactionBeat => Mathf.Max(Note.HitBeat, ResolutionBeat);
        internal float CounterBeat => ReactionBeat + ReturnBeats;
        internal bool Approaching(float beat) => beat < Note.HitBeat && !float.IsNegativeInfinity(InputBeat);
        public bool CanGather => (!Note.IsHold || SpellPreset.Binds(Note.spell)) && Note.mechanic == Mechanic.Normal &&
            Note.spell > BossSpell.Bolt && SpellPreset.Fragments(Note.spell) == 0;
        public const float AnticipationBeats = 2;
        public bool HasTell => CanGather || (Path == Flight.Dart && Parent == null && Note.Required && !Note.IsHold);
        // 사용자가 비행을 길게 잡거나 준비를 줄인 맵은 지정한 실제 대기 시간 안에서만 움직인다.
        public float TellBeat => Mathf.Clamp(Note.HitBeat - AnticipationBeats, StartBeat, ReleaseBeat);
        public float WindBack(float beat)
        {
            if (!HasTell || beat < StartBeat || beat > ReleaseBeat) return 0;
            var start = Mathf.Max(StartBeat, TellBeat - .45f);
            var up = Mathf.SmoothStep(0, 1, (beat - start) / Mathf.Max(.001f, TellBeat - start));
            // 발사가 빠른 탄도 놓는 순간 크기와 위치가 튀지 않게 준비 구간에서 힘을 푼다.
            var settle = Mathf.Clamp(ReleaseBeat - TellBeat, .001f, .27f);
            return up * (1 - Mathf.SmoothStep(0, 1, (beat - TellBeat) / settle));
        }
        public float SizeBonusSeconds { get; private set; }
        public Target Parent { get; private set; }
        public readonly Flight Path;
        private readonly bool _sword;
        public HitState State;
        // 재시작 때 직전 구간의 노트는 다시 때리지 않는다. 놓친 버티기나 빗장도 성공으로 바뀌면 안 된다.
        internal bool MissedBeforeFlag;
        internal bool Cleared => State == HitState.Hit || State == HitState.Skipped && !MissedBeforeFlag;
        public JudgementType Judgement;
        public float InputBeat = float.NegativeInfinity;
        public float ResolutionBeat = float.NegativeInfinity;

        public Target(Note note, BeatClock clock, Level level, float legacyTravelUnits)
        {
            Note = note;
            Motion = BossHolds.Resolve(level, note);
            _sword = note.ClashesSword(level.bossId);
            HitSeconds = clock.SecondsAt(note.HitBeat);
            EndSeconds = clock.SecondsAt(note.EndBeat);
            // 빠른 곡에서도 늦은 판정 뒤의 피격과 반격까지 같은 탄을 그린다.
            VisibleThrough = Mathf.Max(note.EndBeat + 3, Mathf.Max(clock.BeatAt(EndSeconds + LongestWindowSeconds + .3f),
                clock.BeatAt(EndSeconds + LongestWindowSeconds) + ReturnBeats + .37f));
            var legacy = level.formatVersion == 1 && note.leadBeats == 0 && note.flight == Flight.Auto;
            Lead = note.leadBeats > 0 ? note.leadBeats :
                note.flight == Flight.Dart ? clock.BeatsBefore(note.HitBeat, BeatClock.DartSeconds) :
                legacy ? legacyTravelUnits / level.baseScrollSpeed : note.IsGuard ? 3f : 2.5f;
            Lead = Mathf.Clamp(Lead, .25f, 64);
            Path = note.flight != Flight.Auto ? note.flight :
                legacy ? Flight.Linear : note.IsGuard ? Flight.Arc : Flight.Rush;
            FirstRelease = ReleaseBeat;
            StartBeat = FirstRelease - note.windupBeats;

            SetSizeBonus(clock);
        }

        internal void Gather(Target first, int index, int count, Target next)
        {
            FirstInCast = first;
            NextInCast = next;
            StartBeat = first.StartBeat;
            FirstRelease = first.ReleaseBeat;
            CastIndex = index;
            CastSize = count;
        }

        internal void Attach(Target parent, BeatClock clock)
        {
            if (parent.Note.HitBeat >= Note.HitBeat) return;
            Parent = parent;
            StartBeat = parent.Note.HitBeat;
            Lead = Note.HitBeat - StartBeat;
            FirstRelease = StartBeat;
            SetSizeBonus(clock);
        }

        private void SetSizeBonus(BeatClock clock)
        {
            var note = Note;
            // 기준 화면에서 큰 탄이 검과 겹치는 시간 일부를 양쪽에 허용한다. 화면비나 줌으로 점수가 달라지지 않는다.
            var halfWidth = note.IsHold ? (_sword ? 61f : 31f) : note.IsGuard ? 24f : 18f;
            if (note.mechanic == Mechanic.Armor) halfWidth *= 1.24f;
            var distancePerBeat = Path == Flight.Dart ? 1.18f / Lead :
                Path == Flight.Linear ? 1f / Lead : .34f * FlightRate;
            SizeBonusSeconds = Mathf.Clamp((halfWidth * note.size - 18) / (620 * distancePerBeat)
                * clock.PeriodAt(note.HitBeat), 0f, MaxSizeBonus);
        }

        // 짧은 비행에도 같은 곡선을 압축해 쓴다. 끝 한 박을 고정하면 1.1박 탄이 처음 0.1박에
        // 길의 2/3를 가고 나머지를 기어가게 된다. 판정 여유도 실제 접촉 속도를 따른다.
        private float FlightRate => Mathf.Max(1, 3f / Lead);

        public float Remaining(float beatsLeft)
        {
            if (beatsLeft >= Lead) return 1;
            if (beatsLeft <= 0) return 0;
            if (Path == Flight.Linear) return beatsLeft / Lead;
            if (Path == Flight.Dart)
            {
                var u = beatsLeft / Lead;
                return u * (1 + .18f * (1 - u));
            }
            var rate = FlightRate;
            beatsLeft *= rate;
            if (beatsLeft <= 1f) return .34f * beatsLeft;
            var span = Lead * rate - 1f;
            var blend = Mathf.Min(.65f, span * .65f);
            var speed = (.66f - .17f * blend) / (span - .5f * blend);
            var d = beatsLeft - 1;
            var a = d / blend;
            var distance = d < blend ? d * (.34f + (speed - .34f) * a * a * (1 - .5f * a))
                : .17f * blend + speed * (d - .5f * blend);
            var t = Mathf.Clamp01(distance / .66f);
            var ramp = t * (1 - t);
            var fraction = Path switch
            {
                Flight.Rush => t + .42f * t * ramp,
                Flight.StopAndDash => t + 1.52f * ramp * ramp * Mathf.Sin(2 * Mathf.PI * t),
                Flight.Step => t - .18f * Mathf.SmoothStep(0, 1, t * 4) * Mathf.Sin(6 * Mathf.PI * t) / (6 * Mathf.PI),
                _ => t
            };
            return .34f + .66f * fraction;
        }

        public float Lift(float beatsLeft)
        {
            // 다음 탄과 동시에 힘을 모아도 속공이 가려지지 않게 높은 곳에서 검으로 곧장 쏜다.
            // 분열과 갑옷의 후속 탄은 앞선 탄이 닿은 위치에서 이어져야 한다.
            if (Path == Flight.Dart && Parent == null && Note.Required && !Note.IsHold)
                return 94f * Note.height * Remaining(beatsLeft);
            var t = Mathf.Clamp01(beatsLeft / Lead);
            var arc = Mathf.Sin(Mathf.PI * t);
            return Note.height * (Path switch
            {
                Flight.Arc => 70f * arc,
                Flight.Bounce => 24.5f * (1 - Mathf.Cos(t * Mathf.PI * 4)),
                Flight.Wave => 46f * Mathf.Sin(t * Mathf.PI * 3) * arc,
                Flight.Step => 24f * arc,
                Flight.Linear => (Note.IsGuard ? 12f : 4f) * arc,
                Flight.Dart => 5f * arc,
                _ => 13f * arc
            });
        }

        public JudgementTimeSettings Windows(TimingMode mode, JudgementTimeSettings precise)
        {
            if (mode == TimingMode.Precise) return precise;
            var extra = mode == TimingMode.Relaxed ? SizeBonusSeconds : SizeBonusSeconds * .5f;
            return new JudgementTimeSettings
            {
                perfect = (mode == TimingMode.Relaxed ? .045f : .035f) + extra * .33f,
                good = (mode == TimingMode.Relaxed ? .105f : .085f) + extra * .66f,
                bad = (mode == TimingMode.Relaxed ? RelaxedWindow : .20f) + extra
            };
        }

        public float ReleaseMargin(TimingMode mode) =>
            Mathf.Min((EndSeconds - HitSeconds) * .3f, mode == TimingMode.Relaxed ? .095f :
                mode == TimingMode.Standard ? .06f : .025f);
    }
}
