using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Memperbaiki material High-Poly Asteroid untuk URP dan menyiapkan pencahayaan terisolasi
    /// (Layer Asteroid & URP Light Layer 1) agar tidak menyilaukan interior stasiun.
    /// Juga menjalankan inisialisasi otomatis skybox & prefab kustom saat Editor dimuat.
    /// </summary>
    [InitializeOnLoad]
    public static class AsteroidSetupEditor
    {
        private const string k_MatPath = "Assets/ThirdParty/OlegWER/High-Poly_Asteroid/Materials/Material.mat";
        private const string k_TexPath = "Assets/ThirdParty/OlegWER/High-Poly_Asteroid/Textures/diffuse.png";
        private const string k_PrefabPath = "Assets/ThirdParty/OlegWER/High-Poly_Asteroid/Prefabs/fbx.prefab";
        private const string k_CustomShaderPath = "Assets/_Project/Shaders/AsteroidSpaceSurface.shader";
        private const string k_LightingRigName = "Asteroid_LightingRig";
        private const string k_AsteroidLayerName = "Asteroid";
        private const int k_AsteroidLayerIndex = 8;
        private const uint k_DedicatedLightLayerMask = 1u << 1;

        static AsteroidSetupEditor()
        {
            EditorApplication.delayCall += () =>
            {
                FixAsteroidAll();
                SpaceSkyboxEditor.EnsureCosmicSkyboxesIfNeeded();
                PrefabSetupEditor.EnsureMiningOutpostPrefabIfNeeded();
                PrefabSetupEditor.EnsureAlienCarbinePrefabIfNeeded();
                PrefabSetupEditor.EnsureManagementTerminalPrefabIfNeeded();
            };
        }

        [MenuItem("Tools/Asteroid/Fix Material and Setup Isolated Lighting (URP)")]
        public static void FixAsteroidAll()
        {
            EnsureAsteroidLayerConfigured();
            FixAsteroidMaterial();
            SetupAsteroidPrefabLighting();
            SetupSceneAsteroidLighting();
        }

        private static void EnsureAsteroidLayerConfigured()
        {
            int existing = LayerMask.NameToLayer(k_AsteroidLayerName);
            if (existing >= 0) return;

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets != null && assets.Length > 0)
            {
                SerializedObject tagManager = new SerializedObject(assets[0]);
                SerializedProperty layersProp = tagManager.FindProperty("layers");
                if (layersProp != null && layersProp.isArray && layersProp.arraySize > k_AsteroidLayerIndex)
                {
                    SerializedProperty layerProp = layersProp.GetArrayElementAtIndex(k_AsteroidLayerIndex);
                    if (string.IsNullOrEmpty(layerProp.stringValue) || layerProp.stringValue != k_AsteroidLayerName)
                    {
                        layerProp.stringValue = k_AsteroidLayerName;
                        tagManager.ApplyModifiedProperties();
                        AssetDatabase.SaveAssets();
                        Debug.Log($"[AsteroidFixer] Registered layer '{k_AsteroidLayerName}' at index {k_AsteroidLayerIndex}.");
                    }
                }
            }
        }

        [MenuItem("Tools/Asteroid/Fix Material (URP)")]
        public static void FixAsteroidMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(k_MatPath);
            if (mat != null)
            {
                Shader customAsteroidShader = AssetDatabase.LoadAssetAtPath<Shader>(k_CustomShaderPath);
                if (customAsteroidShader == null)
                {
                    customAsteroidShader = Shader.Find("SpaceDorr/AsteroidSpaceSurface");
                }
                Texture diffuse = AssetDatabase.LoadAssetAtPath<Texture>(k_TexPath);

                if (customAsteroidShader != null)
                {
                    mat.shader = customAsteroidShader;

                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                    }

                    // Brighter sunlit moon-rock with crisp 3D crater relief + subtle violet-blue cosmic rim
                    // harmonizing with the new cosmic nebula skybox. Uses ZERO Unity Lights (0% station glare).
                    mat.SetColor("_BaseColor", new Color(0.95f, 0.95f, 0.98f, 1.0f));
                    mat.SetVector("_VirtualSunDir", new Vector4(0.55f, 0.72f, -0.42f, 0.0f));
                    mat.SetColor("_SunColor", new Color(1.0f, 0.97f, 0.93f, 1.0f));
                    mat.SetFloat("_SunIntensity", 1.35f);
                    mat.SetVector("_BackFillDir", new Vector4(-0.60f, -0.45f, 0.65f, 0.0f));
                    mat.SetColor("_BackFillColor", new Color(0.34f, 0.36f, 0.58f, 1.0f));
                    mat.SetColor("_AmbientColor", new Color(0.30f, 0.30f, 0.38f, 1.0f));
                    mat.SetColor("_RimColor", new Color(0.58f, 0.44f, 0.95f, 1.0f));
                    mat.SetFloat("_RimPower", 2.6f);
                    mat.SetFloat("_RimIntensity", 0.58f);
                    mat.SetFloat("_MicroContrast", 1.28f);
                    mat.SetFloat("_RockSheen", 0.16f);

                    EditorUtility.SetDirty(mat);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.ImportAsset(k_MatPath, ImportAssetOptions.ForceUpdate);

                    Debug.Log("[AsteroidFixer] Asteroid Material updated to SpaceDorr/AsteroidSpaceSurface (bright 3D rock + violet-blue rim, zero scene lights).");
                    return;
                }

                // Fallback to URP Lit if custom shader hasn't compiled yet
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit != null)
                {
                    mat.shader = urpLit;

                    if (diffuse != null)
                    {
                        mat.SetTexture("_BaseMap", diffuse);
                        mat.SetTexture("_MainTex", diffuse);
                        mat.SetTexture("_EmissionMap", diffuse);
                    }

                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetColor("_Color", Color.white);
                    mat.SetFloat("_Metallic", 0.0f);
                    mat.SetFloat("_Smoothness", 0.2f);

                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.45f, 1.0f));

                    EditorUtility.SetDirty(mat);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.ImportAsset(k_MatPath, ImportAssetOptions.ForceUpdate);

                    Debug.Log("[AsteroidFixer] Asteroid Material updated to URP Lit fallback.");
                }
                else
                {
                    Debug.LogWarning("[AsteroidFixer] No compatible asteroid shader found.");
                }
            }
        }

        [MenuItem("Tools/Asteroid/Setup Prefab Lighting (URP)")]
        public static void SetupAsteroidPrefabLighting()
        {
            EnsureAsteroidLayerConfigured();

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(k_PrefabPath);
            if (prefabRoot != null)
            {
                try
                {
                    ApplyLightingRig(prefabRoot.transform);
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, k_PrefabPath);
                    Debug.Log("[AsteroidFixer] Asteroid Prefab isolated lighting rig saved successfully.");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[AsteroidFixer] Error setting up prefab lighting: {ex.Message}");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }

                AssetDatabase.ImportAsset(k_PrefabPath, ImportAssetOptions.ForceUpdate);
            }
        }

        [MenuItem("Tools/Asteroid/Setup Scene Asteroid Lighting (URP)")]
        public static void SetupSceneAsteroidLighting()
        {
            EnsureAsteroidLayerConfigured();

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.isLoaded) return;

            GameObject[] rootObjects = activeScene.GetRootGameObjects();
            int updatedCount = 0;

            foreach (GameObject root in rootObjects)
            {
                if (IsAsteroidObject(root))
                {
                    ApplyLightingRig(root.transform);
                    EditorUtility.SetDirty(root);
                    updatedCount++;
                }

                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.gameObject != root && IsAsteroidObject(child.gameObject))
                    {
                        ApplyLightingRig(child);
                        EditorUtility.SetDirty(child.gameObject);
                        updatedCount++;
                    }
                }
            }

            if (updatedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                Debug.Log($"[AsteroidFixer] Updated isolated lighting rig on {updatedCount} asteroid instance(s) in active scene '{activeScene.name}'.");
            }
        }

        private static bool IsAsteroidObject(GameObject go)
        {
            if (go.name == k_LightingRigName || go.name.StartsWith("Asteroid_")) return false;

            if (go.name.Equals("fbx", System.StringComparison.OrdinalIgnoreCase) ||
                go.name.IndexOf("asteroid", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                MeshFilter mf = go.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ApplyLightingRig(Transform asteroidTransform)
        {
            int asteroidLayer = LayerMask.NameToLayer(k_AsteroidLayerName);
            if (asteroidLayer < 0) asteroidLayer = k_AsteroidLayerIndex;

            // Assign the asteroid object and all its geometry to the dedicated Asteroid layer
            asteroidTransform.gameObject.layer = asteroidLayer;
            foreach (Transform child in asteroidTransform.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == k_LightingRigName || child.name.StartsWith("Asteroid_"))
                {
                    continue;
                }

                child.gameObject.layer = asteroidLayer;
                MeshRenderer mr = child.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    // Asteroid receives default scene lights + dedicated Asteroid light layer (bit 0 | bit 1 = 3)
                    mr.renderingLayerMask = (1u << 0) | k_DedicatedLightLayerMask;
                    EditorUtility.SetDirty(mr);
                }

                // Ensure solid non-convex MeshCollider matches the exact rocky asteroid surface
                MeshFilter mf = child.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    MeshCollider mc = child.GetComponent<MeshCollider>();
                    if (mc == null)
                    {
                        mc = child.gameObject.AddComponent<MeshCollider>();
                    }
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                    mc.isTrigger = false;
                    mc.enabled = true;
                    EditorUtility.SetDirty(mc);
                }
            }

            // Find or create child Asteroid_LightingRig
            Transform rigTransform = asteroidTransform.Find(k_LightingRigName);
            GameObject rigGo;
            if (rigTransform == null)
            {
                rigGo = new GameObject(k_LightingRigName);
                rigGo.transform.SetParent(asteroidTransform, false);
                rigGo.transform.localPosition = Vector3.zero;
                rigGo.transform.localRotation = Quaternion.identity;
                rigGo.transform.localScale = Vector3.one;
            }
            else
            {
                rigGo = rigTransform.gameObject;
            }
            rigGo.layer = asteroidLayer;

            // Position isolated point lights around the rock
            // 1. Key Light (Warm Sunlight, Top-Front-Right)
            SetupPointLight(
                rigGo.transform,
                "Asteroid_TopKeyLight",
                new Vector3(80f, 130f, -90f),
                new Color(1.0f, 0.95f, 0.88f),
                16000.0f,
                450.0f,
                asteroidLayer
            );

            // 2. Front Fill Light (Clean Neutral Daylight, Directly in Front)
            SetupPointLight(
                rigGo.transform,
                "Asteroid_FrontFillLight",
                new Vector3(0f, 10f, -140f),
                new Color(0.88f, 0.94f, 1.0f),
                10000.0f,
                400.0f,
                asteroidLayer
            );

            // 3. Bottom Rim Light (Cosmic Nebula Cyan, Underside/Rim)
            SetupPointLight(
                rigGo.transform,
                "Asteroid_BottomRimLight",
                new Vector3(-100f, -100f, 100f),
                new Color(0.25f, 0.75f, 1.0f),
                8000.0f,
                400.0f,
                asteroidLayer
            );

            // 4. Back Edge Light (Amber Rim, Back-Right)
            SetupPointLight(
                rigGo.transform,
                "Asteroid_BackRimLight",
                new Vector3(100f, -60f, 100f),
                new Color(0.95f, 0.80f, 0.60f),
                7000.0f,
                400.0f,
                asteroidLayer
            );
        }

        private static void SetupPointLight(
            Transform parent,
            string lightName,
            Vector3 localPos,
            Color color,
            float intensity,
            float range,
            int asteroidLayer)
        {
            Transform lightTrans = parent.Find(lightName);
            GameObject lightGo;
            if (lightTrans == null)
            {
                lightGo = new GameObject(lightName);
                lightGo.transform.SetParent(parent, false);
            }
            else
            {
                lightGo = lightTrans.gameObject;
            }

            lightGo.layer = asteroidLayer;
            lightGo.transform.localPosition = localPos;
            lightGo.transform.localRotation = Quaternion.identity;
            lightGo.transform.localScale = Vector3.one;

            Light light = lightGo.GetComponent<Light>();
            if (light == null)
            {
                light = lightGo.AddComponent<Light>();
            }

            light.type = LightType.Point;
            light.color = color;
            light.intensity = 0f;
            light.enabled = false; // Disabled so asteroid lights NEVER bleed into the station interior
            light.range = range;
            light.shadows = LightShadows.None;

            // CRITICAL ISOLATION:
            // 1. CullingMask is locked to the Asteroid layer ONLY!
            //    Any object in the Default layer (Space station, player, interior, etc.) receives 0 light.
            light.cullingMask = 1 << asteroidLayer;

            // 2. RenderingLayerMask is locked to Light Layer 1 ONLY (bit 1)!
            //    All default objects have renderingLayerMask = 1, so URP skips them completely.
            light.renderingLayerMask = (int)k_DedicatedLightLayerMask;

            UniversalAdditionalLightData additionalLightData = lightGo.GetComponent<UniversalAdditionalLightData>();
            if (additionalLightData != null)
            {
                additionalLightData.renderingLayers = k_DedicatedLightLayerMask;
                EditorUtility.SetDirty(additionalLightData);
            }

            EditorUtility.SetDirty(light);
            EditorUtility.SetDirty(lightGo);
        }

        // =========================================================================
        // SPACE DORR COSMIC NEBULA SKYBOX TOOLS (PANORAMIC 360 PNG & PROCEDURAL)
        // =========================================================================
    }
}
