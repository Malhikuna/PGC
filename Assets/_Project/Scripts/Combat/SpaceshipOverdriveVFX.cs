using UnityEngine;
using UnityEngine.UI;
using SpaceDorr.Core;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Paket VFX untuk mode Afterburner Overdrive / NOS (R3 / tombol C) pada pesawat pemain (StarSparrow21):
    /// cincin sonik ganda, kerucut api thruster 3D, mega plume, pita ion ujung sayap,
    /// terowongan garis warp, dan overlay speedline radial di layar.
    /// </summary>
    public class SpaceshipOverdriveVFX : MonoBehaviour
    {
        private static readonly Vector3[] s_nozzlePositions = new Vector3[]
        {
            new Vector3(0f, 0.117f, -4.95f),
            new Vector3(0.36f, -0.486f, -4.90f),
            new Vector3(-0.36f, -0.486f, -4.90f)
        };

        private static readonly Vector3[] s_wingtipPositions = new Vector3[]
        {
            new Vector3(-5.2f, -0.15f, -1.8f),
            new Vector3(5.2f, -0.15f, -1.8f)
        };

        private static Mesh s_cachedConeMesh;
        private static Material s_sharedOuterConeMat;
        private static Material s_sharedInnerConeMat;

        private Transform m_vfxRoot;
        private ParticleSystem[] m_megaPlumes;
        private ParticleSystem m_ignitionCyanRingPS;
        private ParticleSystem m_ignitionPinkRingPS;
        private ParticleSystem m_ignitionSparksPS;
        private ParticleSystem m_warpTunnelPS;
        private TrailRenderer[] m_wingRibbons;

        private Transform[] m_outerCones;
        private Transform[] m_innerCones;
        private Vector3[] m_outerConeBaseScale;
        private Vector3[] m_innerConeBaseScale;
        private Light m_overdriveLight;

        private GameObject m_screenOverlayRoot;
        private RawImage m_speedlinesLayerA;
        private RawImage m_speedlinesLayerB;

        private float m_overdriveBlend;
        private bool m_isInitialized;
        private bool m_isActive;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDisable()
        {
            if (m_screenOverlayRoot != null)
            {
                m_screenOverlayRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!m_isInitialized) return;

            float dt = Time.deltaTime;
            float targetBlend = m_isActive ? 1f : 0f;
            float blendSpeed = m_isActive ? 12f : 5f;
            m_overdriveBlend = Mathf.MoveTowards(m_overdriveBlend, targetBlend, blendSpeed * dt);

            bool showCones = m_overdriveBlend > 0.005f;
            float t = Time.time;

            if (m_outerCones != null)
            {
                for (int i = 0; i < m_outerCones.Length; i++)
                {
                    float flutter = 1f + 0.14f * Mathf.Sin(t * 68f + i * 1.9f) + 0.07f * Mathf.Cos(t * 113f + i * 0.7f);
                    if (m_outerCones[i] != null)
                    {
                        if (m_outerCones[i].gameObject.activeSelf != showCones) m_outerCones[i].gameObject.SetActive(showCones);
                        if (showCones)
                        {
                            Vector3 bs = m_outerConeBaseScale[i];
                            m_outerCones[i].localScale = new Vector3(
                                bs.x * m_overdriveBlend * (0.94f + 0.08f * flutter),
                                bs.y * m_overdriveBlend * (0.94f + 0.08f * flutter),
                                bs.z * m_overdriveBlend * flutter);
                            m_outerCones[i].Rotate(0f, 0f, (i % 2 == 0 ? 420f : -420f) * dt, Space.Self);
                        }
                    }
                    if (m_innerCones != null && m_innerCones[i] != null)
                    {
                        if (m_innerCones[i].gameObject.activeSelf != showCones) m_innerCones[i].gameObject.SetActive(showCones);
                        if (showCones)
                        {
                            Vector3 bs = m_innerConeBaseScale[i];
                            m_innerCones[i].localScale = new Vector3(
                                bs.x * m_overdriveBlend * (0.95f + 0.06f * flutter),
                                bs.y * m_overdriveBlend * (0.95f + 0.06f * flutter),
                                bs.z * m_overdriveBlend * (0.92f + 0.14f * flutter));
                            m_innerCones[i].Rotate(0f, 0f, (i % 2 == 0 ? -560f : 560f) * dt, Space.Self);
                        }
                    }
                }
            }

            if (m_overdriveLight != null)
            {
                float pulse = 65f + 10f * Mathf.Sin(t * 42f);
                m_overdriveLight.intensity = pulse * m_overdriveBlend;
                m_overdriveLight.color = Color.Lerp(new Color(0.28f, 0.94f, 1.0f), new Color(1.0f, 0.30f, 0.80f), 0.5f + 0.5f * Mathf.Sin(t * 14f));
            }

            if (m_screenOverlayRoot != null)
            {
                if (m_screenOverlayRoot.activeSelf != showCones)
                {
                    m_screenOverlayRoot.SetActive(showCones);
                }
                if (showCones)
                {
                    float screenAlpha = m_overdriveBlend * (0.42f + 0.16f * (0.5f + 0.5f * Mathf.Sin(t * 28f)));
                    if (m_speedlinesLayerA != null)
                    {
                        m_speedlinesLayerA.color = new Color(1f, 1f, 1f, screenAlpha);
                        m_speedlinesLayerA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 24f);
                    }
                    if (m_speedlinesLayerB != null)
                    {
                        m_speedlinesLayerB.color = new Color(1f, 0.72f, 0.95f, screenAlpha * 0.72f);
                        m_speedlinesLayerB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 38f + 45f);
                    }
                }
            }
        }

        /// <summary>
        /// Menyiapkan seluruh sub-sistem partikel, kerucut api, pita ion, dan lampu Overdrive bila belum dibuat.
        /// </summary>
        public void EnsureInitialized()
        {
            if (m_isInitialized) return;
            m_isInitialized = true;

            Transform existing = transform.Find("Overdrive_VFXRoot");
            if (existing != null)
            {
                m_vfxRoot = existing;
            }
            else
            {
                GameObject rootObj = new GameObject("Overdrive_VFXRoot");
                rootObj.transform.SetParent(transform, false);
                m_vfxRoot = rootObj.transform;
            }

            EnsureSharedConeAssets();
            BuildIgnitionBurstPS();
            BuildThrusterFlameCones();
            BuildMegaEnginePlumes();
            BuildWingtipIonRibbons();
            BuildWarpSpeedLinesTunnel();

            GameObject lightObj = new GameObject("Overdrive_RearLight");
            lightObj.transform.SetParent(m_vfxRoot, false);
            lightObj.transform.localPosition = new Vector3(0f, -0.2f, -6.5f);
            m_overdriveLight = lightObj.AddComponent<Light>();
            m_overdriveLight.type = LightType.Point;
            m_overdriveLight.color = new Color(0.55f, 0.78f, 1.0f);
            m_overdriveLight.intensity = 0f;
            m_overdriveLight.range = 36f;
            m_overdriveLight.shadows = LightShadows.None;

            SetOverdriveActive(false);
        }

        /// <summary>
        /// Memicu dentuman cincin sonik ganda dan percikan saat Overdrive pertama kali menyala.
        /// </summary>
        public void TriggerIgnitionBurst()
        {
            EnsureInitialized();
            if (m_ignitionCyanRingPS != null) m_ignitionCyanRingPS.Emit(1);
            if (m_ignitionPinkRingPS != null) m_ignitionPinkRingPS.Emit(1);
            if (m_ignitionSparksPS != null) m_ignitionSparksPS.Emit(45);
        }

        /// <summary>
        /// Mengaktifkan atau mematikan seluruh emisi VFX dan overlay speedline Overdrive.
        /// </summary>
        public void SetOverdriveActive(bool active)
        {
            EnsureInitialized();
            m_isActive = active;

            if (m_megaPlumes != null)
            {
                for (int i = 0; i < m_megaPlumes.Length; i++)
                {
                    if (m_megaPlumes[i] == null) continue;
                    var em = m_megaPlumes[i].emission;
                    em.enabled = active;
                    if (active && !m_megaPlumes[i].isPlaying) m_megaPlumes[i].Play();
                }
            }

            if (m_wingRibbons != null)
            {
                for (int i = 0; i < m_wingRibbons.Length; i++)
                {
                    if (m_wingRibbons[i] == null) continue;
                    m_wingRibbons[i].emitting = active;
                }
            }

            if (m_warpTunnelPS != null)
            {
                var em = m_warpTunnelPS.emission;
                em.enabled = active;
                if (active && !m_warpTunnelPS.isPlaying) m_warpTunnelPS.Play();
            }

            if (active)
            {
                EnsureScreenOverlay();
            }
        }

        private void EnsureScreenOverlay()
        {
            if (m_screenOverlayRoot != null) return;

            Transform parentCanvas;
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

            m_screenOverlayRoot = new GameObject("OverdriveScreenOverlay", typeof(RectTransform));
            m_screenOverlayRoot.transform.SetParent(parentCanvas, false);
            RectTransform rootRect = m_screenOverlayRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            Texture2D tex = SpaceshipVFXTextures.RadialSpeedlinesTex;
            m_speedlinesLayerA = CreateSpeedlineLayer(m_screenOverlayRoot.transform, "Speedlines_A", tex, 2600f);
            m_speedlinesLayerB = CreateSpeedlineLayer(m_screenOverlayRoot.transform, "Speedlines_B", tex, 2850f);
            m_screenOverlayRoot.SetActive(false);
        }

        private void BuildThrusterFlameCones()
        {
            m_outerCones = new Transform[s_nozzlePositions.Length];
            m_innerCones = new Transform[s_nozzlePositions.Length];
            m_outerConeBaseScale = new Vector3[s_nozzlePositions.Length];
            m_innerConeBaseScale = new Vector3[s_nozzlePositions.Length];

            for (int i = 0; i < s_nozzlePositions.Length; i++)
            {
                bool isCenter = (i == 0);
                float outerRad = isCenter ? 0.85f : 0.58f;
                float outerLen = isCenter ? 11.5f : 8.5f;
                float innerRad = isCenter ? 0.45f : 0.30f;
                float innerLen = isCenter ? 7.5f : 5.5f;

                GameObject outerObj = CreateConeChild("Overdrive_OuterCone_" + i, s_nozzlePositions[i], s_sharedOuterConeMat);
                m_outerConeBaseScale[i] = new Vector3(outerRad, outerRad, outerLen);
                m_outerCones[i] = outerObj.transform;

                GameObject innerObj = CreateConeChild("Overdrive_InnerCone_" + i, s_nozzlePositions[i], s_sharedInnerConeMat);
                m_innerConeBaseScale[i] = new Vector3(innerRad, innerRad, innerLen);
                m_innerCones[i] = innerObj.transform;
            }
        }

        private GameObject CreateConeChild(string name, Vector3 localPos, Material mat)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(m_vfxRoot, false);
            obj.transform.localPosition = localPos;
            obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            obj.transform.localScale = Vector3.zero;
            obj.AddComponent<MeshFilter>().sharedMesh = s_cachedConeMesh;
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            obj.SetActive(false);
            return obj;
        }

        private void BuildIgnitionBurstPS()
        {
            Gradient gCyan = new Gradient();
            gCyan.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.20f, 0.95f, 1f), 0.35f), new GradientColorKey(new Color(0.88f, 0.22f, 0.85f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0.68f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );

            Gradient gPink = new Gradient();
            gPink.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1.0f, 0.82f, 0.96f), 0f), new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 0.4f), new GradientColorKey(new Color(0.55f, 0.18f, 1.0f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );

            m_ignitionCyanRingPS = CreateRingPS("PS_SonicBoomRing_Cyan", new Vector3(0f, -0.2f, -5.0f), 0.62f, new ParticleSystem.MinMaxCurve(34f, 46f), new Color(0.28f, 0.98f, 1.0f, 0.98f), gCyan);
            m_ignitionPinkRingPS = CreateRingPS("PS_SonicBoomRing_Pink", new Vector3(0f, -0.2f, -6.4f), 0.56f, new ParticleSystem.MinMaxCurve(26f, 36f), new Color(1.0f, 0.28f, 0.82f, 0.95f), gPink);

            GameObject sparkObj = new GameObject("PS_SonicBoomSparks");
            sparkObj.transform.SetParent(m_vfxRoot, false);
            sparkObj.transform.localPosition = new Vector3(0f, -0.2f, -5.2f);
            m_ignitionSparksPS = sparkObj.AddComponent<ParticleSystem>();
            m_ignitionSparksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mainS = m_ignitionSparksPS.main;
            mainS.playOnAwake = false;
            mainS.loop = false;
            mainS.simulationSpace = ParticleSystemSimulationSpace.World;
            mainS.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            mainS.startSpeed = new ParticleSystem.MinMaxCurve(24f, 55f);
            mainS.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.1f);
            mainS.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.98f, 1.0f, 1f), new Color(1.0f, 0.30f, 0.82f, 1f));
            mainS.maxParticles = 60;
            var emS = m_ignitionSparksPS.emission;
            emS.rateOverTime = 0f;
            var shapeS = m_ignitionSparksPS.shape;
            shapeS.enabled = true;
            shapeS.shapeType = ParticleSystemShapeType.Circle;
            shapeS.radius = 1.4f;
            var colS = m_ignitionSparksPS.colorOverLifetime;
            colS.enabled = true;
            colS.color = gCyan;
            var rendS = m_ignitionSparksPS.GetComponent<ParticleSystemRenderer>();
            rendS.renderMode = ParticleSystemRenderMode.Stretch;
            rendS.lengthScale = 4.2f;
            rendS.velocityScale = 0.07f;
            rendS.sharedMaterial = SpaceshipVFXTextures.AdditiveStreakMat;
            rendS.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendS.receiveShadows = false;
        }

        private ParticleSystem CreateRingPS(string name, Vector3 localPos, float lifetime, ParticleSystem.MinMaxCurve size, Color startColor, Gradient grad)
        {
            GameObject ringObj = new GameObject(name);
            ringObj.transform.SetParent(m_vfxRoot, false);
            ringObj.transform.localPosition = localPos;
            ParticleSystem ps = ringObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = startColor;
            main.maxParticles = 6;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.08f, 1f, 1.0f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = grad;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.sharedMaterial = SpaceshipVFXTextures.AdditiveRingMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        private void BuildMegaEnginePlumes()
        {
            m_megaPlumes = new ParticleSystem[s_nozzlePositions.Length];
            for (int i = 0; i < s_nozzlePositions.Length; i++)
            {
                GameObject pObj = new GameObject("PS_MegaPlume_" + i);
                pObj.transform.SetParent(m_vfxRoot, false);
                pObj.transform.localPosition = s_nozzlePositions[i];
                pObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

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
                m_megaPlumes[i] = ps;
            }
        }

        private void BuildWingtipIonRibbons()
        {
            m_wingRibbons = new TrailRenderer[s_wingtipPositions.Length];
            for (int i = 0; i < s_wingtipPositions.Length; i++)
            {
                GameObject rObj = new GameObject("WingIonRibbon_" + i);
                rObj.transform.SetParent(m_vfxRoot, false);
                rObj.transform.localPosition = s_wingtipPositions[i];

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
                m_wingRibbons[i] = tr;
            }
        }

        private void BuildWarpSpeedLinesTunnel()
        {
            GameObject tObj = new GameObject("PS_WarpSpeedLines");
            tObj.transform.SetParent(m_vfxRoot, false);
            tObj.transform.localPosition = new Vector3(0f, 0.5f, 36f);
            tObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            m_warpTunnelPS = tObj.AddComponent<ParticleSystem>();
            m_warpTunnelPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = m_warpTunnelPS.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 0.58f;
            main.startSpeed = 135f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.68f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.40f, 0.98f, 1.0f, 0.95f), new Color(1.0f, 0.32f, 0.84f, 0.92f));
            main.maxParticles = 280;

            var em = m_warpTunnelPS.emission;
            em.rateOverTime = 240f;
            em.enabled = false;

            var shape = m_warpTunnelPS.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 12f;
            shape.donutRadius = 4f;

            var col = m_warpTunnelPS.colorOverLifetime;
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

            var rend = m_warpTunnelPS.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 7.5f;
            rend.velocityScale = 0.08f;
            rend.sharedMaterial = SpaceshipVFXTextures.AdditiveStreakMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private static void EnsureSharedConeAssets()
        {
            if (s_cachedConeMesh == null)
            {
                s_cachedConeMesh = BuildFlameConeMesh(16);
            }

            if (s_sharedOuterConeMat == null)
            {
                s_sharedOuterConeMat = new Material(SpaceshipVFXTextures.AdditiveOverdriveConeMat);
                s_sharedOuterConeMat.color = new Color(1.0f, 0.24f, 0.78f, 0.92f);
                if (s_sharedOuterConeMat.HasProperty("_Intensity")) s_sharedOuterConeMat.SetFloat("_Intensity", 2.4f);
            }

            if (s_sharedInnerConeMat == null)
            {
                s_sharedInnerConeMat = new Material(SpaceshipVFXTextures.AdditiveOverdriveConeMat);
                s_sharedInnerConeMat.color = new Color(0.68f, 0.99f, 1.0f, 1.0f);
                if (s_sharedInnerConeMat.HasProperty("_Intensity")) s_sharedInnerConeMat.SetFloat("_Intensity", 2.8f);
            }
        }

        private static Mesh BuildFlameConeMesh(int segments)
        {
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

                verts[i] = new Vector3(cx, cy, 0f);
                uvs[i] = new Vector2(u, 0f);
                cols[i] = Color.white;

                verts[vertsPerRing + i] = new Vector3(cx * 0.06f, cy * 0.06f, 1f);
                uvs[vertsPerRing + i] = new Vector2(u, 1f);
                cols[vertsPerRing + i] = Color.white;
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i, b = i + 1, c = vertsPerRing + i, d = vertsPerRing + i + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
            }

            Mesh mesh = new Mesh { name = "OverdriveFlameCone", vertices = verts, uv = uvs, colors = cols, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static RawImage CreateSpeedlineLayer(Transform parent, string name, Texture2D tex, float squareSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(squareSize, squareSize);
            rect.localScale = Vector3.one;

            RawImage img = obj.GetComponent<RawImage>();
            img.texture = tex;
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = false;
            return img;
        }
    }
}
