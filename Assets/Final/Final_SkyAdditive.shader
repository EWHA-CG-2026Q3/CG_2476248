// GL로 그린 별자리 텍스처를 하늘 판에 더해서(Additive) 보여 주는 단순 셰이더
// 검은색은 더해도 그대로라 투명하게 보이고, 밝은 별만 하늘 위에 더해짐. 안개는 적용하지 않음
Shader "CG/Final_SkyAdditive"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} _Intensity ("Intensity (HDR, Bloom으로 별이 번지게)", Float) = 3 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Intensity;
            struct A { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS); o.uv = i.uv; return o; }
            half4 frag (V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Intensity; }
            ENDHLSL
        }
    }
}
