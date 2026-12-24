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

Kampanye: 10 bab provinsi x 10 stage (stage ke-10 = Boss Stage) dari tabel ringkas di Database.cs.

Pemakaian:
    python3 sim.py --kpi                           # cek semua KPI kampanye 100 stage
    python3 sim.py --curve --pusaka --hero rotasi  # kurva 100 stage + ringkasan per bab
    python3 sim.py --heroes                        # bandingkan Gatotkaca, Srikandi, Si Pitung
    python3 sim.py --diff 0 1 2 --stage 0 9        # Santai, Normal, Neraka untuk stage tertentu
    python3 sim.py --stage 1 --hero srikandi
"""
import argparse
import math
import random

import dbparse
import fusion_profiles as fp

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


NERAKA_BUDGET = WAVE["nerakaBudget"]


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
    diff_mul = {0: 0.8, 1: 1.0, 2: NERAKA_BUDGET}[diff]
    stage_mul = 1 + WAVE["endlessK"] * w if endless else 1 + WAVE["stageK"] * st["tier"]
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
        if ed.get("flying", False):
            share *= WAVE["airShare"]  # grup terbang lebih kecil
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
            eb = WAVE["endlessBosses"]
            boss = eb[((w + 1) // 10 - 1) % len(eb)]
        groups.append(dict(id=boss, count=1, interval=1, delay=delay + 2, path=0))
    return groups, new_enemy, boss


def spell_power(st):
    """StageDef.SpellPower: skala mantra mengikuti tier kampanye; tanpa akhir = 9."""
    return 9.0 if st["endless"] else st["tier"]


HPMUL = {}
BUDGET = {}
ENDLESS_HP = [0.06, 0.003]


def hp_mul(st, w, diff):
    if diff == 0:
        d = WAVE["santaiHp"]
    elif diff == 2:
        d = st["nerakaMul"] * (WAVE["nerakaStart"] + (1 - WAVE["nerakaStart"]) * min(1.0, w / 5.0))
    else:
        d = st["normalMul"]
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
        if ev(self.d, "boss", False) and not b.st["endless"]:  # Battle.SpawnEnemy: DB.BossHpMul
            m *= WAVE["bossHp"]
        self.hp = self.maxhp = self.d["hp"] * m
        self.dmgScale = math.sqrt(m)
        self.slow = self.slowT = self.stunT = self.poisonDps = self.poisonT = 0
        self.elementBurnDps = self.elementBurnT = self.elementStunCd = 0
        self.reaction_tower=None; self.reaction_elements=[]; self.reaction_window=self.reaction_cd=0
        self.shield = 0
        self.shieldT = 1
        self.healT = ev(self.d, "healInterval")
        self.spawnT = ev(self.d, "spawnInterval")
        self.stompT = ev(self.d, "stompInterval") * 0.6
        self.atkT = 0
        self.blocker = None
        self.dead = self.escaped = self.enraged = False
        self.boss_phase=1; self.signature_haste=0
        self.flying = ev(self.d, "flying", False)
        self.boss = ev(self.d, "boss", False)
        self.size = ev(self.d, "size", 1.0)
        # perilaku musuh daerah (Enemy.TickTraits)
        self.steadfast = ev(self.d, "steadfast", False)
        self.hideEvery = ev(self.d, "hideEvery")
        self.hideT = -self.hideEvery * b.rng.uniform(0.6, 1.0)
        self.haste, self.hasteScan = 1.0, b.rng.random() * 0.3
        self.landsAt = ev(self.d, "landsAt")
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

    @property
    def hidden(self):
        return self.hideT > 0


class Unit:
    """Pendekar, militia, dan hero (Units.cs). Bergerak dengan kecepatan nyata, bukan teleport."""

    def __init__(self, home, spawn, hp, dmg, armor, interval, regen, engage, respawn, speed=2.2, reach=0.55,
                 life=-1, hero=None, ranged=False):
        self.home, self.pos, self.spawn = home, spawn, spawn
        self.hp = self.maxhp = hp
        self.dmg, self.armor, self.interval, self.regen, self.engage = dmg, armor, interval, regen, engage
        self.respawn, self.respawnT, self.life = respawn, 0, life
        self.temporary = life >= 0  # Bala Bantuan & jurus Panggil: hilang permanen saat waktunya habis
        self.speed, self.reach, self.ranged = speed, reach, ranged
        self.dead, self.target, self.atkT, self.stunT = False, None, 0, 0
        self.invulT = 0.0
        self.hero = hero  # HeroDef dict bila hero
        self.owner = None

    def move_to(self, p, dt):
        d = dist(self.pos, p)
        step = self.speed * dt
        self.pos = p if d <= step else add(self.pos, mul(sub(p, self.pos), step / d))


class Tower:
    def __init__(self, kind, spot):
        self.kind, self.spot = kind, spot
        self.level, self.branch = 1, 0
        self.elements = []
        self.profile = fp.profile(())
        self.gbuff=self.gspd=self.synergy_damage=self.synergy_speed=1.0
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
    while lvl < 20 and xp >= (lvl * lvl) * 120:
        lvl += 1
    return lvl


def hero_stat(l):
    """Meta.HeroStat"""
    return 1 + 0.1 * (min(l, 10) - 1) + 0.04 * max(0, l - 10)


def hero_skill(l):
    """Meta.HeroSkill"""
    return 1 + 0.12 * (min(l, 10) - 1) + 0.05 * max(0, l - 10)


# ----------------------------------------------------------------------------- pertempuran
class Battle:
    def __init__(self, st, diff, pusaka, ai, hero_id="gatotkaca", hero_level=None, seed=0, elements=False):
        self.st, self.diff, self.pusaka, self.ai = st, diff, set(pusaka), ai
        self.rng = random.Random(seed)
        self.elements_enabled = elements
        self.element_purchases = 0
        self.element_spent = 0
        self.aura_timer=0
        self.lvl = Level(st)
        self._luhur = {c: sum(1 for k in range(4, 8) if c + str(k) in self.pusaka) for c in ("panah", "meriam", "dukun", "pendekar", "mantra", "kerajaan")}
        self.gold = st["startGold"] + (60 if "kerajaan1" in self.pusaka else 0) + 40 * self._luhur["kerajaan"]
        lives = st["lives"] + self._luhur["kerajaan"] + (3 if "kerajaan2" in self.pusaka else 0)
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
        self.petirCd, self.balaCd = 60 * cd, 40 * cd
        # hero (Battle.Setup: 45% jalur pertama, bergeser 0.6 ke samping)
        # hero_id "none" = menara saja: tanpa hero dan tanpa mantra (Petir / Bala)
        self.towers_only = hero_id == "none"
        h = HEROES["gatotkaca" if self.towers_only else hero_id]
        self.heroLevel = hero_level if hero_level is not None else hero_level_for_stage(st["index"])
        m = hero_stat(self.heroLevel)
        p, d = self.lvl.point_dir(0, self.lvl.length(0) * 0.45)
        hp = self.lvl.clamp((p[0] - d[1] * 0.6, p[1] + d[0] * 0.6))
        ranged = h.get("ranged", False)
        self.hero = Unit(hp, hp, h["hp"] * m, h["dmg"] * m, h["armor"], h["interval"], 12 + 2 * self.heroLevel,
                         h["range"] if ranged else 1.7, 14, speed=h["speed"], reach=h["range"] if ranged else 0.6,
                         hero=h, ranged=ranged)
        self.heroSkillT = 3
        self.heroSkillCd = h["skillCd"] * (1 - 0.03 * (min(self.heroLevel, 10) - 1))
        self.heroBaseDmg = h["dmg"] * m
        self.towerBuffT, self.towerBuffPos, self.towerBuffR, self.towerBuffMul = 0.0, (0.0, 0.0), 0.0, 1.0
        self.zoneT, self.zonePos, self.spinT, self.tamengT, self.effTick = 0.0, (0.0, 0.0), 0.0, 0.0, 0.0
        if self.towers_only:
            self.hero.dead, self.hero.respawn, self.hero.respawnT = True, 1e9, 1e9
        else:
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

    def luhur(self, c):
        return self._luhur[c]

    def trange(self, t):
        r = t.L["range"]
        if t.kind == "Panah" and self.has("panah1"):
            r *= 1.1
        if t.kind == "Dukun" and self.has("dukun2"):
            r *= 1.1
        return r * t.profile.range

    def tdmg(self, t):
        d = ev(t.L, "damage")
        if t.kind == "Panah" and self.has("panah2"):
            d *= 1.15
        if t.kind == "Meriam" and self.has("meriam2"):
            d *= 1.15
        if t.kind == "Dukun" and self.has("dukun1"):
            d *= 1.15
        if t.kind in ("Panah", "Meriam", "Dukun"):
            d *= 1 + 0.06 * self._luhur[t.kind.lower()]
        if self.towerBuffT > 0 and dist2(t.spot, self.towerBuffPos) < self.towerBuffR ** 2:
            d *= self.towerBuffMul  # Battle.TowerBuff (jurus Semangat)
        return d * t.profile.damage * t.gbuff * t.synergy_damage

    # ------------------------------------------------------------- damage & status (Enemy.cs)
    def damage(self, e, amt, typ, can_dodge=True):
        if not e.active or amt <= 0 or e.hideT > 0:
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
        if e.landsAt and e.flying and 0 < e.hp < e.maxhp * e.landsAt:
            e.flying = False
        if e.hp <= 0:
            e.dead = True
            if ev(e.d, "blastDmg") > 0:
                for u in self.units:
                    if not u.dead and dist2(u.pos, e.pos) <= e.d["blastRadius"] ** 2:
                        self.unit_damage(u, e.d["blastDmg"] * e.dmgScale)
                        u.stunT = max(u.stunT, 1.0)
            self.kill(e)
        return amt

    def stun(self, e, t):
        if e.active and not e.steadfast and not e.hidden:
            e.stunT = max(e.stunT, t if not e.boss else t * 0.3)

    def slow(self, e, s, t):
        if e.steadfast or e.hidden:
            return
        if s >= e.slow:
            e.slow = s * (0.5 if e.boss else 1)
        e.slowT = max(e.slowT, t)

    def element_hit(self, t, e, damage):
        if not t.elements or not e.active or damage <= 0:
            return
        p = t.profile
        if p.slow and not (e.slowT > 0 and e.slow > p.slow * (.5 if e.boss else 1)):
            self.slow(e,p.slow,fp.SLOW_DURATION)
        if p.stun and e.elementStunCd <= 0:
            self.stun(e,p.stun); e.elementStunCd=fp.STUN_COOLDOWN
        dps=damage*p.burn
        if dps>0 and (e.elementBurnT<=0 or dps>=e.elementBurnDps):
            e.elementBurnDps=dps; e.elementBurnT=max(e.elementBurnT,fp.BURN_DURATION)
        extra=p.shock+p.curse+(p.purify if e.boss or e.shield>0 else 0)
        if extra>0 and e.active:self.damage(e,damage*min(.22,extra),'M',False)
        if not e.active:return
        kind=0
        if e.reaction_window>0 and e.reaction_cd<=0 and e.reaction_tower is not t:
            for idx,(a,b) in enumerate(((1,6),(2,5),(7,8),(3,4)),1):
                if (a in e.reaction_elements and b in t.elements) or (b in e.reaction_elements and a in t.elements):
                    kind=idx;break
        e.reaction_tower=t;e.reaction_elements=list(t.elements);e.reaction_window=1.5
        if kind:
            e.reaction_cd=2
            self.damage(e,damage*.08,'M',False)
            if e.active and kind in (1,4) and not(e.slowT>0 and e.slow>.12*(.5 if e.boss else 1)):self.slow(e,.12,.5)
            if e.active and kind==2 and e.elementStunCd<=0:self.stun(e,.08);e.elementStunCd=fp.STUN_COOLDOWN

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
    BRANCH = {"Panah":2,"Meriam":1,"Dukun":1,"Pendekar":1,"Gamelan":1,"Bambu":2}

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
            # Policy opt-in: infuse available max-level tower before upgrading another.
            if self.elements_enabled:
                choices=[t for t in self.towers if (t.level>=3 and not t.elements) or (t.level>=5 and len(t.elements)==1)]
                if choices:
                    t=min(choices,key=lambda t:len(t.elements))
                    price=fp.cost(TOWERS[t.kind]['base'][0]['cost'],bool(t.elements))
                    if self.gold>=price + (150 if any(x.level<5 for x in self.towers) else 0):
                        order={'Panah':(1,5),'Meriam':(1,3),'Dukun':(2,6),'Pendekar':(3,7),'Gamelan':(4,7),'Bambu':(6,8)}
                        t.elements.append(order[t.kind][len(t.elements)])
                        t.profile=fp.profile(t.elements)
                        self.gold-=price;t.spent+=price;self.element_purchases+=1;self.element_spent+=price
                        for u in t.soldiers:
                            u.dmg=t.L['soldierDmg']*t.profile.damage
                            u.interval=ev(t.L,'soldierInterval',1)/t.profile.speed
                            u.armor=min(.8,ev(t.L,'soldierArmor')+(.1 if self.has('pendekar2') else 0)+t.profile.armor)
                        continue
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
        if self.elements_enabled:
            if self.st['index']>=30 and len(self.towers)>=5 and self.gold>=260 and cnt['Gamelan']==0 and self.free_spots and sum(1 for t in self.towers if t.kind!='Pendekar' and dist2(t.spot,self.free_spots[0])<=2.4**2)>=3:
                score['Gamelan']=.85 if air<.6 else .65
            if self.st['index']>=60 and len(self.towers)>=5 and cnt['Bambu']==0 and air<.15 and armor<.25 and self.gold>=200:
                score['Bambu']=.95*(1-air)-.5*armor
        for k in score:
            score[k] -= 0.35 * cnt[k]
        return max(score, key=score.get)

    def cast_spells(self):
        if self.towers_only:
            return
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
        dmg = (120 + 26 * spell_power(self.st)) * (1.4 if self.has("mantra1") else 1) * (1 + 0.1 * self.luhur("mantra"))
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
        i = spell_power(self.st)
        for k in range(n):
            a = k * math.pi * 2 / n
            home = (c[0] + math.cos(a) * 0.35, c[1] + math.sin(a) * 0.35)
            pw = 1 + 0.1 * self.luhur("mantra")
            self.units.append(Unit(home, home, (65 + round_to_int(20 * i)) * pw, (7 + round_to_int(3 * i)) * pw, 0.1, 0.9, 4, 1.4, 0, life=10))

    # ------------------------------------------------------------- jurus hero (Hero.UseSkill)
    def densest(self, h, rng, ground_only):
        """Hero.Densest: titik kerumunan terpadat dalam radius rng dari hero (boss bernilai +3)."""
        center, best = h.pos, 0
        act = [e for e in self.enemies if e.active and not (ground_only and e.flying)]
        for e in act:
            if dist2(e.pos, h.pos) > rng * rng:
                continue
            n = sum(1 for o in self.enemies if o.active and dist2(o.pos, e.pos) < 1.4) + (3 if e.boss else 0)
            if n > best:
                best, center = n, e.pos
        return center, best

    def tick_skill_effects(self, h):
        """Hero.TickSkillEffects: Semangat, zona Perangkap, Pusaran, Tameng."""
        hd = h.hero
        if self.towerBuffT > 0:
            self.towerBuffT -= DT
        if h.invulT > 0:
            h.invulT -= DT
        if self.zoneT <= 0 and self.spinT <= 0 and self.tamengT <= 0:
            return
        self.effTick -= DT
        pulse = self.effTick <= 0
        if pulse:
            self.effTick = 0.3 if hd["skill"] == "HeroSkill.Pusaran" else 0.25
        m = hero_skill(self.heroLevel)
        r2 = hd["skillRadius"] ** 2
        if self.zoneT > 0:
            self.zoneT -= DT
            if pulse:
                for e in self.enemies:
                    if e.active and not e.flying and dist2(e.pos, self.zonePos) < r2:
                        self.slow(e, 0.5, 0.4)
                        e.poisonDps = max(e.poisonDps if e.poisonT > 0 else 0, hd["skillPower"] * m)
                        e.poisonT = max(e.poisonT, 1.0)
        if self.spinT > 0:
            self.spinT -= DT
            if pulse and not h.dead:
                for e in list(self.enemies):
                    if e.active and not e.flying and dist2(e.pos, h.pos) < r2:
                        self.damage(e, hd["skillPower"] * m, "F", False)
        if self.tamengT > 0:
            self.tamengT -= DT
            if self.tamengT <= 0:
                h.dmg = self.heroBaseDmg
            elif pulse:
                for e in self.enemies:
                    if e.active and not e.flying and dist2(e.pos, h.pos) < r2:
                        self.slow(e, 0.6, 0.4)

    # ------------------------------------------------------------- jurus hero (Hero.UseSkill)
    def tick_hero_skill(self):
        h = self.hero
        hd = h.hero
        self.tick_skill_effects(h)
        self.heroSkillT -= DT
        if h.dead or self.heroSkillT > 0:
            return
        m = hero_skill(self.heroLevel)
        skill = hd["skill"]
        P, R, D, N = hd["skillPower"], hd["skillRadius"], hd["skillDuration"], hd["skillCount"]
        act = [e for e in self.enemies if e.active]

        def fire():
            self.heroSkillT = self.heroSkillCd

        if skill == "HeroSkill.HantamanBumi":
            near = [e for e in act if not e.flying and dist2(e.pos, h.pos) < R ** 2]
            if len(near) >= 2 or any(e.boss for e in near):
                fire()
                for e in near:
                    self.damage(e, P * m, "F", False)
                    self.stun(e, D)
        elif skill == "HeroSkill.HujanPanah":
            best, bn = None, 0
            for e in act:
                if dist2(e.pos, h.pos) > 25:
                    continue
                n = sum(1 for o in act if dist2(o.pos, e.pos) < 1.4) + (3 if e.boss else 0)
                if n > bn:
                    bn, best = n, e
            if best is not None and bn >= 3:
                fire()
                center = best.pos
                hr2 = 0.9 if N < 10 else 0.6
                for i in range(N):
                    land = (center[0] + self.rng.uniform(-R, R), center[1] + self.rng.uniform(-R, R))

                    def hit(q, d=P * m):
                        for e in list(self.enemies):
                            if e.active and dist2(e.pos, q) < hr2:
                                self.damage(e, d, "F", False)
                    self.shoot_at(land, land, 0.5 + i * 0.07, hit)
        elif skill == "HeroSkill.GolokKilat":
            cur, hit = h.pos, []
            for _ in range(N):
                best, bd = None, R ** 2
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
                fire()
                for e in hit:
                    self.damage(e, P * m, "F", False)
                self.release(h)
                h.pos = self.lvl.clamp(cur)  # lalu berjalan kembali ke pos (home tetap)
        elif skill == "HeroSkill.Semangat":
            towers_near = [t for t in self.towers if t.kind != "Pendekar" and dist2(t.spot, h.pos) < R ** 2]
            busy = sum(1 for e in act if dist2(e.pos, h.pos) < (R + 2) ** 2)
            if towers_near and (busy >= 4 or any(e.boss and dist2(e.pos, h.pos) < (R + 2) ** 2 for e in act)):
                fire()
                self.towerBuffT, self.towerBuffPos, self.towerBuffR, self.towerBuffMul = D, h.pos, R, 1 + P * m / 100
        elif skill == "HeroSkill.Penyembuhan":
            hurt = [u for u in self.units if not u.dead and dist2(u.pos, h.pos) < R ** 2 and u.hp < 0.6 * u.maxhp]
            foes = [e for e in act if dist2(e.pos, h.pos) < R ** 2]
            if len(hurt) >= 2 or (h.hp < 0.5 * h.maxhp) or (N >= 2 and (len(foes) >= 3 or any(e.boss for e in foes))):
                fire()
                for u in self.units:
                    if not u.dead and dist2(u.pos, h.pos) < R ** 2:
                        u.hp = min(u.maxhp, u.hp + P * m)
                if N >= 2:
                    for e in foes:
                        self.damage(e, P * m, "M", False)
        elif skill == "HeroSkill.Kutukan":
            near = [e for e in act if dist2(e.pos, h.pos) < R ** 2]
            if len(near) >= 3 or any(e.boss for e in near):
                fire()
                for e in near:
                    self.stun(e, D)
                    self.damage(e, P * m, "M", False)
        elif skill == "HeroSkill.Panggil":
            near = [e for e in act if dist2(e.pos, h.pos) < 25]
            if len(near) >= 3 or any(e.boss for e in near):
                fire()
                c = self.lvl.closest(h.home)
                if dist(c, h.home) > 1.5:
                    c = h.home
                for k in range(N):
                    a = k * math.pi * 2 / N
                    home = (c[0] + math.cos(a) * 0.45, c[1] + math.sin(a) * 0.45)
                    self.units.append(Unit(home, h.pos, P * m, P * m * 0.06, 0.2, 0.9, 4, 1.6, 0, speed=3, life=D))
        elif skill == "HeroSkill.Rezeki":
            fire()
            self.gold += round_to_int(P * m)
        elif skill == "HeroSkill.Perangkap":
            c, n = self.densest(h, 5, True)
            if n >= 3:
                fire()
                self.zonePos = self.lvl.closest(c)
                self.zoneT, self.effTick = D, 0.0
        elif skill == "HeroSkill.Tameng":
            near = [e for e in act if not e.flying and dist2(e.pos, h.pos) < R ** 2]
            if len(near) >= 2 or any(e.boss for e in near) or h.hp < 0.4 * h.maxhp and near:
                fire()
                self.tamengT, self.effTick = D, 0.0
                h.invulT = D
                h.dmg = self.heroBaseDmg * 2
        elif skill == "HeroSkill.Pusaran":
            near = [e for e in act if not e.flying and dist2(e.pos, h.pos) < R ** 2]
            if len(near) >= 3 or any(e.boss for e in near):
                fire()
                self.spinT, self.effTick = D, 0.0
        elif skill == "HeroSkill.Ombak":
            c, n = self.densest(h, 5, False)
            if n >= 4:
                fire()
                for e in act:
                    if dist2(e.pos, c) > R ** 2:
                        continue
                    if e.blocker is not None:
                        self.release(e.blocker)
                    e.dist = max(0.0, e.dist - P * (0.5 if e.boss else 1))
                    self.slow(e, 0.4, D)
                    e.update_pos(self.lvl)
        elif skill == "HeroSkill.Tikaman":
            near = sorted([e for e in act if dist2(e.pos, h.pos) < R ** 2], key=lambda e: -e.hp)
            if near and (near[0].boss or near[0].hp > P * m * 0.6):
                fire()
                for e in near[:N]:
                    self.damage(e, P * m, "T", False)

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
        if self.elements_enabled:
            self.aura_timer-=DT
            if self.aura_timer<=0:
                self.aura_timer=.5
                for t in self.towers:t.gbuff=t.gspd=t.synergy_damage=t.synergy_speed=1.0
                for g in self.towers:
                    if g.kind!='Gamelan':continue
                    for t in self.towers:
                        if t.kind=='Gamelan' or dist2(t.spot,g.spot)>self.trange(g)**2:continue
                        t.gbuff=max(t.gbuff,1+ev(g.L,'buff')*g.profile.damage+g.profile.aura_damage)
                        t.gspd=max(t.gspd,1+ev(g.L,'buffSpd')+g.profile.aura_speed)
                for i,a in enumerate(self.towers):
                    if not a.elements:continue
                    for b in self.towers[i+1:]:
                        if not b.elements or dist2(a.spot,b.spot)>10.24:continue
                        pair={a.kind,b.kind}
                        if pair=={'Meriam','Dukun'}:
                            a.synergy_damage=max(a.synergy_damage,1.05);b.synergy_damage=max(b.synergy_damage,1.05)
                        elif pair=={'Panah','Gamelan'}:
                            a.synergy_speed=max(a.synergy_speed,1.04);b.synergy_speed=max(b.synergy_speed,1.04)
                        elif pair=={'Bambu','Pendekar'}:
                            a.synergy_damage=max(a.synergy_damage,1.04);b.synergy_damage=max(b.synergy_damage,1.04)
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
        self.units = [u for u in self.units if not (u.temporary and u.dead)]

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
        if e.hideEvery:  # Orang Bunian: menghilang berkala, lepas dari penghadang
            was = e.hideT > 0
            if was:
                e.hideT -= DT
                if e.hideT <= 0:
                    e.hideT = -e.hideEvery
            else:
                e.hideT += DT
                if e.hideT >= 0:
                    e.hideT = d["hideDur"]
                    if e.blocker is not None:
                        self.release(e.blocker)
        e.hasteScan -= DT
        if e.hasteScan <= 0:
            e.hasteScan = 0.3
            e.haste = 1.0
            for o in self.enemies:
                a = o.d.get("hasteAura", 0)
                if a and o is not e and o.active and dist2(o.pos, e.pos) < o.d["hasteRadius"] ** 2:
                    e.haste = max(e.haste, 1 + a)
        if ev(d, "regen") > 0 and e.poisonT <= 0:
            e.hp = min(e.maxhp, e.hp + d["regen"] * e.dmgScale * DT)
        if e.poisonT > 0:
            e.poisonT -= DT
            self.damage(e, e.poisonDps * DT, "T", False)
            if not e.active:
                return
        if e.elementBurnT>0:
            step=min(DT,e.elementBurnT);e.elementBurnT-=step;self.damage(e,e.elementBurnDps*step,"T",False)
            if not e.active:return
        e.elementStunCd=max(0,e.elementStunCd-DT)
        e.reaction_window=max(0,e.reaction_window-DT);e.reaction_cd=max(0,e.reaction_cd-DT)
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
        if e.boss:
            next_phase=max(e.boss_phase,3 if e.hp<=e.maxhp*.33 else 2 if e.hp<=e.maxhp*.66 else 1)
            if next_phase>e.boss_phase:
                e.boss_phase=next_phase
                if next_phase==2:
                    shield,heal,haste,cleanse= {
                        'begu_ganjang':(.015,0,.025,False),'cindaku':(0,0,.045,True),
                        'buaya_putih':(.025,.01,0,False),'nyi_blorong':(.035,0,0,False),
                        'buto_ijo':(0,0,.055,False),'singa_barong':(.015,0,.035,True),
                        'raja_genderuwo':(.03,0,.01,False),'calon_arang':(.01,.015,0,True),
                        'raja_kuyang':(0,0,.065,False),'parakang':(0,.02,.015,False),
                        'suanggi':(.02,.01,.015,True)
                    }.get(e.d.get('id', ''),(.02,0,0,False))
                    e.shield=max(e.shield,e.maxhp*shield);e.hp=min(e.maxhp,e.hp+e.maxhp*heal);e.signature_haste=haste
                    if cleanse:e.slow=e.slowT=e.stunT=0
                if next_phase==3: e.slow=e.slowT=e.stunT=0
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
        e.dist += e.speed * e.haste * (1 - e.slow) * (1.6 if e.enraged else 1.06+e.signature_haste if e.boss_phase==3 else 1.03+e.signature_haste if e.boss_phase==2 else 1) * DT
        if e.dist >= self.lvl.length(e.path):
            e.escaped = True
            self.lives -= ev(d, "lives", 1)
            self.gold = max(0, self.gold - ev(d, "stealGold"))
            self.leaks[self.wave] = self.leaks.get(self.wave, 0) + ev(d, "lives", 1)
            return
        e.update_pos(self.lvl)

    def unit_damage(self, u, amt):
        if u.dead or u.invulT > 0:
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
            if u.temporary:
                return
            u.respawnT -= DT
            if u.respawnT <= 0:  # bangkit di menara / titik awal hero, lalu berjalan kembali
                u.dead, u.hp, u.pos = False, u.maxhp, u.spawn
            return
        if u.temporary:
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
                if not e.active or e.flying or e.hideT > 0:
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
                    dealt=self.damage(e,u.dmg*(u.owner.synergy_damage if u.owner is not None else 1),"F",True)
                    if u.owner is not None:self.element_hit(u.owner,e,dealt)
        else:
            if dist2(u.pos, u.home) > 0.0001:
                u.move_to(u.home, DT)
            else:
                u.hp = min(u.maxhp, u.hp + u.regen * DT)
            aa = u.hero.get("antiAir", 0) if u.hero else 0
            if aa > 0:  # Hero.AirStrike: tanpa lawan darat, hantam musuh terbang terdekat dalam radius antiAir
                best, bd = None, aa * aa
                for e in self.enemies:
                    if e.active and e.flying:
                        d2 = dist2(e.pos, u.pos)
                        if d2 < bd:
                            bd, best = d2, e
                if best is not None:
                    u.atkT -= DT
                    if u.atkT <= 0:
                        u.atkT = u.interval
                        self.damage(best, u.dmg, "F", True)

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
                mg = bool(u.hero and u.hero.get("magic"))
                self.shoot(u.pos, tg, 9 if mg else 13, lambda q, tg=tg, dmg=dmg, mg=mg: self.damage(tg, dmg, "M" if mg else "F", True))

    def tick_tower(self, t):
        L = t.L
        if t.kind == "Gamelan":
            if t.branch != 2:return
            t.cd-=DT
            if t.cd>0:return
            any_hit=False
            for e in self.enemies:
                if not e.active or dist2(e.pos,t.spot)>self.trange(t)**2:continue
                any_hit=True
                self.element_hit(t,e,self.damage(e,ev(L,'damage')*t.profile.damage*t.synergy_damage,'M',False))
                if e.active:
                    self.slow(e,ev(L,'slow'),ev(L,'slowDur'))
                    if ev(L,'stunChance')>0 and self.rng.random()<ev(L,'stunChance'):self.stun(e,ev(L,'stunDur'))
            t.cd=ev(L,'interval',1)/(t.profile.speed*t.synergy_speed) if any_hit else .3
            return
        if t.kind == "Pendekar":
            if len(t.soldiers) < L["soldiers"]:
                t.cd -= DT
                if t.cd <= 0:
                    t.cd = 0.6
                    n, i = L["soldiers"], len(t.soldiers)
                    a = i * math.pi * 2 / n + 0.5
                    home = t.rally if n == 1 else (t.rally[0] + math.cos(a) * 0.38, t.rally[1] + math.sin(a) * 0.38)
                    lu = 1 + 0.08 * self.luhur("pendekar")
                    hp = L["soldierHp"] * (1.2 if self.has("pendekar1") else 1) * lu
                    armor = min(0.8, ev(L, "soldierArmor") + (0.1 if self.has("pendekar2") else 0) + t.profile.armor)
                    rs = 10 * (0.7 if self.has("pendekar3") else 1)
                    u = Unit(home, t.spot, hp, L["soldierDmg"] * lu * t.profile.damage, armor, ev(L, "soldierInterval", 1) / t.profile.speed,
                             ev(L, "soldierRegen", 4), min(1.4, self.trange(t) * 0.55), rs)
                    u.owner=t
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
            if not e.active or e.hideT > 0 or (e.flying and not hits_air):
                continue
            if dist2(e.pos, t.spot) > r2:
                continue
            rem = self.lvl.length(e.path) - e.dist
            if best is None or rem < best[0]:
                best = (rem, e)
        if best is None:
            return
        tgt = best[1]
        t.cd = L["interval"] * (0.85 if t.kind == "Meriam" and self.has("meriam3") else 1) / (t.profile.speed * t.gspd * t.synergy_speed)
        t.shots += 1
        dmg = self.tdmg(t)
        if t.kind == "Panah":
            crit = ev(L, "critChance") * (1.5 if self.has("panah3") else 1)
            if crit > 0 and self.rng.random() < crit:
                dmg *= L["critMult"]
            pd = ev(L, "poisonDps") * (1.5 if self.has("panah3") else 1)

            def hit(q, tg=tgt, dmg=dmg, pd=pd, L=L):
                self.element_hit(t,tg,self.damage(tg,dmg,"F",True))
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
                    self.element_hit(t,e,self.damage(e,dmg*fall,"F",False))
                    if ev(L, "stunChance") > 0 and self.rng.random() < L["stunChance"]:
                        self.stun(e, L["stunDur"])
                if ev(L, "burnDps") > 0:
                    self.fires.append(dict(pos=c, r=splash * 0.8, dps=L["burnDps"], life=L["burnDur"]))
            self.shoot_at(t.spot, aim, 0.7, boom)
        elif t.kind=="Bambu":
            splash=ev(L,'splash')
            for e in self.enemies:
                if not e.active or e.flying or dist2(e.pos,tgt.pos)>splash*splash:continue
                self.element_hit(t,e,self.damage(e,dmg,'F',False))
                if e.active:
                    self.slow(e,ev(L,'slow'),ev(L,'slowDur'))
                    if ev(L,'poisonDps')>0:
                        e.poisonDps=max(e.poisonDps if e.poisonT>0 else 0,L['poisonDps'])
                        e.poisonT=max(e.poisonT,L['poisonDur'])
                    if ev(L,'stunChance')>0 and self.rng.random()<L['stunChance']:self.stun(e,L['stunDur'])
        else:  # Dukun
            if t.branch == 1:  # petir berantai: instan
                chains = L["chains"] + (1 if self.has("dukun3") else 0)
                hit, cur, d = [], tgt, dmg
                for _ in range(chains):
                    if cur is None:
                        break
                    hit.append(cur)
                    p = cur.pos
                    self.element_hit(t,cur,self.damage(cur,d,"M",True))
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
                            self.element_hit(t,e,self.damage(e,dmg if e is tg else dmg*.5,"M",True))
                            if e.active:
                                self.slow(e, L["slow"], L["slowDur"] + (0.5 if self.has("dukun3") else 0))
                                if freeze:
                                    self.stun(e, L["freezeDur"])
                    else:
                        self.element_hit(t,tg,self.damage(tg,dmg,"M",True))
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
                "meriam2", "pendekar2", "panah3", "kerajaan3", "dukun3", "meriam3", "mantra2", "pendekar3", "mantra3"]
LUHUR_COST = {4: 6, 5: 8, 6: 10, 7: 12}   # Meta.LuhurCost
PUSAKA_ORDER += [c + str(k) for k in LUHUR_COST for c in ("panah", "dukun", "kerajaan", "meriam", "pendekar", "mantra")]
STARS_PER_STAGE = 2.5   # rata-rata bintang yang wajar didapat pemain per stage


def pusaka_cost(pid):
    t = int(pid[-1])
    return LUHUR_COST.get(t, t)


def pusaka_for(si):
    """Pusaka yang wajar dimiliki saat tiba di stage si: bintang = 2,5 x stage yang sudah dimenangkan,
    dibelanjakan berurutan menurut PUSAKA_ORDER (biaya 1/2/3 bintang per tingkat)."""
    stars = int(STARS_PER_STAGE * si)
    out = []
    for pid in PUSAKA_ORDER:
        if stars < pusaka_cost(pid):
            break
        stars -= pusaka_cost(pid)
        out.append(pid)
    return out


HERO_UNLOCK = {"gatotkaca": 0, "srikandi": 6, "pitung": 14}  # stage perkiraan kepeng cukup (600 / 1200)


def hero_available(h, si):
    """Hero yang wajar sudah dimiliki di stage si: 3 hero awal sesuai kepeng, hero daerah sejak bab asalnya."""
    hd = HEROES[h]
    if hd.get("chapter", -1) >= 0:
        return si >= WAVE["chapters"][hd["chapter"]]["first"]
    return si >= HERO_UNLOCK.get(h, 0)


def hero_for(si, seed):
    """Rotasi hero: tiap stage x percobaan memakai hero berbeda di antara yang sudah tersedia."""
    avail = [h for h in HEROES if hero_available(h, si)]
    return avail[(si * 3 + seed) % len(avail)]


def run_stage(si, diff, pusaka, ai=1, seeds=3, hero="gatotkaca"):
    st = STAGES[si]
    res = []
    for s in range(seeds):
        h = hero_for(si, s) if hero == "rotasi" else hero
        b = Battle(st, diff, pusaka_for(si) if pusaka else [], ai, hero_id=h, seed=1000 + s)
        b.hero_used = h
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


def _job_max(args):
    """Neraka dengan pemain maksimal (semua Pusaka, hero Lv 10): untuk memastikan stage tidak mustahil."""
    si, h = args
    b = Battle(STAGES[si], 2, list(PUSAKA_ORDER), 1, hero_id=h, hero_level=20, seed=1000)
    return si, b.run()


def _job(args):
    """Satu percobaan (untuk multiprocessing): kembalikan ringkasan kecil, bukan objek Battle."""
    si, diff, pusaka, ai, seed, hero, dt = args
    global DT
    DT = dt
    st = STAGES[si]
    h = hero_for(si, seed) if hero == "rotasi" else hero
    b = Battle(st, diff, pusaka_for(si) if pusaka else [], ai, hero_id=h, seed=1000 + seed)
    won = b.run(max_time=1500 if st["endless"] else 4000)
    wl, ww = 0, None
    for k, v in b.leaks.items():
        if v > wl:
            wl, ww = v, k + 1
    return dict(si=si, seed=seed, hero=h, won=won, lives=max(0, b.lives), maxLives=b.maxLives, worstLeak=wl, worstWave=ww, waves=b.wave + 1)


def run_many(stage_ids, diff, pusaka, ai, seeds, hero, procs=None):
    import multiprocessing as mp
    jobs = [(si, diff, pusaka, ai, s, hero, DT) for si in stage_ids for s in range(seeds)]
    with mp.Pool(procs or mp.cpu_count()) as pool:
        res = pool.map(_job, jobs, chunksize=1)
    out = {}
    for r in res:
        out.setdefault(r["si"], []).append(r)
    return out


def agg(rs):
    ml = rs[0]["maxLives"]
    return dict(wins=sum(r["won"] for r in rs), n=len(rs), lives=[r["lives"] for r in rs], maxLives=ml,
                avgPct=100.0 * sum(r["lives"] for r in rs) / (len(rs) * ml), minPct=100.0 * min(r["lives"] for r in rs) / ml,
                worstLeak=max(r["worstLeak"] for r in rs), worstWave=max(rs, key=lambda r: r["worstLeak"])["worstWave"],
                waves=max(r["waves"] for r in rs), heroes=[r["hero"] for r in rs])


def campaign_report(res, title, out_lines):
    """Tabel per stage + ringkasan per bab. res: {si: [hasil percobaan]}."""
    out_lines.append("\n== " + title)
    out_lines.append("%-4s %-24s %-5s %-4s %-5s %-6s %-16s %-6s %s" % ("No", "Stage", "Peta", "Gel", "Tier", "Menang", "Sisa nyawa", "Rata%", "Bocor terbesar 1 gelombang"))
    chap = {}
    for si in sorted(res):
        st, a = STAGES[si], agg(res[si])
        leak = "-" if not a["worstLeak"] else "%d (%d%%) g%d" % (a["worstLeak"], round(100 * a["worstLeak"] / a["maxLives"]), a["worstWave"])
        tag = " BOSS" if st.get("bossId") else ""
        out_lines.append("%-4d %-24s %-5s %-4s %-5s %d/%-4d %-16s %-6.0f %s%s" % (si + 1, st["name"][:24], st.get("layout", ""), st["waveCount"] if not st["endless"] else a["waves"],
                         "%.2f" % st.get("tier", 0), a["wins"], a["n"], "/".join(map(str, a["lives"])) + " /" + str(a["maxLives"]), a["avgPct"], leak, tag))
        if not st["endless"]:
            chap.setdefault(st["chapterIndex"], []).append((st, a))
    out_lines.append("\n   Ringkasan per bab (rata-rata % sisa nyawa: stage 1-3 | 4-6 | 7-9 | boss; menang)")
    for ci in sorted(chap):
        rows = chap[ci]
        def avg(lst): return sum(a["avgPct"] for _, a in lst) / max(1, len(lst))
        w = sum(a["wins"] for _, a in rows); n = sum(a["n"] for _, a in rows)
        out_lines.append("   Bab %-2d %-36s %5.0f | %5.0f | %5.0f | %5.0f   %d/%d" % (ci + 1, WAVE["chapters"][ci]["region"][:36], avg(rows[0:3]), avg(rows[3:6]), avg(rows[6:9]), avg(rows[9:10]), w, n))
    return chap


def kpi(seeds):
    """Cek target KPI balancing kampanye 100 stage (lihat README)."""
    lines = []
    camp = [i for i, s in enumerate(STAGES) if not s["endless"]]
    endless = [i for i, s in enumerate(STAGES) if s["endless"]][0]
    a = run_many(camp, 1, True, 1, seeds, "rotasi")
    chap_a = campaign_report(a, "A. Normal, pemain cakap, Pusaka & level hero alami, hero bergiliran (Gatotkaca / Srikandi / Si Pitung)", lines)
    print("\n".join(lines)); lines.clear()
    c = run_many(camp, 0, True, 0, seeds, "gatotkaca")
    campaign_report(c, "B. Santai, pemain santai, Pusaka alami, Gatotkaca", lines)
    print("\n".join(lines)); lines.clear()
    n1 = run_many(camp[:9], 1, False, 1, seeds, "gatotkaca")
    campaign_report(n1, "C. Bab 1 stage 1-9: Normal, pemain baru TANPA Pusaka, Gatotkaca", lines)
    e = run_many([endless], 1, True, 1, seeds, "gatotkaca")
    campaign_report(e, "D. Mode tanpa akhir, Pusaka lengkap", lines)
    print("\n".join(lines)); lines.clear()
    # E. menara saja: tanpa hero & tanpa mantra (Bab 1 tanpa Pusaka, selebihnya Pusaka alami)
    t1 = run_many(camp[:10], 1, False, 1, seeds, "none")
    t1.update(run_many(camp[10:], 1, True, 1, seeds, "none"))
    campaign_report(t1, "E. Normal, MENARA SAJA (tanpa hero & mantra), pemain cakap", lines)
    t0 = run_many(camp[:10], 1, False, 0, seeds, "none")
    t0.update(run_many(camp[10:20], 1, True, 0, seeds, "none"))
    campaign_report(t0, "F. Bab 1-2 Normal, MENARA SAJA, pemain santai", lines)
    print("\n".join(lines)); lines.clear()
    # G. Neraka harus sungguh sulit: pemain cakap umumnya menang tapi kehilangan nyawa
    g = run_many(camp, 2, True, 1, seeds, "rotasi")
    campaign_report(g, "G. Neraka, pemain cakap, hero bergiliran", lines)
    print("\n".join(lines)); lines.clear()
    G = [agg(r) for r in g.values()]
    import multiprocessing as mp
    with mp.Pool() as pool:
        mx = pool.map(_job_max, [(si, h) for si in camp for h in ("gatotkaca", "srikandi", "barong")], chunksize=4)
    impossible = [si + 1 for si in camp if not any(w for i, w in mx if i == si)]
    gwin = 100.0 * sum(x["wins"] for x in G) / sum(x["n"] for x in G)
    gpct = sum(x["avgPct"] for x in G) / len(G)
    tpct = sum(agg(r)["avgPct"] for r in t1.values()) / len(t1)
    T1 = {si: agg(r) for si, r in t1.items()}
    T0 = {si: agg(r) for si, r in t0.items()}

    A = {si: agg(r) for si, r in a.items()}
    C = {si: agg(r) for si, r in c.items()}
    N1 = {si: agg(r) for si, r in n1.items()}
    leaks = [(si, A[si]) for si in camp if A[si]["worstLeak"] > 0.25 * A[si]["maxLives"]]
    # kurva: dalam tiap bab stage awal lebih longgar dari stage akhir; tanpa lonjakan antar-stage berurutan
    rising = all(sum(x["avgPct"] for _, x in rows[0:3]) / 3 >= sum(x["avgPct"] for _, x in rows[6:10]) / 4 - 2 for rows in chap_a.values())
    spikes = [si for si in camp[1:] if A[si - 1]["avgPct"] - A[si]["avgPct"] > 35]
    checks = [
        ("Normal: 100/100 stage menang (3 percobaan, 20 hero bergiliran)", all(A[i]["wins"] == A[i]["n"] for i in camp)),
        ("Santai: 100/100 stage menang oleh pemain santai", all(C[i]["wins"] == C[i]["n"] for i in camp)),
        ("Tidak ada gelombang bocor > 25%% nyawa (Normal, termasuk 10 Boss Stage)", not leaks),
        ("Bab 1 stage 1-9 menang di Normal tanpa Pusaka", all(N1[i]["wins"] == N1[i]["n"] for i in camp[:9])),
        ("Kurva tiap bab menanjak (stage 1-3 lebih longgar dari stage 7-10)", rising),
        ("Tidak ada lonjakan: sisa nyawa antar-stage berurutan turun <= 35 poin", not spikes),
        ("Mode tanpa akhir + Pusaka bertahan >= 20 gelombang", agg(e[endless])["waves"] >= 20),
        ("Menara saja (tanpa hero & mantra): 100/100 stage menang", all(T1[i]["wins"] == T1[i]["n"] for i in camp)),
        ("Menara saja, pemain santai: Bab 1-2 menang", all(T0[i]["wins"] == T0[i]["n"] for i in camp[:20])),
        ("Normal tidak datar: menara saja menyisakan 45-85%% nyawa (kini %.0f%%%%)" % tpct, 45 <= tpct <= 85),
        ("Neraka tidak mustahil: tiap stage bisa dimenangkan pemain maksimal %s" % (impossible or ""), not impossible),
        ("Neraka menantang: menang 75-98%% (kini %.0f%%%%), sisa nyawa 45-90%% (kini %.0f%%%%)" % (gwin, gpct), 75 <= gwin <= 98 and 45 <= gpct <= 90),
    ]
    print("\n== HASIL KPI")
    for name, ok in checks:
        print("  [%s] %s" % ("LULUS" if ok else "GAGAL", name.replace("%%", "%")))
    if leaks:
        print("  Bocor > 25%: " + ", ".join("%d %s (%d/%d g%s)" % (si + 1, STAGES[si]["name"], x["worstLeak"], x["maxLives"], x["worstWave"]) for si, x in leaks))
    if spikes:
        print("  Lonjakan di stage: " + ", ".join(str(si + 1) for si in spikes))
    return all(ok for _, ok in checks)


def heroes_report(seeds, only=None):
    """Bandingkan semua hero: Bab 1 tanpa Pusaka & 10 Boss Stage dengan Pusaka alami (Normal, pemain cakap)."""
    camp = [i for i, s in enumerate(STAGES) if not s["endless"]]
    b1, boss = camp[:10], [i for i in camp if STAGES[i].get("bossId")]
    ids = only or list(HEROES)
    print("\n== Perbandingan hero (rata-rata %% sisa nyawa; menang dari %d percobaan per kolom)" % (10 * seeds))
    print("%-22s %-18s %-14s %-14s %-8s %s" % ("Hero", "Jurus", "Bab 1 tanpa P.", "10 Boss Stage", "Gabung", "Boss terlemah"))
    rows = []
    for h in ids:
        r1 = run_many(b1, 1, False, 1, seeds, h)
        r2 = run_many(boss, 1, True, 1, seeds, h)
        a1 = [agg(r1[si]) for si in b1]
        a2 = [agg(r2[si]) for si in boss]
        p1 = sum(x["avgPct"] for x in a1) / len(a1)
        p2 = sum(x["avgPct"] for x in a2) / len(a2)
        w1 = sum(x["wins"] for x in a1); w2 = sum(x["wins"] for x in a2)
        worst = min(zip(boss, a2), key=lambda z: z[1]["avgPct"])
        comb = (p1 + p2) / 2
        rows.append((h, comb))
        print("%-22s %-18s %3.0f%% (%2d)     %3.0f%% (%2d)     %4.1f    %d. %s %.0f%%" % (HEROES[h]["name"], HEROES[h]["skill"].split(".")[1], p1, w1, p2, w2, comb,
              worst[0] + 1, STAGES[worst[0]]["name"], worst[1]["avgPct"]), flush=True)
    vals = [c for _, c in rows]
    print("Rentang gabungan: %.1f .. %.1f (selisih %.1f poin)" % (min(vals), max(vals), max(vals) - min(vals)))
    return dict(rows)

def main():
    global DT
    ap = argparse.ArgumentParser()
    ap.add_argument("--diff", type=int, nargs="*", default=[1])
    ap.add_argument("--stage", type=int, nargs="*")
    ap.add_argument("--pusaka", action="store_true")
    ap.add_argument("--ai", type=int, default=1, help="0 = pemain santai, 1 = pemain cakap")
    ap.add_argument("--hero", default="gatotkaca", choices=list(HEROES) + ["rotasi", "none"], help="rotasi = ganti hero tiap percobaan; none = menara saja (tanpa hero & mantra)")
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("--dt", type=float, default=0.05)
    ap.add_argument("--kpi", action="store_true", help="cek semua target KPI balancing")
    ap.add_argument("--heroes", action="store_true", help="bandingkan semua hero (Bab 1 & 10 Boss Stage)")
    ap.add_argument("--only", nargs="*", help="(dengan --heroes) hanya hero tertentu")
    ap.add_argument("--curve", action="store_true", help="kurva 100 stage (paralel) + ringkasan per bab")
    ap.add_argument("--json", help="(dengan --curve) simpan hasil per stage ke file JSON")
    a = ap.parse_args()
    DT = a.dt
    if a.kpi:
        ok = kpi(a.seeds)
        if a.heroes:
            heroes_report(a.seeds)
        raise SystemExit(0 if ok else 1)
    if a.heroes:
        heroes_report(a.seeds, a.only)
        return
    if a.curve:
        lines = []
        camp = [i for i, s in enumerate(STAGES) if not s["endless"]]
        dump = {}
        for d in a.diff:
            r = run_many(camp, d, a.pusaka, a.ai, a.seeds, a.hero)
            dump[d] = {si: agg(v) for si, v in r.items()}
            campaign_report(r, "%s, %s, %s, hero %s" % (NAMES[d], "pemain cakap" if a.ai else "pemain santai", "Pusaka alami" if a.pusaka else "tanpa Pusaka", a.hero), lines)
        print("\n".join(lines))
        if a.json:
            import json
            json.dump(dump, open(a.json, "w"))
        return
    stages = a.stage if a.stage is not None else range(len(STAGES))
    for d in a.diff:
        print_table(stages, d, a.pusaka, a.ai, a.seeds, a.hero)


if __name__ == "__main__":
    main()







