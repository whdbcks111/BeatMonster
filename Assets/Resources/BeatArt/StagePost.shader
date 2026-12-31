Shader "BeatMonster/StagePost"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Compose
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ViewRect, _Tone, _Grade, _Lens, _Film;
                float _StageBeat;
            CBUFFER_END

            half3 ReadStage(float2 uv, float4 edge)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, clamp(uv, edge.xy, edge.zw)).rgb;
            }

            half4 Compose(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                half4 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float4 rect = _ViewRect;
                #if UNITY_UV_STARTS_AT_TOP
                    if (_ProjectionParams.x > 0) rect.yw = 1.0 - rect.wy;
                #endif
                if (any(uv < rect.xy) || any(uv > rect.zw)) return source;
                float2 texel = abs(_BlitTexture_TexelSize.xy);
                float2 span = max(rect.zw - rect.xy, texel);
                float2 local = (uv - rect.xy) / span;
                float2 centered = local * 2.0 - 1.0;
                float radius = dot(centered, centered);
                float4 edge = rect + float4(texel, -texel) * 0.5;
                float2 unit = texel * max(0.5, span.y / (texel.y * 720));
                if (_Film.z > 0)
                {
                    uv.x += sin(local.y * 31 + _StageBeat * 6.2831853) * unit.x * 8.0 * _Film.z;
                }
                if (_Lens.x > 0.001)
                {
                    float2 cell = unit * (1 + _Lens.x * 20);
                    uv = rect.xy + (floor((uv - rect.xy) / cell) + .5) * cell;
                }
                half3 rgb = ReadStage(uv, edge);
                if (_Lens.y > 0)
                {
                    float2 shift = unit * centered * (2.0 + 4.0 * radius) * _Lens.y;
                    rgb.r = ReadStage(uv + shift, edge).r;
                    rgb.b = ReadStage(uv - shift, edge).b;
                }
                if (_Lens.z + _Lens.w > 0)
                {
                    float2 d = unit * (1.5 + 3 * _Lens.z + 4 * _Lens.w);
                    float2 x = float2(d.x, 0), y = float2(0, d.y);
                    half3 blur = (ReadStage(uv+x,edge) + ReadStage(uv-x,edge)
                        + ReadStage(uv+y,edge) + ReadStage(uv-y,edge)) * .15;
                    blur += (ReadStage(uv+x+y,edge) + ReadStage(uv-x-y,edge)
                        + ReadStage(uv+x-y,edge) + ReadStage(uv-x+y,edge)) * .075 + .1 * rgb;
                    rgb = lerp(rgb, blur, _Lens.w) + max(blur - .32, 0) * _Lens.z * 1.8;
                }
                rgb *= exp2(_Tone.x);
                float gray = dot(rgb, float3(.2126, .7152, .0722));
                rgb = lerp(gray.xxx, rgb, 1 + _Tone.z) * _Grade.rgb;
                rgb = max(0, (rgb - .18) * (1 + _Tone.y) + .18);
                if (_Film.w > 0)
                {
                    half steps = 2 + floor(26 * (1 - _Film.w));
                    rgb = lerp(rgb, round(sqrt(rgb) * steps) / steps *
                        (round(sqrt(rgb) * steps) / steps), saturate(_Film.w * 4));
                }
                rgb = lerp(rgb, 1 - saturate(rgb), _Grade.a);
                rgb *= 1 - _Tone.w * smoothstep(.12, 1.52, radius);
                rgb *= 1 - _Film.x * (.23 + .23 * cos(local.y * 480 * 3.14159265));
                if (_Film.y > 0)
                {
                    float2 n = floor(uv / texel) + floor(_StageBeat * 4) * 13;
                    rgb += (frac(52.982 * frac(dot(n, float2(.06711, .005837)))) - .5) * _Film.y * .14;
                }
                return half4(max(0, rgb), source.a);
            }
            ENDHLSL
        }
    }
}
