// Juice Lab: a band of light that sweeps across a sprite. Hand written for URP 2D, SRP Batcher compatible.
//
// How it works, in three lines:
//   1. Each pixel gets a place along a slanted line across the sprite (its U plus a share of its V).
//   2. _Shine moves a band along that line, from just before the sprite (0) to just after it (1).
//   3. Pixels inside the band get the shine colour added, times the sprite's alpha, so it never leaks outside the shape.
//
// Driven per renderer through a MaterialPropertyBlock (see ShineSweep.cs).
// In Shader Graph: Sprite Unlit target; UV -> (U + V * Slant) -> Subtract the Shine position -> Absolute ->
// Smoothstep(Width, 0) -> Multiply by Color and sprite alpha -> Add to Base Color.
Shader "JuiceLab/Sprite Shine"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Shine ("Shine Position (0 before, 1 after)", Range(0, 1)) = 0
        _ShineWidth ("Shine Width", Range(0.02, 0.6)) = 0.22
        _ShineSlant ("Shine Slant", Range(-1, 1)) = 0.5
        [HDR] _ShineColor ("Shine Colour", Color) = (1, 1, 1, 0.85)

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

            #pragma vertex ShineVertex
            #pragma fragment ShineFragment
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
                half4 _ShineColor;
                half _Shine;
                half _ShineWidth;
                half _ShineSlant;
            CBUFFER_END

            Varyings ShineVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 ShineFragment(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;

                // Where this pixel is along the slanted sweep line, 0 to 1 across the sprite.
                half along = (input.uv.x + input.uv.y * _ShineSlant) / (1.0 + abs(_ShineSlant));

                // The band's centre: starts one width before the sprite, ends one width after it.
                half centre = lerp(-_ShineWidth, 1.0 + _ShineWidth, _Shine);

                // 1 in the middle of the band, 0 at its borders, with soft sides.
                half band = saturate(1.0 - abs(along - centre) / _ShineWidth);
                band = band * band * (3.0 - 2.0 * band);

                sprite.rgb += _ShineColor.rgb * band * _ShineColor.a;
                return sprite;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
