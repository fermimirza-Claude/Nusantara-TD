"""
Simulator balancing Nusantara TD (v2).

Memainkan setiap stage secara otomatis dengan "pemain AI" yang membangun & meng-upgrade menara,
memakai hero dan mantra, lalu melaporkan apakah stage dimenangkan, sisa nyawa, dan gelombang
yang paling banyak membocorkan musuh.

Di-port dari kode C#:
- Generator gelombang (DB.MakeWave) + System.Random .NET: 1:1 (diverifikasi terhadap .NET).
- Statistik menara, musuh, hero, stage, dan konstanta gelombang: dibaca langsung dari Database.cs.
- Pertempuran: proyektil dengan waktu tempuh (panah 14, sihir 8, panah hero 13 unit/dtk; peluru meriam
  balistik 0.7 dtk ke posisi musuh yang diprediksi), offset lateral musuh, pendekar/hero yang berjalan
  ke musuh, 3 hero dengan jurusnya, Petir Batara 3 sambaran, Bala Bantuan.
Perkiraan yang tersisa: posisi hero tidak dipindah-pindah oleh AI, AI tidak memakai titik kumpul manual.

Pemakaian:
    python3 sim.py --kpi           # cek semua target KPI balancing
    python3 sim.py --heroes        # bandingkan Gatotkaca, Srikandi, Si Pitung
    python3 sim.py --diff 0 1 2    # Santai, Normal, Neraka
    python3 sim.py --pusaka        # dengan Pusaka sesuai progres wajar
    python3 sim.py --stage 1 --hero srikandi
"""
import argparse
import math
import random

import dbparse

DT = 0.05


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
    last = (not endless) and w == st["waveCount"] - 1
    endless_boss = endless and w > 0 and (w + 1) % 10 == 0
    boss_wave = bool((last and st["bossId"]) or endless_boss)
    if boss_wave:
        budget *= WAVE["bossShare"]
    groups_n = 1 if w < 2 else (2 if w < 6 else 3)
    groups, delay, prev, air_used = [], 0.0, None, False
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
            if air_used and E(eid).get("flying", False):  # maksimal satu grup terbang per gelombang
                for k in range(unlocked - 1, -1, -1):
                    if not E(pool[k]).get("flying", False):
                        eid = pool[k]
                        break
        if E(eid).get("flying", False):
            air_used = True
        prev = eid
        ed = E(eid)
        twin = pc > 1 and g == 0 and w >= 3
        main_share = share * (1 - WAVE["twinShare"]) if twin else share
        count = min(max(1, round_to_int(main_share / ed["threat"])), 40)
        interval = clamp(1.2 / ed["speed"], 0.35, 1.4) * (2.2 if ed["threat"] >= 25 else 1.0)
        groups.append(dict(id=eid, count=count, interval=interval, delay=delay, path=(g + w) % pc))
        if twin:
            groups.append(dict(id=eid, count=max(1, round_to_int(share * WAVE["twinShare"] / ed["threat"])), interval=interval, delay=delay + 1.5, path=(g + w + 1) % pc))
        delay += count * interval * WAVE["gapMul"] + WAVE["gapAdd"]
    boss = None
    if boss_wave:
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

    def point_dir(self, p, d):
        """Level.PathPoint: titik di jalur + arah segmen."""
        pts, c = self.paths[p], self.cum[p]
        if d <= 0:
            dr = norm(sub(pts[1], pts[0]))
            return add(pts[0], mul(dr, d)), dr
        for i in range(1, len(c)):
            if d <= c[i]:
                seg = c[i] - c[i - 1]
                t = (d - c[i - 1]) / seg if seg > 0 else 0
                return lerp(pts[i - 1], pts[i], t), norm(sub(pts[i], pts[i - 1]))
        return pts[-1], norm(sub(pts[-1], pts[-2]))

    def clamp(self, p):
        return (clamp(p[0], -self.w / 2 + 0.3, self.w / 2 - 0.3), clamp(p[1], -self.h / 2 + 0.3, self.h / 2 - 0.3))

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
        self.flying = ev(self.d, "flying", False)
        self.boss = ev(self.d, "boss", False)
        self.size = ev(self.d, "size", 1.0)
        self.speed = self.d["speed"]
        # Enemy.cs: offset lateral acak ±0.28 (boss di tengah jalur)
        self.offset = 0.0 if self.boss else b.rng.uniform(-0.28, 0.28)
        self.dir = (1.0, 0.0)
        self.pos = (0.0, 0.0)
        self.update_pos(b.lvl)

    def update_pos(self, lvl):
        p, d = lvl.point_dir(self.path, self.dist)
        self.dir = d
        self.pos = (p[0] - d[1] * self.offset, p[1] + d[0] * self.offset)

    @property
    def active(self):
        return not self.dead and not self.escaped


class Unit:
    """Pendekar, militia, dan hero (Units.cs). Bergerak dengan kecepatan nyata, bukan teleport."""

    def __init__(self, home, spawn, hp, dmg, armor, interval, regen, engage, respawn, speed=2.2, reach=0.55,
                 life=-1, hero=None, ranged=False):
        self.home, self.pos, self.spawn = home, spawn, spawn
        self.hp = self.maxhp = hp
        self.dmg, self.armor, self.interval, self.regen, self.engage = dmg, armor, interval, regen, engage
        self.respawn, self.respawnT, self.life = respawn, 0, life
        self.speed, self.reach, self.ranged = speed, reach, ranged
        self.dead, self.target, self.atkT, self.stunT = False, None, 0, 0
        self.hero = hero  # HeroDef dict bila hero

    def move_to(self, p, dt):
        d = dist(self.pos, p)
        step = self.speed * dt
        self.pos = p if d <= step else add(self.pos, mul(sub(p, self.pos), step / d))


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


class Projectile:
    """Projectile di Towers.cs: homing (target) atau balistik (titik jatuh). Efek hanya saat tiba."""

    def __init__(self, pos, speed=0.0, target=None, land=None, flight=0.0, on_hit=None):
        self.pos, self.speed, self.target, self.land = pos, speed, target, land
        self.flight, self.t, self.on_hit, self.done = flight, 0.0, on_hit, False
        self.start = pos


def hero_level_for_stage(si):
    """Perkiraan level hero alami saat pemain tiba di stage si (Meta.XpForLevel: (l-1)^2 * 120)."""
    xp = sum(60 + 15 * i + 120 for i in range(si))
    lvl = 1
    while lvl < 10 and xp >= (lvl * lvl) * 120:
        lvl += 1
    return lvl


# ----------------------------------------------------------------------------- pertempuran
class Battle:
    def __init__(self, st, diff, pusaka, ai, hero_id="gatotkaca", hero_level=None, seed=0):
        self.st, self.diff, self.pusaka, self.ai = st, diff, set(pusaka), ai
        self.rng = random.Random(seed)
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
        self.projectiles, self.delayed = [], []
        self.wave = -1
        self.countdown = -1
        self.spawning = False
        self.active_groups = []
        self.t = 0
        self.leaks = {}
        self.petirT, self.balaT = 8, 3
        cd = 0.8 if "mantra3" in self.pusaka else 1.0
        self.petirCd, self.balaCd = 45 * cd, 18 * cd
        # hero (Battle.Setup: 45% jalur pertama, bergeser 0.6 ke samping)
        h = HEROES[hero_id]
        self.heroLevel = hero_level if hero_level is not None else hero_level_for_stage(st["index"])
        m = 1 + 0.1 * (self.heroLevel - 1)
        p, d = self.lvl.point_dir(0, self.lvl.length(0) * 0.45)
        hp = self.lvl.clamp((p[0] - d[1] * 0.6, p[1] + d[0] * 0.6))
        ranged = h.get("ranged", False)
        self.hero = Unit(hp, hp, h["hp"] * m, h["dmg"] * m, h["armor"], h["interval"], 12 + 2 * self.heroLevel,
                         h["range"] if ranged else 1.7, 14, speed=h["speed"], reach=h["range"] if ranged else 0.6,
                         hero=h, ranged=ranged)
        self.heroSkillT = 3
        self.heroSkillCd = h["skillCd"] * (1 - 0.03 * (self.heroLevel - 1))
        self.units.append(self.hero)
        self.kills = 0
        self.free_spots = list(self.lvl.spots)
        samples = []
        for pi in range(len(self.lvl.paths)):
            dd = 0
            while dd < self.lvl.length(pi):
                samples.append(self.lvl.point(pi, dd))
                dd += 0.3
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

    # ------------------------------------------------------------- damage & status (Enemy.cs)
    def damage(self, e, amt, typ, can_dodge=True):
        if not e.active or amt <= 0:
            return 0
        if can_dodge and ev(e.d, "dodge") > 0 and self.rng.random() < e.d["dodge"]:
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

    def later(self, delay, fn):
        self.delayed.append([delay, fn])

    def shoot(self, frm, target, speed, on_hit):
        self.projectiles.append(Projectile(frm, speed=speed, target=target, on_hit=on_hit))

    def shoot_at(self, frm, land, flight, on_hit):
        self.projectiles.append(Projectile(frm, land=land, flight=flight, on_hit=on_hit))

    # ------------------------------------------------------------- gelombang (WaveManager)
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
            cands = [t for t in self.towers if t.level < 5]
            if not cands:
                return
            if self.ai >= 1:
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
            for s in t.soldiers:  # Tower.OnStatsChanged: prajurit diganti sesuai level baru
                if s in self.units:
                    self.units.remove(s)
                if s.target is not None and s.target.blocker is s:
                    s.target.blocker = None
            t.soldiers = []

    def choose_kind(self):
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
        tot = tot or 1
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
                n = sum(1 for o in act if dist2(o.pos, e.pos) < 1.7 ** 2) + (5 if e.boss else 0)
                if n > bn:
                    bn, best = n, e
            if best is not None and bn >= 4:
                self.cast_petir(best.pos)
        if self.balaT <= 0:
            ground = [e for e in act if not e.flying]
            if ground:
                self.cast_bala(max(ground, key=lambda e: e.dist).pos)

    def cast_petir(self, p):
        """Spells.CastPetir: 3 sambaran jatuh bergiliran di sekitar titik, radius 1.7, Murni + pingsan 0.6 dtk."""
        self.petirT = self.petirCd
        dmg = (180 + 40 * self.st["index"]) * (1.4 if self.has("mantra1") else 1)
        if self.st["endless"]:
            dmg *= 1 + 0.05 * self.wave
        for i in range(3):
            land = (p[0] + self.rng.uniform(-0.6, 0.6), p[1] + self.rng.uniform(-0.6, 0.6))

            def hit(q, dmg=dmg):
                for e in list(self.enemies):
                    if e.active and dist2(e.pos, q) < 1.7 ** 2:
                        self.damage(e, dmg / 3, "T", False)
                        self.stun(e, 0.6)
            self.shoot_at(land, land, 0.35 + i * 0.12, hit)

    def cast_bala(self, p):
        self.balaT = self.balaCd
        c = self.lvl.closest(p)
        if dist(c, p) > 1.2:
            c = self.lvl.clamp(p)
        n = 3 if self.has("mantra2") else 2
        i = self.st["index"]
        for k in range(n):
            a = k * math.pi * 2 / n
            home = (c[0] + math.cos(a) * 0.35, c[1] + math.sin(a) * 0.35)
            self.units.append(Unit(home, home, 90 + 30 * i, 7 + 3 * i, 0.1, 0.9, 4, 1.4, 0, life=16))

    # ------------------------------------------------------------- jurus hero (Hero.UseSkill)
    def tick_hero_skill(self):
        h = self.hero
        self.heroSkillT -= DT
        if h.dead or self.heroSkillT > 0:
            return
        m = 1 + 0.12 * (self.heroLevel - 1)
        skill = h.hero["skill"]
        act = [e for e in self.enemies if e.active]
        if skill == "HeroSkill.HantamanBumi":
            near = [e for e in act if not e.flying and dist2(e.pos, h.pos) < 2.2 ** 2]
            if len(near) >= 2 or any(e.boss for e in near):
                self.heroSkillT = self.heroSkillCd
                for e in near:
                    self.damage(e, 130 * m, "F", False)
                    self.stun(e, 2)
        elif skill == "HeroSkill.HujanPanah":
            best, bn = None, 0
            for e in act:
                if dist2(e.pos, h.pos) > 25:
                    continue
                n = sum(1 for o in act if dist2(o.pos, e.pos) < 1.4) + (3 if e.boss else 0)
                if n > bn:
                    bn, best = n, e
            if best is not None and bn >= 3:
                self.heroSkillT = self.heroSkillCd
                center = best.pos
                for i in range(10):
                    land = (center[0] + self.rng.uniform(-1.1, 1.1), center[1] + self.rng.uniform(-1.1, 1.1))

                    def hit(q, d=50 * m):
                        for e in list(self.enemies):
                            if e.active and dist2(e.pos, q) < 0.6:
                                self.damage(e, d, "F", False)
                    self.shoot_at(land, land, 0.5 + i * 0.07, hit)
        elif skill == "HeroSkill.GolokKilat":
            cur, hit = h.pos, []
            for _ in range(6):
                best, bd = None, 3.5 ** 2
                for e in act:
                    if e in hit:
                        continue
                    d2 = dist2(e.pos, cur)
                    if d2 < bd:
                        bd, best = d2, e
                if best is None:
                    break
                hit.append(best)
                cur = best.pos
            if len(hit) >= 3 or any(e.boss for e in hit):
                self.heroSkillT = self.heroSkillCd
                for e in hit:
                    self.damage(e, 110 * m, "F", False)
                self.release(h)
                h.pos = h.home = self.lvl.clamp(cur)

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
        for p in self.projectiles:
            self.tick_projectile(p)
        self.projectiles = [p for p in self.projectiles if not p.done]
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

    def tick_projectile(self, p):
        if p.done:
            return
        if p.land is not None:  # balistik: jatuh di titik tujuan setelah 'flight' detik
            p.t += DT
            if p.t >= p.flight:
                p.done = True
                p.on_hit(p.land)
            return
        tg = p.target
        goal = tg.pos if tg is not None and tg.active else p.pos
        d = dist(p.pos, goal)
        step = p.speed * DT
        if d <= step:
            p.done = True
            if tg is not None and tg.active:
                p.on_hit(goal)
            return
        if tg is None or not tg.active:  # Projectile.Tick: target hilang = proyektil lenyap tanpa efek
            p.done = True
            return
        p.pos = add(p.pos, mul(sub(goal, p.pos), step / d))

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
                    if o is not e and ev(o.d, "healAmount") > 0:
                        continue  # Enemy.cs: penyembuh tidak saling menyembuhkan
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
        e.dist += e.speed * (1 - e.slow) * (1.6 if e.enraged else 1) * DT
        if e.dist >= self.lvl.length(e.path):
            e.escaped = True
            self.lives -= ev(d, "lives", 1)
            self.gold = max(0, self.gold - ev(d, "stealGold"))
            self.leaks[self.wave] = self.leaks.get(self.wave, 0) + ev(d, "lives", 1)
            return
        e.update_pos(self.lvl)

    def unit_damage(self, u, amt):
        if u.dead:
            return
        u.hp -= amt * (1 - u.armor)
        if u.hp <= 0:
            u.dead = True
            u.respawnT = u.respawn
            self.release(u)

    def release(self, u):
        if u.target is not None and u.target.blocker is u:
            u.target.blocker = None
        u.target = None

    def tick_unit(self, u):
        if u.dead:
            if u.life >= 0:
                return
            u.respawnT -= DT
            if u.respawnT <= 0:  # bangkit di menara / titik awal hero, lalu berjalan kembali
                u.dead, u.hp, u.pos = False, u.maxhp, u.spawn
            return
        if u.life >= 0:
            u.life -= DT
            if u.life <= 0:
                self.unit_damage(u, 1e9)
                return
        if u.stunT > 0:
            u.stunT -= DT
            return
        if u.ranged:
            self.tick_ranged_hero(u)
            return
        if u.target is not None and (not u.target.active or dist2(u.target.pos, u.home) > (u.engage + 1.2) ** 2):
            self.release(u)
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
                e.blocker = u  # Unit.Think: musuh langsung berhenti, pendekar berjalan menghampiri
            r = u.reach + e.size * 0.15
            dd = dist(e.pos, u.pos)
            if dd > r:
                to = sub(e.pos, u.pos)
                u.move_to(sub(e.pos, mul(to, r * 0.9 / max(dd, 1e-6))), DT)
            else:
                u.atkT -= DT
                if u.atkT <= 0:
                    u.atkT = u.interval
                    self.damage(e, u.dmg, "F", True)
        else:
            if dist2(u.pos, u.home) > 0.0001:
                u.move_to(u.home, DT)
            else:
                u.hp = min(u.maxhp, u.hp + u.regen * DT)

    def tick_ranged_hero(self, u):
        """Hero.Think (ranged): tembak musuh terdekat dalam jangkauan, termasuk yang terbang; tidak menghadang."""
        if u.target is not None and (not u.target.active or dist2(u.target.pos, u.pos) > u.reach ** 2):
            u.target = None
        if u.target is None:
            best, bd = None, u.reach ** 2
            for e in self.enemies:
                if e.active:
                    d2 = dist2(e.pos, u.pos)
                    if d2 < bd:
                        bd, best = d2, e
            u.target = best
        if dist2(u.pos, u.home) > 0.0001:
            u.move_to(u.home, DT)
        else:
            u.hp = min(u.maxhp, u.hp + u.regen * DT * (1 if u.target is None else 0.3))
        if u.target is not None:
            u.atkT -= DT
            if u.atkT <= 0:
                u.atkT = u.interval
                tg, dmg = u.target, u.dmg
                self.shoot(u.pos, tg, 13, lambda q, tg=tg, dmg=dmg: self.damage(tg, dmg, "F", True))

    def tick_tower(self, t):
        L = t.L
        if t.kind == "Pendekar":
            if len(t.soldiers) < L["soldiers"]:
                t.cd -= DT
                if t.cd <= 0:
                    t.cd = 0.6
                    n, i = L["soldiers"], len(t.soldiers)
                    a = i * math.pi * 2 / n + 0.5
                    home = t.rally if n == 1 else (t.rally[0] + math.cos(a) * 0.38, t.rally[1] + math.sin(a) * 0.38)
                    hp = L["soldierHp"] * (1.2 if self.has("pendekar1") else 1)
                    armor = min(0.8, ev(L, "soldierArmor") + (0.1 if self.has("pendekar2") else 0))
                    rs = 10 * (0.7 if self.has("pendekar3") else 1)
                    u = Unit(home, t.spot, hp, L["soldierDmg"], armor, ev(L, "soldierInterval", 1),
                             ev(L, "soldierRegen", 4), min(1.4, self.trange(t) * 0.55), rs)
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
        t.cd = L["interval"] * (0.85 if t.kind == "Meriam" and self.has("meriam3") else 1)
        t.shots += 1
        dmg = self.tdmg(t)
        if t.kind == "Panah":
            crit = ev(L, "critChance") * (1.5 if self.has("panah3") else 1)
            if crit > 0 and self.rng.random() < crit:
                dmg *= L["critMult"]
            pd = ev(L, "poisonDps") * (1.5 if self.has("panah3") else 1)

            def hit(q, tg=tgt, dmg=dmg, pd=pd, L=L):
                self.damage(tg, dmg, "F", True)
                if pd > 0 and tg.active:
                    tg.poisonDps = max(tg.poisonDps if tg.poisonT > 0 else 0, pd)
                    tg.poisonT = max(tg.poisonT, L["poisonDur"])
                if ev(L, "slow") > 0 and tg.active:
                    self.slow(tg, L["slow"], L["slowDur"])
            self.shoot(t.spot, tgt, 14, hit)
        elif t.kind == "Meriam":
            splash = L["splash"] * (1.15 if self.has("meriam1") else 1)
            # Towers.cs: bidik posisi musuh + arah * kecepatan * 0.5, terbang 0.7 detik
            aim = add(tgt.pos, mul(tgt.dir, tgt.speed * 0.5))

            def boom(c, dmg=dmg, splash=splash, L=L):
                for e in list(self.enemies):
                    if not e.active or e.flying or dist2(e.pos, c) > splash ** 2:
                        continue
                    fall = 1 - 0.4 * dist(e.pos, c) / max(0.1, splash)
                    self.damage(e, dmg * fall, "F", False)
                    if ev(L, "stunChance") > 0 and self.rng.random() < L["stunChance"]:
                        self.stun(e, L["stunDur"])
                if ev(L, "burnDps") > 0:
                    self.fires.append(dict(pos=c, r=splash * 0.8, dps=L["burnDps"], life=L["burnDur"]))
            self.shoot_at(t.spot, aim, 0.7, boom)
        else:  # Dukun
            if t.branch == 1:  # petir berantai: instan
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

                def orb(q, tg=tgt, dmg=dmg, splash=splash, freeze=freeze, L=L):
                    if splash > 0:
                        for e in list(self.enemies):
                            if not e.active or dist2(e.pos, tg.pos) > splash ** 2:
                                continue
                            self.damage(e, dmg if e is tg else dmg * 0.5, "M", True)
                            if e.active:
                                self.slow(e, L["slow"], L["slowDur"] + (0.5 if self.has("dukun3") else 0))
                                if freeze:
                                    self.stun(e, L["freezeDur"])
                    else:
                        self.damage(tg, dmg, "M", True)
                self.shoot(t.spot, tgt, 8, orb)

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
PUSAKA_ORDER = ["kerajaan1", "panah1", "dukun1", "meriam1", "pendekar1", "kerajaan2", "panah2", "dukun2", "mantra1",
                "meriam2", "pendekar2", "panah3", "kerajaan3", "dukun3", "meriam3"]
PUSAKA_COUNT = [0, 1, 3, 5, 7, 9, 11, 13, 15, 15]


def pusaka_for(si):
    """Pusaka yang wajar dimiliki saat tiba di stage si (dari bintang stage sebelumnya)."""
    return PUSAKA_ORDER[:PUSAKA_COUNT[si]]


def run_stage(si, diff, pusaka, ai=1, seeds=3, hero="gatotkaca"):
    st = STAGES[si]
    res = []
    for s in range(seeds):
        b = Battle(st, diff, pusaka_for(si) if pusaka else [], ai, hero_id=hero, seed=1000 + s)
        won = b.run(max_time=1500 if st["endless"] else 4000)
        res.append((won, b))
    return res


def summarize(st, res):
    wins = sum(1 for w, _ in res if w)
    lives = [max(0, b.lives) for _, b in res]
    maxl = res[0][1].maxLives
    worst_wave, worst_leak = None, 0
    for _, b in res:
        for k, v in b.leaks.items():
            if v > worst_leak:
                worst_leak, worst_wave = v, k + 1
    waves = max(b.wave + 1 for _, b in res)
    return dict(wins=wins, n=len(res), lives=lives, maxLives=maxl, worstLeak=worst_leak, worstWave=worst_wave, waves=waves)


NAMES = {0: "Santai", 1: "Normal", 2: "Neraka"}


def print_table(stages, diff, pusaka, ai, seeds, hero):
    print("%-20s %-6s %-6s %-14s %-8s %s" % ("Stage", "Mode", "Menang", "Sisa nyawa", "Gel.", "Bocor terbesar 1 gelombang"))
    out = {}
    for si in stages:
        st = STAGES[si]
        r = summarize(st, run_stage(si, diff, pusaka, ai, seeds, hero))
        out[si] = r
        tw = "-" if st["endless"] else st["waveCount"]
        leak = "-" if not r["worstLeak"] else "%d nyawa (%d%%) di g%d" % (r["worstLeak"], round(100 * r["worstLeak"] / r["maxLives"]), r["worstWave"])
        print("%-20s %-6s %d/%-4d %-14s %-8s %s" % (st["name"][:20], NAMES[diff], r["wins"], r["n"],
              "/".join(map(str, r["lives"])) + " /" + str(r["maxLives"]), "%s/%s" % (r["waves"], tw), leak))
    return out


def kpi(seeds):
    """Cek target KPI balancing dari dokumen QC."""
    camp = [i for i, s in enumerate(STAGES) if not s["endless"]]
    endless = [i for i, s in enumerate(STAGES) if s["endless"]][0]
    print("\n== A. Normal, pemain cakap, TANPA Pusaka (hero Gatotkaca, level alami)")
    a = print_table(camp, 1, False, 1, seeds, "gatotkaca")
    print("\n== B. Normal, pemain cakap, DENGAN Pusaka")
    b = print_table(camp + [endless], 1, True, 1, seeds, "gatotkaca")
    print("\n== C. Santai, pemain santai, TANPA Pusaka")
    c = print_table(camp, 0, False, 0, seeds, "gatotkaca")
    pura = [i for i in camp if STAGES[i]["name"] == "Pura di Tebing"][0]
    last = camp[-1]
    checks = [
        ("Stage 1-8 menang di Normal tanpa Pusaka", all(a[i]["wins"] == a[i]["n"] for i in camp[:-1])),
        ("Stage 9 menang di Normal dengan Pusaka", b[last]["wins"] == b[last]["n"]),
        ("Semua 9 stage menang di Santai tanpa Pusaka (pemain santai)", all(c[i]["wins"] == c[i]["n"] for i in camp)),
        ("Tidak ada gelombang bocor > 25%% nyawa (Normal; tanpa Pusaka st.1-8, dengan Pusaka st.9)",
         all(a[i]["worstLeak"] <= 0.25 * a[i]["maxLives"] for i in camp[:-1]) and b[last]["worstLeak"] <= 0.25 * b[last]["maxLives"]),
        ("Pura di Tebing sisa >= 8 nyawa tanpa Pusaka", min(a[pura]["lives"]) >= 8 and a[pura]["wins"] == a[pura]["n"]),
        ("Mode tanpa akhir + Pusaka bertahan >= 20 gelombang", b[endless]["waves"] >= 20),
    ]
    print("\n== HASIL KPI")
    for name, ok in checks:
        print("  [%s] %s" % ("LULUS" if ok else "GAGAL", name.replace("%%", "%")))
    return all(ok for _, ok in checks)


def heroes_report(seeds):
    camp = [i for i, s in enumerate(STAGES) if not s["endless"]]
    print("\n== Perbandingan hero: Normal, pemain cakap, tanpa Pusaka (menang / rata-rata sisa nyawa)")
    print("%-20s" % "Stage" + "".join("%-16s" % h for h in HEROES))
    for si in camp:
        row = "%-20s" % STAGES[si]["name"][:20]
        for h in HEROES:
            r = summarize(STAGES[si], run_stage(si, 1, False, 1, seeds, h))
            row += "%-16s" % ("%d/%d  %.1f" % (r["wins"], r["n"], sum(r["lives"]) / len(r["lives"])))
        print(row)


def main():
    global DT
    ap = argparse.ArgumentParser()
    ap.add_argument("--diff", type=int, nargs="*", default=[1])
    ap.add_argument("--stage", type=int, nargs="*")
    ap.add_argument("--pusaka", action="store_true")
    ap.add_argument("--ai", type=int, default=1, help="0 = pemain santai, 1 = pemain cakap")
    ap.add_argument("--hero", default="gatotkaca", choices=list(HEROES))
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("--dt", type=float, default=0.05)
    ap.add_argument("--kpi", action="store_true", help="cek semua target KPI balancing")
    ap.add_argument("--heroes", action="store_true", help="bandingkan ketiga hero")
    a = ap.parse_args()
    DT = a.dt
    if a.kpi:
        ok = kpi(a.seeds)
        if a.heroes:
            heroes_report(a.seeds)
        raise SystemExit(0 if ok else 1)
    if a.heroes:
        heroes_report(a.seeds)
        return
    stages = a.stage if a.stage is not None else range(len(STAGES))
    for d in a.diff:
        print_table(stages, d, a.pusaka, a.ai, a.seeds, a.hero)


if __name__ == "__main__":
    main()
