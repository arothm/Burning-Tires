// Roads, pavements, paint and stone: tiling maps broken up by world-space wear, and rain (surface in Ground.hlsl).
Shader "BurningTires/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metallic, occlusion, -, smoothness", 2D) = "white" {}
        _Noise ("Blotches, patches, cracks, grain", 2D) = "gray" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _BumpScale ("Bump", Float) = 1
        _GlossMapScale ("Smoothness", Float) = 1
        _Wear ("Wear", Range(0, 1)) = 0.5
        _Paint ("Road paint", Range(0, 1)) = 0
        _Porous ("Darkens when wet", Range(0, 1)) = 0.55
        _Puddles ("Puddles", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _BumpScale, _GlossMapScale, _Wear, _Paint, _Porous, _Puddles;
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
            #define CITY_RAWCOLOR
            #define CITY_OWNWET
            #include "CityLit.hlsl"
            #include "Ground.hlsl"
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
            #define CITY_RAWCOLOR
            #define CITY_OWNWET
            #include "CityLit.hlsl"
            #include "Ground.hlsl"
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
            #define CITY_RAWCOLOR
            #define CITY_OWNWET
            #include "CityLit.hlsl"
            #include "Ground.hlsl"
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
            #define CITY_RAWCOLOR
            #define CITY_OWNWET
            #include "CityLit.hlsl"
            #include "Ground.hlsl"
            ENDHLSL
        }
    }
}
