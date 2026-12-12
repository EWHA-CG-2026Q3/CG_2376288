// Final_SunsetRim: 수업 S20 Blinn-Phong을 바탕으로 두 가지를 바꾸고 더한 조명 셰이더 (배에 적용)
// 1) Half Lambert: dot(N, L)을 -1~1에서 0~1로 옮긴 뒤 제곱해, 빛을 등진 쪽도 완전히 검게 되지 않고 부드럽게 어두워짐
// 2) 노을 역광 림: 가장자리(Fresnel)일수록, 그리고 카메라가 해를 마주 볼수록(역광) 해의 색으로 윤곽이 빛남
// 주변광은 장면의 주변광(SampleSH, Lighting 창의 Ambient 색에서 계산됨)을 써서, 노을에서 밤으로 갈 때 배의 어두운 면 색도 함께 바뀜
Shader "CG/Final_SunsetRim"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.35, 0.2, 0.12, 1)
        _Ambient ("Ambient", Range(0, 2)) = 0.8
        _HalfLambertPower ("Half Lambert Power", Range(1, 4)) = 2
        _SpecularColor ("Specular Color", Color) = (1, 0.9, 0.8, 1)
        _Shininess ("Shininess", Range(1, 512)) = 64
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 5)) = 2
        _BacklightBoost ("Backlight Boost", Range(0, 1)) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _Ambient;
            float _HalfLambertPower;
            float4 _SpecularColor;
            float _Shininess;
            float _RimPower;
            float _RimStrength;
            float _BacklightBoost;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor  = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = mainLight.direction;                                  // 빛이 있는 쪽
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);  // 카메라가 있는 쪽
                float3 H = normalize(L + V);
                float shadow = mainLight.shadowAttenuation;

                // 바꾼 점 1: Half Lambert. max(0, dot) 대신 0.5를 곱하고 0.5를 더해 0~1로 옮긴 뒤 제곱
                float halfLambert = pow(dot(N, L) * 0.5 + 0.5, _HalfLambertPower);
                float diffuse = halfLambert * shadow;

                // Blinn-Phong 반사광 (수업과 같음), 그림자 안에서는 없앰
                float specular = pow(max(0, dot(N, H)), _Shininess) * shadow;

                // 더한 점 2: 노을 역광 림
                // rim: 표면이 카메라를 옆으로 향할수록(가장자리) 1에 가까움
                // backlight: 카메라가 해를 마주 볼수록(V와 -L이 같은 방향) 1에 가까움
                float rim = pow(1 - saturate(dot(N, V)), _RimPower);
                float backlight = saturate(dot(V, -L));
                float sunRim = rim * lerp(1 - _BacklightBoost, 1, backlight) * _RimStrength;

                float3 ambient = SampleSH(N) * _Ambient;                         // 장면의 주변광 (노을→밤에 따라 바뀜)
                float3 color = _BaseColor.rgb * (ambient + diffuse * mainLight.color)
                             + _SpecularColor.rgb * specular * mainLight.color
                             + sunRim * mainLight.color;                         // 윤곽은 해의 색으로 빛남

                color = MixFog(color, input.fogFactor);
                return float4(color, 1);
            }
            ENDHLSL
        }

        // 배가 물에 그림자를 드리우도록 URP Lit의 그림자 패스를 빌려 씀
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
