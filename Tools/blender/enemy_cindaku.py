"""Cindaku HD (boss, Kerinci): manusia harimau, kepala & ekor harimau, tubuh berbelang, kain gelap, cakar."""
from ntd_lib import *


def build():
    fur, stripe, white = mat("#d9822b", rough=0.85), mat("#2a1a10", rough=0.85), mat("#f2ead8", rough=0.85)
    cloth, gold = mat("#3a2418", rough=0.9), mat("#d9a441", rough=0.4, metal=0.5)
    eye, nose, claw, mouth = mat("#ffe24a", glow=2.6), mat("#3a2420"), mat("#f2ead8", rough=0.3), mat("#2a0a0a")

    P = humanoid(fur, girth=1.2, head=1.15, hunch=0.35, arm=1.05, tris=2400)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    part("sphere", (0, fy + 0.02 * s, fz - 0.35 * hr), (1.1 * hr, 0.9 * hr, 0.75 * hr), "head", white, seg=14)   # moncong
    part("sphere", (0, fy + 0.07 * s, fz - 0.15 * hr), (0.35 * hr, 0.25 * hr, 0.22 * hr), "head", nose, seg=10)
    face(P, eye, mouth=mouth, es=1.1, spread=1.1, lift=0.25)
    mirror("cone", (0.17 * hr, fy + 0.04 * s, fz - 0.62 * hr), (0.1 * hr, 0.1 * hr, 0.32 * hr), "head", claw, rot=(180, 0, 0), sided=False, seg=6)
    mirror("cone", (0.75 * hr, P["hy"], P["headZ"] + 0.1 * s), (0.5 * hr, 0.2 * hr, 0.6 * hr), "head", fur, rot=(0, 25, 0), sided=False, seg=8)
    mirror("sphere", (0.38 * hr * 2.2, fy - 0.02 * s, fz - 0.1 * hr), (0.5 * hr, 0.3 * hr, 0.5 * hr), "head", white, sided=False, seg=8)  # jambang
    # belang
    for i in range(9):
        a = -PI * 0.6 + PI * 1.2 * i / 8
        z = P["hipZ"] + 0.06 * s + 0.07 * s * (i % 3)
        part("sphere", (math.sin(a) * 0.17 * s, math.cos(a) * -0.11 * s + P["hy"] * 0.5, z), (0.03 * s, 0.03 * s, 0.11 * s), "spine", stripe, rot=(0, 0, math.degrees(a)), seg=6)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        for k in range(3):
            part("cyl", (sd * (P["sx"] + 0.025 * s), P["hy"] + 0.02 * s, P["shZ"] - 0.1 * s - k * 0.08 * s), (0.08 * s, 0.08 * s, 0.018 * s), "arm" + sfx, stripe, seg=10)
        hx, hy_, hz = P["hand"]
        for dx in (-0.02, 0.0, 0.02):
            part("cone", (sd * hx + dx * s, hy_ + 0.05 * s, hz - 0.03 * s), (0.016 * s, 0.016 * s, 0.07 * s), "arm" + sfx, claw, rot=(-150, 0, 0), seg=5)
    part("cyl", (0, 0.0, P["hipZ"] - 0.05 * s), (0.33 * s, 0.27 * s, 0.24 * s), "hips", cloth, taper=0.9, seg=16)
    part("cyl", (0, 0.0, P["hipZ"] + 0.07 * s), (0.32 * s, 0.26 * s, 0.03 * s), "hips", gold, seg=16)
    blob(seg("tail", (0, -0.1 * s, P["hipZ"]), (0, -0.4 * s, P["hipZ"] + 0.1 * s), 0.035 * s, 0.025 * s)
         + seg("tail", (0, -0.4 * s, P["hipZ"] + 0.1 * s), (0, -0.48 * s, P["hipZ"] + 0.3 * s), 0.025 * s, 0.022 * s), fur, tris=300, name="tail")
    mesh = join("Cindaku")
    R = humanoid_rig(mesh, P, extra=[("tail", (0, -0.1 * s, P["hipZ"]), (0, -0.48 * s, P["hipZ"] + 0.3 * s), "hips")])
    humanoid_anims(R, P, attack="melee", gait="sneak", extra={
        "roar": {},
        "walk": {"tail": sway(18, n=7, frames=24, axis=2)}, "idle": {"tail": sway(14, n=9, frames=40, axis=2)},
        "attack": {"arm.L": [(0, (0, 0, 0), None), (9, (140, 0, -25), None), (12, (20, 0, 30), None), (16, (0, 0, 0), None)]},
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 70), ("attack", 7, 30), ("die", 24, 40)], target=(0, 0, 0.55), dist=2.6)
