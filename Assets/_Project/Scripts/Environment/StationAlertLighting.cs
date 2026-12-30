using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Spaceship;
using UnityEngine;
using UnityEngine.Serialization;

namespace SpaceDorr.Environment
{
    /// <summary>
    /// Smart Environment: Emergency Klaxon Lighting & Procedural Siren for Asteroid Bastion.
    /// Uses dedicated ceiling emergency beacon lights (intensity = 0 during calm state) so
    /// original room lights, Asteroid Layer 8 lights, and Spaceship lighting rigs remain 100% untouched.
    /// Activates crimson pulsing beacons + synthesized sci-fi klaxon alert during pre-launch countdown (<= 10s),
    /// launch scramble (6s), or when the station is under enemy attack.
    /// </summary>
    public class StationAlertLighting : MonoBehaviour
    {
        public static StationAlertLighting Instance { get; private set; }

        [Header("Alert Thresholds & Visuals")]
        [Tooltip("Master toggle to enable/disable emergency beacon lighting.")]
        [FormerlySerializedAs("enableAlertLighting")]
        [SerializeField] private bool m_enableAlertLighting = false;
        [Tooltip("Remaining countdown seconds before wave start to trigger crimson alert lighting.")]
        [FormerlySerializedAs("preLaunchAlertThreshold")]
        [SerializeField] private float m_preLaunchAlertThreshold = 10.0f;
        [Tooltip("Beacon light color during emergency alert.")]
        [FormerlySerializedAs("alertColor")]
        [SerializeField] private Color m_alertColor = new Color(1.0f, 0.10f, 0.12f, 1.0f);
        [Tooltip("Peak intensity of each emergency beacon light.")]
        [FormerlySerializedAs("maxBeaconIntensity")]
        [SerializeField] private float m_maxBeaconIntensity = 18.0f;
        [Tooltip("Range of each emergency beacon light.")]
        [FormerlySerializedAs("beaconRange")]
        [SerializeField] private float m_beaconRange = 18.0f;
        [Tooltip("Pulse frequency in Hz during pre-launch / combat alert.")]
        [FormerlySerializedAs("pulseSpeed")]
        [SerializeField] private float m_pulseSpeed = 5.5f;

        [Header("Procedural Klaxon Siren Audio")]
        [FormerlySerializedAs("enableSirenAudio")]
        [SerializeField] private bool m_enableSirenAudio = true;
        [Range(0f, 0.5f)]
        [FormerlySerializedAs("sirenVolume")]
        [SerializeField] private float m_sirenVolume = 0.16f;
        [FormerlySerializedAs("sirenInterval")]
        [SerializeField] private float m_sirenInterval = 1.6f;

        public bool enableAlertLighting { get => m_enableAlertLighting; set => m_enableAlertLighting = value; }
        public float preLaunchAlertThreshold { get => m_preLaunchAlertThreshold; set => m_preLaunchAlertThreshold = value; }
        public Color alertColor { get => m_alertColor; set => m_alertColor = value; }
        public float maxBeaconIntensity { get => m_maxBeaconIntensity; set => m_maxBeaconIntensity = value; }
        public float beaconRange { get => m_beaconRange; set => m_beaconRange = value; }
        public float pulseSpeed { get => m_pulseSpeed; set => m_pulseSpeed = value; }
        public bool enableSirenAudio { get => m_enableSirenAudio; set => m_enableSirenAudio = value; }
        public float sirenVolume { get => m_sirenVolume; set => m_sirenVolume = value; }
        public float sirenInterval { get => m_sirenInterval; set => m_sirenInterval = value; }


        private Light[] emergencyBeacons;
        private AudioSource sirenSource;
        private AudioClip proceduralKlaxonClip;
        private float nextSirenTime = 0f;
        private float currentAlertBlend = 0f;

        public static StationAlertLighting EnsureInScene()
        {
            if (Instance != null) return Instance;

            StationAlertLighting existing = FindAnyObjectByType<StationAlertLighting>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            Vector3 centerPos = new Vector3(3.2f, 3.2f, 0f);
            MovementInput player = FindAnyObjectByType<MovementInput>();
            if (player != null)
            {
                centerPos = player.transform.position + Vector3.up * 3.2f;
            }

            GameObject rigObj = new GameObject("Station_EmergencyAlertLighting");
            rigObj.transform.position = centerPos;
            StationAlertLighting alert = rigObj.AddComponent<StationAlertLighting>();
            return alert;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetupBeaconsAndAudio();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void SetupBeaconsAndAudio()
        {
            Vector3[] localOffsets = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 7.5f),
                new Vector3(0f, 0f, -7.5f)
            };

            emergencyBeacons = new Light[localOffsets.Length];
            for (int i = 0; i < localOffsets.Length; i++)
            {
                string bName = $"EmergencyBeacon_{i + 1}";
                Transform existing = transform.Find(bName);
                GameObject bObj = existing != null ? existing.gameObject : new GameObject(bName);
                if (existing == null) bObj.transform.SetParent(transform, false);

                bObj.transform.localPosition = localOffsets[i];
                Light l = bObj.GetComponent<Light>();
                if (l == null) l = bObj.AddComponent<Light>();

                l.type = LightType.Point;
                l.color = alertColor;
                l.range = beaconRange;
                l.intensity = 0f;
                l.shadows = LightShadows.None;
                // Only illuminate Default layer (Layer 0); never affect Asteroid (Layer 8)
                l.cullingMask = 1 << 0;
                emergencyBeacons[i] = l;
            }

            sirenSource = GetComponent<AudioSource>();
            if (sirenSource == null) sirenSource = gameObject.AddComponent<AudioSource>();
            sirenSource.playOnAwake = false;
            sirenSource.spatialBlend = 0f; // Clean 2D interior ambience alert
            proceduralKlaxonClip = GenerateKlaxonClip();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (!enableAlertLighting)
            {
                SetBeaconsIntensity(0f);
                return;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver || gm.IsPaused)
            {
                SetBeaconsIntensity(0f);
                return;
            }

            bool preLaunchAlert = gm.IsWaitingForNextWave && gm.NextWaveCountdown <= preLaunchAlertThreshold;
            bool launchScramble = gm.IsWaveInProgress && gm.WaveSpawnGraceTimer > 0f;
            bool underAttack = gm.IsStationUnderAttack;

            bool isAlertActive = preLaunchAlert || launchScramble || underAttack;

            float targetBlend = isAlertActive ? 1f : 0f;
            currentAlertBlend = Mathf.MoveTowards(currentAlertBlend, targetBlend, Time.deltaTime * 3.5f);

            if (currentAlertBlend > 0.005f)
            {
                float speed = underAttack ? pulseSpeed * 1.45f : pulseSpeed;
                float wave = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(Time.time * speed));
                SetBeaconsIntensity(maxBeaconIntensity * wave * currentAlertBlend);

                // Play synthesized klaxon siren only while player is inside the station (Operator Mode)
                bool inStationInterior = SpaceshipController.Instance == null || !SpaceshipController.Instance.isPiloting;
                if (enableSirenAudio && inStationInterior && isAlertActive && Time.time >= nextSirenTime)
                {
                    nextSirenTime = Time.time + sirenInterval;
                    if (sirenSource != null && proceduralKlaxonClip != null)
                    {
                        sirenSource.PlayOneShot(proceduralKlaxonClip, sirenVolume);
                    }
                }
            }
            else
            {
                SetBeaconsIntensity(0f);
            }
        }

        private void SetBeaconsIntensity(float intensity)
        {
            if (emergencyBeacons == null) return;
            for (int i = 0; i < emergencyBeacons.Length; i++)
            {
                if (emergencyBeacons[i] != null)
                {
                    emergencyBeacons[i].color = alertColor;
                    emergencyBeacons[i].intensity = intensity;
                }
            }
        }

        /// <summary>
        /// Synthesizes a clean dual-tone sci-fi station klaxon alert clip at runtime (no external audio asset needed).
        /// </summary>
        private static AudioClip GenerateKlaxonClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.55f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float norm = t / duration;

                // Smooth attack & release envelope
                float env = Mathf.Sin(norm * Mathf.PI);
                // Sweeping dual-tone sci-fi alarm (440 Hz -> 330 Hz)
                float freq1 = Mathf.Lerp(520f, 360f, norm);
                float freq2 = freq1 * 1.25f;

                float s = 0.6f * Mathf.Sin(2f * Mathf.PI * freq1 * t)
                        + 0.4f * Mathf.Sin(2f * Mathf.PI * freq2 * t);
                data[i] = s * env * 0.5f;
            }

            AudioClip clip = AudioClip.Create("Procedural_StationKlaxon", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
