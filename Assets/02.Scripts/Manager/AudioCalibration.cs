using System;
using System.Collections.Generic;
using System.Linq;

namespace _02.Scripts.Manager
{
    // 시간 단위는 DSP 초다. 보정에서 들려 주는 클릭 자체에는 저장된 값을 적용하지 않는다.
    public sealed class AudioCalibration
    {
        public const int LimitMs = 1000;
        public readonly bool Bluetooth;
        public readonly double Interval;
        public readonly double Origin;
        private readonly List<double> _samples = new(16);
        private double _lastInput = double.NegativeInfinity;
        private long _lastIndex = -1;
        private long _latestClick = -1, _previousClick = -1;

        public int Count => _samples.Count;
        public int Required => Bluetooth ? 8 : 16;
        public bool Complete => Count >= Required;
        public int OffsetMs => Milliseconds(Median(_samples));

        public int ScatterMs
        {
            get
            {
                var center = Median(_samples);
                return Milliseconds(Median(_samples.Select(v => Math.Abs(v - center))));
            }
        }

        public AudioCalibration(bool bluetooth, float bpm, double origin)
        {
            Bluetooth = bluetooth;
            Origin = origin;
            var period = 60d / (bpm > 0 && bpm < 300 ? bpm : 98);
            // 98 BPM에서 +400ms를 다음 클릭 기준 -212ms로 읽지 않도록 한 클릭마다 두 박을 쓴다.
            Interval = bluetooth ? Math.Max(1.2d, period * 2) : period;
        }

        public void RecordScheduled(long index)
        {
            // 다음 소리를 미리 예약했어도, 바로 앞 소리에 맞춰 늦게 도착한 입력이 있을 수 있다.
            if (index <= _latestClick) return;
            _previousClick = _latestClick;
            _latestClick = index;
        }

        public bool TapInput(double eventTime, double readTime, double dsp)
        {
            var age = readTime - eventTime;
            if (_latestClick < 0 || !(age >= -.005 && age <= .25)) return false;
            return Tap(dsp - Math.Max(0, age), _latestClick + 1);
        }

        public bool Tap(double dsp, long scheduledCount)
        {
            if (Complete || double.IsNaN(dsp) || double.IsInfinity(dsp) || dsp - _lastInput < Interval * .42) return false;
            var elapsed = dsp - Origin;
            // 무선도 0 ms 근처에서 조금 일찍 누를 수 있다. 이 구간의 표본도 버리지 않고 0으로 포함한다.
            const double early = .035;
            var index = (long)Math.Floor(elapsed / Interval + (Bluetooth ? early / Interval : .5d));
            if (index < 0 || index >= scheduledCount || index <= _lastIndex) return false;
            if (_latestClick >= 0 && index != _latestClick && index != _previousClick) return false;
            var delta = elapsed - index * Interval;
            if (Bluetooth && (delta < -early - .000001 || delta > LimitMs / 1000d + .000001)) return false;
            _samples.Add(Bluetooth ? Math.Max(0, delta) : delta);
            _lastInput = dsp;
            _lastIndex = index;
            return true;
        }

        private static int Milliseconds(double value) => (int)Math.Round(value * 1000, MidpointRounding.AwayFromZero);

        private static double Median(IEnumerable<double> samples)
        {
            var numbers = samples.OrderBy(x => x).ToArray();
            return numbers.Length == 0 ? 0 : (numbers[numbers.Length / 2] + numbers[(numbers.Length - 1) / 2]) * .5;
        }
    }

    public readonly struct AudioStart
    {
        public readonly double ClockDelay;
        public readonly double MusicDelay;
        public readonly double FilePosition;

        // 정지 위치에서 재개할 때 앞부분을 잘라내지 않는다. 먼저 소리를 보내고 출력 지연만큼 화면을 기다린다.
        public AudioStart(double position, float rate, float outputDelay, double warmup)
        {
            FilePosition = Math.Max(0, position);
            var silence = Math.Max(0, -position / rate);
            ClockDelay = Math.Max(0, outputDelay) + Math.Max(0, warmup - silence);
            MusicDelay = ClockDelay + silence - outputDelay;
        }
    }
}
