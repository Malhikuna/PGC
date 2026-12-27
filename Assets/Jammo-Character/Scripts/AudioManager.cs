using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central AudioManager for handling SFX (blaster-shot) and switching between
/// Space Station interior audio and Outer Space ambience (space.mp3) when entering/exiting Spaceship Mode.
/// </summary>
[ExecuteAlways]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Clips (Assets/Audio)")]
    [Tooltip("Laser blaster firing sound effect (Assets/Audio/blaster-shot.mp3).")]
    public AudioClip blasterShotClip;
    [Tooltip("Outer space background ambience when in spaceship mode (Assets/Audio/space.mp3).")]
    public AudioClip spaceAmbienceClip;

    [Header("Explosion SFX (Cartoonish Arcade Sci-Fi)")]
    [Tooltip("3 stylized ship explosion variations (Assets/Audio/explosion_ship_01..03.wav).")]
    public AudioClip[] shipExplosionClips = new AudioClip[3];
    [Tooltip("Larger stylized explosion for station/boss-scale blasts (Assets/Audio/explosion_big.wav).")]
    public AudioClip bigExplosionClip;
    [Tooltip("Subtle satisfying sci-fi pop/chime when player destroys an enemy (Assets/Audio/explosion_confirm.wav).")]
    public AudioClip killConfirmPopClip;
    [Tooltip("Epic sonic-boom ignition + turbine roar for R3 Afterburner Overdrive (Assets/Audio/afterburner_boost.wav).")]
    public AudioClip afterburnerBoostClip;

    [Header("Alien FPS Weapon SFX")]
    [Tooltip("3 stylized alien laser rifle firing variations (Assets/Audio/alien_laser_shot_01..03.wav).")]
    public AudioClip[] alienLaserShotClips = new AudioClip[3];
    [Tooltip("2 stylized alien laser surface impact/ricochet variations (Assets/Audio/alien_laser_impact_01..02.wav).")]
    public AudioClip[] alienLaserImpactClips = new AudioClip[2];

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    public float playerBlasterVolume = 0.72f;
    [Range(0f, 1f)]
    public float alienLaserVolume = 0.84f;
    [Range(0f, 1f)]
    public float alienLaserImpactVolume = 0.62f;
    [Range(0f, 1f)]
    public float npcBlasterVolume = 0.28f;
    [Range(0f, 1f)]
    public float spaceAmbienceVolume = 0.80f;
    [Range(0f, 1f)]
    public float explosionVolume = 0.88f;
    [Range(0f, 1f)]
    public float killConfirmVolume = 0.34f;
    [Range(0f, 1f)]
    public float afterburnerVolume = 0.85f;

    private AudioSource sfxSource;
    private AudioSource alienWeaponSource;
    private AudioSource explosionSource;
    private AudioSource confirmSource;
    private AudioSource spaceAmbienceSource;

    private struct StationAudioState
    {
        public AudioSource source;
        public bool wasMuted;
        public bool wasPlaying;
        public float originalVolume;
    }

    private readonly List<StationAudioState> cachedStationSources = new List<StationAudioState>();
    private bool isSpaceshipAudioActive = false;
    private float lastPlayerShotSfxTime = -10f;
    private float lastAlienShotSfxTime = -10f;
    private int lastAlienShotClipIndex = -1;
    private float lastAlienImpactSfxTime = -10f;
    private int lastAlienImpactClipIndex = -1;
    private float lastNpcShotSfxTime = -10f;
    private float lastExplosionSfxTime = -10f;
    private int lastExplosionClipIndex = -1;
    private float ambienceDuckMultiplier = 1f;
    private float ambienceDuckHoldUntil = -10f;

    private void OnEnable()
    {
        Instance = this;
        EnsureAudioClipsLoaded();
        EnsureAudioSources();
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

        bool piloting = (SpaceshipController.Instance != null && SpaceshipController.Instance.isPiloting);
        SetSpaceshipAudioMode(piloting, forceRefresh: true);
    }

    public void EnsureAudioClipsLoaded()
    {
        if (blasterShotClip == null)
        {
            blasterShotClip = Resources.Load<AudioClip>("blaster-shot");
        }
        if (spaceAmbienceClip == null)
        {
            spaceAmbienceClip = Resources.Load<AudioClip>("space");
        }
        if (shipExplosionClips == null || shipExplosionClips.Length < 3)
        {
            shipExplosionClips = new AudioClip[3];
        }
        for (int i = 0; i < 3; i++)
        {
            if (shipExplosionClips[i] == null)
            {
                shipExplosionClips[i] = Resources.Load<AudioClip>($"explosion_ship_0{i + 1}");
            }
        }
        if (bigExplosionClip == null)
        {
            bigExplosionClip = Resources.Load<AudioClip>("explosion_big");
        }
        if (killConfirmPopClip == null)
        {
            killConfirmPopClip = Resources.Load<AudioClip>("explosion_confirm");
        }
        if (afterburnerBoostClip == null)
        {
            afterburnerBoostClip = Resources.Load<AudioClip>("afterburner_boost");
        }
        if (alienLaserShotClips == null || alienLaserShotClips.Length < 3)
        {
            alienLaserShotClips = new AudioClip[3];
        }
        for (int i = 0; i < 3; i++)
        {
            if (alienLaserShotClips[i] == null)
            {
                alienLaserShotClips[i] = Resources.Load<AudioClip>($"alien_laser_shot_0{i + 1}");
            }
        }
        if (alienLaserImpactClips == null || alienLaserImpactClips.Length < 2)
        {
            alienLaserImpactClips = new AudioClip[2];
        }
        for (int i = 0; i < 2; i++)
        {
            if (alienLaserImpactClips[i] == null)
            {
                alienLaserImpactClips[i] = Resources.Load<AudioClip>($"alien_laser_impact_0{i + 1}");
            }
        }

#if UNITY_EDITOR
        if (blasterShotClip == null)
        {
            blasterShotClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/blaster-shot.mp3");
        }
        if (spaceAmbienceClip == null)
        {
            spaceAmbienceClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/space.mp3");
        }
        for (int i = 0; i < 3; i++)
        {
            if (shipExplosionClips[i] == null)
            {
                shipExplosionClips[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/explosion_ship_0{i + 1}.wav");
            }
        }
        if (bigExplosionClip == null)
        {
            bigExplosionClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/explosion_big.wav");
        }
        if (killConfirmPopClip == null)
        {
            killConfirmPopClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/explosion_confirm.wav");
        }
        if (afterburnerBoostClip == null)
        {
            afterburnerBoostClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/afterburner_boost.wav");
        }
        for (int i = 0; i < 3; i++)
        {
            if (alienLaserShotClips[i] == null)
            {
                alienLaserShotClips[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/alien_laser_shot_0{i + 1}.wav");
            }
        }
        for (int i = 0; i < 2; i++)
        {
            if (alienLaserImpactClips[i] == null)
            {
                alienLaserImpactClips[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/alien_laser_impact_0{i + 1}.wav");
            }
        }
#endif
    }

    private void EnsureAudioSources()
    {
        Transform sfxTrans = transform.Find("SFX_BlasterSource");
        if (sfxTrans != null)
        {
            sfxSource = sfxTrans.GetComponent<AudioSource>();
        }
        if (sfxSource == null)
        {
            GameObject sfxObj = sfxTrans != null ? sfxTrans.gameObject : new GameObject("SFX_BlasterSource");
            sfxObj.transform.SetParent(transform, false);
            sfxSource = sfxObj.GetComponent<AudioSource>();
            if (sfxSource == null) sfxSource = sfxObj.AddComponent<AudioSource>();
        }
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        Transform alienTrans = transform.Find("SFX_AlienWeaponSource");
        if (alienTrans != null)
        {
            alienWeaponSource = alienTrans.GetComponent<AudioSource>();
        }
        if (alienWeaponSource == null)
        {
            GameObject alienObj = alienTrans != null ? alienTrans.gameObject : new GameObject("SFX_AlienWeaponSource");
            alienObj.transform.SetParent(transform, false);
            alienWeaponSource = alienObj.GetComponent<AudioSource>();
            if (alienWeaponSource == null) alienWeaponSource = alienObj.AddComponent<AudioSource>();
        }
        alienWeaponSource.playOnAwake = false;
        alienWeaponSource.loop = false;
        alienWeaponSource.spatialBlend = 0f;

        Transform expTrans = transform.Find("SFX_ExplosionSource");
        if (expTrans != null)
        {
            explosionSource = expTrans.GetComponent<AudioSource>();
        }
        if (explosionSource == null)
        {
            GameObject expObj = expTrans != null ? expTrans.gameObject : new GameObject("SFX_ExplosionSource");
            expObj.transform.SetParent(transform, false);
            explosionSource = expObj.GetComponent<AudioSource>();
            if (explosionSource == null) explosionSource = expObj.AddComponent<AudioSource>();
        }
        explosionSource.playOnAwake = false;
        explosionSource.loop = false;
        explosionSource.spatialBlend = 0f;

        Transform confTrans = transform.Find("SFX_ConfirmSource");
        if (confTrans != null)
        {
            confirmSource = confTrans.GetComponent<AudioSource>();
        }
        if (confirmSource == null)
        {
            GameObject confObj = confTrans != null ? confTrans.gameObject : new GameObject("SFX_ConfirmSource");
            confObj.transform.SetParent(transform, false);
            confirmSource = confObj.GetComponent<AudioSource>();
            if (confirmSource == null) confirmSource = confObj.AddComponent<AudioSource>();
        }
        confirmSource.playOnAwake = false;
        confirmSource.loop = false;
        confirmSource.spatialBlend = 0f;

        Transform spaceTrans = transform.Find("Ambience_SpaceSource");
        if (spaceTrans != null)
        {
            spaceAmbienceSource = spaceTrans.GetComponent<AudioSource>();
        }
        if (spaceAmbienceSource == null)
        {
            GameObject spaceObj = spaceTrans != null ? spaceTrans.gameObject : new GameObject("Ambience_SpaceSource");
            spaceObj.transform.SetParent(transform, false);
            spaceAmbienceSource = spaceObj.GetComponent<AudioSource>();
            if (spaceAmbienceSource == null) spaceAmbienceSource = spaceObj.AddComponent<AudioSource>();
        }
        spaceAmbienceSource.playOnAwake = false;
        spaceAmbienceSource.loop = true;
        spaceAmbienceSource.spatialBlend = 0f;
        spaceAmbienceSource.volume = spaceAmbienceVolume;
        if (spaceAmbienceClip != null && spaceAmbienceSource.clip != spaceAmbienceClip)
        {
            spaceAmbienceSource.clip = spaceAmbienceClip;
        }
    }

    /// <summary>
    /// Plays the blaster-shot.mp3 sound effect when firing weapons.
    /// </summary>
    public void PlayBlasterShot(bool isPlayer = true, Vector3 worldPos = default)
    {
        if (!Application.isPlaying) return;

        EnsureAudioClipsLoaded();
        if (blasterShotClip == null) return;
        EnsureAudioSources();

        float now = Time.unscaledTime;

        if (isPlayer)
        {
            if (now - lastPlayerShotSfxTime < 0.045f) return;
            lastPlayerShotSfxTime = now;

            sfxSource.pitch = Random.Range(0.95f, 1.05f);
            sfxSource.PlayOneShot(blasterShotClip, playerBlasterVolume);
        }
        else
        {
            // Throttle NPC/Enemy blaster shots to prevent audio channel spam & lag
            if (now - lastNpcShotSfxTime < 0.14f) return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, worldPos);
                if (dist > 110f) return;

                float attenuation = Mathf.Clamp01(1f - (dist / 110f));
                lastNpcShotSfxTime = now;
                sfxSource.pitch = Random.Range(0.88f, 1.12f);
                sfxSource.PlayOneShot(blasterShotClip, npcBlasterVolume * attenuation);
            }
        }
    }

    /// <summary>
    /// Plays one of 3 synthesized alien FM laser rifle variations with non-repeating random selection.
    /// Falls back to PlayBlasterShot(true) if all clips are missing.
    /// </summary>
    public void PlayAlienLaserShot()
    {
        if (!Application.isPlaying) return;

        EnsureAudioClipsLoaded();
        EnsureAudioSources();

        float now = Time.unscaledTime;
        if (now - lastAlienShotSfxTime < 0.04f) return;

        AudioClip chosenClip = null;
        if (alienLaserShotClips != null && alienLaserShotClips.Length > 0)
        {
            int validCount = 0;
            for (int i = 0; i < alienLaserShotClips.Length; i++)
            {
                if (alienLaserShotClips[i] != null) validCount++;
            }

            if (validCount > 0)
            {
                int pick = Random.Range(0, alienLaserShotClips.Length);
                if (validCount > 1 && pick == lastAlienShotClipIndex)
                {
                    pick = (pick + 1) % alienLaserShotClips.Length;
                }
                for (int tries = 0; tries < alienLaserShotClips.Length; tries++)
                {
                    int idx = (pick + tries) % alienLaserShotClips.Length;
                    if (alienLaserShotClips[idx] != null)
                    {
                        chosenClip = alienLaserShotClips[idx];
                        lastAlienShotClipIndex = idx;
                        break;
                    }
                }
            }
        }

        if (chosenClip != null && alienWeaponSource != null)
        {
            lastAlienShotSfxTime = now;
            alienWeaponSource.pitch = Random.Range(0.96f, 1.05f);
            alienWeaponSource.PlayOneShot(chosenClip, alienLaserVolume);
        }
        else
        {
            PlayBlasterShot(true);
        }
    }

    /// <summary>
    /// Plays one of 2 synthesized alien laser surface impact/ricochet variations with distance attenuation.
    /// </summary>
    public void PlayAlienLaserImpact(Vector3 worldPos)
    {
        if (!Application.isPlaying) return;

        EnsureAudioClipsLoaded();
        EnsureAudioSources();

        float now = Time.unscaledTime;
        if (now - lastAlienImpactSfxTime < 0.035f) return;

        float attenuation = 1f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            float dist = Vector3.Distance(cam.transform.position, worldPos);
            if (dist > 90f) return;
            attenuation = Mathf.Clamp01(1f - (dist / 90f));
        }

        AudioClip chosenClip = null;
        if (alienLaserImpactClips != null && alienLaserImpactClips.Length > 0)
        {
            int validCount = 0;
            for (int i = 0; i < alienLaserImpactClips.Length; i++)
            {
                if (alienLaserImpactClips[i] != null) validCount++;
            }

            if (validCount > 0)
            {
                int pick = Random.Range(0, alienLaserImpactClips.Length);
                if (validCount > 1 && pick == lastAlienImpactClipIndex)
                {
                    pick = (pick + 1) % alienLaserImpactClips.Length;
                }
                for (int tries = 0; tries < alienLaserImpactClips.Length; tries++)
                {
                    int idx = (pick + tries) % alienLaserImpactClips.Length;
                    if (alienLaserImpactClips[idx] != null)
                    {
                        chosenClip = alienLaserImpactClips[idx];
                        lastAlienImpactClipIndex = idx;
                        break;
                    }
                }
            }
        }

        if (chosenClip != null && alienWeaponSource != null)
        {
            lastAlienImpactSfxTime = now;
            alienWeaponSource.pitch = Random.Range(0.92f, 1.14f);
            alienWeaponSource.PlayOneShot(chosenClip, alienLaserImpactVolume * attenuation);
        }
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        // Smoothly recover outer space ambience after explosion ducking
        if (spaceAmbienceSource != null && spaceAmbienceSource.isPlaying)
        {
            float targetMult = (Time.unscaledTime < ambienceDuckHoldUntil) ? ambienceDuckMultiplier : 1f;
            if (Time.unscaledTime >= ambienceDuckHoldUntil && ambienceDuckMultiplier < 1f)
            {
                ambienceDuckMultiplier = Mathf.MoveTowards(ambienceDuckMultiplier, 1f, Time.unscaledDeltaTime * 1.85f);
                targetMult = ambienceDuckMultiplier;
            }
            spaceAmbienceSource.volume = spaceAmbienceVolume * targetMult;
        }
    }

    /// <summary>
    /// Plays a stylized cartoonish sci-fi explosion with pitch/clip variation, distance attenuation,
    /// subtle space-ambience ducking, and optional satisfying kill-confirm pop.
    /// </summary>
    public void PlayExplosion(Vector3 worldPos, float scale = 1.0f, bool playKillConfirm = false)
    {
        if (!Application.isPlaying) return;

        EnsureAudioClipsLoaded();
        EnsureAudioSources();

        float now = Time.unscaledTime;
        bool isBig = scale >= 1.4f;
        if (!isBig && now - lastExplosionSfxTime < 0.045f) return;

        float attenuation = 1f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            float maxDist = isBig ? 260f : 185f;
            float dist = Vector3.Distance(cam.transform.position, worldPos);
            if (!isBig && dist > maxDist) return;
            attenuation = Mathf.Pow(Mathf.Clamp01(1f - (dist / maxDist)), 1.35f);
            if (isBig) attenuation = Mathf.Max(0.25f, attenuation);
        }

        AudioClip chosenClip = null;
        if (isBig && bigExplosionClip != null)
        {
            chosenClip = bigExplosionClip;
        }
        else if (shipExplosionClips != null && shipExplosionClips.Length > 0)
        {
            int validCount = 0;
            for (int i = 0; i < shipExplosionClips.Length; i++)
            {
                if (shipExplosionClips[i] != null) validCount++;
            }

            if (validCount > 0)
            {
                int pick = Random.Range(0, shipExplosionClips.Length);
                if (validCount > 1 && pick == lastExplosionClipIndex)
                {
                    pick = (pick + 1) % shipExplosionClips.Length;
                }
                for (int tries = 0; tries < shipExplosionClips.Length; tries++)
                {
                    int idx = (pick + tries) % shipExplosionClips.Length;
                    if (shipExplosionClips[idx] != null)
                    {
                        chosenClip = shipExplosionClips[idx];
                        lastExplosionClipIndex = idx;
                        break;
                    }
                }
            }
        }

        if (chosenClip != null && explosionSource != null)
        {
            lastExplosionSfxTime = now;
            explosionSource.pitch = isBig ? Random.Range(0.88f, 0.98f) : Random.Range(0.91f, 1.12f);
            float vol = explosionVolume * attenuation * (isBig ? 1.0f : Mathf.Clamp(0.82f + scale * 0.14f, 0.65f, 1.0f));
            explosionSource.PlayOneShot(chosenClip, vol);

            // Micro-duck outer space ambience so the explosion punch cuts through cleanly
            if (attenuation > 0.25f)
            {
                float targetDuck = isBig ? 0.35f : 0.62f;
                ambienceDuckMultiplier = Mathf.Min(ambienceDuckMultiplier, targetDuck);
                ambienceDuckHoldUntil = now + (isBig ? 0.55f : 0.24f);
            }
        }

        if (playKillConfirm && killConfirmPopClip != null && confirmSource != null)
        {
            confirmSource.pitch = Random.Range(0.98f, 1.06f);
            confirmSource.PlayOneShot(killConfirmPopClip, killConfirmVolume);
        }
    }

    /// <summary>
    /// Plays the epic sonic-boom ignition + plasma turbine roar for Afterburner Overdrive (R3).
    /// </summary>
    public void PlayAfterburnerBoost()
    {
        if (!Application.isPlaying) return;

        EnsureAudioClipsLoaded();
        if (afterburnerBoostClip == null) return;
        EnsureAudioSources();

        if (explosionSource != null)
        {
            explosionSource.pitch = Random.Range(0.96f, 1.04f);
            explosionSource.PlayOneShot(afterburnerBoostClip, afterburnerVolume);

            ambienceDuckMultiplier = Mathf.Min(ambienceDuckMultiplier, 0.55f);
            ambienceDuckHoldUntil = Time.unscaledTime + 0.55f;
        }
    }

    /// <summary>
    /// Switches between Space Station interior audio (On-Foot Mode) and Outer Space background audio (Spaceship Mode).
    /// When inSpaceshipMode is true: mutes all station AudioSources and plays Assets/Audio/space.mp3.
    /// When inSpaceshipMode is false: stops space.mp3 and restores station AudioSources.
    /// </summary>
    public void SetSpaceshipAudioMode(bool inSpaceshipMode, bool forceRefresh = false)
    {
        if (!Application.isPlaying) return;
        if (!forceRefresh && isSpaceshipAudioActive == inSpaceshipMode) return;

        isSpaceshipAudioActive = inSpaceshipMode;
        EnsureAudioClipsLoaded();
        EnsureAudioSources();

        if (inSpaceshipMode)
        {
            // Cache and mute all station/environment AudioSources in the scene
            cachedStationSources.Clear();
            AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);

            for (int i = 0; i < allSources.Length; i++)
            {
                AudioSource src = allSources[i];
                if (src == null) continue;

                // Skip AudioManager's own sources and GameManager's UI AudioSource
                if (src == sfxSource || src == spaceAmbienceSource || src.transform.IsChildOf(transform))
                    continue;
                if (GameManager.Instance != null && src.gameObject == GameManager.Instance.gameObject)
                    continue;

                StationAudioState state = new StationAudioState
                {
                    source = src,
                    wasMuted = src.mute,
                    wasPlaying = src.isPlaying,
                    originalVolume = src.volume
                };
                cachedStationSources.Add(state);

                src.mute = true;
                if (src.isPlaying && src.loop)
                {
                    src.Pause();
                }
            }

            // Play outer space background ambience (Assets/Audio/space.mp3)
            if (spaceAmbienceSource != null && spaceAmbienceClip != null)
            {
                spaceAmbienceSource.clip = spaceAmbienceClip;
                spaceAmbienceSource.volume = spaceAmbienceVolume;
                spaceAmbienceSource.mute = false;
                if (!spaceAmbienceSource.isPlaying)
                {
                    spaceAmbienceSource.Play();
                }
            }
        }
        else
        {
            // Stop outer space ambience
            if (spaceAmbienceSource != null && spaceAmbienceSource.isPlaying)
            {
                spaceAmbienceSource.Stop();
            }

            // Restore all station AudioSources
            for (int i = 0; i < cachedStationSources.Count; i++)
            {
                StationAudioState state = cachedStationSources[i];
                if (state.source != null)
                {
                    state.source.mute = state.wasMuted;
                    state.source.volume = state.originalVolume;
                    if (state.wasPlaying && !state.source.isPlaying)
                    {
                        state.source.UnPause();
                        if (!state.source.isPlaying)
                        {
                            state.source.Play();
                        }
                    }
                }
            }
            cachedStationSources.Clear();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void EnsureAudioManagerInScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.name != "GamePlay" && !string.IsNullOrEmpty(activeScene.name))
        {
            return;
        }

        AudioManager existing = FindFirstObjectByType<AudioManager>();
        if (existing == null)
        {
            GameObject amObj = GameObject.Find("AudioManager");
            if (amObj == null)
            {
                amObj = new GameObject("AudioManager");
            }
            existing = amObj.GetComponent<AudioManager>();
            if (existing == null)
            {
                existing = amObj.AddComponent<AudioManager>();
            }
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
