using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// High-impact, multi-stage anime 3D cel-shaded explosion VFX inspired by @ducvu_fx:
/// Stage 1 (0.00-0.22s): Blinding HDR white-pink core flash + 3D radiating anime impact spikes + dual 3D tilted seismic shockwave rings + cross starburst
/// Stage 2 (0.00-1.50s): 26 individually choreographed 3D procedural icosphere lobes in true local space with 2-octave vertex billowing,
///                       displaced normals, @ducvu_fx 4-band internal-core cel shading (Deep Violet -> Shadow Purple -> Electric Magenta -> White-Pink Core + Lilac Rim),
///                       asymmetric directional blast plumes, and razor-sharp 3D Voronoi circular bubble-hole dissolve with glowing interiors
/// Stage 3 (0.085s)    : Secondary offset chain-pop mini-flash for punchy two-beat "KRA-KOOOM!" cadence
/// Stage 4 (0.00-1.45s): 10 tumbling 3D angular glowing hull debris shards with sleek neon magenta-violet TrailRenderer arcs
/// Stage 5 (0.00-1.60s): 58 floating glowing pink/lavender micro-dots, 44 high-speed plasma needles, soft ambient violet bloom, dynamic HDR point light,
///                       attenuated camera shake, and race-free micro hit-stop on player kills.
/// </summary>
public class SpaceshipExplosion : MonoBehaviour
{
    private static readonly int PropPuffData = Shader.PropertyToID("_PuffData");
    private static readonly int PropPuffStyle = Shader.PropertyToID("_PuffStyle");
    private static readonly int PropExplosionCenter = Shader.PropertyToID("_ExplosionCenter");
    private static readonly int PropEdgeWidth = Shader.PropertyToID("_EdgeWidth");
    private static readonly int PropColor = Shader.PropertyToID("_Color");
    private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");

    private struct CloudPuff
    {
        public Transform transform;
        public MeshRenderer renderer;
        public Vector3 startOffset;
        public Vector3 endOffset;
        public Vector3 jetAxis;
        public Quaternion baseRotation;
        public Vector3 angularVelocity;
        public float peakDiameter;
        public float birthDelay;
        public float lifetime;
        public float popDuration;
        public float dissolveStart;
        public float seed;
        public float heatBias;
        public float wobbleAmp;
        public float noiseScale;
        public float rimStrength;
        public float peakStretch;
        public bool active;
    }

    private struct DebrisShard
    {
        public Transform transform;
        public MeshRenderer renderer;
        public TrailRenderer trail;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public Vector3 baseScale;
        public float lifetime;
        public float drag;
        public float seed;
        public bool active;
    }

    private float elapsed;
    private float totalDuration = 1.75f;
    private float scaleMultiplier = 1.0f;
    private Vector3 explosionCenterWS;
    private float clusterRadiusWS;

    private Light explosionLight;
    private MaterialPropertyBlock sharedMpb;

    // Stage 1 & 3 kinetic impact rig
    private Transform coreFlashTransform;
    private MeshRenderer coreFlashRenderer;
    private Transform impactSpikesTransform;
    private MeshRenderer impactSpikesRenderer;
    private Transform primaryRingTransform;
    private MeshRenderer primaryRingRenderer;
    private Transform secondaryRingTransform;
    private MeshRenderer secondaryRingRenderer;
    private Transform secondaryPopTransform;
    private MeshRenderer secondaryPopRenderer;

    // Stage 2 & 4 procedural 3D rigs
    private CloudPuff[] cloudPuffs;
    private DebrisShard[] debrisShards;

    // Race-free micro hit-stop state (shared deadline across overlapping kills)
    private static double hitStopDeadlineRealtime = 0.0;
    private static double lastHitStopTriggerRealtime = -10.0;
    private static float savedPreHitStopTimeScale = 1.0f;
    private static bool hitStopActive = false;

    /// <summary>
    /// Spawns a complete multi-stage anime cel-shaded 3D explosion at the given world position.
    /// </summary>
    public static SpaceshipExplosion Spawn(Vector3 position, float scale = 1.0f, bool playKillConfirm = false)
    {
        GameObject root = new GameObject("Spaceship_ExplosionFX");
        root.transform.position = position;

        SpaceshipExplosion fx = root.AddComponent<SpaceshipExplosion>();
        fx.scaleMultiplier = Mathf.Max(0.25f, scale);
        fx.explosionCenterWS = position;
        fx.clusterRadiusWS = 13.5f * fx.scaleMultiplier;
        fx.BuildExplosionRig();
        fx.UpdateExplosionRig(0f, 0f);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayExplosion(position, scale, playKillConfirm);
        }

        if (Camera.main != null)
        {
            ThirdPersonCamera tpCam = Camera.main.GetComponent<ThirdPersonCamera>();
            if (tpCam != null)
            {
                float dist = Vector3.Distance(Camera.main.transform.position, position);
                float atten = Mathf.Clamp01(1f - (dist / 260f));
                atten = atten * atten * (3f - 2f * atten);
                if (playKillConfirm)
                {
                    atten = Mathf.Max(atten, 0.30f);
                }
                if (atten > 0.01f)
                {
                    tpCam.TriggerExplosionShake(atten * 1.90f * Mathf.Clamp(scale, 0.5f, 2.2f));
                }
            }
        }

        bool inCinematicSlowMo = GameManager.Instance != null && GameManager.Instance.IsInDestructionSequence;
        double nowRealtime = Time.realtimeSinceStartupAsDouble;
        if (playKillConfirm && !inCinematicSlowMo && Time.timeScale >= 0.85f && (nowRealtime - lastHitStopTriggerRealtime) > 0.16)
        {
            if (AudioManager.Instance != null)
            {
                TriggerRaceFreeHitStop(AudioManager.Instance, 0.045f, 0.06f);
            }
        }

        return fx;
    }

    private static void TriggerRaceFreeHitStop(MonoBehaviour runner, float duration, float slowScale)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        lastHitStopTriggerRealtime = now;
        double targetEnd = now + duration;

        if (!hitStopActive)
        {
            savedPreHitStopTimeScale = Time.timeScale;
            hitStopDeadlineRealtime = targetEnd;
            Time.timeScale = Mathf.Min(Time.timeScale, slowScale);
            hitStopActive = true;
            runner.StartCoroutine(HitStopDeadlineCoroutine());
        }
        else if (targetEnd > hitStopDeadlineRealtime)
        {
            hitStopDeadlineRealtime = targetEnd;
        }
    }

    private static IEnumerator HitStopDeadlineCoroutine()
    {
        while (Time.realtimeSinceStartupAsDouble < hitStopDeadlineRealtime)
        {
            yield return null;
        }

        bool inCinematicSlowMo = GameManager.Instance != null && GameManager.Instance.IsInDestructionSequence;
        bool isPaused = GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver);
        if (!inCinematicSlowMo && !isPaused && Time.timeScale > 0.005f && Time.timeScale < 0.25f)
        {
            Time.timeScale = savedPreHitStopTimeScale;
        }
        hitStopActive = false;
    }

    private void BuildExplosionRig()
    {
        sharedMpb = new MaterialPropertyBlock();

        Quaternion artisticBasis = ComputeCameraAwareBasis();

        BuildKineticImpactRig(artisticBasis);
        BuildAnimeCloudClusterRig(artisticBasis);
        BuildDebrisShardsRig(artisticBasis);

        CreateAnimeFlashAndHaloParticles();
        CreateAmbientGlowAuraLayer();
        CreateAnimeDotSparksAndStreaksLayers();

        explosionLight = gameObject.AddComponent<Light>();
        explosionLight.type = LightType.Point;
        explosionLight.color = new Color(1.0f, 0.88f, 1.0f);
        explosionLight.intensity = 165f * scaleMultiplier;
        explosionLight.range = 95f * scaleMultiplier;
        explosionLight.shadows = LightShadows.None;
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

        // Randomize roll fully and add rich 3D tilt so every blast is unique while preserving iconic asymmetric silhouette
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
        // 1. Frame-0 blinding incandescent cel-shaded anime core burst (lumpy white-pink core that rips open via Voronoi rings!)
        coreFlashRenderer = CreateMeshChild(
            "Impact_CoreFlash",
            SpaceshipVFXTextures.CachedIcosphereMesh,
            SpaceshipVFXTextures.ToonDissolveFireMat,
            out coreFlashTransform
        );
        coreFlashTransform.localRotation = Random.rotation;

        // 2. 3D radiating anime diamond impact spikes (classic sakuga impact frame silhouette!)
        impactSpikesRenderer = CreateMeshChild(
            "Impact_3DAnimeSpikes",
            SpaceshipVFXTextures.CachedImpactSpikesMesh,
            SpaceshipVFXTextures.AdditiveImpactSpikesMat,
            out impactSpikesTransform
        );
        impactSpikesTransform.localRotation = artisticBasis * Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(-20f, 20f), Random.Range(0f, 360f));

        // 3. Primary giant 3D tilted seismic shockwave blast ring (angled dramatically toward camera)
        primaryRingRenderer = CreateMeshChild(
            "Impact_3DShockwavePrimary",
            SpaceshipVFXTextures.CachedShockwaveRingMesh,
            SpaceshipVFXTextures.AdditiveShockwaveBandMat,
            out primaryRingTransform
        );
        // Pitch ~64 deg relative to camera forward so it reads as a dramatic 3D perspective ring, never edge-on
        float primaryPitch = Random.Range(54f, 74f) * (Random.value > 0.5f ? 1f : -1f);
        float primaryRoll = Random.Range(-35f, 35f);
        primaryRingTransform.localRotation = artisticBasis * Quaternion.Euler(primaryPitch, Random.Range(-20f, 20f), primaryRoll);

        // 4. Secondary counter-tilted thin electric lilac-cyan accent ring
        secondaryRingRenderer = CreateMeshChild(
            "Impact_3DShockwaveSecondary",
            SpaceshipVFXTextures.CachedShockwaveRingMesh,
            SpaceshipVFXTextures.AdditiveShockwaveBandMat,
            out secondaryRingTransform
        );
        secondaryRingTransform.localRotation = artisticBasis * Quaternion.Euler(-primaryPitch * 0.78f, Random.Range(-35f, 35f), primaryRoll + Random.Range(55f, 110f));

        // 5. Secondary offset chain-pop spiky burst (+0.085s beat for crunchy "KRA-KOOOM!" depth)
        secondaryPopRenderer = CreateMeshChild(
            "Impact_SecondaryPopSpikes",
            SpaceshipVFXTextures.CachedImpactSpikesMesh,
            SpaceshipVFXTextures.AdditiveImpactSpikesMat,
            out secondaryPopTransform
        );
        Vector3 popOffsetLocal = new Vector3(Random.Range(-2.8f, 2.8f), Random.Range(-2.0f, 2.8f), Random.Range(0.8f, 2.4f)) * scaleMultiplier;
        secondaryPopTransform.localPosition = artisticBasis * popOffsetLocal;
        secondaryPopTransform.localRotation = Random.rotation;
        secondaryPopTransform.localScale = Vector3.zero;
        secondaryPopRenderer.enabled = false;
    }

    private void BuildAnimeCloudClusterRig(Quaternion artisticBasis)
    {
        const int TotalPuffs = 26;
        cloudPuffs = new CloudPuff[TotalPuffs];

        Mesh isoMesh = SpaceshipVFXTextures.CachedIcosphereMesh;
        Material toonMat = SpaceshipVFXTextures.ToonDissolveFireMat;

        int idx = 0;

        // ---------------------------------------------------------------------
        // GROUP A (0..4): 5 Blazing Inner Core Lobes — incandescent white-pink heart
        // ---------------------------------------------------------------------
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
            float baseDist = (i == 0 ? 0.35f : Random.Range(1.2f, 2.5f)) * scaleMultiplier;
            float driftDist = Random.Range(0.9f, 2.0f) * scaleMultiplier;

            cloudPuffs[idx] = CreateCloudPuffNode(
                "Cloud_Core_" + i,
                isoMesh,
                toonMat,
                startOffset: dir * (baseDist * 0.28f),
                endOffset: dir * (baseDist + driftDist),
                jetAxis: dir,
                peakDiameter: Random.Range(4.8f, 6.8f) * scaleMultiplier,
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
            idx++;
        }

        // ---------------------------------------------------------------------
        // GROUP B (5..9): 5 Dominant Hero Outer Shadow Domes (@ducvu_fx silhouette!)
        // Index 5 is the signature MASSIVE lower-foreground deep-violet anchor dome
        // ---------------------------------------------------------------------
        Vector3[] heroLayout = new Vector3[]
        {
            new Vector3(-0.62f, -0.52f, 0.44f),  // Iconic huge bottom-left foreground violet dome
            new Vector3(-0.76f, 0.42f, 0.14f),   // Upper-left billowing violet dome
            new Vector3(0.82f, 0.22f, 0.18f),    // Right outer purple crown dome
            new Vector3(0.18f, 0.84f, -0.20f),   // Top crown dome
            new Vector3(0.56f, -0.56f, -0.26f)   // Lower-right counterweight dome
        };
        float[] heroDiameters = new float[] { 10.2f, 7.8f, 8.2f, 7.2f, 7.4f };
        float[] heroOffsets = new float[] { 4.8f, 4.9f, 5.1f, 4.6f, 4.7f };

        for (int i = 0; i < 5; i++)
        {
            Vector3 jitter = new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.14f, 0.14f), Random.Range(-0.12f, 0.12f));
            Vector3 dir = (artisticBasis * (heroLayout[i] + jitter)).normalized;
            float endDist = heroOffsets[i] * Random.Range(0.92f, 1.12f) * scaleMultiplier;

            cloudPuffs[idx] = CreateCloudPuffNode(
                "Cloud_HeroDome_" + i,
                isoMesh,
                toonMat,
                startOffset: dir * (endDist * 0.22f),
                endOffset: dir * (endDist + Random.Range(1.6f, 2.7f) * scaleMultiplier),
                jetAxis: dir,
                peakDiameter: heroDiameters[i] * Random.Range(0.92f, 1.08f) * scaleMultiplier,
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
            idx++;
        }

        // ---------------------------------------------------------------------
        // GROUP C (10..18): 9 Tightly Packed Mid-Crown Interlocking Lobes
        // Fills gaps between core & outer domes for cohesive cauliflower silhouette
        // ---------------------------------------------------------------------
        float goldenAngle = 2.3999632f;
        for (int i = 0; i < 9; i++)
        {
            float y = 1f - (i + 0.5f) * (2f / 9f);
            float rad = Mathf.Sqrt(Mathf.Max(0.01f, 1f - y * y));
            float theta = i * goldenAngle + Random.Range(-0.25f, 0.25f);
            Vector3 localDir = new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad * 0.85f);
            Vector3 dir = (artisticBasis * localDir).normalized;

            float endDist = Random.Range(3.2f, 5.6f) * scaleMultiplier;

            cloudPuffs[idx] = CreateCloudPuffNode(
                "Cloud_MidLobe_" + i,
                isoMesh,
                toonMat,
                startOffset: dir * (endDist * 0.22f),
                endOffset: dir * (endDist + Random.Range(1.4f, 2.8f) * scaleMultiplier),
                jetAxis: dir,
                peakDiameter: Random.Range(4.4f, 6.5f) * scaleMultiplier,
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
            idx++;
        }

        // ---------------------------------------------------------------------
        // GROUP D (19..25): 7 Asymmetric Directional Blast Plume Lobes (3 jet axes)
        // Breaks up spherical outline violently and sells directional blast force!
        // ---------------------------------------------------------------------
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
                float stepT = (k + 1f) / count; // 0.33, 0.67, 1.0
                Vector3 perpJitter = Random.insideUnitSphere * (0.65f * scaleMultiplier);
                float startDist = Mathf.Lerp(1.6f, 3.4f, stepT) * scaleMultiplier;
                float endDist = Mathf.Lerp(5.8f, j == 0 ? 12.6f : 10.2f, stepT) * scaleMultiplier;
                float diam = Mathf.Lerp(5.6f, 3.4f, stepT) * Random.Range(0.92f, 1.08f) * scaleMultiplier;

                cloudPuffs[idx] = CreateCloudPuffNode(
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
                idx++;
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
        const int ShardCount = 10;
        debrisShards = new DebrisShard[ShardCount];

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

        for (int i = 0; i < ShardCount; i++)
        {
            MeshRenderer mr = CreateMeshChild("Debris_Shard_" + i, shardMesh, toonMat, out Transform tr);

            // Spread debris artistically across screen plane + rich 3D depth
            float angle = (i / (float)ShardCount) * Mathf.PI * 2f + Random.Range(-0.24f, 0.24f);
            Vector3 localDir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Random.Range(-0.68f, 0.68f)).normalized;
            Vector3 worldDir = (artisticBasis * localDir).normalized;

            tr.localPosition = worldDir * Random.Range(1.2f, 2.8f) * scaleMultiplier;
            tr.localRotation = Random.rotation;

            float sx = Random.Range(0.75f, 1.75f) * scaleMultiplier;
            float sy = Random.Range(0.45f, 1.15f) * scaleMultiplier;
            float sz = Random.Range(0.95f, 2.10f) * scaleMultiplier;
            Vector3 baseScale = new Vector3(sx, sy, sz);
            tr.localScale = baseScale;

            TrailRenderer trail = tr.gameObject.AddComponent<TrailRenderer>();
            trail.time = Random.Range(0.22f, 0.34f);
            trail.minVertexDistance = 0.25f * scaleMultiplier;
            trail.startWidth = Random.Range(0.28f, 0.52f) * scaleMultiplier;
            trail.endWidth = 0.0f;
            trail.sharedMaterial = trailMat;
            trail.colorGradient = trailGrad;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.autodestruct = false;

            debrisShards[i] = new DebrisShard
            {
                transform = tr,
                renderer = mr,
                trail = trail,
                velocity = worldDir * Random.Range(28f, 64f) * scaleMultiplier,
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
        // 1. Oversized Frame-0 counter-rotated anime cross-starburst flare
        ParticleSystem psFlash = CreateBasePS("PS_AnimeDetonationFlash", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
        var fMain = psFlash.main;
        fMain.duration = 0.35f;
        fMain.startLifetime = 0.22f;
        fMain.startSpeed = 0f;
        fMain.startSize = new ParticleSystem.MinMaxCurve(42f * scaleMultiplier, 54f * scaleMultiplier);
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

        // 2. Crisp camera-facing confirmation shockwave halo ring (reads from 150m+)
        ParticleSystem psRing = CreateBasePS("PS_AnimeShockwaveRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
        var rMain = psRing.main;
        rMain.duration = 0.36f;
        rMain.startLifetime = 0.28f;
        rMain.startSpeed = 0f;
        rMain.startSize = 44f * scaleMultiplier;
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
        main.startSize = new ParticleSystem.MinMaxCurve(42f * scaleMultiplier, 56f * scaleMultiplier);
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
        // 1. Signature @ducvu_fx floating glowing pink/white/lavender micro-dots swirling around the silhouette
        ParticleSystem psDots = CreateBasePS("PS_AnimeDotSparks", SpaceshipVFXTextures.AdditiveDotMat, ParticleSystemRenderMode.Billboard);

        var mainD = psDots.main;
        mainD.duration = 1.45f;
        mainD.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.38f);
        mainD.startSpeed = new ParticleSystem.MinMaxCurve(16f * scaleMultiplier, 44f * scaleMultiplier);
        mainD.startSize = new ParticleSystem.MinMaxCurve(0.38f * scaleMultiplier, 1.42f * scaleMultiplier);
        mainD.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.30f, 0.98f, 1f),
            new Color(1.0f, 0.88f, 1.0f, 1f)
        );
        mainD.maxParticles = 64;

        var shapeD = psDots.shape;
        shapeD.enabled = true;
        shapeD.shapeType = ParticleSystemShapeType.Sphere;
        shapeD.radius = 3.2f * scaleMultiplier;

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
        noiseD.strength = 3.2f * scaleMultiplier;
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

        // 2. High-velocity razor-sharp glowing plasma needles shooting far beyond the cloud
        ParticleSystem psSlivers = CreateBasePS("PS_AnimeMicroStreaks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch);
        var rendS = psSlivers.GetComponent<ParticleSystemRenderer>();
        rendS.lengthScale = 7.5f;
        rendS.velocityScale = 0.095f;

        var mainS = psSlivers.main;
        mainS.duration = 0.85f;
        mainS.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.62f);
        mainS.startSpeed = new ParticleSystem.MinMaxCurve(46f * scaleMultiplier, 118f * scaleMultiplier);
        mainS.startSize = new ParticleSystem.MinMaxCurve(0.50f * scaleMultiplier, 1.32f * scaleMultiplier);
        mainS.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.28f, 0.96f, 1f),
            new Color(1.0f, 0.92f, 1.0f, 1f)
        );
        mainS.maxParticles = 48;

        var shapeS = psSlivers.shape;
        shapeS.enabled = true;
        shapeS.shapeType = ParticleSystemShapeType.Sphere;
        shapeS.radius = 1.6f * scaleMultiplier;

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

    private void Update()
    {
        float dt;
        if (hitStopActive && Time.timeScale < 0.15f)
        {
            // Keep the Frame-0 anime impact snap hanging crisply during micro hit-stop
            dt = Time.unscaledDeltaTime * 0.22f;
        }
        else
        {
            dt = Time.deltaTime;
        }

        elapsed += dt;

        if (elapsed >= totalDuration)
        {
            Destroy(gameObject);
            return;
        }

        UpdateExplosionRig(elapsed, dt);
    }

    private void UpdateExplosionRig(float t, float dt)
    {
        Vector4 centerVec = new Vector4(explosionCenterWS.x, explosionCenterWS.y, explosionCenterWS.z, clusterRadiusWS);

        // ---------------------------------------------------------------------
        // 1. Frame-0 Blinding Cel-Shaded Anime Core Detonation Flash (0.00 - 0.24s)
        //    Snaps violently outward then rips open via huge glowing Voronoi flash rings!
        // ---------------------------------------------------------------------
        if (coreFlashRenderer != null)
        {
            const float FlashDur = 0.24f;
            if (t < FlashDur)
            {
                float f = t / FlashDur;
                float sizeCurve = f < 0.28f
                    ? Mathf.Lerp(0.42f, 1.28f, EaseOutExpo(f / 0.28f))
                    : Mathf.Lerp(1.28f, 1.55f, EaseOutQuad((f - 0.28f) / 0.72f));
                float dissolve = f < 0.20f ? 0f : Mathf.Clamp01((f - 0.20f) / 0.80f);

                coreFlashRenderer.enabled = true;
                coreFlashTransform.localScale = Vector3.one * (11.0f * scaleMultiplier * sizeCurve);

                sharedMpb.Clear();
                sharedMpb.SetVector(PropPuffData, new Vector4(dissolve, f * 0.45f, 7.77f, Mathf.Lerp(1.45f, 0.35f, f)));
                sharedMpb.SetVector(PropPuffStyle, new Vector4(0.28f, t * 4.5f, 1.15f, 2.15f));
                sharedMpb.SetVector(PropExplosionCenter, centerVec);
                sharedMpb.SetFloat(PropEdgeWidth, 0.16f);
                coreFlashRenderer.SetPropertyBlock(sharedMpb);
            }
            else if (coreFlashRenderer.enabled)
            {
                coreFlashRenderer.enabled = false;
            }
        }

        // ---------------------------------------------------------------------
        // 2. 3D Radiating Anime Impact Spikes (0.00 - 0.21s)
        // ---------------------------------------------------------------------
        if (impactSpikesRenderer != null)
        {
            const float SpikeDur = 0.21f;
            if (t < SpikeDur)
            {
                float f = t / SpikeDur;
                float expand = f < 0.36f
                    ? Mathf.Lerp(0.28f, 1.0f, EaseOutExpo(f / 0.36f))
                    : Mathf.Lerp(1.0f, 1.24f, (f - 0.36f) / 0.64f);
                float alpha = f < 0.22f ? 1.0f : Mathf.Pow(1f - ((f - 0.22f) / 0.78f), 1.45f);

                impactSpikesRenderer.enabled = true;
                impactSpikesTransform.localScale = Vector3.one * (18.5f * scaleMultiplier * expand);
                if (dt > 0f)
                {
                    impactSpikesTransform.Rotate(0f, 0f, 145f * dt, Space.Self);
                }

                sharedMpb.Clear();
                sharedMpb.SetColor(PropColor, Color.Lerp(new Color(1.0f, 0.96f, 1.0f, alpha), new Color(1.0f, 0.24f, 0.94f, alpha), f));
                sharedMpb.SetFloat(PropIntensity, Mathf.Lerp(3.1f, 1.2f, f));
                impactSpikesRenderer.SetPropertyBlock(sharedMpb);
            }
            else if (impactSpikesRenderer.enabled)
            {
                impactSpikesRenderer.enabled = false;
            }
        }

        // ---------------------------------------------------------------------
        // 3. Dual 3D Tilted Seismic Shockwave Blast Rings
        // ---------------------------------------------------------------------
        UpdateShockwaveRing(
            primaryRingTransform,
            primaryRingRenderer,
            t,
            startDelay: 0.0f,
            duration: 0.45f,
            startRadius: 2.2f * scaleMultiplier,
            endRadius: 23.5f * scaleMultiplier,
            startCol: new Color(1.0f, 0.94f, 1.0f, 1.0f),
            midCol: new Color(1.0f, 0.20f, 0.92f, 0.92f),
            endCol: new Color(0.48f, 0.08f, 0.90f, 0.0f),
            peakIntensity: 2.9f
        );

        UpdateShockwaveRing(
            secondaryRingTransform,
            secondaryRingRenderer,
            t,
            startDelay: 0.028f,
            duration: 0.38f,
            startRadius: 1.8f * scaleMultiplier,
            endRadius: 17.5f * scaleMultiplier,
            startCol: new Color(0.86f, 0.98f, 1.0f, 0.92f),
            midCol: new Color(0.95f, 0.34f, 1.0f, 0.78f),
            endCol: new Color(0.42f, 0.12f, 0.92f, 0.0f),
            peakIntensity: 2.3f
        );

        // ---------------------------------------------------------------------
        // 4. Secondary Offset Chain-Pop Spiky Burst (0.085 - 0.265s)
        // ---------------------------------------------------------------------
        if (secondaryPopRenderer != null)
        {
            const float PopStart = 0.085f;
            const float PopDur = 0.18f;
            float popT = t - PopStart;
            if (popT >= 0f && popT < PopDur)
            {
                float f = popT / PopDur;
                float expand = f < 0.35f
                    ? Mathf.Lerp(0.20f, 1.0f, EaseOutExpo(f / 0.35f))
                    : Mathf.Lerp(1.0f, 1.25f, (f - 0.35f) / 0.65f);
                float alpha = Mathf.Pow(1f - f, 1.35f);

                secondaryPopRenderer.enabled = true;
                secondaryPopTransform.localScale = Vector3.one * (11.5f * scaleMultiplier * expand);
                if (dt > 0f)
                {
                    secondaryPopTransform.Rotate(0f, 0f, -180f * dt, Space.Self);
                }

                sharedMpb.Clear();
                sharedMpb.SetColor(PropColor, Color.Lerp(new Color(1.0f, 0.92f, 1.0f, alpha), new Color(1.0f, 0.25f, 0.95f, alpha), f));
                sharedMpb.SetFloat(PropIntensity, Mathf.Lerp(2.9f, 1.2f, f));
                secondaryPopRenderer.SetPropertyBlock(sharedMpb);
            }
            else if (secondaryPopRenderer.enabled)
            {
                secondaryPopRenderer.enabled = false;
            }
        }

        // ---------------------------------------------------------------------
        // 5. Hero 26-Lobe @ducvu_fx 3D Cel-Shaded Anime Cloud Cluster
        // ---------------------------------------------------------------------
        if (cloudPuffs != null)
        {
            for (int i = 0; i < cloudPuffs.Length; i++)
            {
                ref CloudPuff p = ref cloudPuffs[i];
                if (!p.active || p.renderer == null) continue;

                float localT = t - p.birthDelay;
                if (localT < 0f)
                {
                    if (p.renderer.enabled) p.renderer.enabled = false;
                    continue;
                }

                float age01 = localT / p.lifetime;
                if (age01 >= 1.0f)
                {
                    p.renderer.enabled = false;
                    p.active = false;
                    continue;
                }

                if (!p.renderer.enabled) p.renderer.enabled = true;

                // Explosive Sakuga motion: fast initial burst -> cinematic slow billow hang
                float moveT = EaseOutExpo(Mathf.Clamp01(age01 * 1.35f));
                p.transform.localPosition = Vector3.LerpUnclamped(p.startOffset, p.endOffset, moveT);

                // Pop-in overshoot (EaseOutBack) -> gentle continued billowing expansion
                float scaleFactor;
                float popNorm = localT / p.popDuration;
                if (popNorm < 1.0f)
                {
                    scaleFactor = Mathf.Max(0.12f, EaseOutBack(popNorm));
                }
                else
                {
                    float settleT = Mathf.Clamp01((localT - p.popDuration) / Mathf.Max(0.05f, p.lifetime - p.popDuration));
                    scaleFactor = Mathf.Lerp(1.0f, 1.18f, EaseOutQuad(settleT));
                }

                float diam = p.peakDiameter * scaleFactor;
                if (p.peakStretch > 1.05f)
                {
                    // Plumes stretch dynamically along their blast vector during eruption, then round into billowing smoke
                    float stretchAmt = Mathf.Lerp(p.peakStretch, 1.04f, EaseOutQuad(Mathf.Clamp01(age01 * 1.9f)));
                    float radialShrink = 1f / Mathf.Sqrt(stretchAmt);
                    p.transform.localScale = new Vector3(diam * radialShrink, diam * radialShrink, diam * stretchAmt);
                }
                else
                {
                    p.transform.localScale = Vector3.one * diam;
                }

                // Gentle organic tumbling rotation (plumes roll around their jet axis to keep directional stretch aligned!)
                if (dt > 0f)
                {
                    float rotSlow = Mathf.Lerp(1.0f, 0.25f, age01);
                    if (p.peakStretch > 1.05f)
                    {
                        p.transform.Rotate(0f, 0f, p.angularVelocity.z * (dt * rotSlow), Space.Self);
                    }
                    else
                    {
                        p.transform.Rotate(p.angularVelocity * (dt * rotSlow), Space.Self);
                    }
                }

                // Smooth circular 3D Voronoi cutout dissolve in final phase
                float dissolve = 0f;
                if (age01 > p.dissolveStart)
                {
                    float dNorm = (age01 - p.dissolveStart) / Mathf.Max(0.05f, 1.0f - p.dissolveStart);
                    dissolve = Mathf.Pow(dNorm, 1.25f);
                }

                sharedMpb.Clear();
                sharedMpb.SetVector(PropPuffData, new Vector4(dissolve, age01, p.seed, p.heatBias));
                sharedMpb.SetVector(PropPuffStyle, new Vector4(p.wobbleAmp, localT * 1.65f, p.rimStrength, p.noiseScale));
                sharedMpb.SetVector(PropExplosionCenter, centerVec);
                sharedMpb.SetFloat(PropEdgeWidth, 0.115f);
                p.renderer.SetPropertyBlock(sharedMpb);
            }
        }

        // ---------------------------------------------------------------------
        // 6. Tumbling 3D Glowing Ship Debris Shards with Neon Plasma Trails
        // ---------------------------------------------------------------------
        if (debrisShards != null)
        {
            for (int i = 0; i < debrisShards.Length; i++)
            {
                ref DebrisShard s = ref debrisShards[i];
                if (!s.active || s.renderer == null) continue;

                float age01 = t / s.lifetime;
                if (age01 >= 1.0f)
                {
                    s.renderer.enabled = false;
                    if (s.trail != null) s.trail.emitting = false;
                    s.active = false;
                    continue;
                }

                if (dt > 0f)
                {
                    s.transform.localPosition += s.velocity * dt;
                    s.velocity *= Mathf.Exp(-s.drag * dt);
                    s.transform.Rotate(s.angularVelocity * dt, Space.Self);
                }

                float shrink = age01 > 0.72f ? Mathf.Lerp(1.0f, 0.12f, (age01 - 0.72f) / 0.28f) : 1.0f;
                s.transform.localScale = s.baseScale * shrink;

                // Burn up cleanly in last 28% while cooling from incandescent white-hot metal to charred glowing violet hull
                float dissolve = age01 > 0.70f ? Mathf.Clamp01((age01 - 0.70f) / 0.30f) : 0f;
                float shardHeat = Mathf.Lerp(0.75f, -0.32f, EaseOutQuad(age01));

                sharedMpb.Clear();
                sharedMpb.SetVector(PropPuffData, new Vector4(dissolve, age01, s.seed, shardHeat));
                // wobbleAmp = 0.0 keeps crisp angular faceted hull geometry intact!
                sharedMpb.SetVector(PropPuffStyle, new Vector4(0.0f, t * 1.2f, 1.15f, 4.2f));
                sharedMpb.SetVector(PropExplosionCenter, centerVec);
                sharedMpb.SetFloat(PropEdgeWidth, 0.14f);
                s.renderer.SetPropertyBlock(sharedMpb);
            }
        }

        // ---------------------------------------------------------------------
        // 7. Dynamic HDR Explosion Point Light (with subtle 85ms chain-pop kick)
        // ---------------------------------------------------------------------
        if (explosionLight != null)
        {
            float lightT = Mathf.Clamp01(t / 0.95f);
            float baseDecay = Mathf.Pow(1f - lightT, 2.35f);
            float popBoost = Mathf.Exp(-Mathf.Pow((t - 0.088f) / 0.042f, 2f)) * 0.36f;
            explosionLight.intensity = 165f * scaleMultiplier * Mathf.Clamp01(baseDecay + popBoost);
            explosionLight.color = Color.Lerp(
                new Color(1.0f, 0.90f, 1.0f),
                new Color(0.86f, 0.14f, 1.0f),
                Mathf.Clamp01(lightT * 1.4f)
            );
        }
    }

    private void UpdateShockwaveRing(
        Transform ringTransform,
        MeshRenderer ringRenderer,
        float t,
        float startDelay,
        float duration,
        float startRadius,
        float endRadius,
        Color startCol,
        Color midCol,
        Color endCol,
        float peakIntensity)
    {
        if (ringRenderer == null) return;

        float localT = t - startDelay;
        if (localT < 0f || localT >= duration)
        {
            if (ringRenderer.enabled) ringRenderer.enabled = false;
            return;
        }

        ringRenderer.enabled = true;
        float f = localT / duration;
        float radius = Mathf.Lerp(startRadius, endRadius, EaseOutQuart(f));
        ringTransform.localScale = new Vector3(radius, 1f, radius);

        Color c = f < 0.35f
            ? Color.Lerp(startCol, midCol, f / 0.35f)
            : Color.Lerp(midCol, endCol, (f - 0.35f) / 0.65f);

        sharedMpb.Clear();
        sharedMpb.SetColor(PropColor, c);
        sharedMpb.SetFloat(PropIntensity, Mathf.Lerp(peakIntensity, 1.0f, f));
        ringRenderer.SetPropertyBlock(sharedMpb);
    }

    private static float EaseOutQuad(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv;
    }

    private static float EaseInQuad(float x) => x * x;

    private static float EaseOutQuart(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv * inv;
    }

    private static float EaseOutExpo(float x)
    {
        return x >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * x);
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.85f;
        const float c3 = c1 + 1f;
        float inv = x - 1f;
        return 1f + c3 * inv * inv * inv + c1 * inv * inv;
    }
}

/// <summary>
/// Procedurally generates and caches crisp 128x128 VFX sprite textures and URP Particle materials
/// shared by SpaceshipExplosion and SpaceshipOverdriveVFX (zero external texture dependencies).
/// </summary>
public static class SpaceshipVFXTextures
{
    private const int TexSize = 256;

    private static Mesh cachedSphereMesh;
    private static Mesh cachedIcosphereMesh;
    private static Mesh cachedShockwaveRingMesh;
    private static Mesh cachedImpactSpikesMesh;
    private static Mesh cachedDebrisShardMesh;

    private static Texture2D softCloudTex;
    private static Texture2D glowingDotTex;
    private static Texture2D hollowRingTex;
    private static Texture2D starFlareTex;
    private static Texture2D streakTex;
    private static Texture2D laserBeamTex;
    private static Texture2D scorchCharTex;
    private static Texture2D scorchEmberTex;
    private static Texture2D overdriveConeTex;
    private static Texture2D radialSpeedlinesTex;
    private static Texture2D shockwaveBandTex;
    private static Texture2D whiteSolidTex;

    private static Material toonDissolveFireMat;
    private static Material alphaCloudMat;
    private static Material alphaScorchMat;
    private static Material additiveCloudMat;
    private static Material additiveDotMat;
    private static Material additiveRingMat;
    private static Material additiveFlareMat;
    private static Material additiveStreakMat;
    private static Material additiveLaserBeamMat;
    private static Material additiveScorchEmberMat;
    private static Material additiveOverdriveConeMat;
    private static Material additiveShockwaveBandMat;
    private static Material additiveImpactSpikesMat;

    public static Mesh CachedSphereMesh
    {
        get
        {
            if (cachedSphereMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                MeshFilter mf = temp.GetComponent<MeshFilter>();
                if (mf != null) cachedSphereMesh = mf.sharedMesh;
                if (Application.isPlaying) Object.Destroy(temp);
                else Object.DestroyImmediate(temp);
            }
            return cachedSphereMesh;
        }
    }

    public static Mesh CachedIcosphereMesh
    {
        get
        {
            if (cachedIcosphereMesh == null) cachedIcosphereMesh = BuildIcosphereMesh(subdivisions: 3, radius: 0.5f);
            return cachedIcosphereMesh;
        }
    }

    public static Mesh CachedShockwaveRingMesh
    {
        get
        {
            if (cachedShockwaveRingMesh == null) cachedShockwaveRingMesh = BuildShockwaveRingMesh(segments: 56, innerRadius: 0.34f, outerRadius: 1.0f);
            return cachedShockwaveRingMesh;
        }
    }

    public static Mesh CachedImpactSpikesMesh
    {
        get
        {
            if (cachedImpactSpikesMesh == null) cachedImpactSpikesMesh = BuildImpactSpikesMesh();
            return cachedImpactSpikesMesh;
        }
    }

    public static Mesh CachedDebrisShardMesh
    {
        get
        {
            if (cachedDebrisShardMesh == null) cachedDebrisShardMesh = BuildDebrisShardMesh();
            return cachedDebrisShardMesh;
        }
    }

    public static Texture2D SoftCloudTex
    {
        get
        {
            if (softCloudTex == null) softCloudTex = GenerateSoftCloudTexture();
            return softCloudTex;
        }
    }

    public static Texture2D GlowingDotTex
    {
        get
        {
            if (glowingDotTex == null) glowingDotTex = GenerateGlowingDotTexture();
            return glowingDotTex;
        }
    }

    public static Texture2D HollowRingTex
    {
        get
        {
            if (hollowRingTex == null) hollowRingTex = GenerateHollowRingTexture();
            return hollowRingTex;
        }
    }

    public static Texture2D StarFlareTex
    {
        get
        {
            if (starFlareTex == null) starFlareTex = GenerateStarFlareTexture();
            return starFlareTex;
        }
    }

    public static Texture2D StreakTex
    {
        get
        {
            if (streakTex == null) streakTex = GenerateStreakTexture();
            return streakTex;
        }
    }

    public static Texture2D LaserBeamTex
    {
        get
        {
            if (laserBeamTex == null) laserBeamTex = GenerateLaserBeamTexture();
            return laserBeamTex;
        }
    }

    public static Texture2D ScorchCharTex
    {
        get
        {
            if (scorchCharTex == null) scorchCharTex = GenerateScorchCharTexture();
            return scorchCharTex;
        }
    }

    public static Texture2D ScorchEmberTex
    {
        get
        {
            if (scorchEmberTex == null) scorchEmberTex = GenerateScorchEmberTexture();
            return scorchEmberTex;
        }
    }

    public static Texture2D OverdriveConeTex
    {
        get
        {
            if (overdriveConeTex == null) overdriveConeTex = GenerateOverdriveConeTexture();
            return overdriveConeTex;
        }
    }

    public static Texture2D RadialSpeedlinesTex
    {
        get
        {
            if (radialSpeedlinesTex == null) radialSpeedlinesTex = GenerateRadialSpeedlinesTexture();
            return radialSpeedlinesTex;
        }
    }

    public static Texture2D ShockwaveBandTex
    {
        get
        {
            if (shockwaveBandTex == null) shockwaveBandTex = GenerateShockwaveBandTexture();
            return shockwaveBandTex;
        }
    }

    public static Texture2D WhiteSolidTex
    {
        get
        {
            if (whiteSolidTex == null) whiteSolidTex = GenerateWhiteSolidTexture();
            return whiteSolidTex;
        }
    }

    public static Material ToonDissolveFireMat
    {
        get
        {
            if (toonDissolveFireMat == null)
            {
                Shader toonShader = Shader.Find("SpaceDorr/ToonExplosionParticle");
                if (toonShader != null)
                {
                    toonDissolveFireMat = new Material(toonShader);
                    toonDissolveFireMat.SetColor("_DeepShadowColor", new Color(0.22f, 0.025f, 0.46f, 1.0f));
                    toonDissolveFireMat.SetColor("_ShadowColor", new Color(0.40f, 0.05f, 0.74f, 1.0f));
                    toonDissolveFireMat.SetColor("_MidColor", new Color(1.46f, 0.16f, 1.56f, 1.0f));
                    toonDissolveFireMat.SetColor("_CoreColor", new Color(2.40f, 1.96f, 2.55f, 1.0f));
                    toonDissolveFireMat.SetColor("_RimColor", new Color(1.36f, 0.36f, 1.56f, 1.0f));
                    toonDissolveFireMat.SetFloat("_EdgeWidth", 0.115f);
                }
                else
                {
                    return AlphaCloudMat;
                }
            }
            return toonDissolveFireMat;
        }
    }

    public static Material AdditiveShockwaveBandMat
    {
        get
        {
            if (additiveShockwaveBandMat == null)
            {
                Shader customAdditive = Shader.Find("SpaceDorr/AdditiveParticle");
                if (customAdditive != null)
                {
                    additiveShockwaveBandMat = new Material(customAdditive);
                    additiveShockwaveBandMat.SetTexture("_MainTex", ShockwaveBandTex);
                    additiveShockwaveBandMat.SetFloat("_Intensity", 2.6f);
                    additiveShockwaveBandMat.SetFloat("_EdgeFade", 0.0f);
                    additiveShockwaveBandMat.renderQueue = 3008;
                }
                else
                {
                    additiveShockwaveBandMat = CreateParticleMaterial(ShockwaveBandTex, additive: true);
                }
            }
            return additiveShockwaveBandMat;
        }
    }

    public static Material AdditiveImpactSpikesMat
    {
        get
        {
            if (additiveImpactSpikesMat == null)
            {
                Shader customAdditive = Shader.Find("SpaceDorr/AdditiveParticle");
                if (customAdditive != null)
                {
                    additiveImpactSpikesMat = new Material(customAdditive);
                    additiveImpactSpikesMat.SetTexture("_MainTex", WhiteSolidTex);
                    additiveImpactSpikesMat.SetFloat("_Intensity", 2.8f);
                    additiveImpactSpikesMat.SetFloat("_EdgeFade", 0.0f);
                    additiveImpactSpikesMat.renderQueue = 3010;
                }
                else
                {
                    additiveImpactSpikesMat = CreateParticleMaterial(WhiteSolidTex, additive: true);
                }
            }
            return additiveImpactSpikesMat;
        }
    }

    public static Material AdditiveDotMat
    {
        get
        {
            if (additiveDotMat == null) additiveDotMat = CreateParticleMaterial(GlowingDotTex, additive: true);
            return additiveDotMat;
        }
    }

    public static Material AlphaCloudMat
    {
        get
        {
            if (alphaCloudMat == null) alphaCloudMat = CreateParticleMaterial(SoftCloudTex, additive: false);
            return alphaCloudMat;
        }
    }

    public static Material AdditiveCloudMat
    {
        get
        {
            if (additiveCloudMat == null) additiveCloudMat = CreateParticleMaterial(SoftCloudTex, additive: true);
            return additiveCloudMat;
        }
    }

    public static Material AdditiveRingMat
    {
        get
        {
            if (additiveRingMat == null) additiveRingMat = CreateParticleMaterial(HollowRingTex, additive: true);
            return additiveRingMat;
        }
    }

    public static Material AdditiveFlareMat
    {
        get
        {
            if (additiveFlareMat == null) additiveFlareMat = CreateParticleMaterial(StarFlareTex, additive: true);
            return additiveFlareMat;
        }
    }

    public static Material AdditiveStreakMat
    {
        get
        {
            if (additiveStreakMat == null) additiveStreakMat = CreateParticleMaterial(StreakTex, additive: true);
            return additiveStreakMat;
        }
    }

    public static Material AdditiveLaserBeamMat
    {
        get
        {
            if (additiveLaserBeamMat == null)
            {
                Shader customAdditive = Shader.Find("SpaceDorr/AdditiveParticle");
                if (customAdditive != null)
                {
                    additiveLaserBeamMat = new Material(customAdditive);
                    additiveLaserBeamMat.SetTexture("_MainTex", LaserBeamTex);
                    additiveLaserBeamMat.SetFloat("_Intensity", 2.4f);
                    additiveLaserBeamMat.SetFloat("_EdgeFade", 0.0f);
                    additiveLaserBeamMat.renderQueue = 3000;
                }
                else
                {
                    additiveLaserBeamMat = CreateParticleMaterial(LaserBeamTex, additive: true);
                }
            }
            return additiveLaserBeamMat;
        }
    }

    public static Material AlphaScorchMat
    {
        get
        {
            if (alphaScorchMat == null)
            {
                Shader customAlpha = Shader.Find("SpaceDorr/AlphaParticle");
                if (customAlpha != null)
                {
                    alphaScorchMat = new Material(customAlpha);
                    alphaScorchMat.SetTexture("_MainTex", ScorchCharTex);
                    alphaScorchMat.SetFloat("_Intensity", 1.0f);
                    if (alphaScorchMat.HasProperty("_EdgeFade")) alphaScorchMat.SetFloat("_EdgeFade", 0.0f);
                    alphaScorchMat.renderQueue = 2995;
                }
                else
                {
                    alphaScorchMat = CreateParticleMaterial(ScorchCharTex, additive: false);
                }
            }
            return alphaScorchMat;
        }
    }

    public static Material AdditiveScorchEmberMat
    {
        get
        {
            if (additiveScorchEmberMat == null)
            {
                Shader customAdditive = Shader.Find("SpaceDorr/AdditiveParticle");
                if (customAdditive != null)
                {
                    additiveScorchEmberMat = new Material(customAdditive);
                    additiveScorchEmberMat.SetTexture("_MainTex", ScorchEmberTex);
                    additiveScorchEmberMat.SetFloat("_Intensity", 2.2f);
                    additiveScorchEmberMat.SetFloat("_EdgeFade", 0.0f);
                    additiveScorchEmberMat.renderQueue = 2996;
                }
                else
                {
                    additiveScorchEmberMat = CreateParticleMaterial(ScorchEmberTex, additive: true);
                }
            }
            return additiveScorchEmberMat;
        }
    }

    public static Material AdditiveOverdriveConeMat
    {
        get
        {
            if (additiveOverdriveConeMat == null)
            {
                Shader customAdditive = Shader.Find("SpaceDorr/AdditiveParticle");
                if (customAdditive != null)
                {
                    additiveOverdriveConeMat = new Material(customAdditive);
                    additiveOverdriveConeMat.SetTexture("_MainTex", OverdriveConeTex);
                    additiveOverdriveConeMat.SetFloat("_Intensity", 2.2f);
                    additiveOverdriveConeMat.SetFloat("_EdgeFade", 0.0f);
                    additiveOverdriveConeMat.renderQueue = 3005;
                }
                else
                {
                    additiveOverdriveConeMat = CreateParticleMaterial(OverdriveConeTex, additive: true);
                }
            }
            return additiveOverdriveConeMat;
        }
    }

    private static Material CreateParticleMaterial(Texture2D tex, bool additive)
    {
        Shader customShader = Shader.Find(additive ? "SpaceDorr/AdditiveParticle" : "SpaceDorr/AlphaParticle");
        if (customShader != null)
        {
            Material customMat = new Material(customShader);
            customMat.SetTexture("_MainTex", tex);
            if (customMat.HasProperty("_Intensity")) customMat.SetFloat("_Intensity", additive ? 1.35f : 1.0f);
            if (customMat.HasProperty("_EdgeFade")) customMat.SetFloat("_EdgeFade", 1.0f);
            customMat.renderQueue = 3000;
            return customMat;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

        mat.SetOverrideTag("RenderType", "Transparent");
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f); // Additive vs Alpha
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetInt("_SrcBlendAlpha", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetInt("_DstBlendAlpha", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive)
        {
            mat.EnableKeyword("_BLENDMODE_ADD");
            mat.DisableKeyword("_BLENDMODE_ALPHA");
        }
        else
        {
            mat.EnableKeyword("_BLENDMODE_ALPHA");
            mat.DisableKeyword("_BLENDMODE_ADD");
        }
        mat.renderQueue = 3000;
        return mat;
    }

    private static float Hash2D(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
    }

    private static float ValueNoise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x);
        int iy = Mathf.FloorToInt(y);
        float fx = x - ix;
        float fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float a = Hash2D(ix, iy);
        float b = Hash2D(ix + 1, iy);
        float c = Hash2D(ix, iy + 1);
        float d = Hash2D(ix + 1, iy + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static Texture2D CreateBlankTex(string name)
    {
        Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, mipChain: false);
        tex.name = name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    private static Texture2D GenerateSoftCloudTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_SoftCloud");
        Color[] pixels = new Color[TexSize * TexSize];
        Vector2[] lobes = new Vector2[]
        {
            new Vector2(0.0f, 0.0f),
            new Vector2(0.18f, 0.12f),
            new Vector2(-0.19f, 0.10f),
            new Vector2(0.12f, -0.18f),
            new Vector2(-0.14f, -0.16f)
        };
        float[] lobeRadii = new float[] { 0.42f, 0.28f, 0.29f, 0.26f, 0.27f };

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                Vector2 p = new Vector2(vx, vy);

                float lobeField = 0f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float d = Vector2.Distance(p, lobes[i]) / lobeRadii[i];
                    float val = Mathf.Clamp01(1f - d * d);
                    lobeField = Mathf.Max(lobeField, val);
                }

                float n1 = ValueNoise(vx * 2.2f + 11.3f, vy * 2.2f + 7.7f);
                float n2 = ValueNoise(vx * 4.1f + 23.1f, vy * 4.1f + 19.2f);
                float fbm = n1 * 0.72f + n2 * 0.28f;

                float distEdge = Mathf.Clamp01(1f - p.magnitude);
                float edgeMask = Mathf.SmoothStep(0.10f, 0.36f, distEdge);
                float alpha = Mathf.SmoothStep(0.18f, 0.42f, (lobeField * 0.92f + fbm * 0.24f) * edgeMask);
                float shade = Mathf.Clamp01(0.86f + fbm * 0.14f);
                float rgb = alpha > 0.002f ? shade : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateHollowRingTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_HollowRing");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);

                // Bright crisp ring ridge at r = 0.72 with soft feathered inner & outer glow
                float d = r - 0.72f;
                float sharp = Mathf.Exp(-(d * d) / (2f * 0.048f * 0.048f));
                float innerTail = (r < 0.72f) ? Mathf.Exp(-((0.72f - r) * (0.72f - r)) / (2f * 0.12f * 0.12f)) * 0.42f : 0f;
                float edgeMask = 1f - Mathf.SmoothStep(0.78f, 0.90f, r);
                float alpha = Mathf.Clamp01((sharp + innerTail) * edgeMask);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateStarFlareTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_StarFlare");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);

                // Hot central core
                float core = Mathf.Exp(-(r * r) / (2f * 0.13f * 0.13f));
                float halo = Mathf.Exp(-(r * r) / (2f * 0.30f * 0.30f)) * 0.38f;

                // 4 primary axial rays
                float rayH = Mathf.Exp(-Mathf.Abs(vy) * 18f) * Mathf.Exp(-Mathf.Abs(vx) * 2.4f);
                float rayV = Mathf.Exp(-Mathf.Abs(vx) * 18f) * Mathf.Exp(-Mathf.Abs(vy) * 2.4f);

                // 4 secondary diagonal rays
                float d1 = (vx + vy) * 0.7071f;
                float d2 = (vx - vy) * 0.7071f;
                float rayD1 = Mathf.Exp(-Mathf.Abs(d1) * 22f) * Mathf.Exp(-Mathf.Abs(d2) * 3.8f) * 0.65f;
                float rayD2 = Mathf.Exp(-Mathf.Abs(d2) * 22f) * Mathf.Exp(-Mathf.Abs(d1) * 3.8f) * 0.65f;

                float edgeMask = 1f - Mathf.SmoothStep(0.72f, 0.90f, r);
                float alpha = Mathf.Clamp01((core + halo + rayH + rayV + rayD1 + rayD2) * edgeMask);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateStreakTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_Streak");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;

                // Bright tapered plasma streak along X axis
                float along = Mathf.Exp(-(vx * vx) / (2f * 0.46f * 0.46f));
                float across = Mathf.Exp(-(vy * vy) / (2f * 0.13f * 0.13f));
                float core = Mathf.Exp(-(vy * vy) / (2f * 0.055f * 0.055f)) * 0.75f;
                float endMaskX = 1f - Mathf.SmoothStep(0.72f, 0.90f, Mathf.Abs(vx));
                float endMaskY = 1f - Mathf.SmoothStep(0.72f, 0.90f, Mathf.Abs(vy));
                float alpha = Mathf.Clamp01(along * (across + core) * endMaskX * endMaskY);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateLaserBeamTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_LaserBeam");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            float core = Mathf.Exp(-(vy * vy) / (2f * 0.09f * 0.09f));
            float glow = Mathf.Exp(-(vy * vy) / (2f * 0.28f * 0.28f)) * 0.65f;
            float edgeY = 1f - Mathf.SmoothStep(0.78f, 0.95f, Mathf.Abs(vy));
            float profileY = Mathf.Clamp01((core + glow) * edgeY);

            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float endCapX = 1f - Mathf.SmoothStep(0.94f, 1.0f, Mathf.Abs(vx));
                float alpha = profileY * endCapX;
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateScorchCharTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_ScorchChar");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);
                float n1 = ValueNoise(vx * 3.8f + 5.1f, vy * 3.8f + 8.3f);
                float n2 = ValueNoise(vx * 7.5f + 13.7f, vy * 7.5f + 3.9f);
                float fbm = n1 * 0.65f + n2 * 0.35f;

                float radius = r + (fbm - 0.5f) * 0.32f;
                float alpha = 1f - Mathf.SmoothStep(0.28f, 0.72f, radius);
                float edgeCut = 1f - Mathf.SmoothStep(0.75f, 0.85f, r);
                alpha = Mathf.Clamp01(alpha * edgeCut * 0.92f);
                if (alpha <= 0.003f) alpha = 0f;

                pixels[y * TexSize + x] = new Color(0.05f, 0.03f, 0.06f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateScorchEmberTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_ScorchEmber");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);
                float n1 = ValueNoise(vx * 4.5f + 2.7f, vy * 4.5f + 9.4f);
                float core = Mathf.Exp(-(r * r) / (2f * 0.16f * 0.16f));
                float ring = Mathf.Exp(-((r - 0.30f) * (r - 0.30f)) / (2f * 0.085f * 0.085f)) * (0.45f + 0.55f * n1);
                float edgeCut = 1f - Mathf.SmoothStep(0.50f, 0.65f, r);
                float alpha = Mathf.Clamp01((core + ring) * edgeCut);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateOverdriveConeTexture()
    {
        Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, mipChain: false);
        tex.name = "VFX_OverdriveCone";
        tex.wrapModeU = TextureWrapMode.Repeat;
        tex.wrapModeV = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float v = y / (float)(TexSize - 1); // 0 = nozzle base, 1 = tip
            float baseGlow = Mathf.SmoothStep(0.0f, 0.08f, v);
            float lengthFade = Mathf.Pow(1f - v, 1.55f);
            float env = baseGlow * lengthFade;

            for (int x = 0; x < TexSize; x++)
            {
                float u = x / (float)(TexSize - 1);
                float angle = u * Mathf.PI * 2f;
                float s1 = ValueNoise(Mathf.Cos(angle) * 2.5f + 4.0f, v * 5.0f + 1.3f);
                float s2 = ValueNoise(Mathf.Sin(angle) * 4.0f + 9.0f, v * 9.0f + 5.7f);
                float streaks = 0.55f + 0.45f * (s1 * 0.65f + s2 * 0.35f);
                float machRings = 0.80f + 0.20f * Mathf.Sin(v * 26f);
                float alpha = Mathf.Clamp01(env * streaks * machRings * 1.15f);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateRadialSpeedlinesTexture()
    {
        const int Size = 512;
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false);
        tex.name = "VFX_RadialSpeedlines";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[Size * Size];

        for (int y = 0; y < Size; y++)
        {
            float vy = (y / (float)(Size - 1)) * 2f - 1f;
            for (int x = 0; x < Size; x++)
            {
                float vx = (x / (float)(Size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);
                if (r < 0.42f || r > 0.98f)
                {
                    pixels[y * Size + x] = new Color(0f, 0f, 0f, 0f);
                    continue;
                }

                float ang = Mathf.Atan2(vy, vx) + Mathf.PI;
                float u = ang / (Mathf.PI * 2f);
                float radialIn = Mathf.InverseLerp(0.42f, 0.76f, r);
                float radialOutFade = 1f - Mathf.SmoothStep(0.84f, 0.98f, r);

                float n1 = ValueNoise(u * 64f + 3.1f, r * 0.9f + 0.7f);
                float n2 = ValueNoise(u * 128f + 17.3f, r * 1.4f + 4.2f);
                float streakRaw = n1 * 0.60f + n2 * 0.40f;
                float streak = Mathf.SmoothStep(0.72f, 0.92f, streakRaw);

                float alpha = Mathf.Clamp01(streak * Mathf.Pow(radialIn, 1.3f) * radialOutFade * 0.85f);
                if (alpha <= 0.002f) alpha = 0f;
                float colorMix = 0.5f + 0.5f * Mathf.Sin(ang * 3f + n1 * 2.0f);
                Color c = Color.Lerp(new Color(0.18f, 0.95f, 1.0f, alpha), new Color(1.0f, 0.24f, 0.78f, alpha), colorMix);
                pixels[y * Size + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateGlowingDotTexture()
    {
        Texture2D tex = CreateBlankTex("VFX_GlowingDot");
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float vy = (y / (float)(TexSize - 1)) * 2f - 1f;
            for (int x = 0; x < TexSize; x++)
            {
                float vx = (x / (float)(TexSize - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(vx * vx + vy * vy);

                float solidCore = 1f - Mathf.SmoothStep(0.32f, 0.44f, r);
                float softHalo = Mathf.Exp(-(r * r) / (2f * 0.24f * 0.24f)) * 0.62f;
                float edgeCut = 1f - Mathf.SmoothStep(0.76f, 0.88f, r);
                float alpha = Mathf.Clamp01((solidCore + softHalo) * edgeCut);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateShockwaveBandTexture()
    {
        Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, mipChain: false);
        tex.name = "VFX_ShockwaveBand";
        tex.wrapModeU = TextureWrapMode.Repeat;
        tex.wrapModeV = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[TexSize * TexSize];

        for (int y = 0; y < TexSize; y++)
        {
            float v = y / (float)(TexSize - 1); // 0 = inner tail, 1 = outer leading edge
            float leadingRidge = Mathf.Exp(-Mathf.Pow((v - 0.80f) / 0.045f, 2f));
            float secondaryRipple = Mathf.Exp(-Mathf.Pow((v - 0.56f) / 0.075f, 2f)) * 0.42f;
            float innerTail = (v < 0.80f) ? Mathf.Exp(-Mathf.Pow((0.80f - v) / 0.22f, 2f)) * 0.48f : 0f;
            float innerFade = Mathf.SmoothStep(0.02f, 0.18f, v);
            float outerFade = 1f - Mathf.SmoothStep(0.84f, 0.97f, v);
            float radialProfile = (leadingRidge + secondaryRipple + innerTail) * innerFade * outerFade;

            for (int x = 0; x < TexSize; x++)
            {
                float u = x / (float)(TexSize - 1);
                float angle = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(angle);
                float sy = Mathf.Sin(angle);
                float streak1 = ValueNoise(cx * 5.0f + 7.2f, sy * 5.0f + v * 2.5f + 3.1f);
                float streak2 = ValueNoise(cx * 12.0f + 19.4f, sy * 12.0f + v * 4.0f + 11.7f);
                float radialEnergy = 0.68f + 0.32f * (streak1 * 0.65f + streak2 * 0.35f);

                float alpha = Mathf.Clamp01(radialProfile * radialEnergy * 1.15f);
                if (alpha <= 0.002f) alpha = 0f;
                float rgb = alpha > 0.002f ? 1f : 0f;
                pixels[y * TexSize + x] = new Color(rgb, rgb, rgb, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateWhiteSolidTexture()
    {
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
        tex.name = "VFX_WhiteSolid";
        Color[] pixels = new Color[16];
        for (int i = 0; i < 16; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Mesh BuildIcosphereMesh(int subdivisions, float radius)
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        List<Vector3> verts = new List<Vector3>(650)
        {
            new Vector3(-1,  t,  0).normalized,
            new Vector3( 1,  t,  0).normalized,
            new Vector3(-1, -t,  0).normalized,
            new Vector3( 1, -t,  0).normalized,

            new Vector3( 0, -1,  t).normalized,
            new Vector3( 0,  1,  t).normalized,
            new Vector3( 0, -1, -t).normalized,
            new Vector3( 0,  1, -t).normalized,

            new Vector3( t,  0, -1).normalized,
            new Vector3( t,  0,  1).normalized,
            new Vector3(-t,  0, -1).normalized,
            new Vector3(-t,  0,  1).normalized
        };

        List<int> tris = new List<int>(4000)
        {
            0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
            1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
            3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
            4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
        };

        Dictionary<long, int> midpointCache = new Dictionary<long, int>(1024);

        for (int s = 0; s < subdivisions; s++)
        {
            midpointCache.Clear();
            List<int> nextTris = new List<int>(tris.Count * 4);

            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i];
                int b = tris[i + 1];
                int c = tris[i + 2];

                int ab = GetIcosphereMidpoint(a, b, verts, midpointCache);
                int bc = GetIcosphereMidpoint(b, c, verts, midpointCache);
                int ca = GetIcosphereMidpoint(c, a, verts, midpointCache);

                nextTris.Add(a);  nextTris.Add(ab); nextTris.Add(ca);
                nextTris.Add(b);  nextTris.Add(bc); nextTris.Add(ab);
                nextTris.Add(c);  nextTris.Add(ca); nextTris.Add(bc);
                nextTris.Add(ab); nextTris.Add(bc); nextTris.Add(ca);
            }

            tris = nextTris;
        }

        // Enforce guaranteed outward triangle winding
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 va = verts[tris[i]];
            Vector3 vb = verts[tris[i + 1]];
            Vector3 vc = verts[tris[i + 2]];
            Vector3 faceNormal = Vector3.Cross(vb - va, vc - va);
            if (Vector3.Dot(faceNormal, va + vb + vc) < 0f)
            {
                int tmp = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = tmp;
            }
        }

        Vector3[] finalVerts = new Vector3[verts.Count];
        Vector3[] finalNormals = new Vector3[verts.Count];
        Vector2[] finalUvs = new Vector2[verts.Count];
        Color[] finalColors = new Color[verts.Count];
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 dir = verts[i].normalized;
            finalVerts[i] = dir * radius;
            finalNormals[i] = dir;
            finalUvs[i] = new Vector2(0.5f + Mathf.Atan2(dir.z, dir.x) / (2f * Mathf.PI), 0.5f + Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) / Mathf.PI);
            finalColors[i] = Color.white;
        }

        Mesh mesh = new Mesh();
        mesh.name = "VFX_AnimeIcosphere";
        mesh.vertices = finalVerts;
        mesh.normals = finalNormals;
        mesh.uv = finalUvs;
        mesh.colors = finalColors;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static int GetIcosphereMidpoint(int i1, int i2, List<Vector3> verts, Dictionary<long, int> cache)
    {
        long low = i1 < i2 ? i1 : i2;
        long high = i1 < i2 ? i2 : i1;
        long key = (low << 32) | (high & 0xFFFFFFFFL);
        if (cache.TryGetValue(key, out int existing))
        {
            return existing;
        }

        Vector3 mid = (verts[i1] + verts[i2]).normalized;
        int idx = verts.Count;
        verts.Add(mid);
        cache[key] = idx;
        return idx;
    }

    private static Mesh BuildShockwaveRingMesh(int segments, float innerRadius, float outerRadius)
    {
        Mesh mesh = new Mesh();
        mesh.name = "VFX_ShockwaveRing3D";

        int ringVerts = segments + 1;
        Vector3[] verts = new Vector3[ringVerts * 2];
        Vector2[] uvs = new Vector2[ringVerts * 2];
        Color[] cols = new Color[ringVerts * 2];
        int[] tris = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * Mathf.PI * 2f;
            float cx = Mathf.Cos(angle);
            float sz = Mathf.Sin(angle);

            verts[i] = new Vector3(cx * innerRadius, 0f, sz * innerRadius);
            uvs[i] = new Vector2(u, 0f);
            cols[i] = Color.white;

            verts[ringVerts + i] = new Vector3(cx * outerRadius, 0f, sz * outerRadius);
            uvs[ringVerts + i] = new Vector2(u, 1f);
            cols[ringVerts + i] = Color.white;
        }

        int ti = 0;
        for (int i = 0; i < segments; i++)
        {
            int a = i;
            int b = i + 1;
            int c = ringVerts + i;
            int d = ringVerts + i + 1;
            tris[ti++] = a;
            tris[ti++] = c;
            tris[ti++] = b;
            tris[ti++] = b;
            tris[ti++] = c;
            tris[ti++] = d;
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildImpactSpikesMesh()
    {
        const int SpikeCount = 18;
        List<Vector3> verts = new List<Vector3>(SpikeCount * 6);
        List<Vector2> uvs = new List<Vector2>(SpikeCount * 6);
        List<Color> cols = new List<Color>(SpikeCount * 6);
        List<int> tris = new List<int>(SpikeCount * 24);

        float goldenAngle = 2.3999632f;
        Color coreCol = new Color(1.0f, 0.96f, 1.0f, 1.0f);
        Color midCol = new Color(1.0f, 0.36f, 0.96f, 0.85f);
        Color tipCol = new Color(0.90f, 0.15f, 1.0f, 0.0f);

        for (int i = 0; i < SpikeCount; i++)
        {
            float y = 1f - ((i + 0.5f) / SpikeCount) * 2f;
            float r = Mathf.Sqrt(Mathf.Max(0.001f, 1f - y * y));
            float theta = i * goldenAngle;
            Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r).normalized;

            Vector3 upRef = Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 right = Vector3.Cross(upRef, dir).normalized;
            Vector3 forward = Vector3.Cross(dir, right).normalized;

            // Asymmetric anime spike lengths (alternating long razor needles & sharp mid spikes)
            float length = (i % 3 == 0) ? 1.38f : ((i % 3 == 1) ? 0.96f : 0.72f);
            float halfWidth = (i % 3 == 0) ? 0.088f : 0.068f;
            float shoulderDist = length * 0.20f;

            int baseIdx = verts.Count;
            verts.Add(Vector3.zero);
            uvs.Add(new Vector2(0.5f, 0.5f));
            cols.Add(coreCol);

            Vector3 shoulderCenter = dir * shoulderDist;
            verts.Add(shoulderCenter + right * halfWidth);
            verts.Add(shoulderCenter + forward * halfWidth);
            verts.Add(shoulderCenter - right * halfWidth);
            verts.Add(shoulderCenter - forward * halfWidth);
            for (int k = 0; k < 4; k++)
            {
                uvs.Add(new Vector2(0.5f, 0.5f));
                cols.Add(midCol);
            }

            verts.Add(dir * length);
            uvs.Add(new Vector2(0.5f, 0.5f));
            cols.Add(tipCol);

            for (int k = 0; k < 4; k++)
            {
                int s0 = baseIdx + 1 + k;
                int s1 = baseIdx + 1 + ((k + 1) % 4);
                int tip = baseIdx + 5;

                // Inner cap from origin to shoulder
                tris.Add(baseIdx);
                tris.Add(s1);
                tris.Add(s0);

                // Tapered outer spike blade from shoulder to sharp tip
                tris.Add(s0);
                tris.Add(s1);
                tris.Add(tip);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "VFX_AnimeImpactSpikes3D";
        mesh.vertices = verts.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.colors = cols.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh BuildDebrisShardMesh()
    {
        // Faceted angular metallic ship hull fragment (flat-shaded triangles for crisp cel highlights)
        Vector3[] pts = new Vector3[]
        {
            new Vector3( 0.00f,  0.14f,  0.58f), // 0: sharp front tip
            new Vector3(-0.46f,  0.08f,  0.05f), // 1: left wing edge
            new Vector3( 0.42f,  0.16f, -0.06f), // 2: right angled edge
            new Vector3( 0.08f,  0.22f, -0.48f), // 3: top rear ridge
            new Vector3(-0.24f, -0.18f, -0.34f), // 4: bottom-left keel
            new Vector3( 0.26f, -0.15f,  0.12f)  // 5: bottom-right keel
        };

        int[] idx = new int[]
        {
            0, 1, 2,
            1, 3, 2,
            0, 2, 5,
            2, 3, 5,
            0, 5, 4,
            0, 4, 1,
            1, 4, 3,
            3, 4, 5
        };

        Vector3[] verts = new Vector3[idx.Length];
        Vector3[] normals = new Vector3[idx.Length];
        Color[] cols = new Color[idx.Length];
        int[] tris = new int[idx.Length];

        for (int i = 0; i < idx.Length; i += 3)
        {
            Vector3 a = pts[idx[i]];
            Vector3 b = pts[idx[i + 1]];
            Vector3 c = pts[idx[i + 2]];

            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, a + b + c) < 0f)
            {
                Vector3 tmp = b;
                b = c;
                c = tmp;
                n = -n;
            }
            n.Normalize();

            verts[i] = a;     normals[i] = n;     cols[i] = Color.white; tris[i] = i;
            verts[i + 1] = b; normals[i + 1] = n; cols[i + 1] = Color.white; tris[i + 1] = i + 1;
            verts[i + 2] = c; normals[i + 2] = n; cols[i + 2] = Color.white; tris[i + 2] = i + 2;
        }

        Mesh mesh = new Mesh();
        mesh.name = "VFX_ShipDebrisShard";
        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }
}

/// <summary>
/// Dramatic VFX bundle for R3 / C Afterburner Overdrive on the player spaceship (StarSparrow21):
/// 1. Double sonic-boom ignition shockwave rings (Cyan-Electric & Hot Neon Pink) + 45 radial sparks
/// 2. Volumetric 3D tapered thruster flame cones (outer neon pink sheath + inner white-cyan core)
/// 3. Thick mega plasma engine plumes + wingtip cyan-pink-violet ion ribbons
/// 4. Dense local-space warp speed-lines tunnel rushing past the ship and camera
/// 5. Screen-space radial speedlines & boost vignette overlay on HUD canvas
/// </summary>
public class SpaceshipOverdriveVFX : MonoBehaviour
{
    private Transform vfxRoot;
    private ParticleSystem[] megaPlumes;
    private ParticleSystem ignitionCyanRingPS;
    private ParticleSystem ignitionPinkRingPS;
    private ParticleSystem ignitionSparksPS;
    private ParticleSystem warpTunnelPS;
    private TrailRenderer[] wingRibbons;

    private Transform[] outerCones;
    private Transform[] innerCones;
    private Vector3[] outerConeBaseScale;
    private Vector3[] innerConeBaseScale;
    private Light overdriveLight;

    private GameObject screenOverlayRoot;
    private UnityEngine.UI.RawImage speedlinesLayerA;
    private UnityEngine.UI.RawImage speedlinesLayerB;

    private float overdriveBlend = 0f;
    private bool isInitialized = false;
    private bool isActive = false;

    private static Mesh cachedConeMesh;
    private static Material sharedOuterConeMat;
    private static Material sharedInnerConeMat;

    private static readonly Vector3[] NozzlePositions = new Vector3[]
    {
        new Vector3(0f, 0.117f, -4.95f),
        new Vector3(0.36f, -0.486f, -4.90f),
        new Vector3(-0.36f, -0.486f, -4.90f)
    };

    private static readonly Vector3[] WingtipPositions = new Vector3[]
    {
        new Vector3(-5.2f, -0.15f, -1.8f),
        new Vector3(5.2f, -0.15f, -1.8f)
    };

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnDisable()
    {
        if (screenOverlayRoot != null)
        {
            screenOverlayRoot.SetActive(false);
        }
    }

    public void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        Transform existing = transform.Find("Overdrive_VFXRoot");
        if (existing != null)
        {
            vfxRoot = existing;
        }
        else
        {
            GameObject rootObj = new GameObject("Overdrive_VFXRoot");
            rootObj.transform.SetParent(transform, false);
            vfxRoot = rootObj.transform;
        }

        EnsureSharedConeAssets();
        BuildIgnitionBurstPS();
        BuildThrusterFlameCones();
        BuildMegaEnginePlumes();
        BuildWingtipIonRibbons();
        BuildWarpSpeedLinesTunnel();

        GameObject lightObj = new GameObject("Overdrive_RearLight");
        lightObj.transform.SetParent(vfxRoot, false);
        lightObj.transform.localPosition = new Vector3(0f, -0.2f, -6.5f);
        overdriveLight = lightObj.AddComponent<Light>();
        overdriveLight.type = LightType.Point;
        overdriveLight.color = new Color(0.55f, 0.78f, 1.0f);
        overdriveLight.intensity = 0f;
        overdriveLight.range = 36f;
        overdriveLight.shadows = LightShadows.None;

        SetOverdriveActive(false);
    }

    private static void EnsureSharedConeAssets()
    {
        if (cachedConeMesh == null)
        {
            cachedConeMesh = BuildFlameConeMesh(16);
        }

        if (sharedOuterConeMat == null)
        {
            sharedOuterConeMat = new Material(SpaceshipVFXTextures.AdditiveOverdriveConeMat);
            sharedOuterConeMat.color = new Color(1.0f, 0.24f, 0.78f, 0.92f);
            if (sharedOuterConeMat.HasProperty("_Intensity")) sharedOuterConeMat.SetFloat("_Intensity", 2.4f);
        }

        if (sharedInnerConeMat == null)
        {
            sharedInnerConeMat = new Material(SpaceshipVFXTextures.AdditiveOverdriveConeMat);
            sharedInnerConeMat.color = new Color(0.68f, 0.99f, 1.0f, 1.0f);
            if (sharedInnerConeMat.HasProperty("_Intensity")) sharedInnerConeMat.SetFloat("_Intensity", 2.8f);
        }
    }

    private static Mesh BuildFlameConeMesh(int segments)
    {
        Mesh mesh = new Mesh();
        mesh.name = "OverdriveFlameCone";

        int vertsPerRing = segments + 1;
        Vector3[] verts = new Vector3[vertsPerRing * 2];
        Vector2[] uvs = new Vector2[vertsPerRing * 2];
        Color[] cols = new Color[vertsPerRing * 2];
        int[] tris = new int[segments * 6];

        for (int i = 0; i < vertsPerRing; i++)
        {
            float u = i / (float)segments;
            float angle = u * Mathf.PI * 2f;
            float cx = Mathf.Cos(angle);
            float cy = Mathf.Sin(angle);

            // Base ring at z = 0 (radius 1.0)
            verts[i] = new Vector3(cx, cy, 0f);
            uvs[i] = new Vector2(u, 0f);
            cols[i] = Color.white;

            // Tip ring at z = 1 (radius 0.06)
            verts[vertsPerRing + i] = new Vector3(cx * 0.06f, cy * 0.06f, 1f);
            uvs[vertsPerRing + i] = new Vector2(u, 1f);
            cols[vertsPerRing + i] = Color.white;
        }

        int ti = 0;
        for (int i = 0; i < segments; i++)
        {
            int a = i;
            int b = i + 1;
            int c = vertsPerRing + i;
            int d = vertsPerRing + i + 1;
            tris[ti++] = a;
            tris[ti++] = c;
            tris[ti++] = b;
            tris[ti++] = b;
            tris[ti++] = c;
            tris[ti++] = d;
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public void TriggerIgnitionBurst()
    {
        EnsureInitialized();
        if (ignitionCyanRingPS != null) ignitionCyanRingPS.Emit(1);
        if (ignitionPinkRingPS != null) ignitionPinkRingPS.Emit(1);
        if (ignitionSparksPS != null) ignitionSparksPS.Emit(45);
    }

    public void SetOverdriveActive(bool active)
    {
        EnsureInitialized();
        isActive = active;

        if (megaPlumes != null)
        {
            for (int i = 0; i < megaPlumes.Length; i++)
            {
                if (megaPlumes[i] == null) continue;
                var em = megaPlumes[i].emission;
                em.enabled = active;
                if (active && !megaPlumes[i].isPlaying) megaPlumes[i].Play();
            }
        }

        if (wingRibbons != null)
        {
            for (int i = 0; i < wingRibbons.Length; i++)
            {
                if (wingRibbons[i] == null) continue;
                wingRibbons[i].emitting = active;
            }
        }

        if (warpTunnelPS != null)
        {
            var em = warpTunnelPS.emission;
            em.enabled = active;
            if (active && !warpTunnelPS.isPlaying) warpTunnelPS.Play();
        }

        if (active)
        {
            EnsureScreenOverlay();
        }
    }

    private void Update()
    {
        if (!isInitialized) return;

        float dt = Time.deltaTime;
        float targetBlend = isActive ? 1f : 0f;
        float blendSpeed = isActive ? 12f : 5f;
        overdriveBlend = Mathf.MoveTowards(overdriveBlend, targetBlend, blendSpeed * dt);

        bool showCones = overdriveBlend > 0.005f;
        float t = Time.time;

        if (outerCones != null)
        {
            for (int i = 0; i < outerCones.Length; i++)
            {
                float flutter = 1f + 0.14f * Mathf.Sin(t * 68f + i * 1.9f) + 0.07f * Mathf.Cos(t * 113f + i * 0.7f);
                if (outerCones[i] != null)
                {
                    if (outerCones[i].gameObject.activeSelf != showCones) outerCones[i].gameObject.SetActive(showCones);
                    if (showCones)
                    {
                        Vector3 bs = outerConeBaseScale[i];
                        outerCones[i].localScale = new Vector3(
                            bs.x * overdriveBlend * (0.94f + 0.08f * flutter),
                            bs.y * overdriveBlend * (0.94f + 0.08f * flutter),
                            bs.z * overdriveBlend * flutter);
                        outerCones[i].Rotate(0f, 0f, (i % 2 == 0 ? 420f : -420f) * dt, Space.Self);
                    }
                }
                if (innerCones != null && innerCones[i] != null)
                {
                    if (innerCones[i].gameObject.activeSelf != showCones) innerCones[i].gameObject.SetActive(showCones);
                    if (showCones)
                    {
                        Vector3 bs = innerConeBaseScale[i];
                        innerCones[i].localScale = new Vector3(
                            bs.x * overdriveBlend * (0.95f + 0.06f * flutter),
                            bs.y * overdriveBlend * (0.95f + 0.06f * flutter),
                            bs.z * overdriveBlend * (0.92f + 0.14f * flutter));
                        innerCones[i].Rotate(0f, 0f, (i % 2 == 0 ? -560f : 560f) * dt, Space.Self);
                    }
                }
            }
        }

        if (overdriveLight != null)
        {
            float pulse = 65f + 10f * Mathf.Sin(t * 42f);
            overdriveLight.intensity = pulse * overdriveBlend;
            overdriveLight.color = Color.Lerp(new Color(0.28f, 0.94f, 1.0f), new Color(1.0f, 0.30f, 0.80f), 0.5f + 0.5f * Mathf.Sin(t * 14f));
        }

        if (screenOverlayRoot != null)
        {
            if (screenOverlayRoot.activeSelf != showCones)
            {
                screenOverlayRoot.SetActive(showCones);
            }
            if (showCones)
            {
                float screenAlpha = overdriveBlend * (0.42f + 0.16f * (0.5f + 0.5f * Mathf.Sin(t * 28f)));
                if (speedlinesLayerA != null)
                {
                    speedlinesLayerA.color = new Color(1f, 1f, 1f, screenAlpha);
                    speedlinesLayerA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 24f);
                }
                if (speedlinesLayerB != null)
                {
                    speedlinesLayerB.color = new Color(1f, 0.72f, 0.95f, screenAlpha * 0.72f);
                    speedlinesLayerB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 38f + 45f);
                }
            }
        }
    }

    private void EnsureScreenOverlay()
    {
        if (screenOverlayRoot != null) return;

        Transform parentCanvas = null;
        if (GameManager.Instance != null && GameManager.Instance.HudCanvas != null)
        {
            parentCanvas = GameManager.Instance.HudCanvas.transform;
        }
        else
        {
            GameObject existing = GameObject.Find("Overdrive_ScreenOverlay_Canvas");
            if (existing == null)
            {
                existing = new GameObject("Overdrive_ScreenOverlay_Canvas");
                Canvas c = existing.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 25;
            }
            parentCanvas = existing.transform;
        }

        screenOverlayRoot = new GameObject("OverdriveScreenOverlay", typeof(RectTransform));
        screenOverlayRoot.transform.SetParent(parentCanvas, false);
        RectTransform rootRect = screenOverlayRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Texture2D tex = SpaceshipVFXTextures.RadialSpeedlinesTex;
        speedlinesLayerA = CreateSpeedlineLayer(screenOverlayRoot.transform, "Speedlines_A", tex, 2600f);
        speedlinesLayerB = CreateSpeedlineLayer(screenOverlayRoot.transform, "Speedlines_B", tex, 2850f);
        screenOverlayRoot.SetActive(false);
    }

    private static UnityEngine.UI.RawImage CreateSpeedlineLayer(Transform parent, string name, Texture2D tex, float squareSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(squareSize, squareSize);
        rect.localScale = Vector3.one;

        UnityEngine.UI.RawImage img = obj.GetComponent<UnityEngine.UI.RawImage>();
        img.texture = tex;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = false;
        return img;
    }

    private void BuildThrusterFlameCones()
    {
        outerCones = new Transform[NozzlePositions.Length];
        innerCones = new Transform[NozzlePositions.Length];
        outerConeBaseScale = new Vector3[NozzlePositions.Length];
        innerConeBaseScale = new Vector3[NozzlePositions.Length];

        for (int i = 0; i < NozzlePositions.Length; i++)
        {
            bool isCenter = (i == 0);
            float outerRad = isCenter ? 0.85f : 0.58f;
            float outerLen = isCenter ? 11.5f : 8.5f;
            float innerRad = isCenter ? 0.45f : 0.30f;
            float innerLen = isCenter ? 7.5f : 5.5f;

            GameObject outerObj = new GameObject("Overdrive_OuterCone_" + i);
            outerObj.transform.SetParent(vfxRoot, false);
            outerObj.transform.localPosition = NozzlePositions[i];
            outerObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            outerConeBaseScale[i] = new Vector3(outerRad, outerRad, outerLen);
            outerObj.transform.localScale = Vector3.zero;
            MeshFilter omf = outerObj.AddComponent<MeshFilter>();
            omf.sharedMesh = cachedConeMesh;
            MeshRenderer omr = outerObj.AddComponent<MeshRenderer>();
            omr.sharedMaterial = sharedOuterConeMat;
            omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            omr.receiveShadows = false;
            outerObj.SetActive(false);
            outerCones[i] = outerObj.transform;

            GameObject innerObj = new GameObject("Overdrive_InnerCone_" + i);
            innerObj.transform.SetParent(vfxRoot, false);
            innerObj.transform.localPosition = NozzlePositions[i];
            innerObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            innerConeBaseScale[i] = new Vector3(innerRad, innerRad, innerLen);
            innerObj.transform.localScale = Vector3.zero;
            MeshFilter imf = innerObj.AddComponent<MeshFilter>();
            imf.sharedMesh = cachedConeMesh;
            MeshRenderer imr = innerObj.AddComponent<MeshRenderer>();
            imr.sharedMaterial = sharedInnerConeMat;
            imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            imr.receiveShadows = false;
            innerObj.SetActive(false);
            innerCones[i] = innerObj.transform;
        }
    }

    private void BuildIgnitionBurstPS()
    {
        // Primary Cyan-Electric shockwave ring
        GameObject ringCyanObj = new GameObject("PS_SonicBoomRing_Cyan");
        ringCyanObj.transform.SetParent(vfxRoot, false);
        ringCyanObj.transform.localPosition = new Vector3(0f, -0.2f, -5.0f);

        ignitionCyanRingPS = ringCyanObj.AddComponent<ParticleSystem>();
        ignitionCyanRingPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mainC = ignitionCyanRingPS.main;
        mainC.playOnAwake = false;
        mainC.loop = false;
        mainC.simulationSpace = ParticleSystemSimulationSpace.World;
        mainC.startLifetime = 0.62f;
        mainC.startSpeed = 0f;
        mainC.startSize = new ParticleSystem.MinMaxCurve(34f, 46f);
        mainC.startColor = new Color(0.28f, 0.98f, 1.0f, 0.98f);
        mainC.maxParticles = 6;
        var emC = ignitionCyanRingPS.emission;
        emC.rateOverTime = 0f;

        var solC = ignitionCyanRingPS.sizeOverLifetime;
        solC.enabled = true;
        solC.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.08f, 1f, 1.0f));

        var colC = ignitionCyanRingPS.colorOverLifetime;
        colC.enabled = true;
        Gradient gCyan = new Gradient();
        gCyan.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.20f, 0.95f, 1f), 0.35f), new GradientColorKey(new Color(0.88f, 0.22f, 0.85f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0.68f, 0.45f), new GradientAlphaKey(0f, 1f) }
        );
        colC.color = gCyan;

        var rendC = ignitionCyanRingPS.GetComponent<ParticleSystemRenderer>();
        rendC.renderMode = ParticleSystemRenderMode.Billboard;
        rendC.sharedMaterial = SpaceshipVFXTextures.AdditiveRingMat;
        rendC.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendC.receiveShadows = false;

        // Secondary Hot Neon Pink shockwave ring slightly behind
        GameObject ringPinkObj = new GameObject("PS_SonicBoomRing_Pink");
        ringPinkObj.transform.SetParent(vfxRoot, false);
        ringPinkObj.transform.localPosition = new Vector3(0f, -0.2f, -6.4f);

        ignitionPinkRingPS = ringPinkObj.AddComponent<ParticleSystem>();
        ignitionPinkRingPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mainP = ignitionPinkRingPS.main;
        mainP.playOnAwake = false;
        mainP.loop = false;
        mainP.simulationSpace = ParticleSystemSimulationSpace.World;
        mainP.startLifetime = 0.56f;
        mainP.startSpeed = 0f;
        mainP.startSize = new ParticleSystem.MinMaxCurve(26f, 36f);
        mainP.startColor = new Color(1.0f, 0.28f, 0.82f, 0.95f);
        mainP.maxParticles = 6;
        var emP = ignitionPinkRingPS.emission;
        emP.rateOverTime = 0f;

        var solP = ignitionPinkRingPS.sizeOverLifetime;
        solP.enabled = true;
        solP.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.10f, 1f, 1.0f));

        var colP = ignitionPinkRingPS.colorOverLifetime;
        colP.enabled = true;
        Gradient gPink = new Gradient();
        gPink.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1.0f, 0.82f, 0.96f), 0f), new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 0.4f), new GradientColorKey(new Color(0.55f, 0.18f, 1.0f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.45f), new GradientAlphaKey(0f, 1f) }
        );
        colP.color = gPink;

        var rendP = ignitionPinkRingPS.GetComponent<ParticleSystemRenderer>();
        rendP.renderMode = ParticleSystemRenderMode.Billboard;
        rendP.sharedMaterial = SpaceshipVFXTextures.AdditiveRingMat;
        rendP.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendP.receiveShadows = false;

        // 45 radial cyan/pink ignition burst sparks
        GameObject sparkObj = new GameObject("PS_SonicBoomSparks");
        sparkObj.transform.SetParent(vfxRoot, false);
        sparkObj.transform.localPosition = new Vector3(0f, -0.2f, -5.2f);

        ignitionSparksPS = sparkObj.AddComponent<ParticleSystem>();
        ignitionSparksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mainS = ignitionSparksPS.main;
        mainS.playOnAwake = false;
        mainS.loop = false;
        mainS.simulationSpace = ParticleSystemSimulationSpace.World;
        mainS.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
        mainS.startSpeed = new ParticleSystem.MinMaxCurve(24f, 55f);
        mainS.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.1f);
        mainS.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.98f, 1.0f, 1f),
            new Color(1.0f, 0.30f, 0.82f, 1f)
        );
        mainS.maxParticles = 60;
        var emS = ignitionSparksPS.emission;
        emS.rateOverTime = 0f;

        var shapeS = ignitionSparksPS.shape;
        shapeS.enabled = true;
        shapeS.shapeType = ParticleSystemShapeType.Circle;
        shapeS.radius = 1.4f;

        var colS = ignitionSparksPS.colorOverLifetime;
        colS.enabled = true;
        colS.color = gCyan;

        var rendS = ignitionSparksPS.GetComponent<ParticleSystemRenderer>();
        rendS.renderMode = ParticleSystemRenderMode.Stretch;
        rendS.lengthScale = 4.2f;
        rendS.velocityScale = 0.07f;
        rendS.sharedMaterial = SpaceshipVFXTextures.AdditiveStreakMat;
        rendS.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendS.receiveShadows = false;
    }

    private void BuildMegaEnginePlumes()
    {
        megaPlumes = new ParticleSystem[NozzlePositions.Length];
        for (int i = 0; i < NozzlePositions.Length; i++)
        {
            GameObject pObj = new GameObject("PS_MegaPlume_" + i);
            pObj.transform.SetParent(vfxRoot, false);
            pObj.transform.localPosition = NozzlePositions[i];
            pObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Fire straight rearward

            ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.44f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(38f, 62f);
            float sizeScale = (i == 0) ? 1.55f : 1.08f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f * sizeScale, 2.6f * sizeScale);
            main.startColor = new Color(0.75f, 0.99f, 1.0f, 1.0f);
            main.maxParticles = 140;

            var em = ps.emission;
            em.rateOverTime = 95f;
            em.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.22f * sizeScale;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.08f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.85f, 1.0f, 1.0f), 0f),
                    new GradientColorKey(new Color(0.18f, 0.94f, 1.0f), 0.28f),
                    new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 0.65f),
                    new GradientColorKey(new Color(0.50f, 0.16f, 0.95f), 1f)
                },
                new GradientAlphaKey[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0.82f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 3.8f;
            rend.velocityScale = 0.07f;
            rend.sharedMaterial = SpaceshipVFXTextures.AdditiveStreakMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;

            megaPlumes[i] = ps;
        }
    }

    private void BuildWingtipIonRibbons()
    {
        wingRibbons = new TrailRenderer[WingtipPositions.Length];
        for (int i = 0; i < WingtipPositions.Length; i++)
        {
            GameObject rObj = new GameObject("WingIonRibbon_" + i);
            rObj.transform.SetParent(vfxRoot, false);
            rObj.transform.localPosition = WingtipPositions[i];

            TrailRenderer tr = rObj.AddComponent<TrailRenderer>();
            tr.time = 0.72f;
            tr.minVertexDistance = 0.18f;
            tr.startWidth = 0.85f;
            tr.endWidth = 0.0f;
            tr.emitting = false;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.sharedMaterial = SpaceshipVFXTextures.AdditiveLaserBeamMat;

            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.22f, 0.96f, 1.0f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.25f, 0.78f), 0.52f),
                    new GradientColorKey(new Color(0.62f, 0.18f, 1.0f), 1f)
                },
                new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            tr.colorGradient = g;
            wingRibbons[i] = tr;
        }
    }

    private void BuildWarpSpeedLinesTunnel()
    {
        GameObject tObj = new GameObject("PS_WarpSpeedLines");
        tObj.transform.SetParent(vfxRoot, false);
        tObj.transform.localPosition = new Vector3(0f, 0.5f, 36f);
        tObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Shoot straight past the hull & camera

        warpTunnelPS = tObj.AddComponent<ParticleSystem>();
        warpTunnelPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = warpTunnelPS.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = 0.58f;
        main.startSpeed = 135f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.68f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.40f, 0.98f, 1.0f, 0.95f),
            new Color(1.0f, 0.32f, 0.84f, 0.92f)
        );
        main.maxParticles = 280;

        var em = warpTunnelPS.emission;
        em.rateOverTime = 240f;
        em.enabled = false;

        var shape = warpTunnelPS.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Donut;
        shape.radius = 12f;
        shape.donutRadius = 4f;

        var col = warpTunnelPS.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.35f, 0.96f, 1f), 0f),
                new GradientColorKey(Color.white, 0.5f),
                new GradientColorKey(new Color(1.0f, 0.28f, 0.82f), 1f)
            },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.2f), new GradientAlphaKey(0.95f, 0.8f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;

        var rend = warpTunnelPS.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 7.5f;
        rend.velocityScale = 0.08f;
        rend.sharedMaterial = SpaceshipVFXTextures.AdditiveStreakMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }
}

