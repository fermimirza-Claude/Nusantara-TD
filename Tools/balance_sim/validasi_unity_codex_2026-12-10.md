# Baseline Unity — 10 Desember 2026

- Checkout terpisah branch codex/performance-audit, commit 2f89116; proyek utama tidak disentuh.
- Unity 6000.6.11f1, URP 17.6.0. Batch import/kompilasi dengan `unity run ... -- -nographics`: exit code 0, tidak ditemukan `error CS` maupun kegagalan kompilasi. Unity mengimpor aset dan membuat metadata lokal; metadata tersebut tidak dikirim.
- Warning UAC1001 untuk field runtime nonserializable pada Game/Battle dan UAC0005 untuk refleksi AppDomain pada PostFx/NusantaraSetup. Perlu tinjauan terarah, bukan perbaikan otomatis.
- Inventaris Resources/HD: 112 FBX (39,00 MiB) dan 112 PNG (82,19 MiB) sumber. Angka ukuran file sumber bukan ukuran APK maupun penggunaan RAM.
- ADB tidak ditemukan di lokasi SDK bawaan yang diperiksa. Belum ada profil perangkat Android; Issue #2 dan #3 tetap terbuka. Ukur frame time, GC dan memori di perangkat sebelum pooling atau pembatasan cache.
- Tidak ada perubahan gameplay atau aset.