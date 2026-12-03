"""Percikan Banaspati HD: roh api kecil, inti kuning terang, lidah api berlapis, wajah jahil."""
from ntd_lib import *


def build():
    core, mid, outer = mat("#fff1a0", glow=3.0), mat("#ffb020", glow=2.4), mat("#ff5a1f", glow=1.8)
    dark, spark = mat("#3a1206", rough=0.4), mat("#fff8e0", glow=4.0)

    blob([("core", (0, 0, 0.3), (0.34, 0.32, 0.34), (0, 0, 0)), ("core", (0, 0, 0.44), (0.2, 0.2, 0.2), (0, 0, 0))], mid, tris=900, name="core")
    part("sphere", (0, 0.05, 0.31), (0.24, 0.22, 0.24), "core", core, seg=16)
    # wajah
    mirror("sphere", (0.06, 0.16, 0.34), (0.06, 0.03, 0.08), "core", dark, rot=(0, 0, -12), sided=False, seg=10)
    mirror("sphere", (0.055, 0.172, 0.355), (0.02, 0.012, 0.02), "core", spark, sided=False, seg=6)
    part("sphere", (0, 0.165, 0.26), (0.1, 0.03, 0.04), "core", dark, seg=10)
    # lidah api: tiga lapis kerucut melengkung ke atas-belakang
    for i in range(7):
        a = 2 * PI * i / 7
        b = "flame%d" % (i % 3)
        part("cone", (math.cos(a) * 0.12, math.sin(a) * 0.1 - 0.03, 0.47), (0.12, 0.1, 0.3 + 0.08 * (i % 2)), b, outer,
             rot=(-25 + 20 * math.sin(a), 20 * math.cos(a), 0), seg=8)
    for i in range(4):
        a = 2 * PI * i / 4 + 0.4
        part("cone", (math.cos(a) * 0.06, math.sin(a) * 0.05 - 0.02, 0.5), (0.09, 0.08, 0.26), "flame%d" % (i % 3), mid, rot=(-18, 0, 0), seg=8)
    part("cone", (0, -0.02, 0.62), (0.08, 0.07, 0.28), "flame0", core, rot=(-15, 0, 0), seg=8)
    for i in range(5):
        a = 2 * PI * i / 5
        part("sphere", (math.cos(a) * 0.2, math.sin(a) * 0.2, 0.18 + 0.12 * (i % 2)), (0.035, 0.035, 0.035), "sparks", spark, seg=6)
    mesh = join("PercikanBanaspati")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("core", (0, 0, 0.12), (0, 0, 0.45), "root"),
        ("flame0", (0, 0, 0.42), (0, -0.04, 0.8), "core"),
        ("flame1", (0.03, 0, 0.42), (0.04, -0.04, 0.78), "core"),
        ("flame2", (-0.03, 0, 0.42), (-0.04, -0.04, 0.78), "core"),
        ("sparks", (0, 0, 0.25), (0, 0, 0.35), "core"),
    ], mesh)
    anim(R, "walk", 16, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (4, (0, 0, 0), (0, 0, 0.08)), (8, (0, 0, 0), (0, 0, 0)), (12, (0, 0, 0), (0, 0, 0.08)), (16, (0, 0, 0), (0, 0, 0))],
        "core": sway(6, n=5, frames=16, axis=2, base=(-8, 0, 0)),
        "flame0": flick(16, seed=1), "flame1": flick(16, seed=2), "flame2": flick(16, seed=3),
        "sparks": [(0, (0, 0, 0), None), (8, (0, 0, 180), None), (16, (0, 0, 359), None)],
    })
    anim(R, "attack", 12, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (4, (0, 0, 0), (0, -0.05, 0.05)), (7, (0, 0, 0), (0, 0.16, 0.0)), (12, (0, 0, 0), (0, 0, 0))],
        "core": [(0, (0, 0, 0), None, 1.0), (4, (10, 0, 0), None, 0.85), (7, (-20, 0, 0), None, 1.25), (12, (0, 0, 0), None, 1.0)],
        "flame0": flick(12, seed=4, a=25), "flame1": flick(12, seed=5, a=25), "flame2": flick(12, seed=6, a=25),
    }, loop=False)
    # padam: mengembang sesaat lalu mengecil habis
    anim(R, "die", 16, {
        "core": [(0, (0, 0, 0), None, 1.0), (4, (0, 0, 20), None, 1.3), (16, (0, 0, 90), None, 0.02)],
        "flame0": [(0, (0, 0, 0), None, 1.0), (16, (40, 0, 0), None, 0.1)],
        "sparks": [(0, (0, 0, 0), None, 1.0), (6, (0, 0, 90), None, 2.0), (16, (0, 0, 180), None, 0.01)],
    }, loop=False)
    anim(R, "idle", 24, {
        "core": [(0, (0, 0, 0), None, 1.0), (12, (0, 0, 0), None, 1.06), (24, (0, 0, 0), None, 1.0)],
        "flame0": flick(24, seed=7), "flame1": flick(24, seed=8), "flame2": flick(24, seed=9),
        "sparks": [(0, (0, 0, 0), None), (12, (0, 0, 180), None), (24, (0, 0, 359), None)],
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 20), ("walk", 4, 60), ("attack", 7, 30), ("die", 5, 40)], target=(0, 0, 0.38), dist=1.6)
