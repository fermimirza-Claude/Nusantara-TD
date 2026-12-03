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
    for kind in ("Panah", "Meriam", "Dukun", "Pendekar"):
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
    for _, b in _blocks(src, "Heroes.Add(new HeroDef"):
        f = _fields(b)
        heroes[f["id"]] = f

    # ---- stage
    stages = []
    stage_src = src[src.index("static void InitStages"):src.index("static void Add(StageDef")]
    for m in re.finditer(r"s = new StageDef\s*\{", stage_src):
        i = m.end()
        depth, j = 1, i
        while depth:
            if stage_src[j] == "{":
                depth += 1
            elif stage_src[j] == "}":
                depth -= 1
            j += 1
        st = _fields(stage_src[i:j - 1])
        nxt = stage_src.find("s = new StageDef", j)
        tail = stage_src[j: nxt if nxt >= 0 else len(stage_src)]
        st["paths"] = []
        for pm in re.finditer(r"s\.paths\.Add\(new\[\]\s*\{(.*?)\}\);", tail, re.S):
            st["paths"].append([tuple(map(int, v)) for v in re.findall(r"V\((-?\d+),\s*(-?\d+)\)", pm.group(1))])
        st["water"] = [tuple(map(int, w)) for w in re.findall(r"new RectInt\((\d+),\s*(\d+),\s*(\d+),\s*(\d+)\)", tail)]
        st.setdefault("w", 22)
        st.setdefault("h", 13)
        st.setdefault("lives", 20)
        st.setdefault("hpMul", 1.0)
        st.setdefault("budgetMul", 1.0)
        st.setdefault("spotCount", 12)
        st.setdefault("endless", False)
        st.setdefault("bossId", None)
        st["index"] = len(stages)
        stages.append(st)

    # ---- rumus gelombang (dibaca agar tetap sinkron)
    def num(pattern, default):
        mm = re.search(pattern, src)
        return float(mm.group(1)) if mm else default

    wave = {}
    for key, name in (("base", "WaveBase"), ("lin", "WaveLin"), ("quad", "WaveQuad"), ("stageK", "StageK"),
                      ("endlessK", "EndlessK"), ("bias", "PickBias"), ("introShare", "IntroShare"), ("twinShare", "TwinShare"),
                      ("bossShare", "BossWaveShare"), ("gapMul", "GroupGapMul"), ("gapAdd", "GroupGapAdd")):
        wave[key] = num(r"\b%s = ([\d.]+)f?" % name, None)
        assert wave[key] is not None, "konstanta %s tidak ditemukan di Database.cs" % name
    return towers, enemies, heroes, stages, wave


if __name__ == "__main__":
    t, e, h, s, w = load()
    print(len(t), "menara,", len(e), "musuh,", len(h), "hero,", len(s), "stage", w)
    for st in s:
        print(st["index"], st["name"], st["waveCount"], st["startGold"], len(st["paths"]), "jalur", st.get("pool"))
    print(t["Panah"]["base"][0], t["Pendekar"]["A"][1])
