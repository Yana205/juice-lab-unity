// Juice Lab: the one shader every particle uses. Texture times the particle's colour, nothing else.
// Hand written for URP 2D, SRP Batcher compatible. The blend is a material setting:
// "Alpha Blend" for coins and dust, "Additive" for sparkles (light adds up and never darkens).
// In Shader Graph: Sprite Unlit target; Sample Texture 2D times Vertex Color into Base Color and Alpha.
Shader "JuiceLab/Particle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [Enum(Alpha Blend, 10, Additive, 1)] _DstBlend ("Blend", Float) = 10
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha [_DstBlend]
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex ParticleVertex
            #pragma fragment ParticleFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings ParticleVertex(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.color = input.color;
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return o;
            }

            half4 ParticleFragment(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
            }
            ENDHLSL
        }
    }
}
