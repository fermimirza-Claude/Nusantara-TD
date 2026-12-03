"""Jenglot HD: makhluk kecil bertubuh kering kecoklatan, rambut hitam sangat panjang, kuku panjang, taring."""
from ntd_lib import *


def build():
    skin, skin2 = mat("#5b3b2a", rough=0.85), mat("#3f281c", rough=0.9)
    hair, cloth = mat("#1a1210", rough=0.55), mat("#2a1d18", rough=0.95)
    eye, nail, fang = mat("#ffcf2a", glow=3.0), mat("#1e1612", rough=0.3), mat("#e8dcc2", rough=0.4)

    blob([
        ("spine", (0, 0, 0.45), (0.17, 0.13, 0.2), (0, 0, 0)),
        ("hips", (0, 0, 0.33), (0.15, 0.12, 0.12), (0, 0, 0)),
        ("head", (0, 0.02, 0.64), (0.18, 0.18, 0.21), (0, 0, 0)),
        ("head", (0, 0.06, 0.575), (0.11, 0.1, 0.08), (0, 0, 0)),
    ], skin, tris=1200, name="body")
    for sfx, sd in ((".R", 1), (".L", -1)):
        blob(seg("arm" + sfx, (sd * 0.1, 0, 0.52), (sd * 0.16, 0.14, 0.28), 0.032, 0.026)
             + [("arm" + sfx, (sd * 0.16, 0.15, 0.27), (0.06, 0.07, 0.045), (0, 0, 0))], skin, tris=260, name="arm")
        blob(seg("leg" + sfx, (sd * 0.06, 0, 0.3), (sd * 0.06, 0.01, 0.04), 0.035, 0.03)
             + [("leg" + sfx, (sd * 0.06, 0.04, 0.02), (0.06, 0.12, 0.04), (0, 0, 0))], skin, tris=220, name="leg")
    for z in (0.41, 0.45, 0.49):
        part("cyl", (0, 0.005, z), (0.17, 0.132, 0.014), "spine", skin2, seg=14)
    part("cyl", (0, 0, 0.29), (0.17, 0.14, 0.07), "hips", cloth, taper=1.1, seg=14)
    mirror("sphere", (0.042, 0.1, 0.66), (0.05, 0.03, 0.04), "head", skin2, sided=False, seg=8)
    mirror("sphere", (0.042, 0.108, 0.66), (0.024, 0.02, 0.024), "head", eye, sided=False, seg=6)
    mirror("cone", (0.022, 0.1, 0.552), (0.014, 0.014, 0.06), "head", fang, rot=(180, 0, 0), sided=False, seg=5)
    blob([("head", (0, -0.01, 0.69), (0.22, 0.21, 0.19), (0, 0, 0))]
         + seg("hair", (0, -0.07, 0.62), (0, -0.09, 0.08), 0.12, 0.09)
         + seg("head", (0.095, 0.03, 0.66), (0.1, 0.035, 0.27), 0.03, 0.022)
         + seg("head", (-0.095, 0.03, 0.66), (-0.1, 0.035, 0.27), 0.03, 0.022), hair, tris=900, name="hair")
    for dx in (-0.018, 0.0, 0.018):
        mirror("cone", (0.16 + dx, 0.19, 0.245), (0.011, 0.011, 0.1), "arm", nail, rot=(-130, 0, 0), seg=5)
    mesh = join("Jenglot")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.27), (0, 0, 0.34), "root"),
        ("spine", (0, 0, 0.34), (0, 0, 0.55), "hips"),
        ("head", (0, 0, 0.55), (0, 0.02, 0.78), "spine"),
        ("hair", (0, -0.06, 0.66), (0, -0.09, 0.08), "head"),
        ("arm.R", (0.11, 0, 0.53), (0.16, 0.15, 0.27), "spine"),
        ("leg.R", (0.06, 0, 0.3), (0.06, 0, 0.02), "hips"),
    ], mesh)
    # merayap tersentak-sentak
    anim(R, "walk", 14, {
        "leg.R": sway(34, frames=14), "leg.L": sway(34, frames=14, phase=PI),
        "arm.R": sway(22, frames=14, phase=PI, base=(25, 0, 0)), "arm.L": sway(22, frames=14, base=(25, 0, 0)),
        "spine": sway(5, frames=14, axis=2, base=(-22, 0, 0)),
        "head": [(0, (14, 0, 0), None), (3, (14, 0, 14), None), (7, (14, 0, 0), None), (10, (14, 0, -14), None), (14, (14, 0, 0), None)],
        "hair": sway(12, n=9, frames=14, base=(-14, 0, 0)),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (3, (0, 0, 0), (0, 0, 0.025)), (7, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, 0, 0.025)), (14, (0, 0, 0), (0, 0, 0))],
    })
    anim(R, "attack", 12, {
        "arm.R": [(0, (25, 0, 0), None), (4, (110, 0, 30), None), (7, (-20, 0, -25), None), (12, (25, 0, 0), None)],
        "arm.L": [(0, (25, 0, 0), None), (5, (110, 0, -30), None), (8, (-20, 0, 25), None), (12, (25, 0, 0), None)],
        "spine": [(0, (-22, 0, 0), None), (4, (0, 0, 10), None), (8, (-35, 0, -10), None), (12, (-22, 0, 0), None)],
        "head": [(0, (14, 0, 0), None), (6, (-10, 0, 0), None), (12, (14, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 22, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (-10, 0, 0), (0, 0, 0.04)), (14, (85, 0, 12), (0, -0.03, 0.02)), (22, (90, 0, 12), (0, -0.03, 0.0))],
        "arm.R": [(0, (0, 0, 0), None), (22, (-60, 0, 50), None)], "arm.L": [(0, (0, 0, 0), None), (22, (-50, 0, -55), None)],
        "leg.R": [(0, (0, 0, 0), None), (22, (30, 0, 0), None)],
        "hair": [(0, (0, 0, 0), None), (22, (-60, 0, 0), None)],
    }, loop=False)
    anim(R, "idle", 30, {
        "head": [(0, (10, 0, 0), None), (6, (10, 0, 30), None), (9, (10, 0, 30), None), (15, (10, 0, -30), None), (20, (10, 0, -30), None), (30, (10, 0, 0), None)],
        "spine": sway(3, n=7, frames=30, base=(-15, 0, 0)), "hair": sway(6, n=7, frames=30, axis=1),
        "arm.R": sway(8, n=7, frames=30, base=(25, 0, 0)), "arm.L": sway(8, n=7, frames=30, base=(25, 0, 0), phase=PI),
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 7, 25), ("walk", 3, 70), ("attack", 5, 30), ("die", 22, 40)], target=(0, 0, 0.4), dist=1.8)
