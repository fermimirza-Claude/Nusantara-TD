"""Parakang HD (boss, Sulawesi): manusia yang berubah jadi makhluk bungkuk berkuku, lidah panjang, gigi tajam."""
from ntd_lib import *


def build():
    skin, skin2 = mat("#7a6a58", rough=0.8), mat("#5a4c3e", rough=0.85)
    cloth, hair = mat("#4a3a5a", rough=0.9), mat("#1c1612", rough=0.6)
    eye, red, mouth, fang = mat("#b6ff3a", glow=2.8), mat("#b8283a", rough=0.35), mat("#1e0a0a"), mat("#efe4cc", rough=0.35)

    P = humanoid(skin, girth=1.1, head=1.1, hunch=0.85, arm=1.35, leg=0.9, tris=2300)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    face(P, eye, mouth=mouth, brow=skin2, es=1.2, spread=1.05)
    for i in range(5):
        part("cone", ((-0.3 + 0.15 * i) * hr, fy, fz - 0.45 * hr), (0.08 * hr, 0.08 * hr, 0.26 * hr), "head", fang, rot=(180, 0, 0), seg=5)
    blob(seg("tongue", (0, fy, fz - 0.45 * hr), (0, fy + 0.14 * s, P["hipZ"] + 0.05 * s), 0.025 * s, 0.015 * s), red, tris=260, name="tongue")
    for i in range(6):  # tulang punggung menonjol
        part("cone", (0, P["hy"] - 0.1 * s - 0.01 * s * i, P["shZ"] - 0.03 * s - 0.06 * s * i), (0.04 * s, 0.04 * s, 0.09 * s), "spine", skin2, rot=(-60, 0, 0), seg=6)
    blob([("head", (0, P["hy"] - 0.02 * s, P["headZ"] + 0.04 * s), (0.22 * s, 0.22 * s, 0.17 * s), (0, 0, 0))]
         + seg("head", (0, P["hy"] - 0.08 * s, P["headZ"]), (0, P["hy"] - 0.16 * s, P["shZ"] - 0.1 * s), 0.06 * s, 0.035 * s), hair, tris=600, name="hair")
    part("cyl", (0, 0.0, P["hipZ"] - 0.03 * s), (0.31 * s, 0.26 * s, 0.22 * s), "hips", cloth, taper=0.85, seg=14)
    hx, hy_, hz = P["hand"]
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        for dx in (-0.022, 0.0, 0.022):
            part("cone", (sd * hx + dx * s, hy_ + 0.05 * s, hz - 0.04 * s), (0.016 * s, 0.016 * s, 0.12 * s), "arm" + sfx, fang, rot=(-150, 0, 0), seg=5)
    mesh = join("Parakang")
    R = humanoid_rig(mesh, P, extra=[("tongue", (0, fy, fz - 0.45 * hr), (0, fy + 0.14 * s, P["hipZ"]), "head")])
    humanoid_anims(R, P, attack="melee", gait="sneak", extra={
        "roar": {},
        "walk": {"tongue": sway(20, n=7, frames=24, axis=1)}, "idle": {"tongue": sway(14, n=9, frames=40, axis=1)},
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 70), ("attack", 7, 30), ("die", 24, 40)], target=(0, 0, 0.5), dist=2.6)
