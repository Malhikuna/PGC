using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Proyektil tracer laser 3D ber-pool yang dipasangkan dengan sinar hitscan instan.
    /// Memastikan tembakan tetap terlihat meluncur jelas dari laras ke target pada jarak dekat maupun jauh.
    /// </summary>
    public class AlienLaserTracerBolt : MonoBehaviour
    {
        private const float k_TracerSpeed = 95f;
        private const float k_MinFlightTime = 0.055f;

        private const int k_MaxPoolSize = 24;
        private static readonly Stack<AlienLaserTracerBolt> s_pool = new Stack<AlienLaserTracerBolt>(k_MaxPoolSize);
        private static Mesh s_cachedSphereMesh;
        private static Material s_sharedCoreMat;
        private static Material s_sharedAuraMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            s_pool.Clear();
            s_cachedSphereMesh = null;
            s_sharedCoreMat = null;
            s_sharedAuraMat = null;
        }

        private TrailRenderer m_trail;
        private Vector3 m_startPos;
        private Vector3 m_endPos;
        private float m_duration;
        private float m_elapsed;
        private bool m_isActive;

        private void Update()
        {
            if (!m_isActive) return;

            m_elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(m_elapsed / m_duration);
            transform.position = Vector3.Lerp(m_startPos, m_endPos, t);

            if (t >= 1f)
            {
                m_isActive = false;
                if (m_trail != null)
                {
                    m_trail.emitting = false;
                    m_trail.Clear();
                }
                CombatVfxPoolRoot.ReturnOrDestroy(s_pool, this, k_MaxPoolSize);
            }
        }

        /// <summary>
        /// Mengambil tracer dari pool dan meluncurkannya dari <paramref name="start"/> ke <paramref name="end"/>.
        /// </summary>
        public static void Spawn(Vector3 start, Vector3 end)
        {
            EnsureSharedAssets();

            AlienLaserTracerBolt bolt = CombatVfxPoolRoot.PopValid(s_pool);

            if (bolt == null)
            {
                GameObject obj = new GameObject("Pooled_AlienLaserTracer");
                obj.transform.SetParent(CombatVfxPoolRoot.GetParent(), false);
                bolt = obj.AddComponent<AlienLaserTracerBolt>();
                bolt.BuildVisuals();
            }

            Vector3 dir = end - start;
            float dist = dir.magnitude;
            bolt.m_startPos = start;
            bolt.m_endPos = end;
            bolt.m_duration = Mathf.Max(k_MinFlightTime, dist / k_TracerSpeed);
            bolt.m_elapsed = 0f;
            bolt.m_isActive = true;

            bolt.transform.position = start;
            if (dir.sqrMagnitude > 0.0001f)
            {
                bolt.transform.rotation = Quaternion.LookRotation(dir.normalized);
            }

            bolt.gameObject.SetActive(true);
            if (bolt.m_trail != null)
            {
                bolt.m_trail.Clear();
                bolt.m_trail.emitting = true;
            }
        }

        private void BuildVisuals()
        {
            GameObject core = new GameObject("Tracer_Core");
            core.transform.SetParent(transform, false);
            core.transform.localScale = new Vector3(0.045f, 0.045f, 1.25f);
            core.AddComponent<MeshFilter>().sharedMesh = s_cachedSphereMesh;
            MeshRenderer coreMr = core.AddComponent<MeshRenderer>();
            coreMr.sharedMaterial = s_sharedCoreMat;
            coreMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreMr.receiveShadows = false;

            GameObject aura = new GameObject("Tracer_Aura");
            aura.transform.SetParent(transform, false);
            aura.transform.localScale = new Vector3(0.11f, 0.11f, 1.65f);
            aura.AddComponent<MeshFilter>().sharedMesh = s_cachedSphereMesh;
            MeshRenderer auraMr = aura.AddComponent<MeshRenderer>();
            auraMr.sharedMaterial = s_sharedAuraMat;
            auraMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            auraMr.receiveShadows = false;

            GameObject trailObj = new GameObject("Tracer_Trail");
            trailObj.transform.SetParent(transform, false);
            m_trail = trailObj.AddComponent<TrailRenderer>();
            m_trail.time = 0.08f;
            m_trail.minVertexDistance = 0.10f;
            m_trail.startWidth = 0.075f;
            m_trail.endWidth = 0f;
            m_trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_trail.receiveShadows = false;
            m_trail.sharedMaterial = SpaceshipVFXTextures.AdditiveLaserBeamMat;

            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.28f, 0.98f, 1.0f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 1f)
                },
                new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            m_trail.colorGradient = g;
        }

        private static void EnsureSharedAssets()
        {
            if (s_cachedSphereMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                MeshFilter mf = temp.GetComponent<MeshFilter>();
                if (mf != null) s_cachedSphereMesh = mf.sharedMesh;
                if (Application.isPlaying) Destroy(temp);
                else DestroyImmediate(temp);
            }

            if (s_sharedCoreMat == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit == null) unlit = Shader.Find("Unlit/Color");
                s_sharedCoreMat = new Material(unlit);
                Color c = new Color(0.82f, 1.0f, 1.0f, 1f);
                s_sharedCoreMat.color = c;
                if (s_sharedCoreMat.HasProperty("_BaseColor")) s_sharedCoreMat.SetColor("_BaseColor", c);
            }

            if (s_sharedAuraMat == null)
            {
                Shader addShader = Shader.Find("SpaceDorr/AdditiveParticle");
                if (addShader != null)
                {
                    s_sharedAuraMat = new Material(addShader);
                    s_sharedAuraMat.SetTexture("_MainTex", Texture2D.whiteTexture);
                    s_sharedAuraMat.color = new Color(1.0f, 0.24f, 0.78f, 0.95f);
                    s_sharedAuraMat.SetFloat("_Intensity", 2.0f);
                    s_sharedAuraMat.SetFloat("_EdgeFade", 0.0f);
                    s_sharedAuraMat.renderQueue = 3002;
                }
                else
                {
                    s_sharedAuraMat = s_sharedCoreMat;
                }
            }
        }
    }
}
