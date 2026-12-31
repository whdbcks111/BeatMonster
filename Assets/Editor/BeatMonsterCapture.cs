using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

// 별도로 실행한 Unity에서만 작동한다. 녹화 중인 프로젝트의 설정이나 플레이 기록을 저장하지 않는다.
[InitializeOnLoad]
public static class BeatMonsterCapture
{
    private const string Entry = nameof(BeatMonsterCapture) + "." + nameof(Run);
    private const string Pending = Entry + ".Pending";
    private const int Width = 1280, Height = 720, Fps = 60;
    private static readonly string[] Arguments = Environment.GetCommandLineArgs();
    private static bool _running;
    private static bool _errors;
    private static double _lastProgress;
    private static bool Requested => Application.isBatchMode && Arguments.Contains(Entry);

    static BeatMonsterCapture()
    {
        if (!Requested) return;
        _lastProgress = EditorApplication.timeSinceStartup;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || _running || !SessionState.GetBool(Pending, false))
                return;
            _running = true;
            Record().Forget();
        };
        EditorApplication.update += Watchdog;
    }

    private static string Argument(string name, string fallback = null)
    {
        var index = Array.IndexOf(Arguments, name);
        if (index < 0) return fallback ?? throw new ArgumentException(name + " 값을 지정하세요.");
        if (index + 1 == Arguments.Length || string.IsNullOrWhiteSpace(Arguments[index + 1]))
            throw new ArgumentException(name + " 값이 비어 있습니다.");
        return Arguments[index + 1];
    }

    private static float Beat(string name, float fallback)
    {
        var text = Argument(name, "");
        if (text.Length == 0) return fallback;
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !(value >= (name == "-bmFrom" ? -4 : 0) && value < float.PositiveInfinity))
            throw new ArgumentException(name + " 박을 확인하세요.");
        return value;
    }

    public static void Run()
    {
        if (!Requested || EditorApplication.isPlaying || Arguments.Any(a => a is "-quit" or "-noaudio" or "-nographics"))
            throw new InvalidOperationException("별도 Unity에서 -batchmode -executeMethod " + Entry + " 로 실행하세요. 화면과 소리가 필요합니다.");
        var output = Argument("-bmOut");
        var encoder = Argument("-bmFfmpeg");
        if (!Path.IsPathRooted(encoder) || !File.Exists(encoder))
            throw new FileNotFoundException("FFmpeg 실행 파일의 전체 경로를 확인하세요.", encoder);
        if (!Path.IsPathRooted(output) || !output.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
            output.Contains('"') || File.Exists(output))
            throw new IOException("새 MP4 파일의 전체 경로를 지정하세요. 기존 파일은 덮어쓰지 않습니다.");
        if (Beat("-bmFrom", 0) >= Beat("-bmTo", float.PositiveInfinity))
            throw new ArgumentException("끝 박은 시작 박보다 커야 합니다.");
        var source = Argument("-bmMap");
        if (!source.StartsWith("$") && (!Path.IsPathRooted(source) || !File.Exists(source)))
            throw new FileNotFoundException("내장 맵의 주소나 외부 맵의 전체 경로를 확인하세요.", source);

        EditorSceneManager.OpenScene("Assets/01.Scenes/LevelEditor.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    private static void Watchdog()
    {
        if (SessionState.GetBool(Pending, false) && EditorApplication.timeSinceStartup > _lastProgress + 240)
        {
            Debug.LogError("[BeatMonster] 녹화가 4분 동안 진행되지 않았습니다.");
            Finish(2);
        }
    }

    private static void Finish(int code)
    {
        SessionState.EraseBool(Pending);
        EditorApplication.update -= Watchdog;
        EditorApplication.Exit(code);
    }

    private static void OnLog(string message, string trace, LogType type)
    {
        if (type is LogType.Error or LogType.Assert or LogType.Exception) _errors = true;
    }

    private static async UniTask Record()
    {
        Application.logMessageReceived += OnLog;
        var status = 1;
        try
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            await UniTask.WaitUntil(() => LevelManager.instance && LevelManager.instance.isLoaded &&
                                          LevelManager.instance.isLevelEditor);
            SceneTransitionData.levelData = await LevelFiles.Read(Argument("-bmMap"));
            SceneTransitionData.testingLevel = true;
            SceneTransitionData.previewStartBeat = 0;
            await SceneManager.LoadSceneAsync("GameScene");
            await UniTask.WaitUntil(() => LevelManager.instance && LevelManager.instance.isLoaded &&
                                          !LevelManager.instance.isLevelEditor);
            await UniTask.Delay(1200, true);
            var game = LevelManager.instance;
            if (!game.IsTesting || !game.MusicClip) throw new InvalidOperationException("테스트 전투와 음악을 확인하세요.");
            game.Pause();
            game.SetRate(1);
            game.player.autoPlay = true;
            var hud = Object.FindAnyObjectByType<GameViewGUI>();
            hud.SetPrepareCountdown(0);
            await UniTask.Delay(450, true);
            // 못갖춘마디를 포함할 때 예비박부터 시작한다. 양수 구간은 기존처럼 첫 박부터 연주해 잘라 낸다.
            var start = Beat("-bmFrom", -MidiGuide.PickupBeats(game.currentLevel.musicPath));
            game.SeekBeat(Mathf.Min(0, start));
            SoundManager.instance.ApplyMix(64, 88);
            await UniTask.Delay(500, true);
            await Capture(game, hud.GetComponent<UIDocument>().panelSettings, start);
            status = 0;
        }
        catch (Exception ex) { Debug.LogException(ex); }
        finally
        {
            Application.logMessageReceived -= OnLog;
            Finish(status);
        }
    }

    private static Process Encoder(string args, bool pipe) => Process.Start(new ProcessStartInfo
    {
        FileName = Argument("-bmFfmpeg"),
        Arguments = "-hide_banner -loglevel error -nostdin -n " + args,
        UseShellExecute = false,
        RedirectStandardInput = pipe,
        CreateNoWindow = true,
        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
    });

    private static void CheckEncoder(Process process)
    {
        if (!process.WaitForExit(90000) || process.ExitCode != 0)
            throw new IOException("FFmpeg에서 MP4를 만들지 못했습니다. 출력 경로와 libx264 지원을 확인하세요.");
    }

    // 요청 구간 전에도 게임을 처음부터 연주한다. 앞선 반격, 사슬과 카메라의 상태가 이어진다.
    private static async UniTask Capture(LevelManager game, PanelSettings panel, float start)
    {
        var config = AudioSettings.GetConfiguration();
        var rate = config.sampleRate;
        if (rate <= 0 || config.speakerMode != AudioSpeakerMode.Stereo)
            throw new InvalidOperationException("Unity의 오디오 출력을 스테레오로 설정하세요.");
        var end = Beat("-bmTo", float.PositiveInfinity);
        if (start > game.Chart.ResultBeat) throw new ArgumentException("시작 박이 결과 화면 뒤에 있습니다.");
        var destination = Argument("-bmOut");
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        var token = Path.Combine(Path.GetDirectoryName(destination), ".take-" + Guid.NewGuid().ToString("N"));
        var video = token + ".video.mp4";
        var audio = token + ".pcm";
        var result = token + ".mp4";
        var camera = Camera.main;
        var cameraTarget = camera.targetTexture;
        var panelTarget = panel.targetTexture;
        var clear = panel.clearColor;
        var color = panel.colorClearValue;
        var previous = Time.captureDeltaTime;
        var scene = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var ui = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var output = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var pixels = new byte[Width * Height * 3];
        var samples = Array.Empty<byte>();
        var recording = false;
        try
        {
            camera.targetTexture = scene;
            panel.targetTexture = ui;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            for (var i = 0; i < 8; i++) await UniTask.NextFrame();
            var hits = game.Chart.Hits;
            int cursor = 0, first = -1, frames = 0, segmentHits = 0;
            var lag = new List<double>();
            var peak = 0f;
            long recorded = 0;
            AudioSettings.GetDSPBufferSize(out var buffer, out _);
            var warmup = Math.Max(.02, 2 * Math.Max(.004, (double)buffer / rate));
            var delay = game.AudioOffsetSeconds;
            var origin = game.currentPlayTime;
            var audioStart = new AudioStart(origin + game.currentLevel.startOffset, 1, delay, warmup);
            var limit = Mathf.CeilToInt((game.maxPlayTime - origin + Mathf.Abs(delay)) * Fps) + 130;
            const string codec = "-vf vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p " +
                                 "-an -c:v libx264 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 " +
                                 "-color_trc bt709 -threads 4 -preset veryfast -crf 16 -tune animation -g 90";
            using (var encoder = Encoder($"-f rawvideo -pixel_format rgb24 -video_size {Width}x{Height} -framerate {Fps} " +
                                          $"-i pipe:0 {codec} \"{video}\"", true))
            using (var track = File.Open(audio, FileMode.CreateNew, FileAccess.Write))
            {
                using (var stream = encoder.StandardInput.BaseStream)
                {
                    Time.captureFramerate = Fps;
                    recording = AudioRenderer.Start();
                    if (!recording) throw new InvalidOperationException("오디오 녹화를 시작하지 못했습니다.");
                    for (var index = 0; index < limit; index++)
                    {
                        await UniTask.NextFrame();
                        if (index == 0) game.Play();
                        await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
                        _lastProgress = EditorApplication.timeSinceStartup;
                        if (_errors || !game || (!game.isPlaying && !game.IsOver))
                            throw new InvalidOperationException("녹화 중 전투가 중단됐습니다.");
                        if (game.currentBeat >= end) break;
                        while (cursor < hits.Length && game.currentBeat >= hits[cursor].Note.HitBeat)
                        {
                            if (hits[cursor].Note.HitBeat >= start) segmentHits++;
                            lag.Add(index / (double)Fps + origin - hits[cursor].HitSeconds);
                            cursor++;
                        }
                        var count = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
                        // 첫 블록이 0샘플인 경우에도 Render를 호출해야 다음 블록으로 넘어간다.
                        {
                            using var block = new NativeArray<float>(count, Allocator.Temp);
                            if (!AudioRenderer.Render(block)) throw new IOException("소리를 읽지 못했습니다.");
                            if (samples.Length != count * 4) samples = new byte[count * 4];
                            block.Reinterpret<byte>(4).CopyTo(samples);
                            track.Write(samples, 0, samples.Length);
                            recorded += count / 2;
                            for (var j = 0; j < count; j++) peak = Mathf.Max(peak, Mathf.Abs(block[j]));
                        }
                        if (game.currentBeat < start) continue;
                        if (first < 0) first = index;
                        WriteFrame(scene, ui, output, image, pixels, stream);
                        frames++;
                    }
                }
                CheckEncoder(encoder);
            }
            game.Pause();
            Debug.Log($"[BeatMonster] 녹화 검사 {frames}프레임, {recorded}샘플, 최대 진폭 {peak:F5}, 판정 {game.Session.HitCount}타");
            if (frames == 0) throw new IOException("선택한 박에 녹화할 화면이 없습니다.");
            if (recorded == 0 || peak < .00001f) throw new IOException("게임에서 녹음된 소리가 없습니다. Unity 오디오 설정과 음원을 확인하세요.");
            if (_errors) throw new InvalidOperationException("녹화 중 Unity에서 오류가 발생했습니다.");
            if (end > game.Chart.ResultBeat && (!game.IsCleared || game.Session.HitCount != hits.Length))
                throw new InvalidOperationException("전체 자동 연주가 끝까지 이어지지 않았습니다.");

            // 화면에 첫 타격이 찍히는 프레임과 녹음 시작점의 차이만 보정한다. 음원과 타격음은 한 트랙이다.
            lag.Sort();
            var renderDelay = lag.Count == 0 ? audioStart.ClockDelay + 1d / Fps :
                (lag[(lag.Count - 1) / 2] + lag[lag.Count / 2]) * .5;
            var shift = (long)Math.Round(rate * (renderDelay - audioStart.ClockDelay + delay - first / (double)Fps));
            var length = (long)Math.Round(frames * (double)rate / Fps);
            var gain = Math.Min(2.15, .85 / peak).ToString("0.######", CultureInfo.InvariantCulture);
            var filter = shift < 0 ? $"atrim=start_sample={-shift},asetpts=PTS-STARTPTS" : $"adelay={shift}S:all=1";
            filter += $",volume={gain},apad,atrim=end_sample={length}";
            using var mux = Encoder($"-i \"{video}\" -f f32le -ar {rate} -ac 2 -i \"{audio}\" " +
                                    $"-map 0:v:0 -map 1:a:0 -c:v copy -af \"{filter}\" -c:a aac -b:a 192k " +
                                    $"-movflags +faststart \"{result}\"", false);
            CheckEncoder(mux);
            File.Move(result, destination);
            Debug.Log($"[BeatMonster] 녹화 완료 첫 프레임 {first}, 길이 {frames}프레임, 구간 {segmentHits}타, 누적 {game.Session.HitCount}타, {rate}Hz, " +
                      $"시작 보정 {shift + (long)Math.Round(first * (double)rate / Fps)}샘플, {destination}");
        }
        finally
        {
            if (recording) AudioRenderer.Stop();
            Time.captureDeltaTime = previous;
            if (camera) camera.targetTexture = cameraTarget;
            panel.targetTexture = panelTarget;
            panel.clearColor = clear;
            panel.colorClearValue = color;
            RenderTexture.ReleaseTemporary(scene);
            RenderTexture.ReleaseTemporary(ui);
            RenderTexture.ReleaseTemporary(output);
            Object.Destroy(image);
            File.Delete(video);
            File.Delete(audio);
            File.Delete(result);
        }
    }

    private static void WriteFrame(RenderTexture scene, RenderTexture ui, RenderTexture output, Texture2D image,
        byte[] pixels, Stream stream)
    {
        var current = RenderTexture.active;
        try
        {
            Graphics.Blit(scene, output);
            RenderTexture.active = output;
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0, Width, Height, 0);
                Graphics.DrawTexture(new Rect(0, 0, Width, Height), ui);
            }
            finally { GL.PopMatrix(); }
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            image.GetRawTextureData<byte>().CopyTo(pixels);
            stream.Write(pixels, 0, pixels.Length);
        }
        finally { RenderTexture.active = current; }
    }
}
