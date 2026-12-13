# Checkpoint produksi Nusantara TD — Elemental Fusion

Branch codex/performance-audit, PR #1 draft. Main/latest tetap aman. Tidak melakukan tes HP.

## Roadmap dan status
- [ ] Fase 1: empat elemen, fusi, pilihan upgrade, fungsi pertempuran, balancing, penemuan.
  - [x] Katalog data 60 resep (24 tunggal, 36 fusi) dengan ID stabil dan pasangan tak berurutan.
  - [x] Unit test 186 assertion untuk data, ID, validasi, dan simetri.
  - [x] Integrasi runtime: infus pertama level 3, kedua level 5, biaya emas 75% / 125% harga menara dasar; cabang A/B tidak berubah. Fire damage & DoT, Water range & slow, Earth armor/stun, Wind attack speed; interaksi pasangan ringan. Gamelan mendapat efek aura.
  - [x] Uji runtime Unity: enam tipe menara, enam pasangan, biaya, spent, duplikasi/elemen ketiga, status, discovery dan merge lulus.
  - [x] Simulator opt-in untuk 4 jenis menara AI yang sudah ada; 100/100 stage menang dengan/sans infus (1 seed, Normal, tower-only/pusaka), 275 pembelian dalam 40 stage, strategi sim menyimpan 150 emas untuk upgrade. Profil 60 resep diuji secara analitik. Stun elemen cooldown per musuh 1s dan burn terpisah dari poison.
  - [ ] Tambah AI simulator Gamelan/Bambu dan lebih banyak seed/kesulitan; penyesuaian UX agar pemain belajar prioritas ekonomi.
- [ ] Fase 2: kamus fusi, penemuan permanen, preview, UI lokalisasi.
  - [x] Kamus Pusaka dapat dibuka dari Bestiari; enam filter menara, 60 resep, jumlah ditemukan, status terkunci, petunjuk kombinasi dan teks EN/ID.
  - [x] Preview 3D berputar 320×320 untuk resep ditemukan, statistik efek dan kondisi terkunci; kamera mati jika ditutup.
  - [ ] Preview serangan, cabang A/B dan reward koleksi serta akses menu langsung.
- [ ] Fase 3: reaksi status, sinergi, kelemahan, boss multifase dan bahaya medan.
- [ ] Fase 4: visual modular elemen dan model asli, VFX, audio.
  - [x] Semua 60 varian memakai cincin + sigil modular unik (2 renderer single, 4 fusion, no update), warna dampak dibatasi 0,25 detik per menara.
  - [ ] Tambah identitas geometri spesifik fusi dan audio/proyektil lebih kaya, visual review lanjutan.
- [ ] Fase 5: Petir, Es, Cahaya, Kegelapan; perluasan dari 60 ke 216 resep elemental.
- [ ] Fase 6: mastery, skill tree, kosmetik, progres.
- [ ] Fase 7: tantangan, replayability, berbagi pencapaian.
- [ ] Fase 8: konten budaya dan lore.
- [ ] Fase 9: optimasi dan kandidat rilis; build otomatis. Tidak melakukan publikasi langsung.

## Kontrak
- Single element: (tower, element, None). Fusion: dua elemen berbeda dengan ID numerik terurut.
- ID disimpan melalui statIds/statVals dengan prefix element: (max merge yang sudah ada), tanpa skema baru.
- Jangan mencampur cabang A/B yang sudah seimbang dengan elemen sampai biaya dan kompatibilitas dirancang.
- Hindari efek gameplay berantai tanpa batas; tidak boleh mengubah balancing dasar tanpa tes.
- Jalankan unit test: dotnet run --project Tools/element_tests/ElementTests.csproj.
- CI mencakup 367 assertion katalog dan smoke simulator fusi. Lanjutkan dari HEAD GitHub, jangan gunakan clone lama tanpa sinkronisasi.


## Update 11 Desember 2026 — delapan elemen
- [x] Fase 5 implementasi: Petir, Es, Cahaya, Kegelapan (ID 5–8); 48 resep tunggal + 168 fusi. ID lama tetap kompatibel.
- [x] Kamus 216 resep, pagination, preview sigil modular, statistik Shock/Purify/Curse; 2/4 renderer per resep.
- [x] Simulator enam jenis menara, termasuk aura Gamelan serta Bambu area/slow/poison/stun. 100/100 stage Normal menang pada paired comparison satu seed, 281 pembelian elemen; 18/18 paired wins pada sampel dua seed. Pemilihan menara support masih perlu diversifikasi (Gamelan hanya 1, Bambu 9 pada full run).
- [x] Tiga sinergi proximity nonstacking: Meriam+Dukun +5% damage, Panah+Gamelan +4% attack speed, Pendekar+Bambu +4% damage.
- [x] Boss tiga fase HP 66%/33%, transisi monoton, efek visual dan bonus kecepatan terbatas; pola serangan khusus belum ada.
- [x] 1305 assertion katalog lulus; kompilasi Roslyn lulus. Tes runtime Unity tambahan dan CI Android commit baru tetap merupakan gate, bukan bukti perangkat fisik.
- [ ] Prioritas berikut: variasi strategi Gamelan/Bambu dan uji cabang secara deterministik, kelemahan musuh, pola boss khusus, preview serangan dan hadiah koleksi, mastery, tantangan replay, lore, performa dan kandidat rilis. Jangan tandai roadmap keseluruhan selesai sebelum gate terpenuhi.

## Update 12 Desember — mastery
- [x] Skill tree enam menara: tiga cabang independen (Daya, Tempo, Jangkauan), masing-masing tiga tier, dibuka dengan koleksi resep unik; max +3% per cabang hanya untuk menara infused. Rank disimpan melalui max-merge existing; tidak ada pembelian ulang atau biaya yang dapat digandakan.
- [x] UI Mastery dari Kamus Pusaka, persyaratan tier, status terkunci/siap/aktif. 2638 assertion lulus, kompilasi seluruh C# lulus.
- [ ] Runtime UI/Android gate, lalu tantangan replay, lore, boss dan balancing lebih mendalam.

## Update 12 Desember — replay, lore dan boss
- [x] Milestone mingguan 15/25/35 gelombang, bonus satu kali per tier, kompatibel dengan reward lama, status hadiah terlihat.
- [x] Lore fiksi in-world bilingual untuk enam menara dan semua resep yang ditemukan; bukan klaim sejarah.
- [x] Boss transisi fase 2 memberi perisai 2% HP (sekali); fase 3 menghapus slow/stun saat transisi (sekali, tidak kebal permanen). Simulator diselaraskan.
- [x] 2865 assertion lulus; kompilasi C# lulus; 6/6 paired simulator smoke wins.
- [ ] Gate berikutnya: runtime 3D/UI, variasi aturan replay dan boss lebih lanjut, deterministic support tower tests, Android build dan final profiling.

- [x] Deterministic support branch checks 4/4; paired simulator 6/6; CI #65 quality gate passed, Android failed before Unity launch due Docker registry HTTP 500. Commit next retries build.
- [x] CI hardened: pre-pull exact Unity Android container with four attempts, to recover transient Docker registry errors; no masking of build failures.

## Update — reaksi dan signature boss
- [x] Empat reaksi cross-tower, window 1.5 detik, cooldown 2 detik per musuh, damage bonus 8%, tidak rekursif.
- [x] Sebelas boss memiliki signature fase kedua unik (shield/heal/haste/cleanse terbatas), banner bilingual, simulator parity. 2885 assertion, kompilasi C#, 4/4 support checks, 6/6 paired smoke.
- [ ] Gate Android terbaru, runtime, profil performa, preview dan challenge UX.

## Update — Kamus, variasi dan optimasi
- [x] Preview 3D cabang A/B level 5, cache berdasarkan resep dan cabang; kamera nonaktif di luar preview.
- [x] Tiga variasi mingguan baru (Gema Rimba, Barisan Pesisir, Ujian Pusaka) mulai 2027-W01 untuk menjaga rekor lama.
- [x] Mastery discovery scan sekali per pembangunan menara, bukan tiga kali. Kompilasi C# lulus.
- [ ] Visual runtime QA, attack preview, final profiling dan Android gate masih terbuka.

## Update — attack preview dan CI
- [x] Preview serangan Kamus: visual proyektil/area dengan warna fusi, dua mesh reuse, kamera terisolasi, tidak mengubah gameplay. Kompilasi C# lulus.
- [x] CI branch Codex tidak membatalkan build aktif saat ada commit lanjutan; main mempertahankan kebijakan lama.
- [ ] Verifikasi runtime dan release Android terbaru; belum layak rilis tanpa gate ini.

## Update — Ekspedisi dan Legendary Fusion
- [x] Ekspedisi: peta harian, 12 gelombang; 3 berkah awal, 2 pilihan berkah saat gelombang 4/8 selesai; hadiah pertama harian. Mode terpisah dari campaign.
- [x] Legendary Fusion: empat triple unordered, gate 24 penemuan per menara, biaya 2x base, bonus terbatas dan geometri modular. 2943 assertion dan kompilasi C# lulus.
- [ ] Runtime/pacing ekspedisi, integrasi Kamus legendaris, simulator triple, cuaca, visual premium, onboarding dan semua gate rilis. Tidak melakukan tes HP.

## Update — Legendary collection, weather and expedition balance
- [x] Kamus tab Legendary 24 varian; cuaca elemental 4 kondisi dengan buff +5% terbatas di Ekspedisi; petunjuk kontekstual infus/cuaca.
- [x] Geometri legendaris dengan kristal emissive tambahan, material shared, tanpa Update.
- [x] 5503 assertion, kompilasi C#, 15/15 conservative expedition smoke (5 peta, 3 seed, 12 waves, 15 lives, +25% gold, tower-only/no weather or mid-run blessings), 4/4 support checks dan 6/6 paired campaign smoke.
- [ ] Runtime QA, visual review, full simulation across blessings, Android & final commercial release gates.

## Kandidat QA Android #82
- APK #82 (5729652): build, validasi Android, dan artifact berhasil. https://github.com/fermimirza-Claude/Nusantara-TD/actions/runs/48964204715
- Unity QA: latihan fusi dan simpanan resep, replay berskor dan ekspor PNG, klaim kontrak tanpa duplikasi, pembelian dan pemulihan kosmetik kepeng, perbaikan material setelah menu dimuat ulang.
- 5514 assertion katalog, suite penyimpanan, dan stress efek dua preset lulus. Stress Editor tidak mengukur performa Android.
- Rilis: AAB 1.0.0 terhenti pada secret ANDROID_KEYSTORE_BASE64. Akun Play Console sedang diverifikasi. Pembelian Paket Pendukung dan AAB produksi belum terverifikasi.