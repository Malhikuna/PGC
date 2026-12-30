using UnityEngine;
using UnityEngine.InputSystem;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Player
{
    /// <summary>
    /// Bagian kamera kejar pesawat selaras gravitasi asteroid (bebas gimbal lock)
    /// serta fallback kamera orbit Third-Person untuk <see cref="ThirdPersonCamera"/>.
    /// </summary>
    public partial class ThirdPersonCamera
    {
        private void ReadLookInputSpaceship()
        {
            float dt = Time.deltaTime;
            float unscaledDt = Time.unscaledDeltaTime;

            if (m_activeSpaceship != null && m_activeSpaceship.enableAsteroidGravity)
            {
                m_shipGravityAlignment = AsteroidGravityField.ComputeGravityAlignment(
                    m_shipGravityAlignment,
                    m_activeSpaceship.transform.position,
                    160f * Mathf.Max(0.0001f, dt)
                );
            }
            else
            {
                m_shipGravityAlignment = Quaternion.Slerp(m_shipGravityAlignment, Quaternion.identity, 1f - Mathf.Exp(-6f * dt));
            }

            float lookX = 0f;
            float lookY = 0f;
            bool hasManualInput = false;

            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                if (mouseDelta.sqrMagnitude > 0.001f && mouseDelta.sqrMagnitude < 40000f)
                {
                    lookX += mouseDelta.x * m_mouseSensitivity;
                    lookY += mouseDelta.y * m_mouseSensitivity;
                    hasManualInput = true;
                }
            }

            if (Gamepad.current != null)
            {
                Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
                float magnitude = rightStick.magnitude;

                if (magnitude > m_stickDeadzone)
                {
                    float normalizedMag = Mathf.Clamp01((magnitude - m_stickDeadzone) / (1f - m_stickDeadzone));
                    float curvedMag = Mathf.Pow(normalizedMag, m_stickResponseCurve);
                    Vector2 curvedStick = rightStick.normalized * curvedMag;

                    lookX += curvedStick.x * m_controllerYawSpeed * unscaledDt;
                    lookY += curvedStick.y * m_controllerPitchSpeed * unscaledDt;
                    hasManualInput = true;
                }
            }

            float yDirection = m_invertY ? 1f : -1f;
            m_targetShipLocalYaw += lookX;
            m_targetShipLocalPitch = Mathf.Clamp(m_targetShipLocalPitch + lookY * yDirection, -72f, 72f);

            if (hasManualInput)
            {
                m_lastManualLookTime = Time.unscaledTime;
            }
            else if (Time.unscaledTime - m_lastManualLookTime > 0.65f)
            {
                // Nyatakan arah depan pesawat di frame tangen lokal asteroid agar orbit 360 derajat tidak gimbal-lock
                Vector3 localShipForward = Quaternion.Inverse(m_shipGravityAlignment) * m_activeSpaceship.transform.forward;
                float shipLocalYaw = Mathf.Atan2(localShipForward.x, localShipForward.z) * Mathf.Rad2Deg;
                float shipLocalPitch = -Mathf.Asin(Mathf.Clamp(localShipForward.y, -0.95f, 0.95f)) * Mathf.Rad2Deg + 8f;

                float chaseFactor = 1f - Mathf.Exp(-m_shipAutoChaseSpeed * dt);
                m_targetShipLocalYaw = Mathf.LerpAngle(m_targetShipLocalYaw, shipLocalYaw, chaseFactor);
                m_targetShipLocalPitch = Mathf.Lerp(m_targetShipLocalPitch, Mathf.Clamp(shipLocalPitch, -65f, 65f), chaseFactor);
            }

            float smoothFactor = 1f - Mathf.Exp(-14f * dt);
            m_currentShipLocalYaw = Mathf.LerpAngle(m_currentShipLocalYaw, m_targetShipLocalYaw, smoothFactor);
            m_currentShipLocalPitch = Mathf.Lerp(m_currentShipLocalPitch, m_targetShipLocalPitch, smoothFactor);
        }

        private void UpdateSpaceshipCameraTransform()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Transform shipTransform = m_activeSpaceship.transform;
            Vector3 localUp = m_activeSpaceship.enableAsteroidGravity
                ? AsteroidGravityField.GetUpAxis(shipTransform.position)
                : shipTransform.up;

            Vector3 rawShipPivot = shipTransform.position + localUp * m_shipPivotHeight;
            m_smoothedPivotPos = Vector3.SmoothDamp(m_smoothedPivotPos, rawShipPivot, ref m_shipPivotVelocity, 0.035f, Mathf.Infinity, dt);

            float targetLateral = -m_activeSpaceship.CurrentSteerInput.x * m_shipLateralGForceOffset;
            m_currentShipLateralOffset = Mathf.Lerp(m_currentShipLateralOffset, targetLateral, 1f - Mathf.Exp(-5.5f * dt));

            float targetCamRoll = m_activeSpaceship.CurrentBankAngle * 0.22f;
            m_currentShipCameraRoll = Mathf.Lerp(m_currentShipCameraRoll, targetCamRoll, 1f - Mathf.Exp(-6f * dt));

            Quaternion localOrbit = Quaternion.Euler(m_currentShipLocalPitch, m_currentShipLocalYaw, m_currentShipCameraRoll);
            Quaternion orbitRot = (m_shipGravityAlignment * localOrbit).normalized;

            bool isOverdrive = m_activeSpaceship.IsOverdriveActive;
            float desiredShipDist = m_shipDefaultDistance
                + (m_activeSpaceship.CurrentThrottleInput * m_shipBoostDistanceAdd)
                + (isOverdrive ? 3.0f : 0f)
                + (m_activeSpaceship.CurrentBrakeInput * m_shipBrakeDistanceOffset);

            Vector3 pivotWithGForce = m_smoothedPivotPos + (orbitRot * Vector3.right) * m_currentShipLateralOffset;
            Vector3 backDir = orbitRot * Vector3.back;

            float safeDist = ResolveCameraCollision(pivotWithGForce, backDir, desiredShipDist);
            m_currentDistance = Mathf.Lerp(m_currentDistance, safeDist, 1f - Mathf.Exp(-8f * dt));

            Vector3 boostShake = Vector3.zero;
            if (isOverdrive)
            {
                const float k_ShakeAmt = 0.14f;
                boostShake = (orbitRot * Vector3.right) * (Mathf.Sin(Time.time * 72f) * k_ShakeAmt)
                           + (orbitRot * Vector3.up) * (Mathf.Cos(Time.time * 83f) * k_ShakeAmt);
            }
            else if (m_activeSpaceship.CurrentThrottleInput > 0.75f && m_activeSpaceship.NormalizedSpeed > 0.6f)
            {
                float shakeAmt = (m_activeSpaceship.CurrentThrottleInput - 0.75f) * 0.08f;
                boostShake = (orbitRot * Vector3.right) * (Mathf.Sin(Time.time * 55f) * shakeAmt)
                           + (orbitRot * Vector3.up) * (Mathf.Cos(Time.time * 63f) * shakeAmt);
            }

            transform.SetPositionAndRotation(pivotWithGForce + backDir * m_currentDistance + boostShake, orbitRot);

            if (m_cam != null)
            {
                float speedBlend = Mathf.Clamp01(m_activeSpaceship.NormalizedSpeed * 0.75f + m_activeSpaceship.CurrentThrottleInput * 0.35f);
                float targetFOV = m_baseFOV + 4f + (m_shipBoostFOVAdd * speedBlend) + (isOverdrive ? 18f : 0f);
                m_cam.fieldOfView = Mathf.Lerp(m_cam.fieldOfView, targetFOV, 1f - Mathf.Exp(-m_fovTransitionSpeed * dt));
            }
        }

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
                    lookX += mouseDelta.x * m_mouseSensitivity;
                    lookY += mouseDelta.y * m_mouseSensitivity;
                    hasManualInput = true;
                }
            }

            if (Gamepad.current != null)
            {
                Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
                float magnitude = rightStick.magnitude;

                if (magnitude > m_stickDeadzone)
                {
                    float normalizedMag = Mathf.Clamp01((magnitude - m_stickDeadzone) / (1f - m_stickDeadzone));
                    float curvedMag = Mathf.Pow(normalizedMag, m_stickResponseCurve);
                    Vector2 curvedStick = rightStick.normalized * curvedMag;

                    lookX += curvedStick.x * m_controllerYawSpeed * Time.unscaledDeltaTime;
                    lookY += curvedStick.y * m_controllerPitchSpeed * Time.unscaledDeltaTime;
                    hasManualInput = true;
                }
            }

            if (hasManualInput)
            {
                m_lastManualLookTime = Time.unscaledTime;
            }
            else if (m_enableGentleOrbitAssist && m_playerMovement != null && Time.unscaledTime - m_lastManualLookTime > m_orbitAssistDelay)
            {
                float horizInput = m_playerMovement.InputX;
                float moveSpeed = m_playerMovement.Speed;
                if (moveSpeed > 0.15f && Mathf.Abs(horizInput) > 0.2f)
                {
                    lookX += horizInput * m_orbitAssistStrength * Mathf.Clamp01(moveSpeed) * Time.deltaTime;
                }
            }

            float yDirection = m_invertY ? 1f : -1f;
            m_lastLookDeltaX = lookX;
            m_lastLookDeltaY = lookY * yDirection;
            m_targetYaw += lookX;
            m_targetPitch = Mathf.Clamp(m_targetPitch + lookY * yDirection, m_minPitch, m_maxPitch);

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                m_currentYaw = Mathf.SmoothDamp(m_currentYaw, m_targetYaw, ref m_yawVelocity, m_rotationSmoothTime, Mathf.Infinity, dt);
                m_currentPitch = Mathf.SmoothDamp(m_currentPitch, m_targetPitch, ref m_pitchVelocity, m_rotationSmoothTime, Mathf.Infinity, dt);
            }
        }

        private Vector3 GetTargetPivotPosition()
        {
            return m_target.position + Vector3.up * (m_pivotHeight + m_lookAtHeightOffset);
        }

        private void UpdatePivotFollow()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 rawPivot = GetTargetPivotPosition();

            Vector2 currentXZ = new Vector2(m_smoothedPivotPos.x, m_smoothedPivotPos.z);
            Vector2 targetXZ = new Vector2(rawPivot.x, rawPivot.z);
            currentXZ = Vector2.SmoothDamp(currentXZ, targetXZ, ref m_horizontalPosVelocity, m_horizontalFollowSmoothTime, Mathf.Infinity, dt);

            bool grounded = m_playerMovement == null || m_playerMovement.isGrounded;
            float verticalSmoothTime = grounded ? m_verticalFollowSmoothTimeGround : m_verticalFollowSmoothTimeAir;
            float currentY = Mathf.SmoothDamp(m_smoothedPivotPos.y, rawPivot.y, ref m_verticalPosVelocity, verticalSmoothTime, Mathf.Infinity, dt);

            m_landingDipOffset += m_landingDipVelocity * dt;
            m_landingDipVelocity = Mathf.Lerp(m_landingDipVelocity, -m_landingDipOffset * 28f, dt * 12f);
            m_landingDipOffset = Mathf.Clamp(m_landingDipOffset, -0.28f, 0.1f);

            m_smoothedPivotPos = new Vector3(currentXZ.x, currentY + m_landingDipOffset, currentXZ.y);
        }

        private void UpdateCameraTransform()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Quaternion orbitRotation = Quaternion.Euler(m_currentPitch, m_currentYaw, 0f);

            bool isSprinting = m_playerMovement != null && m_playerMovement.IsSprintingActive();
            m_currentSprintBlend = Mathf.Lerp(m_currentSprintBlend, isSprinting ? 1f : 0f, dt * m_fovTransitionSpeed);

            float desiredDistance = CalculateOrbitDistanceForPitch(m_currentPitch) + (m_sprintDistanceBoost * m_currentSprintBlend);

            Vector3 rightDir = orbitRotation * Vector3.right;
            Vector3 shoulderPivot = m_smoothedPivotPos + rightDir * m_shoulderOffset;

            if (Mathf.Abs(m_shoulderOffset) > 0.01f)
            {
                Vector3 toShoulder = shoulderPivot - m_smoothedPivotPos;
                float shoulderDist = toShoulder.magnitude;
                if (Physics.SphereCast(m_smoothedPivotPos, m_collisionRadius * 0.75f, toShoulder.normalized, out RaycastHit sideHit, shoulderDist, m_collisionLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!IsTargetCollider(sideHit.collider))
                    {
                        shoulderPivot = m_smoothedPivotPos + toShoulder.normalized * Mathf.Max(0f, sideHit.distance - 0.05f);
                    }
                }
            }

            Vector3 backDir = orbitRotation * Vector3.back;
            float targetSafeDistance = ResolveCameraCollision(shoulderPivot, backDir, desiredDistance);

            float distLerpSpeed = targetSafeDistance < m_currentDistance ? m_collisionPullInSpeed : m_collisionPushOutSpeed;
            m_currentDistance = Mathf.Lerp(m_currentDistance, targetSafeDistance, 1f - Mathf.Exp(-distLerpSpeed * dt));

            Vector3 bobOffset = Vector3.zero;
            if (m_playerMovement != null && m_playerMovement.isGrounded && m_playerMovement.Speed > 0.1f)
            {
                float bobFreq = Mathf.Lerp(7.5f, 12.5f, m_currentSprintBlend);
                m_bobTimer += dt * bobFreq;
                float bobAmp = m_movementBobAmount * Mathf.Clamp01(m_playerMovement.Speed);
                bobOffset = (orbitRotation * Vector3.up) * (Mathf.Sin(m_bobTimer) * bobAmp) +
                            (orbitRotation * Vector3.right) * (Mathf.Cos(m_bobTimer * 0.5f) * bobAmp * 0.5f);
            }
            else
            {
                m_bobTimer = 0f;
            }

            transform.SetPositionAndRotation(shoulderPivot + backDir * m_currentDistance + bobOffset, orbitRotation);

            if (m_cam != null)
            {
                float targetFOV = m_baseFOV + (m_sprintFOVBoost * m_currentSprintBlend);
                m_cam.fieldOfView = Mathf.Lerp(m_cam.fieldOfView, targetFOV, 1f - Mathf.Exp(-m_fovTransitionSpeed * dt));
            }
        }

        private float CalculateOrbitDistanceForPitch(float pitch)
        {
            if (pitch < 0f)
            {
                float t = Mathf.InverseLerp(0f, m_minPitch, pitch);
                t = t * t * (3f - 2f * t);
                return Mathf.Lerp(m_defaultDistance, m_lookUpDistance, t);
            }

            float tDown = Mathf.InverseLerp(0f, m_maxPitch, pitch);
            tDown = tDown * tDown * (3f - 2f * tDown);
            return Mathf.Lerp(m_defaultDistance, m_lookDownDistance, tDown);
        }

        private float ResolveCameraCollision(Vector3 origin, Vector3 direction, float maxDistance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                m_collisionRadius,
                direction,
                m_hitBuffer,
                maxDistance,
                m_collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            float closestDistance = maxDistance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = m_hitBuffer[i];
                if (hit.collider == null || IsTargetCollider(hit.collider)) continue;

                if (hit.distance > 0.001f && hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                }
            }

            return Mathf.Clamp(closestDistance, m_minCollisionDistance, maxDistance);
        }

        private bool IsTargetCollider(Collider col)
        {
            if (m_target == null || col == null) return false;
            return col.transform == m_target || col.transform.IsChildOf(m_target) || col.transform.root == m_target.root;
        }
    }
}
