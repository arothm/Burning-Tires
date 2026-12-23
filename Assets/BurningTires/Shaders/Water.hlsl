#include "Rain.hlsl"
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
float4 _BTSkyLow, _BTSkyHigh; float _BTSkyWater; // the sky for settings without reflections (DayNight, GraphicsOptions)

void CitySurface(Varyings i, out Surface s)
{
    float2 uv = i.uv; float t = _Time.y; float3 to = _WorldSpaceCameraPos - i.positionWS; float far = length(to);
    // two layers drifting across each other and a slow swell; they calm down far away, where they would only flicker
    float calm = _BumpScale * lerp(1.0, 0.25, saturate(far / 260.0));
    float3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv - frac(_Flow.xy * t)), calm);
    float3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv.yx * 2.63 - frac(_Flow.zw * t * 2.63)), calm * 0.7);
    float3 c = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv * 0.21 + frac(_Flow.zw * t * 0.35)), calm * 0.5);
    float3 n = float3(a.xy + b.yx + c.xy, a.z * b.z * c.z);
    // from above you look into the water, from the side at its surface
    float down = saturate(to.y / max(far, 0.01)); s.albedo = lerp(_Far.rgb, _BaseColor.rgb, smoothstep(0.05, 0.7, down)) * (1 + 0.5 * (a.x + c.y));
    #if defined(CITY_FORWARD) || defined(CITY_DEPTHNORMALS)
    float near = saturate(1 - far / 45.0); if (_BTWeather.y > 0.01 && near > 0) n.xy += RainRipples(i.positionWS.xz, t) * 0.25 * _BTWeather.y * near;
    #endif
    s.metallic = 0; s.occlusion = 1; s.emission = 0; s.smoothness = _Smoothness; s.normalTS = normalize(n);
    #if defined(CITY_FORWARD)
    if (_BTSkyWater > 0.5)
    {
        float3 v = to / max(far, 0.01), w = CityNormal(i, s.normalTS), r = reflect(-v, w); float up = saturate(abs(r.y));
        float edge = 1 - saturate(dot(w, v)), e2 = edge * edge; float3 sky = lerp(_BTSkyLow.rgb, _BTSkyHigh.rgb, pow(up, 0.48));
        s.emission = sky * (0.02 + 0.75 * e2 * e2 * edge) + s.albedo * EvaluateAmbientProbeSRGB(w); s.occlusion = 0; // in place of the probe's
    }
    #endif
}
