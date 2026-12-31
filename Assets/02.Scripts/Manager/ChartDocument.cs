using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 문서는 편집기가 소유한다. 전투를 시험하거나 초안을 들어 볼 때는 읽기용 사본을 건넨다.
    public sealed partial class ChartDocument
    {
        private sealed class Revision
        {
            public Level Data;
            public HashSet<string> Selection;
            public float Cursor;
            public string Title;
        }

        private readonly List<Revision> _history = new();
        private int _index;
        private Revision _saved;
        public Level Data => _history[_index].Data;
        public HashSet<string> Selection => _history[_index].Selection;
        public float Cursor => _history[_index].Cursor;
        public bool Dirty => _history[_index] != _saved;
        public bool CanUndo => _index > 0;
        public bool CanRedo => _index + 1 < _history.Count;
        public string Description => _history[_index].Title;
        public readonly PracticeLog Practice = new();
        public int LockedTracks;
        public bool LockNotes;
        public PatternBundle Clipboard;
        public float LeftBeat = -2, Zoom = 56, RangeStart, RangeEnd, Snap = .5f;
        public bool SnapOn = true, Loop, ExpandTracks;
        // 시험 플레이가 끝났을 때 다시 열 무대 탭과 작업 중이던 레이어다.
        public int StagePage = -1;
        public string EditingLayer;

        public ChartDocument(Level source, bool saved = true)
        {
            RangeEnd = source.beatsPerMeasure * 8;
            _history.Add(new Revision { Data = source, Selection = new HashSet<string>(), Title = "열기" });
            if (saved) _saved = _history[0];
        }

        // 현재 구간 밖으로 시작이나 끝을 옮길 때 두 칸을 특정 순서로 입력할 필요가 없게 한다.
        public void SetRangeEdge(bool start, float beat)
        {
            var length = RangeEnd - RangeStart;
            var a = start ? beat : beat <= RangeStart ? Mathf.Max(0, beat - length) : RangeStart;
            var b = !start ? beat : beat >= RangeEnd ? Mathf.Min(10000000, beat + length) : RangeEnd;
            if (!Level.Valid(a, -1024, 10000000) || !Level.Valid(b, 0, 10000000) || b - a < .01f)
                throw new InvalidOperationException("시작과 끝을 0.01박 이상 떨어뜨려 주세요.");
            RangeStart = a;
            RangeEnd = b;
        }

        public bool CanChange(Note note) => !LockNotes && !note.locked;
        public bool CanChange(LevelEvent cue) => !cue.locked && !IsLocked(cue.Track) &&
            (cue.kind != CueKind.LayerMotion || Data.layers.Find(l => l.id == cue.layerId)?.locked != true);
        public bool IsLocked(CueTrack track) => (LockedTracks & (1 << (int)track)) != 0;
        public float Quantize(float beat) => Mathf.Round(beat / Snap) * Snap;

        public void Apply(string title, float cursor, Action<Level, HashSet<string>> edit, float? nextCursor = null)
        {
            var copy = Data.Copy();
            var ids = new HashSet<string>(Selection);
            edit(copy, ids);
            FollowTutorials(copy);
            if (RhythmOnly || Data.pattern.Exists(n => n.mechanic == Mechanic.Split)) FollowTiming(copy);
            Commit(title, cursor, copy, ids, nextCursor ?? cursor);
        }

        public void Commit(string title, float cursor, Level data, HashSet<string> selected, float nextCursor)
        {
            data.CheckData();
            if (RhythmOnly) KeepInputs(data, selected);
            Practice.Clear();
            _history[_index].Cursor = cursor;
            if (CanRedo) _history.RemoveRange(_index + 1, _history.Count - _index - 1);
            _history.Add(new Revision { Data = data, Selection = selected, Cursor = nextCursor, Title = title });
            if (_history.Count > 81) _history.RemoveAt(0);
            _index = _history.Count - 1;
        }

        public Level Peek(int direction)
        {
            var next = _index + Math.Sign(direction);
            return next < 0 || next >= _history.Count ? null : _history[next].Data;
        }

        public void Navigate(int direction, float currentBeat)
        {
            var next = _index + Math.Sign(direction);
            if (next < 0 || next >= _history.Count) return;
            Practice.Clear();
            _history[_index].Cursor = currentBeat;
            _index = next;
            if (RhythmOnly) KeepInputs(Data, Selection);
        }

        // 경로 이동은 편집 명령이 아니다. 과거 버전도 같은 곡과 새 저장 위치를 참조해야 한다.
        public void MarkSaved(Level written)
        {
            var currentSong = LevelFiles.AudioPath(Data);
            foreach (var revision in _history)
            {
                var data = revision.Data;
                var path = LevelFiles.AudioPath(data);
                if (written.HasPackedSong && path == currentSong)
                {
                    data.packedSong = written.packedSong;
                    data.musicPath = written.musicPath;
                }
                else if (!data.HasPackedSong && !string.IsNullOrEmpty(path) && !path.StartsWith("$"))
                    data.musicPath = Path.GetRelativePath(Path.GetDirectoryName(written.loadedPath), path);
                data.loadedPath = written.loadedPath;
                data.levelUuid = written.levelUuid;
            }
            _saved = _history[_index];
        }

        public void ChangeSelection(string id, bool toggle, bool group)
        {
            var old = Selection.Contains(id);
            if (!toggle) Selection.Clear();
            var ids = new HashSet<string> { id };
            if (group)
            {
                var owner = Data.events.Find(e => e.id == id)?.ownerId ?? id;
                var note = Data.pattern.Find(n => n.id == owner);
                if (note != null) ids.Add(note.id);
                var key = note?.groupId;
                if (!string.IsNullOrEmpty(key))
                    foreach (var n in Data.pattern) if (n.groupId == key) ids.Add(n.id);
                foreach (var cue in Data.events) if (cue.ownerId != null && ids.Contains(cue.ownerId)) ids.Add(cue.id);
            }
            if (RhythmOnly) KeepInputs(Data, ids);
            if (toggle && old) Selection.ExceptWith(ids);
            else Selection.UnionWith(ids);
        }

        public void Move(float cursor, float shift, bool quantize = false)
        {
            Apply(quantize ? "박 맞추기" : "선택 이동", cursor, (data, ids) =>
            {
                if (RhythmOnly && data.pattern.Any(n => ids.Contains(n.id) && !CanChange(n)))
                    throw new InvalidOperationException("선택한 노트의 잠금을 먼저 풀어 주세요.");
                foreach (var n in data.pattern)
                {
                    if (!ids.Contains(n.id) || !CanChange(n)) continue;
                    var end = n.EndBeat;
                    n.HitBeat = quantize ? Quantize(n.HitBeat) : n.HitBeat + shift;
                    if (quantize && n.IsHold) n.durationBeats = Mathf.Max(Snap, Quantize(end) - n.HitBeat);
                }
                foreach (var e in data.events)
                {
                    if (!ids.Contains(e.id) || !CanChange(e)) continue;
                    var end = e.EndBeat;
                    e.TriggerBeat = quantize ? Quantize(e.TriggerBeat) : e.TriggerBeat + shift;
                    if (quantize && e.durationBeats > 0) e.durationBeats = Mathf.Max(Snap, Quantize(end) - e.TriggerBeat);
                }
            });
        }

        public void Delete(float cursor)
        {
            Apply("선택 삭제", cursor, (data, ids) =>
            {
                if (RhythmOnly)
                {
                    var linked = CopyIds();
                    if (data.pattern.Any(n => n.Required && linked.Contains(n.id) && !ids.Contains(n.id)))
                        throw new InvalidOperationException("분열탄과 두 번 베는 탄을 지울 때는 Shift를 누른 채 클릭해 한 묶음으로 선택하세요.");
                    ids.UnionWith(linked);
                    if (data.pattern.Any(n => ids.Contains(n.id) && !CanChange(n)) ||
                        data.events.Any(e => ids.Contains(e.id) && !CanChange(e)))
                        throw new InvalidOperationException("연결된 노트와 연출의 잠금을 먼저 풀어 주세요.");
                }
                if (data.events.Any(e => !CanChange(e) && e.ownerId != null && ids.Contains(e.ownerId) &&
                    data.pattern.Any(n => n.id == e.ownerId && CanChange(n))))
                    throw new InvalidOperationException("이 입력을 사용하는 연출의 잠금을 먼저 풀어 주세요.");
                foreach (var shell in data.pattern.Where(n => ids.Contains(n.id) && CanChange(n) && n.mechanic == Mechanic.Split))
                    if (data.pattern.Any(n => n.mechanic == Mechanic.Fragment && n.groupId == shell.groupId &&
                        (!ids.Contains(n.id) || !CanChange(n))))
                        throw new InvalidOperationException("갈라지는 탄을 지우려면 조각까지 전체 선택하세요.");
                data.pattern.RemoveAll(n => ids.Contains(n.id) && CanChange(n));
                data.events.RemoveAll(e => ids.Contains(e.id) && CanChange(e));
                var remains = new HashSet<string>(data.pattern.Select(n => n.id));
                data.events.RemoveAll(e => e.kind == CueKind.Tutorial && !string.IsNullOrEmpty(e.ownerId) &&
                    ids.Contains(e.ownerId) && !remains.Contains(e.ownerId) && CanChange(e));
                foreach (var e in data.events)
                    if (CanChange(e) && e.ownerId != null && !remains.Contains(e.ownerId)) e.Unlink();
                ids.IntersectWith(remains.Concat(data.events.Select(e => e.id)));
            });
        }

        public void Join(float cursor)
        {
            Apply("길게 잇기", cursor, (data, ids) =>
            {
                var pair = data.pattern.Where(n => ids.Contains(n.id)).OrderBy(n => n.HitBeat).ToArray();
                if (pair.Length != 2 || pair.Any(n => !n.IsGuard || !CanChange(n) || n.IsHold || n.mechanic != Mechanic.Normal))
                    throw new InvalidOperationException("잠기지 않은 방어 단타 두 개를 선택하세요.");
                var first = pair[0];
                var last = pair[1];
                if (last.HitBeat <= first.HitBeat ||
                    data.pattern.Any(n => n.Required && n.HitBeat > first.HitBeat && n.HitBeat < last.HitBeat) ||
                    data.events.Any(e => (e.Checkpoint || e.kind == CueKind.Tutorial) &&
                        e.TriggerBeat >= first.HitBeat && e.TriggerBeat <= last.HitBeat))
                    throw new InvalidOperationException("두 방어 사이의 입력, 안내와 체크포인트를 먼저 옮기세요.");
                if (data.events.Any(e => e.ownerId == last.id && !CanChange(e)))
                    throw new InvalidOperationException("끝 입력에 연결한 연출의 잠금을 먼저 풀어 주세요.");
                first.durationBeats = last.HitBeat - first.HitBeat;
                if (data.bossId == "MushBoom") first.skin = Skin.Sword;
                foreach (var e in data.events)
                    if (e.ownerId == last.id && CanChange(e)) e.ownerId = first.id;
                data.pattern.Remove(last);
                ids.Clear();
                ids.Add(first.id);
            });
        }

        public void Paste(float cursor, PatternBundle bundle, bool matchBoss = false)
        {
            if (bundle == null || bundle.Count == 0) throw new InvalidOperationException("복사한 패턴이 없습니다.");
            if (RhythmOnly && !bundle.notes.Any(n => n.Required))
                throw new InvalidOperationException("연출만 붙여 넣을 때는 전투 화면을 열어 주세요.");
            if ((LockNotes && bundle.notes.Count > 0) || bundle.cues.Any(e => IsLocked(e.Track)))
                throw new InvalidOperationException("붙여넣을 트랙의 잠금을 먼저 푸세요.");
            Apply("패턴 붙여넣기", cursor, (data, ids) => bundle.Insert(data, ids, cursor, matchBoss));
        }
    }

    [Serializable]
    public sealed class PatternBundle
    {
        public string name;
        public string sourceBossId;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public string sourceBossName;
        public List<Note> notes = new();
        public List<LevelEvent> cues = new();
        public List<StageLayer> layers = new();
        [JsonIgnore] public int Count => notes.Count + cues.Count;
        [JsonIgnore] public float End => Mathf.Max(notes.Count == 0 ? 0 : notes.Max(n => n.EndBeat),
            cues.Count == 0 ? 0 : cues.Max(e => e.EndBeat));

        public static PatternBundle Capture(Level level, ICollection<string> selected, string name, bool firstInput = false)
        {
            var bundle = new PatternBundle
            {
                name = name,
                sourceBossId = level.bossId,
                sourceBossName = level.customBoss?.name,
                notes = level.pattern.Where(n => selected.Contains(n.id)).Select(n => n.Copy()).ToList(),
                cues = level.events.Where(e => selected.Contains(e.id)).Select(e => e.Copy()).ToList()
            };
            if (bundle.Count == 0) throw new InvalidOperationException("패턴에 담을 입력이나 연출을 선택하세요.");
            var needed = new HashSet<string>();
            foreach (var note in bundle.notes)
            {
                // 다른 보스에게 옮겨도 원래 보스에 지정한 기본 탄과 파티클을 함께 가져간다.
                note.artId = level.ArtFor(note);
                if (string.IsNullOrEmpty(note.artId) || !needed.Add(note.artId)) continue;
                var particle = level.layers.Find(l => l.id == note.artId)?.particleId;
                if (!string.IsNullOrEmpty(particle)) needed.Add(particle);
            }
            foreach (var cue in bundle.cues.Where(c => c.kind is CueKind.LayerMotion or CueKind.BossAnimation))
            {
                var id = cue.layerId;
                while (!string.IsNullOrEmpty(id) && needed.Add(id))
                    id = level.layers.Find(l => l.id == id)?.parentId;
            }
            foreach (var layer in level.layers)
                if (needed.Contains(layer.id)) bundle.layers.Add(layer.Copy());
            var first = firstInput && bundle.notes.Any(n => n.Required)
                ? bundle.notes.Where(n => n.Required).Min(n => n.HitBeat)
                : bundle.notes.Select(n => n.HitBeat).Concat(bundle.cues.Select(e => e.TriggerBeat)).Min();
            foreach (var n in bundle.notes) n.HitBeat -= first;
            foreach (var e in bundle.cues) e.TriggerBeat -= first;
            return bundle;
        }

        public void Insert(Level level, HashSet<string> selected, float anchor, bool matchBoss = false)
        {
            selected.Clear();
            var map = new Dictionary<string, string>();
            var groups = new Dictionary<string, string>();
            var layerMap = new Dictionary<string, string>();
            // 파티클을 먼저 연결해야 같은 ID로 따로 수정한 두 맵을 합쳐도 노트 그림이 뒤섞이지 않는다.
            var added = new List<StageLayer>();
            foreach (var layer in layers.OrderBy(l => l.slot == LayerSlot.Particle ? 0 : 1))
            {
                var source = layer.Copy();
                if (!string.IsNullOrEmpty(source.particleId)) source.particleId = layerMap[source.particleId];
                var target = source.IsClip
                    ? level.layers.Find(l => l.SameClip(source))
                    : level.layers.Find(l => !l.IsClip && (l.id == source.id ||
                        (source.IsOriginal && l.IsOriginal && l.source == source.source)));
                if (target == null)
                {
                    target = source;
                    if (level.layers.Any(l => l.id == target.id)) target.id = Guid.NewGuid().ToString("N");
                    target.locked = false;
                    level.layers.Add(target);
                    added.Add(target);
                }
                if (target.locked) throw new InvalidOperationException($"{target.name} 레이어의 잠금을 먼저 풀어 주세요.");
                layerMap[layer.id] = target.id;
            }
            foreach (var layer in added)
                if (!string.IsNullOrEmpty(layer.parentId)) layer.parentId = layerMap[layer.parentId];
            foreach (var source in notes)
            {
                var n = source.Clone();
                n.HitBeat += anchor;
                // 갑옷과 분열은 묶음 고유의 그림을 쓴다. 기본 탄과 긴 방어만 새 보스의 연출을 받는다.
                if (matchBoss && n.mechanic == Mechanic.Normal)
                {
                    n.skin = Skin.Boss;
                    n.artId = null;
                }
                else if (!string.IsNullOrEmpty(n.artId) && layerMap.TryGetValue(n.artId, out var image)) n.artId = image;
                n.locked = false;
                map[source.id] = n.id;
                if (!string.IsNullOrEmpty(source.groupId))
                {
                    if (!groups.TryGetValue(source.groupId, out var group))
                        groups[source.groupId] = group = Guid.NewGuid().ToString("N");
                    n.groupId = group;
                }
                level.pattern.Add(n);
                selected.Add(n.id);
            }
            foreach (var source in cues)
            {
                var e = source.Clone();
                e.TriggerBeat += anchor;
                if (e.kind is CueKind.LayerMotion or CueKind.BossAnimation && layerMap.TryGetValue(e.layerId, out var layerId))
                    e.layerId = layerId;
                e.locked = false;
                if (source.ownerId != null && map.TryGetValue(source.ownerId, out var mapped)) e.ownerId = mapped;
                else e.Unlink();
                level.events.Add(e);
                selected.Add(e.id);
            }
        }
    }
}
