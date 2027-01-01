using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using SpaceDorr.Combat;
using SpaceDorr.Environment;
using SpaceDorr.UI;

namespace SpaceDorr.Player
{
    /// <summary>
    /// Kontroler kamera dual-mode untuk Space Dorr!:
    /// 1. Station Mode (Operator): Kamera First-Person halus dengan head-bob, tilt strafe, FOV sprint, dan viewmodel senjata.
    /// 2. Spaceship Mode (Pilot): Kamera kejar Third-Person selaras gravitasi asteroid (bebas gimbal lock 360 derajat).
    /// </summary>
    public partial class ThirdPersonCamera : MonoBehaviour
    {
        [Header("AAA First-Person Camera (Station Mode)")]
        [FormerlySerializedAs("enableFirstPersonCharacter")]
        [Tooltip("Gunakan sudut pandang First-Person saat berjalan di dalam stasiun.")]
        [SerializeField] private bool m_enableFirstPersonCharacter = true;

        [FormerlySerializedAs("fpsEyeHeight")]
        [Tooltip("Tinggi mata di atas posisi Transform karakter.")]
        [SerializeField] private float m_fpsEyeHeight = 1.60f;

        [FormerlySerializedAs("fpsMinPitch")]
        [Tooltip("Batas sudut pandang atas maksimum (derajat).")]
        [SerializeField] private float m_fpsMinPitch = -85f;

        [FormerlySerializedAs("fpsMaxPitch")]
        [Tooltip("Batas sudut pandang bawah maksimum (derajat).")]
        [SerializeField] private float m_fpsMaxPitch = 85f;

        [FormerlySerializedAs("fpsMouseSensitivity")]
        [SerializeField] private float m_fpsMouseSensitivity = 0.14f;

        [FormerlySerializedAs("fpsLookSmoothing")]
        [Range(12f, 60f)] [SerializeField] private float m_fpsLookSmoothing = 36f;

        [FormerlySerializedAs("fpsBaseFOV")]
        [SerializeField] private float m_fpsBaseFOV = 68f;

        [FormerlySerializedAs("fpsSprintFOV")]
        [SerializeField] private float m_fpsSprintFOV = 76f;

        [FormerlySerializedAs("fpsFovSmoothTime")]
        [SerializeField] private float m_fpsFovSmoothTime = 0.12f;

        [FormerlySerializedAs("fpsBobFrequency")]
        [SerializeField] private float m_fpsBobFrequency = 1.85f;

        [FormerlySerializedAs("fpsBobAmplitudeY")]
        [SerializeField] private float m_fpsBobAmplitudeY = 0.030f;

        [FormerlySerializedAs("fpsBobAmplitudeX")]
        [SerializeField] private float m_fpsBobAmplitudeX = 0.016f;

        [FormerlySerializedAs("fpsStrafeTiltDegrees")]
        [SerializeField] private float m_fpsStrafeTiltDegrees = 1.4f;

        [FormerlySerializedAs("fpsStrafeTiltSpeed")]
        [SerializeField] private float m_fpsStrafeTiltSpeed = 10f;

        [FormerlySerializedAs("showFpsCrosshairDot")]
        [SerializeField] private bool m_showFpsCrosshairDot = true;

        [Header("First-Person Weapon Viewmodel (Alien Plasma Carbine)")]
        [FormerlySerializedAs("showFpsWeaponViewmodel")]
        [SerializeField] private bool m_showFpsWeaponViewmodel = true;

        [FormerlySerializedAs("fpsWeaponPrefab")]
        [Tooltip("Prefab senjata FPS (dimuat otomatis dari Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab bila kosong).")]
        [SerializeField] private GameObject m_fpsWeaponPrefab;

        [FormerlySerializedAs("fpsWeaponLocalOffset")]
        [SerializeField] private Vector3 m_fpsWeaponLocalOffset = new Vector3(0.24f, -0.21f, 0.42f);

        [FormerlySerializedAs("fpsWeaponLocalEuler")]
        [SerializeField] private Vector3 m_fpsWeaponLocalEuler = new Vector3(1.5f, -3.5f, 0f);

        [FormerlySerializedAs("fpsWeaponScale")]
        [SerializeField] private float m_fpsWeaponScale = 0.72f;

        [FormerlySerializedAs("fpsWeaponFireRate")]
        [SerializeField] private float m_fpsWeaponFireRate = 6.5f;

        [FormerlySerializedAs("fpsMuzzleLocalOffset")]
        [Tooltip("Offset titik laras lokal pada model senjata (bisa diatur live saat Play Mode).")]
        [SerializeField] private Vector3 m_fpsMuzzleLocalOffset = new Vector3(0f, 0.016f, 0.50f);

        [FormerlySerializedAs("fpsCustomMuzzlePoint")]
        [Tooltip("Transform kustom opsional untuk mengganti titik keluarnya proyektil secara langsung.")]
        [SerializeField] private Transform m_fpsCustomMuzzlePoint;

        [FormerlySerializedAs("fpsWeaponDamage")]
        [SerializeField] private float m_fpsWeaponDamage = 18f;

        [FormerlySerializedAs("fpsWeaponRange")]
        [SerializeField] private float m_fpsWeaponRange = 160f;

        [Header("Legacy Third-Person Framing (Fallback)")]
        [FormerlySerializedAs("target")]
        [SerializeField] private Transform m_target;

        [FormerlySerializedAs("pivotHeight")]
        [SerializeField] private float m_pivotHeight = 1.45f;

        [FormerlySerializedAs("shoulderOffset")]
        [Range(-1f, 1f)] [SerializeField] private float m_shoulderOffset = 0.3f;

        [FormerlySerializedAs("lookAtHeightOffset")]
        [SerializeField] private float m_lookAtHeightOffset = 0.15f;

        [Header("Orbit Distance & Pitch Curve")]
        [FormerlySerializedAs("defaultDistance")]
        [SerializeField] private float m_defaultDistance = 2.8f;

        [FormerlySerializedAs("lookUpDistance")]
        [SerializeField] private float m_lookUpDistance = 1.85f;

        [FormerlySerializedAs("lookDownDistance")]
        [SerializeField] private float m_lookDownDistance = 3.4f;

        [FormerlySerializedAs("minPitch")]
        [SerializeField] private float m_minPitch = -35f;

        [FormerlySerializedAs("maxPitch")]
        [SerializeField] private float m_maxPitch = 65f;

        [Header("Input & Sensitivity (Mouse & Controller)")]
        [FormerlySerializedAs("mouseSensitivity")]
        [SerializeField] private float m_mouseSensitivity = 0.14f;

        [FormerlySerializedAs("controllerYawSpeed")]
        [SerializeField] private float m_controllerYawSpeed = 190f;

        [FormerlySerializedAs("controllerPitchSpeed")]
        [SerializeField] private float m_controllerPitchSpeed = 130f;

        [FormerlySerializedAs("stickResponseCurve")]
        [Range(1f, 3f)] [SerializeField] private float m_stickResponseCurve = 1.75f;

        [FormerlySerializedAs("stickDeadzone")]
        [Range(0.02f, 0.3f)] [SerializeField] private float m_stickDeadzone = 0.1f;

        [FormerlySerializedAs("rotationSmoothTime")]
        [Range(0.01f, 0.2f)] [SerializeField] private float m_rotationSmoothTime = 0.045f;

        [FormerlySerializedAs("invertY")]
        [SerializeField] private bool m_invertY;

        [Header("Follow Damping & Auto-Align")]
        [FormerlySerializedAs("horizontalFollowSmoothTime")]
        [Range(0.01f, 0.3f)] [SerializeField] private float m_horizontalFollowSmoothTime = 0.05f;

        [FormerlySerializedAs("verticalFollowSmoothTimeGround")]
        [Range(0.01f, 0.4f)] [SerializeField] private float m_verticalFollowSmoothTimeGround = 0.07f;

        [FormerlySerializedAs("verticalFollowSmoothTimeAir")]
        [Range(0.05f, 0.5f)] [SerializeField] private float m_verticalFollowSmoothTimeAir = 0.16f;

        [FormerlySerializedAs("enableGentleOrbitAssist")]
        [SerializeField] private bool m_enableGentleOrbitAssist = true;

        [FormerlySerializedAs("orbitAssistDelay")]
        [SerializeField] private float m_orbitAssistDelay = 1.25f;

        [FormerlySerializedAs("orbitAssistStrength")]
        [SerializeField] private float m_orbitAssistStrength = 22f;

        [Header("Spring-Arm Collision (Anti-Clipping)")]
        [FormerlySerializedAs("collisionRadius")]
        [SerializeField] private float m_collisionRadius = 0.22f;

        [FormerlySerializedAs("minCollisionDistance")]
        [SerializeField] private float m_minCollisionDistance = 0.45f;

        [FormerlySerializedAs("collisionPullInSpeed")]
        [SerializeField] private float m_collisionPullInSpeed = 28f;

        [FormerlySerializedAs("collisionPushOutSpeed")]
        [SerializeField] private float m_collisionPushOutSpeed = 6.5f;

        [FormerlySerializedAs("collisionLayers")]
        [SerializeField] private LayerMask m_collisionLayers = ~0;

        [Header("Dynamic Effects (FOV, Sprint & Landing)")]
        [FormerlySerializedAs("baseFOV")]
        [SerializeField] private float m_baseFOV = 50f;

        [FormerlySerializedAs("sprintFOVBoost")]
        [SerializeField] private float m_sprintFOVBoost = 8f;

        [FormerlySerializedAs("sprintDistanceBoost")]
        [SerializeField] private float m_sprintDistanceBoost = 0.35f;

        [FormerlySerializedAs("fovTransitionSpeed")]
        [SerializeField] private float m_fovTransitionSpeed = 5.5f;

        [FormerlySerializedAs("movementBobAmount")]
        [SerializeField] private float m_movementBobAmount = 0.025f;

        [Header("Spaceship Flight Camera Settings")]
        [FormerlySerializedAs("isSpaceshipMode")]
        [SerializeField] private bool m_isSpaceshipMode;

        [FormerlySerializedAs("activeSpaceship")]
        [SerializeField] private SpaceshipController m_activeSpaceship;

        [FormerlySerializedAs("shipDefaultDistance")]
        [SerializeField] private float m_shipDefaultDistance = 13.0f;

        [FormerlySerializedAs("shipPivotHeight")]
        [SerializeField] private float m_shipPivotHeight = 2.0f;

        [FormerlySerializedAs("shipBoostDistanceAdd")]
        [SerializeField] private float m_shipBoostDistanceAdd = 3.6f;

        [FormerlySerializedAs("shipBrakeDistanceOffset")]
        [SerializeField] private float m_shipBrakeDistanceOffset = -2.2f;

        [FormerlySerializedAs("shipBoostFOVAdd")]
        [SerializeField] private float m_shipBoostFOVAdd = 16f;

        [FormerlySerializedAs("shipLateralGForceOffset")]
        [SerializeField] private float m_shipLateralGForceOffset = 1.6f;

        [FormerlySerializedAs("shipAutoChaseSpeed")]
        [SerializeField] private float m_shipAutoChaseSpeed = 3.2f;

        // Status internal kamera
        private readonly RaycastHit[] m_hitBuffer = new RaycastHit[16];
        private Camera m_cam;
        private Transform m_characterTarget;
        private MovementInput m_playerMovement;
        private float m_targetYaw;
        private float m_targetPitch;
        private float m_currentYaw;
        private float m_currentPitch;
        private float m_yawVelocity;
        private float m_pitchVelocity;

        // Status orbit pesawat selaras gravitasi (bebas gimbal lock)
        private Quaternion m_shipGravityAlignment = Quaternion.identity;
        private float m_targetShipLocalYaw;
        private float m_targetShipLocalPitch = 8f;
        private float m_currentShipLocalYaw;
        private float m_currentShipLocalPitch = 8f;

        private Vector3 m_smoothedPivotPos;
        private Vector2 m_horizontalPosVelocity;
        private float m_verticalPosVelocity;
        private Vector3 m_shipPivotVelocity;
        private float m_currentShipLateralOffset;
        private float m_currentShipCameraRoll;
        private float m_currentDistance;
        private float m_currentSprintBlend;
        private float m_lastManualLookTime = -10f;

        // Status prosedural FPS
        private float m_smoothedEyeY;
        private bool m_eyeYInitialized;
        private float m_landingDipOffset;
        private float m_landingDipVelocity;
        private float m_bobTimer;
        private Vector2 m_currentBobOffset;
        private float m_currentStrafeRoll;
        private float m_fpsFovVelocity;
        private GameObject m_fpsCrosshairDotObj;
        private UnityEngine.UI.Image m_fpsCrosshairImage;
        private RectTransform m_fpsCrosshairRect;
        private float m_fpsHitmarkerTimer;

        // Status senjata viewmodel FPS
        private Transform m_fpsWeaponHolder;
        private GameObject m_fpsWeaponInstance;
        private Vector3 m_weaponSwayOffset;
        private float m_weaponRecoilZ;
        private float m_weaponRecoilPitch;
        private float m_nextFpsFireTime;
        private Light m_fpsMuzzleLight;
        private Transform m_fpsMuzzlePoint;
        private AlienMuzzleFlashVFX m_fpsMuzzleFlashVfx;
        private float m_fpsMuzzleFlashTimer;
        private float m_lastLookDeltaX;
        private float m_lastLookDeltaY;

        // Status sinematik & guncangan ledakan
        private float m_explosionShakeIntensity;
        private bool m_isDestructionCinematicActive;
        private Vector3 m_destructionFocusPos;
        private float m_destructionOrbitDist = 35f;
        private float m_destructionOrbitYaw;
        private float m_destructionOrbitPitch = 18f;

        public float CurrentYaw => m_currentYaw;
        public float CurrentPitch => m_currentPitch;

        public bool enableFirstPersonCharacter { get => m_enableFirstPersonCharacter; set => m_enableFirstPersonCharacter = value; }
        public Vector3 fpsMuzzleLocalOffset { get => m_fpsMuzzleLocalOffset; set => m_fpsMuzzleLocalOffset = value; }
        public Transform fpsCustomMuzzlePoint { get => m_fpsCustomMuzzlePoint; set => m_fpsCustomMuzzlePoint = value; }
        public Transform target { get => m_target; set => m_target = value; }
        public bool isSpaceshipMode { get => m_isSpaceshipMode; set => m_isSpaceshipMode = value; }
        public SpaceshipController activeSpaceship { get => m_activeSpaceship; set => m_activeSpaceship = value; }

        private void Awake()
        {
            m_cam = GetComponent<Camera>();
            DisableConflictingCinemachine();
        }

        private void Start()
        {
            if (m_target == null)
            {
                MovementInput foundPlayer = FindAnyObjectByType<MovementInput>();
                if (foundPlayer != null)
                {
                    m_target = foundPlayer.transform;
                    m_characterTarget = foundPlayer.transform;
                    m_playerMovement = foundPlayer;
                }
            }
            else
            {
                m_characterTarget = m_target;
                m_playerMovement = m_target.GetComponent<MovementInput>();
            }

            if (m_playerMovement != null)
            {
                m_enableFirstPersonCharacter = m_playerMovement.useFirstPersonMode;
            }

            DisableConflictingCinemachine();

            if (m_target != null)
            {
                m_targetYaw = m_target.eulerAngles.y;
                m_currentYaw = m_targetYaw;
                m_targetPitch = m_enableFirstPersonCharacter ? 0f : 12f;
                m_currentPitch = m_targetPitch;
                m_smoothedPivotPos = GetTargetPivotPosition();
                m_smoothedEyeY = m_target.position.y + m_fpsEyeHeight;
                m_eyeYInitialized = true;
            }
            else
            {
                m_targetYaw = transform.eulerAngles.y;
                m_currentYaw = m_targetYaw;
            }

            m_currentDistance = m_defaultDistance;
            if (m_cam != null)
            {
                m_cam.fieldOfView = m_enableFirstPersonCharacter ? m_fpsBaseFOV : m_baseFOV;
                m_cam.nearClipPlane = 0.08f;
            }

            LockCursor(true);
        }

        private void LateUpdate()
        {
            if (m_isDestructionCinematicActive)
            {
                UpdateDestructionCinematic();
                return;
            }

            if (IsTerminalFocusActive)
            {
                UpdateTerminalFocusCamera();
                return;
            }

            if (m_target == null) return;

            bool uiBlocking = ManagementConsoleUI.IsAnyOpen || (GameManager.Instance != null
                && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsUpgradeMenuOpen));
            if (uiBlocking)
            {
                SetFpsCrosshairVisible(false);
                if (ManagementConsoleUI.IsAnyOpen) SetFpsWeaponVisible(false);
                return;
            }

            HandleCursorToggle();

            if (!m_isSpaceshipMode)
            {
                HandlePerspectiveToggleInput();
            }

            if (m_isSpaceshipMode && m_activeSpaceship != null)
            {
                SetFpsCrosshairVisible(false);
                ReadLookInputSpaceship();
                UpdateSpaceshipCameraTransform();
            }
            else if (m_enableFirstPersonCharacter)
            {
                SetFpsCrosshairVisible(m_showFpsCrosshairDot);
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

            ApplyExplosionShake(0.35f, 3.2f, Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Mengalihkan kamera antara mode First-Person stasiun dan mode kejar pesawat selaras gravitasi.
        /// </summary>
        public void SetSpaceshipMode(bool spaceshipActive, SpaceshipController ship)
        {
            if (m_characterTarget == null && m_playerMovement != null)
            {
                m_characterTarget = m_playerMovement.transform;
            }

            m_isSpaceshipMode = spaceshipActive && ship != null;
            m_activeSpaceship = ship;

            if (m_isSpaceshipMode)
            {
                m_target = ship.transform;
                m_shipGravityAlignment = AsteroidGravityField.ComputeGravityAlignment(Quaternion.identity, ship.transform.position);

                Vector3 localFwd = Quaternion.Inverse(m_shipGravityAlignment) * ship.transform.forward;
                m_targetShipLocalYaw = Mathf.Atan2(localFwd.x, localFwd.z) * Mathf.Rad2Deg;
                m_targetShipLocalPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localFwd.y, -0.95f, 0.95f)) * Mathf.Rad2Deg + 8f, -65f, 65f);
                m_currentShipLocalYaw = m_targetShipLocalYaw;
                m_currentShipLocalPitch = m_targetShipLocalPitch;

                m_currentDistance = m_shipDefaultDistance;
                Vector3 localUp = AsteroidGravityField.GetUpAxis(ship.transform.position);
                m_smoothedPivotPos = ship.transform.position + localUp * m_shipPivotHeight;

                Quaternion orbitRot = (m_shipGravityAlignment * Quaternion.Euler(m_currentShipLocalPitch, m_currentShipLocalYaw, 0f)).normalized;
                transform.SetPositionAndRotation(m_smoothedPivotPos - (orbitRot * Vector3.forward) * m_shipDefaultDistance, orbitRot);

                SetFpsCrosshairVisible(false);
                SetFpsWeaponVisible(false);
            }
            else if (m_characterTarget != null)
            {
                m_target = m_characterTarget;
                m_targetYaw = m_characterTarget.eulerAngles.y;
                m_currentYaw = m_targetYaw;
                m_targetPitch = m_enableFirstPersonCharacter ? 0f : 12f;
                m_currentPitch = m_targetPitch;
                m_currentBobOffset = Vector2.zero;
                m_currentStrafeRoll = 0f;
                m_landingDipOffset = 0f;
                m_landingDipVelocity = 0f;
                m_smoothedEyeY = m_characterTarget.position.y + m_fpsEyeHeight;
                m_eyeYInitialized = true;

                if (m_enableFirstPersonCharacter)
                {
                    Vector3 eyePos = m_characterTarget.position + Vector3.up * m_fpsEyeHeight;
                    transform.SetPositionAndRotation(eyePos, Quaternion.Euler(m_currentPitch, m_currentYaw, 0f));
                    if (m_cam != null)
                    {
                        m_cam.fieldOfView = m_fpsBaseFOV;
                        m_cam.nearClipPlane = 0.08f;
                    }
                }
                else
                {
                    m_currentDistance = m_defaultDistance;
                    m_smoothedPivotPos = GetTargetPivotPosition();
                    Quaternion rot = Quaternion.Euler(m_currentPitch, m_currentYaw, 0f);
                    transform.SetPositionAndRotation(m_smoothedPivotPos - (rot * Vector3.forward) * m_defaultDistance, rot);
                }
            }
        }

        /// <summary>
        /// Mengembalikan rotasi orbit aktif kamera (memperhitungkan gravitasi asteroid saat mode pesawat).
        /// </summary>
        public Quaternion GetOrbitRotation()
        {
            if (m_isSpaceshipMode)
            {
                return (m_shipGravityAlignment * Quaternion.Euler(m_currentShipLocalPitch, m_currentShipLocalYaw, 0f)).normalized;
            }
            return Quaternion.Euler(m_currentPitch, m_currentYaw, 0f);
        }

        /// <summary>
        /// Menonaktifkan komponen Cinemachine pada kamera utama agar tidak berebut transform.
        /// </summary>
        public void DisableConflictingCinemachine()
        {
            Behaviour[] behaviours = GetComponents<Behaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i] != this && behaviours[i].GetType().Name.Contains("Cinemachine"))
                {
                    behaviours[i].enabled = false;
                }
            }
        }

        /// <summary>Memberikan hentakan kamera ke bawah saat karakter mendarat.</summary>
        public void TriggerLandingImpact(float impactStrength)
        {
            m_landingDipVelocity -= Mathf.Clamp(impactStrength, 0.35f, 3.2f);
        }

        /// <summary>Memulai kamera orbit sinematik saat pesawat atau stasiun hancur.</summary>
        public void StartDestructionCinematic(Vector3 focusWorldPos, float viewingDistance = 36f)
        {
            m_isDestructionCinematicActive = true;
            m_destructionFocusPos = focusWorldPos;
            m_destructionOrbitDist = viewingDistance;
            SetFpsCrosshairVisible(false);

            Vector3 fromFocus = transform.position - focusWorldPos;
            m_destructionOrbitYaw = fromFocus.sqrMagnitude > 1f
                ? Mathf.Atan2(fromFocus.x, fromFocus.z) * Mathf.Rad2Deg
                : m_currentYaw;
            m_destructionOrbitPitch = 20f;
        }

        /// <summary>Menghentikan kamera orbit sinematik kehancuran.</summary>
        public void StopDestructionCinematic()
        {
            m_isDestructionCinematicActive = false;
        }

        /// <summary>Menambahkan intensitas guncangan ledakan pada kamera.</summary>
        public void TriggerExplosionShake(float strength)
        {
            m_explosionShakeIntensity = Mathf.Clamp(m_explosionShakeIntensity + strength, 0f, 2.2f);
        }

        private void UpdateDestructionCinematic()
        {
            SetFpsCrosshairVisible(false);
            float unscaledDt = Time.unscaledDeltaTime;
            m_destructionOrbitYaw += 24f * unscaledDt;

            Quaternion cineOrbitRot = Quaternion.Euler(m_destructionOrbitPitch, m_destructionOrbitYaw, 0f);
            Vector3 desiredCamPos = m_destructionFocusPos + (cineOrbitRot * Vector3.forward) * m_destructionOrbitDist;
            Quaternion desiredCamRot = Quaternion.LookRotation((m_destructionFocusPos - desiredCamPos).normalized, Vector3.up);

            float smoothFactor = 1f - Mathf.Exp(-6.5f * unscaledDt);
            transform.position = Vector3.Lerp(transform.position, desiredCamPos, smoothFactor);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredCamRot, smoothFactor);

            if (m_cam != null)
            {
                m_cam.fieldOfView = Mathf.Lerp(m_cam.fieldOfView, m_baseFOV + 6f, smoothFactor);
            }

            ApplyExplosionShake(0.42f, 2.4f, unscaledDt);
        }

        private void ApplyExplosionShake(float amplitude, float decayRate, float unscaledDt)
        {
            if (m_explosionShakeIntensity <= 0.005f) return;

            transform.position += Random.insideUnitSphere * (m_explosionShakeIntensity * amplitude);
            m_explosionShakeIntensity = Mathf.MoveTowards(m_explosionShakeIntensity, 0f, decayRate * unscaledDt);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static void HandleCursorToggle()
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor(true);
            }
        }
    }
}
