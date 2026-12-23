"""20 hero Nusantara HD dari tabel data + komponen (penutup kepala, pakaian, senjata) di atas kit humanoid.
Kunci aset: hero_<id>. Semua menghadap +Y, tangan kanan (+X) memegang senjata utama."""
from ntd_lib import *

# id: kulit, warna utama, aksen, kelamin, tubuh, perlengkapan, senjata, gaya serang, gaya jalan
H = {
    "gatotkaca":   dict(skin="#a8704a", c1="#1e325b", c2="#d8ae56", fem=0, girth=1.38, gear="gelung zirah sayap", wpn="", atk="melee"),
    "srikandi":    dict(skin="#c48a5e", c1="#a83a6a", c2="#e8c860", fem=1, girth=0.9, gear="gelung selendang gaun", wpn="busur", atk="bow"),
    "pitung":      dict(skin="#b07a52", c1="#1e1e22", c2="#c8302a", fem=0, girth=1.0, gear="peci baju sarung_bahu", wpn="golok", atk="melee"),
    "cutnyak":     dict(skin="#c48a5e", c1="#2a2622", c2="#c8a040", fem=1, girth=0.95, gear="kerudung gaun", wpn="rencong", atk="melee"),
    "hangtuah":    dict(skin="#b07a52", c1="#c8a040", c2="#6a1a1a", fem=0, girth=1.05, gear="tanjak baju sampin", wpn="keris", atk="melee"),
    "bundo":       dict(skin="#c48a5e", c1="#7a1a2a", c2="#e0c040", fem=1, girth=1.0, gear="tingkuluak gaun", wpn="tongkat", atk="cast"),
    "pahitlidah":  dict(skin="#9a6440", c1="#4a3a5a", c2="#b0b0b0", fem=0, girth=0.95, gear="ikat jubah janggut", wpn="tongkat", atk="cast"),
    "siliwangi":   dict(skin="#b07a52", c1="#e8e0d0", c2="#d8b030", fem=0, girth=1.1, gear="mahkota jubah", wpn="keris", atk="melee"),
    "kabayan":     dict(skin="#a8704a", c1="#3a6a3a", c2="#d8c8a0", fem=0, girth=0.95, gear="caping baju sarung_bahu", wpn="ketapel", atk="cast"),
    "timunmas":    dict(skin="#c48a5e", c1="#e0b030", c2="#3a8a3a", fem=1, girth=0.85, gear="konde gaun", wpn="kantong", atk="cast"),
    "diponegoro":  dict(skin="#b07a52", c1="#f0ece0", c2="#2a6a3a", fem=0, girth=1.05, gear="sorban jubah selempang", wpn="keris", atk="melee"),
    "gajahmada":   dict(skin="#a8704a", c1="#8a3a1a", c2="#d8b030", fem=0, girth=1.25, gear="helm zirah", wpn="tombak perisai", atk="melee"),
    "sakera":      dict(skin="#9a6440", c1="#1a1a1a", c2="#c83a2a", fem=0, girth=1.05, gear="udeng baju_belang kumis", wpn="celurit", atk="melee"),
    "mandalika":   dict(skin="#c48a5e", c1="#2a7aa8", c2="#f0d8a0", fem=1, girth=0.88, gear="mahkota gaun selendang", wpn="", atk="cast"),
    "panglimaburung": dict(skin="#a8704a", c1="#5a2a1a", c2="#e0d040", fem=0, girth=1.0, gear="bulu rompi cawat", wpn="sumpit", atk="cast"),
    "tambunbungai": dict(skin="#9a6440", c1="#2a1a1a", c2="#e8e0c8", fem=0, girth=1.15, gear="bulu rompi cawat", wpn="mandau perisai", atk="melee"),
    "sawerigading": dict(skin="#b07a52", c1="#1f4f8a", c2="#e8c860", fem=0, girth=1.05, gear="tanjak baju sampin", wpn="badik", atk="melee"),
    "pattimura":   dict(skin="#8a5434", c1="#a8221a", c2="#e8e0c8", fem=0, girth=1.1, gear="ikat baju", wpn="parang salawaku", atk="melee"),
    "biwar":       dict(skin="#6a3e24", c1="#6a3a1a", c2="#f0e0a0", fem=0, girth=1.1, gear="bulu_tinggi rok kalung", wpn="tombak", atk="melee"),
    # prajurit padepokan (3 tingkat) & milisi bala bantuan -> kunci unit_<id>
    "pendekar1":   dict(skin="#a8704a", c1="#1a1a1a", c2="#c83a2a", fem=0, girth=1.0, gear="ikat baju sampin", wpn="golok", atk="melee"),
    "pendekar2":   dict(skin="#9a6440", c1="#22264a", c2="#e8c860", fem=0, girth=1.05, gear="udeng baju sampin", wpn="golok perisai", atk="melee"),
    "pendekar3":   dict(skin="#a8704a", c1="#4a1a1a", c2="#e8b83a", fem=0, girth=1.12, gear="tanjak zirah sampin", wpn="parang perisai", atk="melee"),
    "milisi":      dict(skin="#b07a52", c1="#5a6a3a", c2="#d8c8a0", fem=0, girth=0.95, gear="caping baju", wpn="tombak", atk="melee"),
}


# warna energi (garis pusaka, senjata, mata) per hero — "mitologi + energi"
EN = {"gatotkaca": "#4ad8ff", "srikandi": "#ff5ad0", "pitung": "#ff3a3a", "cutnyak": "#ffd24a", "hangtuah": "#3affd0",
      "bundo": "#ffb03a", "pahitlidah": "#b04aff", "siliwangi": "#ffcf3a", "kabayan": "#7aff5a", "timunmas": "#ffe04a",
      "diponegoro": "#4aff8a", "gajahmada": "#ff8a2a", "sakera": "#ff4a4a", "mandalika": "#4ae0ff", "panglimaburung": "#ff9a2a",
      "tambunbungai": "#ff5a2a", "sawerigading": "#3a9aff", "pattimura": "#ff3a5a", "biwar": "#5affb0",
      "pendekar1": "#ff6a3a", "pendekar2": "#5a8aff", "pendekar3": "#ffc83a", "milisi": "#c8ff6a"}


def build_hero(hid):
    d = H[hid]
    skin, c1, c2 = mat(d["skin"], rough=0.66), mat(d["c1"], rough=0.75), mat(d["c2"], rough=0.45, metal=0.3)
    dark, hairm = mat("#1a1614", rough=0.6), mat("#120e0c", rough=0.5)
    steel, wood, gold = mat("#c8ccd2", rough=0.25, metal=0.9), mat("#6a4428", rough=0.7), mat("#e8b83a", rough=0.3, metal=0.7)
    skin["kind"] = "face"
    white, eye = mat("#f6f2ea", rough=0.4), mat("#2a1a12", rough=0.3)
    gear, wpn, fem = d["gear"].split(), d["wpn"].split(), d["fem"]
    en = EN.get(hid, d["c2"])
    eg = mat("#ca72ad" if hid == "srikandi" else en, glow=1.15 if hid == "srikandi" else 1.3)                       # garis energi / bilah pusaka
    eye = mat("#" + "".join("%02x" % int(int(en[i:i + 2], 16) * 0.55 + v * 0.3) for i, v in ((1, 90), (3, 50), (5, 30))), rough=0.3)   # iris: warna pusaka yang diredam
    lip = mat("#" + "".join("%02x" % int(int(d["skin"][i:i + 2], 16) * k + v) for i, k, v in (((1, 0.62, 78), (3, 0.42, 14), (5, 0.45, 26)) if fem else ((1, 0.72, 22), (3, 0.58, 8), (5, 0.62, 10)))), rough=0.5)
    lip["kind"] = "face"
    pants = c1 if ("gaun" in gear or "jubah" in gear) else (dark if "cawat" in gear or "rok" in gear else c1)
    bare = "cawat" in gear or "rok" in gear
    P = humanoid(skin, girth=d["girth"], head=1.05 if fem else 1.0, tris=2400, muscle=0.25 if fem else 0.9, hero=2 if fem else 1, legs_skin=skin if bare else pants,
                 shoes=None if bare else mat("#3a2a1e", rough=0.7))
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    top = hZ + 0.11 * s
    g = d["girth"]
    # wajah: mata putih + pupil gelap, alis, mulut
    face_hero(P, eye, white, hairm, lip, skin, fem=bool(fem), stern=0.2 if fem else 0.8)
    # rambut: tudung yang mengikuti bentuk kepala + jambul depan; perempuan: rambut panjang tergerai
    body, ho = P["body"], P["headobj"]
    fyc = hy + 0.03 * s
    covered = "sorban" in gear or "helm" in gear or "kerudung" in gear
    if not covered:
        back = 0.12 * s if fem else 0.07 * s
        hat = any(k in gear for k in ("peci", "tanjak", "udeng", "ikat", "mahkota", "gelung", "tingkuluak", "bulu", "bulu_tinggi"))
        def hair_pred(c, b):
            if hat and c.y > fyc + 0.035 * s:      # dahi tertutup penutup kepala: tidak perlu poni yang menembus kain
                return False
            if c.y > fyc + 0.04 * s and c.z < hZ + 0.055 * s + 0.02 * s * abs(c.x) / (0.1 * s):   # wajah & dahi terbuka, garis rambut melengkung
                return False
            if abs(c.x) > 0.075 * s and c.z < hZ + 0.0 * s and c.y > fyc - 0.03 * s:   # telinga & pipi
                return False
            return c.z > hZ - (back if c.y < fyc else 0.01 * s)
        shell(ho, hair_pred, hairm, 0.014 * s, name="rambut")
        if not hat:
            part("sphere", (0.02 * s, fyc + 0.075 * s, hZ + 0.075 * s), (0.085 * s, 0.05 * s, 0.035 * s), "head", hairm, rot=(-30, 0, -12), seg=14)   # sibakan rambut
        if fem:
            lathe((0, fyc - 0.06 * s), [(0.085 * s, hZ - 0.04 * s), (0.09 * s, hZ - 0.12 * s), (0.075 * s, shZ - 0.05 * s), (0.045 * s, shZ - 0.14 * s)],
                  "hair", hairm, folds=7, amp=0.12, seg=18, ry=0.55, name="rambut_panjang")
    # pakaian yang mengikuti bentuk tubuh (salinan permukaan badan yang digembungkan)
    el_z, hd_z = P["elbow"][2], P["hand"][2]
    TB = ("hips", "spine", "head")
    core = lambda c, b: b in TB or (b.startswith("arm") and abs(c.x) < sx - 0.012 * s and c.z > shZ - 0.12 * s)
    torso = lambda c, b: core(c, b) and hipZ - 0.035 * s < c.z < shZ + 0.035 * s
    sleeve_short = lambda c, b: b.startswith("arm") and c.z > el_z + 0.03 * s
    sleeve_long = lambda c, b: (b.startswith("arm") or b.startswith("forearm")) and c.z > hd_z + 0.07 * s
    ZC = lambda *zs: [((0, 0, z), (0, 0, 1)) for z in zs]
    cut_s = ZC(hipZ - 0.035 * s, shZ + 0.035 * s, el_z + 0.03 * s)
    cut_l = ZC(hipZ - 0.035 * s, shZ + 0.035 * s, hd_z + 0.07 * s)
    if "baju" in gear or "baju_belang" in gear:
        sh_ = shell(body, lambda c, b: torso(c, b) or sleeve_short(c, b), c1, 0.009 * s, name="baju", cuts=cut_s)
        if "baju_belang" in gear:   # kaos belang merah-putih khas Madura
            stripe = mat("#f2ede2", rough=0.8)
            sh_.data.materials.append(stripe)
            for p_ in sh_.data.polygons:
                if int((p_.center.z - hipZ) / (0.06 * s)) % 2:
                    p_.material_index = 1
    if "rompi" in gear:   # rompi terbuka di depan
        shell(body, lambda c, b: torso(c, b) and not (c.y > 0 and abs(c.x) < 0.04 * s), c1, 0.01 * s, name="rompi", cuts=cut_s + [((0.04 * s, 0, 0), (1, 0, 0)), ((-0.04 * s, 0, 0), (1, 0, 0))])
    if "zirah" in gear:
        shell(body, lambda c, b: core(c, b) and hipZ + 0.1 * s < c.z < shZ + 0.03 * s, c1 if hid == "gatotkaca" else gold, 0.016 * s, name="zirah", cuts=ZC(hipZ + 0.1 * s, shZ + 0.03 * s))
        shell(body, lambda c, b: b in TB and hipZ - 0.03 * s < c.z <= hipZ + 0.1 * s, c1, 0.012 * s, name="zirah_bawah", cuts=ZC(hipZ - 0.03 * s, hipZ + 0.1 * s))
        mirror("sphere", (sx + 0.012 * s, hy, shZ - 0.012 * s), (0.12 * s, 0.12 * s, 0.075 * s), "arm", gold, seg=16)
    if "gaun" in gear or "jubah" in gear:
        shell(body, lambda c, b: torso(c, b) or (sleeve_long(c, b) if "jubah" in gear else sleeve_short(c, b)), c1, 0.009 * s, name="gaun_atas", cuts=cut_l if "jubah" in gear else cut_s)
        lathe((0, hy * 0.3), [(0.14 * s * g, hipZ + 0.06 * s), (0.15 * s * g, hipZ - 0.02 * s), (0.19 * s * g, hipZ * 0.55), (0.25 * s * g, 0.05 * s)],
              "hips", c1, folds=8, amp=0.07, ry=0.82, name="rok_gaun")
        lathe((0, hy * 0.4), [(0.14 * s * g, hipZ + 0.075 * s), (0.142 * s * g, hipZ + 0.03 * s)], "spine", c2, seg=24, ry=0.75, name="sabuk")
    if "sarung_bahu" in gear or "selempang" in gear or "selendang" in gear:
        part("cyl", (0.02 * s, hy * 0.6, hipZ + 0.2 * s), (0.29 * s * g, 0.21 * s * g, 0.035 * s), "spine", c2, rot=(0, 35, 0), seg=24)
    if "sampin" in gear:
        lathe((0, 0), [(0.14 * s * g, hipZ + 0.045 * s), (0.155 * s * g, hipZ - 0.06 * s), (0.165 * s * g, hipZ - 0.17 * s)], "hips", c2, folds=6, amp=0.08, ry=0.8, name="sampin")
    if "cawat" in gear:
        lathe((0, 0), [(0.13 * s * g, hipZ + 0.03 * s), (0.145 * s * g, hipZ - 0.1 * s)], "hips", c1, folds=5, amp=0.06, ry=0.8, name="cawat")
    if "rok" in gear:  # rok rumbai
        lathe((0, 0), [(0.135 * s * g, hipZ + 0.03 * s), (0.2 * s * g, hipZ - 0.22 * s)], "hips", mat("#c8a85a", rough=0.9), folds=14, amp=0.16, ry=0.8, name="rok")
    if "kalung" in gear:
        lathe((0, hy + 0.01 * s), [(0.065 * s, shZ + 0.01 * s), (0.11 * s, shZ - 0.035 * s)], "spine", white, seg=24, ry=0.85, name="kalung")
    trim = mat("#e2b04a", rough=0.35, metal=0.7)   # pelisir benang emas; cahaya disisakan untuk pusaka, segel & permata
    # ---- garis energi pusaka (menyala di bawah bloom), mengikuti tepi pakaian
    L_IN = 0.017 * s
    if any(k in gear for k in ("baju", "baju_belang", "rompi", "gaun", "jubah")):
        band(body, hipZ + 0.02 * s, hipZ + 0.034 * s, trim, L_IN, pred=core, name="garis_sabuk")
        if "jubah" in gear:
            band(body, hd_z + 0.072 * s, hd_z + 0.086 * s, trim, L_IN, pred=lambda c, b: b.startswith("forearm") or b.startswith("arm"), name="garis_manset")
        elif "zirah" not in gear and "rompi" not in gear:
            band(body, el_z + 0.032 * s, el_z + 0.046 * s, trim, L_IN, pred=lambda c, b: b.startswith("arm"), name="garis_manset")
    if any(k in gear for k in ("baju", "baju_belang", "rompi", "gaun", "jubah", "zirah")):
        band(body, shZ + 0.018 * s, shZ + 0.03 * s, trim, 0.024 * s if "zirah" in gear else L_IN, pred=core, name="garis_kerah")
    if "zirah" in gear:
        band(body, hipZ + 0.1 * s, hipZ + 0.114 * s, trim, 0.022 * s, pred=core, name="garis_zirah")
    if "gaun" in gear or "jubah" in gear:
        lathe((0, hy * 0.3), [(0.25 * s * g + 0.004 * s, 0.075 * s), (0.25 * s * g + 0.006 * s, 0.05 * s)], "hips", trim,
              folds=8, amp=0.07, ry=0.82, full=True, solid=0.006, name="kelim_gaun")
    if "sampin" in gear:
        lathe((0, 0), [(0.165 * s * g + 0.004 * s, hipZ - 0.15 * s), (0.166 * s * g + 0.005 * s, hipZ - 0.17 * s)], "hips", trim,
              folds=6, amp=0.08, ry=0.8, full=True, solid=0.006, name="kelim_sampin")
    if "cawat" in gear or "rok" in gear:
        lathe((0, 0), [(0.137 * s * g, hipZ + 0.03 * s), (0.139 * s * g, hipZ + 0.012 * s)], "hips", trim, ry=0.8, solid=0.006, name="sabuk_energi")
    # segel kawung di dada (pusaka): di atas pakaian/kulit
    yb, _ = surface_y(body, 0.0, shZ - 0.07 * s)
    if yb is not None and "sayap" not in gear:
        off = 0.024 * s if "zirah" in gear else 0.016 * s
        kawung((0, yb + off, shZ - 0.07 * s), 0.055 * s, "spine", eg)
    elif yb is not None:
        kawung((0, yb + 0.026 * s, shZ - 0.07 * s), 0.075 * s, "spine", eg)
    if "janggut" in gear:
        part("cone", (0, fy - 0.08 * hr, fz - 0.75 * hr), (0.4 * hr, 0.25 * hr, 0.7 * hr), "head", mat("#d8d4cc", rough=0.8), rot=(180, 0, 0), seg=12)
    if "kumis" in gear:
        mirror("capsule", (0.17 * hr, fy - 0.02 * hr, fz - 0.3 * hr), (0.34 * hr, 0.08 * hr, 0.08 * hr), "head", hairm, rot=(0, 70, 0), sided=False, seg=8)
    # penutup kepala
    hc = (0, hy + 0.03 * s, top)
    if "peci" in gear:
        part("cyl", (0, hy + 0.02 * s, top - 0.02 * s), (0.2 * s, 0.21 * s, 0.07 * s), "head", dark, seg=16)
    if "tanjak" in gear or "udeng" in gear:
        part("cyl", (0, hy + 0.02 * s, top - 0.03 * s), (0.215 * s, 0.225 * s, 0.06 * s), "head", c2 if "tanjak" in gear else dark, seg=14)
        part("cone", (0.02 * s, hy + 0.04 * s, top + 0.02 * s), (0.12 * s, 0.07 * s, 0.11 * s), "head", c2 if "tanjak" in gear else dark, rot=(-20, 25, 0), seg=4)
        if "tanjak" in gear:
            for q, (dx, hgt, tilt) in enumerate(((0.045, 0.20, 22), (-0.01, 0.15, 6), (-0.06, 0.11, -12))):
                part("cone", (dx * s, hy + (0.075 - 0.012 * q) * s, top + 0.03 * s), (0.13 * s, 0.045 * s, hgt * s), "head", c2, rot=(6, tilt, 0), seg=8)
    if "ikat" in gear:
        part("cyl", (0, hy + 0.02 * s, top - 0.05 * s), (0.215 * s, 0.225 * s, 0.03 * s), "head", c1, seg=14)
        part("cone", (0, hy - 0.1 * s, top - 0.06 * s), (0.05 * s, 0.02 * s, 0.12 * s), "head", c1, rot=(120, 0, 0), seg=4)
    if "kerudung" in gear:
        blob([("head", (0, hy + 0.012 * s, hZ + 0.04 * s), (0.25 * s, 0.245 * s, 0.25 * s), (0, 0, 0)), ("head", (0, hy - 0.025 * s, hZ - 0.05 * s), (0.235 * s, 0.19 * s, 0.24 * s), (0, 0, 0)), ("spine", (0, hy + 0.0 * s, shZ + 0.02 * s), (0.27 * s, 0.24 * s, 0.13 * s), (0, 0, 0))], c1, tris=500, name="kerudung")
    if "tingkuluak" in gear:  # tanduk kain Minang
        part("cyl", (0, hy + 0.02 * s, top - 0.03 * s), (0.22 * s, 0.22 * s, 0.06 * s), "head", c1, seg=14)
        mirror("cone", (0.14 * s, hy + 0.02 * s, top + 0.02 * s), (0.08 * s, 0.07 * s, 0.22 * s), "head", c1, rot=(0, 65, 0), sided=False, seg=8)
        part("cyl", (0, hy + 0.02 * s, top), (0.18 * s, 0.18 * s, 0.015 * s), "head", c2, seg=14)
    if "caping" in gear:
        part("cone", (0, hy + 0.02 * s, top + 0.0 * s), (0.5 * s, 0.5 * s, 0.12 * s), "head", mat("#d8c088", rough=0.9), seg=18)
    if "konde" in gear:
        part("sphere", (0, hy - 0.08 * s, hZ + 0.04 * s), (0.11 * s, 0.1 * s, 0.1 * s), "head", hairm, seg=12)
        part("cyl", (0.04 * s, hy - 0.08 * s, hZ + 0.07 * s), (0.015 * s, 0.015 * s, 0.14 * s), "head", gold, rot=(0, 60, 0), seg=6)
    if "sorban" in gear:
        blob([("head", (0, hy + 0.02 * s, top - 0.02 * s), (0.25 * s, 0.25 * s, 0.13 * s), (0, 0, 0)), ("head", (0, hy + 0.02 * s, top + 0.03 * s), (0.18 * s, 0.18 * s, 0.1 * s), (0, 0, 0))], c1, tris=400, name="sorban")
    if "helm" in gear:
        part("sphere", (0, hy + 0.02 * s, hZ + 0.068 * s), (0.236 * s, 0.25 * s, 0.18 * s), "head", gold, seg=20)
        part("cone", (0, hy + 0.02 * s, top + 0.06 * s), (0.06 * s, 0.06 * s, 0.12 * s), "head", gold, seg=8)
        part("cone", (0, hy - 0.02 * s, top + 0.08 * s), (0.05 * s, 0.02 * s, 0.16 * s), "head", c1, rot=(-30, 0, 0), seg=4)
    if "mahkota" in gear or "gelung" in gear:
        part("cyl", (0, hy + 0.02 * s, top - 0.03 * s), (0.22 * s, 0.22 * s, 0.07 * s), "head", gold, seg=16)
        n = 7 if "mahkota" in gear else 5
        for i in range(n):
            a = PI * 0.15 + PI * 0.7 * i / max(1, n - 1)
            part("cone", (math.cos(a) * 0.09 * s, hy + 0.02 * s + math.sin(a) * 0.1 * s, top + 0.025 * s), (0.065 * s, 0.028 * s, (0.06 + 0.055 * math.sin(a)) * s), "head", gold, seg=6)
        if "gelung" in gear:  # gelung supit urang (sanggul wayang)
            part("sphere", (0, hy - 0.06 * s, top + 0.03 * s), (0.14 * s, 0.12 * s, 0.14 * s), "head", hairm, seg=12)
    if "bulu" in gear or "bulu_tinggi" in gear:
        n = 9 if "bulu_tinggi" in gear else 5
        part("cyl", (0, hy + 0.02 * s, top - 0.05 * s), (0.215 * s, 0.225 * s, 0.04 * s), "head", c2, seg=14)
        for i in range(n):
            a = PI * 0.1 + PI * 0.8 * i / (n - 1)
            part("cone", (math.cos(a) * 0.09 * s, hy - 0.04 * s, top + 0.05 * s + math.sin(a) * 0.03 * s), (0.035 * s, 0.012 * s, 0.28 * s if n == 9 else 0.22 * s),
                 "head", c2 if i % 2 else mat("#1a1614"), rot=(0, (90 - math.degrees(a)) * 0.6, 0), seg=4)
    if any(k in gear for k in ("peci", "tanjak", "udeng", "ikat", "mahkota", "gelung", "tingkuluak", "bulu", "bulu_tinggi")):
        part("cyl", (0, hy + 0.02 * s, top - 0.06 * s), (0.226 * s, 0.236 * s, 0.01 * s), "head", trim, seg=24)
    if "helm" in gear:
        part("cyl", (0, hy + 0.02 * s, hZ + 0.066 * s), (0.246 * s, 0.26 * s, 0.016 * s), "head", trim, seg=24)
    if "sorban" in gear or "caping" in gear:
        part("sphere", (0, hy + 0.13 * s, top - 0.02 * s), (0.04 * s, 0.02 * s, 0.04 * s), "head", eg, seg=10)   # permata
    if "sayap" in gear:  # kotang antakusuma Gatotkaca: lapis logam, energi hanya di aksen
        bronze = mat("#87643a", rough=0.53, metal=0.5)
        wing = mat("#25415d", rough=0.55, metal=0.25)
        # Dada berlapis, punggung navy, pinggiran emas dan ukiran berbentuk kawung.
        for q in range(3):
            z = shZ - (0.105 + 0.046*q) * s
            y, _ = surface_y(body, 0, z)
            if y is not None:
                part("box", (0,y+0.019*s,z), ((0.20-0.035*q)*s,0.045*s,0.045*s), "spine", bronze)
                part("box", (0,y+0.042*s,z+0.008*s), ((0.17-0.03*q)*s,0.018*s,0.025*s), "spine", gold)
        # Pelindung bahu, bracer dan greave mengikuti tulang yang sudah ada.
        for sd, suffix in ((1,".R"),(-1,".L")):
            for q in range(3):
                part("sphere", (sd*(sx+0.014*s+0.018*q*s),hy,shZ-(0.02+0.024*q)*s),
                     ((0.12-0.012*q)*s,0.13*s,0.055*s), "arm"+suffix, gold if q==0 else bronze, seg=8)
            hx, yy, hz=P["hand"]
            part("cyl", (sd*(hx-0.005*s),yy-0.008*s,hz+0.075*s), (0.092*s,0.09*s,0.10*s), "forearm"+suffix, bronze, seg=8)
            for q in (0,1):
                part("cyl", (sd*(hx-0.005*s),yy-0.008*s,hz+(0.033+0.084*q)*s), (0.10*s,0.098*s,0.02*s), "forearm"+suffix, gold, seg=8)
            kx,ky,kz=P["knee"]
            part("sphere", (sd*kx,ky+0.043*s,kz-0.045*s), (0.11*s,0.045*s,0.17*s), "shin"+suffix, bronze, seg=8)
            part("sphere", (sd*kx,ky+0.066*s,kz), (0.095*s,0.030*s,0.070*s), "shin"+suffix, gold, seg=8)
            # Empat bilah sayap saling tumpang tindih dari akar yang sama.
            for k in range(4):
                angle=48+21*k
                length=(0.46-0.024*k)*s
                dx=math.sin(math.radians(angle))*length*0.5
                dz=math.cos(math.radians(angle))*length*0.5
                x=sd*(0.13*s+dx)
                z=shZ+0.012*s+dz-0.016*k*s
                yy=hy-0.15*s+0.006*k*s
                part("cone",(x,yy,z),(0.14*s,0.045*s,length),"spine",gold,rot=(0,sd*angle,0),seg=6)
                part("cone",(x,yy+0.018*s,z),(0.104*s,0.04*s,length*0.86),"spine",wing,rot=(0,sd*angle,0),seg=6)
                part("cone",(x,yy+0.035*s,z),(0.023*s,0.02*s,length*0.66),"spine",eg,rot=(0,sd*angle,0),seg=6)
        # Permata kecil pada mahkota—tidak bergantung pada bloom untuk terbaca.
        part("sphere",(0,hy+0.136*s,top-0.021*s),(0.047*s,0.025*s,0.053*s),"head",eg,seg=8)
    if "selendang" in gear and fem:
        mirror("capsule", (sx + 0.06 * s, hy - 0.02 * s, hipZ + 0.1 * s), (0.04 * s, 0.015 * s, 0.4 * s), "spine", c2, rot=(0, -15, 0), sided=False, seg=6)
    if hid == "srikandi":
        # Busana pemanah: sulur logam, manset berlapis, medali dan kelim songket.
        # Semua melekat pada rig yang sudah ada, tanpa tulang baru.
        rose = mat("#66243f", rough=0.75)
        brass = mat("#b38b42", rough=0.38, metal=0.65)
        lathe((0, hy * 0.3), [(0.223*s*g, 0.13*s), (0.242*s*g, 0.085*s)], "hips", rose,
              folds=8, amp=0.07, seg=24, ry=0.82, full=True, solid=0.008, name="songket_srikandi")
        lathe((0, hy * 0.3), [(0.237*s*g, 0.092*s), (0.245*s*g, 0.08*s)], "hips", brass,
              folds=8, amp=0.07, seg=24, ry=0.82, full=True, solid=0.006, name="kelim_emas_srikandi")
        for side in (-1,1):
            f = "forearm.R" if side > 0 else "forearm.L"
            ex, ey, ez = P["elbow"]
            hx_, hy_, hz_ = P["hand"]
            x, y, z = side*(ex*0.55+hx_*0.45), ey*0.55+hy_*0.45, ez*0.55+hz_*0.45
            part("cyl", (x,y,z), (0.092*s,0.082*s,0.105*s), f, rose, seg=10)
            for zz in (-0.045,0.045):
                part("cyl",(x,y,z+zz*s),(0.098*s,0.088*s,0.016*s),f,brass,seg=10)
        part("sphere",(0,hy+0.123*s,hipZ+0.055*s),(0.075*s,0.026*s,0.068*s),"spine",gold,seg=12)
        part("sphere",(0,hy+0.142*s,hipZ+0.055*s),(0.032*s,0.019*s,0.034*s),"spine",mat("#7c2449",rough=0.35),seg=8)
    # senjata
    hx, hyy, hz = P["hand"]
    for w in wpn:
        if w in ("keris", "rencong", "badik", "golok", "parang", "mandau", "celurit"):
            L = {"keris": 0.32, "rencong": 0.24, "badik": 0.22, "golok": 0.34, "parang": 0.4, "mandau": 0.38, "celurit": 0.26}[w] * s
            part("cyl", (hx, hyy + 0.02 * s, hz), (0.03 * s, 0.03 * s, 0.1 * s), "forearm.R", wood, rot=(-70, 0, 0), seg=8)
            ang = Vector((0, math.cos(math.radians(20)), math.sin(math.radians(20))))
            base = Vector((hx, hyy + 0.06 * s, hz + 0.02 * s))
            if w == "celurit":  # bilah melengkung
                for k in range(6):
                    t = k / 5
                    c = base + Vector((0, 0.04 * s + 0.16 * s * math.sin(t * PI * 0.6), 0.02 * s + 0.2 * s * t))
                    part("box", tuple(c), (0.015 * s, 0.05 * s, 0.06 * s), "forearm.R", steel, rot=(-60 + 110 * t, 0, 0))
                    part("box", tuple(c), (0.021 * s, 0.052 * s, 0.012 * s), "forearm.R", eg, rot=(-60 + 110 * t, 0, 0))   # pamor menyala
            elif w == "keris":  # bilah berluk
                part("box", tuple(base + Vector((0, 0.005 * s, 0.0))), (0.08 * s, 0.02 * s, 0.04 * s), "forearm.R", gold, rot=(20, 0, 0))
                for k in range(5):
                    c = base + ang * (0.04 * s + k * L / 5)
                    part("box", (c.x + (0.012 * s if k % 2 else -0.012 * s), c.y, c.z), (0.025 * s, L / 5 + 0.01 * s, 0.012 * s), "forearm.R", steel, rot=(20, 0, 15 if k % 2 else -15))
                    part("box", (c.x + (0.012 * s if k % 2 else -0.012 * s), c.y, c.z), (0.009 * s, L / 5 + 0.012 * s, 0.017 * s), "forearm.R", eg, rot=(20, 0, 15 if k % 2 else -15))   # pamor keris
            else:
                wide = {"golok": 0.06, "parang": 0.07, "mandau": 0.06, "rencong": 0.035, "badik": 0.04}[w] * s
                c = base + ang * (L / 2 - 0.015 * s)
                part("box", tuple(c), (0.015 * s, L, wide), "forearm.R", steel, rot=(20, 0, 0))
                up = Vector((0, -math.sin(math.radians(20)), math.cos(math.radians(20))))
                part("box", tuple(c + up * (wide * 0.5)), (0.02 * s, L * 0.94, 0.012 * s), "forearm.R", eg, rot=(20, 0, 0))   # mata bilah menyala
                if w == "mandau":
                    for k in range(4):
                        cc = base + ang * (0.08 * s + k * 0.07 * s)
                        part("sphere", (cc.x - 0.012 * s, cc.y, cc.z + wide * 0.4), (0.02 * s, 0.02 * s, 0.02 * s), "forearm.R", mat("#c8302a"), seg=6)
        if w == "tombak":
            part("cyl", (hx, hyy + 0.02 * s, hz + 0.3 * s), (0.025 * s, 0.025 * s, 1.2 * s), "forearm.R", wood, seg=8)
            part("cone", (hx, hyy + 0.02 * s, hz + 0.98 * s), (0.05 * s, 0.03 * s, 0.18 * s), "forearm.R", eg, seg=6)
            part("cyl", (hx, hyy + 0.02 * s, hz + 0.88 * s), (0.04 * s, 0.04 * s, 0.03 * s), "forearm.R", c2, seg=8)
            part("cyl", (hx, hyy + 0.02 * s, hz + 0.85 * s), (0.036 * s, 0.036 * s, 0.012 * s), "forearm.R", eg, seg=8)
        if w == "tongkat":
            part("cyl", (hx, hyy + 0.02 * s, hz + 0.25 * s), (0.03 * s, 0.03 * s, 1.0 * s), "forearm.R", wood, seg=8)
            part("sphere", (hx, hyy + 0.02 * s, hz + 0.78 * s), (0.09 * s, 0.09 * s, 0.09 * s), "forearm.R", mat(en, glow=3.0), seg=12)
            for k in range(3):   # cincin orbit di sekitar inti tongkat
                part("cyl", (hx, hyy + 0.02 * s, hz + 0.78 * s), (0.15 * s, 0.15 * s, 0.006 * s), "forearm.R", eg, rot=(60 * k, 30 * k, 0), seg=20)
        if w == "busur":
            lx = -hx
            pts = [(lx, hyy + 0.06 * s + 0.08 * s * (1 - t * t) - 0.03 * s * t ** 4, hz + 0.05 * s + 0.4 * s * t) for t in [(k - 4) / 4 for k in range(9)]]
            tube(pts, (0.017 if hid == "srikandi" else 0.014) * s, "forearm.L", wood, taper=(0.6, 0.6), name="busur")
            if hid == "srikandi":
                # Tanduk komposit dan pengikat logam memperjelas siluet busur pusaka.
                for side in (-1,1):
                    t0=side*0.55; t1=side*0.88
                    def bowpt(t):
                        return (lx,hyy+0.06*s+0.08*s*(1-t*t)-0.03*s*t**4,hz+0.05*s+0.4*s*t)
                    tube([bowpt(t0),bowpt((t0+t1)*0.5),bowpt(t1)],0.019*s,"forearm.L",gold,res=3,taper=(1,0.7),name="ikat_busur")
            for t in (-0.12, 0.12):
                part("cyl", (lx, hyy + 0.135 * s, hz + 0.05 * s + 0.4 * s * t), (0.034 * s, 0.034 * s, 0.03 * s), "forearm.L", eg, seg=10)
            part("cyl", (lx, hyy + 0.06 * s, hz + 0.05 * s), (0.008 * s, 0.008 * s, 0.8 * s), "forearm.L", eg, seg=6)   # tali cahaya
            for t in (-1.0, 1.0):
                part("sphere", (lx, hyy + 0.03 * s, hz + 0.05 * s + 0.4 * s * t), (0.03 * s, 0.03 * s, 0.03 * s), "forearm.L", eg, seg=8)
            part("cyl", (0.06 * s, hy - 0.12 * s, shZ - 0.1 * s), (0.08 * s, 0.08 * s, 0.32 * s), "spine", wood, rot=(25, 20, 0), seg=10)
        if w == "sumpit":
            part("cyl", (hx * 0.5, hyy + 0.25 * s, hz + 0.12 * s), (0.03 * s, 0.03 * s, 0.9 * s), "forearm.R", wood, rot=(-80, 0, 0), seg=8)
            for k in range(3):
                part("cyl", (hx * 0.5, hyy + 0.05 * s + 0.2 * s * k, hz + 0.085 * s + 0.035 * s * k), (0.036 * s, 0.036 * s, 0.012 * s), "forearm.R", eg, rot=(-80, 0, 0), seg=8)
        if w == "ketapel":
            part("cyl", (hx, hyy + 0.03 * s, hz + 0.04 * s), (0.025 * s, 0.025 * s, 0.1 * s), "forearm.R", wood, seg=6)
            for sd in (1, -1):
                part("cyl", (hx + sd * 0.025 * s, hyy + 0.03 * s, hz + 0.12 * s), (0.02 * s, 0.02 * s, 0.08 * s), "forearm.R", wood, rot=(0, sd * 25, 0), seg=6)
                part("sphere", (hx + sd * 0.042 * s, hyy + 0.03 * s, hz + 0.16 * s), (0.026 * s, 0.026 * s, 0.026 * s), "forearm.R", eg, seg=8)
        if w == "kantong":
            part("sphere", (hx, hyy + 0.03 * s, hz - 0.06 * s), (0.12 * s, 0.11 * s, 0.13 * s), "forearm.R", mat("#a8804a", rough=0.9), seg=10)
            part("cyl", (hx, hyy + 0.03 * s, hz + 0.01 * s), (0.05 * s, 0.05 * s, 0.03 * s), "forearm.R", eg, seg=8)
            part("sphere", (hx, hyy + 0.085 * s, hz - 0.06 * s), (0.05 * s, 0.02 * s, 0.05 * s), "forearm.R", eg, seg=8)
        if w in ("perisai", "salawaku"):
            lx = -(hx + 0.02 * s)
            if w == "perisai":
                part("cyl", (lx, hyy + 0.04 * s, hz + 0.12 * s), (0.34 * s, 0.34 * s, 0.035 * s), "forearm.L", c1, rot=(0, -90, 0), seg=16)
                part("cyl", (lx - 0.02 * s, hyy + 0.04 * s, hz + 0.12 * s), (0.12 * s, 0.12 * s, 0.03 * s), "forearm.L", eg, rot=(0, -90, 0), seg=12)
                part("cyl", (lx + 0.002 * s, hyy + 0.04 * s, hz + 0.12 * s), (0.36 * s, 0.36 * s, 0.025 * s), "forearm.L", eg, rot=(0, -90, 0), seg=24)   # tepi perisai
            else:  # salawaku: perisai panjang ramping khas Maluku
                part("box", (lx, hyy + 0.04 * s, hz + 0.14 * s), (0.03 * s, 0.14 * s, 0.6 * s), "forearm.L", wood)
                for k in range(3):
                    part("sphere", (lx - 0.02 * s, hyy + 0.04 * s, hz - 0.04 * s + k * 0.18 * s), (0.02 * s, 0.05 * s, 0.05 * s), "forearm.L", eg, seg=6)
                part("box", (lx - 0.004 * s, hyy + 0.04 * s, hz + 0.14 * s), (0.024 * s, 0.155 * s, 0.615 * s), "forearm.L", eg)   # bingkai cahaya
    mesh = join("Hero_" + hid)
    if hid.startswith("pendekar") or hid == "milisi":   # prajurit tampil kecil & banyak sekaligus: setengah segitiga sudah cukup
        md_ = mesh.modifiers.new("Ringan", 'DECIMATE'); md_.ratio = 0.5
        bpy.context.view_layer.objects.active = mesh
        bpy.ops.object.modifier_apply(modifier=md_.name)
    R = humanoid_rig(mesh, P, extra=[("hair", (0, hy - 0.06 * s, hZ), (0, hy - 0.07 * s, shZ - 0.12 * s), "head")] if fem else ())
    ex = {"walk": {"hair": sway(8, n=7, frames=24, base=(-6, 0, 0))}} if fem else {}
    ex["win"] = {}
    if "busur" in wpn:      # pemanah mengangkat busur di tangan kiri
        ex["win"] = {"arm.L": [(0, (0, 0, 0), None), (6, (-25, 0, -10), None), (11, (162, -20, 0), None), (44, (152, -24, 0), None)],
                     "forearm.L": [(0, (15, 0, 0), None), (6, (70, 0, 0), None), (11, (4, 0, 0), None), (44, (8, 0, 0), None)],
                     "arm.R": [(0, (0, 0, 0), None), (12, (-18, -38, 0), None), (44, (-14, -34, 0), None)],
                     "forearm.R": [(0, (15, 0, 0), None), (12, (60, 0, 50), None), (44, (58, 0, 50), None)]}
    elif "tombak" in wpn or "tongkat" in wpn:   # senjata panjang: hentakkan ke tanah lalu acungkan miring
        ex["win"] = {"arm.R": [(0, (0, 0, 0), None), (6, (40, 0, 0), None), (11, (105, 0, -10), None), (16, (62, 0, 8), None), (44, (60, 0, 8), None)],
                     "forearm.R": [(0, (15, 0, 0), None), (6, (60, 0, 0), None), (11, (10, 0, 0), None), (16, (-34, 0, 0), None), (44, (-32, 0, 0), None)],
                     "arm.L": [(0, (0, 0, 0), None), (6, (-20, 0, 0), None), (12, (160, -18, 0), None), (44, (152, -22, 0), None)],
                     "forearm.L": [(0, (15, 0, 0), None), (12, (25, 0, 0), None), (44, (20, 0, 0), None)]}
    humanoid_anims(R, P, attack=d["atk"], extra=ex)
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 70), ("attack", 6 if d["atk"] == "melee" else 10, 30), ("skill", 8, 0)], target=(0, 0, 0.55), dist=2.5)


# ---------------------------------------------------------------- Barong (makhluk suci Bali, berkaki empat)
def build_barong():
    red, gold, fur = mat("#c8322a", rough=0.6), mat("#e8b83a", rough=0.3, metal=0.7), mat("#f2e6c8", rough=0.9)
    white, eye, mouth, fang, stripe = mat("#f6f2ea", rough=0.4), mat("#1a1210", rough=0.3), mat("#3a0a0a"), mat("#fff6e0", rough=0.3), mat("#2a2a2a", rough=0.8)
    fur["kind"] = "fur"
    bd = blob([
        ("spine", (0, -0.05, 0.6), (0.48, 0.95, 0.42), (0, 0, 0)),
        ("spine", (0, 0.3, 0.64), (0.44, 0.34, 0.42), (0, 0, 0)),
    ], fur, tris=1600, name="body")
    globals()["fur"](bd, "spine", fur, n=620, length=0.17, width=0.026, droop=0.8)      # bulu praksok panjang
    # surai lebat di belakang topeng
    ruff = blob([("head", (0, 0.52, 0.80), (0.42, 0.24, 0.44), (0, 0, 0))], mat("#1c1512", rough=0.9), tris=500, name="surai")
    globals()["fur"](ruff, "head", fur, n=300, length=0.20, width=0.026, droop=0.35, seed=8)
    for i in range(16):  # rumbai bulu emas & putih menjuntai
        y = -0.45 + 0.06 * i
        for sd in (1, -1):
            part("cone", (sd * 0.24, y, 0.48), (0.07, 0.05, 0.3), "spine", gold if i % 2 else fur, rot=(180, sd * -15, 0), seg=5)
    for i in range(6):
        part("box", (0, -0.35 + i * 0.12, 0.84), (0.2, 0.06, 0.04), "spine", gold)
        part("sphere", (0, -0.35 + i * 0.12, 0.87), (0.05, 0.05, 0.05), "spine", mat("#ff5a3a", glow=2.2), seg=6)
    # kepala topeng
    blob([("head", (0, 0.6, 0.78), (0.34, 0.3, 0.32), (0, 0, 0)), ("head", (0, 0.74, 0.72), (0.24, 0.16, 0.16), (0, 0, 0))], red, tris=800, name="head")
    mirror("sphere", (0.08, 0.74, 0.84), (0.1, 0.08, 0.1), "head", white, sided=False, seg=12)
    mirror("sphere", (0.082, 0.772, 0.84), (0.055, 0.03, 0.055), "head", eye, sided=False, seg=10)
    blob([("jaw", (0, 0.72, 0.6), (0.22, 0.18, 0.06), (0, 0, 0))], red, tris=200, name="jaw")
    part("sphere", (0, 0.79, 0.65), (0.15, 0.05, 0.05), "jaw", mouth, seg=8)
    mirror("cone", (0.06, 0.8, 0.66), (0.025, 0.025, 0.08), "head", fang, rot=(180, 0, 0), sided=False, seg=5)
    part("cone", (0, 0.66, 0.55), (0.16, 0.12, 0.35), "jaw", fur, rot=(180, 0, 0), seg=8)   # janggut
    # ukiran emas topeng: alis bergelung, pelipis, hidung, bibir, dan sumping telinga
    for sd in (1, -1):
        tube([(sd * 0.03, 0.80, 0.905), (sd * 0.08, 0.80, 0.925), (sd * 0.13, 0.75, 0.90), (sd * 0.155, 0.70, 0.86)], 0.016, "head", gold, res=4, taper=(0.7, 1.2), name="alis")
        tube([(sd * 0.16, 0.70, 0.80), (sd * 0.17, 0.70, 0.74), (sd * 0.13, 0.77, 0.70), (sd * 0.09, 0.80, 0.73)], 0.013, "head", gold, res=4, taper=(1.2, 0.6), name="pipi")
        for q in range(3):
            part("cone", (sd * (0.20 + 0.035 * q), 0.60 - 0.02 * q, 0.80 + 0.055 * q), (0.09, 0.03, 0.17), "head", gold, rot=(0, sd * (75 - 22 * q), 0), seg=6)
        part("sphere", (sd * 0.035, 0.825, 0.765), (0.05, 0.05, 0.045), "head", red, seg=10)      # cuping hidung
        tube([(sd * 0.0, 0.825, 0.685), (sd * 0.06, 0.815, 0.69), (sd * 0.11, 0.77, 0.67)], 0.012, "head", gold, res=4, name="bibir")
    part("sphere", (0, 0.80, 0.965), (0.05, 0.03, 0.055), "head", mat("#ff5a3a", glow=2.2), seg=10)
    for q in range(3):     # mahkota berundak: tiga lapis daun emas
        for k in range(9 - 2 * q):
            a = PI * (0.5 + (k - (8 - 2 * q) / 2) * 0.115)
            r_ = 0.19 + 0.05 * q
            part("cone", (math.cos(a) * r_, 0.62 - 0.05 * q, 0.86 + math.sin(a) * r_), (0.075, 0.025, 0.12 + 0.02 * q), "head", gold, rot=(0, 90 - math.degrees(a), 0), seg=6)
    for i in range(7):
        a = PI * 0.1 + PI * 0.8 * i / 6
        part("cone", (math.cos(a) * 0.17, 0.56, 1.0 + math.sin(a) * 0.12), (0.06, 0.02, 0.16), "head", gold, rot=(0, 90 - math.degrees(a), 0), seg=5)
    # empat kaki penari bercelana belang
    for leg, y in (("leg_f", 0.25), ("leg_b", -0.35)):
        for sd, sfx in ((1, ".R"), (-1, ".L")):
            blob(seg(leg + sfx, (sd * 0.12, y, 0.48), (sd * 0.12, y + 0.01, 0.06), 0.055, 0.045), white, tris=220, name="leg")
            for k in range(3):
                part("cyl", (sd * 0.12, y + 0.005, 0.15 + 0.1 * k), (0.1, 0.1, 0.03), leg + sfx, stripe, seg=10)
            part("sphere", (sd * 0.12, y + 0.04, 0.025), (0.08, 0.16, 0.05), leg + sfx, mat("#b07a52"), seg=8)
    part("capsule", (0, -0.6, 0.78), (0.06, 0.06, 0.4), "tail", gold, rot=(30, 0, 0), seg=8)
    mesh = join("Hero_barong")
    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("spine", (0, -0.4, 0.6), (0, 0.4, 0.66), "root"),
        ("head", (0, 0.4, 0.66), (0, 0.85, 0.8), "spine"),
        ("jaw", (0, 0.58, 0.68), (0, 0.8, 0.6), "head"),
        ("tail", (0, -0.5, 0.7), (0, -0.7, 0.95), "spine"),
        ("leg_f.R", (0.12, 0.25, 0.5), (0.12, 0.25, 0.03), "spine"),
        ("leg_b.R", (0.12, -0.35, 0.5), (0.12, -0.35, 0.03), "spine"),
    ], mesh)
    anim(R, "walk", 24, {
        "leg_f.R": sway(26, frames=24), "leg_b.L": sway(26, frames=24), "leg_f.L": sway(26, frames=24, phase=PI), "leg_b.R": sway(26, frames=24, phase=PI),
        "spine": sway(5, n=9, frames=24, axis=2), "head": sway(10, n=9, frames=24, axis=2, phase=1),
        "jaw": [(0, (0, 0, 0), None), (6, (-18, 0, 0), None), (12, (0, 0, 0), None), (18, (-18, 0, 0), None), (24, (0, 0, 0), None)],
        "tail": sway(20, n=9, frames=24, axis=2), "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, 0.03)), (12, (0, 0, 0), (0, 0, 0)), (18, (0, 0, 0), (0, 0, 0.03)), (24, (0, 0, 0), (0, 0, 0))],
    })
    anim(R, "attack", 16, {
        "head": [(0, (0, 0, 0), None), (6, (18, 0, 0), None), (9, (-22, 0, 0), None), (16, (0, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (6, (-35, 0, 0), None), (9, (0, 0, 0), None), (16, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (9, (0, 0, 0), (0, 0.14, 0)), (16, (0, 0, 0), (0, 0, 0))],
    }, loop=False)
    anim(R, "skill", 22, {  # tarian suci: bangkit & menggoyang kepala
        "spine": [(0, (0, 0, 0), None), (8, (25, 0, 0), None), (16, (25, 0, 0), None), (22, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (6, (0, 0, 30), None), (11, (0, 0, -30), None), (16, (0, 0, 30), None), (22, (0, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (8, (-30, 0, 0), None), (14, (0, 0, 0), None), (22, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 24, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, -10, 0), (0, 0, 0.04)), (18, (0, 85, 0), (0, 0, 0.05)), (24, (0, 90, 0), (0, 0, 0.04))],
    }, loop=False)
    anim(R, "win", 44, {   # Barong menari: bangkit, menggoyang kepala, rahang berkeletak
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, 0, -0.05)), (14, (12, 0, 0), (0, 0, 0.09)), (32, (12, 0, 0), (0, 0, 0.07)), (44, (8, 0, 0), (0, 0, 0.04))],
        "head": [(0, (0, 0, 0), None), (14, (10, 0, 26), None), (20, (10, 0, -26), None), (26, (10, 0, 26), None), (32, (10, 0, -18), None), (44, (8, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (14, (-30, 0, 0), None), (18, (0, 0, 0), None), (22, (-30, 0, 0), None), (26, (0, 0, 0), None), (30, (-30, 0, 0), None), (44, (-12, 0, 0), None)],
        "tail": sway(24, n=9, frames=44, axis=2),
    }, loop=False)
    anim(R, "idle", 40, {"head": sway(12, n=9, frames=40, axis=2), "jaw": sway(10, n=9, frames=40, base=(-8, 0, 0)), "tail": sway(15, n=9, frames=40, axis=2)})
    return dict(mesh=mesh, rig=R, shots=[("idle", 10, 30), ("walk", 6, 75), ("attack", 6, 35), ("skill", 11, 10)], target=(0, 0.1, 0.6), dist=2.9)


def build(hid):
    return build_barong() if hid == "barong" else build_hero(hid)
