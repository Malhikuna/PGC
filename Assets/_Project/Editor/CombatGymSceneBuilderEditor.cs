using System.IO;
using TMPro;
using Unity.Behavior;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SpaceDorr.Core;
using SpaceDorr.Player;
using SpaceDorr.Spaceship;
using SpaceDorr.Testing;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Builder Editor 1-klik untuk membuat atau membangun ulang kedua scene Combat Gym:
    /// - Assets/_Project/Scenes/Gyms/Gym_FPSCombat.unity
    /// - Assets/_Project/Scenes/Gyms/Gym_SpaceshipCombat.unity
    /// Keduanya sengaja TIDAK ditambahkan ke EditorBuildSettings / Build Profiles rilis.
    /// </summary>
    public static class CombatGymSceneBuilderEditor
    {
        private const string k_GymsFolder = "Assets/_Project/Scenes/Gyms";
        private const string k_FpsGymPath = "Assets/_Project/Scenes/Gyms/Gym_FPSCombat.unity";
        private const string k_ShipGymPath = "Assets/_Project/Scenes/Gyms/Gym_SpaceshipCombat.unity";
        private const string k_GymMatFolder = "Assets/_Project/Art/Environment/Materials/Gym";
        private const string k_GridTexPath = "Assets/_Project/Art/Environment/Materials/Gym/GymGrid_Base.png";

        private const string k_JammoPrefabPath = "Assets/ThirdParty/Jammo-Character/Prefabs/Jammo_Player.prefab";
        private const string k_WeaponPrefabPath = "Assets/_Project/Art/Models/Weapons/AlienPlasmaCarbine.prefab";
        private const string k_AsteroidPrefabPath = "Assets/ThirdParty/OlegWER/High-Poly_Asteroid/Prefabs/fbx.prefab";
        private const string k_PlayerShipPrefabPath = "Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow21.prefab";
        private const string k_PlayerShipFallbackPath = "Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow21.prefab";
        private const string k_AllyShipPrefabPath = "Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow29.prefab";
        private const string k_AllyShipFallbackPath = "Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow29.prefab";
        private const string k_EnemyShipPrefabPath = "Assets/ThirdParty/StarSparrow/Prefabs/ModularExamples/StarSparrow17.prefab";
        private const string k_EnemyShipFallbackPath = "Assets/ThirdParty/StarSparrow/Prefabs/Examples/StarSparrow17.prefab";
        private const string k_EnemyBtPath = "Assets/_Project/AI/EnemySpaceship_BT.asset";
        private const string k_AllyBtPath = "Assets/_Project/AI/AllySpaceship_BT.asset";
        private const string k_SkyboxMainPath = "Assets/_Project/Art/Environment/Materials/CosmicNebula_Panoramic_Skybox.mat";
        private const string k_SkyboxFallbackPath = "Assets/_Project/Art/Environment/Materials/CosmicNebula_Procedural_Skybox.mat";

        private struct GymMaterials
        {
            public Material floorGrid;
            public Material wallGrid;
            public Material coverAccent;
            public Material laneMarker;
            public Material dummyStatic;
            public Material dummyStrafing;
            public Material dummyArmored;
            public Material barrelExplosive;
            public Material crateWood;
            public Material beaconGlow;
        }

        [MenuItem("Tools/Space Dorr/Scenes/Create or Rebuild Both Combat Gyms", false, 200)]
        public static void BuildAllCombatGyms()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildFpsCombatGymInternal();
            BuildSpaceshipCombatGymInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CombatGymBuilder] Kedua scene Combat Gym berhasil dibuat/diperbarui (di-exclude dari Build Settings).");
        }

        [MenuItem("Tools/Space Dorr/Scenes/Create or Rebuild FPS Combat Gym", false, 201)]
        public static void BuildFpsCombatGym()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildFpsCombatGymInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Space Dorr/Scenes/Create or Rebuild Spaceship Combat Gym", false, 202)]
        public static void BuildSpaceshipCombatGym()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildSpaceshipCombatGymInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Entry-point non-interaktif untuk pemanggilan Unity -batchmode.</summary>
        public static void BuildAllCombatGymsBatch()
        {
            BuildFpsCombatGymInternal();
            BuildSpaceshipCombatGymInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CombatGymBuilder] Batch build selesai: Gym_FPSCombat.unity & Gym_SpaceshipCombat.unity.");
        }

        private static void BuildFpsCombatGymInternal()
        {
            EditorAssetUtility.EnsureFolderExists(k_GymsFolder);
            GymMaterials mats = EnsureGymMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.31f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.20f);

            Transform managersRoot = CreateHeader("--- MANAGERS ---");
            Transform lightingRoot = CreateHeader("--- LIGHTING ---");
            Transform playerRoot = CreateHeader("--- PLAYER ---");
            Transform metricsRoot = CreateHeader("--- ARENA_METRICS ---");
            Transform lanesRoot = CreateHeader("--- SHOOTING_LANES ---");
            Transform coverRoot = CreateHeader("--- COVER_AND_PHYSICS ---");

            // 1. Managers
            GameObject gymCtrlObj = new GameObject("FpsCombatGymController");
            gymCtrlObj.transform.SetParent(managersRoot, false);
            gymCtrlObj.AddComponent<FpsCombatGymController>();

            GameObject audioObj = new GameObject("AudioManager");
            audioObj.transform.SetParent(managersRoot, false);
            audioObj.AddComponent<AudioManager>();

            CreateEventSystem(managersRoot);

            // 2. Lighting
            CreateDirectionalLight("KeyLight", lightingRoot, Quaternion.Euler(46f, -32f, 0f), new Color(1.0f, 0.98f, 0.94f), 1.4f, LightShadows.Soft);
            CreateDirectionalLight("FillLight", lightingRoot, Quaternion.Euler(24f, 150f, 0f), new Color(0.62f, 0.76f, 0.96f), 0.45f, LightShadows.None);

            // 3. Player & First-Person Camera
            Vector3 playerSpawn = new Vector3(0f, 0.05f, -12f);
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
            if (moveInput != null)
            {
                moveInput.SetFirstPersonMode(true);
            }

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(playerRoot, true);
            camObj.transform.SetPositionAndRotation(playerSpawn + new Vector3(0f, 1.6f, 0f), Quaternion.identity);

            ThirdPersonCamera tpCam = camObj.AddComponent<ThirdPersonCamera>();
            tpCam.target = playerObj.transform;
            tpCam.enableFirstPersonCharacter = true;

            GameObject weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_WeaponPrefabPath);
            SerializedObject camSo = new SerializedObject(tpCam);
            SerializedProperty showWeaponProp = camSo.FindProperty("m_showFpsWeaponViewmodel");
            if (showWeaponProp != null) showWeaponProp.boolValue = true;
            SerializedProperty weaponPrefabProp = camSo.FindProperty("m_fpsWeaponPrefab");
            if (weaponPrefabProp != null && weaponPrefab != null) weaponPrefabProp.objectReferenceValue = weaponPrefab;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Arena Metrics (70m x 90m floor + backstop + 10m/25m/50m markers)
            CreateBlock("Arena_Floor", metricsRoot, new Vector3(0f, -0.5f, 20f), new Vector3(70f, 1f, 90f), mats.floorGrid);
            CreateBlock("Wall_Backstop", metricsRoot, new Vector3(0f, 5f, 64f), new Vector3(70f, 10f, 1.5f), mats.wallGrid);
            CreateBlock("Wall_Rear", metricsRoot, new Vector3(0f, 3.5f, -24.5f), new Vector3(70f, 7f, 1f), mats.wallGrid);
            CreateBlock("Wall_Left", metricsRoot, new Vector3(-34.5f, 3.5f, 20f), new Vector3(1f, 7f, 90f), mats.wallGrid);
            CreateBlock("Wall_Right", metricsRoot, new Vector3(34.5f, 3.5f, 20f), new Vector3(1f, 7f, 90f), mats.wallGrid);

            CreateDistanceMarker(metricsRoot, "Marker_10m", "10m", -2f, mats.laneMarker);
            CreateDistanceMarker(metricsRoot, "Marker_25m", "25m", 13f, mats.laneMarker);
            CreateDistanceMarker(metricsRoot, "Marker_50m", "50m", 38f, mats.laneMarker);

            // 5. Shooting Lanes (9 Targets: 3 Static, 3 Strafing, 3 Armored)
            CreateDummyTarget(lanesRoot, "Dummy_Static_10m", new Vector3(-12f, 0f, -2f), CombatDummyTarget.DummyArchetype.Static, mats.dummyStatic, 0f, 0f);
            CreateDummyTarget(lanesRoot, "Dummy_Static_25m", new Vector3(-12f, 0f, 13f), CombatDummyTarget.DummyArchetype.Static, mats.dummyStatic, 0f, 0f);
            CreateDummyTarget(lanesRoot, "Dummy_Static_50m", new Vector3(-12f, 0f, 38f), CombatDummyTarget.DummyArchetype.Static, mats.dummyStatic, 0f, 0f);

            CreateDummyTarget(lanesRoot, "Dummy_Strafing_15m", new Vector3(0f, 0f, 3f), CombatDummyTarget.DummyArchetype.Strafing, mats.dummyStrafing, 4.2f, 1.5f);
            CreateDummyTarget(lanesRoot, "Dummy_Strafing_30m", new Vector3(0f, 0f, 18f), CombatDummyTarget.DummyArchetype.Strafing, mats.dummyStrafing, 5.2f, 1.9f);
            CreateDummyTarget(lanesRoot, "Dummy_Strafing_45m", new Vector3(0f, 0f, 33f), CombatDummyTarget.DummyArchetype.Strafing, mats.dummyStrafing, 6.0f, 2.2f);

            CreateDummyTarget(lanesRoot, "Dummy_Armored_12m", new Vector3(12f, 0f, 0f), CombatDummyTarget.DummyArchetype.Armored, mats.dummyArmored, 0f, 0f);
            CreateDummyTarget(lanesRoot, "Dummy_Armored_28m", new Vector3(12f, 0f, 16f), CombatDummyTarget.DummyArchetype.Armored, mats.dummyArmored, 0f, 0f);
            CreateDummyTarget(lanesRoot, "Dummy_Armored_48m", new Vector3(12f, 0f, 36f), CombatDummyTarget.DummyArchetype.Armored, mats.dummyArmored, 0f, 0f);

            // 6. Cover, Ramp & Physics Props
            CreateBlock("Cover_Low_Left", coverRoot, new Vector3(-6.5f, 0.55f, -5.5f), new Vector3(3.6f, 1.1f, 0.7f), mats.coverAccent);
            CreateBlock("Cover_Low_Center", coverRoot, new Vector3(0f, 0.55f, -4.5f), new Vector3(3.2f, 1.1f, 0.7f), mats.coverAccent);
            CreateBlock("Cover_Low_Right", coverRoot, new Vector3(6.5f, 0.55f, -5.5f), new Vector3(3.6f, 1.1f, 0.7f), mats.coverAccent);
            CreateBlock("Cover_High_Left", coverRoot, new Vector3(-19f, 1.2f, 10f), new Vector3(4.5f, 2.4f, 0.9f), mats.coverAccent);
            CreateBlock("Cover_High_Right", coverRoot, new Vector3(19f, 1.2f, 10f), new Vector3(4.5f, 2.4f, 0.9f), mats.coverAccent);

            // Platform elevasi & ramp 18 derajat di sisi kiri
            CreateBlock("Platform_HighGround", coverRoot, new Vector3(-24f, 1.3f, 2f), new Vector3(8f, 2.6f, 8f), mats.coverAccent);
            GameObject ramp = CreateBlock("Ramp_HighGround", coverRoot, new Vector3(-24f, 1.25f, -5.6f), new Vector3(5f, 0.4f, 8.6f), mats.wallGrid);
            ramp.transform.rotation = Quaternion.Euler(-18f, 0f, 0f);

            // Physics Crates (2 tumpukan)
            CreatePhysicsCrate(coverRoot, "Crate_A1", new Vector3(-16.5f, 0.6f, -1f), mats.crateWood);
            CreatePhysicsCrate(coverRoot, "Crate_A2", new Vector3(-15.1f, 0.6f, -1f), mats.crateWood);
            CreatePhysicsCrate(coverRoot, "Crate_A3", new Vector3(-15.8f, 1.8f, -1f), mats.crateWood);
            CreatePhysicsCrate(coverRoot, "Crate_B1", new Vector3(17f, 0.6f, 2f), mats.crateWood);
            CreatePhysicsCrate(coverRoot, "Crate_B2", new Vector3(18.4f, 0.6f, 2f), mats.crateWood);
            CreatePhysicsCrate(coverRoot, "Crate_B3", new Vector3(17.7f, 1.8f, 2f), mats.crateWood);

            // Explosive Barrels
            CreateExplosiveBarrel(coverRoot, "ExplosiveBarrel_1", new Vector3(-10f, 0.65f, -1.5f), mats.barrelExplosive);
            CreateExplosiveBarrel(coverRoot, "ExplosiveBarrel_2", new Vector3(9.8f, 0.65f, 0.2f), mats.barrelExplosive);
            CreateExplosiveBarrel(coverRoot, "ExplosiveBarrel_3", new Vector3(14.5f, 0.65f, 15.8f), mats.barrelExplosive);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, k_FpsGymPath);
            Debug.Log($"[CombatGymBuilder] Tersimpan: {k_FpsGymPath}");
        }

        private static void BuildSpaceshipCombatGymInternal()
        {
            EditorAssetUtility.EnsureFolderExists(k_GymsFolder);
            GymMaterials mats = EnsureGymMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material skybox = AssetDatabase.LoadAssetAtPath<Material>(k_SkyboxMainPath)
                ?? AssetDatabase.LoadAssetAtPath<Material>(k_SkyboxFallbackPath);
            if (skybox != null)
            {
                RenderSettings.skybox = skybox;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.26f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.16f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.14f);

            Transform managersRoot = CreateHeader("--- MANAGERS ---");
            Transform lightingRoot = CreateHeader("--- LIGHTING ---");
            Transform envRoot = CreateHeader("--- ENVIRONMENT ---");
            Transform playerShipRoot = CreateHeader("--- PLAYER_SHIP ---");
            Transform allyRoot = CreateHeader("--- ALLY_WINGMEN ---");

            GameObject enemyPrefab = LoadPrefabWithFallback(k_EnemyShipPrefabPath, k_EnemyShipFallbackPath);
            GameObject allyPrefab = LoadPrefabWithFallback(k_AllyShipPrefabPath, k_AllyShipFallbackPath);
            GameObject playerPrefab = LoadPrefabWithFallback(k_PlayerShipPrefabPath, k_PlayerShipFallbackPath);
            BehaviorGraph enemyBt = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(k_EnemyBtPath);
            BehaviorGraph allyBt = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(k_AllyBtPath);

            // 1. Managers
            GameObject gymCtrlObj = new GameObject("SpaceshipCombatGymController");
            gymCtrlObj.transform.SetParent(managersRoot, false);
            SpaceshipCombatGymController gymCtrl = gymCtrlObj.AddComponent<SpaceshipCombatGymController>();

            Vector3 shipSpawnPos = new Vector3(0f, 42f, -75f);
            SerializedObject gymSo = new SerializedObject(gymCtrl);
            AssignObjectRef(gymSo, "m_enemyShipPrefab", enemyPrefab);
            AssignObjectRef(gymSo, "m_allyShipPrefab", allyPrefab);
            AssignObjectRef(gymSo, "m_enemyBehaviorGraph", enemyBt);
            AssignObjectRef(gymSo, "m_allyBehaviorGraph", allyBt);
            SerializedProperty centerProp = gymSo.FindProperty("m_arenaCenter");
            if (centerProp != null) centerProp.vector3Value = Vector3.zero;
            SerializedProperty respawnProp = gymSo.FindProperty("m_playerRespawnPosition");
            if (respawnProp != null) respawnProp.vector3Value = shipSpawnPos;
            gymSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject audioObj = new GameObject("AudioManager");
            audioObj.transform.SetParent(managersRoot, false);
            audioObj.AddComponent<AudioManager>();

            CreateEventSystem(managersRoot);

            // 2. Lighting
            CreateDirectionalLight("SpaceKeyLight", lightingRoot, Quaternion.Euler(32f, -45f, 0f), new Color(1.0f, 0.96f, 0.90f), 1.5f, LightShadows.Soft);
            CreateDirectionalLight("SpaceRimLight", lightingRoot, Quaternion.Euler(-20f, 140f, 0f), new Color(0.55f, 0.50f, 0.95f), 0.65f, LightShadows.None);

            // 3. Environment (Asteroid + Gravity Field + 4 Orbital Calibration Beacons)
            GameObject asteroidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_AsteroidPrefabPath);
            Transform asteroidTr = null;
            if (asteroidPrefab != null)
            {
                GameObject asteroidObj = (GameObject)PrefabUtility.InstantiatePrefab(asteroidPrefab, scene);
                asteroidObj.name = "Asteroid_Center";
                asteroidObj.transform.SetParent(envRoot, true);
                asteroidObj.transform.position = new Vector3(0f, -36f, 0f);
                asteroidTr = asteroidObj.transform;
                SetLayerRecursive(asteroidObj, 8);
            }

            GameObject gravityObj = new GameObject("Asteroid_GravityField");
            gravityObj.transform.SetParent(envRoot, false);
            AsteroidGravityField gravityField = gravityObj.AddComponent<AsteroidGravityField>();
            if (asteroidTr != null) gravityField.asteroidTransform = asteroidTr;

            for (int i = 0; i < 4; i++)
            {
                float rad = i * Mathf.PI * 0.5f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 95f, 38f, Mathf.Sin(rad) * 95f);
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beacon.name = $"OrbitalBeacon_{i + 1}";
                beacon.transform.SetParent(envRoot, true);
                beacon.transform.position = pos;
                beacon.transform.localScale = new Vector3(1.4f, 14f, 1.4f);
                Renderer r = beacon.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mats.beaconGlow;
                Collider col = beacon.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            // 4. Player Spaceship & Camera
            GameObject shipObj = playerPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);
            shipObj.name = "StarSparrow21";
            shipObj.transform.SetParent(playerShipRoot, true);
            shipObj.transform.SetPositionAndRotation(shipSpawnPos, Quaternion.identity);

            SpaceshipController shipCtrl = shipObj.GetComponent<SpaceshipController>();
            if (shipCtrl == null) shipCtrl = shipObj.AddComponent<SpaceshipController>();

            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(playerShipRoot, true);
            camObj.transform.SetPositionAndRotation(shipSpawnPos + new Vector3(0f, 3.5f, -15f), Quaternion.identity);

            ThirdPersonCamera tpCam = camObj.AddComponent<ThirdPersonCamera>();
            tpCam.target = shipObj.transform;
            tpCam.isSpaceshipMode = true;
            tpCam.activeSpaceship = shipCtrl;
            shipCtrl.thirdPersonCamera = tpCam;

            // 5. Initial Ally Wingman (StarSparrow29 + AllySpaceship_BT)
            GameObject allyObj = allyPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(allyPrefab, scene)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);
            allyObj.name = "StarSparrow29";
            allyObj.transform.SetParent(allyRoot, true);
            allyObj.transform.SetPositionAndRotation(new Vector3(-45f, 48f, -35f), Quaternion.Euler(0f, 35f, 0f));

            SpaceshipNPC allyNpc = allyObj.GetComponent<SpaceshipNPC>();
            if (allyNpc == null) allyNpc = allyObj.AddComponent<SpaceshipNPC>();
            allyNpc.allyUnitIndex = 0;
            if (allyBt != null)
            {
                BehaviorGraphAgent agent = allyObj.GetComponent<BehaviorGraphAgent>();
                if (agent == null) agent = allyObj.AddComponent<BehaviorGraphAgent>();
                agent.Graph = allyBt;
                allyNpc.useExternalBehaviorTree = true;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, k_ShipGymPath);
            Debug.Log($"[CombatGymBuilder] Tersimpan: {k_ShipGymPath}");
        }

        private static GymMaterials EnsureGymMaterials()
        {
            EditorAssetUtility.EnsureFolderExists(k_GymMatFolder);
            Texture2D gridTex = EnsureGridTexture();

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            GymMaterials gm = new GymMaterials();

            gm.floorGrid = CreateGridMaterial(urpLit, "GymFloor_DarkGrid", new Color(0.20f, 0.24f, 0.29f), gridTex, new Vector2(35f, 45f), 0.25f);
            gm.wallGrid = CreateGridMaterial(urpLit, "GymWall_LightGrid", new Color(0.46f, 0.50f, 0.56f), gridTex, new Vector2(12f, 3f), 0.20f);
            gm.coverAccent = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymCover_Accent", new Color(0.26f, 0.36f, 0.45f), 0.15f, 0.35f, Color.black, 0f);
            gm.laneMarker = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymMarker_Lane", new Color(0.18f, 0.88f, 0.96f), 0f, 0.4f, new Color(0.18f, 0.88f, 0.96f), 1.4f);
            gm.dummyStatic = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymDummy_Static", new Color(0.32f, 0.86f, 0.68f), 0.1f, 0.45f, Color.black, 0f);
            gm.dummyStrafing = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymDummy_Strafing", new Color(0.24f, 0.72f, 0.98f), 0.1f, 0.45f, Color.black, 0f);
            gm.dummyArmored = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymDummy_Armored", new Color(0.95f, 0.68f, 0.18f), 0.45f, 0.55f, Color.black, 0f);
            gm.barrelExplosive = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymBarrel_Explosive", new Color(0.88f, 0.24f, 0.18f), 0.25f, 0.42f, new Color(0.95f, 0.22f, 0.10f), 0.35f);
            gm.crateWood = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymCrate_Neutral", new Color(0.56f, 0.44f, 0.30f), 0.05f, 0.28f, Color.black, 0f);
            gm.beaconGlow = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(urpLit, k_GymMatFolder, "GymBeacon_Cyan", new Color(0.25f, 0.92f, 1.0f), 0f, 0.5f, new Color(0.25f, 0.92f, 1.0f), 2.4f);

            return gm;
        }

        private static Texture2D EnsureGridTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(k_GridTexPath);
            if (existing != null) return existing;

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool major = x < 4 || y < 4 || x >= size - 2 || y >= size - 2;
                    bool minor = (x % 64 < 2) || (y % 64 < 2);
                    Color c = major
                        ? new Color(0.95f, 0.97f, 1.0f, 1f)
                        : (minor ? new Color(0.76f, 0.80f, 0.86f, 1f) : new Color(0.58f, 0.62f, 0.68f, 1f));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(k_GridTexPath, png);
            AssetDatabase.ImportAsset(k_GridTexPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(k_GridTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(k_GridTexPath);
        }

        private static Material CreateGridMaterial(Shader shader, string name, Color tint, Texture2D gridTex, Vector2 tiling, float smoothness)
        {
            Material mat = EditorAssetUtility.CreateOrUpdateUrpLitMaterial(shader, k_GymMatFolder, name, tint, 0.05f, smoothness, Color.black, 0f);
            if (gridTex != null)
            {
                mat.SetTexture("_BaseMap", gridTex);
                mat.SetTextureScale("_BaseMap", tiling);
                mat.SetTexture("_MainTex", gridTex);
                mat.SetTextureScale("_MainTex", tiling);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Transform CreateHeader(string headerName)
        {
            GameObject obj = new GameObject(headerName);
            return obj.transform;
        }

        private static void CreateEventSystem(Transform parent)
        {
            GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esObj.transform.SetParent(parent, false);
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

        private static void CreateDistanceMarker(Transform parent, string name, string label, float zPos, Material markerMat)
        {
            GameObject strip = CreateBlock(name, parent, new Vector3(0f, 0.01f, zPos), new Vector3(36f, 0.02f, 0.22f), markerMat);
            Collider col = strip.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            GameObject signObj = new GameObject($"{name}_Sign", typeof(TextMeshPro));
            signObj.transform.SetParent(parent, true);
            signObj.transform.position = new Vector3(-19.5f, 0.15f, zPos);
            signObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            TextMeshPro tmp = signObj.GetComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 14f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.28f, 0.94f, 1.0f);
        }

        private static void CreateDummyTarget(Transform parent, string name, Vector3 groundPos, CombatDummyTarget.DummyArchetype archetype, Material bodyMat, float strafeDist, float strafeSpeed)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.position = groundPos;

            // Torso humanoid
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            torso.transform.SetParent(root.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            torso.transform.localScale = new Vector3(0.68f, 0.85f, 0.52f);
            Renderer torsoRen = torso.GetComponent<Renderer>();
            if (torsoRen != null && bodyMat != null) torsoRen.sharedMaterial = bodyMat;

            // Kepala (target titik lemah / presisi)
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.88f, 0f);
            head.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            Renderer headRen = head.GetComponent<Renderer>();
            if (headRen != null && bodyMat != null) headRen.sharedMaterial = bodyMat;

            // Base pedestal
            GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "Base";
            basePlate.transform.SetParent(root.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            basePlate.transform.localScale = new Vector3(0.95f, 0.08f, 0.95f);

            CombatDummyTarget dummy = root.AddComponent<CombatDummyTarget>();
            dummy.Configure(archetype, strafeDist, strafeSpeed);
        }

        private static void CreatePhysicsCrate(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject crate = CreateBlock(name, parent, pos, new Vector3(1.1f, 1.1f, 1.1f), mat);
            Rigidbody rb = crate.AddComponent<Rigidbody>();
            rb.mass = 8f;
            rb.linearDamping = 0.25f;
        }

        private static void CreateExplosiveBarrel(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = name;
            barrel.transform.SetParent(parent, true);
            barrel.transform.position = pos;
            barrel.transform.localScale = new Vector3(0.82f, 0.65f, 0.82f);
            Renderer r = barrel.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;

            Rigidbody rb = barrel.AddComponent<Rigidbody>();
            rb.mass = 12f;
            barrel.AddComponent<ExplosiveGymBarrel>();
        }

        private static GameObject LoadPrefabWithFallback(string primaryPath, string fallbackPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(primaryPath)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(fallbackPath);
        }

        private static void AssignObjectRef(SerializedObject so, string propName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && value != null) prop.objectReferenceValue = value;
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }
    }
}
