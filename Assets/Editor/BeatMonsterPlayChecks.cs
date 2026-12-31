using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using _02.Scripts.Settings;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// 명시적으로 실행한 배치 프로세스에서만 씬을 연다. Play Mode 전환 시 도메인이 바뀌어도 제한 시간을 유지한다.
[InitializeOnLoad]
public static class BeatMonsterPlayChecks
{
    private const string Entry = nameof(BeatMonsterPlayChecks) + "." + nameof(Run);
    private const string Deadline = Entry + ".Deadline";
    private static bool _running;
    private static int _errors;

    static BeatMonsterPlayChecks()
    {
        if (!Requested()) return;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || _running || !Pending()) return;
            _running = true;
            TestEditor().Forget();
        };
        EditorApplication.update += Watchdog;
    }

    private static bool Requested() => Application.isBatchMode && Environment.GetCommandLineArgs().Contains(Entry);
    private static bool Pending() => SessionState.GetFloat(Deadline, 0) > 0;

    public static void Run()
    {
        if (!Requested() || Environment.GetCommandLineArgs().Contains("-quit") || EditorApplication.isPlaying)
            throw new InvalidOperationException("별도 Unity에서 -batchmode -executeMethod " + Entry + " 로 실행하세요. -quit은 생략하세요.");
        EditorSceneManager.OpenScene("Assets/01.Scenes/LevelEditor.unity");
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 180);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    private static void Watchdog()
    {
        if (!Pending() || EditorApplication.timeSinceStartup <= SessionState.GetFloat(Deadline, 0)) return;
        Debug.LogError("[BeatMonster] Play Mode 검사 시간 초과");
        Finish(2);
    }

    private static void Finish(int code)
    {
        SessionState.EraseFloat(Deadline);
        EditorApplication.update -= Watchdog;
        EditorApplication.Exit(code);
    }

    private static async UniTask Frames(int count = 4)
    {
        for (var i = 0; i < count; i++) await UniTask.NextFrame();
    }

    private static async UniTask<LevelManager> Loaded(bool editor)
    {
        await UniTask.WaitUntil(() => LevelManager.instance && LevelManager.instance.isLoaded &&
            LevelManager.instance.isLevelEditor == editor);
        await Frames();
        return LevelManager.instance;
    }

    private static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException("[BeatMonster] " + message);
    }

    private static Button Find(VisualElement root, string label) =>
        root.Query<Button>().ToList().FirstOrDefault(b => b.text == label || b.Q<Label>("ToolCaption")?.text == label);

    private static async UniTask Press(Button button)
    {
        Check(button != null && button.enabledInHierarchy && button.panel != null, "버튼을 확인하세요. " + button?.text);
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = button;
            button.SendEvent(submit);
        }
        await Frames();
    }

    private static VisualElement EditorRoot() =>
        Object.FindAnyObjectByType<LevelEditorGUI>().GetComponent<UIDocument>().rootVisualElement;

    private static async UniTask CheckSaveNames()
    {
        var root = EditorRoot();
        await Press(root.Q<Button>("SaveCopyButton"));
        var input = root.Q<TextField>("LocalPath");
        Check(input != null && root.Q<Button>("SystemPicker") != null, "사본 저장에 파일 선택 창 표시");
        var extension = System.IO.Path.GetExtension(input.value);
        Check(extension == ".bmstage" || extension == ".json", "저장 형식에 맞는 이름 제안");
        var name = "사본 " + Guid.NewGuid().ToString("N");
        var file = System.IO.Path.Combine(Application.temporaryCachePath, name + extension);
        try
        {
            System.IO.File.WriteAllText(file, "원본");
            input.value = System.IO.Path.Combine(Application.temporaryCachePath, name);
            await Press(root.Q<Button>("ConfirmPath"));
            Check(root.Q<Button>("OverwritePath") != null, "생략한 확장자를 붙인 뒤 덮어쓰기 확인");
            await Press(root.Q<Button>("RenamePath"));
            var next = root.Q<TextField>("LocalPath");
            Check(next != input && next.value == name + extension && System.IO.File.ReadAllText(file) == "원본",
                "이름을 다시 정할 때 기존 파일과 경로 유지");
            await Press(root.Q<Button>("ModalClose"));
            await Frames(5);
        }
        finally
        {
            if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
        }
        Debug.Log("[BeatMonster] 파일 목록, 시스템 창 버튼, 한글 경로와 덮어쓰기 취소 통과");
    }

    private static async UniTask CheckSheetImport(LevelManager manager)
    {
        var root = EditorRoot();
        await Press(root.Q<Button>("StageArtSelector"));
        await Press(root.Q<Button>("ArtLayers"));
        var before = manager.currentLevel.layers.Count;
        await Press(root.Q<Button>("AddLayer"));
        var path = root.Q<TextField>("LocalPath");
        Check(path != null && root.Q<Button>("AddPixelFx") == null, "그림과 시트 가져오기");
        Check(root.Q<Button>("SystemPicker")?.enabledInHierarchy == true && root.Q<ListView>("LocalFiles") != null,
            "목록에서 직접 열거나 시스템 창으로 선택");
        path.value = System.IO.Path.Combine(Application.dataPath, "Editor/SheetSamples/parry.json");
        await Press(root.Q<Button>("ConfirmPath"));
        await UniTask.WaitUntil(() => manager.currentLevel.layers.Count > before).Timeout(TimeSpan.FromSeconds(10));
        await Frames();
        var layer = manager.currentLevel.layers.Last();
        Check(manager.currentLevel.layers.Count == before + 1 && layer.playback == SheetPlayback.Once,
            "효과 추가");
        var start = manager.BeatToPlayTime(layer.startBeat);
        SpriteRenderer FindSheet() => manager.GetComponentsInChildren<SpriteRenderer>()
            .FirstOrDefault(r => r.enabled && r.sprite && r.sprite.texture.name == layer.name);
        manager.Seek(start + .125);
        await Frames();
        var drawn = FindSheet();
        Check(drawn && drawn.sprite.texture.filterMode == FilterMode.Point, "애니메이션의 첫 구간과 픽셀 보간");
        manager.Seek(start + 1.25);
        await Frames();
        Check(!FindSheet(), "끝난 효과 숨기기");
        manager.Seek(start + .125);
        await Frames();
        Check(FindSheet(), "역방향 탐색 후 복원");
        await Press(root.Q<Button>("Undo"));
        Check(manager.currentLevel.layers.Count == before && !FindSheet(), "효과 추가 취소");
        await Press(root.Q<Button>("Redo"));
        Check(manager.currentLevel.layers.Count == before + 1 && FindSheet(), "효과 추가 다시 실행");
        await Press(root.Q<Button>("Undo"));
        await Press(root.Q<Button>("LevelMenuSelector"));
        Debug.Log("[BeatMonster] 시트 불러오기, 표시 구간, 탐색과 편집 이력 통과");
    }

    private static async UniTask CheckSongLibrary(LevelManager manager, VisualElement root)
    {
        await manager.LoadLevel("$Chapters/StillWater");
        await Frames();
        var before = manager.currentLevel;
        var clip = manager.MusicClip;
        var beat = manager.currentBeat;
        var list = StageMusic.Browse().ToList();
        var example = list.First(s => s.IsBonus && s.score);
        var other = list.First(s => s.IsBonus && !s.score);
        var shared = await LevelFiles.LoadAudio(before);
        LevelFiles.Release(shared, true);
        Check(clip && clip.loadState == AudioDataLoadState.Loaded && clip.GetData(new float[256], 0),
            "미리 듣기를 닫아도 편집 중인 같은 곡은 계속 읽을 수 있음");
        var audio = Object.FindAnyObjectByType<LevelEditorGUI>();
        AudioSource[] Listening() => audio.GetComponents<AudioSource>().Where(a => a.clip && a.clip != manager.MusicClip).ToArray();

        await Press(root.Q<Button>("LevelMenuSelector"));
        var movement = root.Query<DropdownField>().ToList().Single(f => f.label == "이동 방식");
        Check(movement.value == "자리 지키기" && movement.choices.Count == 4, "나루터의 이동 방식");
        movement.value = "추격";
        await Frames();
        Check(manager.currentLevel.Movement == BattleMovement.Pursuit && manager.currentLevel.chase, "편집기에서 추격 선택");
        await Press(root.Q<Button>("Undo"));
        Check(manager.currentLevel.Movement == BattleMovement.Stand && !manager.currentLevel.chase, "자리 지키기로 되돌리기");
        await Press(root.Q<Button>("Redo"));
        Check(manager.currentLevel.Movement == BattleMovement.Pursuit, "다시 추격 적용");
        await Press(root.Q<Button>("Undo"));
        before = manager.currentLevel;
        await Press(root.Q<Button>("ChooseMusic"));
        var query = root.Q<TextField>("SongSearch");
        var rows = root.Q<ListView>("SongChoices");
        var group = root.Q<DropdownField>("SongGroup");
        var order = root.Q<DropdownField>("SongOrder");
        Check(rows.itemsSource.Count == list.Count, "추가곡과 기본 스테이지 곡을 함께 표시");
        var top = root.Q("Song_" + list[0].address.Substring(1));
        var artist = top.Q<Label>(className: "song-detail").worldBound;
        Check(artist.height > 0 && artist.yMax <= top.worldBound.yMax + 1, "첫 줄 안에 작곡가 이름 표시");
        var second = root.Q("Song_" + list[1].address.Substring(1));
        await Press(top.Q<Button>("HearSong"));
        await Press(second.Q<Button>("HearSong"));
        await UniTask.WaitUntil(() => Listening().Any(a => a.isPlaying && a.clip.name.Contains(list[1].title)))
            .Timeout(TimeSpan.FromSeconds(10));
        Check(Listening().Length == 1 && manager.MusicClip == clip, "빠르게 바꾸면 마지막으로 고른 곡만 재생");
        group.index = 2;
        Check(rows.itemsSource.Count == list.Count(s => s.stage != null), "기본 스테이지로 좁히기");
        Check(Listening().Length == 0, "분류를 바꾸면 미리 듣기 중단");
        group.value = example.style;
        Check(rows.itemsSource.Count == list.Count(s => s.style == example.style), "분위기로 곡 고르기");
        group.index = 0;
        query.value = "CC0 MIDI";
        Check(rows.itemsSource.Count == list.Count(s => s.score), "악보가 있는 내장곡 찾기");
        group.value = "이전 곡";
        Check(rows.itemsSource.Count == list.Count(s => s.stage == null && !s.IsBonus && s.score), "예전 전투곡 모아 보기");
        group.index = 1;
        Check(rows.itemsSource.Count == list.Count(s => s.IsBonus && s.score), "악보가 있는 추가곡만 찾기");
        query.value = "";
        Check(rows.itemsSource.Count == list.Count(s => s.IsBonus), "추가곡에는 이전 곡과 기본 맵을 제외");
        order.index = 1;
        var first = (StageMusic.Song)rows.itemsSource[0];
        Check(first.bpm == list.Where(s => s.IsBonus).Max(s => s.bpm), "빠른 순 정렬");
        var precise = list.First(s => s.IsBonus && Mathf.Abs(s.bpm * 100 - Mathf.Round(s.bpm * 100)) > .1f);
        query.value = precise.bpm.ToString("0.###");
        Check(rows.itemsSource.Cast<StageMusic.Song>().Any(s => s.address == precise.address), "소수 셋째 자리까지 BPM 검색");
        query.value = "음악없음0000";
        await Frames();
        Check(rows.itemsSource.Count == 0 && root.Q("SongEmpty").resolvedStyle.display == DisplayStyle.Flex,
            "음악 검색 결과가 비었을 때 안내");
        order.index = 0;
        query.value = other.title;
        await Frames();
        var row = root.Q("Song_" + other.address.Substring(1));
        Check(row != null && !row.Q<Button>("HearSong").iconImage.Equals(default(Background)), "추가곡의 미리 듣기 아이콘");
        await Press(row.Q<Button>("HearSong"));
        await UniTask.WaitUntil(() => Listening().Any(source => source.clip.name.Contains(other.artist)))
            .Timeout(TimeSpan.FromSeconds(8));
        Check(Listening().Length == 1 && manager.MusicClip == clip && before == manager.currentLevel &&
            Mathf.Abs(beat - manager.currentBeat) < .001f, "다른 곡을 들어도 원래 곡과 편집 위치 보존");
        var heard = Listening().Single().clip;
        await Press(row.Q<Button>("HearSong"));
        Check(Listening().Length == 0, "같은 미리 듣기 버튼으로 정지");
        Check(!heard || heard.loadState == AudioDataLoadState.Unloaded, "미리 듣기를 닫은 곡의 재생 데이터 해제");
        await Press(row.Q<Button>("HearSong"));
        await Press(root.Q<Button>("ModalClose"));
        await Frames();
        Check(Listening().Length == 0 && !manager.isPlaying, "닫은 뒤에 미리 듣기가 시작되지 않음");

        await Press(root.Q<Button>("ChooseMusic"));
        query = root.Q<TextField>("SongSearch");
        query.value = example.artist + " " + example.title + " MIDI";
        await Frames();
        row = root.Q("Song_" + example.address.Substring(1));
        await Press(row.Q<Button>("UseSong"));
        await UniTask.WaitUntil(() => manager.currentLevel.musicPath == example.address).Timeout(TimeSpan.FromSeconds(12));
        await Frames();
        var applied = manager.currentLevel;
        Check(applied.defaultBpm == example.bpm && applied.beatsPerMeasure == example.meter &&
            applied.startOffset == example.offset && applied.musicName == example.title && applied.authorName == example.artist &&
            before.pattern.Select(n => (n.id, n.HitBeat)).SequenceEqual(applied.pattern.Select(n => (n.id, n.HitBeat))) &&
            before.events.Select(e => e.appearBeat).SequenceEqual(applied.events.Select(e => e.appearBeat)),
            "곡 교체 후 곡 정보와 박자만 변경");
        await Press(root.Q<Button>("Undo"));
        await UniTask.WaitUntil(() => manager.currentLevel.musicPath == before.musicPath).Timeout(TimeSpan.FromSeconds(12));
        await Frames();
        Check(manager.currentLevel.defaultBpm == before.defaultBpm && manager.currentLevel.startOffset == before.startOffset,
            "곡 교체 취소와 박자 복원");
        await Press(root.Q<Button>("Redo"));
        await UniTask.WaitUntil(() => manager.currentLevel.musicPath == example.address).Timeout(TimeSpan.FromSeconds(12));
        await Frames();
        await Press(root.Q<Button>("AnalysisSelector"));
        await Press(root.Q<Button>("AnalysisTempo"));
        Check(root.Q<Button>("OriginalGrid") != null, "추가곡의 원래 박자 듣기");
        await manager.LoadLevel("$Chapters/StillWater");
        await Frames();
        Debug.Log($"[BeatMonster] 내장곡 {list.Count}개 검색과 정렬, 미리 듣기, 곡 교체와 되돌리기 통과");
    }

    private static async UniTask CheckCustomArt(LevelManager manager)
    {
        var root = EditorRoot();
        var original = manager.currentLevel;
        async UniTask Tap(string name) => await Press(root.Q<Button>(name));
        async UniTask Import(string file, string name)
        {
            var path = root.Q<TextField>("LocalPath");
            Check(path != null, "그림 파일 입력");
            path.value = System.IO.Path.Combine(Application.dataPath, "Editor/SheetSamples", file);
            await Tap("ConfirmPath");
            await UniTask.WaitUntil(() => root.Q<TextField>("ClipName") != null).Timeout(TimeSpan.FromSeconds(10));
            await Frames();
            root.Q<TextField>("ClipName").value = name;
        }
        bool Visible(string name) => manager.GetComponentsInChildren<SpriteRenderer>()
            .Any(r => r.enabled && r.sprite && r.sprite.texture.name == name);

        await Tap("NewBoss");
        await Tap("ImportClip");
        await Import("leaf-storm.json", "나뭇잎 소용돌이");
        await Tap("SaveClip");
        var idle = manager.currentLevel.customBoss?.idle;
        Check(idle != null && Visible("나뭇잎 소용돌이") && manager.BossName == "나뭇잎 소용돌이",
            "새 보스는 대기만 지정해도 표시");
        await Tap("AddGuard");
        await Tap("NewNote");
        await Import("shield-block.png", "바람막이");
        root.Q<TextField>("ClipColumns").value = "5";
        root.Q<TextField>("ClipRows").value = "7";
        root.Q<TextField>("ClipFrames").value = "34";
        await Tap("ClipTrail");
        await Tap("ImportParticle");
        await Tap("ModalClose");
        Check(root.Q("FlightPreview") != null, "파일 고르기 취소 후 파티클 설정 복귀");
        await Tap("ImportParticle");
        await Import("hit-spark.json", "흩날리는 별");
        await Tap("SaveClip");
        root.Q<TextField>("TrailCount").value = "8";
        await Tap("SaveClip");
        var note = manager.currentLevel.pattern.Last();
        var sheet = manager.currentLevel.layers.Single(l => l.id == note.artId);
        Check(sheet.frames == 34 && sheet.trail == ProjectileTrail.Picture && sheet.particleCount == 8,
            "새 노트의 칸과 파티클 편집");
        manager.SeekBeat(note.HitBeat - .8f);
        await Frames();
        Check(Visible("바람막이") && Visible("흩날리는 별"), "노트와 입자를 함께 표시");
        await Tap("AddEventButton");
        await Tap("CueTabBoss");
        await Tap("CueBossAnimation");
        await Tap("ChooseClip-" + idle);
        var cue = manager.currentLevel.events.Last();
        Check(cue.kind == CueKind.BossAnimation && cue.ownerId == note.id && cue.layerId == idle,
            "보스 동작을 선택한 노트에 연결");
        await Tap("EventOwner");
        await Tap("StoreAttack");
        root.Q<TextField>("AttackName").value = "잎새 방패";
        await Tap("SaveBossAttack");
        var bossMove = manager.currentLevel.customBoss.attacks.Single();
        Check(bossMove.notes.Single().artId == sheet.id && bossMove.cues.Any(e => e.layerId == idle),
            "이 보스의 공격에 시트와 연결 동작 저장");
        await Tap("Deselect");
        manager.SeekBeat(31);
        await Tap("MyAttack0");
        Check(root.Q("SampleDesk").resolvedStyle.display == DisplayStyle.Flex && root.Q<Label>("SampleTitle").text == "잎새 방패",
            "내 보스의 공격 미리 보기");
        await Tap("SampleApply");
        var added = manager.currentLevel.pattern.Last();
        Check(added.id != note.id && added.HitBeat == 31 && added.artId == sheet.id &&
            manager.currentLevel.events.Any(e => e.ownerId == added.id && e.layerId == idle),
            "보스 공격 다시 넣기와 동작 연결");
        await Tap("Undo");
        manager.SeekBeat(note.HitBeat - .8f);
        await Tap("RhythmView");
        Check(manager.Mix.RhythmOnly && root.Q("GameView").resolvedStyle.display == DisplayStyle.None &&
            !manager.GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled), "채보만 보기에서 전투 렌더링 중지");
        await Tap("RhythmView");
        Check(!manager.Mix.RhythmOnly && Visible("나뭇잎 소용돌이"), "채보에서 전투로 복귀");
        for (var i = 0; i < 10 && manager.currentLevel != original; i++) await Tap("Undo");
        await Tap("LevelMenuSelector");
        Check(manager.currentLevel == original && !Visible("나뭇잎 소용돌이"), "새 보스와 노트 생성 취소");
        Debug.Log("[BeatMonster] 사용자 노트와 파티클, 보스 동작, 채보만 보기와 복귀 통과");
    }

    private static async UniTask CheckNoteExample(LevelManager manager)
    {
        var root = EditorRoot();
        async UniTask Tap(string id) => await Press(root.Q<Button>(id));
        await Tap("ExamplesButton");
        await Tap("NoteExample");
        await UniTask.WaitUntil(() => manager.isLoaded && manager.currentLevel.loadedPath == LevelFiles.ArtExample)
            .Timeout(TimeSpan.FromSeconds(20));
        await Frames(8);
        var before = manager.currentLevel;
        var guard = before.customBoss.guard;
        Check(Mathf.Abs(manager.currentBeat - 5.35f) < .01f && root.Q<Button>("EditMyNote") != null,
            "예제에서 보스 기본 방어 그림을 바로 편집");
        await Tap("ForkMyNote");
        var movie = root.Q<Image>(className: "sheet-picture").image;
        await Tap("ClipTrail");
        await Tap("ClipGrid");
        Check(root.Q<Image>(className: "sheet-picture").image == movie, "탭 전환 중 같은 텍스처 사용");
        await Tap("ClipTrail");
        root.Q<TextField>("TrailCount").value = "3";
        await Tap("SaveClip");
        var after = manager.currentLevel;
        var a = after.ArtFor(after.pattern.First(n => n.HitBeat == 6));
        var b = after.ArtFor(after.pattern.First(n => n.HitBeat == 7));
        Check(a != b && b == guard && after.layers.Single(l => l.id == a).particleCount == 3 &&
            after.layers.Single(l => l.id == b).particleCount == 10, "사본의 입자 수는 선택한 한 발에만 적용");
        for (var i = 0; i < 3 && manager.currentLevel != before; i++) await Tap("Undo");
        Check(manager.currentLevel == before, "사본을 만든 뒤 실행 취소");
        // 배경 레이어가 없어도 외부에서 바꾼 그림을 채보 탭과 무대 탭에서 다시 읽어야 한다.
        var imagePath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.temporaryCachePath,
            $"Note-{Guid.NewGuid():N}.png"));
        try
        {
            var seed = before.layers.Single(l => l.id == before.customBoss.attack).Picture;
            var other = before.layers.Single(l => l.id == before.customBoss.idle).Picture;
            System.IO.File.WriteAllBytes(imagePath, seed);
            await Tap("MyNotes");
            await Tap("ImportClip");
            root.Q<TextField>("LocalPath").value = imagePath;
            await Tap("ConfirmPath");
            await UniTask.WaitUntil(() => root.Q<TextField>("ClipName") != null).Timeout(TimeSpan.FromSeconds(10));
            await Tap("SaveClip");
            var fromDisk = manager.currentLevel.layers.Single(l => l.linkedPng == imagePath);
            Check(root.Q<Button>("ReloadPng") != null && fromDisk.Picture.SequenceEqual(seed), "노트 PNG 연결");
            System.IO.File.WriteAllBytes(imagePath, other);
            await Tap("ReloadPng");
            await UniTask.WaitUntil(() => manager.currentLevel.layers.Single(l => l.id == fromDisk.id)
                .Picture.SequenceEqual(other)).Timeout(TimeSpan.FromSeconds(10));
            await Tap("StageArtSelector");
            await Tap("ArtLayers");
            Check(root.Q<Button>("ReloadPng") != null, "배경 레이어가 없는 맵에서도 새로고침");
            for (var i = 0; i < 4 && manager.currentLevel != before; i++) await Tap("Undo");
            Check(manager.currentLevel == before, "바뀐 그림과 연결을 실행 취소");
        }
        finally { if (System.IO.File.Exists(imagePath)) System.IO.File.Delete(imagePath); }
        Debug.Log("[BeatMonster] 내장 노트 예제와 사본 편집, 외부 PNG 새로고침 통과");
    }

    private static async UniTask CheckArtEditor(LevelManager manager)
    {
        var root = EditorRoot();
        await Press(root.Q<Button>("StageArtSelector"));
        await Press(root.Q<Button>("StageExample"));
        await UniTask.WaitUntil(() => manager.isLoaded && manager.currentLevel.loadedPath == LevelFiles.StageExample);
        await Frames(8);
        Check(root.Q<Button>("ArtLayers") != null && Mathf.Abs(manager.currentBeat - 39) < .01f,
            "예제 무대 39박");
        var layer = manager.currentLevel.layers.First(l => l.id == "moon");
        var before = layer.Picture;
        var original = manager.currentLevel;
        Button LayerFlag(int index) => (Button)root.Q<Button>("Layer_moon").parent[index];
        for (var index = 1; index <= 2; index++)
        {
            var flag = LayerFlag(index);
            var pictureBefore = flag.Q<Image>(className: "tool-image").uv;
            var labelBefore = flag.Q<Label>("ToolCaption").text;
            await Press(flag);
            var changed = LayerFlag(index);
            Check(changed.Q<Image>(className: "tool-image").uv != pictureBefore &&
                changed.Q<Label>("ToolCaption").text != labelBefore, "레이어 표시와 잠금 변경 시 그림과 상태 문구 갱신");
            await Press(root.Q<Button>("Undo"));
            Check(manager.currentLevel == original && LayerFlag(index).Q<Image>(className: "tool-image").uv == pictureBefore,
                "레이어 상태 그림 되돌리기");
        }
        await Press(root.Q<Button>("TracePng"));
        var picture = root.Q<Image>("PaintPhoto");
        Check(picture != null && ((Texture2D)picture.image).GetPixel(256, 256).a == 0, "밑그림과 새 그림 분리");
        await Press(root.Q<Button>("PaintCancel"));
        Check(before == layer.Picture, "밑그림 취소");
        await Press(root.Q<Button>("ArtMotion"));
        var count = manager.currentLevel.events.Count;
        await Press(root.Q<Button>("AddMotion"));
        Check(manager.currentLevel.events.Count == count + 1 &&
            manager.currentLevel.events.Last().layerId == layer.id, "선택한 레이어에 움직임 추가");
        await Press(root.Q<Button>("Undo"));
        Check(manager.currentLevel.events.Count == count, "움직임 취소");
        await Press(root.Q<Button>("ArtScreen"));
        await Press(root.Q<Button>("Crt"));
        Check(manager.currentLevel.events.Count == count + 4, "화면 효과 묶음 추가");
        await Press(root.Q<Button>("Undo"));
        Check(manager.currentLevel.events.Count == count, "화면 효과 묶음 취소");
        await Press(root.Q<Button>("CompareFilters"));
        Check(!StageEffects.Evaluate(manager.Chart, 41, manager.Mix).Look.Active, "미리보기에서만 화면 효과 끄기");
        await Press(root.Q<Button>("LevelMenuSelector"));
        Check(StageEffects.Evaluate(manager.Chart, 41, manager.Mix).Look.Active, "무대 비교 종료");
        Debug.Log("[BeatMonster] 무대 예제와 밑그림, 움직임과 화면 효과 편집 통과");
    }

    // 같은 자리에 다른 크기의 PNG를 넣어도 경계와 픽셀 보간은 유지돼야 한다.
    private static async UniTask CheckTileReplacement(LevelManager manager, byte[] png)
    {
        SpriteRenderer[] Tiles(string name) => manager.GetComponentsInChildren<SpriteRenderer>()
            .Where(r => r.enabled && r.sprite && r.sprite.texture.name == name).ToArray();
        var original = manager.currentLevel;
        var ground = manager.Ground.texture;
        var tiles = Tiles(ground.name);
        Check(tiles.Length == 1, "반투명 바닥을 겹치지 않고 한 번만 그리기");
        var bounds = tiles[0].bounds;
        var preview = original.Copy();
        var layer = new StageLayer { slot = LayerSlot.Original, source = "Ground", name = "바닥 교체 검사" };
        layer.ReplacePicture(png, "test.png");
        preview.layers.Add(layer);
        var beat = manager.currentBeat;
        manager.Preview(preview, beat);
        await Frames();
        var changed = Tiles(layer.name);
        Check(changed.Length == 1 && changed[0].sprite.texture.filterMode == ground.filterMode,
            "외부 PNG로 교체한 바닥의 필터");
        Check((changed[0].bounds.center - bounds.center).sqrMagnitude < .000001f &&
            (changed[0].bounds.size - bounds.size).sqrMagnitude < .000001f, "바닥의 위치와 크기 유지");
        manager.Preview(original, beat);
        await Frames();
        Check(Tiles(ground.name).Length == 1 && Tiles(layer.name).Length == 0, "원본 바닥 복원");
    }

    // 2칸짜리 시트. 첫 칸의 반투명 먹선을 보존하고 밝은 옆 칸에서 테두리를 주워 오지 않아야 한다.
    private static void CheckCombatInk()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        const int size = 96;
        var sheet = new Texture2D(32, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var output = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
        var mat = new Material(Resources.Load<Shader>("BeatArt/CombatInk"));
        var previous = RenderTexture.active;
        try
        {
            for (var y = 0; y < 16; y++)
            for (var x = 0; x < 32; x++)
            {
                var pixel = x >= 16 ? Color.magenta : Color.clear;
                if (x >= 4 && x < 12 && y >= 4 && y < 12)
                    pixel = new Color32(17, 23, 44, (byte)(y >= 8 ? 255 : x == 4 ? 3 : x == 5 ? 110 : 255));
                sheet.SetPixel(x, y, pixel);
            }
            sheet.Apply();

            Color32[] Render(Vector4 frame, Vector4 edge)
            {
                mat.SetVector("_Frame", frame);
                mat.SetVector("_Edge", edge);
                RenderTexture.active = target;
                GL.Clear(false, true, Color.clear);
                Graphics.Blit(sheet, target, mat);
                RenderTexture.active = target;
                output.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                return output.GetPixels32();
            }

            for (var role = 1; role <= 3; role++)
            {
                // 같은 크기로 그린 원본과 비교한다. 외곽 여백은 단타 1.5배, 긴 탄 2배다.
                float pad = role >= 3 ? 2 : 1.5f;
                var reference = Render(new Vector4((1 - pad) / 4, (1 - pad) / 2, pad / 2, pad), Vector4.zero);
                int adjacent = size / 2 + (int)(size / (2 * pad));
                foreach (var glow in new[] { 0, 2 })
                {
                    mat.SetVector("_Detail", new Vector4(glow, 0, 1, 0));
                    mat.SetVector("_Accent", role == 3 ? new Vector4(1, 1, 0, 0) :
                        new Vector4(0, role == 1 && glow == 2 ? 1 : 0, 0, 0));
                    var colors = Render(new Vector4(0, 0, .5f, 1), new Vector4(role, 3, .055f, .055f));
                    int inside = 0, outside = 0, changed = 0, bleed = 0, rear = 0, peak = 0;
                    for (var i = 0; i < colors.Length; i++)
                    {
                        if (i % size >= adjacent)
                        {
                            if (colors[i].a > 0) bleed++;
                        }
                        else if (reference[i].a > 0)
                        {
                            if (!reference[i].Equals(colors[i])) changed++;
                            inside++;
                        }
                        else if (colors[i].a > (role < 3 ? 128 : 0))
                        {
                            outside++;
                            peak = Math.Max(peak, colors[i].a);
                            if (i % size >= size / 2) rear++;
                        }
                    }
                    Check(inside > 500 && outside > 50, $"원화와 외곽선을 함께 표시 {role}, {inside}, {outside}");
                    if (role == 3)
                    {
                        Check(peak >= 20 && peak < 244, $"긴 탄 바깥에 배경이 비침, 최대 불투명도 {peak}/255");
                        Check(rear == 0, "버티기 뒤쪽에 외곽선이 없음");
                        var frame = new Vector4(0, 0, .5f, 1);
                        var edge = new Vector4(role, 3, .055f, .055f);
                        mat.SetVector("_Accent", new Vector4(1, -1, 0, 0));
                        var turned = Render(frame, edge);
                        int front = 0;
                        for (var i = 0; i < turned.Length; i++)
                        {
                            if (reference[i].a > 0 || turned[i].a == 0) continue;
                            if (i % size < size / 2) throw new InvalidOperationException("회전한 버티기의 뒤쪽에 외곽선이 남습니다.");
                            front++;
                        }
                        Check(front > 50, "회전한 버티기의 외곽선은 검 쪽에만 표시");
                        mat.SetVector("_Accent", new Vector4(0, 1, 0, 0));
                        var held = Render(frame, edge);
                        for (var i = 0; i < held.Length; i++)
                            if (i % size < adjacent && !held[i].Equals(reference[i]))
                                throw new InvalidOperationException("물러난 뒤에도 긴 탄의 외곽선이 남습니다.");
                    }
                    Check(changed == 0 && bleed == 0, $"탄 {role}, 발광 {glow}에서 원화 변색 {changed}픽셀, 옆 칸 번짐 {bleed}픽셀");
                }
            }
            // 바위처럼 거의 투명한 픽셀이 여백에 남은 그림도 앞쪽 외곽선이 끊기지 않아야 한다.
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                sheet.SetPixel(x, y, new Color32(17, 23, 44, (byte)(y >= 8 ? 255 : 3)));
            sheet.Apply();
            var plain = Render(new Vector4(-.25f, -.5f, 1, 2), Vector4.zero);
            mat.SetVector("_Accent", new Vector4(1, 1, 0, 0));
            var outline = Render(new Vector4(0, 0, .5f, 1), new Vector4(3, 3, .115f, .115f));
            int PeakAt(int x, out int width)
            {
                int peak = 0;
                width = 0;
                for (int y = 38; y < 58; y++)
                {
                    int i = x + size * y;
                    if (plain[i].a > 20) continue;
                    if (outline[i].a > plain[i].a) width++;
                    peak = Math.Max(peak, outline[i].a);
                }
                return peak;
            }
            int tip = PeakAt(27, out int wide);
            int near = PeakAt(35, out _);
            int mid = PeakAt(40, out int narrow);
            int end = PeakAt(44, out _);
            int back = PeakAt(48, out _);
            Check(tip > 200 && tip > near && near > mid && mid > end && end > back && back == 3,
                $"버티기 앞쪽부터 가운데까지 불투명도 {tip}, {near}, {mid}, {end}, {back}");
            Check(wide > narrow && narrow > 0, $"버티기 외곽선이 뒤로 갈수록 가늘어짐 {wide}, {narrow}");
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                sheet.SetPixel(x, y, x >= 10 && x < 16 && y >= 4 && y < 12 ? Color.white : Color.clear);
            sheet.Apply();
            mat.SetVector("_HoldBox", new Vector4(.8125f, .5f, .375f, .5f));
            var padded = Render(new Vector4(0, 0, .5f, 1), new Vector4(3, 3, .07f, .07f));
            var paddedTip = padded[size * 48 + 52].a;
            var paddedTail = padded[size * 48 + 73].a;
            Check(paddedTip > 210 && paddedTail == 0, $"투명 여백이 큰 칸의 앞쪽 {paddedTip}, 뒤쪽 {paddedTail}");
            Debug.Log($"[BeatMonster] 베기, 방어, 버티기의 원화와 시트 경계, 버티기의 앞쪽 외곽선과 회전, 복귀 확인. 불투명도 {tip}, {near}, {mid}, {end}, {back}");
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(sheet);
            Object.Destroy(output);
            Object.Destroy(mat);
        }
    }

    // 재생선과 줄 이름을 기준으로 마우스를 옮겨 해상도와 배율이 달라도 표식 선택을 확인한다.
    private static Vector2 PlayheadPoint(VisualElement timeline, string title)
    {
        var label = timeline.Query<Label>().ToList().First(l => l.text == title && l.worldBound.width > 0);
        var point = new Vector2(timeline.Q("Playhead").worldBound.center.x, label.worldBound.center.y);
        Check(timeline.worldBound.Contains(point), title + "의 재생선 위치");
        return point;
    }

    private static async UniTask SelectGeneratedHold(LevelManager manager, VisualElement root)
    {
        await Press(root.Q<Button>("PropsMenuSelector"));
        var timeline = root.Q("Timeline");
        // 초안 전체가 선택된 상태에서 재생선을 연결선까지 이동한다.
        manager.SeekBeat(80.5f);
        manager.Play();
        await Frames();
        manager.Pause();
        manager.SeekBeat(80.5f);
        await Frames();
        var point = PlayheadPoint(timeline, "노트");
        using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = point, clickCount = 1 }))
        {
            down.target = timeline;
            timeline.SendEvent(down);
        }
        using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = point, clickCount = 1 }))
        {
            up.target = timeline;
            timeline.SendEvent(up);
        }
        await Frames();
        Check(root.Q<TextField>("ArrivalBeat")?.value == "80" && root.Q<TextField>("ReleaseBeat")?.value == "81.5",
            "여러 항목이 선택된 뒤 연결선을 누르면 긴 방어 하나만 편집");
    }

    private static async UniTask CheckMarkerPreview(LevelManager manager, VisualElement root)
    {
        var timeline = root.Q("Timeline");
        var preview = root.Q("MarkerPreview");
        var status = root.Q<Label>("Status");
        var expand = root.Q<Button>("Expand");
        var folded = !expand.ClassListContains("chosen");
        if (folded) await Press(expand);
        async UniTask Hover(string title)
        {
            var point = PlayheadPoint(timeline, title);
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = point }))
            {
                move.target = timeline;
                timeline.SendEvent(move);
            }
            await Frames(2);
        }

        var beat = manager.currentBeat;
        await Hover("효과음");
        Check(preview.worldBound.width > 0 && status.text.Contains("칼 뽑기"), "스피커에 올리면 효과음 이름 표시");
        manager.SeekBeat(80.5f);
        await Frames();
        await Hover("노트");
        Check(preview.worldBound.width > 0 && status.text.Contains("버티기") && status.text.Contains("80~81.5박"),
            "긴 방어의 연결선에서 시작 박과 끝박 확인");
        await Hover("파형");
        Check(preview.resolvedStyle.display == DisplayStyle.None, "파형으로 옮긴 뒤 그림 숨김");
        manager.SeekBeat(beat);
        if (folded) await Press(expand);
        Debug.Log("[BeatMonster] 효과음과 버티기 표식의 포인터 미리보기 통과");
    }

    private static async UniTask CheckSoundPreview(LevelManager manager)
    {
        var root = EditorRoot();
        manager.Pause();
        var count = manager.currentLevel.events.Count;
        async UniTask Tap(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            await Frames(2);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            await Frames();
        }
        await Tap(Key.S);
        Check(root.Q<TextField>("SoundSearch") != null, "S로 효과음 목록 열기");
        await Tap(Key.Escape);
        Check(!root.Q("SelectWindow").enabledInHierarchy && manager.currentLevel.events.Count == count,
            "검색창에서 Esc로 편집 없이 닫기");
        await Press(root.Q<Button>("AddSoundButton"));
        var query = root.Q<TextField>("SoundSearch");
        Check(query != null && root.Q<ListView>("SoundChoices").itemsSource.Count == 317, "전투, 조작과 8비트 효과음 목록");
        query.value = "북 가장자리";
        await Frames();
        Check(root.Q("Sound_RimTap") != null, "초소의 예고음을 검색");
        query.value = "없는 효과음 이름";
        await Frames();
        Check(root.Q<ListView>("SoundChoices").itemsSource.Count == 0 && root.Q("SoundEmpty").resolvedStyle.display != DisplayStyle.None,
            "검색 결과가 없을 때 안내");
        await Press(root.Q<Button>("ResetSounds"));
        Check(root.Q<ListView>("SoundChoices").itemsSource.Count == 317 && string.IsNullOrEmpty(query.value), "효과음 검색 초기화");
        query.value = "칼 뽑기";
        await Frames();
        var item = root.Q("Sound_sfx/sword-draw");
        await Press(item.Q<Button>("Hear"));
        Check(manager.currentLevel.events.Count == count, "목록에서 듣기는 편집 이력을 남기지 않음");
        await Press(item.Q<Button>("Choose"));
        var placed = manager.currentLevel.events.Last();
        Check(manager.currentLevel.events.Count == count + 1 && placed.preset == "sfx/sword-draw" &&
            placed.kind == CueKind.Sound && string.IsNullOrEmpty(placed.ownerId), "선택과 분리된 효과음 추가");
        await CheckMarkerPreview(manager, root);
        await Press(root.Q<Button>("Undo"));
        Check(manager.currentLevel.events.Count == count, "효과음 추가 취소");
        await Press(root.Q<Button>("Redo"));
        Check(manager.currentLevel.events.Last().preset == placed.preset, "효과음 추가 다시 실행");
        await Press(root.Q<Button>("ReplaceSound"));
        root.Q<TextField>("SoundSearch").value = "마무리 일격";
        await Frames();
        await Press(root.Q("Sound_Finisher").Q<Button>("Choose"));
        var changed = manager.currentLevel.events.Last();
        Check(changed.preset == "Finisher" && changed.id == placed.id && changed.TriggerBeat == placed.TriggerBeat &&
            Mathf.Approximately(changed.value, placed.value), "기존 효과음의 시각과 음량 보존");
        await Frames();
        root.Query<TextField>().ToList().First(o => o.label == "음높이").value = "1.25";
        await Frames();
        var sample = Resources.Load<AudioClip>("BeatFoley/Finisher");
        AudioSource[] Playing() => SoundManager.instance.GetComponents<AudioSource>()
            .Where(s => s.enabled && s.clip == sample).ToArray();
        var time = manager.currentPlayTime;
        var hits = manager.Session.HitCount;
        await Press(root.Q<Button>("HearSound"));
        await Press(root.Q<Button>("HearSound"));
        var heard = Playing();
        var muted = GameSettings.settings.Sound == 0 || manager.HitVolume <= 0;
        Check(sample && (muted ? heard.Length == 0 : heard.Length == 1 && Mathf.Approximately(heard[0].pitch, 1.25f)),
            "효과음 미리 듣기의 음소거, 중복과 음높이");
        Check(!manager.isPlaying && manager.currentPlayTime == time && manager.Session.HitCount == hits,
            "효과음 미리 듣기 중 시간과 판정 보존");
        // 방금 넣은 마무리 연출이 곧바로 다시 예약되지 않는 박에서 재생한다.
        manager.SeekBeat(76);
        await Press(root.Q<Button>("HearSound"));
        manager.Play();
        Check(Playing().Length == 0, "본 재생에서 미리 듣기 정지");
        manager.Pause();
        if (!muted) await CheckSoundLoop(manager);
        Debug.Log("[BeatMonster] 연출의 소리 미리 듣기 통과");
    }

    private static async UniTask CheckSoundLoop(LevelManager manager)
    {
        var original = manager.currentLevel;
        var saved = (manager.LoopStart, manager.LoopEnd, manager.Loop, manager.currentBeat);
        var test = original.Copy();
        test.events.Add(new LevelEvent { kind = CueKind.Sound, preset = "sfx/block", TriggerBeat = 77, value = .5f, secondary = 1 });
        test.events.Add(new LevelEvent { kind = CueKind.Sound, preset = "sfx/sword-clash", TriggerBeat = 80, value = .5f, secondary = 1 });
        var inside = Resources.Load<AudioClip>("BeatCues/block");
        var end = Resources.Load<AudioClip>("BeatCues/sword-clash");
        var sound = SoundManager.instance;
        try
        {
            manager.Preview(test, 76);
            manager.LoopStart = 76;
            manager.LoopEnd = 80;
            manager.Loop = true;
            manager.Play();
            var previous = manager.currentBeat;
            var passes = 0;
            var played = 0;
            var active = false;
            var deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (passes < 2 && Time.realtimeSinceStartupAsDouble < deadline)
            {
                await UniTask.NextFrame();
                var sources = sound.GetComponents<AudioSource>();
                var count = sources.Count(s => s.enabled && s.clip == inside);
                Check(count <= 1 && sources.All(s => !s.enabled || s.clip != end), "반복 구간 안팎 효과음 예약");
                if (manager.currentBeat < previous - 1)
                {
                    Check(played == 1, $"반복 {passes + 1}회차에서 구간 안의 소리 {played}회");
                    played = 0;
                    passes++;
                }
                if (count == 1 && !active) played++;
                active = count == 1;
                previous = manager.currentBeat;
            }
            manager.Pause();
            Check(passes == 2 && !sound.GetComponents<AudioSource>().Any(s => s.enabled && s.clip == inside),
                "두 번 반복 후 예약 취소");
            Debug.Log("[BeatMonster] 76~80박 반복 2회, 77박마다 1개, 80박 0개");
        }
        finally
        {
            manager.Pause();
            (manager.LoopStart, manager.LoopEnd, manager.Loop) = (saved.LoopStart, saved.LoopEnd, saved.Loop);
            manager.Preview(original, saved.currentBeat);
        }
    }

    private static void CountErrors(string message, string trace, LogType type)
    {
        if (type is LogType.Assert or LogType.Error or LogType.Exception) _errors++;
    }

    // 첫 두 지역에서 뺀 기술도 편집기에서는 여전히 쓸 수 있다. 연출과 음향 검사용 복사본에만 배치한다.
    private static Level SkillSample(Level source)
    {
        var level = source.Copy();
        void Hold(float beat, float length = 2)
        {
            var note = level.pattern.Single(n => n.HitBeat == beat && n.IsGuard);
            note.spell = BossSpell.None;
            note.flight = Flight.Arc;
            note.durationBeats = length;
            note.leadBeats = 2;
            note.windupBeats = 1;
        }
        void Cast(BossSpell spell, float beat)
        {
            var bundle = SpellPreset.Create(spell, new BeatClock(level), beat);
            foreach (var note in bundle.notes)
            {
                note.HitBeat += beat;
                if (note.Required) level.pattern.RemoveAll(n => n.HitBeat == note.HitBeat);
                level.pattern.Add(note);
            }
            foreach (var cue in bundle.cues)
            {
                cue.TriggerBeat += beat;
                level.events.Add(cue);
            }
        }
        switch (level.bossId)
        {
            case "Sparrow": Hold(21); break;
            case "SlimePrince": Hold(60); break;
            case "BriarTree": Hold(58); break;
            case "Toadstool":
                Hold(28);
                Hold(74);
                Hold(132);
                Hold(136, 4);
                Cast(BossSpell.SporePod, 48);
                Cast(BossSpell.SporePod, 64);
                break;
            case "SteamCrab": Cast(BossSpell.PincerSnap, 19.5f); break;
        }
        level.pattern.Sort((a, b) => a.HitBeat.CompareTo(b.HitBeat));
        return level;
    }

    private static async UniTask CheckDoubleCut(LevelManager manager)
    {
        int Visible(string image) => manager.GetComponentsInChildren<SpriteRenderer>()
            .Count(r => r.enabled && r.sprite && r.sprite.texture.name == image);
        var original = manager.currentLevel;
        var beat = manager.currentBeat;
        var auto = manager.player.autoPlay;
        var mine = SkillSample(await LevelFiles.Read("$Chapters/GearHeart"));
        try
        {
            manager.player.autoPlay = true;
            var armor = mine.pattern.First(n => n.mechanic == Mechanic.Armor);
            var core = mine.pattern.Single(n => n.mechanic == Mechanic.Break && n.groupId == armor.groupId);
            manager.Preview(mine, armor.HitBeat - .2f);
            await Frames();
            Check(Visible("Cog") == 1 && Visible("CogCore") == 0, "첫 타 전에는 톱니바퀴 한 개");
            manager.SeekBeat(Mathf.Lerp(armor.HitBeat, core.HitBeat, .5f));
            await Frames();
            Check(Visible("CogCore") == 1, "겉날을 벤 뒤에는 붉은 심 한 개");
            foreach (var spell in new[] { BossSpell.GearWind, BossSpell.PincerSnap })
            {
                var single = mine.pattern.First(n => n.spell == spell && !n.IsGuard);
                manager.SeekBeat(single.HitBeat - .2f);
                await Frames();
                var art = spell == BossSpell.PincerSnap ? "SteelPin" : "QuartzBurst";
                Check(Visible(art) > 0 && Visible("Cog") == 0 && Visible("CogCore") == 0,
                    "한 번 베는 광석과 고정 핀을 톱니바퀴와 구분 " + spell);
            }
            manager.player.autoPlay = false;
            manager.SeekBeat(armor.HitBeat - .08f);
            Check(manager.Session.Press(false, manager.BeatToPlayTime(armor.HitBeat - .16f)), "겉날을 일찍 베기");
            await Frames();
            Check(Visible("Cog") == 1 && Visible("CogCore") == 0, "일찍 눌러도 검에 닿기 전에는 겉날 유지");
            manager.SeekBeat(armor.HitBeat + .03f);
            manager.Session.Seek(armor.HitBeat, false);
            Check(manager.Session.Press(false, manager.BeatToPlayTime(armor.HitBeat - .16f)), "겉날의 입력 박 재현");
            await Frames();
            Check(Visible("CogCore") == 1, "검에 닿은 뒤에만 심이 나옴");
            manager.SeekBeat(Mathf.Lerp(armor.HitBeat, core.HitBeat, .5f));
            manager.Session.Seek(armor.HitBeat, false);
            manager.Session.Tick(manager.currentPlayTime, false, false);
            await Frames();
            Check(Visible("CogCore") == 1, "첫 타를 누르지 않아도 둘째 타가 보임");
            Check(manager.Session.Press(false, manager.BeatToPlayTime(core.HitBeat)) &&
                manager.Chart.TargetWithId(core.id).State == HitState.Hit, "놓친 첫 타와 둘째 타는 따로 판정");

            mine.pattern.Remove(core);
            manager.Preview(mine, armor.HitBeat - .2f);
            await Frames();
            Check(Visible("Cog") == 0, "두 번째 탄을 지우면 두 번 베기로 예고하지 않음");
            Debug.Log("[BeatMonster] 폐광의 광석, 고정 핀, 톱니바퀴와 붉은 심 구분 통과");
        }
        finally
        {
            manager.player.autoPlay = auto;
            manager.Preview(original, beat);
        }
    }

    private static async UniTask CheckSkillSprites(LevelManager game, Func<SpriteRenderer[]> active,
        Dictionary<Texture2D, string> roles)
    {
        var level = game.currentLevel;
        var boss = game.currentBoss;
        var samples = new List<(Note note, Texture2D art)>();
        foreach (var n in level.pattern)
        {
            if (n.IsHold || n.mechanic == Mechanic.Decoration) continue;
            var shot = game.TimelineImage(n, out var uv);
            Check(shot && uv.width > 0 && uv.height > 0, level.levelName + " 타임라인 원화 " + n.id);
            var plain = n.mechanic == Mechanic.Normal && n.spell is BossSpell.Bolt or BossSpell.None;
            var dart = plain && n.flight == Flight.Dart;
            if (!plain || dart)
                Check(shot != boss.CutSprite.texture && shot != boss.GuardSprite.texture,
                    $"{level.levelName} {n.HitBeat}박의 {n.spell}에 기본 탄 {shot.name} 사용");
            var role = $"{level.bossId}/{n.spell}/{n.mechanic}/{n.noteType}/{dart}";
            if (roles.TryGetValue(shot, out var before))
                Check(role == before, $"{shot.name} 한 장을 {before}와 {role}에 함께 사용");
            else
            {
                roles.Add(shot, role);
                samples.Add((n, shot));
            }
        }
        foreach (var (n, shot) in samples)
        {
            game.SeekBeat(n.HitBeat - .09f);
            await Frames(2);
            Check(active().Any(r => r.sprite.texture == shot),
                $"{level.levelName} {n.HitBeat}박에 타임라인의 {shot.name} 그림이 전투에 없음");
        }
        if (level.bossId != "RiverSerpent") return;

        // 물수제비는 같은 돌 한 개가 세 번 온다. 가운데 타격을 지우면 따로 날아온다.
        var copy = level.Copy();
        var preset = SpellPreset.Create(BossSpell.WaterSkip, game.Chart.Clock, 4);
        Check(game.TimelineImage(preset.notes[0], out _).name == "RippleStone", "삽입 전 물수제비 그림");
        var first = copy.pattern.First(n => n.spell == BossSpell.WaterSkip);
        var sequence = copy.pattern.Where(n => n.groupId == first.groupId).OrderBy(n => n.HitBeat).ToArray();
        Check(sequence.Length == 3 && sequence.All(n => game.TimelineImage(n, out _).name == "RippleStone"),
            "물수제비 세 타의 그림");
        var pod = copy.pattern.First(n => n.mechanic == Mechanic.Split);
        Check(game.TimelineImage(pod, out _).name == "DoubleWave" &&
            copy.pattern.Where(n => n.groupId == pod.groupId && n.mechanic == Mechanic.Fragment)
                .Count(n => game.TimelineImage(n, out _).name == "FoamCurl") == 2, "방울에서 갈라진 두 물결");
        game.SeekBeat(pod.HitBeat - .45f);
        await Frames(2);
        var loaded = active();
        Check(loaded.Count(r => r.sprite.texture.name == "DoubleWave") == 1 &&
            loaded.Count(r => r.sprite.texture.name == "FoamCurl") == 2, "분열 전에 물결 두 개가 붙어 있어야 함");
        var originalBeat = game.currentBeat;
        try
        {
            copy.pattern.Remove(sequence[1]);
            game.Preview(copy, first.HitBeat - .2f);
            await Frames(2);
            Check(game.TimelineImage(first, out _).name != "RippleStone" &&
                active().All(r => r.sprite.texture.name != "RippleStone"), "연결이 끊어진 물수제비의 예고 해제");
        }
        finally
        {
            game.Preview(level, originalBeat);
        }
    }

    // 셰이더가 외곽선과 캔버스에 남겨 둔 여백을 빼고 원화가 차지하는 월드 좌표를 잰다.
    private static Bounds PictureBounds(SpriteRenderer view)
    {
        var props = new MaterialPropertyBlock();
        view.GetPropertyBlock(props);
        var window = props.GetVector("_CanvasRect");
        if (window.z <= 0) window = new Vector4(0, 0, 1, 1);
        var role = props.GetVector("_Edge").x;
        var size = view.sprite.bounds.size / (role >= 3 ? 2f : role > 0 ? 1.5f : 1f);
        var tr = view.transform;
        var center = tr.TransformPoint(view.sprite.bounds.center + new Vector3(
            size.x * (window.x + window.z * .5f - .5f), size.y * (window.y + window.w * .5f - .5f), 0));
        var dx = tr.TransformVector(Vector3.right * (size.x * window.z));
        var dy = tr.TransformVector(Vector3.up * (size.y * window.w));
        return new Bounds(center, new Vector3(Mathf.Abs(dx.x) + Mathf.Abs(dy.x), Mathf.Abs(dx.y) + Mathf.Abs(dy.y), 0));
    }

    private static async UniTask CheckKnightPosts(LevelManager game, Func<SpriteRenderer[]> active)
    {
        async UniTask<SpriteRenderer[]> KnightsAt(float beat)
        {
            game.SeekBeat(beat);
            await Frames(2);
            return active().Where(r => r.sprite.texture.name is "KnightRest" or "KnightCharge" or "KnightThrust"
                or "HornCharge" or "HornAim" or "HornThrust" or "WingCharge" or "WingAim" or "WingThrust").ToArray();
        }

        // 7박과 11박에 베는 기사 둘이 같은 자리를 쓴다. 두 소절이 겹쳐도 한 번에 한 명만 그린다.
        var still = game.Mix.ReduceMotion;
        try
        {
            foreach (var reduced in new[] { false, true })
            {
                game.Mix.ReduceMotion = reduced;
                var first = await KnightsAt(5.08f);
                var backKnight = first.OrderByDescending(r => PictureBounds(r).center.x).First();
                var post = PictureBounds(backKnight);
                bool InPost(SpriteRenderer r) => Mathf.Abs(PictureBounds(r).center.x - post.center.x) < post.extents.x;
                Check(backKnight.sprite.texture.name == "HornCharge" && first.Count(InPost) == 1, "7박 기사의 출발 준비");
                Check(!(await KnightsAt(5.8f)).Any(InPost), "기사가 뛰어나간 자리 비우기");
                Check((await KnightsAt(6.36f)).Count(InPost) == 1, "11박에 베는 기사가 빈자리로 복귀");
            }
            Debug.Log("[BeatMonster] 왕좌 뒷줄의 기사 교대와 움직임 줄이기 통과");
        }
        finally
        {
            game.Mix.ReduceMotion = still;
        }
    }

    private static async UniTask CheckPaddedHold(LevelManager game, Level level, string id)
    {
        var copy = level.Copy();
        var note = copy.pattern.Single(n => n.id == id);
        var clip = new StageLayer { name = "여백 검사", slot = LayerSlot.Projectile, columns = 2, rows = 2,
            frames = 4, framesPerBeat = 4, pixelArt = true };
        var pixels = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        try
        {
            // 왼쪽 두 칸은 오른편에, 오른쪽 두 칸은 왼편에 몰아 그린다. 안개는 칸을 가득 채운다.
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                pixels.SetPixel(x, y, new Color32(49, 83, 95, (byte)(x >= 12 && x < 20 && y >= 8 && y < 24 ? 255 : 3)));
            pixels.Apply();
            clip.ReplacePicture(pixels.EncodeToPNG(), "시험 그림.png");
        }
        finally { Object.Destroy(pixels); }
        copy.layers.Add(clip);
        note.artId = clip.id;
        note.skin = Skin.Sword;
        game.Preview(copy, note.HitBeat);
        var block = new MaterialPropertyBlock();
        async UniTask<Vector4> Bounds(float beat)
        {
            game.SeekBeat(beat);
            await Frames(2);
            var art = game.GetComponentsInChildren<SpriteRenderer>()
                .First(r => r.enabled && r.sprite && r.sprite.texture.name == clip.name);
            Check(!art.sprite.texture.isReadable, "칸을 읽은 뒤 CPU 픽셀 보관 해제");
            art.GetPropertyBlock(block);
            Check(block.GetVector("_Edge").x == 3, "사용자 버티기 그림의 앞선");
            return block.GetVector("_HoldBox");
        }

        var seen = new System.Collections.Generic.HashSet<Vector4>();
        for (var i = 0; i < 4; i++)
        {
            var box = await Bounds(note.HitBeat + .25f * i);
            var uv = block.GetVector("_Frame");
            Check(box == new Vector4(uv.x == 0 ? .875f : .125f, uv.y == 0 ? .75f : .25f, .25f, .5f),
                $"시트 여백과 옆 칸 제외   {uv}   {box}");
            seen.Add(box);
        }
        Check(seen.Count == 4, "네 칸의 서로 다른 앞끝");
        clip.columns = clip.rows = clip.frames = 1;
        game.Preview(copy, note.HitBeat);
        Check(await Bounds(note.HitBeat) == new Vector4(.5f, .5f, .25f, .5f), "같은 PNG의 시트 칸 수 수정");
        var pose = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        try
        {
            for (var y = 0; y < 32; y++)
            for (var x = 0; x < 32; x++)
                pose.SetPixel(x, y, x > 4 && x < 29 && y < 26 ? Color.white : Color.clear);
            pose.Apply();
            var revised = copy.Copy();
            revised.layers.Single(l => l.id == clip.id).ReplacePicture(pose.EncodeToPNG(), "정돈한 그림.png");
            game.Preview(revised, note.HitBeat);
            Check(await Bounds(note.HitBeat) == new Vector4(.5f, .5f, 1, 1), "내장 그림처럼 20% 이내인 여백은 유지");
        }
        finally { Object.Destroy(pose); }
        Debug.Log("[BeatMonster] 사용자 버티기 2×2 시트, 안개 제외, 한 칸 재편집과 같은 자리의 PNG 교체 통과");
    }

    private static async UniTask CheckRackReplacement(LevelManager game, Func<SpriteRenderer[]> active)
    {
        var level = game.currentLevel;
        var at = game.currentBeat;
        var test = level.Copy();
        var rack = new StageLayer
        {
            slot = LayerSlot.Original, source = "Journey/Rack", name = "발사대 교체 검사",
            columns = 2, frames = 2, scaleX = 1.25f, flipX = true
        };
        rack.ReplacePicture(System.IO.File.ReadAllBytes("Assets/Resources/BeatArt/Journey/River.png"), "시트.png");
        test.layers.Add(rack);
        try
        {
            game.Preview(test, 1.4f);
            await Frames(2);
            var view = active().Single(r => r.sprite.texture.name == rack.name);
            var scale = view.transform.localScale;
            Check(Mathf.Abs(scale.x / scale.y * rack.columns + rack.scaleX) < .001f,
                "발사대 시트 한 칸에만 지정한 가로 배율과 뒤집기 적용");
        }
        finally
        {
            game.Preview(level, at);
        }
    }

    private static async UniTask CheckMovement(LevelManager game, Func<SpriteRenderer[]> active)
    {
        var level = game.currentLevel;
        var previous = game.Mix.Muted;
        var still = game.Mix.ReduceMotion;
        var failure = game.PreviewFailure;
        async UniTask<SpriteRenderer[]> At(float beat)
        {
            game.SeekBeat(beat);
            await Frames(2);
            return active().Where(r => r.name == "Layer").ToArray();
        }
        float Floor(SpriteRenderer[] scene) => scene.First(r => r.sprite.texture.name is
            "Paving" or "Timber" or "Trail" or "Roots" or "Moss" or "Slate" or "Royal").transform.position.x;
        bool Pose(SpriteRenderer[] scene, string key) => scene.Any(r =>
            r.sprite.texture.name.StartsWith(key, StringComparison.Ordinal) &&
            int.TryParse(r.sprite.texture.name.Substring(key.Length), out _));

        try
        {
            game.Mix.Muted |= 1 << (int)CueTrack.Camera;
            game.Mix.ReduceMotion = false;
            game.PreviewFailure = false;
            var stance = level.Movement switch
            {
                BattleMovement.Duel => "Duel",
                BattleMovement.Pursuit => "Run",
                _ => "Brace"
            };
            var first = await At(1.15f);
            Check(Pose(first, stance), level.levelName + " 첫 자세 " + stance);
            var ground = Floor(first);
            var second = await At(2.15f);
            Check(Pose(second, stance) && (Mathf.Abs(Floor(second) - ground) > .001f) ==
                (level.Movement == BattleMovement.Pursuit), level.levelName + " 달릴 때만 바닥 이동");
            if (level.Movement == BattleMovement.Advance)
            {
                var end = game.Chart.Hits.First(t => t.Note.IsHold).Note.EndBeat;
                Check(Mathf.Abs(Floor(await At(end - .1f)) - ground) < .001f, level.levelName + " 버티는 동안 발 고정");
                var moving = await At(end + (level.landmark == Landmark.Drawbridge ? .44f : .9f));
                Check(Pose(moving, "Step") && Floor(moving) < ground, level.levelName + " 버티고 한 걸음 전진");
                game.PreviewFailure = true;
                Check(Mathf.Abs(Floor(await At(end + 2)) - ground) < .001f, level.levelName + " 실패해도 바닥 고정");
                game.PreviewFailure = false;
                Check(Mathf.Abs(Floor(await At(1.15f)) - ground) < .001f, level.levelName + " 역방향 탐색으로 복원");
            }
            if (level.landmark == Landmark.Jetty)
            {
                bool AboveWater(SpriteRenderer[] scene) => scene.Any(r => r.sprite.texture.name.StartsWith("RiverSerpent_"));
                var dive = await At(67.45f);
                Check(!AboveWater(dive) && Mathf.Abs(Floor(dive) - ground) < .001f, "잠수 중 나루터 고정");
                Check(AboveWater(await At(69.2f)), "다음 기술을 준비하기 전에 수면으로 복귀");
            }
            if (level.landmark == Landmark.Gallery)
            {
                int Glass(SpriteRenderer[] scene) => scene.Count(r => r.sprite.texture.name == "TallGlass");
                Check(Glass(await At(10)) == 3 && Glass(await At(70)) == 2 && Glass(await At(126)) == 1 &&
                    Glass(await At(10)) == 3, "버티기로 옆거울을 깨고 앞 구간으로 되돌리기");
            }
            if (level.landmark == Landmark.Throne)
            {
                int Throne(SpriteRenderer[] scene) => scene.Count(r => r.sprite.texture.name == "Throne");
                Check(Throne(await At(10)) == 1 && Throne(await At(276)) == 3 && Throne(await At(10)) == 1,
                    "종을 막은 횟수에 따라 왕좌가 무너지고 탐색할 때 복원");
            }
            game.Mix.ReduceMotion = true;
            var reduced = await At(1.15f);
            var anchor = Floor(reduced);
            Check(Pose(reduced, "Idle") && Mathf.Abs(anchor - Floor(await At(2.15f))) < .001f,
                level.levelName + " 동작을 줄이면 발과 바닥 고정");
        }
        finally
        {
            game.Mix.Muted = previous;
            game.Mix.ReduceMotion = still;
            game.PreviewFailure = failure;
        }
    }

    private static async UniTask CheckBossLanding(LevelManager game, Func<SpriteRenderer[]> active)
    {
        var boss = game.currentBoss;
        var still = game.Mix.ReduceMotion;
        var muted = game.Mix.Muted;
        var fail = game.PreviewFailure;
        var hit = game.Chart.Clock.SecondsAt(game.Chart.FinisherHitBeat);
        var properties = new MaterialPropertyBlock();
        void Proportions(SpriteRenderer view)
        {
            view.GetPropertyBlock(properties);
            var tiles = properties.GetVector("_RepeatCount");
            var scale = view.transform.localScale;
            var x = Mathf.Abs(scale.x) / Mathf.Max(1, tiles.x);
            var y = Mathf.Abs(scale.y) / Mathf.Max(1, tiles.y);
            Check(Mathf.Abs(x - y) < .001f * y, $"{boss.bossName} {view.sprite.texture.name} 원본 비율");
        }

        async UniTask<SpriteRenderer[]> At(float elapsed)
        {
            game.SeekBeat(game.Chart.Clock.BeatAt(hit + elapsed));
            await Frames(2);
            return active().Where(r => r.name == "Layer").ToArray();
        }

        try
        {
            // 카메라 배율은 고정하고 명중 직후, 착지 반동, 정지 자세를 비교한다.
            game.Mix.Muted |= 1 << (int)CueTrack.Camera;
            game.Mix.ReduceMotion = false;
            game.PreviewFailure = false;
            var start = (await At(.03f)).Single(r => r.sprite.texture == boss.displaySprite.texture);
            var height = start.sprite.bounds.size.y * Mathf.Abs(start.transform.localScale.y) * boss.DefeatScale;
            foreach (var elapsed in new[] { .71f, 1.08f })
            {
                game.Mix.ReduceMotion = elapsed > 1;
                var views = await At(elapsed);
                var down = views.Single(r => r.sprite.texture == boss.deadSprite.texture);
                var actual = down.sprite.bounds.size.y * Mathf.Abs(down.transform.localScale.y);
                Check(Mathf.Abs(actual - height) < .001f * height, boss.bossName + " 착지 크기 유지");
                Proportions(down);
                foreach (var view in views)
                {
                    if (view.sprite.texture.name is "Rack" or "Lookout" or "Pier" or "River" or "Deck" or "TallGlass"
                        or "SpringCap" or "HearthAsh" or "Royal" or "Timber" or "Gate" or "Grove" or "CastleWall")
                        Proportions(view);
                }
            }
            game.PreviewFailure = true;
            Check((await At(1.08f)).All(r => r.sprite.texture != boss.deadSprite.texture), boss.bossName + " 실패 시 생존");
        }
        finally
        {
            game.Mix.ReduceMotion = still;
            game.Mix.Muted = muted;
            game.PreviewFailure = fail;
        }
    }

    private static async UniTask CheckBossMotions(LevelManager game)
    {
        var original = game.currentLevel;
        var beat = game.currentBeat;
        var auto = game.player.autoPlay;
        var failure = game.PreviewFailure;
        SpriteRenderer[] Active() => game.GetComponentsInChildren<SpriteRenderer>()
            .Where(r => r.enabled && r.sprite).ToArray();
        var roles = new Dictionary<Texture2D, string>();
        var charges = new[] { "Sparrow", "Toadstool", "StormDrake", "DrumBoar", "IronRam", "MoonOwl", "MirrorShade" };
        var count = 0;
        try
        {
            game.player.autoPlay = true;
            game.PreviewFailure = false;
            foreach (var stage in StageCatalog.Read().SelectMany(world => world.stages))
            {
                var level = SkillSample(stage.ReadLevel());
                // 철창은 별도다. 보스가 직접 오는 버티기를 먼저 본다.
                var sample = level.pattern.FirstOrDefault(n => n.IsHold && n.spell == BossSpell.None)
                    ?? level.pattern.First(n => n.IsHold);
                game.Preview(level, sample.HitBeat + .21f);
                await CheckSkillSprites(game, Active, roles);
                if (level.bossId == "Sparrow") await CheckRackReplacement(game, Active);
                await CheckBossLanding(game, Active);
                await CheckMovement(game, Active);
                game.SeekBeat(sample.HitBeat + .21f);
                await Frames(2);
                var boss = game.currentBoss;
                var body = boss.weaponSprite.texture;
                var sprites = Active();
                Check(game.Session.Holding?.Note.id == sample.id && sprites.Any(r => r.sprite.texture == body) &&
                    !sprites.Any(r => r.sprite.texture.name == "Sword"), boss.bossName + " 전용 버티기");
                if (level.bossId == "BellWraith") await CheckKnightPosts(game, Active);
                if (!charges.Contains(level.bossId)) continue;
                count++;
                SpriteRenderer Actor()
                {
                    var scene = Active();
                    // 옆거울 안에 다 들어가는 작은 반사상만 분리한다. 거울 밖에 본체가 둘이면 여전히 실패한다.
                    bool Reflection(SpriteRenderer view)
                    {
                        if (boss.bossId != "MirrorShade" || view.sprite.texture == body) return false;
                        var actor = PictureBounds(view);
                        return scene.Where(r => r.sprite.texture.name == "TallGlass").Select(PictureBounds).Any(glass =>
                            actor.size.x < .60f * glass.size.x && actor.size.y < .66f * glass.size.y &&
                            Mathf.Abs(actor.center.x - glass.center.x) < .01f * glass.size.x &&
                            Mathf.Abs(actor.center.y - glass.center.y) + actor.extents.y < glass.extents.y);
                    }
                    var visible = scene.Where(r => (r.sprite.texture == body || r.sprite.texture == boss.displaySprite.texture ||
                        r.sprite.texture == boss.strikeSprite.texture || r.sprite.texture == boss.windupSprite.texture) &&
                        !Reflection(r)).ToArray();
                    Check(visible.Length == 1, $"{boss.bossName} {game.currentBeat:0.##}박에 한 몸만 표시");
                    return visible[0];
                }
                var properties = new MaterialPropertyBlock();
                Actor().GetPropertyBlock(properties);
                var contactAlpha = properties.GetVector("_Accent").x;
                Check(contactAlpha >= .71f && contactAlpha < .8f, boss.bossName + " 검과 맞댄 뒤 외곽선이 옅어짐");
                var contact = PictureBounds(Actor()).center.x;
                async UniTask<float> Position(float at)
                {
                    game.SeekBeat(at);
                    await Frames(2);
                    return PictureBounds(Actor()).center.x;
                }
                var before = await Position(sample.HitBeat - sample.leadBeats * .58f);
                Actor().GetPropertyBlock(properties);
                Check(properties.GetVector("_Accent").x > .99f, boss.bossName + " 돌진 중 외곽선 선명");
                var late = await Position(sample.EndBeat - .15f);
                var recoil = await Position(sample.EndBeat + .45f);
                var home = await Position(sample.EndBeat + .98f);
                Check(before > contact && recoil > contact && home > recoil && Mathf.Abs(late - contact) < (before - contact) * .17f,
                    boss.bossName + " 돌진, 접촉 유지, 반동과 착지");
                game.PreviewFailure = true;
                await Position(sample.HitBeat + .48f);
                Check(game.Session.Holding == null, boss.bossName + " 놓친 뒤 버티기 해제");
                game.PreviewFailure = false;
                if (level.bossId is "MoonOwl" or "Toadstool")
                {
                    var first = level.bossId == "MoonOwl" ? 175 : 134;
                    var midpoint = level.bossId == "MoonOwl" ? .66f : .8f;
                    var pivot = await Position(first + midpoint);
                    var last = await Position(first + (level.bossId == "MoonOwl" ? 1.39f : 1.88f));
                    Check(pivot > last && pivot < home && Actor().sprite.texture == body, boss.bossName + " 짧게 물러난 뒤 다시 돌진");
                }
                if (level.bossId != "DrumBoar") continue;
                var alternate = level.Copy();
                alternate.pattern.Single(n => n.id == sample.id).skin = Skin.Sword;
                game.Preview(alternate, sample.HitBeat + .35f);
                await Frames(2);
                Check(Active().Any(r => r.sprite.texture.name == "Sword") && Active().All(r => r.sprite.texture != body),
                    "직접 고른 그림은 보스 돌진보다 먼저 적용");
                alternate = level.Copy();
                alternate.pattern.Single(n => n.id == sample.id).skin = Skin.Cable;
                game.Preview(alternate, sample.EndBeat - .54f);
                await Frames(2);
                var parts = Active().Where(r => r.sprite.texture.name is "Mace" or "Chain" or "Cuff" or "Weight").ToArray();
                Check(parts.Any(r => r.sprite.texture.name == "Mace") && parts.Any(r => r.sprite.texture.name == "Weight")
                    && parts.Any(r => r.sprite.texture.name is "Chain" or "Cuff"), "사슬의 머리와 마디, 끝추 표시");
                foreach (var part in parts)
                {
                    part.GetPropertyBlock(properties);
                    var expected = part.sprite.texture.name == "Mace" ? 3 : 0;
                    Check(properties.GetVector("_Edge").x == expected, "사슬 머리에만 외곽선 표시");
                }
                await CheckPaddedHold(game, level, sample.id);
            }
            Check(count == charges.Length, "돌진하는 일곱 보스");
            Debug.Log("[BeatMonster] 열여섯 보스의 착지 크기, 무대 장식 비율과 처치 실패 통과");
            Debug.Log($"[BeatMonster] 전곡의 기본 탄, 단독 속공과 기술별 그림 {roles.Count}장 대조 통과");
            Debug.Log("[BeatMonster] 열여섯 보스의 버티기, 일곱 돌진, 두 연속 돌진, 놓침, 직접 고른 검과 사슬의 외곽선 통과");
        }
        finally
        {
            game.PreviewFailure = failure;
            game.player.autoPlay = auto;
            game.Preview(original, beat);
        }
    }

    private static async UniTask CheckCameraComparison(LevelManager game, VisualElement root)
    {
        var before = game.currentLevel;
        game.Pause();
        async UniTask Tap(string id) => await Press(root.Q<Button>(id));
        game.SeekBeat(32);
        await Tap("PropsMenuSelector");
        if (root.Q<Button>("Deselect") != null) await Tap("Deselect");
        await Tap("PlaceHold");
        var source = game.currentLevel;
        var hold = source.pattern.Last();
        var cursor = game.currentBeat;
        await Tap("AddEventButton");
        await Tap("CueTabProgress");
        await Tap("CueTutorial");
        var lesson = game.currentLevel.events.Single(e => e.kind == CueKind.Tutorial && e.ownerId == hold.id);
        Check(lesson.TriggerBeat < hold.HitBeat && lesson.preset == "Defend" && lesson.text.Contains("놓으세요"),
            "선택한 버티기의 첫 입력 안내");
        await Tap("Undo");
        Check(source == game.currentLevel, "첫 입력 안내 추가 취소");
        await Tap("AddEventButton");
        Check(root.Q<Button>("CueTabCamera").Q<Image>(className: "tool-image") != null, "연출 분류 아이콘");
        await Tap("CompareShots");
        for (var i = 0; i < 6; i++) await Tap("CameraExample" + i);
        await Tap("CameraOriginal");
        Check(!root.Q<Button>("SampleApply").enabledInHierarchy && source == game.currentLevel &&
            Mathf.Abs(game.currentBeat - cursor) < .0001f, "현재 화면과 비교할 때 커서와 맵 보존");
        await Tap("SampleBack");
        Check(root.Q<Button>("ChoosePicture") != null && !game.BlockEditorInput, "카메라 비교 취소 후 노트 다시 편집");
        await Tap("AddEventButton");
        await Tap("CompareShots");
        await Tap("CameraExample0");
        await Tap("SampleApply");
        var placed = game.currentLevel.events.Where(e => e.ownerId == hold.id).ToArray();
        Check(placed.Length == 2 && placed.All(e => e.TriggerBeat == cursor && e.durationBeats == hold.durationBeats) &&
            placed.Any(e => e.kind == CueKind.CameraZoom) && placed.Any(e => e.kind == CueKind.CameraPan),
            "카메라 비교 후 버티기 길이에 맞춰 확대와 이동 추가");
        await Tap("Undo");
        Check(source == game.currentLevel && Mathf.Abs(game.currentBeat - cursor) < .0001f, "카메라 한 번에 되돌리기");
        await Tap("AddEventButton");
        await Tap("CameraShot3");
        Check(game.currentLevel.events.Any(e => e.kind == CueKind.Shake && e.ownerId == hold.id), "한 박 충격 바로 넣기");
        await Tap("Undo");
        await Tap("Undo");
        Check(before == game.currentLevel, "카메라 편집 전 맵 복원");
        Debug.Log("[BeatMonster] 카메라 여섯 가지 비교, 취소, 버티기 연결, 바로 넣기와 되돌리기 통과");
    }

    private static async UniTask CheckSplitBuilder(LevelManager game, VisualElement root)
    {
        var before = game.currentLevel;
        game.Pause();
        async UniTask Tap(string id) => await Press(root.Q<Button>(id));
        game.SeekBeat(14);
        await Tap("PropsMenuSelector");
        if (root.Q<Button>("Deselect") != null) await Tap("Deselect");
        foreach (var id in new[] { "SplitChoices", "PlaceCut", "PlaceGuard", "PlaceHold", "StartSplit",
                     "OtherSpells", "Patterns", "PlayInGameButton", "AddEventButton", "Undo", "Redo" })
        {
            var icon = root.Q<Button>(id)?.Q<UnityEngine.UIElements.Image>(className: "tool-image");
            Check(icon != null && (icon.image != null || icon.sprite != null), id + " 아이콘 연결");
        }
        await Tap("StartSplit");
        var seed = game.currentLevel.pattern.Last();
        Check(seed.mechanic == Mechanic.Split && !seed.Required && seed.HitBeat == 14 &&
            seed.spell == BossSpell.None && game.Chart.Hits.Length == before.pattern.Count(n => n.Required),
            "빈 박에 판정 없는 탄부터 놓기");
        var field = root.Q<TextField>("FragmentBeat");
        Check(field != null && field.value == "16", "첫 번째 조각의 도착 박 제안");
        field.value = "13";
        await Tap("FragmentCut");
        Check(game.currentLevel.pattern.Last() == seed, "깨지기 전에 닿는 조각을 거절");
        root.Q<TextField>("FragmentBeat").value = "16";
        await Tap("FragmentCut");
        Check(root.Q<TextField>("FragmentBeat").value == "17", "다음 조각을 한 박 뒤에 제안");
        await Tap("FragmentGuard");
        var firstGroup = game.currentLevel;
        var handmade = game.Chart.Hits.Where(t => t.Parent?.Note.id == seed.id).ToArray();
        Check(handmade.Length == 2 && !handmade[0].Note.IsGuard && handmade[0].Note.HitBeat == 16 &&
            handmade[1].Note.IsGuard && handmade[1].Note.HitBeat == 17, "직접 만든 두 갈래의 순서");
        await Tap("SplitPart" + handmade[1].Note.id);
        await Tap("BrowseFlight");
        await Tap("FlightBounce");
        await Tap("SampleRate");
        await Tap("SamplePlay");
        Check(root.Q("SampleDesk").resolvedStyle.display == DisplayStyle.Flex && game.currentLevel == firstGroup &&
            Mathf.Abs(game.currentBeat - 17) < .001f, "움직임 미리 보기에서 채보와 위치 보존");
        await Tap("SampleBack");
        Check(root.Q("SampleDesk").resolvedStyle.display == DisplayStyle.None && game.currentLevel == firstGroup &&
            game.Chart.Hits.Contains(handmade[1]), "미리 보기 취소 후 원래 판정 대상으로 복귀");
        await Tap("BrowseFlight");
        Check(game.Mix.ReduceMotion || root.Q<Button>("FlightWave").Q(className: "flight-dot") != null,
            "움직임 선택 목록에서 탄의 이동 속도 표시");
        await Tap("FlightWave");
        await Tap("SampleApply");
        var revised = game.Chart.TargetWithId(handmade[1].Note.id);
        Check(revised.Path == Flight.Wave && revised.Parent?.Note.id == seed.id &&
            revised.Note.HitBeat == 17 && revised.Note.IsGuard, "길을 바꿔도 판정과 연결 유지");
        await Tap("ChoosePicture");
        await Tap("SkinSlime");
        await Tap("SampleApply");
        Check(game.Chart.TargetWithId(revised.Note.id).Note.skin == Skin.Slime &&
            game.Chart.Launches.Single(t => t.Note.id == seed.id).Note.skin == Skin.Stone, "조각 하나만 그림 교체");
        for (var i = 0; i < 5; i++) await Tap("Undo");
        Check(game.currentLevel == before && !root.Q<Button>("Undo").enabledInHierarchy, "처음부터 만든 공격 취소");
        Debug.Log("[BeatMonster] 직접 만든 분열탄, 경로와 그림 비교, 취소와 적용 통과");
        game.SeekBeat(16);
        await Press(root.Q<Button>("PropsMenuSelector"));
        await Press(root.Q<Button>("SplitChoices"));
        Check(root.Q("SampleChoices").Query<Button>().ToList().Count(b => b.name.StartsWith("Split")) == 5,
            "갈라지는 탄 다섯 가지");
        Check(root.Q<Button>("SplitGlassBreak").Query<Image>(className: "input-picture").ToList().Count == 2,
            "깨진 거울에 큰 탄을 빼고 베기와 방어 그림 표시");
        await Press(root.Q<Button>("SplitGlassBreak"));
        Check(game.currentLevel == before && Mathf.Abs(game.currentBeat - 16) < .001f && !game.isPlaying,
            "공격 미리 보기 중에는 채보와 커서 보존");
        await Press(root.Q<Button>("SampleApply"));
        var shell = game.Chart.Launches.Single(t => t.Note.spell == BossSpell.GlassBreak && !t.Note.Required);
        var parts = game.Chart.Hits.Where(t => t.Parent == shell).ToArray();
        Check(shell.Note.HitBeat < 16 && parts.Length == 2 && !parts[0].Note.IsGuard && parts[0].Note.HitBeat == 16 &&
            parts[1].Note.IsGuard && parts[1].Note.HitBeat == 16.5f, "첫 타 기준으로 분열탄 넣기");
        await Press(root.Q<Button>("SplitPart" + parts[1].Note.id));
        Check(Mathf.Abs(game.currentBeat - 16.5f) < .001f, "둘째 조각의 도착 박으로 이동");
        await Press(root.Q<Button>("SplitPart" + shell.Note.id));
        Check(Mathf.Abs(game.currentBeat - shell.Note.HitBeat) < .001f && Find(root, "동작") == null,
            "껍질은 입력 없이 갈라짐");
        await Press(root.Q<Button>("SelectSplit"));
        await Press(root.Q<Button>("LoopSplit"));
        Check(game.isPlaying && game.Loop && game.LoopStart < shell.StartBeat && game.LoopEnd > 16.5f,
            "껍질을 준비할 때부터 둘째 조각까지 반복");
        await Press(root.Q<Button>("StopButton"));
        await Press(root.Q<Button>("LoopButton"));
        await Press(root.Q<Button>("Undo"));
        Check(game.currentLevel == before && !game.Chart.Hits.Any(t => t.Note.spell == BossSpell.GlassBreak),
            "묶음을 한 번에 취소");
        Debug.Log("[BeatMonster] 깨진 거울 삽입, 껍질과 두 조각 선택, 반복 연주, 취소 통과");
    }

    private static async UniTask CheckArtGallery(VisualElement root)
    {
        await Press(root.Q<Button>("StageArtSelector"));
        await Press(root.Q<Button>("ArtLayers"));
        await Press(root.Q<Button>("BuiltInArt"));
        await Press(Find(root.Q("ModalBody"), "탄막"));
        Check(root.Q<Button>("Original_Journey/Spore") != null && root.Q<Button>("Original_Journey/BladeWind") != null &&
            root.Q<Button>("Original_Cut/Toadstool") == null, "탄막 그림과 보스의 같은 그림은 한 번만 표시");
        await Press(Find(root.Q("ModalBody"), "전투"));
        var images = root.Q("ModalBody").Query<Image>(className: "art-image").ToList().Select(i => i.image).ToList();
        Check(root.Q<Button>("Original_Journey/MushroomLunge") != null && images.Count > 0 &&
            images.Distinct().Count() == images.Count, "돌진과 전투 그림 중복 검사");
        await Press(root.Q<Button>("ModalClose"));
        await Press(root.Q<Button>("LevelMenuSelector"));
    }

    private static async UniTask CheckSpellSearch(LevelManager manager, VisualElement root)
    {
        var parent = manager.Chart.Launches.First(t => t.Note.mechanic == Mechanic.Split);
        var before = manager.currentLevel;
        await Press(root.Q<Button>("PropsMenuSelector"));
        Check(root.Q<Button>("CastSporePod") != null && root.Q<Button>("CastFireFan") == null, "내 보스 기술 먼저 표시");
        await Press(root.Q<Button>("FindSpells"));
        await Press(root.Q<Button>("FindSporePod"));
        await Press(root.Q<Button>("Visit" + parent.Note.id));
        Check(Mathf.Abs(manager.currentBeat - (parent.StartBeat - .5f)) < .01f && !manager.Loop,
            "분열탄이 나타나기 전으로 이동");
        await Press(root.Q<Button>("FindSpells"));
        await Press(root.Q<Button>("FindSporePod"));
        await Press(root.Q<Button>("Repeat" + parent.Note.id));
        var last = manager.Chart.Hits.Last(t => t.Parent == parent);
        Check(manager.Loop && manager.isPlaying && manager.LoopStart < parent.StartBeat &&
            manager.LoopEnd > last.Note.EndBeat, "분열 전후를 한 구간으로 연주");
        manager.SeekBeat(manager.LoopEnd - .01f);
        await UniTask.WaitUntil(() => manager.currentBeat < parent.Note.HitBeat);
        await Press(root.Q<Button>("StopButton"));
        await Press(root.Q<Button>("LoopButton"));
        Check(!manager.Loop && !manager.isPlaying && manager.currentLevel == before &&
            !root.Q<Button>("Undo").enabledInHierarchy, "구간 탐색은 편집 기록을 만들지 않음");
        var rush = manager.Chart.Hits.First(t => t.Note.IsHold && t.Note.HitBeat == 132);
        await Press(root.Q<Button>("FindSpells"));
        var pick = root.Q<Button>("FindHolds");
        Check(pick?.Q<Label>("ToolCaption")?.text.Contains("검 맞대기") == true, "이 보스의 버티기 이름 표시");
        await Press(pick);
        var pair = root.Q<Button>("Visit" + rush.Note.id);
        Check(pair.text.Contains("132~134박") && pair.text.Contains("136~140박"), "두 번 달려드는 구간의 시작과 끝");
        await Press(root.Q<Button>("Repeat" + rush.Note.id));
        Check(manager.Loop && manager.isPlaying && manager.LoopStart < rush.StartBeat && manager.LoopEnd > 140,
            "연속 돌진을 준비부터 두 번째 귀환까지 반복");
        await Press(root.Q<Button>("StopButton"));
        await Press(root.Q<Button>("LoopButton"));
        var dart = manager.Chart.Hits.First(t => t.HasTell && t.Path == Flight.Dart);
        await Press(root.Q<Button>("FindSpells"));
        await Press(root.Q<Button>("FindDarts"));
        await Press(root.Q<Button>("Visit" + dart.Note.id));
        Check(Mathf.Abs(manager.currentBeat - (dart.StartBeat - .5f)) < .01f && !manager.Loop, "속공 직전으로 이동");
        await Press(root.Q<Button>("PreviewTell"));
        Check(manager.isPlaying && manager.currentBeat < dart.TellBeat, "속공 준비 자세부터 재생");
        await Press(root.Q<Button>("StopButton"));
        Check(manager.currentLevel == before && !root.Q<Button>("Undo").enabledInHierarchy, "속공 미리 보기 후 원본 유지");
        await Press(root.Q<Button>("LevelMenuSelector"));
        Debug.Log("[BeatMonster] 기술 찾기, 속공 미리 보기, 연속 돌진과 분열탄 반복 연주 통과");
    }

    private static async UniTask CheckHalfBeats(LevelManager manager, VisualElement root)
    {
        await manager.LoadLevel("$Chapters/BellThirteen");
        await Frames();
        var before = manager.currentLevel;
        var first = manager.Chart.Hits.Single(t => t.Note.HitBeat == 14);
        var next = manager.Chart.Hits.Single(t => t.Note.HitBeat == 14.5f);
        await Press(root.Q<Button>("RhythmView"));
        await Press(root.Q<Button>("Warnings"));
        var inspect = "Inspect-" + next.Note.id;
        Check(root.Q<Button>(inspect)?.Q<Label>(className: "gap-duration")?.text == "190ms" &&
            root.Q<Button>(inspect).Query<Image>(className: "input-picture").ToList().Count == 2 && root.Q("OtherIssues") == null,
            "왕좌의 반 박과 190ms 표시");
        var after = manager.Chart.Hits.Single(t => t.Note.HitBeat == 75);
        var afterRow = root.Q<Button>("Inspect-" + after.Note.id);
        Check(afterRow.Query<Label>(className: "choice-detail").ToList().Select(v => v.text)
            .SequenceEqual(new[] { "손 떼기", "방어" }), "버티기 끝의 반 박에는 그 전에 벤 두 타를 표시하지 않음");
        await Press(root.Q<Button>("ReviewNext"));
        Check(root.Q(inspect) == null, "채보 점검 다음 쪽");
        await Press(root.Q<Button>("ReviewPrev"));
        await Press(root.Q<Button>("GroupWarnings"));
        await Press(root.Q<Button>(inspect));
        Check(Mathf.Abs(manager.currentBeat - next.Note.HitBeat) < .001f && manager.Mix.RhythmOnly,
            "빠른 반 박을 골라 채보만 보기에서 해당 입력으로 이동");
        await Press(root.Q<Button>("Warnings"));
        await Press(root.Q<Button>("RepeatGap-" + next.Note.id));
        Check(manager.isPlaying && manager.Loop && manager.LoopStart < first.StartBeat &&
            manager.LoopEnd > next.Note.HitBeat && manager.Mix.RhythmOnly, "앞 노트의 준비부터 다음 입력까지 반복");
        await Press(root.Q<Button>("StopButton"));
        await Press(root.Q<Button>("LoopButton"));
        await Press(root.Q<Button>("RhythmView"));
        Check(!manager.Loop && !manager.Mix.RhythmOnly && manager.currentLevel == before &&
            !root.Q<Button>("Undo").enabledInHierarchy, "연주 구간만 바꾸고 전투 복귀");
        Debug.Log("[BeatMonster] 왕좌의 반 박 63곳, 묶기, 다음 쪽, 채보에서 이동과 반복 연주 통과");
    }

    private static async UniTask TestEditor()
    {
        Application.logMessageReceived += CountErrors;
        try
        {
            Application.runInBackground = true;
            // 복제한 설정에만 쓰고 별도 프로세스가 끝날 때 함께 폐기한다.
            InputSystem.settings = Object.Instantiate(InputSystem.settings);
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var manager = await Loaded(true);
            CheckCombatInk();
            await CheckNoteExample(manager);
            await CheckArtEditor(manager);
            await CheckSheetImport(manager);
            await CheckSaveNames();
            await CheckCustomArt(manager);
            var samplePng = manager.currentLevel.layers.First(l => l.id == "moon").Picture;
            var root = EditorRoot();
            await CheckSongLibrary(manager, root);
            await Press(root.Q<Button>("ExamplesButton"));
            var library = root.Q("ModalBody").Query<Button>().ToList();
            Check(library.Count == StageCatalog.Read().Sum(w => w.stages.Length) + 2 &&
                library.Any(b => b.name == "NoteExample") && library.Any(b => b.name == "ForestExample"),
                "선곡과 내장 스테이지 개수, 제작 예제 두 개");
            Check(library.All(button => !button.text.Contains("원본 초원") && !button.text.Contains("Mushroom Power")),
                "이전 초원은 공식 맵에 표시하지 않음");
            await Press(library.Single(button => button.text.Contains("북소리 초소")));
            await UniTask.WaitUntil(() => manager.currentLevel.loadedPath == "$Chapters/WarDrums");
            await Frames();
            var march = manager.currentLevel;
            await Press(root.Q<Button>("AnalysisSelector"));
            await Press(root.Q<Button>("AnalysisTempo"));
            await UniTask.WaitUntil(() => root.Q<Button>("TempoCandidate0") != null).Timeout(TimeSpan.FromSeconds(15));
            await Press(root.Q<Button>("TempoCandidate0"));
            Check(Mathf.Abs(manager.ClickBpm - 148) < .05f, "진군곡에서 74보다 악보와 일치하는 148 BPM 우선");
            await Press(root.Q<Button>("OriginalGrid"));
            Check(manager.ClickBpm == march.defaultBpm && Mathf.Abs(manager.ClickOrigin) < .0001f &&
                march.startOffset > 1 && manager.currentLevel == march, "원곡의 첫 마디를 듣는 동안 채보 보존");
            await Press(root.Q<Button>("StopButton"));
            await Press(root.Q<Button>("ExamplesButton"));
            library = root.Q("ModalBody").Query<Button>().ToList();
            await Press(library.Single(button => button.text.Contains("버섯 숲의 결투")));
            await UniTask.WaitUntil(() => manager.currentLevel.loadedPath == "$Chapters/MushroomDuel");
            await Frames();
            Check(manager.Chart.Launches.All(t => t.Note.mechanic == Mechanic.Normal && !t.Note.IsHold),
                "첫 지역의 마지막 전투까지 짧은 베기와 방어만 사용");
            Debug.Log("[BeatMonster] 진군곡의 첫 마디, 분석 후보와 원곡 듣기, 버섯 숲 전환 통과");
            await manager.LoadLevel(SkillSample(manager.currentLevel));
            await Frames();
            await CheckCameraComparison(manager, root);
            await CheckSplitBuilder(manager, root);
            await CheckSpellSearch(manager, root);
            await CheckArtGallery(root);
            await CheckDoubleCut(manager);
            await CheckBossMotions(manager);
            await CheckHalfBeats(manager, root);
            // 이전 파일을 연 사용자의 비행 전환, 리듬 분석과 편집 이력은 그대로 검증한다.
            await manager.LoadLevel("$Stage1-2");
            await Frames();
            Check(manager.Chart.Hits.Length == 382, "원본 1-2 입력 수");
            Check(manager.currentLevel.musicPath == "$Stage_1_2", "원본 1-2의 예전 음원 유지");
            await CheckTileReplacement(manager, samplePng);
            await Press(root.Q<Button>("LevelMenuSelector"));
            await Press(Find(root, "역할별 비행으로 전환"));
            await Press(root.Q<Button>("AnalysisSelector"));
            await Press(root.Q<Button>("AnalysisTempo"));
            Check(root.Q<Button>("OriginalGrid") == null, "다른 곡에 진군곡의 기준을 남기지 않음");
            await Press(root.Q<Button>("AnalysisDraft"));
            await UniTask.WaitUntil(() => Find(root, "분석 취소") == null);
            await Frames();
            root.Query<TextField>().ToList().First(f => f.label == "시작 박").value = "64";
            await Frames();
            Check(manager.LoopStart == 64 && manager.LoopEnd == 96, "8마디 자동 선택");
            await Press(Find(root, "선택 범위의 초안 만들기"));
            Target Generated(float beat) => manager.Chart.Hits.Single(t => t.Note.HitBeat == beat);
            DropdownField DartMenu() => root.Query<DropdownField>().ToList().Single(f => f.label == "속공 간격");
            TextField FlightInput() => root.Query<TextField>().ToList().Single(f => f.name == "DraftCutTime");
            Check(Generated(93.5f).Path == Flight.Dart && Generated(79.5f).Path != Flight.Dart, "끝박 속공과 긴 방어 앞 여백");
            DartMenu().value = "넣지 않음";
            await Frames();
            Check(Generated(93.5f).Path != Flight.Dart && manager.isPlaying, "속공을 끈 뒤 초안 재생");
            manager.Pause();
            FlightInput().value = "1100";
            await Frames();
            Check(Mathf.Abs(manager.Chart.Clock.Duration(93.5f - Generated(93.5f).Lead, 93.5f) - 1.1f) < .001f
                && !manager.isPlaying, "초안의 속도만 조절하고 정지 유지");
            FlightInput().value = "730";
            await Frames();
            DartMenu().value = "4마디마다";
            await Frames();
            Check(Generated(93.5f).Path == Flight.Dart && Generated(80).Note.EndBeat == 81.5f,
                "속공 재적용과 긴 방어 유지");
            manager.SeekBeat(95.5f);
            manager.Play();
            await Frames();
            manager.Pause();
            await Press(Find(root, "선택 구간에 적용"));
            await Frames();
            var draftTimeline = root.Q("Timeline");
            Check(Mathf.Abs(manager.currentBeat - 64f) < .01f &&
                draftTimeline.worldBound.Contains(draftTimeline.Q("Playhead").worldBound.center),
                "뒷부분까지 미리 듣고 적용해도 첫 박의 재생선 표시");
            Check(manager.Chart.Hits.Count(t => t.Note.HitBeat >= 64 && t.Note.HitBeat < 96) == 17, "생성한 입력 수");
            await SelectGeneratedHold(manager, root);
            await Press(root.Q<Button>("Undo"));
            Check(manager.Chart.Hits.Length == 382, "초안 취소");
            await Press(root.Q<Button>("Redo"));
            var hold = manager.Chart.Hits.Single(t => t.Note.HitBeat == 80);
            Check(hold.Note.IsHold && hold.Note.EndBeat == 81.5f, "긴 방어 재적용");
            Debug.Log("[BeatMonster] 1-2 분석, 48타에서 17타로 교체, 실행 취소와 다시 실행 통과");

            manager.Pause();
            manager.Loop = manager.player.autoPlay = false;
            manager.SetRate(.5f);
            root.Q("Timeline").Focus();
            await Frames();

            // 키를 누르지 않아도 이전 프레임에 타격음이 예약돼 있어야 한다.
            var hilt = Resources.Load<AudioClip>("BeatFoley/Hilt");
            int Reserved() => SoundManager.instance.GetComponents<AudioSource>().Count(s => s.enabled && s.clip == hilt);
            manager.SeekBeat(79.84f);
            manager.Play();
            await Frames(2);
            Check(hold.State == HitState.Waiting && Reserved() == 1, "긴 방어를 누르기 전 접촉음 1회 예약");
            manager.Pause();
            Check(Reserved() == 0, "일시정지에서 이전 예약 취소");
            manager.Play();
            await Frames(2);
            Check(Reserved() == 1, "이어 재생 시 중복 없이 다시 예약");
            manager.SeekBeat(74);
            Check(Reserved() == 0, "다른 박으로 이동하면 이전 접촉음 취소");
            manager.Pause();
            Debug.Log("[BeatMonster] 직접 입력 전 타격음 예약, 정지, 재개, 탐색 통과");

            manager.SeekBeat(80);
            manager.Play();
            await UniTask.WaitUntil(() => !manager.WaitingForOutput);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
            manager.Pause();
            var practice = manager.Practice;
            Check(hold.State == HitState.Missed && practice.Latest?.ReleasedEarlyMs > 0, "같은 프레임에 놓은 방어");
            manager.SeekBeat(80);
            var editorInputSettings = InputSystem.settings;
            await Press(root.Q<Button>("PlayInGameButton"));
            manager = await Loaded(false);
            Check(InputSystem.settings.disableRedundantEventsMerging, "전투에서 클릭과 이동 시각 분리");
            Check(manager.IsTesting && manager.Practice == practice, "테스트 전투 연주 기록 연결");
            await UniTask.Delay(750);
            manager.Pause();
            manager.SetRate(.5f);
            manager.SeekBeat(80);
            manager.Play();
            await UniTask.WaitUntil(() => !manager.WaitingForOutput);
            var screen = InputSystem.AddDevice<Touchscreen>();
            void Touch(int id, float x, TouchPhase phase)
            {
                InputSystem.QueueStateEvent(screen, new TouchState
                {
                    touchId = id, position = new Vector2(x * Screen.width, .45f * Screen.height),
                    phase = phase, pressure = phase == TouchPhase.Ended ? 0 : 1
                });
            }
            Touch(1, .25f, TouchPhase.Began);
            await Frames();
            Touch(2, .75f, TouchPhase.Began);
            await Frames();
            Touch(2, .75f, TouchPhase.Ended);
            await Frames();
            Check(manager.Session.Holding != null, "다른 손가락을 뗐을 때 방어 유지");
            var gui = Object.FindAnyObjectByType<GameViewGUI>();
            gui.OpenPauseWindow();
            await Frames();
            Touch(1, .25f, TouchPhase.Ended);
            await Frames();
            gui.ClosePauseWindow();
            Touch(3, .25f, TouchPhase.Began);
            await UniTask.WaitUntil(() => manager.currentBeat > 81.6f);
            Touch(3, .25f, TouchPhase.Ended);
            await Frames();
            manager.Pause();
            InputSystem.RemoveDevice(screen);
            Check(practice.Latest is { Hold: true, LastMiss: false }, "다시 잡은 방어의 반격");
            var count = practice.Count;
            gui.OpenPauseWindow();
            await Frames();
            await Press(gui.GetComponent<UIDocument>().rootVisualElement.Q<Button>("LevelEditorBtn"));
            manager = await Loaded(true);
            Check(InputSystem.settings == editorInputSettings, "편집기 복귀 후 입력 설정 복원");
            Check(manager.Practice == practice && practice.Count == count && count >= 2, "복귀 후 연주 기록");
            Check(Mathf.Abs(manager.currentBeat - 80) < .001f && EditorRoot().Q<Button>("Undo").enabledInHierarchy,
                "복귀 후 커서와 이력");
            if (Environment.GetCommandLineArgs().Contains("-beatMonsterAudio"))
            {
                await CheckSoundPreview(manager);
                // 마우스가 없는 환경에서도 같은 키 입력으로 전투할 수 있어야 한다.
                SceneTransitionData.levelData = SkillSample(await LevelFiles.Read("$Chapters/MushroomDuel"));
                BeatMonsterAudioChecks.AddCues(SceneTransitionData.levelData);
                SceneTransitionData.testingLevel = true;
                SceneTransitionData.previewStartBeat = 0;
                await SceneManager.LoadSceneAsync("GameScene");
                manager = await Loaded(false);
                await BeatMonsterAudioChecks.Compare(manager, Keyboard.current);
                await CheckRepeatedKeys(manager, Keyboard.current);
                await CheckChords(manager, Keyboard.current);
                await CheckHeldSounds(manager, Keyboard.current);
                await CheckBracedCuts(manager, Keyboard.current);
                await CheckPlayerHearts(manager);
                await CheckFutureNotes(manager);
            }
            SceneTransitionData.testingLevel = false;
            SceneTransitionData.previewStartBeat = 0;
            await CheckTutorials(keyboard);
            await CheckStageButtons();
            if (Environment.GetCommandLineArgs().Contains("-beatMonsterAudio")) await CheckCalibration(Keyboard.current);
            Check(_errors == 0, $"Play Mode 콘솔 오류 {_errors}건");
            Debug.Log("[BeatMonster] PASS   Play Mode");
            Finish(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            Finish(1);
        }
        finally
        {
            Application.logMessageReceived -= CountErrors;
        }
    }

    private static async UniTask CheckCalibration(Keyboard keyboard)
    {
        var before = GameSettings.settings;
        await SceneManager.LoadSceneAsync("CalibrationScene");
        await UniTask.WaitUntil(() => Object.FindAnyObjectByType<CalibrationManager>()).Timeout(TimeSpan.FromSeconds(10));
        var meter = Object.FindAnyObjectByType<CalibrationManager>();
        var root = BeatMonsterChecks.ActiveObjects<UIDocument>().Select(d => d.rootVisualElement)
            .First(r => r.Q("OffsetLabel") != null);
        var status = root.Q<Label>("OffsetLabel");
        var slider = root.Q<SliderInt>("Adjust");
        await UniTask.WaitUntil(() => status.text.Contains("기다려") || status.text.Contains("현재 보정값"))
            .Timeout(TimeSpan.FromSeconds(10));
        async UniTask Keys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            await Frames(2);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(2);
        }

        await Keys(Key.Digit2);
        Check(root.Q("Bluetooth").ClassListContains("active") && slider.lowValue == 0, "키보드로 무선 보정 선택");
        if (before.Sound > 0)
        {
            await UniTask.Delay(970, true);
            await Keys(Key.Space);
            Check(status.text.Contains("8번 중 1번"), "무선 보정음을 들은 뒤 키 한 번만 집계   " + status.text);
            meter.SendMessage("DeviceChanged", true);
            await Frames();
            Check(status.text.Contains("기다려"), "출력 장치 변경 후 이전 표본 제거");
        }
        await Press(root.Q<Button>("Manual"));
        slider.value = 394;
        await Keys(Key.LeftShift, Key.RightArrow);
        Check(slider.value == 395, "Shift로 1 ms 조절");
        await Keys(Key.LeftArrow);
        Check(slider.value == 385, "방향키로 10 ms 조절");
        meter.SendMessage("DeviceChanged", true);
        await Frames();
        Check(slider.value == 385 && root.Q("Apply").resolvedStyle.display == DisplayStyle.Flex,
            "직접 맞춘 도중 출력 장치가 바뀌어도 임시 값 유지");
        await Press(root.Q<Button>("Wired"));
        Check(slider.lowValue == -AudioCalibration.LimitMs && root.Q("Wired").ClassListContains("active"),
            "기본 출력은 음수 보정 허용");
        Check(GameSettings.settings.Equals(before), "적용 전에 보정값과 장치 선택 보존");
        Debug.Log("[BeatMonster] 보정 키 입력, 출력 변경 알림, 1 ms 조절과 기본 출력 복귀 통과");
    }

    private static async UniTask CheckTutorials(Keyboard keyboard)
    {
        var levels = StageCatalog.Read().SelectMany(w => w.stages).Select(s => s.ReadLevel())
            .Where(l => l.events.Any(e => e.kind == CueKind.Tutorial)).ToArray();
        // 실제 진행도와 분리한 복사본에서 재입장까지 확인한다.
        foreach (var level in levels) level.levelUuid = Guid.NewGuid().ToString();
        SceneTransitionData.levelData = levels[0];
        await SceneManager.LoadSceneAsync("GameScene");
        var game = await Loaded(false);
        var gui = Object.FindAnyObjectByType<GameViewGUI>();
        var root = gui.GetComponent<UIDocument>().rootVisualElement;
        var keys = root.Q("TutorialKeys");
        VisualElement[] VisibleMarks() => keys.Children().Where(mark => mark.visible &&
            keys.resolvedStyle.display == DisplayStyle.Flex).ToArray();
        string KeyNames() => string.Concat(VisibleMarks().Select(mark => mark.Q<Label>(className: "lesson-key").text));
        var shown = 0;
        try
        {
            foreach (var level in levels)
            {
                await game.LoadLevel(level);
                game.Pause();
                game.player.autoPlay = false;
                var music = game.GetComponents<AudioSource>().First(s => s.clip == game.MusicClip);
                if (level.bossId == "RiverSerpent")
                {
                    // 첫 분열탄은 이미 익힌 베기 두 번만으로 넘긴다. 뒤에 나오는 버티기만 안내한다.
                    game.SeekBeat(22.75f);
                    game.Play();
                    var interrupted = false;
                    await UniTask.WaitUntil(() =>
                    {
                        interrupted |= game.WaitingForTutorial || !Mathf.Approximately(music.pitch, 1) ||
                            keys.resolvedStyle.display == DisplayStyle.Flex;
                        return interrupted || game.currentBeat > 24.5f;
                    }).Timeout(TimeSpan.FromSeconds(3));
                    Check(!interrupted && game.isPlaying, "분열탄 두 발은 안내와 감속 없이 통과");
                    game.Pause();
                }
                foreach (var cue in game.Chart.Cues.Where(e => e.kind == CueKind.Tutorial))
                {
                    var target = game.Chart.TargetWithId(cue.ownerId);
                    game.SeekBeat(cue.TriggerBeat - .05f);
                    game.Play();
                    var slowed = false;
                    await UniTask.WaitUntil(() =>
                    {
                        slowed |= game.isPlaying && music.pitch < .7f;
                        return game.WaitingForTutorial || game.currentBeat > target.Note.HitBeat;
                    }).Timeout(TimeSpan.FromSeconds(4));
                    await Frames();
                    Check(slowed && game.WaitingForTutorial && !game.isPlaying &&
                          Mathf.Abs(target.HitSeconds - game.currentPlayTime - .035f) < .001f, cue.id + " 판정 직전 감속과 정지");
                    var expected = cue.id == "learn-brace" ? "FJJ" : target.Note.IsGuard ? "F" : "J";
                    var marks = VisibleMarks();
                    Check(KeyNames() == expected && root.Q<Label>("CombatHelp").text == cue.text,
                        $"{cue.id} 보이는 탄마다 키 하나씩, 예상 {expected}, 실제 {KeyNames()}");
                    foreach (var mark in marks)
                    {
                        var key = mark.Q<Label>(className: "lesson-key");
                        var action = mark.Q<Image>(className: "lesson-action");
                        var hold = mark.Q<Label>(className: "lesson-hold");
                        var isHold = mark == marks[0] && target.Note.IsHold;
                        var tint = (Color32)action.tintColor;
                        var bands = mark.Q(className: "lesson-bands");
                        Check((bands.resolvedStyle.display == DisplayStyle.Flex) == isHold &&
                              ((Color32)key.resolvedStyle.backgroundColor).Equals(tint) &&
                              (isHold ? tint.r > tint.g && tint.b > tint.r :
                                  key.text == "F" ? tint.g > tint.r && tint.b > tint.g : tint.r > tint.b),
                            cue.id + " 베기는 금빛, 방어는 파랑, 버티기는 보라색 두 줄 방패");
                        Check(root.worldBound.Overlaps(mark.worldBound) &&
                              !root.Q("PlayerHearts").worldBound.Overlaps(mark.worldBound) &&
                              marks.All(m => m == mark || !m.worldBound.Overlaps(mark.worldBound)) &&
                              key.worldBound.center.y < action.worldBound.center.y, cue.id + " 각 키 아래에 아이콘 표시");
                        Check((hold.resolvedStyle.display == DisplayStyle.Flex) == isHold &&
                              (!isHold || hold.text == "꾹 누르세요!" && key.worldBound.xMax < hold.worldBound.xMin &&
                                  Mathf.Abs(key.worldBound.center.y - hold.worldBound.center.y) < 4),
                            cue.id + " 버티는 키 오른쪽에 별도 안내");
                    }
                    if (shown++ == 0)
                    {
                        gui.OpenPauseWindow();
                        await Frames();
                        Check(keys.resolvedStyle.display == DisplayStyle.None, "일시정지 창에서 안내 숨김");
                        gui.ClosePauseWindow();
                        await Frames();
                        Check(game.WaitingForTutorial && !game.InputDown(true) && game.Hearts == 3, "틀린 키로 안내 해제 금지");
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F, Key.J));
                        await Frames();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        await Frames();
                        Check(game.WaitingForTutorial && target.State == HitState.Waiting, "동시 입력으로 안내 해제 금지");
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(target.Note.IsGuard ? Key.F : Key.J));
                    await UniTask.WaitUntil(() => !game.WaitingForTutorial).Timeout(TimeSpan.FromSeconds(2));
                    Check(game.isPlaying && target.State == (target.Note.IsHold ? HitState.Holding : HitState.Hit)
                          && target.Judgement == JudgementType.Perfect && Mathf.Approximately(music.pitch, 1),
                          cue.id + " 한 번 눌러 판정하고 원래 속도로 복귀");
                    await Frames(2);
                    if (cue.id == "learn-cut") Check(KeyNames() == "", "첫 깃살 뒤의 연타에는 키 표시 없음");
                    if (cue.id == "learn-brace")
                    {
                        Check(KeyNames() == "JJ" && game.Session.Holding == target, "받친 뒤 매듭에만 두 키 표시");
                        foreach (var cut in game.Chart.Hits.Where(t => t.BracedBy == target))
                        {
                            await UniTask.WaitUntil(() => game.currentPlayTime >= cut.HitSeconds - .03f)
                                .Timeout(TimeSpan.FromSeconds(2));
                            Check(game.InputDown(false) && cut.State == HitState.Hit, "매듭 베기");
                            await Frames();
                            Check(KeyNames().Length == game.Chart.Hits.Count(t => t.BracedBy == target && t.State == HitState.Waiting),
                                "남은 매듭에만 안내 유지");
                        }
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames();
                    game.Pause();
                }
            }
            await game.LoadLevel(levels[0]);
            game.Pause();
            game.SeekBeat(2);
            game.Play();
            await UniTask.WaitUntil(() => game.currentBeat > 4 || game.WaitingForTutorial).Timeout(TimeSpan.FromSeconds(4));
            Check(!game.WaitingForTutorial && keys.resolvedStyle.display == DisplayStyle.None && shown == 4,
                "다시 들어가면 안내 없이 연주");
            Debug.Log($"[BeatMonster] 안내 {shown}개 감속, 정지, 입력, 재입장 통과");
        }
        finally
        {
            game.Pause();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            foreach (var level in levels)
            foreach (var cue in level.events.Where(e => e.kind == CueKind.Tutorial))
                PlayerPrefs.DeleteKey($"BeatMonster.Tutorial.{level.levelUuid}.{cue.id}");
            PlayerPrefs.Save();
        }
    }

    private static async UniTask CheckStageButtons()
    {
        SceneTransitionData.currentWorldIndex = 0;
        SceneTransitionData.currentStageIndex = 0;
        await SceneManager.LoadSceneAsync("StageSelectScene");
        var menu = Object.FindAnyObjectByType<StageSelectSceneManager>();
        await UniTask.WaitUntil(() => !menu.loadingScreenGUI.IsVisible).Timeout(TimeSpan.FromSeconds(10));
        await UniTask.Delay(350, true);
        var docs = BeatMonsterChecks.ActiveObjects<UIDocument>();
        var ui = docs.Single(d => d.rootVisualElement?.Q("StageSteps") != null);
        var root = ui.rootVisualElement;
        var enter = docs.Single(d => d.rootVisualElement?.Q("StageEnterBtn") != null);
        Check(root.Q("Gradient").pickingMode == PickingMode.Ignore, "선곡 배경은 클릭을 받지 않음");
        var target = ui.panelSettings.targetTexture;
        foreach (var (w, h) in new[] { (640, 360), (800, 480), (1024, 768), (720, 960), (1920, 1080) })
        {
            var texture = RenderTexture.GetTemporary(w, h, 24);
            try
            {
                ui.panelSettings.targetTexture = texture;
                await Frames(8);
                var bounds = root.worldBound;
                var tabs = root.Q("WorldTabs");
                Check(tabs.childCount == 4, "지역 네 곳");
                foreach (var tab in tabs.Children())
                {
                    var rect = tab.worldBound;
                    Check(rect.xMin >= bounds.xMin && rect.xMax <= bounds.xMax && root.panel.Pick(rect.center) == tab,
                        $"{w}×{h} 지역 탭 {((Button)tab).text} 클릭");
                }
                foreach (var name in new[] { "PrevStageBtn", "NextStageBtn", "GoToTitleBtn" })
                {
                    var button = root.Q(name);
                    var center = button.worldBound.center;
                    Check(bounds.Contains(center) && root.panel.Pick(center) == button, $"{w}×{h} {name} 클릭");
                }
                // 전투 시작은 보스와 같은 월드 공간에 있다. 그 위에 화면 UI가 겹치면 안 된다.
                var start = enter.rootVisualElement.Q<Button>("StageEnterBtn");
                var point = Camera.main.WorldToViewportPoint(enter.transform.TransformPoint(start.worldBound.center));
                var pos = bounds.position + Vector2.Scale(bounds.size, new Vector2(point.x, 1 - point.y));
                Check(bounds.Contains(pos) && root.panel.Pick(pos) == null, $"{w}×{h} 전투 시작 클릭 통과");
            }
            finally
            {
                ui.panelSettings.targetTexture = target;
                RenderTexture.ReleaseTemporary(texture);
            }
        }
        await Frames(6);
        var keyboard = Keyboard.current;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftAlt, Key.Enter));
        await Frames(2);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Frames(3);
        Check(menu && !menu.loadingScreenGUI.IsVisible, "Alt+Enter로 전투가 시작되지 않음");
        await Press(root.Q("WorldTabs")[2] as Button);
        Check(menu.currentWorldIndex == 2 && menu.currentStageIndex == 0 &&
            root.Q<Label>("WorldNameLabel").text.Contains("북소리 초소"), "야영지로 이동");
        await Press(root.Q("StageSteps")[3] as Button);
        using (var click = ClickEvent.GetPooled())
        {
            click.target = root.Q("NextStageBtn");
            root.Q("NextStageBtn").SendEvent(click);
        }
        await Frames();
        Check(menu.currentWorldIndex == 3 && menu.currentStageIndex == 0, "야영지에서 성문으로 이동");
        using (var click = ClickEvent.GetPooled())
        {
            click.target = root.Q("PrevStageBtn");
            root.Q("PrevStageBtn").SendEvent(click);
        }
        await Frames();
        Check(menu.currentWorldIndex == 2 && menu.currentStageIndex == 3 &&
            root.Q<Label>("MusicNameLabel").text.Contains("The Evil One"), "던컨의 성 앞 다리로 복귀");
        await Press(enter.rootVisualElement.Q<Button>("StageEnterBtn"));
        await UniTask.WaitUntil(() => SceneManager.GetActiveScene().name == "GameScene").Timeout(TimeSpan.FromSeconds(10));
        var game = await Loaded(false).Timeout(TimeSpan.FromSeconds(15));
        Check(game.currentLevel.bossId == "SiegeTurtle" && game.BossName == "포대장 던컨" &&
              game.currentLevel.musicPath == "$HydroEvil",
            "전투 시작 후 포대장 던컨과 전투곡 확인");
        Debug.Log("[BeatMonster] 선곡 버튼 5개 해상도, 야영지와 성문 왕복, 포대장 던컨 전투 시작 통과");
    }

    private static async UniTask CheckPauseMenu(GameViewGUI gui, LevelManager game, VisualElement root)
    {
        var menu = root.Q("PauseWindow");
        var settings = GameSettings.settings;
        var music = menu.Q<SliderInt>("MusicGain");
        var effects = menu.Q<SliderInt>("SoundGain");
        gui.OpenPauseWindow();
        await UniTask.Delay(300, true);
        Check(game.BlockGameInput && !game.isPlaying && menu.Q("Miss") == null && root.Q("Finisher") == null,
            "일시정지에 체력 변경이나 남은 타수 없음");
        Check(music.value == settings.Music && effects.value == settings.Sound, "타이틀과 일시정지 음량 공유");
        var mixer = SoundManager.instance.sfxGroup.audioMixer;
        var beat = game.currentBeat;
        music.value = 0;
        effects.value = 100;
        await Frames();
        Check(mixer.GetFloat("BGM", out var bgm) && bgm <= -79 && mixer.GetFloat("SFX", out var sfx) &&
            Mathf.Abs(sfx + 8) < .05f, "음악만 음소거");
        music.value = 100;
        effects.value = 0;
        await Frames();
        Check(mixer.GetFloat("BGM", out bgm) && Mathf.Abs(bgm + 8) < .05f &&
            mixer.GetFloat("SFX", out sfx) && sfx <= -79 && Mathf.Approximately(beat, game.currentBeat),
            "효과음만 음소거하고 정지한 박 유지");
        music.value = settings.Music;
        effects.value = settings.Sound;
        await Press(menu.Q<Button>("Restart"));
        Check(game.isPlaying && !game.BlockGameInput && game.Hearts == 3 && game.currentBeat < 0 &&
            game.currentLevelPlayerData.missCount == 0, "일시정지에서 처음부터");
        game.Pause();
    }

    private static async UniTask CheckChords(LevelManager game, Keyboard keyboard)
    {
        await game.LoadLevel("$Chapters/WarDrums");
        game.Pause();
        game.player.autoPlay = false;
        game.SetRate(1);
        game.Session.Timing = TimingMode.Relaxed;
        var screen = InputSystem.AddDevice<Touchscreen>();
        var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        var pos = new Vector2(.45f * Screen.width, .48f * Screen.height);
        void Fingers(TouchPhase phase)
        {
            for (var id = 1; id <= 2; id++)
                InputSystem.QueueStateEvent(screen, new TouchState
                {
                    touchId = id, position = new Vector2((id - .5f) * .5f * Screen.width, pos.y),
                    phase = phase, pressure = phase == TouchPhase.Ended ? 0 : 1
                });
        }

        async UniTask TryKeys(int beat, Action down, string label, bool success = false)
        {
            game.GotoCheckpoint();
            game.SeekBeat(beat);
            var before = game.Session.HitCount;
            var misses = game.currentLevelPlayerData.missCount;
            var target = game.Chart.Hits[before];
            game.Play();
            await UniTask.WaitUntil(() => !game.WaitingForOutput);
            down();
            await UniTask.Delay(53, true);
            game.Pause();
            var empty = target.Note.HitBeat != beat;
            var loss = success || empty ? 0 : 1;
            Check(target.State == (empty ? HitState.Waiting : success ? HitState.Hit : HitState.Missed) &&
                game.Session.HitCount == before + (success ? 1 : 0) && game.Hearts == 3 - loss &&
                game.currentLevelPlayerData.missCount == misses + loss &&
                game.Session.Holding == null && game.Chart.Hits[before + 1].State == HitState.Waiting,
                $"{label} {beat}박 {target.State} 하트 {game.Hearts}");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pos });
            await Frames(2);
            // 한 화면에 25ms 차이를 재현한다. 프레임이 빨라도 앞선 해제보다 두 입력이 나중이어야 한다.
            await UniTask.Delay(30, true);
        }

        void Both() => InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J, Key.F));
        void Pair(Key start, double gap)
        {
            var now = Time.realtimeSinceStartupAsDouble;
            Check(now - gap > keyboard.lastUpdateTime, "두 입력 모두 직전 키 해제 이후");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(start), now - gap);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J, Key.F), now);
        }

        try
        {
            await TryKeys(24, Both, "베기와 방어를 함께 누름");
            await TryKeys(26, () => Pair(Key.J, .007), "J 다음 F");
            await TryKeys(27, () => Pair(Key.F, .008), "F 다음 J");
            await TryKeys(24, () => InputSystem.QueueStateEvent(mouse, new MouseState { position = pos, buttons = 3 }),
                "마우스 양쪽");
            await TryKeys(26, () => Fingers(TouchPhase.Began), "양손 터치");
            Fingers(TouchPhase.Ended);
            await Frames(2);
            await TryKeys(24, () => Pair(Key.J, .0149), "동시 입력 경계 안", false);
            await TryKeys(24, () => Pair(Key.F, .0151), "방어를 헛누른 뒤 베기", true);
            await TryKeys(26, () => Pair(Key.J, .0151), "헛벤 뒤 방어", true);
            await TryKeys(24, () => Pair(Key.J, .025), "같은 프레임의 다른 시각", true);
            await TryKeys(28, Both, "판정할 탄이 없는 구간");
            await TryKeys(24, () =>
            {
                // 이미 처리된 해제보다 앞선 입력은 기기 상태에도 반영되지 않는다.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J), keyboard.lastUpdateTime - .05);
                Both();
            }, "늦게 도착한 과거 입력 뒤에 두 키를 함께 누름");
        }
        finally
        {
            InputSystem.RemoveDevice(screen);
        }
        Debug.Log("[BeatMonster] 동시 입력은 한 번 실패, 빈 박, 14.9ms와 15.1ms 경계, 마우스와 양손 터치 통과");
    }

    private static async UniTask CheckBracedCuts(LevelManager game, Keyboard keyboard)
    {
        foreach (var (map, beat, count) in new[]
                 {
                     ("GearHeart", 20, 1), ("SilkRoad", 24, 2), ("SiegeBridge", 48, 2),
                     ("Gatekeeper", 17, 2), ("BellThirteen", 72, 2)
                 })
        {
            await game.LoadLevel(SkillSample(await LevelFiles.Read("$Chapters/" + map)));
            game.Pause();
            game.SetRate(1);
            game.player.autoPlay = false;
            var brace = game.Chart.Hits.Single(t => t.Note.IsHold && t.Note.HitBeat == beat);
            var joints = game.Chart.Hits.Where(t => t.BracedBy == brace).ToArray();
            Check(joints.Length == count, map + " 베는 위치");
            game.SeekBeat(beat);
            game.Play();
            await UniTask.WaitUntil(() => !game.WaitingForOutput);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            foreach (var cut in joints)
            {
                await UniTask.WaitUntil(() => game.currentPlayTime >= cut.HitSeconds - .045f);
                var struckAt = Time.realtimeSinceStartupAsDouble;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F, Key.J), struckAt);
                await Frames(2);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                await Frames(1);
                // 높은 프레임률에서도 두 키의 시각을 비교할 시간은 보장한다.
                if (cut.State == HitState.Waiting)
                {
                    Debug.Log($"[BeatMonster] {map} 베기 확인 전 세 프레임 경과 {(Time.realtimeSinceStartupAsDouble - struckAt) * 1000:F1}ms");
                    await UniTask.WaitUntil(() => cut.State != HitState.Waiting || Time.realtimeSinceStartupAsDouble - struckAt > .055);
                }
                Check(cut.State == HitState.Hit && game.Session.Holding == brace,
                    $"{map} F를 누른 채 J, 베기 {cut.State}, 방어 {brace.State}");
                Check(Mathf.Abs(game.BeatToPlayTime(cut.InputBeat) - cut.HitSeconds) < .09f,
                    map + " 처음 누른 시각으로 베기");
            }
            await UniTask.WaitUntil(() => game.currentPlayTime >= brace.EndSeconds + .008f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(2);
            Check(brace.State == HitState.Hit && game.Hearts == 3 && game.Session.Combo == count + 1,
                map + " 사슬과 베기 별도 집계");
            game.Pause();
        }
        Debug.Log("[BeatMonster] 집게, 독침, 작살, 철창, 왕의 사슬을 버티며 키보드로 한 번과 두 번 베기 통과");
    }

    private static async UniTask CheckPlayerHearts(LevelManager game)
    {
        await game.LoadLevel("$Chapters/SlimeRush");
        game.Pause();
        game.player.autoPlay = false;
        game.SetRate(1);
        var gui = Object.FindAnyObjectByType<GameViewGUI>();
        var root = gui.GetComponent<UIDocument>().rootVisualElement;
        var hearts = root.Q("PlayerHearts");
        int Filled() => hearts.Children().Count(h => !h.ClassListContains("empty"));
        await Frames();
        Check(game.Hearts == 3 && hearts.childCount == 3, "전투 시작 시 하트 세 개");
        Check(game.UsesHearts && Filled() == 3 && hearts.worldBound.width > 0, "체력 표시");
        var start = hearts.worldBound.center;
        Check(start.x < root.worldBound.width * .3f && start.y > root.worldBound.height * .25f &&
            !hearts.worldBound.Overlaps(root.Q("BossBarOutline").worldBound), "하트는 플레이어 머리 위");
        await CheckPauseMenu(gui, game, root);
        async UniTask WaitFor(Func<bool> condition) =>
            await UniTask.WaitUntil(condition).Timeout(TimeSpan.FromSeconds(8));

        // 30박에 한 번 놓치고 32박의 깃발을 지난다. 32박과 33박도 놓치면 32박부터 다시 받는다.
        game.SeekBeat(30);
        game.Play();
        await WaitFor(() => game.CheckpointBeat == 32);
        Check(game.Hearts == 2 && Filled() == 2, "체크포인트를 지나도 남은 하트 유지");
        await WaitFor(() => game.Hearts == 1);
        Check(game.currentLevelPlayerData.missCount == 2 && Filled() == 1, "두 번째 실수");
        await WaitFor(() => game.Hearts == 0);
        var struckAt = game.currentPlayTime;
        Check(game.currentBeat >= 33 && game.currentLevelPlayerData is { missCount: 3, respawnCount: 0 } &&
            !game.Reviving && !game.InputDown(false), "마지막 피격 중에는 다음 탄을 받지 않음");
        game.Pause();
        await UniTask.Delay(280, true);
        Check(game.currentPlayTime == struckAt && game.Hearts == 0 && !game.Reviving, "일시정지하면 마지막 피격 유지");
        game.Play();
        await WaitFor(() => game.currentPlayTime > struckAt + .055f);
        Check(game.Hearts == 0 && game.currentBeat > 33, "피격 동작 중 곡 진행");
        await WaitFor(() => game.currentLevelPlayerData.respawnCount == 1);
        game.Pause();
        await Frames();
        Check(game.Reviving && Filled() == 0 && game.currentBeat < 28 && game.currentLevelPlayerData.missCount == 3 &&
            root.Q<Label>("ReviveMessage").ClassListContains("appear") &&
            root.Q<Label>("CheckpointLabel").resolvedStyle.visibility == Visibility.Hidden,
            "하트를 모두 잃은 뒤 일시정지하면 복귀 안내만 보임");
        Check(game.Session.Next()?.Note.HitBeat == 32 && game.Session.Combo == 0, "체크포인트의 첫 탄 다시 받기");
        var takeoff = hearts.worldBound.center;
        var retryTime = game.currentPlayTime;
        await Frames(5);
        Check((takeoff - hearts.worldBound.center).sqrMagnitude < .1f, "정지 중 복귀 동작과 하트 고정");
        game.Play();
        await WaitFor(() => game.currentPlayTime >= retryTime + .25f);
        Check(game.Mix.ReduceMotion || hearts.worldBound.center.y < takeoff.y - 10, "복귀 중 하트가 몸을 따라 올라감");
        await WaitFor(() => game.currentBeat >= 29);
        Check(Filled() == 3 && game.Hearts == 3 && !game.Reviving, "네 박 예비음에 맞춰 하트 회복");
        await WaitFor(() => game.currentBeat >= 32);
        Check(game.InputDown(false), "복귀한 뒤 첫 박에 베기");
        game.Pause();
        Check(game.currentLevelPlayerData is { missCount: 3, respawnCount: 1 } && game.Session.Combo == 1,
            "이전 실수와 복귀 횟수 유지");

        game.Stop();
        Check(game.Hearts == 3 && game.CheckpointBeat == 0 && game.currentLevelPlayerData.missCount == 0, "처음부터 다시 연주");
        game.SeekBeat(26);
        game.Play();
        await WaitFor(() => game.currentLevelPlayerData.respawnCount == 1);
        game.Pause();
        Check(game.CheckpointBeat == 0 && game.currentBeat < -4 && game.Session.HitCount == 0,
            "첫 깃발 직전에 세 번째로 놓치면 곡 처음으로 복귀");
        Debug.Log("[BeatMonster] 하트 3개, 깃발 앞뒤 복귀, 첫 박과 누적 실수 통과");
    }

    // 시간 기준 대신 같은 박에 필요한 후보와 실제 생성된 오브젝트를 비교한다.
    private static async UniTask CheckFutureNotes(LevelManager game)
    {
        const float beat = 268.1f;
        var level = await LevelFiles.Read("$Chapters/BellThirteen");
        async UniTask<(int candidates, int actors, int renderers, int drawn)> Count(Level data)
        {
            await game.LoadLevel(data);
            game.Pause();
            game.SeekBeat(beat);
            game.Session.PreviewFrame(game.currentPlayTime, false);
            await Frames();
            var chart = game.Chart;
            var first = chart.FirstVisible(beat);
            var count = chart.Launches.Skip(first).TakeWhile(t => t.StartBeat <= beat).Count();
            var sprites = game.GetComponentsInChildren<SpriteRenderer>(true);
            return (count, game.GetComponentsInChildren<Transform>(true).Length, sprites.Length,
                sprites.Count(r => r.enabled && r.gameObject.activeInHierarchy));
        }

        var baseline = await Count(level);
        await CheckWeather(game, beat);
        var extended = level.Copy();
        for (var i = 0; i < 12000; i++)
            extended.pattern.Add(new Note { HitBeat = 500 + i * .35f, leadBeats = 2 });
        extended.pattern.Add(new Note { HitBeat = 5000, durationBeats = 1024, noteType = "Defend" });
        var stress = await Count(extended);
        Check(baseline.candidates > 0 && baseline.drawn > 0 && stress == baseline,
            $"다음 구간에 12,001개 추가 전후의 후보, 오브젝트, 렌더러, 표시 수   {baseline} / {stress}");
        Debug.Log($"[BeatMonster] 미래 노트 12,001개 추가 전후 일치   {baseline}");
    }

    private static async UniTask CheckWeather(LevelManager game, float beat)
    {
        var renderer = game.GetComponentsInChildren<MeshRenderer>(true)
            .Single(r => r.sharedMaterial && r.sharedMaterial.shader.name == "BeatMonster/WeatherInk");
        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        var vertices = mesh.vertices;
        var colors = mesh.colors32;
        Check(renderer.enabled && vertices.Length > 0, "날씨 입자를 한 묶음으로 표시");
        var muted = game.Mix.Muted;
        var still = game.Mix.ReduceMotion;
        try
        {
            game.Mix.Muted |= 1 << (int)CueTrack.Effects;
            await Frames();
            Check(!renderer.enabled, "효과를 끄면 날씨와 발밑 먼지도 사라짐");
            game.Mix.Muted = muted;
            game.SeekBeat(beat - 4);
            await Frames();
            Check(renderer.enabled && !mesh.vertices.SequenceEqual(vertices), "다른 박의 날씨");
            game.SeekBeat(beat);
            game.Session.PreviewFrame(game.currentPlayTime, false);
            await Frames();
            Check(vertices.SequenceEqual(mesh.vertices) && colors.SequenceEqual(mesh.colors32), "되감은 뒤 입자 위치와 색 재현");
            game.Mix.ReduceMotion = true;
            await Frames();
            var frozen = mesh.vertices;
            game.SeekBeat(beat + 1);
            await Frames();
            Check(frozen.Length > 0 && frozen.SequenceEqual(mesh.vertices), "움직임 줄이기에서 입자 고정");
            Debug.Log("[BeatMonster] 날씨 표시, 끄기, 되감기와 움직임 줄이기 통과");
        }
        finally
        {
            game.Mix.ReduceMotion = still;
            game.Mix.Muted = muted;
        }
    }

    // 실제 방어 키를 눌러야 소리가 시작되고 조기 해제, 정지, 구간 이동 때 꺼지는지 확인한다.
    private static async UniTask CheckHeldSounds(LevelManager game, Keyboard keyboard)
    {
        var cases = new[] {
            ("FirstSteps", 21, "ShaftDrag"), ("MushroomDuel", 28, "Grind"),
            ("StormRelay", 124, "ScaleCrackle"), ("GearHeart", 20, "ChainRattle"),
            ("SlimeRush", 60, "GelPull"), ("StillWater", 58.5f, "RiverRush"),
            ("SilkRoad", 24, "SilkPull"), ("BeaconHill", 47.5f, "Furnace"),
            ("WarDrums", 27, "Hooves"), ("MoonGarden", 4, "WingRush"),
            ("WaltzMeadow", 58, "ShaftDrag"), ("SiegeBridge", 48, "ChainRattle"),
            ("Gatekeeper", 27, "Hooves"), ("MirrorBall", 29.5f, "Grind"),
            ("BellThirteen", 27.5f, "BellRing"), ("StoneChain", 76, "StoneRoll")
        };
        foreach (var (level, beat, sound) in cases)
        {
            await game.LoadLevel(SkillSample(await LevelFiles.Read("$Chapters/" + level)));
            game.Pause();
            game.player.autoPlay = false;
            game.SeekBeat(beat);
            await Frames();
            var target = game.Chart.Hits.Single(t => t.Note.HitBeat == beat && t.Note.IsHold);
            game.Play();
            await UniTask.WaitUntil(() => !game.WaitingForOutput);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            await UniTask.WaitUntil(() => game.currentPlayTime >= target.HitSeconds + .12f);
            var source = game.GetComponents<AudioSource>().SingleOrDefault(s => s.loop && s.clip && s.clip.name == sound);
            Check(game.Session.Holding == target && source && source.isPlaying && source.volume > .06f,
                level + " 버티는 중 " + sound);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(2);
            Check(game.Hearts == (game.UsesHearts ? 2 : 3), level + " 긴 방어 조기 해제는 실수 한 번");
            Check(game.Session.Holding == null && !source.isPlaying && source.volume == 0,
                level + " 도중에 놓으면 마찰음 정지");
            game.Pause();
        }

        var volume = game.HitVolume;
        game.player.autoPlay = true;
        game.SeekBeat(76);
        game.Play();
        await UniTask.WaitUntil(() => game.currentBeat > 76.5f);
        var loop = game.GetComponents<AudioSource>().Single(s => s.loop && s.clip && s.clip.name == "StoneRoll");
        Check(loop.isPlaying, "바위를 받치는 동안 마찰음");
        var contact = game.Session.Holding;
        var atChange = game.currentPlayTime;
        var score = game.Session.HitCount;
        var hearts = game.Hearts;
        game.SendMessage("OutputChanged", true);
        await Frames(2);
        await UniTask.WaitUntil(() => !game.WaitingForOutput && game.currentPlayTime > atChange + .035f)
            .Timeout(TimeSpan.FromSeconds(3));
        Check(contact != null && game.Session.Holding == contact && loop.isPlaying, "장치 변경 뒤 같은 바위의 마찰음 복원");
        Check(game.Session.HitCount == score && game.Hearts == hearts,
            $"장치 변경 뒤 타수 {score} → {game.Session.HitCount}, 하트 {hearts} → {game.Hearts} 보존");
        game.Pause();
        var atPause = game.currentPlayTime;
        game.SendMessage("OutputChanged", false);
        await Frames(2);
        Check(!loop.isPlaying && !game.isPlaying && game.currentPlayTime == atPause, "일시정지 중 출력 재설정과 정지 위치 유지");
        game.Play();
        await UniTask.WaitUntil(() => game.currentBeat > 77);
        Check(loop.isPlaying && loop.timeSamples > loop.clip.frequency / 8, "이어 듣기에서 반복음 위치 복원");
        game.HitVolume = 0;
        await Frames(2);
        Check(!loop.isPlaying, "전투음이 0일 때 마찰음 정지");
        game.HitVolume = volume;
        await Frames(2);
        Check(loop.isPlaying, "전투음 복원");
        game.SeekBeat(74);
        Check(!loop.isPlaying, "다른 구간으로 옮길 때 마찰음 정지");
        game.SeekBeat(76);
        await UniTask.WaitUntil(() => game.currentBeat > 79.1f);
        Check(!loop.isPlaying && game.Session.Holding == null, "반격 후 마찰음 정지");
        game.Pause();
        Debug.Log($"[BeatMonster] 보스 {cases.Length}종의 긴 방어, 조기 해제, 정지와 재개, 음량, 탐색, 끝박 확인");
    }

    // 과수원 128박과 반 박 뒤의 방어가 모두 여유 판정 안에 들어오는 짧은 구간을 쓴다.
    // 두 입력이 같은 프레임에서 처리돼도 실제로 누른 횟수와 같아야 한다.
    private static async UniTask CheckRepeatedKeys(LevelManager game, Keyboard keyboard)
    {
        game.Pause();
        await game.LoadLevel("$Chapters/WaltzMeadow");
        game.Pause();
        game.SetRate(1);
        game.player.autoPlay = false;
        game.Session.Timing = TimingMode.Relaxed;
        var first = game.Chart.Hits.Single(t => t.Note.HitBeat == 128);
        var second = game.Chart.Hits.Single(t => t.Note.HitBeat == 128.5f);
        await Frames();
        for (var count = 1; count <= 2; count++)
        {
            game.SeekBeat(128);
            game.Play();
            await UniTask.WaitUntil(() => !game.WaitingForOutput);
            for (var i = 0; i < count; i++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            await UniTask.NextFrame(PlayerLoopTiming.LastUpdate);
            game.Pause();
            Check(first.State == HitState.Hit && second.State == (count == 2 ? HitState.Hit : HitState.Waiting),
                $"같은 프레임에서 F를 {count}번 누르고 뗐을 때 판정 횟수");
            await Frames();
        }
        Debug.Log("[BeatMonster] 한 프레임 안에서 같은 키를 한 번 누른 경우와 두 번 누른 경우 구분");
    }
}
