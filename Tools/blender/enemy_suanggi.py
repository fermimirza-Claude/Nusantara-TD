"""Suanggi HD (boss, Maluku/Papua): dukun hitam bersayap bulu, topeng berparuh, hiasan kepala bulu, mata kuning."""
from ntd_lib import *


def build():
    skin, feather, feather2 = mat("#3a2e2a", rough=0.8), mat("#14121a", rough=0.7), mat("#2c2a44", rough=0.7)
    beak, bone, eye = mat("#d9a441", rough=0.4, metal=0.3), mat("#eae0c8", rough=0.5), mat("#ffd21a", glow=3.0)
    red, glow = mat("#c0281c", rough=0.6), mat("#9a4aff", glow=2.0)

    P = humanoid(skin, girth=0.9, head=1.05, hunch=0.3, arm=1.1, tris=2000)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    part("sphere", (0, fy - 0.2 * hr, fz + 0.1 * hr), (1.6 * hr, 0.7 * hr, 1.5 * hr), "head", bone, seg=14)   # topeng tulang
    face(P, eye, es=1.1)
    part("cone", (0, fy + 0.08 * s, fz - 0.2 * hr), (0.45 * hr, 0.4 * hr, 0.24 * s), "head", beak, rot=(-100, 0, 0), seg=8)
    for i in range(9):  # mahkota bulu
        a = PI * 0.1 + PI * 0.8 * i / 8
        part("cone", (math.cos(a) * 0.12 * s, P["hy"] - 0.02 * s, P["headZ"] + 0.12 * s + math.sin(a) * 0.05 * s), (0.04 * s, 0.015 * s, 0.24 * s),
             "head", red if i % 2 else feather2, rot=(0, -math.degrees(math.cos(a)) * 0.8, 0), seg=5)
    # jubah bulu & sayap di lengan
    part("cyl", (0, 0.0, P["hipZ"] * 0.55), (0.36 * s, 0.3 * s, P["hipZ"] * 1.1), "hips", feather, taper=0.6, seg=16)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        for k in range(6):
            t = k / 5
            part("cone", (sd * (P["sx"] + 0.04 * s + 0.12 * s * t), P["hy"] - 0.04 * s, P["shZ"] - 0.04 * s - 0.25 * s * t),
                 (0.07 * s, 0.02 * s, 0.32 * s - 0.06 * s * t), "arm" + sfx, feather if k % 2 else feather2, rot=(0, sd * (150 - 10 * k), 0), seg=5)
    part("sphere", (0, P["hy"] + 0.1 * s, P["shZ"] - 0.12 * s), (0.06 * s, 0.04 * s, 0.06 * s), "spine", glow, seg=8)   # jimat
    mesh = join("Suanggi")
    R = humanoid_rig(mesh, P)
    humanoid_anims(R, P, attack="cast", gait="float", extra={
        "roar": {},
        "walk": {"arm.R": sway(18, n=7, frames=24, axis=1, base=(0, 25, 0)), "arm.L": sway(18, n=7, frames=24, axis=1, base=(0, -25, 0))},
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 60), ("attack", 10, 30), ("die", 24, 40)], target=(0, 0, 0.55), dist=2.6)
