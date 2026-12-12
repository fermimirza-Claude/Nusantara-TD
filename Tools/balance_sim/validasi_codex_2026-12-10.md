# Validasi balancing — 10 Desember 2026

Baseline: main `5adaf32e54ac504a91e85774cc01fa9a39bb5439` (audit awal). Python 3.15.2. Jalankan `python Tools/balance_sim/sim.py --kpi`, exit code 0.

## Hasil
- 9/9 KPI LULUS.
- Normal: 100/100 stage, 3/3 percobaan per stage. Semua percobaan mempertahankan 100% nyawa.
- Santai: 100/100 stage; semua mempertahankan 100% nyawa.
- 100/100 stage Normal juga dapat dimenangkan tanpa hero dan mantra, 3/3 percobaan per stage.
- Endless: ambang 20 gelombang lulus.
- Bab 1 tanpa Pusaka dan Bab 1–2 menara saja (pemain santai) lulus.

## Temuan kandidat
KPI kurva menanjak menerima selisih nol (semua 100% nyawa); jadi kelulusan tidak membuktikan peningkatan kesulitan. Mode tower-only menunjukkan variasi nyata: stage 10 rata-rata 58%, stage 68 68%, stage 70/80 65%. Stage 68 dan 80 kehilangan hingga 35% nyawa pada satu gelombang dalam skenario tower-only (bukan KPI Normal dengan hero). Jangan ubah balancing dulu; verifikasi dengan playtest. 

## Batas
Ini simulasi Python, bukan Unity runtime. Unity CLI tidak menemukan Editor dengan Pipeline terhubung. FPS, penggunaan memori dan playtest perangkat belum diukur. Issue #6 tetap terbuka karena playtest belum selesai.
