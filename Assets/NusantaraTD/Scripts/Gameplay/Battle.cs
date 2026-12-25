using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Satu sesi permainan di sebuah stage: emas, nyawa, semua entitas, gelombang, mantra.</summary>
    public class Battle : MonoBehaviour
    {
        public static Battle I;

        public StageDef stage;
        public Difficulty diff;
        public Level level;
        public int gold, lives, maxLives;
        public readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Enemy> pending = new List<Enemy>();
        public readonly List<Tower> towers = new List<Tower>();
        public readonly List<Unit> units = new List<Unit>();
        public readonly List<Projectile> projectiles = new List<Projectile>();
        readonly List<Projectile> newProjectiles = new List<Projectile>();
        // Pool milik battle: setiap jenis menyimpan visual saja; objek gameplay tetap baru.
        const int ProjectilePoolLimit = 32;
        readonly Dictionary<string, Stack<Transform>> projectileVisuals = new Dictionary<string, Stack<Transform>>();
        public readonly List<GroundFire> fires = new List<GroundFire>();
        public Hero hero;
        // buff jurus Semangat (Cut Nyak Dhien, Gajah Mada): damage menara dalam radius
        public float towerBuffT, towerBuffR, towerBuffMul = 1f;
        public Vector3 towerBuffPos;

        public float TowerBuff(Vector3 p) => towerBuffT > 0f && (p - towerBuffPos).sqrMagnitude < towerBuffR * towerBuffR ? towerBuffMul : 1f;
        public WaveManager waves;
        public Spells spells;
        public bool ended, won;
        /// <summary>Pose kemenangan sedang ditampilkan; waktu visual tetap berjalan sebentar sebelum layar hasil.</summary>
        public bool celebrating;
        public float endedFor;    // detik sejak pertempuran selesai (tak terskala)
        public const float CelebrateTime = 2.0f;
        public int stars, kepengEarned, kills, wavesSurvived;
        public bool kepengDoubled;   // hadiah sudah dilipatduakan lewat iklan
        public float elapsed;
        public float bountyMul = 1f;
        public string banner; public float bannerT; public Color bannerColor = Color.white;
        public EnemyDef newEnemyPopup;
        public bool perfect = true;
        public bool newRecord;
        public BattleRules rules = new BattleRules();
        public bool ExpeditionChoice; public int ExpeditionChoicesMade;
        public bool ExpeditionClear => enemies.Count==0&&pending.Count==0;
        public void ChooseExpedition(int choice)
        { if(!ExpeditionChoice||choice<0||choice>2)return; ExpeditionChoice=false; ExpeditionChoicesMade++; if(choice==0)gold+=110; else if(choice==1)lives=Mathf.Min(maxLives,lives+3); else spells.Reduce(15f); }
        float gamelanT;

        // ------------------------------------------------------------ berkah Endless Nusantara
        public enum Blessing { Damage, Tempo, Hero, Jurus, Emas, Nyawa, Mantra, Panen }
        public static readonly int BlessingKinds = System.Enum.GetValues(typeof(Blessing)).Length;
        public readonly int[] blessings = new int[BlessingKinds];
        public int blessSeed;
        /// <summary>Tiga pilihan berkah yang sedang ditawarkan (null = tidak ada).</summary>
        public Blessing[] BlessingOffer;
        public int BlessingsTaken { get { int n = 0; foreach (var v in blessings) n += v; return n; } }

        public void OfferBlessing()
        {
            if (BlessingOffer != null) return;
            var rng = new System.Random(blessSeed * 31 + BlessingsTaken * 977 + stage.index);
            var left = new List<Blessing>((Blessing[])System.Enum.GetValues(typeof(Blessing)));
            BlessingOffer = new Blessing[3];
            for (int i = 0; i < 3; i++) { int k = rng.Next(left.Count); BlessingOffer[i] = left[k]; left.RemoveAt(k); }
            Sfx.Play("levelup", 0.8f);
        }

        public void ChooseBlessing(int i)
        {
            if (BlessingOffer == null || i < 0 || i >= BlessingOffer.Length) return;
            var k = BlessingOffer[i];
            BlessingOffer = null;
            blessings[(int)k]++;
            ApplyBlessing(k);
            if (k == Blessing.Emas) gold += BlessingGold;
            if (k == Blessing.Nyawa) { lives += 3; maxLives = Mathf.Max(maxLives, lives); }
            RecomputeGamelan();
            Sfx.Play("koin");
        }

        public int BlessingGold => 150 + 10 * Mathf.Max(0, waves.current);

        /// <summary>Bagian berkah yang menetap di objek lain; dipanggil lagi saat pertempuran dilanjutkan.</summary>
        void ApplyBlessing(Blessing k)
        {
            if (k == Blessing.Hero) hero.Bless(1.2f);
            if (k == Blessing.Jurus) hero.relicCdMul *= 0.88f;
            if (k == Blessing.Panen) bountyMul += 0.15f;
        }

        public float BlessingSpellCd => Mathf.Pow(0.85f, blessings[(int)Blessing.Mantra]);

        /// <summary>Aura Pendopo Gamelan: tiap menara memakai bonus terbesar dari gamelan yang menjangkaunya.</summary>
        void RecomputeGamelan()
        {
            foreach (var t in towers) { t.gBuff = 1f; t.gSpd = 1f; t.synergyDamage = 1f; t.synergySpeed = 1f; }
            foreach (var g in towers)
            {
                if (g.def.kind != TowerKind.Gamelan) continue;
                var gl = g.L;
                float r2 = g.Range * g.Range;
                foreach (var t in towers)
                {
                    if (t == g || t.def.kind == TowerKind.Gamelan || (t.Pos - g.Pos).sqrMagnitude > r2) continue;
                    t.gBuff = Mathf.Max(t.gBuff, 1f + gl.buff * g.ElementDamage + g.Profile.AuraDamage);
                    t.gSpd = Mathf.Max(t.gSpd, 1f + gl.buffSpd + g.Profile.AuraSpeed);
                }
            }
            // Tiga pasangan peran: hanya menara berunsur, dalam 3,2 petak, bonus maksimum tidak bertumpuk.
            for(int i=0;i<towers.Count;i++)
            {
                var a=towers[i];if(a.Recipe==null)continue;
                for(int j=i+1;j<towers.Count;j++)
                {
                    var b=towers[j];if(b.Recipe==null||(a.Pos-b.Pos).sqrMagnitude>10.24f)continue;
                    if(PairKind(a,b,TowerKind.Meriam,TowerKind.Dukun))
                    { a.synergyDamage=Mathf.Max(a.synergyDamage,1.05f); b.synergyDamage=Mathf.Max(b.synergyDamage,1.05f); }
                    else if(PairKind(a,b,TowerKind.Panah,TowerKind.Gamelan))
                    { a.synergySpeed=Mathf.Max(a.synergySpeed,1.04f); b.synergySpeed=Mathf.Max(b.synergySpeed,1.04f); }
                    else if(PairKind(a,b,TowerKind.Bambu,TowerKind.Pendekar))
                    { a.synergyDamage=Mathf.Max(a.synergyDamage,1.04f); b.synergyDamage=Mathf.Max(b.synergyDamage,1.04f); }
                }
            }
            ApplyTowerBlessings();
        }
        void ApplyTowerBlessings()
        {
            float d = 1f + 0.12f * blessings[(int)Blessing.Damage], s = 1f + 0.08f * blessings[(int)Blessing.Tempo];
            if (d > 1f || s > 1f) foreach (var t in towers) { t.gBuff *= d; t.gSpd *= s; }
        }
        static bool PairKind(Tower a,Tower b,TowerKind x,TowerKind y) => (a.def.kind==x&&b.def.kind==y)||(a.def.kind==y&&b.def.kind==x);
        public string newSkin;        // skin baru didapat di battle ini (event)
        public RelicDef newRelic;     // pusaka pribadi baru (Boss Stage pertama bab)

        public static Battle Create(StageDef st, Difficulty diff, string heroId, bool useEmas, bool useNyawa, BattleRules rules = null)
        {
            var go = new GameObject("Battle");
            var b = go.AddComponent<Battle>();
            I = b;
            if (rules != null) b.rules = rules;
            b.Setup(st, diff, heroId, useEmas, useNyawa);
            return b;
        }

        void Setup(StageDef st, Difficulty d, string heroId, bool useEmas, bool useNyawa)
        {
            stage = st; diff = d;
            level = new Level(st, transform);
            int luhur = Meta.Luhur("kerajaan");
            gold = st.startGold + (int)Meta.Mod("kerajaan1", 60) + 40 * luhur + (useEmas ? 150 : 0);
            maxLives = lives = (d == Difficulty.Neraka ? 10 : st.lives + luhur + (int)Meta.Mod("kerajaan2", 3) + (useNyawa ? 5 : 0));
            if (d == Difficulty.Santai) { maxLives += 10; lives = maxLives; }
            // aturan mode tantangan / mingguan / event
            if (rules.lives >= 0) maxLives = lives = rules.lives;
            gold = Mathf.RoundToInt(gold * rules.goldMul) + Live.RelicGold(heroId);
            bountyMul = 1f + Meta.Mod("kerajaan3", 0.12f);
            waves = new WaveManager(this);
            blessSeed = UnityEngine.Random.Range(1, 1 << 20);
            spells = new Spells(this);

            // hero muncul di dekat tengah jalur pertama
            var hd = DB.Hero(heroId);
            float mid = level.PathLength(0) * 0.45f;
            Vector3 hp = level.PathPoint(0, mid, out var dir);
            hp += new Vector3(-dir.z, 0, dir.x) * 0.6f;
            hero = new Hero(hd, Meta.HeroLevel(hd.id), level.ClampToMap(hp));
            units.Add(hero);
            Banner(rules.IsNormal ? st.name : rules.title, rules.IsNormal ? new Color(1f, 0.9f, 0.6f) : new Color(1f, 0.6f, 0.35f), 3f);
        }

        /// <summary>Pasang kembali keadaan dari simpanan (dipanggil tepat setelah Create).</summary>
        public void Resume(BattleSave.State s)
        {
            foreach (var ts in s.towers)
            {
                var kind = (TowerKind)ts.kind;
                var tile = new Vector2Int(ts.x, ts.z);
                if (!DB.Towers.TryGetValue(kind, out var def) || !level.CanBuild(tile)) continue;
                var spot = level.Commit(level.SpotFor(tile));
                var t = new Tower(def, spot);
                spot.tower = t;
                towers.Add(t);
                t.Restore(ts);
            }
            foreach (var es in s.enemies)
            {
                var d = DB.Enemy(es.id);
                if (d == null) continue;
                float mul = DB.EnemyHpMul(stage, Mathf.Max(0, s.wave), diff) * (d.boss && !stage.endless ? DB.BossHpMul : 1f);
                var e = new Enemy(d, Mathf.Clamp(es.path, 0, level.paths.Count - 1), mul, es.dist) { speedMul = rules.enemySpeed };
                e.hp = Mathf.Min(es.hp, e.maxHp);
                e.shield = es.shield;
                pending.Add(e);
            }
            gold = s.gold; lives = s.lives; maxLives = s.maxLives; kills = s.kills; perfect = s.perfect; elapsed = s.elapsed;
            spells.petirT = s.petir; spells.balaT = s.bala;
            if (s.bless != null)
                for (int i = 0; i < s.bless.Length && i < blessings.Length; i++)
                {
                    blessings[i] = s.bless[i];
                    for (int n = 0; n < s.bless[i]; n++) ApplyBlessing((Blessing)i);
                }
            if (s.blessSeed > 0) blessSeed = s.blessSeed;
            hero.xpEarned = s.xp; hero.skillT = s.heroSkill;
            hero.pos = hero.home = level.ClampToMap(s.heroHome);
            hero.root.position = hero.pos;
            if (s.heroHp > 0f) hero.hp = Mathf.Min(s.heroHp, hero.maxHp); else hero.Kill();
            waves.Resume(s.wave);
            Banner("Pertempuran dilanjutkan", new Color(1f, 0.9f, 0.6f), 3f);
        }

        public void Banner(string text, Color c, float t = 2.5f) { banner = text; bannerColor = c; bannerT = t; }

        void Update()
        {
            if (ended) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            elapsed += dt;
            if (bannerT > 0) bannerT -= Time.unscaledDeltaTime;
            if (lifeLostT > 0) lifeLostT -= Time.unscaledDeltaTime;

            if (pending.Count > 0) { enemies.AddRange(pending); pending.Clear(); }
            waves.Tick(dt);
            spells.Tick(dt);
            for (int i = 0; i < enemies.Count; i++) enemies[i].Tick(dt);
            gamelanT -= dt;
            if (gamelanT <= 0f) { gamelanT = 0.5f; RecomputeGamelan(); }
            for (int i = 0; i < towers.Count; i++) towers[i].Tick(dt);
            for (int i = 0; i < units.Count; i++) { units[i].Tick(dt); units[i].AnimTick(); }
            for (int i = 0; i < projectiles.Count; i++) projectiles[i].Tick(dt);
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                fires[i].Tick(dt);
                if (fires[i].life <= 0) { Destroy(fires[i].tr.gameObject); fires.RemoveAt(i); }
            }
            if (newProjectiles.Count > 0) { projectiles.AddRange(newProjectiles); newProjectiles.Clear(); }
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                if (!p.done) continue;
                ReturnProjectileVisual(p.kind, p.tr);
                p.tr = null;
                p.target = null;
                p.onHit = null;
            }
            projectiles.RemoveAll(p => p.done);

            // bersihkan musuh mati / lolos
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e.Active) continue;
                if (e.blocker != null) { e.blocker.target = null; e.blocker = null; }
                foreach (var u in units) if (u.target == e) u.target = null;
                if (e.dead) StartCoroutine(DeathAnim(e.root, HdAssets.Die(e.hd)));
                else Destroy(e.root.gameObject);
                enemies.RemoveAt(i);
            }
            for (int i = units.Count - 1; i >= 0; i--)
                if (units[i].isMilitia && units[i].dead) { Destroy(units[i].root.gameObject); units.RemoveAt(i); }

            // menang / kalah
            if (lives <= 0) End(false);
            else if (waves.AllDone && enemies.Count == 0 && pending.Count == 0) End(true);
        }

        System.Collections.IEnumerator DeathAnim(Transform t, float hdDie = 0f)
        {
            if (hdDie > 0f)
            {
                // model HD: biarkan animasi jatuh selesai, diam sebentar, lalu terurai jadi bara (atau tenggelam ke tanah)
                yield return new WaitForSeconds(hdDie + (CharFx.On ? 0.1f : 0.35f));
                var g = t != null ? t.GetComponent<CharGlow>() : null;
                if (g != null && CharFx.On && Mat.CharReady)
                {
                    bool done = false;
                    g.Dissolve(true, 0.85f, () => done = true);
                    float guard = 2f;
                    while (!done && t != null && (guard -= Time.deltaTime) > 0f) yield return null;
                    if (t != null) Destroy(t.gameObject);
                    yield break;
                }
                float s = 0;
                while (s < 1f && t != null) { s += Time.deltaTime * 1.6f; t.position += Vector3.down * Time.deltaTime * 0.6f; yield return null; }
                if (t != null) Destroy(t.gameObject);
                yield break;
            }
            float k = 0;
            Vector3 s0 = t.localScale;
            while (k < 1f && t != null)
            {
                k += Time.deltaTime * 3.5f;
                t.localScale = s0 * (1f - k);
                t.position += Vector3.down * Time.deltaTime * 0.5f;
                t.Rotate(0, Time.deltaTime * 400f, 0);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        // --------------------------------------------------------------------- spawn
        public Enemy SpawnEnemy(string id, int path, float dist, bool minion = false)
        {
            var d = DB.Enemy(id);
            path = Mathf.Clamp(path, 0, level.paths.Count - 1);
            float mul = DB.EnemyHpMul(stage, Mathf.Max(0, waves.current), diff);
            if (d.boss && !stage.endless) mul *= DB.BossHpMul;
            var e = new Enemy(d, path, mul, dist) { speedMul = rules.enemySpeed };
            pending.Add(e);
            if (!rules.Practice && Meta.MarkSeen(d.id) && !minion) newEnemyPopup = d;
            if (d.boss)
            {
                if (Cinema.Motion) Cinema.BossIntro(e);   // nama boss tampil di bingkai sinematik
                else Banner("BOSS: " + d.name.ToUpper(), new Color(1f, 0.35f, 0.25f), 3.5f);
                Sfx.Play("boss", 1f);
                Sfx.Play("raung_" + d.id, 0.9f);
                HdAssets.Roar(e.hd, 1.0f);   // waktu berjalan 0,35x saat sinematik: terlihat hampir 3 detik
                Sfx.BossMusic(true);
                Game.Shake(0.4f);
                Haptics.Heavy();
            }
            return e;
        }

        public void OnEnemyKilled(Enemy e)
        {
            int g = Mathf.RoundToInt(e.def.bounty * bountyMul);
            gold += g;
            kills++;
            if (!rules.Practice) Meta.Track("kill", 1);
            if (e.def.boss)
            {
                Meta.Track("boss", 1);
                Game.Shake(0.5f);
                Fx.I.Burst(e.pos + Vector3.up, e.def.c2, 3f, 0.7f);
                Fx.I.Shockwave(e.pos, new Color(1f, 0.85f, 0.45f), 3.2f, 0.9f);
                Cinema.HitStop(0.12f); Cinema.SlowMotion(1.1f, 0.3f);
                Haptics.Heavy();
                Sfx.Play("ledak", 0.9f, 0.7f);
                StopBossMusicIfDone();
            }
            if (e.lastHitByHero && hero != null) hero.xpEarned += Mathf.Max(1, e.def.bounty / 2);
            Fx.I.Text(e.pos + Vector3.up * 1.2f, "+" + g, new Color(1f, 0.85f, 0.2f), 0.8f);
            Fx.I.Debris(e.pos + Vector3.up * 0.4f, e.def.c1, e.def.boss ? 30 : 7, e.def.boss ? 5f : 2.5f);
            Sfx.Play("mati", 0.4f);
            if (!string.IsNullOrEmpty(e.def.splitId))
                for (int i = 0; i < e.def.splitCount; i++)
                    SpawnEnemy(e.def.splitId, e.path, Mathf.Max(0, e.dist - 0.25f * i), true).offset = UnityEngine.Random.Range(-0.35f, 0.35f);
        }

        /// <summary>Kembali ke musik bab bila tidak ada boss lain yang masih hidup.</summary>
        void StopBossMusicIfDone()
        {
            foreach (var o in enemies) if (o.Active && o.def.boss) return;
            Sfx.BossMusic(false);
        }

        /// <summary>Sisa waktu kilatan merah tepi layar saat nyawa hilang.</summary>
        public float lifeLostT;

        public void OnEnemyEscaped(Enemy e)
        {
            lives -= e.def.lives;
            perfect = false;
            if (e.def.boss) StopBossMusicIfDone();
            if (e.def.stealGold > 0) { gold = Mathf.Max(0, gold - e.def.stealGold); Banner("Emas dicuri " + e.def.name + "! -" + e.def.stealGold, new Color(1f, 0.7f, 0.3f), 1.5f); }
            lifeLostT = 0.6f;
            Sfx.Play("bocor", 0.8f);
            Game.Shake(0.15f);
            Haptics.Medium();
        }

        Transform RentProjectileVisual(string kind, Vector3 from)
        {
            Transform tr = null;
            if (projectileVisuals.TryGetValue(kind, out var pool))
                while (pool.Count > 0 && tr == null) tr = pool.Pop();
            if (tr == null)
            {
                tr = Models.Projectile(kind).transform;
                tr.SetParent(transform, false);
            }
            tr.SetPositionAndRotation(from, Quaternion.identity);
            var spin = tr.Find("Spin");
            if (spin != null) spin.localRotation = Quaternion.identity;
            tr.gameObject.SetActive(true);
            return tr;
        }

        void ReturnProjectileVisual(string kind, Transform tr)
        {
            if (tr == null) return;
            if (!projectileVisuals.TryGetValue(kind, out var pool))
                projectileVisuals[kind] = pool = new Stack<Transform>();
            if (pool.Count >= ProjectilePoolLimit) Destroy(tr.gameObject);
            else
            {
                tr.gameObject.SetActive(false);
                pool.Push(tr);
            }
        }

        // --------------------------------------------------------------------- proyektil
        public Projectile Shoot(string kind, Vector3 from, Enemy target, float speed, bool unused, Action<Vector3> onHit)
        {
            var p = new Projectile { kind = kind, pos = from, target = target, speed = speed, onHit = onHit, end = target.pos };
            p.tr = RentProjectileVisual(kind, from);
            newProjectiles.Add(p);
            return p;
        }

        public Projectile ShootAt(string kind, Vector3 from, Vector3 to, float flight, float arc, Action<Vector3> onHit)
        {
            var p = new Projectile { kind = kind, pos = from, start = from, end = to, ballistic = true, flight = flight, arc = arc, onHit = onHit };
            p.tr = RentProjectileVisual(kind, from);
            newProjectiles.Add(p);
            return p;
        }

        public void AddFire(Vector3 p, float r, float dps, float dur)
        {
            var f = new GroundFire { pos = p, radius = r, dps = dps, life = dur };
            f.tr = Models.P(transform, MeshFactory.Disc(10), new Color(1f, 0.45f, 0.1f), p + Vector3.up * 0.04f, new Vector3(r * 2, 1, r * 2), default(Vector3), 1.6f);
            fires.Add(f);
        }

        // --------------------------------------------------------------------- aksi pemain
        public bool CanAfford(int c) => gold >= c;

        public Tower Build(BuildSpot s, TowerKind k)
        {
            var d = DB.Towers[k];
            if (!rules.Allows(k) || !d.Unlocked) return null;
            int cost = d.baseLevels[0].cost;
            if (s.tower != null || gold < cost || !level.CanBuild(s.tile)) return null;
            s = level.Commit(s);
            gold -= cost;
            var t = new Tower(d, s);
            s.tower = t;
            towers.Add(t);
            if (!rules.Practice) Meta.Track("build", 1);
            Fx.I.Debris(s.pos + Vector3.up * 0.3f, new Color(0.6f, 0.5f, 0.35f), 10, 2.5f);
            Particles.BuildPuff(s.pos);
            Sfx.Play("bangun", 0.9f);
            return t;
        }

        /// <summary>Pindahkan menara ke petak kosong lain, gratis (bangun bebas).</summary>
        public bool Move(Tower t, Vector2Int tile)
        {
            if (t == null || t.spot.tile == tile || !level.CanBuild(tile, t)) return false;
            var ns = level.Commit(level.SpotFor(tile));
            if (ns.tower != null) return false;
            var old = t.spot;
            old.tower = null;
            ns.tower = t;
            t.Relocate(ns);
            level.Release(old);
            Sfx.Play("bangun", 0.7f, 1.2f);
            return true;
        }

        public bool Upgrade(Tower t)
        {
            int c = t.NextCost;
            if (c < 0 || gold < c) return false;
            gold -= c;
            t.Upgrade();
            Sfx.Play("levelup", 0.8f);
            return true;
        }

        public bool Branch(Tower t, int b)
        {
            if (t.level != 3) return false;
            int c = (b == 2 ? t.def.branchB : t.def.branchA)[0].cost;
            if (gold < c) return false;
            gold -= c;
            t.ChooseBranch(b);
            Sfx.Play("levelup", 1f);
            return true;
        }

        public bool HasFusedGamelan => towers.Exists(t => t.def.kind == TowerKind.Gamelan && t.Recipe != null && t.Recipe.IsFusion);
        public int FeaturedConduction {get;private set;}
        public void RecordElementReaction(int kind)
        { if(rules.expeditionFeatured&&kind==2&&FeaturedConduction<3)FeaturedConduction++; }
        public Tower LessonTower {get;private set;}
        public void SetupFusionLesson()
        {
            Live.AddStat("metrics:fusion-lesson-start",1);
            Meta.Save();
            foreach(var spot in level.spots)
                if(spot.tower==null&&level.CanBuild(spot.tile)){LessonTower=Build(spot,TowerKind.Panah);break;}
            if(LessonTower==null)return;
            Upgrade(LessonTower); Upgrade(LessonTower);
            Infuse(LessonTower,TowerElement.Fire);
            Branch(LessonTower,1); Upgrade(LessonTower);
            gold=Mathf.Max(gold,LessonTower.ElementCost);
        }

        public bool FinishFusionLesson(TowerElement element)
        {
            if(rules.mode!=PlayMode.LatihanFusi||LessonTower==null||LessonTower.secondElement!=TowerElement.None)return false;
            if(element!=TowerElement.Water&&element!=TowerElement.Ice)return false;
            return Infuse(LessonTower,element);
        }

        readonly HashSet<TowerKind> weeklyInfusedTypes = new HashSet<TowerKind>();
        public int WeeklyInfusedTypes => weeklyInfusedTypes.Count;
        public bool Infuse(Tower t, TowerElement e)
        {
            if (ended || t == null || !towers.Contains(t) || !t.CanInfuse(e) || gold < t.ElementCost) return false;
            int cost = t.ElementCost;
            if (!t.Infuse(e)) return false;
            if(rules.mode==PlayMode.Mingguan && t.secondElement!=TowerElement.None)weeklyInfusedTypes.Add(t.def.kind);
            gold -= cost;
            string key = t.LegendaryKind>0?LegendaryFusion.Key(t.def.id,t.LegendaryKind):ElementCatalog.DiscoveryKey(t.Recipe);
            if (Live.Stat(key) == 0) { Live.SetStat(key, 1); Meta.Save(); }
            if(t.secondElement!=TowerElement.None&&Live.Stat("tutorial:first-fusion")==0){Live.SetStat("tutorial:first-fusion",1);Live.AddStat("metrics:first-fusion",1);Meta.Save();Banner(Loc.En?"First fusion! View it in the Pusaka Codex.":"Fusi pertama! Lihat resepnya di Kamus Pusaka.",Color.yellow,3f);}
            Sfx.Play("levelup", 1f);
            return true;
        }

        public void Sell(Tower t)
        {
            gold += t.SellValue;
            t.Destroy();
            level.Release(t.spot);
            towers.Remove(t);
            Fx.I.Debris(t.Pos + Vector3.up * 0.3f, new Color(1f, 0.85f, 0.3f), 10, 2.5f, 0.06f);
            Sfx.Play("jual", 0.9f);
        }

        // --------------------------------------------------------------------- akhir
#if UNITY_STANDALONE || UNITY_EDITOR
        public void ShotWin() { End(true); }
#endif

        void End(bool win)
        {
            if (ended) return;
            ended = true; won = win;
            if (BattleSave.Supports(this)) BattleSave.Clear();
            if (rules.mode == PlayMode.UjiPerforma) return;
            if (win && Cinema.Motion && hero != null && !hero.dead)
            {
                celebrating = true;
                foreach (var u in units) u.Celebrate();
                Cinema.Victory(hero.pos);
                Fx.I.Burst(hero.pos + Vector3.up, new Color(1f, 0.82f, 0.35f), 1.6f, 0.9f);
            }
            if (rules.mode == PlayMode.CobaHero) { wavesSurvived = waves.current + (win ? 1 : 0); stars = win ? 3 : 0; Sfx.Play(win ? "menang" : "kalah", 1f); return; }
            if(rules.mode==PlayMode.LatihanFusi)
            {
                if(win){Live.AddStat("metrics:fusion-lesson-win",1);Meta.Save();}
                wavesSurvived=win?1:0;
                stars=win?3:0;
                return;
            }
            wavesSurvived = waves.current + (win ? 1 : 0);
            if (hero != null)
            {
                int xp = hero.xpEarned + (win ? 60 + stage.index * 15 : 20);
                int before = Meta.HeroLevel(hero.def.id);
                Meta.AddHeroXp(hero.def.id, xp);
                if (Meta.HeroLevel(hero.def.id) > before) Banner(hero.def.name + " naik level!", new Color(1f, 0.9f, 0.3f), 3f);
            }
            if (rules.mode == PlayMode.Ekspedisi)
            {
                if(rules.expeditionReplay&&!rules.expeditionFeatured){Live.AddStat("metrics:expedition-replay-finished",1);Meta.Save();}
                if(rules.expeditionFeatured)
                    kepengEarned=Live.RecordFeaturedExpedition(rules.weekId,win,perfect,
                        HasFusedGamelan,FeaturedConduction);
                else if(!rules.expeditionReplay)
                    kepengEarned=Live.RecordExpedition(rules.weekId,win,wavesSurvived,rules.expeditionRisk);
                stars=win?3:0;
                Sfx.Play(win?"menang":"kalah",1f);
                return;
            }
            if (rules.mode == PlayMode.Mingguan)
            {
                int score = Mathf.Max(0, waves.current);
                kepengEarned = Live.RecordWeekly(rules.weekId, score, WeeklyInfusedTypes, out newRecord);
                won = false;
                Sfx.Play(newRecord ? "menang" : "kalah", 1f);
                return;
            }
            if (rules.mode == PlayMode.TanpaAkhir)
            {
                kepengEarned = Live.RecordEndless(stage.chapterIndex, Mathf.Max(0, waves.current), out newRecord);
                won = false;
                Sfx.Play(newRecord ? "menang" : "kalah", 1f);
                return;
            }
            if (win && (rules.mode == PlayMode.Heroik || rules.mode == PlayMode.Besi))
            {
                stars = 3;
                kepengEarned = Live.RecordChallengeWin(stage.index, rules.mode);
                Sfx.Play("menang", 1f);
                return;
            }
            if (win && rules.mode == PlayMode.Event)
            {
                stars = 3;
                kepengEarned = Live.RecordEventWin(rules.eventId, out newSkin);
                Sfx.Play("menang", 1f);
                return;
            }
            if (stage.endless)
            {
                int score = Mathf.Max(0, waves.current);
                if (score > Meta.Data.endlessBest) { Meta.Data.endlessBest = score; newRecord = true; PlayServices.ReportScore(PlayServices.BoardEndless, score); }
                kepengEarned = 10 + score * 4;
                Meta.Data.kepeng += kepengEarned;
                won = false;
                Meta.Save();
                Sfx.Play(newRecord ? "menang" : "kalah", 1f);
                return;
            }
            if (win)
            {
                stars = Meta.StarsFor(lives, maxLives);
                if (diff == Difficulty.Santai) stars = Mathf.Min(stars, 2);
                newRelic = Live.GrantChapterRelic(stage);   // pusaka pribadi bab (sekali)
                kepengEarned = Meta.RecordWin(stage.index, stars, diff, perfect);
                Sfx.Play("menang", 1f);
            }
            else
            {
                kepengEarned = 5 + waves.current * 2;
                Meta.Data.kepeng += kepengEarned;
                Meta.Save();
                Sfx.Play("kalah", 1f);
            }
        }

        public void Cleanup()
        {
            I = null;
            Destroy(gameObject);
        }
    }

    // =====================================================================================
    // PENGATUR GELOMBANG
    // =====================================================================================
    public class WaveManager
    {
        readonly Battle b;
        public int current = -1;
        public float countdown = -1f;   // > 0 berarti menunggu gelombang berikutnya
        public bool spawning;
        public const float Gap = 20f;
        bool resumed;                   // jeda pertama setelah dilanjutkan: tanpa bonus panggil awal (agar tidak bisa diulang-ulang)

        public void Resume(int wave)
        {
            current = wave;
            countdown = wave >= 0 ? Gap : -1f;
            resumed = true;
        }

        class Active { public SpawnGroup g; public int spawned; public float t; }
        readonly List<Active> active = new List<Active>();
        readonly Dictionary<int, WaveDef> cache = new Dictionary<int, WaveDef>();

        public WaveManager(Battle battle) { b = battle; }

        public int Total => b.stage.endless ? -1 : b.stage.waveCount;
        public bool Started => current >= 0;
        public bool LastWaveStarted => !b.stage.endless && current >= b.stage.waveCount - 1;
        public bool AllDone => LastWaveStarted && !spawning;
        bool ExpeditionGate => b.rules.mode==PlayMode.Ekspedisi && (current==3||current==7) && b.ExpeditionChoicesMade<(current==3?1:2);
        /// <summary>Endless Nusantara: setelah tiap 5 gelombang, medan harus bersih lalu berkah dipilih.</summary>
        bool BlessingGate => b.rules.mode == PlayMode.TanpaAkhir && current >= 0 && (current + 1) % Live.EndlessEvery == 0 && b.BlessingsTaken < (current + 1) / Live.EndlessEvery;
        public bool CanCall => !LastWaveStarted && !spawning && !ExpeditionGate && !BlessingGate && (b.LessonTower==null||b.LessonTower.secondElement!=TowerElement.None);

        public WaveDef Get(int w)
        {
            if (!cache.TryGetValue(w, out var wd)) { wd = DB.MakeWave(b.stage, w, b.diff); cache[w] = wd; }
            return wd;
        }

        /// <summary>Emas bila gelombang berikutnya dipanggil sekarang.</summary>
        public int EarlyBonus => current >= 0 && countdown > 0 && !resumed ? Mathf.CeilToInt(countdown * 1.5f) : 0;

        public WaveDef Next => LastWaveStarted ? null : Get(current + 1);

        /// <summary>Panggil gelombang berikutnya (lebih awal = bonus emas).</summary>
        public void Call()
        {
            if (!CanCall) return;
            int bonus = EarlyBonus;
            if (bonus > 0)
            {
                b.gold += bonus;
                b.spells.Reduce(countdown * 0.5f);
                Fx.I.Text(Vector3.up * 2f, "Bonus +" + bonus, new Color(1f, 0.85f, 0.2f), 1.4f);
                Meta.Track("early", 1);
            }
            StartWave();
        }

        void StartWave()
        {
            resumed = false;
            BattleSave.Write(b);
            current++;
            countdown = -1f;
            spawning = true;
            active.Clear();
            var wd = Get(current);
            foreach (var g in wd.groups) active.Add(new Active { g = g, t = g.delay });
            Sfx.Play("gong", 0.9f);
            string label = b.stage.endless ? "Gelombang " + (current + 1) : "Gelombang " + (current + 1) + "/" + b.stage.waveCount;
            if (wd.hasBoss) label += " - BOSS!";
            b.Banner(label, wd.hasBoss ? new Color(1f, 0.4f, 0.3f) : Color.white, 2f);
        }

        public void Tick(float dt)
        {
            if (spawning)
            {
                bool any = false;
                foreach (var a in active)
                {
                    if (a.spawned >= a.g.count) continue;
                    any = true;
                    a.t -= dt;
                    while (a.t <= 0 && a.spawned < a.g.count)
                    {
                        b.SpawnEnemy(a.g.enemyId, a.g.path, 0f);
                        a.spawned++;
                        a.t += a.g.interval;
                    }
                }
                if (!any)
                {
                    spawning = false;
                    if (!LastWaveStarted) countdown = Gap;
                }
            }
            else if (ExpeditionGate)
            { if(b.ExpeditionClear)b.ExpeditionChoice=true; }
            else if (BlessingGate) { if (b.ExpeditionClear) b.OfferBlessing(); }
            else if (countdown > 0)
            {
                countdown -= dt;
                if (countdown <= 0) StartWave();
            }
        }
    }

    // =====================================================================================
    // MANTRA
    // =====================================================================================
    public class Spells
    {
        readonly Battle b;
        public float petirT, balaT;
        public float PetirCd => 60f * (1f - Meta.Mod("mantra3", 0.2f)) * b.BlessingSpellCd;
        public float BalaCd => 40f * (1f - Meta.Mod("mantra3", 0.2f)) * b.BlessingSpellCd;
        public bool PetirReady => petirT <= 0;
        public bool BalaReady => balaT <= 0;

        public Spells(Battle battle) { b = battle; petirT = 8f; balaT = 3f; }

        public void Tick(float dt) { if (petirT > 0) petirT -= dt; if (balaT > 0) balaT -= dt; }
        public void Reduce(float s) { petirT -= s; balaT -= s; }

        public void CastPetir(Vector3 p)
        {
            if (!PetirReady || b.rules.noSpells) return;
            petirT = PetirCd;
            Meta.Track("spell", 1);
            float dmg = (120f + 26f * b.stage.SpellPower) * (1f + Meta.Mod("mantra1", 0.4f)) * (1f + 0.1f * Meta.Luhur("mantra"));
            if (b.stage.endless) dmg *= 1f + 0.05f * b.waves.current;
            float r = 1.7f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 land = p + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0, UnityEngine.Random.Range(-0.6f, 0.6f));
                b.ShootAt("sihir", land + new Vector3(0.5f, 7f, 0), land, 0.35f + i * 0.12f, 0f, q =>
                {
                    Fx.I.Lightning(q + Vector3.up * 6f, q, new Color(0.7f, 0.9f, 1f));
                    Fx.I.Burst(q + Vector3.up * 0.2f, new Color(0.6f, 0.85f, 1f), r * 0.6f);
                    Fx.I.Shockwave(q, new Color(0.6f, 0.85f, 1f), r);
                    foreach (var e in b.enemies)
                        if (e.Active && (e.pos - q).sqrMagnitude < r * r) { e.Damage(dmg / 3f, DamageType.Murni, false); e.Stun(0.6f); }
                    Sfx.Play("petir", 1f);
                    Game.Shake(0.15f);
                });
            }
        }

        public void CastBala(Vector3 p)
        {
            if (!BalaReady || b.rules.noSpells) return;
            balaT = BalaCd;
            Meta.Track("spell", 1);
            float power = 1f + 0.1f * Meta.Luhur("mantra");
            int n = 2 + (int)Meta.Mod("mantra2", 1);
            Vector3 c = b.level.ClosestPathPoint(p, out float d);
            if (d > 1.2f) c = b.level.ClampToMap(p);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 home = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.35f;
                var m = Models.Soldier(true, 1, out var body).transform;
                var u = new Unit(m, body, home + Vector3.up * 0f, home)
                {
                    isMilitia = true,
                    lifeT = 10f,
                    maxHp = (65 + Mathf.RoundToInt(20 * b.stage.SpellPower)) * power,
                    dmg = (7 + Mathf.RoundToInt(3 * b.stage.SpellPower)) * power,
                    armor = 0.1f,
                    interval = 0.9f,
                    engage = 1.4f
                };
                u.hp = u.maxHp;
                b.units.Add(u);
                Fx.I.Burst(home + Vector3.up * 0.3f, new Color(1f, 0.9f, 0.5f), 0.5f);
            }
            Sfx.Play("hero", 0.8f, 1.1f);
        }
    }
}


