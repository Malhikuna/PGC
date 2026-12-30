using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Pembangun layer mesh & ParticleSystem untuk ledakan anime cel-shaded <see cref="SpaceshipExplosion"/>.
    /// </summary>
    public partial class SpaceshipExplosion
    {
        private void BuildExplosionRig()
        {
            m_sharedMpb = new MaterialPropertyBlock();

            Quaternion artisticBasis = ComputeCameraAwareBasis();

            BuildKineticImpactRig(artisticBasis);
            BuildAnimeCloudClusterRig(artisticBasis);
            BuildDebrisShardsRig(artisticBasis);

            CreateAnimeFlashAndHaloParticles();
            CreateAmbientGlowAuraLayer();
            CreateAnimeDotSparksAndStreaksLayers();

            m_explosionLight = gameObject.AddComponent<Light>();
            m_explosionLight.type = LightType.Point;
            m_explosionLight.color = new Color(1.0f, 0.88f, 1.0f);
            m_explosionLight.intensity = 165f * m_scaleMultiplier;
            m_explosionLight.range = 95f * m_scaleMultiplier;
            m_explosionLight.shadows = LightShadows.None;
        }

        private Quaternion ComputeCameraAwareBasis()
        {
            Vector3 toCam = Vector3.back;
            if (Camera.main != null)
            {
                Vector3 diff = Camera.main.transform.position - transform.position;
                if (diff.sqrMagnitude > 0.01f)
                {
                    toCam = diff.normalized;
                }
            }

            Vector3 refUp = Mathf.Abs(Vector3.Dot(toCam, Vector3.up)) < 0.94f ? Vector3.up : Vector3.right;
            Quaternion facingCam = Quaternion.LookRotation(toCam, refUp);

            // Variasikan roll & kemiringan 3D agar tiap ledakan unik namun tetap menjaga siluet asimetris ikonik
            float roll = Random.Range(-32f, 32f) + (Random.value > 0.5f ? 0f : 180f);
            float tiltX = Random.Range(-18f, 18f);
            float tiltY = Random.Range(-22f, 22f);
            return facingCam * Quaternion.Euler(tiltX, tiltY, roll);
        }

        private MeshRenderer CreateMeshChild(string childName, Mesh mesh, Material mat, out Transform childTransform)
        {
            GameObject obj = new GameObject(childName);
            obj.transform.SetParent(transform, false);
            childTransform = obj.transform;

            MeshFilter mf = obj.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        private void BuildKineticImpactRig(Quaternion artisticBasis)
        {
            // 1. Kilatan inti cel-shaded Frame-0 (terbelah oleh lubang Voronoi)
            m_coreFlashRenderer = CreateMeshChild(
                "Impact_CoreFlash",
                SpaceshipVFXTextures.CachedIcosphereMesh,
                SpaceshipVFXTextures.ToonDissolveFireMat,
                out m_coreFlashTransform
            );
            m_coreFlashTransform.localRotation = Random.rotation;

            // 2. 18 duri impak anime 3D memancar radial
            m_impactSpikesRenderer = CreateMeshChild(
                "Impact_3DAnimeSpikes",
                SpaceshipVFXTextures.CachedImpactSpikesMesh,
                SpaceshipVFXTextures.AdditiveImpactSpikesMat,
                out m_impactSpikesTransform
            );
            m_impactSpikesTransform.localRotation = artisticBasis * Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(-20f, 20f), Random.Range(0f, 360f));

            // 3. Cincin gelombang kejut seismik utama (dimiringkan agar tidak terlihat tipis edge-on)
            m_primaryRingRenderer = CreateMeshChild(
                "Impact_3DShockwavePrimary",
                SpaceshipVFXTextures.CachedShockwaveRingMesh,
                SpaceshipVFXTextures.AdditiveShockwaveBandMat,
                out m_primaryRingTransform
            );
            float primaryPitch = Random.Range(54f, 74f) * (Random.value > 0.5f ? 1f : -1f);
            float primaryRoll = Random.Range(-35f, 35f);
            m_primaryRingTransform.localRotation = artisticBasis * Quaternion.Euler(primaryPitch, Random.Range(-20f, 20f), primaryRoll);

            // 4. Cincin aksen sekunder dengan sudut berlawanan
            m_secondaryRingRenderer = CreateMeshChild(
                "Impact_3DShockwaveSecondary",
                SpaceshipVFXTextures.CachedShockwaveRingMesh,
                SpaceshipVFXTextures.AdditiveShockwaveBandMat,
                out m_secondaryRingTransform
            );
            m_secondaryRingTransform.localRotation = artisticBasis * Quaternion.Euler(-primaryPitch * 0.78f, Random.Range(-35f, 35f), primaryRoll + Random.Range(55f, 110f));

            // 5. Ledakan duri sekunder off-center (+0,085 detik)
            m_secondaryPopRenderer = CreateMeshChild(
                "Impact_SecondaryPopSpikes",
                SpaceshipVFXTextures.CachedImpactSpikesMesh,
                SpaceshipVFXTextures.AdditiveImpactSpikesMat,
                out m_secondaryPopTransform
            );
            Vector3 popOffsetLocal = new Vector3(Random.Range(-2.8f, 2.8f), Random.Range(-2.0f, 2.8f), Random.Range(0.8f, 2.4f)) * m_scaleMultiplier;
            m_secondaryPopTransform.localPosition = artisticBasis * popOffsetLocal;
            m_secondaryPopTransform.localRotation = Random.rotation;
            m_secondaryPopTransform.localScale = Vector3.zero;
            m_secondaryPopRenderer.enabled = false;
        }

        private void BuildAnimeCloudClusterRig(Quaternion artisticBasis)
        {
            const int k_TotalPuffs = 26;
            m_cloudPuffs = new CloudPuff[k_TotalPuffs];

            Mesh isoMesh = SpaceshipVFXTextures.CachedIcosphereMesh;
            Material toonMat = SpaceshipVFXTextures.ToonDissolveFireMat;
            int idx = 0;

            // Grup A (0..4): 5 lobe inti pijar putih-pink
            Vector3[] coreDirs = new Vector3[]
            {
                new Vector3(0.0f, 0.1f, 0.25f),
                new Vector3(0.85f, 0.45f, 0.35f),
                new Vector3(-0.75f, 0.55f, 0.20f),
                new Vector3(0.45f, -0.65f, 0.40f),
                new Vector3(-0.35f, 0.20f, -0.70f)
            };
            for (int i = 0; i < 5; i++)
            {
                Vector3 dir = (artisticBasis * (coreDirs[i] + Random.insideUnitSphere * 0.22f)).normalized;
                float baseDist = (i == 0 ? 0.35f : Random.Range(1.2f, 2.5f)) * m_scaleMultiplier;
                float driftDist = Random.Range(0.9f, 2.0f) * m_scaleMultiplier;

                m_cloudPuffs[idx++] = CreateCloudPuffNode(
                    "Cloud_Core_" + i,
                    isoMesh,
                    toonMat,
                    startOffset: dir * (baseDist * 0.28f),
                    endOffset: dir * (baseDist + driftDist),
                    jetAxis: dir,
                    peakDiameter: Random.Range(4.8f, 6.8f) * m_scaleMultiplier,
                    birthDelay: i == 0 ? 0.0f : Random.Range(0.0f, 0.025f),
                    lifetime: Random.Range(0.68f, 0.92f),
                    popDuration: 0.085f,
                    dissolveStart: Random.Range(0.32f, 0.40f),
                    heatBias: Random.Range(0.50f, 0.68f),
                    wobbleAmp: Random.Range(0.18f, 0.23f),
                    noiseScale: Random.Range(2.6f, 3.2f),
                    rimStrength: 0.55f,
                    peakStretch: 1.0f
                );
            }

            // Grup B (5..9): 5 kubah bayangan ungu dominan (index 0 adalah kubah jangkar depan-bawah)
            Vector3[] heroLayout = new Vector3[]
            {
                new Vector3(-0.62f, -0.52f, 0.44f),
                new Vector3(-0.76f, 0.42f, 0.14f),
                new Vector3(0.82f, 0.22f, 0.18f),
                new Vector3(0.18f, 0.84f, -0.20f),
                new Vector3(0.56f, -0.56f, -0.26f)
            };
            float[] heroDiameters = new float[] { 10.2f, 7.8f, 8.2f, 7.2f, 7.4f };
            float[] heroOffsets = new float[] { 4.8f, 4.9f, 5.1f, 4.6f, 4.7f };

            for (int i = 0; i < 5; i++)
            {
                Vector3 jitter = new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.14f, 0.14f), Random.Range(-0.12f, 0.12f));
                Vector3 dir = (artisticBasis * (heroLayout[i] + jitter)).normalized;
                float endDist = heroOffsets[i] * Random.Range(0.92f, 1.12f) * m_scaleMultiplier;

                m_cloudPuffs[idx++] = CreateCloudPuffNode(
                    "Cloud_HeroDome_" + i,
                    isoMesh,
                    toonMat,
                    startOffset: dir * (endDist * 0.22f),
                    endOffset: dir * (endDist + Random.Range(1.6f, 2.7f) * m_scaleMultiplier),
                    jetAxis: dir,
                    peakDiameter: heroDiameters[i] * Random.Range(0.92f, 1.08f) * m_scaleMultiplier,
                    birthDelay: Random.Range(0.01f, 0.042f),
                    lifetime: Random.Range(1.16f, 1.44f),
                    popDuration: Random.Range(0.12f, 0.16f),
                    dissolveStart: Random.Range(0.42f, 0.50f),
                    heatBias: i == 0 ? -0.14f : Random.Range(-0.12f, -0.04f),
                    wobbleAmp: Random.Range(0.22f, 0.27f),
                    noiseScale: Random.Range(2.3f, 2.85f),
                    rimStrength: i == 0 ? 1.08f : 0.96f,
                    peakStretch: 1.04f
                );
            }

            // Grup C (10..18): 9 lobe tengah pengunci siluet cauliflower
            const float k_GoldenAngle = 2.3999632f;
            for (int i = 0; i < 9; i++)
            {
                float y = 1f - (i + 0.5f) * (2f / 9f);
                float rad = Mathf.Sqrt(Mathf.Max(0.01f, 1f - y * y));
                float theta = i * k_GoldenAngle + Random.Range(-0.25f, 0.25f);
                Vector3 localDir = new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad * 0.85f);
                Vector3 dir = (artisticBasis * localDir).normalized;
                float endDist = Random.Range(3.2f, 5.6f) * m_scaleMultiplier;

                m_cloudPuffs[idx++] = CreateCloudPuffNode(
                    "Cloud_MidLobe_" + i,
                    isoMesh,
                    toonMat,
                    startOffset: dir * (endDist * 0.22f),
                    endOffset: dir * (endDist + Random.Range(1.4f, 2.8f) * m_scaleMultiplier),
                    jetAxis: dir,
                    peakDiameter: Random.Range(4.4f, 6.5f) * m_scaleMultiplier,
                    birthDelay: Random.Range(0.012f, 0.068f),
                    lifetime: Random.Range(0.92f, 1.26f),
                    popDuration: Random.Range(0.10f, 0.15f),
                    dissolveStart: Random.Range(0.37f, 0.46f),
                    heatBias: Random.Range(0.04f, 0.26f),
                    wobbleAmp: Random.Range(0.24f, 0.29f),
                    noiseScale: Random.Range(2.8f, 3.5f),
                    rimStrength: 0.88f,
                    peakStretch: 1.08f
                );
            }

            // Grup D (19..25): 7 lobe plume semburan direksional di 3 sumbu asimetris
            float baseJetAngle = Random.Range(0.25f, 1.15f);
            float[] jetAngles = new float[]
            {
                baseJetAngle,
                baseJetAngle + Random.Range(1.95f, 2.35f),
                baseJetAngle + Random.Range(3.95f, 4.45f)
            };
            int[] puffsPerJet = new int[] { 3, 2, 2 };

            for (int j = 0; j < 3; j++)
            {
                float ang = jetAngles[j];
                float depthBias = (j == 0 ? 0.22f : (j == 1 ? -0.35f : 0.30f));
                Vector3 jetDirLocal = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), depthBias).normalized;
                Vector3 jetDirWS = (artisticBasis * jetDirLocal).normalized;

                int count = puffsPerJet[j];
                for (int k = 0; k < count; k++)
                {
                    float stepT = (k + 1f) / count;
                    Vector3 perpJitter = Random.insideUnitSphere * (0.65f * m_scaleMultiplier);
                    float startDist = Mathf.Lerp(1.6f, 3.4f, stepT) * m_scaleMultiplier;
                    float endDist = Mathf.Lerp(5.8f, j == 0 ? 12.6f : 10.2f, stepT) * m_scaleMultiplier;
                    float diam = Mathf.Lerp(5.6f, 3.4f, stepT) * Random.Range(0.92f, 1.08f) * m_scaleMultiplier;

                    m_cloudPuffs[idx++] = CreateCloudPuffNode(
                        $"Cloud_Plume_{j}_{k}",
                        isoMesh,
                        toonMat,
                        startOffset: jetDirWS * startDist,
                        endOffset: jetDirWS * endDist + perpJitter,
                        jetAxis: jetDirWS,
                        peakDiameter: diam,
                        birthDelay: k * 0.028f + Random.Range(0.0f, 0.015f),
                        lifetime: Mathf.Lerp(1.06f, 0.86f, stepT) * Random.Range(0.94f, 1.08f),
                        popDuration: 0.11f,
                        dissolveStart: Mathf.Lerp(0.36f, 0.44f, stepT),
                        heatBias: Mathf.Lerp(0.22f, -0.06f, stepT),
                        wobbleAmp: Random.Range(0.24f, 0.30f),
                        noiseScale: Random.Range(3.0f, 3.8f),
                        rimStrength: 0.94f,
                        peakStretch: Mathf.Lerp(1.26f, 1.46f, stepT)
                    );
                }
            }
        }

        private CloudPuff CreateCloudPuffNode(
            string childName,
            Mesh mesh,
            Material mat,
            Vector3 startOffset,
            Vector3 endOffset,
            Vector3 jetAxis,
            float peakDiameter,
            float birthDelay,
            float lifetime,
            float popDuration,
            float dissolveStart,
            float heatBias,
            float wobbleAmp,
            float noiseScale,
            float rimStrength,
            float peakStretch)
        {
            MeshRenderer mr = CreateMeshChild(childName, mesh, mat, out Transform tr);
            tr.localPosition = startOffset;
            tr.localScale = Vector3.zero;
            mr.enabled = false;

            Quaternion baseRot = peakStretch > 1.12f
                ? Quaternion.LookRotation(jetAxis.sqrMagnitude > 0.001f ? jetAxis.normalized : Vector3.forward) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f))
                : Random.rotation;

            tr.localRotation = baseRot;

            return new CloudPuff
            {
                transform = tr,
                renderer = mr,
                startOffset = startOffset,
                endOffset = endOffset,
                jetAxis = jetAxis.sqrMagnitude > 0.001f ? jetAxis.normalized : Vector3.up,
                baseRotation = baseRot,
                angularVelocity = Random.onUnitSphere * Random.Range(14f, 38f),
                peakDiameter = peakDiameter,
                birthDelay = birthDelay,
                lifetime = lifetime,
                popDuration = popDuration,
                dissolveStart = dissolveStart,
                seed = Random.Range(1.0f, 97.0f),
                heatBias = heatBias,
                wobbleAmp = wobbleAmp,
                noiseScale = noiseScale,
                rimStrength = rimStrength,
                peakStretch = peakStretch,
                active = true
            };
        }

        private void BuildDebrisShardsRig(Quaternion artisticBasis)
        {
            const int k_ShardCount = 10;
            m_debrisShards = new DebrisShard[k_ShardCount];

            Mesh shardMesh = SpaceshipVFXTextures.CachedDebrisShardMesh;
            Material toonMat = SpaceshipVFXTextures.ToonDissolveFireMat;
            Material trailMat = SpaceshipVFXTextures.AdditiveLaserBeamMat;

            Gradient trailGrad = new Gradient();
            trailGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.90f, 1.0f), 0.0f),
                    new GradientColorKey(new Color(1.0f, 0.22f, 0.92f), 0.38f),
                    new GradientColorKey(new Color(0.45f, 0.08f, 0.85f), 1.0f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.95f, 0.0f),
                    new GradientAlphaKey(0.55f, 0.45f),
                    new GradientAlphaKey(0.0f, 1.0f)
                }
            );

            for (int i = 0; i < k_ShardCount; i++)
            {
                MeshRenderer mr = CreateMeshChild("Debris_Shard_" + i, shardMesh, toonMat, out Transform tr);

                float angle = (i / (float)k_ShardCount) * Mathf.PI * 2f + Random.Range(-0.24f, 0.24f);
                Vector3 localDir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Random.Range(-0.68f, 0.68f)).normalized;
                Vector3 worldDir = (artisticBasis * localDir).normalized;

                tr.localPosition = worldDir * Random.Range(1.2f, 2.8f) * m_scaleMultiplier;
                tr.localRotation = Random.rotation;

                float sx = Random.Range(0.75f, 1.75f) * m_scaleMultiplier;
                float sy = Random.Range(0.45f, 1.15f) * m_scaleMultiplier;
                float sz = Random.Range(0.95f, 2.10f) * m_scaleMultiplier;
                Vector3 baseScale = new Vector3(sx, sy, sz);
                tr.localScale = baseScale;

                TrailRenderer trail = tr.gameObject.AddComponent<TrailRenderer>();
                trail.time = Random.Range(0.22f, 0.34f);
                trail.minVertexDistance = 0.25f * m_scaleMultiplier;
                trail.startWidth = Random.Range(0.28f, 0.52f) * m_scaleMultiplier;
                trail.endWidth = 0.0f;
                trail.sharedMaterial = trailMat;
                trail.colorGradient = trailGrad;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.autodestruct = false;

                m_debrisShards[i] = new DebrisShard
                {
                    transform = tr,
                    renderer = mr,
                    trail = trail,
                    velocity = worldDir * Random.Range(28f, 64f) * m_scaleMultiplier,
                    angularVelocity = Random.onUnitSphere * Random.Range(240f, 580f),
                    baseScale = baseScale,
                    lifetime = Random.Range(0.85f, 1.42f),
                    drag = Random.Range(1.7f, 2.6f),
                    seed = Random.Range(2.0f, 89.0f),
                    active = true
                };
            }
        }

        private ParticleSystem CreateBasePS(string childName, Material mat, ParticleSystemRenderMode renderMode)
        {
            GameObject obj = new GameObject(childName);
            obj.transform.SetParent(transform, false);

            ParticleSystem ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = renderMode;
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        private void CreateAnimeFlashAndHaloParticles()
        {
            // 1. Starburst flare Frame-0 yang berputar berlawanan arah
            ParticleSystem psFlash = CreateBasePS("PS_AnimeDetonationFlash", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
            var fMain = psFlash.main;
            fMain.duration = 0.35f;
            fMain.startLifetime = 0.22f;
            fMain.startSpeed = 0f;
            fMain.startSize = new ParticleSystem.MinMaxCurve(42f * m_scaleMultiplier, 54f * m_scaleMultiplier);
            fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fMain.startColor = new Color(1.0f, 0.90f, 1.0f, 1f);
            fMain.maxParticles = 4;

            var fEm = psFlash.emission;
            fEm.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0.0f, 2),
                new ParticleSystem.Burst(0.085f, 1)
            });

            var fSol = psFlash.sizeOverLifetime;
            fSol.enabled = true;
            fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f, 4.5f, 4.5f),
                new Keyframe(0.18f, 1.0f),
                new Keyframe(1f, 0f)
            ));

            var fCol = psFlash.colorOverLifetime;
            fCol.enabled = true;
            Gradient fGrad = new Gradient();
            fGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1.0f, 0.32f, 0.92f), 0.55f),
                    new GradientColorKey(new Color(0.60f, 0.10f, 0.95f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.75f, 0.35f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            fCol.color = fGrad;
            psFlash.Play();

            // 2. Cincin konfirmasi menghadap kamera (tetap terbaca dari 150m+)
            ParticleSystem psRing = CreateBasePS("PS_AnimeShockwaveRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
            var rMain = psRing.main;
            rMain.duration = 0.36f;
            rMain.startLifetime = 0.28f;
            rMain.startSpeed = 0f;
            rMain.startSize = 44f * m_scaleMultiplier;
            rMain.startColor = new Color(1.0f, 0.45f, 0.96f, 0.88f);
            rMain.maxParticles = 2;

            var rEm = psRing.emission;
            rEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });

            var rSol = psRing.sizeOverLifetime;
            rSol.enabled = true;
            rSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.10f, 3.2f, 3.2f),
                new Keyframe(0.45f, 0.78f),
                new Keyframe(1f, 1.0f)
            ));

            var rCol = psRing.colorOverLifetime;
            rCol.enabled = true;
            Gradient rGrad = new Gradient();
            rGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.90f, 1.0f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.24f, 0.92f), 0.45f),
                    new GradientColorKey(new Color(0.50f, 0.08f, 0.92f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.88f, 0f),
                    new GradientAlphaKey(0.42f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            rCol.color = rGrad;
            psRing.Play();
        }

        private void CreateAmbientGlowAuraLayer()
        {
            ParticleSystem ps = CreateBasePS("PS_AmbientPinkGlow", SpaceshipVFXTextures.AdditiveCloudMat, ParticleSystemRenderMode.Billboard);

            var main = ps.main;
            main.duration = 1.15f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.10f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(42f * m_scaleMultiplier, 56f * m_scaleMultiplier);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.85f, 0.18f, 1.0f, 0.36f);
            main.maxParticles = 4;

            var em = ps.emission;
            em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 2) });

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.32f, 2.8f, 2.8f),
                new Keyframe(0.35f, 0.92f),
                new Keyframe(1f, 1.10f)
            ));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.62f, 1.0f), 0f),
                    new GradientColorKey(new Color(0.85f, 0.16f, 1.0f), 0.45f),
                    new GradientColorKey(new Color(0.42f, 0.05f, 0.78f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0.38f, 0.0f),
                    new GradientAlphaKey(0.28f, 0.40f),
                    new GradientAlphaKey(0.0f, 1.0f)
                }
            );
            col.color = g;
            ps.Play();
        }

        private void CreateAnimeDotSparksAndStreaksLayers()
        {
            // 1. Micro-dots berpijar melayang di sekitar siluet awan
            ParticleSystem psDots = CreateBasePS("PS_AnimeDotSparks", SpaceshipVFXTextures.AdditiveDotMat, ParticleSystemRenderMode.Billboard);

            var mainD = psDots.main;
            mainD.duration = 1.45f;
            mainD.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.38f);
            mainD.startSpeed = new ParticleSystem.MinMaxCurve(16f * m_scaleMultiplier, 44f * m_scaleMultiplier);
            mainD.startSize = new ParticleSystem.MinMaxCurve(0.38f * m_scaleMultiplier, 1.42f * m_scaleMultiplier);
            mainD.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.30f, 0.98f, 1f),
                new Color(1.0f, 0.88f, 1.0f, 1f)
            );
            mainD.maxParticles = 64;

            var shapeD = psDots.shape;
            shapeD.enabled = true;
            shapeD.shapeType = ParticleSystemShapeType.Sphere;
            shapeD.radius = 3.2f * m_scaleMultiplier;

            var emD = psDots.emission;
            emD.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0.0f, 44),
                new ParticleSystem.Burst(0.09f, 14)
            });

            var dragD = psDots.limitVelocityOverLifetime;
            dragD.enabled = true;
            dragD.drag = 2.8f;
            dragD.dampen = 0.30f;

            var noiseD = psDots.noise;
            noiseD.enabled = true;
            noiseD.strength = 3.2f * m_scaleMultiplier;
            noiseD.frequency = 1.4f;
            noiseD.scrollSpeed = 0.8f;

            var solD = psDots.sizeOverLifetime;
            solD.enabled = true;
            solD.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.14f, 1.0f),
                new Keyframe(0.70f, 0.72f),
                new Keyframe(1f, 0.0f)
            ));

            var colD = psDots.colorOverLifetime;
            colD.enabled = true;
            Gradient gD = new Gradient();
            gD.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1.0f, 0.26f, 0.98f), 0.45f),
                    new GradientColorKey(new Color(0.55f, 0.10f, 0.92f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.90f, 0.58f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colD.color = gD;
            psDots.Play();

            // 2. Jarum plasma berkecepatan tinggi yang melesat keluar menembus awan
            ParticleSystem psSlivers = CreateBasePS("PS_AnimeMicroStreaks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch);
            var rendS = psSlivers.GetComponent<ParticleSystemRenderer>();
            rendS.lengthScale = 7.5f;
            rendS.velocityScale = 0.095f;

            var mainS = psSlivers.main;
            mainS.duration = 0.85f;
            mainS.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
            mainS.startSpeed = new ParticleSystem.MinMaxCurve(46f * m_scaleMultiplier, 118f * m_scaleMultiplier);
            mainS.startSize = new ParticleSystem.MinMaxCurve(0.50f * m_scaleMultiplier, 1.32f * m_scaleMultiplier);
            mainS.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.28f, 0.96f, 1f),
                new Color(1.0f, 0.92f, 1.0f, 1f)
            );
            mainS.maxParticles = 48;

            var shapeS = psSlivers.shape;
            shapeS.enabled = true;
            shapeS.shapeType = ParticleSystemShapeType.Sphere;
            shapeS.radius = 1.6f * m_scaleMultiplier;

            var emS = psSlivers.emission;
            emS.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0.0f, 32),
                new ParticleSystem.Burst(0.085f, 12)
            });

            var dragS = psSlivers.limitVelocityOverLifetime;
            dragS.enabled = true;
            dragS.drag = 2.6f;
            dragS.dampen = 0.28f;

            var solS = psSlivers.sizeOverLifetime;
            solS.enabled = true;
            solS.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.05f));

            var colS = psSlivers.colorOverLifetime;
            colS.enabled = true;
            colS.color = gD;
            psSlivers.Play();
        }
    }
}
