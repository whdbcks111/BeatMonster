Shader "BeatMonster/WeatherInk"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Window;
                half _Saturation;
            CBUFFER_END

            struct Output
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 uv : TEXCOORD1;
                half4 tint : COLOR;
            };

            Output Vertex(float3 position : POSITION, float3 uv : TEXCOORD0, half4 color : COLOR)
            {
                Output o;
                o.position = TransformObjectToHClip(position);
                o.screen = ComputeScreenPos(o.position);
                o.uv = uv;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color.rgb = SRGBToLinear(color.rgb);
                #endif
                color.rgb = lerp(Luminance(color.rgb).xxx, color.rgb, _Saturation);
                o.tint = color;
                return o;
            }

            half4 Fragment(Output input) : SV_Target
            {
                float2 screen = input.screen.xy / input.screen.w;
                clip(float4(screen - _Window.xy, _Window.zw - screen));
                float2 p = input.uv.xy;
                float feather = input.uv.z;
                half4 ink = input.tint;
                // 숱이 많은 가운데는 남기고 붓끝만 흐린다. 꽃잎은 한 쪽이 살짝 말린다.
                if (feather < 0)
                {
                    p.y = p.y * 1.23 + .45 * p.x * p.x - .15;
                    p.x *= 1.04 + p.y * .22;
                    ink.rgb *= .89 + .12 * (1 - p.y);
                    feather = .23;
                }
                float edge = saturate(1 - dot(p, p));
                float softness = max(feather, fwidth(edge));
                ink.a *= feather > 1 ? edge * edge : smoothstep(0, softness, edge);
                return ink;
            }
            ENDHLSL
        }
    }
}
