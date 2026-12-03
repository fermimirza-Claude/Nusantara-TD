"""Efek & proyektil HD: fx_<nama>. Mesh statis (kebanyakan bercahaya); gerak/skala/pudar diatur kode game.
Proyektil menghadap +Y (arah terbang), efek area berpusat di (0,0,0) di atas tanah."""
from ntd_lib import *


def arrow(shaft, tip, fletch, L=0.6, r=0.012):
    part("cyl", (0, 0, 0), (r * 2, r * 2, L), "x", shaft, rot=(-90, 0, 0), seg=6)
    part("cone", (0, L / 2 + 0.04, 0), (0.035, 0.02, 0.09), "x", tip, rot=(-90, 0, 0), seg=6)
    for a in (0, 120, 240):
        part("box", (0, -L / 2 + 0.05, 0), (0.005, 0.1, 0.05), "x", fletch, rot=(0, a, 0))


def build(name):
    G = lambda h, g=2.2: mat(h, glow=g)
    wood, iron, white = mat("#7a5232", rough=0.7), mat("#3a3a40", rough=0.4, metal=0.7), mat("#efe8da", rough=0.8)
    target, dist, ang = (0, 0, 0.2), 1.6, (30, 120)
    if name == "panah":
        arrow(wood, iron, white)
    elif name == "sumpit":
        part("cyl", (0, 0, 0), (0.016, 0.016, 0.3), "x", mat("#c8b060"), rot=(-90, 0, 0), seg=6)
        part("cone", (0, 0.18, 0), (0.02, 0.02, 0.07), "x", G("#6aff3a"), rot=(-90, 0, 0), seg=6)
        part("sphere", (0, -0.15, 0), (0.05, 0.05, 0.05), "x", mat("#e8e0c8"), seg=8)
    elif name == "garuda":
        arrow(mat("#e8b83a", rough=0.3, metal=0.7), G("#fff2a0", 3), G("#ffcf3a", 1.5), L=0.75)
        part("sphere", (0, 0.0, 0), (0.08, 0.7, 0.08), "x", G("#ffe27a", 1.0), seg=8)   # jejak cahaya
    elif name == "peluru":
        part("sphere", (0, 0, 0), (0.16, 0.16, 0.16), "x", iron, seg=14)
        part("sphere", (0, -0.12, 0), (0.08, 0.24, 0.08), "x", mat("#8a8a8a", rough=0.9), seg=8)
    elif name == "peluru_api":
        part("sphere", (0, 0, 0), (0.2, 0.2, 0.2), "x", G("#ffd25a", 3), seg=14)
        for i in range(7):
            a = 2 * PI * i / 7
            part("cone", (math.cos(a) * 0.05, -0.12, math.sin(a) * 0.05), (0.1, 0.1, 0.34), "x", G("#ff7a1a") if i % 2 else G("#ff3a12"), rot=(90 + 15 * math.sin(a), 0, 15 * math.cos(a)), seg=6)
    elif name == "sihir":
        part("sphere", (0, 0, 0), (0.18, 0.18, 0.18), "x", G("#d08aff", 3), seg=14)
        part("sphere", (0, 0, 0), (0.28, 0.28, 0.28), "x", G("#7a2aff", 1.0), seg=12)
        for k in range(2):
            part("cyl", (0, 0, 0), (0.42, 0.42, 0.012), "x", G("#e8b83a", 1.2), rot=(60 * k + 30, 30, 0), seg=20)
    elif name == "petir_bola":
        part("sphere", (0, 0, 0), (0.2, 0.2, 0.2), "x", G("#c8f4ff", 3.5), seg=14)
        for i in range(6):
            a = 2 * PI * i / 6
            part("box", (math.cos(a) * 0.14, 0, math.sin(a) * 0.14), (0.02, 0.02, 0.16), "x", G("#7ad8ff", 3), rot=(0, -math.degrees(a) + 20, 0))
    elif name == "es":
        for i in range(5):
            a = 2 * PI * i / 5
            part("cone", (0, 0, 0), (0.08, 0.08, 0.36), "x", G("#cfefff", 1.4), rot=(-90 + 20 * math.cos(a), 20 * math.sin(a), 0), seg=5)
    elif name == "racun":
        blob([("x", (0, 0, 0), (0.18, 0.2, 0.18), (0, 0, 0)), ("x", (0, -0.12, 0), (0.1, 0.16, 0.1), (0, 0, 0))], G("#6aff3a"), tris=300)
        for i in range(4):
            part("sphere", ((i - 1.5) * 0.06, -0.24 - 0.05 * i, 0.03 * (i % 2)), (0.04, 0.04, 0.04), "x", G("#b8ff4a", 2.6), seg=6)
    elif name == "tombak":
        part("cyl", (0, 0, 0), (0.03, 0.03, 1.0), "x", wood, rot=(-90, 0, 0), seg=6)
        part("cone", (0, 0.56, 0), (0.06, 0.03, 0.16), "x", mat("#c8ccd2", rough=0.25, metal=0.9), rot=(-90, 0, 0), seg=6)
        part("cyl", (0, 0.46, 0), (0.05, 0.05, 0.04), "x", mat("#f0e0a0"), rot=(-90, 0, 0), seg=6)
    elif name == "koin":
        part("cyl", (0, 0, 0), (0.18, 0.18, 0.03), "x", mat("#ffcf3a", glow=0.6, rough=0.3, metal=0.8), rot=(90, 0, 0), seg=20)
        part("box", (0, 0.017, 0), (0.05, 0.004, 0.05), "x", mat("#b88a2a", rough=0.4, metal=0.6))
    elif name == "petir":  # sambaran petir zig-zag dari langit (tinggi 3 m)
        pts = [(0, 0, 3.0), (0.25, 0, 2.4), (-0.15, 0.1, 1.8), (0.2, -0.05, 1.2), (-0.1, 0.05, 0.6), (0, 0, 0.0)]
        for a, b in zip(pts, pts[1:]):
            blob(seg("x", a, b, 0.07, 0.05), G("#e8f8ff", 3.5), tris=160)
            blob(seg("x", a, b, 0.14, 0.12), G("#7ad8ff", 1.2), tris=160)
        part("cyl", (0, 0, 0.02), (0.9, 0.9, 0.02), "x", G("#7ad8ff", 1.5), seg=20)
        target, dist = (0, 0, 1.3), 4.2
    elif name == "ledakan":
        part("sphere", (0, 0, 0.35), (0.7, 0.7, 0.6), "x", G("#ff9a2a", 2.4), seg=16)
        part("sphere", (0, 0, 0.35), (0.45, 0.45, 0.4), "x", G("#fff0a0", 3.5), seg=14)
        for i in range(12):
            a, b = 2 * PI * i / 12, 0.6 * (i % 3) - 0.3
            part("cone", (math.cos(a) * 0.32, math.sin(a) * 0.32, 0.35 + b * 0.3), (0.16, 0.16, 0.45), "x", G("#ff5a1a"), rot=(math.degrees(math.sin(a)) * -1.2 - 0, math.degrees(math.cos(a)) * 1.2, 0), seg=6)
        part("cyl", (0, 0, 0.02), (1.4, 1.4, 0.03), "x", G("#ff7a1a", 1.0), seg=24)
        target, dist = (0, 0, 0.3), 2.8
    elif name == "gelombang":  # hantaman bumi: cincin kejut + bongkahan
        for k, (r, h) in enumerate(((1.6, 0.05), (1.25, 0.08))):
            part("cyl", (0, 0, 0.03), (r, r, h), "x", mat("#d8b07a", glow=0.8) if k else G("#ffe2a0", 1.4), taper=0.92, seg=28)
        part("cyl", (0, 0, 0.05), (1.0, 1.0, 0.1), "x", mat("#5a4632"), seg=28)
        for i in range(10):
            a = 2 * PI * i / 10
            part("box", (math.cos(a) * 0.62, math.sin(a) * 0.62, 0.12), (0.18, 0.12, 0.22), "x", mat("#7a6a58", rough=0.95), rot=(math.sin(a) * 30, -math.cos(a) * 30, math.degrees(a)))
        target, dist = (0, 0, 0.1), 3.0
    elif name == "retakan":
        dark = mat("#2a1e16", rough=0.95)
        for i in range(7):
            a = 2 * PI * i / 7 + 0.3
            for k in range(3):
                r = 0.18 + 0.2 * k
                part("box", (math.cos(a + 0.12 * k) * r, math.sin(a + 0.12 * k) * r, 0.005), (0.22, 0.04 - 0.008 * k, 0.01), "x", dark, rot=(0, 0, math.degrees(a + 0.12 * k)))
        part("cyl", (0, 0, 0.004), (0.3, 0.3, 0.008), "x", dark, seg=12)
        target, dist = (0, 0, 0), 2.4
    elif name == "api_genangan":
        part("cyl", (0, 0, 0.01), (1.2, 1.2, 0.02), "x", G("#ff5a1a", 1.6), seg=24)
        for i in range(11):
            a = 2 * PI * i / 11
            r = 0.2 + 0.32 * (i % 3) / 2
            part("cone", (math.cos(a) * r, math.sin(a) * r, 0.12), (0.14, 0.14, 0.3 + 0.12 * (i % 2)), "x", G("#ffb020") if i % 2 else G("#ff4a12"), seg=6)
        target, dist = (0, 0, 0.15), 2.4
    elif name == "kabut":
        for i in range(9):
            a = 2 * PI * i / 9
            r = 0.5 * (i % 3) / 2 + 0.2
            part("sphere", (math.cos(a) * r, math.sin(a) * r, 0.15 + 0.06 * (i % 2)), (0.5, 0.5, 0.3), "x", G("#dff4ff", 0.8), seg=10)
        for i in range(6):
            a = 2 * PI * i / 6 + 0.4
            part("cone", (math.cos(a) * 0.55, math.sin(a) * 0.55, 0.1), (0.1, 0.1, 0.3), "x", G("#9adcff", 1.6), rot=(math.sin(a) * 20, -math.cos(a) * 20, 0), seg=5)
        target, dist = (0, 0, 0.2), 2.6
    elif name == "aura_sembuh":
        part("cyl", (0, 0, 0.02), (1.6, 1.6, 0.02), "x", G("#7aff8a", 1.2), seg=28)
        part("cyl", (0, 0, 0.03), (1.3, 1.3, 0.02), "x", mat("#3a9a4a", glow=0.5), seg=28)
        for i in range(6):
            a = 2 * PI * i / 6
            x, y = math.cos(a) * 0.45, math.sin(a) * 0.45
            part("box", (x, y, 0.4 + 0.15 * (i % 2)), (0.05, 0.05, 0.16), "x", G("#b8ffb0", 2.6))
            part("box", (x, y, 0.4 + 0.15 * (i % 2)), (0.16, 0.05, 0.05), "x", G("#b8ffb0", 2.6))
        target, dist = (0, 0, 0.3), 2.8
    elif name == "tameng":  # kubah pelindung bersegi
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.6)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.05], context='VERTS')
        me = bpy.data.meshes.new("dome"); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new("dome", me); bpy.context.scene.collection.objects.link(ob)
        ob.data.materials.append(G("#8acfff", 0.9)); ob.vertex_groups.new(name="x")
        import ntd_lib as _L
        _L._parts.append(ob)
        part("cyl", (0, 0, 0.02), (1.22, 1.22, 0.03), "x", G("#cfefff", 2.0), seg=28)
        target, dist = (0, 0, 0.3), 2.6
    elif name == "semangat":  # pekik perang: cincin emas & panji
        part("cyl", (0, 0, 0.03), (1.8, 1.8, 0.02), "x", G("#ffcf3a", 1.6), seg=28)
        part("cyl", (0, 0, 0.04), (1.5, 1.5, 0.02), "x", mat("#c83a2a", glow=0.6), seg=28)
        for i in range(8):
            a = 2 * PI * i / 8
            part("cone", (math.cos(a) * 0.8, math.sin(a) * 0.8, 0.25), (0.1, 0.04, 0.45), "x", G("#ffe27a", 2.4), rot=(0, 0, math.degrees(a)), seg=4)
        target, dist = (0, 0, 0.2), 3.2
    elif name == "pusaran":  # celurit berputar: angin spiral
        for k in range(14):
            t = k / 13
            a = t * 4 * PI
            r = 0.15 + 0.45 * t
            part("box", (math.cos(a) * r, math.sin(a) * r, 0.1 + 0.6 * t), (0.22, 0.03, 0.06), "x", G("#dff4ff", 1.2) if k % 2 else mat("#c8ccd2", rough=0.25, metal=0.9), rot=(0, 15, math.degrees(a) + 90))
        target, dist = (0, 0, 0.4), 2.6
    elif name == "ombak":  # gelombang Nyale menyapu
        for k in range(9):
            t = (k - 4) / 4
            part("sphere", (t * 0.9, 0, 0.3 - 0.15 * t * t), (0.5, 0.35, 0.6 - 0.2 * t * t), "x", mat("#2a8ac8", glow=0.4), seg=10)
            part("sphere", (t * 0.9, 0.12, 0.62 - 0.18 * t * t), (0.36, 0.2, 0.16), "x", G("#dff4ff", 1.0), seg=10)
        target, dist = (0, 0, 0.35), 3.2
    elif name == "maung":  # roh harimau Siliwangi yang bercahaya
        c = G("#7ad8ff", 1.6)
        blob([("x", (0, 0, 0.42), (0.36, 0.8, 0.36), (0, 0, 0)), ("x", (0, 0.44, 0.5), (0.3, 0.3, 0.28), (0, 0, 0)), ("x", (0, 0.6, 0.45), (0.18, 0.16, 0.12), (0, 0, 0))]
             + seg("x", (0.12, 0.25, 0.4), (0.13, 0.3, 0.05), 0.06, 0.05) + seg("x", (-0.12, 0.25, 0.4), (-0.13, 0.3, 0.05), 0.06, 0.05)
             + seg("x", (0.12, -0.25, 0.4), (0.13, -0.3, 0.05), 0.06, 0.05) + seg("x", (-0.12, -0.25, 0.4), (-0.13, -0.3, 0.05), 0.06, 0.05)
             + seg("x", (0, -0.4, 0.5), (0, -0.75, 0.75), 0.04, 0.025), c, tris=1400)
        for i in range(6):
            part("box", (0, -0.25 + 0.1 * i, 0.6), (0.38, 0.03, 0.04), "x", mat("#1a3a6a", glow=0.4))
        mirror("sphere", (0.07, 0.62, 0.56), (0.05, 0.03, 0.04), "x", G("#ffffff", 3.5), sided=False, seg=8)
        mirror("cone", (0.1, 0.4, 0.66), (0.08, 0.04, 0.1), "x", c, sided=False, seg=5)
        target, dist = (0, 0, 0.4), 2.4
    elif name == "batu_kutuk":  # kutukan batu Si Pahit Lidah
        blob([("x", (0, 0, 0.3), (0.6, 0.55, 0.6), (0, 0, 0)), ("x", (0.1, 0.05, 0.55), (0.35, 0.3, 0.3), (0, 0, 0))], mat("#8a8478", rough=0.95), tris=500)
        for i in range(5):
            a = 2 * PI * i / 5
            part("box", (math.cos(a) * 0.3, math.sin(a) * 0.3, 0.2 + 0.1 * (i % 2)), (0.02, 0.15, 0.02), "x", mat("#4a463e"), rot=(0, 30, math.degrees(a)))
        part("cyl", (0, 0, 0.02), (1.0, 1.0, 0.02), "x", G("#c8b8a0", 0.8), seg=20)
        target, dist = (0, 0, 0.3), 2.4
    elif name == "terasi":  # bungkusan terasi daun pisang + bau menyengat
        part("box", (0, 0, 0.1), (0.36, 0.28, 0.16), "x", mat("#4a8a3a", rough=0.8))
        part("box", (0, 0, 0.19), (0.38, 0.06, 0.02), "x", mat("#b88a52"))
        part("box", (0, 0, 0.19), (0.06, 0.3, 0.02), "x", mat("#b88a52"))
        for i in range(7):
            a = 2 * PI * i / 7
            part("sphere", (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.35 + 0.1 * (i % 3)), (0.22, 0.22, 0.2), "x", mat("#a8c84a", glow=0.6), seg=8)
        target, dist = (0, 0, 0.25), 2.2
    elif name == "hujan_panah":
        for i in range(9):
            a = 2 * PI * i / 9
            r = 0.15 + 0.45 * (i % 3) / 2
            part("cyl", (math.cos(a) * r, math.sin(a) * r, 0.25), (0.02, 0.02, 0.5), "x", wood, rot=(8 * math.sin(a), 8 * math.cos(a), 0), seg=5)
            part("box", (math.cos(a) * r, math.sin(a) * r, 0.48), (0.005, 0.06, 0.06), "x", white)
        part("cyl", (0, 0, 0.01), (1.4, 1.4, 0.02), "x", G("#ffcf3a", 0.8), taper=1.0, seg=24)
        target, dist = (0, 0, 0.2), 2.6
    else:
        raise KeyError(name)
    ob = group("fx_" + name)
    return dict(static=True, objs=[ob], angles=ang, target=target, dist=dist)
