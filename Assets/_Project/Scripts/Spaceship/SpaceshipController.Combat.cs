using UnityEngine;
using UnityEngine.InputSystem;
using SpaceDorr.Core;
using SpaceDorr.Combat;
using SpaceDorr.Player;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Bagian penguncian target (lock-on), penembakan meriam plasma pesawat,
    /// serta sistem upgrade pesawat di Power Terminal untuk <see cref="SpaceshipController"/>.
    /// </summary>
    public partial class SpaceshipController
    {
        /// <summary>
        /// Mengunci musuh terdekat di depan kamera atau berpindah ke musuh berikutnya.
        /// </summary>
        public void ToggleOrCycleTargetLock()
        {
            if (EnemySpaceship.ActiveEnemies.Count == 0)
            {
                LockedEnemy = null;
                return;
            }

            Camera cam = Camera.main;
            Vector3 refPos = m_isPiloting ? transform.position : (cam != null ? cam.transform.position : transform.position);
            Vector3 refFwd = cam != null ? cam.transform.forward : transform.forward;

            if (LockedEnemy == null)
            {
                EnemySpaceship bestFront = null;
                float bestScore = float.MaxValue;

                for (int i = 0; i < EnemySpaceship.ActiveEnemies.Count; i++)
                {
                    EnemySpaceship candidate = EnemySpaceship.ActiveEnemies[i];
                    if (candidate == null || candidate.currentHealth <= 0f) continue;

                    Vector3 toEnemy = candidate.transform.position - refPos;
                    float score = Vector3.Angle(refFwd, toEnemy) * 2.5f + toEnemy.magnitude * 0.25f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestFront = candidate;
                    }
                }
                LockedEnemy = bestFront;
            }
            else if (EnemySpaceship.ActiveEnemies.Count == 1)
            {
                LockedEnemy = null;
            }
            else
            {
                int nextIdx = (EnemySpaceship.ActiveEnemies.IndexOf(LockedEnemy) + 1) % EnemySpaceship.ActiveEnemies.Count;
                LockedEnemy = EnemySpaceship.ActiveEnemies[nextIdx];
            }
        }

        /// <summary>Otomatis memindahkan lock ke musuh terdekat bila target terkunci hancur.</summary>
        public void OnLockedEnemyDestroyed(EnemySpaceship destroyed)
        {
            if (LockedEnemy == destroyed)
            {
                LockedEnemy = EnemySpaceship.FindNearestEnemy(transform.position, out _);
            }
        }

        /// <summary>Mengembalikan seluruh level dan statistik upgrade pesawat ke nilai dasar.</summary>
        public void ResetUpgrades()
        {
            RecordBaseUpgradeStats();
            m_blasterDamageLevel = 1;
            m_fireRateLevel = 1;
            m_hullShieldLevel = 1;
            m_thrusterSpeedLevel = 1;

            m_laserBoltDamage = m_baseLaserDamage;
            m_fireRate = m_baseFireRate;
            m_shipMaxHealth = m_baseShipMaxHealth;
            m_shipCurrentHealth = m_shipMaxHealth;
            m_maxCruiseSpeed = m_baseMaxCruiseSpeed;
            m_maxBoostSpeed = m_baseMaxBoostSpeed;
            UpdateBottomHealthBarsUI();
        }

        public int GetUpgradeLevel(ShipUpgradeType type)
        {
            switch (type)
            {
                case ShipUpgradeType.BlasterDamage: return m_blasterDamageLevel;
                case ShipUpgradeType.FireRate: return m_fireRateLevel;
                case ShipUpgradeType.HullShield: return m_hullShieldLevel;
                case ShipUpgradeType.ThrusterSpeed: return m_thrusterSpeedLevel;
                default: return 1;
            }
        }

        public int GetUpgradeCost(ShipUpgradeType type)
        {
            switch (GetUpgradeLevel(type))
            {
                case 1: return 60;
                case 2: return 110;
                case 3: return 170;
                case 4: return 250;
                default: return 0;
            }
        }

        public string GetUpgradeStatSummary(ShipUpgradeType type)
        {
            RecordBaseUpgradeStats();
            bool isMax = GetUpgradeLevel(type) >= k_MaxUpgradeLevel;

            switch (type)
            {
                case ShipUpgradeType.BlasterDamage:
                    return isMax ? $"DMG: {m_laserBoltDamage:0} (MAX)" : $"DMG: {m_laserBoltDamage:0}  ->  {m_laserBoltDamage + 6f:0}";
                case ShipUpgradeType.FireRate:
                    return isMax ? $"ROF: {m_fireRate:0.0}/s (MAX)" : $"ROF: {m_fireRate:0.0}/s  ->  {m_fireRate + 1.8f:0.0}/s";
                case ShipUpgradeType.HullShield:
                    return isMax ? $"MAX HP: {m_shipMaxHealth:0} (MAX)" : $"MAX HP: {m_shipMaxHealth:0}  ->  {m_shipMaxHealth + 75f:0}";
                case ShipUpgradeType.ThrusterSpeed:
                    return isMax ? $"BOOST: {m_maxBoostSpeed:0} m/s (MAX)" : $"BOOST: {m_maxBoostSpeed:0}  ->  {m_maxBoostSpeed + 10f:0} m/s";
                default:
                    return "";
            }
        }

        /// <summary>Menerapkan satu tingkat upgrade pesawat jika belum mencapai level maksimum.</summary>
        public bool ApplyUpgrade(ShipUpgradeType type)
        {
            RecordBaseUpgradeStats();
            if (GetUpgradeLevel(type) >= k_MaxUpgradeLevel) return false;

            switch (type)
            {
                case ShipUpgradeType.BlasterDamage:
                    m_blasterDamageLevel++;
                    m_laserBoltDamage = m_baseLaserDamage + (m_blasterDamageLevel - 1) * 6f;
                    break;
                case ShipUpgradeType.FireRate:
                    m_fireRateLevel++;
                    m_fireRate = m_baseFireRate + (m_fireRateLevel - 1) * 1.8f;
                    break;
                case ShipUpgradeType.HullShield:
                    m_hullShieldLevel++;
                    float oldMax = m_shipMaxHealth;
                    m_shipMaxHealth = m_baseShipMaxHealth + (m_hullShieldLevel - 1) * 75f;
                    m_shipCurrentHealth = Mathf.Min(m_shipMaxHealth, m_shipCurrentHealth + (m_shipMaxHealth - oldMax));
                    break;
                case ShipUpgradeType.ThrusterSpeed:
                    m_thrusterSpeedLevel++;
                    m_maxCruiseSpeed = m_baseMaxCruiseSpeed + (m_thrusterSpeedLevel - 1) * 6f;
                    m_maxBoostSpeed = m_baseMaxBoostSpeed + (m_thrusterSpeedLevel - 1) * 10f;
                    break;
            }

            UpdateBottomHealthBarsUI();
            return true;
        }

        private void RecordBaseUpgradeStats()
        {
            if (m_baseStatsRecorded) return;
            m_baseLaserDamage = m_laserBoltDamage;
            m_baseFireRate = m_fireRate;
            m_baseShipMaxHealth = m_shipMaxHealth;
            m_baseMaxCruiseSpeed = m_maxCruiseSpeed;
            m_baseMaxBoostSpeed = m_maxBoostSpeed;
            m_baseStatsRecorded = true;
        }

        private void HandleTargetLockInput()
        {
            if (LockedEnemy != null && LockedEnemy.currentHealth <= 0f) LockedEnemy = null;

            bool lockPressed =
                (Gamepad.current != null && (Gamepad.current.leftShoulder.wasPressedThisFrame || Gamepad.current.rightStickButton.wasPressedThisFrame)) ||
                (Keyboard.current != null && (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame);

            if (lockPressed) ToggleOrCycleTargetLock();
        }

        private void HandleWeaponShooting()
        {
            bool fireTriggered =
                (Gamepad.current != null && Gamepad.current.rightShoulder.isPressed) ||
                (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                (Keyboard.current != null && Keyboard.current.fKey.isPressed);

            if (fireTriggered && Time.time >= m_nextFireTime)
            {
                m_nextFireTime = Time.time + (1f / Mathf.Max(1f, m_fireRate));
                FirePlasmaSalvo();
            }
        }

        private void FirePlasmaSalvo()
        {
            Vector3[] activeOffsets = m_alternateWeaponSalvo ? m_wingPlasmaMuzzleOffsets : m_bellyCannonMuzzleOffsets;
            if (activeOffsets == null || activeOffsets.Length == 0)
            {
                activeOffsets = new Vector3[] { new Vector3(0f, 0f, 3.60f) };
            }
            m_alternateWeaponSalvo = !m_alternateWeaponSalvo;

            float boltSpeed = m_laserBoltSpeed + Mathf.Max(0f, CurrentSpeed);
            for (int i = 0; i < activeOffsets.Length; i++)
            {
                Vector3 muzzleWorldPos = transform.TransformPoint(activeOffsets[i]);
                Quaternion boltRotation = transform.rotation;

                if (LockedEnemy != null && LockedEnemy.currentHealth > 0f)
                {
                    Vector3 toTarget = (LockedEnemy.transform.position - muzzleWorldPos).normalized;
                    if (Vector3.Angle(transform.forward, toTarget) <= 28f)
                    {
                        Vector3 assistedDir = Vector3.Slerp(transform.forward, toTarget, 0.85f).normalized;
                        Vector3 boltUp = m_enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(muzzleWorldPos) : Vector3.up;
                        if (Mathf.Abs(Vector3.Dot(assistedDir, boltUp)) > 0.96f) boltUp = transform.up;
                        boltRotation = Quaternion.LookRotation(assistedDir, boltUp);
                    }
                }

                LaserBolt.SpawnBolt(muzzleWorldPos, boltRotation, boltSpeed, m_laserBoltLifetime, transform, LaserBolt.Faction.Friendly, m_laserBoltDamage, false);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayBlasterShot(true, transform.position);

            m_muzzleFlashIntensity = 26f;
            if (m_muzzleFlashLight != null) m_muzzleFlashLight.intensity = m_muzzleFlashIntensity;
        }
    }
}
