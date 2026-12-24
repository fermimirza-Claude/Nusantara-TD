"""Siapkan font UI (OFL): angka lining (rata tinggi) dijadikan bawaan & karakter yang tak terpakai dibuang.
python3 build_fonts.py <folder ttf google/fonts> <folder keluaran>"""
import sys
from fontTools.ttLib import TTFont
from fontTools import subset
src, out = sys.argv[1:3]
U = list(range(0x20, 0x17F)) + [0x2013, 0x2014, 0x2018, 0x2019, 0x201C, 0x201D, 0x2022, 0x2026, 0x2190, 0x2192, 0x2212, 0x00D7, 0x2605, 0x2713, 0x25C7, 0x25C6]
for f, o in (("alegreyasans_AlegreyaSans-Bold.ttf", "NTD_Body.ttf"), ("alegreyasans_AlegreyaSans-ExtraBold.ttf", "NTD_BodyBold.ttf"), ("philosopher_Philosopher-Bold.ttf", "NTD_Title.ttf")):
    t = TTFont(f"{src}/{f}")
    names = set(t.getGlyphOrder())
    for cm in t["cmap"].tables:
        for i, n in enumerate("zero one two three four five six seven eight nine".split()):
            for suf in (".lf", ".lnum"):
                if n + suf in names and 0x30 + i in cm.cmap: cm.cmap[0x30 + i] = n + suf; break
    op = subset.Options(); op.layout_features = ["kern", "liga", "mark"]; op.name_IDs = ["*"]; op.notdef_outline = True
    s = subset.Subsetter(op); s.populate(unicodes=U); s.subset(t)
    fam = o[:-4].replace("_", " ")
    for r in t["name"].names:
        if r.nameID in (1, 4, 16): r.string = fam
        if r.nameID == 6: r.string = fam.replace(" ", "")
    t.save(f"{out}/{o}")
    print(o, "tidak ada:", [chr(u) for u in U if u > 0x2000 and u not in t.getBestCmap()], t["hhea"].ascent, t["hhea"].descent, t["head"].unitsPerEm)
