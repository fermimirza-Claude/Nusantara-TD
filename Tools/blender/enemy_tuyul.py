"""Tuyul HD: makhluk kecil botak, telinga runcing, mata kuning menyala, membawa kantong uang curian."""
from ntd_lib import *



def build():
    skin, skinD = mat("#a3ae90"), mat("#7d8a6c")
    cloth, rope = mat("#efe6cf", rough=0.8), mat("#b88a52", rough=0.8)
    eye, pupil = mat("#ffd83a", glow=3.0), mat("#1a0f08", rough=0.3)
    mouth, fang = mat("#3a1a16"), mat("#f4efe0", rough=0.4)
    bag, coin = mat("#8a5a32", rough=0.85), mat("#ffcf3a", glow=0.4, rough=0.3, metal=0.8)

    # kepala besar & botak
    part("sphere", (0, 0.01, 0.66), (0.36, 0.32, 0.33), "head", skin, seg=24)
    part("sphere", (0, -0.015, 0.73), (0.33, 0.30, 0.24), "head", skin, seg=20)
    mirror("sphere", (0.072, 0.15, 0.718), (0.11, 0.05, 0.035), "brow_dummy", skinD, rot=(0, 0, -18), seg=10)
    mirror("sphere", (0.07, 0.135, 0.665), (0.085, 0.085, 0.085), "eye_dummy", eye)
    mirror("sphere", (0.07, 0.175, 0.665), (0.035, 0.03, 0.05), "eye_dummy", pupil, seg=10)
    part("sphere", (0, 0.17, 0.625), (0.05, 0.06, 0.04), "head", skinD, seg=10)
    part("sphere", (0, 0.15, 0.575), (0.14, 0.04, 0.03), "head", mouth, seg=12)
    mirror("cone", (0.035, 0.165, 0.567), (0.022, 0.022, 0.04), "fang_dummy", fang, rot=(180, 0, 0), seg=6)
    mirror("cone", (0.24, 0.0, 0.69), (0.09, 0.035, 0.2), "ear", skin, rot=(0, 75, 0), seg=10)
    # badan buncit
    part("sphere", (0, 0.0, 0.45), (0.26, 0.22, 0.22), "spine", skin)
    part("sphere", (0, 0.025, 0.36), (0.27, 0.25, 0.22), "hips", skin)
    part("cyl", (0, 0.01, 0.28), (0.25, 0.23, 0.08), "hips", cloth)
    part("cyl", (0, 0.01, 0.32), (0.26, 0.24, 0.022), "hips", rope)
    part("box", (0, 0.125, 0.21), (0.11, 0.025, 0.11), "hips", cloth, rot=(8, 0, 0))
    # lengan & kaki
    mirror("capsule", (0.165, 0.005, 0.37), (0.075, 0.075, 0.2), "arm", skin, rot=(0, -10, 0), seg=12)
    mirror("sphere", (0.19, 0.015, 0.255), (0.085, 0.08, 0.085), "arm", skin, seg=12)
    mirror("capsule", (0.075, 0.0, 0.165), (0.085, 0.085, 0.17), "leg", skin, seg=12)
    mirror("sphere", (0.08, 0.035, 0.03), (0.09, 0.15, 0.06), "leg", skinD, seg=12)
    # kantong uang curian di tangan kanan
    part("sphere", (0.22, 0.03, 0.15), (0.15, 0.14, 0.16), "bag", bag)
    part("cyl", (0.22, 0.03, 0.235), (0.06, 0.06, 0.04), "bag", rope, seg=10)
    part("cyl", (0.22, 0.03, 0.258), (0.05, 0.05, 0.012), "bag", coin, seg=12)
    part("cyl", (0.205, 0.05, 0.268), (0.05, 0.05, 0.012), "bag", coin, rot=(20, 0, 15), seg=12)

    # mata & taring ikut kepala (bukan tulang sendiri)
    for o in bpy.context.scene.objects:
        for vg in o.vertex_groups:
            if vg.name.startswith(("eye_dummy", "fang_dummy", "brow_dummy")):
                vg.name = "head"
    mesh = join("Tuyul")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.27), (0, 0, 0.36), "root"),
        ("spine", (0, 0, 0.36), (0, 0, 0.5), "hips"),
        ("head", (0, 0, 0.5), (0, 0, 0.85), "spine"),
        ("ear.R", (0.18, 0, 0.68), (0.33, -0.02, 0.74), "head"),
        ("arm.R", (0.14, 0, 0.46), (0.2, 0.02, 0.26), "spine"),
        ("leg.R", (0.075, 0, 0.27), (0.075, 0, 0.02), "hips"),
        ("bag", (0.22, 0.03, 0.26), (0.22, 0.03, 0.1), "arm.R"),
    ], mesh)

    PI = 3.14159
    # lari mengendap-endap: badan condong, kaki cepat, telinga mengepak
    anim(R, "walk", 20, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0), (0, 0, 0.035)), (10, (0, 0, 0), (0, 0, 0)), (15, (0, 0, 0), (0, 0, 0.035)), (20, (0, 0, 0), (0, 0, 0))],
        "leg.R": sway(34, phase=0), "leg.L": sway(34, phase=PI),
        "arm.L": sway(32, phase=0), "arm.R": sway(14, phase=PI),
        "hips": sway(6, axis=2), "spine": sway(4, axis=2, phase=PI, base=(-16, 0, 0)),
        "head": sway(5, n=9, axis=0, base=(10, 0, 0)),
        "ear.R": sway(14, n=9, axis=1), "ear.L": sway(14, n=9, axis=1, phase=PI),
        "bag": sway(22, phase=PI + 0.6),
    })
    # hantaman kantong uang
    anim(R, "attack", 16, {
        "spine": [(0, (0, 0, 0), None), (6, (12, 0, 8), None), (9, (-28, 0, -6), None), (16, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (6, (-8, 0, 0), None), (9, (12, 0, 0), None), (16, (0, 0, 0), None)],
        "arm.R": [(0, (0, 0, 0), None), (6, (150, 0, 15), None), (9, (25, 0, 0), None), (16, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (6, (60, 0, -20), None), (9, (-20, 0, 0), None), (16, (0, 0, 0), None)],
        "bag": [(0, (0, 0, 0), None), (6, (40, 0, 0), None), (9, (-50, 0, 0), None), (16, (0, 0, 0), None)],
        "ear.R": [(0, (0, 0, 0), None), (6, (0, 20, 0), None), (9, (0, -25, 0), None), (16, (0, 0, 0), None)],
        "ear.L": [(0, (0, 0, 0), None), (6, (0, -20, 0), None), (9, (0, 25, 0), None), (16, (0, 0, 0), None)],
    }, loop=False)
    # jatuh terlentang, kantong terlepas
    anim(R, "die", 24, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (4, (-10, 0, 0), (0, 0, 0.08)), (14, (82, 0, 10), (0, -0.05, 0.03)), (18, (92, 0, 10), (0, -0.06, 0.0)), (24, (88, 0, 10), (0, -0.06, 0.0))],
        "arm.R": [(0, (0, 0, 0), None), (8, (-70, 0, 40), None), (24, (-40, 0, 70), None)],
        "arm.L": [(0, (0, 0, 0), None), (8, (-70, 0, -40), None), (24, (-40, 0, -70), None)],
        "leg.R": [(0, (0, 0, 0), None), (12, (40, 0, 0), None), (24, (25, 0, 0), None)],
        "leg.L": [(0, (0, 0, 0), None), (12, (55, 0, 0), None), (24, (30, 0, 0), None)],
        "ear.R": [(0, (0, 0, 0), None), (24, (0, 35, 0), None)],
        "ear.L": [(0, (0, 0, 0), None), (24, (0, -35, 0), None)],
        "bag": [(0, (0, 0, 0), None), (10, (70, 0, 0), None), (24, (95, 0, 0), None)],
    }, loop=False)
    # diam: celingak-celinguk sambil memeluk kantong
    anim(R, "idle", 40, {
        "spine": sway(3, n=9, frames=40, base=(-6, 0, 0)),
        "head": [(0, (0, 0, 0), None), (10, (0, 0, 22), None), (20, (0, 0, 0), None), (30, (0, 0, -22), None), (40, (0, 0, 0), None)],
        "ear.R": sway(8, n=9, frames=40, axis=1), "ear.L": sway(8, n=9, frames=40, axis=1, phase=PI),
        "arm.R": sway(5, n=5, frames=40, base=(10, 0, 0)), "bag": sway(6, n=5, frames=40),
    })

    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 25), ("walk", 5, 70), ("attack", 7, 30), ("die", 24, 35)], target=(0, 0, 0.42), dist=1.9)
