Shader "SpaceDorr/CosmicNebulaSkybox"
{
    Properties
    {
        [Header(No Mans Sky Cosmic Gradient)]
        _ZenithColor("Zenith Deep Space", Color) = (0.010, 0.016, 0.055, 1.0)
        _HorizonColor("Galactic Midtone Indigo", Color) = (0.045, 0.068, 0.195, 1.0)
        _NadirColor("Nadir Deep Void", Color) = (0.008, 0.012, 0.038, 1.0)

        [Header(Soft Volumetric Nebula Clouds)]
        _NebulaBlueColor("Nebula Cobalt Blue", Color) = (0.07, 0.24, 0.72, 1.0)
        _NebulaPurpleColor("Nebula Royal Violet", Color) = (0.34, 0.14, 0.68, 1.0)
        _NebulaMagentaColor("Nebula Soft Magenta", Color) = (0.68, 0.20, 0.64, 1.0)
        _NebulaIntensity("Nebula Intensity", Range(0.0, 2.0)) = 0.88
        _NebulaScale("Nebula Cloud Scale", Range(0.6, 4.0)) = 1.65

        [Header(Primary Star Sun Synchronized With Asteroid)]
        _SunDirection("Sun Direction", Vector) = (0.55, 0.72, -0.42, 0.0)
        _SunColor("Sun Core Color", Color) = (1.0, 0.96, 0.88, 1.0)
        _SunHaloColor("Sun Corona Halo", Color) = (0.55, 0.62, 1.0, 1.0)
        _SunSize("Sun Disc Sharpness", Range(200.0, 2000.0)) = 950.0
        _SunIntensity("Sun HDR Intensity", Range(0.5, 8.0)) = 3.2

        [Header(Ultra Sharp HDR Starfield)]
        _StarDensity("Star Density", Range(0.2, 2.0)) = 1.15
        _StarBrightness("Star HDR Brightness", Range(0.4, 4.5)) = 2.1
        _TwinkleSpeed("Star Twinkle Speed", Range(0.0, 4.0)) = 0.9
        _Exposure("Global Exposure", Range(0.4, 2.0)) = 1.0
        _Rotation("Sky Rotation Degrees", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "Skybox"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _HorizonColor;
                float4 _NadirColor;
                float4 _NebulaBlueColor;
                float4 _NebulaPurpleColor;
                float4 _NebulaMagentaColor;
                float  _NebulaIntensity;
                float  _NebulaScale;
                float4 _SunDirection;
                float4 _SunColor;
                float4 _SunHaloColor;
                float  _SunSize;
                float  _SunIntensity;
                float  _StarDensity;
                float  _StarBrightness;
                float  _TwinkleSpeed;
                float  _Exposure;
                float  _Rotation;
            CBUFFER_END

            float3 RotateAroundYInDegrees(float3 v, float degrees)
            {
                float rad = degrees * 0.01745329251;
                float s, c;
                sincos(rad, s, c);
                return float3(v.x * c - v.z * s, v.y, v.x * s + v.z * c);
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0, 0, 0));
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);

                return lerp(nxy0, nxy1, f.z);
            }

            float Fbm(float3 p)
            {
                float val = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    val += amp * Noise3D(p);
                    p = p * 2.04 + float3(19.3, 37.1, 11.7);
                    amp *= 0.5;
                }
                return val;
            }

            // Ultra-crisp pinpoint HDR star layer (stays razor-sharp at 1080p and 4K, triggers soft HDR Bloom)
            float3 SharpStarLayer(float3 dir, float gridScale, float densityBias, float sharpness, float hdrBoost)
            {
                float3 p = dir * gridScale;
                float3 cell = floor(p);
                float3 local = frac(p) - 0.5;

                float3 rnd = Hash33(cell);
                float threshold = saturate(1.0 - 0.13 * densityBias);
                if (rnd.x < threshold) return float3(0.0, 0.0, 0.0);

                float3 starOffset = (rnd - 0.5) * 0.74;
                float3 diff = local - starOffset;
                float distSq = dot(diff, diff);

                float twinkle = 0.84 + 0.16 * sin(_Time.y * _TwinkleSpeed * (1.2 + rnd.y * 2.6) + rnd.z * 6.28318);
                float core = exp(-distSq * sharpness);

                // Subtle diamond sparkle only on rare brightest hero stars
                float sparkle = 0.0;
                if (hdrBoost > 1.2 && rnd.z > 0.78)
                {
                    float ax = abs(diff.x) + abs(diff.z) * 0.5;
                    float ay = abs(diff.y) + abs(diff.z) * 0.5;
                    sparkle = (exp(-ax * 48.0) * exp(-abs(diff.y) * 9.0) + exp(-ay * 48.0) * exp(-abs(diff.x) * 9.0)) * 0.35;
                }

                // Realistic & stylized star temperature palette: icy blue, crisp white, pale violet, warm cream
                float3 tintA = lerp(float3(0.68, 0.84, 1.0), float3(1.0, 0.94, 0.84), rnd.y);
                float3 tint = lerp(tintA, float3(0.92, 0.78, 1.0), saturate((rnd.z - 0.5) * 2.0));
                tint = lerp(tint, float3(1.0, 1.0, 1.0), saturate(core * 1.5));

                float intensity = (core + sparkle) * twinkle * hdrBoost;
                return tint * intensity;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirOS = input.positionOS.xyz;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(RotateAroundYInDegrees(input.dirOS, _Rotation));
                float3 sunDir = normalize(_SunDirection.xyz);

                // 1. Clean No Man's Sky directional sky dome gradient (smooth, painterly, zero banding)
                float upMask = saturate(dir.y * 0.5 + 0.5);
                float horizonGlow = exp(-abs(dir.y) * 2.6);
                float3 baseSky = lerp(_NadirColor.rgb, _ZenithColor.rgb, upMask);
                baseSky = lerp(baseSky, _HorizonColor.rgb, horizonGlow * 0.72);

                // 2. Ethereal tilted galactic nebula belt (clean, atmospheric, never overly noisy)
                float tiltedPlane = dir.y * 0.78 + dir.x * 0.45 - dir.z * 0.25;
                float3 q = dir * _NebulaScale;
                float3 warp = float3(
                    Fbm(q + float3(1.2, 3.4, 0.8)),
                    Fbm(q + float3(5.7, 1.9, 4.3)),
                    Fbm(q + float3(2.4, 6.2, 2.9))
                );

                float cloudA = Fbm(q + warp * 1.15);
                float cloudB = Fbm(q * 1.85 - warp * 0.85 + float3(7.2, 1.5, 4.8));
                float galacticMask = exp(-abs(tiltedPlane + (cloudA - 0.5) * 0.55) * 2.25);

                float blueWisp = smoothstep(0.32, 0.78, cloudA) * lerp(0.30, 1.10, galacticMask);
                float purpleWisp = smoothstep(0.44, 0.84, cloudA * 0.55 + cloudB * 0.55) * lerp(0.20, 1.15, galacticMask);
                float magentaCore = pow(smoothstep(0.52, 0.88, cloudB * 0.7 + cloudA * 0.35), 1.6) * galacticMask;

                float3 col = baseSky;
                col += _NebulaBlueColor.rgb * blueWisp * _NebulaIntensity * 0.62;
                col += _NebulaPurpleColor.rgb * purpleWisp * _NebulaIntensity * 0.65;
                col += _NebulaMagentaColor.rgb * magentaCore * _NebulaIntensity * 0.55;

                // Subtle atmospheric scattering glow toward the primary sun
                float sunDot = saturate(dot(dir, sunDir));
                float wideScatter = pow(sunDot, 4.0) * 0.22;
                float midCorona = pow(sunDot, 36.0) * 0.85;
                float sunDisc = pow(sunDot, _SunSize) * _SunIntensity;
                col += _SunHaloColor.rgb * (wideScatter + midCorona * 0.65);
                col += _SunColor.rgb * (midCorona * 0.45 + sunDisc);

                // 3. Three ultra-sharp procedural HDR star layers (masked gently near sun disc)
                float sunMask = saturate(1.0 - midCorona * 0.85);
                float3 stars = SharpStarLayer(dir, 175.0, _StarDensity * 1.25, 460.0, 0.70);
                stars += SharpStarLayer(dir + float3(0.41, 0.17, 0.69), 96.0, _StarDensity * 0.90, 340.0, 1.15);
                stars += SharpStarLayer(dir + float3(0.83, 0.59, 0.23), 42.0, _StarDensity * 0.55, 240.0, 2.20);

                col += stars * _StarBrightness * sunMask;
                col *= _Exposure;

                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
