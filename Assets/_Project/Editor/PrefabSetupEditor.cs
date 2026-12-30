using UnityEditor;
using UnityEngine;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Tool Editor untuk membangun ulang material URP & prefab kustom
    /// (Asteroid Mining Outpost & senjata FPS Alien Plasma Carbine).
    /// </summary>
    public static class PrefabSetupEditor
    {
        private const string k_MiningOutpostFolder = "Assets/_Project/Art/Models/MiningOutpost";
        private const string k_MiningOutpostFbxPath = "Assets/_Project/Art/Models/MiningOutpost/AsteroidMiningOutpost.fbx";
        private const string k_MiningOutpostMatsFolder = "Assets/_Project/Art/Models/MiningOutpost/Materials";
        private const string k_MiningOutpostPrefabPath = "Assets/_Project/Art/Models/MiningOutpost/AsteroidMiningOutpost.prefab";
        private const string k_AlienCarbineFbxPath = "Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.fbx";
        private const string k_AlienCarbineMatsFolder = "Assets/_Project/Art/Models/Weapons/Materials";
        private const string k_AlienCarbinePrefabPath = "Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab";

        public static void EnsureMiningOutpostPrefabIfNeeded()
        {
            bool fbxExists = AssetDatabase.LoadAssetAtPath<GameObject>(k_MiningOutpostFbxPath) != null;
            bool prefabExists = AssetDatabase.LoadAssetAtPath<GameObject>(k_MiningOutpostPrefabPath) != null;
            if (fbxExists && !prefabExists)
            {
                SetupMiningOutpostMaterialsAndPrefab();
            }
        }

        [MenuItem("Tools/Space Dorr/Setup Mining Outpost Materials and Prefab")]
        public static void SetupMiningOutpostMaterialsAndPrefab()
        {
            EditorAssetUtility.EnsureFolderExists(k_MiningOutpostMatsFolder);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[SpaceDorr] Universal Render Pipeline/Lit shader not found.");
                return;
            }

            var palette = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Mat_Hull_White"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Hull_White",       new Color(0.90f, 0.92f, 0.95f), 0.08f, 0.56f, Color.black, 0f),
                ["Mat_Accent_RedOrange"] = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Accent_RedOrange", new Color(0.84f, 0.22f, 0.14f), 0.12f, 0.60f, Color.black, 0f),
                ["Mat_Safety_Yellow"]    = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Safety_Yellow",    new Color(0.94f, 0.70f, 0.08f), 0.14f, 0.58f, Color.black, 0f),
                ["Mat_Frame_DarkSlate"]  = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Frame_DarkSlate",  new Color(0.18f, 0.22f, 0.28f), 0.55f, 0.48f, Color.black, 0f),
                ["Mat_Deck_MidGray"]     = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Deck_MidGray",     new Color(0.46f, 0.50f, 0.56f), 0.35f, 0.46f, Color.black, 0f),
                ["Mat_Hazard_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Hazard_Dark",      new Color(0.11f, 0.13f, 0.17f), 0.40f, 0.42f, Color.black, 0f),
                ["Mat_Glass_Cyan"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Glass_Cyan",       new Color(0.12f, 0.72f, 0.96f), 0.15f, 0.85f, new Color(0.16f, 0.82f, 1.0f), 1.8f),
                ["Mat_Glow_Amber"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Glow_Amber",       new Color(1.00f, 0.58f, 0.12f), 0.05f, 0.80f, new Color(1.00f, 0.58f, 0.12f), 2.8f),
                ["Mat_Glow_White"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_MiningOutpostMatsFolder, "Mat_Glow_White",       new Color(0.95f, 0.98f, 1.00f), 0.00f, 0.90f, new Color(0.92f, 0.97f, 1.0f), 3.0f),
            };

            // Configure FBX ModelImporter & remap all material slots to our crisp URP materials
            ModelImporter importer = AssetImporter.GetAtPath(k_MiningOutpostFbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                foreach (var kv in palette)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                importer.SaveAndReimport();
            }

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(k_MiningOutpostFbxPath);
            if (fbxAsset == null)
            {
                Debug.LogWarning("[SpaceDorr] AsteroidMiningOutpost.fbx not found yet at " + k_MiningOutpostFbxPath);
                return;
            }

            // Build clean standalone Prefab ready to drag onto the asteroid in GamePlay scene
            GameObject tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            if (tempInstance != null)
            {
                try
                {
                    tempInstance.name = "AsteroidMiningOutpost";
                    foreach (MeshRenderer mr in tempInstance.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        Material[] mats = mr.sharedMaterials;
                        bool replaced = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != null && palette.TryGetValue(mats[i].name, out Material urpMat))
                            {
                                mats[i] = urpMat;
                                replaced = true;
                            }
                        }
                        if (replaced)
                        {
                            mr.sharedMaterials = mats;
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(tempInstance, k_MiningOutpostPrefabPath);
                    Debug.Log("[SpaceDorr] Ready-to-use URP Prefab created at: " + k_MiningOutpostPrefabPath);
                }
                finally
                {
                    Object.DestroyImmediate(tempInstance);
                }
            }

            AssetDatabase.SaveAssets();
        }

        public static void EnsureAlienCarbinePrefabIfNeeded()
        {
            if (!System.IO.File.Exists(k_AlienCarbineFbxPath)) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(k_AlienCarbinePrefabPath) != null) return;
            RebuildAlienCarbinePrefab();
        }

        [MenuItem("Tools/Space Dorr/Weapons/Rebuild Alien Plasma Carbine URP Prefab")]
        public static void RebuildAlienCarbinePrefab()
        {
            if (!System.IO.File.Exists(k_AlienCarbineFbxPath))
            {
                Debug.LogWarning("[SpaceDorr] AlienPlasmaCarbine.fbx tidak ditemukan di: " + k_AlienCarbineFbxPath);
                return;
            }

            EditorAssetUtility.EnsureFolderExists("Assets/_Project/Art/Models/Weapons");
            EditorAssetUtility.EnsureFolderExists(k_AlienCarbineMatsFolder);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[SpaceDorr] URP Lit shader tidak ditemukan.");
                return;
            }

            var palette = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["AlienVioletShell"] = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_AlienCarbineMatsFolder, "AlienVioletShell", new Color(0.24f, 0.14f, 0.46f), 0.38f, 0.70f, Color.black, 0f),
                ["AlienVioletDark"]  = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_AlienCarbineMatsFolder, "AlienVioletDark",  new Color(0.12f, 0.07f, 0.26f), 0.48f, 0.62f, Color.black, 0f),
                ["ChassisGunmetal"]  = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_AlienCarbineMatsFolder, "ChassisGunmetal",  new Color(0.14f, 0.16f, 0.22f), 0.82f, 0.68f, Color.black, 0f),
                ["GripMatte"]        = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_AlienCarbineMatsFolder, "GripMatte",        new Color(0.08f, 0.09f, 0.12f), 0.18f, 0.28f, Color.black, 0f),
                ["PlasmaCyanGlow"]   = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_AlienCarbineMatsFolder, "PlasmaCyanGlow",   new Color(0.24f, 0.96f, 0.86f), 0.00f, 0.92f, new Color(0.22f, 0.98f, 0.88f), 3.4f),
            };

            ModelImporter importer = AssetImporter.GetAtPath(k_AlienCarbineFbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                foreach (var kv in palette)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                importer.SaveAndReimport();
            }

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(k_AlienCarbineFbxPath);
            if (fbxAsset == null) return;

            GameObject tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            if (tempInstance != null)
            {
                try
                {
                    tempInstance.name = "AlienPlasmaCarbine";
                    foreach (MeshRenderer mr in tempInstance.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = true;
                        Material[] mats = mr.sharedMaterials;
                        bool replaced = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != null && palette.TryGetValue(mats[i].name, out Material urpMat))
                            {
                                mats[i] = urpMat;
                                replaced = true;
                            }
                        }
                        if (replaced) mr.sharedMaterials = mats;
                    }

                    PrefabUtility.SaveAsPrefabAsset(tempInstance, k_AlienCarbinePrefabPath);
                    Debug.Log("[SpaceDorr] Alien Plasma Carbine URP Prefab berhasil dibuat di: " + k_AlienCarbinePrefabPath);
                }
                finally
                {
                    Object.DestroyImmediate(tempInstance);
                }
            }

            AssetDatabase.SaveAssets();
        }
    }
}
