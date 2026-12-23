// Rain on surfaces. Weather sets: x how wet the world is, y how hard it rains, z unused.
#ifndef BT_RAIN_INCLUDED
#define BT_RAIN_INCLUDED
float4 _BTWeather;

float2 RainHash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

// rings spreading from drops on standing water; returns the slope
float2 RainRipples(float2 p, float t)
{
    float2 s = 0;
    for (int l = 0; l < 2; l++)
    {
        float2 q = p * (l == 0 ? 3.1 : 4.7) + l * 17.3, c = floor(q), f = frac(q) - 0.5; float2 h = RainHash(c); float ph = frac(t * (1.1 + 0.5 * h.x) + h.y);
        float2 d = f - (h - 0.5) * 0.45; float r = length(d) + 1e-4, w = r - ph * 0.42; s += d / r * sin(w * 62.0) * smoothstep(0.07, 0.0, abs(w)) * (1 - ph) * (1 - ph);
    }
    return s;
}
#endif
