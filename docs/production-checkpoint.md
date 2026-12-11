# Checkpoint produksi Nusantara TD — Elemental Fusion

Branch codex/performance-audit, PR #1 draft. Main/latest tetap aman. Tidak melakukan tes HP.

## Roadmap dan status
- [ ] Fase 1: empat elemen, fusi, pilihan upgrade, fungsi pertempuran, balancing, penemuan.
  - [x] Katalog data 60 resep (24 tunggal, 36 fusi) dengan ID stabil dan pasangan tak berurutan.
  - [x] Unit test 186 assertion untuk data, ID, validasi, dan simetri.
  - [ ] Integrasi runtime: pilihan elemen sebagai upgrade opsional terpisah dari cabang A/B, biaya dibayar sekali melalui Battle, efek berdasarkan menara, tidak mengubah tower dasar.
  - [ ] Tambahkan uji runtime dan simulator sebelum aktivasi default.
- [ ] Fase 2: kamus fusi, penemuan permanen, preview, UI lokalisasi.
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
- Build #60 adalah APK tervalidasi terakhir sebelum perubahan fondasi; jalankan CI untuk commit berikutnya.
