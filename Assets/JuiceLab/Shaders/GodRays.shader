// Juice Lab: turning rays of light and a soft glow, drawn on one quad with no texture.
// Hand written for URP 2D, SRP Batcher compatible, additive.
//
// How it works, in three lines:
//   1. Each pixel is turned into an angle around the centre and a distance from it.
//   2. Two sine waves over the angle make the rays; they turn in opposite directions so the rays shimmer.
//   3. The rays fade out with distance, a soft core glow is added, and the result is added on top of the scene.
//
// The quad is a SpriteRenderer with a plain white sprite. Fade it with the renderer's colour (no property block
// needed); spin, count and strength come from GodRays.cs through a MaterialPropertyBlock.
// In Shader Graph: Sprite Unlit target, Blend Additive; Polar Coordinates node -> Sine of (angle * count + spin) ->
// Power -> Multiply by a radial falloff (One Minus the length) -> Multiply by Color.
Shader "JuiceLab/God Rays"
{
    Properties
    {
        [HDR] _RayColor ("Colour", Color) = (0.8, 0.62, 0.3, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.85
        _RayCount ("Ray Count", Range(4, 24)) = 12
        _Spin ("Spin (turns)", Float) = 0
        _Sharpness ("Ray Sharpness", Range(0.5, 8)) = 3
        _Falloff ("Distance Falloff", Range(0.3, 4)) = 1.7
        _Core ("Core Glow", Range(0, 2)) = 0.3

        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        // Additive: light only ever adds. Cheap to blend, and the order it is drawn in does not matter.
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex RaysVertex
            #pragma fragment RaysFragment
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
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RayColor;
                half _Intensity;
                half _RayCount;
                float _Spin;
                half _Sharpness;
                half _Falloff;
                half _Core;
            CBUFFER_END

            Varyings RaysVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 RaysFragment(Varyings input) : SV_Target
            {
                // Centre the UVs: (0,0) in the middle of the quad, 1 at its border.
                float2 p = input.uv * 2.0 - 1.0;
                float distance01 = length(p);
                float angle = atan2(p.y, p.x);

                // Whole numbers of rays, so the pattern has no seam where the angle wraps around.
                float count = round(_RayCount);
                float countB = round(_RayCount * 0.5) + 1.0;
                float spin = _Spin * 6.2831853;

                half raysA = 0.5 + 0.5 * sin(angle * count + spin * count);
                half raysB = 0.5 + 0.5 * sin(angle * countB - spin * countB * 0.7);
                half rays = pow(saturate(raysA * 0.65 + raysB * 0.35), _Sharpness);

                // Fade to nothing at the quad's border, so the quad's square shape never shows.
                half fade = pow(saturate(1.0 - distance01), _Falloff);
                half core = exp(-distance01 * distance01 * 9.0) * _Core;

                half light = (rays * fade + core * fade) * _Intensity * input.color.a;
                return half4(_RayColor.rgb * input.color.rgb * light, light);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
