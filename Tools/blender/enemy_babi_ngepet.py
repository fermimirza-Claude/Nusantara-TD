"""Babi Ngepet HD: babi hutan hitam berbulu kasar, taring, mata merah, berselubung jubah merah bertepi emas."""
from ntd_lib import *


def build():
    hide, hide2 = mat("#2d2a2e", rough=0.85), mat("#19171a", rough=0.9)
    snout, hoof = mat("#5a4446", rough=0.6), mat("#151214", rough=0.5)
    red, gold = mat("#9c2420", rough=0.75), mat("#e0b33a", rough=0.35, metal=0.6)
    tusk, eye = mat("#efe6cf", rough=0.35), mat("#ff3322", glow=3.0)

    blob([
        ("spine", (0, -0.04, 0.4), (0.44, 0.76, 0.44), (0, 0, 0)),
        ("spine", (0, 0.12, 0.44), (0.42, 0.38, 0.42), (0, 0, 0)),
        ("spine", (0, -0.26, 0.42), (0.38, 0.3, 0.36), (0, 0, 0)),
        ("head", (0, 0.34, 0.4), (0.3, 0.34, 0.3), (8, 0, 0)),
        ("head", (0, 0.48, 0.37), (0.2, 0.2, 0.18), (0, 0, 0)),
    ], hide, tris=2000, name="body")
    for leg, y in (("leg_f", 0.17), ("leg_b", -0.22)):
        for sfx, sd in ((".R", 1), (".L", -1)):
            blob(seg(leg + sfx, (sd * 0.13, y, 0.32), (sd * 0.13, y + 0.01, 0.06), 0.065, 0.05), hide, tris=250, name="leg")
    for i in range(7):
        part("cone", (0, -0.29 + i * 0.085, 0.61 + 0.03 * math.sin(i)), (0.055, 0.045, 0.14), "spine", hide2, rot=(-25, 0, 0), seg=6)
    # jubah merah ngepet di punggung
    part("sphere", (0, -0.07, 0.5), (0.48, 0.54, 0.28), "spine", red, seg=20)
    part("cyl", (0, -0.07, 0.44), (0.48, 0.54, 0.022), "spine", gold, seg=20)
    # moncong, taring, mata, telinga
    part("cyl", (0, 0.55, 0.36), (0.17, 0.15, 0.1), "head", snout, rot=(-90, 0, 0), seg=14)
    mirror("sphere", (0.035, 0.6, 0.365), (0.03, 0.02, 0.035), "head", hoof, sided=False, seg=8)
    mirror("cone", (0.065, 0.53, 0.34), (0.035, 0.035, 0.13), "head", tusk, rot=(-35, 0, -12), sided=False, seg=8)
    mirror("sphere", (0.095, 0.44, 0.47), (0.05, 0.04, 0.045), "head", eye, sided=False, seg=8)
    mirror("cone", (0.1, 0.3, 0.57), (0.09, 0.035, 0.13), "head", hide2, rot=(-25, 0, -30), sided=False, seg=8)
    for leg, y in (("leg_f", 0.17), ("leg_b", -0.22)):
        mirror("cyl", (0.13, y + 0.01, 0.025), (0.1, 0.11, 0.05), leg, hoof, seg=10)
    part("capsule", (0, -0.44, 0.5), (0.035, 0.035, 0.16), "tail", hide2, rot=(45, 0, 0), seg=6)
    mesh = join("BabiNgepet")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("spine", (0, -0.25, 0.4), (0, 0.2, 0.42), "root"),
        ("head", (0, 0.2, 0.42), (0, 0.5, 0.38), "spine"),
        ("leg_f.R", (0.13, 0.17, 0.32), (0.13, 0.17, 0.02), "spine"),
        ("leg_b.R", (0.13, -0.22, 0.32), (0.13, -0.22, 0.02), "spine"),
        ("tail", (0, -0.38, 0.47), (0, -0.5, 0.59), "spine"),
    ], mesh)
    anim(R, "walk", 16, {
        "leg_f.R": sway(30, phase=0, frames=16), "leg_b.L": sway(30, phase=0, frames=16),
        "leg_f.L": sway(30, phase=PI, frames=16), "leg_b.R": sway(30, phase=PI, frames=16),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (4, (0, 0, 0), (0, 0, 0.03)), (8, (0, 0, 0), (0, 0, 0)), (12, (0, 0, 0), (0, 0, 0.03)), (16, (0, 0, 0), (0, 0, 0))],
        "spine": sway(3, n=5, frames=16, axis=2),
        "head": sway(6, n=9, frames=16, phase=0.5),
        "tail": sway(25, n=9, frames=16, axis=1),
    })
    anim(R, "attack", 14, {
        "head": [(0, (0, 0, 0), None), (5, (22, 0, 0), None), (8, (-28, 0, 0), None), (14, (0, 0, 0), None)],
        "spine": [(0, (0, 0, 0), None), (5, (6, 0, 0), None), (8, (-6, 0, 0), None), (14, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0), (0, -0.05, 0)), (8, (0, 0, 0), (0, 0.14, 0)), (14, (0, 0, 0), (0, 0, 0))],
        "leg_f.R": [(0, (0, 0, 0), None), (5, (-20, 0, 0), None), (8, (25, 0, 0), None), (14, (0, 0, 0), None)],
        "leg_f.L": [(0, (0, 0, 0), None), (5, (-20, 0, 0), None), (8, (25, 0, 0), None), (14, (0, 0, 0), None)],
    }, loop=False)
    # rebah ke samping, kaki kaku
    anim(R, "die", 22, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, -8, 0), (0, 0, 0.05)), (14, (0, 88, 0), (0, 0, 0.03)), (18, (0, 95, 0), (0, 0, 0)), (22, (0, 90, 0), (0, 0, 0))],
        "leg_f.R": [(0, (0, 0, 0), None), (22, (30, 0, 0), None)], "leg_f.L": [(0, (0, 0, 0), None), (22, (40, 0, 0), None)],
        "leg_b.R": [(0, (0, 0, 0), None), (22, (-30, 0, 0), None)], "leg_b.L": [(0, (0, 0, 0), None), (22, (-25, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (22, (-15, 0, 0), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "head": [(0, (0, 0, 0), None), (8, (-14, 0, 10), None), (12, (-10, 0, 10), None), (16, (-14, 0, 10), None), (26, (0, 0, -12), None), (40, (0, 0, 0), None)],
        "tail": sway(20, n=9, frames=40, axis=1),
        "spine": sway(2, n=5, frames=40, axis=0),
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 35), ("walk", 4, 85), ("attack", 8, 40), ("die", 22, 30)], target=(0, 0.05, 0.38), dist=2.4)
