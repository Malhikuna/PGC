using UnityEngine;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Bagian rig pencahayaan, garis lampu merah identifikasi musuh, jejak sayap, dan api thruster
    /// untuk <see cref="EnemySpaceship"/>.
    /// </summary>
    public partial class EnemySpaceship
    {
        /// <summary>
        /// Membuat rig lampu pesawat yang seragam dengan pesawat pemain dan sekutu NPC.
        /// </summary>
        public void EnsureShipLightingRig()
        {
            if (!m_enableShipLighting) return;

            Transform existingRig = transform.Find("Spaceship_LightingRig");
            if (existingRig != null)
            {
                m_lightingRigRoot = existingRig;
            }
            else
            {
                GameObject rigObj = new GameObject("Spaceship_LightingRig");
                rigObj.transform.SetParent(transform, false);
                m_lightingRigRoot = rigObj.transform;
            }

            m_topKeyLight = GetOrCreateLight("Hull_TopKeyLight", LightType.Point, new Vector3(0f, 5.2f, 0.5f), Quaternion.identity, new Color(0.92f, 0.96f, 1.0f), m_hullKeyLightIntensity * 1.15f, 26f);
            m_thrusterLight = GetOrCreateLight("Thruster_EngineGlow", LightType.Point, new Vector3(0f, -0.15f, -5.2f), Quaternion.identity, new Color(0.15f, 0.75f, 1.0f), m_thrusterBaseIntensity, 16f);

            EnsureThrusterFlames();
        }

        /// <summary>
        /// Menambahkan garis lampu merah tipis dan pita jejak sayap merah agar musuh langsung terbaca di luar angkasa.
        /// </summary>
        public void EnsureRedEnemyLightLines()
        {
            EnsureSharedMaterials();
            if (transform.Find("Enemy_RedLightLines") != null) return;

            GameObject rootObj = new GameObject("Enemy_RedLightLines");
            rootObj.transform.SetParent(transform, false);
            Transform redLinesRoot = rootObj.transform;

            CreateThinRedLineRenderer(redLinesRoot, "RedWingLine_Front", new Vector3[]
            {
                new Vector3(-4.3f, -0.15f, -1.2f),
                new Vector3(-2.4f,  0.05f,  0.8f),
                new Vector3( 0.0f,  0.30f,  4.4f),
                new Vector3( 2.4f,  0.05f,  0.8f),
                new Vector3( 4.3f, -0.15f, -1.2f)
            }, 0.09f);

            CreateThinRedLineRenderer(redLinesRoot, "RedHullSpine_Line", new Vector3[]
            {
                new Vector3(0.0f, 0.35f,  4.2f),
                new Vector3(0.0f, 0.95f,  1.2f),
                new Vector3(0.0f, 0.85f, -1.8f),
                new Vector3(0.0f, 0.45f, -4.6f)
            }, 0.08f);

            CreateThinRedLineRenderer(redLinesRoot, "RedWingLine_Rear", new Vector3[]
            {
                new Vector3(-4.3f, -0.15f, -1.2f),
                new Vector3(-1.8f,  0.10f, -3.8f),
                new Vector3( 1.8f,  0.10f, -3.8f),
                new Vector3( 4.3f, -0.15f, -1.2f)
            }, 0.075f);

            CreateThinRedWingtipTrail(redLinesRoot, "RedWingtipTrail_Left", new Vector3(-4.25f, -0.15f, -1.3f));
            CreateThinRedWingtipTrail(redLinesRoot, "RedWingtipTrail_Right", new Vector3(4.25f, -0.15f, -1.3f));
        }

        private void CreateThinRedLineRenderer(Transform parent, string name, Vector3[] localPoints, float width)
        {
            GameObject lineObj = new GameObject(name);
            lineObj.transform.SetParent(parent, false);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = localPoints.Length;
            lr.SetPositions(localPoints);
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (s_sharedRedLineMat != null) lr.sharedMaterial = s_sharedRedLineMat;
            lr.startColor = new Color(1.0f, 0.08f, 0.12f, 1f);
            lr.endColor = new Color(1.0f, 0.08f, 0.12f, 1f);
        }

        private void CreateThinRedWingtipTrail(Transform parent, string name, Vector3 localPos)
        {
            GameObject trailObj = new GameObject(name);
            trailObj.transform.SetParent(parent, false);
            trailObj.transform.localPosition = localPos;

            TrailRenderer tr = trailObj.AddComponent<TrailRenderer>();
            tr.time = 0.65f;
            tr.minVertexDistance = 0.25f;
            tr.startWidth = 0.085f;
            tr.endWidth = 0.0f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            if (s_sharedRedLineMat != null) tr.sharedMaterial = s_sharedRedLineMat;
            tr.startColor = new Color(1.0f, 0.10f, 0.14f, 0.95f);
            tr.endColor = new Color(1.0f, 0.05f, 0.08f, 0.0f);
        }

        private Light GetOrCreateLight(string lightName, LightType type, Vector3 localPos, Quaternion localRot, Color color, float intensity, float range, float spotAngle = 45f)
        {
            Transform child = m_lightingRigRoot.Find(lightName);
            GameObject lightObj = child != null ? child.gameObject : new GameObject(lightName);
            if (child == null) lightObj.transform.SetParent(m_lightingRigRoot, false);

            lightObj.transform.localPosition = localPos;
            lightObj.transform.localRotation = localRot;

            Light l = lightObj.GetComponent<Light>();
            if (l == null) l = lightObj.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            if (type == LightType.Spot)
            {
                l.spotAngle = spotAngle;
                l.innerSpotAngle = spotAngle * 0.6f;
            }
            l.shadows = LightShadows.None;
            return l;
        }

        private void EnsureThrusterFlames()
        {
            EnsureSharedMaterials();

            Vector3[] nozzlePositions = new Vector3[]
            {
                new Vector3(0f, -0.22f, -4.55f),
                new Vector3(0.92f, -0.42f, -4.45f),
                new Vector3(-0.92f, -0.42f, -4.45f)
            };
            float[] nozzleScales = new float[] { 0.36f, 0.28f, 0.28f };

            m_thrusterFlames = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                string flameName = "Thruster_Plume_" + i;
                Transform existing = m_lightingRigRoot.Find(flameName);
                if (existing == null)
                {
                    GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sphere.name = flameName;
                    sphere.transform.SetParent(m_lightingRigRoot, false);
                    Collider col = sphere.GetComponent<Collider>();
                    if (col != null)
                    {
                        if (Application.isPlaying) Destroy(col);
                        else DestroyImmediate(col);
                    }

                    Renderer rend = sphere.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        if (s_sharedThrusterFlameMat != null) rend.sharedMaterial = s_sharedThrusterFlameMat;
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        rend.receiveShadows = false;
                    }
                    existing = sphere.transform;
                }

                existing.localPosition = nozzlePositions[i];
                float s = nozzleScales[i];
                existing.localScale = new Vector3(s, s, s * 2.2f);
                m_thrusterFlames[i] = existing;
            }
        }

        private void UpdateDynamicLightingAndThrusters(float dt, float thrustPower)
        {
            if (m_topKeyLight != null) m_topKeyLight.intensity = m_hullKeyLightIntensity;
            if (m_bottomRimLight != null) m_bottomRimLight.intensity = m_hullRimLightIntensity;
            if (m_frontRimLight != null) m_frontRimLight.intensity = m_hullRimLightIntensity * 1.1f;

            float flicker = 1f + Mathf.Sin(Time.time * 42f + transform.position.x * 0.5f) * 0.08f;

            if (m_thrusterLight != null)
            {
                m_thrusterLight.intensity = Mathf.Lerp(m_thrusterBaseIntensity, m_thrusterBoostIntensity, thrustPower) * flicker;
                m_thrusterLight.color = Color.Lerp(new Color(0.15f, 0.65f, 1.0f), new Color(0.55f, 0.92f, 1.0f), thrustPower);
            }

            if (m_thrusterFlames != null)
            {
                float[] baseScales = new float[] { 0.36f, 0.28f, 0.28f };
                for (int i = 0; i < m_thrusterFlames.Length; i++)
                {
                    if (m_thrusterFlames[i] == null) continue;
                    float s = baseScales[i] * Mathf.Lerp(0.65f, 1.35f, thrustPower);
                    m_thrusterFlames[i].localScale = new Vector3(s, s, s * Mathf.Lerp(1.4f, 4.2f, thrustPower) * flicker);
                }
            }

            if (m_muzzleFlashLight != null && m_muzzleFlashIntensity > 0.01f)
            {
                m_muzzleFlashIntensity = Mathf.MoveTowards(m_muzzleFlashIntensity, 0f, 160f * dt);
                m_muzzleFlashLight.intensity = m_muzzleFlashIntensity;
            }
        }

        private static void EnsureSharedMaterials()
        {
            if (s_sharedRedLineMat != null && s_sharedWarpPortalMat != null && s_sharedThrusterFlameMat != null) return;

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (unlitShader == null) return;

            if (s_sharedRedLineMat == null) s_sharedRedLineMat = CreateUnlitColorMat(unlitShader, new Color(1.0f, 0.10f, 0.14f, 1f));
            if (s_sharedWarpPortalMat == null) s_sharedWarpPortalMat = CreateUnlitColorMat(unlitShader, new Color(0.45f, 0.85f, 1.0f, 1f));
            if (s_sharedThrusterFlameMat == null) s_sharedThrusterFlameMat = CreateUnlitColorMat(unlitShader, new Color(0.25f, 0.9f, 1.0f, 1f));
        }

        private static Material CreateUnlitColorMat(Shader shader, Color color)
        {
            Material mat = new Material(shader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }
    }
}
