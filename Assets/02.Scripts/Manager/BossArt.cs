using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace _02.Scripts.Manager
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ProjectileTrail { Default, None, Sparks, Stars, Mist, Picture }

    // 맵에 이미 들어 있는 그림은 ID로만 참조한다. 배치할 때 노트와 연출의 ID를 새로 만든다.
    [Serializable]
    public sealed class BossAttack
    {
        public string name;
        public List<Note> notes = new();
        public List<LevelEvent> cues = new();

        public BossAttack Copy() => new()
        {
            name = name, notes = notes.Select(n => n.Copy()).ToList(), cues = cues.Select(c => c.Copy()).ToList()
        };

        public PatternBundle Bundle() => new() { name = name, notes = notes, cues = cues };

        internal bool Uses(string id) => notes.Exists(n => n.artId == id) || cues.Exists(e => e.layerId == id);
    }

    // 이름은 자유롭게 바꿔도 동작과 이벤트는 같은 그림을 가리킨다.
    [Serializable]
    public sealed class BossArt
    {
        public string name;
        public float height = 158;
        public bool hover;
        public string idle, ready, strike, hit, defeat;
        public string attack, guard, hold;

        public List<BossAttack> attacks = new();

        public BossArt Copy()
        {
            var copy = (BossArt)MemberwiseClone();
            copy.attacks = attacks.Select(a => a.Copy()).ToList();
            return copy;
        }

        public bool Uses(string id) => !string.IsNullOrEmpty(id) &&
            (id == idle || id == ready || id == strike || id == hit || id == defeat ||
             id == attack || id == guard || id == hold || attacks.Exists(a => a.Uses(id)));

        internal void Validate(Dictionary<string, StageLayer> images)
        {
            if (string.IsNullOrWhiteSpace(name) || !Level.Valid(height, 32, 360) || string.IsNullOrEmpty(idle))
                throw new InvalidDataException("새 보스의 이름과 키, 대기 그림을 확인하세요.");
            foreach (var id in new[] { idle, ready, strike, hit, defeat })
                StageLayer.Require(images, id, LayerSlot.BossAnimation);
            foreach (var id in new[] { attack, guard, hold })
                StageLayer.Require(images, id, LayerSlot.Projectile);
            attacks ??= new List<BossAttack>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var attack in attacks)
            {
                if (attack == null || string.IsNullOrWhiteSpace(attack.name) || !names.Add(attack.name) ||
                    attack.notes == null || attack.cues == null)
                    throw new InvalidDataException("보스의 공격 이름과 내용을 확인하세요. 같은 이름은 한 번만 쓸 수 있습니다.");
                Level.ValidateScore(images, attack.notes, attack.cues);
                if (!attack.notes.Exists(n => n.Required) || attack.cues.Exists(e => e.Track == CueTrack.Progress))
                    throw new InvalidDataException($"'{attack.name}'에는 베기나 방어가 필요합니다. BPM과 체크포인트는 맵에서 정하세요.");
            }
        }
    }

    public sealed partial class StageLayer
    {
        [JsonIgnore] public bool IsClip => slot is LayerSlot.Projectile or LayerSlot.Particle or LayerSlot.BossAnimation;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public ProjectileTrail trail;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public string particleId;
        [System.ComponentModel.DefaultValue(6), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int particleCount = 6;
        [System.ComponentModel.DefaultValue(1f), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float particleSize = 1;

        public static float ParticleLife(float seconds) => Mathf.Min(.205f, Mathf.Max(.065f, seconds * .32f));

        // 단발 동작은 지정한 구간에 시트 전체를 맞추고, 반복은 BPM 변경도 반영한다.
        public int PoseFrame(float fraction) => Mathf.Clamp(Mathf.FloorToInt(fraction * frames), 0, frames - 1);

        public int LoopFrame(BeatClock clock, float start, float beat)
        {
            if (frames <= 1 || beat <= start) return 0;
            var elapsed = framesPerSecond > 0
                ? clock.Duration(start, beat) * framesPerSecond
                : (beat - start) * framesPerBeat;
            return Mathf.Min(frames - 1, Mathf.FloorToInt(Mathf.Repeat(elapsed + .00001f, frames)));
        }

        public Vector4 Frame(int index)
        {
            var rect = FrameUV(index);
            return new Vector4(rect.x, rect.y, rect.width, rect.height);
        }

        internal static void Require(Dictionary<string, StageLayer> images, string id, LayerSlot slot)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!images.TryGetValue(id, out var clip) || clip.slot != slot)
                throw new InvalidDataException(slot switch
                {
                    LayerSlot.Particle => "꼬리에 사용할 파티클 그림이 없습니다.",
                    LayerSlot.BossAnimation => "보스 동작에 사용할 그림을 찾지 못했습니다.",
                    _ => "노트에 사용할 그림을 찾지 못했습니다."
                });
        }

        internal bool SameClip(StageLayer other) =>
            IsClip && slot == other.slot && name == other.name && pixelArt == other.pixelArt &&
            frames == other.frames && columns == other.columns && rows == other.rows &&
            framesPerBeat == other.framesPerBeat && framesPerSecond == other.framesPerSecond &&
            trail == other.trail && particleId == other.particleId && particleCount == other.particleCount &&
            particleSize == other.particleSize && Picture.AsSpan().SequenceEqual(other.Picture);

        private void CheckClip(Dictionary<string, StageLayer> images)
        {
            if (IsClip && (string.IsNullOrWhiteSpace(name) || !string.IsNullOrEmpty(source) ||
                !string.IsNullOrEmpty(parentId) || (Picture == null && string.IsNullOrEmpty(fileName)) ||
                (frames > 1 && framesPerBeat <= 0 && framesPerSecond <= 0)))
                throw new InvalidDataException("노트와 보스 동작의 이름, PNG, 재생 속도를 확인하세요.");
            if ((uint)trail > (uint)ProjectileTrail.Picture || (trail != ProjectileTrail.Default && slot != LayerSlot.Projectile) ||
                (trail == ProjectileTrail.Picture) != !string.IsNullOrEmpty(particleId) ||
                particleCount < 1 || particleCount > 12 || !Level.Valid(particleSize, .25f, 3))
                throw new InvalidDataException("파티클의 그림과 개수, 크기를 확인하세요.");
            Require(images, particleId, LayerSlot.Particle);
        }
    }
}
