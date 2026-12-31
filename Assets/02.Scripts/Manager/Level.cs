using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // JSON에는 기존의 appearBeat 키를 유지한다. 판정과 이벤트 시각은 서로 다른 속성으로 읽는다.
    [Serializable]
    public class Level
    {
        public const int CurrentFormat = 2;

        [NonSerialized] public string loadedPath;
        public int formatVersion = 1;
        public string levelUuid = Guid.NewGuid().ToString();
        // 같은 작품의 예전 채보와 플레이 기록을 섞지 않는다. 이전 JSON은 그대로 기존 기록을 읽는다.
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public int scoreEdition;
        [JsonIgnore] public string RecordId => scoreEdition > 0 ? $"{levelUuid}-v{scoreEdition}" : levelUuid;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public string story;
        public float startOffset;
        public int beatsPerMeasure = 4;
        public float defaultBpm = 120f;
        public float baseScrollSpeed = 5f;
        public string bossId = "Slime";
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public BossArt customBoss;

        // 기술 예고와 분열 껍질은 자동 교체하지 않는다. 직접 고른 그림은 기믹과 관계없이 우선한다.
        public string ArtFor(Note n)
        {
            if (!string.IsNullOrEmpty(n.artId)) return n.artId;
            if (customBoss == null || n.skin != Skin.Boss || n.mechanic != Mechanic.Normal ||
                n.spell is not (BossSpell.None or BossSpell.Bolt))
                return null;
            return n.IsHold ? customBoss.hold : n.IsGuard ? customBoss.guard : customBoss.attack;
        }

        public string musicPath = "";
        public PackedSong packedSong;
        [JsonIgnore] public bool HasPackedSong => packedSong != null && packedSong.name == musicPath;
        public string levelName = "Untitled";
        public string musicName = "Untitled";
        public string authorName = "Anonymous";
        public string backgroundId = "Sky";
        public string groundId = "Ground";
        public float endBeat;
        public float fadeBeats = 2f;
        // movement가 없는 기존 맵은 저장된 달리기 선택을 그대로 사용한다.
        public bool chase = true;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public BattleMovement movement;
        [JsonIgnore] public BattleMovement Movement => movement != BattleMovement.Legacy ? movement :
            chase ? BattleMovement.Pursuit : BattleMovement.Stand;

        public void SetMovement(BattleMovement mode)
        {
            movement = mode;
            if (mode != BattleMovement.Legacy)
                chase = mode is BattleMovement.Advance or BattleMovement.Pursuit;
        }

        // 기존 파일의 재도전 옵션을 유지한다. 켜면 하트 세 개를 다 잃었을 때만 돌아간다.
        public bool retryOnMiss = true;
        public int clearHitPercent;
        public string theme = "Meadow";
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public Landmark landmark;
        public float rimStrength = 1f;
        public List<Note> pattern = new();
        public List<LevelEvent> events = new();
        public List<StageLayer> layers = new();
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool hideLandscape, hideTerrain, hideSun;

        public static Level Empty() => new()
        {
            formatVersion = CurrentFormat, bossId = "SlimePrince", clearHitPercent = 65
        };

        public Level Copy()
        {
            var copy = (Level)MemberwiseClone();
            copy.pattern = pattern.Select(n => n.Copy()).ToList();
            copy.events = events.Select(e => e.Copy()).ToList();
            copy.customBoss = customBoss?.Copy();
            copy.layers = layers.Select(l => l.Copy()).ToList();
            return copy;
        }

        public static Level Parse(string json, string source = null)
        {
            var level = JsonConvert.DeserializeObject<Level>(json) ?? throw new InvalidDataException("빈 레벨입니다.");
            level.loadedPath = source;
            level.CheckData();
            return level;
        }

        public void CheckData()
        {
            if ((uint)movement > (uint)BattleMovement.Pursuit)
                throw new InvalidDataException("전투 중 이동 방식을 확인하세요.");
            SetMovement(movement);
            if (formatVersion < 1 || formatVersion > CurrentFormat)
                throw new InvalidDataException($"지원하지 않는 레벨 버전 {formatVersion}");
            if (!Valid(defaultBpm, 1, 1000) || !Valid(baseScrollSpeed, .01f, 1000) ||
                !Valid(startOffset, -36000, 36000) || !Valid(endBeat, 0, 10000000) ||
                !Valid(rimStrength, 0, 2) || !Valid(fadeBeats, 0, 128) || clearHitPercent is < 0 or > 100 ||
                beatsPerMeasure < 1 || beatsPerMeasure > 64 || (uint)landmark > (uint)Landmark.Drawbridge)
                throw new InvalidDataException("BPM, 박자, 시작점 또는 속도를 확인하세요.");
            if (pattern == null || events == null || string.IsNullOrWhiteSpace(bossId))
                throw new InvalidDataException("보스 또는 트랙 정보가 없습니다.");
            if (string.IsNullOrWhiteSpace(levelUuid)) levelUuid = Guid.NewGuid().ToString();
            if (levelUuid.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || levelUuid.Contains("/") || levelUuid.Contains("\\"))
                throw new InvalidDataException("기록 ID에 경로를 사용할 수 없습니다.");
            musicPath ??= "";
            if (HasPackedSong) packedSong.Check();
            else packedSong = null;
            var images = StageLayer.Validate(layers);
            customBoss?.Validate(images);
            ValidateScore(images, pattern, events);
        }

        internal static void ValidateScore(Dictionary<string, StageLayer> images, List<Note> pattern,
            List<LevelEvent> events)
        {
            var ids = new HashSet<string>();
            foreach (var n in pattern)
            {
                if (n == null || string.IsNullOrWhiteSpace(n.noteType) || !Valid(n.HitBeat, -1024, 10000000)
                    || !Valid(n.leadBeats, 0, 64) || !Valid(n.durationBeats, 0, 1024)
                    || !Valid(n.size, .25f, 4) || !Valid(n.windupBeats, 0, 32) || !Valid(n.height, -3, 3)
                    || (uint)n.flight > (uint)Flight.Dart || (uint)n.skin > (uint)Skin.Lance
                    || (uint)n.spell > (uint)BossSpell.Counterweight
                    || (uint)n.mechanic > (uint)Mechanic.Decoration || (n.durationBeats > 0 && (!n.IsGuard || !n.Required)))
                    throw new InvalidDataException("노트의 판정 박, 비행, 크기, 유지 길이와 방어 여부를 확인하세요.");
                StageLayer.Require(images, n.artId, LayerSlot.Projectile);
                if (string.IsNullOrEmpty(n.id) || !ids.Add(n.id)) n.id = Guid.NewGuid().ToString("N");
            }
            foreach (var e in events)
            {
                if (e == null || !Valid(e.TriggerBeat, -1024, 10000000) || !Valid(e.durationBeats, 0, 100000)
                    || (uint)e.kind > (uint)CueKind.BossAnimation || (uint)e.easing > (uint)Transition.Pulse
                    || (uint)e.condition > (uint)CueCondition.Defeat || (e.condition != CueCondition.Beat && !e.CanReact)
                    || !Valid(e.value, -10000, 10000) || !Valid(e.secondary, -10000, 10000) ||
                    (e.kind == CueKind.Tempo && (!Valid(e.value, 1, 1000) || e.TriggerBeat < 0)))
                    throw new InvalidDataException("이벤트의 위치나 값을 확인하세요.");
                if (string.IsNullOrEmpty(e.id) || !ids.Add(e.id)) e.id = Guid.NewGuid().ToString("N");
                if (e.kind == CueKind.LayerMotion)
                {
                    if (string.IsNullOrEmpty(e.layerId) || !images.TryGetValue(e.layerId, out var target) || target.IsClip)
                        throw new InvalidDataException("움직임을 적용할 레이어를 찾지 못했습니다.");
                    if (!e.ValidMotion()) throw new InvalidDataException($"{e.TriggerBeat:0.###}박에서 레이어의 목표 값을 확인하세요.");
                }
                if (e.kind == CueKind.BossAnimation)
                {
                    if (string.IsNullOrEmpty(e.layerId) || e.durationBeats < .01f)
                        throw new InvalidDataException("재생할 보스 동작과 길이를 지정하세요.");
                    StageLayer.Require(images, e.layerId, LayerSlot.BossAnimation);
                }
                if (e.kind == CueKind.PostProcess && !e.ValidFilter())
                    throw new InvalidDataException($"{e.TriggerBeat:0.###}박에서 화면 효과의 종류와 강도를 확인하세요.");
                e.text ??= "";
                e.preset ??= "";
            }
        }

        internal static bool Valid(float n, float lo, float hi) => n >= lo && n <= hi;
    }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum BattleMovement { Legacy, Duel, Stand, Advance, Pursuit }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum Landmark { Classic, Village, Mill, Orchard, Grove, Jetty, Viaduct, Mine, Pass, Gate, Cloister, Gallery, Throne, Outpost, Workshop, Beacon, Drawbridge }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum BossSpell
    {
        None, Bolt, FireFan, SlimeSpring, Briar, TwinFlame, TidalWave, Uproot, Cannon, Thunder, Phalanx,
        MoonOrbit, LookingGlass, Requiem, Shrapnel, Bulwark,
        FeatherFan, JellyPunch, SeedSling, SporePod, SpringCap, DrawBlade, FryPod,
        WaterSkip, WheelRoll, Quake, GearWind, PincerSnap, WindShear, StormLink,
        StormDive, GateDrop, LockShot, NightDive, Eclipse, Talons, GlassBreak,
        CardTrick, Juggle, HatTrick, Toll, KnightMarch, Pendulum, Seal, CrownBind,
        RimCall, DrumRoll, CymbalEcho, DrumBreak,
        CrossStitch, Shuttle, ThreadPull, RibbonKnot,
        LampRelay, PaperFlock, LeafFall, NightSignal,
        BoltRain, IronRain, HarpoonLine, Counterweight
    }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum Flight { Auto, Linear, Arc, Rush, StopAndDash, Bounce, Wave, Step, Dart }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum Mechanic { Normal, Armor, Break, Split, Fragment, Decoration }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum Skin { Boss, Slime, Mushroom, Stone, Sword, Cable, Snake, Lance }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum CueKind
    {
        State, Checkpoint, Tutorial, BossCue, BossPose, CameraZoom, CameraPan, Shake,
        Palette, Saturation, Bloom, Weather, Burst, Sound, Barrage, TravelSpeed, Tempo, Flash,
        LayerMotion, PostProcess, BossAnimation
    }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum Transition { Smooth, Linear, In, Out, Pulse }
    [JsonConverter(typeof(StringEnumConverter))]
    public enum CueCondition { Beat, Hit, Miss, Contact, Clear, Defeat }
    public enum CueTrack { Progress, Boss, Camera, Background, Effects, Sound }

    [Serializable]
    public class Note
    {
        public string id = Guid.NewGuid().ToString("N");
        public float appearBeat;
        public string noteType = "Attack";
        public float durationBeats;
        public float leadBeats;
        public float windupBeats = .5f;
        public float size = 1f;
        public float height = 1f;
        public Flight flight;
        public Skin skin;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public string artId;
        public Mechanic mechanic;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public BossSpell spell;
        public string groupId;
        public bool locked;

        [JsonIgnore] public float HitBeat { get => appearBeat; set => appearBeat = value; }
        [JsonIgnore] public float EndBeat => HitBeat + durationBeats;
        [JsonIgnore] public bool IsGuard => noteType == "Defend";
        [JsonIgnore] public bool IsHold => durationBeats > 0;
        // 첫 접촉 다음부터 반 박 간격이다. 끝박에 너무 가까우면 반격만 남긴다.
        internal bool HasHoldAccent(int pulse) => durationBeats - pulse * .5f >= .19f;

        // 에디터에서 보스 기본 그림을 고르면 연출과 소리가 같은 무기를 따른다.
        public static Skin Weapon(string bossId) => bossId switch
        {
            "MushBoom" or "Toadstool" or "BriarTree" or "FlowerHare" or "MirrorJester" or "BellWraith" or "MoonOwl"
                or "MirrorShade" or "DrumBoar" or "BeaconFox" => Skin.Sword,
            "GuardianOfGrassland" or "HillColossus" or "SteamCrab" or "IronRam" or "SiegeTurtle" => Skin.Cable,
            "LakeKoi" or "RiverSerpent" or "StormDrake" => Skin.Snake,
            _ => Skin.Lance
        };

        // 예전 맵의 그림 선택도 지금 쓰는 네 가지 무기로 해석한다.
        internal Skin HeldWeapon(string bossId) => skin switch
        {
            Skin.Boss when IsHold && SpellPreset.Binds(spell) => Skin.Cable,
            Skin.Boss => Weapon(bossId),
            Skin.Mushroom => Skin.Sword,
            Skin.Stone => Skin.Cable,
            Skin.Slime => Skin.Lance,
            _ => skin
        };

        public bool ClashesSword(string bossId) => HeldWeapon(bossId) == Skin.Sword;
        public bool UsesCable(string bossId) => HeldWeapon(bossId) == Skin.Cable;
        [JsonIgnore] public bool Required => mechanic != Mechanic.Decoration && mechanic != Mechanic.Split;

        public Note Copy() => (Note)MemberwiseClone();

        public Note Clone()
        {
            var copy = Copy();
            copy.id = Guid.NewGuid().ToString("N");
            return copy;
        }
    }

    [Serializable]
    public class LevelEvent
    {
        public float Interpolate(float t)
        {
            return easing switch
            {
                Transition.Linear => t,
                Transition.In => t * t,
                Transition.Out => t * (2 - t),
                Transition.Pulse => t >= 1 ? 0 : Mathf.Sin(Mathf.PI * t),
                _ => t * t * (3 - 2 * t)
            };
        }


        public string id = Guid.NewGuid().ToString("N");
        public float appearBeat;
        [JsonProperty] public bool? isCheckpoint { get; set; }
        [JsonProperty] public bool? playDustParticle { get; set; }
        public CueKind kind;
        public float durationBeats;
        public float value = 1;
        public float secondary;
        public string preset = "";
        public string text = "";
        public Transition easing;
        public int seed = 1;
        public string ownerId;
        public bool locked;
        public CueCondition condition;
        public string layerId;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool repeat;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public LayerProperty property;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public ScreenFilter filter;
        [System.ComponentModel.DefaultValue(1f), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public float blue = 1;

        [JsonIgnore] public bool CanReact => kind is CueKind.Shake or CueKind.Burst or CueKind.Barrage or CueKind.Flash or CueKind.Sound;
        [JsonIgnore] public bool NeedsTarget => condition is CueCondition.Hit or CueCondition.Miss or CueCondition.Contact;
        public void Unlink()
        {
            ownerId = null;
            if (NeedsTarget) condition = CueCondition.Beat;
        }
        [JsonIgnore] public float TriggerBeat { get => appearBeat; set => appearBeat = value; }
        [JsonIgnore] public float EndBeat => appearBeat + durationBeats;
        [JsonIgnore] public bool Checkpoint => kind == CueKind.Checkpoint || isCheckpoint == true;
        [JsonIgnore] public CueTrack Track => kind switch
        {
            CueKind.BossCue or CueKind.BossPose or CueKind.BossAnimation => CueTrack.Boss,
            CueKind.CameraZoom or CueKind.CameraPan or CueKind.Shake => CueTrack.Camera,
            CueKind.Palette or CueKind.Bloom or CueKind.Saturation or CueKind.TravelSpeed or CueKind.LayerMotion => CueTrack.Background,
            CueKind.Weather or CueKind.Burst or CueKind.Barrage or CueKind.Flash or CueKind.PostProcess => CueTrack.Effects,
            CueKind.Sound => CueTrack.Sound,
            _ => CueTrack.Progress
        };

        internal bool ValidMotion() => property switch
        {
            LayerProperty.Position => Level.Valid(value, -2000, 2000) && Level.Valid(secondary, -2000, 2000),
            LayerProperty.Scale => Level.Valid(value, .001f, 30) && Level.Valid(secondary, .001f, 30),
            LayerProperty.Rotation => Level.Valid(value, -10000, 10000),
            LayerProperty.Opacity => Level.Valid(value, 0, 1),
            LayerProperty.Color => Level.Valid(value, 0, 3) && Level.Valid(secondary, 0, 3) && Level.Valid(blue, 0, 3),
            _ => false
        };

        internal bool ValidFilter() => filter switch
        {
            ScreenFilter.Exposure => Level.Valid(value, -2, 2),
            ScreenFilter.Contrast or ScreenFilter.Saturation => Level.Valid(value, -1, 2),
            ScreenFilter.Color => Level.Valid(value, 0, 2) && Level.Valid(secondary, 0, 2) && Level.Valid(blue, 0, 2),
            _ => (uint)filter <= (uint)ScreenFilter.Invert && Level.Valid(value, 0, 1)
        };

        public LevelEvent Copy() => (LevelEvent)MemberwiseClone();

        public LevelEvent Clone()
        {
            var copy = Copy();
            copy.id = Guid.NewGuid().ToString("N");
            return copy;
        }
    }
}
