// Night sky: dark gradient, sparse twinkling star glyphs, a glyph moon and faint mist bands.
Shader "Devour/AsciiSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.0,0.005,0.015,1)
        _HorizonColor ("Horizon", Color) = (0.03,0.05,0.07,1)
        _GlowColor ("Horizon glow", Color) = (0.03,0.07,0.1,1)
        _StarColor ("Stars", Color) = (0.7,0.8,1,1)
        _MoonDir ("Moon direction", Vector) = (-0.4,0.45,0.8,0)
        _MoonColor ("Moon", Color) = (0.9,0.85,0.7,1)
        [NoScaleOffset] _GlyphAtlas ("Glyph Atlas", 2D) = "white" {}
        _Rain ("Rain amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor, _HorizonColor, _GlowColor, _StarColor, _MoonDir, _MoonColor;
                float _Rain;
            CBUFFER_END
            #include "AsciiCommon.hlsl"

            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(h * 2.2));
                col += _GlowColor.rgb * pow(saturate(1.0 - abs(h) * 4.0), 3.0) * (1.0 - _Rain * 0.7);

                // stars: spherical glyph grid, very sparse
                float2 sph = float2(atan2(d.x, d.z) / 6.2831853 + 0.5, asin(clamp(h, -1, 1)) / 3.14159 + 0.5);
                float2 cell = sph * float2(260.0, 130.0);
                float r = DevourHash21(floor(cell));
                float twinkle = 0.6 + 0.4 * sin(_Time.y * (1.0 + r * 3.0) + r * 40.0);
                float starLum = step(0.985, r) * twinkle * saturate(h * 6.0) * (1.0 - _Rain);
                float ink = SampleGlyph(cell, starLum * 0.6, 0, 0, 0);
                col += _StarColor.rgb * ink * 1.5;

                // moon drawn from glyphs
                float3 md = normalize(_MoonDir.xyz);
                float m = dot(d, md);
                float moonDisc = smoothstep(0.9985, 0.9992, m);
                float2 mcell = sph * float2(900.0, 450.0);
                float moonInk = SampleGlyph(mcell, moonDisc * 0.95, 1, 2.0, 5.0);
                col += _MoonColor.rgb * (moonInk * 2.0 + moonDisc * 0.08) * (1.0 - _Rain * 0.85);
                col += _MoonColor.rgb * pow(saturate(m), 120.0) * 0.12;

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
