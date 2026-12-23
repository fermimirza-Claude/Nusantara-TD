"""Banaspati HD: tengkorak menyala diselubungi api besar, rahang menggertak, bara beterbangan."""
from ntd_lib import *


def build():
    bone, bone2 = mat("#fff0c8", glow=0.6, rough=0.5), mat("#e8c890", glow=0.3, rough=0.6)
    sock, eye = mat("#2a0a04", rough=0.4), mat("#fff6a0", glow=4.0)
    core, mid, outer = mat("#ffe27a", glow=2.6), flame_mat(1, 0.60, 0.08), flame_mat(2, 0.42, 0.98)

    inner = flame_mat(3, 0.62, 1.2)
    # tengkorak
    blob([
        ("skull", (0, 0, 0.66), (0.34, 0.36, 0.34), (0, 0, 0)),
        ("skull", (0, 0.1, 0.58), (0.26, 0.2, 0.18), (0, 0, 0)),
        ("skull", (0, 0.13, 0.67), (0.3, 0.12, 0.1), (0, 0, 0)),
    ], bone, tris=1400, name="skull")
    mirror("sphere", (0.07, 0.18, 0.66), (0.1, 0.06, 0.1), "skull", sock, sided=False, seg=12)
    mirror("sphere", (0.07, 0.205, 0.66), (0.04, 0.02, 0.04), "skull", eye, sided=False, seg=8)
    part("cone", (0, 0.205, 0.6), (0.06, 0.04, 0.06), "skull", sock, rot=(180, 0, 0), seg=6)
    for i in range(6):
        part("box", (-0.075 + i * 0.03, 0.19, 0.535), (0.024, 0.02, 0.04), "skull", bone2)
    blob([("jaw", (0, 0.1, 0.48), (0.24, 0.2, 0.08), (0, 0, 0))], bone, tris=500, name="jaw")
    for i in range(6):
        part("box", (-0.075 + i * 0.03, 0.18, 0.51), (0.024, 0.02, 0.035), "jaw", bone2)
    # api: lapisan luar, tengah, dalam
    for i in range(10):
        a = 2 * PI * i / 10
        part("cone", (math.cos(a) * 0.17, math.sin(a) * 0.15 - 0.06, 0.74), (0.16, 0.13, 0.48 + 0.1 * (i % 3)), "flame%d" % (i % 3), outer,
             rot=(-30 + 22 * math.sin(a), 22 * math.cos(a), 0), seg=8)
    for i in range(6):
        a = 2 * PI * i / 6 + 0.3
        part("cone", (math.cos(a) * 0.1, math.sin(a) * 0.08 - 0.05, 0.8), (0.12, 0.1, 0.42), "flame%d" % (i % 3), inner, rot=(-22, 0, 0), seg=8)
    part("cone", (0, -0.06, 0.92), (0.12, 0.1, 0.4), "flame0", core, rot=(-18, 0, 0), seg=8)
    blob([("body", (0, -0.02, 0.36), (0.3, 0.28, 0.3), (0, 0, 0))] + seg("body", (0, -0.03, 0.32), (0, -0.08, 0.08), 0.12, 0.04), mid, tris=500, name="tail")
    for i in range(7):
        a = 2 * PI * i / 7
        part("sphere", (math.cos(a) * 0.32, math.sin(a) * 0.3, 0.3 + 0.2 * (i % 3) / 2), (0.045, 0.045, 0.045), "sparks", core, seg=6)
    mesh = join("Banaspati")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("body", (0, 0, 0.1), (0, 0, 0.45), "root"),
        ("skull", (0, 0, 0.45), (0, 0, 0.85), "body"),
        ("jaw", (0, 0.02, 0.56), (0, 0.18, 0.5), "skull"),
        ("flame0", (0, -0.04, 0.74), (0, -0.12, 1.25), "skull"),
        ("flame1", (0.06, -0.04, 0.74), (0.08, -0.12, 1.2), "skull"),
        ("flame2", (-0.06, -0.04, 0.74), (-0.08, -0.12, 1.2), "skull"),
        ("sparks", (0, 0, 0.4), (0, 0, 0.5), "root"),
    ], mesh)
    chomp = lambda F: [(i * F // 4, ((-14 if i % 2 else 0), 0, 0), None) for i in range(5)]
    anim(R, "walk", 24, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (12, (0, 0, 0), (0, 0, 0.06)), (24, (0, 0, 0), (0, 0, 0))],
        "body": sway(10, n=7, frames=24, base=(-14, 0, 0)),
        "skull": sway(6, n=7, frames=24, axis=2),
        "jaw": chomp(24),
        "flame0": flick(24, seed=11), "flame1": flick(24, seed=12), "flame2": flick(24, seed=13),
        "sparks": [(0, (0, 0, 0), None), (12, (0, 0, 180), None), (24, (0, 0, 359), None)],
    })
    anim(R, "attack", 14, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0), (0, -0.06, 0.06)), (8, (0, 0, 0), (0, 0.18, 0)), (14, (0, 0, 0), (0, 0, 0))],
        "jaw": [(0, (0, 0, 0), None), (5, (-35, 0, 0), None), (8, (0, 0, 0), None), (14, (0, 0, 0), None)],
        "skull": [(0, (0, 0, 0), None), (5, (14, 0, 0), None), (8, (-18, 0, 0), None), (14, (0, 0, 0), None)],
        "flame0": flick(14, seed=14, a=25, s1=1.35), "flame1": flick(14, seed=15, a=25, s1=1.35), "flame2": flick(14, seed=16, a=25, s1=1.35),
    }, loop=False)
    anim(R, "die", 22, {
        "skull": [(0, (0, 0, 0), (0, 0, 0)), (8, (-20, 0, 25), (0, 0, 0.1)), (22, (70, 0, 60), (0, 0, -0.35))],
        "jaw": [(0, (0, 0, 0), None), (8, (-40, 0, 0), None), (22, (-10, 0, 20), None)],
        "flame0": [(0, (0, 0, 0), None, 1.0), (10, (0, 0, 0), None, 0.6), (22, (0, 0, 0), None, 0.01)],
        "flame1": [(0, (0, 0, 0), None, 1.0), (22, (0, 0, 0), None, 0.01)], "flame2": [(0, (0, 0, 0), None, 1.0), (22, (0, 0, 0), None, 0.01)],
        "body": [(0, (0, 0, 0), None, 1.0), (22, (0, 0, 0), None, 0.05)],
        "sparks": [(0, (0, 0, 0), None, 1.0), (8, (0, 0, 90), None, 1.8), (22, (0, 0, 180), None, 0.01)],
    }, loop=False)
    anim(R, "idle", 32, {
        "jaw": chomp(32), "skull": sway(10, n=9, frames=32, axis=2),
        "flame0": flick(32, seed=17), "flame1": flick(32, seed=18), "flame2": flick(32, seed=19),
        "sparks": [(0, (0, 0, 0), None), (16, (0, 0, 180), None), (32, (0, 0, 359), None)],
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 20), ("walk", 6, 60), ("attack", 5, 30), ("die", 10, 40)], target=(0, 0, 0.6), dist=2.4)
