using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using SpaceDorr.Core;
using SpaceDorr.Player;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Efek ledakan pesawat 3D anime cel-shaded multi-tahap (terinspirasi @ducvu_fx):
    /// 1. Stage 1 (0,00-0,24s): Kilatan inti putih-pink + 18 duri impak 3D + 2 cincin shockwave 3D miring.
    /// 2. Stage 2 (0,00-1,50s): 26 lobe awan icosphere 3D lokal dengan 2-oktaf billowing, cel-shading 4-band,
    ///    dan dissolve lubang bulat 3D Voronoi.
    /// 3. Stage 3 (0,085s): Ledakan sekunder off-center untuk ritme dua ketukan.
    /// 4. Stage 4 (0,00-1,45s): 10 serpihan lambung 3D berputar dengan jejak plasma neon.
    /// 5. Stage 5 (0,00-1,60s): Micro-dots bercahaya, jarum plasma cepat, lampu HDR, shake kamera, dan hit-stop.
    /// </summary>
    public partial class SpaceshipExplosion : MonoBehaviour
    {
        private const float k_TotalDuration = 1.75f;

        private static readonly int s_propPuffData = Shader.PropertyToID("_PuffData");
        private static readonly int s_propPuffStyle = Shader.PropertyToID("_PuffStyle");
        private static readonly int s_propExplosionCenter = Shader.PropertyToID("_ExplosionCenter");
        private static readonly int s_propEdgeWidth = Shader.PropertyToID("_EdgeWidth");
        private static readonly int s_propColor = Shader.PropertyToID("_Color");
        private static readonly int s_propIntensity = Shader.PropertyToID("_Intensity");

        // Status hit-stop global dengan deadline bersama agar aman saat kill beruntun
        private static double s_hitStopDeadlineRealtime;
        private static double s_lastHitStopTriggerRealtime = -10.0;
        private static float s_savedPreHitStopTimeScale = 1.0f;
        private static bool s_hitStopActive;

        private struct CloudPuff
        {
            public Transform transform;
            public MeshRenderer renderer;
            public Vector3 startOffset;
            public Vector3 endOffset;
            public Vector3 jetAxis;
            public Quaternion baseRotation;
            public Vector3 angularVelocity;
            public float peakDiameter;
            public float birthDelay;
            public float lifetime;
            public float popDuration;
            public float dissolveStart;
            public float seed;
            public float heatBias;
            public float wobbleAmp;
            public float noiseScale;
            public float rimStrength;
            public float peakStretch;
            public bool active;
        }

        private struct DebrisShard
        {
            public Transform transform;
            public MeshRenderer renderer;
            public TrailRenderer trail;
            public Vector3 velocity;
            public Vector3 angularVelocity;
            public Vector3 baseScale;
            public float lifetime;
            public float drag;
            public float seed;
            public bool active;
        }

        private float m_elapsed;
        private float m_scaleMultiplier = 1.0f;
        private Vector3 m_explosionCenterWS;
        private float m_clusterRadiusWS;

        private Light m_explosionLight;
        private MaterialPropertyBlock m_sharedMpb;

        // Rig impak kinetik Stage 1 & 3
        private Transform m_coreFlashTransform;
        private MeshRenderer m_coreFlashRenderer;
        private Transform m_impactSpikesTransform;
        private MeshRenderer m_impactSpikesRenderer;
        private Transform m_primaryRingTransform;
        private MeshRenderer m_primaryRingRenderer;
        private Transform m_secondaryRingTransform;
        private MeshRenderer m_secondaryRingRenderer;
        private Transform m_secondaryPopTransform;
        private MeshRenderer m_secondaryPopRenderer;

        // Rig prosedural 3D Stage 2 & 4
        private CloudPuff[] m_cloudPuffs;
        private DebrisShard[] m_debrisShards;

        private void Update()
        {
            // Jaga agar Frame-0 impak tetap menggantung tajam selama micro hit-stop
            float dt = (s_hitStopActive && Time.timeScale < 0.15f)
                ? (Time.unscaledDeltaTime * 0.22f)
                : Time.deltaTime;

            m_elapsed += dt;

            if (m_elapsed >= k_TotalDuration)
            {
                Destroy(gameObject);
                return;
            }

            UpdateExplosionRig(m_elapsed, dt);
        }

        /// <summary>
        /// Memunculkan satu ledakan anime cel-shaded lengkap pada posisi dunia yang diberikan.
        /// </summary>
        public static SpaceshipExplosion Spawn(Vector3 position, float scale = 1.0f, bool playKillConfirm = false)
        {
            GameObject root = new GameObject("Spaceship_ExplosionFX");
            root.transform.position = position;

            SpaceshipExplosion fx = root.AddComponent<SpaceshipExplosion>();
            fx.m_scaleMultiplier = Mathf.Max(0.25f, scale);
            fx.m_explosionCenterWS = position;
            fx.m_clusterRadiusWS = 13.5f * fx.m_scaleMultiplier;
            fx.BuildExplosionRig();
            fx.UpdateExplosionRig(0f, 0f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayExplosion(position, scale, playKillConfirm);
            }

            if (Camera.main != null)
            {
                ThirdPersonCamera tpCam = Camera.main.GetComponent<ThirdPersonCamera>();
                if (tpCam != null)
                {
                    float dist = Vector3.Distance(Camera.main.transform.position, position);
                    float atten = Mathf.Clamp01(1f - (dist / 260f));
                    atten = atten * atten * (3f - 2f * atten);
                    if (playKillConfirm)
                    {
                        atten = Mathf.Max(atten, 0.30f);
                    }
                    if (atten > 0.01f)
                    {
                        tpCam.TriggerExplosionShake(atten * 1.90f * Mathf.Clamp(scale, 0.5f, 2.2f));
                    }
                }
            }

            bool inCinematicSlowMo = GameManager.Instance != null && GameManager.Instance.IsInDestructionSequence;
            double nowRealtime = Time.realtimeSinceStartupAsDouble;
            if (playKillConfirm && !inCinematicSlowMo && Time.timeScale >= 0.85f && (nowRealtime - s_lastHitStopTriggerRealtime) > 0.16)
            {
                if (AudioManager.Instance != null)
                {
                    TriggerRaceFreeHitStop(AudioManager.Instance, 0.045f, 0.06f);
                }
            }

            return fx;
        }

        private static void TriggerRaceFreeHitStop(MonoBehaviour runner, float duration, float slowScale)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            s_lastHitStopTriggerRealtime = now;
            double targetEnd = now + duration;

            if (!s_hitStopActive)
            {
                s_savedPreHitStopTimeScale = Time.timeScale;
                s_hitStopDeadlineRealtime = targetEnd;
                Time.timeScale = Mathf.Min(Time.timeScale, slowScale);
                s_hitStopActive = true;
                runner.StartCoroutine(HitStopDeadlineCoroutine());
            }
            else if (targetEnd > s_hitStopDeadlineRealtime)
            {
                s_hitStopDeadlineRealtime = targetEnd;
            }
        }

        private static IEnumerator HitStopDeadlineCoroutine()
        {
            while (Time.realtimeSinceStartupAsDouble < s_hitStopDeadlineRealtime)
            {
                yield return null;
            }

            bool inCinematicSlowMo = GameManager.Instance != null && GameManager.Instance.IsInDestructionSequence;
            bool isPaused = GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver);
            if (!inCinematicSlowMo && !isPaused && Time.timeScale > 0.005f && Time.timeScale < 0.25f)
            {
                Time.timeScale = s_savedPreHitStopTimeScale;
            }
            s_hitStopActive = false;
        }
    }
}
