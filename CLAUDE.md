# Nusantara TD — catatan untuk Claude

Game tower defense 3D low-poly bertema mitologi Nusantara untuk Android (Unity 6000.6.11f1, Built-in Render Pipeline).
Pemilik: Fermi Mirza. Bahasa komunikasi & teks dalam game: Bahasa Indonesia.

## Arsitektur
- Game membangun dirinya sendiri dari kode lewat `Bootstrap.cs` (RuntimeInitializeOnLoadMethod). Scene `Main.unity` sengaja kosong.
- Semua model, ikon, efek, suara & musik gamelan dibuat prosedural dari kode (`Visual/`, `Audio/`). Aset HD dari Blender akan menggantikan fungsi di `Visual/Models.cs` (rencana tahap akhir).
- UI memakai IMGUI (`UI/`), resolusi virtual tinggi 720.
- Semua angka balancing ada di `Data/Database.cs`. Simulator balancing (Python) ada di `Tools/balance_sim/`.

## Alur kerja
- Kode dikerjakan di cloud lalu di-push ke `main`; GitHub Actions (`.github/workflows/build-android.yml`, GameCI) membangun APK dan menaruhnya di Release bertag `latest`.
- Build di CI memanggil `NusantaraTD.EditorTools.NusantaraSetup.CIBuild`.
- Input: kode mendukung Input Manager lama dan Input System baru (`#if ENABLE_LEGACY_INPUT_MANAGER / ENABLE_INPUT_SYSTEM`).

## Catatan Unity 6.5/6.6
- Built-in RP berstatus deprecated sejak 6.5 tapi tetap didukung sepanjang siklus Unity 6.7 LTS; migrasi ke URP direncanakan sebelum rilis.
- Varian shader kabut (Linear) & `_EMISSION` dijaga oleh `NusantaraSetup.ApplySettings` (fog stripping Custom + `Resources/NTD_ShaderKeeper.mat`). Jangan dihapus.
- `PlayerSettings.Android.predictiveBackSupport = false` agar tombol Back tetap terbaca sebagai `KeyCode.Escape`.
- Android: min API 26 (6.5+), OpenGL ES 3.1 minimum (6.6), hanya ikon Adaptive (6.6).
- Workflow cadangan: `.github/workflows/build-android-pc.yml` (self-hosted runner berlabel `nusantara-pc`).

## UX & performa mobile
- Teks UI minimal 16 pt virtual (`UI.MinFont`, dipaksa di `UI.Style`). Target sentuh tombol HUD >= 64 pt.
- Tombol Back: lihat `UI.Back()` / `UI.BattleBack()`. Saat app ke background di tengah battle -> menu jeda (`UI.OpenPause`).
- Teks melayang dibatasi di `Fx.Text` (maks 28 di layar, 3 angka damage baru per frame; `minor:true` untuk angka damage).
- Grafis: `Game.ApplyGraphics(low)`; setelan Otomatis menurunkan grafis bila FPS < 45 selama 6 detik.
- Level di-static-batch (`StaticBatchingUtility.Combine`), material memakai GPU instancing; varian instancing dijaga di editor.
- Atlas ikon dirender 192 px/sel tanpa MSAA lalu disalin ke Texture2D bermipmap; sel hitam/kosong -> ikon cadangan.

## Aturan
- Setiap MonoBehaviour harus berada di file sendiri yang namanya sama dengan kelasnya (crash di player build kalau tidak).
- Jaga kompatibilitas dengan Built-in RP dan URP (material dasar diambil dari primitive bawaan, jangan pakai `Shader.Find`).
- Sebelum push, cek kompilasi terhadap referensi UnityEngine bila tidak ada Editor.
