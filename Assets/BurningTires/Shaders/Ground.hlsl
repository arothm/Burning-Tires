#include "Rain.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap); TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

// Roads carry the distance from the middle and the lane width in their vertex colour (b = 0).
void CitySurface(Varyings i, out Surface s)
{
    float2 uv = i.uv * _BaseMap_ST.xy, w = i.positionWS.xz; float up = saturate(normalize(i.normalWS).y);
    float4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv), m = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv); float3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
    float4 far = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * 0.0083), mid = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w * 0.041 + 0.37);
    float3 a = b.rgb * _BaseColor.rgb; float sm = m.a * _GlossMapScale, h = b.g;
    // large and small blotches keep the tiling from showing
    float blot = far.r * 0.55 + mid.r * 0.45; a *= lerp(1.0, lerp(0.72, 1.24, blot), 0.4 + 0.6 * _Wear); sm *= lerp(1.12, 0.86, blot);
    float road = 1 - step(0.5, i.color.b);
    if (_Paint < 0.5)
    {
        // resurfaced stretches, then cracks filled with tar in the old parts
        float patch = smoothstep(0.60, 0.615, far.g) * _Wear; a *= lerp(1, 0.68, patch * road); n.xy *= lerp(1, 0.75, patch * road);
        float crack = mid.b * smoothstep(0.42, 0.62, far.r) * _Wear * (1 - patch) * road; a *= lerp(1, 0.32, crack); sm = lerp(sm, 0.55, crack);
        // tyres polish and darken two tracks in every lane; oil drips between them
        float lane = max(i.color.g * 8.0, 0.5), off = abs(i.color.r - 0.5) * 32.0, x = (frac(off / lane) - 0.5) * lane; float track = road * exp(-pow((abs(x) - 0.82) / 0.3, 2)), oil = road * exp(-pow(x / 0.32, 2)) * smoothstep(0.35, 0.8, mid.g);
        a *= 1 - 0.17 * track - 0.3 * oil; sm = saturate(sm + 0.1 * track + 0.16 * oil); n.xy *= 1 - 0.35 * track;
        float edge = road * smoothstep(0.5, 0.0, abs(frac(off / lane + 0.5) - 0.5) * lane); a = lerp(a, a * float3(1.16, 1.12, 1.04), edge * 0.5);
    }
    else
    {
        // worn paint shows the road under it
        float worn = smoothstep(0.38, 0.72, mid.a * 0.5 + mid.r * 0.3 + far.g * 0.35) * _Wear; a = lerp(a, float3(0.078, 0.077, 0.075), worn * 0.85); a *= lerp(0.8, 1.05, mid.a); sm = lerp(0.42, 0.22, worn);
    }
    float wet = _BTWeather.x; s.occlusion = m.g;
    if (wet > 0.002)
    {
        float ex = smoothstep(0.35, 0.9, up); a *= lerp(1, 1 - _Porous * 0.75, wet * ex); sm = lerp(sm, 0.72, wet * ex);
        // water stands in the low places of the noise and in the surface's own pores
        float low = far.r * 0.62 + mid.g * 0.3 + (1 - h) * 0.08, line_ = lerp(0.82, 0.5, wet); float pud = smoothstep(line_, line_ + 0.07, low) * _Puddles * smoothstep(0.985, 0.997, up) * smoothstep(0.15, 0.5, wet);
        a *= lerp(1, 0.55, pud); sm = lerp(sm, 0.97, pud); n = lerp(n, float3(0, 0, 1), pud * 0.96); s.occlusion = lerp(s.occlusion, 1, pud);
        #if defined(CITY_FORWARD) || defined(CITY_DEPTHNORMALS)
        float near = saturate(1 - distance(_WorldSpaceCameraPos, i.positionWS) / 45.0); if (_BTWeather.y > 0.01 && near > 0) n.xy += RainRipples(w, _Time.y) * (0.22 * pud + 0.035 * wet) * _BTWeather.y * near;
        #endif
    }
    s.albedo = a; s.metallic = m.r * (1 - _Paint); s.smoothness = saturate(sm); s.normalTS = normalize(n); s.emission = 0;
}
