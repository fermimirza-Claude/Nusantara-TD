"""Menjalankan beberapa modul aset dalam satu proses Blender background.

Pemakaian: blender -b --factory-startup --python batch.py -- enemy_pocong enemy_kuntilanak ...
Tiap modul punya build() yang mengembalikan dict(mesh, rig, shots, target, dist). Hasil dicetak
sebagai satu baris "NTD_RESULT {...}" (per kunci: statistik atau pesan error).
"""
import sys, os, json, importlib, traceback
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ntd_lib as L
import bpy

VEIN = {"kuntilanak": "#7af0ff", "pocong": "#8aff7a", "tuyul": "#ffe04a", "buto_ijo": "#ff8a2a", "genderuwo": "#ff3a2a",
        "raja_genderuwo": "#ff2a5a", "leak": "#ff7a2a", "banaspati": None, "api_kecil": None, "nyi_blorong": "#ffd03a",
        "wewe_gombel": "#c86aff", "jenglot": "#ff3a3a", "babi_ngepet": "#ff5a8a", "buaya_putih": "#5ad8ff", "singa_barong": "#ffb03a",
        "raja_kuyang": "#ff3a6a", "calon_arang": "#b04aff", "suanggi": "#6affc8", "begu_ganjang": "#9a7aff", "cindaku": "#ffb02a",
        "parakang": "#ff6a4a"}
keys = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = {}
for k in keys:
    try:
        L.reset()
        if k.startswith("hero_") or k.startswith("unit_"):
            r = importlib.import_module("heroes").build(k.split("_", 1)[1])
        elif k.startswith("tower_"):
            r = importlib.import_module("towers").build(k[6:])
        elif k.startswith("fx_"):
            r = importlib.import_module("effects").build(k[3:])
        elif k.startswith("prop_"):
            r = importlib.import_module("env_hd").build(k[5:])
        elif k.startswith("env_"):
            r = importlib.import_module("environment").build(k[4:])
        else:
            r = importlib.import_module(k).build()
        if k.startswith("enemy_") and not r.get("static") and r.get("mesh") is not None:
            # retakan energi gaib bercahaya di kulit makhluk (warna per makhluk)
            vc = VEIN.get(k[6:], "#ff4a2a")
            if vc:
                L.veins(r["mesh"], L.mat("#98c491" if k == "enemy_pocong" else vc, glow=1.0 if k == "enemy_pocong" else 2.6), scale=7.0, cover=0.009 if k == "enemy_pocong" else 0.045, seed=len(k))
        if r.get("static"):
            if r.get("bake", k.startswith("prop_") or k.startswith("tower_")):
                import ntd_static as S
                objs = [o for o in bpy.data.objects if o.type == 'MESH']
                if r.get("wind"):
                    S.wind_weights(objs, *r["wind"])
                S.bake_static(objs, k, size=r.get("tex", 1024), wind=bool(r.get("wind")))
            st = L.finish_static(k, r["objs"], r.get("angles", (30, 210)), target=r.get("target", (0, 0, 0.5)), dist=r.get("dist", 2.6))
            out[k] = {x: st[x] for x in ("tris", "height", "objects")}
        else:
            st = L.finish(k, r["mesh"], r["rig"], r["shots"], target=r.get("target", (0, 0, 0.45)), dist=r.get("dist", 2.0))
            out[k] = {x: st[x] for x in ("tris", "height", "width", "actions", "bones")}
    except Exception:
        out[k] = {"error": traceback.format_exc()[-900:]}


def compose(keys, path, T=300):
    """Satu lembar pratinjau: baris = aset (urutan keys), kolom = idle/walk/attack/die."""
    import glob, numpy as np
    rows = []
    for k in keys:
        fs = sorted(glob.glob(os.path.join(L.OUT, "preview", k + "_[0-9]_*.png")))
        tiles = []
        for f in fs:
            im = bpy.data.images.load(f)
            im.scale(T, T)
            tiles.append(np.array(im.pixels[:], dtype=np.float32).reshape(T, T, 4))
            bpy.data.images.remove(im)
        if tiles:
            rows.append(np.concatenate(tiles, axis=1))
    if not rows:
        return
    W = max(r.shape[1] for r in rows)
    rows = [np.pad(r, ((0, 0), (0, W - r.shape[1]), (0, 0))) for r in rows]
    gap = np.zeros((6, W, 4), dtype=np.float32); gap[..., 3] = 1
    full = []
    for r in reversed(rows):  # piksel Blender dimulai dari bawah
        full += [r, gap]
    sheet = np.concatenate(full, axis=0)
    img = bpy.data.images.new("sheet", W, sheet.shape[0])
    img.pixels = sheet.ravel()
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()


import bpy
try:
    compose([k for k in keys if "error" not in out.get(k, {})], os.path.join(L.OUT, "preview", "sheet_" + keys[0] + ".png"))
except Exception:
    out["_sheet"] = {"error": traceback.format_exc()[-600:]}
print("NTD_RESULT " + json.dumps(out))
