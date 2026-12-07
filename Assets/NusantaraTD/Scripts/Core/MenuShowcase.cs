using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Pertempuran pajangan di layar depan: SEMUA hero berjaga di kedua sisi jalan dan bertarung melawan
    /// iring-iringan SEMUA jenis musuh (termasuk boss) yang terus berdatangan dari portal.
    /// Murni visual (bukan simulasi battle): serangan, jurus, efek, dan animasi kematian, kamera sinematik pelan.
    /// Objek menjadi anak menuRoot sehingga ikut hancur saat scene menu dibersihkan.
    /// </summary>
    public class MenuShowcase
    {
        class Fighter
        {
            public Transform root;
            public Animation anim;
            public HeroDef hero;
            public EnemyDef enemy;
            public Vector3 home;
            public float cd, hp, dist, stopT, dieT, bob;
            public CharGlow glow;
            public bool fading;
            public bool dead;
        }

        class Shot { public Transform tr; public Vector3 a, b; public float t, dur; public Fighter target; public Color c; public bool magic; }

        readonly Level level;
        readonly Transform root;
        readonly CameraRig rig;
        readonly List<Fighter> heroes = new List<Fighter>();
        readonly List<Fighter> enemies = new List<Fighter>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<EnemyDef> lineup = new List<EnemyDef>();
        int nextEnemy;
        float spawnT = 0.2f, skillT = 3f, time;
        readonly float pathLen;
        Vector3 clash;
        const int MaxEnemies = 16;

        public MenuShowcase(Level level, Transform root, CameraRig rig)
        {
            this.level = level; this.root = root; this.rig = rig;
            if (level == null || level.paths.Count == 0) return;
            pathLen = level.PathLength(0);

            // musuh biasa dulu lalu boss, diselang-seling agar boss muncul berkala
            var normal = new List<EnemyDef>(); var bosses = new List<EnemyDef>();
            foreach (var e in DB.EnemyList) (e.boss ? bosses : normal).Add(e);
            int bi = 0;
            for (int i = 0; i < normal.Count; i++)
            {
                lineup.Add(normal[i]);
                if (i % 5 == 4 && bosses.Count > 0) lineup.Add(bosses[bi++ % bosses.Count]);
            }
            while (bi < bosses.Count) lineup.Add(bosses[bi++]);

            // hero berjaga di kedua sisi bagian tengah jalan, dua baris (jarak dekat di depan, jarak jauh di belakang)
            var list = new List<HeroDef>(DB.Heroes);
            int n = list.Count;
            float d0 = pathLen * 0.38f, d1 = pathLen * 0.86f;
            for (int i = 0; i < n; i++)
            {
                var h = list[i];
                float d = Mathf.Lerp(d0, d1, (i + 0.5f) / n);
                var p = level.PathPoint(0, d, out var dir);
                var side = Vector3.Cross(Vector3.up, dir).normalized * (i % 2 == 0 ? 1f : -1f);
                float off = h.ranged ? 1.85f : 1.05f;
                var home = p + side * off;
                var go = Models.Hero(h, out _);
                go.transform.SetParent(root, false);
                go.transform.position = home;
                go.transform.rotation = Quaternion.LookRotation(side);   // model menghadap -Z: -side = menghadap jalan
                var f = new Fighter { root = go.transform, anim = HdAssets.Anim(go.transform), hero = h, home = home, cd = Random.Range(0.2f, 1.5f), glow = go.GetComponent<CharGlow>() };
                HdAssets.Loop(f.anim, "idle", Random.Range(0.85f, 1.15f));
                heroes.Add(f);
            }
            clash = level.PathPoint(0, pathLen * 0.62f, out _);
        }

        public void Tick(float dt)
        {
            if (level == null || pathLen <= 0f) return;
            time += dt;
            Camera(dt);

            // datangkan musuh berikutnya
            spawnT -= dt;
            if (spawnT <= 0f && enemies.Count < MaxEnemies && lineup.Count > 0)
            {
                var d = lineup[nextEnemy++ % lineup.Count];
                SpawnEnemy(d);
                spawnT = d.boss ? 2.6f : Random.Range(0.7f, 1.2f);
            }

            TickEnemies(dt);
            TickHeroes(dt);
            TickShots(dt);
        }

        // ------------------------------------------------------------ kamera: menyorot medan tempur, sedikit ke kanan (menu di kiri)
        void Camera(float dt)
        {
            if (rig == null) return;
            rig.orbit = false;
            float sway = Mathf.Sin(time * 0.09f) * 14f;
            rig.yaw = -25f + sway;
            rig.pitch = 36f + Mathf.Sin(time * 0.07f) * 3f;
            var rot = Quaternion.Euler(0, rig.yaw, 0);
            var right = rot * Vector3.right;
            var fwd = rot * Vector3.forward;
            var target = clash - right * 2.6f + fwd * 0.6f;
            rig.focus = Vector3.Lerp(rig.focus, target, 1f - Mathf.Exp(-dt * 1.5f));
            rig.dist = Mathf.Lerp(rig.dist, Mathf.Clamp(pathLen * 0.38f, 9f, 15f), 1f - Mathf.Exp(-dt));
        }

        void SpawnEnemy(EnemyDef d)
        {
            var go = Models.Enemy(d, out _);
            go.transform.SetParent(root, false);
            if (d.boss) go.transform.localScale = Vector3.one * 0.85f;
            var f = new Fighter { root = go.transform, anim = HdAssets.Anim(go.transform), enemy = d, dist = 0f, hp = d.boss ? 30 : Random.Range(4, 8), bob = Random.value * 6f, glow = go.GetComponent<CharGlow>() };
            HdAssets.Loop(f.anim, MoveClip(f));
            Place(f);
            enemies.Add(f);
        }

        void Place(Fighter f)
        {
            var p = level.PathPoint(0, f.dist, out var dir);
            float y = f.enemy.flying ? 1.0f + Mathf.Sin(time * 2f + f.bob) * 0.12f : 0f;
            f.root.position = new Vector3(p.x, y, p.z);
            if (dir.sqrMagnitude > 0.001f) f.root.rotation = Quaternion.Slerp(f.root.rotation, Quaternion.LookRotation(-dir), 0.25f);
        }

        void TickEnemies(float dt)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e.root == null) { enemies.RemoveAt(i); continue; }
                if (e.dead)
                {
                    e.dieT -= dt;
                    if (e.dieT < 0.6f && (e.glow == null || !CharFx.On)) e.root.position += Vector3.down * dt * 1.2f;   // tenggelam ke tanah
                    else if (e.dieT < 0.85f && e.glow != null && !e.fading) { e.fading = true; e.glow.Dissolve(true, 0.8f, null); }   // terurai jadi bara
                    if (e.dieT <= 0f) { Object.Destroy(e.root.gameObject); enemies.RemoveAt(i); }
                    continue;
                }
                // berhenti sejenak untuk menyerang hero jarak dekat yang menghadang
                if (e.stopT > 0f) { e.stopT -= dt; if (e.stopT <= 0f) HdAssets.Loop(e.anim, MoveClip(e)); }
                else
                {
                    e.dist += dt * Mathf.Clamp(e.enemy.speed, 0.7f, 2f) * 0.75f;
                    Fighter near = Nearest(heroes, e.root.position, 1.35f, true);
                    if (near != null && Random.value < dt * 0.9f)
                    {
                        e.stopT = 1.1f;
                        HdAssets.Attack(e.anim);
                        Face(e.root, near.root.position);
                        if (e.glow != null) e.glow.Slash();
                        if (near.glow != null) near.glow.Hit(false);
                        Fx.I?.Burst(near.root.position + Vector3.up * 0.7f, new Color(1f, 0.35f, 0.3f), 0.35f);
                    }
                }
                if (e.stopT <= 0f) Place(e);
                if (e.dist >= pathLen - 0.3f) { Object.Destroy(e.root.gameObject); enemies.RemoveAt(i); }   // lolos ke gerbang
            }
        }

        void TickHeroes(float dt)
        {
            // jurus: sesekali satu hero mengeluarkan jurus ke kerumunan
            skillT -= dt;
            if (skillT <= 0f && heroes.Count > 0)
            {
                skillT = Random.Range(3.5f, 6f);
                var h = heroes[Random.Range(0, heroes.Count)];
                var t = Nearest(enemies, h.root.position, 6f, false);
                if (t != null)
                {
                    Face(h.root, t.root.position);
                    HdAssets.OneShot(h.anim, "skill");
                    if (h.glow != null) h.glow.ShowSeal(1.6f);
                    var c = h.hero.magic ? new Color(0.65f, 0.45f, 1f) : new Color(1f, 0.75f, 0.3f);
                    Fx.I?.Shockwave(t.root.position + Vector3.up * 0.1f, c, 1.8f);
                    Fx.I?.Burst(t.root.position + Vector3.up * 0.6f, c, 1.2f);
                    if (h.hero.magic) Fx.I?.Lightning(h.root.position + Vector3.up * 1.4f, t.root.position + Vector3.up * 0.6f, c);
                    foreach (var e in enemies) if (!e.dead && (e.root.position - t.root.position).sqrMagnitude < 4f) Hit(e, e.enemy.boss ? 6f : 99f);
                    h.cd = 1.2f;
                }
            }

            foreach (var h in heroes)
            {
                if (h.glow != null) h.glow.skillReady = skillT < 1.2f && h == heroes[Mathf.Abs(Mathf.FloorToInt(Time.time / 6f)) % heroes.Count];
                h.cd -= dt;
                float range = h.hero.ranged ? 4.2f : 1.9f;
                var t = Nearest(enemies, h.root.position, range, false);
                if (t == null)
                {
                    // kembali menghadap jalan bila tak ada lawan
                    if (h.cd < -2f) HdAssets.Loop(h.anim, "idle");
                    continue;
                }
                Face(h.root, t.root.position);
                if (h.cd > 0f) continue;
                h.cd = Mathf.Clamp(h.hero.interval, 0.6f, 1.6f) * Random.Range(0.9f, 1.3f);
                HdAssets.Attack(h.anim);
                var from = h.root.position + Vector3.up * 1.1f;
                var to = t.root.position + Vector3.up * (t.enemy.flying ? 0.4f : 0.7f);
                if (h.hero.ranged)
                {
                    var c = h.hero.magic ? new Color(0.7f, 0.5f, 1f) : new Color(1f, 0.85f, 0.5f);
                    if (h.hero.magic && Random.value < 0.5f) { Fx.I?.Lightning(from, to, c); Hit(t, 1f); Fx.I?.Burst(to, c, 0.4f); }
                    else Fire(from, to, t, c, h.hero.magic);
                }
                else
                {
                    Fx.I?.Burst(to, new Color(1f, 0.95f, 0.75f), 0.45f);
                    if (h.glow != null) h.glow.Slash();
                    if (t.glow != null) t.glow.Hit();
                    Hit(t, 1f);
                }
            }
        }

        void Fire(Vector3 a, Vector3 b, Fighter target, Color c, bool magic)
        {
            var go = Models.Projectile(magic ? "sihir" : "panah");
            go.transform.SetParent(root, false);
            go.transform.position = a;
            shots.Add(new Shot { tr = go.transform, a = a, b = b, t = 0f, dur = Mathf.Max(0.18f, Vector3.Distance(a, b) / 11f), target = target, c = c, magic = magic });
        }

        void TickShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.t += dt;
                float k = Mathf.Clamp01(s.t / s.dur);
                if (s.target != null && s.target.root != null && !s.target.dead) s.b = s.target.root.position + Vector3.up * 0.7f;
                var p = Vector3.Lerp(s.a, s.b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                if (s.tr != null)
                {
                    ProjFx.Tick(s.magic ? "sihir" : "panah", s.tr, s.tr.position, p, dt);
                    var dir = p - s.tr.position;
                    s.tr.position = p;
                    if (dir.sqrMagnitude > 1e-5f) s.tr.rotation = Quaternion.LookRotation(dir);
                }
                if (k >= 1f)
                {
                    Fx.I?.Burst(s.b, s.c, 0.4f);
                    ProjFx.Impact(s.magic ? "sihir" : "panah", s.b);
                    if (s.target != null && !s.target.dead && s.target.root != null) Hit(s.target, 1f);
                    if (s.tr != null) Object.Destroy(s.tr.gameObject);
                    shots.RemoveAt(i);
                }
            }
        }

        void Hit(Fighter e, float dmg)
        {
            if (e == null || e.dead || e.root == null) return;
            e.hp -= dmg;
            if (e.hp > 0f) return;
            e.dead = true;
            float len = HdAssets.Die(e.anim);
            e.dieT = Mathf.Max(0.9f, len + 0.6f);
            Fx.I?.Debris(e.root.position + Vector3.up * 0.4f, new Color(0.5f, 0.45f, 0.5f), e.enemy.boss ? 16 : 8, 2.5f);
            if (e.enemy.boss) { Fx.I?.Shockwave(e.root.position, new Color(1f, 0.8f, 0.35f), 2.5f); Particles.Explosion(e.root.position, 1.4f); }
        }

        static string MoveClip(Fighter f) => f.enemy.flying && f.anim != null && f.anim["fly"] != null ? "fly" : "walk";

        static void Face(Transform t, Vector3 at)
        {
            var d = at - t.position; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(-d.normalized), 0.35f);
        }

        static Fighter Nearest(List<Fighter> list, Vector3 p, float range, bool includeDead)
        {
            Fighter best = null; float bd = range * range;
            foreach (var f in list)
            {
                if (f.root == null || (!includeDead && f.dead)) continue;
                float d = (f.root.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }
    }
}
