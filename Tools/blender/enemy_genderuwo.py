"""Genderuwo HD: raksasa berbulu lebat coklat kehitaman, bungkuk, lengan panjang, mata merah, taring."""
from ntd_lib import *
from ntd_lib import fur as fur_tufts


def build(king=False):
    fur, fur2 = (mat("#3a2a22", rough=0.95), mat("#1e1612", rough=0.95)) if king else (mat("#5c4331", rough=0.95), mat("#3e2b1f", rough=0.95))
    skin, mouth = mat("#7a5a48", rough=0.7), mat("#1a0c0a")
    eye, fang = mat("#ff2a1a", glow=3.5), mat("#efe6cf", rough=0.35)

    # badan + kepala: satu permukaan organik
    fur2["kind"], pale = "fur", mat("#2a2320" if king else "#8a6a4e", rough=0.95)
    fur["kind"] = pale["kind"] = "fur"
    trunk = blob([
        ("hips", (0, 0.05, 0.55), (0.46, 0.36, 0.34), (0, 0, 0)),
        ("spine", (0, 0.02, 0.75), (0.6, 0.46, 0.5), (0, 0, 0)),
        ("spine", (0, 0.12, 0.79), (0.46, 0.26, 0.36), (0, 0, 0)),
        ("spine", (0, -0.05, 0.92), (0.72, 0.42, 0.3), (0, 0, 0)),
        ("spine", (0.27, 0.0, 0.9), (0.24, 0.26, 0.22), (0, 0, 0)), ("spine", (-0.27, 0.0, 0.9), (0.24, 0.26, 0.22), (0, 0, 0)),
        ("head", (0, 0.14, 1.0), (0.3, 0.3, 0.28), (0, 0, 0)),
        ("head", (0, 0.24, 1.03), (0.27, 0.11, 0.07), (0, 0, 0)),
        ("head", (0, 0.24, 0.94), (0.2, 0.14, 0.16), (0, 0, 0)),
    ], fur, tris=2400, name="body")
    for side in (1, -1):
        sfx = ".R" if side > 0 else ".L"
        arm_ = blob(seg("arm" + sfx, (side * 0.3, 0.0, 0.88), (side * 0.35, 0.06, 0.44), 0.095, 0.075)
             + [("arm" + sfx, (side * 0.36, 0.08, 0.35), (0.17, 0.17, 0.15), (0, 0, 0))], fur, tris=500, name="arm")
        leg_ = blob(seg("leg" + sfx, (side * 0.13, 0, 0.46), (side * 0.13, 0.01, 0.1), 0.1, 0.085)
             + [("leg" + sfx, (side * 0.13, 0.06, 0.05), (0.15, 0.25, 0.09), (0, 0, 0))], fur, tris=400, name="leg")
        fur_tufts(arm_, "arm" + sfx, fur2, n=46, length=0.10, width=0.034, zmin=0.40, seed=5 + side)
        fur_tufts(arm_, "arm" + sfx, pale, n=16, length=0.09, width=0.028, zmin=0.40, seed=15 + side)
        fur_tufts(leg_, "leg" + sfx, fur2, n=26, length=0.08, width=0.032, zmin=0.12, seed=25 + side)
        claw = mat("#d8c9a0", rough=0.4)
        fingers("arm" + sfx, (side * 0.36, 0.08, 0.30), side, 1.75, skin, claw)
        foot("leg" + sfx, (side * 0.13, 0.0, 0.0), 1.45, skin, claws=claw, sd=side)
    face_open = lambda c, n: not (c.y > 0.2 and abs(c.x) < 0.14 and 0.84 < c.z < 1.03)
    fur_tufts(trunk, "spine", fur2, n=170, length=0.13, width=0.042, zmin=0.46, zmax=0.98, seed=2, pred=face_open)
    fur_tufts(trunk, "spine", pale, n=60, length=0.12, width=0.034, zmin=0.55, zmax=1.0, seed=4, pred=face_open)
    fur_tufts(trunk, "head", fur2, n=40, length=0.10, width=0.034, zmin=0.98, seed=6, pred=lambda c, n: face_open(c, n) and abs(c.x) < 0.17)
    # jumbai bulu di bahu, punggung, lengan
    for i in range(11):
        a = -PI * 0.1 + PI * 1.2 * i / 10
        part("cone", (math.cos(a) * 0.32, -0.08 - 0.06 * math.sin(a), 1.0 - 0.05 * (i % 3)), (0.09, 0.06, 0.18), "spine", fur2,
             rot=(-35 - 10 * (i % 2), 0, math.degrees(a) - 90), seg=6)
    for side in (1, -1):
        for z in (0.78, 0.62):
            part("cone", (side * 0.4, 0.0, z), (0.07, 0.05, 0.13), "arm" + (".R" if side > 0 else ".L"), fur2, rot=(0, side * 70, 0), seg=6)
    # wajah
    part("sphere", (0, 0.285, 0.95), (0.22, 0.08, 0.18), "head", skin, seg=16)
    mirror("sphere", (0.055, 0.315, 0.99), (0.06, 0.035, 0.045), "head", eye, sided=False, seg=10)
    part("sphere", (0, 0.322, 0.912), (0.11, 0.035, 0.045), "head", mouth, seg=10)
    mirror("cone", (0.035, 0.32, 0.9), (0.022, 0.022, 0.06), "head", fang, rot=(180, 0, 0), sided=False, seg=6)
    mirror("cone", (0.055, 0.315, 0.935), (0.018, 0.018, 0.05), "head", fang, sided=False, seg=6)
    mirror("sphere", (0.36, 0.13, 0.33), (0.1, 0.06, 0.08), "arm", skin, seg=8)  # buku jari
    if king:  # Raja Genderuwo: mahkota, jubah merah, gelang emas, tanduk
        gold, red = mat("#e8b83a", rough=0.3, metal=0.7), mat("#8a1a16", rough=0.8)
        part("cyl", (0, 0.13, 1.12), (0.26, 0.26, 0.06), "head", gold, seg=16)
        for i in range(5):
            a = PI * 0.15 + PI * 0.7 * i / 4
            part("cone", (math.cos(a) * 0.11, 0.13 + math.sin(a) * 0.11, 1.18), (0.06, 0.03, 0.14), "head", gold, seg=6)
        mirror("cone", (0.13, 0.12, 1.1), (0.06, 0.06, 0.22), "head", fur2, rot=(0, 35, 0), sided=False, seg=8)
        part("cyl", (0, -0.12, 0.62), (0.7, 0.3, 0.7), "spine", red, taper=1.25, seg=16)
        for sd, sfx in ((1, ".R"), (-1, ".L")):
            part("cyl", (sd * 0.355, 0.07, 0.43), (0.17, 0.17, 0.05), "arm" + sfx, gold, seg=12)
    mesh = join("RajaGenderuwo" if king else "Genderuwo")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.45), (0, 0, 0.6), "root"),
        ("spine", (0, 0, 0.6), (0, 0.04, 0.92), "hips"),
        ("head", (0, 0.06, 0.92), (0, 0.12, 1.14), "spine"),
        ("arm.R", (0.29, 0, 0.9), (0.36, 0.08, 0.32), "spine"),
        ("leg.R", (0.13, 0, 0.46), (0.13, 0, 0.03), "hips"),
    ], mesh)
    anim(R, "walk", 26, {
        "leg.R": sway(22, frames=26), "leg.L": sway(22, frames=26, phase=PI),
        "arm.R": sway(20, frames=26, phase=PI), "arm.L": sway(20, frames=26),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, 0.035)), (13, (0, 0, 0), (0, 0, 0)), (19, (0, 0, 0), (0, 0, 0.035)), (26, (0, 0, 0), (0, 0, 0))],
        "hips": sway(5, frames=26, axis=2), "spine": sway(6, frames=26, axis=2, phase=PI, base=(-8, 0, 0)),
        "head": sway(4, n=9, frames=26, base=(6, 0, 0)),
    })
    anim(R, "attack", 18, {
        "arm.R": [(0, (0, 0, 0), None), (7, (150, 0, -20), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (7, (150, 0, 20), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "spine": [(0, (-8, 0, 0), None), (7, (12, 0, 0), None), (10, (-28, 0, 0), None), (18, (-8, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (7, (-15, 0, 0), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, 0, -0.04)), (18, (0, 0, 0), (0, 0, 0))],
    }, loop=False)
    anim(R, "die", 28, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (8, 0, 0), (0, 0, 0)), (18, (-84, 0, -6), (0, 0.04, 0.05)), (22, (-92, 0, -6), (0, 0.05, 0.02)), (28, (-88, 0, -6), (0, 0.05, 0.04))],
        "arm.R": [(0, (0, 0, 0), None), (14, (90, 0, -40), None), (28, (150, 0, -30), None)],
        "arm.L": [(0, (0, 0, 0), None), (14, (60, 0, 30), None), (28, (140, 0, 35), None)],
        "head": [(0, (0, 0, 0), None), (28, (10, 0, -30), None)],
    }, loop=False)
    # menepuk-nepuk dada
    anim(R, "idle", 40, {
        "arm.R": [(0, (0, 0, 0), None), (6, (55, 0, -35), None), (9, (45, 0, -30), None), (12, (55, 0, -35), None), (18, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (8, (55, 0, 35), None), (11, (45, 0, 30), None), (14, (55, 0, 35), None), (20, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (10, (-20, 0, 0), None), (22, (0, 0, 0), None), (32, (0, 0, 18), None), (40, (0, 0, 0), None)],
        "spine": sway(3, n=9, frames=40, base=(-6, 0, 0)),
    })
    if king:   # tepuk dada bergantian lalu mengaum dengan lengan terentang
        beat = lambda s0, sg: [(0, (0, 0, 0), None)] + [(s0 + 6 * k + d, (58 if d else 44, 0, sg * (-38 if d else -26)), None) for k in range(3) for d in (0, 3)] + [(25, (30, -sg * 58, 0), None), (36, (34, -sg * 62, 0), None), (46, (0, 0, 0), None)]
        anim(R, "roar", 46, {
            "arm.R": beat(2, 1), "arm.L": beat(5, -1),
            "spine": [(0, (-8, 0, 0), None), (10, (2, 0, 6), None), (18, (-12, 0, -6), None), (25, (18, 0, 0), None), (36, (16, 0, 0), None), (46, (-8, 0, 0), None)],
            "head": [(0, (0, 0, 0), None), (18, (-14, 0, 0), None), (25, (26, 0, 0), None)] + [(27 + 2 * k, (24, 0, 5 if k % 2 else -5), None) for k in range(5)] + [(46, (0, 0, 0), None)],
            "root": [(0, (0, 0, 0), (0, 0, 0)), (18, (0, 0, 0), (0, 0, -0.05)), (25, (0, 0, 0), (0, 0.05, 0.03)), (46, (0, 0, 0), (0, 0, 0))],
        }, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 9, 25), ("walk", 6, 70), ("attack", 7, 30), ("die", 28, 200)], target=(0, 0.2, 0.55), dist=3.1)
