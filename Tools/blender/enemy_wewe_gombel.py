"""Wewe Gombel HD: perempuan tua jangkung yang bungkuk, rambut putih panjang kusut, lengan sangat panjang,
kain lusuh, mata cekung bersinar. Pemangsa anak dalam cerita rakyat Jawa (dibuat seram, tidak vulgar)."""
from ntd_lib import *


def build():
    skin, skin2 = mat("#6c7a5a", rough=0.8), mat("#4e5a40", rough=0.85)
    hair, cloth, cloth2 = mat("#d8d2c2", rough=0.8), mat("#5a4632", rough=0.95), mat("#3e3024", rough=0.95)
    sock, eye, nail, mouth = mat("#141210"), mat("#c8ff6a", glow=3.0), mat("#2a2620", rough=0.3), mat("#1e1410")

    blob([
        ("hips", (0, 0.0, 0.7), (0.3, 0.24, 0.24), (0, 0, 0)),
        ("spine", (0, 0.06, 0.92), (0.32, 0.24, 0.32), (-25, 0, 0)),
        ("spine", (0, 0.12, 1.08), (0.36, 0.24, 0.18), (-25, 0, 0)),     # bahu bungkuk
        ("head", (0, 0.22, 1.2), (0.22, 0.24, 0.26), (0, 0, 0)),
        ("head", (0, 0.29, 1.15), (0.14, 0.12, 0.1), (0, 0, 0)),          # dagu & mulut menjorok
    ], skin, tris=1800, name="body")
    for sfx, sd in ((".R", 1), (".L", -1)):
        blob(seg("arm" + sfx, (sd * 0.17, 0.12, 1.08), (sd * 0.24, 0.26, 0.55), 0.045, 0.035)
             + [("arm" + sfx, (sd * 0.245, 0.28, 0.5), (0.08, 0.1, 0.06), (0, 0, 0))], skin, tris=350, name="arm")
        blob(seg("leg" + sfx, (sd * 0.09, 0, 0.66), (sd * 0.09, 0.02, 0.06), 0.055, 0.04)
             + [("leg" + sfx, (sd * 0.09, 0.05, 0.03), (0.08, 0.16, 0.05), (0, 0, 0))], skin2, tris=300, name="leg")
        for dx in (-0.02, 0.0, 0.02):
            part("cone", (sd * 0.245 + dx, 0.33, 0.45), (0.012, 0.012, 0.12), "arm" + sfx, nail, rot=(-150, 0, 0), seg=5)
    # kain lusuh dengan ujung koyak
    part("cyl", (0, 0.0, 0.5), (0.36, 0.3, 0.46), "hips", cloth, taper=0.75, seg=16)
    for i in range(9):
        a = 2 * PI * i / 9
        part("cone", (math.cos(a) * 0.16, math.sin(a) * 0.13, 0.24), (0.1, 0.05, 0.16 + 0.05 * (i % 2)), "hips", cloth2, rot=(180, 0, math.degrees(a)), seg=5)
    part("cyl", (0, 0.07, 0.98), (0.36, 0.28, 0.16), "spine", cloth2, rot=(-25, 0, 0), seg=14)   # selendang
    # wajah
    mirror("sphere", (0.05, 0.32, 1.23), (0.06, 0.04, 0.05), "head", sock, sided=False, seg=10)
    mirror("sphere", (0.05, 0.335, 1.23), (0.025, 0.015, 0.025), "head", eye, sided=False, seg=6)
    part("sphere", (0, 0.335, 1.14), (0.08, 0.03, 0.03), "head", mouth, seg=10)
    # rambut putih kusut menjuntai sampai pinggang
    blob([("head", (0, 0.18, 1.26), (0.27, 0.27, 0.22), (0, 0, 0))]
         + seg("hair", (0, 0.08, 1.2), (0, -0.04, 0.6), 0.13, 0.08)
         + seg("head", (0.1, 0.28, 1.22), (0.12, 0.34, 0.9), 0.035, 0.025)
         + seg("head", (-0.1, 0.28, 1.22), (-0.12, 0.34, 0.9), 0.035, 0.025), hair, tris=1300, name="hair")
    mesh = join("WeweGombel")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.62), (0, 0, 0.8), "root"),
        ("spine", (0, 0, 0.8), (0, 0.14, 1.1), "hips"),
        ("head", (0, 0.14, 1.1), (0, 0.24, 1.36), "spine"),
        ("hair", (0, 0.08, 1.22), (0, -0.05, 0.55), "head"),
        ("arm.R", (0.16, 0.12, 1.08), (0.25, 0.3, 0.48), "spine"),
        ("leg.R", (0.09, 0, 0.64), (0.09, 0, 0.03), "hips"),
    ], mesh)
    anim(R, "walk", 30, {
        "leg.R": sway(20, frames=30), "leg.L": sway(20, frames=30, phase=PI),
        "arm.R": sway(14, frames=30, phase=PI, base=(10, 0, 0)), "arm.L": sway(14, frames=30, base=(10, 0, 0)),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (7, (0, 0, 0), (0, 0, 0.025)), (15, (0, 0, 0), (0, 0, 0)), (22, (0, 0, 0), (0, 0, 0.025)), (30, (0, 0, 0), (0, 0, 0))],
        "hips": sway(5, frames=30, axis=2), "spine": sway(5, frames=30, axis=2, phase=PI),
        "head": sway(7, n=7, frames=30, axis=2, phase=0.6), "hair": sway(10, n=7, frames=30, phase=1.0, base=(-6, 0, 0)),
    })
    anim(R, "attack", 18, {
        "arm.R": [(0, (10, 0, 0), None), (7, (95, 0, -30), None), (11, (40, 0, 25), None), (18, (10, 0, 0), None)],
        "arm.L": [(0, (10, 0, 0), None), (7, (95, 0, 30), None), (11, (40, 0, -25), None), (18, (10, 0, 0), None)],
        "spine": [(0, (0, 0, 0), None), (7, (12, 0, 0), None), (11, (-18, 0, 0), None), (18, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (11, (0, 0, 0), (0, 0.12, 0)), (18, (0, 0, 0), (0, 0, 0))],
        "hair": [(0, (0, 0, 0), None), (7, (-20, 0, 0), None), (11, (15, 0, 0), None), (18, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 26, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 10, 0), (0, 0, -0.05)), (20, (0, 86, 0), (0, 0, 0.04)), (26, (0, 90, 0), (0, 0, 0.03))],
        "spine": [(0, (0, 0, 0), None), (26, (20, 0, 0), None)],
        "arm.R": [(0, (0, 0, 0), None), (26, (60, 0, -60), None)], "arm.L": [(0, (0, 0, 0), None), (26, (30, 0, 50), None)],
        "leg.R": [(0, (0, 0, 0), None), (26, (25, 0, 0), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "head": [(0, (0, 0, 0), None), (12, (0, 0, 25), None), (16, (0, 0, 25), None), (30, (0, 0, -20), None), (40, (0, 0, 0), None)],
        "spine": sway(3, n=9, frames=40), "hair": sway(6, n=9, frames=40, axis=1),
        "arm.R": sway(6, n=9, frames=40, base=(12, 0, 0)), "arm.L": sway(6, n=9, frames=40, phase=PI, base=(12, 0, 0)),
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 12, 25), ("walk", 7, 70), ("attack", 7, 30), ("die", 26, 40)], target=(0, 0.1, 0.72), dist=3.0)
