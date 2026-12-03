# Simulator Balancing

Memainkan semua stage secara otomatis dengan pemain AI untuk mengecek tingkat kesulitan,
tanpa perlu membuka Unity. Angka menara, musuh, hero, stage, dan kurva gelombang dibaca
langsung dari `Assets/NusantaraTD/Scripts/Data/Database.cs`.

```bash
cd Tools/balance_sim
python3 sim.py --kpi              # cek semua target KPI balancing (exit 1 bila ada yang gagal)
python3 sim.py --heroes           # bandingkan Gatotkaca, Srikandi, Si Pitung
python3 sim.py                    # semua stage, Normal, tanpa Pusaka
python3 sim.py --pusaka           # anggap pemain sudah punya Pusaka sesuai progres wajar
python3 sim.py --diff 0 1 2       # Santai, Normal, Neraka
python3 sim.py --ai 0             # pemain santai (tidak menyesuaikan menara dengan musuh)
python3 sim.py --stage 2 --hero srikandi   # satu stage dengan hero tertentu
```

Hasil terakhir ada di `hasil_simulasi.txt`.

Simulator v2 meniru game secara real-time (langkah 0,05 detik): proyektil punya waktu tempuh
(panah 14, sihir 8, panah hero 13 unit/detik; peluru meriam balistik 0,7 detik ke posisi musuh
yang diprediksi), musuh punya offset lateral, pendekar & hero berjalan menghampiri musuh,
ketiga hero lengkap dengan jurus & cooldown, Petir Batara 3 sambaran, dan Bala Bantuan.
Level hero mengikuti progres XP alami. Yang masih disederhanakan: AI tidak memindah hero
dan tidak mengatur titik kumpul pendekar, jadi pemain manusia biasanya sedikit lebih baik.

Generator gelombang dan acakannya di-port 1:1 dari C#; konstantanya (`WaveBase`, `BossWaveShare`,
`GroupGapMul`, dll.) dibaca dari `Database.cs`. Kalau mengubah *logika* `MakeWave` di C#,
ubah juga `make_wave` di `sim.py`.
