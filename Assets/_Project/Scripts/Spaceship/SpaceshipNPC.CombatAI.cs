using UnityEngine;
using SpaceDorr.Core;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Logika patroli orbit, pencegatan musuh, orbit defensif regen shield, dan penembakan untuk <see cref="SpaceshipNPC"/>.
    /// </summary>
    public partial class SpaceshipNPC
    {
        /// <summary>
        /// Steps one frame of combat intercept against active enemy ships.
        /// Returns false if no valid enemies are active.
        /// </summary>
        public bool StepCombatIntercept(float dt)
        {
            if (EnemySpaceship.ActiveEnemies.Count == 0) return false;
            SimulateCombatInterceptManeuver(dt);
            return true;
        }

        /// <summary>
        /// Steps one frame of orbital patrol around the space station.
        /// </summary>
        public void StepStationPatrol(float dt)
        {
            SimulateStationGuardManeuver(dt);
        }

        /// <summary>
        /// Steps a faster evasive orbital sweep around the station while boosting shield regeneration.
        /// Returns true while still recharging; false once shield recovery threshold is reached.
        /// </summary>
        public bool StepDefensiveRegenOrbit(float dt)
        {
            isRechargingShield = true;

            if (currentShieldHealth < maxShieldHealth)
            {
                currentShieldHealth = Mathf.Min(maxShieldHealth, currentShieldHealth + 12f * dt);
            }

            SimulateStationGuardManeuver(dt * 1.25f);

            if (ShieldPercent >= shieldRecoverThreshold)
            {
                isRechargingShield = false;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Resets defensive shield recharge state when the Behavior Tree node is aborted/ended.
        /// </summary>
        public void CancelDefensiveRegen()
        {
            isRechargingShield = false;
        }

        /// <summary>
        /// Actively intercepts and dogfights invading enemy ships to help the player defend the station.
        /// </summary>
        private void SimulateCombatInterceptManeuver(float dt)
        {
            EnemySpaceship targetEnemy = SelectTargetEnemy();
            if (targetEnemy == null)
            {
                SimulateStationGuardManeuver(dt);
                return;
            }

            Vector3 localUp = AsteroidGravityField.GetUpAxis(transform.position);
            Vector3 toEnemy = targetEnemy.transform.position - transform.position;
            float dist = toEnemy.magnitude;

            Vector3 desiredDir;
            if (dist < 20f)
            {
                // Peel off slightly when too close so we don't ram the enemy
                desiredDir = (transform.forward + localUp * 0.45f + transform.right * (allyUnitIndex % 2 == 0 ? 0.6f : -0.6f)).normalized;
            }
            else
            {
                desiredDir = toEnemy.normalized;
            }

            // Throttled obstacle avoidance against station structure
            if (((Time.frameCount + allyUnitIndex) % 3) == 0)
            {
                if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 26f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(transform))
                    {
                        Vector3 avoidDir = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                        if (avoidDir.sqrMagnitude < 0.01f) avoidDir = localUp;
                        desiredDir = Vector3.Slerp(desiredDir, (avoidDir + hit.normal * 0.65f + localUp * 0.35f).normalized, 0.85f).normalized;
                    }
                }
            }

            Vector3 currentRight = smoothHeading * Vector3.right;
            float lateralTurnAmount = Vector3.Dot(desiredDir, currentRight);

            float turnIntensity = Mathf.Clamp01(Mathf.Abs(lateralTurnAmount) * 1.8f);
            float targetSpd = Mathf.Lerp(combatInterceptSpeed, patrolCruiseSpeed * 0.88f, turnIntensity);
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpd, 22f * dt);

            if (desiredDir.sqrMagnitude > 0.001f)
            {
                Vector3 lookUp = Mathf.Abs(Vector3.Dot(desiredDir, localUp)) < 0.96f ? localUp : (smoothHeading * Vector3.up);
                Quaternion targetHeading = Quaternion.LookRotation(desiredDir, lookUp);
                smoothHeading = Quaternion.Slerp(smoothHeading, targetHeading, 1f - Mathf.Exp(-(turnResponsiveness * 1.35f) * dt));
            }

            Vector3 cleanForward = smoothHeading * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(cleanForward, localUp)) < 0.96f)
            {
                smoothHeading = Quaternion.LookRotation(cleanForward, localUp);
            }

            float targetBank = -Mathf.Clamp(lateralTurnAmount * 2.4f, -1f, 1f) * maxBankAngle;
            currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, 1f - Mathf.Exp(-bankSmoothSpeed * dt));

            Quaternion bankRot = Quaternion.AngleAxis(currentBankAngle, Vector3.forward);
            transform.rotation = smoothHeading * bankRot;

            Vector3 nextPos = transform.position + transform.forward * (currentSpeed * dt);
            nextPos = AsteroidGravityField.EnforceMinAltitude(nextPos, 16f, out bool hitShell, out Vector3 newUp);
            if (hitShell)
            {
                Vector3 tangent = Vector3.ProjectOnPlane(transform.forward, newUp);
                if (tangent.sqrMagnitude > 0.001f)
                {
                    smoothHeading = Quaternion.Slerp(smoothHeading, Quaternion.LookRotation(tangent.normalized, newUp), 1f - Mathf.Exp(-7f * dt));
                }
            }
            transform.position = nextPos;

            // Fire cyan plasma lasers at the enemy when in range & cone
            if (dist <= 145f && dist >= 16f)
            {
                float aimDot = Vector3.Dot(transform.forward, toEnemy.normalized);
                if (aimDot > 0.80f && Time.time >= nextFireTime)
                {
                    nextFireTime = Time.time + (1f / Mathf.Max(0.5f, combatFireRate)) * Random.Range(0.85f, 1.15f);
                    FireAllyLaser(targetEnemy.transform.position);
                }
            }
        }

        private EnemySpaceship SelectTargetEnemy()
        {
            if (EnemySpaceship.ActiveEnemies.Count == 0) return null;

            // Ally 0 prefers nearest enemy, Ally 1 prefers second or opposite index so they split targets
            int count = EnemySpaceship.ActiveEnemies.Count;
            int preferredIdx = (allyUnitIndex % count);
            EnemySpaceship candidate = EnemySpaceship.ActiveEnemies[preferredIdx];
            if (candidate != null && candidate.currentHealth > 0f)
            {
                return candidate;
            }

            return EnemySpaceship.FindNearestEnemy(transform.position, out _);
        }

        private void FireAllyLaser(Vector3 enemyPosition)
        {
            Vector3 offset = AllyMuzzleOffsets[alternateMuzzle ? 0 : 1];
            alternateMuzzle = !alternateMuzzle;

            Vector3 muzzlePos = transform.TransformPoint(offset);
            Vector3 toEnemy = (enemyPosition - muzzlePos).normalized;
            Vector3 fireDir = Vector3.Slerp(transform.forward, toEnemy, 0.72f).normalized;
            Vector3 boltUp = AsteroidGravityField.GetUpAxis(muzzlePos);
            if (Mathf.Abs(Vector3.Dot(fireDir, boltUp)) > 0.96f) boltUp = transform.up;
            Quaternion boltRot = Quaternion.LookRotation(fireDir, boltUp);

            LaserBolt.SpawnBolt(
                muzzlePos,
                boltRot,
                220f + currentSpeed,
                2.1f,
                transform,
                LaserBolt.Faction.Friendly,
                combatLaserDamage,
                false
            );

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBlasterShot(false, muzzlePos);
            }
        }

        public void TakeDamage(float amount)
        {
            currentShieldHealth = Mathf.Max(20f, currentShieldHealth - amount);
        }

        /// <summary>
        /// Simulates AI station patrol with 3D maneuvers, wing banking, and obstacle avoidance.
        /// </summary>
        private void SimulateStationGuardManeuver(float dt)
        {
            if (!anchorRecorded)
            {
                patrolAnchorPosition = transform.position;
                anchorRecorded = true;
            }

            float angularRate = (patrolCruiseSpeed / Mathf.Max(25f, (patrolRadiusX + patrolRadiusZ) * 0.5f));
            float directionSign = (allyUnitIndex % 2 == 0) ? 1f : -1f;
            orbitPhaseAngle += angularRate * directionSign * dt;

            float lookAheadPhase = orbitPhaseAngle + directionSign * 0.48f;
            Vector3 targetWaypoint = EvaluatePatrolPoint(lookAheadPhase);

            Vector3 toTarget = targetWaypoint - transform.position;
            if (toTarget.sqrMagnitude < 1f)
            {
                toTarget = transform.forward * 10f;
            }

            Vector3 localUp = AsteroidGravityField.GetUpAxis(transform.position);
            Vector3 desiredDir = toTarget.normalized;

            // Throttled obstacle avoidance
            if (((Time.frameCount + allyUnitIndex) % 3) == 0)
            {
                if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 26f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(transform))
                    {
                        Vector3 avoidDir = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                        if (avoidDir.sqrMagnitude < 0.01f) avoidDir = localUp;
                        desiredDir = Vector3.Slerp(desiredDir, (avoidDir + hit.normal * 0.65f + localUp * 0.35f).normalized, 0.85f).normalized;
                    }
                }
            }

            Vector3 currentRight = smoothHeading * Vector3.right;
            float lateralTurnAmount = Vector3.Dot(desiredDir, currentRight);

            float turnIntensity = Mathf.Clamp01(Mathf.Abs(lateralTurnAmount) * 1.8f);
            float targetSpeed = Mathf.Lerp(patrolCruiseSpeed * 1.15f, patrolCruiseSpeed * 0.82f, turnIntensity);
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 18f * dt);

            Vector3 lookUp = Mathf.Abs(Vector3.Dot(desiredDir, localUp)) < 0.96f ? localUp : (smoothHeading * Vector3.up);
            Quaternion targetHeading = Quaternion.LookRotation(desiredDir, lookUp);
            smoothHeading = Quaternion.Slerp(smoothHeading, targetHeading, 1f - Mathf.Exp(-turnResponsiveness * dt));

            Vector3 cleanForward = smoothHeading * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(cleanForward, localUp)) < 0.96f)
            {
                smoothHeading = Quaternion.LookRotation(cleanForward, localUp);
            }

            // Aerodynamic banking
            float targetBank = -Mathf.Clamp(lateralTurnAmount * 2.4f, -1f, 1f) * maxBankAngle;
            currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, 1f - Mathf.Exp(-bankSmoothSpeed * dt));

            Quaternion bankRot = Quaternion.AngleAxis(currentBankAngle, Vector3.forward);
            transform.rotation = smoothHeading * bankRot;

            Vector3 nextPos = transform.position + transform.forward * (currentSpeed * dt);
            nextPos = AsteroidGravityField.EnforceMinAltitude(nextPos, 16f, out _, out _);
            transform.position = nextPos;
        }

        private Vector3 EvaluatePatrolPoint(float phase)
        {
            if (AsteroidGravityField.Instance != null && AsteroidGravityField.Instance.gravityEnabled)
            {
                Vector3 zenithRef = GameManager.Instance != null ? GameManager.Instance.stationCenterPosition : patrolAnchorPosition;
                float avgRadius = (patrolRadiusX + patrolRadiusZ) * 0.5f;
                if (allyUnitIndex % 2 == 1)
                {
                    avgRadius *= 1.18f;
                }
                float altOffset = 18f + Mathf.Sin(phase * 2.0f + allyUnitIndex * 1.5f) * verticalWaveAmplitude;
                return AsteroidGravityField.GetOrbitalShellPosition(zenithRef, phase * Mathf.Rad2Deg, avgRadius, altOffset);
            }

            float offsetX = Mathf.Cos(phase) * patrolRadiusX;
            float offsetZ = Mathf.Sin(phase) * patrolRadiusZ;
            float offsetY = Mathf.Sin(phase * 2.0f + allyUnitIndex * 1.5f) * verticalWaveAmplitude;

            if (allyUnitIndex % 2 == 1)
            {
                offsetX = Mathf.Sin(phase) * patrolRadiusX;
                offsetZ = Mathf.Sin(phase * 2.0f) * (patrolRadiusZ * 0.75f);
            }

            return patrolAnchorPosition + new Vector3(offsetX, offsetY, offsetZ);
        }
    }
}
