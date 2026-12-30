using UnityEngine;

namespace SpaceDorr.Building
{
    public enum AsteroidAreaType
    {
        Surface,
        Underground
    }

    public enum ZoneSizeCategory
    {
        Small,
        Medium,
        Large
    }

    /// <summary>
    /// Definisi statis satu Expansion Zone di asteroid (layout grid, batas slot Mining Facility,
    /// biaya/durasi/daya Automated Excavation, serta identitas mineral kosmetik).
    /// Sesuai GDD §3.5: deposit bersifat Infinite Deposit — tidak habis saat ditambang.
    /// </summary>
    [CreateAssetMenu(fileName = "Zone_New", menuName = "Space Dorr/Data/Expansion Zone Config")]
    public class ExpansionZoneConfigSO : ScriptableObject
    {
        [Header("Identitas Zona")]
        [SerializeField] private string m_zoneId = "zone_id";
        [SerializeField] private string m_displayName = "Expansion Zone";
        [SerializeField] private AsteroidAreaType m_areaType = AsteroidAreaType.Surface;
        [SerializeField] private ZoneSizeCategory m_sizeCategory = ZoneSizeCategory.Small;
        [SerializeField] private bool m_startsUnlocked;

        [Header("Kapasitas Grid & Slot (Fixed Categories)")]
        [SerializeField] private Vector2Int m_gridDimensions = new Vector2Int(6, 6);
        [SerializeField] private int m_maxMiningFacilitySlots = 2;
        [Tooltip("Metadata karakteristik kapasitas zona (GDD §3.5). Deposit tetap Infinite Deposit.")]
        [SerializeField] private string m_zoneDepositCapacityLabel = "Standard Infinite Vein";

        [Header("Automated Excavation (Credits + Time + Power)")]
        [SerializeField] private int m_excavationCostCredits = 400;
        [SerializeField] private float m_excavationDurationSeconds = 45f;
        [SerializeField] private int m_excavationPowerDraw = 25;

        [Header("Distribusi Mineral Kosmetik (Hybrid Zones)")]
        [SerializeField] private MineralVisualSO m_primaryMineral;
        [SerializeField] private MineralVisualSO[] m_bonusMineralPool;

        [Header("Prefab Zona")]
        [SerializeField] private GameObject m_zonePrefab;

        public string ZoneId => m_zoneId;
        public string DisplayName => m_displayName;
        public AsteroidAreaType AreaType => m_areaType;
        public ZoneSizeCategory SizeCategory => m_sizeCategory;
        public bool StartsUnlocked => m_startsUnlocked;
        public Vector2Int GridDimensions => m_gridDimensions;
        public int MaxMiningFacilitySlots => m_maxMiningFacilitySlots;
        public string ZoneDepositCapacityLabel => m_zoneDepositCapacityLabel;
        public int ExcavationCostCredits => m_excavationCostCredits;
        public float ExcavationDurationSeconds => m_excavationDurationSeconds;
        public int ExcavationPowerDraw => m_excavationPowerDraw;
        public MineralVisualSO PrimaryMineral => m_primaryMineral;
        public MineralVisualSO[] BonusMineralPool => m_bonusMineralPool;
        public GameObject ZonePrefab => m_zonePrefab;

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus tool Editor generator.</summary>
        public void EditorConfigure(
            string zoneId,
            string displayName,
            AsteroidAreaType areaType,
            ZoneSizeCategory sizeCategory,
            bool startsUnlocked,
            Vector2Int gridDimensions,
            int maxMiningFacilitySlots,
            string zoneDepositCapacityLabel,
            int excavationCostCredits,
            float excavationDurationSeconds,
            int excavationPowerDraw,
            MineralVisualSO primaryMineral,
            MineralVisualSO[] bonusMineralPool)
        {
            m_zoneId = zoneId;
            m_displayName = displayName;
            m_areaType = areaType;
            m_sizeCategory = sizeCategory;
            m_startsUnlocked = startsUnlocked;
            m_gridDimensions = gridDimensions;
            m_maxMiningFacilitySlots = maxMiningFacilitySlots;
            m_zoneDepositCapacityLabel = zoneDepositCapacityLabel;
            m_excavationCostCredits = excavationCostCredits;
            m_excavationDurationSeconds = excavationDurationSeconds;
            m_excavationPowerDraw = excavationPowerDraw;
            m_primaryMineral = primaryMineral;
            m_bonusMineralPool = bonusMineralPool;
        }
#endif
    }
}
