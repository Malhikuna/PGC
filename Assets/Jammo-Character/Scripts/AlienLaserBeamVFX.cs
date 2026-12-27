using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hybrid alien laser shot VFX for the 1st-person Alien Plasma Carbine:
/// 1. Instant visible dual-LineRenderer laser beam flash (full width on frame 0)
/// 2. Flying 3D luminous laser tracer projectile with trail (cyan core + hot neon pink aura)
/// 3. Universal surface impact response: starburst flare, shockwave ring, ricocheting sparks,
///    dynamic flash light, glowing cooling scorch mark decal, and impact/ricochet SFX.
/// </summary>
public class AlienLaserBeamVFX : MonoBehaviour
{
    private const float BeamDuration = 0.22f;
    private const float CoreBaseWidth = 0.032f;
    private const float SheathBaseWidth = 0.13f;

    private static readonly Stack<AlienLaserBeamVFX> beamPool = new Stack<AlienLaserBeamVFX>(24);

    private LineRenderer coreLine;
    private LineRenderer sheathLine;
    private Transform muzzleTransform;
    private Vector3 fallbackStartPos;
    private Vector3 endPos;
    private float elapsed;
    private bool isActive;

    private Gradient coreGradient;
    private Gradient sheathGradient;
    private GradientAlphaKey[] coreAlphaKeys;
    private GradientAlphaKey[] sheathAlphaKeys;

    public static void SpawnBeam(
        Transform muzzleTransform,
        Vector3 fallbackStartPos,
        Vector3 endPoint,
        Vector3 hitNormal,
        bool hasHit)
    {
        AlienLaserBeamVFX beam = null;
        while (beamPool.Count > 0 && beam == null)
        {
            beam = beamPool.Pop();
        }

        if (beam == null)
        {
            GameObject obj = new GameObject("Pooled_AlienLaserBeam");
            beam = obj.AddComponent<AlienLaserBeamVFX>();
            beam.BuildVisuals();
        }

        Vector3 startPos = (muzzleTransform != null && muzzleTransform.gameObject.activeInHierarchy)
            ? muzzleTransform.position
            : fallbackStartPos;

        beam.muzzleTransform = muzzleTransform;
        beam.fallbackStartPos = startPos;
        beam.endPos = endPoint;
        beam.elapsed = 0f;
        beam.isActive = true;
        beam.gameObject.SetActive(true);
        beam.UpdateBeamVisuals(0f);

        // Simultaneously launch flying 3D laser tracer projectile for unmistakable visual clarity
        AlienLaserTracerBolt.Spawn(startPos, endPoint);

        if (hasHit)
        {
            Vector3 safeNormal = hitNormal.sqrMagnitude > 0.0001f
                ? hitNormal.normalized
                : -(endPoint - startPos).normalized;
            SpawnImpactBurst(endPoint, safeNormal);
            AlienLaserScorchMark.Spawn(endPoint, safeNormal);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAlienLaserImpact(endPoint);
            }
        }
    }

    private void BuildVisuals()
    {
        Material beamMat = SpaceshipVFXTextures.AdditiveLaserBeamMat;

        GameObject coreObj = new GameObject("Beam_Core");
        coreObj.transform.SetParent(transform, false);
        coreLine = CreateLineRenderer(coreObj, beamMat, CoreBaseWidth);

        GameObject sheathObj = new GameObject("Beam_Sheath");
        sheathObj.transform.SetParent(transform, false);
        sheathLine = CreateLineRenderer(sheathObj, beamMat, SheathBaseWidth);

        coreGradient = new Gradient();
        coreAlphaKeys = new GradientAlphaKey[]
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(1f, 0.8f),
            new GradientAlphaKey(0.92f, 1f)
        };
        coreGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.68f, 0.99f, 1.0f), 0.35f),
                new GradientColorKey(new Color(1.0f, 0.82f, 0.96f), 1f)
            },
            coreAlphaKeys
        );

        sheathGradient = new Gradient();
        sheathAlphaKeys = new GradientAlphaKey[]
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(0.92f, 0.55f),
            new GradientAlphaKey(0.80f, 1f)
        };
        sheathGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.18f, 0.96f, 1.0f), 0f),
                new GradientColorKey(new Color(0.62f, 0.52f, 1.0f), 0.45f),
                new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 1f)
            },
            sheathAlphaKeys
        );

        coreLine.colorGradient = coreGradient;
        sheathLine.colorGradient = sheathGradient;
    }

    private static LineRenderer CreateLineRenderer(GameObject obj, Material mat, float width)
    {
        LineRenderer lr = obj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 2;
        lr.alignment = LineAlignment.View;
        lr.textureMode = LineTextureMode.Stretch;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.sharedMaterial = mat;
        return lr;
    }

    private void LateUpdate()
    {
        if (!isActive) return;

        elapsed += Time.deltaTime;
        if (elapsed >= BeamDuration)
        {
            ReturnToPool();
            return;
        }

        UpdateBeamVisuals(elapsed / BeamDuration);
    }

    private void UpdateBeamVisuals(float t)
    {
        Vector3 startPos = (muzzleTransform != null && muzzleTransform.gameObject.activeInHierarchy)
            ? muzzleTransform.position
            : fallbackStartPos;

        // Start at 100% full width on Frame 0 so the laser beam pops unmistakably
        float clampedT = Mathf.Clamp01(t);
        float shimmer = 1f + 0.14f * Mathf.Sin(elapsed * 210f);
        float envelope = Mathf.Pow(1f - clampedT, 1.45f) * shimmer;
        float alpha = Mathf.Pow(1f - clampedT, 1.15f);

        if (coreLine != null)
        {
            coreLine.SetPosition(0, startPos);
            coreLine.SetPosition(1, endPos);
            coreLine.startWidth = CoreBaseWidth * envelope;
            coreLine.endWidth = CoreBaseWidth * 0.80f * envelope;

            coreAlphaKeys[0].alpha = alpha;
            coreAlphaKeys[1].alpha = alpha;
            coreAlphaKeys[2].alpha = alpha * 0.90f;
            coreGradient.SetKeys(coreGradient.colorKeys, coreAlphaKeys);
            coreLine.colorGradient = coreGradient;
        }

        if (sheathLine != null)
        {
            sheathLine.SetPosition(0, startPos);
            sheathLine.SetPosition(1, endPos);
            sheathLine.startWidth = SheathBaseWidth * envelope;
            sheathLine.endWidth = SheathBaseWidth * 0.82f * envelope;

            sheathAlphaKeys[0].alpha = alpha;
            sheathAlphaKeys[1].alpha = alpha * 0.92f;
            sheathAlphaKeys[2].alpha = alpha * 0.80f;
            sheathGradient.SetKeys(sheathGradient.colorKeys, sheathAlphaKeys);
            sheathLine.colorGradient = sheathGradient;
        }
    }

    private void ReturnToPool()
    {
        isActive = false;
        muzzleTransform = null;
        gameObject.SetActive(false);
        beamPool.Push(this);
    }

    private static void SpawnImpactBurst(Vector3 point, Vector3 normal)
    {
        GameObject impactObj = new GameObject("AlienLaserImpactVFX");
        impactObj.transform.position = point + normal * 0.025f;
        impactObj.transform.rotation = Quaternion.LookRotation(normal);

        // 1. Bright Starburst flare
        ParticleSystem flare = CreateOneShotPS(impactObj.transform, "PS_ImpactFlare", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
        var fMain = flare.main;
        fMain.startLifetime = 0.15f;
        fMain.startSpeed = 0f;
        fMain.startSize = new ParticleSystem.MinMaxCurve(0.65f, 0.95f);
        fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fMain.maxParticles = 4;
        flare.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 2) });
        var fSol = flare.sizeOverLifetime;
        fSol.enabled = true;
        fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
        var fCol = flare.colorOverLifetime;
        fCol.enabled = true;
        Gradient fGrad = new Gradient();
        fGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(0.85f, 1.0f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.78f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        fCol.color = fGrad;
        flare.Play();

        // 2. Expanding shockwave ring
        ParticleSystem ring = CreateOneShotPS(impactObj.transform, "PS_ImpactRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
        var rMain = ring.main;
        rMain.startLifetime = 0.22f;
        rMain.startSpeed = 0f;
        rMain.startSize = 0.85f;
        rMain.maxParticles = 2;
        ring.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
        var rSol = ring.sizeOverLifetime;
        rSol.enabled = true;
        rSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.14f, 1f, 1f));
        var rCol = ring.colorOverLifetime;
        rCol.enabled = true;
        Gradient rGrad = new Gradient();
        rGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(0.28f, 0.96f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.26f, 0.78f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        rCol.color = rGrad;
        ring.Play();

        // 3. 14 ricocheting directional sparks
        ParticleSystem sparks = CreateOneShotPS(impactObj.transform, "PS_ImpactSparks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch);
        var sRend = sparks.GetComponent<ParticleSystemRenderer>();
        sRend.lengthScale = 3.8f;
        sRend.velocityScale = 0.055f;
        var sMain = sparks.main;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 15f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        sMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.98f, 1.0f, 1f),
            new Color(1.0f, 0.30f, 0.80f, 1f)
        );
        sMain.maxParticles = 20;
        var sShape = sparks.shape;
        sShape.enabled = true;
        sShape.shapeType = ParticleSystemShapeType.Cone;
        sShape.angle = 50f;
        sShape.radius = 0.05f;
        sparks.emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 14) });
        var sCol = sparks.colorOverLifetime;
        sCol.enabled = true;
        Gradient sGrad = new Gradient();
        sGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.78f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        sCol.color = sGrad;
        sparks.Play();

        // 4. Dynamic impact flash light
        AlienLaserImpactLight lightComp = impactObj.AddComponent<AlienLaserImpactLight>();
        lightComp.Init(new Color(0.85f, 0.45f, 1.0f), 7f, 5.5f, 0.14f);

        Destroy(impactObj, 0.42f);
    }

    private static ParticleSystem CreateOneShotPS(Transform parent, string name, Material mat, ParticleSystemRenderMode mode)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.40f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission;
        em.rateOverTime = 0f;

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = mode;
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return ps;
    }
}

/// <summary>
/// Brief decaying point-light flash spawned at the laser impact point.
/// </summary>
public class AlienLaserImpactLight : MonoBehaviour
{
    private Light ptLight;
    private float startIntensity;
    private float duration;
    private float elapsed;

    public void Init(Color color, float intensity, float range, float lifetime)
    {
        ptLight = gameObject.AddComponent<Light>();
        ptLight.type = LightType.Point;
        ptLight.color = color;
        ptLight.intensity = intensity;
        ptLight.range = range;
        ptLight.shadows = LightShadows.None;
        startIntensity = intensity;
        duration = Mathf.Max(0.02f, lifetime);
        elapsed = 0f;
    }

    private void Update()
    {
        if (ptLight == null) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        ptLight.intensity = startIntensity * (1f - t) * (1f - t);
    }
}

/// <summary>
/// Pooled flying 3D laser tracer projectile paired with the instant hitscan laser flash.
/// Always clearly visible flying from muzzle to hit point even at close range.
/// </summary>
public class AlienLaserTracerBolt : MonoBehaviour
{
    private const float TracerSpeed = 95f;
    private const float MinFlightTime = 0.055f;

    private static readonly Stack<AlienLaserTracerBolt> pool = new Stack<AlienLaserTracerBolt>(24);
    private static Mesh cachedSphereMesh;
    private static Material sharedCoreMat;
    private static Material sharedAuraMat;

    private TrailRenderer trail;
    private Vector3 startPos;
    private Vector3 endPos;
    private float duration;
    private float elapsed;
    private bool isActive;

    public static void Spawn(Vector3 start, Vector3 end)
    {
        EnsureSharedAssets();

        AlienLaserTracerBolt bolt = null;
        while (pool.Count > 0 && bolt == null)
        {
            bolt = pool.Pop();
        }

        if (bolt == null)
        {
            GameObject obj = new GameObject("Pooled_AlienLaserTracer");
            bolt = obj.AddComponent<AlienLaserTracerBolt>();
            bolt.BuildVisuals();
        }

        Vector3 dir = end - start;
        float dist = dir.magnitude;
        bolt.startPos = start;
        bolt.endPos = end;
        bolt.duration = Mathf.Max(MinFlightTime, dist / TracerSpeed);
        bolt.elapsed = 0f;
        bolt.isActive = true;

        bolt.transform.position = start;
        if (dir.sqrMagnitude > 0.0001f)
        {
            bolt.transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        bolt.gameObject.SetActive(true);
        if (bolt.trail != null)
        {
            bolt.trail.Clear();
            bolt.trail.emitting = true;
        }
    }

    private static void EnsureSharedAssets()
    {
        if (cachedSphereMesh == null)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            MeshFilter mf = temp.GetComponent<MeshFilter>();
            if (mf != null) cachedSphereMesh = mf.sharedMesh;
            if (Application.isPlaying) Destroy(temp);
            else DestroyImmediate(temp);
        }

        if (sharedCoreMat == null)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Color");
            sharedCoreMat = new Material(unlit);
            Color c = new Color(0.82f, 1.0f, 1.0f, 1f);
            sharedCoreMat.color = c;
            if (sharedCoreMat.HasProperty("_BaseColor")) sharedCoreMat.SetColor("_BaseColor", c);
        }

        if (sharedAuraMat == null)
        {
            Shader addShader = Shader.Find("SpaceDorr/AdditiveParticle");
            if (addShader != null)
            {
                sharedAuraMat = new Material(addShader);
                sharedAuraMat.SetTexture("_MainTex", Texture2D.whiteTexture);
                sharedAuraMat.color = new Color(1.0f, 0.24f, 0.78f, 0.95f);
                sharedAuraMat.SetFloat("_Intensity", 2.0f);
                sharedAuraMat.SetFloat("_EdgeFade", 0.0f);
                sharedAuraMat.renderQueue = 3002;
            }
            else
            {
                sharedAuraMat = sharedCoreMat;
            }
        }
    }

    private void BuildVisuals()
    {
        GameObject core = new GameObject("Tracer_Core");
        core.transform.SetParent(transform, false);
        core.transform.localScale = new Vector3(0.045f, 0.045f, 1.25f);
        core.AddComponent<MeshFilter>().sharedMesh = cachedSphereMesh;
        MeshRenderer coreMr = core.AddComponent<MeshRenderer>();
        coreMr.sharedMaterial = sharedCoreMat;
        coreMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        coreMr.receiveShadows = false;

        GameObject aura = new GameObject("Tracer_Aura");
        aura.transform.SetParent(transform, false);
        aura.transform.localScale = new Vector3(0.11f, 0.11f, 1.65f);
        aura.AddComponent<MeshFilter>().sharedMesh = cachedSphereMesh;
        MeshRenderer auraMr = aura.AddComponent<MeshRenderer>();
        auraMr.sharedMaterial = sharedAuraMat;
        auraMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        auraMr.receiveShadows = false;

        GameObject trailObj = new GameObject("Tracer_Trail");
        trailObj.transform.SetParent(transform, false);
        trail = trailObj.AddComponent<TrailRenderer>();
        trail.time = 0.08f;
        trail.minVertexDistance = 0.10f;
        trail.startWidth = 0.075f;
        trail.endWidth = 0f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.sharedMaterial = SpaceshipVFXTextures.AdditiveLaserBeamMat;

        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.28f, 0.98f, 1.0f), 0f),
                new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 1f)
            },
            new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = g;
    }

    private void Update()
    {
        if (!isActive) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position = Vector3.Lerp(startPos, endPos, t);

        if (t >= 1f)
        {
            isActive = false;
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
            gameObject.SetActive(false);
            pool.Push(this);
        }
    }
}

/// <summary>
/// Pooled surface-aligned glowing scorch mark decal (max 24 active decals; recycles oldest).
/// Dark charred crater fades out over 2.0..7.5s while hot pink ember rim cools over 0..1.8s.
/// </summary>
public class AlienLaserScorchMark : MonoBehaviour
{
    private const int MaxActiveDecals = 24;
    private const float EmberDuration = 1.8f;
    private const float CharHoldTime = 2.0f;
    private const float TotalDuration = 7.5f;

    private static readonly Queue<AlienLaserScorchMark> activeQueue = new Queue<AlienLaserScorchMark>(MaxActiveDecals);
    private static readonly Stack<AlienLaserScorchMark> freePool = new Stack<AlienLaserScorchMark>(MaxActiveDecals);
    private static Mesh cachedQuadMesh;

    private Renderer charRend;
    private Renderer emberRend;
    private MaterialPropertyBlock charBlock;
    private MaterialPropertyBlock emberBlock;
    private float elapsed;
    private bool isActive;

    public static void Spawn(Vector3 point, Vector3 normal)
    {
        EnsureQuadMesh();

        AlienLaserScorchMark decal = null;
        while (freePool.Count > 0 && decal == null)
        {
            decal = freePool.Pop();
        }

        if (decal == null && activeQueue.Count >= MaxActiveDecals)
        {
            decal = activeQueue.Dequeue();
        }

        if (decal == null)
        {
            GameObject obj = new GameObject("Pooled_LaserScorchMark");
            decal = obj.AddComponent<AlienLaserScorchMark>();
            decal.BuildVisuals();
        }

        float size = Random.Range(0.26f, 0.38f);
        decal.transform.position = point + normal * 0.012f;
        decal.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        decal.transform.localScale = Vector3.one * size;
        decal.elapsed = 0f;
        decal.isActive = true;
        decal.gameObject.SetActive(true);
        decal.ApplyColors(0f);

        activeQueue.Enqueue(decal);
    }

    private static void EnsureQuadMesh()
    {
        if (cachedQuadMesh != null) return;
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
        MeshFilter mf = temp.GetComponent<MeshFilter>();
        if (mf != null) cachedQuadMesh = mf.sharedMesh;
        if (Application.isPlaying) Destroy(temp);
        else DestroyImmediate(temp);
    }

    private void BuildVisuals()
    {
        charBlock = new MaterialPropertyBlock();
        emberBlock = new MaterialPropertyBlock();

        GameObject charObj = new GameObject("Scorch_Char");
        charObj.transform.SetParent(transform, false);
        charObj.AddComponent<MeshFilter>().sharedMesh = cachedQuadMesh;
        charRend = charObj.AddComponent<MeshRenderer>();
        charRend.sharedMaterial = SpaceshipVFXTextures.AlphaScorchMat;
        charRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        charRend.receiveShadows = false;

        GameObject emberObj = new GameObject("Scorch_Ember");
        emberObj.transform.SetParent(transform, false);
        emberObj.transform.localPosition = new Vector3(0f, 0f, -0.01f); // Slightly in front along +normal
        emberObj.AddComponent<MeshFilter>().sharedMesh = cachedQuadMesh;
        emberRend = emberObj.AddComponent<MeshRenderer>();
        emberRend.sharedMaterial = SpaceshipVFXTextures.AdditiveScorchEmberMat;
        emberRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        emberRend.receiveShadows = false;
    }

    private void Update()
    {
        if (!isActive) return;

        elapsed += Time.deltaTime;
        if (elapsed >= TotalDuration)
        {
            isActive = false;
            gameObject.SetActive(false);
            freePool.Push(this);
            return;
        }

        ApplyColors(elapsed);
    }

    private void ApplyColors(float t)
    {
        if (charRend != null)
        {
            float charAlpha = t <= CharHoldTime ? 1f : 1f - Mathf.Clamp01((t - CharHoldTime) / (TotalDuration - CharHoldTime));
            charBlock.SetColor("_Color", new Color(1f, 1f, 1f, charAlpha));
            charRend.SetPropertyBlock(charBlock);
        }

        if (emberRend != null)
        {
            float emberT = Mathf.Clamp01(t / EmberDuration);
            float emberAlpha = (1f - emberT) * (1f - emberT);
            Color emberCol = Color.Lerp(new Color(1.0f, 0.35f, 0.85f, emberAlpha), new Color(0.55f, 0.12f, 0.45f, 0f), emberT);
            emberBlock.SetColor("_Color", emberCol);
            emberRend.SetPropertyBlock(emberBlock);
            emberRend.enabled = emberAlpha > 0.01f;
        }
    }
}

/// <summary>
/// Persistent zero-allocation muzzle flash VFX attached to the 1st-person weapon's muzzle Transform.
/// </summary>
public class AlienMuzzleFlashVFX : MonoBehaviour
{
    private ParticleSystem flarePS;
    private ParticleSystem ringPS;
    private ParticleSystem sparksPS;
    private bool initialized;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        // 1. Starburst muzzle flare (Local space so it tracks the barrel)
        flarePS = CreatePS("PS_MuzzleFlare", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard, ParticleSystemSimulationSpace.Local);
        var fMain = flarePS.main;
        fMain.startLifetime = 0.085f;
        fMain.startSpeed = 0f;
        fMain.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.40f);
        fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.75f, 1.0f, 1.0f, 1f),
            new Color(1.0f, 0.45f, 0.88f, 1f)
        );
        fMain.maxParticles = 6;
        var fSol = flarePS.sizeOverLifetime;
        fSol.enabled = true;
        fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0f)));
        var fCol = flarePS.colorOverLifetime;
        fCol.enabled = true;
        Gradient fGrad = new Gradient();
        fGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.28f, 0.82f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        fCol.color = fGrad;

        // 2. Expanding muzzle shock ring (Local space)
        ringPS = CreatePS("PS_MuzzleRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard, ParticleSystemSimulationSpace.Local);
        var rMain = ringPS.main;
        rMain.startLifetime = 0.11f;
        rMain.startSpeed = 0f;
        rMain.startSize = 0.34f;
        rMain.maxParticles = 4;
        var rSol = ringPS.sizeOverLifetime;
        rSol.enabled = true;
        rSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1.0f));
        var rCol = ringPS.colorOverLifetime;
        rCol.enabled = true;
        Gradient rGrad = new Gradient();
        rGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(0.28f, 0.98f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.80f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        rCol.color = rGrad;

        // 3. Forward directional sparks (World space)
        sparksPS = CreatePS("PS_MuzzleSparks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch, ParticleSystemSimulationSpace.World);
        var sRend = sparksPS.GetComponent<ParticleSystemRenderer>();
        sRend.lengthScale = 3.2f;
        sRend.velocityScale = 0.05f;
        var sMain = sparksPS.main;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
        sMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.98f, 1.0f, 1f),
            new Color(1.0f, 0.34f, 0.82f, 1f)
        );
        sMain.maxParticles = 32;
        var sShape = sparksPS.shape;
        sShape.enabled = true;
        sShape.shapeType = ParticleSystemShapeType.Cone;
        sShape.angle = 20f;
        sShape.radius = 0.02f;
        var sCol = sparksPS.colorOverLifetime;
        sCol.enabled = true;
        sCol.color = rGrad;
    }

    public void TriggerFlash()
    {
        EnsureInitialized();
        if (flarePS != null) flarePS.Emit(2);
        if (ringPS != null) ringPS.Emit(1);
        if (sparksPS != null) sparksPS.Emit(10);
    }

    private ParticleSystem CreatePS(string name, Material mat, ParticleSystemRenderMode mode, ParticleSystemSimulationSpace space)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.25f;
        main.simulationSpace = space;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission;
        em.rateOverTime = 0f;

        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = mode;
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return ps;
    }
}
