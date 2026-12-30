Shader "SpaceDorr/ToonExplosionParticle"
{
    Properties
    {
        [Header(Anime 4 Tone Cel Explosion)]
        _DeepShadowColor ("Deep Shadow Pocket", Color) = (0.22, 0.025, 0.46, 1.0)
        _ShadowColor ("Primary Shadow Dome", Color) = (0.40, 0.05, 0.74, 1.0)
        [HDR] _MidColor ("Midtone Electric Magenta", Color) = (1.46, 0.16, 1.56, 1.0)
        [HDR] _CoreColor ("Core Hot White-Pink", Color) = (2.40, 1.96, 2.55, 1.0)
        [HDR] _RimColor ("Silhouette Lilac Rim", Color) = (1.36, 0.36, 1.56, 1.0)

        [Header(Per Puff Dynamic Data)]
        // x = dissolve (0..1), y = age01 (0..1), z = randomSeed, w = heatBias (-0.5..+0.8)
        _PuffData ("Puff Data (Dissolve, Age, Seed, HeatBias)", Vector) = (0.0, 0.1, 1.0, 0.0)
        // x = wobbleAmp (0 = rigid shard), y = boilTime, z = rimStrength, w = noiseScale
        _PuffStyle ("Puff Style (Wobble, BoilTime, Rim, NoiseScale)", Vector) = (0.24, 0.0, 1.0, 3.1)
        // xyz = cluster center world space, w = cluster radius
        _ExplosionCenter ("Explosion Center WS and Radius", Vector) = (0, 0, 0, 14.0)
        _EdgeWidth ("Cutout Crescent Glow Width", Range(0.02, 0.30)) = 0.11
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "RenderType" = "TransparentCutout"
            "IgnoreProjector" = "True"
        }

        ZWrite On
        Cull Off

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepShadowColor;
                float4 _ShadowColor;
                float4 _MidColor;
                float4 _CoreColor;
                float4 _RimColor;
                float4 _PuffData;
                float4 _PuffStyle;
                float4 _ExplosionCenter;
                float _EdgeWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 localDir : TEXCOORD2;
                float4 color : COLOR;
            };

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 hash33(float3 p3)
            {
                p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yxz + 33.33);
                return frac((p3.xxy + p3.yxx) * p3.zyx);
            }

            float valueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                float n000 = hash31(i + float3(0.0, 0.0, 0.0));
                float n100 = hash31(i + float3(1.0, 0.0, 0.0));
                float n010 = hash31(i + float3(0.0, 1.0, 0.0));
                float n110 = hash31(i + float3(1.0, 1.0, 0.0));
                float n001 = hash31(i + float3(0.0, 0.0, 1.0));
                float n101 = hash31(i + float3(1.0, 0.0, 1.0));
                float n011 = hash31(i + float3(0.0, 1.0, 1.0));
                float n111 = hash31(i + float3(1.0, 1.0, 1.0));

                float nx00 = lerp(n000, n100, u.x);
                float nx10 = lerp(n010, n110, u.x);
                float nx01 = lerp(n001, n101, u.x);
                float nx11 = lerp(n011, n111, u.x);

                float nxy0 = lerp(nx00, nx10, u.y);
                float nxy1 = lerp(nx01, nx11, u.y);

                return lerp(nxy0, nxy1, u.z);
            }

            // 3D Voronoi F1 distance: produces clean circular anime smoke cutout holes
            float voronoi3D(float3 x)
            {
                float3 n = floor(x);
                float3 f = frac(x);
                float minDistSq = 8.0;

                [unroll]
                for (int k = -1; k <= 1; k++)
                {
                    [unroll]
                    for (int j = -1; j <= 1; j++)
                    {
                        [unroll]
                        for (int i = -1; i <= 1; i++)
                        {
                            float3 g = float3((float)i, (float)j, (float)k);
                            float3 o = hash33(n + g);
                            float3 r = g + o - f;
                            float d = dot(r, r);
                            minDistSq = min(minDistSq, d);
                        }
                    }
                }
                return sqrt(minDistSq);
            }

            // 2-octave organic billowing displacement in unit-sphere space
            float cloudBillowDisp(float3 dirOS, float3 seedOff, float boilTime)
            {
                float3 drift1 = float3(0.0, -boilTime * 0.55, boilTime * 0.35);
                float3 drift2 = float3(boilTime * 0.42, -boilTime * 0.85, -boilTime * 0.30);
                float o1 = valueNoise3D(dirOS * 2.05 + seedOff + drift1);
                float o2 = valueNoise3D(dirOS * 4.10 + seedOff * 1.73 + drift2);
                // Slightly puffy rounded lobes (soft peak shaping)
                float combined = o1 * 0.68 + o2 * 0.32;
                return combined * 2.0 - 1.0;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 posOS = input.positionOS.xyz;
                float3 nrmOS = input.normalOS;
                float posLen = length(posOS);
                float3 dirOS = posLen > 0.0001 ? (posOS / posLen) : normalize(nrmOS);

                float wobbleAmp = _PuffStyle.x;
                if (wobbleAmp > 0.0005)
                {
                    float boilTime = _PuffStyle.y;
                    float seed = _PuffData.z;
                    float3 seedOff = float3(seed * 13.73, seed * 29.17, seed * 47.41);

                    float d0 = cloudBillowDisp(dirOS, seedOff, boilTime) * wobbleAmp;

                    // Compute true displaced normal via orthonormal tangent frame
                    float3 upRef = abs(dirOS.y) < 0.92 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                    float3 T = normalize(cross(upRef, dirOS));
                    float3 B = cross(dirOS, T);
                    float eps = 0.065;

                    float3 dirT = normalize(dirOS + T * eps);
                    float3 dirB = normalize(dirOS + B * eps);
                    float dT = cloudBillowDisp(dirT, seedOff, boilTime) * wobbleAmp;
                    float dB = cloudBillowDisp(dirB, seedOff, boilTime) * wobbleAmp;

                    float3 p0 = dirOS * (posLen * (1.0 + d0));
                    float3 pT = dirT * (posLen * (1.0 + dT));
                    float3 pB = dirB * (posLen * (1.0 + dB));

                    posOS = p0;
                    float3 calcN = cross(pT - p0, pB - p0);
                    float calcLen = length(calcN);
                    if (calcLen > 0.00001)
                    {
                        calcN /= calcLen;
                        nrmOS = dot(calcN, dirOS) < 0.0 ? -calcN : calcN;
                    }
                }

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(nrmOS);
                output.localDir = dirOS;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float dissolve = saturate(_PuffData.x);
                float age01 = saturate(_PuffData.y);
                float seed = _PuffData.z;
                float heatBias = _PuffData.w;

                float boilTime = _PuffStyle.y;
                float rimStrength = _PuffStyle.z;
                float noiseScale = max(0.8, _PuffStyle.w);

                float3 dirOS = normalize(input.localDir);
                float3 seedOff = float3(seed * 17.13, seed * 31.41, seed * 53.79);
                float3 flow = float3(0.0, -boilTime * 0.28, boilTime * 0.22);

                // Liquid organic warp + 3D Voronoi circular bubble field
                float fbm1 = valueNoise3D(dirOS * 2.4 + seedOff * 0.6 + flow);
                float fbm2 = valueNoise3D(dirOS * 5.2 + seedOff * 1.3 - flow * 1.4);
                float organicWarp = (fbm1 * 0.65 + fbm2 * 0.35 - 0.5) * 0.34;

                float v1 = voronoi3D(dirOS * noiseScale + seedOff + flow * 0.8 + organicWarp);
                float bubbleField = saturate(v1 * 1.16 + (fbm1 - 0.5) * 0.24 - 0.06);

                // Endpoint-safe dissolve cutout (dissolve=0 -> zero clipping & zero edge specks; dissolve=1 -> 100% clipped)
                float edgeW = max(0.015, _EdgeWidth);
                float cut = dissolve * (1.0 + edgeW) - edgeW;
                float holeVal = bubbleField - cut;
                clip(holeVal - 0.0001);

                // Cross-API safe front/back normal sign
                float faceSign = IS_FRONT_VFACE(isFrontFace, 1.0, -1.0);
                float3 N = normalize(input.normalWS) * faceSign;
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Internal explosion-core cel lighting (mimicking @ducvu_fx glowing inner heart + dark outer violet domes)
                float3 toCenter = _ExplosionCenter.xyz - input.positionWS;
                float distFromCenter = length(toCenter);
                float3 dirToCenter = distFromCenter > 0.001 ? (toCenter / distFromCenter) : float3(0.0, 1.0, 0.0);

                float nDotCore = dot(N, dirToCenter) * 0.5 + 0.5;
                float centerProx = saturate(1.0 - distFromCenter / max(0.5, _ExplosionCenter.w));

                // Dynamic flash-to-billow-to-cool temperature arc across puff lifetime
                float flashPop = (1.0 - smoothstep(0.0, 0.16, age01)) * 0.48;
                float coolDown = smoothstep(0.42, 0.96, age01) * 0.28;

                // Curved anime cel-boundary warp using Voronoi bubbles + fBm for crisp organic crescents & droplets
                float celWarp = (v1 - 0.46) * 0.34 + (fbm1 - 0.5) * 0.26 + (fbm2 - 0.5) * 0.10;
                float heat = nDotCore * 0.58 + centerProx * 0.42 + celWarp + heatBias + flashPop - coolDown;

                // Razor-sharp 4-band anime cel stepping
                float deepToShadow = smoothstep(0.18, 0.21, heat);
                float shadowToMid = smoothstep(0.44, 0.47, heat);
                float midToCore = smoothstep(0.75, 0.78, heat);

                float3 col = lerp(_DeepShadowColor.rgb, _ShadowColor.rgb, deepToShadow);
                col = lerp(col, _MidColor.rgb, shadowToMid);
                col = lerp(col, _CoreColor.rgb, midToCore);

                // Signature @ducvu_fx crisp luminous lilac-pink silhouette rim around outer violet domes
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, 2.2) + (fbm1 - 0.5) * 0.11;
                float rimStep = smoothstep(0.45, 0.50, fresnel) * saturate(rimStrength);
                col = lerp(col, _RimColor.rgb, rimStep * (1.0 - midToCore) * 0.92);

                // Crisp glowing electric-magenta crescent rim around carved-out circular Voronoi holes
                float holeRim = (1.0 - smoothstep(0.0, edgeW, holeVal)) * step(0.002, dissolve);
                float3 holeEdgeCol = lerp(_MidColor.rgb * 1.32, _CoreColor.rgb, (1.0 - age01) * 0.52);
                col = lerp(col, holeEdgeCol, holeRim);

                // Incandescent hollow cavity seen on backfaces through opening cutout windows
                float isBack = IS_FRONT_VFACE(isFrontFace, 0.0, 1.0);
                if (isBack > 0.5)
                {
                    float innerGlow = saturate(0.72 - age01 * 0.55 + centerProx * 0.25);
                    float3 cavityCol = lerp(_MidColor.rgb * 1.15, _CoreColor.rgb, innerGlow);
                    float backRim = pow(1.0 - ndotv, 1.8);
                    cavityCol = lerp(cavityCol, _ShadowColor.rgb * 1.35, smoothstep(0.55, 0.85, backRim) * 0.45);
                    col = lerp(cavityCol, holeEdgeCol, holeRim * 0.75);
                }

                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
