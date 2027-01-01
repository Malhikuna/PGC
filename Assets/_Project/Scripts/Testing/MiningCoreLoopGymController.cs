using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Power;
using SpaceDorr.UI;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Pengelola sesi untuk scene Gym_MiningCoreLoop (Phase 1 Vertical Slice):
    /// - [E] di dekat Physical Terminal atau [Tab] untuk membuka ManagementConsoleUI.
    /// - [G] toggle Generator Damaged/Operational (Total Power Failure).
    /// - [F] isi Central Storage penuh (Global Stop / Automatic Resume).
    /// - [M] tambah +500 Credits untuk uji upgrade cepat.
    /// - [F1] sembunyikan/tampilkan overlay telemetri debug.
    /// </summary>
    public class MiningCoreLoopGymController : MonoBehaviour
    {
        private static readonly int s_propBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propEmissionColor = Shader.PropertyToID("_EmissionColor");

        [Header("Referensi Arena")]
        [SerializeField] private Transform m_terminalTransform;
        [SerializeField] private Renderer m_generatorLampRenderer;
        [SerializeField] private Renderer m_storageLampRenderer;
        [SerializeField] private TextMeshPro m_terminalWorldLabel;
        [SerializeField] private float m_terminalInteractRange = 4.5f;

        private Transform m_playerTransform;
        private GameObject m_overlayPanel;
        private TextMeshProUGUI m_overlayText;
        private GameObject m_interactPromptObj;
        private TextMeshProUGUI m_interactPromptText;
        private bool m_overlayVisible = true;
        private float m_nextRefreshTime;
        private MaterialPropertyBlock m_propBlock;

        private void OnEnable()
        {
            InputDeviceTracker.OnDeviceChanged += HandleInputDeviceChanged;
        }

        private void OnDisable()
        {
            InputDeviceTracker.OnDeviceChanged -= HandleInputDeviceChanged;
        }

        private void Start()
        {
            m_propBlock = new MaterialPropertyBlock();
            if (m_terminalWorldLabel == null)
            {
                GameObject lblObj = GameObject.Find("TerminalLabel");
                if (lblObj != null) m_terminalWorldLabel = lblObj.GetComponent<TextMeshPro>();
            }
            AudioManager.EnsureAudioManagerInScene();
            BuildDebugOverlay();
            RefreshDynamicPrompts();
            RefreshOverlay();
        }

        private void Update()
        {
            InputDeviceTracker.Poll();

            if (m_playerTransform == null && Camera.main != null)
            {
                m_playerTransform = Camera.main.transform;
            }

            bool nearTerminal = false;
            if (m_terminalTransform != null && m_playerTransform != null)
            {
                Vector3 a = m_playerTransform.position;
                Vector3 b = m_terminalTransform.position;
                float planarDist = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                nearTerminal = planarDist <= m_terminalInteractRange;
            }

            bool consoleOpen = ManagementConsoleUI.IsAnyOpen;
            bool terminalBusy = consoleOpen
                || (SpaceDorr.Player.ThirdPersonCamera.ActiveInstance != null && SpaceDorr.Player.ThirdPersonCamera.ActiveInstance.IsTerminalFocusActive);

            if (m_interactPromptObj != null)
            {
                m_interactPromptObj.SetActive(nearTerminal && !terminalBusy);
            }

            if (m_overlayPanel != null)
            {
                m_overlayPanel.SetActive(m_overlayVisible && !terminalBusy);
            }

            HandleHotkeys(nearTerminal, consoleOpen);
            UpdateFacilityLamps();

            if (m_overlayVisible && !terminalBusy && Time.unscaledTime >= m_nextRefreshTime)
            {
                m_nextRefreshTime = Time.unscaledTime + 0.15f;
                RefreshOverlay();
            }
        }

        private void HandleHotkeys(bool nearTerminal, bool consoleOpen)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Toggle();
                }
                else if (kb.escapeKey.wasPressedThisFrame && consoleOpen && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Close();
                }
                else if (kb.eKey.wasPressedThisFrame && nearTerminal && !consoleOpen && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Open();
                }

                if (kb.gKey.wasPressedThisFrame) ToggleGeneratorFailure();
                if (kb.fKey.wasPressedThisFrame) FillStorageFull();
                if (kb.mKey.wasPressedThisFrame) AddDebugCredits();
                if (kb.f1Key.wasPressedThisFrame) ToggleDebugOverlay();
            }

            Gamepad pad = InputDeviceTracker.GetActiveGamepad();
            if (pad != null)
            {
                bool toggleConsolePressed = pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
                if (toggleConsolePressed && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Toggle();
                }
                else if (pad.buttonWest.wasPressedThisFrame && nearTerminal && !consoleOpen && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Open();
                }

                // D-Pad hanya untuk shortcut debug saat Console tertutup agar tidak bentrok dengan navigasi UI
                if (!consoleOpen)
                {
                    if (pad.dpad.up.wasPressedThisFrame) ToggleGeneratorFailure();
                    if (pad.dpad.right.wasPressedThisFrame) FillStorageFull();
                    if (pad.dpad.left.wasPressedThisFrame) AddDebugCredits();
                    if (pad.dpad.down.wasPressedThisFrame) ToggleDebugOverlay();
                }
            }
        }

        private void ToggleGeneratorFailure()
        {
            if (PowerGridManager.Instance == null) return;
            if (PowerGridManager.Instance.IsTotalPowerFailure)
                PowerGridManager.Instance.SetGeneratorOperational();
            else
                PowerGridManager.Instance.SetGeneratorDamaged();
        }

        private void FillStorageFull()
        {
            if (CentralStorage.Instance == null) return;
            int needed = CentralStorage.Instance.MaxCapacity - CentralStorage.Instance.CurrentMinerals;
            if (needed > 0) CentralStorage.Instance.AddMinerals(needed);
        }

        private void AddDebugCredits()
        {
            if (EconomyManager.Instance != null) EconomyManager.Instance.AddCredits(500);
        }

        private void ToggleDebugOverlay()
        {
            m_overlayVisible = !m_overlayVisible;
            if (m_overlayPanel != null) m_overlayPanel.SetActive(m_overlayVisible);
        }

        private void UpdateFacilityLamps()
        {
            if (m_generatorLampRenderer != null && PowerGridManager.Instance != null)
            {
                Color c = PowerGridManager.Instance.IsTotalPowerFailure
                    ? new Color(0.95f, 0.22f, 0.22f)
                    : new Color(0.26f, 0.96f, 0.62f);
                SetLampColor(m_generatorLampRenderer, c);
            }

            if (m_storageLampRenderer != null && CentralStorage.Instance != null)
            {
                Color c = CentralStorage.Instance.IsFull
                    ? new Color(1.0f, 0.72f, 0.18f)
                    : new Color(0.28f, 0.88f, 1.0f);
                SetLampColor(m_storageLampRenderer, c);
            }
        }

        private void SetLampColor(Renderer r, Color color)
        {
            if (m_propBlock == null) m_propBlock = new MaterialPropertyBlock();
            r.GetPropertyBlock(m_propBlock);
            m_propBlock.SetColor(s_propBaseColor, color);
            m_propBlock.SetColor(s_propColor, color);
            m_propBlock.SetColor(s_propEmissionColor, color * 2.2f);
            r.SetPropertyBlock(m_propBlock);
        }

        private void BuildDebugOverlay()
        {
            GameObject canvasObj = new GameObject("Gym_Mining_Overlay_Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // Top-left debug overlay
            m_overlayPanel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            m_overlayPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = m_overlayPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, -20f);
            rt.sizeDelta = new Vector2(390f, 224f);
            Image bg = m_overlayPanel.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.11f, 0.72f);
            bg.raycastTarget = false;

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(m_overlayPanel.transform, false);
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 12f);
            txtRt.offsetMax = new Vector2(-14f, -12f);

            m_overlayText = txtObj.GetComponent<TextMeshProUGUI>();
            m_overlayText.fontSize = 14.5f;
            m_overlayText.color = new Color(0.90f, 0.95f, 1.0f, 0.95f);
            m_overlayText.lineSpacing = 5.5f;
            m_overlayText.raycastTarget = false;

            // Bottom-center terminal prompt
            m_interactPromptObj = new GameObject("InteractPrompt", typeof(RectTransform), typeof(Image));
            m_interactPromptObj.transform.SetParent(canvasObj.transform, false);
            RectTransform pRt = m_interactPromptObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0f);
            pRt.anchorMax = new Vector2(0.5f, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0f, 52f);
            pRt.sizeDelta = new Vector2(390f, 44f);
            Image pBg = m_interactPromptObj.GetComponent<Image>();
            pBg.color = new Color(0.04f, 0.07f, 0.12f, 0.80f);
            pBg.raycastTarget = false;

            GameObject pTxtObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
            pTxtObj.transform.SetParent(m_interactPromptObj.transform, false);
            RectTransform ptRt = pTxtObj.GetComponent<RectTransform>();
            ptRt.anchorMin = Vector2.zero;
            ptRt.anchorMax = Vector2.one;
            ptRt.offsetMin = Vector2.zero;
            ptRt.offsetMax = Vector2.zero;
            m_interactPromptText = pTxtObj.GetComponent<TextMeshProUGUI>();
            m_interactPromptText.text = "[E] OPEN TERMINAL";
            m_interactPromptText.fontSize = 14f;
            m_interactPromptText.fontStyle = FontStyles.Bold;
            m_interactPromptText.alignment = TextAlignmentOptions.Center;
            m_interactPromptText.color = new Color(0.37f, 0.84f, 0.96f);
            m_interactPromptText.raycastTarget = false;

            m_interactPromptObj.SetActive(false);
        }

        private void HandleInputDeviceChanged(InputDeviceKind _)
        {
            RefreshDynamicPrompts();
            RefreshOverlay();
        }

        private void RefreshDynamicPrompts()
        {
            string interact = InputDeviceTracker.GetInteractGlyph();
            if (m_interactPromptText != null) m_interactPromptText.text = $"[{interact}] OPEN TERMINAL";
            if (m_terminalWorldLabel != null) m_terminalWorldLabel.text = $"[{interact}] TERMINAL";
        }

        private void RefreshOverlay()
        {
            if (m_overlayText == null) return;

            int credits = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentCredits : 0;
            int minCur = CentralStorage.Instance != null ? CentralStorage.Instance.CurrentMinerals : 0;
            int minMax = CentralStorage.Instance != null ? CentralStorage.Instance.MaxCapacity : 300;
            int res = CentralStorage.Instance != null ? CentralStorage.Instance.ReservedStock : 0;
            bool isFull = CentralStorage.Instance != null && CentralStorage.Instance.IsFull;
            int pUsed = PowerGridManager.Instance != null ? PowerGridManager.Instance.UsedPower : 0;
            int pCap = PowerGridManager.Instance != null ? PowerGridManager.Instance.TotalCapacity : 100;
            bool pFail = PowerGridManager.Instance != null && PowerGridManager.Instance.IsTotalPowerFailure;
            float rate = MiningManager.Instance != null ? MiningManager.Instance.TotalProductionRate : 0f;

            string minTag = isFull ? " <color=#F24444>[FULL]</color>" : "";
            string pwrTag = pFail ? " <color=#F24444>[FAILURE]</color>" : "";

            string controlsLine;
            if (InputDeviceTracker.IsGamepadActive)
            {
                string toggle = InputDeviceTracker.GetConsoleToggleGlyph();
                string interact = InputDeviceTracker.GetInteractGlyph();
                controlsLine =
                    $"<color=#9FB2C7>[{toggle}] Console   [{interact}] Terminal\n" +
                    "[D-Up] Fail/Fix Gen   [D-Right] Fill Full\n" +
                    "[D-Left] +500 Cr   [D-Down] UI</color>";
            }
            else
            {
                controlsLine =
                    "<color=#9FB2C7>[Tab] Console   [E] Terminal\n" +
                    "[G] Fail/Fix Gen   [F] Fill Full\n" +
                    "[M] +500 Cr   [F1] UI</color>";
            }

            m_overlayText.text =
                "<b><color=#45E6F5>MINING CORE LOOP GYM</color></b>\n" +
                $"Credits: <b>{credits}</b>   Rate: <b>{rate:0.0} /s</b>\n" +
                $"Storage: <b>{minCur}/{minMax}</b> (Res {res}){minTag}\n" +
                $"Power: <b>{pUsed}/{pCap} MW</b>{pwrTag}\n" +
                controlsLine;
        }

#if UNITY_EDITOR
        /// <summary>Helper konfigurasi khusus Editor scene builder.</summary>
        public void EditorConfigure(Transform terminalTransform, Renderer generatorLamp, Renderer storageLamp, TextMeshPro terminalWorldLabel = null)
        {
            m_terminalTransform = terminalTransform;
            m_generatorLampRenderer = generatorLamp;
            m_storageLampRenderer = storageLamp;
            m_terminalWorldLabel = terminalWorldLabel;
        }
#endif
    }
}
