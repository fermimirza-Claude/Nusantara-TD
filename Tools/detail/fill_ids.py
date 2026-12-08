"""Isi alfa (id detail) di area UV kosong dengan id pulau terdekat, supaya mipmap/filter di tepi pulau
tidak mencampur id 0 (= logam). Pakai: python3 fill_ids.py <png ...>  (ditimpa di tempat)."""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

for f in sys.argv[1:]:
    im = Image.open(f)
    if im.mode != "RGBA":
        continue
    a = np.array(im)
    empty = a[..., 3] < 20          # id terkecil yang sah = 0.2 (51)
    if not empty.any() or empty.all():
        continue
    _, (iy, ix) = ndimage.distance_transform_edt(empty, return_indices=True)
    a[..., 3] = a[..., 3][iy, ix]
    Image.fromarray(a, "RGBA").save(f, optimize=True)
    print("ok", f)
