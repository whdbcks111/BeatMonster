using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _02.Scripts.Manager
{
    public sealed partial class ChartDocument
    {
        public bool RhythmOnly { get; private set; }

        public void ShowRhythm(bool enabled)
        {
            RhythmOnly = enabled;
            if (enabled) KeepInputs(Data, Selection);
        }

        private static void KeepInputs(Level level, HashSet<string> ids) =>
            ids.IntersectWith(level.pattern.Where(n => n.Required).Select(n => n.id));

        private static bool Follows(LevelEvent cue) =>
            !string.IsNullOrEmpty(cue.ownerId) && !cue.Checkpoint && cue.Track != CueTrack.Progress;

        // 조각 하나를 복사해도 깨질 탄과 반응음이 빠지지 않는다. 일반 탄은 선택한 만큼만 복사한다.
        internal HashSet<string> CopyIds()
        {
            var all = new HashSet<string>(Selection);
            var pairs = new HashSet<string>(Data.pattern.Where(n => Selection.Contains(n.id) &&
                (n.mechanic is Mechanic.Split or Mechanic.Fragment or Mechanic.Armor or Mechanic.Break) &&
                !string.IsNullOrEmpty(n.groupId)).Select(n => n.groupId));
            foreach (var n in Data.pattern)
                if (pairs.Contains(n.groupId)) all.Add(n.id);
            foreach (var e in Data.events)
                if (Follows(e) && all.Contains(e.ownerId)) all.Add(e.id);
            return all;
        }

        public PatternBundle Capture(string name) =>
            PatternBundle.Capture(Data, CopyIds(), name, RhythmOnly);

        public PatternBundle SelectedAttack(string name)
        {
            var ids = new HashSet<string>(Selection);
            var groups = new HashSet<string>(Data.pattern.Where(n => ids.Contains(n.id) &&
                !string.IsNullOrEmpty(n.groupId)).Select(n => n.groupId));
            foreach (var note in Data.pattern)
                if (groups.Contains(note.groupId)) ids.Add(note.id);
            foreach (var cue in Data.events)
            {
                if (ids.Contains(cue.id) && cue.Track == CueTrack.Progress)
                    throw new InvalidOperationException("체크포인트와 BPM은 공격에서 빼고 선택하세요.");
                if (Follows(cue) && ids.Contains(cue.ownerId)) ids.Add(cue.id);
            }
            if (!Data.pattern.Any(n => n.Required && ids.Contains(n.id)))
                throw new InvalidOperationException("보스의 공격에 넣을 베기나 방어를 선택하세요.");
            return PatternBundle.Capture(Data, ids, name.Trim(), true);
        }

        public void SaveAttack(float cursor, string name, int replace = -1)
        {
            if (Data.customBoss == null) throw new InvalidOperationException("맵에서 새 보스를 먼저 만드세요.");
            var part = SelectedAttack(name);
            if (part.notes.Count > 1 && part.notes.All(n => string.IsNullOrEmpty(n.groupId)))
            {
                var group = Guid.NewGuid().ToString("N");
                foreach (var note in part.notes) note.groupId = group;
            }
            var attack = new BossAttack { name = part.name, notes = part.notes, cues = part.cues };
            Apply("보스 공격 저장", cursor, (level, _) =>
            {
                var list = level.customBoss.attacks;
                if (replace < 0) list.Add(attack);
                else list[replace] = attack;
            });
        }

        public bool CanSplit(Note n) => CanChange(n) && !n.IsHold && n.mechanic == Mechanic.Normal &&
            string.IsNullOrEmpty(n.groupId) && n.spell <= BossSpell.Bolt;

        // 여기서 고르는 박은 탄이 깨질 때다. 첫 입력 박에 맞춰 넣는 완성 패턴과 구분한다.
        public void StartSplit(float cursor, float burst, bool useSelection = false)
        {
            if (LockNotes) throw new InvalidOperationException("노트 트랙의 잠금을 풀어 주세요.");
            Apply("갈라질 탄 놓기", cursor, (level, ids) =>
            {
                var shell = new Note
                {
                    HitBeat = burst, mechanic = Mechanic.Split, skin = Skin.Stone, size = 1.42f,
                    groupId = Guid.NewGuid().ToString("N"), flight = Flight.Linear, leadBeats = 2
                };
                if (useSelection)
                {
                    var parts = level.pattern.Where(n => ids.Contains(n.id)).OrderBy(n => n.HitBeat).ToArray();
                    if (parts.Length == 0 || parts.Length != ids.Count || !parts.All(CanSplit))
                        throw new InvalidOperationException("아직 묶지 않은 베기나 방어를 선택하세요.");
                    var previous = burst;
                    foreach (var part in parts)
                    {
                        if (part.HitBeat <= previous + .0001f || part.HitBeat - burst > 64)
                            throw new InvalidOperationException("탄이 깨진 다음 64박 안에 조각마다 다른 박을 정하세요.");
                        part.artId = level.ArtFor(part);
                        AttachFragment(shell, part);
                        previous = part.HitBeat;
                    }
                }
                level.pattern.Add(shell);
                ids.Clear();
                ids.Add(shell.id);
            }, burst);
        }

        private static void AttachFragment(Note shell, Note child)
        {
            child.groupId = shell.groupId;
            child.mechanic = Mechanic.Fragment;
            child.spell = shell.spell;
            child.windupBeats = 0;
            child.leadBeats = child.HitBeat - shell.HitBeat;
        }

        public void AppendFragment(float cursor, string shellId, float hit, bool guard)
        {
            Apply(guard ? "막을 조각 추가" : "벨 조각 추가", cursor, (level, ids) =>
            {
                var shell = level.pattern.Find(n => n.id == shellId && n.mechanic == Mechanic.Split);
                if (shell == null || !CanChange(shell) || string.IsNullOrEmpty(shell.groupId))
                    throw new InvalidOperationException("갈라질 탄을 선택하고 잠금을 풀어 주세요.");
                if (hit <= shell.HitBeat + .0001f || hit - shell.HitBeat > 64)
                    throw new InvalidOperationException($"{shell.HitBeat:0.###}박에 탄이 깨진 다음 64박 안에서 골라 주세요.");
                if (level.pattern.Any(n => n.groupId == shell.groupId && Mathf.Abs(n.HitBeat - hit) < .0001f))
                    throw new InvalidOperationException($"{hit:0.###}박에 닿는 조각이 이미 있습니다. 다른 박을 골라 주세요.");
                var child = new Note { HitBeat = hit, noteType = guard ? "Defend" : "Attack", flight = Flight.Linear };
                child.artId = level.ArtFor(child);
                if (string.IsNullOrEmpty(child.artId) && shell.spell == BossSpell.None) child.skin = shell.skin;
                AttachFragment(shell, child);
                level.pattern.Add(child);
                ids.Clear();
                ids.Add(shell.id);
            });
        }

        // 선택한 입력은 같은 ID로 남겨 사용자 그림과 이미 연결한 연출이 계속 따라가게 한다.
        public void WrapSplit(float cursor, BossSpell spell)
        {
            var selected = Data.pattern.Where(n => Selection.Contains(n.id)).OrderBy(n => n.HitBeat).ToArray();
            if (selected.Length is not (2 or 3) || selected.Length != Selection.Count ||
                selected.Length != SpellPreset.Fragments(spell) ||
                selected.Any(n => !CanChange(n) || n.IsHold || n.mechanic != Mechanic.Normal ||
                    !string.IsNullOrEmpty(n.groupId) || n.spell > BossSpell.Bolt))
                throw new InvalidOperationException("묶이지 않은 짧은 노트 두 개나 세 개를 고르세요.");
            for (var i = 1; i < selected.Length; i++)
                if (selected[i].HitBeat <= selected[i - 1].HitBeat + .0001f)
                    throw new InvalidOperationException("조각마다 다른 박을 정해 주세요.");
            var first = selected[0].HitBeat;
            var bundle = SpellPreset.Create(spell, new BeatClock(Data), first);
            if (bundle.cues.Any(e => IsLocked(e.Track)))
                throw new InvalidOperationException("껍질이 터지는 소리를 넣으려면 효과음 트랙의 잠금을 푸세요.");
            var shell = bundle.notes.First(n => n.mechanic == Mechanic.Split);
            shell.HitBeat += first;
            if (selected[^1].HitBeat - shell.HitBeat > 64)
                throw new InvalidOperationException("조각은 갈라진 뒤 64박 안에 닿도록 놓으세요.");
            Apply("분열탄 만들기", cursor, (level, ids) =>
            {
                foreach (var child in level.pattern.Where(n => ids.Contains(n.id)))
                {
                    child.artId = level.ArtFor(child);
                    AttachFragment(shell, child);
                }
                level.pattern.Add(shell);
                ids.Add(shell.id);
                foreach (var sound in bundle.cues)
                {
                    sound.TriggerBeat += first;
                    level.events.Add(sound);
                    ids.Add(sound.id);
                }
            });
        }

        // 시작 전 연출은 준비 시간, 끝난 뒤 연출은 끝박과의 간격을 보존한다.
        // 버티기 도중에 맞춘 연출은 같은 진행률에서 시작한다.
        private static float MapBeat(Note before, Note after, float beat)
        {
            if (!before.IsHold || beat <= before.HitBeat || before.durationBeats == after.durationBeats)
                return beat + (after.HitBeat - before.HitBeat);
            if (beat >= before.EndBeat) return beat + (after.EndBeat - before.EndBeat);
            return after.HitBeat + (beat - before.HitBeat) * after.durationBeats / before.durationBeats;
        }

        // 안내는 입력과 함께 이동하되 기술을 복사할 때마다 따라붙지는 않는다.
        private void FollowTutorials(Level level)
        {
            foreach (var cue in level.events)
            {
                if (cue.kind != CueKind.Tutorial || string.IsNullOrEmpty(cue.ownerId)) continue;
                var original = Data.events.Find(e => e.id == cue.id);
                if (original == null || original.ownerId != cue.ownerId || original.TriggerBeat != cue.TriggerBeat) continue;
                var before = Data.pattern.Find(n => n.id == cue.ownerId);
                var after = level.pattern.Find(n => n.id == cue.ownerId);
                if (before == null || after == null || before.HitBeat == after.HitBeat) continue;
                if (!CanChange(cue)) throw new InvalidOperationException("첫 입력 안내와 진행 트랙의 잠금을 먼저 풀어 주세요.");
                cue.TriggerBeat += after.HitBeat - before.HitBeat;
            }
        }

        private void FollowTiming(Level level)
        {
            var old = Data.pattern.ToDictionary(n => n.id);
            var edited = level.pattern.ToDictionary(n => n.id);
            var changedGroups = new HashSet<string>();
            foreach (var n in level.pattern)
            {
                if (!old.TryGetValue(n.id, out var prior) ||
                    (prior.HitBeat == n.HitBeat && prior.EndBeat == n.EndBeat)) continue;
                if (RhythmOnly && n.IsHold && level.events.Any(e => (e.Checkpoint || e.kind == CueKind.Tutorial) &&
                        e.TriggerBeat >= n.HitBeat && e.TriggerBeat <= n.EndBeat))
                    throw new InvalidOperationException("버티기 밖에 체크포인트와 안내가 오도록 박을 옮겨 주세요.");
                if (!string.IsNullOrEmpty(n.groupId) && (RhythmOnly || n.mechanic is Mechanic.Split or Mechanic.Fragment))
                    changedGroups.Add(n.groupId);
            }
            foreach (var group in Data.pattern.Where(n => changedGroups.Contains(n.groupId)).GroupBy(n => n.groupId))
            {
                var owner = group.FirstOrDefault(n => n.mechanic is Mechanic.Split or Mechanic.Armor);
                if (owner == null || !edited.TryGetValue(owner.id, out var parent)) continue;
                var child = owner.mechanic == Mechanic.Split ? Mechanic.Fragment : Mechanic.Break;
                var parts = group.Where(n => n.mechanic == child && edited.ContainsKey(n.id)).OrderBy(n => n.HitBeat).ToArray();
                if (parts.Length == 0) continue;
                if (RhythmOnly && owner.mechanic == Mechanic.Split)
                {
                    var first = parts[0];
                    var shift = edited[first.id].HitBeat - first.HitBeat;
                    if (shift != 0 && !CanChange(owner))
                        throw new InvalidOperationException("분열 원본의 잠금을 먼저 풀어 주세요.");
                    parent.HitBeat = owner.HitBeat + shift;
                }
                var previous = parent.HitBeat;
                foreach (var part in parts)
                {
                    var n = edited[part.id];
                    if (n.HitBeat <= previous || n.HitBeat - parent.HitBeat > 64)
                        throw new InvalidOperationException("탄이 갈라진 뒤 64박 안에 도착 순서대로 놓으세요.");
                    var lead = n.HitBeat - parent.HitBeat;
                    if (lead != part.leadBeats && !CanChange(part))
                        throw new InvalidOperationException("연결된 노트의 잠금을 먼저 풀어 주세요.");
                    n.leadBeats = lead;
                    previous = n.HitBeat;
                }
            }
            foreach (var cue in level.events)
            {
                if (!Follows(cue) || !old.TryGetValue(cue.ownerId, out var before) ||
                    !edited.TryGetValue(cue.ownerId, out var after) ||
                    before.HitBeat == after.HitBeat && before.EndBeat == after.EndBeat) continue;
                if (!RhythmOnly && before.mechanic is not (Mechanic.Split or Mechanic.Fragment)) continue;
                var start = MapBeat(before, after, cue.TriggerBeat);
                var end = MapBeat(before, after, cue.EndBeat);
                if (start == cue.TriggerBeat && end == cue.EndBeat) continue;
                if (!CanChange(cue)) throw new InvalidOperationException("연결된 연출이나 트랙의 잠금을 먼저 풀어 주세요.");
                cue.TriggerBeat = start;
                if (before.durationBeats != after.durationBeats) cue.durationBeats = Mathf.Max(0, end - start);
            }
        }
    }
}
