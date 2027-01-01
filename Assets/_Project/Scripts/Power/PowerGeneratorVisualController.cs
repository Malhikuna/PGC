using UnityEngine;

namespace SpaceDorr.Power
{
    /// <summary>
    /// Pengontrol visual untuk model 3D Power Generator:
    /// - Memutar drum plasma horizontal (Generator_CoreRotor) saat jaringan listrik operasional.
    /// - Melambat hingga berhenti saat Total Power Failure (Generator Damaged).
    /// - Mengubah warna lampu status (Generator_StatusBeacon) lewat MaterialPropertyBlock (nol alokasi material).
    /// </summary>
    public class PowerGeneratorVisualController : MonoBehaviour
    {
        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        private static readonly Color s_colorOperational = new Color(0.25f, 0.94f, 0.78f);
        private static readonly Color s_colorDamaged = new Color(0.95f, 0.22f, 0.22f);

        [Header("Referensi Sub-Mesh")]
        [SerializeField] private Transform m_coreRotorTransform;
        [SerializeField] private Renderer m_statusLampRenderer;

        [Header("Parameter Animasi")]
        [SerializeField] private float m_maxSpinSpeed = 135f;
        [SerializeField] private float m_spinAccel = 220f;
        [SerializeField] private float m_emissionIntensityOperational = 2.6f;
        [SerializeField] private float m_emissionIntensityDamaged = 3.2f;

        private float m_currentSpinSpeed;
        private MaterialPropertyBlock m_propBlock;

        private void Awake()
        {
            m_propBlock = new MaterialPropertyBlock();
            m_currentSpinSpeed = m_maxSpinSpeed;
        }

        private void Start()
        {
            UpdateStatusLamp(IsOperational());
        }

        private void Update()
        {
            bool operational = IsOperational();
            float targetSpeed = operational ? m_maxSpinSpeed : 0f;
            m_currentSpinSpeed = Mathf.MoveTowards(m_currentSpinSpeed, targetSpeed, m_spinAccel * Time.deltaTime);

            if (m_coreRotorTransform != null && m_currentSpinSpeed > 0.01f)
            {
                m_coreRotorTransform.Rotate(Vector3.right, m_currentSpinSpeed * Time.deltaTime, Space.Self);
            }

            UpdateStatusLamp(operational);
        }

        private bool IsOperational()
        {
            if (PowerGridManager.Instance == null) return true;
            return !PowerGridManager.Instance.IsTotalPowerFailure;
        }

        private void UpdateStatusLamp(bool operational)
        {
            if (m_statusLampRenderer == null) return;
            if (m_propBlock == null) m_propBlock = new MaterialPropertyBlock();

            Color lampColor = operational ? s_colorOperational : s_colorDamaged;
            float intensity = operational ? m_emissionIntensityOperational : (Mathf.Sin(Time.unscaledTime * 6f) * 0.45f + 0.55f) * m_emissionIntensityDamaged;

            m_statusLampRenderer.GetPropertyBlock(m_propBlock);
            m_propBlock.SetColor(s_propBaseColor, lampColor);
            m_propBlock.SetColor(s_propColor, lampColor);
            m_propBlock.SetColor(s_propEmissionColor, lampColor * intensity);
            m_statusLampRenderer.SetPropertyBlock(m_propBlock);
        }

        /// <summary>Konfigurasi referensi sub-mesh oleh Editor Builder.</summary>
        public void EditorConfigure(Transform coreRotor, Renderer statusLamp)
        {
            m_coreRotorTransform = coreRotor;
            m_statusLampRenderer = statusLamp;
        }
    }
}
