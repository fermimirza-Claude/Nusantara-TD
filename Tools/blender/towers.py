"""Menara HD: tower_<jenis>_<tingkat>, tingkat = 1,2,3 (dasar), a1,a2 (cabang A), b1,b2 (cabang B).
Objek FBX: "base" (badan) + "head" (berputar ke target, titik putar di platform) + "muzzle" (titik tembak).
Tapak ~0.86 m (1 petak), menghadap +Y."""
from ntd_lib import *
from tower_kit import *


def M():
    d = _M()
    for k, kind in (("wood", "wood"), ("wood2", "wood"), ("bamboo", "wood"), ("bamboo2", "wood"), ("rope", "fiber"),
                    ("thatch", "fiber"), ("ijuk", "fiber"), ("stone", "stone"), ("stone2", "stone"), ("tile", "stone"),
                    ("gold", "metal"), ("bronze", "metal"), ("iron", "metal"), ("red", "fiber"), ("white", "fiber"), ("leaf", "none")):
        d[k]["det"] = kind
    return d


def _M():
    return dict(
        wood=mat("#7a5232", rough=0.75), wood2=mat("#55381f", rough=0.8), bamboo=mat("#c8b060", rough=0.6),
        bamboo2=mat("#9a8540", rough=0.65), thatch=mat("#c8a868", rough=0.95), ijuk=mat("#3a2e26", rough=0.95),
        stone=mat("#a39d92", rough=0.9), stone2=mat("#7f796f", rough=0.9), tile=mat("#a8432a", rough=0.7),
        gold=mat("#e8b83a", rough=0.3, metal=0.75), bronze=mat("#b0783a", rough=0.35, metal=0.8), iron=mat("#3a3a40", rough=0.4, metal=0.7),
        red=mat("#b0231c", rough=0.7), white=mat("#efe8da", rough=0.8), rope=mat("#b88a52", rough=0.85),
        poison=mat("#6aff3a", glow=2.2), fire=mat("#ff7a1a", glow=2.6), ember=mat("#ffd25a", glow=3.0),
        bolt=mat("#7ad8ff", glow=2.8), frost=mat("#cfefff", glow=1.4), purple=mat("#b04aff", glow=2.4), leaf=mat("#4a8a3a", rough=0.8),
    )


# warna energi pusaka per jenis/cabang menara (cocok dengan efek tembakan di game)
ENERGY = {("panah", ""): "#ffd26a", ("panah", "a"): "#7aff5a", ("panah", "b"): "#ffe08a",
          ("meriam", ""): "#ff9a3a", ("meriam", "a"): "#ffb04a", ("meriam", "b"): "#ff5a1a",
          ("dukun", ""): "#c07aff", ("dukun", "a"): "#7ad8ff", ("dukun", "b"): "#bff4ff",
          ("pendekar", ""): "#5ae0ff", ("pendekar", "a"): "#5ae0ff", ("pendekar", "b"): "#ff6a4a",
          ("gamelan", ""): "#ffd98a", ("gamelan", "a"): "#ffcf5a", ("gamelan", "b"): "#ff9a3a",
          ("bambu", ""): "#c8f07a", ("bambu", "a"): "#d8ff6a", ("bambu", "b"): "#9aff8a"}
CUR = {"kind": "panah", "br": "", "tier": 1}


def energy_mat():
    """Material garis energi menara: makin tinggi tingkat, makin terang."""
    t = CUR["tier"]
    return mat(ENERGY.get((CUR["kind"], CUR["br"]), "#ffd26a"), glow=round(1.3 + 0.45 * t, 2))


def annulus(z, r_in, r_out, m, seg=32, bone="x"):
    """Cincin datar dua sisi (diameter luar r_out*2)."""
    bm = bmesh.new()
    for side in (0, 1):   # dua lapis verteks terpisah (atas & bawah) agar terlihat dari kedua sisi
        vi, vo = [], []
        for k in range(seg):
            a = 2 * PI * k / seg
            vi.append(bm.verts.new((math.cos(a) * r_in, math.sin(a) * r_in, z)))
            vo.append(bm.verts.new((math.cos(a) * r_out, math.sin(a) * r_out, z)))
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((vi[k], vo[k], vo[j], vi[j]) if side == 0 else (vi[j], vo[j], vo[k], vi[k]))
    me = bpy.data.meshes.new("cincin")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("cincin", me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(m)
    ob.vertex_groups.new(name=bone).add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    L_parts().append(ob)
    return ob


def L_parts():
    import ntd_lib
    return ntd_lib._parts


def plinth(m, r=0.86, h=0.12, stone=True):
    part("cyl", (0, 0, h / 2), (r, r, h), "x", m["stone"] if stone else m["wood2"], rot=(0, 0, 22.5), seg=8)
    part("cyl", (0, 0, h + 0.015), (r * 0.9, r * 0.9, 0.03), "x", m["stone2"] if stone else m["wood"], rot=(0, 0, 22.5), seg=8)
    # ---- pusaka energi: garis menyala keliling tapak, segel kawung di empat sisi, pelita & cincin melayang
    eg = energy_mat()
    t = CUR["tier"]
    part("cyl", (0, 0, h * 0.72), (r * 1.012, r * 1.012, 0.022), "x", eg, rot=(0, 0, 22.5), seg=8)
    if t >= 2:
        ap = r / 2 * math.cos(math.radians(22.5))
        for k in range(4):
            n0 = len(L_parts())
            kawung((0, ap + 0.006, h * 0.36), 0.075, "x", eg, depth=0.008)
            R = Matrix.Rotation(math.radians(90 * k), 4, 'Z')
            for ob in L_parts()[n0:]:
                ob.data.transform(R)
    if t >= 3:
        for k in range(4):
            a = math.radians(45 + 90 * k)
            part("cyl", (math.cos(a) * r * 0.43, math.sin(a) * r * 0.43, h + 0.06), (0.05, 0.05, 0.06), "x", m["stone2"] if stone else m["wood2"], seg=6)
            part("sphere", (math.cos(a) * r * 0.43, math.sin(a) * r * 0.43, h + 0.12), (0.055, 0.055, 0.06), "x", eg, seg=8)
    if t >= 4:   # cincin segel melayang mengitari menara (cabang)
        annulus(0.42, 0.47, 0.5, eg)
        annulus(0.56, 0.5, 0.515, eg)


def posts(mt, r, z0, z1, n=4, w=0.06, ang=45):
    for i in range(n):
        a = math.radians(ang + 360 * i / n)
        part("cyl", (math.cos(a) * r, math.sin(a) * r, (z0 + z1) / 2), (w, w, z1 - z0), "x", mt, seg=8)


def deck(mt, z, size, rail=None, th=0.05):
    part("box", (0, 0, z), (size, size, th), "x", mt)
    if rail:
        for sx, sy, w, d in ((0, size / 2, size, 0.03), (0, -size / 2, size, 0.03), (size / 2, 0, 0.03, size), (-size / 2, 0, 0.03, size)):
            part("box", (sx, sy, z + 0.09), (w, d, 0.025), "x", rail)
        for i in range(4):
            a = math.radians(45 + 90 * i)
            part("cyl", (math.cos(a) * size * 0.69, math.sin(a) * size * 0.69, z + 0.05), (0.03, 0.03, 0.1), "x", rail, seg=6)


def roof(mt, z, size, h, tiers=1, top=None):
    for t in range(tiers):
        k = 1 - 0.32 * t
        part("cone", (0, 0, z + t * h * 0.55), (size * k * 1.42, size * k * 1.42, h * k), "x", mt, rot=(0, 0, 45), seg=4)
    if top:  # mustaka di ujung kerucut teratas
        k = 1 - 0.32 * (tiers - 1)
        part("sphere", (0, 0, z + (tiers - 1) * h * 0.55 + h * k * 0.5 + 0.02), (0.07, 0.07, 0.09), "x", top, seg=8)


# ---------------------------------------------------------------- PANAH (menara pengintai beratap gonjong)
def panah(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    t3 = min(tier, 3)
    eg = energy_mat()
    ulin = dm("#3a2a20", "wood", rough=0.8)          # kayu ulin hitam (Dayak)
    ijuk = m["ijuk"]
    if br == "a":
        post_m, wood2 = ulin, dm("#2a1e18", "wood", rough=0.85)
    elif br == "b":
        post_m, wood2 = m["white"], m["stone2"]
    else:
        post_m, wood2 = (m["bamboo"] if tier == 1 else m["wood"]), m["wood2"]
    # tapak persegi: kayu (tingkat 1-2), batu (3, Garuda), batu sungai + ulin (Sumpit)
    if br == "a":
        base_square(m, 0.86, 0.12, ulin, m["stone2"], eg, tier)
    elif tier >= 3:
        base_square(m, 0.86, 0.12, m["stone"], m["stone2"], eg, tier)
    else:
        base_square(m, 0.86, 0.1, m["wood"], m["wood2"], eg, tier)
    z0 = 0.15
    H = 0.82 + 0.12 * t3 + (0.28 if br == "b" else 0.0)
    half = 0.26
    if br == "b" or (tier >= 3 and br != "a"):
        # badan bawah batu persegi meruncing dengan celah intai & lapisan batu
        sh = H * (0.62 if br == "b" else 0.45)
        part("box", (0, 0, z0 + sh / 2), (0.62, 0.62, sh), "x", m["white"] if br == "b" else m["stone"])
        for k in range(1, 5):
            part("box", (0, 0, z0 + sh * k / 5), (0.635, 0.635, 0.018), "x", m["stone2"] if br != "b" else m["gold"] if k == 4 else m["stone"])
        for sx, sy, rz in ((0, 0.316, 0), (0.316, 0, 90), (-0.316, 0, 90)):
            part("box", (sx, sy, z0 + sh * 0.62), (0.05, 0.02, 0.16), "x", ijuk, rot=(0, 0, rz))
        part("box", (0, -0.316, z0 + 0.12), (0.16, 0.03, 0.24), "x", m["wood2"])   # pintu
        lo = z0 + sh
    else:
        lo = z0
    # empat kaki tiang + penyangga silang dua tingkat
    for i in range(4):
        a = math.radians(45 + 90 * i)
        x, y = math.cos(a) * half * 1.414, math.sin(a) * half * 1.414
        part("cyl", (x, y, (lo + H) / 2), (0.075, 0.075, H - lo), "x", post_m, seg=8)
        part("box", (x, y, lo + 0.03), (0.11, 0.11, 0.06), "x", m["stone2"], rot=(0, 0, 45))
    if H - lo > 0.3:
        mid = (lo + H) / 2
        bm_ = m["rope"] if tier == 1 else wood2
        x_brace((0, 0), half, lo + 0.06, mid, 0.03, bm_)
        x_brace((0, 0), half, mid, H - 0.05, 0.03, bm_)
        for z in (mid,):
            for sx, sy, w, d in ((0, half, 2 * half, 0.035), (0, -half, 2 * half, 0.035), (half, 0, 0.035, 2 * half), (-half, 0, 0.035, 2 * half)):
                part("box", (sx, sy, z), (w, d, 0.035), "x", wood2)
    ladder(0.31, 0, lo, H, wood2, post_m, ang=90)
    # lantai papan + pagar
    plank_deck(H, 0.7, m["wood"] if br != "b" else m["stone"], wood2, rail=post_m if br != "b" else m["gold"])
    if tier == 1:
        # Lisplang merah tua dengan motif pucuk rebung, kontras terhadap ijuk dan bambu.
        for side in (-1, 1):
            part("box", (0, side*0.365, H-0.052), (0.62,0.025,0.075), "x", m["wood2"])
            gorga(0, side*0.382, H-0.052, 0.58, 0.043, [m["red"],m["gold"],ijuk], n=6)
    if tier >= 2:   # ukiran Minang (segitiga pucuk rebung) di lisplang lantai
        for f, (x, y) in enumerate(((0, 0.37), (0, -0.37))):
            gorga(x, y, H - 0.05, 0.6, 0.06, [m["red"], m["gold"], ijuk] if br != "a" else [m["red"], m["white"], ijuk], n=8)
    if br == "a":   # tameng talawang di kaki & tempayan racun
        for i, (x, y, ang) in enumerate(((0.27, 0.36, 0), (-0.27, 0.36, 0), (0.36, -0.2, 90), (-0.36, -0.2, 90))):
            talawang(x, y, 0.42 + 0.05 * (i % 2), 1.0 + 0.1 * n, m["white"], m["red"], ijuk, face_ang=ang)
        for i in range(2 + n):
            a = 2 * PI * i / (2 + n) + 0.7
            x, y = math.cos(a) * 0.4, math.sin(a) * 0.4
            part("sphere", (x, y, 0.27), (0.2, 0.2, 0.24), "x", dm("#6a4a2a", "stone", rough=0.5), seg=12)
            part("cyl", (x, y, 0.4), (0.12, 0.12, 0.05), "x", dm("#6a4a2a", "stone", rough=0.5), seg=10)
            part("cyl", (x, y, 0.42), (0.1, 0.1, 0.02), "x", m["poison"], seg=10)
            for k in range(3):   # motif naga di guci
                part("box", (x + math.cos(a) * 0.1, y + math.sin(a) * 0.1, 0.22 + 0.05 * k), (0.06, 0.012, 0.015), "x", m["gold"], rot=(0, 0, math.degrees(a) + 90))
    # atap: tiang pojok + gonjong
    rtop = H + 0.42 + 0.03 * t3
    for i in range(4):
        a = math.radians(45 + 90 * i)
        part("cyl", (math.cos(a) * 0.33 * 1.414 * 0.75, math.sin(a) * 0.33 * 1.414 * 0.75, (H + rtop) / 2), (0.045, 0.045, rtop - H), "x", post_m, seg=6)
    roof_m = dm("#ae884d", "fiber", rough=0.95) if tier == 1 else (m["white"] if br == "b" else ijuk)
    finial = m["gold"] if tier >= 3 else (wood2 if tier == 2 else m["bronze"])
    gonjong_roof((0, 0, rtop), 0.8 + 0.03 * t3, 0.86, 0.24, 0.24 + 0.04 * t3, roof_m,
                 m["gold"] if br == "b" else (m["red"] if tier >= 3 else wood2), finial=finial, horns=2, droop=0.8, pw=3)
    if tier >= 3:   # atap kedua (bertingkat) lebih kecil di atasnya
        gonjong_roof((0, 0, rtop + 0.2), 0.52, 0.52, 0.18, 0.16, roof_m,
                     m["gold"] if br == "b" else m["red"], finial=finial, horns=2, droop=0.8, pw=3)
    ztop = rtop + 0.3 + (0.2 if tier >= 3 else 0)
    if br == "a":   # burung enggang (rangkong) di bubungan
        part("capsule", (0, 0, ztop + 0.1), (0.1, 0.18, 0.12), "x", ijuk, rot=(90, 0, 0), seg=10)
        part("sphere", (0, 0.12, ztop + 0.18), (0.08, 0.08, 0.08), "x", ijuk, seg=8)
        tube([(0, 0.15, ztop + 0.18), (0, 0.27, ztop + 0.16), (0, 0.33, ztop + 0.1)], 0.025, "x", m["gold"], res=5, taper=(1.0, 0.3))
        part("capsule", (0, 0.2, ztop + 0.24), (0.04, 0.12, 0.05), "x", m["red"], rot=(90, 0, 0), seg=8)   # tanduk paruh
        part("box", (0, -0.16, ztop + 0.14), (0.14, 0.16, 0.02), "x", m["white"], rot=(-30, 0, 0))   # ekor putih
        for sd in (-1, 1):
            part("box", (sd * 0.1, -0.02, ztop + 0.12), (0.14, 0.2, 0.025), "x", ijuk, rot=(0, sd * 25, 0))
    if br == "b":   # patung Garuda emas di puncak
        garuda(0, 0, ztop + 0.18, 0.9 + 0.15 * n, m["gold"], m["red"], eg)
        umbul(0.42, 0.42, 0.15, 1.0 + 0.1 * n, m["gold"], m["red"])
        umbul(-0.42, 0.42, 0.15, 1.0 + 0.1 * n, m["gold"], m["white"])
    base = group("base")
    # kepala: busur besar di atas poros putar
    hz = H + 0.04
    part("cyl", (0, 0, hz + 0.04), (0.18, 0.18, 0.08), "h", wood2, seg=12)
    part("cyl", (0, 0, hz + 0.09), (0.2, 0.2, 0.02), "h", m["gold"] if tier >= 3 else m["iron"], seg=12)
    part("box", (0, 0.05, hz + 0.15), (0.07, 0.46, 0.07), "h", m["wood"] if br != "a" else ulin)
    if br == "a":   # sumpit raksasa bermata tombak + tabung damak
        part("cyl", (0, 0.12, hz + 0.24), (0.05, 0.05, 0.75 + 0.08 * n), "h", m["bamboo"], rot=(-90, 0, 0), seg=10)
        for k in range(4):
            part("cyl", (0, -0.15 + 0.18 * k, hz + 0.24), (0.058, 0.058, 0.02), "h", m["rope"], rot=(-90, 0, 0), seg=10)
        part("cone", (0, 0.55 + 0.04 * n, hz + 0.24), (0.06, 0.03, 0.16), "h", m["iron"], rot=(-90, 0, 0), seg=4)
        part("cyl", (0.12, -0.05, hz + 0.18), (0.08, 0.08, 0.2), "h", m["bamboo2"], seg=8)
        part("cyl", (0.12, -0.05, hz + 0.29), (0.07, 0.07, 0.02), "h", m["poison"], seg=8)
    else:
        bowm = m["gold"] if br == "b" else (m["bamboo2"] if tier == 1 else m["wood"])
        span = 0.5 + 0.04 * t3 + (0.16 if br == "b" else 0)
        pts = []
        for k in range(9):
            t = (k - 4) / 4
            pts.append((span / 2 * t, 0.22 - 0.08 * t * t + 0.04 * t ** 4, hz + 0.15))
        tube(pts, 0.024 + (0.008 if br == "b" else 0), "h", bowm, res=6, taper=(0.6, 0.6))
        part("box", (0, 0.2, hz + 0.15), (0.07, 0.05, 0.06), "h", m["red"] if tier >= 2 else m["rope"])
        for sd in (-1, 1):   # ujung busur berukir
            part("sphere", (sd * span / 2, 0.18, hz + 0.15), (0.05, 0.05, 0.05), "h", m["gold"] if tier >= 2 else bowm, seg=8)
        part("cyl", (0, 0.135, hz + 0.15), (0.006, 0.006, span * 0.98), "h", m["white"], rot=(0, 90, 0), seg=4)
        part("cyl", (0, 0.12, hz + 0.17), (0.02, 0.02, 0.44), "h", m["wood2"], rot=(-90, 0, 0), seg=6)
        part("cone", (0, 0.36, hz + 0.17), (0.045, 0.045, 0.08), "h", eg if br == "b" else m["iron"], rot=(-90, 0, 0), seg=6)
        for sd in (-1, 1):   # bulu anak panah
            part("box", (sd * 0.02, -0.08, hz + 0.17), (0.04, 0.06, 0.004), "h", m["red"], rot=(0, sd * 70, 0))
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0.45, hz + 0.17), parent=head)
    return [base, head, mz], ztop


# ---------------------------------------------------------------- MERIAM (bastion bundar)
def cannon(m, hz, big, bm, trim, br, n, tier):
    """Meriam lela di atas kereta beroda."""
    part("box", (0, -0.05, hz + 0.08), (0.3, 0.44, 0.1), "h", m["wood2"])
    part("box", (0, -0.05, hz + 0.15), (0.26, 0.38, 0.05), "h", m["wood"])
    for sd in (-1, 1):
        part("cyl", (sd * 0.17, 0.08, hz + 0.1), (0.2, 0.2, 0.04), "h", m["wood"], rot=(0, 90, 0), seg=14)
        part("cyl", (sd * 0.17, 0.08, hz + 0.1), (0.21, 0.21, 0.015), "h", m["iron"], rot=(0, 90, 0), seg=14)
        part("cyl", (sd * 0.17, -0.2, hz + 0.08), (0.16, 0.16, 0.04), "h", m["wood"], rot=(0, 90, 0), seg=12)
        for k in range(4):
            part("box", (sd * 0.17, 0.08, hz + 0.1), (0.015, 0.17, 0.015), "h", m["wood2"], rot=(45 * k, 0, 0))
        part("cyl", (sd * 0.1, 0.02, hz + 0.22), (0.05, 0.05, 0.06), "h", bm, rot=(0, 90, 0), seg=8)   # trunnion
    L = 0.5 * big
    part("cyl", (0, 0.04, hz + 0.22), (0.15 * big, 0.15 * big, L), "h", bm, taper=0.72, rot=(-95, 0, 0), seg=16)
    part("sphere", (0, 0.04 - L / 2, hz + 0.23), (0.17 * big, 0.17 * big, 0.17 * big), "h", bm, seg=12)
    for k in range(4 if tier >= 3 else 2):
        part("cyl", (0, 0.04 - L * 0.4 + k * L * 0.25, hz + 0.22 + k * 0.012), (0.165 * big - 0.012 * k, 0.165 * big - 0.012 * k, 0.03), "h", trim, rot=(-95, 0, 0), seg=16)
    mzl = 0.04 + L / 2
    part("cyl", (0, mzl, hz + 0.26), (0.14 * big, 0.14 * big, 0.06), "h", trim, rot=(-95, 0, 0), seg=16)
    part("cyl", (0, mzl + 0.03, hz + 0.265), (0.08 * big, 0.08 * big, 0.02), "h", m["ijuk"], rot=(-95, 0, 0), seg=12)
    if tier >= 3:   # ukiran naga di laras
        for sd in (-1, 1):
            tube([(sd * 0.07 * big, 0.04 - L * 0.2, hz + 0.3), (sd * 0.1 * big, 0.04, hz + 0.3), (sd * 0.06 * big, 0.04 + L * 0.3, hz + 0.3)], 0.016, "h", trim, res=4)
    if br == "a":   # kepalan tangan Si Jagur (mano in fica) di pangkal
        part("sphere", (0, 0.04 - L / 2 - 0.12 * big, hz + 0.24), (0.15 * big, 0.12 * big, 0.12 * big), "h", bm, seg=12)
        part("cyl", (0, 0.04 - L / 2 - 0.2 * big, hz + 0.27), (0.04 * big, 0.04 * big, 0.1 * big), "h", bm, rot=(-60, 0, 0), seg=8)
    return (0, mzl + 0.04, hz + 0.27)


def meriam(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    t3 = min(tier, 3)
    eg = energy_mat()
    mortar = dm("#6f6a60", "stone", rough=0.95)
    blk = dm("#4a4540", "stone", rough=0.85) if br == "a" else m["stone"]
    blk2 = dm("#35302c", "stone", rough=0.85) if br == "a" else m["stone2"]
    base_round(m, 0.94, 0.12, m["stone2"], dm("#5f5a52", "stone"), eg, tier)
    wall = 0.24 + 0.08 * t3 + (0.06 if br else 0)
    z0, z1 = 0.13, 0.13 + wall
    stone_courses(0.82, 0.76, z0, z1, 3 + (1 if tier >= 3 else 0), blk, blk2, mortar, seg=12)
    part("cyl", (0, 0, z1 + 0.015), (0.78, 0.78, 0.04), "x", blk2, seg=24)
    # lantai kayu di atas bastion
    part("cyl", (0, 0, z1 + 0.04), (0.6, 0.6, 0.02), "x", m["wood2"], seg=20)
    for k in range(6):
        part("box", (0, -0.25 + 0.1 * k, z1 + 0.055), (0.56 - 0.12 * abs(k - 2.5) ** 1.5 * 0.3, 0.085, 0.012), "x", m["wood"])
    # pintu gerbang lengkung di belakang (-Y)
    part("box", (0, -0.4, z0 + 0.14), (0.2, 0.06, 0.26), "x", m["wood2"])
    part("cyl", (0, -0.4, z0 + 0.27), (0.2, 0.2, 0.06), "x", m["wood2"], rot=(90, 0, 0), seg=12)
    for dx in (-0.05, 0.05):
        for dz in (0.08, 0.18):
            part("sphere", (dx, -0.435, z0 + dz), (0.025, 0.015, 0.025), "x", m["iron"], seg=6)
    part("box", (0, -0.41, z0 + 0.36), (0.3, 0.05, 0.05), "x", blk2)
    if tier >= 2:   # benteng bergerigi (merlon)
        for i in range(10):
            a = 2 * PI * (i + 0.5) / 10
            if abs(math.cos(a - PI / 2)) > 0.95:   # celah depan untuk laras
                continue
            part("box", (math.cos(a) * 0.36, math.sin(a) * 0.36, z1 + 0.1), (0.13, 0.08, 0.14), "x", blk, rot=(0, 0, math.degrees(a) + 90))
            part("box", (math.cos(a) * 0.36, math.sin(a) * 0.36, z1 + 0.18), (0.14, 0.09, 0.025), "x", blk2, rot=(0, 0, math.degrees(a) + 90))
    else:   # karung pasir
        for i in range(9):
            a = 2 * PI * i / 9
            part("capsule", (math.cos(a) * 0.36, math.sin(a) * 0.36, z1 + 0.08), (0.2, 0.11, 0.09), "x", m["rope"], rot=(0, 90, math.degrees(a) + 90), seg=8)
    # peluru & tong mesiu di samping bastion
    ball_pile(0.48, 0.3, 0.12, m["iron"])
    barrels(-0.46, 0.32, 0.12, m["wood"], m["iron"], n=2 if tier >= 2 else 1)
    if br == "a":   # Si Jagur: menara sudut kembar, sabuk besi, panji
        for sd in (-1, 1):
            x, y = sd * 0.42, -0.36
            part("cyl", (x, y, z0 + (wall + 0.25) / 2), (0.26, 0.26, wall + 0.25), "x", blk, seg=12)
            for k in range(3):
                part("cyl", (x, y, z0 + 0.1 + 0.14 * k), (0.27, 0.27, 0.02), "x", blk2, seg=12)
            part("cone", (x, y, z0 + wall + 0.25 + 0.14), (0.32, 0.32, 0.28), "x", m["tile"], seg=12)
            part("sphere", (x, y, z0 + wall + 0.25 + 0.3), (0.05, 0.05, 0.05), "x", m["gold"], seg=8)
        for k in range(2):
            part("cyl", (0, 0, z0 + wall * (0.35 + 0.4 * k)), (0.79, 0.79, 0.025), "x", m["iron"], seg=24)
        flag(m, 0.0, -0.36, z1 + 0.05, m["red"], h=0.7 + 0.1 * n, col2=m["white"])
    if br == "b":   # Lontar Api: retakan lava di dinding, anglo & panji merah
        import random
        rnd = random.Random(7)
        for k in range(10 + 3 * n):
            a = rnd.uniform(0, 2 * PI)
            z = rnd.uniform(z0 + 0.05, z1 - 0.05)
            part("box", (math.cos(a) * 0.415, math.sin(a) * 0.415, z), (0.012, 0.07 + rnd.uniform(0, 0.06), 0.012), "x", m["fire"],
                 rot=(rnd.uniform(-60, 60), 0, math.degrees(a)))
        for i in range(2 + n):
            a = 2 * PI * i / (2 + n) + 0.9
            x, y = math.cos(a) * 0.5, math.sin(a) * 0.5
            part("cyl", (x, y, 0.2), (0.08, 0.08, 0.16), "x", m["iron"], seg=8)
            part("cyl", (x, y, 0.31), (0.18, 0.18, 0.07), "x", m["iron"], taper=1.3, seg=10)
            part("cone", (x, y, 0.42), (0.13, 0.13, 0.2), "x", m["fire"], seg=8)
            part("cone", (x, y, 0.4), (0.07, 0.07, 0.12), "x", m["ember"], seg=6)
        umbul(-0.5, -0.4, 0.13, 0.9 + 0.1 * n, m["wood2"], m["red"])
        umbul(0.5, -0.4, 0.13, 0.9 + 0.1 * n, m["wood2"], m["red"])
    base = group("base")
    hz = z1 + 0.06
    if br == "b":  # pelontar api (ketapel/trebuchet)
        part("box", (0, -0.05, hz + 0.06), (0.4, 0.4, 0.08), "h", m["wood2"])
        for sd in (-1, 1):
            beam((sd * 0.16, -0.2, hz + 0.08), (sd * 0.14, -0.05, hz + 0.48), 0.05, m["wood"], bone="h")
            beam((sd * 0.16, 0.1, hz + 0.08), (sd * 0.14, -0.05, hz + 0.48), 0.05, m["wood"], bone="h")
        part("cyl", (0, -0.05, hz + 0.48), (0.04, 0.04, 0.38), "h", m["iron"], rot=(0, 90, 0), seg=8)
        beam((0, -0.32, hz + 0.3), (0, 0.38, hz + 0.72), 0.05, m["wood"], bone="h")
        part("box", (0, -0.3, hz + 0.22), (0.18, 0.14, 0.18), "h", m["iron"])
        part("cyl", (0, 0.38, hz + 0.74), (0.2, 0.2, 0.06), "h", m["iron"], taper=1.3, seg=10)
        r = 0.15 + 0.03 * n
        part("sphere", (0, 0.38, hz + 0.84), (r, r, r), "h", m["fire"], seg=12)
        part("sphere", (0, 0.38, hz + 0.84), (r * 0.6, r * 0.6, r * 0.6), "h", m["ember"], seg=10)
        mzp = (0, 0.4, hz + 0.88)
    else:
        big = 1.0 + 0.12 * t3 + (0.25 + 0.1 * n if br == "a" else 0)
        bm = m["bronze"] if tier >= 2 else m["iron"]
        if br == "a":
            bm = dm("#2f2a26", "metal", rough=0.4, metal=0.75)
        mzp = cannon(m, hz, big, bm, m["gold"] if tier >= 2 else m["bronze"], br, n, tier)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", mzp, parent=head)
    return [base, head, mz], hz


# ---------------------------------------------------------------- DUKUN (rumah panggung beratap perahu)
def dukun(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    t3 = min(tier, 3)
    eg = energy_mat()
    rock = dm("#7d776c", "stone", rough=0.9) if br != "b" else dm("#b8c8d0", "stone", rough=0.6)
    rock2 = dm("#5e5850", "stone", rough=0.9) if br != "b" else dm("#8aa0ac", "stone", rough=0.6)
    moss = dm("#4f6e33", "fiber", rough=0.9) if br != "b" else dm("#e8f6ff", "none", rough=0.4)
    dark = dm("#3a2418", "wood", rough=0.8)
    cry = m["purple"] if not br else (m["bolt"] if br == "a" else m["frost"])
    base_rocks(m, 0.94, 0.16, rock, rock2, moss, eg, tier)
    if tier >= 2:
        roots(m, 0.5, 0.14, dark, n=6)
    st = 0.4 + 0.05 * t3          # tiang panggung
    zb = 0.18
    for x in (-0.24, 0, 0.24):
        for y in (-0.2, 0.2):
            part("cyl", (x, y, (zb + st) / 2), (0.07, 0.07, st - zb), "x", dark, seg=8)
            part("cyl", (x, y, zb + 0.02), (0.11, 0.11, 0.05), "x", rock2, seg=8)
    beam((-0.24, 0.2, zb + 0.05), (0.24, 0.2, st - 0.05), 0.025, m["wood2"])
    beam((-0.24, -0.2, st - 0.05), (0.24, -0.2, zb + 0.05), 0.025, m["wood2"])
    # lantai & dinding
    W, D = 0.66 + 0.04 * t3, 0.5
    part("box", (0, 0, st), (W + 0.08, D + 0.1, 0.05), "x", m["wood2"])
    wh = 0.3 + 0.02 * t3
    wallc = m["bamboo"] if tier == 1 else m["wood"]
    part("box", (0, 0, st + 0.02 + wh / 2), (W, D, wh), "x", wallc)
    # papan dinding (garis vertikal)
    for i in range(7):
        x = -W / 2 + W * (i + 0.5) / 7
        for y in (D / 2 + 0.004, -D / 2 - 0.004):
            part("box", (x, y, st + 0.02 + wh / 2), (0.012, 0.008, wh * 0.95), "x", m["wood2"])
    if tier == 1:
        for y in (D/2+0.015,-D/2-0.015):
            part("box",(0,y,st+wh*0.82),(W*0.88,0.02,0.055),"x",dark)
            gorga(0,y+math.copysign(0.014,y),st+wh*0.82,W*0.82,0.042,[m["red"],m["white"],m["ijuk"]],n=6)
    if tier >= 2:   # ukiran gorga merah-putih-hitam di dinding depan & samping
        cols = [m["red"], m["white"], m["ijuk"]]
        gorga(0, D / 2 + 0.012, st + wh * 0.82, W * 0.9, 0.07, cols, n=10)
        gorga(0, -D / 2 - 0.012, st + wh * 0.82, W * 0.9, 0.07, cols, n=10)
    part("box", (0, D / 2 + 0.01, st + 0.15), (0.15, 0.02, 0.22), "x", m["ijuk"])     # pintu
    part("box", (0, D / 2 + 0.02, st + 0.27), (0.2, 0.02, 0.03), "x", m["red"])
    ladder(0, D / 2 + 0.18, zb, st, m["wood2"], dark, ang=0)
    # atap perahu (tongkonan): ujung depan-belakang melengkung tinggi
    rz = st + 0.02 + wh
    roof_m = (dm("#765938", "fiber", rough=0.92) if tier == 1 else m["bamboo2"]) if br != "b" else dm("#d8e4ea", "fiber", rough=0.7)
    if br == "a":
        roof_m = dm("#2c3340", "fiber", rough=0.9)
    Lr = 0.78 + 0.05 * t3
    sw = 0.16 + 0.05 * t3
    saddle((0, 0, rz), Lr, W + 0.24, 0.26, sw + 0.08, roof_m, axis="y", horn=0.22, droop=1.35, pw=5)
    saddle((0, 0, rz - 0.03), Lr * 0.96, W + 0.18, 0.26, sw + 0.08, dark, axis="y", horn=0.22, droop=1.35, thick=0.012, pw=5)   # lapis bawah gelap
    # dinding segitiga depan (gable) dengan kepala kerbau
    for sd in (1, -1):
        y = sd * (D / 2 + 0.005)
        part("cone", (0, y, rz + 0.05), (W * 0.95, 0.02, 0.2), "x", m["red"] if tier >= 2 else wallc, rot=(90 if sd > 0 else -90, 0, 0), seg=3)
    if tier >= 2:
        buffalo_horns(0, D / 2 + 0.06, rz + 0.02, 1.0 + 0.1 * t3, m["white"])
        # tiang depan bertumpuk tanduk kerbau
        part("cyl", (0.3, D / 2 + 0.22, (zb + rz + 0.2) / 2), (0.06, 0.06, rz + 0.2 - zb), "x", dark, seg=8)
        for k in range(2 + t3):
            buffalo_horns(0.3, D / 2 + 0.26, zb + 0.3 + 0.12 * k, 0.7, m["white"])
    # pelita/lampion gaib di sudut atap
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 + 0.06), sy * (Lr / 2 * 0.7)
            part("cyl", (x, y, rz - 0.06), (0.006, 0.006, 0.1), "x", m["rope"], seg=4)
            part("sphere", (x, y, rz - 0.14), (0.07, 0.07, 0.09), "x", cry, seg=8)
            part("cyl", (x, y, rz - 0.09), (0.05, 0.05, 0.02), "x", m["gold"] if tier >= 3 else m["iron"], seg=8)
    if tier >= 2:   # kuali ramuan menyala di depan
        part("sphere", (-0.32, 0.42, 0.27), (0.22, 0.22, 0.16), "x", m["iron"], seg=12)
        part("cyl", (-0.32, 0.42, 0.33), (0.18, 0.18, 0.015), "x", cry, seg=12)
        for k in range(3):
            a = 2 * PI * k / 3
            beam((-0.32 + math.cos(a) * 0.14, 0.42 + math.sin(a) * 0.14, 0.17), (-0.32 + math.cos(a) * 0.08, 0.42 + math.sin(a) * 0.08, 0.27), 0.025, m["iron"])
    if br == "a":   # menhir petir & penangkal petir di ujung atap
        for i in range(3 + n):
            a = 2 * PI * i / (3 + n) + 0.3
            x, y = math.cos(a) * 0.5, math.sin(a) * 0.5
            part("box", (x, y, 0.32), (0.1, 0.08, 0.34 + 0.06 * (i % 2)), "x", rock2, rot=(0, 0, math.degrees(a)))
            part("box", (x + math.cos(a) * 0.045, y + math.sin(a) * 0.045, 0.34), (0.015, 0.012, 0.2), "x", cry, rot=(0, 0, math.degrees(a)))
        for sy in (-1, 1):
            y = sy * Lr / 2 * 1.2
            part("cyl", (0, y, rz + 0.26 + sw + 0.12), (0.02, 0.02, 0.26), "x", m["iron"], seg=6)
            part("sphere", (0, y, rz + 0.26 + sw + 0.26), (0.07, 0.07, 0.07), "x", cry, seg=8)
    if br == "b":   # kristal es & kabut
        for i in range(4 + 2 * n):
            a = 2 * PI * i / (4 + 2 * n) + 0.2
            x, y = math.cos(a) * 0.5, math.sin(a) * 0.5
            part("cone", (x, y, 0.28), (0.09, 0.09, 0.26 + 0.08 * (i % 3)), "x", cry, rot=(math.sin(a) * 15, -math.cos(a) * 15, 0), seg=5)
        for i in range(5):
            a = 2 * PI * i / 5
            part("sphere", (math.cos(a) * 0.32, math.sin(a) * 0.32, 0.2), (0.24, 0.24, 0.1), "x", dm("#eef8ff", "none", rough=0.3), seg=10)
    base = group("base")
    hz = rz + 0.42 + 0.03 * t3 + (0.12 if br == "a" else 0.0)
    r = 0.18 + 0.02 * t3
    part("sphere", (0, 0, hz + 0.12), (r, r, r), "h", cry, seg=16)
    part("sphere", (0, 0, hz + 0.12), (r * 0.55, r * 0.55, r * 0.55), "h", m["white"] if br != "a" else m["ember"], seg=10)
    for k in range(3):
        part("cyl", (0, 0, hz + 0.12), (0.3 + 0.05 * k, 0.3 + 0.05 * k, 0.012), "h", m["gold"], rot=(30 * k - 30, 20 * k, 0), seg=24)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0.12, hz + 0.12), parent=head)
    return [base, head, mz], hz


# ---------------------------------------------------------------- PENDEKAR (padepokan berhalaman + candi bentar)
def pendekar(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    t3 = min(tier, 3)
    eg = energy_mat()
    brick = dm("#a5553a", "stone", rough=0.85)
    brick2 = dm("#86432c", "stone", rough=0.85)
    sand = dm("#c8b088", "stone", rough=0.95)
    straw = dm("#d2b060", "fiber", rough=0.95)
    S = 0.94
    if tier == 1:
        base_square(m, S, 0.1, sand, m["wood2"], eg, tier)
    else:
        base_square(m, S, 0.12, sand, brick2, eg, tier)
    zf = 0.14
    # pagar keliling: bambu (tingkat 1) atau tembok bata rendah
    wallh = 0.16 + 0.04 * t3
    half = S / 2 - 0.05
    def wall_seg(x0, y0, x1, y1):
        if tier == 1:
            ln = math.hypot(x1 - x0, y1 - y0)
            k = int(ln / 0.07)
            for i in range(k + 1):
                t = i / k
                part("cyl", (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, zf + 0.14), (0.045, 0.045, 0.28 + 0.03 * (i % 2)), "x", m["bamboo"], seg=6)
            beam((x0, y0, zf + 0.2), (x1, y1, zf + 0.2), 0.025, m["rope"])
        else:
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            w, d = max(abs(x1 - x0), 0.08), max(abs(y1 - y0), 0.08)
            part("box", (cx, cy, zf + wallh / 2), (w, d, wallh), "x", brick)
            for k in range(1, 3):
                part("box", (cx, cy, zf + wallh * k / 3), (w + 0.008, d + 0.008, 0.012), "x", brick2)
            part("box", (cx, cy, zf + wallh + 0.02), (w + 0.03, d + 0.03, 0.04), "x", m["stone"] if tier >= 3 else brick2)
    wall_seg(-half, -half, half, -half)
    wall_seg(-half, -half, -half, half)
    wall_seg(half, -half, half, half)
    wall_seg(-half, half, -0.2, half)
    wall_seg(0.2, half, half, half)
    # gapura depan
    if tier == 1:
        for sd in (-1, 1):
            part("cyl", (sd * 0.18, half, zf + 0.25), (0.06, 0.06, 0.5), "x", m["wood2"], seg=8)
        part("box", (0, half, zf + 0.5), (0.5, 0.06, 0.05), "x", m["wood2"])
        part("box", (0, half, zf + 0.55), (0.42, 0.04, 0.04), "x", m["wood"])
    else:
        candi_bentar(0, half, zf, 0.85 + 0.1 * t3, brick, brick2 if tier < 3 else m["stone"], m["gold"] if tier >= 3 else brick2, eg)
    # bangsal latihan kecil di belakang: tiang + atap pelana
    by = -0.2
    ph = 0.4 + 0.05 * t3
    for sx in (-0.28, 0.28):
        for sy in (by - 0.14, by + 0.14):
            part("cyl", (sx, sy, zf + ph / 2), (0.045, 0.045, ph), "x", m["wood"] if br != "a" else m["red"], seg=8)
    part("box", (0, by, zf + 0.03), (0.66, 0.38, 0.05), "x", m["wood2"])
    roof_m = m["thatch"] if tier == 1 else (m["tile"] if tier >= 3 or br else m["ijuk"])
    saddle((0, by, zf + ph), 0.78, 0.5, 0.18, 0.06, roof_m, axis="x", horn=0.05, droop=0.9)
    part("box", (0, by, zf + ph + 0.19), (0.8, 0.04, 0.04), "x", m["wood2"])
    if br == "a":   # gigi balang (lisplang bergerigi Betawi)
        for sy in (-1, 1):
            for i in range(10):
                part("cone", (-0.36 + 0.08 * i, by + sy * 0.25, zf + ph - 0.07), (0.05, 0.02, 0.07), "x", m["white"], rot=(180, 0, 0), seg=3)
    # boneka latihan & rak senjata di halaman
    dummy(-0.24, 0.17, zf, 0.9, m["wood2"], straw, m["red"] if br != "b" else m["white"], ang=20)
    if tier >= 2:
        dummy(0.24, 0.2, zf, 0.9, m["wood2"], straw, m["red"] if br != "b" else m["white"], ang=-25)
    weapon_rack(0.33, -0.08, zf, m["wood2"], m["iron"], n=3 + (1 if tier >= 3 else 0), ang=90)
    if tier >= 3:   # gong padepokan
        part("cyl", (-0.35, -0.05, zf + 0.26), (0.2, 0.2, 0.035), "x", m["bronze"], rot=(0, 90, 0), seg=18)
        part("sphere", (-0.33, -0.05, zf + 0.26), (0.04, 0.06, 0.06), "x", m["gold"], seg=8)
        for sy in (-0.16, 0.06):
            part("box", (-0.36, sy, zf + 0.2), (0.03, 0.03, 0.4), "x", m["wood2"])
        part("box", (-0.36, -0.05, zf + 0.4), (0.03, 0.26, 0.03), "x", m["wood2"])
    if br == "a":   # Jawara Betawi: panji merah & golok besar
        for k in range(n + 1):
            flag(m, 0.4 - 0.8 * k / max(1, n), -0.42, zf + wallh, m["red"], h=0.6 + 0.08 * n)
        part("box", (0, -0.42, zf + 0.5), (0.06, 0.02, 0.45), "x", m["iron"], rot=(0, 15, 0))
        part("box", (-0.06, -0.42, zf + 0.25), (0.05, 0.04, 0.12), "x", m["wood2"], rot=(0, 15, 0))
    if br == "b":   # Laskar Rakyat: bendera merah putih, karung pasir, ikatan tombak bambu
        for k in range(1 + n):
            flag(m, -0.38 + 0.76 * k / max(1, n), -0.42, zf + wallh, m["red"], h=0.75 + 0.05 * k, col2=m["white"], w=0.22)
        for x in (-0.34, 0.34):
            for k in range(3):
                part("capsule", (x, 0.36 - 0.13 * k, zf + 0.06), (0.15, 0.1, 0.08), "x", m["rope"], rot=(0, 90, 90), seg=8)
        for x in (-0.12, 0.12):   # tombak bambu bersandar membentuk kerucut
            for k in range(5):
                a = 2 * PI * k / 5
                beam((x + math.cos(a) * 0.08, 0.36 + math.sin(a) * 0.08 - 0.05, zf), (x, 0.31, zf + 0.5), 0.022, m["bamboo"])
            part("cone", (x, 0.31, zf + 0.56), (0.04, 0.04, 0.1), "x", m["iron"], seg=5)
    base = group("base")
    hz = 0.2
    part("cyl", (0, 0.12, hz + 0.01), (0.2, 0.2, 0.02), "h", m["gold"] if tier >= 3 else m["wood"], seg=14)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0.5, hz), parent=head)
    return [base, head, mz], 0.7


def tilt_dir(tx, ty):
    """Arah sumbu +Z sebuah part setelah rotasi euler (tx, ty, 0) derajat."""
    a, b = math.radians(tx), math.radians(ty)
    return (math.sin(b) * math.cos(a), -math.sin(a), math.cos(b) * math.cos(a))


def stake(cx, cy, z0, ll, tx, ty, body, ring, tipm, w=0.055):
    """Bambu runcing dari titik pangkal (cx, cy, z0) sepanjang ll, condong sesuai rotasi; ujung kerucut menempel."""
    d = tilt_dir(tx, ty)
    c = (cx + d[0] * ll / 2, cy + d[1] * ll / 2, z0 + d[2] * ll / 2)
    part("cyl", c, (w, w, ll), "x", body, rot=(tx, ty, 0), seg=7)
    k = 0.35
    part("cyl", (cx + d[0] * ll * k, cy + d[1] * ll * k, z0 + d[2] * ll * k), (w * 1.13, w * 1.13, 0.02), "x", ring, rot=(tx, ty, 0), seg=7)
    e = ll + 0.065
    part("cone", (cx + d[0] * e, cy + d[1] * e, z0 + d[2] * e), (w, w, 0.14), "x", tipm, rot=(tx, ty, 0), seg=7)


def dm(hex_, det, **kw):
    """Material tambahan dengan id detail triplanar (lihat ntd_lib.DET_ID)."""
    m = mat(hex_, **kw)
    m["det"] = det
    return m


def instrument_row(m, x0, x1, y, z, n, pot, rack):
    """Bonang: rak kayu berisi deret pencon (gong kecil berpencu)."""
    part("box", ((x0 + x1) / 2, y, z), (x1 - x0 + 0.06, 0.13, 0.05), "x", rack)
    for sd in (x0 - 0.02, x1 + 0.02):
        part("box", (sd, y, z - 0.06), (0.03, 0.11, 0.12), "x", rack)
    for i in range(n):
        x = x0 + (x1 - x0) * i / max(1, n - 1)
        part("cyl", (x, y, z + 0.04), (0.075, 0.075, 0.03), "x", pot, seg=12)
        part("sphere", (x, y, z + 0.065), (0.035, 0.035, 0.03), "x", pot, seg=8)


def saron(m, x, y, z, w, bars, box, metal):
    """Saron/gender: wilah logam di atas kotak resonator ukir."""
    part("box", (x, y, z), (w, 0.16, 0.08), "x", box)
    for i in range(bars):
        bx = x - w / 2 + 0.035 + (w - 0.07) * i / max(1, bars - 1)
        part("box", (bx, y, z + 0.055), (0.03, 0.13 - 0.004 * i, 0.012), "x", metal)


def hanging_gong(m, x, y, z, r, frame, gong, knob, carved=None):
    """Gong bergantung pada gayor (rangka kayu), menghadap +Y."""
    h = r * 1.35
    for sd in (-1, 1):
        part("box", (x + sd * (r * 0.62 + 0.04), y, z + h * 0.45), (0.045, 0.06, h + 0.1), "x", frame)
        part("box", (x + sd * (r * 0.62 + 0.04), y, z - 0.03), (0.07, 0.2, 0.05), "x", frame)
    part("box", (x, y, z + h + 0.01), (r * 1.4 + 0.2, 0.06, 0.06), "x", carved or frame)
    if carved:  # ujung gayor melengkung naga
        for sd in (-1, 1):
            part("cone", (x + sd * (r * 0.7 + 0.14), y, z + h + 0.07), (0.07, 0.06, 0.16), "x", carved, rot=(0, sd * 35, 0), seg=6)
    gz = z + h * 0.48
    part("cyl", (x, y, z + h * 0.82), (0.012, 0.012, h * 0.3), "x", m["rope"], seg=5)
    part("cyl", (x, y, gz), (r, r, 0.05), "x", gong, rot=(90, 0, 0), seg=24)
    part("cyl", (x, y + 0.03, gz), (r * 0.82, r * 0.82, 0.03), "x", gong, rot=(90, 0, 0), seg=24)
    part("sphere", (x, y + 0.05, gz), (r * 0.32, r * 0.18, r * 0.32), "x", knob, seg=12)


# ---------------------------------------------------------------- GAMELAN (pendopo pendukung)
def gamelan(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    eg = energy_mat()
    t3 = min(tier, 3)
    # tapak persegi berundak (batu candi) — beda dari menara lain
    base_square(m, 0.94, 0.1, m["stone"] if tier >= 2 else m["wood"], m["stone2"], eg, tier)
    if tier >= 2:
        part("box", (0, 0, 0.16), (0.84, 0.84, 0.06), "x", m["stone"])
    # lantai pendopo (umpak batu + lantai kayu)
    fl = 0.17
    part("box", (0, 0, fl), (0.78, 0.78, 0.06), "x", m["wood2"])
    part("box", (0, 0, fl + 0.035), (0.72, 0.72, 0.012), "x", m["wood"])
    top = 0.66 + 0.06 * t3                       # tinggi saka guru
    for i in range(4):
        a = math.radians(45 + 90 * i)
        px, py = math.cos(a) * 0.46, math.sin(a) * 0.46
        part("box", (px, py, fl + 0.04), (0.1, 0.1, 0.06), "x", m["stone2"], rot=(0, 0, 45))
        part("cyl", (px, py, (fl + top) / 2 + 0.02), (0.065, 0.065, top - fl), "x", m["red"] if br == "a" else m["wood"], seg=8)
        if tier >= 2:  # sunduk & ukiran pada saka
            part("box", (px, py, top - 0.06), (0.09, 0.09, 0.05), "x", m["gold"] if tier >= 3 else m["wood2"], rot=(0, 0, 45))
    # balok blandar keliling
    for sx, sy, w, d in ((0, 0.33, 0.7, 0.05), (0, -0.33, 0.7, 0.05), (0.33, 0, 0.05, 0.7), (-0.33, 0, 0.05, 0.7)):
        part("box", (sx, sy, top + 0.02), (w, d, 0.06), "x", m["wood2"])
    # atap joglo bertingkat
    rc = m["tile"] if (tier >= 3 or br == "a") else m["thatch"]
    if br == "b":
        rc = m["ijuk"]
    part("cone", (0, 0, top + 0.12), (1.36, 1.36, 0.3), "x", rc, rot=(0, 0, 45), seg=4)
    part("cone", (0, 0, top + 0.3), (0.86, 0.86, 0.42 + 0.05 * t3), "x", rc, rot=(0, 0, 45), seg=4)
    if tier >= 2:
        part("cone", (0, 0, top + 0.52), (0.46, 0.46, 0.3), "x", rc, rot=(0, 0, 45), seg=4)
    # garis energi di lisplang
    part("box", (0, 0, top + 0.0), (0.74, 0.74, 0.015), "x", eg)
    # ---- isi: gong besar di belakang, bonang & saron di depan
    gr = 0.17 + 0.02 * t3 + (0.1 if br == "b" else 0.0)
    hanging_gong(m, 0, -0.17, fl + 0.06, gr, m["wood2"], m["bronze"], m["gold"], carved=m["gold"] if tier >= 3 else None)
    instrument_row(m, -0.2, 0.2, 0.14, fl + 0.12, 4 + (1 if tier >= 2 else 0), m["bronze"], m["wood2"])
    if tier >= 2:
        saron(m, -0.2, 0.3, fl + 0.07, 0.26, 6, m["red"] if tier >= 3 else m["wood"], m["bronze"])
        saron(m, 0.2, 0.3, fl + 0.07, 0.26, 6, m["red"] if tier >= 3 else m["wood"], m["bronze"])
    # kendang
    part("cyl", (0.27, 0.02, fl + 0.12), (0.12, 0.12, 0.24), "x", m["wood"], rot=(0, 90, 0), seg=12, taper=0.8)
    part("cyl", (0.39, 0.02, fl + 0.12), (0.1, 0.1, 0.012), "x", m["white"], rot=(0, 90, 0), seg=12)
    if br == "a":  # Kebyar: payung tedung & umbul-umbul emas di empat sudut
        for i in range(4):
            a = math.radians(45 + 90 * i)
            x, y = math.cos(a) * 0.66, math.sin(a) * 0.66
            part("cyl", (x, y, 0.5 + 0.05 * n), (0.025, 0.025, 0.8 + 0.1 * n), "x", m["wood2"], seg=6)
            cloth = dm("#e8c040", "fiber", rough=0.8) if i % 2 == 0 else m["white"]
            part("cone", (x, y, 0.9 + 0.1 * n), (0.26, 0.26, 0.1), "x", cloth, seg=10)
            part("cyl", (x, y, 0.87 + 0.1 * n), (0.25, 0.25, 0.07), "x", cloth, seg=10, taper=1.0)
            part("cyl", (x, y, 0.82 + 0.1 * n), (0.27, 0.27, 0.03), "x", m["red"], seg=10)
        if n >= 2:  # gender kedua sisi berlapis emas
            saron(m, 0.0, 0.42, fl + 0.07, 0.42, 9, m["gold"], m["bronze"])
    if br == "b":  # Gong Agung: gong kembar & kentongan, kain poleng
        hanging_gong(m, 0.0, 0.62, 0.12, 0.13 + 0.03 * n, m["wood2"], m["bronze"], m["gold"], carved=m["gold"] if n >= 2 else None)
        for sd in (-1, 1):
            part("cyl", (sd * 0.64, -0.2, 0.42), (0.11, 0.11, 0.6), "x", m["wood"], seg=8)
            part("box", (sd * 0.64, -0.14, 0.42), (0.04, 0.02, 0.36), "x", m["ijuk"])
        for k in range(8):   # kain poleng (kotak hitam-putih) di pagar depan
            part("box", (-0.35 + 0.1 * k, 0.4, 0.27), (0.1, 0.015, 0.1), "x", m["white"] if k % 2 == 0 else m["ijuk"])
    base = group("base")
    # kepala: surya Majapahit (cakram emas berjari) melayang di puncak atap, berputar pelan saat irama main
    hz = top + 0.78 + 0.06 * t3
    sr = 0.15 + 0.015 * t3 + (0.04 if br else 0.0)
    part("cyl", (0, 0, hz), (sr, sr, 0.035), "h", dm("#e8b83a", "none", rough=0.45), rot=(90, 0, 0), seg=16)
    for k in range(8):
        a = 2 * PI * k / 8
        part("cone", (math.cos(a) * sr * 0.75, 0, hz + math.sin(a) * sr * 0.75), (0.06, 0.025, 0.12), "h", eg,
             rot=(0, -math.degrees(a) + 90, 0), seg=4)
    part("sphere", (0, 0.02, hz), (sr * 0.55, 0.05, sr * 0.55), "h", eg, seg=12)
    part("cyl", (0, 0, hz - sr - 0.08), (0.02, 0.02, 0.14), "h", m["gold"], seg=6)
    head = group("head", pivot=(0, 0, top + 0.6), parent=base)
    mz = empty("muzzle", (0, 0, hz), parent=head)
    return [base, head, mz], hz


# ---------------------------------------------------------------- BAMBU RUNCING (jebakan)
def bambu(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    t3 = min(tier, 3)
    eg = energy_mat()
    yel = dm("#d8c040", "wood", rough=0.55)          # bambu kuning bertuah
    yel2 = dm("#a89028", "wood", rough=0.6)
    soil = dm("#6a5038", "stone", rough=0.95)
    vine = dm("#3f6a2a", "fiber", rough=0.85)
    bam, bam2 = (yel, yel2) if br == "a" else (m["bamboo"], m["bamboo2"])
    base_round(m, 0.92, 0.1, soil, m["stone2"] if tier >= 3 else dm("#4f3c2a", "stone", rough=0.95), eg, tier, seg=14)
    # gundukan tanah di tengah (lubang jebakan)
    part("cyl", (0, 0, 0.16), (0.62, 0.62, 0.08), "x", soil, seg=12, taper=0.85)
    # cincin tiang runcing miring keluar, dua lapis
    rings = [(0.36, 9 + 2 * t3, 0.5 + 0.06 * t3, 16)]
    if tier >= 2:
        rings.append((0.22, 6 + t3, 0.62 + 0.07 * t3, 9))
    if br == "b":
        rings.append((0.5, 12 + 3 * n, 0.4 + 0.05 * n, 26))
    for ri, (rad, cnt, ln, tilt) in enumerate(rings):
        for i in range(cnt):
            a = 2 * PI * i / cnt + ri * 0.3
            ll = ln * (0.85 + 0.25 * ((i * 7 + ri) % 3) / 2)
            ca, sa = math.cos(a), math.sin(a)
            tx, ty = -sa * tilt, ca * tilt                  # condong menjauh dari pusat
            tipm = eg if (br == "a" and i % 2 == 0) else m["white"] if tier >= 3 else bam2
            stake(ca * rad, sa * rad, 0.17, ll, tx, ty, bam if i % 2 == 0 else bam2, bam2, tipm)
    # ikatan tali ijuk melingkari lapis luar
    part("cyl", (0, 0, 0.3), (0.86, 0.86, 0.025), "x", m["rope"], seg=20)
    if tier >= 2:
        part("cyl", (0, 0, 0.42), (0.78, 0.78, 0.022), "x", m["rope"], seg=20)
    # garis energi di tanah
    part("cyl", (0, 0, 0.205), (0.44, 0.44, 0.012), "x", eg, seg=16)
    if tier >= 3 and br != "b":  # bendera merah putih di tiang bambu
        part("cyl", (0.52, -0.48, 0.65), (0.035, 0.035, 1.05), "x", m["bamboo"], seg=6)
        part("box", (0.62, -0.48, 1.06), (0.2, 0.012, 0.07), "x", m["red"])
        part("box", (0.62, -0.48, 0.99), (0.2, 0.012, 0.07), "x", m["white"])
    if br == "a":  # Ranjau: lubang berisi racun & batok kelapa
        for i in range(3 + n):
            a = 2 * PI * i / (3 + n) + 0.4
            part("cyl", (math.cos(a) * 0.66, math.sin(a) * 0.66, 0.135), (0.14, 0.14, 0.02), "x", m["poison"], seg=10)
            part("sphere", (math.cos(a) * 0.66, math.sin(a) * 0.66 + 0.1, 0.16), (0.09, 0.09, 0.06), "x", m["wood2"], seg=8)
    if br == "b":  # Pagar Duri: kuda-kuda silang & sulur berduri
        for i in range(4 + n):
            a = 2 * PI * i / (4 + n) + 0.2
            x, y = math.cos(a) * 0.72, math.sin(a) * 0.72
            for s in (-35, 35):
                part("cyl", (x, y, 0.3), (0.045, 0.045, 0.52), "x", bam2, rot=(0, s, math.degrees(a)), seg=6)
            for k in range(3):   # duri pada sulur, menancap di tiang silang
                part("cone", (x, y, 0.2 + 0.1 * k), (0.035, 0.035, 0.1), "x", vine, rot=(-math.sin(a) * 90, math.cos(a) * 90, 0), seg=4)
        part("cyl", (0, 0, 0.36), (1.0, 1.0, 0.04), "x", vine, seg=24)
    base = group("base")
    # kepala: berkas bambu tengah (simetris, tidak membidik) — tiang utama berikat kain
    hz = 0.2
    hh = 0.6 + 0.1 * t3 + (0.1 if br else 0)
    for k in range(5):
        a = 2 * PI * k / 5
        part("cyl", (math.cos(a) * 0.06, math.sin(a) * 0.06, hz + hh / 2), (0.07, 0.07, hh), "h", bam if k % 2 == 0 else bam2,
             rot=(math.sin(a) * 6, -math.cos(a) * 6, 0), seg=7)
        d = tilt_dir(math.sin(a) * 6, -math.cos(a) * 6)
        part("cone", (math.cos(a) * 0.06 + d[0] * (hh / 2 + 0.09), math.sin(a) * 0.06 + d[1] * (hh / 2 + 0.09), hz + hh / 2 + d[2] * (hh / 2 + 0.09)),
             (0.07, 0.07, 0.18), "h", eg if br else bam2, rot=(math.sin(a) * 6, -math.cos(a) * 6, 0), seg=7)
    part("cyl", (0, 0, hz + hh * 0.55), (0.24, 0.24, 0.05), "h", m["red"] if tier >= 3 else m["rope"], seg=12)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0, hz + hh * 0.5), parent=head)
    return [base, head, mz], hz + hh


KINDS = {"panah": panah, "meriam": meriam, "dukun": dukun, "pendekar": pendekar, "gamelan": gamelan, "bambu": bambu}


def build(key):
    kind, lv = key.split("_")
    br = lv[0] if lv[0] in "ab" else ""
    CUR.update(kind=kind, br=br, tier=int(lv[-1]) + (3 if br else 0))
    objs, h = KINDS[kind](lv)
    return dict(static=True, objs=objs, angles=(35, 215), target=(0, 0, 0.25 + 0.45 * min(h, 2.4)), dist=2.3 + 1.25 * min(h, 2.4))
