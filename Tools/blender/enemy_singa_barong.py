"""Singa Barong HD (boss, Reog Ponorogo): kepala singa raksasa bersurai merah dengan kipas bulu merak
(dadak merak) menjulang, dipikul sosok penari bercelana hitam."""
from ntd_lib import *
from ntd_lib import fur as fur_tufts


def build():
    fur, mane, mane2 = mat("#c8862a", rough=0.8), mat("#b02a1c", rough=0.85), mat("#e0582a", rough=0.85)
    white, eye, mouth, fang = mat("#f4ecdc", rough=0.4), mat("#ff3a1a", glow=2.4), mat("#3a0a0a"), mat("#fff6e0", rough=0.3)
    pants, skin, gold = mat("#141214", rough=0.9), mat("#a87452", rough=0.7), mat("#e8b83a", rough=0.3, metal=0.7)
    pea, pea2, pea_eye, pea_dot = mat("#1f6a5a", rough=0.5), mat("#2a8a4a", rough=0.5), mat("#1a3aa8", rough=0.4), mat("#e8c83a", glow=0.6)

    # penari (kaki & pinggang)
    blob([("hips", (0, 0, 0.42), (0.26, 0.18, 0.16), (0, 0, 0))], pants, tris=400, name="hips")
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        blob(seg("leg" + sfx, (sd * 0.07, 0, 0.42), (sd * 0.08, 0.01, 0.07), 0.06, 0.045), pants, tris=300, name="leg")
        part("sphere", (sd * 0.08, 0.04, 0.03), (0.08, 0.16, 0.06), "leg" + sfx, skin, seg=10)
        part("cyl", (sd * 0.08, 0.01, 0.1), (0.08, 0.08, 0.03), "leg" + sfx, gold, seg=10)
    part("cyl", (0, 0, 0.5), (0.27, 0.2, 0.05), "hips", gold, seg=14)
    # kepala singa besar
    fur["kind"] = mane["kind"] = mane2["kind"] = "fur"
    lion = blob([
        ("head", (0, 0.05, 0.78), (0.52, 0.5, 0.48), (0, 0, 0)),
        ("head", (0, 0.27, 0.72), (0.34, 0.26, 0.24), (0, 0, 0)),
        ("head", (0, 0.24, 0.88), (0.42, 0.18, 0.12), (0, 0, 0)),
    ], fur, tris=1800, name="head")
    for i in range(16):  # surai merah berlapis
        a = 2 * PI * i / 16
        part("cone", (math.cos(a) * 0.27, 0.0 + math.sin(a) * 0.08, 0.78 + math.sin(a) * 0.26), (0.13, 0.08, 0.26),
             "head", mane if i % 2 else mane2, rot=(0, 90 - math.degrees(a), 0) if False else (90 - 90 * math.sin(a), 0, -math.degrees(math.cos(a)) * 0.9), seg=6)
    back = lambda c, n: c.y < 0.17 and c.z > 0.55
    fur_tufts(lion, "head", mane, n=110, length=0.24, width=0.05, seed=1, droop=0.6, pred=back)
    fur_tufts(lion, "head", mane2, n=60, length=0.20, width=0.042, seed=2, droop=0.45, pred=back)
    part("sphere", (0, 0.36, 0.73), (0.2, 0.12, 0.12), "head", white, seg=12)
    mirror("sphere", (0.12, 0.3, 0.86), (0.13, 0.08, 0.12), "head", white, sided=False, seg=12)
    mirror("sphere", (0.12, 0.34, 0.86), (0.06, 0.03, 0.06), "head", eye, sided=False, seg=8)
    blob([("jaw", (0, 0.3, 0.58), (0.3, 0.22, 0.08), (0, 0, 0))], fur, tris=300, name="jaw")
    part("sphere", (0, 0.36, 0.63), (0.22, 0.08, 0.06), "jaw", mouth, seg=10)
    for sd in (1, -1):
        part("cone", (sd * 0.08, 0.4, 0.66), (0.035, 0.035, 0.11), "head", fang, rot=(180, 0, 0), seg=6)
        part("cone", (sd * 0.07, 0.38, 0.6), (0.03, 0.03, 0.08), "jaw", fang, seg=6)
    # kipas bulu merak
    for i in range(15):
        a = PI * (0.05 + 0.9 * i / 14)
        L = 0.75 + 0.15 * math.sin(a)
        cx, cz = math.cos(a) * L * 0.5, 1.0 + math.sin(a) * L * 0.5
        part("sphere", (cx, -0.12, cz), (0.1, 0.02, L), "fan", pea if i % 2 else pea2, rot=(0, 90 - math.degrees(a), 0), seg=8)
        part("sphere", (math.cos(a) * L * 0.92, -0.1, 1.0 + math.sin(a) * L * 0.92), (0.11, 0.02, 0.13), "fan", pea_eye, rot=(0, 90 - math.degrees(a), 0), seg=10)
        part("sphere", (math.cos(a) * L * 0.92, -0.09, 1.0 + math.sin(a) * L * 0.92), (0.05, 0.02, 0.06), "fan", pea_dot, rot=(0, 90 - math.degrees(a), 0), seg=8)
    part("cyl", (0, -0.1, 1.0), (0.24, 0.06, 0.06), "fan", gold, rot=(90, 0, 0), seg=14)
    mesh = join("SingaBarong")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.36), (0, 0, 0.52), "root"),
        ("head", (0, 0, 0.52), (0, 0.1, 1.0), "hips"),
        ("jaw", (0, 0.16, 0.66), (0, 0.42, 0.58), "head"),
        ("fan", (0, -0.1, 0.95), (0, -0.1, 1.7), "head"),
        ("leg.R", (0.07, 0, 0.42), (0.08, 0, 0.03), "hips"),
    ], mesh)
    anim(R, "walk", 26, {
        "leg.R": sway(26, frames=26), "leg.L": sway(26, frames=26, phase=PI),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, 0.03)), (13, (0, 0, 0), (0, 0, 0)), (19, (0, 0, 0), (0, 0, 0.03)), (26, (0, 0, 0), (0, 0, 0))],
        "head": sway(9, n=9, frames=26, axis=2), "fan": sway(6, n=9, frames=26, axis=1, phase=1.0),
        "jaw": [(0, (0, 0, 0), None), (6, (-14, 0, 0), None), (13, (0, 0, 0), None), (19, (-14, 0, 0), None), (26, (0, 0, 0), None)],
    })
    anim(R, "attack", 18, {
        "head": [(0, (0, 0, 0), None), (7, (16, 0, 0), None), (10, (-26, 0, 0), None), (18, (0, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (7, (-35, 0, 0), None), (10, (0, 0, 0), None), (18, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, 0.14, 0)), (18, (0, 0, 0), (0, 0, 0))],
        "fan": [(0, (0, 0, 0), None), (7, (-10, 0, 0), None), (10, (14, 0, 0), None), (18, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 26, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (-8, 0, 0), (0, 0, 0.03)), (18, (84, 0, 10), (0, -0.05, 0.05)), (26, (88, 0, 10), (0, -0.05, 0.04))],
        "jaw": [(0, (0, 0, 0), None), (26, (-30, 0, 0), None)], "fan": [(0, (0, 0, 0), None), (26, (20, 0, 15), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "head": [(0, (0, 0, 0), None), (10, (0, 0, 20), None), (20, (0, 0, 0), None), (30, (0, 0, -20), None), (40, (0, 0, 0), None)],
        "fan": sway(5, n=9, frames=40, axis=1), "jaw": sway(10, n=9, frames=40, base=(-8, 0, 0)),
    })
    anim(R, "roar", 42, {   # merak mengibas & kepala dhadhak mengibaskan surai
        "head": [(0, (0, 0, 0), None), (8, (-18, 0, 0), None), (14, (20, 0, 26), None), (20, (14, 0, -26), None), (26, (20, 0, 26), None), (32, (12, 0, 0), None), (42, (0, 0, 0), None)],
        "jaw": [(0, (0, 0, 0), None), (8, (0, 0, 0), None), (14, (-34, 0, 0), None), (18, (-6, 0, 0), None), (22, (-34, 0, 0), None), (30, (-30, 0, 0), None), (42, (0, 0, 0), None)],
        "fan": [(0, (0, 0, 0), None), (8, (-14, 0, 0), None), (14, (10, 9, 0), None), (20, (6, -9, 0), None), (26, (10, 9, 0), None), (32, (6, 0, 0), None), (42, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, -0.04, -0.05)), (14, (0, 0, 0), (0, 0.04, 0.05)), (32, (0, 0, 0), (0, 0.04, 0)), (42, (0, 0, 0), (0, 0, 0))],
    }, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 10, 25), ("walk", 6, 70), ("attack", 7, 30), ("die", 26, 40)], target=(0, 0, 0.85), dist=3.6)
