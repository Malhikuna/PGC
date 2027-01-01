using System.Collections.Generic;
using UnityEngine;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Progression;

namespace SpaceDorr.Power
{
    /// <summary>
    /// Pengelola jaringan listrik terpusat (Centralized Power) sesuai GDD v6.2:
    /// - 1 Power Generator utama (ekspansi kapasitas melalui Generator Upgrade).
    /// - Priority-based Power Allocation (Critical -> High -> Normal, tie-break RegistrationOrder).
    /// - Immediate Shutdown bagi konsumen yang kehilangan daya.
    /// - Total Power Failure jika Generator berstatus Damaged hingga diperbaiki manual.
    /// </summary>
    public class PowerGridManager : MonoBehaviour
    {
        public static PowerGridManager Instance { get; private set; }

        [Header("Referensi Config")]
        [SerializeField] private UpgradeTrackSO m_generatorCapacityTrack;

        [Header("Status Generator")]
        [SerializeField] private int m_baseGeneratorCapacity = 100;
        [SerializeField] private int m_generatorUpgradeLevel;
        [SerializeField] private FacilityOperationalState m_generatorState = FacilityOperationalState.Operational;

        private readonly List<IPowerConsumer> m_consumers = new List<IPowerConsumer>();
        private readonly List<IPowerConsumer> m_sortBuffer = new List<IPowerConsumer>();
        private int m_usedPower;

        public FacilityOperationalState GeneratorState => m_generatorState;
        public bool IsTotalPowerFailure => m_generatorState == FacilityOperationalState.Damaged;
        public int GeneratorUpgradeLevel => m_generatorUpgradeLevel;
        public int UsedPower => m_usedPower;
        public UpgradeTrackSO GeneratorCapacityTrack => m_generatorCapacityTrack;

        public int TotalCapacity
        {
            get
            {
                if (IsTotalPowerFailure) return 0;
                float bonus = m_generatorCapacityTrack != null
                    ? m_generatorCapacityTrack.GetBonusAtLevel(m_generatorUpgradeLevel)
                    : 0f;
                return Mathf.Max(0, m_baseGeneratorCapacity + Mathf.RoundToInt(bonus));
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

        private void Start()
        {
            RecalculateAllocation();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Mendaftarkan konsumen daya baru dan menghitung ulang distribusi listrik.</summary>
        public void RegisterConsumer(IPowerConsumer consumer)
        {
            if (consumer == null || m_consumers.Contains(consumer)) return;
            m_consumers.Add(consumer);
            RecalculateAllocation();
        }

        /// <summary>Melepas konsumen daya (mis. saat demolition) dan menghitung ulang distribusi listrik.</summary>
        public void UnregisterConsumer(IPowerConsumer consumer)
        {
            if (consumer == null) return;
            if (m_consumers.Remove(consumer))
            {
                RecalculateAllocation();
            }
        }

        /// <summary>Memicu kalkulasi ulang ketika prioritas atau kebutuhan daya konsumen berubah.</summary>
        public void NotifyConsumerChanged()
        {
            RecalculateAllocation();
        }

        /// <summary>Menandai Power Generator rusak akibat serangan (memicu Total Power Failure).</summary>
        public void SetGeneratorDamaged()
        {
            if (m_generatorState == FacilityOperationalState.Damaged) return;
            m_generatorState = FacilityOperationalState.Damaged;
            RecalculateAllocation();
        }

        /// <summary>Memulihkan Power Generator setelah perbaikan manual FPS selesai.</summary>
        public void SetGeneratorOperational()
        {
            if (m_generatorState == FacilityOperationalState.Operational) return;
            m_generatorState = FacilityOperationalState.Operational;
            RecalculateAllocation();
        }

        /// <summary>Meningkatkan kapasitas Power Generator utama dengan Credits.</summary>
        public bool TryUpgradeGeneratorCapacity()
        {
            if (m_generatorCapacityTrack == null || EconomyManager.Instance == null)
            {
                return false;
            }

            int cost = m_generatorCapacityTrack.GetCostForNextLevel(m_generatorUpgradeLevel);
            if (cost < 0 || !EconomyManager.Instance.TrySpendCredits(cost))
            {
                return false;
            }

            m_generatorUpgradeLevel++;
            RecalculateAllocation();
            return true;
        }

        /// <summary>Memulihkan state Generator dari Save Data.</summary>
        public void ApplySaveState(int upgradeLevel, FacilityOperationalState state)
        {
            m_generatorUpgradeLevel = Mathf.Max(0, upgradeLevel);
            m_generatorState = state;
            RecalculateAllocation();
        }

        /// <summary>
        /// Menghitung alokasi daya secara deterministik berdasarkan prioritas (Critical -> High -> Normal),
        /// kemudian urutan registrasi. Konsumen yang tidak kebagian daya langsung dimatikan seketika.
        /// </summary>
        public void RecalculateAllocation()
        {
            int capacity = TotalCapacity;
            int remaining = capacity;
            m_usedPower = 0;

            m_sortBuffer.Clear();
            for (int i = m_consumers.Count - 1; i >= 0; i--)
            {
                IPowerConsumer c = m_consumers[i];
                if (c == null)
                {
                    m_consumers.RemoveAt(i);
                    continue;
                }
                m_sortBuffer.Add(c);
            }

            m_sortBuffer.Sort(CompareConsumers);

            for (int i = 0; i < m_sortBuffer.Count; i++)
            {
                IPowerConsumer consumer = m_sortBuffer[i];
                if (!consumer.RequiresPower || IsTotalPowerFailure)
                {
                    if (consumer.IsPowered) consumer.SetPowered(false);
                    continue;
                }

                int draw = Mathf.Max(0, consumer.PowerDraw);
                if (remaining >= draw)
                {
                    remaining -= draw;
                    m_usedPower += draw;
                    if (!consumer.IsPowered) consumer.SetPowered(true);
                }
                else
                {
                    if (consumer.IsPowered) consumer.SetPowered(false);
                }
            }

            GameEvents.RaisePowerGridUpdated(m_usedPower, capacity, IsTotalPowerFailure);
        }

        private static int CompareConsumers(IPowerConsumer a, IPowerConsumer b)
        {
            int prioCmp = ((int)a.Priority).CompareTo((int)b.Priority);
            if (prioCmp != 0) return prioCmp;
            return a.RegistrationOrder.CompareTo(b.RegistrationOrder);
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi UpgradeTrackSO kapasitas generator oleh Editor Builder.</summary>
        public void EditorConfigure(UpgradeTrackSO generatorCapacityTrack)
        {
            m_generatorCapacityTrack = generatorCapacityTrack;
        }
#endif
    }
}
