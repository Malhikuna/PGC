# PANDUAN LENGKAP UTS PEMBANGUNAN GAME CERDAS (PGC)
**Studi Kasus Game:** *Space Dorr!* (3D Hybrid Space Combat & Station Hub Exploration)  
**Mahasiswa:** Hikmal Maulana (233040091)  
**Dosen Pengampu:** Dr. Handoko Supeno, ST., MT.  
**Acuan Teori:** Materi Kuliah Pertemuan 1 s.d. Pertemuan 7  

---

## BAGIAN 1: KONSEP & METODE AI YANG DIGUNAKAN (KAITAN MATERI PERTEMUAN 1–7)

Bagian ini dirancang agar mudah disalin ke **Buku Catatan Tulis Tangan** dan menjawab langsung terminologi dari slide kuliah Pak Handoko.

### 1.1 Karakteristik Game AI pada *Space Dorr!* (Materi Pertemuan 1)
Sesuai definisi pada Pertemuan 1, AI dalam *Space Dorr!* memiliki 5 karakteristik utama:
1. **Real-Time:** AI mengambil keputusan setiap frame di dalam `Update()` tanpa menghentikan jalannya permainan, bahkan dilengkapi optimasi *Frame-Staggered Raycast* (`(Time.frameCount + aiFrameOffset) % 3 == 0`) agar *frame rate* tetap stabil di atas 60 FPS.
2. **Reactive / Responsif:** Pesawat musuh langsung bereaksi ketika ditembak pemain (memiliki peluang 45% untuk berbalik mengejar penembaknya pada fungsi `TakeDamage()`), serta langsung bermanuver menghindar (*evade*) jika jarak terlalu dekat dengan stasiun.
3. **Decision Making:** Musuh tidak sekadar terbang lurus, melainkan mengevaluasi prioritas target secara berkala antara **Asteroid Bastion (Stasiun)**, **Player**, atau **Ally Wingman**.
4. **Pathfinding & Navigation:**
   - **Di Luar Angkasa (3D 6-DoF):** Menggunakan **Steering Behaviors** (*Pursue*, *Evade*, *3D Orbital Patrol*, dan *Raycast Obstacle Avoidance*).
   - **Di Interior Stasiun (3 Lantai):** Menggunakan **Unity Navigation AI (NavMesh Surface, NavMesh Agent, NavMesh Obstacle)** untuk pergerakan kru stasiun di atas lantai.
5. **Tidak Harus Optimal (*Believable & Randomness*):** Sesuai prinsip Pertemuan 1 Slide 11, AI yang selalu 100% akurat secara matematis justru membuat game tidak menyenangkan. Oleh karena itu, *Space Dorr!* menerapkan **Randomness (Stokastik)**:
   - Probabilitas pemilihan target menggunakan `Random.value` (55% fokus menyerang stasiun, 45% mengejar Player/Ally).
   - Jeda tembakan (*fire cooldown*) diberi variasi `Random.Range(0.80f, 1.15f)` dan akurasi tembakan di-blend sebesar 80% (`Vector3.Slerp(transform.forward, aimDir, 0.80f)`) agar tembakan AI terasa alami (*believable*) dan masih memberi celah bagi pemain untuk menghindar.

---

### 1.2 Klasifikasi 7 Sifat Environment pada *Space Dorr!* (Materi Pertemuan 2 & 7)
Jika ditanya di ujian tertulis mengenai klasifikasi lingkungan (*Environment*) game Anda berdasarkan 7 dimensi Russell & Norvig (Slide 13 Pertemuan 2 & Slide 9 Pertemuan 7), berikut jawabannya:

| No | Dimensi Environment | Kategori pada *Space Dorr!* | Alasan Teknis pada Game |
| :- | :--- | :--- | :--- |
| 1 | **Discrete vs Continuous** | **Continuous** | Pergerakan pesawat dan karakter terjadi di ruang 3D kontinu $(x, y, z)$ dengan perubahan posisi dan rotasi berbasis waktu nyata (`Time.deltaTime`). |
| 2 | **Observable vs Partially Observable** | **Partially Observable** *(Lokal)* / **Observable** *(Global)* | Secara sensor fisik, agen hanya mendeteksi rintangan sejauh `24m–26m` di depannya lewat `Physics.Raycast` (*Partially Observable*). Namun untuk posisi target tempur, agen mengakses registri `ActiveEnemies` / `Instance` (*Observable*). |
| 3 | **Static vs Dynamic** | **Dynamic** | Lingkungan berubah setiap saat selama agen berpikir: posisi pesawat pemain bergerak cepat, HP stasiun berkurang, dan jumlah musuh berubah. |
| 4 | **Single vs Multiple Agents** | **Multiple Agents** | Terdapat banyak agen yang beroperasi serentak: *Enemy AI* (kompetitif), *Ally Wingman AI* (kooperatif dengan pemain), *Station NPCs*, dan *Smart Auto Door*. |
| 5 | **Accessible vs Inaccessible** | **Accessible** | Sensor agen dapat mengakses state penting yang dibutuhkan (jarak ke target, kecepatan vektor pemain untuk *lead targeting*, dan normal permukaan rintangan). |
| 6 | **Deterministic vs Non-Deterministic** | **Non-Deterministic** | Mengandung unsur probabilitas/acak (`Random.value`) saat menentukan target, arah menghindar (*evade*), dan sudut munculnya gelombang musuh. |
| 7 | **Episodic vs Non-Episodic** | **Episodic** | Permainan dibagi ke dalam episode gelombang (**Wave 1, Wave 2, dst.**) berdurasi 2 menit yang dipisahkan oleh fase eksplorasi stasiun 10 menit. |

---

### 1.3 Empat Level Enemy yang Baik & Flow Channel (Materi Pertemuan 2 & 7)
1. **Level 1 — Tingkat Kesulitan yang Sesuai (*Flow Channel* - Pertemuan 7 Slide 8):**
   - Diatur oleh `GameManager.cs` dan `EnemySpaceship.InitializeWithJumpspace()`.
   - Pada Wave 1, jumlah maksimal musuh aktif hanya 2 unit dengan HP 135 dan damage 14. Setiap kenaikan Wave (`waveTier`), jumlah musuh bertambah (+1 hingga maksimal 12), HP naik (`+22/wave`), damage naik (`+2.5/wave`), dan kecepatan naik. Hal ini menjaga pemain tetap berada di dalam **Flow Channel** (tidak terjebak di *Boredom* karena terlalu mudah, dan tidak langsung mengalami *Anxiety* di awal permainan).
2. **Level 2 — Spesifik:**
   - Pesawat musuh (*StarSparrow17*) memiliki identitas visual garis lampu merah (*Red Light Lines*) dan *wingtip trail* merah, muncul secara dramatis melalui portal *Jumpspace Warp*, serta memiliki perilaku khusus pengeboman stasiun.
3. **Level 3 — Personality:**
   - Musuh memiliki sifat **Agresif-Reaktif (Pendendam)**: meskipun objektif utamanya menghancurkan stasiun, jika ditembak oleh Player atau Ally, musuh memiliki peluang 45% untuk marah dan langsung berbalik mengejar si penembak (`lastAttacker`). Selain itu, musuh memiliki sifat *self-preservation* (menarik diri/*evade* saat terlalu dekat dengan target agar tidak menabrak).
4. **Level 4 — Bersinergi:**
   - **Sinergi Musuh:** Skuadron musuh datang dari sudut melingkar yang berbeda (`360f / initialCount * i`) sehingga mengepung stasiun dari berbagai arah.
   - **Sinergi Sekutu (*Ally Wingman*):** Pada `SpaceshipNPC.cs`, unit sekutu membagi tugas secara otomatis menggunakan rumus indeks modulo `preferredIdx = allyUnitIndex % count` (Wingman 0 menyerang musuh pertama, Wingman 1 menyerang musuh kedua) sehingga tidak menumpuk pada satu target yang sama.

---

### 1.4 Lima Jenis Interaksi NPC & Smart Environment (Materi Pertemuan 3, 4, 5, 6)
Berdasarkan klasifikasi Pertemuan 3 Slide 3, *Space Dorr!* menerapkan kelima level interaksi:
1. **Tanpa Interaksi (Rute Patroli):** `SpaceshipNPC` saat kondisi aman terbang mengikuti lintasan orbit elips 3D (`Cos(phase)` dan `Sin(phase)`) mengelilingi stasiun.
2. **Interaksi dengan Objek Statis:** Pesawat AI menghindari tabrakan dengan bangunan *Asteroid Bastion* dan batuan asteroid menggunakan sensor `Physics.Raycast` sejauh 24–26 meter.
3. **Interaksi dengan Objek Dinamis:** Pesawat AI melakukan manuver *Peel-Off / Evade* saat jarak dengan pesawat lain kurang dari batas aman (`18m–20m`).
4. **Interaksi dengan Player:** Musuh mengejar dan memprediksi arah gerak pesawat pemain (*Predictive Lead Targeting*: `player.position + player.CurrentVelocity * 0.28f`); sementara di dalam stasiun, NPC (Commander, Engineer, Wingman) berinteraksi untuk memberikan *briefing* dan *upgrade*.
5. **Interaksi dengan Objek Cerdas (*Smart Environment*):**
   - **Smart Auto Door (`SmartAutoDoor.cs`):** Pintu otomatis berbasis sensor `OnTriggerEnter` dan `OnTriggerExit` yang menggeser daun pintu kiri dan kanan secara halus menggunakan interpolasi `Vector3.Lerp`.
   - **Power Terminal & Holo-Table (Rancangan Stasiun Lantai 1–3):** Objek lingkungan cerdas tempat pemain mengalokasikan energi dan memantau status pertahanan.

---

## BAGIAN 2: ARSITEKTUR SISTEM AI (HIGH-LEVEL ARCHITECTURE)

### 2.1 Model Perspective Agent: *Sense – Think – Act* (Pertemuan 2 Slide 10 & Pertemuan 7 Slide 8)
Sesuai diagram **Intelligent Agent** dari slide kuliah Pak Handoko ($A$ s.d. $F$), setiap agen cerdas di *Space Dorr!* bekerja dalam siklus tertutup:

```
+-------------------------------------------------------------------------+
|                        A. ENVIRONMENT (Dunia 3D)                        |
|   - Ruang Angkasa 3D (Asteroid Bastion, Asteroid 200m, Player, Ally)    |
|   - Interior Stasiun 3 Lantai (Koridor, Pintu Otomatis, Area NavMesh)   |
+-------------------------------------------------------------------------+
       |                                                           ^
       | B. PERCEPTS (Jarak, Posisi, Kecepatan, Tag, RaycastHit)   | F. ACTION (Terbang, Belok, Tembak, Buka Pintu)
       v                                                           |
+-------------------------------------------------------------------------+
|                         INTELLIGENT AGENT / NPC                         |
|                                                                         |
|  [ C. SENSORS ]                                                         |
|   - Distance Sensor: Vector3.Distance() ke Player, Ally, & Stasiun      |
|   - Raycast Sensor: Physics.Raycast() 24m-26m ke depan (Obstacle)       |
|   - Alignment Sensor: Vector3.Dot(forward, toTarget) (Sudut Bidik)      |
|   - Trigger Sensor: OnTriggerEnter/Exit (pada SmartAutoDoor)            |
|         |                                                               |
|         v                                                               |
|  [ D. LOGIC / DECISION MAKING (THINK) ]                                 |
|   - Finite State Machine (FSM): WarpIn -> AttackRun <-> Evade -> Dead   |
|   - Utility/Probabilistic Target Selection (Station vs Player vs Ally)  |
|   - Steering Vector Blending: Vektor Kejar + Vektor Hindar Tembok       |
|         |                                                               |
|         v                                                               |
|  [ E. ACTUATORS ]                                                       |
|   - Flight Transform Actuator (Position, Quaternion.Slerp, Wing Bank)   |
|   - Weapon Muzzle Actuator (LaserBolt.SpawnBolt + Predictive Aim)       |
|   - Door Motor Actuator (Vector3.Lerp posisi pintu kiri & kanan)        |
+-------------------------------------------------------------------------+
```

---

### 2.2 Arsitektur 3 Lapisan AI (*3-Layer AI Model* — Pertemuan 7 Slide 14)
Di Pertemuan 7 Slide 14, Pak Handoko menampilkan diagram **Strategy & Tactics $\rightarrow$ Navigation $\rightarrow$ Animation**. Berikut adalah penerapannya pada kode *Space Dorr!*:

1. **Lapisan 1: Strategy & Tactics (Pengambilan Keputusan Makro & Taktis)**
   - **Pada `GameManager.cs`:** Mengatur kapan gelombang serangan dimulai, menghitung jumlah kuota musuh per wave, memicu transisi mode *Operator Mode* $\leftrightarrow$ *Pilot Mode*, serta memanggil bala bantuan (*reinforcement*).
   - **Pada `EnemySpaceship.cs` (`EvaluateTacticalTarget`):** Memilih target strategis apakah harus menyerang *Asteroid Bastion* (prioritas utama 55%) atau meladeni *dogfight* melawan Player/Ally (45%), serta merespons ancaman saat diserang (`TakeDamage`).
2. **Lapisan 2: Navigation (Kalkulasi Pergerakan & Penghindaran Rintangan)**
   - **Steering Behavior Blending (Pertemuan 7 Slide 11):** Menggabungkan vektor kejar (*Pursue* menuju posisi prediksi target) dengan vektor *Wall/Obstacle Avoidance* (memproyeksikan arah terbang sejajar bidang pantul `Vector3.ProjectOnPlane(forward, hit.normal)` saat Raycast mendeteksi rintangan).
   - **Pada NPC Interior Stasiun:** Menggunakan `NavMeshAgent` untuk menghitung jalur terpendek di atas `NavMeshSurface` lantai stasiun.
3. **Lapisan 3: Animation & Execution (Eksekusi Visual & Fisik)**
   - Menghitung kemiringan sayap aerodinamis (*Aerodynamic Wing Banking*: `Quaternion.AngleAxis(currentBankAngle, Vector3.forward)`) berdasarkan tajamnya belokan (`lateralTurn`).
   - Mengatur skala nyala api knalpot (*Thruster Flames*), efek *stretch* saat keluar dari *Jumpspace*, serta menembakkan objek proyektil `LaserBolt`.

---

### 2.3 Peran Sentral Game Manager (Pertemuan 3 Slide 5)
Sesuai diagram Pertemuan 3 Slide 5, `GameManager.cs` bertindak sebagai jembatan pusat antara **Environment**, **NPC**, dan **User Interface**:
* **Ke NPC & Environment:** Mengatur siklus hidup wave (`StartNextWave`, `SpawnWaveCoroutine`, `SpawnReinforcementEnemy`) dan memindahkan pemain secara otomatis antara interior stasiun dan pesawat tempur (`SetPilotingMode`).
* **Dari NPC ke Game Manager:** Saat musuh hancur, `EnemySpaceship` memanggil `GameManager.Instance.OnEnemyDestroyed(this)` untuk menambah statistik `enemiesDestroyed`. Saat laser musuh mengenai stasiun, `GameManager.DamageStation()` mengurangi HP stasiun.
* **Ke User Interface (HUD):** Memperbarui indikator persentase perisai stasiun (*Radial Fill*), bar HP musuh yang dikunci (*Target Lock Reticle*), serta *Wave Countdown Banner*.

---

## BAGIAN 3: BEDAH ARSITEKTUR KODE (CODE BREAKDOWN UNTUK DICATAT DI BUKU)

Bagian ini merangkum **4 Script Aktual di Unity + 1 Rancangan Script NPC Stasiun (NavMesh)** dalam format **Struktur Class + Cuplikan Kode Inti** yang pendek sehingga mudah Anda tulis ulang di buku catatan.

---

### 3.1 Bedah Kode 1: `EnemySpaceship.cs` (AI Musuh — FSM + Steering Behaviors)

#### A. Struktur Class & Variabel Utama
* **Static Registry:** `public static readonly List<EnemySpaceship> ActiveEnemies` (daftar seluruh musuh aktif di scene).
* **State Enum & Flags:**
  - `enum TargetType { Station, Player, AllyNPC }`
  - `bool isArrivingFromJumpspace` (State: sedang melompat dari hyperspace)
  - `bool isEvading` (State: sedang bermanuver menghindar agar tidak menabrak)
* **Urutan Eksekusi ASUB (Pertemuan 1 Slide 17):**
  - `OnEnable()` / `OnDisable()`: Mendaftarkan/menghapus diri dari `ActiveEnemies`.
  - `Start()` & `InitializeWithJumpspace()`: Inisialisasi atribut berdasarkan nomor wave (*skalasi kesulitan*).
  - `Update()`: Menjalankan `SimulateJumpspaceArrival()` atau `SimulateCombatAI()` setiap frame.
  - *Based on Event*: `TakeDamage()` dipanggil saat terkena raycast `LaserBolt`.

#### B. Cuplikan Kode Inti (Mudah Dicatat di Buku Tulis)

**1. Pengambilan Keputusan Target (`EvaluateTacticalTarget`):**
```csharp
private void EvaluateTacticalTarget() {
    float roll = Random.value; // Randomness agar AI tidak kaku (Pertemuan 1)
    if (distToPlayer < 120f && roll < 0.42f)
        currentTargetType = TargetType.Player;
    else if (nearestAlly != null && distToAlly < 95f && roll < 0.60f)
        currentTargetType = TargetType.AllyNPC;
    else
        currentTargetType = TargetType.Station; // Objektif utama: serang stasiun
}
```

**2. Transisi State Menghindar / Evade & Steering Obstacle Avoidance (`SimulateCombatAI`):**
```csharp
// 1. Cek jarak aman: jika terlalu dekat, transisi ke state Evade
float minSafeDist = (currentTargetType == TargetType.Station) ? 34f : 18f;
if (!isEvading && distToTarget < minSafeDist) {
    isEvading = true;
    evadeEndTime = Time.time + Random.Range(2.2f, 3.4f);
    evadeDirection = ((-toTarget.normalized * 0.6f) + sideDir.normalized * 0.8f).normalized;
}

// 2. Tentukan vektor arah dasar (Pursue vs Evade)
Vector3 desiredDir = isEvading ? evadeDirection : toTarget.normalized;

// 3. Sensor Raycast & Wall Avoidance (Pertemuan 7 Slide 11: Pursue + Wall Avoidance = Result)
if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 24f)) {
    Vector3 avoidDir = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
    desiredDir = Vector3.Slerp(desiredDir, (avoidDir + hit.normal * 0.7f).normalized, 0.85f);
}

// 4. Actuation: Rotasi Slerp halus + pergerakan maju
smoothHeading = Quaternion.Slerp(smoothHeading, Quaternion.LookRotation(desiredDir), turnResponsiveness * dt);
transform.position += transform.forward * (currentSpeed * dt);
```

**3. Sensor Sudut Bidik dengan Dot Product:**
```csharp
// Menembak hanya jika target berada di kerucut pandangan depan (Vision Cone > 0.72)
float aimDot = Vector3.Dot(transform.forward, toTarget.normalized);
if (!isEvading && distToTarget <= attackRange && aimDot > 0.72f && Time.time >= nextFireTime) {
    FireEnemyLaser(targetPos);
}
```

---

### 3.2 Bedah Kode 2: `SpaceshipNPC.cs` (AI Sekutu / Wingman — Two-State FSM)

Sesuai **Pertemuan 2 Slide 8 (Contoh FSM Sederhana dengan Dua State: BERJAGA $\leftrightarrow$ SERANG)**, `SpaceshipNPC.cs` adalah implementasi nyata yang paling persis dengan slide Pak Handoko!

#### A. Komponen Dasar FSM pada `SpaceshipNPC.cs` (Pertemuan 2 Slide 6)
* **States (2 State Utama):**
  1. `Station Guard (Berjaga/Patroli)` $\rightarrow$ dijalankan oleh fungsi `SimulateStationGuardManeuver()`.
  2. `Combat Intercept (Serang)` $\rightarrow$ dijalankan oleh fungsi `SimulateCombatInterceptManeuver()`.
* **Event:** Perubahan jumlah musuh aktif pada list `EnemySpaceship.ActiveEnemies.Count`.
* **Rules:**
  - Rule 1: `ActiveEnemies.Count > 0` (Ada musuh terdeteksi di sektor stasiun).
  - Rule 2: `ActiveEnemies.Count == 0` (Semua musuh telah dihancurkan / kondisi aman).
* **Transition:** Perpindahan otomatis di dalam `Update()` antara mode patroli orbit dan mode kejar-serang.

#### B. Cuplikan Kode Inti (FSM Berjaga vs Serang)
```csharp
void Update() {
    // FSM 2-State sesuai Pertemuan 2 Slide 8 (Berjaga <-> Serang)
    if (EnemySpaceship.ActiveEnemies.Count > 0) {
        SimulateCombatInterceptManeuver(Time.deltaTime); // STATE: SERANG
    } else {
        SimulateStationGuardManeuver(Time.deltaTime);    // STATE: BERJAGA (Patroli Orbit)
    }
}

// Sinergi Pembagian Target Antar-Sekutu (Pertemuan 2 Slide 22: Level 4 Bersinergi)
private EnemySpaceship SelectTargetEnemy() {
    int count = EnemySpaceship.ActiveEnemies.Count;
    int preferredIdx = allyUnitIndex % count; // Wingman 0 & Wingman 1 membagi target
    return EnemySpaceship.ActiveEnemies[preferredIdx];
}
```

---

### 3.3 Bedah Kode 3: `SmartAutoDoor.cs` (Smart Environment / Intelligent Object — Pertemuan 3)

Script ini merepresentasikan **Intelligent Object dari sisi Environment** (Pertemuan 3 Slide 2 & 12) yang bekerja berdasarkan *Event Trigger*.

#### A. Komponen Perspektif Agen pada Pintu Pintar
* **Sensor:** `BoxCollider` dengan properti `isTrigger = true` yang mendeteksi masuk/keluarnya objek ber-tag `"Player"`.
* **Logic (State):** Variabel boolean `isPlayerNear` (`true` = Status Buka, `false` = Status Tutup).
* **Actuator:** Menggerakkan posisi lokal daun pintu kiri (`leftDoor`) dan kanan (`rightDoor`) secara mulus dengan `Vector3.Lerp`.

#### B. Cuplikan Kode Inti
```csharp
public class SmartAutoDoor : MonoBehaviour {
    public Transform leftDoor, rightDoor;
    private bool isPlayerNear = false; // State Pintu (Tertutup / Terbuka)

    void Update() {
        // ACTUATOR: Menggerakkan pintu menuju posisi target secara halus
        Vector3 targetLeft = isPlayerNear ? leftOpenPos : leftClosedPos;
        leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, targetLeft, Time.deltaTime * moveSpeed);
    }

    // SENSOR BASED ON EVENT (Pertemuan 1 Slide 17 & Pertemuan 3)
    private void OnTriggerEnter(Collider other) {
        if (other.CompareTag("Player")) isPlayerNear = true;  // Transisi -> Buka
    }
    private void OnTriggerExit(Collider other) {
        if (other.CompareTag("Player")) isPlayerNear = false; // Transisi -> Tutup
    }
}
```

---

### 3.4 Bedah Kode 4: `GameManager.cs` (Wave Director & Mode Controller — Pertemuan 3 Slide 5)

#### Cuplikan Kode Inti Pengendali Siklus Wave & Transisi Mode
```csharp
private void UpdateWaveLogic(float dt) {
    if (waitingForNextWave) {
        // Event: Timer 10 menit habis ATAU pemain menekan Panah Kanan (Skip)
        if (nextWaveCountdown <= 0f || Keyboard.current.rightArrowKey.wasPressedThisFrame) {
            waitingForNextWave = false;
            StartNextWave(); // Otomatis pindahkan player ke Pilot Mode & spawn wave
        }
    }
    else if (waveInProgress) {
        // Jika waktu wave habis DAN semua musuh hancur -> Kembali ke Operator Mode di Stasiun
        if (waveRemainingDuration <= 0f && EnemySpaceship.ActiveEnemies.Count == 0) {
            waveInProgress = false;
            waitingForNextWave = true;
            SpaceshipController.Instance.SetPilotingMode(false); // Teleport kembali ke Stasiun
        }
    }
}
```

---

### 3.5 Bedah Kode 5 (Rancangan Konseptual Slide 8–10 PDF): `StationCrewNPC.cs` (NavMesh AI — Pertemuan 6)

Untuk menjawab materi **Pertemuan 6 (Navigation AI: NavMesh Surface, NavMesh Agent, NavMesh Obstacle)** dan menjelaskan NPC di dalam *Asteroid Bastion* (Commander, Chief Engineer, dan Wingman di darat pada Slide 8–10 PDF Anda), gunakan rancangan arsitektur kode berikut:

#### A. Konsep Implementasi di Unity (Sesuai Pertemuan 6 Slide 8–23)
1. **NavMesh Surface:** Dipasang pada lantai 1, 2, dan 3 stasiun lalu ditekan tombol **Bake** untuk menghasilkan area biru (*walkable area*).
2. **NavMesh Obstacle:** Dipasang pada objek meja *Holo-Table*, *Power Terminal*, dan pilar mesin agar NPC kru menghindarinya saat berjalan.
3. **NavMesh Agent:** Dipasang pada objek NPC (Commander, Engineer, Wingman) untuk mengatur kecepatan jalan (`speed`), percepatan, dan penghindaran rintangan.

#### B. Cuplikan Kode Inti `StationCrewNPC.cs` (Mudah Ditulis di Buku Catatan)
```csharp
using UnityEngine;
using UnityEngine.AI; // Library wajib Navigation AI (Pertemuan 6)

public class StationCrewNPC : MonoBehaviour {
    public enum CrewState { PatrolWork, ApproachPlayer, InteractDialogue }
    public CrewState currentState = CrewState.PatrolWork;

    public Transform[] workWaypoints; // Titik kerja (misal: Holo-Table & Terminal)
    public Transform playerTransform;
    private NavMeshAgent agent;
    private int currentWaypointIdx = 0;

    void Start() {
        agent = GetComponent<NavMeshAgent>(); // Mengakses komponen NavMeshAgent
        agent.SetDestination(workWaypoints[0].position);
    }

    void Update() {
        float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // FSM Transisi berdasarkan jarak Player (Sensor Proximity)
        if (distToPlayer <= 3.0f) {
            currentState = CrewState.InteractDialogue;
        } else if (distToPlayer <= 7.0f) {
            currentState = CrewState.ApproachPlayer;
        } else {
            currentState = CrewState.PatrolWork;
        }

        // Eksekusi State (Actuator)
        switch (currentState) {
            case CrewState.PatrolWork:
                agent.isStopped = false;
                if (!agent.pathPending && agent.remainingDistance < 0.5f) {
                    currentWaypointIdx = (currentWaypointIdx + 1) % workWaypoints.Length;
                    agent.SetDestination(workWaypoints[currentWaypointIdx].position);
                }
                break;

            case CrewState.ApproachPlayer:
                agent.isStopped = false;
                agent.SetDestination(playerTransform.position); // Kejar/hampiri Player
                break;

            case CrewState.InteractDialogue:
                agent.isStopped = true; // Berhenti di depan Player & menghadap Player
                Vector3 lookDir = (playerTransform.position - transform.position).normalized;
                lookDir.y = 0f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), 5f * Time.deltaTime);
                break;
        }
    }
}
```

---

## BAGIAN 4: VISUALISASI ALUR (DIAGRAM MERMAID & GAMBAR BUKU CATATAN)

Berikut adalah **4 Diagram Kunci** yang sangat disarankan untuk Anda gambar di buku catatan karena langsung merepresentasikan materi Pertemuan 2, 3, 6, dan 7.

### Diagram 1: Arsitektur Intelligent Agent & 3-Layer AI (Pertemuan 2 & 7)
*(Sangat mudah digambar tangan di kertas ujian)*

```mermaid
flowchart LR
    subgraph ENV ["ENVIRONMENT (Dunia 3D Space Dorr!)"]
        E1["Asteroid Bastion (Stasiun)"]
        E2["Pesawat Player & Ally"]
        E3["Rintangan Asteroid 200m"]
    end

    subgraph AGENT ["INTELLIGENT AGENT (Enemy / Ally / Crew NPC)"]
        direction TB
        S["1. SENSORS (Sense)\n- Vector3.Distance (Jarak)\n- Physics.Raycast (Rintangan)\n- Vector3.Dot (Sudut Bidik)\n- OnTriggerEnter (Sensor Pintu)"]
        
        subgraph THINK ["2. LOGIC / 3-LAYER AI (Think)"]
            L1["Layer 1: Strategy & Tactics\n(FSM State & Target Evaluation)"]
            L2["Layer 2: Navigation\n(Steering Vector Blending / NavMesh)"]
            L1 --> L2
        end
        
        A["3. ACTUATORS (Act - Layer 3)\n- Quaternion.Slerp & Wing Banking\n- LaserBolt.SpawnBolt (Tembak)\n- NavMeshAgent.SetDestination\n- Vector3.Lerp (Buka Pintu)"]

        S -->|Percepts| THINK
        THINK -->|Command| A
    end

    ENV ==>|Input Stimulus| S
    A ==>|Physical Action| ENV
```

---

### Diagram 2: Finite State Machine (FSM) Pesawat Sekutu `SpaceshipNPC.cs` (Sesuai Pertemuan 2 Slide 8)

```mermaid
stateDiagram-v2
    [*] --> State_Berjaga : Start() / InitializePatrolState()

    state "STATE 0: BERJAGA\n(SimulateStationGuardManeuver)\nTerbang Orbit Elips 3D + Raycast Avoidance" as State_Berjaga
    state "STATE 1: SERANG\n(SimulateCombatInterceptManeuver)\nKejar Musuh + Bagi Target + Tembak Laser" as State_Serang

    State_Berjaga --> State_Berjaga : ActiveEnemies.Count == 0\n(Transisi Masih Berjaga)
    State_Berjaga --> State_Serang : ActiveEnemies.Count > 0\n(Event: Wave Musuh Datang)
    State_Serang --> State_Serang : ActiveEnemies.Count > 0\n(Transisi Masih Serang)
    State_Serang --> State_Berjaga : ActiveEnemies.Count == 0\n(Event: Semua Musuh Hancur)
```

---

### Diagram 3: Finite State Machine (FSM) Pesawat Musuh `EnemySpaceship.cs`

```mermaid
stateDiagram-v2
    [*] --> JumpspaceWarpIn : Spawned by GameManager

    state "STATE 1: JUMPSPACE ARRIVAL\n(SimulateJumpspaceArrival)\nWarp Portal + Stretch Deceleration (0.88s)" as JumpspaceWarpIn
    state "STATE 2: ATTACK RUN (PURSUE & FIRE)\n(SimulateCombatAI)\nTarget: Station (55%) / Player / Ally\nRaycast Obstacle Avoidance + Dot Aim > 0.72" as AttackRun
    state "STATE 3: EVADE / PEEL-OFF\n(isEvading = true)\nManuver Menghindar Samping (2.2s - 3.4s)" as Evade
    state "STATE 4: DESTROYED\n(ExplodeAndDestroy)\nSpawn Explosion + Update Score" as Destroyed

    JumpspaceWarpIn --> AttackRun : Timer Warp >= 1.0 (Keluar Portal)
    AttackRun --> Evade : Jarak < minSafeDist (34m Stasiun / 18m Kapal)
    Evade --> AttackRun : Time.time >= evadeEndTime (Jarak Aman Tercapai)
    AttackRun --> AttackRun : Diserang Player (45% Retaliate / Ganti Target)
    AttackRun --> Destroyed : currentHealth <= 0
    Evade --> Destroyed : currentHealth <= 0
    Destroyed --> [*]
```

---

### Diagram 4: Arsitektur Hubungan `GameManager` – NPC – Environment – UI (Sesuai Pertemuan 3 Slide 5)

```mermaid
flowchart TD
    GM["GAME MANAGER (GameManager.cs)\n- Pengendali Siklus Wave (10m Explore / 2m Battle)\n- Auto-Switch Mode (Operator <-> Pilot)\n- Skalasi Kesulitan (Flow Channel)"]

    ENV["ENVIRONMENT & SMART OBJECTS\n- Asteroid Bastion (5000 HP Shield)\n- SmartAutoDoor (Trigger Sensor)\n- Power Terminal & Holo-Table"]

    NPC["INTELLIGENT AGENTS (NPC)\n- EnemySpaceship (Raider-17)\n- SpaceshipNPC (Ally Wingman)\n- StationCrewNPC (Commander/Engineer)"]

    UI["USER INTERFACE (HUD)\n- Station Radial Health Gauge\n- Wave Countdown & Alert Banner\n- Target Lock Reticle & Skip Prompt [→]"]

    GM <-->|"Spawn Wave, SetPilotingMode,\nLaporan HP Stasiun"| ENV
    GM <-->|"Spawn Musuh, Skalasi Tier,\nOnEnemyDestroyed()"| NPC
    NPC <-->|"Percept (Raycast/Jarak) &\nAction (Serang Stasiun/Hindari Asteroid)"| ENV
    GM -->|"Update Status Wave, Timer,\n& Persentase Shield"| UI
```

---

## BAGIAN 5: PREDIKSI PERTANYAAN DOSEN SAAT UTS & JAWABAN JITU

Berikut adalah **6 pertanyaan favorit** yang sangat mungkin keluar pada UTS berdasarkan penekanan slide Pak Dr. Handoko Supeno dari Pertemuan 1 hingga Pertemuan 7:

### Pertanyaan 1: *"Mengapa pada pesawat luar angkasa (`EnemySpaceship` & `SpaceshipNPC`) Anda tidak menggunakan `NavMeshAgent` seperti di Pertemuan 6, melainkan menggunakan rumus vektor (`Quaternion.Slerp` & `Physics.Raycast`)?"*
* **Jawaban Jitu:**
  > "Karena `NavMeshSurface` dan `NavMeshAgent` (Pertemuan 6) dirancang untuk navigasi permukaan 2.5D/lantai datar (*walkable surface*), sehingga cocok saya terapkan untuk **NPC kru di dalam interior stasiun 3 lantai** (Commander, Engineer, Wingman). Sedangkan untuk pertempuran pesawat di ruang angkasa bebas 3 dimensi (*6 Degrees of Freedom / 6-DoF*), tidak ada lantai pijakan. Oleh sebab itu, saya mengimplementasikan metode **Steering Behaviors & Movement Calculation** dari **Pertemuan 7 (Slide 11–13)**, yaitu menggabungkan vektor *Pursue* (mengejar target) dengan vektor *Wall/Obstacle Avoidance* menggunakan sensor `Physics.Raycast` dan proyeksi bidang `Vector3.ProjectOnPlane`."

### Pertanyaan 2: *"Tunjukkan di mana letak konsep 'AI Tidak Harus Optimal / Believable' (Pertemuan 1) pada kode game Anda!"*
* **Jawaban Jitu:**
  > "Ada pada tiga bagian di `EnemySpaceship.cs`:
  > 1. **Pemilihan Target (`EvaluateTacticalTarget`):** Musuh menggunakan nilai probabilitas `Random.value` sehingga tidak semua musuh mengeroyok pemain secara serentak (55% menyerang stasiun, 45% menyerang Player/Ally).
  > 2. **Akurasi Tembakan (`FireEnemyLaser`):** Arah tembakan laser tidak 100% mengunci titik tengah pemain secara instan (*aimbot*), melainkan di-interpolasi 80% dengan arah hadap moncong pesawat (`Vector3.Slerp(transform.forward, aimDir, 0.80f)`).
  > 3. **Reaksi Emosional/Retaliasi (`TakeDamage`):** Saat ditembak pemain, musuh memiliki peluang 45% untuk membatalkan serangan ke stasiun dan berbalik memburu pemain. Ini memberikan *Personality* (Pertemuan 2 Level 3) yang terasa hidup."

### Pertanyaan 3: *"Jelaskan komponen FSM (States, Events, Rules, Transitions) pada salah satu agen di game Anda!"*
* **Jawaban Jitu:**
  > "Contoh paling jelas ada pada pesawat sekutu `SpaceshipNPC.cs`:
  > - **States:** Memiliki 2 state utama, yaitu `Berjaga/Patroli Orbit` (`SimulateStationGuardManeuver`) dan `Serang/Intercept` (`SimulateCombatInterceptManeuver`).
  > - **Event:** Munculnya pesawat musuh dari *Jumpspace* ke dalam daftar `ActiveEnemies` atau hancurnya musuh terakhir.
  > - **Rules:** Jika `ActiveEnemies.Count > 0` maka serang; jika `ActiveEnemies.Count == 0` maka kembali berjaga.
  > - **Transitions:** Perpindahan state dieksekusi secara real-time di dalam fungsi `Update()`."

### Pertanyaan 4: *"Bagaimana cara kerja Sensor dan Penghindaran Rintangan (Obstacle Avoidance) pada pesawat AI Anda agar tidak menabrak Asteroid atau Stasiun?"*
* **Jawaban Jitu:**
  > "Mengacu pada diagram **Pertemuan 7 Slide 11 (Pursue + Wall Avoidance = Result)**:
  > 1. **Sensor:** Pesawat menembakkan sinar deteksi ke depan menggunakan `Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 24f)`.
  > 2. **Kalkulasi Vektor Hindar:** Jika mengenai collider asteroid atau stasiun, AI mengambil vektor normal permukaan (`hit.normal`) lalu memproyeksikan arah terbang agar sejajar dengan permukaan rintangan menggunakan `Vector3.ProjectOnPlane(transform.forward, hit.normal)`.
  > 3. **Vector Blending (Result):** Vektor mengejar target (`desiredDir`) digabungkan secara mulus (`Vector3.Slerp`) dengan vektor penghindaran tadi dengan bobot 85%, sehingga pesawat berbelok anggun mengikuti kontur rintangan tanpa menabrak."

### Pertanyaan 5: *"Bagaimana Anda menerapkan konsep Smart Environment (Pertemuan 3, 4, 5) di dalam stasiun?"*
* **Jawaban Jitu:**
  > "Saya menerapkan komponen `SmartAutoDoor.cs` pada pintu-pintu penyekat ruangan di Lantai 3 stasiun. Objek pintu memiliki **Sensor** berupa `BoxCollider` bertipe *Trigger*. Saat karakter pemain (*Tag: Player*) masuk ke area sensor, event `OnTriggerEnter` mengubah state `isPlayerNear = true`, dan **Actuator** di dalam `Update()` menggeser daun pintu kiri dan kanan secara mulus menggunakan `Vector3.Lerp`. Saat pemain menjauh, `OnTriggerExit` mengembalikan state ke `false` dan pintu menutup otomatis."

### Pertanyaan 6: *"Bagaimana cara Anda menjaga agar pemain tetap berada di dalam 'Flow Channel' (Pertemuan 7 Slide 8) dan tidak bosan atau frustrasi?"*
* **Jawaban Jitu:**
  > "Saya menerapkan **Dynamic Wave Scaling** pada `GameManager.cs` dan `EnemySpaceship.cs`. Pada Wave 1, tantangan dibuat ringan (maksimal 2 musuh aktif, HP 135) agar pemain yang baru belajar kontrol berada di atas zona *Boredom* tanpa masuk ke zona *Anxiety*. Seiring meningkatnya keahlian pemain dan *upgrade* pesawat dari *Power Terminal* di stasiun, tingkat kesulitan musuh dinaikkan secara bertahap di setiap wave (`maxHealth += 22`, `laserDamage += 2.5`, kuota musuh naik hingga 12). Selain itu, setiap wave berhasil dilewati, stasiun mendapatkan pemulihan perisai +15% sebagai *positive feedback*."

---

## BAGIAN 6: RINGKASAN CONTEKAN 1 HALAMAN (SIAP SALIN KE BUKU TULIS MALAM INI)

Jika waktu mencatat di buku tulis terbatas, pastikan **5 poin inti + 2 gambar diagram** ini tercatat rapi di buku Anda:

1. **Tabel 7 Klasifikasi Environment *Space Dorr!*:** Continuous, Partially Observable, Dynamic, Multiple Agents, Accessible, Non-Deterministic, Episodic.
2. **Rumus Siklus Agen (A–F):**
   - `Environment` $\rightarrow$ `Percepts` (Jarak, RaycastHit, Trigger) $\rightarrow$ `Sensors` (`Distance`, `Raycast`, `Dot`, `OnTrigger`) $\rightarrow$ `Logic` (FSM & Target Eval) $\rightarrow$ `Actuators` (`Slerp`, `Lerp`, `SpawnBolt`, `NavMeshAgent`) $\rightarrow$ `Actions`.
3. **3-Layer AI Millington (Pertemuan 7):**
   - *Strategy & Tactics:* `GameManager` Wave Director + `EvaluateTacticalTarget()` (55% Stasiun, 45% Player/Ally).
   - *Navigation:* Steering Vector Blending (`Pursue` + `ProjectOnPlane` Raycast Avoidance) di angkasa & `NavMeshAgent` di stasiun.
   - *Animation/Execution:* Kemiringan sayap (`AngleAxis(currentBankAngle)`), Thruster Glow, dan tembakan Laser.
4. **3 Rumus Vektor Penting di Kode (Wajib Hafal):**
   - **Prediksi Gerak Target (Lead Aim):** `targetPos = player.position + player.CurrentVelocity * 0.28f`
   - **Cek Sudut Pandang Tembak (Vision Cone):** `aimDot = Vector3.Dot(transform.forward, toTarget.normalized) > 0.72f`
   - **Hindar Rintangan (Wall Avoidance):** `avoidDir = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized`
5. **Gambar Diagram di Buku Tulis:**
   - Gambar **Diagram 1 (Intelligent Agent + 3-Layer AI)** dan **Diagram 2 & 3 (FSM Berjaga $\leftrightarrow$ Serang)**.
