"""Buto Ijo HD (boss): raksasa hijau gendut bermahkota emas, taring mencuat, mata melotot, rambut gimbal, kain batik."""
from ntd_lib import *


def build():
    skin, hair = mat("#5d8a3a", rough=0.7), mat("#151210", rough=0.6)
    batik, batik2 = mat("#7a3a1e", rough=0.85), mat("#d9a441", rough=0.8)
    gold, red = mat("#e8b83a", rough=0.3, metal=0.7), mat("#b0231c", rough=0.6)
    white, eye, mouth, tusk = mat("#f4efe2", rough=0.4), mat("#ff3a1a", glow=2.5), mat("#2a0e0a"), mat("#f2e8d0", rough=0.35)

    P = humanoid(skin, girth=1.5, belly=0.55, head=1.3, hunch=0.3, arm=1.1, tris=2600, muscle=1.2, claws=mat("#d8c9a0", rough=0.4))
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    face(P, eye, white=white, mouth=mouth, brow=hair, es=1.2, spread=1.1)
    part("sphere", (0, fy, fz - 0.05 * hr), (0.35 * hr, 0.3 * hr, 0.3 * hr), "head", skin, seg=10)   # hidung besar
    mirror("cone", (0.38 * hr, fy - 0.1 * hr, fz - 0.45 * hr), (0.16 * hr, 0.16 * hr, 0.7 * hr), "head", tusk, rot=(-10, 18, 0), sided=False, seg=8)
    # rambut gimbal di belakang & mahkota
    blob([("head", (0, P["hy"] - 0.05 * s, P["headZ"] + 0.02 * s), (0.25 * s, 0.22 * s, 0.24 * s), (0, 0, 0))]
         + seg("head", (0, P["hy"] - 0.08 * s, P["headZ"]), (0, P["hy"] - 0.12 * s, P["shZ"] - 0.12 * s), 0.08 * s, 0.05 * s), hair, tris=700, name="hair")
    part("cyl", (0, P["hy"] + 0.02 * s, P["headZ"] + 0.09 * s), (0.24 * s, 0.25 * s, 0.06 * s), "head", gold, seg=18)
    for i in range(5):
        a = PI * 0.15 + PI * 0.7 * i / 4
        part("cone", (math.cos(a) * 0.1 * s, P["hy"] + 0.02 * s + math.sin(a) * 0.11 * s, P["headZ"] + 0.15 * s), (0.06 * s, 0.03 * s, 0.13 * s), "head", gold, seg=6)
    part("sphere", (0, P["hy"] + 0.14 * s, P["headZ"] + 0.11 * s), (0.04 * s, 0.03 * s, 0.04 * s), "head", red, seg=8)
    # kain batik, sabuk, gelang
    part("cyl", (0, 0.01 * s, P["hipZ"] - 0.04 * s), (0.54 * s, 0.46 * s, 0.24 * s), "hips", batik, taper=0.9, seg=18)
    for k in range(3):
        part("cyl", (0, 0.01 * s, P["hipZ"] - 0.12 * s + k * 0.08 * s), ((0.545 - 0.018 * k) * s, (0.465 - 0.016 * k) * s, 0.018 * s), "hips", batik2, seg=18)
    part("cyl", (0, 0.01 * s, P["hipZ"] + 0.09 * s), (0.5 * s, 0.43 * s, 0.045 * s), "hips", gold, seg=18)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        part("cyl", (sd * (P["sx"] + 0.02 * s), P["hy"], P["shZ"] - 0.12 * s), (0.11 * s, 0.11 * s, 0.035 * s), "arm" + sfx, gold, seg=12)
    mesh = join("ButoIjo")
    R = humanoid_rig(mesh, P)
    humanoid_anims(R, P, attack="smash", gait="heavy", extra={"roar": {}})
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 8, 70), ("attack", 8, 30), ("die", 24, 40)], target=(0, 0, 0.6), dist=2.9)
