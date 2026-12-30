using System.Collections.Generic;
using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.Serialization;
using SpaceDorr.Combat;

namespace SpaceDorr.Spaceship
{
    /// <summary>
    /// AI Controller and lighting rig for ally/NPC spaceships (StarSparrow29) guarding the space station.
    /// Features:
    /// - Smooth 3D orbital guard maneuvers when the sector is clear.
    /// - Active Interceptor Combat Mode: pursues and shoots cyan plasma lasers at invading enemy ships (StarSparrow17) during waves.
    /// - Identical lighting rig and dynamic engine thrusters as the player's ship.
    /// </summary>
    [ExecuteAlways]
    public partial class SpaceshipNPC : MonoBehaviour
    {
        public static readonly List<SpaceshipNPC> ActiveAllies = new List<SpaceshipNPC>();

        [Header("NPC Guard Patrol & Combat Settings")]
        [Tooltip("Index of the NPC ship unit (0 or 1) to determine unique patrol trajectories.")]
        [FormerlySerializedAs("allyUnitIndex")]
        [SerializeField] private int m_allyUnitIndex = 0;
        [Tooltip("Cruise speed when patrolling around the station.")]
        [FormerlySerializedAs("patrolCruiseSpeed")]
        [SerializeField] private float m_patrolCruiseSpeed = 28f;
        [Tooltip("Combat intercept speed when pursuing enemies.")]
        [FormerlySerializedAs("combatInterceptSpeed")]
        [SerializeField] private float m_combatInterceptSpeed = 38f;
        [Tooltip("Orbit radius along X-axis around the station.")]
        [FormerlySerializedAs("patrolRadiusX")]
        [SerializeField] private float m_patrolRadiusX = 55f;
        [Tooltip("Orbit radius along Z-axis around the station.")]
        [FormerlySerializedAs("patrolRadiusZ")]
        [SerializeField] private float m_patrolRadiusZ = 68f;
        [Tooltip("Vertical wave amplitude for dynamic 3D undulating flight.")]
        [FormerlySerializedAs("verticalWaveAmplitude")]
        [SerializeField] private float m_verticalWaveAmplitude = 8.5f;
        [Tooltip("Steering responsiveness when tracking patrol waypoints.")]
        [FormerlySerializedAs("turnResponsiveness")]
        [SerializeField] private float m_turnResponsiveness = 2.6f;
        [Tooltip("Maximum aerodynamic wing banking/roll angle when turning.")]
        [FormerlySerializedAs("maxBankAngle")]
        [SerializeField] private float m_maxBankAngle = 42f;
        [Tooltip("Smooth speed for roll transitions.")]
        [FormerlySerializedAs("bankSmoothSpeed")]
        [SerializeField] private float m_bankSmoothSpeed = 5.0f;
        [Tooltip("Rate of fire when shooting at enemy ships.")]
        [FormerlySerializedAs("combatFireRate")]
        [SerializeField] private float m_combatFireRate = 3.2f;
        [Tooltip("Damage per laser bolt fired by Ally NPC.")]
        [FormerlySerializedAs("combatLaserDamage")]
        [SerializeField] private float m_combatLaserDamage = 14f;

        [Header("Ally Shield / Hull")]
        [FormerlySerializedAs("maxShieldHealth")]
        [SerializeField] private float m_maxShieldHealth = 200f;
        [FormerlySerializedAs("currentShieldHealth")]
        [SerializeField] private float m_currentShieldHealth = 200f;

        [Header("Behavior Tree (Unity Behavior)")]
        [Tooltip("When true and a BehaviorGraphAgent with a Graph is present, decision-making is driven by Unity Behavior instead of internal Update AI.")]
        [FormerlySerializedAs("useExternalBehaviorTree")]
        [SerializeField] private bool m_useExternalBehaviorTree = false;
        [Tooltip("Shield ratio below which the ally peels off into a defensive recharge orbit.")]
        [FormerlySerializedAs("lowShieldRetreatThreshold")]
        [SerializeField] private float m_lowShieldRetreatThreshold = 0.35f;
        [Tooltip("Shield ratio required before re-entering combat after a defensive recharge orbit.")]
        [FormerlySerializedAs("shieldRecoverThreshold")]
        [SerializeField] private float m_shieldRecoverThreshold = 0.65f;

        [Header("Ship Lighting Rig (Identical to Player Spaceship)")]
        [Tooltip("Enable automatic lighting rig identical to the player's ship.")]
        [FormerlySerializedAs("enableShipLighting")]
        [SerializeField] private bool m_enableShipLighting = true;
        [Tooltip("Key light intensity illuminating the upper hull and cockpit.")]
        [FormerlySerializedAs("hullKeyLightIntensity")]
        [SerializeField] private float m_hullKeyLightIntensity = 18f;
        [Tooltip("Fill/rim light intensity under the hull and wings.")]
        [FormerlySerializedAs("hullRimLightIntensity")]
        [SerializeField] private float m_hullRimLightIntensity = 10f;
        [Tooltip("Base thruster engine glow intensity.")]
        [FormerlySerializedAs("thrusterBaseIntensity")]
        [SerializeField] private float m_thrusterBaseIntensity = 8f;
        [Tooltip("Boost thruster glow intensity during acceleration.")]
        [FormerlySerializedAs("thrusterBoostIntensity")]
        [SerializeField] private float m_thrusterBoostIntensity = 35f;

        public int allyUnitIndex { get => m_allyUnitIndex; set => m_allyUnitIndex = value; }
        public float patrolCruiseSpeed { get => m_patrolCruiseSpeed; set => m_patrolCruiseSpeed = value; }
        public float combatInterceptSpeed { get => m_combatInterceptSpeed; set => m_combatInterceptSpeed = value; }
        public float patrolRadiusX { get => m_patrolRadiusX; set => m_patrolRadiusX = value; }
        public float patrolRadiusZ { get => m_patrolRadiusZ; set => m_patrolRadiusZ = value; }
        public float verticalWaveAmplitude { get => m_verticalWaveAmplitude; set => m_verticalWaveAmplitude = value; }
        public float turnResponsiveness { get => m_turnResponsiveness; set => m_turnResponsiveness = value; }
        public float maxBankAngle { get => m_maxBankAngle; set => m_maxBankAngle = value; }
        public float bankSmoothSpeed { get => m_bankSmoothSpeed; set => m_bankSmoothSpeed = value; }
        public float combatFireRate { get => m_combatFireRate; set => m_combatFireRate = value; }
        public float combatLaserDamage { get => m_combatLaserDamage; set => m_combatLaserDamage = value; }
        public float maxShieldHealth { get => m_maxShieldHealth; set => m_maxShieldHealth = value; }
        public float currentShieldHealth { get => m_currentShieldHealth; set => m_currentShieldHealth = value; }
        public bool useExternalBehaviorTree { get => m_useExternalBehaviorTree; set => m_useExternalBehaviorTree = value; }
        public float lowShieldRetreatThreshold { get => m_lowShieldRetreatThreshold; set => m_lowShieldRetreatThreshold = value; }
        public float shieldRecoverThreshold { get => m_shieldRecoverThreshold; set => m_shieldRecoverThreshold = value; }
        public bool enableShipLighting { get => m_enableShipLighting; set => m_enableShipLighting = value; }
        public float hullKeyLightIntensity { get => m_hullKeyLightIntensity; set => m_hullKeyLightIntensity = value; }
        public float hullRimLightIntensity { get => m_hullRimLightIntensity; set => m_hullRimLightIntensity = value; }
        public float thrusterBaseIntensity { get => m_thrusterBaseIntensity; set => m_thrusterBaseIntensity = value; }
        public float thrusterBoostIntensity { get => m_thrusterBoostIntensity; set => m_thrusterBoostIntensity = value; }


        // Internal patrol & combat state
        private Vector3 patrolAnchorPosition;
        private bool anchorRecorded = false;
        private float orbitPhaseAngle;
        private float currentBankAngle;
        private float currentSpeed;
        private Quaternion smoothHeading;
        private float nextFireTime;
        private bool alternateMuzzle;
        private BehaviorGraphAgent cachedBehaviorAgent;
        private bool isRechargingShield = false;

        // Read-only Sensor Properties for Unity Behavior nodes
        public bool HasActiveHostiles => EnemySpaceship.ActiveEnemies.Count > 0;
        public float ShieldPercent => (maxShieldHealth > 0f) ? Mathf.Clamp01(currentShieldHealth / maxShieldHealth) : 1f;
        public bool IsCombatPaused => GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsInDestructionSequence);
        public bool NeedsShieldRegen
        {
            get
            {
                if (isRechargingShield)
                {
                    if (ShieldPercent >= shieldRecoverThreshold)
                    {
                        isRechargingShield = false;
                    }
                }
                else if (ShieldPercent <= lowShieldRetreatThreshold)
                {
                    isRechargingShield = true;
                }
                return isRechargingShield;
            }
        }

        // Lighting rig references
        private Transform lightingRigRoot;
        private Light topKeyLight;
        private Light bottomRimLight;
        private Light frontRimLight;
        private Light thrusterLight;
        private Light leftHeadlight;
        private Light rightHeadlight;
        private Transform[] thrusterFlames;

        private static readonly Vector3[] AllyMuzzleOffsets = new Vector3[]
        {
            new Vector3(-3.2f, -1.2f, 2.5f),
            new Vector3( 3.2f, -1.2f, 2.5f)
        };

        private void OnEnable()
        {
            if (!ActiveAllies.Contains(this))
            {
                ActiveAllies.Add(this);
            }

            EnsureShipLightingRig();
            if (Application.isPlaying)
            {
                InitializePatrolState();
                CacheBehaviorAgent();
            }
        }

        private void OnDisable()
        {
            ActiveAllies.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveAllies.Remove(this);
        }

        private void Start()
        {
            EnsureShipLightingRig();
            if (!Application.isPlaying) return;

            InitializePatrolState();
            CacheBehaviorAgent();
        }

        private void CacheBehaviorAgent()
        {
            cachedBehaviorAgent = GetComponent<BehaviorGraphAgent>();
            if (cachedBehaviorAgent != null && cachedBehaviorAgent.Graph != null)
            {
                useExternalBehaviorTree = true;
            }
        }

        private void InitializePatrolState()
        {
            if (!anchorRecorded)
            {
                patrolAnchorPosition = transform.position;
                anchorRecorded = true;
            }

            combatFireRate = 3.2f;
            combatLaserDamage = 14f;

            Vector3 initUp = AsteroidGravityField.GetUpAxis(transform.position);
            Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, initUp);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.Cross(initUp, Vector3.right).normalized;
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            smoothHeading = Quaternion.LookRotation(flatFwd.normalized, initUp);

            orbitPhaseAngle = (allyUnitIndex % 2 == 0) ? 0f : Mathf.PI;
            currentSpeed = patrolCruiseSpeed;
            currentShieldHealth = maxShieldHealth;
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                if (enableShipLighting && lightingRigRoot == null)
                {
                    EnsureShipLightingRig();
                }
                return;
            }

            if (IsCombatPaused) return;

            float dt = Time.deltaTime;

            // Auto-regenerate ally shields slowly over time
            if (currentShieldHealth < maxShieldHealth)
            {
                currentShieldHealth = Mathf.Min(maxShieldHealth, currentShieldHealth + 6f * dt);
            }

            bool btActive = useExternalBehaviorTree &&
                            cachedBehaviorAgent != null &&
                            cachedBehaviorAgent.enabled &&
                            cachedBehaviorAgent.Graph != null;

            if (btActive)
            {
                UpdateDynamicLightingAndThrusters(dt);
                return;
            }

            // Engage invading enemies if any are active, otherwise patrol station
            if (EnemySpaceship.ActiveEnemies.Count > 0)
            {
                SimulateCombatInterceptManeuver(dt);
            }
            else
            {
                SimulateStationGuardManeuver(dt);
            }

            UpdateDynamicLightingAndThrusters(dt);
        }


        public static SpaceshipNPC FindAllyHitBySegment(Vector3 segStart, Vector3 segEnd, float hitRadius)
        {
            float radiusSq = hitRadius * hitRadius;
            for (int i = 0; i < ActiveAllies.Count; i++)
            {
                SpaceshipNPC ally = ActiveAllies[i];
                if (ally == null) continue;
                float distSq = LaserBolt.DistancePointToSegmentSq(ally.transform.position, segStart, segEnd);
                if (distSq <= radiusSq)
                {
                    return ally;
                }
            }
            return null;
        }

        public static SpaceshipNPC FindNearestAlly(Vector3 fromPos, out float minDistance)
        {
            minDistance = float.MaxValue;
            SpaceshipNPC best = null;
            for (int i = 0; i < ActiveAllies.Count; i++)
            {
                SpaceshipNPC ally = ActiveAllies[i];
                if (ally == null) continue;
                float d = Vector3.Distance(fromPos, ally.transform.position);
                if (d < minDistance)
                {
                    minDistance = d;
                    best = ally;
                }
            }
            return best;
        }

        /// <summary>
        /// Finds all NPC ships in the scene and ensures they have SpaceshipNPC and lighting rigs attached.
        /// </summary>
        public static void EnsureAllAllyNPCsSetup()
        {
            Transform[] allTransforms = FindObjectsByType<Transform>();
            List<GameObject> allyShips = new List<GameObject>();

            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t != null && (t.parent == null || t.parent.name.StartsWith("---")) && (t.name.StartsWith("StarSparrow29") || t.name.StartsWith("SpaceshipNPC")))
                {
                    allyShips.Add(t.gameObject);
                }
            }

    #if UNITY_EDITOR
            if (!Application.isPlaying && allyShips.Count < 2)
            {
                var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (activeScene.IsValid() && activeScene.name == "GamePlay")
                {
                    GameObject prefab29 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow29.prefab");
                    if (prefab29 != null)
                    {
                        Vector3[] defaultSpawnPositions = new Vector3[]
                        {
                            new Vector3(-42f, 12f, -28f),
                            new Vector3(38f, 16f, 34f)
                        };
                        Quaternion[] defaultSpawnRotations = new Quaternion[]
                        {
                            Quaternion.Euler(0f, 35f, 0f),
                            Quaternion.Euler(0f, -145f, 0f)
                        };

                        while (allyShips.Count < 2)
                        {
                            int idx = allyShips.Count;
                            GameObject instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab29, activeScene);
                            if (instance != null)
                            {
                                instance.name = idx == 0 ? "StarSparrow29" : $"StarSparrow29 ({idx})";
                                instance.transform.position = defaultSpawnPositions[idx % 2];
                                instance.transform.rotation = defaultSpawnRotations[idx % 2];
                                allyShips.Add(instance);
                                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                }
            }
    #endif

            for (int i = 0; i < allyShips.Count; i++)
            {
                GameObject npcShip = allyShips[i];
                if (npcShip == null) continue;

                SpaceshipController playerCtrl = npcShip.GetComponent<SpaceshipController>();
                if (playerCtrl != null)
                {
                    if (Application.isPlaying) Destroy(playerCtrl);
                    else DestroyImmediate(playerCtrl);
                }

                SpaceshipNPC npcCtrl = npcShip.GetComponent<SpaceshipNPC>();
                if (npcCtrl == null)
                {
                    npcCtrl = npcShip.AddComponent<SpaceshipNPC>();
                }
                npcCtrl.allyUnitIndex = i;
                npcCtrl.EnsureShipLightingRig();
            }
        }
    }
}
