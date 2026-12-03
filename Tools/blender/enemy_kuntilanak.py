"""Kuntilanak HD: perempuan melayang bergaun putih compang-camping, rambut hitam panjang menutupi wajah,
mata merah, lengan terjulur dengan kuku panjang. Musuh terbang (model berpijak z=0, game menaikkannya)."""
from ntd_lib import *


def build():
    gown, gown2 = mat("#f4f1ea", rough=0.95), mat("#d9d4c8", rough=0.95)
    skin, hair = mat("#e2ddd2", rough=0.7), mat("#16141a", rough=0.5)
    eye, mouth, nail = mat("#ff2a2a", glow=3.5), mat("#2a1214"), mat("#2b2730", rough=0.3)

    # gaun mengembang ke bawah, ujung koyak
    part("cyl", (0, 0, 0.36), (0.46, 0.4, 0.66), "dress", gown, taper=0.45, seg=20)
    for i in range(10):
        a = 2 * PI * i / 10
        part("cone", (math.cos(a) * 0.2, math.sin(a) * 0.18, 0.02 + 0.03 * (i % 2)), (0.11, 0.06, 0.2 + 0.06 * (i % 3)),
             "dress", gown2 if i % 2 else gown, rot=(180, 0, math.degrees(a)), seg=6)
    part("capsule", (0, 0, 0.79), (0.23, 0.18, 0.36), "spine", gown, seg=16)
    part("sphere", (0, 0, 0.92), (0.26, 0.16, 0.09), "spine", gown2, seg=14)  # kerah
    # kepala & rambut panjang
    part("sphere", (0, 0.01, 1.04), (0.2, 0.21, 0.25), "head", skin, seg=20)
    blob([("head", (0, -0.035, 1.07), (0.27, 0.25, 0.31), (0, 0, 0))]
         + seg("head", (0.065, 0.1, 1.1), (0.07, 0.11, 0.72), 0.04, 0.03)
         + seg("head", (-0.065, 0.1, 1.1), (-0.07, 0.11, 0.72), 0.04, 0.03)
         + seg("hairback", (0, -0.1, 1.0), (0, -0.13, 0.38), 0.13, 0.1), hair, tris=1400, name="hair")
    part("capsule", (0, 0.105, 0.99), (0.05, 0.04, 0.2), "head", hair, seg=8)  # poni tengah
    mirror("sphere", (0.028, 0.105, 1.035), (0.03, 0.02, 0.022), "head", eye, sided=False, seg=8)
    part("sphere", (0, 0.105, 0.965), (0.035, 0.02, 0.045), "head", mouth, seg=8)
    # lengan terjulur ke depan
    mirror("capsule", (0.13, 0.16, 0.86), (0.065, 0.065, 0.38), "arm", gown, rot=(-98, 0, -6), seg=10)
    mirror("capsule", (0.14, 0.27, 0.84), (0.05, 0.05, 0.16), "arm", skin, rot=(-98, 0, -6), seg=8)
    mirror("sphere", (0.145, 0.355, 0.83), (0.06, 0.07, 0.04), "arm", skin, seg=10)
    for dx in (-0.02, 0.0, 0.02):
        mirror("cone", (0.145 + dx, 0.41, 0.825), (0.012, 0.012, 0.08), "arm", nail, rot=(-100, 0, 0), seg=5)
    mesh = join("Kuntilanak")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("spine", (0, 0, 0.62), (0, 0, 0.92), "root"),
        ("dress", (0, 0, 0.62), (0, 0, 0.05), "spine"),
        ("head", (0, 0, 0.92), (0, 0, 1.2), "spine"),
        ("hairback", (0, -0.06, 1.0), (0, -0.13, 0.35), "head"),
        ("arm.R", (0.11, 0, 0.88), (0.145, 0.36, 0.83), "spine"),
    ], mesh)
    # melayang: naik-turun, gaun & rambut berkibar ke belakang, tangan meraba-raba
    anim(R, "walk", 40, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, 0, 0.05)), (20, (0, 0, 0), (0, 0, 0)), (30, (0, 0, 0), (0, 0, 0.05)), (40, (0, 0, 0), (0, 0, 0))],
        "spine": sway(4, n=9, frames=40, axis=2, base=(-10, 0, 0)),
        "dress": sway(7, n=9, frames=40, base=(-16, 0, 0), phase=0.8),
        "hairback": sway(9, n=9, frames=40, base=(-22, 0, 0), phase=1.6),
        "head": sway(8, n=9, frames=40, axis=2, phase=2.0, base=(6, 0, 0)),
        "arm.R": sway(10, n=9, frames=40, axis=0), "arm.L": sway(10, n=9, frames=40, axis=0, phase=PI),
    })
    anim(R, "attack", 16, {
        "arm.R": [(0, (0, 0, 0), None), (6, (55, 0, 20), None), (9, (-35, 0, -20), None), (16, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (6, (55, 0, -20), None), (9, (-35, 0, 20), None), (16, (0, 0, 0), None)],
        "spine": [(0, (-10, 0, 0), None), (6, (6, 0, 0), None), (9, (-30, 0, 0), None), (16, (-10, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (9, (0, 0, 0), (0, 0.15, 0.03)), (16, (0, 0, 0), (0, 0, 0))],
        "hairback": [(0, (-22, 0, 0), None), (6, (-5, 0, 0), None), (9, (-40, 0, 0), None), (16, (-22, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 24, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (20, 0, 0), (0, 0, 0.12)), (20, (78, 0, 20), (0, -0.1, 0.02)), (24, (82, 0, 22), (0, -0.1, 0.0))],
        "arm.R": [(0, (0, 0, 0), None), (8, (80, 0, 30), None), (24, (40, 0, 60), None)],
        "arm.L": [(0, (0, 0, 0), None), (8, (80, 0, -30), None), (24, (40, 0, -60), None)],
        "head": [(0, (0, 0, 0), None), (24, (-20, 0, 25), None)],
        "dress": [(0, (0, 0, 0), None), (24, (25, 0, 0), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (20, (0, 0, 0), (0, 0, 0.04)), (40, (0, 0, 0), (0, 0, 0))],
        "dress": sway(5, n=9, frames=40, axis=1), "hairback": sway(6, n=9, frames=40, axis=1, phase=1.0),
        "head": [(0, (0, 0, 0), None), (14, (0, 0, 25), None), (26, (0, 0, -25), None), (40, (0, 0, 0), None)],
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 20), ("walk", 10, 60), ("attack", 9, 30), ("die", 24, 40)], target=(0, 0, 0.62), dist=2.6)
