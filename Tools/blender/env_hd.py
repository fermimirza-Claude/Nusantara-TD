"""Properti lingkungan HD (prop_<jenis>_<varian>): pohon, semak, batu, palem, bambu, rumput, dll.
Tapak dipusatkan di (0,0), dasar di z = 0, ukuran 1 petak = 1 m. Hasil dibake (ntd_static.bake_static).
wind = (z0, z1): bagian di atas z0 bergoyang angin di game (penuh di z1)."""
import math, random
from ntd_lib import mat, part, PI, group
import ntd_lib as L
import env_props
from ntd_static import foliage, trunk, rock, blades, frond, flowers, leafmat, tag

KINDS = {
    "pohon": 3, "pohon2": 2, "semak": 2, "batu": 3, "palem": 2, "bambu": 2, "pohon_mati": 1,
    "padi": 1, "rumput": 3, "rumah": 1, "reruntuhan": 1, "stupa": 1, "batu_api": 1, "lentera": 1, "pondasi": 1,
    "masjid_kubah": 1, "rumah_bolon": 1,
}


def _bark():
    return tag(mat("#6a4a30", rough=0.9), var=0.15, hi=0.15)


def pohon(v):
    """Pohon berdaun lebat: batang kokoh bercabang, mahkota kubah lebar dari banyak gumpalan bergelombang."""
    r = random.Random(v * 11)
    h = 1.2 + 0.15 * v
    lean = r.uniform(-0.06, 0.06)
    trunk([(0, 0, 0), (lean * 0.3, 0, h * 0.3), (lean, 0.02, h * 0.55)], 0.12, 0.075, _bark(), tris=220)
    for k in range(4):  # akar
        a = 2 * PI * k / 4 + r.uniform(0, 0.5)
        trunk([(math.cos(a) * 0.2, math.sin(a) * 0.2, 0.0), (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.2)], 0.035, 0.05, _bark(), tris=40)
    for k in range(3):  # dahan masuk ke mahkota
        a = 2 * PI * k / 3 + r.uniform(0, 1)
        trunk([(lean, 0, h * 0.5), (math.cos(a) * 0.3 + lean, math.sin(a) * 0.3, h * 0.78)], 0.05, 0.025, _bark(), tris=60)
    leaf = leafmat(["#4f9a3e", "#5aa444", "#3f8a3a"][v % 3])
    leaf2 = leafmat(["#74b84e", "#86c45a", "#62a84a"][v % 3])
    cz = h * 0.95
    R = 0.5 + 0.05 * v
    cl = []
    n = 13
    for i in range(n):                    # kubah: gumpalan di permukaan setengah bola
        u = (i + 0.5) / n
        el = math.asin(u * 0.95) * 0.85
        a = i * 2.39996 + v
        rr = R * math.cos(el)
        cl.append(((lean + math.cos(a) * rr, math.sin(a) * rr, cz + R * 0.75 * math.sin(el) - 0.08), (0.42 + r.uniform(0, 0.12),) * 2 + (0.36,)))
    cl.append(((lean, 0, cz + 0.05), (R * 1.5, R * 1.5, R * 1.1)))
    foliage(cl, leaf, tris=950, lump=0.085, scale=0.12, seed=v, res=0.035)
    top = []
    for i in range(5):                    # gumpalan terang di puncak & sisi cerah
        a = i * 1.3 + v
        top.append(((lean + math.cos(a) * R * 0.45, math.sin(a) * R * 0.45 - 0.08, cz + R * 0.55 + r.uniform(0, 0.08)), (0.3, 0.3, 0.24)))
    foliage(top, leaf2, tris=300, lump=0.05, scale=0.09, seed=v + 5)
    return (h * 0.45, cz + R)


def pohon2(v):
    """Pohon hutan hujan tinggi: banir (akar papan), batang lurus, dua mahkota bertingkat yang tebal."""
    r = random.Random(v * 7 + 3)
    h = 2.0 + 0.3 * v
    trunk([(0, 0, 0), (0.02, 0, h * 0.5), (0.04, 0.02, h * 0.8)], 0.12, 0.065, _bark(), tris=220)
    for k in range(4):
        a = 2 * PI * k / 4 + r.uniform(0, 0.4)
        trunk([(math.cos(a) * 0.26, math.sin(a) * 0.26, 0.0), (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.3)], 0.05, 0.07, _bark(), tris=40)
    trunk([(0.02, 0, h * 0.55), (0.35, 0.05, h * 0.7)], 0.045, 0.025, _bark(), tris=50)
    trunk([(0.02, 0, h * 0.62), (-0.3, -0.1, h * 0.8)], 0.04, 0.022, _bark(), tris=50)
    leaf = leafmat(["#2f7a3a", "#3a8644"][v % 2])
    leaf2 = leafmat(["#4f9a46", "#5aa64e"][v % 2])
    for t, (cx, cy, z, rad, mt) in enumerate(((0.3, 0.05, h * 0.72, 0.38, leaf2), (-0.25, -0.08, h * 0.82, 0.36, leaf2), (0.03, 0.02, h * 1.0, 0.55, leaf))):
        cl = [((cx, cy, z), (rad * 2.2, rad * 2.2, rad * 1.1))]
        for i in range(7):
            a = i * 2.39996 + t
            cl.append(((cx + math.cos(a) * rad * 0.75, cy + math.sin(a) * rad * 0.75, z + r.uniform(-0.04, 0.1)), (rad * 1.1, rad * 1.1, rad * 0.8)))
        foliage(cl, mt, tris=420 if t < 2 else 650, lump=0.07, scale=0.11, seed=v * 3 + t, res=0.035)
    return (h * 0.55, h * 1.2)


def semak(v):
    r = random.Random(v * 5 + 1)
    leaf = leafmat(["#4a9440", "#3f8a46"][v % 2])
    cl = [((math.cos(a) * 0.14, math.sin(a) * 0.14, 0.16 + 0.05 * (i % 2)), (0.34, 0.32, 0.28)) for i, a in enumerate([0, 1.3, 2.6, 3.9, 5.2])]
    cl.append(((0, 0, 0.3), (0.34, 0.34, 0.28)))
    foliage(cl, leaf, tris=600, lump=0.05, scale=0.08, seed=v)
    cols = [mat("#e8483a", rough=0.5), mat("#ffd23a", rough=0.5), mat("#f2f0f8", rough=0.5), mat("#e86aa8", rough=0.5)]
    for i in range(10):  # bunga kecil pipih menempel di permukaan semak
        a = r.uniform(0, 2 * PI); el = r.uniform(0.25, 1.2)
        rr = 0.31 * math.cos(el)
        part("sphere", (math.cos(a) * rr, math.sin(a) * rr, 0.2 + 0.21 * math.sin(el)), (0.055, 0.055, 0.022), "x", cols[(i + v) % 4], rot=(math.degrees(math.cos(a)) * 0.6, 0, 0), seg=6)
    return (0.05, 0.45)


def batu(v):
    rk = tag(mat(["#9a948a", "#8a8378", "#a09888"][v % 3], rough=0.9), moss="#5a8a3a", var=0.12, hi=0.25)
    rk2 = tag(mat("#7d766c", rough=0.9), moss="#5a8a3a", var=0.12, hi=0.2)
    sizes = [((0.62, 0.52, 0.42), (0.3, 0.28, 0.22)), ((0.5, 0.46, 0.55), (0.26, 0.22, 0.2)), ((0.7, 0.5, 0.3), (0.22, 0.2, 0.18))][v % 3]
    rock((0, 0, 0), sizes[0], rk, seed=v * 3 + 1)
    rock((0.3, 0.12, 0), sizes[1], rk2, seed=v * 3 + 2)
    rock((-0.24, -0.2, 0), (0.16, 0.14, 0.12), rk2, seed=v * 3 + 3)
    blades(0.2, -0.22, 7, 0.12, leafmat("#6aa84a"), seed=v, spread=0.05)
    return None


def palem(v):
    r = random.Random(v * 13)
    h = 1.7 + 0.25 * v
    bend = 0.22 + 0.1 * v
    pts = [(bend * (t / 4) ** 2, 0, h * t / 4) for t in range(5)]
    trunk(pts, 0.075, 0.055, tag(mat("#8a6a48", rough=0.9), var=0.2, hi=0.15), tris=380)
    for k in range(7):  # cincin batang
        t = (k + 0.5) / 7
        part("cyl", (bend * t * t, 0, h * t), (0.15 - 0.03 * t, 0.15 - 0.03 * t, 0.035), "x", mat("#6a4e34", rough=0.9), seg=10)
    top = (bend, 0, h)
    leaf = leafmat("#4a9a3a"); leaf2 = leafmat("#62ac46")
    for k in range(9):
        a = 2 * PI * k / 9 + r.uniform(0, 0.3)
        frond(top, a, 0.85 + r.uniform(-0.1, 0.15), 0.9 + r.uniform(0, 0.3), leaf if k % 2 else leaf2, seed=k)
    for i in range(4):
        part("sphere", (bend + 0.06 * math.cos(i * 1.6), 0.06 * math.sin(i * 1.6), h - 0.08), (0.11, 0.11, 0.12), "x", mat("#6a4a1a", rough=0.6), seg=10)
    return (h * 0.6, h * 1.25)


def bambu(v):
    r = random.Random(v * 17)
    stalk = tag(mat(["#8aa83a", "#9ab048"][v % 2], rough=0.45), var=0.12, hi=0.3)
    node = mat("#5e7a24", rough=0.6)
    leaf = leafmat("#5aa040")
    tips = []
    for i in range(8):
        a = 2 * PI * i / 8 + r.uniform(0, 0.4)
        rr = r.uniform(0.04, 0.16)
        x, y = math.cos(a) * rr, math.sin(a) * rr
        hh = 1.5 + r.uniform(0, 0.7)
        tx, ty = x + math.cos(a) * 0.2, y + math.sin(a) * 0.2
        trunk([(x, y, 0), (x + (tx - x) * 0.3, y + (ty - y) * 0.3, hh * 0.6), (tx, ty, hh)], 0.032, 0.022, stalk, tris=100, res=0.012)
        for k in range(4):
            t = (k + 1) / 5
            part("cyl", (x + (tx - x) * t * t, y + (ty - y) * t * t, hh * t), (0.06, 0.06, 0.016), "x", node, seg=6)
        tips.append((tx, ty, hh))
    for tx, ty, hh in tips:  # semburan daun di ujung
        for k in range(9):
            a = r.uniform(0, 2 * PI)
            part("cone", (tx + math.cos(a) * 0.12, ty + math.sin(a) * 0.12, hh - 0.1 - 0.12 * (k % 6)), (0.08, 0.02, 0.34), "x", leaf,
                 rot=(math.sin(a) * 70, -math.cos(a) * 70, 0), seg=4)
    return (0.5, 2.1)


def pohon_mati(v):
    bark = tag(mat("#4a3a2e", rough=0.95), var=0.18, hi=0.15)
    trunk([(0, 0, 0), (0.05, 0, 0.5), (0.02, 0.03, 1.05)], 0.09, 0.03, bark, tris=300)
    for p in (((0.03, 0, 0.55), (0.4, 0.1, 0.85), (0.5, 0.15, 1.0)), ((0.04, 0, 0.75), (-0.32, -0.05, 1.0)), ((0.02, 0.02, 0.9), (0.1, 0.3, 1.25))):
        trunk(list(p), 0.04, 0.012, bark, tris=140)
    rock((0.2, -0.15, 0), (0.22, 0.2, 0.14), tag(mat("#7d766c"), moss="#4a6a32"), seed=4)
    return None


def padi(v):
    import env_props as E
    E.slab(tag(mat("#6a5038", rough=0.9)), top=-0.02, h=0.1)
    part("box", (0, 0, 0.004), (0.9, 0.9, 0.012), "x", mat("#5a8ab0", rough=0.15))
    for sd in (1, -1):  # pematang
        part("box", (sd * 0.46, 0, 0.02), (0.08, 0.96, 0.05), "x", tag(mat("#7a6040", rough=0.9)))
    for x in range(-2, 3):
        for y in range(-2, 3):
            blades(x * 0.17, y * 0.17, 8, 0.28, leafmat("#a8c44a" if (x + y) % 2 else "#8ab83a"), seed=x * 5 + y, spread=0.03, bend=0.25, steps=3, width=0.03)
    return (0.02, 0.3)


def rumput(v):
    """Petak rumput lebat: beberapa rumpun + (varian 3) bunga liar. Dibake netral, diwarnai tema di game."""
    r = random.Random(v * 23)
    g1 = leafmat("#9fcf7a"); g2 = leafmat("#86bd66")
    for i in range(6 + v):
        blades(r.uniform(-0.38, 0.38), r.uniform(-0.38, 0.38), 11 + r.randint(0, 5), 0.13 + r.uniform(0, 0.08), g1 if i % 2 else g2,
               seed=v * 31 + i, spread=0.06, width=0.045, bend=0.28, steps=3)
    if v == 3:
        flowers(0, 0, 7, [mat("#f4f0ff"), mat("#f2c84a"), mat("#e87aa8")], seed=v, spread=0.32, h=0.15)
    return (0.0, 0.2)


def legacy(name):
    """Bangunan & benda dari env_props (geometri sudah rinci), dibake ulang bertekstur."""
    r = env_props.build(name)
    return r


def build(key):
    kind, var = key.rsplit("_", 1)
    v = int(var)
    if kind in ("masjid_kubah", "rumah_bolon"):
        # Landmark miniatur: jaga tapak < 1.25 m agar tidak menutup arena.
        import bpy, landmarks
        r = landmarks.build(kind)
        ob = r["objs"][0]
        bpy.context.view_layer.update()
        footprint = max(ob.dimensions.x, ob.dimensions.y)
        factor = min(1.0, 1.18 / max(0.01, footprint))
        ob.scale *= factor
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        r["target"] = tuple(v * factor for v in r["target"])
        r["dist"] *= factor
        r["wind"] = None
        r["tex"] = 1024
        return r
    if kind in ("rumah", "reruntuhan", "stupa", "batu_api", "lentera", "pondasi"):
        r = legacy(kind)
        r["wind"] = None
        return r
    wind = globals()[kind](v)
    ob = group("prop")
    tgt = {"pohon": (0, 0, 0.8), "pohon2": (0, 0, 1.1), "palem": (0, 0, 1.0), "bambu": (0, 0, 1.0)}.get(kind, (0, 0, 0.2))
    dist = {"pohon": 3.2, "pohon2": 4.2, "palem": 3.8, "bambu": 3.8, "pohon_mati": 2.8}.get(kind, 1.8)
    return dict(static=True, objs=[ob], angles=(30, 210), target=tgt, dist=dist, wind=wind)
