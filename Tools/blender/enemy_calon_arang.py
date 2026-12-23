"""Calon Arang HD (boss): penyihir bertopeng ala Rangda: wajah putih, mata melotot, taring, lidah merah
menjulur panjang, rambut putih lebat sampai tanah, kuku panjang, kain poleng hitam-putih."""
from ntd_lib import *


def build():
    skin, mask, hair = mat("#b88a66", rough=0.7), mat("#fbf7ee", rough=0.45), mat("#bdb6a6", rough=0.85)
    black, white, gold = mat("#1a1816", rough=0.8), mat("#f2efe6", rough=0.8), mat("#e0b33a", rough=0.3, metal=0.7)
    eye, red, mouth, fang = mat("#ff2a1a", glow=2.6), mat("#c8202a", rough=0.35), mat("#2a0a0a"), mat("#f6eedc", rough=0.3)

    P = humanoid(skin, girth=0.95, head=1.35, hunch=0.25, arm=1.15, tris=2200)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    part("sphere", (0, fy - 0.5 * hr, fz), (1.7 * hr, 0.8 * hr, 1.9 * hr), "head", mask, seg=18)        # topeng
    face(P, eye, white=white, mouth=mouth, es=1.35, spread=1.1)
    for sd in (1, -1):
        part("cone", (sd * 0.3 * hr, fy, fz - 0.5 * hr), (0.14 * hr, 0.14 * hr, 0.6 * hr), "head", fang, rot=(180, sd * 10, 0), seg=6)
        part("cone", (sd * 0.5 * hr, fy, fz - 0.45 * hr), (0.12 * hr, 0.12 * hr, 0.5 * hr), "head", fang, rot=(-20, -sd * 25, 0), seg=6)
    blob(seg("tongue", (0, fy, fz - 0.45 * hr), (0, fy + 0.05 * s, P["hipZ"] + 0.12 * s), 0.035 * s, 0.022 * s), red, tris=400, name="tongue")
    # rambut putih lebat menyelimuti punggung
    blob([("head", (0, P["hy"] - 0.08 * s, P["headZ"] + 0.05 * s), (0.36 * s, 0.28 * s, 0.3 * s), (0, 0, 0))]
         + seg("hair", (0, P["hy"] - 0.1 * s, P["headZ"]), (0, -0.08 * s, 0.08 * s), 0.17 * s, 0.12 * s)
         + seg("hair", (0.14 * s, P["hy"] - 0.02 * s, P["headZ"] - 0.05 * s), (0.2 * s, -0.04 * s, 0.25 * s), 0.07 * s, 0.05 * s)
         + seg("hair", (-0.14 * s, P["hy"] - 0.02 * s, P["headZ"] - 0.05 * s), (-0.2 * s, -0.04 * s, 0.25 * s), 0.07 * s, 0.05 * s), hair, tris=1500, name="hair")
    part("cyl", (0, P["hy"] + 0.01 * s, P["headZ"] + 0.1 * s), (0.28 * s, 0.28 * s, 0.05 * s), "head", gold, seg=16)
    # kain poleng (kotak hitam-putih -> pita berselang)
    part("cyl", (0, 0.0, P["hipZ"] - 0.1 * s), (0.34 * s, 0.3 * s, 0.4 * s), "hips", black, taper=0.85, seg=16)
    for k in range(4):
        part("cyl", (0, 0.0, P["hipZ"] - 0.26 * s + k * 0.1 * s), (0.345 * s * (1 - 0.04 * k), 0.305 * s, 0.045 * s), "hips", white, seg=16)
    hx, hy_, hz = P["hand"]
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        for dx in (-0.02, 0.0, 0.02):
            part("cone", (sd * hx + dx * s, hy_ + 0.05 * s, hz - 0.05 * s), (0.014 * s, 0.014 * s, 0.15 * s), "arm" + sfx, gold, rot=(-150, 0, 0), seg=5)
    mesh = join("CalonArang")
    R = humanoid_rig(mesh, P, extra=[("hair", (0, P["hy"] - 0.08 * s, P["headZ"]), (0, -0.08 * s, 0.1 * s), "head"),
                                     ("tongue", (0, fy, fz - 0.45 * hr), (0, fy + 0.05 * s, P["hipZ"] + 0.12 * s), "head")])
    humanoid_anims(R, P, attack="cast", gait="walk", extra={
        "roar": {"tongue": [(0, (0, 0, 0), None), (15, (-35, 0, 0), None), (20, (-20, 0, 14), None), (25, (-35, 0, -14), None), (30, (-20, 0, 14), None), (40, (0, 0, 0), None)]},
        "walk": {"hair": sway(8, n=7, frames=24, base=(-8, 0, 0)), "tongue": sway(12, n=7, frames=24, axis=1)},
        "idle": {"tongue": sway(10, n=9, frames=40, axis=1), "hair": sway(4, n=9, frames=40, axis=1)},
        "attack": {"tongue": [(0, (0, 0, 0), None), (6, (25, 0, 0), None), (10, (-30, 0, 0), None), (18, (0, 0, 0), None)]},
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 70), ("attack", 10, 30), ("die", 24, 40)], target=(0, 0, 0.55), dist=2.7)
