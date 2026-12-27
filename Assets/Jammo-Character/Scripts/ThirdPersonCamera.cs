using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Dual-Mode AAA Camera Controller for Space Dorr!:
/// 1. Station Mode (Operator): Silky AAA First-Person Camera
///    - Unscaled Mouse.delta + curved Gamepad stick look ([-85, +85] deg clamp)
///    - Sinusoidal speed-synced head-bob, subtle strafe tilt, dynamic sprint FOV, landing dip spring
///    - Minimalist 4x4 monochrome center reticle dot
/// 2. Spaceship Mode (Pilot): Gimbal-Lock-Free Gravity-Aligned Third-Person Chase Camera
///    - Composes incremental AsteroidGravityField alignment with local yaw/pitch orbit
///    - Smooth 360-degree flight around the entire asteroid (including underside)
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("AAA First-Person Camera (Station Mode)")]
    [Tooltip("Use First-Person view when walking inside the space station.")]
    public bool enableFirstPersonCharacter = true;
    [Tooltip("Eye height above the character's transform position.")]
    public float fpsEyeHeight = 1.60f;
    [Tooltip("Minimum vertical look pitch looking straight up.")]
    public float fpsMinPitch = -85f;
    [Tooltip("Maximum vertical look pitch looking straight down.")]
    public float fpsMaxPitch = 85f;
    [Tooltip("First-person mouse look sensitivity.")]
    public float fpsMouseSensitivity = 0.14f;
    [Tooltip("High-frequency micro-smoothing rate for crisp, jitter-free look.")]
    [Range(12f, 60f)]
    public float fpsLookSmoothing = 36f;
    [Tooltip("Base field of view in First-Person mode.")]
    public float fpsBaseFOV = 68f;
    [Tooltip("Expanded field of view while sprinting in First-Person mode.")]
    public float fpsSprintFOV = 76f;
    [Tooltip("SmoothDamp time for Sprint FOV transitions.")]
    public float fpsFovSmoothTime = 0.12f;
    [Tooltip("Base step bob frequency in First-Person mode.")]
    public float fpsBobFrequency = 1.85f;
    [Tooltip("Vertical head-bob amplitude (meters).")]
    public float fpsBobAmplitudeY = 0.030f;
    [Tooltip("Horizontal head-bob sway amplitude (meters).")]
    public float fpsBobAmplitudeX = 0.016f;
    [Tooltip("Subtle camera roll tilt when strafing left/right (degrees).")]
    public float fpsStrafeTiltDegrees = 1.4f;
    [Tooltip("Strafe tilt transition speed.")]
    public float fpsStrafeTiltSpeed = 10f;
    [Tooltip("Show minimalist 4x4 monochrome center crosshair dot inside the station.")]
    public bool showFpsCrosshairDot = true;

    [Header("First-Person Weapon Viewmodel (Alien Plasma Carbine)")]
    [Tooltip("Show the 3D Alien Plasma Carbine viewmodel when in First-Person Station Mode.")]
    public bool showFpsWeaponViewmodel = true;
    [Tooltip("Prefab for the FPS weapon (auto-loaded from Assets/Models/Weapons/AlienPlasmaCarbine.prefab if null).")]
    public GameObject fpsWeaponPrefab;
    public Vector3 fpsWeaponLocalOffset = new Vector3(0.24f, -0.21f, 0.42f);
    public Vector3 fpsWeaponLocalEuler = new Vector3(1.5f, -3.5f, 0f);
    public float fpsWeaponScale = 0.72f;
    public float fpsWeaponFireRate = 6.5f;
    [Tooltip("Exact local-space barrel muzzle offset on the weapon model (editable live in Play Mode).")]
    public Vector3 fpsMuzzleLocalOffset = new Vector3(0f, 0.016f, 0.50f);
    [Tooltip("Optional custom Transform to override the 1st-person muzzle spawn point directly.")]
    public Transform fpsCustomMuzzlePoint;
    public float fpsWeaponDamage = 18f;
    public float fpsWeaponRange = 160f;

    [Header("Legacy Third-Person Framing (Fallback)")]
    [Tooltip("Target transform followed by the camera.")]
    public Transform target;
    [Tooltip("Camera focus pivot height on character (chest/shoulder area).")]
    public float pivotHeight = 1.45f;
    [Tooltip("Over-the-shoulder lateral offset. 0 = centered.")]
    [Range(-1f, 1f)]
    public float shoulderOffset = 0.3f;
    [Tooltip("Slight look-at vertical height offset.")]
    public float lookAtHeightOffset = 0.15f;

    [Header("Orbit Distance & Pitch Curve")]
    public float defaultDistance = 2.8f;
    public float lookUpDistance = 1.85f;
    public float lookDownDistance = 3.4f;
    public float minPitch = -35f;
    public float maxPitch = 65f;

    [Header("Input & Sensitivity (Mouse & Controller)")]
    public float mouseSensitivity = 0.14f;
    public float controllerYawSpeed = 190f;
    public float controllerPitchSpeed = 130f;
    [Range(1f, 3f)]
    public float stickResponseCurve = 1.75f;
    [Range(0.02f, 0.3f)]
    public float stickDeadzone = 0.1f;
    [Range(0.01f, 0.2f)]
    public float rotationSmoothTime = 0.045f;
    public bool invertY = false;

    [Header("Follow Damping & Auto-Align")]
    [Range(0.01f, 0.3f)]
    public float horizontalFollowSmoothTime = 0.05f;
    [Range(0.01f, 0.4f)]
    public float verticalFollowSmoothTimeGround = 0.07f;
    [Range(0.05f, 0.5f)]
    public float verticalFollowSmoothTimeAir = 0.16f;
    public bool enableGentleOrbitAssist = true;
    public float orbitAssistDelay = 1.25f;
    public float orbitAssistStrength = 22f;

    [Header("Spring-Arm Collision (Anti-Clipping)")]
    public float collisionRadius = 0.22f;
    public float minCollisionDistance = 0.45f;
    public float collisionPullInSpeed = 28f;
    public float collisionPushOutSpeed = 6.5f;
    public LayerMask collisionLayers = ~0;

    [Header("Dynamic Effects (FOV, Sprint & Landing)")]
    public float baseFOV = 50f;
    public float sprintFOVBoost = 8f;
    public float sprintDistanceBoost = 0.35f;
    public float fovTransitionSpeed = 5.5f;
    public float movementBobAmount = 0.025f;

    [Header("Spaceship Flight Camera Settings")]
    public bool isSpaceshipMode = false;
    public SpaceshipController activeSpaceship;
    public float shipDefaultDistance = 13.0f;
    public float shipPivotHeight = 2.0f;
    public float shipBoostDistanceAdd = 3.6f;
    public float shipBrakeDistanceOffset = -2.2f;
    public float shipBoostFOVAdd = 16f;
    public float shipLateralGForceOffset = 1.6f;
    public float shipAutoChaseSpeed = 3.2f;

    // Public read-only accessors
    public float CurrentYaw => currentYaw;
    public float CurrentPitch => currentPitch;

    // Internal state
    private Camera cam;
    private Transform characterTarget;
    private MovementInput playerMovement;
    private float targetYaw;
    private float targetPitch = 0f;
    private float currentYaw;
    private float currentPitch = 0f;
    private float yawVelocity;
    private float pitchVelocity;

    // Gravity-aligned spaceship orbit state (zero gimbal lock around asteroid)
    private Quaternion shipGravityAlignment = Quaternion.identity;
    private float targetShipLocalYaw;
    private float targetShipLocalPitch = 8f;
    private float currentShipLocalYaw;
    private float currentShipLocalPitch = 8f;

    private Vector3 smoothedPivotPos;
    private Vector2 horizontalPosVelocity;
    private float verticalPosVelocity;
    private Vector3 shipPivotVelocity;
    private float currentShipLateralOffset;
    private float currentShipCameraRoll;

    private float currentDistance;
    private float currentSprintBlend;
    private float lastManualLookTime = -10f;

    // AAA FPS procedural state
    private float smoothedEyeY;
    private bool eyeYInitialized;
    private float landingDipOffset;
    private float landingDipVelocity;
    private float bobTimer;
    private Vector2 currentBobOffset;
    private float currentStrafeRoll;
    private float fpsFovVelocity;
    private GameObject fpsCrosshairDotObj;

    // First-Person Weapon Viewmodel state
    private Transform fpsWeaponHolder;
    private GameObject fpsWeaponInstance;
    private Vector3 weaponSwayOffset;
    private float weaponRecoilZ;
    private float weaponRecoilPitch;
    private float nextFpsFireTime;
    private Light fpsMuzzleLight;
    private Transform fpsMuzzlePoint;
    private AlienMuzzleFlashVFX fpsMuzzleFlashVfx;
    private float fpsMuzzleFlashTimer;
    private float lastLookDeltaX;
    private float lastLookDeltaY;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    private void Awake()
    {
        cam = GetComponent<Camera>();
        DisableConflictingCinemachine();
    }

    private void Start()
    {
        if (target == null)
        {
            MovementInput foundPlayer = FindFirstObjectByType<MovementInput>();
            if (foundPlayer != null)
            {
                target = foundPlayer.transform;
                characterTarget = foundPlayer.transform;
                playerMovement = foundPlayer;
            }
        }
        else
        {
            characterTarget = target;
            playerMovement = target.GetComponent<MovementInput>();
        }

        if (playerMovement != null)
        {
            enableFirstPersonCharacter = playerMovement.useFirstPersonMode;
        }

        DisableConflictingCinemachine();

        if (target != null)
        {
            targetYaw = target.eulerAngles.y;
            currentYaw = targetYaw;
            targetPitch = enableFirstPersonCharacter ? 0f : 12f;
            currentPitch = targetPitch;
            smoothedPivotPos = GetTargetPivotPosition();
            smoothedEyeY = target.position.y + fpsEyeHeight;
            eyeYInitialized = true;
        }
        else
        {
            targetYaw = transform.eulerAngles.y;
            currentYaw = targetYaw;
        }

        currentDistance = defaultDistance;
        if (cam != null)
        {
            cam.fieldOfView = enableFirstPersonCharacter ? fpsBaseFOV : baseFOV;
            cam.nearClipPlane = 0.08f;
        }

        LockCursor(true);
    }

    /// <summary>
    /// Switches the camera mode between Station AAA First-Person and Spaceship Gravity-Aligned Chase.
    /// </summary>
    public void SetSpaceshipMode(bool spaceshipActive, SpaceshipController ship)
    {
        if (characterTarget == null && playerMovement != null)
        {
            characterTarget = playerMovement.transform;
        }

        isSpaceshipMode = spaceshipActive && ship != null;
        activeSpaceship = ship;

        if (isSpaceshipMode)
        {
            target = ship.transform;
            shipGravityAlignment = AsteroidGravityField.ComputeGravityAlignment(Quaternion.identity, ship.transform.position);

            Vector3 localFwd = Quaternion.Inverse(shipGravityAlignment) * ship.transform.forward;
            targetShipLocalYaw = Mathf.Atan2(localFwd.x, localFwd.z) * Mathf.Rad2Deg;
            targetShipLocalPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localFwd.y, -0.95f, 0.95f)) * Mathf.Rad2Deg + 8f, -65f, 65f);
            currentShipLocalYaw = targetShipLocalYaw;
            currentShipLocalPitch = targetShipLocalPitch;

            currentDistance = shipDefaultDistance;
            Vector3 localUp = AsteroidGravityField.GetUpAxis(ship.transform.position);
            smoothedPivotPos = ship.transform.position + localUp * shipPivotHeight;

            Quaternion orbitRot = (shipGravityAlignment * Quaternion.Euler(currentShipLocalPitch, currentShipLocalYaw, 0f)).normalized;
            transform.SetPositionAndRotation(smoothedPivotPos - (orbitRot * Vector3.forward) * shipDefaultDistance, orbitRot);

            SetFpsCrosshairVisible(false);
            SetFpsWeaponVisible(false);
        }
        else if (characterTarget != null)
        {
            target = characterTarget;
            targetYaw = characterTarget.eulerAngles.y;
            currentYaw = targetYaw;
            targetPitch = enableFirstPersonCharacter ? 0f : 12f;
            currentPitch = targetPitch;
            currentBobOffset = Vector2.zero;
            currentStrafeRoll = 0f;
            landingDipOffset = 0f;
            landingDipVelocity = 0f;
            smoothedEyeY = characterTarget.position.y + fpsEyeHeight;
            eyeYInitialized = true;

            if (enableFirstPersonCharacter)
            {
                Vector3 eyePos = characterTarget.position + Vector3.up * fpsEyeHeight;
                Quaternion lookRot = Quaternion.Euler(currentPitch, currentYaw, 0f);
                transform.SetPositionAndRotation(eyePos, lookRot);
                if (cam != null)
                {
                    cam.fieldOfView = fpsBaseFOV;
                    cam.nearClipPlane = 0.08f;
                }
            }
            else
            {
                currentDistance = defaultDistance;
                smoothedPivotPos = GetTargetPivotPosition();
                transform.position = smoothedPivotPos - (Quaternion.Euler(currentPitch, currentYaw, 0f) * Vector3.forward) * defaultDistance;
                transform.rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
            }
        }
    }

    public Quaternion GetOrbitRotation()
    {
        if (isSpaceshipMode)
        {
            return (shipGravityAlignment * Quaternion.Euler(currentShipLocalPitch, currentShipLocalYaw, 0f)).normalized;
        }
        return Quaternion.Euler(currentPitch, currentYaw, 0f);
    }

    public void DisableConflictingCinemachine()
    {
        Behaviour[] behaviours = GetComponents<Behaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null && behaviours[i] != this)
            {
                string typeName = behaviours[i].GetType().Name;
                if (typeName.Contains("Cinemachine"))
                {
                    behaviours[i].enabled = false;
                }
            }
        }
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void HandleCursorToggle()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor(true);
        }
    }

    public void TriggerLandingImpact(float impactStrength)
    {
        landingDipVelocity -= Mathf.Clamp(impactStrength, 0.35f, 3.2f);
    }

    private float explosionShakeIntensity;
    private bool isDestructionCinematicActive = false;
    private Vector3 destructionFocusPos;
    private float destructionOrbitDist = 35f;
    private float destructionOrbitYaw = 0f;
    private float destructionOrbitPitch = 18f;

    public void StartDestructionCinematic(Vector3 focusWorldPos, float viewingDistance = 36f)
    {
        isDestructionCinematicActive = true;
        destructionFocusPos = focusWorldPos;
        destructionOrbitDist = viewingDistance;
        SetFpsCrosshairVisible(false);

        Vector3 fromFocus = transform.position - focusWorldPos;
        if (fromFocus.sqrMagnitude > 1f)
        {
            destructionOrbitYaw = Mathf.Atan2(fromFocus.x, fromFocus.z) * Mathf.Rad2Deg;
        }
        else
        {
            destructionOrbitYaw = currentYaw;
        }
        destructionOrbitPitch = 20f;
    }

    public void StopDestructionCinematic()
    {
        isDestructionCinematicActive = false;
    }

    public void TriggerExplosionShake(float strength)
    {
        explosionShakeIntensity = Mathf.Clamp(explosionShakeIntensity + strength, 0f, 2.2f);
    }

    private void LateUpdate()
    {
        if (isDestructionCinematicActive)
        {
            SetFpsCrosshairVisible(false);
            float unscaledDt = Time.unscaledDeltaTime;
            destructionOrbitYaw += 24f * unscaledDt;

            Quaternion cineOrbitRot = Quaternion.Euler(destructionOrbitPitch, destructionOrbitYaw, 0f);
            Vector3 desiredCamPos = destructionFocusPos + (cineOrbitRot * Vector3.forward) * destructionOrbitDist;
            Quaternion desiredCamRot = Quaternion.LookRotation((destructionFocusPos - desiredCamPos).normalized, Vector3.up);

            float smoothFactor = 1f - Mathf.Exp(-6.5f * unscaledDt);
            transform.position = Vector3.Lerp(transform.position, desiredCamPos, smoothFactor);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredCamRot, smoothFactor);

            if (cam != null)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFOV + 6f, smoothFactor);
            }

            if (explosionShakeIntensity > 0.005f)
            {
                Vector3 shakeOffset = Random.insideUnitSphere * (explosionShakeIntensity * 0.42f);
                transform.position += shakeOffset;
                explosionShakeIntensity = Mathf.MoveTowards(explosionShakeIntensity, 0f, 2.4f * unscaledDt);
            }
            return;
        }

        if (target == null) return;

        bool uiBlocking = GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsUpgradeMenuOpen);
        if (uiBlocking)
        {
            SetFpsCrosshairVisible(false);
            return;
        }

        HandleCursorToggle();

        if (!isSpaceshipMode)
        {
            HandlePerspectiveToggleInput();
        }

        if (isSpaceshipMode && activeSpaceship != null)
        {
            SetFpsCrosshairVisible(false);
            ReadLookInputSpaceship();
            UpdateSpaceshipCameraTransform();
        }
        else if (enableFirstPersonCharacter)
        {
            SetFpsCrosshairVisible(showFpsCrosshairDot);
            ReadFirstPersonLookInput();
            UpdateFirstPersonCameraTransform();
        }
        else
        {
            SetFpsCrosshairVisible(false);
            ReadLookInput();
            UpdatePivotFollow();
            UpdateCameraTransform();
        }

        if (explosionShakeIntensity > 0.005f)
        {
            Vector3 shakeOffset = Random.insideUnitSphere * (explosionShakeIntensity * 0.35f);
            transform.position += shakeOffset;
            explosionShakeIntensity = Mathf.MoveTowards(explosionShakeIntensity, 0f, 3.2f * Time.unscaledDeltaTime);
        }
    }

    // =========================================================================
    // 1ST PERSON (DEFAULT) <-> 3RD PERSON TOGGLE (V KEY / R3 BUTTON)
    // =========================================================================

    private void HandlePerspectiveToggleInput()
    {
        if (isSpaceshipMode) return;

        bool togglePressed = false;
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
        {
            togglePressed = true;
        }
        if (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame)
        {
            togglePressed = true;
        }

        if (togglePressed)
        {
            ToggleCharacterPerspective();
        }
    }

    public void ToggleCharacterPerspective()
    {
        if (isSpaceshipMode || target == null) return;

        enableFirstPersonCharacter = !enableFirstPersonCharacter;

        if (playerMovement != null)
        {
            playerMovement.SetFirstPersonMode(enableFirstPersonCharacter);
        }

        // Preserve current viewing yaw smoothly and clamp pitch safely for destination mode
        targetYaw = currentYaw;
        yawVelocity = 0f;
        pitchVelocity = 0f;
        currentBobOffset = Vector2.zero;
        currentStrafeRoll = 0f;
        landingDipOffset = 0f;
        landingDipVelocity = 0f;

        if (enableFirstPersonCharacter)
        {
            targetPitch = Mathf.Clamp(currentPitch, fpsMinPitch, fpsMaxPitch);
            currentPitch = targetPitch;
            smoothedEyeY = target.position.y + fpsEyeHeight;
            eyeYInitialized = true;

            if (playerMovement != null)
            {
                playerMovement.SetFirstPersonYaw(currentYaw);
            }

            SetFpsCrosshairVisible(showFpsCrosshairDot);
            SetFpsWeaponVisible(showFpsWeaponViewmodel);
        }
        else
        {
            targetPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
            currentPitch = targetPitch;
            smoothedPivotPos = GetTargetPivotPosition();
            horizontalPosVelocity = Vector2.zero;
            verticalPosVelocity = 0f;
            currentDistance = Mathf.Max(minCollisionDistance, defaultDistance * 0.65f);

            SetFpsCrosshairVisible(false);
            SetFpsWeaponVisible(false);
        }
    }

    // =========================================================================
    // AAA FIRST-PERSON CAMERA (STATION INTERIOR)
    // =========================================================================

    private void ReadFirstPersonLookInput()
    {
        float unscaledDt = Time.unscaledDeltaTime;
        float lookX = 0f;
        float lookY = 0f;

        // Mouse.delta is already per-frame pixel displacement — NEVER multiply by Time.deltaTime
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            if (mouseDelta.sqrMagnitude > 0.0001f && mouseDelta.sqrMagnitude < 40000f)
            {
                lookX += mouseDelta.x * fpsMouseSensitivity;
                lookY += mouseDelta.y * fpsMouseSensitivity;
            }
        }

        // Gamepad right stick is rate-based — DO multiply by unscaledDeltaTime
        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            float magnitude = rightStick.magnitude;

            if (magnitude > stickDeadzone)
            {
                float normalizedMag = Mathf.Clamp01((magnitude - stickDeadzone) / (1f - stickDeadzone));
                float curvedMag = Mathf.Pow(normalizedMag, stickResponseCurve);
                Vector2 curvedStick = rightStick.normalized * curvedMag;

                lookX += curvedStick.x * controllerYawSpeed * unscaledDt;
                lookY += curvedStick.y * controllerPitchSpeed * unscaledDt;
            }
        }

        float yDirection = invertY ? 1f : -1f;
        lastLookDeltaX = lookX;
        lastLookDeltaY = lookY * yDirection;
        targetYaw += lookX;
        targetPitch = Mathf.Clamp(targetPitch + lookY * yDirection, fpsMinPitch, fpsMaxPitch);

        // Ultra-crisp exponential micro-smoothing (zero lag, zero micro-jitter, NaN-free)
        float smoothFactor = unscaledDt > 0f ? (1f - Mathf.Exp(-fpsLookSmoothing * unscaledDt)) : 1f;
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, smoothFactor);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, smoothFactor);

        if (playerMovement != null)
        {
            playerMovement.SetFirstPersonYaw(currentYaw);
        }
    }

    private void UpdateFirstPersonCameraTransform()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Horizontal locked 1:1 to player; vertical gently filtered so station stairs feel buttery smooth
        float rawEyeY = target.position.y + fpsEyeHeight;
        if (!eyeYInitialized || Mathf.Abs(rawEyeY - smoothedEyeY) > 3.5f)
        {
            smoothedEyeY = rawEyeY;
            eyeYInitialized = true;
        }
        else
        {
            smoothedEyeY = Mathf.Lerp(smoothedEyeY, rawEyeY, 1f - Mathf.Exp(-24f * dt));
        }

        // Critically-damped landing dip spring
        float springAccel = -landingDipOffset * 140f - landingDipVelocity * 18f;
        landingDipVelocity += springAccel * dt;
        landingDipOffset = Mathf.Clamp(landingDipOffset + landingDipVelocity * dt, -0.22f, 0.08f);

        // Sinusoidal speed-synced head-bob (smoothly decays to zero when idle or airborne)
        Vector2 targetBob = Vector2.zero;
        bool isGrounded = playerMovement == null || playerMovement.isGrounded;
        float planarSpeed = playerMovement != null ? playerMovement.PlanarSpeed : 0f;

        if (isGrounded && planarSpeed > 0.25f)
        {
            float speedNorm = Mathf.Clamp01(planarSpeed / Mathf.Max(0.1f, playerMovement.fpsSprintSpeed));
            float strideFreq = Mathf.Lerp(fpsBobFrequency * 0.85f, fpsBobFrequency * 1.38f, speedNorm);
            bobTimer += dt * strideFreq * Mathf.PI;

            float ampScale = Mathf.Lerp(0.55f, 1.18f, speedNorm);
            targetBob.y = Mathf.Sin(bobTimer * 2f) * fpsBobAmplitudeY * ampScale;
            targetBob.x = Mathf.Cos(bobTimer) * fpsBobAmplitudeX * ampScale;
        }
        else
        {
            // Softly park bob phase so next step starts cleanly
            bobTimer = Mathf.Lerp(bobTimer, Mathf.Round(bobTimer / Mathf.PI) * Mathf.PI, 1f - Mathf.Exp(-6f * dt));
        }

        currentBobOffset = Vector2.Lerp(currentBobOffset, targetBob, 1f - Mathf.Exp(-12f * dt));

        // Subtle strafe camera tilt
        float strafeInput = playerMovement != null ? playerMovement.NormalizedStrafe : 0f;
        float targetRoll = -strafeInput * fpsStrafeTiltDegrees;
        currentStrafeRoll = Mathf.Lerp(currentStrafeRoll, targetRoll, 1f - Mathf.Exp(-fpsStrafeTiltSpeed * dt));

        // Decoupled look rotation + procedural tilt & landing pitch kick
        Quaternion baseLookRot = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Quaternion proceduralOffsetRot = Quaternion.Euler(-landingDipOffset * 18f, 0f, currentStrafeRoll);
        Quaternion finalRot = baseLookRot * proceduralOffsetRot;

        Vector3 eyeOrigin = new Vector3(target.position.x, smoothedEyeY + landingDipOffset, target.position.z);
        Vector3 finalPos = eyeOrigin
            + (baseLookRot * Vector3.right) * currentBobOffset.x
            + Vector3.up * currentBobOffset.y;

        transform.SetPositionAndRotation(finalPos, finalRot);

        // Dynamic Sprint FOV with dt > 0 guard for Unity 6 SmoothDamp safety
        if (cam != null)
        {
            bool isSprinting = playerMovement != null && playerMovement.IsSprintingFPS;
            float targetFov = isSprinting ? fpsSprintFOV : fpsBaseFOV;
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFov, ref fpsFovVelocity, fpsFovSmoothTime, Mathf.Infinity, dt);
        }

        UpdateFpsWeaponViewmodel(dt);
    }

    private void SetFpsWeaponVisible(bool visible)
    {
        if (visible && fpsWeaponInstance == null)
        {
            EnsureFpsWeaponViewmodel();
        }
        if (fpsWeaponHolder != null && fpsWeaponHolder.gameObject.activeSelf != visible)
        {
            fpsWeaponHolder.gameObject.SetActive(visible);
        }
    }

    private void EnsureFpsWeaponViewmodel()
    {
        if (fpsWeaponPrefab == null)
        {
            fpsWeaponPrefab = Resources.Load<GameObject>("Weapons/AlienPlasmaCarbine");
        }
#if UNITY_EDITOR
        if (fpsWeaponPrefab == null)
        {
            fpsWeaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Weapons/AlienPlasmaCarbine.prefab");
        }
        if (fpsWeaponPrefab == null)
        {
            fpsWeaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Weapons/AlienPlasmaCarbine.fbx");
        }
#endif
        if (fpsWeaponPrefab == null) return;

        if (fpsWeaponHolder == null)
        {
            Transform existing = transform.Find("FPS_WeaponViewmodel");
            if (existing != null)
            {
                fpsWeaponHolder = existing;
            }
            else
            {
                GameObject holderObj = new GameObject("FPS_WeaponViewmodel");
                holderObj.transform.SetParent(transform, false);
                fpsWeaponHolder = holderObj.transform;
            }
        }

        if (fpsWeaponInstance == null)
        {
            fpsWeaponInstance = Instantiate(fpsWeaponPrefab, fpsWeaponHolder);
            fpsWeaponInstance.name = "AlienPlasmaCarbine_Viewmodel";
            fpsWeaponInstance.transform.localPosition = Vector3.zero;
            fpsWeaponInstance.transform.localRotation = Quaternion.identity;
            fpsWeaponInstance.transform.localScale = Vector3.one * fpsWeaponScale;

            foreach (Collider col in fpsWeaponInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }
        }

        if (fpsMuzzlePoint == null && fpsWeaponInstance != null)
        {
            Transform existingMuzzle = fpsWeaponInstance.transform.Find("FPS_MuzzlePoint");
            if (existingMuzzle != null)
            {
                fpsMuzzlePoint = existingMuzzle;
            }
            else
            {
                GameObject muzzleObj = new GameObject("FPS_MuzzlePoint");
                muzzleObj.transform.SetParent(fpsWeaponInstance.transform, false);
                fpsMuzzlePoint = muzzleObj.transform;
            }

            fpsMuzzlePoint.localPosition = fpsMuzzleLocalOffset;
            fpsMuzzlePoint.localRotation = Quaternion.identity;
        }

        if (fpsMuzzlePoint != null && fpsMuzzleFlashVfx == null)
        {
            fpsMuzzleFlashVfx = fpsMuzzlePoint.GetComponent<AlienMuzzleFlashVFX>();
            if (fpsMuzzleFlashVfx == null)
            {
                fpsMuzzleFlashVfx = fpsMuzzlePoint.gameObject.AddComponent<AlienMuzzleFlashVFX>();
            }
        }

        if (fpsMuzzleLight == null)
        {
            Transform lightParent = fpsMuzzlePoint != null ? fpsMuzzlePoint : fpsWeaponHolder;
            GameObject lightObj = new GameObject("FPS_MuzzleLight");
            lightObj.transform.SetParent(lightParent, false);
            lightObj.transform.localPosition = fpsMuzzlePoint != null ? Vector3.zero : new Vector3(0f, 0.02f, 0.36f);
            fpsMuzzleLight = lightObj.AddComponent<Light>();
            fpsMuzzleLight.type = LightType.Point;
            fpsMuzzleLight.color = new Color(0.32f, 0.94f, 1.0f);
            fpsMuzzleLight.intensity = 0f;
            fpsMuzzleLight.range = 7f;
            fpsMuzzleLight.shadows = LightShadows.None;
        }
    }

    private void UpdateFpsWeaponViewmodel(float dt)
    {
        bool menuOpen = GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsUpgradeMenuOpen || GameManager.Instance.IsGameOver);
        bool shouldShow = !isSpaceshipMode && enableFirstPersonCharacter && showFpsWeaponViewmodel && !menuOpen;
        SetFpsWeaponVisible(shouldShow);

        if (!shouldShow || fpsWeaponHolder == null) return;

        // 1. Smooth Look Sway
        Vector3 targetSway = new Vector3(
            Mathf.Clamp(-lastLookDeltaX * 0.0028f, -0.025f, 0.025f),
            Mathf.Clamp(lastLookDeltaY * 0.0024f, -0.020f, 0.020f),
            0f
        );
        weaponSwayOffset = Vector3.Lerp(weaponSwayOffset, targetSway, 1f - Mathf.Exp(-10f * dt));

        // Decay recoil smoothly and apply weapon transform BEFORE sampling muzzle position (zero 1-frame lag)
        float recoilRecover = 1f - Mathf.Exp(-16f * dt);
        weaponRecoilZ = Mathf.Lerp(weaponRecoilZ, 0f, recoilRecover);
        weaponRecoilPitch = Mathf.Lerp(weaponRecoilPitch, 0f, recoilRecover);

        Vector3 bobVec = new Vector3(currentBobOffset.x * 0.45f, currentBobOffset.y * 0.55f, 0f);
        fpsWeaponHolder.localPosition = fpsWeaponLocalOffset + weaponSwayOffset + bobVec + new Vector3(0f, 0f, weaponRecoilZ);
        fpsWeaponHolder.localRotation = Quaternion.Euler(fpsWeaponLocalEuler.x + weaponRecoilPitch, fpsWeaponLocalEuler.y, fpsWeaponLocalEuler.z - currentStrafeRoll * 0.6f);

        // Sync live Inspector edits to fpsMuzzleLocalOffset immediately in Play Mode
        if (fpsMuzzlePoint != null && fpsMuzzlePoint.localPosition != fpsMuzzleLocalOffset)
        {
            fpsMuzzlePoint.localPosition = fpsMuzzleLocalOffset;
        }

        // 2. Fire Input & Alien Laser Beam (Left Click / Gamepad RB while cursor locked)
        bool fireHeld =
            (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked && Mouse.current.leftButton.isPressed) ||
            (Gamepad.current != null && Gamepad.current.rightShoulder.isPressed);

        if (fireHeld && Time.time >= nextFpsFireTime)
        {
            nextFpsFireTime = Time.time + (1f / Mathf.Max(0.5f, fpsWeaponFireRate));

            Transform activeMuzzleTransform = (fpsCustomMuzzlePoint != null && fpsCustomMuzzlePoint.gameObject.activeInHierarchy)
                ? fpsCustomMuzzlePoint
                : fpsMuzzlePoint;

            Vector3 muzzleWorld = activeMuzzleTransform != null
                ? activeMuzzleTransform.position
                : fpsWeaponHolder.TransformPoint(fpsMuzzleLocalOffset * fpsWeaponScale);

            Vector3 camOrigin = transform.position;
            Vector3 camForward = transform.forward;
            Vector3 aimPoint = camOrigin + camForward * fpsWeaponRange;
            Vector3 hitNormal = -camForward;
            bool hasHit = false;
            Collider hitCollider = null;
            float closestDist = fpsWeaponRange;

            int hitCount = Physics.RaycastNonAlloc(
                camOrigin,
                camForward,
                hitBuffer,
                fpsWeaponRange,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (hit.collider == null || hit.distance < 0.55f) continue;
                if (IsTargetCollider(hit.collider)) continue;
                if (fpsWeaponHolder != null && hit.collider.transform.IsChildOf(fpsWeaponHolder)) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    aimPoint = hit.point;
                    hitNormal = hit.normal;
                    hitCollider = hit.collider;
                    hasHit = true;
                }
            }

            Transform damageOwner = playerMovement != null ? playerMovement.transform : transform;
            EnemySpaceship hitEnemy = EnemySpaceship.FindEnemyHitBySegment(camOrigin, aimPoint, 3.8f);
            if (hitEnemy == null && hitCollider != null)
            {
                hitEnemy = hitCollider.GetComponentInParent<EnemySpaceship>();
            }
            if (hitEnemy != null)
            {
                float enemyDist = Vector3.Distance(camOrigin, hitEnemy.transform.position);
                if (!hasHit || enemyDist < closestDist + 2.0f)
                {
                    aimPoint = hitEnemy.transform.position;
                    hitNormal = -camForward;
                }
                hitEnemy.TakeDamage(fpsWeaponDamage, damageOwner);
                hasHit = true;
            }

            if (hasHit && hitCollider != null)
            {
                Rigidbody hitRb = hitCollider.attachedRigidbody;
                if (hitRb != null && !hitRb.isKinematic)
                {
                    hitRb.AddForceAtPosition((aimPoint - muzzleWorld).normalized * 14f, aimPoint, ForceMode.Impulse);
                }
            }

            AlienLaserBeamVFX.SpawnBeam(activeMuzzleTransform, muzzleWorld, aimPoint, hitNormal, hasHit);
            if (fpsMuzzleFlashVfx != null) fpsMuzzleFlashVfx.TriggerFlash();
            fpsMuzzleFlashTimer = 0.07f;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAlienLaserShot();
            }

            // Apply crisp recoil kick immediately for instant tactile feedback
            weaponRecoilZ = -0.055f;
            weaponRecoilPitch = -5.5f;
            fpsWeaponHolder.localPosition = fpsWeaponLocalOffset + weaponSwayOffset + bobVec + new Vector3(0f, 0f, weaponRecoilZ);
            fpsWeaponHolder.localRotation = Quaternion.Euler(fpsWeaponLocalEuler.x + weaponRecoilPitch, fpsWeaponLocalEuler.y, fpsWeaponLocalEuler.z - currentStrafeRoll * 0.6f);
        }

        if (fpsMuzzleLight != null)
        {
            if (fpsMuzzleFlashTimer > 0f)
            {
                fpsMuzzleFlashTimer -= dt;
                fpsMuzzleLight.intensity = 10f * Mathf.Clamp01(fpsMuzzleFlashTimer / 0.07f);
            }
            else
            {
                fpsMuzzleLight.intensity = 0f;
            }
        }
    }

    private void SetFpsCrosshairVisible(bool visible)
    {
        if (visible && fpsCrosshairDotObj == null)
        {
            EnsureFpsCrosshairUI();
        }
        if (fpsCrosshairDotObj != null && fpsCrosshairDotObj.activeSelf != visible)
        {
            fpsCrosshairDotObj.SetActive(visible);
        }
    }

    private void EnsureFpsCrosshairUI()
    {
        if (fpsCrosshairDotObj != null) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.HudCanvas == null) gm.EnsureHUDElements();
        if (gm.HudCanvas == null) return;

        Transform existing = gm.HudCanvas.transform.Find("FPS_CenterCrosshairDot");
        if (existing != null)
        {
            fpsCrosshairDotObj = existing.gameObject;
            return;
        }

        fpsCrosshairDotObj = new GameObject("FPS_CenterCrosshairDot", typeof(RectTransform), typeof(Image));
        fpsCrosshairDotObj.transform.SetParent(gm.HudCanvas.transform, false);

        RectTransform rect = fpsCrosshairDotObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(4f, 4f);

        Image img = fpsCrosshairDotObj.GetComponent<Image>();
        img.color = new Color(0.96f, 0.97f, 1.0f, 0.78f);
        img.raycastTarget = false;

        Outline outline = fpsCrosshairDotObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.45f);
        outline.effectDistance = new Vector2(1f, -1f);
    }

    // =========================================================================
    // GRAVITY-ALIGNED SPACESHIP CHASE CAMERA (GIMBAL-LOCK FREE)
    // =========================================================================

    private void ReadLookInputSpaceship()
    {
        float dt = Time.deltaTime;
        float unscaledDt = Time.unscaledDeltaTime;

        // Smoothly transport the camera's local gravity horizon along the asteroid curvature
        if (activeSpaceship != null && activeSpaceship.enableAsteroidGravity)
        {
            shipGravityAlignment = AsteroidGravityField.ComputeGravityAlignment(
                shipGravityAlignment,
                activeSpaceship.transform.position,
                160f * Mathf.Max(0.0001f, dt)
            );
        }
        else
        {
            shipGravityAlignment = Quaternion.Slerp(shipGravityAlignment, Quaternion.identity, 1f - Mathf.Exp(-6f * dt));
        }

        float lookX = 0f;
        float lookY = 0f;
        bool hasManualInput = false;

        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            if (mouseDelta.sqrMagnitude > 0.001f && mouseDelta.sqrMagnitude < 40000f)
            {
                lookX += mouseDelta.x * mouseSensitivity;
                lookY += mouseDelta.y * mouseSensitivity;
                hasManualInput = true;
            }
        }

        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            float magnitude = rightStick.magnitude;

            if (magnitude > stickDeadzone)
            {
                float normalizedMag = Mathf.Clamp01((magnitude - stickDeadzone) / (1f - stickDeadzone));
                float curvedMag = Mathf.Pow(normalizedMag, stickResponseCurve);
                Vector2 curvedStick = rightStick.normalized * curvedMag;

                lookX += curvedStick.x * controllerYawSpeed * unscaledDt;
                lookY += curvedStick.y * controllerPitchSpeed * unscaledDt;
                hasManualInput = true;
            }
        }

        float yDirection = invertY ? 1f : -1f;
        targetShipLocalYaw += lookX;
        targetShipLocalPitch = Mathf.Clamp(targetShipLocalPitch + lookY * yDirection, -72f, 72f);

        if (hasManualInput)
        {
            lastManualLookTime = Time.unscaledTime;
        }
        else if (Time.unscaledTime - lastManualLookTime > 0.65f)
        {
            // Express the ship's forward vector inside the local asteroid tangent frame (zero gimbal lock!)
            Vector3 localShipForward = Quaternion.Inverse(shipGravityAlignment) * activeSpaceship.transform.forward;
            float shipLocalYaw = Mathf.Atan2(localShipForward.x, localShipForward.z) * Mathf.Rad2Deg;
            float shipLocalPitch = -Mathf.Asin(Mathf.Clamp(localShipForward.y, -0.95f, 0.95f)) * Mathf.Rad2Deg + 8f;

            float chaseFactor = 1f - Mathf.Exp(-shipAutoChaseSpeed * dt);
            targetShipLocalYaw = Mathf.LerpAngle(targetShipLocalYaw, shipLocalYaw, chaseFactor);
            targetShipLocalPitch = Mathf.Lerp(targetShipLocalPitch, Mathf.Clamp(shipLocalPitch, -65f, 65f), chaseFactor);
        }

        float smoothFactor = 1f - Mathf.Exp(-14f * dt);
        currentShipLocalYaw = Mathf.LerpAngle(currentShipLocalYaw, targetShipLocalYaw, smoothFactor);
        currentShipLocalPitch = Mathf.Lerp(currentShipLocalPitch, targetShipLocalPitch, smoothFactor);
    }

    private void UpdateSpaceshipCameraTransform()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Transform shipTransform = activeSpaceship.transform;
        Vector3 localUp = activeSpaceship.enableAsteroidGravity
            ? AsteroidGravityField.GetUpAxis(shipTransform.position)
            : shipTransform.up;

        Vector3 rawShipPivot = shipTransform.position + localUp * shipPivotHeight;
        smoothedPivotPos = Vector3.SmoothDamp(smoothedPivotPos, rawShipPivot, ref shipPivotVelocity, 0.035f, Mathf.Infinity, dt);

        float targetLateral = -activeSpaceship.CurrentSteerInput.x * shipLateralGForceOffset;
        currentShipLateralOffset = Mathf.Lerp(currentShipLateralOffset, targetLateral, 1f - Mathf.Exp(-5.5f * dt));

        float targetCamRoll = activeSpaceship.CurrentBankAngle * 0.22f;
        currentShipCameraRoll = Mathf.Lerp(currentShipCameraRoll, targetCamRoll, 1f - Mathf.Exp(-6f * dt));

        // Compose gravity alignment * local orbit rotation so 360-degree asteroid orbits never flip or gimbal-lock
        Quaternion localOrbit = Quaternion.Euler(currentShipLocalPitch, currentShipLocalYaw, currentShipCameraRoll);
        Quaternion orbitRot = (shipGravityAlignment * localOrbit).normalized;

        bool isOverdrive = activeSpaceship.IsOverdriveActive;
        float desiredShipDist = shipDefaultDistance
            + (activeSpaceship.CurrentThrottleInput * shipBoostDistanceAdd)
            + (isOverdrive ? 3.0f : 0f)
            + (activeSpaceship.CurrentBrakeInput * shipBrakeDistanceOffset);

        Vector3 pivotWithGForce = smoothedPivotPos + (orbitRot * Vector3.right) * currentShipLateralOffset;
        Vector3 backDir = orbitRot * Vector3.back;

        float safeDist = ResolveCameraCollision(pivotWithGForce, backDir, desiredShipDist);
        currentDistance = Mathf.Lerp(currentDistance, safeDist, 1f - Mathf.Exp(-8f * dt));

        Vector3 boostShake = Vector3.zero;
        if (isOverdrive)
        {
            float shakeAmt = 0.14f;
            boostShake = (orbitRot * Vector3.right) * (Mathf.Sin(Time.time * 72f) * shakeAmt)
                       + (orbitRot * Vector3.up) * (Mathf.Cos(Time.time * 83f) * shakeAmt);
        }
        else if (activeSpaceship.CurrentThrottleInput > 0.75f && activeSpaceship.NormalizedSpeed > 0.6f)
        {
            float shakeAmt = (activeSpaceship.CurrentThrottleInput - 0.75f) * 0.08f;
            boostShake = (orbitRot * Vector3.right) * (Mathf.Sin(Time.time * 55f) * shakeAmt)
                       + (orbitRot * Vector3.up) * (Mathf.Cos(Time.time * 63f) * shakeAmt);
        }

        Vector3 finalPos = pivotWithGForce + backDir * currentDistance + boostShake;
        transform.SetPositionAndRotation(finalPos, orbitRot);

        if (cam != null)
        {
            float speedBlend = Mathf.Clamp01(activeSpaceship.NormalizedSpeed * 0.75f + activeSpaceship.CurrentThrottleInput * 0.35f);
            float targetFOV = baseFOV + 4f + (shipBoostFOVAdd * speedBlend) + (isOverdrive ? 18f : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, 1f - Mathf.Exp(-fovTransitionSpeed * dt));
        }
    }

    // =========================================================================
    // LEGACY THIRD-PERSON CAMERA (FALLBACK IF enableFirstPersonCharacter = false)
    // =========================================================================

    private void ReadLookInput()
    {
        float lookX = 0f;
        float lookY = 0f;
        bool hasManualInput = false;

        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            if (mouseDelta.sqrMagnitude > 0.001f)
            {
                lookX += mouseDelta.x * mouseSensitivity;
                lookY += mouseDelta.y * mouseSensitivity;
                hasManualInput = true;
            }
        }

        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            float magnitude = rightStick.magnitude;

            if (magnitude > stickDeadzone)
            {
                float normalizedMag = Mathf.Clamp01((magnitude - stickDeadzone) / (1f - stickDeadzone));
                float curvedMag = Mathf.Pow(normalizedMag, stickResponseCurve);
                Vector2 curvedStick = rightStick.normalized * curvedMag;

                lookX += curvedStick.x * controllerYawSpeed * Time.unscaledDeltaTime;
                lookY += curvedStick.y * controllerPitchSpeed * Time.unscaledDeltaTime;
                hasManualInput = true;
            }
        }

        if (hasManualInput)
        {
            lastManualLookTime = Time.unscaledTime;
        }
        else if (enableGentleOrbitAssist && playerMovement != null && Time.unscaledTime - lastManualLookTime > orbitAssistDelay)
        {
            float horizInput = playerMovement.InputX;
            float moveSpeed = playerMovement.Speed;
            if (moveSpeed > 0.15f && Mathf.Abs(horizInput) > 0.2f)
            {
                lookX += horizInput * orbitAssistStrength * Mathf.Clamp01(moveSpeed) * Time.deltaTime;
            }
        }

        float yDirection = invertY ? 1f : -1f;
        lastLookDeltaX = lookX;
        lastLookDeltaY = lookY * yDirection;
        targetYaw += lookX;
        targetPitch = Mathf.Clamp(targetPitch + lookY * yDirection, minPitch, maxPitch);

        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, rotationSmoothTime, Mathf.Infinity, dt);
            currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, rotationSmoothTime, Mathf.Infinity, dt);
        }
    }

    private Vector3 GetTargetPivotPosition()
    {
        return target.position + Vector3.up * (pivotHeight + lookAtHeightOffset);
    }

    private void UpdatePivotFollow()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 rawPivot = GetTargetPivotPosition();

        Vector2 currentXZ = new Vector2(smoothedPivotPos.x, smoothedPivotPos.z);
        Vector2 targetXZ = new Vector2(rawPivot.x, rawPivot.z);
        currentXZ = Vector2.SmoothDamp(currentXZ, targetXZ, ref horizontalPosVelocity, horizontalFollowSmoothTime, Mathf.Infinity, dt);

        bool grounded = playerMovement == null || playerMovement.isGrounded;
        float verticalSmoothTime = grounded ? verticalFollowSmoothTimeGround : verticalFollowSmoothTimeAir;
        float currentY = Mathf.SmoothDamp(smoothedPivotPos.y, rawPivot.y, ref verticalPosVelocity, verticalSmoothTime, Mathf.Infinity, dt);

        landingDipOffset += landingDipVelocity * dt;
        landingDipVelocity = Mathf.Lerp(landingDipVelocity, -landingDipOffset * 28f, dt * 12f);
        landingDipOffset = Mathf.Clamp(landingDipOffset, -0.28f, 0.1f);

        smoothedPivotPos = new Vector3(currentXZ.x, currentY + landingDipOffset, currentXZ.y);
    }

    private void UpdateCameraTransform()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

        bool isSprinting = playerMovement != null && playerMovement.IsSprintingActive();
        float targetSprintBlend = isSprinting ? 1f : 0f;
        currentSprintBlend = Mathf.Lerp(currentSprintBlend, targetSprintBlend, dt * fovTransitionSpeed);

        float desiredDistance = CalculateOrbitDistanceForPitch(currentPitch) + (sprintDistanceBoost * currentSprintBlend);

        Vector3 rightDir = orbitRotation * Vector3.right;
        Vector3 shoulderPivot = smoothedPivotPos + rightDir * shoulderOffset;

        if (Mathf.Abs(shoulderOffset) > 0.01f)
        {
            Vector3 toShoulder = shoulderPivot - smoothedPivotPos;
            float shoulderDist = toShoulder.magnitude;
            if (Physics.SphereCast(smoothedPivotPos, collisionRadius * 0.75f, toShoulder.normalized, out RaycastHit sideHit, shoulderDist, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                if (!IsTargetCollider(sideHit.collider))
                {
                    shoulderPivot = smoothedPivotPos + toShoulder.normalized * Mathf.Max(0f, sideHit.distance - 0.05f);
                }
            }
        }

        Vector3 backDir = orbitRotation * Vector3.back;
        float targetSafeDistance = ResolveCameraCollision(shoulderPivot, backDir, desiredDistance);

        float distLerpSpeed = targetSafeDistance < currentDistance ? collisionPullInSpeed : collisionPushOutSpeed;
        currentDistance = Mathf.Lerp(currentDistance, targetSafeDistance, 1f - Mathf.Exp(-distLerpSpeed * dt));

        Vector3 bobOffset = Vector3.zero;
        if (playerMovement != null && playerMovement.isGrounded && playerMovement.Speed > 0.1f)
        {
            float bobFreq = Mathf.Lerp(7.5f, 12.5f, currentSprintBlend);
            bobTimer += dt * bobFreq;
            float bobAmp = movementBobAmount * Mathf.Clamp01(playerMovement.Speed);
            bobOffset = (orbitRotation * Vector3.up) * (Mathf.Sin(bobTimer) * bobAmp) +
                        (orbitRotation * Vector3.right) * (Mathf.Cos(bobTimer * 0.5f) * bobAmp * 0.5f);
        }
        else
        {
            bobTimer = 0f;
        }

        Vector3 finalCameraPos = shoulderPivot + backDir * currentDistance + bobOffset;
        transform.SetPositionAndRotation(finalCameraPos, orbitRotation);

        if (cam != null)
        {
            float targetFOV = baseFOV + (sprintFOVBoost * currentSprintBlend);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, 1f - Mathf.Exp(-fovTransitionSpeed * dt));
        }
    }

    private float CalculateOrbitDistanceForPitch(float pitch)
    {
        if (pitch < 0f)
        {
            float t = Mathf.InverseLerp(0f, minPitch, pitch);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(defaultDistance, lookUpDistance, t);
        }
        else
        {
            float t = Mathf.InverseLerp(0f, maxPitch, pitch);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(defaultDistance, lookDownDistance, t);
        }
    }

    private float ResolveCameraCollision(Vector3 origin, Vector3 direction, float maxDistance)
    {
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            collisionRadius,
            direction,
            hitBuffer,
            maxDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = maxDistance;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hitBuffer[i];
            if (hit.collider == null || IsTargetCollider(hit.collider))
                continue;

            if (hit.distance > 0.001f && hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
            }
        }

        return Mathf.Clamp(closestDistance, minCollisionDistance, maxDistance);
    }

    private bool IsTargetCollider(Collider col)
    {
        if (target == null || col == null) return false;
        return col.transform == target || col.transform.IsChildOf(target) || col.transform.root == target.root;
    }
}
