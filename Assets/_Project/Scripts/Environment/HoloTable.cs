using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using SpaceDorr.Player;
using SpaceDorr.UI;
using UnityEngine.Serialization;

namespace SpaceDorr.Environment
{
    /// <summary>
    /// Smart Environment (Diegetic + Interactive): Tactical Holo-Table 3D inside Asteroid Bastion.
    /// Projects a rotating 3D miniature asteroid hologram with radar rings and hostile threat blips.
    /// When the player approaches and presses [E] / [X], opens a Tactical Intel Modal showing
    /// Station integrity, Next Wave threat forecast, Ally Wingman count, and a Quick Launch option.
    /// </summary>
    public class HoloTable : MonoBehaviour
    {
        public static HoloTable Instance { get; private set; }

        [Header("Interaction Settings")]
        [FormerlySerializedAs("interactionRadius")]
        [SerializeField] private float m_interactionRadius = 3.2f;
        [FormerlySerializedAs("hologramSpinSpeed")]
        [SerializeField] private float m_hologramSpinSpeed = 28f;
        [FormerlySerializedAs("enableHoloGlowLight")]
        [SerializeField] private bool m_enableHoloGlowLight = false;

        public float interactionRadius { get => m_interactionRadius; set => m_interactionRadius = value; }
        public float hologramSpinSpeed { get => m_hologramSpinSpeed; set => m_hologramSpinSpeed = value; }
        public bool enableHoloGlowLight { get => m_enableHoloGlowLight; set => m_enableHoloGlowLight = value; }


        // 3D Hologram visual references
        private Transform holoAsteroid;
        private Transform outerRadarRing;
        private Transform innerRadarRing;
        private Transform threatBlipsRoot;
        private Light holoGlowLight;

        // Runtime interaction & UI state
        private bool isPlayerInRange = false;
        private bool isModalOpen = false;
        private Transform cachedPlayerTransform;

        private GameObject promptPanel;
        private TextMeshProUGUI promptKeyTMP;
        private TextMeshProUGUI promptActionTMP;

        private GameObject modalPanel;
        private CanvasGroup modalCanvasGroup;
        private float modalFadeAlpha = 0f;
        private TextMeshProUGUI intelWaveTitleTMP;
        private TextMeshProUGUI intelHostilesTMP;
        private TextMeshProUGUI intelShieldTMP;
        private TextMeshProUGUI intelAlliesTMP;
        private TextMeshProUGUI intelScrapTMP;
        private Image[] btnBgImages = new Image[2];
        private Image[] btnBorderImages = new Image[2];
        private TextMeshProUGUI[] btnLabelTMPs = new TextMeshProUGUI[2];
        private int selectedBtnIdx = 0;
        private float lastNavTime = -10f;

        private static readonly Color CyanAccent = new Color(0.92f, 0.94f, 0.97f, 1.0f);
        private static readonly Color GoldAccent = new Color(0.92f, 0.94f, 0.97f, 1.0f);
        private static readonly Color DarkBackdrop = new Color(0.06f, 0.07f, 0.09f, 0.86f);
        private static readonly Color BtnNormal = new Color(0.11f, 0.12f, 0.15f, 0.82f);
        private static readonly Color BtnSelected = new Color(0.22f, 0.24f, 0.29f, 0.96f);

        public static bool IsOpen => Instance != null && Instance.isModalOpen;

        public static HoloTable EnsureInScene()
        {
            if (Instance != null) return Instance;

            HoloTable existing = FindAnyObjectByType<HoloTable>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            Vector3 spawnPos = new Vector3(1.2f, 0f, 3.5f);
            Quaternion spawnRot = Quaternion.identity;

            MovementInput player = FindAnyObjectByType<MovementInput>();
            if (player != null)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                // Place on front-left of player spawn (opposite PowerTerminal_Console on front-right)
                spawnPos = player.transform.position + fwd * 3.0f - right * 2.2f;

                if (Physics.Raycast(spawnPos + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    spawnPos = hit.point;
                }
            }

            GameObject tableObj = new GameObject("HoloTable_Tactical");
            tableObj.transform.position = spawnPos;
            tableObj.transform.rotation = spawnRot;

            HoloTable holo = tableObj.AddComponent<HoloTable>();
            return holo;
        }

        public static void CloseIfOpen()
        {
            if (Instance != null && Instance.isModalOpen)
            {
                Instance.CloseModal();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Build3DHologramVisuals();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            Animate3DHologram(Time.deltaTime);

            GameManager gm = GameManager.Instance;
            SpaceshipController ship = SpaceshipController.Instance;

            if (isModalOpen)
            {
                HandleModalInput();
                return;
            }

            bool canInteract = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsInDestructionSequence
                && !gm.IsUpgradeMenuOpen && (ship == null || !ship.isPiloting);

            if (!canInteract)
            {
                SetPromptVisible(false);
                isPlayerInRange = false;
                return;
            }

            if (cachedPlayerTransform == null)
            {
                if (ship != null && ship.characterPlayer != null)
                    cachedPlayerTransform = ship.characterPlayer.transform;
                else
                {
                    MovementInput mi = FindAnyObjectByType<MovementInput>();
                    if (mi != null) cachedPlayerTransform = mi.transform;
                }
            }

            bool nowInRange = cachedPlayerTransform != null
                && Vector3.Distance(transform.position, cachedPlayerTransform.position) <= interactionRadius;

            // Avoid conflicting with PowerTerminal prompt if player is closer to PowerTerminal
            if (nowInRange && PowerTerminalUI.IsOpen) nowInRange = false;

            isPlayerInRange = nowInRange;
            SetPromptVisible(isPlayerInRange);

            if (holoGlowLight != null)
            {
                holoGlowLight.enabled = enableHoloGlowLight;
                if (enableHoloGlowLight)
                {
                    float targetIntensity = isPlayerInRange ? 1.5f : 0.8f;
                    holoGlowLight.intensity = Mathf.Lerp(holoGlowLight.intensity, targetIntensity, Time.deltaTime * 6f);
                }
            }

            if (isPlayerInRange)
            {
                bool interactPressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                                    || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
                if (interactPressed)
                {
                    OpenModal();
                }
            }
        }

        private void Animate3DHologram(float dt)
        {
            if (holoAsteroid != null)
            {
                holoAsteroid.Rotate(new Vector3(8f, hologramSpinSpeed, 4f) * dt, Space.Self);
                Vector3 p = holoAsteroid.localPosition;
                p.y = 1.42f + Mathf.Sin(Time.time * 2.2f) * 0.05f;
                holoAsteroid.localPosition = p;
            }

            if (outerRadarRing != null)
                outerRadarRing.Rotate(Vector3.up, hologramSpinSpeed * 1.4f * dt, Space.Self);

            if (innerRadarRing != null)
                innerRadarRing.Rotate(Vector3.up, -hologramSpinSpeed * 2.0f * dt, Space.Self);

            if (threatBlipsRoot != null)
                threatBlipsRoot.Rotate(Vector3.up, -hologramSpinSpeed * 0.85f * dt, Space.Self);
        }

        private void OpenModal()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || isModalOpen) return;

            EnsureUI();
            if (modalPanel == null) return;

            isModalOpen = true;
            gm.IsUpgradeMenuOpen = true;
            selectedBtnIdx = gm.IsWaitingForNextWave ? 0 : 1;
            modalFadeAlpha = 0f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SetPromptVisible(false);
            modalPanel.SetActive(true);
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
            RefreshIntelContent();

            gm.PlayUISound(gm.modernWhooshSfx, 0.70f);
        }

        private void CloseModal()
        {
            if (!isModalOpen) return;
            isModalOpen = false;

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.IsUpgradeMenuOpen = false;
                gm.PlayUISound(gm.modernClickSfx, 0.7f);
            }

            if (modalPanel != null) modalPanel.SetActive(false);

            if (gm == null || (!gm.IsPaused && !gm.IsGameOver))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleModalInput()
        {
            if (modalCanvasGroup != null && modalFadeAlpha < 1f)
            {
                modalFadeAlpha = Mathf.MoveTowards(modalFadeAlpha, 1f, Time.unscaledDeltaTime * 7.5f);
                modalCanvasGroup.alpha = modalFadeAlpha;
            }

            bool closePressed = (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                             || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (closePressed)
            {
                CloseModal();
                return;
            }

            int dir = 0;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) dir = -1;
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) dir = 1;
            }
            if (dir == 0 && Gamepad.current != null && Time.unscaledTime - lastNavTime >= 0.22f)
            {
                float x = Gamepad.current.leftStick.x.ReadValue();
                if (Gamepad.current.dpad.left.wasPressedThisFrame || x < -0.55f) dir = -1;
                else if (Gamepad.current.dpad.right.wasPressedThisFrame || x > 0.55f) dir = 1;
            }

            if (dir != 0)
            {
                lastNavTime = Time.unscaledTime;
                selectedBtnIdx = (selectedBtnIdx + 1) % 2;
                if (GameManager.Instance != null) GameManager.Instance.PlayUISound(GameManager.Instance.modernHoverSfx, 0.55f);
                RefreshButtonVisuals();
            }

            bool confirm = (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                        || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (confirm)
            {
                ExecuteButton(selectedBtnIdx);
            }
        }

        private void ExecuteButton(int idx)
        {
            if (idx == 0)
            {
                GameManager gm = GameManager.Instance;
                if (gm != null && gm.IsWaitingForNextWave)
                {
                    CloseModal();
                    gm.TriggerImmediateNextWave();
                }
                return;
            }
            CloseModal();
        }

        private void RefreshIntelContent()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            int nextWave = gm.currentWave + 1;
            int waveTier = Mathf.Max(0, nextWave - 1);
            int nextHostiles = gm.GetNextWaveEnemyCap();
            float estEnemyHp = 135f + waveTier * 22f;
            float estEnemyDmg = 14f + Mathf.Min(16f, waveTier * 2.5f);

            int stationPct = Mathf.CeilToInt(Mathf.Clamp01(gm.stationCurrentHealth / Mathf.Max(1f, gm.stationMaxHealth)) * 100f);
            int allyCount = SpaceshipNPC.ActiveAllies.Count;

            if (intelWaveTitleTMP != null) intelWaveTitleTMP.text = $"WAVE {nextWave:00}";
            if (intelHostilesTMP != null) intelHostilesTMP.text = $"{nextHostiles} RAIDERS  ·  {estEnemyHp:0} HP  ·  {estEnemyDmg:0} DMG";
            if (intelShieldTMP != null)
            {
                intelShieldTMP.text = $"{stationPct}%";
                intelShieldTMP.color = stationPct < 35 ? SpaceUITheme.DangerCrimson : SpaceUITheme.SoftCyan;
            }
            if (intelAlliesTMP != null) intelAlliesTMP.text = $"{allyCount} ONLINE";
            if (intelScrapTMP != null) intelScrapTMP.text = $"{gm.CurrentScrap}";

            RefreshButtonVisuals();
        }

        private void RefreshButtonVisuals()
        {
            GameManager gm = GameManager.Instance;
            bool canLaunch = gm != null && gm.IsWaitingForNextWave;

            for (int i = 0; i < 2; i++)
            {
                bool sel = (i == selectedBtnIdx);
                if (btnBgImages[i] != null)
                    btnBgImages[i].color = sel ? SpaceUITheme.RowSelectedBg : SpaceUITheme.RowSurface;
                if (btnBorderImages[i] != null)
                    btnBorderImages[i].color = sel ? SpaceUITheme.HairlineActive : SpaceUITheme.HairlineBorder;

                if (btnLabelTMPs[i] != null)
                {
                    if (i == 0)
                    {
                        btnLabelTMPs[i].text = canLaunch ? "LAUNCH NEXT WAVE" : "WAVE IN PROGRESS";
                        btnLabelTMPs[i].color = canLaunch ? (sel ? SpaceUITheme.SoftCyan : SpaceUITheme.InkPrimary) : SpaceUITheme.InkMuted;
                    }
                    else
                    {
                        btnLabelTMPs[i].text = "CLOSE";
                        btnLabelTMPs[i].color = sel ? SpaceUITheme.InkPrimary : SpaceUITheme.InkSecondary;
                    }
                }
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (visible) EnsureUI();
            if (promptPanel != null && promptPanel.activeSelf != visible)
            {
                promptPanel.SetActive(visible);
            }
            if (visible && promptKeyTMP != null)
            {
                bool usingGamepad = Gamepad.current != null && SpaceshipController.Instance != null && SpaceshipController.Instance.isUsingGamepad;
                promptKeyTMP.text = usingGamepad ? "X" : "E";
            }
        }

        private void EnsureUI()
        {
            if (modalPanel != null && promptPanel != null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.HudCanvas == null) gm.EnsureHUDElements();
            if (gm.HudCanvas == null) return;

            Transform canvasRoot = gm.HudCanvas.transform;

            // 1. Clean Floating [E] Prompt
            Transform existingP = canvasRoot.Find("HoloTable_PromptPanel");
            if (existingP != null) Destroy(existingP.gameObject);

            promptPanel = SpaceUITheme.CreateFloatingPrompt(
                canvasRoot, "HoloTable_PromptPanel", "E", "TACTICAL HOLO-TABLE",
                new Vector2(0f, 118f), out promptKeyTMP, out promptActionTMP
            );
            promptPanel.SetActive(false);

            // 2. Clean Smoked-Glass Chamfered Tactical Intel Modal
            Transform existingM = canvasRoot.Find("HoloTable_IntelModal");
            if (existingM != null) Destroy(existingM.gameObject);

            modalPanel = new GameObject("HoloTable_IntelModal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            modalPanel.transform.SetParent(canvasRoot, false);
            RectTransform fullRect = modalPanel.GetComponent<RectTransform>();
            fullRect.anchorMin = Vector2.zero;
            fullRect.anchorMax = Vector2.one;
            fullRect.offsetMin = Vector2.zero;
            fullRect.offsetMax = Vector2.zero;
            modalPanel.GetComponent<Image>().color = new Color(0.015f, 0.022f, 0.038f, 0.62f);
            modalCanvasGroup = modalPanel.GetComponent<CanvasGroup>();

            GameObject window = SpaceUITheme.CreateChamferPanel(
                modalPanel.transform, "Window",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 344f),
                SpaceUITheme.ModalSurface, SpaceUITheme.HairlineBorder,
                out _, out _, usePill: false
            );

            SpaceUITheme.CreateHairline(
                window.transform, "TopAccent",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -1f), new Vector2(-42f, 2f),
                SpaceUITheme.SoftCyan
            );

            SpaceUITheme.CreateTMP(
                window.transform, "Eyebrow", "COMMAND DECK  ·  SECTOR TELEMETRY", 9.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.SoftCyan, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -20f), new Vector2(-60f, 16f), 8f, useHeaderFont: true
            );

            SpaceUITheme.CreateTMP(
                window.transform, "Title", "TACTICAL HOLO-TABLE", 20f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -38f), new Vector2(-60f, 28f), 4f, useHeaderFont: true
            );

            SpaceUITheme.CreateHairline(
                window.transform, "HeaderDiv",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -74f), new Vector2(-60f, 1f),
                SpaceUITheme.HairlineBorder
            );

            // Next Wave Forecast Card
            GameObject waveCard = SpaceUITheme.CreateChamferPanel(
                window.transform, "WaveCard",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -90f), new Vector2(500f, 68f),
                SpaceUITheme.RowSurface, SpaceUITheme.HairlineBorder,
                out _, out _, usePill: true
            );

            SpaceUITheme.CreateTMP(
                waveCard.transform, "WaveEyebrow", "INCOMING THREAT FORECAST", 9f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkMuted, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -10f), new Vector2(0f, 14f), 6f, useHeaderFont: true
            );

            intelWaveTitleTMP = SpaceUITheme.CreateTMP(
                waveCard.transform, "WaveTitle", "WAVE 01", 16f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.SoftCyan, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -8f), new Vector2(0f, 22f), 4f, useHeaderFont: true
            );

            intelHostilesTMP = SpaceUITheme.CreateTMP(
                waveCard.transform, "WaveHostiles", "2 RAIDERS  ·  135 HP  ·  14 DMG", 12f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 12f), new Vector2(-36f, 22f), 2f, useHeaderFont: false
            );

            // 3 Compact Stat Tiles (Station Shield | Ally Wingmen | Scrap)
            string[] tileLabels = { "STATION SHIELD", "ALLY WINGMEN", "SCRAP RESERVE" };
            TextMeshProUGUI[] tileVals = new TextMeshProUGUI[3];
            for (int t = 0; t < 3; t++)
            {
                float xOff = (t - 1) * 170f;
                GameObject tile = SpaceUITheme.CreateChamferPanel(
                    window.transform, $"StatTile_{t}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(xOff, -170f), new Vector2(160f, 66f),
                    SpaceUITheme.RowSurface, SpaceUITheme.HairlineBorder,
                    out _, out _, usePill: true
                );

                SpaceUITheme.CreateTMP(
                    tile.transform, "Label", tileLabels[t], 8.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                    SpaceUITheme.InkMuted, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f, -10f), new Vector2(-28f, 14f), 5f, useHeaderFont: true
                );

                tileVals[t] = SpaceUITheme.CreateTMP(
                    tile.transform, "Value", "--", 16f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                    SpaceUITheme.InkPrimary, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                    new Vector2(14f, 12f), new Vector2(-28f, 24f), 2f, useHeaderFont: true
                );
            }
            intelShieldTMP = tileVals[0];
            intelAlliesTMP = tileVals[1];
            intelScrapTMP = tileVals[2];

            // 2 Crisp Chamfered Bottom Action Buttons
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                GameObject btnObj = SpaceUITheme.CreateChamferPanel(
                    window.transform, $"ActionBtn_{i}",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(i == 0 ? -128f : 128f, 34f), new Vector2(244f, 44f),
                    SpaceUITheme.RowSurface, SpaceUITheme.HairlineBorder,
                    out btnBgImages[i], out btnBorderImages[i], usePill: true
                );

                Button btn = btnObj.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    selectedBtnIdx = idx;
                    ExecuteButton(idx);
                });

                EventTrigger trig = btnObj.AddComponent<EventTrigger>();
                EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ =>
                {
                    if (selectedBtnIdx != idx)
                    {
                        selectedBtnIdx = idx;
                        if (GameManager.Instance != null) GameManager.Instance.PlayUISound(GameManager.Instance.modernHoverSfx, 0.50f);
                        RefreshButtonVisuals();
                    }
                });
                trig.triggers.Add(enter);

                btnLabelTMPs[i] = SpaceUITheme.CreateTMP(
                    btnObj.transform, "Label", "", 12f, FontStyles.Bold, TextAlignmentOptions.Center,
                    SpaceUITheme.InkPrimary, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, Vector2.zero, 5f, useHeaderFont: true
                );
            }

            modalPanel.SetActive(false);
        }

        private void Build3DHologramVisuals()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material baseMat = urpLit != null ? new Material(urpLit) : null;
            if (baseMat != null)
            {
                baseMat.color = new Color(0.12f, 0.16f, 0.22f);
                baseMat.SetFloat("_Metallic", 0.7f);
                baseMat.SetFloat("_Smoothness", 0.55f);
            }

            Material holoCyanMat = urpLit != null ? new Material(urpLit) : null;
            if (holoCyanMat != null)
            {
                holoCyanMat.color = new Color(0.05f, 0.75f, 1.0f, 0.85f);
                holoCyanMat.EnableKeyword("_EMISSION");
                holoCyanMat.SetColor("_EmissionColor", new Color(0.0f, 1.4f, 1.8f));
            }

            Material threatRedMat = urpLit != null ? new Material(urpLit) : null;
            if (threatRedMat != null)
            {
                threatRedMat.color = new Color(1.0f, 0.18f, 0.22f);
                threatRedMat.EnableKeyword("_EMISSION");
                threatRedMat.SetColor("_EmissionColor", new Color(1.8f, 0.25f, 0.25f));
            }

            // Table Pedestal
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "HoloTable_Pedestal";
            pedestal.transform.SetParent(transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            pedestal.transform.localScale = new Vector3(1.15f, 0.48f, 1.15f);
            if (baseMat != null) pedestal.GetComponent<Renderer>().sharedMaterial = baseMat;

            // Glowing Emitter Surface
            GameObject emitter = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            emitter.name = "Holo_EmitterPad";
            emitter.transform.SetParent(transform, false);
            emitter.transform.localPosition = new Vector3(0f, 0.98f, 0f);
            emitter.transform.localScale = new Vector3(0.95f, 0.03f, 0.95f);
            Destroy(emitter.GetComponent<Collider>());
            if (holoCyanMat != null) emitter.GetComponent<Renderer>().sharedMaterial = holoCyanMat;

            // Floating Rotating Asteroid Miniature
            GameObject asteroidObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            asteroidObj.name = "Holo_Asteroid";
            asteroidObj.transform.SetParent(transform, false);
            asteroidObj.transform.localPosition = new Vector3(0f, 1.42f, 0f);
            asteroidObj.transform.localScale = new Vector3(0.42f, 0.36f, 0.40f);
            Destroy(asteroidObj.GetComponent<Collider>());
            if (holoCyanMat != null) asteroidObj.GetComponent<Renderer>().sharedMaterial = holoCyanMat;
            holoAsteroid = asteroidObj.transform;

            // Outer & Inner Radar Rings
            outerRadarRing = CreateRadarRing("Holo_OuterRing", 0.88f, 0.015f, new Vector3(0f, 1.42f, 0f), holoCyanMat);
            innerRadarRing = CreateRadarRing("Holo_InnerRing", 0.62f, 0.015f, new Vector3(0f, 1.42f, 0f), holoCyanMat);
            innerRadarRing.localRotation = Quaternion.Euler(18f, 0f, -14f);

            // Orbiting Red Threat Blips
            GameObject blipsObj = new GameObject("Holo_ThreatBlips");
            blipsObj.transform.SetParent(transform, false);
            blipsObj.transform.localPosition = new Vector3(0f, 1.42f, 0f);
            threatBlipsRoot = blipsObj.transform;

            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;
                GameObject blip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blip.name = $"ThreatBlip_{i}";
                blip.transform.SetParent(threatBlipsRoot, false);
                blip.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.42f, (i % 2 == 0 ? 0.12f : -0.08f), Mathf.Sin(ang) * 0.42f);
                blip.transform.localScale = Vector3.one * 0.065f;
                Destroy(blip.GetComponent<Collider>());
                if (threatRedMat != null) blip.GetComponent<Renderer>().sharedMaterial = threatRedMat;
            }

            // Dedicated Hologram Glow Light (Layer 0 only)
            GameObject lightObj = new GameObject("Holo_GlowLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            holoGlowLight = lightObj.AddComponent<Light>();
            holoGlowLight.type = LightType.Point;
            holoGlowLight.color = CyanAccent;
            holoGlowLight.range = 6.0f;
            holoGlowLight.intensity = enableHoloGlowLight ? 0.8f : 0f;
            holoGlowLight.enabled = enableHoloGlowLight;
            holoGlowLight.shadows = LightShadows.None;
            holoGlowLight.cullingMask = 1 << 0;
        }

        private Transform CreateRadarRing(string ringName, float diameter, float thickness, Vector3 localPos, Material mat)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = ringName;
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = localPos;
            ring.transform.localScale = new Vector3(diameter, thickness, diameter);
            Destroy(ring.GetComponent<Collider>());
            if (mat != null) ring.GetComponent<Renderer>().sharedMaterial = mat;
            return ring.transform;
        }

        private static Text CreateText(Transform parent, string name, Font font, string text, int size, FontStyle style, TextAnchor align, Color color, Vector2 pos, Vector2 delta)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = delta;

            Text txt = obj.GetComponent<Text>();
            if (font != null) txt.font = font;
            txt.text = text;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.0f, 0.8f, 1.0f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
