using System;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using Cysharp.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// 별도 배치 실행에서만 Unity 믹서 출력을 읽는다. 설정 파일, 시스템 음량과 녹음 장치에 접근하지 않는다.
internal static class BeatMonsterAudioChecks
{
    // 62박의 마지막 방어를 넘기고 63박의 분열 예고부터 듣는다.
    private const float StartBeat = 62.5f;
    private const int Fps = 60;

    public static void AddCues(Level level)
    {
        // 모든 탄을 놓친 경우에도 같은 구간의 파형을 끝까지 비교한다. 하트 복귀는 별도로 검사한다.
        level.retryOnMiss = false;
        // 시험용으로 읽은 채보에만 추가한다. 두 소리는 항상 울리고 나머지 둘은 65박의 판정에 따라 하나만 울린다.
        level.events.Add(new LevelEvent { kind = CueKind.Sound, preset = "sfx/bow-twang", TriggerBeat = 64.25f, value = .7f, secondary = 1 });
        level.events.Add(new LevelEvent { kind = CueKind.Sound, preset = "sfx/block", TriggerBeat = 71.25f, value = .7f, secondary = 1 });
        var attack = level.pattern.Single(n => n.HitBeat == 65 && n.Required);
        foreach (var condition in new[] { CueCondition.Hit, CueCondition.Miss })
            level.events.Add(new LevelEvent
            {
                kind = CueKind.Sound, condition = condition, ownerId = attack.id, TriggerBeat = 66.75f,
                preset = condition == CueCondition.Hit ? "sfx/stone-drop" : "sfx/shield-off", value = .7f
            });
    }

    public static async UniTask Compare(LevelManager game, Keyboard keyboard)
    {
        if (keyboard == null) throw new InvalidOperationException("시험 키보드가 연결되지 않았습니다.");
        game.Pause();
        game.SetRate(1);
        game.player.autoPlay = false;
        SoundManager.instance.ApplyMix(70, 80);
        var rate = AudioSettings.outputSampleRate;
        if (AudioSettings.speakerMode != AudioSpeakerMode.Stereo)
            throw new InvalidOperationException("오디오 파형 비교는 스테레오 출력에서 실행하세요.");
        var start = game.BeatToPlayTime(StartBeat);
        var song = Read(game.MusicClip, rate, 6.35f, start + game.currentLevel.startOffset);
        var attack = Read(game.currentBoss.noteMap["Attack"].hitSound, rate);
        var guard = Read(game.currentBoss.noteMap["Defend"].hitSound, rate);
        var contact = Read(Resources.Load<AudioClip>("BeatFoley/Hilt"), rate);
        var counter = Read(Resources.Load<AudioClip>("BeatFoley/Counter"), rate);
        var cue = Read(Resources.Load<AudioClip>("BeatFoley/CueCut"), rate);
        var bow = Read(Resources.Load<AudioClip>("BeatCues/bow-twang"), rate);
        var block = Read(Resources.Load<AudioClip>("BeatCues/block"), rate);
        var stone = Read(Resources.Load<AudioClip>("BeatCues/stone-drop"), rate);
        var shield = Read(Resources.Load<AudioClip>("BeatCues/shield-off"), rate);
        var targets = game.Chart.Hits.Where(t => t.Note.HitBeat >= StartBeat && t.Note.HitBeat < 78).ToArray();
        if (targets.Length != 10 || targets.Count(t => t.Note.IsHold) != 1 ||
            targets.Count(t => t.Note.mechanic == Mechanic.Fragment) != 2)
            throw new InvalidOperationException("버섯 숲의 결투 62.5~78박이 바뀌었습니다. 비교 구간을 확인하세요.");

        foreach (var offset in new[] { -.12f, .10f, 0f })
        {
            var skip = offset == 0;
            game.SeekBeat(StartBeat);
            await UniTask.Delay(650, true);
            var mix = new float[rate * 9];
            var previous = Time.captureDeltaTime;
            if (!AudioRenderer.Start()) throw new InvalidOperationException("오디오 렌더러 시작 실패");
            try
            {
                Time.captureFramerate = Fps;
                game.Play();
                var written = 0;
                var next = 0;
                var release = float.PositiveInfinity;
                for (var frame = 0; frame < 8 * Fps; frame++)
                {
                    await UniTask.NextFrame();
                    if (game.currentPlayTime >= release)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        release = float.PositiveInfinity;
                    }
                    if (!skip && next < targets.Length && float.IsPositiveInfinity(release) &&
                        game.currentPlayTime >= targets[next].HitSeconds + offset - 1f / Fps)
                    {
                        var t = targets[next++];
                        release = t.Note.IsHold ? t.EndSeconds + .01f : game.currentPlayTime + .018f;
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(t.Note.IsGuard ? Key.F : Key.J));
                    }
                    var count = AudioRenderer.GetSampleCountForCaptureFrame();
                    using var pcm = new NativeArray<float>(2 * count, Allocator.Temp);
                    if (!AudioRenderer.Render(pcm)) throw new InvalidOperationException("오디오 렌더 실패");
                    for (var i = 0; i < count; i++) mix[written++] = (pcm[i * 2] + pcm[i * 2 + 1]) * .5f;
                }
            }
            finally
            {
                game.Pause();
                AudioRenderer.Stop();
                Time.captureDeltaTime = previous;
            }

            // 예약 시각을 다시 계산하지 않고 음악 자체를 찾아 첫 샘플을 기준으로 삼는다.
            var origin = Find(mix, song, 0, rate * 3 / 2, rate / 3, 8, 32, out _);
            origin = Find(mix, song, Math.Max(0, origin - 12), origin + 12, rate / 3, 1, 1, out var gain);
            for (var i = 0; i < song.Length; i++) mix[origin + i] -= song[i] * gain;
            var maxError = 0;
            void Check(float beat, float[] clip)
            {
                var expected = origin + Mathf.RoundToInt((game.BeatToPlayTime(beat) - start) * rate);
                var actual = Find(mix, clip, expected - 96, expected + 96, clip.Length, 1, 2, out _);
                var difference = Math.Abs(actual - expected);
                if (difference > 2)
                    throw new InvalidOperationException($"{beat}박 타격음이 {actual - expected}샘플 어긋났습니다.");
                maxError = Math.Max(maxError, difference);
            }
            // 분열 예고음은 채보에서 정한 껍질이 터지는 박과 같아야 한다.
            Check(targets[0].Parent.Note.HitBeat, cue);
            Check(64.25f, bow);
            Check(66.75f, skip ? shield : stone);
            Check(71.25f, block);
            foreach (var t in targets)
            {
                if (skip ? t.State != HitState.Missed :
                    t.State != HitState.Hit || (t.InputBeat - t.Note.HitBeat) * offset <= 0)
                    throw new InvalidOperationException($"{t.Note.HitBeat}박의 시험 입력을 확인하세요. " +
                        $"목표 {offset:F3}초, {t.State} {t.InputBeat}박, 성공 {targets.Count(n => n.State == HitState.Hit)}회");
                Check(t.Note.HitBeat, t.Note.IsHold ? contact : t.Note.IsGuard ? guard : attack);
                if (t.Note.IsHold) Check(t.Note.EndBeat, counter);
            }
            var scenario = skip ? "모두 놓침" : offset < 0 ? "빠른 입력" : "느린 입력";
            Debug.Log($"[BeatMonster] {scenario}   {rate}Hz 15개 파형 검사, 최대 {maxError}샘플");
        }
    }

    private static float[] Read(AudioClip clip, int rate, float length = .13f, float start = 0)
    {
        var frames = Mathf.Min(clip.samples, Mathf.CeilToInt(length * clip.frequency) + 2);
        var samples = new float[frames * clip.channels];
        if (!clip.GetData(samples, (int)(start * clip.frequency)))
            throw new InvalidOperationException(clip.name + "의 PCM을 읽을 수 없습니다.");
        var result = new float[Mathf.Min(Mathf.RoundToInt(length * rate),
            (int)((frames - 1) * (double)rate / clip.frequency))];
        for (var i = 0; i < result.Length; i++)
        {
            var p = i * (double)clip.frequency / rate;
            for (var c = 0; c < clip.channels; c++)
            {
                var k = (int)p * clip.channels + c;
                result[i] += Mathf.Lerp(samples[k], samples[k + clip.channels], (float)(p - (int)p)) / clip.channels;
            }
        }
        return result;
    }

    // 짧은 기준 파형과 정규화 상관이 가장 높은 위치를 구한다. 음량 차이는 배경음 제거에 쓴다.
    private static int Find(float[] mix, float[] clip, int from, int to, int count, int step, int stride, out float gain)
    {
        double energy = 0, best = 0;
        var found = -1;
        gain = 0;
        for (var i = 0; i < count; i += stride) energy += clip[i] * clip[i];
        for (var p = from; p <= to; p += step)
        {
            double signal = 0, dot = 0;
            for (var i = 0; i < count; i += stride)
            {
                var x = mix[p + i];
                dot += x * clip[i];
                signal += x * x;
            }
            var score = dot / Math.Sqrt(Math.Max(1e-15, signal * energy));
            if (score <= best) continue;
            best = score;
            found = p;
            gain = (float)(dot / energy);
        }
        if (best < .5) throw new InvalidOperationException($"{from}~{to}샘플에서 파형을 찾지 못했습니다. 상관 {best:F3}");
        return found;
    }
}
