using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using _02.Scripts.Settings;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// 테스트 프레임워크를 설치하지 않아도 메뉴와 batchmode에서 같은 검사를 실행할 수 있다.
public static class BeatMonsterChecks
{
    private static int _checks;
    private static void Require(bool condition, string message)
    {
        _checks++;
        if (!condition) throw new InvalidDataException($"BeatMonster 검사 실패   {message}");
    }

    private static void Near(float actual, float wanted, string name, float tolerance = .0005f) =>
        Require(Mathf.Abs(actual - wanted) <= tolerance, $"{name}   {actual} != {wanted}");

    [MenuItem("Tools/BeatMonster/전투와 편집 검사")]
    public static void Run()
    {
        _checks = 0;
        Clock();
        Weather();
        VisibleRange();
        FlightAndMotion();
        ShortFlight();
        Calibration();
        Timing();
        Holding();
        Practice();
        FramePreview();
        SpriteCanvases();
        StageArt();
        ProjectileInk();
        LinkedLayers();
        StageFiles();
#if UNITY_STANDALONE_WIN
        WindowsPicker();
#endif
        FinishAndRetry();
        Feedback();
        BattleMovementChecks();
        CheckStageSounds();
        CheckSongChoices();
        Reactions();
        Document();
        PatternShelf();
        RhythmEditing();
        Spells();
        Range();
        OwnedEdits();
        Draft();
        MidiFormat();
        Production();
        Debug.Log($"[BeatMonster] PASS   {_checks} checks");
    }

    private static Level NewChart() => new() { defaultBpm = 120, formatVersion = 2 };

#if UNITY_STANDALONE_WIN
    private static void WindowsPicker()
    {
        // 실제 사용자 창을 띄우지 않고 네이티브 구조체, 유니코드와 확장자 처리를 검사한다.
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var type = typeof(SFB.StandaloneFileBrowserWindows);
        var dialog = type.GetNestedType("FileDialog", System.Reflection.BindingFlags.NonPublic);
        Require(dialog != null && System.Runtime.InteropServices.Marshal.SizeOf(dialog) == (IntPtr.Size == 8 ? 152 : 88),
            "Windows 파일 창 구조체의 크기");
        Require(!type.Assembly.GetReferencedAssemblies().Any(a => a.Name == "System.Windows.Forms" || a.Name == "Ookii.Dialogs"),
            "파일 창에 별도 데스크톱 라이브러리가 필요하지 않음");
        var filters = new[] { new SFB.ExtensionFilter("맵", ".json", "bmstage"), new SFB.ExtensionFilter("그림", "*.png") };
        var filter = type.GetMethod("Filter", flags);
        Require((string)filter.Invoke(null, new object[] { filters }) == "맵 (*.json;*.bmstage)\0*.json;*.bmstage\0그림 (*.png)\0*.png\0\0",
            "두 종류의 확장자와 목록 종료 문자");
        Require((string)filter.Invoke(null, new object[] { null }) == "모든 파일\0*.*\0\0", "파일 종류를 지정하지 않은 경우");
        string[] Paths(string list) => (string[])type.GetMethod("Paths", flags).Invoke(null, new object[] { list.ToCharArray() });
        const string folder = @"C:\리듬 작업\성문 앞";
        Require(Paths("\0").Length == 0 && Paths(folder + "\\눈.png\0\0").Single() == folder + "\\눈.png", "파일 선택 취소와 한글 경로");
        Require(Paths(folder + "\0노래 1.ogg\0노래 2.wav\0\0").SequenceEqual(new[] { folder + "\\노래 1.ogg", folder + "\\노래 2.wav" }),
            "한 폴더에서 여러 파일 선택");
        string Name(string name, string ext) => (string)type.GetMethod("SaveName", flags).Invoke(null, new object[] { name, ext });
        foreach (var ext in new[] { "png", "json", "bmstage" })
            Require(Name(folder, ext) == folder + "." + ext && Name(folder + ".JSON", ext) == folder + ".JSON" &&
                Name("", ext) == "", "저장 이름의 확장자 보존 " + ext);
    }
#endif

    internal static T[] ActiveObjects<T>() where T : UnityEngine.Object
    {
#if UNITY_6000_6_OR_NEWER
        return UnityEngine.Object.FindObjectsByType<T>();
#else
        return UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#endif
    }

    private static void Calibration()
    {
        var basic = new AudioCalibration(false, 98, 17);
        Require(basic.Tap(16.95, 1) && basic.OffsetMs == -50, "기본 출력의 음수 유지");
        Require(!basic.Tap(17.18, 1), "같은 클릭 중복 입력 제외");
        Require(!basic.Tap(17.62, 1), "예약 전 클릭 제외");
        var slow = new AudioCalibration(true, 98, 17);
        Require(!slow.Tap(16.95, 1) && !slow.Tap(18.13, 1), "블루투스의 측정 범위 밖 무시");
        var clicks = new[] { 396, 401, 400, 91, 778, 398, 402, 400 };
        for (var i = 0; i < clicks.Length; i++)
        {
            var index = i < 3 ? i : i + 1;
            Require(slow.Tap(17 + index * slow.Interval + clicks[i] * .001, index + 1), "한 번 건너뛴 무선 보정");
        }
        Require(slow.Complete && slow.OffsetMs == 400 && slow.ScatterMs <= 3, "긴 지연에서 중앙값 부호와 이상치");
        foreach (var ms in new[] { 0, 80, 250, 307, 400, 600, 850, 1000 })
        {
            var test = new AudioCalibration(true, 98, 34.5);
            Require(test.Tap(34.5 + ms * .001, 1) && test.OffsetMs == ms, $"무선 지연 {ms} ms");
        }
        foreach (var ms in new[] { 0, 80, 250, 400, 600, 850, 1000 })
        {
            var jitter = new AudioCalibration(true, 98, 37);
            var index = 0;
            foreach (var wait in new[] { .001, .008, .016, .033, .1, .023, .05, .2 })
            {
                var dsp = jitter.Origin + index * jitter.Interval + ms * .001;
                jitter.RecordScheduled(index++);
                if (ms >= 850) jitter.RecordScheduled(index);
                Require(jitter.TapInput(2, 2 + wait, dsp + wait), "처리가 지연된 입력 " + ms);
            }
            Require(jitter.Complete && jitter.OffsetMs == ms && jitter.ScatterMs == 0, "프레임 길이가 바뀌어도 같은 보정값 " + ms);
        }
        var gap = new AudioCalibration(true, 98, 2);
        Require(!gap.TapInput(1, 1, 2.1), "소리를 예약하기 전 입력 제외");
        gap.RecordScheduled(0);
        gap.RecordScheduled(2);
        Require(!gap.TapInput(1, 1, 2.32 + gap.Interval), "건너뛴 보정음 제외");
        Require(!gap.TapInput(1, 1.35, 2.35 + gap.Interval * 2) && !gap.TapInput(3, 1, 2.3 + gap.Interval * 2) &&
            !gap.TapInput(double.NaN, 1, 2.3 + gap.Interval * 2), "오래됐거나 잘못된 입력 시각 제외");
        Require(gap.TapInput(5, 5.1, 2.08 + gap.Interval * 2) && gap.OffsetMs == 0, "지연이 작은 무선 장치에서 20 ms 이른 입력");
        var data = JsonConvert.DeserializeObject<SettingData>("{\"audioOffset\":-0.08}");
        Require(!data.useBluetooth && data.OutputDelayMs == -80 && !data.bluetoothOffset.HasValue, "이전 보정 파일");
        data.useBluetooth = true;
        data.SetOutputDelay(1200);
        Require(data.OutputDelayMs == 1000, "블루투스 수동 상한");
        data.SetOutputDelay(-50);
        Require(data.OutputDelayMs == 0, "블루투스 수동 하한");
        data.SetOutputDelay(400);
        data = JsonConvert.DeserializeObject<SettingData>(JsonConvert.SerializeObject(data));
        Require(data.OutputDelayMs == 400 && data.useBluetooth, "블루투스 설정 왕복");
        data.useBluetooth = false;
        Require(data.OutputDelayMs == -80, "기본 보정 유지");
        foreach (var rate in new[] { .25f, 1f, 2f })
        foreach (var start in new[] { -2, 0, 12 })
        foreach (var delay in new[] { -.2f, 0, .4f, 1 })
        {
            var plan = new AudioStart(start, rate, delay, .043);
            Require(plan.MusicDelay >= .04299 && plan.ClockDelay >= 0 &&
                Math.Abs((plan.MusicDelay + delay - plan.ClockDelay) * rate + start - plan.FilePosition) < .00001 &&
                plan.FilePosition == Math.Max(0, start), "첫 소리와 커서의 배속별 일치");
        }
    }

    private static void PatternShelf()
    {
        var source = NewChart();
        source.bossId = "MushBoom";
        var hold = new Note { HitBeat = 8, noteType = "Defend", durationBeats = 1.5f, skin = Skin.Sword };
        var burst = new LevelEvent { kind = CueKind.Burst, TriggerBeat = 9.5f, condition = CueCondition.Hit, ownerId = hold.id };
        source.pattern.Add(hold);
        source.events.Add(burst);
        var selected = new[] { hold.id, burst.id };
        var file = Path.Combine(Path.GetTempPath(), $"BeatMonster-{Guid.NewGuid():N}.json");
        try
        {
            var library = new PatternLibrary(file);
            library.Add(PatternBundle.Capture(source, selected, "반격"));
            library.Add(PatternBundle.Capture(source, selected, "반격"));
            var loaded = new PatternLibrary(file);
            var entry = loaded.Items[0];
            Require(entry.sourceBossId == "MushBoom" && loaded.Items[1].name == "반격 2", "보관함 왕복과 중복 이름");
            var doc = new ChartDocument(new Level { bossId = "GuardianOfGrassland", formatVersion = 2 });
            doc.Paste(40, entry, true);
            var copy = doc.Data.pattern.Single();
            Require(copy.skin == Skin.Boss && !copy.ClashesSword(doc.Data.bossId) && copy.IsGuard, "보스에 맞춘 긴 방어");
            Require(copy.id != hold.id && copy.EndBeat == 41.5f && doc.Data.events[0].ownerId == copy.id &&
                doc.Data.events[0].TriggerBeat == copy.EndBeat, "보스 교체 후 반격 대상과 끝박");
            Require(entry.notes[0].skin == Skin.Sword && hold.HitBeat == 8, "원본과 패턴 유지");
            doc.Navigate(-1, 40);
            Require(doc.Data.pattern.Count == 0 && doc.Data.events.Count == 0, "패턴 전체 실행 취소");
            doc.Paste(16, entry);
            Require(doc.Data.pattern.Single().skin == Skin.Sword, "지정한 그림 유지");
            loaded.Rename(entry, "다시 일어서기");
            Require(new PatternLibrary(file).Items[0].name == entry.name, "저장한 이름 변경");
            var rejected = false;
            try { library.Remove(library.Items[0]); }
            catch (IOException) { rejected = true; }
            Require(rejected && library.Items.Count == 2, "외부에서 변경한 파일의 덮어쓰기 방지");
            loaded.Remove(entry);
            Require(new PatternLibrary(file).Items.Count == 1 && doc.Data.pattern.Count == 1, "삭제 뒤 사본 유지");
            File.WriteAllText(file, "[null]");
            rejected = false;
            try { _ = new PatternLibrary(file); }
            catch (InvalidDataException) { rejected = true; }
            Require(rejected && File.ReadAllText(file) == "[null]", "손상된 패턴 보존");
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
        }
    }

    private static void WrapAndUndo()
    {
        var level = NewChart();
        var first = new Note { HitBeat = 16, spell = BossSpell.Bolt };
        var last = new Note { HitBeat = 16.5f, noteType = "Defend" };
        level.pattern.AddRange(new[] { first, last });
        var cue = new LevelEvent { kind = CueKind.Sound, preset = "CueCut", ownerId = last.id, TriggerBeat = 16.5f };
        level.events.Add(cue);
        var doc = new ChartDocument(level);
        doc.ChangeSelection(last.id, false, false);
        doc.ChangeSelection(first.id, true, false);
        doc.LockNotes = true;
        var denied = false;
        try { doc.WrapSplit(16, BossSpell.GlassBreak); }
        catch (InvalidOperationException) { denied = true; }
        Require(denied && !doc.CanUndo, "잠금을 유지하고 분열탄 삽입 취소");
        doc.LockNotes = false;
        doc.WrapSplit(16, BossSpell.GlassBreak);
        var restored = Level.Parse(JsonConvert.SerializeObject(doc.Data));
        var chart = new BeatChart(restored);
        var shell = chart.Launches.Single(t => t.Note.mechanic == Mechanic.Split);
        Require(chart.Hits.Length == 2 && chart.Hits.All(t => t.Parent == shell) &&
            chart.Hits[0].Note.id == first.id && chart.Hits[0].Note.HitBeat == 16 &&
            chart.Hits[1].Note.id == last.id && chart.Hits[1].Note.HitBeat == 16.5f && chart.Hits[1].Note.IsGuard,
            "두 노트를 묶어도 도착 박과 베기 방어 유지");
        Require(restored.events.Any(e => e.id == cue.id && e.ownerId == last.id) &&
            restored.events.Count(e => e.ownerId == shell.Note.id && e.TriggerBeat == shell.Note.HitBeat) == 1,
            "이전 효과와 분열 소리 보존");
        doc.Navigate(-1, 16);
        Require(doc.Data.pattern.Count == 2 && doc.Data.events.Count == 1 &&
            doc.Data.pattern.All(n => n.mechanic == Mechanic.Normal), "한 번 취소하면 원래 두 노트");
        doc.Navigate(1, 16);
        doc.ShowRhythm(true);
        doc.ChangeSelection(first.id, false, false);
        doc.Move(16, -.25f);
        var shifted = new BeatChart(doc.Data);
        Near(shifted.Hits[0].Parent.Note.HitBeat, shell.Note.HitBeat - .25f, "첫 타를 옮기면 껍질도 이동");
        Near(shifted.Hits[1].Note.HitBeat, 16.5f, "뒤 조각은 제자리");
    }

    private static void HandmadeAttacks()
    {
        var map = NewChart();
        var doc = new ChartDocument(map);
        doc.StartSplit(14, 14);
        var shell = doc.Data.pattern.Single();
        var pending = new BeatChart(doc.Data);
        Require(pending.Hits.Length == 0 && ChartReview.Inspect(pending, 0).Any(i => i.Id == shell.id && !i.Blocking),
            "아직 조각이 없는 큰 탄은 점수에 포함하지 않음");
        bool Denied(Action edit)
        {
            var prior = doc.Data;
            try { edit(); }
            catch (InvalidOperationException) { return doc.Data == prior; }
            return false;
        }
        Require(Denied(() => doc.AppendFragment(14, shell.id, 14, false)) &&
            Denied(() => doc.AppendFragment(14, shell.id, 79, false)), "깨질 때와 너무 먼 박에 조각 배치 거절");
        doc.LockNotes = true;
        Require(Denied(() => doc.AppendFragment(14, shell.id, 16, false)) && Denied(() => doc.StartSplit(0, 4)),
            "잠긴 트랙에 큰 탄과 조각 배치 거절");
        doc.LockNotes = false;
        doc.AppendFragment(14, shell.id, 16, false);
        doc.AppendFragment(14, shell.id, 17, true);
        Require(Denied(() => doc.AppendFragment(14, shell.id, 16, true)) && Denied(() => doc.Delete(14)),
            "이미 있는 조각과 같은 박에 넣기, 원본만 삭제 거절");
        var hits = new BeatChart(doc.Data).Hits;
        Require(hits.Length == 2 && hits[0].Parent == hits[1].Parent && hits[0].Parent.Note.id == shell.id &&
            hits[0].Lead == 2 && hits[1].Lead == 3 && hits.All(t => t.Note.spell == BossSpell.None),
            "완성 패턴 없이 두 조각 이어 붙이기");
        var cue = new LevelEvent { TriggerBeat = 14, kind = CueKind.Sound, ownerId = shell.id, preset = "Stone" };
        doc.Apply("소리", 14, (l, _) => l.events.Add(cue));
        doc.Move(14, .25f);
        Near(doc.Data.events[0].TriggerBeat, 14.25f, "전투 화면에서 소리도 옮김");
        Near(doc.Data.pattern[1].leadBeats, 1.75f, "큰 탄만 옮기면 도착 박 보존");
        Require(Denied(() => doc.Move(14, 2)), "깨지는 시점을 조각보다 뒤로 옮길 수 없음");
        doc.ChangeSelection(hits[0].Note.id, false, false);
        doc.Move(16, .25f);
        Near(doc.Data.pattern[0].HitBeat, 14.25f, "전투 화면에서 첫 조각만 옮겨도 깨질 박 고정");
        Near(doc.Data.pattern[1].leadBeats, 2, "직접 바꾼 첫 조각의 이동 시간");
        var copied = doc.Capture("복사");
        Require(copied.notes.Count == 3 && copied.cues.Count == 1 &&
            copied.notes[0].HitBeat == 0 && copied.notes[1].HitBeat == 2 && copied.notes[2].HitBeat == 2.75f,
            "전투 화면에서 조각만 복사해도 큰 탄과 나머지 조각, 깨지는 소리 보존");
        var saved = doc.SelectedAttack("쌍돌");
        Require(saved.notes.Count == 3 && saved.cues.Count == 1 && saved.notes[0].HitBeat == -2 &&
            saved.cues[0].TriggerBeat == -2, "조각 하나를 골라도 공격으로 저장할 때는 큰 탄과 소리를 같이 저장");
        doc.Paste(30, saved);
        var clone = Level.Parse(JsonConvert.SerializeObject(doc.Data));
        var chart = new BeatChart(clone);
        Require(chart.Hits.Length == 4 && chart.Hits[0].Parent != chart.Hits[2].Parent &&
            chart.Hits[2].Parent.Note.HitBeat == 28 && chart.Hits[2].Note.HitBeat == 30 &&
            clone.events[1].ownerId == chart.Hits[2].Parent.Note.id, "복제와 재로드 뒤에도 각 큰 탄의 소리와 조각 구분");
        doc.Delete(30);
        Require(doc.Data.pattern.Count == 3 && doc.Data.events.Count == 1, "한 묶음만 삭제");
        var normal = NewChart();
        normal.pattern.Add(new Note { HitBeat = 16, skin = Skin.Slime });
        normal.pattern.Add(new Note { HitBeat = 17, noteType = "Defend", skin = Skin.Stone });
        var wrapped = new ChartDocument(normal);
        wrapped.Selection.UnionWith(normal.pattern.Select(n => n.id));
        wrapped.StartSplit(12, 14, true);
        var joined = new BeatChart(wrapped.Data);
        Require(joined.Hits.All(t => t.Parent != null && t.Parent.Note.HitBeat == 14) &&
            joined.Hits.Select(t => t.Note.skin).SequenceEqual(normal.pattern.Select(n => n.skin)) &&
            joined.Hits.Select(t => t.Note.id).SequenceEqual(normal.pattern.Select(n => n.id)), "기존 베기와 방어를 직접 조각으로 연결");
        wrapped.Navigate(-1, 14);
        Require(wrapped.Data == normal && normal.pattern.All(n => n.mechanic == Mechanic.Normal), "원래 두 노트 그대로 복구");
    }

    private static void Spells()
    {
        WrapAndUndo();
        HandmadeAttacks();
        // 같은 기술을 다른 템포의 곡에 넣어도 당기는 박이 먼저 보이고, 속공만 짧은 비행을 쓴다.
        var slow = new BeatClock(new Level { defaultBpm = 80 });
        var quick = new BeatClock(new Level { defaultBpm = 180 });
        Near(SpellPreset.Create(BossSpell.Seal, slow, 8).notes[0].leadBeats, .81f / .75f, "느린 곡의 봉인 비행");
        Near(SpellPreset.Create(BossSpell.KnightMarch, quick, 8).notes[0].leadBeats, .52f * 3, "빠른 곡의 기사단 비행");
        var shifting = NewChart();
        shifting.events.Add(new LevelEvent { kind = CueKind.Tempo, TriggerBeat = 7, value = 180 });
        var clock = new BeatClock(shifting);
        var rush = SpellPreset.Create(BossSpell.Pendulum, clock, 6);
        var lastLead = rush.notes[^1].leadBeats;
        Near(clock.Duration(8 - lastLead, 8), BeatClock.DartSeconds, "템포가 바뀌어도 진자의 마지막 속공은 초 단위 유지");
        Require(rush.notes.All(n => n.leadBeats < Target.AnticipationBeats &&
            n.leadBeats + n.windupBeats >= Target.AnticipationBeats + .5f), "발사 전에 진자 세 발 준비");

        foreach (var spell in Enum.GetValues(typeof(BossSpell)).Cast<BossSpell>().Where(s => s > BossSpell.Bolt))
        {
            var doc = new ChartDocument(NewChart());
            var template = SpellPreset.Create(spell, new BeatClock(doc.Data), 8);
            doc.Paste(8, template);
            doc.Paste(32, template);
            var copy = Level.Parse(JsonConvert.SerializeObject(doc.Data));
            var chart = new BeatChart(copy);
            var split = SpellPreset.Fragments(spell) != 0;
            Require(chart.Launches.GroupBy(t => t.Note.groupId).Count() == 2, spell + " 복제된 두 구절");
            Near(chart.Hits[0].Note.HitBeat, 8, "첫 판정 박");
            Near(chart.Hits[chart.Hits.Length / 2].Note.HitBeat, 32, "두 번째 구절 첫 판정 박");
            if (split)
            {
                Require(chart.Hits.Length == SpellPreset.Fragments(spell) * 2 && chart.Hits.All(t => t.Parent != null &&
                    t.StartBeat == t.Parent.Note.HitBeat && t.Note.groupId == t.Parent.Note.groupId), "분열탄이 나오는 박");
                Require(chart.Cues.Length == 2 && chart.Cues.All(e => chart.Launches.Any(t => t.Note.id == e.ownerId &&
                    t.Note.mechanic == Mechanic.Split && t.Note.HitBeat == e.TriggerBeat)), "갈라지는 소리와 원본 탄");
            }
            else
            {
                var group = chart.Hits.Take(template.notes.Count).ToArray();
                Require(group.All(t => t.StartBeat == group[0].StartBeat && t.CastSize == group.Length &&
                    t.FirstRelease == group[0].ReleaseBeat), spell + " 한꺼번에 대기");
                Require(group.Select(t => t.ReleaseBeat).Distinct().Count() == group.Length &&
                    group.Select(t => t.CastIndex).SequenceEqual(Enumerable.Range(0, group.Length)), spell + " 차례로 발사");
            }
            if (spell is BossSpell.MoonOrbit or BossSpell.Pendulum or BossSpell.WaterSkip)
            {
                var end = chart.Hits[2];
                var returns = spell == BossSpell.MoonOrbit ? chart.Hits[0] : chart.Hits[1];
                Require(end.ReboundFrom == returns && returns.ReboundTo == end &&
                    end.FlightStartBeat == returns.Note.HitBeat && chart.Hits[3].ReboundFrom == null,
                    "같은 세 타 안에서만 되돌아옴 " + spell);
                var edited = copy.Copy();
                edited.pattern.RemoveAll(n => n.id == chart.Hits[1].Note.id);
                Require(new BeatChart(edited).Hits.Take(2).All(t => t.ReboundFrom == null && t.ReboundTo == null),
                    "한 타가 빠져도 나머지 탄이 보임 " + spell);
            }
            var battle = new BattleSession(chart, Precise, TimingMode.Standard);
            battle.Seek(0, false);
            for (var i = 0; i < chart.Hits.Length; i++)
            {
                var t = chart.Hits[i];
                var time = t.HitSeconds + (i % 2 == 0 ? -.046f : .052f);
                battle.Tick(time, false, false);
                Require(battle.Press(t.Note.IsGuard, time), spell + " 직접 입력");
                if (t.Note.IsGuard && !t.Note.IsHold) battle.Release(time + .013f);
            }
            battle.Tick(chart.Hits.Max(t => t.EndSeconds) + .5f, false, false);
            Require(battle.HitCount == chart.Hits.Length, spell + " 입력할 탄 수만 집계");
            if (SpellPreset.Binds(spell))
            {
                var brace = chart.Hits.First(t => t.Note.IsHold);
                var cuts = chart.Hits.Where(t => t.BracedBy == brace).ToArray();
                Require(cuts.Length == (spell == BossSpell.PincerSnap ? 1 : 2) &&
                    !ChartReview.Inspect(chart, 0).Any(x => x.Blocking), "방어 중 베는 기술 복사 " + spell);
                battle.Seek(brace.Note.HitBeat, false);
                Require(battle.Press(true, brace.HitSeconds, 1), "철창을 받침");
                Require(!battle.Press(true, cuts[0].HitSeconds, 1), "버티는 도중 같은 방어를 두 번 누르지 않음");
                Require(battle.Press(false, cuts[0].HitSeconds, 2), "다른 손으로 이음새 베기");
                battle.Release(cuts[0].HitSeconds + .02f, 2);
                Require(battle.Holding == brace, "베던 손을 떼도 방어 유지");
                battle.Tick(brace.EndSeconds, false, false);
                Require(brace.State == HitState.Hit && cuts[0].State == HitState.Hit &&
                    cuts.Skip(1).All(t => t.State == HitState.Missed), "방어와 놓친 베기는 따로 판정");
                battle.Seek(brace.Note.HitBeat, false);
                battle.Press(true, brace.HitSeconds);
                battle.Release(brace.HitSeconds + .13f);
                Require(brace.State == HitState.Missed && battle.Press(false, cuts[0].HitSeconds),
                    "방어를 놓쳐도 남은 이음새를 벨 수 있음");
                battle.PreviewFrame(cuts[0].HitSeconds + .01f, false);
                Require(battle.Holding == brace && cuts[0].State == HitState.Hit, "채보에서 버티며 베기 복원");
                battle.Seek(0, false);
                Require(battle.Holding == null && cuts.All(t => t.State == HitState.Waiting), "되감은 뒤 양손 초기화");
            }
            if (SpellPreset.Counter(spell))
            {
                var first = chart.Hits[0];
                var last = chart.Hits[first.CastSize - 1];
                var time = Mathf.Max(last.ResolutionBeat, last.Note.HitBeat) + Target.ReturnBeats;
                Require(battle.ShieldAt(first, first.ResolutionBeat + Target.ReturnBeats).returned == 0,
                    "미리 받아도 화살이 검을 건너뛰지 않음");
                Require(battle.ShieldAt(first, time - .01f).returned == first.CastSize - 1 &&
                    battle.ShieldAt(first, time).returned == first.CastSize, "마지막 화살이 방패에 닿는 순간");
                battle.Seek(0, false);
                Require(battle.ShieldAt(first, time).returned == 0, "다시 시작하면 금이 사라짐");
                battle.Press(true, first.HitSeconds);
                battle.Tick(chart.Clock.SecondsAt(time + 1), false, false);
                Require(battle.ShieldAt(first, time + 1).returned == 1, "놓친 화살은 방패에 닿지 않음");
            }
            doc.Navigate(-1, 32);
            Require(doc.Data.pattern.Count == template.notes.Count, "기술을 한 번에 취소");
            doc.Navigate(1, 8);
            Require(doc.Data.pattern.Count == 2 * template.notes.Count, "기술 다시 실행");
        }
    }

    private static void Range()
    {
        var doc = new ChartDocument(NewChart());
        doc.SetRangeEdge(true, 64);
        Near(doc.RangeEnd, 96, "시작 박부터 입력하는 8마디");
        doc.SetRangeEdge(false, 40);
        Near(doc.RangeStart, 8, "이전 구절로 이동");
        doc.SetRangeEdge(false, 4);
        Near(doc.RangeStart, 0, "음수 구절 방지");
        doc.SetRangeEdge(true, 2);
        Near(doc.RangeEnd, 4, "구간 안의 시작점 변경");
        var waltz = new ChartDocument(new Level { beatsPerMeasure = 3 });
        Near(waltz.RangeEnd, 24, "3박자 8마디");
    }

    private static readonly JudgementTimeSettings Precise = new() { perfect = .025f, good = .07f, bad = .2f };

    private static void Weather()
    {
        var level = NewChart();
        level.events.Add(new LevelEvent { TriggerBeat = 0, playDustParticle = true });
        level.events.Add(new LevelEvent
        {
            TriggerBeat = 0, kind = CueKind.Weather, preset = "Rain", durationBeats = 16, value = .6f
        });
        level.events.Add(new LevelEvent { TriggerBeat = 3, playDustParticle = false });
        level.events.Add(new LevelEvent { TriggerBeat = 6, playDustParticle = true, value = .8f });
        level.events.Add(new LevelEvent
        {
            TriggerBeat = 8, kind = CueKind.Weather, preset = "Petal", durationBeats = 4, value = .45f,
            secondary = -.6f, seed = 42
        });
        var chart = new BeatChart(Level.Parse(JsonConvert.SerializeObject(level)));
        var mix = new PreviewMix();
        StageEffects At(float beat) => StageEffects.Evaluate(chart, beat, mix);
        Near(At(-1).WeatherAmount, 0, "시작 전 준비 구간");
        Near(At(0).DustAmount, 1, "기존 먼지 설정");
        Near(At(0).WeatherAmount, .6f, "첫 박부터 비와 먼지를 함께 표시");
        Near(At(3.45f).DustAmount, .5f, "먼지가 사라지는 중간");
        Near(At(5).DustAmount, 0, "먼지 끄기");
        Near(At(7).DustAmount, .8f, "먼지 양 바꾸기");
        Near(At(8).PreviousAmount, .6f, "날씨 전환 첫 박");
        Near(At(8.7f).PreviousAmount, .3f, "교차하는 빗줄기");
        Near(At(8.7f).WeatherAmount, .225f, "교차하는 꽃잎");
        Near(At(10).WeatherAmount, .45f, "날씨 전환 완료");
        Near(At(11.3f).WeatherAmount, .225f, "꽃잎이 사라지는 중간");
        Near(At(13).WeatherAmount + At(13).PreviousAmount, 0, "이전 날씨를 되살리지 않음");
        Near(At(8.7f).PreviousAmount, .3f, "구간 이동 뒤 날씨 재현");
        Require(chart.Cues.Any(e => e.preset == "Petal" && e.seed == 42 && e.secondary == -.6f),
            "날씨의 배치 번호와 바람 세기 보존");
        mix.Muted = 1 << (int)CueTrack.Effects;
        var muted = At(8.7f);
        Near(muted.DustAmount + muted.WeatherAmount + muted.PreviousAmount, 0, "효과 트랙 끄기");

        level.events.Add(new LevelEvent { TriggerBeat = 3.45f, playDustParticle = true });
        var quick = new BeatChart(level);
        Near(StageEffects.Evaluate(quick, 3.45f, new PreviewMix()).DustAmount, .5f, "먼지를 끄자마자 다시 켜면 중간부터 이어짐");
        var icons = Resources.Load<Texture2D>("BeatArt/UI/Markers");
        Require(icons && icons.width == 8 * 52 && icons.height == 6 * 52, "타임라인 그림 48칸");
        var controls = Resources.Load<Texture2D>("BeatArt/UI/EditorControls");
        Require(controls && controls.width == 8 * 64 && controls.height == 7 * 64, "에디터 조작 아이콘 56칸");
        Require(Resources.Load<Shader>("BeatArt/WeatherInk"), "날씨와 먼지 셰이더");
    }

    private static void Clock()
    {
        var level = NewChart();
        level.events.Add(new LevelEvent { TriggerBeat = 4, kind = CueKind.Tempo, value = 60 });
        level.events.Add(new LevelEvent { TriggerBeat = 6, kind = CueKind.Tempo, value = 180 });
        level.events.Add(new LevelEvent { TriggerBeat = 8, kind = CueKind.CameraZoom, value = .1f, durationBeats = 2 });
        level.events.Add(new LevelEvent { TriggerBeat = 8, kind = CueKind.Shake, value = 9, durationBeats = 2 });
        level.events.Add(new LevelEvent { TriggerBeat = 16, kind = CueKind.TravelSpeed, value = 0, durationBeats = 2 });
        level.pattern.Add(new Note { HitBeat = 3, noteType = "Defend", durationBeats = 4 });
        var chart = new BeatChart(level);
        Require(!chart.HasCheckpoint, "깃발 없는 채보는 왜곡 준비 생략");
        Near(chart.Clock.SecondsAt(-2), -1, "준비 박");
        Near(chart.Clock.SecondsAt(5), 3, "변속");
        Near(chart.Clock.SecondsAt(9), 5, "두 번째 변속");
        for (var i = -8; i <= 36; i++)
            Near(chart.Clock.BeatAt(chart.Clock.SecondsAt(i * .25f)), i * .25f, "박-초 왕복");
        var mix = new PreviewMix();
        Near(StageEffects.Evaluate(chart, 9, mix).Zoom, .05f, "확대 중간");
        Near(StageEffects.Evaluate(chart, 9, mix, 8.5f).Shake, 0, "탐색 중 충격");
        Near(StageEffects.Evaluate(chart, 4, mix).Travel, 3, "버티기 동안 발 고정");
        Near(StageEffects.Evaluate(chart, 7, mix).Travel, 3, "끝박의 이동 거리");
        Near(StageEffects.Evaluate(chart, 19, mix).Travel, 13, "정지한 네 박을 제외한 속도 적분");
        mix.Muted = 1 << (int)CueTrack.Camera;
        Near(StageEffects.Evaluate(chart, 10, mix).Zoom, 0, "카메라 끄기");
        var hit = chart.Hits[0];
        ChartReview.FitGrid(level, 151.82f, -.12f, true);
        var moved = new BeatChart(level);
        Near(moved.Hits[0].HitSeconds + level.startOffset, hit.HitSeconds, "파일 시간 유지");
        Near(moved.Hits[0].EndSeconds + level.startOffset, hit.EndSeconds, "끝 시각 유지");
        foreach (Flight path in Enum.GetValues(typeof(Flight)))
        {
            var n = new Note { HitBeat = 8, flight = path, leadBeats = 3 };
            var target = new Target(n, chart.Clock, level, 41);
            Near(target.Remaining(0), 0, path + " 도착");
            Near(target.Lift(0), 0, path + " 높이");
            Near(target.Remaining(3), 1, path + " 발사");
            if (path is not (Flight.Linear or Flight.Dart)) Near(target.Remaining(1), .34f, path + " 마지막 한 박");
        }
    }

    private static void VisibleRange()
    {
        var level = NewChart();
        Require(new BeatChart(level).FirstVisible(4) == 0, "빈 채보의 표시 범위");
        for (var i = 0; i < 1024; i++)
            level.pattern.Add(new Note { HitBeat = i, leadBeats = 2, windupBeats = .5f });
        var near = new BeatChart(level);
        var first = near.FirstVisible(600);
        Require(first == 597, "반격이 끝나는 경계 박 포함");
        level.pattern.Add(new Note { HitBeat = 2500, durationBeats = 1024, noteType = "Defend" });
        var far = new BeatChart(level);
        Require(far.FirstVisible(600) == first, "미래의 버티기가 현재 표시 범위를 넓히지 않음");
        level.pattern.Add(new Note { HitBeat = 500, durationBeats = 128, noteType = "Defend", leadBeats = 17 });
        level.events.Add(new LevelEvent { TriggerBeat = 5, kind = CueKind.Burst, playDustParticle = true });
        var chart = new BeatChart(level);
        // 늦게 끝나는 탄이 중간에 끼어 있을 때도 정방향 재생과 되감기 모두 전수 검색과 같아야 한다.
        foreach (var beat in new[] { -8, 0, 480, 600, 631, 632, 2500, 3527, 3528, 620, 1 })
        {
            var expected = Array.FindIndex(chart.Launches, t => t.Note.EndBeat + 3 >= beat);
            Require(chart.FirstVisible(beat) == (expected < 0 ? chart.Launches.Length : expected),
                $"표시 범위 탐색   {beat}박");
        }
        Require(StageEffects.Evaluate(chart, 600, new PreviewMix()).Dust,
            "폭발이 끝난 뒤에도 같은 이벤트의 먼지 설정은 유지");
    }

    private static void FlightAndMotion()
    {
        const double buffer = 1024d / 48000;
        foreach (var fps in new[] { 30, 60, 120, 144 })
        {
            var clock = 0d;
            var smooth = true;
            for (var frame = 1; frame <= fps * 8; frame++)
            {
                var dsp = Math.Floor(frame / (fps * buffer)) * buffer;
                var next = BeatClock.InterpolateDspTime(clock, dsp, 1d / fps, buffer);
                var ratio = (next - clock) * fps;
                smooth &= ratio >= .9749 && ratio <= 1.0251 && Math.Abs(next - dsp) < 2 * buffer;
                clock = next;
            }
            Require(smooth, $"{fps} fps에서 버퍼가 바뀔 때 프레임 정지와 급가속 없음");
        }
        Require(BeatClock.InterpolateDspTime(3, 1, .02, buffer) >= 3, "오디오 시계가 재설정돼도 역주행 방지");
        // 원본 1-3 막바지에서 한 번의 307ms 지연이 두 프레임에 걸쳐 관측된 경우다.
        var afterGap = BeatClock.InterpolateDspTime(2, 2.30703, BeatClock.FrameSeconds(.01667, .30674), buffer);
        var nextFrame = BeatClock.InterpolateDspTime(afterGap, 2.30703, BeatClock.FrameSeconds(.29202, .00194), buffer);
        var recovered = BeatClock.InterpolateDspTime(nextFrame, 2.32836, BeatClock.FrameSeconds(.01695, .01810), buffer);
        Require(afterGap > 2.30 && nextFrame > afterGap && nextFrame < 2.312 && recovered > nextFrame &&
                recovered < 2.335, "긴 프레임 직후 중복 가속과 정지 방지");
        Require(BeatClock.FrameSeconds(.016, .020) == .016, "짧은 Update 시각 편차 무시");
        var level = NewChart();
        level.pattern.Add(new Note { HitBeat = 6 });
        level.pattern.Add(new Note { HitBeat = 4, noteType = "Defend" });
        level.pattern.Add(new Note { HitBeat = 5, mechanic = Mechanic.Decoration });
        level.pattern.Add(new Note { HitBeat = 3 });
        level.pattern.Add(new Note { HitBeat = 7 });
        level.pattern.Add(new Note { HitBeat = 8 });
        var chart = new BeatChart(level);
        Require(chart.Hits.Select(t => t.AttackIndex).SequenceEqual(new[] { 0, -1, 1, 2, 3 }),
            "방어와 장식을 제외한 공격 순서는 채보 순서로 결정");
        foreach (Flight path in Enum.GetValues(typeof(Flight)))
        {
            var n = new Note { HitBeat = 8, flight = path, leadBeats = 3 };
            var target = new Target(n, chart.Clock, level, 41);
            var forward = true;
            for (var i = 0; i < 900; i++)
                forward &= target.Remaining((i + 1) / 300f) > target.Remaining(i / 300f);
            Require(forward, path + " 정지와 역주행 없음");
            var left = target.Remaining(1) - target.Remaining(.999f);
            var right = target.Remaining(1.001f) - target.Remaining(1);
            Near(left * 1000, right * 1000, path + " 마지막 한 박에서 속도 연결", .002f);
        }
        foreach (var name in new[] { "CueCut", "CueGuard", "Hilt", "Grind", "ChainRattle", "ShaftDrag",
                     "ScaleCrackle", "Stone", "Jelly", "Counter",
                     "StoneRoll", "RiverRush", "Furnace", "Hooves", "SilkPull", "GelPull", "WingRush",
                     "BellRing", "RimTap", "WarCall", "WoodKnock", "SplashHit", "TollHit", "BronzeFall",
                     "Whoosh", "Break", "Measure", "Finisher", "Clear" })
        {
            var clip = Resources.Load<AudioClip>("BeatFoley/" + name);
            Require(clip && clip.frequency == 44100 && clip.channels == 1 && clip.loadType == AudioClipLoadType.DecompressOnLoad,
                name + " 전투 효과음 로딩");
            if (name is "Grind" or "ChainRattle" or "ShaftDrag" or "ScaleCrackle"
                or "StoneRoll" or "RiverRush" or "Furnace" or "Hooves"
                or "SilkPull" or "GelPull" or "WingRush" or "BellRing")
            {
                var pcm = new float[clip.samples];
                Require(clip.length >= 1 && clip.GetData(pcm, 0), name + " 반복 구간");
                double energy = 0, change = 0;
                for (var i = 1; i < pcm.Length; i++)
                {
                    energy += pcm[i] * pcm[i];
                    var diff = pcm[i] - pcm[i - 1];
                    change += diff * diff;
                }
                Require(energy / pcm.Length > .005 && Math.Abs(pcm[0] - pcm[^1]) < 4 * Math.Sqrt(change / pcm.Length),
                    name + " 반복할 때 음량과 이음새");
            }
        }
        foreach (var name in new[] { "Hover", "Push", "Step", "Tick", "Confirm", "Back", "Play", "Pause", "Add",
                     "Erase", "Warn" })
        {
            var clip = Resources.Load<AudioClip>("BeatFoley/UI/" + name);
            Require(clip && clip.frequency == 44100 && clip.channels == 1 && clip.length > 0 && clip.length < .18f &&
                    clip.loadType == AudioClipLoadType.DecompressOnLoad, name + " UI 효과음 로딩과 길이");
        }
    }

    private static void ShortFlight()
    {
        var level = NewChart();
        level.events.Add(new LevelEvent { TriggerBeat = 4, kind = CueKind.Tempo, value = 180 });
        var clock = new BeatClock(level);
        var dart = new Note { HitBeat = 4.5f, flight = Flight.Dart, size = 1.7f };
        clock.SetFlightTime(dart, .41f, .39f);
        var shot = new Target(dart, clock, level, 41);
        Near(clock.Duration(dart.HitBeat - shot.Lead, dart.HitBeat), .41f, "변속을 걸친 속공");
        Near(clock.Duration(shot.StartBeat, dart.HitBeat - shot.Lead), .39f, "속공 준비 시간");
        var high = shot.Lift(shot.Lead);
        Require(high > 70, "속공과 동시에 준비하는 일반탄의 발사 위치 분리");
        Near(shot.Lift(shot.Lead + .1f), high, "힘을 모으는 동안 속공 높이 유지");
        Near(shot.Lift(shot.Lead / 2), high * shot.Remaining(shot.Lead / 2), "속공의 잔상과 검을 잇는 직선");
        Near(shot.Lift(0), 0, "높은 속공이 검에 닿는 위치");
        var flat = dart.Copy();
        flat.height = 0;
        var horizontal = new Target(flat, clock, level, 41);
        Near(horizontal.Lift(horizontal.Lead), 0, "속공 높이 배율 0이면 수평 발사");
        Near(horizontal.SizeBonusSeconds, shot.SizeBonusSeconds, "발사 높이와 무관한 크기 판정");
        var pair = NewChart();
        pair.pattern.Add(new Note { HitBeat = 2, mechanic = Mechanic.Split, groupId = "split" });
        pair.pattern.Add(new Note { HitBeat = 3, mechanic = Mechanic.Fragment, groupId = "split", flight = Flight.Dart });
        var fragment = new BeatChart(pair).Hits.Single();
        Near(fragment.Lift(fragment.Lead), 0, "분열 조각은 속공이어도 부모 탄에서 출발");
        dart.leadBeats = 0;
        Near(new Target(dart, clock, level, 41).Lead, shot.Lead, "속공 기본값과 410ms");
        foreach (Flight path in Enum.GetValues(typeof(Flight)))
        foreach (var lead in new[] { .25f, .75f, 1f, 1.01f, 1.5f, 1.875f, 2.75f, 3.5f })
        {
            var note = new Note { HitBeat = 6, flight = path, leadBeats = lead };
            var t = new Target(note, clock, level, 41);
            var previous = 0f;
            var valid = true;
            for (var i = 1; i <= 240; i++)
            {
                var x = t.Remaining(t.Lead * i / 240);
                valid &= x > previous && x - previous < .0125f;
                previous = x;
            }
            Require(valid && Mathf.Abs(previous - 1) < .0001f, $"{path} {lead}박 정지와 순간 이동 방지");
        }
        Require(StageEffects.Progress(new LevelEvent { kind = CueKind.PostProcess, easing = Transition.Pulse }, 0) == 1,
            "0박 화면 효과는 즉시 적용");
    }

    private static void Timing()
    {
        var level = NewChart();
        level.pattern.Add(new Note { HitBeat = 2, size = 2.7f });
        var chart = new BeatChart(level);
        var big = chart.Hits[0];
        var window = big.Windows(TimingMode.Relaxed, Precise);
        Require(window.bad > .26f && window.bad <= .31f, $"큰 탄 허용 시간 {window.bad}");
        Near(big.Windows(TimingMode.Precise, Precise).bad, .2f, "기존 정밀");
        foreach (var dir in new[] { -1, 1 })
        {
            var session = new BattleSession(chart, Precise, TimingMode.Relaxed);
            session.Seek(0, false);
            Require(!session.Press(true, 1), "다른 동작은 무시");
            Require(!session.Press(false, 1 + dir * (window.bad + .001f)), "경계 밖에서 거절");
            var pressed = 1 + dir * (window.bad - .001f);
            var cue = new LevelEvent { TriggerBeat = 0, ownerId = big.Note.id, condition = CueCondition.Hit };
            Require(session.EvaluateCue(cue, out _) == CueResult.Pending, "허용 범위 밖의 헛스윙은 탄을 남김");
            Require(session.Press(false, pressed), "경계 안에서 허용");
            Near(big.InputBeat, chart.Clock.BeatAt(pressed), "빠르고 늦은 실제 입력 박 보존");
            Require(session.EvaluateCue(cue, out var start) == CueResult.Ready, "승인한 반격의 연출");
            Near(start, Mathf.Max(2, big.InputBeat), "검에 닿고 나서 반격");
            session.Tick(1.5f, false, false);
            Require(session.HitCount == 1 && session.Combo == 1, "일찍 친 탄이 판정선을 지나도 한 번만 집계");
            Require(!session.Press(false, 1), "두 번 성공 방지");
        }
        level.pattern.Add(new Note { HitBeat = 2.25f });
        chart = new BeatChart(level);
        var near = new BattleSession(chart, Precise, TimingMode.Relaxed);
        near.Press(false, 1.11f);
        Require(chart.Hits[1].State == HitState.Hit && chart.Hits[0].State == HitState.Waiting, "가까운 입력 우선");
        // 두 노트 사이의 중점을 지난 뒤 Update가 돌아와도 앞서 누른 키는 원래 곡 시각으로 판정한다.
        var input = BeatClock.InputSeconds(8.015, 8, 8.1, 1.02f, 1.12f);
        Require(Mathf.Abs(input - 1.035f) < .00001f, "밀린 프레임 안의 입력 시각");
        var delayed = new BeatChart(level);
        var delayedSession = new BattleSession(delayed, Precise, TimingMode.Relaxed);
        Require(delayedSession.Press(false, input) && delayed.Hits[0].State == HitState.Hit &&
                delayed.Hits[1].State == HitState.Waiting, "다음 탄이 첫 입력을 가져가지 않음");
        Require(delayedSession.Press(false, 1.125f) && delayedSession.HitCount == 2, "연속한 두 입력 구분");
        Require(Mathf.Abs(BeatClock.InputSeconds(8.05, 8, 8.1, 4f, 4.05f) - 4.025f) < .00001f,
            "절반 배속의 입력 시각");
        Require(BeatClock.InputSeconds(7, 8, 8.1, 1, 2) == 1 && BeatClock.InputSeconds(8.2, 8, 8.1, 1, 2) == 2,
            "현재 프레임 안으로 제한");
        Require(BeatClock.InputSeconds(0, 8, 8.1, 1, 2) == 2 && BeatClock.InputSeconds(7.8, 8, 8, 1, 2) == 2 &&
                BeatClock.InputSeconds(8.05, 8, 8.1, 7, 1) == 1, "시각 없는 입력과 탐색 후 기준 초기화");
        near.Tick(2, false, false);
        Require(near.Finished && near.HitCount == 1, "남은 탄만 놓침");
        foreach (var mode in new[] { TimingMode.Relaxed, TimingMode.Standard, TimingMode.Precise })
        {
            var limits = big.Windows(mode, Precise);
            foreach (var sign in new[] { -1f, 1f })
            {
                var session = new BattleSession(new BeatChart(new Level
                {
                    defaultBpm = 120, formatVersion = 2, pattern = new List<Note> { big.Note }
                }), Precise, mode);
                foreach (var (boundary, grade) in new[]
                {
                    (limits.perfect, JudgementType.Perfect), (limits.good, JudgementType.Good),
                    (limits.bad, sign < 0 ? JudgementType.Early : JudgementType.Late)
                })
                {
                    session.Seek(0, false);
                    var at = 1 + sign * boundary;
                    session.Tick(at, false, false);
                    Require(session.Press(false, at) && session.LastHit.Judgement == grade,
                        $"{mode}의 양쪽 경계   {grade}   {sign * boundary}");
                }
            }
        }
    }

    private static void Practice()
    {
        var level = NewChart();
        level.pattern.Add(new Note { HitBeat = 2 });
        level.pattern.Add(new Note { HitBeat = 4, noteType = "Defend", durationBeats = 2 });
        var doc = new ChartDocument(level);
        var log = doc.Practice;
        var session = new BattleSession(new BeatChart(level), Precise, TimingMode.Relaxed);
        session.Resolved += target => log.Record(target, session.Chart.Clock);
        session.PreviewFrame(4, false);
        Require(log.Count == 0, "자동 연주 탐색은 연주 기록에서 제외");
        session.Seek(0, false);
        session.Press(false, .90f);
        session.Press(true, 2f);
        session.Release(2.75f);
        Near(log.Latest.ReleasedEarlyMs, 250, "버티기 해제 오차");
        session.Seek(0, false);
        session.Press(false, 1.10f);
        session.Tick(3, false, false);
        Near(log.Cuts.MeanErrorMs, 100, "베기 절대 오차");
        Near(log.Cuts.MeanOffsetMs, 0, "베기 부호 있는 오차");
        Require(log.Count == 4 && log.Guards.Misses == 2 && log.Latest.Misses == 2 && log.Rows.Count() == 2,
            "여러 번 연주한 기록과 놓친 횟수");
        doc.Apply("입력 이동", 0, (data, _) => data.pattern[0].HitBeat += .5f);
        Require(log.Count == 0 && !log.Rows.Any(), "수정한 채보에 과거 입력을 표시하지 않음");
    }

    private static void Holding()
    {
        var data = NewChart();
        data.pattern.Add(new Note { HitBeat = 4, durationBeats = 2, noteType = "Defend" });
        var chart = new BeatChart(data);
        var session = new BattleSession(chart, Precise, TimingMode.Relaxed);
        var resolves = 0;
        session.Resolved += _ => resolves++;
        session.Seek(0, false);
        Require(session.Press(true, 2, 3), "버티기 시작");
        session.Release(2.1f, 2);
        Require(session.Holding != null && resolves == 0, "다른 손가락 무시");
        session.Release(2.92f, 3);
        Require(resolves == 0, "끝박 전에 반격하지 않음");
        session.Tick(3, false, false);
        session.Release(3.1f, 3);
        session.Tick(3.3f, false, false);
        Require(session.HitCount == 1 && resolves == 1, "늦은 해제 이중 보상 방지");
        session.Seek(0, false);
        session.Press(true, 2);
        session.Release(2.65f);
        Require(resolves == 2 && session.HitCount == 0 && session.Finished, "조기 해제 실패 한 번");
        session.Seek(0, false);
        session.Press(true, 2);
        session.PrepareResume(2.45f);
        session.Press(true, 2.55f);
        session.Tick(3.1f, false, false);
        Require(session.HitCount == 1, "정지 복귀");
        session.Seek(5, true);
        Require(session.Holding != null && resolves == 3, "버티기 중간 탐색");
        session.Seek(0, false);
        session.Tick(3.4f, true, false);
        Require(session.Finished && session.HitCount == 1 && resolves == 4, "느린 프레임의 시작과 끝");
        data.pattern.Add(new Note { HitBeat = 6 });
        data.events.Add(new LevelEvent { TriggerBeat = 5, kind = CueKind.Checkpoint });
        var conflict = new BeatChart(data);
        Require(conflict.HasCheckpoint, "체크포인트가 있는 채보");
        Require(ChartReview.Inspect(conflict, 12).Count(i => i.Blocking) == 2, "끝박 충돌과 체크포인트");
    }

    private static void FramePreview()
    {
        var level = Level.Empty();
        level.pattern.Add(new Note { HitBeat = 1 });
        level.pattern.Add(new Note { HitBeat = 3, durationBeats = 8, noteType = "Defend" });
        level.pattern.Add(new Note { HitBeat = 13 });
        var session = new BattleSession(new BeatChart(level), Precise, TimingMode.Relaxed);
        var signals = 0;
        session.Resolved += _ => signals++;
        session.HoldStarted += _ => signals++;
        session.PreviewFrame(5, false);
        Require(session.Holding != null && session.HitCount == 1, "네 박보다 긴 버티기 복원");
        session.PreviewFrame(5.5f, false);
        Require(session.Holding == null && session.HitCount == 2, "프레임 이동으로 반격 확인");
        session.PreviewFrame(6.5f, false);
        Require(session.CanFinishBoss, "끝박의 승리 연출");
        session.PreviewFrame(6.5f, true);
        Require(session.Finished && !session.CanFinishBoss && session.HitCount == 0, "실패 프레임에서 과거 성공 수 초기화");
        session.PreviewFrame(.5f - 1f / 60, false);
        Require(session.LastResolved == null && !session.Finished && signals == 0, "역방향 이동과 무음 재구성");
        session.Tick(.5f, true, false);
        Require(signals == 1 && session.HitCount == 1, "프레임 이동 뒤 연주 재개");
    }

    private static void ProjectileInk()
    {
        // 별도 그림을 쓸 수 있는 칸과 색을 손보는 칸은 다르다.
        var palette = Resources.Load<TextAsset>("BeatArt/ProjectilePalette");
        var entries = Newtonsoft.Json.Linq.JObject.Parse(palette.text)["colors"];
        var softened = entries.Where(x => (float?)x["radius"] > 0).Select(x => (string)(x["name"] ?? x["source"]));
        Require(new HashSet<string>(softened).SetEquals(new[] { "Tide", "CutGale", "GuardBarb" }),
            "큰 물결과 돌개바람, 막는 세 갈래 날에만 채도 보정");
        var textures = Resources.LoadAll<Texture2D>("BeatArt/ProjectilePalette");
        foreach (var entry in entries)
        {
            var id = (string)(entry["name"] ?? entry["source"]);
            Require(textures.Any(t => t.name == id), id + " 독립된 그림 칸");
            var hue = (float?)entry["hue"] ?? 0;
            var radius = (float?)entry["radius"] ?? 0;
            foreach (var p in new Color32[] { new(198, 205, 214, 180), new(57, 37, 12, 255),
                         new(248, 251, 255, 255), new(163, 22, 31, 155), new(11, 136, 255, 0) })
                Require(ProjectilePaletteImporter.Soften(p, hue, radius).Equals(p), id + " 명암과 다른 재질의 원색 보존");
            var original = (Color32)Color.HSVToRGB(hue / 360f, .84f, .93f);
            original.a = 137;
            var after = ProjectilePaletteImporter.Soften(original, hue, radius);
            if (radius == 0)
            {
                Require(after.Equals(original), id + " 그림을 구분해도 색은 보존");
                continue;
            }
            Color.RGBToHSV(after, out var h, out var s, out _);
            Require(after.a == original.a && Mathf.Abs(Mathf.DeltaAngle(h * 360, hue)) < 1 &&
                s > .15f && s < .75f && Mathf.Abs(((Color)after).grayscale - ((Color)original).grayscale) < .005f,
                id + " 채도를 낮춰도 색상, 밝기와 투명도 보존");
        }
    }

    private static void SpriteCanvases()
    {
        var frames = Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("BeatArt/CanvasFrames").text)
            ["frames"].ToDictionary(f => (string)f["name"], StringComparer.Ordinal);
        var names = new HashSet<string>();
        var paths = new[] { "Assets/03.Graphics", "Assets/Resources/BeatArt" };
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", paths))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer && importer.textureType == TextureImporterType.Sprite)
            {
                var slices = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Require(importer.spritePixelsPerUnit == 100 && slices.Length > 0 && slices.All(s => s.pixelsPerUnit == 100),
                    path + " 가져온 스프라이트의 실제 PPU");
            }
            if (!frames.TryGetValue(Path.GetFileNameWithoutExtension(path), out var frame)) continue;
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Require(names.Add(image.name), path + " 캔버스 이름 중복");
            var w = (int)frame["canvasWidth"];
            var h = (int)frame["canvasHeight"];
            var boss = w == 768 && h == 640;
            Require(image.width == w && image.height == h &&
                (boss || w == h && w is 384 or 512 or 640 || w == 1024 && h == 512), path + " 작화 규격");
            var x = (int)frame["left"];
            var y = (int)frame["bottom"];
            var width = (int)(frame["placedWidth"] ?? frame["width"]);
            var height = (int)(frame["placedHeight"] ?? frame["height"]);
            Require(width > 0 && height > 0 && x == (w - width) / 2 && y == (boss ? 0 : (h - height) / 2)
                && w >= width && h >= height, path + " 원화의 중심과 아래쪽 여백");
            if (importer.spriteImportMode != SpriteImportMode.Single) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Require(sprite && sprite.pivot == new Vector2(w * .5f, boss ? 0 : h * .5f), path + " 캔버스 기준점");
        }
        Require(names.SetEquals(frames.Keys), "원화 위치표에 등록한 PNG가 모두 있음");
    }

    private static void StageArt()
    {
        var level = Level.Empty();
        var l = new StageLayer { name = "수레바퀴", source = "Gear", x = 8, width = 25, fit = LayerFit.Height };
        var pos = new LevelEvent { kind = CueKind.LayerMotion, layerId = l.id, TriggerBeat = 2,
            durationBeats = 4, property = LayerProperty.Position, value = 16, secondary = -6 };
        var size = l.FrameSize(1600, 900, 512, 512);
        Require(size == new Vector2(225, 225), "정사각형이 화면 비율을 바꿔도 찌그러지지 않음");
        l.fit = LayerFit.Cover;
        l.width = 100;
        Require(l.FrameSize(1600, 900, 2048, 1024) == new Vector2(1800, 900), "화면 채우기");
        l.columns = 2;
        l.frames = 2;
        Require(l.FrameSize(1600, 900, 2048, 1024) == new Vector2(1600, 1600), "시트 한 칸의 비율");
        level.layers.Add(l);
        level.events.Add(pos);
        LevelEvent Filter(ScreenFilter key, float amount) => new()
        {
            kind = CueKind.PostProcess, filter = key, TriggerBeat = 1, durationBeats = 2, value = amount
        };
        level.events.Add(Filter(ScreenFilter.Invert, .5f));
        level.events.Add(Filter(ScreenFilter.Vignette, .92f));
        level.events.Add(Filter(ScreenFilter.Ripple, .75f));
        level.events.Add(Filter(ScreenFilter.Glow, .25f));
        var chart = new BeatChart(level);
        var mix = new PreviewMix();
        var pose = new LayerPose(l);
        pose.Apply(pos, StageEffects.Progress(pos, 4), false);
        Require(pose.Position == new Vector2(12, -3), "위치 키의 중간");
        pose = new LayerPose(l);
        pose.Apply(pos, 1, true);
        Near(pose.Position.x, 8, "움직임 줄이기");
        var look = StageEffects.Evaluate(chart, 2, mix).Look;
        Near(look.Vignette, .46f, "화면 효과 중간 박");
        Near(look.Ripple, .375f, "서로 다른 효과 겹치기");
        Require(!StageEffects.Evaluate(chart, .5f, mix).Look.Active, "효과 시작 전으로 돌아가기");
        Near(StageEffects.Evaluate(chart, 2, mix).Look.Vignette, look.Vignette, "같은 박 재구성");
        mix.HideFlashes = mix.ReduceMotion = true;
        look = StageEffects.Evaluate(chart, 4, mix).Look;
        Near(look.Invert + look.Ripple + look.Glow, 0, "섬광과 움직임 줄이기");
        Near(look.Vignette, .92f, "정적인 효과는 유지");
        mix.Muted = 1 << (int)CueTrack.Effects;
        Require(!StageEffects.Evaluate(chart, 4, mix).Look.Active, "화면 효과 트랙 끄기");
        var doc = new ChartDocument(level);
        doc.Apply("레이어 잠금", 4, (copy, _) => copy.layers[0].locked = true);
        Require(!doc.CanChange(pos) && !l.locked, "레이어 잠금과 원본 격리");
        doc.Navigate(-1, 4);
        Require(doc.CanChange(pos), "잠금 되돌리기");
        var bundle = PatternBundle.Capture(level, new[] { pos.id }, "수레바퀴 옮기기");
        var target = Level.Empty();
        var selected = new HashSet<string>();
        bundle.Insert(target, selected, 12);
        bundle.Insert(target, selected, 16);
        target.CheckData();
        Require(target.layers.Count == 1 && target.events.All(k => k.layerId == target.layers[0].id) &&
            target.events.Last().TriggerBeat == 16 && target.events[0].id != target.events[1].id, "움직임을 붙여 넣을 때 레이어 공유");
        foreach (var bad in new Action<Level>[] {
            a => a.layers[0].rows = 0, a => a.layers.Add(a.layers[0].Copy()), a => a.layers.Clear(),
            a => a.events[0].secondary = float.NaN, a => a.events[0].property = LayerProperty.Opacity,
            a => a.events[1].value = -1, a => a.events[1].filter = (ScreenFilter)502 })
        {
            var sample = level.Copy();
            bad(sample);
            var failed = false;
            try { sample.CheckData(); }
            catch (InvalidDataException) { failed = true; }
            Require(failed, "잘못된 레이어와 효과 거절");
        }
        var shader = Resources.Load<Shader>("BeatArt/StagePost");
        Require(shader && !ShaderUtil.ShaderHasError(shader), "무대 후처리 셰이더");
    }

    private static void LinkedLayers()
    {
        var sample = StagePackage.Open(LevelFiles.StageExample);
        // 자유 편집 예제는 종전 13박자 악보를 바탕으로 만들었다. 공식 여정의 마지막 곡과 구분한다.
        var old = Level.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../Tools/Charts/BeforeJourney/BellThirteen.json")));
        var edited = new BeatChart(sample);
        var chart = new BeatChart(old);
        Require(edited.Hits.Length == chart.Hits.Length &&
            edited.Hits.Zip(chart.Hits, (a, b) => a.Note.HitBeat == b.Note.HitBeat &&
                a.Note.EndBeat == b.Note.EndBeat && a.StartBeat == b.StartBeat &&
                a.Note.noteType == b.Note.noteType && a.EndSeconds == b.EndSeconds).All(s => s),
            "무대 예제와 원본의 출발, 입력, 반격 시각 일치");
        var hand = sample.layers.First(l => l.id == "long");
        Near(hand.SpinAt(2.5f), hand.spin * 3, "시계가 박 사이에 멈춤");
        Near(hand.SpinAt(3), hand.spin * 3, "다음 박의 시작 각도");
        var look = StageEffects.Evaluate(edited, 41, new PreviewMix { BypassFilters = true }).Look;
        Require(!look.Active && StageEffects.Evaluate(edited, 41, new PreviewMix()).Look.Active, "효과 끄기는 미리보기에만 적용");
        var key = sample.events.First(e => e.layerId == "halo");
        var copy = PatternBundle.Capture(sample, new[] { key.id }, "시계 테두리");
        var target = Level.Empty();
        copy.Insert(target, new HashSet<string>(), 4);
        target.CheckData();
        Require(target.layers.Count == 2 && target.layers.Exists(l => l.id == "moon") &&
            target.layers.Exists(l => l.parentId == "moon" && l.id == "halo"), "다른 채보로 부모 레이어까지 복사");
        foreach (var id in new[] { "halo", "moon", "사라진 레이어" })
        {
            var broken = sample.Copy();
            broken.layers.First(l => l.id == "moon").parentId = id;
            var rejected = false;
            try { broken.CheckData(); }
            catch (InvalidDataException) { rejected = true; }
            Require(rejected, "잘못된 레이어 연결 거절 " + id);
        }
    }

    private static void PixelSheets(string folder)
    {
        var examples = Path.Combine(Application.dataPath, "Editor/SheetSamples");
        var data = Level.Empty();
        data.musicPath = "$Stage_1_2";
        data.defaultBpm = 120;
        data.events.Add(new LevelEvent { kind = CueKind.Tempo, TriggerBeat = 4.5f, value = 60 });
        var clock = new BeatClock(data);
        var files = Directory.GetFiles(examples, "*.json");
        Require(files.Length >= 8, "PixelFX 예시");
        foreach (var path in files)
        {
            var l = PixelFxSheet.Read(path, 4);
            Require(l.pixelArt && l.SheetFrame(clock, 3.95f) == -1 && l.SheetFrame(clock, 4) == 0 &&
                l.SheetFrame(clock, 4.75f) == 15, l.name + " 시작 박과 템포 변경 후의 칸");
            var last = l.FrameUV(l.frames - 1);
            Require(last.xMin >= 0 && last.yMin >= 0 && last.xMax <= 1.0001f && last.yMax <= 1.0001f, l.name + " 마지막 칸");
            data.layers.Add(l);
        }
        var clash = data.layers.Single(l => l.name == "parry");
        var torch = data.layers.Single(l => l.name == "torch");
        Require(clash.columns == 5 && clash.rows == 7 && clash.frames == 31 && clash.playback == SheetPlayback.Once,
            "마지막 줄의 남는 네 칸 제외");
        Near(clash.pivotY, 96f / 112, "검 맞받기 중심");
        Require(clash.SheetFrame(clock, 5.25f) == 30 && clash.SheetFrame(clock, 5.3f, true) == -1 &&
                clash.SheetFrame(clock, 4.25f) == 3 && torch.SheetFrame(clock, 6.25f) == 0,
            "마지막 칸, 종료, 되감기와 반복");
        var original = new StageLayer { frames = 4, columns = 2, rows = 2, framesPerBeat = 4, startBeat = 4 };
        Require(original.SheetFrame(clock, 3) == 0 && original.SheetFrame(clock, 4.75f) == 3 &&
            original.SheetFrame(clock, 5.25f) == 1, "기존 박 단위 시트");
        var packed = Path.Combine(folder, "시트.bmstage");
        StagePackage.Write(packed, data, data.musicPath);
        var reopened = StagePackage.Open(packed);
        Require(reopened.layers.Count == data.layers.Count && reopened.layers.All(l => l.linkedPng == null &&
            l.pixelArt && l.framesPerSecond == 30 && l.Picture.SequenceEqual(data.layers.Single(x => x.id == l.id).Picture)),
            "시트 원본 경로를 빼고 그림과 재생 정보 유지");

        var recipe = PixelFxSheet.Read(Path.Combine(Application.dataPath, "Resources/BeatArt/PixelFX/blade-lock.sheet.json"), 0);
        var live = PixelFxSheet.BladeLock();
        var texture = Resources.Load<Texture2D>("BeatArt/" + live.source);
        Require(texture && texture.filterMode == FilterMode.Point && texture.mipmapCount == 1 &&
            live.frames == recipe.frames && live.columns == recipe.columns && live.rows == recipe.rows &&
            live.framesPerSecond == recipe.framesPerSecond && live.pivotX == recipe.pivotX &&
            live.pivotY == recipe.pivotY && recipe.playback == SheetPlayback.Loop, "맞댄 검의 반복 시트");

        var hurt = PixelFxSheet.Hurt();
        var burst = PixelFxSheet.Read(Path.Combine(Application.dataPath, "Resources/BeatArt/PixelFX/crit-hit.sheet.json"), 0);
        var sparks = Resources.Load<Texture2D>("BeatArt/" + hurt.source);
        Require(sparks && sparks.width == 216 * hurt.columns && sparks.height == 136 * hurt.rows &&
            sparks.filterMode == FilterMode.Point && sparks.mipmapCount == 1 &&
            hurt.frames == burst.frames && hurt.columns == burst.columns && hurt.rows == burst.rows &&
            hurt.pivotX == burst.pivotX && hurt.pivotY == burst.pivotY && hurt.framesPerSecond == burst.framesPerSecond &&
            hurt.playback == SheetPlayback.Once && hurt.playback == burst.playback, "한 번 터지는 피격 불꽃");

        var json = Path.Combine(folder, "불티.json");
        File.Copy(clash.linkedPng, Path.Combine(folder, "parry.png"));
        void Reject(Action<Newtonsoft.Json.Linq.JObject> damage, string label)
        {
            var record = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(examples, "parry.json")));
            damage(record);
            File.WriteAllText(json, record.ToString());
            var rejected = false;
            try { PixelFxSheet.Read(json, 0); }
            catch (InvalidDataException) { rejected = true; }
            Require(rejected, label);
        }
        Reject(j => j["meta"]["image"] = "../parry.png", "시트가 다른 폴더를 가리킴");
        Reject(j => j["frames"][2]["frame"]["x"] = 0, "칸 순서가 맞지 않음");
        Reject(j => j["meta"]["pixelfx"]["columns"] = 0, "시트의 열이 0개");
        Reject(j => j["frames"][0]["duration"] = 200, "재생 시간이 서로 다른 칸");
    }

    private static void CustomArt(string folder)
    {
        var example = StagePackage.Open(LevelFiles.ArtExample);
        var bubble = example.layers.Single(l => l.id == example.customBoss.guard);
        Require(LevelFiles.IsExample(LevelFiles.ArtExample) && LevelFiles.IsExample(LevelFiles.StageExample) &&
            !LevelFiles.IsExample(Path.Combine(folder, "Hare.bmstage")), "그림 예제 원본만 덮어쓰기 방지");
        Require(bubble.frames == 90 && bubble.trail == ProjectileTrail.Picture &&
            example.layers.Any(l => l.id == bubble.particleId && l.slot == LayerSlot.Particle && l.frames == 16) &&
            example.layers.All(l => l.Picture != null), "예제의 이슬 방울과 꽃가루 시트");
        Require(example.events.Any(e => e.kind == CueKind.BossAnimation && e.TriggerBeat == 18 &&
            example.pattern.Any(n => n.id == e.ownerId && n.HitBeat == 20)), "나뭇잎 속에 숨는 동작과 방어 연결");

        var level = Level.Empty();
        StageLayer Sheet(string path, LayerSlot slot)
        {
            var clip = PixelFxSheet.Read(Path.Combine(Application.dataPath, "Editor/SheetSamples", path + ".json"), 0);
            clip.slot = slot;
            level.layers.Add(clip);
            return clip;
        }
        var move = Sheet("leaf-storm", LayerSlot.BossAnimation);
        var note = Sheet("torch", LayerSlot.Projectile);
        var trail = Sheet("hit-spark", LayerSlot.Particle);
        note.trail = ProjectileTrail.Picture;
        note.particleId = trail.id;
        note.particleSize = 1.4f;
        note.particleCount = 9;
        level.customBoss = new BossArt { name = "숲지기", idle = move.id, attack = note.id };
        var shot = new Note { HitBeat = 8, spell = BossSpell.Bolt };
        var cue = new LevelEvent { kind = CueKind.BossAnimation, TriggerBeat = 6, durationBeats = 4,
            ownerId = shot.id, layerId = move.id };
        var overlap = new LevelEvent { kind = cue.kind, TriggerBeat = 7, durationBeats = 1,
            layerId = move.id, repeat = true };
        level.pattern.Add(shot);
        level.events.Add(cue);
        level.events.Add(overlap);
        level.events.Add(new LevelEvent { kind = CueKind.Tempo, TriggerBeat = 7, value = 60 });
        var chart = new BeatChart(level);
        var mix = new PreviewMix();
        Require(shot.artId == null && level.ArtFor(shot) == note.id &&
            level.ArtFor(new Note { mechanic = Mechanic.Split }) == null &&
            level.ArtFor(new Note { spell = BossSpell.Requiem }) == null, "기본 노트는 특수 기술을 덮지 않음");
        Require(StageEffects.Evaluate(chart, 6, mix).Animation == cue &&
            StageEffects.Evaluate(chart, 7.5f, mix).Animation == overlap &&
            StageEffects.Evaluate(chart, 8, mix).Animation == cue &&
            StageEffects.Evaluate(chart, 10, mix).Animation == null, "겹친 보스 동작의 시작과 끝");
        mix.Muted = 1 << (int)CueTrack.Boss;
        Require(StageEffects.Evaluate(chart, 7, mix).Animation == null, "보스 트랙 숨김");
        Require(move.LoopFrame(chart.Clock, 6, 8) == Mathf.FloorToInt(move.framesPerSecond * 1.5f) % move.frames &&
            move.PoseFrame(1) == move.frames - 1 && move.PoseFrame(.5f) == move.frames / 2, "동작 길이와 BPM 변경");
        var doc = new ChartDocument(level);
        doc.ShowRhythm(true);
        doc.ChangeSelection(shot.id, false, false);
        doc.Move(8, 1);
        Near(doc.Data.events[0].TriggerBeat, 7, "채보 편집 시 연결한 보스 동작 이동");
        Near(doc.Data.events[1].TriggerBeat, 7, "독립 동작은 원래 박에 유지");
        doc.Navigate(-1, 8);
        var copy = level.Copy();
        copy.customBoss.name = "원본과 다른 이름";
        copy.layers[0].name = "도약";
        Require(level.customBoss.name == "숲지기" && move.name != copy.layers[0].name &&
            move.Picture == copy.layers[0].Picture, "보스와 동작 이력 분리, PNG 공유");
        var file = Path.Combine(folder, "새 보스.bmstage");
        var authored = new ChartDocument(level);
        authored.ChangeSelection(shot.id, false, false);
        authored.SaveAttack(8, "잎새 방패");
        var changed = authored.Data.Copy();
        changed.customBoss.attacks[0].notes[0].HitBeat = 2;
        Require(authored.Data.customBoss.attacks.Single().notes.Single().HitBeat == 0 &&
            level.customBoss.attacks.Count == 0, "보스 공격의 원본과 작업 이력 분리");
        StagePackage.Write(file, authored.Data, null);
        var opened = StagePackage.Open(file);
        var local = opened.customBoss.attacks.Single();
        Require(local.name == "잎새 방패" && local.notes.Single().artId == note.id &&
            local.cues.Single().layerId == move.id && local.cues[0].TriggerBeat == -2, "첫 입력에 맞춰 준비 동작도 저장");
        var placed = new ChartDocument(opened);
        placed.Paste(16, local.Bundle());
        placed.Paste(24, local.Bundle());
        var inserted = placed.Data.pattern.Last();
        Require(placed.Data.layers.Count == level.layers.Count && inserted.id != shot.id && inserted.HitBeat == 24 &&
            placed.Data.events.Last().TriggerBeat == 22 && placed.Data.events.Last().ownerId == inserted.id &&
            placed.Data.customBoss.Uses(inserted.artId), "공격을 두 번 놓아도 각 연출은 새 노트만 따라가며 그림을 중복 저장하지 않음");
        Require(opened.customBoss.name == level.customBoss.name && opened.events[1].repeat &&
            opened.layers.All(l => l.IsClip && l.Picture.SequenceEqual(level.layers.Single(o => o.id == l.id).Picture)) &&
            opened.layers[1].particleId == trail.id && opened.layers[1].particleCount == 9 &&
            opened.layers[1].particleSize == 1.4f, "보스와 파티클을 포함해 압축하고 열기");
        var store = Path.Combine(folder, "사용자 패턴.json");
        new PatternLibrary(store).Add(PatternBundle.Capture(level, new[] { shot.id, cue.id }, "숨기"));
        var bundle = new PatternLibrary(store).Items.Single();
        var destination = Level.Empty();
        var selection = new HashSet<string>();
        bundle.Insert(destination, selection, 4);
        bundle.Insert(destination, selection, 12);
        destination.CheckData();
        Require(bundle.layers.Count == 3 && destination.layers.Count == 3 &&
            destination.events.Last().ownerId == destination.pattern.Last().id &&
            destination.pattern.Last().artId == note.id, "다른 맵에 동작과 파티클 복사, 반복 시 같은 PNG 사용");
        destination.layers.Find(l => l.id == trail.id).name = "별도 수정";
        bundle.Insert(destination, selection, 20);
        destination.CheckData();
        var next = destination.layers.Single(l => l.id == destination.pattern.Last().artId);
        Require(destination.layers.Count == 5 && next.id != note.id && next.particleId != trail.id,
            "수정된 맵에 같은 패턴을 넣어도 이전 그림과 꼬리 보존");
        void Reject(Action<Level> corrupt, string title)
        {
            var broken = level.Copy();
            corrupt(broken);
            try { broken.CheckData(); }
            catch (InvalidDataException) { Require(true, title); return; }
            Require(false, title);
        }
        Reject(l => l.customBoss.idle = null, "기본 자세 누락");
        Reject(l => l.events[0].layerId = note.id, "동작에 노트 그림을 사용");
        Reject(l => l.layers[1].particleId = note.id, "자기 자신을 꼬리로 지정");
        Reject(l => l.layers[1].particleCount = 300, "입자 수 제한");
        Reject(l => l.pattern[0].artId = move.id, "노트 그림 누락");
        Reject(l => l.events[0].kind = CueKind.LayerMotion, "동작을 배경 레이어로 이동");
    }

    private static void StageFiles()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "BeatMonster-stage-" + Guid.NewGuid().ToString("N")));
        try
        {
            PixelSheets(folder.FullName);
            CustomArt(folder.FullName);
            var png = File.ReadAllBytes(Path.Combine(Application.dataPath, "Resources/BeatArt/Gear.png"));
            var l = new StageLayer { name = "톱니바퀴" };
            l.ReplacePicture(png, "내 그림.png");
            var source = Level.Empty();
            source.layers.Add(l);
            source.musicPath = "$Stage_1_2";
            var path = Path.Combine(folder.FullName, "새 무대.bmstage");
            StagePackage.Write(path, source, source.musicPath);
            var open = StagePackage.Open(path);
            Require(open.layers[0].Picture.SequenceEqual(png) && open.musicPath == source.musicPath &&
                !open.HasPackedSong && l.Picture == png, "내장곡 주소와 직접 넣은 그림 보존");
            var flat = Level.Parse(JsonConvert.SerializeObject(open));
            Require(flat.layers[0].Picture.SequenceEqual(png), "JSON에 포함한 그림");
            var song = Path.Combine(folder.FullName, "외부 음악.ogg");
            var bytes = new byte[] { 1, 2, 3, 4, 5 };
            File.WriteAllBytes(song, bytes);
            var packed = Path.Combine(folder.FullName, "다른 음악.zip");
            source.musicPath = song;
            StagePackage.Write(packed, source, song);
            File.Delete(song);
            open = StagePackage.Open(packed);
            Require(open.HasPackedSong && open.packedSong.data.SequenceEqual(bytes), "외부 음악은 묶음에서 읽기");
            var repack = Path.Combine(folder.FullName, "사본.bmstage");
            StagePackage.Write(repack, open, null);
            Require(StagePackage.Open(repack).packedSong.data.SequenceEqual(bytes), "다시 저장한 외부 음악");
            var chart = Path.Combine(folder.FullName, "level.json");
            using (var zip = new System.IO.Compression.ZipArchive(File.OpenRead(path)))
            {
                var picture = zip.Entries.Single(e => e.FullName.StartsWith("images/"));
                Directory.CreateDirectory(Path.Combine(folder.FullName, "images"));
                var target = Path.Combine(folder.FullName, picture.FullName);
                using (var src = zip.GetEntry("level.json").Open())
                using (var output = File.Create(chart)) src.CopyTo(output);
                var changed = File.ReadAllBytes(Path.Combine(Application.dataPath, "Resources/BeatArt/Road.png"));
                File.WriteAllBytes(target, changed);
                var edited = StagePackage.OpenJson(chart);
                Require(edited.layers[0].Picture.SequenceEqual(changed) && edited.layers[0].linkedPng == Path.GetFullPath(target),
                    "압축을 푼 뒤 그림 교체");
                Require(!JsonConvert.SerializeObject(edited).Contains("linkedPng"), "레벨에 로컬 그림 경로를 저장하지 않음");
            }
            File.WriteAllText(chart, "{'layers':[{'fileName':'images/../a.png'}]}");
            var failed = false;
            try { StagePackage.OpenJson(chart); }
            catch (InvalidDataException) { failed = true; }
            Require(failed, "그림 폴더 밖의 참조 거절");
            var original = l.Picture;
            var invalid = png.ToArray();
            invalid[17] = 1;
            failed = false;
            try { l.ReplacePicture(invalid, "크기 오류.png"); }
            catch (InvalidDataException) { failed = true; }
            Require(failed && l.Picture == original, "크기를 초과한 PNG를 거절하고 원본 유지");
        }
        finally { folder.Delete(true); }
    }

    private static void FinishAndRetry()
    {
        var level = Level.Empty();
        for (var i = 1; i <= 4; i++) level.pattern.Add(new Note { HitBeat = i * 2 });
        level.pattern.Add(new Note { HitBeat = 3, mechanic = Mechanic.Decoration });
        var chart = new BeatChart(level);
        Require(LevelManager.MaxHearts == 3 && level.retryOnMiss && level.Copy().retryOnMiss, "새 맵과 복제본은 하트 세 개로 시작");
        Require(chart.RequiredHits == 3 && chart.Hits.Length == 4, "65% 올림과 장식 제외");
        Near(chart.FinisherHitBeat, 9.7f, "마무리 박 유지");
        Near(chart.Clock.Duration(chart.FinisherHitBeat, chart.ResultBeat), 1.25f, "처치 연출 시간 확보");
        var session = new BattleSession(chart, Precise, TimingMode.Relaxed);
        session.Seek(0, false);
        var score = new LevelPlayerData();
        session.Resolved += t => score.AddJudgement(t.Judgement);
        Require(session.Press(false, 1) && session.Press(false, 1.82f), "정확과 이른 판정");
        var snapshot = session.Before(4, score);
        Require(snapshot.hits == 1 && snapshot.score.perfectCount == 1 && snapshot.score.earlyCount == 0 &&
            score.earlyCount == 1, "체크포인트에 걸친 이른 입력의 이중 점수 방지");
        score = snapshot.score;
        session.Seek(4, false, snapshot.hits);
        session.Tick(2.4f, false, false);
        Require(score.missCount == 1 && session.HitCount == 1, "실패를 성공 수에 넣지 않음");
        snapshot = session.Before(6, score);
        session.Seek(6, false, snapshot.hits);
        Require(session.HitCount == 1 && !session.CanFinishBoss, "이전 구간의 실패를 복원");
        session.Press(false, 3.19f);
        session.Press(false, 4);
        Require(session.CanFinishBoss && session.HitCount == 3 && score.lateCount == 1, "정확도와 무관한 성공 수");
        session.Seek(0, false);
        session.Tick(6, false, false);
        Require(session.Finished && !session.CanFinishBoss, "전부 놓친 결과");
        session.Seek(0, false);
        session.Tick(6, true, false, true);
        Require(session.Finished && !session.CanFinishBoss && session.Combo == 0, "실패 미리보기");
        level.clearHitPercent = 0;
        var original = new BattleSession(new BeatChart(level), Precise, TimingMode.Relaxed);
        original.Tick(6, false, false);
        Require(original.CanFinishBoss, "처치 기준을 지정하지 않은 레벨");
    }

    private static void CheckSongChoices()
    {
        var entries = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings.groups
            .Where(group => group != null).SelectMany(group => group.entries)
            .Where(entry => entry.address.StartsWith("Music/", StringComparison.Ordinal))
            .ToDictionary(entry => "$" + entry.address.Substring(6), entry => entry.AssetPath);
        var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var extra = 0;
        var scores = 0;
        var sample = Path.Combine(Application.temporaryCachePath, "song-" + Guid.NewGuid().ToString("N") + ".bmstage");
        try
        {
            foreach (var song in StageMusic.Browse())
            {
                Require(addresses.Add(song.address) && entries.ContainsKey(song.address) && files.Add(entries[song.address]),
                    "내장곡 주소와 음원 파일 " + song.address);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(entries[song.address]);
                Require(clip && clip.loadType == AudioClipLoadType.DecompressOnLoad &&
                    Mathf.Abs(clip.length - song.seconds) <= .04f && song.preview >= 0 && song.preview + 12 < clip.length,
                    "편집 가능한 곡과 미리 듣기 구간 " + song.title);
                if (song.stage != null)
                {
                    var endBeat = song.address switch
                    {
                        "$HydroRush" => 176,
                        "$HydroVania" => 160,
                        "$HydroMission" => 160,
                        "$HydroDarkness" => 192,
                        _ => 0
                    };
                    if (endBeat > 0)
                    {
                        var midi = Resources.Load<TextAsset>("ScoreMaps/" + song.address.Substring(1));
                        var strikes = MidiGuide.ForSong(midi.bytes, song.address).Parts.SelectMany(p => p.Notes)
                            .Where(n => n.Beat >= endBeat).ToArray();
                        Require(strikes.Length > 0 && strikes.Min(n => n.Beat) < endBeat + 4 &&
                            strikes.Max(n => n.Beat) * 60 / song.bpm + song.offset < clip.length,
                            "본편 이후의 반복 구간 악보 " + song.title);
                    }
                    continue;
                }
                Require(!string.IsNullOrWhiteSpace(song.title) && !string.IsNullOrWhiteSpace(song.artist) &&
                    song.bpm is >= 30 and <= 300 && song.meter is >= 1 and <= 64 &&
                    song.offset >= 0 && song.offset < clip.length && song.loudness is > -70 and < 0,
                    "곡 정보와 첫 박 " + song.title);
                if (song.score)
                {
                    var source = Resources.Load<TextAsset>("ScoreMaps/" + song.address.Substring(1));
                    Require(source, "내장 악보 " + song.title);
                    var guide = MidiGuide.ForSong(source.bytes, song.address);
                    Require(!guide.Changes && Mathf.Abs(guide.Bpm - song.bpm) < .02f && guide.Meter == song.meter &&
                        guide.Parts.Count > 0, "악보와 박자 " + song.title);
                    if (song.address == "$TuneBattleThree")
                    {
                        var active = guide.FindMelody(0, 32);
                        Require(active >= 0 && guide.Parts[active].Name == "Bass" && guide.FindMelody(0, 4) != active &&
                            guide.FindMelody(5000, 5032) == -1, "여덟 마디 연주, 한 마디 선율과 모든 악기가 쉬는 구간");
                    }
                    scores++;
                }

                var map = Level.Empty();
                song.ApplyTo(map);
                map.CheckData();
                StagePackage.Write(sample, map, map.musicPath);
                var copy = StagePackage.Open(sample);
                Require(copy.musicPath == song.address && copy.authorName == song.artist && copy.musicName == song.title &&
                    copy.packedSong == null && copy.defaultBpm == song.bpm && copy.beatsPerMeasure == song.meter &&
                    copy.startOffset == song.offset && new FileInfo(sample).Length < 16000,
                    "내장 음원은 주소를 저장 " + song.title);
                File.Delete(sample);
                extra++;
            }
        }
        finally
        {
            if (File.Exists(sample)) File.Delete(sample);
        }

        Require(extra > 0 && scores > 0 && extra > scores, "악보가 있는 곡과 없는 곡");
        Debug.Log($"[BeatMonster] 추가곡 {extra}개와 악보 {scores}개, 내장곡 주소 저장과 재로드 통과");
    }

    private static void CheckStageSounds()
    {
        var catalog = Resources.Load<TextAsset>("BeatCues/catalog");
        Require(catalog, "내장 효과음 목록");
        var sounds = Newtonsoft.Json.Linq.JObject.Parse(catalog.text)["sounds"];
        var ids = new HashSet<string>();
        foreach (var sound in sounds)
        {
            var id = (string)sound["id"];
            var clip = Resources.Load<AudioClip>("BeatCues/" + id);
            Require(!string.IsNullOrEmpty(id) && ids.Add(id) && !string.IsNullOrEmpty((string)sound["title"]) &&
                !string.IsNullOrEmpty((string)sound["group"]) && clip && clip.frequency == 48000 &&
                clip.channels == 1 && Mathf.Abs(clip.length * 1000 - (int)sound["ms"]) <= 1,
                "내장 효과음 ID, 제목, 분류, 재생 길이 " + id);
        }
        Require(ids.Count == 274, "8비트 효과음 수");
        var level = NewChart();
        var good = new LevelEvent { kind = CueKind.Sound, TriggerBeat = 0, preset = "sfx/block" };
        var bad = new LevelEvent { kind = CueKind.Sound, TriggerBeat = 0, preset = "sfx/unknown" };
        var late = new LevelEvent { kind = CueKind.Sound, TriggerBeat = 200, preset = "ui/Back" };
        level.events.AddRange(new[] { good, bad, late });
        var issues = ChartReview.Inspect(new BeatChart(level), 120);
        Require(issues.All(e => e.Id != good.id || !e.Blocking) && issues.Any(e => e.Id == bad.id && e.Blocking) &&
            issues.Any(e => e.Id == late.id && !e.Blocking && e.Message.Contains("끝난 뒤")), "없는 음원과 종료 뒤 효과음 구분");
    }

    private static void BattleMovementChecks()
    {
        var old = Level.Parse("{'chase':false}");
        Require(old.movement == BattleMovement.Legacy && old.Movement == BattleMovement.Stand &&
            !JsonConvert.SerializeObject(old).Contains("\"movement\""), "옛 맵의 제자리 선택 보존");
        Near(new BeatChart(old).Travel.At(3), 0, "옛 맵의 바닥 고정");
        old.chase = true;
        Near(new BeatChart(old).Travel.At(3), 3, "옛 맵의 달리기");

        var level = NewChart();
        level.pattern.Add(new Note { HitBeat = 4, durationBeats = 2, noteType = "Defend" });
        level.pattern.Add(new Note { HitBeat = 7, noteType = "Attack" });
        level.pattern.Add(new Note { HitBeat = 10, durationBeats = 2, noteType = "Defend" });
        level.events.Add(new LevelEvent { TriggerBeat = 1, kind = CueKind.TravelSpeed, value = 2 });
        level.events.Add(new LevelEvent { TriggerBeat = 3, kind = CueKind.Checkpoint });
        var mix = new PreviewMix();
        foreach (var mode in new[] { BattleMovement.Duel, BattleMovement.Stand, BattleMovement.Advance, BattleMovement.Pursuit })
        {
            level.SetMovement(mode);
            var copy = Level.Parse(JsonConvert.SerializeObject(level.Copy()));
            Require(copy.movement == mode && copy.Movement == mode && copy.RecordId == level.RecordId &&
                copy.chase == (mode is BattleMovement.Advance or BattleMovement.Pursuit), mode + " 복제와 저장");
            var chart = new BeatChart(copy);
            var travel = chart.Travel;
            var battle = new BattleSession(chart, Precise, TimingMode.Standard);
            StageEffects At(float beat) => StageEffects.Evaluate(chart, beat, mix, session: battle);
            if (mode is BattleMovement.Duel or BattleMovement.Stand)
            {
                Near(travel.At(17), 0, "제자리에서 추격 속도 무시");
                Require(At(2).Stride < 0 && At(14).Stride < 0, "달리는 자세 없음");
            }
            else if (mode == BattleMovement.Pursuit)
            {
                Near(At(4).Travel, 7, "추격 속도 반영");
                Near(At(6).Travel, 7, "버티는 중 추격 멈춤");
                Require(At(5).Stride < 0 && At(6.5f).Stride >= 0, "버티기 후 다시 달리기");
                mix.Muted = 1 << (int)CueTrack.Background;
                Near(At(5).Travel, 4, "속도 연출을 꺼도 발이 밀리지 않음");
                Near(At(8).Travel, 6, "기본 속도로 추격 재개");
                mix.Muted = 0;
            }
            else
            {
                battle.PreviewFrame(chart.Clock.SecondsAt(6.44f), false);
                Near(At(5).Travel, 0, "버티기가 있으면 깃발을 지나도 대기");
                Require(At(6.44f).Stride is > 0 and < 1 && At(6.7f).Stride < 0, "한 박 뒤 공격 전에 전진 완료");
                Near(At(7).Travel, travel.At(7), "전진 거리와 미리 보기 일치");
                battle.PreviewFrame(chart.Clock.SecondsAt(6.44f), true);
                Near(At(6.44f).Travel, 0, "놓친 버티기로는 전진하지 않음");
                battle.Tick(chart.Clock.SecondsAt(14), true, false);
                Near(At(14).Travel, travel.At(7), "다음 버티기 성공으로 한 번만 전진");
                battle.Seek(9, false, 1);
                Near(At(9).Travel, 0, "앞 구간에서 놓친 버티기는 복귀해도 실패로 남음");
                battle.Seek(9, false, 1);
                Near(At(9).Travel, 0, "같은 깃발에서 두 번 복귀해도 전진하지 않음");
                battle.Seek(0, false);
                Near(At(6.44f).Travel, 0, "다시 시작하면 걸음 초기화");
                battle.Seek(9, false);
                Near(At(9).Travel, travel.At(9), "깃발로 이동하면 앞 구간 복원");
                mix.ReduceMotion = true;
                Require(At(9).Stride < 0 && At(9).Travel == 0, "동작 줄이기에서는 배경 고정");
                mix.ReduceMotion = false;
            }
        }
        level.SetMovement(BattleMovement.Advance);
        level.pattern.Clear();
        var flags = new BeatChart(level).Travel;
        Require(flags.At(3) == 0 && flags.At(4) > 0 && flags.At(4) < flags.At(6), "버티기가 없을 때 깃발에서 한 걸음");
        level.events.Clear();
        Near(new BeatChart(level).Travel.At(8), 0, "깃발도 버티기도 없는 전진 맵");
    }

    private static void Feedback()
    {
        var level = Level.Empty();
        level.events.Add(new LevelEvent { kind = CueKind.BossCue, durationBeats = 4, preset = "Defend" });
        level.events.Add(new LevelEvent { kind = CueKind.CameraPan, durationBeats = 4, value = .12f, easing = Transition.Pulse });
        level.events.Add(new LevelEvent { kind = CueKind.Flash, durationBeats = 4, value = .4f });
        level.events.Add(new LevelEvent { kind = CueKind.TravelSpeed, durationBeats = 4, value = 2, easing = Transition.Pulse });
        var chart = new BeatChart(level);
        var mix = new PreviewMix();
        var before = StageEffects.Evaluate(chart, 2, mix);
        Near(before.Cue, 1, "보스 시범 길이");
        Require(before.GuardCue, "방어 동작");
        Near(before.PanX, .12f, "왕복 이동의 중간");
        Near(StageEffects.Evaluate(chart, 4, mix).PanX, 0, "왕복 이동 종료");
        Near(StageEffects.Evaluate(chart, 5, mix).Travel, 5 + 8 / Mathf.PI, "왕복 이동 거리");
        mix.ReduceMotion = mix.HideFlashes = true;
        var reduced = StageEffects.Evaluate(chart, 2, mix);
        Near(reduced.Travel + reduced.PanX + reduced.Flash, 0, "움직임과 섬광 끄기");
        var large = new Target(new Note { size = 4, noteType = "Defend", skin = Skin.Sword, durationBeats = 2 },
            chart.Clock, level, 41);
        Near(large.Windows(TimingMode.Relaxed, Precise).bad, .31f, "큰 버티기 판정 상한");
        Near(large.Windows(TimingMode.Standard, Precise).bad, .245f, "표준 상한");
        Near(large.Windows(TimingMode.Precise, Precise).bad, .2f, "정밀 상한");
        Near(large.ReleaseMargin(TimingMode.Relaxed), .095f, "해제 여유");
        var bad = new[] { "{'movement':999}", "{'events':[{'kind':999}]}", "{'pattern':[{'flight':99}]}",
            "{'clearHitPercent':101}", "{'pattern':[{'durationBeats':2,'noteType':'Attack'}]}" };
        foreach (var json in bad)
        {
            var rejected = false;
            try { Level.Parse(json); }
            catch (InvalidDataException) { rejected = true; }
            Require(rejected, "잘못된 JSON 거절 " + json);
        }
        var midi = Resources.Load<TextAsset>("ScoreMaps/HydroCrisis").bytes;
        foreach (var size in new[] { 0, 13, 22, midi.Length - 1 })
        {
            var rejected = false;
            try { _ = new MidiGuide(midi.Take(size).ToArray()); }
            catch (InvalidDataException) { rejected = true; }
            Require(rejected, "손상된 MIDI 거절 " + size);
        }
    }

    private static void Reactions()
    {
        var level = Level.Empty();
        var owner = new Note { HitBeat = 4, durationBeats = 1, noteType = "Defend" };
        level.pattern.Add(owner);
        var spark = new LevelEvent { TriggerBeat = 4, kind = CueKind.Shake, durationBeats = 1, value = 5,
            ownerId = owner.id, condition = CueCondition.Contact };
        var flash = new LevelEvent { TriggerBeat = 5, kind = CueKind.Flash, durationBeats = 1, value = .3f,
            ownerId = owner.id, condition = CueCondition.Hit };
        var fail = new LevelEvent { TriggerBeat = 5, kind = CueKind.Sound, condition = CueCondition.Defeat };
        level.events.AddRange(new[] { spark, flash, fail });
        var chart = new BeatChart(level);
        var session = new BattleSession(chart, Precise, TimingMode.Relaxed);
        var mix = new PreviewMix();
        session.Seek(0, false);
        Require(session.EvaluateCue(spark, out _) == CueResult.Pending, "입력 전 접촉음 대기");
        session.Press(true, 1.83f);
        spark.TriggerBeat = 3;
        Require(session.EvaluateCue(spark, out var contact) == CueResult.Ready, "버티기 준비");
        Near(contact, 4, "검을 미리 대도 접촉 연출은 시작 박에 맞춤");
        session.Release(1.89f);
        var release = new LevelEvent { ownerId = owner.id, TriggerBeat = 3, condition = CueCondition.Miss };
        Require(session.EvaluateCue(release, out var struck) == CueResult.Ready, "도착 전에 방어를 해제함");
        Near(struck, 4, "먼 곳에서 탄이 사라지지 않음");
        session.Seek(0, false);
        spark.TriggerBeat = 4;
        session.Press(true, 2.12f);
        Require(session.EvaluateCue(spark, out var start) == CueResult.Ready, "받은 순간 접촉 반응");
        Near(start, 4.24f, "늦게 받으면 늦게 시작");
        Near(StageEffects.Evaluate(chart, 4.24f, mix, session: session).Shake, 5, "받은 순간의 충격");
        session.Release(2.24f);
        Require(session.EvaluateCue(flash, out _) == CueResult.Skipped, "조기 해제 뒤 성공 효과 제외");
        Near(StageEffects.Evaluate(chart, 5, mix, session: session).Flash, 0, "실패 섬광 제외");
        Require(session.EvaluateCue(fail, out _) == CueResult.Ready, "처치 실패");
        session.Seek(0, false);
        session.Tick(2.5f, true, false);
        Near(StageEffects.Evaluate(chart, 5.5f, mix, session: session).Flash, .15f, "성공 섬광");
        Require(session.EvaluateCue(fail, out _) == CueResult.Skipped, "성공할 때 실패 효과 제외");
        session.Seek(0, false);
        session.Tick(2.55f, false, false);
        Require(session.EvaluateCue(spark, out _) == CueResult.Skipped, "놓친 탄의 접촉음 제외");
        flash.ownerId = "missing";
        Require(ChartReview.Inspect(chart, 30).Any(i => i.Blocking && i.Id == flash.id), "조건에 필요한 대상 누락");
        flash.Unlink();
        Require(flash.condition == CueCondition.Beat, "연결 해제 시 정시 재생");
    }

    private static void RhythmEditing()
    {
        var level = NewChart();
        var hold = new Note { HitBeat = 8, durationBeats = 2, noteType = "Defend" };
        level.pattern.Add(hold);
        level.events.AddRange(new[]
        {
            new LevelEvent { kind = CueKind.CameraZoom, TriggerBeat = 7.5f, durationBeats = .5f, ownerId = hold.id },
            new LevelEvent { kind = CueKind.Burst, TriggerBeat = 9, ownerId = hold.id },
            new LevelEvent { kind = CueKind.Sound, TriggerBeat = 10, ownerId = hold.id, condition = CueCondition.Hit },
            new LevelEvent { kind = CueKind.Weather, TriggerBeat = 8, durationBeats = 16 },
            new LevelEvent { kind = CueKind.Checkpoint, TriggerBeat = 18 }
        });
        var doc = new ChartDocument(level);
        doc.ChangeSelection(hold.id, false, true);
        doc.ShowRhythm(true);
        Require(doc.Selection.SetEquals(new[] { hold.id }) && !doc.Dirty, "채보만 볼 때 연결된 연출 숨김");
        doc.Move(4, 1);
        Require(doc.Data.events.Select(e => e.TriggerBeat).SequenceEqual(new[] { 8.5f, 10, 11, 8, 18 }),
            "버티기 연출만 이동하고 날씨와 깃발 유지");
        doc.Apply("끝박", 4, (data, _) => data.pattern[0].durationBeats = 4);
        Require(doc.Data.events.Select(e => e.TriggerBeat).SequenceEqual(new[] { 8.5f, 11, 13, 8, 18 }),
            "시작, 버티는 중, 끝박에 맞춘 연출");
        var copy = doc.Capture("검 맞대기");
        doc.Paste(24, copy);
        var last = doc.Data.pattern.Last();
        Require(last.HitBeat == 24 && doc.Selection.SetEquals(new[] { last.id }) &&
            doc.Data.events.Where(e => e.ownerId == last.id).Select(e => e.TriggerBeat)
                .SequenceEqual(new[] { 23.5f, 26f, 28f }), "첫 입력 기준으로 연출 복사");
        doc.Delete(4);
        Require(doc.Data.pattern.Count == 1 && doc.Data.events.Count == 5, "숨은 연결만 삭제");
        doc.Navigate(-1, 4);
        doc.LockedTracks = 1 << (int)CueTrack.Camera;
        var before = doc.Data;
        try { doc.Move(4, 1); } catch (InvalidOperationException) { }
        Require(doc.Data == before, "카메라 잠금 시 제자리 유지");
        doc.LockedTracks = 0;
        var cast = SpellPreset.Create(BossSpell.Shrapnel, new BeatClock(level), 32);
        doc.Paste(32, cast);
        var shell = doc.Data.pattern[^4];
        var first = doc.Data.pattern[^3];
        doc.Move(4, 2);
        Near(doc.Data.pattern[^4].HitBeat, shell.HitBeat + 2, "분열 원본 동반 이동");
        Near(doc.Data.events.Last().TriggerBeat, shell.HitBeat + 2, "폭발음 동반 이동");
        doc.ChangeSelection(first.id, false, false);
        doc.Move(4, -.5f);
        Near(doc.Data.pattern[^4].HitBeat, shell.HitBeat + 1.5f, "첫 조각 예고 시간 보존");
        Near(doc.Data.pattern[^2].HitBeat, 34.5f, "다른 조각 제자리");
        var partial = doc.Data;
        try { doc.Delete(4); } catch (InvalidOperationException) { }
        Require(doc.Data == partial, "묶음의 일부만 삭제하지 않음");
        doc.ChangeSelection(first.id, false, true);
        var bundle = doc.Capture("세 갈래");
        Require(bundle.notes.Count == 4 && bundle.cues.Count == 1, "숨긴 몸통과 소리를 함께 저장");
        doc.Delete(4);
        Require(doc.Data.pattern.All(n => n.groupId != first.groupId) && doc.Data.events.All(e => e.ownerId != shell.id),
            "묶음 삭제 뒤 남은 폭발 없음");
        doc.Navigate(-1, 4);
        doc.ShowRhythm(false);
        Require(doc.Data == partial && doc.Data.events.Last().ownerId == shell.id, "전투 화면과 실행 취소");
    }

    private static void Document()
    {
        var level = NewChart();
        var n = new Note { HitBeat = 4, noteType = "Defend", groupId = "pair" };
        var e = new LevelEvent { TriggerBeat = 3, ownerId = n.id, playDustParticle = false, isCheckpoint = true };
        level.pattern.Add(n);
        level.events.Add(e);
        var doc = new ChartDocument(level);
        doc.ChangeSelection(n.id, false, true);
        var copy = PatternBundle.Capture(level, doc.Selection, "복제");
        doc.Paste(8, copy);
        var created = doc.Data.pattern[1];
        Near(created.HitBeat, 9, "혼합 복제 기준");
        Require(created.id != n.id && created.groupId != n.groupId && doc.Data.events[1].ownerId == created.id, "연결 ID 교체");
        doc.Navigate(-1, 9);
        Require(!doc.Dirty && doc.Data.events.Count == 1 && doc.Selection.Count == 2, "실행 취소");
        doc.Navigate(1, 3);
        Require(doc.Dirty && doc.Data.pattern.Count == 2, "다시 실행");
        doc.Selection.Clear();
        doc.Selection.UnionWith(new[] { n.id, created.id });
        var failed = false;
        try { doc.Join(8); }
        catch (InvalidOperationException) { failed = true; }
        Require(failed && doc.Data.pattern.Count == 2, "체크포인트를 가로지르는 버티기 거절");
        doc.Apply("체크포인트 해제", 8, (data, _) => data.events[1].isCheckpoint = false);
        doc.Join(8);
        Near(doc.Data.pattern[0].EndBeat, 9, "버티기 연결");
        var json = JsonConvert.SerializeObject(doc.Data);
        var restored = Level.Parse(json);
        Require(restored.events[0].playDustParticle == false && restored.events[0].Checkpoint, "이전 이벤트 왕복");
        Require(new BeatChart(restored).HasCheckpoint, "이전 형식의 깃발도 왜곡 준비에 포함");
        Require(restored.pattern[0].IsHold && restored.levelUuid == level.levelUuid, "유지와 기록 ID");
        var previous = doc.Data;
        doc.Apply("음악 교체", 8, (data, _) => data.musicPath = "$HydroTruth", 0);
        Require(doc.Peek(-1) == previous && doc.Peek(1) == null && doc.Data.musicPath == "$HydroTruth",
            "불러오기 성공 전까지 이력 보존");
        doc.Navigate(-1, 4);
        Require(doc.Cursor == 8 && doc.Peek(1).musicPath == "$HydroTruth", "곡에 따른 위치 복원");
        doc.Navigate(1, 7);
        Require(doc.Cursor == 4 && doc.Data.musicPath == "$HydroTruth", "곡 교체 다시 실행");
    }

    private static void OwnedEdits()
    {
        var level = Level.Empty();
        var first = new Note { HitBeat = 4, noteType = "Defend" };
        var second = new Note { HitBeat = 5, noteType = "Defend" };
        var linked = new LevelEvent
        {
            TriggerBeat = 5.1f, durationBeats = .77f, kind = CueKind.Burst,
            ownerId = second.id, condition = CueCondition.Hit, locked = true
        };
        level.pattern.AddRange(new[] { first, second });
        level.events.Add(linked);
        var doc = new ChartDocument(level);
        doc.ChangeSelection(linked.id, false, true);
        Require(doc.Selection.SetEquals(new[] { second.id, linked.id }), "연출에서 입력으로 묶음 선택");
        var rejected = false;
        try { doc.Delete(5); }
        catch (InvalidOperationException) { rejected = true; }
        Require(rejected && !doc.Dirty && doc.Data.pattern.Count == 2, "잠긴 연결의 입력 삭제 거절");
        doc.Selection.Add(first.id);
        rejected = false;
        try { doc.Join(4); }
        catch (InvalidOperationException) { rejected = true; }
        Require(rejected && !doc.Dirty, "잠긴 연결의 버티기 변환 거절");
        doc.Apply("잠금 해제", 4, (data, _) => data.events[0].locked = false);
        doc.Join(4);
        Require(doc.Data.events[0].ownerId == first.id, "끝박의 반응을 버티기로 이전");
        doc.ChangeSelection(linked.id, false, false);
        doc.Move(4, 0, true);
        Near(doc.Data.events[0].TriggerBeat, 5, "연출 시작 박 맞춤");
        Near(doc.Data.events[0].EndBeat, 6, "연출 끝 박 맞춤");
    }

    private static void Draft()
    {
        const int rate = 22050;
        var pcm = new float[rate * 20];
        var random = new System.Random(7);
        for (var beat = 1; beat < 39; beat++)
            for (var i = 0; i < 1000; i++)
                pcm[beat * rate / 2 + i] = (float)((random.NextDouble() - .5) * Math.Exp(-i / 200d));
        var detector = new MusicAnalysis.Detector(rate);
        detector.Push(pcm);
        var audio = detector.Complete();
        Require(audio.Candidates.Any(c => Mathf.Abs(c.Bpm - 120) < .35f), "합성 120 BPM");
        var level = NewChart();
        level.pattern.Add(new Note { HitBeat = 4, locked = true });
        level.pattern.Add(new Note { HitBeat = 9 });
        var doc = new ChartDocument(level);
        var preview = new PatternDraft(doc, audio, 0, 32, new DraftOptions());
        Require(preview.Protected == 1 && preview.Removed.Count == 1 && level.pattern.Count == 2, "초안과 잠금 보존");
        Require(!ChartReview.Inspect(new BeatChart(preview.Preview), audio.Length).Any(i => i.Blocking), "생성 초안 무충돌");
        var fast = new PatternDraft(doc, audio, 0, 32, new DraftOptions { DartEveryBars = 1, MaximumVisible = 16 });
        var steady = new PatternDraft(doc, audio, 0, 32, new DraftOptions { DartEveryBars = 0, MaximumVisible = 16 });
        var slow = new PatternDraft(doc, audio, 0, 32, new DraftOptions
            { CutMilliseconds = 1180, DartEveryBars = 0, MaximumVisible = 16 });
        var quick = fast.Preview.pattern.Where(n => n.flight == Flight.Dart).ToArray();
        Require(quick.Length > 0 && quick.Length == fast.Darts && steady.Darts == 0 && slow.Darts == 0,
            "속공 간격과 생성 수");
        Require(quick.All(n => !n.IsHold && !n.IsGuard && !n.locked && fast.Added.Contains(n.id)) &&
                quick.GroupBy(n => Mathf.FloorToInt(n.HitBeat / 4)).All(g => g.Count() == 1),
            "새 베기에만 한 마디당 속공 한 번");
        var flightClock = new BeatClock(level);
        foreach (var n in quick)
        {
            Near(flightClock.Duration(n.HitBeat - n.leadBeats, n.HitBeat), BeatClock.DartSeconds, "속공 비행 초");
            Require(flightClock.Duration(n.HitBeat - n.leadBeats - n.windupBeats, n.HitBeat - n.leadBeats) >=
                BeatClock.DartPrepareSeconds && n.leadBeats + n.windupBeats >= 2.5f, "속공을 당길 준비 시간");
        }
        var beats = steady.Preview.pattern.Select(n => (n.HitBeat, n.EndBeat, n.noteType)).ToArray();
        Require(fast.Preview.pattern.Select(n => (n.HitBeat, n.EndBeat, n.noteType)).SequenceEqual(beats)
            && slow.Preview.pattern.Select(n => (n.HitBeat, n.EndBeat, n.noteType)).SequenceEqual(beats),
            "비행 속도와 속공 빈도를 바꿔도 판정 박과 역할 고정");
        Require(slow.Preview.pattern.Where(n => slow.Added.Contains(n.id)).All(n =>
            Mathf.Abs(flightClock.Duration(n.HitBeat - n.leadBeats, n.HitBeat) -
                (n.IsHold ? 1.44f : n.IsGuard ? 1.25f : 1.18f)) < .0001f), "역할별 비행 시간");
        Require(!doc.Dirty && level.pattern.Count == 2 && level.pattern[0].locked, "속도 초안 원본 유지");
        var occupied = new Note { HitBeat = 6.5f, leadBeats = 1, locked = true };
        var linked = new Note { HitBeat = 21 };
        level.pattern.AddRange(new[] { occupied, linked });
        level.events.Add(new LevelEvent { TriggerBeat = 33, ownerId = linked.id, kind = CueKind.Sound });
        var sparse = new PatternDraft(doc, audio, 0, 32,
            new DraftOptions { MaximumVisible = 1, Demonstrate = false });
        var hits = new BeatChart(sparse.Preview).Hits;
        Require(hits.Any(t => t.Note.id == linked.id) && sparse.Preview.events.Any(e => e.ownerId == linked.id),
            "범위 밖 반응에 연결된 입력 보존");
        Require(hits.Where(t => sparse.Added.Contains(t.Note.id)).All(a => hits.All(b => a == b ||
            a.StartBeat >= b.Note.EndBeat || b.StartBeat >= a.Note.EndBeat)), "발사 후 겹치는 탄도 최대 노출에 포함");
        level.pattern.Clear();
        level.events.Clear();
        var crossing = new Note { HitBeat = 6, durationBeats = 8, noteType = "Defend" };
        var separate = new Note { HitBeat = 24, durationBeats = 1, noteType = "Defend" };
        level.pattern.AddRange(new[] { crossing, separate });
        var partial = new PatternDraft(doc, audio, 0, 32, new DraftOptions(), new HashSet<int> { 2 });
        Require(!partial.Removed.Contains(crossing.id) && partial.Removed.Contains(separate.id),
            "꺼 둔 마디와 겹치는 긴 방어만 보호");
        foreach (var boss in new[] { "Sparrow", "Toadstool", "SteamCrab", "MoonOwl", "BellWraith" })
        {
            var song = NewChart();
            song.bossId = boss;
            song.pattern.Add(new Note { HitBeat = 4, locked = true });
            var origin = new ChartDocument(song);
            var options = new DraftOptions { MaximumVisible = 6, Difficulty = 2, AllowHolds = false, DartEveryBars = 0 };
            var plain = new PatternDraft(origin, audio, 0, 32, options);
            options.UseBossSpells = true;
            var cast = new PatternDraft(origin, audio, 0, 32, options);
            var test = new BeatChart(cast.Preview);
            // 이 시험 음원은 정박만 있다. 반 박을 요구하는 기술이 들어가면 안 된다.
            var even = boss is "Sparrow" or "Toadstool" or "BellWraith";
            Require(even ? cast.Casts > 0 : cast.Casts == 0, boss + " 정박과 맞는 기술만 배치");
            var baseline = new BeatChart(plain.Preview);
            Require(cast.Inputs == plain.Inputs && test.Hits.Select(t => (t.Note.HitBeat, t.Note.noteType))
                .SequenceEqual(baseline.Hits.Select(t => (t.Note.HitBeat, t.Note.noteType))), boss + " 입력 박과 손 순서 유지");
            Require(test.Launches.Where(t => t.Note.locked).Single().Note.spell == BossSpell.None &&
                (!even || test.Launches.Any(t => t.Note.spell == SpellPreset.Signature(boss))), "잠금과 대표 기술");
            foreach (var group in test.Hits.Where(t => !string.IsNullOrEmpty(t.Note.groupId)).GroupBy(t => t.Note.groupId))
                Require(SpellPreset.Matches(group.First().Note.spell, group.ToArray(), 0) &&
                    group.Count() == SpellPreset.HitCount(group.First().Note.spell), boss + " 기술 구절 전체 일치");
            Require(!ChartReview.Inspect(test, audio.Length).Any(i => i.Blocking), boss + " 기술 초안 검사");
            Require(test.Launches.All(t => test.Launches.Count(x => x.StartBeat <= t.StartBeat &&
                t.StartBeat < x.Note.EndBeat) <= options.MaximumVisible), "대기 중인 탄도 동시에 보이는 수에 포함");
            options.MaximumVisible = 4;
            var tight = new PatternDraft(origin, audio, 0, 32, options);
            var visible = new BeatChart(tight.Preview).Launches;
            Require(visible.All(t => visible.Count(x => x.StartBeat <= t.StartBeat && t.StartBeat < x.Note.EndBeat) <= 4),
                "기술보다 화면의 탄 수 제한 우선");
            if (boss == "Sparrow") Require(tight.Casts == 0, "깃살 세 발이 자리에 안 맞으면 생략");
            if (boss == "BellWraith")
                Require(tight.Casts == 1 && visible.Any(t => t.Note.spell == BossSpell.Toll),
                    "네 발 기술 대신 박이 맞는 종 치기 선택");
            options.MaximumVisible = 1;
            var single = new PatternDraft(origin, audio, 0, 32, options);
            Require(single.Casts == 0 && single.Preview.pattern.All(n => string.IsNullOrEmpty(n.groupId)),
                "한 발 제한일 때 동시 소환 제외");
        }
        var silent = new MusicAnalysis.Detector(rate);
        silent.Push(new float[rate * 10]);
        Require(silent.Complete().Candidates.Count == 0, "무음 후보 제외");
    }

    private static void MidiFormat()
    {
        // 96틱 뒤 같은 상태의 벨로시티 0으로 끄는 한 박짜리 음표.
        var bytes = new byte[]
        {
            77, 84, 104, 100, 0, 0, 0, 6, 0, 0, 0, 1, 0, 96,
            77, 84, 114, 107, 0, 0, 0, 11, 0, 144, 60, 90, 96, 60, 0, 0, 255, 47, 0
        };
        var score = new MidiGuide(bytes);
        var note = score.Parts.Single().Notes.Single();
        Require(note.Length == 1 && note.Pitch == 60 && note.Velocity == 90, "MIDI 상태 생략과 음 길이");
        bytes[25] = 255;
        var rejected = false;
        try { _ = new MidiGuide(bytes); }
        catch (InvalidDataException) { rejected = true; }
        Require(rejected, "MIDI 채널 값 범위 오류 거절");
    }

    private static void Production()
    {
        var worlds = StageCatalog.Read();
        var ids = new HashSet<string>();
        var cast = new HashSet<string>();
        var pictures = new HashSet<Sprite>();
        void CheckBoss(Boss boss)
        {
            Require(boss && cast.Add(boss.bossId), "내장 스테이지마다 다른 보스");
            boss.InitNoteMap();
            Require(boss.noteMap["Defend"].hitSound && boss.noteMap["Attack"].hitSound &&
                boss.noteMap["Defend"].hitSound != boss.noteMap["Attack"].hitSound, boss.bossName + " 베기와 방어음");
            foreach (var frame in new[] { boss.displaySprite, boss.windupSprite, boss.strikeSprite, boss.deadSprite,
                         boss.CutSprite, boss.GuardSprite, boss.weaponSprite })
                Require(frame && pictures.Add(frame), boss.bossName + " 고유한 자세와 전용 탄");
            Require(boss.displaySprite.rect.size == new Vector2(768, 640) &&
                boss.displaySprite.pivot == new Vector2(384, 0) &&
                boss.displaySprite.rect.size == boss.strikeSprite.rect.size &&
                boss.displaySprite.rect.size == boss.windupSprite.rect.size &&
                boss.displaySprite.rect.size == boss.deadSprite.rect.size, boss.bossName + " 발 위치와 원화 크기");
        }
        var sample = StagePackage.Open(LevelFiles.StageExample);
        var example = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/08.Prefabs/Boss/Cast/{sample.bossId}.prefab");
        Require(example && example.GetComponent<Boss>().bossId == sample.bossId, "편집 예제의 보스");
        Require(worlds.Length == 4 && worlds.All(w => w.stages.Length == 4) &&
                worlds.All(w => w.name != "GreenGround"), "공식 여정 네 지역과 열여섯 전투");
        // 실제 곡에서 연타를 줄여도 경고 목록의 묶기와 분리를 따로 검사한다.
        var burst = Level.Empty();
        burst.defaultBpm = 158;
        foreach (var at in new[] { 2f, 2.5f, 3f, 5f, 5.5f })
            burst.pattern.Add(new Note { HitBeat = at });
        var rapid = ChartReview.Inspect(new BeatChart(burst), 0);
        var combined = ChartReview.Summarize(rapid);
        Require(rapid.Count == 3 && combined.Count == 2 && combined[0].Message.Contains("2회") &&
            combined[1].Beat == 5.5f && combined.All(row => row.FastHalfBeat), "연달아 빠른 두 타와 따로 떨어진 한 타");
        var crowded = Level.Empty();
        crowded.defaultBpm = 158;
        foreach (var at in new[] { 4f, 4.5f, 4.75f, 5.25f, 6f, 6f }) crowded.pattern.Add(new Note { HitBeat = at });
        var checkedGaps = ChartReview.Inspect(new BeatChart(crowded), 0);
        Require(checkedGaps.Count(i => i.FastHalfBeat) == 1 && checkedGaps.Count(i => i.Blocking) == 1 &&
            checkedGaps.Count(i => !i.Blocking && !i.FastHalfBeat) == 2, "반 박, 4분의 1박, 반 박 선 밖, 같은 박 구분");
        Require(ChartReview.Summarize(checkedGaps).Count == 3, "연달아 나와도 짧은 간격과 정박을 구분");
        burst.defaultBpm = 200;
        Require(ChartReview.Inspect(new BeatChart(burst), 0).All(i => !i.FastHalfBeat), "160ms보다 빠른 반 박은 주의로 유지");

        Near(LevelFiles.TrackGain("HydroBeacon.mp3"), 1, "외부 음악은 원래 음량으로 재생");
        Near(LevelFiles.TrackGain("$HydroBeacon"), 1.21f, "작은 곡의 증폭 상한");
        Require(LevelFiles.TrackGain("$HydroMarch") > 1 && LevelFiles.TrackGain("$HydroVaniaFirst") < 1,
            "진군곡과 버섯 숲의 음량 차이 보정");

        var tunes = new HashSet<string>();
        var density = 0f;
        var skills = new HashSet<BossSpell>();
        var lessons = new HashSet<string>();
        var total = 0;
        for (var world = 0; world < worlds.Length; world++)
        foreach (var stage in worlds[world].stages)
        {
            var level = stage.ReadLevel();
            Require(Resources.Load<TextAsset>(level.loadedPath.Substring(1)) == stage.levelFileAsset,
                $"선곡과 내장 파일 경로 일치   {level.levelName}");
            Require(stage.boss.bossId == level.bossId && ids.Add(level.levelUuid), "보스와 고유 ID");
            if (level.formatVersion >= 2) CheckBoss(stage.boss);
            var chart = new BeatChart(level);
            Require(level.retryOnMiss && chart.Cues.Any(e => e.Checkpoint && e.TriggerBeat > 0),
                level.levelName + " 하트와 복귀 지점");
            Require(level.landmark != Landmark.Classic && !string.IsNullOrWhiteSpace(level.story), "장소와 여정");
            var expectedMovement = level.landmark switch
            {
                Landmark.Village or Landmark.Grove or Landmark.Cloister or Landmark.Gallery => BattleMovement.Duel,
                Landmark.Mill or Landmark.Viaduct or Landmark.Drawbridge => BattleMovement.Advance,
                Landmark.Mine or Landmark.Pass => BattleMovement.Pursuit,
                _ => BattleMovement.Stand
            };
            Require(level.movement == expectedMovement && chart.Cues.Any(e => e.kind == CueKind.TravelSpeed) ==
                (expectedMovement == BattleMovement.Pursuit), level.levelName + " 장소에 맞는 걸음과 이동 연출");
            var pickup = MidiGuide.PickupBeats(level.musicPath);
            var fileStart = level.startOffset - chart.Clock.SecondsAt(pickup);
            Near(fileStart, .03f, level.levelName + " 예비박에서 첫 소절까지 재생", .001f);
            Require(tunes.Add(level.musicPath) && pickup is >= 0 and < 4 && fileStart is >= 0 and <= .21f &&
                    level.defaultBpm >= 128 && chart.Clock.SecondsAt(chart.EndBeat) >= 65, "곡 중복, 중간 시작과 짧은 곡 없음");
            Require(level.RecordId != level.levelUuid && !string.IsNullOrWhiteSpace(level.RecordId), "이전 최고 기록과 분리");
            var actual = chart.Hits.Length / chart.Clock.SecondsAt(chart.EndBeat);
            Require(actual > density, level.levelName + " 초당 입력 수 증가");
            density = actual;
            var spells = level.pattern.Select(n => n.spell).Where(s => s > BossSpell.Bolt).Distinct().ToArray();
            var style = SpellPreset.ForBoss(level.bossId);
            var signature = level.bossId == "Toadstool" ? BossSpell.SpringCap : SpellPreset.Signature(level.bossId);
            Require(style.Count > 0 && spells.Contains(signature) &&
                spells.All(s => style.Contains(s)) && spells.Except(skills).Any(), level.levelName + " 보스에 맞는 기술과 새 동작");
            Require(!spells.Any(s => s is BossSpell.FireFan or BossSpell.TwinFlame), "불꽃 예제는 직접 고른 경우에만 사용");
            var holds = chart.Hits.Where(t => t.Note.IsHold).ToArray();
            Require(world > 0 || chart.Launches.All(t => t.Note.mechanic == Mechanic.Normal && !t.Note.IsHold),
                level.levelName + " 첫 지역에서는 짧은 베기와 방어만 사용");
            Require(world >= 2 || chart.Hits.All(t => t.BracedBy == null), "거미전 전에는 한 손씩 입력");
            foreach (var cue in chart.Cues.Where(e => e.kind == CueKind.Tutorial))
            {
                var target = chart.TargetWithId(cue.ownerId);
                Require(lessons.Add(cue.id) && target != null && target.Note.Required && target.BracedBy == null &&
                    target.Note.noteType == cue.preset && cue.TriggerBeat >= target.StartBeat &&
                    cue.TriggerBeat < target.Note.HitBeat && !string.IsNullOrWhiteSpace(cue.text),
                    level.levelName + " 처음 만난 탄과 안내 연결 " + cue.id);
                var edit = new ChartDocument(level);
                edit.ShowRhythm(true);
                edit.ChangeSelection(cue.ownerId, false, false);
                edit.Move(target.Note.HitBeat, .125f);
                Near(edit.Data.events.Single(e => e.id == cue.id).TriggerBeat, cue.TriggerBeat + .125f, "안내도 입력을 따라 이동");
                edit.Navigate(-1, 0);
                Near(edit.Data.events.Single(e => e.id == cue.id).TriggerBeat, cue.TriggerBeat, "안내 이동 취소");
                if (cue.id == "learn-guard")
                {
                    Require(edit.Capture("방어").cues.Count == 0, "반복 구절에 첫 입력 안내를 복제하지 않음");
                    edit.Delete(0);
                    Require(edit.Data.events.All(e => e.id != cue.id), "대상을 지운 안내는 다른 탄에 나타나지 않음");
                }
            }
            Require((holds.Length > 0) == (world > 0) && holds.All(t => t.Note.skin == Skin.Boss && level.ArtFor(t.Note) == null),
                level.levelName + " 내장 보스의 버티기 동작");
            foreach (var hold in holds)
            {
                // 원래 지정했던 무기를 빼고 보스의 동작을 써도 같은 박에 같은 폭으로 판정한다.
                var original = hold.Note.Copy();
                original.skin = SpellPreset.Binds(original.spell) ? Skin.Cable : Note.Weapon(level.bossId);
                var before = new Target(original, chart.Clock, level, 41);
                Near(before.SizeBonusSeconds, hold.SizeBonusSeconds, "버티기 판정 여유 " + level.bossId);
                Near(before.HitSeconds, hold.HitSeconds, "버티기 도착 " + level.bossId);
                Near(before.EndSeconds, hold.EndSeconds, "버티기 해제 " + level.bossId);
            }
            foreach (var t in chart.Hits)
            {
                var call = t.Note.spell switch
                {
                    BossSpell.RimCall => t.Note.IsGuard ? "WarCall" : "RimTap",
                    BossSpell.KnightMarch or BossSpell.Requiem when t.CastIndex == 0 => "TollHit",
                    _ => null
                };
                if (call == null) continue;
                Require(chart.Cues.Count(e => e.ownerId == t.Note.id && e.kind == CueKind.Sound &&
                    e.preset == call && Mathf.Abs(t.TellBeat - e.TriggerBeat) < .0001f) == 1, "예고음과 몸짓이 맞는 박 " + t.Note.id);
            }
            var tells = chart.Hits.Where(t => t.HasTell).ToArray();
            Require(tells.All(t => t.StartBeat <= t.TellBeat - .5f &&
                    t.TellBeat <= t.ReleaseBeat - .1f && Mathf.Abs(t.TellBeat + 2 - t.Note.HitBeat) < .0001f &&
                    Mathf.Abs(t.WindBack(t.TellBeat) - 1) < .0001f && t.WindBack(t.ReleaseBeat + .1f) == 0),
                level.levelName + " 준비 동작과 실제 입력의 간격");
            Require(tells.Where(t => t.CastIndex == 0).All(t =>
                chart.Clock.Duration(t.StartBeat, t.ReleaseBeat) >= .42f), level.levelName + " 첫 발사 전에 대열 전체 노출");
            Require(tells.Where(t => t.CastSize > 1).GroupBy(t => t.Note.groupId)
                .All(g => g.OrderBy(t => t.CastIndex).Select(t => t.Note.HitBeat)
                    .SequenceEqual(g.OrderBy(t => t.TellBeat).Select(t => t.Note.HitBeat))),
                level.levelName + " 준비 순서와 입력 순서 일치");
            foreach (var group in chart.Hits.Where(t => t.Note.spell > BossSpell.Bolt)
                         .GroupBy(t => t.Note.groupId))
            {
                var first = group.First().Note;
                var preset = SpellPreset.Create(first.spell, chart.Clock, first.HitBeat).notes.Where(n => n.Required).ToArray();
                Require(group.Where(t => t.CanGather && t.Path != Flight.Dart).Select(t => t.Lead)
                    .SequenceEqual(preset.Where(n => n.mechanic != Mechanic.Fragment && n.flight != Flight.Dart)
                        .Select(n => n.leadBeats)), $"{level.levelName} {first.HitBeat}박 {first.spell}의 비행 길이");
                Require(group.Select(t => (t.Note.noteType, t.Note.HitBeat - first.HitBeat, t.Note.durationBeats, t.Path == Flight.Dart))
                    .SequenceEqual(preset.Select(n => (n.noteType, n.HitBeat, n.durationBeats, n.flight == Flight.Dart))),
                    $"{level.levelName} {first.HitBeat}박 {first.spell}의 손 순서와 박 간격");
            }
            skills.UnionWith(spells);
            Require(chart.Launches.Where(t => t.Note.mechanic == Mechanic.Split).All(parent =>
                chart.Hits.Count(t => t.Parent == parent) == SpellPreset.Fragments(parent.Note.spell)),
                "갈라진 탄에만 판정");
            if (level.formatVersion >= 2)
            {
                var darts = chart.Hits.Where(t => t.Path == Flight.Dart).ToList();
                var normal = chart.Hits.Where(t => t.Parent == null && !t.Note.IsHold && t.Path != Flight.Dart);
                Require(darts.All(t => t.Note.windupBeats > 0 && !t.Note.IsHold &&
                    chart.Clock.Duration(t.Note.HitBeat - t.Lead, t.Note.HitBeat) is >= .34f and <= .5f), level.levelName + " 예고한 속공");
                Require(normal.All(t => chart.Clock.Duration(t.Note.HitBeat - t.Lead, t.Note.HitBeat) <= 1.05f),
                    level.levelName + " 기본 비행 시간");
            }
            foreach (var run in chart.Cues.Where(e => e.kind == CueKind.TravelSpeed && e.easing == Transition.Pulse))
            {
                var start = run.TriggerBeat;
                var stop = run.EndBeat;
                var distance = chart.Travel.At(stop) - chart.Travel.At(start);
                Require(run.value > 1 && distance > run.durationBeats &&
                    chart.Hits.All(t => !t.Note.IsHold || t.Note.EndBeat <= start || t.Note.HitBeat >= stop),
                    level.levelName + " 달리는 구간과 버티기 분리");
                Near(chart.Travel.At(stop + .1f) - chart.Travel.At(stop), .1f, "달리기 뒤 원래 속도로 복귀");
            }
            var length = 0f;
            if (level.musicPath.StartsWith("$Hydro", StringComparison.Ordinal))
            {
                var bytes = Resources.Load<TextAsset>("ScoreMaps/" + level.musicPath.Substring(1)).bytes;
                var midi = MidiGuide.ForSong(bytes, level.musicPath);
                if (level.musicPath == "$HydroMarch")
                {
                    var strikes = midi.Parts.SelectMany(p => p.Notes).OrderBy(n => n.Beat).ToArray();
                    Near(strikes.First().Beat, -2.5f, "진군곡의 첫 북소리");
                    var first = strikes.Where(n => n.Beat >= 0 && n.Beat < 112).ToArray();
                    var second = strikes.Where(n => n.Beat >= 120).ToArray();
                    Require(first.Length > 0 && first.Length == second.Length &&
                        !strikes.Any(n => n.Beat is >= 112 and < 120), "악보가 없는 여덟 박과 반복 전 예비박 구분");
                    Require(first.Zip(second, (a, b) => a.Pitch == b.Pitch && Mathf.Abs(b.Beat - a.Beat - 120) < .001f)
                        .All(same => same), "진군곡의 두 번째 연주에서 못갖춘마디 제외");
                }
                Near(midi.Bpm, level.defaultBpm, level.levelName + " MIDI 템포", .01f);
                Require(!midi.Changes && midi.Meter == level.beatsPerMeasure && midi.Parts.Count > 0, "악보와 박자표   " + level.levelName);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/05.Sounds/Clips/BGM/HydroGene - {level.musicName}.mp3");
                Require(clip && clip.length > chart.Hits.Last().EndSeconds, "음원과 마지막 판정   " + level.levelName);
                length = clip.length;
            }
            var issues = ChartReview.Inspect(chart, length);
            Require(!issues.Any(i => i.Blocking), level.levelName + "   " +
                string.Join(", ", issues.Where(i => i.Blocking).Take(5).Select(i => $"{i.Beat} {i.Message}")));
            var copy = Level.Parse(JsonConvert.SerializeObject(level.Copy()));
            Require(copy.pattern.Count == level.pattern.Count && copy.events.Count == level.events.Count, "스테이지 왕복");
            var battle = new BattleSession(chart, Precise, TimingMode.Relaxed);
            battle.Seek(-20, true);
            for (var t = -3f; t <= chart.Clock.SecondsAt(chart.EndBeat) + 1; t += .0167f) battle.Tick(t, true, false);
            Require(battle.CanFinishBoss && battle.HitCount == chart.Hits.Length, "자동 완주 " + level.levelName);
            total += chart.Hits.Length;
            var summary = ChartReview.Summarize(issues);
            if (level.bossId == "BellWraith")
                Require(issues.Count <= chart.Hits.Length / 5 && summary.All(w => w.FastHalfBeat && w.Message.Contains("ms")) &&
                        chart.Hits.Where(t => t.Path == Flight.Dart).All(t => t.Note.spell == BossSpell.Pendulum),
                    "왕좌는 반 박 연타를 줄이고 진자 마지막에만 속공");
            else Require(issues.Count == 0, level.levelName + " 배치와 카메라 경고 없음");
            Debug.Log($"[BeatMonster] {level.levelName}   {chart.Hits.Length} hits   {chart.Hits.Count(t => t.Note.IsHold)} holds   {issues.Count(i => !i.FastHalfBeat)} issues   {issues.Count(i => i.FastHalfBeat)} fast half beats in {summary.Count} rows");
        }
        Require(lessons.SetEquals(new[] { "learn-cut", "learn-guard", "learn-hold", "learn-brace" }),
            "공식 전투에서는 베기, 방어, 버티기, 버티며 베기만 처음에 한 번씩 안내");
        Require(skills.Count >= cast.Count && cast.Count == 16 && cast.Contains(sample.bossId), "보스 열여섯 명과 고유한 공격");
        Require(total > 0 && ids.Count == worlds.Sum(world => world.stages.Length), "월드별 스테이지 연결");
        Debug.Log($"[BeatMonster] {worlds.Length} worlds   {ids.Count} stages   {total} hits");
        var old = new BeatChart(Level.Parse(Resources.Load<TextAsset>("Stage1-1").text));
        Require(!StageEffects.Evaluate(old, 110, new PreviewMix()).Dust, "110박의 먼지 끔");
        var poses = new HashSet<string>(Resources.LoadAll<Texture2D>("BeatArt/Poses").Select(p => p.name));
        foreach (var (action, count) in new[] { ("Run", 16), ("Idle", 4), ("Draw", 4), ("Slash", 8),
                     ("Rise", 10), ("Cross", 12), ("Guard", 8), ("Hold", 6), ("Push", 6), ("Recoil", 4), ("Recover", 12) })
            Require(Enumerable.Range(0, count).All(i => poses.Contains(action + i.ToString("00"))), action + " 연속 원화");
        Require(Resources.Load<Texture2D>("BeatArt/UI/Checkpoint"), "복귀 깃발");
        var shader = Resources.Load<Shader>("BeatArt/CombatInk");
        Require(shader && !ShaderUtil.ShaderHasError(shader), "전투 셰이더");
    }
}
