# Arsitektur Skrip Space Dorr!

Dokumen ini merangkum struktur namespace, pemecahan file *partial class*, konvensi penamaan Unity 6, dan alur komunikasi antar sistem utama di dalam `Assets/_Project/Scripts/`.

## 1. Konvensi Kode (Unity 6 Style Guide)

- **Namespace:** Mengikuti domain folder (`SpaceDorr.Core`, `SpaceDorr.Player`, `SpaceDorr.Spaceship`, `SpaceDorr.Combat`). Tetap berada di `Assembly-CSharp` (tanpa `.asmdef`) agar transisi ringan dan kompatibel dengan aset pihak ketiga.
- **Penamaan field:**
  - `m_camelCase` untuk *private* dan `[SerializeField]` instance field.
  - `s_camelCase` untuk *static* field.
  - `k_PascalCase` untuk konstanta (`const`).
- **Migrasi Serialisasi Aman:** Seluruh field serialized yang di-rename menggunakan `[FormerlySerializedAs("namaLama")]` (`UnityEngine.Serialization`) agar referensi dan nilai Inspector di scene tetap utuh.
- **Kompatibilitas Pemanggil:** Akses eksternal dipertahankan melalui *public property* dengan nama asli sehingga skrip lain dan node Behavior Graph tidak rusak.
- **Urutan Member (*Newspaper Metaphor*):** Konstanta → Serialized Fields → Private Fields → Properties → Events → Unity Lifecycle → Public API → Private Helpers.
- **Dokumentasi:** XML `<summary>` dan komentar alasan (*why*) ditulis dalam Bahasa Indonesia.

> [!IMPORTANT]
> Setelah membuka proyek di Unity Editor dan kompilasi selesai, buka lalu simpan (`Ctrl+S`) scene `MainMenu.unity` dan `GamePlay.unity`. Hal ini penting agar Unity mem-permanenkan nama field baru `m_*` hasil migrasi `[FormerlySerializedAs]` di file scene.

---

## 2. Peta Namespace & File Hasil Refactor

| Domain / Namespace | File Utama (GUID `.meta` Asli Terjaga) | File Pecahan / Partial | Tanggung Jawab |
| :--- | :--- | :--- | :--- |
| **`SpaceDorr.Core`** | `Scripts/Core/GameManager.cs` | `GameManager.Waves.cs`, `GameManager.HUD.cs`, `GameManager.Menus.cs` | Loop misi, ekonomi Scrap, HP stasiun, wave & jumpspace spawn, HUD gameplay, serta menu Pause & Game Over. |
| **`SpaceDorr.Core`** | `Scripts/Core/MainMenuManager.cs` | `MainMenuManager.SceneShowcase.cs`, `MainMenuManager.UI.cs` | Lifecycle Main Menu, navigasi keyboard/gamepad, skybox/kamera/showcase pesawat 3D, audio menu, dan modal UI. |
| **`SpaceDorr.Core`** | `Scripts/Core/AudioManager.cs` | `AudioManager.Playback.cs` | Pengaturan mode audio stasiun/pesawat, ducking ambience, dan pemutaran SFX non-repetitif. |
| **`SpaceDorr.Player`** | `Scripts/Player/ThirdPersonCamera.cs` | `ThirdPersonCamera.FirstPerson.cs`, `ThirdPersonCamera.Weapon.cs`, `ThirdPersonCamera.Spaceship.cs` | Kamera FPS interior stasiun, senjata & muzzle offset manual, kamera kejar pesawat, orbit legacy, dan sinematik kehancuran. |
| **`SpaceDorr.Spaceship`** | `Scripts/Spaceship/SpaceshipController.cs` | `SpaceshipController.Flight.cs`, `SpaceshipController.Combat.cs`, `SpaceshipController.VisualsAndHUD.cs` | Kontrol penerbangan pesawat, overdrive, tembakan & lock-on, sistem upgrade, serta HUD telemetri bawah & VFX thruster. |
| **`SpaceDorr.Spaceship`** | `Scripts/Spaceship/EnemySpaceship.cs` | `EnemySpaceship.CombatAI.cs`, `EnemySpaceship.Visuals.cs` | State musuh & jumpspace, integrasi Behavior Graph/utility target, manuver evade, serta visual/material & efek kerusakan. |
| **`SpaceDorr.Combat`** | `Scripts/Combat/SpaceshipExplosion.cs` | `SpaceshipVFXTextures.cs`, `SpaceshipOverdriveVFX.cs` | Ledakan pesawat cel-shaded anime, generator tekstur VFX prosedural, dan efek overdrive boost. |
| **`SpaceDorr.Combat`** | `Scripts/Combat/AlienLaserBeamVFX.cs` | `AlienLaserImpactLight.cs`, `AlienLaserTracerBolt.cs`, `AlienLaserScorchMark.cs`, `AlienMuzzleFlashVFX.cs` | Beam laser alien, cahaya impak, tracer bolt, scorch mark, dan muzzle flash terpisah (1 class per file). |

---

## 3. Diagram Alur Komunikasi Sistem

```mermaid
flowchart LR
    Core["SpaceDorr.Core\n(GameManager, MainMenuManager, AudioManager)"]
    Player["SpaceDorr.Player\n(ThirdPersonCamera, MovementInput)"]
    Ship["SpaceDorr.Spaceship\n(SpaceshipController, EnemySpaceship, SpaceshipNPC)"]
    Combat["SpaceDorr.Combat\n(SpaceshipExplosion, AlienLaserBeamVFX, LaserBolt)"]
    EnvUI["Environment & UI (Global)\n(PowerTerminal, HoloTable, SpaceUITheme, BattleAreaBoundary)"]
    AI["Unity.Behavior Nodes\n(AttackRunAndFire, EvadeManeuver, dll.)"]

    Core --> Ship
    Core --> Player
    Core --> Combat
    Core --> EnvUI
    Player --> Core
    Player --> Ship
    Player --> Combat
    Ship --> Core
    Ship --> Player
    Ship --> Combat
    Ship --> EnvUI
    Combat --> Core
    Combat --> Player
    EnvUI --> Core
    EnvUI --> Ship
    AI --> Ship
```

---

## 4. Panduan Menambah Fitur Baru

- **Menambah logika wave atau reward baru:** edit `GameManager.Waves.cs` (atau konstanta/field di `GameManager.cs`).
- **Mengubah tampilan HUD gameplay:** edit `GameManager.HUD.cs` atau `SpaceshipController.VisualsAndHUD.cs`.
- **Menambah modal menu Pause/Game Over:** edit `GameManager.Menus.cs`.
- **Menyesuaikan offset muzzle senjata FPS:** ubah `m_fpsMuzzleLocalOffset` atau `m_fpsCustomMuzzlePoint` di Inspector komponen `ThirdPersonCamera` (terimplementasi di `ThirdPersonCamera.Weapon.cs`).
- **Menambah efek VFX tempur baru:** buat 1 class per file di `Assets/_Project/Scripts/Combat/` dengan `namespace SpaceDorr.Combat`.
- **Menjaga `.meta` Unity:** saat memindahkan atau memecah skrip yang sudah terpasang di scene/prefab, selalu pertahankan nama file utama beserta `.meta` aslinya.
