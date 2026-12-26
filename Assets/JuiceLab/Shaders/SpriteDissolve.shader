// Juice Lab: sprite dissolve with noise and a glowing edge. Hand written for URP 2D, SRP Batcher compatible.
//
// How it works, in three lines:
//   1. A grey noise texture gives every pixel a number from 0 to 1.
//   2. Pixels whose number is under the cut line are thrown away; _Dissolve moves the cut line from "none" to "all".
//   3. Pixels just above the cut line get the edge colour added, so the border of the hole glows.
//
// Driven per renderer through a MaterialPropertyBlock (see DissolveSprite.cs), so one shared material serves every sprite.
// In Shader Graph: Sprite Unlit target; Sample Texture 2D (noise) -> Step and Smoothstep against a Dissolve property;
// the Step goes to Alpha, the Smoothstep band times an HDR Color is added to Base Color.
Shader "JuiceLab/Sprite Dissolve"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _NoiseTex ("Noise (grey, tileable)", 2D) = "gray" {}
        _Dissolve ("Dissolve (0 shown, 1 gone)", Range(0, 1)) = 0
        _NoiseScale ("Noise Scale", Range(0.2, 6)) = 1.5
        _EdgeWidth ("Edge Width", Range(0, 0.3)) = 0.09
        [HDR] _EdgeColor ("Edge Colour", Color) = (2.2, 1.5, 0.5, 1)

        // Legacy properties, so a material can fall back to the built-in sprite shader without errors.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex DissolveVertex
            #pragma fragment DissolveFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 noiseUV : TEXCOORD1;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            // Every material property sits in this one block, in the same order for every variant:
            // that is what makes the shader SRP Batcher compatible.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _EdgeColor;
                half _Dissolve;
                half _NoiseScale;
                half _EdgeWidth;
            CBUFFER_END

            Varyings DissolveVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                // The noise follows the sprite's own UVs, so it moves and scales with the sprite.
                // (With a packed atlas, remap the UVs by the sprite's rect first.)
                o.noiseUV = input.uv * _NoiseScale;
                return o;
            }

            half4 DissolveFragment(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.noiseUV).r;

                // The cut line. At 0 it sits one edge width under the darkest noise (nothing is cut, no edge shows);
                // at 1 it sits above the brightest noise (everything is cut).
                half cut = lerp(-_EdgeWidth - 0.01, 1.01, _Dissolve);

                // 0 under the cut line, 1 above it, with a thin soft step so the hole's border is not jagged.
                half kept = smoothstep(cut - 0.01, cut + 0.01, noise);

                // 1 right at the cut line, falling to 0 one edge width above it.
                half edge = 1.0 - smoothstep(cut, cut + max(_EdgeWidth, 0.0001), noise);

                sprite.rgb += _EdgeColor.rgb * edge * _EdgeColor.a;
                sprite.a *= kept;
                return sprite;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
