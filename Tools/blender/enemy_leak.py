"""Leak HD (Bali): kepala terbang bermata melotot, taring panjang, lidah menjulur, rambut liar,
di bawahnya untaian cahaya merah menyala (pengganti organ, dibuat tidak gore). Musuh terbang."""
from ntd_lib import *


def build(king=False):
    skin, skin2 = mat("#d9b38c", rough=0.7), mat("#b48a62", rough=0.75)
    hair, white = mat("#1c1816", rough=0.6), mat("#f2ede2", rough=0.4)
    iris, tongue = mat("#ff3a1a", glow=3.0), mat("#c8303a", rough=0.35)
    fang, glow1, glow2 = mat("#f4ecd8", rough=0.35), flame_mat(1, 0.60, 0.20), flame_mat(2, 0.55, 0.05)
    gold = mat("#e0b33a", rough=0.35, metal=0.6)

    blob([
        ("head", (0, 0, 0.78), (0.36, 0.34, 0.36), (0, 0, 0)),
        ("head", (0, 0.08, 0.7), (0.3, 0.22, 0.2), (0, 0, 0)),     # pipi & rahang lebar
        ("head", (0, 0.15, 0.74), (0.12, 0.12, 0.12), (0, 0, 0)),  # hidung besar
        ("head", (0, 0.12, 0.86), (0.32, 0.12, 0.08), (0, 0, 0)),  # alis tebal
    ], skin, tris=1600, name="head")
    mirror("sphere", (0.085, 0.16, 0.8), (0.12, 0.1, 0.12), "head", white, sided=False, seg=14)
    mirror("sphere", (0.085, 0.205, 0.8), (0.06, 0.03, 0.06), "head", iris, sided=False, seg=10)
    part("sphere", (0, 0.18, 0.64), (0.2, 0.07, 0.07), "head", hair, seg=12)  # mulut menganga
    for side in (1, -1):
        part("cone", (side * 0.07, 0.19, 0.68), (0.035, 0.035, 0.16), "head", fang, rot=(15, -side * 10, 0), seg=6)
        part("cone", (side * 0.05, 0.19, 0.6), (0.028, 0.028, 0.1), "head", fang, rot=(180, 0, 0), seg=6)
    blob(seg("tongue", (0, 0.18, 0.63), (0, 0.24, 0.28), 0.04, 0.025), tongue, tris=300, name="tongue")
    # rambut liar mencuat
    part("sphere", (0, -0.04, 0.84), (0.4, 0.36, 0.34), "head", hair, seg=16)
    for i in range(12):
        a = 2 * PI * i / 12
        part("cone", (math.cos(a) * 0.17, -0.06 + math.sin(a) * 0.15, 0.86 + 0.08 * math.sin(a * 2)), (0.09, 0.06, 0.26), "hair", hair,
             rot=(-60 * math.sin(a) - 30, 60 * math.cos(a), 0), seg=6)
    part("cyl", (0, 0.0, 0.9), (0.37, 0.35, 0.03), "head", gold, seg=18)   # ikat kepala emas
    # untaian cahaya
    for i, (x, y, L) in enumerate(((0.07, 0.02, 0.42), (-0.07, 0.0, 0.48), (0.0, -0.06, 0.55), (0.02, 0.07, 0.36))):
        b = "tendril%d" % i
        blob(seg(b, (x, y, 0.62), (x * 1.3, y * 1.3, 0.62 - L), 0.045, 0.02), glow1 if i % 2 else glow2, tris=200, name=b)
    if king:  # Raja Kuyang: mahkota tinggi bertatah, untaian lebih banyak
        gem = mat("#b04aff", glow=2.5)
        for i in range(7):
            a = PI * 0.1 + PI * 0.8 * i / 6
            part("cone", (math.cos(a) * 0.15, 0.05 + math.sin(a) * 0.12, 0.98), (0.07, 0.035, 0.22), "head", gold, seg=6)
        part("sphere", (0, 0.2, 0.95), (0.06, 0.04, 0.06), "head", gem, seg=8)
        for i, (x, y, L) in enumerate(((0.12, -0.04, 0.5), (-0.12, -0.03, 0.45))):
            blob(seg("tendril%d" % i, (x, y, 0.62), (x * 1.4, y * 1.4, 0.62 - L), 0.04, 0.018), glow2, tris=180, name="t")
    mesh = join("RajaKuyang" if king else "Leak")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("head", (0, 0, 0.6), (0, 0, 0.95), "root"),
        ("hair", (0, -0.04, 0.85), (0, -0.1, 1.05), "head"),
        ("tongue", (0, 0.18, 0.63), (0, 0.24, 0.28), "head"),
        ("tendril0", (0.07, 0.02, 0.62), (0.09, 0.026, 0.2), "head"),
        ("tendril1", (-0.07, 0.0, 0.62), (-0.09, 0.0, 0.14), "head"),
        ("tendril2", (0.0, -0.06, 0.62), (0.0, -0.08, 0.07), "head"),
        ("tendril3", (0.02, 0.07, 0.62), (0.026, 0.09, 0.26), "head"),
    ], mesh)
    anim(R, "walk", 30, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, 0, 0.06)), (15, (0, 0, 0), (0, 0, 0)), (23, (0, 0, 0), (0, 0, 0.06)), (30, (0, 0, 0), (0, 0, 0))],
        "head": sway(8, n=7, frames=30, axis=2, base=(-6, 0, 0)),
        "hair": sway(10, n=7, frames=30, axis=1, phase=1.0),
        "tongue": sway(18, n=7, frames=30, axis=1, phase=0.5),
        "tendril0": sway(22, n=7, frames=30, phase=0.0, base=(-20, 0, 0)), "tendril1": sway(22, n=7, frames=30, phase=1.2, base=(-25, 0, 0)),
        "tendril2": sway(22, n=7, frames=30, phase=2.4, base=(-30, 0, 0)), "tendril3": sway(22, n=7, frames=30, phase=3.6, base=(-15, 0, 0)),
    })
    anim(R, "attack", 14, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0), (0, -0.06, 0.05)), (8, (0, 0, 0), (0, 0.18, -0.05)), (14, (0, 0, 0), (0, 0, 0))],
        "head": [(0, (-6, 0, 0), None), (5, (12, 0, 0), None), (8, (-25, 0, 0), None), (14, (-6, 0, 0), None)],
        "tongue": [(0, (0, 0, 0), None), (5, (30, 0, 0), None), (8, (-50, 0, 0), None), (14, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 22, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (-20, 0, 15), (0, 0, 0.08)), (16, (70, 0, 40), (0, 0, -0.35)), (22, (85, 0, 45), (0, 0, -0.5), 0.6)],
        "tendril0": [(0, (0, 0, 0), None), (22, (70, 0, 0), None, 0.2)], "tendril1": [(0, (0, 0, 0), None), (22, (60, 0, 0), None, 0.2)],
        "tendril2": [(0, (0, 0, 0), None), (22, (80, 0, 0), None, 0.2)], "tendril3": [(0, (0, 0, 0), None), (22, (50, 0, 0), None, 0.2)],
    }, loop=False)
    anim(R, "idle", 40, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (20, (0, 0, 0), (0, 0, 0.05)), (40, (0, 0, 0), (0, 0, 0))],
        "head": [(0, (0, 0, 0), None), (12, (0, 0, 28), None), (28, (0, 0, -28), None), (40, (0, 0, 0), None)],
        "tongue": sway(12, n=9, frames=40, axis=1),
        "tendril0": sway(15, n=9, frames=40), "tendril1": sway(15, n=9, frames=40, phase=1.5),
        "tendril2": sway(15, n=9, frames=40, phase=3), "tendril3": sway(15, n=9, frames=40, phase=4.5),
    })
    if king:   # melayang mundur, lalu menerjang naik sambil menjerit; untaian cahaya mengembang
        anim(R, "roar", 40, {
            "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, -0.12, -0.08)), (16, (0, 0, 0), (0, 0.10, 0.16)), (30, (0, 0, 0), (0, 0.08, 0.12)), (40, (0, 0, 0), (0, 0, 0))],
            "head": [(0, (0, 0, 0), None), (10, (-22, 0, 0), None), (16, (26, 0, 0), None)] + [(18 + 2 * k, (24, 0, 7 if k % 2 else -7), None) for k in range(6)] + [(40, (0, 0, 0), None)],
            "tongue": sway(30, n=9, frames=40, axis=1),
            "tendril0": sway(38, n=9, frames=40), "tendril1": sway(38, n=9, frames=40, phase=1.5),
            "tendril2": sway(38, n=9, frames=40, phase=3), "tendril3": sway(38, n=9, frames=40, phase=4.5),
        }, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 20), ("walk", 8, 60), ("attack", 8, 30), ("die", 14, 40)], target=(0, 0, 0.6), dist=2.4)
