using UnityEngine;
using UnityEngine.InputSystem;
using SpaceDorr.Core;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Bagian simulasi penerbangan, deteksi perangkat input, Afterburner Overdrive (NOS),
    /// dan gravitasi sferis asteroid untuk <see cref="SpaceshipController"/>.
    /// </summary>
    public partial class SpaceshipController
    {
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
                    m_isUsingGamepad = true;
                }
            }

            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                m_isUsingGamepad = false;
            }

            if (Mouse.current != null && (
                Mouse.current.leftButton.wasPressedThisFrame ||
                Mouse.current.rightButton.wasPressedThisFrame ||
                Mouse.current.middleButton.wasPressedThisFrame ||
                Mouse.current.delta.ReadValue().sqrMagnitude > 25f))
            {
                m_isUsingGamepad = false;
            }
        }

        private void SimulateActiveFlight(float dt)
        {
            PollFlightInputs(out float throttleInput, out float brakeInput, out Vector2 steerInput);
            CurrentThrottleInput = throttleInput;
            CurrentBrakeInput = brakeInput;
            CurrentSteerInput = steerInput;

            UpdateOverdriveState(dt);

            m_smoothedSteer = Vector2.SmoothDamp(m_smoothedSteer, steerInput, ref m_steerVelocity, m_steeringSmoothTime);

            float targetSpeed;
            if (IsOverdriveActive)
            {
                targetSpeed = m_maxBoostSpeed * m_overdriveSpeedMultiplier;
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, m_forwardAcceleration * 3.8f * dt);
            }
            else if (throttleInput > 0.01f)
            {
                targetSpeed = Mathf.Lerp(m_maxCruiseSpeed, m_maxBoostSpeed, Mathf.InverseLerp(0.5f, 1.0f, throttleInput));
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, m_forwardAcceleration * dt * Mathf.Max(0.5f, throttleInput));
            }
            else if (brakeInput > 0.01f)
            {
                CurrentSpeed = CurrentSpeed > 0.5f
                    ? Mathf.MoveTowards(CurrentSpeed, 0f, m_brakeDeceleration * dt * brakeInput)
                    : Mathf.MoveTowards(CurrentSpeed, -m_maxReverseSpeed, m_forwardAcceleration * 0.5f * dt * brakeInput);
            }
            else
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, m_passiveSpaceDrag * dt);
            }

            float yawDelta = m_smoothedSteer.x * m_yawSpeed * dt;
            float pitchDelta = m_smoothedSteer.y * m_pitchSpeed * dt;
            m_currentRoll = Mathf.SmoothDamp(m_currentRoll, -m_smoothedSteer.x * m_maxBankAngle, ref m_rollVelocity, 1f / m_bankSmoothSpeed);

            Vector3 prevUp = m_enableAsteroidGravity ? AsteroidGravityField.GetUpAxis(transform.position) : Vector3.up;
            m_baseOrientation = (Quaternion.AngleAxis(yawDelta, prevUp) * m_baseOrientation * Quaternion.AngleAxis(pitchDelta, Vector3.right)).normalized;

            if (m_alignToCameraWhenThrusting && m_thirdPersonCamera != null && throttleInput > 0.25f)
            {
                Vector3 camForward = m_thirdPersonCamera.transform.forward;
                Vector3 alignUp = Mathf.Abs(Vector3.Dot(camForward, prevUp)) < 0.96f ? prevUp : (m_baseOrientation * Vector3.up);
                m_baseOrientation = Quaternion.Slerp(m_baseOrientation, Quaternion.LookRotation(camForward, alignUp), Mathf.Clamp01(m_cameraAlignStrength * throttleInput * dt));
            }

            Vector3 moveDirection = (m_baseOrientation * Vector3.forward) * CurrentSpeed;
            if (Mathf.Abs(CurrentSpeed) < m_maxCruiseSpeed * 0.4f)
            {
                moveDirection += (m_baseOrientation * Vector3.right) * (m_smoothedSteer.x * m_lowSpeedStrafeFactor);
            }

            if (m_enableAsteroidGravity && AsteroidGravityField.Instance != null && AsteroidGravityField.Instance.gravityEnabled)
            {
                float strengthMult = m_gravityPullStrength / Mathf.Max(0.1f, AsteroidGravityField.Instance.gravityPullStrength);
                m_radialGravityVelocity += AsteroidGravityField.GetRadialGravityVelocityDelta(transform.position, dt, strengthMult);
                m_radialGravityVelocity *= Mathf.Exp(-3.4f * dt);
                moveDirection += m_radialGravityVelocity;
            }
            else
            {
                m_radialGravityVelocity = Vector3.zero;
            }

            Vector3 nextPos = transform.position + moveDirection * dt;

            if (m_launchImpactGraceTimer > 0f) m_launchImpactGraceTimer = Mathf.Max(0f, m_launchImpactGraceTimer - dt);

            if (m_explodeOnAsteroidImpact && m_launchImpactGraceTimer <= 0f)
            {
                if (AsteroidGravityField.CheckAsteroidImpact(transform.position, nextPos, m_asteroidImpactRadius, out Vector3 impactPoint, out Vector3 impactNormal))
                {
                    transform.position = impactPoint + impactNormal * 0.6f;
                    CurrentSpeed = 0f;
                    CurrentVelocity = Vector3.zero;
                    m_radialGravityVelocity = Vector3.zero;
                    TakeShipDamage(m_shipMaxHealth * 10f);
                    return;
                }
            }

            ApplyOrbitalGravityAlignment(ref nextPos, prevUp, dt);

            transform.SetPositionAndRotation(nextPos, m_baseOrientation * Quaternion.AngleAxis(m_currentRoll, Vector3.forward));
            CurrentBankAngle = m_currentRoll;
            CurrentVelocity = moveDirection;
        }

        private void UpdateOverdriveState(float dt)
        {
            bool overdrivePressed =
                (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame) ||
                (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame);

            if (overdrivePressed && !IsOverdriveActive && m_overdriveCooldownTimer <= 0f)
            {
                if (m_overdriveVfx == null)
                {
                    m_overdriveVfx = GetComponent<SpaceshipOverdriveVFX>();
                if (m_overdriveVfx == null) m_overdriveVfx = gameObject.AddComponent<SpaceshipOverdriveVFX>();
                }
                m_overdriveActiveTimer = m_overdriveDuration;
                m_overdriveCooldownTimer = m_overdriveCooldown;
                m_overdriveVfx.TriggerIgnitionBurst();
                m_overdriveVfx.SetOverdriveActive(true);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayAfterburnerBoost();
                TriggerGamepadRumble(0.85f, 0.45f, 0.35f);
                if (m_thirdPersonCamera != null) m_thirdPersonCamera.TriggerExplosionShake(0.42f);
            }

            if (m_overdriveActiveTimer > 0f)
            {
                m_overdriveActiveTimer = Mathf.Max(0f, m_overdriveActiveTimer - dt);
                CurrentThrottleInput = 1.0f;
                if (m_overdriveActiveTimer <= 0f && m_overdriveVfx != null)
                {
                    m_overdriveVfx.SetOverdriveActive(false);
                }
            }
            else if (m_overdriveCooldownTimer > 0f)
            {
                m_overdriveCooldownTimer = Mathf.Max(0f, m_overdriveCooldownTimer - dt);
            }
        }

        private void ApplyOrbitalGravityAlignment(ref Vector3 nextPos, Vector3 prevUp, float dt)
        {
            if (!m_enableAsteroidGravity || AsteroidGravityField.Instance == null || !AsteroidGravityField.Instance.gravityEnabled) return;

            Vector3 newUp = AsteroidGravityField.GetUpAxis(nextPos);
            if (!m_explodeOnAsteroidImpact)
            {
                nextPos = AsteroidGravityField.EnforceMinAltitude(nextPos, m_minAltitudeAboveAsteroid, out bool hitFloor, out newUp);
                if (hitFloor)
                {
                    float inwardVel = Vector3.Dot(m_radialGravityVelocity, newUp);
                    if (inwardVel < 0f) m_radialGravityVelocity -= newUp * inwardVel;

                    Vector3 shipFwd = m_baseOrientation * Vector3.forward;
                    if (Vector3.Dot(shipFwd, newUp) < 0f)
                    {
                        Vector3 tangentFwd = Vector3.ProjectOnPlane(shipFwd, newUp);
                        if (tangentFwd.sqrMagnitude > 0.001f)
                        {
                            m_baseOrientation = Quaternion.Slerp(m_baseOrientation, Quaternion.LookRotation(tangentFwd.normalized, newUp), 1f - Mathf.Exp(-8f * dt));
                        }
                    }
                }
            }

            float upDot = Mathf.Clamp(Vector3.Dot(prevUp, newUp), -1f, 1f);
            if (upDot < 0.999999f && upDot > -0.999f)
            {
                m_baseOrientation = (Quaternion.FromToRotation(prevUp, newUp) * m_baseOrientation).normalized;
            }

            Vector3 currentFwd = m_baseOrientation * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(currentFwd, newUp)) < 0.96f)
            {
                m_baseOrientation = Quaternion.RotateTowards(m_baseOrientation, Quaternion.LookRotation(currentFwd, newUp), m_gravityAlignSpeed * dt);
            }
        }

        private void SimulateStationaryHover(float dt)
        {
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, m_passiveSpaceDrag * 2f * dt);
            CurrentThrottleInput = 0f;
            CurrentBrakeInput = 0f;
            CurrentSteerInput = Vector2.zero;

            m_currentRoll = Mathf.MoveTowards(m_currentRoll, 0f, m_autoLevelRollSpeed * 8f * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, m_baseOrientation, m_autoLevelRollSpeed * dt);
            CurrentBankAngle = m_currentRoll;

            if (m_idleOriginRecorded)
            {
                transform.position = m_initialIdlePosition + new Vector3(Mathf.Cos(Time.time * 0.8f) * 0.08f, Mathf.Sin(Time.time * 1.2f) * 0.15f, 0f);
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
                steer.y = m_invertFlightPitch ? stick.y : -stick.y;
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

                if (Keyboard.current.qKey.isPressed) steer.y += m_invertFlightPitch ? -1f : 1f;
                if (Keyboard.current.eKey.isPressed) steer.y += m_invertFlightPitch ? 1f : -1f;
            }

            steer.x = Mathf.Clamp(steer.x, -1f, 1f);
            steer.y = Mathf.Clamp(steer.y, -1f, 1f);
        }
    }
}
