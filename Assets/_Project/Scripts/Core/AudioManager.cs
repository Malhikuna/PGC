using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Pengelola audio terpusat untuk SFX (blaster, laser alien, ledakan, afterburner)
    /// serta transisi antara audio interior stasiun dan ambience luar angkasa (space.mp3).
    /// </summary>
    [ExecuteAlways]
    public partial class AudioManager : MonoBehaviour
    {
        private struct StationAudioState
        {
            public AudioSource source;
            public bool wasMuted;
            public bool wasPlaying;
            public float originalVolume;
        }

        [Header("Audio Clips (Assets/_Project/Audio)")]
        [FormerlySerializedAs("blasterShotClip")]
        [Tooltip("SFX tembakan blaster pesawat.")]
        [SerializeField] private AudioClip m_blasterShotClip;

        [FormerlySerializedAs("spaceAmbienceClip")]
        [Tooltip("Ambience luar angkasa saat mode pesawat aktif.")]
        [SerializeField] private AudioClip m_spaceAmbienceClip;

        [Header("Explosion SFX (Cartoonish Arcade Sci-Fi)")]
        [FormerlySerializedAs("shipExplosionClips")]
        [Tooltip("3 variasi ledakan pesawat musuh.")]
        [SerializeField] private AudioClip[] m_shipExplosionClips = new AudioClip[3];

        [FormerlySerializedAs("bigExplosionClip")]
        [Tooltip("Ledakan besar untuk stasiun atau pesawat pemain.")]
        [SerializeField] private AudioClip m_bigExplosionClip;

        [FormerlySerializedAs("killConfirmPopClip")]
        [Tooltip("Bunyi konfirmasi pop saat pemain menghancurkan musuh.")]
        [SerializeField] private AudioClip m_killConfirmPopClip;

        [FormerlySerializedAs("afterburnerBoostClip")]
        [Tooltip("SFX ignition & raungan turbin Overdrive NOS (R3/C).")]
        [SerializeField] private AudioClip m_afterburnerBoostClip;

        [Header("Alien FPS Weapon SFX")]
        [FormerlySerializedAs("alienLaserShotClips")]
        [Tooltip("3 variasi tembakan senjata laser alien 1st-person.")]
        [SerializeField] private AudioClip[] m_alienLaserShotClips = new AudioClip[3];

        [FormerlySerializedAs("alienLaserImpactClips")]
        [Tooltip("2 variasi tumbukan/ricochet laser alien.")]
        [SerializeField] private AudioClip[] m_alienLaserImpactClips = new AudioClip[2];

        [Header("Volume Settings")]
        [FormerlySerializedAs("playerBlasterVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_playerBlasterVolume = 0.72f;

        [FormerlySerializedAs("alienLaserVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_alienLaserVolume = 0.84f;

        [FormerlySerializedAs("alienLaserImpactVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_alienLaserImpactVolume = 0.62f;

        [FormerlySerializedAs("npcBlasterVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_npcBlasterVolume = 0.28f;

        [FormerlySerializedAs("spaceAmbienceVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_spaceAmbienceVolume = 0.80f;

        [FormerlySerializedAs("explosionVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_explosionVolume = 0.88f;

        [FormerlySerializedAs("killConfirmVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_killConfirmVolume = 0.34f;

        [FormerlySerializedAs("afterburnerVolume")]
        [Range(0f, 1f)] [SerializeField] private float m_afterburnerVolume = 0.85f;

        private readonly List<StationAudioState> m_cachedStationSources = new List<StationAudioState>();
        private AudioSource m_sfxSource;
        private AudioSource m_alienWeaponSource;
        private AudioSource m_explosionSource;
        private AudioSource m_confirmSource;
        private AudioSource m_spaceAmbienceSource;

        private bool m_isSpaceshipAudioActive;
        private float m_lastPlayerShotSfxTime = -10f;
        private float m_lastAlienShotSfxTime = -10f;
        private int m_lastAlienShotClipIndex = -1;
        private float m_lastAlienImpactSfxTime = -10f;
        private int m_lastAlienImpactClipIndex = -1;
        private float m_lastNpcShotSfxTime = -10f;
        private float m_lastExplosionSfxTime = -10f;
        private int m_lastExplosionClipIndex = -1;
        private float m_ambienceDuckMultiplier = 1f;
        private float m_ambienceDuckHoldUntil = -10f;

        /// <summary>Instance singleton aktif AudioManager di scene.</summary>
        public static AudioManager Instance { get; private set; }

        public AudioClip blasterShotClip { get => m_blasterShotClip; set => m_blasterShotClip = value; }
        public AudioClip spaceAmbienceClip { get => m_spaceAmbienceClip; set => m_spaceAmbienceClip = value; }
        public AudioClip[] shipExplosionClips { get => m_shipExplosionClips; set => m_shipExplosionClips = value; }
        public AudioClip bigExplosionClip { get => m_bigExplosionClip; set => m_bigExplosionClip = value; }
        public AudioClip killConfirmPopClip { get => m_killConfirmPopClip; set => m_killConfirmPopClip = value; }
        public AudioClip afterburnerBoostClip { get => m_afterburnerBoostClip; set => m_afterburnerBoostClip = value; }
        public AudioClip[] alienLaserShotClips { get => m_alienLaserShotClips; set => m_alienLaserShotClips = value; }
        public AudioClip[] alienLaserImpactClips { get => m_alienLaserImpactClips; set => m_alienLaserImpactClips = value; }

        public float playerBlasterVolume { get => m_playerBlasterVolume; set => m_playerBlasterVolume = value; }
        public float alienLaserVolume { get => m_alienLaserVolume; set => m_alienLaserVolume = value; }
        public float alienLaserImpactVolume { get => m_alienLaserImpactVolume; set => m_alienLaserImpactVolume = value; }
        public float npcBlasterVolume { get => m_npcBlasterVolume; set => m_npcBlasterVolume = value; }
        public float spaceAmbienceVolume { get => m_spaceAmbienceVolume; set => m_spaceAmbienceVolume = value; }
        public float explosionVolume { get => m_explosionVolume; set => m_explosionVolume = value; }
        public float killConfirmVolume { get => m_killConfirmVolume; set => m_killConfirmVolume = value; }
        public float afterburnerVolume { get => m_afterburnerVolume; set => m_afterburnerVolume = value; }

        private void OnEnable()
        {
            Instance = this;
            EnsureAudioClipsLoaded();
            EnsureAudioSources();
            GameEvents.OnPilotingModeChanged += HandlePilotingModeChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPilotingModeChanged -= HandlePilotingModeChanged;
        }

        private void HandlePilotingModeChanged(bool isPiloting)
        {
            SetSpaceshipAudioMode(isPiloting);
        }

        private void Awake()
        {
            Instance = this;
            EnsureAudioClipsLoaded();
            EnsureAudioSources();
        }

        private void Start()
        {
            EnsureAudioClipsLoaded();
            EnsureAudioSources();

            if (!Application.isPlaying) return;

            bool piloting = SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting;
            SetSpaceshipAudioMode(piloting, forceRefresh: true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            // Pulihkan volume ambience luar angkasa perlahan setelah ducking ledakan/overdrive
            if (m_spaceAmbienceSource != null && m_spaceAmbienceSource.isPlaying)
            {
                float targetMult = Time.unscaledTime < m_ambienceDuckHoldUntil ? m_ambienceDuckMultiplier : 1f;
                if (Time.unscaledTime >= m_ambienceDuckHoldUntil && m_ambienceDuckMultiplier < 1f)
                {
                    m_ambienceDuckMultiplier = Mathf.MoveTowards(m_ambienceDuckMultiplier, 1f, Time.unscaledDeltaTime * 1.85f);
                    targetMult = m_ambienceDuckMultiplier;
                }
                m_spaceAmbienceSource.volume = m_spaceAmbienceVolume * targetMult;
            }
        }

        /// <summary>
        /// Memuat seluruh AudioClip dari Resources (atau AssetDatabase di Editor) jika slot Inspector kosong.
        /// </summary>
        public void EnsureAudioClipsLoaded()
        {
            if (m_blasterShotClip == null) m_blasterShotClip = LoadClipFallback("blaster-shot", "Assets/_Project/Audio/blaster-shot.mp3");
            if (m_spaceAmbienceClip == null) m_spaceAmbienceClip = LoadClipFallback("space", "Assets/_Project/Audio/space.mp3");
            if (m_bigExplosionClip == null) m_bigExplosionClip = LoadClipFallback("explosion_big", "Assets/_Project/Audio/explosion_big.wav");
            if (m_killConfirmPopClip == null) m_killConfirmPopClip = LoadClipFallback("explosion_confirm", "Assets/_Project/Audio/explosion_confirm.wav");
            if (m_afterburnerBoostClip == null) m_afterburnerBoostClip = LoadClipFallback("afterburner_boost", "Assets/_Project/Audio/afterburner_boost.wav");

            EnsureClipArrayLoaded(ref m_shipExplosionClips, 3, "explosion_ship_0", ".wav");
            EnsureClipArrayLoaded(ref m_alienLaserShotClips, 3, "alien_laser_shot_0", ".wav");
            EnsureClipArrayLoaded(ref m_alienLaserImpactClips, 2, "alien_laser_impact_0", ".wav");
        }

        /// <summary>
        /// Berpindah antara audio interior stasiun (On-Foot) dan ambience luar angkasa (Spaceship Mode).
        /// </summary>
        public void SetSpaceshipAudioMode(bool inSpaceshipMode, bool forceRefresh = false)
        {
            if (!Application.isPlaying) return;
            if (!forceRefresh && m_isSpaceshipAudioActive == inSpaceshipMode) return;

            m_isSpaceshipAudioActive = inSpaceshipMode;
            EnsureAudioClipsLoaded();
            EnsureAudioSources();

            if (inSpaceshipMode)
            {
                MuteAndCacheStationSources();
                if (m_spaceAmbienceSource != null && m_spaceAmbienceClip != null)
                {
                    m_spaceAmbienceSource.clip = m_spaceAmbienceClip;
                    m_spaceAmbienceSource.volume = m_spaceAmbienceVolume;
                    m_spaceAmbienceSource.mute = false;
                    if (!m_spaceAmbienceSource.isPlaying) m_spaceAmbienceSource.Play();
                }
            }
            else
            {
                if (m_spaceAmbienceSource != null && m_spaceAmbienceSource.isPlaying)
                {
                    m_spaceAmbienceSource.Stop();
                }
                RestoreStationSources();
            }
        }

        /// <summary>
        /// Memastikan AudioManager tersedia di scene GamePlay dan seluruh AudioSource sudah siap.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void EnsureAudioManagerInScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            bool isSupportedScene = !activeScene.IsValid()
                || string.IsNullOrEmpty(activeScene.name)
                || activeScene.name == "GamePlay"
                || activeScene.name.StartsWith("Gym_");
            if (!isSupportedScene)
            {
                return;
            }

            AudioManager existing = FindAnyObjectByType<AudioManager>();
            if (existing == null)
            {
                GameObject amObj = GameObject.Find("AudioManager");
                if (amObj == null) amObj = new GameObject("AudioManager");
                existing = amObj.GetComponent<AudioManager>();
                if (existing == null) existing = amObj.AddComponent<AudioManager>();
#if UNITY_EDITOR
                if (!Application.isPlaying && activeScene.IsValid())
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
                }
#endif
            }

            existing.EnsureAudioClipsLoaded();
            existing.EnsureAudioSources();
        }

        private void EnsureAudioSources()
        {
            m_sfxSource = GetOrCreateChildSource("SFX_BlasterSource", loop: false);
            m_alienWeaponSource = GetOrCreateChildSource("SFX_AlienWeaponSource", loop: false);
            m_explosionSource = GetOrCreateChildSource("SFX_ExplosionSource", loop: false);
            m_confirmSource = GetOrCreateChildSource("SFX_ConfirmSource", loop: false);
            m_spaceAmbienceSource = GetOrCreateChildSource("Ambience_SpaceSource", loop: true);

            m_spaceAmbienceSource.volume = m_spaceAmbienceVolume;
            if (m_spaceAmbienceClip != null && m_spaceAmbienceSource.clip != m_spaceAmbienceClip)
            {
                m_spaceAmbienceSource.clip = m_spaceAmbienceClip;
            }
        }

        private AudioSource GetOrCreateChildSource(string childName, bool loop)
        {
            Transform trans = transform.Find(childName);
            GameObject obj = trans != null ? trans.gameObject : new GameObject(childName);
            if (trans == null) obj.transform.SetParent(transform, false);

            AudioSource src = obj.GetComponent<AudioSource>();
            if (src == null) src = obj.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private void MuteAndCacheStationSources()
        {
            m_cachedStationSources.Clear();
            AudioSource[] allSources = FindObjectsByType<AudioSource>();

            for (int i = 0; i < allSources.Length; i++)
            {
                AudioSource src = allSources[i];
                if (src == null) continue;

                // Jangan mute sumber milik AudioManager sendiri atau UI milik GameManager
                if (src == m_sfxSource || src == m_spaceAmbienceSource || src.transform.IsChildOf(transform)) continue;
                if (GameManager.Instance != null && src.gameObject == GameManager.Instance.gameObject) continue;

                m_cachedStationSources.Add(new StationAudioState
                {
                    source = src,
                    wasMuted = src.mute,
                    wasPlaying = src.isPlaying,
                    originalVolume = src.volume
                });

                src.mute = true;
                if (src.isPlaying && src.loop) src.Pause();
            }
        }

        private void RestoreStationSources()
        {
            for (int i = 0; i < m_cachedStationSources.Count; i++)
            {
                StationAudioState state = m_cachedStationSources[i];
                if (state.source == null) continue;

                state.source.mute = state.wasMuted;
                state.source.volume = state.originalVolume;
                if (state.wasPlaying && !state.source.isPlaying)
                {
                    state.source.UnPause();
                    if (!state.source.isPlaying) state.source.Play();
                }
            }
            m_cachedStationSources.Clear();
        }

        private static AudioClip LoadClipFallback(string resourceName, string editorAssetPath)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourceName);
#if UNITY_EDITOR
            if (clip == null) clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(editorAssetPath);
#endif
            return clip;
        }

        private static void EnsureClipArrayLoaded(ref AudioClip[] clips, int requiredLength, string prefix, string extension)
        {
            if (clips == null || clips.Length < requiredLength) clips = new AudioClip[requiredLength];
            for (int i = 0; i < requiredLength; i++)
            {
                if (clips[i] == null)
                {
                    string resName = $"{prefix}{i + 1}";
                    clips[i] = LoadClipFallback(resName, $"Assets/_Project/Audio/{resName}{extension}");
                }
            }
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void EditorAutoSetupAudioManager()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return;
                EnsureAudioManagerInScene();
            };
        }
#endif
    }
}
