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
        }

        public static void RaiseWaveStarted(int waveNumber) => OnWaveStarted?.Invoke(waveNumber);
        public static void RaiseWaveCleared(int waveNumber) => OnWaveCleared?.Invoke(waveNumber);
        public static void RaiseScrapChanged(int currentScrap) => OnScrapChanged?.Invoke(currentScrap);
        public static void RaiseStationHealthChanged(float currentHealth, float maxHealth) => OnStationHealthChanged?.Invoke(currentHealth, maxHealth);
        public static void RaisePilotingModeChanged(bool isPiloting) => OnPilotingModeChanged?.Invoke(isPiloting);
        public static void RaiseGameOver(string reason) => OnGameOver?.Invoke(reason);
    }
}
