Shader "BeatMonster/CombatInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Ink ("Tint", Color) = (1,1,1,1)
        _Edge ("Role / beat / radius U / radius V", Vector) = (0,0,0,0)
        _Detail ("Glow / slice / saturation / hit", Vector) = (0,0,1,0)
        _Accent ("Armor and hole / hold opacity and direction", Vector) = (0,0,0,0)
        _HoldBox ("Hold center and size in the current frame", Vector) = (.5,.5,1,1)
        _Frame ("Texture rectangle", Vector) = (0,0,1,1)
        _CanvasRect ("Original art in canvas", Vector) = (0,0,1,1)
        _Flow ("Length / beat / width / release", Vector) = (0,0,0,0)
        _Window ("Viewport", Vector) = (0,0,1,1)
        _RepeatCount ("Tile repeats", Vector) = (0,0,0,0)
    }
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
                float4 _Edge, _Detail, _Accent, _HoldBox, _Frame, _CanvasRect, _Window, _RepeatCount, _Flow;
            CBUFFER_END

            struct VertexOut
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };

            VertexOut Vertex(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                VertexOut o;
                o.position = TransformObjectToHClip(position);
                o.screen = ComputeScreenPos(o.position);
                o.uv = uv;
                return o;
            }

            half4 SampleArt(float2 uv)
            {
                float2 t = uv * _Frame.zw + _Frame.xy;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(t));
                c.a *= (all(t >= 0) && all(t <= 1)) ? 1 : 0;
                return c;
            }

            // 외곽선을 찾을 때도 스프라이트 시트의 옆 칸이 섞이지 않게 한다.
            half4 SampleFrame(float2 uv)
            {
                uv = uv * _CanvasRect.zw + _CanvasRect.xy;
                float2 inset = min(.5 * _MainTex_TexelSize.xy, .5 * _Frame.zw);
                float2 t = clamp(uv * _Frame.zw, inset, _Frame.zw - inset) + _Frame.xy;
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, t, 0);
                c.a *= (all(uv >= 0) && all(uv <= 1)) ? 1 : 0;
                return c;
            }

            // 여덟 방향 중 가장 짙은 점을 택한다. 여러 방향이 겹쳐도 모서리가 부풀지 않는다.
            half Silhouette(float2 uv, float2 r)
            {
                half4 a = half4(SampleFrame(uv + float2(r.x, 0)).a, SampleFrame(uv - float2(r.x, 0)).a,
                                 SampleFrame(uv + float2(0, r.y)).a, SampleFrame(uv - float2(0, r.y)).a);
                float2 d = r * .7071;
                half4 b = half4(SampleFrame(uv + d).a, SampleFrame(uv - d).a,
                    SampleFrame(uv + float2(d.x, -d.y)).a, SampleFrame(uv + float2(-d.x, d.y)).a);
                half4 v = max(a, b);
                return smoothstep(.09, .91, max(max(v.x, v.y), max(v.z, v.w)));
            }

            // 진행 방향의 끝에서 가장 뚜렷하다. 손잡이나 등까지 띠가 이어지지 않게 가운데 전에 지운다.
            half4 HoldBorder(float2 uv, float2 r)
            {
                // 한쪽에 여백을 둔 PNG도 그려진 부분의 앞끝부터 선을 줄인다.
                float span = max(.0001, dot(_HoldBox.zw, abs(_Accent.yw)));
                float front = .5 + dot(uv - _HoldBox.xy, _Accent.yw) / span;
                half taper = 1 - smoothstep(.08, .48, front);
                half opacity = taper * _Accent.x;
                half4 result = 0;
                [branch] if (opacity > .001)
                {
                    r *= lerp(.53, 1, taper);
                    half inner = Silhouette(uv, r * .43);
                    half band = max(inner, Silhouette(uv, r * 1.14));
                    half edge = max(band, Silhouette(uv, r * 1.4));
                    half3 rim = half3(.39, .096, .89);
                    half3 coreTone = half3(.89, .92, 1);
                    half3 color = lerp(half3(.045, .019, .13), rim, band);
                    result = half4(lerp(color, coreTone, inner), edge * opacity * .95);
                }
                return result;
            }

            half4 Border(float2 uv)
            {
                float role = _Edge.x;
                float beat = _Edge.y;
                float2 r = _Edge.zw;
                half glow = _Detail.x;
                half3 ink = half3(.012, .016, .042);
                half4 result = 0;
                if (role < 2.5)
                {
                    bool guard = role > 1.5;
                    half band = Silhouette(uv, r);
                    half phase = frac(uv.x * .77 - uv.y * .38 - beat * .72);
                    half gleam = guard ? .5 + .5 * cos(6.283185 * beat)
                                       : 1 - smoothstep(.02, .145, abs(phase - .5));
                    half3 color = guard ? half3(.026, .64, 1) : half3(1, .45, .027);
                    color = lerp(color, half3(1,.985,.9), glow * (.034 + .27 * gleam));
                    if (_Accent.y > .5)
                    {
                        // 두 번 베는 갑옷은 원화 바깥에 철판을 댄다.
                        float slope = uv.y - .5 - (uv.x - .5) * .25;
                        half plates = 1 - smoothstep(.21, .26, abs(slope));
                        half lip = max(band, Silhouette(uv, r * 1.65));
                        half steel = max(lip, Silhouette(uv, r * 2.93));
                        half edge = max(steel, Silhouette(uv, r * 3.6));
                        half3 metal = lerp(half3(.22, .29, .43), half3(.90, .95, 1), smoothstep(-.1, .12, slope));
                        half3 plate = lerp(ink, metal, plates * steel * (1 - lip));
                        result = half4(lerp(plate, color, band), lerp(lip, edge, plates));
                    }
                    else
                    {
                        half edge = max(band, Silhouette(uv, r * (guard ? 1.52 : 1.72)));
                        result = half4(lerp(ink, color, band), edge * .96);
                    }
                }
                else result = HoldBorder(uv, r);
                return result;
            }

            // 일부 PNG의 빈 곳에 1~3%짜리 알파가 넓게 남아 있다. 먹선과 닿은 한 픽셀은 보호하고
            // 고르게 흐린 여백만 통과시킨다. 시트 밖의 색은 SampleFrame에서 걸러진다.
            half4 BorderBehindMist(half4 art, float2 uv)
            {
                float2 texel = _MainTex_TexelSize.xy / _Frame.zw;
                half neighbor = max(max(SampleFrame(uv + float2(texel.x, 0)).a,
                                        SampleFrame(uv - float2(texel.x, 0)).a),
                                    max(SampleFrame(uv + float2(0, texel.y)).a,
                                        SampleFrame(uv - float2(0, texel.y)).a));
                if (neighbor > .13) return art;
                half4 rim = HoldBorder(uv, _Edge.zw);
                half back = (1 - art.a) * (1 - smoothstep(.025, .055, art.a)) * rim.a;
                if (back <= 0) return art;
                half alpha = art.a + back;
                return half4(lerp(art.rgb, rim.rgb, back / alpha), alpha);
            }

            // 원본 방어 프레임의 파란 물결과 바로 맞닿은 먹선만 남긴다.
            half WaveMask(half4 pixel)
            {
                return smoothstep(.13, .42, pixel.b - max(pixel.r, pixel.g)) * pixel.a;
            }

            // uv.x가 0인 쪽이 검과 맞닿는 끝이다. 줄기 전체를 한 장에 그려 이음매를 없앤다.
            half4 Flow(float2 uv, float role)
            {
                float x = uv.x;
                float y = (uv.y - .5) * 168;
                float t = _Flow.y;
                float lengthPx = _Flow.x;
                float widthPx = _Flow.z;
                float fall = _Flow.w;
                float outlet = (1 - x) * lengthPx;
                float span = saturate(lengthPx / 185);
                float arc = sin(PI * x) * span;
                float phase = (x * lengthPx + t * 224) * .029;
                float curl = sin(phase);
                float wave = sin(phase * 1.73 + t * 3.4);
                half3 color;
                float inside;
                float fade = 1;
                if (role < -3.5)
                {
                    // 탄성이 있는 팔은 양끝이 두껍고 가운데가 팽팽하게 늘어난다.
                    y -= ((role < -4.5 ? -19 : 24) + 3.3 * curl) * arc * smoothstep(.26, 2.35, outlet / max(1, widthPx));
                    float r = widthPx * (.36 + .28 * pow(abs(x * 2 - 1), 1.55));
                    // 늘어난 팔이 끝에서 네모나게 잘리지 않도록 원래 주먹 안에서 둥글게 닫는다.
                    inside = r - length(float2(max(0, r - outlet), y));
                    float v = y / max(1, r);
                    color = lerp(half3(.045,.38,.39), half3(.30,.85,.60), smoothstep(-.51,-.38,v + .13 * curl));
                    color = lerp(color, half3(.79,1,.81), 1 - smoothstep(.08,.18,abs(v - .52 - .055 * wave)));
                    color = lerp(half3(.095,.055,.19), color, smoothstep(1.3,2.4,inside));
                }
                else
                {
                    bool fire = role < -2.5;
                    // 발사점에서 끊긴 뒤 물은 쏟아지고 불씨는 위로 퍼진다.
                    float release = saturate((fall - (1 - x) * .66) * 2.95);
                    fade = 1 - smoothstep(.1,.93,release);
                    y -= (fire ? 51 : -54) * release;
                    // 그림과 줄기가 만나는 곳은 방향과 색을 먼저 맞춘 뒤 물결을 키운다.
                    float neck = fire ? 1 : smoothstep(1.25, 3.9, x * lengthPx / max(1, widthPx));
                    y -= arc * neck * ((fire ? 15 : 23) + 6.5 * curl + 3.3 * wave);
                    float ripple = .5 + .5 * sin(phase * 2.7 - x * 3);
                    float edge = .5 + .5 * sin(phase * 3.44 + wave + t * 2);
                    float tip = smoothstep(.1,.98,x);
                    float r = widthPx * lerp(.88,.27,tip) * (.82 + .115 * curl + .085 * wave);
                    r *= lerp(.46,1,smoothstep(.01,.13,x)) * lerp(.48,1,neck);
                    r *= sqrt(smoothstep(0, .58 * widthPx, outlet));
                    fade *= smoothstep(0, 5, outlet);
                    float v = y / max(1, r);
                    if (fire)
                    {
                        float flame = pow(saturate(.46 + .29 * wave + .21 * curl + .18 * edge), 3.7);
                        float tongue = y > 0 ? .93 * flame + .26 * edge : .27 * edge;
                        inside = min(58, r * (1 + tongue)) - abs(y);
                        float hot = abs(v + .13 + .18 * wave) - .27 * curl - .32 * flame;
                        color = lerp(half3(1,.64,.06), half3(1,.19,.038), smoothstep(.56,.63,hot));
                        color = lerp(color, half3(1,1,.68), 1 - smoothstep(.23,.30,hot));
                        color = lerp(half3(.51,.03,.089), color, smoothstep(1.1,2.7,inside));
                    }
                    else
                    {
                        float crest = smoothstep(.14,.91,ripple) * (.33 + .67 * edge);
                        inside = r * (1 + (y > 0 ? .50 * crest : .06 * wave)) - abs(y);
                        float streak = v - .23 * wave + .095 * curl;
                        color = lerp(half3(.04,.33,.69), half3(.07,.69,.94), smoothstep(-.59,-.49,streak));
                        color = lerp(color, half3(.35,.94,1), smoothstep(.0,.28,streak));
                        float foam = max(1 - smoothstep(.01,.11, abs(streak - .28) + .07 * wave),
                            smoothstep(.67,.81,v + .18 * crest));
                        color = lerp(color, half3(.95,1,1), foam);
                        half3 jet = lerp(half3(.013,.076,.51), half3(.005,.58,.99), 1 - smoothstep(.13,.39,abs(v)));
                        color = lerp(jet, color, neck);
                        color = lerp(half3(.035,.05,.17), color, smoothstep(.93,2.57,inside));
                    }
                }
                color = lerp(dot(color,half3(.2126,.7152,.0722)).xxx, color, _Detail.z);
                return half4(color, _Ink.a * saturate(inside + .5) * fade);
            }

            half4 Fragment(VertexOut input) : SV_Target
            {
                float2 screen = input.screen.xy / input.screen.w;
                clip(float4(screen - _Window.xy, _Window.zw - screen));
                float2 uv = input.uv;
                if (_RepeatCount.x > 0) uv.x = frac((uv.x - .5) * _RepeatCount.x + .5);
                if (_RepeatCount.y > 0) uv.y = frac((uv.y - .5) * _RepeatCount.y + .5);
                float role = _Edge.x;
                [branch] if (role < -1.5) return Flow(uv, role);
                if (role > .5)
                {
                    uv = (uv - .5) * (role >= 3 ? 2 : 1.5) + .5;
                    // 검 끝과 분열탄의 구멍, 베인 자국은 투명 여백을 추가하기 전 좌표를 쓴다.
                    uv = (uv - _CanvasRect.xy) / _CanvasRect.zw;
                }
                // 겉날에서 빠져나온 심은 다음 탄으로 한 번만 그린다.
                if (_Accent.z > 0) clip(dot(uv - .5, uv - .5) - _Accent.z * _Accent.z);
                half4 c = role > .5 ? SampleFrame(uv) : SampleArt(uv);
                if (role < -.5)
                {
                    float2 d = 4.5 * _MainTex_TexelSize.xy;
                    half edge = max(max(WaveMask(SampleArt(uv + float2(d.x, 0))),
                                        WaveMask(SampleArt(uv - float2(d.x, 0)))),
                                    max(WaveMask(SampleArt(uv + float2(0, d.y))),
                                        WaveMask(SampleArt(uv - float2(0, d.y)))));
                    half wave = WaveMask(c);
                    c.a = max(wave, edge * (1 - smoothstep(.1, .5, c.r)));
                    c.rgb = lerp(half3(.018,.031,.097), c.rgb + half3(.015,.14,.09), wave);
                }
                c.rgb *= _Ink.rgb;
                if (role > .5)
                {
                    if (c.a <= 0) c = Border(uv);
                    else if (role >= 3 && c.a < .055) c = BorderBehindMist(c, uv);
                    if (_Detail.y != 0)
                    {
                        // 조각 그림을 돌리지 않고 절단면만 내려베기, 올려베기, 횡베기에 맞춘다.
                        float cut = abs(_Detail.y);
                        float slope = cut < 1.5 ? -.66 : cut < 2.5 ? .66 : 0;
                        float d = (uv.y - .5 - (uv.x - .5) * slope) * sign(_Detail.y);
                        clip(d);
                        c.rgb += (1 - smoothstep(.003, .065, d)) * half3(1,.88,.55) * 1.7;
                    }
                }
                c.rgb = lerp(dot(c.rgb, half3(.2126,.7152,.0722)).xxx, c.rgb, _Detail.z);
                c.rgb += _Detail.w * half3(1,.91,.63);
                c.a *= _Ink.a;
                return c;
            }
            ENDHLSL
        }
    }
}
