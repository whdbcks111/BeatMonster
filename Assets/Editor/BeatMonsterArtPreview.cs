using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

// 그림 작업실의 구도를 새로 만들 때만 별도 Unity에서 실행한다.
// 연주 기록과 JSON을 건드리지 않고, 화면에 그려진 순서와 사각형만 저장한다.
[InitializeOnLoad]
public static class BeatMonsterArtPreview
{
    private const string Entry = nameof(BeatMonsterArtPreview) + "." + nameof(Run);
    private const string Deadline = Entry + ".Deadline";
    private const int Width = 1280, Height = 720;
    private static readonly string[] Arguments = Environment.GetCommandLineArgs();
    private static readonly Dictionary<Texture, string> Names = new();
    private static MaterialPropertyBlock _props;
    private static bool _running;
    private static int _errors;
    private static string _folder;
    private static Camera _camera;
    private static RenderTexture _scene, _panel;
    private static readonly Dictionary<PanelSettings, RenderTexture> Previous = new();
    private static readonly CultureInfo Latin = CultureInfo.InvariantCulture;

    static BeatMonsterArtPreview()
    {
        if (!Application.isBatchMode || !Arguments.Contains(Entry)) return;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || _running || !Pending()) return;
            _running = true;
            Capture().Forget();
        };
        EditorApplication.update += Watchdog;
    }

    private static bool Pending() => SessionState.GetFloat(Deadline, 0) > 0;

    public static void Run()
    {
        if (!Application.isBatchMode || !Arguments.Contains(Entry) || EditorApplication.isPlaying ||
            Arguments.Any(a => a is "-quit" or "-nographics"))
            throw new InvalidOperationException("별도 Unity에서 -batchmode -executeMethod " + Entry + " 로 실행하세요.");
        var dir = Output();
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any())
            throw new IOException("장면을 내보낼 빈 폴더를 지정하세요.");
        Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene("Assets/01.Scenes/LevelEditor.unity");
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 420);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    private static string Output()
    {
        var option = Array.IndexOf(Arguments, "-bmLayout");
        if (option < 0 || option + 1 >= Arguments.Length || !Path.IsPathRooted(Arguments[option + 1]))
            throw new ArgumentException("-bmLayout 뒤에 출력 폴더의 전체 경로를 적으세요.");
        return Path.GetFullPath(Arguments[option + 1]);
    }

    private static void Watchdog()
    {
        if (!Pending() || EditorApplication.timeSinceStartup <= SessionState.GetFloat(Deadline, 0)) return;
        Debug.LogError("[BeatMonster] 장면을 만드는 시간이 너무 깁니다.");
        Finish(2);
    }

    private static void Finish(int code)
    {
        SessionState.EraseFloat(Deadline);
        EditorApplication.update -= Watchdog;
        EditorApplication.Exit(code);
    }

    private static void Log(string message, string trace, LogType type)
    {
        if (type is LogType.Error or LogType.Assert or LogType.Exception) _errors++;
    }

    private static string FileName(Texture image)
    {
        if (!image) return null;
        if (Names.TryGetValue(image, out var path)) return path;
        path = AssetDatabase.GetAssetPath(image);
        // 색상표 하나에서 만든 그림도 각각의 원본 PNG를 찾을 수 있어야 한다.
        if (path.EndsWith(".bmcolors", StringComparison.Ordinal)) path += "#" + image.name;
        Names[image] = string.IsNullOrEmpty(path) ? "@" + image.name : path;
        return Names[image];
    }

    private static float R(float value) => (float)Math.Round(value, 2);
    private static string Tint(Color c, float opacity = 1)
    {
        c.a *= opacity;
        return ColorUtility.ToHtmlStringRGBA(c);
    }

    private static Vector2 Point(Vector3 world)
    {
        var p = _camera.WorldToViewportPoint(world);
        return new Vector2(p.x * Width, (1 - p.y) * Height);
    }

    private static object Sprites()
    {
        var list = new List<object>();
        foreach (var view in BeatMonsterChecks.ActiveObjects<SpriteRenderer>()
                     .Where(v => v.enabled && v.sprite && v.gameObject.activeInHierarchy)
                     .OrderBy(v => SortingLayer.GetLayerValueFromID(v.sortingLayerID))
                     .ThenBy(v => v.sortingOrder))
        {
            var sprite = view.sprite;
            var tr = view.transform;
            // 타이틀의 바닥과 하늘은 원본보다 넓은 영역에 반복한 스프라이트다.
            var tiled = view.drawMode == SpriteDrawMode.Tiled;
            var box = view.drawMode == SpriteDrawMode.Simple ? sprite.bounds : view.localBounds;
            var center = box.center;
            if (view.flipX) center.x = -center.x;
            if (view.flipY) center.y = -center.y;
            var pos = Point(tr.TransformPoint(center));
            var dx = Point(tr.TransformPoint(center + Vector3.right * box.size.x)) - pos;
            var dy = Point(tr.TransformPoint(center + Vector3.up * box.size.y)) - pos;
            if (view.flipX) dx = -dx;
            if (view.flipY) dy = -dy;
            var ink = view.name == "Layer" && tr.parent && tr.parent.name == "Battle stage";
            var tint = view.color;
            var role = 0;
            float[] holdBorder = null;
            var detail = Vector4.zero;
            var frame = new Vector4(0, 0, 1, 1);
            var tile = Vector4.zero;
            if (ink)
            {
                view.GetPropertyBlock(_props);
                tint = _props.GetColor("_Ink");
                var edge = _props.GetVector("_Edge");
                role = Mathf.RoundToInt(edge.x);
                detail = _props.GetVector("_Detail");
                if (role == 3)
                {
                    // 화면에서 두 배로 그린 여백을 빼고 실제 굵기와 앞면의 방향, 불투명도를 기록한다.
                    var accent = _props.GetVector("_Accent");
                    var width = dx.magnitude * _props.GetVector("_CanvasRect").z * .5f;
                    holdBorder = new[] { R(accent.y), R(accent.w), R(edge.z * width), R(accent.x) };
                }
                frame = _props.GetVector("_Frame");
                tile = _props.GetVector("_RepeatCount");
            }
            else
            {
                var rect = sprite.rect;
                if (tiled) tile = new Vector4(box.size.x / sprite.bounds.size.x, box.size.y / sprite.bounds.size.y, 0, 0);
                frame = new Vector4(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
                    rect.width / sprite.texture.width, rect.height / sprite.texture.height);
            }
            if (tint.a < .002f) continue;
            var pad = role >= 3 ? 2 : role > 0 ? 1.5f : 1;
            var flip = dx.y * dy.x < dx.x * dy.y ? -1 : 1;
            list.Add(new object[] { FileName(sprite.texture), R(pos.x), R(pos.y), R(dx.magnitude / pad),
                R(flip * dy.magnitude / pad), R(Mathf.Atan2(dx.y, dx.x) * Mathf.Rad2Deg), Tint(tint), role,
                new[] { frame.x, frame.y, frame.z, frame.w }, R(tile.x), R(tile.y), R(detail.x), R(detail.w), holdBorder });
        }
        return list;
    }

    private static UIDocument[] Panels() => BeatMonsterChecks.ActiveObjects<UIDocument>()
        .Where(d => d.rootVisualElement?.panel != null && d.panelSettings).OrderBy(d => d.sortingOrder).ToArray();

    private static bool OnStage(UIDocument doc) => doc.rootVisualElement.Q("StageEnterBtn") != null ||
        doc.rootVisualElement.Q("BossNameLabel") != null && doc.rootVisualElement.Q("BossBarOutline") == null;

    private static object Ui()
    {
        var rows = new List<object>();
        foreach (var doc in Panels())
        {
            var root = doc.rootVisualElement;
            var world = OnStage(doc);
            var space = root.worldBound;
            if (space.width <= 0 || space.height <= 0) continue;
            Vector2 ScreenPoint(Vector2 p) => world ? Point(doc.transform.TransformPoint(p)) :
                new Vector2((p.x - space.x) * Width / space.width, (p.y - space.y) * Height / space.height);
            void Visit(VisualElement e, float alpha)
            {
                var style = e.resolvedStyle;
                alpha *= style.opacity;
                if (style.display == DisplayStyle.None || alpha < .01f || style.visibility == Visibility.Hidden) return;
                var box = e.worldBound;
                var a = ScreenPoint(box.min);
                var b = ScreenPoint(box.max);
                var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                var scale = rect.width / Mathf.Max(1, e.layout.width);
                var background = style.backgroundImage;
                var texture = background.sprite ? background.sprite.texture : background.texture;
                var tint = style.unityBackgroundImageTintColor;
                var uv = new Rect(0, 0, 1, 1);
                var fit = style.backgroundSize.sizeType.ToString();
                if (e is Image image && (image.image || image.sprite))
                {
                    texture = image.sprite ? image.sprite.texture : image.image as Texture2D;
                    tint = image.tintColor;
                    uv = image.uv;
                    fit = image.scaleMode.ToString();
                }
                var text = (e as TextElement)?.text;
                if ((texture || !string.IsNullOrEmpty(text) || style.backgroundColor.a > .01f) &&
                    rect.Overlaps(new Rect(0, 0, Width, Height)) && rect.width > 0 && rect.height > 0)
                {
                    rows.Add(new object[] { e.name, R(rect.x), R(rect.y), R(rect.width), R(rect.height),
                        Tint(style.backgroundColor, alpha), FileName(texture), Tint(tint, alpha), fit,
                        new[] { uv.x, uv.y, uv.width, uv.height }, text, R(style.fontSize * scale),
                        Tint(style.color, alpha), style.unityTextAlign.ToString(), R(style.borderTopLeftRadius * scale),
                        R(style.paddingLeft * scale), R(style.paddingRight * scale),
                        new[] { style.unitySliceLeft, style.unitySliceTop, style.unitySliceRight, style.unitySliceBottom },
                        R(style.rotate.angle.value), R(style.scale.value.x), R(style.scale.value.y) });
                }
                for (var i = 0; i < e.hierarchy.childCount; i++) Visit(e.hierarchy[i], alpha);
            }
            Visit(root, 1);
        }
        return rows;
    }

    private static async UniTask SetView()
    {
        _camera = Camera.main;
        if (_camera) _camera.targetTexture = _scene;
        foreach (var doc in Panels())
        {
            if (OnStage(doc) || Previous.ContainsKey(doc.panelSettings)) continue;
            Previous.Add(doc.panelSettings, doc.panelSettings.targetTexture);
            doc.panelSettings.targetTexture = _panel;
        }
        for (var i = 0; i < 8; i++) await UniTask.NextFrame();
    }

    private static void Restore()
    {
        foreach (var (settings, target) in Previous)
            if (settings) settings.targetTexture = target;
        Previous.Clear();
        if (_camera) _camera.targetTexture = null;
    }

    private static void Save(string id, object data)
    {
        if (_errors > 0) throw new InvalidOperationException("Play Mode 오류를 확인하세요.");
        var path = Path.Combine(_folder, id + ".json");
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        using var writer = new StreamWriter(stream);
        writer.Write(JsonConvert.SerializeObject(data));
    }

    private static void Page(string id) =>
        Save(id, new { ui = Ui(), stage = _camera ? Sprites() : null });

    private static async UniTask Click(Button button)
    {
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = button;
            button.SendEvent(submit);
        }
        for (var i = 0; i < 4; i++) await UniTask.NextFrame();
    }

    private static async UniTask SaveTimeline(VisualElement root)
    {
        var timeline = root.Q("Timeline");
        var scale = Width / root.worldBound.width;
        var box = timeline.worldBound;
        var x = Mathf.RoundToInt(box.x * scale);
        var y = Mathf.RoundToInt(box.y * scale);
        var w = Mathf.RoundToInt(box.width * scale);
        var h = Mathf.RoundToInt(box.height * scale);
        var marks = new List<object>();
        var frame = -1;
        var original = timeline.userData;
        var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var active = RenderTexture.active;
        try
        {
            void Record(Texture2D texture, Rect uv, Rect rect, Color32 ink)
            {
                if (frame != Time.frameCount) marks.Clear();
                frame = Time.frameCount;
                marks.Add(new object[] { FileName(texture), R(rect.center.x * scale), R(rect.center.y * scale),
                    R(rect.width * scale), R(rect.height * scale), 0, Tint(ink), 0,
                    new[] { uv.x, uv.y, uv.width, uv.height }, 0, 0, 0, 0 });
            }
            timeline.userData = (Action<Texture2D, Rect, Rect, Color32>)Record;
            timeline.MarkDirtyRepaint();
            // UI Toolkit는 렌더링 직전에 이전 프레임의 메시를 한 번 더 제출할 수 있다.
            for (var i = 0; i < 4; i++) await UniTask.NextFrame();
            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            if (marks.Count == 0) throw new InvalidOperationException("채보에 표시할 그림이 없습니다.");
            RenderTexture.active = _panel;
            image.ReadPixels(new Rect(x, Height - y - h, w, h), 0, 0);
            image.Apply();
            Save("Timeline", new { x, y, w, h, marks, png = Convert.ToBase64String(image.EncodeToPNG()) });
        }
        finally
        {
            timeline.userData = original;
            RenderTexture.active = active;
            Object.Destroy(image);
        }
    }

    private static async UniTask RenderMenus(string[] maps)
    {
        SceneTransitionData.testingLevel = false;
        SceneTransitionData.currentWorldIndex = SceneTransitionData.currentStageIndex = 0;
        await SceneManager.LoadSceneAsync("StageSelectScene");
        var menu = Object.FindAnyObjectByType<StageSelectSceneManager>();
        await UniTask.WaitUntil(() => !menu.loadingScreenGUI.IsVisible);
        await SetView();
        for (var index = 0; index < maps.Length; index++)
        {
            menu.currentWorldIndex = index / 4;
            menu.currentStageIndex = index % 4;
            await UniTask.Delay(520, true);
            Page("select-" + maps[index]);
        }
        Restore();
        foreach (var name in new[] { "TitleScene", "CalibrationScene" })
        {
            await SceneManager.LoadSceneAsync(name);
            await UniTask.Delay(1200, true);
            await SetView();
            Page(name);
            if (name == "TitleScene")
            {
                var settings = Object.FindAnyObjectByType<TitleSceneGUI>().settingsButton;
                await Click(settings);
                await UniTask.Delay(600, true);
                Page("Settings");
            }
            Restore();
        }
    }

    private static async UniTask Capture()
    {
        var status = 1;
        Application.logMessageReceived += Log;
        try
        {
            _folder = Output();
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            _props = new MaterialPropertyBlock();
            _scene = RenderTexture.GetTemporary(Width, Height, 24);
            _panel = RenderTexture.GetTemporary(Width, Height, 24);
            var lines = File.ReadAllLines("Tools/Art/Preview/moments.txt").Where(l => l.Length > 0).ToArray();
            var maps = lines.Select(l => l.Split(' ')[0]).ToArray();
            if (maps.Any(m => m.Any(c => !char.IsLetterOrDigit(c)))) throw new InvalidDataException("맵 이름을 확인하세요.");
            await UniTask.WaitUntil(() => LevelManager.instance && LevelManager.instance.isLoaded &&
                LevelManager.instance.isLevelEditor);
            await SetView();
            var editor = Object.FindAnyObjectByType<LevelEditorGUI>().GetComponent<UIDocument>().rootVisualElement;
            await Click(editor.Q<Button>("ExamplesButton"));
            var sample = await LevelFiles.Read("$Chapters/" + maps[3]);
            await Click(editor.Q("ModalBody").Query<Button>().ToList().Single(b => b.text.Contains(sample.levelName)));
            await UniTask.WaitUntil(() => LevelManager.instance.currentLevel.loadedPath == "$Chapters/" + maps[3]);
            var hold = LevelManager.instance.Chart.Hits.First(t => t.Note.IsHold);
            await Click(editor.Q<Button>("PropsMenuSelector"));
            await Click(editor.Q<Button>("FindSpells"));
            await Click(editor.Q<Button>("FindHolds"));
            await Click(editor.Q<Button>("Visit" + hold.Note.id));
            LevelManager.instance.SeekBeat(hold.Note.HitBeat + .4f);
            await UniTask.Delay(540, true);
            Page("LevelEditor");
            await SaveTimeline(editor);
            Restore();
            SceneTransitionData.levelData = await LevelFiles.Read("$Chapters/" + maps[0]);
            SceneTransitionData.testingLevel = true;
            SceneTransitionData.previewStartBeat = 0;
            await SceneManager.LoadSceneAsync("GameScene");
            await UniTask.WaitUntil(() => LevelManager.instance && LevelManager.instance.isLoaded &&
                !LevelManager.instance.isLevelEditor);
            await UniTask.Delay(950, true);
            await SetView();
            var game = LevelManager.instance;
            var hud = Object.FindAnyObjectByType<GameViewGUI>();
            var ui = hud.GetComponent<UIDocument>().rootVisualElement;
            var heart = ui.Q("HeartMiddle");
            for (var index = 0; index < maps.Length; index++)
            {
                if (index > 0) await game.LoadLevel("$Chapters/" + maps[index]);
                game.Pause();
                game.player.autoPlay = true;
                hud.SetPrepareCountdown(0);
                await UniTask.Delay(430, true);
                var clips = new List<object>();
                foreach (var window in lines[index].Split(' ').Skip(1))
                {
                    var range = window.Split(',');
                    var from = float.Parse(range[0], Latin);
                    var to = float.Parse(range[1], Latin);
                    if (from >= to || to > from + 24) throw new InvalidDataException("장면의 시작과 끝을 확인하세요.");
                    var frames = new List<object>();
                    var count = Mathf.CeilToInt((game.BeatToPlayTime(to) - game.BeatToPlayTime(from)) * 15);
                    for (var i = 0; i <= count; i++)
                    {
                        var beat = Mathf.Lerp(from, to, (float)i / count);
                        game.SeekBeat(beat);
                        game.Session.PreviewFrame(game.currentPlayTime, false);
                        await UniTask.NextFrame();
                        await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
                        if (i == 0 && clips.Count == 0) Page("hud-" + maps[index]);
                        var center = heart.worldBound.center - ui.worldBound.position;
                        frames.Add(new object[] { Sprites(), R(center.x * Width / ui.worldBound.width),
                            R(center.y * Height / ui.worldBound.height), game.Session.HitCount });
                    }
                    clips.Add(new { from, to, frames });
                }
                // 녹화 구간 밖의 탄도 검색해서 고칠 수 있게 실제 타임라인에서 그림 이름을 뽑는다.
                Save("Notes-" + maps[index], game.currentLevel.pattern.Select(n => new
                {
                    n.id, beat = n.HitBeat, file = FileName(game.TimelineImage(n, out _))
                }).ToArray());
                Save(maps[index], clips);
                Debug.Log("[BeatMonster] 그림 작업실 " + maps[index] + " 구간 " + clips.Count);
            }
            game.SeekBeat(25);
            game.Session.PreviewFrame(game.currentPlayTime, false);
            hud.OpenPauseWindow();
            await UniTask.Delay(700, true);
            Page("Pause");
            hud.ClosePauseWindow();
            game.Pause();
            game.SeekBeat(game.Chart.ResultBeat - .02f);
            game.Session.PreviewFrame(game.currentPlayTime, false);
            // 자동으로 넘긴 박은 저장 점수가 없다. 이 화면 예시의 별만 채운다.
            if (!game.IsTesting) throw new InvalidOperationException("테스트 전투에서만 결과 화면을 만듭니다.");
            game.currentLevelPlayerData.perfectCount = game.Session.HitCount;
            game.Play();
            await UniTask.Delay(2780, true);
            Page("Results");
            Restore();
            await RenderMenus(maps);
            Debug.Log("[BeatMonster] 그림 작업실 장면 기록 완료");
            status = 0;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            Restore();
            if (_scene) RenderTexture.ReleaseTemporary(_scene);
            if (_panel) RenderTexture.ReleaseTemporary(_panel);
            Application.logMessageReceived -= Log;
            Finish(status);
        }
    }
}
