using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace _02.Scripts.Manager
{
    // 제작자가 동봉한 표준 MIDI의 템포와 악기별 시작점을 읽는다. 음원 분석 결과와 따로 표시한다.
    public sealed class MidiGuide
    {
        public readonly struct Strike
        {
            public readonly float Beat, Length;
            public readonly int Pitch, Velocity;

            internal Strike(float beat, float length, int pitch, int velocity)
            {
                Beat = beat;
                Length = length;
                Pitch = pitch;
                Velocity = velocity;
            }
        }

        public sealed class Part
        {
            public string Name;
            public readonly List<Strike> Notes = new();
        }

        public readonly List<Part> Parts = new();
        public float Bpm { get; private set; } = 120;
        public int Meter { get; private set; } = 4;
        public bool Changes { get; private set; }
        private readonly int _division;
        private int _index, _stop;
        private readonly byte[] _bytes;

        private int Read()
        {
            if (_index >= _stop) throw new InvalidDataException("MIDI 이벤트가 끝까지 기록되지 않았습니다.");
            return _bytes[_index++];
        }

        private int ChannelData()
        {
            var value = Read();
            if (value > 127) throw new InvalidDataException("MIDI 채널 데이터가 올바르지 않습니다.");
            return value;
        }

        private int Number(int count)
        {
            var value = 0;
            for (var i = 0; i < count; i++) value = (value << 8) + Read();
            return value;
        }

        private int VariableLength()
        {
            var value = 0;
            for (var i = 0; i < 4; i++)
            {
                var next = Read();
                value = (value << 7) | (next & 127);
                if (next < 128) return value;
            }
            throw new InvalidDataException("MIDI 이벤트의 길이가 너무 큽니다.");
        }

        private int End(int length)
        {
            if (length < 0 || length > _stop - _index) throw new InvalidDataException("MIDI 블록이 손상되었습니다.");
            return _index + length;
        }

        public MidiGuide(byte[] bytes)
        {
            if (bytes == null || bytes.Length > 4 * 1024 * 1024) throw new InvalidDataException("MIDI 크기를 확인하세요.");
            _bytes = bytes;
            _stop = bytes.Length;
            if (Number(4) != 0x4d546864) throw new InvalidDataException("표준 MIDI 파일이 아닙니다.");
            var header = End(Number(4));
            var format = Number(2);
            var tracks = Number(2);
            _division = Number(2);
            if (format > 1 || format == 0 && tracks != 1 || header < _index ||
                _division is <= 0 or >= 32768 || tracks is < 1 or > 256)
                throw new InvalidDataException("4분음표 기준의 MIDI 0 또는 1 형식을 사용하세요.");
            _index = header;
            for (var i = 0; i < tracks; i++)
            {
                if (Number(4) != 0x4d54726b) throw new InvalidDataException("MIDI 트랙 헤더가 없습니다.");
                _stop = End(Number(4));
                ReadTrack(i);
                _index = _stop;
                _stop = bytes.Length;
            }
            if (Parts.Count == 0) throw new InvalidDataException("악보에 연주할 음이 없습니다.");
        }

        private void ReadTrack(int track)
        {
            var part = new Part { Name = $"악기 {track + 1}" };
            var active = new Dictionary<int, (float start, int gain)>();
            long tick = 0;
            var running = 0;
            while (_index < _stop)
            {
                tick += VariableLength();
                var beat = tick / (float)_division;
                var status = Read();
                if (status == 255)
                {
                    running = 0;
                    var type = Read();
                    var size = VariableLength();
                    var end = End(size);
                    if (type == 3 && size > 0) part.Name = Encoding.UTF8.GetString(_bytes, _index, Math.Min(size, 72));
                    if (type == 0x51 && size == 3)
                    {
                        var time = Number(3);
                        if (time <= 0) throw new InvalidDataException("MIDI 템포가 올바르지 않습니다.");
                        if (tick == 0) Bpm = (float)Math.Round(60000000d / time, 3);
                        else Changes = true;
                    }
                    if (type == 0x58 && size >= 2)
                    {
                        var top = Read();
                        var bottom = Read();
                        if (tick == 0 && bottom == 2 && top is > 0 and <= 64) Meter = top;
                        else Changes = true;
                    }
                    _index = end;
                    if (type == 0x2f) break;
                    continue;
                }
                if (status is 0xf0 or 0xf7)
                {
                    _index = End(VariableLength());
                    running = 0;
                    continue;
                }
                if (status >= 0xf0) throw new InvalidDataException("지원하지 않는 MIDI 메시지입니다.");
                if (status < 128)
                {
                    if (running == 0) throw new InvalidDataException("MIDI 채널 상태가 없습니다.");
                    _index--;
                    status = running;
                }
                else running = status;
                var kind = status & 0xf0;
                var key = ChannelData();
                if (kind is 0xc0 or 0xd0) continue;
                var velocity = ChannelData();
                if (kind is not (0x80 or 0x90)) continue;
                var id = (status & 15) * 128 + key;
                if (active.TryGetValue(id, out var old))
                {
                    part.Notes.Add(new Strike(old.start, Math.Max(0, beat - old.start), key, old.gain));
                    active.Remove(id);
                }
                if (kind == 0x90 && velocity > 0) active[id] = (beat, velocity);
            }
            foreach (var pair in active)
                part.Notes.Add(new Strike(pair.Value.start, 0, pair.Key % 128, pair.Value.gain));
            if (part.Notes.Count == 0) return;
            part.Notes.Sort((a, b) => a.Beat.CompareTo(b.Beat));
            Parts.Add(part);
        }

        // 첫 박 이전에 연주하는 못갖춘마디다. 악보와 음원 모두 이 길이만큼 앞에서 시작한다.
        public static float PickupBeats(string musicPath) => musicPath == "$HydroMarch" ? 2.5f : 0f;

        // 배포 음원에 같은 연주가 두 차례 들어 있지만 MIDI는 한 순환만 담고 있다.
        public static MidiGuide ForSong(byte[] bytes, string musicPath)
        {
            var guide = new MidiGuide(bytes);
            // 진군곡의 앞 두 박 반은 한 번만 나온다. 악보에 빠진 여덟 박은 녹음에 맞춰 비워 둔다.
            var repeat = musicPath switch
            {
                "$HydroSlay" => 96,
                "$HydroRush" => 176,
                "$HydroVania" => 160,
                "$HydroDarkness" => 192,
                "$HydroMission" => 128,
                "$HydroVaniaFirst" => 132,
                "$HydroBattle" => 112,
                "$HydroMarch" => 120,
                "$HydroStrong" => 176,
                _ => StageMusic.TryExtra(musicPath, out var extra) ? extra.repeatBeats : 0
            };
            if (repeat == 0) return guide;
            var intro = PickupBeats(musicPath);
            // 산마루 전투곡의 두 번째 연주는 첫 32박을 건너뛰고 시작한다.
            var repeatFrom = musicPath == "$HydroMission" ? 32 : 0;
            foreach (var part in guide.Parts)
            {
                var count = part.Notes.Count;
                for (var i = 0; i < count; i++)
                {
                    var n = part.Notes[i];
                    var beat = n.Beat - intro;
                    if (intro > 0) part.Notes[i] = new Strike(beat, n.Length, n.Pitch, n.Velocity);
                    if (beat < repeatFrom || beat >= repeatFrom + repeat) continue;
                    part.Notes.Add(new Strike(beat + repeat, n.Length, n.Pitch, n.Velocity));
                }
            }
            return guide;
        }

        // 초안은 음표가 시작하는 자리에만 생긴다. 두 마디 넘게 비는 파트는 다른 후보가 없을 때 고른다.
        private bool CoversRange(List<Strike> notes, float from, float to)
        {
            if (float.IsPositiveInfinity(to)) return false;
            var previous = from;
            foreach (var note in notes)
            {
                if (note.Beat - previous > Meter * 2) return false;
                previous = note.Beat;
            }
            return to - previous <= Meter * 2;
        }

        public int FindMelody(float from = 0, float to = float.PositiveInfinity)
        {
            var names = new[] { "Main Lead", "Lead", "Melody", "Oboe", "Piano" };
            var best = -1;
            var highest = double.NegativeInfinity;
            var covered = false;
            for (var index = 0; index < Parts.Count; index++)
            {
                var part = Parts[index];
                var notes = part.Notes.Where(n => n.Beat >= from && n.Beat < to).ToList();
                if (notes.Count == 0) continue;
                var covers = CoversRange(notes, from, to);
                if (covered && !covers) continue;
                var priority = Array.IndexOf(names, part.Name);
                var melody = priority >= 0 ? 38 - priority * 2 : 0;
                // 한 화음에 겹친 음 수보다는 선택 구간의 여러 마디에서 실제로 치는 파트를 우선한다.
                var bars = notes.Select(n => Math.Floor(n.Beat / Meter)).Distinct().Count();
                var score = notes.Average(n => n.Pitch) + melody + Math.Min(8, bars) * 5;
                if (part.Name.IndexOf("drum", StringComparison.OrdinalIgnoreCase) >= 0) score -= 42;
                if (notes.Count < 4) score -= 32;
                if (covers == covered && score <= highest) continue;
                covered = covers;
                best = index;
                highest = score;
            }
            return best;
        }
    }
}
