using UnityEngine;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Pengelola mata uang perusahaan (Credits) dan perhitungan refund sesuai GDD v6.2.
    /// Semua kalkulasi refund menggunakan pembulatan ke bawah (Mathf.FloorToInt).
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] private EconomyConfigSO m_config;
        [SerializeField] private int m_currentCredits;

        public EconomyConfigSO Config => m_config;
        public int CurrentCredits => m_currentCredits;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            m_currentCredits = m_config != null ? m_config.StartingCredits : 500;
        }

        private void Start()
        {
            GameEvents.RaiseCreditsChanged(m_currentCredits);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Memeriksa apakah saldo Credits cukup untuk membayar biaya tertentu.</summary>
        public bool CanAfford(int cost)
        {
            return cost >= 0 && m_currentCredits >= cost;
        }

        /// <summary>Mengurangi saldo Credits jika mencukupi; mengembalikan true jika berhasil.</summary>
        public bool TrySpendCredits(int cost)
        {
            if (cost < 0 || m_currentCredits < cost)
            {
                return false;
            }

            m_currentCredits -= cost;
            GameEvents.RaiseCreditsChanged(m_currentCredits);
            return true;
        }

        /// <summary>Menambahkan Credits ke saldo perusahaan.</summary>
        public void AddCredits(int amount)
        {
            if (amount <= 0) return;
            m_currentCredits += amount;
            GameEvents.RaiseCreditsChanged(m_currentCredits);
        }

        /// <summary>Mengatur saldo Credits secara langsung (untuk kebutuhan Load Save Data).</summary>
        public void SetCreditsForLoad(int credits)
        {
            m_currentCredits = Mathf.Max(0, credits);
            GameEvents.RaiseCreditsChanged(m_currentCredits);
        }

        /// <summary>
        /// Menghitung refund linear pembatalan Automated Excavation (Floor):
        /// Refund = Floor(initialCost * (1 - progress01) * excavationCancelRefundRate).
        /// </summary>
        public int CalculateExcavationCancelRefund(int initialCost, float progress01)
        {
            float rate = m_config != null ? m_config.ExcavationCancelRefundRate : 0.75f;
            float clampedProgress = Mathf.Clamp01(progress01);
            return Mathf.FloorToInt(Mathf.Max(0, initialCost) * (1f - clampedProgress) * rate);
        }

        /// <summary>
        /// Menghitung refund linear pembatalan upgrade konversi Standard ke Large (Floor):
        /// Refund = Floor(upgradeCost * (1 - progress01) * upgradeCancelRefundRate).
        /// </summary>
        public int CalculateUpgradeCancelRefund(int upgradeCost, float progress01)
        {
            float rate = m_config != null ? m_config.UpgradeCancelRefundRate : 0.75f;
            float clampedProgress = Mathf.Clamp01(progress01);
            return Mathf.FloorToInt(Mathf.Max(0, upgradeCost) * (1f - clampedProgress) * rate);
        }

        /// <summary>
        /// Menghitung refund pembongkaran fasilitas (Floor):
        /// Refund = Floor(totalConstructionCost * demolitionRefundRate).
        /// </summary>
        public int CalculateDemolitionRefund(int totalConstructionCost)
        {
            float rate = m_config != null ? m_config.DemolitionRefundRate : 0.50f;
            return Mathf.FloorToInt(Mathf.Max(0, totalConstructionCost) * rate);
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi EconomyConfigSO oleh Editor Builder.</summary>
        public void EditorConfigure(EconomyConfigSO config)
        {
            m_config = config;
        }
#endif
    }
}
