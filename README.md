# Nusantara TD — Tower Defense 3D Low-Poly (Unity, Android)

Game tower defense bertema mitologi Nusantara. Pemain membangun menara di sepanjang jalan desa untuk menahan serbuan makhluk gaib: pocong, tuyul, kuntilanak, genderuwo, leak, banaspati, sampai boss Buto Ijo dan Calon Arang.

Semua model 3D low-poly, ikon, efek, suara, dan musik gamelan **dibuat dari kode**. Karena itu proyek ini langsung bisa dimainkan tanpa aset tambahan.

---

## Build APK otomatis di cloud (tanpa PC)

Setiap perubahan yang di-push ke branch `main` akan dibangun menjadi APK oleh GitHub Actions (GameCI).

1. **Sekali saja:** buka *Settings → Secrets and variables → Actions → New repository secret*, lalu isi:
   - `UNITY_LICENSE`: isi lengkap file lisensi Unity (`C:\ProgramData\Unity\Unity_lic.ulf` di PC yang sudah login Unity).
   - `UNITY_EMAIL`: email akun Unity.
   - `UNITY_PASSWORD`: password akun Unity.
2. Buka tab **Actions** untuk melihat proses build (± 20–40 menit untuk build pertama).
3. Setelah selesai, buka **Releases → "Nusantara TD - build terbaru"** dari HP, unduh `NusantaraTD.apk`, lalu instal.

Build juga bisa dijalankan manual: *Actions → Build APK Android → Run workflow*.

> File `.ulf` hanya terbentuk kalau lisensi ditambahkan lewat **Unity Hub → Preferences → Licenses → Add → Get a free personal license** (klik Add walaupun lisensi sudah tampil). Setelah menyalin isinya, **logout dari Unity Hub** agar kursi lisensi Personal dilepas.

### Jika lisensi Unity Personal ditolak di cloud

Ada tiga jalur cadangan, dari yang paling disarankan:

1. **Build di PC lewat GitHub (self-hosted runner).** Workflow `Build APK di PC (cadangan)` menjalankan Unity yang sudah login di PC-mu, lalu menaruh APK di Releases yang sama. Pemicunya dari HP: *Actions → Build APK di PC (cadangan) → Run workflow*.
   - Pasang runner sekali: repo *Settings → Actions → Runners → New self-hosted runner → Windows*, ikuti perintahnya, dan saat `config.cmd` tambahkan label `nusantara-pc`.
   - Jalankan `run.cmd` setiap kali PC menyala (jangan sebagai Windows service, karena lisensi Unity melekat ke akun Windows-mu).
   - Kalau Unity terpasang di lokasi lain, isi variabel repo `UNITY_EXE` (*Settings → Secrets and variables → Actions → Variables*).
2. **Menu di Unity Editor:** *Nusantara TD → 2. Build APK* (atau *3. Build APK (Development)* untuk uji dengan log). Hasilnya di folder `Builds/`, lalu unggah manual ke Releases.
3. **Unity Build Automation** (layanan build resmi Unity). Lisensi ditangani Unity, kuota gratis 200 menit build Windows per bulan (cukup untuk ±8–10 build Android IL2CPP). Hubungkan repo ini di dashboard Unity Cloud, target Android, method `NusantaraTD.EditorTools.NusantaraSetup.CIBuild`.

## Cara membuka & menjalankan di PC (± 10 menit)

1. Pasang **Unity Hub**, lalu instal **Unity 6000.6.11f1** dengan modul **Android Build Support** (centang juga *OpenJDK* dan *Android SDK & NDK Tools*).
2. Clone repo ini, lalu di Unity Hub pilih **Add → Add project from disk** dan pilih folder repo.
4. Di Unity, buka menu **Nusantara TD > 1. Siapkan Proyek Android**.
   - Menu ini mengatur nama aplikasi, package `com.fermimirza.nusantaratd`, orientasi landscape, IL2CPP + ARM64, Active Input Handling = *Both*, scene utama, **Universal Render Pipeline** (aset mobile otomatis), material dasar & emisi, varian shader kabut, dan mematikan predictive back agar tombol Back membuka menu jeda.
   - Jika Unity meminta restart karena pengaturan input, pilih **Yes**.
5. Tekan **Play** untuk mencoba langsung di Editor. Mouse berfungsi sebagai jari: klik = ketuk, seret = geser kamera, scroll = zoom.
6. Untuk HP: menu **Nusantara TD > 2. Build APK** (atau **3. Build APK (Development)** untuk uji dengan log). File ada di folder `Builds/`, salin ke HP lalu instal.
   - Untuk Google Play Store gunakan **4. Build AAB** dan atur keystore di *Player Settings > Publishing Settings*.

> Game membangun dirinya sendiri lewat `Bootstrap.cs`, jadi scene apa pun yang dijalankan akan langsung memulai game.

---

## Fitur

**Menara dengan upgrade bercabang.** Ada 4 menara, masing-masing punya 3 level dasar. Di level 3 pemain memilih 1 dari 2 cabang spesialisasi, lalu cabang itu naik sampai level 5.

| Menara | Cabang A | Cabang B |
|---|---|---|
| Menara Panah (udara & darat) | Sumpit Beracun: racun & perlambat | Pemanah Garuda: jarak jauh & kritikal |
| Meriam Lela (area, darat) | Si Jagur: ledakan raksasa + pingsan | Lontar Api: genangan api |
| Pondok Dukun (magis) | Dukun Petir: petir berantai | Dukun Kabut: perlambat & membekukan |
| Padepokan Pendekar (barak) | Jawara Betawi: 3 prajurit tangguh | Bambu Runcing / Laskar Rakyat: 4–5 prajurit |

Fitur tambahan menara: mode target (Pertama/Terakhir/Terkuat/Terdekat), titik kumpul pendekar, jual 70%, dan indikator jangkauan.

**Hero yang bisa dikontrol.** Ketuk hero lalu ketuk peta untuk memindahkannya. Setiap hero punya jurus aktif dan naik level permanen (maksimal 10). Ada 20 hero khas Nusantara dengan 13 mekanik jurus; hero daerah bisa direkrut (kepeng) setelah pemain mencapai bab asalnya.

| Hero | Asal | Peran | Jurus |
|---|---|---|---|
| Gatotkaca | Wayang Jawa | tank, bisa terbang menghantam musuh udara | Hantaman Bumi (area + pingsan) |
| Srikandi | Wayang Jawa | pemanah | Hujan Panah |
| Si Pitung | Betawi | penyerang cepat | Golok Kilat (menebas beruntun) |
| Cut Nyak Dhien | Aceh | panglima jarak dekat | Pekik Perang (damage menara naik) |
| Hang Tuah | Riau | duelis | Keris Taming Sari (tikaman murni ke musuh terkuat) |
| Bundo Kanduang | Sumatra Barat | penyihir pendukung | Petuah Bundo (memulihkan sekutu) |
| Si Pahit Lidah | Sumatra Selatan | penyihir | Kutukan Batu (musuh membatu) |
| Prabu Siliwangi | Jawa Barat | tank pemanggil | Maung Siliwangi (2 harimau) |
| Si Kabayan | Jawa Barat | ketapel, ekonomi | Rezeki Kabayan (emas instan) |
| Timun Mas | Jawa Tengah | penyihir | Bungkusan Terasi (lumpur lambat + racun) |
| Pangeran Diponegoro | DI Yogyakarta | penunggang kuda | Serbuan Berkuda (menerjang 8 musuh) |
| Gajah Mada | Jawa Timur | tank panglima | Sumpah Palapa (damage menara naik) |
| Sakera | Madura | duelis celurit | Celurit Berputar (damage area beruntun) |
| Barong | Bali | tank sihir | Tari Barong (memulihkan sekutu + melukai musuh) |
| Putri Mandalika | Lombok | penyihir | Gelombang Nyale (mendorong musuh mundur) |
| Panglima Burung | Kalimantan | sumpit beracun | Racun Ipuh (kabut racun) |
| Tambun Bungai | Kalimantan Tengah | pemanggil | Pasukan Mandau (3 prajurit Dayak) |
| Sawerigading | Sulawesi Selatan | duelis | Badik Pusaka (tikaman ke 3 musuh terkuat) |
| Kapitan Pattimura | Maluku | tank | Salawaku Baja (kebal + serangan 2x) |
| Biwar | Papua | pelempar tombak | Hujan Tombak |

**Musuh & boss.** Ada 10 jenis musuh dengan kemampuan unik: terbang, menghindar, mencuri emas, menyembuhkan teman, regenerasi, perisai gaib, dan pecah saat mati. Ada juga 11 boss: 10 boss khas provinsi (Begu Ganjang, Cindaku, Siluman Buaya Putih, Nyi Blorong, Buto Ijo, Singa Barong, Calon Arang, Raja Kuyang, Parakang, Suanggi) dan Raja Genderuwo di mode tanpa akhir, dengan hentakan yang membuat pingsan, memanggil pasukan, menyembuhkan, perisai, regenerasi, dan mode mengamuk.

**Mantra.** *Petir Batara* untuk damage area plus pingsan, dan *Bala Bantuan* untuk memanggil prajurit desa.

**Stage.** Kampanye 100 stage dalam 10 bab provinsi, dari Aceh & Sumatra Utara sampai Maluku & Papua. Tiap bab punya bioma sendiri (warna tanah, langit, kabut, cahaya) dan landmark ikonik (mis. Masjid Raya, rumah gadang, Jembatan Ampera, Monas, Prambanan, Bromo, komodo, rumah betang, tongkonan, honai), dan stage ke-10 tiap bab adalah Boss Stage khas provinsi itu. Peta dibuat dari 16 tata letak (1–3 jalur) dengan 4 varian cermin/putar. Ada juga mode tanpa akhir *Malam Satu Suro* (terbuka setelah Bab 1). Tiap stage bisa dimainkan di 3 tingkat kesulitan: Santai, Normal, dan Neraka (musuh lebih kuat, hanya 10 nyawa, bonus bintang tengkorak).

**Gelombang.** Pemain bisa melihat pratinjau gelombang berikutnya, memanggil gelombang lebih awal untuk bonus emas, dan menekan tombol kecepatan x1/x2/x3.

**Progres meta**
- Bintang 1–3 per stage dari sisa nyawa.
- **Pusaka**: pohon upgrade permanen yang dibeli dengan bintang (18 upgrade, 6 kategori) dan bisa di-reset gratis.
- **Kepeng** (mata uang) untuk merekrut hero dan membeli jimat (emas/nyawa ekstra).
- **Misi harian**: 3 misi acak per hari.
- **Bestiari**: ensiklopedia makhluk gaib yang terbuka saat ditemui.
- Tutorial, popup musuh baru, statistik, dan simpanan otomatis.

---

## Struktur kode

```
Assets/NusantaraTD/
  Scripts/
    Core/      Bootstrap (auto-start), Game (pengendali layar), CameraRig (geser/zoom/getar), Gfx (aset URP Tinggi/Rendah)
    Data/      Defs (struktur data), Database (SEMUA angka balancing, stage, generator gelombang)
    Gameplay/  Level (peta), Units (musuh, prajurit, hero), Towers (menara, proyektil, api), Battle (sesi, gelombang, mantra)
    Meta/      Meta (Pusaka, misi harian, XP hero), SaveData, SaveStore (file lokal + cadangan),
               SaveMerge (aturan gabung lokal/cloud), CloudSave (Google Play Games), CloudSync (antrean offline)
    Visual/    MeshFactory (mesh low-poly), Models (semua model), Mat (material), Fx (efek), Icons (ikon UI)
    Audio/     Sfx (efek suara & musik gamelan sintetis)
    UI/        UI.Core (helper & input), UI.Battle (HUD), UI.Menus (semua menu)
  Editor/      NusantaraSetup (menu setup & build APK, URP, material, define NTD_GPGS)
  Resources/   (dibuat menu setup) NTD_URP_High/Low.asset, NTD_LitBase.mat, NTD_LitEmissive.mat
  Settings/    (dibuat menu setup) NTD_URP_Renderer.asset
Tools/save_tests/   uji logika simpanan tanpa Unity (`dotnet run --project Tools/save_tests`)
```

## Mengubah & mengembangkan

- **Balancing** (HP, damage, harga, emas awal, jumlah gelombang): ubah angka di `Data/Database.cs`.
- **Stage**: tiap stage satu baris teks di `InitStages()` (`"Nama|tata letak|gelombang|emas|tier|hpMul|budgetMul|jenis musuh"`); bioma & landmark per bab lewat `Bio(...)`, tata letak baru di `Layouts` (grid 22×13). Setelah mengubah angka, jalankan `python3 Tools/balance_sim/sim.py --kpi`.
- **Landmark baru**: tambahkan `case` di `Visual/Landmarks.cs` lalu sebut id-nya di `Bio(...)` bab terkait.
- **Hero baru**: satu pemanggilan `H(...).Stat(...).Jurus(...)` di `InitHeroes()`; penampilan lewat kata kunci `look` (lihat `Visual/HeroModels.cs`). Jalankan `sim.py --heroes` lalu `--kpi`.
- **Musuh baru**: `AddEnemy(...)` di `Database.cs` + bentuk modelnya di `Models.Enemy()`.
- **Aset 3D sendiri** (misal dari Blender/Asset Store): ganti isi fungsi di `Visual/Models.cs` agar memanggil `Instantiate(prefab)`.
- **Suara asli**: panggil `Sfx.I.Override("meriam", clipKamu)`.

## Catatan

- Angka balancing sudah disusun agar progresnya masuk akal, tapi tetap perlu **playtest** dan penyesuaian di `Database.cs`.
- UI memakai IMGUI agar tidak butuh prefab/Canvas. Untuk tampilan lebih mewah nanti, UI bisa dipindah ke uGUI/UI Toolkit tanpa mengubah logika game.
- Render pipeline: **URP 17.6** (paket inti Unity 6.6). Lihat bagian *Grafis URP* di bawah.
- Objek bercahaya (emisi) dan kabut tampil sama di APK seperti di Editor: material eksplisit di `Resources/` + pengaturan fog stripping, dijaga otomatis oleh menu setup/build.

## Grafis URP (Universal Render Pipeline)

Dibuat & dipasang otomatis oleh **Nusantara TD > 1. Siapkan Proyek Android** (dan setiap build/CI), tidak perlu klik apa-apa di Graphics Settings.

| Aset | Isi | Dipakai |
|---|---|---|
| `Resources/NTD_URP_High` | Forward, tanpa HDR/MSAA/post-processing, tanpa depth & opaque texture, bayangan keras 1024 px 1 cascade (30 m), tanpa lampu tambahan, SRP Batcher | default proyek, grafis Tinggi/Otomatis |
| `Resources/NTD_URP_Low` | sama, tanpa bayangan, skala render 0,8 | grafis Rendah & mode Otomatis saat FPS < 45 |
| `Resources/NTD_LitBase.mat` | URP **Simple Lit** + GPU instancing | basis semua warna |
| `Resources/NTD_LitEmissive.mat` | sama + keyword `_EMISSION` | mata musuh, lava, orb dukun, api |

Kenapa tidak lewat *Always Included Shaders*: untuk shader Lit/Simple Lit, opsi itu memaksa Unity mengompilasi semua kombinasi varian (ribuan), sehingga build lama dan APK membengkak. Material di `Resources/` sudah cukup: Unity pasti ikut mem-build varian keyword yang dipakai material itu.

Setelah migrasi, cek sekali di Editor: kecerahan matahari & warna (URP Simple Lit sedikit berbeda dari Standard). Bila terlalu terang/gelap, ubah `sun.intensity` di `Core/Game.cs`.

## Simpanan & Cloud Save (Google Play Games)

Progres disimpan di file `nusantaratd_save.json` (+ `.bak`) di penyimpanan aplikasi, dengan checksum dan penulisan atomik. Simpanan lama di PlayerPrefs dipindahkan otomatis saat pertama dibuka. Bila pemain masuk Google Play Games, progres juga dicadangkan ke **Saved Games** akun Google:

- **Offline**: game tetap menyimpan ke HP; tanda "belum terkirim" ikut tersimpan, lalu dikirim saat online (dicoba ulang 30 dtk s.d. 10 mnt, saat aplikasi dibuka, menang stage, atau ke background).
- **Instal ulang / ganti HP**: progres cloud digabung otomatis (bintang, stage, hero, XP, bestiari diambil yang terbesar/gabungan; kepeng & jimat mengikuti akun).
- **Dua HP**: bintang/XP diambil terbesar, kepeng dari simpanan terbaru. Data cloud tidak pernah diterapkan di tengah pertempuran.
- **Hapus Semua Progres** juga menghapus progres di cloud.
- Status & tombol *Masuk Google Play Games / Sinkronkan Sekarang* ada di **Setelan**.

Tanpa plugin Google Play Games, game tetap jalan (simpanan lokal saja). Untuk menyalakan cloud save:

1. **Play Console** → aplikasi Nusantara TD → *Grow users > Play Games Services > Setup and management > Configuration* → buat proyek Play Games Services.
2. Di *Configuration*, nyalakan **Saved Games**.
3. Tambah kredensial **Android**: package `com.fermimirza.nusantaratd` + SHA-1 sertifikat. Ambil SHA-1 dari *Play Console > Test and release > App integrity > App signing* (sertifikat **app signing key**, bukan upload key). Untuk APK debug/CI tambahkan juga SHA-1 keystore yang dipakai build itu.
4. Tambah akun penguji di *Testers* (wajib selama Play Games Services masih draft).
5. Unduh plugin **Google Play Games plugin for Unity** (v2.x, `.unitypackage`) dari GitHub `playgameservices/play-games-plugin-for-unity`, impor ke proyek (ikut terpasang External Dependency Manager).
6. Di Unity: *Window > Google Play Games > Setup > Android Setup*, tempel **Resources definition** (XML) dari halaman Configuration Play Console, klik *Setup*.
7. *Assets > External Dependency Manager > Android Resolver > Settings*: centang **Patch mainTemplate.gradle** (agar dependensi ikut di build CI), lalu *Resolve*.
8. Jalankan **Nusantara TD > 1. Siapkan Proyek Android** — define `NTD_GPGS` ditambahkan otomatis saat plugin terdeteksi. Commit folder plugin & `Assets/Plugins/Android` agar build cloud ikut memakainya.
9. Build AAB, unggah ke jalur *Internal testing*, instal dari Play Store di HP penguji, buka **Setelan** → harus muncul "Tersinkron HH:MM".
