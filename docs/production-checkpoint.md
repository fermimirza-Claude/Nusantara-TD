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
