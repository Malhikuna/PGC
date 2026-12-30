using SpaceDorr.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Tool Editor untuk menyiapkan dan mengganti skybox nebula (panoramik / prosedural)
    /// serta backdrop angkasa bergaya No Man's Sky.
    /// </summary>
    public static class SpaceSkyboxEditor
    {
        private const string k_PanoramicTexturePath = "Assets/_Project/Art/Environment/Textures/CosmicNebula_Panoramic.png";
        private const string k_SpaceBgMaterialsFolder = "Assets/_Project/Art/Environment/Materials";
        private const string k_PanoramicMatPath = "Assets/_Project/Art/Environment/Materials/CosmicNebula_Panoramic_Skybox.mat";
        private const string k_ProceduralMatPath = "Assets/_Project/Art/Environment/Materials/CosmicNebula_Procedural_Skybox.mat";
        private const string k_ProceduralShaderPath = "Assets/_Project/Shaders/CosmicNebulaSkybox.shader";

        public static void EnsureCosmicSkyboxesIfNeeded()
        {
            // Always refresh the AAA No Man's Sky HDR Procedural Skybox material & apply if scene still uses old/panoramic skybox
            Material procMat = CreateOrUpdateProceduralSkyboxMaterial();
            CreateOrUpdatePanoramicSkyboxMaterial();
            AssetDatabase.SaveAssets();

            if (procMat != null)
            {
                ApplySkyboxMaterialToActiveScene(procMat);
            }
        }

        [MenuItem("Tools/Space Dorr/Apply AAA No Man's Sky Space Backdrop")]
        public static void ApplyNoMansSkyBackdropMenu()
        {
            SetupBothSkyboxesInternal(applyToActiveScene: true);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.17f, 0.30f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.09f, 0.17f, 1.0f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.04f, 0.08f, 1.0f);
            DynamicGI.UpdateEnvironment();
            Debug.Log("[SpaceDorr] Applied AAA No Man's Sky HDR Procedural Skybox & harmonized cosmic ambient lighting.");
        }

        [MenuItem("Tools/Space Dorr/Setup Both Cosmic Nebula Skyboxes")]
        public static void SetupBothSkyboxesMenu()
        {
            SetupBothSkyboxesInternal(applyToActiveScene: true);
        }

        [MenuItem("Tools/Space Dorr/Use Panoramic Nebula Skybox")]
        public static void UsePanoramicNebulaSkybox()
        {
            Material mat = CreateOrUpdatePanoramicSkyboxMaterial();
            if (mat != null)
            {
                ApplySkyboxMaterialToActiveScene(mat);
                Debug.Log("[SpaceDorr] Applied CosmicNebula_Panoramic_Skybox to active scene.");
            }
        }

        [MenuItem("Tools/Space Dorr/Use Procedural Nebula Skybox")]
        public static void UseProceduralNebulaSkybox()
        {
            Material mat = CreateOrUpdateProceduralSkyboxMaterial();
            if (mat != null)
            {
                ApplySkyboxMaterialToActiveScene(mat);
                Debug.Log("[SpaceDorr] Applied CosmicNebula_Procedural_Skybox to active scene.");
            }
        }

        private static void SetupBothSkyboxesInternal(bool applyToActiveScene)
        {
            EnsureSpaceBackgroundFolders();
            ConfigurePanoramicSkyboxTextureImporter();

            Material panoMat = CreateOrUpdatePanoramicSkyboxMaterial();
            Material procMat = CreateOrUpdateProceduralSkyboxMaterial();

            AssetDatabase.SaveAssets();

            if (applyToActiveScene)
            {
                // Default to the crisp, infinite-resolution AAA Procedural HDR Skybox (zero texture blur!)
                Material preferred = procMat != null ? procMat : panoMat;
                if (preferred != null)
                {
                    ApplySkyboxMaterialToActiveScene(preferred);
                    Debug.Log($"[SpaceDorr] Both Cosmic Nebula Skybox materials ready. Active Skybox set to: {preferred.name}");
                }
            }
        }

        private static void EnsureSpaceBackgroundFolders()
        {
            EditorAssetUtility.EnsureFolderExists("Assets/_Project/Art/Environment/Textures");
            EditorAssetUtility.EnsureFolderExists(k_SpaceBgMaterialsFolder);
        }

        private static void ConfigurePanoramicSkyboxTextureImporter()
        {
            TextureImporter importer = AssetImporter.GetAtPath(k_PanoramicTexturePath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.wrapModeU != TextureWrapMode.Repeat) { importer.wrapModeU = TextureWrapMode.Repeat; changed = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; changed = true; }
            if (importer.maxTextureSize < 4096) { importer.maxTextureSize = 4096; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdatePanoramicSkyboxMaterial()
        {
            EnsureSpaceBackgroundFolders();
            ConfigurePanoramicSkyboxTextureImporter();

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(k_PanoramicTexturePath);
            Shader panoShader = Shader.Find("Skybox/Panoramic");
            if (panoShader == null)
            {
                Debug.LogWarning("[SpaceDorr] Built-in 'Skybox/Panoramic' shader not found.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(k_PanoramicMatPath);
            if (mat == null)
            {
                mat = new Material(panoShader);
                AssetDatabase.CreateAsset(mat, k_PanoramicMatPath);
            }
            else
            {
                mat.shader = panoShader;
            }

            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
            }
            mat.SetColor("_Tint", new Color(0.55f, 0.55f, 0.58f, 1.0f));
            mat.SetFloat("_Exposure", 1.15f);
            mat.SetFloat("_Rotation", 0f);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            mat.SetFloat("_MirrorOnBack", 0f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateProceduralSkyboxMaterial()
        {
            EnsureSpaceBackgroundFolders();

            Shader procShader = AssetDatabase.LoadAssetAtPath<Shader>(k_ProceduralShaderPath);
            if (procShader == null) procShader = Shader.Find("SpaceDorr/CosmicNebulaSkybox");
            if (procShader == null)
            {
                Debug.LogWarning("[SpaceDorr] 'SpaceDorr/CosmicNebulaSkybox' shader not found yet.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(k_ProceduralMatPath);
            if (mat == null)
            {
                mat = new Material(procShader);
                AssetDatabase.CreateAsset(mat, k_ProceduralMatPath);
            }
            else
            {
                mat.shader = procShader;
            }

            mat.SetColor("_ZenithColor", new Color(0.010f, 0.016f, 0.055f, 1.0f));
            mat.SetColor("_HorizonColor", new Color(0.045f, 0.068f, 0.195f, 1.0f));
            mat.SetColor("_NadirColor", new Color(0.008f, 0.012f, 0.038f, 1.0f));
            mat.SetColor("_NebulaBlueColor", new Color(0.07f, 0.24f, 0.72f, 1.0f));
            mat.SetColor("_NebulaPurpleColor", new Color(0.34f, 0.14f, 0.68f, 1.0f));
            mat.SetColor("_NebulaMagentaColor", new Color(0.68f, 0.20f, 0.64f, 1.0f));
            mat.SetFloat("_NebulaIntensity", 0.88f);
            mat.SetFloat("_NebulaScale", 1.65f);
            mat.SetVector("_SunDirection", new Vector4(0.55f, 0.72f, -0.42f, 0.0f));
            mat.SetColor("_SunColor", new Color(1.0f, 0.96f, 0.88f, 1.0f));
            mat.SetColor("_SunHaloColor", new Color(0.55f, 0.62f, 1.0f, 1.0f));
            mat.SetFloat("_SunSize", 950.0f);
            mat.SetFloat("_SunIntensity", 3.2f);
            mat.SetFloat("_StarDensity", 1.15f);
            mat.SetFloat("_StarBrightness", 2.1f);
            mat.SetFloat("_TwinkleSpeed", 0.9f);
            mat.SetFloat("_Exposure", 1.0f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplySkyboxMaterialToActiveScene(Material skyboxMat)
        {
            if (skyboxMat == null) return;
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.isLoaded) return;

            RenderSettings.skybox = skyboxMat;
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(activeScene);
        }

        // =========================================================================
        // ASTEROID MINING OUTPOST (NO MAN'S SKY STYLE) URP MATERIALS & PREFAB SETUP
        // =========================================================================
    }
}
