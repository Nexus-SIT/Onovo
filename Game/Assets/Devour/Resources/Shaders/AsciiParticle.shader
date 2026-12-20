// Glyph particles (sparks, blood, devour streams, rain, waterfall mist, fireflies).
// Uses the particle system's texture-sheet animation over the 16x4 glyph atlas. Additive.
Shader "Devour/AsciiParticle"
{
    Properties
    {
        [NoScaleOffset] _GlyphAtlas ("Glyph Atlas", 2D) = "white" {}
        _Intensity ("Intensity", Range(0,10)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
            CBUFFER_END
            TEXTURE2D(_GlyphAtlas); SAMPLER(sampler_GlyphAtlas);

            struct A { float4 positionOS:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float ink = SAMPLE_TEXTURE2D(_GlyphAtlas, sampler_GlyphAtlas, i.uv).r;
                return half4(i.color.rgb * i.color.a * ink * _Intensity, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
