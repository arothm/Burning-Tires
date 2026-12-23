// Motion blur that never copies the car: a sample counts only as far as it moves across the
// screen the way this pixel does (see SpeedBlurFeature).
Shader "Hidden/BurningTires/SpeedBlur"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Speed Blur"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_MotionVectorTexture);
            float4 _BlurParams; // share of the frame's motion, longest streak (of the screen's height), samples

            float2 Motion(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_MotionVectorTexture, sampler_PointClamp, uv, 0).xy * _BlurParams.x; }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, v = Motion(uv); float4 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
                float2 q = float2(v.x * _ScreenParams.x / _ScreenParams.y, v.y); float len = length(q); if (len * _ScreenParams.y < 1.0) return c;
                v *= min(1.0, _BlurParams.y / len); float vv = max(dot(v, v), 1e-10);
                int n = (int)_BlurParams.z; float noise = frac(52.9829189 * frac(dot(floor(i.positionCS.xy), float2(0.06711056, 0.00583715))));
                float3 sum = c.rgb; float w = 1.0;
                [loop] for (int k = 0; k < n; k++)
                {
                    float2 p = uv + v * ((k + noise) / n - 0.5); if (any(p < 0.0) || any(p > 1.0)) continue;
                    // 0 for what stands still on the screen, 1 for what moves along
                    float same = smoothstep(0.25, 0.7, dot(Motion(p), v) / vv);
                    sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, p, 0).rgb * same; w += same;
                }
                return float4(sum / w, c.a);
            }
            ENDHLSL
        }
    }
}
