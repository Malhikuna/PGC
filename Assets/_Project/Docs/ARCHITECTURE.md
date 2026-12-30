# Arsitektur Project — Space Dorr! (Unity 6)

Dokumen ini menjadi peta singkat arsitektur folder, namespace, komunikasi event, dan konvensi penulisan kode di project **Space Dorr!**.

---

## 1. Struktur Folder (`Assets/`)

```text
Assets/
├── _Project/                 # Seluruh aset & kode milik game Space Dorr!
│   ├── AI/                   # Asset Unity Behavior Graph (EnemySpaceship_BT, AllySpaceship_BT)
│   ├── Art/                  # Model 3D kustom, material, tekstur, environment, planet
│   │   ├── Environment/
│   │   ├── Models/           # AsteroidMiningOutpost & AlienPlasmaCarbine (.blend/.fbx/.prefab)
│   │   └── Planets/
│   ├── Audio/                # SFX blaster, ledakan cartoonish, afterburner, & ambience
│   ├── Docs/                 # Dokumentasi project & gambar referensi
│   ├── Editor/               # Tool Editor modular (SpaceDorr.Editor)
│   ├── Input/                # Konfigurasi Input System
│   ├── Scenes/               # MainMenu.unity & GamePlay.unity
│   ├── Scripts/              # Seluruh skrip runtime C#
│   │   ├── AI/BehaviorNodes/ # Custom node Unity Behavior (global namespace — wajib)
│   │   ├── Combat/           # Laser, tracer, scorch mark, ledakan anime, overdrive VFX
│   │   ├── Core/             # GameManager, AudioManager, MainMenuManager, GameEvents
│   │   ├── Environment/      # HoloTable, PowerTerminal, SmartAutoDoor, Backdrop, AlertLight
│   │   ├── Player/           # MovementInput, ThirdPersonCamera, CharacterSkinController
│   │   ├── Spaceship/        # SpaceshipController, EnemySpaceship, SpaceshipNPC, Gravity, Boundary
│   │   └── UI/               # SpaceUITheme & PowerTerminalUI
│   ├── Settings/             # Asset pipeline URP & Volume
│   └── Shaders/              # Shader HLSL/URP kustom (Asteroid, Skybox, Toon Explosion, Particles)
├── TextMesh Pro/             # Aset bawaan TMP
└── ThirdParty/               # Aset pihak ketiga (Creepy_Cat, Jammo, OlegWER, SlimUI, StarSparrow)
```

---

## 2. Pembagian Namespace

| Namespace | Lokasi Folder | Tanggung Jawab |
| :--- | :--- | :--- |
| `SpaceDorr.Core` | `Scripts/Core/` | Orkestrasi game, wave, scrap, audio, main menu, & bus event `GameEvents` |
| `SpaceDorr.Player` | `Scripts/Player/` | Pergerakan karakter (1st/3rd person), kamera ganda, senjata FPS, skin |
| `SpaceDorr.Spaceship` | `Scripts/Spaceship/` | Kendali pesawat pemain, AI musuh & sekutu, gravitasi sferis asteroid, batas arena |
| `SpaceDorr.Combat` | `Scripts/Combat/` | Proyektil laser, beam senjata alien, ledakan cel-shaded, VFX overdrive & tekstur |
| `SpaceDorr.Environment` | `Scripts/Environment/` | Smart environment stasiun (pintu otomatis, terminal, holotable, lampu siaga, backdrop) |
| `SpaceDorr.UI` | `Scripts/UI/` | Tema desain UI terpadu (`SpaceUITheme`) & modal Power Terminal |
| `SpaceDorr.Editor` | `Editor/` | Tool otomatisasi Editor (`Tools → Space Dorr` & `Tools → Asteroid`) |
| *(Global)* | `Scripts/AI/BehaviorNodes/` | **Sengaja global** agar serialisasi `RuntimeTypeString` di `.asset` Behavior Graph tidak putus |

---

## 3. Alur Komunikasi Sistem (`GameEvents`)

```mermaid
flowchart LR
    GM["GameManager (Core)"] -->|RaiseWaveStarted / Cleared| EV["GameEvents Bus"]
    GM -->|RaiseScrapChanged| EV
    GM -->|RaiseStationHealthChanged| EV
    GM -->|RaiseGameOver| EV
    SC["SpaceshipController (Spaceship)"] -->|RaisePilotingModeChanged| EV

    EV -->|OnPilotingModeChanged| AM["AudioManager (Core)"]
    EV -->|OnScrapChanged| PT["PowerTerminalUI (UI)"]

    BT_E["EnemySpaceship_BT"] -->|Motor & Sensor| ES["EnemySpaceship"]
    BT_A["AllySpaceship_BT"] -->|Motor & Sensor| SN["SpaceshipNPC"]
```

---

## 4. Konvensi Penulisan Kode (Unity 6 Standard)

- **Instance field `private`:** `m_camelCase` (ditambah `[SerializeField]` dan `[FormerlySerializedAs("namaLama")]` jika sebelumnya `public`, agar nilai Inspector tidak pernah ter-reset).
- **Static field:** `s_camelCase`.
- **Constant (`const`):** `k_PascalCase`.
- **Public property / method:** `PascalCase`.
- **Kelas besar:** Dipecah dengan `partial class` berdasarkan tanggung jawab (mis. `.CombatAI.cs`, `.Visuals.cs`, `.HUD.cs`, `.Layers.cs`, `.Animation.cs`).
- **Komentar XML:** Ringkas dalam Bahasa Indonesia pada class dan method utama.

---

## 5. Menu Otomatisasi Unity Editor

Semua menu berada di **`Tools →`** (diimplementasikan di `Assets/_Project/Editor/`):
- `Tools → Asteroid → Fix Material and Setup Isolated Lighting (URP)` (`AsteroidSetupEditor.cs`)
- `Tools → Space Dorr → Apply AAA No Man's Sky Space Backdrop` / Skybox switcher (`SpaceSkyboxEditor.cs`)
- `Tools → Space Dorr → Setup Mining Outpost Materials and Prefab` (`PrefabSetupEditor.cs`)
- `Tools → Space Dorr → Weapons → Rebuild Alien Plasma Carbine URP Prefab` (`PrefabSetupEditor.cs`)
- `Tools → Space Dorr → AI → Attach Enemy / Ally Behavior Graph` (`BehaviorGraphToolsEditor.cs`)
- `Tools → Space Dorr → Scene → Organize GamePlay Hierarchy` (`SceneHierarchyToolsEditor.cs`)
- `Tools → Setup Main Menu Scene` (`MainMenuSetupEditor.cs`)
