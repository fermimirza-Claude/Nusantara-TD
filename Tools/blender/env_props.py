"""Petak tanah, props, portal, gerbang desa & pondasi menara (env_<nama>). Petak 1x1 m, permukaan di z=0."""
from ntd_lib import *


def tuft(x, y, mt, n=5, h=0.1):
    for i in range(n):
        a = 2 * PI * i / n
        part("cone", (x + math.cos(a) * 0.02, y + math.sin(a) * 0.02, h * 0.4), (0.025, 0.012, h), "x", mt, rot=(math.sin(a) * 25, -math.cos(a) * 25, math.degrees(a)), seg=3)


def slab(mt, top=0.0, size=1.0, h=0.3, bumps=0, seed=1):
    import random
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=6, y_segments=6, size=size / 2)
    for v in bm.verts:
        edge = max(abs(v.co.x), abs(v.co.y)) > size / 2 - 0.01
        v.co.z = top + (0 if edge else rnd.uniform(-1, 1) * bumps)
    me = bpy.data.meshes.new("slab"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("slab", me); bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(mt); ob.vertex_groups.new(name="x")
    import ntd_lib as _L
    _L._parts.append(ob)
    part("box", (0, 0, top - h / 2 - 0.001), (size, size, h), "x", mt)


def tree_broad(trunk, leaf, leaf2, h=1.3, seed=1):
    import random
    r = random.Random(seed)
    blob(seg("x", (0, 0, 0), (0.03, 0.02, h * 0.6), 0.07, 0.05) + seg("x", (0.03, 0.02, h * 0.55), (0.2, 0.05, h * 0.75), 0.04, 0.03), trunk, tris=300)
    els = []
    for i in range(6):
        a = 2 * PI * i / 6 + r.uniform(0, 0.5)
        els.append(("x", (math.cos(a) * 0.22, math.sin(a) * 0.2, h * 0.78 + r.uniform(-0.06, 0.1)), (0.42, 0.4, 0.32), (0, 0, 0)))
    els.append(("x", (0, 0, h * 0.92), (0.46, 0.44, 0.36), (0, 0, 0)))
    blob(els, leaf, tris=700)
    for i in range(4):
        a = 2 * PI * i / 4 + 0.6
        part("sphere", (math.cos(a) * 0.3, math.sin(a) * 0.28, h * 0.7), (0.22, 0.2, 0.16), "x", leaf2, seg=10)


def build(name):
    gA, gB = role("grassA", "#6aa857"), role("grassB", "#5f9a4c")
    pth, edge = role("path", "#c4a06a"), role("pathEdge", "#a07f4e")
    water, earth = role("water", "#3a86b8"), role("earth", "#5e4430")
    leaf, leaf2, trunk = role("leaf", "#4f8f3e"), role("leafB", "#6aa84a"), role("trunk", "#6a4a30")
    rock, rock2 = role("rock", "#9a948a"), role("rockB", "#7a746a")
    target, dist, ang = (0, 0, 0.3), 2.2, (30, 200)
    if name.startswith("grass"):
        k = "abc".index(name[-1])
        slab(gA if k != 1 else gB, bumps=0.025, seed=k + 3)
        import random
        rr = random.Random(k)
        for i in range(3 + 2 * k):
            tuft(rr.uniform(-0.4, 0.4), rr.uniform(-0.4, 0.4), gB if k != 1 else gA, h=0.08 + 0.05 * rr.random())
        if k == 2:
            for i in range(3):
                part("sphere", (rr.uniform(-0.35, 0.35), rr.uniform(-0.35, 0.35), 0.03), (0.05, 0.05, 0.04), "x", mat(["#f2e6a0", "#e8a0c8", "#ffffff"][i], rough=0.6), seg=6)
        target, dist = (0, 0, 0), 1.8
    elif name == "path":
        slab(pth, top=-0.04, bumps=0.012, seed=7)
        import random
        rr = random.Random(5)
        for i in range(7):
            part("sphere", (rr.uniform(-0.38, 0.38), rr.uniform(-0.38, 0.38), -0.035), (0.07, 0.06, 0.03), "x", edge, rot=(0, 0, rr.uniform(0, 180)), seg=6)
        target, dist = (0, 0, 0), 1.8
    elif name == "curb":  # deret batu tepi jalur (sepanjang X, di sisi +Y petak)
        for i in range(5):
            part("box", (-0.4 + 0.2 * i, 0.45, 0.0), (0.18, 0.1, 0.1 + 0.02 * (i % 2)), "x", rock if i % 2 else rock2, rot=(0, 0, 4 * (i % 3) - 4))
        target, dist = (0, 0.45, 0), 1.4
    elif name == "water":
        slab(earth, top=-0.25, h=0.1)
        bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=8, y_segments=8, size=0.5)
        for v in bm.verts:
            v.co.z = -0.08 + 0.015 * math.sin(v.co.x * 14) * math.cos(v.co.y * 11)
        me = bpy.data.meshes.new("w"); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new("w", me); bpy.context.scene.collection.objects.link(ob); ob.data.materials.append(water); ob.vertex_groups.new(name="x")
        import ntd_lib as _L
        _L._parts.append(ob)
        for x, y in ((0.2, -0.15), (-0.25, 0.2)):
            part("cyl", (x, y, -0.065), (0.16, 0.16, 0.01), "x", leaf2, seg=10)
            part("sphere", (x + 0.03, y, -0.05), (0.04, 0.04, 0.03), "x", mat("#f0a8c8"), seg=6)
        target, dist = (0, 0, -0.1), 1.8
    elif name == "pohon":
        tree_broad(trunk, leaf, leaf2, seed=2)
        target, dist = (0, 0, 0.7), 2.8
    elif name == "pohon2":  # pohon hutan tinggi berakar papan
        blob(seg("x", (0, 0, 0), (0, 0, 1.6), 0.09, 0.05), trunk, tris=300)
        for i in range(4):
            a = 2 * PI * i / 4
            part("box", (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.12), (0.2, 0.03, 0.24), "x", trunk, rot=(0, 0, math.degrees(a)))
        for k, (z, r) in enumerate(((1.0, 0.5), (1.3, 0.42), (1.6, 0.3))):
            part("cone", (0, 0, z), (r * 2, r * 2, 0.45), "x", leaf if k % 2 else leaf2, seg=8)
        target, dist = (0, 0, 0.8), 3.2
    elif name == "semak":
        blob([("x", (0.1 * math.cos(a), 0.1 * math.sin(a), 0.14 + 0.04 * (i % 2)), (0.3, 0.28, 0.24), (0, 0, 0)) for i, a in enumerate([0, 2.1, 4.2, 1, 3])], leaf, tris=400)
        for i in range(4):
            part("sphere", (0.14 * math.cos(i * 1.6), 0.14 * math.sin(i * 1.6), 0.27), (0.05, 0.05, 0.05), "x", mat(["#e84a4a", "#ffd23a"][i % 2]), seg=6)
        target, dist = (0, 0, 0.15), 1.6
    elif name == "batu":
        blob([("x", (0, 0, 0.12), (0.45, 0.38, 0.3), (0, 0, 20)), ("x", (0.2, 0.12, 0.08), (0.24, 0.22, 0.18), (0, 0, 0)), ("x", (-0.18, -0.1, 0.06), (0.2, 0.18, 0.13), (0, 0, 0))], rock, tris=400)
        part("sphere", (0.02, 0.02, 0.24), (0.2, 0.16, 0.04), "x", mat("#5a8a3a", rough=0.9), seg=8)  # lumut
        target, dist = (0, 0, 0.12), 1.6
    elif name == "padi":  # petak sawah berair dengan rumpun padi
        slab(earth, top=-0.02, h=0.1)
        part("box", (0, 0, -0.015), (0.86, 0.86, 0.02), "x", water)
        for x in range(-2, 3):
            for y in range(-2, 3):
                tuft(x * 0.17, y * 0.17, mat("#b8c84a" if (x + y) % 2 else "#8ab83a", rough=0.8), n=5, h=0.22)
        target, dist = (0, 0, 0.1), 2.0
    elif name == "bambu":
        for i in range(7):
            a = 2 * PI * i / 7
            x, y, h = math.cos(a) * 0.12, math.sin(a) * 0.12, 1.2 + 0.3 * (i % 3)
            part("cyl", (x, y, h / 2), (0.05, 0.05, h), "x", mat("#8aa83a", rough=0.5), rot=(math.sin(a) * 6, -math.cos(a) * 6, 0), seg=8)
            for k in range(3):
                part("cyl", (x, y, 0.35 + 0.35 * k), (0.06, 0.06, 0.02), "x", mat("#6a8a2a"), seg=8)
            part("cone", (x * 2, y * 2, h - 0.1), (0.3, 0.1, 0.4), "x", leaf2, rot=(math.sin(a) * 50, -math.cos(a) * 50, 0), seg=4)
        target, dist = (0, 0, 0.8), 3.0
    elif name == "palem":
        pts = [(0, 0, 0), (0.06, 0, 0.6), (0.18, 0, 1.2), (0.3, 0, 1.6)]
        for a, b in zip(pts, pts[1:]):
            blob(seg("x", a, b, 0.07, 0.06), trunk, tris=160)
        for i in range(8):
            a = 2 * PI * i / 8
            part("cone", (0.3 + math.cos(a) * 0.35, math.sin(a) * 0.35, 1.55), (0.14, 0.04, 0.8), "x", leaf if i % 2 else leaf2, rot=(-math.sin(a) * 70, math.cos(a) * 70 + 0, math.degrees(a) * 0), seg=4)
        for i in range(3):
            part("sphere", (0.3 + 0.06 * math.cos(i * 2.1), 0.06 * math.sin(i * 2.1), 1.5), (0.1, 0.1, 0.11), "x", mat("#6a4a1a"), seg=8)
        target, dist = (0.15, 0, 0.9), 3.4
    elif name == "rumah":  # rumah panggung kampung
        for x in (-0.3, 0.3):
            for y in (-0.25, 0.25):
                part("cyl", (x, y, 0.2), (0.06, 0.06, 0.4), "x", mat("#5a3a22"), seg=6)
        part("box", (0, 0, 0.42), (0.8, 0.66, 0.05), "x", mat("#7a5232"))
        part("box", (0, 0, 0.64), (0.72, 0.58, 0.4), "x", mat("#c8a878", rough=0.8))
        part("box", (0, 0.295, 0.6), (0.14, 0.02, 0.26), "x", mat("#5a3a22"))
        mirror("box", (0.2, 0.295, 0.68), (0.12, 0.02, 0.1), "x", mat("#3a2a1a"), sided=False)
        part("cone", (0, 0, 0.84), (1.25, 1.0, 0.5), "x", mat("#a8432a", rough=0.7), rot=(0, 0, 45), seg=4)
        part("box", (0, 0.4, 0.3), (0.2, 0.25, 0.03), "x", mat("#7a5232"), rot=(40, 0, 0))   # tangga
        target, dist = (0, 0, 0.55), 2.8
    elif name == "reruntuhan":
        stn = mat("#8a8478", rough=0.95)
        for i, (x, y, h) in enumerate(((-0.3, 0.1, 0.6), (0.3, 0.1, 0.4), (0.0, -0.25, 0.25))):
            part("box", (x, y, h / 2), (0.24, 0.24, h), "x", stn, rot=(0, 3 * i - 3, 10 * i))
            part("box", (x, y, h + 0.04), (0.3, 0.3, 0.08), "x", stn)
        part("box", (0.15, 0.3, 0.06), (0.3, 0.18, 0.12), "x", stn, rot=(0, 10, 25))
        part("sphere", (-0.3, 0.1, 0.7), (0.2, 0.2, 0.08), "x", mat("#5a8a3a"), seg=8)
        target, dist = (0, 0, 0.35), 2.4
    elif name == "pohon_mati":
        blob(seg("x", (0, 0, 0), (0.05, 0, 0.9), 0.07, 0.04) + seg("x", (0.03, 0, 0.6), (0.35, 0.1, 0.95), 0.035, 0.015)
             + seg("x", (0.04, 0, 0.75), (-0.3, -0.05, 1.05), 0.03, 0.012) + seg("x", (0.05, 0, 0.88), (0.1, 0.3, 1.2), 0.025, 0.01), mat("#3a2e26"), tris=400)
        target, dist = (0, 0, 0.6), 2.4
    elif name == "batu_api":
        blob([("x", (0, 0, 0.15), (0.5, 0.42, 0.34), (0, 0, 10)), ("x", (0.2, -0.1, 0.1), (0.25, 0.22, 0.2), (0, 0, 0))], mat("#2a2422", rough=0.95), tris=400)
        for i in range(5):
            a = 2 * PI * i / 5
            part("box", (math.cos(a) * 0.15, math.sin(a) * 0.13, 0.24), (0.18, 0.025, 0.02), "x", mat("#ff6a1a", glow=2.5), rot=(0, 20, math.degrees(a)))
        target, dist = (0, 0, 0.15), 1.6
    elif name == "lentera":  # oncor bambu menyala
        part("cyl", (0, 0, 0.45), (0.05, 0.05, 0.9), "x", mat("#c8b060"), seg=8)
        part("cyl", (0, 0, 0.92), (0.09, 0.09, 0.08), "x", mat("#5a3a22"), seg=8)
        part("cone", (0, 0, 1.02), (0.1, 0.1, 0.18), "x", mat("#ff9a2a", glow=2.6), seg=8)
        target, dist = (0, 0, 0.6), 2.0
    elif name == "nisan":
        stn = mat("#d8d4c8", rough=0.9)
        for x, y in ((-0.2, 0), (0.2, 0.1)):
            part("box", (x, y, 0.02), (0.3, 0.55, 0.04), "x", mat("#5a4a3a"))
            part("box", (x, y + 0.2, 0.18), (0.12, 0.06, 0.3), "x", stn)
            part("cone", (x, y + 0.2, 0.36), (0.12, 0.06, 0.08), "x", stn, seg=4)
        target, dist = (0, 0, 0.15), 1.8
    elif name == "pura":  # candi bentar (gapura terbelah Bali)
        brick = mat("#a8523a", rough=0.85); stn = mat("#9a948a", rough=0.9)
        for sd in (1, -1):
            for k in range(5):
                w = 0.36 - 0.05 * k
                part("box", (sd * (0.3 + 0.02 * k), 0, 0.12 + 0.22 * k), (w, 0.34 - 0.04 * k, 0.22), "x", brick if k % 2 else stn)
            part("cone", (sd * 0.4, 0, 1.2), (0.1, 0.1, 0.2), "x", stn, seg=4)
        target, dist = (0, 0, 0.6), 3.0
    elif name == "stupa":
        # Miniatur stupa andesit: teras, lonceng berundak, dan relung berlian.
        stn = mat("#847f71", rough=0.91); stn["det"] = "stone"
        light = mat("#a19a86", rough=0.87); light["det"] = "stone"
        dark = mat("#514e45", rough=0.93); dark["det"] = "stone"
        for z, w, h, mt in ((0.035,0.72,0.07,dark),(0.092,0.67,0.045,light),(0.145,0.60,0.065,stn),(0.195,0.56,0.032,light)):
            part("cyl",(0,0,z),(w,w,h),"x",mt,rot=(0,0,22.5),seg=8)
        lathe((0,0),[(0.25,0.205),(0.265,0.23),(0.27,0.28),(0.258,0.36),(0.22,0.44),(0.16,0.51),(0.10,0.56)],"x",stn,seg=24,full=True,name="stupa_bell")
        for i in range(12):
            a=2*PI*i/12
            for z,r,w in ((0.32,0.263,0.072),(0.43,0.232,0.057)):
                x,y=math.cos(a)*r,math.sin(a)*r
                part("box",(x,y,z),(w,0.012,w),"x",dark,rot=(0,45,math.degrees(a)-90))
                part("box",(x*1.006,y*1.006,z-0.035),(w*1.07,0.016,0.012),"x",light,rot=(0,0,math.degrees(a)-90))
        for z, w, h in ((0.558,0.25,0.045),(0.60,0.19,0.05),(0.645,0.15,0.045)):
            part("cyl",(0,0,z),(w,w,h),"x",light,seg=12)
        part("cone",(0,0,0.753),(0.125,0.125,0.18),"x",stn,seg=12)
        target, dist = (0, 0, 0.4), 2.4
    elif name == "portal":  # gapura gaib tempat musuh keluar
        dark, dark2 = mat("#2a2238", rough=0.8), mat("#3a2e4a", rough=0.8)
        for sd in (1, -1):
            blob(seg("x", (sd * 0.6, 0, 0), (sd * 0.55, 0, 1.5), 0.17, 0.12), dark, tris=300)
            for k in range(4):
                part("box", (sd * 0.6, 0.0, 0.2 + 0.35 * k), (0.42, 0.42, 0.06), "x", dark2, rot=(0, 0, 45))
        part("box", (0, 0, 1.62), (1.6, 0.36, 0.22), "x", dark2)
        part("cone", (0, 0, 1.75), (0.6, 0.3, 0.5), "x", dark, rot=(0, 0, 45), seg=4)
        mirror("cone", (0.72, 0, 1.75), (0.12, 0.12, 0.4), "x", dark, rot=(0, 20, 0), sided=False, seg=5)
        part("sphere", (0, 0.2, 1.62), (0.18, 0.08, 0.18), "x", mat("#ff4a3a", glow=3.0), seg=10)
        part("sphere", (0, 0, 0.75), (0.95, 0.06, 1.45), "x", mat("#7a1aff", glow=2.2), seg=20)
        part("sphere", (0, 0.03, 0.7), (0.6, 0.06, 1.0), "x", mat("#ff3a5a", glow=1.8), seg=16)
        part("cyl", (0, 0.5, 0.01), (0.8, 1.0, 0.02), "x", mat("#9a3aff", glow=1.4), seg=16)
        target, dist = (0, 0, 0.9), 3.6
    elif name == "gerbang":  # gerbang desa (ujung jalur yang dipertahankan)
        wd, rf = mat("#7a5232"), mat("#a8432a", rough=0.7)
        for sd in (1, -1):
            part("cyl", (sd * 0.55, 0, 0.6), (0.14, 0.14, 1.2), "x", wd, seg=8)
            part("cyl", (sd * 0.55, 0, 0.05), (0.22, 0.22, 0.1), "x", mat("#9a948a"), seg=8)
        part("box", (0, 0, 1.15), (1.4, 0.16, 0.1), "x", wd)
        part("cone", (0, 0, 1.2), (1.9, 0.6, 0.45), "x", rf, rot=(0, 0, 45), seg=4)
        part("box", (0, 0.09, 1.0), (0.6, 0.02, 0.16), "x", mat("#e0c070", glow=0.5))
        for sd in (1, -1):
            part("cone", (sd * 0.55, 0.12, 0.95), (0.12, 0.12, 0.2), "x", mat("#ff9a2a", glow=2.4), seg=8)
        target, dist = (0, 0, 0.7), 3.0
    elif name == "pondasi":  # pondasi batu tempat membangun menara
        stn, stn2, gold = mat("#4e463d", rough=0.9), mat("#7d7263", rough=0.9), mat("#ffd34a", glow=1.2)
        part("cyl", (0, 0, 0.05), (0.84, 0.84, 0.1), "x", stn, rot=(0, 0, 22.5), seg=8)
        part("cyl", (0, 0, 0.13), (0.76, 0.76, 0.06), "x", stn2, rot=(0, 0, 22.5), seg=8)
        part("cyl", (0, 0, 0.17), (0.64, 0.64, 0.025), "x", mat("#cdbf9f", rough=0.8), rot=(0, 0, 22.5), seg=8)
        part("cyl", (0, 0, 0.19), (0.58, 0.58, 0.008), "x", gold, seg=24)
        part("cyl", (0, 0, 0.191), (0.5, 0.5, 0.009), "x", mat("#cdbf9f", rough=0.8), seg=24)
        part("box", (0, 0, 0.19), (0.2, 0.05, 0.012), "x", gold)
        part("box", (0, 0, 0.19), (0.05, 0.2, 0.012), "x", gold)
        for i in range(4):
            a = PI / 4 + PI / 2 * i
            part("cyl", (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.2), (0.07, 0.07, 0.16), "x", mat("#5a4632"), seg=6)
            part("cone", (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.31), (0.08, 0.08, 0.06), "x", mat("#5a4632"), seg=6)
        target, dist = (0, 0, 0.1), 1.8
    else:
        raise KeyError(name)
    ob = group("env_" + name)
    return dict(static=True, objs=[ob], angles=ang, target=target, dist=dist)
