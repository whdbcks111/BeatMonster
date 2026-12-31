using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _02.Scripts.Manager
{
    public sealed class DraftOptions
    {
        public int Difficulty = 1;
        public int CutMilliseconds = 730;
        public int DartEveryBars = 4;
        public int GuardMilliseconds => CutMilliseconds + 70;
        public int HoldMilliseconds => CutMilliseconds + 260;
        public bool FillOnly;
        public bool AllowHolds = true;
        public bool UseBossSpells;
        public bool Demonstrate = true;
        public bool Direction = true;
        public int MaximumVisible = 5;
        public float MinimumGap = .15f;
        public int Seed = 1;
        public MidiGuide.Part Instrument;
    }

    // 추천 결과와 원본을 분리한다. 개별 마디를 제외해도 원본과 잠긴 요소는 그대로 둔다.
    public sealed class PatternDraft
    {
        public Level Preview { get; private set; }
        public readonly HashSet<string> Added = new();
        public readonly HashSet<string> Removed = new();
        public readonly List<string> Motifs = new();
        public int Protected, Omitted;
        public int Inputs, Holds;
        public int Darts { get; private set; }
        public int Casts { get; private set; }
        public readonly float Start, End;
        private readonly List<Target> _kept = new();
        private readonly List<(float beat, int change)> _edges = new();
        private readonly float _legacyTravel;
        private readonly BeatClock _clock;
        private readonly DraftOptions _settings;
        private readonly MusicAnalysis _music;
        private readonly ChartDocument _document;
        private readonly int _bar;
        private readonly string _boss;
        private readonly System.Random _random;
        private readonly HashSet<int> _excluded;
        private readonly Dictionary<string, string[]> _roles = new()
        {
            ["Slime"] = new[] { "---", "D-A", "D-A", "DD-", "A--", "D-A", "DDA", "A--" },
            ["MushBoom"] = new[] { "---", "DDA", "-DA", "DDA", "DD-", "AAA", "DDA", "-A-" },
            ["GuardianOfGrassland"] = new[] { "---", "DDA", "DDA", "D-A", "AAD", "AAD", "DDA", "--A" }
        };

        public PatternDraft(ChartDocument document, MusicAnalysis music, float start, float end,
            DraftOptions settings, HashSet<int> excludedBars = null, float legacyTravelUnits = 41f)
        {
            _music = music ?? throw new InvalidOperationException("먼저 음원을 분석하세요.");
            _settings = settings;
            _document = document;
            _excluded = excludedBars ?? new HashSet<int>();
            Preview = document.Data.Copy();
            _legacyTravel = legacyTravelUnits;
            _bar = Preview.beatsPerMeasure;
            _boss = Note.Weapon(Preview.bossId) switch
            {
                Skin.Sword => "MushBoom",
                Skin.Cable => "GuardianOfGrassland",
                _ => "Slime"
            };
            _random = new System.Random(settings.Seed);
            Start = start;
            End = end;
            if (_document.LockNotes) throw new InvalidOperationException("노트 트랙이 잠겼습니다.");
            if (settings.CutMilliseconds is < 600 or > 1800 || settings.DartEveryBars is < 0 or > 8)
                throw new InvalidOperationException("베기 비행은 600~1800ms, 속공 간격은 0~8마디로 정하세요.");
            if (_bar < 3 || _bar > 16) throw new InvalidOperationException("자동 초안은 마디당 3~16박을 지원합니다.");
            if (start < 0 || end <= start || end - start > _bar * 512)
                throw new InvalidOperationException("0박 이후, 최대 512마디 범위를 선택하세요.");
            RemoveEditable();
            var kept = new BeatChart(Preview, legacyTravelUnits);
            _clock = kept.Clock;
            _kept.AddRange(kept.Hits);
            if (!InsideAudio(start) || !InsideAudio(end - .001f))
                throw new InvalidOperationException("선택 구간이 음원을 벗어났습니다.");
            for (var from = start; from < end - .001f; from += _bar * 8)
                GeneratePhrase(from, Mathf.Min(end, from + _bar * 8));
            if (Inputs == 0) throw new InvalidOperationException("배치할 강세나 빈자리가 없습니다. 구간, 잠금과 간격을 확인하세요.");
            ChooseDarts();
            if (_settings.UseBossSpells) ArrangeSpells();
            Preview.pattern.Sort((a, b) => a.HitBeat.CompareTo(b.HitBeat));
            Preview.events.Sort((a, b) => a.TriggerBeat.CompareTo(b.TriggerBeat));
            Preview.CheckData();
        }

        public bool Includes(float beat) => beat >= Start - .0001f && beat < End - .0001f &&
            !_excluded.Contains(Mathf.FloorToInt((beat - Start + .0001f) / _bar));
        private bool InsideAudio(float beat)
        {
            var seconds = _clock.SecondsAt(beat) + Preview.startOffset;
            return seconds >= -.0001f && seconds <= _music.Length + .0001f;
        }

        private void RemoveEditable()
        {
            var owners = new HashSet<string>(Preview.events.Where(e => e.ownerId != null &&
                    (!_document.CanChange(e) || !Includes(e.TriggerBeat)))
                .Select(e => e.ownerId));
            Preview.pattern.RemoveAll(n =>
            {
                // 경계를 가로지르는 롱노트와 수제 기믹은 한쪽만 지우지 않는다.
                if (!Includes(n.HitBeat)) return false;
                if (!string.IsNullOrEmpty(n.groupId) || n.mechanic != Mechanic.Normal || n.locked ||
                    owners.Contains(n.id) || n.EndBeat > End || n.IsHold && CrossesExcludedBar(n.HitBeat, n.EndBeat))
                {
                    Protected++;
                    return false;
                }
                if (_settings.FillOnly) return false;
                Removed.Add(n.id);
                return true;
            });
            Preview.events.RemoveAll(e =>
            {
                if (!_document.CanChange(e)) return false;
                if (e.ownerId != null && Removed.Contains(e.ownerId) ||
                    (!_settings.FillOnly && Includes(e.TriggerBeat) && e.kind == CueKind.BossCue && e.text == "자동 시범"))
                {
                    Removed.Add(e.id);
                    return true;
                }
                return false;
            });
        }

        private bool CrossesExcludedBar(float head, float tail)
        {
            foreach (var bar in _excluded)
            {
                var from = Start + bar * _bar;
                if (head < from + _bar && tail > from) return true;
            }
            return false;
        }

        private void GeneratePhrase(float from, float to)
        {
            if (_settings.Instrument != null)
            {
                InstrumentPhrase(from, to);
                return;
            }
            var slots = _bar * 2;
            var bars = Mathf.CeilToInt((to - from) / _bar - .00001f);
            var accents = new float[bars, slots];
            var avg = new float[slots];
            float total = 0;
            for (var b = 0; b < bars; b++)
            {
                for (var i = 0; i < slots; i++)
                {
                    var beat = from + b * _bar + i * .5f;
                    if (beat >= to) continue;
                    var a = _music.Accent(_clock.SecondsAt(beat) + Preview.startOffset);
                    accents[b, i] = a;
                    avg[i] += a;
                    total += a;
                }
            }
            if (total < .05f * (to - from) * 2) return;
            var middle = 2;
            var end = slots - 1;
            float best = -1;
            for (var i = 2; i <= _bar; i++)
                for (var j = _bar + 1; j < slots; j++)
                {
                    if (j-i < 2 || avg[i]+avg[j] <= best) continue;
                    best = avg[i]+avg[j];
                    middle = i;
                    end = j;
                }
            var motif = new[] { 0, middle, end };
            Motifs.Add($"0박, {middle * .5f:0.#}박, {end * .5f:0.#}박");
            if (!_roles.TryGetValue(_boss, out var roles)) roles = _roles["Slime"];
            var demo = _settings.Demonstrate && bars > 1;
            var proposals = new List<Note>();
            for (var bar = 0; bar < bars; bar++)
            {
                var role = roles[bar == 0 ? 1 : bar];
                var baseBeat = from + _bar * bar;
                for (var k = 0; k < 3; k++)
                {
                    var action = role[k];
                    var beat = baseBeat + motif[k] * .5f;
                    if (action == '-' || !Includes(beat) || (_settings.Difficulty == 0 && k == 1 && role[0] != '-')) continue;
                    if (bar == 0 && demo)
                    {
                        AddEvent(new LevelEvent { TriggerBeat = beat, kind = CueKind.BossCue, text = "자동 시범",
                            preset = action == 'D' ? "Defend" : "Attack", value = .34f, durationBeats = .5f });
                        continue;
                    }
                    proposals.Add(Make(beat, action, bar));
                }
                if (bar == 0 && demo || _settings.Difficulty == 0) continue;
                var fill = _settings.Difficulty >= 2 && bar != bars-1 ||
                    (_boss == "MushBoom" && bar == 6 || _boss == "GuardianOfGrassland" && bar is 2 or 5 or 6);
                if (!fill) continue;
                var accent = middle + 1;
                for (var i = middle + 1; i < end; i++)
                    if (accents[bar, i] > accents[bar, accent]) accent = i;
                var extra = baseBeat + .5f * accent;
                if (Includes(extra)) proposals.Add(Make(extra, role[2] == '-' ? 'A' : role[2], bar));
            }
            proposals.Sort((a,b) => a.HitBeat.CompareTo(b.HitBeat));
            if (_settings.AllowHolds)
            {
                var at = from + _bar * (_boss == "GuardianOfGrassland" ? 6 : _boss == "MushBoom" ? 4 : 3);
                var tail = at + (_boss == "GuardianOfGrassland" ? _bar : middle * .5f);
                var head = proposals.Find(n => n.IsGuard && Mathf.Abs(n.HitBeat - at) < .001f);
                if (head != null && tail <= to && Includes(tail - .001f) &&
                    !Preview.events.Any(e => (e.Checkpoint || e.kind == CueKind.Tutorial) && e.TriggerBeat >= at && e.TriggerBeat <= tail) &&
                    !CrossesExcludedBar(at, tail) &&
                    !_kept.Any(t => t.Note.EndBeat >= at && t.Note.HitBeat <= tail))
                {
                    head.durationBeats = tail - at;
                    head.skin = Note.Weapon(Preview.bossId);
                    head.flight = Flight.Arc;
                    proposals.RemoveAll(n => n.HitBeat > at && n.HitBeat <= tail);
                }
            }
            foreach (var n in proposals) TryInsert(n);
        }

        // 화음은 한 번만, 아르페지오는 강세 몇 개만 남긴다. 낮은 음은 방어, 높은 음은 베기로 응답한다.
        private void InstrumentPhrase(float from, float to)
        {
            var instrument = _settings.Instrument;
            var melody = instrument.Notes.Where(n => n.Beat >= from && n.Beat < to)
                .GroupBy(n => Mathf.RoundToInt(n.Beat * 48))
                .Select(g => g.OrderByDescending(n => n.Velocity).ThenByDescending(n => n.Pitch).First()).ToArray();
            if (melody.Length == 0) return;
            var pitches = melody.Select(n => n.Pitch).OrderBy(n => n).ToArray();
            var median = pitches[pitches.Length / 2];
            var budget = Mathf.Max(1, Mathf.RoundToInt(_bar * (.45f + .27f * _settings.Difficulty)));
            var minGap = Mathf.Max(_settings.MinimumGap, _settings.Difficulty == 0 ? .4f : .22f);
            Motifs.Add(instrument.Name);
            for (var start = from; start < to; start += _bar)
            {
                var bar = Mathf.RoundToInt((start - from) / _bar);
                var ranked = melody.Where(s => s.Beat >= start && s.Beat < start + _bar && Includes(s.Beat))
                    .OrderByDescending(s =>
                    {
                        var downbeat = Mathf.Abs(s.Beat - start) < .025f ? .65f : 0;
                        var sound = _music.Accent(Preview.startOffset + _clock.SecondsAt(s.Beat));
                        return s.Velocity / 127f + Mathf.Min(2, s.Length) * .43f + downbeat + sound * .5f;
                    });
                var picks = new List<MidiGuide.Strike>();
                foreach (var strike in ranked)
                {
                    if (picks.Exists(n => Mathf.Abs(_clock.Duration(n.Beat, strike.Beat)) < minGap)) continue;
                    picks.Add(strike);
                    if (picks.Count >= budget) break;
                }
                foreach (var s in picks.OrderBy(s => s.Beat))
                {
                    var guard = s.Pitch < median;
                    var hold = _settings.AllowHolds && s.Length >= 1.25f;
                    if (_settings.Demonstrate && bar == 0 && to - from >= _bar * 2)
                    {
                        AddEvent(new LevelEvent { TriggerBeat = s.Beat, kind = CueKind.BossCue, text = "자동 시범",
                            preset = guard || hold ? "Defend" : "Attack", value = .35f, durationBeats = .5f });
                        continue;
                    }
                    var note = Make(s.Beat, guard || hold ? 'D' : 'A', bar);
                    if (hold)
                    {
                        var end = Mathf.Min(to, s.Beat + Mathf.Min(4, s.Length));
                        if (end - s.Beat >= 1 && Includes(end - .001f) && !CrossesExcludedBar(s.Beat, end) &&
                            !Preview.events.Any(e => (e.Checkpoint || e.kind == CueKind.Tutorial) &&
                                e.TriggerBeat >= s.Beat && e.TriggerBeat <= end))
                            note.durationBeats = end - s.Beat;
                    }
                    TryInsert(note);
                }
            }
        }

        private Note Make(float beat, char kind, int bar)
        {
            var guard = kind == 'D';
            var flight = guard ? Flight.Arc : Flight.Rush;
            if (bar is 3 or 6 && _settings.Difficulty > 0)
                flight = guard ? Flight.Bounce : Flight.StopAndDash;
            var note = new Note
            {
                HitBeat = beat, noteType = guard ? "Defend" : "Attack", flight = flight,
                height = _random.Next(85, 116) * .01f, size = bar == 7 ? 1.24f : 1
            };
            var milliseconds = guard ? _settings.GuardMilliseconds : _settings.CutMilliseconds;
            _clock.SetFlightTime(note, milliseconds / 1000f, .21f);
            return note;
        }

        // 먼저 원래의 박, 최소 간격과 화면 밀도를 확정한다. 속공은 그 안의 베기만 바꾼다.
        // 선택 범위에서 네 마디마다 한 번이라면 넷째 마디의 마지막 여유 있는 베기를 쓴다.
        private void ChooseDarts()
        {
            var interval = _settings.DartEveryBars;
            if (interval == 0) return;
            _kept.Sort((a, b) => a.HitSeconds.CompareTo(b.HitSeconds));
            var lastBar = -1;
            for (var i = _kept.Count - 1; i >= 0; i--)
            {
                var hit = _kept[i];
                var note = hit.Note;
                if (note.IsGuard || note.IsHold || !Added.Contains(note.id)) continue;
                var bar = Mathf.FloorToInt((note.HitBeat - Start + .0001f) / _bar);
                if (bar == lastBar || (bar + 1) % interval != 0) continue;
                if (i > 0 && hit.HitSeconds - _kept[i - 1].EndSeconds < .28f) continue;
                if (i + 1 < _kept.Count && _kept[i + 1].HitSeconds - hit.EndSeconds < .23f) continue;

                var lead = _clock.BeatsBefore(note.HitBeat, BeatClock.DartSeconds);
                var prepare = SpellPreset.Preparation(_clock, note.HitBeat, lead);
                var earlier = note.HitBeat - lead - prepare;
                if (earlier < hit.StartBeat)
                {
                    // 두 박 앞서 무기를 당겨도 동시에 보이는 탄 수는 사용자가 정한 범위를 지킨다.
                    _edges.Clear();
                    foreach (var other in _kept)
                    {
                        var start = Mathf.Max(earlier, other.StartBeat);
                        var end = Mathf.Min(hit.StartBeat, other.Note.EndBeat);
                        if (end <= start) continue;
                        _edges.Add((start, 1));
                        _edges.Add((end, -1));
                    }
                    if (!FitsOnScreen(1)) continue;
                }
                note.flight = Flight.Dart;
                note.leadBeats = lead;
                note.windupBeats = prepare;
                _kept[i] = new Target(note, _clock, Preview, _legacyTravel);
                lastBar = bar;
                Darts++;
            }
        }

        // 판정이나 소리의 박을 바꾸지 않고, 새로 만든 짧은 구절만 한 번에 소환한다.
        private void ArrangeSpells()
        {
            var spells = SpellPreset.ForBoss(Preview.bossId);
            if (spells.Count == 0 || _settings.MaximumVisible < 2) return;
            var chart = new BeatChart(Preview, _legacyTravel);
            var hits = chart.Hits;
            var gathered = new Dictionary<Target, float>();
            var cooldown = float.NegativeInfinity;
            bool CanUse(Target t) => Added.Contains(t.Note.id) && !t.Note.IsHold &&
                t.Note.mechanic == Mechanic.Normal && string.IsNullOrEmpty(t.Note.groupId);
            for (var i = 0; i + 1 < hits.Length; i++)
            {
                var first = hits[i];
                if (!CanUse(first) || first.Note.HitBeat < cooldown) continue;
                var spell = BossSpell.None;
                var count = 0;
                foreach (var candidate in spells)
                {
                    var length = SpellPreset.HitCount(candidate);
                    if (length > _settings.MaximumVisible || !SpellPreset.Matches(candidate, hits, i)) continue;
                    var valid = true;
                    for (var j = 1; j < length; j++)
                    {
                        var t = hits[i + j];
                        if (!CanUse(t) || t.ReleaseBeat < hits[i + j - 1].ReleaseBeat + .125f ||
                            t.ReleaseBeat - first.ReleaseBeat > 6) { valid = false; break; }
                    }
                    if (!valid) continue;
                    spell = candidate;
                    count = length;
                    break;
                }
                if (count == 0) continue;
                var split = SpellPreset.Fragments(spell) != 0;
                var last = hits[i + count - 1];
                if (CrossesExcludedBar(first.Note.HitBeat, last.Note.HitBeat) ||
                    Preview.events.Any(e => (e.Checkpoint || e.kind == CueKind.Tutorial) &&
                        first.Note.HitBeat < e.TriggerBeat && e.TriggerBeat <= last.Note.HitBeat)) continue;
                var bar = Mathf.FloorToInt((last.Note.HitBeat - Start + .0001f) / _bar);
                var nextBar = Start + (bar + 1) * _bar;
                var bundle = split ? SpellPreset.Create(spell, _clock, first.Note.HitBeat) : null;
                var seed = bundle?.notes[0];
                var preparation = Mathf.Max(first.Note.windupBeats, SpellPreset.Preparation(_clock,
                    first.Note.HitBeat, first.Lead));
                var start = first.ReleaseBeat - preparation;
                if (split)
                {
                    seed.HitBeat += first.Note.HitBeat;
                    start = seed.HitBeat - seed.leadBeats - seed.windupBeats;
                    if (!Includes(seed.HitBeat) || CrossesExcludedBar(seed.HitBeat, first.Note.HitBeat) ||
                        i > 0 && seed.HitBeat < hits[i - 1].Note.EndBeat + .25f) continue;
                }
                // 한 번에 모여도 최대 노출을 넘지 않아야 한다. 기존 분열탄과 장식도 센다.
                _edges.Clear();
                foreach (var t in chart.Launches)
                {
                    if (t.StartBeat >= last.Note.HitBeat) break;
                    if (t.Note.EndBeat <= start) continue;
                    var inCast = t.Note.Required && t.Note.HitBeat >= first.Note.HitBeat &&
                        t.Note.HitBeat <= last.Note.HitBeat;
                    var at = inCast ? seed?.HitBeat ?? start :
                        gathered.TryGetValue(t, out var earlier) ? earlier : t.StartBeat;
                    _edges.Add((Mathf.Max(at, start), 1));
                    _edges.Add((Mathf.Min(t.Note.EndBeat, last.Note.HitBeat), -1));
                }
                if (split)
                {
                    _edges.Add((start, 1));
                    _edges.Add((seed.HitBeat, -1));
                }
                if (!FitsOnScreen(0)) continue;
                var id = seed?.groupId ?? Guid.NewGuid().ToString("N");
                if (split)
                {
                    Preview.pattern.Add(seed);
                    Added.Add(seed.id);
                    var sound = bundle.cues[0];
                    sound.TriggerBeat = seed.HitBeat;
                    AddEvent(sound);
                }
                else first.Note.windupBeats = preparation;
                for (var j = i; j < i + count; j++)
                {
                    var n = hits[j].Note;
                    gathered[hits[j]] = start;
                    n.groupId = id;
                    n.spell = spell;
                    if (split)
                    {
                        n.mechanic = Mechanic.Fragment;
                        n.leadBeats = n.HitBeat - seed.HitBeat;
                        n.windupBeats = 0;
                    }
                }
                Casts++;
                cooldown = nextBar + (_settings.Difficulty > 1 ? 0 : _bar);
                i += count - 1;
            }
        }

        private bool FitsOnScreen(int visible)
        {
            // 같은 박에서 사라지는 탄을 먼저 뺀다.
            _edges.Sort();
            foreach (var edge in _edges)
            {
                visible += edge.change;
                if (visible > _settings.MaximumVisible) return false;
            }
            return true;
        }

        private void TryInsert(Note note)
        {
            if (!note.IsHold) note.spell = SpellPreset.Basic(Preview.bossId);
            if (note.IsHold) _clock.SetFlightTime(note, _settings.HoldMilliseconds / 1000f, .25f);
            var target = new Target(note, _clock, Preview, _legacyTravel);
            var a = target.HitSeconds;
            var b = target.EndSeconds;
            if (note.IsHold && b - a < .16f)
            {
                Omitted++;
                return;
            }
            var gap = Mathf.Max(.008f, _settings.MinimumGap);
            _edges.Clear();
            foreach (var other in _kept)
            {
                if (a < other.EndSeconds + gap - .0001f && b > other.HitSeconds - gap + .0001f)
                {
                    Omitted++;
                    return;
                }
                // 출발한 뒤에 다른 탄이 겹치기도 한다. 준비부터 끝박 직전까지 전체 구간을 확인한다.
                var start = Mathf.Max(other.StartBeat, target.StartBeat);
                var end = Mathf.Min(other.Note.EndBeat, note.EndBeat);
                if (start >= end) continue;
                _edges.Add((start, 1));
                _edges.Add((end, -1));
            }
            if (!FitsOnScreen(1))
            {
                Omitted++;
                return;
            }
            _kept.Add(target);
            Preview.pattern.Add(note);
            Added.Add(note.id);
            Inputs++;
            if (note.IsHold) Holds++;
            if (!note.IsHold || !_settings.Direction) return;
            AddEvent(new LevelEvent { kind = CueKind.CameraZoom, TriggerBeat = note.HitBeat - .5f,
                durationBeats = note.durationBeats + 1, value = .1f, easing = Transition.Pulse, ownerId = note.id });
            AddEvent(new LevelEvent { kind = CueKind.Burst, TriggerBeat = note.EndBeat,
                durationBeats = .6f, value = 12, preset = "Player", ownerId = note.id, condition = CueCondition.Hit });
        }

        private void AddEvent(LevelEvent e)
        {
            if (!Includes(e.TriggerBeat) || _document.IsLocked(e.Track) ||
                Preview.events.Any(other => other.kind == e.kind && Mathf.Abs(other.TriggerBeat - e.TriggerBeat) < .01f)) return;
            Preview.events.Add(e);
            Added.Add(e.id);
        }
    }
}
