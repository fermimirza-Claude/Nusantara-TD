# Checkpoint produksi Nusantara TD — Elemental Fusion

Branch codex/performance-audit, PR #1 draft. Main/latest tetap aman. Tidak melakukan tes HP.

## Roadmap dan status
- [ ] Fase 1: empat elemen, fusi, pilihan upgrade, fungsi pertempuran, balancing, penemuan.
  - [x] Katalog data 60 resep (24 tunggal, 36 fusi) dengan ID stabil dan pasangan tak berurutan.
  - [x] Unit test 186 assertion untuk data, ID, validasi, dan simetri.
  - [x] Integrasi runtime: dua infus opsional di level 5, biaya emas 75% / 125% harga menara dasar; cabang A/B tidak berubah. Fire damage & DoT, Water range & slow, Earth armor/stun, Wind attack speed; interaksi pasangan ringan. Gamelan mendapat efek aura.
  - [x] Uji runtime Unity: enam tipe menara, enam pasangan, biaya, spent, duplikasi/elemen ketiga, status, discovery dan merge lulus.
  - [ ] Simulator harus diperluas untuk mekanik infus (baseline lama belum memodelkan infus). Evaluasi ekonomi dan rebalance, terutama stun dan DoT.
- [ ] Fase 2: kamus fusi, penemuan permanen, preview, UI lokalisasi.
  - [x] Kamus Pusaka dapat dibuka dari Bestiari; enam filter menara, 60 resep, jumlah ditemukan, status terkunci, petunjuk kombinasi dan teks EN/ID.
  - [ ] Preview model 3D/animasi, info efek dan strategi, reward koleksi serta akses menu langsung.
- [ ] Fase 3: reaksi status, sinergi, kelemahan, boss multifase dan bahaya medan.
- [ ] Fase 4: visual modular elemen dan model asli, VFX, audio.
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
- Build #60 adalah APK tervalidasi terakhir sebelum perubahan fondasi; CI berikutnya mencakup unit test katalog. Lanjutkan dari HEAD GitHub (jangan gunakan clone lama tanpa sinkronisasi).
