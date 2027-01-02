using UnityEngine;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Power;
using SpaceDorr.Progression;

namespace SpaceDorr.Mining
{
    /// <summary>
    /// Komponen runtime untuk satu unit fasilitas tambang (Standard 1x1 atau Large 2x2).
    /// Terhubung ke PowerGridManager sebagai IPowerConsumer dan ke MiningManager untuk produksi
    /// Direct-to-Storage menuju CentralStorage.
    /// </summary>
    public class MiningFacility : MonoBehaviour, IPowerConsumer
    {
        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        [Header("Konfigurasi Statis (SO)")]
        [SerializeField] private FacilityDefinitionSO m_definition;
        [SerializeField] private UpgradeTrackSO m_individualUpgradeTrack;

        [Header("Identitas & State Runtime")]
        [SerializeField] private string m_instanceId = "drill_01";
        [SerializeField] private string m_displayLabel = "DRILL-01";
        [SerializeField] private int m_registrationOrder;
        [SerializeField] private PowerPriority m_priority = PowerPriority.Normal;
        [SerializeField] private FacilityOperationalState m_state = FacilityOperationalState.Operational;
        [SerializeField] private int m_individualUpgradeLevel;

        [Header("Visual Feedback")]
        [SerializeField] private Transform m_rotatingDrillVisual;
        [SerializeField] private Renderer m_statusLampRenderer;

        private bool m_isPowered;
        private bool m_isConversionPaused;
        private bool m_registeredWithMining;
        private bool m_registeredWithPower;
        private MaterialPropertyBlock m_propBlock;

        public FacilityDefinitionSO Definition => m_definition;
        public UpgradeTrackSO IndividualUpgradeTrack => m_individualUpgradeTrack;
        public string InstanceId => m_instanceId;
        public string DisplayLabel => m_displayLabel;
        public int IndividualUpgradeLevel => m_individualUpgradeLevel;
        public FacilityOperationalState State => m_state;
        public bool IsOperational => m_state == FacilityOperationalState.Operational;
        public bool IsConversionPaused => m_isConversionPaused;

        // IPowerConsumer
        public string ConsumerId => m_instanceId;
        public PowerPriority Priority => m_priority;
        public int RegistrationOrder => m_registrationOrder;
        public bool RequiresPower => IsOperational && !m_isConversionPaused;
        public bool IsPowered => m_isPowered;

        public int PowerDraw
        {
            get
            {
                int baseDraw = m_definition != null ? m_definition.PowerConsumption : 20;
                float reduction = MiningManager.Instance != null ? MiningManager.Instance.GlobalPowerReduction : 0f;
                return Mathf.Max(1, Mathf.RoundToInt(baseDraw * Mathf.Clamp(1f - reduction, 0.25f, 1f)));
            }
        }

        /// <summary>
        /// Laju produksi efektif per detik (memperhitungkan daya, status kerusakan, penyimpanan penuh,
        /// bonus teknologi global, dan level upgrade individual).
        /// </summary>
        public float CurrentEffectiveRate
        {
            get
            {
                if (!IsOperational || m_isConversionPaused || !m_isPowered || m_definition == null) return 0f;
                if (CentralStorage.Instance != null && CentralStorage.Instance.IsFull) return 0f;

                float baseRate = m_definition.BaseMiningRatePerSecond;
                float globalBonus = MiningManager.Instance != null ? MiningManager.Instance.GlobalRateBonus : 0f;
                float individualBonus = m_individualUpgradeTrack != null
                    ? m_individualUpgradeTrack.GetBonusAtLevel(m_individualUpgradeLevel)
                    : 0f;

                return baseRate * (1f + globalBonus) * (1f + individualBonus);
            }
        }

        /// <summary>Ringkasan status singkat untuk Management UI.</summary>
        public string GetStatusText()
        {
            if (!IsOperational) return "DAMAGED";
            if (m_isConversionPaused) return "CONVERTING";
            if (!m_isPowered) return "NO POWER";
            if (CentralStorage.Instance != null && CentralStorage.Instance.IsFull) return "STORAGE FULL";
            return "PRODUCING";
        }

        private void Awake()
        {
            m_propBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            TryRegisterManagers();
        }

        private void Start()
        {
            TryRegisterManagers();
            UpdateStatusLamp();
        }

        private void OnDisable()
        {
            if (m_registeredWithMining && MiningManager.Instance != null)
            {
                MiningManager.Instance.UnregisterFacility(this);
            }
            if (m_registeredWithPower && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.UnregisterConsumer(this);
            }
            m_registeredWithMining = false;
            m_registeredWithPower = false;
        }

        private void Update()
        {
            if (!m_registeredWithMining || !m_registeredWithPower)
            {
                TryRegisterManagers();
            }

            if (m_rotatingDrillVisual != null && CurrentEffectiveRate > 0f)
            {
                m_rotatingDrillVisual.Rotate(Vector3.up, 140f * Time.deltaTime, Space.Self);
            }

            UpdateStatusLamp();
        }

        public void SetPowered(bool powered)
        {
            m_isPowered = powered;
            UpdateStatusLamp();
        }

        /// <summary>Memutar prioritas daya fasilitas (Critical -> High -> Normal -> Critical).</summary>
        public void CyclePowerPriority()
        {
            if (m_definition != null && !m_definition.IsPriorityPlayerAdjustable) return;

            switch (m_priority)
            {
                case PowerPriority.Critical:
                    m_priority = PowerPriority.High;
                    break;
                case PowerPriority.High:
                    m_priority = PowerPriority.Normal;
                    break;
                default:
                    m_priority = PowerPriority.Critical;
                    break;
            }

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            GameEvents.RaiseFacilityStateChanged(m_instanceId, IsOperational);
        }

        /// <summary>Meningkatkan level efisiensi individual fasilitas menggunakan Credits.</summary>
        public bool TryUpgradeIndividual()
        {
            if (m_individualUpgradeTrack == null || EconomyManager.Instance == null)
            {
                return false;
            }

            int cost = m_individualUpgradeTrack.GetCostForNextLevel(m_individualUpgradeLevel);
            if (cost < 0 || !EconomyManager.Instance.TrySpendCredits(cost))
            {
                return false;
            }

            m_individualUpgradeLevel++;
            PlacedFacility placed = GetComponent<PlacedFacility>();
            if (placed != null)
            {
                placed.RecordIndividualUpgradeSpent(cost);
            }
            GameEvents.RaiseFacilityStateChanged(m_instanceId, IsOperational);
            return true;
        }

        /// <summary>Menjeda/melanjutkan produksi &amp; konsumsi daya saat konversi Standard -> Large berjalan.</summary>
        public void SetConversionPaused(bool paused)
        {
            if (m_isConversionPaused == paused) return;
            m_isConversionPaused = paused;
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            UpdateStatusLamp();
            GameEvents.RaiseFacilityStateChanged(m_instanceId, IsOperational);
        }

        /// <summary>Inisialisasi runtime saat fasilitas tambang baru dibangun dari GridBuildingManager.</summary>
        public void ConfigureRuntime(
            FacilityDefinitionSO definition,
            UpgradeTrackSO individualUpgradeTrack,
            string instanceId,
            string displayLabel,
            int registrationOrder,
            Transform rotatingDrillVisual,
            Renderer statusLampRenderer)
        {
            m_definition = definition;
            m_individualUpgradeTrack = individualUpgradeTrack;
            m_instanceId = instanceId;
            m_displayLabel = displayLabel;
            m_registrationOrder = registrationOrder;
            m_priority = definition != null ? definition.DefaultPowerPriority : PowerPriority.Normal;
            m_state = FacilityOperationalState.Operational;
            m_isConversionPaused = false;
            m_rotatingDrillVisual = rotatingDrillVisual;
            m_statusLampRenderer = statusLampRenderer;
            TryRegisterManagers();
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            UpdateStatusLamp();
        }

        /// <summary>Menerapkan definisi &amp; visual baru setelah konversi Standard -> Large selesai.</summary>
        public void ApplyConvertedDefinition(
            FacilityDefinitionSO newDefinition,
            Transform newRotatingVisual,
            Renderer newLampRenderer)
        {
            m_definition = newDefinition;
            m_rotatingDrillVisual = newRotatingVisual;
            m_statusLampRenderer = newLampRenderer;
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            UpdateStatusLamp();
        }

        /// <summary>Mengubah status biner fasilitas (Operational / Damaged) sesuai GDD §5.5.</summary>
        public void SetState(FacilityOperationalState state)
        {
            if (m_state == state) return;
            m_state = state;

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            UpdateStatusLamp();
            GameEvents.RaiseFacilityStateChanged(m_instanceId, IsOperational);
        }

        private void TryRegisterManagers()
        {
            if (!m_registeredWithMining && MiningManager.Instance != null)
            {
                MiningManager.Instance.RegisterFacility(this);
                m_registeredWithMining = true;
            }
            if (!m_registeredWithPower && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.RegisterConsumer(this);
                m_registeredWithPower = true;
            }
        }

        private void UpdateStatusLamp()
        {
            if (m_statusLampRenderer == null) return;
            if (m_propBlock == null) m_propBlock = new MaterialPropertyBlock();

            Color lampColor;
            if (!IsOperational)
            {
                lampColor = new Color(0.95f, 0.22f, 0.22f); // Merah = Damaged
            }
            else if (m_isConversionPaused || !m_isPowered || (CentralStorage.Instance != null && CentralStorage.Instance.IsFull))
            {
                lampColor = new Color(1.0f, 0.72f, 0.18f); // Amber = No Power / Storage Full
            }
            else
            {
                lampColor = new Color(0.24f, 0.94f, 0.76f); // Cyan-Hijau = Producing
            }

            m_statusLampRenderer.GetPropertyBlock(m_propBlock);
            m_propBlock.SetColor(s_propBaseColor, lampColor);
            m_propBlock.SetColor(s_propColor, lampColor);
            m_propBlock.SetColor(s_propEmissionColor, lampColor * 2.2f);
            m_statusLampRenderer.SetPropertyBlock(m_propBlock);
        }

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus Editor scene builder.</summary>
        public void EditorConfigure(
            FacilityDefinitionSO definition,
            UpgradeTrackSO individualUpgradeTrack,
            string instanceId,
            string displayLabel,
            int registrationOrder,
            PowerPriority priority,
            Transform rotatingDrillVisual,
            Renderer statusLampRenderer)
        {
            m_definition = definition;
            m_individualUpgradeTrack = individualUpgradeTrack;
            m_instanceId = instanceId;
            m_displayLabel = displayLabel;
            m_registrationOrder = registrationOrder;
            m_priority = priority;
            m_rotatingDrillVisual = rotatingDrillVisual;
            m_statusLampRenderer = statusLampRenderer;
        }
#endif
    }
}
