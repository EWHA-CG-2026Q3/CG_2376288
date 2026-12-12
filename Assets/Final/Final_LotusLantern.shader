// Final_LotusLantern: 연꽃등 꽃잎과 불꽃 (수업 S20 Blinn-Phong + Half Lambert + 역광, S27 노이즈, S28 Bloom)
// 1) 색: 꽃잎 뿌리(오브젝트 좌표 x = 0)는 크림색, 끝으로 갈수록 분홍색이 되도록 길이 비율 t로 보간
// 2) 잎맥: 꽃잎 폭 방향(z)으로 sin 줄무늬를 만들어 가는 잎맥을 살짝 어둡게 그림
// 3) 조명: Half Lambert 확산광 + Blinn-Phong 반사광 + 역광 투과(해를 등진 꽃잎이 해 빛에 비쳐 밝아짐)
// 4) 안쪽 불빛: 꽃잎 뿌리일수록 밝게 빛나고(1 - t)^p, 노이즈로 촛불처럼 흔들림. 1보다 밝아 Bloom으로 번짐
//    밤에만 밝아지도록 DayNightCycle이 넘겨주는 전역 값 _FinalDayAmount(노을 1 → 밤 0)를 씀
Shader "CG/Final_LotusLantern"
{
    Properties
    {
        _RootColor ("Root Color (inner)", Color) = (1, 0.93, 0.82, 1)
        _TipColor ("Tip Color", Color) = (0.95, 0.45, 0.6, 1)
        _PetalLength ("Petal Length", Float) = 0.45
        _PetalHalfWidth ("Petal Half Width", Float) = 0.14
        _VeinCount ("Vein Count", Range(0, 20)) = 7
        _VeinDarken ("Vein Darken", Range(0, 1)) = 0.25
        _Ambient ("Ambient", Range(0, 2)) = 0.7
        _Shininess ("Shininess", Range(1, 256)) = 24
        _SpecStrength ("Specular Strength", Range(0, 1)) = 0.25
        _Translucency ("Back Light Translucency", Range(0, 3)) = 1.2
        [HDR] _GlowColor ("Inner Glow Color", Color) = (2.4, 1.3, 0.5, 1)
        _GlowFalloff ("Glow Falloff (power)", Range(0, 6)) = 2.2
        _GlowNight ("Glow at Night", Range(0, 10)) = 3
        _GlowDay ("Glow at Sunset", Range(0, 10)) = 0.4
        _Flicker ("Candle Flicker", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _RootColor;
            float4 _TipColor;
            float _PetalLength;
            float _PetalHalfWidth;
            float _VeinCount;
            float _VeinDarken;
            float _Ambient;
            float _Shininess;
            float _SpecStrength;
            float _Translucency;
            float4 _GlowColor;
            float _GlowFalloff;
            float _GlowNight;
            float _GlowDay;
            float _Flicker;
            CBUFFER_END

            float _FinalDayAmount;   // 전역 값: DayNightCycle이 넘겨줌 (노을 1 → 밤 0). 편집 화면에서는 0이라 밤처럼 보임

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float hash11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }

            // 1차원 값 노이즈: 정수 칸의 무작위 값을 부드럽게 이어 시간에 따라 흔들리는 값을 만듦 (S27 노이즈)
            float noise1(float x)
            {
                float i = floor(x), f = frac(x);
                float u = f * f * (3 - 2 * f);
                return lerp(hash11(i), hash11(i + 1), u);
            }

            float4 frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                // 양면으로 그리므로 뒷면에서는 노멀을 뒤집음
                float3 N = normalize(input.normalWS) * (isFront ? 1 : -1);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = mainLight.direction;
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 H = normalize(L + V);

                // 1) 뿌리 → 끝 색
                float t = saturate(input.positionOS.x / _PetalLength);
                float3 albedo = lerp(_RootColor.rgb, _TipColor.rgb, smoothstep(0.15, 1.0, t));

                // 2) 잎맥: 폭 방향 위치를 -1~1로 맞추고 sin으로 가는 줄을 만듦
                float s = input.positionOS.z / max(0.0001, _PetalHalfWidth);
                float vein = pow(abs(sin(s * _VeinCount * 1.5708)), 12);
                albedo *= 1 - vein * _VeinDarken * (1 - t * 0.5);

                // 3) 조명: Half Lambert + Blinn-Phong + 역광 투과
                float halfLambert = pow(dot(N, L) * 0.5 + 0.5, 2) * mainLight.shadowAttenuation;
                float spec = pow(max(0, dot(N, H)), _Shininess) * _SpecStrength * mainLight.shadowAttenuation;
                float back = pow(saturate(dot(V, -L)), 4) * _Translucency;   // 카메라가 해를 마주 볼 때 꽃잎이 비침
                float3 lit = albedo * (SampleSH(N) * _Ambient + (halfLambert + back) * mainLight.color)
                           + spec * mainLight.color;

                // 4) 안쪽 불빛: 뿌리일수록 밝고, 등마다 다른 박자로 촛불처럼 흔들림
                float seed = dot(UNITY_MATRIX_M._m03_m13_m23, float3(12.9, 7.3, 3.1));   // 등(오브젝트) 위치로 정한 고유 값
                float tm = _Time.y;
                float flick = 1 - _Flicker + _Flicker * (0.6 * noise1(tm * 3.1 + seed) + 0.4 * noise1(tm * 7.7 + seed * 1.7));
                float glowAmount = lerp(_GlowNight, _GlowDay, saturate(_FinalDayAmount));
                float3 glow = _GlowColor.rgb * pow(1 - t, _GlowFalloff) * glowAmount * flick;

                float3 color = lit + glow * albedo;
                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
