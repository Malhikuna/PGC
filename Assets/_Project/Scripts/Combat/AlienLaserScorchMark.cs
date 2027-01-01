using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Decal bekas gosong berpijar ber-pool yang sejajar permukaan (maks. 24 aktif; mendaur ulang yang tertua).
    /// Bagian gosong memudar pada 2,0..7,5 detik sementara bara pink mendingin pada 0..1,8 detik.
    /// </summary>
    public class AlienLaserScorchMark : MonoBehaviour
    {
        private const int k_MaxActiveDecals = 24;
        private const float k_EmberDuration = 1.8f;
        private const float k_CharHoldTime = 2.0f;
        private const float k_TotalDuration = 7.5f;

        private static readonly Queue<AlienLaserScorchMark> s_activeQueue = new Queue<AlienLaserScorchMark>(k_MaxActiveDecals);
        private static readonly Stack<AlienLaserScorchMark> s_freePool = new Stack<AlienLaserScorchMark>(k_MaxActiveDecals);
        private static readonly int s_colorPropertyId = Shader.PropertyToID("_Color");
        private static Mesh s_cachedQuadMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPools()
        {
            s_activeQueue.Clear();
            s_freePool.Clear();
            s_cachedQuadMesh = null;
        }

        private Renderer m_charRenderer;
        private Renderer m_emberRenderer;
        private MaterialPropertyBlock m_charBlock;
        private MaterialPropertyBlock m_emberBlock;
        private float m_elapsed;
        private bool m_isActive;

        private void Update()
        {
            if (!m_isActive) return;

            m_elapsed += Time.deltaTime;
            if (m_elapsed >= k_TotalDuration)
            {
                m_isActive = false;
                CombatVfxPoolRoot.ReturnOrDestroy(s_freePool, this, k_MaxActiveDecals);
                return;
            }

            ApplyColors(m_elapsed);
        }

        /// <summary>
        /// Memunculkan bekas gosong laser di titik tumbukan dan mengorientasikannya ke normal permukaan.
        /// </summary>
        public static void Spawn(Vector3 point, Vector3 normal)
        {
            EnsureQuadMesh();

            AlienLaserScorchMark decal = CombatVfxPoolRoot.PopValid(s_freePool);

            if (decal == null && s_activeQueue.Count >= k_MaxActiveDecals)
            {
                decal = s_activeQueue.Dequeue();
            }

            if (decal == null)
            {
                GameObject obj = new GameObject("Pooled_LaserScorchMark");
                obj.transform.SetParent(CombatVfxPoolRoot.GetParent(), false);
                decal = obj.AddComponent<AlienLaserScorchMark>();
                decal.BuildVisuals();
            }

            float size = Random.Range(0.26f, 0.38f);
            decal.transform.position = point + normal * 0.012f;
            decal.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            decal.transform.localScale = Vector3.one * size;
            decal.m_elapsed = 0f;
            decal.m_isActive = true;
            decal.gameObject.SetActive(true);
            decal.ApplyColors(0f);

            s_activeQueue.Enqueue(decal);
        }

        private void BuildVisuals()
        {
            m_charBlock = new MaterialPropertyBlock();
            m_emberBlock = new MaterialPropertyBlock();

            GameObject charObj = new GameObject("Scorch_Char");
            charObj.transform.SetParent(transform, false);
            charObj.AddComponent<MeshFilter>().sharedMesh = s_cachedQuadMesh;
            m_charRenderer = charObj.AddComponent<MeshRenderer>();
            m_charRenderer.sharedMaterial = SpaceshipVFXTextures.AlphaScorchMat;
            m_charRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_charRenderer.receiveShadows = false;

            GameObject emberObj = new GameObject("Scorch_Ember");
            emberObj.transform.SetParent(transform, false);
            // Geser sedikit ke depan sepanjang +normal agar tidak z-fighting dengan quad arang
            emberObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            emberObj.AddComponent<MeshFilter>().sharedMesh = s_cachedQuadMesh;
            m_emberRenderer = emberObj.AddComponent<MeshRenderer>();
            m_emberRenderer.sharedMaterial = SpaceshipVFXTextures.AdditiveScorchEmberMat;
            m_emberRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_emberRenderer.receiveShadows = false;
        }

        private void ApplyColors(float t)
        {
            if (m_charRenderer != null)
            {
                float charAlpha = t <= k_CharHoldTime ? 1f : 1f - Mathf.Clamp01((t - k_CharHoldTime) / (k_TotalDuration - k_CharHoldTime));
                m_charBlock.SetColor(s_colorPropertyId, new Color(1f, 1f, 1f, charAlpha));
                m_charRenderer.SetPropertyBlock(m_charBlock);
            }

            if (m_emberRenderer != null)
            {
                float emberT = Mathf.Clamp01(t / k_EmberDuration);
                float emberAlpha = (1f - emberT) * (1f - emberT);
                Color emberCol = Color.Lerp(new Color(1.0f, 0.35f, 0.85f, emberAlpha), new Color(0.55f, 0.12f, 0.45f, 0f), emberT);
                m_emberBlock.SetColor(s_colorPropertyId, emberCol);
                m_emberRenderer.SetPropertyBlock(m_emberBlock);
                m_emberRenderer.enabled = emberAlpha > 0.01f;
            }
        }

        private static void EnsureQuadMesh()
        {
            if (s_cachedQuadMesh != null) return;
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            MeshFilter mf = temp.GetComponent<MeshFilter>();
            if (mf != null) s_cachedQuadMesh = mf.sharedMesh;
            if (Application.isPlaying) Destroy(temp);
            else DestroyImmediate(temp);
        }
    }
}
