using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _02.Scripts.Manager
{
    public readonly struct ChartIssue
    {
        public readonly string Id;
        public readonly string Message;
        public readonly float Beat;
        public readonly bool Blocking;
        public readonly bool FastHalfBeat;
        internal readonly string PreviousInput, LastInput;
        internal readonly float GapSeconds;
        public ChartIssue(string id, float beat, string message, bool blocking = false,
            string previousInput = null, float gapSeconds = 0, bool fastHalfBeat = false, string lastInput = null)
        {
            Id = id;
            Beat = beat;
            Message = message;
            Blocking = blocking;
            FastHalfBeat = fastHalfBeat;
            PreviousInput = previousInput;
            LastInput = lastInput ?? id;
            GapSeconds = gapSeconds;
        }
    }

    public static class ChartReview
    {
        public static List<ChartIssue> Inspect(BeatChart chart, float audioLength)
        {
            var list = new List<ChartIssue>();
            var ids = new HashSet<string>(chart.Level.pattern.Select(n => n.id));
            foreach (var target in chart.Launches)
                if (target.Note.mechanic == Mechanic.Split && target.FirstFragment == null)
                    list.Add(new ChartIssue(target.Note.id, target.Note.HitBeat, "갈라진 뒤에 닿을 조각을 추가하세요.", false));
            var notes = chart.Hits;
            var holds = new List<Note>();
            Target lastEnd = null;
            for (var i = 0; i < notes.Length; i++)
            {
                var t = notes[i];
                var n = t.Note;
                void Warn(string text, bool block = false) => list.Add(new ChartIssue(n.id, n.HitBeat, text, block));
                // 한 손으로 버티면서 다른 손으로 베는 구간은 각 베기의 간격을 본다.
                var previous = t.BracedBy == null ? lastEnd : notes[i - 1];
                var prior = t.BracedBy != null ? previous.HitSeconds : previous?.EndSeconds ?? float.NegativeInfinity;
                if (t.HitSeconds <= prior + .0001f) Warn("같은 박에 두 번 누르거나 버티는 동안 또 막을 수 없습니다.", true);
                else if (t.HitSeconds - prior < .2f - .0001f)
                {
                    var gap = t.HitSeconds - prior;
                    // 빠른 곡의 정확한 반 박과, 손이 꼬일 수 있는 더 좁거나 어긋난 간격을 구분한다.
                    var afterHold = previous.Note.IsHold && t.BracedBy == null;
                    var fromBeat = afterHold ? previous.Note.EndBeat : previous.Note.HitBeat;
                    var half = gap >= .16f - .0001f && Mathf.Abs(n.HitBeat - fromBeat - .5f) < .0001f &&
                        Mathf.Abs(n.HitBeat * 2 - Mathf.Round(n.HitBeat * 2)) < .0002f;
                    var source = afterHold ? "버티기를 마치고" : "앞 노트를 치고";
                    list.Add(new ChartIssue(n.id, n.HitBeat, $"{source} {gap * 1000:0}ms 뒤",
                        previousInput: previous.Note.id, gapSeconds: gap, fastHalfBeat: half));
                }
                if (n.IsHold)
                {
                    holds.Add(n);
                    if (t.EndSeconds - t.HitSeconds < .16f) Warn("버티기가 160ms보다 짧습니다.", true);
                    if (t.EndSeconds - t.HitSeconds > 6f) Warn("버티기가 6초보다 깁니다.");
                }
                if (n.mechanic is Mechanic.Fragment or Mechanic.Break && t.Parent == null)
                    Warn("분열이나 갑옷의 앞 동작이 없습니다.");
                if (t.Parent != null && t.Parent.Note.HitBeat >= n.HitBeat)
                    Warn("뒤 동작을 앞 동작 다음으로 옮기세요.", true);
                if (t.HitSeconds + chart.Level.startOffset < -.001f) Warn("음원이 시작되기 전의 입력입니다.");
                if (audioLength > 0 && t.EndSeconds + chart.Level.startOffset > audioLength + .005f)
                    Warn("음원 뒤에 입력이 있습니다.", true);
                if (i > 0 && t.ReleaseBeat < notes[i-1].ReleaseBeat - .0001f && t.Parent == null && notes[i-1].Parent == null)
                    Warn("다음 탄이 먼저 출발합니다. 궤적 겹침을 확인하세요.");
                if (lastEnd == null || t.EndSeconds >= lastEnd.EndSeconds) lastEnd = t;
            }
            var running = new Dictionary<CueKind, LevelEvent>();
            foreach (var e in chart.Cues)
            {
                void Warn(string text, bool block = false) => list.Add(new ChartIssue(e.id, e.TriggerBeat, text, block));
                if (e.Checkpoint && holds.Any(n => e.TriggerBeat >= n.HitBeat && e.TriggerBeat <= n.EndBeat))
                    Warn("버티기 밖으로 체크포인트를 옮기세요.", true);
                if (e.kind == CueKind.Sound)
                {
                    if (StageSounds.UsesCatalog(e.preset) && StageSounds.Lookup(e.preset) == null)
                        Warn("내장 목록에 없는 효과음입니다. 다른 소리로 바꿔 주세요.", true);
                    if (e.TriggerBeat >= chart.ResultBeat)
                        Warn("전투가 끝난 뒤의 효과음입니다. 레벨에서 종료 박을 늘리세요.");
                }
                if (e.NeedsTarget)
                {
                    var owner = chart.TargetWithId(e.ownerId);
                    if (owner == null) Warn("반응 조건에 사용할 입력을 연결하세요.", true);
                    else if (e.condition == CueCondition.Contact && !owner.Note.IsHold)
                        Warn("맞대기 시작은 긴 방어에만 연결할 수 있습니다.", true);
                }
                else if (!string.IsNullOrEmpty(e.ownerId) && !ids.Contains(e.ownerId)) Warn("연결된 노트가 없습니다.");
                if (e.kind == CueKind.Tutorial)
                {
                    if (holds.Any(n => e.TriggerBeat >= n.HitBeat && e.TriggerBeat <= n.EndBeat))
                        Warn("버티기 도중에는 안내로 멈출 수 없습니다.", true);
                    var owner = chart.TargetWithId(e.ownerId);
                    if (owner != null && (!owner.Note.Required || owner.BracedBy != null))
                        Warn("직접 누르는 탄이나 버티기를 시작하는 노트에 안내를 연결하세요.");
                    else if (owner != null && e.TriggerBeat >= owner.Note.HitBeat)
                        Warn("첫 입력 안내를 탄이 닿기 전으로 옮기세요.");
                }
                if (e.kind is not (CueKind.CameraPan or CueKind.CameraZoom or CueKind.TravelSpeed or CueKind.Palette
                    or CueKind.Tempo or CueKind.Bloom or CueKind.Saturation)) continue;
                if (running.TryGetValue(e.kind, out var previous))
                {
                    if (Mathf.Abs(previous.TriggerBeat - e.TriggerBeat) < .0001f)
                        Warn("같은 설정이 한 박에 겹칩니다.", e.kind == CueKind.Tempo);
                    else if (previous.EndBeat > e.TriggerBeat) Warn("이전 보간이 끝나기 전에 값이 바뀝니다.");
                }
                running[e.kind] = e;
            }
            list.Sort((a, b) => a.Beat.CompareTo(b.Beat));
            return list;
        }

        // 타임라인에는 모든 경고를 남기고 점검 창에서는 서로 이어진 짧은 간격만 한 줄로 묶는다.
        public static List<ChartIssue> Summarize(IReadOnlyList<ChartIssue> issues)
        {
            var rows = new List<ChartIssue>();
            for (var i = 0; i < issues.Count; i++)
            {
                var first = issues[i];
                var begin = i;
                var shortest = first.GapSeconds;
                while (first.PreviousInput != null && i + 1 < issues.Count &&
                       issues[i + 1].FastHalfBeat == first.FastHalfBeat &&
                       issues[i + 1].PreviousInput == issues[i].Id)
                    shortest = Mathf.Min(shortest, issues[++i].GapSeconds);
                if (begin == i) rows.Add(first);
                else rows.Add(new ChartIssue(first.Id, first.Beat,
                    $"{issues[i].Beat:0.###}박까지 {i - begin + 1}회   최소 {shortest * 1000:0}ms",
                    previousInput: first.PreviousInput, gapSeconds: shortest, fastHalfBeat: first.FastHalfBeat, lastInput: issues[i].Id));
            }
            return rows;
        }

        public static void FitGrid(Level level, float bpm, float offset, bool preserveSeconds)
        {
            if (!Level.Valid(bpm, 1, 1000) || !Level.Valid(offset, -36000, 36000))
                throw new ArgumentException("BPM 또는 첫 박 시간이 잘못되었습니다.");
            var oldClock = new BeatClock(level);
            var shift = level.startOffset - offset;
            level.defaultBpm = bpm;
            level.startOffset = offset;
            if (!preserveSeconds) return;

            // 변속 지점의 파일 시간을 먼저 고정하고 새 박자 지도를 만든다.
            var period = 60f / bpm;
            float seconds = 0, beat = 0;
            foreach (var tempo in level.events.Where(e => e.kind == CueKind.Tempo).OrderBy(e => e.TriggerBeat))
            {
                var time = oldClock.SecondsAt(tempo.TriggerBeat) + shift;
                if (time < 0) throw new InvalidOperationException("첫 변속점이 0박 이전으로 이동합니다.");
                tempo.TriggerBeat = beat + (time - seconds) / period;
                beat = tempo.TriggerBeat;
                seconds = time;
                period = 60f / tempo.value;
            }
            var next = new BeatClock(level);
            float Convert(float b) => next.BeatAt(oldClock.SecondsAt(b) + shift);
            foreach (var n in level.pattern)
            {
                var start = Convert(n.HitBeat);
                var end = Convert(n.EndBeat);
                if (n.leadBeats > 0) n.leadBeats = start - Convert(n.HitBeat - n.leadBeats);
                n.HitBeat = start;
                n.durationBeats = end - start;
            }
            foreach (var e in level.events)
            {
                if (e.kind == CueKind.Tempo) continue;
                var start = Convert(e.TriggerBeat);
                var end = Convert(e.EndBeat);
                e.TriggerBeat = start;
                e.durationBeats = end - start;
            }
            if (level.endBeat > 0) level.endBeat = Convert(level.endBeat);
        }
    }
}
