"""Siluman Buaya Putih HD (boss): buaya putih raksasa bermahkota emas, gelang kaki emas, mata hijau menyala."""
from ntd_lib import *


def build():
    hide, belly, ridge = mat("#a3b0b2", rough=0.55), mat("#d2d2c6", rough=0.6), mat("#7c8a8c", rough=0.6)
    gold, eye, mouth, tooth = mat("#e8b83a", rough=0.3, metal=0.7), mat("#5aff6a", glow=2.6), mat("#c86a6a", rough=0.5), mat("#fffbf0", rough=0.3)

    blob([
        ("spine", (0, 0.0, 0.24), (0.42, 0.7, 0.24), (0, 0, 0)),
        ("spine", (0, 0.32, 0.25), (0.34, 0.22, 0.2), (0, 0, 0)),
        ("head", (0, 0.5, 0.26), (0.28, 0.24, 0.17), (0, 0, 0)),
        ("head", (0, 0.72, 0.24), (0.2, 0.34, 0.1), (0, 0, 0)),
        ("tail0", (0, -0.42, 0.22), (0.3, 0.3, 0.17), (0, 0, 0)),
        ("tail1", (0, -0.7, 0.18), (0.18, 0.34, 0.1), (0, 0, 0)),
        ("tail1", (0, -0.95, 0.14), (0.08, 0.22, 0.06), (0, 0, 0)),
    ], hide, tris=2400, name="body")
    blob([("jaw", (0, 0.68, 0.17), (0.18, 0.36, 0.06), (0, 0, 0))], belly, tris=300, name="jaw")
    for i in range(9):  # gerigi punggung
        y = 0.3 - i * 0.13
        mirror("cone", (0.06, y, 0.36 - 0.012 * i), (0.05, 0.05, 0.07), "tail0" if y < -0.3 else "spine", ridge, sided=False, seg=5)
    for i in range(5):
        mirror("cone", (0.078 - 0.0022 * i * i, 0.6 + i * 0.055, 0.213), (0.022, 0.022, 0.05), "head", tooth, rot=(180, 0, 0), sided=False, seg=5)
    mirror("sphere", (0.09, 0.5, 0.36), (0.07, 0.07, 0.06), "head", hide, sided=False, seg=10)
    mirror("sphere", (0.1, 0.52, 0.38), (0.04, 0.035, 0.035), "head", eye, sided=False, seg=8)
    part("cyl", (0, 0.46, 0.4), (0.16, 0.12, 0.04), "head", gold, seg=14)
    for i in range(5):
        a = PI * 0.15 + PI * 0.7 * i / 4
        part("cone", (math.cos(a) * 0.07, 0.46 + math.sin(a) * 0.05, 0.45), (0.035, 0.02, 0.08), "head", gold, seg=5)
    for leg, y in (("leg_f", 0.25), ("leg_b", -0.25)):
        for sd, sfx in ((1, ".R"), (-1, ".L")):
            blob(seg(leg + sfx, (sd * 0.16, y, 0.18), (sd * 0.26, y + 0.02, 0.12), 0.06, 0.05)
                 + seg(leg + sfx, (sd * 0.26, y + 0.02, 0.12), (sd * 0.28, y + 0.05, 0.04), 0.05, 0.04)
                 + [(leg + sfx, (sd * 0.29, y + 0.1, 0.02), (0.12, 0.15, 0.04), (0, 0, 0))], hide, tris=260, name="leg")
            part("cyl", (sd * 0.275, y + 0.04, 0.07), (0.09, 0.09, 0.03), leg + sfx, gold, seg=10)
    mesh = join("BuayaPutih")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("spine", (0, -0.3, 0.24), (0, 0.35, 0.25), "root"),
        ("head", (0, 0.35, 0.25), (0, 0.9, 0.24), "spine"),
        ("jaw", (0, 0.5, 0.2), (0, 0.86, 0.16), "head"),
        ("tail0", (0, -0.3, 0.22), (0, -0.6, 0.19), "spine"),
        ("tail1", (0, -0.6, 0.19), (0, -1.05, 0.13), "tail0"),
        ("leg_f.R", (0.16, 0.25, 0.18), (0.28, 0.3, 0.03), "spine"),
        ("leg_b.R", (0.16, -0.25, 0.18), (0.28, -0.2, 0.03), "spine"),
    ], mesh)
    anim(R, "walk", 28, {
        "leg_f.R": sway(28, frames=28, axis=2), "leg_b.L": sway(28, frames=28, axis=2),
        "leg_f.L": sway(28, frames=28, axis=2, phase=PI), "leg_b.R": sway(28, frames=28, axis=2, phase=PI),
        "spine": sway(7, n=9, frames=28, axis=2), "head": sway(6, n=9, frames=28, axis=2, phase=PI),
        "tail0": sway(14, n=9, frames=28, axis=2, phase=0.8), "tail1": sway(22, n=9, frames=28, axis=2, phase=1.6),
    })
    anim(R, "attack", 16, {
        "jaw": [(0, (0, 0, 0), None), (6, (-38, 0, 0), None), (9, (0, 0, 0), None), (16, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (6, (14, 0, 0), None), (9, (-10, 0, 0), None), (16, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, -0.04, 0)), (9, (0, 0, 0), (0, 0.16, 0)), (16, (0, 0, 0), (0, 0, 0))],
        "tail1": [(0, (0, 0, 0), None), (9, (0, 0, 30), None), (16, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 26, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, -15, 0), (0, 0, 0.06)), (20, (0, 170, 0), (0, 0, 0.3)), (26, (0, 178, 0), (0, 0, 0.32))],
        "jaw": [(0, (0, 0, 0), None), (26, (-25, 0, 0), None)],
        "leg_f.R": [(0, (0, 0, 0), None), (26, (0, 0, 30), None)], "leg_f.L": [(0, (0, 0, 0), None), (26, (0, 0, -30), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "jaw": [(0, (0, 0, 0), None), (14, (0, 0, 0), None), (18, (-20, 0, 0), None), (24, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "tail1": sway(12, n=9, frames=40, axis=2), "head": sway(4, n=9, frames=40, axis=2, phase=1),
    })
    anim(R, "roar", 40, {   # kepala terangkat, rahang menganga bergetar, ekor mencambuk
        "head": [(0, (0, 0, 0), None), (9, (-10, 0, 0), None), (15, (26, 0, 0), None)] + [(17 + 2 * k, (24, 0, 4 if k % 2 else -4), None) for k in range(7)] + [(40, (0, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (9, (0, 0, 0), None), (15, (-30, 0, 0), None), (29, (-26, 0, 0), None), (33, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "tail1": sway(26, n=9, frames=40, axis=2),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (9, (0, 0, 0), (0, -0.05, -0.02)), (15, (6, 0, 0), (0, 0.04, 0.02)), (30, (6, 0, 0), (0, 0.04, 0.02)), (40, (0, 0, 0), (0, 0, 0))],
    }, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 18, 35), ("walk", 7, 80), ("attack", 6, 35), ("die", 26, 40)], target=(0, 0, 0.22), dist=2.8)
