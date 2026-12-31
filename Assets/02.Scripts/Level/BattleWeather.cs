using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleLandscape
    {
        // 위치는 곡 시간과 이동 거리에서 바로 구한다. 편집기에서 거꾸로 찾아가도 입자를 다시 쌓을 필요가 없다.
        private void Weather(StageEffects fx, float beat, float floor)
        {
            if (!_manager.Mix.Enabled(CueTrack.Effects)) return;
            var still = _manager.Mix.ReduceMotion;
            var seconds = still ? 0 : _manager.Chart.Clock.SecondsAt(beat);
            var opacity = still ? .46f : 1;
            if (fx.PreviousAmount > 0) Sky(fx.PreviousWeather, fx.PreviousAmount, seconds, floor, opacity);
            if (fx.WeatherAmount > 0) Sky(fx.WeatherCue, fx.WeatherAmount, seconds, floor, opacity);
            if (fx.DustAmount > 0)
            {
                var shared = Clamp01(fx.WeatherAmount + fx.PreviousAmount);
                Drift(null, fx.DustAmount, seconds, floor, opacity * (1 - .43f * shared));
            }
        }

        private void Sky(LevelEvent cue, float amount, float time, float floor, float opacity)
        {
            switch (cue.preset)
            {
                case "Mist": Fog(cue, amount, time, floor, opacity); break;
                case "Rain": Rain(cue, amount, time, floor, opacity); break;
                default: Drift(cue, amount, time, floor, opacity); break;
            }
        }

        private static float Scatter(int seed, int index)
        {
            unchecked
            {
                var v = (uint)(seed * 7919 + index + 31);
                v = (v ^ (v >> 16)) * 0x7feb352du;
                v = (v ^ (v >> 15)) * 0x846ca68bu;
                return (v ^ (v >> 16)) * (1f / 4294967296f);
            }
        }

        // 0~1 사이에서 한 주기를 보내고 양쪽 가장자리에서 사라진다.
        private static float Life(float t) => SmoothStep(0, 1, t * 8) * SmoothStep(0, 1, (1 - t) * 4);
        private static float Wind(LevelEvent cue) => Clamp(cue?.secondary ?? 0, -1, 1);

        private void Fog(LevelEvent cue, float amount, float time, float floor, float opacity)
        {
            var mist = Color.Lerp(_colors.Sky, Color.white, .66f);
            var water = _manager.currentLevel.landmark is Landmark.Jetty or Landmark.Mill;
            var strength = 2.15f * amount / (1.7f + amount) * opacity;
            var w = _view.Width;
            for (var i = 0; i < 12; i++)
            {
                var d = (i + .5f) / 12;
                var a = Scatter(cue.seed, i);
                var b = Scatter(cue.seed, i + 97);
                var span = (water ? .56f : .43f) * w * (.76f + .68f * b);
                var drift = (Wind(cue) * 46 - 9 - 7 * a) * time - _travel * (.045f + .26f * d * d);
                var x = Repeat(a * (w + span) + drift, w + span) - .5f * span;
                var curl = Sin(time * (.29f + .18f * b) + i * 1.6f);
                var y = floor * (.66f + .33f * d) + curl * 6;
                var h = (32 + 55 * a) * (water ? .78f : 1);
                var alpha = strength * (.16f + .19f * d) * (1 + .22f * curl);
                var tilt = .021f * curl;
                _view.Weather.Dab(x, y, span, h, tilt, Alpha(mist, alpha), 2);
                _view.Weather.Dab(x + .14f * span, y + 9 * curl, span * .61f, h * .34f,
                    -tilt, Alpha(mist, .68f * alpha), 2);
            }
        }

        private void Rain(LevelEvent cue, float amount, float time, float floor, float opacity)
        {
            var wind = Wind(cue);
            var pass = _manager.currentLevel.landmark == Landmark.Pass;
            var breeze = (pass ? -.31f : -.065f) + wind * .72f;
            var tint = Color.Lerp(_colors.Sky, Color.white, .72f);
            // 강도를 끝까지 올려도 입자 수가 계속 늘되, 화면을 덮지 않게 변화 폭을 줄인다.
            var expected = 160 * amount / (1.15f + amount);
            var width = _view.Width + 110;
            var surface = !_view.Layers.Enabled || !_manager.currentLevel.hideTerrain;
            var count = CeilToInt(expected);
            for (var i = 0; i < count; i++)
            {
                var d = Scatter(cue.seed, i);
                var a = Scatter(cue.seed, 101 + i);
                var b = Scatter(cue.seed, 222 + i);
                var height = floor + 14 + d * d * 63;
                var speed = 472 + 414 * d + 192 * a;
                var cycle = time * speed / height + b;
                var t = Repeat(cycle, 1);
                var land = surface && d > .48f;
                var fall = land ? Min(1, t / .82f) : t;
                // 낙하를 시작할 때 기울기를 정한다. 돌풍이 불어도 바닥에 닿은 물방울이 옆으로 밀리지 않는다.
                var onset = (Floor(cycle) - b) * height / speed;
                var side = breeze + .078f * Sin(onset * 1.8f) + .043f * Sin(onset * 3.1f) + (b - .5f) * .065f;
                var x = Repeat((a + Floor(cycle) * .382f) * width + side * height * fall -
                    _travel * (.07f + .48f * d), width) - 55;
                var y = height * fall - 14;
                var alpha = opacity * (.23f + .37f * d) * Clamp01(expected - i);
                if (t < .82f || !land)
                {
                    var length = speed * (.017f + .012f * d);
                    var visible = land ? Clamp01((1 - fall) * 28) : 1 - SmoothStep(0, 1, (fall - .86f) / .14f);
                    _view.Weather.Dab(x, y, length, 1.12f + d * .74f, Atan2(1, side),
                        Alpha(tint, alpha * visible), .53f);
                }
                else if (!_manager.Mix.ReduceMotion)
                {
                    // 바닥에 닿은 빗방울이 양옆으로 튄다.
                    var u = (t - .82f) / .18f;
                    var wet = Alpha(tint, (1 - u) * alpha);
                    _view.Weather.Dab(x, y, 2 + 15 * u, 1.8f, 0, wet, .65f);
                    var rise = 4 * u * (1 - u) * (2 + 5 * b);
                    for (var j = -1; j <= 1; j += 2)
                        _view.Weather.Dab(x + j * 8 * u, y - rise, 1.7f, 3 - u, .67f * j, wet, .5f);
                }
            }
        }

        private void Drift(LevelEvent cue, float amount, float time, float floor, float opacity)
        {
            var place = _manager.currentLevel.landmark;
            var dust = cue == null;
            var fire = cue?.preset == "Embers";
            var petals = cue?.preset == "Petal";
            var indoors = Indoors(place);
            var seed = cue?.seed ?? (173 + (int)place);
            var w = _view.Width + 128;
            var expected = (dust ? 60 : petals ? 82 : 122) * amount / (.88f + amount);
            var count = CeilToInt(expected);
            var wind = Wind(cue) * 122 - (indoors ? 1.5f : 11);
            var tint = fire ? Rgb(0xffa342) : dust ? Color.Lerp(_colors.Sun, Color.white, .34f) :
                petals ? Rgb(place == Landmark.Cloister ? 0xeac9fd : 0xff99ab) : Rgb(0xd5eaff);
            var off = (int)place * .83f;
            var gust = 21 * Sin(time * 1.27f + off) + 16 * Sin(time * .56f + off * .6f);
            for (var i = 0; i < count; i++)
            {
                var d = Scatter(seed, i);
                var a = Scatter(seed, i + 91);
                var b = Scatter(seed, i + 203);
                var c = Scatter(seed, i + 411);
                var phase = time * (1.2f + 1.6f * a) + 2 * PI * b;
                var rate = (dust ? .113f : fire ? .25f : petals ? .125f : .084f) * (.72f + .83f * b + .39f * d);
                var t = Repeat(c + time * rate, 1);
                var stream = wind * time * (.62f + .38f * a) + gust * (.4f + d);
                var sway = Sin(phase) * (dust ? 9 : petals ? 22 : 12);
                var x = Repeat(a * w + stream + sway - _travel * (.04f + (indoors ? .22f : .43f) * d * d), w) - 64;
                var y = floor * t + 6 * Sin(phase * .72f);
                if (fire) y = floor - 5 - t * floor * (.48f + .66f * a);
                if (dust) y = floor * (.18f + .76f * b) + 22 * Sin(phase * .54f) - 25 * t;
                var size = 1.6f + d * d * 4.8f;
                var alpha = opacity * Life(t) * Clamp01(expected - i) * (.56f + .39f * d);
                if (dust)
                {
                    var glint = .52f + .26f * Sin(phase * 1.37f);
                    _view.Weather.Dab(x, y, size, size * .72f, phase, Alpha(tint, alpha * glint), .92f);
                    if (d > .79f)
                        _view.Weather.Dab(x, y, size * 3.2f, size * 3.2f, 0, Alpha(tint, alpha * .16f), 2);
                }
                else if (petals)
                {
                    var fold = Sin(phase * 1.58f + off);
                    var color = Color.Lerp(tint, Color.white, .1f + .65f * Max(fold, 0));
                    _view.Weather.Dab(x, y, 5 + size * 1.35f, (1.6f + size * .95f) * (.31f + .69f * Abs(fold)),
                        phase * .81f + .55f * Sin(phase), Alpha(color, alpha), -1);
                }
                else if (fire)
                {
                    var flame = Color.Lerp(tint, Rgb(0xffeb94), .45f + .45f * Sin(phase * 3));
                    var bright = .83f + .16f * Cos(phase * 3);
                    _view.Weather.Dab(x, y, size * 3.5f, size * 4, 0, Alpha(tint, alpha * .29f), 2);
                    _view.Weather.Dab(x, y, size * .61f, size * 1.17f, Sin(phase) * .53f, Alpha(flame, alpha * bright), .52f);
                }
                else
                {
                    var snow = Color.Lerp(tint, Color.white, b);
                    _view.Weather.Dab(x, y, size * 1.14f, size, phase, Alpha(snow, alpha), d > .89f ? 1 : .51f);
                }
            }
        }

        public void Footfall(float heel, float floor)
        {
            var t = Repeat(_fx.Travel, 1);
            var wet = _fx.Weather == "Rain" && _fx.WeatherAmount > .01f;
            var tint = Color.Lerp(_colors.Ground, Color.white, wet ? .75f : .42f);
            var x = heel - 18 - 74 * t;
            for (var j = 0; j < 4; j++)
            {
                var u = Clamp01((t - .055f * j) * 1.25f);
                var lift = (wet ? 52 : 33) + 8 * j;
                var y = floor - u * (1 - u) * lift;
                var w = wet ? 3.5f : 9 + 21 * u;
                _view.Weather.Dab(x - j * 3 + u * (j - 1) * 14, y, w, wet ? 5 : w * .62f,
                    wet ? -.5f : -.15f, Alpha(tint, Life(u) * (wet ? .54f : .31f)), wet ? .55f : 2);
            }
        }
    }
}
