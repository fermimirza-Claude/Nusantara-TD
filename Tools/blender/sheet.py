"""Lembar pratinjau: tiap aset satu baris (idle, walk, attack, die) dari folder preview hasil Blender.
Pemakaian: python3 sheet.py <folder_preview> <keluaran.png> kunci1 kunci2 ..."""
import sys, glob, os
from PIL import Image, ImageDraw

src, dst, keys = sys.argv[1], sys.argv[2], sys.argv[3:]
T = 300
rows = []
for k in keys:
    fs = sorted(glob.glob(os.path.join(src, k + "_[0-9]_*.png")))
    rows.append((k, fs))
cols = max(len(f) for _, f in rows)
sheet = Image.new("RGB", (cols * T, len(rows) * (T + 30)), (24, 20, 16))
d = ImageDraw.Draw(sheet)
for r, (k, fs) in enumerate(rows):
    y = r * (T + 30)
    d.text((8, y + 4), k.replace("enemy_", "").replace("_", " ").upper(), fill=(255, 210, 80), font_size=20)
    for c, f in enumerate(fs):
        im = Image.open(f).convert("RGB").resize((T, T))
        sheet.paste(im, (c * T, y + 30))
        d.text((c * T + 6, y + 34), f.rsplit("_", 1)[-1][:-4], fill=(255, 255, 255), font_size=16)
sheet.save(dst)
