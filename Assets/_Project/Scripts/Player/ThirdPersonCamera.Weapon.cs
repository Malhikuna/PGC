using UnityEngine;
using UnityEngine.InputSystem;
using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using SpaceDorr.Building;
using SpaceDorr.Combat;
using SpaceDorr.UI;

namespace SpaceDorr.Player
{
    /// <summary>
    /// Bagian viewmodel dan penembakan senjata 1st-person (Alien Plasma Carbine)
    /// untuk <see cref="ThirdPersonCamera"/>, termasuk sinkronisasi live offset laras di Play Mode.
    /// </summary>
    public partial class ThirdPersonCamera
    {
        private bool m_hasPrefabMuzzlePoint;

        private void SetFpsWeaponVisible(bool visible)
        {
            if (visible && m_fpsWeaponInstance == null)
            {
                EnsureFpsWeaponViewmodel();
            }
            if (m_fpsWeaponHolder != null && m_fpsWeaponHolder.gameObject.activeSelf != visible)
            {
                m_fpsWeaponHolder.gameObject.SetActive(visible);
            }
        }

        private void EnsureFpsWeaponViewmodel()
        {
            if (m_fpsWeaponPrefab == null)
            {
                m_fpsWeaponPrefab = Resources.Load<GameObject>("Weapons/AlienPlasmaCarbine");
            }
#if UNITY_EDITOR
            if (m_fpsWeaponPrefab == null)
            {
                m_fpsWeaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab");
            }
            if (m_fpsWeaponPrefab == null)
            {
                m_fpsWeaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.fbx");
            }
#endif
            if (m_fpsWeaponPrefab == null) return;

            if (m_fpsWeaponHolder == null)
            {
                Transform existing = transform.Find("FPS_WeaponViewmodel");
                if (existing != null)
                {
                    m_fpsWeaponHolder = existing;
                }
                else
                {
                    GameObject holderObj = new GameObject("FPS_WeaponViewmodel");
                    holderObj.transform.SetParent(transform, false);
                    m_fpsWeaponHolder = holderObj.transform;
                }
            }

            if (m_fpsWeaponInstance == null)
            {
                m_fpsWeaponInstance = Instantiate(m_fpsWeaponPrefab, m_fpsWeaponHolder);
                m_fpsWeaponInstance.name = "AlienPlasmaCarbine_Viewmodel";
                m_fpsWeaponInstance.transform.localPosition = Vector3.zero;
                m_fpsWeaponInstance.transform.localRotation = Quaternion.identity;
                m_fpsWeaponInstance.transform.localScale = Vector3.one * m_fpsWeaponScale;

                foreach (Collider col in m_fpsWeaponInstance.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(col);
                }
            }

            if (m_fpsMuzzlePoint == null && m_fpsWeaponInstance != null)
            {
                Transform existingMuzzle = m_fpsWeaponInstance.transform.Find("FPS_MuzzlePoint");
                if (existingMuzzle != null)
                {
                    m_fpsMuzzlePoint = existingMuzzle;
                    m_hasPrefabMuzzlePoint = true;
                }
                else
                {
                    GameObject muzzleObj = new GameObject("FPS_MuzzlePoint");
                    muzzleObj.transform.SetParent(m_fpsWeaponInstance.transform, false);
                    m_fpsMuzzlePoint = muzzleObj.transform;
                    m_fpsMuzzlePoint.localPosition = m_fpsMuzzleLocalOffset;
                    m_fpsMuzzlePoint.localRotation = Quaternion.identity;
                    m_hasPrefabMuzzlePoint = false;
                }
            }

            if (m_fpsMuzzlePoint != null && m_fpsMuzzleFlashVfx == null)
            {
                m_fpsMuzzleFlashVfx = m_fpsMuzzlePoint.GetComponent<AlienMuzzleFlashVFX>();
                if (m_fpsMuzzleFlashVfx == null)
                {
                    m_fpsMuzzleFlashVfx = m_fpsMuzzlePoint.gameObject.AddComponent<AlienMuzzleFlashVFX>();
                }
            }

            if (m_fpsMuzzleLight == null)
            {
                Transform lightParent = m_fpsMuzzlePoint != null ? m_fpsMuzzlePoint : m_fpsWeaponHolder;
                GameObject lightObj = new GameObject("FPS_MuzzleLight");
                lightObj.transform.SetParent(lightParent, false);
                lightObj.transform.localPosition = m_fpsMuzzlePoint != null ? Vector3.zero : new Vector3(0f, 0.02f, 0.36f);
                m_fpsMuzzleLight = lightObj.AddComponent<Light>();
                m_fpsMuzzleLight.type = LightType.Point;
                m_fpsMuzzleLight.color = new Color(0.32f, 0.94f, 1.0f);
                m_fpsMuzzleLight.intensity = 0f;
                m_fpsMuzzleLight.range = 7f;
                m_fpsMuzzleLight.shadows = LightShadows.None;
            }
        }

        private void UpdateFpsWeaponViewmodel(float dt)
        {
            bool menuOpen = ManagementConsoleUI.IsAnyOpen || GridBuildingManager.IsBuildModeActive || (GameManager.Instance != null
                && (GameManager.Instance.IsPaused || GameManager.Instance.IsUpgradeMenuOpen || GameManager.Instance.IsGameOver));
            bool shouldShow = !m_isSpaceshipMode && m_enableFirstPersonCharacter && m_showFpsWeaponViewmodel && !menuOpen;
            SetFpsWeaponVisible(shouldShow);

            if (!shouldShow || m_fpsWeaponHolder == null) return;

            // 1. Sway halus mengikuti gerak kamera & pemulihan recoil sebelum membaca posisi muzzle (hindari lag 1 frame)
            Vector3 targetSway = new Vector3(
                Mathf.Clamp(-m_lastLookDeltaX * 0.0028f, -0.025f, 0.025f),
                Mathf.Clamp(m_lastLookDeltaY * 0.0024f, -0.020f, 0.020f),
                0f
            );
            m_weaponSwayOffset = Vector3.Lerp(m_weaponSwayOffset, targetSway, 1f - Mathf.Exp(-10f * dt));

            float recoilRecover = 1f - Mathf.Exp(-16f * dt);
            m_weaponRecoilZ = Mathf.Lerp(m_weaponRecoilZ, 0f, recoilRecover);
            m_weaponRecoilPitch = Mathf.Lerp(m_weaponRecoilPitch, 0f, recoilRecover);

            Vector3 bobVec = new Vector3(m_currentBobOffset.x * 0.45f, m_currentBobOffset.y * 0.55f, 0f);
            ApplyWeaponTransform(bobVec);

            // Sinkronisasi live m_fpsMuzzleLocalOffset hanya jika prefab belum punya child FPS_MuzzlePoint kustom
            if (!m_hasPrefabMuzzlePoint && m_fpsMuzzlePoint != null && m_fpsMuzzlePoint.localPosition != m_fpsMuzzleLocalOffset)
            {
                m_fpsMuzzlePoint.localPosition = m_fpsMuzzleLocalOffset;
            }

            // 2. Input tembak (Klik Kiri saat kursor terkunci / Gamepad RB)
            bool fireHeld =
                (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked && Mouse.current.leftButton.isPressed) ||
                (Gamepad.current != null && Gamepad.current.rightShoulder.isPressed);

            if (fireHeld && Time.time >= m_nextFpsFireTime)
            {
                FireFpsAlienWeapon(bobVec);
            }

            if (m_fpsMuzzleLight != null)
            {
                if (m_fpsMuzzleFlashTimer > 0f)
                {
                    m_fpsMuzzleFlashTimer -= dt;
                    m_fpsMuzzleLight.intensity = 10f * Mathf.Clamp01(m_fpsMuzzleFlashTimer / 0.07f);
                }
                else
                {
                    m_fpsMuzzleLight.intensity = 0f;
                }
            }
        }

        private void FireFpsAlienWeapon(Vector3 bobVec)
        {
            m_nextFpsFireTime = Time.time + (1f / Mathf.Max(0.5f, m_fpsWeaponFireRate));

            Transform activeMuzzleTransform = (m_fpsCustomMuzzlePoint != null && m_fpsCustomMuzzlePoint.gameObject.activeInHierarchy)
                ? m_fpsCustomMuzzlePoint
                : m_fpsMuzzlePoint;

            Vector3 muzzleWorld = activeMuzzleTransform != null
                ? activeMuzzleTransform.position
                : m_fpsWeaponHolder.TransformPoint(m_fpsMuzzleLocalOffset * m_fpsWeaponScale);

            Vector3 camOrigin = transform.position;
            Vector3 camForward = transform.forward;
            Vector3 aimPoint = camOrigin + camForward * m_fpsWeaponRange;
            Vector3 hitNormal = -camForward;
            bool hasHit = false;
            Collider hitCollider = null;
            float closestDist = m_fpsWeaponRange;

            int hitCount = Physics.RaycastNonAlloc(camOrigin, camForward, m_hitBuffer, m_fpsWeaponRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = m_hitBuffer[i];
                if (hit.collider == null || hit.distance < 0.55f) continue;
                if (IsTargetCollider(hit.collider)) continue;
                if (m_fpsWeaponHolder != null && hit.collider.transform.IsChildOf(m_fpsWeaponHolder)) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    aimPoint = hit.point;
                    hitNormal = hit.normal;
                    hitCollider = hit.collider;
                    hasHit = true;
                }
            }

            bool landedDamage = false;
            Transform damageOwner = m_playerMovement != null ? m_playerMovement.transform : transform;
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
                hitEnemy.TakeDamage(m_fpsWeaponDamage, damageOwner);
                hasHit = true;
                landedDamage = true;
            }
            else if (hasHit && hitCollider != null)
            {
                IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    damageable.TakeDamage(m_fpsWeaponDamage, aimPoint, hitNormal, damageOwner);
                    landedDamage = true;
                }
            }

            if (landedDamage)
            {
                FlashFpsCrosshairHitmarker();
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
            if (m_fpsMuzzleFlashVfx != null) m_fpsMuzzleFlashVfx.TriggerFlash();
            m_fpsMuzzleFlashTimer = 0.07f;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAlienLaserShot();
            }

            // Hentakan recoil instan agar tembakan terasa responsif
            m_weaponRecoilZ = -0.055f;
            m_weaponRecoilPitch = -5.5f;
            ApplyWeaponTransform(bobVec);
        }

        private void ApplyWeaponTransform(Vector3 bobVec)
        {
            m_fpsWeaponHolder.localPosition = m_fpsWeaponLocalOffset + m_weaponSwayOffset + bobVec + new Vector3(0f, 0f, m_weaponRecoilZ);
            m_fpsWeaponHolder.localRotation = Quaternion.Euler(m_fpsWeaponLocalEuler.x + m_weaponRecoilPitch, m_fpsWeaponLocalEuler.y, m_fpsWeaponLocalEuler.z - m_currentStrafeRoll * 0.6f);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (m_isSpaceshipMode || !m_enableFirstPersonCharacter || !m_showFpsWeaponViewmodel) return;

            Vector3 muzzleWorld;
            Vector3 muzzleForward = transform.forward;
            if (m_fpsCustomMuzzlePoint != null && m_fpsCustomMuzzlePoint.gameObject.activeInHierarchy)
            {
                muzzleWorld = m_fpsCustomMuzzlePoint.position;
                muzzleForward = m_fpsCustomMuzzlePoint.forward;
            }
            else if (Application.isPlaying && m_fpsMuzzlePoint != null)
            {
                muzzleWorld = m_fpsMuzzlePoint.position;
                muzzleForward = m_fpsMuzzlePoint.forward;
            }
            else
            {
                Vector3 localPos = m_fpsWeaponLocalOffset + Quaternion.Euler(m_fpsWeaponLocalEuler) * (m_fpsMuzzleLocalOffset * m_fpsWeaponScale);
                muzzleWorld = transform.TransformPoint(localPos);
            }

            Gizmos.color = new Color(1.0f, 0.28f, 0.28f, 0.95f);
            Gizmos.DrawWireSphere(muzzleWorld, 0.025f);
            Gizmos.DrawLine(muzzleWorld, muzzleWorld + muzzleForward * 0.35f);
        }
#endif
    }
}
