// The main material of the game: every solid surface is drawn as lit glyphs.
// Glyph density follows lighting, glyph colour follows the surface colour.
Shader "Devour/AsciiSurface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        [NoScaleOffset] _GlyphAtlas ("Glyph Atlas", 2D) = "white" {}
        [NoScaleOffset] _BaseMap ("Colour texture (optional)", 2D) = "white" {}
        _GlyphSet ("Glyph Set (0 classic,1 strokes,2 digits,3 foliage)", Range(0,3)) = 0
        _CellsPerUnit ("Glyphs per metre", Float) = 24
        _CellAspect ("Glyph aspect (x stretch)", Float) = 1
        _Triplanar ("Grid: 0 UV, 1 world triplanar, 2 rest-pose triplanar (skinned)", Float) = 0
        [Toggle] _UseVertexColor ("Multiply vertex colour", Float) = 0
        _Jitter ("Glyph variety", Range(0,4)) = 1.5
        _GlyphGain ("Glyph brightness", Range(0,6)) = 2.2
        _FillAmount ("Solid fill under glyphs", Range(0,1)) = 0.06
        _LumScale ("Light -> density scale", Range(0,3)) = 1.1
        _LumBias ("Density bias", Range(-1,1)) = 0.05
        _LumNoise ("Brightness noise", Range(0,1)) = 0
        _LumMax ("Max glyph density", Range(0,1)) = 1
        _Ambient ("Ambient", Color) = (0.08,0.09,0.12,1)
        _RimColor ("Rim light", Color) = (0.25,0.3,0.4,1)
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _Wind ("Wind sway (foliage)", Range(0,1)) = 0
        _Wet ("Rain wetness", Range(0,1)) = 0
        _Dissolve ("Dissolve into glyphs", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float _GlyphSet;
            float _CellsPerUnit;
            float _CellAspect;
            float _Triplanar;
            float _UseVertexColor;
            float _Jitter;
            float _GlyphGain;
            float _FillAmount;
            float _LumScale;
            float _LumBias;
            float _LumNoise;
            float _LumMax;
            float4 _Ambient;
            float4 _RimColor;
            float4 _EmissionColor;
            float _Wind;
            float _Wet;
            float _Dissolve;
            float _Cull;
        CBUFFER_END

        // Global, set by the weather system.
        float4 _DevourWindParams; // xyz direction*strength, w time

        float3 ApplyWind(float3 positionWS, float heightFactor)
        {
            float t = _Time.y * 1.7;
            float phase = dot(positionWS.xz, float2(0.37, 0.21));
            float sway = sin(t + phase) * 0.6 + sin(t * 2.3 + phase * 1.7) * 0.25;
            float3 dir = float3(0.8, 0, 0.6) * (1.0 + _DevourWindParams.w);
            return positionWS + dir * sway * _Wind * heightFactor * 0.35;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AsciiCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                float3 restPos    : TEXCOORD2;   // bind-pose position (baked on import)
                float3 restNrm    : TEXCOORD3;   // bind-pose normal
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float4 color      : TEXCOORD3;
                float4 fogAndVertexLight : TEXCOORD4; // x fog, yzw vertex lights
                float  instanceSeed : TEXCOORD5;
                float3 restPos : TEXCOORD6;
                float3 restNrm : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                ws = ApplyWind(ws, v.color.a);
                o.positionWS = ws;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.color = v.color;
                o.restPos = v.restPos;
                o.restNrm = v.restNrm;
                float3 origin = TransformObjectToWorld(float3(0,0,0));
                o.instanceSeed = frac(dot(origin, float3(0.131, 0.071, 0.173)) * 7.0);
                o.fogAndVertexLight.x = ComputeFogFactor(o.positionCS.z);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    o.fogAndVertexLight.yzw = VertexLighting(ws, o.normalWS);
                #endif
                return o;
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS) * (isFront ? 1.0 : -1.0);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);

                float3 albedo = _BaseColor.rgb;
                if (_UseVertexColor > 0.5) albedo *= i.color.rgb;
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                // tiny per-object hue variation keeps instanced grass and leaves from looking cloned
                albedo *= 0.9 + 0.2 * i.instanceSeed;

                // ---- lighting ----
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = viewDir;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                float ndl = saturate(dot(n, mainLight.direction) * 0.8 + 0.2);
                float3 light = mainLight.color * ndl * mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                {
                    Light l = GetAdditionalLight(li, i.positionWS, half4(1,1,1,1));
                    light += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.7 + 0.3);
                }
                #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    light += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.7 + 0.3);
                LIGHT_LOOP_END
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                light += i.fogAndVertexLight.yzw;
                #endif

                float rim = pow(1.0 - saturate(dot(n, viewDir)), 3.0);
                light += _Ambient.rgb + _RimColor.rgb * rim;
                light *= 1.0 - _Wet * 0.25;

                // ---- glyph grid ----
                float2 cell = (_Triplanar > 1.5)
                    ? TriplanarCell(i.restPos, normalize(i.restNrm + 1e-5), _CellsPerUnit)   // glyphs glued to the cloth
                    : (_Triplanar > 0.5)
                        ? TriplanarCell(i.positionWS, n, _CellsPerUnit)
                        : i.uv * _CellsPerUnit;
                cell.x *= _CellAspect;

                float lum = Luminance(light) * _LumScale + _LumBias;
                // break up large flat areas (terrain) so the glyph grid never looks like a uniform pattern
                float patch = DevourValueNoise(cell * 0.09) * 0.65 + DevourValueNoise(cell * 0.31 + 7.0) * 0.35;
                lum = min(saturate(lum * lerp(1.0, patch * 1.7, _LumNoise)), _LumMax);
                float seed = (_Wet > 0.01) ? floor(_Time.y * 6.0) * _Wet : 0.0; // rain makes glyphs shimmer
                float ink = SampleGlyph(cell, lum, _GlyphSet, _Jitter, seed);

                // dissolve: cells drop out one by one (death / devour effect)
                float cellRand = DevourHash21(floor(cell) + 17.0);
                clip(cellRand - _Dissolve * 1.02);

                float3 glyphCol = albedo * (light * _GlyphGain + 0.05);
                float3 col = glyphCol * ink + albedo * light * _FillAmount + _EmissionColor.rgb * (0.35 + ink);

                col = MixFog(col, i.fogAndVertexLight.x);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; };

            V vertShadow(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                float3 ws = ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.color.a);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - ws);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, ld));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }
            half4 fragShadow(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing
            struct A { float4 positionOS:POSITION; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; };
            V vertDepth(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                V o;
                o.positionCS = TransformWorldToHClip(ApplyWind(TransformObjectToWorld(v.positionOS.xyz), v.color.a));
                return o;
            }
            half4 fragDepth(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
