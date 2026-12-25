# Paket Rilis Google Play — Nusantara TD

## 1. Yang harus dilakukan pemilik (tidak bisa diwakilkan)
- [ ] **Keystore upload.** Buat di PC sendiri, simpan salinannya di dua tempat, jangan kirim lewat chat:
      `keytool -genkeypair -v -keystore upload-keystore.jks -alias upload -keyalg RSA -keysize 2048 -validity 10000`
- [ ] Isi 4 secret di GitHub (Settings > Secrets and variables > Actions): `ANDROID_KEYSTORE_BASE64`,
      `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.
      Base64 di PowerShell: `[Convert]::ToBase64String([IO.File]::ReadAllBytes("upload-keystore.jks")) | Set-Clipboard`
- [ ] Verifikasi akun Play Console selesai.
- [ ] Jalankan Actions > **Build Rilis Play Store (AAB)**.
- [ ] Bila akun pribadi dibuat setelah 13 Nov 2023: closed test minimal 12 penguji selama 14 hari tanpa putus. Undang 20 orang agar aman.
- [ ] Buat 7 produk **sekali beli** (one-time, bukan langganan) di Play Console > Monetize > In-app products. ID harus persis sama;
      harga kolom kanan hanya saran, angka akhir ditentukan pemilik. Uji pembelian, pembatalan, dan "Pulihkan pembelian" dengan license tester.

      | ID produk | Isi | Saran harga |
      |---|---|---|
      | `nusantara_hero_hanoman` | Hero Hanoman | Rp25.000 |
      | `nusantara_hero_candrakirana` | Hero Candra Kirana | Rp25.000 |
      | `nusantara_hero_lembuswana` | Hero Lembuswana | Rp25.000 |
      | `nusantara_hero_bundle` | Ketiga hero khusus | Rp59.000 |
      | `nusantara_endless` | Endless di 9 wilayah (Bab 1 & Malam Satu Suro gratis) | Rp39.000 |
      | `nusantara_skin_pack` | 4 skin (kosmetik) | Rp29.000 |
      | `nusantara_supporter_pack` | Skin Penjaga Nusantara (kosmetik) | Rp15.000 |

## 2. Teks toko
**Nama (maks 30):** Nusantara TD: Tower Defense

**Deskripsi singkat ID (maks 80):** Lawan pocong, leak, dan Nyi Blorong. Bangun menara, selamatkan desa Nusantara!

**Short description EN (max 80):** Defend Indonesian villages from ghosts of legend. Build, upgrade, survive!

**Deskripsi lengkap ID**
Gerbang alam gaib terbuka. Pocong melompat di jalan desa, leak terbang di atas sawah, dan Nyi Blorong menunggu di keraton
bawah laut. Hanya menaramu yang bisa menghentikan mereka.

- 100 stage di 10 wilayah, dari Aceh sampai Papua, masing-masing dengan boss legenda setempat
- 29 makhluk cerita rakyat, masing-masing dengan perilaku yang menuntut siasat berbeda
- 6 menara khas: Menara Panah, Meriam, Pondok Dukun, Padepokan, Pendopo Gamelan, dan Bambu Runcing
- 23 pahlawan (3 di antaranya hero khusus berbayar), termasuk Gatotkaca, Srikandi, dan Cut Nyak Dhien, lengkap dengan jurusnya
- Gabungkan delapan elemen menjadi menara fusi
- Mode tanpa akhir dengan pilihan berkah tiap 5 gelombang (2 peta gratis, 9 wilayah lain berbayar)
- Event tiap bulan, tantangan mingguan, ekspedisi harian, dan mode Neraka bagi yang mencari kesulitan sejati
- Bisa dimainkan offline. Tanpa undian, dan iklan hanya diputar bila kamu memilih menontonnya untuk hadiah. Semua stage bisa ditamatkan tanpa membeli; hero khusus setara hero biasa

**Full description EN**
The gate to the spirit world is open. Pocong hop down the village road, leak soar above the rice fields, and the serpent queen
Nyi Blorong waits in her palace beneath the sea. Only your towers can stop them.

- 100 stages across 10 regions, from Aceh to Papua, each with a boss from local legend
- 29 creatures of folklore, each with behavior that calls for a different tactic
- 6 unique towers, from Arrow Towers to a Gamelan Pavilion that empowers its neighbours
- 23 heroes of Indonesian history and myth (3 are paid special heroes), each with a signature skill
- Combine eight elements into fusion towers
- Endless mode with a blessing to pick every 5 waves (2 free maps, 9 more regions as a purchase)
- Monthly events, weekly challenges, daily expeditions, and a Hell difficulty for true strategists
- Play offline. No random boxes, and ads play only when you choose one for a reward. Every stage can be beaten without buying; special heroes match regular heroes

**Gambar & video**: push commit yang pesannya berisi `[media]`, unduh artifact `foto-toko` dan `foto-klip1`..`6` ke satu folder, lalu
`python3 Tools/store/make_store.py <folder_foto> <folder_keluar>` (8 screenshot, grafis fitur, dan video per bahasa, semuanya dari game asli).

## 3. Data safety & rating (jawaban sesuai kode saat ini)
- Data dikumpulkan & dibagikan: **ya, oleh Google Mobile Ads 25.6.0** (developers.google.com/admob/android/privacy/play-data-disclosure):
  perkiraan lokasi (dari alamat IP), interaksi aplikasi, log error & diagnostik, ID perangkat. Tujuan: iklan, analisis, pencegahan penipuan. Terenkripsi saat dikirim.
- ID Iklan: **ya**, untuk iklan. Izin `AD_ID` ditambahkan pustaka iklan.
- Unity IAP 5.3.1 tidak mengumpulkan data; versi 5.4+ mengumpulkan.
- Pembelian dalam aplikasi: **ya** (hero khusus, skin, mode Endless; sekali beli). Iklan: **ya** (video berhadiah, sukarela).
- Kekerasan fantasi ringan tanpa darah, tema horor/mitologi: **ya**. Judi & interaksi antarpemain: **tidak**.
- Kebijakan privasi: `docs/privacy.html`.

## Iklan AdMob
- [ ] Buat akun di admob.google.com, tambah aplikasi Android "Nusantara TD", lalu buat unit iklan **Rewarded**.
- [ ] Isi `AdIds.RealApp` (memakai tanda `~`) dan `AdIds.RealRewarded` (memakai tanda `/`) di `Meta/Ads.cs`. Tanpa ini rilis 1.x berjalan tanpa iklan.
- [ ] Buat pesan izin GDPR di AdMob > Privacy & messaging sebelum rilis ke Eropa.
- [ ] Pasang `app-ads.txt` sesuai petunjuk AdMob setelah situs pengembang ada di listing.
- Jangan pernah menonton/mengetuk iklan asli dari game sendiri. Build harian 0.x selalu memakai iklan contoh Google.

## 4. Lisensi audio
Efek suara dan dua musik (`Resources/Audio`) dibuat dengan ElevenLabs lewat akun pemilik (paket Starter, 23 Des 2026).
Simpan bukti langganan dan cek ketentuan pemakaian komersialnya sebelum rilis.

## 5. Gerbang mutu sebelum rilis
- [ ] Setelan > **Uji Performa** di minimal 2 HP: rata-rata >= 45 FPS, 1% terendah >= 28.
- [ ] Main dari instal bersih sampai stage 5 tanpa penjelasan siapa pun (minimal 3 orang yang belum pernah melihat gamenya).
- [ ] Pembelian, batal beli, dan pulihkan pembelian lewat jalur internal testing.
