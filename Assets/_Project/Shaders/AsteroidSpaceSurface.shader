Shader "SpaceDorr/AsteroidSpaceSurface"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.95, 0.95, 0.98, 1.0)

        [Header(Virtual Space Lighting)]
        _VirtualSunDir("Virtual Sun Direction", Vector) = (0.55, 0.72, -0.42, 0.0)
        _SunColor("Virtual Sun Color", Color) = (1.0, 0.97, 0.93, 1.0)
        _SunIntensity("Sun Intensity", Range(0.0, 3.0)) = 1.35

        _BackFillDir("Cosmic Back Fill Direction", Vector) = (-0.60, -0.45, 0.65, 0.0)
        _BackFillColor("Cosmic Back Fill Color", Color) = (0.34, 0.36, 0.58, 1.0)
        _AmbientColor("Crater Ambient Color", Color) = (0.30, 0.30, 0.38, 1.0)

        [Header(Cosmic Rim and Relief)]
        _RimColor("Rim Color", Color) = (0.58, 0.44, 0.95, 1.0)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 2.6
        _RimIntensity("Rim Intensity", Range(0.0, 2.0)) = 0.58
        _MicroContrast("Surface Contrast", Range(0.5, 2.5)) = 1.28
        _RockSheen("Rocky Specular Sheen", Range(0.0, 0.6)) = 0.16
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _VirtualSunDir;
                float4 _SunColor;
                float  _SunIntensity;
                float4 _BackFillDir;
                float4 _BackFillColor;
                float4 _AmbientColor;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float  _MicroContrast;
                float  _RockSheen;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS   = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 rawTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                float3 liftedAlbedo = saturate(rawTex * 1.25 + 0.08) * _BaseColor.rgb;
                float3 albedo = saturate((liftedAlbedo - 0.5) * _MicroContrast + 0.5);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Primary virtual space sun (zero Unity Lights -> zero bleed into station)
                float3 sunDir = normalize(_VirtualSunDir.xyz);
                float rawNdotL = dot(normalWS, sunDir);
                float wrappedDiffuse = saturate(rawNdotL * 0.65 + 0.35);
                float crispDiffuse = saturate(rawNdotL);
                float sunFactor = lerp(wrappedDiffuse * wrappedDiffuse, crispDiffuse, 0.60);

                // Subtle rocky specular sheen to accentuate 3D crater rims
                float3 halfVec = normalize(sunDir + viewDirWS);
                float spec = pow(saturate(dot(normalWS, halfVec)), 14.0) * _RockSheen * crispDiffuse;

                // Cool cobalt-violet nebula bounce on shadowed hemisphere so rock contours are always clear
                float3 backDir = normalize(_BackFillDir.xyz);
                float backNdotL = saturate(dot(normalWS, backDir) * 0.55 + 0.45);

                // Violet-blue cosmic Fresnel rim harmonizing with the cosmic nebula skybox
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                float rimMask = lerp(0.65, 1.0, wrappedDiffuse);
                float3 rimTerm = _RimColor.rgb * (fresnel * _RimIntensity * rimMask);

                float3 lighting = _AmbientColor.rgb
                                + (_SunColor.rgb * (_SunIntensity * sunFactor))
                                + (_BackFillColor.rgb * (backNdotL * 0.72));

                float3 finalColor = albedo * lighting + (_SunColor.rgb * spec) + rimTerm;
                finalColor = MixFog(finalColor, input.fogFactor);

                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            float DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0.0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                return float4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
