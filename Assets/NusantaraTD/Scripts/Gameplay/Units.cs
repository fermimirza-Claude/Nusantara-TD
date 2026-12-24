using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    // =====================================================================================
    // MUSUH
    // =====================================================================================
    public class Enemy
    {
        public EnemyDef def;
        public Transform root, body;
        public Animation hd;   // model HD beranimasi (null = model prosedural)
        public CharGlow glow;  // efek energi (null = model prosedural)
        public int path;
        public float dist, offset;
        public float hp, maxHp, dmgScale;
        public float speedMul = 1f;   // aturan battle (tantangan mingguan)
        public float slow, slowT, stunT, poisonDps, poisonT;
        public float elementBurnDps, elementBurnT, elementStunCd;
        Tower reactionTower; int reactionMask; float reactionWindow, reactionCooldown;
        public float shield, shieldT, healT, spawnT, stompT, atkT;
        public Unit blocker;
        public bool dead, escaped, enraged;
        bool wound;               // klip serang sudah dimulai (ancang-ancang) sebelum damage
        public int bossPhase = 1;
        float signatureHaste;
        public float BossPhaseSpeed => bossPhase == 3 ? 1.06f+signatureHaste : bossPhase == 2 ? 1.03f+signatureHaste : 1f;
        public Vector3 pos, dir;
        public float anim;
        public bool lastHitByHero;
        public bool Flying => def.flying && !landed;
        bool landed;                    // Kuyang yang sudah jatuh ke tanah
        float hideT;                    // > 0: menghilang; < 0: menuju menghilang berikutnya
        Renderer[] hideR;
        /// <summary>Orang Bunian sedang menghilang: tidak bisa dibidik, dihadang, atau dilukai.</summary>
        public bool Hidden => hideT > 0f;
        public float HasteNow => haste;
        float haste = 1f, hasteScan;    // pengaruh Celuluk di dekatnya
        public bool Active => !dead && !escaped;

        public float Remaining => Battle.I.level.PathLength(path) - dist;

        public Enemy(EnemyDef d, int path, float hpMul, float startDist)
        {
            def = d; this.path = path; dist = startDist;
            maxHp = hp = d.hp * hpMul;
            dmgScale = Mathf.Sqrt(hpMul);
            offset = d.boss ? 0f : Random.Range(-0.28f, 0.28f);
            root = Models.Enemy(d, out body).transform;
            root.SetParent(Battle.I.transform, false);
            hd = HdAssets.Anim(root);
            glow = root.GetComponent<CharGlow>();
            anim = Random.value * 10f;
            shieldT = 1f; healT = d.healInterval; spawnT = d.spawnInterval; stompT = d.stompInterval * 0.6f;
            hideT = -d.hideEvery * Random.Range(0.6f, 1f);
            hasteScan = Random.value * 0.3f;
            UpdateTransform(0f);
        }

        void TickTraits(Battle b, float dt)
        {
            if (def.hideEvery > 0f)
            {
                bool was = Hidden;
                if (was) { hideT -= dt; if (hideT <= 0f) hideT = -def.hideEvery; }
                else { hideT += dt; if (hideT >= 0f) hideT = def.hideDur; }
                if (was != Hidden)
                {
                    if (hideR == null) hideR = root.GetComponentsInChildren<Renderer>();
                    foreach (var r in hideR) if (r != null) r.enabled = !Hidden;
                    if (Hidden && blocker != null) blocker.Release();
                    if (Particles.Ready) Particles.Magic(pos + Vector3.up * 0.6f, def.c2, 14);
                    Fx.I.Shockwave(pos, def.c2, 0.6f, 0.35f);
                }
            }
            // cukup beberapa kali per detik: musuh bisa puluhan
            hasteScan -= dt;
            if (hasteScan > 0f) return;
            hasteScan = 0.3f;
            haste = 1f;
            foreach (var o in b.enemies)
                if (o != this && o.Active && o.def.hasteAura > 0f && (o.pos - pos).sqrMagnitude < o.def.hasteRadius * o.def.hasteRadius)
                    haste = Mathf.Max(haste, 1f + o.def.hasteAura);
            if (def.hasteAura > 0f && Random.value < 0.25f) Fx.I.Shockwave(pos, def.c2, def.hasteRadius, 0.5f);
        }

        void Blast(Battle b)
        {
            foreach (var u in b.units)
            {
                if (u.dead || (u.pos - pos).sqrMagnitude > def.blastRadius * def.blastRadius) continue;
                u.TakeDamage(def.blastDmg * dmgScale);
                u.stunT = Mathf.Max(u.stunT, 1f);
            }
            Fx.I.Burst(pos + Vector3.up * 0.4f, def.c2, 1.1f, 0.45f);
            Fx.I.Shockwave(pos, def.c2, def.blastRadius, 0.45f);
            Sfx.Play("ledak", 0.6f, 1.2f);
        }

        public void Tick(float dt)
        {
            if (!Active) return;
            anim += dt;
            TickFlash(dt);
            TickKick(dt);
            var b = Battle.I;
            TickTraits(b, dt);

            if (def.regen > 0 && poisonT <= 0) hp = Mathf.Min(maxHp, hp + def.regen * dmgScale * dt);
            if (poisonT > 0) { poisonT -= dt; Damage(poisonDps * dt, DamageType.Murni, false, false); if (!Active) return; }
            if (elementBurnT > 0) { float step = Mathf.Min(dt, elementBurnT); elementBurnT -= step; Damage(elementBurnDps * step, DamageType.Murni, false, false); if (!Active) return; }
            elementStunCd = Mathf.Max(0f, elementStunCd - dt);
            reactionWindow=Mathf.Max(0f,reactionWindow-dt); reactionCooldown=Mathf.Max(0f,reactionCooldown-dt);
            if (slowT > 0) { slowT -= dt; if (slowT <= 0) slow = 0; }

            if (def.shield > 0)
            {
                shieldT -= dt;
                if (shieldT <= 0) { shield = def.shield * dmgScale; shieldT = def.shieldInterval; Fx.I.Burst(pos + Vector3.up * 0.6f, new Color(0.6f, 0.9f, 1f), 0.6f); }
            }
            if (def.healAmount > 0)
            {
                healT -= dt;
                if (healT <= 0)
                {
                    healT = def.healInterval;
                    bool any = false;
                    foreach (var o in b.enemies)
                    {
                        if (!o.Active || o.hp >= o.maxHp) continue;
                        if (o != this && o.def.healAmount > 0) continue; // penyembuh tidak saling menyembuhkan (tidak menumpuk)
                        if ((o.pos - pos).sqrMagnitude > def.healRadius * def.healRadius) continue;
                        o.hp = Mathf.Min(o.maxHp, o.hp + def.healAmount * dmgScale);
                        Fx.I.Text(o.pos + Vector3.up * 1.1f, "+" + Mathf.RoundToInt(def.healAmount * dmgScale), Access.Heal, 0.8f, true);
                        any = true;
                    }
                    if (any) Fx.I.Shockwave(pos, Access.Heal, def.healRadius);
                }
            }
            if (def.spawnCount > 0)
            {
                spawnT -= dt;
                if (spawnT <= 0)
                {
                    spawnT = def.spawnInterval;
                    for (int i = 0; i < def.spawnCount; i++) b.SpawnEnemy(def.spawnId, path, Mathf.Max(0, dist - 0.4f - i * 0.3f), true);
                    Fx.I.Burst(pos + Vector3.up * 0.5f, new Color(0.6f, 0.2f, 0.9f), 1.0f);
                }
            }
            if (def.stompDmg > 0)
            {
                stompT -= dt;
                if (stompT <= 0)
                {
                    bool hit = false;
                    foreach (var u in b.units)
                    {
                        if (u.dead) continue;
                        if ((u.pos - pos).sqrMagnitude > def.stompRadius * def.stompRadius) continue;
                        u.TakeDamage(def.stompDmg * dmgScale);
                        u.stunT = Mathf.Max(u.stunT, def.stompStun);
                        hit = true;
                    }
                    if (hit)
                    {
                        stompT = def.stompInterval;
                        Fx.I.Shockwave(pos, new Color(0.9f, 0.7f, 0.3f), def.stompRadius, 0.5f);
                        Fx.I.Debris(pos, new Color(0.5f, 0.4f, 0.3f), 10, 3f);
                        Sfx.Play("ledak", 0.8f, 0.6f);
                        Game.Shake(0.25f);
                    }
                    else stompT = 0.5f;
                }
            }
            if (def.boss)
            {
                int next=BossPhaseRules.Phase(hp/maxHp,bossPhase);
                if(next>bossPhase)
                {
                    bossPhase=next;
                    var signature=BossSignature.For(def.id);
                    if(next==2)
                    {
                        shield=Mathf.Max(shield,maxHp*signature.Shield);
                        hp=Mathf.Min(maxHp,hp+maxHp*signature.Heal);
                        signatureHaste=signature.Haste;
                        if(signature.Cleanse){slow=0;slowT=0;stunT=0;}
                    }
                    if(next==3) { slow=0f; slowT=0f; stunT=0f; }
                    var color=next==3?new Color(1f,.26f,.12f):new Color(1f,.72f,.23f);
                    HdAssets.Roar(hd, 1.5f);
                    Sfx.Play("raung_" + def.id, 0.9f);
                    Fx.I.Shockwave(pos,color,1.8f,.65f);
                    Fx.I.Burst(pos+Vector3.up,color,1f,.5f);
                    b.Banner((Loc.En?"BOSS PHASE ":"FASE BOSS ")+next+"/3 — "+(Loc.En?signature.NameEn:signature.NameId),color,2.5f);
                }
            }
            if (def.enrageAt > 0 && !enraged && hp < maxHp * def.enrageAt)
            {
                enraged = true;
                Fx.I.Text(pos + Vector3.up * 2.5f, "MENGAMUK!", new Color(1f, 0.3f, 0.2f), 1.4f);
                Fx.I.Burst(pos + Vector3.up, new Color(1f, 0.2f, 0.1f), 1.6f);
            }

            if (blocker != null && (blocker.dead || blocker.target != this)) blocker = null;

            if (stunT > 0)
            {
                stunT -= dt;
                UpdateTransform(dt, true);
                return;
            }

            if (blocker != null && !Flying)
            {
                atkT -= dt;
                Vector3 to = blocker.pos - pos; to.y = 0;
                if (to.sqrMagnitude > 0.001f) root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(-to), dt * 10f);
                // ancang-ancang: klip dimulai lebih awal supaya pukulan mengenai sasaran tepat saat damage terjadi
                if (!wound && atkT > 0f && atkT <= Mathf.Min(HdAssets.Windup, def.meleeInterval * 0.5f)) { wound = true; if (hd != null) HdAssets.Attack(hd); }
                if (atkT <= 0)
                {
                    atkT = def.meleeInterval;
                    blocker.TakeDamage(def.meleeDmg * dmgScale * (enraged ? 1.5f : 1f));
                    if (hd != null && !wound) HdAssets.Attack(hd);
                    wound = false;
                    if (glow != null) glow.Slash();
                    else body.localPosition = -to.normalized * -0.12f;
                }
                HdAssets.Loop(hd, "idle");
                body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, dt * 8f);
                return;
            }

            float spd = def.speed * speedMul * haste * (1f - slow) * (enraged ? 1.6f : BossPhaseSpeed);
            dist += spd * dt;
            HdAssets.Loop(hd, "walk", (1f - slow) * (enraged ? 1.4f : 1f));
            if (dist >= b.level.PathLength(path))
            {
                escaped = true;
                b.OnEnemyEscaped(this);
                return;
            }
            UpdateTransform(dt);
        }

        void UpdateTransform(float dt, bool stunned = false)
        {
            var lvl = Battle.I.level;
            Vector3 p = lvl.PathPoint(path, dist, out dir);
            Vector3 perp = new Vector3(-dir.z, 0, dir.x);
            pos = p + perp * offset;
            float y = 0f;
            if (Flying) y = 0.75f + Mathf.Sin(anim * 2.5f) * 0.12f;
            else if (hd == null && def.model == "pocong") y = Mathf.Abs(Mathf.Sin(anim * 5f)) * 0.22f;
            else if (hd == null && def.model == "api") y = 0.1f + Mathf.Abs(Mathf.Sin(anim * 4f)) * 0.08f;
            root.position = pos + Vector3.up * y;
            pos = root.position; pos.y = 0;
            if (!stunned && dir.sqrMagnitude > 0.001f)
            {
                var q = Quaternion.LookRotation(-dir);
                root.rotation = dt > 0 ? Quaternion.Slerp(root.rotation, q, dt * 8f) : q;
            }
            if (hd != null) { body.localRotation = Quaternion.Euler(kick * 16f, 0, stunned ? Mathf.Sin(anim * 30f) * 6f : 0f); return; }
            // goyangan berjalan
            float wob = stunned ? Mathf.Sin(anim * 30f) * 6f : Mathf.Sin(anim * 8f) * 5f;
            if (def.model == "kunti" || def.model == "leak") wob = Mathf.Sin(anim * 2f) * 8f;
            body.localRotation = Quaternion.Euler(kick * 16f, 0, wob);
        }

        /// <summary>Memberi damage. Mengembalikan damage yang benar-benar masuk.</summary>
        public float Damage(float amount, DamageType type, bool canDodge = true, bool showText = true, bool fromHero = false)
        {
            if (!Active || Hidden || amount <= 0) return 0;
            if (canDodge && def.dodge > 0 && Random.value < def.dodge)
            {
                if (showText) Fx.I.Text(pos + Vector3.up * 1f, "Hindar!", new Color(0.8f, 0.8f, 0.8f), 0.8f, true);
                return 0;
            }
            if (type == DamageType.Fisik) amount *= 1f - def.armor;
            else if (type == DamageType.Magis) amount *= 1f - def.mres;
            if (shield > 0)
            {
                float a = Mathf.Min(shield, amount);
                shield -= a; amount -= a;
                if (amount <= 0) return 0;
            }
            hp -= amount;
            if (fromHero) lastHitByHero = true;
            if (showText && amount >= 1f) { HitFlash(); Kick(amount); }
            if (showText && Fx.DamageNumbers && amount >= 1f)
                Fx.I.Text(pos + Vector3.up * (1f + def.size * 0.3f) + Random.insideUnitSphere * 0.2f, Mathf.RoundToInt(amount).ToString(),
                    type == DamageType.Magis ? new Color(0.78f, 0.55f, 1f) : type == DamageType.Murni ? new Color(1f, 0.82f, 0.28f) : new Color(1f, 0.97f, 0.9f),
                    amount >= 100f ? 1.05f : 0.85f, true);
            if (def.landsAt > 0f && !landed && hp > 0f && hp < maxHp * def.landsAt)
            {
                landed = true;
                Fx.I.Debris(pos + Vector3.up * 0.3f, def.c1, 8, 2.5f);
                Fx.I.Shockwave(pos, def.c2, 0.7f, 0.35f);
            }
            if (hp <= 0)
            {
                dead = true;
                if (def.blastDmg > 0f) Blast(Battle.I);
                Battle.I.OnEnemyKilled(this);
            }
            return amount;
        }

        // kilatan putih singkat saat terkena (MaterialPropertyBlock: material bersama tidak berubah)
        Renderer[] flashR;
        float flashT;
        static MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        // reaksi pukulan: badan tersentak ke belakang & sedikit gepeng, lalu kembali seperti pegas (visual saja)
        float kick, kickV;
        Vector3 bodyScale;
        bool kickReady;

        void Kick(float amount)
        {
            if (body == null) return;
            if (!kickReady) { bodyScale = body.localScale; kickReady = true; }
            float k = Mathf.Clamp(amount / Mathf.Max(1f, maxHp) * 5f, 0.25f, 1f) * (def.boss ? 0.35f : 1f);
            kickV = Mathf.Max(kickV, k * 9f);
        }

        void TickKick(float dt)
        {
            if (!kickReady || (kick == 0f && kickV == 0f)) return;
            // langkah dibatasi agar pegas tetap stabil pada kecepatan 3x / FPS rendah
            float step = Mathf.Min(dt, 0.033f);
            kickV += (-kick * 260f - kickV * 20f) * step;
            kick = Mathf.Clamp(kick + kickV * step, -0.6f, 1f);
            if (Mathf.Abs(kick) < 0.004f && Mathf.Abs(kickV) < 0.05f) kick = kickV = 0f;
            body.localScale = new Vector3(bodyScale.x * (1f + kick * 0.12f), bodyScale.y * (1f - kick * 0.14f), bodyScale.z * (1f + kick * 0.12f));
        }

        void HitFlash()
        {
            if (glow != null) { glow.Hit(); return; }
            if (root == null || flashT > 0.05f) return;
            if (flashR == null) flashR = root.GetComponentsInChildren<Renderer>();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.Clear();
            var c = new Color(2.2f, 2.1f, 1.9f, 1f);
            mpb.SetColor(BaseColorId, c); mpb.SetColor(ColorId, c);
            foreach (var r in flashR) if (r != null) r.SetPropertyBlock(mpb);
            flashT = 0.08f;
        }

        void TickFlash(float dt)
        {
            if (flashT <= 0f) return;
            flashT -= dt;
            if (flashT <= 0f && flashR != null) foreach (var r in flashR) if (r != null) r.SetPropertyBlock(null);
        }

        public void Stun(float t) { if (def.steadfast || Hidden) return; if (Active && !def.boss) stunT = Mathf.Max(stunT, t); else if (Active) stunT = Mathf.Max(stunT, t * 0.3f); }
        public void Slow(float s, float t) { if (def.steadfast || Hidden) return; if (s >= slow) { slow = s * (def.boss ? 0.5f : 1f); } slowT = Mathf.Max(slowT, t); }

        public int React(Tower tower, float damage)
        {
            if(!Active||tower==null||damage<=0)return 0;
            int mask=ElementReaction.Mask(tower.firstElement,tower.secondElement);
            int kind=reactionWindow>0&&reactionCooldown<=0&&reactionTower!=tower?ElementReaction.Kind(reactionMask,mask):0;
            reactionTower=tower; reactionMask=mask; reactionWindow=ElementReaction.Window;
            if(kind==0)return 0;
            reactionCooldown=ElementReaction.Cooldown;
            Damage(damage*ElementReaction.Bonus,DamageType.Magis,false,false);
            if(Active&&(kind==1||kind==4))ElementSlow(.12f,.5f);
            if(Active&&kind==2)ElementStun(.08f);
            return kind;
        }
        public void ElementBurn(float dps, float t)
        {
            if (elementBurnT <= 0 || dps >= elementBurnDps) { elementBurnDps = dps; elementBurnT = Mathf.Max(elementBurnT, t); }
        }
        public void ElementSlow(float s, float t)
        {
            if (slowT > 0 && slow > s * (def.boss ? .5f : 1f)) return;
            Slow(s, t);
        }
        public void ElementStun(float t)
        {
            if (!Active || elementStunCd > 0) return;
            Stun(t); elementStunCd = ElementProfile.StunCooldown;
        }
        public void Poison(float dps, float t) { poisonDps = Mathf.Max(poisonDps * (poisonT > 0 ? 1f : 0f), dps); poisonT = Mathf.Max(poisonT, t); }
    }

    // =====================================================================================
    // UNIT SEKUTU (pendekar, militia, hero)
    // =====================================================================================
    public class Unit
    {
        public Transform root, body;
        public Vector3 pos, home;
        public float hp, maxHp, dmg, armor, interval = 1f, speed = 2.2f, regen = 4f, reach = 0.55f, engage = 1.3f;
        public bool dead, ranged, isHero, isMilitia;
        public float respawnTime = 10f, respawnT, lifeT = -1f, stunT, atkT, anim, idleT;
        /// <summary>Kebal (jurus Tameng).</summary>
        public float invulnT;
        public Enemy target;
        public Tower owner;

        public Unit() { }

        public Animation hd;      // model HD beranimasi (null = prosedural)
        public CharGlow glow;     // efek energi (null = prosedural)
        float movedT;             // waktu terakhir bergerak (untuk memilih klip jalan/diam)
        bool wound;               // klip serang sudah dimulai (ancang-ancang) sebelum damage

        /// <summary>Mulai klip serang sesaat sebelum jeda habis, jadi tebasan mendarat bersamaan dengan damage.</summary>
        protected void WindUp()
        {
            if (wound || atkT <= 0f || atkT > Mathf.Min(HdAssets.Windup, interval * 0.5f)) return;
            wound = true;
            if (hd != null) HdAssets.Attack(hd);
        }

        protected void SwingAnim()
        {
            if (hd != null && !wound) HdAssets.Attack(hd);
            wound = false;
        }

        /// <summary>Pose kemenangan menghadap kamera (setelah pertempuran selesai; visual saja).</summary>
        public void Celebrate()
        {
            if (dead || root == null) return;
            root.rotation = Quaternion.identity;
            body.localPosition = Vector3.zero;
            if (hd == null) return;
            if (hd["win"] != null) { hd["win"].wrapMode = WrapMode.ClampForever; HdAssets.OneShot(hd, "win"); }
            else HdAssets.OneShot(hd, "skill");
        }

        /// <summary>Pilih klip jalan/diam tiap frame (dipanggil Battle setelah Tick).</summary>
        public void AnimTick()
        {
            if (hd == null || dead) return;
            HdAssets.Loop(hd, Time.time - movedT < 0.12f ? "walk" : "idle");
        }

        public Unit(Transform model, Transform body, Vector3 spawn, Vector3 home)
        {
            root = model; this.body = body;
            root.SetParent(Battle.I.transform, false);
            hd = HdAssets.Anim(root);
            glow = root.GetComponent<CharGlow>();
            pos = spawn; this.home = home;
            root.position = pos;
            anim = Random.value * 5f;
        }

        public void TakeDamage(float d)
        {
            if (dead || invulnT > 0f) return;
            d *= 1f - armor;
            hp -= d;
            if (glow != null && d >= 1f) glow.Hit(false);   // riak perisai energi
            if (hp <= 0) Kill();
        }

        public virtual void Kill()
        {
            dead = true;
            Release();
            if (glow != null && Particles.Ready) Particles.Magic(pos + Vector3.up * 0.5f, glow.energy, 12);
            root.gameObject.SetActive(false);
            respawnT = respawnTime;
            Fx.I.Debris(pos + Vector3.up * 0.4f, new Color(0.8f, 0.2f, 0.2f), 6, 2f);
        }

        public void Release()
        {
            if (target != null && target.blocker == this) target.blocker = null;
            target = null;
        }

        protected virtual Vector3 RespawnPoint => owner != null ? owner.Pos : home;

        public virtual void Tick(float dt)
        {
            if (dead)
            {
                if (isMilitia) return;
                respawnT -= dt;
                if (respawnT <= 0)
                {
                    dead = false; hp = maxHp;
                    pos = RespawnPoint;
                    root.position = pos;
                    root.gameObject.SetActive(true);
                }
                return;
            }
            anim += dt;
            if (lifeT > 0)
            {
                lifeT -= dt;
                if (lifeT <= 0) { Kill(); Fx.I.Burst(pos + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.5f), 0.5f); return; }
            }
            if (stunT > 0) { stunT -= dt; body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(anim * 25f) * 8f); return; }
            Think(dt);
        }

        protected virtual void Think(float dt)
        {
            var b = Battle.I;
            if (target != null && (!target.Active || (target.pos - home).sqrMagnitude > (engage + 1.2f) * (engage + 1.2f))) Release();
            if (target == null) target = FindMeleeTarget(home, engage);

            if (target != null)
            {
                if (target.blocker == null && !target.Flying) target.blocker = this;
                Vector3 to = target.pos - pos; to.y = 0;
                float r = reach + target.def.size * 0.15f;
                if (to.magnitude > r) MoveTo(target.pos - to.normalized * r * 0.9f, dt);
                else
                {
                    Face(to, dt);
                    atkT -= dt;
                    WindUp();
                    if (atkT <= 0)
                    {
                        atkT = interval;
                        Strike(target);
                    }
                }
            }
            else
            {
                if ((home - pos).sqrMagnitude > 0.01f) MoveTo(home, dt);
                else
                {
                    Face(Vector3.back, dt);
                    hp = Mathf.Min(maxHp, hp + regen * dt);
                }
            }
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, dt * 10f);
        }

        protected virtual void Strike(Enemy e)
        {
            float dealt = e.Damage(dmg * (owner != null ? owner.synergyDamage : 1f), DamageType.Fisik, true, true, isHero);
            if (owner != null) owner.ElementHit(e, dealt);
            SwingAnim();
            if (glow != null) glow.Slash();
            else body.localPosition = new Vector3(0, 0.05f, -0.12f);
            Sfx.Play("tebas", 0.35f);
        }

        protected Enemy FindMeleeTarget(Vector3 center, float radius)
        {
            Enemy best = null; float bestD = float.MaxValue; bool bestFree = false;
            foreach (var e in Battle.I.enemies)
            {
                if (!e.Active || e.Flying || e.Hidden) continue;
                float d = (e.pos - center).sqrMagnitude;
                if (d > radius * radius) continue;
                bool free = e.blocker == null;
                if ((free && !bestFree) || (free == bestFree && d < bestD)) { best = e; bestD = d; bestFree = free; }
            }
            return best;
        }

        protected void MoveTo(Vector3 p, float dt)
        {
            Vector3 to = p - pos; to.y = 0;
            float m = to.magnitude;
            float step = speed * dt;
            if (m <= step) pos = p;
            else pos += to / m * step;
            if (m > 0.01f) { Face(to, dt); movedT = Time.time; }
            root.position = hd != null ? pos : pos + Vector3.up * Mathf.Abs(Mathf.Sin(anim * 12f)) * 0.06f;
        }

        protected void Face(Vector3 dir, float dt)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) return;
            root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(-dir), dt * 12f);
        }
    }

    // =====================================================================================
    // HERO
    // =====================================================================================
    public class Hero : Unit
    {
        public HeroDef def;
        public int level;
        public float skillT;
        // efek jurus yang berlangsung beberapa detik
        float zoneT, spinT, tamengT, effectTick, baseDmg;
        Vector3 zonePos;
        public Vector3? moveCmd;
        public int xpEarned;
        readonly Vector3 spawnPoint;

        public Hero(HeroDef d, int level, Vector3 spawn)
        {
            def = d; this.level = level; isHero = true;
            root = Models.Hero(d, out body).transform;
            root.SetParent(Battle.I.transform, false);
            root.localScale *= 1.3f;   // hero lebih menonjol dari prajurit & musuh
            hd = HdAssets.Anim(root);
            glow = root.GetComponent<CharGlow>();
            pos = home = spawnPoint = spawn;
            root.position = pos;
            float m = Meta.HeroStat(level);
            maxHp = hp = d.hp * m;
            dmg = baseDmg = d.dmg * m;
            armor = d.armor;
            interval = d.interval;
            speed = d.speed;
            ranged = d.ranged;
            reach = d.ranged ? d.range : 0.6f;
            engage = d.ranged ? d.range : 1.7f;
            regen = 12f + level * 2f;
            respawnTime = 14f;
            skillT = 3f;
            Live.ApplyRelic(this);          // pusaka pribadi
            Live.ApplySkin(root, d.id);     // skin terpasang
        }

        protected override Vector3 RespawnPoint => spawnPoint;

        public float relicCdMul = 1f;   // pusaka pribadi (Live.ApplyRelic)
        public float SkillCd => def.skillCd * (1f - 0.03f * (Mathf.Min(level, 10) - 1)) * relicCdMul;
        public void ScaleBaseDmg(float m) { baseDmg *= m; }
        /// <summary>Berkah Endless: HP & damage hero bertambah sampai pertempuran selesai.</summary>
        public void Bless(float m) { baseDmg *= m; dmg *= m; maxHp *= m; if (!dead) hp *= m; }
        public bool SkillReady => !dead && skillT <= 0;

        public override void Kill()
        {
            base.Kill();
            moveCmd = null;
            home = spawnPoint;
            Fx.I.Text(pos + Vector3.up * 1.5f, def.name + " gugur!", new Color(1f, 0.4f, 0.3f), 1f);
        }

        public void Command(Vector3 p)
        {
            if (dead) return;
            Release();
            moveCmd = Battle.I.level.ClampToMap(p);
            Fx.I.Shockwave(moveCmd.Value, def.c2, 0.4f, 0.3f);
        }

        public override void Tick(float dt)
        {
            if (skillT > 0) skillT -= dt;
            if (glow != null) glow.skillReady = SkillReady;
            TickSkillEffects(dt);
            base.Tick(dt);
        }

        float SkillMul => Meta.HeroSkill(level);

        /// <summary>Efek jurus berdurasi: zona Perangkap, putaran Pusaran, Tameng, buff Semangat.</summary>
        void TickSkillEffects(float dt)
        {
            var b = Battle.I;
            if (b.towerBuffT > 0f) b.towerBuffT -= dt;
            if (invulnT > 0f) invulnT -= dt;
            if (zoneT <= 0f && spinT <= 0f && tamengT <= 0f) return;
            effectTick -= dt;
            bool pulse = effectTick <= 0f;
            if (pulse) effectTick = def.skill == HeroSkill.Pusaran ? 0.3f : 0.25f;
            float m = SkillMul;
            if (zoneT > 0f)
            {
                zoneT -= dt;
                if (pulse)
                {
                    float r2 = def.skillRadius * def.skillRadius;
                    foreach (var e in b.enemies)
                        if (e.Active && !e.Flying && (e.pos - zonePos).sqrMagnitude < r2) { e.Slow(0.5f, 0.4f); e.Poison(def.skillPower * m, 1f); }
                    if (Random.value < 0.5f) Fx.I.Shockwave(zonePos, def.c1, def.skillRadius, 0.5f);
                }
            }
            if (spinT > 0f)
            {
                spinT -= dt;
                body.Rotate(0, 900f * dt, 0, Space.Self);
                if (pulse && !dead)
                {
                    float r2 = def.skillRadius * def.skillRadius;
                    foreach (var e in b.enemies.ToArray())
                        if (e.Active && !e.Flying && (e.pos - pos).sqrMagnitude < r2) e.Damage(def.skillPower * m, DamageType.Fisik, false, false, true);
                    Fx.I.Shockwave(pos, def.c2, def.skillRadius, 0.3f);
                }
            }
            if (tamengT > 0f)
            {
                tamengT -= dt;
                if (tamengT <= 0f) dmg = baseDmg;
                else if (pulse)
                {
                    float r2 = def.skillRadius * def.skillRadius;
                    foreach (var e in b.enemies)
                        if (e.Active && !e.Flying && (e.pos - pos).sqrMagnitude < r2) e.Slow(0.6f, 0.4f);
                }
            }
        }

        /// <summary>Titik kerumunan musuh terpadat dalam radius dari hero (untuk jurus area).</summary>
        Vector3 Densest(float range, bool groundOnly, out int count)
        {
            Vector3 center = pos; count = 0;
            foreach (var e in Battle.I.enemies)
            {
                if (!e.Active || (groundOnly && e.Flying) || (e.pos - pos).sqrMagnitude > range * range) continue;
                int n = 0;
                foreach (var o in Battle.I.enemies) if (o.Active && (o.pos - e.pos).sqrMagnitude < 1.4f) n++;
                if (e.def.boss) n += 3;
                if (n > count) { count = n; center = e.pos; }
            }
            return center;
        }

        /// <summary>Hero jarak dekat tanpa lawan darat: hantam musuh terbang terdekat dalam radius antiAir (Gatotkaca bisa terbang).</summary>
        void AirStrike(float dt)
        {
            Enemy best = null; float bd = def.antiAir * def.antiAir;
            foreach (var e in Battle.I.enemies)
            {
                if (!e.Active || !e.Flying) continue;
                float d = (e.pos - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best == null) return;
            Vector3 to = best.pos - pos; to.y = 0;
            Face(to, dt);
            atkT -= dt;
            if (atkT <= 0)
            {
                atkT = interval;
                Strike(best);
                body.localPosition = new Vector3(0, 0.45f, 0.1f);   // lompatan kecil ke udara
            }
        }

        protected override void Think(float dt)
        {
            if (moveCmd.HasValue)
            {
                MoveTo(moveCmd.Value, dt * 1.0f);
                if ((pos - moveCmd.Value).sqrMagnitude < 0.0025f) { home = moveCmd.Value; moveCmd = null; }
                return;
            }
            if (!ranged)
            {
                base.Think(dt);
                if (target == null && def.antiAir > 0f) AirStrike(dt);
                return;
            }

            // hero jarak jauh
            if (target != null && (!target.Active || (target.pos - pos).sqrMagnitude > reach * reach)) target = null;
            if (target == null)
            {
                float best = float.MaxValue;
                foreach (var e in Battle.I.enemies)
                {
                    if (!e.Active) continue;
                    float d = (e.pos - pos).sqrMagnitude;
                    if (d < reach * reach && d < best) { best = d; target = e; }
                }
            }
            if ((home - pos).sqrMagnitude > 0.01f) MoveTo(home, dt);
            else hp = Mathf.Min(maxHp, hp + regen * dt * (target == null ? 1f : 0.3f));
            if (target != null)
            {
                Face(target.pos - pos, dt);
                atkT -= dt;
                WindUp();
                if (atkT <= 0)
                {
                    atkT = interval;
                    var t = target;
                    float dmgNow = dmg;
                    SwingAnim();
                    if (def.magic)
                    {
                        Battle.I.Shoot("sihir", pos + Vector3.up * 0.7f, t, 9f, false, p => { t.Damage(dmgNow, DamageType.Magis, true, true, true); });
                        Sfx.Play("sihir", 0.4f, 1.3f);
                    }
                    else
                    {
                        Battle.I.Shoot("panah", pos + Vector3.up * 0.7f, t, 13f, false, p => { t.Damage(dmgNow, DamageType.Fisik, true, true, true); });
                        Sfx.Play("panah", 0.5f, 1.2f);
                    }
                }
            }
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, dt * 10f);
        }

        public void UseSkill()
        {
            if (!SkillReady) return;
            skillT = SkillCd;
            if (hd != null) HdAssets.OneShot(hd, "skill");
            Sfx.Play("seru_" + def.id, 0.85f);
            if (glow != null) glow.ShowSeal(def.skillDuration + 0.8f);
            var b = Battle.I;
            float m = Meta.HeroSkill(level);
            Meta.Track("heroskill", 1);
            switch (def.skill)
            {
                case HeroSkill.HantamanBumi:
                    {
                        float r = def.skillRadius;
                        foreach (var e in b.enemies.ToArray())
                        {
                            if (!e.Active || e.Flying) continue;
                            if ((e.pos - pos).sqrMagnitude > r * r) continue;
                            e.Damage(def.skillPower * m, DamageType.Fisik, false, true, true);
                            e.Stun(def.skillDuration);
                        }
                        Fx.I.Shockwave(pos, def.c2, r, 0.5f);
                        Fx.I.Burst(pos, new Color(1f, 0.8f, 0.3f), 1.2f);
                        Fx.I.Debris(pos, new Color(0.5f, 0.4f, 0.3f), 14, 4f);
                        Sfx.Play("ledak", 1f, 0.7f);
                        Game.Shake(0.3f);
                        break;
                    }
                case HeroSkill.HujanPanah:
                    {
                        // cari kerumunan musuh terpadat dalam jangkauan
                        Vector3 center = pos; int bestN = 0;
                        foreach (var e in b.enemies)
                        {
                            if (!e.Active || (e.pos - pos).sqrMagnitude > 25f) continue;
                            int n = 0;
                            foreach (var o in b.enemies) if (o.Active && (o.pos - e.pos).sqrMagnitude < 1.4f) n++;
                            if (n > bestN) { bestN = n; center = e.pos; }
                        }
                        float spread = def.skillRadius;
                        bool spear = def.skillCount < 10;   // Hujan Tombak: lebih sedikit, lebih besar
                        for (int i = 0; i < def.skillCount; i++)
                        {
                            Vector3 land = center + new Vector3(Random.Range(-spread, spread), 0, Random.Range(-spread, spread));
                            float dmgA = def.skillPower * m;
                            b.ShootAt("panah", land + new Vector3(0, 6f, -1f), land, 0.5f + i * 0.07f, 0f, p =>
                            {
                                float hr2 = spear ? 0.9f : 0.6f;
                                foreach (var e in b.enemies.ToArray())
                                    if (e.Active && (e.pos - p).sqrMagnitude < hr2) e.Damage(dmgA, DamageType.Fisik, false, true, true);
                                Fx.I.Debris(p, new Color(0.6f, 0.5f, 0.4f), 3, 1.5f, 0.05f);
                            });
                        }
                        Sfx.Play("hero", 0.9f, 1.3f);
                        break;
                    }
                case HeroSkill.GolokKilat:
                    {
                        var hitList = new List<Enemy>();
                        Vector3 cur = pos;
                        for (int k = 0; k < def.skillCount; k++)
                        {
                            Enemy best = null; float bd = def.skillRadius * def.skillRadius;
                            foreach (var e in b.enemies)
                            {
                                if (!e.Active || hitList.Contains(e)) continue;
                                float d = (e.pos - cur).sqrMagnitude;
                                if (d < bd) { bd = d; best = e; }
                            }
                            if (best == null) break;
                            hitList.Add(best);
                            Fx.I.Lightning(cur + Vector3.up * 0.4f, best.pos + Vector3.up * 0.4f, new Color(1f, 0.3f, 0.25f));
                            cur = best.pos;
                        }
                        foreach (var e in hitList) e.Damage(def.skillPower * m, DamageType.Fisik, false, true, true);
                        if (hitList.Count > 0)
                        {
                            // melesat ke sasaran terakhir lalu berjalan kembali ke posnya (titik jaga tidak berpindah)
                            Release();
                            pos = b.level.ClampToMap(cur);
                            root.position = pos;
                        }
                        Sfx.Play("tebas", 1f, 0.8f);
                        break;
                    }
                case HeroSkill.Semangat:
                    {
                        b.towerBuffT = def.skillDuration;
                        b.towerBuffPos = pos;
                        b.towerBuffR = def.skillRadius;
                        b.towerBuffMul = 1f + def.skillPower * m / 100f;
                        Fx.I.Shockwave(pos, def.c2, def.skillRadius, 0.8f);
                        Fx.I.Text(pos + Vector3.up * 1.6f, "Semangat! +" + Mathf.RoundToInt(def.skillPower * m) + "%", def.c2, 1f);
                        break;
                    }
                case HeroSkill.Penyembuhan:
                    {
                        float r2 = def.skillRadius * def.skillRadius;
                        foreach (var u in b.units)
                            if (!u.dead && (u.pos - pos).sqrMagnitude < r2) u.hp = Mathf.Min(u.maxHp, u.hp + def.skillPower * m);
                        if (def.skillCount >= 2)
                            foreach (var e in b.enemies.ToArray())
                                if (e.Active && (e.pos - pos).sqrMagnitude < r2) e.Damage(def.skillPower * m, DamageType.Magis, false, true, true);
                        Fx.I.Shockwave(pos, new Color(0.5f, 1f, 0.6f), def.skillRadius, 0.6f);
                        Fx.I.Burst(pos + Vector3.up * 0.5f, new Color(0.6f, 1f, 0.7f), 1f);
                        break;
                    }
                case HeroSkill.Kutukan:
                    {
                        float r2 = def.skillRadius * def.skillRadius;
                        foreach (var e in b.enemies.ToArray())
                        {
                            if (!e.Active || (e.pos - pos).sqrMagnitude > r2) continue;
                            e.Stun(def.skillDuration);
                            e.Damage(def.skillPower * m, DamageType.Magis, false, true, true);
                        }
                        Fx.I.Shockwave(pos, new Color(0.65f, 0.65f, 0.6f), def.skillRadius, 0.6f);
                        Fx.I.Debris(pos, new Color(0.55f, 0.55f, 0.5f), 12, 3f);
                        break;
                    }
                case HeroSkill.Panggil:
                    {
                        Vector3 c = b.level.ClosestPathPoint(home, out float d);
                        if (d > 1.5f) c = home;
                        for (int i = 0; i < def.skillCount; i++)
                        {
                            float a = i * Mathf.PI * 2f / def.skillCount;
                            Vector3 h = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.45f;
                            var model = HeroModels.Summon(def, out var sb).transform;
                            var u = new Unit(model, sb, pos, h)
                            {
                                isMilitia = true, lifeT = def.skillDuration,
                                maxHp = def.skillPower * m, dmg = def.skillPower * m * 0.06f,
                                armor = 0.2f, interval = 0.9f, engage = 1.6f, speed = 3f
                            };
                            u.hp = u.maxHp;
                            b.units.Add(u);
                            Fx.I.Burst(h + Vector3.up * 0.3f, def.c2, 0.6f);
                        }
                        break;
                    }
                case HeroSkill.Rezeki:
                    {
                        int g = Mathf.RoundToInt(def.skillPower * m);
                        b.gold += g;
                        Fx.I.Text(pos + Vector3.up * 1.6f, "+" + g + " emas", new Color(1f, 0.85f, 0.3f), 1.1f);
                        Sfx.Play("koin", 1f, 1.1f);
                        break;
                    }
                case HeroSkill.Perangkap:
                    {
                        Vector3 c = Densest(5f, true, out int n);
                        if (n == 0) c = b.level.ClosestPathPoint(pos, out _);
                        zonePos = b.level.ClosestPathPoint(c, out _);
                        zoneT = def.skillDuration;
                        effectTick = 0f;
                        Fx.I.Shockwave(zonePos, def.c1, def.skillRadius, 0.8f);
                        break;
                    }
                case HeroSkill.Tameng:
                    {
                        tamengT = def.skillDuration;
                        invulnT = def.skillDuration;
                        dmg = baseDmg * 2f;
                        effectTick = 0f;
                        Fx.I.Shockwave(pos, def.c2, def.skillRadius, 0.6f);
                        Fx.I.Text(pos + Vector3.up * 1.6f, "KEBAL!", def.c2, 1f);
                        break;
                    }
                case HeroSkill.Pusaran:
                    {
                        spinT = def.skillDuration;
                        effectTick = 0f;
                        Sfx.Play("tebas", 1f, 1.2f);
                        break;
                    }
                case HeroSkill.Ombak:
                    {
                        Vector3 c = Densest(5f, false, out _);
                        float r2 = def.skillRadius * def.skillRadius;
                        foreach (var e in b.enemies)
                        {
                            if (!e.Active || (e.pos - c).sqrMagnitude > r2) continue;
                            if (e.blocker != null) e.blocker.Release();
                            e.dist = Mathf.Max(0f, e.dist - def.skillPower * (e.def.boss ? 0.5f : 1f));
                            e.Slow(0.4f, def.skillDuration);
                        }
                        Fx.I.Shockwave(c, new Color(0.4f, 0.75f, 1f), def.skillRadius, 0.7f);
                        Fx.I.Burst(c, new Color(0.6f, 0.85f, 1f), 1.2f);
                        Sfx.Play("ledak", 0.6f, 1.4f);
                        break;
                    }
                case HeroSkill.Tikaman:
                    {
                        var targets = new List<Enemy>();
                        float r2 = def.skillRadius * def.skillRadius;
                        foreach (var e in b.enemies)
                            if (e.Active && (e.pos - pos).sqrMagnitude < r2) targets.Add(e);
                        targets.Sort((x, y) => y.hp.CompareTo(x.hp));
                        for (int i = 0; i < targets.Count && i < def.skillCount; i++)
                        {
                            Fx.I.Lightning(pos + Vector3.up * 0.5f, targets[i].pos + Vector3.up * 0.4f, def.c2);
                            targets[i].Damage(def.skillPower * m, DamageType.Murni, false, true, true);
                        }
                        Sfx.Play("tebas", 1f, 0.7f);
                        break;
                    }
            }
            Sfx.Play("hero", 0.7f);
        }
    }
}


