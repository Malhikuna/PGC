using System.Collections;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.InputSystem;
using SpaceDorr.UI;
using SpaceDorr.Environment;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian partial class GameManager untuk logika hitung mundur, wave berkelanjutan,
    /// serta spawn musuh melalui efek Jumpspace.
    /// </summary>
    public partial class GameManager
    {
        // =====================================================================
        // PUBLIC API — KONTROL WAVE
        // =====================================================================

        /// <summary>Menghitung batas musuh aktif bersamaan untuk wave berikutnya.</summary>
        public int GetNextWaveEnemyCap()
        {
            int nextWaveNum = m_currentWave + 1;
            return Mathf.Min(m_maxConcurrentEnemies, m_baseEnemiesPerWave + (nextWaveNum - 1) * m_extraEnemiesPerWave);
        }

        /// <summary>Melewati masa jeda dan langsung meluncurkan wave berikutnya.</summary>
        public void TriggerImmediateNextWave()
        {
            if (!m_waitingForNextWave || IsGameOver || IsInDestructionSequence) return;
            PlayUISound(m_modernClickSfx, 0.9f);
            m_nextWaveCountdown = 0f;
            m_waitingForNextWave = false;
            StartNextWave();
        }

        // =====================================================================
        // PRIVATE HELPERS — UPDATE & SPAWN WAVE
        // =====================================================================

        private void UpdateWaveLogic(float dt)
        {
            // Bersihkan referensi musuh yang sudah dihancurkan agar hitungan aktif tetap akurat.
            for (int i = EnemySpaceship.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (EnemySpaceship.ActiveEnemies[i] == null)
                {
                    EnemySpaceship.ActiveEnemies.RemoveAt(i);
                }
            }

            if (m_waitingForNextWave)
            {
                bool skipRequested = false;
                if (!IsUpgradeMenuOpen)
                {
                    if (Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame)
                    {
                        skipRequested = true;
                    }
                    if (Gamepad.current != null && Gamepad.current.dpad.right.wasPressedThisFrame)
                    {
                        skipRequested = true;
                    }
                }

                if (skipRequested)
                {
                    PlayUISound(m_modernClickSfx, 0.9f);
                    m_nextWaveCountdown = 0f;
                    m_waitingForNextWave = false;
                    StartNextWave();
                    Debug.Log($"[GameManager] Intermission skipped via Right Arrow. Launching Wave {m_currentWave}!");
                    return;
                }

                m_nextWaveCountdown -= dt;
                if (m_nextWaveCountdown <= 0f)
                {
                    m_nextWaveCountdown = 0f;
                    m_waitingForNextWave = false;
                    StartNextWave();
                }
            }
            else if (m_waveInProgress)
            {
                // Jeda aman setelah beralih ke mode pesawat agar pemain sempat menjauh dari stasiun.
                if (m_waveSpawnGraceTimer > 0f)
                {
                    m_waveSpawnGraceTimer -= dt;
                    return;
                }

                if (m_waveRemainingDuration > 0f)
                {
                    m_waveRemainingDuration -= dt;

                    if (m_waveRemainingDuration > 0f)
                    {
                        int activeCount = EnemySpaceship.ActiveEnemies.Count;
                        if (activeCount < m_currentWaveMaxActiveEnemies)
                        {
                            // Percepat kedatangan bantuan musuh bila hanya sedikit musuh tersisa di arena.
                            if (activeCount <= 1 && m_nextReinforcementSpawnTimer > 0.75f)
                            {
                                m_nextReinforcementSpawnTimer = 0.75f;
                            }

                            m_nextReinforcementSpawnTimer -= dt;
                            if (m_nextReinforcementSpawnTimer <= 0f)
                            {
                                SpawnReinforcementEnemy();
                                float interval = Mathf.Max(1.6f, 3.4f - (m_currentWave - 1) * 0.25f);
                                m_nextReinforcementSpawnTimer = interval * Random.Range(0.85f, 1.15f);
                            }
                        }
                    }
                    else
                    {
                        m_waveRemainingDuration = 0f;
                        if (!m_waveTimeExpiredAlertShown && EnemySpaceship.ActiveEnemies.Count > 0)
                        {
                            m_waveTimeExpiredAlertShown = true;
                            ShowWaveBanner(
                                $"WAVE {m_currentWave} TIME EXPIRED!",
                                $"ELIMINATE ALL {EnemySpaceship.ActiveEnemies.Count} REMAINING HOSTILES TO ADVANCE",
                                3.5f
                            );
                        }
                    }
                }

                // Wave dinyatakan selesai hanya setelah timer habis DAN seluruh musuh tersisa dihancurkan.
                if (m_waveSpawnGraceTimer <= 0f && m_waveRemainingDuration <= 0f &&
                    EnemySpaceship.ActiveEnemies.Count == 0 && m_waveTotalSpawnedCount > 0)
                {
                    m_waveInProgress = false;
                    m_waitingForNextWave = true;
                    m_currentWaveTotalCountdown = Mathf.Max(1f, m_timeBetweenWaves);
                    m_nextWaveCountdown = m_currentWaveTotalCountdown;

                    // Kembalikan pemain ke interior stasiun dalam mode karakter saat jeda antar wave.
                    if (SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting)
                    {
                        SpaceshipController.Instance.SetPilotingMode(false);
                    }

                    int waveClearScrap = m_scrapWaveClearBase + Mathf.Max(0, m_currentWave - 1) * 15;
                    AddScrap(waveClearScrap);

                    ShowWaveBanner(
                        $"WAVE {m_currentWave} CLEARED! (+{waveClearScrap} SCRAP)",
                        "DOCKED AT STATION — VISIT POWER TERMINAL OR PRESS [→] TO SKIP",
                        5.0f
                    );

                    // Bonus perbaikan moderat untuk perisai stasiun dan lambung pesawat antar wave.
                    m_stationCurrentHealth = Mathf.Min(m_stationMaxHealth, m_stationCurrentHealth + m_stationMaxHealth * 0.15f);
                    GameEvents.RaiseStationHealthChanged(m_stationCurrentHealth, m_stationMaxHealth);
                    GameEvents.RaiseWaveCleared(m_currentWave);
                    if (SpaceshipController.Instance != null)
                    {
                        SpaceshipController.Instance.shipCurrentHealth = Mathf.Min(
                            SpaceshipController.Instance.shipMaxHealth,
                            SpaceshipController.Instance.shipCurrentHealth + SpaceshipController.Instance.shipMaxHealth * 0.20f
                        );
                    }
                }
            }
        }

        private void StartNextWave()
        {
            PowerTerminalUI.CloseIfOpen();
            HoloTable.CloseIfOpen();

            m_currentWave++;
            GameEvents.RaiseWaveStarted(m_currentWave);

            // Tingkatkan batas musuh aktif seiring naiknya nomor wave.
            m_currentWaveMaxActiveEnemies = Mathf.Min(
                m_maxConcurrentEnemies,
                m_baseEnemiesPerWave + (m_currentWave - 1) * m_extraEnemiesPerWave
            );

            m_waveRemainingDuration = Mathf.Max(10f, m_waveDuration);
            m_waveTotalSpawnedCount = 0;
            m_waveTimeExpiredAlertShown = false;
            m_waveInProgress = true;
            m_waveSpawnGraceTimer = Mathf.Max(1f, m_enemySpawnDelayAfterModeSwitch);
            m_nextReinforcementSpawnTimer = m_waveSpawnGraceTimer + 3.5f;

            // Luncurkan pemain otomatis ke mode pesawat saat wave dimulai.
            if (SpaceshipController.Instance != null && !SpaceshipController.Instance.isPiloting)
            {
                SpaceshipController.Instance.SetPilotingMode(true);
            }

            int initialSquadSize = Mathf.Min(m_currentWaveMaxActiveEnemies, 2 + ((m_currentWave - 1) / 2));

            ShowWaveBanner(
                $"WAVE {m_currentWave} — INTERCEPTOR LAUNCHED!",
                $"SCANNERS ACTIVE — HOSTILES WARPING IN {m_waveSpawnGraceTimer:0}s",
                m_waveSpawnGraceTimer
            );
            StartCoroutine(SpawnWaveCoroutine(m_currentWave, initialSquadSize));
        }

        private IEnumerator SpawnWaveCoroutine(int waveNum, int initialCount)
        {
            EnsureEnemyPrefabLoaded();

            while (m_waveSpawnGraceTimer > 0f)
            {
                if (IsGameOver || IsInDestructionSequence || !m_waveInProgress)
                    yield break;

                yield return null;
            }

            if (IsGameOver || IsInDestructionSequence || !m_waveInProgress)
                yield break;

            ShowWaveBanner(
                $"WARNING — WAVE {waveNum} ASSAULT INBOUND!",
                $"HOSTILE JUMPSPACE WARP CONFIRMED — DEFEND THE STATION! ({initialCount} TARGETS)",
                4.0f
            );

            float baseAngle = Random.Range(0f, 360f);
            for (int i = 0; i < initialCount; i++)
            {
                if (IsGameOver || IsInDestructionSequence || !m_waveInProgress || m_waveRemainingDuration <= 0f)
                    yield break;

                if (EnemySpaceship.ActiveEnemies.Count >= m_currentWaveMaxActiveEnemies)
                    yield break;

                float angleDeg = baseAngle + (360f / Mathf.Max(1, initialCount)) * i + Random.Range(-18f, 18f);
                SpawnEnemyAtAngle(angleDeg, waveNum);

                yield return new WaitForSeconds(0.40f);
            }
        }

        private void SpawnReinforcementEnemy()
        {
            if (IsGameOver || IsInDestructionSequence || !m_waveInProgress || m_waveRemainingDuration <= 0f) return;
            if (EnemySpaceship.ActiveEnemies.Count >= m_currentWaveMaxActiveEnemies) return;

            EnsureEnemyPrefabLoaded();
            float randomAngleDeg = Random.Range(0f, 360f);
            SpawnEnemyAtAngle(randomAngleDeg, m_currentWave);
        }

        private void SpawnEnemyAtAngle(float angleDeg, int waveNum)
        {
            float distance = Random.Range(115f, 155f);
            float height = Random.Range(16f, 44f);

            Vector3 exitPos = AsteroidGravityField.GetOrbitalShellPosition(m_stationCenterPosition, angleDeg, distance, height);
            Vector3 spawnUp = AsteroidGravityField.GetUpAxis(exitPos);

            Vector3 toStation = (m_stationCenterPosition - exitPos).normalized;
            Vector3 lookUp = Mathf.Abs(Vector3.Dot(toStation, spawnUp)) < 0.96f ? spawnUp : Vector3.up;
            Quaternion exitRot = Quaternion.LookRotation(toStation, lookUp);

            SpawnSingleEnemyFromJumpspace(exitPos, exitRot, waveNum, m_waveTotalSpawnedCount);
            m_waveTotalSpawnedCount++;
        }

        private void SpawnSingleEnemyFromJumpspace(Vector3 exitPos, Quaternion exitRot, int waveNum, int unitIdx)
        {
            GameObject enemyObj;
            if (m_enemyShipPrefab != null)
            {
                enemyObj = Instantiate(m_enemyShipPrefab, exitPos, exitRot);
            }
            else
            {
                enemyObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                enemyObj.transform.position = exitPos;
                enemyObj.transform.rotation = exitRot;
            }

            enemyObj.name = $"StarSparrow17_Enemy_W{waveNum}_{unitIdx + 1}";

            EnemySpaceship enemyCtrl = enemyObj.GetComponent<EnemySpaceship>();
            if (enemyCtrl == null)
            {
                enemyCtrl = enemyObj.AddComponent<EnemySpaceship>();
            }

            enemyCtrl.InitializeWithJumpspace(exitPos, exitRot, waveNum, unitIdx);

            if (m_enemyBehaviorGraph != null)
            {
                BehaviorGraphAgent agent = enemyObj.GetComponent<BehaviorGraphAgent>();
                if (agent == null)
                {
                    agent = enemyObj.AddComponent<BehaviorGraphAgent>();
                }
                agent.Graph = m_enemyBehaviorGraph;
                enemyCtrl.useExternalBehaviorTree = true;
            }
        }
    }
}
