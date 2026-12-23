"""Nyi Blorong HD (boss): ratu siluman ular, tubuh atas perempuan berkebaya emas & bermahkota,
tubuh bawah ekor ular hijau-emas yang meliuk."""
from ntd_lib import *
from ntd_lib import _head_mesh


def build():
    skin, scale, scale2 = mat("#d9a982", rough=0.6), mat("#3f7a3a", rough=0.45), mat("#c9a23a", rough=0.35, metal=0.5)
    gold, kebaya, hair = mat("#e8b83a", rough=0.3, metal=0.7), mat("#2f6a4a", rough=0.6), mat("#141012", rough=0.5)
    eye, lip, gem = mat("#ffd21a", glow=2.6), mat("#a8303a", rough=0.4), mat("#3affb0", glow=2.2)

    pts = [(0, 0.02, 0.48), (0, 0.0, 0.14), (0, -0.26, 0.08), (0, -0.52, 0.09), (0, -0.74, 0.12)]
    rad = [0.12, 0.11, 0.09, 0.065, 0.03]
    for i in range(4):
        blob(seg("tail%d" % i, pts[i], pts[i + 1], rad[i], rad[i + 1]), scale, tris=420, name="tail")
        mid = [(a + b) / 2 for a, b in zip(pts[i], pts[i + 1])]
        part("cyl", tuple(mid), (rad[i] * 2.1, rad[i] * 2.1, 0.02), "tail%d" % i, scale2, rot=(90 if i else 0, 0, 0), seg=14)
    blob([
        ("spine", (0, 0.0, 0.58), (0.22, 0.17, 0.2), (0, 0, 0)),
        ("spine", (0, 0.0, 0.73), (0.27, 0.17, 0.16), (0, 0, 0)),
        ("head", (0, 0.01, 0.82), (0.07, 0.07, 0.08), (0, 0, 0)),
    ], skin, tris=1300, name="body")
    skin["kind"] = "face"
    ho = _head_mesh((0, 0.02, 0.925), 0.082, 0.092, 0.108, skin, hero=2)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        blob(seg("arm" + sfx, (sd * 0.13, 0, 0.75), (sd * 0.19, 0.06, 0.5), 0.035, 0.028)
             + [("arm" + sfx, (sd * 0.195, 0.065, 0.48), (0.055, 0.06, 0.065), (0, 0, 0))], skin, tris=300, name="arm")
        fingers("arm" + sfx, (sd * 0.195, 0.065, 0.455), sd, 0.95, skin, mat("#c9a23a", rough=0.4))
        part("cyl", (sd * 0.17, 0.03, 0.62), (0.07, 0.07, 0.03), "arm" + sfx, gold, seg=10)
    part("cyl", (0, 0.0, 0.64), (0.25, 0.2, 0.26), "spine", kebaya, taper=1.15, seg=16)
    part("cyl", (0, 0.0, 0.52), (0.24, 0.19, 0.04), "spine", gold, seg=16)
    part("sphere", (0, 0.09, 0.74), (0.1, 0.04, 0.08), "spine", gold, seg=10)
    lip["kind"] = "face"
    face_hero(dict(s=1.0, headR=0.086, headobj=ho, face=(0, 0.112, 0.925)), eye, mat("#f4efe0", rough=0.4), hair, lip, skin, fem=True, stern=0.9)
    # rambut panjang & mahkota
    blob([("head", (0, -0.01, 0.96), (0.2, 0.2, 0.17), (0, 0, 0))] + seg("hair", (0, -0.05, 0.92), (0, -0.1, 0.5), 0.09, 0.06), hair, tris=700, name="hair")
    part("cyl", (0, 0.01, 1.02), (0.19, 0.19, 0.05), "head", gold, seg=16)
    for i in range(7):
        a = PI * 0.1 + PI * 0.8 * i / 6
        part("cone", (math.cos(a) * 0.08, 0.01 + math.sin(a) * 0.09, 1.08), (0.04, 0.02, 0.12), "head", gold, seg=6)
    part("sphere", (0, 0.11, 1.05), (0.035, 0.02, 0.035), "head", gem, seg=8)
    mesh = join("NyiBlorong")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("tail0", pts[0], pts[1], "root"), ("tail1", pts[1], pts[2], "tail0"),
        ("tail2", pts[2], pts[3], "tail1"), ("tail3", pts[3], pts[4], "tail2"),
        ("spine", (0, 0.02, 0.48), (0, 0.0, 0.8), "root"),
        ("head", (0, 0.0, 0.8), (0, 0.02, 1.08), "spine"),
        ("hair", (0, -0.05, 0.92), (0, -0.1, 0.5), "head"),
        ("arm.R", (0.13, 0, 0.75), (0.195, 0.065, 0.48), "spine"),
    ], mesh)
    slither = lambda a, ph: sway(a, n=9, frames=30, axis=2, phase=ph)
    anim(R, "walk", 30, {
        "tail0": slither(8, 0), "tail1": slither(18, 0.9), "tail2": slither(26, 1.8), "tail3": slither(34, 2.7),
        "spine": slither(7, PI), "head": slither(5, 0.5), "hair": sway(8, n=9, frames=30, base=(-8, 0, 0)),
        "arm.R": sway(10, n=9, frames=30, base=(10, 0, 15)), "arm.L": sway(10, n=9, frames=30, phase=PI, base=(10, 0, -15)),
    })
    anim(R, "attack", 18, {
        "arm.R": [(0, (0, 0, 0), None), (6, (70, 0, 35), None), (10, (100, 0, -5), None), (18, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (6, (70, 0, -35), None), (10, (100, 0, 5), None), (18, (0, 0, 0), None)],
        "spine": [(0, (0, 0, 0), None), (6, (14, 0, 0), None), (10, (-16, 0, 0), None), (18, (0, 0, 0), None)],
        "tail3": [(0, (0, 0, 0), None), (6, (40, 0, 30), None), (10, (-20, 0, -30), None), (18, (0, 0, 0), None)],
    }, loop=False)
    anim(R, "die", 26, {
        "spine": [(0, (0, 0, 0), None), (10, (20, 0, 20), None), (24, (75, 0, 30), None), (26, (78, 0, 30), None)],
        "arm.R": [(0, (0, 0, 0), None), (26, (-40, 0, 70), None)], "arm.L": [(0, (0, 0, 0), None), (26, (-40, 0, -70), None)],
        "tail2": [(0, (0, 0, 0), None), (26, (0, 0, 40), None)], "tail3": [(0, (0, 0, 0), None), (26, (0, 0, 60), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "tail2": sway(10, n=9, frames=40, axis=2), "tail3": sway(18, n=9, frames=40, axis=2, phase=1),
        "spine": sway(4, n=9, frames=40, axis=2, phase=PI), "head": [(0, (0, 0, 0), None), (14, (0, 0, 20), None), (28, (0, 0, -15), None), (40, (0, 0, 0), None)],
    })
    anim(R, "roar", 42, {   # ular bangkit: tubuh ditarik ke belakang lalu menjulang & bergoyang
        "root": [(0, (0, 0, 0), (0, 0, 0)), (10, (0, 0, 0), (0, -0.06, -0.05)), (17, (0, 0, 0), (0, 0.02, 0.13)), (32, (0, 0, 0), (0, 0.02, 0.11)), (42, (0, 0, 0), (0, 0, 0))],
        "spine": [(0, (0, 0, 0), None), (10, (-20, 0, 0), None), (17, (18, 0, 0), None), (22, (14, 0, 12), None), (27, (16, 0, -12), None), (32, (14, 0, 6), None), (42, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (10, (-16, 0, 0), None), (17, (18, 0, 0), None), (32, (14, 0, 0), None), (42, (0, 0, 0), None)],
        "arm.R": [(0, (0, 0, 0), None), (10, (30, 0, -20), None), (17, (128, 38, 0), None), (32, (134, 44, 0), None), (42, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (10, (30, 0, 20), None), (17, (128, -38, 0), None), (32, (134, -44, 0), None), (42, (0, 0, 0), None)],
        "tail2": sway(22, n=9, frames=42, axis=2), "tail3": sway(34, n=9, frames=42, axis=2, phase=1),
    }, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 14, 25), ("walk", 8, 70), ("attack", 10, 30), ("die", 26, 40)], target=(0, -0.15, 0.5), dist=2.6)
