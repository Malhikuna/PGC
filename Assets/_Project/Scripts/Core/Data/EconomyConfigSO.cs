using UnityEngine;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Konfigurasi ekonomi statis (read-only saat runtime) untuk SpaceDorr.
    /// Menyimpan modal awal, harga jual tetap Raw Minerals, tarif refund, dan aturan penalti kematian.
    /// </summary>
    [CreateAssetMenu(fileName = "Default_EconomyConfig", menuName = "Space Dorr/Data/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Modal & Harga Tetap")]
        [SerializeField] private int m_startingCredits = 500;
        [SerializeField] private int m_rawMineralSellPrice = 10;

        [Header("Tarif Refund (GDD v6.2 — Pembulatan Floor)")]
        [Range(0f, 1f)] [SerializeField] private float m_excavationCancelRefundRate = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float m_upgradeCancelRefundRate = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float m_demolitionRefundRate = 0.50f;

        [Header("Kematian & Respawn Pemain")]
        [Range(0f, 1f)] [SerializeField] private float m_deathCreditsLossPercent = 0.10f;
        [Range(0f, 1f)] [SerializeField] private float m_deathMineralsLossPercent = 0.10f;
        [SerializeField] private float m_respawnProtectionSeconds = 5.0f;

        public int StartingCredits => m_startingCredits;
        public int RawMineralSellPrice => m_rawMineralSellPrice;
        public float ExcavationCancelRefundRate => m_excavationCancelRefundRate;
        public float UpgradeCancelRefundRate => m_upgradeCancelRefundRate;
        public float DemolitionRefundRate => m_demolitionRefundRate;
        public float DeathCreditsLossPercent => m_deathCreditsLossPercent;
        public float DeathMineralsLossPercent => m_deathMineralsLossPercent;
        public float RespawnProtectionSeconds => m_respawnProtectionSeconds;

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus tool Editor generator.</summary>
        public void EditorConfigure(
            int startingCredits,
            int rawMineralSellPrice,
            float excavationCancelRefundRate,
            float upgradeCancelRefundRate,
            float demolitionRefundRate,
            float deathCreditsLossPercent,
            float deathMineralsLossPercent,
            float respawnProtectionSeconds)
        {
            m_startingCredits = startingCredits;
            m_rawMineralSellPrice = rawMineralSellPrice;
            m_excavationCancelRefundRate = excavationCancelRefundRate;
            m_upgradeCancelRefundRate = upgradeCancelRefundRate;
            m_demolitionRefundRate = demolitionRefundRate;
            m_deathCreditsLossPercent = deathCreditsLossPercent;
            m_deathMineralsLossPercent = deathMineralsLossPercent;
            m_respawnProtectionSeconds = respawnProtectionSeconds;
        }
#endif
    }
}
