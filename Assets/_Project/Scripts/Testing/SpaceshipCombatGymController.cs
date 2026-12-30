using System.Collections;
using TMPro;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceDorr.Combat;
using SpaceDorr.Core;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Pengelola sesi untuk scene Gym_SpaceshipCombat:
    /// langsung masuk Pilot Mode (tanpa jeda 10 menit), mendukung auto-respawn pesawat,
    /// hotkey spawn musuh/squad/ally, refill HP & Overdrive, toggle gravitasi, dan overlay telemetri.
    /// </summary>
    public class SpaceshipCombatGymController : MonoBehaviour
    {
        private const int k_MaxAllies = 4;

        [Header("Prefabs & Behavior Graphs")]
        [SerializeField] private GameObject m_enemyShipPrefab;
        [SerializeField] private GameObject m_allyShipPrefab;
        [SerializeField] private BehaviorGraph m_enemyBehaviorGraph;
        [SerializeField] private BehaviorGraph m_allyBehaviorGraph;

        [Header("Arena Coordinates")]
        [SerializeField] private Vector3 m_arenaCenter = Vector3.zero;
        [SerializeField] private Vector3 m_playerRespawnPosition = new Vector3(0f, 42f, -75f);
        [SerializeField] private Vector3 m_playerRespawnEuler = Vector3.zero;

        private SpaceshipController m_playerShip;
        private Quaternion m_playerRespawnRotation = Quaternion.identity;
        private bool m_isRespawningPlayer;
        private int m_enemySpawnCounter;

        private GameObject m_overlayPanel;
        private TextMeshProUGUI m_telemetryText;
        private bool m_overlayVisible = true;
        private float m_nextUiRefreshTime;

        private void Start()
        {
            LoadFallbackAssetsIfMissing();
            AudioManager.EnsureAudioManagerInScene();
            m_playerRespawnRotation = Quaternion.Euler(m_playerRespawnEuler);

            BuildOverlayUI();
            StartCoroutine(InitializeFlightSessionCoroutine());
        }

        private IEnumerator InitializeFlightSessionCoroutine()
        {
            // Beri 1 frame agar ThirdPersonCamera & AsteroidGravityField menyelesaikan Start()
            yield return null;

            m_playerShip = SpaceshipController.Instance != null
                ? SpaceshipController.Instance
                : FindAnyObjectByType<SpaceshipController>();

            if (m_playerShip != null)
            {
                m_playerRespawnPosition = m_playerShip.transform.position;
                m_playerRespawnRotation = m_playerShip.transform.rotation;
                m_playerShip.SetPilotingMode(true);
            }

            EnsureAlliesWiredToBehaviorGraph();
            RefreshTelemetryText();
        }

        private void Update()
        {
            if (m_playerShip == null)
            {
                m_playerShip = SpaceshipController.Instance;
            }

            if (m_playerShip != null && m_playerShip.shipCurrentHealth <= 0f && !m_isRespawningPlayer)
            {
                StartCoroutine(RespawnPlayerShipCoroutine());
            }

            HandleHotkeys();

            if (m_overlayVisible && Time.unscaledTime >= m_nextUiRefreshTime)
            {
                m_nextUiRefreshTime = Time.unscaledTime + 0.12f;
                RefreshTelemetryText();
            }
        }

        private void HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame)
            {
                SpawnEnemyAtAngle(Random.Range(0f, 360f));
            }
            if (kb.digit2Key.wasPressedThisFrame)
            {
                float baseAngle = Random.Range(0f, 360f);
                for (int i = 0; i < 3; i++)
                {
                    SpawnEnemyAtAngle(baseAngle + i * 120f);
                }
            }
            if (kb.digit3Key.wasPressedThisFrame)
            {
                SpawnAllyWingman();
            }
            if (kb.digit4Key.wasPressedThisFrame && m_playerShip != null)
            {
                m_playerShip.RefillHealthAndOverdrive();
            }
            if (kb.digit5Key.wasPressedThisFrame && m_playerShip != null)
            {
                m_playerShip.enableAsteroidGravity = !m_playerShip.enableAsteroidGravity;
            }
            if (kb.digit0Key.wasPressedThisFrame)
            {
                ClearAllEnemies();
            }
            if (kb.f1Key.wasPressedThisFrame)
            {
                m_overlayVisible = !m_overlayVisible;
                if (m_overlayPanel != null) m_overlayPanel.SetActive(m_overlayVisible);
            }
        }

        private void SpawnEnemyAtAngle(float angleDeg)
        {
            LoadFallbackAssetsIfMissing();

            float distance = Random.Range(110f, 140f);
            float height = Random.Range(32f, 62f);
            Vector3 exitPos = AsteroidGravityField.GetOrbitalShellPosition(m_arenaCenter, angleDeg, distance, height);
            Vector3 spawnUp = AsteroidGravityField.GetUpAxis(exitPos);
            Vector3 toCenter = (m_arenaCenter - exitPos).normalized;
            Vector3 lookUp = Mathf.Abs(Vector3.Dot(toCenter, spawnUp)) < 0.96f ? spawnUp : Vector3.up;
            Quaternion exitRot = Quaternion.LookRotation(toCenter, lookUp);

            GameObject enemyObj = m_enemyShipPrefab != null
                ? Instantiate(m_enemyShipPrefab, exitPos, exitRot)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);

            enemyObj.transform.SetPositionAndRotation(exitPos, exitRot);
            m_enemySpawnCounter++;
            enemyObj.name = $"Gym_Enemy_{m_enemySpawnCounter}";

            EnemySpaceship enemyCtrl = enemyObj.GetComponent<EnemySpaceship>();
            if (enemyCtrl == null) enemyCtrl = enemyObj.AddComponent<EnemySpaceship>();
            enemyCtrl.InitializeWithJumpspace(exitPos, exitRot, 1, m_enemySpawnCounter - 1);

            if (m_enemyBehaviorGraph != null)
            {
                BehaviorGraphAgent agent = enemyObj.GetComponent<BehaviorGraphAgent>();
                if (agent == null) agent = enemyObj.AddComponent<BehaviorGraphAgent>();
                agent.Graph = m_enemyBehaviorGraph;
                enemyCtrl.useExternalBehaviorTree = true;
            }
        }

        private void SpawnAllyWingman()
        {
            if (SpaceshipNPC.ActiveAllies.Count >= k_MaxAllies) return;
            LoadFallbackAssetsIfMissing();
            if (m_allyShipPrefab == null) return;

            int idx = SpaceshipNPC.ActiveAllies.Count;
            float angleRad = idx * (Mathf.PI * 0.5f) + 0.4f;
            Vector3 spawnPos = m_arenaCenter + new Vector3(Mathf.Cos(angleRad) * 58f, 44f + idx * 4f, Mathf.Sin(angleRad) * 58f);
            Quaternion spawnRot = Quaternion.LookRotation((m_arenaCenter - spawnPos).normalized, Vector3.up);

            GameObject allyObj = Instantiate(m_allyShipPrefab, spawnPos, spawnRot);
            allyObj.name = $"Gym_Ally_{idx + 1}";

            SpaceshipNPC npc = allyObj.GetComponent<SpaceshipNPC>();
            if (npc == null) npc = allyObj.AddComponent<SpaceshipNPC>();
            npc.allyUnitIndex = idx;

            if (m_allyBehaviorGraph != null)
            {
                BehaviorGraphAgent agent = allyObj.GetComponent<BehaviorGraphAgent>();
                if (agent == null) agent = allyObj.AddComponent<BehaviorGraphAgent>();
                agent.Graph = m_allyBehaviorGraph;
                npc.useExternalBehaviorTree = true;
            }
        }

        private void ClearAllEnemies()
        {
            EnemySpaceship[] snapshot = EnemySpaceship.ActiveEnemies.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] != null) Destroy(snapshot[i].gameObject);
            }
        }

        private IEnumerator RespawnPlayerShipCoroutine()
        {
            m_isRespawningPlayer = true;
            Vector3 deathPos = m_playerShip.transform.position;
            SpaceshipExplosion.Spawn(deathPos, 1.35f, false);

            yield return new WaitForSeconds(2.0f);

            if (m_playerShip != null)
            {
                m_playerShip.RespawnShipAt(m_playerRespawnPosition, m_playerRespawnRotation);
            }
            m_isRespawningPlayer = false;
        }

        private void EnsureAlliesWiredToBehaviorGraph()
        {
            if (m_allyBehaviorGraph == null) return;
            SpaceshipNPC[] allies = FindObjectsByType<SpaceshipNPC>();
            for (int i = 0; i < allies.Length; i++)
            {
                SpaceshipNPC ally = allies[i];
                if (ally == null) continue;
                BehaviorGraphAgent agent = ally.GetComponent<BehaviorGraphAgent>();
                if (agent == null) agent = ally.gameObject.AddComponent<BehaviorGraphAgent>();
                if (agent.Graph == null) agent.Graph = m_allyBehaviorGraph;
                ally.useExternalBehaviorTree = true;
            }
        }

        private void LoadFallbackAssetsIfMissing()
        {
#if UNITY_EDITOR
            if (m_enemyShipPrefab == null)
            {
                m_enemyShipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow17.prefab")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow17.prefab");
            }
            if (m_allyShipPrefab == null)
            {
                m_allyShipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow29.prefab")
                    ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow29.prefab");
            }
            if (m_enemyBehaviorGraph == null)
            {
                m_enemyBehaviorGraph = UnityEditor.AssetDatabase.LoadAssetAtPath<BehaviorGraph>("Assets/_Project/AI/EnemySpaceship_BT.asset");
            }
            if (m_allyBehaviorGraph == null)
            {
                m_allyBehaviorGraph = UnityEditor.AssetDatabase.LoadAssetAtPath<BehaviorGraph>("Assets/_Project/AI/AllySpaceship_BT.asset");
            }
#endif
        }

        private void BuildOverlayUI()
        {
            GameObject canvasObj = new GameObject("Gym_Ship_Overlay_Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            m_overlayPanel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            m_overlayPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform panelRect = m_overlayPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(20f, -20f);
            panelRect.sizeDelta = new Vector2(360f, 206f);

            Image bg = m_overlayPanel.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.11f, 0.72f);
            bg.raycastTarget = false;

            GameObject textObj = new GameObject("TelemetryText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(m_overlayPanel.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 12f);
            textRect.offsetMax = new Vector2(-14f, -12f);

            m_telemetryText = textObj.GetComponent<TextMeshProUGUI>();
            m_telemetryText.fontSize = 14.5f;
            m_telemetryText.color = new Color(0.90f, 0.95f, 1.0f, 0.95f);
            m_telemetryText.lineSpacing = 5.5f;
            m_telemetryText.raycastTarget = false;
        }

        private void RefreshTelemetryText()
        {
            if (m_telemetryText == null) return;

            float speed = m_playerShip != null ? Mathf.Abs(m_playerShip.CurrentSpeed) : 0f;
            bool gravOn = m_playerShip != null && m_playerShip.enableAsteroidGravity;
            string gravTxt = gravOn ? "<color=#5EF2B8>ON</color>" : "<color=#FF9966>OFF</color>";
            string odTxt;
            if (m_playerShip == null)
            {
                odTxt = "-";
            }
            else if (m_playerShip.IsOverdriveActive)
            {
                odTxt = "<color=#4DE8FF>ACTIVE</color>";
            }
            else if (m_playerShip.OverdriveCooldownNormalized >= 0.999f)
            {
                odTxt = "<color=#5EF2B8>READY</color>";
            }
            else
            {
                odTxt = $"<color=#FFC857>{Mathf.RoundToInt(m_playerShip.OverdriveCooldownNormalized * 100f)}%</color>";
            }

            m_telemetryText.text =
                "<b><color=#4DE8FF>GYM // SPACESHIP COMBAT</color></b>\n" +
                $"Speed: <b>{speed:0.0} m/s</b>   Overdrive: {odTxt}\n" +
                $"Enemies: <b>{EnemySpaceship.ActiveEnemies.Count}</b>   Allies: <b>{SpaceshipNPC.ActiveAllies.Count}/{k_MaxAllies}</b>   Grav: {gravTxt}\n" +
                "<color=#9FB2C7>[1] Spawn Enemy   [2] Spawn Squad (3)\n" +
                "[3] Spawn Ally    [4] Refill HP & NOS\n" +
                "[5] Toggle Grav   [0] Clear   [F1] UI</color>";
        }
    }
}
