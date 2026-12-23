// Shared passes of the city shaders (Facade, Prop): URP's lighting with our own surface function.
// A shader defines CitySurface(Varyings, bool front, out Surface) and includes this file; the
// pass is chosen with CITY_FORWARD, CITY_SHADOW or CITY_DEPTHNORMALS.
#ifndef BT_CITY_LIT_INCLUDED
#define BT_CITY_LIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    float4 color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    float4 tangentWS  : TEXCOORD3;
    float4 color      : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Surface
{
    float3 albedo, normalTS, emission;
    float metallic, smoothness, occlusion;
};

void CitySurface(Varyings i, out Surface s); // supplied by the shader

// leaves and branches sway: vertex colour g is how loosely a vertex hangs, height does the rest
#if defined(CITY_FOLIAGE)
float3 CitySway(float3 ws, float3 os, float4 color)
{
    float3 root = TransformObjectToWorld(float3(0, 0, 0));
    float t = _Time.y, h = max(0, os.y), phase = dot(root.xz, float2(0.071, 0.053));
    float gust = 0.55 + 0.45 * sin(t * 0.37 + phase * 2.1) * sin(t * 0.23 + phase);
    float bend = h * h * 0.0011 * gust;
    ws.x += sin(t * 0.9 + phase * 6.28) * bend; ws.z += cos(t * 0.7 + phase * 5.1) * bend * 0.7;
    float3 f = sin(t * float3(3.1, 3.7, 2.6) + ws.zxy * 1.7 + phase * 9.0);
    return ws + f * color.g * 0.045 * gust;
}
#endif

Varyings CityVertex(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    #if defined(CITY_FOLIAGE)
    p.positionWS = CitySway(p.positionWS, v.positionOS.xyz, v.color); p.positionCS = TransformWorldToHClip(p.positionWS);
    #endif
    VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = n.normalWS;
    o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = v.uv;
    #if defined(CITY_RAWCOLOR)
    o.color = v.color;
    #else
    o.color = float4(FastSRGBToLinear(v.color.rgb), v.color.a); // stored as 8-bit sRGB
    #endif
    return o;
}

float3 CityNormal(Varyings i, float3 nTS)
{
    float3 bit = i.tangentWS.w * cross(i.normalWS, i.tangentWS.xyz);
    float3 n = mul(nTS, float3x3(i.tangentWS.xyz, bit, i.normalWS)); return dot(n, n) > 1e-6 ? normalize(n) : normalize(i.normalWS); // no tangent at a pole
}

// what is not made for rain itself gets darker and shinier where water lands
#if !defined(CITY_OWNWET)
#include "Rain.hlsl"
void CityWet(Varyings i, inout Surface s)
{
    float wet = _BTWeather.x * lerp(0.35, 1.0, saturate(normalize(i.normalWS).y * 0.8 + 0.2)); if (wet < 0.002) return;
    float dry = 1 - s.smoothness; s.albedo *= 1 - 0.42 * wet * dry * (1 - s.metallic); s.smoothness = lerp(s.smoothness, max(s.smoothness, 0.74), wet * 0.8);
}
#else
void CityWet(Varyings i, inout Surface s) { }
#endif

#if defined(CITY_FORWARD)
float4 CityFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    Surface s;
    CitySurface(i, s); CityWet(i, s);

    InputData d = (InputData)0;
    d.positionWS = i.positionWS;
    d.normalWS = CityNormal(i, s.normalTS);
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    d.preExposureMultiplier = GetPreExposureMultiplier();
    d.bakedGI = EvaluateAmbientProbeSRGB(d.normalWS);
    d.shadowMask = half4(1, 1, 1, 1);

    SurfaceData m = (SurfaceData)0;
    m.albedo = s.albedo;
    m.metallic = s.metallic;
    m.smoothness = s.smoothness;
    m.occlusion = s.occlusion;
    m.emission = s.emission;
    m.alpha = 1;
    m.normalTS = s.normalTS;

    float4 c = UniversalFragmentPBR(d, m, false, true, false, false, true, false, true);
    c.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(c.rgb, i.positionCS));
    return float4(c.rgb, 1);
}
#endif

#if defined(CITY_SHADOW)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection, _LightPosition;
Varyings CityShadowVertex(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p = TransformObjectToWorld(v.positionOS.xyz), n = TransformObjectToWorldNormal(v.normalOS);
    #if defined(CITY_FOLIAGE)
    p = CitySway(p, v.positionOS.xyz, v.color); o.uv = v.uv; o.color = v.color;
    #endif
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - p);
    #else
    float3 l = _LightDirection;
    #endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
    return o;
}
float4 CityShadowFragment(Varyings i) : SV_Target
{
    #if defined(CITY_FOLIAGE)
    CityClip(i.uv);
    #endif
    return 0;
}
#endif

#if defined(CITY_DEPTHNORMALS)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
void CityDepthNormals(Varyings i, out half4 outNormal : SV_Target0)
{
    UNITY_SETUP_INSTANCE_ID(i);
    Surface s;
    CitySurface(i, s); CityWet(i, s);
    outNormal = half4(PackNormalWSToTexture(CityNormal(i, s.normalTS)), 0);
    #if defined(_WRITE_SMOOTHNESS)
    outNormal.a = s.smoothness;
    #endif
}
#endif

#if defined(CITY_DEPTH)
half CityDepth(Varyings i) : SV_Target
{
    #if defined(CITY_FOLIAGE)
    CityClip(i.uv);
    #endif
    return i.positionCS.z;
}
#endif

#endif
