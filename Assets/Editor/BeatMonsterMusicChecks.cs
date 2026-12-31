using System;
using System.IO;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

// 실제 Addressables 주소, Unity에서 디코딩한 PCM, MIDI와 에디터 생성기를 한 경로로 검사한다.
public static class BeatMonsterMusicChecks
{
    [MenuItem("Tools/BeatMonster/내장곡 분석 검사")]
    public static void Run()
    {
        var songs = StageCatalog.Read().SelectMany(world => world.stages)
            .Select(stage => stage.ReadLevel()).OrderBy(level => level.formatVersion)
            .GroupBy(level => level.musicPath).Select(group => group.First()).ToArray();
        var audio = SongPaths();
        var count = 0;
        try
        {
            // 예전 채보의 분석 결과를 별도 대조군으로 둔다. 선곡 목록에서는 제공하지 않는다.
            var original = Level.Parse(Resources.Load<TextAsset>("Stage1-2").text);
            foreach (var song in songs.Append(original))
            {
                if (!Application.isBatchMode && EditorUtility.DisplayCancelableProgressBar(
                        "내장곡 분석 검사", song.musicName, count / (float)songs.Length))
                {
                    Debug.Log($"[BeatMonster] 분석 중단   {count}/{songs.Length}");
                    return;
                }
                if (!audio.TryGetValue(song.musicPath, out var path)) throw new FileNotFoundException(song.musicPath);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                var result = Analyze(clip);
                var first = new float[clip.frequency / 2 * clip.channels];
                if (!clip.GetData(first, 0)) throw new InvalidDataException(song.musicName);
                var onset = Array.FindIndex(first, sample => Math.Abs(sample) > .03f) / (double)(clip.frequency * clip.channels);
                Debug.Log($"[BeatMonster] PCM {song.musicName} 시작 {onset:F4}초 보정 {song.startOffset:F4}초 길이 {clip.length:F3}초");
                var candidates = string.Join(", ", result.Candidates.Select(c => c.Bpm.ToString("0.00")));
                if (result.Candidates.All(c => Math.Abs(c.Bpm - song.defaultBpm) > .05f))
                    throw new InvalidDataException($"{song.musicName}의 BPM을 확인하세요.   {candidates}");

                // 원본 채보는 역할별 비행으로 전환한 사본에서 비교한다.
                song.formatVersion = Level.CurrentFormat;
                // 정식 전투의 잠긴 기술 묶음은 지우지 않는다. 빈 악보에서 각 곡의 생성 자체를 검증한다.
                var input = song.Copy();
                if (song != original)
                {
                    input.pattern.Clear();
                    input.events.RemoveAll(e => e.kind != CueKind.Tempo);
                }
                var document = new ChartDocument(input);
                var start = song.musicPath switch
                {
                    "$Stage_1_1" => 32,
                    "$Stage_1_2" => 64,
                    "$Stage_1_3" => 128,
                    _ => 0
                };
                var end = start + song.beatsPerMeasure * 8;
                var options = new DraftOptions();
                if (song.musicPath.StartsWith("$Hydro", StringComparison.Ordinal))
                {
                    var guide = MidiGuide.ForSong(Resources.Load<TextAsset>("ScoreMaps/" + song.musicPath.Substring(1)).bytes,
                        song.musicPath);
                    if (guide.Changes || guide.Meter != song.beatsPerMeasure || Math.Abs(guide.Bpm - song.defaultBpm) > .02f)
                        throw new InvalidDataException(song.musicName + "의 MIDI 박자와 템포를 확인하세요.");
                    var active = guide.FindMelody(start, end);
                    if (active < 0 || guide.FindMelody(song.endBeat - 16, song.endBeat) < 0)
                        throw new InvalidDataException(song.musicName + "의 도입부와 마지막 네 마디를 확인하세요.");
                    options.Instrument = guide.Parts[active];
                }
                var draft = new PatternDraft(document, result, start, end, options);
                var blocking = ChartReview.Inspect(new BeatChart(draft.Preview), clip.length).Where(issue => issue.Blocking).ToArray();
                if (blocking.Length > 0 || draft.Inputs == 0 || document.Dirty)
                    throw new InvalidDataException(song.musicName + "   " + string.Join(", ", blocking.Select(b => b.Message)));
                if (song == original && (draft.Inputs != 17 || !draft.Preview.pattern.Any(n => n.IsHold && n.HitBeat == 80 && n.EndBeat == 81.5f)))
                    throw new InvalidDataException("1-2의 80박 맞대기와 17타 예제를 확인하세요.");
                options.DartEveryBars = 0;
                var steady = new PatternDraft(document, result, start, end, options);
                var sameRhythm = steady.Preview.pattern.Select(n => (n.HitBeat, n.EndBeat, n.noteType))
                    .SequenceEqual(draft.Preview.pattern.Select(n => (n.HitBeat, n.EndBeat, n.noteType)));
                if (steady.Darts != 0 || !sameRhythm || document.Dirty)
                    throw new InvalidDataException(song.musicName + "의 속공 설정과 판정 박을 확인하세요.");
                if (song == original && (!draft.Preview.pattern.Any(n => n.HitBeat == 93.5f && n.flight == Flight.Dart)
                    || draft.Preview.pattern.Any(n => n.HitBeat == 79.5f && n.flight == Flight.Dart)))
                    throw new InvalidDataException("긴 방어 앞은 비우고 마지막 베기만 속공으로 둡니다.");
                var source = options.Instrument?.Name ?? "음원";
                Debug.Log($"[BeatMonster] {song.musicName}   {candidates} BPM   {start}~{end}박   {source}   추가 {draft.Inputs}타   유지 {draft.Holds}회   속공 {draft.Darts}타");
                if (song != original) count++;
            }
        }
        finally
        {
            if (!Application.isBatchMode) EditorUtility.ClearProgressBar();
        }
        Debug.Log($"[BeatMonster] PASS   {count} songs");
    }

    private static System.Collections.Generic.Dictionary<string, string> SongPaths()
    {
        var groups = AddressableAssetSettingsDefaultObject.Settings.groups;
        return groups.Where(g => g != null).SelectMany(g => g.entries)
            .Where(e => e.address.StartsWith("Music/", StringComparison.Ordinal))
            .ToDictionary(e => "$" + e.address.Substring(6), e => e.AssetPath);
    }

    // 음원은 한 번에 하나만 푼다. 제작자가 미리 불러 둔 곡은 검사 뒤에도 유지한다.
    [MenuItem("Tools/BeatMonster/추가곡 자동 채보 검사")]
    public static async void RunExtra()
    {
        if (_checkingExtra) return;
        _checkingExtra = true;
        var count = 0;
        var exit = 1;
        try
        {
            var paths = SongPaths();
            var songs = StageMusic.Browse().Where(song => song.stage == null).ToArray();
            if (songs.Length == 0) throw new InvalidDataException("추가곡이 없습니다.");
            foreach (var song in songs)
            {
                if (!Application.isBatchMode && EditorUtility.DisplayCancelableProgressBar(
                    "추가곡 자동 채보 검사", song.title, count / (float)songs.Length)) return;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[song.address]);
                if (!clip) throw new FileNotFoundException(song.address);
                var unload = clip.loadState == AudioDataLoadState.Unloaded;
                try
                {
                    if (unload) clip.LoadAudioData();
                    var timeout = EditorApplication.timeSinceStartup + 30;
                    while (clip.loadState == AudioDataLoadState.Loading && EditorApplication.timeSinceStartup < timeout)
                        await System.Threading.Tasks.Task.Delay(15);
                    if (clip.loadState != AudioDataLoadState.Loaded) throw new InvalidDataException(song.title);
                    CheckDraft(song, clip);
                    count++;
                }
                finally
                {
                    if (unload && clip) clip.UnloadAudioData();
                }
            }
            Debug.Log($"[BeatMonster] PASS   추가곡 {count}곡 자동 채보");
            exit = 0;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            _checkingExtra = false;
            if (Application.isBatchMode) EditorApplication.Exit(exit);
            else EditorUtility.ClearProgressBar();
        }
    }

    private static bool _checkingExtra;

    private static void CheckDraft(StageMusic.Song song, AudioClip clip)
    {
        var input = Level.Empty();
        song.ApplyTo(input);
        input.CheckData();
        var analysis = Analyze(clip);
        if (Math.Abs(analysis.Length - song.seconds) > .05f || analysis.Candidates.Count == 0)
            throw new InvalidDataException(song.title + "의 길이나 박자 후보를 확인하세요.");
        var document = new ChartDocument(input);
        var bars = Mathf.FloorToInt((clip.length - song.offset) * song.bpm / (60 * song.meter));
        var last = bars * song.meter;
        var end = Math.Min(last, song.meter * 8);
        MidiGuide guide = null;
        if (song.score)
        {
            var bytes = Resources.Load<TextAsset>("ScoreMaps/" + song.address.Substring(1)).bytes;
            guide = MidiGuide.ForSong(bytes, song.address);
        }

        PatternDraft Inspect(int to, DraftOptions settings)
        {
            var sample = new PatternDraft(document, analysis, 0, to, settings);
            var errors = ChartReview.Inspect(new BeatChart(sample.Preview), clip.length).Where(i => i.Blocking).ToList();
            if (sample.Inputs == 0 || document.Dirty || errors.Count > 0)
                throw new InvalidDataException($"{song.title} 0~{to}박   " + string.Join(", ", errors.Select(i => i.Message)));
            return sample;
        }

        // 악보를 제공하는 곡도 음원 강세만으로 초안을 만들 수 있어야 한다.
        var full = Inspect(last, new DraftOptions());
        var scoreInputs = 0;
        var options = new DraftOptions();
        if (guide != null)
        {
            var part = guide.FindMelody(0, last);
            if (part < 0) throw new InvalidDataException(song.title + "의 악보에서 멜로디를 찾지 못했습니다.");
            scoreInputs = Inspect(last, new DraftOptions { Instrument = guide.Parts[part] }).Inputs;
            part = guide.FindMelody(0, end);
            if (part >= 0) options.Instrument = guide.Parts[part];
        }
        var draft = Inspect(end, options);
        Debug.Log($"[BeatMonster] 전곡 초안 {song.address} {bars}마디 음원 {full.Inputs}타 악보 {scoreInputs}타");
        var candidates = string.Join(", ", analysis.Candidates.Select(c => c.Bpm.ToString("0.###")));
        Debug.Log($"[BeatMonster] {song.address}   {song.bpm} BPM   {candidates}   {draft.Inputs}타   " +
                  $"버티기 {draft.Holds}회   속공 {draft.Darts}타   {options.Instrument?.Name ?? "음원"}");
    }

    private static MusicAnalysis Analyze(AudioClip clip)
    {
        if (!clip || clip.loadType != AudioClipLoadType.DecompressOnLoad)
            throw new InvalidDataException("음원의 Decompress On Load 설정을 확인하세요.");
        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        var detector = new MusicAnalysis.Detector(clip.frequency);
        var step = clip.frequency * 4;
        var frames = new float[step * clip.channels];
        for (var offset = 0; offset < clip.samples; offset += step)
        {
            if (clip.samples - offset < step) frames = new float[(clip.samples - offset) * clip.channels];
            if (!clip.GetData(frames, offset)) throw new InvalidDataException(clip.name + " PCM 읽기 실패");
            detector.Push(frames, clip.channels);
        }
        return detector.Complete();
    }
}
