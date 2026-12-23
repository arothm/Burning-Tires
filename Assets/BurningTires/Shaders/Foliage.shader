// Leaves, needles, fronds, grass and bark: cut out by the texture's alpha, swaying in the wind,
// with sunlight shining through. Normals point out of the crown, so a tree is lit as one mass.
Shader "BurningTires/Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap ("Leaves (alpha: shape)", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Tint ("Shade", Color) = (1, 1, 1, 1)
        _Tint2 ("Light shade", Color) = (1, 1, 1, 1)
        _Cutoff ("Cutoff", Range(0, 1)) = 0.4
        _Smoothness ("Smoothness", Range(0, 1)) = 0.35
        _Through ("Light through", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _Tint, _Tint2;
            float _Cutoff, _Smoothness, _Through;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CityVertex
            #pragma fragment CityFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #define CITY_FORWARD
            #define CITY_FOLIAGE
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            void CityClip(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy).a - _Cutoff); }
            #include "CityLit.hlsl"

        void CitySurface(Varyings i, out Surface s)
        {
            float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy);
            #if !defined(CITY_NOCLIP)
            clip(t.a - _Cutoff);
            #endif
            // r: this leaf's shade of the season's colour, b: light that reaches this part of the crown
            float3 c = t.rgb * lerp(_Tint.rgb, _Tint2.rgb, i.color.r);
            float hue = frac(dot(floor(TransformObjectToWorld(float3(0, 0, 0)).xz * 0.37), float2(0.317, 0.713)));
            c *= lerp(float3(0.86, 0.9, 0.8), float3(1.12, 1.06, 1.0), hue);
            s.albedo = c * lerp(0.55, 1.0, i.color.b);
            s.metallic = 0; s.smoothness = _Smoothness; s.occlusion = lerp(0.35, 1.0, i.color.b);
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * _BaseMap_ST.xy), 1.0);
            s.emission = 0;
            #if defined(CITY_FORWARD)
            // sun shining through the leaves
            Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
            float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float through = pow(saturate(dot(v, -l.direction)), 3.0) * 0.9 + saturate(-dot(normalize(i.normalWS), l.direction)) * 0.35;
            s.emission = c * float3(1.15, 1.25, 0.55) * l.color * (through * l.shadowAttenuation * _Through * i.color.b);
            #endif
        }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex CityShadowVertex
            #pragma fragment CityShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define CITY_SHADOW
            #define CITY_FOLIAGE
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            void CityClip(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy).a - _Cutoff); }
            #include "CityLit.hlsl"

        void CitySurface(Varyings i, out Surface s)
        {
            float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy);
            #if !defined(CITY_NOCLIP)
            clip(t.a - _Cutoff);
            #endif
            // r: this leaf's shade of the season's colour, b: light that reaches this part of the crown
            float3 c = t.rgb * lerp(_Tint.rgb, _Tint2.rgb, i.color.r);
            float hue = frac(dot(floor(TransformObjectToWorld(float3(0, 0, 0)).xz * 0.37), float2(0.317, 0.713)));
            c *= lerp(float3(0.86, 0.9, 0.8), float3(1.12, 1.06, 1.0), hue);
            s.albedo = c * lerp(0.55, 1.0, i.color.b);
            s.metallic = 0; s.smoothness = _Smoothness; s.occlusion = lerp(0.35, 1.0, i.color.b);
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * _BaseMap_ST.xy), 1.0);
            s.emission = 0;
            #if defined(CITY_FORWARD)
            // sun shining through the leaves
            Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
            float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float through = pow(saturate(dot(v, -l.direction)), 3.0) * 0.9 + saturate(-dot(normalize(i.normalWS), l.direction)) * 0.35;
            s.emission = c * float3(1.15, 1.25, 0.55) * l.color * (through * l.shadowAttenuation * _Through * i.color.b);
            #endif
        }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex CityVertex
            #pragma fragment CityDepth
            #pragma multi_compile_instancing
            #define CITY_DEPTH
            #define CITY_FOLIAGE
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            void CityClip(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy).a - _Cutoff); }
            #include "CityLit.hlsl"

        void CitySurface(Varyings i, out Surface s)
        {
            float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy);
            #if !defined(CITY_NOCLIP)
            clip(t.a - _Cutoff);
            #endif
            // r: this leaf's shade of the season's colour, b: light that reaches this part of the crown
            float3 c = t.rgb * lerp(_Tint.rgb, _Tint2.rgb, i.color.r);
            float hue = frac(dot(floor(TransformObjectToWorld(float3(0, 0, 0)).xz * 0.37), float2(0.317, 0.713)));
            c *= lerp(float3(0.86, 0.9, 0.8), float3(1.12, 1.06, 1.0), hue);
            s.albedo = c * lerp(0.55, 1.0, i.color.b);
            s.metallic = 0; s.smoothness = _Smoothness; s.occlusion = lerp(0.35, 1.0, i.color.b);
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * _BaseMap_ST.xy), 1.0);
            s.emission = 0;
            #if defined(CITY_FORWARD)
            // sun shining through the leaves
            Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
            float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float through = pow(saturate(dot(v, -l.direction)), 3.0) * 0.9 + saturate(-dot(normalize(i.normalWS), l.direction)) * 0.35;
            s.emission = c * float3(1.15, 1.25, 0.55) * l.color * (through * l.shadowAttenuation * _Through * i.color.b);
            #endif
        }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CityVertex
            #pragma fragment CityDepthNormals
            #pragma multi_compile_instancing
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define CITY_DEPTHNORMALS
            #define CITY_FOLIAGE
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            void CityClip(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy).a - _Cutoff); }
            #include "CityLit.hlsl"

        void CitySurface(Varyings i, out Surface s)
        {
            float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy);
            #if !defined(CITY_NOCLIP)
            clip(t.a - _Cutoff);
            #endif
            // r: this leaf's shade of the season's colour, b: light that reaches this part of the crown
            float3 c = t.rgb * lerp(_Tint.rgb, _Tint2.rgb, i.color.r);
            float hue = frac(dot(floor(TransformObjectToWorld(float3(0, 0, 0)).xz * 0.37), float2(0.317, 0.713)));
            c *= lerp(float3(0.86, 0.9, 0.8), float3(1.12, 1.06, 1.0), hue);
            s.albedo = c * lerp(0.55, 1.0, i.color.b);
            s.metallic = 0; s.smoothness = _Smoothness; s.occlusion = lerp(0.35, 1.0, i.color.b);
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * _BaseMap_ST.xy), 1.0);
            s.emission = 0;
            #if defined(CITY_FORWARD)
            // sun shining through the leaves
            Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
            float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float through = pow(saturate(dot(v, -l.direction)), 3.0) * 0.9 + saturate(-dot(normalize(i.normalWS), l.direction)) * 0.35;
            s.emission = c * float3(1.15, 1.25, 0.55) * l.color * (through * l.shadowAttenuation * _Through * i.color.b);
            #endif
        }
            ENDHLSL
        }
    }
}
