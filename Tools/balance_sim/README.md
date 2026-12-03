# Simulator Balancing

Memainkan semua stage secara otomatis dengan pemain AI untuk mengecek tingkat kesulitan,
tanpa perlu membuka Unity. Angka menara, musuh, hero, stage, dan kurva gelombang dibaca
langsung dari `Assets/NusantaraTD/Scripts/Data/Database.cs`.

```bash
cd Tools/balance_sim
python3 sim.py                    # semua stage, Normal, tanpa Pusaka
python3 sim.py --pusaka           # anggap pemain sudah punya Pusaka sesuai progres wajar
python3 sim.py --diff 0 1 2       # Santai, Normal, Neraka
python3 sim.py --ai 0             # pemain santai (tidak menyesuaikan menara dengan musuh)
python3 sim.py --stage 2 -v       # satu stage + detail kebocoran per gelombang
```

Hasil terakhir ada di `hasil_simulasi.txt`.

Catatan: pertempuran disederhanakan (proyektil instan, posisi pendekar langsung di musuh),
sehingga hasilnya perkiraan. Generator gelombang dan acakannya di-port 1:1 dari C#.
Kalau mengubah `MakeWave` di C#, ubah juga `make_wave` di `sim.py`.
