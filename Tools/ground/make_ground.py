"""Tekstur tanah bioma (Resources/GroundTiles): rapikan sambungan tepi agar benar-benar seamless,
buat normal map dari tinggi (luminans), dan buat tekstur papan kayu prosedural untuk jalur rawa/rimba.
Pakai: python3 make_ground.py <folder_sumber>  (sumber = tex_ground_*.png/webp 1024x1024)"""
import sys, os, glob
import numpy as np
from PIL import Image
from scipy import ndimage

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "NusantaraTD", "Resources", "GroundTiles")
os.makedirs(OUT, exist_ok=True)


def seamless(a, band=40):
    n = a.shape[0]
    b = np.roll(a, (n // 2, n // 2), axis=(0, 1))
    yy, xx = np.mgrid[0:n, 0:n]
    d = np.minimum(np.minimum(xx, n - 1 - xx), np.minimum(yy, n - 1 - yy)).astype(np.float32)
    w = np.clip(1 - d / band, 0, 1)[..., None]
    w = w * w * (3 - 2 * w)
    return a * (1 - w) + b * w


def normal_map(h, strength):
    h = ndimage.gaussian_filter(h, 1.2, mode="wrap")
    gx = ndimage.sobel(h, axis=1, mode="wrap")
    gy = ndimage.sobel(h, axis=0, mode="wrap")
    nx, ny = -gx * strength, gy * strength          # baris gambar ke bawah -> balik y (konvensi OpenGL Unity)
    nz = np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.dstack([nx / l, ny / l, nz / l])
    return ((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8)


def save(name, rgb, height, strength):
    Image.fromarray(rgb.clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"), optimize=True)
    Image.fromarray(normal_map(height, strength)).save(os.path.join(OUT, name + "_n.png"), optimize=True)


def lum(a):
    return (0.3 * a[..., 0] + 0.59 * a[..., 1] + 0.11 * a[..., 2]) / 255.0


def process(path):
    name = os.path.splitext(os.path.basename(path))[0]
    a = np.asarray(Image.open(path).convert("RGB").resize((1024, 1024), Image.LANCZOS)).astype(np.float32)
    a = seamless(a)
    h = lum(a)
    if "lava" in name:   # celah magma = cekung (terang oranye -> rendah)
        glow = np.clip((a[..., 0] - a[..., 2] * 1.4 - 70) / 80, 0, 1)
        h = h - glow * 1.2
    save(name, a, h, 6.0 if ("stone" in name or "lava" in name) else 4.0)


def wood():
    """Papan kayu ulin: bilah melintang dengan celah gelap, serat & paku."""
    n = 1024
    rng = np.random.default_rng(7)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    plank = 128
    row = (yy // plank).astype(int)
    off = rng.integers(0, n, size=n // plank + 1)
    tone = rng.uniform(0.82, 1.12, size=n // plank + 1)
    grain_n = ndimage.gaussian_filter(rng.standard_normal((n // 8, n)), (1.5, 30), mode="wrap")
    grain = np.repeat(grain_n, 8, axis=0)[:n]
    grain = (grain - grain.min()) / (grain.max() - grain.min())
    base = np.array([112, 74, 44], np.float32)
    col = base[None, None, :] * (0.75 + 0.45 * grain[..., None]) * tone[row][..., None]
    # ujung papan (sambungan) tiap ~384 px bergeser per baris
    seamx = ((xx + off[row]) % 384) < 4
    gapy = (yy % plank) < 5
    h = 0.6 + 0.25 * grain
    col[gapy | seamx] *= 0.35
    h[gapy | seamx] = 0.1
    # paku
    nail = (((xx + off[row]) % 384 - 20) ** 2 + ((yy % plank) - 64) ** 2) < 30
    col[nail] = [60, 58, 55]
    h[nail] = 0.8
    save("tex_path_wood", col, h, 5.0)


if __name__ == "__main__":
    src = sys.argv[1] if len(sys.argv) > 1 else "."
    for p in sorted(glob.glob(os.path.join(src, "tex_ground_*.*"))):
        process(p)
    wood()
    print("selesai:", sorted(os.listdir(OUT)))
