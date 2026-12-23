// Light Bouncing: one bounce of diffuse light in screen space. The scene's own lit pixels are the
// light sources. Pass 0 gathers, for each pixel at half resolution, the light arriving from the
// surfaces around it (marching outward and keeping only what rises above the horizon found so
// far, so hidden surfaces do not leak through); passes 1 and 2 blur it along depth and normal
// edges; pass 3 adds it to the picture, tinted by the receiving surface.
Shader "Hidden/BurningTires/LightBounce"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

        float4 _BounceParams;   // x radius (m), y directions, z steps, w noise frame
        float4 _BounceParams2;  // x strength, y blur step (texels)
        float4 _BounceSize;     // half-resolution size and its inverse
        TEXTURE2D_X(_BounceTex);

        bool Far(float raw)
        {
            #if UNITY_REVERSED_Z
            return raw <= 1e-6;
            #else
            return raw >= 1.0 - 1e-6;
            #endif
        }

        float3 WorldAt(float2 uv, float raw)
        {
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
        }

        float Ign(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }

        float4 Gather(Varyings i) : SV_Target
        {
            float2 uv = i.texcoord;
            float raw = SampleSceneDepth(uv);
            if (Far(raw)) return 0;
            float3 P = WorldAt(uv, raw);
            float3 N = normalize(SampleSceneNormals(uv));
            float eye = LinearEyeDepth(raw, _ZBufferParams);
            float R = _BounceParams.x;
            // the world radius on screen, kept between a few pixels and a third of the height
            float radV = clamp(R * abs(UNITY_MATRIX_P._m11) * 0.5 / max(eye, 0.1), 6.0 * _BounceSize.w, 0.38);
            float aspect = _BounceSize.y * _BounceSize.z; // height / width
            int dirs = (int)_BounceParams.y, steps = (int)_BounceParams.z;
            float2 px = floor(uv * _BounceSize.xy) + 5.588238 * _BounceParams.w;
            float n0 = Ign(px), n1 = Ign(px + 37.0);
            P += N * (0.01 + eye * 0.0012);
            float3 sum = 0;
            [loop] for (int d = 0; d < dirs; d++)
            {
                float a = (d + n0) * TWO_PI / dirs;
                float2 dir = float2(cos(a) * aspect, sin(a)) * radV;
                float h = 0.04;
                [loop] for (int s = 0; s < steps; s++)
                {
                    float t = (s + n1 + 0.15) / steps; t *= sqrt(t);
                    float2 q = uv + dir * t;
                    if (any(q <= 0.001) || any(q >= 0.999)) break;
                    float rq = SampleSceneDepth(q);
                    if (Far(rq)) continue;
                    float3 D = WorldAt(q, rq) - P;
                    float dist = length(D);
                    if (dist > R * 1.5 || dist < 0.02) continue;
                    D /= dist;
                    float nl = dot(N, D);
                    if (nl <= h) continue;
                    float3 Nq = SampleSceneNormals(q);
                    float facing = saturate(dot(Nq, -D) * 1.2 + 0.08);
                    float fall = saturate(1.0 - dist / (R * 1.5)); fall *= fall;
                    float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, q, 0).rgb;
                    // a cap on the brightest sources keeps lamps and signs from sparkling
                    float m = max(c.r, max(c.g, c.b));
                    c *= min(1.0, 5.0 / max(m, 1e-4));
                    sum += c * (nl * nl - h * h) * facing * lerp(0.35, 1.0, fall);
                    h = nl;
                }
            }
            return float4(max(0, sum / dirs), 1);
        }

        float4 Blur(float2 uv, float2 axis)
        {
            float raw = SampleSceneDepth(uv);
            if (Far(raw)) return 0;
            float z0 = LinearEyeDepth(raw, _ZBufferParams);
            float3 n0 = SampleSceneNormals(uv);
            float3 sum = 0; float w = 0;
            [unroll] for (int k = -4; k <= 4; k++)
            {
                float2 q = uv + axis * k * _BounceSize.zw * _BounceParams2.y;
                float z = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams);
                float wk = exp(-k * k * 0.11) * exp(-abs(z - z0) / (0.02 * z0 + 0.03)) * pow(saturate(dot(SampleSceneNormals(q), n0)), 6.0) + (k == 0 ? 1e-3 : 0);
                sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, q, 0).rgb * wk;
                w += wk;
            }
            return float4(sum / w, 1);
        }
        float4 BlurH(Varyings i) : SV_Target { return Blur(i.texcoord, float2(1, 0)); }
        float4 BlurV(Varyings i) : SV_Target { return Blur(i.texcoord, float2(0, 1)); }

        float4 Composite(Varyings i) : SV_Target
        {
            float2 uv = i.texcoord;
            float4 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);
            float raw = SampleSceneDepth(uv);
            if (Far(raw)) return c;
            float z0 = LinearEyeDepth(raw, _ZBufferParams);
            // the four half-resolution texels around, weighted by how close their depth is
            float2 b = uv * _BounceSize.xy - 0.5, f = frac(b), o = (floor(b) + 0.5) * _BounceSize.zw;
            float3 g = 0; float w = 0;
            [unroll] for (int k = 0; k < 4; k++)
            {
                float2 e = float2(k & 1, k >> 1), q = o + e * _BounceSize.zw;
                float z = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams);
                float2 bl = lerp(1 - f, f, e);
                float wk = (bl.x * bl.y + 0.01) / (abs(z - z0) / z0 * 60 + 0.05);
                g += SAMPLE_TEXTURE2D_X_LOD(_BounceTex, sampler_PointClamp, q, 0).rgb * wk;
                w += wk;
            }
            g /= w;
            // forward rendering keeps no albedo: take the hue from the lit pixel and a plain reflectance
            float m = max(c.r, max(c.g, c.b));
            float3 hue = lerp(1.0, c.rgb / max(m, 1e-4), saturate(m * 40.0) * 0.75);
            float3 albedo = hue * lerp(0.26, 0.5, saturate(m / (m + 0.25)));
            c.rgb += g * albedo * _BounceParams2.x;
            return c;
        }
        ENDHLSL

        Pass { Name "Gather" HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Gather
            ENDHLSL }
        Pass { Name "BlurH" HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment BlurH
            ENDHLSL }
        Pass { Name "BlurV" HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment BlurV
            ENDHLSL }
        Pass { Name "Composite" HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Composite
            ENDHLSL }
    }
}
