// The sky: a gradient between two colours, the sun's or moon's glow and disc, and two layers of
// lit clouds drifting overhead. DayNight and Weather set the colours and the cover.
Shader "BurningTires/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.1, 0.24, 0.58, 1)
        _Horizon ("Horizon", Color) = (0.55, 0.72, 0.92, 1)
        _Ground ("Below the horizon", Color) = (0.3, 0.32, 0.34, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.85, 1)
        _SunDir ("Towards the sun", Vector) = (0.3, 0.6, 0.3, 0)
        _Disc ("Disc size, disc light, glow, moon", Vector) = (0.018, 18, 1, 0)
        _CloudLit ("Cloud, lit side", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud, shaded side", Color) = (0.5, 0.55, 0.62, 1)
        _Cover ("Cover, darkness, flash, haze", Vector) = (0.4, 0, 0, 0)
        _Wind ("Drift", Vector) = (0, 0, 0, 0)
        _CloudTex ("Clouds", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Zenith, _Horizon, _Ground, _SunColor, _SunDir, _Disc, _CloudLit, _CloudShade, _Cover, _Wind;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(v.p.xyz); o.d = v.p.xyz; return o; }

            float Density(float2 p, float cover, float soft)
            {
                float2 a = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, p + _Wind.xy, 0).rg; float2 b = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, p * 3.7 + _Wind.zw, 0).rg;
                float d = a.r * 0.74 + b.g * 0.26; float edge = lerp(0.82, 0.12, cover); return smoothstep(edge, edge + soft, d);
            }

            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), s = normalize(_SunDir.xyz); float up = d.y, c = dot(d, s);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(up), 0.48));
                // light scattered around the sun, wider and stronger near the horizon
                float low = 1 - saturate(s.y * 1.6), g = saturate(c); col += _SunColor.rgb * _Disc.z * (pow(g, 5) * 0.09 * (0.4 + low) + pow(g, 40) * 0.22 + pow(g, 400) * 0.5);
                float moon = _Disc.w, r = acos(clamp(c, -1, 1)); float disc = 1 - smoothstep(_Disc.x * 0.92, _Disc.x, r);
                // the moon has dark seas
                float3 sd = 1; if (moon > 0.5) { float3 x = normalize(cross(float3(0, 1, 0), s)), y = cross(s, x); float2 q = float2(dot(d, x), dot(d, y)) / _Disc.x; sd = 0.55 + 0.6 * SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, q * 0.09 + 0.2, 0).r; }
                float3 orb = _SunColor.rgb * _Disc.y * disc * sd; float cover = _Cover.x;
                if (up > 0.01)
                {
                    float2 p = d.xz / (up + 0.11), toSun = normalize(s.xz + 1e-4) * 0.018 * (0.5 + saturate(1 - s.y)); float fade = smoothstep(0.01, 0.16, up);
                    // high thin streaks
                    float2 cq = float2(p.x * 0.035 + p.y * 0.012, p.y * 0.11) + _Wind.zw * 0.35; float ci = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, cq, 0).r; ci = smoothstep(0.46, 0.95, ci) * 0.42 * fade * (1 - cover * 0.7); col = lerp(col, _CloudLit.rgb * 0.9, ci);
                    float2 q = p * 0.085; float dn = Density(q, cover, 0.3); float toward = Density(q + toSun, cover, 0.42);
                    float shade = saturate(0.35 + (dn - toward) * 1.2 + (1 - dn) * 0.55); shade = lerp(shade, 0.25 + 0.35 * (1 - dn), saturate(cover * 1.4 - 0.7));
                    float3 cl = lerp(_CloudShade.rgb, _CloudLit.rgb, shade); cl += _SunColor.rgb * pow(g, 12) * (1 - dn) * 1.1 * _Disc.z * (1 - _Cover.y); cl *= 1 - 0.6 * _Cover.y * dn; cl += _Cover.z * float3(0.75, 0.82, 1.0) * (0.35 + dn);
                    float a = dn * fade; col = lerp(col, cl, a * 0.96); orb *= saturate(1 - a * 1.25) * saturate(1 - _Cover.w);
                }
                col += orb; col = lerp(col, _Horizon.rgb, _Cover.w * saturate(1 - up * 1.5)); col = lerp(_Ground.rgb, col, smoothstep(-0.05, 0.004, up)); return float4(col, 1);
            }
            ENDHLSL
        }
    }
}
