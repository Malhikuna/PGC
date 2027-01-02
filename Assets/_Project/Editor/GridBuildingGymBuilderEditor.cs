using System.Collections.Generic;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Player;
using SpaceDorr.Power;
using SpaceDorr.Progression;
using SpaceDorr.Testing;
using SpaceDorr.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Builder 1-klik untuk membuat/membangun ulang scene testing Phase 2:
    /// Assets/_Project/Scenes/Gyms/Gym_GridBuildingExpansion.unity
    /// Berisi Core Hub (terbuka) + 2 Expansion Zone terkunci + Excavation Machine portabel +
    /// GridBuildingManager (FPS Build Mode, Conversion, Demolition). TIDAK ditambahkan ke EditorBuildSettings.
    /// </summary>
    public static class GridBuildingGymBuilderEditor
    {
        private const string k_GymsFolder = "Assets/_Project/Scenes/Gyms";
        private const string k_ScenePath = "Assets/_Project/Scenes/Gyms/Gym_GridBuildingExpansion.unity";
        private const string k_GymMatFolder = "Assets/_Project/Art/Environment/Materials/Gym";

        private const string k_JammoPrefabPath = "Assets/ThirdParty/Jammo-Character/Prefabs/Jammo_Player.prefab";
        private const string k_WeaponPrefabPath = "Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab";

        private const string k_EconSoPath = "Assets/_Project/Data/Economy/Default_EconomyConfig.asset";
        private const string k_CoreGenSoPath = "Assets/_Project/Data/Facilities/Facility_PowerGenerator.asset";
        private const string k_CoreStorageSoPath = "Assets/_Project/Data/Facilities/Facility_CentralStorage.asset";
        private const string k_CoreTermSoPath = "Assets/_Project/Data/Facilities/Facility_ManagementTerminal.asset";
        private const string k_StdDrillSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Standard.asset";
        private const string k_LargeDrillSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Large.asset";
        private const string k_TurretSoPath = "Assets/_Project/Data/Facilities/Facility_DefenseTurret_Basic.asset";

        private const string k_Zone00Path = "Assets/_Project/Data/Zones/Zone_00_CoreHub.asset";
        private const string k_Zone01Path = "Assets/_Project/Data/Zones/Zone_01_SurfaceSmall.asset";
        private const string k_Zone02Path = "Assets/_Project/Data/Zones/Zone_02_UndergroundMed.asset";

        private const string k_UpgStorageSoPath = "Assets/_Project/Data/Upgrades/Upgrade_CentralStorageCapacity.asset";
        private const string k_UpgGenSoPath = "Assets/_Project/Data/Upgrades/Upgrade_PowerGeneratorCapacity.asset";
        private const string k_UpgIndSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningIndividualEfficiency.asset";
        private const string k_UpgGlobalRateSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningGlobalRate.asset";
        private const string k_UpgGlobalPwrSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningGlobalPowerOpt.asset";

        private const string k_StoragePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_CentralStorage.prefab";
        private const string k_GeneratorPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_PowerGenerator.prefab";
        private const string k_DrillStdPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Standard.prefab";
        private const string k_DrillLargePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Large.prefab";
        private const string k_TermPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_ManagementTerminal.prefab";

        private const float k_CellSize = 2.5f;

        [MenuItem("Tools/Space Dorr/Scenes/Create or Rebuild Grid Building Expansion Gym", false, 204)]
        public static void BuildGridBuildingGym()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GridBuildingGymBuilder] Selesai: {k_ScenePath} (excluded dari Build Settings).");
        }

        public static void BuildGridBuildingGymBatch()
        {
            BuildInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GridBuildingGymBuilder] Batch build selesai: {k_ScenePath}");
        }

        private static void BuildInternal()
        {
            if (AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(k_EconSoPath) == null
                || AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone00Path) == null
                || AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone01Path) == null
                || AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone02Path) == null)
            {
                Phase0DataGeneratorEditor.GeneratePhase0AssetsBatch();
            }

            PrefabSetupEditor.EnsureCoreFacilitiesPrefabsIfNeeded();
            EditorAssetUtility.EnsureFolderExists(k_GymsFolder);

            EconomyConfigSO econSo = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(k_EconSoPath);
            FacilityDefinitionSO genSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_CoreGenSoPath);
            FacilityDefinitionSO storageSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_CoreStorageSoPath);
            FacilityDefinitionSO termSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_CoreTermSoPath);
            FacilityDefinitionSO stdDrillSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_StdDrillSoPath);
            FacilityDefinitionSO largeDrillSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_LargeDrillSoPath);
            FacilityDefinitionSO turretSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_TurretSoPath);

            ExpansionZoneConfigSO zone00So = AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone00Path);
            ExpansionZoneConfigSO zone01So = AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone01Path);
            ExpansionZoneConfigSO zone02So = AssetDatabase.LoadAssetAtPath<ExpansionZoneConfigSO>(k_Zone02Path);

            UpgradeTrackSO upgStorageSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgStorageSoPath);
            UpgradeTrackSO upgGenSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGenSoPath);
            UpgradeTrackSO upgIndSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgIndSoPath);
            UpgradeTrackSO upgGlobalRateSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalRateSoPath);
            UpgradeTrackSO upgGlobalPwrSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalPwrSoPath);

            GameObject drillStdPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_DrillStdPrefabPath);
            GameObject drillLargePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_DrillLargePrefabPath);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");
            Material floorMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymPhase2_Floor", new Color(0.18f, 0.22f, 0.28f), 0.05f, 0.25f, Color.black, 0f);
            Material zoneFloorMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymPhase2_ZoneFloor", new Color(0.24f, 0.29f, 0.35f), 0.08f, 0.28f, Color.black, 0f);
            Material barrierMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymPhase2_Barrier", new Color(0.72f, 0.44f, 0.14f), 0.20f, 0.30f, Color.black, 0f);
            Material excavatorMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymPhase2_Excavator", new Color(0.95f, 0.72f, 0.16f), 0.45f, 0.45f, Color.black, 0f);
            Material accentMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymPhase2_Accent", new Color(0.22f, 0.90f, 0.76f), 0.1f, 0.6f, new Color(0.22f, 0.90f, 0.76f), 1.8f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.31f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.20f);

            Transform managersRoot = new GameObject("--- MANAGERS ---").transform;
            Transform lightingRoot = new GameObject("--- LIGHTING ---").transform;
            Transform playerRoot = new GameObject("--- PLAYER ---").transform;
            Transform zonesRoot = new GameObject("--- ZONES ---").transform;
            Transform facilitiesRoot = new GameObject("--- FACILITIES ---").transform;

            // 1. Lighting
            CreateDirectionalLight("KeyLight", lightingRoot, Quaternion.Euler(46f, -34f, 0f), new Color(1f, 0.98f, 0.94f), 1.35f, LightShadows.Soft);
            CreateDirectionalLight("FillLight", lightingRoot, Quaternion.Euler(26f, 145f, 0f), new Color(0.60f, 0.75f, 0.96f), 0.45f, LightShadows.None);

            // Outer platform floor
            CreateBlock("BasePlatform", zonesRoot, new Vector3(8f, -0.55f, 12f), new Vector3(72f, 1f, 72f), floorMat);

            // 2. Zones
            BuildZoneGrid zone00 = CreateZone(zonesRoot, "Zone_00_CoreHub", zone00So, new Vector3(0f, 0f, 0f), zoneFloorMat, barrierMat);
            BuildZoneGrid zone01 = CreateZone(zonesRoot, "Zone_01_SurfaceSmall", zone01So, new Vector3(19f, 0f, 0f), zoneFloorMat, barrierMat);
            BuildZoneGrid zone02 = CreateZone(zonesRoot, "Zone_02_UndergroundMed", zone02So, new Vector3(0f, 0f, 21.5f), zoneFloorMat, barrierMat);

            // 3. Portable Excavation Machine greybox visual
            GameObject excVisual = CreateExcavatorVisual(managersRoot, excavatorMat, accentMat, out Transform excSpinner);

            // 4. Managers
            GameObject econObj = new GameObject("EconomyManager");
            econObj.transform.SetParent(managersRoot, false);
            EconomyManager econMgr = econObj.AddComponent<EconomyManager>();
            econMgr.EditorConfigure(econSo);
            EditorUtility.SetDirty(econMgr);

            GameObject storageObj = new GameObject("CentralStorage");
            storageObj.transform.SetParent(managersRoot, false);
            CentralStorage storageMgr = storageObj.AddComponent<CentralStorage>();
            storageMgr.EditorConfigure(econSo, upgStorageSo);
            EditorUtility.SetDirty(storageMgr);

            GameObject powerObj = new GameObject("PowerGridManager");
            powerObj.transform.SetParent(managersRoot, false);
            PowerGridManager powerMgr = powerObj.AddComponent<PowerGridManager>();
            powerMgr.EditorConfigure(upgGenSo);
            EditorUtility.SetDirty(powerMgr);

            GameObject miningObj = new GameObject("MiningManager");
            miningObj.transform.SetParent(managersRoot, false);
            MiningManager miningMgr = miningObj.AddComponent<MiningManager>();
            miningMgr.EditorConfigure(upgGlobalRateSo, upgGlobalPwrSo);
            EditorUtility.SetDirty(miningMgr);

            GameObject excObj = new GameObject("ExcavationManager");
            excObj.transform.SetParent(managersRoot, false);
            ExcavationManager excMgr = excObj.AddComponent<ExcavationManager>();
            excMgr.EditorConfigure(new List<BuildZoneGrid> { zone00, zone01, zone02 }, excVisual, excSpinner);
            EditorUtility.SetDirty(excMgr);

            GameObject buildObj = new GameObject("GridBuildingManager");
            buildObj.transform.SetParent(managersRoot, false);
            GridBuildingManager buildMgr = buildObj.AddComponent<GridBuildingManager>();
            buildMgr.EditorConfigure(
                new FacilityDefinitionSO[] { stdDrillSo, largeDrillSo, turretSo },
                largeDrillSo,
                upgIndSo,
                drillStdPrefab,
                drillLargePrefab);
            EditorUtility.SetDirty(buildMgr);

            GameObject uiObj = new GameObject("ManagementConsoleUI");
            uiObj.transform.SetParent(managersRoot, false);
            ManagementConsoleUI consoleUi = uiObj.AddComponent<ManagementConsoleUI>();

            GameObject audioObj = new GameObject("AudioManager");
            audioObj.transform.SetParent(managersRoot, false);
            audioObj.AddComponent<AudioManager>();

            GameObject gymObj = new GameObject("GridBuildingGymController");
            gymObj.transform.SetParent(managersRoot, false);
            GridBuildingGymController gymCtrl = gymObj.AddComponent<GridBuildingGymController>();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(managersRoot, false);

            // 5. Player
            Vector3 playerSpawn = new Vector3(0f, 0.05f, -12.5f);
            GameObject jammoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_JammoPrefabPath);
            GameObject playerObj = jammoPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(jammoPrefab, scene)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerObj.name = "Jammo_Player";
            playerObj.transform.SetParent(playerRoot, true);
            playerObj.transform.SetPositionAndRotation(playerSpawn, Quaternion.identity);

            MovementInput moveInput = playerObj.GetComponent<MovementInput>();
            if (moveInput != null) moveInput.SetFirstPersonMode(true);

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(playerRoot, true);
            camObj.transform.SetPositionAndRotation(playerSpawn + new Vector3(0f, 1.6f, 0f), Quaternion.identity);

            ThirdPersonCamera tpCam = camObj.AddComponent<ThirdPersonCamera>();
            tpCam.target = playerObj.transform;
            tpCam.enableFirstPersonCharacter = true;
            GameObject weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_WeaponPrefabPath);
            if (weaponPrefab != null)
            {
                SerializedObject so = new SerializedObject(tpCam);
                SerializedProperty prop = so.FindProperty("m_fpsWeaponPrefab");
                if (prop != null) { prop.objectReferenceValue = weaponPrefab; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            // 6. Core Hub Facilities (non-demolishable) + 1 Standard Drill (demolishable & convertible)
            Transform genTr = PlaceCoreFacility(facilitiesRoot, k_GeneratorPrefabPath, "PowerGenerator_Core", "POWER GENERATOR", zone00, new Vector2Int(0, 2), genSo, 4.4f);
            PlaceCoreFacility(facilitiesRoot, k_StoragePrefabPath, "CentralStorage_Core", "CENTRAL STORAGE", zone00, new Vector2Int(5, 2), storageSo, 5.4f);
            Transform termTr = PlaceTerminalFacility(facilitiesRoot, zone00, new Vector2Int(2, 0), termSo);

            PlacePreBuiltDrill(facilitiesRoot, drillStdPrefab, "MiningDrill_Standard_01", "DRILL-01", "drill_01", 0, zone00, new Vector2Int(2, 4), stdDrillSo, upgIndSo);

            consoleUi.EditorConfigure(termTr);
            EditorUtility.SetDirty(consoleUi);
            gymCtrl.EditorConfigure(termTr, genTr, 1500);
            EditorUtility.SetDirty(gymCtrl);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, k_ScenePath);
        }

        private static BuildZoneGrid CreateZone(Transform parent, string name, ExpansionZoneConfigSO config, Vector3 pos, Material floorMat, Material barrierMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            Vector2Int dims = config != null ? config.GridDimensions : new Vector2Int(6, 6);
            float w = dims.x * k_CellSize;
            float d = dims.y * k_CellSize;

            GameObject floor = CreateBlock("ZoneFloor", root.transform, pos + new Vector3(0f, -0.05f, 0f), new Vector3(w, 0.1f, d), floorMat);
            Renderer floorRen = floor.GetComponent<Renderer>();

            // Locked greybox hazard barrier
            GameObject barrierRoot = new GameObject("LockedBarrier");
            barrierRoot.transform.SetParent(root.transform, false);
            CreateBlock("Wall_N", barrierRoot.transform, pos + new Vector3(0f, 1.0f, d * 0.48f), new Vector3(w * 0.96f, 2.0f, 0.35f), barrierMat);
            CreateBlock("Wall_S", barrierRoot.transform, pos + new Vector3(0f, 1.0f, -d * 0.48f), new Vector3(w * 0.96f, 2.0f, 0.35f), barrierMat);
            CreateBlock("Wall_W", barrierRoot.transform, pos + new Vector3(-w * 0.48f, 1.0f, 0f), new Vector3(0.35f, 2.0f, d * 0.96f), barrierMat);
            CreateBlock("Wall_E", barrierRoot.transform, pos + new Vector3(w * 0.48f, 1.0f, 0f), new Vector3(0.35f, 2.0f, d * 0.96f), barrierMat);

            GameObject anchorObj = new GameObject("ExcavationAnchor");
            anchorObj.transform.SetParent(root.transform, false);
            anchorObj.transform.localPosition = Vector3.zero;

            TextMeshPro lbl = CreateWorldLabel(root.transform, "ZoneLabel", config != null ? config.DisplayName : name, pos + new Vector3(0f, 4.8f, 0f), 6.2f);

            BuildZoneGrid grid = root.AddComponent<BuildZoneGrid>();
            grid.EditorConfigure(config, k_CellSize, barrierRoot, anchorObj.transform, floorRen, lbl);
            EditorUtility.SetDirty(grid);
            return grid;
        }

        private static GameObject CreateExcavatorVisual(Transform parent, Material bodyMat, Material accentMat, out Transform spinner)
        {
            GameObject root = new GameObject("ExcavationMachine_Visual");
            root.transform.SetParent(parent, false);
            CreateBlock("Base", root.transform, new Vector3(0f, 1.1f, 0f), new Vector3(3.2f, 2.2f, 3.2f), bodyMat);

            GameObject rig = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rig.name = "ExcavatorSpinner";
            rig.transform.SetParent(root.transform, false);
            rig.transform.localPosition = new Vector3(0f, 2.8f, 0f);
            rig.transform.localScale = new Vector3(1.2f, 0.7f, 1.2f);
            Renderer r = rig.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = bodyMat;
            Collider c = rig.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);

            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "BeaconArm";
            arm.transform.SetParent(rig.transform, false);
            arm.transform.localPosition = Vector3.zero;
            arm.transform.localScale = new Vector3(2.4f, 0.3f, 0.35f);
            Renderer ar = arm.GetComponent<Renderer>();
            if (ar != null) ar.sharedMaterial = accentMat;
            Collider ac = arm.GetComponent<Collider>();
            if (ac != null) Object.DestroyImmediate(ac);

            spinner = rig.transform;
            root.SetActive(false);
            return root;
        }

        private static Transform PlaceCoreFacility(Transform parent, string prefabPath, string name, string label, BuildZoneGrid zone, Vector2Int cell, FacilityDefinitionSO def, float labelHeight)
        {
            Vector2Int size = def != null ? def.FootprintSize : Vector2Int.one;
            Vector3 worldPos = zone.CellToWorldCenter(cell, size);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject instance = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            instance.name = name;
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(worldPos, Quaternion.identity);

            PlacedFacility pf = instance.GetComponent<PlacedFacility>();
            if (pf == null) pf = instance.AddComponent<PlacedFacility>();
            pf.EditorConfigure(def, name.ToLowerInvariant(), label, zone, cell, size, 0, 0);
            EditorUtility.SetDirty(pf);

            CreateWorldLabel(instance.transform, "Label", label, worldPos + new Vector3(0f, labelHeight, 0f), 5.6f);
            return instance.transform;
        }

        private static Transform PlaceTerminalFacility(Transform parent, BuildZoneGrid zone, Vector2Int cell, FacilityDefinitionSO def)
        {
            Vector2Int size = def != null ? def.FootprintSize : Vector2Int.one;
            Vector3 worldPos = zone.CellToWorldCenter(cell, size);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_TermPrefabPath);
            GameObject instance = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            instance.name = "Physical_ManagementTerminal";
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, 180f, 0f));

            PlacedFacility pf = instance.GetComponent<PlacedFacility>();
            if (pf == null) pf = instance.AddComponent<PlacedFacility>();
            pf.EditorConfigure(def, "management_terminal", "TERMINAL", zone, cell, size, 0, 0);
            EditorUtility.SetDirty(pf);

            return instance.transform;
        }

        private static void PlacePreBuiltDrill(Transform parent, GameObject prefab, string objName, string label, string instanceId, int regOrder, BuildZoneGrid zone, Vector2Int cell, FacilityDefinitionSO def, UpgradeTrackSO indTrack)
        {
            Vector2Int size = def != null ? def.FootprintSize : Vector2Int.one;
            Vector3 worldPos = zone.CellToWorldCenter(cell, size);
            GameObject instance = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            instance.name = objName;
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(worldPos, Quaternion.identity);

            Transform rotor = FindChildRecursive(instance.transform, "Drill_AugerRotor");
            Transform beacon = FindChildRecursive(instance.transform, "Drill_StatusBeacon");
            Renderer lamp = beacon != null ? beacon.GetComponent<Renderer>() : null;

            MiningFacility mf = instance.GetComponent<MiningFacility>();
            if (mf == null) mf = instance.AddComponent<MiningFacility>();
            mf.EditorConfigure(def, indTrack, instanceId, label, regOrder, PowerPriority.Normal, rotor, lamp);
            EditorUtility.SetDirty(mf);

            PlacedFacility pf = instance.GetComponent<PlacedFacility>();
            if (pf == null) pf = instance.AddComponent<PlacedFacility>();
            pf.EditorConfigure(def, instanceId, label, zone, cell, size, 0, def != null ? def.BuildCostCredits : 150);
            EditorUtility.SetDirty(pf);

            CreateWorldLabel(instance.transform, "Label", label, worldPos + new Vector3(0f, 4.35f, 0f), 5.2f);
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

        private static GameObject CreateBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, true);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return obj;
        }

        private static TextMeshPro CreateWorldLabel(Transform parent, string name, string text, Vector3 pos, float fontSize)
        {
            GameObject obj = new GameObject(name, typeof(TextMeshPro));
            obj.transform.SetParent(parent, true);
            obj.transform.position = pos;
            TextMeshPro tmp = obj.GetComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.90f, 0.96f, 1.0f);
            obj.AddComponent<WorldLabelBillboard>();
            return tmp;
        }

        private static void CreateDirectionalLight(string name, Transform parent, Quaternion rot, Color color, float intensity, LightShadows shadows)
        {
            GameObject obj = new GameObject(name, typeof(Light));
            obj.transform.SetParent(parent, false);
            obj.transform.rotation = rot;
            Light l = obj.GetComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = shadows;
        }
    }
}
