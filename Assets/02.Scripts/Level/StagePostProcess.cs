using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace _02.Scripts.Level
{
    // 색과 공간 효과는 전투 장면을 합성한 뒤 한 번만 적용한다. 화면 UI와 에디터 패널은 이 카메라 밖이다.
    public struct ScreenLook
    {
        public float Exposure, Contrast, Saturation, Vignette, Pixelate, Fringe, Glow;
        public float SoftFocus, Scanlines, Grain, Ripple, MosaicColors, Invert;
        public Vector3 Tint;

        public static ScreenLook Neutral => new() { Tint = Vector3.one };
        public bool Active => Exposure != 0 || Contrast != 0 || Saturation != 0 || Tint != Vector3.one ||
            Vignette > 0 || Pixelate > 0 || Fringe > 0 || Glow > 0 || SoftFocus > 0 || Scanlines > 0 ||
            Grain > 0 || Ripple > 0 || MosaicColors > 0 || Invert > 0;

        public void Apply(LevelEvent e, float t, PreviewMix mix)
        {
            var strength = Mathf.Clamp01(e.value);
            switch (e.filter)
            {
                case ScreenFilter.Exposure:
                    Exposure = Mathf.Lerp(Exposure, Mathf.Clamp(e.value, -2, mix.HideFlashes ? 0 : 2), t);
                    break;
                case ScreenFilter.Contrast: Contrast = Mathf.Lerp(Contrast, Mathf.Clamp(e.value, -1, 2), t); break;
                case ScreenFilter.Saturation: Saturation = Mathf.Lerp(Saturation, Mathf.Clamp(e.value, -1, 2), t); break;
                case ScreenFilter.Color:
                    var limit = mix.HideFlashes ? 1 : 2;
                    Tint = Vector3.Lerp(Tint, new Vector3(Mathf.Clamp(e.value, 0, limit),
                        Mathf.Clamp(e.secondary, 0, limit), Mathf.Clamp(e.blue, 0, limit)), t);
                    break;
                case ScreenFilter.Vignette: Vignette = Mathf.Lerp(Vignette, strength, t); break;
                case ScreenFilter.Pixelate: Pixelate = Mathf.Lerp(Pixelate, strength, t); break;
                case ScreenFilter.Fringe when !mix.ReduceMotion: Fringe = Mathf.Lerp(Fringe, strength, t); break;
                case ScreenFilter.Glow when !mix.HideFlashes: Glow = Mathf.Lerp(Glow, strength, t); break;
                case ScreenFilter.SoftFocus: SoftFocus = Mathf.Lerp(SoftFocus, strength, t); break;
                case ScreenFilter.Scanlines: Scanlines = Mathf.Lerp(Scanlines, strength, t); break;
                case ScreenFilter.Grain when !mix.HideFlashes: Grain = Mathf.Lerp(Grain, strength, t); break;
                case ScreenFilter.Ripple when !mix.ReduceMotion: Ripple = Mathf.Lerp(Ripple, strength, t); break;
                case ScreenFilter.MosaicColors: MosaicColors = Mathf.Lerp(MosaicColors, strength, t); break;
                case ScreenFilter.Invert when !mix.HideFlashes: Invert = Mathf.Lerp(Invert, strength, t); break;
            }
        }
    }

    public sealed class StagePostProcess : ScriptableRendererFeature
    {
        private sealed class ScreenPass : ScriptableRenderPass
        {
            private readonly Material _material;
            private readonly string _label;

            public bool PrepareOnly { private get; set; }

            public ScreenPass(Material material, bool checkpoint = false)
            {
                _material = material;
                _label = checkpoint ? "BeatMonster checkpoint" : "BeatMonster stage";
                renderPassEvent = checkpoint ? RenderPassEvent.AfterRenderingPostProcessing :
                    RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Color);
            }

            public void Update(ScreenLook look, Vector2 min, Vector2 max, float beat)
            {
                _material.SetVector("_ViewRect", new Vector4(min.x, min.y, max.x, max.y));
                _material.SetVector("_Tone", new Vector4(look.Exposure, look.Contrast, look.Saturation, look.Vignette));
                _material.SetVector("_Grade", new Vector4(look.Tint.x, look.Tint.y, look.Tint.z, look.Invert));
                _material.SetVector("_Lens", new Vector4(look.Pixelate, look.Fringe, look.Glow, look.SoftFocus));
                _material.SetVector("_Film", new Vector4(look.Scanlines, look.Grain, look.Ripple, look.MosaicColors));
                _material.SetFloat("_StageBeat", beat);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer data)
            {
                var frame = data.Get<UniversalResourceData>();
                if (frame.isActiveTargetBackBuffer) return;
                var src = frame.activeColorTexture;
                var desc = graph.GetTextureDesc(src);
                desc.name = _label;
                desc.clearBuffer = false;
                var dst = graph.CreateTexture(desc);
                var blit = new RenderGraphUtils.BlitMaterialParameters(src, dst, _material, 0);
                if (PrepareOnly)
                {
                    // 결과를 카메라로 보내지 않아도 준비할 때 한 번은 그려야 한다.
                    using var pass = graph.AddBlitPass(blit, _label, returnBuilder: true);
                    pass.AllowPassCulling(false);
                    return;
                }
                graph.AddBlitPass(blit, _label);
                frame.cameraColor = dst;
            }
        }

        private Material _material, _shock, _source;
        private ScreenPass _pass, _checkpoint;

        public override void Create() => Release();

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var game = LevelManager.instance;
            if (!game || !game.isLoaded || game.BattleCamera != renderingData.cameraData.camera) return;
            var min = game.playingViewportStart;
            var max = game.playingViewportEnd;
            if (max.x <= min.x || max.y <= min.y) return;
            if (game.ScreenEffects.Active)
            {
                if (_pass == null)
                {
                    var shader = Resources.Load<Shader>("BeatArt/StagePost");
                    if (shader)
                    {
                        _material = CoreUtils.CreateEngineMaterial(shader);
                        _pass = new ScreenPass(_material);
                    }
                }
                if (_pass != null)
                {
                    _pass.Update(game.ScreenEffects, min, max, game.Mix.ReduceMotion ? 0 : game.currentBeat);
                    renderer.EnqueuePass(_pass);
                }
            }

            // 기존 CheckPoint 그래프는 화면 픽셀 좌표를 쓴다. 에디터에서는 무대 폭만큼만 퍼진다.
            // 첫 깃발에서 렌더 패스를 처음 만들면 타격 프레임이 늦어진다. 시작 전 한 번만 별도 타깃에 그린다.
            var age = game.FlagAge;
            var prepare = _checkpoint == null && !game.isLevelEditor && game.currentPlayTime < 0 &&
                float.IsPositiveInfinity(age) && game.Chart.HasCheckpoint;
            if (!prepare && (age < 0 || age >= 3)) return;
            var source = game.CheckpointMaterial;
            if (!source) return;
            var cameraSize = renderingData.cameraData.cameraTargetDescriptor;
            var width = (max.x - min.x) * cameraSize.width;
            var height = (max.y - min.y) * cameraSize.height;
            var radius = prepare ? 0 : Mathf.Log(1 + age) * width;
            var scale = width / 1920f;
            var band = source.GetFloat("_Thickness") * scale;
            if (radius > Mathf.Sqrt(width * width + height * height) + band) return;
            if (_checkpoint == null || _source != source)
            {
                CoreUtils.Destroy(_shock);
                _source = source;
                _shock = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                _checkpoint = new ScreenPass(_shock, true);
            }
            var center = game.CheckpointOrigin;
            _shock.SetVector("_Center", new Vector4(center.x * cameraSize.width, center.y * cameraSize.height, 0, 0));
            _shock.SetFloat("_Thickness", band);
            _shock.SetFloat("_Strength", source.GetFloat("_Strength") * scale);
            _shock.SetFloat("_Radius", radius);
            _checkpoint.PrepareOnly = prepare;
            renderer.EnqueuePass(_checkpoint);
        }

        private void Release()
        {
            _pass = _checkpoint = null;
            CoreUtils.Destroy(_material);
            CoreUtils.Destroy(_shock);
            _source = _material = _shock = null;
        }

        protected override void Dispose(bool disposing) => Release();
    }
}
