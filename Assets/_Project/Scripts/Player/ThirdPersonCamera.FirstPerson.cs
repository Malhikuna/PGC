using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceDorr.Core;
using SpaceDorr.Environment;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Player
{
    /// <summary>
    /// Bagian kamera First-Person stasiun (head-bob, strafe tilt, sprint FOV, toggle perspektif, dan crosshair)
    /// untuk <see cref="ThirdPersonCamera"/>.
    /// </summary>
    public partial class ThirdPersonCamera
    {
        /// <summary>
        /// Mengubah sudut pandang karakter antara First-Person dan Third-Person saat berada di stasiun.
        /// </summary>
        public void ToggleCharacterPerspective()
        {
            if (m_isSpaceshipMode || m_target == null) return;

            m_enableFirstPersonCharacter = !m_enableFirstPersonCharacter;

            if (m_playerMovement != null)
            {
                m_playerMovement.SetFirstPersonMode(m_enableFirstPersonCharacter);
            }

            // Pertahankan arah pandang yaw agar transisi perspektif tidak membuat bingung
            m_targetYaw = m_currentYaw;
            m_yawVelocity = 0f;
            m_pitchVelocity = 0f;
            m_currentBobOffset = Vector2.zero;
            m_currentStrafeRoll = 0f;
            m_landingDipOffset = 0f;
            m_landingDipVelocity = 0f;

            if (m_enableFirstPersonCharacter)
            {
                m_targetPitch = Mathf.Clamp(m_currentPitch, m_fpsMinPitch, m_fpsMaxPitch);
                m_currentPitch = m_targetPitch;
                m_smoothedEyeY = m_target.position.y + m_fpsEyeHeight;
                m_eyeYInitialized = true;

                if (m_playerMovement != null)
                {
                    m_playerMovement.SetFirstPersonYaw(m_currentYaw);
                }

                SetFpsCrosshairVisible(m_showFpsCrosshairDot);
                SetFpsWeaponVisible(m_showFpsWeaponViewmodel);
            }
            else
            {
                m_targetPitch = Mathf.Clamp(m_currentPitch, m_minPitch, m_maxPitch);
                m_currentPitch = m_targetPitch;
                m_smoothedPivotPos = GetTargetPivotPosition();
                m_horizontalPosVelocity = Vector2.zero;
                m_verticalPosVelocity = 0f;
                m_currentDistance = Mathf.Max(m_minCollisionDistance, m_defaultDistance * 0.65f);

                SetFpsCrosshairVisible(false);
                SetFpsWeaponVisible(false);
            }
        }

        private void HandlePerspectiveToggleInput()
        {
            if (m_isSpaceshipMode) return;

            bool togglePressed =
                (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame);

            if (togglePressed)
            {
                ToggleCharacterPerspective();
            }
        }

        private void ReadFirstPersonLookInput()
        {
            float unscaledDt = Time.unscaledDeltaTime;
            float lookX = 0f;
            float lookY = 0f;

            // Mouse.delta sudah berupa perpindahan piksel per-frame sehingga tidak dikali Time.deltaTime
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                if (mouseDelta.sqrMagnitude > 0.0001f && mouseDelta.sqrMagnitude < 40000f)
                {
                    lookX += mouseDelta.x * m_fpsMouseSensitivity;
                    lookY += mouseDelta.y * m_fpsMouseSensitivity;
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
                }
            }

            float yDirection = m_invertY ? 1f : -1f;
            m_lastLookDeltaX = lookX;
            m_lastLookDeltaY = lookY * yDirection;
            m_targetYaw += lookX;
            m_targetPitch = Mathf.Clamp(m_targetPitch + lookY * yDirection, m_fpsMinPitch, m_fpsMaxPitch);

            float smoothFactor = unscaledDt > 0f ? (1f - Mathf.Exp(-m_fpsLookSmoothing * unscaledDt)) : 1f;
            m_currentYaw = Mathf.Lerp(m_currentYaw, m_targetYaw, smoothFactor);
            m_currentPitch = Mathf.Lerp(m_currentPitch, m_targetPitch, smoothFactor);

            if (m_playerMovement != null)
            {
                m_playerMovement.SetFirstPersonYaw(m_currentYaw);
            }
        }

        private void UpdateFirstPersonCameraTransform()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float rawEyeY = m_target.position.y + m_fpsEyeHeight;
            if (!m_eyeYInitialized || Mathf.Abs(rawEyeY - m_smoothedEyeY) > 3.5f)
            {
                m_smoothedEyeY = rawEyeY;
                m_eyeYInitialized = true;
            }
            else
            {
                m_smoothedEyeY = Mathf.Lerp(m_smoothedEyeY, rawEyeY, 1f - Mathf.Exp(-24f * dt));
            }

            // Pegas redaman kritis saat mendarat
            float springAccel = -m_landingDipOffset * 140f - m_landingDipVelocity * 18f;
            m_landingDipVelocity += springAccel * dt;
            m_landingDipOffset = Mathf.Clamp(m_landingDipOffset + m_landingDipVelocity * dt, -0.22f, 0.08f);

            // Head-bob sinusoidal tersinkronisasi kecepatan langkah
            Vector2 targetBob = Vector2.zero;
            bool isGrounded = m_playerMovement == null || m_playerMovement.isGrounded;
            float planarSpeed = m_playerMovement != null ? m_playerMovement.PlanarSpeed : 0f;

            if (isGrounded && planarSpeed > 0.25f)
            {
                float speedNorm = Mathf.Clamp01(planarSpeed / Mathf.Max(0.1f, m_playerMovement.fpsSprintSpeed));
                float strideFreq = Mathf.Lerp(m_fpsBobFrequency * 0.85f, m_fpsBobFrequency * 1.38f, speedNorm);
                m_bobTimer += dt * strideFreq * Mathf.PI;

                float ampScale = Mathf.Lerp(0.55f, 1.18f, speedNorm);
                targetBob.y = Mathf.Sin(m_bobTimer * 2f) * m_fpsBobAmplitudeY * ampScale;
                targetBob.x = Mathf.Cos(m_bobTimer) * m_fpsBobAmplitudeX * ampScale;
            }
            else
            {
                m_bobTimer = Mathf.Lerp(m_bobTimer, Mathf.Round(m_bobTimer / Mathf.PI) * Mathf.PI, 1f - Mathf.Exp(-6f * dt));
            }

            m_currentBobOffset = Vector2.Lerp(m_currentBobOffset, targetBob, 1f - Mathf.Exp(-12f * dt));

            float strafeInput = m_playerMovement != null ? m_playerMovement.NormalizedStrafe : 0f;
            m_currentStrafeRoll = Mathf.Lerp(m_currentStrafeRoll, -strafeInput * m_fpsStrafeTiltDegrees, 1f - Mathf.Exp(-m_fpsStrafeTiltSpeed * dt));

            Quaternion baseLookRot = Quaternion.Euler(m_currentPitch, m_currentYaw, 0f);
            Quaternion proceduralOffsetRot = Quaternion.Euler(-m_landingDipOffset * 18f, 0f, m_currentStrafeRoll);
            Vector3 eyeOrigin = new Vector3(m_target.position.x, m_smoothedEyeY + m_landingDipOffset, m_target.position.z);
            Vector3 finalPos = eyeOrigin + (baseLookRot * Vector3.right) * m_currentBobOffset.x + Vector3.up * m_currentBobOffset.y;

            transform.SetPositionAndRotation(finalPos, baseLookRot * proceduralOffsetRot);

            if (m_cam != null)
            {
                bool isSprinting = m_playerMovement != null && m_playerMovement.IsSprintingFPS;
                float targetFov = isSprinting ? m_fpsSprintFOV : m_fpsBaseFOV;
                m_cam.fieldOfView = Mathf.SmoothDamp(m_cam.fieldOfView, targetFov, ref m_fpsFovVelocity, m_fpsFovSmoothTime, Mathf.Infinity, dt);
            }

            UpdateFpsWeaponViewmodel(dt);
            UpdateFpsCrosshairHitmarker(dt);
        }

        /// <summary>Memicu kedipan hitmarker singkat pada titik crosshair FPS saat tembakan mengenai target.</summary>
        public void FlashFpsCrosshairHitmarker()
        {
            m_fpsHitmarkerTimer = 0.11f;
        }

        private void UpdateFpsCrosshairHitmarker(float dt)
        {
            if (m_fpsCrosshairImage == null || m_fpsCrosshairRect == null) return;

            if (m_fpsHitmarkerTimer > 0f)
            {
                m_fpsHitmarkerTimer = Mathf.Max(0f, m_fpsHitmarkerTimer - dt);
                float t = Mathf.Clamp01(m_fpsHitmarkerTimer / 0.11f);
                m_fpsCrosshairImage.color = Color.Lerp(
                    new Color(0.96f, 0.97f, 1.0f, 0.78f),
                    new Color(0.25f, 0.96f, 1.0f, 1.0f),
                    t
                );
                float scale = Mathf.Lerp(1.0f, 1.85f, t);
                m_fpsCrosshairRect.localScale = new Vector3(scale, scale, 1f);
            }
            else if (m_fpsCrosshairRect.localScale.x > 1.001f)
            {
                m_fpsCrosshairImage.color = new Color(0.96f, 0.97f, 1.0f, 0.78f);
                m_fpsCrosshairRect.localScale = Vector3.one;
            }
        }

        private void SetFpsCrosshairVisible(bool visible)
        {
            if (visible && m_fpsCrosshairDotObj == null)
            {
                EnsureFpsCrosshairUI();
            }
            if (m_fpsCrosshairDotObj != null && m_fpsCrosshairDotObj.activeSelf != visible)
            {
                m_fpsCrosshairDotObj.SetActive(visible);
            }
        }

        private void EnsureFpsCrosshairUI()
        {
            if (m_fpsCrosshairDotObj != null) return;

            Transform parentCanvasTransform = null;
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.HudCanvas == null) gm.EnsureHUDElements();
                if (gm.HudCanvas != null) parentCanvasTransform = gm.HudCanvas.transform;
            }

            // Fallback mandiri saat berjalan di Gym / scene standalone tanpa GameManager
            if (parentCanvasTransform == null)
            {
                GameObject fallbackCanvasObj = GameObject.Find("FPS_Crosshair_Canvas");
                if (fallbackCanvasObj == null)
                {
                    fallbackCanvasObj = new GameObject("FPS_Crosshair_Canvas", typeof(Canvas), typeof(CanvasScaler));
                    Canvas canvas = fallbackCanvasObj.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 55;
                    CanvasScaler scaler = fallbackCanvasObj.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                }
                parentCanvasTransform = fallbackCanvasObj.transform;
            }

            Transform existing = parentCanvasTransform.Find("FPS_CenterCrosshairDot");
            if (existing != null)
            {
                m_fpsCrosshairDotObj = existing.gameObject;
                m_fpsCrosshairImage = m_fpsCrosshairDotObj.GetComponent<Image>();
                m_fpsCrosshairRect = m_fpsCrosshairDotObj.GetComponent<RectTransform>();
                return;
            }

            m_fpsCrosshairDotObj = new GameObject("FPS_CenterCrosshairDot", typeof(RectTransform), typeof(Image));
            m_fpsCrosshairDotObj.transform.SetParent(parentCanvasTransform, false);

            m_fpsCrosshairRect = m_fpsCrosshairDotObj.GetComponent<RectTransform>();
            m_fpsCrosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_fpsCrosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_fpsCrosshairRect.pivot = new Vector2(0.5f, 0.5f);
            m_fpsCrosshairRect.anchoredPosition = Vector2.zero;
            m_fpsCrosshairRect.sizeDelta = new Vector2(4f, 4f);

            m_fpsCrosshairImage = m_fpsCrosshairDotObj.GetComponent<Image>();
            m_fpsCrosshairImage.color = new Color(0.96f, 0.97f, 1.0f, 0.78f);
            m_fpsCrosshairImage.raycastTarget = false;

            Outline outline = m_fpsCrosshairDotObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }
}
