using UnityEngine;

namespace SpaceDorr.Building
{
    public enum FacilityCategory
    {
        Core,
        Mining,
        Power,
        Expansion,
        Defense,
        Interface
    }

    public enum FacilityTier
    {
        Standard,
        Large
    }

    public enum PowerPriority
    {
        Critical = 0,
        High = 1,
        Normal = 2
    }

    public enum FacilityOperationalState
    {
        Operational,
        Damaged
    }

    /// <summary>
    /// Definisi statis satu jenis fasilitas markas (footprint, biaya, rate mining, konsumsi daya, durasi repair).
    /// </summary>
    [CreateAssetMenu(fileName = "Facility_New", menuName = "Space Dorr/Data/Facility Definition")]
    public class FacilityDefinitionSO : ScriptableObject
    {
        [Header("Identitas & Kategori")]
        [SerializeField] private string m_facilityId = "facility_id";
        [SerializeField] private string m_displayName = "New Facility";
        [SerializeField] private FacilityCategory m_category = FacilityCategory.Mining;
        [SerializeField] private FacilityTier m_tier = FacilityTier.Standard;

        [Header("Grid & Ekonomi")]
        [SerializeField] private Vector2Int m_footprintSize = Vector2Int.one;
        [SerializeField] private int m_buildCostCredits = 150;
        [SerializeField] private float m_baseMiningRatePerSecond;
        [SerializeField] private bool m_canBeDemolished = true;

        [Header("Daya & Perbaikan")]
        [SerializeField] private int m_powerConsumption = 20;
        [SerializeField] private PowerPriority m_defaultPowerPriority = PowerPriority.Normal;
        [SerializeField] private bool m_isPriorityPlayerAdjustable = true;
        [SerializeField] private float m_repairDurationSeconds = 10f;

        [Header("Referensi Visual & Prefab")]
        [SerializeField] private GameObject m_prefab;
        [SerializeField] private GameObject m_ghostPrefab;
        [SerializeField] private Sprite m_icon;

        public string FacilityId => m_facilityId;
        public string DisplayName => m_displayName;
        public FacilityCategory Category => m_category;
        public FacilityTier Tier => m_tier;
        public Vector2Int FootprintSize => m_footprintSize;
        public int BuildCostCredits => m_buildCostCredits;
        public float BaseMiningRatePerSecond => m_baseMiningRatePerSecond;
        public bool CanBeDemolished => m_canBeDemolished;
        public int PowerConsumption => m_powerConsumption;
        public PowerPriority DefaultPowerPriority => m_defaultPowerPriority;
        public bool IsPriorityPlayerAdjustable => m_isPriorityPlayerAdjustable;
        public float RepairDurationSeconds => m_repairDurationSeconds;
        public GameObject Prefab => m_prefab;
        public GameObject GhostPrefab => m_ghostPrefab;
        public Sprite Icon => m_icon;

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus tool Editor generator.</summary>
        public void EditorConfigure(
            string facilityId,
            string displayName,
            FacilityCategory category,
            FacilityTier tier,
            Vector2Int footprintSize,
            int buildCostCredits,
            float baseMiningRatePerSecond,
            bool canBeDemolished,
            int powerConsumption,
            PowerPriority defaultPowerPriority,
            bool isPriorityPlayerAdjustable,
            float repairDurationSeconds)
        {
            m_facilityId = facilityId;
            m_displayName = displayName;
            m_category = category;
            m_tier = tier;
            m_footprintSize = footprintSize;
            m_buildCostCredits = buildCostCredits;
            m_baseMiningRatePerSecond = baseMiningRatePerSecond;
            m_canBeDemolished = canBeDemolished;
            m_powerConsumption = powerConsumption;
            m_defaultPowerPriority = defaultPowerPriority;
            m_isPriorityPlayerAdjustable = isPriorityPlayerAdjustable;
            m_repairDurationSeconds = repairDurationSeconds;
        }
#endif
    }
}
