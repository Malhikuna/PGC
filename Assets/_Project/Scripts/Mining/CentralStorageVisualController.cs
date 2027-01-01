using UnityEngine;

namespace SpaceDorr.Mining
{
    /// <summary>
    /// Pengontrol visual untuk model 3D Central Storage:
    /// - Mengubah tinggi bar indikator isi (Storage_FillGauge) secara real-time mengikuti Rasio kapasitas mineral.
    /// - Mengubah warna gauge &amp; lampu status (Storage_StatusBeacon) menjadi amber saat hampir/sudah penuh.
    /// - Menggunakan MaterialPropertyBlock agar nol alokasi instance material saat runtime.
    /// </summary>
    public class CentralStorageVisualController : MonoBehaviour
    {
        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        private static readonly Color s_colorNormal = new Color(0.18f, 0.90f, 0.96f);
        private static readonly Color s_colorBeaconNormal = new Color(0.25f, 0.94f, 0.78f);
        private static readonly Color s_colorFull = new Color(0.98f, 0.68f, 0.16f);

        [Header("Referensi Sub-Mesh")]
        [SerializeField] private Transform m_fillGaugeTransform;
        [SerializeField] private Renderer m_fillGaugeRenderer;
        [SerializeField] private Renderer m_statusLampRenderer;

        [Header("Parameter Visual")]
        [SerializeField] private float m_minFillScaleY = 0.04f;
        [SerializeField] private float m_lerpSpeed = 6f;
        [SerializeField] private float m_nearFullThreshold = 0.9f;

        private float m_displayedFill = 0.04f;
        private Vector3 m_baseGaugeScale = Vector3.one;
        private MaterialPropertyBlock m_propBlock;

        private void Awake()
        {
            m_propBlock = new MaterialPropertyBlock();
            if (m_fillGaugeTransform != null)
            {
                m_baseGaugeScale = m_fillGaugeTransform.localScale;
            }
        }

        private void Start()
        {
            float targetRatio = GetFillRatio(out bool isAlert);
            m_displayedFill = Mathf.Clamp(targetRatio, m_minFillScaleY, 1f);
            ApplyGaugeVisual(m_displayedFill, isAlert);
        }

        private void Update()
        {
            float targetRatio = GetFillRatio(out bool isAlert);
            float clampedTarget = Mathf.Clamp(targetRatio, m_minFillScaleY, 1f);
            m_displayedFill = Mathf.Lerp(m_displayedFill, clampedTarget, 1f - Mathf.Exp(-m_lerpSpeed * Time.deltaTime));
            ApplyGaugeVisual(m_displayedFill, isAlert);
        }

        private float GetFillRatio(out bool isAlert)
        {
            if (CentralStorage.Instance == null)
            {
                isAlert = false;
                return 0.55f;
            }

            int maxCap = Mathf.Max(1, CentralStorage.Instance.MaxCapacity);
            float ratio = Mathf.Clamp01((float)CentralStorage.Instance.CurrentMinerals / maxCap);
            isAlert = CentralStorage.Instance.IsFull || ratio >= m_nearFullThreshold;
            return ratio;
        }

        private void ApplyGaugeVisual(float fillScaleY, bool isAlert)
        {
            if (m_fillGaugeTransform != null)
            {
                m_fillGaugeTransform.localScale = new Vector3(
                    m_baseGaugeScale.x,
                    m_baseGaugeScale.y * fillScaleY,
                    m_baseGaugeScale.z);
            }

            Color gaugeColor = isAlert ? s_colorFull : s_colorNormal;
            Color beaconColor = isAlert ? s_colorFull : s_colorBeaconNormal;
            float gaugeIntensity = isAlert ? 3.1f : 2.5f;
            float beaconIntensity = isAlert ? 3.0f : 2.4f;

            ApplyRendererColor(m_fillGaugeRenderer, gaugeColor, gaugeIntensity);
            ApplyRendererColor(m_statusLampRenderer, beaconColor, beaconIntensity);
        }

        private void ApplyRendererColor(Renderer targetRenderer, Color color, float emissionIntensity)
        {
            if (targetRenderer == null) return;
            if (m_propBlock == null) m_propBlock = new MaterialPropertyBlock();

            targetRenderer.GetPropertyBlock(m_propBlock);
            m_propBlock.SetColor(s_propBaseColor, color);
            m_propBlock.SetColor(s_propColor, color);
            m_propBlock.SetColor(s_propEmissionColor, color * emissionIntensity);
            targetRenderer.SetPropertyBlock(m_propBlock);
        }

        /// <summary>Konfigurasi referensi sub-mesh oleh Editor Builder.</summary>
        public void EditorConfigure(Transform fillGauge, Renderer fillGaugeRenderer, Renderer statusLamp)
        {
            m_fillGaugeTransform = fillGauge;
            m_fillGaugeRenderer = fillGaugeRenderer;
            m_statusLampRenderer = statusLamp;
            if (m_fillGaugeTransform != null)
            {
                m_baseGaugeScale = m_fillGaugeTransform.localScale;
            }
        }
    }
}
