using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Efek tumbukan laser alien (flare, ring, sparks, dan kilatan cahaya) yang sepenuhnya di-pool
    /// agar nol alokasi GameObject/Gradient saat pertempuran.
    /// </summary>
    public class AlienLaserImpactVFX : MonoBehaviour
    {
        private const float k_ImpactLifetime = 0.42f;
        private const int k_MaxPoolSize = 24;

        private static readonly Stack<AlienLaserImpactVFX> s_impactPool = new Stack<AlienLaserImpactVFX>(k_MaxPoolSize);

        private ParticleSystem m_flarePS;
        private ParticleSystem m_ringPS;
        private ParticleSystem m_sparksPS;
        private AlienLaserImpactLight m_impactLight;
        private float m_elapsed;
        private bool m_isActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            s_impactPool.Clear();
        }

        /// <summary>
        /// Memunculkan efek tumbukan laser alien di titik dan normal permukaan target.
        /// </summary>
        public static void Spawn(Vector3 point, Vector3 normal)
        {
            AlienLaserImpactVFX impact = CombatVfxPoolRoot.PopValid(s_impactPool);
            if (impact == null)
            {
                GameObject obj = new GameObject("Pooled_AlienLaserImpact");
                obj.transform.SetParent(CombatVfxPoolRoot.GetParent(), false);
                impact = obj.AddComponent<AlienLaserImpactVFX>();
                impact.BuildVisuals();
            }

            impact.PlayAt(point, normal);
        }

        private void Update()
        {
            if (!m_isActive) return;

            m_elapsed += Time.deltaTime;
            if (m_elapsed >= k_ImpactLifetime)
            {
                ReturnToPool();
            }
        }

        private void PlayAt(Vector3 point, Vector3 normal)
        {
            Vector3 safeNormal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            transform.position = point + safeNormal * 0.025f;
            transform.rotation = Quaternion.LookRotation(safeNormal);

            m_elapsed = 0f;
            m_isActive = true;
            gameObject.SetActive(true);

            RestartParticleSystem(m_flarePS);
            RestartParticleSystem(m_ringPS);
            RestartParticleSystem(m_sparksPS);

            if (m_impactLight != null)
            {
                m_impactLight.Init(new Color(0.85f, 0.45f, 1.0f), 7f, 5.5f, 0.14f);
            }
        }

        private void ReturnToPool()
        {
            m_isActive = false;
            StopParticleSystem(m_flarePS);
            StopParticleSystem(m_ringPS);
            StopParticleSystem(m_sparksPS);

            if (m_impactLight != null)
            {
                m_impactLight.ResetLight();
            }

            CombatVfxPoolRoot.ReturnOrDestroy(s_impactPool, this, k_MaxPoolSize);
        }

        private void BuildVisuals()
        {
            // 1. Kilatan bintang starburst
            m_flarePS = CreateOneShotPS(transform, "PS_ImpactFlare", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard);
            var fMain = m_flarePS.main;
            fMain.startLifetime = 0.15f;
            fMain.startSpeed = 0f;
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.65f, 0.95f);
            fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fMain.maxParticles = 4;
            var fEm = m_flarePS.emission;
            fEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 2) });
            var fSol = m_flarePS.sizeOverLifetime;
            fSol.enabled = true;
            fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            var fCol = m_flarePS.colorOverLifetime;
            fCol.enabled = true;
            Gradient fGrad = new Gradient();
            fGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.85f, 1.0f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.78f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            fCol.color = fGrad;

            // 2. Cincin gelombang kejut kecil
            m_ringPS = CreateOneShotPS(transform, "PS_ImpactRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard);
            var rMain = m_ringPS.main;
            rMain.startLifetime = 0.22f;
            rMain.startSpeed = 0f;
            rMain.startSize = 0.85f;
            rMain.maxParticles = 2;
            var rEm = m_ringPS.emission;
            rEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
            var rSol = m_ringPS.sizeOverLifetime;
            rSol.enabled = true;
            rSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.14f, 1f, 1f));
            var rCol = m_ringPS.colorOverLifetime;
            rCol.enabled = true;
            Gradient rGrad = new Gradient();
            rGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.28f, 0.96f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.26f, 0.78f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            rCol.color = rGrad;

            // 3. 14 percikan pantulan terarah
            m_sparksPS = CreateOneShotPS(transform, "PS_ImpactSparks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch);
            var sRend = m_sparksPS.GetComponent<ParticleSystemRenderer>();
            sRend.lengthScale = 3.8f;
            sRend.velocityScale = 0.055f;
            var sMain = m_sparksPS.main;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 15f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.32f, 0.98f, 1.0f, 1f),
                new Color(1.0f, 0.30f, 0.80f, 1f)
            );
            sMain.maxParticles = 20;
            var sShape = m_sparksPS.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Cone;
            sShape.angle = 50f;
            sShape.radius = 0.05f;
            var sEm = m_sparksPS.emission;
            sEm.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 14) });
            var sCol = m_sparksPS.colorOverLifetime;
            sCol.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.78f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            sCol.color = sGrad;

            // 4. Kilatan cahaya dinamis titik tumbukan
            m_impactLight = gameObject.AddComponent<AlienLaserImpactLight>();
        }

        private static void RestartParticleSystem(ParticleSystem ps)
        {
            if (ps == null) return;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play();
        }

        private static void StopParticleSystem(ParticleSystem ps)
        {
            if (ps == null) return;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
