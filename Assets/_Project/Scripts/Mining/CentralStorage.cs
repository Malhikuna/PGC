using UnityEngine;
using SpaceDorr.Core;
using SpaceDorr.Progression;

namespace SpaceDorr.Mining
{
    /// <summary>
    /// Penyimpanan terpusat Raw Minerals (Direct-to-Storage) dengan dukungan:
    /// - Global Stop saat kapasitas penuh & Automatic Resume saat ruang tersedia kembali.
    /// - Reserved Stock (hanya stok di atas cadangan yang boleh dijual manual).
    /// - Penjualan harga tetap (Fixed Price) & Upgrade kapasitas bertingkat.
    /// </summary>
    public class CentralStorage : MonoBehaviour
    {
        public static CentralStorage Instance { get; private set; }

        [Header("Referensi Config")]
        [SerializeField] private EconomyConfigSO m_economyConfig;
        [SerializeField] private UpgradeTrackSO m_capacityUpgradeTrack;

        [Header("Status Runtime")]
        [SerializeField] private int m_baseCapacity = 300;
        [SerializeField] private int m_currentMinerals;
        [SerializeField] private int m_reservedStock;
        [SerializeField] private int m_capacityUpgradeLevel;

        private float m_fractionalBuffer;
        private bool m_wasFull;

        public int CurrentMinerals => m_currentMinerals;
        public int ReservedStock => m_reservedStock;
        public int CapacityUpgradeLevel => m_capacityUpgradeLevel;
        public UpgradeTrackSO CapacityUpgradeTrack => m_capacityUpgradeTrack;

        public int MaxCapacity
        {
            get
            {
                float bonus = m_capacityUpgradeTrack != null
                    ? m_capacityUpgradeTrack.GetBonusAtLevel(m_capacityUpgradeLevel)
                    : 0f;
                return Mathf.Max(1, m_baseCapacity + Mathf.RoundToInt(bonus));
            }
        }

        public bool IsFull => m_currentMinerals >= MaxCapacity;
        public int SellableAmount => Mathf.Max(0, m_currentMinerals - m_reservedStock);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            m_wasFull = IsFull;
        }

        private void Start()
        {
            NotifyMineralsChanged(forceFullEvent: true);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Menambahkan Raw Minerals secara kontinu (mendukung nilai pecahan per-frame).
        /// Mengembalikan jumlah unit bulat yang benar-benar berhasil masuk ke penyimpanan.
        /// </summary>
        public int AddMinerals(float amount)
        {
            if (amount <= 0f || IsFull)
            {
                return 0;
            }

            m_fractionalBuffer += amount;
            int wholeUnits = Mathf.FloorToInt(m_fractionalBuffer);
            if (wholeUnits <= 0)
            {
                return 0;
            }

            m_fractionalBuffer -= wholeUnits;
            int spaceLeft = Mathf.Max(0, MaxCapacity - m_currentMinerals);
            int accepted = Mathf.Min(wholeUnits, spaceLeft);

            if (accepted > 0)
            {
                m_currentMinerals += accepted;
                if (m_currentMinerals >= MaxCapacity)
                {
                    m_fractionalBuffer = 0f;
                }
                NotifyMineralsChanged();
            }

            return accepted;
        }

        /// <summary>Mengatur jumlah minimum Raw Minerals yang tidak boleh dijual.</summary>
        public void SetReservedStock(int amount)
        {
            m_reservedStock = Mathf.Clamp(amount, 0, MaxCapacity);
            NotifyMineralsChanged();
        }

        /// <summary>
        /// Menjual Raw Minerals secara manual dengan mematuhi Reserved Stock dan Fixed Price.
        /// </summary>
        public bool TrySellMinerals(int requestedAmount, out int soldAmount, out int creditsEarned)
        {
            soldAmount = 0;
            creditsEarned = 0;

            if (requestedAmount <= 0 || SellableAmount <= 0)
            {
                return false;
            }

            soldAmount = Mathf.Min(requestedAmount, SellableAmount);
            int unitPrice = m_economyConfig != null ? m_economyConfig.RawMineralSellPrice : 10;
            creditsEarned = soldAmount * unitPrice;

            m_currentMinerals -= soldAmount;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCredits(creditsEarned);
            }

            NotifyMineralsChanged();
            return true;
        }

        /// <summary>
        /// Mengambil Raw Minerals akibat pencurian musuh (Theft). Mengembalikan jumlah aktual yang berhasil dicuri.
        /// </summary>
        public int TryStealMinerals(int requestedAmount)
        {
            if (requestedAmount <= 0 || m_currentMinerals <= 0)
            {
                return 0;
            }

            int stolen = Mathf.Min(requestedAmount, m_currentMinerals);
            m_currentMinerals -= stolen;
            NotifyMineralsChanged();
            return stolen;
        }

        /// <summary>Meningkatkan kapasitas Central Storage menggunakan Credits melalui UpgradeTrackSO.</summary>
        public bool TryUpgradeCapacity()
        {
            if (m_capacityUpgradeTrack == null || EconomyManager.Instance == null)
            {
                return false;
            }

            int cost = m_capacityUpgradeTrack.GetCostForNextLevel(m_capacityUpgradeLevel);
            if (cost < 0 || !EconomyManager.Instance.TrySpendCredits(cost))
            {
                return false;
            }

            m_capacityUpgradeLevel++;
            NotifyMineralsChanged();
            return true;
        }

        /// <summary>Memulihkan state penyimpanan dari Save Data.</summary>
        public void ApplySaveState(int currentMinerals, int reservedStock, int capacityUpgradeLevel)
        {
            m_capacityUpgradeLevel = Mathf.Max(0, capacityUpgradeLevel);
            m_currentMinerals = Mathf.Clamp(currentMinerals, 0, MaxCapacity);
            m_reservedStock = Mathf.Clamp(reservedStock, 0, MaxCapacity);
            m_fractionalBuffer = 0f;
            NotifyMineralsChanged(forceFullEvent: true);
        }

        private void NotifyMineralsChanged(bool forceFullEvent = false)
        {
            GameEvents.RaiseMineralsChanged(m_currentMinerals, MaxCapacity, m_reservedStock);

            bool isFullNow = IsFull;
            if (forceFullEvent || isFullNow != m_wasFull)
            {
                m_wasFull = isFullNow;
                GameEvents.RaiseStorageFullStateChanged(isFullNow);
            }
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi Config dan UpgradeTrackSO oleh Editor Builder.</summary>
        public void EditorConfigure(EconomyConfigSO economyConfig, UpgradeTrackSO capacityUpgradeTrack)
        {
            m_economyConfig = economyConfig;
            m_capacityUpgradeTrack = capacityUpgradeTrack;
        }
#endif
    }
}
