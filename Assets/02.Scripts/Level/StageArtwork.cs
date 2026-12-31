using System;
using System.Collections.Generic;
using System.IO;
using _02.Scripts.Manager;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _02.Scripts.Level
{
    internal sealed class StageImage
    {
        public readonly string Id, Title, Group;
        public readonly Texture2D Texture;
        public bool CanReplace => Group != "도형";
        public StageImage(string id, string title, string group, Texture2D texture)
        {
            Id = id;
            Title = title;
            Group = group;
            Texture = texture;
        }
    }

    // 내장 그림은 읽기만 한다. 직접 넣은 그림은 현재 레벨에서 쓰는 동안만 GPU에 둔다.
    internal sealed class StageArtwork : IDisposable
    {
        private readonly BattleCanvas _canvas;
        private readonly List<StageImage> _sources = new();
        private readonly Dictionary<string, StageImage> _byName = new();
        private readonly Dictionary<Texture2D, StageImage> _originals = new();
        private readonly List<(string alias, string id)> _aliases = new();
        private readonly Dictionary<string, StageLayer> _clips = new();
        public StageLayer Clip(string id) => id != null && _clips.TryGetValue(id, out var clip) ? clip : null;

        public void BindClips(List<StageLayer> layers)
        {
            _clips.Clear();
            foreach (var layer in layers)
                if (layer.IsClip) _clips.Add(layer.id, layer);
        }

        private readonly Dictionary<string, Texture2D> _colors = new();
        internal readonly List<(Texture2D original, Texture2D variant)> Variants = new();
        private readonly Dictionary<(byte[] png, bool pixel, int columns, int rows), Texture2D> _textures = new();
        private readonly HashSet<(byte[] png, bool pixel, int columns, int rows)> _used = new();
        private readonly List<(byte[] png, bool pixel, int columns, int rows)> _unused = new();
        private string _boss;
        private Texture2D _sky, _ground;
        public IReadOnlyList<StageImage> Sources => _sources;
        public Texture2D HoldWeapon { get; private set; }

        public StageArtwork(BattleCanvas canvas)
        {
            _canvas = canvas;
            foreach (var image in Resources.LoadAll<Texture2D>("BeatArt/ProjectilePalette"))
                _colors.Add("Journey/" + image.name, image);
        }

        public StageImage Source(string id) => id != null && _byName.TryGetValue(id, out var item) ? item : null;

        public Texture2D this[string id] => _byName[id].Texture;

        private (byte[] png, bool pixel, int columns, int rows) PictureKey(StageLayer layer)
        {
            var shape = layer.slot is LayerSlot.Projectile or LayerSlot.BossAnimation ||
                layer.IsOriginal && Source(layer.source)?.Group is "전투" or "탄막";
            return (layer.Picture, layer.pixelArt, shape ? layer.columns : 0, shape ? layer.rows : 0);
        }

        public Texture2D Picture(StageLayer layer) =>
            layer.Picture != null && _textures.TryGetValue(PictureKey(layer), out var texture)
                ? texture : Source(layer.source)?.Texture;

        private void Add(string key, string title, string group, Texture2D texture)
        {
            if (!texture || _byName.ContainsKey(key)) return;
            // 같은 그림이 보스 프리팹과 기술 양쪽에 들어 있다. 그림을 두 번 꺼내면 뒤의 PNG가 앞의 수정을 덮는다.
            if (_originals.TryGetValue(texture, out var original))
            {
                _byName.Add(key, original);
                _aliases.Add((key, original.Id));
                return;
            }
            // 첫 타격 도중에 새 동작과 파편을 위한 스프라이트를 만들지 않는다.
            _canvas.Layers.Register(texture);
            _canvas.Prepare(texture);
            var item = new StageImage(key, title, group, texture);
            _originals.Add(texture, item);
            _byName.Add(key, item);
            _sources.Add(item);
        }

        public void Catalog(LevelManager game, Dictionary<string, Texture2D> shots, Dictionary<string, Texture2D[]> poses)
        {
            var sky = game.Background ? game.Background.texture : null;
            var ground = game.Ground ? game.Ground.texture : null;
            if (_sources.Count > 0 && _boss == game.currentBoss.bossId && _sky == sky && _ground == ground)
            {
                if (!game.isLevelEditor) AddSkillSprites(game);
                return;
            }
            _sources.Clear();
            Variants.Clear();
            _byName.Clear();
            _originals.Clear();
            _aliases.Clear();
            _boss = game.currentBoss.bossId;
            _sky = sky;
            _ground = ground;
            Add("Sky", "기본 하늘", "배경", sky);
            Add("Ground", "기본 바닥", "바닥", ground);
            void Art(string id, string title, string group = "배경") =>
                Add(id, title, group, _colors.TryGetValue(id, out var color) ? color : BattleCanvas.Texture(id));
            void Variant(string original, string id, string title)
            {
                var source = this[original];
                var image = _colors.TryGetValue(id, out var color) ? color : source;
                Add(id, title, "탄막", image);
                _canvas.Layers.Register(image, source);
                Variants.Add((source, image));
            }
            Art("Block", "사각형", "도형");
            Art("Dot", "원", "도형");
            Art("Flare", "빛", "도형");
            Art("UI/Checkpoint", "체크포인트 깃발", "전투");
            Art("SkyFade", "하늘 그라데이션");
            Art("Ridge", "먼 산");
            Art("Woods", "숲");
            Art("Leaves", "덤불", "바닥");
            Art("Road", "돌길", "바닥");
            Art("Bridge", "다리", "바닥");
            Art("Daisies", "꽃밭", "바닥");
            Art("ClockFace", "시계");
            Art("Pennants", "깃발");
            Art("Turrets", "첨탑");
            Art("Wheel", "관람차");
            Art("Gear", "톱니바퀴");
            Art("Furnace", "용광로");
            Art("Stars", "별");
            Art("Carnival", "축제 천막");
            Art("Shimmer", "물결");
            Art("SlashArc", "검 궤적", "전투");
            Art("Journey/MineWall", "갱도 안쪽");
            Art("Journey/CastleWall", "성벽 안쪽");
            Art("Journey/Paving", "마을 돌길", "바닥");
            Art("Journey/Trail", "과수원 흙길", "바닥");
            Art("Journey/Roots", "나무뿌리", "바닥");
            Art("Journey/Timber", "나무다리", "바닥");
            Art("Journey/Moss", "이끼 낀 돌", "바닥");
            Art("Journey/Slate", "석판", "바닥");
            Art("Journey/Royal", "왕궁 바닥", "바닥");
            Art("Journey/Village", "풍차 마을");
            Art("Journey/Mill", "물레방앗간");
            Art("Journey/Orchard", "사과밭");
            Art("Journey/Grove", "버섯 숲");
            Art("Journey/Jetty", "나루터");
            Art("Journey/Viaduct", "무너진 돌다리");
            Art("Journey/Mine", "옛 광산");
            Art("Journey/Pass", "산마루");
            Art("Journey/Outpost", "군영 초소");
            Art("Journey/Workshop", "깃발 공방");
            Art("Journey/Beacon", "봉화대");
            Art("Journey/Drawbridge", "도개교");
            Art("Journey/Gate", "성문");
            Art("Journey/Cloister", "기사의 정원");
            Art("Journey/Gallery", "거울 회랑");
            Art("Journey/Throne", "왕좌");
            Art("Journey/Fire", "불덩이", "탄막");
            Art("Journey/Glob", "점액탄", "탄막");
            Art("Journey/Thorn", "가시 열매", "탄막");
            Art("Journey/Magma", "용암탄", "탄막");
            Art("Journey/Tide", "물보라", "탄막");
            Art("Journey/Spark", "전격탄", "탄막");
            Art("Journey/Spirit", "도깨비불", "탄막");
            Art("Journey/Twin", "두 겹 불덩이", "탄막");
            Art("Journey/Shell", "황금 껍질", "탄막");
            Art("Journey/Arrow", "푸른 쇠뇌 화살", "탄막");
            Variant("Journey/Arrow", "Journey/CutArrow", "베는 쇠뇌 화살");
            Art("Journey/Mace", "가시 철구", "탄막");
            Art("Journey/Axe", "손도끼", "탄막");
            Art("Journey/Icicle", "고드름", "탄막");
            Art("Journey/Boulder", "막는 바위", "탄막");
            Variant("Journey/Boulder", "Journey/CutBoulder", "금이 간 둥근 돌");
            Art("Journey/Shot", "대포알", "탄막");
            Art("Journey/Sword", "날아오는 검", "탄막");
            Art("Journey/Moon", "초승달 검", "탄막");
            Art("Journey/Hammer", "전투 망치", "탄막");
            Art("Journey/Chain", "사슬 고리", "탄막");
            Art("Journey/Cuff", "사슬 이음쇠", "탄막");
            Art("Journey/Weight", "사슬 추", "탄막");
            Art("Journey/Shaft", "긴 창대", "탄막");
            Art("Journey/Grip", "창 손잡이", "탄막");
            Art("Journey/Pommel", "창 꼬리 장식", "탄막");
            Art("Journey/Scales", "용 비늘", "탄막");
            Art("Journey/Fin", "용 지느러미", "탄막");
            Art("Journey/Barb", "용 꼬리 끝", "탄막");
            Variant("Journey/Barb", "Journey/GuardBarb", "막는 세 갈래 날");
            Art("Journey/Splash", "튀는 점액", "탄막");
            Art("Journey/Vine", "가시 덩굴", "탄막");
            Art("Journey/Crag", "솟는 바위", "탄막");
            Art("Journey/Cloud", "먹구름", "탄막");
            Art("Journey/Wave", "파도", "탄막");
            Art("Journey/Barrel", "포구", "탄막");
            Art("Journey/Glass", "마법 거울", "탄막");
            Art("Journey/SunGate", "소환진", "탄막");
            Art("Journey/RuneGate", "마왕의 문", "탄막");
            Art("Journey/Ward", "왕가의 방패", "전투");
            Art("Journey/WardHit", "금이 간 방패", "전투");
            Art("Journey/WardCrack", "쪼개진 방패", "전투");
            Art("Journey/Grenade", "세 갈래 폭탄", "탄막");
            Art("Journey/Bolt", "막는 톱날 화살", "탄막");
            Variant("Journey/Bolt", "Journey/CutBolt", "베는 톱날 화살");
            Art("Journey/Cinder", "불붙은 파편", "탄막");
            Art("Journey/Shard", "방패 조각", "전투");
            Art("Journey/Blast", "화약 불꽃", "탄막");
            Art("Journey/Spike", "얼음 기둥", "탄막");
            Art("Journey/Quill", "깃살", "탄막");
            Art("Journey/PracticeSpear", "나무 창", "탄막");
            Art("Journey/JellyFist", "젤리 주먹", "탄막");
            Art("Journey/LeafDart", "잎새 칼", "탄막");
            Art("Journey/Chestnut", "밤송이", "탄막");
            Art("Journey/Carrot", "당근 창", "탄막");
            Art("Journey/Cap", "포자 갓", "탄막");
            Art("Journey/Spore", "독포자", "탄막");
            Art("Journey/Knife", "버섯 단검", "탄막");
            Art("Journey/Fry", "날치", "탄막");
            Art("Journey/Bubble", "쌍둥이 물방울", "탄막");
            Art("Journey/Surf", "파도 칼날", "탄막");
            Art("Journey/StoneFist", "돌주먹", "탄막");
            Art("Journey/Wheelstone", "돌바퀴", "탄막");
            Art("Journey/Flint", "돌파편", "탄막");
            Art(BattleStage.Cog, "두 번 베는 톱니바퀴", "탄막");
            Art(BattleStage.CogCore, "톱니바퀴의 붉은 심", "탄막");
            Art("Journey/Screw", "나사못", "탄막");
            Art("Journey/Gale", "세 갈래 날을 감싼 바람", "탄막");
            Variant("Journey/Gale", "Journey/CutGale", "베는 돌개바람");
            Art("Journey/Cymbal", "작은 징", "탄막");
            Art("Journey/Drumstick", "푸른 북채", "탄막");
            Art("Journey/ClashPair", "겹친 징", "탄막");
            Art("Journey/WarDrum", "진군 북", "탄막");
            Art("Journey/Yarn", "실타래", "탄막");
            Art("Journey/Needle", "은바늘", "탄막");
            Art("Journey/SilkBow", "리본 매듭", "탄막");
            Art("Journey/Bobbin", "실패", "탄막");
            Art("Journey/Lantern", "붉은 등", "탄막");
            Art("Journey/Swallow", "종이 제비", "탄막");
            Art("Journey/Maple", "단풍잎", "탄막");
            Art("Journey/NightLamp", "푸른 등", "탄막");
            Art("Journey/RedBolt", "쇠뇌 화살", "탄막");
            Art("Journey/IronBall", "쇠구슬", "탄막");
            Art("Journey/RopeKnot", "밧줄 매듭", "탄막");
            Art("Journey/Winch", "도르래", "탄막");
            Art("Journey/WardKey", "성문 열쇠", "탄막");
            Art("Journey/NightQuill", "밤깃", "탄막");
            Art("Journey/GlassShard", "거울 파편", "탄막");
            Art("Journey/DiamondCard", "마술 카드", "탄막");
            Art("Journey/JesterKnife", "광대의 단검", "탄막");
            Art("Journey/Mallet", "종을 치는 종채", "탄막");
            Variant("Journey/Mallet", "Journey/GuardMallet", "막는 종채");
            Art("Journey/Helm", "기사의 투구", "탄막");
            Art("Journey/Bell", "왕의 종", "탄막");
            Art("Journey/Chime", "종소리", "탄막");
            Art("Journey/WraithBlade", "망령의 검", "탄막");
            Art("Journey/Sling", "새총", "탄막");
            Art("Journey/Bud", "장미 봉오리", "탄막");
            Art("Journey/SpringCap", "뜀버섯", "탄막");
            Art("Journey/Winder", "태엽 손잡이", "탄막");
            Art("Journey/Pincer", "집게", "탄막");
            Art("Journey/Grille", "철창", "탄막");
            Art("Journey/Eclipse", "가려진 달", "탄막");
            Art("Journey/Hat", "광대의 모자", "탄막");
            Art("Journey/Padlock", "봉인의 자물쇠", "탄막");
            Art("Journey/River", "나루터 물살", "배경");
            Art("Journey/Pier", "무너진 교각", "배경");
            Art("Journey/Deck", "도개교 상판", "배경");
            Art("Journey/Thicket", "길을 막은 가시덤불", "배경");
            Art("Journey/GlassEdge", "뾰족한 거울 조각", "탄막");
            Art("Journey/TwinShard", "두 갈래로 깨질 거울", "탄막");
            Art("Journey/Rake", "발톱 자국", "탄막");
            Art("Journey/BarbWeb", "거미의 독침", "탄막");
            Art("Journey/TetherPoint", "밧줄 작살", "탄막");
            Art("Journey/RoyalArrow", "성벽 화살", "탄막");
            Art("Journey/WallBolt", "성벽 쇠화살", "탄막");
            Art("Journey/WindCurl", "회오리", "탄막");
            Art("Journey/SealEcho", "봉인의 메아리", "탄막");
            Art("Journey/ShieldDash", "방패 돌진", "전투");
            Art("Journey/DrakeDive", "비룡의 급강하", "전투");
            Art("Journey/TuskRush", "엄니 돌진", "전투");
            Art("Journey/OwlSwoop", "부엉이의 급강하", "전투");
            Art("Journey/BowReady", "궁수 준비", "전투");
            Art("Journey/BowDraw", "시위 당기기", "전투");
            Art("Journey/BowLoose", "화살 놓기", "전투");
            Art("Journey/KnightRest", "잠든 기사", "전투");
            Art("Journey/KnightCharge", "금이 간 갑옷", "전투");
            Art("Journey/KnightAim", "찌르기 준비", "전투");
            Art("Journey/KnightFall", "쓰러진 기사", "전투");
            Art("Journey/BrokenBell", "깨진 종", "전투");
            Art("Journey/HearthAsh", "꺼진 화로", "전투");
            Art("Journey/HearthEmber", "장작에 붙은 불씨", "전투");
            Art("Journey/RoundStone", "단단한 둥근 돌", "탄막");
            Art("Journey/KnightThrust", "기사의 찌르기", "전투");
            Art("Journey/Rack", "깃살 발사대", "전투");
            Art("Journey/Lookout", "궁수 초소", "전투");
            Art("Journey/TallGlass", "회랑의 거울", "전투");
            Art("Journey/FistPress", "부푼 주먹", "탄막");
            Art("Journey/MushroomLunge", "검객의 돌진", "전투");
            Art("Journey/ShieldRam", "방패 밀치기", "전투");
            Art("Journey/MirrorLunge", "분신의 돌진", "전투");
            Art("Journey/Thunderbolt", "뿔에 맺힌 벼락", "탄막");
            Art("Journey/MoonGust", "발톱이 가른 바람", "탄막");
            Art("Journey/Resonance", "종의 울림", "탄막");
            Art("Journey/StoneChunk", "금이 간 돌", "탄막");
            Art("Journey/Crusher", "구르는 큰 바위", "탄막");
            Art("Journey/OreBit", "광석 조각", "탄막");
            Art("Journey/SteelPin", "팔의 고정 핀", "탄막");
            Art("Journey/CoalPan", "봉화 화로", "전투");
            Art("Journey/Clamp", "다문 집게", "탄막");
            Art("Journey/ScoutArrow", "초소 화살", "탄막");
            Art("Journey/HeavyBolt", "무거운 쇠화살", "탄막");
            Art("Journey/PracticeBall", "솜을 댄 깃살", "탄막");
            Art("Journey/Cocoon", "거미줄 고치", "탄막");
            Art("Journey/SilkTie", "거미줄 매듭", "탄막");
            Art("Journey/HookSting", "거미 독침", "탄막");
            Art("Journey/Ember", "불씨", "탄막");
            Art("Journey/FoxFlame", "여우불", "탄막");
            Art("Journey/FireStream", "쏟아지는 불길", "탄막");
            Art("Journey/BriarSpike", "가지 끝 가시", "탄막");
            Art("Journey/SeedShell", "단단한 열매", "탄막");
            Art("Journey/Taproot", "가시 뿌리", "탄막");
            Art("Journey/Skipper", "작은 물결", "탄막");
            Art("Journey/RiverCrest", "높은 파도", "탄막");
            Art("Journey/DoubleWave", "두 물결이 든 방울", "탄막");
            Art("Journey/Torrent", "쏟아지는 물살", "탄막");
            Art("Journey/BladeWind", "검객의 검기", "탄막");
            Art("Journey/ShadeEdge", "분신의 검기", "탄막");
            var boss = game.currentBoss;
            if (boss.displaySprite) Add("Boss/" + _boss, boss.bossName, "전투", boss.displaySprite.texture);
            void BossArt(string key, string pose, Sprite sprite, string group = "전투")
            {
                if (sprite) Add(key + "/" + _boss, boss.bossName + " " + pose, group, sprite.texture);
            }
            BossArt("Windup", "준비", boss.windupSprite);
            BossArt("Strike", "발사", boss.strikeSprite);
            BossArt("Defeat", "쓰러짐", boss.deadSprite);
            if (boss.weaponSprite)
            {
                BossArt("Cut", "베기", boss.CutSprite, "탄막");
                BossArt("GuardShot", "방어", boss.GuardSprite, "탄막");
            }
            HoldWeapon = boss.weaponSprite ? boss.weaponSprite.texture : null;
            Add("Weapon/" + _boss, boss.bossName + " " + BossHolds.Native(_boss).Title(), "탄막", HoldWeapon);
            // 다른 보스에게 바늘과 작살 기술을 붙인 경우에도 원래 무기를 꺼낸다.
            foreach (var other in game.Bosses)
                if (other.bossId is "SilkWeaver" or "SiegeTurtle" && other.weaponSprite)
                    Add("Weapon/" + other.bossId, other.bossName + " 긴 방어", "탄막", other.weaponSprite.texture);
            foreach (var shot in shots)
            {
                var title = shot.Key switch
                {
                    "SlimeBall" => "슬라임", "SlimeArrow" => "화살", "MiniMushroomWarrior" => "버섯 기사",
                    "Stone" => "바위", "Flower" => "꽃", "MushroomPoison" => "독", _ => shot.Key
                };
                Add("Note/" + shot.Key, title, "탄막", shot.Value);
            }
            foreach (var set in poses)
            {
                var motion = set.Key switch
                {
                    "Run" => "달리기", "Idle" => "대기", "Draw" => "발도 준비", "Slash" => "내려베기",
                    "Rise" => "올려베기", "Cross" => "가로베기", "Guard" => "받아치기",
                    "Hold" => "검 맞대기", "Push" => "밀어내기", "Recoil" => "피격",
                    "Duel" => "거리 재기", "Brace" => "검 받치기", "Step" => "내딛기",
                    "Recover" => "깃발로 복귀", _ => set.Key
                };
                for (var i = 0; i < set.Value.Length; i++)
                {
                    var frame = set.Value[i];
                    if (frame) Add("Pose/" + frame.name, $"{motion} {i + 1:00}", "동작", frame);
                }
            }
            if (game.player.GuardFrames != null)
            {
                var index = 0;
                foreach (var frame in game.player.GuardFrames)
                    if (frame) Add("Guard/" + frame.texture.name, $"방어 물결 {++index:00}", "방어 물결", frame.texture);
            }
            Art(PixelFxSheet.BladeImage, "검을 맞댄 불씨", "전투");
            Art(PixelFxSheet.HurtImage, "피격 불꽃", "전투");
            AddSkillSprites(game);
        }

        // 실제 전투에서는 다른 보스의 기술까지 읽지 않는다. 편집할 때는 기술을 새로 붙이거나
        // 미리 들려줄 패턴만 임시로 재생할 수 있으므로 목록을 한 번에 준비한다.
        private void AddSkillSprites(LevelManager game)
        {
            var used = game.isLevelEditor ? null : InLevel(game.Chart);
            void Art(string id, string title, string group)
            {
                if (used != null && !used.Contains(id) || _byName.ContainsKey(id)) return;
                Add(id, title, group, BattleCanvas.Texture(id));
            }

            Art("Journey/RippleStone", "세 번 튀는 물수제비", "탄막");
            Art("Journey/FoamCurl", "방울에서 갈라진 물결", "탄막");
            Art("Journey/SurfKnife", "앞서 오는 물보라", "탄막");
            Art("Journey/HighBreaker", "뒤따르는 큰 파도", "탄막");
            Art("Journey/CapSeed", "갓에서 터진 포자", "탄막");
            Art("Journey/SpringPuff", "뜀버섯 포자", "탄막");
            Art("Journey/DrawCut", "발도 검기", "탄막");
            Art("Journey/MoonReturn", "돌아오는 칼바람", "탄막");
            Art("Journey/StarQuill", "칼바람 사이의 깃털", "탄막");
            Art("Journey/FanPlume", "펼친 깃살", "탄막");
            Art("Journey/FlashQuill", "속공 깃살", "탄막");
            Art("Journey/SwiftPad", "속공 솜뭉치", "탄막");
            Art("Journey/JellyBounce", "튀는 점액", "탄막");
            Art("Journey/CoilFist", "늘어나는 주먹", "탄막");
            Art("Journey/DartSlime", "속공 점액", "탄막");
            Art("Journey/WingFist", "속공 주먹", "탄막");
            Art("Journey/ThornVine", "덩굴에서 돋은 가시", "탄막");
            Art("Journey/QuickSlash", "빠른 검기", "탄막");
            Art("Journey/RootStone", "뿌리 뽑힌 바위", "탄막");
            Art("Journey/StoneHeart", "바위 속 결정", "탄막");
            Art("Journey/BasaltRidge", "지면 강타의 큰 바위", "탄막");
            Art("Journey/CopperChunk", "포탄 뒤의 구리 광석", "탄막");
            Art("Journey/RivetBall", "포격용 쇠구슬", "탄막");
            Art("Journey/QuartzBurst", "태엽에 물린 수정", "탄막");
            Art("Journey/ShellPlate", "포탄의 쇳조각", "탄막");
            Art("Journey/HotSliver", "포탄 속 불붙은 광석", "탄막");
            Art("Journey/AmberBoulder", "두 번 베는 바위", "탄막");
            Art("Journey/WindDrill", "잎을 감은 칼바람", "탄막");
            Art("Journey/StormHail", "칼바람 뒤의 우박", "탄막");
            Art("Journey/DiveBolt", "내려꽂는 벼락", "탄막");
            Art("Journey/CloudSpark", "구름에서 튄 불꽃", "탄막");
            Art("Journey/ThunderCloud", "구름에 맺힌 벼락", "탄막");
            Art("Journey/DivePlumes", "떨어지는 깃털", "탄막");
            Art("Journey/DuskPlume", "월식의 깃털", "탄막");
            Art("Journey/DarkMoon", "달을 가리는 칼바람", "탄막");
            Art("Journey/MapleFlame", "불붙은 단풍잎", "탄막");
            Art("Journey/MarchVane", "진군 깃발 화살", "탄막");
            Art("Journey/MarchHammer", "진군 쇠몽둥이 화살", "탄막");
            Art("Journey/RallyVane", "북소리 끝의 깃살", "탄막");
            Art("Journey/RamBolt", "세 발 연속 쇠촉", "탄막");
            Art("Journey/BlackFletch", "속사의 검은 화살", "탄막");
            Art("Journey/TwinPoint", "속사의 두 갈래 쇠촉", "탄막");
            Art("Journey/EchoFletch", "두 발씩 오는 깃살", "탄막");
            Art("Journey/TowerBolt", "성벽의 세 갈래 화살", "탄막");
            Art("Journey/CrownArrow", "성벽의 왕관 화살", "탄막");
            Art("Journey/CrossSting", "엇갈리는 독침", "탄막");
            Art("Journey/CrossPod", "엇갈린 실이 감긴 고치", "탄막");
            Art("Journey/BowSting", "매듭 사이의 독침", "탄막");
            Art("Journey/EyePod", "독침 사이의 고치", "탄막");
            Art("Journey/NeedleFang", "실을 꿴 독침", "탄막");
            Art("Journey/ThreadHeart", "버티며 베는 매듭", "탄막");
            Art("Journey/WatchCoal", "밤의 봉화 불씨", "탄막");
            Art("Journey/FoxMask", "얼굴이 비치는 여우불", "탄막");
            Art("Journey/SwiftFire", "제비 모양 여우불", "탄막");
            Art("Journey/PulleyBall", "도르래로 돌려보낼 쇠구슬", "탄막");
            Art("Journey/SawHarpoon", "철구 사이의 톱날 화살", "탄막");
            Art("Journey/ShieldBolt", "방패로 돌려보낼 화살", "탄막");
            Art("Journey/GateClasp", "두 번 베는 자물쇠", "탄막");
            Art("Journey/GateGem", "자물쇠의 부서진 반쪽", "탄막");
            Art("Journey/KeyBolt", "성문 틈새 화살", "탄막");
            Art("Journey/CrownLink", "사슬의 금이 간 고리", "탄막");
            Art("Journey/ChainEcho", "사슬 뒤의 종소리", "탄막");
            Art("Journey/SplitPrism", "깨진 거울의 왼쪽 조각", "탄막");
            Art("Journey/SplitBlade", "검날이 나온 오른쪽 조각", "탄막");
            Art("Journey/GlassStar", "회전하는 별 파편", "탄막");
            Art("Journey/CrossShade", "엇갈린 검격", "탄막");
            Art("Journey/ScarletPrism", "붉은 거울 파편", "탄막");
            Art("Journey/WatchingShard", "눈이 비치는 파편", "탄막");
            Art("Journey/Backslash", "반사된 검격", "탄막");
            Art("Journey/MirrorThrust", "거울 속 찌르기", "탄막");
            Art("Journey/TwinFlare", "화로의 두 꼬리 여우불", "탄막");
            Art("Journey/WingSeed", "속공 씨앗", "탄막");
            Art("Journey/ScaleDart", "물살을 가르는 비늘", "탄막");
            Art("Journey/JetDart", "속공 물방울", "탄막");
            Art("Journey/FlintDart", "속공 돌촉", "탄막");
            Art("Journey/SkimRock", "속공 바윗돌", "탄막");
            Art("Journey/CopperDrill", "속공 나선촉", "탄막");
            Art("Journey/RivetDart", "속공 쇠못", "탄막");
            Art("Journey/BoltSpear", "속공 벼락", "탄막");
            Art("Journey/DashBolt", "속공 쇠화살", "탄막");
            Art("Journey/ShieldKnight", "왕관 기사의 방패", "전투");
            Art("Journey/CrackedKing", "왕관 기사의 갈라진 갑옷", "전투");
            Art("Journey/FallenKing", "쓰러진 왕관 기사", "전투");
            Art("Journey/WingCharge", "날개 기사의 돌진", "전투");
            Art("Journey/WingAim", "날개 기사의 준비", "전투");
            Art("Journey/WingThrust", "날개 기사의 찌르기", "전투");
            Art("Journey/HornCharge", "뿔 기사의 돌진", "전투");
            Art("Journey/HornAim", "뿔 기사의 준비", "전투");
            Art("Journey/HornThrust", "뿔 기사의 찌르기", "전투");
        }

        public static Texture2D Decode(byte[] png, string label, bool readable = false)
        {
            StageLayer.InspectPng(png, out var w, out var h);
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = label, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            try
            {
                if (image.LoadImage(png, !readable) && image.width == w && image.height == h) return image;
                throw new InvalidDataException($"{label} 그림을 읽지 못했습니다. PNG로 다시 저장해 주세요.");
            }
            catch
            {
                Object.Destroy(image);
                throw;
            }
        }

        public static byte[] Export(Texture2D source)
        {
            if (!source) throw new InvalidOperationException("내보낼 그림을 찾지 못했습니다.");
            var old = RenderTexture.active;
            var srgb = GL.sRGBWrite;
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                copy.Apply();
                return copy.EncodeToPNG();
            }
            finally
            {
                GL.sRGBWrite = srgb;
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
            }
        }

        // 이 맵만 꺼낼 때에는 다른 지역의 원경, 바닥과 사용하지 않는 기술을 묶음에서 뺀다.
        // 플레이 결과로 바뀌는 자세, 방어 물결과 쓰러지는 모습은 모두 포함한다.
        internal HashSet<string> InLevel(BeatChart chart)
        {
            var level = chart.Level;
            var used = new HashSet<string>();
            foreach (var layer in level.layers) if (layer.source != null) used.Add(layer.source);
            foreach (var image in _sources)
            {
                // 사용자가 넣은 그림은 위에서 보존했다. 원본 발동작은 이 맵에서 쓸 것만 꺼낸다.
                if (image.Group == "동작")
                {
                    if (image.Id.StartsWith("Pose/Run", StringComparison.Ordinal) && level.Movement != BattleMovement.Pursuit ||
                        image.Id.StartsWith("Pose/Duel", StringComparison.Ordinal) && level.movement != BattleMovement.Duel ||
                        image.Id.StartsWith("Pose/Brace", StringComparison.Ordinal) &&
                            level.movement is not (BattleMovement.Stand or BattleMovement.Advance) ||
                        image.Id.StartsWith("Pose/Step", StringComparison.Ordinal) && level.movement != BattleMovement.Advance)
                        continue;
                    used.Add(image.Id);
                }
                else if (image.Group == "방어 물결" || image.Id == "SlashArc" ||
                    level.customBoss == null && (image.Id.StartsWith("Boss/") || image.Id.StartsWith("Windup/") ||
                    image.Id.StartsWith("Strike/") || image.Id.StartsWith("Defeat/")))
                    used.Add(image.Id);
            }
            if (level.customBoss == null)
            {
                if (_boss is "DrumBoar" or "IronRam")
                {
                    used.Add("Journey/Lookout");
                    used.Add("Journey/BowReady");
                    used.Add("Journey/BowDraw");
                    used.Add("Journey/BowLoose");
                }
                if (_boss == "BriarTree") used.Add("Journey/Thicket");
                if (_boss == "Sparrow") used.Add("Journey/Rack");
                if (_boss == "RiverSerpent")
                {
                    used.Add("Journey/Pier");
                    used.Add("Journey/River");
                }
                if (_boss == "SiegeTurtle") used.Add("Journey/Deck");
                if (_boss == "StormDrake") used.Add("Journey/Cloud");
                if (_boss == "RiverSerpent") used.Add("Journey/Wave");
                if (_boss == "MoonOwl") used.Add("Journey/Eclipse");
                if (_boss == "MirrorShade") used.Add("Journey/TallGlass");
                if (_boss == "BeaconFox")
                {
                    used.Add("Journey/CoalPan");
                    used.Add("Journey/HearthAsh");
                    used.Add("Journey/HearthEmber");
                    used.Add("Journey/NightLamp");
                }
                if (_boss == "SiegeTurtle") used.Add("Journey/Winch");
                if (_boss == "Toadstool") used.Add("Journey/SpringCap");
                if (_boss == "BellWraith")
                {
                    used.Add("Journey/KnightRest");
                    if (!level.hideTerrain) used.Add("Journey/Royal");
                    used.Add("Journey/KnightAim");
                    used.Add("Journey/KnightFall");
                    used.Add("Journey/BrokenBell");
                    used.Add("Journey/Mallet");
                    used.Add("Journey/Chain");
                    used.Add("Journey/Bell");
                }
            }
            var place = level.landmark;
            if (place == Landmark.Classic)
            {
                foreach (var image in _sources)
                    if (image.Group is "배경" or "바닥" && !image.Id.StartsWith("Journey/")) used.Add(image.Id);
            }
            else
            {
                if (!level.hideTerrain)
                {
                    used.Add(BattleLandscape.GroundKey(place));
                    if (level.movement != BattleMovement.Legacy &&
                        place is Landmark.Mill or Landmark.Jetty or Landmark.Viaduct or Landmark.Drawbridge)
                    {
                        used.Add("Journey/Pier");
                        used.Add("Journey/River");
                        used.Add("Shimmer");
                    }
                }
                if (!level.hideLandscape)
                {
                    used.Add(BattleLandscape.PlaceKey(place));
                    used.Add("SkyFade");
                    if (BattleLandscape.Indoors(place)) used.Add(BattleLandscape.WallKey(place));
                    else
                    {
                        used.Add("Sky");
                        used.Add(BattleLandscape.PlaceKey(BattleLandscape.Flank(place)));
                        if (place is Landmark.Jetty or Landmark.Mill or Landmark.Drawbridge) used.Add("Shimmer");
                        if (place is Landmark.Gate or Landmark.Cloister or Landmark.Pass or Landmark.Drawbridge or Landmark.Beacon) used.Add("Stars");
                    }
                }
            }
            if (level.pattern.Count != 0) used.Add(PixelFxSheet.HurtImage);
            foreach (var n in level.pattern)
            {
                if (n.IsHold)
                {
                    used.Add(PixelFxSheet.BladeImage);
                    var motion = BossHolds.Resolve(level, n);
                    if (motion != HoldMotion.None)
                    {
                        used.Add(BattleStage.BindHead(n) ?? "Weapon/" + _boss);
                        if (motion is HoldMotion.Grille or HoldMotion.Chains) used.Add("Journey/Chain");
                        if (motion == HoldMotion.Harpoon) used.Add("Journey/Winch");
                        if (motion == HoldMotion.Silk) used.Add("Journey/SilkTie");
                        if (motion == HoldMotion.Pincer)
                        {
                            used.Add("Journey/Pincer");
                            used.Add("Journey/Clamp");
                            used.Add("Journey/SteelPin");
                        }
                        if (motion == HoldMotion.Root) used.Add("Journey/Crag");
                        if (motion == HoldMotion.Dive) used.Add("Journey/Thunderbolt");
                        if (motion == HoldMotion.Owl) used.Add("Journey/NightQuill");
                        continue;
                    }
                    var sword = n.ClashesSword(_boss);
                    var cable = n.UsesCable(_boss);
                    var dragon = n.HeldWeapon(_boss) == Skin.Snake;
                    if (BossHolds.Native(_boss) == HoldMotion.None && _byName.ContainsKey("Weapon/" + _boss) &&
                        (n.skin == Skin.Boss || n.skin == Manager.Note.Weapon(_boss)))
                        used.Add("Weapon/" + _boss);
                    else
                        used.Add(sword ? "Journey/Sword" : cable ? "Journey/Mace" :
                            dragon ? "Journey/Icicle" : "Journey/Arrow");
                    if (sword)
                    {
                        if (!_byName.ContainsKey("Weapon/" + _boss)) used.Add("Note/MiniMushroomWarrior");
                        continue;
                    }
                    used.Add(cable ? "Journey/Chain" : dragon ? "Journey/Scales" : "Journey/Shaft");
                    used.Add(cable ? "Journey/Cuff" : dragon ? "Journey/Fin" : "Journey/Grip");
                    used.Add(cable ? "Journey/Weight" : dragon ? "Journey/Barb" : "Journey/Pommel");
                    continue;
                }
                if (n.spell is BossSpell.Requiem or BossSpell.KnightMarch)
                    used.Add(n.IsGuard ? BattleStage.KnightAimKey(n.spell) : "Journey/KnightFall");
                var prop = BattleStage.PropKey(n, _boss);
                if (prop != null) used.Add(prop);
                if (n.spell == BossSpell.Shrapnel) used.Add("Journey/Blast");
                if (n.spell is BossSpell.Pendulum or BossSpell.Toll) used.Add("Journey/Chain");
                if (n.spell == BossSpell.Toll) used.Add("Journey/Bell");
                if (n.spell == BossSpell.Seal)
                {
                    used.Add("Journey/Padlock");
                    used.Add("Journey/Bell");
                }
                if (n.spell == BossSpell.Bulwark)
                {
                    used.Add("Journey/Ward");
                    used.Add("Journey/WardHit");
                    used.Add("Journey/WardCrack");
                    used.Add("Journey/Shard");
                }
                if (!string.IsNullOrEmpty(level.ArtFor(n))) continue;
                var key = BattleStage.SpellKey(n, chart);
                if (key == "Journey/CrackedKing") used.Add("Journey/FallenKing");
                if (key != null) used.Add(key);
                else if (n.skin == Skin.Boss && _byName.ContainsKey("Cut/" + _boss))
                    used.Add((n.IsGuard ? "GuardShot/" : "Cut/") + _boss);
                else
                    foreach (var image in _sources)
                        if (image.Id.StartsWith("Note/")) used.Add(image.Id);
            }
            foreach (var (alias, id) in _aliases)
                if (used.Remove(alias)) used.Add(id);
            return used;
        }

        public void Prepare(List<StageLayer> layers)
        {
            _used.Clear();
            foreach (var layer in layers)
            {
                var png = layer.Picture;
                if (png == null)
                {
                    if (layer.IsClip) throw new System.IO.InvalidDataException($"{layer.name} 그림의 PNG가 빠졌습니다.");
                    continue;
                }
                // 같은 PNG를 복제한 뒤 한쪽만 픽셀로 표시할 수 있다.
                var key = PictureKey(layer);
                _used.Add(key);
                if (!_textures.TryGetValue(key, out var image))
                {
                    image = Decode(png, layer.name, key.columns > 0);
                    _textures.Add(key, image);
                    if (key.columns > 0)
                    {
                        _canvas.PrepareHold(image, key.columns, key.rows);
                        image.Apply(false, true);
                    }
                    _canvas.Prepare(image);
                }
                // 파일 검사 때는 아직 이전 무대일 수 있다. 새 보스와 배경이 연결된 뒤에도 필터를 맞춘다.
                var filter = layer.pixelArt ? FilterMode.Point :
                    Source(layer.source)?.Texture.filterMode ?? FilterMode.Bilinear;
                if (image.filterMode != filter) image.filterMode = filter;
            }
        }

        public void Trim()
        {
            _unused.Clear();
            foreach (var key in _textures.Keys)
                if (!_used.Contains(key)) _unused.Add(key);
            foreach (var key in _unused)
            {
                var image = _textures[key];
                _canvas.Forget(image);
                Object.Destroy(image);
                _textures.Remove(key);
            }
        }

        public void Dispose()
        {
            _used.Clear();
            Trim();
        }
    }
}
