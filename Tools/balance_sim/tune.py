"""Menyetel dua kolom terakhir tabel stage (HP Normal & HP Neraka) agar bot kehilangan nyawa sesuai target.

    python3 tune.py grid normal|neraka  hasil.json      # mainkan tiap stage di beberapa pengali HP
    python3 tune.py apply hasil_normal.json hasil_neraka.json   # hitung pengali & tulis ke Database.cs

Target sisa nyawa: Normal = pemain santai + hero + mantra; Neraka = pemain cakap + hero + mantra (10 nyawa).
Setelah apply, uji ulang dengan `sim.py --kpi` (seed yang dipakai berbeda dengan seed penyetelan)."""
import json
import multiprocessing as mp
import re
import sys

import dbparse
import sim

GRID = {"normal": (1.0, 1.2, 1.4, 1.6, 1.85, 2.15), "neraka": (0.9, 1.05, 1.2, 1.4, 1.6, 1.85)}
SEEDS = range(100, 106)
CAMP = range(100)


def target(mode, si):
    ch, k = divmod(si, 10)
    if mode == "normal":
        if ch == 0:
            return 97 - 1.2 * k          # Bab 1 ramah: 97 -> 86
        return 81 - 1.1 * k              # tiap bab menanjak: 81 -> 71
    return 68 - 1.6 * ch - 0.8 * k       # Neraka: menanjak antarbab, 68 -> 46


def play(a):
    mode, si, mul, seed = a
    st = dict(sim.STAGES[si])
    st["normalMul" if mode == "normal" else "nerakaMul"] = mul
    diff, ai = (1, 0) if mode == "normal" else (2, 1)
    b = sim.Battle(st, diff, sim.pusaka_for(si), ai, hero_id=sim.hero_for(si, seed), seed=1000 + seed)
    b.run()
    return si, mul, 100.0 * max(0, b.lives) / b.maxLives


def run(mode, grid):
    acc = {}
    with mp.Pool() as pool:
        for si, m, l in pool.imap_unordered(play, [(mode, s, m, sd) for s, ms in grid.items() for m in ms for sd in SEEDS], chunksize=4):
            acc.setdefault(si, {}).setdefault(m, []).append(l)
    return {si: {m: sum(v) / len(v) for m, v in d.items()} for si, d in acc.items()}


def solve(curve, tgt):
    """Pengali saat kurva (dibuat monoton turun) melewati target."""
    pts = sorted((float(m), v) for m, v in curve.items())
    ys, blocks = [], []
    for _, v in pts:                     # regresi isotonik turun (pool adjacent violators)
        blocks.append([v, 1])
        while len(blocks) > 1 and blocks[-2][0] < blocks[-1][0]:
            b = blocks.pop(); a = blocks.pop()
            blocks.append([(a[0] * a[1] + b[0] * b[1]) / (a[1] + b[1]), a[1] + b[1]])
    for v, n in blocks:
        ys += [v] * n
    xs = [m for m, _ in pts]
    if ys[0] <= tgt:
        return xs[0]
    for i in range(1, len(xs)):
        if ys[i] <= tgt:
            return xs[i - 1] + (xs[i] - xs[i - 1]) * (ys[i - 1] - tgt) / (ys[i - 1] - ys[i])
    return xs[-1]


def apply(fn, fk):
    N, K = json.load(open(fn)), json.load(open(fk))
    src = open(dbparse.DB_PATH, encoding="utf-8", newline="").read()
    i = [-1]

    def row(m):
        i[0] += 1
        si = str(i[0])
        f = m.group(1).split("|")[:8]
        k = solve(K[si], target("neraka", i[0]))
        n = min(solve(N[si], target("normal", i[0])), k * (1.0 if i[0] < 10 else 1.12))   # HP Normal tidak jauh di atas Neraka; Bab 1 ramah untuk pemain tanpa Pusaka
        return '"%s|%.2f|%.2f"' % ("|".join(f), n, k)
    out = re.sub(r'"([^"|\n]+\|\d+[axyr]\|\d+\|\d+\|[^"\n]+)"', row, src)
    assert i[0] == 99, i[0]
    open(dbparse.DB_PATH, "w", encoding="utf-8", newline="").write(out)


if __name__ == "__main__":
    if sys.argv[1] == "grid":
        json.dump(run(sys.argv[2], {s: GRID[sys.argv[2]] for s in CAMP}), open(sys.argv[3], "w"))
    else:
        apply(sys.argv[2], sys.argv[3])
