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

## Cara membuka & menjalankan di PC (± 10 menit)

1. Pasang **Unity Hub**, lalu instal **Unity 6000.6.11f1** dengan modul **Android Build Support** (centang juga *OpenJDK* dan *Android SDK & NDK Tools*).
2. Clone repo ini, lalu di Unity Hub pilih **Add → Add project from disk** dan pilih folder repo.
4. Di Unity, buka menu **Nusantara TD > 1. Siapkan Proyek Android**.
   - Menu ini mengatur nama aplikasi, package `com.fermimirza.nusantaratd`, orientasi landscape, IL2CPP + ARM64, Active Input Handling = *Both*, dan scene utama.
   - Jika Unity meminta restart karena pengaturan input, pilih **Yes**.
5. Tekan **Play** untuk mencoba langsung di Editor. Mouse berfungsi sebagai jari: klik = ketuk, seret = geser kamera, scroll = zoom.
6. Untuk HP: menu **Nusantara TD > 2. Build APK**. File ada di `Builds/NusantaraTD.apk`, salin ke HP lalu instal.
   - Untuk Google Play Store gunakan **3. Build AAB** dan atur keystore di *Player Settings > Publishing Settings*.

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

**Hero yang bisa dikontrol.** Ketuk hero lalu ketuk peta untuk memindahkannya. Setiap hero punya jurus aktif dan naik level permanen (maksimal 10).
- **Gatotkaca**: tank jarak dekat. Jurus *Hantaman Bumi* memberi damage area dan membuat musuh pingsan.
- **Srikandi**: pemanah yang bisa menembak musuh terbang. Jurus *Hujan Panah*.
- **Si Pitung**: penyerang cepat. Jurus *Golok Kilat* menebas 6 musuh.

**Musuh & boss.** Ada 10 jenis musuh dengan kemampuan unik: terbang, menghindar, mencuri emas, menyembuhkan teman, regenerasi, perisai gaib, dan pecah saat mati. Ada juga 3 boss dengan hentakan yang membuat pingsan, kemampuan memanggil pasukan, dan mode mengamuk.

**Mantra.** *Petir Batara* untuk damage area plus pingsan, dan *Bala Bantuan* untuk memanggil prajurit desa.

**Stage.** Ada 9 stage dalam 3 bab (Tanah Jawa, Pulau Dewata, Keraton Gaib) dengan tema visual berbeda: sawah, hutan bambu, candi, pesisir, pura, kawah, rawa, Merapi, dan keraton. Ada juga mode tanpa akhir *Malam Satu Suro*. Beberapa peta punya 2 jalur. Tiap stage bisa dimainkan di 3 tingkat kesulitan: Santai, Normal, dan Neraka (musuh lebih kuat, hanya 10 nyawa, bonus bintang tengkorak).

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
    Core/      Bootstrap (auto-start), Game (pengendali layar), CameraRig (geser/zoom/getar)
    Data/      Defs (struktur data), Database (SEMUA angka balancing, stage, generator gelombang)
    Gameplay/  Level (peta), Units (musuh, prajurit, hero), Towers (menara, proyektil, api), Battle (sesi, gelombang, mantra)
    Meta/      Meta (simpan/muat, Pusaka, misi harian, XP hero)
    Visual/    MeshFactory (mesh low-poly), Models (semua model), Mat (material), Fx (efek), Icons (ikon UI)
    Audio/     Sfx (efek suara & musik gamelan sintetis)
    UI/        UI.Core (helper & input), UI.Battle (HUD), UI.Menus (semua menu)
  Editor/      NusantaraSetup (menu setup & build APK)
```

## Mengubah & mengembangkan

- **Balancing** (HP, damage, harga, emas awal, jumlah gelombang): ubah angka di `Data/Database.cs`.
- **Stage baru**: tambahkan `StageDef` di `InitStages()` dengan daftar titik jalur (koordinat grid 22×13). Titik bangun dan dekorasi dibuat otomatis.
- **Musuh baru**: `AddEnemy(...)` di `Database.cs` + bentuk modelnya di `Models.Enemy()`.
- **Aset 3D sendiri** (misal dari Blender/Asset Store): ganti isi fungsi di `Visual/Models.cs` agar memanggil `Instantiate(prefab)`.
- **Suara asli**: panggil `Sfx.I.Override("meriam", clipKamu)`.

## Catatan

- Angka balancing sudah disusun agar progresnya masuk akal, tapi tetap perlu **playtest** dan penyesuaian di `Database.cs`.
- UI memakai IMGUI agar tidak butuh prefab/Canvas. Untuk tampilan lebih mewah nanti, UI bisa dipindah ke uGUI/UI Toolkit tanpa mengubah logika game.
- Jika objek bercahaya (mata musuh, lava, orb dukun) kurang menyala di HP, itu karena varian shader emisi bisa terbuang saat build. Solusinya, buat satu material dengan *Emission* aktif lalu taruh di folder `Resources`.
