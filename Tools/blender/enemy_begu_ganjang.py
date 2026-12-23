"""Begu Ganjang HD (boss, Batak): hantu sangat jangkung & kurus, kain hitam compang-camping, lengan
menjuntai, rambut panjang, mata putih bersinar. Makin lama makin tinggi (di game: ukuran besar)."""
from ntd_lib import *


def build():
    skin, cloth, cloth2 = mat("#3a3a44", rough=0.8), mat("#16151a", rough=0.95), mat("#26242c", rough=0.95)
    hair, eye, ulos = mat("#0e0d10", rough=0.6), mat("#e8f4ff", glow=3.5), mat("#8a1e1e", rough=0.8)

    P = humanoid(skin, h=1.0, girth=0.62, head=0.85, hunch=0.35, arm=1.6, leg=1.35, tris=1800)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    face(P, eye, es=1.3, spread=1.0)
    # jubah panjang berlapis dengan ujung koyak
    part("cyl", (0, P["hy"] * 0.3, P["hipZ"] * 0.55), (0.3 * s, 0.24 * s, P["hipZ"] * 1.1), "hips", cloth, taper=0.55, seg=16)
    part("cyl", (0, P["hy"] * 0.7, P["hipZ"] + 0.16 * s), (0.26 * s, 0.2 * s, 0.34 * s), "spine", cloth2, taper=0.8, seg=14)
    for i in range(11):
        a = 2 * PI * i / 11
        part("cone", (math.cos(a) * 0.14 * s, math.sin(a) * 0.11 * s, 0.02 * s), (0.07 * s, 0.04 * s, 0.2 * s + 0.06 * s * (i % 3)), "hips", cloth, rot=(180, 0, math.degrees(a)), seg=5)
    part("cyl", (0, P["hy"], P["shZ"] - 0.05 * s), (0.2 * s, 0.16 * s, 0.05 * s), "spine", ulos, seg=14)   # selendang ulos
    blob([("head", (0, P["hy"] - 0.01 * s, P["headZ"] + 0.03 * s), (0.2 * s, 0.2 * s, 0.17 * s), (0, 0, 0))]
         + seg("hair", (0, P["hy"] - 0.05 * s, P["headZ"]), (0, P["hy"] - 0.1 * s, P["hipZ"] + 0.05 * s), 0.08 * s, 0.05 * s)
         + seg("head", (0.06 * s, P["hy"] + 0.05 * s, P["headZ"]), (0.07 * s, P["hy"] + 0.07 * s, P["shZ"] - 0.1 * s), 0.025 * s, 0.018 * s)
         + seg("head", (-0.06 * s, P["hy"] + 0.05 * s, P["headZ"]), (-0.07 * s, P["hy"] + 0.07 * s, P["shZ"] - 0.1 * s), 0.025 * s, 0.018 * s), hair, tris=900, name="hair")
    mesh = join("BeguGanjang")
    R = humanoid_rig(mesh, P, extra=[("hair", (0, P["hy"] - 0.05 * s, P["headZ"]), (0, P["hy"] - 0.1 * s, P["hipZ"]), "head")])
    humanoid_anims(R, P, attack="smash", gait="float", extra={
        "roar": {},
        "walk": {"hair": sway(8, n=7, frames=24, base=(-10, 0, 0)), "arm.R": sway(10, frames=24, base=(8, 0, 0)), "arm.L": sway(10, frames=24, phase=PI, base=(8, 0, 0))},
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 6, 70), ("attack", 8, 30), ("die", 24, 40)], target=(0, 0, 0.75), dist=3.4)
