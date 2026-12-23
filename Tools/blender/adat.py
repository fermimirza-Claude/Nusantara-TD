"""Landmark adat HD per bab (prop_<nama>_1) + gerbang desa, memakai perkakas bentuk menara (tower_kit).
Tapak <= ~1.2 m (1 petak), muka menghadap +Y (= ke kamera di game). Dibake oleh ntd_static.bake_static."""
import random
from ntd_lib import *
from tower_kit import *
from towers import M
from ntd_static import rock, trunk, foliage, leafy, leafmat, tag


def _warm():
    return mat("#ffc05a", glow=1.6)


def _walls(m, w, d, z0, z1, wall, frame, window=None, cols=3):
    """Dinding papan dengan tiang, lis, dan jendela di muka & belakang."""
    part("box", (0, 0, (z0 + z1) / 2), (w, d, z1 - z0), "x", wall)
    h = z1 - z0
    for sy in (-1, 1):
        for i in range(cols + 1):
            part("box", (-w / 2 + w * i / cols, sy * d / 2, (z0 + z1) / 2), (0.028, 0.028, h), "x", frame)
        for z in (z0 + 0.012, z1 - 0.012):
            part("box", (0, sy * d / 2, z), (w * 1.03, 0.03, 0.03), "x", frame)
        if window:
            for i in range(cols):
                x = -w / 2 + w * (i + 0.5) / cols
                part("box", (x, sy * (d / 2 + 0.006), z0 + h * 0.52), (w / cols * 0.5, 0.012, h * 0.45), "x", window)
                part("box", (x, sy * (d / 2 + 0.014), z0 + h * 0.52), (0.012, 0.012, h * 0.45), "x", frame)


def _stilts(m, w, d, h, nx=4, ny=2, r=0.045, stone=True):
    for i in range(nx):
        for j in range(ny):
            x, y = -w / 2 + w * i / (nx - 1), -d / 2 + d * j / max(1, ny - 1)
            part("cyl", (x, y, h / 2), (r, r, h), "x", m["wood2"], seg=8)
            if stone:
                part("box", (x, y, 0.02), (r * 1.7, r * 1.7, 0.05), "x", m["stone"])


def _pyramid(z, w, d, h, tm, over=1.0, ridge=None, lift=0.03):
    """Atap limas dengan sudut sedikit terangkat."""
    W, D = w * over / 2, d * over / 2
    v, n = [], 6
    for k in range(n + 1):
        t = k / n
        s = (1 - t) ** 1.12
        zz = z + h * t
        lf = lift * (1 - t) ** 3
        for sx, sy in ((-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)):
            c = 1 if sx and sy else 0
            v.append((sx * W * s, sy * D * s, zz + lf * c))
    f = [(k * 8 + i, k * 8 + (i + 1) % 8, (k + 1) * 8 + (i + 1) % 8, (k + 1) * 8 + i) for k in range(n) for i in range(8)]
    f.append(tuple(range(7, -1, -1)))
    mesh_part(v, f, tm, smooth=False, name="limas")
    if ridge:
        part("sphere", (0, 0, z + h), (0.05, 0.05, 0.06), "x", ridge, seg=8)
        part("cone", (0, 0, z + h + 0.06), (0.035, 0.035, 0.1), "x", ridge, seg=6)


# ------------------------------------------------------------------ gerbang desa (ujung jalur)
def gerbang(m):
    """Gapura desa: dua pilar bata bertingkat, atap ijuk berbubung emas, papan nama, lentera, umbul-umbul."""
    for sd in (-1, 1):
        x = sd * 0.62
        for k in range(6):
            w = 0.34 - (0.05 if 0 < k < 5 else 0) - (0.02 if k == 5 else 0)
            part("box", (x, 0, 0.07 + 0.135 * k), (w, w, 0.13), "x", m["tile"] if k % 2 else m["stone"])
            part("box", (x, 0, 0.135 + 0.135 * k), (w * 1.1, w * 1.1, 0.022), "x", m["stone"])
        part("box", (x, 0.15, 0.4), (0.12, 0.03, 0.26), "x", m["stone"])
        part("box", (x, 0.17, 0.4), (0.07, 0.02, 0.18), "x", m["gold"])
        part("cyl", (x + sd * 0.24, 0.1, 0.62), (0.012, 0.012, 0.1), "x", m["wood2"], seg=6)
        part("box", (x + sd * 0.17, 0.1, 0.67), (0.16, 0.02, 0.02), "x", m["wood2"])
        part("sphere", (x + sd * 0.24, 0.1, 0.53), (0.09, 0.09, 0.11), "x", _warm(), seg=10)
        part("cone", (x + sd * 0.24, 0.1, 0.61), (0.11, 0.11, 0.05), "x", m["wood2"], seg=6)
        umbul(x + sd * 0.12, -0.16, 0, 1.45, m["bamboo2"], m["red"] if sd > 0 else m["gold"])
    for z in (0.86, 1.0):
        part("box", (0, 0, z), (1.62, 0.09, 0.07), "x", m["wood"])
    for i in range(7):
        part("box", (-0.42 + 0.14 * i, 0, 0.93), (0.03, 0.05, 0.1), "x", m["wood2"])
    part("box", (0, 0.07, 0.9), (0.56, 0.03, 0.17), "x", m["wood2"])
    part("box", (0, 0.09, 0.9), (0.5, 0.02, 0.12), "x", m["gold"])
    for i in range(5):
        part("box", (-0.17 + 0.085 * i, 0.103, 0.9), (0.03, 0.01, 0.07), "x", m["red"])
    gonjong_roof((0, 0, 1.0), 1.62, 0.5, 0.2, 0.3, m["ijuk"], m["red"], finial=m["gold"], horns=2, droop=0.9, pw=3)
    return 1.6


# ------------------------------------------------------------------ Sumatra
def prasasti(m):
    st, moss = tag(m["stone2"], moss="#5a7a3a"), leafmat("#5a8a3a")
    rock((0, 0, 0), (0.8, 0.62, 0.2), tag(m["stone"], moss="#5a7a3a"), seed=3)
    v = [(-0.2, -0.07, 0.1), (0.2, -0.07, 0.1), (0.2, 0.07, 0.1), (-0.2, 0.07, 0.1), (-0.21, -0.065, 0.62), (0.21, -0.065, 0.62), (0.21, 0.065, 0.62), (-0.21, 0.065, 0.62),
         (-0.09, -0.055, 0.8), (0.1, -0.055, 0.78), (0.1, 0.055, 0.78), (-0.09, 0.055, 0.8)]
    f = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 9, 8), (5, 6, 10, 9), (6, 7, 11, 10), (7, 4, 8, 11), (8, 9, 10, 11), (3, 2, 1, 0)]
    mesh_part(v, f, st, smooth=False)
    ink = mat("#ffd98a", glow=0.9)
    r = random.Random(2)
    for row in range(6):
        x = -0.15
        while x < 0.13:
            w = r.uniform(0.02, 0.06)
            part("box", (x + w / 2, 0.069, 0.2 + 0.075 * row), (w, 0.012, 0.022), "x", ink if row in (2, 3) else m["wood2"])
            x += w + 0.018
    crown = foliage([((0.03, 0, 0.79), (0.26, 0.17, 0.09))], moss, tris=120, lump=0.02)
    leafy(crown, moss, n=26, ln=0.06, w=0.04, zmin=0.0)
    for a, b in (((-0.28, 0.12), 0.1), ((0.3, 0.1), 0.12)):
        rock((a[0], a[1], 0.05), (b * 1.6, b * 1.3, b), m["stone"], seed=int(b * 100))
    return 0.85


def rumah_gadang(m):
    _stilts(m, 0.86, 0.42, 0.22, nx=5)
    part("box", (0, 0, 0.24), (1.0, 0.54, 0.04), "x", m["wood2"])
    _walls(m, 0.92, 0.46, 0.26, 0.56, m["red"], m["gold"], m["wood2"], cols=5)
    gorga(0, 0.245, 0.31, 0.9, 0.05, [m["gold"], m["white"], m["ijuk"]], n=14)
    part("box", (0, 0.36, 0.2), (0.2, 0.18, 0.03), "x", m["wood"])
    for k in range(3):
        part("box", (0, 0.44 + 0.045 * k, 0.15 - 0.055 * k), (0.18, 0.05, 0.025), "x", m["wood"])
    gonjong_roof((0, 0, 0.55), 1.12, 0.66, 0.24, 0.34, m["ijuk"], m["wood2"], finial=m["gold"], horns=2, pw=3)
    gonjong_roof((0, 0, 0.66), 0.7, 0.42, 0.2, 0.26, m["ijuk"], m["wood2"], finial=m["gold"], horns=2, pw=3)
    return 1.3


def jam_gadang(m):
    part("box", (0, 0, 0.05), (0.62, 0.62, 0.1), "x", m["stone2"])
    part("box", (0, 0, 0.13), (0.5, 0.5, 0.07), "x", m["stone"])
    for k in range(4):
        w = 0.4 - 0.03 * k
        part("box", (0, 0, 0.28 + 0.24 * k), (w, w, 0.23), "x", m["white"])
        part("box", (0, 0, 0.4 + 0.24 * k), (w + 0.05, w + 0.05, 0.03), "x", m["stone"])
        for sy in (-1, 1):
            if k < 3:
                part("box", (0, sy * w / 2, 0.29 + 0.24 * k), (0.09, 0.02, 0.13), "x", m["wood2"])
                part("sphere", (0, sy * w / 2, 0.355 + 0.24 * k), (0.09, 0.02, 0.06), "x", m["wood2"], seg=10)
    for ax in range(4):
        a = PI / 2 * ax
        px, py = math.cos(a) * 0.165, math.sin(a) * 0.165
        part("cyl", (px, py, 1.0), (0.23, 0.23, 0.03), "x", m["wood2"], rot=(90 if ax % 2 else 0, 0 if ax % 2 else 90, 0), seg=20)
        part("cyl", (px * 1.06, py * 1.06, 1.0), (0.19, 0.19, 0.03), "x", mat("#fff0c8", glow=0.8), rot=(90 if ax % 2 else 0, 0 if ax % 2 else 90, 0), seg=20)
        ox, oy = math.cos(a) * 0.195, math.sin(a) * 0.195
        part("box", (ox, oy, 1.035), (0.014, 0.014, 0.08), "x", m["ijuk"])
        part("box", (ox + (0.02 if ax % 2 else 0), oy + (0 if ax % 2 else 0.02), 1.0), (0.05 if ax % 2 else 0.014, 0.014 if ax % 2 else 0.05, 0.014), "x", m["ijuk"])
    gonjong_roof((0, 0, 1.15), 0.62, 0.4, 0.16, 0.2, m["ijuk"], m["red"], finial=m["gold"], horns=4, pw=3)
    return 1.6


def rumah_limas(m):
    _stilts(m, 0.92, 0.7, 0.18, nx=5, ny=4)
    for k, (w, d, z) in enumerate(((1.12, 0.92, 0.2), (0.96, 0.76, 0.24), (0.8, 0.62, 0.28))):
        part("box", (0, 0, z), (w, d, 0.04), "x", m["wood"] if k % 2 else m["wood2"])
    _walls(m, 0.78, 0.6, 0.3, 0.54, m["wood"], m["gold"], m["wood2"], cols=4)
    for x in (-0.5, -0.25, 0.25, 0.5):
        part("cyl", (x, 0.4, 0.4), (0.03, 0.03, 0.34), "x", m["gold"], seg=8)
    _pyramid(0.55, 1.2, 0.98, 0.16, m["tile"], lift=0.06)
    part("box", (0, 0, 0.69), (0.5, 0.36, 0.1), "x", m["wood"])
    _pyramid(0.72, 0.66, 0.5, 0.26, m["tile"], ridge=m["gold"], lift=0.06)
    for sd in (-1, 1):
        part("cone", (sd * 0.33, 0, 0.8), (0.05, 0.03, 0.13), "x", m["gold"], rot=(0, sd * 20, 0), seg=5)
    return 1.1


# ------------------------------------------------------------------ Jawa & Bali
def monas(m):
    for k, (w, h) in enumerate(((1.05, 0.05), (0.85, 0.05), (0.62, 0.06))):
        part("box", (0, 0, 0.025 + 0.05 * k), (w, w, h), "x", m["stone"] if k % 2 else m["white"])
    n = 20      # cawan
    prof = [(0.10, 0.17), (0.12, 0.24), (0.2, 0.31), (0.31, 0.36), (0.33, 0.39), (0.33, 0.42)]
    v = [(math.cos(2 * PI * i / n) * r, math.sin(2 * PI * i / n) * r, z) for r, z in prof for i in range(n)]
    f = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(prof) - 1) for i in range(n)]
    f.append(tuple((len(prof) - 1) * n + i for i in range(n)))
    mesh_part(v, f, m["white"], smooth=False)
    part("cyl", (0, 0, 0.92), (0.16, 0.16, 1.05), "x", m["white"], seg=8, taper=0.45)
    part("box", (0, 0, 1.45), (0.17, 0.17, 0.045), "x", m["stone"])
    part("cyl", (0, 0, 1.49), (0.1, 0.1, 0.04), "x", m["gold"], seg=10)
    g = mat("#ffc23a", glow=1.1)
    for i, (dx, h) in enumerate(((0, 0.24), (0.03, 0.16), (-0.03, 0.17), (0, 0.13))):
        part("cone", (dx, 0.02 * (i == 3), 1.5 + h / 2), (0.1 - 0.015 * i, 0.09, h), "x", g, rot=(0, dx * 300, 0), seg=7)
    return 1.75


def prambanan(m):
    st, s2 = tag(m["stone2"], moss="#5a6a3a"), m["stone"]
    z = 0.0
    for k, (w, h) in enumerate(((1.0, 0.08), (0.88, 0.06), (0.72, 0.09))):
        part("box", (0, 0, z + h / 2), (w, w, h), "x", st if k % 2 else s2); z += h
    part("box", (0, 0, z + 0.15), (0.5, 0.5, 0.3), "x", st)
    for a in range(4):
        ang = PI / 2 * a
        x, y = math.cos(ang), math.sin(ang)
        part("box", (x * 0.27, y * 0.27, z + 0.13), (0.12 if a % 2 == 0 else 0.22, 0.22 if a % 2 == 0 else 0.12, 0.26), "x", s2)
        part("box", (x * 0.335, y * 0.335, z + 0.1), (0.012 if a % 2 == 0 else 0.1, 0.1 if a % 2 == 0 else 0.012, 0.18), "x", mat("#ffb04a", glow=0.8) if a == 1 else m["ijuk"])
        part("cone", (x * 0.28, y * 0.28, z + 0.32), (0.2, 0.2, 0.14), "x", st, rot=(0, 0, 45), seg=4)
    z += 0.3
    for t in range(4):       # atap bertingkat dengan ratna di tiap sudut
        w = 0.54 - 0.115 * t
        part("box", (0, 0, z + 0.02), (w + 0.05, w + 0.05, 0.045), "x", s2)
        part("box", (0, 0, z + 0.1), (w * 0.82, w * 0.82, 0.14), "x", st)
        for sx in (-1, 0, 1):
            for sy in (-1, 0, 1):
                if sx or sy:
                    px, py = sx * w * 0.44, sy * w * 0.44
                    part("sphere", (px, py, z + 0.075), (0.07, 0.07, 0.07), "x", s2, seg=8)
                    part("cone", (px, py, z + 0.14), (0.04, 0.04, 0.09), "x", s2, seg=6)
        z += 0.17
    part("sphere", (0, 0, z + 0.05), (0.19, 0.19, 0.14), "x", s2, seg=12)
    part("cone", (0, 0, z + 0.2), (0.09, 0.09, 0.26), "x", st, seg=8)
    return z + 0.33


def joglo(m):
    part("box", (0, 0, 0.04), (1.14, 0.94, 0.08), "x", m["stone"])
    part("box", (0, 0.5, 0.025), (0.34, 0.1, 0.05), "x", m["stone2"])
    for x in (-0.48, -0.17, 0.17, 0.48):
        for y in (-0.37, 0.37):
            part("cyl", (x, y, 0.27), (0.035, 0.035, 0.38), "x", m["wood"], seg=8)
            part("box", (x, y, 0.1), (0.07, 0.07, 0.05), "x", m["stone2"])
    part("box", (0, -0.08, 0.27), (0.7, 0.5, 0.38), "x", m["wood"])
    for i in range(7):
        part("box", (-0.3 + 0.1 * i, 0.175, 0.27), (0.075, 0.015, 0.33), "x", m["wood2"] if i != 3 else m["gold"])
    for sy in (-1, 1):
        part("box", (0, sy * 0.38, 0.46), (1.06, 0.04, 0.045), "x", m["gold"])
    _pyramid(0.47, 1.26, 1.06, 0.14, m["tile"], lift=0.03)
    part("box", (0, 0, 0.6), (0.56, 0.42, 0.06), "x", m["wood2"])
    _pyramid(0.62, 0.68, 0.52, 0.33, m["tile"], lift=0.02)
    part("box", (0, 0, 0.94), (0.24, 0.04, 0.045), "x", m["wood2"])
    for sd in (-1, 1):
        part("cone", (sd * 0.12, 0, 1.0), (0.05, 0.03, 0.12), "x", m["gold"], rot=(0, sd * 25, 0), seg=5)
    return 1.05


def candi_bentar_(m):
    part("box", (0, 0, 0.03), (1.15, 0.6, 0.06), "x", m["stone2"])
    for k in range(3):
        part("box", (0, 0.34 + 0.05 * k, 0.03 - 0.012 * k), (0.32, 0.07, 0.05), "x", m["stone"])
    candi_bentar(0, 0, 0.06, 1.55, m["tile"], m["stone"], m["gold"], _warm())
    for sd in (-1, 1):
        part("sphere", (sd * 0.5, 0.2, 0.13), (0.12, 0.12, 0.14), "x", m["stone"], seg=10)      # penjaga kecil berkain poleng
        part("sphere", (sd * 0.5, 0.21, 0.25), (0.1, 0.1, 0.1), "x", m["stone"], seg=10)
        for k in range(8):
            a = 2 * PI * k / 8
            part("box", (sd * 0.5 + math.cos(a) * 0.06, 0.2 + math.sin(a) * 0.06, 0.12), (0.045, 0.045, 0.05), "x", m["white"] if k % 2 else m["ijuk"], rot=(0, 0, math.degrees(a)))
    return 1.3


def patung_poleng(m):
    part("box", (0, 0, 0.07), (0.5, 0.5, 0.14), "x", m["stone2"]); part("box", (0, 0, 0.16), (0.42, 0.42, 0.06), "x", m["stone"])
    st = tag(m["stone"], moss="#6a7a4a")
    blob([("x", (0, 0, 0.36), (0.34, 0.3, 0.3), (0, 0, 0)), ("x", (0, 0, 0.55), (0.3, 0.26, 0.26), (0, 0, 0)), ("x", (0, 0.02, 0.76), (0.27, 0.27, 0.26), (0, 0, 0)),
          ("x", (0.14, 0.09, 0.25), (0.15, 0.24, 0.13), (0, 0, 0)), ("x", (-0.14, 0.09, 0.25), (0.15, 0.24, 0.13), (0, 0, 0)),
          ("x", (0.19, 0.05, 0.52), (0.12, 0.13, 0.24), (0, 0, 0)), ("x", (-0.19, 0.05, 0.52), (0.12, 0.13, 0.24), (0, 0, 0))], st, tris=900)
    n = 14
    for row in range(3):
        for k in range(n):
            a = 2 * PI * k / n
            part("box", (math.cos(a) * 0.172, math.sin(a) * 0.155, 0.32 + 0.062 * row), (0.03, 0.078, 0.062), "x", m["white"] if (k + row) % 2 else m["ijuk"], rot=(0, 0, math.degrees(a)))
    part("cyl", (0, 0, 0.485), (0.35, 0.31, 0.035), "x", m["red"], seg=16)
    for sd in (-1, 1):
        part("sphere", (sd * 0.06, 0.14, 0.79), (0.075, 0.05, 0.07), "x", m["white"], seg=10); part("sphere", (sd * 0.06, 0.163, 0.79), (0.035, 0.03, 0.035), "x", m["ijuk"], seg=8)
        part("cone", (sd * 0.05, 0.145, 0.68), (0.025, 0.025, 0.07), "x", m["white"], rot=(180, 0, 0), seg=5)
        part("sphere", (sd * 0.15, 0.02, 0.76), (0.05, 0.08, 0.1), "x", m["gold"], seg=8)
    part("box", (0, 0.14, 0.71), (0.14, 0.03, 0.025), "x", m["ijuk"])
    part("cyl", (0, 0.01, 0.88), (0.25, 0.25, 0.04), "x", m["gold"], seg=14)
    for k in range(3):
        part("cyl", (0, 0, 0.92 + 0.045 * k), (0.2 - 0.055 * k, 0.2 - 0.055 * k, 0.045), "x", m["gold"] if k % 2 else st, seg=12)
    part("cyl", (0.23, 0.14, 0.42), (0.05, 0.05, 0.42), "x", m["wood2"], seg=8, taper=1.5)
    # payung tedung kuning
    part("cyl", (-0.17, -0.18, 0.7), (0.02, 0.02, 1.2), "x", m["wood"], seg=6)
    part("cone", (-0.17, -0.18, 1.32), (0.62, 0.62, 0.16), "x", m["gold"], seg=14)
    for k in range(14):
        a = 2 * PI * (k + 0.5) / 14
        part("box", (-0.17 + math.cos(a) * 0.295, -0.18 + math.sin(a) * 0.295, 1.215), (0.012, 0.1, 0.06), "x", m["red"] if k % 2 else m["white"], rot=(0, 0, math.degrees(a)))
    part("sphere", (-0.17, -0.18, 1.42), (0.05, 0.05, 0.07), "x", m["gold"], seg=8)
    return 1.45


def megalit(m):
    a, b = tag(m["stone"], moss="#6a7a3a"), tag(m["stone2"], moss="#6a7a3a")
    rock((-0.3, 0, 0), (0.3, 0.32, 0.66), a, seed=5, flat=0.1); rock((0.28, 0.02, 0), (0.32, 0.3, 0.64), b, seed=8, flat=0.1)
    rock((0, 0, 0.56), (1.08, 0.56, 0.26), a, seed=11, flat=0.3, tris=360)
    rock((0.5, -0.26, 0), (0.24, 0.22, 0.95), b, seed=14, flat=0.08); rock((-0.5, -0.28, 0), (0.2, 0.2, 0.62), a, seed=17, flat=0.1)
    for x, y, s in ((0.05, 0.3, 0.2), (-0.22, 0.34, 0.13), (0.46, 0.26, 0.15)):
        rock((x, y, 0), (s, s, s * 0.7), b, seed=int(s * 99))
    g = mat("#8affd0", glow=0.8)
    for k in range(3):
        part("cyl", (0.02, 0.26, 0.7), (0.2 - 0.06 * k, 0.012, 0.2 - 0.06 * k) if False else (0.05 + 0.05 * k, 0.05 + 0.05 * k, 0.008), "x", g, rot=(80, 0, 0), seg=16)
    return 1.0


def karang(m):
    c = tag(mat("#5a6468", rough=0.9), moss="#4a7a6a", det="stone")
    rock((0, 0, 0), (0.8, 0.6, 0.72), c, seed=21, tris=420, flat=0.15); rock((0.36, 0.14, 0), (0.42, 0.4, 0.4), c, seed=22); rock((-0.38, 0.08, 0), (0.36, 0.34, 0.3), c, seed=23)
    co, co2 = mat("#e8705a", rough=0.6), mat("#e8b04a", rough=0.6)
    r = random.Random(4)
    for cx, cy, z, mm in ((0.3, 0.32, 0.1, co), (-0.3, 0.3, 0.06, co2), (0.05, 0.28, 0.42, co)):
        for k in range(7):
            a = r.uniform(0, 2 * PI); l = r.uniform(0.12, 0.22)
            tube([(cx, cy, z), (cx + math.cos(a) * 0.05, cy + math.sin(a) * 0.05, z + l * 0.6), (cx + math.cos(a) * 0.1, cy + math.sin(a) * 0.1, z + l)], 0.02, "x", mm, res=2, taper=(1, 0.6))
    return 0.8


# ------------------------------------------------------------------ Kalimantan, Sulawesi, Papua
def rumah_betang(m):
    _stilts(m, 1.12, 0.4, 0.32, nx=8)
    part("box", (0, 0, 0.34), (1.24, 0.58, 0.035), "x", m["wood2"])
    _walls(m, 1.14, 0.4, 0.36, 0.6, m["wood"], m["wood2"], m["ijuk"], cols=7)
    for i in range(9):
        part("box", (-0.58 + 0.145 * i, 0.27, 0.42), (0.018, 0.018, 0.12), "x", m["bamboo2"])
    part("box", (0, 0.27, 0.48), (1.2, 0.022, 0.02), "x", m["bamboo2"])
    saddle((0, 0, 0.58), 1.3, 0.74, 0.27, 0.05, m["ijuk"], pw=4, horn=0.04)
    part("box", (0, 0, 0.88), (1.24, 0.045, 0.045), "x", m["wood2"])
    for sd in (-1, 1):      # tiang ukir enggang di kedua ujung
        beam((sd * 0.62, 0.02, 0.84), (sd * 0.74, 0.02, 1.06), 0.04, m["red"])
        part("cone", (sd * 0.78, 0.02, 1.1), (0.05, 0.05, 0.14), "x", m["gold"], rot=(0, sd * 70, 0), seg=6)
        talawang(sd * 0.3, 0.225, 0.48, 0.42, m["red"], m["white"], m["ijuk"])
    ladder(0, 0.36, 0.0, 0.36, m["wood"], m["wood2"])
    return 1.15


def sapundu(m):
    part("box", (0, 0, 0.05), (0.42, 0.42, 0.1), "x", m["stone2"])
    part("cyl", (0, 0, 0.45), (0.17, 0.17, 0.75), "x", m["wood"], seg=10)
    for k in range(4):
        part("cyl", (0, 0, 0.16 + 0.17 * k), (0.21, 0.21, 0.035), "x", m["red"] if k % 2 else m["gold"], seg=12)
    blob([("x", (0, 0.02, 0.95), (0.25, 0.23, 0.3), (0, 0, 0)), ("x", (0, 0.06, 1.16), (0.24, 0.23, 0.24), (0, 0, 0)), ("x", (0, 0.17, 1.12), (0.08, 0.1, 0.09), (0, 0, 0)),
          ("x", (0.12, 0.12, 0.92), (0.08, 0.2, 0.08), (0, 0, 0)), ("x", (-0.12, 0.12, 0.92), (0.08, 0.2, 0.08), (0, 0, 0))], m["wood"], tris=700)
    for sd in (-1, 1):
        part("sphere", (sd * 0.055, 0.155, 1.2), (0.06, 0.04, 0.05), "x", m["white"], seg=8); part("sphere", (sd * 0.055, 0.173, 1.2), (0.026, 0.02, 0.026), "x", m["ijuk"], seg=6)
        part("cyl", (sd * 0.14, 0.05, 1.1), (0.05, 0.05, 0.02), "x", m["gold"], rot=(0, 90, 0), seg=10)
    part("box", (0, 0.165, 1.05), (0.1, 0.03, 0.025), "x", m["red"])
    part("cyl", (0, 0.05, 1.28), (0.24, 0.24, 0.05), "x", m["gold"], seg=12)
    for k in range(7):
        a = PI * (0.1 + 0.8 * k / 6)
        part("cone", (math.cos(a) * 0.09, 0.02, 1.38 + math.sin(a) * 0.05), (0.045, 0.02, 0.24), "x", m["ijuk"] if k % 2 else m["white"], rot=(0, (90 - math.degrees(a)) * 0.6, 0), seg=4)
    talawang(-0.28, 0.12, 0.36, 0.95, m["red"], m["white"], m["ijuk"], face_ang=18)
    return 1.5


def tongkonan(m):
    _stilts(m, 0.6, 0.42, 0.3, nx=4, ny=3, r=0.055)
    part("box", (0, 0, 0.32), (0.76, 0.54, 0.05), "x", m["wood2"])
    _walls(m, 0.68, 0.46, 0.35, 0.62, m["wood2"], m["red"], None, cols=4)
    for z in (0.42, 0.55):
        gorga(0, 0.238, z, 0.64, 0.055, [m["red"], m["white"], m["gold"]], n=12)
        gorga(0, -0.238, z, 0.64, 0.055, [m["red"], m["white"], m["gold"]], n=12)
    saddle((0, 0, 0.62), 1.3, 0.66, 0.22, 0.5, m["ijuk"], pw=2, horn=0.12, thick=0.05)
    for i in range(12):
        u0, u1 = -1 + i / 6, -1 + (i + 1) / 6
        zz = lambda u: 0.62 + 0.22 + 0.5 * abs(u) ** 2 + 0.02
        beam((u0 * 0.68, 0, zz(u0)), (u1 * 0.68, 0, zz(u1)), 0.05, m["bamboo2"])
    for sd in (-1, 1):      # tiang penyangga ujung atap (tulak somba)
        part("cyl", (sd * 0.56, 0, 0.48), (0.045, 0.045, 0.96), "x", m["wood"], seg=8)
    for k in range(5):
        buffalo_horns(-0.44, 0.24, 0.2 + 0.14 * k, 0.5 - 0.03 * k, m["white"])
    part("cyl", (-0.44, 0.2, 0.45), (0.035, 0.035, 0.9), "x", m["wood"], seg=6)
    return 1.4


def karst(m):
    c, c2 = tag(mat("#cfc7b4", rough=0.95), moss="#5a8a40", det="stone"), tag(mat("#aea691", rough=0.95), moss="#5a8a40", det="stone")
    for x, y, w, h, s in ((-0.22, 0, 0.62, 1.35, 31), (0.24, -0.1, 0.52, 1.0, 32), (0.1, 0.24, 0.42, 0.66, 33), (-0.44, 0.2, 0.3, 0.42, 34)):
        rock((x, y, 0), (w, w * 0.9, h), c if s % 2 else c2, seed=s, tris=420, flat=0.05)
    g, g2 = leafmat("#4a8a3a"), leafmat("#6aa84a")
    for x, y, z, r in ((-0.22, 0, 1.24, 0.3), (0.24, -0.1, 0.92, 0.26), (0.1, 0.24, 0.6, 0.2)):
        cr = foliage([((x, y, z), (r * 1.3, r * 1.2, r * 0.6))], g, tris=160, lump=0.03)
        leafy(cr, g2, n=36, ln=0.09, w=0.05, zmin=0.0, up=0.4, droop=0.6)
    return 1.4


def honai(m):
    part("cyl", (0, 0, 0.02), (1.1, 1.1, 0.04), "x", m["stone2"], seg=20)
    n = 22
    for k in range(n):
        a = 2 * PI * k / n
        if abs(a - PI / 2) < 0.25:
            continue
        part("box", (math.cos(a) * 0.37, math.sin(a) * 0.37, 0.24), (0.035, 0.1, 0.42 + 0.02 * (k % 3)), "x", m["wood"] if k % 2 else m["wood2"], rot=(0, 0, math.degrees(a)))
    part("cyl", (0, 0, 0.22), (0.7, 0.7, 0.4), "x", m["ijuk"], seg=20)
    for z in (0.14, 0.34):
        for k in range(n):
            a = 2 * PI * (k + 0.5) / n
            if abs(a - PI / 2) > 0.3:
                part("box", (math.cos(a) * 0.395, math.sin(a) * 0.395, z), (0.02, 0.12, 0.03), "x", m["rope"], rot=(0, 0, math.degrees(a)))
    part("box", (0, 0.36, 0.2), (0.17, 0.04, 0.34), "x", mat("#ff9a3a", glow=0.6))
    for sd in (-1, 1):
        part("cyl", (sd * 0.1, 0.38, 0.21), (0.035, 0.035, 0.4), "x", m["wood"], seg=6)
    # atap jerami kubah berlapis dengan jumbai
    for k in range(6):
        t = k / 6
        r0, z0 = 0.58 * math.cos(t * PI / 2 * 0.95), 0.42 + 0.46 * math.sin(t * PI / 2)
        r1, z1 = 0.58 * math.cos((k + 1) / 6 * PI / 2 * 0.95), 0.42 + 0.46 * math.sin((k + 1) / 6 * PI / 2)
        part("cyl", (0, 0, (z0 + z1) / 2), (2 * r0, 2 * r0, (z1 - z0) * 1.12), "x", m["thatch"], seg=20, taper=max(0.05, r1 / r0))
        q = max(6, int(24 * r0 / 0.58))
        for i in range(q):
            a = 2 * PI * (i + 0.5 * (k % 2)) / q
            part("cone", (math.cos(a) * r0 * 0.98, math.sin(a) * r0 * 0.98, z0 - 0.015), (0.13, 0.05, 0.14), "x", m["thatch"] if (i + k) % 3 else m["bamboo2"],
                 rot=(180, 0, math.degrees(a) + 90), seg=4)
    part("cone", (0, 0, 0.95), (0.14, 0.14, 0.16), "x", m["bamboo2"], seg=8)
    return 1.0


def patung_asmat(m):
    d, ocre = m["wood2"], m["red"]
    part("cyl", (0, 0, 0.05), (0.4, 0.4, 0.1), "x", m["stone2"], seg=12)
    z = 0.1
    for k in range(3):      # tiang leluhur (bisj): tiga sosok bertumpuk
        s = 1 - 0.12 * k
        blob([("x", (0, 0, z + 0.13 * s), (0.17 * s, 0.15 * s, 0.24 * s), (0, 0, 0)), ("x", (0, 0.03 * s, z + 0.33 * s), (0.17 * s, 0.18 * s, 0.19 * s), (0, 0, 0)),
              ("x", (0.1 * s, 0.05 * s, z + 0.15 * s), (0.06 * s, 0.09 * s, 0.24 * s), (0, 0, 0)), ("x", (-0.1 * s, 0.05 * s, z + 0.15 * s), (0.06 * s, 0.09 * s, 0.24 * s), (0, 0, 0))], d, tris=520, res=0.013)
        for sd in (-1, 1):
            part("sphere", (sd * 0.04 * s, 0.112 * s, z + 0.355 * s), (0.045 * s, 0.03 * s, 0.03 * s), "x", m["white"], seg=8)
        part("cone", (0, 0.13 * s, z + 0.32 * s), (0.04 * s, 0.05 * s, 0.09 * s), "x", d, seg=5)
        part("box", (0, 0.115 * s, z + 0.275 * s), (0.075 * s, 0.02, 0.016), "x", m["white"])
        for q in range(3):
            part("box", (0, 0.083 * s, z + (0.07 + 0.05 * q) * s), (0.11 * s, 0.02, 0.014), "x", ocre if q % 2 else m["white"])
        z += 0.42 * s
    for i in range(6):      # sayap ukir berlubang (cemen)
        t = i / 6
        beam((0.02, 0.02, z - 0.1 + 0.03 * i), (0.36 - 0.03 * i, 0.03, z + 0.12 + 0.045 * i), 0.026, d if i % 2 else ocre)
    beam((0.36, 0.03, z + 0.1), (0.2, 0.03, z + 0.4), 0.03, d)
    for k in range(5):
        a = PI * (0.2 + 0.6 * k / 4)
        part("cone", (-0.02 + math.cos(a) * 0.07, -0.01, z + 0.08), (0.035, 0.02, 0.2), "x", m["white"], rot=(0, (90 - math.degrees(a)) * 0.7, 0), seg=4)
    return z + 0.42


# ------------------------------------------------------------------ gelombang kedua
def menara_ampera(m):
    red, r2 = tag(mat("#b8382c", rough=0.6), det="metal"), tag(mat("#8a2a24", rough=0.65), det="metal")
    part("box", (0, 0, 0.36), (1.3, 0.34, 0.045), "x", m["stone2"])
    for i in range(14):
        part("box", (-0.6 + 0.092 * i, 0, 0.387), (0.05, 0.02, 0.01), "x", m["white"])
    for sy in (-1, 1):
        part("box", (0, sy * 0.165, 0.42), (1.3, 0.018, 0.05), "x", red)
        for i in range(9):
            beam((-0.6 + 0.15 * i, sy * 0.165, 0.44), (-0.525 + 0.15 * i, sy * 0.165, 0.5), 0.012, r2)
        part("box", (0, sy * 0.165, 0.505), (1.3, 0.016, 0.018), "x", red)
    for sx in (-1, 1):
        x = sx * 0.36
        part("box", (x, 0, 0.06), (0.22, 0.46, 0.12), "x", m["stone"])
        for sy in (-1, 1):
            for dx in (-0.05, 0.05):
                part("box", (x + dx, sy * 0.2, 0.7), (0.035, 0.035, 1.2), "x", red)
            for k in range(6):
                beam((x - 0.05, sy * 0.2, 0.2 + 0.18 * k), (x + 0.05, sy * 0.2, 0.38 + 0.18 * k), 0.016, r2)
        for z in (0.62, 0.95, 1.27):
            part("box", (x, 0, z), (0.15, 0.46, 0.055), "x", red)
        part("box", (x, 0, 1.34), (0.2, 0.52, 0.08), "x", red); part("box", (x, 0, 1.4), (0.14, 0.4, 0.05), "x", r2)
        for sy in (-1, 1):
            part("sphere", (x, sy * 0.2, 1.45), (0.05, 0.05, 0.05), "x", _warm(), seg=8)
    for sy in (-1, 1):
        tube([(-0.62, sy * 0.19, 0.5), (-0.36, sy * 0.2, 1.24), (0, sy * 0.2, 0.92), (0.36, sy * 0.2, 1.24), (0.62, sy * 0.19, 0.5)], 0.01, "x", m["iron"], res=6)
    return 1.45


def ondel_ondel(m):
    part("cyl", (0, 0, 0.03), (0.95, 0.6, 0.06), "x", m["stone"], seg=18)
    for sd, body, face_, sash in ((-1, mat("#24508a", rough=0.85), mat("#c23a2c", rough=0.5), m["gold"]), (1, mat("#c8477a", rough=0.85), mat("#f0e6d2", rough=0.5), mat("#3a9a5a", rough=0.85))):
        x = sd * 0.23
        lathe((x, 0), [(0.1, 0.82), (0.155, 0.7), (0.15, 0.5), (0.18, 0.25), (0.2, 0.07)], "x", body, folds=9, amp=0.06, seg=22)
        for k in range(3):
            part("cyl", (x, 0, 0.14 + 0.05 * k), (0.4 - 0.012 * k, 0.4 - 0.012 * k, 0.014), "x", m["gold"] if k % 2 else m["red"], seg=20)
        part("box", (x, 0.02, 0.6), (0.05, 0.34, 0.03), "x", sash, rot=(28, 0, 0))
        for s2 in (-1, 1):
            tube([(x + s2 * 0.13, 0, 0.76), (x + s2 * 0.21, 0.03, 0.6), (x + s2 * 0.2, 0.08, 0.46)], 0.035, "x", body, res=3, taper=(1, 0.8))
            part("sphere", (x + s2 * 0.2, 0.09, 0.43), (0.06, 0.06, 0.06), "x", face_, seg=8)
        part("sphere", (x, 0.02, 0.97), (0.25, 0.23, 0.3), "x", face_, seg=18)
        for s2 in (-1, 1):
            part("sphere", (x + s2 * 0.05, 0.115, 1.0), (0.06, 0.04, 0.045), "x", m["white"], seg=10); part("sphere", (x + s2 * 0.05, 0.133, 1.0), (0.028, 0.02, 0.03), "x", m["ijuk"], seg=8)
            part("box", (x + s2 * 0.05, 0.12, 1.04), (0.065, 0.02, 0.014), "x", m["ijuk"], rot=(0, s2 * 10, 0))
        part("cone", (x, 0.135, 0.965), (0.035, 0.05, 0.06), "x", face_, seg=6)
        part("sphere", (x, 0.115, 0.905), (0.08, 0.03, 0.025), "x", m["red"], seg=10)
        if sd < 0:
            part("box", (x, 0.13, 0.925), (0.09, 0.02, 0.018), "x", m["ijuk"])
        part("cyl", (x, 0.02, 1.08), (0.25, 0.24, 0.06), "x", m["gold"], seg=16)
        for k in range(9):      # kembang kelapa warna-warni
            a = PI * (0.08 + 0.84 * k / 8)
            p0 = (x + math.cos(a) * 0.1, 0.0, 1.1); p1 = (x + math.cos(a) * 0.27, -0.02, 1.1 + math.sin(a) * 0.3)
            beam(p0, p1, 0.012, m["bamboo"])
            for q in range(3):
                t = 0.45 + 0.27 * q
                part("sphere", tuple(p0[i] + (p1[i] - p0[i]) * t for i in range(3)), (0.045, 0.045, 0.045), "x", (m["red"], m["gold"], mat("#4aa86a"), mat("#e87aa8"))[(k + q) % 4], seg=6)
    return 1.4


def mbaru_niang(m):
    part("cyl", (0, 0, 0.03), (1.12, 1.12, 0.06), "x", m["stone2"], seg=22)
    n = 9
    for k in range(n):
        t0, t1 = k / n, (k + 1) / n
        r0, r1 = 0.54 * (1 - t0) ** 0.85 + 0.02, 0.54 * (1 - t1) ** 0.85 + 0.02
        z0, z1 = 0.08 + 1.2 * t0, 0.08 + 1.2 * t1
        part("cyl", (0, 0, (z0 + z1) / 2), (2 * r0, 2 * r0, (z1 - z0) * 1.1), "x", m["thatch"] if k % 2 else m["bamboo2"], seg=22, taper=max(0.05, r1 / r0))
        q = max(6, int(26 * r0 / 0.54))
        for i in range(q):
            a = 2 * PI * (i + 0.5 * (k % 2)) / q
            if k < 2 and abs(a - PI / 2) < 0.3:
                continue
            part("cone", (math.cos(a) * r0, math.sin(a) * r0, z0), (0.13, 0.045, 0.15), "x", m["thatch"] if (i + k) % 3 else m["rope"], rot=(180, 0, math.degrees(a) + 90), seg=4)
    part("box", (0, 0.47, 0.2), (0.24, 0.16, 0.26), "x", m["wood2"]); part("box", (0, 0.555, 0.19), (0.15, 0.012, 0.2), "x", mat("#ff9a3a", glow=0.6))
    saddle((0, 0.5, 0.3), 0.34, 0.3, 0.1, 0.02, m["thatch"], axis="y", pw=3)
    part("cyl", (0, 0, 1.33), (0.05, 0.05, 0.16), "x", m["wood"], seg=8); buffalo_horns(0, 0, 1.38, 0.55, m["white"])
    return 1.45


def pinisi(m):
    sea = mat("#3a8a9a", rough=0.2)
    part("cyl", (0, 0, 0.02), (1.15, 0.7, 0.04), "x", sea, seg=20)
    n, k = 14, 6
    v, f = [], []
    for i in range(n + 1):
        u = -1 + 2 * i / n
        w = 0.17 * (1 - abs(u) ** 2.6) + 0.004
        top = 0.24 + 0.16 * abs(u) ** 2.4
        for j in range(k + 1):
            a = PI * j / k
            v.append((u * 0.55 * (1 - 0.14 * math.sin(a)), math.cos(a) * w, top - math.sin(a) * (top - 0.03)))
    r_ = k + 1
    for i in range(n):
        for j in range(k):
            f.append((i * r_ + j, i * r_ + j + 1, (i + 1) * r_ + j + 1, (i + 1) * r_ + j))
        f.append(((i + 1) * r_, i * r_, i * r_ + k, (i + 1) * r_ + k)[::-1])
    hull = mesh_part(v, f, m["wood"], name="lambung")
    for z, c in ((0.0, m["white"]), (-0.045, m["red"])):
        for sy in (-1, 1):
            pts = [(-0.5 + 0.1 * i, sy * (0.17 * (1 - abs(-0.91 + 0.182 * i) ** 2.6) + 0.006), 0.235 + 0.16 * abs(-0.91 + 0.182 * i) ** 2.4 + z) for i in range(11)]
            tube(pts, 0.011, "x", c, res=2)
    beam((0.5, 0, 0.36), (0.78, 0, 0.5), 0.022, m["wood2"])
    part("box", (-0.3, 0, 0.32), (0.2, 0.17, 0.12), "x", m["wood2"]); part("box", (-0.3, 0, 0.39), (0.25, 0.21, 0.025), "x", m["red"])
    for x, h in ((0.16, 1.2), (-0.16, 1.05)):
        part("cyl", (x, 0, 0.24 + h / 2), (0.028, 0.028, h), "x", m["wood2"], seg=8)
    def sail(p, m_, bulge=0.07):
        a, b, c = (Vector(q) for q in p)
        vs, fs, q = [], [], 5
        idx = {}
        for i in range(q + 1):
            for j in range(q + 1 - i):
                s, t = i / q, j / q
                pt = a * (1 - s - t) + b * s + c * t
                pt.y += bulge * 27 * s * t * (1 - s - t) * 0.6
                idx[i, j] = len(vs); vs.append(tuple(pt))
        for i in range(q):
            for j in range(q - i):
                fs.append((idx[i, j], idx[i + 1, j], idx[i, j + 1]))
                if j < q - i - 1:
                    fs.append((idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1]))
        o = len(vs)
        vs += [(x, y - 0.008, z) for x, y, z in vs]
        fs += [(c_ + o, b_ + o, a_ + o) for a_, b_, c_ in fs]
        mesh_part(vs, fs, m_, name="layar")
    w = m["white"]
    sail(((0.14, 0, 0.4), (-0.12, 0, 0.42), (0.15, 0, 1.36)), w); sail(((-0.18, 0, 0.5), (-0.52, 0, 0.5), (-0.17, 0, 1.22)), w)
    sail(((0.2, 0, 0.42), (0.42, 0, 0.42), (0.18, 0, 1.25)), w, 0.04); sail(((0.44, 0, 0.42), (0.62, 0, 0.45), (0.18, 0, 1.32)), w, 0.04); sail(((0.62, 0, 0.46), (0.76, 0, 0.51), (0.18, 0, 1.38)), m["red"], 0.04)
    return 1.4


def benteng(m):
    st, s2 = tag(m["stone"], moss="#5a7a3a"), tag(m["stone2"], moss="#5a7a3a")
    part("box", (0, 0, 0.04), (1.1, 0.9, 0.08), "x", s2)
    for r_ in range(4):
        for i in range(9):
            x = -0.44 + 0.11 * i + (0.055 if r_ % 2 else 0)
            if abs(x) < 0.12 and r_ < 3 or x > 0.46:
                continue
            for y in (0.36, -0.36):
                part("box", (x, y, 0.13 + 0.1 * r_), (0.105, 0.1, 0.095), "x", st if (i + r_) % 3 else s2)
    for i in range(6):
        for sx in (-1, 1):
            for r_ in range(4):
                part("box", (sx * 0.46, -0.28 + 0.112 * i, 0.13 + 0.1 * r_), (0.1, 0.107, 0.095), "x", st if (i + r_) % 3 else s2)
    for i in range(8):
        if i % 2 == 0:
            for y in (0.36, -0.36):
                part("box", (-0.42 + 0.12 * i, y, 0.52), (0.1, 0.11, 0.08), "x", st)
    for sx in (-1, 1):
        for sy in (-1, 1):
            part("cyl", (sx * 0.46, sy * 0.36, 0.3), (0.26, 0.26, 0.52), "x", st, seg=12, taper=0.9)
            for k in range(6):
                a = 2 * PI * k / 6
                part("box", (sx * 0.46 + math.cos(a) * 0.1, sy * 0.36 + math.sin(a) * 0.1, 0.6), (0.06, 0.07, 0.09), "x", s2, rot=(0, 0, math.degrees(a)))
    part("box", (0, 0.37, 0.22), (0.2, 0.05, 0.3), "x", m["wood2"]); part("sphere", (0, 0.36, 0.37), (0.24, 0.09, 0.16), "x", s2, seg=12)
    for sx in (-1, 1):
        part("cyl", (sx * 0.24, 0.4, 0.5), (0.07, 0.07, 0.24), "x", m["iron"], rot=(-80, 0, 0), seg=10)
    part("box", (0, -0.08, 0.36), (0.42, 0.34, 0.5), "x", m["white"]); _pyramid(0.6, 0.56, 0.48, 0.2, m["tile"], lift=0.02)
    part("cyl", (0, -0.08, 1.02), (0.02, 0.02, 0.5), "x", m["wood2"], seg=6); part("box", (0.12, -0.08, 1.22), (0.22, 0.012, 0.06), "x", m["red"]); part("box", (0.12, -0.08, 1.16), (0.22, 0.012, 0.06), "x", m["white"])
    return 1.25


def beringin(m):
    bark = tag(mat("#6a5440", rough=0.9), var=0.2)
    r = random.Random(7)
    for k in range(7):
        a = 2 * PI * k / 7
        trunk([(math.cos(a) * 0.3, math.sin(a) * 0.3, 0), (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.24), (math.cos(a + 0.6) * 0.05, math.sin(a + 0.6) * 0.05, 0.7)], 0.06, 0.07, bark, tris=110)
    for k in range(5):
        a = 2 * PI * k / 5 + 0.3
        trunk([(0, 0, 0.6), (math.cos(a) * 0.3, math.sin(a) * 0.3, 0.9)], 0.06, 0.03, bark, tris=70)
    cl = [((math.cos(i * 2.4) * 0.42 * (0.5 + 0.5 * (i % 3) / 2), math.sin(i * 2.4) * 0.42 * (0.5 + 0.5 * (i % 3) / 2), 0.98 + 0.09 * (i % 3)), (0.5, 0.5, 0.36)) for i in range(11)]
    cr = foliage(cl, leafmat("#33703a"), tris=520, lump=0.07, scale=0.12)
    leafy(cr, leafmat("#417f3c"), n=210, ln=0.16, w=0.09, seed=1, zmin=0.7); leafy(cr, leafmat("#62a048"), n=100, ln=0.15, w=0.08, seed=2, up=0.7, zmin=1.05)
    for k in range(18):       # akar gantung
        a, d = r.uniform(0, 2 * PI), r.uniform(0.24, 0.5)
        x, y, l = math.cos(a) * d, math.sin(a) * d, r.uniform(0.3, 0.75)
        tube([(x, y, 0.95), (x + 0.015, y, 0.95 - l * 0.5), (x, y + 0.01, 0.95 - l)], 0.011, "x", bark, res=2, taper=(1, 0.5))
    for k in range(10):       # kain poleng penanda pohon keramat
        a = 2 * PI * k / 10
        part("box", (math.cos(a) * 0.15, math.sin(a) * 0.15, 0.42), (0.03, 0.1, 0.11), "x", m["white"] if k % 2 else m["ijuk"], rot=(0, 0, math.degrees(a)))
    return 1.4


def rumah_julang(m):
    _stilts(m, 0.8, 0.5, 0.2, nx=4, ny=3)
    part("box", (0, 0, 0.22), (0.96, 0.64, 0.04), "x", m["bamboo2"])
    _walls(m, 0.86, 0.52, 0.24, 0.52, m["bamboo"], m["wood2"], m["wood2"], cols=4)
    v = [(-0.56, 0, 0), (-0.36, 0, 0)]
    prof = [(-0.66, 0.56), (-0.4, 0.55), (-0.18, 0.74), (0, 0.9), (0.18, 0.74), (0.4, 0.55), (0.66, 0.56)]      # julang ngapak: sayap terbentang
    vs = [(x, y, z + o) for o in (0, -0.035) for x, z in prof for y in (-0.42, 0.42)]
    q = len(prof) * 2
    fs = []
    for i in range(len(prof) - 1):
        a = i * 2
        fs += [(a, a + 2, a + 3, a + 1), (q + a + 1, q + a + 3, q + a + 2, q + a), (a, q + a, q + a + 2, a + 2), (a + 3, q + a + 3, q + a + 1, a + 1)]
    fs += [(1, q + 1, q, 0), (q - 2, 2 * q - 2, 2 * q - 1, q - 1)]
    mesh_part(vs, fs, m["ijuk"], smooth=False, name="atap")
    for sy in (-1, 1):
        for i in range(len(prof) - 1):
            beam((prof[i][0], sy * 0.42, prof[i][1]), (prof[i + 1][0], sy * 0.42, prof[i + 1][1]), 0.03, m["wood"])
        for sx in (-1, 1):
            beam((0, sy * 0.42, 0.88), (sx * 0.08, sy * 0.42, 1.02), 0.028, m["wood"])       # capit hurang di puncak
    ladder(0, 0.38, 0, 0.22, m["wood"], m["wood2"]); barrels(0.42, 0.42, 0, m["wood"], m["iron"], n=1)
    return 1.05


def tugu_pahlawan(m):
    for k, w in enumerate((0.9, 0.74, 0.56)):
        part("cyl", (0, 0, 0.03 + 0.06 * k), (w, w, 0.06), "x", m["stone"] if k % 2 else m["stone2"], seg=10)
    part("cyl", (0, 0, 0.86), (0.27, 0.27, 1.36), "x", m["white"], seg=10, taper=0.55)
    for k in range(10):
        a = 2 * PI * k / 10
        beam((math.cos(a) * 0.135, math.sin(a) * 0.135, 0.18), (math.cos(a) * 0.075, math.sin(a) * 0.075, 1.52), 0.018, m["stone"])
    for z, r_ in ((0.24, 0.3), (1.5, 0.18)):
        part("cyl", (0, 0, z), (r_, r_, 0.05), "x", m["gold"], seg=10)
    part("cone", (0, 0, 1.6), (0.13, 0.13, 0.16), "x", m["gold"], seg=10)
    for sd in (-1, 1):
        flag(m, sd * 0.36, 0.1, 0.12, m["red"], h=0.55, col2=m["white"])
    return 1.65


def gajah(m):
    g, g2 = mat("#86807a", rough=0.9), mat("#6e6862", rough=0.9)
    el = [("x", (0, 0, 0.5), (0.4, 0.66, 0.42), (0, 0, 0)), ("x", (0, 0.36, 0.62), (0.3, 0.3, 0.32), (0, 0, 0)), ("x", (0, 0.42, 0.72), (0.24, 0.2, 0.14), (0, 0, 0))]
    el += seg("x", (0, 0.5, 0.56), (0, 0.58, 0.2), 0.055, 0.032) + seg("x", (0, 0.58, 0.2), (0, 0.66, 0.13), 0.032, 0.026)
    for sx in (-1, 1):
        for y in (0.2, -0.22):
            el += seg("x", (sx * 0.12, y, 0.4), (sx * 0.12, y, 0.05), 0.075, 0.07)
    blob(el, g, tris=1500)
    for sx in (-1, 1):
        part("sphere", (sx * 0.2, 0.3, 0.6), (0.05, 0.2, 0.27), "x", g2, rot=(0, sx * 12, sx * 28), seg=12)
        tube([(sx * 0.075, 0.48, 0.52), (sx * 0.09, 0.6, 0.45), (sx * 0.075, 0.68, 0.5)], 0.02, "x", m["white"], res=4, taper=(1, 0.2))
        part("sphere", (sx * 0.115, 0.475, 0.66), (0.03, 0.03, 0.035), "x", m["ijuk"], seg=6)
        for y in (0.2, -0.22):
            part("cyl", (sx * 0.12, y, 0.02), (0.165, 0.165, 0.03), "x", g2, seg=12)
    tube([(0, -0.32, 0.56), (0, -0.4, 0.42), (0.02, -0.4, 0.28)], 0.014, "x", g2, res=3)
    part("cyl", (0, -0.02, 0.72), (0.34, 0.4, 0.035), "x", m["red"], seg=16)       # pelana upacara Lampung
    for sx in (-1, 1):
        part("box", (sx * 0.2, -0.02, 0.6), (0.025, 0.34, 0.26), "x", m["red"], rot=(0, sx * 10, 0)); part("box", (sx * 0.215, -0.02, 0.49), (0.028, 0.35, 0.03), "x", m["gold"], rot=(0, sx * 10, 0))
    part("cone", (0, 0.44, 0.83), (0.16, 0.12, 0.12), "x", m["gold"], seg=5)
    return 0.9


def komodo(m):
    k1 = mat("#75705a", rough=0.9)
    rock((0, 0, 0), (1.1, 0.8, 0.26), tag(m["stone"], moss="#8a8a4a"), seed=9, tris=320)
    z = 0.23
    el = seg("x", (-0.12, -0.12, z + 0.1), (0.16, 0.12, z + 0.12), 0.115, 0.1) + seg("x", (0.16, 0.12, z + 0.12), (0.36, 0.26, z + 0.2), 0.08, 0.06) + [("x", (0.44, 0.31, z + 0.21), (0.2, 0.12, 0.1), (0, 0, 32))]
    el += seg("x", (-0.12, -0.12, z + 0.1), (-0.42, -0.1, z + 0.04), 0.09, 0.05) + seg("x", (-0.42, -0.1, z + 0.04), (-0.5, 0.2, z - 0.03), 0.05, 0.02)
    for a, s in (((0.12, 0.09), 1), ((-0.12, -0.12), 1), ((0.12, 0.09), -1), ((-0.12, -0.12), -1)):
        ox, oy = -0.62 * s, 0.78 * s
        el += seg("x", (a[0] + ox * 0.12, a[1] + oy * 0.12, z + 0.08), (a[0] + ox * 0.27, a[1] + oy * 0.27, z - 0.02), 0.045, 0.035)
    blob(el, k1, tris=1500, res=0.014)
    for i in range(12):
        t = i / 11
        x, y = -0.36 + 0.66 * t, -0.13 + 0.34 * t ** 1.4
        part("cone", (x, y, z + 0.17 + 0.06 * math.sin(PI * t)), (0.035, 0.035, 0.06), "x", m["wood2"], seg=4)
    part("sphere", (0.5, 0.39, z + 0.245), (0.025, 0.025, 0.025), "x", mat("#ffc83a", glow=0.8), seg=6)
    tube([(0.53, 0.37, z + 0.19), (0.6, 0.41, z + 0.18), (0.66, 0.47, z + 0.2)], 0.008, "x", m["red"], res=2)
    return 0.6


def gunung(m):
    """Gunung berapi berlereng beralur (Bromo/Semeru): kaki hijau, badan batu, puncak abu, kawah menyala redup."""
    import math as M_
    r = random.Random(11)
    N, prof = 40, [(1.32, 0.0), (1.12, 0.16), (0.92, 0.36), (0.72, 0.62), (0.55, 0.9), (0.41, 1.16), (0.31, 1.36), (0.26, 1.46), (0.19, 1.40), (0.10, 1.30)]
    ph = [r.uniform(0, 6.28) for _ in range(4)]
    def P(k, i):
        a = 2 * PI * i / N
        rad, z = prof[k]
        t = k / 7
        groove = 0.10 * M_.sin(a * 7 + ph[0] + z * 1.2) + 0.06 * M_.sin(a * 13 + ph[1] - z * 2) + 0.05 * M_.sin(a * 3 + ph[2])
        amp = 0.45 + 0.9 * M_.sin(min(1.0, t) * PI)
        rr = rad * (1 + groove * amp * (1 if k < 8 else 0.3))
        zz = z + (0.05 * M_.sin(a * 5 + ph[3]) if k in (6, 7) else 0.0)
        return (rr * M_.cos(a), rr * M_.sin(a) * 0.94, zz)
    bands = [(0, 2, tag(mat("#5f7f42", rough=0.95), moss="#4f7a3a")), (2, 5, tag(mat("#75695a", rough=0.95), moss="#6a7a48")), (5, 7, mat("#8f867a", rough=0.95)), (7, 9, mat("#3c3431", rough=0.9))]
    for k0, k1, mt in bands:
        v = [P(k, i) for k in range(k0, k1 + 1) for i in range(N)]
        f = [(q * N + i, q * N + (i + 1) % N, (q + 1) * N + (i + 1) % N, (q + 1) * N + i) for q in range(k1 - k0) for i in range(N)]
        mesh_part(v, f, mt, smooth=True, name="lereng")
    part("cyl", (0, 0, 1.32), (0.26, 0.25, 0.02), "x", mat("#ff7a2a", glow=1.2), seg=16)
    for i in range(16):       # bongkah di kaki & semak
        a, d = r.uniform(0, 2 * PI), r.uniform(1.05, 1.3)
        rock((M_.cos(a) * d, M_.sin(a) * d * 0.94, 0.0), (r.uniform(0.1, 0.22), r.uniform(0.1, 0.2), r.uniform(0.08, 0.16)), m["stone"], seed=i, tris=60)
    return 1.5


def sapi_karapan(m):
    """Sepasang sapi pacuan Madura berhias, kaleles (kereta kayu), dan joki."""
    hide, hide2 = mat("#8c4f2c", rough=0.8), mat("#a5673c", rough=0.8)
    for sx, cm in ((-1, hide), (1, hide2)):
        X = sx * 0.2
        el = [("x", (X, 0.1, 0.4), (0.23, 0.5, 0.25), (0, 0, 0)), ("x", (X, 0.27, 0.47), (0.2, 0.2, 0.22), (0, 0, 0)), ("x", (X, -0.1, 0.41), (0.22, 0.2, 0.23), (0, 0, 0))]
        el += seg("x", (X, 0.33, 0.48), (X, 0.45, 0.58), 0.075, 0.06) + [("x", (X, 0.5, 0.58), (0.12, 0.2, 0.12), (-18, 0, 0))]
        for y, dy in ((0.28, 0.12), (-0.1, -0.12)):     # kaki berlari
            for q in (-1, 1):
                el += seg("x", (X + q * 0.06, y, 0.32), (X + q * 0.06, y + dy * (1 if q > 0 else 0.3), 0.17), 0.04, 0.03) + seg("x", (X + q * 0.06, y + dy * (1 if q > 0 else 0.3), 0.17), (X + q * 0.06, y + dy * (1.2 if q > 0 else -0.3), 0.03), 0.03, 0.026)
        blob(el, cm, tris=1100, res=0.014)
        for q in (-1, 1):
            tube([(X + q * 0.04, 0.45, 0.64), (X + q * 0.11, 0.45, 0.68), (X + q * 0.11, 0.47, 0.77)], 0.017, "x", m["white"], res=3, taper=(1, 0.3))
            part("sphere", (X + q * 0.055, 0.54, 0.605), (0.024, 0.024, 0.026), "x", m["ijuk"], seg=6)
            part("sphere", (X + q * 0.08, 0.43, 0.6), (0.07, 0.03, 0.045), "x", cm, rot=(0, q * 20, 0), seg=8)
        part("sphere", (X, 0.595, 0.55), (0.075, 0.05, 0.06), "x", m["ijuk"], seg=8)
        part("cyl", (X, 0.36, 0.52), (0.2, 0.2, 0.035), "x", m["red"], rot=(-50, 0, 0), seg=14)       # kalung kain
        part("sphere", (X, 0.42, 0.42), (0.05, 0.05, 0.055), "x", m["gold"], seg=8)                     # genta
        part("cyl", (X, 0.05, 0.42), (0.265, 0.27, 0.12), "x", m["red"], rot=(90, 0, 0), seg=16)        # selempang punggung
        for q in (-0.055, 0.055):
            part("cyl", (X, 0.05 + q, 0.42), (0.272, 0.277, 0.014), "x", m["gold"], rot=(90, 0, 0), seg=16)
        part("box", (X, 0.505, 0.66), (0.07, 0.02, 0.07), "x", m["gold"], rot=(0, 45, 0))
        tube([(X, -0.2, 0.46), (X + sx * 0.03, -0.3, 0.42), (X + sx * 0.02, -0.33, 0.28)], 0.012, "x", cm, res=3)
    part("box", (0, 0.3, 0.6), (0.62, 0.045, 0.045), "x", m["wood2"])          # pasangan (kuk)
    for sx in (-1, 1):
        part("cone", (sx * 0.31, 0.3, 0.62), (0.05, 0.05, 0.12), "x", m["gold"], seg=6)
    tube([(0, 0.3, 0.58), (0, 0.0, 0.36), (0, -0.52, 0.09)], 0.026, "x", m["wood"], res=4)     # batang kaleles
    for sx in (-1, 1):
        tube([(sx * 0.05, 0.05, 0.36), (sx * 0.12, -0.3, 0.18), (sx * 0.1, -0.56, 0.06)], 0.018, "x", m["wood2"], res=3)
    part("box", (0, -0.48, 0.1), (0.3, 0.05, 0.035), "x", m["wood2"])
    sk = mat("#a8704a", rough=0.7)       # joki
    blob([("x", (0, -0.44, 0.42), (0.12, 0.1, 0.2), (18, 0, 0))] + seg("x", (0.03, -0.44, 0.33), (0.05, -0.38, 0.24), 0.04, 0.035) + seg("x", (0.05, -0.38, 0.24), (0.05, -0.47, 0.13), 0.035, 0.028)
         + seg("x", (-0.03, -0.44, 0.33), (-0.05, -0.38, 0.24), 0.04, 0.035) + seg("x", (-0.05, -0.38, 0.24), (-0.05, -0.47, 0.13), 0.035, 0.028), m["red"], tris=420, res=0.012)
    blob([("x", (0, -0.4, 0.585), (0.1, 0.1, 0.115), (0, 0, 0))] + seg("x", (0.05, -0.42, 0.5), (0.1, -0.28, 0.46), 0.026, 0.02) + seg("x", (-0.05, -0.42, 0.5), (-0.1, -0.3, 0.52), 0.026, 0.02), sk, tris=300, res=0.012)
    part("cyl", (0, -0.4, 0.625), (0.112, 0.112, 0.03), "x", m["gold"], seg=12)
    tube([(-0.1, -0.3, 0.52), (-0.13, -0.18, 0.62), (-0.12, -0.05, 0.6)], 0.008, "x", m["wood2"], res=2)
    return 0.8


def enggang(m):
    """Tiang ukir Dayak dengan enggang gading membentangkan sayap di puncaknya."""
    black, cream, casq = mat("#1d1a1c", rough=0.7), mat("#efe6cf", rough=0.8), mat("#e0852a", rough=0.5)
    rock((0, 0, 0), (0.6, 0.5, 0.14), tag(m["stone"], moss="#5a8a3a"), seed=5)
    part("cyl", (0, 0, 0.42), (0.13, 0.13, 0.78), "x", m["wood2"], seg=12)
    for i, c in enumerate(("red", "gold", "white", "gold", "red")):
        part("cyl", (0, 0, 0.16 + 0.13 * i), (0.165, 0.165, 0.035), "x", m[c], seg=12)
    for sx in (-1, 1):       # sulur ukir
        tube([(sx * 0.06, 0.05, 0.3), (sx * 0.2, 0.05, 0.36), (sx * 0.2, 0.05, 0.5), (sx * 0.11, 0.05, 0.47)], 0.018, "x", m["gold"], res=4, taper=(1, 0.5))
    part("cyl", (0, 0, 0.82), (0.26, 0.26, 0.05), "x", m["wood"], seg=14)
    z = 0.98
    blob([("x", (0, -0.02, z), (0.19, 0.3, 0.2), (24, 0, 0))] + seg("x", (0, 0.08, z + 0.08), (0, 0.15, z + 0.25), 0.06, 0.045), black, tris=700, res=0.012)
    part("sphere", (0, -0.03, z - 0.055), (0.17, 0.24, 0.13), "x", cream, seg=12)
    blob([("x", (0, 0.17, z + 0.29), (0.12, 0.14, 0.12), (0, 0, 0))], cream, tris=220, res=0.01)
    tube([(0, 0.21, z + 0.29), (0, 0.33, z + 0.27), (0, 0.42, z + 0.19)], 0.036, "x", casq, res=5, taper=(1.1, 0.25))
    tube([(0, 0.15, z + 0.37), (0, 0.25, z + 0.39), (0, 0.32, z + 0.36)], 0.032, "x", m["red"], res=4, taper=(1.0, 0.5))
    for sx in (-1, 1):
        part("sphere", (sx * 0.05, 0.215, z + 0.31), (0.028, 0.028, 0.03), "x", m["red"], seg=8)
        part("sphere", (sx * 0.06, 0.225, z + 0.31), (0.014, 0.014, 0.016), "x", m["ijuk"], seg=6)
        for k in range(7):    # bulu sayap mengipas
            a = 12 + 17 * k
            ln = 0.5 - 0.035 * k
            dx, dz = math.cos(math.radians(a - 18)) * ln / 2, math.sin(math.radians(a - 18)) * ln / 2
            part("sphere", (sx * (0.08 + dx), -0.06 - 0.012 * k, z + 0.07 + dz), (ln, 0.022, 0.085), "x", cream if k % 2 == 0 and k < 5 else black, rot=(0, -sx * (a - 18), 0), seg=10)
    for k in range(5):        # ekor hitam-putih
        part("sphere", ((k - 2) * 0.05, -0.27, z - 0.16), (0.065, 0.03, 0.36), "x", cream if k in (1, 3) else black, rot=(-38, (k - 2) * 9, 0), seg=8)
    return 1.35


def sigale(m):
    """Sigale-gale: boneka kayu Batak berulos di atas peti berukir gorga."""
    wood, skin = m["wood"], mat("#9a6a42", rough=0.7)
    dark = mat("#241d1f", rough=0.8)
    part("box", (0, 0, 0.05), (0.74, 0.5, 0.1), "x", m["stone"])
    part("box", (0, 0, 0.2), (0.62, 0.38, 0.2), "x", m["wood2"])
    for sy in (-1, 1):
        for i in range(5):    # gorga merah-putih-hitam
            part("box", (-0.24 + 0.12 * i, sy * 0.195, 0.2), (0.09, 0.02, 0.12), "x", (m["red"], m["white"], dark)[i % 3])
        part("box", (0, sy * 0.2, 0.285), (0.64, 0.02, 0.025), "x", m["gold"])
    for sx in (-1, 1):
        for w in (-0.13, 0.13):
            part("cyl", (sx * 0.27, w, 0.06), (0.13, 0.13, 0.05), "x", wood, rot=(0, 90, 0), seg=12)
    z = 0.3
    lathe((0, 0), [(0.15, z + 0.0), (0.135, z + 0.18), (0.115, z + 0.34)], "x", dark, folds=6, amp=0.06, ry=0.8, name="sarung")
    for q, c in ((0.05, "red"), (0.1, "white"), (0.15, "red")):
        lathe((0, 0), [(0.153 - 0.06 * q, z + q), (0.152 - 0.06 * q, z + q + 0.02)], "x", m[c], folds=6, amp=0.06, ry=0.8, solid=0.004, name="lis")
    blob([("x", (0, 0, z + 0.44), (0.25, 0.17, 0.26), (0, 0, 0))], dark, tris=300, res=0.012)
    part("cyl", (0, 0.0, z + 0.45), (0.27, 0.19, 0.05), "x", m["red"], rot=(0, 38, 0), seg=18)      # ulos
    part("box", (0.13, 0.05, z + 0.3), (0.09, 0.02, 0.24), "x", m["red"], rot=(0, 6, 0))
    for k in range(4):
        part("box", (0.1 + 0.022 * k, 0.05, z + 0.165), (0.008, 0.012, 0.05), "x", m["white"])
    blob([("x", (0, 0.015, z + 0.68), (0.145, 0.15, 0.17), (0, 0, 0)), ("x", (0, 0.0, z + 0.57), (0.07, 0.07, 0.07), (0, 0, 0))], skin, tris=420, res=0.01)
    for sx in (-1, 1):
        blob(seg("x", (sx * 0.12, 0, z + 0.53), (sx * 0.22, 0.07, z + 0.42), 0.032, 0.027), dark, tris=120, res=0.01)
        blob(seg("x", (sx * 0.22, 0.07, z + 0.42), (sx * 0.17, 0.21, z + 0.5), 0.024, 0.02) + [("x", (sx * 0.165, 0.235, z + 0.515), (0.05, 0.05, 0.05), (0, 0, 0))], skin, tris=140, res=0.01)
        part("sphere", (sx * 0.034, 0.088, z + 0.7), (0.032, 0.016, 0.022), "x", m["white"], seg=8)
        part("sphere", (sx * 0.034, 0.096, z + 0.7), (0.014, 0.01, 0.016), "x", dark, seg=6)
        part("box", (sx * 0.036, 0.088, z + 0.727), (0.045, 0.012, 0.008), "x", dark, rot=(0, sx * 8, 0))
        part("sphere", (sx * 0.076, 0.01, z + 0.69), (0.02, 0.04, 0.05), "x", skin, seg=8)
    part("cone", (0, 0.095, z + 0.68), (0.026, 0.035, 0.05), "x", skin, seg=6)
    part("box", (0, 0.086, z + 0.645), (0.05, 0.012, 0.01), "x", m["red"])
    part("cyl", (0, 0.005, z + 0.765), (0.165, 0.165, 0.055), "x", dark, seg=16)      # ikat kepala tali-tali
    for q, c in ((0.745, "red"), (0.785, "white")):
        part("cyl", (0, 0.005, z + q), (0.17, 0.17, 0.012), "x", m[c], seg=16)
    return 1.1


KINDS = {"gunung": gunung, "sapi_karapan": sapi_karapan, "enggang": enggang, "sigale": sigale, "gerbang": gerbang, "prasasti": prasasti, "rumah_gadang": rumah_gadang, "jam_gadang": jam_gadang, "rumah_limas": rumah_limas, "monas": monas,
         "prambanan": prambanan, "joglo": joglo, "candi_bentar": candi_bentar_, "patung_poleng": patung_poleng, "megalit": megalit, "karang": karang,
         "rumah_betang": rumah_betang, "sapundu": sapundu, "tongkonan": tongkonan, "karst": karst, "honai": honai, "patung_asmat": patung_asmat,
         "menara_ampera": menara_ampera, "ondel_ondel": ondel_ondel, "mbaru_niang": mbaru_niang, "pinisi": pinisi, "benteng": benteng, "beringin": beringin,
         "rumah_julang": rumah_julang, "tugu_pahlawan": tugu_pahlawan, "gajah": gajah, "komodo": komodo}


def build(kind):
    h = KINDS[kind](M())
    ob = group("prop")
    return dict(static=True, objs=[ob], angles=(28, 205), target=(0, 0, h * 0.45), dist=max(2.2, h * 1.9), wind=None, tex=1024)
