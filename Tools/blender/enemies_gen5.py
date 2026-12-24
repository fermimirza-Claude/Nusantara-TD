"""Delapan musuh daerah (gen-5), masing-masing membawa satu perilaku baru di game:
bunian (menghilang), antu_banyu (kebal lambat/pingsan), aul (mengamuk), kemamang (meledak saat mati),
celuluk (mempercepat kawan), kuyang (jatuh ke tanah saat terluka), longga (hentakan), murid_suanggi (memanggil api).
Dipanggil lewat batch.py: enemy_<id>."""
from ntd_lib import *


def _ret(name, P, attack, gait, extra=None, bones=(), shots=None, target=(0, 0, 0.5), dist=2.4):
    mesh = join(name)
    R = humanoid_rig(mesh, P, extra=bones)
    humanoid_anims(R, P, attack=attack, gait=gait, extra=extra or {})
    return dict(mesh=mesh, rig=R, shots=shots or [("idle", 14, 25), ("walk", 6, 70), ("attack", 8, 30), ("die", 24, 40)], target=target, dist=dist)


def _in(P, k):
    """Titik wajah digeser ke dalam k x jari-jari kepala: mata lebar tetap menempel di pipi yang melengkung."""
    x, y, z = P["face"]
    return dict(P, face=(x, y - k * P["headR"], z))


def _core(P, z0, z1):
    s, sx, shZ = P["s"], P["sx"], P["shZ"]
    return lambda c, b: (b in ("hips", "spine", "head") or (b.startswith("arm") and abs(c.x) < sx - 0.012 * s)) and z0 < c.z < z1


def bunian():
    """Orang Bunian: makhluk halus rimba Minangkabau. Jangkung, pucat kehijauan, berkerudung kabut, tanpa lekuk bibir atas."""
    skin, robe, robe2 = mat("#cfe6d2", rough=0.55), mat("#2f6f62", rough=0.85), mat("#8fd6b8", rough=0.8)
    hair, gold, eye = mat("#e9efe2", rough=0.6), mat("#d9b95a", rough=0.4, metal=0.5), mat("#8affd0", glow=3.0)
    P = humanoid(skin, girth=0.78, head=0.98, arm=1.05, leg=1.12, tris=2000, muscle=0.15, legs_skin=robe)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ = P["hy"], P["headZ"], P["shZ"], P["hipZ"]
    face(_in(P, 0.08), eye, es=1.1, spread=0.92)
    shell(P["body"], _core(P, hipZ - 0.05 * s, shZ + 0.04 * s), robe, 0.012 * s, name="baju", cuts=[((0, 0, hipZ - 0.05 * s), (0, 0, 1)), ((0, 0, shZ + 0.04 * s), (0, 0, 1))])
    lathe((0, 0), [(0.13 * s, hipZ + 0.06 * s), (0.17 * s, hipZ - 0.12 * s), (0.22 * s, 0.14 * s), (0.26 * s, 0.03 * s)], "hips", robe, folds=9, amp=0.10, seg=36, ry=0.85, name="jubah")
    lathe((0, 0), [(0.225 * s, 0.13 * s), (0.255 * s, 0.05 * s)], "hips", robe2, folds=9, amp=0.10, seg=36, ry=0.86, name="pinggir")
    for sfx, sd in ((".R", 1), (".L", -1)):
        hx, hy_, hz = P["hand"]
        ex, ey, ez = P["elbow"]
        lathe((sd * (ex + hx) / 2, (ey + hy_) / 2), [(0.045 * s, ez), (0.065 * s, (ez + hz) / 2), (0.085 * s, hz + 0.03 * s)], "forearm" + sfx, robe, folds=5, amp=0.12, seg=18, name="lengan")
    # rambut perak panjang + tudung daun
    blob([("head", (0, hy - 0.005 * s, hZ + 0.035 * s), (0.25 * s, 0.24 * s, 0.22 * s), (0, 0, 0))]
         + seg("rambut", (0, hy - 0.08 * s, hZ), (0, hy - 0.13 * s, hipZ - 0.05 * s), 0.09 * s, 0.05 * s)
         + seg("head", (0.095 * s, hy + 0.05 * s, hZ + 0.02 * s), (0.1 * s, hy + 0.07 * s, shZ - 0.08 * s), 0.028 * s, 0.018 * s)
         + seg("head", (-0.095 * s, hy + 0.05 * s, hZ + 0.02 * s), (-0.1 * s, hy + 0.07 * s, shZ - 0.08 * s), 0.028 * s, 0.018 * s), hair, tris=1000, name="rambut")
    for i in range(7):
        a = PI * (0.08 + 0.84 * i / 6)
        part("sphere", (math.cos(a) * 0.115 * s, hy + 0.03 * s + math.sin(a) * 0.1 * s, hZ + 0.095 * s), (0.05 * s, 0.018 * s, 0.095 * s), "head", robe2 if i % 2 else gold, rot=(-18, 0, math.degrees(a) - 90), seg=8)
    mirror("cone", (0.112 * s, hy + 0.0 * s, hZ + 0.03 * s), (0.03 * s, 0.02 * s, 0.11 * s), "head", skin, rot=(0, 38, 0), sided=False, seg=6)   # telinga runcing
    band(P["body"], hipZ + 0.04 * s, hipZ + 0.07 * s, gold, 0.018 * s)
    kawung((0, hy + 0.105 * s, shZ - 0.07 * s), 0.05 * s, "spine", eye)
    return _ret("Bunian", P, "cast", "float", bones=[("rambut", (0, hy - 0.08 * s, hZ), (0, hy - 0.13 * s, hipZ), "head")],
                extra={"walk": {"rambut": sway(14, n=7, frames=24, base=(-14, 0, 0))}, "idle": {"rambut": sway(6, n=9, frames=40, axis=1)}}, target=(0, 0, 0.55))


def antu_banyu():
    """Antu Banyu: penunggu Sungai Musi. Kulit licin biru kehijauan, rambut gulma basah, tangan berselaput, badan bungkuk."""
    skin, belly = mat("#3f7f86", rough=0.25), mat("#9fd0c0", rough=0.3)
    weed, weed2, shell_m = mat("#1f4a2c", rough=0.5), mat("#4f8a3a", rough=0.55), mat("#c9a878", rough=0.5)
    eye, mouth, fang, web = mat("#f2ff5a", glow=2.8), mat("#0f2024"), mat("#eaf2e2", rough=0.3), mat("#5fb0a8", rough=0.3)
    P = humanoid(skin, girth=1.2, belly=0.3, head=1.2, hunch=0.6, arm=1.25, leg=0.88, tris=2300, muscle=0.5, claws=fang)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    face(_in(P, 0.16), eye, es=1.55, spread=1.12, lift=0.12)
    part("sphere", (0, fy - 0.2 * hr, fz - 0.42 * hr), (1.2 * hr, 0.42 * hr, 0.24 * hr), "head", mouth, seg=14)   # mulut lebar seperti ikan
    for i in range(7):
        x = (-0.45 + 0.15 * i) * hr
        part("cone", (x, fy - 0.02 * hr - abs(x) * 0.35, fz - 0.36 * hr), (0.07 * hr, 0.06 * hr, 0.2 * hr), "head", fang, rot=(180, 0, 0), seg=5)
    part("sphere", (0, hy * 0.6 + 0.075 * s, hipZ + 0.14 * s), (0.24 * s, 0.14 * s, 0.28 * s), "spine", belly, seg=16)
    # sirip kepala, punggung, lengan
    for i in range(6):
        part("cone", (0, hy - 0.095 * s - 0.012 * s * i, shZ + 0.03 * s - 0.07 * s * i), (0.022 * s, 0.09 * s, 0.13 * s - 0.01 * s * i), "spine", web, rot=(-65, 0, 0), seg=6)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        for k in range(3):
            part("cone", (sd * 0.1 * s * 1.15, hy - 0.01 * s, hZ + (0.03 - 0.045 * k) * s), (0.02 * s, 0.07 * s, 0.12 * s), "head", web, rot=(0, sd * (60 + 25 * k), 0), seg=6)   # insang
        hx, hy_, hz = P["hand"]
        part("cone", (sd * (P["elbow"][0] + 0.03 * s), P["elbow"][1] - 0.03 * s, P["elbow"][2] - 0.02 * s), (0.02 * s, 0.08 * s, 0.15 * s), "forearm" + sfx, web, rot=(40, sd * 25, 0), seg=6)
        part("sphere", (sd * hx, hy_ + 0.012 * s, hz - 0.05 * s), (0.02 * s, 0.1 * s, 0.075 * s), "forearm" + sfx, web, seg=10)
    # rambut gulma basah menjuntai + rok gulma + cangkang
    el = [("head", (0, hy - 0.01 * s, hZ + 0.05 * s), (0.27 * s, 0.26 * s, 0.17 * s), (0, 0, 0))]
    for i in range(7):
        a = PI * (1.05 + 0.9 * i / 6)
        x, y = math.cos(a) * 0.115 * s, hy + math.sin(a) * 0.1 * s
        el += seg("head", (x, y, hZ + 0.03 * s), (x * 1.25, y - 0.02 * s, shZ - (0.05 + 0.05 * (i % 2)) * s), 0.034 * s, 0.018 * s)
    for x in (-0.08, -0.03, 0.03, 0.08):   # poni gulma menempel di dahi
        el += seg("head", (x * s, hy + 0.05 * s, hZ + 0.115 * s), (x * 1.15 * s, hy + 0.125 * s - abs(x) * 0.35 * s, hZ + 0.045 * s), 0.03 * s, 0.014 * s)
    blob(el, weed, tris=1200, name="gulma")
    for i in range(14):
        a = 2 * PI * i / 14
        part("capsule", (math.cos(a) * 0.15 * s, math.sin(a) * 0.125 * s, hipZ - (0.1 + 0.025 * (i % 3)) * s), (0.045 * s, 0.025 * s, 0.24 * s), "hips", weed2 if i % 2 else weed, rot=(math.sin(a) * -12, math.cos(a) * 12, math.degrees(a) - 90), seg=8)
    for i in range(4):
        part("sphere", ((-0.09 + 0.06 * i) * s, hy + 0.1 * s, shZ - (0.02 + 0.025 * (1 - abs(1.5 - i) / 1.5)) * s), (0.036 * s, 0.022 * s, 0.032 * s), "spine", shell_m, seg=8)
    return _ret("AntuBanyu", P, "melee", "heavy", dist=2.6)


def aul():
    """Aul: siluman Sunda berbadan manusia berkepala anjing hutan, kepalanya menghadap ke belakang dalam cerita (di sini menoleh miring)."""
    fur_m, fur2, pale = mat("#5a5048", rough=0.95), mat("#2e2824", rough=0.95), mat("#b0a088", rough=0.95)
    for m in (fur_m, fur2, pale):
        m["kind"] = "fur"
    nose, fang, cloth = mat("#14100e", rough=0.3), mat("#f2ead2", rough=0.3), mat("#6a2a22", rough=0.9)
    eye, mouth = mat("#ffb02a", glow=3.2), mat("#5a1416", rough=0.4)
    P = humanoid(fur_m, girth=1.12, head=1.05, hunch=0.75, arm=1.25, leg=0.95, tris=2300, muscle=1.0, claws=fang)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    # moncong panjang bergigi
    blob([("head", (0, fy + 0.03 * s, fz - 0.02 * s), (0.13 * s, 0.17 * s, 0.09 * s), (0, 0, 0)), ("head", (0, fy + 0.1 * s, fz - 0.02 * s), (0.085 * s, 0.1 * s, 0.065 * s), (0, 0, 0))], fur_m, tris=500, name="moncong")
    part("sphere", (0, fy + 0.02 * s, fz - 0.085 * s), (0.085 * s, 0.17 * s, 0.035 * s), "head", mouth, rot=(18, 0, 0), seg=12)
    part("sphere", (0, fy + 0.01 * s, fz - 0.11 * s), (0.09 * s, 0.17 * s, 0.04 * s), "head", pale, rot=(20, 0, 0), seg=12)
    part("sphere", (0, fy + 0.148 * s, fz + 0.0 * s), (0.042 * s, 0.032 * s, 0.032 * s), "head", nose, seg=10)
    for sd in (1, -1):
        for k in range(4):
            part("cone", (sd * (0.026 + 0.004 * k) * s, fy + (0.11 - 0.03 * k) * s, fz - 0.052 * s), (0.013 * s, 0.013 * s, (0.05 if k == 0 else 0.028) * s), "head", fang, rot=(180, 0, 0), seg=5)
        part("cone", (sd * 0.075 * s, hy - 0.005 * s, hZ + 0.12 * s), (0.065 * s, 0.035 * s, 0.15 * s), "head", fur2, rot=(12, sd * 16, 0), seg=8)
        part("cone", (sd * 0.075 * s, hy + 0.01 * s, hZ + 0.11 * s), (0.036 * s, 0.02 * s, 0.1 * s), "head", mouth, rot=(12, sd * 16, 0), seg=8)
    face(_in(P, 0.1), eye, es=1.2, spread=0.95, lift=0.2, brow=fur2)
    body = P["body"]
    front = lambda c, n: not (c.y > hy + 0.03 * s and abs(c.x) < 0.07 * s and c.z < shZ - 0.03 * s)
    fur(body, "spine", fur2, n=150, length=0.1 * s, width=0.032 * s, zmin=hipZ + 0.12 * s, zmax=shZ + 0.06 * s, seed=3, pred=front)
    fur(body, "spine", pale, n=34, length=0.08 * s, width=0.026 * s, zmin=hipZ + 0.14 * s, zmax=shZ, seed=8, pred=lambda c, n: not front(c, n))
    for sfx, sd in ((".R", 1), (".L", -1)):
        fur(body, "forearm" + sfx, fur2, n=26, length=0.07 * s, width=0.024 * s, zmin=P["hand"][2] + 0.05 * s, zmax=P["elbow"][2], seed=11 + sd, pred=lambda c, n, sd=sd: c.x * sd > sx)
        fur(body, "shin" + sfx, fur2, n=18, length=0.06 * s, width=0.024 * s, zmin=0.1 * s, zmax=hipZ * 0.5, seed=21 + sd, pred=lambda c, n, sd=sd: c.x * sd > 0)
    for i in range(9):   # surai tegak di tengkuk
        t = i / 8
        part("cone", (0, hy - (0.05 + 0.055 * t) * s, hZ + (0.1 - 0.25 * t) * s), (0.05 * s, 0.06 * s, 0.14 * s), "head" if t < 0.5 else "spine", fur2, rot=(-45 - 40 * t, 0, 0), seg=6)
    lathe((0, 0), [(0.145 * s, hipZ + 0.07 * s), (0.165 * s, hipZ - 0.05 * s), (0.18 * s, hipZ - 0.15 * s)], "hips", cloth, folds=7, amp=0.14, seg=28, ry=0.82, name="kain")
    blob(seg("ekor", (0, -0.09 * s, hipZ), (0, -0.33 * s, hipZ + 0.02 * s), 0.05 * s, 0.035 * s), fur2, tris=260, name="ekor")
    return _ret("Aul", P, "melee", "sneak", bones=[("ekor", (0, -0.09 * s, hipZ), (0, -0.33 * s, hipZ + 0.02 * s), "hips")],
                extra={"walk": {"ekor": sway(20, n=7, frames=24, axis=2)}, "idle": {"ekor": sway(12, n=9, frames=40, axis=2)},
                       "attack": {"arm.L": [(0, (0, 0, 0), None), (9, (140, 0, -25), None), (12, (20, 0, 30), None), (16, (0, 0, 0), None)]}}, dist=2.5)


def kemamang():
    """Kemamang: hantu api Jawa. Tengkorak hangus berjalan, dada retak berisi bara, kepala menyala besar."""
    char, char2 = mat("#2a201c", rough=0.9), mat("#4a342a", rough=0.9)
    ember, eye = mat("#ff7a1a", glow=3.2), mat("#fff2a0", glow=4.0)
    f1, f2 = flame_mat(1, 0.62, 1.30), flame_mat(2, 0.70, 1.15)
    P = humanoid(char, girth=0.82, head=1.25, hunch=0.35, arm=1.15, tris=2000, muscle=1.4)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    mirror("sphere", (0.38 * hr, fy - 0.16 * hr, fz + 0.1 * hr), (0.46 * hr, 0.2 * hr, 0.42 * hr), "head", mat("#7a2408", glow=0.8), sided=False, seg=12)
    mirror("sphere", (0.37 * hr, fy - 0.06 * hr, fz + 0.1 * hr), (0.28 * hr, 0.14 * hr, 0.26 * hr), "head", eye, sided=False, seg=10)
    part("sphere", (0, fy - 0.06 * hr, fz - 0.48 * hr), (0.85 * hr, 0.2 * hr, 0.34 * hr), "head", ember, seg=12)
    for i in range(6):
        x = (-0.32 + 0.128 * i) * hr
        part("box", (x, fy + 0.02 * hr, fz - (0.34 if i % 2 else 0.62) * hr), (0.09 * hr, 0.07 * hr, 0.2 * hr), "head", char2)
    # bara di dada: bola pijar di balik tulang rusuk
    part("sphere", (0, hy + 0.035 * s, shZ - 0.12 * s), (0.17 * s, 0.13 * s, 0.2 * s), "spine", ember, seg=14)
    for k in range(4):
        z = shZ - (0.05 + 0.048 * k) * s
        for sd in (1, -1):
            tube([(0, hy + 0.115 * s, z), (sd * 0.07 * s, hy + 0.1 * s, z + 0.008 * s), (sd * 0.115 * s, hy + 0.04 * s, z + 0.012 * s), (sd * 0.105 * s, hy - 0.04 * s, z)], 0.011 * s, "spine", char2, res=4, name="rusuk")
    # mahkota api
    for i in range(9):
        a = 2 * PI * i / 9
        b = "api%d" % (i % 3)
        part("cone", (math.cos(a) * 0.075 * s, hy + math.sin(a) * 0.07 * s, hZ + 0.15 * s), (0.1 * s, 0.09 * s, (0.26 + 0.07 * (i % 2)) * s), b, f1, rot=(-14 + 16 * math.sin(a), 16 * math.cos(a), 0), seg=8)
    for i in range(4):
        a = 2 * PI * i / 4 + 0.5
        part("cone", (math.cos(a) * 0.04 * s, hy + math.sin(a) * 0.035 * s, hZ + 0.2 * s), (0.08 * s, 0.07 * s, 0.28 * s), "api%d" % (i % 3), f2, rot=(-8, 0, 0), seg=8)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        hx, hy_, hz = P["hand"]
        part("sphere", (sd * hx, hy_, hz - 0.02 * s), (0.07 * s, 0.08 * s, 0.08 * s), "forearm" + sfx, ember, seg=10)
        part("cone", (sd * (sx + 0.02 * s), hy - 0.02 * s, shZ + 0.05 * s), (0.08 * s, 0.07 * s, 0.15 * s), "arm" + sfx, f2, rot=(-20, sd * 20, 0), seg=8)
    lathe((0, 0), [(0.12 * s, hipZ + 0.05 * s), (0.14 * s, hipZ - 0.05 * s), (0.155 * s, hipZ - 0.14 * s)], "hips", char2, folds=6, amp=0.2, seg=24, ry=0.82, name="kain")
    B = [("api0", (0, hy, hZ + 0.08 * s), (0, hy - 0.04 * s, hZ + 0.4 * s), "head"), ("api1", (0.03 * s, hy, hZ + 0.08 * s), (0.04 * s, hy - 0.04 * s, hZ + 0.38 * s), "head"), ("api2", (-0.03 * s, hy, hZ + 0.08 * s), (-0.04 * s, hy - 0.04 * s, hZ + 0.38 * s), "head")]
    fl = lambda F, k: {"api0": flick(F, seed=k), "api1": flick(F, seed=k + 1), "api2": flick(F, seed=k + 2)}
    return _ret("Kemamang", P, "melee", "walk", bones=B, extra={"walk": fl(24, 1), "idle": fl(40, 4)}, target=(0, 0, 0.6), dist=2.6)


def celuluk():
    """Celuluk: perwujudan leyak Bali yang menari mengejek. Tubuh gempal, wajah bergigi besar, rambut hanya di sisi kepala, kain poleng."""
    skin, skin2 = mat("#d07a4a", rough=0.65), mat("#a2502e", rough=0.7)
    white, iris, mouth, tooth = mat("#f6f0e2", rough=0.35), mat("#2ad8ff", glow=2.2), mat("#7a1a1e", rough=0.4), mat("#fff6de", rough=0.3)
    hair, gold, red = mat("#1c1614", rough=0.6), mat("#e8b83a", rough=0.3, metal=0.7), mat("#c8302a", rough=0.7)
    pw, pb = mat("#efe9da", rough=0.85), mat("#1e1c1e", rough=0.85)
    P = humanoid(skin, girth=1.22, belly=0.5, head=1.45, hunch=0.2, arm=1.0, leg=0.82, tris=2300, muscle=0.3, claws=tooth)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    face(_in(P, 0.1), iris, white=white, brow=hair, es=1.35, spread=0.95, lift=0.12)
    part("sphere", (0, fy + 0.02 * hr, fz - 0.02 * hr), (0.36 * hr, 0.34 * hr, 0.3 * hr), "head", skin2, seg=12)
    part("sphere", (0, fy - 0.1 * hr, fz - 0.44 * hr), (1.2 * hr, 0.32 * hr, 0.42 * hr), "head", mouth, seg=14)
    for i in range(6):   # gigi besar rapat
        x = (-0.4 + 0.16 * i) * hr
        part("box", (x, fy + (0.05 - abs(x / hr) * 0.22) * hr, fz - 0.33 * hr), (0.15 * hr, 0.08 * hr, 0.2 * hr), "head", tooth)
    mirror("cone", (0.46 * hr, fy - 0.16 * hr, fz - 0.24 * hr), (0.14 * hr, 0.12 * hr, 0.42 * hr), "head", tooth, rot=(-8, 22, 0), sided=False, seg=7)
    # rambut hanya di kedua sisi
    for sd in (1, -1):
        blob([("head", (sd * 0.125 * s, hy - 0.01 * s, hZ + 0.03 * s), (0.12 * s, 0.2 * s, 0.17 * s), (0, 0, 0))]
             + seg("rbt.R" if sd > 0 else "rbt.L", (sd * 0.15 * s, hy - 0.02 * s, hZ), (sd * 0.2 * s, hy - 0.03 * s, shZ - 0.12 * s), 0.055 * s, 0.03 * s), hair, tris=420, name="rambut")
        part("sphere", (sd * 0.145 * s, hy + 0.03 * s, hZ - 0.045 * s), (0.05 * s, 0.05 * s, 0.05 * s), "head", gold, seg=10)   # sumping
        part("sphere", (sd * 0.15 * s, hy + 0.05 * s, hZ + 0.0 * s), (0.055 * s, 0.03 * s, 0.055 * s), "head", red, seg=8)
    # kain poleng: lapisan kotak hitam-putih
    n = 16
    for r_ in range(4):
        for k in range(n):
            a = 2 * PI * k / n
            rr = (0.215 + 0.012 * r_) * s
            part("box", (math.cos(a) * rr, math.sin(a) * rr * 0.86, hipZ + (0.045 - 0.062 * r_) * s), (0.03 * s, rr * 0.41, 0.064 * s), "hips", pw if (k + r_) % 2 else pb, rot=(0, 0, math.degrees(a)))
    part("cyl", (0, 0.0, hipZ + 0.085 * s), (0.44 * s, 0.39 * s, 0.035 * s), "hips", gold, seg=24)
    part("cone", (0, 0.2 * s, hipZ - 0.07 * s), (0.11 * s, 0.03 * s, 0.26 * s), "hips", red, rot=(180, 0, 0), seg=8)
    lathe((0, hy * 0.8), [(0.085 * s, shZ + 0.03 * s), (0.15 * s, shZ - 0.0 * s), (0.185 * s, shZ - 0.06 * s)], "spine", gold, folds=12, amp=0.06, seg=36, ry=0.75, name="badong")
    lathe((0, hy * 0.8), [(0.17 * s, shZ - 0.035 * s), (0.2 * s, shZ - 0.085 * s)], "spine", red, folds=12, amp=0.06, seg=36, ry=0.75, name="badong2")
    for sfx, sd in ((".R", 1), (".L", -1)):
        hx, hy_, hz = P["hand"]
        part("cyl", (sd * (hx - 0.004 * s), hy_ - 0.004 * s, hz + 0.055 * s), (0.085 * s, 0.085 * s, 0.03 * s), "forearm" + sfx, gold, seg=14)
    dance = {"arm.R": sway(26, n=7, frames=24, base=(70, 0, 30)), "arm.L": sway(26, n=7, frames=24, phase=PI, base=(70, 0, -30)), "forearm.R": sway(22, n=7, frames=24, base=(60, 0, 0)), "forearm.L": sway(22, n=7, frames=24, phase=PI, base=(60, 0, 0)), "spine": sway(9, n=7, frames=24, axis=1),
             "rbt.R": sway(12, n=7, frames=24, axis=1), "rbt.L": sway(12, n=7, frames=24, axis=1)}
    return _ret("Celuluk", P, "cast", "walk", extra={"walk": dance}, bones=[("rbt.R", (0.15 * s, hy - 0.02 * s, hZ), (0.2 * s, hy - 0.03 * s, shZ - 0.12 * s), "head")], dist=2.5)


def kuyang():
    """Kuyang: kepala perempuan terbang Kalimantan, rambut panjang berkibar, untaian cahaya jingga di bawah leher (tidak gore)."""
    skin, lip, hair = mat("#e6cdb4", rough=0.6), mat("#a8323a", rough=0.4), mat("#17130f", rough=0.45)
    white, eye, fang = mat("#f4ecec", rough=0.35), mat("#ff4a2a", glow=3.0), mat("#fff6e0", rough=0.3)
    g1, g2, gold = flame_mat(1, 0.62, 0.18), flame_mat(2, 0.58, 0.05), mat("#e0b33a", rough=0.35, metal=0.6)
    _head_mesh = __import__("ntd_lib")._head_mesh
    cz = 0.8
    TT = ((0.055, 0.02, 0.34), (-0.055, 0.01, 0.4), (0.0, -0.05, 0.5), (0.015, 0.05, 0.28), (0.03, -0.04, 0.44), (-0.035, 0.045, 0.32), (0.0, 0.0, 0.54))
    _head_mesh((0, 0.02, cz), 0.15, 0.165, 0.19, skin)
    part("cyl", (0, 0.0, cz - 0.19), (0.13, 0.13, 0.12), "head", skin, seg=16)
    part("cyl", (0, 0.0, cz - 0.24), (0.17, 0.17, 0.03), "head", gold, seg=20)
    P = dict(s=1.0, headR=0.16, face=(0, 0.02 + 0.165, cz))
    face(P, eye, white=white, brow=hair, es=1.0, spread=1.0)
    part("sphere", (0, 0.168, cz - 0.075), (0.085, 0.04, 0.04), "head", lip, seg=12)
    mirror("cone", (0.026, 0.182, cz - 0.1), (0.014, 0.014, 0.05), "head", fang, rot=(180, 0, 0), sided=False, seg=6)
    # rambut: tudung + helai panjang berkibar
    blob([("head", (0, -0.025, cz + 0.05), (0.37, 0.34, 0.32), (0, 0, 0)), ("head", (0, 0.09, cz + 0.13), (0.27, 0.14, 0.09), (0, 0, 0))]
         + seg("r0", (0, -0.12, cz), (0, -0.42, cz - 0.36), 0.12, 0.05)
         + seg("r1", (0.12, -0.08, cz), (0.24, -0.34, cz - 0.42), 0.08, 0.035)
         + seg("r2", (-0.12, -0.08, cz), (-0.24, -0.34, cz - 0.42), 0.08, 0.035)
         + seg("head", (0.145, 0.06, cz + 0.03), (0.165, 0.09, cz - 0.22), 0.035, 0.02)
         + seg("head", (-0.145, 0.06, cz + 0.03), (-0.165, 0.09, cz - 0.22), 0.035, 0.02), hair, tris=1500, name="rambut")
    part("sphere", (0.13, 0.05, cz + 0.13), (0.09, 0.06, 0.09), "head", mat("#f2b0c8", rough=0.7), seg=10)   # bunga di rambut
    for i, (x, y, L) in enumerate(TT):
        b = "t%d" % i
        blob(seg(b, (x, y, cz - 0.22), (x * 2.2, y * 2.0, cz - 0.23 - L), 0.023, 0.012), g1 if i % 2 else g2, tris=150, name=b)
        part("sphere", (x * 2.2, y * 2.0, cz - 0.23 - L), (0.045, 0.045, 0.06), b, g1, seg=8)
    mesh = join("Kuyang")
    R = rig([("root", (0, 0, 0), (0, 0, 0.1), None), ("head", (0, 0, cz - 0.2), (0, 0, cz + 0.2), "root"),
             ("r0", (0, -0.12, cz), (0, -0.42, cz - 0.36), "head"), ("r1", (0.12, -0.08, cz), (0.24, -0.34, cz - 0.42), "head"), ("r2", (-0.12, -0.08, cz), (-0.24, -0.34, cz - 0.42), "head")]
            + [("t%d" % i, (x, y, cz - 0.23), (x * 2.2, y * 2.0, cz - 0.23 - L), "head") for i, (x, y, L) in enumerate(TT)], mesh)
    trail = lambda F, base, amp: {**{"r%d" % i: sway(amp, n=7, frames=F, phase=i * 1.3, base=(base, 0, 0)) for i in range(3)}, **{"t%d" % i: sway(amp + 6, n=7, frames=F, phase=i * 1.2, base=(base, 0, 0)) for i in range(7)}}
    anim(R, "walk", 30, {"root": [(0, (0, 0, 0), (0, 0, 0)), (8, (0, 0, 0), (0, 0, 0.06)), (15, (0, 0, 0), (0, 0, 0)), (23, (0, 0, 0), (0, 0, 0.06)), (30, (0, 0, 0), (0, 0, 0))], "head": sway(6, n=7, frames=30, axis=2, base=(-10, 0, 0)), **trail(30, -28, 10)})
    anim(R, "idle", 40, {"root": [(0, (0, 0, 0), (0, 0, 0)), (20, (0, 0, 0), (0, 0, 0.05)), (40, (0, 0, 0), (0, 0, 0))], "head": sway(16, n=9, frames=40, axis=2), **trail(40, -4, 9)})
    anim(R, "attack", 14, {"root": [(0, (0, 0, 0), (0, 0, 0)), (5, (0, 0, 0), (0, -0.07, 0.05)), (8, (0, 0, 0), (0, 0.2, -0.05)), (14, (0, 0, 0), (0, 0, 0))], "head": [(0, (-8, 0, 0), None), (5, (16, 0, 0), None), (8, (-28, 0, 0), None), (14, (-8, 0, 0), None)]}, loop=False)
    anim(R, "die", 22, {"root": [(0, (0, 0, 0), (0, 0, 0)), (6, (-20, 0, 15), (0, 0, 0.08)), (16, (70, 0, 40), (0, 0, -0.35)), (22, (85, 0, 45), (0, 0, -0.5), 0.6)], **{"t%d" % i: [(0, (0, 0, 0), None), (22, (60, 0, 0), None, 0.2)] for i in range(7)}}, loop=False)
    return dict(mesh=mesh, rig=R, shots=[("idle", 6, 20), ("walk", 8, 60), ("attack", 8, 30), ("die", 14, 40)], target=(0, -0.05, 0.6), dist=2.4)


def longga():
    """Longga: raksasa jangkung Sulawesi. Kaki sangat panjang & besar, kulit pucat berlumut, sarung tenun, kalung batu."""
    skin, moss = mat("#b8ab98", rough=0.8), mat("#5f7a42", rough=0.95)
    hair, cloth, cloth2 = mat("#2a2420", rough=0.8), mat("#7a2430", rough=0.85), mat("#e0b050", rough=0.7)
    stone, eye, mouth, tooth = mat("#7f7f7c", rough=0.9), mat("#ffd23a", glow=2.6), mat("#2a100e"), mat("#e8dcc0", rough=0.4)
    P = humanoid(skin, girth=1.12, head=0.85, hunch=0.45, arm=1.5, leg=1.35, tris=2500, muscle=1.3)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx, lx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"], P["legx"]
    face(P, eye, mouth=mouth, brow=hair, es=1.1, spread=1.0)
    part("sphere", (0, fy + 0.02 * hr, fz - 0.05 * hr), (0.34 * hr, 0.42 * hr, 0.42 * hr), "head", skin, seg=10)
    mirror("cone", (0.24 * hr, fy, fz - 0.4 * hr), (0.12 * hr, 0.12 * hr, 0.34 * hr), "head", tooth, sided=False, seg=6)
    blob([("head", (0, hy - 0.02 * s, hZ + 0.035 * s), (0.215 * s, 0.21 * s, 0.17 * s), (0, 0, 0))]
         + seg("head", (0, hy - 0.07 * s, hZ), (0, hy - 0.12 * s, shZ - 0.1 * s), 0.06 * s, 0.035 * s), hair, tris=600, name="rambut")
    for i in range(5):   # janggut lumut
        part("cone", ((-0.04 + 0.02 * i) * s, fy - 0.025 * s, fz - (0.115 + 0.012 * (2 - abs(2 - i))) * s), (0.03 * s, 0.025 * s, 0.11 * s), "head", moss, rot=(168, 0, 0), seg=6)
    lathe((0, 0), [(0.135 * s, hipZ + 0.08 * s), (0.165 * s, hipZ - 0.03 * s), (0.185 * s, hipZ - 0.2 * s)], "hips", cloth, folds=6, amp=0.10, seg=30, ry=0.85, name="sarung")
    for k in range(3):
        z = hipZ - (0.03 + 0.06 * k) * s
        lathe((0, 0), [((0.17 + 0.0065 * k) * s, z), ((0.172 + 0.0068 * k) * s, z - 0.016 * s)], "hips", cloth2, folds=6, amp=0.10, seg=30, ry=0.86, name="tenun", full=False)
    for sfx, sd in ((".R", 1), (".L", -1)):
        foot("shin" + sfx, (sd * lx * 1.05, 0.02 * s, 0.0), 1.85 * s, skin, claws=stone, sd=sd)      # telapak raksasa, khas ceritanya
        part("cyl", (sd * lx * 0.95, 0.0, 0.12 * s), (0.13 * s, 0.13 * s, 0.04 * s), "shin" + sfx, stone, seg=12)
        part("sphere", (sd * (sx + 0.03 * s), hy - 0.015 * s, shZ + 0.02 * s), (0.13 * s, 0.13 * s, 0.07 * s), "arm" + sfx, moss, seg=10)
        part("sphere", (sd * P["knee"][0], 0.05 * s, P["knee"][2] + 0.02 * s), (0.08 * s, 0.05 * s, 0.09 * s), "shin" + sfx, moss, seg=8)
    for i in range(7):
        a = PI * (0.12 + 0.76 * i / 6)
        part("sphere", (math.cos(a) * 0.12 * s, hy + math.sin(a) * 0.1 * s, shZ - (0.0 + 0.06 * math.sin(a)) * s), (0.05 * s, 0.04 * s, 0.045 * s), "spine", stone, seg=7, smooth=False)
    return _ret("Longga", P, "smash", "heavy", target=(0, 0, 0.62), dist=3.0)


def murid_suanggi():
    """Murid Suanggi: penyihir muda dari timur, bertopeng tengkorak burung, jubah ijuk, tongkat berapi biru."""
    skin, straw, straw2 = mat("#5a3a28", rough=0.75), mat("#b08a4e", rough=0.95), mat("#6e4e2a", rough=0.95)
    bone_, red, wood = mat("#eae0c6", rough=0.5), mat("#a82a22", rough=0.7), mat("#4e3220", rough=0.8)
    eye, paint = mat("#5affc8", glow=3.2), mat("#f0ead8", rough=0.8)
    f1, feather = mat("#4affd0", glow=2.6), mat("#1e2430", rough=0.6)
    P = humanoid(skin, girth=0.92, head=1.05, hunch=0.45, arm=1.1, tris=2000, muscle=0.7)
    s, hr, (fx, fy, fz) = P["s"], P["headR"], P["face"]
    hy, hZ, shZ, hipZ, sx = P["hy"], P["headZ"], P["shZ"], P["hipZ"], P["sx"]
    # topeng tengkorak burung
    blob([("head", (0, fy - 0.03 * s, fz + 0.02 * s), (0.2 * s, 0.13 * s, 0.2 * s), (0, 0, 0)), ("head", (0, fy + 0.05 * s, fz - 0.03 * s), (0.09 * s, 0.13 * s, 0.075 * s), (0, 0, 0)),
          ("head", (0, fy + 0.12 * s, fz - 0.065 * s), (0.05 * s, 0.09 * s, 0.05 * s), (0, 0, 0))], bone_, tris=700, name="topeng")
    mirror("sphere", (0.05 * s, fy + 0.035 * s, fz + 0.03 * s), (0.058 * s, 0.04 * s, 0.06 * s), "head", mat("#120c0a"), sided=False, seg=12)
    mirror("sphere", (0.05 * s, fy + 0.055 * s, fz + 0.03 * s), (0.026 * s, 0.015 * s, 0.028 * s), "head", eye, sided=False, seg=8)
    for i in range(9):   # mahkota bulu kasuari
        a = PI * (0.02 + 0.96 * i / 8)
        part("sphere", (math.cos(a) * 0.12 * s, hy - 0.01 * s, hZ + (0.07 + 0.1 * math.sin(a)) * s), (0.045 * s, 0.016 * s, 0.2 * s), "head", feather if i % 2 else red, rot=(0, 90 - math.degrees(a), 0), seg=8)
    blob([("head", (0, hy - 0.02 * s, hZ + 0.02 * s), (0.23 * s, 0.22 * s, 0.22 * s), (0, 0, 0))], feather, tris=400, name="rambut")
    # jubah & rok ijuk: helai berlapis
    for lay, (r0, z0, ln, n, bn) in enumerate(((0.15, shZ - 0.03 * s, 0.2, 16, "spine"), (0.15, hipZ + 0.02 * s, 0.26, 18, "hips"))):
        for i in range(n):
            a = 2 * PI * i / n
            y = (hy if bn == "spine" else 0) + math.sin(a) * r0 * 0.85 * s
            part("cone", (math.cos(a) * r0 * s, y, z0 - ln * 0.42 * s), (0.055 * s, 0.03 * s, (ln + 0.04 * (i % 3)) * s), bn, straw if i % 2 else straw2, rot=(180 + math.sin(a) * 14, -math.cos(a) * 14, math.degrees(a) - 90), seg=6)
    part("cyl", (0, 0, hipZ + 0.06 * s), (0.3 * s, 0.25 * s, 0.04 * s), "hips", red, seg=20)
    for i in range(3):
        part("sphere", ((-0.05 + 0.05 * i) * s, hy + 0.13 * s, shZ - 0.06 * s), (0.034 * s, 0.03 * s, 0.045 * s), "spine", bone_, seg=8)
    for sfx, sd in ((".R", 1), (".L", -1)):
        for k in range(3):
            part("cyl", (sd * (P["elbow"][0] + 0.004 * s), P["elbow"][1] + 0.008 * s, P["elbow"][2] - (0.02 + 0.035 * k) * s), (0.075 * s, 0.075 * s, 0.012 * s), "forearm" + sfx, paint, seg=12)
    # tongkat berapi biru di tangan kanan
    hx, hy_, hz = P["hand"]
    tube([(hx, hy_ + 0.03 * s, 0.05 * s), (hx, hy_ + 0.035 * s, 0.5 * s), (hx + 0.012 * s, hy_ + 0.03 * s, 0.98 * s)], 0.017 * s, "forearm.R", wood, name="tongkat")
    part("sphere", (hx + 0.012 * s, hy_ + 0.03 * s, 1.03 * s), (0.1 * s, 0.1 * s, 0.1 * s), "forearm.R", bone_, seg=12)
    for i in range(5):
        a = 2 * PI * i / 5
        part("cone", (hx + 0.012 * s + math.cos(a) * 0.03 * s, hy_ + 0.03 * s + math.sin(a) * 0.03 * s, 1.13 * s), (0.055 * s, 0.055 * s, (0.15 + 0.04 * (i % 2)) * s), "forearm.R", f1, rot=(-12 * math.sin(a), 12 * math.cos(a), 0), seg=7)
    return _ret("MuridSuanggi", P, "cast", "sneak", target=(0, 0, 0.58), dist=2.7)


ALL = dict(bunian=bunian, antu_banyu=antu_banyu, aul=aul, kemamang=kemamang, celuluk=celuluk, kuyang=kuyang, longga=longga, murid_suanggi=murid_suanggi)


def build(key):
    return ALL[key]()
