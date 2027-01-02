using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Power;
using SpaceDorr.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceDorr.Testing
{
    /// <summary>
    /// Controller scene testing Phase 2 (Gym_GridBuildingExpansion):
    /// - Memberikan modal Credits awal (1500 Cr) agar seluruh mekanik bisa langsung diuji.
    /// - [E]/[X] di dekat Terminal membuka ManagementConsoleUI.
    /// - [G] di dekat Power Generator mensimulasikan Total Power Failure untuk uji Pause &amp; Resume Excavation.
    /// - [M] menambah +500 Credits cepat untuk pengujian.
    /// </summary>
    public class GridBuildingGymController : MonoBehaviour
    {
        [Header("Konfigurasi Gym Phase 2")]
        [SerializeField] private int m_gymStartingCredits = 1500;
        [SerializeField] private Transform m_terminalTransform;
        [SerializeField] private Transform m_generatorTransform;
        [SerializeField] private float m_interactRange = 4.5f;

        private Transform m_playerTransform;
        private TextMeshProUGUI m_hintText;
        private GameObject m_hintPillObj;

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
            AudioManager.EnsureAudioManagerInScene();
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SetCreditsForLoad(m_gymStartingCredits);
            }

            BuildCompactHintHud();
            RefreshHintText();
        }

        private void Update()
        {
            InputDeviceTracker.Poll();

            if (m_playerTransform == null && Camera.main != null)
            {
                m_playerTransform = Camera.main.transform;
            }

            bool consoleOpen = ManagementConsoleUI.IsAnyOpen;
            bool terminalBusy = consoleOpen
                || (ThirdPersonCamera.ActiveInstance != null && ThirdPersonCamera.ActiveInstance.IsTerminalFocusActive);

            bool nearTerminal = IsPlayerNear(m_terminalTransform);
            bool nearGenerator = IsPlayerNear(m_generatorTransform);

            if (m_hintPillObj != null)
            {
                m_hintPillObj.SetActive(!terminalBusy && !GridBuildingManager.IsBuildModeActive);
            }

            if (consoleOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Toggle();
                }
                else if (kb.eKey.wasPressedThisFrame && nearTerminal && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Open();
                }
                else if (kb.gKey.wasPressedThisFrame && (nearGenerator || PowerGridManager.Instance != null))
                {
                    ToggleGeneratorFailure();
                }
                else if (kb.mKey.wasPressedThisFrame && EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCredits(500);
                }
            }

            Gamepad pad = InputDeviceTracker.GetActiveGamepad();
            if (pad != null)
            {
                if ((pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame) && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Toggle();
                }
                else if (pad.buttonWest.wasPressedThisFrame && nearTerminal && !GridBuildingManager.IsBuildModeActive && ManagementConsoleUI.Instance != null)
                {
                    ManagementConsoleUI.Instance.Open();
                }
                else if (pad.dpad.up.wasPressedThisFrame)
                {
                    ToggleGeneratorFailure();
                }
            }
        }

        private bool IsPlayerNear(Transform target)
        {
            if (target == null || m_playerTransform == null) return false;
            Vector3 a = m_playerTransform.position;
            Vector3 b = target.position;
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) <= m_interactRange;
        }

        private static void ToggleGeneratorFailure()
        {
            if (PowerGridManager.Instance == null) return;
            if (PowerGridManager.Instance.IsTotalPowerFailure)
                PowerGridManager.Instance.SetGeneratorOperational();
            else
                PowerGridManager.Instance.SetGeneratorDamaged();
        }

        private void BuildCompactHintHud()
        {
            GameObject canvasObj = new GameObject("GymPhase2_HintCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            m_hintPillObj = new GameObject("HintPill", typeof(RectTransform), typeof(Image));
            m_hintPillObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rt = m_hintPillObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -24f);
            rt.sizeDelta = new Vector2(490f, 44f);
            Image bg = m_hintPillObj.GetComponent<Image>();
            bg.sprite = RetroTerminalVisuals.RoundedBadgeSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.06f, 0.09f, 0.11f, 0.82f);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(m_hintPillObj.transform, false);
            RectTransform tRt = txtObj.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(14f, 4f);
            tRt.offsetMax = new Vector2(-14f, -4f);
            m_hintText = txtObj.GetComponent<TextMeshProUGUI>();
            m_hintText.fontSize = 16f;
            m_hintText.fontStyle = FontStyles.Bold;
            m_hintText.alignment = TextAlignmentOptions.Left;
            m_hintText.color = RetroTerminalVisuals.CreamInk;
        }

        private void HandleInputDeviceChanged(InputDeviceKind _)
        {
            RefreshHintText();
        }

        private void RefreshHintText()
        {
            if (m_hintText == null) return;
            switch (InputDeviceTracker.ActiveDevice)
            {
                case InputDeviceKind.PlayStationGamepad:
                    m_hintText.text = "[Square] CONSOLE   [Down] BUILD   [Up] PWR";
                    break;
                case InputDeviceKind.XboxGamepad:
                    m_hintText.text = "[X] CONSOLE   [Down] BUILD   [Up] PWR";
                    break;
                default:
                    m_hintText.text = "[E] CONSOLE   [B] BUILD   [G] PWR   [M] +500";
                    break;
            }
        }

#if UNITY_EDITOR
        /// <summary>Konfigurasi referensi Terminal dan Generator oleh Editor builder.</summary>
        public void EditorConfigure(Transform terminalTransform, Transform generatorTransform, int startingCredits = 1500)
        {
            m_terminalTransform = terminalTransform;
            m_generatorTransform = generatorTransform;
            m_gymStartingCredits = startingCredits;
        }
#endif
    }
}
