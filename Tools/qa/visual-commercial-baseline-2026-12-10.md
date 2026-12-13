# Nusantara TD — visual polish & commercial QA (10 Desember 2026)

## Art direction
Pertahankan identitas mitologi Nusantara: stylized fantasy 3D, batu dan kayu hangat, warna sihir emas/teal/ungu, UI ukiran. Dunia dan musuh terbaca dari sudut TD, jangan mengandalkan banyak polygon. Bioma lava tetap gelap dan merah-hitam.

## Perubahan diuji
- Warna Aceh lebih alami, normal texture diturunkan, tepi jalan lebih tenang; bioma lava tetap bercahaya.
- Kamera awal lebih lebar; gunung besar ditempatkan di luar arena dan jalur; vegetasi hidup di Endless dihapus.
- Miniatur masjid Aceh diperinci dengan fasad berlapis, kubah, pilaster, minaret, undakan.
- Ikon coin, kepeng, hati, bintang memiliki relief; reward campuran menampilkan dua ikon.
- Lifecycle aset unik level (mask, texture, material, mesh) terkendali; runtime membuktikan tiga aset level lama dihancurkan saat restart.
- Pool proyektil: smoke test reset posisi, rotasi spin, reuse dan gameplay nyata (3 tower dibangun; 3 kill, 20 nyawa, 2 jenis pool aktif).
- Target API Android 36 ditetapkan pada NusantaraSetup untuk build; QA CI menjalankan simulator dan save tests sebelum APK.

## Validasi
Unity 6000.6.11f1: kompilasi 0 error dan console 0 error runtime pada uji PC. Loading menu (atlas berhasil); stage 1 berjalan; stage 10/30/60/70/90/100 dan Endless berhasil dibuat. 9/9 KPI balancing, 25 assertion save/merge/codec lulus di .NET 8.0.318. Build APK branch sebelumnya #51 berhasil, artifact zip 96,667,461 bytes. Build commit ini menunggu CI.

Penilaian visual sementara berdasarkan capture Editor (bukan HP): palet 3/5; keseragaman gaya 3/5; kedalaman lighting 3/5; siluet 3/5; UI 3/5; feedback 3/5. Belum setara produksi studio besar secara terverifikasi; dibutuhkan pass karakter/animasi dan lingkungan chapter lain, penilaian visual semua layar, perangkat fisik dan QA rilis.

## Gerbang rilis terbuka
- Google Play target API 36 untuk app baru/update (https://support.google.com/googleplay/android-developer/answer/11926878). Verifikasi manifest APK/AAB.
- Verifikasi native libraries 16 KB page alignment (https://developer.android.com/guide/practices/page-sizes).
- AAB bertanda tangan upload key, internal/closed test, data safety, content rating, metadata store, lisensi aset.
- Google Play Games ID leaderboard/achievement dan uji login/cloud belum dikonfigurasi.
- Akun personal dibuat setelah 13 Nov 2023 memerlukan closed testing sesuai syarat Play (https://support.google.com/googleplay/android-developer/answer/14151465).
- Pengujian HP dilewati atas arahan pemilik; tidak ada klaim FPS atau kesiapan produksi final, tidak ada publikasi.
