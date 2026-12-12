// [기말] ⑤ 조명 2: 정자 나무 셰이더 (달빛은 차갑게, 풍등 빛은 따뜻하게)
// 바탕: S20_PhongStep10_Blinn-Phong
// 바꾼 점
//  1) Half Lambert: dot(N, L) * 0.5 + 0.5 로 달빛을 등진 면도 완전히 검게 되지 않음
//  2) 어두운 면에 다른 색: Half Lambert 값으로 _ShadowColor(보라)와 흰색 사이를 섞어 그림자를 물들임
//  3) 새로: 수업 셰이더는 주 조명(달빛) 하나만 계산함 → 풍등의 Point Light 여러 개(추가 조명)를
//     반복문으로 모두 더해, 풍등이 지나갈 때 나무가 따뜻하게 물들고 Blinn-Phong 하이라이트가 생기게 함
Shader "CG/Final_WarmCoolWood"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.25
        _ShadowColor ("Shadow Color (어두운 면)", Color) = (0.35, 0.25, 0.55, 1)
        _SpecularColor ("Specular Color", Color) = (1, 0.8, 0.5, 1)
        _Shininess ("Shininess", Range(1, 256)) = 48
        _LanternBoost ("Lantern Light Boost", Range(0, 4)) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // 새로: 추가 조명(Point Light)을 셰이더에서 받기 위한 키워드
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Ambient;
            float4 _ShadowColor;
            float4 _SpecularColor;
            float _Shininess;
            float _LanternBoost;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // 빛 하나에 대한 Half Lambert 확산광 + Blinn-Phong 반사광
            float3 Shade(float3 albedo, float3 N, float3 V, float3 L, float3 lightColor, out float halfLambert)
            {
                halfLambert = dot(N, L) * 0.5 + 0.5;                         // 1) -1~1 → 0~1
                float3 H = normalize(L + V);
                float specular = pow(max(0, dot(N, H)), _Shininess);
                return albedo * lightColor * halfLambert
                     + _SpecularColor.rgb * specular * lightColor;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                // 주 조명(달빛)
                Light mainLight = GetMainLight();
                float hl;
                float3 moon = Shade(albedo, N, V, mainLight.direction, mainLight.color, hl);
                // 2) 달빛을 등진 쪽(hl이 작을수록)을 보라색으로 물들임
                moon *= lerp(_ShadowColor.rgb, float3(1, 1, 1), hl);

                // 3) 추가 조명(풍등 Point Light들)을 모두 더함
                float3 lanterns = 0;
                InputData inputData = (InputData)0;                 // 아래 반복문 매크로가 쓰는 값
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    float hlAdd;
                    // distanceAttenuation: 풍등에서 멀수록 빛이 약해짐
                    lanterns += Shade(albedo, N, V, light.direction,
                                      light.color * light.distanceAttenuation, hlAdd);
                LIGHT_LOOP_END

                float3 color = albedo * _Ambient * _ShadowColor.rgb   // 주변광도 보라빛
                             + moon
                             + lanterns * _LanternBoost;
                return float4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
    }
}
