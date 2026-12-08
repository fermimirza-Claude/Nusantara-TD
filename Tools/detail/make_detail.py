"""Tekstur detail bersama untuk shader NusantaraTD/StaticLit (menara & properti HD).
Kanal: R batu (butir + retak Voronoi + lubang), G kayu (serat memanjang), B serat/anyaman (atap ijuk, kain, tali),
A logam (goresan halus). Semua mulus diulang (periodik), Linear, rata-rata 0.5.
Pakai: python3 Tools/detail/make_detail.py  -> Assets/NusantaraTD/Resources/GroundTiles/detail_materials.png"""
import os
import numpy as np
from PIL import Image

N = 1024
rng = np.random.default_rng(7)
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "NusantaraTD", "Resources", "GroundTiles", "detail_materials.png")


def band(lo, hi, aniso=(1.0, 1.0)):
    """Noise periodik: spektrum acak dibatasi frekuensi [lo, hi] (siklus per ubin)."""
    fx = np.fft.fftfreq(N)[None, :] * N * aniso[0]
    fy = np.fft.fftfreq(N)[:, None] * N * aniso[1]
    f = np.sqrt(fx * fx + fy * fy)
    amp = ((f >= lo) & (f <= hi)) / np.maximum(f, 1)
    ph = np.exp(2j * np.pi * rng.random((N, N)))
    a = np.real(np.fft.ifft2(amp * ph))
    return (a - a.mean()) / (a.std() + 1e-9)


def fbm(lo, octaves=5, aniso=(1.0, 1.0), gain=0.55):
    s, w, tot = np.zeros((N, N)), 1.0, 0.0
    f = lo
    for _ in range(octaves):
        s += w * band(f, f * 2, aniso)
        tot += w
        w *= gain
        f *= 2
    return s / tot


def voronoi_edges(cells):
    pts = rng.random((cells, 2)) * N
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    d1 = np.full((N, N), 1e9, np.float32)
    d2 = np.full((N, N), 1e9, np.float32)
    for px, py in pts:
        dx = np.abs(xx - px); dx = np.minimum(dx, N - dx)
        dy = np.abs(yy - py); dy = np.minimum(dy, N - dy)
        d = np.sqrt(dx * dx + dy * dy)
        m = d < d1
        d2 = np.where(m, d1, np.minimum(d2, d))
        d1 = np.where(m, d, d1)
    return d2 - d1          # 0 di garis retak


def norm(a, std=0.13):
    a = (a - a.mean()) / (a.std() + 1e-9)
    return np.clip(0.5 + a * std, 0, 1)


# batu: butir multi-skala + retak + lubang kecil
grain = fbm(6, 6)
edges = voronoi_edges(70)
crack = np.exp(-edges / 2.2) * (0.5 + 0.5 * (band(4, 10) > -0.3))
pits = np.clip(band(60, 140) - 1.6, 0, None)
stone = grain * 0.8 - crack * 2.2 - pits * 0.9 + band(2, 5) * 0.35

# kayu: serat memanjang (frekuensi tinggi di x, rendah di y) + simpul halus
fibers = fbm(3, 5, aniso=(0.07, 1.0))
rings = np.sin((np.arange(N)[None, :] / N) * 2 * np.pi * 9 + fbm(2, 3) * 3.0)
wood = fibers * 0.9 + rings * 0.35 + band(20, 60, (0.2, 1.0)) * 0.3

# serat/anyaman: anyaman silang + helai
yy, xx = np.mgrid[0:N, 0:N] / N
P = 48
weave = np.sin(2 * np.pi * P * xx) * np.sign(np.sin(2 * np.pi * P / 2 * yy)) + np.sin(2 * np.pi * P * yy) * np.sign(np.sin(2 * np.pi * P / 2 * xx))
strands = fbm(20, 4, aniso=(1.0, 0.05))
fiber = weave * 0.45 + strands * 0.8 + band(3, 8) * 0.3

# logam: noise sangat halus + goresan acak
metal = fbm(40, 4) * 0.5
sc = np.zeros((N, N))
for _ in range(160):
    x0, y0 = rng.random(2) * N
    ang = rng.random() * np.pi
    L = rng.integers(40, 220)
    t = np.arange(L)
    xs = (x0 + np.cos(ang) * t).astype(int) % N
    ys = (y0 + np.sin(ang) * t).astype(int) % N
    sc[ys, xs] += rng.uniform(0.6, 1.4)
metal = metal + sc * 0.9 + band(2, 6) * 0.25

img = np.dstack([norm(stone, 0.14), norm(wood, 0.12), norm(fiber, 0.12), norm(metal, 0.1)])
Image.fromarray((img * 255).round().astype(np.uint8), "RGBA").save(OUT, optimize=True)
print("ok", OUT, img.mean(axis=(0, 1)))
