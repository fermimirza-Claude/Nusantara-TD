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

## Aturan
- Setiap MonoBehaviour harus berada di file sendiri yang namanya sama dengan kelasnya (crash di player build kalau tidak).
- Jaga kompatibilitas dengan Built-in RP dan URP (material dasar diambil dari primitive bawaan, jangan pakai `Shader.Find`).
- Sebelum push, cek kompilasi terhadap referensi UnityEngine bila tidak ada Editor.
