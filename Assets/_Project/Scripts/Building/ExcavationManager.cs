using System.Collections.Generic;
using SpaceDorr.Core;
using SpaceDorr.Power;
using SpaceDorr.UI;
using UnityEngine;

namespace SpaceDorr.Building
{
    /// <summary>
    /// Mengelola 1 unit Excavation Machine portabel untuk Automated Excavation (Credits + Time + Power):
    /// - Mendukung Instant Relocation ke zona terkunci lain (dengan linear refund 75% zona sebelumnya).
    /// - Mendukung Pause &amp; Resume otomatis saat listrik terputus / Generator rusak.
    /// - Terdaftar sebagai IPowerConsumer pada PowerGridManager dengan prioritas High.
    /// </summary>
    public class ExcavationManager : MonoBehaviour, IPowerConsumer
    {
        public static ExcavationManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        [Header("Referensi Zona & Mesin")]
        [SerializeField] private List<BuildZoneGrid> m_zones = new List<BuildZoneGrid>();
        [SerializeField] private GameObject m_excavationMachineVisual;
        [SerializeField] private Transform m_machineSpinner;
        [SerializeField] private int m_registrationOrder = 50;

        private BuildZoneGrid m_activeZone;
        private float m_elapsed;
        private float m_duration;
        private int m_costPaid;
        private bool m_isPowered;
        private bool m_registeredWithPower;
        private float m_nextEventEmitTime;

        public IReadOnlyList<BuildZoneGrid> Zones => m_zones;
        public BuildZoneGrid ActiveZone => m_activeZone;
        public bool HasActiveExcavation => m_activeZone != null;
        public float ElapsedSeconds => m_elapsed;
        public float DurationSeconds => m_duration;
        public int CostPaid => m_costPaid;
        public float Progress01 => m_duration > 0.01f ? Mathf.Clamp01(m_elapsed / m_duration) : 0f;

        public bool IsPausedForPower =>
            HasActiveExcavation
            && (!m_isPowered || (PowerGridManager.Instance != null && PowerGridManager.Instance.IsTotalPowerFailure));

        // IPowerConsumer
        public string ConsumerId => "excavation_machine";
        public PowerPriority Priority => PowerPriority.High;
        public int RegistrationOrder => m_registrationOrder;
        public bool RequiresPower => HasActiveExcavation;
        public bool IsPowered => m_isPowered;
        public int PowerDraw =>
            m_activeZone != null && m_activeZone.Config != null
                ? m_activeZone.Config.ExcavationPowerDraw
                : 25;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (m_zones == null || m_zones.Count == 0)
            {
                m_zones = new List<BuildZoneGrid>(FindObjectsByType<BuildZoneGrid>(FindObjectsSortMode.None));
                m_zones.Sort((a, b) => string.CompareOrdinal(a.ZoneId, b.ZoneId));
            }

            if (m_excavationMachineVisual != null)
            {
                m_excavationMachineVisual.SetActive(false);
            }
        }

        private void OnEnable()
        {
            TryRegisterWithPowerGrid();
        }

        private void Start()
        {
            TryRegisterWithPowerGrid();
        }

        private void OnDisable()
        {
            if (m_registeredWithPower && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.UnregisterConsumer(this);
            }
            m_registeredWithPower = false;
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
            if (!m_registeredWithPower)
            {
                TryRegisterWithPowerGrid();
            }

            if (!HasActiveExcavation) return;

            if (!IsPausedForPower)
            {
                m_elapsed += Time.deltaTime;
                if (m_machineSpinner != null)
                {
                    m_machineSpinner.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
                }

                if (Time.unscaledTime >= m_nextEventEmitTime)
                {
                    m_nextEventEmitTime = Time.unscaledTime + 0.12f;
                    GameEvents.RaiseExcavationProgress(m_activeZone.ZoneId, Progress01, true);
                }

                if (m_elapsed >= m_duration)
                {
                    CompleteExcavation();
                }
            }
            else if (Time.unscaledTime >= m_nextEventEmitTime)
            {
                m_nextEventEmitTime = Time.unscaledTime + 0.25f;
                GameEvents.RaiseExcavationProgress(m_activeZone.ZoneId, Progress01, false);
            }
        }

        public void SetPowered(bool powered)
        {
            bool changed = m_isPowered != powered;
            m_isPowered = powered;
            if (changed && HasActiveExcavation)
            {
                GameEvents.RaiseExcavationProgress(m_activeZone.ZoneId, Progress01, !IsPausedForPower);
            }
        }

        /// <summary>Menghitung refund linear 75% (Floor) bila penggalian aktif dibatalkan sekarang.</summary>
        public int GetCurrentCancelRefund()
        {
            if (!HasActiveExcavation) return 0;
            if (EconomyManager.Instance != null)
            {
                return EconomyManager.Instance.CalculateExcavationCancelRefund(m_costPaid, Progress01);
            }
            return Mathf.FloorToInt(m_costPaid * (1f - Progress01) * 0.75f);
        }

        /// <summary>
        /// Memulai penggalian pada targetZone atau langsung memindahkan mesin (Instant Relocation)
        /// dari zona aktif sebelumnya setelah menghitung refund linear 75%.
        /// </summary>
        public bool TryStartOrRelocateExcavation(BuildZoneGrid targetZone, out string statusMsg)
        {
            if (targetZone == null || targetZone.Config == null)
            {
                statusMsg = "INVALID";
                return false;
            }
            if (targetZone.IsUnlocked)
            {
                statusMsg = "OPEN";
                return false;
            }
            if (targetZone == m_activeZone)
            {
                statusMsg = "ACTIVE";
                return false;
            }
            if (EconomyManager.Instance == null)
            {
                statusMsg = "NO ECON";
                return false;
            }

            int newCost = Mathf.Max(0, targetZone.Config.ExcavationCostCredits);
            int prevRefund = HasActiveExcavation ? GetCurrentCancelRefund() : 0;

            if (EconomyManager.Instance.CurrentCredits + prevRefund < newCost)
            {
                statusMsg = "LOW CR";
                return false;
            }

            if (HasActiveExcavation)
            {
                string prevId = m_activeZone.ZoneId;
                if (prevRefund > 0) EconomyManager.Instance.AddCredits(prevRefund);
                GameEvents.RaiseExcavationProgress(prevId, 0f, false);
            }

            EconomyManager.Instance.TrySpendCredits(newCost);

            m_activeZone = targetZone;
            m_elapsed = 0f;
            m_duration = Mathf.Max(1f, targetZone.Config.ExcavationDurationSeconds);
            m_costPaid = newCost;
            m_nextEventEmitTime = 0f;

            SnapMachineToAnchor(targetZone.ExcavationAnchor);

            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }

            GameEvents.RaiseExcavationProgress(m_activeZone.ZoneId, 0f, !IsPausedForPower);
            statusMsg = "STARTED";
            return true;
        }

        /// <summary>Membatalkan penggalian aktif dan mengembalikan refund linear 75% (Floor).</summary>
        public bool TryCancelExcavation(out int refundedCredits)
        {
            refundedCredits = 0;
            if (!HasActiveExcavation) return false;

            string prevId = m_activeZone.ZoneId;
            refundedCredits = GetCurrentCancelRefund();
            if (refundedCredits > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCredits(refundedCredits);
            }

            ClearActiveExcavation();
            GameEvents.RaiseExcavationProgress(prevId, 0f, false);
            return true;
        }

        private void CompleteExcavation()
        {
            BuildZoneGrid finished = m_activeZone;
            ClearActiveExcavation();
            finished.UnlockZone();
            GameEvents.RaiseExcavationProgress(finished.ZoneId, 1f, false);
            RetroTerminalVisuals.PlayConfirm();
        }

        private void ClearActiveExcavation()
        {
            m_activeZone = null;
            m_elapsed = 0f;
            m_duration = 0f;
            m_costPaid = 0;
            if (m_excavationMachineVisual != null)
            {
                m_excavationMachineVisual.SetActive(false);
            }
            if (PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.NotifyConsumerChanged();
            }
        }

        private void SnapMachineToAnchor(Transform anchor)
        {
            if (m_excavationMachineVisual == null || anchor == null) return;
            m_excavationMachineVisual.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            m_excavationMachineVisual.SetActive(true);
        }

        private void TryRegisterWithPowerGrid()
        {
            if (!m_registeredWithPower && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.RegisterConsumer(this);
                m_registeredWithPower = true;
            }
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi zona dan visual Excavation Machine oleh Editor builder.</summary>
        public void EditorConfigure(
            List<BuildZoneGrid> zones,
            GameObject excavationMachineVisual,
            Transform machineSpinner)
        {
            m_zones = zones;
            m_excavationMachineVisual = excavationMachineVisual;
            m_machineSpinner = machineSpinner;
        }
#endif
    }
}
