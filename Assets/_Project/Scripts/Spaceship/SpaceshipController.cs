using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Combat;
using SpaceDorr.UI;
using SpaceDorr.Environment;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Kontroler utama pesawat pemain (StarSparrow21): mode piloting & docking stasiun,
    /// manajemen HP & damage, getaran gamepad (rumble), serta koordinasi modul terbang, tempur, dan HUD.
    /// </summary>
    [ExecuteAlways]
    public partial class SpaceshipController : MonoBehaviour
    {
        public enum ShipUpgradeType
        {
            BlasterDamage,
            FireRate,
            HullShield,
            ThrusterSpeed
        }

        public const int k_MaxUpgradeLevel = 5;

        /// <summary>Alias kompatibilitas untuk skrip lama.</summary>
        public const int MaxUpgradeLevel = k_MaxUpgradeLevel;

        [Header("Mode Switching & Station Teleport")]
        [FormerlySerializedAs("isPiloting")]
        [Tooltip("Status apakah pemain sedang mengemudikan pesawat.")]
        [SerializeField] private bool m_isPiloting;

        [FormerlySerializedAs("characterPlayer")]
        [Tooltip("Referensi ke karakter pemain (otomatis dicari bila kosong).")]
        [SerializeField] private MovementInput m_characterPlayer;

        [FormerlySerializedAs("thirdPersonCamera")]
        [Tooltip("Referensi ke kamera utama (otomatis dicari bila kosong).")]
        [SerializeField] private ThirdPersonCamera m_thirdPersonCamera;

        [Header("Station Teleport & Docking Points")]
        [FormerlySerializedAs("stationTeleportTransform")]
        [SerializeField] private Transform m_stationTeleportTransform;

        [FormerlySerializedAs("stationCharacterSpawnPosition")]
        [SerializeField] private Vector3 m_stationCharacterSpawnPosition = new Vector3(3.2f, -0.08f, 0f);

        [FormerlySerializedAs("stationCharacterSpawnRotation")]
        [SerializeField] private Quaternion m_stationCharacterSpawnRotation = Quaternion.identity;

        [FormerlySerializedAs("spaceshipHangarDockPosition")]
        [SerializeField] private Vector3 m_spaceshipHangarDockPosition = new Vector3(-18.31f, 1.74f, 0f);

        [FormerlySerializedAs("spaceshipHangarDockRotation")]
        [SerializeField] private Quaternion m_spaceshipHangarDockRotation = Quaternion.identity;

        [Header("Weapon & Target Lock-On System")]
        [FormerlySerializedAs("fireRate")]
        [SerializeField] private float m_fireRate = 8.5f;

        [FormerlySerializedAs("laserBoltSpeed")]
        [SerializeField] private float m_laserBoltSpeed = 240f;

        [FormerlySerializedAs("laserBoltLifetime")]
        [SerializeField] private float m_laserBoltLifetime = 2.2f;

        [FormerlySerializedAs("laserBoltDamage")]
        [SerializeField] private float m_laserBoltDamage = 22f;

        [FormerlySerializedAs("isUsingGamepad")]
        [SerializeField] private bool m_isUsingGamepad = true;

        [Header("Weapon Muzzle Offsets (Local Space)")]
        [FormerlySerializedAs("wingPlasmaMuzzleOffsets")]
        [Tooltip("Offset laras meriam sayap dalam local space pesawat (bisa diedit manual di Inspector).")]
        [SerializeField] private Vector3[] m_wingPlasmaMuzzleOffsets = new Vector3[]
        {
            new Vector3(-4.20f, -2.05f, 1.50f),
            new Vector3( 4.20f, -2.05f, 1.50f)
        };

        [FormerlySerializedAs("bellyCannonMuzzleOffsets")]
        [Tooltip("Offset laras meriam bawah dalam local space pesawat (bisa diedit manual di Inspector).")]
        [SerializeField] private Vector3[] m_bellyCannonMuzzleOffsets = new Vector3[]
        {
            new Vector3(-0.36f, -1.03f, 3.60f),
            new Vector3( 0.36f, -1.03f, 3.60f)
        };

        [Header("Health System & Bottom Slider UI")]
        [FormerlySerializedAs("characterMaxHealth")]
        [SerializeField] private float m_characterMaxHealth = 100f;

        [FormerlySerializedAs("characterCurrentHealth")]
        [SerializeField] private float m_characterCurrentHealth = 100f;

        [FormerlySerializedAs("shipMaxHealth")]
        [SerializeField] private float m_shipMaxHealth = 350f;

        [FormerlySerializedAs("shipCurrentHealth")]
        [SerializeField] private float m_shipCurrentHealth = 350f;

        [Header("Flight Propulsion (RT = Throttle, LT = Brake)")]
        [FormerlySerializedAs("maxCruiseSpeed")]
        [SerializeField] private float m_maxCruiseSpeed = 42f;

        [FormerlySerializedAs("maxBoostSpeed")]
        [SerializeField] private float m_maxBoostSpeed = 72f;

        [FormerlySerializedAs("maxReverseSpeed")]
        [SerializeField] private float m_maxReverseSpeed = 12f;

        [FormerlySerializedAs("forwardAcceleration")]
        [SerializeField] private float m_forwardAcceleration = 32f;

        [FormerlySerializedAs("brakeDeceleration")]
        [SerializeField] private float m_brakeDeceleration = 48f;

        [FormerlySerializedAs("passiveSpaceDrag")]
        [SerializeField] private float m_passiveSpaceDrag = 4.5f;

        [Header("Afterburner Overdrive (R3 / C Key)")]
        [FormerlySerializedAs("overdriveDuration")]
        [SerializeField] private float m_overdriveDuration = 2.4f;

        [FormerlySerializedAs("overdriveCooldown")]
        [SerializeField] private float m_overdriveCooldown = 7.5f;

        [FormerlySerializedAs("overdriveSpeedMultiplier")]
        [SerializeField] private float m_overdriveSpeedMultiplier = 1.85f;

        [Header("Flight Maneuvering & Banking")]
        [FormerlySerializedAs("pitchSpeed")]
        [SerializeField] private float m_pitchSpeed = 78f;

        [FormerlySerializedAs("yawSpeed")]
        [SerializeField] private float m_yawSpeed = 85f;

        [FormerlySerializedAs("maxBankAngle")]
        [SerializeField] private float m_maxBankAngle = 48f;

        [FormerlySerializedAs("bankSmoothSpeed")]
        [SerializeField] private float m_bankSmoothSpeed = 6.5f;

        [FormerlySerializedAs("autoLevelRollSpeed")]
        [SerializeField] private float m_autoLevelRollSpeed = 4.0f;

        [FormerlySerializedAs("steeringSmoothTime")]
        [Range(0.02f, 0.3f)] [SerializeField] private float m_steeringSmoothTime = 0.09f;

        [FormerlySerializedAs("lowSpeedStrafeFactor")]
        [SerializeField] private float m_lowSpeedStrafeFactor = 8f;

        [FormerlySerializedAs("invertFlightPitch")]
        [SerializeField] private bool m_invertFlightPitch;

        [FormerlySerializedAs("alignToCameraWhenThrusting")]
        [SerializeField] private bool m_alignToCameraWhenThrusting = true;

        [FormerlySerializedAs("cameraAlignStrength")]
        [SerializeField] private float m_cameraAlignStrength = 1.6f;

        [Header("Asteroid Spherical Gravity (Orbital Flight)")]
        [FormerlySerializedAs("enableAsteroidGravity")]
        [SerializeField] private bool m_enableAsteroidGravity = true;

        [FormerlySerializedAs("gravityPullStrength")]
        [SerializeField] private float m_gravityPullStrength = 6.5f;

        [FormerlySerializedAs("gravityAlignSpeed")]
        [SerializeField] private float m_gravityAlignSpeed = 55f;

        [FormerlySerializedAs("minAltitudeAboveAsteroid")]
        [SerializeField] private float m_minAltitudeAboveAsteroid = 14f;

        [Header("Asteroid Collision & Crash Explosion")]
        [FormerlySerializedAs("explodeOnAsteroidImpact")]
        [SerializeField] private bool m_explodeOnAsteroidImpact = true;

        [FormerlySerializedAs("asteroidImpactRadius")]
        [SerializeField] private float m_asteroidImpactRadius = 2.6f;

        [FormerlySerializedAs("launchImpactGraceSeconds")]
        [SerializeField] private float m_launchImpactGraceSeconds = 1.4f;

        [Header("Power Terminal Ship Upgrades (Lv1 - Lv5)")]
        [FormerlySerializedAs("blasterDamageLevel")]
        [SerializeField] private int m_blasterDamageLevel = 1;

        [FormerlySerializedAs("fireRateLevel")]
        [SerializeField] private int m_fireRateLevel = 1;

        [FormerlySerializedAs("hullShieldLevel")]
        [SerializeField] private int m_hullShieldLevel = 1;

        [FormerlySerializedAs("thrusterSpeedLevel")]
        [SerializeField] private int m_thrusterSpeedLevel = 1;

        [Header("Ship Lighting Rig")]
        [FormerlySerializedAs("enableShipLighting")]
        [SerializeField] private bool m_enableShipLighting = true;

        [FormerlySerializedAs("hullKeyLightIntensity")]
        [SerializeField] private float m_hullKeyLightIntensity = 18f;

        [FormerlySerializedAs("hullRimLightIntensity")]
        [SerializeField] private float m_hullRimLightIntensity = 10f;

        [FormerlySerializedAs("thrusterBaseIntensity")]
        [SerializeField] private float m_thrusterBaseIntensity = 8f;

        [FormerlySerializedAs("thrusterBoostIntensity")]
        [SerializeField] private float m_thrusterBoostIntensity = 35f;

        // Status internal upgrade
        private bool m_baseStatsRecorded;
        private float m_baseLaserDamage;
        private float m_baseFireRate;
        private float m_baseShipMaxHealth;
        private float m_baseMaxCruiseSpeed;
        private float m_baseMaxBoostSpeed;

        // Status internal terbang & overdrive
        private Vector2 m_smoothedSteer;
        private Vector2 m_steerVelocity;
        private float m_currentRoll;
        private float m_rollVelocity;
        private Quaternion m_baseOrientation;
        private Vector3 m_radialGravityVelocity;
        private float m_launchImpactGraceTimer;
        private float m_overdriveActiveTimer;
        private float m_overdriveCooldownTimer;
        private SpaceshipOverdriveVFX m_overdriveVfx;
        private Vector3 m_initialIdlePosition;
        private bool m_idleOriginRecorded;

        // Status internal senjata
        private float m_nextFireTime;
        private bool m_alternateWeaponSalvo;
        private Light m_muzzleFlashLight;
        private float m_muzzleFlashIntensity;

        // Status internal lampu, renderer, HUD & rumble
        private Transform m_lightingRigRoot;
        private Light m_topKeyLight;
        private Light m_bottomRimLight;
        private Light m_frontRimLight;
        private Light m_thrusterLight;
        private Light m_leftHeadlight;
        private Light m_rightHeadlight;
        private Transform[] m_thrusterFlames;

        private Renderer[] m_characterRenderers;
        private Renderer[] m_shipRenderers;
        private TextMeshProUGUI m_shipHullValueTMP;
        private TextMeshProUGUI m_shipSpeedTMP;
        private TextMeshProUGUI m_charHpValueTMP;
        private Image m_shipHullFillImg;
        private Image m_shipOverdriveFillImg;
        private Image m_charHpFillImg;
        private GameObject m_shipHudBarPanel;
        private GameObject m_charHudBarPanel;
        private Coroutine m_activeRumbleCoroutine;

        /// <summary>Instance singleton aktif pesawat pemain.</summary>
        public static SpaceshipController Instance { get; private set; }

        public EnemySpaceship LockedEnemy { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / Mathf.Max(1f, m_maxBoostSpeed));
        public float CurrentThrottleInput { get; private set; }
        public float CurrentBrakeInput { get; private set; }
        public Vector2 CurrentSteerInput { get; private set; }
        public float CurrentBankAngle { get; private set; }
        public Vector3 CurrentVelocity { get; private set; }

        public bool IsOverdriveActive => m_overdriveActiveTimer > 0f;
        public float OverdriveActiveNormalized => m_overdriveDuration > 0f ? Mathf.Clamp01(m_overdriveActiveTimer / m_overdriveDuration) : 0f;
        public float OverdriveCooldownNormalized => m_overdriveCooldown > 0f ? Mathf.Clamp01(1f - (m_overdriveCooldownTimer / m_overdriveCooldown)) : 0f;

        // Properti kompatibilitas publik untuk caller lintas modul
        public bool isPiloting { get => m_isPiloting; set => m_isPiloting = value; }
        public MovementInput characterPlayer { get => m_characterPlayer; set => m_characterPlayer = value; }
        public ThirdPersonCamera thirdPersonCamera { get => m_thirdPersonCamera; set => m_thirdPersonCamera = value; }
        public bool isUsingGamepad { get => m_isUsingGamepad; set => m_isUsingGamepad = value; }
        public bool enableAsteroidGravity { get => m_enableAsteroidGravity; set => m_enableAsteroidGravity = value; }
        public float shipMaxHealth { get => m_shipMaxHealth; set => m_shipMaxHealth = value; }
        public float shipCurrentHealth { get => m_shipCurrentHealth; set => m_shipCurrentHealth = value; }
        public float characterMaxHealth { get => m_characterMaxHealth; set => m_characterMaxHealth = value; }
        public float characterCurrentHealth { get => m_characterCurrentHealth; set => m_characterCurrentHealth = value; }
        public Vector3[] wingPlasmaMuzzleOffsets { get => m_wingPlasmaMuzzleOffsets; set => m_wingPlasmaMuzzleOffsets = value; }
        public Vector3[] bellyCannonMuzzleOffsets { get => m_bellyCannonMuzzleOffsets; set => m_bellyCannonMuzzleOffsets = value; }

        private void OnEnable()
        {
            Instance = this;
            EnsureShipLightingRig();
            EnsureBottomHealthBarsUI();
            SpaceshipNPC.EnsureAllAllyNPCsSetup();
            GameManager.EnsureGameManagerInScene();
            AudioManager.EnsureAudioManagerInScene();

            if (Application.isPlaying)
            {
                m_baseOrientation = transform.rotation;
                m_initialIdlePosition = transform.position;
                m_idleOriginRecorded = true;
                SetShipRenderersVisible(true);
            }
        }

        private void OnDisable()
        {
            StopRumble();
        }

        private void Start()
        {
            Instance = this;
            EnsureShipLightingRig();
            EnsureBottomHealthBarsUI();
            SpaceshipNPC.EnsureAllAllyNPCsSetup();
            GameManager.EnsureGameManagerInScene();
            AudioManager.EnsureAudioManagerInScene();
            if (Application.isPlaying) AsteroidGravityField.EnsureInScene();

            if (!Application.isPlaying) return;

            SetShipRenderersVisible(true);
            m_baseOrientation = transform.rotation;
            Vector3 initUp = m_enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(transform.position) : Vector3.up;
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, initUp);
            if (flatForward.sqrMagnitude > 0.001f)
            {
                m_baseOrientation = Quaternion.LookRotation(flatForward.normalized, initUp);
                transform.rotation = m_baseOrientation;
            }

            if (m_characterPlayer == null) m_characterPlayer = FindAnyObjectByType<MovementInput>();
            if (m_characterPlayer != null)
            {
                m_stationCharacterSpawnPosition = m_characterPlayer.transform.position;
                m_stationCharacterSpawnRotation = m_characterPlayer.transform.rotation;
            }

            if (m_thirdPersonCamera == null && Camera.main != null)
            {
                m_thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();
            }

            if (!m_idleOriginRecorded)
            {
                m_initialIdlePosition = transform.position;
                m_spaceshipHangarDockPosition = transform.position;
                m_spaceshipHangarDockRotation = transform.rotation;
                m_idleOriginRecorded = true;
            }

            if (AudioManager.Instance != null) AudioManager.Instance.SetSpaceshipAudioMode(m_isPiloting, forceRefresh: true);

            if (m_shipMaxHealth < 250f)
            {
                m_shipMaxHealth = 350f;
                m_shipCurrentHealth = m_shipMaxHealth;
            }

            RecordBaseUpgradeStats();
            ResetUpgrades();
            EnsureBottomHealthBarsUI();
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                if (m_enableShipLighting && m_lightingRigRoot == null) EnsureShipLightingRig();
                EnsureBottomHealthBarsUI();
                return;
            }

            DetectActiveInputDevice();

            if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused || GameManager.Instance.IsInDestructionSequence))
            {
                return;
            }

            HandleTargetLockInput();
            if (m_isPiloting) HandleWeaponShooting();

            float dt = Time.deltaTime;
            if (m_isPiloting) SimulateActiveFlight(dt);
            else SimulateStationaryHover(dt);

            UpdateDynamicLightingAndThrusters(dt);
            UpdateBottomHealthBarsUI();
        }

        /// <summary>
        /// Memindahkan pemain antara mode berjalan di stasiun dan mode mengemudikan pesawat.
        /// </summary>
        public void SetPilotingMode(bool active)
        {
            m_isPiloting = active;

            if (m_characterPlayer == null) m_characterPlayer = FindAnyObjectByType<MovementInput>();
            if (m_thirdPersonCamera == null && Camera.main != null) m_thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();

            if (m_characterPlayer != null)
            {
                if (m_characterRenderers == null || m_characterRenderers.Length == 0)
                {
                    m_characterRenderers = m_characterPlayer.GetComponentsInChildren<Renderer>(true);
                }

                bool showCharacterMeshes = !m_isPiloting && !m_characterPlayer.ShouldHideCharacterVisuals();
                for (int i = 0; i < m_characterRenderers.Length; i++)
                {
                    if (m_characterRenderers[i] != null) m_characterRenderers[i].enabled = showCharacterMeshes;
                }

                CharacterController charController = m_characterPlayer.GetComponent<CharacterController>();
                if (charController != null) charController.enabled = !m_isPiloting;
                m_characterPlayer.enabled = !m_isPiloting;

                if (m_isPiloting)
                {
                    m_characterPlayer.transform.position = transform.position - transform.up * 1.5f;
                    CurrentSpeed = m_maxCruiseSpeed * 0.45f;
                }
                else
                {
                    if (charController != null) charController.enabled = false;
                    m_characterPlayer.transform.SetPositionAndRotation(
                        m_stationTeleportTransform != null ? m_stationTeleportTransform.position : m_stationCharacterSpawnPosition,
                        m_stationTeleportTransform != null ? m_stationTeleportTransform.rotation : m_stationCharacterSpawnRotation
                    );
                    if (charController != null) charController.enabled = true;

                    transform.SetPositionAndRotation(
                        m_spaceshipHangarDockPosition != Vector3.zero ? m_spaceshipHangarDockPosition : m_initialIdlePosition,
                        m_spaceshipHangarDockRotation != Quaternion.identity ? m_spaceshipHangarDockRotation : m_baseOrientation
                    );
                    CurrentSpeed = 0f;
                    CurrentThrottleInput = 0f;
                    CurrentBrakeInput = 0f;
                }
            }

            if (m_thirdPersonCamera != null) m_thirdPersonCamera.SetSpaceshipMode(m_isPiloting, this);

            m_radialGravityVelocity = Vector3.zero;
            m_launchImpactGraceTimer = m_isPiloting ? m_launchImpactGraceSeconds : 0f;

            if (!m_isPiloting)
            {
                m_overdriveActiveTimer = 0f;
                if (m_overdriveVfx != null) m_overdriveVfx.SetOverdriveActive(false);
            }
            else
            {
                if (m_overdriveVfx == null)
                {
                    m_overdriveVfx = GetComponent<SpaceshipOverdriveVFX>();
                if (m_overdriveVfx == null) m_overdriveVfx = gameObject.AddComponent<SpaceshipOverdriveVFX>();
                }
                m_overdriveVfx.EnsureInitialized();
                m_overdriveVfx.SetOverdriveActive(false);

                m_baseOrientation = transform.rotation;
                if (m_enableAsteroidGravity)
                {
                    AsteroidGravityField.EnsureInScene();
                    Vector3 launchUp = AsteroidGravityField.GetUpAxis(transform.position);
                    Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, launchUp);
                    if (fwd.sqrMagnitude > 0.001f)
                    {
                        m_baseOrientation = Quaternion.LookRotation(fwd.normalized, launchUp);
                        transform.rotation = m_baseOrientation;
                    }
                }
            }

            GameEvents.RaisePilotingModeChanged(m_isPiloting);
            UpdateBottomHealthBarsUI();
        }

        /// <summary>Mengurangi HP pesawat dan memicu sinematik ledakan bila hancur.</summary>
        public void TakeShipDamage(float amount)
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence)) return;

            m_shipCurrentHealth = Mathf.Max(0f, m_shipCurrentHealth - amount);
            UpdateBottomHealthBarsUI();

            if (m_shipCurrentHealth <= 0f)
            {
                SetShipRenderersVisible(false);
                if (GameManager.Instance != null) GameManager.Instance.TriggerPlayerShipDestruction(transform.position);
            }
        }

        /// <summary>Memulihkan penuh HP pesawat dan mereset cooldown Afterburner Overdrive.</summary>
        public void RefillHealthAndOverdrive()
        {
            m_shipCurrentHealth = m_shipMaxHealth;
            m_overdriveCooldownTimer = 0f;
            UpdateBottomHealthBarsUI();
        }

        /// <summary>Memunculkan ulang pesawat pemain pada posisi/rotasi tertentu dengan HP dan Overdrive penuh.</summary>
        public void RespawnShipAt(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            m_baseOrientation = rotation;
            CurrentSpeed = 0f;
            m_radialGravityVelocity = Vector3.zero;
            m_overdriveActiveTimer = 0f;
            m_overdriveCooldownTimer = 0f;
            m_launchImpactGraceTimer = m_launchImpactGraceSeconds;
            m_shipCurrentHealth = m_shipMaxHealth;
            SetShipRenderersVisible(true);
            UpdateBottomHealthBarsUI();
        }

        /// <summary>Mengurangi HP pilot saat berada di dalam stasiun.</summary>
        public void TakeCharacterDamage(float amount)
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence)) return;

            m_characterCurrentHealth = Mathf.Max(0f, m_characterCurrentHealth - amount);
            UpdateBottomHealthBarsUI();

            if (m_characterCurrentHealth <= 0f && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver("PILOT KILLED IN ACTION");
            }
        }

        /// <summary>Memicu getaran haptic gamepad dengan kurva peluruhan eksponensial.</summary>
        public static void TriggerGamepadRumble(float lowFreq = 0.85f, float highFreq = 1.0f, float duration = 0.45f)
        {
            if (Instance != null) Instance.StartRumble(lowFreq, highFreq, duration);
        }

        public void StartRumble(float lowFreq, float highFreq, float duration)
        {
            if (Gamepad.current == null) return;
            if (m_activeRumbleCoroutine != null) StopCoroutine(m_activeRumbleCoroutine);
            m_activeRumbleCoroutine = StartCoroutine(RumbleCoroutine(lowFreq, highFreq, duration));
        }

        public void StopRumble()
        {
            if (m_activeRumbleCoroutine != null)
            {
                StopCoroutine(m_activeRumbleCoroutine);
                m_activeRumbleCoroutine = null;
            }
            if (Gamepad.current != null) Gamepad.current.SetMotorSpeeds(0f, 0f);
        }

        /// <summary>Memastikan komponen ini terpasang pada StarSparrow21 di scene aktif.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void AutoAttachToSpaceshipInScene()
        {
            GameObject shipObj = GameObject.Find("StarSparrow21");
            if (shipObj == null)
            {
                Transform[] allTransforms = FindObjectsByType<Transform>();
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    Transform t = allTransforms[i];
                    if (t != null && (t.parent == null || t.parent.name.StartsWith("---")) && (t.name.StartsWith("StarSparrow21") || t.name.StartsWith("SpaceshipPlayer")))
                    {
                        shipObj = t.gameObject;
                        break;
                    }
                }
            }

            if (shipObj != null)
            {
                SpaceshipController ctrl = shipObj.GetComponent<SpaceshipController>();
                if (ctrl == null) ctrl = shipObj.AddComponent<SpaceshipController>();
                ctrl.EnsureShipLightingRig();
                ctrl.EnsureBottomHealthBarsUI();
            }

            SpaceshipNPC.EnsureAllAllyNPCsSetup();
            GameManager.EnsureGameManagerInScene();
        }

        private void SetShipRenderersVisible(bool visible)
        {
            if (m_shipRenderers == null || m_shipRenderers.Length == 0)
            {
                m_shipRenderers = GetComponentsInChildren<Renderer>(true);
            }
            for (int i = 0; i < m_shipRenderers.Length; i++)
            {
                if (m_shipRenderers[i] != null) m_shipRenderers[i].enabled = visible;
            }
        }

        private IEnumerator RumbleCoroutine(float lowFreq, float highFreq, float duration)
        {
            if (Gamepad.current == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (Gamepad.current == null) yield break;
                float t = elapsed / duration;
                float curve = (1f - t) * (1f - t);
                Gamepad.current.SetMotorSpeeds(lowFreq * curve, highFreq * curve);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (Gamepad.current != null) Gamepad.current.SetMotorSpeeds(0f, 0f);
            m_activeRumbleCoroutine = null;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void EditorAutoSetupSpaceship()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (UnityEditor.EditorApplication.isCompiling) return;
                AutoAttachToSpaceshipInScene();
            };
        }
#endif
    }
}
