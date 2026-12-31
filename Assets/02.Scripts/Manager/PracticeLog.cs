using System;
using System.Collections.Generic;

namespace _02.Scripts.Manager
{
    // 현재 채보로 직접 쳐 본 기록이다. 노트마다 누적값과 마지막 한 번만 두며 파일과 이력에는 넣지 않는다.
    public sealed class PracticeLog
    {
        public sealed class Row
        {
            public readonly string Id;
            public readonly float Beat;
            public readonly bool Guard, Hold;
            public int Attempts { get; private set; }
            public int Misses { get; private set; }
            public bool LastMiss { get; private set; }
            public float LastInputBeat { get; private set; }
            public float LastOffsetMs { get; private set; }
            public float ReleasedEarlyMs { get; private set; }
            public float MeanErrorMs => Attempts > Misses ? _sumAbsolute / (Attempts - Misses) : 0;
            private float _sumAbsolute;

            public Row(Note note)
            {
                Id = note.id;
                Beat = note.HitBeat;
                Guard = note.IsGuard;
                Hold = note.IsHold;
            }

            internal void Add(Target target, BeatClock clock)
            {
                Attempts++;
                LastMiss = target.State == HitState.Missed;
                LastInputBeat = target.InputBeat;
                var pressed = !float.IsNegativeInfinity(LastInputBeat);
                LastOffsetMs = pressed ? (clock.SecondsAt(LastInputBeat) - target.HitSeconds) * 1000 : 0;
                ReleasedEarlyMs = Hold && pressed && LastMiss
                    ? Math.Max(0, (target.EndSeconds - clock.SecondsAt(target.ResolutionBeat)) * 1000) : 0;
                if (LastMiss) Misses++;
                else _sumAbsolute += Math.Abs(LastOffsetMs);
            }
        }

        public sealed class Summary
        {
            public int Attempts { get; private set; }
            public int Misses { get; private set; }
            public int Hits => Attempts - Misses;
            public float MeanOffsetMs => Hits > 0 ? _total / Hits : 0;
            public float MeanErrorMs => Hits > 0 ? _absolute / Hits : 0;
            private float _total, _absolute;

            internal void Add(Row row)
            {
                Attempts++;
                if (row.LastMiss)
                {
                    Misses++;
                    return;
                }
                _total += row.LastOffsetMs;
                _absolute += Math.Abs(row.LastOffsetMs);
            }
        }

        private readonly Dictionary<string, Row> _rows = new();
        public Summary Cuts { get; private set; } = new();
        public Summary Guards { get; private set; } = new();
        public int Count => Cuts.Attempts + Guards.Attempts;
        public Row Latest { get; private set; }
        public IEnumerable<Row> Rows => _rows.Values;
        public bool TryGet(string id, out Row row) => _rows.TryGetValue(id, out row);

        public void Record(Target target, BeatClock clock)
        {
            if (target.State is not (HitState.Hit or HitState.Missed)) return;
            if (!_rows.TryGetValue(target.Note.id, out var row))
            {
                row = new Row(target.Note);
                _rows.Add(row.Id, row);
            }
            row.Add(target, clock);
            (row.Guard ? Guards : Cuts).Add(row);
            Latest = row;
        }

        public void Clear()
        {
            _rows.Clear();
            Latest = null;
            Cuts = new Summary();
            Guards = new Summary();
        }
    }
}
