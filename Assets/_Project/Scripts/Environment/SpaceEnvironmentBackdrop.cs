using SpaceDorr.Spaceship;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpaceDorr.Core;
using UnityEngine.Serialization;

namespace SpaceDorr.Environment
{
    /// <summary>
    /// AAA No Man's Sky-Style Multi-Layer Space Backdrop Controller for Space Dorr!:
    /// 1. Distant Ringed Gas Giant + Companion Moon (sky-locked to camera with synchronized sun direction)
    /// 2. Subtle Space Dust velocity particles active ONLY while piloting outside the station
    /// 3. Tasteful URP Global Volume (ACES Tonemapping + HDR Bloom threshold 1.15 -> zero station wall glare!)
    /// 4. Harmonized Trilight Cosmic Ambient lighting
    /// </summary>
    public class SpaceEnvironmentBackdrop : MonoBehaviour
    {
        public static SpaceEnvironmentBackdrop Instance { get; private set; }

        [Header("Synchronized Solar Direction (Matches Skybox & Asteroid)")]
        [FormerlySerializedAs("synchronizedSunDirection")]
        [SerializeField] private Vector3 m_synchronizedSunDirection = new Vector3(0.55f, 0.72f, -0.42f);

        [Header("Distant Hero Planets (Sky-Locked)")]
        [FormerlySerializedAs("enableDistantPlanets")]
        [SerializeField] private bool m_enableDistantPlanets = true;
        [FormerlySerializedAs("mainPlanetDirection")]
        [SerializeField] private Vector3 m_mainPlanetDirection = new Vector3(-0.62f, 0.24f, 0.74f);
        [FormerlySerializedAs("mainPlanetDistance")]
        [SerializeField] private float m_mainPlanetDistance = 2600f;
        [FormerlySerializedAs("mainPlanetRadius")]
        [SerializeField] private float m_mainPlanetRadius = 410f;

        [Header("Space Dust Particles (Pilot Mode Only)")]
        [FormerlySerializedAs("enableSpaceDust")]
        [SerializeField] private bool m_enableSpaceDust = true;

        [Header("URP Post-Processing (ACES + Safe HDR Bloom)")]
        [FormerlySerializedAs("enablePostProcessing")]
        [SerializeField] private bool m_enablePostProcessing = true;
        [Tooltip("Threshold > 1.0 ensures normal station interior walls NEVER bloom or glare.")]
        [FormerlySerializedAs("bloomThreshold")]
        [SerializeField] private float m_bloomThreshold = 1.18f;
        [FormerlySerializedAs("bloomIntensity")]
        [SerializeField] private float m_bloomIntensity = 0.34f;
        [FormerlySerializedAs("bloomScatter")]
        [SerializeField] private float m_bloomScatter = 0.65f;

        public Vector3 synchronizedSunDirection { get => m_synchronizedSunDirection; set => m_synchronizedSunDirection = value; }
        public bool enableDistantPlanets { get => m_enableDistantPlanets; set => m_enableDistantPlanets = value; }
        public Vector3 mainPlanetDirection { get => m_mainPlanetDirection; set => m_mainPlanetDirection = value; }
        public float mainPlanetDistance { get => m_mainPlanetDistance; set => m_mainPlanetDistance = value; }
        public float mainPlanetRadius { get => m_mainPlanetRadius; set => m_mainPlanetRadius = value; }
        public bool enableSpaceDust { get => m_enableSpaceDust; set => m_enableSpaceDust = value; }
        public bool enablePostProcessing { get => m_enablePostProcessing; set => m_enablePostProcessing = value; }
        public float bloomThreshold { get => m_bloomThreshold; set => m_bloomThreshold = value; }
        public float bloomIntensity { get => m_bloomIntensity; set => m_bloomIntensity = value; }
        public float bloomScatter { get => m_bloomScatter; set => m_bloomScatter = value; }


        private Transform skyRoot;
        private Transform mainPlanetTransform;
        private Transform moonTransform;
        private ParticleSystem spaceDustPS;
        private Volume globalVolume;

        public static SpaceEnvironmentBackdrop EnsureInScene()
        {
            if (Instance != null) return Instance;

            SpaceEnvironmentBackdrop existing = FindAnyObjectByType<SpaceEnvironmentBackdrop>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("SpaceEnvironment_Backdrop");
            return go.AddComponent<SpaceEnvironmentBackdrop>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            ConfigureCameraAndAmbient();
            if (enableDistantPlanets) BuildDistantPlanets();
            if (enableSpaceDust) BuildSpaceDustParticles();
            if (enablePostProcessing) EnsureSafePostProcessVolume();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            // Sky-lock distant planets to the camera so they stay majestically on the horizon like No Man's Sky
            if (skyRoot != null)
            {
                skyRoot.position = cam.transform.position;
            }

            // Slow majestic planet rotation
            if (mainPlanetTransform != null)
            {
                mainPlanetTransform.Rotate(Vector3.up, 0.22f * Time.deltaTime, Space.Self);
            }

            // Space dust particles follow the spaceship ONLY when piloting outside the station
            if (spaceDustPS != null)
            {
                bool piloting = SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting;
                if (piloting)
                {
                    if (!spaceDustPS.isPlaying) spaceDustPS.Play();
                    SpaceshipController ship = SpaceshipController.Instance;
                    spaceDustPS.transform.position = ship.transform.position + ship.transform.forward * 28f;
                }
                else
                {
                    if (spaceDustPS.isPlaying) spaceDustPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void ConfigureCameraAndAmbient()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                if (cam.farClipPlane < 5000f)
                {
                    cam.farClipPlane = 5500f;
                }

                UniversalAdditionalCameraData urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam != null)
                {
                    urpCam.renderPostProcessing = true;
                }
            }

            // Harmonized dark cosmic ambient so ship hulls & asteroid craters pick up subtle blue-violet nebula bounce
            // without brightening the space station interior
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.17f, 0.30f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.09f, 0.17f, 1.0f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.04f, 0.08f, 1.0f);
        }

        private void BuildDistantPlanets()
        {
            if (skyRoot != null) return;

            GameObject rootObj = new GameObject("Distant_SkyLandmarks");
            rootObj.transform.SetParent(transform, false);
            skyRoot = rootObj.transform;

            Shader planetShader = Shader.Find("SpaceDorr/DistantPlanetSurface");
            if (planetShader == null) planetShader = Shader.Find("Universal Render Pipeline/Unlit");

            // 1. Hero Ringed Gas Giant (No Man's Sky style)
            GameObject planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            planet.name = "Distant_RingedPlanet";
            planet.transform.SetParent(skyRoot, false);
            Collider pCol = planet.GetComponent<Collider>();
            if (pCol != null) Destroy(pCol);

            Vector3 dir = mainPlanetDirection.normalized;
            planet.transform.localPosition = dir * mainPlanetDistance;
            planet.transform.localScale = Vector3.one * (mainPlanetRadius * 2f);
            planet.transform.localRotation = Quaternion.Euler(14f, 25f, -18f);
            mainPlanetTransform = planet.transform;

            MeshRenderer pRend = planet.GetComponent<MeshRenderer>();
            if (pRend != null && planetShader != null)
            {
                Material pMat = new Material(planetShader);
                pMat.SetColor("_BandColorA", new Color(0.16f, 0.25f, 0.58f, 1f));
                pMat.SetColor("_BandColorB", new Color(0.44f, 0.22f, 0.68f, 1f));
                pMat.SetColor("_BandColorC", new Color(0.84f, 0.62f, 0.80f, 1f));
                pMat.SetColor("_NightSkyBlend", new Color(0.022f, 0.032f, 0.095f, 1f));
                pMat.SetVector("_SunDirection", new Vector4(synchronizedSunDirection.x, synchronizedSunDirection.y, synchronizedSunDirection.z, 0f));
                pMat.SetColor("_AtmoRimColor", new Color(0.36f, 0.74f, 1.0f, 1f));
                pMat.SetFloat("_AtmoRimPower", 3.3f);
                pMat.SetFloat("_AtmoRimIntensity", 1.55f);
                pMat.SetFloat("_BandFrequency", 9.0f);
                pRend.sharedMaterial = pMat;
                pRend.shadowCastingMode = ShadowCastingMode.Off;
                pRend.receiveShadows = false;
            }

            // Planetary Ring Mesh attached to the Gas Giant
            BuildPlanetaryRing(planet.transform);

            // 2. Smaller Companion Moon tucked near the ringed giant for epic sense of scale
            GameObject moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "Distant_CompanionMoon";
            moon.transform.SetParent(skyRoot, false);
            Collider mCol = moon.GetComponent<Collider>();
            if (mCol != null) Destroy(mCol);

            Vector3 moonDir = (dir + new Vector3(0.28f, 0.14f, -0.06f)).normalized;
            moon.transform.localPosition = moonDir * (mainPlanetDistance * 0.92f);
            moon.transform.localScale = Vector3.one * (mainPlanetRadius * 0.42f);
            moonTransform = moon.transform;

            MeshRenderer mRend = moon.GetComponent<MeshRenderer>();
            if (mRend != null && planetShader != null)
            {
                Material mMat = new Material(planetShader);
                mMat.SetColor("_BandColorA", new Color(0.45f, 0.44f, 0.56f, 1f));
                mMat.SetColor("_BandColorB", new Color(0.62f, 0.56f, 0.72f, 1f));
                mMat.SetColor("_BandColorC", new Color(0.85f, 0.82f, 0.90f, 1f));
                mMat.SetColor("_NightSkyBlend", new Color(0.020f, 0.028f, 0.085f, 1f));
                mMat.SetVector("_SunDirection", new Vector4(synchronizedSunDirection.x, synchronizedSunDirection.y, synchronizedSunDirection.z, 0f));
                mMat.SetColor("_AtmoRimColor", new Color(0.66f, 0.52f, 1.0f, 1f));
                mMat.SetFloat("_AtmoRimPower", 3.8f);
                mMat.SetFloat("_AtmoRimIntensity", 0.95f);
                mMat.SetFloat("_BandFrequency", 4.5f);
                mRend.sharedMaterial = mMat;
                mRend.shadowCastingMode = ShadowCastingMode.Off;
                mRend.receiveShadows = false;
            }
        }

        private void BuildPlanetaryRing(Transform planetParent)
        {
            GameObject ringObj = new GameObject("Planet_Ring");
            ringObj.transform.SetParent(planetParent, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localRotation = Quaternion.Euler(12f, 0f, -14f);
            ringObj.transform.localScale = Vector3.one;

            MeshFilter mf = ringObj.AddComponent<MeshFilter>();
            MeshRenderer mr = ringObj.AddComponent<MeshRenderer>();
            mf.sharedMesh = CreateRingDiscMesh(0.72f, 1.28f, 72);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null)
            {
                Material ringMat = new Material(unlit);
                // Configure clean transparent alpha blending in URP Unlit
                ringMat.SetFloat("_Surface", 1f); // Transparent
                ringMat.SetFloat("_Blend", 0f);   // Alpha
                ringMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                ringMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                ringMat.SetInt("_ZWrite", 0);
                ringMat.SetInt("_Cull", (int)CullMode.Off);
                ringMat.renderQueue = (int)RenderQueue.Transparent;
                ringMat.SetColor("_BaseColor", new Color(0.68f, 0.74f, 0.96f, 0.24f));
                ringMat.color = new Color(0.68f, 0.74f, 0.96f, 0.24f);

                mr.sharedMaterial = ringMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static Mesh CreateRingDiscMesh(float innerRadius, float outerRadius, int segments)
        {
            Mesh mesh = new Mesh { name = "PlanetaryRingMesh" };
            Vector3[] verts = new Vector3[segments * 2];
            Vector2[] uvs = new Vector2[segments * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)segments;
                float ang = t * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i * 2] = new Vector3(c * innerRadius, 0f, s * innerRadius);
                verts[i * 2 + 1] = new Vector3(c * outerRadius, 0f, s * outerRadius);
                uvs[i * 2] = new Vector2(0f, t);
                uvs[i * 2 + 1] = new Vector2(1f, t);

                int next = (i + 1) % segments;
                int ti = i * 6;
                tris[ti] = i * 2;
                tris[ti + 1] = next * 2;
                tris[ti + 2] = i * 2 + 1;

                tris[ti + 3] = next * 2;
                tris[ti + 4] = next * 2 + 1;
                tris[ti + 5] = i * 2 + 1;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildSpaceDustParticles()
        {
            GameObject dustObj = new GameObject("SpaceDust_Particles");
            dustObj.transform.SetParent(transform, false);

            spaceDustPS = dustObj.AddComponent<ParticleSystem>();
            var main = spaceDustPS.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 2.6f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.86f, 1.0f, 0.42f),
                new Color(0.82f, 0.72f, 1.0f, 0.34f)
            );

            var emission = spaceDustPS.emission;
            emission.rateOverTime = 45f;

            var shape = spaceDustPS.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 48f;

            var colLife = spaceDustPS.colorOverLifetime;
            colLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;

            ParticleSystemRenderer psr = dustObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (particleShader != null)
                {
                    Material dustMat = new Material(particleShader);
                    dustMat.SetFloat("_Surface", 1f);
                    dustMat.SetColor("_BaseColor", new Color(0.85f, 0.90f, 1.0f, 0.55f));
                    psr.sharedMaterial = dustMat;
                }
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private void EnsureSafePostProcessVolume()
        {
            Volume existingVol = FindAnyObjectByType<Volume>();
            if (existingVol != null && existingVol.isGlobal)
            {
                globalVolume = existingVol;
                return;
            }

            GameObject volObj = new GameObject("SpaceDorr_GlobalPostProcess");
            volObj.transform.SetParent(transform, false);

            globalVolume = volObj.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 5f;

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            // 1. Filmic ACES Tonemapping for rich AAA space contrast
            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            // 2. High-Threshold HDR Bloom (threshold > 1.15 -> ONLY stars, lasers, thrusters & glowing glass bloom!)
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = bloomThreshold;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = bloomIntensity;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = bloomScatter;

            globalVolume.profile = profile;
        }
    }
}
