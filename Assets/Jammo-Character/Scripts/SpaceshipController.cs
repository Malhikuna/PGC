using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Spaceship Flight Controller, Weapon System (RB), Dynamic Lighting Rig & Health Bar HUD.
/// Features:
/// - Press D-Pad Up (Controller) or T Key (Keyboard) to enter/exit Spaceship Mode.
/// - RB (Right Bumper / Left Mouse Click / F): Fire twin plasma lasers.
/// - RT (Right Trigger / Left Shift): Progressive throttle & afterburner boost.
/// - LT (Left Trigger / Space / Ctrl): Airbrake / inertial dampener & high-G drift turn.
/// - Left Stick / WASD: Pitch, yaw, and aerodynamic banking.
/// - Right Stick / Mouse: 360-degree orbit camera.
/// - Automatic lighting rig (key light, rim light, headlights, dynamic thruster glow).
/// - Bottom UI health sliders:
///   * Character Health (Red) - always visible.
///   * Spaceship Health (Blue) - visible only in spaceship mode.
/// </summary>
[ExecuteAlways]
public class SpaceshipController : MonoBehaviour
{
    public static SpaceshipController Instance { get; private set; }

    [Header("Mode Switching & Station Teleport")]
    [Tooltip("Whether the player is currently piloting the spaceship.")]
    public bool isPiloting = false;
    [Tooltip("Reference to player character (auto-assigned if null).")]
    public MovementInput characterPlayer;
    [Tooltip("Reference to third person camera (auto-assigned if null).")]
    public ThirdPersonCamera thirdPersonCamera;
    [Tooltip("Show on-screen flight HUD.")]
    public bool showFlightHUD = true;

    [Header("Station Teleport & Docking Points")]
    [Tooltip("Custom Transform for teleporting character back to station. If null, automatically uses player's starting position.")]
    public Transform stationTeleportTransform;
    [Tooltip("Recorded character spawn position in station.")]
    public Vector3 stationCharacterSpawnPosition = new Vector3(3.2f, -0.08f, 0f);
    public Quaternion stationCharacterSpawnRotation = Quaternion.identity;
    [Tooltip("Recorded spaceship dock position at station.")]
    public Vector3 spaceshipHangarDockPosition = new Vector3(-18.31f, 1.74f, 0f);
    public Quaternion spaceshipHangarDockRotation = Quaternion.identity;

    [Header("Weapon & Target Lock-On System (RB = Fire, LB / Tab = Lock Enemy)")]
    [Tooltip("Rate of fire in shots per second when holding RB.")]
    public float fireRate = 8.5f;
    [Tooltip("Projectile muzzle velocity.")]
    public float laserBoltSpeed = 240f;
    [Tooltip("Laser projectile lifetime in seconds.")]
    public float laserBoltLifetime = 2.2f;
    [Tooltip("Damage dealt per player laser bolt.")]
    public float laserBoltDamage = 22f;
    [Tooltip("Currently locked enemy spaceship (displays health bar at top of camera).")]
    public EnemySpaceship LockedEnemy { get; private set; }
    [Tooltip("Whether the player is currently using an Xbox / Gamepad controller.")]
    public bool isUsingGamepad = true;

    [Header("Health System & Bottom Slider UI")]
    [Tooltip("Maximum character health (Red).")]
    public float characterMaxHealth = 100f;
    [Tooltip("Current character health (Red).")]
    public float characterCurrentHealth = 100f;
    [Tooltip("Maximum spaceship health (Blue).")]
    public float shipMaxHealth = 350f;
    [Tooltip("Current spaceship health (Blue).")]
    public float shipCurrentHealth = 350f;
    [Tooltip("Character health slider (Red) at the bottom.")]
    public Slider characterHealthSlider;
    [Tooltip("Spaceship health slider (Blue) at the bottom - active only in ship mode.")]
    public Slider shipHealthSlider;

    [Header("Flight Propulsion (RT = Throttle, LT = Brake)")]
    [Tooltip("Standard cruise top speed.")]
    public float maxCruiseSpeed = 42f;
    [Tooltip("Maximum boost speed when holding RT.")]
    public float maxBoostSpeed = 72f;
    [Tooltip("Maximum reverse speed when holding LT while stopped.")]
    public float maxReverseSpeed = 12f;
    [Tooltip("Forward engine acceleration.")]
    public float forwardAcceleration = 32f;
    [Tooltip("Airbrake deceleration force.")]
    public float brakeDeceleration = 48f;
    [Tooltip("Passive drag in space when releasing throttle.")]
    public float passiveSpaceDrag = 4.5f;

    [Header("Afterburner Overdrive (R3 / C Key)")]
    [Tooltip("Duration of Afterburner Overdrive surge in seconds.")]
    public float overdriveDuration = 2.4f;
    [Tooltip("Cooldown before Overdrive can be triggered again in seconds.")]
    public float overdriveCooldown = 7.5f;
    [Tooltip("Top speed multiplier while Afterburner Overdrive is active.")]
    public float overdriveSpeedMultiplier = 1.85f;

    [Header("Flight Maneuvering & Banking")]
    [Tooltip("Pitch speed in degrees per second.")]
    public float pitchSpeed = 78f;
    [Tooltip("Yaw speed in degrees per second.")]
    public float yawSpeed = 85f;
    [Tooltip("Maximum wing bank/roll angle in sharp turns.")]
    public float maxBankAngle = 48f;
    [Tooltip("Bank/roll transition speed.")]
    public float bankSmoothSpeed = 6.5f;
    [Tooltip("Auto-leveling roll speed when flying straight.")]
    public float autoLevelRollSpeed = 4.0f;
    [Tooltip("Steering smoothing time.")]
    [Range(0.02f, 0.3f)]
    public float steeringSmoothTime = 0.09f;
    [Tooltip("Low speed strafe responsiveness.")]
    public float lowSpeedStrafeFactor = 8f;
    [Tooltip("Invert pitch input.")]
    public bool invertFlightPitch = false;
    [Tooltip("Align ship forward vector toward camera direction while boosting.")]
    public bool alignToCameraWhenThrusting = true;
    [Tooltip("Camera alignment strength.")]
    public float cameraAlignStrength = 1.6f;

    [Header("Asteroid Spherical Gravity (Orbital Flight)")]
    [Tooltip("Enable spherical gravity pull and horizon curvature alignment around the asteroid.")]
    public bool enableAsteroidGravity = true;
    [Tooltip("Gentle radial gravity pull strength toward the asteroid center.")]
    public float gravityPullStrength = 6.5f;
    [Tooltip("Roll-horizon alignment speed (deg/sec) to match the asteroid surface normal.")]
    public float gravityAlignSpeed = 55f;
    [Tooltip("Minimum safe altitude cushion above the asteroid surface (only used when explodeOnAsteroidImpact is false).")]
    public float minAltitudeAboveAsteroid = 14f;

    [Header("Asteroid Collision & Crash Explosion")]
    [Tooltip("Explode the spaceship immediately if it collides with the asteroid MeshCollider.")]
    public bool explodeOnAsteroidImpact = true;
    [Tooltip("Swept collision sphere radius of the player ship hull against the asteroid rock.")]
    public float asteroidImpactRadius = 2.6f;
    [Tooltip("Brief grace period right after launching from the hangar so takeoff never falsely explodes.")]
    public float launchImpactGraceSeconds = 1.4f;

    [Header("Power Terminal Ship Upgrades (Lv1 - Lv5)")]
    public int blasterDamageLevel = 1;
    public int fireRateLevel = 1;
    public int hullShieldLevel = 1;
    public int thrusterSpeedLevel = 1;
    public const int MaxUpgradeLevel = 5;

    public enum ShipUpgradeType
    {
        BlasterDamage,
        FireRate,
        HullShield,
        ThrusterSpeed
    }

    private bool baseStatsRecorded = false;
    private float baseLaserDamage;
    private float baseFireRate;
    private float baseShipMaxHealth;
    private float baseMaxCruiseSpeed;
    private float baseMaxBoostSpeed;

    [Header("Ship Lighting Rig")]
    [Tooltip("Enable automatic ship lighting rig.")]
    public bool enableShipLighting = true;
    [Tooltip("Top key light intensity.")]
    public float hullKeyLightIntensity = 18f;
    [Tooltip("Bottom/rim fill light intensity.")]
    public float hullRimLightIntensity = 10f;
    [Tooltip("Base thruster engine glow intensity.")]
    public float thrusterBaseIntensity = 8f;
    [Tooltip("Full throttle boost thruster intensity.")]
    public float thrusterBoostIntensity = 35f;

    public float CurrentSpeed { get; private set; }
    public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / Mathf.Max(1f, maxBoostSpeed));
    public float CurrentThrottleInput { get; private set; }
    public float CurrentBrakeInput { get; private set; }
    public Vector2 CurrentSteerInput { get; private set; }
    public float CurrentBankAngle { get; private set; }
    public Vector3 CurrentVelocity { get; private set; }

    private Vector2 smoothedSteer;
    private Vector2 steerVelocity;
    private float currentRoll;
    private float rollVelocity;
    private Quaternion baseOrientation;
    private Vector3 radialGravityVelocity;
    private float launchImpactGraceTimer;
    private float overdriveActiveTimer;
    private float overdriveCooldownTimer;
    private SpaceshipOverdriveVFX overdriveVfx;
    private Vector3 initialIdlePosition;
    private bool idleOriginRecorded;

    public bool IsOverdriveActive => overdriveActiveTimer > 0f;
    public float OverdriveActiveNormalized => (overdriveDuration > 0f) ? Mathf.Clamp01(overdriveActiveTimer / overdriveDuration) : 0f;
    public float OverdriveCooldownNormalized => (overdriveCooldown > 0f) ? Mathf.Clamp01(1f - (overdriveCooldownTimer / overdriveCooldown)) : 1f;

    private float nextFireTime;
    private bool alternateWeaponSalvo;
    private Light muzzleFlashLight;
    private float muzzleFlashIntensity;

    [Header("Weapon Muzzle Offsets (Local Space)")]
    [Tooltip("Local-space muzzle offsets for the wing plasma cannons (editable in Inspector).")]
    public Vector3[] wingPlasmaMuzzleOffsets = new Vector3[]
    {
        new Vector3(-4.20f, -2.05f, 1.50f),
        new Vector3( 4.20f, -2.05f, 1.50f)
    };
    [Tooltip("Local-space muzzle offsets for the belly cannons (editable in Inspector).")]
    public Vector3[] bellyCannonMuzzleOffsets = new Vector3[]
    {
        new Vector3(-0.36f, -1.03f, 3.60f),
        new Vector3( 0.36f, -1.03f, 3.60f)
    };

    private Transform lightingRigRoot;
    private Light topKeyLight;
    private Light bottomRimLight;
    private Light frontRimLight;
    private Light thrusterLight;
    private Light leftHeadlight;
    private Light rightHeadlight;
    private Transform[] thrusterFlames;

    private Renderer[] characterRenderers;
    private Renderer[] shipRenderers;
    private Text cachedCharacterHpLabel;
    private Text cachedShipHpLabel;
    private TextMeshProUGUI shipHullValueTMP;
    private TextMeshProUGUI shipSpeedTMP;
    private TextMeshProUGUI charHpValueTMP;
    private Image shipHullFillImg;
    private Image shipOverdriveFillImg;
    private Image charHpFillImg;
    private GameObject shipHudBarPanel;
    private GameObject charHudBarPanel;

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
            baseOrientation = transform.rotation;
            initialIdlePosition = transform.position;
            idleOriginRecorded = true;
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
        baseOrientation = transform.rotation;
        Vector3 initUp = enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(transform.position) : Vector3.up;
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, initUp);
        if (flatForward.sqrMagnitude > 0.001f)
        {
            baseOrientation = Quaternion.LookRotation(flatForward.normalized, initUp);
            transform.rotation = baseOrientation;
        }

        if (characterPlayer == null)
        {
            characterPlayer = FindFirstObjectByType<MovementInput>();
        }

        if (characterPlayer != null)
        {
            stationCharacterSpawnPosition = characterPlayer.transform.position;
            stationCharacterSpawnRotation = characterPlayer.transform.rotation;
        }

        if (thirdPersonCamera == null && Camera.main != null)
        {
            thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        if (!idleOriginRecorded)
        {
            initialIdlePosition = transform.position;
            spaceshipHangarDockPosition = transform.position;
            spaceshipHangarDockRotation = transform.rotation;
            idleOriginRecorded = true;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSpaceshipAudioMode(isPiloting, forceRefresh: true);
        }

        if (shipMaxHealth < 250f)
        {
            shipMaxHealth = 350f;
            shipCurrentHealth = shipMaxHealth;
        }

        RecordBaseUpgradeStats();
        ResetUpgrades();

        EnsureBottomHealthBarsUI();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            if (enableShipLighting && lightingRigRoot == null)
            {
                EnsureShipLightingRig();
            }
            EnsureBottomHealthBarsUI();
            return;
        }

        DetectActiveInputDevice();

        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused || GameManager.Instance.IsInDestructionSequence))
        {
            return;
        }

        HandleModeToggleInput();
        HandleTargetLockInput();

        if (isPiloting)
        {
            HandleWeaponShooting();
        }

        float dt = Time.deltaTime;
        if (isPiloting)
        {
            SimulateActiveFlight(dt);
        }
        else
        {
            SimulateStationaryHover(dt);
        }

        UpdateDynamicLightingAndThrusters(dt);
        UpdateBottomHealthBarsUI();
    }

    private void DetectActiveInputDevice()
    {
        if (Gamepad.current != null)
        {
            if (Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.04f ||
                Gamepad.current.rightStick.ReadValue().sqrMagnitude > 0.04f ||
                Gamepad.current.dpad.up.wasPressedThisFrame ||
                Gamepad.current.dpad.down.wasPressedThisFrame ||
                Gamepad.current.dpad.left.wasPressedThisFrame ||
                Gamepad.current.dpad.right.wasPressedThisFrame ||
                Gamepad.current.buttonSouth.wasPressedThisFrame ||
                Gamepad.current.buttonEast.wasPressedThisFrame ||
                Gamepad.current.buttonWest.wasPressedThisFrame ||
                Gamepad.current.buttonNorth.wasPressedThisFrame ||
                Gamepad.current.rightShoulder.wasPressedThisFrame ||
                Gamepad.current.leftShoulder.wasPressedThisFrame ||
                Gamepad.current.rightTrigger.ReadValue() > 0.1f ||
                Gamepad.current.leftTrigger.ReadValue() > 0.1f)
            {
                isUsingGamepad = true;
            }
        }

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            isUsingGamepad = false;
        }

        if (Mouse.current != null && (
            Mouse.current.leftButton.wasPressedThisFrame ||
            Mouse.current.rightButton.wasPressedThisFrame ||
            Mouse.current.middleButton.wasPressedThisFrame ||
            Mouse.current.delta.ReadValue().sqrMagnitude > 25f))
        {
            isUsingGamepad = false;
        }
    }

    /// <summary>
    /// Handles locking onto enemy spaceships when pressing LB / Right Stick Click (Gamepad) or Tab / Middle Mouse (PC).
    /// When locked, the enemy's health bar appears at the top of the camera.
    /// </summary>
    private void HandleTargetLockInput()
    {
        if (LockedEnemy != null && LockedEnemy.currentHealth <= 0f)
        {
            LockedEnemy = null;
        }

        bool lockPressed = false;

        if (Gamepad.current != null)
        {
            if (Gamepad.current.leftShoulder.wasPressedThisFrame || Gamepad.current.rightStickButton.wasPressedThisFrame)
            {
                lockPressed = true;
            }
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame)
            {
                lockPressed = true;
            }
        }

        if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame)
        {
            lockPressed = true;
        }

        if (lockPressed)
        {
            ToggleOrCycleTargetLock();
        }
    }

    public void ToggleOrCycleTargetLock()
    {
        if (EnemySpaceship.ActiveEnemies.Count == 0)
        {
            LockedEnemy = null;
            return;
        }

        Camera cam = Camera.main;
        Vector3 refPos = isPiloting ? transform.position : (cam != null ? cam.transform.position : transform.position);
        Vector3 refFwd = (cam != null) ? cam.transform.forward : transform.forward;

        // If no enemy is currently locked, pick the best enemy in front of the camera (or nearest overall)
        if (LockedEnemy == null)
        {
            EnemySpaceship bestFront = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < EnemySpaceship.ActiveEnemies.Count; i++)
            {
                EnemySpaceship candidate = EnemySpaceship.ActiveEnemies[i];
                if (candidate == null || candidate.currentHealth <= 0f) continue;

                Vector3 toEnemy = candidate.transform.position - refPos;
                float dist = toEnemy.magnitude;
                float angle = Vector3.Angle(refFwd, toEnemy);

                // Prioritize enemies near the center of the camera view
                float score = angle * 2.5f + dist * 0.25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestFront = candidate;
                }
            }

            LockedEnemy = bestFront;
        }
        else
        {
            // Cycle to the next living enemy, or unlock if cycling wraps around/only one enemy
            int currentIndex = EnemySpaceship.ActiveEnemies.IndexOf(LockedEnemy);
            if (EnemySpaceship.ActiveEnemies.Count == 1)
            {
                LockedEnemy = null;
            }
            else
            {
                int nextIdx = (currentIndex + 1) % EnemySpaceship.ActiveEnemies.Count;
                LockedEnemy = EnemySpaceship.ActiveEnemies[nextIdx];
            }
        }
    }

    public void OnLockedEnemyDestroyed(EnemySpaceship destroyed)
    {
        if (LockedEnemy == destroyed)
        {
            LockedEnemy = EnemySpaceship.FindNearestEnemy(transform.position, out _);
        }
    }

    private void RecordBaseUpgradeStats()
    {
        if (baseStatsRecorded) return;
        baseLaserDamage = laserBoltDamage;
        baseFireRate = fireRate;
        baseShipMaxHealth = shipMaxHealth;
        baseMaxCruiseSpeed = maxCruiseSpeed;
        baseMaxBoostSpeed = maxBoostSpeed;
        baseStatsRecorded = true;
    }

    public void ResetUpgrades()
    {
        RecordBaseUpgradeStats();
        blasterDamageLevel = 1;
        fireRateLevel = 1;
        hullShieldLevel = 1;
        thrusterSpeedLevel = 1;

        laserBoltDamage = baseLaserDamage;
        fireRate = baseFireRate;
        shipMaxHealth = baseShipMaxHealth;
        shipCurrentHealth = shipMaxHealth;
        maxCruiseSpeed = baseMaxCruiseSpeed;
        maxBoostSpeed = baseMaxBoostSpeed;
        UpdateBottomHealthBarsUI();
    }

    public int GetUpgradeLevel(ShipUpgradeType type)
    {
        switch (type)
        {
            case ShipUpgradeType.BlasterDamage: return blasterDamageLevel;
            case ShipUpgradeType.FireRate: return fireRateLevel;
            case ShipUpgradeType.HullShield: return hullShieldLevel;
            case ShipUpgradeType.ThrusterSpeed: return thrusterSpeedLevel;
            default: return 1;
        }
    }

    public int GetUpgradeCost(ShipUpgradeType type)
    {
        int lv = GetUpgradeLevel(type);
        switch (lv)
        {
            case 1: return 60;
            case 2: return 110;
            case 3: return 170;
            case 4: return 250;
            default: return 0; // Max level
        }
    }

    public string GetUpgradeStatSummary(ShipUpgradeType type)
    {
        RecordBaseUpgradeStats();
        int lv = GetUpgradeLevel(type);
        bool isMax = lv >= MaxUpgradeLevel;

        switch (type)
        {
            case ShipUpgradeType.BlasterDamage:
                return isMax
                    ? $"DMG: {laserBoltDamage:0} (MAX)"
                    : $"DMG: {laserBoltDamage:0}  ->  {laserBoltDamage + 6f:0}";
            case ShipUpgradeType.FireRate:
                return isMax
                    ? $"ROF: {fireRate:0.0}/s (MAX)"
                    : $"ROF: {fireRate:0.0}/s  ->  {fireRate + 1.8f:0.0}/s";
            case ShipUpgradeType.HullShield:
                return isMax
                    ? $"MAX HP: {shipMaxHealth:0} (MAX)"
                    : $"MAX HP: {shipMaxHealth:0}  ->  {shipMaxHealth + 75f:0}";
            case ShipUpgradeType.ThrusterSpeed:
                return isMax
                    ? $"BOOST: {maxBoostSpeed:0} m/s (MAX)"
                    : $"BOOST: {maxBoostSpeed:0}  ->  {maxBoostSpeed + 10f:0} m/s";
            default:
                return "";
        }
    }

    public bool ApplyUpgrade(ShipUpgradeType type)
    {
        RecordBaseUpgradeStats();
        int lv = GetUpgradeLevel(type);
        if (lv >= MaxUpgradeLevel) return false;

        switch (type)
        {
            case ShipUpgradeType.BlasterDamage:
                blasterDamageLevel++;
                laserBoltDamage = baseLaserDamage + (blasterDamageLevel - 1) * 6f;
                break;
            case ShipUpgradeType.FireRate:
                fireRateLevel++;
                fireRate = baseFireRate + (fireRateLevel - 1) * 1.8f;
                break;
            case ShipUpgradeType.HullShield:
                hullShieldLevel++;
                float oldMax = shipMaxHealth;
                shipMaxHealth = baseShipMaxHealth + (hullShieldLevel - 1) * 75f;
                shipCurrentHealth = Mathf.Min(shipMaxHealth, shipCurrentHealth + (shipMaxHealth - oldMax));
                break;
            case ShipUpgradeType.ThrusterSpeed:
                thrusterSpeedLevel++;
                maxCruiseSpeed = baseMaxCruiseSpeed + (thrusterSpeedLevel - 1) * 6f;
                maxBoostSpeed = baseMaxBoostSpeed + (thrusterSpeedLevel - 1) * 10f;
                break;
        }

        UpdateBottomHealthBarsUI();
        return true;
    }

    public void TakeShipDamage(float amount)
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence)) return;

        shipCurrentHealth = Mathf.Max(0f, shipCurrentHealth - amount);
        UpdateBottomHealthBarsUI();

        if (shipCurrentHealth <= 0f)
        {
            SetShipRenderersVisible(false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerPlayerShipDestruction(transform.position);
            }
        }
    }

    private void SetShipRenderersVisible(bool visible)
    {
        if (shipRenderers == null || shipRenderers.Length == 0)
        {
            shipRenderers = GetComponentsInChildren<Renderer>(true);
        }
        for (int i = 0; i < shipRenderers.Length; i++)
        {
            if (shipRenderers[i] != null)
            {
                shipRenderers[i].enabled = visible;
            }
        }
    }

    public void TakeCharacterDamage(float amount)
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence)) return;

        characterCurrentHealth = Mathf.Max(0f, characterCurrentHealth - amount);
        UpdateBottomHealthBarsUI();

        if (characterCurrentHealth <= 0f && GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver("PILOT KILLED IN ACTION");
        }
    }

    private void HandleWeaponShooting()
    {
        bool fireTriggered = false;

        if (Gamepad.current != null && Gamepad.current.rightShoulder.isPressed)
        {
            fireTriggered = true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            fireTriggered = true;
        }

        if (Keyboard.current != null && Keyboard.current.fKey.isPressed)
        {
            fireTriggered = true;
        }

        if (fireTriggered && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + (1f / Mathf.Max(1f, fireRate));
            FirePlasmaSalvo();
        }
    }

    private void FirePlasmaSalvo()
    {
        Vector3[] activeOffsets = alternateWeaponSalvo ? wingPlasmaMuzzleOffsets : bellyCannonMuzzleOffsets;
        if (activeOffsets == null || activeOffsets.Length == 0)
        {
            activeOffsets = new Vector3[] { new Vector3(0f, 0f, 3.60f) };
        }
        alternateWeaponSalvo = !alternateWeaponSalvo;

        float boltSpeed = laserBoltSpeed + Mathf.Max(0f, CurrentSpeed);

        for (int i = 0; i < activeOffsets.Length; i++)
        {
            Vector3 muzzleWorldPos = transform.TransformPoint(activeOffsets[i]);
            Quaternion boltRotation = transform.rotation;

            // Target Lock-On Aim Assist: converge lasers toward the locked enemy if within forward firing arc
            if (LockedEnemy != null && LockedEnemy.currentHealth > 0f)
            {
                Vector3 toTarget = (LockedEnemy.transform.position - muzzleWorldPos).normalized;
                if (Vector3.Angle(transform.forward, toTarget) <= 28f)
                {
                    Vector3 assistedDir = Vector3.Slerp(transform.forward, toTarget, 0.85f).normalized;
                    Vector3 boltUp = enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(muzzleWorldPos) : Vector3.up;
                    if (Mathf.Abs(Vector3.Dot(assistedDir, boltUp)) > 0.96f) boltUp = transform.up;
                    boltRotation = Quaternion.LookRotation(assistedDir, boltUp);
                }
            }

            LaserBolt.SpawnBolt(
                muzzleWorldPos,
                boltRotation,
                boltSpeed,
                laserBoltLifetime,
                transform,
                LaserBolt.Faction.Friendly,
                laserBoltDamage,
                false
            );
        }

        // Play blaster-shot SFX from AudioManager
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBlasterShot(true, transform.position);
        }

        muzzleFlashIntensity = 26f;
        if (muzzleFlashLight != null)
        {
            muzzleFlashLight.intensity = muzzleFlashIntensity;
        }
    }

    private void HandleModeToggleInput()
    {
        // Manual mode toggle (D-Pad Up / T key) has been removed per user request.
        // The game loop is now fully automated by the wave system:
        // - At wave start -> Automatically launches player in spaceship mode.
        // - At wave completion -> Automatically docks and teleports player back to station interior.
    }

    public void SetPilotingMode(bool active)
    {
        isPiloting = active;

        if (characterPlayer == null)
        {
            characterPlayer = FindFirstObjectByType<MovementInput>();
        }

        if (thirdPersonCamera == null && Camera.main != null)
        {
            thirdPersonCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        if (characterPlayer != null)
        {
            if (characterRenderers == null || characterRenderers.Length == 0)
            {
                characterRenderers = characterPlayer.GetComponentsInChildren<Renderer>(true);
            }

            bool showCharacterMeshes = !isPiloting && !characterPlayer.ShouldHideCharacterVisuals();
            for (int i = 0; i < characterRenderers.Length; i++)
            {
                if (characterRenderers[i] != null)
                {
                    characterRenderers[i].enabled = showCharacterMeshes;
                }
            }

            CharacterController charController = characterPlayer.GetComponent<CharacterController>();
            if (charController != null) charController.enabled = !isPiloting;
            characterPlayer.enabled = !isPiloting;

            if (isPiloting)
            {
                // Position character safely under spaceship
                characterPlayer.transform.position = transform.position - transform.up * 1.5f;

                // Initial flight velocity so takeoff feels active
                CurrentSpeed = maxCruiseSpeed * 0.45f;
            }
            else
            {
                // Teleport player character back to station safe zone
                if (charController != null) charController.enabled = false;

                Vector3 targetPos = (stationTeleportTransform != null) ? stationTeleportTransform.position : stationCharacterSpawnPosition;
                Quaternion targetRot = (stationTeleportTransform != null) ? stationTeleportTransform.rotation : stationCharacterSpawnRotation;

                characterPlayer.transform.position = targetPos;
                characterPlayer.transform.rotation = targetRot;

                if (charController != null) charController.enabled = true;

                // Dock spaceship back at station hangar position
                Vector3 dockPos = (spaceshipHangarDockPosition != Vector3.zero) ? spaceshipHangarDockPosition : initialIdlePosition;
                Quaternion dockRot = (spaceshipHangarDockRotation != Quaternion.identity) ? spaceshipHangarDockRotation : baseOrientation;
                transform.position = dockPos;
                transform.rotation = dockRot;
                CurrentSpeed = 0f;
                CurrentThrottleInput = 0f;
                CurrentBrakeInput = 0f;
            }
        }

        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.SetSpaceshipMode(isPiloting, this);
        }

        radialGravityVelocity = Vector3.zero;
        launchImpactGraceTimer = isPiloting ? launchImpactGraceSeconds : 0f;

        if (!isPiloting)
        {
            overdriveActiveTimer = 0f;
            if (overdriveVfx != null) overdriveVfx.SetOverdriveActive(false);
        }

        if (isPiloting)
        {
            if (overdriveVfx == null)
            {
                overdriveVfx = GetComponent<SpaceshipOverdriveVFX>();
                if (overdriveVfx == null) overdriveVfx = gameObject.AddComponent<SpaceshipOverdriveVFX>();
            }
            overdriveVfx.EnsureInitialized();
            overdriveVfx.SetOverdriveActive(false);

            baseOrientation = transform.rotation;
            if (enableAsteroidGravity)
            {
                AsteroidGravityField.EnsureInScene();
                Vector3 launchUp = AsteroidGravityField.GetUpAxis(transform.position);
                Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, launchUp);
                if (fwd.sqrMagnitude > 0.001f)
                {
                    baseOrientation = Quaternion.LookRotation(fwd.normalized, launchUp);
                    transform.rotation = baseOrientation;
                }
            }
        }

        // Switch between Station audio and Outer Space ambience (space.mp3)
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSpaceshipAudioMode(isPiloting);
        }

        UpdateBottomHealthBarsUI();
    }

    private void SimulateActiveFlight(float dt)
    {
        PollFlightInputs(out float throttleInput, out float brakeInput, out Vector2 steerInput);
        CurrentThrottleInput = throttleInput;
        CurrentBrakeInput = brakeInput;
        CurrentSteerInput = steerInput;

        // Poll R3 (Controller) or C Key (Keyboard) for Afterburner Overdrive
        bool overdrivePressed =
            (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame);

        if (overdrivePressed && !IsOverdriveActive && overdriveCooldownTimer <= 0f)
        {
            if (overdriveVfx == null)
            {
                overdriveVfx = GetComponent<SpaceshipOverdriveVFX>();
                if (overdriveVfx == null) overdriveVfx = gameObject.AddComponent<SpaceshipOverdriveVFX>();
            }
            overdriveActiveTimer = overdriveDuration;
            overdriveCooldownTimer = overdriveCooldown;
            overdriveVfx.TriggerIgnitionBurst();
            overdriveVfx.SetOverdriveActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAfterburnerBoost();
            TriggerGamepadRumble(0.85f, 0.45f, 0.35f);
            if (thirdPersonCamera != null) thirdPersonCamera.TriggerExplosionShake(0.42f);
        }

        if (overdriveActiveTimer > 0f)
        {
            overdriveActiveTimer = Mathf.Max(0f, overdriveActiveTimer - dt);
            CurrentThrottleInput = 1.0f;
            if (overdriveActiveTimer <= 0f && overdriveVfx != null)
            {
                overdriveVfx.SetOverdriveActive(false);
            }
        }
        else if (overdriveCooldownTimer > 0f)
        {
            overdriveCooldownTimer = Mathf.Max(0f, overdriveCooldownTimer - dt);
        }

        smoothedSteer = Vector2.SmoothDamp(smoothedSteer, steerInput, ref steerVelocity, steeringSmoothTime);

        float targetSpeed = 0f;
        if (IsOverdriveActive)
        {
            targetSpeed = maxBoostSpeed * overdriveSpeedMultiplier;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, forwardAcceleration * 3.8f * dt);
        }
        else if (throttleInput > 0.01f)
        {
            targetSpeed = Mathf.Lerp(maxCruiseSpeed, maxBoostSpeed, Mathf.InverseLerp(0.5f, 1.0f, throttleInput));
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, forwardAcceleration * dt * Mathf.Max(0.5f, throttleInput));
        }
        else if (brakeInput > 0.01f)
        {
            if (CurrentSpeed > 0.5f)
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, brakeDeceleration * dt * brakeInput);
            }
            else
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, -maxReverseSpeed, forwardAcceleration * 0.5f * dt * brakeInput);
            }
        }
        else
        {
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, passiveSpaceDrag * dt);
        }

        float yawDelta = smoothedSteer.x * yawSpeed * dt;
        float pitchDelta = smoothedSteer.y * pitchSpeed * dt;

        float targetBank = -smoothedSteer.x * maxBankAngle;
        currentRoll = Mathf.SmoothDamp(currentRoll, targetBank, ref rollVelocity, 1f / bankSmoothSpeed);

        Vector3 prevUp = enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(transform.position) : Vector3.up;

        // Rotate yaw around local asteroid radial up axis so steering feels natural everywhere around the sphere
        Quaternion yawRot = Quaternion.AngleAxis(yawDelta, prevUp);
        Quaternion pitchRot = Quaternion.AngleAxis(pitchDelta, Vector3.right);
        baseOrientation = (yawRot * baseOrientation * pitchRot).normalized;

        if (alignToCameraWhenThrusting && thirdPersonCamera != null && throttleInput > 0.25f)
        {
            Vector3 camForward = thirdPersonCamera.transform.forward;
            Vector3 alignUp = Mathf.Abs(Vector3.Dot(camForward, prevUp)) < 0.96f ? prevUp : (baseOrientation * Vector3.up);
            Quaternion camHeading = Quaternion.LookRotation(camForward, alignUp);
            baseOrientation = Quaternion.Slerp(baseOrientation, camHeading, Mathf.Clamp01(cameraAlignStrength * throttleInput * dt));
        }

        // Compute ship propulsion + gentle radial gravity pull toward the asteroid
        Vector3 forwardDir = baseOrientation * Vector3.forward;
        Vector3 rightDir = baseOrientation * Vector3.right;
        Vector3 moveDirection = forwardDir * CurrentSpeed;

        if (Mathf.Abs(CurrentSpeed) < maxCruiseSpeed * 0.4f)
        {
            Vector3 strafe = rightDir * (smoothedSteer.x * lowSpeedStrafeFactor);
            moveDirection += strafe;
        }

        if (enableAsteroidGravity && AsteroidGravityField.Instance != null && AsteroidGravityField.Instance.gravityEnabled)
        {
            float strengthMult = gravityPullStrength / Mathf.Max(0.1f, AsteroidGravityField.Instance.gravityPullStrength);
            radialGravityVelocity += AsteroidGravityField.GetRadialGravityVelocityDelta(transform.position, dt, strengthMult);
            // Smooth aerodynamic/thruster damping on radial drift so orbital flight feels controlled and comfortable
            radialGravityVelocity *= Mathf.Exp(-3.4f * dt);
            moveDirection += radialGravityVelocity;
        }
        else
        {
            radialGravityVelocity = Vector3.zero;
        }

        Vector3 nextPos = transform.position + moveDirection * dt;

        if (launchImpactGraceTimer > 0f)
        {
            launchImpactGraceTimer = Mathf.Max(0f, launchImpactGraceTimer - dt);
        }

        // Solid Asteroid MeshCollider crash check -> instant dramatic explosion!
        if (explodeOnAsteroidImpact && launchImpactGraceTimer <= 0f)
        {
            if (AsteroidGravityField.CheckAsteroidImpact(transform.position, nextPos, asteroidImpactRadius, out Vector3 impactPoint, out Vector3 impactNormal))
            {
                transform.position = impactPoint + impactNormal * 0.6f;
                CurrentSpeed = 0f;
                CurrentVelocity = Vector3.zero;
                radialGravityVelocity = Vector3.zero;
                TakeShipDamage(shipMaxHealth * 10f);
                return;
            }
        }

        // Orbital curvature alignment (and optional soft floor only when crash explosion is disabled)
        if (enableAsteroidGravity && AsteroidGravityField.Instance != null && AsteroidGravityField.Instance.gravityEnabled)
        {
            Vector3 newUp = AsteroidGravityField.GetUpAxis(nextPos);
            if (!explodeOnAsteroidImpact)
            {
                nextPos = AsteroidGravityField.EnforceMinAltitude(nextPos, minAltitudeAboveAsteroid, out bool hitFloor, out newUp);
                if (hitFloor)
                {
                    float inwardVel = Vector3.Dot(radialGravityVelocity, newUp);
                    if (inwardVel < 0f)
                    {
                        radialGravityVelocity -= newUp * inwardVel;
                    }

                    Vector3 shipFwd = baseOrientation * Vector3.forward;
                    float noseDown = Vector3.Dot(shipFwd, newUp);
                    if (noseDown < 0f)
                    {
                        Vector3 tangentFwd = Vector3.ProjectOnPlane(shipFwd, newUp);
                        if (tangentFwd.sqrMagnitude > 0.001f)
                        {
                            Quaternion tangentRot = Quaternion.LookRotation(tangentFwd.normalized, newUp);
                            baseOrientation = Quaternion.Slerp(baseOrientation, tangentRot, 1f - Mathf.Exp(-8f * dt));
                        }
                    }
                }
            }

            // Geodesic curvature transport: flying straight naturally curves along the asteroid's spherical gravity!
            float upDot = Mathf.Clamp(Vector3.Dot(prevUp, newUp), -1f, 1f);
            if (upDot < 0.999999f && upDot > -0.999f)
            {
                Quaternion curvatureStep = Quaternion.FromToRotation(prevUp, newUp);
                baseOrientation = (curvatureStep * baseOrientation).normalized;
            }

            // Smoothly align roll horizon to asteroid radial up while preserving pilot's climb/dive pitch
            Vector3 currentFwd = baseOrientation * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(currentFwd, newUp)) < 0.96f)
            {
                Quaternion horizonLeveled = Quaternion.LookRotation(currentFwd, newUp);
                baseOrientation = Quaternion.RotateTowards(baseOrientation, horizonLeveled, gravityAlignSpeed * dt);
            }
        }

        Quaternion bankRot = Quaternion.AngleAxis(currentRoll, Vector3.forward);
        transform.position = nextPos;
        transform.rotation = baseOrientation * bankRot;
        CurrentBankAngle = currentRoll;
        CurrentVelocity = moveDirection;
    }

    private void SimulateStationaryHover(float dt)
    {
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, passiveSpaceDrag * 2f * dt);
        CurrentThrottleInput = 0f;
        CurrentBrakeInput = 0f;
        CurrentSteerInput = Vector2.zero;

        currentRoll = Mathf.MoveTowards(currentRoll, 0f, autoLevelRollSpeed * 8f * dt);
        transform.rotation = Quaternion.Slerp(transform.rotation, baseOrientation, autoLevelRollSpeed * dt);
        CurrentBankAngle = currentRoll;

        if (idleOriginRecorded)
        {
            float hoverY = Mathf.Sin(Time.time * 1.2f) * 0.15f;
            float hoverX = Mathf.Cos(Time.time * 0.8f) * 0.08f;
            transform.position = initialIdlePosition + new Vector3(hoverX, hoverY, 0f);
        }
        CurrentVelocity = Vector3.zero;
    }

    private void PollFlightInputs(out float throttle, out float brake, out Vector2 steer)
    {
        throttle = 0f;
        brake = 0f;
        steer = Vector2.zero;

        if (Gamepad.current != null)
        {
            throttle = Gamepad.current.rightTrigger.ReadValue();
            brake = Gamepad.current.leftTrigger.ReadValue();
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            steer.x = stick.x;
            steer.y = invertFlightPitch ? stick.y : -stick.y;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.leftShiftKey.isPressed) throttle = 1.0f;
            else if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) throttle = Mathf.Max(throttle, 0.75f);

            if (Keyboard.current.spaceKey.isPressed || Keyboard.current.leftCtrlKey.isPressed) brake = 1.0f;
            else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            {
                if (CurrentSpeed > 1f) brake = Mathf.Max(brake, 0.85f);
                else throttle = -0.5f;
            }

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) steer.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) steer.x += 1f;

            if (Keyboard.current.qKey.isPressed) steer.y += (invertFlightPitch ? -1f : 1f);
            if (Keyboard.current.eKey.isPressed) steer.y += (invertFlightPitch ? 1f : -1f);
        }

        steer.x = Mathf.Clamp(steer.x, -1f, 1f);
        steer.y = Mathf.Clamp(steer.y, -1f, 1f);
    }

    public void EnsureBottomHealthBarsUI()
    {
        GameObject existingCanvasObj = GameObject.Find("Gameplay_HealthHUD_Canvas");
        Canvas hudCanvas = null;
        if (existingCanvasObj != null)
        {
            hudCanvas = existingCanvasObj.GetComponent<Canvas>();
        }

        if (hudCanvas == null)
        {
            existingCanvasObj = new GameObject("Gameplay_HealthHUD_Canvas");
            hudCanvas = existingCanvasObj.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 50;

            CanvasScaler scaler = existingCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            existingCanvasObj.AddComponent<GraphicRaycaster>();
        }

        Transform oldPanel = existingCanvasObj.transform.Find("BottomHealthHUD_Panel");
        if (oldPanel != null) DestroyImmediate(oldPanel.gameObject);

        GameObject panelObj = new GameObject("BottomHealthHUD_Panel", typeof(RectTransform));
        panelObj.transform.SetParent(existingCanvasObj.transform, false);
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 26f);
        panelRect.sizeDelta = new Vector2(360f, 64f);

        // 1. Frameless ultra-clean Pilot HP bar (only visible in Station Mode if damaged)
        charHudBarPanel = new GameObject("CharacterHealth_Panel", typeof(RectTransform));
        charHudBarPanel.transform.SetParent(panelObj.transform, false);
        RectTransform cBarRect = charHudBarPanel.GetComponent<RectTransform>();
        cBarRect.anchorMin = new Vector2(0.5f, 0f);
        cBarRect.anchorMax = new Vector2(0.5f, 0f);
        cBarRect.pivot = new Vector2(0.5f, 0f);
        cBarRect.anchoredPosition = Vector2.zero;
        cBarRect.sizeDelta = new Vector2(220f, 22f);

        charHpValueTMP = SpaceUITheme.CreateTMP(
            charHudBarPanel.transform, "CharVal", "100", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
            SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            Vector2.zero, new Vector2(0f, 14f), 2f, useHeaderFont: true
        );

        charHpFillImg = CreateSlimTelemetryBar(charHudBarPanel.transform, "CharBar", Vector2.zero, new Vector2(0f, 5f), SpaceUITheme.InkPrimary);

        // 2. Frameless ultra-clean Ship Hull + Speed bar (Pilot Mode Only, zero redundant text labels)
        shipHudBarPanel = new GameObject("SpaceshipHull_Panel", typeof(RectTransform));
        shipHudBarPanel.transform.SetParent(panelObj.transform, false);
        RectTransform sBarRect = shipHudBarPanel.GetComponent<RectTransform>();
        sBarRect.anchorMin = new Vector2(0.5f, 0f);
        sBarRect.anchorMax = new Vector2(0.5f, 0f);
        sBarRect.pivot = new Vector2(0.5f, 0f);
        sBarRect.anchoredPosition = Vector2.zero;
        sBarRect.sizeDelta = new Vector2(240f, 24f);

        shipHullValueTMP = SpaceUITheme.CreateTMP(
            shipHudBarPanel.transform, "ShipHpVal", "350", 11f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
            SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
            new Vector2(2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
        );

        shipSpeedTMP = SpaceUITheme.CreateTMP(
            shipHudBarPanel.transform, "ShipSpeedVal", "0 M/S", 10.5f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
            SpaceUITheme.SoftCyan, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-2f, 0f), new Vector2(0f, 15f), 2f, useHeaderFont: true
        );

        shipHullFillImg = CreateSlimTelemetryBar(shipHudBarPanel.transform, "ShipBar", Vector2.zero, new Vector2(0f, 5f), SpaceUITheme.SoftCyan);
        shipOverdriveFillImg = CreateSlimTelemetryBar(shipHudBarPanel.transform, "OverdriveBar", new Vector2(0f, -6f), new Vector2(0f, 3f), SpaceUITheme.SoftCyan);

        characterHealthSlider = null;
        shipHealthSlider = null;

        UpdateBottomHealthBarsUI();
    }

    private static Image CreateSlimTelemetryBar(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta, Color fillColor)
    {
        GameObject trackObj = new GameObject(name + "_Track", typeof(RectTransform), typeof(Image));
        trackObj.transform.SetParent(parent, false);
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = anchoredPos;
        trackRect.sizeDelta = sizeDelta;
        Image trackImg = trackObj.GetComponent<Image>();
        trackImg.sprite = SpaceUITheme.ThinBarSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = SpaceUITheme.TrackDark;
        trackImg.raycastTarget = false;

        GameObject fillObj = new GameObject(name + "_Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(trackObj.transform, false);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = SpaceUITheme.ThinBarSprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;
        return fillImg;
    }

    public void UpdateBottomHealthBarsUI()
    {
        characterMaxHealth = Mathf.Max(1f, characterMaxHealth);
        characterCurrentHealth = Mathf.Clamp(characterCurrentHealth, 0f, characterMaxHealth);
        float charNorm = characterCurrentHealth / characterMaxHealth;

        // Contextual HUD: in Station Mode, keep screen spotless unless Pilot HP drops below 100%
        bool showCharBar = !isPiloting && charNorm < 0.995f;
        if (charHudBarPanel != null)
        {
            if (charHudBarPanel.activeSelf != showCharBar) charHudBarPanel.SetActive(showCharBar);
            if (showCharBar)
            {
                if (charHpFillImg != null)
                {
                    charHpFillImg.fillAmount = charNorm;
                    charHpFillImg.color = charNorm < 0.35f ? SpaceUITheme.DangerCrimson : SpaceUITheme.InkPrimary;
                }
                if (charHpValueTMP != null)
                {
                    charHpValueTMP.text = $"{Mathf.CeilToInt(characterCurrentHealth)}";
                }
            }
        }

        shipMaxHealth = Mathf.Max(1f, shipMaxHealth);
        shipCurrentHealth = Mathf.Clamp(shipCurrentHealth, 0f, shipMaxHealth);
        float shipNorm = shipCurrentHealth / shipMaxHealth;

        if (shipHudBarPanel != null)
        {
            if (shipHudBarPanel.activeSelf != isPiloting) shipHudBarPanel.SetActive(isPiloting);
            if (isPiloting)
            {
                if (shipHullFillImg != null)
                {
                    shipHullFillImg.fillAmount = shipNorm;
                    shipHullFillImg.color = shipNorm < 0.30f ? SpaceUITheme.DangerCrimson : SpaceUITheme.SoftCyan;
                }
                if (shipHullValueTMP != null)
                {
                    shipHullValueTMP.text = $"{Mathf.CeilToInt(shipCurrentHealth)}";
                }
                if (shipSpeedTMP != null)
                {
                    shipSpeedTMP.text = $"{Mathf.RoundToInt(Mathf.Abs(CurrentSpeed))} M/S";
                }
                if (shipOverdriveFillImg != null)
                {
                    if (IsOverdriveActive)
                    {
                        shipOverdriveFillImg.fillAmount = OverdriveActiveNormalized;
                        shipOverdriveFillImg.color = new Color(0.82f, 0.98f, 1.0f, 1.0f);
                    }
                    else if (overdriveCooldownTimer > 0f)
                    {
                        shipOverdriveFillImg.fillAmount = OverdriveCooldownNormalized;
                        shipOverdriveFillImg.color = new Color(0.95f, 0.68f, 0.22f, 0.78f);
                    }
                    else
                    {
                        shipOverdriveFillImg.fillAmount = 1f;
                        shipOverdriveFillImg.color = SpaceUITheme.SoftCyan;
                    }
                }
            }
        }
    }

    public void EnsureShipLightingRig()
    {
        if (!enableShipLighting) return;

        Transform existingRig = transform.Find("Spaceship_LightingRig");
        if (existingRig == null) existingRig = transform.Find("StarSparrow_LightingRig");

        if (existingRig != null)
        {
            existingRig.name = "Spaceship_LightingRig";
            lightingRigRoot = existingRig;
        }
        else
        {
            GameObject rigObj = new GameObject("Spaceship_LightingRig");
            rigObj.transform.SetParent(transform, false);
            rigObj.transform.localPosition = Vector3.zero;
            rigObj.transform.localRotation = Quaternion.identity;
            lightingRigRoot = rigObj.transform;
        }

        // 1. Top Key Light
        topKeyLight = GetOrCreateLight(
            "Hull_TopKeyLight",
            LightType.Point,
            new Vector3(0f, 6.0f, 0.5f),
            Quaternion.identity,
            new Color(0.92f, 0.96f, 1.0f),
            hullKeyLightIntensity,
            28f
        );

        // 2. Front Nose Fill Light
        frontRimLight = GetOrCreateLight(
            "Hull_FrontFillLight",
            LightType.Point,
            new Vector3(0f, 2.2f, 5.8f),
            Quaternion.identity,
            new Color(0.75f, 0.88f, 1.0f),
            hullRimLightIntensity * 1.1f,
            22f
        );

        // 3. Bottom Cyan Rim Light
        bottomRimLight = GetOrCreateLight(
            "Hull_BottomRimLight",
            LightType.Point,
            new Vector3(0f, -4.0f, -0.5f),
            Quaternion.identity,
            new Color(0.25f, 0.7f, 1.0f),
            hullRimLightIntensity,
            24f
        );

        // 4. Thruster Engine Glow Light
        thrusterLight = GetOrCreateLight(
            "Thruster_EngineGlow",
            LightType.Point,
            new Vector3(0f, -0.15f, -5.3f),
            Quaternion.identity,
            new Color(0.15f, 0.75f, 1.0f),
            thrusterBaseIntensity,
            18f
        );

        // 5. Dual Forward Headlights
        leftHeadlight = GetOrCreateLight(
            "Headlight_Left",
            LightType.Spot,
            new Vector3(-1.6f, -0.2f, 4.0f),
            Quaternion.Euler(4f, 0f, 0f),
            new Color(0.85f, 0.95f, 1.0f),
            20f,
            65f,
            55f
        );

        rightHeadlight = GetOrCreateLight(
            "Headlight_Right",
            LightType.Spot,
            new Vector3(1.6f, -0.2f, 4.0f),
            Quaternion.Euler(4f, 0f, 0f),
            new Color(0.85f, 0.95f, 1.0f),
            20f,
            65f,
            55f
        );

        // 6. Weapon Muzzle Flash Light
        muzzleFlashLight = GetOrCreateLight(
            "Weapon_MuzzleFlashLight",
            LightType.Point,
            new Vector3(0f, -1.0f, 3.2f),
            Quaternion.identity,
            new Color(0.25f, 0.85f, 1.0f),
            0f,
            22f
        );

        EnsureThrusterFlames();
    }

    private Light GetOrCreateLight(string lightName, LightType type, Vector3 localPos, Quaternion localRot, Color color, float intensity, float range, float spotAngle = 45f)
    {
        Transform child = lightingRigRoot.Find(lightName);
        GameObject lightObj;
        if (child == null)
        {
            lightObj = new GameObject(lightName);
            lightObj.transform.SetParent(lightingRigRoot, false);
        }
        else
        {
            lightObj = child.gameObject;
        }

        lightObj.transform.localPosition = localPos;
        lightObj.transform.localRotation = localRot;

        Light l = lightObj.GetComponent<Light>();
        if (l == null) l = lightObj.AddComponent<Light>();

        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        if (type == LightType.Spot)
        {
            l.spotAngle = spotAngle;
            l.innerSpotAngle = spotAngle * 0.6f;
        }
        l.shadows = LightShadows.None;
        return l;
    }

    private void EnsureThrusterFlames()
    {
        // Posisi ke-3 knalpot mesin StarSparrow21 berdasarkan prefab StarSparrow21
        Vector3[] nozzlePositions = new Vector3[]
        {
            new Vector3(0f, 0.117f, -4.95f),
            new Vector3(0.36f, -0.486f, -4.90f),
            new Vector3(-0.36f, -0.486f, -4.90f)
        };
        float[] nozzleScales = new float[] { 0.36f, 0.24f, 0.24f };

        thrusterFlames = new Transform[3];

        for (int i = 0; i < 3; i++)
        {
            string flameName = "Thruster_Plume_" + i;
            Transform existing = lightingRigRoot.Find(flameName);
            if (existing == null)
            {
                GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = flameName;
                sphere.transform.SetParent(lightingRigRoot, false);
                Collider col = sphere.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Destroy(col);
                    else DestroyImmediate(col);
                }

                Renderer rend = sphere.GetComponent<Renderer>();
                if (rend != null)
                {
                    Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
                    if (unlitShader != null)
                    {
                        Material flameMat = new Material(unlitShader);
                        flameMat.color = new Color(0.2f, 0.85f, 1.0f, 1.0f);
                        if (flameMat.HasProperty("_BaseColor"))
                            flameMat.SetColor("_BaseColor", new Color(0.25f, 0.9f, 1.0f, 1f));
                        rend.sharedMaterial = flameMat;
                    }
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }
                existing = sphere.transform;
            }

            existing.localPosition = nozzlePositions[i];
            float s = nozzleScales[i];
            existing.localScale = new Vector3(s, s, s * 2.2f);
            thrusterFlames[i] = existing;
        }
    }

    private void UpdateDynamicLightingAndThrusters(float dt)
    {
        if (topKeyLight != null) topKeyLight.intensity = hullKeyLightIntensity;
        if (bottomRimLight != null) bottomRimLight.intensity = hullRimLightIntensity;
        if (frontRimLight != null) frontRimLight.intensity = hullRimLightIntensity * 1.1f;

        float thrustFactor = isPiloting ? Mathf.Max(0.25f, CurrentThrottleInput) : 0.12f;
        float speedFactor = NormalizedSpeed;
        float combinedPower = Mathf.Clamp01(thrustFactor * 0.7f + speedFactor * 0.3f);

        float flicker = 1f + Mathf.Sin(Time.time * 45f) * 0.06f;

        if (thrusterLight != null)
        {
            thrusterLight.intensity = Mathf.Lerp(thrusterBaseIntensity, thrusterBoostIntensity, combinedPower) * flicker;
            thrusterLight.color = Color.Lerp(new Color(0.15f, 0.65f, 1.0f), new Color(0.55f, 0.92f, 1.0f), combinedPower);
        }

        if (thrusterFlames != null)
        {
            float[] baseScales = new float[] { 0.36f, 0.24f, 0.24f };
            for (int i = 0; i < thrusterFlames.Length; i++)
            {
                if (thrusterFlames[i] == null) continue;
                float s = baseScales[i] * Mathf.Lerp(0.5f, 1.4f, combinedPower);
                float lengthZ = s * Mathf.Lerp(1.2f, 4.5f, combinedPower) * flicker;
                thrusterFlames[i].localScale = new Vector3(s, s, lengthZ);
            }
        }

        if (muzzleFlashLight != null && muzzleFlashIntensity > 0.01f)
        {
            muzzleFlashIntensity = Mathf.MoveTowards(muzzleFlashIntensity, 0f, 180f * dt);
            muzzleFlashLight.intensity = muzzleFlashIntensity;
        }
    }

    private Coroutine activeRumbleCoroutine;

    /// <summary>
    /// Triggers physical haptic rumble on the controller when an enemy ship explodes from player attacks.
    /// </summary>
    public static void TriggerGamepadRumble(float lowFreq = 0.85f, float highFreq = 1.0f, float duration = 0.45f)
    {
        if (Instance != null)
        {
            Instance.StartRumble(lowFreq, highFreq, duration);
        }
    }

    public void StartRumble(float lowFreq, float highFreq, float duration)
    {
        if (Gamepad.current == null) return;
        if (activeRumbleCoroutine != null)
        {
            StopCoroutine(activeRumbleCoroutine);
            activeRumbleCoroutine = null;
        }
        activeRumbleCoroutine = StartCoroutine(RumbleCoroutine(lowFreq, highFreq, duration));
    }

    public void StopRumble()
    {
        if (activeRumbleCoroutine != null)
        {
            StopCoroutine(activeRumbleCoroutine);
            activeRumbleCoroutine = null;
        }
        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }
    }

    private System.Collections.IEnumerator RumbleCoroutine(float lowFreq, float highFreq, float duration)
    {
        if (Gamepad.current == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (Gamepad.current == null) yield break;

            float t = elapsed / duration;
            // Punchy initial impact with exponential decay
            float curve = (1f - t) * (1f - t);
            Gamepad.current.SetMotorSpeeds(lowFreq * curve, highFreq * curve);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }
        activeRumbleCoroutine = null;
    }

    private void OnGUI()
    {
        // No OnGUI boxes rendered per user request (removed control/status box and top-left box)
    }


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void AutoAttachToSpaceshipInScene()
    {
        GameObject shipObj = GameObject.Find("StarSparrow21");
        if (shipObj == null)
        {
            Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && (allTransforms[i].parent == null || allTransforms[i].parent.name.StartsWith("---")) && (allTransforms[i].name.StartsWith("StarSparrow21") || allTransforms[i].name.StartsWith("SpaceshipPlayer")))
                {
                    shipObj = allTransforms[i].gameObject;
                    break;
                }
            }
        }

        if (shipObj != null)
        {
            SpaceshipController ctrl = shipObj.GetComponent<SpaceshipController>();
            if (ctrl == null)
            {
                ctrl = shipObj.AddComponent<SpaceshipController>();
            }
            ctrl.EnsureShipLightingRig();
            ctrl.EnsureBottomHealthBarsUI();
        }

        SpaceshipNPC.EnsureAllAllyNPCsSetup();
        GameManager.EnsureGameManagerInScene();
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    private static void EditorAutoSetupSpaceship()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (thisIsQuitting) return;
            AutoAttachToSpaceshipInScene();
        };
    }

    private static bool thisIsQuitting => UnityEditor.EditorApplication.isCompiling;
#endif
}
