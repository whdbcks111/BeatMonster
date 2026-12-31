using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using SFB;
using System.Threading;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private CancellationTokenSource _scan;
        private MidiGuide _scoreGuide;
        private (float bpm, float origin)? _originalGrid;
        private int _part = -1;

        private void ScoreForSong()
        {
            _scoreGuide = null;
            _originalGrid = null;
            _options.Instrument = null;
            _part = -1;
            if (StageMusic.TryExtra(Data.musicPath, out var song))
            {
                _originalGrid = (song.bpm, song.offset);
                if (song.score)
                {
                    var score = Resources.Load<TextAsset>("ScoreMaps/" + song.address.Substring(1));
                    if (score) _scoreGuide = MidiGuide.ForSong(score.bytes, song.address);
                }
                return;
            }
            if (!Data.musicPath.StartsWith("$Hydro", StringComparison.Ordinal)) return;
            var asset = Resources.Load<TextAsset>("ScoreMaps/" + Data.musicPath.Substring(1));
            if (asset) _scoreGuide = MidiGuide.ForSong(asset.bytes, Data.musicPath);
            // 편집자가 옮긴 첫 박과 별개로 내장곡의 원래 위치를 비교할 수 있게 한다.
            foreach (var world in StageCatalog.Read())
            foreach (var stage in world.stages)
            {
                var chart = stage.levelData;
                if (chart.musicPath != Data.musicPath) continue;
                _originalGrid = (chart.defaultBpm, chart.startOffset);
                return;
            }
        }

        private void ReadScore() => Browse("악보 선택", new ExtensionFilter("MIDI", "mid", "midi"), OpenScore);

        private void OpenScore(string path)
        {
            var file = new FileInfo(path);
            if (file.Length > 4 * 1024 * 1024) throw new InvalidDataException("4MB 이하의 MIDI를 여세요.");
            _scoreGuide = new MidiGuide(File.ReadAllBytes(file.FullName));
            _analysisPage = AnalysisPage.Score;
            _part = _doc.RangeEnd > _doc.RangeStart ? _scoreGuide.FindMelody(_doc.RangeStart, _doc.RangeEnd) : _scoreGuide.FindMelody();
            _rebuild = true;
        }

        private void ScoreFields()
        {
            if (_scoreGuide == null)
            {
                ActionButton(_fields, "MIDI 악보와 비교", ReadScore);
                return;
            }
            Section("MIDI 기준");
            if (_scoreGuide.Changes)
            {
                Help(_fields, "곡 중간에 빠르기나 박자가 바뀝니다. 바뀌는 지점을 확인하세요.");
                ActionButton(_fields, "다른 악보", ReadScore);
                return;
            }
            var m = _scoreGuide;
            var row = Row(_fields);
            ActionButton(row, $"{m.Bpm:0.###} BPM    {m.Meter}/4 적용", () =>
            {
                _candidateTempo = m.Bpm;
                ApplyTempo(m.Meter);
            });
            ActionButton(row, "다른 악보", ReadScore);
            ActionButton(_fields, "이 구간에 맞는 악기 찾기", () =>
            {
                var index = m.FindMelody(_doc.RangeStart, _doc.RangeEnd);
                if (index < 0)
                {
                    Toast("이 구간에는 음표가 없습니다. 음원 강세를 선택하거나 구간을 옮기세요.");
                    return;
                }
                _part = index;
                _rebuild = true;
            }).name = "FindActivePart";
            var options = new[] { "음원 강세" }.Concat(m.Parts.Select(part => $"{part.Name}   ({part.Notes.Count})")).ToArray();
            Pick("초안 기준", options, _part + 1, i => _part = i - 1);
            Help(_fields, "악기를 고르면 그 파트의 원래 음표 위치를 따릅니다. 낮은 음은 방어, 긴 음은 버티기로 제안합니다.");
        }
        private MusicAnalysis _analysis;
        private string _analysisMessage;
        private Label _progress;
        private PatternDraft _draft;
        private readonly DraftOptions _options = new();
        private static readonly int[] DartIntervals = { 0, 8, 4, 2, 1 };
        private static readonly string[] DartChoices = { "넣지 않음", "8마디마다", "4마디마다", "2마디마다", "매 마디" };
        private readonly HashSet<int> _excludedBars = new();
        private readonly List<double> _taps = new();
        private float _candidateTempo, _candidateOrigin, _beforeDraft;
        private bool _keepTime;
        private bool _wasAuto, _wasFailure;

        private void CancelAnalysis()
        {
            _scan?.Cancel();
            _scan?.Dispose();
            _scan = null;
        }

        private void BeginAnalysis()
        {
            CancelAnalysis();
            if (!_game.MusicClip) return;
            _scan = new CancellationTokenSource();
            _analysisMessage = "음원 분석 중";
            _rebuild = true;
            Analyze(_game.MusicClip, _scan.Token).Forget();
        }

        private async UniTask Analyze(AudioClip clip, CancellationToken token)
        {
            try
            {
                var data = await MusicAnalysis.Analyze(clip, progress =>
                {
                    if (token.IsCancellationRequested) return;
                    _analysisMessage = $"파형과 강세 분석   {progress * 100:0}%";
                    if (_progress?.panel != null) _progress.text = _analysisMessage;
                    if (RhythmOnly) InvalidateTimeline();
                }, token);
                if (!this || token.IsCancellationRequested || _game.MusicClip != clip) return;
                _analysis = data;
                _analysisMessage = data.Candidates.Count > 0 ?
                    $"{data.Length:0.0}초 구간에서 BPM 후보 {data.Candidates.Count}개를 찾았습니다." :
                    "박자를 찾지 못했습니다. 박자 두드리기를 누르거나 BPM을 입력하세요.";
                InvalidateTimeline();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested) _analysisMessage = "분석 중단   " + ex.Message;
            }
            finally
            {
                if (!token.IsCancellationRequested && this)
                {
                    if (RhythmOnly) InvalidateTimeline();
                    _scan?.Dispose();
                    _scan = null;
                    if (_tab == Tab.Analysis) _rebuild = true;
                }
            }
        }

        private void RangeFields()
        {
            Section("작업 구간");
            Number("시작 박", _doc.RangeStart, f =>
            {
                _doc.SetRangeEdge(true, f);
                ApplyRange();
            }, -1024, 10000000).SetEnabled(_draft == null);
            Number("끝 박", _doc.RangeEnd, f =>
            {
                _doc.SetRangeEdge(false, f);
                ApplyRange();
            }, 0, 10000000).SetEnabled(_draft == null);
            var row = Row(_fields);
            ActionButton(row, "여기부터 8마디", () =>
            {
                _doc.RangeStart = Mathf.Max(0, Mathf.Floor(Cursor / Data.beatsPerMeasure) * Data.beatsPerMeasure);
                _doc.RangeEnd = _doc.RangeStart + 8 * Data.beatsPerMeasure;
                ApplyRange();
                FrameRange();
            }).SetEnabled(_draft == null);
            ActionButton(row, "범위 보기", FrameRange);
        }

        private void FrameRange()
        {
            _doc.Zoom = Mathf.Clamp((_timeline.contentRect.width - Gutter - 20) / (_doc.RangeEnd - _doc.RangeStart + 1), 6, 540);
            _doc.LeftBeat = _doc.RangeStart - .5f;
            InvalidateTimeline();
        }

        private enum AnalysisPage { Tempo, Draft, Score }
        private AnalysisPage _analysisPage;

        private void OpenAnalysisPage(AnalysisPage page)
        {
            _analysisPage = page;
            _restartInspector = _rebuild = true;
            _ui.Reveal(_fields, y: 3);
        }

        private void AnalysisFields()
        {
            if (!_game.MusicClip)
            {
                Help(_fields, "곡을 골라 박자와 강세를 확인하세요.");
                ActionButton(_fields, "내장곡 선택", SongPicker, "main", Tool.Music).name = "ChooseMusic";
                ActionButton(_fields, "내장 맵 열기", Examples);
                ActionButton(_fields, "음원 열기", OpenMusic);
                return;
            }
            if (_draft != null)
            {
                Help(_fields, "초안 비교", "title");
                var old = Data.pattern.Count(n => n.Required && _draft.Includes(n.HitBeat));
                var current = _draft.Preview.pattern.Count(n => n.Required && _draft.Includes(n.HitBeat));
                Help(_fields, $"{_draft.Start:0.##}~{_draft.End:0.##}박은 원본 {old}타, 초안 {current}타입니다.");
                Help(_fields, $"새로 넣은 {_draft.Inputs}타 중 속공 {_draft.Darts}타, 버티기 {_draft.Holds}회");
                if (_options.UseBossSpells)
                    Help(_fields, _draft.Casts > 0 ? $"묶음 공격 {_draft.Casts}회" :
                        "공격 패턴과 박자나 입력 순서가 맞지 않아 각각의 탄으로 두었습니다.");
                DraftFlightFields();
                Help(_fields, "회색은 원본입니다. 새 노트에는 밑줄이 있고 속공에는 짧은 선 두 개가 붙습니다. 원래대로 둘 마디는 선택을 해제하세요.");
                if (_draft.Motifs.Count > 0) Help(_fields, $"반복할 리듬\n{string.Join("\n", _draft.Motifs.Take(4))}");
                if (_draft.Omitted > 0) Help(_fields, $"노트 간격과 한 화면의 탄 수를 맞추기 위해 {_draft.Omitted}타를 뺐습니다.");
                var count = Mathf.CeilToInt((_doc.RangeEnd - _doc.RangeStart) / Data.beatsPerMeasure);
                for (var i = 0; i < count; i += 4)
                {
                    var row = Row(_fields);
                    for (var j = i; j < Mathf.Min(count,i+4); j++)
                    {
                        var bar = j;
                        ActionButton(row, $"{_doc.RangeStart + bar * Data.beatsPerMeasure:0.#}박",
                            () => ToggleBar(bar), _excludedBars.Contains(bar) ? null : "chosen");
                    }
                }
                ActionButton(_fields, "선택 범위 보기", FrameRange);
                ActionButton(_fields, "충돌과 경고 확인", Review);
                return;
            }
            var pages = Row(_fields);
            pages.AddToClassList("subtabs");
            void Page(string label, AnalysisPage page, Tool icon) =>
                ActionButton(pages, label, () => OpenAnalysisPage(page), _analysisPage == page ? "chosen" : null, icon).name = "Analysis" + page;
            Page("박자 찾기", AnalysisPage.Tempo, Tool.Tempo);
            Page("자동 탄막", AnalysisPage.Draft, Tool.Pattern);
            Page("MIDI 악보", AnalysisPage.Score, Tool.Midi);
            _progress = Help(_fields, _analysisMessage ?? "분석 준비");
            if (_scan != null) ActionButton(_fields, "분석 취소", () =>
            {
                CancelAnalysis();
                _analysisMessage = "분석을 취소했습니다.";
                _rebuild = true;
            });
            else if (_analysis == null) ActionButton(_fields, "다시 분석", BeginAnalysis);
            if (_analysisPage == AnalysisPage.Draft) { GenerationFields(); return; }
            if (_analysisPage == AnalysisPage.Score)
            {
                ScoreFields();
                RangeFields();
                ActionButton(_fields, "자동 탄막으로 이동", () => OpenAnalysisPage(AnalysisPage.Draft));
                return;
            }
            void OfferTempo(string caption, float bpm, float origin, Tool icon, string name)
            {
                var row = Row(_fields);
                ActionButton(row, $"{caption}{bpm:0.###} BPM    첫 박 {origin:0.####}초", () =>
                {
                    _candidateTempo = bpm;
                    _candidateOrigin = origin;
                    ListenTempo();
                    _rebuild = true;
                }, icon: icon).name = name;
                if (Mathf.Abs(bpm - _candidateTempo) < .001f && Mathf.Abs(origin - _candidateOrigin) < .0001f)
                    row.AddToClassList("tempo-picked");
            }

            if (_originalGrid is { } grid)
                OfferTempo("원곡 기준    ", grid.bpm, grid.origin, _scoreGuide == null ? Tool.Tempo : Tool.Midi, "OriginalGrid");
            Section("음원에서 찾은 박자");
            if (_analysis != null)
            {
                // 북소리가 반으로 잡혀도 악보와 맞는 후보를 먼저 보여 준다. 분석 결과와 사용자가 고른 박은 그대로 둔다.
                bool Matches(TempoCandidate tempo) => _scoreGuide != null && !_scoreGuide.Changes &&
                    Mathf.Abs(tempo.Bpm - _scoreGuide.Bpm) <= .05f;
                var index = 0;
                foreach (var candidate in _analysis.Candidates.OrderByDescending(Matches))
                {
                    var fromScore = Matches(candidate);
                    // 위상은 한 박 안의 상대 위치다. 화면에는 박자음을 틀 때 쓸 실제 음원 위치를 표시한다.
                    var origin = candidate.Phase + Mathf.Round((Data.startOffset - candidate.Phase) * candidate.Bpm / 60) *
                        60 / candidate.Bpm;
                    OfferTempo("", candidate.Bpm, origin, fromScore ? Tool.Midi : Tool.Tempo, "TempoCandidate" + index++);
                }
            }
            if (_analysis != null) Help(_fields, "먼저 들어 보세요. 적용할 때만 채보가 바뀝니다.");
            var actions = Row(_fields);
            ActionButton(actions, "절반", () => SetCandidate(_candidateTempo * .5f));
            ActionButton(actions, "두 배", () => SetCandidate(_candidateTempo * 2));
            ActionButton(actions, "박자 두드리기", TapTempo);
            Number("후보 BPM", _candidateTempo, SetCandidate, 1, 1000);
            Number("첫 박 (초)", _candidateOrigin, v => { _candidateOrigin = v; _rebuild = true; }, -36000, 36000);
            var compare = Row(_fields);
            ActionButton(compare, "여기를 첫 박으로", () =>
            {
                _candidateOrigin = Data.startOffset + _game.currentPlayTime;
                _rebuild = true;
            });
            ActionButton(compare, "박자음 듣기", ListenTempo, icon: Tool.Click);
            Check("노트와 연출의 재생 시각 유지", _keepTime, v => _keepTime = v);
            ActionButton(_fields, "BPM과 첫 박 적용", () => ApplyTempo(), "main", Tool.Accept);
        }

        private void GenerationFields()
        {
            RangeFields();
            var source = _scoreGuide != null && !_scoreGuide.Changes && _part >= 0 ? _scoreGuide.Parts[_part].Name : "음원 강세";
            ActionButton(_fields, "리듬 기준    " + source, () => OpenAnalysisPage(AnalysisPage.Score)).name = "ChangeSource";
            Pick("밀도", new[] { "입문", "기본", "변주" }, _options.Difficulty, i => _options.Difficulty = i);
            var notes = Row(_fields);
            Check("버티기 포함", _options.AllowHolds, v => _options.AllowHolds = v, notes);
            Check("빈 곳만 채우기", _options.FillOnly, v => _options.FillOnly = v, notes);
            var effects = Row(_fields);
            Check("보스 시범", _options.Demonstrate, v => _options.Demonstrate = v, effects);
            Check("카메라와 파편", _options.Direction, v => _options.Direction = v, effects);
            var spell = SpellPreset.Signature(Data.bossId);
            if (spell != BossSpell.None)
            {
                Check("보스의 추천 공격 넣기", _options.UseBossSpells, v => _options.UseBossSpells = v);
                Help(_fields, "박 간격과 베기, 방어 순서가 일치하는 구간만 추천 공격으로 묶습니다.");
            }
            ActionButton(_fields, "선택 범위의 초안 만들기", MakeDraft, "main", Tool.Pattern).SetEnabled(_analysis != null);
            Fold("속도와 간격", () =>
            {
                DraftFlightFields();
                Number("최소 간격 ms", _options.MinimumGap * 1000, v => _options.MinimumGap = v / 1000, 50, 1000);
                Number("한 화면의 탄 수", _options.MaximumVisible, v => _options.MaximumVisible = Mathf.RoundToInt(v), 1, 16);
                Number("생성 번호", _options.Seed, v => _options.Seed = Mathf.RoundToInt(v), 0, 1000000);
            });
            Help(_fields, "초안을 들어 보고 바꿀 마디를 고르세요.");
        }

        private void DraftFlightFields()
        {
            Number("베기 도착 시간 (ms)", _options.CutMilliseconds,
                v => ChangeDraftFlight(Mathf.RoundToInt(v), _options.DartEveryBars), 600, 1800).name = "DraftCutTime";
            Pick("속공 간격", DartChoices, Array.IndexOf(DartIntervals, _options.DartEveryBars),
                i => ChangeDraftFlight(_options.CutMilliseconds, DartIntervals[i]));
            Help(_fields, $"방어 {_options.GuardMilliseconds}ms, 버티기 {_options.HoldMilliseconds}ms. " +
                (_options.DartEveryBars == 0 ? "속공을 넣지 않습니다." : "속공은 앞뒤에 여유가 있는 베기 한 타를 410ms로 바꿉니다."));
        }

        private void ChangeDraftFlight(int milliseconds, int bars)
        {
            var oldTime = _options.CutMilliseconds;
            var oldBars = _options.DartEveryBars;
            if (milliseconds == oldTime && bars == oldBars) return;
            _options.CutMilliseconds = milliseconds;
            _options.DartEveryBars = bars;
            _rebuild = true;
            if (_draft == null) return;
            try
            {
                UpdateDraft(_excludedBars);
            }
            catch
            {
                _options.CutMilliseconds = oldTime;
                _options.DartEveryBars = oldBars;
                throw;
            }
        }

        private void SetCandidate(float value)
        {
            _candidateTempo = Mathf.Clamp(value, 1, 1000);
            _rebuild = true;
        }

        private void TapTempo()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (_taps.Count > 0 && now - _taps.Last() > 2) _taps.Clear();
            _taps.Add(now);
            if (_taps.Count > 9) _taps.RemoveAt(0);
            if (_taps.Count < 3) { Warn("박에 맞춰 세 번 이상 누르세요."); return; }
            var gaps = _taps.Skip(1).Select((t,i) => t - _taps[i]).OrderBy(gap => gap).ToArray();
            SetCandidate((float)Math.Round(60 / gaps[gaps.Length / 2], 2));
        }

        private void ListenTempo()
        {
            _game.ClickBpm = _candidateTempo;
            _game.GridClick = false;
            _game.ClickOrigin = _candidateOrigin - Data.startOffset;
            if (!_game.isPlaying) TogglePlay();
            RefreshMenu();
        }

        private void ApplyTempo(int meter = 0)
        {
            if (_keepTime && (_doc.LockNotes || _doc.LockedTracks != 0 || Data.pattern.Any(n => n.locked) || Data.events.Any(e => e.locked)))
                throw new InvalidOperationException("파일 시간을 고정하면 잠긴 박도 바뀝니다. 먼저 잠금을 풀어 주세요.");
            var next = Data.Copy();
            if (meter > 0) next.beatsPerMeasure = meter;
            var previous = new BeatClock(Data);
            ChartReview.FitGrid(next, _candidateTempo, _candidateOrigin, _keepTime);
            var target = new BeatClock(next);
            var at = _keepTime ? target.BeatAt(previous.SecondsAt(Cursor) + Data.startOffset - next.startOffset) : Cursor;
            _game.ClickBpm = 0;
            Command(() => _doc.Commit("박자 기준 변경", Cursor, next, new HashSet<string>(_doc.Selection), at));
        }

        private void MakeDraft()
        {
            if (_scoreGuide != null && !_scoreGuide.Changes && _part >= 0 &&
                (Mathf.Abs(Data.defaultBpm - _scoreGuide.Bpm) > .02f || _scoreGuide.Meter != Data.beatsPerMeasure))
                throw new InvalidOperationException("악보의 BPM과 박자를 먼저 적용하세요.");
            _options.Instrument = _scoreGuide != null && !_scoreGuide.Changes && _part >= 0 ? _scoreGuide.Parts[_part] : null;
            if (_options.Instrument is { } part && !part.Notes.Any(n => n.Beat >= _doc.RangeStart && n.Beat < _doc.RangeEnd))
                throw new InvalidOperationException($"{part.Name} 파트는 여기서 쉽니다. 다른 악기나 음원 강세를 선택하세요.");
            var draft = new PatternDraft(_doc, _analysis, _doc.RangeStart, _doc.RangeEnd, _options,
                legacyTravelUnits: _game.Chart.LegacyTravelUnits);
            _beforeDraft = Cursor;
            _wasAuto = _game.player.autoPlay;
            _wasFailure = _game.PreviewFailure;
            _game.PreviewFailure = false;
            _game.Practice = null;
            _game.player.autoPlay = true;
            _excludedBars.Clear();
            _draft = draft;
            _previewOriginal = true;
            _game.ClickBpm = 0;
            FrameRange();
            ListenDraft();
        }

        private void ListenDraft()
        {
            if (_draft == null) return;
            _previewOriginal = !_previewOriginal;
            _game.Preview(_previewOriginal ? Data : _draft.Preview, _draft.Start - _countIn);
            _game.Loop = true;
            _game.LoopStart = _draft.Start;
            _game.LoopEnd = _draft.End;
            _game.Play();
            Changed();
        }

        private void ToggleBar(int index)
        {
            var next = new HashSet<int>(_excludedBars);
            if (!next.Add(index)) next.Remove(index);
            UpdateDraft(next);
            _excludedBars.Clear();
            _excludedBars.UnionWith(next);
        }

        private void UpdateDraft(HashSet<int> excluded)
        {
            var result = new PatternDraft(_doc, _analysis, _doc.RangeStart, _doc.RangeEnd, _options, excluded,
                _game.Chart.LegacyTravelUnits);
            var resume = _game.isPlaying;
            _game.Preview(result.Preview, Cursor);
            _draft = result;
            _previewOriginal = false;
            if (resume) _game.Play();
            Changed();
        }

        private void AcceptDraft()
        {
            if (_draft == null) return;
            var issues = ChartReview.Inspect(new BeatChart(_draft.Preview), _game.MusicClip.length);
            if (issues.Any(i => i.Blocking))
            {
                Warn("초안의 입력 충돌을 먼저 확인하세요.");
                return;
            }
            _doc.Commit("자동 탄막 적용", _beforeDraft, _draft.Preview, _draft.Added, _draft.Start);
            CloseDraft(_draft.Start);
            FrameRange();
            Toast("초안을 적용했습니다. Ctrl + Z로 한 번에 되돌릴 수 있습니다.");
        }

        private void RejectDraft() => CloseDraft(_beforeDraft);

        private void CloseDraft(float beat)
        {
            _game.player.autoPlay = _wasAuto;
            _game.PreviewFailure = _wasFailure;
            _game.Practice = _doc.Practice;
            _draft = null;
            _game.Preview(Data, beat);
            ApplyRange();
            Changed();
        }
    }
}
