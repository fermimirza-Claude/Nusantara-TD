"""Menara HD: tower_<jenis>_<tingkat>, tingkat = 1,2,3 (dasar), a1,a2 (cabang A), b1,b2 (cabang B).
Objek FBX: "base" (badan) + "head" (berputar ke target, titik putar di platform) + "muzzle" (titik tembak).
Tapak ~0.86 m (1 petak), menghadap +Y."""
from ntd_lib import *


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


def flag(m, x, y, z, col, h=0.5):
    part("cyl", (x, y, z + h / 2), (0.02, 0.02, h), "x", m["wood2"], seg=6)
    part("box", (x + 0.08, y, z + h - 0.07), (0.15, 0.01, 0.1), "x", col)


# ---------------------------------------------------------------- PANAH
def panah(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    stone_base = tier >= 3
    plinth(m, stone=stone_base)
    H = 0.75 + 0.12 * min(tier, 3) + (0.25 if br == "b" else 0)
    mt = m["bamboo"] if (tier == 1 or br == "a") else m["wood"]
    if stone_base:
        part("cyl", (0, 0, 0.12 + (H * 0.45) / 2), (0.66, 0.66, H * 0.45), "x", m["stone"], taper=0.85, rot=(0, 0, 22.5), seg=8)
        posts(mt, 0.24, 0.12 + H * 0.45, H, w=0.07)
    else:
        posts(mt, 0.28, 0.1, H, w=0.065)
        for z in (0.35, 0.6):  # palang silang
            part("box", (0, 0.2, z), (0.42, 0.03, 0.03), "x", m["rope"] if tier == 1 else m["wood2"])
            part("box", (0.2, 0, z), (0.03, 0.42, 0.03), "x", m["rope"] if tier == 1 else m["wood2"])
    deck(m["wood2"] if tier > 1 else m["bamboo2"], H, 0.62, rail=mt)
    if tier >= 2:  # atap di atas tiang pojok
        posts(mt, 0.36, H, H + 0.5, w=0.04)
        roof(m["tile"] if tier >= 3 else m["thatch"], H + 0.5, 0.48, 0.32, tiers=2 if tier >= 3 else 1, top=m["gold"] if tier >= 3 else None)
    if br == "a":  # sumpit beracun: guci racun bercahaya
        for i in range(2 + n):
            a = 2 * PI * i / (2 + n) + 0.4
            part("sphere", (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.22), (0.16, 0.16, 0.2), "x", m["wood2"], seg=12)
            part("cyl", (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.33), (0.08, 0.08, 0.04), "x", m["poison"], seg=10)
        part("cone", (0, 0, H + 0.95 + 0.1 * n), (0.12, 0.12, 0.2), "x", m["poison"], seg=8)
    if br == "b":  # pemanah garuda: patung garuda emas di puncak
        zt = H + 1.12
        part("sphere", (0, 0, zt), (0.14, 0.12, 0.18), "x", m["gold"], seg=12)
        part("cone", (0, 0.08, zt + 0.06), (0.05, 0.05, 0.1), "x", m["gold"], rot=(-90, 0, 0), seg=6)
        for sd in (1, -1):
            for k in range(3 + n):
                part("cone", (sd * (0.08 + 0.05 * k), -0.02, zt + 0.06 + 0.03 * k), (0.07, 0.015, 0.22 + 0.04 * n), "x", m["gold"], rot=(0, sd * (55 + 10 * k), 0), seg=4)
    base = group("base")
    # kepala: busur besar (ballista) di atas poros
    hz = H + 0.03
    part("cyl", (0, 0, hz + 0.04), (0.16, 0.16, 0.08), "h", m["wood2"], seg=10)
    part("box", (0, 0.05, hz + 0.14), (0.06, 0.42, 0.06), "h", m["wood"])
    bowm = m["gold"] if br == "b" else (m["bamboo2"] if br == "a" else m["wood"])
    span = 0.46 + (0.12 if br == "b" else 0) + 0.04 * min(tier, 3)
    for k in range(7):
        t = (k - 3) / 3
        part("box", (span / 2 * t, 0.2 - 0.07 * t * t, hz + 0.14), (span / 6.5, 0.035, 0.035), "h", bowm, rot=(0, 0, -30 * t))
    part("cyl", (0, 0.13, hz + 0.14), (0.006, 0.006, span * 0.98), "h", m["white"], rot=(0, 90, 0), seg=4)
    if br == "a":  # sumpit panjang
        part("cyl", (0, 0.18, hz + 0.22), (0.04, 0.04, 0.6), "h", m["bamboo"], rot=(-90, 0, 0), seg=8)
    else:
        part("cyl", (0, 0.12, hz + 0.16), (0.018, 0.018, 0.4), "h", m["wood2"], rot=(-90, 0, 0), seg=6)
        part("cone", (0, 0.33, hz + 0.16), (0.04, 0.04, 0.07), "h", m["iron"], rot=(-90, 0, 0), seg=6)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0.4, hz + 0.16), parent=head)
    return [base, head, mz], H


# ---------------------------------------------------------------- MERIAM
def meriam(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    plinth(m, r=0.9)
    wall = 0.22 + 0.08 * min(tier, 3)
    part("cyl", (0, 0, 0.12 + wall / 2), (0.82, 0.82, wall), "x", m["stone"] if tier >= 2 else m["stone2"], rot=(0, 0, 22.5), seg=8)
    if tier >= 3:  # benteng bergerigi
        for i in range(8):
            a = math.radians(22.5 + 45 * i)
            part("box", (math.cos(a) * 0.37, math.sin(a) * 0.37, 0.12 + wall + 0.06), (0.14, 0.14, 0.12), "x", m["stone"], rot=(0, 0, math.degrees(a)))
    else:
        for i in range(7):  # karung pasir / batu
            a = 2 * PI * i / 7
            part("sphere", (math.cos(a) * 0.37, math.sin(a) * 0.37, 0.12 + wall + 0.03), (0.17, 0.12, 0.09), "x", m["stone2"] if tier == 1 else m["rope"], rot=(0, 0, math.degrees(a)), seg=8)
    if br == "a":
        for k in range(n):
            flag(m, 0.32 - 0.64 * k, -0.3, 0.12 + wall + 0.1, m["red"], h=0.6)
    if br == "b":  # anglo api
        for i in range(n + 1):
            a = 2 * PI * i / (n + 1) + 0.8
            x, y = math.cos(a) * 0.32, math.sin(a) * 0.32
            part("cyl", (x, y, 0.12 + wall + 0.08), (0.12, 0.12, 0.1), "x", m["iron"], taper=1.3, seg=10)
            part("cone", (x, y, 0.12 + wall + 0.18), (0.1, 0.1, 0.18), "x", m["fire"], seg=8)
    base = group("base")
    hz = 0.12 + wall
    if br == "b":  # pelontar api (ketapel besar)
        part("box", (0, -0.05, hz + 0.06), (0.36, 0.36, 0.08), "h", m["wood2"])
        mirror("box", (0.14, -0.05, hz + 0.25), (0.05, 0.05, 0.34), "h", m["wood"], sided=False)
        part("cyl", (0, -0.05, hz + 0.38), (0.035, 0.035, 0.34), "h", m["iron"], rot=(0, 90, 0), seg=8)
        part("box", (0, 0.05, hz + 0.5), (0.05, 0.6, 0.05), "h", m["wood"], rot=(28, 0, 0))
        part("sphere", (0, -0.2, hz + 0.38), (0.12, 0.12, 0.08), "h", m["iron"], seg=8)
        part("sphere", (0, 0.32, hz + 0.68), (0.14 + 0.03 * n, 0.14 + 0.03 * n, 0.14 + 0.03 * n), "h", m["fire"], seg=12)
        part("sphere", (0, 0.32, hz + 0.68), (0.09, 0.09, 0.09), "h", m["ember"], seg=10)
        mzp = (0, 0.34, hz + 0.72)
    else:
        big = 1.0 + 0.12 * min(tier, 3) + (0.25 if br == "a" else 0) + 0.1 * (n if br == "a" else 0)
        part("box", (0, -0.04, hz + 0.07), (0.3, 0.38, 0.1), "h", m["wood2"])
        mirror("cyl", (0.17, -0.04, hz + 0.1), (0.2, 0.2, 0.04), "h", m["wood"], rot=(0, 90, 0), sided=False, seg=12)
        L = 0.5 * big
        bm = m["bronze"] if tier >= 2 else m["iron"]
        part("cyl", (0, 0.06, hz + 0.2), (0.15 * big, 0.15 * big, L), "h", bm, taper=0.75, rot=(-95, 0, 0), seg=14)
        part("sphere", (0, 0.06 - L / 2, hz + 0.21), (0.17 * big, 0.17 * big, 0.17 * big), "h", bm, seg=12)
        for k in range(3 if tier >= 3 else 1):
            part("cyl", (0, 0.06 - L * 0.3 + k * L * 0.3, hz + 0.2 + k * 0.012), (0.17 * big, 0.17 * big, 0.03), "h", m["gold"] if tier >= 3 else m["iron"], rot=(-95, 0, 0), seg=14)
        part("cyl", (0, 0.06 + L / 2, hz + 0.24), (0.13 * big, 0.13 * big, 0.05), "h", m["gold"] if tier >= 2 else bm, rot=(-95, 0, 0), seg=14)
        if br == "a":  # kepalan tangan Si Jagur di pangkal
            part("sphere", (0, 0.06 - L / 2 - 0.12 * big, hz + 0.22), (0.15 * big, 0.12 * big, 0.12 * big), "h", m["bronze"], seg=12)
            part("cyl", (0, 0.06 - L / 2 - 0.2 * big, hz + 0.25), (0.04 * big, 0.04 * big, 0.1 * big), "h", m["bronze"], rot=(-60, 0, 0), seg=8)
        mzp = (0, 0.06 + L / 2 + 0.03, hz + 0.25)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", mzp, parent=head)
    return [base, head, mz], hz


# ---------------------------------------------------------------- DUKUN
def dukun(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    plinth(m, stone=tier >= 3)
    st = 0.32 + 0.06 * min(tier, 3)       # tiang rumah panggung
    posts(m["wood2"], 0.24, 0.1, st, w=0.06)
    size = 0.5 + 0.06 * min(tier, 3)
    deck(m["wood2"], st, size + 0.1, rail=m["wood"] if tier >= 2 else None)
    wallc = m["bamboo"] if tier == 1 else m["wood"]
    part("box", (0, 0, st + 0.2), (size, size * 0.85, 0.36), "x", wallc)
    part("box", (0, size * 0.43, st + 0.17), (0.14, 0.02, 0.26), "x", m["ijuk"])   # pintu
    rc = m["ijuk"] if tier < 3 else m["thatch"]
    part("box", (0, 0, st + 0.42), (size + 0.08, size, 0.06), "x", rc)
    part("cone", (0, 0, st + 0.42), (size * 1.25, size * 1.15, 0.5 + 0.06 * min(tier, 3)), "x", rc, rot=(0, 0, 45), seg=4)
    if tier >= 3:  # ujung atap bertanduk
        mirror("cone", (size * 0.48, 0, st + 0.78), (0.06, 0.06, 0.28), "x", m["wood2"], rot=(0, 40, 0), sided=False, seg=6)
    if tier >= 2:  # patung totem
        for sd in (1, -1):
            part("cyl", (sd * 0.36, 0.3, 0.3), (0.08, 0.08, 0.4), "x", m["wood"], seg=8)
            part("sphere", (sd * 0.36, 0.3, 0.52), (0.11, 0.1, 0.12), "x", m["wood2"], seg=8)
            part("sphere", (sd * 0.36, 0.35, 0.53), (0.03, 0.02, 0.02), "x", m["purple"] if not br else (m["bolt"] if br == "a" else m["frost"]), seg=6)
    cry = m["purple"] if not br else (m["bolt"] if br == "a" else m["frost"])
    if br:
        for i in range(3 + 2 * n):
            a = 2 * PI * i / (3 + 2 * n)
            part("cone", (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.12), (0.08, 0.08, 0.2 + 0.08 * (i % 2) + 0.04 * n), "x", cry, rot=(math.sin(a) * 12, -math.cos(a) * 12, 0), seg=5)
    if br == "a":  # penangkal petir
        part("cyl", (0, 0, st + 0.95), (0.02, 0.02, 0.5), "x", m["iron"], seg=6)
    base = group("base")
    hz = st + 0.95 + (0.25 if br == "a" else 0.0)
    part("sphere", (0, 0, hz + 0.12), (0.18 + 0.02 * min(tier, 3), 0.18 + 0.02 * min(tier, 3), 0.18 + 0.02 * min(tier, 3)), "h", cry, seg=14)
    for k in range(3):  # cincin mantra mengitari bola
        part("cyl", (0, 0, hz + 0.12), (0.3 + 0.05 * k, 0.3 + 0.05 * k, 0.012), "h", m["gold"], rot=(30 * k - 30, 20 * k, 0), seg=20)
    head = group("head", pivot=(0, 0, hz), parent=base)
    mz = empty("muzzle", (0, 0.12, hz + 0.12), parent=head)
    return [base, head, mz], hz


# ---------------------------------------------------------------- PENDEKAR (padepokan)
def pendekar(lv):
    m = M()
    br = lv[0] if lv[0] in "ab" else ""
    n = int(lv[-1])
    tier = n if not br else 3 + n
    plinth(m, r=0.92, stone=tier >= 2)
    if tier == 1:  # pagar bambu & gubuk
        for i in range(12):
            a = 2 * PI * i / 12
            if abs(math.sin(a) - 1) < 0.3:
                continue
            part("cyl", (math.cos(a) * 0.4, math.sin(a) * 0.4, 0.3), (0.05, 0.05, 0.36), "x", m["bamboo"], seg=6)
        posts(m["bamboo"], 0.2, 0.12, 0.55)
        roof(m["thatch"], 0.55, 0.36, 0.3)
    else:  # pendopo terbuka beratap joglo
        posts(m["wood"], 0.3, 0.14, 0.62 + 0.06 * min(tier, 3), w=0.06)
        part("box", (0, 0, 0.16), (0.62, 0.62, 0.05), "x", m["wood2"])
        roof(m["tile"] if tier >= 3 else m["thatch"], 0.62 + 0.06 * min(tier, 3), 0.5, 0.36, tiers=2 if tier >= 3 else 1, top=m["gold"] if tier >= 3 else None)
    # gapura depan
    for sd in (1, -1):
        part("box", (sd * 0.22, 0.42, 0.35), (0.08, 0.08, 0.5 + 0.08 * min(tier, 3)), "x", m["stone2"] if tier >= 2 else m["wood2"])
        part("cone", (sd * 0.22, 0.42, 0.62 + 0.08 * min(tier, 3)), (0.12, 0.12, 0.14), "x", m["stone2"] if tier >= 2 else m["wood2"], rot=(0, 0, 45), seg=4)
    if tier >= 3:  # gong
        part("cyl", (-0.33, -0.3, 0.45), (0.24, 0.24, 0.04), "x", m["bronze"], rot=(90, 0, 0), seg=16)
        part("sphere", (-0.33, -0.28, 0.45), (0.07, 0.04, 0.07), "x", m["gold"], seg=10)
        part("box", (-0.33, -0.3, 0.6), (0.3, 0.03, 0.03), "x", m["wood2"])
        for sd in (-0.18, -0.48):
            part("box", (sd, -0.3, 0.4), (0.03, 0.03, 0.42), "x", m["wood2"])
    if br == "a":  # jawara: panji merah & rak golok
        for k in range(n + 1):
            flag(m, 0.36 - 0.72 * k / max(1, n), -0.36, 0.14, m["red"], h=0.75)
        part("box", (0.36, 0.0, 0.3), (0.04, 0.3, 0.04), "x", m["wood2"])
        for k in range(3):
            part("box", (0.38, -0.1 + 0.1 * k, 0.24), (0.012, 0.03, 0.16), "x", m["iron"])
    if br == "b":  # bambu runcing mengelilingi
        for i in range(10 + 4 * n):
            a = 2 * PI * i / (10 + 4 * n)
            if abs(math.sin(a) - 1) < 0.25:
                continue
            part("cyl", (math.cos(a) * 0.44, math.sin(a) * 0.44, 0.3), (0.04, 0.04, 0.36 + 0.08 * (i % 2)), "x", m["bamboo"], rot=(math.sin(a) * 14, -math.cos(a) * 14, 0), seg=6)
            part("cone", (math.cos(a) * 0.48, math.sin(a) * 0.48, 0.52 + 0.04 * (i % 2)), (0.04, 0.04, 0.1), "x", m["bamboo2"], rot=(math.sin(a) * 14, -math.cos(a) * 14, 0), seg=6)
    base = group("base")
    hz = 0.2
    part("cyl", (0, 0, hz + 0.01), (0.2, 0.2, 0.02), "h", m["gold"] if tier >= 3 else m["wood"], seg=12)   # titik kumpul (tidak berputar berarti)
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
    plinth(m, stone=tier >= 2)
    t3 = min(tier, 3)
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
    plinth(m, r=0.9, stone=tier >= 3)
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
    return dict(static=True, objs=objs, angles=(35, 215), target=(0, 0, 0.5 + 0.25 * min(h, 1.6)), dist=2.4 + 0.5 * min(h, 1.6))
