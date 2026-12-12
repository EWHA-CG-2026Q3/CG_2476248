// [기말] ⑤ 조명 1: 풍등 한지 셰이더
// 바탕: S20_Rim_Finish (Phong + 림)
// 바꾼 점
//  1) 확산광을 Wrap Lighting으로 바꿈: 얇은 종이는 빛이 뒤까지 감싸 들어오므로, 빛을 등진 쪽도 0이 되지 않음
//  2) 새로: UV의 v(아래 0 → 위 1)로 불씨에 가까운 아래쪽일수록 밝게 빛나는 발광을 계산
//  3) 새로: 한지 텍스처의 밝기로 발광(투과광)을 조절 → 섬유가 두꺼운 곳은 빛이 덜 새어 나와 섬유 무늬가 비쳐 보임
//  4) 림을 발광 세기에 곱해, 불빛이 강한 아래쪽 윤곽이 더 밝게 번지도록 함
Shader "CG/Final_LanternPaper"
{
    Properties
    {
        _PaperTex ("Hanji Texture (한지)", 2D) = "white" {}
        _BaseColor ("Paper Color", Color) = (1, 0.72, 0.38, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.1
        _Wrap ("Wrap (빛이 감싸는 정도)", Range(0, 1)) = 0.6
        [HDR] _GlowBottom ("Glow Bottom (불씨 쪽)", Color) = (3, 1.3, 0.35, 1)
        [HDR] _GlowTop ("Glow Top (위쪽)", Color) = (0.05, 0.01, 0, 1)
        _GlowPower ("Glow Falloff", Range(0.5, 6)) = 2.5
        _FiberContrast ("Fiber Contrast (한지 섬유가 비치는 정도)", Range(0, 1)) = 0.7
        [HDR] _RimColor ("Rim Color", Color) = (1.5, 0.6, 0.15, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PaperTex);
            SAMPLER(sampler_PaperTex);
            float4 _PaperTex_ST;          // Tiling, Offset
            float4 _BaseColor;
            float _Ambient;
            float _Wrap;
            float4 _GlowBottom;
            float4 _GlowTop;
            float _GlowPower;
            float _FiberContrast;
            float4 _RimColor;
            float _RimPower;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;   // 풍등 메시의 UV (아래 원 v=0, 위 원 v=1)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;   // 발광 계산용 원래 UV
                float2 paperUV    : TEXCOORD3;   // 한지 텍스처용 (Tiling 적용)
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.uv         = input.uv;
                output.paperUV    = TRANSFORM_TEX(input.uv, _PaperTex);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                // 한지 텍스처: 색과 밝기(섬유의 두께)
                float3 paper = SAMPLE_TEXTURE2D(_PaperTex, sampler_PaperTex, input.paperUV).rgb;
                float fiber = dot(paper, float3(0.299, 0.587, 0.114));   // 밝기 0~1 (어두울수록 섬유가 두꺼움)

                // 1) Wrap Lighting: _Wrap = 0이면 수업의 max(0, dot(N, L))과 같음
                float diffuse = saturate((dot(N, L) + _Wrap) / (1 + _Wrap));

                // 2) 아래쪽 발광: v가 0(아래)일수록 1, 위로 갈수록 _GlowPower 곡선으로 빠르게 줄어듦
                float glowT = pow(saturate(1 - input.uv.y), _GlowPower);
                float3 glow = lerp(_GlowTop.rgb, _GlowBottom.rgb, glowT);

                // 3) 투과광에 한지 무늬: 두꺼운 섬유(어두운 곳)는 빛이 덜 통과함
                glow *= lerp(1, fiber, _FiberContrast);

                // 4) 림: 윤곽일수록 1, 발광이 센 아래쪽 윤곽에서 더 밝게
                float rim = pow(saturate(1 - dot(N, V)), _RimPower);

                float3 color = _BaseColor.rgb * paper * (_Ambient + diffuse * mainLight.color)
                             + glow
                             + _RimColor.rgb * rim * glowT;
                return float4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
    }
}
