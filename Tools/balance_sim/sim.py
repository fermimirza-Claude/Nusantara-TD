"""
Simulator balancing Nusantara TD.

Memainkan setiap stage secara otomatis dengan "pemain AI" yang membangun & meng-upgrade menara,
memakai hero dan mantra, lalu melaporkan apakah stage dimenangkan, sisa nyawa, dan gelombang
yang paling banyak membocorkan musuh.

Logika gelombang (DB.MakeWave), System.Random .NET, dan statistik dibaca/di-port 1:1 dari kode C#.
Pertempuran disederhanakan (proyektil instan, tanpa offset jalur), jadi hasilnya perkiraan.

Pemakaian:
    python3 sim.py                 # semua stage, Normal, tanpa Pusaka
    python3 sim.py --diff 0 1 2    # Santai, Normal, Neraka
    python3 sim.py --pusaka        # anggap pemain punya Pusaka sesuai bintang yang wajar
    python3 sim.py --stage 2 -v    # satu stage, detail per gelombang
"""
import argparse
import math
import random

import dbparse

DT = 0.1


# ----------------------------------------------------------------------------- .NET System.Random
class NetRandom:
    MBIG = 2147483647
    MSEED = 161803398

    def __init__(self, seed):
        sa = [0] * 56
        sub = 2147483647 if seed == -2147483648 else abs(seed)
        mj = self.MSEED - sub
        sa[55] = mj
        mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            sa[ii] = mk
            mk = mj - mk
            if mk < 0:
                mk += self.MBIG
            mj = sa[ii]
        for _ in range(4):
            for i in range(1, 56):
                sa[i] -= sa[1 + (i + 30) % 55]
                sa[i] = ((sa[i] + 2 ** 31) % 2 ** 32) - 2 ** 31
                if sa[i] < 0:
                    sa[i] += self.MBIG
        self.sa, self.inext, self.inextp = sa, 0, 21

    def _sample(self):
        a = self.inext + 1
        if a >= 56:
            a = 1
        b = self.inextp + 1
        if b >= 56:
            b = 1
        r = self.sa[a] - self.sa[b]
        if r == self.MBIG:
            r -= 1
        if r < 0:
            r += self.MBIG
        self.sa[a] = r
        self.inext, self.inextp = a, b
        return r

    def next_double(self):
        return self._sample() * (1.0 / self.MBIG)


def clamp(v, a, b):
    return a if v < a else b if v > b else v


def round_to_int(x):  # Mathf.RoundToInt = pembulatan banker
    return int(round(x))


# ----------------------------------------------------------------------------- data
TOWERS, ENEMIES, HEROES, STAGES, WAVECFG = dbparse.load()


def tower_level(kind, level, branch):
    t = TOWERS[kind]
    if level <= 3:
        return t["base"][level - 1]
    return (t["B"] if branch == 2 else t["A"])[level - 4]


def E(eid):
    return ENEMIES[eid]


def ev(d, k, default=0):
    return d.get(k, default)


# ----------------------------------------------------------------------------- generator gelombang (port DB.MakeWave)
# Parameter kurva gelombang
WAVE = WAVECFG  # dibaca dari Database.cs


def make_wave(st, w, diff):
    rng = NetRandom(st["seed"] * 1000 + w * 17 + 3)
    pool = st["pool"]
    pc = len(st["paths"])
    endless = st["endless"]
    intro_every = 2 if endless else max(2, (st["waveCount"] - 2) // max(1, len(pool)))
    unlocked = clamp(1 + w // intro_every, 1, len(pool))
    new_enemy = None
    if w > 0 and w % intro_every == 0 and (w // intro_every) < len(pool):
        new_enemy = pool[unlocked - 1]
    diff_mul = {0: 0.8, 1: 1.0, 2: 1.1}[diff]
    stage_mul = 1 + WAVE["endlessK"] * w if endless else 1 + WAVE["stageK"] * st["index"]
    budget = (WAVE["base"] + WAVE["lin"] * w + WAVE["quad"] * w * w) * stage_mul * BUDGET.get(st["index"], st["budgetMul"]) * diff_mul
    groups_n = 1 if w < 2 else (2 if w < 6 else 3)
    groups, delay, prev = [], 0.0, None
    for g in range(groups_n):
        share = budget / groups_n
        if g == 0 and new_enemy is not None:
            eid = new_enemy
            share *= WAVE["introShare"]  # perkenalan musuh baru lebih ringan
        else:
            r = rng.next_double()
            idx = int((r ** WAVE["bias"]) * unlocked)
            eid = pool[clamp(idx, 0, unlocked - 1)]
            if eid == prev and unlocked > 1:  # hindari gelombang yang seragam
                eid = pool[(idx + 1 + int(rng.next_double() * (unlocked - 1))) % unlocked]
        prev = eid
        ed = E(eid)
        twin = pc > 1 and g == 0 and w >= 3
        main_share = share * (1 - WAVE["twinShare"]) if twin else share
        count = min(max(1, round_to_int(main_share / ed["threat"])), 40)
        interval = clamp(1.2 / ed["speed"], 0.35, 1.4) * (2.2 if ed["threat"] >= 25 else 1.0)
        groups.append(dict(id=eid, count=count, interval=interval, delay=delay, path=(g + w) % pc))
        if twin:
            groups.append(dict(id=eid, count=max(1, round_to_int(share * WAVE["twinShare"] / ed["threat"])), interval=interval, delay=delay + 1.5, path=(g + w + 1) % pc))
        delay += count * interval * 0.55 + 2
    last = (not endless) and w == st["waveCount"] - 1
    endless_boss = endless and w > 0 and (w + 1) % 10 == 0
    boss = None
    if (last and st["bossId"]) or endless_boss:
        boss = st["bossId"]
        if endless_boss:
            boss = ["buto_ijo", "raja_genderuwo", "calon_arang"][((w + 1) // 10 - 1) % 3]
        groups.append(dict(id=boss, count=1, interval=1, delay=delay + 2, path=0))
    return groups, new_enemy, boss


HPMUL = {}
BUDGET = {}
ENDLESS_HP = [0.06, 0.003]


def hp_mul(st, w, diff):
    d = {0: 0.8, 1: 1.0, 2: 1.2}[diff]
    if st["endless"]:
        return d * (1 + ENDLESS_HP[0] * w + ENDLESS_HP[1] * w * w)
    return d * HPMUL.get(st["index"], st["hpMul"]) * (1 + 0.025 * w)


# ----------------------------------------------------------------------------- peta
class Level:
    def __init__(self, st):
        self.w, self.h = st["w"], st["h"]
        W, H = self.w, self.h
        grid = [[0] * H for _ in range(W)]
        for (x0, y0, ww, hh) in st["water"]:
            for x in range(x0, x0 + ww):
                for z in range(y0, y0 + hh):
                    if 0 <= x < W and 0 <= z < H:
                        grid[x][z] = 2
        self.paths, self.cum = [], []
        for wp in st["paths"]:
            pts = []
            for i, (x, z) in enumerate(wp):
                pts.append(self.t2w(x, z))
                if i == 0:
                    continue
                ax, az = wp[i - 1]
                steps = max(abs(x - ax), abs(z - az))
                for s in range(steps + 1):
                    px = ax + int(math.copysign(1, x - ax)) * min(s, abs(x - ax)) if x != ax else ax
                    pz = az + int(math.copysign(1, z - az)) * min(s, abs(z - az)) if z != az else az
                    if 0 <= px < W and 0 <= pz < H:
                        grid[px][pz] = 1
            d0 = norm(sub(pts[0], pts[1]))
            pts[0] = add(pts[0], mul(d0, 1.5))
            d1 = norm(sub(pts[-1], pts[-2]))
            pts[-1] = add(pts[-1], mul(d1, 1.0))
            c = [0.0]
            for i in range(1, len(pts)):
                c.append(c[-1] + dist(pts[i - 1], pts[i]))
            self.paths.append(pts)
            self.cum.append(c)
        self.grid = grid
        self.spots = self.pick_spots(st)

    def t2w(self, x, z):
        return (x - (self.w - 1) / 2.0, z - (self.h - 1) / 2.0)

    def length(self, p):
        return self.cum[p][-1]

    def point(self, p, d):
        pts, c = self.paths[p], self.cum[p]
        if d <= 0:
            return pts[0]
        for i in range(1, len(c)):
            if d <= c[i]:
                seg = c[i] - c[i - 1]
                t = (d - c[i - 1]) / seg if seg > 0 else 0
                return lerp(pts[i - 1], pts[i], t)
        return pts[-1]

    def closest(self, p):
        best, bp = 1e9, p
        for pts in self.paths:
            for i in range(1, len(pts)):
                a, b = pts[i - 1], pts[i]
                ab = sub(b, a)
                t = clamp(dot(sub(p, a), ab) / max(1e-4, dot(ab, ab)), 0, 1)
                q = add(a, mul(ab, t))
                dd = dist(q, p)
                if dd < best:
                    best, bp = dd, q
        return bp

    def pick_spots(self, st):
        rnd = random.Random(st["seed"])
        W, H, g = self.w, self.h, self.grid
        cands = []
        for x in range(1, W - 1):
            for z in range(1, H - 1):
                if g[x][z] != 0:
                    continue
                adj, cover = False, 0
                for dx in range(-3, 4):
                    for dz in range(-3, 4):
                        nx, nz = x + dx, z + dz
                        if not (0 <= nx < W and 0 <= nz < H) or g[nx][nz] != 1:
                            continue
                        if max(abs(dx), abs(dz)) == 1:
                            adj = True
                        if math.hypot(dx, dz) <= 3:
                            cover += 1
                if adj:
                    cands.append(((x, z), cover + rnd.random() * 3))
        cands.sort(key=lambda c: -c[1])
        spots = []
        for (t, _) in cands:
            if len(spots) >= st["spotCount"]:
                break
            if any(max(abs(s[0] - t[0]), abs(s[1] - t[1])) < 2 for s in spots):
                continue
            spots.append(t)
        return [self.t2w(*s) for s in spots]


def sub(a, b): return (a[0] - b[0], a[1] - b[1])
def add(a, b): return (a[0] + b[0], a[1] + b[1])
def mul(a, k): return (a[0] * k, a[1] * k)
def dot(a, b): return a[0] * b[0] + a[1] * b[1]
def dist(a, b): return math.hypot(a[0] - b[0], a[1] - b[1])
def dist2(a, b): return (a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2
def lerp(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
def norm(a):
    m = math.hypot(*a)
    return (a[0] / m, a[1] / m) if m > 0 else (0, 0)


# ----------------------------------------------------------------------------- entitas
class Enemy:
    def __init__(self, b, eid, path, d0):
        self.d = E(eid)
        self.id = eid
        self.path, self.dist = path, d0
        m = hp_mul(b.st, max(0, b.wave), b.diff)
        self.hp = self.maxhp = self.d["hp"] * m
        self.dmgScale = math.sqrt(m)
        self.slow = self.slowT = self.stunT = self.poisonDps = self.poisonT = 0
        self.shield = 0
        self.shieldT = 1
        self.healT = ev(self.d, "healInterval")
        self.spawnT = ev(self.d, "spawnInterval")
        self.stompT = ev(self.d, "stompInterval") * 0.6
        self.atkT = 0
        self.blocker = None
        self.dead = self.escaped = self.enraged = False
        self.pos = b.lvl.point(path, d0)
        self.flying = ev(self.d, "flying", False)
        self.boss = ev(self.d, "boss", False)
        self.size = ev(self.d, "size", 1.0)

    @property
    def active(self):
        return not self.dead and not self.escaped


class Unit:
    def __init__(self, home, hp, dmg, armor, interval, regen, engage, respawn, life=-1, hero=False):
        self.home, self.pos = home, home
        self.hp = self.maxhp = hp
        self.dmg, self.armor, self.interval, self.regen, self.engage = dmg, armor, interval, regen, engage
        self.respawn, self.respawnT, self.life = respawn, 0, life
        self.dead, self.target, self.atkT, self.stunT, self.hero = False, None, 0, 0, hero


class Tower:
    def __init__(self, kind, spot):
        self.kind, self.spot = kind, spot
        self.level, self.branch = 1, 0
        self.spent = TOWERS[kind]["base"][0]["cost"]
        self.cd = 0.3
        self.shots = 0
        self.soldiers = []
        self.rally = None

    @property
    def L(self):
        return tower_level(self.kind, self.level, self.branch)

    def next_cost(self):
        if self.level < 3:
            return TOWERS[self.kind]["base"][self.level]["cost"]
        if self.level == 4:
            return (TOWERS[self.kind]["B"] if self.branch == 2 else TOWERS[self.kind]["A"])[1]["cost"]
        return None


# ----------------------------------------------------------------------------- pertempuran
class Battle:
    def __init__(self, st, diff, pusaka, ai):
        self.st, self.diff, self.pusaka, self.ai = st, diff, set(pusaka), ai
        self.lvl = Level(st)
        self.gold = st["startGold"] + (60 if "kerajaan1" in self.pusaka else 0)
        lives = st["lives"] + (3 if "kerajaan2" in self.pusaka else 0)
        if diff == 2:
            lives = 10
        if diff == 0:
            lives += 10
        self.lives = self.maxLives = lives
        self.bounty = 1.12 if "kerajaan3" in self.pusaka else 1.0
        self.enemies, self.pending, self.towers, self.units, self.fires = [], [], [], [], []
        self.wave = -1
        self.countdown = -1
        self.spawning = False
        self.active_groups = []
        self.t = 0
        self.leaks = {}
        self.petirT, self.balaT = 8, 3
        cd = 0.8 if "mantra3" in self.pusaka else 1.0
        self.petirCd, self.balaCd = 45 * cd, 18 * cd
        # hero (Gatotkaca level 1)
        h = HEROES["gatotkaca"]
        mid = self.lvl.length(0) * 0.45
        hp = self.lvl.point(0, mid)
        self.hero = Unit(hp, h["hp"], h["dmg"], h["armor"], h["interval"], 12, 1.7, 14, hero=True)
        self.heroSkillT = 3
        self.units.append(self.hero)
        self.kills = 0
        self.free_spots = list(self.lvl.spots)
        # urutkan titik bangun dari cakupan jalur terbaik
        samples = []
        for p in range(len(self.lvl.paths)):
            d = 0
            while d < self.lvl.length(p):
                samples.append(self.lvl.point(p, d))
                d += 0.3
        self.free_spots.sort(key=lambda s: -sum(1 for q in samples if dist2(q, s) < 9))
        self.build_i = 0
        self.thinkT = 0

    # ------------------------------------------------------------- modifier Pusaka
    def has(self, k):
        return k in self.pusaka

    def trange(self, t):
        r = t.L["range"]
        if t.kind == "Panah" and self.has("panah1"):
            r *= 1.1
        if t.kind == "Dukun" and self.has("dukun2"):
            r *= 1.1
        return r

    def tdmg(self, t):
        d = ev(t.L, "damage")
        if t.kind == "Panah" and self.has("panah2"):
            d *= 1.15
        if t.kind == "Meriam" and self.has("meriam2"):
            d *= 1.15
        if t.kind == "Dukun" and self.has("dukun1"):
            d *= 1.15
        return d

    # ------------------------------------------------------------- damage
    def damage(self, e, amt, typ, can_dodge=True):
        if not e.active or amt <= 0:
            return 0
        if can_dodge and ev(e.d, "dodge") > 0 and random.random() < e.d["dodge"]:
            return 0
        if typ == "F":
            amt *= 1 - ev(e.d, "armor")
        elif typ == "M":
            amt *= 1 - ev(e.d, "mres")
        if e.shield > 0:
            a = min(e.shield, amt)
            e.shield -= a
            amt -= a
            if amt <= 0:
                return 0
        e.hp -= amt
        if e.hp <= 0:
            e.dead = True
            self.kill(e)
        return amt

    def stun(self, e, t):
        if e.active:
            e.stunT = max(e.stunT, t if not e.boss else t * 0.3)

    def slow(self, e, s, t):
        if s >= e.slow:
            e.slow = s * (0.5 if e.boss else 1)
        e.slowT = max(e.slowT, t)

    def kill(self, e):
        self.gold += round_to_int(e.d["bounty"] * self.bounty)
        self.kills += 1
        if ev(e.d, "splitId", None):
            for i in range(e.d["splitCount"]):
                self.spawn(e.d["splitId"], e.path, max(0, e.dist - 0.25 * i))

    def spawn(self, eid, path, d0):
        self.pending.append(Enemy(self, eid, min(path, len(self.lvl.paths) - 1), d0))

    # ------------------------------------------------------------- gelombang
    @property
    def last_started(self):
        return (not self.st["endless"]) and self.wave >= self.st["waveCount"] - 1

    def start_wave(self):
        self.wave += 1
        self.countdown = -1
        self.spawning = True
        groups, _, _ = make_wave(self.st, self.wave, self.diff)
        self.active_groups = [dict(g, spawned=0, t=g["delay"]) for g in groups]

    def call_wave(self):
        if self.last_started or self.spawning:
            return
        if self.wave >= 0 and self.countdown > 0:
            self.gold += math.ceil(self.countdown * 1.5)
            self.petirT -= self.countdown * 0.5
            self.balaT -= self.countdown * 0.5
        self.start_wave()

    def tick_waves(self):
        if self.spawning:
            anyg = False
            for g in self.active_groups:
                if g["spawned"] >= g["count"]:
                    continue
                anyg = True
                g["t"] -= DT
                while g["t"] <= 0 and g["spawned"] < g["count"]:
                    self.spawn(g["id"], g["path"], 0)
                    g["spawned"] += 1
                    g["t"] += g["interval"]
            if not anyg:
                self.spawning = False
                if not self.last_started:
                    self.countdown = 20
        elif self.countdown > 0:
            self.countdown -= DT
            if self.countdown <= 0:
                self.start_wave()

    # ------------------------------------------------------------- AI pemain
    BUILD_ORDER = ["Panah", "Pendekar", "Meriam", "Dukun", "Panah", "Meriam", "Dukun", "Panah", "Pendekar", "Meriam", "Dukun", "Panah"]
    BRANCH = {"Panah": 2, "Meriam": 1, "Dukun": 1, "Pendekar": 1}

    def think(self):
        # panggil gelombang lebih awal saat peta kosong
        if self.wave < 0 or (self.countdown > 0 and not any(e.active for e in self.enemies) and self.ai >= 1):
            self.call_wave()
        for _ in range(4):
            want_build = self.free_spots and len(self.towers) < 3 + (self.wave + 1) * (0.75 if self.ai >= 1 else 0.9)
            if want_build:
                kind = self.choose_kind() if self.ai >= 1 else self.BUILD_ORDER[self.build_i % len(self.BUILD_ORDER)]
                cost = TOWERS[kind]["base"][0]["cost"]
                if self.gold >= cost:
                    t = Tower(kind, self.free_spots.pop(0))
                    self.gold -= cost
                    if kind == "Pendekar":
                        t.rally = self.lvl.closest(t.spot)
                    self.towers.append(t)
                    self.build_i += 1
                    continue
                if len(self.towers) < 2:
                    return
            # upgrade menara level terendah
            cands = [t for t in self.towers if t.level < 5]
            if not cands:
                return
            if self.ai >= 1:
                # pemain cakap: kembangkan menara terbaik sampai cabang, lalu yang berikutnya
                t = min(cands, key=lambda t: (0 if t.level < 3 else 1, t.level if t.level < 3 else -t.level, self.towers.index(t)))
            else:
                t = min(cands, key=lambda t: (t.level, self.towers.index(t)))
            if t.level == 3:
                br = self.BRANCH[t.kind]
                cost = TOWERS[t.kind]["B" if br == 2 else "A"][0]["cost"]
                if self.gold < cost:
                    return
                self.gold -= cost
                t.spent += cost
                t.branch, t.level = br, 4
            else:
                cost = t.next_cost()
                if self.gold < cost:
                    return
                self.gold -= cost
                t.spent += cost
                t.level += 1
            for s in t.soldiers:
                if s in self.units:
                    self.units.remove(s)
                if s.target and s.target.blocker is s:
                    s.target.blocker = None
            t.soldiers = []

    def choose_kind(self):
        """Pilih menara sesuai komposisi 2 gelombang berikutnya (pemain melihat pratinjau gelombang)."""
        air = armor = mres = tot = 0.0
        for w in (self.wave + 1, self.wave + 2):
            if not self.st["endless"] and w >= self.st["waveCount"]:
                continue
            groups, _, _ = make_wave(self.st, w, self.diff)
            for g in groups:
                d = E(g["id"])
                th = d["threat"] * g["count"]
                tot += th
                if ev(d, "flying", False):
                    air += th
                if ev(d, "armor") >= 0.3:
                    armor += th
                if ev(d, "mres") >= 0.4:
                    mres += th
        if tot <= 0:
            tot = 1
        air, armor, mres = air / tot, armor / tot, mres / tot
        cnt = {k: sum(1 for t in self.towers if t.kind == k) for k in TOWERS}
        score = {
            "Panah": 1.0 + 2.0 * air + 0.8 * mres,
            "Dukun": 0.9 + 1.2 * air + 2.0 * armor - 1.5 * mres,
            "Meriam": 1.1 * (1 - air) - 0.5 * armor,
            "Pendekar": 0.9 * (1 - air) if cnt["Pendekar"] < len(self.lvl.paths) + 1 else -9,
        }
        for k in score:
            score[k] -= 0.35 * cnt[k]
        return max(score, key=score.get)

    def cast_spells(self):
        act = [e for e in self.enemies if e.active]
        if not act:
            return
        if self.petirT <= 0:
            best, bn = None, 0
            for e in act:
                n = sum(1 for o in act if dist2(o.pos, e.pos) < 1.7 ** 2)
                if e.boss:
                    n += 5
                if n > bn:
                    bn, best = n, e
            if best and bn >= 4:
                self.petirT = self.petirCd
                dmg = (180 + 40 * self.st["index"]) * (1.4 if self.has("mantra1") else 1)
                if self.st["endless"]:
                    dmg *= 1 + 0.05 * self.wave
                for o in list(act):
                    if dist2(o.pos, best.pos) < 1.7 ** 2:
                        self.damage(o, dmg * 0.8, "T", False)  # 3 sambaran tidak selalu kena semua
                        self.stun(o, 0.6)
        if self.balaT <= 0:
            ground = [e for e in act if not e.flying]
            if ground:
                lead = max(ground, key=lambda e: e.dist)
                self.balaT = self.balaCd
                n = 3 if self.has("mantra2") else 2
                i = self.st["index"]
                for _ in range(n):
                    self.units.append(Unit(lead.pos, 90 + 30 * i, 7 + 3 * i, 0.1, 0.9, 4, 1.4, 0, life=16))

    # ------------------------------------------------------------- tick
    def tick(self):
        self.t += DT
        if self.pending:
            self.enemies.extend(self.pending)
            self.pending = []
        self.tick_waves()
        self.petirT -= DT
        self.balaT -= DT
        self.thinkT -= DT
        if self.thinkT <= 0:
            self.thinkT = 1.0
            self.think()
            self.cast_spells()
        for e in self.enemies:
            self.tick_enemy(e)
        for t in self.towers:
            self.tick_tower(t)
        self.tick_hero_skill()
        for u in self.units:
            self.tick_unit(u)
        for f in self.fires:
            f["life"] -= DT
            for e in self.enemies:
                if e.active and not e.flying and dist2(e.pos, f["pos"]) < f["r"] ** 2:
                    self.damage(e, f["dps"] * DT, "T", False)
        self.fires = [f for f in self.fires if f["life"] > 0]
        for e in self.enemies:
            if not e.active and e.blocker is not None:
                if e.blocker.target is e:
                    e.blocker.target = None
                e.blocker = None
        for u in self.units:
            if u.target is not None and not u.target.active:
                u.target = None
        self.enemies = [e for e in self.enemies if e.active]
        self.units = [u for u in self.units if not (u.life >= 0 and u.dead)]

    def tick_enemy(self, e):
        if not e.active:
            return
        d = e.d
        if ev(d, "regen") > 0 and e.poisonT <= 0:
            e.hp = min(e.maxhp, e.hp + d["regen"] * e.dmgScale * DT)
        if e.poisonT > 0:
            e.poisonT -= DT
            self.damage(e, e.poisonDps * DT, "T", False)
            if not e.active:
                return
        if e.slowT > 0:
            e.slowT -= DT
            if e.slowT <= 0:
                e.slow = 0
        if ev(d, "shield") > 0:
            e.shieldT -= DT
            if e.shieldT <= 0:
                e.shield = d["shield"] * e.dmgScale
                e.shieldT = d["shieldInterval"]
        if ev(d, "healAmount") > 0:
            e.healT -= DT
            if e.healT <= 0:
                e.healT = d["healInterval"]
                for o in self.enemies:
                    if o.active and o.hp < o.maxhp and dist2(o.pos, e.pos) <= d["healRadius"] ** 2:
                        o.hp = min(o.maxhp, o.hp + d["healAmount"] * e.dmgScale)
        if ev(d, "spawnCount") > 0:
            e.spawnT -= DT
            if e.spawnT <= 0:
                e.spawnT = d["spawnInterval"]
                for i in range(d["spawnCount"]):
                    self.spawn(d["spawnId"], e.path, max(0, e.dist - 0.4 - i * 0.3))
        if ev(d, "stompDmg") > 0:
            e.stompT -= DT
            if e.stompT <= 0:
                hit = False
                for u in self.units:
                    if not u.dead and dist2(u.pos, e.pos) <= d["stompRadius"] ** 2:
                        self.unit_damage(u, d["stompDmg"] * e.dmgScale)
                        u.stunT = max(u.stunT, d["stompStun"])
                        hit = True
                e.stompT = d["stompInterval"] if hit else 0.5
        if ev(d, "enrageAt") > 0 and not e.enraged and e.hp < e.maxhp * d["enrageAt"]:
            e.enraged = True
        if e.blocker is not None and (e.blocker.dead or e.blocker.target is not e):
            e.blocker = None
        if e.stunT > 0:
            e.stunT -= DT
            return
        if e.blocker is not None and not e.flying:
            e.atkT -= DT
            if e.atkT <= 0:
                e.atkT = ev(d, "meleeInterval", 1.0)
                self.unit_damage(e.blocker, ev(d, "meleeDmg", 4) * e.dmgScale * (1.5 if e.enraged else 1))
            return
        spd = d["speed"] * (1 - e.slow) * (1.6 if e.enraged else 1)
        e.dist += spd * DT
        if e.dist >= self.lvl.length(e.path):
            e.escaped = True
            self.lives -= ev(d, "lives", 1)
            self.gold = max(0, self.gold - ev(d, "stealGold"))
            self.leaks[self.wave] = self.leaks.get(self.wave, 0) + ev(d, "lives", 1)
            return
        e.pos = self.lvl.point(e.path, e.dist)

    def unit_damage(self, u, amt):
        if u.dead:
            return
        u.hp -= amt * (1 - u.armor)
        if u.hp <= 0:
            u.dead = True
            u.respawnT = u.respawn
            if u.target is not None and u.target.blocker is u:
                u.target.blocker = None
            u.target = None

    def tick_hero_skill(self):
        h = self.hero
        self.heroSkillT -= DT
        if h.dead or self.heroSkillT > 0:
            return
        near = [e for e in self.enemies if e.active and not e.flying and dist2(e.pos, h.pos) < 2.2 ** 2]
        if len(near) >= 2 or any(e.boss for e in near):
            self.heroSkillT = 18
            for e in near:
                self.damage(e, 130, "F", False)
                self.stun(e, 2)

    def tick_unit(self, u):
        if u.dead:
            if u.life >= 0:
                return
            u.respawnT -= DT
            if u.respawnT <= 0:
                u.dead, u.hp, u.pos = False, u.maxhp, u.home
            return
        if u.life >= 0:
            u.life -= DT
            if u.life <= 0:
                self.unit_damage(u, 1e9)
                return
        if u.stunT > 0:
            u.stunT -= DT
            return
        if u.target is not None and (not u.target.active or dist2(u.target.pos, u.home) > (u.engage + 1.2) ** 2):
            if u.target.blocker is u:
                u.target.blocker = None
            u.target = None
        if u.target is None:
            best, bd, bfree = None, 1e9, False
            for e in self.enemies:
                if not e.active or e.flying:
                    continue
                dd = dist2(e.pos, u.home)
                if dd > u.engage ** 2:
                    continue
                free = e.blocker is None
                if (free and not bfree) or (free == bfree and dd < bd):
                    best, bd, bfree = e, dd, free
            u.target = best
        if u.target is not None:
            e = u.target
            if e.blocker is None:
                e.blocker = u
            u.pos = e.pos
            u.atkT -= DT
            if u.atkT <= 0:
                u.atkT = u.interval
                self.damage(e, u.dmg, "F", True)
        else:
            u.pos = u.home
            u.hp = min(u.maxhp, u.hp + u.regen * DT)

    def tick_tower(self, t):
        L = t.L
        if t.kind == "Pendekar":
            if len(t.soldiers) < L["soldiers"]:
                t.cd -= DT
                if t.cd <= 0:
                    t.cd = 0.6
                    hp = L["soldierHp"] * (1.2 if self.has("pendekar1") else 1)
                    armor = min(0.8, ev(L, "soldierArmor") + (0.1 if self.has("pendekar2") else 0))
                    rs = 10 * (0.7 if self.has("pendekar3") else 1)
                    u = Unit(t.rally, hp, L["soldierDmg"], armor, ev(L, "soldierInterval", 1), ev(L, "soldierRegen", 4),
                             min(1.4, self.trange(t) * 0.55), rs)
                    t.soldiers.append(u)
                    self.units.append(u)
            return
        t.cd -= DT
        if t.cd > 0:
            return
        r2 = self.trange(t) ** 2
        hits_air = TOWERS[t.kind].get("hitsAir", False)
        best = None
        for e in self.enemies:
            if not e.active or (e.flying and not hits_air):
                continue
            if dist2(e.pos, t.spot) > r2:
                continue
            rem = self.lvl.length(e.path) - e.dist
            if best is None or rem < best[0]:
                best = (rem, e)
        if best is None:
            return
        tgt = best[1]
        interval = L["interval"] * (0.85 if t.kind == "Meriam" and self.has("meriam3") else 1)
        t.cd = interval
        t.shots += 1
        dmg = self.tdmg(t)
        if t.kind == "Panah":
            crit = ev(L, "critChance") * (1.5 if self.has("panah3") else 1)
            if crit > 0 and random.random() < crit:
                dmg *= L["critMult"]
            self.damage(tgt, dmg, "F", True)
            if ev(L, "poisonDps") > 0 and tgt.active:
                pd = L["poisonDps"] * (1.5 if self.has("panah3") else 1)
                tgt.poisonDps = max(tgt.poisonDps if tgt.poisonT > 0 else 0, pd)
                tgt.poisonT = max(tgt.poisonT, L["poisonDur"])
            if ev(L, "slow") > 0 and tgt.active:
                self.slow(tgt, L["slow"], L["slowDur"])
        elif t.kind == "Meriam":
            splash = L["splash"] * (1.15 if self.has("meriam1") else 1)
            c = tgt.pos
            for e in self.enemies:
                if not e.active or e.flying or dist2(e.pos, c) > splash ** 2:
                    continue
                fall = 1 - 0.4 * dist(e.pos, c) / max(0.1, splash)
                self.damage(e, dmg * fall, "F", False)
                if ev(L, "stunChance") > 0 and random.random() < L["stunChance"]:
                    self.stun(e, L["stunDur"])
            if ev(L, "burnDps") > 0:
                self.fires.append(dict(pos=c, r=splash * 0.8, dps=L["burnDps"], life=L["burnDur"]))
        else:  # Dukun
            if t.branch == 1:
                chains = L["chains"] + (1 if self.has("dukun3") else 0)
                hit, cur, d = [], tgt, dmg
                for _ in range(chains):
                    if cur is None:
                        break
                    hit.append(cur)
                    p = cur.pos
                    self.damage(cur, d, "M", True)
                    d *= 0.85
                    nxt, nd = None, 2.2 ** 2
                    for e in self.enemies:
                        if e.active and e not in hit:
                            dd = dist2(e.pos, p)
                            if dd < nd:
                                nd, nxt = dd, e
                    cur = nxt
            else:
                splash = ev(L, "splash")
                freeze = ev(L, "freezeEvery") > 0 and t.shots % L["freezeEvery"] == 0
                if splash > 0:
                    for e in list(self.enemies):
                        if not e.active or dist2(e.pos, tgt.pos) > splash ** 2:
                            continue
                        self.damage(e, dmg if e is tgt else dmg * 0.5, "M", True)
                        if e.active:
                            self.slow(e, L["slow"], L["slowDur"] + (0.5 if self.has("dukun3") else 0))
                            if freeze:
                                self.stun(e, L["freezeDur"])
                else:
                    self.damage(tgt, dmg, "M", True)

    # ------------------------------------------------------------- jalankan
    def run(self, max_time=4000):
        while self.t < max_time:
            self.tick()
            if self.lives <= 0:
                return False
            if self.last_started and not self.spawning and not self.enemies and not self.pending:
                return True
        return False


# ----------------------------------------------------------------------------- laporan
PUSAKA_BY_STAGE = [
    [], ["kerajaan1"], ["kerajaan1", "panah1", "dukun1"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1", "meriam2", "pendekar2"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1", "meriam2", "pendekar2", "panah3", "kerajaan3"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1", "meriam2", "pendekar2", "panah3", "kerajaan3", "dukun3", "meriam3"],
    ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1", "meriam2", "pendekar2", "panah3", "kerajaan3", "dukun3", "meriam3"],
]


def run_stage(si, diff, pusaka, ai=1, seeds=3, verbose=False):
    st = STAGES[si]
    res = []
    for s in range(seeds):
        random.seed(1000 + s)
        b = Battle(st, diff, PUSAKA_BY_STAGE[si] if pusaka else [], ai)
        won = b.run(max_time=1500 if st["endless"] else 4000)
        res.append((won, b))
    if verbose:
        b = res[0][1]
        print("  bocor per gelombang:", dict(sorted(b.leaks.items())))
        print("  menara:", [(t.kind[:3], t.level, t.branch) for t in b.towers])
    return res


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--diff", type=int, nargs="*", default=[1])
    ap.add_argument("--stage", type=int, nargs="*")
    ap.add_argument("--pusaka", action="store_true")
    ap.add_argument("--ai", type=int, default=1, help="0 = pemain santai, 1 = pemain cakap")
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("-v", action="store_true")
    a = ap.parse_args()
    names = {0: "Santai", 1: "Normal", 2: "Neraka"}
    stages = a.stage if a.stage is not None else range(len(STAGES))
    print("%-22s %-7s %-6s %-10s %-9s %s" % ("Stage", "Mode", "Menang", "Sisa nyawa", "Gel.", "Gelombang terberat (bocor)"))
    for si in stages:
        st = STAGES[si]
        for d in a.diff:
            res = run_stage(si, d, a.pusaka, a.ai, a.seeds, a.v)
            wins = sum(1 for w, _ in res if w)
            lives = [b.lives for _, b in res]
            waves = [b.wave + 1 for _, b in res]
            worst = {}
            for _, b in res:
                for k, v in b.leaks.items():
                    worst[k + 1] = worst.get(k + 1, 0) + v
            top = sorted(worst.items(), key=lambda kv: -kv[1])[:3]
            tw = "-" if st["endless"] else st["waveCount"]
            print("%-22s %-7s %d/%-4d %-10s %-9s %s" % (
                st["name"][:22], names[d], wins, len(res),
                "/".join(str(max(0, l)) for l in lives) + " /" + str(res[0][1].maxLives),
                "%s/%s" % (max(waves), tw), ", ".join("g%d:%d" % kv for kv in top) or "-"))


if __name__ == "__main__":
    main()
