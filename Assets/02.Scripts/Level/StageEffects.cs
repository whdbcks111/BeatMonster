using _02.Scripts.Manager;
using UnityEngine;

namespace _02.Scripts.Level
{
    // 편집기에만 적용되는 프리뷰 설정. 레벨의 필수 입력과 시간 변환은 끌 수 없다.
    public sealed class PreviewMix
    {
        public int Muted;
        public int Solo = -1;
        public bool ReduceMotion;
        public bool HideFlashes;
        public bool ShowPaths;
        public bool DimNotes;
        public bool Monochrome;
        public bool BypassFilters, BypassLayers;
        public bool RhythmOnly;
        public string CompareSprite;
        public bool Enabled(CueTrack track) => track == CueTrack.Progress || !RhythmOnly &&
            ((Solo < 0 || Solo == (int)track) && (Muted & (1 << (int)track)) == 0);
    }

    public struct StageEffects
    {
        public float Zoom, PanX, PanY, Shake, Flash, Saturation, Bloom, Pose, Cue, Travel, Stride;
        public float WeatherAmount, PaletteWeight;
        internal float GateOpened, Collapse, Rubble, RouteLength, BridgeHinge;
        internal int GateBolts;
        internal LevelEvent WeatherCue, PreviousWeather;
        public LevelEvent Animation;
        public float PreviousAmount { get; private set; }
        public float DustAmount { get; private set; }
        public ScreenLook Look;
        public bool Dust, GuardCue;
        public string Weather, PreviousPalette, Palette;

        // 0박부터 있는 날씨는 이미 자리 잡은 상태다. 중간에 바뀌면 직전 날씨와 부드럽게 교대한다.
        private void BlendWeather(BeatClock clock, float beat)
        {
            static float Amount(LevelEvent cue, BeatClock clock, float beat)
            {
                var amount = Mathf.Clamp(cue.value, 0, 1.8f);
                if (cue.durationBeats <= 0) return amount;
                var fade = Mathf.Clamp(clock.Duration(cue.TriggerBeat, cue.EndBeat) * .35f, .001f, .75f);
                return amount * Mathf.SmoothStep(0, 1, clock.Duration(beat, cue.EndBeat) / fade);
            }

            var entry = WeatherCue.durationBeats > 0
                ? Mathf.Clamp(clock.Duration(WeatherCue.TriggerBeat, WeatherCue.EndBeat) * .35f, .001f, .85f)
                : .85f;
            var weight = WeatherCue.TriggerBeat <= 0 ? 1 :
                Mathf.SmoothStep(0, 1, clock.Duration(WeatherCue.TriggerBeat, beat) / entry);
            WeatherAmount = Amount(WeatherCue, clock, beat) * weight;
            if (weight >= 1 || PreviousWeather == null) return;
            PreviousAmount = Amount(PreviousWeather, clock, beat) * (1 - weight);
            if (PreviousWeather.preset == Weather && PreviousWeather.seed == WeatherCue.seed &&
                PreviousWeather.secondary == WeatherCue.secondary)
            {
                WeatherAmount += PreviousAmount;
                PreviousAmount = 0;
            }
        }

        public static float Progress(LevelEvent e, float beat)
        {
            if (beat < e.TriggerBeat) return 0;
            if (e.durationBeats <= 0 && e.kind is CueKind.LayerMotion or CueKind.PostProcess) return 1;
            var t = e.durationBeats <= 0 ? 1 : Mathf.Clamp01((beat - e.TriggerBeat) / e.durationBeats);
            return e.Interpolate(t);
        }

        public static StageEffects Evaluate(BeatChart chart, float beat, PreviewMix mix, float lastSeek = float.NegativeInfinity,
            BattleSession session = null)
        {
            var scene = new StageEffects
            {
                Look = ScreenLook.Neutral, Saturation = 1, Bloom = 1, Palette = chart.Level.theme,
                PreviousPalette = chart.Level.theme, PaletteWeight = 1
            };
            const float dustFade = .45f;
            var dustFrom = 0f;
            var dustStart = 0f;
            foreach (var e in chart.SceneCues)
            {
                if (e.TriggerBeat > beat) break;
                if (!mix.Enabled(e.Track)) continue;
                var start = e.TriggerBeat;
                if (e.condition != CueCondition.Beat &&
                    (session == null || session.EvaluateCue(e, out start) != CueResult.Ready || start > beat)) continue;
                if (e.playDustParticle.HasValue && mix.Enabled(CueTrack.Effects))
                {
                    dustFrom = dustStart > 0 ? Mathf.SmoothStep(dustFrom, scene.DustAmount,
                        chart.Clock.Duration(dustStart, start) / dustFade) : scene.DustAmount;
                    dustStart = start;
                    scene.Dust = e.playDustParticle.Value;
                    scene.DustAmount = !scene.Dust ? 0 : e.kind == CueKind.State ? Mathf.Clamp(e.value, 0, 1.8f) : 1;
                }
                var t = Progress(e, beat);
                var elapsed = beat - start;
                var active = elapsed < Mathf.Max(.25f, e.durationBeats);
                switch (e.kind)
                {
                    case CueKind.PostProcess when !mix.BypassFilters:
                        scene.Look.Apply(e, t, mix);
                        break;
                    case CueKind.CameraZoom:
                        scene.Zoom = Mathf.Lerp(scene.Zoom, e.value, t);
                        break;
                    case CueKind.CameraPan:
                        scene.PanX = Mathf.Lerp(scene.PanX, e.value, t);
                        scene.PanY = Mathf.Lerp(scene.PanY, e.secondary, t);
                        break;
                    case CueKind.Shake when active && start >= lastSeek:
                        scene.Shake += e.value * (1 - elapsed / Mathf.Max(.25f, e.durationBeats));
                        break;
                    case CueKind.Flash when active && start >= lastSeek:
                        scene.Flash += e.value * (1 - elapsed / Mathf.Max(.25f, e.durationBeats));
                        break;
                    case CueKind.Palette:
                        scene.PreviousPalette = scene.Palette;
                        scene.Palette = e.preset;
                        scene.PaletteWeight = t;
                        break;
                    case CueKind.Saturation:
                        scene.Saturation = Mathf.Lerp(scene.Saturation, e.value, t);
                        break;
                    case CueKind.Bloom:
                        scene.Bloom = Mathf.Lerp(scene.Bloom, e.value, t);
                        break;
                    case CueKind.Weather:
                        scene.PreviousWeather = scene.WeatherCue;
                        scene.WeatherCue = e;
                        scene.Weather = e.preset;
                        break;
                    case CueKind.BossCue when elapsed < (e.durationBeats > 0 ? e.durationBeats : .72f):
                        scene.Cue = Mathf.Sin(elapsed * Mathf.PI / (e.durationBeats > 0 ? e.durationBeats : .72f));
                        scene.GuardCue = e.preset == "Defend";
                        break;
                    case CueKind.BossAnimation when beat < e.EndBeat:
                        scene.Animation = e;
                        break;
                    case CueKind.BossPose when active:
                        scene.Pose = e.value * t;
                        break;
                }
            }
            if (dustStart > 0)
                scene.DustAmount = Mathf.SmoothStep(dustFrom, scene.DustAmount, chart.Clock.Duration(dustStart, beat) / dustFade);
            if (scene.WeatherCue != null) scene.BlendWeather(chart.Clock, beat);
            var speedTrack = mix.Enabled(CueTrack.Background);
            scene.Travel = chart.Travel.Sample(beat, session?.ClearedHolds, speedTrack, out scene.Stride);
            scene.RouteLength = chart.Travel.Finish(speedTrack);
            scene.Zoom = Mathf.Clamp(scene.Zoom, -.1f, .3f);
            scene.PanX = Mathf.Clamp(scene.PanX, -.16f, .16f);
            scene.PanY = Mathf.Clamp(scene.PanY, -.1f, .1f);
            scene.Shake = Mathf.Clamp(scene.Shake, 0, 12);
            scene.Flash = mix.HideFlashes ? 0 : Mathf.Clamp(scene.Flash, 0, .35f);
            if (mix.ReduceMotion)
            {
                scene.Shake = scene.PanX = scene.PanY = scene.Zoom = scene.Travel = 0;
                scene.Stride = -1;
            }
            return scene;
        }
    }
}
