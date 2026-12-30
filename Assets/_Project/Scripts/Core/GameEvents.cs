using System;
using UnityEngine;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bus event statis ringan untuk memutus ketergantungan langsung (decoupling)
    /// antar sistem gameplay (Wave, Scrap, Stasiun, Mode Pesawat, Audio, dan UI).
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Dipicu saat wave baru dimulai. Parameter: nomor wave.</summary>
        public static event Action<int> OnWaveStarted;

        /// <summary>Dipicu saat wave berhasil diselesaikan. Parameter: nomor wave.</summary>
        public static event Action<int> OnWaveCleared;

        /// <summary>Dipicu saat jumlah Scrap berubah. Parameter: total Scrap terkini.</summary>
        public static event Action<int> OnScrapChanged;

        /// <summary>Dipicu saat HP/Shield stasiun berubah. Parameter: (currentHealth, maxHealth).</summary>
        public static event Action<float, float> OnStationHealthChanged;

        /// <summary>Dipicu saat pemain berpindah antara mode stasiun (false) dan mode pesawat (true).</summary>
        public static event Action<bool> OnPilotingModeChanged;

        /// <summary>Dipicu saat permainan berakhir. Parameter: alasan Game Over.</summary>
        public static event Action<string> OnGameOver;

        // === Event Domain SpaceDorr v2 (Mining Management, Economy, Power, Expansion) ===

        /// <summary>Dipicu saat total Credits berubah. Parameter: credits terkini.</summary>
        public static event Action<int> OnCreditsChanged;

        /// <summary>Dipicu saat stok Raw Minerals berubah. Parameter: (current, maxCapacity, reservedStock).</summary>
        public static event Action<int, int, int> OnMineralsChanged;

        /// <summary>Dipicu saat status penuh Central Storage berubah (Global Stop / Automatic Resume).</summary>
        public static event Action<bool> OnStorageFullStateChanged;

        /// <summary>Dipicu saat alokasi daya atau status Generator diperbarui. Parameter: (usedPower, totalCapacity, isTotalPowerFailure).</summary>
        public static event Action<int, int, bool> OnPowerGridUpdated;

        /// <summary>Dipicu saat status operasional fasilitas berubah. Parameter: (facilityInstanceId, isOperational).</summary>
        public static event Action<string, bool> OnFacilityStateChanged;

        /// <summary>Dipicu saat Expansion Zone selesai digali dan terbuka. Parameter: zoneId.</summary>
        public static event Action<string> OnZoneUnlocked;

        /// <summary>Dipicu saat progress Automated Excavation diperbarui. Parameter: (zoneId, progress01, isPowered).</summary>
        public static event Action<string, float, bool> OnExcavationProgress;

        /// <summary>Mereset seluruh listener saat subsystem restart (aman untuk Domain Reload Off).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAllListeners()
        {
            OnWaveStarted = null;
            OnWaveCleared = null;
            OnScrapChanged = null;
            OnStationHealthChanged = null;
            OnPilotingModeChanged = null;
            OnGameOver = null;
            OnCreditsChanged = null;
            OnMineralsChanged = null;
            OnStorageFullStateChanged = null;
            OnPowerGridUpdated = null;
            OnFacilityStateChanged = null;
            OnZoneUnlocked = null;
            OnExcavationProgress = null;
        }

        public static void RaiseWaveStarted(int waveNumber) => OnWaveStarted?.Invoke(waveNumber);
        public static void RaiseWaveCleared(int waveNumber) => OnWaveCleared?.Invoke(waveNumber);
        public static void RaiseScrapChanged(int currentScrap) => OnScrapChanged?.Invoke(currentScrap);
        public static void RaiseStationHealthChanged(float currentHealth, float maxHealth) => OnStationHealthChanged?.Invoke(currentHealth, maxHealth);
        public static void RaisePilotingModeChanged(bool isPiloting) => OnPilotingModeChanged?.Invoke(isPiloting);
        public static void RaiseGameOver(string reason) => OnGameOver?.Invoke(reason);

        public static void RaiseCreditsChanged(int credits) => OnCreditsChanged?.Invoke(credits);
        public static void RaiseMineralsChanged(int current, int maxCapacity, int reservedStock) => OnMineralsChanged?.Invoke(current, maxCapacity, reservedStock);
        public static void RaiseStorageFullStateChanged(bool isFull) => OnStorageFullStateChanged?.Invoke(isFull);
        public static void RaisePowerGridUpdated(int usedPower, int totalCapacity, bool isTotalPowerFailure) => OnPowerGridUpdated?.Invoke(usedPower, totalCapacity, isTotalPowerFailure);
        public static void RaiseFacilityStateChanged(string facilityInstanceId, bool isOperational) => OnFacilityStateChanged?.Invoke(facilityInstanceId, isOperational);
        public static void RaiseZoneUnlocked(string zoneId) => OnZoneUnlocked?.Invoke(zoneId);
        public static void RaiseExcavationProgress(string zoneId, float progress01, bool isPowered) => OnExcavationProgress?.Invoke(zoneId, progress01, isPowered);
    }
}
