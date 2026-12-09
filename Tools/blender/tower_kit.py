"""Perkakas bentuk menara HD: atap pelana melengkung (gonjong / tongkonan), dinding bata/batu berlapis,
tapak per jenis, ornamen (gorga, tameng talawang, tanduk kerbau, garuda), boneka latihan, dll.
Semua bagian masuk ke ntd_lib._parts (digabung oleh group())."""
from ntd_lib import *
import ntd_lib


def mesh_part(verts, faces, m, bone="x", smooth=True, name="m"):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(m)
    ob.vertex_groups.new(name=bone).add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    ntd_lib._parts.append(ob)
    return ob


def saddle(c, L, W, h, sweep, m, axis="x", n=22, k=5, thick=0.035, horn=0.18, droop=0.85, bone="x", ang=0.0, pw=3):
    """Atap pelana melengkung: bubungan naik tajam di kedua ujung (gonjong Minang / tongkonan Toraja).
    c = titik tengah bawah bubungan, L = panjang (sumbu `axis`), W = lebar, h = tinggi bubungan di tengah
    di atas lisplang, sweep = kenaikan ekstra di ujung, horn = perpanjangan ujung (pecahan L)."""
    cx, cy, cz = c
    verts, faces = [], []
    for layer in (0, 1):
        for i in range(n + 1):
            u = -1 + 2 * i / n
            au = abs(u)
            ridge = h + sweep * au ** pw
            ext = 1 + horn * au ** 4
            for j in range(k + 1):
                v = -1 + 2 * j / k
                av = abs(v)
                # ujung atap meruncing: bubungan naik, lisplang tetap rendah -> gonjong/tanduk lancip
                z = ridge - av ** 1.15 * (h * droop + sweep * au ** pw * 0.8) - (thick if layer else 0)
                x = u * L / 2 * ext
                y = v * W / 2 * (1 - 0.5 * au ** 3)
                if axis == "y":
                    x, y = -y, x
                ca, sa = math.cos(ang), math.sin(ang)
                verts.append((cx + x * ca - y * sa, cy + x * sa + y * ca, cz + z))
    row = k + 1
    off = (n + 1) * row
    for i in range(n):
        for j in range(k):
            a, b, c2, d = i * row + j, (i + 1) * row + j, (i + 1) * row + j + 1, i * row + j + 1
            faces.append((a, b, c2, d))
            faces.append((off + d, off + c2, off + b, off + a))
    # tepi (ketebalan) sepanjang lisplang & ujung
    for i in range(n):
        for j in (0, k):
            a, b = i * row + j, (i + 1) * row + j
            faces.append((a, off + a, off + b, b) if j == 0 else (b, off + b, off + a, a))
    for i in (0, n):
        for j in range(k):
            a, b = i * row + j, i * row + j + 1
            faces.append((b, off + b, off + a, a) if i == 0 else (a, off + a, off + b, b))
    return mesh_part(verts, faces, m, bone, name="atap")


def gonjong_roof(c, L, W, h, sweep, m, ridge_m, axis="x", finial=None, horns=2, bone="x", ang=0.0, droop=0.85, pw=3):
    """Atap gonjong: pelana utama + (opsional) pelana silang lebih kecil -> 4 tanduk. Ujung diberi finial runcing."""
    saddle(c, L, W, h, sweep, m, axis=axis, bone=bone, ang=ang, droop=droop, pw=pw)
    # bubungan (kayu/ijuk tebal) mengikuti lengkung
    n = 12
    for i in range(n):
        u0, u1 = -1 + 2 * i / n, -1 + 2 * (i + 1) / n
        um = (u0 + u1) / 2
        z = h + sweep * abs(um) ** pw
        x = um * L / 2 * (1 + 0.18 * abs(um) ** 4)
        slope = pw * sweep * abs(um) ** (pw - 1) / (L / 2) * (1 if um > 0 else -1)
        seglen = L / n * math.sqrt(1 + slope * slope)
        tilt = math.degrees(math.atan(slope))
        px, py = (x, 0) if axis == "x" else (0, x)
        part("box", (c[0] + px, c[1] + py, c[2] + z + 0.02), (seglen * 1.05, 0.05, 0.05) if axis == "x" else (0.05, seglen * 1.05, 0.05),
             bone, ridge_m, rot=(0, -tilt, 0) if axis == "x" else (tilt, 0, 0))
    if finial:
        for s in (-1, 1):
            x = s * L / 2 * 1.18
            z = h + sweep + 0.05
            p = (c[0] + x, c[1], c[2] + z) if axis == "x" else (c[0], c[1] + x, c[2] + z)
            part("cone", p, (0.05, 0.05, 0.2), bone, finial, rot=(0, s * 25, 0) if axis == "x" else (-s * 25, 0, 0), seg=6)
            part("sphere", (p[0], p[1], p[2] - 0.09), (0.07, 0.07, 0.05), bone, finial, seg=8)
    if horns >= 4:
        saddle((c[0], c[1], c[2] - h * 0.12), W * 1.15, L * 0.55, h * 0.85, sweep * 0.8, m, axis="y" if axis == "x" else "x", bone=bone)
        if finial:
            for s in (-1, 1):
                x = s * W * 1.15 / 2 * 1.18
                z = h * 0.85 + sweep * 0.8 + 0.05 - h * 0.12
                p = (c[0], c[1] + x, c[2] + z) if axis == "x" else (c[0] + x, c[1], c[2] + z)
                part("cone", p, (0.045, 0.045, 0.18), bone, finial, rot=(-s * 25, 0, 0) if axis == "x" else (0, s * 25, 0), seg=6)


# ---------------------------------------------------------------- tapak (bentuk berbeda per jenis menara)
def base_square(m, s, h, top, edge, eg, tier, umpak=True):
    """Tapak persegi dua undak + garis energi persegi."""
    part("box", (0, 0, h / 2), (s, s, h), "x", edge)
    part("box", (0, 0, h + 0.02), (s * 0.9, s * 0.9, 0.04), "x", top)
    part("box", (0, 0, h * 0.7), (s * 1.012, s * 1.012, 0.022), "x", eg)
    if tier >= 2:
        for k in range(4):   # batu sudut berukir
            a = math.radians(45 + 90 * k)
            d = s * 0.5 * 1.414 * 0.88
            part("box", (math.cos(a) * d, math.sin(a) * d, h + 0.06), (0.1, 0.1, 0.1), "x", edge, rot=(0, 0, 45))
            if tier >= 3:
                part("sphere", (math.cos(a) * d, math.sin(a) * d, h + 0.14), (0.06, 0.06, 0.06), "x", eg, seg=8)
    if tier >= 4:   # cabang: pelita energi melayang di empat sudut (bukan cincin)
        for k in range(4):
            a = math.radians(45 + 90 * k)
            d = s * 0.5 * 1.414 * 0.95
            part("sphere", (math.cos(a) * d, math.sin(a) * d, h + 0.34), (0.07, 0.07, 0.09), "x", eg, seg=10)
            part("cone", (math.cos(a) * d, math.sin(a) * d, h + 0.24), (0.05, 0.05, 0.1), "x", eg, rot=(180, 0, 0), seg=6)


def base_round(m, r, h, top, edge, eg, tier, seg=24):
    part("cyl", (0, 0, h / 2), (r, r, h), "x", edge, seg=seg)
    part("cyl", (0, 0, h + 0.015), (r * 0.92, r * 0.92, 0.03), "x", top, seg=seg)
    part("cyl", (0, 0, h * 0.7), (r * 1.012, r * 1.012, 0.022), "x", eg, seg=seg)
    if tier >= 3:
        for k in range(6):
            a = 2 * PI * k / 6 + 0.26
            part("sphere", (math.cos(a) * r * 0.5, math.sin(a) * r * 0.5, h * 0.7), (0.05, 0.03, 0.05), "x", eg, seg=8)
    if tier >= 4:
        import towers
        towers.annulus(0.42, 0.5, 0.53, eg)
        towers.annulus(0.58, 0.53, 0.545, eg)


def base_rocks(m, r, h, rock, rock2, moss, eg, tier, seed=3):
    """Tapak batu alam tak beraturan + akar (untuk pondok dukun)."""
    import random
    rnd = random.Random(seed)
    part("cyl", (0, 0, h * 0.4), (r * 0.95, r * 0.95, h * 0.8), "x", rock2, seg=10, taper=0.9)
    for k in range(11):
        a = 2 * PI * k / 11 + rnd.uniform(-0.15, 0.15)
        rr = r * rnd.uniform(0.38, 0.5)
        s = rnd.uniform(0.2, 0.32)
        part("sphere", (math.cos(a) * rr, math.sin(a) * rr, h * 0.55), (s, s * 0.85, s * 0.6), "x", rock if k % 3 else rock2,
             rot=(rnd.uniform(-15, 15), rnd.uniform(-15, 15), math.degrees(a)), seg=7, smooth=False)
        if k % 2 == 0:
            part("sphere", (math.cos(a) * rr * 0.92, math.sin(a) * rr * 0.92, h * 0.55 + s * 0.26), (s * 0.7, s * 0.6, 0.04), "x", moss, seg=7)
    part("cyl", (0, 0, h + 0.01), (r * 0.82, r * 0.82, 0.03), "x", rock, seg=10)
    part("cyl", (0, 0, h * 0.62), (r * 1.0, r * 1.0, 0.02), "x", eg, seg=10)


def roots(m, r, z, col, n=6, seed=5):
    import random
    rnd = random.Random(seed)
    for k in range(n):
        a = 2 * PI * k / n + rnd.uniform(-0.2, 0.2)
        pts = [(math.cos(a) * r * f, math.sin(a) * r * f, z + 0.25 * (1 - f) ** 1.5 + 0.02) for f in (0.15, 0.45, 0.75, 1.0)]
        tube(pts, 0.035, "x", col, res=5, taper=(1.0, 0.4))


# ---------------------------------------------------------------- ornamen
def gorga(x, y, z, w, hgt, cols, face="+y", n=6, bone="x"):
    """Panel ukir gorga Batak: segitiga bergantian merah/putih/hitam di permukaan dinding."""
    for i in range(n):
        t = (i + 0.5) / n
        px = x - w / 2 + w * t
        up = i % 2 == 0
        mcol = cols[i % len(cols)]
        rot = (90, 0, 0) if face in ("+y", "-y") else (0, 90, 90)
        pos = (px, y, z) if face in ("+y", "-y") else (x, y - w / 2 + w * t, z)
        part("cone", pos, (w / n * 1.05, w / n * 1.05, hgt), bone, mcol, rot=(rot[0] + (0 if up else 180), rot[1], rot[2]), seg=3)


def talawang(x, y, z, s, body, paint, dark, face_ang=0, bone="x"):
    """Tameng Dayak (talawang): lonjong panjang dengan motif wajah sederhana."""
    part("box", (x, y, z), (0.16 * s, 0.03, 0.5 * s), bone, body, rot=(0, 0, face_ang))
    ca, sa = math.cos(math.radians(face_ang)), math.sin(math.radians(face_ang))
    ox, oy = -sa * 0.018, ca * 0.018
    for dz, w in ((0.12, 0.1), (-0.12, 0.1)):
        part("sphere", (x + ox, y + oy, z + dz * s), (w * s, 0.012, 0.07 * s), bone, paint, rot=(0, 0, face_ang), seg=8)
    for sd in (-1, 1):
        part("sphere", (x + ox + ca * sd * 0.035 * s, y + oy + sa * sd * 0.035 * s, z + 0.02 * s), (0.03 * s, 0.014, 0.03 * s), bone, dark, seg=6)


def buffalo_horns(x, y, z, s, horn, bone="x"):
    """Tanduk kerbau melengkung (lambang status tongkonan/rumah adat)."""
    for sd in (-1, 1):
        pts = [(x + sd * 0.04 * s, y, z), (x + sd * 0.16 * s, y + 0.02, z + 0.04 * s), (x + sd * 0.25 * s, y + 0.02, z + 0.14 * s), (x + sd * 0.24 * s, y, z + 0.24 * s)]
        tube(pts, 0.035 * s, bone, horn, res=6, taper=(1.0, 0.15))
    part("box", (x, y, z), (0.12 * s, 0.06 * s, 0.07 * s), bone, horn)


def garuda(x, y, z, s, gold, dark, eye, bone="x", n=4):
    """Patung Garuda bersayap terbentang (menghadap +Y)."""
    part("capsule", (x, y, z), (0.16 * s, 0.14 * s, 0.32 * s), bone, gold, seg=10)                 # badan
    part("sphere", (x, y + 0.04 * s, z + 0.24 * s), (0.13 * s, 0.13 * s, 0.14 * s), bone, gold, seg=10)  # kepala
    part("cone", (x, y + 0.14 * s, z + 0.22 * s), (0.05 * s, 0.05 * s, 0.12 * s), bone, dark, rot=(-100, 0, 0), seg=6)  # paruh
    for sd in (-1, 1):
        part("sphere", (x + sd * 0.045 * s, y + 0.1 * s, z + 0.27 * s), (0.03 * s, 0.02 * s, 0.03 * s), bone, eye, seg=6)
        for k in range(n):   # bulu sayap bertingkat
            ln = (0.34 + 0.05 * k) * s
            a = 20 + 14 * k
            part("box", (x + sd * (0.1 + 0.08 * k) * s, y - 0.02 * s, z + (0.06 + 0.05 * k) * s), (ln, 0.03 * s, 0.07 * s), bone, gold,
                 rot=(0, -sd * a, 0))
        part("cone", (x + sd * 0.05 * s, y - 0.06 * s, z - 0.2 * s), (0.08 * s, 0.03 * s, 0.22 * s), bone, gold, rot=(180, sd * 15, 0), seg=4)  # ekor
    part("cone", (x, y + 0.02 * s, z + 0.4 * s), (0.08 * s, 0.05 * s, 0.16 * s), bone, gold, seg=5)  # jambul mahkota


def dummy(x, y, z, s, wood, straw, cloth, bone="x", ang=0):
    """Boneka latihan silat: tiang + badan jerami + lengan palang."""
    part("cyl", (x, y, z + 0.2 * s), (0.04 * s, 0.04 * s, 0.4 * s), bone, wood, seg=6)
    part("capsule", (x, y, z + 0.38 * s), (0.13 * s, 0.11 * s, 0.24 * s), bone, straw, seg=8)
    part("sphere", (x, y, z + 0.56 * s), (0.1 * s, 0.1 * s, 0.1 * s), bone, straw, seg=8)
    part("box", (x, y, z + 0.44 * s), (0.36 * s, 0.035 * s, 0.035 * s), bone, wood, rot=(0, 0, ang))
    part("box", (x, y, z + 0.32 * s), (0.15 * s, 0.13 * s, 0.05 * s), bone, cloth, rot=(0, 0, ang))


def weapon_rack(x, y, z, wood, blade, n=4, bone="x", ang=0):
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    for sd in (-1, 1):
        part("box", (x + ca * sd * 0.13, y + sa * sd * 0.13, z + 0.16), (0.03, 0.03, 0.32), bone, wood)
    part("box", (x, y, z + 0.28), (0.3, 0.03, 0.03), bone, wood, rot=(0, 0, ang))
    part("box", (x, y, z + 0.06), (0.3, 0.03, 0.03), bone, wood, rot=(0, 0, ang))
    for i in range(n):
        t = -0.1 + 0.2 * i / max(1, n - 1)
        part("box", (x + ca * t, y + sa * t, z + 0.2), (0.015, 0.035, 0.3), bone, blade, rot=(0, 0, ang))


def candi_bentar(x, y, z, s, brick, stone, gold, eg, bone="x"):
    """Gapura candi bentar (gerbang terbelah Bali/Majapahit) menghadap +Y, dua belahan bertingkat."""
    for sd in (-1, 1):
        cx = x + sd * 0.2 * s
        for k in range(5):
            w = (0.22 - 0.03 * k) * s
            hh = 0.13 * s
            zz = z + hh / 2 + k * hh
            part("box", (cx + sd * 0.015 * k * s, y, zz), (w, 0.2 * s - 0.02 * k * s, hh * 0.98), bone, brick if k % 2 == 0 else stone)
            part("box", (cx + sd * 0.015 * k * s, y, zz + hh * 0.5), (w * 1.08, 0.22 * s - 0.02 * k * s, 0.02 * s), bone, stone)
        part("cone", (cx + sd * 0.08 * s, y, z + 5 * 0.13 * s + 0.06 * s), (0.08 * s, 0.08 * s, 0.14 * s), bone, gold, seg=6)
        part("box", (cx - sd * 0.1 * s, y + 0.105 * s, z + 0.3 * s), (0.012, 0.004, 0.36 * s), bone, eg)   # garis energi sisi dalam


def flag(m, x, y, z, col, h=0.5, col2=None, w=0.17):
    part("cyl", (x, y, z + h / 2), (0.02, 0.02, h), "x", m["wood2"], seg=6)
    if col2 is None:
        part("box", (x + w / 2 + 0.01, y, z + h - 0.07), (w, 0.01, 0.11), "x", col)
    else:   # dua warna (merah-putih)
        part("box", (x + w / 2 + 0.01, y, z + h - 0.045), (w, 0.01, 0.055), "x", col)
        part("box", (x + w / 2 + 0.01, y, z + h - 0.1), (w, 0.01, 0.055), "x", col2)


def umbul(x, y, z, h, pole, cloth, bone="x"):
    """Umbul-umbul: tiang bambu melengkung dengan kain panjang menjuntai."""
    pts = [(x, y, z), (x, y, z + h * 0.6), (x + 0.04, y, z + h * 0.9), (x + 0.12, y, z + h)]
    tube(pts, 0.016, bone, pole, res=5)
    part("box", (x + 0.025, y, z + h * 0.62), (0.05, 0.008, h * 0.55), bone, cloth)


def barrels(x, y, z, wood, band, n=2, bone="x"):
    for i in range(n):
        px = x + (i - (n - 1) / 2) * 0.13
        part("cyl", (px, y, z + 0.08), (0.11, 0.11, 0.16), bone, wood, seg=10, taper=0.92)
        for dz in (0.03, 0.13):
            part("cyl", (px, y, z + dz), (0.115, 0.115, 0.012), bone, band, seg=10)


def ball_pile(x, y, z, ball, bone="x"):
    for i, (dx, dy, dz) in enumerate(((-0.05, -0.05, 0), (0.05, -0.05, 0), (-0.05, 0.05, 0), (0.05, 0.05, 0), (0, 0, 0.07))):
        part("sphere", (x + dx, y + dy, z + 0.05 + dz), (0.1, 0.1, 0.1), bone, ball, seg=8)


def stone_courses(r0, r1, z0, z1, rows, stone, stone2, mortar, seg=12, bone="x"):
    """Dinding batu berlapis (bastion bundar) dengan baris blok yang selang-seling — tampilan HD."""
    for k in range(rows):
        za, zb = z0 + (z1 - z0) * k / rows, z0 + (z1 - z0) * (k + 1) / rows
        ra = r0 + (r1 - r0) * (k + 0.5) / rows
        hh = (zb - za) * 0.92
        for i in range(seg):
            a = 2 * PI * (i + 0.5 * (k % 2)) / seg
            w = 2 * PI * ra / seg * 0.94
            part("box", (math.cos(a) * ra / 2, math.sin(a) * ra / 2, (za + zb) / 2), (0.09, w / 2, hh), bone,
                 stone if (i + k) % 3 else stone2, rot=(0, 0, math.degrees(a)))
    part("cyl", (0, 0, (z0 + z1) / 2), (r0 * 0.97, r0 * 0.97, z1 - z0), bone, mortar, seg=seg * 2, taper=r1 / r0)


def beam(p0, p1, w, m, bone="x", d=None):
    """Balok persegi dari p0 ke p1 (penyangga silang, tangga, kasau)."""
    dx, dy, dz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
    ln = math.sqrt(dx * dx + dy * dy + dz * dz)
    a = math.asin(max(-1.0, min(1.0, -dy / ln)))
    b = math.atan2(dx, dz)
    part("box", ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, (p0[2] + p1[2]) / 2), (w, d or w, ln), bone, m,
         rot=(math.degrees(a), math.degrees(b), 0))


def x_brace(c, half, z0, z1, w, m, faces=(0, 1, 2, 3)):
    """Penyangga silang (X) di sisi-sisi menara persegi berpusat c dengan setengah lebar `half`."""
    for f in faces:
        for s in (-1, 1):
            if f in (0, 1):
                y = c[1] + (half if f == 0 else -half)
                beam((c[0] - half * s, y, z0), (c[0] + half * s, y, z1), w, m)
            else:
                x = c[0] + (half if f == 2 else -half)
                beam((x, c[1] - half * s, z0), (x, c[1] + half * s, z1), w, m)


def ladder(x, y, z0, z1, rail, rung, ang=0):
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    for sd in (-1, 1):
        beam((x + ca * sd * 0.07, y + sa * sd * 0.07, z0), (x + ca * sd * 0.07, y + sa * sd * 0.07, z1), 0.025, rail)
    k = int((z1 - z0) / 0.09)
    for i in range(1, k):
        part("box", (x, y, z0 + (z1 - z0) * i / k), (0.15, 0.018, 0.018), "x", rung, rot=(0, 0, ang))


def plank_deck(z, s, wood, wood2, n=7, rail=None, post=None, th=0.045):
    """Lantai papan (berselang warna) + lisplang + pagar berbaluster."""
    for i in range(n):
        x = -s / 2 + s * (i + 0.5) / n
        part("box", (x, 0, z), (s / n * 0.94, s, th), "x", wood if i % 2 == 0 else wood2)
    for sx, sy, w, d in ((0, s / 2, s + 0.04, 0.035), (0, -s / 2, s + 0.04, 0.035), (s / 2, 0, 0.035, s + 0.04), (-s / 2, 0, 0.035, s + 0.04)):
        part("box", (sx, sy, z - 0.035), (w, d, 0.06), "x", wood2)
        if rail:
            part("box", (sx, sy, z + 0.13), (w, d, 0.03), "x", rail)
    if rail:
        k = 5
        for side in range(4):
            for i in range(k + 1):
                t = -s / 2 + s * i / k
                x, y = [(t, s / 2), (t, -s / 2), (s / 2, t), (-s / 2, t)][side]
                part("box", (x, y, z + 0.07), (0.022, 0.022, 0.11), "x", post or rail)
