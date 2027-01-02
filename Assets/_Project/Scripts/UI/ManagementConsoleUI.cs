using System.Collections.Generic;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Player;
using SpaceDorr.Power;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceDorr.UI
{
    /// <summary>
    /// Konsol Manajemen diegetic bergaya Semiotic Retro-Alien (World-Space pada layar CRT 3D).
    /// - Navigasi: Left Vertical Icon Rail (BASE, TRADE, RIGS, TECH) + slim Top Icon Strip.
    /// - Icon-First Ultra Clean: tanpa judul OS berlebih, tanpa (1x1)/(2x2), tanpa kotak berlapis.
    /// - Mendukung kamera zoom-to-screen, standby screen, boot flash CRT, mouse, &amp; gamepad.
    /// </summary>
    public partial class ManagementConsoleUI : MonoBehaviour
    {
        public static ManagementConsoleUI Instance { get; private set; }
        public static bool IsAnyOpen { get; private set; }

        private const int k_TabCount = 5;
        private const float k_CanvasWidth = 1360f;
        private const float k_CanvasHeight = 854f;
        private const float k_WorldScale = 0.000625f;
        private const float k_BootDuration = 0.22f;
        private const float k_TargetZoomFov = 44f;
        private const float k_RailWidth = 148f;
        private const float k_TopBarHeight = 80f;

        private static readonly Vector3 k_LocalScreenCenter = new Vector3(0f, 1.430f, 0.228f);
        private static readonly Vector3 k_LocalScreenEuler = new Vector3(5f, 180f, 0f);
        private static readonly Vector3 k_LocalCamPos = k_LocalScreenCenter + Quaternion.Euler(k_LocalScreenEuler) * new Vector3(0f, 0f, -0.96f);

        private static readonly string[] s_tabLabels = { "BASE", "TRADE", "RIGS", "ZONES", "TECH" };
        private static readonly string[] s_tabIcons  = { "icon_overview", "icon_market", "icon_drill", "icon_lock", "icon_upgrade" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            IsAnyOpen = false;
            Instance = null;
        }

        [Header("Referensi Terminal Fisik")]
        [SerializeField] private Transform m_terminalTransform;

        private GameObject m_canvasObj;
        private Canvas m_canvas;
        private bool m_isWorldSpaceMode;

        // Standby vs Active screen
        private GameObject m_standbyRoot;
        private GameObject m_activeRoot;
        private CanvasGroup m_activeCanvasGroup;
        private RectTransform m_bootFlashRect;
        private Image m_bootFlashImage;
        private float m_bootElapsed = 1f;

        // Standby widgets
        private Image m_standbyEmblem;
        private TextMeshProUGUI m_standbyCreditsText;
        private TextMeshProUGUI m_standbyOreText;
        private TextMeshProUGUI m_standbyPowerText;
        private Image[] m_standbyStorageSegs;
        private Image m_standbyPromptBg;
        private TextMeshProUGUI m_standbyPromptText;

        // Top Bar Icon+Number readouts
        private TextMeshProUGUI m_topCreditsText;
        private TextMeshProUGUI m_topOreText;
        private TextMeshProUGUI m_topPowerText;
        private Image m_topOreIcon;
        private Image m_topPowerIcon;
        private GameObject m_topStatusPillObj;
        private Image m_topStatusPillBg;
        private TextMeshProUGUI m_topStatusPillText;

        // Left Icon Rail Tabs
        private readonly Button[] m_tabButtons = new Button[k_TabCount];
        private readonly Image[] m_tabBgImages = new Image[k_TabCount];
        private readonly Image[] m_tabIconImages = new Image[k_TabCount];
        private readonly TextMeshProUGUI[] m_tabTexts = new TextMeshProUGUI[k_TabCount];
        private readonly GameObject[] m_tabIndicators = new GameObject[k_TabCount];
        private readonly GameObject[] m_tabPages = new GameObject[k_TabCount];
        private Button m_closeButton;
        private TextMeshProUGUI m_railHintTopText;
        private TextMeshProUGUI m_railHintBotText;
        private int m_activeTab;

        // Gamepad focus navigation
        private readonly List<Button> m_activeNavButtons = new List<Button>();
        private GameObject m_focusRingObj;
        private Image m_focusRingImage;
        private Button m_activeFocusButton;
        private float m_nextNavRepeatTime;
        private bool m_wasGamepadStickActive;
        private float m_ignoreInputUntilTime;
        private float m_nextRefreshTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsAnyOpen = false;
            ResolveTerminalTransform();
            BuildCanvasAndScreens();
            SetConsoleActive(false, playAudio: false, triggerCamera: false);
            RefreshAll();
        }

        private void Start()
        {
            if (!m_isWorldSpaceMode)
            {
                ResolveTerminalTransform();
                if (m_terminalTransform != null)
                {
                    AttachCanvasToTerminal();
                }
            }
            RefreshAll();
        }

        private void OnEnable()
        {
            GameEvents.OnCreditsChanged += HandleCreditsChanged;
            GameEvents.OnMineralsChanged += HandleMineralsChanged;
            GameEvents.OnStorageFullStateChanged += HandleStorageFullChanged;
            GameEvents.OnPowerGridUpdated += HandlePowerGridUpdated;
            GameEvents.OnFacilityStateChanged += HandleFacilityStateChanged;
            GameEvents.OnZoneUnlocked += HandleZoneUnlocked;
            GameEvents.OnExcavationProgress += HandleExcavationProgress;
            InputDeviceTracker.OnDeviceChanged += HandleInputDeviceChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCreditsChanged -= HandleCreditsChanged;
            GameEvents.OnMineralsChanged -= HandleMineralsChanged;
            GameEvents.OnStorageFullStateChanged -= HandleStorageFullChanged;
            GameEvents.OnPowerGridUpdated -= HandlePowerGridUpdated;
            GameEvents.OnFacilityStateChanged -= HandleFacilityStateChanged;
            GameEvents.OnZoneUnlocked -= HandleZoneUnlocked;
            GameEvents.OnExcavationProgress -= HandleExcavationProgress;
            InputDeviceTracker.OnDeviceChanged -= HandleInputDeviceChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                IsAnyOpen = false;
            }
        }

        private void Update()
        {
            InputDeviceTracker.Poll();

            if (m_canvas != null && m_isWorldSpaceMode && m_canvas.worldCamera == null)
            {
                m_canvas.worldCamera = Camera.main;
            }

            if (IsAnyOpen)
            {
                UpdateBootFlash();
                HandleConsoleInputs();
                if (m_focusRingImage != null && m_focusRingObj != null && m_focusRingObj.activeSelf)
                {
                    float alpha = 0.80f + 0.20f * (Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f);
                    m_focusRingImage.color = new Color(1f, 1f, 1f, alpha);
                }
            }
            else if (m_standbyPromptBg != null && m_standbyPromptText != null)
            {
                bool pulse = Mathf.FloorToInt(Time.unscaledTime * 2.0f) % 2 == 0;
                m_standbyPromptBg.color = pulse ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.AmberDim;
                m_standbyPromptText.color = pulse ? RetroTerminalVisuals.DarkInk : RetroTerminalVisuals.Amber;
            }

            if (Time.unscaledTime >= m_nextRefreshTime)
            {
                m_nextRefreshTime = Time.unscaledTime + (IsAnyOpen ? 0.18f : 0.35f);
                RefreshAll();
            }
        }

        public void Open()
        {
            if (!m_isWorldSpaceMode)
            {
                ResolveTerminalTransform();
                if (m_terminalTransform != null)
                {
                    AttachCanvasToTerminal();
                }
            }

            RebuildFacilityRows();
            RebuildZoneRows();
            CloseConfirmModal();
            m_activeTab = Mathf.Clamp(m_activeTab, 0, k_TabCount - 1);
            SetConsoleActive(true, playAudio: true, triggerCamera: true);
            SelectTab(m_activeTab, playAudio: false);
            RefreshAll();

            m_bootElapsed = 0f;
            m_wasGamepadStickActive = true;
            m_ignoreInputUntilTime = Time.unscaledTime + 0.18f;
            UpdateFocusRing();
        }

        public void Close()
        {
            if (!IsAnyOpen) return;
            SetConsoleActive(false, playAudio: true, triggerCamera: true);
            RefreshAll();
        }

        public void Toggle()
        {
            if (IsAnyOpen) Close();
            else Open();
        }

        private void ResolveTerminalTransform()
        {
            if (m_terminalTransform != null) return;
            GameObject found = GameObject.Find("Physical_ManagementTerminal");
            if (found != null)
            {
                m_terminalTransform = found.transform;
            }
        }

        private void SetConsoleActive(bool active, bool playAudio, bool triggerCamera)
        {
            IsAnyOpen = active;

            if (m_standbyRoot != null) m_standbyRoot.SetActive(m_isWorldSpaceMode && !active);
            if (m_activeRoot != null) m_activeRoot.SetActive(active);
            if (m_canvasObj != null && !m_isWorldSpaceMode) m_canvasObj.SetActive(active);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            Cursor.lockState = active ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = active;

            if (triggerCamera && ThirdPersonCamera.ActiveInstance != null)
            {
                if (active && m_terminalTransform != null)
                {
                    ThirdPersonCamera.ActiveInstance.EnterTerminalFocus(
                        m_terminalTransform,
                        k_LocalScreenCenter,
                        k_LocalCamPos,
                        k_TargetZoomFov);
                }
                else if (!active)
                {
                    ThirdPersonCamera.ActiveInstance.ExitTerminalFocus();
                }
            }

            if (playAudio)
            {
                if (active) RetroTerminalVisuals.PlayBoot();
                else RetroTerminalVisuals.PlayClose();
            }
        }

        private void UpdateBootFlash()
        {
            if (m_bootElapsed >= k_BootDuration) return;

            m_bootElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(m_bootElapsed / k_BootDuration);

            if (m_activeCanvasGroup != null)
            {
                m_activeCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.72f));
            }

            if (m_bootFlashRect != null && m_bootFlashImage != null)
            {
                if (t < 1f)
                {
                    m_bootFlashImage.gameObject.SetActive(true);
                    float expand = Mathf.SmoothStep(0.02f, 1.06f, t);
                    float fade = (1f - t) * (1f - t) * 0.85f;
                    m_bootFlashRect.localScale = new Vector3(1f, expand, 1f);
                    m_bootFlashImage.color = new Color(
                        RetroTerminalVisuals.Teal.r,
                        RetroTerminalVisuals.Teal.g,
                        RetroTerminalVisuals.Teal.b,
                        fade);
                }
                else
                {
                    m_bootFlashImage.gameObject.SetActive(false);
                }
            }
        }

        private void HandleConsoleInputs()
        {
            if (Time.unscaledTime < m_ignoreInputUntilTime) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (IsConfirmModalOpen)
                {
                    if (kb.escapeKey.wasPressedThisFrame) { CloseConfirmModal(); return; }
                }
                else
                {
                    if (kb.qKey.wasPressedThisFrame) { StepTab(-1); return; }
                    if (kb.eKey.wasPressedThisFrame) { StepTab(1); return; }
                    if (kb.digit1Key.wasPressedThisFrame) { SelectTab(0, true); return; }
                    if (kb.digit2Key.wasPressedThisFrame) { SelectTab(1, true); return; }
                    if (kb.digit3Key.wasPressedThisFrame) { SelectTab(2, true); return; }
                    if (kb.digit4Key.wasPressedThisFrame) { SelectTab(3, true); return; }
                    if (kb.digit5Key.wasPressedThisFrame) { SelectTab(4, true); return; }
                }
            }

            Gamepad pad = InputDeviceTracker.GetActiveGamepad();
            if (pad == null) return;

            if (pad.buttonEast.wasPressedThisFrame)
            {
                if (IsConfirmModalOpen) CloseConfirmModal();
                else Close();
                return;
            }

            if (!IsConfirmModalOpen)
            {
                if (pad.leftShoulder.wasPressedThisFrame) { StepTab(-1); return; }
                if (pad.rightShoulder.wasPressedThisFrame) { StepTab(1); return; }
            }

            Vector2 dpad = pad.dpad.ReadValue();
            Vector2 stick = pad.leftStick.ReadValue();
            Vector2 move = dpad.sqrMagnitude > 0.25f ? dpad : stick;

            bool stickActive = move.sqrMagnitude > 0.20f;
            if (stickActive)
            {
                bool canRepeat = !m_wasGamepadStickActive || Time.unscaledTime >= m_nextNavRepeatTime;
                if (canRepeat)
                {
                    m_nextNavRepeatTime = Time.unscaledTime + (m_wasGamepadStickActive ? 0.15f : 0.28f);
                    Vector2 navDir;
                    if (Mathf.Abs(move.y) >= Mathf.Abs(move.x))
                    {
                        navDir = move.y > 0f ? Vector2.up : Vector2.down;
                    }
                    else
                    {
                        navDir = move.x > 0f ? Vector2.right : Vector2.left;
                    }
                    NavigateDirection(navDir);
                    RetroTerminalVisuals.PlayTick();
                    UpdateFocusRing();
                }
            }
            m_wasGamepadStickActive = stickActive;

            if (pad.buttonSouth.wasPressedThisFrame)
            {
                Button btn = GetActiveNavButton();
                if (btn != null && btn.interactable)
                {
                    btn.onClick.Invoke();
                    EnsureValidFocus();
                    UpdateFocusRing();
                }
                else
                {
                    RetroTerminalVisuals.PlayDenied();
                }
            }
        }

        private void StepTab(int delta)
        {
            SelectTab((m_activeTab + delta + k_TabCount) % k_TabCount, playAudio: true);
        }

        private void SelectTab(int tabIndex, bool playAudio, bool focusContent = true)
        {
            m_activeTab = Mathf.Clamp(tabIndex, 0, k_TabCount - 1);

            for (int i = 0; i < k_TabCount; i++)
            {
                bool isActive = i == m_activeTab;
                if (m_tabPages[i] != null) m_tabPages[i].SetActive(isActive);
                if (m_tabIndicators[i] != null) m_tabIndicators[i].SetActive(isActive);

                if (m_tabBgImages[i] != null)
                {
                    m_tabBgImages[i].color = isActive ? RetroTerminalVisuals.Amber : RetroTerminalVisuals.TileSurface;
                }
                if (m_tabIconImages[i] != null)
                {
                    m_tabIconImages[i].color = isActive ? RetroTerminalVisuals.DarkInk : RetroTerminalVisuals.CreamInk;
                }
                if (m_tabTexts[i] != null)
                {
                    m_tabTexts[i].color = isActive ? RetroTerminalVisuals.DarkInk : RetroTerminalVisuals.MutedInk;
                }
            }

            if (m_activeTab == 2)
            {
                RebuildFacilityRows();
            }
            else if (m_activeTab == 3)
            {
                RebuildZoneRows();
            }

            RebuildActiveNavList();
            if (focusContent)
            {
                m_activeFocusButton = FindFirstInteractableButton(m_activeNavButtons);
            }
            else
            {
                m_activeFocusButton = m_tabButtons[m_activeTab];
            }

            EnsureValidFocus();
            UpdateFocusRing();

            if (playAudio) RetroTerminalVisuals.PlayTabSwitch();
        }

        private void NavigateDirection(Vector2 dir)
        {
            EnsureValidFocus();
            if (m_activeFocusButton == null) return;

            // Modal konfirmasi aktif: batasi navigasi hanya di tombol YES / NO
            if (IsConfirmModalOpen)
            {
                if (dir.x < -0.5f && m_confirmYesBtn != null) m_activeFocusButton = m_confirmYesBtn;
                else if (dir.x > 0.5f && m_confirmNoBtn != null) m_activeFocusButton = m_confirmNoBtn;
                return;
            }

            // 1. Jika fokus sedang berada di Sidebar Rail kiri
            int sidebarIdx = GetSidebarButtonIndex(m_activeFocusButton);
            if (sidebarIdx >= 0)
            {
                if (dir.y > 0.5f)
                {
                    int prev = (sidebarIdx - 1 + k_TabCount) % k_TabCount;
                    SelectTab(prev, playAudio: true, focusContent: false);
                }
                else if (dir.y < -0.5f)
                {
                    int next = (sidebarIdx + 1) % k_TabCount;
                    SelectTab(next, playAudio: true, focusContent: false);
                }
                else if (dir.x > 0.5f)
                {
                    Button firstContent = FindEdgeInteractableButton(m_activeNavButtons, preferLeft: true, preferTop: false);
                    if (firstContent != null) m_activeFocusButton = firstContent;
                    else if (m_closeButton != null && m_closeButton.interactable) m_activeFocusButton = m_closeButton;
                }
                return;
            }

            // 2. Jika fokus sedang berada di tombol Close (X) di kanan atas
            if (m_activeFocusButton == m_closeButton)
            {
                if (dir.y < -0.5f)
                {
                    Button topBtn = FindEdgeInteractableButton(m_activeNavButtons, preferLeft: false, preferTop: true);
                    m_activeFocusButton = topBtn != null ? topBtn : m_tabButtons[m_activeTab];
                }
                else if (dir.x < -0.5f)
                {
                    Button topBtn = FindEdgeInteractableButton(m_activeNavButtons, preferLeft: false, preferTop: true);
                    m_activeFocusButton = topBtn != null ? topBtn : m_tabButtons[m_activeTab];
                }
                return;
            }

            // 3. Fokus di dalam area konten: cari tetangga 2D terdekat searah input
            Button best = FindSpatialNeighbor(m_activeFocusButton, dir, includeClose: dir.y > 0.5f);
            if (best != null)
            {
                m_activeFocusButton = best;
                return;
            }

            // Mentok ke kiri -> masuk mulus ke Sidebar Rail!
            if (dir.x < -0.5f && m_tabButtons[m_activeTab] != null)
            {
                m_activeFocusButton = m_tabButtons[m_activeTab];
                return;
            }

            // Mentok ke atas -> lompat ke tombol Close (X)
            if (dir.y > 0.5f && m_closeButton != null && m_closeButton.interactable)
            {
                m_activeFocusButton = m_closeButton;
            }
        }

        private int GetSidebarButtonIndex(Button btn)
        {
            if (btn == null) return -1;
            for (int i = 0; i < k_TabCount; i++)
            {
                if (m_tabButtons[i] == btn) return i;
            }
            return -1;
        }

        private Button FindSpatialNeighbor(Button origin, Vector2 dir, bool includeClose)
        {
            Vector2 originPos = GetCanvasLocalPos(origin);
            Button best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < m_activeNavButtons.Count; i++)
            {
                EvaluateNeighborCandidate(m_activeNavButtons[i], origin, originPos, dir, ref best, ref bestScore);
            }

            if (includeClose && m_closeButton != null)
            {
                EvaluateNeighborCandidate(m_closeButton, origin, originPos, dir, ref best, ref bestScore);
            }

            return best;
        }

        private void EvaluateNeighborCandidate(Button candidate, Button origin, Vector2 originPos, Vector2 dir, ref Button best, ref float bestScore)
        {
            if (candidate == null || candidate == origin || !candidate.interactable || !candidate.gameObject.activeInHierarchy) return;

            Vector2 delta = GetCanvasLocalPos(candidate) - originPos;
            float along = Vector2.Dot(delta, dir);
            if (along <= 12f) return;

            float perp = Mathf.Abs(delta.x * dir.y - delta.y * dir.x);
            float score = along + perp * 2.2f;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        private Vector2 GetCanvasLocalPos(Button btn)
        {
            if (m_canvasObj == null || btn == null) return Vector2.zero;
            Vector3 local = m_canvasObj.transform.InverseTransformPoint(btn.transform.position);
            return new Vector2(local.x, local.y);
        }

        private static Button FindFirstInteractableButton(List<Button> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Button b = list[i];
                if (b != null && b.interactable && b.gameObject.activeInHierarchy) return b;
            }
            return null;
        }

        private Button FindEdgeInteractableButton(List<Button> list, bool preferLeft, bool preferTop)
        {
            Button best = null;
            float bestMetric = float.MinValue;
            for (int i = 0; i < list.Count; i++)
            {
                Button b = list[i];
                if (b == null || !b.interactable || !b.gameObject.activeInHierarchy) continue;
                Vector2 pos = GetCanvasLocalPos(b);
                float metric = (preferLeft ? -pos.x : pos.x) + (preferTop ? pos.y * 1.5f : 0f);
                if (metric > bestMetric)
                {
                    bestMetric = metric;
                    best = b;
                }
            }
            return best;
        }

        private Button GetActiveNavButton()
        {
            return m_activeFocusButton;
        }

        private void EnsureValidFocus()
        {
            if (m_activeFocusButton != null && m_activeFocusButton.interactable && m_activeFocusButton.gameObject.activeInHierarchy)
            {
                return;
            }

            Button fallback = FindFirstInteractableButton(m_activeNavButtons);
            if (fallback != null)
            {
                m_activeFocusButton = fallback;
                return;
            }

            m_activeFocusButton = m_tabButtons[m_activeTab];
        }

        private void UpdateFocusRing()
        {
            if (m_focusRingObj == null) return;

            Button activeBtn = GetActiveNavButton();
            if (!IsAnyOpen || activeBtn == null || !activeBtn.gameObject.activeInHierarchy)
            {
                m_focusRingObj.SetActive(false);
                return;
            }

            m_focusRingObj.transform.SetParent(activeBtn.transform, false);
            RectTransform rt = m_focusRingObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-6f, -6f);
            rt.offsetMax = new Vector2(6f, 6f);
            m_focusRingObj.transform.SetAsLastSibling();
            m_focusRingObj.SetActive(true);
        }

        private void BuildCanvasAndScreens()
        {
            m_canvasObj = new GameObject("ManagementConsole_CRT_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            m_canvas = m_canvasObj.GetComponent<Canvas>();
            m_canvas.sortingOrder = 60;

            CanvasScaler scaler = m_canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (m_terminalTransform != null)
            {
                AttachCanvasToTerminal();
            }
            else
            {
                ConfigureFallbackScreenSpace();
            }

            // Deep CRT glass base
            Image glassBg = CreatePanel(m_canvasObj.transform, "CRT_GlassBg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, RetroTerminalVisuals.CrtGlass);
            glassBg.raycastTarget = true;

            BuildStandbyScreen(m_canvasObj.transform);

            // Active console shell: Left Vertical Icon Rail + Slim Top Strip + Open Canvas
            m_activeRoot = CreateRect(m_canvasObj.transform, "ActiveConsoleRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m_activeCanvasGroup = m_activeRoot.AddComponent<CanvasGroup>();

            BuildLeftIconRail(m_activeRoot.transform);
            BuildTopStrip(m_activeRoot.transform);

            // Open main content host (zero outer card box, generous breathing room)
            GameObject pageHost = CreateRect(
                m_activeRoot.transform,
                "PageHost",
                Vector2.zero,
                Vector2.one,
                new Vector2(k_RailWidth + 36f, 34f),
                new Vector2(-36f, -(k_TopBarHeight + 28f)));

            m_tabPages[0] = BuildOverviewTab(pageHost.transform);
            m_tabPages[1] = BuildMarketTab(pageHost.transform);
            m_tabPages[2] = BuildFacilitiesTab(pageHost.transform);
            m_tabPages[3] = BuildZonesTab(pageHost.transform);
            m_tabPages[4] = BuildUpgradesTab(pageHost.transform);

            BuildConfirmModal(m_activeRoot.transform);

            // Subtle scanlines + soft vignette
            Image scanlines = CreatePanel(m_canvasObj.transform, "CRT_Scanlines", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            scanlines.sprite = RetroTerminalVisuals.ScanlineSprite;
            scanlines.type = Image.Type.Tiled;
            scanlines.pixelsPerUnitMultiplier = 2.0f;
            scanlines.raycastTarget = false;

            Image vignette = CreatePanel(m_canvasObj.transform, "CRT_Vignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            vignette.sprite = RetroTerminalVisuals.VignetteSprite;
            vignette.raycastTarget = false;

            // Boot flash overlay
            GameObject flashObj = CreateRect(m_canvasObj.transform, "CRT_BootFlash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            m_bootFlashRect = flashObj.GetComponent<RectTransform>();
            m_bootFlashImage = flashObj.AddComponent<Image>();
            m_bootFlashImage.color = Color.clear;
            m_bootFlashImage.raycastTarget = false;
            flashObj.SetActive(false);

            // Clean rounded focus outline (ignoreLayout wajib agar tidak diciutkan oleh HorizontalLayoutGroup pada tombol)
            m_focusRingObj = new GameObject("CRT_FocusRing", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            m_focusRingObj.transform.SetParent(m_canvasObj.transform, false);
            LayoutElement ringLayout = m_focusRingObj.GetComponent<LayoutElement>();
            ringLayout.ignoreLayout = true;
            m_focusRingImage = m_focusRingObj.GetComponent<Image>();
            m_focusRingImage.sprite = RetroTerminalVisuals.RoundedOutlineSprite;
            m_focusRingImage.type = Image.Type.Sliced;
            m_focusRingImage.color = Color.white;
            m_focusRingImage.raycastTarget = false;
            m_focusRingObj.SetActive(false);

            RefreshDynamicPrompts();
        }

        private void AttachCanvasToTerminal()
        {
            if (m_canvasObj == null || m_canvas == null || m_terminalTransform == null) return;

            m_isWorldSpaceMode = true;
            m_canvas.renderMode = RenderMode.WorldSpace;
            m_canvas.worldCamera = Camera.main;

            m_canvasObj.transform.SetParent(m_terminalTransform, false);
            RectTransform rt = m_canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(k_CanvasWidth, k_CanvasHeight);
            rt.localPosition = k_LocalScreenCenter;
            rt.localRotation = Quaternion.Euler(k_LocalScreenEuler);
            rt.localScale = Vector3.one * k_WorldScale;

            m_canvasObj.SetActive(true);
            if (m_standbyRoot != null) m_standbyRoot.SetActive(!IsAnyOpen);
        }

        private void ConfigureFallbackScreenSpace()
        {
            if (m_canvasObj == null || m_canvas == null) return;
            m_isWorldSpaceMode = false;
            m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_canvasObj.transform.SetParent(transform, false);
        }

        private void BuildStandbyScreen(Transform parent)
        {
            m_standbyRoot = CreateRect(parent, "StandbyScreenRoot", Vector2.zero, Vector2.one, new Vector2(72f, 64f), new Vector2(-72f, -64f));

            // Center iconic orbital reticle emblem
            m_standbyEmblem = CreateIcon(m_standbyRoot.transform, "StandbyEmblem", "icon_overview",
                new Vector2(0.5f, 0.77f), new Vector2(148f, 148f), RetroTerminalVisuals.Teal);

            // 3 clean Icon + Big Number metrics across the middle
            CreateStandbyMetric(m_standbyRoot.transform, "StandbyCredits", "icon_credits", 0.18f, RetroTerminalVisuals.Amber, out m_standbyCreditsText);
            CreateStandbyMetric(m_standbyRoot.transform, "StandbyOre", "icon_ore", 0.50f, RetroTerminalVisuals.CreamInk, out m_standbyOreText);
            CreateStandbyMetric(m_standbyRoot.transform, "StandbyPower", "icon_power", 0.82f, RetroTerminalVisuals.Teal, out m_standbyPowerText);

            // 10-block storage meter
            m_standbyStorageSegs = CreateSegmentedBar(m_standbyRoot.transform, "StandbyBar", 10, 10f,
                new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.31f), Vector2.zero, Vector2.zero);

            // Compact keycap badge
            m_standbyPromptBg = CreateRoundedPanel(m_standbyRoot.transform, "StandbyPrompt",
                new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(-120f, -34f), new Vector2(120f, 34f), RetroTerminalVisuals.Amber);
            m_standbyPromptText = CreateText(m_standbyPromptBg.transform, "Text", "[E]", 32f, FontStyles.Bold, RetroTerminalVisuals.DarkInk,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        }

        private static void CreateStandbyMetric(Transform parent, string name, string iconName, float anchorX, Color color, out TextMeshProUGUI valueText)
        {
            GameObject grp = CreateRect(parent, name, new Vector2(anchorX, 0.48f), new Vector2(anchorX, 0.48f), new Vector2(-170f, -72f), new Vector2(170f, 72f));
            CreateIcon(grp.transform, "Icon", iconName, new Vector2(0.5f, 0.72f), new Vector2(62f, 62f), color);
            valueText = CreateText(grp.transform, "Value", "0", 42f, FontStyles.Bold, color,
                new Vector2(0f, 0f), new Vector2(1f, 0.46f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        }

        private void BuildLeftIconRail(Transform parent)
        {
            Image rail = CreatePanel(parent, "LeftIconRail", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(k_RailWidth, 0f), RetroTerminalVisuals.RailSurface);
            rail.raycastTarget = false;

            // Single crisp vertical divider
            CreatePanel(rail.transform, "RailDivider", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-2f, 0f), Vector2.zero, RetroTerminalVisuals.DividerLine).raycastTarget = false;

            // Dynamic input glyph hint above & below rail
            m_railHintTopText = CreateText(rail.transform, "HintTop", "Q", 18f, FontStyles.Bold, RetroTerminalVisuals.MutedInk,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -52f), new Vector2(0f, -20f), TextAlignmentOptions.Center);
            m_railHintBotText = CreateText(rail.transform, "HintBot", "E", 18f, FontStyles.Bold, RetroTerminalVisuals.MutedInk,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 20f), new Vector2(0f, 52f), TextAlignmentOptions.Center);

            float[] yCenters = { 0.82f, 0.66f, 0.50f, 0.34f, 0.18f };
            for (int i = 0; i < k_TabCount; i++)
            {
                int capturedIdx = i;
                GameObject tileObj = new GameObject($"TabTile_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                tileObj.transform.SetParent(rail.transform, false);
                RectTransform rt = tileObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, yCenters[i]);
                rt.anchorMax = new Vector2(0.5f, yCenters[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(106f, 102f);

                Image bg = tileObj.GetComponent<Image>();
                bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
                bg.type = Image.Type.Sliced;
                bg.color = RetroTerminalVisuals.TileSurface;

                Button btn = tileObj.GetComponent<Button>();
                btn.targetGraphic = bg;
                Navigation nav = btn.navigation;
                nav.mode = Navigation.Mode.None;
                btn.navigation = nav;
                btn.onClick.AddListener(() => SelectTab(capturedIdx, playAudio: true));

                Image icon = CreateIcon(tileObj.transform, "Icon", s_tabIcons[i], new Vector2(0.5f, 0.62f), new Vector2(54f, 54f), RetroTerminalVisuals.CreamInk);
                TextMeshProUGUI lbl = CreateText(tileObj.transform, "Label", s_tabLabels[i], 16f, FontStyles.Bold, RetroTerminalVisuals.MutedInk,
                    new Vector2(0f, 0.06f), new Vector2(1f, 0.32f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

                // Left 5px Amber indicator bar for active tab
                Image indicator = CreatePanel(rail.transform, $"TabInd_{i}", new Vector2(0f, yCenters[i]), new Vector2(0f, yCenters[i]),
                    new Vector2(0f, -44f), new Vector2(6f, 44f), RetroTerminalVisuals.Amber);
                indicator.raycastTarget = false;

                m_tabButtons[i] = btn;
                m_tabBgImages[i] = bg;
                m_tabIconImages[i] = icon;
                m_tabTexts[i] = lbl;
                m_tabIndicators[i] = indicator.gameObject;
            }
        }

        private void BuildTopStrip(Transform parent)
        {
            GameObject topBar = CreateRect(parent, "TopStrip", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(k_RailWidth, -k_TopBarHeight), Vector2.zero);

            CreatePanel(topBar.transform, "TopDivider", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(28f, 0f), new Vector2(-28f, 2f), RetroTerminalVisuals.DividerLine).raycastTarget = false;

            // 3 crisp Icon + Tabular Number metrics (no "CR:", "ORE:", "MW:" labels!)
            CreateTopMetric(topBar.transform, "TopCredits", "icon_credits", 36f, 210f, RetroTerminalVisuals.Amber, out _, out m_topCreditsText);
            CreateTopMetric(topBar.transform, "TopOre", "icon_ore", 272f, 240f, RetroTerminalVisuals.CreamInk, out m_topOreIcon, out m_topOreText);
            CreateTopMetric(topBar.transform, "TopPower", "icon_power", 542f, 240f, RetroTerminalVisuals.Teal, out m_topPowerIcon, out m_topPowerText);

            // Compact alert pill (only shown on FULL / FAIL)
            Image pill = CreateRoundedPanel(topBar.transform, "StatusPill",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-226f, -20f), new Vector2(-110f, 20f), RetroTerminalVisuals.Amber);
            m_topStatusPillObj = pill.gameObject;
            m_topStatusPillBg = pill;
            m_topStatusPillText = CreateText(pill.transform, "Text", "FULL", 18f, FontStyles.Bold, RetroTerminalVisuals.DarkInk,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            m_topStatusPillObj.SetActive(false);

            // Chunky close icon button
            m_closeButton = CreateIconSquareButton(topBar.transform, "CloseBtn", "icon_close",
                new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(54f, 54f),
                RetroTerminalVisuals.CoralDim, RetroTerminalVisuals.Coral);
            m_closeButton.onClick.AddListener(Close);
        }

        private static void CreateTopMetric(Transform parent, string name, string iconName, float startX, float width, Color color, out Image iconRef, out TextMeshProUGUI textRef)
        {
            GameObject grp = CreateRect(parent, name, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(startX, 0f), new Vector2(startX + width, 0f));
            iconRef = CreateIcon(grp.transform, "Icon", iconName, new Vector2(0f, 0.5f), new Vector2(36f, 36f), color);
            iconRef.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            textRef = CreateText(grp.transform, "Value", "0", 30f, FontStyles.Bold, color,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(50f, 0f), Vector2.zero, TextAlignmentOptions.Left);
        }

        private void HandleInputDeviceChanged(InputDeviceKind _)
        {
            RefreshDynamicPrompts();
        }

        private void RefreshDynamicPrompts()
        {
            if (m_railHintTopText != null) m_railHintTopText.text = InputDeviceTracker.GetPrevTabGlyph();
            if (m_railHintBotText != null) m_railHintBotText.text = InputDeviceTracker.GetNextTabGlyph();
            if (m_standbyPromptText != null) m_standbyPromptText.text = $"[{InputDeviceTracker.GetInteractGlyph()}]";
        }

        private void HandleCreditsChanged(int _) { RefreshAll(); }
        private void HandleMineralsChanged(int _1, int _2, int _3) { RefreshAll(); }
        private void HandleStorageFullChanged(bool _) { RefreshAll(); }
        private void HandlePowerGridUpdated(int _1, int _2, bool _) { RefreshAll(); }
        private void HandleFacilityStateChanged(string _1, bool _2) { RefreshAll(); }
        private void HandleZoneUnlocked(string _) { RebuildZoneRows(); RefreshAll(); }
        private void HandleExcavationProgress(string _1, float _2, bool _3) { if (IsAnyOpen && m_activeTab == 3) RefreshAll(); }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi Transform terminal fisik oleh Editor Builder.</summary>
        public void EditorConfigure(Transform terminalTransform)
        {
            m_terminalTransform = terminalTransform;
        }
#endif
    }
}
