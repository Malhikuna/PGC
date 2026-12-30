# Space Dorr! - Game Design Document (GDD)
**Versi Dokumen:** 1.0 (Living Document)  
**Terakhir Diperbarui:** 25 Oktober 2026  
**Tim Pengembang:** Hikmal Maulana (Lead Game Developer, Game Programmer & Level Designer)

---

## 1. Executive Summary (Ringkasan Eksekutif)
* **Elevator Pitch / Logline:**  
  *Space Dorr!* adalah game aksi 3D sci-fi hibrida yang menggabungkan eksplorasi orang ketiga di dalam stasiun asteroid dengan pertempuran pesawat tempur (*space dogfight*) berkecepatan tinggi dalam sistem pertahanan gelombang (*wave defense*) otomatis.
* **Genre:**  
  3D Hybrid Space Combat Action & Third-Person Station Hub Exploration.
* **Target Platform:**  
  PC (Windows 10/11 - Standalone).
* **Game Engine:**  
  Unity 2022.3 LTS / Unity 6 (Universal Render Pipeline - URP).
* **Target Audience & Rating:**  
  Remaja hingga Dewasa (13+ / ESRB Teen / PEGI 12) — penggemar game sci-fi, pertarungan armada luar angkasa, dan simulasi taktis.
* **Referensi Game Serupa (Market Reference):**  
  1. **Star Wars: Squadrons / Rogue Squadron:** Sensasi kontrol pesawat tempur, sistem perisai/hull, dan pertempuran arcade ruang angkasa yang dinamis.
  2. **Mass Effect (Normandy Hub System):** Interaksi kru stasiun antar-misi (Commander, Chief Engineer, Wingman) untuk memperoleh upgrade dan wawasan taktis.
  3. **FTL (Faster Than Light) & Tower Defense Hybrid:** Mekanisme pertahanan stasiun terhadap gelombang musuh yang semakin intens dengan kebutuhan alokasi sumber daya.

---

## 2. Design Pillars & Core Loop
### 2.1 Design Pillars (3 Pilar Utama)
1. **Seamless Dual-Mode Continuity:**  
   Peralihan otomatis yang mulus antara penjelajahan karakter di dalam stasiun (mode jalan kaki) dan pertempuran armada di luar angkasa (mode kokpit pesawat) tanpa terputus layar pemuatan (*no loading screen*).
2. **Meaningful Hub & Tactical Preparation:**  
   Interior stasiun bukan sekadar pajangan kosmetik, melainkan pusat persiapan hidup-mati. Interaksi dengan NPC dan *Smart Environment* (upgrade mesin, alokasi generator daya, rekrutmen wingman) berdampak langsung terhadap peluang bertahan hidup saat wave dimulai.
3. **Responsive 6-DoF Space Combat Feel:**  
   Kontrol penerbangan luar angkasa yang lincah dengan inersia ruang hampa (*space drag*), bidikan kuncian (*target locking reticle*), dan kamera cerdas anti-disorientasi yang menjaga fokus pemain tetap tajam.

### 2.2 Core Gameplay Loop
* **Micro Loop (Detik ke Menit - Fase Tempur):**  
  Observasi radar luar angkasa -> Kunci sasaran musuh (*Lock-On*) -> Manuver terbang & tembakkan senjata blaster -> Hindari serangan balik -> Lindungi perisai stasiun -> Hancurkan seluruh skuadron musuh.
* **Macro Loop (Menit ke Jam - Siklus Misi):**  
  Selesaikan pertempuran wave luar angkasa -> Otomatis docking & teleportasi ke stasiun asteroid -> Jelajahi 3 lantai stasiun -> Berinteraksi dengan Chief Engineer (upgrade kapal), Commander (taktik & skip cooldown), dan Wingman -> Atur konsol daya -> Alarm berbunyi -> Lepas landas otomatis ke wave berikutnya yang lebih menantang.

---

## 3. The 3Cs (Character, Camera, Controls) — *Inti Desain 3D*
### 3.1 Character (Karakter & Pesawat Tempur)
Game ini memiliki dua wujud entitas pemain:

#### A. Player Character (Jammo Robot - Mode Stasiun)
* **Metrik Kecepatan:**  
  * Jalan santai (*Walk*): $3.5\text{ m/s}$  
  * Lari (*Sprint*): $6.5\text{ m/s}$  
  * Kecepatan rotasi (*Turn Rate*): Responsif instan dengan penghalusan rotasi slerp $14\text{ rad/s}$.
* **Fisika Lompatan & Vertikalitas:**  
  * Tinggi lompatan maksimal: $1.2\text{ meter}$.  
  * Gravitasi: $-9.81\text{ m/s}^2$ dengan *ground check raycast* berkala ($0.2\text{m}$).  
  * *Coyote Time:* $0.15\text{ detik}$ toleransi lompat di ujung tangga/platform.
* **Collider Karakter:**  
  * Tipe: `CharacterController` (Tinggi $1.8\text{m}$, Radius $0.4\text{m}$).  
  * *Step Offset:* $0.4\text{m}$ (memastikan dapat menaiki tangga stasiun lantai 1, 2, dan 3 tanpa tersangkut).  
  * *Max Slope Angle:* $45^\circ$.

#### B. Spaceship Interceptor (StarSparrow - Mode Tempur Luar Angkasa)
* **Metrik Kecepatan:**  
  * Kecepatan jelajah normal (*Cruise Speed*): $42\text{ m/s}$.  
  * Kecepatan dorongan ekstra (*Boost Speed*): $72\text{ m/s}$.  
  * Kecepatan mundur / rem udara (*Reverse / Airbrake*): $12\text{ m/s}$.  
  * Akselerasi dorongan: $35\text{ m/s}^2$.  
  * Inersia pasif (*Space Drag*): Deselerasi bertahap mendekati diam saat tuas gas dilepas.
* **Manuver & Rotasi (6-DoF Arcade):**  
  * *Pitch Speed:* $78^\circ/\text{s}$.  
  * *Yaw Speed:* $85^\circ/\text{s}$.  
  * *Auto-Leveling Roll Speed:* $4.0^\circ/\text{s}$ (meratakan sayap secara otomatis saat terbang lurus).  
  * *Low-Speed Strafe Factor:* Gerakan meluncur lateral aktif saat kecepatan rendah untuk mempermudah manuver sekitar asteroid.

### 3.2 Camera (Sistem Kamera 3D)
* **Perspektif:**  
  Third-Person Dynamic Camera terintegrasi (berpindah mulus antara *Character Follow* dan *Spaceship Chase*).
* **Field of View (FOV):**  
  * Mode Karakter: Default $50^\circ$, meningkat menjadi $58^\circ$ saat sprint.  
  * Mode Pesawat: Default $50^\circ$, melebar dinamis hingga $66^\circ$ saat manuver *boost speed*.
* **Camera Rig & Damping:**  
  * Jarak karakter (Mode Stasiun): $2.8\text{ meter}$, tinggi pivot kepala $1.2\text{ meter}$.  
  * Jarak pesawat (Mode Terbang): $13.0\text{ meter}$, tinggi pivot $2.0\text{ meter}$ di atas badan kapal, bertambah $+3.6\text{m}$ saat boost.  
  * *Follow Damping:* Smooth damp horizontal ($0.05\text{s}$) dan vertikal ($0.07\text{s}$).  
  * *Lateral G-Force Offset:* Kamera bergeser sedikit ke arah berlawanan saat belokan tajam ($1.6\text{m}$) untuk memberi efek bobot fisik.
* **Camera Collision & Occlusion (Spring-Arm Anti-Clipping):**  
  * Dilengkapi *SphereCast* ($radius = 0.22\text{m}$) terhadap layer dinding dan rintangan.  
  * Jika dinding stasiun menghalangi, kamera otomatis tertarik maju (*pull-in speed* $28\text{ m/s}$) hingga jarak aman minimum $0.45\text{ meter}$, lalu kembali mundur halus saat ruang terbuka.

### 3.3 Controls (Skema Input)
Menggunakan **Unity New Input System** yang mendukung Gamepad & Keyboard/Mouse secara bersamaan:

| Aksi | Keyboard & Mouse | Gamepad (Xbox / Generic) |
| :--- | :--- | :--- |
| **Navigasi / Kemudi** | W, A, S, D | Left Stick |
| **Arah Pandang / Bidik** | Pergerakan Mouse (Delta) | Right Stick |
| **Sprint (Stasiun) / Boost (Pesawat)** | Left Shift | Right Trigger (RT / R2) |
| **Lompat (Stasiun) / Rem Udara (Pesawat)** | Space | Left Trigger (LT / L2) / Tombol A |
| **Tembak Senjata Blaster** | Left Mouse Button | Right Bumper (RB / R1) |
| **Kunci Target (Lock Target)** | Right Mouse Button / Tab | Left Bumper (LB / L1) / R3 |
| **Interaksi NPC & Smart Object** | Tombol E | Tombol X (Square) |
| **Skip Jeda Wave (Intermission)**| Panah Kanan (Right Arrow) | D-Pad Kanan (Right) |
| **Menu Jeda (Pause)** | Escape | Tombol Start / Menu |
| **Debug Skip Wave (Editor Only)** | Tombol K | - |

* **Input Buffering:** Jendela toleransi input interaksi sebesar $0.15\text{ detik}$ untuk mencegah hilangnya penekanan tombol saat animasi transisi berjalan.

---

## 4. Gameplay Mechanics & Systems
### 4.1 Mekanik Utama (Core Mechanics)
1. **Automated Wave-to-Station Transition Loop & 10-Minute Intermission:**  
   * *Trigger:* Selesainya hitungan mundur waktu wave ($120\text{ detik}$) dan hancurnya semua musuh yang tersisa.  
   * *Alur Kerja:* Pesawat pemain otomatis merapat ke hanggar, kecepatan di-reset ke nol, dan karakter pemain diteleportasi kembali ke area *Player Spawner* lantai 3 stasiun.  
   * *Jeda Persiapan Stasiun (10 Menit):* Pemain memiliki waktu istirahat dan eksplorasi hingga $10\text{ menit}$ ($600\text{ detik}$) di dalam stasiun—baik saat pertama kali game dimulai (sebelum Wave 1) maupun di antara setiap wave—untuk berbicara dengan kru, melakukan upgrade kapal, dan merancang pertahanan.
   * *Mekanik Skip Wave Segera:* Pemain tidak wajib menunggu 10 menit penuh. Kapan saja pemain siap, pemain dapat menekan tombol **Panah Kanan (Right Arrow)** atau **D-Pad Kanan** untuk langsung memulai wave berikutnya.
   * *Jeda Peluncuran:* Saat countdown wave habis atau di-skip, mode pesawat aktif terlebih dahulu dengan jeda toleransi (*grace period*) $6\text{ detik}$ lengkap dengan alarm visual sebelum musuh pertama melompat dari jumpspace.
2. **Station Shield & Hull Integrity System:**  
   * Stasiun asteroid memiliki titik daya tahan $5000\text{ HP}$ dengan regenerasi pasif $15\text{ HP/s}$ saat tidak terkena tembakan musuh.  
   * Jika musuh lolos dan menghancurkan stasiun, permainan berakhir (*Game Over: Space Station Destroyed*).
3. **Dynamic Target Locking & Predictive Lead Reticle:**  
   * Pemain dapat mengunci pesawat musuh terdekat dalam radius $350\text{ meter}$.  
   * UI akan memproyeksikan kurung bidik (*reticle bracket*) 3D, informasi jarak numerik (`[145m]`), dan bar HP musuh di atas layar.

### 4.2 Interaksi Objek & Fisika 3D
* **Smart Environment Detection:**  
  * Menggunakan *Trigger Volume* (Sphere/Box Collider dengan flag *IsTrigger*) pada setiap objek interaktif stasiun (radius $2.5\text{m}$ hingga $3.5\text{m}$).  
  * Menampilkan UI prompt melayang *World-Space* `[E] INTERACT` saat pemain berada di dalam zona.
* **Proyektil Blaster Raycasting:**  
  * Setiap tembakan laser bolt bergerak dengan kecepatan $240\text{ m/s}$ menggunakan deteksi sapuan *Continuous Raycast* per-frame untuk menjamin akurasi tinggi tanpa fenomena proyektil menembus objek (*tunneling*).

### 4.3 AI & Karakter Non-Player (NPC)
* **Armada Musuh (StarSparrow17 - Fighter & Bomber):**  
  * *Navigasi:* Sistem kemudi 3D berbasis vektor (*Steering Behaviors*) dengan penghindar tabrakan asteroid (*Predictive Obstacle Avoidance* via 5 arah raycast).  
  * *State Machine:*  
    $$\text{Jumpspace Warp-In} \longrightarrow \text{Patrol/Approach} \longrightarrow \text{Attack Run (Station/Player)} \longrightarrow \text{Disengage/Evade} \longrightarrow \text{Destroyed}$$
* **Sistem Perilaku Kru Stasiun (NPC):**  
  * Dilengkapi komponen *Look-At Head Tracking* yang memutar pandangan secara prosedural menghadap pemain ketika Jammo mendekat dalam radius $4\text{ meter}$.  
  * State Machine NPC: `Idle/Working` $\rightarrow$ `Dialogue Active` $\rightarrow$ `Station Alarm Klaxon (Waspada)`.

---

## 5. World Building & Level Design (Tata Ruang 3D)
### 5.1 World Scale & Metrics (Standar Ukuran Level)
Mengacu pada rasio $1\text{ Unit Unity} = 1\text{ Meter Dunia Nyata}$:
* **Ukuran Asteroid:** Model batuan berkepadatan tinggi (*High-Poly Asteroid*) berdiameter $\approx 200\text{ meter}$ (skala lokal model 198.8 unit).
* **Tinggi Karakter Standar:** $1.8\text{ meter}$.
* **Ukuran Pintu Stasiun:** Tinggi $2.8\text{m} \times$ Lebar $2.4\text{m}$ (lebar ideal agar kamera 3D third-person tidak tersangkut saat melewati pintu).
* **Lebar Koridor Minimum:** $3.5\text{ meter}$ pada koridor lantai 3, $5.0\text{ meter}$ pada aula komando.
* **Tinggi Tiap Lantai Stasiun:** $\approx 4.0\text{ meter}$ antar lantai, dihubungkan dengan tangga modular berundak landai ($step\ height \le 0.2\text{m}$).

### 5.2 Tata Letak Level 3 Lantai (Level Layout)

```
[LANTAI 3: Command & Operations Deck]
┌────────────────────────────────────────────────────────────┬─────────────┐
│  [PLAYER SPAWNER] ─── Koridor Utama ─── [CHIEF ENGINEER]  [DOOR] Tangga   │
│         │                                                  │    ke Lt 2  │
│       [DOOR]                                               └───────┬─────┘
│         │                                                          │
│   [RUANG KOMANDO / BRIDGE] ────────────────────────────────────────┘
│    - Commander NPC                                              
│    - Central Holo-Table (Radar 3D Asteroid & Wave)
│    - Tangga Tengah turun ke Lantai 2
└──────────────────────────────────────────────────────────────────────────┘

[LANTAI 2: Crew Quarters & Tactical Lounge]
┌───────────────────────────────────────────────┬──────────────────────────┐
│  Area Tangga dari Lt 3                        │  [PILOT READY ROOM]      │
│  - Akses Tangga turun ke Lt 1                 │   - Wingman Pilot NPC    │
│  - Terminal Status Misi                       │   - L-Shaped Rest Bay    │
└───────────────────────────────────────────────┴──────────────────────────┘

[LANTAI 1: Core Engineering & Power Generator]
┌──────────────────────────────────────────────────────────────────────────┐
│  - Tangga Akses dari Lantai 2                                             │
│  - Core Power Distribution Terminal (Buff Shield / Damage / Speed)       │
│  - Stasiun Daur Ulang Scrap & Debris                                      │
│  - Jalur Patroli Maintenance Droid                                        │
└──────────────────────────────────────────────────────────────────────────┘
```

### 5.3 Panduan Visual Lingkungan (Environmental Guiding)
* **Smart Sliding Doors:** Pintu geser otomatis dengan lampu strip vertikal: *Merah* (terkunci/siaga tempur) dan *Hijau* (terbuka otomatis saat pemain mendekat).
* **Emergency Klaxon Siren Lighting:**  
  * Kondisi Normal ($> 5\text{s}$ sisa jeda): Pencahayaan ambient stasiun bernuansa biru muda sejuk (*Calm Sci-Fi Cyan*).  
  * Kondisi Siaga ($\le 5\text{s}$ sisa jeda): Seluruh lampu stasiun dan strip tangga berkedip merah pulsa (*Crimson Alert*) diiringi bunyi sirene evakuasi stasiun.

---

## 6. 3D Art, Animation & VFX Pipeline
### 6.1 Arahan Visual (Art Direction)
* **Gaya Visual:** *Semi-Stylized Clean Sci-Fi PBR* — memadukan estetika robot kartun ramah (Jammo) dengan struktur stasiun modular metalik dan batuan asteroid fotorealistik gelap.
* **Palet Warna Utama:**
  * Emas Hangat (*Modern Gold Accent* `#FFAF00`): Elemen UI utama, peringatan misi, dan pencahayaan lampu sorot utama.
  * Cyan Neon (*Modern Cyan Accent* `#00AAFF`): Perisai pelindung, hologram taktis, dan indikator ramah.
  * Merah Crimson (*Modern Crimson Accent* `#FF3D3D`): Peringatan bahaya, musuh terkunci, dan alarm darurat stasiun.

### 6.2 Spesifikasi Teknis Aset 3D (Asset Budgets)
| Kategori Aset | Target Polycount (Tris) | Resolusi Tekstur | Material / Shader |
| :--- | :--- | :--- | :--- |
| **Karakter Pemain (Jammo)** | $12.000 - 18.000$ | $2048 \times 2048$ | URP Lit / Cel-Shading |
| **Pesawat Pemain (StarSparrow)**| $14.000 - 22.000$ | $2048 \times 2048$ | URP Lit Metallic PBR |
| **Pesawat Musuh (StarSparrow17)**| $8.000 - 12.000$ | $1024 \times 1024$ | URP Lit |
| **NPC (Commander, Engineer, Wingman)**| $10.000 - 15.000$ | $2048 \times 2048$ | URP Lit |
| **High-Poly Asteroid (Environment)**| $\approx 2.7\text{ Juta (Instanced)}$ | $4096 \times 4096$ | URP Lit + Ambient Emission |
| **Modul Ruangan Stasiun (Interior)**| $500 - 3.500\text{ per modul}$ | $2048 \times 2048$ (Trim Sheet) | URP Lit Standard |

### 6.3 Rigging & Animasi 3D
* **Karakter Jammo & Kru:** Humanoid Rig standar dengan *Blend Tree 2D* untuk transisi halus: `Idle` $\leftrightarrow$ `Walk` $\leftrightarrow$ `Sprint` $\leftrightarrow$ `Jump/Fall`.
* **VFX Partikel Utama:**
  * *Jumpspace Warp Flash:* Kilatan lensa silindris biru-putih saat pesawat musuh muncul dari hyperspace.
  * *Engine Exhaust & Boost:* Nyala api partikel plasma di nosel pendorong pesawat dengan modulasi ukuran berdasarkan input gas (*throttle*).
  * *Impact Sparks & Shield Flare:* Partikel percikan logam dan cincin riak heksagonal saat tembakan laser membentur lambung kapal atau perisai stasiun.

---

## 7. Audio & Spatial Sound Design
* **Musik Latar (Adaptive BGM):**  
  * *Mode Stasiun:* Musik ambien synth luar angkasa bertempo lambat dengan dengungan resonansi mesin stasiun (*low hum*).  
  * *Mode Pertempuran:* Orkestrasi synthwave/elektronik bertempo cepat ($128\text{ BPM}$) yang memompa adrenalin saat armada musuh mulai menyerang.
* **3D Spatial Audio & Mixer Architecture:**  
  * Dual-Bus Audio Management (`AudioManager.cs`): Pemisahan otomatis antara soundscape interior stasiun dengan ruang hampa luar angkasa (*Outer Space Ambience*).  
  * *Audio Rolloff:* Logarithmic curve untuk efek suara ledakan musuh (jarak dengar $15\text{m}$ hingga $300\text{m}$).
* **Foley & Sound Effects:**  
  * Langkah kaki robotik dengan resonansi plat besi interior.  
  * Efek desis pneumatik (*swoosh*) saat pintu pintar terbuka.  
  * Tembakan blaster energi stereo berfrekuensi tinggi dengan pendinginan suara (*sound limiter*) untuk mencegah distorsi tumpukan tembakan beruntun.

---

## 8. UI/UX & Camera Space Integration
### 8.1 Alur Navigasi Antarmuka (UI Flow)
$$\text{Main Menu 3D} \longrightarrow \text{Gameplay HUD} \rightleftarrows \text{3D Modern Pause Modal} \longrightarrow \text{Game Over / Victory Screen}$$

### 8.2 Kategori Representasi UI
1. **Non-Diegetic (Screen-Space Overlay):**  
   * *Station Health Radial Gauge:* Indikator lingkaran di pojok kiri-atas layar yang menampilkan status perisai stasiun dalam persentase warna dinamis.  
   * *Wave Banner Header:* Panel informasi di bagian tengah-atas yang menampilkan nama wave, countdown jeda persiapan (hingga format menit `10:00`), serta jumlah armada musuh yang tersisa.
   * *Bottom-Right Wave Skip Prompt:* Panel petunjuk interaktif di pojok kanan-bawah yang menginformasikan `[ → ] SKIP JEDA WAVE - Tekan Panah Kanan / D-Pad ▶`, hanya muncul saat fase jeda stasiun aktif.
2. **Spatial UI (World-Space):**  
   * *Target Reticle Bracket:* Kurung penargetan mengambang di atas model 3D musuh dengan pelacak jarak dinamis (`LOCK [120m]`).  
   * *Interactive Interaction Prompts:* Ikon tombol melayang `[E] TALK` di atas kepala Commander/Engineer dan `[E] OPERATE` di depan konsol pintu atau generator.
3. **Diegetic UI:**  
   * *Meja Hologram Taktis (Holo-Table):* Proyeksi hologram 3D berputar di ruang komando lantai 3 yang menampilkan visualisasi posisi koordinat asteroid.

---

## 9. Technical Specifications & Optimization
* **Rendering Pipeline:**  
  Universal Render Pipeline (URP) Forward+ Renderer.
* **Isolasi Pencahayaan Khusus Asteroid (Light Layers):**  
  * Menggunakan sistem *URP Light Layers* dan *Layer Culling* (`Layer 8: Asteroid`).  
  * Lampu sorot asteroid (`Asteroid_LightingRig`) dikunci secara mutlak ke Layer 8 dan Light Layer 1 (`renderingLayerMask = 2`).  
  * Hal ini menjamin bahwa cahaya asteroid tidak akan bocor atau membuat interior stasiun silau (*zero spillover*).
* **Strategi Optimasi 3D:**  
  * *Object Pooling:* Diterapkan pada proyektil laser bolt dan partikel ledakan untuk mencegah pembebanan *Garbage Collector (GC)* dan lonjakan memori.  
  * *Frustum & Occlusion Culling:* Mematikan kalkulasi render pada modul ruangan stasiun yang tidak terlihat kamera saat pemain berada di luar angkasa, dan sebaliknya.
* **Target Performa:**  
  * Resolusi Target: Full HD ($1920 \times 1080$) hingga 2K.  
  * Frame Rate Minimum: $60\text{ FPS}$ stabil pada spesifikasi standar PC laboratorium (NVIDIA GTX 1050Ti / sekelasnya).

---

## 10. Production Roadmap & Scope Management
### 10.1 Prioritas Fitur (Metode MoSCoW)
* **Must Have (Prioritas Wajib / MVP - Selesai):**  
  * Pergerakan karakter 3Cs (Jammo di stasiun) dan penerbangan 6-DoF (Pesawat di luar angkasa).  
  * Sistem transisi otomatis antar-wave (docking, jeda countdown $6\text{ detik}$, peluncuran).  
  * Sistem pertahanan wave musuh dan HP stasiun asteroid.  
  * Isolasi pencahayaan asteroid agar stasiun tidak silau.
* **Should Have (Prioritas Tinggi - Fase Saat Ini):**  
  * Sistem dialog interaksi tombol `[E]` dengan NPC (Commander, Chief Engineer, Wingman).  
  * Pintu geser otomatis (*Smart Sliding Doors*) berbasis trigger di lantai 3.  
  * Konsol alokasi energi stasiun di lantai 1.
* **Could Have (Target Tambahan / Estetika):**  
  * Meja hologram mini 3D berputar di ruang komando.  
  * Bot pembersih (*Maintenance Droid*) berpatroli di lantai 1.  
  * Kustomisasi warna cat pesawat tempur di hanggar.
* **Won't Have (Di luar lingkup tugas):**  
  * Mode Multiplayer Online.  
  * Fitur eksplorasi *Open World* skala tata surya penuh.

### 10.2 Milestone Jadwal Pengembangan
1. **Milestone 1 (Foundations & Physics - Selesai):** Pengaturan karakter Jammo, controller pesawat StarSparrow, dan sistem kamera third-person anti-clipping.
2. **Milestone 2 (Wave Combat Loop - Selesai):** AI musuh StarSparrow17, jumpspace warp, HP stasiun, dan pembenahan tata cahaya asteroid.
3. **Milestone 3 (Station & NPC Implementation - Saat Ini):** Penataan interior 3 lantai, penempatan NPC Commander, Engineer, Wingman, serta Smart Environment (pintu otomatis dan alarm klaxon).
4. **Milestone 4 (Polish & Final Submission):** Penyeimbangan statistik pertempuran, penambahan dialog suara, dan build final executable `.exe`.
