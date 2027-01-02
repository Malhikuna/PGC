# Space Dorr — Command & Output Log

Log ringkas setiap perintah pengguna dan hasil pengerjaannya.

| Tanggal | Perintah | Output |
| :--- | :--- | :--- |
| 2027-01-02 | Riset efek visual *Lethal Company*, fix bug ghost merah Build Mode, fix UI tab `RIGS` overlap, tambah popup konfirmasi semua beli/upgrade, dan buat log `.md`. | Riset *Lethal Company* selesai & shader `SpaceDorr_RetroCrispPost.shader` + menu URP `RetroCrispVisualsSetupEditor.cs` dibuat; bug ghost merah di `GridBuildingManager.cs` diperbaiki; `CreateIconTextButton` & layout tab `RIGS` diperbaiki; modal konfirmasi `YES/NO` diperluas ke semua aksi beli/upgrade/excavation/demolish di terminal CRT; `CommandLog.md` dibuat. |
| 2027-01-02 | Ghost model transparan, garis grid tipis saat Build Mode, label drill lebih tinggi, gizmo/prefab muzzle senjata, dan uraian Phase 2. | `GridBuildingManager.cs` diperbarui ke ghost model 3D hologram transparan + footprint pad + tinggi label otomatis (`Renderer.bounds.max.y`); `BuildZoneGrid.cs` ditambah overlay grid tipis transparan saat Build Mode; `ThirdPersonCamera.Weapon.cs` ditambah Gizmo muzzle & respek `FPS_MuzzlePoint` prefab. |
| 2027-01-02 | Tanya cara mengatur posisi keluarnya proyektil senjata. | Penjelasan langkah-langkah mengatur `Fps Muzzle Local Offset` di `Main Camera` (`ThirdPersonCamera`) dengan Gizmo bola merah, atau mengatur child `FPS_MuzzlePoint` di `AlienPlasmaCarbine.prefab` / slot `Fps Custom Muzzle Point`. |
| 2027-01-02 | Cek rekaman proyektil menembus senjata, uraikan fitur Phase 2, commit/push & merge ke `main`. | `FPS_MuzzlePoint` di `AlienPlasmaCarbine.prefab` & default `m_fpsMuzzleLocalOffset` diperbaiki dari `z: -0.516` ke `(0, 0.02, 0.56)`; ringkasan fitur Phase 2 disampaikan; branch `feat/phase-2-grid-building-excavation` di-commit, di-push, dan di-merge ke `main`. |
