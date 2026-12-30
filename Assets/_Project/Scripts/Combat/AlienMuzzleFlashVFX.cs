using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Efek muzzle flash persisten tanpa alokasi ulang yang menempel pada Transform ujung laras senjata 1st-person.
    /// </summary>
    public class AlienMuzzleFlashVFX : MonoBehaviour
    {
        private ParticleSystem m_flarePS;
        private ParticleSystem m_ringPS;
        private ParticleSystem m_sparksPS;
        private bool m_isInitialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Menyiapkan sistem partikel flare, cincin kejut, dan percikan laras bila belum dibuat.
        /// </summary>
        public void EnsureInitialized()
        {
            if (m_isInitialized) return;
            m_isInitialized = true;

            // 1. Starburst muzzle flare (Local space agar mengikuti gerak laras)
            m_flarePS = CreatePS("PS_MuzzleFlare", SpaceshipVFXTextures.AdditiveFlareMat, ParticleSystemRenderMode.Billboard, ParticleSystemSimulationSpace.Local);
            var fMain = m_flarePS.main;
            fMain.startLifetime = 0.085f;
            fMain.startSpeed = 0f;
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.40f);
            fMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 1.0f, 1.0f, 1f),
                new Color(1.0f, 0.45f, 0.88f, 1f)
            );
            fMain.maxParticles = 6;
            var fSol = m_flarePS.sizeOverLifetime;
            fSol.enabled = true;
            fSol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0f)));
            var fCol = m_flarePS.colorOverLifetime;
            fCol.enabled = true;
            Gradient fGrad = new Gradient();
            fGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.28f, 0.82f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            fCol.color = fGrad;

            // 2. Cincin kejut laras (Local space)
            m_ringPS = CreatePS("PS_MuzzleRing", SpaceshipVFXTextures.AdditiveRingMat, ParticleSystemRenderMode.Billboard, ParticleSystemSimulationSpace.Local);
            var rMain = m_ringPS.main;
            rMain.startLifetime = 0.11f;
            rMain.startSpeed = 0f;
            rMain.startSize = 0.34f;
            rMain.maxParticles = 4;
            var rSol = m_ringPS.sizeOverLifetime;
            rSol.enabled = true;
            rSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1.0f));
            var rCol = m_ringPS.colorOverLifetime;
            rCol.enabled = true;
            Gradient rGrad = new Gradient();
            rGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.28f, 0.98f, 1.0f), 0f), new GradientColorKey(new Color(1.0f, 0.28f, 0.80f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            rCol.color = rGrad;

            // 3. Percikan arah depan (World space agar tertinggal alami saat kamera berputar)
            m_sparksPS = CreatePS("PS_MuzzleSparks", SpaceshipVFXTextures.AdditiveStreakMat, ParticleSystemRenderMode.Stretch, ParticleSystemSimulationSpace.World);
            var sRend = m_sparksPS.GetComponent<ParticleSystemRenderer>();
            sRend.lengthScale = 3.2f;
            sRend.velocityScale = 0.05f;
            var sMain = m_sparksPS.main;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.32f, 0.98f, 1.0f, 1f),
                new Color(1.0f, 0.34f, 0.82f, 1f)
            );
            sMain.maxParticles = 32;
            var sShape = m_sparksPS.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Cone;
            sShape.angle = 20f;
            sShape.radius = 0.02f;
            var sCol = m_sparksPS.colorOverLifetime;
            sCol.enabled = true;
            sCol.color = rGrad;
        }

        /// <summary>
        /// Memicu satu semburan kilatan laras saat senjata ditembakkan.
        /// </summary>
        public void TriggerFlash()
        {
            EnsureInitialized();
            if (m_flarePS != null) m_flarePS.Emit(2);
            if (m_ringPS != null) m_ringPS.Emit(1);
            if (m_sparksPS != null) m_sparksPS.Emit(10);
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
}
