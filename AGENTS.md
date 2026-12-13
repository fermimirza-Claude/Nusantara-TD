# AGENTS.md — Nusantara TD

## Context dan sumber kebenaran
- Game tower defense 3D Android, Unity 6000.6.11f1, URP 17.6.
- Baca CLAUDE.md sebelum mengubah kode; dokumentasi arsitektur dan aturan teknisnya tetap berlaku.
- Komunikasi dengan pemilik dalam Bahasa Indonesia. Teks sumber berbahasa Indonesia; UI Inggris/Indonesia melalui Loc.

## Kolaborasi Claude dan Codex
- Gunakan branch terpisah (codex/<task> atau claude/<task>). Sinkronkan main sebelum memulai.
- Periksa issue dan PR terbuka agar tidak mengedit modul yang sedang dikerjakan agen lain secara bersamaan.
- Claude fokus aset, desain dan konten; Codex fokus profiling, performa, stabilitas, review dan pengujian. Pembagian fleksibel sesuai issue.
- Setiap perubahan harus kecil dan terkait satu tujuan. Buat PR berisi ringkasan, file terkait, risiko, hasil tes, dan langkah rollback.
- Jangan merge, force-push atau mengubah konfigurasi rilis tanpa persetujuan pemilik. Jaga main tetap dapat dibangun.
- Jangan commit lisensi, password, keystore, token, atau hasil build lokal.

## Aturan Unity
- Pertahankan Bootstrap runtime, URP dan fallback Built-in; jangan ubah arsitektur tanpa kebutuhan teruji.
- MonoBehaviour baru berada di file bernama sama. Jangan menggunakan Shader.Find saat runtime; gunakan material Resources.
- Jangan ubah angka balancing atau mekanik secara tidak sengaja selama optimasi.
- Pertahankan kinerja mobile, target sentuh HUD dan lokalisasi. Teks UI baru: perbarui Tools/loc/pairs.json dan jalankan generator.

## Validasi sebelum PR
- Periksa diff dan kompilasi Unity; jika Editor tidak tersedia, jelaskan batas validasi.
- Perubahan balancing: python3 Tools/balance_sim/sim.py --kpi. Jika hero berubah, jalankan --heroes juga.
- Perubahan SaveData/SaveMerge: dotnet run --project Tools/save_tests; field baru harus ditangani Clone dan Merge.
- Perubahan performa: catat profil CPU, GPU, GC, memori, FPS dan skenario sebelum/sesudah. Gunakan HP representatif, tahap akhir, Endless, x3.
- Perubahan UI: uji rasio layar, safe area, dan input sentuh.
- Perubahan Android: periksa hasil workflow dan, jika relevan, APK/AAB pada perangkat penguji.
- Laporkan dengan jujur tes yang dijalankan, yang belum dijalankan, dan batasannya.

