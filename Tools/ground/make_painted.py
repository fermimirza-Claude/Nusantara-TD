"""Tekstur tanah bergaya lukisan (tileable, 1024): rumput rimbun, jalur batu bulat, jalur tanah padat, papan kayu.
Bentuk sengaja besar & rapi supaya tetap terbaca dari kamera TD (1 m ~ 80 px di layar), bukan noise foto.
Keluaran RGBA: alfa = tinggi (dipakai shader untuk campuran tepi jalur), plus normal map `_n`.
Pakai: python3 make_painted.py [folder keluaran]"""
import sys, os, math, random
import numpy as np, cv2, cairocffi as cairo

N = 1024
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../Assets/NusantaraTD/Resources/GroundTiles")


def noise(seed, cells, octaves=4, n=N):
    """Noise nilai yang menyambung di tepi (0..1)."""
    r = np.random.RandomState(seed)
    out = np.zeros((n, n), np.float32); amp, tot = 1.0, 0.0
    for o in range(octaves):
        c = cells * 2 ** o
        g = r.rand(c, c).astype(np.float32)
        p = np.pad(g, 3, mode="wrap")
        k = n // c
        big = cv2.resize(p, ((c + 6) * k,) * 2, interpolation=cv2.INTER_CUBIC)
        out += amp * big[3 * k:3 * k + n, 3 * k:3 * k + n]; tot += amp; amp *= 0.5
    out /= tot
    return (out - out.min()) / (out.max() - out.min())


def wblur(a, s):
    p = int(s * 3) + 2
    b = np.pad(a, [(p, p), (p, p)] + [(0, 0)] * (a.ndim - 2), mode="wrap")
    return cv2.GaussianBlur(b, (0, 0), s)[p:-p, p:-p]


def hexc(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * strength
    nz = np.ones_like(h)
    l = np.sqrt(dx * dx + dy * dy + 1)
    return np.dstack([-dx / l, -dy / l, nz / l]) * 0.5 + 0.5


def save(name, rgb, h, nstr):
    rgba = np.dstack([np.clip(rgb, 0, 1)[..., ::-1], np.clip(h, 0, 1)])
    cv2.imwrite(f"{OUT}/{name}.png", (rgba * 255 + 0.5).astype(np.uint8))
    cv2.imwrite(f"{OUT}/{name}_n.png", (normal(h, nstr)[..., ::-1] * 255 + 0.5).astype(np.uint8))
    print(name, rgb.mean((0, 1)).round(3))


class Paint:
    """Kanvas cairo yang menyambung: tiap goresan diulang di sisi seberang bila menyentuh tepi."""
    def __init__(s, base=None):
        s.sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N); s.c = cairo.Context(s.sf)
        if base is not None:
            a = np.dstack([base[..., ::-1], np.ones((N, N), np.float32)])
            s.sf.flush(); buf = np.frombuffer(s.sf.get_data(), np.uint8).reshape(N, N, 4); buf[:] = (np.clip(a, 0, 1) * 255).astype(np.uint8); s.sf.mark_dirty()

    def wrap(s, x, y, rad, f):
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if -rad < x + ox < N + rad and -rad < y + oy < N + rad:
                    s.c.save(); s.c.translate(x + ox, y + oy); f(s.c); s.c.restore()

    def rgb(s):
        s.sf.flush()
        return np.frombuffer(s.sf.get_data(), np.uint8).reshape(N, N, 4)[..., 2::-1].astype(np.float32) / 255


def blade(p, x, y, ang, ln, w, col, bend):
    dx, dy = math.cos(ang), math.sin(ang); px, py = -dy, dx
    tx, ty = dx * ln + px * bend, dy * ln + py * bend
    def f(c):
        c.move_to(-px * w / 2, -py * w / 2)
        c.curve_to(dx * ln * .4 - px * w * .6, dy * ln * .4 - py * w * .6, dx * ln * .7 + px * bend * .4 - px * w * .3, dy * ln * .7 + py * bend * .4 - py * w * .3, tx, ty)
        c.curve_to(dx * ln * .7 + px * bend * .4 + px * w * .3, dy * ln * .7 + py * bend * .4 + py * w * .3, dx * ln * .4 + px * w * .6, dy * ln * .4 + py * w * .6, px * w / 2, py * w / 2)
        c.close_path(); c.set_source_rgb(*[float(v) for v in np.clip(col, 0, 1)]); c.fill()
    p.wrap(x, y, ln + abs(bend) + w, f)


def grass():
    r = random.Random(3)
    big, mid = noise(1, 8, 2), noise(2, 16, 2)
    big = .5 + (big - .5) * .75   # variasi besar ditambahkan shader; ubin sendiri dibuat rata agar pola tak terlihat berulang
    deep, base, lite, sun = hexc("#3c6a2c"), hexc("#55883a"), hexc("#78a94a"), hexc("#a3c861")
    img = mix(np.broadcast_to(deep, (N, N, 3)), base, np.clip(big * .7 + mid * .4, 0, 1))
    hc, ho = Paint(img), Paint(np.zeros((N, N, 3), np.float32))
    # lapis demi lapis: gelap-lebar di bawah, terang-ramping di atas; tumbuh ke arah kamera-atas dengan sebaran
    for layer in range(4):
        cnt = (1500, 1700, 1300, 500)[layer]
        for _ in range(cnt):
            x, y = r.random() * N, r.random() * N
            b = float(big[int(y) % N, int(x) % N]) * .6 + float(mid[int(y) % N, int(x) % N]) * .4
            if layer >= 2 and b < 0.42 + .08 * (layer - 2): continue
            t = (0.1, 0.35, 0.65, 0.95)[layer] + (b - .5) * .5 + r.uniform(-.1, .1)
            col = deep + (base - deep) * min(1, t * 2) if t < .5 else (base + (lite - base) * (t - .5) * 2.6 if t < .88 else lite + (sun - lite) * min(1, (t - .88) * 3))
            for k in range(3):
                a = -math.pi / 2 + (k - 1) * .5 + r.uniform(-.3, .3)
                ln = r.uniform(34, 58) * (1 - .08 * layer)
                bd = (k - 1) * 9 + r.uniform(-6, 6)
                blade(hc, x + (k - 1) * 5, y, a, ln, r.uniform(8, 12) - layer, col * r.uniform(.95, 1.05), bd)
                z = .25 + .2 * layer
                blade(ho, x + (k - 1) * 5, y, a, ln, r.uniform(8, 12) - layer, np.array([z] * 3), bd)
    # semanggi: tiga daun bulat bergaris terang, berkelompok
    for _ in range(26):
        cx, cy = r.random() * N, r.random() * N
        for _ in range(r.randint(4, 9)):
            x, y = cx + r.gauss(0, 34), cy + r.gauss(0, 28); q = r.uniform(6.5, 9.5); rot = r.random() * 6.28
            col = base * r.uniform(.95, 1.2) + np.array([-.02, .04, .0])
            def f(c, q=q, rot=rot, col=col):
                for k in range(3):
                    a = rot + k * 2.094
                    c.arc(math.cos(a) * q, math.sin(a) * q, q, 0, 6.29); c.set_source_rgb(*(col * .72)); c.fill()
                    c.arc(math.cos(a) * q, math.sin(a) * q - 1.4, q * .84, 0, 6.29); c.set_source_rgb(*np.clip(col, 0, 1)); c.fill()
            hc.wrap(x, y, 30, f)
    img = hc.rgb(); h = ho.rgb()[..., 0]
    img = img * (0.86 + .28 * wblur(h, 2.0))[..., None] * (0.9 + .2 * big)[..., None]
    save("tex_ground_grass_lush", img, wblur(h, 1.2), 2.2)


def voronoi(seed, gx, gy, jit):
    r = np.random.RandomState(seed)
    pts = []
    for j in range(gy):
        for i in range(gx):
            pts.append(((i + .5 + (j % 2) * .5 + r.uniform(-jit, jit)) / gx % 1 * N, (j + .5 + r.uniform(-jit, jit) * .8) / gy * N))
    pts = np.array(pts, np.float32)
    # pelengkungan domain halus agar tepi batu tidak lurus kaku
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    xx += (noise(seed + 5, 16, 2) - .5) * 16; yy += (noise(seed + 6, 16, 2) - .5) * 16
    f1 = np.full((N, N), 1e9, np.float32); f2 = f1.copy(); idx = np.zeros((N, N), np.int32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xx - px); dx = np.minimum(dx, N - dx); dy = np.abs(yy - py); dy = np.minimum(dy, N - dy)
        d = np.sqrt(dx * dx + dy * dy)
        c1 = d < f1
        f2 = np.where(c1, f1, np.minimum(f2, d)); idx = np.where(c1, i, idx); f1 = np.where(c1, d, f1)
    return f1, f2, idx, len(pts)


def cobble():
    f1, f2, idx, n = voronoi(11, 8, 9, .27)
    r = np.random.RandomState(4)
    e = f2 - f1                                              # 0 di celah
    stone = np.clip((e - 9) / 5, 0, 1); stone = stone * stone * (3 - 2 * stone)
    dome = np.clip((e - 9) / 46, 0, 1) ** .55
    fine, blot = noise(21, 32, 3), noise(22, 8, 4)
    tone = r.uniform(.84, 1.1, n)[idx]; warm = r.uniform(0, 1, n)[idx]
    c = mix(np.broadcast_to(hexc("#a59c8b"), (N, N, 3)), hexc("#b8a487"), warm) * tone[..., None]
    h = stone * (.45 + .5 * dome) * r.uniform(.88, 1, n)[idx] + .05 * fine
    hs = wblur(h, 1.5)
    # cahaya lukisan: sisi kiri-atas terang, kanan-bawah gelap, bibir batu bersorot tipis
    gx = np.roll(hs, -3, 1) - np.roll(hs, 3, 1); gy = np.roll(hs, -3, 0) - np.roll(hs, 3, 0)
    lit = np.clip((gx + gy) * 1.25, -.34, .3)
    c = c * (0.8 + .2 * dome + lit + (fine - .5) * .13 + (blot - .5) * .16)[..., None]
    gap = mix(np.broadcast_to(hexc("#4d3e2c"), (N, N, 3)), hexc("#4f6231"), np.clip((blot - .5) * 5, 0, 1)) * (.75 + .5 * fine)[..., None]
    moss = np.clip((noise(23, 8, 4) - .64) * 6, 0, 1) * np.clip(1.25 - dome * 1.2, 0, 1)
    c = mix(c, hexc("#76834f") * (.8 + .4 * fine)[..., None], moss * .7)
    img = mix(gap, c, stone)
    # retak halus di sebagian batu
    save("tex_path_cobble", img, hs, 5.0)


def dirt():
    r = random.Random(8)
    a, b, fine = noise(31, 4, 4), noise(32, 16, 3), noise(33, 64, 2)
    img = mix(np.broadcast_to(hexc("#8b6a47"), (N, N, 3)), hexc("#ad8a5e"), np.clip(a * .8 + b * .4 - .1, 0, 1)) * (.93 + .14 * fine)[..., None]
    h = .35 + .2 * a + .12 * b
    p, q = Paint(img), Paint(np.repeat(h[..., None], 3, 2))
    for _ in range(150):                                      # kerikil tertanam
        x, y, s = r.random() * N, r.random() * N, r.choice([5, 6, 8, 10, 14, 19]); asp = r.uniform(.6, .95); rot = r.random() * 3.14
        g = r.uniform(.5, .72); col = np.array([g, g * .93, g * .82])
        def f(c, s=s, col=col):
            c.rotate(rot); c.scale(1, asp)
            c.arc(1.6, 3.2, s * 1.08, 0, 6.29); c.set_source_rgba(.22, .15, .09, .55); c.fill()
            c.arc(0, 0, s, 0, 6.29); c.set_source_rgb(*(col * .82)); c.fill()
            c.arc(-s * .16, -s * .2, s * .74, 0, 6.29); c.set_source_rgb(*np.clip(col * 1.12, 0, 1)); c.fill()
        p.wrap(x, y, 30, f)
        def f2(c, s=s): c.rotate(rot); c.scale(1, asp); c.arc(0, 0, s, 0, 6.29); c.set_source_rgb(.8, .8, .8); c.fill()
        q.wrap(x, y, 30, f2)
    save("tex_path_dirt", p.rgb(), wblur(q.rgb()[..., 0], 2.0), 3.0)


def wood():
    r = np.random.RandomState(5)
    rows = 8; hh = N // rows
    img = np.zeros((N, N, 3), np.float32); h = np.ones((N, N), np.float32)
    grain = cv2.resize(np.pad(r.rand(N // 2, 24).astype(np.float32), ((0, 0), (2, 2)), mode="wrap"), (N * 28 // 24, N), interpolation=cv2.INTER_CUBIC)[:, N * 2 // 24:N * 2 // 24 + N]
    wav = noise(41, 4, 3); fine = noise(42, 64, 2)
    yy, xx = np.mgrid[0:N, 0:N]
    for j in range(rows):
        cut = sorted(np.array([0, r.randint(400, 620)]) + r.randint(0, 400))
        for k in range(2):
            x0, x1 = cut[k], cut[(k + 1) % 2] + (N if k == 1 else 0)
            m = (yy // hh == j) & (((xx - x0) % N) < (x1 - x0))
            t = r.uniform(.82, 1.12); base = hexc("#8a6240") * t if r.rand() < .7 else hexc("#9a7650") * t
            img[m] = base
            dx = np.minimum((xx - x0) % N, (x1 - xx) % N); dy = np.minimum(yy % hh, hh - 1 - yy % hh)
            e = np.clip(np.minimum(dx - 3, dy - 4) / 7., 0, 1)
            h[m] = (e ** .6)[m]
    ring = np.sin((yy % hh) * .28 + wav * 22) * .5 + .5
    img *= (.8 + .16 * ring + .16 * (grain - .5) + .1 * (fine - .5) + .1 * (wav - .5))[..., None]
    img = mix(np.broadcast_to(hexc("#2a1c12"), (N, N, 3)), img, np.clip(h * 1.5, 0, 1))
    up = (np.roll(h, -4, 0) - np.roll(h, 4, 0)) + (np.roll(h, -4, 1) - np.roll(h, 4, 1))
    img *= (1 + np.clip(up * .22, -.16, .2))[..., None]
    save("tex_path_wood", img, wblur(h * (.85 + .15 * ring), 1.0), 3.0)


if __name__ == "__main__":
    for f in (grass, cobble, dirt, wood): f()
