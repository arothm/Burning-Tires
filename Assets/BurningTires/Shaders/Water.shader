// The river, the lake and the sea: moving ripples over deep water that keeps a colour of its own
// even where nothing is reflected (surface in Water.hlsl).
Shader "BurningTires/Water"
{
    Properties
    {
        _BumpMap ("Ripples", 2D) = "bump" {}
        [MainColor] _BaseColor ("Water, seen from above", Color) = (0.2, 0.3, 0.3, 1)
        _Far ("Water, seen from the side", Color) = (0.12, 0.2, 0.22, 1)
        _BumpScale ("Ripples", Float) = 0.6
        _Smoothness ("Gloss", Range(0, 1)) = 0.93
        _Flow ("Current (x, y), second layer (z, w)", Vector) = (0.02, 0.004, -0.008, 0.013)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Far, _Flow;
            float _BumpScale, _Smoothness;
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
            #include "Water.hlsl"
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
            #include "Water.hlsl"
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
            #include "Water.hlsl"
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
            #include "Water.hlsl"
            ENDHLSL
        }
    }
}
