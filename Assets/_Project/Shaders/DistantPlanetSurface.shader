Shader "SpaceDorr/DistantPlanetSurface"
{
    Properties
    {
        [Header(Stylized Planet Palette)]
        _BandColorA("Primary Atmosphere Band", Color) = (0.18, 0.26, 0.58, 1.0)
        _BandColorB("Secondary Cloud Band", Color) = (0.46, 0.24, 0.68, 1.0)
        _BandColorC("Accent Swirl Band", Color) = (0.82, 0.62, 0.78, 1.0)
        _NightSkyBlend("Shadow Space Blend", Color) = (0.025, 0.036, 0.105, 1.0)

        [Header(Atmosphere and Sun Lighting)]
        _SunDirection("Sun Direction", Vector) = (0.55, 0.72, -0.42, 0.0)
        _AtmoRimColor("Atmosphere Rim Color", Color) = (0.35, 0.72, 1.0, 1.0)
        _AtmoRimPower("Atmosphere Rim Power", Range(1.5, 8.0)) = 3.4
        _AtmoRimIntensity("Atmosphere Rim Intensity", Range(0.0, 3.0)) = 1.45
        _BandFrequency("Band Frequency", Range(2.0, 18.0)) = 8.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry-10"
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 localPos   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BandColorA;
                float4 _BandColorB;
                float4 _BandColorC;
                float4 _NightSkyBlend;
                float4 _SunDirection;
                float4 _AtmoRimColor;
                float  _AtmoRimPower;
                float  _AtmoRimIntensity;
                float  _BandFrequency;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normalize(normInputs.normalWS);
                output.localPos = normalize(input.positionOS.xyz);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 sunDir = normalize(_SunDirection.xyz);

                // Stylized No Man's Sky banded gas-giant clouds
                float lat = input.localPos.y;
                float swirl = sin(input.localPos.x * 5.0 + lat * 7.0) * 0.08 + cos(input.localPos.z * 6.0 - lat * 5.0) * 0.06;
                float band = sin((lat + swirl) * _BandFrequency) * 0.5 + 0.5;
                float fineBand = sin((lat - swirl * 1.4) * (_BandFrequency * 2.2)) * 0.5 + 0.5;

                float3 surface = lerp(_BandColorA.rgb, _BandColorB.rgb, smoothstep(0.2, 0.8, band));
                surface = lerp(surface, _BandColorC.rgb, smoothstep(0.68, 0.96, fineBand) * 0.55);

                // Crisp planetary day/night terminator synchronized with the skybox sun
                float ndotl = dot(n, sunDir);
                float dayMask = smoothstep(-0.18, 0.35, ndotl);
                float diffuse = saturate(ndotl * 0.85 + 0.15);

                // Atmospheric Fresnel rim scattering strongest on the sunlit limb
                float fresnel = pow(1.0 - saturate(dot(n, viewDir)), _AtmoRimPower);
                float sunlitRim = lerp(0.18, 1.0, smoothstep(-0.25, 0.45, ndotl));
                float3 atmoGlow = _AtmoRimColor.rgb * (fresnel * _AtmoRimIntensity * sunlitRim);

                // Blend the dark hemisphere gracefully into the deep space sky color so it integrates seamlessly!
                float3 litPlanet = surface * (0.20 + 0.95 * diffuse);
                float3 finalCol = lerp(_NightSkyBlend.rgb, litPlanet, dayMask) + atmoGlow;

                return float4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
