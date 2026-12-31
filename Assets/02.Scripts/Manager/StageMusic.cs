using System;
using System.Collections.Generic;
using System.IO;
using _02.Scripts.ScriptableObjects;
using Newtonsoft.Json;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 음악을 고르기 전에는 파일 경로와 박자 정보만 읽는다.
    public static class StageMusic
    {
        public struct Song
        {
            public string address;
            public string title;
            public string artist;
            public string style;
            public string tags;
            public float bpm;
            public int meter;
            public float offset;
            public float seconds;
            public float preview;
            public float loudness;
            public bool score;
            public int repeatBeats;
            [JsonIgnore] public string stage;
            [JsonIgnore] public bool IsBonus => address != null && address.StartsWith("$Tune", StringComparison.Ordinal);

            public void ApplyTo(Level level)
            {
                level.packedSong = null;
                level.musicPath = address;
                level.musicName = title;
                level.authorName = artist;
                level.defaultBpm = bpm;
                level.beatsPerMeasure = meter;
                level.startOffset = offset;
            }
        }

        private sealed class Catalog
        {
            public Song[] Songs { get; set; }
            public Dictionary<string, float> StageSeconds { get; set; }
        }

        private static Catalog _catalog;
        private static readonly Dictionary<string, Song> ByAddress = new(StringComparer.Ordinal);

        private static void Load()
        {
            if (_catalog != null) return;
            var source = Resources.Load<TextAsset>("ScoreMaps/StageMusic");
            if (!source) throw new InvalidDataException("내장곡 목록을 찾지 못했습니다.");
            var catalog = JsonConvert.DeserializeObject<Catalog>(source.text);
            if (catalog?.Songs == null || catalog.StageSeconds == null)
                throw new InvalidDataException("내장곡과 기본 스테이지의 재생 시간을 확인하세요.");
            ByAddress.Clear();
            foreach (var song in catalog.Songs)
            {
                if (!IsSongPath(song.address) || !ByAddress.TryAdd(song.address, song))
                    throw new InvalidDataException($"내장곡 주소를 확인하세요. {song.title}");
            }
            _catalog = catalog;
        }

        // 예전 전투에 쓰던 곡은 저장된 맵에서 계속 찾을 수 있게 원래 주소로 싣는다.
        private static bool IsSongPath(string path) => path != null &&
            (path.StartsWith("$Tune", StringComparison.Ordinal) || path.StartsWith("$Hydro", StringComparison.Ordinal));

        public static bool TryExtra(string path, out Song song)
        {
            song = default;
            if (!IsSongPath(path)) return false;
            Load();
            return ByAddress.TryGetValue(path, out song);
        }

        public static IEnumerable<Song> Browse()
        {
            Load();
            foreach (var song in _catalog.Songs) yield return song;

            // 진행 중인 맵은 선곡 화면과 같은 채보에서 제목과 첫 박을 읽는다.
            var used = new HashSet<string>(ByAddress.Keys, StringComparer.Ordinal);
            foreach (var world in StageCatalog.Read())
            foreach (var stage in world.stages)
            {
                var chart = stage.levelData;
                if (!used.Add(chart.musicPath)) continue;
                // 본편이 한 번만 연주하고 끝내는 맵에서도 새 맵은 음원 끝까지 쓸 수 있다.
                if (!_catalog.StageSeconds.TryGetValue(chart.musicPath, out var seconds))
                    seconds = chart.startOffset + chart.endBeat * 60 / chart.defaultBpm;
                yield return new Song
                {
                    address = chart.musicPath, title = chart.musicName, artist = chart.authorName,
                    stage = chart.levelName, tags = world.DisplayName,
                    bpm = chart.defaultBpm, meter = chart.beatsPerMeasure, offset = chart.startOffset,
                    seconds = seconds,
                    preview = chart.startOffset + 16 * 60 / chart.defaultBpm,
                    score = chart.musicPath.StartsWith("$Hydro", StringComparison.Ordinal)
                };
            }
        }
    }
}
