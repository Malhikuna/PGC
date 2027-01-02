using SpaceDorr.Core;
using UnityEngine;

namespace SpaceDorr.Building
{
    /// <summary>
    /// Menyimpan metadata grid, biaya konstruksi vs upgrade individual (untuk Separate Refund),
    /// serta status konversi Standard -> Large pada fasilitas yang ditempatkan di BuildZoneGrid.
    /// </summary>
    public class PlacedFacility : MonoBehaviour
    {
        [Header("Identitas & Definisi")]
        [SerializeField] private FacilityDefinitionSO m_definition;
        [SerializeField] private string m_instanceId = "facility_01";
        [SerializeField] private string m_displayLabel = "FACILITY-01";

        [Header("Posisi Grid")]
        [SerializeField] private BuildZoneGrid m_ownerZone;
        [SerializeField] private Vector2Int m_gridOrigin;
        [SerializeField] private Vector2Int m_occupiedSize = Vector2Int.one;
        [SerializeField] private int m_rotationSteps;

        [Header("Biaya (Separate Refund)")]
        [SerializeField] private int m_constructionCostPaid;
        [SerializeField] private int m_individualUpgradeCreditsSpent;

        [Header("Status Konversi Standard -> Large")]
        [SerializeField] private bool m_isConverting;
        [SerializeField] private float m_conversionElapsed;
        [SerializeField] private float m_conversionDuration = 120f;
        [SerializeField] private int m_conversionCostPaid;
        [SerializeField] private Vector2Int m_pendingExpandedOrigin;
        [SerializeField] private Vector2Int m_pendingExpandedSize = new Vector2Int(2, 2);
        [SerializeField] private FacilityDefinitionSO m_conversionTargetDef;

        public FacilityDefinitionSO Definition => m_definition;
        public string InstanceId => m_instanceId;
        public string DisplayLabel => m_displayLabel;
        public BuildZoneGrid OwnerZone => m_ownerZone;
        public Vector2Int GridOrigin => m_gridOrigin;
        public Vector2Int OccupiedSize => m_occupiedSize;
        public int RotationSteps => m_rotationSteps;
        public int ConstructionCostPaid => m_constructionCostPaid;
        public int IndividualUpgradeCreditsSpent => m_individualUpgradeCreditsSpent;

        public bool CanBeDemolished => m_definition != null && m_definition.CanBeDemolished;
        public bool CanDemolishNow => CanBeDemolished && !m_isConverting;
        public bool CanConvertToLarge =>
            !m_isConverting
            && m_definition != null
            && m_definition.Category == FacilityCategory.Mining
            && m_definition.Tier == FacilityTier.Standard;

        public bool IsConverting => m_isConverting;
        public float ConversionElapsed => m_conversionElapsed;
        public float ConversionDuration => m_conversionDuration;
        public int ConversionCostPaid => m_conversionCostPaid;
        public Vector2Int PendingExpandedOrigin => m_pendingExpandedOrigin;
        public Vector2Int PendingExpandedSize => m_pendingExpandedSize;
        public FacilityDefinitionSO ConversionTargetDef => m_conversionTargetDef;

        public float ConversionProgress01 =>
            m_isConverting && m_conversionDuration > 0.01f
                ? Mathf.Clamp01(m_conversionElapsed / m_conversionDuration)
                : 0f;

        /// <summary>
        /// Menghitung refund pembongkaran menggunakan aturan Separate Refund (GDD v6.2):
        /// Floor dilakukan terpisah untuk biaya konstruksi awal dan total biaya upgrade individual.
        /// </summary>
        public int CalculateDemolitionRefund()
        {
            if (EconomyManager.Instance != null)
            {
                int baseRefund = EconomyManager.Instance.CalculateDemolitionRefund(m_constructionCostPaid);
                int upgradeRefund = EconomyManager.Instance.CalculateDemolitionRefund(m_individualUpgradeCreditsSpent);
                return baseRefund + upgradeRefund;
            }

            return Mathf.FloorToInt(Mathf.Max(0, m_constructionCostPaid) * 0.5f)
                 + Mathf.FloorToInt(Mathf.Max(0, m_individualUpgradeCreditsSpent) * 0.5f);
        }

        /// <summary>Mencatat tambahan biaya upgrade individual yang sudah dibelanjakan.</summary>
        public void RecordIndividualUpgradeSpent(int amount)
        {
            if (amount <= 0) return;
            m_individualUpgradeCreditsSpent += amount;
        }

        /// <summary>Inisialisasi metadata saat fasilitas baru dibangun pemain di runtime.</summary>
        public void InitializeRuntime(
            FacilityDefinitionSO definition,
            string instanceId,
            string displayLabel,
            BuildZoneGrid ownerZone,
            Vector2Int gridOrigin,
            Vector2Int occupiedSize,
            int rotationSteps,
            int constructionCostPaid)
        {
            m_definition = definition;
            m_instanceId = instanceId;
            m_displayLabel = displayLabel;
            m_ownerZone = ownerZone;
            m_gridOrigin = gridOrigin;
            m_occupiedSize = occupiedSize;
            m_rotationSteps = ((rotationSteps % 4) + 4) % 4;
            m_constructionCostPaid = Mathf.Max(0, constructionCostPaid);
            m_individualUpgradeCreditsSpent = 0;
            ResetConversionFields();
        }

        /// <summary>Memperbarui referensi grid saat zona mereservasi area ekspansi konversi.</summary>
        public void UpdateGridFootprint(Vector2Int newOrigin, Vector2Int newSize)
        {
            m_gridOrigin = newOrigin;
            m_occupiedSize = newSize;
        }

        /// <summary>Memulai proses konversi Standard -> Large.</summary>
        public void BeginConversion(
            FacilityDefinitionSO targetDef,
            int costPaid,
            float durationSeconds,
            Vector2Int expandedOrigin,
            Vector2Int expandedSize)
        {
            m_isConverting = true;
            m_conversionElapsed = 0f;
            m_conversionDuration = Mathf.Max(1f, durationSeconds);
            m_conversionCostPaid = Mathf.Max(0, costPaid);
            m_pendingExpandedOrigin = expandedOrigin;
            m_pendingExpandedSize = expandedSize;
            m_conversionTargetDef = targetDef;
        }

        /// <summary>Memajukan timer konversi. Mengembalikan true saat konversi selesai.</summary>
        public bool TickConversion(float deltaTime)
        {
            if (!m_isConverting) return false;
            m_conversionElapsed += Mathf.Max(0f, deltaTime);
            return m_conversionElapsed >= m_conversionDuration;
        }

        /// <summary>Membatalkan proses konversi dan mereset state konversi.</summary>
        public void CancelConversion()
        {
            ResetConversionFields();
        }

        /// <summary>Menyelesaikan konversi menjadi tier Large dan menambahkan biaya konversi ke biaya konstruksi.</summary>
        public void CompleteConversion(
            FacilityDefinitionSO targetDef,
            Vector2Int newOrigin,
            Vector2Int newSize,
            int addedConstructionCost)
        {
            m_definition = targetDef;
            m_gridOrigin = newOrigin;
            m_occupiedSize = newSize;
            m_constructionCostPaid += Mathf.Max(0, addedConstructionCost);
            ResetConversionFields();
        }

        private void ResetConversionFields()
        {
            m_isConverting = false;
            m_conversionElapsed = 0f;
            m_conversionCostPaid = 0;
            m_conversionTargetDef = null;
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi fasilitas pre-placed oleh Editor scene builder.</summary>
        public void EditorConfigure(
            FacilityDefinitionSO definition,
            string instanceId,
            string displayLabel,
            BuildZoneGrid ownerZone,
            Vector2Int gridOrigin,
            Vector2Int occupiedSize,
            int rotationSteps,
            int constructionCostPaid)
        {
            m_definition = definition;
            m_instanceId = instanceId;
            m_displayLabel = displayLabel;
            m_ownerZone = ownerZone;
            m_gridOrigin = gridOrigin;
            m_occupiedSize = occupiedSize;
            m_rotationSteps = ((rotationSteps % 4) + 4) % 4;
            m_constructionCostPaid = Mathf.Max(0, constructionCostPaid);
            m_individualUpgradeCreditsSpent = 0;
            ResetConversionFields();
        }
#endif
    }
}
