// Final_SunGlitterWater: 수업 S20 Blinn-Phong 반사광을 물에 맞게 바꾼 조명 셰이더 (호수에 적용)
// 1) 파도: 여섯 방향 사인 물결을 더해 높이를 만들고, 큰 물결 네 개로 격자 정점을 위아래로 움직임(정점 셰이더).
//    같은 식을 미분한 기울기로 노멀을 만들어 조명에 씀. 골(낮은 곳)은 어둡게, 마루(높은 곳)는 밝게 해 물결 줄무늬가 보이게 함
// 2) 해의 길: 흔들린 노멀로 Blinn-Phong 반사광을 계산해, 해 아래 물 위에 금빛 길이 길게 생김
// 3) 반짝임: 작은 칸마다 무작위로 기울인 노멀로 반사광을 한 번 더 계산하고, 아주 밝은 점만 남겨 깜박이게 함
// 4) 하늘 반사: 비스듬히 볼수록(Fresnel) 반사 방향의 주변광 색이 비침. 노을에서 밤으로 갈 때 물 색도 같이 바뀜
// 5) 물 위 그림자: 그림자를 읽는 위치를 파도 노멀 방향으로 밀어, 배와 돌의 그림자가 물결을 따라 일렁이게 하고 옅게 함
// 텍스처 두 장을 서로 다른 방향으로 흘려 섞는 부분은 S15 Flow와 같음
Shader "CG/Final_SunGlitterWater"
{
    Properties
    {
        _MainTex1 ("Water Texture 1", 2D) = "white" {}
        _MainTex2 ("Water Texture 2", 2D) = "white" {}
        _Tiling ("Tiling", Vector) = (50, 50, 0, 0)
        _Flow1 ("Flow 1", Vector) = (0, 0.02, 0, 0)
        _Flow2 ("Flow 2", Vector) = (-0.01, 0.03, 0, 0)
        _Blend ("Blend", Range(0, 1)) = 0.3
        _WaterColor ("Water Color", Color) = (0.35, 0.45, 0.55, 1)
        _Ambient ("Ambient", Range(0, 2)) = 0.6
        _WaveAmplitude ("Wave Amplitude (m)", Range(0, 0.5)) = 0.05
        _NormalStrength ("Wave Normal Strength", Range(0, 10)) = 6
        _WaveScale ("Wave Scale", Range(0.05, 3)) = 0.6
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.8
        _TroughDarken ("Trough Darken", Range(0, 1)) = 0.35
        _Shininess ("Sun Path Shininess", Range(1, 1024)) = 60
        _SunPathStrength ("Sun Path Strength", Range(0, 5)) = 2.5
        _GlitterScale ("Glitter Cell Size (1/m)", Range(1, 40)) = 16
        _GlitterShininess ("Glitter Shininess", Range(16, 4096)) = 900
        _GlitterThreshold ("Glitter Threshold", Range(0, 1)) = 0.5
        _GlitterStrength ("Glitter Strength", Range(0, 20)) = 8
        _FresnelStrength ("Sky Reflection", Range(0, 2)) = 0.8
        _ShadowStrength ("Shadow Strength on Water", Range(0, 1)) = 0.6
        _ShadowDistort ("Shadow Wave Distort (m)", Range(0, 2)) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex1); SAMPLER(sampler_MainTex1);
        TEXTURE2D(_MainTex2); SAMPLER(sampler_MainTex2);

        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex1_ST;
        float4 _MainTex2_ST;
        float4 _Tiling;
        float4 _Flow1;
        float4 _Flow2;
        float _Blend;
        float4 _WaterColor;
        float _Ambient;
        float _WaveAmplitude;
        float _NormalStrength;
        float _WaveScale;
        float _WaveSpeed;
        float _TroughDarken;
        float _Shininess;
        float _SunPathStrength;
        float _GlitterScale;
        float _GlitterShininess;
        float _GlitterThreshold;
        float _GlitterStrength;
        float _FresnelStrength;
        float _ShadowStrength;
        float _ShadowDistort;
        CBUFFER_END

        // 0~1 사이의 무작위 값 (칸 번호 → 값)
        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        // 여섯 방향 사인 물결. 높이 h = Σ A·sin(k·dot(d, xz) − ω·t), ω = √(9.8·k) (긴 물결일수록 빠름)
        // 기울기 ∂h/∂x = Σ A·k·d.x·cos(...), ∂h/∂z = Σ A·k·d.y·cos(...)
        // count: 더할 물결 수 (정점은 큰 물결 4개만, 노멀은 잔물결까지 6개)
        // 물결 방향은 대부분 카메라가 보는 쪽(+z)이라, 화면에서는 마루가 가로줄로 보임
        float Waves(float2 xz, float t, int count, out float2 grad)
        {
            const float2 dirs[6]  = { float2(0.3, 1), float2(-0.2, 1), float2(0.6, 0.8), float2(0.1, 1), float2(-0.5, 0.9), float2(0.8, 0.6) };
            const float  amps[6]  = { 1.0, 0.6, 0.35, 0.25, 0.12, 0.07 };
            const float  freqs[6] = { 1.0, 1.7, 2.9, 5.3, 8.1, 12.7 };
            float h = 0;
            grad = 0;
            for (int i = 0; i < 6; i++)
            {
                if (i >= count) break;
                float2 d = normalize(dirs[i]);
                float k = freqs[i] * _WaveScale;
                float w = sqrt(9.8 * k) * _WaveSpeed;
                float phase = k * dot(d, xz) - w * t + i * 1.7;
                float A = amps[i] * _WaveAmplitude;
                h += A * sin(phase);
                grad += A * k * d * cos(phase);
            }
            return h;
        }

        // 정점을 파도 높이만큼 움직인 월드 좌표
        float3 DisplacedWS(float3 positionOS)
        {
            float3 ws = TransformObjectToWorld(positionOS);
            float2 g;
            ws.y += Waves(ws.xz, _Time.y, 4, g);
            return ws;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = DisplacedWS(input.positionOS);   // 격자 정점을 파도 높이만큼 위아래로
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;

                // S15 Flow와 같은 부분: 텍스처 두 장을 다른 방향으로 흘려 섞음
                float2 uv1 = input.uv * _Tiling.xy + _Flow1.xy * t;
                float2 uv2 = input.uv * _Tiling.xy * 0.7 + _Flow2.xy * t;
                float3 tex = lerp(SAMPLE_TEXTURE2D(_MainTex1, sampler_MainTex1, uv1).rgb,
                                  SAMPLE_TEXTURE2D(_MainTex2, sampler_MainTex2, uv2).rgb, _Blend);
                float3 baseColor = tex * _WaterColor.rgb;

                // 1) 파도 노멀: 높이 식의 기울기. 화면에서 잘 보이도록 _NormalStrength배로 키움
                float2 grad;
                float h = Waves(input.positionWS.xz, t, 6, grad);
                grad *= _NormalStrength;
                float3 N = normalize(float3(-grad.x, 1, -grad.y));
                // 골은 어둡게, 마루는 밝게 (h를 -1~1로 맞춘 뒤 0~1로)
                float crest = saturate(h / max(0.0001, _WaveAmplitude * 2.0) * 0.5 + 0.5);
                float troughShade = lerp(1 - _TroughDarken, 1 + _TroughDarken * 0.5, crest);

                // 5) 물 위 그림자: 그림자를 읽는 위치를 파도 노멀의 기울어진 방향으로 밀어 일렁이게 하고, 세기를 줄임
                float3 shadowPos = input.positionWS + float3(N.x, 0, N.z) * _ShadowDistort;
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(shadowPos));
                float shadow = lerp(1, mainLight.shadowAttenuation, _ShadowStrength);

                float3 L = mainLight.direction;
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 H = normalize(L + V);

                // 확산광은 약하게 (물은 대부분 빛을 반사함)
                float diffuse = max(0, dot(N, L)) * 0.3 * shadow;

                // 2) 해의 길: 흔들린 노멀로 계산한 Blinn-Phong 반사광
                float sunPath = pow(max(0, dot(N, H)), _Shininess) * _SunPathStrength;

                // 3) 반짝임: 칸마다 무작위로 노멀을 조금 더 기울이고, 시간에 따라 칸의 값을 바꿔 깜박이게 함
                float2 cell = floor(input.positionWS.xz * _GlitterScale);
                float tick = floor(t * 6 + hash21(cell) * 6);
                float2 rnd = float2(hash21(cell + tick), hash21(cell + tick + 17.0)) * 2 - 1;
                float3 Ng = normalize(N + float3(rnd.x, 0, rnd.y) * 0.08);
                float glitterSpec = pow(max(0, dot(Ng, H)), _GlitterShininess);
                float glitter = smoothstep(_GlitterThreshold, 1, glitterSpec) * _GlitterStrength;

                // 4) 하늘 반사: Fresnel(Schlick 근사). 비스듬히 볼수록 반사 방향의 주변광 색이 비침
                float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(N, V)), 5);
                float3 skyReflect = SampleSH(reflect(-V, N)) * fresnel * _FresnelStrength;

                float3 ambient = SampleSH(N) * _Ambient;
                float3 color = (baseColor * (ambient + diffuse * mainLight.color) + skyReflect) * troughShade
                             + (sunPath + glitter) * mainLight.color * shadow;  // 1보다 밝아져 Bloom으로 번짐

                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }

        // 깊이 텍스처에도 출렁이는 수면이 기록되도록 (SSAO, 데칼, 화면 공간 그림자가 물 높이를 제대로 앎)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            float4 vertDepth(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformWorldToHClip(DisplacedWS(positionOS));
            }
            half fragDepth() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            struct V2F { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            V2F vertDN(float3 positionOS : POSITION)
            {
                V2F o;
                o.positionWS = DisplacedWS(positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 fragDN(V2F i) : SV_Target
            {
                float2 g;
                Waves(i.positionWS.xz, _Time.y, 4, g);
                float3 n = normalize(float3(-g.x, 1, -g.y));
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n) * 0.5 + 0.5;
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
