// The surface of a person: vertex colour alpha picks what it is (see PedestrianGen), the material
// holds that walker's colours, and two small texture sets add the face, folds, weave and hair.
TEXTURE2D(_FaceMap); SAMPLER(sampler_FaceMap); TEXTURE2D(_FaceNormal); SAMPLER(sampler_FaceNormal); TEXTURE2D(_FaceMask); SAMPLER(sampler_FaceMask);
TEXTURE2D(_ClothMap); SAMPLER(sampler_ClothMap); TEXTURE2D(_ClothNormal); SAMPLER(sampler_ClothNormal);

void CitySurface(Varyings i, out Surface s)
{
    int k = (int)round(i.color.a * 7.0); bool skin = k <= 1, hair = k == 4;
    // cloth: folds at 1.4 per metre with a weave over them; hair: the same map drawn out into strands
    float2 cuv = hair ? i.uv * float2(16.0, 1.1) : i.uv * 1.7;
    float4 c = SAMPLE_TEXTURE2D(_ClothMap, sampler_ClothMap, cuv); float3 cn = UnpackNormalScale(SAMPLE_TEXTURE2D(_ClothNormal, sampler_ClothNormal, cuv), hair ? 0.9 : 0.75);
    float4 w = SAMPLE_TEXTURE2D(_ClothMap, sampler_ClothMap, i.uv * 23.0);
    float4 f = SAMPLE_TEXTURE2D(_FaceMap, sampler_FaceMap, i.uv); float3 fn = UnpackNormalScale(SAMPLE_TEXTURE2D(_FaceNormal, sampler_FaceNormal, i.uv), 1.0); float beard = SAMPLE_TEXTURE2D(_FaceMask, sampler_FaceMask, i.uv).r;
    float ao = i.color.r; float3 a; s.metallic = 0; s.emission = 0; s.normalTS = float3(0, 0, 1); s.occlusion = lerp(0.45, 1.0, ao);
    if (k == 0)
    {
        // r: shade, g: lips and blush, b: brows and lashes
        a = _Skin.rgb * lerp(0.55, 1.12, f.r); a = lerp(a, a * float3(0.95, 0.5, 0.5), saturate(f.g)); a = lerp(a, _Hair.rgb * 0.45 + a * 0.12, saturate(f.b)); a = lerp(a, _Hair.rgb * 0.5 + a * 0.3, beard * _Beard);
        s.normalTS = fn; s.smoothness = 0.4 + 0.12 * f.g - 0.15 * beard * _Beard;
    }
    else if (k == 1) { a = _Skin.rgb * lerp(0.86, 1.04, c.b); s.smoothness = 0.38; }
    else if (k == 2 || k == 3)
    {
        a = k == 2 ? _Top.rgb : _Bottom.rgb; float2 u = i.uv;
        if (k == 2)
        {
            float2 e = max(fwidth(u) * 1.5, 0.0004);
            float stripe = smoothstep(-e.y, e.y, 0.011 - abs(frac(u.y / 0.052) - 0.5) * 0.052);
            float2 q = abs(frac(u / 0.074) - 0.5) * 0.074; float plaid = (q.x < 0.016 ? 0.45 : 0.0) + (q.y < 0.016 ? 0.45 : 0.0);
            float2 pr = (u - float2(0, 1.29)); float d = length(pr); float badge = (1 - smoothstep(0.062 - e.x, 0.062 + e.x, d)) * smoothstep(0.05 - e.x, 0.05 + e.x, d) + (1 - smoothstep(0.0, 2 * e.y, abs(pr.y + pr.x * 0.6) - 0.009)) * step(d, 0.05);
            float yoke = smoothstep(-e.y, e.y, u.y - 1.3);
            float t = _Pattern < 0.5 ? 0 : _Pattern < 1.5 ? stripe : _Pattern < 2.5 ? plaid : _Pattern < 3.5 ? badge : yoke;
            a = lerp(a, _Second.rgb, saturate(t));
        }
        else a = lerp(a, a * 1.7 + 0.035, _Denim * i.color.g * (0.4 + 0.6 * c.b));
        // folds shade the cloth, the weave breaks it up, wear lightens the raised parts
        a *= lerp(0.72, 1.08, c.r) * lerp(0.88, 1.06, w.g); if (k == 3) a *= lerp(1, lerp(0.75, 1.2, w.b), _Denim);
        s.normalTS = cn; s.smoothness = 0.16 + 0.1 * c.r;
    }
    else if (k == 4) { a = _Hair.rgb * lerp(0.4, 1.3, c.g * 0.6 + c.r * 0.4); s.normalTS = cn; s.smoothness = 0.3 + 0.1 * c.g; s.occlusion *= 0.7; }
    else if (k == 5) { a = _Shoe.rgb * lerp(0.75, 1.1, w.r); s.normalTS = float3(cn.xy * 0.4, 1); s.smoothness = 0.42 + 0.15 * w.b; }
    else if (k == 6)
    {
        float r = length(i.uv), e = fwidth(r); a = lerp(float3(0.74, 0.7, 0.67), float3(0.55, 0.3, 0.27), smoothstep(0.62, 1.0, r) * 0.6);
        float3 iris = _Iris.rgb * lerp(0.6, 1.5, smoothstep(0.16, 0.42, r)); a = lerp(a, iris * 0.5, 1 - smoothstep(0.47 - e, 0.47 + e, r)); a = lerp(a, iris, 1 - smoothstep(0.42 - e, 0.42 + e, r)); a = lerp(a, 0.01, 1 - smoothstep(0.17 - e, 0.17 + e, r));
        a *= lerp(1, 0.45, smoothstep(0.1, 0.7, i.uv.y)); s.smoothness = 0.92; s.occlusion = 0.8;
    }
    else { a = _Accent.rgb * lerp(0.78, 1.06, w.g) * lerp(0.85, 1.05, c.r); s.normalTS = float3(cn.xy * 0.5, 1); s.smoothness = 0.3; }
    s.albedo = a * lerp(0.6, 1.0, ao); s.normalTS = normalize(s.normalTS);
    #if defined(CITY_FORWARD)
    if (skin)
    {
        // light that enters the skin and comes out red past the edge of the shadow
        Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float d = dot(normalize(i.normalWS), l.direction);
        s.emission = a * float3(1.0, 0.32, 0.16) * l.color * (saturate((d + 0.35) / 1.35) - saturate(d)) * 0.42 * l.shadowAttenuation;
    }
    #endif
}
