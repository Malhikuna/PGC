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

        private static readonly Stack<AlienLaserBeamVFX> s_beamPool = new Stack<AlienLaserBeamVFX>(24);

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
            gameObject.SetActive(false);
            s_beamPool.Push(this);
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

        private static void SpawnImpactBurst(Vector3 point, Vector3 normal)
        {
            GameObject impactObj = new GameObject("AlienLaserImpactVFX");
            impactObj.transform.position = point + normal * 0.025f;
            impactObj.transform.rotation = Quaternion.LookRotation(normal);

            // 1. Kilatan bintang starburst
            ParticleSystem flare = CreateOneShotPS(impactObj.transform, "PS_ImpactFlare", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
            var fMain = flare.main;
            fMain.startLifetime = 0.15f;
            fMain.startSpeed = 0f;
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.65f, 0.95f);
            fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fMain.maxParticles = 4;
            var fEm = flare.emission;
            fEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 2) });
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

            // 2. Cincin gelombang kejut kecil
            ParticleSystem ring = CreateOneShotPS(impactObj.transform, "PS_ImpactRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
            var rMain = ring.main;
            rMain.startLifetime = 0.22f;
            rMain.startSpeed = 0f;
            rMain.startSize = 0.85f;
            rMain.maxParticles = 2;
            var rEm = ring.emission;
            rEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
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

            // 3. 14 percikan pantulan terarah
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
            var sEm = sparks.emission;
            sEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 14) });
            var sCol = sparks.colorOverLifetime;
            sCol.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.78f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            sCol.color = sGrad;
            sparks.Play();

            // 4. Kilatan cahaya dinamis titik tumbukan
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
}
