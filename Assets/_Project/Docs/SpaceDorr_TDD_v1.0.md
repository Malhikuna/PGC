# SpaceDorr — Technical Design Document (TDD) v1.0

> **Status dokumen:** Baseline Arsitektur Teknis MVP (Selaras dengan GDD v6.2)  
> **Versi:** 1.0 · **Tanggal:** 30 Desember 2026  
> **Target Engine:** Unity `6000.5.9f1` (Unity 6.5 URP, Forward+, New Input System, `com.unity.behavior` 1.0.17, AI Navigation / NavMesh)  
> **Gameplay Source of Truth:** [SpaceDorr_GDD_v6.2_ID.md](SpaceDorr_GDD_v6.2_ID.md)  
> **Tujuan:** Menjadi cetak biru arsitektur kode, struktur data (`ScriptableObject`), inventaris `Prefab`, spesifikasi aturan/formula, alur komunikasi event, dan peta jalan pengerjaan MVP **SpaceDorr**.

---

## 1. Ringkasan Eksekutif & Pemetaan Sistem Lama → Baru

**SpaceDorr** bertransformasi dari konsep awal *roguelike wave-defense* di stasiun luar angkasa menjadi game **Mining Management + FPS + Base Defense** berkelanjutan (*endless company progression*) di sebuah **Small Asteroid** (gabungan area **Surface** dan **Underground**).

Seluruh sistem inti FPS & Space Combat yang sudah stabil di proyek **dipertahankan dan dimanfaatkan ulang**. **Space Combat** tetap aktif sebagai **modul opsional** yang dapat diakses pemain kapan saja dari *Surface Landing Pad* untuk patroli atau intercept orbit, sementara core loop MVP dan raid *Space Pirates* difokuskan pada **darat (Mining Management, FPS Combat, Base Defense, dan Repair)**.

### Tabel Pemetaan Aset & Skrip Saat Ini

| Komponen / Sistem Saat Ini | Status | Peran di Arsitektur GDD v6.2 |
| :--- | :--- | :--- |
| `ThirdPersonCamera.*` + `MovementInput` | **Pertahankan & Perluas** | Kamera & pergerakan FPS/TPS utama *Hybrid Manager* di Surface & Underground |
| `AlienPlasmaCarbine` (`WeaponItem`) + `AlienLaserBeamVFX` + `AlienMuzzleFlashVFX` | **Pertahankan & Perluas** | Senjata utama FPS; dihubungkan ke `WeaponItemSO` & `DynamicLoadoutManager` |
| `IDamageable` + `CombatDummyTarget` + `ExplosiveGymBarrel` | **Pertahankan** | Kontrak damage seragam untuk musuh darat (`Space Pirates`) & pengujian `Gym_FPSCombat` |
| `SpaceshipController.*`, `EnemySpaceship.*`, `SpaceshipNPC.*`, `AsteroidGravityField`, `BattleAreaBoundary` | **Pertahankan Utuh** | **Modul Space Combat Opsional** (diluncurkan dari Surface Pad; AI tetap memakai `EnemySpaceship_BT` & `AllySpaceship_BT`) |
| `AudioManager.*` | **Pertahankan & Perluas** | Ditambah SFX kerusakan periodik fasilitas, alarm ancaman, penjualan, & konstruksi |
| `GameEvents` | **Perluas (v2)** | Event bus lintas domain (Mining, Economy, Power, Building, Excavation, Threat, Loadout, Save) |
| `SpaceUITheme`, `PowerTerminalUI`, `HoloTable`, `SmartAutoDoor`, `StationAlertLighting` | **Pertahankan & Refactor** | `PowerTerminalUI` berevolusi menjadi fondasi `ManagementUIController` (tabs: Overview, Market, Power, Build, Upgrades, Loadout) |
| `GameManager.*` (loop wave stasiun lama) | **Refactor / Pecah** | Dipecah menjadi orkestrator ringan (`GameSessionManager`) + manajer domain terfokus (`EconomyManager`, `MiningManager`, `PowerGridManager`, `ExcavationManager`, `GridBuildingManager`, `ThreatDirector`, `SaveLoadManager`) |
| `Gym_FPSCombat.unity` & `Gym_SpaceshipCombat.unity` | **Pertahankan** | Arena uji regresi mekanik FPS, senjata baru, AI darat, & dogfight pesawat (tetap *excluded* dari Build Profile rilis) |

---

## 2. Arsitektur Folder & Namespace Unity 6 (`Assets/_Project/`)

Struktur `Assets/_Project/` yang sudah rapi diperluas dengan folder **`Data/`** (untuk seluruh `ScriptableObject` `.asset`) dan **`Prefabs/`** (untuk seluruh prefab MVP yang dikelompokkan berdasarkan domain).

```text
Assets/_Project/
├── AI/
│   ├── AllySpaceship_BT.asset              # [Existing] Behavior Graph sekutu orbit
│   ├── EnemySpaceship_BT.asset             # [Existing] Behavior Graph musuh orbit
│   ├── PirateRaider_BT.asset               # [NEW] Behavior Graph Basic Space Pirate (NavMesh)
│   └── PirateMiniBoss_BT.asset             # [NEW] Behavior Graph Mini-Boss Space Pirate (NavMesh)
├── Art/                                    # Model 3D, material, tekstur, environment, planet
├── Audio/                                  # SFX & ambience
├── Data/                                   # [NEW] Seluruh aset ScriptableObject (35 .asset MVP)
│   ├── Economy/                            # EconomyConfigSO (1)
│   ├── Facilities/                         # FacilityDefinitionSO (7)
│   ├── Upgrades/                           # UpgradeTrackSO (5)
│   ├── Zones/                              # ExpansionZoneConfigSO (4) + MineralVisualSO (4)
│   ├── Weapons/                            # WeaponItemSO (3) + EquipmentItemSO (2)
│   ├── Enemies/                            # GroundEnemyProfileSO (2)
│   ├── Threats/                            # ThreatEncounterSO (3) + ThreatDirectorConfigSO (1)
│   └── Loot/                               # LootTableSO (3)
├── Docs/                                   # SpaceDorr_GDD_v6.2_ID.md, SpaceDorr_TDD_v1.0.md, ARCHITECTURE.md
├── Editor/                                 # SpaceDorr.Editor (builders & validator aset SO/Grid)
├── Input/                                  # Input System Actions (FPS, Build, Repair, Management UI, Ship)
├── Prefabs/                                # [NEW] Seluruh prefab MVP (33 prefab: 8 Reuse + 25 Baru)
│   ├── Player/                             # (2) Player & weapon viewmodel
│   ├── Facilities/                         # (9) Fasilitas inti, drill, excavator, turret, ghost, terminal
│   ├── Zones/                              # (5) Asteroid + 4 zona ekspansi
│   ├── Enemies/                            # (3) Basic Raider, Mini-Boss, Drop Beacon
│   ├── Loot/                               # (1) Loot pickup crate
│   ├── Ships/                              # (3) StarSparrow21/29/17 (reuse opsional)
│   ├── VFX/                                # (4) Smoke, Sparks, Excavation beam, Turret tracer
│   └── UI/                                 # (4) Management console, rows, modal konfirmasi
├── Scenes/
│   ├── MainMenu.unity
│   ├── GamePlay.unity                      # Scene utama asteroid (Core Hub + 3 Expansion Zones)
│   └── Gyms/                               # Excluded dari Build Profile rilis
│       ├── Gym_FPSCombat.unity
│       └── Gym_SpaceshipCombat.unity
├── Scripts/
│   ├── AI/BehaviorNodes/                   # [GLOBAL NAMESPACE — WAJIB!]
│   │   ├── Space/                          # (Existing) 10 node pesawat
│   │   └── Ground/                         # [NEW] Custom node Space Pirates (NavMesh + Target Priority)
│   ├── Building/                           # [NEW] SpaceDorr.Building (Grid, Zone, Placement, Excavation, Demolition)
│   ├── Combat/                             # SpaceDorr.Combat (IDamageable, Weapons, Laser, VFX, Turret)
│   ├── Core/                               # SpaceDorr.Core (GameEvents, AudioManager, GameSession, Economy, SaveLoad)
│   ├── Environment/                        # SpaceDorr.Environment (Terminal, Doors, Monitors, Backdrop)
│   ├── Mining/                             # [NEW] SpaceDorr.Mining (MiningManager, CentralStorage, FacilityInstance)
│   ├── Player/                             # SpaceDorr.Player (Movement, Camera, Weapon, Loadout, Interaction/Repair)
│   ├── Power/                              # [NEW] SpaceDorr.Power (PowerGridManager, PowerGenerator, IPowerConsumer)
│   ├── Progression/                        # [NEW] SpaceDorr.Progression (UpgradeManager, LootManager, DeathRespawn)
│   ├── Spaceship/                          # SpaceDorr.Spaceship (Modul opsional Space Combat)
│   ├── Testing/                            # SpaceDorr.Testing (Gym controllers & dummies)
│   ├── Threats/                            # [NEW] SpaceDorr.Threats (ThreatDirector, GroundEnemyAI, EncounterSpawner)
│   └── UI/                                 # SpaceDorr.UI (SpaceUITheme, ManagementUI, HUD, RepairIndicator)
├── Settings/                               # Pipeline URP & Volume
└── Shaders/                                # Shader kustom HLSL/URP
```

### Aturan Namespace & Konvensi Kode
- Seluruh skrip runtime baru **wajib** memakai namespace `SpaceDorr.*`, field private `m_camelCase`, static `s_camelCase`, const `k_PascalCase`, serta XML summary berbahasa Indonesia.
- **Pengecualian mutlak:** Semua custom node Unity Behavior di `Scripts/AI/BehaviorNodes/` tetap berada di **global namespace** agar serialisasi `RuntimeTypeString` pada file `.asset` Behavior Graph tidak rusak.
- **Pemisahan data ketat:** `ScriptableObject` bersifat **read-only config** (tidak pernah dimodifikasi saat runtime); semua perubahan HP, stok, progress excavation, progress repair, status `Operational`/`Damaged`, dan penempatan grid disimpan di objek runtime / DTO serializable.

---

## 3. Arsitektur Sistem & Komunikasi Event (`GameEvents` v2)

```mermaid
flowchart LR
    subgraph DATA["Static Config (ScriptableObject)"]
        SO_ECO["EconomyConfigSO"]
        SO_FAC["FacilityDefinitionSO"]
        SO_ZON["ExpansionZoneConfigSO"]
        SO_UPG["UpgradeTrackSO"]
        SO_THR["ThreatEncounterSO / DirectorConfigSO"]
    end

    subgraph CORE["Core Loop Managers"]
        ECO["EconomyManager"]
        STO["CentralStorage"]
        MIN["MiningManager"]
        PWR["PowerGridManager"]
        EXC["ExcavationManager"]
        BLD["GridBuildingManager"]
        UPG["UpgradeManager"]
    end

    subgraph DEFENSE["Threat, AI & Combat"]
        THR["ThreatDirector"]
        BT["Ground Pirate AI (Unity Behavior + NavMesh)"]
        FPS["FPS Combat & Repair (Player + IDamageable)"]
        SHP["Space Combat Module (Optional Surface Pad)"]
    end

    subgraph IO["Presentation & Persistence"]
        EV["GameEvents Bus (v2)"]
        UI["ManagementUI & Physical Monitors"]
        AUD["AudioManager"]
        SAV["SaveLoadManager (JSON)"]
    end

    SO_ECO --> ECO
    SO_FAC --> BLD
    SO_ZON --> BLD
    SO_UPG --> UPG
    SO_THR --> THR

    MIN -->|Direct-to-Storage| STO
    STO -->|Sell Above Reserve| ECO
    PWR -->|Priority Allocation| MIN
    PWR -->|Pause/Resume Power| EXC
    BLD -->|Register/Release Grid| MIN
    THR -->|Spawn Encounter| BT
    BT -->|Damage / Destroy / Theft| MIN
    BT -->|Damage Generator| PWR
    BT -->|Steal Minerals| STO
    FPS -->|Kill & Loot| ECO
    FPS -->|Manual Hold-E Repair| MIN
    FPS -->|Manual Hold-E Repair| PWR

    CORE --> EV
    DEFENSE --> EV
    EV --> UI
    EV --> AUD
    CORE <--> SAV
```

### Event Baru pada `GameEvents.cs` (v2)
| Event | Signature | Penerbit | Konsumen |
| :--- | :--- | :--- | :--- |
| `OnCreditsChanged` | `Action<int>` | `EconomyManager` | `ManagementUI`, `BuildUI`, `LoadoutUI` |
| `OnMineralsChanged` | `Action<int, int, int>` *(current, capacity, reserved)* | `CentralStorage` | `MiningManager`, `ManagementUI`, `ThreatDirector` |
| `OnStorageFullStateChanged` | `Action<bool>` | `CentralStorage` | `MiningManager` (*Global Stop / Auto Resume*) |
| `OnPowerGridUpdated` | `Action<int, int, bool>` *(used, capacity, totalFailure)* | `PowerGridManager` | `ManagementUI`, `StationAlertLighting`, `AudioManager` |
| `OnFacilityStateChanged` | `Action<string, FacilityState>` | `FacilityInstance` | `MiningManager`, `PowerGridManager`, `ManagementUI` |
| `OnZoneUnlocked` | `Action<string>` | `ExcavationManager` | `GridBuildingManager`, `ThreatDirector`, `ManagementUI` |
| `OnExcavationProgress` | `Action<string, float, bool>` *(zoneId, progress01, powered)* | `ExcavationManager` | `ManagementUI`, `VFX_ExcavationDustBeam` |
| `OnThreatStateChanged` | `Action<ThreatState, string>` | `ThreatDirector` | `AudioManager`, `StationAlertLighting`, `ManagementUI` |
| `OnLoadoutChanged` | `Action<WeaponItemSO, EquipmentItemSO>` | `DynamicLoadoutManager` | `ThirdPersonCamera.Weapon`, `HUD` |
| `OnPlayerRespawned` | `Action<float>` *(protectionDuration)* | `PlayerDeathRespawn` | `HUD`, `AudioManager` |

---

## 4. Inventaris Lengkap ScriptableObject (SO) — MVP

Total MVP membutuhkan **11 Class ScriptableObject** dan **35 Instance `.asset`**.

| # | Class SO (`Assets/_Project/Scripts/...`) | Folder `Assets/_Project/Data/...` | Jml `.asset` | Daftar Instance `.asset` MVP | Field Konfigurasi Utama |
| :-: | :--- | :--- | :-: | :--- | :--- |
| 1 | `EconomyConfigSO` | `Data/Economy/` | **1** | `Default_EconomyConfig` | `startingCredits`, `rawMineralSellPrice` *(fixed)*, `excavationCancelRefundRate = 0.75f`, `upgradeCancelRefundRate = 0.75f`, `demolitionRefundRate = 0.50f`, `roundDownFloor = true`, `deathCreditsLossPct`, `deathMineralsLossPct` |
| 2 | `FacilityDefinitionSO` | `Data/Facilities/` | **7** | `Facility_PowerGenerator`, `Facility_CentralStorage`, `Facility_MiningDrill_Standard`, `Facility_MiningDrill_Large`, `Facility_ExcavationMachine`, `Facility_DefenseTurret_Basic`, `Facility_ManagementTerminal` | `facilityId`, `displayName`, `category`, `footprintSize` (`1×1` / `2×2`), `tier` (`Standard`/`Large`), `buildCostCredits` *(Large = 2× Standard)*, `baseMiningRate` *(Large = 2× Standard)*, `powerConsumption`, `defaultPowerPriority` (`Critical`/`High`/`Normal`), `repairDurationSeconds` *(10s Mining; >10s Generator)*, `canBeDemolished`, `prefab`, `ghostPrefab`, `icon` |
| 3 | `UpgradeTrackSO` | `Data/Upgrades/` | **5** | `Upgrade_CentralStorageCapacity`, `Upgrade_PowerGeneratorCapacity`, `Upgrade_MiningIndividualEfficiency`, `Upgrade_MiningGlobalRate`, `Upgrade_MiningGlobalPowerOpt` | `trackId`, `scope` (`Global`/`Individual`/`Conversion`), `maxLevel`, `costPerLevel[]`, `bonusValuePerLevel[]`, `conversionDurationSeconds = 120f` *(Standard → Large)* |
| 4 | `ExpansionZoneConfigSO` | `Data/Zones/` | **4** | `Zone_00_CoreHub` *(Unlocked awal)*, `Zone_01_SurfaceSmall` *(Small: 2 slot)*, `Zone_02_UndergroundMed` *(Medium: 4 slot)*, `Zone_03_DeepCoreLarge` *(Large: 6 slot)* | `zoneId`, `zoneArea` (`Surface`/`Underground`), `zoneSizeCategory` (`Small`/`Medium`/`Large`), `gridDimensions` (`6×6` / `8×8` / `10×10`), `maxMiningFacilitySlots` (`2`/`4`/`6`), `zoneDepositCapacityLabel` *(lihat catatan §6.1)*, `excavationCostCredits`, `excavationDurationSeconds`, `excavationPowerDraw`, `primaryMineral`, `bonusMineralPool[]`, `startsUnlocked`, `zonePrefab` |
| 5 | `MineralVisualSO` | `Data/Zones/Minerals/` | **4** | `Mineral_Ferrite`, `Mineral_CobaltCrystal`, `Mineral_AmberQuartz`, `Mineral_AetherVein` | `mineralId`, `displayName`, `rockMaterial`, `accentColor`, `nodeMeshPrefab` *(Kosmetik murni sesuai GDD §3.5 — semua menghasilkan `Raw Minerals`)* |
| 6 | `WeaponItemSO` | `Data/Weapons/` | **3** | `Weapon_AlienPlasmaCarbine`, `Weapon_MiningPulseShotgun`, `Weapon_ArcMarksmanRifle` | `itemId`, `displayName`, `damage`, `fireRate`, `range`, `spreadDegrees`, `pelletsPerShot`, `buyPriceCredits`, `canDropAsLoot`, `viewmodelPrefab`, `icon` |
| 7 | `EquipmentItemSO` | `Data/Weapons/Equipment/` | **2** | `Equip_FieldRepairKit_Mk2`, `Equip_PersonalShieldCell` | `itemId`, `displayName`, `effectType` (`RepairSpeedBoost`/`BonusShield`), `effectValue`, `buyPriceCredits`, `canDropAsLoot`, `icon` |
| 8 | `GroundEnemyProfileSO` | `Data/Enemies/` | **2** | `Enemy_PirateRaider_Basic` *(Tier: Basic, Archetype: Ranged/Saboteur, Faction: Space Pirates)*, `Enemy_PirateCaptain_MiniBoss` *(Tier: Mini-Boss, Archetype: Tank/Breacher, Faction: Space Pirates)* | `enemyId`, `tier`, `archetype`, `faction`, `maxHealth`, `moveSpeed`, `attackDamage`, `attackRange`, `attackCooldown`, `canDamageFacility`, `canDestroyFacility`, `canStealMinerals`, `stealAmount`, `targetPriorityWeights` (`Generator`, `Storage`, `MiningDrill`, `Player`, `Turret`), `behaviorGraph`, `prefab`, `lootTable` |
| 9 | `ThreatEncounterSO` | `Data/Threats/` | **3** | `Encounter_PirateSkirmish` *(Warning: Ya, EliminateAll)*, `Encounter_StealthThieves` *(Warning: Tidak, SurviveUntilRetreat)*, `Encounter_CaptainAssault` *(Warning: Ya, ObjectiveBased)* | `encounterId`, `warningMode` (`Warned`/`Surprise`), `warningLeadSeconds`, `infiltrationMode` (`DirectAssault`/`BreachPerimeter`), `resolutionMode` (`EliminateAll`/`SurviveUntilRetreat`/`ObjectiveBased`), `retreatTimerSeconds`, `minProgressionScore`, `waveEntries[]`, `weight` |
| 10 | `ThreatDirectorConfigSO` | `Data/Threats/` | **1** | `Default_ThreatDirectorConfig` | `baseIntervalSeconds`, `intervalJitterSeconds`, `recoveryCooldownSeconds`, `maxConcurrentMajorThreats = 1`, `progressionWeightCredits`, `progressionWeightZones`, `progressionWeightFacilities`, `eligibleEncounters[]` |
| 11 | `LootTableSO` | `Data/Loot/` | **3** | `Loot_PirateBasic`, `Loot_PirateMiniBoss`, `Loot_AsteroidCrate` | `tableId`, `minCreditsDrop`, `maxCreditsDrop`, `itemEntries[]` (`itemSO`, `dropChance01`, `weight`) |

> **Total ScriptableObject MVP:** **`11` Class C# → `35` Asset `.asset`**

---

## 5. Inventaris Lengkap Prefab — MVP

Total MVP membutuhkan **33 Prefab** (**8 Reuse** dari proyek saat ini + **25 Baru**).

### A. Player & Combat (`Assets/_Project/Prefabs/Player/` & `Loot/`) — 5 Prefab (2 Reuse, 3 Baru)
| Prefab | Status | Komponen Kunci | Catatan |
| :--- | :-: | :--- | :--- |
| `Jammo_Player.prefab` | **Reuse** | `CharacterController`, `MovementInput`, `PlayerInteractor`, `DynamicLoadoutManager`, `PlayerDeathRespawn` | Karakter utama FPS/TPS; respawn tetap di `FixedRespawnPoint` |
| `AlienPlasmaCarbine.prefab` | **Reuse** | `WeaponViewmodel`, `AlienMuzzleFlashVFX` | Senjata default *SpaceDorr* (sudah jadi dari Blender) |
| `MiningPulseShotgun_Viewmodel.prefab` | **Baru** | `WeaponViewmodel`, `AlienMuzzleFlashVFX` | Jarak dekat untuk menguji *Dynamic Loadout* |
| `ArcMarksmanRifle_Viewmodel.prefab` | **Baru** | `WeaponViewmodel`, `AlienMuzzleFlashVFX` | Jarak jauh presisi untuk *Mini-Boss* |
| `LootPickup_Crate.prefab` | **Baru** | `Collider (Trigger)`, `LootPickup`, glow beacon | Dipakai untuk drop musuh & temuan loot sederhana di asteroid |

### B. Facilities & Building (`Assets/_Project/Prefabs/Facilities/`) — 9 Prefab (2 Reuse, 7 Baru)
| Prefab | Status | Footprint | Komponen Kunci & Catatan |
| :--- | :-: | :-: | :--- |
| `PowerTerminal_Console.prefab` | **Reuse** | Predefined | Akses cepat *Physical Monitor* ke UI Power & Market |
| `HoloTable_Station.prefab` | **Reuse** | Predefined | Meja holo visualisasi status zona & ancaman asteroid |
| `Facility_PowerGenerator.prefab` | **Baru** | `2×2` *(Core)* | `PowerGenerator`, `FacilityInstance`, `RepairableTarget` (Binary State: `Operational`/`Damaged`, durasi repair lebih lama dari drill) |
| `Facility_CentralStorage.prefab` | **Baru** | `2×2` *(Core)* | `CentralStorageAnchor`, `FacilityInstance` (titik target pencurian *Space Pirates*) |
| `Facility_MiningDrill_Standard.prefab` | **Baru** | `1×1` | `MiningFacility`, `FacilityInstance`, `RepairableTarget` (durasi repair 10s, biaya `1×`, rate `1×`) |
| `Facility_MiningDrill_Large.prefab` | **Baru** | `2×2` | `MiningFacility`, `FacilityInstance`, `RepairableTarget` (durasi repair 10s, biaya `2×`, rate `2×`) |
| `Facility_ExcavationMachine.prefab` | **Baru** | `2×2` *(Portable)* | `ExcavationMachineVisual`, `PowerConsumer` (1 mesin aktif, *Instant Relocation* setelah selesai) |
| `Facility_DefenseTurret_Basic.prefab` | **Baru** | `1×1` | `DefenseTurret`, `FacilityInstance`, `PowerConsumer` (auto-target musuh darat terdekat) |
| `Facility_PlacementGhost.prefab` | **Baru** | Dinamis | Preview hologram hijau/merah + indikator validasi rotasi 90° |

### C. Asteroid & Expansion Zones (`Assets/_Project/Prefabs/Zones/`) — 5 Prefab (1 Reuse, 4 Baru)
| Prefab | Status | Ukuran / Slot Mining | Catatan |
| :--- | :-: | :-: | :--- |
| `HighPoly_Asteroid_Center.prefab` | **Reuse** | — | Mesh asteroid utama (`fbx.prefab` — Git LFS + shader `AsteroidSpaceSurface`) |
| `Zone_00_CoreHub.prefab` | **Baru** | Core Hub *(Terbuka Awal)* | `ExpansionZone`, `GridPlane`, `FixedRespawnPoint`, Surface Landing Pad (akses pesawat opsional) |
| `Zone_01_SurfaceSmall.prefab` | **Baru** | **Small** (`6×6`, max **2** drill) | Area permukaan berbatu + node deposit kosmetik + penghalang excavation |
| `Zone_02_UndergroundMed.prefab` | **Baru** | **Medium** (`8×8`, max **4** drill) | Area bawah tanah terhubung pintu/ramp/lift dari Core Hub |
| `Zone_03_DeepCoreLarge.prefab` | **Baru** | **Large** (`10×10`, max **6** drill) | Zona ekspansi besar untuk produksi skala tinggi & raid lanjutan |

### D. Ground Enemies — Space Pirates (`Assets/_Project/Prefabs/Enemies/`) — 3 Prefab (0 Reuse, 3 Baru)
| Prefab | Status | Komponen Kunci | Catatan |
| :--- | :-: | :--- | :--- |
| `Enemy_PirateRaider_Basic.prefab` | **Baru** | `NavMeshAgent`, `BehaviorGraphAgent (PirateRaider_BT)`, `GroundEnemyAI`, `IDamageable`, `Collider` | Unit dasar: menyerang pemain/drill/mencuri `Raw Minerals` |
| `Enemy_PirateCaptain_MiniBoss.prefab` | **Baru** | `NavMeshAgent`, `BehaviorGraphAgent (PirateMiniBoss_BT)`, `GroundEnemyAI`, `IDamageable`, `Collider` | Unit kuat: HP tinggi, bisa merusak generator/menghancurkan fasilitas |
| `Enemy_DropBeacon_Spawner.prefab` | **Baru** | `DropBeaconVFX`, `Collider` | Penanda titik masuk raid *Space Pirates* (termasuk mode *Surprise*) |

### E. Space Combat Optional Module (`Assets/_Project/Prefabs/Ships/`) — 3 Prefab (3 Reuse, 0 Baru)
| Prefab | Status | Catatan |
| :--- | :-: | :--- |
| `StarSparrow21_Player.prefab` | **Reuse** | Pesawat pemain opsional di Surface Landing Pad (`SpaceshipController`) |
| `StarSparrow29_Ally.prefab` | **Reuse** | Wingman sekutu orbit (`SpaceshipNPC` + `AllySpaceship_BT`) |
| `StarSparrow17_Enemy.prefab` | **Reuse** | Musuh orbit opsional (`EnemySpaceship` + `EnemySpaceship_BT`) |

### F. VFX & World Feedback (`Assets/_Project/Prefabs/VFX/`) — 4 Prefab (0 Reuse, 4 Baru)
| Prefab | Status | Catatan |
| :--- | :-: | :--- |
| `VFX_FacilitySmokeLoop.prefab` | **Baru** | Asap kontinu selama fasilitas `Damaged` (GDD §5.5) |
| `VFX_FacilitySparksPeriodic.prefab` | **Baru** | Percikan listrik berkala selama fasilitas `Damaged` (GDD §5.5) |
| `VFX_ExcavationDustBeam.prefab` | **Baru** | Visual aktif saat `ExcavationMachine` bekerja (pause saat mati listrik) |
| `VFX_TurretLaserTracer.prefab` | **Baru** | Proyektil visual untuk `DefenseTurret_Basic` |

### G. UI Prefabs (`Assets/_Project/Prefabs/UI/`) — 4 Prefab (0 Reuse, 4 Baru)
| Prefab | Status | Catatan |
| :--- | :-: | :--- |
| `UI_ManagementConsoleCanvas.prefab` | **Baru** | Canvas tabbed: **Overview**, **Market**, **Power**, **Build**, **Upgrades**, **Loadout** (memakai `SpaceUITheme`) |
| `UI_FacilityRowItem.prefab` | **Baru** | Baris overview fasilitas: Rate, Power, Priority dropdown, State `Damaged`, **% + Progress Bar Repair** |
| `UI_LoadoutSlotItem.prefab` | **Baru** | Kartu senjata/equipment untuk *Dynamic Loadout* & beli pakai Credits |
| `UI_ConfirmDemolitionModal.prefab` | **Baru** | Modal **Confirmation Only** sebelum *Demolition* (menampilkan estimasi refund 50% Floor) |

> **Total Prefab MVP:** **`33` Prefab** (`8` Reuse + `25` Baru)

---

## 6. Spesifikasi Teknis Sistem Inti

### 6.1 Mining, Storage, & Economy (`SpaceDorr.Mining` & `SpaceDorr.Core`)
- **Direct-to-Storage:** `MiningManager` menghitung `effectiveRate` setiap fasilitas `Operational` yang mendapat daya (`IsPowered == true` dan tidak sedang `Upgrading`), lalu langsung menambah `CentralStorage.CurrentMinerals`. Tidak ada conveyor atau local storage pada MVP.
- **Full Storage (`Global Stop` + `Automatic Resume`):**
  - Saat `CurrentMinerals >= MaxCapacity`, `CentralStorage` memicu `OnStorageFullStateChanged(true)` → seluruh `MiningFacility` berhenti serentak.
  - Begitu ruang kembali tersedia (penjualan atau upgrade kapasitas), `OnStorageFullStateChanged(false)` → seluruh fasilitas otomatis melanjutkan produksi tanpa klik manual.
- **Manual Selling + Reserved Stock + Fixed Price:**
  - `SellableAmount = Mathf.Max(0, CurrentMinerals - ReservedStock)`.
  - Jika `SellableAmount <= 0`, tombol jual nonaktif.
  - `CreditsEarned = requestedAmount * economyConfig.rawMineralSellPrice`.
- **Catatan `Fixed Capacity` & `Infinite Deposit` (GDD §3.5):**
  - Di kode, `ExpansionZoneConfigSO.maxMiningFacilitySlots` (`Small: 2`, `Medium: 4`, `Large: 6`) dan `gridDimensions` adalah batas kapasitas tetap zona, sedangkan deposit mineral **tidak berkurang** saat ditambang (`Infinite Deposit`). Field `zoneDepositCapacityLabel` disiapkan untuk informasi desain/balancing masa depan tanpa membatasi ekstraksi.
- **Hybrid Upgrade:**
  - `EffectiveRate = BaseRate * (1 + GlobalTechRateBonus) * (1 + IndividualLevelBonus)`.
  - `Standard` (`1×1`, cost `X`, rate `X`) dan `Large` (`2×2`, cost `2X`, rate `2X`) berbagi batas maksimum level *Individual* yang sama.

### 6.2 Automated Excavation (`SpaceDorr.Building.ExcavationManager`)
- **One Active Machine + Portable + Instant Relocation:** Hanya menyimpan satu `ActiveExcavationJob` pada satu waktu. Setelah selesai (`Progress >= 1`), mesin bebas langsung dipindahkan secara instan ke zona `Locked` berikutnya tanpa biaya atau cooldown.
- **Power Failure (`Pause & Resume`):** Saat `IsPowered == false` (kurang prioritas atau Generator `Damaged`), timer berhenti tanpa mengurangi `progress01` dan tanpa biaya ulang. Otomatis lanjut saat daya kembali.
- **Cancel Linear Refund (Floor):**
  ```csharp
  public static int CalculateLinearRefund(int baseCost, float progress01, float refundRate = 0.75f)
  {
      float clamped = Mathf.Clamp01(progress01);
      return Mathf.FloorToInt(baseCost * (1f - clamped) * refundRate);
  }
  ```

### 6.3 Universal Grid Building, Conversion & Demolition (`SpaceDorr.Building`)
- **Single-Zone Universal Grid:** Setiap `ExpansionZone` memiliki `GridCellData[width, height]`. Seluruh fasilitas wajib berada di dalam **1** zona berstatus `Unlocked`. Tidak boleh lintas batas zona.
- **Rotasi 90° & Block Placement:** Hanya mendukung orientasi `0°`, `90°`, `180°`, `270°`. Validasi `CanPlace(zone, origin, rotatedFootprint)` memblokir penempatan jika ada sel di luar batas atau terisi, atau bila jumlah `MiningFacility` sudah mencapai `maxMiningFacilitySlots`.
- **Konversi `Standard → Large`:**
  - Membutuhkan footprint `2×2` kosong (jika terhalang, pemain harus memindahkan objek secara manual — tanpa auto-relocation).
  - Durasi tetap **120 detik (`2 menit`)**; produksi berhenti selama upgrade.
  - Tidak bisa di-downgrade ke `Standard` dan tidak bisa di-demolish selama upgrade aktif.
  - Pembatalan upgrade mengembalikan `Floor(UpgradeCost * (1 - Progress) * 0.75f)`.
- **Demolition:**
  - `Confirmation Only` via `UI_ConfirmDemolitionModal`, gratis, tersedia kapan saja selama fasilitas **tidak** sedang upgrade.
  - `Instant Grid Release` + `Immediate Production Loss`.
  - **Aturan Separate Refund (anti refund ganda):**
    - `Large` dibangun langsung → `Floor(LargeBuildCost * 0.50f)`.
    - `Large` hasil upgrade selesai → `Floor((StandardBuildCost + ConversionCost) * 0.50f)`.
    - `Standard` setelah **membatalkan** upgrade → hanya `Floor(StandardBuildCost * 0.50f)` (karena biaya upgrade sudah diproses di refund pembatalan).

### 6.4 Power Grid (`SpaceDorr.Power.PowerGridManager`)
- **Centralized Power:** 1 `PowerGenerator` utama; kapasitas ditingkatkan melalui `Upgrade_PowerGeneratorCapacity` (tidak membangun generator kedua di MVP).
- **Priority-based Allocation & Immediate Shutdown:**
  ```csharp
  // Urutan alokasi: Critical -> High -> Normal (urut waktu pemasangan sebagai tie-breaker)
  // Jika remainingPower >= consumer.PowerDraw -> SetPowered(true), remainingPower -= draw
  // Else -> SetPowered(false) -> Immediate Shutdown (tanpa grace period)
  ```
- **Binary State Generator:** `Operational` atau `Damaged` (hanya akibat *Attack Damage*, bukan karena overload). Saat `Damaged`, terjadi **Total Power Failure** hingga diperbaiki secara manual lewat FPS.

### 6.5 Maintenance & Manual Repair
- **Binary Damage State:** `Operational` atau `Damaged` (tanpa HP bertingkat untuk fasilitas produksi/generator di MVP).
- **Manual FPS Repair:** Pemain mendekat & menahan `[E]`. Gratis, *interruptible* (bebas lepas tombol atau kena serangan musuh), **`Progress Preserved`**. Durasi tetap `10s` untuk semua `MiningFacility`, lebih lama untuk `PowerGenerator` (mis. `20s` baseline awal).
- **Feedback:**
  - Dunia 3D: `VFX_FacilitySmokeLoop` (kontinu) + `VFX_FacilitySparksPeriodic` (berkala) + SFX berkala (berhenti saat `Operational`).
  - UI: **Status `Damaged` + Persentase + Progress Bar hanya di Management UI** (tidak ada indicator kerusakan pop-up di HUD saat mendekati fasilitas).

### 6.6 Ground Enemy AI & Threat Director (`SpaceDorr.Threats` + `Unity Behavior`)
- **Threat Director:** Mengevaluasi jadwal hibrida (`Time Interval` + `Progression Score` dari Credits/Zona/Fasilitas + `Random Eligible Encounter`), maksimal 1 ancaman besar aktif diikuti *recovery cooldown*.
- **AI Darat (`com.unity.behavior` + `NavMeshAgent`):**
  - `PirateRaider_BT.asset` & `PirateMiniBoss_BT.asset` memakai custom node di `Scripts/AI/BehaviorNodes/Ground/` (global namespace):
    - `SyncGroundPirateSensorsAction`
    - `SelectPriorityTargetAction` *(membobot `PowerGenerator`, `CentralStorage`, `MiningFacility`, `Turret`, `Player`)*
    - `MoveAndAttackTargetAction` *(NavMesh pathing + attack)*
    - `StealMineralsAction` *(ambil dari `CentralStorage` lalu menuju titik retreat)*
    - `RetreatToDropBeaconAction` *(untuk kondisi `SurviveUntilRetreat`)*
- **Hybrid Resolution:** Mendukung `EliminateAll`, `SurviveUntilRetreat`, dan `ObjectiveBased`.

### 6.7 Combat, Death/Respawn, Dynamic Loadout & Modul Pesawat Opsional
- **Player Death & Respawn:** Kematian **tidak** mengakhiri sesi; ancaman tetap berjalan. Respawn di `FixedRespawnPoint` (di `Zone_00_CoreHub`) dengan **Temporary Respawn Protection** dan **Hybrid Death Penalty** (potongan ringan Credits/Minerals sesuai `EconomyConfigSO`).
- **Dynamic Loadout:** Pemain bebas mengganti senjata/equipment kapan saja (termasuk saat bertempur) melalui hotkey `1/2/3` atau tab **Loadout** di Management UI.
- **Hybrid Acquisition:** Equipment bisa dibeli dengan Credits atau didapat dari `LootTableSO` (drop Space Pirates / loot crate di zona asteroid yang sudah terbuka).
- **Space Combat Opsional:** Interaksi dengan konsol *Surface Landing Pad* di `Zone_00_CoreHub` memanggil `SpaceshipController.SetPilotingMode(true)` — mempertahankan penuh pengalaman terbang, gravitasi asteroid, Overdrive NOS, dan dogfight tanpa menghambat core loop MVP.

### 6.8 Arsitektur Save/Load (JSON)
- DTO serializable `CompanySaveData` (`JsonUtility.ToJson(..., true)`) disimpan ke `Application.persistentDataPath/saves/slot_0.json`:
  - `credits`, `rawMinerals`, `reservedStock`, `unlockedZoneIds[]`
  - `activeExcavation` (`zoneId`, `progress01`)
  - `placedFacilities[]` (`instanceId`, `facilityId`, `zoneId`, `gridPos`, `rotationSteps`, `state`, `repairProgress01`, `upgradeLevel`, `conversionProgress01`, `powerPriority`, `totalConstructionCost`, `hasBuiltAsUpgrade`)
  - `globalTechLevels[]`, `unlockedWeaponIds[]`, `unlockedEquipmentIds[]`, `equippedWeaponId`, `threatDirectorState`

---

## 7. Saran Urutan Pengerjaan (Roadmap 6 Fase — Mulai dari Mana Dulu!)

Jangan membangun UI cantik, model 3D final, atau AI kompleks di hari pertama. Ikuti urutan **vertical slice** di bawah ini supaya di setiap akhir fase, game sudah bisa dimainkan dan diuji:

| Fase | Fokus Utama | Output & Kriteria Selesai |
| :-: | :--- | :--- |
| **Phase 0** *(Mulai di sini!)* | **Fondasi Data & Kontrak Core** | Buat 11 class `ScriptableObject` (tahap awal cukup `EconomyConfigSO`, `FacilityDefinitionSO`, `ExpansionZoneConfigSO`, `UpgradeTrackSO`) + `GameEvents` v2 + `EconomyManager` + `CentralStorage` + `PowerGridManager`. **Belum butuh art 3D final — cukup angka & unit test / Debug HUD.** |
| **Phase 1** | **Greybox Core Loop (Mining → Sell → Power)** | Buat greybox `Zone_00_CoreHub` dengan 1 `PowerGenerator`, 1 `CentralStorage`, 1 `MiningDrill_Standard`, dan 1 `PowerTerminal_Console`. Pastikan **Raw Minerals bertambah → Stop saat penuh → Jual di atas Reserved Stock → Dapat Credits → Upgrade Storage/Generator berfungsi.** |
| **Phase 2** | **Universal Grid Building, Excavation & Demolition** | Implementasikan `GridBuildingManager` (1×1 & 2×2, rotasi 90°, validasi block placement), `ExcavationManager` (`Credits+Time`, pause saat mati listrik, cancel 75% linear refund, instant relocation), konversi `Standard → Large` (`120s`), dan `Demolition` (50% Floor + *separate refund*). Uji dengan 1 zona ekspansi `Small` + 1 `Medium`. |
| **Phase 3** | **FPS Repair & Minimal Combat MVP (Space Pirates)** | Bake **NavMesh** di area asteroid. Buat `RepairableTarget` (hold `[E]`, 10s drill / lebih lama generator, `Smoke`+`Sparks`+SFX, *progress preserved*, *UI only in Management UI*). Buat `Enemy_PirateRaider_Basic` + `PirateRaider_BT` + `ThreatDirector` dasar + `PlayerDeathRespawn` (respawn + proteksi sementara). Uji dulu di `Gym_FPSCombat` lalu masuk ke `GamePlay`! |
| **Phase 4** | **Konten MVP Lengkap & Management UI** | Tambah `Enemy_PirateCaptain_MiniBoss` + `PirateMiniBoss_BT`, 2 senjata tambahan (`MiningPulseShotgun`, `ArcMarksmanRifle`) untuk **Dynamic Loadout**, `LootTableSO` + `LootPickup_Crate`, `DefenseTurret_Basic`, dan satukan seluruh panel ke `UI_ManagementConsoleCanvas` (`SpaceUITheme`). |
| **Phase 5** | **Integrasi Space Combat Opsional, Save/Load & Validasi MVP** | Pasang *Surface Landing Pad* untuk akses opsional ke `StarSparrow21`, implementasikan `SaveLoadManager` (JSON), dan jalankan checklist validasi **7 Kriteria MVP (GDD §12.4)** end-to-end. |

### Langkah Pertama Konkret Hari Ini
Mulailah dari **Phase 0**:
1. Buat folder `Assets/_Project/Scripts/Mining/`, `Power/`, `Building/`, `Threats/`, `Progression/` dan `Assets/_Project/Data/`.
2. Tulis `EconomyConfigSO.cs`, `FacilityDefinitionSO.cs`, `ExpansionZoneConfigSO.cs`, `EconomyManager.cs`, dan `CentralStorage.cs`.
3. Perluas `GameEvents.cs` dengan event `OnCreditsChanged`, `OnMineralsChanged`, `OnStorageFullStateChanged`, dan `OnPowerGridUpdated`.
