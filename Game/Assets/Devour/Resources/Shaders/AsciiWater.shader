// Flowing water and waterfalls: glyphs ride along the flow direction (uv.y) and flicker.
// Mesh UVs: u across the stream (0..width in metres), v along the flow (metres).
Shader "Devour/AsciiWater"
{
    Properties
    {
        _BaseColor ("Water glyph colour", Color) = (0.25,0.95,0.9,1)
        _DeepColor ("Deep fill colour", Color) = (0.01,0.06,0.07,1)
        _FoamColor ("Foam colour", Color) = (0.85,1,1,1)
        [NoScaleOffset] _GlyphAtlas ("Glyph Atlas", 2D) = "white" {}
        _GlyphSet ("Glyph Set", Range(0,3)) = 2
        _CellsPerUnit ("Glyphs per metre", Float) = 10
        _FlowSpeed ("Flow speed (m/s)", Float) = 1.2
        _Flicker ("Glyph flicker rate", Float) = 3
        _StreamWidth ("Stream width (m)", Float) = 4
        _Intensity ("Glow", Range(0,8)) = 2.6
        _Sparse ("Sparseness", Range(0,1)) = 0.35
        _Waterfall ("Waterfall mode", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _DeepColor, _FoamColor;
                float _GlyphSet, _CellsPerUnit, _FlowSpeed, _Flicker, _StreamWidth, _Intensity, _Sparse, _Waterfall;
            CBUFFER_END
            #include "AsciiCommon.hlsl"

            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1; float fog:TEXCOORD2; };

            V vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                // gentle surface ripple (not on waterfalls)
                ws.y += (1.0 - _Waterfall) * sin(_Time.y * 2.0 + v.uv.y * 1.3 + v.uv.x * 2.1) * 0.03;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float speed = _FlowSpeed * (1.0 + _Waterfall * 3.0);
                // each column of glyphs moves at its own speed -> reads as flowing streaks
                float colId = floor(i.uv.x * _CellsPerUnit);
                float colSpeed = speed * (0.75 + 0.5 * DevourHash21(float2(colId, 3.1)));
                float2 cell = float2(i.uv.x * _CellsPerUnit, (i.uv.y - _Time.y * colSpeed) * _CellsPerUnit);

                // brightness: moving noise + foam at the banks
                float n = DevourValueNoise(cell * 0.18 + float2(0, _Time.y * 0.5));
                float edge = 1.0 - saturate(min(i.uv.x, _StreamWidth - i.uv.x) / max(_StreamWidth * 0.18, 0.01));
                float lum = saturate(n * 1.1 - _Sparse + edge * 0.55);
                lum = lerp(lum, 0.25 + n * 0.55 * DevourHash21(float2(colId, 9.0)), _Waterfall);

                float flickerSeed = floor(_Time.y * _Flicker + DevourHash21(floor(cell)) * 7.0);
                float ink = SampleGlyph(cell, lum, _GlyphSet, 3.0, flickerSeed);

                float3 glyphCol = lerp(_BaseColor.rgb, _FoamColor.rgb, saturate(edge * 0.8 + _Waterfall * 0.6));
                float3 col = _DeepColor.rgb + glyphCol * ink * _Intensity * (0.35 + lum * 0.65);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
