# Simulator Balancing

Memainkan stage secara otomatis dengan pemain AI untuk mengecek tingkat kesulitan,
tanpa perlu membuka Unity. Angka menara, musuh, hero, tabel 10 bab x 10 stage, dan kurva
gelombang dibaca langsung dari `Assets/NusantaraTD/Scripts/Data/Database.cs`.

```bash
cd Tools/balance_sim
python3 sim.py --kpi                         # semua KPI kampanye 100 stage (exit 1 bila ada yang gagal, ± 3 menit)
python3 sim.py --curve --pusaka --hero rotasi # kurva 100 stage + ringkasan per bab (paralel semua core)
python3 sim.py --curve --pusaka --ai 0 --diff 0   # kurva untuk pemain santai di mode Santai
python3 sim.py --heroes                      # bandingkan 20 hero (Bab 1 tanpa Pusaka & 10 Boss Stage, ± 8 menit)
python3 sim.py --heroes --only sakera barong # sebagian hero saja
python3 sim.py --stage 0 9 --hero srikandi   # stage tertentu (nomor mulai 0) dengan hero tertentu
python3 sim.py --curve --pusaka --json hasil.json  # simpan hasil per stage untuk penyetelan otomatis
```

Hasil terakhir ada di `hasil_simulasi.txt`.

## Yang disimulasikan

Simulator v2 meniru game secara real-time (langkah 0,05 detik): proyektil punya waktu tempuh
(panah 14, sihir 8, panah hero 13 unit/detik; peluru meriam balistik 0,7 detik ke posisi musuh
yang diprediksi), musuh punya offset lateral, pendekar & hero berjalan menghampiri musuh,
Petir Batara 3 sambaran, dan Bala Bantuan. Ketiga hero lengkap dengan jurusnya:

20 hero dengan 13 mekanik jurus (`HeroSkill`), semuanya di-port dari `Hero.UseSkill` dan
`Hero.TickSkillEffects`. Angka tiap hero (`skillPower`, `skillRadius`, `skillDuration`, `skillCount`)
dibaca dari `InitHeroes()` di `Database.cs`:

| Mekanik | Hero | Cara kerja di simulator |
|---|---|---|
| HantamanBumi | Gatotkaca | damage area + pingsan; pasif terbang (`antiAir`) menghantam musuh udara |
| HujanPanah | Srikandi, Biwar | proyektil jatuh di kerumunan terpadat |
| GolokKilat | Si Pitung, Diponegoro | melesat menebas beberapa musuh, lalu kembali ke pos |
| Semangat | Cut Nyak Dhien, Gajah Mada | menara dalam radius: damage +skillPower% selama durasi |
| Penyembuhan | Bundo Kanduang, Barong | pulihkan HP sekutu; Barong juga melukai musuh |
| Kutukan | Si Pahit Lidah | musuh dalam radius membatu + damage sihir |
| Panggil | Prabu Siliwangi, Tambun Bungai | memanggil harimau / prajurit Dayak sementara |
| Rezeki | Si Kabayan | langsung menambah emas |
| Perangkap | Timun Mas, Panglima Burung | zona lumpur/racun: lambat 50% + racun |
| Tameng | Kapitan Pattimura | kebal, serangan 2x, musuh sekitar lambat |
| Pusaran | Sakera | putaran celurit: damage area tiap 0,3 dtk |
| Ombak | Putri Mandalika | mendorong musuh mundur sepanjang jalur |
| Tikaman | Hang Tuah, Sawerigading | damage murni ke musuh ber-HP terbesar |

AI memakai jurus saat syaratnya masuk akal (mis. >= 3 musuh di radius, ada boss, sekutu terluka).
Penyihir (`Magic()`) menyerang dengan damage sihir.

`--hero rotasi` memakai hero berbeda di tiap stage x percobaan, dari hero yang wajar sudah dimiliki:
Srikandi mulai stage 7, Si Pitung mulai stage 15, hero daerah sejak bab asalnya.

Progres pemain dimodelkan wajar: level hero dari XP alami, Pusaka dibeli dari 2,5 bintang per stage
yang sudah dimenangkan (urutan `PUSAKA_ORDER`). Yang masih disederhanakan: AI tidak memindah hero
dan tidak mengatur titik kumpul pendekar, jadi pemain manusia biasanya sedikit lebih baik.

## KPI kampanye (`--kpi`)

1. Normal, pemain cakap, Pusaka alami, hero bergiliran (semua 20 hero ikut): 100/100 stage menang.
2. Santai, pemain santai (tidak menyesuaikan menara dengan musuh): 100/100 stage menang.
3. Tidak ada gelombang yang membocorkan > 25% nyawa (Normal), termasuk 10 Boss Stage.
4. Bab 1 stage 1-9 menang di Normal tanpa Pusaka (pemain baru).
5. Kurva tiap bab menanjak: stage 1-3 lebih longgar daripada stage 7-10.
6. Tidak ada lonjakan: sisa nyawa rata-rata antar-stage berurutan turun maksimal 35 poin.
7. Mode tanpa akhir dengan Pusaka lengkap bertahan >= 20 gelombang.
8. Menara saja (`--hero none`: tanpa hero, tanpa Petir & Bala), Normal, pemain cakap: 100/100 stage menang
   (Bab 1 tanpa Pusaka). Hero & mantra adalah bonus, bukan syarat menang.
9. Menara saja, pemain santai: Bab 1-2 menang (pemain baru).
10. Normal tidak datar: menara saja menyisakan rata-rata 45-85% nyawa.
11. Neraka tidak mustahil: tiap stage bisa dimenangkan pemain maksimal (semua Pusaka, hero Lv 10).
12. Neraka menantang: pemain cakap menang 75-98%, sisa nyawa 45-90%.

`hpMul`/`budgetMul` tiap stage disetel otomatis agar KPI 8 terpenuhi dengan sisa nyawa menanjak per bab
(stage 1-3 >= 85%, 4-6 >= 78%, 7-9 >= 70%, boss >= 60%). HP boss kampanye x `BossHpMul`.

## Menyetel stage

Setiap stage adalah satu baris di `Database.cs`:

```
"Nama | tata letak | gelombang | emas awal | tier | hpMul | budgetMul | jumlah jenis musuh"
```

- `tier`: kesulitan dasar; anggaran gelombang x (1 + 0,12 x tier). Naik di dalam bab, sedikit turun di awal bab berikutnya (pola gigi gergaji).
- `budgetMul`: koreksi per stage hasil penyetelan otomatis dengan simulator (tata letak & campuran musuh membuat kesulitan stage berbeda-beda).
- tata letak: nomor di `Layouts` + varian `a` asli, `x` cermin kiri-kanan, `y` cermin atas-bawah, `r` putar 180°.

Generator gelombang dan acakannya di-port 1:1 dari C#; konstantanya (`WaveBase`, `BossWaveShare`,
`AirShare`, `GroupGapMul`, dll.) dibaca dari `Database.cs`. Kalau mengubah *logika* `MakeWave` di C#,
ubah juga `make_wave` di `sim.py`.
