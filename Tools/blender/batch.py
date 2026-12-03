"""Menjalankan beberapa modul aset dalam satu proses Blender background.

Pemakaian: blender -b --factory-startup --python batch.py -- enemy_pocong enemy_kuntilanak ...
Tiap modul punya build() yang mengembalikan dict(mesh, rig, shots, target, dist). Hasil dicetak
sebagai satu baris "NTD_RESULT {...}" (per kunci: statistik atau pesan error).
"""
import sys, os, json, importlib, traceback
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ntd_lib as L

keys = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = {}
for k in keys:
    try:
        L.reset()
        mod = importlib.import_module(k)
        r = mod.build()
        st = L.finish(k, r["mesh"], r["rig"], r["shots"], target=r.get("target", (0, 0, 0.45)), dist=r.get("dist", 2.0))
        out[k] = {x: st[x] for x in ("tris", "height", "width", "actions", "bones")}
    except Exception:
        out[k] = {"error": traceback.format_exc()[-900:]}
print("NTD_RESULT " + json.dumps(out))
