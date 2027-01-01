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
        private const string k_TerminalFbxPath = "Assets/_Project/Art/Models/Facilities/ManagementTerminal.fbx";
        private const string k_TerminalMatsFolder = "Assets/_Project/Art/Models/Facilities/Materials";
        private const string k_TerminalPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_ManagementTerminal.prefab";
        private const string k_TerminalSoPath = "Assets/_Project/Data/Facilities/Facility_ManagementTerminal.asset";

        private const string k_StorageFbxPath = "Assets/_Project/Art/Models/Facilities/CentralStorage.fbx";
        private const string k_StoragePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_CentralStorage.prefab";
        private const string k_StorageSoPath = "Assets/_Project/Data/Facilities/Facility_CentralStorage.asset";

        private const string k_GeneratorFbxPath = "Assets/_Project/Art/Models/Facilities/PowerGenerator.fbx";
        private const string k_GeneratorPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_PowerGenerator.prefab";
        private const string k_GeneratorSoPath = "Assets/_Project/Data/Facilities/Facility_PowerGenerator.asset";

        private const string k_DrillStdFbxPath = "Assets/_Project/Art/Models/Facilities/MiningDrill_Standard.fbx";
        private const string k_DrillStdPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Standard.prefab";
        private const string k_DrillStdSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Standard.asset";

        private const string k_DrillLargeFbxPath = "Assets/_Project/Art/Models/Facilities/MiningDrill_Large.fbx";
        private const string k_DrillLargePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Large.prefab";
        private const string k_DrillLargeSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Large.asset";

        private const string k_UpgMiningIndSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningIndividualEfficiency.asset";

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

        public static void EnsureManagementTerminalPrefabIfNeeded()
        {
            if (!System.IO.File.Exists(k_TerminalFbxPath)) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(k_TerminalPrefabPath) != null) return;
            SetupManagementTerminalMaterialsAndPrefab();
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild Management Terminal URP Prefab")]
        public static void SetupManagementTerminalMaterialsAndPrefab()
        {
            if (!System.IO.File.Exists(k_TerminalFbxPath))
            {
                Debug.LogWarning("[SpaceDorr] ManagementTerminal.fbx tidak ditemukan di: " + k_TerminalFbxPath);
                return;
            }

            EditorAssetUtility.EnsureFolderExists(k_TerminalMatsFolder);
            EditorAssetUtility.EnsureFolderExists("Assets/_Project/Prefabs/Facilities");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[SpaceDorr] URP Lit shader tidak ditemukan.");
                return;
            }

            Texture2D sideScreenTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{k_TerminalMatsFolder}/ManagementTerminal_SideScreen.png");

            // Layar utama dibuat kaca CRT hitam gelap (tanpa tekstur placeholder) agar UI World-Space tampil bersih
            Material mainScreenMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(
                urpLit, k_TerminalMatsFolder, "Mat_Screen_CyanGlow",
                new Color(0.02f, 0.04f, 0.06f),
                0.12f, 0.88f,
                Color.black,
                0f);
            mainScreenMat.SetTexture("_BaseMap", null);
            mainScreenMat.SetTexture("_MainTex", null);
            mainScreenMat.SetTexture("_EmissionMap", null);
            EditorUtility.SetDirty(mainScreenMat);

            Material sideScreenMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(
                urpLit, k_TerminalMatsFolder, "Mat_SideScreen_Glow",
                sideScreenTex != null ? Color.white : new Color(1.00f, 0.66f, 0.22f),
                0.00f, 0.82f,
                sideScreenTex != null ? Color.white : new Color(1.00f, 0.64f, 0.20f),
                sideScreenTex != null ? 1.30f : 2.0f);
            if (sideScreenTex != null)
            {
                sideScreenMat.SetTexture("_BaseMap", sideScreenTex);
                sideScreenMat.SetTexture("_MainTex", sideScreenTex);
                sideScreenMat.SetTexture("_EmissionMap", sideScreenTex);
                EditorUtility.SetDirty(sideScreenMat);
            }

            var palette = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Mat_Cream_Retro"]     = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Cream_Retro",     new Color(0.86f, 0.81f, 0.72f), 0.05f, 0.54f, Color.black, 0f),
                ["Mat_Slate_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Slate_Dark",      new Color(0.17f, 0.21f, 0.26f), 0.38f, 0.54f, Color.black, 0f),
                ["Mat_Charcoal_Trim"]   = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Charcoal_Trim",   new Color(0.09f, 0.11f, 0.14f), 0.25f, 0.50f, Color.black, 0f),
                ["Mat_Metal_Trim"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Metal_Trim",      new Color(0.52f, 0.57f, 0.63f), 0.78f, 0.68f, Color.black, 0f),
                ["Mat_Screen_CyanGlow"] = mainScreenMat,
                ["Mat_SideScreen_Glow"] = sideScreenMat,
                ["Mat_Lamp_OrangeGlow"] = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Lamp_OrangeGlow", new Color(1.00f, 0.44f, 0.14f), 0.00f, 0.82f, new Color(1.00f, 0.40f, 0.10f), 2.8f),
                ["Mat_Key_Teal"]        = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Teal",        new Color(0.16f, 0.68f, 0.68f), 0.05f, 0.62f, Color.black, 0f),
                ["Mat_Key_Amber"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Amber",       new Color(0.94f, 0.62f, 0.12f), 0.05f, 0.62f, Color.black, 0f),
                ["Mat_Key_Red"]         = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Red",         new Color(0.86f, 0.20f, 0.18f), 0.05f, 0.62f, Color.black, 0f),
                ["Mat_Cable_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Cable_Dark",      new Color(0.08f, 0.09f, 0.11f), 0.10f, 0.28f, Color.black, 0f),
            };

            ModelImporter importer = AssetImporter.GetAtPath(k_TerminalFbxPath) as ModelImporter;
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

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(k_TerminalFbxPath);
            if (fbxAsset == null) return;

            GameObject tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            if (tempInstance != null)
            {
                try
                {
                    tempInstance.name = "Facility_ManagementTerminal";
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
                        if (replaced) mr.sharedMaterials = mats;
                    }

                    BoxCollider box = tempInstance.GetComponent<BoxCollider>();
                    if (box == null) box = tempInstance.AddComponent<BoxCollider>();
                    box.center = new Vector3(0.12f, 0.94f, 0f);
                    box.size = new Vector3(2.20f, 1.90f, 1.05f);

                    GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempInstance, k_TerminalPrefabPath);
                    Debug.Log("[SpaceDorr] Management Terminal URP Prefab berhasil dibuat di: " + k_TerminalPrefabPath);

                    // Hubungkan otomatis ke Facility_ManagementTerminal.asset jika sudah tersedia
                    SpaceDorr.Building.FacilityDefinitionSO termSo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Building.FacilityDefinitionSO>(k_TerminalSoPath);
                    if (termSo != null && savedPrefab != null)
                    {
                        SerializedObject so = new SerializedObject(termSo);
                        SerializedProperty prefabProp = so.FindProperty("m_prefab");
                        if (prefabProp != null)
                        {
                            prefabProp.objectReferenceValue = savedPrefab;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(termSo);
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(tempInstance);
                }
            }

            AssetDatabase.SaveAssets();
        }

        public static void EnsureCoreFacilitiesPrefabsIfNeeded()
        {
            bool needStorage = System.IO.File.Exists(k_StorageFbxPath) && AssetDatabase.LoadAssetAtPath<GameObject>(k_StoragePrefabPath) == null;
            bool needGen = System.IO.File.Exists(k_GeneratorFbxPath) && AssetDatabase.LoadAssetAtPath<GameObject>(k_GeneratorPrefabPath) == null;
            bool needDrillStd = System.IO.File.Exists(k_DrillStdFbxPath) && AssetDatabase.LoadAssetAtPath<GameObject>(k_DrillStdPrefabPath) == null;
            bool needDrillLarge = System.IO.File.Exists(k_DrillLargeFbxPath) && AssetDatabase.LoadAssetAtPath<GameObject>(k_DrillLargePrefabPath) == null;

            if (needStorage || needGen || needDrillStd || needDrillLarge)
            {
                SetupAllFacilityURPPrefabs();
            }
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild All Facility URP Prefabs", false, 20)]
        public static void SetupAllFacilityURPPrefabs()
        {
            SetupManagementTerminalMaterialsAndPrefab();
            SetupCentralStoragePrefab();
            SetupPowerGeneratorPrefab();
            SetupMiningDrillStandardPrefab();
            SetupMiningDrillLargePrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpaceDorr] Semua URP Prefab fasilitas (Terminal, Storage, Generator, Drill 1x1 & 2x2) selesai dibangun ulang.");
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild Central Storage URP Prefab", false, 21)]
        public static void SetupCentralStoragePrefab()
        {
            var palette = BuildSharedFacilityPalette(out bool ok);
            if (!ok) return;

            GameObject saved = BuildRemappedFacilityPrefab(
                k_StorageFbxPath,
                k_StoragePrefabPath,
                "Facility_CentralStorage",
                palette,
                new Vector3(0f, 2.20f, 0f),
                new Vector3(3.60f, 4.40f, 3.60f),
                instance =>
                {
                    Transform gaugeTr = FindChildRecursive(instance.transform, "Storage_FillGauge");
                    Transform beaconTr = FindChildRecursive(instance.transform, "Storage_StatusBeacon");
                    Renderer gaugeRen = gaugeTr != null ? gaugeTr.GetComponent<Renderer>() : null;
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    SpaceDorr.Mining.CentralStorageVisualController visual = instance.GetComponent<SpaceDorr.Mining.CentralStorageVisualController>();
                    if (visual == null) visual = instance.AddComponent<SpaceDorr.Mining.CentralStorageVisualController>();
                    visual.EditorConfigure(gaugeTr, gaugeRen, beaconRen);
                });

            LinkPrefabToFacilitySO(k_StorageSoPath, saved);
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild Power Generator URP Prefab", false, 22)]
        public static void SetupPowerGeneratorPrefab()
        {
            var palette = BuildSharedFacilityPalette(out bool ok);
            if (!ok) return;

            GameObject saved = BuildRemappedFacilityPrefab(
                k_GeneratorFbxPath,
                k_GeneratorPrefabPath,
                "Facility_PowerGenerator",
                palette,
                new Vector3(0f, 1.55f, 0f),
                new Vector3(3.85f, 3.10f, 2.85f),
                instance =>
                {
                    Transform rotorTr = FindChildRecursive(instance.transform, "Generator_CoreRotor");
                    Transform beaconTr = FindChildRecursive(instance.transform, "Generator_StatusBeacon");
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    SpaceDorr.Power.PowerGeneratorVisualController visual = instance.GetComponent<SpaceDorr.Power.PowerGeneratorVisualController>();
                    if (visual == null) visual = instance.AddComponent<SpaceDorr.Power.PowerGeneratorVisualController>();
                    visual.EditorConfigure(rotorTr, beaconRen);
                });

            LinkPrefabToFacilitySO(k_GeneratorSoPath, saved);
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild Standard Mining Drill URP Prefab", false, 23)]
        public static void SetupMiningDrillStandardPrefab()
        {
            var palette = BuildSharedFacilityPalette(out bool ok);
            if (!ok) return;

            SpaceDorr.Building.FacilityDefinitionSO drillSo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Building.FacilityDefinitionSO>(k_DrillStdSoPath);
            SpaceDorr.Progression.UpgradeTrackSO indTrackSo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Progression.UpgradeTrackSO>(k_UpgMiningIndSoPath);

            GameObject saved = BuildRemappedFacilityPrefab(
                k_DrillStdFbxPath,
                k_DrillStdPrefabPath,
                "Facility_MiningDrill_Standard",
                palette,
                new Vector3(0f, 1.72f, 0f),
                new Vector3(2.25f, 3.45f, 2.25f),
                instance =>
                {
                    Transform rotorTr = FindChildRecursive(instance.transform, "Drill_AugerRotor");
                    Transform beaconTr = FindChildRecursive(instance.transform, "Drill_StatusBeacon");
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    SpaceDorr.Mining.MiningFacility facility = instance.GetComponent<SpaceDorr.Mining.MiningFacility>();
                    if (facility == null) facility = instance.AddComponent<SpaceDorr.Mining.MiningFacility>();
                    facility.EditorConfigure(drillSo, indTrackSo, "drill_standard", "Standard Drill", 0, SpaceDorr.Building.PowerPriority.Normal, rotorTr, beaconRen);
                });

            LinkPrefabToFacilitySO(k_DrillStdSoPath, saved);
        }

        [MenuItem("Tools/Space Dorr/Facilities/Rebuild Large Mining Drill URP Prefab", false, 24)]
        public static void SetupMiningDrillLargePrefab()
        {
            var palette = BuildSharedFacilityPalette(out bool ok);
            if (!ok) return;

            SpaceDorr.Building.FacilityDefinitionSO drillSo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Building.FacilityDefinitionSO>(k_DrillLargeSoPath);
            SpaceDorr.Progression.UpgradeTrackSO indTrackSo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Progression.UpgradeTrackSO>(k_UpgMiningIndSoPath);

            GameObject saved = BuildRemappedFacilityPrefab(
                k_DrillLargeFbxPath,
                k_DrillLargePrefabPath,
                "Facility_MiningDrill_Large",
                palette,
                new Vector3(0f, 2.42f, 0f),
                new Vector3(3.85f, 4.85f, 3.85f),
                instance =>
                {
                    Transform rotorTr = FindChildRecursive(instance.transform, "DrillLarge_AugerRotor");
                    Transform beaconTr = FindChildRecursive(instance.transform, "DrillLarge_StatusBeacon");
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    SpaceDorr.Mining.MiningFacility facility = instance.GetComponent<SpaceDorr.Mining.MiningFacility>();
                    if (facility == null) facility = instance.AddComponent<SpaceDorr.Mining.MiningFacility>();
                    facility.EditorConfigure(drillSo, indTrackSo, "drill_large", "Large Drill", 0, SpaceDorr.Building.PowerPriority.Normal, rotorTr, beaconRen);
                });

            LinkPrefabToFacilitySO(k_DrillLargeSoPath, saved);
        }

        private static System.Collections.Generic.Dictionary<string, Material> BuildSharedFacilityPalette(out bool ok)
        {
            ok = false;
            EditorAssetUtility.EnsureFolderExists(k_TerminalMatsFolder);
            EditorAssetUtility.EnsureFolderExists("Assets/_Project/Prefabs/Facilities");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[SpaceDorr] URP Lit shader tidak ditemukan.");
                return null;
            }

            ok = true;
            return new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Mat_Cream_Retro"]     = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Cream_Retro",     new Color(0.86f, 0.81f, 0.72f), 0.05f, 0.54f, Color.black, 0f),
                ["Mat_Slate_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Slate_Dark",      new Color(0.17f, 0.21f, 0.26f), 0.38f, 0.54f, Color.black, 0f),
                ["Mat_Charcoal_Trim"]   = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Charcoal_Trim",   new Color(0.09f, 0.11f, 0.14f), 0.25f, 0.50f, Color.black, 0f),
                ["Mat_Metal_Trim"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Metal_Trim",      new Color(0.52f, 0.57f, 0.63f), 0.78f, 0.68f, Color.black, 0f),
                ["Mat_Cable_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Cable_Dark",      new Color(0.08f, 0.09f, 0.11f), 0.10f, 0.28f, Color.black, 0f),
                ["Mat_Key_Teal"]        = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Teal",        new Color(0.16f, 0.68f, 0.68f), 0.06f, 0.62f, Color.black, 0f),
                ["Mat_Key_Amber"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Amber",       new Color(0.94f, 0.64f, 0.12f), 0.08f, 0.64f, Color.black, 0f),
                ["Mat_Key_Red"]         = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Key_Red",         new Color(0.86f, 0.21f, 0.18f), 0.08f, 0.62f, Color.black, 0f),
                ["Mat_Retro_Orange"]    = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Retro_Orange",    new Color(0.95f, 0.42f, 0.14f), 0.08f, 0.64f, Color.black, 0f),
                ["Mat_Lamp_OrangeGlow"] = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Lamp_OrangeGlow", new Color(1.00f, 0.44f, 0.14f), 0.00f, 0.82f, new Color(1.00f, 0.42f, 0.10f), 2.8f),
                ["Mat_Glow_Cyan"]       = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Glow_Cyan",       new Color(0.18f, 0.90f, 0.96f), 0.00f, 0.86f, new Color(0.16f, 0.92f, 1.00f), 2.6f),
                ["Mat_Status_Beacon"]   = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Status_Beacon",   new Color(0.25f, 0.94f, 0.78f), 0.00f, 0.86f, new Color(0.25f, 0.94f, 0.78f), 2.6f),
                ["Mat_Glass_Dark"]      = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_TerminalMatsFolder, "Mat_Glass_Dark",      new Color(0.05f, 0.09f, 0.13f), 0.18f, 0.82f, Color.black, 0f),
            };
        }

        private static GameObject BuildRemappedFacilityPrefab(
            string fbxPath,
            string prefabPath,
            string rootName,
            System.Collections.Generic.Dictionary<string, Material> palette,
            Vector3 colliderCenter,
            Vector3 colliderSize,
            System.Action<GameObject> configureHook)
        {
            if (!System.IO.File.Exists(fbxPath))
            {
                Debug.LogWarning("[SpaceDorr] FBX fasilitas tidak ditemukan di: " + fbxPath);
                return null;
            }

            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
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

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null) return null;

            GameObject tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            if (tempInstance == null) return null;

            try
            {
                tempInstance.name = rootName;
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
                    if (replaced) mr.sharedMaterials = mats;
                }

                BoxCollider box = tempInstance.GetComponent<BoxCollider>();
                if (box == null) box = tempInstance.AddComponent<BoxCollider>();
                box.center = colliderCenter;
                box.size = colliderSize;

                if (configureHook != null)
                {
                    configureHook(tempInstance);
                }

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempInstance, prefabPath);
                Debug.Log("[SpaceDorr] Facility URP Prefab berhasil dibuat di: " + prefabPath);
                return savedPrefab;
            }
            finally
            {
                Object.DestroyImmediate(tempInstance);
            }
        }

        private static void LinkPrefabToFacilitySO(string soPath, GameObject savedPrefab)
        {
            if (savedPrefab == null) return;
            SpaceDorr.Building.FacilityDefinitionSO facilitySo = AssetDatabase.LoadAssetAtPath<SpaceDorr.Building.FacilityDefinitionSO>(soPath);
            if (facilitySo == null) return;

            SerializedObject so = new SerializedObject(facilitySo);
            SerializedProperty prefabProp = so.FindProperty("m_prefab");
            if (prefabProp != null)
            {
                prefabProp.objectReferenceValue = savedPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(facilitySo);
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
