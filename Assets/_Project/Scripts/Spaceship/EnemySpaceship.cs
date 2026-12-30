using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.Serialization;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// Kontroler AI pesawat musuh (StarSparrow17) yang dimunculkan per gelombang oleh <see cref="GameManager"/>.
    /// Mendukung kedatangan dramatis Jumpspace, rig lampu identik dengan pemain, garis lampu merah identifikasi,
    /// dan integrasi node Unity Behavior maupun AI fallback internal.
    /// </summary>
    public partial class EnemySpaceship : MonoBehaviour, IDamageable
    {
        public enum TargetType
        {
            Station,
            Player,
            AllyNPC
        }

        /// <summary>Daftar seluruh pesawat musuh yang sedang aktif di scene.</summary>
        public static readonly List<EnemySpaceship> ActiveEnemies = new List<EnemySpaceship>();

        private static readonly Vector3[] s_enemyMuzzleOffsets = new Vector3[]
        {
            new Vector3(-2.6f, -0.45f, 3.2f),
            new Vector3( 2.6f, -0.45f, 3.2f)
        };

        private static Material s_sharedRedLineMat;
        private static Material s_sharedWarpPortalMat;
        private static Material s_sharedThrusterFlameMat;

        [Header("Enemy Identity & Health")]
        [FormerlySerializedAs("enemyCallsign")]
        [SerializeField] private string m_enemyCallsign = "RAIDER-17";

        [FormerlySerializedAs("maxHealth")]
        [SerializeField] private float m_maxHealth = 135f;

        [FormerlySerializedAs("currentHealth")]
        [SerializeField] private float m_currentHealth = 135f;

        [Header("Combat & Flight Settings")]
        [FormerlySerializedAs("cruiseSpeed")]
        [SerializeField] private float m_cruiseSpeed = 38f;

        [FormerlySerializedAs("attackRunSpeed")]
        [SerializeField] private float m_attackRunSpeed = 48f;

        [FormerlySerializedAs("turnResponsiveness")]
        [SerializeField] private float m_turnResponsiveness = 3.8f;

        [FormerlySerializedAs("maxBankAngle")]
        [SerializeField] private float m_maxBankAngle = 46f;

        [FormerlySerializedAs("bankSmoothSpeed")]
        [SerializeField] private float m_bankSmoothSpeed = 5.8f;

        [FormerlySerializedAs("fireRate")]
        [SerializeField] private float m_fireRate = 2.8f;

        [FormerlySerializedAs("laserSpeed")]
        [SerializeField] private float m_laserSpeed = 235f;

        [FormerlySerializedAs("laserDamage")]
        [SerializeField] private float m_laserDamage = 14f;

        [FormerlySerializedAs("attackRange")]
        [SerializeField] private float m_attackRange = 165f;

        [Header("Behavior Tree (Unity Behavior)")]
        [FormerlySerializedAs("useExternalBehaviorTree")]
        [Tooltip("Jika aktif dan agen memiliki Graph, keputusan dikendalikan oleh Unity Behavior.")]
        [SerializeField] private bool m_useExternalBehaviorTree;

        [FormerlySerializedAs("lowHealthEvadeThreshold")]
        [Tooltip("Rasio HP di bawah ambang ini memicu manuver menghindar lebih agresif.")]
        [SerializeField] private float m_lowHealthEvadeThreshold = 0.35f;

        [Header("Ship Lighting Rig (Same as Player & Ally NPC)")]
        [FormerlySerializedAs("enableShipLighting")]
        [SerializeField] private bool m_enableShipLighting = true;

        [FormerlySerializedAs("hullKeyLightIntensity")]
        [SerializeField] private float m_hullKeyLightIntensity = 18f;

        [FormerlySerializedAs("hullRimLightIntensity")]
        [SerializeField] private float m_hullRimLightIntensity = 10f;

        [FormerlySerializedAs("thrusterBaseIntensity")]
        [SerializeField] private float m_thrusterBaseIntensity = 8f;

        [FormerlySerializedAs("thrusterBoostIntensity")]
        [SerializeField] private float m_thrusterBoostIntensity = 35f;

        // Status kedatangan Jumpspace
        private bool m_isArrivingFromJumpspace;
        private float m_jumpspaceTimer;
        private float m_jumpspaceDuration = 0.90f;
        private Vector3 m_jumpspaceStartPos;
        private Vector3 m_jumpspaceExitPos;
        private Quaternion m_jumpspaceRotation;
        private GameObject m_jumpspacePortalEffect;

        // Status terbang & AI tempur
        private TargetType m_currentTargetType = TargetType.Station;
        private SpaceshipNPC m_targetAlly;
        private float m_nextTargetEvalTime;
        private float m_nextFireTime;
        private bool m_isEvading;
        private float m_evadeEndTime = -99f;
        private Vector3 m_evadeDirection;
        private Quaternion m_smoothHeading;
        private float m_currentBankAngle;
        private float m_currentSpeed;
        private bool m_alternateMuzzle;
        private Transform m_lastAttacker;
        private float m_lastDamageTime = -99f;
        private BehaviorGraphAgent m_cachedBehaviorAgent;
        private int m_aiFrameOffset;

        // Status rig lampu & thruster
        private Transform m_lightingRigRoot;
        private Light m_topKeyLight;
        private Light m_bottomRimLight;
        private Light m_frontRimLight;
        private Light m_thrusterLight;
        private Light m_muzzleFlashLight;
        private float m_muzzleFlashIntensity;
        private Transform[] m_thrusterFlames;

        public string enemyCallsign { get => m_enemyCallsign; set => m_enemyCallsign = value; }
        public float maxHealth { get => m_maxHealth; set => m_maxHealth = value; }
        public float currentHealth { get => m_currentHealth; set => m_currentHealth = value; }
        public bool useExternalBehaviorTree { get => m_useExternalBehaviorTree; set => m_useExternalBehaviorTree = value; }

        // Properti sensor read-only untuk node Unity Behavior
        public bool IsArrivingFromJumpspace => m_isArrivingFromJumpspace;
        public bool IsEvading => m_isEvading;
        public float HealthPercent => m_maxHealth > 0f ? Mathf.Clamp01(m_currentHealth / m_maxHealth) : 0f;
        public TargetType CurrentTargetType => m_currentTargetType;
        public float DistanceToCurrentTarget => Vector3.Distance(transform.position, GetCurrentTargetPosition());
        public float MinSafeDistance => m_currentTargetType == TargetType.Station ? 34f : 18f;
        public bool IsCombatPaused => GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence);
        public bool CanEvaluateTargetNow => Time.time >= m_nextTargetEvalTime;
        public bool ShouldTriggerEvade =>
            m_isEvading ||
            (!m_isArrivingFromJumpspace && (
                DistanceToCurrentTarget < MinSafeDistance ||
                (HealthPercent <= m_lowHealthEvadeThreshold && (Time.time - m_lastDamageTime) < 1.2f && Time.time >= m_evadeEndTime + 2.5f)
            ));

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveEnemies.Remove(this);
            if (m_jumpspacePortalEffect != null) Destroy(m_jumpspacePortalEffect);
        }

        private void Start()
        {
            EnsureShipLightingRig();
            EnsureRedEnemyLightLines();

            m_cachedBehaviorAgent = GetComponent<BehaviorGraphAgent>();
            if (m_cachedBehaviorAgent != null && m_cachedBehaviorAgent.Graph != null)
            {
                m_useExternalBehaviorTree = true;
            }

            if (!m_isArrivingFromJumpspace)
            {
                m_smoothHeading = transform.rotation;
                m_currentSpeed = m_cruiseSpeed;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || IsCombatPaused) return;

            float dt = Time.deltaTime;
            bool btActive = m_useExternalBehaviorTree
                && m_cachedBehaviorAgent != null
                && m_cachedBehaviorAgent.enabled
                && m_cachedBehaviorAgent.Graph != null;

            if (btActive)
            {
                float thrusterLoad = m_isArrivingFromJumpspace ? 1.0f : (m_isEvading ? 0.95f : 0.78f);
                UpdateDynamicLightingAndThrusters(dt, thrusterLoad);
                return;
            }

            if (m_isArrivingFromJumpspace)
            {
                SimulateJumpspaceArrival(dt);
                UpdateDynamicLightingAndThrusters(dt, 1.0f);
                return;
            }

            SimulateCombatAI(dt);
            UpdateDynamicLightingAndThrusters(dt, 0.78f);
        }

        public bool IsAlive => m_currentHealth > 0f;

        /// <summary>
        /// Mengurangi HP pesawat musuh, mencatat penyerang terakhir untuk pembalasan, dan meledakkan bila HP habis.
        /// </summary>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Transform attacker = null)
        {
            TakeDamage(amount, attacker);
        }

        /// <summary>
        /// Mengurangi HP pesawat musuh, mencatat penyerang terakhir untuk pembalasan, dan meledakkan bila HP habis.
        /// </summary>
        public void TakeDamage(float amount, Transform attacker = null)
        {
            if (m_currentHealth <= 0f) return;

            if (attacker != null) m_lastAttacker = attacker;
            m_currentHealth = Mathf.Max(0f, m_currentHealth - amount);
            m_lastDamageTime = Time.time;

            if (attacker != null && Random.value < 0.45f)
            {
                if (attacker.GetComponent<SpaceshipController>() != null)
                {
                    m_currentTargetType = TargetType.Player;
                }
                else
                {
                    SpaceshipNPC ally = attacker.GetComponent<SpaceshipNPC>();
                    if (ally != null)
                    {
                        m_currentTargetType = TargetType.AllyNPC;
                        m_targetAlly = ally;
                    }
                }
            }

            if (m_currentHealth <= 0f) ExplodeAndDestroy();
        }

        /// <summary>
        /// Mencari pesawat musuh hidup pertama yang berpotongan dengan segmen garis tembakan.
        /// </summary>
        public static EnemySpaceship FindEnemyHitBySegment(Vector3 segStart, Vector3 segEnd, float hitRadius)
        {
            float radiusSq = hitRadius * hitRadius;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemySpaceship enemy = ActiveEnemies[i];
                if (enemy == null || enemy.m_currentHealth <= 0f) continue;

                if (LaserBolt.DistancePointToSegmentSq(enemy.transform.position, segStart, segEnd) <= radiusSq)
                {
                    return enemy;
                }
            }
            return null;
        }

        /// <summary>
        /// Mencari pesawat musuh hidup terdekat dari posisi dunia tertentu.
        /// </summary>
        public static EnemySpaceship FindNearestEnemy(Vector3 fromPos, out float minDistance)
        {
            minDistance = float.MaxValue;
            EnemySpaceship best = null;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemySpaceship enemy = ActiveEnemies[i];
                if (enemy == null || enemy.m_currentHealth <= 0f) continue;

                float d = Vector3.Distance(fromPos, enemy.transform.position);
                if (d < minDistance)
                {
                    minDistance = d;
                    best = enemy;
                }
            }
            return best;
        }

        private void ExplodeAndDestroy()
        {
            bool killedByPlayer = false;
            if (m_lastAttacker != null)
            {
                if (m_lastAttacker.GetComponentInParent<SpaceshipController>() != null ||
                    m_lastAttacker.GetComponentInParent<MovementInput>() != null ||
                    (SpaceshipController.Instance != null && (m_lastAttacker == SpaceshipController.Instance.transform || m_lastAttacker == SpaceshipController.Instance.characterPlayer?.transform)))
                {
                    killedByPlayer = true;
                }
            }
            else if (SpaceshipController.Instance != null && SpaceshipController.Instance.LockedEnemy == this)
            {
                killedByPlayer = true;
            }

            SpawnDestructionExplosion(transform.position, killedByPlayer);

            if (killedByPlayer) SpaceshipController.TriggerGamepadRumble(0.95f, 1.0f, 0.45f);
            if (GameManager.Instance != null) GameManager.Instance.OnEnemyDestroyed(this);

            Destroy(gameObject);
        }

        private void SpawnDestructionExplosion(Vector3 pos, bool playKillConfirm = false)
        {
            SpaceshipExplosion.Spawn(pos, 1.15f, playKillConfirm);
        }
    }
}
