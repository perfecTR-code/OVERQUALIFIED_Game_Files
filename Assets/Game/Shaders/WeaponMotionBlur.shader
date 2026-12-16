Shader "Hidden/Overqualified/WeaponMotionBlur"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 1.0
        _MaxBlurRadius ("Max Blur Radius", Float) = 0.055
        _SampleCount ("Sample Count", Float) = 12.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "CoD MW Weapon Motion Blur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragWeaponMotionBlur
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D_X(_WeaponDepthTex);
            TEXTURE2D_X(_WeaponMotionTex);

            float _Intensity;
            float _MaxBlurRadius;
            float _SampleCount;

            bool IsWeaponDepth(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return rawDepth > 0.00001;
                #else
                    return rawDepth < 0.99999;
                #endif
            }

            float2 SampleClampedVelocity(float2 uv)
            {
                // Unity motion vectors encode forward motion in UV space; negate for backward trail sampling
                float2 vel = -SAMPLE_TEXTURE2D_X(_WeaponMotionTex, sampler_PointClamp, uv).xy * _Intensity;
                float len = length(vel);
                float maxR = max(_MaxBlurRadius, 0.0001);
                if (len > maxR)
                {
                    vel *= (maxR / len);
                }
                return vel;
            }

            half4 FragWeaponMotionBlur(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 centerSample = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                half3 centerColor = centerSample.rgb;
                float centerDepth = SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, uv).r;

                if (IsWeaponDepth(centerDepth))
                {
                    float2 vel = SampleClampedVelocity(uv);
                    if (length(vel) < 0.00035)
                    {
                        return half4(centerColor, centerSample.a);
                    }

                    int samples = clamp((int)round(_SampleCount), 4, 20);
                    float jitter = (InterleavedGradientNoise(input.positionCS.xy, 0) - 0.5) / (float)samples;

                    half3 colSum = half3(0.0, 0.0, 0.0);
                    float weightSum = 0.0;

                    for (int i = 0; i < samples; i++)
                    {
                        float t = (((float)i + 0.5) / (float)samples) - 0.5 + jitter;
                        float2 sUV = clamp(uv + vel * t, float2(0.0005, 0.0005), float2(0.9995, 0.9995));
                        half3 sCol = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sUV).rgb;
                        float sDepth = SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, sUV).r;

                        float w = IsWeaponDepth(sDepth) ? 1.0 : 0.42;
                        colSum += sCol * w;
                        weightSum += w;
                    }

                    half3 blurred = colSum / max(weightSum, 0.0001);
                    return half4(blurred, centerSample.a);
                }
                else
                {
                    // World pixel: probe 4 neighbors to see if a fast-moving weapon silhouette streaks over it
                    const float probeOffset = 0.009;
                    float2 bestVel = float2(0.0, 0.0);
                    float bestLen = 0.0;

                    float2 p0 = clamp(uv + float2(probeOffset, 0.0), float2(0.0, 0.0), float2(1.0, 1.0));
                    float2 p1 = clamp(uv + float2(-probeOffset, 0.0), float2(0.0, 0.0), float2(1.0, 1.0));
                    float2 p2 = clamp(uv + float2(0.0, probeOffset), float2(0.0, 0.0), float2(1.0, 1.0));
                    float2 p3 = clamp(uv + float2(0.0, -probeOffset), float2(0.0, 0.0), float2(1.0, 1.0));

                    if (IsWeaponDepth(SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, p0).r))
                    {
                        float2 v = SampleClampedVelocity(p0);
                        float l = length(v);
                        if (l > bestLen) { bestLen = l; bestVel = v; }
                    }
                    if (IsWeaponDepth(SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, p1).r))
                    {
                        float2 v = SampleClampedVelocity(p1);
                        float l = length(v);
                        if (l > bestLen) { bestLen = l; bestVel = v; }
                    }
                    if (IsWeaponDepth(SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, p2).r))
                    {
                        float2 v = SampleClampedVelocity(p2);
                        float l = length(v);
                        if (l > bestLen) { bestLen = l; bestVel = v; }
                    }
                    if (IsWeaponDepth(SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, p3).r))
                    {
                        float2 v = SampleClampedVelocity(p3);
                        float l = length(v);
                        if (l > bestLen) { bestLen = l; bestVel = v; }
                    }

                    if (bestLen < 0.0025)
                    {
                        return half4(centerColor, centerSample.a);
                    }

                    half3 weaponAccum = half3(0.0, 0.0, 0.0);
                    float weaponHits = 0.0;
                    float jitter = (InterleavedGradientNoise(input.positionCS.xy, 0) - 0.5) / 8.0;

                    for (int j = 0; j < 8; j++)
                    {
                        float t = (((float)j + 0.5) / 8.0) - 0.5 + jitter;
                        float2 sUV = clamp(uv + bestVel * t, float2(0.0005, 0.0005), float2(0.9995, 0.9995));
                        float sDepth = SAMPLE_TEXTURE2D_X(_WeaponDepthTex, sampler_PointClamp, sUV).r;
                        if (IsWeaponDepth(sDepth))
                        {
                            weaponAccum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sUV).rgb;
                            weaponHits += 1.0;
                        }
                    }

                    if (weaponHits < 0.5)
                    {
                        return half4(centerColor, centerSample.a);
                    }

                    half3 weaponTrail = weaponAccum / weaponHits;
                    half blendFactor = (half)saturate((weaponHits / 8.0) * 0.65);
                    return half4(lerp(centerColor, weaponTrail, blendFactor), centerSample.a);
                }
            }
            ENDHLSL
        }
    }
}
