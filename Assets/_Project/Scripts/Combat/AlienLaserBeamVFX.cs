using System.Collections.Generic;
using UnityEngine;
using SpaceDorr.Core;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Efek visual tembakan laser alien hibrida untuk senjata 1st-person (Alien Plasma Carbine):
    /// 1. Kilatan sinar laser dual-LineRenderer instan (lebar penuh pada Frame 0).
    /// 2. Proyektil tracer 3D bercahaya yang meluncur dari laras ke titik tumbukan.
    /// 3. Respon tumbukan permukaan: flare bintang, cincin shockwave, percikan arah,
    ///    cahaya kilat dinamis, bekas gosong berpijar, dan SFX ricochet.
    /// </summary>
    public class AlienLaserBeamVFX : MonoBehaviour
    {
        private const float k_BeamDuration = 0.22f;
        private const float k_CoreBaseWidth = 0.032f;
        private const float k_SheathBaseWidth = 0.13f;
        private const int k_MaxPoolSize = 24;

        private static readonly Stack<AlienLaserBeamVFX> s_beamPool = new Stack<AlienLaserBeamVFX>(k_MaxPoolSize);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            s_beamPool.Clear();
        }

        private LineRenderer m_coreLine;
        private LineRenderer m_sheathLine;
        private Transform m_muzzleTransform;
        private Vector3 m_fallbackStartPos;
        private Vector3 m_endPos;
        private float m_elapsed;
        private bool m_isActive;

        private Gradient m_coreGradient;
        private Gradient m_sheathGradient;
        private GradientAlphaKey[] m_coreAlphaKeys;
        private GradientAlphaKey[] m_sheathAlphaKeys;

        private void LateUpdate()
        {
            if (!m_isActive) return;

            m_elapsed += Time.deltaTime;
            if (m_elapsed >= k_BeamDuration)
            {
                ReturnToPool();
                return;
            }

            UpdateBeamVisuals(m_elapsed / k_BeamDuration);
        }

        /// <summary>
        /// Memunculkan sinar laser, tracer 3D, dan efek tumbukan (bila mengenai permukaan).
        /// </summary>
        public static void SpawnBeam(
            Transform muzzleTransform,
            Vector3 fallbackStartPos,
            Vector3 endPoint,
            Vector3 hitNormal,
            bool hasHit)
        {
            AlienLaserBeamVFX beam = null;
            while (s_beamPool.Count > 0 && beam == null)
            {
                beam = s_beamPool.Pop();
            }

            if (beam == null)
            {
                GameObject obj = new GameObject("Pooled_AlienLaserBeam");
                obj.transform.SetParent(CombatVfxPoolRoot.GetParent(), false);
                beam = obj.AddComponent<AlienLaserBeamVFX>();
                beam.BuildVisuals();
            }

            Vector3 startPos = (muzzleTransform != null && muzzleTransform.gameObject.activeInHierarchy)
                ? muzzleTransform.position
                : fallbackStartPos;

            beam.m_muzzleTransform = muzzleTransform;
            beam.m_fallbackStartPos = startPos;
            beam.m_endPos = endPoint;
            beam.m_elapsed = 0f;
            beam.m_isActive = true;
            beam.gameObject.SetActive(true);
            beam.UpdateBeamVisuals(0f);

            // Luncurkan proyektil tracer 3D bersamaan agar arah tembakan selalu terbaca jelas
            AlienLaserTracerBolt.Spawn(startPos, endPoint);

            if (hasHit)
            {
                Vector3 safeNormal = hitNormal.sqrMagnitude > 0.0001f
                    ? hitNormal.normalized
                    : -(endPoint - startPos).normalized;
                AlienLaserImpactVFX.Spawn(endPoint, safeNormal);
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
            m_coreLine = CreateLineRenderer(coreObj, beamMat, k_CoreBaseWidth);

            GameObject sheathObj = new GameObject("Beam_Sheath");
            sheathObj.transform.SetParent(transform, false);
            m_sheathLine = CreateLineRenderer(sheathObj, beamMat, k_SheathBaseWidth);

            m_coreGradient = new Gradient();
            m_coreAlphaKeys = new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.8f),
                new GradientAlphaKey(0.92f, 1f)
            };
            m_coreGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.68f, 0.99f, 1.0f), 0.35f),
                    new GradientColorKey(new Color(1.0f, 0.82f, 0.96f), 1f)
                },
                m_coreAlphaKeys
            );

            m_sheathGradient = new Gradient();
            m_sheathAlphaKeys = new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.92f, 0.55f),
                new GradientAlphaKey(0.80f, 1f)
            };
            m_sheathGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.18f, 0.96f, 1.0f), 0f),
                    new GradientColorKey(new Color(0.62f, 0.52f, 1.0f), 0.45f),
                    new GradientColorKey(new Color(1.0f, 0.24f, 0.78f), 1f)
                },
                m_sheathAlphaKeys
            );

            m_coreLine.colorGradient = m_coreGradient;
            m_sheathLine.colorGradient = m_sheathGradient;
        }

        private void UpdateBeamVisuals(float t)
        {
            Vector3 startPos = (m_muzzleTransform != null && m_muzzleTransform.gameObject.activeInHierarchy)
                ? m_muzzleTransform.position
                : m_fallbackStartPos;

            // Mulai pada lebar 100% di Frame 0 agar kilatan laser langsung tegas
            float clampedT = Mathf.Clamp01(t);
            float shimmer = 1f + 0.14f * Mathf.Sin(m_elapsed * 210f);
            float envelope = Mathf.Pow(1f - clampedT, 1.45f) * shimmer;
            float alpha = Mathf.Pow(1f - clampedT, 1.15f);

            if (m_coreLine != null)
            {
                m_coreLine.SetPosition(0, startPos);
                m_coreLine.SetPosition(1, m_endPos);
                m_coreLine.startWidth = k_CoreBaseWidth * envelope;
                m_coreLine.endWidth = k_CoreBaseWidth * 0.80f * envelope;

                m_coreAlphaKeys[0].alpha = alpha;
                m_coreAlphaKeys[1].alpha = alpha;
                m_coreAlphaKeys[2].alpha = alpha * 0.90f;
                m_coreGradient.SetKeys(m_coreGradient.colorKeys, m_coreAlphaKeys);
                m_coreLine.colorGradient = m_coreGradient;
            }

            if (m_sheathLine != null)
            {
                m_sheathLine.SetPosition(0, startPos);
                m_sheathLine.SetPosition(1, m_endPos);
                m_sheathLine.startWidth = k_SheathBaseWidth * envelope;
                m_sheathLine.endWidth = k_SheathBaseWidth * 0.82f * envelope;

                m_sheathAlphaKeys[0].alpha = alpha;
                m_sheathAlphaKeys[1].alpha = alpha * 0.92f;
                m_sheathAlphaKeys[2].alpha = alpha * 0.80f;
                m_sheathGradient.SetKeys(m_sheathGradient.colorKeys, m_sheathAlphaKeys);
                m_sheathLine.colorGradient = m_sheathGradient;
            }
        }

        private void ReturnToPool()
        {
            m_isActive = false;
            m_muzzleTransform = null;
            CombatVfxPoolRoot.ReturnOrDestroy(s_beamPool, this, k_MaxPoolSize);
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
    }
}
