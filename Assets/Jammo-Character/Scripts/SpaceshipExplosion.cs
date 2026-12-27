using System.Collections;
using UnityEngine;

/// <summary>
/// Anime 3-tone cel-shaded 3D sphere-cluster explosion VFX inspired by @ducvu_fx:
/// 1. PS_AnimeCloudCluster - Overlapping depth-buffered 3D spheres with 3-tone Violet -> Neon Pink -> White-Pink core + bubble cutout dissolve
/// 2. PS_AnimeCorePuffs    - Tighter inner 3D cluster guaranteeing the blazing white-pink core
/// 3. PS_AmbientPinkGlow   - Soft radial purple/magenta bloom aura behind the cluster
/// 4. PS_AnimeDotSparks    - Crisp floating glowing pink/lavender micro-dots + delicate slivers
/// </summary>
public class SpaceshipExplosion : MonoBehaviour
{
    private float elapsed;
    private float totalDuration = 1.65f;
    private float scaleMultiplier = 1.0f;
    private Light explosionLight;
    private Material instanceToonMat;

    private static float lastHitStopRealtime = -10f;
    private static bool hitStopActive = false;

    /// <summary>
    /// Spawns a complete real ParticleSystem explosion at the given world position.
    /// </summary>
    public static SpaceshipExplosion Spawn(Vector3 position, float scale = 1.0f, bool playKillConfirm = false)
    {
        GameObject root = new GameObject("Spaceship_ExplosionFX");
        root.transform.position = position;

        SpaceshipExplosion fx = root.AddComponent<SpaceshipExplosion>();
        fx.scaleMultiplier = Mathf.Max(0.25f, scale);
        fx.BuildParticleExplosion();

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
                float atten = Mathf.Clamp01(1f - (dist / 170f));
                if (atten > 0.01f)
                {
                    tpCam.TriggerExplosionShake(atten * 1.65f * scale);
                }
            }
        }

        if (playKillConfirm && Time.timeScale >= 0.95f && (Time.unscaledTime - lastHitStopRealtime) > 0.25f && !hitStopActive)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StartCoroutine(MicroHitStopRoutine(0.042f));
            }
        }

        return fx;
    }

    private static IEnumerator MicroHitStopRoutine(float duration)
    {
        hitStopActive = true;
        lastHitStopRealtime = Time.unscaledTime;
        float prevScale = Time.timeScale;
        Time.timeScale = 0.08f;
        yield return new WaitForSecondsRealtime(duration);
        if (Time.timeScale > 0.01f && Time.timeScale < 0.2f)
        {
            Time.timeScale = prevScale;
        }
        hitStopActive = false;
    }

    private void OnDestroy()
    {
        if (instanceToonMat != null)
        {
            Destroy(instanceToonMat);
            instanceToonMat = null;
        }
    }

    private void BuildParticleExplosion()
    {
        instanceToonMat = new Material(SpaceshipVFXTextures.ToonDissolveFireMat);
        if (instanceToonMat.HasProperty("_ExplosionCenter"))
        {
            instanceToonMat.SetVector("_ExplosionCenter", transform.position);
        }
        if (instanceToonMat.HasProperty("_ClusterRadius"))
        {
            instanceToonMat.SetFloat("_ClusterRadius", 15f * scaleMultiplier);
        }

        CreateAnimeFlashAndShockwaveLayer();
        CreateAnimeCloudClusterLayer();
        CreateAnimeCorePuffsLayer();
        CreateAmbientGlowAuraLayer();
        CreateAnimeDotSparksLayer();

        explosionLight = gameObject.AddComponent<Light>();
        explosionLight.type = LightType.Point;
        explosionLight.color = new Color(1.0f, 0.82f, 1.0f);
        explosionLight.intensity = 95f * scaleMultiplier;
        explosionLight.range = 68f * scaleMultiplier;
        explosionLight.shadows = LightShadows.None;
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
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return ps;
    }

    private void CreateAnimeFlashAndShockwaveLayer()
    {
        // 1. Snappy Frame-0 white-pink detonation flash
        ParticleSystem psFlash = CreateBasePS("PS_AnimeDetonationFlash", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
        var fMain = psFlash.main;
        fMain.duration = 0.35f;
        fMain.startLifetime = 0.22f;
        fMain.startSpeed = 0f;
        fMain.startSize = 36f * scaleMultiplier;
        fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fMain.startColor = new Color(1.0f, 0.86f, 0.98f, 1f);
        fMain.maxParticles = 3;
        psFlash.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 2) });
        var fSol = psFlash.sizeOverLifetime;
        fSol.enabled = true;
        fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
        var fCol = psFlash.colorOverLifetime;
        fCol.enabled = true;
        Gradient fGrad = new Gradient();
        fGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.0f, 0.25f, 0.82f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        fCol.color = fGrad;
        psFlash.Play();

        // 2. Crisp fast expanding shockwave ring
        ParticleSystem psRing = CreateBasePS("PS_AnimeShockwaveRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
        var rMain = psRing.main;
        rMain.duration = 0.45f;
        rMain.startLifetime = 0.36f;
        rMain.startSpeed = 0f;
        rMain.startSize = 48f * scaleMultiplier;
        rMain.startColor = new Color(1.0f, 0.35f, 0.88f, 0.90f);
        rMain.maxParticles = 2;
        psRing.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
        var rSol = psRing.sizeOverLifetime;
        rSol.enabled = true;
        rSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.08f, 1f, 1.0f));
        var rCol = psRing.colorOverLifetime;
        rCol.enabled = true;
        Gradient rGrad = new Gradient();
        rGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1.0f, 0.82f, 0.98f), 0f), new GradientColorKey(new Color(0.95f, 0.20f, 0.82f), 0.55f), new GradientColorKey(new Color(0.55f, 0.10f, 0.85f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.90f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) }
        );
        rCol.color = rGrad;
        psRing.Play();
    }

    private void CreateAnimeCloudClusterLayer()
    {
        ParticleSystem ps = CreateBasePS("PS_AnimeCloudCluster", instanceToonMat, ParticleSystemRenderMode.Mesh);
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.mesh = SpaceshipVFXTextures.CachedSphereMesh;
        rend.alignment = ParticleSystemRenderSpace.Local;

        var main = ps.main;
        main.duration = 1.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.68f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(16f * scaleMultiplier, 42f * scaleMultiplier);
        main.startSize = new ParticleSystem.MinMaxCurve(3.6f * scaleMultiplier, 11.2f * scaleMultiplier);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.maxParticles = 36;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 2.2f * scaleMultiplier;

        ps.emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0.0f, 22),
            new ParticleSystem.Burst(0.08f, 8)
        });

        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.dampen = 0.35f;
        drag.drag = 3.6f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.15f, 5.5f, 5.5f),
            new Keyframe(0.18f, 1.0f),
            new Keyframe(1f, 1.18f)
        ));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(0.85f, 0.32f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        col.color = g;
        ps.Play();
    }

    private void CreateAnimeCorePuffsLayer()
    {
        ParticleSystem ps = CreateBasePS("PS_AnimeCorePuffs", instanceToonMat, ParticleSystemRenderMode.Mesh);
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.mesh = SpaceshipVFXTextures.CachedSphereMesh;
        rend.alignment = ParticleSystemRenderSpace.Local;

        var main = ps.main;
        main.duration = 0.8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f * scaleMultiplier, 7f * scaleMultiplier);
        main.startSize = new ParticleSystem.MinMaxCurve(4.2f * scaleMultiplier, 7.8f * scaleMultiplier);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.maxParticles = 12;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.6f * scaleMultiplier;

        ps.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 8) });

        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.dampen = 0.35f;
        drag.drag = 4.5f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.2f, 6.0f, 6.0f),
            new Keyframe(0.22f, 1.0f),
            new Keyframe(1f, 0.90f)
        ));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(0.88f, 0.28f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        col.color = g;
        ps.Play();
    }

    private void CreateAmbientGlowAuraLayer()
    {
        ParticleSystem ps = CreateBasePS("PS_AmbientPinkGlow", SpaceshipVFXTextures.AdditiveCloudMat, ParticleSystemRenderMode.Billboard);

        var main = ps.main;
        main.duration = 0.9f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(34f * scaleMultiplier, 46f * scaleMultiplier);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.88f, 0.20f, 1.0f, 0.34f);
        main.maxParticles = 4;

        ps.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 2) });

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.0f));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(1.0f, 0.55f, 0.98f), 0f),
                new GradientColorKey(new Color(0.75f, 0.14f, 0.95f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.34f, 0.0f),
                new GradientAlphaKey(0.24f, 0.35f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        col.color = g;
        ps.Play();
    }

    private void CreateAnimeDotSparksLayer()
    {
        // Crisp floating glowing pink/lavender micro-dots
        ParticleSystem psDots = CreateBasePS("PS_AnimeDotSparks", SpaceshipVFXTextures.AdditiveDotMat, ParticleSystemRenderMode.Billboard);

        var mainD = psDots.main;
        mainD.duration = 1.25f;
        mainD.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.18f);
        mainD.startSpeed = new ParticleSystem.MinMaxCurve(12f * scaleMultiplier, 34f * scaleMultiplier);
        mainD.startSize = new ParticleSystem.MinMaxCurve(0.45f * scaleMultiplier, 1.25f * scaleMultiplier);
        mainD.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.38f, 0.96f, 1f),
            new Color(1.0f, 0.84f, 1.0f, 1f)
        );
        mainD.maxParticles = 48;

        var shapeD = psDots.shape;
        shapeD.enabled = true;
        shapeD.shapeType = ParticleSystemShapeType.Sphere;
        shapeD.radius = 2.6f * scaleMultiplier;

        psDots.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 34) });

        var dragD = psDots.limitVelocityOverLifetime;
        dragD.enabled = true;
        dragD.drag = 2.6f;
        dragD.dampen = 0.28f;

        var solD = psDots.sizeOverLifetime;
        solD.enabled = true;
        solD.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.65f),
            new Keyframe(0.18f, 1.0f),
            new Keyframe(1f, 0.0f)
        ));

        var colD = psDots.colorOverLifetime;
        colD.enabled = true;
        Gradient gD = new Gradient();
        gD.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.26f, 0.98f), 0.6f), new GradientColorKey(new Color(0.55f, 0.10f, 0.85f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        colD.color = gD;
        psDots.Play();

        // High-velocity explosive plasma spikes breaking up the silhouette
        ParticleSystem psSlivers = CreateBasePS("PS_AnimeMicroStreaks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch);
        var rendS = psSlivers.GetComponent<ParticleSystemRenderer>();
        rendS.lengthScale = 6.5f;
        rendS.velocityScale = 0.085f;

        var mainS = psSlivers.main;
        mainS.duration = 0.75f;
        mainS.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
        mainS.startSpeed = new ParticleSystem.MinMaxCurve(40f * scaleMultiplier, 95f * scaleMultiplier);
        mainS.startSize = new ParticleSystem.MinMaxCurve(0.55f * scaleMultiplier, 1.25f * scaleMultiplier);
        mainS.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.32f, 0.92f, 1f),
            new Color(1.0f, 0.88f, 1.0f, 1f)
        );
        mainS.maxParticles = 32;

        var shapeS = psSlivers.shape;
        shapeS.enabled = true;
        shapeS.shapeType = ParticleSystemShapeType.Sphere;
        shapeS.radius = 1.4f * scaleMultiplier;

        psSlivers.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 26) });

        var dragS = psSlivers.limitVelocityOverLifetime;
        dragS.enabled = true;
        dragS.drag = 2.4f;
        dragS.dampen = 0.25f;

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
        float dt = (Time.timeScale < 0.5f && Time.timeScale > 0.01f) ? (Time.unscaledDeltaTime * 0.55f) : Time.deltaTime;
        elapsed += dt;

        if (elapsed >= totalDuration)
        {
            Destroy(gameObject);
            return;
        }

        if (explosionLight != null)
        {
            float lightT = Mathf.Clamp01(elapsed / 0.85f);
            float lightDecay = Mathf.Pow(1f - lightT, 2.4f);
            explosionLight.intensity = 95f * scaleMultiplier * lightDecay;
            explosionLight.color = Color.Lerp(new Color(1.0f, 0.82f, 1.0f), new Color(0.85f, 0.18f, 1.0f), lightT);
        }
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
                    toonDissolveFireMat.SetColor("_ShadowColor", new Color(0.29f, 0.04f, 0.50f, 1.0f));
                    toonDissolveFireMat.SetColor("_MidColor", new Color(1.15f, 0.16f, 1.25f, 1.0f));
                    toonDissolveFireMat.SetColor("_CoreColor", new Color(1.85f, 1.55f, 1.95f, 1.0f));
                    toonDissolveFireMat.SetColor("_RimColor", new Color(1.12f, 0.30f, 1.32f, 1.0f));
                    toonDissolveFireMat.SetFloat("_NoiseScale", 3.2f);
                    toonDissolveFireMat.SetFloat("_EdgeWidth", 0.12f);
                    toonDissolveFireMat.SetFloat("_WobbleAmp", 0.22f);
                }
                else
                {
                    return AlphaCloudMat;
                }
            }
            return toonDissolveFireMat;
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

