"""26 landmark ikonik provinsi (env_lm_<nama>): bangunan adat, monumen, hewan & benda khas. Dilihat dari jauh
di sekeliling peta, jadi siluet & warna khas lebih penting daripada detail kecil."""
from ntd_lib import *


def curve_roof(mt, L, w, z0, rise, tips=1.0, n=9, thick=0.05, axis="y"):
    """Atap pelana melengkung (gonjong / perahu): ujung naik tinggi seperti tanduk."""
    for i in range(n):
        t = (i / (n - 1)) * 2 - 1
        z = z0 + rise * (abs(t) ** 2.2) * tips
        pos = (0, t * L / 2, z) if axis == "y" else (t * L / 2, 0, z)
        tilt = math.degrees(math.atan(2.2 * rise * tips * abs(t) ** 1.2 / (L / 2))) * (1 if t > 0 else -1)
        rot = (tilt, 0, 0) if axis == "y" else (0, -tilt, 0)
        for sd in (1, -1):  # dua sisi atap
            off = (sd * w * 0.25, 0, -w * 0.12) if axis == "y" else (0, sd * w * 0.25, -w * 0.12)
            part("box", (pos[0] + off[0], pos[1] + off[1], pos[2] + off[2]), (w * 0.55, L / n * 1.15, thick) if axis == "y" else (L / n * 1.15, w * 0.55, thick),
                 "x", mt, rot=(rot[0], (sd * 28 if axis == "y" else rot[1]), 0) if axis == "y" else (sd * -28, rot[1], 0))


def stilts(mt, L, W, h, nx=3, ny=2, r=0.05):
    for i in range(nx):
        for j in range(ny):
            part("cyl", ((i / (nx - 1) - 0.5) * L, (j / (ny - 1) - 0.5) * W, h / 2), (r, r, h), "x", mt, seg=6)


def build(name):
    wood, wood2, dark = mat("#7a5232", rough=0.8), mat("#5a3a22", rough=0.85), mat("#2a2220", rough=0.85)
    white, gold, red = mat("#f2ede2", rough=0.7), mat("#e8b83a", rough=0.3, metal=0.7), mat("#a8322a", rough=0.7)
    ijuk, stone, thatch = mat("#2a2420", rough=0.95), mat("#9a948a", rough=0.9), mat("#c8a868", rough=0.95)
    target, dist = (0, 0, 0.6), 3.4
    if name == "rumah_gadang":  # Minangkabau: atap gonjong bertingkat
        stilts(wood2, 1.6, 0.7, 0.35, nx=4)
        part("box", (0, 0, 0.6), (1.7, 0.8, 0.5), "x", red)
        for k in range(4):
            part("box", (0, 0.405, 0.48 + 0.1 * k), (1.7, 0.01, 0.04), "x", gold)
        for x in (-0.55, 0.0, 0.55):
            part("box", (x, 0, 0.92), (0.6, 0.86, 0.06), "x", ijuk)
        curve_roof(ijuk, 1.9, 0.9, 1.05, 0.45, axis="x")
        for x in (-0.95, 0.95, -0.45, 0.45):
            part("cone", (x, 0, 1.55 if abs(x) > 0.6 else 1.25), (0.06, 0.06, 0.25), "x", gold, rot=(0, 15 if x > 0 else -15, 0), seg=6)
    elif name == "tongkonan":  # Toraja: atap perahu menjulang
        stilts(wood2, 0.9, 0.6, 0.45)
        part("box", (0, 0, 0.75), (1.0, 0.66, 0.55), "x", mat("#7a2a1a", rough=0.8))
        for k in range(3):
            part("box", (0, 0.335, 0.6 + 0.15 * k), (1.0, 0.01, 0.05), "x", mat("#e8d8a0") if k % 2 else dark)
        curve_roof(ijuk, 2.0, 0.85, 1.15, 0.6, tips=1.2, axis="x")
        part("cyl", (1.0, 0, 0.55), (0.06, 0.06, 1.1), "x", wood2, seg=6)
        for k in range(5):
            part("sphere", (1.0, 0.04, 0.3 + 0.18 * k), (0.12, 0.08, 0.08), "x", white, seg=6)   # tanduk kerbau
    elif name == "rumah_bolon":  # Batak: rumah panggung berukir dan bubungan melengkung
        from tower_kit import saddle
        from ntd_static import tag
        timber = tag(mat("#76513b", rough=0.9), var=0.16, hi=0.17)
        carved = tag(mat("#973e2e", rough=0.85), var=0.09, hi=0.16)
        roof = tag(mat("#45372c", rough=0.93), var=0.20, hi=0.13)
        ivory = mat("#e0c9a0", rough=0.9)
        stone = tag(mat("#69665c", rough=0.95), var=0.15, hi=0.15)
        for x in (-0.62,0,0.62):
            for y in (-0.34,0.34):
                part("cyl", (x,y,0.07), (0.16,0.16,0.14), "x", stone, seg=8)
                part("box", (x,y,0.30), (0.11,0.11,0.36), "x", timber)
        part("box", (0,0,0.48), (1.62,0.98,0.12), "x", timber)
        part("box", (0,0,0.76), (1.48,0.84,0.48), "x", carved)
        # Lisplang, pintu, dua panel jendela, dan ornamen gorga abstrak merah-putih.
        for y in (-0.43,0.43):
            part("box", (0,y,0.58), (1.5,0.035,0.07), "x", ivory)
            part("box", (0,y,0.96), (1.5,0.035,0.07), "x", ivory)
            for x in (-0.48,0.48):
                part("box", (x,y*1.02,0.78), (0.28,0.028,0.22), "x", timber)
            for x in (-0.67,-0.34,0.34,0.67):
                part("box", (x,y*1.05,0.72), (0.045,0.028,0.15), "x", ivory, rot=(0,40,0))
        part("box", (0,0.438,0.70), (0.26,0.045,0.34), "x", timber)
        part("box", (0,0.464,0.70), (0.045,0.02,0.295), "x", ivory)
        for sd in (-1,1):
            part("box", (sd*0.745,0,0.83), (0.045,0.80,0.30), "x", ivory)
            part("box", (sd*0.75,0,0.83), (0.048,0.72,0.08), "x", carved)
        # Satu shell mesh berkesinambungan; tidak ada panel atap terlepas.
        saddle((0,0,0.99), 1.78, 1.10, 0.38, 0.20, roof, n=18, k=6, horn=0.08, droop=0.9, thick=0.045)
        for k in range(4):
            part("box", (0,0.54+0.095*k,0.42-0.10*k), (0.28,0.24,0.10), "x", timber)
        target, dist = (0,0,0.77), 3.6
    elif name == "mbaru_niang":  # Flores: rumah kerucut tinggi
        part("cone", (0, 0, 0.0), (1.3, 1.3, 1.7), "x", thatch, seg=16)
        part("cone", (0, 0, 1.4), (0.3, 0.3, 0.5), "x", ijuk, seg=12)
        part("box", (0, 0.58, 0.2), (0.2, 0.05, 0.3), "x", dark)
        target = (0, 0, 0.8)
    elif name == "honai":  # Papua: rumah bundar beratap jerami
        part("cyl", (0, 0, 0.3), (1.0, 1.0, 0.6), "x", wood2, seg=16)
        part("sphere", (0, 0, 0.62), (1.25, 1.25, 0.9), "x", thatch, seg=16)
        part("box", (0, 0.48, 0.2), (0.22, 0.06, 0.34), "x", dark)
        target = (0, 0, 0.5)
    elif name == "rumah_betang":  # Kalimantan: rumah panjang panggung
        stilts(wood2, 2.4, 0.6, 0.6, nx=6)
        part("box", (0, 0, 0.85), (2.5, 0.7, 0.45), "x", wood)
        for k in range(6):
            part("box", (-1.0 + 0.4 * k, 0.355, 0.85), (0.14, 0.01, 0.22), "x", dark)
        part("cone", (0, 0, 1.07), (3.6, 1.0, 0.5), "x", mat("#4a3a2a"), rot=(0, 0, 45), seg=4)
        part("box", (0, 0.55, 0.3), (0.3, 0.5, 0.04), "x", wood2, rot=(40, 0, 0))
        dist = 4.2
    elif name == "rumah_limas":  # Palembang: limas bertingkat
        stilts(wood2, 1.3, 0.9, 0.4)
        for k in range(3):
            part("box", (0, -0.1 * k, 0.5 + 0.12 * k), (1.4, 1.0 - 0.2 * k, 0.12), "x", wood)
        part("box", (0, 0, 0.85), (1.2, 0.8, 0.5), "x", mat("#8a3a1a"))
        part("cone", (0, 0, 1.1), (1.9, 1.3, 0.6), "x", mat("#5a3a2a"), rot=(0, 0, 45), seg=4)
        mirror("cone", (0.3, 0, 1.62), (0.05, 0.05, 0.2), "x", gold, sided=False, seg=6)
    elif name == "rumah_julang":  # Sunda: atap julang ngapak (sayap terbentang)
        stilts(stone, 1.0, 0.7, 0.25)
        part("box", (0, 0, 0.5), (1.1, 0.75, 0.45), "x", mat("#c8a878"))
        part("cone", (0, 0, 0.72), (1.6, 1.2, 0.6), "x", ijuk, rot=(0, 0, 45), seg=4)
        for sd in (1, -1):
            part("box", (sd * 0.9, 0, 0.78), (0.5, 1.0, 0.04), "x", ijuk, rot=(0, sd * -18, 0))
    elif name == "joglo":  # Jawa: pendopo atap joglo
        for x in (-0.6, 0.6):
            for y in (-0.5, 0.5):
                part("cyl", (x, y, 0.4), (0.07, 0.07, 0.8), "x", wood2, seg=8)
        part("box", (0, 0, 0.05), (1.6, 1.3, 0.1), "x", stone)
        part("cone", (0, 0, 0.75), (2.4, 2.0, 0.4), "x", mat("#8a3a2a"), rot=(0, 0, 45), seg=4)
        part("cone", (0, 0, 0.95), (1.1, 0.8, 0.7), "x", mat("#8a3a2a"), rot=(0, 0, 45), seg=4)
    elif name == "masjid_kubah":  # miniatur stylized Aceh, terinspirasi arsitektur masjid berkubah
        from ntd_static import tag
        plaster = tag(mat("#d6c9b2", rough=0.88), var=0.055, hi=0.13)
        trim = tag(mat("#ad9066", rough=0.8), var=0.11, hi=0.16)
        sandstone = tag(mat("#74756a", rough=0.9), var=0.13, hi=0.18)
        roof = tag(mat("#263d45", rough=0.54), var=0.06, hi=0.20)
        recess = mat("#303e3d", rough=0.9)
        gold = mat("#d2aa62", rough=0.42, metal=0.35)
        part("box", (0,0,0.07), (1.95,1.45,0.14), "x", sandstone)
        part("box", (0,0,0.16), (1.82,1.32,0.10), "x", trim)
        part("box", (0,0,0.59), (1.66,1.2,0.78), "x", plaster)
        part("box", (0,0,1.02), (1.78,1.27,0.10), "x", trim)
        part("box", (0,0,1.1), (1.73,1.22,0.065), "x", roof)
        for i in range(5):
            x = (i-2)*0.30
            w = 0.22 if i==2 else 0.18
            part("box", (x,0.61,0.60), (w+0.07,0.045,0.52), "x", trim)
            part("box", (x,0.644,0.50), (w,0.025,0.38), "x", recess)
            part("sphere", (x,0.647,0.69), (w,0.025,w), "x", recess, seg=8)
        for sd in (-1,1):
            for x in (-0.74,0.74):
                part("box", (x,sd*0.61,0.63), (0.085,0.08,0.78), "x", trim)
            for x in (-0.46,0.46):
                part("box", (x,sd*0.612,0.58), (0.10,0.025,0.32), "x", recess)
        for x,diam,height in ((0,0.77,0.47),(-0.57,0.39,0.26),(0.57,0.39,0.26)):
            part("cyl", (x,0,1.18), (diam*0.94,diam*0.94,0.12), "x", trim, seg=16)
            part("sphere", (x,0,1.29), (diam,diam,height), "x", roof, seg=16)
            part("cone", (x,0,1.29+height*0.32), (diam*0.62,diam*0.62,height*0.60), "x", roof, seg=16)
            part("cone", (x,0,1.29+height*0.76), (0.05,0.05,0.15), "x", gold, seg=8)
        for x in (-0.94,0.94):
            part("cyl", (x,0.43,0.23), (0.24,0.24,0.31), "x", sandstone, seg=10)
            part("cyl", (x,0.43,0.85), (0.15,0.15,1.01), "x", plaster, seg=12)
            part("cyl", (x,0.43,1.33), (0.26,0.26,0.085), "x", gold, seg=12)
            part("cone", (x,0.43,1.41), (0.25,0.25,0.34), "x", roof, seg=12)
            part("cone", (x,0.43,1.62), (0.04,0.04,0.12), "x", gold, seg=8)
        for k in range(3):
            part("box", (0,0.76+0.06*k,0.045+0.035*(2-k)), (0.46+0.12*k,0.20,0.08), "x", sandstone)
        target, dist = (0,0,0.85), 4.0
    elif name == "jam_gadang":  # Bukittinggi
        part("box", (0, 0, 0.15), (0.9, 0.9, 0.3), "x", stone)
        part("box", (0, 0, 1.2), (0.6, 0.6, 1.9), "x", white)
        for sd in range(4):
            a = PI / 2 * sd
            part("cyl", (math.cos(a) * 0.31, math.sin(a) * 0.31, 1.8), (0.32, 0.32, 0.02), "x", white, rot=(90, 0, math.degrees(a) + 90), seg=16)
        curve_roof(mat("#7a1a1a"), 0.9, 0.8, 2.35, 0.25, axis="x")
        curve_roof(mat("#7a1a1a"), 0.9, 0.8, 2.35, 0.25, axis="y")
        target, dist = (0, 0, 1.2), 4.4
    elif name == "monas":  # Monumen Nasional
        part("box", (0, 0, 0.1), (1.6, 1.6, 0.2), "x", stone)
        part("cyl", (0, 0, 0.35), (1.2, 1.2, 0.3), "x", white, taper=0.85, rot=(0, 0, 45), seg=4)
        part("cyl", (0, 0, 1.4), (0.36, 0.36, 2.2), "x", white, taper=0.6, rot=(0, 0, 45), seg=4)
        part("cyl", (0, 0, 2.55), (0.4, 0.4, 0.1), "x", white, seg=12)
        part("cone", (0, 0, 2.6), (0.2, 0.2, 0.45), "x", mat("#ffcf3a", glow=1.2, rough=0.3, metal=0.8), seg=10)
        target, dist = (0, 0, 1.3), 5.0
    elif name == "prambanan":  # candi Hindu runcing
        for k in range(6):
            w = 1.2 - 0.17 * k
            part("box", (0, 0, 0.15 + 0.3 * k), (w, w, 0.3), "x", mat("#7a746a", rough=0.95) if k % 2 else stone)
            for sd in range(4):
                a = PI / 2 * sd + PI / 4
                part("cone", (math.cos(a) * w * 0.6, math.sin(a) * w * 0.6, 0.32 + 0.3 * k), (0.08, 0.08, 0.2), "x", stone, seg=6)
        part("cone", (0, 0, 1.95), (0.22, 0.22, 0.6), "x", stone, seg=8)
        target, dist = (0, 0, 1.0), 4.2
    elif name == "gunung":  # gunung berapi berasap
        blob([("x", (0, 0, 0.5), (2.6, 2.4, 1.6), (0, 0, 0)), ("x", (0, 0, 1.2), (1.2, 1.1, 0.9), (0, 0, 0))], mat("#6a5a4e", rough=0.95), tris=900)
        part("cyl", (0, 0, 1.62), (0.5, 0.45, 0.05), "x", mat("#ff5a1a", glow=2.2), seg=14)
        for k in range(3):
            part("sphere", (0.1 * k, -0.05 * k, 1.9 + 0.35 * k), (0.5 + 0.15 * k, 0.45 + 0.15 * k, 0.35), "x", mat("#d8d4cc", rough=0.95), seg=10)
        target, dist = (0, 0, 1.0), 5.2
    elif name == "tugu_pahlawan":
        part("box", (0, 0, 0.15), (1.0, 1.0, 0.3), "x", stone)
        part("cyl", (0, 0, 1.2), (0.3, 0.3, 1.9), "x", white, taper=0.7, seg=10)
        for k in range(10):
            part("cyl", (0, 0, 0.4 + 0.18 * k), (0.31 - 0.009 * k, 0.31 - 0.009 * k, 0.02), "x", mat("#c8c0b0"), seg=10)
        target, dist = (0, 0, 1.0), 4.0
    elif name == "menara_ampera":  # Jembatan Ampera: dua menara merah
        for x in (-0.6, 0.6):
            part("box", (x, 0, 1.0), (0.24, 0.24, 2.0), "x", red)
            part("box", (x, 0, 2.05), (0.3, 0.3, 0.12), "x", red)
        part("box", (0, 0, 1.8), (1.4, 0.18, 0.18), "x", red)
        part("box", (0, 0, 0.5), (2.6, 0.5, 0.08), "x", mat("#5a5a60"))
        target, dist = (0, 0, 1.0), 4.4
    elif name == "benteng":  # benteng kolonial berbastion
        part("box", (0, 0, 0.35), (1.8, 1.8, 0.7), "x", mat("#b0a898", rough=0.9))
        for sd in range(4):
            a = PI / 2 * sd + PI / 4
            part("cyl", (math.cos(a) * 1.25, math.sin(a) * 1.25, 0.45), (0.6, 0.6, 0.9), "x", mat("#a09888"), seg=5)
        for k in range(8):
            part("box", (-0.8 + 0.23 * k, 0.9, 0.78), (0.12, 0.1, 0.16), "x", mat("#b0a898"))
        part("cyl", (0, 0, 1.2), (0.03, 0.03, 0.9), "x", wood2, seg=6)
        part("box", (0.18, 0, 1.55), (0.34, 0.01, 0.2), "x", red)
        dist = 4.6
    elif name == "pinisi":  # kapal layar Bugis
        blob([("x", (0, 0, 0.3), (0.6, 2.2, 0.4), (0, 0, 0)), ("x", (0, 0.95, 0.45), (0.3, 0.5, 0.3), (0, 0, 0))], mat("#7a4a2a"), tris=500)
        part("box", (0, 0, 0.5), (0.5, 1.8, 0.04), "x", wood)
        for y, h in ((0.4, 1.8), (-0.4, 1.5)):
            part("cyl", (0, y, 0.5 + h / 2), (0.05, 0.05, h), "x", wood2, seg=6)
            part("box", (0, y - 0.2, 0.9 + h * 0.3), (0.02, 0.6, h * 0.6), "x", white, rot=(-6, 0, 0))
        target, dist = (0, 0, 0.9), 4.2
    elif name == "gajah":  # gajah Sumatra
        g = mat("#7a766e", rough=0.9)
        blob([("x", (0, 0, 0.75), (0.8, 1.2, 0.75), (0, 0, 0)), ("x", (0, 0.65, 0.95), (0.55, 0.5, 0.5), (0, 0, 0))]
             + seg("x", (0, 0.88, 0.85), (0, 1.0, 0.25), 0.09, 0.05), g, tris=900)
        for x in (-0.25, 0.25):
            for y in (-0.35, 0.35):
                blob(seg("x", (x, y, 0.6), (x, y, 0.06), 0.13, 0.12), g, tris=150)
        mirror("sphere", (0.3, 0.55, 0.95), (0.08, 0.4, 0.45), "x", g, sided=False, seg=10)
        mirror("cone", (0.12, 0.85, 0.72), (0.04, 0.04, 0.2), "x", white, rot=(-60, 0, 0), sided=False, seg=6)
    elif name == "komodo":
        k_ = mat("#6a6a4a", rough=0.85)
        blob([("x", (0, 0, 0.18), (0.4, 0.9, 0.26), (0, 0, 0)), ("x", (0, 0.55, 0.2), (0.24, 0.36, 0.16), (0, 0, 0))]
             + seg("x", (0, -0.4, 0.16), (0, -1.1, 0.06), 0.12, 0.03), k_, tris=600)
        for x in (-0.2, 0.2):
            for y in (-0.25, 0.25):
                blob(seg("x", (x, y, 0.16), (x * 1.6, y + 0.05, 0.02), 0.06, 0.05), k_, tris=100)
        part("cone", (0, 0.76, 0.18), (0.03, 0.03, 0.2), "x", mat("#e8c84a"), rot=(-90, 0, 0), seg=5)
        target, dist = (0, -0.1, 0.2), 3.0
    elif name == "enggang":  # burung enggang (rangkong)
        blob([("x", (0, 0, 0.6), (0.3, 0.5, 0.35), (0, 0, 0)), ("x", (0, 0.3, 0.8), (0.18, 0.18, 0.18), (0, 0, 0))], mat("#1a1a1e"), tris=400)
        part("cone", (0, 0.5, 0.78), (0.08, 0.08, 0.35), "x", mat("#ffd23a"), rot=(-100, 0, 0), seg=8)
        part("sphere", (0, 0.42, 0.88), (0.08, 0.2, 0.08), "x", mat("#ff7a1a"), seg=8)
        part("cone", (0, -0.4, 0.55), (0.2, 0.06, 0.5), "x", white, rot=(110, 0, 0), seg=4)
        part("cyl", (0, 0, 0.25), (0.06, 0.06, 0.5), "x", wood2, seg=6)
        target, dist = (0, 0, 0.55), 2.6
    elif name == "sapundu":  # tiang ukir Dayak
        part("cyl", (0, 0, 0.9), (0.24, 0.24, 1.8), "x", wood, seg=8)
        for k in range(3):
            z = 0.5 + 0.5 * k
            part("sphere", (0, 0.1, z), (0.26, 0.16, 0.22), "x", wood2, seg=10)
            mirror("sphere", (0.05, 0.18, z + 0.03), (0.04, 0.02, 0.03), "x", white, sided=False, seg=6)
        part("cone", (0, 0, 1.95), (0.3, 0.3, 0.3), "x", red, seg=8)
        target, dist = (0, 0, 0.9), 3.4
    elif name == "sigale":  # boneka Sigale-gale Batak
        blob([("x", (0, 0, 0.75), (0.32, 0.22, 0.5), (0, 0, 0)), ("x", (0, 0.02, 1.12), (0.2, 0.2, 0.24), (0, 0, 0))], wood, tris=400)
        part("cyl", (0, 0, 0.7), (0.36, 0.26, 0.5), "x", mat("#8a1a1a"), taper=1.15, seg=12)
        part("cyl", (0, 0.0, 1.27), (0.22, 0.22, 0.1), "x", red, seg=12)
        mirror("capsule", (0.2, 0.08, 0.82), (0.06, 0.06, 0.32), "x", wood, rot=(-50, 0, 0), sided=False, seg=8)
        part("box", (0, 0, 0.2), (0.6, 0.4, 0.4), "x", wood2)
        target, dist = (0, 0, 0.7), 2.8
    elif name == "ondel_ondel":  # sepasang boneka raksasa Betawi
        for x, face, top in ((-0.4, "#c8322a", "#e8b83a"), (0.4, "#f2ede2", "#3a8a5a")):
            part("cyl", (x, 0, 0.6), (0.6, 0.5, 1.2), "x", mat(top), taper=0.6, seg=12)
            part("sphere", (x, 0, 1.35), (0.36, 0.34, 0.42), "x", mat(face), seg=12)
            for sd in (1, -1):
                part("sphere", (x + sd * 0.07, 0.16, 1.4), (0.07, 0.03, 0.05), "x", mat("#1a1a1a"), seg=6)
            for k in range(7):
                a = PI * 0.1 + PI * 0.8 * k / 6
                part("cone", (x + math.cos(a) * 0.14, -0.02, 1.55 + math.sin(a) * 0.08), (0.05, 0.02, 0.24), "x", mat("#e8c84a"), rot=(0, 90 - math.degrees(a), 0), seg=4)
        target, dist = (0, 0, 0.9), 3.6
    elif name == "sapi_karapan":  # sepasang sapi karapan Madura
        for x in (-0.3, 0.3):
            c = mat("#a8582a", rough=0.85)
            blob([("x", (x, 0, 0.55), (0.34, 0.8, 0.42), (0, 0, 0)), ("x", (x, 0.5, 0.65), (0.24, 0.3, 0.26), (0, 0, 0))], c, tris=400)
            for y in (-0.25, 0.25):
                blob(seg("x", (x, y, 0.45), (x, y, 0.04), 0.06, 0.05), c, tris=80)
            part("box", (x, 0.3, 0.8), (0.2, 0.1, 0.25), "x", gold)
        part("box", (0, 0.45, 0.82), (1.0, 0.06, 0.06), "x", wood2)
        target, dist = (0, 0, 0.5), 3.0
    elif name == "cengkeh":  # pohon cengkeh Maluku
        blob(seg("x", (0, 0, 0), (0, 0, 1.0), 0.07, 0.05), mat("#6a4a30"), tris=200)
        blob([("x", (0, 0, 1.3), (0.8, 0.8, 1.1), (0, 0, 0))], mat("#3a7a3a"), tris=500)
        for i in range(10):
            a = 2 * PI * i / 10
            part("sphere", (math.cos(a) * 0.35, math.sin(a) * 0.35, 1.2 + 0.2 * (i % 3)), (0.06, 0.06, 0.06), "x", mat("#c83a2a"), seg=6)
        target, dist = (0, 0, 0.9), 3.4
    elif name == "pura_besar":  # meru bertingkat Bali
        part("box", (0, 0, 0.15), (1.0, 1.0, 0.3), "x", stone)
        for k in range(5):
            w = 1.1 - 0.18 * k
            part("cone", (0, 0, 0.45 + 0.32 * k), (w, w, 0.24), "x", ijuk, rot=(0, 0, 45), seg=4)
            part("box", (0, 0, 0.4 + 0.32 * k), (0.2, 0.2, 0.12), "x", wood2)
        target, dist = (0, 0, 1.0), 4.0
    else:
        raise KeyError(name)
    ob = group("env_lm_" + name)
    return dict(static=True, objs=[ob], angles=(30, 210), target=target, dist=dist)
