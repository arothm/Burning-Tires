// Building walls. The base texture holds a grid of window bays with a glass mask; behind the
// glass the shader traces a furnished room per bay (interior mapping), with blinds, curtains and
// lamps, so windows have real depth by day and at night. Vertex colour tints the wall per
// building (rgb) and seeds its rooms (a).
Shader "BurningTires/Facade"
{
    Properties
    {
        [MainTexture] _BaseMap ("Bays", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MaskMap ("Metal, occlusion, glass, smoothness", 2D) = "white" {}
        _BumpScale ("Bump", Float) = 1
        _Smoothness ("Smoothness", Range(0,1)) = 1
        [HDR] _EmissionColor ("Room lights (time of day)", Color) = (0,0,0,1)
        _BaySize ("Bay size (m)", Vector) = (3, 3.2, 0, 0)
        _RoomBays ("Room size (bays)", Vector) = (1, 1, 0, 0)
        _RoomDepth ("Room depth (m)", Float) = 5
        _LitShare ("Rooms lit at night", Range(0,1)) = 0.42
        _CoolShare ("Cool lights", Range(0,1)) = 0.3
        _Blinds ("Windows with blinds", Range(0,1)) = 0.3
        _LampGain ("Lamp brightness", Float) = 1
        _DayGlow ("Rooms by day", Float) = 0.16
        _GlassTint ("Glass mirror colour, strength", Color) = (0.2, 0.22, 0.24, 0.3)
        _Shop ("Shop interior", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _EmissionColor, _BaySize, _RoomBays;
            float4 _GlassTint;
            float _BumpScale, _Smoothness, _RoomDepth, _LitShare, _CoolShare, _Blinds, _LampGain, _DayGlow, _Shop;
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
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

        float H1(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

        // A room behind the glass: the view ray is followed into a box the size of the bay (or of
        // the whole shop front) and shaded by the wall it reaches. Costs no geometry or textures.
        float3 Room(float2 cell, float2 f, float2 size, float3 d, float seed, float lod, out float lit)
        {
            float h0 = H1(cell + seed * 71.7), h1 = H1(cell * 1.7 + 11.3 + seed * 13.1), h2 = H1(cell * 2.3 + 5.9 + seed * 37.0);
            float depth = _RoomDepth * (0.75 + 0.5 * h1);
            lit = step(h0, _LitShare);
            float3 p = float3(f * size, 0);
            d.z = max(d.z, 0.05);
            float3 inv = 1.0 / (abs(d) + 1e-4);
            float tx = (d.x > 0 ? size.x - p.x : p.x) * inv.x;
            float ty = (d.y > 0 ? size.y - p.y : p.y) * inv.y;
            float tz = depth * inv.z;
            float t = min(tx, min(ty, tz));
            float3 q = p + d * t;              // the point the ray reaches, in metres
            // paint and floor
            float3 wall = lerp(float3(0.62, 0.58, 0.52), lerp(float3(0.5, 0.55, 0.6), float3(0.66, 0.5, 0.36), h2), h1 * 0.8);
            float3 c = wall;
            float light = 1.0;
            if (ty < tx && ty < tz) { c = d.y > 0 ? 0.75 : lerp(float3(0.3, 0.2, 0.13), float3(0.28, 0.28, 0.3), step(0.5, h2)); light = d.y > 0 ? 0.8 : 0.75; }
            else if (tz <= tx)
            {
                // back wall: a door, a picture or shelves
                float2 b = q.xy / size;
                float door = step(abs(b.x - (0.2 + 0.6 * h2)), 0.13) * step(b.y, 0.68);
                c = lerp(c, wall * 0.45, door);
                float2 g = float2(b.x * 5.0, b.y * 6.0);
                float shelf = step(0.55, h1) * step(0.25, b.y) * step(b.y, 0.85) * (1.0 - door);
                c = lerp(c, lerp(float3(0.5, 0.2, 0.15), float3(0.18, 0.3, 0.42), H1(floor(g * float2(3, 1)) + cell)) * (0.5 + 0.7 * step(0.12, frac(g.y))), shelf * 0.8);
                light = 0.8;
            }
            else light = 0.65;
            // furniture: a dark block standing on the floor part of the way in
            {
                float zt = depth * (0.35 + 0.25 * h2) * inv.z;
                float3 w = p + d * zt;
                float a = 0.12 + 0.3 * h1, b = a + 0.3 + 0.25 * h2;
                float top = 0.75 + 0.5 * H1(cell + 3.3);
                if (zt < t && w.x > a * size.x && w.x < b * size.x && w.y < top) { c = lerp(float3(0.2, 0.15, 0.1), float3(0.12, 0.13, 0.16), h0); light = 0.6; q = w; }
            }
            // the ceiling light: brighter near it, darker in the far corners
            float2 lp = float2(size.x * 0.5, depth * 0.45);
            float fall = 1.0 / (1.0 + 0.22 * dot(q.xz - lp, q.xz - lp) + 0.1 * (size.y - q.y) * (size.y - q.y));
            float lamp = (ty < tx && ty < tz && d.y > 0) ? smoothstep(0.55, 0.35, abs(q.x - lp.x)) * smoothstep(0.3, 0.2, abs(q.z - lp.y)) : 0;
            float3 warm = lerp(float3(1.0, 0.72, 0.42), float3(1.0, 0.86, 0.66), h1);
            float3 tone = lerp(warm, float3(0.86, 0.94, 1.0), step(1.0 - _CoolShare, h2));
            float3 inside = c * light * fall * 1.7 * tone + lamp * 2.2 * tone;
            // no two rooms are lit alike: from a bedside lamp to a full ceiling
            float level = H1(cell * 3.1 + 7.7 + seed); lit *= lerp(0.16, 1.15, level * level) + _Shop * 0.6;
            if (_Shop > 0.5)
            {
                // a shop: goods on shelves along every wall, a counter, rails of lights
                bool onSide = tx <= tz && tx < ty;
                float along = onSide ? q.z : q.x;
                // about half the shops stock shelves; the others are cafes and studios with bare walls
                if (ty >= min(tx, tz) && h2 < 0.55)
                {
                    float2 g = float2(along * 5.5, q.y * 2.9);
                    float2 id = floor(g), fr = frac(g);
                    float goods = step(0.14, fr.y) * step(fr.y, 0.35 + 0.55 * H1(id + cell)) * step(0.06, fr.x) * step(q.y, 2.5);
                    float3 col = 0.5 + 0.5 * cos(6.2832 * (H1(id * 1.3 + seed + cell) + float3(0.0, 0.33, 0.6)));
                    c = lerp(wall * 0.55, lerp(col, dot(col, 0.333), 0.62) * lerp(0.35, 0.85, H1(id * 2.7 + cell)), goods);
                    c *= 1.0 - 0.55 * step(fr.y, 0.1) * step(q.y, 2.6);
                }
                else if (ty >= min(tx, tz))
                {
                    // a cafe or studio: panelling, framed pictures, tables along the wall
                    c = wall * (q.y < 1.05 ? 0.3 : 0.52);
                    float2 g = float2(along * 0.75, (q.y - 1.35) * 0.9), id = floor(g), fr = abs(frac(g) - 0.5);
                    if (g.y > 0 && g.y < 1) c = lerp(c, lerp(float3(0.08, 0.07, 0.06), 0.25 + 0.45 * H1(id + cell) * float3(0.9, 0.75, 0.6), step(max(fr.x, fr.y), 0.27)), step(max(fr.x, fr.y), 0.31));
                    float2 tb = abs(frac(float2(along * 0.6, 0.5)) - 0.5);
                    c = lerp(c, float3(0.1, 0.07, 0.05), step(abs(q.y - 0.72), 0.05) * step(tb.x, 0.3));
                }
                float rail = (ty < tx && ty < tz && d.y > 0) ? step(abs(frac(q.z * 0.7) - 0.5), 0.06) : 0;
                inside = c * light * (0.3 + 0.9 * fall) * 1.25 * tone + rail * 2.5;
            }
            // blinds and curtains just behind the glass
            float bh = H1(cell + 91.7 + seed);
            float drop = bh < _Blinds ? H1(cell + 17.1) * 0.85 : 0.0;
            float slat = 0.7 + 0.3 * step(0.35, frac(f.y * size.y * 14.0));
            float blind = step(1.0 - drop, f.y);
            float3 cloth = lerp(float3(0.75, 0.72, 0.66), float3(0.45, 0.5, 0.55), h2) * lerp(slat, 0.85, lod);
            inside = lerp(inside, cloth * 0.42 * tone, blind);
            float curt = step(_Blinds, bh) * step(bh, _Blinds + 0.22);
            float edge = step(abs(f.x - 0.5), 0.5 - (0.1 + 0.14 * h1));
            float3 dr = lerp(float3(0.55, 0.42, 0.34), float3(0.5, 0.55, 0.52), h1) * (0.75 + 0.25 * sin(f.x * size.x * 38.0) * (1 - lod));
            inside = lerp(inside, dr * 0.4 * tone, curt * (1.0 - edge));
            // far away a room is one flat glow
            float3 mean = lerp(0.33 * tone, cloth * 0.4 * tone, max(blind, 0));
            return lerp(inside, mean, lod);
        }

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            float4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv); // R metal, G occlusion, B glass, A smoothness
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            float glass = saturate(m.b * 1.2 - 0.1);
            // weather: rain streaks and soot, stronger near the ground and under the roof line
            float up = i.positionWS.y;
            float2 w = float2(dot(i.positionWS.xz, normalize(i.tangentWS.xz + 1e-4)), up);
            float streak = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, float2(w.x * 0.021, w.y * 0.0016) + i.color.a).g;
            float soot = saturate(1.0 - up * 0.12) * 0.3 + (1.0 - streak) * 0.5;
            s.albedo = a * lerp(i.color.rgb, 1.0, saturate(m.r * 2.0)) * (1.0 - soot * 0.55 * (1 - glass));
            s.metallic = m.r * (1 - glass);
            s.smoothness = m.a * _Smoothness;
            s.occlusion = m.g;
            s.emission = 0;
            #if defined(CITY_FORWARD)
            if (glass > 0.01)
            {
                float3 V = i.positionWS - _WorldSpaceCameraPos;
                float3 N = i.normalWS, T = i.tangentWS.xyz, B = i.tangentWS.w * cross(N, T);
                // hidden rooms cost nothing: fade the detail out with distance
                float lod = saturate(max(fwidth(i.uv.x), fwidth(i.uv.y)) * 9.0 - 0.6);
                float2 r = i.uv / _RoomBays.xy;
                float3 d = normalize(float3(dot(V, T), dot(V, B), -dot(V, N)));
                float lit;
                float3 room = Room(floor(r), frac(r), _RoomBays.xy * _BaySize.xy, d, floor(i.color.a * 255.0), lod, lit);
                // by day the room is lit through the window; at night by its own lamps, if on
                float3 day = room * _DayGlow;
                float3 night = room * lit * _EmissionColor.rgb * _LampGain;
                float fres = pow(1.0 - saturate(dot(-normalize(V), N)), 4.0);
                s.emission = (day + night) * glass * (1.0 - 0.75 * fres);
                // coated glass mirrors the sky far more than bare glass does
                s.albedo = lerp(s.albedo, _GlassTint.rgb, glass);
                s.metallic = lerp(s.metallic, _GlassTint.a, glass);
                s.smoothness = lerp(s.smoothness, 0.95, glass);
                // old glass is never quite flat
                s.normalTS = normalize(lerp(s.normalTS, float3(sin(r.y * 9.0 + floor(r.x) * 4.0) * 0.008, sin(r.x * 7.0 + floor(r.y) * 5.0) * 0.008, 1), glass));
            }
            #else
            s.smoothness = lerp(s.smoothness, 0.95, glass);
            #endif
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
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

        float H1(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

        // A room behind the glass: the view ray is followed into a box the size of the bay (or of
        // the whole shop front) and shaded by the wall it reaches. Costs no geometry or textures.
        float3 Room(float2 cell, float2 f, float2 size, float3 d, float seed, float lod, out float lit)
        {
            float h0 = H1(cell + seed * 71.7), h1 = H1(cell * 1.7 + 11.3 + seed * 13.1), h2 = H1(cell * 2.3 + 5.9 + seed * 37.0);
            float depth = _RoomDepth * (0.75 + 0.5 * h1);
            lit = step(h0, _LitShare);
            float3 p = float3(f * size, 0);
            d.z = max(d.z, 0.05);
            float3 inv = 1.0 / (abs(d) + 1e-4);
            float tx = (d.x > 0 ? size.x - p.x : p.x) * inv.x;
            float ty = (d.y > 0 ? size.y - p.y : p.y) * inv.y;
            float tz = depth * inv.z;
            float t = min(tx, min(ty, tz));
            float3 q = p + d * t;              // the point the ray reaches, in metres
            // paint and floor
            float3 wall = lerp(float3(0.62, 0.58, 0.52), lerp(float3(0.5, 0.55, 0.6), float3(0.66, 0.5, 0.36), h2), h1 * 0.8);
            float3 c = wall;
            float light = 1.0;
            if (ty < tx && ty < tz) { c = d.y > 0 ? 0.75 : lerp(float3(0.3, 0.2, 0.13), float3(0.28, 0.28, 0.3), step(0.5, h2)); light = d.y > 0 ? 0.8 : 0.75; }
            else if (tz <= tx)
            {
                // back wall: a door, a picture or shelves
                float2 b = q.xy / size;
                float door = step(abs(b.x - (0.2 + 0.6 * h2)), 0.13) * step(b.y, 0.68);
                c = lerp(c, wall * 0.45, door);
                float2 g = float2(b.x * 5.0, b.y * 6.0);
                float shelf = step(0.55, h1) * step(0.25, b.y) * step(b.y, 0.85) * (1.0 - door);
                c = lerp(c, lerp(float3(0.5, 0.2, 0.15), float3(0.18, 0.3, 0.42), H1(floor(g * float2(3, 1)) + cell)) * (0.5 + 0.7 * step(0.12, frac(g.y))), shelf * 0.8);
                light = 0.8;
            }
            else light = 0.65;
            // furniture: a dark block standing on the floor part of the way in
            {
                float zt = depth * (0.35 + 0.25 * h2) * inv.z;
                float3 w = p + d * zt;
                float a = 0.12 + 0.3 * h1, b = a + 0.3 + 0.25 * h2;
                float top = 0.75 + 0.5 * H1(cell + 3.3);
                if (zt < t && w.x > a * size.x && w.x < b * size.x && w.y < top) { c = lerp(float3(0.2, 0.15, 0.1), float3(0.12, 0.13, 0.16), h0); light = 0.6; q = w; }
            }
            // the ceiling light: brighter near it, darker in the far corners
            float2 lp = float2(size.x * 0.5, depth * 0.45);
            float fall = 1.0 / (1.0 + 0.22 * dot(q.xz - lp, q.xz - lp) + 0.1 * (size.y - q.y) * (size.y - q.y));
            float lamp = (ty < tx && ty < tz && d.y > 0) ? smoothstep(0.55, 0.35, abs(q.x - lp.x)) * smoothstep(0.3, 0.2, abs(q.z - lp.y)) : 0;
            float3 warm = lerp(float3(1.0, 0.72, 0.42), float3(1.0, 0.86, 0.66), h1);
            float3 tone = lerp(warm, float3(0.86, 0.94, 1.0), step(1.0 - _CoolShare, h2));
            float3 inside = c * light * fall * 1.7 * tone + lamp * 2.2 * tone;
            // no two rooms are lit alike: from a bedside lamp to a full ceiling
            float level = H1(cell * 3.1 + 7.7 + seed); lit *= lerp(0.16, 1.15, level * level) + _Shop * 0.6;
            if (_Shop > 0.5)
            {
                // a shop: goods on shelves along every wall, a counter, rails of lights
                bool onSide = tx <= tz && tx < ty;
                float along = onSide ? q.z : q.x;
                // about half the shops stock shelves; the others are cafes and studios with bare walls
                if (ty >= min(tx, tz) && h2 < 0.55)
                {
                    float2 g = float2(along * 5.5, q.y * 2.9);
                    float2 id = floor(g), fr = frac(g);
                    float goods = step(0.14, fr.y) * step(fr.y, 0.35 + 0.55 * H1(id + cell)) * step(0.06, fr.x) * step(q.y, 2.5);
                    float3 col = 0.5 + 0.5 * cos(6.2832 * (H1(id * 1.3 + seed + cell) + float3(0.0, 0.33, 0.6)));
                    c = lerp(wall * 0.55, lerp(col, dot(col, 0.333), 0.62) * lerp(0.35, 0.85, H1(id * 2.7 + cell)), goods);
                    c *= 1.0 - 0.55 * step(fr.y, 0.1) * step(q.y, 2.6);
                }
                else if (ty >= min(tx, tz))
                {
                    // a cafe or studio: panelling, framed pictures, tables along the wall
                    c = wall * (q.y < 1.05 ? 0.3 : 0.52);
                    float2 g = float2(along * 0.75, (q.y - 1.35) * 0.9), id = floor(g), fr = abs(frac(g) - 0.5);
                    if (g.y > 0 && g.y < 1) c = lerp(c, lerp(float3(0.08, 0.07, 0.06), 0.25 + 0.45 * H1(id + cell) * float3(0.9, 0.75, 0.6), step(max(fr.x, fr.y), 0.27)), step(max(fr.x, fr.y), 0.31));
                    float2 tb = abs(frac(float2(along * 0.6, 0.5)) - 0.5);
                    c = lerp(c, float3(0.1, 0.07, 0.05), step(abs(q.y - 0.72), 0.05) * step(tb.x, 0.3));
                }
                float rail = (ty < tx && ty < tz && d.y > 0) ? step(abs(frac(q.z * 0.7) - 0.5), 0.06) : 0;
                inside = c * light * (0.3 + 0.9 * fall) * 1.25 * tone + rail * 2.5;
            }
            // blinds and curtains just behind the glass
            float bh = H1(cell + 91.7 + seed);
            float drop = bh < _Blinds ? H1(cell + 17.1) * 0.85 : 0.0;
            float slat = 0.7 + 0.3 * step(0.35, frac(f.y * size.y * 14.0));
            float blind = step(1.0 - drop, f.y);
            float3 cloth = lerp(float3(0.75, 0.72, 0.66), float3(0.45, 0.5, 0.55), h2) * lerp(slat, 0.85, lod);
            inside = lerp(inside, cloth * 0.42 * tone, blind);
            float curt = step(_Blinds, bh) * step(bh, _Blinds + 0.22);
            float edge = step(abs(f.x - 0.5), 0.5 - (0.1 + 0.14 * h1));
            float3 dr = lerp(float3(0.55, 0.42, 0.34), float3(0.5, 0.55, 0.52), h1) * (0.75 + 0.25 * sin(f.x * size.x * 38.0) * (1 - lod));
            inside = lerp(inside, dr * 0.4 * tone, curt * (1.0 - edge));
            // far away a room is one flat glow
            float3 mean = lerp(0.33 * tone, cloth * 0.4 * tone, max(blind, 0));
            return lerp(inside, mean, lod);
        }

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            float4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv); // R metal, G occlusion, B glass, A smoothness
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            float glass = saturate(m.b * 1.2 - 0.1);
            // weather: rain streaks and soot, stronger near the ground and under the roof line
            float up = i.positionWS.y;
            float2 w = float2(dot(i.positionWS.xz, normalize(i.tangentWS.xz + 1e-4)), up);
            float streak = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, float2(w.x * 0.021, w.y * 0.0016) + i.color.a).g;
            float soot = saturate(1.0 - up * 0.12) * 0.3 + (1.0 - streak) * 0.5;
            s.albedo = a * lerp(i.color.rgb, 1.0, saturate(m.r * 2.0)) * (1.0 - soot * 0.55 * (1 - glass));
            s.metallic = m.r * (1 - glass);
            s.smoothness = m.a * _Smoothness;
            s.occlusion = m.g;
            s.emission = 0;
            #if defined(CITY_FORWARD)
            if (glass > 0.01)
            {
                float3 V = i.positionWS - _WorldSpaceCameraPos;
                float3 N = i.normalWS, T = i.tangentWS.xyz, B = i.tangentWS.w * cross(N, T);
                // hidden rooms cost nothing: fade the detail out with distance
                float lod = saturate(max(fwidth(i.uv.x), fwidth(i.uv.y)) * 9.0 - 0.6);
                float2 r = i.uv / _RoomBays.xy;
                float3 d = normalize(float3(dot(V, T), dot(V, B), -dot(V, N)));
                float lit;
                float3 room = Room(floor(r), frac(r), _RoomBays.xy * _BaySize.xy, d, floor(i.color.a * 255.0), lod, lit);
                // by day the room is lit through the window; at night by its own lamps, if on
                float3 day = room * _DayGlow;
                float3 night = room * lit * _EmissionColor.rgb * _LampGain;
                float fres = pow(1.0 - saturate(dot(-normalize(V), N)), 4.0);
                s.emission = (day + night) * glass * (1.0 - 0.75 * fres);
                // coated glass mirrors the sky far more than bare glass does
                s.albedo = lerp(s.albedo, _GlassTint.rgb, glass);
                s.metallic = lerp(s.metallic, _GlassTint.a, glass);
                s.smoothness = lerp(s.smoothness, 0.95, glass);
                // old glass is never quite flat
                s.normalTS = normalize(lerp(s.normalTS, float3(sin(r.y * 9.0 + floor(r.x) * 4.0) * 0.008, sin(r.x * 7.0 + floor(r.y) * 5.0) * 0.008, 1), glass));
            }
            #else
            s.smoothness = lerp(s.smoothness, 0.95, glass);
            #endif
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
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

        float H1(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

        // A room behind the glass: the view ray is followed into a box the size of the bay (or of
        // the whole shop front) and shaded by the wall it reaches. Costs no geometry or textures.
        float3 Room(float2 cell, float2 f, float2 size, float3 d, float seed, float lod, out float lit)
        {
            float h0 = H1(cell + seed * 71.7), h1 = H1(cell * 1.7 + 11.3 + seed * 13.1), h2 = H1(cell * 2.3 + 5.9 + seed * 37.0);
            float depth = _RoomDepth * (0.75 + 0.5 * h1);
            lit = step(h0, _LitShare);
            float3 p = float3(f * size, 0);
            d.z = max(d.z, 0.05);
            float3 inv = 1.0 / (abs(d) + 1e-4);
            float tx = (d.x > 0 ? size.x - p.x : p.x) * inv.x;
            float ty = (d.y > 0 ? size.y - p.y : p.y) * inv.y;
            float tz = depth * inv.z;
            float t = min(tx, min(ty, tz));
            float3 q = p + d * t;              // the point the ray reaches, in metres
            // paint and floor
            float3 wall = lerp(float3(0.62, 0.58, 0.52), lerp(float3(0.5, 0.55, 0.6), float3(0.66, 0.5, 0.36), h2), h1 * 0.8);
            float3 c = wall;
            float light = 1.0;
            if (ty < tx && ty < tz) { c = d.y > 0 ? 0.75 : lerp(float3(0.3, 0.2, 0.13), float3(0.28, 0.28, 0.3), step(0.5, h2)); light = d.y > 0 ? 0.8 : 0.75; }
            else if (tz <= tx)
            {
                // back wall: a door, a picture or shelves
                float2 b = q.xy / size;
                float door = step(abs(b.x - (0.2 + 0.6 * h2)), 0.13) * step(b.y, 0.68);
                c = lerp(c, wall * 0.45, door);
                float2 g = float2(b.x * 5.0, b.y * 6.0);
                float shelf = step(0.55, h1) * step(0.25, b.y) * step(b.y, 0.85) * (1.0 - door);
                c = lerp(c, lerp(float3(0.5, 0.2, 0.15), float3(0.18, 0.3, 0.42), H1(floor(g * float2(3, 1)) + cell)) * (0.5 + 0.7 * step(0.12, frac(g.y))), shelf * 0.8);
                light = 0.8;
            }
            else light = 0.65;
            // furniture: a dark block standing on the floor part of the way in
            {
                float zt = depth * (0.35 + 0.25 * h2) * inv.z;
                float3 w = p + d * zt;
                float a = 0.12 + 0.3 * h1, b = a + 0.3 + 0.25 * h2;
                float top = 0.75 + 0.5 * H1(cell + 3.3);
                if (zt < t && w.x > a * size.x && w.x < b * size.x && w.y < top) { c = lerp(float3(0.2, 0.15, 0.1), float3(0.12, 0.13, 0.16), h0); light = 0.6; q = w; }
            }
            // the ceiling light: brighter near it, darker in the far corners
            float2 lp = float2(size.x * 0.5, depth * 0.45);
            float fall = 1.0 / (1.0 + 0.22 * dot(q.xz - lp, q.xz - lp) + 0.1 * (size.y - q.y) * (size.y - q.y));
            float lamp = (ty < tx && ty < tz && d.y > 0) ? smoothstep(0.55, 0.35, abs(q.x - lp.x)) * smoothstep(0.3, 0.2, abs(q.z - lp.y)) : 0;
            float3 warm = lerp(float3(1.0, 0.72, 0.42), float3(1.0, 0.86, 0.66), h1);
            float3 tone = lerp(warm, float3(0.86, 0.94, 1.0), step(1.0 - _CoolShare, h2));
            float3 inside = c * light * fall * 1.7 * tone + lamp * 2.2 * tone;
            // no two rooms are lit alike: from a bedside lamp to a full ceiling
            float level = H1(cell * 3.1 + 7.7 + seed); lit *= lerp(0.16, 1.15, level * level) + _Shop * 0.6;
            if (_Shop > 0.5)
            {
                // a shop: goods on shelves along every wall, a counter, rails of lights
                bool onSide = tx <= tz && tx < ty;
                float along = onSide ? q.z : q.x;
                // about half the shops stock shelves; the others are cafes and studios with bare walls
                if (ty >= min(tx, tz) && h2 < 0.55)
                {
                    float2 g = float2(along * 5.5, q.y * 2.9);
                    float2 id = floor(g), fr = frac(g);
                    float goods = step(0.14, fr.y) * step(fr.y, 0.35 + 0.55 * H1(id + cell)) * step(0.06, fr.x) * step(q.y, 2.5);
                    float3 col = 0.5 + 0.5 * cos(6.2832 * (H1(id * 1.3 + seed + cell) + float3(0.0, 0.33, 0.6)));
                    c = lerp(wall * 0.55, lerp(col, dot(col, 0.333), 0.62) * lerp(0.35, 0.85, H1(id * 2.7 + cell)), goods);
                    c *= 1.0 - 0.55 * step(fr.y, 0.1) * step(q.y, 2.6);
                }
                else if (ty >= min(tx, tz))
                {
                    // a cafe or studio: panelling, framed pictures, tables along the wall
                    c = wall * (q.y < 1.05 ? 0.3 : 0.52);
                    float2 g = float2(along * 0.75, (q.y - 1.35) * 0.9), id = floor(g), fr = abs(frac(g) - 0.5);
                    if (g.y > 0 && g.y < 1) c = lerp(c, lerp(float3(0.08, 0.07, 0.06), 0.25 + 0.45 * H1(id + cell) * float3(0.9, 0.75, 0.6), step(max(fr.x, fr.y), 0.27)), step(max(fr.x, fr.y), 0.31));
                    float2 tb = abs(frac(float2(along * 0.6, 0.5)) - 0.5);
                    c = lerp(c, float3(0.1, 0.07, 0.05), step(abs(q.y - 0.72), 0.05) * step(tb.x, 0.3));
                }
                float rail = (ty < tx && ty < tz && d.y > 0) ? step(abs(frac(q.z * 0.7) - 0.5), 0.06) : 0;
                inside = c * light * (0.3 + 0.9 * fall) * 1.25 * tone + rail * 2.5;
            }
            // blinds and curtains just behind the glass
            float bh = H1(cell + 91.7 + seed);
            float drop = bh < _Blinds ? H1(cell + 17.1) * 0.85 : 0.0;
            float slat = 0.7 + 0.3 * step(0.35, frac(f.y * size.y * 14.0));
            float blind = step(1.0 - drop, f.y);
            float3 cloth = lerp(float3(0.75, 0.72, 0.66), float3(0.45, 0.5, 0.55), h2) * lerp(slat, 0.85, lod);
            inside = lerp(inside, cloth * 0.42 * tone, blind);
            float curt = step(_Blinds, bh) * step(bh, _Blinds + 0.22);
            float edge = step(abs(f.x - 0.5), 0.5 - (0.1 + 0.14 * h1));
            float3 dr = lerp(float3(0.55, 0.42, 0.34), float3(0.5, 0.55, 0.52), h1) * (0.75 + 0.25 * sin(f.x * size.x * 38.0) * (1 - lod));
            inside = lerp(inside, dr * 0.4 * tone, curt * (1.0 - edge));
            // far away a room is one flat glow
            float3 mean = lerp(0.33 * tone, cloth * 0.4 * tone, max(blind, 0));
            return lerp(inside, mean, lod);
        }

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            float4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv); // R metal, G occlusion, B glass, A smoothness
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            float glass = saturate(m.b * 1.2 - 0.1);
            // weather: rain streaks and soot, stronger near the ground and under the roof line
            float up = i.positionWS.y;
            float2 w = float2(dot(i.positionWS.xz, normalize(i.tangentWS.xz + 1e-4)), up);
            float streak = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, float2(w.x * 0.021, w.y * 0.0016) + i.color.a).g;
            float soot = saturate(1.0 - up * 0.12) * 0.3 + (1.0 - streak) * 0.5;
            s.albedo = a * lerp(i.color.rgb, 1.0, saturate(m.r * 2.0)) * (1.0 - soot * 0.55 * (1 - glass));
            s.metallic = m.r * (1 - glass);
            s.smoothness = m.a * _Smoothness;
            s.occlusion = m.g;
            s.emission = 0;
            #if defined(CITY_FORWARD)
            if (glass > 0.01)
            {
                float3 V = i.positionWS - _WorldSpaceCameraPos;
                float3 N = i.normalWS, T = i.tangentWS.xyz, B = i.tangentWS.w * cross(N, T);
                // hidden rooms cost nothing: fade the detail out with distance
                float lod = saturate(max(fwidth(i.uv.x), fwidth(i.uv.y)) * 9.0 - 0.6);
                float2 r = i.uv / _RoomBays.xy;
                float3 d = normalize(float3(dot(V, T), dot(V, B), -dot(V, N)));
                float lit;
                float3 room = Room(floor(r), frac(r), _RoomBays.xy * _BaySize.xy, d, floor(i.color.a * 255.0), lod, lit);
                // by day the room is lit through the window; at night by its own lamps, if on
                float3 day = room * _DayGlow;
                float3 night = room * lit * _EmissionColor.rgb * _LampGain;
                float fres = pow(1.0 - saturate(dot(-normalize(V), N)), 4.0);
                s.emission = (day + night) * glass * (1.0 - 0.75 * fres);
                // coated glass mirrors the sky far more than bare glass does
                s.albedo = lerp(s.albedo, _GlassTint.rgb, glass);
                s.metallic = lerp(s.metallic, _GlassTint.a, glass);
                s.smoothness = lerp(s.smoothness, 0.95, glass);
                // old glass is never quite flat
                s.normalTS = normalize(lerp(s.normalTS, float3(sin(r.y * 9.0 + floor(r.x) * 4.0) * 0.008, sin(r.x * 7.0 + floor(r.y) * 5.0) * 0.008, 1), glass));
            }
            #else
            s.smoothness = lerp(s.smoothness, 0.95, glass);
            #endif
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
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

        float H1(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

        // A room behind the glass: the view ray is followed into a box the size of the bay (or of
        // the whole shop front) and shaded by the wall it reaches. Costs no geometry or textures.
        float3 Room(float2 cell, float2 f, float2 size, float3 d, float seed, float lod, out float lit)
        {
            float h0 = H1(cell + seed * 71.7), h1 = H1(cell * 1.7 + 11.3 + seed * 13.1), h2 = H1(cell * 2.3 + 5.9 + seed * 37.0);
            float depth = _RoomDepth * (0.75 + 0.5 * h1);
            lit = step(h0, _LitShare);
            float3 p = float3(f * size, 0);
            d.z = max(d.z, 0.05);
            float3 inv = 1.0 / (abs(d) + 1e-4);
            float tx = (d.x > 0 ? size.x - p.x : p.x) * inv.x;
            float ty = (d.y > 0 ? size.y - p.y : p.y) * inv.y;
            float tz = depth * inv.z;
            float t = min(tx, min(ty, tz));
            float3 q = p + d * t;              // the point the ray reaches, in metres
            // paint and floor
            float3 wall = lerp(float3(0.62, 0.58, 0.52), lerp(float3(0.5, 0.55, 0.6), float3(0.66, 0.5, 0.36), h2), h1 * 0.8);
            float3 c = wall;
            float light = 1.0;
            if (ty < tx && ty < tz) { c = d.y > 0 ? 0.75 : lerp(float3(0.3, 0.2, 0.13), float3(0.28, 0.28, 0.3), step(0.5, h2)); light = d.y > 0 ? 0.8 : 0.75; }
            else if (tz <= tx)
            {
                // back wall: a door, a picture or shelves
                float2 b = q.xy / size;
                float door = step(abs(b.x - (0.2 + 0.6 * h2)), 0.13) * step(b.y, 0.68);
                c = lerp(c, wall * 0.45, door);
                float2 g = float2(b.x * 5.0, b.y * 6.0);
                float shelf = step(0.55, h1) * step(0.25, b.y) * step(b.y, 0.85) * (1.0 - door);
                c = lerp(c, lerp(float3(0.5, 0.2, 0.15), float3(0.18, 0.3, 0.42), H1(floor(g * float2(3, 1)) + cell)) * (0.5 + 0.7 * step(0.12, frac(g.y))), shelf * 0.8);
                light = 0.8;
            }
            else light = 0.65;
            // furniture: a dark block standing on the floor part of the way in
            {
                float zt = depth * (0.35 + 0.25 * h2) * inv.z;
                float3 w = p + d * zt;
                float a = 0.12 + 0.3 * h1, b = a + 0.3 + 0.25 * h2;
                float top = 0.75 + 0.5 * H1(cell + 3.3);
                if (zt < t && w.x > a * size.x && w.x < b * size.x && w.y < top) { c = lerp(float3(0.2, 0.15, 0.1), float3(0.12, 0.13, 0.16), h0); light = 0.6; q = w; }
            }
            // the ceiling light: brighter near it, darker in the far corners
            float2 lp = float2(size.x * 0.5, depth * 0.45);
            float fall = 1.0 / (1.0 + 0.22 * dot(q.xz - lp, q.xz - lp) + 0.1 * (size.y - q.y) * (size.y - q.y));
            float lamp = (ty < tx && ty < tz && d.y > 0) ? smoothstep(0.55, 0.35, abs(q.x - lp.x)) * smoothstep(0.3, 0.2, abs(q.z - lp.y)) : 0;
            float3 warm = lerp(float3(1.0, 0.72, 0.42), float3(1.0, 0.86, 0.66), h1);
            float3 tone = lerp(warm, float3(0.86, 0.94, 1.0), step(1.0 - _CoolShare, h2));
            float3 inside = c * light * fall * 1.7 * tone + lamp * 2.2 * tone;
            // no two rooms are lit alike: from a bedside lamp to a full ceiling
            float level = H1(cell * 3.1 + 7.7 + seed); lit *= lerp(0.16, 1.15, level * level) + _Shop * 0.6;
            if (_Shop > 0.5)
            {
                // a shop: goods on shelves along every wall, a counter, rails of lights
                bool onSide = tx <= tz && tx < ty;
                float along = onSide ? q.z : q.x;
                // about half the shops stock shelves; the others are cafes and studios with bare walls
                if (ty >= min(tx, tz) && h2 < 0.55)
                {
                    float2 g = float2(along * 5.5, q.y * 2.9);
                    float2 id = floor(g), fr = frac(g);
                    float goods = step(0.14, fr.y) * step(fr.y, 0.35 + 0.55 * H1(id + cell)) * step(0.06, fr.x) * step(q.y, 2.5);
                    float3 col = 0.5 + 0.5 * cos(6.2832 * (H1(id * 1.3 + seed + cell) + float3(0.0, 0.33, 0.6)));
                    c = lerp(wall * 0.55, lerp(col, dot(col, 0.333), 0.62) * lerp(0.35, 0.85, H1(id * 2.7 + cell)), goods);
                    c *= 1.0 - 0.55 * step(fr.y, 0.1) * step(q.y, 2.6);
                }
                else if (ty >= min(tx, tz))
                {
                    // a cafe or studio: panelling, framed pictures, tables along the wall
                    c = wall * (q.y < 1.05 ? 0.3 : 0.52);
                    float2 g = float2(along * 0.75, (q.y - 1.35) * 0.9), id = floor(g), fr = abs(frac(g) - 0.5);
                    if (g.y > 0 && g.y < 1) c = lerp(c, lerp(float3(0.08, 0.07, 0.06), 0.25 + 0.45 * H1(id + cell) * float3(0.9, 0.75, 0.6), step(max(fr.x, fr.y), 0.27)), step(max(fr.x, fr.y), 0.31));
                    float2 tb = abs(frac(float2(along * 0.6, 0.5)) - 0.5);
                    c = lerp(c, float3(0.1, 0.07, 0.05), step(abs(q.y - 0.72), 0.05) * step(tb.x, 0.3));
                }
                float rail = (ty < tx && ty < tz && d.y > 0) ? step(abs(frac(q.z * 0.7) - 0.5), 0.06) : 0;
                inside = c * light * (0.3 + 0.9 * fall) * 1.25 * tone + rail * 2.5;
            }
            // blinds and curtains just behind the glass
            float bh = H1(cell + 91.7 + seed);
            float drop = bh < _Blinds ? H1(cell + 17.1) * 0.85 : 0.0;
            float slat = 0.7 + 0.3 * step(0.35, frac(f.y * size.y * 14.0));
            float blind = step(1.0 - drop, f.y);
            float3 cloth = lerp(float3(0.75, 0.72, 0.66), float3(0.45, 0.5, 0.55), h2) * lerp(slat, 0.85, lod);
            inside = lerp(inside, cloth * 0.42 * tone, blind);
            float curt = step(_Blinds, bh) * step(bh, _Blinds + 0.22);
            float edge = step(abs(f.x - 0.5), 0.5 - (0.1 + 0.14 * h1));
            float3 dr = lerp(float3(0.55, 0.42, 0.34), float3(0.5, 0.55, 0.52), h1) * (0.75 + 0.25 * sin(f.x * size.x * 38.0) * (1 - lod));
            inside = lerp(inside, dr * 0.4 * tone, curt * (1.0 - edge));
            // far away a room is one flat glow
            float3 mean = lerp(0.33 * tone, cloth * 0.4 * tone, max(blind, 0));
            return lerp(inside, mean, lod);
        }

        void CitySurface(Varyings i, out Surface s)
        {
            float2 uv = i.uv * _BaseMap_ST.xy;
            float3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            float4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv); // R metal, G occlusion, B glass, A smoothness
            s.normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            float glass = saturate(m.b * 1.2 - 0.1);
            // weather: rain streaks and soot, stronger near the ground and under the roof line
            float up = i.positionWS.y;
            float2 w = float2(dot(i.positionWS.xz, normalize(i.tangentWS.xz + 1e-4)), up);
            float streak = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, float2(w.x * 0.021, w.y * 0.0016) + i.color.a).g;
            float soot = saturate(1.0 - up * 0.12) * 0.3 + (1.0 - streak) * 0.5;
            s.albedo = a * lerp(i.color.rgb, 1.0, saturate(m.r * 2.0)) * (1.0 - soot * 0.55 * (1 - glass));
            s.metallic = m.r * (1 - glass);
            s.smoothness = m.a * _Smoothness;
            s.occlusion = m.g;
            s.emission = 0;
            #if defined(CITY_FORWARD)
            if (glass > 0.01)
            {
                float3 V = i.positionWS - _WorldSpaceCameraPos;
                float3 N = i.normalWS, T = i.tangentWS.xyz, B = i.tangentWS.w * cross(N, T);
                // hidden rooms cost nothing: fade the detail out with distance
                float lod = saturate(max(fwidth(i.uv.x), fwidth(i.uv.y)) * 9.0 - 0.6);
                float2 r = i.uv / _RoomBays.xy;
                float3 d = normalize(float3(dot(V, T), dot(V, B), -dot(V, N)));
                float lit;
                float3 room = Room(floor(r), frac(r), _RoomBays.xy * _BaySize.xy, d, floor(i.color.a * 255.0), lod, lit);
                // by day the room is lit through the window; at night by its own lamps, if on
                float3 day = room * _DayGlow;
                float3 night = room * lit * _EmissionColor.rgb * _LampGain;
                float fres = pow(1.0 - saturate(dot(-normalize(V), N)), 4.0);
                s.emission = (day + night) * glass * (1.0 - 0.75 * fres);
                // coated glass mirrors the sky far more than bare glass does
                s.albedo = lerp(s.albedo, _GlassTint.rgb, glass);
                s.metallic = lerp(s.metallic, _GlassTint.a, glass);
                s.smoothness = lerp(s.smoothness, 0.95, glass);
                // old glass is never quite flat
                s.normalTS = normalize(lerp(s.normalTS, float3(sin(r.y * 9.0 + floor(r.x) * 4.0) * 0.008, sin(r.x * 7.0 + floor(r.y) * 5.0) * 0.008, 1), glass));
            }
            #else
            s.smoothness = lerp(s.smoothness, 0.95, glass);
            #endif
        }
            ENDHLSL
        }
    }
}
