using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    // =====================================================================================
    // MENARA
    // =====================================================================================
    public class Tower
    {
        public TowerDef def;
        public int level = 1, branch;
        public BuildSpot spot;
        public Transform root, head, muzzle;
        public TargetMode mode = TargetMode.Pertama;
        public int spent;
        public Vector3 rally;
        public readonly List<Unit> soldiers = new List<Unit>();
        float cd, recoil, idle;
        Vector3 headRestPosition, headRestScale;
        int shots;
        TowerGlow glow;
        public int kills;
        public TowerElement firstElement, secondElement, thirdElement;
        public int LegendaryKind => LegendaryFusion.Kind(firstElement,secondElement,thirdElement);
        public float WeatherDamage => ElementWeather.Damage(Battle.I==null?0:Battle.I.rules.elementalWeather,ElementReaction.Mask(firstElement,secondElement)|ElementReaction.Mask(thirdElement,TowerElement.None));
        readonly bool legendaryUnlocked;
        public ElementRecipe Recipe { get; private set; }
        public bool HasElement(TowerElement e) => firstElement == e || secondElement == e || thirdElement == e;
        public ElementProfile Profile { get; private set; } = new ElementProfile(TowerElement.None, TowerElement.None);
        float nextElementFx;
        public int ElementCost => secondElement!=TowerElement.None ? def.baseLevels[0].cost*2 : ElementProfile.Cost(def.baseLevels[0].cost, firstElement != TowerElement.None);
        public bool CanInfuse(TowerElement e) => level >= (firstElement == TowerElement.None ? 3 : 5) && e > TowerElement.None && e <= TowerElement.Dark && !HasElement(e) && (secondElement == TowerElement.None || (legendaryUnlocked && thirdElement==TowerElement.None && LegendaryFusion.Kind(firstElement,secondElement,e)>0));
        readonly float masteryDamage, masterySpeed, masteryRange;
        public float ElementDamage => Profile.Damage * (Recipe == null ? 1f : masteryDamage) * (LegendaryKind>0?LegendaryFusion.BonusDamage:1f) * WeatherDamage;
        public float ElementSpeed => Profile.Speed * (Recipe == null ? 1f : masterySpeed) * (LegendaryKind>0?LegendaryFusion.BonusSpeed:1f);
        public float ElementRange => Profile.Range * (Recipe == null ? 1f : masteryRange);
        public float ElementArmor => Profile.Armor;
        internal bool Infuse(TowerElement e)
        {
            if (!CanInfuse(e)) return false;
            if(secondElement!=TowerElement.None)
            {
                int cost=ElementCost;thirdElement=e;spent+=cost;
                ElementVisual.AttachLegendary(root,thirdElement);
                foreach(var u in soldiers){u.dmg=SoldierDmg*ElementDamage;u.interval=L.soldierInterval/ElementSpeed;}
                if(Fx.I!=null)Fx.I.Shockwave(Pos,ElementColor(e),1.5f);
                return true;
            }
            var a = firstElement == TowerElement.None ? e : firstElement;
            var b = firstElement == TowerElement.None ? TowerElement.None : e;
            if (!ElementCatalog.TryGet(def.id, a, b, out var recipe)) return false;
            firstElement = a; secondElement = b; Recipe = recipe; Profile = new ElementProfile(a,b); spent += ElementProfile.Cost(def.baseLevels[0].cost, b != TowerElement.None); ElementVisual.Attach(root, recipe);
            foreach (var u in soldiers) { u.dmg = SoldierDmg * ElementDamage; u.interval = L.soldierInterval / ElementSpeed; u.armor = Mathf.Min(0.8f, L.soldierArmor + Meta.Mod("pendekar2", 0.1f) + ElementArmor); }
            var c = ElementVisual.FusionColor(recipe);
            if (glow != null) glow.energy = c;
            if (Fx.I != null) { Fx.I.Shockwave(Pos, c, 1.1f); Fx.I.Burst(Pos + Vector3.up * 0.5f, c, 0.55f); }
            return true;
        }
        public static Color ElementColor(TowerElement e)
        {
            switch(e)
            {
                case TowerElement.Fire:return new Color(1,.38f,.12f);
                case TowerElement.Water:return new Color(.2f,.65f,1);
                case TowerElement.Earth:return new Color(.8f,.6f,.3f);
                case TowerElement.Wind:return new Color(.45f,1,.65f);
                case TowerElement.Thunder:return new Color(1,.88f,.18f);
                case TowerElement.Ice:return new Color(.65f,.94f,1);
                case TowerElement.Light:return new Color(1,.89f,.62f);
                case TowerElement.Dark:return new Color(.64f,.25f,.95f);
                default:return Color.white;
            }
        }
        public void ElementHit(Enemy e, float damage)
        {
            if (Recipe == null || e == null || !e.Active || damage <= 0) return;
            if (Profile.Slow > 0) e.ElementSlow(Profile.Slow, ElementProfile.SlowDuration);
            if (Profile.Stun > 0) e.ElementStun(Profile.Stun);
            if (Profile.Burn > 0) e.ElementBurn(damage * Profile.Burn, ElementProfile.BurnDuration);
            // Bonus sesaat satu target, tanpa memanggil ElementHit lagi.
            float extra = Profile.Shock + Profile.Curse + (e.def.boss || e.shield > 0 ? Profile.Purify : 0f);
            if (extra > 0 && e.Active) e.Damage(damage * Mathf.Min(.22f, extra), DamageType.Magis, false, false);
            int reaction=e.React(this,damage);
            if(reaction==2)Battle.I?.RecordElementReaction(reaction);
            if(reaction>0&&!Fx.LowFx&&Fx.I!=null&&Time.time>=nextElementFx){nextElementFx=Time.time+.25f; Fx.I.Shockwave(e.pos,ElementVisual.FusionColor(Recipe),.8f,.3f);}
            // Efek hanya sekali per menara per 0,25 detik: bukan per target splash.
            if (!Fx.LowFx && Time.time >= nextElementFx)
            {
                nextElementFx = Time.time + .25f;
                Particles.Magic(e.pos + Vector3.up * .35f, ElementVisual.FusionColor(Recipe), 3);
            }
        }
        public float synergyDamage = 1f, synergySpeed = 1f;
        public float gBuff = 1f, gSpd = 1f;   // aura Pendopo Gamelan terdekat (Battle.RecomputeGamelan)

        public TowerLevel L => def.Get(level, branch);
        public Vector3 Pos => spot.pos;

        public Tower(TowerDef d, BuildSpot s)
        {
            def = d; spot = s;
            int discoveries=Live.MasteryDiscoveries(d.id);
            legendaryUnlocked=discoveries>=LegendaryFusion.RequiredDiscoveries;
            masteryDamage = TowerMastery.Multiplier(TowerMastery.Rank(discoveries,0,Live.Stat(TowerMastery.Key(d.id,0))));
            masterySpeed = TowerMastery.Multiplier(TowerMastery.Rank(discoveries,1,Live.Stat(TowerMastery.Key(d.id,1))));
            masteryRange = TowerMastery.Multiplier(TowerMastery.Rank(discoveries,2,Live.Stat(TowerMastery.Key(d.id,2))));
            spent = d.baseLevels[0].cost;
            if (d.kind == TowerKind.Pendekar)
            {
                var lvl = Battle.I.level;
                rally = lvl.ClosestPathPoint(s.pos, out _);
            }
            Rebuild();
            cd = 0.3f;
        }

        // ---------------------------------------------------- statistik + bonus Pusaka
        public float Range
        {
            get
            {
                float r = L.range;
                if (def.kind == TowerKind.Panah) r *= 1f + Meta.Mod("panah1", 0.1f);
                if (def.kind == TowerKind.Dukun) r *= 1f + Meta.Mod("dukun2", 0.1f);
                return r * ElementRange;
            }
        }

        public float Dmg
        {
            get
            {
                float d = L.damage;
                if (def.kind == TowerKind.Panah) d *= (1f + Meta.Mod("panah2", 0.15f)) * (1f + 0.06f * Meta.Luhur("panah"));
                if (def.kind == TowerKind.Meriam) d *= (1f + Meta.Mod("meriam2", 0.15f)) * (1f + 0.06f * Meta.Luhur("meriam"));
                if (def.kind == TowerKind.Dukun) d *= (1f + Meta.Mod("dukun1", 0.15f)) * (1f + 0.06f * Meta.Luhur("dukun"));
                if (Battle.I != null && spot != null) d *= Battle.I.TowerBuff(spot.pos);
                return d * gBuff * ElementDamage * synergyDamage;
            }
        }

        public float Interval => (def.kind == TowerKind.Meriam ? L.interval * (1f - Meta.Mod("meriam3", 0.15f)) : L.interval) / (gSpd * ElementSpeed * synergySpeed);
        float SoldierDmg => L.soldierDmg * (1f + 0.08f * Meta.Luhur("pendekar"));
        public float Splash => def.kind == TowerKind.Meriam ? L.splash * (1f + Meta.Mod("meriam1", 0.15f)) : L.splash;
        public float Dps => def.kind == TowerKind.Pendekar ? L.soldiers * SoldierDmg * ElementDamage / Mathf.Max(0.1f, L.soldierInterval / ElementSpeed) : Dmg / Mathf.Max(0.1f, Interval);

        // ---------------------------------------------------- upgrade
        public bool IsMax => level >= 5;
        public bool NeedsBranch => level == 3;
        public int NextCost
        {
            get
            {
                if (level < 3) return def.baseLevels[level].cost;
                if (level == 4) return (branch == 2 ? def.branchB : def.branchA)[1].cost;
                return -1;
            }
        }
        public int SellValue => Mathf.RoundToInt(spent * 0.7f);

        public void Upgrade()
        {
            int c = NextCost;
            if (c < 0) return;
            spent += c;
            level++;
            Rebuild();
            OnStatsChanged();
        }

        public void ChooseBranch(int b)
        {
            if (level != 3) return;
            branch = b;
            spent += (b == 2 ? def.branchB : def.branchA)[0].cost;
            level = 4;
            Rebuild();
            OnStatsChanged();
            Meta.Track("branch", 1);
        }

        /// <summary>Pasang tingkat, cabang, elemen, dan pilihan target dari simpanan pertempuran.</summary>
        public void Restore(BattleSave.TowerState s)
        {
            level = Mathf.Clamp(s.level, 1, 5);
            branch = level >= 4 ? Mathf.Clamp(s.branch, 1, 2) : 0;
            var a = (TowerElement)s.e1; var b = (TowerElement)s.e2;
            if (a != TowerElement.None && ElementCatalog.TryGet(def.id, a, b, out var recipe))
            {
                firstElement = a; secondElement = b; thirdElement = (TowerElement)s.e3;
                Recipe = recipe; Profile = new ElementProfile(a, b);
            }
            mode = (TargetMode)s.mode; kills = s.kills; spent = s.spent;
            if (def.kind == TowerKind.Pendekar) rally = s.rally;
            Rebuild();
        }

        void OnStatsChanged()
        {
            if (def.kind == TowerKind.Pendekar)
            {
                // perbarui prajurit sesuai level baru
                foreach (var s in soldiers) { s.Release(); UnityEngine.Object.Destroy(s.root.gameObject); Battle.I.units.Remove(s); }
                soldiers.Clear();
            }
            Fx.I.Burst(Pos + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.3f), 0.9f);
            Fx.I.Debris(Pos + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.3f), 8, 2.5f, 0.06f);
            Particles.BuildPuff(Pos);
        }

        public void Rebuild()
        {
            Quaternion headRot = head != null ? head.rotation : Quaternion.identity;
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = Models.Tower(def.kind, level, branch, out head, out muzzle).transform;
            root.SetParent(Battle.I.transform, false);
            root.position = Pos;
            if (head != null)
            {
                head.rotation = headRot;
                headRestPosition = head.localPosition;
                headRestScale = head.localScale;
            }
            spot.marker.gameObject.SetActive(false);
            glow = TowerGlow.Attach(root.gameObject, Recipe == null ? TowerGlow.EnergyOf(def.kind, branch) : ElementVisual.FusionColor(Recipe));
            if (Recipe != null) ElementVisual.Attach(root, Recipe);
            if(LegendaryKind>0)ElementVisual.AttachLegendary(root,thirdElement);
            glow.Pulse(1.3f);
            if (Particles.Ready) Particles.Magic(Pos + Vector3.up * 0.4f, glow.energy, Fx.LowFx ? 6 : 16);
            popT = PopDur;   // animasi "tumbuh" saat dibangun / di-upgrade
            root.localScale = new Vector3(1f, 0.05f, 1f);
        }

        const float PopDur = 0.45f;
        float popT;

        void TickPop(float dt)
        {
            if (popT <= 0f || root == null) return;
            popT = Mathf.Max(0f, popT - dt);
            float k = 1f - popT / PopDur;
            // ease-out-back: sedikit melampaui lalu mantap
            float c1 = 1.9f, c3 = c1 + 1f;
            float e = 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
            float sy = Mathf.LerpUnclamped(0.05f, 1f, e);
            float sx = 1f + (1f - Mathf.Clamp01(e)) * 0.25f;
            root.localScale = new Vector3(sx, sy, sx);
        }

        /// <summary>Pindahkan menara ke titik lain (bangun bebas). Menara butuh 1,5 dtk untuk bersiap lagi.</summary>
        public void Relocate(BuildSpot s)
        {
            spot = s;
            if (root != null) root.position = Pos;
            spot.marker.gameObject.SetActive(false);
            cd = Mathf.Max(cd, 1.5f);
            if (def.kind == TowerKind.Pendekar)
            {
                rally = Battle.I.level.ClosestPathPoint(Pos, out _);
                for (int i = 0; i < soldiers.Count; i++) { soldiers[i].home = SoldierHome(i, soldiers.Count); soldiers[i].Release(); }
            }
            Fx.I.Debris(Pos + Vector3.up * 0.3f, new Color(0.6f, 0.5f, 0.35f), 10, 2.5f);
        }

        public void Destroy()
        {
            foreach (var s in soldiers) { s.Release(); UnityEngine.Object.Destroy(s.root.gameObject); Battle.I.units.Remove(s); }
            soldiers.Clear();
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            spot.marker.gameObject.SetActive(true);
            spot.tower = null;
        }

        public void SetRally(Vector3 p)
        {
            var lvl = Battle.I.level;
            Vector3 q = lvl.ClosestPathPoint(p, out float d);
            if (d > 0.9f) p = q; // titik kumpul harus dekat jalur
            Vector3 off = p - Pos; off.y = 0;
            if (off.magnitude > Range) p = Pos + off.normalized * Range;
            rally = p;
            for (int i = 0; i < soldiers.Count; i++) { soldiers[i].home = SoldierHome(i, soldiers.Count); soldiers[i].Release(); }
            Fx.I.Shockwave(p, new Color(1f, 0.9f, 0.4f), 0.6f, 0.3f);
        }

        Vector3 SoldierHome(int i, int n)
        {
            if (n == 1) return rally;
            float a = i * Mathf.PI * 2f / n + 0.5f;
            return rally + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.38f;
        }

        // ---------------------------------------------------- tick
        public void Tick(float dt)
        {
            idle += dt;
            TickPop(dt);
            if (def.kind == TowerKind.Pendekar) { TickBarracks(dt); return; }
            if (def.kind == TowerKind.Gamelan) { TickGamelan(dt); return; }

            cd -= dt;
            recoil = Mathf.MoveTowards(recoil, 0, dt * 3f);
            var target = FindTarget();
            if (target != null && head != null)
            {
                Vector3 to = target.pos - head.position; to.y = 0;
                if (to.sqrMagnitude > 0.001f && def.kind != TowerKind.Dukun && def.kind != TowerKind.Bambu)
                    head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(to), dt * 12f);
            }
            if (def.kind == TowerKind.Dukun && head != null)
                head.localPosition = headRestPosition + Vector3.up * (0.045f * Mathf.Sin(idle * 2f));
            if (target != null && cd <= 0)
            {
                cd = Interval;
                Fire(target);
                recoil = 1f;
                if (glow != null) glow.Pulse(1f, muzzle != null ? muzzle.position : (Vector3?)null);
            }
            if (head != null && def.kind == TowerKind.Meriam) head.localScale = headRestScale * (1f - recoil * 0.08f);
            // tolakan: kepala terdorong ke belakang saat menembak lalu kembali halus
            if (head != null && (def.kind == TowerKind.Meriam || def.kind == TowerKind.Panah))
                head.localPosition = headRestPosition - head.localRotation * Vector3.forward * (recoil * recoil * (def.kind == TowerKind.Meriam ? 0.14f : 0.05f));
        }

        Enemy FindTarget()
        {
            float range = Range, r2 = range * range;
            Enemy best = null; float bestV = 0; Vector3 origin = Pos;
            foreach (var e in Battle.I.enemies)
            {
                if (!e.Active || e.Hidden) continue;
                if (e.Flying && !def.hitsAir) continue;
                if (!e.Flying && !def.hitsGround) continue;
                float d = (e.pos - origin).sqrMagnitude;
                if (d > r2) continue;
                float v;
                switch (mode)
                {
                    case TargetMode.Terakhir: v = e.Remaining; break;
                    case TargetMode.Terkuat: v = e.hp; break;
                    case TargetMode.Terdekat: v = -d; break;
                    default: v = -e.Remaining; break;
                }
                if (best == null || v > bestV) { best = e; bestV = v; }
            }
            return best;
        }

        void Fire(Enemy t)
        {
            var b = Battle.I;
            var lv = L;
            Vector3 from = muzzle != null ? muzzle.position : Pos + Vector3.up;
            shots++;
            switch (def.kind)
            {
                case TowerKind.Panah:
                    {
                        float dmg = Dmg;
                        bool crit = lv.critChance > 0 && UnityEngine.Random.value < lv.critChance * (1f + Meta.Mod("panah3", 0.5f));
                        if (crit) dmg *= lv.critMult;
                        float pdps = lv.poisonDps * (1f + Meta.Mod("panah3", 0.5f)), pdur = lv.poisonDur;
                        float slow = lv.slow, slowDur = lv.slowDur;
                        b.Shoot(branch == 1 ? "racun" : "panah", from, t, 14f, false, p =>
                        {
                            float dealt = t.Damage(dmg, DamageType.Fisik);
                            if (dealt > 0 && t.dead) kills++;
                            if (dealt > 0) ElementHit(t, dealt);
                            if (crit && t.Active) Fx.I.Text(t.pos + Vector3.up * 1.4f, "KRITIS!", new Color(1f, 0.55f, 0.12f), 1.25f);
                            if (pdps > 0 && t.Active) t.Poison(pdps, pdur);
                            if (slow > 0 && t.Active) t.Slow(slow, slowDur);
                        });
                        Sfx.Play("panah", 0.45f);
                        break;
                    }
                case TowerKind.Meriam:
                    {
                        float dmg = Dmg, splash = Splash;
                        float stunC = lv.stunChance, stunD = lv.stunDur, burn = lv.burnDps, burnD = lv.burnDur;
                        Vector3 aim = t.pos + t.dir * t.def.speed * 0.5f;
                        b.ShootAt(branch == 2 ? "peluru_api" : "peluru", from, aim, 0.7f, 1.6f, p =>
                        {
                            foreach (var e in b.enemies)
                            {
                                if (!e.Active || e.Flying) continue;
                                if ((e.pos - p).sqrMagnitude > splash * splash) continue;
                                float falloff = 1f - 0.4f * (e.pos - p).magnitude / Mathf.Max(0.1f, splash);
                                float dealt = e.Damage(dmg * falloff, DamageType.Fisik, false);
                                ElementHit(e, dealt);
                                if (stunC > 0 && UnityEngine.Random.value < stunC) e.Stun(stunD);
                                if (e.dead) kills++;
                            }
                            if (burn > 0) b.AddFire(p, splash * 0.8f, burn, burnD);
                            Fx.I.Burst(p + Vector3.up * 0.2f, branch == 2 ? new Color(1f, 0.5f, 0.1f) : new Color(1f, 0.75f, 0.35f), splash * 0.7f);
                            Fx.I.Debris(p, new Color(0.45f, 0.38f, 0.3f), 6, 2.5f);
                            Sfx.Play("ledak", 0.55f);
                            if (branch == 1) Game.Shake(0.08f);
                        });
                        Fx.I.Burst(from, new Color(1f, 0.9f, 0.6f), 0.25f, 0.15f);
                        Sfx.Play("meriam", 0.5f);
                        break;
                    }
                case TowerKind.Bambu:
                    {
                        // bambu runcing mencuat di bawah target: area, hanya musuh darat
                        float dmg = Dmg, splash = Splash;
                        Vector3 p = t.pos;
                        foreach (var e in b.enemies)
                        {
                            if (!e.Active || e.Flying || (e.pos - p).sqrMagnitude > splash * splash) continue;
                            float dealt = e.Damage(dmg, DamageType.Fisik, false);
                            ElementHit(e, dealt);
                            if (e.Active)
                            {
                                if (lv.slow > 0) e.Slow(lv.slow, lv.slowDur);
                                if (lv.poisonDps > 0) e.Poison(lv.poisonDps, lv.poisonDur);
                                if (lv.stunChance > 0 && UnityEngine.Random.value < lv.stunChance) e.Stun(lv.stunDur);
                            }
                            if (e.dead) kills++;
                        }
                        Fx.I.Debris(p + Vector3.up * 0.1f, new Color(0.62f, 0.72f, 0.32f), 9, 3.2f, 0.07f);
                        Fx.I.Burst(p + Vector3.up * 0.1f, new Color(0.85f, 0.95f, 0.5f), splash * 0.6f, 0.15f);
                        Sfx.Play("tebas", 0.5f);
                        break;
                    }
                case TowerKind.Dukun:
                    {
                        float dmg = Dmg;
                        if (branch == 1)
                        {
                            int chains = lv.chains + (Meta.Has("dukun3") ? 1 : 0);
                            var hit = new List<Enemy>();
                            Enemy cur = t; Vector3 prev = from; float d = dmg;
                            for (int i = 0; i < chains && cur != null; i++)
                            {
                                hit.Add(cur);
                                Fx.I.Lightning(prev, cur.pos + Vector3.up * 0.5f, new Color(0.5f, 0.85f, 1f));
                                prev = cur.pos + Vector3.up * 0.5f;
                                ElementHit(cur, cur.Damage(d, DamageType.Magis));
                                if (cur.dead) kills++;
                                d *= 0.85f;
                                Enemy next = null; float nd = 2.2f * 2.2f;
                                foreach (var e in b.enemies)
                                {
                                    if (!e.Active || hit.Contains(e)) continue;
                                    float dd = (e.pos - prev).sqrMagnitude;
                                    if (dd < nd) { nd = dd; next = e; }
                                }
                                cur = next;
                            }
                            Sfx.Play("petir", 0.5f);
                        }
                        else
                        {
                            float slow = lv.slow, slowD = lv.slowDur + Meta.Mod("dukun3", 0.5f), splash = lv.splash;
                            bool freeze = lv.freezeEvery > 0 && shots % lv.freezeEvery == 0;
                            float freezeD = lv.freezeDur;
                            b.Shoot(branch == 2 ? "es" : "sihir", from, t, 8f, false, p =>
                            {
                                if (splash > 0)
                                {
                                    foreach (var e in b.enemies)
                                    {
                                        if (!e.Active || (e.pos - t.pos).sqrMagnitude > splash * splash) continue;
                                        ElementHit(e, e.Damage(e == t ? dmg : dmg * 0.5f, DamageType.Magis));
                                        if (e.Active) { e.Slow(slow, slowD); if (freeze) e.Stun(freezeD); }
                                    }
                                    Fx.I.Burst(p, new Color(0.7f, 1f, 1f), splash * 0.6f, 0.25f);
                                    if (freeze) Fx.I.Text(p + Vector3.up * 1.2f, "BEKU!", new Color(0.6f, 0.95f, 1f), 0.8f);
                                }
                                else
                                {
                                    ElementHit(t, t.Damage(dmg, DamageType.Magis));
                                    Fx.I.Burst(p, new Color(0.8f, 0.5f, 1f), 0.35f, 0.2f);
                                }
                                if (t.dead) kills++;
                            });
                            Sfx.Play(branch == 2 ? "es" : "sihir", 0.45f);
                        }
                        break;
                    }
            }
        }

        /// <summary>Pendopo Gamelan: tidak menembak; cabang Gong Agung berdentang melukai & memperlambat musuh di area.</summary>
        void TickGamelan(float dt)
        {
            if (head != null) head.localRotation = Quaternion.Euler(0f, idle * 25f, 0f);
            if (branch != 2) return;
            cd -= dt;
            if (cd > 0f) return;
            var lv = L;
            var b = Battle.I;
            float range = Range, r2 = range * range;
            bool any = false;
            foreach (var e in b.enemies)
            {
                if (!e.Active || (e.pos - Pos).sqrMagnitude > r2) continue;
                any = true;
                ElementHit(e, e.Damage(lv.damage * gBuff * ElementDamage * synergyDamage, DamageType.Magis, false));
                if (e.Active)
                {
                    e.Slow(lv.slow, lv.slowDur);
                    if (lv.stunChance > 0 && UnityEngine.Random.value < lv.stunChance) e.Stun(lv.stunDur);
                }
                if (e.dead) kills++;
            }
            if (!any) { cd = 0.3f; return; }
            cd = lv.interval / (ElementSpeed * synergySpeed);
            Fx.I.Shockwave(Pos + Vector3.up * 0.1f, new Color(1f, 0.8f, 0.35f), Range, 0.6f);
            if (glow != null) glow.Pulse(1.2f);
            Sfx.Play("gong", 0.35f);
        }

        void TickBarracks(float dt)
        {
            var lv = L;
            var b = Battle.I;
            if (soldiers.Count < lv.soldiers)
            {
                cd -= dt;
                if (cd <= 0)
                {
                    cd = 0.6f;
                    int i = soldiers.Count;
                    var m = Models.Soldier(false, level, out var body).transform;
                    var u = new Unit(m, body, Pos, SoldierHome(i, lv.soldiers));
                    u.owner = this;
                    u.maxHp = u.hp = lv.soldierHp * (1f + Meta.Mod("pendekar1", 0.2f)) * (1f + 0.08f * Meta.Luhur("pendekar"));
                    u.dmg = SoldierDmg * ElementDamage;
                    u.armor = Mathf.Min(0.8f, lv.soldierArmor + Meta.Mod("pendekar2", 0.1f) + ElementArmor);
                    u.interval = lv.soldierInterval / ElementSpeed;
                    u.regen = lv.soldierRegen;
                    u.respawnTime = 10f * (1f - Meta.Mod("pendekar3", 0.3f));
                    u.engage = Mathf.Min(1.4f, Range * 0.55f);
                    soldiers.Add(u);
                    b.units.Add(u);
                    for (int k = 0; k < soldiers.Count; k++) soldiers[k].home = SoldierHome(k, lv.soldiers);
                }
            }
        }
    }

    // =====================================================================================
    // PROYEKTIL
    // =====================================================================================
    public class Projectile
    {
        public Transform tr;
        public string kind;
        public Vector3 pos, start, end;
        public Enemy target;
        public float speed, t, flight, arc;
        public bool ballistic, done;
        public Action<Vector3> onHit;

        public void Tick(float dt)
        {
            if (done) return;
            Vector3 before = pos;
            TickMove(dt);
            if (!done) ProjFx.Tick(kind, tr, before, pos, dt);
        }

        void TickMove(float dt)
        {
            if (ballistic)
            {
                t += dt;
                float k = Mathf.Clamp01(t / flight);
                Vector3 p = Vector3.Lerp(start, end, k) + Vector3.up * arc * 4f * k * (1 - k);
                Vector3 d = p - pos;
                pos = p;
                if (d.sqrMagnitude > 0.00001f) tr.rotation = Quaternion.LookRotation(d);
                tr.position = pos;
                if (k >= 1f) Hit(end);
            }
            else
            {
                Vector3 goal = target != null && target.Active ? target.pos + Vector3.up * (target.Flying ? 0.85f : 0.45f) * target.def.size : end;
                if (target != null && target.Active) end = goal;
                Vector3 d = goal - pos;
                float step = speed * dt;
                if (d.magnitude <= step)
                {
                    pos = goal; tr.position = pos;
                    if (target != null && !target.Active) { Finish(); return; }
                    Hit(goal);
                    return;
                }
                pos += d.normalized * step;
                tr.position = pos;
                tr.rotation = Quaternion.LookRotation(d);
            }
        }

        void Hit(Vector3 p)
        {
            done = true;
            ProjFx.Impact(kind, p);
            try { onHit?.Invoke(p); }
            finally { Finish(); }
        }

        void Finish()
        {
            done = true;
            if (tr != null) tr.gameObject.SetActive(false);
        }
    }

    // =====================================================================================
    // GENANGAN API (Lontar Api)
    // =====================================================================================
    public class GroundFire
    {
        public Vector3 pos;
        public float radius, dps, life;
        public Transform tr;
        float flick;

        public void Tick(float dt)
        {
            life -= dt;
            flick += dt;
            foreach (var e in Battle.I.enemies)
            {
                if (!e.Active || e.Flying) continue;
                if ((e.pos - pos).sqrMagnitude > radius * radius) continue;
                e.Damage(dps * dt, DamageType.Murni, false, false);
            }
            float s = radius * 2f * (0.9f + Mathf.Sin(flick * 18f) * 0.08f) * Mathf.Clamp01(life * 2f);
            tr.localScale = new Vector3(s, 1, s);
        }
    }
}




