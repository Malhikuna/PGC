using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using SpaceDorr.UI;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Pengelola scene Main Menu 3D untuk game Space Fighter.
    /// Dipecah menjadi beberapa file partial class:
    /// - <c>MainMenuManager.cs</c>: state inti, lifecycle, navigasi keyboard/gamepad, dan aksi mulai/keluar.
    /// - <c>MainMenuManager.SceneShowcase.cs</c>: skybox, kamera, pencahayaan, showcase pesawat 3D, dan audio menu.
    /// - <c>MainMenuManager.UI.cs</c>: panel navigasi kiri, modal Controls/Settings/Credits, serta utilitas UI.
    /// </summary>
    [ExecuteAlways]
    public partial class MainMenuManager : MonoBehaviour
    {
        // =====================================================================
        // KONSTANTA
        // =====================================================================

        private const string k_PrefMusicVolume = "MusicVolume";
        private const string k_PrefSfxVolume = "SFXVolume";
        private const float k_DefaultMusicVolume = 0.75f;
        private const float k_DefaultSfxVolume = 0.85f;
        private const float k_LaunchDelaySeconds = 0.4f;

        // =====================================================================
        // SERIALIZED FIELDS (INSPECTOR)
        // =====================================================================

        [Header("Scene Configuration")]
        [FormerlySerializedAs("gameplaySceneName")]
        [SerializeField] private string m_gameplaySceneName = "GamePlay";

        [FormerlySerializedAs("skyboxMaterial")]
        [SerializeField] private Material m_skyboxMaterial;

        [FormerlySerializedAs("spaceshipPrefab")]
        [SerializeField] private GameObject m_spaceshipPrefab;

        [Header("Audio Settings")]
        [FormerlySerializedAs("menuMusicClip")]
        [SerializeField] private AudioClip m_menuMusicClip;

        [FormerlySerializedAs("hoverSfxClip")]
        [SerializeField] private AudioClip m_hoverSfxClip;

        [FormerlySerializedAs("clickSfxClip")]
        [SerializeField] private AudioClip m_clickSfxClip;

        [FormerlySerializedAs("launchSfxClip")]
        [SerializeField] private AudioClip m_launchSfxClip;

        [Header("UI Colors")]
        [FormerlySerializedAs("cyanAccent")]
        [SerializeField] private Color m_cyanAccent = new Color(0.25f, 0.88f, 1.0f, 1.0f);

        [FormerlySerializedAs("goldAccent")]
        [SerializeField] private Color m_goldAccent = new Color(1.0f, 0.72f, 0.12f, 1.0f);

        [FormerlySerializedAs("redAccent")]
        [SerializeField] private Color m_redAccent = new Color(1.0f, 0.32f, 0.32f, 1.0f);

        [FormerlySerializedAs("darkBgColor")]
        [SerializeField] private Color m_darkBgColor = new Color(0.04f, 0.06f, 0.10f, 0.94f);

        // =====================================================================
        // PRIVATE RUNTIME FIELDS
        // =====================================================================

        private AudioSource m_musicSource;
        private AudioSource m_sfxSource;
        private GameObject m_showcaseShip;
        private Vector3 m_shipOriginPos = new Vector3(1.6f, 0.15f, 0f);
        private Quaternion m_shipOriginRot = Quaternion.Euler(-10f, -42f, 12f);
        private Material m_cachedPlumeMat;

        private Canvas m_mainCanvas;
        private GameObject m_menuPanel;
        private GameObject m_controlsModal;
        private GameObject m_settingsModal;
        private GameObject m_creditsModal;

        private Slider m_musicVolumeSlider;
        private Slider m_sfxVolumeSlider;
        private Toggle m_fullscreenToggle;
        private Text m_launchButtonText;
        private bool m_isTransitioning = false;

        private int m_selectedButtonIndex = 0;
        private readonly List<Button> m_mainButtons = new List<Button>();
        private readonly List<GameObject> m_buttonHighlights = new List<GameObject>();

        private Sprite m_cachedSolidSprite;
        private Sprite m_cachedBorderSprite;
        private Font m_defaultFont;

        // =====================================================================
        // PROPERTIES (PUBLIC API & KOMPATIBILITAS)
        // =====================================================================

        /// <summary>Instance singleton aktif MainMenuManager di scene MainMenu.</summary>
        public static MainMenuManager Instance { get; private set; }

        public string gameplaySceneName { get => m_gameplaySceneName; set => m_gameplaySceneName = value; }
        public Material skyboxMaterial { get => m_skyboxMaterial; set => m_skyboxMaterial = value; }
        public GameObject spaceshipPrefab { get => m_spaceshipPrefab; set => m_spaceshipPrefab = value; }
        public AudioClip menuMusicClip { get => m_menuMusicClip; set => m_menuMusicClip = value; }
        public AudioClip hoverSfxClip { get => m_hoverSfxClip; set => m_hoverSfxClip = value; }
        public AudioClip clickSfxClip { get => m_clickSfxClip; set => m_clickSfxClip = value; }
        public AudioClip launchSfxClip { get => m_launchSfxClip; set => m_launchSfxClip = value; }
        public Color cyanAccent { get => m_cyanAccent; set => m_cyanAccent = value; }
        public Color goldAccent { get => m_goldAccent; set => m_goldAccent = value; }
        public Color redAccent { get => m_redAccent; set => m_redAccent = value; }
        public Color darkBgColor { get => m_darkBgColor; set => m_darkBgColor = value; }

        // =====================================================================
        // UNITY LIFECYCLE
        // =====================================================================

        private void Awake()
        {
            Instance = this;
            EnsureResources();
            EnsureEnvironment();
            EnsureSpaceshipShowcase();
            EnsureUI();
            EnsureAudio();
        }

        private void OnEnable()
        {
            Instance = this;
            EnsureResources();
            EnsureEnvironment();
            EnsureSpaceshipShowcase();
            EnsureUI();
            EnsureAudio();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureResources();
            EnsureEnvironment();
            EnsureSpaceshipShowcase();
            EnsureUI();
            EnsureAudio();

            if (Application.isPlaying)
            {
                float musicVol = PlayerPrefs.GetFloat(k_PrefMusicVolume, k_DefaultMusicVolume);
                if (m_musicSource != null)
                {
                    m_musicSource.volume = musicVol;
                    if (!m_musicSource.isPlaying && HasValidMusicClip())
                    {
                        m_musicSource.Play();
                    }
                }
                SelectButton(0, playSound: false);
            }
        }

        private void Update()
        {
            // Animasi melayang halus untuk pesawat showcase di latar belakang menu.
            if (m_showcaseShip != null)
            {
                float t = Application.isPlaying ? Time.time : (float)Time.realtimeSinceStartup;
                Vector3 bobbingPos = m_shipOriginPos;
                bobbingPos.y += Mathf.Sin(t * 1.3f) * 0.065f;
                bobbingPos.x += Mathf.Cos(t * 0.85f) * 0.035f;
                m_showcaseShip.transform.position = bobbingPos;

                Quaternion idleTilt = Quaternion.Euler(
                    Mathf.Sin(t * 1.1f) * 2.2f,
                    Mathf.Cos(t * 0.75f) * 3.0f,
                    Mathf.Sin(t * 1.4f) * 1.8f
                );
                m_showcaseShip.transform.rotation = m_shipOriginRot * idleTilt;
            }

            if (!Application.isPlaying) return;

            HandleKeyboardGamepadNavigation();
        }

        // =====================================================================
        // PUBLIC API — AKSI MENU & BOOTSTRAP
        // =====================================================================

        /// <summary>Memulai transisi ke scene gameplay utama.</summary>
        public void StartGame()
        {
            if (m_isTransitioning) return;
            m_isTransitioning = true;

            PlaySfx(m_launchSfxClip, 1.0f);
            if (m_launchButtonText != null)
            {
                m_launchButtonText.text = "LAUNCHING MISSION...";
                m_launchButtonText.color = m_cyanAccent;
            }

            StartCoroutine(LoadGameplayAsyncRoutine());
        }

        /// <summary>Keluar dari permainan (menghentikan Play Mode saat di Editor).</summary>
        public void QuitGame()
        {
            PlaySfx(m_clickSfxClip, 1.0f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Method Editor dan Context Menu untuk membangun ulang seluruh elemen scene Main Menu.
        /// </summary>
        [ContextMenu("Rebuild Main Menu")]
        public static void EnsureMainMenuInScene()
        {
            MainMenuManager mgr = FindAnyObjectByType<MainMenuManager>();
            if (mgr == null)
            {
                GameObject mgrObj = new GameObject("MainMenuManager");
                mgr = mgrObj.AddComponent<MainMenuManager>();
            }

            mgr.EnsureResources();
            mgr.EnsureEnvironment();
            mgr.EnsureSpaceshipShowcase();
            mgr.EnsureUI();
            mgr.EnsureAudio();
        }

        // =====================================================================
        // PRIVATE HELPERS — NAVIGASI & TRANSISI
        // =====================================================================

        private bool HasValidMusicClip()
        {
            return m_musicSource != null && m_musicSource.clip != null;
        }

        private void HandleKeyboardGamepadNavigation()
        {
            if (AnyModalOpen())
            {
                bool cancelPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

                if (cancelPressed)
                {
                    CloseAllModals();
                    PlaySfx(m_clickSfxClip, 0.8f);
                }
                return;
            }

            bool navDown = false;
            bool navUp = false;
            bool confirm = false;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) navDown = true;
                if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) navUp = true;
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame) confirm = true;
            }

            if (Gamepad.current != null)
            {
                if (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.down.wasPressedThisFrame) navDown = true;
                if (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.up.wasPressedThisFrame) navUp = true;
                if (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame) confirm = true;
            }

            if (m_mainButtons.Count > 0)
            {
                if (navDown)
                {
                    int next = (m_selectedButtonIndex + 1) % m_mainButtons.Count;
                    SelectButton(next, playSound: true);
                }
                else if (navUp)
                {
                    int prev = (m_selectedButtonIndex - 1 + m_mainButtons.Count) % m_mainButtons.Count;
                    SelectButton(prev, playSound: true);
                }
                else if (confirm)
                {
                    if (m_selectedButtonIndex >= 0 && m_selectedButtonIndex < m_mainButtons.Count)
                    {
                        m_mainButtons[m_selectedButtonIndex].onClick.Invoke();
                    }
                }
            }
        }

        private void SelectButton(int index, bool playSound)
        {
            if (index < 0 || index >= m_mainButtons.Count) return;
            m_selectedButtonIndex = index;

            for (int i = 0; i < m_buttonHighlights.Count; i++)
            {
                if (m_buttonHighlights[i] != null)
                {
                    m_buttonHighlights[i].SetActive(i == index);
                }
            }

            if (playSound)
            {
                PlaySfx(m_hoverSfxClip, 0.65f);
            }
        }

        private IEnumerator LoadGameplayAsyncRoutine()
        {
            yield return new WaitForSecondsRealtime(k_LaunchDelaySeconds);
            SceneManager.LoadScene(m_gameplaySceneName);
        }
    }
}
