using System.Collections;
using System.Collections.Generic;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Spaceship;
using SpaceDorr.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace SpaceDorr.Player
{
    // Supports both AAA First-Person Station Movement (default) and legacy Third-Person Jammo Movement.
    [RequireComponent(typeof(CharacterController))]
    public class MovementInput : MonoBehaviour
    {
        [Header("AAA First-Person Mode (Station Interior)")]
        [Tooltip("Enable AAA First-Person movement & hide character mesh inside the station.")]
        [FormerlySerializedAs("useFirstPersonMode")]
        [SerializeField] private bool m_useFirstPersonMode = true;
        [Tooltip("Hide Jammo body renderers while in First-Person mode so nothing clips the camera.")]
        [FormerlySerializedAs("hideCharacterMeshesInFPS")]
        [SerializeField] private bool m_hideCharacterMeshesInFPS = true;
        [Tooltip("Comfortable station walk speed (m/s).")]
        [FormerlySerializedAs("fpsWalkSpeed")]
        [SerializeField] private float m_fpsWalkSpeed = 4.2f;
        [Tooltip("Responsive station sprint speed (m/s).")]
        [FormerlySerializedAs("fpsSprintSpeed")]
        [SerializeField] private float m_fpsSprintSpeed = 7.2f;
        [Tooltip("Ground acceleration responsiveness (higher = snappier start).")]
        [FormerlySerializedAs("fpsGroundAcceleration")]
        [SerializeField] private float m_fpsGroundAcceleration = 14f;
        [Tooltip("Ground deceleration responsiveness (higher = crisper stop).")]
        [FormerlySerializedAs("fpsGroundDeceleration")]
        [SerializeField] private float m_fpsGroundDeceleration = 16f;
        [Tooltip("Air control multiplier while jumping or falling.")]
        [Range(0.1f, 1f)]
        [FormerlySerializedAs("fpsAirControlFactor")]
        [SerializeField] private float m_fpsAirControlFactor = 0.45f;
        [Tooltip("Exact kinematic jump apex height (meters).")]
        [FormerlySerializedAs("fpsJumpHeight")]
        [SerializeField] private float m_fpsJumpHeight = 1.25f;
        [Tooltip("Gravity acceleration for First-Person mode (m/s^2).")]
        [FormerlySerializedAs("fpsGravity")]
        [SerializeField] private float m_fpsGravity = -22f;
        [Tooltip("Grace time after leaving a ledge where Jump still succeeds (seconds).")]
        [FormerlySerializedAs("fpsCoyoteTime")]
        [SerializeField] private float m_fpsCoyoteTime = 0.13f;
        [Tooltip("Buffer window if Jump is pressed just before touching the floor (seconds).")]
        [FormerlySerializedAs("fpsJumpBufferTime")]
        [SerializeField] private float m_fpsJumpBufferTime = 0.13f;

        [Header("Legacy Third-Person Settings (Fallback)")]
        [FormerlySerializedAs("Velocity")]
        [SerializeField] private float m_velocity = 6f;
        [Space]
        [FormerlySerializedAs("InputX")]
        [SerializeField] private float m_inputX;
        [FormerlySerializedAs("InputZ")]
        [SerializeField] private float m_inputZ;
        [FormerlySerializedAs("desiredMoveDirection")]
        [SerializeField] private Vector3 m_desiredMoveDirection;
        [FormerlySerializedAs("blockRotationPlayer")]
        [SerializeField] private bool m_blockRotationPlayer;
        [FormerlySerializedAs("desiredRotationSpeed")]
        [SerializeField] private float m_desiredRotationSpeed = 0.1f;
        [FormerlySerializedAs("anim")]
        [SerializeField] private Animator m_anim;
        [FormerlySerializedAs("Speed")]
        [SerializeField] private float m_speed;
        [FormerlySerializedAs("allowPlayerRotation")]
        [SerializeField] private float m_allowPlayerRotation = 0.1f;
        [FormerlySerializedAs("cam")]
        [SerializeField] private Camera m_cam;
        [FormerlySerializedAs("controller")]
        [SerializeField] private CharacterController m_controller;
        [FormerlySerializedAs("isGrounded")]
        [SerializeField] private bool m_isGrounded;

        [Header("Animation Smoothing")]
        [Range(0, 1f)]
        [FormerlySerializedAs("HorizontalAnimSmoothTime")]
        [SerializeField] private float m_horizontalAnimSmoothTime = 0.2f;
        [Range(0, 1f)]
        [FormerlySerializedAs("VerticalAnimTime")]
        [SerializeField] private float m_verticalAnimTime = 0.2f;
        [Range(0, 1f)]
        [FormerlySerializedAs("StartAnimTime")]
        [SerializeField] private float m_startAnimTime = 0.3f;
        [Range(0, 1f)]
        [FormerlySerializedAs("StopAnimTime")]
        [SerializeField] private float m_stopAnimTime = 0.15f;

        [FormerlySerializedAs("verticalVel")]
        [SerializeField] private float m_verticalVel;

        public bool useFirstPersonMode { get => m_useFirstPersonMode; set => m_useFirstPersonMode = value; }
        public bool hideCharacterMeshesInFPS { get => m_hideCharacterMeshesInFPS; set => m_hideCharacterMeshesInFPS = value; }
        public float fpsWalkSpeed { get => m_fpsWalkSpeed; set => m_fpsWalkSpeed = value; }
        public float fpsSprintSpeed { get => m_fpsSprintSpeed; set => m_fpsSprintSpeed = value; }
        public float fpsGroundAcceleration { get => m_fpsGroundAcceleration; set => m_fpsGroundAcceleration = value; }
        public float fpsGroundDeceleration { get => m_fpsGroundDeceleration; set => m_fpsGroundDeceleration = value; }
        public float fpsAirControlFactor { get => m_fpsAirControlFactor; set => m_fpsAirControlFactor = value; }
        public float fpsJumpHeight { get => m_fpsJumpHeight; set => m_fpsJumpHeight = value; }
        public float fpsGravity { get => m_fpsGravity; set => m_fpsGravity = value; }
        public float fpsCoyoteTime { get => m_fpsCoyoteTime; set => m_fpsCoyoteTime = value; }
        public float fpsJumpBufferTime { get => m_fpsJumpBufferTime; set => m_fpsJumpBufferTime = value; }
        public float Velocity { get => m_velocity; set => m_velocity = value; }
        public float InputX { get => m_inputX; set => m_inputX = value; }
        public float InputZ { get => m_inputZ; set => m_inputZ = value; }
        public Vector3 desiredMoveDirection { get => m_desiredMoveDirection; set => m_desiredMoveDirection = value; }
        public bool blockRotationPlayer { get => m_blockRotationPlayer; set => m_blockRotationPlayer = value; }
        public float desiredRotationSpeed { get => m_desiredRotationSpeed; set => m_desiredRotationSpeed = value; }
        public Animator anim { get => m_anim; set => m_anim = value; }
        public float Speed { get => m_speed; set => m_speed = value; }
        public float allowPlayerRotation { get => m_allowPlayerRotation; set => m_allowPlayerRotation = value; }
        public Camera cam { get => m_cam; set => m_cam = value; }
        public CharacterController controller { get => m_controller; set => m_controller = value; }
        public bool isGrounded { get => m_isGrounded; set => m_isGrounded = value; }
        public float HorizontalAnimSmoothTime { get => m_horizontalAnimSmoothTime; set => m_horizontalAnimSmoothTime = value; }
        public float VerticalAnimTime { get => m_verticalAnimTime; set => m_verticalAnimTime = value; }
        public float StartAnimTime { get => m_startAnimTime; set => m_startAnimTime = value; }
        public float StopAnimTime { get => m_stopAnimTime; set => m_stopAnimTime = value; }
        public float verticalVel { get => m_verticalVel; set => m_verticalVel = value; }

        private Vector3 moveVector;
        private Vector3 horizontalMove;
        private float currentMoveSpeedMultiplier = 0.5f;
        private float rotationVelocity;
        private ThirdPersonCamera thirdPersonCamera;

        // AAA FPS runtime kinematics
        private Vector3 fpsPlanarVelocity;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private bool wasGrounded;
        private float lastAirVelocity;
        private Renderer[] cachedCharacterRenderers;

        // Read-only telemetry consumed by ThirdPersonCamera for procedural head-bob, strafe tilt & FOV
        public float PlanarSpeed { get; private set; }
        public float NormalizedPlanarSpeed => Mathf.Clamp01(PlanarSpeed / Mathf.Max(0.1f, fpsSprintSpeed));
        public float NormalizedStrafe { get; private set; }
        public bool IsSprintingFPS { get; private set; }

        public bool ShouldHideCharacterVisuals()
        {
            return useFirstPersonMode && hideCharacterMeshesInFPS;
        }

        public void SetFirstPersonYaw(float yawDegrees)
        {
            if (!useFirstPersonMode) return;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }

        /// <summary>
        /// Switches the station character controller cleanly between First-Person (default) and Third-Person.
        /// </summary>
        public void SetFirstPersonMode(bool fpsActive)
        {
            useFirstPersonMode = fpsActive;
            fpsPlanarVelocity = Vector3.zero;
            horizontalMove = Vector3.zero;
            ApplyFirstPersonVisualVisibility();
        }

        private void Start()
        {
            anim = GetComponent<Animator>();
            if (anim != null) anim.applyRootMotion = false;
            cam = Camera.main;
            controller = GetComponent<CharacterController>();

            if (controller != null)
            {
                // Smooth stair climbing across the 3-floor station interior
                if (controller.stepOffset < 0.42f) controller.stepOffset = 0.42f;
                if (controller.slopeLimit < 48f) controller.slopeLimit = 48f;
            }

            ApplyFirstPersonVisualVisibility();
            SetupCamera();
        }

        private void OnEnable()
        {
            ApplyFirstPersonVisualVisibility();
        }

        public void ApplyFirstPersonVisualVisibility()
        {
            if (cachedCharacterRenderers == null || cachedCharacterRenderers.Length == 0)
            {
                cachedCharacterRenderers = GetComponentsInChildren<Renderer>(true);
            }

            bool hide = ShouldHideCharacterVisuals();
            for (int i = 0; i < cachedCharacterRenderers.Length; i++)
            {
                if (cachedCharacterRenderers[i] != null)
                {
                    cachedCharacterRenderers[i].enabled = !hide;
                }
            }
        }

        private void SetupCamera()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            thirdPersonCamera = cam.GetComponent<ThirdPersonCamera>();
            if (thirdPersonCamera == null)
            {
                thirdPersonCamera = cam.gameObject.AddComponent<ThirdPersonCamera>();
            }
            thirdPersonCamera.target = transform;
            thirdPersonCamera.enableFirstPersonCharacter = useFirstPersonMode;
            thirdPersonCamera.DisableConflictingCinemachine();

            // Automatically attach/link SpaceshipController on player ship
            GameObject shipObj = GameObject.Find("StarSparrow21");
            if (shipObj == null)
            {
                Transform[] allTransforms = FindObjectsByType<Transform>();
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    if (allTransforms[i] != null && allTransforms[i].parent == null &&
                        (allTransforms[i].name.StartsWith("StarSparrow21") || allTransforms[i].name.StartsWith("SpaceshipPlayer")))
                    {
                        shipObj = allTransforms[i].gameObject;
                        break;
                    }
                }
            }

            if (shipObj != null)
            {
                SpaceshipController shipCtrl = shipObj.GetComponent<SpaceshipController>();
                if (shipCtrl == null)
                {
                    shipCtrl = shipObj.AddComponent<SpaceshipController>();
                }
                shipCtrl.characterPlayer = this;
                shipCtrl.thirdPersonCamera = thirdPersonCamera;
                shipCtrl.EnsureShipLightingRig();
                shipCtrl.EnsureBottomHealthBarsUI();
            }

            SpaceshipNPC.EnsureAllAllyNPCsSetup();
            GameManager.EnsureGameManagerInScene();
        }

        private float GetHorizontalInput()
        {
            float val = 0f;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed) val -= 1f;
                if (Keyboard.current.dKey.isPressed) val += 1f;

                // Keep arrow keys for legacy third-person only; Right Arrow is dedicated to [->] SKIP WAVE in FPS mode
                if (!useFirstPersonMode)
                {
                    if (Keyboard.current.leftArrowKey.isPressed) val -= 1f;
                    if (Keyboard.current.rightArrowKey.isPressed) val += 1f;
                }
            }
            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                if (stick.magnitude > 0.10f)
                {
                    val += stick.x;
                }
            }
            return Mathf.Clamp(val, -1f, 1f);
        }

        private float GetVerticalInput()
        {
            float val = 0f;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.sKey.isPressed) val -= 1f;
                if (Keyboard.current.wKey.isPressed) val += 1f;

                if (!useFirstPersonMode)
                {
                    if (Keyboard.current.downArrowKey.isPressed) val -= 1f;
                    if (Keyboard.current.upArrowKey.isPressed) val += 1f;
                }
            }
            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                if (stick.magnitude > 0.10f)
                {
                    val += stick.y;
                }
            }
            return Mathf.Clamp(val, -1f, 1f);
        }

        private void Update()
        {
            bool terminalBusy = ManagementConsoleUI.IsAnyOpen
                || (ThirdPersonCamera.ActiveInstance != null && ThirdPersonCamera.ActiveInstance.IsTerminalFocusActive);
            if (terminalBusy || (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsUpgradeMenuOpen)))
            {
                fpsPlanarVelocity = Vector3.zero;
                PlanarSpeed = 0f;
                NormalizedStrafe = 0f;
                IsSprintingFPS = false;
                Speed = 0f;
                if (anim != null) anim.SetFloat("Blend", 0f, StopAnimTime, Time.unscaledDeltaTime);
                return;
            }

            if (useFirstPersonMode)
            {
                UpdateFirstPersonMovement(Time.deltaTime);
            }
            else
            {
                UpdateLegacyThirdPersonMovement(Time.deltaTime);
            }
        }

        /// <summary>
        /// AAA First-Person Character Controller:
        /// - Smooth exponential ground acceleration & deceleration
        /// - Walk / Forward Sprint differentiation
        /// - Coyote Time & Jump Buffering for ultra-responsive jumping
        /// - Exact kinematic jump velocity & crisp stair ground-snapping
        /// - Single CharacterController.Move() per frame (zero micro-jitter)
        /// </summary>
        private void UpdateFirstPersonMovement(float dt)
        {
            if (dt <= 0f || controller == null) return;

            // Keep character body yaw locked to the FPS camera yaw
            if (thirdPersonCamera != null)
            {
                transform.rotation = Quaternion.Euler(0f, thirdPersonCamera.CurrentYaw, 0f);
            }
            else if (cam != null)
            {
                transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
            }

            InputX = GetHorizontalInput();
            InputZ = GetVerticalInput();
            Vector2 clampedInput = Vector2.ClampMagnitude(new Vector2(InputX, InputZ), 1f);

            bool wantsSprint = IsSprinting() && clampedInput.y > 0.20f;
            IsSprintingFPS = wantsSprint;

            Vector3 wishDir = transform.forward * clampedInput.y + transform.right * clampedInput.x;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            float targetMoveSpeed = wantsSprint ? fpsSprintSpeed : fpsWalkSpeed;
            Vector3 targetPlanarVel = wishDir * targetMoveSpeed;

            isGrounded = controller.isGrounded;

            // Detect landing moment after airborne fall/jump
            if (isGrounded && !wasGrounded)
            {
                if (thirdPersonCamera != null && lastAirVelocity < -3.2f)
                {
                    float impactNorm = Mathf.InverseLerp(3.2f, 15.0f, Mathf.Abs(lastAirVelocity));
                    thirdPersonCamera.TriggerLandingImpact(0.45f + impactNorm * 1.45f);
                }
            }

            if (!isGrounded)
            {
                lastAirVelocity = verticalVel;
            }

            // Coyote Time & Jump Buffering
            if (isGrounded)
            {
                coyoteTimer = fpsCoyoteTime;
            }
            else
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
            }

            bool jumpPressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                               (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (jumpPressed)
            {
                jumpBufferTimer = fpsJumpBufferTime;
            }
            else
            {
                jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
            }

            // Smooth frame-rate-independent planar acceleration / deceleration
            bool hasInput = clampedInput.sqrMagnitude > 0.002f;
            float accelRate;
            if (isGrounded)
            {
                accelRate = hasInput ? fpsGroundAcceleration : fpsGroundDeceleration;
            }
            else
            {
                accelRate = hasInput ? (fpsGroundAcceleration * fpsAirControlFactor) : 2.2f;
            }

            float blend = 1f - Mathf.Exp(-accelRate * dt);
            fpsPlanarVelocity = Vector3.Lerp(fpsPlanarVelocity, targetPlanarVel, blend);

            if (!hasInput && fpsPlanarVelocity.sqrMagnitude < 0.0004f)
            {
                fpsPlanarVelocity = Vector3.zero;
            }

            // Vertical kinematics
            if (isGrounded && verticalVel < 0f)
            {
                // Constant subtle downward stick keeps CharacterController.isGrounded stable on station stairs
                verticalVel = -2.5f;
            }

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                verticalVel = Mathf.Sqrt(2f * Mathf.Abs(fpsGravity) * Mathf.Max(0.2f, fpsJumpHeight));
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                isGrounded = false;
            }
            else if (!isGrounded)
            {
                float gravityMult = (verticalVel < 0f) ? 1.18f : 1.0f;
                verticalVel = Mathf.Max(-32f, verticalVel + fpsGravity * gravityMult * dt);
            }

            // Single CharacterController.Move call per frame for buttery smooth collision & stairs
            Vector3 totalVelocity = fpsPlanarVelocity + Vector3.up * verticalVel;
            CollisionFlags flags = controller.Move(totalVelocity * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVel > 0f)
            {
                verticalVel = 0f;
            }

            // Update public telemetry for AAA Camera effects
            PlanarSpeed = new Vector2(fpsPlanarVelocity.x, fpsPlanarVelocity.z).magnitude;
            NormalizedStrafe = Mathf.Clamp(clampedInput.x, -1f, 1f);
            Speed = Mathf.Clamp01(PlanarSpeed / Mathf.Max(0.1f, fpsSprintSpeed));
            desiredMoveDirection = wishDir;

            if (anim != null)
            {
                anim.SetFloat("Blend", Speed, StartAnimTime, dt);
            }

            wasGrounded = isGrounded;
        }

        private void UpdateLegacyThirdPersonMovement(float dt)
        {
            horizontalMove = Vector3.zero;
            InputMagnitude();

            isGrounded = controller.isGrounded;

            if (isGrounded && !wasGrounded)
            {
                if (thirdPersonCamera != null && lastAirVelocity < -3f)
                {
                    thirdPersonCamera.TriggerLandingImpact(Mathf.Abs(lastAirVelocity) * 0.08f);
                }

                if (lastAirVelocity < -10f && anim != null)
                {
                    anim.SetTrigger("landing");
                }
            }

            if (!isGrounded)
            {
                lastAirVelocity = verticalVel;
            }

            if (isGrounded)
            {
                if (verticalVel < 0) verticalVel = -2f;

                bool jumpPressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                                   (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

                if (jumpPressed)
                {
                    verticalVel = 25f;
                    if (anim != null) anim.SetTrigger("jump");
                }

                // Victory emote 1 on Gamepad X (V key is dedicated to 1st/3rd Person perspective toggle)
                bool victory1Pressed = (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
                if (victory1Pressed && anim != null)
                {
                    anim.SetTrigger("victory1");
                }

                bool victory2Pressed = (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame) ||
                                       (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
                if (victory2Pressed && anim != null)
                {
                    anim.SetTrigger("victory2");
                }
            }
            else
            {
                verticalVel -= 65f * dt;
            }

            moveVector = horizontalMove + new Vector3(0, verticalVel * 0.2f, 0);
            controller.Move(moveVector * dt);

            PlanarSpeed = new Vector2(horizontalMove.x, horizontalMove.z).magnitude;
            NormalizedStrafe = InputX;
            IsSprintingFPS = IsSprintingActive();
            wasGrounded = isGrounded;
        }

        private void PlayerMoveAndRotation()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            var forward = cam.transform.forward;
            var right = cam.transform.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            Vector2 clampedInput = Vector2.ClampMagnitude(new Vector2(InputX, InputZ), 1f);
            desiredMoveDirection = forward * clampedInput.y + right * clampedInput.x;

            if (blockRotationPlayer == false && desiredMoveDirection.sqrMagnitude > 0.001f)
            {
                float targetAngle = Mathf.Atan2(desiredMoveDirection.x, desiredMoveDirection.z) * Mathf.Rad2Deg;
                float smoothTime = Mathf.Clamp(0.015f / Mathf.Max(0.01f, desiredRotationSpeed), 0.04f, 0.25f);
                float smoothedAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref rotationVelocity, smoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothedAngle, 0f);

                float targetMultiplier = IsSprinting() ? 1.0f : 0.55f;
                currentMoveSpeedMultiplier = Mathf.Lerp(currentMoveSpeedMultiplier, targetMultiplier, 1f - Mathf.Exp(-10f * Time.deltaTime));

                horizontalMove = desiredMoveDirection * (Velocity * currentMoveSpeedMultiplier);
            }
        }

        public void LookAt(Vector3 pos)
        {
            float rotFactor = 1f - Mathf.Exp(-12f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(pos), rotFactor);
        }

        public void RotateToCamera(Transform t)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            var forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f)
            {
                desiredMoveDirection = forward.normalized;
                float rotFactor = 1f - Mathf.Exp(-12f * Time.deltaTime);
                t.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(desiredMoveDirection), rotFactor);
            }
        }

        private bool IsSprinting()
        {
            if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed) return true;
            if (Gamepad.current != null && (Gamepad.current.leftStickButton.isPressed || Gamepad.current.rightTrigger.isPressed)) return true;
            return false;
        }

        public bool IsSprintingActive()
        {
            if (useFirstPersonMode) return IsSprintingFPS;
            return IsSprinting() && Speed > 0.55f;
        }

        private void InputMagnitude()
        {
            InputX = GetHorizontalInput();
            InputZ = GetVerticalInput();

            Vector2 clampedInput = Vector2.ClampMagnitude(new Vector2(InputX, InputZ), 1f);
            Speed = clampedInput.magnitude;

            if (!IsSprinting())
            {
                Speed = Mathf.Clamp(Speed, 0f, 0.5f);
            }

            if (Speed > allowPlayerRotation)
            {
                if (anim != null) anim.SetFloat("Blend", Speed, StartAnimTime, Time.deltaTime);
                PlayerMoveAndRotation();
            }
            else if (Speed < allowPlayerRotation)
            {
                if (anim != null) anim.SetFloat("Blend", 0f, StopAnimTime, Time.deltaTime);
            }
        }
    }
}
