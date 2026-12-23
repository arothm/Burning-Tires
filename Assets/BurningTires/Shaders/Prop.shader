// Street furniture, trims and rooftop equipment in one material: vertex colour is the paint
// (linear rgb), its alpha the finish (below 0.5 paint or plastic, above 0.5 bare metal, rising
// smoothness within each half); one tiling map adds grain, wear and dirt.
Shader "BurningTires/Prop"
{
    Properties
    {
        [MainTexture] _BaseMap ("Grain, wear, dirt", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Bump", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _BumpScale;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" }
            Cull Back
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
            #include "CityLit.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float4 g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);            // R grain, G wear, B dirt
            float4 g2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 0.23 + 0.37);
            float a = saturate(i.color.a);
            float metal = step(0.5, a);
            float smooth = metal > 0 ? (a - 0.5) * 2.0 : a * 2.0;
            float dirt = saturate(g2.b * 1.1 - 0.12);
            float3 c = i.color.rgb * (0.86 + 0.24 * g.r) * (0.94 + 0.12 * g2.r);
            // paint worn through to a duller undercoat, grime in the hollows
            c = lerp(c, dot(c, 0.333) * 0.75, g.g * g2.g * 0.35 * (1 - metal));
            c = lerp(c, c * 0.5 + 0.01, dirt * 0.2);
            s.albedo = c;
            s.metallic = metal * (1.0 - dirt * 0.5);
            s.smoothness = saturate(smooth * (0.78 + 0.35 * g.r) - dirt * 0.22 - g.g * 0.12);
            s.occlusion = 1.0 - dirt * 0.25;
            s.emission = 0;
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex CityShadowVertex
            #pragma fragment CityShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define CITY_SHADOW
            #include "CityLit.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float4 g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);            // R grain, G wear, B dirt
            float4 g2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 0.23 + 0.37);
            float a = saturate(i.color.a);
            float metal = step(0.5, a);
            float smooth = metal > 0 ? (a - 0.5) * 2.0 : a * 2.0;
            float dirt = saturate(g2.b * 1.1 - 0.12);
            float3 c = i.color.rgb * (0.86 + 0.24 * g.r) * (0.94 + 0.12 * g2.r);
            // paint worn through to a duller undercoat, grime in the hollows
            c = lerp(c, dot(c, 0.333) * 0.75, g.g * g2.g * 0.35 * (1 - metal));
            c = lerp(c, c * 0.5 + 0.01, dirt * 0.2);
            s.albedo = c;
            s.metallic = metal * (1.0 - dirt * 0.5);
            s.smoothness = saturate(smooth * (0.78 + 0.35 * g.r) - dirt * 0.22 - g.g * 0.12);
            s.occlusion = 1.0 - dirt * 0.25;
            s.emission = 0;
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma vertex CityVertex
            #pragma fragment CityDepth
            #pragma multi_compile_instancing
            #define CITY_DEPTH
            #include "CityLit.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float4 g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);            // R grain, G wear, B dirt
            float4 g2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 0.23 + 0.37);
            float a = saturate(i.color.a);
            float metal = step(0.5, a);
            float smooth = metal > 0 ? (a - 0.5) * 2.0 : a * 2.0;
            float dirt = saturate(g2.b * 1.1 - 0.12);
            float3 c = i.color.rgb * (0.86 + 0.24 * g.r) * (0.94 + 0.12 * g2.r);
            // paint worn through to a duller undercoat, grime in the hollows
            c = lerp(c, dot(c, 0.333) * 0.75, g.g * g2.g * 0.35 * (1 - metal));
            c = lerp(c, c * 0.5 + 0.01, dirt * 0.2);
            s.albedo = c;
            s.metallic = metal * (1.0 - dirt * 0.5);
            s.smoothness = saturate(smooth * (0.78 + 0.35 * g.r) - dirt * 0.22 - g.g * 0.12);
            s.occlusion = 1.0 - dirt * 0.25;
            s.emission = 0;
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CityVertex
            #pragma fragment CityDepthNormals
            #pragma multi_compile_instancing
            #pragma multi_compile _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define CITY_DEPTHNORMALS
            #include "CityLit.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float4 g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);            // R grain, G wear, B dirt
            float4 g2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * 0.23 + 0.37);
            float a = saturate(i.color.a);
            float metal = step(0.5, a);
            float smooth = metal > 0 ? (a - 0.5) * 2.0 : a * 2.0;
            float dirt = saturate(g2.b * 1.1 - 0.12);
            float3 c = i.color.rgb * (0.86 + 0.24 * g.r) * (0.94 + 0.12 * g2.r);
            // paint worn through to a duller undercoat, grime in the hollows
            c = lerp(c, dot(c, 0.333) * 0.75, g.g * g2.g * 0.35 * (1 - metal));
            c = lerp(c, c * 0.5 + 0.01, dirt * 0.2);
            s.albedo = c;
            s.metallic = metal * (1.0 - dirt * 0.5);
            s.smoothness = saturate(smooth * (0.78 + 0.35 * g.r) - dirt * 0.22 - g.g * 0.12);
            s.occlusion = 1.0 - dirt * 0.25;
            s.emission = 0;
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
        }
            ENDHLSL
        }
    }
}
