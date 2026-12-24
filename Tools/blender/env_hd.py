"""Properti lingkungan HD (prop_<jenis>_<varian>): pohon, semak, batu, palem, bambu, rumput, dll.
Tapak dipusatkan di (0,0), dasar di z = 0, ukuran 1 petak = 1 m. Hasil dibake (ntd_static.bake_static).
wind = (z0, z1): bagian di atas z0 bergoyang angin di game (penuh di z1)."""
import math, random
from ntd_lib import mat, part, PI, group
import ntd_lib as L
import env_props
from ntd_static import foliage, leaves, leafy, leaf_cards, trunk, rock, blades, frond, flowers, leafmat, tag

KINDS = {
    "pohon": 3, "pohon2": 2, "semak": 4, "batu": 3, "palem": 2, "bambu": 2, "pohon_mati": 1,
    "padi": 3, "rumput": 3, "rumah": 1, "reruntuhan": 1, "stupa": 1, "batu_api": 1, "lentera": 1, "pondasi": 1, "bunga": 3, "kerikil": 2,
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
    crown = foliage(cl, leafmat(["#2c6230", "#33692e", "#285a2e"][v % 3]), tris=300, lump=0.085, scale=0.12, seed=v, res=0.035)
    leaf_cards(crown, leaf, n=370, ln=0.15, w=0.095, seed=v, up=0.1)
    leaf_cards(crown, leaf2, n=230, ln=0.14, w=0.09, seed=v + 3, up=0.6, zmin=cz + R * 0.2)
    top = []
    for i in range(5):                    # gumpalan terang di puncak & sisi cerah
        a = i * 1.3 + v
        top.append(((lean + math.cos(a) * R * 0.45, math.sin(a) * R * 0.45 - 0.08, cz + R * 0.55 + r.uniform(0, 0.08)), (0.3, 0.3, 0.24)))
    tp = foliage(top, leaf, tris=110, lump=0.05, scale=0.09, seed=v + 5)
    leaf_cards(tp, leafmat(["#9acc62", "#a6d46c", "#8cc05e"][v % 3]), n=110, ln=0.125, w=0.08, seed=v + 7, up=0.7, zmin=cz + R * 0.4)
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
        crown = foliage(cl, leafmat("#22522c"), tris=170 if t < 2 else 260, lump=0.07, scale=0.11, seed=v * 3 + t, res=0.035)
        leaf_cards(crown, mt, n=140 if t < 2 else 280, ln=0.15, w=0.092, seed=v * 3 + t, up=0.2, zmin=z - rad)
        leaf_cards(crown, leafmat("#7cb85a"), n=60 if t < 2 else 100, ln=0.135, w=0.09, seed=v * 3 + t + 40, up=0.7, zmin=z + rad * 0.15)
    return (h * 0.55, h * 1.2)


def semak(v):
    """Tanaman bawah rendah (< 0,45 m) dengan daun sungguhan: 1 keladi, 2 perdu, 3 pakis, 4 perdu berbunga."""
    r = random.Random(v * 5 + 1)
    if v == 1:    # keladi: daun hati lebar di tangkai melengkung
        for grp, (cx, cy, n, sz) in enumerate(((0, 0, 9, 1.0), (0.24, -0.1, 6, 0.75), (-0.2, 0.17, 5, 0.65))):
            it = []
            for i in range(n):
                a = i * 2.39996 + grp
                h = (0.13 + 0.13 * r.random()) * sz
                rr = 0.10 * sz * (0.5 + r.random())
                tip = (cx + math.cos(a) * rr, cy + math.sin(a) * rr, h)
                L.tube([(cx, cy, 0), (cx + math.cos(a) * rr * 0.4, cy + math.sin(a) * rr * 0.4, h * 0.7), tip], 0.007, "x", leafmat("#7da04a"), res=2)
                it.append((tip, (math.cos(a), math.sin(a), 0.25), 0.21 * sz, 0.17 * sz, 0.55))
            leaves(it, leafmat("#4f9440" if grp != 1 else "#6aa84a"))
        return (0.03, 0.35)
    if v == 3:    # pakis: pelepah melengkung melingkar
        for k in range(11):
            a = 2 * PI * k / 11 + r.uniform(-0.15, 0.15)
            frond((math.cos(a) * 0.02, math.sin(a) * 0.02, 0.03), a, 0.36 + r.uniform(-0.06, 0.05), 0.95, leafmat("#4c9a44" if k % 2 else "#69ad4c"), leaflets=7, lw=0.075, seed=k)
        for k in range(5):
            a = 2 * PI * k / 5 + 0.4
            frond((0, 0, 0.05), a, 0.22, 0.45, leafmat("#86bf58"), leaflets=6, lw=0.055, seed=k + 20)
        return (0.03, 0.35)
    # perdu: inti gelap kecil + daun rapat di permukaan
    cl = [((math.cos(a) * 0.13, math.sin(a) * 0.12, 0.11 + 0.03 * (i % 2)), (0.25, 0.24, 0.2)) for i, a in enumerate([0.2, 1.5, 2.7, 4.0, 5.3])]
    cl.append(((0.02, 0, 0.18), (0.25, 0.25, 0.2)))
    core = foliage(cl, leafmat("#2f6a30"), tris=220, lump=0.03, scale=0.08, seed=v)
    leafy(core, leafmat("#4a9440"), n=90, ln=0.14, w=0.085, seed=v)
    leafy(core, leafmat("#76b34e"), n=45, ln=0.12, w=0.075, seed=v + 9, up=0.8, zmin=0.13)
    if v == 4:
        cols = [mat("#f2eef6", rough=0.5), mat("#e87a9a", rough=0.5)]
        for i in range(9):
            a = r.uniform(0, 2 * PI); el = r.uniform(0.5, 1.3); rr = 0.27 * math.cos(el)
            c = (math.cos(a) * rr, math.sin(a) * rr, 0.15 + 0.17 * math.sin(el))
            leaves([(c, (math.cos(q * 1.2566), math.sin(q * 1.2566), 0.7), 0.042, 0.032, 0.2) for q in range(5)], cols[i % 2])
            part("sphere", (c[0], c[1], c[2] + 0.008), (0.018, 0.018, 0.014), "x", mat("#ffd23a", rough=0.5), seg=5)
    return (0.05, 0.4)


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
    """Petak sawah 1 x 1: air berlumpur, pematang tanah membulat berumput, dan rumpun padi yang tidak berbaris kaku.
    v1 hijau muda, v2 menguning siap panen, v3 baru ditanam (banyak air terlihat)."""
    from ntd_lib import tube
    r = random.Random(40 + v)
    mud, water = tag(mat("#5b4632", rough=0.9)), tag(mat("#1d4249", rough=0.8), var=0.08, hi=0.0)
    part("box", (0, 0, -0.02), (1.0, 1.0, 0.04), "x", mud)
    part("box", (0, 0, 0.008), (0.94, 0.94, 0.012), "x", water)
    earth, turf = tag(mat("#54462a", rough=0.95), var=0.2, hi=0.05), leafmat("#6fa03c")
    for k in range(4):       # pematang: tabung tanah bergelombang di keempat sisi, sudutnya menyatu
        pts = []
        for i in range(7):
            t = -0.49 + 0.98 * i / 6
            o = 0.465 + (r.uniform(-0.018, 0.018) if 0 < i < 6 else 0)
            z = 0.012 + (r.uniform(-0.006, 0.012) if 0 < i < 6 else 0)
            x, y = ((t, o), (o, -t), (-t, -o), (-o, t))[k]
            pts.append((x, y, z))
        tube(pts, 0.04, "x", earth, res=3, name="pematang")
        for i in range(9):
            t = -0.44 + 0.11 * i + r.uniform(-0.04, 0.04)
            x, y = ((t, 0.465), (0.465, -t), (-t, -0.465), (-0.465, t))[k]
            blades(x, y, 6, 0.085, turf, seed=v * 97 + k * 11 + i, spread=0.05, width=0.04, bend=0.6, steps=1)
    young, ripe, stem = leafmat("#8fc043"), leafmat("#d9b944"), leafmat("#6fa238")
    n = (6, 6, 6)[v - 1]
    for a in range(n):
        for c in range(n):
            x = -0.36 + 0.72 * a / (n - 1) + r.uniform(-0.03, 0.03)
            y = -0.36 + 0.72 * c / (n - 1) + r.uniform(-0.03, 0.03)
            h = (0.27, 0.31, 0.19)[v - 1] * r.uniform(0.85, 1.12)
            col = (young, ripe, young)[v - 1] if r.random() < 0.72 else stem
            blades(x, y, (9, 9, 8)[v - 1], h, col, seed=v * 211 + a * 13 + c, spread=0.055, bend=(0.55, 0.75, 0.45)[v - 1], steps=2, width=0.05)
    return (0.03, 0.32)


def pondasi(v):
    """Alas menara: undakan batu andesit bundar berkelopak teratai (padma) dengan inlay kawung kuningan.
    Rendah & bersahaja supaya menyatu dengan alam, tapi kawung empat kelopaknya terbaca sebagai "bangun di sini"."""
    st, st2 = tag(mat("#857a69", rough=0.95), moss="#5f7a38", var=0.16, hi=0.22), tag(mat("#a3967f", rough=0.95), moss="#6a8440", var=0.14, hi=0.25)
    top, dark = tag(mat("#b8a98c", rough=0.95), var=0.14, hi=0.12), tag(mat("#4a4033", rough=0.95), var=0.1, hi=0.05)
    brass = mat("#d9a93c", rough=0.45)
    part("cyl", (0, 0, 0.025), (0.92, 0.92, 0.05), "x", st, seg=28)
    n = 14
    for i in range(n):                                    # kelopak padma: kubah pipih mengarah keluar
        a = 2 * PI * i / n
        part("sphere", (math.cos(a) * 0.375, math.sin(a) * 0.375, 0.062), (0.17, 0.165, 0.085), "x", st2 if i % 2 else st, rot=(0, -16, math.degrees(a)), seg=8)
    part("cyl", (0, 0, 0.075), (0.74, 0.74, 0.07), "x", dark, seg=28)
    part("cyl", (0, 0, 0.092), (0.72, 0.72, 0.045), "x", st2, seg=28)
    part("cyl", (0, 0, 0.1), (0.62, 0.62, 0.032), "x", top, seg=28)
    for i in range(4):                                    # kawung
        a = PI / 4 + PI / 2 * i
        x, y = math.cos(a) * 0.135, math.sin(a) * 0.135
        part("sphere", (x, y, 0.114), (0.25, 0.125, 0.022), "x", brass, rot=(0, 0, math.degrees(a)), seg=10)
        part("sphere", (x, y, 0.12), (0.165, 0.062, 0.02), "x", dark, rot=(0, 0, math.degrees(a)), seg=8)
    part("sphere", (0, 0, 0.116), (0.06, 0.06, 0.03), "x", brass, seg=6)
    for i, a in enumerate((0.5, 2.3, 3.9, 5.3)):          # rumput menyelip di kaki batu
        blades(math.cos(a) * 0.45, math.sin(a) * 0.45, 7, 0.1, leafmat("#79ad4c"), seed=i + 3, spread=0.05, width=0.03, steps=2)
    return None


def petals(c, lean, s, m, k):
    """Mahkota 5 kelopak, 2 segitiga per kelopak."""
    import bpy, bmesh
    from mathutils import Vector
    bm = bmesh.new(); o = Vector(c)
    for q in range(5):
        a = q * 1.2566 + k
        d = Vector((math.cos(a) + lean[0], math.sin(a) + lean[1], 0.35)); sd = Vector((-math.sin(a), math.cos(a), 0)) * 0.5
        v = [bm.verts.new(o), bm.verts.new(o + (d * 0.7 + sd) * s), bm.verts.new(o + d * s * 1.05), bm.verts.new(o + (d * 0.7 - sd) * s)]
        bm.faces.new(v)
    me = bpy.data.meshes.new("kelopak"); bm.to_mesh(me); bm.free()
    mo = bpy.data.objects.new("kelopak", me); bpy.context.scene.collection.objects.link(mo)
    me.materials.append(m); L._parts.append(mo)


def bunga(v):
    """Rumpun bunga liar rendah: 1 melati putih, 2 kembang sepatu merah-jambu, 3 kenikir kuning-oranye."""
    r = random.Random(v * 71)
    lf, lf2 = leafmat("#5a9a40"), leafmat("#7cb852")
    pal = [("#fbf8ee", "#f1e9d2"), ("#ee6f92", "#d8476f"), ("#ffc53a", "#ff9a34")][v - 1]
    cols = [tag(mat(c, rough=0.6), var=0.06, hi=0.12) for c in pal]
    core = tag(mat("#e8a82a" if v != 3 else "#8a4a1c", rough=0.7), var=0.05, hi=0.1)
    for k in range(4):
        cx, cy = r.uniform(-0.22, 0.22), r.uniform(-0.2, 0.2)
        it = []
        for i in range(8):
            a = i * 2.39996 + k
            it.append(((cx, cy, 0.015), (math.cos(a), math.sin(a), 0.75), 0.13 + r.uniform(0, 0.05), 0.055, 0.45))
        leaves(it, lf if k % 2 else lf2, fine=False)
        for i in range(4 if v != 1 else 6):
            x, y = cx + r.uniform(-0.1, 0.1), cy + r.uniform(-0.1, 0.1)
            z = 0.12 + r.uniform(0, 0.07); s = (0.042, 0.062, 0.052)[v - 1] * r.uniform(0.85, 1.2)
            tx, ty = r.uniform(-0.25, 0.25), r.uniform(-0.45, 0.05)
            m = cols[r.random() < 0.35]
            petals((x, y, z), (tx, ty), s, m, k)
            part("cone", (x, y, z + 0.012), (0.03, 0.03, 0.02), "x", core, seg=4)
    return (0.03, 0.22)


def kerikil(v):
    """Batu-batu kecil pipih di bibir jalur, sebagian berlumut."""
    r = random.Random(v * 19)
    for i in range(7 if v == 1 else 5):
        a = i * 2.39996 + v
        d = 0.05 + 0.055 * i
        s = r.uniform(0.09, 0.19) * (1.15 if i == 0 else 0.85)
        g = r.choice(["#a49a88", "#8f8778", "#b4a78f"])
        rock((math.cos(a) * d, math.sin(a) * d * 0.7, -0.01), (s, s * r.uniform(0.7, 0.95), s * 0.55), tag(mat(g, rough=0.9), moss="#66823c", var=0.12, hi=0.25), seed=v * 31 + i, tris=44)
    blades(0.12, 0.1, 8, 0.11, leafmat("#7db052"), seed=v, spread=0.05, width=0.03, steps=2)
    return None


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
    import adat
    if kind in adat.KINDS:      # landmark adat & gerbang desa
        return adat.build(kind)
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
    if kind in ("rumah", "reruntuhan", "stupa", "batu_api", "lentera"):
        r = legacy(kind)
        r["wind"] = None
        return r
    wind = globals()[kind](v)
    ob = group("prop")
    tgt = {"pohon": (0, 0, 0.8), "pohon2": (0, 0, 1.1), "palem": (0, 0, 1.0), "bambu": (0, 0, 1.0)}.get(kind, (0, 0, 0.2))
    dist = {"pohon": 3.2, "pohon2": 4.2, "palem": 3.8, "bambu": 3.8, "pohon_mati": 2.8}.get(kind, 1.8)
    return dict(static=True, objs=[ob], angles=(30, 210), target=tgt, dist=dist, wind=wind)
