// People: every part of a walker in one material (surface in Person.hlsl).
Shader "BurningTires/Person"
{
    Properties
    {
        [MainTexture] _FaceMap ("Face: shade, lips, brows", 2D) = "gray" {}
        [Normal] _FaceNormal ("Face normal", 2D) = "bump" {}
        _FaceMask ("Beard", 2D) = "black" {}
        _ClothMap ("Folds, weave, wear", 2D) = "white" {}
        [Normal] _ClothNormal ("Cloth normal", 2D) = "bump" {}
        _Skin ("Skin", Color) = (0.8,0.6,0.45,1)
        _Top ("Top", Color) = (0.3,0.35,0.4,1)
        _Second ("Second", Color) = (0.8,0.8,0.8,1)
        _Bottom ("Bottom", Color) = (0.1,0.13,0.2,1)
        _Hair ("Hair", Color) = (0.1,0.06,0.04,1)
        _Shoe ("Shoe", Color) = (0.08,0.07,0.06,1)
        _Accent ("Accent", Color) = (0.8,0.8,0.78,1)
        _Iris ("Iris", Color) = (0.2,0.12,0.06,1)
        _Beard ("Beard", Range(0, 1)) = 0
        _Denim ("Denim", Range(0, 1)) = 0
        _Pattern ("0 plain, 1 stripes, 2 check, 3 print, 4 two colours", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Skin, _Top, _Second, _Bottom, _Hair, _Shoe, _Accent, _Iris;
            float _Beard, _Denim, _Pattern;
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
            #include "Person.hlsl"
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
            #include "Person.hlsl"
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
            #include "Person.hlsl"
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
            #include "Person.hlsl"
            ENDHLSL
        }
    }
}
