# Simulator Balancing

Memainkan stage secara otomatis dengan pemain AI untuk mengecek tingkat kesulitan,
tanpa perlu membuka Unity. Angka menara, musuh, hero, tabel 10 bab x 10 stage, dan kurva
gelombang dibaca langsung dari `Assets/NusantaraTD/Scripts/Data/Database.cs`.

```bash
cd Tools/balance_sim
python3 sim.py --kpi                         # semua KPI kampanye 100 stage (exit 1 bila ada yang gagal, ± 3 menit)
python3 sim.py --curve --pusaka --hero rotasi # kurva 100 stage + ringkasan per bab (paralel semua core)
python3 sim.py --curve --pusaka --ai 0 --diff 0   # kurva untuk pemain santai di mode Santai
python3 sim.py --heroes                      # bandingkan Gatotkaca, Srikandi, Si Pitung (Bab 1 & 10 Boss Stage)
                                              # target: selisih rata-rata sisa nyawa antar-hero <= 5 poin
python3 sim.py --stage 0 9 --hero srikandi   # stage tertentu (nomor mulai 0) dengan hero tertentu
python3 sim.py --curve --pusaka --json hasil.json  # simpan hasil per stage untuk penyetelan otomatis
```

Hasil terakhir ada di `hasil_simulasi.txt`.

## Yang disimulasikan

Simulator v2 meniru game secara real-time (langkah 0,05 detik): proyektil punya waktu tempuh
(panah 14, sihir 8, panah hero 13 unit/detik; peluru meriam balistik 0,7 detik ke posisi musuh
yang diprediksi), musuh punya offset lateral, pendekar & hero berjalan menghampiri musuh,
Petir Batara 3 sambaran, dan Bala Bantuan. Ketiga hero lengkap dengan jurusnya:

| Hero | Serangan | Jurus (`skillPower`, cooldown -3%/level) |
|---|---|---|
| Gatotkaca | jarak dekat, menghadang; **pasif terbang**: tanpa lawan darat, menghantam musuh terbang dalam radius `antiAir` 2,8 | Hantaman Bumi: 200 damage area + pingsan 2 detik (15 dtk) |
| Srikandi | panah jarak jauh (3,8), bisa kena musuh terbang | Hujan Panah: 10 panah x 34 damage di area terpadat (15 dtk) |
| Si Pitung | golok cepat (0,6 dtk) | Golok Kilat: melesat menebas sampai 6 musuh x 65 damage, lalu **kembali ke posnya** (22 dtk) |

`--hero rotasi` memakai Gatotkaca, Srikandi, dan Si Pitung bergantian di tiap percobaan
(Srikandi mulai stage 7, Si Pitung mulai stage 15, kira-kira saat kepeng cukup).

Progres pemain dimodelkan wajar: level hero dari XP alami, Pusaka dibeli dari 2,5 bintang per stage
yang sudah dimenangkan (urutan `PUSAKA_ORDER`). Yang masih disederhanakan: AI tidak memindah hero
dan tidak mengatur titik kumpul pendekar, jadi pemain manusia biasanya sedikit lebih baik.

## KPI kampanye (`--kpi`)

1. Normal, pemain cakap, Pusaka alami, hero bergiliran: 100/100 stage menang.
2. Santai, pemain santai (tidak menyesuaikan menara dengan musuh): 100/100 stage menang.
3. Tidak ada gelombang yang membocorkan > 25% nyawa (Normal), termasuk 10 Boss Stage.
4. Bab 1 stage 1-9 menang di Normal tanpa Pusaka (pemain baru).
5. Kurva tiap bab menanjak: stage 1-3 lebih longgar daripada stage 7-10.
6. Tidak ada lonjakan: sisa nyawa rata-rata antar-stage berurutan turun maksimal 35 poin.
7. Mode tanpa akhir dengan Pusaka lengkap bertahan >= 20 gelombang.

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
