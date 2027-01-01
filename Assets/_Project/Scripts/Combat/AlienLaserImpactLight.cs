using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Kilatan point light singkat yang memudar cepat pada titik tumbukan laser alien.
    /// </summary>
    public class AlienLaserImpactLight : MonoBehaviour
    {
        private Light m_pointLight;
        private float m_startIntensity;
        private float m_duration;
        private float m_elapsed;

        private void Update()
        {
            if (m_pointLight == null) return;
            m_elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(m_elapsed / m_duration);
            m_pointLight.intensity = m_startIntensity * (1f - t) * (1f - t);
        }

        /// <summary>
        /// Menginisialisasi warna, intensitas, jangkauan, dan durasi cahaya kilat.
        /// </summary>
        public void Init(Color color, float intensity, float range, float lifetime)
        {
            if (m_pointLight == null)
            {
                m_pointLight = gameObject.AddComponent<Light>();
                m_pointLight.type = LightType.Point;
                m_pointLight.shadows = LightShadows.None;
            }

            m_pointLight.enabled = true;
            m_pointLight.color = color;
            m_pointLight.intensity = intensity;
            m_pointLight.range = range;
            m_startIntensity = intensity;
            m_duration = Mathf.Max(0.02f, lifetime);
            m_elapsed = 0f;
        }

        /// <summary>
        /// Mematikan cahaya sementara saat objek dikembalikan ke pool.
        /// </summary>
        public void ResetLight()
        {
            if (m_pointLight != null)
            {
                m_pointLight.intensity = 0f;
                m_pointLight.enabled = false;
            }
            m_elapsed = 0f;
        }
    }
}
