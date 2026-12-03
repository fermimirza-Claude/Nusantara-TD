"""Genderuwo HD: raksasa berbulu lebat coklat kehitaman, bungkuk, lengan panjang, mata merah, taring."""
from ntd_lib import *


def build():
    fur, fur2, fur3 = mat("#4a3628", rough=0.95), mat("#33241a", rough=0.95), mat("#5e4532", rough=0.95)
    skin, mouth = mat("#2a1e18", rough=0.7), mat("#1a0c0a")
    eye, fang = mat("#ff2a1a", glow=3.5), mat("#efe6cf", rough=0.35)

    part("sphere", (0, 0.02, 0.76), (0.62, 0.48, 0.56), "spine", fur, seg=22)
    part("sphere", (0, -0.03, 0.92), (0.72, 0.44, 0.3), "spine", fur2, seg=20)   # punuk & bahu
    part("sphere", (0, 0.07, 0.56), (0.46, 0.36, 0.36), "hips", fur3, seg=18)
    # jumbai bulu di bahu & punggung
    for i in range(9):
        a = -PI * 0.15 + PI * 1.3 * i / 8
        part("cone", (math.cos(a) * 0.3, -0.06 - 0.12 * math.sin(a) * 0.5, 0.98 - 0.04 * (i % 3)), (0.1, 0.07, 0.2), "spine", fur2,
             rot=(-30 - 10 * (i % 2), 0, math.degrees(a) - 90), seg=6)
    # kepala menjorok ke depan
    part("sphere", (0, 0.13, 0.99), (0.31, 0.3, 0.29), "head", fur, seg=18)
    part("sphere", (0, 0.24, 0.96), (0.21, 0.11, 0.19), "head", skin, seg=14)
    part("sphere", (0, 0.255, 1.025), (0.25, 0.08, 0.06), "head", fur2, seg=12)
    mirror("sphere", (0.05, 0.285, 0.988), (0.045, 0.03, 0.035), "head", eye, sided=False, seg=8)
    part("sphere", (0, 0.29, 0.915), (0.11, 0.04, 0.045), "head", mouth, seg=10)
    mirror("cone", (0.035, 0.295, 0.9), (0.022, 0.022, 0.06), "head", fang, rot=(180, 0, 0), sided=False, seg=6)
    mirror("cone", (0.055, 0.29, 0.935), (0.018, 0.018, 0.05), "head", fang, sided=False, seg=6)
    # lengan panjang menjuntai, kepalan besar
    mirror("capsule", (0.31, 0.03, 0.76), (0.17, 0.17, 0.32), "arm", fur, rot=(0, -14, 0), seg=12)
    mirror("capsule", (0.35, 0.06, 0.5), (0.15, 0.15, 0.3), "arm", fur3, rot=(10, -6, 0), seg=12)
    mirror("sphere", (0.36, 0.08, 0.34), (0.16, 0.16, 0.14), "arm", skin, seg=12)
    mirror("capsule", (0.13, 0.0, 0.25), (0.19, 0.19, 0.36), "leg", fur, seg=12)
    mirror("sphere", (0.13, 0.06, 0.045), (0.15, 0.24, 0.09), "leg", skin, seg=12)
    mesh = join("Genderuwo")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("hips", (0, 0, 0.45), (0, 0, 0.6), "root"),
        ("spine", (0, 0, 0.6), (0, 0.04, 0.92), "hips"),
        ("head", (0, 0.06, 0.92), (0, 0.12, 1.14), "spine"),
        ("arm.R", (0.27, 0, 0.9), (0.36, 0.08, 0.32), "spine"),
        ("leg.R", (0.13, 0, 0.46), (0.13, 0, 0.03), "hips"),
    ], mesh)
    anim(R, "walk", 26, {
        "leg.R": sway(22, frames=26), "leg.L": sway(22, frames=26, phase=PI),
        "arm.R": sway(20, frames=26, phase=PI), "arm.L": sway(20, frames=26),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, 0.035)), (13, (0, 0, 0), (0, 0, 0)), (19, (0, 0, 0), (0, 0, 0.035)), (26, (0, 0, 0), (0, 0, 0))],
        "hips": sway(5, frames=26, axis=2), "spine": sway(6, frames=26, axis=2, phase=PI, base=(-8, 0, 0)),
        "head": sway(4, n=9, frames=26, base=(6, 0, 0)),
    })
    # kedua tangan diangkat lalu dihantamkan
    anim(R, "attack", 18, {
        "arm.R": [(0, (0, 0, 0), None), (7, (150, 0, -20), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (7, (150, 0, 20), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "spine": [(0, (-8, 0, 0), None), (7, (12, 0, 0), None), (10, (-28, 0, 0), None), (18, (-8, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (7, (-15, 0, 0), None), (10, (10, 0, 0), None), (18, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, 0, -0.04)), (18, (0, 0, 0), (0, 0, 0))],
    }, loop=False)
    anim(R, "die", 28, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (8, 0, 0), (0, 0, 0)), (18, (-84, 0, -6), (0, 0.04, 0.05)), (22, (-92, 0, -6), (0, 0.05, 0.02)), (28, (-88, 0, -6), (0, 0.05, 0.04))],
        "arm.R": [(0, (0, 0, 0), None), (14, (90, 0, -40), None), (28, (150, 0, -30), None)],
        "arm.L": [(0, (0, 0, 0), None), (14, (60, 0, 30), None), (28, (140, 0, 35), None)],
        "head": [(0, (0, 0, 0), None), (28, (10, 0, -30), None)],
    }, loop=False)
    # memukul-mukul dada
    anim(R, "idle", 40, {
        "arm.R": [(0, (0, 0, 0), None), (6, (70, 0, -60), None), (9, (55, 0, -55), None), (12, (70, 0, -60), None), (18, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (8, (70, 0, 60), None), (11, (55, 0, 55), None), (14, (70, 0, 60), None), (20, (0, 0, 0), None), (40, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (10, (-20, 0, 0), None), (22, (0, 0, 0), None), (32, (0, 0, 18), None), (40, (0, 0, 0), None)],
        "spine": sway(3, n=9, frames=40, base=(-6, 0, 0)),
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 9, 25), ("walk", 6, 70), ("attack", 7, 30), ("die", 28, 40)], target=(0, 0, 0.65), dist=2.9)
