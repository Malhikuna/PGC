using UnityEngine;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian partial class MainMenuManager untuk menyiapkan skybox, pencahayaan,
    /// kamera showcase, model pesawat 3D dengan plume thruster, serta audio menu utama.
    /// </summary>
    public partial class MainMenuManager
    {
        // =====================================================================
        // PUBLIC API — LINGKUNGAN, SHOWCASE & AUDIO
        // =====================================================================

        /// <summary>Menyiapkan skybox, ambient lighting, kamera utama, dan lampu key/rim untuk Main Menu.</summary>
        public void EnsureEnvironment()
        {
            // 1. Skybox
            if (m_skyboxMaterial == null)
            {
#if UNITY_EDITOR
                m_skyboxMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/ThirdParty/Creepy_Cat/3D Scifi Kit Starter Kit_HD/Textures/Skybox/Skybox.mat");
#endif
            }
            if (m_skyboxMaterial != null && RenderSettings.skybox != m_skyboxMaterial)
            {
                RenderSettings.skybox = m_skyboxMaterial;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.28f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.16f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.06f, 0.10f);

            // 2. Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = GameObject.Find("Main Camera");
                if (camObj == null) camObj = new GameObject("Main Camera");
                cam = camObj.GetComponent<Camera>();
                if (cam == null) cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
            }

            cam.transform.position = new Vector3(0f, 0.9f, -5.5f);
            cam.transform.rotation = Quaternion.Euler(5.5f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1200f;

            if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }

            // 3. Directional Key Light
            Transform keyLightTrans = transform.Find("Menu_KeyLight");
            GameObject keyLightObj = (keyLightTrans != null) ? keyLightTrans.gameObject : new GameObject("Menu_KeyLight");
            if (keyLightTrans == null) keyLightObj.transform.SetParent(transform, false);

            keyLightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            Light keyL = keyLightObj.GetComponent<Light>();
            if (keyL == null) keyL = keyLightObj.AddComponent<Light>();
            keyL.type = LightType.Directional;
            keyL.color = new Color(0.95f, 0.98f, 1.0f);
            keyL.intensity = 1.35f;

            // 4. Fill Rim Light
            Transform rimLightTrans = transform.Find("Menu_RimLight");
            GameObject rimLightObj = (rimLightTrans != null) ? rimLightTrans.gameObject : new GameObject("Menu_RimLight");
            if (rimLightTrans == null) rimLightObj.transform.SetParent(transform, false);

            rimLightObj.transform.rotation = Quaternion.Euler(-25f, 145f, 0f);
            Light rimL = rimLightObj.GetComponent<Light>();
            if (rimL == null) rimL = rimLightObj.AddComponent<Light>();
            rimL.type = LightType.Directional;
            rimL.color = new Color(0.25f, 0.65f, 1.0f);
            rimL.intensity = 0.85f;
        }

        /// <summary>Memastikan model pesawat showcase 3D ada di scene tanpa skrip gameplay aktif.</summary>
        public void EnsureSpaceshipShowcase()
        {
            Transform shipTrans = transform.Find("Showcase_Spaceship");
            if (shipTrans != null)
            {
                m_showcaseShip = shipTrans.gameObject;
            }
            else
            {
                if (m_spaceshipPrefab == null)
                {
#if UNITY_EDITOR
                    m_spaceshipPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow21.prefab");
#endif
                }

                if (m_spaceshipPrefab != null)
                {
                    m_showcaseShip = Instantiate(m_spaceshipPrefab, transform);
                    m_showcaseShip.name = "Showcase_Spaceship";
                }
                else
                {
                    m_showcaseShip = new GameObject("Showcase_Spaceship");
                    m_showcaseShip.transform.SetParent(transform, false);
                }
            }

            m_showcaseShip.transform.position = m_shipOriginPos;
            m_showcaseShip.transform.rotation = m_shipOriginRot;
            m_showcaseShip.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);

            // Hapus komponen gameplay pada pesawat pajangan agar tidak menjalankan input/AI di Main Menu.
            MonoBehaviour[] scripts = m_showcaseShip.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < scripts.Length; i++)
            {
                if (scripts[i] != null && !(scripts[i] is MainMenuManager))
                {
                    string sName = scripts[i].GetType().Name;
                    if (sName.Contains("SpaceshipController") || sName.Contains("EnemySpaceship") || sName.Contains("MovementInput"))
                    {
                        if (Application.isPlaying) Destroy(scripts[i]);
                        else DestroyImmediate(scripts[i]);
                    }
                }
            }

            EnsureShowcaseThrusters();
        }

        /// <summary>Menyiapkan klip dan AudioSource musik latar serta SFX tombol Main Menu.</summary>
        public void EnsureAudio()
        {
            if (m_menuMusicClip == null)
            {
#if UNITY_EDITOR
                m_menuMusicClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/space.mp3");
#endif
            }
            if (m_hoverSfxClip == null)
            {
#if UNITY_EDITOR
                m_hoverSfxClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/ThirdParty/SlimUI/Modern Menu 1/Audio/Clicks/SFX_Click_Whoosh.mp3");
#endif
            }
            if (m_clickSfxClip == null)
            {
#if UNITY_EDITOR
                m_clickSfxClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/ThirdParty/SlimUI/Modern Menu 1/Audio/Clicks/SFX_Click_Mechanical.mp3");
#endif
            }
            if (m_launchSfxClip == null)
            {
#if UNITY_EDITOR
                m_launchSfxClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/blaster-shot.mp3");
#endif
            }

            Transform mTrans = transform.Find("Menu_MusicSource");
            GameObject mObj = (mTrans != null) ? mTrans.gameObject : new GameObject("Menu_MusicSource");
            if (mTrans == null) mObj.transform.SetParent(transform, false);

            m_musicSource = mObj.GetComponent<AudioSource>();
            if (m_musicSource == null) m_musicSource = mObj.AddComponent<AudioSource>();
            m_musicSource.clip = m_menuMusicClip;
            m_musicSource.loop = true;
            m_musicSource.playOnAwake = false;
            m_musicSource.volume = PlayerPrefs.GetFloat(k_PrefMusicVolume, k_DefaultMusicVolume);

            Transform sfxTrans = transform.Find("Menu_SFXSource");
            GameObject sfxObj = (sfxTrans != null) ? sfxTrans.gameObject : new GameObject("Menu_SFXSource");
            if (sfxTrans == null) sfxObj.transform.SetParent(transform, false);

            m_sfxSource = sfxObj.GetComponent<AudioSource>();
            if (m_sfxSource == null) m_sfxSource = sfxObj.AddComponent<AudioSource>();
            m_sfxSource.loop = false;
            m_sfxSource.playOnAwake = false;
            m_sfxSource.volume = PlayerPrefs.GetFloat(k_PrefSfxVolume, k_DefaultSfxVolume);

            if (Application.isPlaying && m_musicSource.clip != null && !m_musicSource.isPlaying)
            {
                m_musicSource.Play();
            }
        }

        /// <summary>Memutar klip SFX menu sesuai skala volume master SFX dari PlayerPrefs.</summary>
        public void PlaySfx(AudioClip clip, float volumeScale = 1.0f)
        {
            if (clip == null || m_sfxSource == null) return;
            float sfxMaster = PlayerPrefs.GetFloat(k_PrefSfxVolume, k_DefaultSfxVolume);
            m_sfxSource.PlayOneShot(clip, volumeScale * sfxMaster);
        }

        // =====================================================================
        // PRIVATE HELPERS — VISUAL THRUSTER SHOWCASE
        // =====================================================================

        private void EnsureShowcaseThrusters()
        {
            if (m_showcaseShip == null) return;

            Vector3[] nozzlePositions = new Vector3[]
            {
                new Vector3(0f, 0.117f, -4.95f),
                new Vector3(0.36f, -0.486f, -4.90f),
                new Vector3(-0.36f, -0.486f, -4.90f)
            };
            float[] nozzleScales = new float[] { 0.36f, 0.24f, 0.24f };

            for (int i = 0; i < 3; i++)
            {
                string plumeName = "Showcase_Plume_" + i;
                Transform pTrans = m_showcaseShip.transform.Find(plumeName);
                GameObject plumeObj = (pTrans != null) ? pTrans.gameObject : null;
                if (plumeObj == null)
                {
                    plumeObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    plumeObj.name = plumeName;
                    plumeObj.transform.SetParent(m_showcaseShip.transform, false);
                    Collider col = plumeObj.GetComponent<Collider>();
                    if (col != null)
                    {
                        if (Application.isPlaying) Destroy(col);
                        else DestroyImmediate(col);
                    }
                }

                plumeObj.transform.localPosition = nozzlePositions[i];
                plumeObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                float baseScale = nozzleScales[i];
                plumeObj.transform.localScale = new Vector3(baseScale, baseScale * 2.2f, baseScale);

                Renderer rend = plumeObj.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = GetOrCreatePlumeMaterial();
                }
            }

            Transform glowTrans = m_showcaseShip.transform.Find("Showcase_EngineGlow");
            GameObject glowObj = (glowTrans != null) ? glowTrans.gameObject : new GameObject("Showcase_EngineGlow");
            if (glowTrans == null) glowObj.transform.SetParent(m_showcaseShip.transform, false);

            glowObj.transform.localPosition = new Vector3(0f, -0.15f, -5.3f);
            Light gLight = glowObj.GetComponent<Light>();
            if (gLight == null) gLight = glowObj.AddComponent<Light>();
            gLight.type = LightType.Point;
            gLight.color = new Color(0.2f, 0.8f, 1.0f);
            gLight.intensity = 9f;
            gLight.range = 16f;
        }

        private Material GetOrCreatePlumeMaterial()
        {
            if (m_cachedPlumeMat != null) return m_cachedPlumeMat;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Mobile/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            m_cachedPlumeMat = new Material(sh);
            m_cachedPlumeMat.name = "ShowcasePlume_Mat";
            if (m_cachedPlumeMat.HasProperty("_BaseColor"))
                m_cachedPlumeMat.SetColor("_BaseColor", new Color(0.15f, 0.85f, 1.0f, 0.95f));
            else if (m_cachedPlumeMat.HasProperty("_Color"))
                m_cachedPlumeMat.SetColor("_Color", new Color(0.15f, 0.85f, 1.0f, 0.95f));

            return m_cachedPlumeMat;
        }
    }
}
