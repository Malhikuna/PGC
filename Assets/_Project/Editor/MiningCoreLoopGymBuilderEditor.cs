using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Mining;
using SpaceDorr.Player;
using SpaceDorr.Power;
using SpaceDorr.Progression;
using SpaceDorr.Testing;
using SpaceDorr.UI;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Builder 1-klik untuk membuat/membangun ulang scene testing Phase 1:
    /// Assets/_Project/Scenes/Gyms/Gym_MiningCoreLoop.unity
    /// Otomatis memastikan 21 aset SO Phase 0 sudah dibuat. TIDAK ditambahkan ke EditorBuildSettings.
    /// </summary>
    public static class MiningCoreLoopGymBuilderEditor
    {
        private const string k_GymsFolder = "Assets/_Project/Scenes/Gyms";
        private const string k_ScenePath = "Assets/_Project/Scenes/Gyms/Gym_MiningCoreLoop.unity";
        private const string k_GymMatFolder = "Assets/_Project/Art/Environment/Materials/Gym";

        private const string k_JammoPrefabPath = "Assets/ThirdParty/Jammo-Character/Prefabs/Jammo_Player.prefab";
        private const string k_WeaponPrefabPath = "Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab";

        private const string k_EconSoPath = "Assets/_Project/Data/Economy/Default_EconomyConfig.asset";
        private const string k_StdDrillSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Standard.asset";
        private const string k_LargeDrillSoPath = "Assets/_Project/Data/Facilities/Facility_MiningDrill_Large.asset";
        private const string k_StoragePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_CentralStorage.prefab";
        private const string k_GeneratorPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_PowerGenerator.prefab";
        private const string k_DrillStdPrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Standard.prefab";
        private const string k_DrillLargePrefabPath = "Assets/_Project/Prefabs/Facilities/Facility_MiningDrill_Large.prefab";
        private const string k_UpgStorageSoPath = "Assets/_Project/Data/Upgrades/Upgrade_CentralStorageCapacity.asset";
        private const string k_UpgGenSoPath = "Assets/_Project/Data/Upgrades/Upgrade_PowerGeneratorCapacity.asset";
        private const string k_UpgIndSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningIndividualEfficiency.asset";
        private const string k_UpgGlobalRateSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningGlobalRate.asset";
        private const string k_UpgGlobalPwrSoPath = "Assets/_Project/Data/Upgrades/Upgrade_MiningGlobalPowerOpt.asset";

        [MenuItem("Tools/Space Dorr/Scenes/Create or Rebuild Mining Core Loop Gym", false, 203)]
        public static void BuildMiningCoreLoopGym()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MiningCoreLoopGymBuilder] Selesai: {k_ScenePath} (excluded dari Build Settings).");
        }

        /// <summary>Entry-point non-interaktif untuk pemanggilan Unity -batchmode.</summary>
        public static void BuildMiningCoreLoopGymBatch()
        {
            BuildInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MiningCoreLoopGymBuilder] Batch build selesai: {k_ScenePath}");
        }

        private static void BuildInternal()
        {
            // Pastikan 21 aset SO baseline Phase 0 sudah tersedia lengkap
            if (AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(k_EconSoPath) == null
                || AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_StdDrillSoPath) == null
                || AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_LargeDrillSoPath) == null
                || AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgStorageSoPath) == null
                || AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGenSoPath) == null
                || AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgIndSoPath) == null
                || AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalRateSoPath) == null
                || AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalPwrSoPath) == null)
            {
                Phase0DataGeneratorEditor.GeneratePhase0AssetsBatch();
            }

            // Pastikan URP Prefab fasilitas sudah tersedia
            PrefabSetupEditor.EnsureCoreFacilitiesPrefabsIfNeeded();

            EditorAssetUtility.EnsureFolderExists(k_GymsFolder);

            EconomyConfigSO econSo = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(k_EconSoPath);
            FacilityDefinitionSO stdDrillSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_StdDrillSoPath);
            FacilityDefinitionSO largeDrillSo = AssetDatabase.LoadAssetAtPath<FacilityDefinitionSO>(k_LargeDrillSoPath);
            UpgradeTrackSO upgStorageSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgStorageSoPath);
            UpgradeTrackSO upgGenSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGenSoPath);
            UpgradeTrackSO upgIndSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgIndSoPath);
            UpgradeTrackSO upgGlobalRateSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalRateSoPath);
            UpgradeTrackSO upgGlobalPwrSo = AssetDatabase.LoadAssetAtPath<UpgradeTrackSO>(k_UpgGlobalPwrSoPath);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{k_GymMatFolder}/GymFloor_DarkGrid.mat")
                ?? EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymFloor_Fallback", new Color(0.20f, 0.24f, 0.29f), 0.05f, 0.25f, Color.black, 0f);
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>($"{k_GymMatFolder}/GymWall_LightGrid.mat")
                ?? EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymWall_Fallback", new Color(0.45f, 0.50f, 0.56f), 0.05f, 0.2f, Color.black, 0f);
            Material genMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymGen_Body", new Color(0.28f, 0.36f, 0.42f), 0.4f, 0.45f, Color.black, 0f);
            Material storageMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymStorage_Body", new Color(0.24f, 0.32f, 0.46f), 0.35f, 0.42f, Color.black, 0f);
            Material drillMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymDrill_Body", new Color(0.84f, 0.60f, 0.20f), 0.45f, 0.48f, Color.black, 0f);
            Material lampMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymStatus_Lamp", new Color(0.25f, 0.94f, 0.78f), 0f, 0.6f, new Color(0.25f, 0.94f, 0.78f), 2.0f);
            Material termMat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymTerminal_Body", new Color(0.14f, 0.18f, 0.25f), 0.3f, 0.55f, Color.black, 0f);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.31f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.20f);

            Transform managersRoot = new GameObject("--- MANAGERS ---").transform;
            Transform lightingRoot = new GameObject("--- LIGHTING ---").transform;
            Transform playerRoot = new GameObject("--- PLAYER ---").transform;
            Transform arenaRoot = new GameObject("--- CORE_HUB_ARENA ---").transform;
            Transform facilitiesRoot = new GameObject("--- FACILITIES ---").transform;

            // 1. Lighting
            CreateDirectionalLight("KeyLight", lightingRoot, Quaternion.Euler(46f, -34f, 0f), new Color(1f, 0.98f, 0.94f), 1.35f, LightShadows.Soft);
            CreateDirectionalLight("FillLight", lightingRoot, Quaternion.Euler(26f, 145f, 0f), new Color(0.60f, 0.75f, 0.96f), 0.45f, LightShadows.None);

            // 2. Managers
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

            GameObject uiObj = new GameObject("ManagementConsoleUI");
            uiObj.transform.SetParent(managersRoot, false);
            ManagementConsoleUI consoleUi = uiObj.AddComponent<ManagementConsoleUI>();

            GameObject audioObj = new GameObject("AudioManager");
            audioObj.transform.SetParent(managersRoot, false);
            audioObj.AddComponent<AudioManager>();

            GameObject gymObj = new GameObject("MiningCoreLoopGymController");
            gymObj.transform.SetParent(managersRoot, false);
            MiningCoreLoopGymController gymCtrl = gymObj.AddComponent<MiningCoreLoopGymController>();

            GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esObj.transform.SetParent(managersRoot, false);

            // 3. Player (FPS Jammo_Player)
            Vector3 playerSpawn = new Vector3(0f, 0.05f, -10f);
            GameObject jammoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_JammoPrefabPath);
            GameObject playerObj;
            if (jammoPrefab != null)
            {
                playerObj = (GameObject)PrefabUtility.InstantiatePrefab(jammoPrefab, scene);
                playerObj.name = "Jammo_Player";
            }
            else
            {
                playerObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                playerObj.name = "Jammo_Player";
            }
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
            if (weaponPrefab != null) SetSerializedObjectRef(tpCam, "m_fpsWeaponPrefab", weaponPrefab);

            // 4. Core Hub Arena (40m x 40m greybox)
            CreateBlock("Arena_Floor", arenaRoot, new Vector3(0f, -0.5f, 4f), new Vector3(40f, 1f, 40f), floorMat);
            CreateBlock("Wall_North", arenaRoot, new Vector3(0f, 2.5f, 24f), new Vector3(40f, 5f, 1f), wallMat);
            CreateBlock("Wall_South", arenaRoot, new Vector3(0f, 2.5f, -16f), new Vector3(40f, 5f, 1f), wallMat);
            CreateBlock("Wall_West", arenaRoot, new Vector3(-20f, 2.5f, 4f), new Vector3(1f, 5f, 40f), wallMat);
            CreateBlock("Wall_East", arenaRoot, new Vector3(20f, 2.5f, 4f), new Vector3(1f, 5f, 40f), wallMat);
            CreateWorldLabel(arenaRoot, "ZoneLabel", "ZONE 00 - CORE HUB (PHASE 1 GYM)", new Vector3(0f, 3.8f, 22.8f), 11f, billboard: false);

            // 5. Facilities
            Renderer genLamp = CreateCoreFacilityInstance(
                facilitiesRoot,
                k_GeneratorPrefabPath,
                "PowerGenerator_Core",
                "Generator_StatusBeacon",
                "POWER GENERATOR",
                new Vector3(-8f, 0f, 4f),
                new Vector3(3.6f, 3.2f, 3.6f),
                4.45f,
                genMat,
                lampMat);

            Renderer storageLamp = CreateCoreFacilityInstance(
                facilitiesRoot,
                k_StoragePrefabPath,
                "CentralStorage_Core",
                "Storage_StatusBeacon",
                "CENTRAL STORAGE",
                new Vector3(8f, 0f, 4f),
                new Vector3(4.0f, 3.6f, 4.0f),
                5.45f,
                storageMat,
                lampMat);

            CreateMiningDrillInstance(facilitiesRoot, k_DrillStdPrefabPath, "MiningDrill_Standard_01", "DRILL-01", "drill_01", 0, new Vector3(-5f, 0f, 12f), "Drill_AugerRotor", "Drill_StatusBeacon", 4.35f, stdDrillSo, upgIndSo, drillMat, lampMat);
            CreateMiningDrillInstance(facilitiesRoot, k_DrillStdPrefabPath, "MiningDrill_Standard_02", "DRILL-02", "drill_02", 1, new Vector3(5f, 0f, 12f), "Drill_AugerRotor", "Drill_StatusBeacon", 4.35f, stdDrillSo, upgIndSo, drillMat, lampMat);
            CreateMiningDrillInstance(facilitiesRoot, k_DrillLargePrefabPath, "MiningDrill_Large_01", "DRILL-03", "drill_large_01", 2, new Vector3(0f, 0f, 17f), "DrillLarge_AugerRotor", "DrillLarge_StatusBeacon", 5.85f, largeDrillSo, upgIndSo, drillMat, lampMat);

            Transform terminalTr = CreateManagementTerminal(facilitiesRoot, new Vector3(0f, 0f, -2f), termMat, lampMat, out TextMeshPro terminalLabelTmp);

            consoleUi.EditorConfigure(terminalTr);
            EditorUtility.SetDirty(consoleUi);
            gymCtrl.EditorConfigure(terminalTr, genLamp, storageLamp, terminalLabelTmp);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, k_ScenePath);
        }

        private static Renderer CreateCoreFacilityInstance(
            Transform parent,
            string prefabPath,
            string objName,
            string beaconChildName,
            string label,
            Vector3 groundPos,
            Vector3 fallbackScale,
            float labelHeight,
            Material fallbackBodyMat,
            Material fallbackLampMat)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                if (instance != null)
                {
                    instance.name = objName;
                    instance.transform.SetParent(parent, true);
                    instance.transform.SetPositionAndRotation(groundPos, Quaternion.identity);

                    Transform beaconTr = FindChildRecursive(instance.transform, beaconChildName);
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    CreateWorldLabel(instance.transform, "Label", label, groundPos + new Vector3(0f, labelHeight, 0f), 6.0f);
                    return beaconRen;
                }
            }

            return CreateCoreBoxFacility(parent, objName, label, groundPos, fallbackScale, fallbackBodyMat, fallbackLampMat);
        }

        private static void CreateMiningDrillInstance(
            Transform parent,
            string prefabPath,
            string objName,
            string label,
            string instanceId,
            int regOrder,
            Vector3 groundPos,
            string rotorChildName,
            string beaconChildName,
            float labelHeight,
            FacilityDefinitionSO defSo,
            UpgradeTrackSO indTrackSo,
            Material fallbackBodyMat,
            Material fallbackLampMat)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                if (instance != null)
                {
                    instance.name = objName;
                    instance.transform.SetParent(parent, true);
                    instance.transform.SetPositionAndRotation(groundPos, Quaternion.identity);

                    Transform rotorTr = FindChildRecursive(instance.transform, rotorChildName);
                    Transform beaconTr = FindChildRecursive(instance.transform, beaconChildName);
                    Renderer beaconRen = beaconTr != null ? beaconTr.GetComponent<Renderer>() : null;

                    MiningFacility facility = instance.GetComponent<MiningFacility>();
                    if (facility == null) facility = instance.AddComponent<MiningFacility>();
                    facility.EditorConfigure(defSo, indTrackSo, instanceId, label, regOrder, PowerPriority.Normal, rotorTr, beaconRen);

                    CreateWorldLabel(instance.transform, "Label", label, groundPos + new Vector3(0f, labelHeight, 0f), 5.6f);
                    return;
                }
            }

            CreateMiningDrill(parent, objName, label, instanceId, regOrder, groundPos, defSo, indTrackSo, fallbackBodyMat, fallbackLampMat);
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

        private static Renderer CreateCoreBoxFacility(Transform parent, string name, string label, Vector3 groundPos, Vector3 scale, Material bodyMat, Material lampMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.position = groundPos;

            CreateBlock("Body", root.transform, groundPos + new Vector3(0f, scale.y * 0.5f, 0f), scale, bodyMat);

            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "StatusLamp";
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, scale.y + 0.55f, 0f);
            lamp.transform.localScale = Vector3.one * 0.55f;
            Renderer lampRen = lamp.GetComponent<Renderer>();
            if (lampRen != null) lampRen.sharedMaterial = lampMat;
            Collider lampCol = lamp.GetComponent<Collider>();
            if (lampCol != null) Object.DestroyImmediate(lampCol);

            CreateWorldLabel(root.transform, "Label", label, groundPos + new Vector3(0f, scale.y + 1.65f, 0f), 6.5f);
            return lampRen;
        }

        private static void CreateMiningDrill(
            Transform parent,
            string objName,
            string label,
            string instanceId,
            int regOrder,
            Vector3 groundPos,
            FacilityDefinitionSO defSo,
            UpgradeTrackSO indTrackSo,
            Material bodyMat,
            Material lampMat)
        {
            GameObject root = new GameObject(objName);
            root.transform.SetParent(parent, true);
            root.transform.position = groundPos;

            CreateBlock("Pedestal", root.transform, groundPos + new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 1.8f, 1.8f), bodyMat);

            GameObject rotor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rotor.name = "DrillRotor";
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            rotor.transform.localScale = new Vector3(0.9f, 0.6f, 0.9f);
            Renderer rotorRen = rotor.GetComponent<Renderer>();
            if (rotorRen != null) rotorRen.sharedMaterial = bodyMat;

            GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fin.name = "RotorFin";
            fin.transform.SetParent(rotor.transform, false);
            fin.transform.localPosition = Vector3.zero;
            fin.transform.localScale = new Vector3(1.9f, 0.25f, 0.28f);
            Renderer finRen = fin.GetComponent<Renderer>();
            if (finRen != null) finRen.sharedMaterial = lampMat;
            Collider finCol = fin.GetComponent<Collider>();
            if (finCol != null) Object.DestroyImmediate(finCol);

            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "StatusLamp";
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 3.25f, 0f);
            lamp.transform.localScale = Vector3.one * 0.42f;
            Renderer lampRen = lamp.GetComponent<Renderer>();
            if (lampRen != null) lampRen.sharedMaterial = lampMat;
            Collider lampCol = lamp.GetComponent<Collider>();
            if (lampCol != null) Object.DestroyImmediate(lampCol);

            CreateWorldLabel(root.transform, "Label", label, groundPos + new Vector3(0f, 4.15f, 0f), 6.0f);

            MiningFacility facility = root.AddComponent<MiningFacility>();
            facility.EditorConfigure(defSo, indTrackSo, instanceId, label, regOrder, PowerPriority.Normal, rotor.transform, lampRen);
        }

        private static Transform CreateManagementTerminal(Transform parent, Vector3 groundPos, Material bodyMat, Material screenMat, out TextMeshPro terminalLabelTmp)
        {
            PrefabSetupEditor.EnsureManagementTerminalPrefabIfNeeded();
            GameObject termPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Facilities/Facility_ManagementTerminal.prefab");
            if (termPrefab == null)
            {
                termPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Facilities/ManagementTerminal.fbx");
            }

            GameObject root;
            if (termPrefab != null)
            {
                root = (GameObject)PrefabUtility.InstantiatePrefab(termPrefab);
                root.name = "Physical_ManagementTerminal";
                root.transform.SetParent(parent, true);
                // Model FBX menghadap +Z lokal, jadi diputar 180 derajat agar layar menghadap pemain di -Z
                root.transform.SetPositionAndRotation(groundPos, Quaternion.Euler(0f, 180f, 0f));
                terminalLabelTmp = CreateWorldLabel(parent, "TerminalLabel", "[E] TERMINAL", groundPos + new Vector3(0f, 2.45f, 0f), 5.0f);
                return root.transform;
            }

            root = new GameObject("Physical_ManagementTerminal");
            root.transform.SetParent(parent, true);
            root.transform.position = groundPos;

            CreateBlock("Base", root.transform, groundPos + new Vector3(0f, 0.7f, 0f), new Vector3(1.5f, 1.4f, 0.8f), bodyMat);
            GameObject screen = CreateBlock("Screen", root.transform, groundPos + new Vector3(0f, 1.65f, -0.22f), new Vector3(1.35f, 0.78f, 0.08f), screenMat);
            screen.transform.rotation = Quaternion.Euler(22f, 0f, 0f);

            terminalLabelTmp = CreateWorldLabel(parent, "TerminalLabel", "[E] TERMINAL", groundPos + new Vector3(0f, 2.75f, 0f), 5.2f);
            return root.transform;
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

        private static TextMeshPro CreateWorldLabel(Transform parent, string name, string text, Vector3 pos, float fontSize, bool billboard = true)
        {
            GameObject obj = new GameObject(name, typeof(TextMeshPro));
            obj.transform.SetParent(parent, true);
            obj.transform.position = pos;
            obj.transform.rotation = Quaternion.identity;
            TextMeshPro tmp = obj.GetComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.90f, 0.96f, 1.0f);
            if (billboard)
            {
                obj.AddComponent<WorldLabelBillboard>();
            }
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

        private static void SetSerializedObjectRef(Object target, string fieldName, Object value)
        {
            if (target == null || value == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
