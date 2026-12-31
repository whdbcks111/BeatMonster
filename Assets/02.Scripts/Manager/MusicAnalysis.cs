using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using static System.Math;

namespace _02.Scripts.Manager
{
    public readonly struct TempoCandidate
    {
        public readonly float Bpm, Score, Phase, Strength;
        public TempoCandidate(float bpm, float score, float phase, float strength)
        {
            Bpm = bpm;
            Score = score;
            Phase = phase;
            Strength = strength;
        }
    }

    // 음원 파일의 초 단위 데이터다. 레벨의 BPM이나 노트 위치는 읽지 않는다.
    public sealed class MusicAnalysis
    {
        public readonly float[] Wave;
        public readonly float[][] Bands;
        public readonly float FramesPerSecond, StartSeconds, Length;
        public readonly List<TempoCandidate> Candidates = new();

        private MusicAnalysis(Detector detector)
        {
            Wave = detector.Wave.ToArray();
            Bands = new[] { detector.Bands[0].ToArray(), detector.Bands[1].ToArray(), detector.Bands[2].ToArray() };
            FramesPerSecond = detector.Rate / detector.Hop;
            StartSeconds = Detector.Size / (2 * detector.Rate);
            Length = detector.Samples / detector.Rate;
        }

        public int Frame(float seconds) => (int)Ceiling((seconds - StartSeconds) * FramesPerSecond);

        public float Accent(float seconds)
        {
            var i = Frame(seconds);
            var radius = (int)Round(FramesPerSecond * .038);
            var lo = Max(0, i - radius);
            var hi = Min(Wave.Length, i + radius + 1);
            if (hi <= lo) return 0;
            var tmp = new float[hi - lo];
            var sum = 0f;
            for (var b = 0; b < 3; b++)
            {
                Array.Copy(Bands[b], lo, tmp, 0, tmp.Length);
                Array.Sort(tmp);
                sum += Min(2, Percentile(tmp, .80)) * (b == 0 ? .5f : .25f);
            }
            return sum;
        }

        public static async UniTask<MusicAnalysis> Analyze(AudioClip clip, Action<float> progress, CancellationToken token)
        {
            if (!clip) throw new ArgumentException("먼저 곡을 여세요.");
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad)
                throw new InvalidOperationException("PCM을 읽지 못합니다. 음원 불러오기 방식을 Decompress On Load로 바꾸거나 직접 BPM을 입력하세요.");
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            await UniTask.WaitWhile(() => clip && clip.loadState == AudioDataLoadState.Loading, cancellationToken: token);
            if (!clip || clip.loadState != AudioDataLoadState.Loaded)
                throw new InvalidOperationException("음원 데이터가 준비되지 않았습니다.");
            var sampleRate = clip.frequency;
            var channels = clip.channels;
            var count = clip.samples;
            var detector = new Detector(sampleRate);
            var block = sampleRate * 4;
            var data = new float[block * channels];
            // GetData는 메인 스레드, 주파수와 주기 계산은 작업 스레드에서 처리한다.
            try
            {
                for (var offset = 0; offset < count; offset += block)
                {
                    token.ThrowIfCancellationRequested();
                    var size = Min(block, count - offset);
                    if (data.Length != size * channels) data = new float[size * channels];
                    if (!clip || !clip.GetData(data, offset)) throw new InvalidOperationException("PCM 읽기에 실패했습니다.");
                    await UniTask.SwitchToThreadPool();
                    detector.Push(data, channels, token);
                    await UniTask.SwitchToMainThread();
                    progress?.Invoke(.86f * (offset + size) / count);
                }
                await UniTask.SwitchToThreadPool();
                var analysis = detector.Complete(token);
                await UniTask.SwitchToMainThread();
                token.ThrowIfCancellationRequested();
                progress?.Invoke(1);
                return analysis;
            }
            finally
            {
                await UniTask.SwitchToMainThread();
            }
        }

        private static float Percentile(float[] sorted, double percent)
        {
            var position = (sorted.Length - 1) * percent;
            var index = (int)position;
            return sorted[index] + (sorted[Min(index + 1, sorted.Length - 1)] - sorted[index]) * (float)(position - index);
        }

        // 1024점 Hann 창에서 3개 대역의 로그 스펙트럼 증가량만 남긴다.
        public sealed class Detector
        {
            public const int Size = 1024;
            internal readonly List<float> Wave = new();
            internal readonly List<float>[] Bands = { new(), new(), new() };
            internal readonly float Rate;
            internal readonly int Hop;
            internal int Samples;
            private readonly int _stride;
            private readonly double[] _real = new double[Size], _imag = new double[Size];
            private readonly double[] _window = new double[Size], _previous = new double[Size / 2];
            private readonly double[] _cos = new double[Size / 2], _sin = new double[Size / 2];
            private readonly int[] _reversed = new int[Size], _band = new int[Size / 2], _counts = new int[3];
            private readonly float[] _ring = new float[Size], _rise = new float[3];
            private int _used, _pending;
            private float _sum;

            public Detector(int sampleRate)
            {
                if (sampleRate < 8000) throw new ArgumentException("8kHz 이상의 음원을 선택하세요.");
                _stride = Max(1, (int)Round(sampleRate / 23000d));
                Rate = sampleRate / (float)_stride;
                Hop = (int)Round(Rate * .005);
                for (var i = 0; i < Size; i++)
                {
                    _window[i] = .5 - .5 * Cos(2 * PI * i / (Size - 1));
                    for (int bit = 1, v = i; bit < Size; bit *= 2, v >>= 1)
                        _reversed[i] = (_reversed[i] << 1) | (v & 1);
                    if (i >= Size / 2) continue;
                    _cos[i] = Cos(-2 * PI * i / Size);
                    _sin[i] = Sin(-2 * PI * i / Size);
                    var hz = i * Rate / Size;
                    var b = hz > 20 && hz < 150 ? 0 : hz > 150 && hz < 2000 ? 1 : hz > 2000 && hz < 9000 ? 2 : -1;
                    _band[i] = b;
                    if (b >= 0) _counts[b]++;
                }
            }

            public void Push(float[] input, int channels = 1, CancellationToken token = default)
            {
                if (channels < 1 || input.Length % channels != 0) throw new ArgumentException("잘못된 PCM 채널입니다.");
                for (var i = 0; i < input.Length; i += channels)
                {
                    for (var c = 0; c < channels; c++) _sum += input[i + c];
                    if (++_pending < _stride) continue;
                    _ring[_used++] = _sum / (_stride * channels);
                    _pending = 0;
                    _sum = 0;
                    Samples++;
                    if (_used < Size) continue;
                    token.ThrowIfCancellationRequested();
                    Spectrum();
                    Array.Copy(_ring, Hop, _ring, 0, Size - Hop);
                    _used -= Hop;
                }
            }

            private void Spectrum()
            {
                var peak = 0f;
                for (var i = 0; i < Size; i++)
                {
                    _real[_reversed[i]] = _ring[i] * _window[i];
                    _imag[i] = 0;
                    if (Abs(i - Size / 2) <= Hop / 2) peak = Max(peak, Abs(_ring[i]));
                }
                Wave.Add(peak);
                for (var half = 1; half < Size; half *= 2)
                {
                    var step = Size / (2 * half);
                    for (var start = 0; start < Size; start += half * 2)
                    {
                        for (var k = 0; k < half; k++)
                        {
                            var a = start + k;
                            var b = a + half;
                            var x = _cos[k * step];
                            var y = _sin[k * step];
                            var r = _real[b] * x - _imag[b] * y;
                            var im = _real[b] * y + _imag[b] * x;
                            _real[b] = _real[a] - r;
                            _imag[b] = _imag[a] - im;
                            _real[a] += r;
                            _imag[a] += im;
                        }
                    }
                }
                Array.Clear(_rise, 0, 3);
                for (var i = 1; i < Size / 2; i++)
                {
                    var band = _band[i];
                    if (band < 0) continue;
                    var mag = Log(1 + 2 * Sqrt(_real[i] * _real[i] + _imag[i] * _imag[i]));
                    _rise[band] += (float)Max(0, mag - _previous[i]);
                    _previous[i] = mag;
                }
                for (var b = 0; b < 3; b++) Bands[b].Add(_rise[b] / Max(1, _counts[b]));
            }

            public MusicAnalysis Complete(CancellationToken token = default)
            {
                var data = new MusicAnalysis(this);
                if (Wave.Count == 0) return data;
                foreach (var band in data.Bands)
                {
                    var sorted = (float[])band.Clone();
                    Array.Sort(sorted);
                    var norm = Max(.0001f, Percentile(sorted, .95));
                    for (var i = 0; i < band.Length; i++) band[i] /= norm;
                }
                if (data.Length >= 8) data.FindCandidates(token);
                return data;
            }
        }

        private void FindCandidates(CancellationToken token)
        {
            var count = Wave.Length;
            var env = new float[count];
            var sum = new double[count + 1];
            for (var i = 0; i < count; i++)
            {
                for (var b = 0; b < 3; b++) env[i] += Min(2, Bands[b][i]) / 3;
                sum[i+1] = sum[i] + env[i];
            }
            double mean = 0;
            for (var i = 0; i < count; i++)
            {
                env[i] = Max(0, env[i] - (float)((sum[Min(i+16, count)] - sum[Max(i-15, 0)]) / 31));
                mean += env[i];
            }
            mean /= count;
            var centered = new double[count];
            for (var i = 0; i < count; i++) centered[i] = env[i] - mean;
            var corr = new double[(int)Ceiling(FramesPerSecond * 240 / 65) + 2];
            for (var lag = 0; lag < corr.Length; lag++)
            {
                token.ThrowIfCancellationRequested();
                double dot = 0;
                for (var i = lag; i < count; i++) dot += centered[i] * centered[i-lag];
                if (lag == 0 && dot < 1e-6) return;
                corr[lag] = lag == 0 ? dot : dot / corr[0];
            }
            double At(double lag)
            {
                var a = (int)lag;
                return corr[a] + (lag - a) * (corr[a+1] - corr[a]);
            }
            var scores = new double[2920];
            for (var i = 0; i < scores.Length; i++)
            {
                var period = FramesPerSecond * 60 / (65 + i * .05);
                scores[i] = (At(period) + .65 * At(2 * period) + .35 * At(3 * period) + .2 * At(4 * period)) / 2.2;
            }
            var peaks = new List<int>();
            for (var i = 1; i < scores.Length - 1; i++)
                if (scores[i] >= .1 && scores[i] > scores[i-1] && scores[i] > scores[i+1]) peaks.Add(i);
            peaks.Sort((a,b) => scores[b].CompareTo(scores[a]));
            var sorted = (float[])env.Clone();
            Array.Sort(sorted);
            var threshold = Percentile(sorted, .8);
            var hits = new List<int>();
            for (var i = 1; i < count - 1; i++)
                if (env[i] > threshold && env[i] > env[i-1] && env[i] >= env[i+1]) hits.Add(i);
            if (hits.Count == 0) return;
            foreach (var index in peaks)
            {
                var bpm = 65 + index * .05;
                if (Candidates.Exists(other => Abs(other.Bpm - bpm) <= 1)) continue;
                Candidates.Add(Refine(bpm, scores[index], hits, env, token));
                if (Candidates.Count == 3) break;
            }
        }

        private TempoCandidate Refine(double bpm, double score, List<int> hits, float[] env, CancellationToken token)
        {
            var best = 0d;
            var candidate = new TempoCandidate((float)bpm, (float)score, 0, 0);
            static double Norm(double x, double y) => Sqrt(x*x + y*y);
            for (var i = -60; i <= 60; i++)
            {
                token.ThrowIfCancellationRequested();
                var trial = bpm + .01 * i;
                double a = 0, b = 0, c = 0, d = 0, e = 0, f = 0, total = 0;
                foreach (var frame in hits)
                {
                    var phase = 2 * PI * (StartSeconds + frame / (double)FramesPerSecond) * trial / 60;
                    var x = Cos(phase);
                    var y = Sin(phase);
                    var x2 = x*x - y*y;
                    var y2 = 2*x*y;
                    var weight = env[frame];
                    a += x * weight;
                    b += y * weight;
                    c += x2 * weight;
                    d += y2 * weight;
                    e += (x2*x2 - y2*y2) * weight;
                    f += 2*x2*y2 * weight;
                    total += weight;
                }
                var confidence = (Norm(a,b) + 2 * Norm(c,d) + Norm(e,f)) / (4 * total);
                if (confidence <= best || confidence < .1) continue;
                best = confidence;
                candidate = new TempoCandidate((float)Round(trial, 2), (float)score,
                    (float)(Atan2(b,a) * 60 / (2 * PI * trial)), (float)(Norm(a,b) / total));
            }
            return candidate;
        }
    }
}
