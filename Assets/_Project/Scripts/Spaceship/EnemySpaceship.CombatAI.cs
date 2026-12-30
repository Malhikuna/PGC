using Unity.Behavior;
using UnityEngine;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Bagian kedatangan Jumpspace, motor terbang 3D selaras gravitasi asteroid, evaluasi target taktis,
    /// dan penembakan laser untuk <see cref="EnemySpaceship"/>.
    /// </summary>
    public partial class EnemySpaceship
    {
        /// <summary>
        /// Menginisialisasi statistik gelombang musuh dan memulai sekuens kedatangan hyperspace/jumpspace.
        /// </summary>
        public void InitializeWithJumpspace(Vector3 exitPosition, Quaternion exitRotation, int waveNumber, int unitIndex)
        {
            m_aiFrameOffset = unitIndex;
            m_enemyCallsign = $"INTERCEPTOR W{waveNumber}-{unitIndex + 1:00}";

            int waveTier = Mathf.Max(0, waveNumber - 1);
            m_maxHealth = 135f + waveTier * 22f;
            m_currentHealth = m_maxHealth;
            m_laserDamage = 14f + Mathf.Min(16f, waveTier * 2.5f);
            m_fireRate = 2.8f + Mathf.Min(1.6f, waveTier * 0.22f);
            m_attackRunSpeed = 48f + Mathf.Min(12f, waveTier * 1.5f);
            m_cruiseSpeed = 38f + Mathf.Min(10f, waveTier * 1.2f);

            EnsureShipLightingRig();
            EnsureRedEnemyLightLines();

            m_cachedBehaviorAgent = GetComponent<BehaviorGraphAgent>();
            if (m_cachedBehaviorAgent != null && m_cachedBehaviorAgent.Graph != null)
            {
                m_useExternalBehaviorTree = true;
            }

            m_jumpspaceExitPos = exitPosition;
            m_jumpspaceRotation = exitRotation;
            Vector3 forwardDir = exitRotation * Vector3.forward;

            m_jumpspaceStartPos = exitPosition - forwardDir * 210f;
            transform.position = m_jumpspaceStartPos;
            transform.rotation = exitRotation;
            transform.localScale = new Vector3(0.28f, 0.28f, 7.8f);

            m_smoothHeading = exitRotation;
            m_currentSpeed = m_attackRunSpeed * 2.2f;
            m_isArrivingFromJumpspace = true;
            m_jumpspaceTimer = 0f;
            m_jumpspaceDuration = 0.88f;

            SpawnJumpspacePortal(exitPosition, exitRotation);

            // Bersihkan jejak sayap di awal lompatan agar tidak tergambar dari titik origin
            TrailRenderer[] trails = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++) trails[i].Clear();
        }

        /// <summary>Memajukan sekuens kedatangan Jumpspace; mengembalikan true selama masih melompat.</summary>
        public bool StepJumpspaceArrival(float dt)
        {
            if (!m_isArrivingFromJumpspace) return false;
            SimulateJumpspaceArrival(dt);
            return m_isArrivingFromJumpspace;
        }

        /// <summary>Memulai manuver menghindar 3D menjauh dari target saat ini.</summary>
        public void BeginEvadeManeuver()
        {
            if (m_isEvading) return;

            Vector3 toTarget = GetCurrentTargetPosition() - transform.position;
            Vector3 awayDir = toTarget.sqrMagnitude > 0.001f ? -toTarget.normalized : -transform.forward;
            Vector3 localUp = AsteroidGravityField.GetUpAxis(transform.position);

            m_isEvading = true;
            m_evadeEndTime = Time.time + Random.Range(2.2f, 3.4f);
            Vector3 sideDir = (Random.value > 0.5f ? transform.right : -transform.right) + localUp * Random.Range(-0.25f, 0.70f);
            m_evadeDirection = ((awayDir * 0.6f) + sideDir.normalized * 0.8f).normalized;
        }

        /// <summary>Menjalankan satu frame manuver menghindar; mengembalikan true selama masih aktif.</summary>
        public bool StepEvadeManeuver(float dt)
        {
            if (!m_isEvading) return false;
            if (Time.time >= m_evadeEndTime)
            {
                m_isEvading = false;
                return false;
            }

            ApplyFlightMotor(m_evadeDirection, m_attackRunSpeed * 1.1f, false, dt);
            return true;
        }

        /// <summary>Membatalkan manuver menghindar saat node Behavior Tree di-reset.</summary>
        public void CancelEvadeManeuver()
        {
            m_isEvading = false;
        }

        /// <summary>Menjalankan satu frame terbang menyerang dan menembak laser ke target aktif.</summary>
        public void StepAttackRunAndFire(float dt)
        {
            Vector3 targetPos = GetCurrentTargetPosition();
            Vector3 toTarget = targetPos - transform.position;
            float distToTarget = toTarget.magnitude;
            float minSafeDist = MinSafeDistance;

            Vector3 desiredDir = distToTarget > 0.01f ? toTarget / distToTarget : transform.forward;
            ApplyFlightMotor(desiredDir, m_attackRunSpeed, true, dt);

            if (!m_isEvading && distToTarget <= m_attackRange && distToTarget >= minSafeDist * 0.65f)
            {
                float aimDot = Vector3.Dot(transform.forward, desiredDir);
                if (aimDot > 0.72f && Time.time >= m_nextFireTime)
                {
                    m_nextFireTime = Time.time + (1f / Mathf.Max(0.5f, m_fireRate)) * Random.Range(0.80f, 1.15f);
                    FireEnemyLaser(targetPos);
                }
            }
        }

        /// <summary>
        /// Mengevaluasi target terbaik (Stasiun, Pemain, Sekutu NPC) menggunakan skor utilitas ternormalisasi 0..1.
        /// </summary>
        public void EvaluateTacticalTargetWithUtility(bool forceImmediate = false)
        {
            if (!forceImmediate && Time.time < m_nextTargetEvalTime) return;
            m_nextTargetEvalTime = Time.time + Random.Range(2.0f, 3.5f);

            bool recentlyHit = (Time.time - m_lastDamageTime) <= 4.0f && m_lastAttacker != null;

            float stationScore = 0.62f;
            if (GameManager.Instance != null && GameManager.Instance.stationMaxHealth > 0f)
            {
                float stationHp01 = Mathf.Clamp01(GameManager.Instance.stationCurrentHealth / GameManager.Instance.stationMaxHealth);
                if (stationHp01 < 0.45f) stationScore += 0.15f;
            }
            if (m_currentTargetType == TargetType.Station) stationScore += 0.06f;
            stationScore += Random.Range(-0.05f, 0.05f);

            float playerScore = -1f;
            SpaceshipController playerShip = SpaceshipController.Instance;
            if (playerShip != null)
            {
                Vector3 playerPos = playerShip.isPiloting
                    ? playerShip.transform.position
                    : (playerShip.characterPlayer != null ? playerShip.characterPlayer.transform.position : playerShip.transform.position);
                float distToPlayer = Vector3.Distance(transform.position, playerPos);
                playerScore = Mathf.Clamp01(1f - distToPlayer / 160f) * 0.75f;

                if (recentlyHit && (
                    m_lastAttacker.GetComponentInParent<SpaceshipController>() != null ||
                    m_lastAttacker.GetComponentInParent<MovementInput>() != null ||
                    m_lastAttacker == playerShip.transform ||
                    (playerShip.characterPlayer != null && m_lastAttacker == playerShip.characterPlayer.transform)))
                {
                    playerScore += 0.30f;
                }
                if (m_currentTargetType == TargetType.Player) playerScore += 0.06f;
                playerScore += Random.Range(-0.05f, 0.05f);
            }

            float allyScore = -1f;
            SpaceshipNPC nearestAlly = SpaceshipNPC.FindNearestAlly(transform.position, out float distToAlly);
            if (nearestAlly != null)
            {
                allyScore = Mathf.Clamp01(1f - distToAlly / 120f) * 0.65f;
                if (recentlyHit && m_lastAttacker == nearestAlly.transform) allyScore += 0.25f;
                if (m_currentTargetType == TargetType.AllyNPC) allyScore += 0.06f;
                allyScore += Random.Range(-0.05f, 0.05f);
            }

            if (playerScore >= stationScore && playerScore >= allyScore)
            {
                m_currentTargetType = TargetType.Player;
            }
            else if (allyScore >= stationScore && allyScore > playerScore && nearestAlly != null)
            {
                m_currentTargetType = TargetType.AllyNPC;
                m_targetAlly = nearestAlly;
            }
            else
            {
                m_currentTargetType = TargetType.Station;
            }
        }

        private void SimulateJumpspaceArrival(float dt)
        {
            m_jumpspaceTimer += dt;
            float t = Mathf.Clamp01(m_jumpspaceTimer / m_jumpspaceDuration);

            float posT = 1f - Mathf.Pow(1f - t, 3.8f);
            transform.position = Vector3.Lerp(m_jumpspaceStartPos, m_jumpspaceExitPos, posT);
            transform.rotation = m_jumpspaceRotation;

            float scaleT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.85f));
            transform.localScale = Vector3.Lerp(new Vector3(0.28f, 0.28f, 7.8f), Vector3.one, scaleT);

            if (m_jumpspacePortalEffect != null)
            {
                float portalScale = Mathf.Sin(t * Mathf.PI) * 14.5f;
                m_jumpspacePortalEffect.transform.localScale = new Vector3(portalScale, portalScale, 0.35f);
                m_jumpspacePortalEffect.transform.Rotate(0f, 0f, 360f * dt, Space.Self);
            }

            if (t >= 1f)
            {
                m_isArrivingFromJumpspace = false;
                transform.position = m_jumpspaceExitPos;
                transform.localScale = Vector3.one;
                m_smoothHeading = m_jumpspaceRotation;
                m_currentSpeed = m_attackRunSpeed;

                if (m_jumpspacePortalEffect != null) Destroy(m_jumpspacePortalEffect);
                SpawnJumpspaceExitFlash(m_jumpspaceExitPos);
                m_nextFireTime = Time.time + Random.Range(0.4f, 1.2f);
            }
        }

        private void SpawnJumpspacePortal(Vector3 pos, Quaternion rot)
        {
            EnsureSharedMaterials();

            m_jumpspacePortalEffect = new GameObject("Jumpspace_WarpPortal");
            m_jumpspacePortalEffect.transform.SetPositionAndRotation(pos, rot);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "WarpRing";
            ring.transform.SetParent(m_jumpspacePortalEffect.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(1f, 0.04f, 1f);
            Collider col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = ring.GetComponent<Renderer>();
            if (rend != null && s_sharedWarpPortalMat != null)
            {
                rend.sharedMaterial = s_sharedWarpPortalMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            Light warpLight = m_jumpspacePortalEffect.AddComponent<Light>();
            warpLight.type = LightType.Point;
            warpLight.color = new Color(1.0f, 0.25f, 0.45f);
            warpLight.intensity = 45f;
            warpLight.range = 42f;
            warpLight.shadows = LightShadows.None;
        }

        private void SpawnJumpspaceExitFlash(Vector3 pos)
        {
            EnsureSharedMaterials();

            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Jumpspace_ExitFlash";
            flash.transform.position = pos;
            flash.transform.localScale = Vector3.one * 6.5f;
            Collider col = flash.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = flash.GetComponent<Renderer>();
            if (rend != null && s_sharedRedLineMat != null)
            {
                rend.sharedMaterial = s_sharedRedLineMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Light flashLight = flash.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1.0f, 0.2f, 0.25f);
            flashLight.intensity = 55f;
            flashLight.range = 48f;
            flashLight.shadows = LightShadows.None;

            Destroy(flash, 0.22f);
        }

        private void SimulateCombatAI(float dt)
        {
            if (CanEvaluateTargetNow) EvaluateTacticalTargetWithUtility();
            if (!m_isEvading && DistanceToCurrentTarget < MinSafeDistance) BeginEvadeManeuver();
            if (m_isEvading && StepEvadeManeuver(dt)) return;
            StepAttackRunAndFire(dt);
        }

        private void ApplyFlightMotor(Vector3 desiredDir, float desiredSpeed, bool scaleSpeedByTurn, float dt)
        {
            Vector3 localUp = AsteroidGravityField.GetUpAxis(transform.position);

            if (((Time.frameCount + m_aiFrameOffset) % 2) == 0)
            {
                if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 38f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(transform))
                    {
                        Vector3 avoidDir = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                        if (avoidDir.sqrMagnitude < 0.01f) avoidDir = localUp;
                        desiredDir = Vector3.Slerp(desiredDir, (avoidDir + hit.normal * 0.85f + localUp * 0.45f).normalized, 0.90f).normalized;
                    }
                }
            }

            float altAboveAsteroid = AsteroidGravityField.GetAltitudeAboveSurface(transform.position);
            if (altAboveAsteroid < 22f && Vector3.Dot(desiredDir, localUp) < 0.25f)
            {
                desiredDir = Vector3.Slerp(desiredDir, (Vector3.ProjectOnPlane(desiredDir, localUp).normalized + localUp * 0.55f).normalized, 0.70f).normalized;
            }

            Vector3 currentRight = m_smoothHeading * Vector3.right;
            float lateralTurn = Vector3.Dot(desiredDir, currentRight);
            float targetSpd = scaleSpeedByTurn
                ? Mathf.Lerp(desiredSpeed, m_cruiseSpeed * 0.85f, Mathf.Clamp01(Mathf.Abs(lateralTurn)))
                : desiredSpeed;
            m_currentSpeed = Mathf.MoveTowards(m_currentSpeed, targetSpd, 22f * dt);

            if (desiredDir.sqrMagnitude > 0.001f)
            {
                Vector3 lookUp = Mathf.Abs(Vector3.Dot(desiredDir, localUp)) < 0.96f ? localUp : (m_smoothHeading * Vector3.up);
                m_smoothHeading = Quaternion.Slerp(m_smoothHeading, Quaternion.LookRotation(desiredDir, lookUp), 1f - Mathf.Exp(-m_turnResponsiveness * dt));
            }

            Vector3 cleanForward = m_smoothHeading * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(cleanForward, localUp)) < 0.96f)
            {
                m_smoothHeading = Quaternion.LookRotation(cleanForward, localUp);
            }

            float targetBank = -Mathf.Clamp(lateralTurn * 2.5f, -1f, 1f) * m_maxBankAngle;
            m_currentBankAngle = Mathf.Lerp(m_currentBankAngle, targetBank, 1f - Mathf.Exp(-m_bankSmoothSpeed * dt));
            transform.rotation = m_smoothHeading * Quaternion.AngleAxis(m_currentBankAngle, Vector3.forward);

            Vector3 nextPos = transform.position + transform.forward * (m_currentSpeed * dt);
            if (AsteroidGravityField.CheckAsteroidImpact(transform.position, nextPos, 2.2f, out Vector3 impactPt, out _))
            {
                transform.position = impactPt;
                TakeDamage(m_maxHealth * 10f);
                return;
            }

            transform.position = nextPos;
        }

        private Vector3 GetCurrentTargetPosition()
        {
            if (m_currentTargetType == TargetType.Player && SpaceshipController.Instance != null)
            {
                SpaceshipController player = SpaceshipController.Instance;
                if (player.isPiloting) return player.transform.position + player.CurrentVelocity * 0.28f;
                if (player.characterPlayer != null) return player.characterPlayer.transform.position + Vector3.up * 1.2f;
            }
            else if (m_currentTargetType == TargetType.AllyNPC && m_targetAlly != null)
            {
                return m_targetAlly.transform.position + m_targetAlly.transform.forward * 4f;
            }

            return GameManager.Instance != null
                ? GameManager.Instance.GetStationTargetPosition()
                : new Vector3(0f, 4f, 0f);
        }

        private void FireEnemyLaser(Vector3 targetPosition)
        {
            Vector3 offset = s_enemyMuzzleOffsets[m_alternateMuzzle ? 0 : 1];
            m_alternateMuzzle = !m_alternateMuzzle;

            Vector3 muzzlePos = transform.TransformPoint(offset);
            Vector3 aimDir = (targetPosition - muzzlePos).normalized;
            Vector3 fireDir = Vector3.Slerp(transform.forward, aimDir, 0.80f).normalized;
            Vector3 boltUp = AsteroidGravityField.GetUpAxis(muzzlePos);
            if (Mathf.Abs(Vector3.Dot(fireDir, boltUp)) > 0.96f) boltUp = transform.up;

            LaserBolt.SpawnBolt(
                muzzlePos,
                Quaternion.LookRotation(fireDir, boltUp),
                m_laserSpeed + m_currentSpeed * 0.5f,
                2.4f,
                transform,
                LaserBolt.Faction.Enemy,
                m_laserDamage,
                m_currentTargetType == TargetType.Station
            );

            if (AudioManager.Instance != null) AudioManager.Instance.PlayBlasterShot(false, muzzlePos);

            m_muzzleFlashIntensity = 22f;
            if (m_muzzleFlashLight != null) m_muzzleFlashLight.intensity = m_muzzleFlashIntensity;
        }
    }
}
