using System.Collections.Generic;
using UnityEngine;
using SpaceDorr.Core;
using SpaceDorr.Power;
using SpaceDorr.Progression;

namespace SpaceDorr.Mining
{
    /// <summary>
    /// Pengelola produksi pertambangan otomatis (Global Overview & Direct-to-Storage).
    /// Menerapkan Global Stop saat CentralStorage penuh dan Automatic Resume saat ruang tersedia kembali.
    /// </summary>
    public class MiningManager : MonoBehaviour
    {
        public static MiningManager Instance { get; private set; }

        [Header("Referensi Global Tech (SO)")]
        [SerializeField] private UpgradeTrackSO m_globalRateTrack;
        [SerializeField] private UpgradeTrackSO m_globalPowerOptTrack;

        [Header("Level Global Tech")]
        [SerializeField] private int m_globalRateLevel;
        [SerializeField] private int m_globalPowerOptLevel;

        private readonly List<MiningFacility> m_facilities = new List<MiningFacility>();

        public IReadOnlyList<MiningFacility> Facilities => m_facilities;
        public UpgradeTrackSO GlobalRateTrack => m_globalRateTrack;
        public UpgradeTrackSO GlobalPowerOptTrack => m_globalPowerOptTrack;
        public int GlobalRateLevel => m_globalRateLevel;
        public int GlobalPowerOptLevel => m_globalPowerOptLevel;

        public float GlobalRateBonus => m_globalRateTrack != null ? m_globalRateTrack.GetBonusAtLevel(m_globalRateLevel) : 0f;
        public float GlobalPowerReduction => m_globalPowerOptTrack != null ? m_globalPowerOptTrack.GetBonusAtLevel(m_globalPowerOptLevel) : 0f;
        public bool IsGlobalStopped => CentralStorage.Instance != null && CentralStorage.Instance.IsFull;

        /// <summary>Total laju produksi Raw Minerals dari seluruh fasilitas tambang aktif saat ini.</summary>
        public float TotalProductionRate
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < m_facilities.Count; i++)
                {
                    MiningFacility facility = m_facilities[i];
                    if (facility != null) total += facility.CurrentEffectiveRate;
                }
                return total;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (CentralStorage.Instance == null || IsGlobalStopped)
            {
                return;
            }

            float totalRate = TotalProductionRate;
            if (totalRate > 0f)
            {
                CentralStorage.Instance.AddMinerals(totalRate * Time.deltaTime);
            }
        }

        /// <summary>Mendaftarkan fasilitas tambang aktif ke pengelola global.</summary>
        public void RegisterFacility(MiningFacility facility)
        {
            if (facility == null || m_facilities.Contains(facility)) return;
            m_facilities.Add(facility);
        }

        /// <summary>Melepas fasilitas tambang (mis. saat demolition).</summary>
        public void UnregisterFacility(MiningFacility facility)
        {
            if (facility == null) return;
            m_facilities.Remove(facility);
        }

        /// <summary>Meningkatkan teknologi global laju ekstraksi tambang.</summary>
        public bool TryUpgradeGlobalRate()
        {
            if (m_globalRateTrack == null || EconomyManager.Instance == null) return false;
            int cost = m_globalRateTrack.GetCostForNextLevel(m_globalRateLevel);
            if (cost < 0 || !EconomyManager.Instance.TrySpendCredits(cost)) return false;

            m_globalRateLevel++;
            return true;
        }

        /// <summary>Meningkatkan teknologi global efisiensi daya tambang dan menghitung ulang grid listrik.</summary>
        public bool TryUpgradeGlobalPowerOpt()
        {
            if (m_globalPowerOptTrack == null || EconomyManager.Instance == null) return false;
            int cost = m_globalPowerOptTrack.GetCostForNextLevel(m_globalPowerOptLevel);
            if (cost < 0 || !EconomyManager.Instance.TrySpendCredits(cost)) return false;

            m_globalPowerOptLevel++;
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi UpgradeTrackSO global oleh Editor Builder.</summary>
        public void EditorConfigure(UpgradeTrackSO globalRateTrack, UpgradeTrackSO globalPowerOptTrack)
        {
            m_globalRateTrack = globalRateTrack;
            m_globalPowerOptTrack = globalPowerOptTrack;
        }
#endif
    }
}
