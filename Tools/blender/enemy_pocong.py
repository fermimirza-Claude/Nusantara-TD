"""Pocong HD: jenazah terbungkus kain kafan, tiga ikatan tali, wajah kelabu, mata merah. Bergerak melompat."""
from ntd_lib import *


def build():
    kafan, kafan2 = mat("#dfd8c5", rough=0.92), mat("#cbc4b1", rough=0.95)
    tali = mat("#7c674b", rough=0.9)
    face, sock = mat("#85917b", rough=0.8), mat("#221c20")
    eye = mat("#ff3a2a", glow=3.0)

    # badan terbungkus (meruncing ke kaki), lipatan kain, tiga ikatan
    shroud = blob([
        ("body", (0, 0, 0.13), (0.3, 0.27, 0.3), (0, 0, 0)),
        ("body", (0, 0, 0.34), (0.38, 0.34, 0.36), (0, 0, 0)),
        ("body", (0, 0, 0.56), (0.37, 0.33, 0.34), (0, 0, 0)),
        ("head", (0, 0, 0.71), (0.26, 0.25, 0.14), (0, 0, 0)),
        ("head", (0, 0, 0.86), (0.35, 0.33, 0.36), (0, 0, 0)),
        ("knot", (0, 0, 1.03), (0.14, 0.13, 0.12), (0, 0, 0)),
    ], kafan, tris=1800, name="kafan")
    # Lipatan kafan memanjang dan diagonal: deformasi permukaan yang sudah ada,
    # bukan menambah kepadatan mesh. Rona kusam pada lembah kain ikut bake.
    shroud.data.materials.append(kafan2)
    for v in shroud.data.vertices:
        x, y, z = v.co
        if 0.04 < z < 0.66:
            ang = math.atan2(y, x)
            envelope = min(1.0, (z - 0.04) * 18, (0.66 - z) * 18)
            r = 1 + envelope * (0.035 * math.sin(7 * ang + z * 7) + 0.022 * math.sin(23 * z + 2 * ang))
            v.co.x *= r
            v.co.y *= r
    for poly in shroud.data.polygons:
        c = poly.center
        if 0.09 < c.z < 0.65 and math.sin(35 * c.z + 2 * math.atan2(c.y, c.x)) < -0.84:
            poly.material_index = 1
    part("cyl", (0, 0, 0.16), (0.335, 0.305, 0.035), "body", tali)
    part("cyl", (0, 0, 0.5), (0.39, 0.35, 0.035), "body", tali)
    part("cyl", (0, 0, 0.69), (0.25, 0.24, 0.04), "body", tali)
    # Simpul tali dan dua sisa ujung kain pada bagian depan.
    for z, r in ((0.16, 0.145), (0.5, 0.172), (0.69, 0.12)):
        part("sphere", (0.028, r, z), (0.082, 0.055, 0.055), "body", tali, seg=10)
        part("capsule", (0.075, r + 0.006, z - 0.025), (0.07, 0.035, 0.1), "body", tali, rot=(10, -25, 0), seg=6)
    # kepala, wajah yang terbuka di lubang kafan
    part("sphere", (0, 0.138, 0.84), (0.255, 0.08, 0.28), "head", sock, seg=16)
    part("sphere", (0, 0.165, 0.84), (0.185, 0.075, 0.215), "head", face, seg=16)
    mirror("sphere", (0.048, 0.201, 0.865), (0.075, 0.035, 0.065), "head", sock, sided=False, seg=10)
    mirror("sphere", (0.048, 0.216, 0.865), (0.035, 0.03, 0.035), "head", eye, sided=False, seg=8)
    part("sphere", (0, 0.205, 0.78), (0.075, 0.025, 0.035), "head", sock, seg=10)
    part("sphere", (0, 0.216, 0.82), (0.03, 0.025, 0.03), "head", face, seg=8)
    # simpul di ubun-ubun dengan dua ujung kain
    part("cyl", (0, 0, 1.02), (0.07, 0.07, 0.04), "knot", tali, seg=10)
    part("sphere", (0, 0, 1.065), (0.11, 0.1, 0.08), "knot", kafan, seg=12)
    mirror("cone", (0.045, 0, 1.12), (0.07, 0.03, 0.15), "knot", kafan, rot=(0, 28, 0), sided=False, seg=8)
    mesh = join("Pocong")

    R = rig([
        ("root", (0, 0, 0), (0, 0, 0.1), None),
        ("body", (0, 0, 0.05), (0, 0, 0.7), "root"),
        ("head", (0, 0, 0.7), (0, 0, 1.0), "body"),
        ("knot", (0, 0, 1.0), (0, 0, 1.15), "head"),
    ], mesh)
    # lompat: jongkok -> melayang -> mendarat
    anim(R, "walk", 18, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (3, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, 0, 0.26)), (13, (0, 0, 0), (0, 0, 0)), (18, (0, 0, 0), (0, 0, 0))],
        "body": [(0, (0, 0, 0), None), (3, (-6, 0, 3), None), (8, (5, 0, -2), None), (13, (-4, 0, -3), None), (18, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (4, (6, 0, 0), None), (9, (-6, 0, 4), None), (14, (8, 0, 0), None), (18, (0, 0, 0), None)],
        "knot": sway(18, n=7, frames=18, axis=0, phase=1.0),
    })
    anim(R, "attack", 14, {
        "body": [(0, (0, 0, 0), None), (5, (16, 0, 0), None), (8, (-30, 0, 0), None), (14, (0, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (5, (10, 0, 0), None), (8, (-22, 0, 0), None), (14, (0, 0, 0), None)],
        "root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, 0.1, 0.05)), (14, (0, 0, 0), (0, 0, 0))],
        "knot": [(0, (0, 0, 0), None), (5, (-25, 0, 0), None), (9, (35, 0, 0), None), (14, (0, 0, 0), None)],
    }, loop=False)
    # tumbang kaku ke belakang
    anim(R, "die", 24, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (-8, 0, 0), (0, 0, 0.05)), (15, (86, 0, 6), (0, -0.02, 0.06)), (19, (93, 0, 6), (0, -0.03, 0.04)), (24, (90, 0, 6), (0, -0.03, 0.05))],
        "head": [(0, (0, 0, 0), None), (15, (0, 0, 0), None), (19, (14, 0, 18), None), (24, (10, 0, 22), None)],
        "knot": [(0, (0, 0, 0), None), (24, (40, 0, 0), None)],
    }, loop=False)
    anim(R, "idle", 40, {
        "body": sway(3, n=9, frames=40, axis=2),
        "head": sway(6, n=9, frames=40, axis=2, phase=1.2),
        "knot": sway(10, n=9, frames=40, axis=1),
    })
    return dict(mesh=mesh, rig=R, shots=[("idle", 0, 20), ("walk", 8, 60), ("attack", 8, 30), ("die", 24, 40)], target=(0, 0, 0.55), dist=2.3)
