using SpaceDorr.Core;
using SpaceDorr.Spaceship;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceDorr.UI
{
    /// <summary>
    /// Clean No Man's Sky / Starfield-inspired Power Terminal UI for Space Dorr!:
    /// - Floating chamfered [E] keycap interaction prompt
    /// - Spacious smoked-glass chamfered modal with 5-segment upgrade pips, crisp Rubik TMP typography,
    ///   soft cyan focus accents, and smooth CanvasGroup fade-in.
    /// </summary>
    public class PowerTerminalUI : MonoBehaviour
    {
        public static PowerTerminalUI Instance { get; private set; }

        public const int StationRepairCost = 75;
        public const float StationRepairPercent = 0.15f;

        private GameObject promptPanel;
        private TextMeshProUGUI promptKeyTMP;
        private TextMeshProUGUI promptActionTMP;

        private GameObject modalPanel;
        private CanvasGroup modalCanvasGroup;
        private TextMeshProUGUI headerScrapTMP;
        private TextMeshProUGUI feedbackStatusTMP;
        private float feedbackClearTime = -1f;

        // 6 selectable rows: 0..3 = Ship Upgrades, 4 = Station Repair, 5 = Close
        private const int RowCount = 6;
        private Image[] rowBgImages = new Image[RowCount];
        private Image[] rowBorderImages = new Image[RowCount];
        private Image[] rowAccentBars = new Image[RowCount];
        private TextMeshProUGUI[] rowTitleTMPs = new TextMeshProUGUI[RowCount];
        private TextMeshProUGUI[] rowDetailTMPs = new TextMeshProUGUI[RowCount];
        private TextMeshProUGUI[] rowCostTMPs = new TextMeshProUGUI[RowCount];
        private Image[,] upgradePips = new Image[4, SpaceshipController.MaxUpgradeLevel];

        private int selectedIndex = 0;
        private float lastNavTime = -10f;
        private float modalFadeAlpha = 0f;

        private bool isOpen = false;
        private bool promptRequestedVisible = false;
        private string promptLabel = "POWER TERMINAL";

        public static bool IsOpen => Instance != null && Instance.isOpen;

        public static PowerTerminalUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            GameManager gm = GameManager.Instance;
            if (gm == null) return null;
            if (gm.HudCanvas == null) gm.EnsureHUDElements();
            if (gm.HudCanvas == null) return null;

            PowerTerminalUI existing = gm.HudCanvas.GetComponent<PowerTerminalUI>();
            if (existing != null)
            {
                Instance = existing;
                Instance.BuildUI(gm.HudCanvas.transform);
                return Instance;
            }

            Instance = gm.HudCanvas.gameObject.AddComponent<PowerTerminalUI>();
            Instance.BuildUI(gm.HudCanvas.transform);
            return Instance;
        }

        public static void SetPromptVisible(bool visible, string label = "POWER TERMINAL")
        {
            PowerTerminalUI ui = EnsureInstance();
            if (ui == null) return;
            ui.promptRequestedVisible = visible;
            ui.promptLabel = label;
            ui.RefreshPromptVisibility();
        }

        public static void Open()
        {
            PowerTerminalUI ui = EnsureInstance();
            if (ui == null) return;
            ui.OpenInternal();
        }

        public static void CloseIfOpen()
        {
            if (Instance != null && Instance.isOpen)
            {
                Instance.CloseInternal();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnScrapChanged += HandleScrapChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnScrapChanged -= HandleScrapChanged;
        }

        private void HandleScrapChanged(int _)
        {
            if (isOpen) RefreshAllRows();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OpenInternal()
        {
            if (isOpen) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver || gm.IsPaused) return;

            isOpen = true;
            gm.IsUpgradeMenuOpen = true;
            selectedIndex = 0;
            modalFadeAlpha = 0f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (modalPanel != null) modalPanel.SetActive(true);
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;

            RefreshPromptVisibility();
            RefreshAllRows();
            gm.PlayUISound(gm.modernWhooshSfx, 0.70f);
        }

        private void CloseInternal()
        {
            if (!isOpen) return;
            isOpen = false;

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.IsUpgradeMenuOpen = false;
                gm.PlayUISound(gm.modernClickSfx, 0.70f);
            }

            if (modalPanel != null) modalPanel.SetActive(false);

            if (gm == null || (!gm.IsPaused && !gm.IsGameOver))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            RefreshPromptVisibility();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            RefreshPromptVisibility();

            if (!isOpen) return;

            if (modalCanvasGroup != null && modalFadeAlpha < 1f)
            {
                modalFadeAlpha = Mathf.MoveTowards(modalFadeAlpha, 1f, Time.unscaledDeltaTime * 7.5f);
                modalCanvasGroup.alpha = modalFadeAlpha;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver || gm.IsPaused || (SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting))
            {
                CloseInternal();
                return;
            }

            if (feedbackClearTime > 0f && Time.unscaledTime >= feedbackClearTime)
            {
                feedbackClearTime = -1f;
                if (feedbackStatusTMP != null) feedbackStatusTMP.text = "";
            }

            HandleModalInput();
        }

        private void HandleModalInput()
        {
            bool closePressed = false;
            if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                closePressed = true;
            if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                closePressed = true;

            if (closePressed)
            {
                CloseInternal();
                return;
            }

            if (Time.unscaledTime - lastNavTime >= 0.16f)
            {
                int dir = 0;
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame) dir = 1;
                    else if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame) dir = -1;
                }
                if (Gamepad.current != null)
                {
                    if (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.ReadValue().y < -0.55f) dir = 1;
                    else if (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.ReadValue().y > 0.55f) dir = -1;
                }

                if (dir != 0)
                {
                    lastNavTime = Time.unscaledTime;
                    selectedIndex = (selectedIndex + dir + RowCount) % RowCount;
                    UpdateRowHighlights();
                    if (GameManager.Instance != null) GameManager.Instance.PlayUISound(GameManager.Instance.modernHoverSfx, 0.55f);
                }
            }

            bool confirmPressed = false;
            if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                confirmPressed = true;
            if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                confirmPressed = true;

            if (confirmPressed)
            {
                ExecuteRowAction(selectedIndex);
            }
        }

        private void ExecuteRowAction(int index)
        {
            GameManager gm = GameManager.Instance;
            SpaceshipController ship = SpaceshipController.Instance;
            if (gm == null) return;

            if (index >= 0 && index <= 3)
            {
                if (ship == null) return;
                SpaceshipController.ShipUpgradeType type = (SpaceshipController.ShipUpgradeType)index;
                int level = ship.GetUpgradeLevel(type);
                if (level >= SpaceshipController.MaxUpgradeLevel)
                {
                    ShowFeedback("SYSTEM AT MAXIMUM TIER", SpaceUITheme.InkSecondary);
                    return;
                }

                int cost = ship.GetUpgradeCost(type);
                if (!gm.TrySpendScrap(cost))
                {
                    ShowFeedback($"INSUFFICIENT SCRAP  ·  NEED {cost}", SpaceUITheme.DangerCrimson);
                    return;
                }

                ship.ApplyUpgrade(type);
                gm.PlayUISound(gm.modernClickSfx, 0.90f);
                ShowFeedback($"UPGRADE INSTALLED  ·  TIER {ship.GetUpgradeLevel(type)}", SpaceUITheme.SoftCyan);
                RefreshAllRows();
            }
            else if (index == 4)
            {
                if (gm.stationCurrentHealth >= gm.stationMaxHealth - 1f)
                {
                    ShowFeedback("STATION SHIELD ALREADY AT 100%", SpaceUITheme.InkSecondary);
                    return;
                }

                if (!gm.TrySpendScrap(StationRepairCost))
                {
                    ShowFeedback($"INSUFFICIENT SCRAP  ·  NEED {StationRepairCost}", SpaceUITheme.DangerCrimson);
                    return;
                }

                gm.RepairStationPercent(StationRepairPercent);
                gm.PlayUISound(gm.modernClickSfx, 0.90f);
                ShowFeedback("SHIELD RESTORED +15%", SpaceUITheme.SoftCyan);
                RefreshAllRows();
            }
            else if (index == 5)
            {
                CloseInternal();
            }
        }

        private void ShowFeedback(string message, Color color)
        {
            if (feedbackStatusTMP == null) return;
            feedbackStatusTMP.text = message;
            feedbackStatusTMP.color = color;
            feedbackClearTime = Time.unscaledTime + 2.4f;
        }

        private void RefreshPromptVisibility()
        {
            if (promptPanel == null) return;
            GameManager gm = GameManager.Instance;
            bool piloting = SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting;
            bool blocked = isOpen || piloting || (gm != null && (gm.IsPaused || gm.IsGameOver));
            bool shouldShow = promptRequestedVisible && !blocked;

            if (promptPanel.activeSelf != shouldShow)
            {
                promptPanel.SetActive(shouldShow);
            }

            if (shouldShow && promptKeyTMP != null && promptActionTMP != null)
            {
                bool isGamepad = SpaceshipController.Instance != null && SpaceshipController.Instance.isUsingGamepad;
                promptKeyTMP.text = isGamepad ? "X" : "E";
                promptActionTMP.text = promptLabel;
            }
        }

        private void RefreshAllRows()
        {
            GameManager gm = GameManager.Instance;
            SpaceshipController ship = SpaceshipController.Instance;
            int scrap = gm != null ? gm.CurrentScrap : 0;

            if (headerScrapTMP != null)
            {
                headerScrapTMP.text = $"{scrap}";
            }

            string[] upgradeNames = { "BLASTER CORE", "RAPID CAPACITOR", "AEGIS HULL", "HYPER THRUSTER" };

            for (int i = 0; i < 4; i++)
            {
                SpaceshipController.ShipUpgradeType type = (SpaceshipController.ShipUpgradeType)i;
                int lv = ship != null ? ship.GetUpgradeLevel(type) : 1;
                int cost = ship != null ? ship.GetUpgradeCost(type) : 60;
                bool isMax = lv >= SpaceshipController.MaxUpgradeLevel;
                bool canAfford = !isMax && scrap >= cost;

                if (rowTitleTMPs[i] != null)
                    rowTitleTMPs[i].text = upgradeNames[i];

                if (rowDetailTMPs[i] != null)
                    rowDetailTMPs[i].text = ship != null ? ship.GetUpgradeStatSummary(type) : "";

                if (rowCostTMPs[i] != null)
                {
                    rowCostTMPs[i].text = isMax ? "MAXED" : $"{cost} SCRAP";
                    rowCostTMPs[i].color = isMax ? SpaceUITheme.InkMuted : (canAfford ? SpaceUITheme.SoftCyan : SpaceUITheme.DangerCrimson);
                }

                for (int p = 0; p < SpaceshipController.MaxUpgradeLevel; p++)
                {
                    if (upgradePips[i, p] != null)
                    {
                        upgradePips[i, p].color = (p < lv) ? SpaceUITheme.SoftCyan : new Color(1f, 1f, 1f, 0.14f);
                    }
                }
            }

            // Row 4: Station Shield Repair
            float stationPct = gm != null ? (gm.stationCurrentHealth / Mathf.Max(1f, gm.stationMaxHealth)) * 100f : 100f;
            bool needsRepair = stationPct < 99.5f;
            bool canRepair = needsRepair && scrap >= StationRepairCost;

            if (rowTitleTMPs[4] != null)
                rowTitleTMPs[4].text = "STATION SHIELD REPAIR";
            if (rowDetailTMPs[4] != null)
                rowDetailTMPs[4].text = needsRepair
                    ? $"INTEGRITY {Mathf.RoundToInt(stationPct)}%  ->  {Mathf.Min(100, Mathf.RoundToInt(stationPct + 15f))}%"
                    : "INTEGRITY 100%  ·  OPTIMAL";
            if (rowCostTMPs[4] != null)
            {
                rowCostTMPs[4].text = needsRepair ? $"{StationRepairCost} SCRAP" : "FULL";
                rowCostTMPs[4].color = !needsRepair ? SpaceUITheme.InkMuted : (canRepair ? SpaceUITheme.SoftCyan : SpaceUITheme.DangerCrimson);
            }

            // Row 5: Exit
            if (rowTitleTMPs[5] != null) rowTitleTMPs[5].text = "EXIT TERMINAL";
            if (rowDetailTMPs[5] != null) rowDetailTMPs[5].text = "";
            if (rowCostTMPs[5] != null)
            {
                rowCostTMPs[5].text = "ESC";
                rowCostTMPs[5].color = SpaceUITheme.InkMuted;
            }

            UpdateRowHighlights();
        }

        private void UpdateRowHighlights()
        {
            for (int i = 0; i < RowCount; i++)
            {
                bool sel = (i == selectedIndex);
                if (rowBgImages[i] != null)
                    rowBgImages[i].color = sel ? SpaceUITheme.RowSelectedBg : SpaceUITheme.RowSurface;
                if (rowBorderImages[i] != null)
                    rowBorderImages[i].color = sel ? SpaceUITheme.HairlineActive : SpaceUITheme.HairlineBorder;
                if (rowAccentBars[i] != null)
                    rowAccentBars[i].color = sel ? SpaceUITheme.SoftCyan : Color.clear;
            }
        }

        private void BuildUI(Transform canvasRoot)
        {
            Transform oldPrompt = canvasRoot.Find("PowerTerminal_Prompt");
            if (oldPrompt != null) Destroy(oldPrompt.gameObject);
            Transform oldModal = canvasRoot.Find("PowerTerminal_Modal");
            if (oldModal != null) Destroy(oldModal.gameObject);

            // 1. Clean Floating [E] Prompt
            promptPanel = SpaceUITheme.CreateFloatingPrompt(
                canvasRoot, "PowerTerminal_Prompt", "E", "POWER TERMINAL",
                new Vector2(0f, 118f), out promptKeyTMP, out promptActionTMP
            );
            promptPanel.SetActive(false);

            // 2. Fullscreen Dimmer + Chamfered Smoked-Glass Modal
            modalPanel = new GameObject("PowerTerminal_Modal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            modalPanel.transform.SetParent(canvasRoot, false);
            RectTransform mRect = modalPanel.GetComponent<RectTransform>();
            mRect.anchorMin = Vector2.zero;
            mRect.anchorMax = Vector2.one;
            mRect.offsetMin = Vector2.zero;
            mRect.offsetMax = Vector2.zero;
            modalPanel.GetComponent<Image>().color = new Color(0.015f, 0.022f, 0.038f, 0.62f);
            modalCanvasGroup = modalPanel.GetComponent<CanvasGroup>();

            GameObject window = SpaceUITheme.CreateChamferPanel(
                modalPanel.transform, "Window",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 512f),
                SpaceUITheme.ModalSurface, SpaceUITheme.HairlineBorder,
                out _, out _, usePill: false
            );

            // Top 2px soft-cyan hairline signature accent
            SpaceUITheme.CreateHairline(
                window.transform, "TopAccent",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -1f), new Vector2(-42f, 2f),
                SpaceUITheme.SoftCyan
            );

            // Header Left: Eyebrow + Main Title
            SpaceUITheme.CreateTMP(
                window.transform, "Eyebrow", "ENGINEERING BAY  ·  INTERCEPTOR SYSTEMS", 9.5f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.SoftCyan, new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -20f), new Vector2(0f, 16f), 8f, useHeaderFont: true
            );

            SpaceUITheme.CreateTMP(
                window.transform, "Title", "POWER TERMINAL", 22f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(0.65f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -38f), new Vector2(0f, 30f), 4f, useHeaderFont: true
            );

            // Header Right: Clean Scrap Readout
            SpaceUITheme.CreateTMP(
                window.transform, "ScrapEyebrow", "AVAILABLE SCRAP", 9f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.InkMuted, new Vector2(0.65f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-32f, -22f), new Vector2(0f, 14f), 6f, useHeaderFont: true
            );

            headerScrapTMP = SpaceUITheme.CreateTMP(
                window.transform, "HeaderScrap", "100", 22f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.SoftCyan, new Vector2(0.65f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-32f, -38f), new Vector2(0f, 28f), 2f, useHeaderFont: true
            );

            SpaceUITheme.CreateHairline(
                window.transform, "HeaderDivider",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(-64f, 1f),
                SpaceUITheme.HairlineBorder
            );

            // 6 Spacious Rows
            float startY = -94f;
            float rowHeight = 56f;
            float rowGap = 8f;

            for (int i = 0; i < RowCount; i++)
            {
                float yPos = startY - i * (rowHeight + rowGap);
                float h = (i == 5) ? 42f : rowHeight;
                if (i == 5) yPos -= 4f;

                GameObject row = SpaceUITheme.CreateChamferPanel(
                    window.transform, $"Row_{i}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, yPos), new Vector2(656f, h),
                    SpaceUITheme.RowSurface, SpaceUITheme.HairlineBorder,
                    out rowBgImages[i], out rowBorderImages[i], usePill: true
                );

                // Left active indicator bar
                rowAccentBars[i] = SpaceUITheme.CreateHairline(
                    row.transform, "ActiveBar",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(2f, 0f), new Vector2(3f, h - 14f),
                    Color.clear
                );

                if (i < 4)
                {
                    rowTitleTMPs[i] = SpaceUITheme.CreateTMP(
                        row.transform, "Title", "", 13f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                        SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                        new Vector2(20f, -9f), new Vector2(0f, 20f), 4f, useHeaderFont: true
                    );

                    // 5-Segment Level Pips directly beneath title
                    for (int p = 0; p < SpaceshipController.MaxUpgradeLevel; p++)
                    {
                        GameObject pip = new GameObject($"Pip_{p}", typeof(RectTransform), typeof(Image));
                        pip.transform.SetParent(row.transform, false);
                        RectTransform pRect = pip.GetComponent<RectTransform>();
                        pRect.anchorMin = new Vector2(0f, 0f);
                        pRect.anchorMax = new Vector2(0f, 0f);
                        pRect.pivot = new Vector2(0f, 0f);
                        pRect.anchoredPosition = new Vector2(20f + p * 26f, 10f);
                        pRect.sizeDelta = new Vector2(21f, 5f);
                        Image pImg = pip.GetComponent<Image>();
                        pImg.sprite = SpaceUITheme.ThinBarSprite;
                        pImg.type = Image.Type.Sliced;
                        pImg.color = SpaceUITheme.SoftCyan;
                        pImg.raycastTarget = false;
                        upgradePips[i, p] = pImg;
                    }

                    rowDetailTMPs[i] = SpaceUITheme.CreateTMP(
                        row.transform, "Detail", "", 11.5f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft,
                        SpaceUITheme.InkSecondary, new Vector2(0.38f, 0f), new Vector2(0.76f, 1f), new Vector2(0f, 0.5f),
                        Vector2.zero, Vector2.zero, 1f, useHeaderFont: false
                    );
                }
                else if (i == 4)
                {
                    rowTitleTMPs[i] = SpaceUITheme.CreateTMP(
                        row.transform, "Title", "", 13f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                        SpaceUITheme.InkPrimary, new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, 1f),
                        new Vector2(20f, -9f), new Vector2(0f, 20f), 4f, useHeaderFont: true
                    );
                    rowDetailTMPs[i] = SpaceUITheme.CreateTMP(
                        row.transform, "Detail", "", 11f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft,
                        SpaceUITheme.InkSecondary, new Vector2(0f, 0f), new Vector2(0.72f, 0f), new Vector2(0f, 0f),
                        new Vector2(20f, 9f), new Vector2(0f, 16f), 2f, useHeaderFont: false
                    );
                }
                else
                {
                    rowTitleTMPs[i] = SpaceUITheme.CreateTMP(
                        row.transform, "Title", "EXIT TERMINAL", 12f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                        SpaceUITheme.InkSecondary, new Vector2(0f, 0f), new Vector2(0.7f, 1f), new Vector2(0f, 0.5f),
                        new Vector2(20f, 0f), Vector2.zero, 5f, useHeaderFont: true
                    );
                    rowDetailTMPs[i] = null;
                }

                rowCostTMPs[i] = SpaceUITheme.CreateTMP(
                    row.transform, "Cost", "", 12.5f, FontStyles.Bold, TextAlignmentOptions.MidlineRight,
                    SpaceUITheme.SoftCyan, new Vector2(0.72f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                    new Vector2(-20f, 0f), Vector2.zero, 3f, useHeaderFont: true
                );

                int capturedIdx = i;
                Button btn = row.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    selectedIndex = capturedIdx;
                    UpdateRowHighlights();
                    ExecuteRowAction(capturedIdx);
                });

                EventTrigger trigger = row.AddComponent<EventTrigger>();
                EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enterEntry.callback.AddListener(_ =>
                {
                    if (selectedIndex != capturedIdx)
                    {
                        selectedIndex = capturedIdx;
                        UpdateRowHighlights();
                        if (GameManager.Instance != null) GameManager.Instance.PlayUISound(GameManager.Instance.modernHoverSfx, 0.50f);
                    }
                });
                trigger.triggers.Add(enterEntry);
            }

            // Feedback line & Minimalist Footer
            feedbackStatusTMP = SpaceUITheme.CreateTMP(
                window.transform, "Feedback", "", 11f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
                SpaceUITheme.SoftCyan, new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0f, 0f),
                new Vector2(32f, 14f), new Vector2(0f, 20f), 4f, useHeaderFont: true
            );

            SpaceUITheme.CreateTMP(
                window.transform, "FooterHint", "[W/S] SELECT   ·   [ENTER] INSTALL   ·   [ESC] CLOSE", 9.5f, FontStyles.Normal, TextAlignmentOptions.MidlineRight,
                SpaceUITheme.InkMuted, new Vector2(0.45f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-32f, 14f), new Vector2(0f, 20f), 4f, useHeaderFont: true
            );

            modalPanel.SetActive(false);
        }
    }
}
