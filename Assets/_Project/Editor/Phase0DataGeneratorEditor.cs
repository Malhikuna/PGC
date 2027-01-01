using UnityEditor;
using UnityEngine;
using SpaceDorr.Building;
using SpaceDorr.Core;
using SpaceDorr.Progression;

namespace SpaceDorr.Editor
{
    /// <summary>
    /// Generator 1-klik untuk membuat/memperbarui 21 aset ScriptableObject baseline Phase 0
    /// di bawah Assets/_Project/Data/ sesuai nilai prototype seimbang GDD v6.2.
    /// </summary>
    public static class Phase0DataGeneratorEditor
    {
        private const string k_EconomyFolder = "Assets/_Project/Data/Economy";
        private const string k_MineralsFolder = "Assets/_Project/Data/Zones/Minerals";
        private const string k_ZonesFolder = "Assets/_Project/Data/Zones";
        private const string k_FacilitiesFolder = "Assets/_Project/Data/Facilities";
        private const string k_UpgradesFolder = "Assets/_Project/Data/Upgrades";

        [MenuItem("Tools/Space Dorr/Data/Generate Phase 0 Default SO Assets", false, 210)]
        public static void GeneratePhase0Assets()
        {
            GenerateAllInternal();
            Debug.Log("[Phase0DataGenerator] Selesai membuat/memperbarui 21 aset ScriptableObject baseline di Assets/_Project/Data/.");
        }

        /// <summary>Entry-point non-interaktif untuk pemanggilan Unity -batchmode.</summary>
        public static void GeneratePhase0AssetsBatch()
        {
            GenerateAllInternal();
            Debug.Log("[Phase0DataGenerator] Batch generate selesai: 21 aset SO baseline tersimpan.");
        }

        private static void GenerateAllInternal()
        {
            // 1. Economy Config (1 asset)
            EconomyConfigSO econ = GetOrCreateAsset<EconomyConfigSO>(k_EconomyFolder, "Default_EconomyConfig");
            econ.EditorConfigure(
                startingCredits: 500,
                rawMineralSellPrice: 10,
                excavationCancelRefundRate: 0.75f,
                upgradeCancelRefundRate: 0.75f,
                demolitionRefundRate: 0.50f,
                deathCreditsLossPercent: 0.10f,
                deathMineralsLossPercent: 0.10f,
                respawnProtectionSeconds: 5.0f);
            EditorUtility.SetDirty(econ);

            // 2. Mineral Visuals — Kosmetik murni (4 assets)
            MineralVisualSO ferrite = CreateMineral("Mineral_Ferrite", "ferrite", "Ferrite Ore", new Color(0.66f, 0.70f, 0.76f));
            MineralVisualSO cobalt = CreateMineral("Mineral_CobaltCrystal", "cobalt_crystal", "Cobalt Crystal", new Color(0.24f, 0.74f, 1.0f));
            MineralVisualSO amber = CreateMineral("Mineral_AmberQuartz", "amber_quartz", "Amber Quartz", new Color(1.0f, 0.72f, 0.22f));
            MineralVisualSO aether = CreateMineral("Mineral_AetherVein", "aether_vein", "Aether Vein", new Color(0.76f, 0.42f, 1.0f));

            // 3. Expansion Zones (4 assets)
            CreateZone(
                "Zone_00_CoreHub", "zone_00_core_hub", "Core Outpost Hub",
                AsteroidAreaType.Surface, ZoneSizeCategory.Small, startsUnlocked: true,
                new Vector2Int(6, 6), 2, "Core Starting Vein (Infinite)",
                0, 0f, 0, ferrite, new[] { cobalt });

            CreateZone(
                "Zone_01_SurfaceSmall", "zone_01_surface_small", "Surface Ridge (Small)",
                AsteroidAreaType.Surface, ZoneSizeCategory.Small, startsUnlocked: false,
                new Vector2Int(6, 6), 2, "Small Infinite Vein",
                400, 45f, 25, cobalt, new[] { ferrite, amber });

            CreateZone(
                "Zone_02_UndergroundMed", "zone_02_underground_med", "Sub-Surface Chamber (Medium)",
                AsteroidAreaType.Underground, ZoneSizeCategory.Medium, startsUnlocked: false,
                new Vector2Int(8, 8), 4, "Medium Infinite Vein",
                900, 75f, 30, amber, new[] { cobalt, aether });

            CreateZone(
                "Zone_03_DeepCoreLarge", "zone_03_deep_core_large", "Deep Core Cavern (Large)",
                AsteroidAreaType.Underground, ZoneSizeCategory.Large, startsUnlocked: false,
                new Vector2Int(10, 10), 6, "Large Infinite Vein",
                1800, 110f, 35, aether, new[] { amber, cobalt });

            // 4. Facilities (7 assets)
            CreateFacility(
                "Facility_PowerGenerator", "power_generator", "Power Generator",
                FacilityCategory.Power, FacilityTier.Large, new Vector2Int(2, 2),
                buildCost: 0, baseMiningRate: 0f, canDemolish: false,
                powerDraw: 0, PowerPriority.Critical, adjustablePriority: false, repairDuration: 20f);

            CreateFacility(
                "Facility_CentralStorage", "central_storage", "Central Storage",
                FacilityCategory.Core, FacilityTier.Large, new Vector2Int(2, 2),
                buildCost: 0, baseMiningRate: 0f, canDemolish: false,
                powerDraw: 10, PowerPriority.Critical, adjustablePriority: false, repairDuration: 15f);

            CreateFacility(
                "Facility_MiningDrill_Standard", "mining_drill_standard", "Standard Mining Drill",
                FacilityCategory.Mining, FacilityTier.Standard, new Vector2Int(1, 1),
                buildCost: 150, baseMiningRate: 0.5f, canDemolish: true,
                powerDraw: 20, PowerPriority.Normal, adjustablePriority: true, repairDuration: 10f);

            CreateFacility(
                "Facility_MiningDrill_Large", "mining_drill_large", "Large Mining Drill",
                FacilityCategory.Mining, FacilityTier.Large, new Vector2Int(2, 2),
                buildCost: 300, baseMiningRate: 1.0f, canDemolish: true,
                powerDraw: 35, PowerPriority.Normal, adjustablePriority: true, repairDuration: 10f);

            CreateFacility(
                "Facility_ExcavationMachine", "excavation_machine", "Excavation Machine",
                FacilityCategory.Expansion, FacilityTier.Large, new Vector2Int(2, 2),
                buildCost: 0, baseMiningRate: 0f, canDemolish: false,
                powerDraw: 25, PowerPriority.High, adjustablePriority: true, repairDuration: 10f);

            CreateFacility(
                "Facility_DefenseTurret_Basic", "defense_turret_basic", "Basic Defense Turret",
                FacilityCategory.Defense, FacilityTier.Standard, new Vector2Int(1, 1),
                buildCost: 200, baseMiningRate: 0f, canDemolish: true,
                powerDraw: 15, PowerPriority.High, adjustablePriority: true, repairDuration: 10f);

            CreateFacility(
                "Facility_ManagementTerminal", "management_terminal", "Management Terminal",
                FacilityCategory.Interface, FacilityTier.Standard, new Vector2Int(1, 1),
                buildCost: 0, baseMiningRate: 0f, canDemolish: false,
                powerDraw: 5, PowerPriority.Critical, adjustablePriority: false, repairDuration: 10f);

            // 5. Upgrade Tracks (5 assets)
            CreateUpgrade(
                "Upgrade_CentralStorageCapacity", "upgrade_storage_capacity", "Central Storage Capacity",
                UpgradeScope.Global,
                new[] { 250, 500, 900, 1500 },
                new[] { 150f, 350f, 650f, 1100f });

            CreateUpgrade(
                "Upgrade_PowerGeneratorCapacity", "upgrade_generator_capacity", "Generator Capacity (MW)",
                UpgradeScope.Global,
                new[] { 300, 650, 1150, 1900 },
                new[] { 50f, 120f, 220f, 350f });

            CreateUpgrade(
                "Upgrade_MiningIndividualEfficiency", "upgrade_mining_individual", "Drill Efficiency (Individual)",
                UpgradeScope.Individual,
                new[] { 180, 360, 620, 1000 },
                new[] { 0.25f, 0.55f, 0.90f, 1.35f });

            CreateUpgrade(
                "Upgrade_MiningGlobalRate", "upgrade_mining_global_rate", "Mining Tech: Extraction Rate",
                UpgradeScope.Global,
                new[] { 400, 850, 1500 },
                new[] { 0.15f, 0.35f, 0.60f });

            CreateUpgrade(
                "Upgrade_MiningGlobalPowerOpt", "upgrade_mining_global_power", "Mining Tech: Power Optimization",
                UpgradeScope.Global,
                new[] { 350, 750, 1300 },
                new[] { 0.10f, 0.20f, 0.30f });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static MineralVisualSO CreateMineral(string fileName, string id, string displayName, Color color)
        {
            MineralVisualSO asset = GetOrCreateAsset<MineralVisualSO>(k_MineralsFolder, fileName);
            asset.EditorConfigure(id, displayName, color);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateZone(
            string fileName,
            string id,
            string displayName,
            AsteroidAreaType areaType,
            ZoneSizeCategory sizeCategory,
            bool startsUnlocked,
            Vector2Int gridDimensions,
            int maxMiningSlots,
            string capacityLabel,
            int cost,
            float duration,
            int powerDraw,
            MineralVisualSO primary,
            MineralVisualSO[] bonusPool)
        {
            ExpansionZoneConfigSO asset = GetOrCreateAsset<ExpansionZoneConfigSO>(k_ZonesFolder, fileName);
            asset.EditorConfigure(
                id, displayName, areaType, sizeCategory, startsUnlocked,
                gridDimensions, maxMiningSlots, capacityLabel,
                cost, duration, powerDraw, primary, bonusPool);
            EditorUtility.SetDirty(asset);
        }

        private static void CreateFacility(
            string fileName,
            string id,
            string displayName,
            FacilityCategory category,
            FacilityTier tier,
            Vector2Int footprint,
            int buildCost,
            float baseMiningRate,
            bool canDemolish,
            int powerDraw,
            PowerPriority defaultPriority,
            bool adjustablePriority,
            float repairDuration)
        {
            FacilityDefinitionSO asset = GetOrCreateAsset<FacilityDefinitionSO>(k_FacilitiesFolder, fileName);
            asset.EditorConfigure(
                id, displayName, category, tier, footprint,
                buildCost, baseMiningRate, canDemolish,
                powerDraw, defaultPriority, adjustablePriority, repairDuration);
            EditorUtility.SetDirty(asset);
        }

        private static void CreateUpgrade(
            string fileName,
            string id,
            string displayName,
            UpgradeScope scope,
            int[] costs,
            float[] bonuses)
        {
            UpgradeTrackSO asset = GetOrCreateAsset<UpgradeTrackSO>(k_UpgradesFolder, fileName);
            asset.EditorConfigure(id, displayName, scope, costs, bonuses, conversionDurationSeconds: 120f);
            EditorUtility.SetDirty(asset);
        }

        private static T GetOrCreateAsset<T>(string folderPath, string fileName) where T : ScriptableObject
        {
            EditorAssetUtility.EnsureFolderExists(folderPath);
            string fullPath = $"{folderPath}/{fileName}.asset";
            T existing = AssetDatabase.LoadAssetAtPath<T>(fullPath);
            if (existing != null)
            {
                return existing;
            }

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, fullPath);
            return created;
        }
    }
}
