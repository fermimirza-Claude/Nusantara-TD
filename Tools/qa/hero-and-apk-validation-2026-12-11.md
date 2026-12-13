# Hero polish & Android QA — 11 Desember 2026

- Gatotkaca: zirah navy berlapis emas, shoulder plate, bracer, greave, sayap lebih ringkas; 10.156 tris, lebar 1,084 m (sebelumnya 1,395 m), tinggi 1,269 m. Rig 12 tulang dan 5 animasi (idle/walk/attack/skill/die) tetap ada. Baked texture 1024. Unity import/spawn smoke test PASS.
- Ikon karakter HD menghadap depan; detail hero memakai potret 3D hidup. Judul halaman tidak bertabrakan dengan saldo, deskripsi hero membungkus dalam panel. Screenshot Unity memverifikasi tampilan; wave normal membangun 3 menara dengan emas default, membunuh musuh dan 20 nyawa. Console 0 error.
- APK verifier Python tanpa dependensi mengecek package, target SDK >= 36, ARM64 dan melaporkan alignment ELF/ZIP 16 KiB. Empat unit test (AXML binary/plaintext, ELF, gate) lulus. CI memblokir rilis main jika 16 KiB tidak terpenuhi; branch pengujian melaporkan alignment tanpa mengubah release publik.
- Pengujian HP dilewati; APK/AAB bukan klaim siap produksi.