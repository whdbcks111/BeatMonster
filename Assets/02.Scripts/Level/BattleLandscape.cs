using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleLandscape
    {
        internal const float BridgeSpan = 242;
        private readonly BattleCanvas _view;
        private readonly Texture2D _ridge = BattleCanvas.Texture("Ridge");
        private readonly Texture2D _woods = BattleCanvas.Texture("Woods");
        private readonly Texture2D _leaves = BattleCanvas.Texture("Leaves");
        private readonly Texture2D _fade = BattleCanvas.Texture("SkyFade");
        private readonly Texture2D _clock = BattleCanvas.Texture("ClockFace");
        private readonly Texture2D _flags = BattleCanvas.Texture("Pennants");
        private readonly Texture2D _turrets = BattleCanvas.Texture("Turrets");
        private readonly Texture2D _wheel = BattleCanvas.Texture("Wheel");
        private readonly Texture2D _gear = BattleCanvas.Texture("Gear");
        private readonly Texture2D _furnace = BattleCanvas.Texture("Furnace");
        private readonly Texture2D _stars = BattleCanvas.Texture("Stars");
        private readonly Texture2D _carnival = BattleCanvas.Texture("Carnival");
        private readonly Texture2D _shimmer = BattleCanvas.Texture("Shimmer");
        private readonly Texture2D _flowers = BattleCanvas.Texture("Daisies");
        private readonly Texture2D _road = BattleCanvas.Texture("Road");
        private readonly Texture2D _bridge = BattleCanvas.Texture("Bridge");
        private readonly LevelManager _manager;
        private StageEffects _fx;
        private Palette _colors;
        private float _travel;

        public BattleLandscape(BattleCanvas view, LevelManager manager)
        {
            _view = view;
            _manager = manager;
        }

        private readonly struct Palette
        {
            public readonly Color Sky, Ridge, Wood, Ground, Leaves, Sun;
            public Palette(int sky, int ridge, int wood, int ground, int leaves, int sun)
            {
                Sky = Rgb(sky);
                Ridge = Rgb(ridge);
                Wood = Rgb(wood);
                Ground = Rgb(ground);
                Leaves = Rgb(leaves);
                Sun = Rgb(sun);
            }

            public Palette(Palette a, Palette b, float t)
            {
                Sky = Color.Lerp(a.Sky, b.Sky, t);
                Ridge = Color.Lerp(a.Ridge, b.Ridge, t);
                Wood = Color.Lerp(a.Wood, b.Wood, t);
                Ground = Color.Lerp(a.Ground, b.Ground, t);
                Leaves = Color.Lerp(a.Leaves, b.Leaves, t);
                Sun = Color.Lerp(a.Sun, b.Sun, t);
            }

            public static Palette Get(string theme) => theme switch
            {
                "Fair" => new Palette(0xffebe0, 0xe4a497, 0x986787, 0xffe7aa, 0x4b6656, 0xffedae),
                "Foundry" => new Palette(0xffac79, 0xb5675f, 0x522f45, 0xffba88, 0x271f38, 0xffdb85),
                "Lake" => new Palette(0x5d80bb, 0x4667a2, 0x334378, 0x9ed0fe, 0x191f48, 0xa5f2ff),
                "Belfry" => new Palette(0x926dae, 0x644676, 0x362749, 0xcfbae7, 0x201832, 0xffdd9f),
                "Ember" => new Palette(0xffad8b, 0xb67372, 0x845963, 0xffae77, 0x533448, 0xffce91),
                "Dusk" => new Palette(0xc8a3de, 0x8179ae, 0x504f86, 0xc2b0d7, 0x313257, 0xffcdab),
                "Moon" => new Palette(0x6682b7, 0x445f8f, 0x2d4667, 0x96bbd2, 0x17273e, 0xb0eaff),
                "Storm" => new Palette(0x7197a4, 0x4c828a, 0x355c67, 0xa4c4be, 0x1e3842, 0xd1f4eb),
                "Frost" => new Palette(0xb4daff, 0xa0bddd, 0x6486b1, 0xe3faff, 0x345077, 0xe5ffff),
                _ => new Palette(0xe1f6ff, 0x8fc5c6, 0x68a796, 0xe9ffc9, 0x23624f, 0xffefb0)
            };
        }

        private static Color Rgb(int hex) =>
            new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        public static Color Alpha(Color c, float a)
        {
            c.a = Clamp01(a);
            return c;
        }

        private void Tile(Texture2D tile, float speed, float height, float top, Color tint) =>
            _view.Layers.DrawTile(tile, _travel * speed, height, top, tint);

        public void Back(StageEffects fx, float floor, float beat, float emphasis)
        {
            var w = _view.Width;
            var h = _view.Height;
            _travel = fx.Travel * Manager.StageTravel.UnitsPerBeat;
            _fx = fx;
            if (_fx.PreviousPalette == _fx.Palette) _fx.PaletteWeight = 1;
            _colors = new Palette(Palette.Get(fx.PreviousPalette), Palette.Get(fx.Palette), fx.PaletteWeight);
            _view.Saturation = Clamp(fx.Saturation, 0, 1.8f);
            _view.Fill(-w, -h, 3 * w, 3 * h, _colors.Sky);
            var level = _manager.currentLevel;
            var layers = _view.Layers;
            var landscape = !layers.Enabled || !level.hideLandscape;
            layers.Draw(LayerSlot.Sky);
            if (level.landmark != Landmark.Classic)
            {
                Roadside(level, floor, emphasis, _manager.Background, _manager.Ground, beat);
                Weather(fx, beat, floor);
                _view.Saturation = 1;
                return;
            }
            if (landscape)
            {
                var skyWidth = Max(2.45f * h, w);
                if (_manager.Background)
                    Tile(_manager.Background.texture, .042f, skyWidth / 2, -.155f * h, Alpha(_colors.Sky, .44f));
                _view.Draw(_fade, w / 2, h * .32f, w * 3, h * 1.05f, Alpha(_colors.Wood, .8f));
                _view.Draw(_fade, w / 2, floor - h * .275f, w * 3, -h * .65f, Alpha(_colors.Sun, .58f));
                if (!layers.Enabled || !level.hideSun)
                {
                    var sunX = w * .63f - 21 * Sin(fx.Travel * .036f);
                    var sunY = floor - h * .52f;
                    _view.Light(sunX, sunY, h * .96f, h * .96f, Alpha(_colors.Sun, .36f));
                    _view.Dot(sunX, sunY, h * .15f, h * .15f, Alpha(_colors.Sun, .89f));
                }
            }
            layers.Draw(LayerSlot.Horizon);
            if (landscape) Tile(_ridge, .14f, h * .41f, floor - h * .397f, _colors.Ridge);
            layers.Draw(LayerSlot.Distance);
            if (landscape)
            {
                var time = _manager.Mix.ReduceMotion ? 0 : beat;
                Scenery(_fx.PreviousPalette, 1 - _fx.PaletteWeight, floor, time);
                Scenery(_fx.Palette, _fx.PaletteWeight, floor, time);
            }
            if (!layers.Enabled || !level.hideTerrain)
            {
                _view.Fill(-w, floor, 3 * w, h, _colors.Leaves);
                Terrain(_fx.PreviousPalette, 1 - _fx.PaletteWeight, floor, false);
                Terrain(_fx.Palette, _fx.PaletteWeight, floor, false);
            }
            layers.Draw(LayerSlot.Floor);
            if (emphasis > 0) _view.Fill(-w, -h, 3 * w, 3 * h, new Color(.035f, .06f, .12f, emphasis));
            Weather(fx, beat, floor);
            _view.Saturation = 1;
        }

        private static readonly string[] Places =
        {
            null, "Journey/Village", "Journey/Mill", "Journey/Orchard", "Journey/Grove", "Journey/Jetty",
            "Journey/Viaduct", "Journey/Mine", "Journey/Pass", "Journey/Gate", "Journey/Cloister",
            "Journey/Gallery", "Journey/Throne",
            "Journey/Outpost", "Journey/Workshop", "Journey/Beacon", "Journey/Drawbridge"
        };

        internal static string PlaceKey(Landmark place) => Places[(int)place];

        internal static bool Indoors(Landmark place) => place is Landmark.Mine or Landmark.Gallery or Landmark.Throne;

        internal static string WallKey(Landmark place) =>
            place == Landmark.Mine ? "Journey/MineWall" : "Journey/CastleWall";

        internal static Landmark Flank(Landmark place) => place switch
        {
            Landmark.Village or Landmark.Mill or Landmark.Orchard or Landmark.Grove => Landmark.Grove,
            Landmark.Jetty or Landmark.Viaduct => Landmark.Pass,
            Landmark.Pass or Landmark.Gate => Landmark.Viaduct,
            Landmark.Outpost => Landmark.Pass,
            Landmark.Workshop or Landmark.Beacon => Landmark.Outpost,
            _ => Landmark.Gate
        };

        internal static string GroundKey(Landmark place) => place switch
        {
            Landmark.Village => "Journey/Paving",
            Landmark.Orchard or Landmark.Outpost => "Journey/Trail",
            Landmark.Grove => "Journey/Roots",
            Landmark.Mill or Landmark.Jetty or Landmark.Workshop or Landmark.Drawbridge => "Journey/Timber",
            Landmark.Viaduct or Landmark.Cloister => "Journey/Moss",
            Landmark.Mine or Landmark.Pass or Landmark.Gate or Landmark.Beacon => "Journey/Slate",
            Landmark.Gallery or Landmark.Throne => "Journey/Royal",
            _ => null
        };

        // 선택 화면은 전투 세션 없이 같은 원화와 배치를 사용한다. 곡이나 화면비가 바뀔 때만 다시 그린다.
        internal void Preview(Manager.Level level, Sprite sky, Sprite ground, float horizon)
        {
            if (_view.Begin(Vector2.zero, Vector2.one, 0) && level.landmark != Landmark.Classic)
            {
                _colors = Palette.Get(level.theme);
                _view.Saturation = .83f;
                _view.Fill(0, 0, _view.Width, _view.Height, _colors.Sky);
                Roadside(level, _view.Height * horizon, 0, sky, ground);
            }
            _view.End();
        }

        private void Roadside(Manager.Level level, float floor, float emphasis, Sprite skyTexture, Sprite groundTexture, float beat = 0)
        {
            var place = level.landmark;
            var w = _view.Width;
            var h = _view.Height;
            var layers = _view.Layers;
            var landscape = !layers.Enabled || !level.hideLandscape;
            var interior = Indoors(place);
            var journey = _manager && level.movement != BattleMovement.Legacy;
            var chase = journey && level.Movement == BattleMovement.Pursuit && !_manager.Mix.ReduceMotion &&
                place is Landmark.Mine or Landmark.Pass;
            Texture2D Art(string key) => _manager ? _manager.Artwork[key] : BattleCanvas.Texture(key);
            if (landscape)
            {
                if (interior)
                {
                    Tile(Art(WallKey(place)), chase ? .23f : .048f, 1.05f * h, -.18f * h, Color.white);
                }
                else if (skyTexture)
                {
                    var sky = h * .97f;
                    Tile(skyTexture.texture, .029f, sky, floor - sky * .986f, _colors.Sky);
                }
                if ((!layers.Enabled || !level.hideSun) && !interior)
                    _view.Light(w * .68f, h * .21f, h * .76f, h * .69f, Alpha(_colors.Sun, .2f));
            }
            layers.Draw(LayerSlot.Horizon);
            if (landscape && (place is Landmark.Gate or Landmark.Cloister or Landmark.Pass or Landmark.Drawbridge or Landmark.Beacon))
                Tile(_stars, .014f, h * .52f, 0, Alpha(Color.white, .39f));
            layers.Draw(LayerSlot.Distance);
            if (landscape)
            {
                // 마을과 성을 한 화면에 여러 번 찍지 않는다. 저 멀리 있는 목적지보다 양옆의 숲이 빨리 지나간다.
                var center = .5f * w + 73 * Cos(_travel * .00016f);
                var height = Min(.48f * h, w * .234f);
                if (journey && level.Movement == BattleMovement.Advance) center -= .17f * _travel;
                if (!interior && !chase)
                {
                    var bank = place is Landmark.Jetty or Landmark.Mill or Landmark.Drawbridge;
                    if (bank)
                    {
                        _view.Fill(-w, floor - 19, 3 * w, 32, Rgb(0x6b9fb3));
                        Tile(_shimmer, .29f, 27, floor - 21, Alpha(_colors.Sun, .54f));
                    }
                    var trees = Art(PlaceKey(Flank(place)));
                    var span = height * 1.52f;
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var x = center + side * .48f * w - 48 * Sin(_travel * .0007f);
                        _view.Prop(trees, x, floor + 12, side * span, height * .58f,
                            Alpha(_colors.Sky, .67f), grounded: true);
                    }
                }
                var image = Art(PlaceKey(place));
                var tint = Color.Lerp(Color.white, _colors.Sky, interior ? .12f : .34f);
                var shade = Alpha(tint, interior ? .91f : .89f);
                var bottom = floor + 12;
                var original = journey && image && layers.SameLayout(image);
                if (chase)
                    ChaseScenery(place, image, floor, height, shade);
                else if (original && place == Landmark.Throne && _fx.Collapse > 0)
                    FallOfThrone(image, center, bottom, _view.Fit(image, .86f * w, height), shade);
                else
                    _view.Prop(image, center, bottom, .86f * w, height, shade, grounded: true);
                if (original && place == Landmark.Gate && _fx.GateBolts > 0)
                    GateLocks(center, bottom, _view.Fit(image, .86f * w, height));
                if (original && !_manager.Mix.ReduceMotion && _manager.Mix.Enabled(CueTrack.Effects))
                    SceneryMotion(place, beat, center, bottom, _view.Fit(image, .86f * w, height));
                // 밝은 야외는 엷은 안개로, 실내는 그림자로 바닥과 잇는다.
                _view.Draw(_fade, w / 2, floor - .07f * h, 2 * w, -.36f * h,
                    Alpha(interior ? _colors.Leaves : _colors.Sky, interior ? .41f : .26f));
            }
            if (!layers.Enabled || !level.hideTerrain)
            {
                _view.Fill(-w, floor, 3 * w, h, _colors.Leaves);
                var ground = GroundKey(place);
                if (journey && place is (Landmark.Viaduct or Landmark.Mill or Landmark.Jetty or Landmark.Drawbridge))
                    WaterCrossing(place, Art(ground), floor, beat);
                else if (ground != null)
                {
                    // 카메라가 위로 움직여도 아래 끝까지 덮는다. 가로로 부족한 부분만 반복한다.
                    Tile(Art(ground), 1, Max(154, h * .34f + 5), floor - 1, Color.Lerp(Color.white, _colors.Ground, .32f));
                }
                else if (groundTexture)
                {
                    Tile(groundTexture.texture, 1, 360, floor - 28, Color.Lerp(Color.white, _colors.Ground, .38f));
                }
            }
            layers.Draw(LayerSlot.Floor);
            if (emphasis > .05f) _view.Fill(-w, -h, 3 * w, 3 * h, new Color(.035f, .06f, .12f, emphasis * .69f));
        }

        private void WaterCrossing(Landmark place, Texture2D ground, float floor, float beat)
        {
            var w = _view.Width;
            var h = _view.Height;
            var river = _manager.Artwork["Journey/River"];
            var pier = _manager.Artwork["Journey/Pier"];
            var tide = _manager.Mix.ReduceMotion ? 0 : beat;
            var flow = Sin(tide * PI * .5f);
            var water = Color.Lerp(Rgb(0x28657c), _colors.Sky, .31f);
            _view.Fill(-w, floor - 1, 3 * w, h, water);
            _view.Fill(-w, floor + 158, 3 * w, h, Rgb(0x082f47));
            _view.Layers.DrawTile(_shimmer, .2f * _travel + 7 * tide, 36, floor, Alpha(_colors.Sun, .47f));
            var stone = place == Landmark.Viaduct;
            var tint = Color.Lerp(Color.white, _colors.Ground, .24f);
            var gap = _fx.BridgeHinge > 0;
            var thickness = stone ? 64f : gap ? 43f : 49f;
            var bank = _fx.BridgeHinge;
            var far = bank - BridgeSpan;
            var interval = stone ? 277f : 343f;
            var size = Clamp(h * .285f, 143, 212);
            // 교각과 상판은 같은 세계 좌표를 쓴다. 물결의 움직임만 여기에 더한다.
            void Support(float x, int side)
            {
                _view.Prop(pier, x, floor + size + 12, side * size * 2, size,
                    Color.Lerp(water, tint, .75f), grounded: true);
            }
            if (gap)
            {
                Support(far - size * .63f, 1);
                Support(bank + size * .63f, -1);
            }
            else
            {
                var start = FloorToInt((_travel - .18f * w) / interval);
                for (var i = start; i <= start + CeilToInt(1.4f * w / interval) + 1; ++i)
                    Support(.18f * w + i * interval - _travel, (i & 1) == 0 ? 1 : -1);
            }

            // 물결 원화에는 양쪽 끝이 있다. 화면 밖까지 한 장을 펼쳐서 판자 밑에 수직 이음매가 생기지 않게 한다.
            var aspect = _view.Layers.Aspect(river);
            var width = Max(1.43f * w, .36f * h * aspect);
            // 원화에서 흰 파도가 시작되는 높이는 위에서 약 17%다. 긴 화면에서도 수면은 교각 중간에 둔다.
            var crest = floor + (place == Landmark.Jetty ? 54 : stone ? 82 : 72) - .17f * width / aspect;
            var swell = Sin(tide * .79f) * 16 + 5 * flow;
            _view.Draw(river, w * .5f + swell, crest + width / aspect * .5f + 3 * flow,
                width, width / aspect, Color.Lerp(water, Color.white, .73f));
            if (!gap)
            {
                Tile(ground, 1, thickness, floor - 1, tint);
                return;
            }

            // 들어 올린 상판 아래에는 고정 바닥을 그리지 않는다. 양쪽 둑이 다리의 양 끝에 정확히 맞닿는다.
            var span = w * 1.55f;
            var repeats = new Vector2(span / (thickness * _view.Layers.Aspect(ground)), 0);
            _view.Draw(ground, far - span * .5f, floor - 1 + thickness * .5f, span, thickness, tint, tiles: repeats);
            _view.Draw(ground, bank + span * .5f, floor - 1 + thickness * .5f, span, thickness, tint, tiles: repeats);
        }

        private void ChaseScenery(Landmark place, Texture2D image, float floor, float height, Color tint)
        {
            var w = _view.Width;
            var h = _view.Height;
            var length = _fx.RouteLength * StageTravel.UnitsPerBeat;
            if (place == Landmark.Mine)
            {
                // 갱도 입구를 지나친 뒤에는 안쪽 지지대와 등불만 이어진다. 출구는 마지막에 한 번 드러난다.
                var untilEnd = length - _travel;
                _view.Prop(image, .55f * w - .61f * _travel, floor + 12, .86f * w, height, tint, grounded: true);
                if (length > 4 * w)
                    _view.Prop(image, .58f * w + .61f * untilEnd, floor + 12, -.86f * w, height, tint, grounded: true);
                return;
            }

            // 고개 너머의 성은 한 곳에만 있다. 가까운 교각이 고개보다 빨리 지나간다.
            var route = Clamp01(_travel / Max(1, length));
            _view.Prop(image, Lerp(.75f, .39f, route) * w, floor + 12, w * 1.1f, height * 1.06f, tint, grounded: true);
            var bridge = _manager.Artwork[PlaceKey(Landmark.Viaduct)];
            var width = w * 1.29f;
            var crossing = Repeat(w * .14f - _travel * .32f + width * .5f, width) - width * .5f;
            for (var i = 0; i < 2; ++i)
                _view.Prop(bridge, crossing + i * width, floor + height * .12f, w * .56f, height * .65f,
                    Alpha(Color.Lerp(tint, _colors.Leaves, .25f), .84f), grounded: true);
            if (!_manager.Mix.Enabled(CueTrack.Effects)) return;
            for (var i = 0; i < 7; ++i)
            {
                var u = Repeat(_travel / (970 + i * 31) + i * .37f, 1);
                var x = (1.1f - 1.2f * u) * w;
                var y = h * (.23f + .041f * i) - u * 38;
                _view.Dot(x, y, 63 + 29 * (i % 4), 1.8f, Alpha(Color.white, .34f * Sin(PI * u)), 3);
            }
        }

        private void SceneryMotion(Landmark place, float beat, float center, float bottom, Vector2 size)
        {
            var x = center;
            var y = bottom;
            switch (place)
            {
                case Landmark.Village:
                    x -= size.x * .071f;
                    y -= size.y * .595f;
                    for (var i = 0; i < 6; ++i)
                    {
                        var t = Repeat(beat * .13f + i / 6f, 1);
                        _view.Dot(x + 37 * t + 5 * Sin(PI * 3 * t), y - 68 * t, 8 + 37 * t, 10 + 25 * t,
                            Alpha(Color.white, .28f * Sin(PI * t)));
                    }
                    break;
                case Landmark.Mill:
                    x += size.x * .29f;
                    y -= size.y * .096f;
                    for (var i = 0; i < 8; ++i)
                    {
                        var t = Repeat(beat * .86f + i * .38f, 1);
                        _view.Dot(x + size.x * .13f * t, y - (42 + 17 * (i % 4)) * t * (1 - t), 3, 5,
                            Alpha(Color.white, .61f * Sin(PI * t)), 30 - 60 * t);
                    }
                    break;
                case Landmark.Orchard:
                case Landmark.Grove:
                case Landmark.Cloister:
                    var moon = place == Landmark.Cloister;
                    for (var i = 0; i < 9; ++i)
                    {
                        var t = Repeat(beat * (.102f + .008f * (i % 3)) + .43f * i, 1);
                        var drift = t * 54 + 31 * Sin(t * 8 + i);
                        var px = x + (i - 4.7f) * size.x * .112f + drift;
                        var py = y - (.18f + (moon ? t : 1 - t) * .62f) * size.y;
                        var a = .61f * Sin(PI * t);
                        if (moon)
                        {
                            _view.Light(px, py, 19, 19, Alpha(_colors.Sun, a));
                            _view.Dot(px, py, 3, 3, Alpha(Color.white, a));
                        }
                        else
                        {
                            var tone = i % 3 == 0 ? Rgb(0xe0af43) : Rgb(0x829536);
                            _view.Dot(px, py, 10, 2 + 4 * Abs(Sin(10 * t)), Alpha(tone, a), 80 * Cos(t * 9 + i));
                        }
                    }
                    break;
                case Landmark.Beacon:
                    y -= size.y * .941f;
                    for (var i = 0; i < 8; ++i)
                    {
                        var t = Repeat(beat * .49f + i * .38f, 1);
                        _view.Dot(x + (i - 3.5f) * size.x * .015f + t * 31, y - t * (46 + 8 * (i % 4)),
                            4 - t * 2, 5, Alpha(Rgb(0xffcb6c), (1 - t) * .82f));
                    }
                    break;
            }
        }

        private void GateLocks(float center, float bottom, Vector2 size)
        {
            // 빗장은 원화 속 문 위에 맞춘다. 자물쇠가 많은 편집 맵도 문 높이 안에 담는다.
            var count = Min(6, _fx.GateBolts);
            var released = _fx.GateOpened * count / _fx.GateBolts;
            var half = size.x * .071f;
            var width = Min(8, size.y * .23f / count);
            for (var i = 0; i < count; ++i)
            {
                var t = Clamp01(released - i);
                if (t >= 1) continue;
                var left = i % 2 == 0;
                var y = bottom - size.y * (.083f + (i + .5f) * .27f / count);
                var x = center + size.x * .012f;
                if (!_manager.Mix.ReduceMotion)
                {
                    x += (left ? -1 : 1) * half * 1.9f * t;
                    y += t * t * 32;
                }
                var a = new Vector2(x - half, y);
                var b = new Vector2(x + half, y);
                _view.Line(a, b, width + 3, Alpha(Rgb(0x291f29), 1 - t));
                _view.Line(a, b, width, Alpha(Rgb(0x945439), 1 - t));
                _view.Line(a - Vector2.up * width * .32f, b - Vector2.up * width * .32f,
                    1.8f, Alpha(Rgb(0xe6ad6d), 1 - t));
                _view.Dot(x + (left ? -1 : 1) * half * .75f, y, width, width, Alpha(Rgb(0xffdb84), 1 - t));
            }
        }

        private void FallOfThrone(Texture2D image, float center, float bottom, Vector2 size, Color shade)
        {
            // 폭이 서로 다른 세 조각도 원화와 같은 비율을 유지한다. 회전축은 각 기둥의 밑동이다.
            var cracks = _fx.Collapse;
            var still = _manager.Mix.ReduceMotion;
            Part(0, .32f, -1, Clamp01(cracks / .69f));
            Part(.68f, .32f, 1, InverseLerp(.2f, .86f, cracks));
            Part(.32f, .36f, 0, InverseLerp(.56f, 1, cracks));

            void Part(float start, float span, int side, float t)
            {
                var shift = SmoothStep(0, 1, t);
                var angle = side * (still ? 6 : 38) * shift;
                var root = center + (start + .5f * span - .5f) * size.x;
                var drop = (side == 0 ? .51f : .24f) * shift;
                var x = root + Sin(angle * Deg2Rad) * size.y * .5f;
                var y = bottom + size.y * (drop - .5f * Cos(angle * Deg2Rad));
                _view.Draw(image, x, y, size.x * span, size.y, shade, angle, frame: new Vector4(start, 0, span, 1));
                var dust = _fx.Rubble;
                if (still || t is <= 0 or >= 1 || dust is <= 0 or >= 1 || !_manager.Mix.Enabled(CueTrack.Effects)) return;
                for (var j = 0; j < 8; ++j)
                {
                    var local = Repeat(dust + j * .37f, 1);
                    var stone = root + (j - 3.5f) * size.x * .047f + side * local * 74;
                    var h = size.y * (1 - local) * (.55f + .08f * (j % 4));
                    var a = Sin(PI * dust) * Sin(PI * local);
                    _view.Dot(stone, bottom - h, 6 + j, 7, Alpha(Rgb(0x3a3040), .86f * a), 180 * local);
                    _view.Dot(stone, bottom - 23 - 15 * local, 85 * local, 38 * local, Alpha(_colors.Sun, a * .35f));
                }
            }
        }

        public void Front(float floor)
        {
            if (_view.Layers.Enabled && _manager.currentLevel.hideTerrain) return;
            if (_manager.currentLevel.landmark != Landmark.Classic) return;
            _view.Saturation = Clamp(_fx.Saturation, 0, 1.8f);
            Terrain(_fx.PreviousPalette, 1 - _fx.PaletteWeight, floor, true);
            Terrain(_fx.Palette, _fx.PaletteWeight, floor, true);
            _view.Saturation = 1;
        }

        private void Scenery(string theme, float weight, float floor, float time)
        {
            if (weight < .005f) return;
            var h = _view.Height;
            var w = _view.Width;
            var white = Alpha(Color.white, weight);
            var horizon = floor - h * .16f;
            if (theme is "Lake" or "Belfry" or "Moon")
                Tile(_stars, .021f, h * .65f, 0, Alpha(_colors.Sun, weight * .76f));
            if (theme == "Lake")
            {
                Tile(_woods, .24f, h * .112f, horizon - h * .11f, Alpha(_colors.Wood, weight));
                _view.Fill(-w, horizon, 3 * w, h * .18f, Alpha(_colors.Ridge, weight));
                Tile(_woods, .24f, -h * .097f, horizon + h * .095f, Alpha(_colors.Wood, .52f * weight));
                if (!_view.Layers.Enabled || !_manager.currentLevel.hideSun)
                {
                    var x = w * .63f - 21 * Sin(_travel * (.036f / 88));
                    _view.Light(x, horizon, 216, 174, Alpha(_colors.Sun, .42f * weight));
                    for (var i = 0; i < 11; i++)
                    {
                        var shift = Sin(i * 17 + time * 2.3f);
                        _view.Dot(x + shift * (4 + i * 1.3f), horizon + i * h * .014f,
                            69 - i * 4 + 9 * shift, 2.6f, Alpha(_colors.Sun, (.7f - .047f * i) * weight));
                    }
                }
                Tile(_shimmer, .44f, h * .16f, horizon, Alpha(_colors.Sun, weight));
            }
            else if (theme == "Fair")
            {
                for (var x = w * .34f - Repeat(_travel * .18f, 850); x < w + 248; x += 850)
                {
                    var center = new Vector2(x, floor - h * .319f);
                    var steel = Alpha(_colors.Wood, weight * .77f);
                    _view.Line(center, new Vector2(x - 63, floor), 10, steel);
                    _view.Line(center, new Vector2(x + 63, floor), 10, steel);
                    _view.Prop(_wheel, center.x, center.y, h * .42f, h * .42f, steel, time * 3);
                }
                Tile(_carnival, .305f, h * .338f, floor - h * .326f, white);
                Tile(_flags, .46f, Min(h * .163f, 97), -4, white);
            }
            else if (theme == "Foundry")
            {
                Tile(_furnace, .23f, h * .47f, floor - h * .44f, white);
                for (var x = w * .59f - Repeat(_travel * .33f, 640); x < w + 235; x += 640)
                {
                    var iron = Alpha(_colors.Wood, weight);
                    _view.Prop(_gear, x, floor - 85, 168, 168, iron, time * -10);
                    _view.Prop(_gear, x + 137, floor - 83, 134, 134, iron, time * 12.5f + 9);
                }
                Tile(_bridge, .55f, 72, floor - 64, white);
            }
            else if (theme == "Belfry")
            {
                Tile(_turrets, .22f, h * .51f, floor - h * .5f, white);
                for (var x = w * .4f - Repeat(_travel * .29f, 800); x < w + 115; x += 800)
                {
                    var r = Min(73, h * .137f);
                    var y = floor - h * .32f;
                    var ink = Alpha(_colors.Wood, weight);
                    _view.Fill(x - r, y, 2 * r, floor - y, ink);
                    _view.Fill(x - r * .79f, y, 1.58f * r, floor - y, Alpha(_colors.Leaves, weight));
                    _view.Prop(_clock, x, y, r * 2.27f, r * 2.27f, white);
                    var angle = (Floor(time) + SmoothStep(0, 1, Repeat(time, 1) * 4)) * PI / 6;
                    var center = new Vector2(x, y);
                    _view.Line(center, center + new Vector2(Sin(angle), -Cos(angle)) * (r * .79f), 4, ink);
                    angle = angle / 12 - 1.1f;
                    _view.Line(center, center + new Vector2(Sin(angle), -Cos(angle)) * (r * .55f), 6, ink);
                    _view.Dot(x, y, 9, 9, Alpha(_colors.Sun, weight));
                }
                Tile(_bridge, .54f, 60, floor - 56, Alpha(_colors.Sky, weight));
            }
            else
            {
                Tile(_woods, .32f, h * .24f, floor - h * .22f, Alpha(_colors.Wood, weight));
            }
            if (theme is not ("Foundry" or "Belfry"))
                Tile(_leaves, .58f, theme == "Lake" ? 29 : 46, floor - (theme == "Lake" ? 26 : 39),
                    Alpha(Color.Lerp(_colors.Wood, _colors.Leaves, .52f), weight));
        }

        private void Terrain(string theme, float weight, float floor, bool foreground)
        {
            if (weight < .005f) return;
            var h = _view.Height;
            var w = _view.Width;
            var stone = theme is "Belfry" or "Foundry";
            if (foreground)
            {
                if (stone)
                {
                    Tile(_bridge, 1.38f, 105, floor + 62, Alpha(_colors.Ground, weight));
                    _view.Fill(-w, floor + 96, 3 * w, h, Alpha(_colors.Leaves, weight));
                    for (var x = -Repeat(_travel * 1.82f, 510); x < w + 80; x += 510)
                        _view.Prop(_gear, x, floor + 158, 162, 162, Alpha(Color.Lerp(_colors.Leaves, Color.black, .3f), weight), _travel * .13f);
                }
                else
                {
                    Tile(_leaves, 1.57f, 100, floor + 17, Alpha(_colors.Leaves, weight));
                    _view.Fill(-w, floor + 106, 3 * w, h, Alpha(_colors.Leaves, weight));
                    if (theme == "Fair") Tile(_flowers, 1.57f, 84, floor + 47, Alpha(Color.white, weight));
                    Tile(_leaves, 2.05f, 83, floor + 58, Alpha(Color.Lerp(_colors.Leaves, Color.black, .33f), weight));
                }
                return;
            }

            if (stone)
            {
                Tile(_road, 1, 116, floor - 4, Alpha(_colors.Ground, weight));
                return;
            }
            if (_manager.Ground) Tile(_manager.Ground.texture, 1, 360, floor - 28, Alpha(_colors.Ground, weight));
            var tint = theme == "Meadow" ? .24f : .63f;
            _view.Fill(-w, floor + 3, 3 * w, h, Alpha(_colors.Wood, weight * tint));
            _view.Draw(_fade, w / 2, floor + 60, w * 3, -115, Alpha(_colors.Leaves, weight * .87f));
            for (var i = 0; i < 19; i++)
            {
                var x = Repeat(i * 113 - _travel, w + 195) - 97;
                var y = floor + 9 + Sin(i * 3.36f) * 7;
                _view.Dot(x, y, 7 + i % 6 * 3, 2, Alpha(_colors.Sun, .31f * weight));
            }
        }
    }
}
