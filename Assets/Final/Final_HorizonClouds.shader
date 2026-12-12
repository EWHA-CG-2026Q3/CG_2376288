// Final_HorizonClouds: 지평선에 낮게 깔린 구름과 연무 (HorizonCloudBand 메시에 입힘)
// 구름 모양: 3D 값 노이즈를 여러 크기로 겹친 fbm. 가로로 길게 늘여 층구름처럼 보이게 함
// 구름 색: 장면의 안개 색(unity_FogColor)을 바탕으로, 해를 바라보는 쪽일수록 해의 색으로 밝게 빛남
// 노을에서 밤으로 갈 때 안개 색과 해 색이 바뀌므로 구름 색도 함께 바뀜
Shader "CG/Final_HorizonClouds"
{
    Properties
    {
        _CloudTint ("Cloud Tint", Color) = (1, 1, 1, 1)
        _Density ("Density", Range(0, 1)) = 0.55
        _Softness ("Softness", Range(0.01, 1)) = 0.3
        _NoiseScale ("Noise Scale (around, up)", Vector) = (6, 0.08, 0, 0)
        _DriftSpeed ("Drift Speed", Range(0, 0.2)) = 0.01
        _SunGlow ("Sun Glow", Range(0, 10)) = 3
        _SunGlowPower ("Sun Glow Power", Range(1, 32)) = 6
        _BandFade ("Band Fade (bottom, top)", Vector) = (0.12, 0.65, 0, 0)
        _LayerCount ("Layer Count", Range(1, 12)) = 6
        _LayerThickness ("Layer Thickness", Range(0.05, 1)) = 0.35
        _MaxAlpha ("Max Alpha", Range(0, 1)) = 0.75
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _CloudTint;
            float _Density;
            float _Softness;
            float4 _NoiseScale;
            float _DriftSpeed;
            float _SunGlow;
            float _SunGlowPower;
            float4 _BandFade;
            float _LayerCount;
            float _LayerThickness;
            float _MaxAlpha;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = input.positionOS;
                o.uv = input.uv;
                return o;
            }

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // 3D 값 노이즈: 격자 꼭짓점 8개의 무작위 값을 부드럽게 보간
            float valueNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                float3 u = f * f * (3 - 2 * f);
                float n000 = hash31(i), n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0)), n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1)), n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1)), n111 = hash31(i + float3(1,1,1));
                return lerp(lerp(lerp(n000, n100, u.x), lerp(n010, n110, u.x), u.y),
                            lerp(lerp(n001, n101, u.x), lerp(n011, n111, u.x), u.y), u.z);
            }

            // fbm: 크기를 절반씩 줄인 노이즈 5개를 세기를 절반씩 줄여 더함
            float fbm(float3 p)
            {
                float sum = 0, amp = 0.5;
                [unroll] for (int k = 0; k < 5; k++) { sum += amp * valueNoise(p); p *= 2.02; amp *= 0.5; }
                return sum;
            }

            float4 frag(Varyings input) : SV_Target
            {
                // 원통 둘레 방향(가로)은 크게, 높이 방향은 작게 → 가로로 긴 층구름
                float3 dir = normalize(float3(input.positionOS.x, 0, input.positionOS.z));
                float3 p = float3(dir.x * _NoiseScale.x, input.positionOS.y * _NoiseScale.y, dir.z * _NoiseScale.x);
                p.x += _Time.y * _DriftSpeed;
                float n = fbm(p);

                // 띠의 아래(지평선)는 짙고 위로 갈수록 옅어짐
                float v = input.uv.y;
                float band = smoothstep(0, _BandFade.x, v) * (1 - smoothstep(_BandFade.x, _BandFade.y, v));

                // 여러 겹의 얇은 층: 높이를 _LayerCount칸으로 나누고, 칸마다 가운데 얇은 띠만 남김
                // 띠 경계를 노이즈로 흔들어 반듯한 줄무늬가 아니라 흐르는 구름 줄기처럼 보이게 함
                float lv = v * _LayerCount + (n - 0.5) * 0.8;
                float f = frac(lv);
                float layer = smoothstep(0.5 - _LayerThickness * 0.5, 0.5, f) * (1 - smoothstep(0.5, 0.5 + _LayerThickness * 0.5, f));
                float layerSeed = hash31(float3(floor(lv), 7.1, 3.3));          // 겹마다 밀도를 조금씩 다르게
                float thick = saturate((n - (1 - _Density * lerp(0.7, 1.15, layerSeed))) / _Softness);
                float alpha = thick * layer * band * _MaxAlpha;
                alpha = max(alpha, band * 0.3 * pow(1 - v, 3));   // 지평선에 깔린 연무

                Light mainLight = GetMainLight();
                float3 V = normalize(input.positionWS - GetCameraPositionWS());   // 카메라에서 구름 쪽
                float sunFacing = pow(saturate(dot(V, -mainLight.direction)), _SunGlowPower);

                // 얇은 구름이라 속도 크게 어둡지 않게, 가장자리는 해 빛을 받아 밝게 (노을 구름의 금빛 테두리)
                float edge = thick * (1 - thick) * 4;
                float3 baseColor = unity_FogColor.rgb * _CloudTint.rgb * lerp(0.95, 0.62, thick) * (0.85 + 0.3 * layerSeed);
                float3 color = baseColor
                             + mainLight.color * (sunFacing * _SunGlow * (0.4 + 0.6 * n) + edge * 0.5);
                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
}
