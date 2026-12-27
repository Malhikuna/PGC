Shader "SpaceDorr/ToonExplosionParticle"
{
    Properties
    {
        [Header(Anime 3 Tone Cel Explosion)]
        _ShadowColor ("Shadow Dome Color", Color) = (0.29, 0.04, 0.50, 1.0)
        [HDR] _MidColor ("Midtone Neon Pink", Color) = (1.15, 0.16, 1.25, 1.0)
        [HDR] _CoreColor ("Core Hot White-Pink", Color) = (1.85, 1.55, 1.95, 1.0)
        [HDR] _RimColor ("Silhouette Rim Color", Color) = (1.12, 0.30, 1.32, 1.0)

        [Header(Cluster Lighting and Cutout)]
        _ExplosionCenter ("Explosion Center WS", Vector) = (0, 0, 0, 0)
        _ClusterRadius ("Cluster Radius", Float) = 14.0
        _NoiseScale ("Bubble Cutout Scale", Range(0.5, 10.0)) = 3.2
        _EdgeWidth ("Cutout Glow Width", Range(0.01, 0.35)) = 0.10
        _WobbleAmp ("Vertex Wobble Amount", Range(0.0, 0.25)) = 0.075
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
                float4 _ShadowColor;
                float4 _MidColor;
                float4 _CoreColor;
                float4 _RimColor;
                float4 _ExplosionCenter;
                float _ClusterRadius;
                float _NoiseScale;
                float _EdgeWidth;
                float _WobbleAmp;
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

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 rawDir = length(input.positionOS.xyz) > 0.0001
                    ? normalize(input.positionOS.xyz)
                    : float3(0.0, 1.0, 0.0);

                float wobble = valueNoise3D(rawDir * 2.4 + _Time.y * 1.4) * 2.0 - 1.0;
                float3 displacedOS = input.positionOS.xyz + input.normalOS * (wobble * _WobbleAmp);

                VertexPositionInputs posInputs = GetVertexPositionInputs(displacedOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.localDir = rawDir;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float lifeT = saturate(1.0 - input.color.a);
                float3 dirOS = normalize(input.localDir);

                // Seamless 3D rounded bubble cutout noise
                float n1 = valueNoise3D(dirOS * _NoiseScale);
                float n2 = valueNoise3D(dirOS * (_NoiseScale * 2.05) + float3(3.7, 7.1, 2.3));
                float cellular = 0.5 + 0.5 * sin(dirOS.x * _NoiseScale * 2.2) * cos(dirOS.y * _NoiseScale * 2.2) * sin(dirOS.z * _NoiseScale * 2.2);
                float bubbleNoise = saturate(n1 * 0.56 + n2 * 0.29 + cellular * 0.15);

                // Stay solid & puffy for first 30% of lifetime, then carve round anime holes
                float dissolveThreshold = saturate((lifeT - 0.30) / 0.70);
                float holeVal = bubbleNoise - dissolveThreshold;
                clip(holeVal);

                // Cross-API safe front/back normal sign
                float faceSign = IS_FRONT_VFACE(isFrontFace, 1.0, -1.0);
                float3 N = normalize(input.normalWS) * faceSign;
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 3-tone anime cel shading driven by proximity & orientation toward explosion core
                float3 toCenter = _ExplosionCenter.xyz - input.positionWS;
                float distFromCenter = length(toCenter);
                float3 dirToCenter = distFromCenter > 0.001 ? (toCenter / distFromCenter) : float3(0.0, 1.0, 0.0);

                float nDotCore = dot(N, dirToCenter) * 0.5 + 0.5;
                float centerProx = saturate(1.0 - distFromCenter / max(0.5, _ClusterRadius));
                float lifeHeatShift = lerp(0.32, -0.22, smoothstep(0.05, 0.85, lifeT));
                float heat = nDotCore * 0.58 + centerProx * 0.56 + (bubbleNoise - 0.5) * 0.22 + lifeHeatShift;

                // Crisp anime stepped bands
                float midBand = smoothstep(0.46, 0.49, heat);
                float coreBand = smoothstep(0.76, 0.79, heat);
                float3 col = lerp(_ShadowColor.rgb, _MidColor.rgb, midBand);
                col = lerp(col, _CoreColor.rgb, coreBand);

                // Luminous lilac-pink silhouette rim on outer shadow domes
                float rim = pow(1.0 - saturate(dot(N, V)), 2.3);
                float rimStep = smoothstep(0.42, 0.49, rim);
                col = lerp(col, _RimColor.rgb, rimStep * (1.0 - coreBand) * 0.85);

                // Glowing crescent edge around cutout holes
                float holeRim = (1.0 - smoothstep(0.0, _EdgeWidth, holeVal)) * step(0.01, dissolveThreshold);
                col = lerp(col, _MidColor.rgb * 1.35, holeRim);

                // Glowing hot magenta interior when viewing inner backfaces through opening holes
                float isBack = IS_FRONT_VFACE(isFrontFace, 0.0, 1.0);
                float3 interiorCol = lerp(_MidColor.rgb, _CoreColor.rgb, 0.45 * (1.0 - lifeT));
                col = lerp(col, interiorCol, isBack);

                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
