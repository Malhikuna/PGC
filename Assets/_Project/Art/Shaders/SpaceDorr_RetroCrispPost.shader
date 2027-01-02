Shader "SpaceDorr/PostProcess/RetroCrispPost"
{
    Properties
    {
        _OutlineStrength ("Outline Strength", Range(0, 1)) = 0.50
        _OutlineThickness ("Outline Thickness", Range(0.5, 3.0)) = 1.0
        _OutlineTint ("Outline Tint (RGB)", Color) = (0.14, 0.16, 0.24, 1.0)
        _DepthThreshold ("Depth Threshold", Range(0.05, 2.0)) = 0.35
        _NormalThreshold ("Normal Threshold", Range(0.1, 1.5)) = 0.42
        _OutlineFadeStart ("Outline Fade Start", Float) = 35.0
        _OutlineFadeEnd ("Outline Fade End", Float) = 95.0
        _PosterizeSteps ("Posterize Steps", Range(4, 24)) = 11.0
        _PosterizeSoftness ("Posterize Softness", Range(0.05, 0.5)) = 0.35
        _PosterizeStrength ("Posterize Strength", Range(0, 1)) = 0.35
        _DitherStrength ("Bayer Dither Strength", Range(0, 0.08)) = 0.018
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "RetroCrispFullScreenPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _OutlineStrength;
                float _OutlineThickness;
                float4 _OutlineTint;
                float _DepthThreshold;
                float _NormalThreshold;
                float _OutlineFadeStart;
                float _OutlineFadeEnd;
                float _PosterizeSteps;
                float _PosterizeSoftness;
                float _PosterizeStrength;
                float _DitherStrength;
            CBUFFER_END

            static const float kBayer4x4[16] =
            {
                 0.0/16.0 - 0.5,  8.0/16.0 - 0.5,  2.0/16.0 - 0.5, 10.0/16.0 - 0.5,
                12.0/16.0 - 0.5,  4.0/16.0 - 0.5, 14.0/16.0 - 0.5,  6.0/16.0 - 0.5,
                 3.0/16.0 - 0.5, 11.0/16.0 - 0.5,  1.0/16.0 - 0.5,  9.0/16.0 - 0.5,
                15.0/16.0 - 0.5,  7.0/16.0 - 0.5, 13.0/16.0 - 0.5,  5.0/16.0 - 0.5
            };

            float GetLinearEyeDepthAt(float2 uv)
            {
                float d = SampleSceneDepth(uv);
                return LinearEyeDepth(d, _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float rawDepth = SampleSceneDepth(uv);

                // Skybox early-out: jaga langit & bintang tetap bersih
                #if UNITY_REVERSED_Z
                    if (rawDepth <= 0.00001) return src;
                #else
                    if (rawDepth >= 0.99999) return src;
                #endif

                float3 col = src.rgb;

                // 1. Subtle 4x4 Ordered Bayer Dither
                int2 px = int2(input.positionCS.xy) & 3;
                float bayer = kBayer4x4[px.y * 4 + px.x];
                col = max(0.0, col + bayer * _DitherStrength);

                // 2. Soft Luminance Posterization (tetap cerah & tidak merusak saturasi)
                if (_PosterizeStrength > 0.001)
                {
                    float luma = dot(col, float3(0.2126, 0.7152, 0.0722));
                    float steps = max(4.0, _PosterizeSteps);
                    float scaled = luma * steps;
                    float band = floor(scaled);
                    float fracPart = scaled - band;
                    float soft = smoothstep(0.5 - _PosterizeSoftness, 0.5 + _PosterizeSoftness, fracPart);
                    float qLuma = (band + soft) / steps;
                    float ratio = qLuma / max(luma, 0.0005);
                    float3 posterCol = col * lerp(1.0, ratio, 0.85);
                    col = lerp(col, posterCol, _PosterizeStrength);
                }

                // 3. Roberts-Cross Depth + Normal Edge Detection dengan fade jarak
                if (_OutlineStrength > 0.001)
                {
                    float centerEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                    float distFade = smoothstep(_OutlineFadeEnd, _OutlineFadeStart, centerEye);

                    if (distFade > 0.001)
                    {
                        float resScale = max(0.5, _ScreenParams.y / 1080.0);
                        float2 stepUv = _BlitTexture_TexelSize.xy * _OutlineThickness * resScale;

                        float2 uv0 = uv + float2(-stepUv.x, -stepUv.y);
                        float2 uv1 = uv + float2( stepUv.x,  stepUv.y);
                        float2 uv2 = uv + float2(-stepUv.x,  stepUv.y);
                        float2 uv3 = uv + float2( stepUv.x, -stepUv.y);

                        float d0 = GetLinearEyeDepthAt(uv0);
                        float d1 = GetLinearEyeDepthAt(uv1);
                        float d2 = GetLinearEyeDepthAt(uv2);
                        float d3 = GetLinearEyeDepthAt(uv3);

                        float dDiff = sqrt(pow(d1 - d0, 2.0) + pow(d3 - d2, 2.0)) / max(centerEye * 0.25, 0.25);
                        float depthEdge = smoothstep(_DepthThreshold, _DepthThreshold + 0.35, dDiff);

                        float3 n0 = SampleSceneNormals(uv0);
                        float3 n1 = SampleSceneNormals(uv1);
                        float3 n2 = SampleSceneNormals(uv2);
                        float3 n3 = SampleSceneNormals(uv3);

                        float3 nDiff0 = n1 - n0;
                        float3 nDiff1 = n3 - n2;
                        float nMag = sqrt(dot(nDiff0, nDiff0) + dot(nDiff1, nDiff1));
                        float normalEdge = smoothstep(_NormalThreshold, _NormalThreshold + 0.35, nMag);

                        float edge = max(depthEdge, normalEdge) * distFade;
                        float3 tintedOutline = col * _OutlineTint.rgb;
                        col = lerp(col, tintedOutline, edge * _OutlineStrength);
                    }
                }

                return half4(col, src.a);
            }
            ENDHLSL
        }
    }
}
