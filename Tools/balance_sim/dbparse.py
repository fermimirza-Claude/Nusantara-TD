"""Membaca angka balancing langsung dari Assets/NusantaraTD/Scripts/Data/Database.cs,
sehingga simulator selalu memakai nilai yang sama dengan game."""
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DB_PATH = os.path.join(ROOT, "Assets", "NusantaraTD", "Scripts", "Data", "Database.cs")


def _val(v):
    v = v.strip()
    if v.startswith('"'):
        return v.strip('"')
    if v in ("true", "false"):
        return v == "true"
    if v.startswith("new[]"):
        return re.findall(r'"([^"]*)"', v)
    m = re.fullmatch(r"-?\d+(\.\d+)?f?", v)
    if m:
        v = v.rstrip("f")
        return float(v) if "." in v else int(v)
    return v  # warna, enum, dll. (tidak dipakai)


def _fields(body):
    """Pisahkan 'a = 1, b = "x, y", c = new[] { ... }' menjadi dict."""
    out, depth, cur, instr = {}, 0, "", False
    parts = []
    for ch in body:
        if ch == '"':
            instr = not instr
        if not instr:
            if ch in "{(":
                depth += 1
            elif ch in "})":
                depth -= 1
            elif ch == "," and depth == 0:
                parts.append(cur)
                cur = ""
                continue
        cur += ch
    if cur.strip():
        parts.append(cur)
    for p in parts:
        if "=" not in p:
            continue
        k, v = p.split("=", 1)
        out[k.strip()] = _val(v)
    return out


def _blocks(src, opener):
    """Cari setiap 'opener { ... }' dan kembalikan isi kurawalnya (dengan pasangan kurung)."""
    res = []
    for m in re.finditer(re.escape(opener) + r"\s*\{", src):
        i = m.end()
        depth = 1
        j = i
        while depth > 0:
            if src[j] == "{":
                depth += 1
            elif src[j] == "}":
                depth -= 1
            j += 1
        res.append((m.start(), src[i:j - 1]))
    return res


def load():
    src = open(DB_PATH, encoding="utf-8").read()
    src = re.sub(r"//[^\n]*", "", src)

    # ---- menara
    towers = {}
    for kind in ("Panah", "Meriam", "Dukun", "Pendekar", "Gamelan", "Bambu"):
        m = re.search(r"Towers\[TowerKind\.%s\]\s*=\s*new TowerDef" % kind, src)
        start = m.end()
        nxt = re.search(r"Towers\[TowerKind\.\w+\]\s*=|static void InitEnemies", src[start:])
        chunk = src[start:start + nxt.start()]
        head = _fields(chunk[chunk.index("{") + 1: chunk.index("baseLevels")])
        lv = [_fields(b) for _, b in _blocks(chunk, "new TowerLevel")]
        towers[kind] = dict(head, base=lv[0:3], A=lv[3:5], B=lv[5:7])

    # ---- musuh
    enemies = {}
    for _, b in _blocks(src, "AddEnemy(new EnemyDef"):
        f = _fields(b)
        enemies[f["id"]] = f

    # ---- hero
    heroes = {}
    hsrc = src[src.index("static void InitHeroes"):src.index("static HeroDef H(")]

    def _args(txt):
        """Pisah argumen dipisah koma di tingkat teratas (string tetap utuh)."""
        out, cur, instr = [], "", False
        for ch in txt:
            if ch == '"':
                instr = not instr
            if ch == "," and not instr:
                out.append(cur.strip()); cur = ""
            else:
                cur += ch
        if cur.strip():
            out.append(cur.strip())
        return out

    def _num(v):
        return float(v.rstrip("f"))

    for m in re.finditer(r"\bH\((.*?)\)\s*((?:\.\w+\([^;]*?\)\s*)+);", hsrc, re.S):
        a = _args(m.group(1))
        h = dict(id=a[0].strip('"'), name=a[1].strip('"'), region=a[3].strip('"'), chapter=int(a[4]), unlockCost=int(a[5]),
                 ranged=a[6] == "true", look=a[7].strip('"'), magic=False, antiAir=0.0)
        for cm in re.finditer(r"\.(\w+)\(((?:[^()\"]|\"[^\"]*\")*)\)", m.group(2)):
            name, args = cm.group(1), _args(cm.group(2))
            if name == "Stat":
                for k, v in zip(["hp", "dmg", "armor", "range", "interval", "speed"], args):
                    h[k] = _num(v)
            elif name == "Air":
                h["antiAir"] = _num(args[0])
            elif name == "Magic":
                h["magic"] = True
            elif name == "Paid":
                h["paid"] = True
            elif name == "Jurus":
                h["skill"] = args[0]
                h["skillName"] = args[1].strip('"')
                for k, v in zip(["skillCd", "skillPower", "skillRadius", "skillDuration"], args[3:7]):
                    h[k] = _num(v)
                h["skillCount"] = int(args[7])
        heroes[h["id"]] = h

    # ---- stage: 10 bab x 10 stage dari tabel teks ringkas + mode tanpa akhir
    layouts = re.findall(r'"([^"]*)"', re.search(r"string\[\] Layouts =\s*\{(.*?)\};", src, re.S).group(1))
    init = src[src.index("static void InitStages"):src.index("static void Ch(")]
    stages, chapters = [], []

    def apply_layout(st, code):
        v = code[-1]
        lid = int(code[:-1] if v.isalpha() else code)
        fx, fz = v in "xr", v in "yr"
        parts = layouts[lid].split("|")
        st["spotCount"] = int(parts[0])
        st["paths"] = []
        for path in parts[1].split(";"):
            pts = []
            for xy in path.split():
                x, z = map(int, xy.split(","))
                pts.append((st["w"] - 1 - x if fx else x, st["h"] - 1 - z if fz else z))
            st["paths"].append(pts)
        st["water"] = []
        if len(parts) > 2 and parts[2]:
            for r in parts[2].split(";"):
                x, y, w, h = map(int, r.split(","))
                st["water"].append((st["w"] - x - w if fx else x, st["h"] - y - h if fz else y, w, h))
        st["layout"] = code

    for m in re.finditer(r"\bCh\(", init):
        i, depth, j, instr = m.end(), 1, m.end(), False
        while depth:
            ch = init[j]
            if ch == '"':
                instr = not instr
            elif not instr and ch == "(":
                depth += 1
            elif not instr and ch == ")":
                depth -= 1
            j += 1
        lits = re.findall(r'"((?:[^"\\]|\\.)*)"', init[i:j - 1])
        cid, region, boss, intro, bio_name, colors, props, iconic, pool = lits[:9]
        pool = pool.split()
        ci = len(chapters)
        chapters.append(dict(id=cid, region=region, boss=boss, biome=bio_name, iconic=iconic.split(), pool=pool, first=len(stages)))
        rows = lits[9:]
        for k, row in enumerate(rows):
            f = row.split("|")
            n = max(1, min(int(f[7]), len(pool)))
            st = dict(name=f[0], chapterIndex=ci, chapter=region, stageInChapter=k, waveCount=int(f[2]), startGold=int(f[3]),
                      tier=float(f[4]), hpMul=float(f[5]), budgetMul=float(f[6]),
                      normalMul=float(f[8]) if len(f) > 8 else 1.0, nerakaMul=float(f[9]) if len(f) > 9 else 1.5, pool=pool[:n], seed=(ci + 1) * 100 + k + 1,
                      bossId=boss if k == len(rows) - 1 else None, w=22, h=13, lives=20, endless=False)
            apply_layout(st, f[1])
            st["index"] = len(stages)
            stages.append(st)

    em = re.search(r"var e = new StageDef\s*\{(.*?)\};\s*ApplyLayout\(e, \"(\w+)\"\)", init, re.S)
    st = _fields(em.group(1))
    st.update(w=22, h=13, lives=20, bossId=None, tier=0.0, budgetMul=1.0, normalMul=1.0, nerakaMul=1.5, chapterIndex=-1, stageInChapter=0)
    st.setdefault("hpMul", 1.0)
    apply_layout(st, em.group(2))
    st["index"] = len(stages)
    stages.append(st)
    endless_bosses = re.findall(r'"(\w+)"', re.search(r"EndlessBosses = \{(.*?)\};", src).group(1))

    # ---- rumus gelombang (dibaca agar tetap sinkron)
    def num(pattern, default):
        mm = re.search(pattern, src)
        return float(mm.group(1)) if mm else default

    wave = {}
    for key, name in (("base", "WaveBase"), ("lin", "WaveLin"), ("quad", "WaveQuad"), ("stageK", "StageK"),
                      ("endlessK", "EndlessK"), ("bias", "PickBias"), ("introShare", "IntroShare"), ("twinShare", "TwinShare"),
                      ("bossShare", "BossWaveShare"), ("gapMul", "GroupGapMul"), ("gapAdd", "GroupGapAdd"), ("airShare", "AirShare"),
                      ("bossHp", "BossHpMul"), ("nerakaBudget", "NerakaBudget"), ("santaiHp", "SantaiHp"), ("nerakaStart", "NerakaStart")):
        wave[key] = num(r"\b%s = ([\d.]+)f?" % name, None)
        assert wave[key] is not None, "konstanta %s tidak ditemukan di Database.cs" % name
    wave["endlessBosses"] = endless_bosses
    wave["chapters"] = chapters
    return towers, enemies, heroes, stages, wave


if __name__ == "__main__":
    t, e, h, s, w = load()
    print(len(t), "menara,", len(e), "musuh,", len(h), "hero,", len(s), "stage", w)
    for st in s:
        print(st["index"], st["name"], st["layout"], st["waveCount"], st["startGold"], st["tier"], len(st["paths"]), "jalur", st.get("pool"), st.get("bossId"))
    print(t["Panah"]["base"][0], t["Pendekar"]["A"][1])
