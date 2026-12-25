# Nusantara TD — catatan untuk Claude

Game tower defense 3D low-poly bertema mitologi Nusantara untuk Android (Unity 6000.6.11f1, Universal Render Pipeline 17.6).
Pemilik: Fermi Mirza. Bahasa komunikasi: Bahasa Indonesia. Teks sumber di kode tetap Bahasa Indonesia; game tampil dalam bahasa Inggris (bawaan) atau Indonesia lewat `Core/Loc.cs`.

## Arsitektur
- Game membangun dirinya sendiri dari kode lewat `Bootstrap.cs` (RuntimeInitializeOnLoadMethod). Scene `Main.unity` sengaja kosong.
- Model HD dari Blender (`Tools/blender`, dijalankan di PC pemilik lewat Blender MCP) ada di `Resources/HD` (FBX + `<kunci>_tex.png` hasil bake): `enemy_*`, `hero_*`, `unit_*`, `tower_<jenis>_<1|2|3|a1|a2|b1|b2>` (objek `head`/`muzzle`, kepala menghadap -Z dibungkus pivot), `prop_<jenis>_<n>` (lingkungan, varian dipilih acak). Material `ntd_tex_<kunci>` = bertekstur, `ntd_texw_<kunci>` = bergoyang angin (shader `Shaders/NTD_WindLit`, bobot = warna vertex R). Tekstur bake 1024 px (daun/rumput bergoyang 512) dengan AO + keausan tepi; alfa tekstur statis = id bahan (`ntd_lib.DET_ID`: 0.8 batu, 0.6 kayu, 0.4 serat, 0.2 logam, 1 polos) yang dipakai shader `Shaders/NTD_StaticLit` (`Mat.Static`) untuk detail triplanar bersama `Resources/GroundTiles/detail_materials.png` (`Tools/detail/make_detail.py`). Bila FBX tidak ada, `Visual/Models.cs` memakai model prosedural lama. Ikon, efek, suara & musik tetap prosedural; musik latar khas per bab dari `Audio/MusicSynth.cs` (12 gaya, dirender di thread latar oleh `Sfx`).
- UI memakai IMGUI (`UI/`), resolusi virtual tinggi 720.
- Semua angka balancing ada di `Data/Database.cs`. Simulator balancing (Python) ada di `Tools/balance_sim/`.
- Kampanye: 10 bab provinsi x 10 stage (`DB.Chapters`, stage ke-10 = Boss Stage) + mode tanpa akhir di indeks terakhir. Stage = satu baris teks `"Nama|tata letak|gel|emas|tier|hpMul|budgetMul|n musuh|HP Normal|HP Neraka"` (dua kolom terakhir = pengali HP per kesulitan, disetel `Tools/balance_sim/tune.py`); `Layouts` 16 peta + varian a/x/y/r. Kurva: anggaran x (1 + StageK*tier), bukan indeks stage. `dbparse.py` membaca tabel yang sama — ubah format di keduanya.
- Bioma per bab: `Bio(...)` (9 warna, fogMul, props, iconic). Landmark ikonik di `Visual/Landmarks.cs` (fallback dari `Models.Prop`).
- Simpanan susunan stage lama (9 stage) dimigrasikan di `Meta.Normalize` (`SaveData.stageLayout`).
- Setelah mengubah angka stage/musuh: `python3 Tools/balance_sim/sim.py --kpi` harus LULUS semua. Prinsip: **Santai** harus bisa dimenangkan dengan MENARA SAJA (`--hero none`); **Normal** disetel untuk cara main sebenarnya (hero + mantra): bot santai menyisakan 60-85% nyawa sejak Bab 2, Bab 1 ramah. Mode tantangan memakai HP dasar (`normalMul = 1` di `Live.Prepare`). HP boss kampanye x `DB.BossHpMul`.
- Hero: 20 hero di `InitHeroes()` (`H(...).Stat(...).Air(...).Magic().Jurus(mekanik, nama, deskripsi, cd, power, radius, durasi, jumlah)`), 13 mekanik `HeroSkill` di `Hero.UseSkill`/`TickSkillEffects` dan di-port ke `sim.py`. Deskripsi jurus memakai placeholder {P} {R} {D} {N} (`HeroDef.SkillText`). Hero daerah terbuka setelah bab asalnya (`HeroDef.chapter`). Model dari kata kunci `look` (`Visual/HeroModels.cs`). Golok Kilat kembali ke pos. Setelah mengubah hero: `sim.py --heroes` lalu `--kpi`.

## Alur kerja
- Kode dikerjakan di cloud lalu di-push ke `main`; GitHub Actions (`.github/workflows/build-android.yml`, GameCI) membangun APK dan menaruhnya di Release bertag `latest`.
- Build di CI memanggil `NusantaraTD.EditorTools.NusantaraSetup.CIBuild`.
- Input: kode mendukung Input Manager lama dan Input System baru (`#if ENABLE_LEGACY_INPUT_MANAGER / ENABLE_INPUT_SYSTEM`).

## Render pipeline (URP)
- Proyek memakai URP (`Packages/manifest.json`: `com.unity.render-pipelines.universal` 17.6.0, versi terkunci ke editor).
- `NusantaraSetup.EnsureURP()` membuat & memasang aset lewat refleksi + SerializedObject (skrip editor tetap terkompilasi tanpa paket URP): `Settings/NTD_URP_Renderer`, `Resources/NTD_URP_High` (default), `Resources/NTD_URP_Low`. Setelan mobile: forward, tanpa HDR/MSAA/post/depth texture, 1 lampu utama, bayangan keras 1 cascade, SRP Batcher.
- Runtime: `Gfx.Use(low)` mengganti `QualitySettings.renderPipeline`; `Icons.Render` memaksa aset High sementara (`Gfx.PushHigh/Restore`).
- Material basis: `Resources/NTD_LitBase.mat` & `NTD_LitEmissive.mat` (URP Simple Lit, `_EMISSION`), dimuat `Mat.cs`; `Gfx.Matches` mengecek tag `RenderPipeline` dan jatuh ke material primitive bila tidak cocok. Jangan pakai Always Included Shaders untuk Lit (ledakan varian).
- Fog stripping Custom (Linear) & instancing Keep All tetap dijaga `EnsureFogVariants`. Jangan dihapus.
- Tanpa paket URP / sebelum setup, game tetap jalan di Built-in RP (semua jalur URP no-op).

## Grafis (Tinggi)
- Post-processing: renderer `NTD_URP_Renderer_High` (dengan PostProcessData) + profil `Resources/NTD_PostHigh` (bloom, tonemapping, warna, vignette, DOF miniatur) dibuat `EnsurePostProfile`; dipasang `Core/PostFx.cs` lewat refleksi (`link.xml` menjaga tipe URP). Grafis Rendah memakai renderer tanpa post.
- Partikel: `Visual/Particles.cs` (material `NTD_ParticleAdd/Alpha` dari setup): efek serangan dipanggil dari `Fx`, suasana per level (`Particles.Ambient`). Musuh berkedip putih saat terkena (MaterialPropertyBlock).
- UI: kulit prosedural di `UI/UI.Skin.cs` (9-slice, dibuat ulang sesuai skala layar).

## Simpanan & cloud save
- `Meta.Save()` -> `SaveStore` (file JSON + checksum FNV-1a, .bak, tulis atomik, migrasi PlayerPrefs `NusantaraTD_Save_v1`) lalu tandai `cloudDirty`.
- `CloudSync` (dipanggil `Game.Update`): muat cloud -> `SaveMerge.Merge` -> kirim; throttle 60 dtk, segera saat menang/background, retry 30 dtk..10 mnt saat offline; tidak menerapkan data cloud di tengah battle (`CanApply`).
- Provider: `ICloudSave`; `GpgsCloudSave` hanya dikompilasi dengan define `NTD_GPGS` (otomatis ditambah/dilepas `EnsureGpgsDefine` sesuai plugin Google Play Games ada atau tidak) + `UNITY_ANDROID && !UNITY_EDITOR`.
- Aturan merge ada di komentar `SaveMerge`; uji: `dotnet run --project Tools/save_tests` (wajib lulus bila mengubah SaveData/SaveMerge). Field baru di `SaveData` harus ikut ditangani di `Clone`/`Merge`.

## Catatan Unity 6.5/6.6
- `PlayerSettings.Android.predictiveBackSupport = false` agar tombol Back tetap terbaca sebagai `KeyCode.Escape`.
- Android: min API 26 (6.5+), OpenGL ES 3.1 minimum (6.6), hanya ikon Adaptive (6.6).
- Workflow cadangan: `.github/workflows/build-android-pc.yml` (self-hosted runner berlabel `nusantara-pc`).

## UX & performa mobile
- Teks UI minimal 16 pt virtual (`UI.MinFont`, dipaksa di `UI.Style`). Target sentuh tombol HUD >= 64 pt.
- Tombol Back: lihat `UI.Back()` / `UI.BattleBack()`. Saat app ke background di tengah battle -> menu jeda (`UI.OpenPause`).
- Teks melayang dibatasi di `Fx.Text` (maks 28 di layar, 3 angka damage baru per frame; `minor:true` untuk angka damage).
- Grafis: `Game.ApplyGraphics(low)`; setelan Otomatis menurunkan grafis bila FPS < 45 selama 6 detik.
- Level di-static-batch (`StaticBatchingUtility.Combine`), material memakai GPU instancing; varian instancing dijaga di editor.
- Atlas ikon dirender 192 px/sel (10 kolom, baris dihitung dari jumlah ikon) tanpa MSAA lalu disalin ke Texture2D bermipmap; sel hitam/kosong -> ikon cadangan.

## Bahasa (Loc)
- `Loc.Tr` dipanggil di `UI.Label`/`EngravedLabel`/`TextWidth`: cocok persis lalu ganti potongan (kunci terpanjang dulu, batas kata). Data (menara, musuh, hero, bab, stage, pusaka, misi) diterjemahkan di objeknya oleh `Loc.BindData()` setelah `Meta.Init`.
- Teks tampilan BARU: tambahkan pasangan ke `Tools/loc/pairs.json` lalu `python3 Tools/loc/build_loc.py` (menulis `Core/LocData.cs`). Pilihan bahasa di PlayerPrefs `NTD_Lang` (tombol di Setelan).

## Konten jangka panjang (Live)
- `Meta/Live.cs` (statis): skin hero (`SkinDef`, `ApplySkin` warna/rim/halo/aura), pusaka pribadi per bab (`RelicDef`, level di stat `relic:<id>`, `ApplyRelic`, didapat dari boss bab), mode tantangan (`PlayMode` Heroik/Besi/Mingguan/Event + `BattleRules` lewat `Live.Prepare`, stage disalin `StageDef.Copy()`), tantangan mingguan (minggu ISO, 6 aturan), event musiman (`EventDef`, tanggal 2028 masih perkiraan), hadiah masuk 7 hari, ~53 pencapaian (`AchDef`, statistik `Live.AddStat` dari `Meta.Track`).
- `Meta/PlayServices.cs`: papan peringkat & pencapaian GPGS — ID masih kosong (isi dari Play Console), semua panggilan no-op tanpa `NTD_GPGS`.
- `Core/Notif.cs`: notifikasi lokal (`com.unity.mobile.notifications`), dijadwalkan saat app ke background/keluar, dibersihkan saat kembali; setelan `SaveData.notif` (lokal per perangkat).
- SaveData v3: `heroic`/`iron`, `statIds`/`statVals`, `achDone`, `skins`, `heroSkin`, `heroRelic`, `loginLast`/`loginStreak`, `notif` — semua di `Clone`/`Merge`.
- Menara HD (`Tools/blender/towers.py` + `tower_kit.py`): tiap jenis punya siluet & tapak sendiri — Panah = menara kayu beratap gonjong Minang (A Dayak: talawang, enggang; B Garuda: menara batu putih + patung Garuda), Meriam = bastion batu bundar berlapis blok + meriam beroda (A Si Jagur: menara sudut kembar; B Lontar Api: ketapel + retakan lava), Dukun = rumah panggung beratap perahu tongkonan + gorga + tanduk kerbau (A petir, B kabut es), Pendekar = halaman berpagar bata + candi bentar + boneka latihan (A Jawara Betawi, B Laskar Rakyat merah putih). `saddle()` = atap pelana ujung melenting.
- Menara baru: `Gamelan` (pendukung, aura `buff`/`buffSpd` dihitung `Battle.RecomputeGamelan`; cabang B Gong Agung berdentang area) terbuka stage 30, `Bambu` (area darat + lambat; Ranjau=racun/berdarah, Pagar Duri=stun) terbuka stage 60 (`TowerDef.unlockStage`). Menu bangun 3 kolom. Model HD `tower_gamelan_*` (kepala = surya Majapahit di puncak atap, berputar pelan) & `tower_bambu_*` (kepala = berkas bambu tengah, tidak membidik); prosedural `BuildGamelan`/`BuildBambu` sebagai cadangan.

## Rasa main, audio, & diagnostik
- `Core/Cinema.cs`: sinematik boss (kamera + bingkai, ketuk = lewati), hit-stop, gerak lambat; `Game.Update` memakai `Cinema.TimeScale(speed)` — jangan set `Time.timeScale` langsung saat battle. Gambar di `UI/UI.Cinema.cs`. Mati total bila setelan Guncangan mati (`Cinema.Motion`).
- `Enemy.Kick/TickKick` = reaksi pukulan (visual saja). `Core/Haptics.cs` = getar pendek (izin VIBRATE ditambahkan lewat referensi `Handheld.Vibrate`).
- Audio: `Resources/Audio/<nama>.ogg` menggantikan sintesis `Sfx.Build` bila ada; `music_menu` & `music_boss` dialirkan (`Editor/AudioImporterRules.cs`). Musik bab tetap `MusicSynth`.
- Tutorial `UI/UI.Tutorial.cs` maju karena aksi pemain, bukan tombol Oke. Menu utama terbuka bertahap (`MenuItems[].need` = stage yang harus dimenangkan). Pemain baru: MAIN langsung ke stage 1.
- `Core/PerfTest.cs` (Setelan > Uji Performa) & `Core/Diag.cs` (galat lokal, tidak dikirim otomatis). `BattleRules.Practice` = tanpa hadiah & statistik.
- Kesulitan: lihat prinsip di atas; Neraka = `nerakaMul` per stage x `DB.NerakaStart` -> penuh sampai gelombang 6, anggaran x `NerakaBudget`. Angka simulator sebelum 24 Des 2026 tidak bisa dipakai: prajurit Bala Bantuan di `sim.py` dulu hidup abadi. Mantra sengaja penyelamat sesaat (Petir 60 dtk, Bala 40 dtk selama 10 dtk): dulu Bala 18/16 dtk membuat semua mode mustahil kalah.
- Rilis: `docs/rilis.md`.

## Karakter gen-3, landmark, & kamera CI
- `Tools/blender/ntd_lib.py`: `paint_char` melukis relief bahan (`KIND`: skin/fur/hair/cloth/metal/flame), `drop_hidden` membuang wajah terkubur, `_weights_by_bones` memakai jarak permukaan (lengan tidak menarik pinggang), `fingers`/`foot`/`fur`. Alfa tekstur karakter = 1 - porsi cahaya (urat, api), dibaca `NTD_CharLit`. Bahan logam WAJIB `Metallic = 0` saat bake DIFFUSE (kalau tidak, emas jadi cokelat).
- Senjata hero diikat ke `forearm.*`, bukan `arm.*`.
- `Tools/blender/adat.py`: landmark adat & gerbang desa -> `prop_<nama>_1`; `Models.Prop` otomatis memakai HD bila ada. Pohon ~2 ribu segitiga (ada ratusan di peta): jangan dinaikkan.
- Bisa dijalankan tanpa PC: `pip install bpy`, `NTD_OUT=/tmp/ntd NTD_FAST=1 NTD_TEX=512 python3 batch.py -- <kunci>`.
- `.github/workflows/visual-shots.yml` + `Core/ShotRunner.cs`: player Linux memotret menu, 10 bab, dan semua karakter (artifact `foto-visual`; `player-linux` bisa dijalankan lokal dengan Xvfb). Lihat fotonya sebelum menyatakan perubahan visual selesai. Argumen `-ntdonly bab03,model` untuk sebagian.
- FBX impor menghadap +Z; `HdAssets.Spawn` membalik lewat pembungkus "Muka" sehingga semua model HD menghadap -Z (arah depan game). Jangan menambah 180° lagi di pemanggil.
- Emisi selalu lewat `Mat.Glow` (menjaga rona; `warna * angka` jadi putih gosong). Ikon dirapatkan `Icons.CropTight`.

## Aturan
- Setiap MonoBehaviour harus berada di file sendiri yang namanya sama dengan kelasnya (crash di player build kalau tidak).
- URP adalah pipeline utama; jalur cadangan Built-in tetap harus jalan. Jangan pakai `Shader.Find` saat runtime (material dari `Resources/` atau primitive bawaan).
- Sebelum push, cek kompilasi terhadap referensi UnityEngine bila tidak ada Editor.

## Cerita, aksesibilitas, suara, & animasi gen-4
- Cerita bab: teks `Data/Story.cs` (dua bahasa langsung, tidak lewat Loc), layar `UI/UI.Story.cs`, gambar `Resources/Story/babNN_in|out.jpg` dirakit `Tools/blender/story.py` dari FBX game. Status ditonton = stat `story:<bab>:in|out`. Tokoh sejarah tidak diberi dialog; tempat ibadah tidak dijadikan latar boss.
- `Core/Access.cs`: ukuran teks (0-2) & warna aman. Teks baru otomatis ikut lewat `UI.FitStyle`; warna HP pakai `Access.Ally/Foe/Poison`, bukan merah/hijau langsung.
- `Core/Share.cs` + `UI/UI.Share.cs`: kartu hasil dibagikan lewat MediaStore + ACTION_SEND (tanpa izin penyimpanan).
- Klip FBX: hero/prajurit punya `win`, boss punya `roar` (lapisan 2, hanya punggung ke atas; kaki tetap jalan). Klip serang dimulai `HdAssets.Windup` detik sebelum damage. Klip impor bersifat ClampForever: jangan memakai `IsPlaying` untuk mengecek selesai, pakai `HdAssets.Busy`.
- Suara: `Sfx.Play(nama)` memilih acak `nama`, `nama_2`, `nama_3` dari `Resources/Audio`; `raung_<boss>`, `seru_<hero>` (lihat `Sfx.Alias`), `amb_hutan|pantai|gunung`.
- Mesh LOD (Unity 6.2+) dibuat saat impor untuk hero/unit/enemy/tower; ambang per tingkat grafis di `Game.ApplyGraphics`. `HdAssets.Trim()` membuang tekstur bab lama saat memulai stage.
- Rumus garis pantai kolam ada di dua tempat yang harus sama: `GroundPainter.PaintMask` dan `Shore()` di `NTD_Water.shader`.
- Foto QA tambahan: `-ntdonly pose,fitur`.

## Tampilan gen-2 (UI, tanah, tanaman)
- Kulit UI: `UI/UI.Kit.cs` (`Kit`), gambar `Resources/UI/sk_*.png` dibuat `Tools/uikit/skin.py` (cairo). Badan tombol/kartu abu-abu diwarnai `GUI.color`, bingkai emas terpisah. Tombol tinggi tanpa teks = kartu (`CardPlate` untuk nama/harga, `CardGlow` untuk pilihan). Kulit lama (`Ornate`, `Skin`) tetap sebagai cadangan.
- Bingkai ukir memakan ~20 pt di tiap sisi: isi panel yang mepet harus digambar dengan `Panel` yang diperlebar. `Title()` menggambar pita atas setinggi ~84 pt; tombol tambahan mulai y >= 88.
- Font OFL di `Resources/Fonts` (judul Philosopher, isi Alegreya Sans dengan angka lining) dari `Tools/fonts/build_fonts.py`; dipilih `FontFor`.
- `Shade()` pertama di layar menu menggambar latar `bg_menu_soft` dan kamera 3D berhenti (`MenuArtCovers`).
- Tanah: `Tools/ground/make_painted.py` -> `tex_ground_grass_lush`, `tex_path_*` (alfa = tinggi; dipakai `NTD_Ground` agar tepi jalur berbentuk batu, `_Painted = 1` = satu sampel). `PaintMask` sengaja bertepi landai.
- `Level.BuildGrass`: rumput/bunga/kerikil berkelompok lewat Perlin; semuanya rendah & tanpa bayangan.
- Foto semua layar menu + panel battle: `-ntdonly layar`.

## Perbaikan QC (Des 2026)
- `Gameplay/BattleSave.cs`: keadaan pertempuran ditulis tepat sebelum tiap gelombang (`WaveManager.StartWave`), per perangkat, dibuang bila versi game berbeda. Berlaku untuk Normal/Heroik/Besi. State baru di `Battle`/`Tower`/`Hero` yang memengaruhi permainan harus ikut ditulis & dipulihkan (`Battle.Resume`, `Tower.Restore`). Uji: `-ntdonly lanjut` -> `lanjut.txt`.
- Musuh daerah: `hideEvery/hideDur` (Bunian), `steadfast` (Antu Banyu), `enrageAt` (Aul), `blastDmg` (Kemamang), `hasteAura` (Celuluk), `landsAt` (Kuyang), `stomp*` (Longga), `spawn*` (Murid Suanggi). Semuanya juga ada di `sim.py`; perilaku baru wajib ditambah di kedua tempat. Model: `Tools/blender/enemies_gen5.py`.
- Pusaka tingkat 4-7 = Pusaka Luhur (`Meta.Luhur(cabang)`), hero sampai Lv 20 (`Meta.HeroStat/HeroSkill`; setelah Lv 10 kenaikannya lebih kecil).
- Teks: `UI.BodyFont` = 20 (12 sp di HP 400 dp), mengecil ke `MinFont` hanya bila kotaknya sempit. Area ketuk otomatis diperluas ke 48 dp (`UI.TouchRect`). `ShotRunner` menulis `audit_ukuran.txt` berisi teks < 12 sp & sentuh < 48 dp per layar: periksa setelah mengubah UI.
- Bahasa pertama kali mengikuti HP (`Loc.Init`). Volume: `Sfx.Master` & `Sfx.MusicLevel` (PlayerPrefs).
- Event: minimal satu per bulan (`Live.Events`).
- Mode tantangan: `python3 Tools/balance_sim/modes.py` (Event, Heroik, Besi) harus LULUS setelah mengubah HP/musuh. Besi memakai `normalMul` 0,85 (0,5 untuk Panah + Dukun melawan boss).

## Toko Premium & Endless Nusantara (Des 2026, keputusan pemilik: jual skin, hero khusus, endless)
- `Meta/PaidStore.cs` = katalog 7 produk Google Play sekali beli + kepemilikan (PlayerPrefs `NTD_Paid`, sumber kebenaran Google Play, tidak ikut cloud save). Produk baru: tambahkan ke `Products`, Play Console, dan `docs/rilis.md`.
- Hero berbayar: `.Paid()` di `InitHeroes` + `SaveData.PaidHeroes`. Cek kepemilikan selalu lewat `Meta.OwnsHero`, bukan `Data.heroes`. Janji ke pemain: setara hero gratis (`sim.py --heroes`: jangan melebihi Sakera/Barong ±3 poin) dan KPI kampanye harus lulus tanpa hero berbayar (`hero_available` melewatkannya).
- Skin berbayar: `PaidStore.IsPaidSkin`; `SkinDef.fx` bisa gabungan ("halo+flame"). Daftar skin yang bisa dipasang = `Live.UsableSkins()`.
- `PlayMode.TanpaAkhir` = Endless per wilayah (`Live.Endless`, rekor di stat `endless:<bab>`, target `endless-goal:<bab>`); berkah tiap 5 gelombang di `Battle.Blessing` (ikut `BattleSave`). `EndlessHp` meratakan wilayah berjalur pendek. `PlayMode.CobaHero` = coba hero tanpa hadiah.
- Model hero khusus: `heroes.py` (`hanoman`, `candrakirana`, `build_lembuswana`; `quad_rig` dipakai bersama Barong).
- Video ajakan tester: `Tools/store/make_tester_video.py <folder_klip> <keluar.mp4>` (butuh `ikon_512.png` di folder keluaran).
- **Unity IAP dikunci di 5.3.1** (Play Billing 8.3, diterima Google sampai 31 Agu 2027). Versi 5.4+ mengumpulkan data pribadi (ID perangkat, riwayat pembelian, perkiraan lokasi) dan tidak bisa dimatikan: menaikkannya berarti mengubah `docs/privacy.html` dan formulir Keamanan Data di Play Console.

## Iklan & kode peninjau (Des 2026)
- `Meta/Ads.cs`: iklan video berhadiah AdMob, sukarela, hanya di layar hasil (kepeng x2, `Ads.DailyMax` per hari). Tidak ada banner/interstisial. Teks toko menjanjikan "iklan hanya bila kamu memilih": jangan menambah iklan otomatis tanpa mengubah janji itu.
- ID AdMob asli di `AdIds.Real*`; build 0.x selalu iklan contoh, rilis 1.x tanpa ID asli = tanpa iklan. Callback SDK hanya menaikkan penanda, dibaca `Ads.Tick`.
- Plugin ditanam di `Packages/com.google.ads.mobile` (11.8.0) TANPA External Dependency Manager; pustaka Gradle ditambah `Editor/AdsBuild.cs`. Menaikkan versi plugin: samakan `Libs` dengan `*Dependencies.xml` paket, lalu cek ulang halaman data safety Google.
- Kode peninjau Google Play (Setelan > ketuk versi 5x): hanya SHA-256 di `PaidStore.ReviewHash`. Kodenya tidak boleh masuk repo atau chat.
