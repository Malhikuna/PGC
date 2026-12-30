using System.Collections;
using System.Collections.Generic;
using SpaceDorr.Combat;
using SpaceDorr.Player;
using SpaceDorr.Spaceship;
using TMPro;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using SpaceDorr.UI;
using SpaceDorr.Environment;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Pengelola utama (central manager) untuk misi pertahanan stasiun luar angkasa di scene GamePlay.
    /// Dipecah menjadi beberapa file partial class:
    /// - <c>GameManager.cs</c>: state inti, lifecycle, stasiun, ekonomi scrap, urutan kehancuran, pemuatan aset.
    /// - <c>GameManager.Waves.cs</c>: logika hitung mundur, spawn wave &amp; jumpspace musuh.
    /// - <c>GameManager.HUD.cs</c>: pembuatan &amp; pembaruan HUD gameplay (ring stasiun, lock musuh, banner wave).
    /// - <c>GameManager.Menus.cs</c>: menu Pause &amp; Game Over bergaya 3D Modern Menu UI serta navigasi input.
    /// </summary>
    [ExecuteAlways]
    public partial class GameManager : MonoBehaviour
    {
        // =====================================================================
        // KONSTANTA & PALET TEMA
        // =====================================================================

        private const float k_FixedDeltaBase = 0.02f;
        private const float k_DestructionTimeScale = 0.25f;
        private const float k_StationRechargeDelaySeconds = 5.5f;
        private const float k_MenuNavRepeatCooldown = 0.20f;
        private const float k_StationUnderAttackWindow = 2.0f;

        // Warna aksen khas 3D Modern Menu UI (dari ThemeSettings_ModernMenuUI.asset)
        private static readonly Color s_modernGoldAccent = new Color(1.0f, 0.6862745f, 0.0f, 1.0f);
        private static readonly Color s_modernCrimsonAccent = new Color(1.0f, 0.24f, 0.24f, 1.0f);

        private static Sprite s_cachedRingSprite;
        private static Sprite s_cachedSolidSprite;
        private static Sprite s_cachedReticleBracketSprite;

        // =====================================================================
        // SERIALIZED FIELDS (INSPECTOR)
        // =====================================================================

        [Header("Enemy Wave Spawning (StarSparrow17)")]
        [FormerlySerializedAs("enemyShipPrefab")]
        [Tooltip("Prefab pesawat musuh (StarSparrow17).")]
        [SerializeField] private GameObject m_enemyShipPrefab;

        [FormerlySerializedAs("enemyBehaviorGraph")]
        [Tooltip("Unity Behavior Graph opsional yang dipasang ke setiap pesawat musuh yang di-spawn.")]
        [SerializeField] private BehaviorGraph m_enemyBehaviorGraph;

        [FormerlySerializedAs("stationCenterPosition")]
        [Tooltip("Posisi pusat Space Station yang diserang musuh dan dilindungi pemain/NPC.")]
        [SerializeField] private Vector3 m_stationCenterPosition = new Vector3(0f, 4f, 0f);

        [FormerlySerializedAs("initialWaveDelay")]
        [Tooltip("Durasi hitung mundur sebelum Wave 1 dimulai (600 detik = 10 menit).")]
        [SerializeField] private float m_initialWaveDelay = 600.0f;

        [FormerlySerializedAs("timeBetweenWaves")]
        [Tooltip("Durasi hitung mundur antar wave setelah wave sebelumnya selesai (600 detik = 10 menit).")]
        [SerializeField] private float m_timeBetweenWaves = 600.0f;

        [FormerlySerializedAs("waveDuration")]
        [Tooltip("Durasi aktif setiap wave selama musuh terus di-spawn (120 detik = 2 menit).")]
        [SerializeField] private float m_waveDuration = 120.0f;

        [FormerlySerializedAs("enemySpawnDelayAfterModeSwitch")]
        [Tooltip("Jeda aman setelah beralih ke mode pesawat sebelum musuh warp masuk (detik).")]
        [SerializeField] private float m_enemySpawnDelayAfterModeSwitch = 6.0f;

        [FormerlySerializedAs("baseEnemiesPerWave")]
        [Tooltip("Batas maksimum musuh aktif bersamaan pada Wave 1.")]
        [SerializeField] private int m_baseEnemiesPerWave = 2;

        [FormerlySerializedAs("extraEnemiesPerWave")]
        [Tooltip("Tambahan batas musuh aktif bersamaan per kenaikan wave.")]
        [SerializeField] private int m_extraEnemiesPerWave = 1;

        [FormerlySerializedAs("maxConcurrentEnemies")]
        [Tooltip("Batas absolut musuh aktif bersamaan di semua wave.")]
        [SerializeField] private int m_maxConcurrentEnemies = 12;

        [Header("Space Station Health")]
        [FormerlySerializedAs("stationMaxHealth")]
        [SerializeField] private float m_stationMaxHealth = 5000f;

        [FormerlySerializedAs("stationCurrentHealth")]
        [SerializeField] private float m_stationCurrentHealth = 5000f;

        [FormerlySerializedAs("stationShieldRechargeRate")]
        [Tooltip("Kecepatan pemulihan pasif perisai per detik saat tidak terkena serangan selama ~6 detik.")]
        [SerializeField] private float m_stationShieldRechargeRate = 15f;

        [Header("Scrap & Power Terminal Economy (Per-Run)")]
        [FormerlySerializedAs("startingScrap")]
        [Tooltip("Scrap awal saat misi dimulai agar pemain bisa langsung membeli upgrade awal.")]
        [SerializeField] private int m_startingScrap = 100;

        [FormerlySerializedAs("scrapPerKillBase")]
        [Tooltip("Scrap dasar per musuh yang dihancurkan (+5 per tier wave).")]
        [SerializeField] private int m_scrapPerKillBase = 25;

        [FormerlySerializedAs("scrapWaveClearBase")]
        [Tooltip("Bonus Scrap saat menyelesaikan satu wave (+15 per tier wave).")]
        [SerializeField] private int m_scrapWaveClearBase = 60;

        [Header("Live Mission State")]
        [FormerlySerializedAs("currentWave")]
        [SerializeField] private int m_currentWave = 0;

        [FormerlySerializedAs("enemiesDestroyed")]
        [SerializeField] private int m_enemiesDestroyed = 0;

        [FormerlySerializedAs("survivalTime")]
        [SerializeField] private float m_survivalTime = 0f;

        [FormerlySerializedAs("gameOverReason")]
        [SerializeField] private string m_gameOverReason = "";

        [Header("3D Modern Menu UI Assets (Auto-Loaded)")]
        [FormerlySerializedAs("modernPanelBackdropSprite")]
        [SerializeField] private Sprite m_modernPanelBackdropSprite;

        [FormerlySerializedAs("modernPanelFrameSprite")]
        [SerializeField] private Sprite m_modernPanelFrameSprite;

        [FormerlySerializedAs("modernButtonNormalSprite")]
        [SerializeField] private Sprite m_modernButtonNormalSprite;

        [FormerlySerializedAs("modernButtonHoverSprite")]
        [SerializeField] private Sprite m_modernButtonHoverSprite;

        [FormerlySerializedAs("modernButtonPressSprite")]
        [SerializeField] private Sprite m_modernButtonPressSprite;

        [FormerlySerializedAs("modernButtonHighlightSprite")]
        [SerializeField] private Sprite m_modernButtonHighlightSprite;

        [FormerlySerializedAs("modernCornerDetailSprite")]
        [SerializeField] private Sprite m_modernCornerDetailSprite;

        [FormerlySerializedAs("modernDetailDividerSprite")]
        [SerializeField] private Sprite m_modernDetailDividerSprite;

        [FormerlySerializedAs("modernLoadingHighlightSprite")]
        [SerializeField] private Sprite m_modernLoadingHighlightSprite;

        [FormerlySerializedAs("modernHeaderFont")]
        [SerializeField] private TMP_FontAsset m_modernHeaderFont;

        [FormerlySerializedAs("modernBodyFont")]
        [SerializeField] private TMP_FontAsset m_modernBodyFont;

        [FormerlySerializedAs("modernHoverSfx")]
        [SerializeField] private AudioClip m_modernHoverSfx;

        [FormerlySerializedAs("modernClickSfx")]
        [SerializeField] private AudioClip m_modernClickSfx;

        [FormerlySerializedAs("modernWhooshSfx")]
        [SerializeField] private AudioClip m_modernWhooshSfx;

        // =====================================================================
        // PRIVATE RUNTIME FIELDS
        // =====================================================================

        // Referensi UI — Panel kiri atas (Circular Station Health Bar & Scrap Counter)
        private Canvas m_hudCanvas;
        private Image m_stationRadialFillImage;
        private TextMeshProUGUI m_stationPercentTMP;
        private TextMeshProUGUI m_stationStatusTMP;
        private TextMeshProUGUI m_scrapValueTMP;
        private float m_lastStationHitTime = -99f;

        // Referensi UI — Bar HP musuh terkunci & reticle layar
        private GameObject m_lockedEnemyTopPanel;
        private Image m_lockedEnemyFillImg;
        private TextMeshProUGUI m_lockedEnemyPctTMP;
        private TextMeshProUGUI m_lockedEnemyDistTMP;
        private RectTransform m_targetLockReticleRect;
        private TextMeshProUGUI m_targetLockReticleDistTMP;

        // Referensi UI — Wave Countdown & Alert Banner
        private GameObject m_waveBannerPanel;
        private TextMeshProUGUI m_waveBannerTitleTMP;
        private TextMeshProUGUI m_waveBannerTimerTMP;
        private Image m_waveBannerProgressFill;
        private float m_waveBannerHideTime = -1f;
        private string m_activeWaveAlertHeader = "";
        private string m_activeWaveAlertSub = "";

        // Referensi UI — Prompt lewati jeda wave (kanan bawah)
        private GameObject m_waveSkipPromptPanel;
        private TextMeshProUGUI m_waveSkipKeyTMP;
        private TextMeshProUGUI m_waveSkipLabelTMP;

        // Referensi UI — Modal Pause (3D Modern Menu UI)
        private GameObject m_pauseMenuPanel;
        private Text m_pauseStatusText;
        private Text m_pauseFooterHintText;
        private Button[] m_pauseButtons = new Button[3];
        private Image[] m_pauseButtonBgImages = new Image[3];
        private GameObject[] m_pauseButtonHighlights = new GameObject[3];
        private Text[] m_pauseButtonLabels = new Text[3];
        private int m_selectedPauseButtonIndex = 0;

        // Referensi UI — Modal Game Over (3D Modern Menu UI)
        private GameObject m_gameOverPanel;
        private Text m_gameOverReasonText;
        private Text m_gameOverStatsText;
        private Text m_gameOverFooterHintText;
        private Button[] m_gameOverButtons = new Button[2];
        private Image[] m_gameOverButtonBgImages = new Image[2];
        private GameObject[] m_gameOverButtonHighlights = new GameObject[2];
        private Text[] m_gameOverButtonLabels = new Text[2];
        private int m_selectedGameOverButtonIndex = 0;

        // Navigasi menu & audio UI
        private float m_lastMenuNavUnscaledTime = -10f;
        private AudioSource m_uiAudioSource;

        // State wave
        private bool m_waveInProgress = false;
        private bool m_waitingForNextWave = false;
        private float m_nextWaveCountdown = 0f;
        private float m_currentWaveTotalCountdown = 30f;
        private float m_waveRemainingDuration = 0f;
        private int m_currentWaveMaxActiveEnemies = 6;
        private float m_nextReinforcementSpawnTimer = 0f;
        private int m_waveTotalSpawnedCount = 0;
        private bool m_waveTimeExpiredAlertShown = false;
        private float m_waveSpawnGraceTimer = 0f;

        // =====================================================================
        // PROPERTIES (PUBLIC API & KOMPATIBILITAS)
        // =====================================================================

        /// <summary>Instance singleton aktif GameManager di scene.</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>Canvas utama HUD gameplay.</summary>
        public Canvas HudCanvas => m_hudCanvas;

        /// <summary>Jumlah Scrap yang sedang dimiliki pemain dalam misi ini.</summary>
        public int CurrentScrap { get; private set; } = 100;

        /// <summary>Menandakan apakah modal upgrade Power Terminal sedang terbuka.</summary>
        public bool IsUpgradeMenuOpen { get; set; } = false;

        /// <summary>Menandakan apakah misi telah berakhir (Game Over).</summary>
        public bool IsGameOver { get; private set; } = false;

        /// <summary>Menandakan apakah game sedang di-pause.</summary>
        public bool IsPaused { get; private set; } = false;

        /// <summary>Menandakan apakah urutan sinematik kehancuran stasiun/pesawat sedang berlangsung.</summary>
        public bool IsInDestructionSequence { get; private set; } = false;

        /// <summary>Menandakan apakah game sedang dalam masa jeda sebelum wave berikutnya.</summary>
        public bool IsWaitingForNextWave => m_waitingForNextWave;

        /// <summary>Menandakan apakah wave musuh sedang aktif berjalan.</summary>
        public bool IsWaveInProgress => m_waveInProgress;

        /// <summary>Sisa waktu hitung mundur menuju wave berikutnya (detik).</summary>
        public float NextWaveCountdown => m_nextWaveCountdown;

        /// <summary>Sisa jeda aman setelah peluncuran pesawat sebelum musuh warp masuk.</summary>
        public float WaveSpawnGraceTimer => m_waveSpawnGraceTimer;

        /// <summary>Benar jika stasiun baru saja menerima serangan dalam 2 detik terakhir.</summary>
        public bool IsStationUnderAttack => (Time.time - m_lastStationHitTime) < k_StationUnderAttackWindow;

        public GameObject enemyShipPrefab { get => m_enemyShipPrefab; set => m_enemyShipPrefab = value; }
        public BehaviorGraph enemyBehaviorGraph { get => m_enemyBehaviorGraph; set => m_enemyBehaviorGraph = value; }
        public Vector3 stationCenterPosition { get => m_stationCenterPosition; set => m_stationCenterPosition = value; }
        public float initialWaveDelay { get => m_initialWaveDelay; set => m_initialWaveDelay = value; }
        public float timeBetweenWaves { get => m_timeBetweenWaves; set => m_timeBetweenWaves = value; }
        public float waveDuration { get => m_waveDuration; set => m_waveDuration = value; }
        public float enemySpawnDelayAfterModeSwitch { get => m_enemySpawnDelayAfterModeSwitch; set => m_enemySpawnDelayAfterModeSwitch = value; }
        public int baseEnemiesPerWave { get => m_baseEnemiesPerWave; set => m_baseEnemiesPerWave = value; }
        public int extraEnemiesPerWave { get => m_extraEnemiesPerWave; set => m_extraEnemiesPerWave = value; }
        public int maxConcurrentEnemies { get => m_maxConcurrentEnemies; set => m_maxConcurrentEnemies = value; }
        public float stationMaxHealth { get => m_stationMaxHealth; set => m_stationMaxHealth = value; }
        public float stationCurrentHealth { get => m_stationCurrentHealth; set => m_stationCurrentHealth = value; }
        public float stationShieldRechargeRate { get => m_stationShieldRechargeRate; set => m_stationShieldRechargeRate = value; }
        public int startingScrap { get => m_startingScrap; set => m_startingScrap = value; }
        public int scrapPerKillBase { get => m_scrapPerKillBase; set => m_scrapPerKillBase = value; }
        public int scrapWaveClearBase { get => m_scrapWaveClearBase; set => m_scrapWaveClearBase = value; }
        public int currentWave { get => m_currentWave; set => m_currentWave = value; }
        public int enemiesDestroyed { get => m_enemiesDestroyed; set => m_enemiesDestroyed = value; }
        public float survivalTime { get => m_survivalTime; set => m_survivalTime = value; }
        public string gameOverReason { get => m_gameOverReason; set => m_gameOverReason = value; }

        public Sprite modernPanelBackdropSprite { get => m_modernPanelBackdropSprite; set => m_modernPanelBackdropSprite = value; }
        public Sprite modernPanelFrameSprite { get => m_modernPanelFrameSprite; set => m_modernPanelFrameSprite = value; }
        public Sprite modernButtonNormalSprite { get => m_modernButtonNormalSprite; set => m_modernButtonNormalSprite = value; }
        public Sprite modernButtonHoverSprite { get => m_modernButtonHoverSprite; set => m_modernButtonHoverSprite = value; }
        public Sprite modernButtonPressSprite { get => m_modernButtonPressSprite; set => m_modernButtonPressSprite = value; }
        public Sprite modernButtonHighlightSprite { get => m_modernButtonHighlightSprite; set => m_modernButtonHighlightSprite = value; }
        public Sprite modernCornerDetailSprite { get => m_modernCornerDetailSprite; set => m_modernCornerDetailSprite = value; }
        public Sprite modernDetailDividerSprite { get => m_modernDetailDividerSprite; set => m_modernDetailDividerSprite = value; }
        public Sprite modernLoadingHighlightSprite { get => m_modernLoadingHighlightSprite; set => m_modernLoadingHighlightSprite = value; }
        public TMP_FontAsset modernHeaderFont { get => m_modernHeaderFont; set => m_modernHeaderFont = value; }
        public TMP_FontAsset modernBodyFont { get => m_modernBodyFont; set => m_modernBodyFont = value; }
        public AudioClip modernHoverSfx { get => m_modernHoverSfx; set => m_modernHoverSfx = value; }
        public AudioClip modernClickSfx { get => m_modernClickSfx; set => m_modernClickSfx = value; }
        public AudioClip modernWhooshSfx { get => m_modernWhooshSfx; set => m_modernWhooshSfx = value; }

        // =====================================================================
        // UNITY LIFECYCLE
        // =====================================================================

        private void OnEnable()
        {
            Instance = this;
            EnsureEnemyPrefabLoaded();
            EnsureModernMenuAssetsLoaded();
            EnsureHUDElements();
            AudioManager.EnsureAudioManagerInScene();
        }

        private void OnDisable()
        {
            // Pastikan skala waktu tidak tertinggal dalam kondisi slow-mo atau pause saat komponen nonaktif.
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = k_FixedDeltaBase;
            }
        }

        private void Awake()
        {
            Instance = this;
            EnsureEnemyPrefabLoaded();
            EnsureModernMenuAssetsLoaded();
            AudioManager.EnsureAudioManagerInScene();
        }

        private void Start()
        {
            EnsureEnemyPrefabLoaded();
            EnsureModernMenuAssetsLoaded();
            EnsureEventSystemAndAudio();
            EnsureHUDElements();
            AudioManager.EnsureAudioManagerInScene();

            if (!Application.isPlaying) return;

            Time.timeScale = 1f;
            Time.fixedDeltaTime = k_FixedDeltaBase;
            IsPaused = false;
            IsGameOver = false;
            IsInDestructionSequence = false;

            // Terapkan durasi default 600s (10 menit) agar konsisten dengan desain misi saat ini.
            m_initialWaveDelay = 600.0f;
            m_timeBetweenWaves = 600.0f;
            m_waveDuration = 120.0f;
            m_baseEnemiesPerWave = 2;
            if (m_extraEnemiesPerWave < 1) m_extraEnemiesPerWave = 1;
            if (m_maxConcurrentEnemies < 12) m_maxConcurrentEnemies = 12;

            // Pastikan HP stasiun cukup kuat agar pertempuran terasa seimbang dan tidak mudah kalah instan.
            if (m_stationMaxHealth < 4500f) m_stationMaxHealth = 5000f;
            m_stationCurrentHealth = m_stationMaxHealth;
            m_currentWave = 0;
            m_enemiesDestroyed = 0;
            m_survivalTime = 0f;
            CurrentScrap = Mathf.Max(0, m_startingScrap);
            IsUpgradeMenuOpen = false;

            m_waitingForNextWave = true;
            m_waveInProgress = false;
            m_currentWaveTotalCountdown = m_initialWaveDelay;
            m_nextWaveCountdown = m_initialWaveDelay;

            // Pastikan pemain memulai misi di dalam stasiun dalam mode karakter.
            if (SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting)
            {
                SpaceshipController.Instance.SetPilotingMode(false);
            }

            // Pastikan sistem lingkungan interaktif, gravitasi orbital, & backdrop luar angkasa aktif.
            AsteroidGravityField.EnsureInScene();
            SpaceEnvironmentBackdrop.EnsureInScene();
            PowerTerminal.EnsurePowerTerminalInScene();
            // StationAlertLighting dinonaktifkan sesuai permintaan user.
            HoloTable.EnsureInScene();
            BattleAreaBoundary.EnsureInScene();

            if (m_pauseMenuPanel != null) m_pauseMenuPanel.SetActive(false);
            if (m_gameOverPanel != null) m_gameOverPanel.SetActive(false);

            UpdateHUDElements();
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                EnsureEnemyPrefabLoaded();
                EnsureModernMenuAssetsLoaded();
                EnsureHUDElements();
                return;
            }

            if (IsGameOver)
            {
                HandleGameOverMenuInput();
                UpdateMenuVisuals();
                return;
            }

            if (IsInDestructionSequence)
            {
                UpdateHUDElements();
                return;
            }

            // Lewati toggle pause jika Power Terminal modal sedang menangani tombol ESC.
            if (!IsUpgradeMenuOpen && WasPauseTogglePressed())
            {
                TogglePause();
                return;
            }

            if (IsPaused)
            {
                HandlePauseMenuInput();
                UpdateMenuVisuals();
                return;
            }

            float dt = Time.deltaTime;
            m_survivalTime += dt;

            // Perisai stasiun mengisi ulang secara pasif setelah tidak terkena serangan selama > 5.5 detik.
            if (m_stationCurrentHealth > 0f && m_stationCurrentHealth < m_stationMaxHealth &&
                (Time.time - m_lastStationHitTime > k_StationRechargeDelaySeconds))
            {
                m_stationCurrentHealth = Mathf.Min(m_stationMaxHealth, m_stationCurrentHealth + m_stationShieldRechargeRate * dt);
            }

            UpdateWaveLogic(dt);

#if UNITY_EDITOR
            // Shortcut debug editor: tekan K untuk skip delay, skip jeda wave, atau membersihkan wave aktif.
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            {
                if (m_waveInProgress)
                {
                    if (m_waveSpawnGraceTimer > 0f)
                    {
                        m_waveSpawnGraceTimer = 0f;
                        Debug.Log("[GameManager Debug] Enemy spawn delay skipped via K key.");
                    }
                    else
                    {
                        m_waveRemainingDuration = 0f;
                        foreach (var enemy in new List<EnemySpaceship>(EnemySpaceship.ActiveEnemies))
                        {
                            if (enemy != null) enemy.TakeDamage(99999f, transform);
                        }
                        Debug.Log("[GameManager Debug] Wave cleared via K key.");
                    }
                }
                else if (m_waitingForNextWave)
                {
                    m_nextWaveCountdown = 0.1f;
                    Debug.Log("[GameManager Debug] Pre-wave countdown skipped via K key.");
                }
            }
#endif

            UpdateHUDElements();
        }

        // =====================================================================
        // PUBLIC API — STASIUN, EKONOMI, KEHANCURAN & GAME OVER
        // =====================================================================

        /// <summary>Mengembalikan posisi pusat stasiun yang dijadikan target musuh.</summary>
        public Vector3 GetStationTargetPosition()
        {
            return m_stationCenterPosition;
        }

        /// <summary>Memberikan kerusakan pada perisai/lambung stasiun dan memicu sekuens kehancuran bila mencapai 0.</summary>
        public void DamageStation(float amount)
        {
            if (IsGameOver || IsInDestructionSequence) return;

            m_lastStationHitTime = Time.time;
            m_stationCurrentHealth = Mathf.Max(0f, m_stationCurrentHealth - amount);
            GameEvents.RaiseStationHealthChanged(m_stationCurrentHealth, m_stationMaxHealth);

            if (m_stationCurrentHealth <= 0f)
            {
                StartCoroutine(StationDestructionSequenceCoroutine());
            }
        }

        /// <summary>
        /// Memicu kamera slow-motion dan rangkaian ledakan bertahap saat pesawat pemain hancur
        /// sebelum menampilkan menu Game Over.
        /// </summary>
        public void TriggerPlayerShipDestruction(Vector3 shipPosition)
        {
            if (IsGameOver || IsInDestructionSequence) return;
            StartCoroutine(PlayerShipDestructionSequenceCoroutine(shipPosition));
        }

        /// <summary>Menambah jumlah Scrap pemain dan langsung memperbarui HUD.</summary>
        public void AddScrap(int amount)
        {
            if (amount <= 0) return;
            CurrentScrap += amount;
            GameEvents.RaiseScrapChanged(CurrentScrap);
            UpdateHUDElements();
        }

        /// <summary>Mencoba memotong Scrap pemain; mengembalikan false jika tidak mencukupi.</summary>
        public bool TrySpendScrap(int cost)
        {
            if (cost < 0 || CurrentScrap < cost) return false;
            CurrentScrap -= cost;
            GameEvents.RaiseScrapChanged(CurrentScrap);
            UpdateHUDElements();
            return true;
        }

        /// <summary>Memulihkan perisai stasiun berdasarkan persentase ternormalisasi (0..1).</summary>
        public bool RepairStationPercent(float normalizedPercent)
        {
            if (m_stationCurrentHealth >= m_stationMaxHealth - 0.5f) return false;
            m_stationCurrentHealth = Mathf.Min(
                m_stationMaxHealth,
                m_stationCurrentHealth + m_stationMaxHealth * Mathf.Clamp01(normalizedPercent)
            );
            GameEvents.RaiseStationHealthChanged(m_stationCurrentHealth, m_stationMaxHealth);
            UpdateHUDElements();
            return true;
        }

        /// <summary>Dipanggil saat musuh hancur untuk memperbarui skor, hadiah Scrap, dan target lock-on.</summary>
        public void OnEnemyDestroyed(EnemySpaceship destroyedEnemy)
        {
            m_enemiesDestroyed++;

            int killReward = m_scrapPerKillBase + Mathf.Max(0, m_currentWave - 1) * 5;
            AddScrap(killReward);

            // Jika musuh yang hancur sedang di-lock pemain, alihkan lock ke musuh terdekat berikutnya.
            if (SpaceshipController.Instance != null && SpaceshipController.Instance.LockedEnemy == destroyedEnemy)
            {
                SpaceshipController.Instance.OnLockedEnemyDestroyed(destroyedEnemy);
            }
        }

        /// <summary>Mengakhiri misi, memulihkan timeScale, dan membuka panel Game Over.</summary>
        public void TriggerGameOver(string reason)
        {
            if (IsGameOver) return;

            IsGameOver = true;
            IsPaused = false;
            IsInDestructionSequence = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = k_FixedDeltaBase;
            m_gameOverReason = reason;

            if (SpaceshipController.Instance != null)
            {
                SpaceshipController.Instance.StopRumble();
            }

            if (m_pauseMenuPanel != null)
            {
                m_pauseMenuPanel.SetActive(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            m_selectedGameOverButtonIndex = 0;
            EnsureHUDElements();
            UpdateHUDElements();

            if (m_gameOverPanel != null)
            {
                m_gameOverPanel.SetActive(true);
            }

            PlayUISound(m_modernWhooshSfx, 0.9f);
            UpdateMenuVisuals();
            GameEvents.RaiseGameOver(reason);
        }

        /// <summary>Menampilkan banner peringatan atau status wave pada HUD.</summary>
        public void ShowWaveBanner(string title, string subtitle = "", float duration = 3.5f)
        {
            EnsureHUDElements();
            m_activeWaveAlertHeader = title;
            m_activeWaveAlertSub = subtitle;
            m_waveBannerHideTime = Time.unscaledTime + duration;

            if (m_waveBannerPanel != null)
            {
                m_waveBannerPanel.SetActive(true);
            }
        }

        /// <summary>Memutar klip audio UI non-spasial yang tetap terdengar saat game di-pause.</summary>
        public void PlayUISound(AudioClip clip, float volume = 0.8f)
        {
            if (!Application.isPlaying || clip == null) return;
            EnsureEventSystemAndAudio();
            if (m_uiAudioSource != null)
            {
                m_uiAudioSource.PlayOneShot(clip, volume);
            }
        }

        /// <summary>Memastikan objek GameManager tersedia dan terinisialisasi di scene GamePlay aktif.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void EnsureGameManagerInScene()
        {
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() && activeScene.name != "GamePlay" && !string.IsNullOrEmpty(activeScene.name))
            {
                return;
            }

            GameManager existing = FindAnyObjectByType<GameManager>();
            if (existing == null)
            {
                GameObject gmObj = GameObject.Find("GameManager");
                if (gmObj == null)
                {
                    gmObj = new GameObject("GameManager");
                }
                existing = gmObj.GetComponent<GameManager>();
                if (existing == null)
                {
                    existing = gmObj.AddComponent<GameManager>();
                }
#if UNITY_EDITOR
                if (!Application.isPlaying && activeScene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
                }
#endif
            }

            existing.EnsureEnemyPrefabLoaded();
            existing.EnsureModernMenuAssetsLoaded();
            existing.EnsureHUDElements();
        }

        // =====================================================================
        // PRIVATE HELPERS — DESTRUCTION SEQUENCES & ASSET LOADING
        // =====================================================================

        private IEnumerator StationDestructionSequenceCoroutine()
        {
            IsInDestructionSequence = true;
            IsPaused = false;
            if (m_pauseMenuPanel != null) m_pauseMenuPanel.SetActive(false);

            Time.timeScale = k_DestructionTimeScale;
            Time.fixedDeltaTime = k_FixedDeltaBase * Time.timeScale;

            ThirdPersonCamera tpCam = (Camera.main != null)
                ? Camera.main.GetComponent<ThirdPersonCamera>()
                : FindAnyObjectByType<ThirdPersonCamera>();
            if (tpCam != null)
            {
                tpCam.StartDestructionCinematic(m_stationCenterPosition, 52f);
            }

            ShowWaveBanner(
                "CRITICAL FAILURE — SPACE STATION DESTROYED!",
                "CORE REACTOR BREACH DETECTED",
                10f
            );

            Vector3[] blastOffsets = new Vector3[]
            {
                Vector3.zero,
                new Vector3(14f, 5f, -10f),
                new Vector3(-16f, 7f, 12f),
                new Vector3(8f, -3f, 15f),
                new Vector3(-12f, 4f, -14f),
                new Vector3(0f, 10f, 0f)
            };
            float[] blastScales = new float[] { 2.4f, 1.7f, 1.8f, 1.6f, 1.9f, 2.8f };

            for (int i = 0; i < blastOffsets.Length; i++)
            {
                SpaceshipExplosion.Spawn(m_stationCenterPosition + blastOffsets[i], blastScales[i]);
                SpaceshipController.TriggerGamepadRumble(0.95f, 1.0f, 0.55f);
                yield return new WaitForSecondsRealtime(0.48f);
            }

            yield return new WaitForSecondsRealtime(0.65f);

            if (tpCam != null)
            {
                tpCam.StopDestructionCinematic();
            }

            Time.timeScale = 1f;
            Time.fixedDeltaTime = k_FixedDeltaBase;
            IsInDestructionSequence = false;

            TriggerGameOver("SPACE STATION DESTROYED BY ENEMY FLEET");
        }

        private IEnumerator PlayerShipDestructionSequenceCoroutine(Vector3 shipPos)
        {
            IsInDestructionSequence = true;
            IsPaused = false;
            if (m_pauseMenuPanel != null) m_pauseMenuPanel.SetActive(false);

            Time.timeScale = k_DestructionTimeScale;
            Time.fixedDeltaTime = k_FixedDeltaBase * Time.timeScale;

            ThirdPersonCamera tpCam = (Camera.main != null)
                ? Camera.main.GetComponent<ThirdPersonCamera>()
                : FindAnyObjectByType<ThirdPersonCamera>();
            if (tpCam != null)
            {
                tpCam.StartDestructionCinematic(shipPos, 20f);
            }

            ShowWaveBanner(
                "CRITICAL HULL BREACH — INTERCEPTOR DESTROYED!",
                "EJECTION SYSTEM OFFLINE",
                10f
            );

            Vector3[] shipBlastOffsets = new Vector3[]
            {
                Vector3.zero,
                new Vector3(2.2f, 0.6f, -1.8f),
                new Vector3(-2.4f, -0.4f, 1.5f),
                new Vector3(0f, 0.5f, 0f)
            };
            float[] shipBlastScales = new float[] { 1.45f, 1.15f, 1.25f, 1.85f };

            for (int i = 0; i < shipBlastOffsets.Length; i++)
            {
                SpaceshipExplosion.Spawn(shipPos + shipBlastOffsets[i], shipBlastScales[i]);
                SpaceshipController.TriggerGamepadRumble(1.0f, 1.0f, 0.55f);
                yield return new WaitForSecondsRealtime(0.55f);
            }

            yield return new WaitForSecondsRealtime(0.65f);

            if (tpCam != null)
            {
                tpCam.StopDestructionCinematic();
            }

            Time.timeScale = 1f;
            Time.fixedDeltaTime = k_FixedDeltaBase;
            IsInDestructionSequence = false;

            TriggerGameOver("PLAYER SPACESHIP DESTROYED IN COMBAT");
        }

        private void EnsureEnemyPrefabLoaded()
        {
            if (m_enemyShipPrefab != null) return;

            m_enemyShipPrefab = Resources.Load<GameObject>("StarSparrow17");

#if UNITY_EDITOR
            if (m_enemyShipPrefab == null)
            {
                m_enemyShipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow17.prefab");
                if (m_enemyShipPrefab == null)
                {
                    m_enemyShipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow17.prefab");
                }
            }
#endif
        }

        private void EnsureModernMenuAssetsLoaded()
        {
#if UNITY_EDITOR
            if (m_modernPanelBackdropSprite == null)
                m_modernPanelBackdropSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Frames/Panel 1920x1080px.png");
            if (m_modernPanelFrameSprite == null)
                m_modernPanelFrameSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Frames/Panel Frame 512px.png");
            if (m_modernButtonNormalSprite == null)
                m_modernButtonNormalSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Buttons/Button Fram 256px.png");
            if (m_modernButtonHoverSprite == null)
                m_modernButtonHoverSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Buttons/Button Frame Hover 256px.png");
            if (m_modernButtonPressSprite == null)
                m_modernButtonPressSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Buttons/Button Frame Press 256px.png");
            if (m_modernButtonHighlightSprite == null)
                m_modernButtonHighlightSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Buttons/Button Highlighted 256px.png");
            if (m_modernCornerDetailSprite == null)
                m_modernCornerDetailSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Misc/Corner Detail 256px.png");
            if (m_modernDetailDividerSprite == null)
                m_modernDetailDividerSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Misc/Detail 1 256px.png");
            if (m_modernLoadingHighlightSprite == null)
                m_modernLoadingHighlightSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/SlimUI/Modern Menu 1/Graphics/Misc/LoadingHighlight 512px.png");

            if (m_modernHeaderFont == null)
                m_modernHeaderFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/SlimUI/Modern Menu 1/Fonts/LATO-BOLD SDF.asset");
            if (m_modernBodyFont == null)
                m_modernBodyFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/SlimUI/Modern Menu 1/Fonts/RUBIK-BOLD SDF.asset");

            if (m_modernHoverSfx == null)
                m_modernHoverSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/SlimUI/Modern Menu 1/Audio/Clicks/SFX_Click_Mechanical.mp3");
            if (m_modernClickSfx == null)
                m_modernClickSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/SlimUI/Modern Menu 1/Audio/Clicks/SFX_Click_Punch.ogg");
            if (m_modernWhooshSfx == null)
                m_modernWhooshSfx = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/SlimUI/Modern Menu 1/Audio/Clicks/SFX_Click_Whoosh.mp3");
#endif
        }

        private void EnsureEventSystemAndAudio()
        {
            if (Application.isPlaying && EventSystem.current == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }

            if (m_uiAudioSource == null)
            {
                m_uiAudioSource = GetComponent<AudioSource>();
                if (m_uiAudioSource == null)
                {
                    m_uiAudioSource = gameObject.AddComponent<AudioSource>();
                }
                m_uiAudioSource.playOnAwake = false;
                m_uiAudioSource.ignoreListenerPause = true;
                m_uiAudioSource.spatialBlend = 0f;
            }
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void EditorAutoSetupGameManager()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return;
                EnsureGameManagerInScene();
            };
        }
#endif
    }
}
