# SpaceDorr --- Game Design Document (GDD)

> **Status dokumen:** Baseline Desain MVP --- Siap untuk Pre-Production\
> **Versi:** 6.2 **Terakhir diperbarui:** 1 Januari 2027 *(Revisi balancing awal Mining & Storage)*\
> **Tujuan:** Menjadi acuan gameplay dan ruang lingkup MVP SpaceDorr. Keputusan desain yang berstatus dikonfirmasi dipertahankan; detail balancing dan implementasi yang belum diputuskan tetap ditandai sebagai TBD.

------------------------------------------------------------------------

## 1. Pedoman Dokumen

GDD ini merupakan **gameplay source of truth** untuk SpaceDorr. Dokumen
mencatat konsep, aturan gameplay, keputusan desain yang telah
dikonfirmasi, serta batas cakupan MVP. Dokumen ini tidak dimaksudkan
untuk menggantikan Technical Architecture atau spesifikasi implementasi.

Status informasi digunakan secara konsisten:

- **Dikonfirmasi:** keputusan desain yang telah dipilih atau disetujui.
- **Usulan:** rekomendasi yang belum menjadi keputusan.
- **TBD / Belum diputuskan:** detail yang masih perlu ditentukan.
- **Post-MVP / Ditunda:** fitur yang tidak termasuk ruang lingkup MVP.

Angka prototype atau contoh simulasi bukan nilai final kecuali secara
eksplisit dinyatakan sebagai keputusan. Perubahan terhadap keputusan
yang telah dikonfirmasi harus dicatat melalui revisi dokumen.

**Batas penggunaan:** GDD v6.1 cukup untuk memulai implementasi dan
validasi MVP. Dokumen ini tidak menyatakan bahwa seluruh balancing,
konten, atau detail teknis sudah final.
------------------------------------------------------------------------

## 2. Gambaran Umum Game

### 2.1 Konsep Utama

SpaceDorr adalah game fiksi ilmiah yang menggabungkan manajemen
pertambangan, pertarungan sudut pandang orang pertama (FPS), dan base
defense. Pemain membangun serta mengembangkan perusahaan pertambangan di
sebuah asteroid terpencil, mengelola operasi penambangan otomatis,
menjual sumber daya, memperluas fasilitas, dan mempertahankan perusahaan
dari ancaman yang semakin berbahaya.

### 2.2 Pengalaman Utama yang Ingin Dihadirkan

Pengalaman bermain yang ingin dibangun mencakup:

-   Membangun dan mengembangkan perusahaan pertambangan.
-   Mengelola sumber daya, fasilitas, dan energi.
-   Mengoperasikan serta merawat markas pertambangan di asteroid.
-   Mempertahankan perusahaan melalui pertarungan FPS.
-   Bertahan dari ancaman yang semakin menantang.
-   Mengalami perkembangan perusahaan dalam permainan yang berkelanjutan
    dan berpotensi tanpa akhir.

### 2.3 Genre dan Format

  ---------------------------------------------------------------------
  Aspek                              Desain Saat Ini
  ---------------------------------- ----------------------------------
  Genre utama                        Mining Management

  Genre pendukung                    FPS, Base Defense, Fiksi Ilmiah

  Latar                              Asteroid terpencil

  Sudut pandang karakter             Orang pertama

  Perkembangan permainan             Berkelanjutan / tanpa akhir
                                     sebagai arah sementara

  Peran pemain                       Manajer hibrida: mengelola secara
                                     langsung dan strategis
  ---------------------------------------------------------------------

**Catatan status:** Mode pemain tunggal pernah disebut sebagai asumsi
sementara, tetapi belum dikonfirmasi secara eksplisit.

------------------------------------------------------------------------

## 3. Latar dan Struktur Markas

### 3.1 Markas yang Menyatu dengan Asteroid

**Dikonfirmasi:** Markas pemain dibangun menyatu dengan struktur
asteroid. Markas bukan stasiun luar angkasa yang melayang atau terpisah
dari asteroid.

Asteroid memiliki dua area yang saling terhubung:

1.  **Surface Area**
    -   Medan berbatu yang terbuka.
    -   Aktivitas penambangan dan fasilitas luar.
    -   Instalasi pertahanan.
    -   Akses pendaratan pesawat luar angkasa.
2.  **Underground Area**
    -   Fasilitas yang dibangun di dalam asteroid.
    -   Ruang pengelolaan perusahaan dan fasilitas industri.
    -   Penyimpanan dan fasilitas operasional lainnya.
    -   Terowongan serta ruangan untuk ekspansi.

Area permukaan dan bawah tanah terhubung melalui jalur akses seperti
lift, pintu, atau terowongan. Bentuk koneksi pastinya belum diputuskan.

### 3.2 Skala Asteroid

**Dikonfirmasi:** Asteroid awal berukuran **kecil (Small Asteroid)**.

Arah desain: - Area ringkas dan mudah dinavigasi. - Cocok untuk
purwarupa awal. - Dapat diperluas secara bertahap. - Tidak mengharuskan
pembuatan dunia yang terlalu luas sejak awal pengembangan.

Perluasan menuju area seukuran asteroid sedang mungkin dipertimbangkan
di masa depan, tetapi belum menjadi kebutuhan yang dikonfirmasi.

### 3.3 Ekspansi Markas

**Dikonfirmasi:** Base dapat diperluas.

**Dikonfirmasi:** Pendekatan geografis menggunakan Surface Area dan
Underground Area.

**Dikonfirmasi:** Ekspansi menggunakan sistem penggalian otomatis
(Automated Excavation).

Pemain menggunakan Excavation Machine untuk membuka area asteroid baru.
Mesin bekerja secara otomatis setelah proses penggalian dimulai.

### 3.4 Mekanisme Automated Excavation

**Dikonfirmasi:** Mekanisme biaya dan proses Automated Excavation
menggunakan **Credits + Time**.

Alur proses: 1. Pemain memilih Expansion Zone yang ingin dibuka. 2.
Pemain membayar biaya penggalian menggunakan Credits. 3. Excavation
Machine mulai bekerja. 4. Proses penggalian berlangsung selama durasi
yang ditentukan. 5. Setelah proses selesai, Expansion Zone terbuka dan
dapat digunakan.

**Kebutuhan Power:** Excavation Machine tetap membutuhkan Power selama
proses penggalian berlangsung. Konsumsi energi ini merupakan kebutuhan
operasional mesin, bukan biaya resource tambahan yang dibayar terpisah.

**Tidak diperlukan untuk MVP:** Pemain tidak perlu menyediakan Materials
khusus untuk memulai penggalian.

**Dikonfirmasi --- Power Failure: Pause & Resume**

Jika Excavation Machine kehilangan Power di tengah proses: - Mesin
berhenti sementara. - Progress penggalian terakhir tetap tersimpan. -
Setelah Power kembali tersedia, mesin melanjutkan dari progress
terakhir. - Pemain tidak perlu membayar ulang biaya excavation. - Tidak
ada pengurangan progress akibat gangguan Power.

**Dikonfirmasi --- Excavation Cancellation: Partial Refund**

Pemain dapat membatalkan proses excavation yang sedang berjalan dan
menerima pengembalian sebagian Credits yang telah dibayarkan.

Aturan yang sudah dikonfirmasi: - Pembatalan proses excavation
diperbolehkan. - Pembatalan memberikan Partial Refund, bukan
pengembalian penuh. - Besar refund dihitung berdasarkan progress
excavation (Progress-based Refund). - Formula yang digunakan adalah
**Linear Refund**: semakin besar progress yang sudah diselesaikan,
semakin kecil jumlah Credits yang dikembalikan. - Perhitungan
menggunakan sisa progress secara proporsional, dikalikan Refund Rate. -
**Refund Rate dikonfirmasi sebesar 75%.**

Rumus:

`Refund = Biaya Awal × (1 − Progress) × 75%`

Dengan aturan ini, pembatalan pada progress 0% mengembalikan 75% biaya
awal. Semakin besar progress yang sudah diselesaikan, semakin kecil
refund. Pada progress 100%, tidak ada refund.

Contoh perhitungan:

    Progress Excavation   Refund dari Biaya Awal
  --------------------- ------------------------
                     0%                      75%
                    25%                   56,25%
                    50%                    37,5%
                    75%                   18,75%
                   100%                       0%

**Dikonfirmasi --- Jumlah Excavation Machine: One Active Machine**

Hanya satu Excavation Machine yang boleh menjalankan proses excavation
pada satu waktu. Pemain dapat membuka Expansion Zone secara bergantian,
bukan menjalankan beberapa proses penggalian secara paralel.

**Dikonfirmasi --- Pemindahan Excavation Machine: Portable Machine**

Excavation Machine dapat dipindahkan ke Expansion Zone lain setelah
proses excavation yang sedang berjalan selesai. Mesin yang sama
digunakan secara bergantian untuk membuka zona-zona berikutnya. Aturan
ini konsisten dengan batasan One Active Machine: hanya satu proses
excavation yang dapat berjalan pada satu waktu.

**Dikonfirmasi --- Mekanisme Pemindahan: Instant Relocation**

Pemindahan Excavation Machine ke Expansion Zone lain berlangsung secara
instan setelah proses excavation saat ini selesai. Pemindahan tidak
membutuhkan waktu tunggu maupun Credits tambahan.

**Belum diputuskan:** - Apakah ada batas minimum atau maksimum refund
selain hasil rumus di atas. - Biaya dan durasi excavation untuk setiap
Expansion Zone. - Batasan lokasi atau syarat penempatan Excavation
Machine pada zona tujuan.

**Penyederhanaan untuk MVP:** Proses penggalian dapat direpresentasikan
menggunakan timer. Simulasi penggalian fisik yang kompleks belum
diperlukan.

------------------------------------------------------------------------

### 3.5 Karakteristik Expansion Zone

**Dikonfirmasi: Hybrid Zones**

Setiap Expansion Zone memiliki lokasi, bentuk, dan struktur dasar yang
telah ditentukan (Predetermined Layout). Namun, Resource Deposit dan
beberapa karakteristik zona ditentukan secara acak ketika zona tersebut
dibuka.

Pendekatan ini menjaga geografi asteroid tetap dapat dipelajari dan
direncanakan oleh pemain, sekaligus memberikan variasi pada hasil
ekspansi.

**Dikonfirmasi --- Distribusi Resource: Hybrid Resource Distribution**

Setiap Expansion Zone memiliki satu jenis mineral utama yang telah
ditentukan. Zona tersebut juga dapat memiliki mineral tambahan dengan
jenis yang bervariasi secara acak.

Dengan demikian, setiap zona memiliki identitas resource yang dapat
dikenali, sementara variasi jenis mineral tambahan menjaga hasil
ekspansi tetap bervariasi. Jumlah total Raw Minerals dalam setiap zona
mengikuti aturan Fixed Capacity.

**Dikonfirmasi --- Fungsi Mineral: Cosmetic Variety**

Jenis mineral yang ditemukan di setiap Expansion Zone hanya menjadi
variasi visual dan identitas zona. Semua jenis mineral memiliki fungsi
ekonomi yang sama dan dikonversi menjadi resource **Raw Minerals**
dengan nilai yang sama.

Untuk MVP, perbedaan jenis mineral tidak memberikan perbedaan nilai
jual, fungsi produksi, atau kebutuhan upgrade. Sistem mineral dengan
nilai ekonomi atau fungsi unik dapat dipertimbangkan untuk pengembangan
setelah MVP.

**Dikonfirmasi --- Kapasitas Resource Deposit: Fixed Capacity**

Setiap Expansion Zone memiliki kapasitas Raw Minerals yang telah
ditentukan (Fixed Capacity). Jumlah total Raw Minerals yang tersedia
pada suatu zona tidak ditentukan secara acak ketika zona dibuka.
Kapasitas antar-zona dapat berbeda, tetapi kapasitas masing-masing zona
merupakan nilai yang telah ditetapkan dalam desain zona tersebut.

Angka kapasitas untuk setiap zona belum ditentukan.

**Dikonfirmasi --- Perilaku Resource Deposit: Infinite Deposit**

Resource Deposit tidak akan habis meskipun terus-menerus ditambang.
Kapasitas yang telah ditentukan untuk setiap Expansion Zone bukan batas
jumlah total mineral yang dapat diekstraksi sepanjang permainan,
melainkan karakteristik kapasitas zona yang ditetapkan dalam desain.

Mining dapat terus menghasilkan Raw Minerals tanpa mengurangi deposit
secara permanen. Dengan demikian, ekspansi tidak diperlukan untuk
menggantikan deposit yang habis. Alasan ekspansi dapat berasal dari
pengembangan markas, peningkatan kapasitas operasional, atau variasi
karakteristik zona.

Implikasi balancing: ekonomi perlu dikendalikan melalui faktor seperti
Mining Rate, kapasitas penyimpanan, dan kebutuhan penjualan, bukan
melalui kelangkaan deposit.

**Catatan terminologi untuk implementasi:** Istilah *Fixed Capacity* pada
bagian ini merujuk pada karakteristik kapasitas zona yang ditetapkan
dalam desain zona, bukan jumlah maksimum Raw Minerals yang dapat
diekstraksi sepanjang permainan. Aturan Infinite Deposit tetap berarti
deposit tidak berkurang atau habis akibat mining. Makna operasional
tepat dari parameter kapasitas zona masih perlu diperjelas sebelum
parameter tersebut digunakan dalam balancing atau kode.

**Implikasi desain:** - Posisi dan bentuk dasar zona bukan hasil
generasi acak penuh. - Resource Deposit dapat bervariasi antar-zona atau
antar-sesi. - Detail karakteristik apa saja yang diacak, serta aturan
distribusi dan jumlah Resource Deposit, masih perlu ditentukan.

## 4. Peran Pemain dan Sistem Manajemen

### 4.1 Hybrid Manager

**Dikonfirmasi:** Pemain memiliki peran hibrida yang menggabungkan
interaksi fisik secara langsung dan strategic management.

Pemain tidak hanya mengandalkan menu, tetapi juga tidak harus melakukan
setiap aktivitas manajemen secara fisik.

### 4.2 Management Interface

**Dikonfirmasi:** SpaceDorr menggunakan ketiga metode berikut:

-   **Physical Interaction / FPS:** Pemain bergerak di dalam markas dan
    berinteraksi dengan mesin, fasilitas, serta objek.
-   **Physical Monitor:** Monitor yang berada di dalam dunia permainan
    menampilkan informasi operasional dan menyediakan akses manajemen.
-   **Management UI:** Antarmuka manajemen yang dapat diakses tanpa
    harus selalu mendatangi monitor fisik.

Pembagian fungsi secara terperinci antara monitor fisik dan UI manajemen
umum masih perlu ditentukan.

------------------------------------------------------------------------

## 5. Mining System

### 5.1 Fully Automated Mining

**Dikonfirmasi:** Aktivitas penambangan berjalan sepenuhnya secara
otomatis.

Pemain tidak perlu menambang secara manual sebagai aktivitas utama.
Sebaliknya, pemain membangun, meningkatkan, memantau, dan merawat
fasilitas automated mining.

Tanggung jawab pemain meliputi: - Membangun Mining Drill. - Memantau
produksi. - Memastikan ketersediaan energi. - Mengelola kapasitas
penyimpanan. - Merawat mesin yang rusak. - Mengembangkan efisiensi
penambangan.

### 5.2 Alur Produksi Awal

Alur produksi yang dikonfirmasi:

1.  Mining Facility menghasilkan Raw Minerals secara otomatis.
2.  Raw Minerals langsung ditambahkan ke **Central Storage** melalui
    mekanisme **Direct-to-Storage**.
3.  Pemain menentukan jumlah Raw Minerals yang akan dijual melalui
    terminal atau Management UI.
4.  Penjualan menghasilkan Credits.
5.  Credits digunakan untuk pengembangan dan operasional perusahaan.

Untuk MVP, setiap Mining Facility tidak memiliki Local Storage
tersendiri dan tidak diperlukan transportasi fisik Raw Minerals
menggunakan conveyor atau kendaraan. Perpindahan resource ke Central
Storage berlangsung otomatis dan tidak menjadi aktivitas logistik yang
harus dikelola pemain.

**Dikonfirmasi --- Reserved Stock:** Pemain dapat menentukan jumlah
minimum Raw Minerals yang harus tetap tersimpan di Central Storage.
Penjualan tetap dilakukan secara manual melalui terminal atau Management
UI, tetapi hanya Raw Minerals yang berada di atas jumlah cadangan
tersebut yang tersedia untuk dijual. Jika stok belum melebihi jumlah
cadangan, pemain tidak dapat menjual Raw Minerals.

**Dikonfirmasi --- Central Storage Capacity:** Menggunakan
**Upgrade-based Capacity**. Central Storage memiliki kapasitas awal yang
dapat ditingkatkan melalui upgrade. Dengan demikian, kapasitas
penyimpanan menjadi salah satu aspek progression dan pemain dapat
meningkatkannya ketika kebutuhan produksi Raw Minerals bertambah.

**Baseline Pacing Awal (Dikonfirmasi — Balanced Hybrid FPS + Management):**
- **Kapasitas awal Central Storage:** **`300` Raw Minerals** (sebelumnya `200`).
- **Biaya, tahapan, dan besaran upgrade lanjutan:** masih menggunakan konfigurasi `Upgrade_CentralStorageCapacity` dan dapat di-tuning lebih lanjut.

**Dikonfirmasi --- Central Storage Full Behavior:** Menggunakan **Stop
Production**. Ketika Central Storage mencapai kapasitas maksimum, Mining
Facility berhenti memproduksi Raw Minerals. Produksi dapat dilanjutkan
setelah pemain menjual Raw Minerals atau meningkatkan kapasitas Central
Storage sehingga tersedia ruang penyimpanan kembali.

**Dikonfirmasi --- Full Storage Production Scope:** Menggunakan **Global
Stop**. Ketika Central Storage penuh, seluruh Mining Facility berhenti
memproduksi Raw Minerals secara bersamaan. Tidak ada sistem prioritas
atau penghentian produksi secara bertahap antar-fasilitas untuk MVP.

**Dikonfirmasi --- Production Recovery:** Menggunakan **Automatic
Resume**. Setelah kapasitas Central Storage kembali tersedia, seluruh
Mining Facility otomatis melanjutkan produksi Raw Minerals tanpa
memerlukan aktivasi manual dari pemain.

------------------------------------------------------------------------

### 5.3 Mining Production Monitoring

**Dikonfirmasi --- Mining Production Overview:** Menggunakan **Both
(Global Overview + Facility Overview)**.

Management UI menampilkan dua tingkat informasi produksi: - **Global
Overview:** total Raw Minerals production rate dari seluruh Mining
Facility. - **Facility Overview:** Mining Rate dari setiap Mining
Facility secara individual.

Dengan demikian, pemain dapat memantau performa produksi perusahaan
secara keseluruhan sekaligus mengevaluasi kontribusi masing-masing
fasilitas. Detail layout UI dan format angka ditunda ke tahap
implementation.

------------------------------------------------------------------------

### 5.4 Mining Rate Progression

**Dikonfirmasi --- Upgrade-based Mining Rate**

Mining Rate dapat ditingkatkan melalui upgrade Mining Facility atau
mesin mining. Dengan demikian, peningkatan produksi Raw Minerals berasal
dari perkembangan teknologi dan fasilitas pemain, bukan dari habis atau
pulihnya Resource Deposit.

**Baseline Laju Produksi Awal (Dikonfirmasi — Balanced Hybrid FPS + Management):**
- **Standard Mining Drill:** **`0.5` Raw Minerals/detik** (`30/menit`) — mengisi penuh Central Storage `300` unit dalam **`10.0 menit`**.
- **Large Mining Drill (2×):** **`1.0` Raw Minerals/detik** (`60/menit`).
- Dengan 3 drill di `Gym_MiningCoreLoop` (2 Standard + 1 Large = `2.0/detik`), Central Storage penuh dalam **`2.5 menit`**.

Detail yang masih perlu dirancang: - Biaya upgrade serta kebutuhan operasional lanjutan pada tahap mid/late-game. - Besaran peningkatan Mining Rate pada setiap level akhir.

#### 5.4.1 Struktur Upgrade Mining: Hybrid Upgrade

**Dikonfirmasi --- Hybrid Upgrade**

Sistem upgrade Mining Facility menggabungkan dua lapisan peningkatan:

1.  **Global Technology Upgrade** --- peningkatan teknologi global yang
    meningkatkan efisiensi dasar sistem mining.
2.  **Individual Facility Upgrade** --- setiap Mining Facility dapat
    ditingkatkan secara individual untuk meningkatkan performanya.

Dengan struktur ini, pemain dapat mengembangkan kemampuan mining secara
menyeluruh melalui teknologi global sekaligus menentukan fasilitas mana
yang perlu diprioritaskan untuk investasi individual.

Detail seperti jenis Global Technology, level upgrade, biaya, efek
numerik, dan batas upgrade individual masih perlu dirancang. Penerapan
sistem ini pada MVP juga perlu ditinjau agar cakupannya tetap
terkendali.

#### 5.4.2 Batas Mining Facility per Expansion Zone

**Dikonfirmasi --- Facility Limit per Zone**

Setiap Expansion Zone memiliki batas jumlah Mining Facility yang dapat
dibangun. Pemain dapat menentukan fasilitas mana yang akan dibangun
selama jumlahnya tidak melebihi batas zona tersebut.

**Dikonfirmasi --- Dasar Penentuan Limit: Size-based Limit**

Jumlah maksimum Mining Facility pada suatu Expansion Zone ditentukan
berdasarkan ukuran zona. Zona yang lebih besar dapat menampung lebih
banyak Mining Facility, sedangkan zona yang lebih kecil memiliki slot
yang lebih sedikit.

**Dikonfirmasi --- Kategori Ukuran Zona: Fixed Categories**

Expansion Zone menggunakan tiga kategori ukuran tetap: - **Small** -
**Medium** - **Large**

Setiap kategori akan memiliki jumlah slot Mining Facility yang telah
ditentukan. Zona Large memiliki slot terbanyak, Medium berada di tengah,
dan Small memiliki slot paling sedikit.

**Dikonfirmasi --- Jumlah Mining Facility Slot**

Jumlah Mining Facility maksimum untuk setiap kategori ukuran: -
**Small:** 2 Mining Facility. - **Medium:** 4 Mining Facility. -
**Large:** 6 Mining Facility.

Angka ini menjadi baseline desain dan masih dapat dievaluasi melalui
playtesting serta balancing produksi. Batas untuk fasilitas selain
Mining Facility juga masih perlu dirancang.

#### 5.4.3 Penempatan Mining Facility: Grid-based Placement

**Dikonfirmasi --- Grid-based Placement**

Mining Facility ditempatkan pada grid yang tersedia di dalam Expansion
Zone. Pemain memilih posisi fasilitas berdasarkan petak (grid cells)
yang tersedia, dengan tetap mematuhi Facility Limit zona: Small maksimum
2, Medium maksimum 4, dan Large maksimum 6 Mining Facility.

Grid-based Placement menjadi aturan penempatan khusus untuk Mining
Facility. Sistem Building secara keseluruhan tetap mengikuti keputusan
Hybrid Building System yang telah ditetapkan sebelumnya.

**Dikonfirmasi --- Hybrid Footprint**

Mining Facility standar menggunakan footprint **1×1 grid cell**. Mining
Facility yang berukuran atau berkapasitas lebih besar dapat menggunakan
beberapa grid cells. Dengan demikian, tidak semua fasilitas harus
memiliki ukuran footprint yang sama.

Facility Limit per zona (Small 2, Medium 4, Large 6) tetap menghitung
jumlah unit Mining Facility, bukan jumlah grid cells yang ditempati.
Setiap fasilitas tetap harus memiliki ruang grid yang cukup untuk
seluruh footprint-nya.

**Dikonfirmasi --- Building Rotation: 90° Rotation**

Pemain dapat memutar Mining Facility dalam kelipatan 90 derajat saat
melakukan placement. Orientasi yang tersedia adalah 0°, 90°, 180°, dan
270°. Rotasi mengikuti grid dan tidak mendukung sudut bebas.

Rotasi mengubah orientasi footprint fasilitas pada grid, sehingga sistem
harus memvalidasi apakah seluruh grid cells yang dibutuhkan tetap
tersedia setelah fasilitas diputar.

**Dikonfirmasi --- Placement Validation: Block Placement**

Mining Facility hanya dapat ditempatkan apabila seluruh footprint-nya
berada di dalam area pembangunan yang valid dan seluruh grid cells yang
dibutuhkan tersedia.

Jika posisi atau orientasi yang dipilih tidak valid, placement akan
diblokir. Pemain harus mengubah posisi atau rotasi fasilitas sebelum
dapat menyelesaikan pembangunan. Sistem tidak mengizinkan fasilitas
bertumpuk, keluar dari batas Expansion Zone, atau menempati grid cells
yang sudah digunakan.

Detail ukuran footprint untuk tiap tipe fasilitas dan aturan validasi
tambahan masih perlu dirancang.

#### 5.4.4 Biaya Pembangunan Mining Facility: Tier-based Cost

**Dikonfirmasi --- Tier-based Cost**

Biaya pembangunan Mining Facility ditentukan berdasarkan tier atau
kategori ukuran fasilitas. Fasilitas dengan tier lebih tinggi atau
ukuran lebih besar membutuhkan biaya pembangunan lebih tinggi
dibandingkan fasilitas standar.

Struktur biaya ini mengikuti pendekatan Hybrid Footprint: ukuran
footprint dan tier fasilitas menjadi dasar pengelompokan biaya
pembangunan.

**Dikonfirmasi --- Kategori Mining Facility: Two Tiers**

Mining Facility dibagi menjadi dua kategori: 1. **Standard Mining
Facility** --- kategori standar dengan footprint dasar 1×1 grid cell. 2.
**Large Mining Facility** --- kategori berukuran lebih besar yang
menggunakan beberapa grid cells dan membutuhkan biaya pembangunan lebih
tinggi daripada Standard Mining Facility.

Kedua kategori tetap dihitung sebagai satu unit Mining Facility dalam
Facility Limit zona. Keduanya juga menjadi bagian dari sistem
Upgrade-based Mining Rate dan Hybrid Upgrade yang telah dikonfirmasi.

**Dikonfirmasi --- Footprint Large Mining Facility: 2×2**

Large Mining Facility menggunakan footprint 2×2 grid cells (total 4 grid
cells). Ukuran ini membuat fasilitas Large membutuhkan ruang lebih besar
daripada Standard Mining Facility, tetapi tetap relatif compact dan
lebih mudah ditempatkan dibandingkan footprint yang lebih besar.

Ukuran footprint Standard tetap 1×1 grid cell. Kedua kategori dihitung
sebagai satu unit dalam Facility Limit zona, terlepas dari jumlah grid
cells yang ditempati.

**Dikonfirmasi --- Perbandingan Mining Rate: 2×**

Large Mining Facility memiliki Mining Rate dasar sebesar dua kali Mining
Rate dasar Standard Mining Facility.

Dengan demikian, jika Standard Mining Facility menghasilkan X Raw
Minerals per satuan waktu, Large Mining Facility menghasilkan 2X Raw
Minerals pada kondisi dasar yang setara.

Rasio ini menetapkan perbedaan produksi dasar antar-kategori.
**Dikonfirmasi --- Perbandingan Biaya Konstruksi: 2×**

Biaya konstruksi Large Mining Facility adalah dua kali biaya konstruksi
Standard Mining Facility. Jika Standard membutuhkan X Credits, Large
membutuhkan 2X Credits. Rasio biaya ini sejalan dengan perbandingan
Mining Rate dasar keduanya, yaitu 2×.

Nominal biaya aktual, detail angka produksi, serta bagaimana upgrade
memengaruhi masing-masing kategori masih perlu ditentukan.



### 5.5 Maintenance and Repair of Mining Facility

**Dikonfirmasi --- Maintenance after Damage:** Mining Facility tidak
memerlukan Periodic Maintenance. Maintenance hanya diperlukan ketika
fasilitas mengalami kerusakan akibat serangan atau bencana. Jika tidak
mengalami kerusakan, fasilitas dapat terus beroperasi tanpa perawatan
rutin.

**Dikonfirmasi --- Dampak Kerusakan terhadap Produksi:** Ketika Mining
Facility mengalami kerusakan akibat serangan atau bencana, fasilitas
tersebut berhenti menghasilkan Raw Minerals sepenuhnya. Produksi baru
berjalan kembali setelah fasilitas selesai diperbaiki.

**Dikonfirmasi --- Damage State Mining Facility:** Menggunakan **Binary
Damage State** dengan dua kondisi: - `Operational`: fasilitas berfungsi
normal dan menghasilkan Raw Minerals sesuai Mining Rate. - `Damaged`:
fasilitas berhenti menghasilkan Raw Minerals sampai selesai diperbaiki.

Untuk MVP, Mining Facility tidak menggunakan Multiple Damage Levels atau
HP-based Damage.

**Dikonfirmasi --- Repair Method:** Menggunakan **Manual Repair**.
Pemain harus mendatangi Mining Facility yang berstatus `Damaged` dan
melakukan interaksi langsung melalui FPS untuk memperbaikinya. Perbaikan
jarak jauh melalui Management UI tidak tersedia.

**Dikonfirmasi --- Repair Process:** Menggunakan **Timed Repair**.
Pemain harus mempertahankan atau melakukan interaksi selama durasi
tertentu sampai proses perbaikan selesai. Fasilitas tetap berstatus
`Damaged` dan tidak menghasilkan Raw Minerals selama proses Repair
berlangsung. Setelah durasi Repair selesai, status fasilitas berubah
menjadi `Operational` dan produksi berjalan kembali.

**Dikonfirmasi --- Repair Cost:** Menggunakan **Free Repair**. Proses
Repair tidak membutuhkan Credits atau pembayaran resource lainnya; biaya
yang dikeluarkan pemain hanya berupa waktu untuk menyelesaikan Timed
Repair.

**Dikonfirmasi --- Repair Interruption:** Menggunakan sistem
**Interruptible**. Pemain tidak mendapatkan invulnerability selama
Repair. Serangan yang mengenai atau mengganggu pemain dapat menghentikan
proses Repair, sehingga pemain perlu memperhatikan kondisi sekitar saat
memperbaiki Mining Facility.

**Dikonfirmasi --- Repair Progress After Interruption:** Menggunakan
**Progress Preserved**. Ketika proses Repair terinterupsi, progress yang
sudah dicapai tetap tersimpan. Pemain dapat kembali ke Mining Facility
dan melanjutkan Repair dari progress terakhir, tanpa harus mengulang
dari awal.

**Dikonfirmasi --- Repair Voluntary Interruption:** Menggunakan **Freely
Interruptible**. Pemain dapat menghentikan proses Repair kapan saja
secara manual tanpa penalti tambahan. Progress yang sudah dicapai tetap
tersimpan dan dapat dilanjutkan kembali ketika pemain berinteraksi lagi
dengan Mining Facility.

**Dikonfirmasi --- Repair Duration:** Menggunakan **Fixed Duration**.
Semua Mining Facility memiliki durasi Repair yang sama, tanpa perbedaan
berdasarkan tier fasilitas. Nilai awal yang diusulkan untuk prototype
adalah **10 detik**. Angka ini merupakan nilai awal untuk pengujian dan
balancing, bukan angka final yang tidak boleh diubah.

**Dikonfirmasi --- Damage Indicator:** Indikator kerusakan berbasis UI
hanya ditampilkan melalui **Management UI**. Tidak ada Damage Indicator
tambahan pada HUD ketika pemain berada di dekat fasilitas. Perubahan
visual pada Mining Facility yang rusak (Smoke + Sparks) tetap berlaku
sebagai feedback visual di dunia game.

**Dikonfirmasi --- Damage UI Detail:** Menggunakan **Status + Progress**
pada Management UI. UI menampilkan status `Damaged` beserta ikon
kerusakan. Ketika Repair sudah dimulai, UI juga menampilkan Repair
Progress sehingga pemain dapat memantau perkembangan perbaikan. Progress
tetap dapat dipantau setelah pemain menghentikan Repair atau prosesnya
terinterupsi, sesuai aturan Progress Preserved.

**Dikonfirmasi --- Repair Progress Display:** Menggunakan **Percentage +
Progress Bar**. Management UI menampilkan nilai progress dalam bentuk
persentase sekaligus progress bar visual, misalnya `45%` disertai bar
yang terisi sesuai progress.

**Dikonfirmasi --- Damage Visual Style:** Menggunakan **Simple Visual**.
Semua Mining Facility yang berstatus `Damaged` menggunakan satu jenis
feedback visual yang sama, tanpa membedakan efek berdasarkan tier
fasilitas atau jenis penyebab kerusakan.

**Dikonfirmasi --- Damage Visual Effect:** Menggunakan kombinasi
**Smoke + Sparks**. Mining Facility yang berstatus `Damaged` menampilkan
asap dan percikan listrik secara bersamaan. Kombinasi ini berlaku untuk
semua Mining Facility yang rusak, terlepas dari tier maupun penyebab
kerusakannya.

**Dikonfirmasi --- Damage Visual Timing:** Menggunakan **Hybrid
Effect**. Smoke muncul secara terus-menerus selama Mining Facility
berstatus `Damaged`, sedangkan Sparks muncul secara berkala (periodic),
bukan terus menyala. Kedua efek berhenti ketika fasilitas kembali
berstatus `Operational`.

**Dikonfirmasi --- Damage Audio Feedback:** Menggunakan **Periodic
SFX**. Suara kerusakan Mining Facility diputar secara berkala selama
fasilitas berstatus `Damaged`, bukan terus-menerus. SFX berhenti ketika
fasilitas kembali berstatus `Operational`. Jenis suara, interval
pemutaran, dan variasi audio final masih belum ditentukan.

Bentuk input/interaksi dan animasi Repair masih belum diputuskan.

## 6. Ekonomi dan Sumber Daya

### 6.1 Sumber Daya Sederhana

**Dikonfirmasi:** Ekonomi awal menggunakan dua sumber daya utama.

  ---------------------------------------------------------------------
  Sumber Daya                        Fungsi
  ---------------------------------- ----------------------------------
  Raw Minerals (Mineral Mentah)      Hasil automated mining yang dapat
                                     dijual untuk memperoleh Credits.

  Credits                            Mata uang perusahaan untuk membeli
                                     fasilitas, melakukan peningkatan,
                                     ekspansi, dan perbaikan.
  ---------------------------------------------------------------------

Jenis sumber daya tambahan belum menjadi bagian dari sistem ekonomi awal
yang dikonfirmasi.

### 6.2 Manual Selling

**Dikonfirmasi:** Penjualan dilakukan secara manual.

Pemain menentukan kapan akan menjual dan berapa banyak Raw Minerals yang
dijual melalui Trading Terminal atau Management UI.

### 6.3 Fixed Price

**Dikonfirmasi:** Raw Minerals menggunakan harga jual tetap.

Harga tidak berubah secara dinamis berdasarkan jumlah pasokan dan
permintaan pasar dalam desain saat ini.

Rumus:

`Pendapatan = Jumlah Mineral yang Dijual × Fixed Price per Unit`

**Hanya angka contoh:** Harga 10 Credits untuk setiap Raw Mineral pernah
digunakan dalam simulasi. Nilai ini belum final dan belum dikonfirmasi.

------------------------------------------------------------------------

## 7. Power System

### 7.1 Centralized Power

**Dikonfirmasi:** SpaceDorr menggunakan sistem energi terpusat
(Centralized Power).

Satu Power Generator utama memasok energi ke berbagai fasilitas di
seluruh markas.

**Dikonfirmasi --- Power Capacity Expansion:** Menggunakan **Generator
Upgrade**. Kapasitas energi ditingkatkan dengan melakukan upgrade pada
Power Generator utama. Untuk MVP, pemain tidak membangun Power Generator
tambahan; ekspansi kapasitas dilakukan melalui perkembangan generator
yang sudah ada.

Komponen konseptual: - **Power Generator:** Menghasilkan energi. -
**Power Manager:** Memantau produksi, konsumsi, dan alokasi energi. -
**Power Consumer:** Fasilitas yang membutuhkan energi untuk
beroperasi. - **Power Distribution Network:** Sistem distribusi energi
ke berbagai fasilitas.

### 7.2 Distribusi Energi Hibrida

**Dikonfirmasi:** Distribusi energi menggunakan pendekatan hibrida.

-   Fasilitas penting mendapatkan prioritas energi secara otomatis.
-   Pemain dapat mengatur prioritas fasilitas lainnya.
-   Pemain mengelola pengaturan prioritas, bukan mengatur jalur energi
    setiap mesin satu per satu.

**Dikonfirmasi --- Power Shortage Behavior:** Menggunakan
**Priority-based Power Allocation**. Ketika total kebutuhan energi
melebihi kapasitas Power Generator, distribusi daya mengikuti prioritas
fasilitas. Fasilitas dengan prioritas lebih tinggi tetap menerima daya
terlebih dahulu, sedangkan fasilitas dengan prioritas lebih rendah dapat
kehilangan pasokan ketika kapasitas tidak mencukupi.

Kategori prioritas dan aturan alokasi yang lebih terperinci masih perlu
diseimbangkan.

**Dikonfirmasi --- Power Loss Behavior:** Menggunakan **Immediate
Shutdown**. Fasilitas yang kehilangan pasokan listrik langsung berhenti
beroperasi. Fasilitas tersebut tidak menggunakan Grace Period, energi
cadangan, atau Reduced Efficiency ketika daya tidak tersedia.

**Usulan, belum dikonfirmasi:** Struktur prioritas dapat dibagi menjadi
Kritis, Tinggi, dan Normal. Contoh fasilitas serta aturan alokasinya
masih berupa usulan desain.

### 7.3 Gangguan dan Pemulihan Energi

Kerusakan Power Generator atau kapasitas energi yang tidak mencukupi
dapat mengganggu operasional fasilitas.

**Dikonfirmasi --- Power Generator Damage Source:** Menggunakan **Attack
Damage**. Power Generator dapat mengalami kerusakan akibat serangan
musuh atau disaster. Kekurangan kapasitas energi saja tidak menyebabkan
kerusakan pada generator; kondisi tersebut ditangani melalui
Priority-based Power Allocation.

**Dikonfirmasi --- Power Generator Repair Method:** Menggunakan **Manual
Repair**. Pemain harus datang langsung ke lokasi Power Generator dan
melakukan interaksi secara langsung melalui FPS untuk memperbaikinya.
Perbaikan jarak jauh melalui Management UI dan perbaikan otomatis
menggunakan Repair Drone tidak digunakan untuk MVP.

**Dikonfirmasi --- Power Generator Repair Process:** Menggunakan
**Hybrid Repair System**. Proses dasarnya mengikuti Repair System Mining
Facility: timed repair, gratis, dapat diinterupsi, dan progress
tersimpan ketika proses terhenti. Namun, durasi Repair Power Generator
lebih lama dibandingkan Mining Facility karena generator merupakan
infrastruktur utama markas. Nilai durasi pastinya ditunda ke tahap
balancing.

**Dikonfirmasi --- Power Generator Vulnerability During Repair:**
Menggunakan **Vulnerable During Repair**. Power Generator tetap dapat
menerima damage dari serangan ketika pemain sedang melakukan Repair.
Serangan yang mengganggu pemain dapat menginterupsi proses Repair,
sementara progress yang sudah terkumpul tetap dipertahankan. Dengan
demikian, pemain perlu menjaga area generator selama proses perbaikan.

**Dikonfirmasi --- Power Generator Critical Failure:** Menggunakan
**Total Power Failure**. Ketika Power Generator mengalami kerusakan
total, seluruh fasilitas kehilangan pasokan listrik dan berhenti
beroperasi sampai generator berhasil diperbaiki. Untuk MVP, tidak ada
sistem cadangan energi darurat atau perlindungan listrik khusus bagi
fasilitas kritis.

**Dikonfirmasi --- Power Generator Status Indicator:** Menggunakan
**Hybrid Indicator**. Kondisi Power Generator ditampilkan melalui: -
**Physical Indicator:** visual dan audio feedback pada Power Generator
di dalam dunia game. - **Management UI:** informasi status generator
dapat dipantau melalui antarmuka manajemen.

Detail bentuk visual, jenis audio, dan informasi status yang ditampilkan
masih ditunda ke tahap implementation.

**Dikonfirmasi --- Power Generator Damage State:** Menggunakan **Binary
State** dengan dua kondisi: - `Operational`: Power Generator berfungsi
dan memasok energi sesuai kapasitas serta aturan distribusi. -
`Damaged`: Power Generator mengalami kerusakan dan tidak dapat memasok
energi. Kondisi ini memicu Total Power Failure sampai Repair selesai.

Untuk MVP, Power Generator tidak menggunakan HP atau beberapa tingkat
kerusakan.

------------------------------------------------------------------------

## 8. Building System

### 8.1 Hybrid Building System

**Dikonfirmasi:** Penempatan bangunan menggabungkan penempatan pada
lokasi yang sudah ditentukan (predefined placement) dan penempatan bebas
(free placement).

-   Fasilitas besar atau yang memiliki peran struktural penting dapat
    menggunakan lokasi atau slot khusus.
-   Bangunan pendukung yang lebih kecil dapat ditempatkan secara bebas
    di area yang diizinkan.

Kategori bangunan, batasan penempatan, dan biaya pembangunan masih perlu
ditentukan.

### 8.2 Ekspansi

Ruang untuk bangunan baru dapat tersedia melalui ekspansi asteroid dan
proses penggalian.

Hubungan pasti antara zona hasil penggalian, slot bangunan, dan area
penempatan bebas masih perlu dirancang.

**Dikonfirmasi --- Expansion Zone Unlock Method:** Menggunakan
**Excavation Unlocks Zone**. Expansion Zone baru hanya terbuka setelah
proses Excavation pada zona tersebut selesai. Setelah terbuka, zona
dapat digunakan untuk menempatkan fasilitas melalui Universal Grid
Placement. Pembelian zona secara langsung tanpa Excavation tidak
digunakan untuk MVP.

**Dikonfirmasi --- Building Access During Excavation:** Menggunakan
**Build After Excavation**. Expansion Zone belum dapat digunakan untuk
membangun fasilitas selama proses Excavation masih berlangsung. Pemain
harus menunggu Excavation selesai dan zona berstatus Unlocked sebelum
menempatkan fasilitas di dalamnya.

### 8.3 Aturan Lokasi Fasilitas

**Dikonfirmasi --- Facility Placement Scope:** Menggunakan **All
Facilities Inside Expansion Zones**. Seluruh fasilitas markas, termasuk
fasilitas inti dan fasilitas produksi, wajib ditempatkan di dalam
Expansion Zone. Tidak ada fasilitas yang ditempatkan di luar Expansion
Zone untuk MVP.

**Dikonfirmasi --- Facility Placement Method:** Menggunakan **Universal
Grid Placement**. Seluruh fasilitas menggunakan sistem Grid Placement
yang sama di dalam Expansion Zone. Setiap fasilitas memiliki footprint
grid sesuai ukuran dan kebutuhan ruangnya. Aturan validasi penempatan
mengikuti sistem grid yang berlaku; detail footprint fasilitas selain
Mining Facility ditentukan ketika desain fasilitas tersebut dibahas.

**Dikonfirmasi --- Facility Zone Boundary:** Menggunakan **Single-Zone
Facility**. Setiap fasilitas harus ditempatkan sepenuhnya di dalam satu
Expansion Zone. Footprint fasilitas tidak boleh melewati batas atau
menggabungkan grid dari dua Expansion Zone yang berbeda.

**Dikonfirmasi --- Full Expansion Zone Response:** Menggunakan **Both:
Unlock Another Expansion Zone and Remove Existing Facilities**. Ketika
suatu Expansion Zone tidak memiliki ruang kosong yang cukup, pemain
dapat membuka Expansion Zone tambahan melalui Excavation atau membongkar
fasilitas yang sudah ada untuk membebaskan grid. Kedua pendekatan
tersedia; pemain menentukan pilihan berdasarkan kebutuhan ekspansi dan
layout markas.

------------------------------------------------------------------------

## 9. Threat & Defense System

### 9.1 Sistem Ancaman Hibrida

**Dikonfirmasi:** Kemunculan ancaman menggabungkan tiga faktor:

1.  **Berbasis Waktu:** Ancaman berpeluang muncul setelah interval waktu
    tertentu.
2.  **Acak:** Sistem memilih dari kumpulan peristiwa ancaman yang
    memenuhi syarat.
3.  **Berbasis Perkembangan:** Perkembangan perusahaan membuka atau
    memungkinkan ancaman yang lebih berbahaya.

### 9.2 Threat Director

Threat Director merupakan rancangan sistem pusat untuk memilih dan
menjadwalkan ancaman.

Tanggung jawab yang direncanakan: - Menentukan kapan ancaman dapat
muncul. - Mengidentifikasi jenis ancaman yang memenuhi syarat. - Memilih
peristiwa dan tingkat kesulitannya. - Mempertimbangkan perkembangan
perusahaan. - Menghindari terlalu banyak ancaman besar yang membebani
pemain secara bersamaan.

**Aturan yang pernah diusulkan, tetapi belum dikonfirmasi ulang:** Hanya
satu ancaman utama yang aktif pada satu waktu, kemudian diikuti periode
pemulihan.

### 9.3 Jenis Ancaman dari Konsep Awal

Catatan konsep awal mencakup:

-   Perusahaan pertambangan pesaing.
-   Space Pirates (Bajak Laut Luar Angkasa).
-   Cosmic Creature (Makhluk Kosmik).
-   Meteor atau bencana lingkungan.

Jenis-jenis tersebut merupakan bagian dari konsep awal, tetapi urutan
implementasi dan keikutsertaannya dalam MVP belum ditetapkan.

### 9.4 Pertahanan dan Konsekuensi Serangan

Game dirancang memiliki sistem base defense dan kehilangan aset sebagian
(partial asset loss).

**Dikonfirmasi --- Enemy Assault Behavior:** Menggunakan **Hybrid
Assault**. Musuh dapat menyerang pemain secara langsung maupun menyerang
fasilitas dan infrastruktur markas. Sasaran serangan bergantung pada
jenis serta perilaku musuh. Detail target priority dan variasi perilaku
masing-masing musuh ditentukan pada tahap desain AI dan balancing.

**Dikonfirmasi --- Threat Warning Behavior:** Menggunakan **Hybrid
Warning**. Sebagian ancaman memberikan peringatan sebelum serangan
dimulai, sementara ancaman lainnya dapat menyerang tanpa peringatan
awal. Ketersediaan dan bentuk peringatan ditentukan berdasarkan
karakteristik jenis ancaman. Contoh spesifik dan mekanisme peringatan
tiap ancaman ditunda ke tahap desain AI dan implementation.

**Dikonfirmasi --- Enemy Infiltration Behavior:** Menggunakan **Hybrid
Infiltration**. Ketika mencapai markas, sebagian jenis musuh dapat
langsung melakukan serangan, sementara jenis musuh lainnya harus
menembus perimeter atau pertahanan luar terlebih dahulu sebelum mencapai
area inti. Pola infiltrasi bergantung pada karakteristik jenis musuh;
detail rute, metode breach, dan perilaku spesifik ditunda ke tahap
desain AI.

**Dikonfirmasi --- Attack Consequences:** Menggunakan **Damage,
Destruction, and Theft**. Serangan musuh dapat menghasilkan tiga jenis
konsekuensi:

-   **Damage:** Fasilitas mengalami kerusakan dan dapat berhenti
    beroperasi sampai diperbaiki. Sistem Damage State dan Manual Repair
    yang telah ditetapkan tetap berlaku.
-   **Destruction:** Fasilitas dapat dihancurkan sepenuhnya oleh
    serangan tertentu. Fasilitas yang hancur tidak dapat beroperasi dan
    perlu dibangun kembali jika pemain ingin menggunakannya lagi.
-   **Theft:** Musuh dapat mencuri Raw Minerals atau aset pemain
    lainnya, sehingga pemain mengalami kehilangan sebagian sumber daya
    atau aset.

Jenis serangan yang dapat menimbulkan setiap konsekuensi, jumlah
kerugian, kemungkinan fasilitas hancur, serta aturan pencurian ditunda
ke tahap desain AI dan balancing.

**Dikonfirmasi --- Enemy Target Selection:** Menggunakan
**Priority-based Targeting**. Musuh memiliki kecenderungan
memprioritaskan target tertentu berdasarkan kepentingan atau peran
target dalam operasional markas. Fasilitas penting seperti Power
Generator dan Central Storage dapat menjadi target prioritas. Sistem ini
menetapkan kecenderungan pemilihan target, bukan jaminan bahwa seluruh
musuh akan selalu menyerang fasilitas dengan prioritas tertinggi. Bobot
prioritas dan aturan pemilihan target spesifik ditunda ke tahap desain
AI dan balancing.

**Dikonfirmasi --- Threat Resolution:** Menggunakan **Hybrid
Resolution**. Ancaman dapat berakhir melalui kondisi penyelesaian yang
berbeda, bergantung pada jenis dan objektif ancaman:

-   **Eliminate All Enemies:** Ancaman berakhir setelah seluruh musuh
    yang terlibat berhasil dikalahkan.
-   **Survive Until Retreat:** Ancaman berakhir ketika pemain berhasil
    bertahan sampai musuh mundur atau periode serangan selesai.
-   **Objective-based Resolution:** Ancaman dapat berakhir ketika
    objektif khususnya terpenuhi.

Kondisi penyelesaian spesifik untuk setiap jenis ancaman akan ditentukan
pada tahap desain encounter dan AI.

------------------------------------------------------------------------

## 10. Combat System

Konsep awal mencakup dua mode permainan:

-   Mode karakter.
-   Mode pesawat luar angkasa.

Arah desain saat ini mencakup pertarungan sudut pandang orang pertama
untuk mempertahankan markas.

**Ditunda:** Pertarungan menggunakan pesawat luar angkasa
direkomendasikan untuk tahap pengembangan berikutnya, setelah sistem
pertarungan darat dan manajemen terbukti menyenangkan.

Kontrol, senjata, AI musuh, dan hubungan antara pertarungan karakter
dengan pesawat luar angkasa masih belum ditentukan.

**Dikonfirmasi --- Player Death Rule:** Menggunakan **Player Death with
Respawn**. Pemain dapat mati akibat serangan musuh. Setelah mati, pemain
akan respawn kembali di markas dan dapat melanjutkan permainan; kematian
pemain tidak langsung mengakhiri sesi permainan. Ancaman yang sedang
berlangsung tetap berlanjut setelah pemain respawn. Detail durasi
respawn, penalti kematian, dan kondisi perlindungan pemain setelah
respawn ditunda ke tahap desain combat dan balancing.

**Dikonfirmasi --- Death Penalty:** Menggunakan **Hybrid Death
Penalty**. Kematian pemain dapat menimbulkan kehilangan resource
dan/atau equipment. Jenis resource atau equipment yang terdampak,
besaran kehilangan, serta kondisi penerapan penalti belum ditentukan dan
ditunda ke tahap desain combat dan balancing.

**Dikonfirmasi --- Respawn Location:** Menggunakan **Fixed Respawn
Point**. Pemain selalu respawn pada satu lokasi tetap di dalam markas
setelah mati. Untuk MVP, tidak ada sistem pemilihan atau perubahan
lokasi respawn. Nama dan penempatan spesifik titik respawn akan
ditentukan ketika layout markas dirancang.

**Dikonfirmasi --- Loadout System:** Menggunakan **Dynamic Loadout**.
Pemain dapat mengganti senjata dan equipment kapan saja, termasuk ketika
sedang bertempur. Detail inventory, jumlah slot, cara membawa dan
menyimpan equipment, serta batasan teknis pergantian loadout ditunda ke
tahap desain combat dan progression.

**Dikonfirmasi --- Equipment Acquisition:** Menggunakan **Hybrid
Acquisition**. Pemain dapat memperoleh senjata dan equipment melalui
pembelian menggunakan Credits maupun loot dari musuh dan eksplorasi.
Detail drop rate, loot table, harga, serta sumber equipment spesifik
ditunda ke tahap balancing dan pengembangan konten.

------------------------------------------------------------------------

## 11. Core Gameplay Loop

Alur konseptual saat ini:

1.  Automated Mining menghasilkan Raw Minerals.
2.  Sumber daya terkumpul di penyimpanan.
3.  Pemain melakukan Manual Selling untuk mendapatkan Credits.
4.  Pemain mengembangkan perusahaan, meningkatkan fasilitas, dan
    memperluas markas.
5.  Ancaman muncul berdasarkan waktu, pemilihan acak, dan perkembangan
    perusahaan.
6.  Pemain mempertahankan markas.
7.  Pemain memperbaiki dan memulihkan operasional yang terdampak.
8.  Perusahaan melanjutkan pertumbuhannya.

Alur ini merangkum hubungan antarsistem yang telah dikonfirmasi. Detail
encounter, balancing, dan variasi konten dapat dikembangkan tanpa
mengubah urutan inti permainan.

------------------------------------------------------------------------

## 12. Cakupan dan Prioritas Pengembangan Saat Ini

### 12.1 MVP Goal

MVP SpaceDorr bertujuan membuktikan satu gameplay loop yang utuh: pemain
mengoperasikan perusahaan pertambangan otomatis, mengelola dan menjual
Raw Minerals, mengembangkan markas, mempertahankan operasi dari Space
Pirates, lalu memulihkan fasilitas setelah serangan.

MVP tidak ditujukan untuk menghadirkan seluruh visi akhir SpaceDorr.
Fokusnya adalah membuktikan hubungan antara tiga pilar utama: **Mining
Management, FPS Combat, dan Base Defense**.

### 12.2 MVP Must-have Systems

1.  **Player & FPS Foundation**
    -   Pergerakan dan interaksi pemain dalam sudut pandang orang
        pertama.
    -   Interaksi fisik dengan fasilitas dan terminal.
    -   Combat dasar untuk menghadapi Space Pirates.
2.  **Mining & Economy**
    -   Mining Facility menghasilkan Raw Minerals secara otomatis.
    -   Raw Minerals masuk ke Central Storage.
    -   Storage capacity dan kondisi penuh menghentikan produksi sesuai
        aturan yang telah ditetapkan.
    -   Pemain dapat menjual Raw Minerals secara manual dengan Reserved
        Stock untuk memperoleh Credits.
    -   Credits dapat digunakan untuk pembangunan dan upgrade yang masuk
        dalam MVP.
3.  **Power & Facilities**
    -   Satu Power Generator utama memasok fasilitas.
    -   Power allocation mengikuti priority.
    -   Generator dapat mengalami kerusakan dan harus diperbaiki secara
        manual.
    -   Mining Facility memiliki Operational dan Damaged state serta
        mendukung Manual Repair.
4.  **Building & Expansion**
    -   Grid-based placement untuk fasilitas yang dipilih masuk MVP.
    -   Fasilitas harus berada di dalam Expansion Zone.
    -   Automated Excavation membuka Expansion Zone berikutnya.
    -   Untuk MVP, cukup implementasikan jumlah zona dan fasilitas yang
        diperlukan untuk membuktikan progression loop.
5.  **Threat & Defense**
    -   Satu faksi: Space Pirates.
    -   Satu basic enemy dan satu mini-boss.
    -   Encounter menguji serangan terhadap pemain dan fasilitas.
    -   Threat scheduling, warning, target selection, dan resolution
        menggunakan kerangka sistem yang sudah ditetapkan, dengan aturan
        encounter MVP yang sederhana.
6.  **Combat Progression**
    -   Dynamic Loadout: pemain dapat mengganti senjata/equipment kapan
        saja, termasuk ketika bertempur.
    -   Hybrid Acquisition: equipment dapat dibeli menggunakan Credits
        atau diperoleh melalui loot.
    -   Sumber loot MVP dibatasi pada Space Pirates dan penemuan loot
        sederhana di area asteroid yang sudah terbuka. Exploration
        sebagai gameplay mode tersendiri tetap Post-MVP.
    -   Player Death with Respawn, Fixed Respawn Point, dan Temporary
        Respawn Protection.
7.  **Interface**
    -   Management UI untuk memantau produksi, storage, power, dan
        kondisi fasilitas.
    -   Terminal atau interface yang dibutuhkan untuk selling, building,
        upgrade, dan loadout.
    -   Physical Monitor dapat dibatasi pada fungsi yang benar-benar
        mendukung core loop MVP.

### 12.3 Post-MVP

-   Spacecraft combat.
-   Rival Mining Companies sebagai faksi musuh.
-   Cosmic Creature dan boss encounter khusus.
-   Meteor dan environmental disaster.
-   Eksplorasi sebagai gameplay mode tersendiri. Catatan: aktivitas
    menemukan loot sederhana di area asteroid yang sudah dapat diakses
    tetap termasuk MVP; yang ditunda adalah exploration mode sebagai
    sistem gameplay tersendiri.
-   Banyak variasi faksi, musuh, boss, senjata, dan equipment.
-   Zona asteroid skala besar serta variasi fasilitas lanjutan.
-   Sistem loot dan progression yang lebih kompleks.

### 12.4 MVP Validation Criteria

MVP dapat dianggap berhasil membuktikan core loop apabila:

-   Pemain dapat menjalankan operasi mining dan menghasilkan Raw
    Minerals.
-   Pemain dapat menjual Raw Minerals dan menerima Credits.
-   Pemain dapat menggunakan Credits untuk melakukan setidaknya satu
    bentuk pengembangan markas.
-   Pemain dapat menghadapi Space Pirates menggunakan FPS combat.
-   Serangan dapat mengganggu operasional fasilitas.
-   Pemain dapat memperbaiki fasilitas dan memulihkan operasional.
-   Gameplay dapat berlanjut kembali setelah encounter selesai.

Kriteria ini merupakan validasi fungsional, bukan target kualitas,
balance, performa, atau jumlah konten final.

### Batas Threat & Enemy untuk MVP

Menggunakan pendekatan **Minimal Combat MVP**:

-   **Faksi musuh:** Space Pirates.
-   **Tipe musuh dasar:** satu tipe basic enemy untuk menguji combat
    loop dan perilaku serangan standar.
-   **Tipe musuh kuat:** satu tipe mini-boss sebagai peningkatan
    tantangan.
-   **Fokus encounter:** mempertahankan markas dari serangan Space
    Pirates.
-   **Perilaku yang diuji:** musuh dapat menyerang pemain dan fasilitas;
    konsekuensi serangan mengikuti aturan Damage, Destruction, dan Theft
    yang relevan dengan kemampuan tipe musuh.
-   **Post-MVP:** Rival Mining Companies, Cosmic Creature,
    meteor/disaster, faksi tambahan, serta variasi musuh dan boss
    lanjutan.

Mini-boss merupakan satu tipe musuh kuat dalam faksi Space Pirates,
bukan faksi atau sistem boss terpisah. Jumlah musuh per gelombang,
komposisi encounter, kemampuan khusus, dan balancing masih TBD.


### Klasifikasi dan Atribut Enemy

Untuk mendokumentasikan variasi enemy secara konsisten, setiap enemy
dapat dideskripsikan menggunakan tiga atribut klasifikasi berikut:

-   **Tier:** menunjukkan tingkat tantangan atau posisi enemy dalam
    hierarki kekuatan, misalnya Basic, Elite, dan Mini-Boss.
-   **Archetype:** menunjukkan peran serta kecenderungan perilaku enemy
    dalam combat, misalnya Ranged, Melee, Tank, Support, atau Disruptor.
-   **Faction:** menunjukkan kelompok atau organisasi tempat enemy
    berasal, misalnya Space Pirates.

Contoh format pendataan enemy:

```text
Enemy: [Nama Enemy]
Tier: Elite
Archetype: Ranged
Faction: Space Pirates
```

Contoh di atas merupakan **ilustrasi format atribut**, bukan enemy
roster yang sudah dikonfirmasi. Tier Elite dan Archetype Ranged belum
ditetapkan sebagai konten MVP. Ruang lingkup MVP tetap mengikuti
ketentuan Minimal Combat MVP di atas, yaitu satu basic enemy dan satu
mini-boss dari faksi Space Pirates. Daftar tier, archetype, dan
kombinasi atribut final masih dapat dikembangkan dan ditetapkan saat
Enemy Roster dirancang.

------------------------------------------------------------------------

## 13. Confirmed Design Decisions

Tabel ini menjadi acuan utama untuk keputusan yang secara eksplisit
sudah dipilih.

Ringkasan keputusan tingkat sistem yang telah dikonfirmasi:

-   **Core Identity:** Mining Management + FPS + Base Defense; pemain
    berperan sebagai Hybrid Manager.
-   **World & Expansion:** Small Asteroid dengan Surface dan
    Underground; markas menyatu dengan asteroid; Expansion Zone dibuka
    melalui Automated Excavation.
-   **Mining & Economy:** Fully Automated Mining; Raw Minerals dan
    Credits; Direct-to-Storage; Central Storage dengan Upgrade-based
    Capacity; Manual Selling, Reserved Stock, dan Fixed Price.
-   **Power:** Centralized Power; Hybrid Distribution; Priority-based
    Power Allocation; Generator Upgrade; kerusakan generator menyebabkan
    Total Power Failure sampai diperbaiki.
-   **Building:** Hybrid Building System; Universal Grid Placement;
    seluruh fasilitas berada di dalam satu Expansion Zone masing-masing.
-   **Threat & Defense:** Hybrid Threat Scheduling, Hybrid Warning,
    Hybrid Assault, Hybrid Infiltration, Priority-based Targeting, dan
    Hybrid Resolution.
-   **Combat & Progression:** FPS combat; Player Death with Respawn;
    Hybrid Death Penalty; Fixed Respawn Point; Temporary Respawn
    Protection; Dynamic Loadout; Hybrid Acquisition.
-   **Repair:** Manual, timed, free, interruptible, dan progress
    preserved; Mining Facility memakai Binary Damage State.

Rincian aturan, angka, dan pengecualian tetap mengacu pada bagian sistem
masing-masing dalam dokumen ini.

  ---------------------------------------------------------------------
                          No. Aspek Desain         Keputusan yang
                                                   Dikonfirmasi
  --------------------------- -------------------- --------------------
                            1 Identitas game       Manajemen
                                                   Pertambangan + FPS +
                                                   Base Defense

                            2 Struktur markas      Markas dapat
                                                   diperluas

                            3 Peran pemain         Hybrid Manager

                            4 Kemunculan ancaman   Hibrida: waktu,
                                                   acak, dan
                                                   perkembangan

                            5 Penempatan bangunan  Building System
                                                   Hibrida

                            6 Sistem manajemen     FPS + Physical
                                                   Monitor + Management
                                                   UI

                            7 Geografi asteroid    Permukaan + Bawah
                                                   Tanah

                            8 Skala asteroid       Small Asteroid

                            9 Penambangan          Penambangan Otomatis
                                                   Sepenuhnya

                           10 Sumber daya          Sumber Daya
                                                   Sederhana: Raw
                                                   Minerals dan Credits

                           11 Penjualan            Manual Selling

                           12 Harga mineral        Fixed Price

                           13 Pembangkit energi    Centralized Power

                           14 Distribusi energi    Hybrid Distribution

                           15 Penggalian asteroid  Automated Excavation
  ---------------------------------------------------------------------

**Detail keputusan Automated Excavation yang sudah dikonfirmasi:** biaya
menggunakan Credits + Time; Excavation Machine membutuhkan Power selama
proses; Power Failure menggunakan Pause & Resume; pemain dapat
membatalkan proses dengan Partial Refund yang dihitung berdasarkan
progress excavation (Progress-based Refund dengan formula Linear Refund
dan Refund Rate 75%); hanya satu Excavation Machine yang aktif pada satu
waktu dan mesin tersebut bersifat portable, sehingga dapat dipindahkan
secara instan ke Expansion Zone lain setelah proses saat ini selesai
tanpa biaya atau waktu tunggu tambahan.

------------------------------------------------------------------------

## 14. Remaining Design & Implementation Details

Bagian ini berisi detail yang memang belum dikonfirmasi. Daftar ini
bukan keputusan baru dan tidak membatalkan keputusan yang sudah tercatat
pada bagian sebelumnya.

### 14.1 World, Navigation, and Facilities

-   Tata letak rinci Surface Area dan Underground Area, termasuk jalur
    penghubung, lift, pintu, dan terowongan.
-   Daftar fasilitas lengkap untuk MVP selain Mining Facility, Power
    Generator, Central Storage, dan Excavation Machine.
-   Footprint, biaya, kebutuhan Power, dan aturan upgrade fasilitas
    selain Mining Facility.
-   Jumlah Expansion Zone, urutan pembukaan, serta bentuk dan ukuran
    spesifik masing-masing zona.

### 14.2 Economy, Progression, and Balancing

-   Nilai awal dan batas upgrade Central Storage.
-   Harga jual tetap Raw Minerals, biaya fasilitas, biaya upgrade, dan
    biaya excavation.
-   Kapasitas Power Generator, konsumsi Power setiap fasilitas, serta
    bobot prioritas alokasi daya.
-   Nilai Mining Rate, durasi excavation, dan parameter progression.
-   Drop rate, loot table, harga, serta sumber spesifik senjata dan
    equipment.

### 14.3 Threat, Combat, and Player Rules

Untuk MVP, implementasi kemampuan serangan setiap tipe musuh dapat
dibatasi sesuai kebutuhan encounter. Keputusan umum bahwa serangan dapat
menyebabkan Damage, Destruction, dan Theft tetap menjadi kerangka
desain, tetapi tidak berarti setiap tipe musuh harus memiliki ketiga
kemampuan tersebut.

-   Interval ancaman, periode pemulihan, komposisi musuh, dan aturan
    encounter untuk tiap ancaman.
-   Detail senjata, equipment, inventory, slot, dan aturan Dynamic
    Loadout.
-   Detail penerapan Hybrid Death Penalty, termasuk resource/equipment
    yang hilang dan besaran penalti.
-   Durasi dan aturan berakhirnya Temporary Respawn Protection.
-   Detail AI, target selection weights, rute infiltrasi, dan kondisi
    penyelesaian setiap encounter.

### 14.4 Interface, Audio, and Presentation

-   Pembagian fungsi rinci antara Physical Monitor dan Management UI.
-   Tampilan status operasional, navigasi UI, dan format informasi.
-   Detail visual dan audio untuk Power Generator serta feedback combat.
-   Input, animasi, dan feedback interaksi Repair.

### 14.5 Production and Technical Scope

-   Kontrol FPS, struktur teknis, performa, save/load, dan kebutuhan
    platform.
-   Apakah mode pemain tunggal menjadi keputusan final.
-   Jadwal produksi, pembagian milestone, dan estimasi durasi
    pengerjaan.

------------------------------------------------------------------------


## 15. Change Log

### v6.2 --- 30 Desember 2026

-   Menambahkan standar klasifikasi enemy melalui atribut Tier,
    Archetype, dan Faction.
-   Menambahkan contoh format pendataan enemy: Elite, Ranged, dan
    Space Pirates.
-   Menegaskan bahwa contoh tersebut bersifat ilustratif dan tidak
    mengubah batas konten MVP yang telah ditetapkan.

### v6.1 --- 30 Desember 2026

Editorial cleanup dan structural refinement: memperbarui status dokumen
menjadi baseline desain MVP untuk Pre-Production; merapikan pedoman
status keputusan; memperbaiki penomoran subbagian Mining System;
memindahkan detail Maintenance dan Repair Mining Facility ke bagian
Mining System; menghapus pengulangan penjelasan Large Mining Facility;
serta memperjelas catatan terminologi Fixed Capacity dan Infinite
Deposit tanpa mengubah keputusan gameplay yang telah dikonfirmasi.
Riwayat keputusan versi sebelumnya dipertahankan.

### v6.0 --- 30 Desember 2026

Finalisasi GDD untuk memulai pengembangan MVP: - Menyatukan keputusan
desain dari enam decision packages. - Menyelesaikan consistency review
pada ringkasan keputusan, daftar detail yang masih terbuka, dan Core
Gameplay Loop. - Menetapkan MVP scope serta Post-MVP scope. -
Mengonfirmasi Minimal Combat MVP: Space Pirates sebagai satu-satunya
faksi musuh, satu basic enemy, dan satu mini-boss. - Mengonfirmasi loot
sederhana dari Space Pirates dan penemuan loot di area asteroid yang
sudah dapat diakses sebagai bagian MVP; exploration mode tersendiri
tetap Post-MVP. - Mempertahankan detail angka, balancing, variasi
konten, dan implementasi teknis yang belum diputuskan sebagai
TBD/Post-MVP.

GDD v6.0 dinyatakan cukup lengkap untuk memulai pengembangan dan
pengujian MVP. Finalisasi ini tidak berarti seluruh angka balancing,
detail implementasi, atau konten Post-MVP telah ditentukan.

### v5.61 --- 30 Desember 2026

MVP Loot Scope: - Mengonfirmasi loot sederhana dari Space Pirates dan
penemuan loot sederhana di area asteroid yang sudah dapat diakses
sebagai bagian MVP. - Exploration sebagai gameplay mode tersendiri tetap
ditunda ke Post-MVP. - Hybrid Acquisition tetap berlaku: equipment dapat
dibeli menggunakan Credits maupun diperoleh melalui loot.

### v5.60 --- 30 Desember 2026

MVP Scope Validation: - Menetapkan tujuan MVP untuk membuktikan satu
gameplay loop utuh dari mining, selling, base development, defense,
hingga repair. - Mengelompokkan sistem MVP menjadi Player/FPS,
Mining/Economy, Power, Building/Expansion, Threat/Defense, Combat
Progression, dan Interface. - Menetapkan Post-MVP scope untuk spacecraft
combat, faksi dan ancaman tambahan, eksplorasi tersendiri, serta variasi
konten lanjutan. - Menambahkan validation criteria yang berfokus pada
fungsi core loop. - Memperjelas bahwa kerangka Damage, Destruction, dan
Theft tidak mewajibkan setiap tipe musuh memiliki seluruh kemampuan
tersebut. - Memperbaiki typo pada daftar faksi musuh MVP.

### v5.59 --- 30 Desember 2026

MVP Threat Scope: - Mengonfirmasi pendekatan Minimal Combat MVP. - MVP
menggunakan satu faksi musuh, Space Pirates. - MVP mencakup satu tipe
basic enemy dan satu tipe mini-boss. - Rival Mining Companies, Cosmic
Creature, meteor/disaster, dan variasi ancaman lanjutan ditunda ke
Post-MVP. - Detail komposisi encounter dan balancing tetap TBD.

### v5.58 --- 30 Desember 2026

Consistency Review: - Memperbarui status dokumen menjadi Draft
Konsolidasi. - Mengganti daftar pertanyaan lama yang sudah banyak
terjawab dengan daftar detail desain dan implementasi yang benar-benar
masih terbuka. - Menambahkan ringkasan keputusan tingkat sistem,
termasuk Dynamic Loadout dan Hybrid Acquisition. - Menghapus ringkasan
Automated Excavation yang terduplikasi. - Memperjelas bahwa Core
Gameplay Loop merangkum sistem yang telah dikonfirmasi, sementara detail
encounter dan balancing tetap terbuka.

### v5.57 --- 30 Desember 2026

Pembaruan keputusan akhir Combat & Game Rules: - Mengembalikan Loadout
System ke Dynamic Loadout: pemain dapat mengganti senjata dan equipment
kapan saja, termasuk saat bertempur. - Mengonfirmasi Hybrid Acquisition:
equipment dapat dibeli menggunakan Credits atau diperoleh melalui loot
dari musuh dan eksplorasi. - Detail inventory, slot, batasan pergantian,
harga, drop rate, dan loot table ditunda ke tahap
balancing/implementasi.

### v5.56 --- 30 Desember 2026

Koreksi keputusan Loadout System: - Mengganti keputusan sebelumnya dari
Dynamic Loadout menjadi Customizable Loadout. - Pemain memilih dan
mengganti konfigurasi senjata/equipment sebelum menghadapi ancaman. -
Pergantian loadout bebas ketika bertempur tidak termasuk dalam desain
MVP.

### v5.55 --- 30 Desember 2026

Pembaruan berdasarkan keputusan sistem loadout pemain: - Menggunakan
Dynamic Loadout. - Pemain dapat mengganti senjata dan equipment kapan
saja, termasuk ketika bertempur. - Detail inventory, penyimpanan,
akuisisi, dan mekanisme pergantian equipment ditunda.

### v5.54 --- 30 Desember 2026

Pembaruan berdasarkan keputusan perlindungan pemain setelah respawn: -
Pemain mendapatkan Temporary Respawn Protection setelah respawn. -
Perlindungan mencegah pemain menerima damage untuk sementara waktu. -
Durasi dan kondisi berakhirnya perlindungan ditunda ke desain combat dan
balancing.

### v5.53 --- 30 Desember 2026

Pembaruan berdasarkan keputusan lokasi respawn pemain: - Pemain selalu
respawn pada satu Fixed Respawn Point di dalam markas. - Tidak ada
pemilihan atau perubahan lokasi respawn untuk MVP. - Penempatan spesifik
titik respawn ditentukan saat layout markas dirancang.

**Dikonfirmasi --- Respawn Protection:** Menggunakan **Temporary Respawn
Protection**. Setelah respawn, pemain mendapatkan perlindungan sementara
yang mencegah pemain menerima damage untuk sementara waktu. Durasi
perlindungan dan kondisi berakhirnya efek tersebut ditunda ke tahap
desain combat dan balancing.

### v5.52 --- 30 Desember 2026

Pembaruan berdasarkan keputusan penalti kematian pemain: - Menggunakan
Hybrid Death Penalty. - Kematian dapat menyebabkan kehilangan resource
dan/atau equipment. - Jenis dan besaran kehilangan serta kondisi
penerapan penalti ditunda ke tahap desain combat dan balancing.

### v5.51 --- 30 Desember 2026

Pembaruan berdasarkan keputusan aturan kematian pemain: - Pemain dapat
mati akibat serangan musuh dan respawn kembali di markas. - Kematian
pemain tidak langsung mengakhiri sesi permainan. - Ancaman yang sedang
berlangsung tetap berlanjut setelah pemain respawn. - Durasi respawn,
penalti kematian, dan perlindungan setelah respawn ditunda.

### v5.50 --- 30 Desember 2026

Pembaruan berdasarkan keputusan kondisi penyelesaian ancaman: -
Menggunakan Hybrid Resolution. - Ancaman dapat berakhir setelah seluruh
musuh dikalahkan, pemain bertahan sampai musuh mundur, atau objektif
khusus terpenuhi. - Kondisi spesifik tiap jenis ancaman ditunda ke
desain encounter dan AI.

### v5.49 --- 30 Desember 2026

Pembaruan berdasarkan keputusan pemilihan target musuh: - Menggunakan
Priority-based Targeting. - Musuh cenderung memprioritaskan target
berdasarkan kepentingan atau peran dalam operasional markas. - Power
Generator dan Central Storage dapat menjadi target prioritas; bobot dan
aturan detail ditunda ke desain AI dan balancing.

### v5.48 --- 30 Desember 2026

Pembaruan berdasarkan keputusan konsekuensi serangan musuh: - Serangan
dapat menyebabkan Damage, Destruction, dan Theft. - Fasilitas rusak
berhenti beroperasi hingga diperbaiki; fasilitas hancur perlu dibangun
kembali. - Musuh dapat mencuri Raw Minerals atau aset pemain lainnya. -
Detail besaran kerugian dan aturan tiap konsekuensi ditunda ke desain AI
dan balancing.

### v5.47 --- 30 Desember 2026

Pembaruan berdasarkan keputusan perilaku infiltrasi musuh: - Menggunakan
Hybrid Infiltration. - Sebagian musuh dapat langsung menyerang; sebagian
lainnya harus menembus perimeter atau pertahanan luar terlebih dahulu. -
Detail rute, metode breach, dan perilaku spesifik ditunda ke tahap
desain AI.

### v5.46 --- 30 Desember 2026

Pembaruan berdasarkan keputusan sistem peringatan ancaman: - Menggunakan
Hybrid Warning: sebagian ancaman memberi peringatan, sebagian dapat
menyerang tanpa peringatan awal. - Bentuk dan ketersediaan peringatan
mengikuti karakteristik jenis ancaman. - Detail implementasi peringatan
tiap ancaman ditunda.

### v5.45 --- 30 Desember 2026

Pembaruan berdasarkan keputusan perilaku serangan musuh: - Menggunakan
Hybrid Assault: musuh dapat menyerang pemain maupun fasilitas markas. -
Sasaran serangan bergantung pada jenis dan perilaku musuh. - Detail
target priority dan variasi AI ditunda ke tahap desain AI dan balancing.

### v5.44 --- 30 Desember 2026

Pembaruan berdasarkan keputusan akses pembangunan selama Excavation: -
Fasilitas hanya dapat dibangun setelah Excavation selesai. - Expansion
Zone harus berstatus Unlocked sebelum dapat digunakan untuk placement.

### v5.43 --- 30 Desember 2026

Pembaruan berdasarkan keputusan penanganan Expansion Zone yang penuh: -
Pemain dapat membuka Expansion Zone tambahan melalui Excavation. -
Pemain juga dapat membongkar fasilitas yang ada untuk membebaskan
grid. - Kedua opsi tersedia sebagai pilihan pengelolaan ruang markas.

### v5.42 --- 30 Desember 2026

Pembaruan berdasarkan keputusan batas penempatan fasilitas: - Setiap
fasilitas harus berada sepenuhnya di dalam satu Expansion Zone. -
Footprint fasilitas tidak boleh melintasi atau menggabungkan dua
Expansion Zone.

### v5.41 --- 30 Desember 2026

Pembaruan berdasarkan keputusan metode pembukaan Expansion Zone: -
Expansion Zone baru terbuka setelah proses Excavation selesai. - Zona
yang sudah terbuka dapat digunakan untuk penempatan fasilitas melalui
grid. - Pembelian zona secara langsung tanpa Excavation tidak digunakan
untuk MVP.

### v5.40 --- 30 Desember 2026

Pembaruan berdasarkan keputusan metode penempatan fasilitas: - Seluruh
fasilitas menggunakan Universal Grid Placement. - Setiap fasilitas
memiliki footprint grid sesuai ukuran dan kebutuhan ruang. - Detail
footprint fasilitas selain Mining Facility ditunda hingga desain
fasilitas terkait.

### v5.39 --- 30 Desember 2026

Pembaruan berdasarkan keputusan cakupan penempatan fasilitas: - Seluruh
fasilitas markas wajib dibangun di dalam Expansion Zone. - Tidak ada
fasilitas yang ditempatkan di luar Expansion Zone untuk MVP.

### v5.38 --- 30 Desember 2026

Pembaruan berdasarkan keputusan kerentanan Power Generator saat
Repair: - Generator tetap dapat menerima damage ketika sedang
diperbaiki. - Serangan dapat menginterupsi proses Repair; progress tetap
dipertahankan.

### v5.37 --- 30 Desember 2026

Pembaruan berdasarkan keputusan Damage State Power Generator: -
Menggunakan **Binary State**: `Operational` dan `Damaged`. - Generator
dalam kondisi Damaged tidak memasok energi dan memicu Total Power
Failure sampai Repair selesai. - Tidak menggunakan HP atau beberapa
tingkat kerusakan untuk MVP.

### v5.36 --- 30 Desember 2026

Pembaruan berdasarkan keputusan indikator kondisi Power Generator: -
Menggunakan **Hybrid Indicator**. - Kondisi generator ditampilkan
melalui visual/audio feedback di dunia game dan status pada Management
UI. - Detail visual, audio, dan isi informasi ditunda ke tahap
implementation.

### v5.35 --- 30 Desember 2026

Pembaruan berdasarkan keputusan konsekuensi kerusakan total Power
Generator: - Menggunakan **Total Power Failure**. - Seluruh fasilitas
kehilangan listrik dan berhenti beroperasi sampai generator
diperbaiki. - Tidak ada Emergency Backup Power atau perlindungan daya
khusus untuk fasilitas kritis pada MVP.

### v5.34 --- 30 Desember 2026

Pembaruan berdasarkan keputusan mekanisme Repair Power Generator: -
Menggunakan **Hybrid Repair System**. - Proses dasar mengikuti Repair
System Mining Facility: timed, gratis, interruptible, dan progress
tersimpan. - Durasi Repair Power Generator lebih lama daripada Mining
Facility. - Durasi pastinya ditunda ke tahap balancing.

### v5.33 --- 30 Desember 2026

Pembaruan berdasarkan keputusan metode perbaikan Power Generator: -
Menggunakan **Manual Repair**. - Pemain harus datang langsung ke Power
Generator dan memperbaikinya melalui interaksi FPS. - Remote Repair
melalui Management UI dan Repair Drone tidak digunakan untuk MVP.

### v5.32 --- 30 Desember 2026

Pembaruan berdasarkan keputusan sumber kerusakan Power Generator: -
Menggunakan **Attack Damage**. - Power Generator dapat rusak akibat
serangan musuh atau disaster. - Kekurangan kapasitas energi tidak
menyebabkan kerusakan generator dan tetap ditangani melalui
Priority-based Power Allocation.

### v5.31 --- 30 Desember 2026

Pembaruan berdasarkan keputusan ekspansi kapasitas Power Generator: -
Menggunakan **Generator Upgrade**. - Kapasitas energi ditingkatkan
melalui upgrade Power Generator utama. - Tidak ada pembangunan Power
Generator tambahan untuk MVP.

### v5.30 --- 30 Desember 2026

Pembaruan berdasarkan keputusan perilaku fasilitas ketika kehilangan
daya: - Menggunakan **Immediate Shutdown**. - Fasilitas langsung
berhenti beroperasi ketika pasokan listrik terputus. - Tidak menggunakan
Grace Period, energi cadangan, atau Reduced Efficiency untuk MVP.

### v5.29 --- 30 Desember 2026

Pembaruan berdasarkan keputusan perilaku saat kebutuhan energi melebihi
kapasitas generator: - Menggunakan **Priority-based Power
Allocation**. - Fasilitas berprioritas lebih tinggi menerima daya
terlebih dahulu. - Fasilitas berprioritas lebih rendah dapat kehilangan
pasokan ketika daya tidak mencukupi. - Kategori prioritas dan aturan
alokasi terperinci masih ditunda untuk balancing.

### v5.28 --- 30 Desember 2026

Pembaruan berdasarkan keputusan pengelolaan stok untuk penjualan: -
Menggunakan **Reserved Stock**. - Pemain menetapkan jumlah minimum Raw
Minerals yang harus disimpan. - Hanya stok di atas jumlah cadangan yang
dapat dijual secara manual. - Jika stok tidak melebihi jumlah cadangan,
penjualan tidak dapat dilakukan.

### v5.27 --- 30 Desember 2026

Pembaruan berdasarkan keputusan Mining Production Monitoring: -
Menggunakan **Both (Global Overview + Facility Overview)**. - Management
UI menampilkan total produksi Raw Minerals dan Mining Rate setiap
fasilitas secara individual. - Detail layout dan format angka ditunda ke
tahap implementation.

### v5.26 --- 29 Desember 2026

Pembaruan berdasarkan keputusan pemulihan produksi setelah storage
penuh: - Menggunakan **Automatic Resume**. - Seluruh Mining Facility
otomatis melanjutkan produksi ketika kapasitas Central Storage tersedia
kembali. - Pemain tidak perlu mengaktifkan produksi secara manual.

### v5.25 --- 29 Desember 2026

Pembaruan berdasarkan keputusan cakupan penghentian produksi saat
storage penuh: - Menggunakan **Global Stop**. - Seluruh Mining Facility
berhenti secara bersamaan ketika Central Storage penuh. - Tidak ada
sistem prioritas atau penghentian bertahap antar-fasilitas untuk MVP.

### v5.24 --- 29 Desember 2026

Pembaruan berdasarkan keputusan perilaku saat Central Storage penuh: -
Menggunakan **Stop Production**. - Mining Facility berhenti memproduksi
saat kapasitas Central Storage penuh. - Produksi dapat berjalan kembali
setelah ruang penyimpanan tersedia.

### v5.23 --- 29 Desember 2026

Pembaruan berdasarkan keputusan kapasitas Central Storage: - Menggunakan
**Upgrade-based Capacity**. - Central Storage memiliki kapasitas awal
yang dapat ditingkatkan melalui upgrade. - Angka kapasitas, biaya, dan
tahapan upgrade ditunda ke tahap balancing.

### v5.22 --- 29 Desember 2026

Pembaruan berdasarkan keputusan distribusi Raw Minerals: - Menggunakan
**Direct-to-Storage**. - Raw Minerals dari Mining Facility otomatis
masuk ke Central Storage. - Tidak ada Local Storage per fasilitas atau
transportasi fisik untuk MVP.

### v5.21 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Duration: - Menggunakan Fixed
Duration untuk seluruh Mining Facility. - Durasi awal prototype
diusulkan 10 detik dan masih dapat disesuaikan melalui pengujian serta
balancing.

### v5.20 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Progress Display: - Repair
Progress ditampilkan dalam bentuk persentase dan progress bar. -
Keduanya muncul pada Management UI ketika Repair sudah dimulai.

### v5.19 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Indicator Location: - Damage
Indicator berbasis UI hanya tersedia di Management UI. - Tidak ada
indikator kerusakan tambahan pada HUD ketika pemain berada dekat
fasilitas. - Visual Smoke + Sparks pada fasilitas tetap menjadi feedback
visual di dunia game. - Management UI menampilkan Status + Progress.

### v5.18 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage UI Detail: - Menggunakan Status +
Progress pada UI. - UI menampilkan status Damaged dan ikon kerusakan. -
Repair Progress ditampilkan setelah proses Repair dimulai. - Progress
tetap dapat dipantau ketika Repair dihentikan atau terinterupsi. -
Detail desain ikon dan progress bar masih belum diputuskan.

### v5.17 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Audio Feedback: - Menggunakan
Periodic SFX untuk Mining Facility yang berstatus Damaged. - Suara
kerusakan diputar berkala, bukan terus-menerus. - SFX berhenti ketika
fasilitas kembali Operational. - Jenis suara dan interval pemutaran
masih belum diputuskan.

### v5.16 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Visual Timing: - Menggunakan
Hybrid Effect. - Smoke muncul terus-menerus selama fasilitas berstatus
Damaged. - Sparks muncul secara berkala selama fasilitas berstatus
Damaged. - Kedua efek berhenti ketika fasilitas kembali Operational.

### v5.15 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Visual Effect: - Menggunakan
kombinasi Smoke + Sparks untuk visual Mining Facility yang rusak. -
Semua Mining Facility yang Damaged menampilkan asap dan percikan
listrik. - Efek visual tetap sama untuk semua tier dan penyebab
kerusakan.

### v5.14 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Visual Style: - Menggunakan
Simple Visual untuk Mining Facility yang berstatus Damaged. - Semua
fasilitas menggunakan satu jenis feedback visual yang sama. - Efek tidak
dibedakan berdasarkan tier atau penyebab kerusakan. - Detail efek visual
final masih belum diputuskan.

### v5.13 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage Indicator Mining Facility: -
Menggunakan Hybrid Indicator. - Fasilitas yang berstatus Damaged
menampilkan perubahan visual. - Status kerusakan juga ditampilkan
melalui UI/Management UI. - Pemain dapat mengenali kerusakan dari dekat
maupun memantaunya melalui UI.

### v5.12 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Voluntary Interruption: -
Menggunakan Freely Interruptible. - Pemain dapat menghentikan Repair
kapan saja secara manual tanpa penalti tambahan. - Progress Repair tetap
tersimpan dan dapat dilanjutkan kembali.

### v5.11 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Progress After Interruption: -
Menggunakan Progress Preserved. - Progress Repair tetap tersimpan ketika
proses terinterupsi. - Pemain dapat melanjutkan Repair dari progress
terakhir tanpa mengulang dari awal.

### v5.10 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Interruption Mining Facility: -
Menggunakan sistem Interruptible. - Pemain tidak kebal terhadap serangan
selama Repair. - Serangan yang mengenai atau mengganggu pemain dapat
menghentikan proses Repair. - Nasib progress Repair setelah interupsi
masih belum diputuskan.

### v5.9 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Cost Mining Facility: - Repair
menggunakan Free Repair dan tidak membutuhkan Credits. - Biaya yang
dikeluarkan pemain hanya waktu untuk menyelesaikan Timed Repair. -
Durasi pasti, bentuk input, dan animasi Repair masih belum diputuskan.

### v5.8 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Process Mining Facility: -
Menggunakan Timed Repair. - Pemain mempertahankan atau melakukan
interaksi FPS selama durasi tertentu. - Fasilitas tetap Damaged dan
tidak berproduksi selama proses Repair. - Setelah Repair selesai,
fasilitas kembali Operational dan produksi berjalan. - Durasi pasti,
bentuk input, biaya, dan animasi Repair masih belum diputuskan.

### v5.7 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Repair Method Mining Facility: -
Menggunakan Manual Repair melalui interaksi FPS secara langsung. -
Pemain harus mendatangi fasilitas yang berstatus Damaged. - Management
UI hanya menampilkan status kerusakan dan tidak menyediakan perbaikan
jarak jauh. - Produksi kembali berjalan setelah Repair selesai. - Biaya,
durasi, dan detail interaksi Repair masih belum diputuskan.

### v5.6 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Damage State Mining Facility: - Mining
Facility menggunakan Binary Damage State. - Kondisi yang tersedia adalah
Operational dan Damaged. - Damaged menghentikan produksi sampai Repair
selesai. - Multiple Damage Levels dan HP-based Damage tidak digunakan
pada MVP.

### v5.5 --- 29 Desember 2026

Pembaruan berdasarkan keputusan dampak kerusakan Mining Facility: -
Mining Facility yang mengalami kerusakan berhenti menghasilkan Raw
Minerals. - Produksi kembali berjalan setelah fasilitas selesai
diperbaiki.

### v5.4 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Maintenance Mining Facility: -
Menggunakan Maintenance after Damage. - Tidak ada Periodic
Maintenance. - Perbaikan hanya diperlukan setelah fasilitas mengalami
kerusakan akibat serangan atau bencana. - Detail damage dan repair
system masih TBD.

### v5.3 --- 29 Desember 2026

Pembaruan berdasarkan keputusan biaya Demolition: - Demolition Mining
Facility menggunakan Free Demolition. - Tidak ada biaya Credits tambahan
untuk menghancurkan fasilitas. - Konsekuensi ekonomi tetap berasal dari
Partial Refund 50%.

### v5.2 --- 29 Desember 2026

Pembaruan berdasarkan keputusan ketersediaan Demolition: - Demolition
menggunakan Always Available untuk Mining Facility yang sedang
beroperasi. - Fasilitas tidak perlu di-shutdown sebelum Demolition. -
Larangan Demolition selama proses Upgrade tetap berlaku.

### v5.1 --- 29 Desember 2026

Pembaruan berdasarkan keputusan dampak Demolition terhadap produksi: -
Demolition menggunakan Immediate Production Loss. - Mining Rate
fasilitas yang dihancurkan langsung dihapus dari total produksi Raw
Minerals. - Tidak ada Delayed Production Loss atau Production
Redistribution otomatis.

### v5.0 --- 29 Desember 2026

Pembaruan berdasarkan keputusan grid release setelah Demolition: -
Demolition menggunakan Instant Grid Release. - Seluruh grid cells
langsung tersedia kembali setelah fasilitas dihancurkan. - Tidak ada
Debris Cleanup atau grid lock setelah Demolition.

### v4.9 --- 29 Desember 2026

Pembaruan berdasarkan keputusan konfirmasi Demolition: - Demolition
menggunakan Confirmation Only. - Dialog konfirmasi ditampilkan sebelum
fasilitas dihancurkan. - Setelah dikonfirmasi, fasilitas langsung
dihancurkan dan Partial Refund diberikan. - Tidak ada Demolition
Countdown.

### v4.8 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Separate Refund: - Upgrade Cancellation
Refund dan Demolition Refund diproses secara terpisah. - Setelah upgrade
dibatalkan, Demolition Refund dihitung dari biaya konstruksi Standard
saja. - Upgrade Cost tidak dihitung kembali sebagai dasar Demolition
Refund, sehingga tidak terjadi refund ganda.

### v4.7 --- 29 Desember 2026

Pembaruan berdasarkan keputusan demolition selama upgrade: - Mining
Facility tidak dapat dihancurkan selama proses upgrade berlangsung. -
Pemain harus menyelesaikan atau membatalkan upgrade terlebih dahulu. -
Demolition dapat dilakukan setelah tidak ada proses upgrade aktif.

### v4.6 --- 29 Desember 2026

Pembaruan berdasarkan keputusan dasar perhitungan demolition refund: -
Refund Large hasil upgrade dihitung dari Total Construction Cost. -
Total Construction Cost mencakup biaya pembangunan Standard dan biaya
upgrade menjadi Large. - Dasar refund disetarakan dengan Large yang
dibangun langsung.

### v4.5 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Demolition Refund Rate: - Demolition
Refund Rate ditetapkan sebesar 50% dari biaya konstruksi fasilitas. -
Berlaku untuk Standard dan Large Mining Facility. - Dasar perhitungan
refund untuk Large hasil upgrade masih TBD.

### v4.4 --- 29 Desember 2026

Pembaruan berdasarkan keputusan demolition Mining Facility: - Standard
dan Large Mining Facility dapat dihancurkan oleh pemain. - Demolition
memberikan Partial Refund dari biaya konstruksi. - Persentase refund dan
perlakuan biaya untuk Large hasil upgrade masih TBD.

### v4.3 --- 29 Desember 2026

Pembaruan berdasarkan keputusan downgrade Mining Facility: - Large
Mining Facility tidak dapat di-downgrade menjadi Standard. - Upgrade
Standard menjadi Large bersifat satu arah untuk MVP.

### v4.2 --- 29 Desember 2026

Pembaruan berdasarkan keputusan pembulatan Partial Refund: - Hasil
refund menggunakan Round Down (Floor). - Nilai Credits hasil refund
selalu dibulatkan ke bawah ke bilangan bulat terdekat.

### v4.1 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Refund Rate upgrade: - Refund Rate
ditetapkan sebesar 75% (0,75). - Refund maksimum pada progress 0% adalah
75% dari Upgrade Cost. - Aturan pembulatan hasil refund ke bilangan
Credits bulat masih TBD.

### v4.0 --- 29 Desember 2026

Pembaruan berdasarkan keputusan formula refund upgrade: - Partial Refund
menggunakan Linear Refund. - Formula: Refund = UpgradeCost × (1 −
Progress) × RefundRate. - Nilai RefundRate masih TBD.

### v3.9 --- 29 Desember 2026

Pembaruan berdasarkan keputusan metode refund upgrade: - Pembatalan
upgrade Standard menjadi Large menggunakan Progress-based Refund. -
Refund berkurang seiring bertambahnya progress upgrade. - Formula dan
persentase refund maksimum masih TBD.

### v3.8 --- 29 Desember 2026

Pembaruan berdasarkan keputusan pembatalan upgrade: - Upgrade Standard
menjadi Large dapat dibatalkan saat sedang berlangsung. - Pembatalan
memberikan Partial Refund. - Besaran dan metode perhitungan refund masih
TBD.

### v3.7 --- 29 Desember 2026

Pembaruan berdasarkan keputusan nilai durasi upgrade: - Upgrade Standard
Mining Facility menjadi Large Mining Facility membutuhkan waktu tetap 2
menit.

### v3.6 --- 29 Desember 2026

Pembaruan berdasarkan keputusan durasi upgrade: - Upgrade Standard
menjadi Large menggunakan Fixed Duration. - Durasi tidak dipengaruhi
Facility Level atau Global Technology Upgrade. - Nilai durasi aktual
masih TBD.

### v3.5 --- 29 Desember 2026

Pembaruan berdasarkan keputusan produksi selama upgrade: - Mining
Facility menghentikan produksi Raw Minerals selama upgrade Standard
menjadi Large. - Produksi kembali berjalan setelah proses upgrade
selesai.

### v3.4 --- 29 Desember 2026

Pembaruan berdasarkan keputusan relokasi saat upgrade Standard menjadi
Large: - Objek yang menghalangi footprint 2×2 harus dipindahkan secara
manual oleh pemain. - Sistem tidak melakukan Auto Relocation. - Upgrade
baru dapat dimulai setelah area tujuan valid dan kosong.

### v3.3 --- 29 Desember 2026

Pembaruan berdasarkan keputusan konversi tipe Mining Facility: -
Standard Mining Facility dapat di-upgrade menjadi Large Mining
Facility. - Upgrade memerlukan biaya tambahan. - Area tujuan harus
memenuhi footprint Large 2×2 dan lolos validasi placement. - Biaya,
durasi, dan dampak terhadap produksi selama upgrade masih TBD.

### v3.2 --- 29 Desember 2026

Pembaruan berdasarkan keputusan batas level upgrade Mining Facility: -
Standard dan Large memiliki level upgrade maksimum yang sama. - Keduanya
menggunakan Hybrid Upgrade: Global Technology Upgrade dan Individual
Facility Upgrade. - Tidak ada jalur atau batas level upgrade eksklusif
untuk Large pada MVP.

### v3.1 --- 29 Desember 2026

Pembaruan berdasarkan keputusan biaya konstruksi Mining Facility: -
Large Mining Facility membutuhkan 2× Credits dibandingkan Standard.

**Dikonfirmasi --- Batas Level Upgrade:** Standard dan Large Mining
Facility menggunakan batas level upgrade maksimum yang sama. Keduanya
juga mengikuti sistem Hybrid Upgrade yang sama, yaitu Global Technology
Upgrade dan Individual Facility Upgrade. Perbedaan kedua kategori tetap
berasal dari footprint, biaya konstruksi, dan Mining Rate dasar; bukan
dari batas level upgrade yang berbeda. - Rasio biaya sejalan dengan
rasio Mining Rate dasar (2×). - Nominal biaya aktual masih perlu
ditentukan.

**Dikonfirmasi --- Upgrade Standard menjadi Large:**

**Dikonfirmasi --- Downgrade Large menjadi Standard:** Downgrade tidak
tersedia. Setelah Standard Mining Facility berhasil di-upgrade menjadi
Large Mining Facility, pemain tidak dapat mengembalikannya menjadi
Standard. Untuk MVP, perubahan ini bersifat satu arah. Standard Mining
Facility dapat di-upgrade langsung menjadi Large Mining Facility.
Upgrade memerlukan pembayaran biaya tambahan dan area penempatan harus
memenuhi footprint Large sebesar 2×2 grid cells. Dengan demikian,
upgrade hanya dapat dilakukan jika seluruh footprint tujuan valid dan
tidak bertabrakan dengan fasilitas atau objek lain.

**Dikonfirmasi --- Demolition Mining Facility:** Pemain dapat
menghancurkan Standard maupun Large Mining Facility. Demolition
memberikan **Partial Refund** dari biaya konstruksi fasilitas.
**Dikonfirmasi --- Demolition Refund Rate: 50%.** Saat Mining Facility
dihancurkan, pemain menerima kembali 50% dari biaya konstruksi
fasilitas. Aturan ini berlaku untuk Standard maupun Large Mining
Facility. Perlakuan biaya konstruksi untuk Large yang berasal dari
upgrade Standard masih perlu ditentukan.

**Dikonfirmasi --- Biaya Demolition:** Menggunakan **Free Demolition**.
Pemain tidak membayar Credits tambahan untuk menghancurkan Mining
Facility. Konsekuensi ekonomi Demolition hanya berasal dari Partial
Refund sebesar 50% dari dasar biaya konstruksi yang berlaku.

**Dikonfirmasi --- Konfirmasi Demolition:** Demolition menggunakan
**Confirmation Only**. Sebelum fasilitas dihancurkan, sistem menampilkan
dialog konfirmasi kepada pemain. Jika pemain menyetujui, fasilitas
langsung dihancurkan dan Partial Refund diberikan sesuai aturan
Demolition Refund. Tidak ada Demolition Countdown atau proses
penghancuran yang berlangsung setelah konfirmasi.

**Dikonfirmasi --- Ketersediaan Demolition saat Fasilitas Beroperasi:**
Menggunakan **Always Available**. Pemain dapat melakukan Demolition
terhadap Mining Facility kapan saja selama fasilitas tersebut tidak
sedang menjalani proses Upgrade. Fasilitas tidak perlu dimatikan atau
di-shutdown terlebih dahulu. Setelah pemain menyetujui dialog
Confirmation Only, fasilitas langsung dihancurkan dan kontribusi Mining
Rate-nya langsung dihentikan.

**Dikonfirmasi --- Grid Release setelah Demolition:** Menggunakan
**Instant Grid Release**. Begitu Demolition dikonfirmasi dan fasilitas
dihancurkan, seluruh grid cells yang sebelumnya ditempati fasilitas
langsung kembali tersedia untuk Building Placement. Tidak ada Debris
Cleanup atau penguncian grid setelah Demolition.

**Dikonfirmasi --- Dampak Demolition terhadap Mining Production:**
Menggunakan **Immediate Production Loss**. Ketika Mining Facility
dihancurkan, kontribusi Mining Rate fasilitas tersebut langsung
dihilangkan dari total produksi Raw Minerals. Tidak ada jeda waktu dan
produksi tidak dialihkan secara otomatis ke Mining Facility lain.

**Dikonfirmasi --- Dasar Demolition Refund untuk Large hasil Upgrade:**
Refund 50% dihitung dari **Total Construction Cost**, yaitu total biaya
pembangunan Standard Mining Facility ditambah biaya upgrade menjadi
Large Mining Facility. Dengan demikian, Large hasil upgrade dan Large
yang dibangun langsung menggunakan dasar perhitungan refund yang setara.

**Dikonfirmasi --- Relokasi saat Upgrade:** Jika area footprint 2×2
untuk Large Mining Facility terhalang oleh fasilitas atau objek lain,
pemain harus melakukan Manual Relocation terhadap objek yang menghalangi
sebelum upgrade dapat dimulai. Sistem tidak memindahkan objek secara
otomatis. Setelah area tujuan kosong dan memenuhi validasi placement,
upgrade dapat dilakukan.

**Dikonfirmasi --- Produksi selama Upgrade:** Mining Facility berhenti
menghasilkan Raw Minerals selama proses upgrade Standard menjadi Large.
Produksi baru berjalan kembali setelah proses upgrade selesai.

**Dikonfirmasi --- Durasi Upgrade:** Upgrade Standard Mining Facility
menjadi Large Mining Facility menggunakan Fixed Duration. Durasi proses
selalu sama dan tidak dipengaruhi oleh Facility Level maupun Global
Technology Upgrade. Nilai durasi aktual masih perlu ditentukan.

Durasi Fixed Duration yang ditetapkan adalah **2 menit** untuk setiap
upgrade Standard Mining Facility menjadi Large Mining Facility.

**Dikonfirmasi --- Pembatalan Upgrade:** Pemain dapat membatalkan
upgrade Standard menjadi Large yang sedang berlangsung. Pembatalan
menggunakan sistem **Partial Refund**, sehingga hanya sebagian Credits
yang dibayarkan untuk upgrade akan dikembalikan. Besaran refund dan
metode perhitungannya masih perlu ditentukan.

**Dikonfirmasi --- Demolition saat Upgrade:** Mining Facility tidak
dapat dihancurkan selama proses upgrade Standard menjadi Large masih
berlangsung. Pemain harus menyelesaikan upgrade atau membatalkannya
terlebih dahulu. Setelah proses upgrade tidak lagi aktif, opsi
Demolition dapat digunakan sesuai aturan Partial Refund.

**Dikonfirmasi --- Separate Refund setelah Upgrade Cancellation:** Jika
pemain membatalkan upgrade Standard menjadi Large lalu melakukan
Demolition, kedua refund diproses secara terpisah. Pertama, pemain
menerima Upgrade Cancellation Refund berdasarkan Linear Refund (Refund
Rate 75%) dari Upgrade Cost. Setelah pembatalan selesai, Demolition
Refund dihitung berdasarkan biaya konstruksi Standard Mining Facility
saja (Demolition Refund Rate 50%). Biaya upgrade yang telah
diperhitungkan dalam Upgrade Cancellation Refund tidak dihitung kembali
sebagai dasar Demolition Refund. Aturan ini mencegah refund ganda atas
biaya upgrade yang sama.

**Dikonfirmasi --- Metode Perhitungan Refund Upgrade:** Partial Refund
dihitung menggunakan **Progress-based Refund**. Besaran Credits yang
dikembalikan bergantung pada progress upgrade saat pembatalan dilakukan.
Semakin jauh progress upgrade, semakin kecil jumlah refund. Formula
refund dan persentase refund maksimum masih perlu ditentukan.

Formula yang digunakan adalah **Linear Refund**:

**Dikonfirmasi --- Refund Rate: 75% (0,75).** Pada progress 0%, pemain
mendapatkan kembali maksimal 75% dari Upgrade Cost. Contoh untuk Upgrade
Cost sebesar 1.000 Credits: refund pada progress 0% = 750 Credits; 25% =
562,5; 50% = 375; 75% = 187,5; dan 100% = 0 Credits.

**Dikonfirmasi --- Pembulatan Refund: Round Down (Floor).** Hasil
perhitungan refund selalu dibulatkan ke bawah ke bilangan Credits bulat
terdekat. Contoh: 562,5 menjadi 562 Credits dan 187,5 menjadi 187
Credits.

`Refund = UpgradeCost × (1 − Progress) × RefundRate`

`Progress` menggunakan nilai antara 0 dan 1. Dengan formula ini, refund
turun secara proporsional seiring bertambahnya progress upgrade. Nilai
`RefundRate` masih perlu ditentukan.

Besaran biaya upgrade, durasi proses, serta perlakuan terhadap produksi
selama upgrade masih perlu ditentukan.

### v3.0 --- 29 Desember 2026

Pembaruan berdasarkan keputusan perbandingan Mining Rate: - Large Mining
Facility memiliki Mining Rate dasar 2× Standard Mining Facility. -
Perbandingan berlaku pada kondisi dasar yang setara. - Angka produksi
aktual dan detail pengaruh upgrade masih perlu ditentukan.

### v2.9 --- 29 Desember 2026

Pembaruan berdasarkan keputusan footprint Large Mining Facility: -
Standard Mining Facility menggunakan footprint 1×1 grid cell. - Large
Mining Facility menggunakan footprint 2×2 grid cells (4 cells). - Kedua
kategori tetap dihitung sebagai satu unit dalam Facility Limit. -
Nominal biaya dan perbedaan performa masih perlu ditentukan.

### v2.8 --- 29 Desember 2026

Pembaruan berdasarkan keputusan kategori Mining Facility: - Mining
Facility memiliki dua tier: Standard dan Large. - Standard menggunakan
footprint dasar 1×1 grid cell. - Large menggunakan beberapa grid cells
dan memiliki biaya pembangunan lebih tinggi. - Keduanya dihitung sebagai
satu unit dalam Facility Limit. - Nominal biaya, footprint pasti Large,
dan perbedaan performa masih perlu ditentukan.

### v2.7 --- 29 Desember 2026

Pembaruan berdasarkan keputusan biaya pembangunan Mining Facility: -
Biaya pembangunan menggunakan Tier-based Cost. - Fasilitas dengan tier
atau ukuran lebih besar membutuhkan biaya lebih tinggi daripada
fasilitas standar. - Detail tier, nominal Credits, dan hubungan tier
dengan footprint serta Mining Rate masih perlu ditentukan.

### v2.6 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Placement Validation: - Menggunakan
Block Placement. - Fasilitas hanya dapat ditempatkan jika seluruh
footprint berada di area valid dan grid cells tersedia. - Placement
diblokir jika fasilitas bertumpuk, keluar dari batas zona, atau
menempati grid yang sudah digunakan. - Pemain perlu mengubah posisi atau
rotasi hingga placement valid.

### v2.5 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Building Rotation: - Mining Facility
dapat diputar dalam kelipatan 90 derajat. - Orientasi yang tersedia: 0°,
90°, 180°, dan 270°. - Rotasi mengikuti grid dan tidak mendukung sudut
bebas. - Placement validation harus memeriksa footprint setelah rotasi.

### v2.4 --- 29 Desember 2026

Pembaruan berdasarkan keputusan ukuran footprint Mining Facility: -
Sistem menggunakan Hybrid Footprint. - Mining Facility standar
menggunakan footprint 1×1 grid cell. - Mining Facility yang lebih besar
dapat menggunakan beberapa grid cells. - Facility Limit tetap menghitung
jumlah unit fasilitas, bukan jumlah grid cells. - Ukuran footprint tiap
tipe fasilitas dan aturan penempatan rinci masih perlu ditentukan.

### v2.3 --- 29 Desember 2026

Pembaruan berdasarkan keputusan penempatan Mining Facility: - Mining
Facility menggunakan Grid-based Placement di dalam Expansion Zone. -
Penempatan tetap mengikuti Facility Limit: Small 2, Medium 4, Large 6. -
Building System secara keseluruhan tetap menggunakan Hybrid Building
System. - Ukuran grid, footprint fasilitas, rotasi, dan validasi
penempatan masih perlu ditentukan.

### v2.2 --- 29 Desember 2026

Pembaruan berdasarkan keputusan jumlah Mining Facility Slot: - Small
memiliki maksimum 2 Mining Facility. - Medium memiliki maksimum 4 Mining
Facility. - Large memiliki maksimum 6 Mining Facility. - Angka slot
menjadi baseline dan dapat dievaluasi melalui playtesting.

### v2.1 --- 29 Desember 2026

Pembaruan berdasarkan keputusan kategori ukuran Expansion Zone: - Ukuran
zona menggunakan tiga Fixed Categories: Small, Medium, dan Large. -
Setiap kategori akan memiliki jumlah slot Mining Facility yang tetap. -
Large memiliki slot terbanyak, Medium di tengah, dan Small paling
sedikit. - Jumlah slot per kategori masih perlu ditentukan.

### v2.0 --- 29 Desember 2026

Pembaruan berdasarkan keputusan penentuan Facility Limit: - Facility
Limit Mining Facility menggunakan Size-based Limit. - Zona yang lebih
besar dapat menampung lebih banyak Mining Facility. - Rumus, kategori
ukuran, dan jumlah slot setiap kategori masih perlu ditentukan.

### v1.9 --- 29 Desember 2026

Pembaruan berdasarkan keputusan batas Mining Facility: - Setiap
Expansion Zone memiliki Facility Limit untuk jumlah Mining Facility. -
Pemain dapat menentukan penempatan fasilitas selama tidak melampaui
batas zona. - Jumlah batas dan apakah nilainya seragam atau berbeda
antar-zona masih perlu ditentukan.

### v1.8 --- 29 Desember 2026

Pembaruan berdasarkan keputusan cakupan Upgrade Mining: - Sistem upgrade
menggunakan Hybrid Upgrade. - Global Technology Upgrade meningkatkan
efisiensi dasar sistem mining. - Individual Facility Upgrade
memungkinkan setiap Mining Facility ditingkatkan secara terpisah. -
Detail level, biaya, efek, dan cakupan MVP masih perlu dirancang.

### v1.7 --- 29 Desember 2026

Pembaruan berdasarkan keputusan Mining Rate: - Mining Rate menggunakan
pendekatan Upgrade-based. - Pemain dapat meningkatkan produksi melalui
upgrade Mining Facility atau mesin mining. - Jalur upgrade, biaya,
level, dan besaran peningkatan masih perlu dirancang.

### v1.6 --- 29 Desember 2026

Pembaruan berdasarkan keputusan perilaku Resource Deposit: - Resource
Deposit menggunakan Infinite Deposit. - Penambangan tidak mengurangi
deposit secara permanen dan Raw Minerals dapat terus dihasilkan. -
Ekspansi tidak diperlukan untuk menggantikan deposit yang habis. -
Balancing ekonomi perlu mempertimbangkan Mining Rate, kapasitas
penyimpanan, dan kebutuhan penjualan.

### v1.5 --- 28 Desember 2026

Pembaruan berdasarkan keputusan kapasitas Resource Deposit: - Setiap
Expansion Zone menggunakan Fixed Capacity untuk total Raw Minerals. -
Jumlah Raw Minerals pada suatu zona ditentukan sebelumnya, bukan diacak
saat zona dibuka. - Kapasitas dapat berbeda antar-zona; angka pastinya
masih perlu ditentukan. - Jenis mineral tambahan tetap dapat bervariasi
secara acak, tetapi tidak mengubah nilai ekonomi mineral untuk MVP.

### v1.4 --- 28 Desember 2026

Pembaruan berdasarkan keputusan fungsi jenis mineral: - Jenis mineral
menjadi Cosmetic Variety. - Semua jenis mineral memiliki nilai dan
fungsi ekonomi yang sama. - Seluruh mineral dikonversi menjadi resource
Raw Minerals. - Perbedaan nilai jual atau fungsi unik antar-mineral
tidak termasuk dalam MVP.

### v1.3 --- 28 Desember 2026

Pembaruan berdasarkan keputusan distribusi Resource Deposit: - Setiap
Expansion Zone memiliki satu jenis mineral utama yang telah
ditentukan. - Mineral tambahan dapat muncul dengan jenis dan jumlah yang
bervariasi secara acak. - Aturan jumlah slot mineral, peluang
kemunculan, dan kuantitas deposit masih perlu dirancang.

### v1.2 --- 28 Desember 2026

Pembaruan berdasarkan keputusan karakteristik Expansion Zone: -
Expansion Zone menggunakan pendekatan Hybrid Zones. - Lokasi, bentuk,
dan struktur dasar zona telah ditentukan. - Resource Deposit dan
beberapa karakteristik zona ditentukan secara acak saat zona dibuka. -
Detail elemen acak dan aturan distribusinya masih perlu dirancang.

### v1.1 --- 28 Desember 2026

Pembaruan berdasarkan keputusan mekanisme pemindahan Excavation
Machine: - Pemindahan menggunakan Instant Relocation. - Mesin dapat
langsung dipindahkan setelah excavation selesai. - Pemindahan tidak
membutuhkan waktu tunggu maupun Credits tambahan.

### v1.0 --- 28 Desember 2026

Pembaruan berdasarkan keputusan pemindahan Excavation Machine: -
Excavation Machine menggunakan pendekatan Portable Machine. - Mesin
dapat dipindahkan ke Expansion Zone lain setelah proses excavation saat
ini selesai. - Satu mesin digunakan secara bergantian; proses excavation
paralel tetap tidak diperbolehkan. - Detail waktu dan batasan pemindahan
mesin masih perlu ditentukan.

### v0.9 --- 28 Desember 2026

Pembaruan berdasarkan keputusan jumlah Excavation Machine: - Hanya satu
Excavation Machine yang dapat menjalankan excavation pada satu waktu. -
Proses penggalian beberapa Expansion Zone dilakukan secara bergantian,
bukan paralel. - Aturan apakah mesin dapat dipindahkan antar-zona masih
perlu ditentukan.

### v0.8 --- 28 Desember 2026

Pembaruan berdasarkan keputusan Refund Rate: - Refund Rate untuk Linear
Refund ditetapkan sebesar 75%. - Rumus refund menggunakan biaya awal,
sisa progress, dan Refund Rate 75%. - Contoh hasil refund untuk beberapa
tingkat progress ditambahkan ke bagian Automated Excavation.

### v0.7 --- 28 Desember 2026

Pembaruan berdasarkan keputusan formula Partial Refund: - Perhitungan
refund menggunakan Linear Refund. - Refund dihitung dari biaya awal,
sisa progress, dan Refund Rate. - Nilai Refund Rate masih belum
ditentukan.

### v0.6 --- 28 Desember 2026

Pembaruan berdasarkan keputusan perhitungan Partial Refund: - Refund
pembatalan excavation menggunakan metode Progress-based Refund. - Rumus
dan persentase refund final masih perlu ditentukan.

### v0.5 --- 28 Desember 2026

Pembaruan berdasarkan keputusan Excavation Cancellation: - Pemain dapat
membatalkan proses excavation. - Pembatalan menggunakan mekanisme
Partial Refund. - Persentase dan rumus pengembalian Credits masih perlu
ditentukan.

### v0.4 --- 28 Desember 2026

Pembaruan berdasarkan keputusan Power Failure pada Excavation Machine: -
Proses penggalian berhenti sementara ketika Power terputus. - Progress
terakhir tetap tersimpan. - Penggalian dilanjutkan dari progress
terakhir setelah Power kembali. - Tidak ada biaya excavation yang harus
dibayar ulang dan tidak ada progress penalty.

### v0.3 --- 28 Desember 2026

Pembaruan berdasarkan keputusan mekanisme Automated Excavation: - Biaya
penggalian menggunakan Credits. - Proses penggalian membutuhkan waktu. -
Excavation Machine membutuhkan Power selama beroperasi. - Materials
khusus tidak diperlukan untuk MVP.

### v0.1 --- 28 Desember 2026

Draft sementara pertama dibuat berdasarkan keputusan yang telah
dikonfirmasi dan pembahasan desain SpaceDorr.

Isi yang dicatat: - Markas yang menyatu dengan asteroid dan dapat
diperluas. - Geografi permukaan + bawah tanah. - Skala asteroid kecil. -
Peran pemain dan antarmuka manajemen hibrida. - Penambangan otomatis
sepenuhnya. - Sumber Daya Sederhana: Raw Minerals dan Credits. -
Penjualan manual dengan harga tetap. - Energi terpusat dengan distribusi
hibrida. - Sistem pembangunan hibrida. - Sistem ancaman hibrida. -
Penggalian otomatis.

------------------------------------------------------------------------

**Akhir SpaceDorr GDD v6.2 --- Baseline Desain MVP untuk Pre-Production.**

Detail balancing, konten lanjutan, dan spesifikasi implementasi yang belum diputuskan tetap berstatus TBD atau Post-MVP. Dokumen ini siap digunakan sebagai acuan gameplay untuk memulai pengembangan MVP.
