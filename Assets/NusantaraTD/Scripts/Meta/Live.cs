#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Purchasing;
#endif
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    // =====================================================================================
    // DEFINISI KONTEN JANGKA PANJANG
    // =====================================================================================

    /// <summary>Skin hero: rona warna tubuh, warna energi (rim & aura) dan efek tambahan.</summary>
    public class SkinDef
    {
        public string id, name, source;
        public Color tint = Color.white, energy = Color.white;
        public string fx;            // "halo" | "flame" | "smoke" | "petals" | "sparks" | null
        public int price;            // > 0: bisa dibeli di Toko
    }

    /// <summary>Pusaka pribadi hero (satu terpasang per hero), didapat dari Boss Stage tiap bab, naik level dengan kepeng.</summary>
    public class RelicDef
    {
        public string id, name, desc;
        public int chapter;
        public float dmg, hp, armor, speed, cd, regen, range;   // per level (pecahan, kecuali armor/regen)
        public int gold;                                         // emas awal per level
    }

    public class AchDef
    {
        public string id, name, desc, skin;
        public int target, reward;
        public Func<int> progress;
    }

    public class EventDef
    {
        public string id, name, desc, skin;
        public int stage;            // indeks stage kampanye sebagai peta
        public string[] pool;        // musuh khusus event
        public string boss;
        public int waves = 12;
        public string[] windows;     // "yyyy-MM-dd..yyyy-MM-dd" atau "MM-dd..MM-dd" (tiap tahun)
    }

    /// <summary>
    /// Fitur jangka panjang: mode Heroik/Besi, tantangan mingguan, event musiman, hadiah masuk harian,
    /// pencapaian, skin hero, dan pusaka pribadi. Semua data disimpan di SaveData (v3) dan ikut cloud save.
    /// </summary>
    public static class Live
    {
        public const int RelicMaxLevel = 5;

        // ----------------------------------------------------------------- penghitung umum
        public static int Stat(string key)
        {
            var d = Meta.Data;
            if (d == null || d.statIds == null) return 0;
            int i = d.statIds.IndexOf(key);
            return i < 0 || i >= d.statVals.Count ? 0 : d.statVals[i];
        }

        public static void SetStat(string key, int v)
        {
            var d = Meta.Data;
            int i = d.statIds.IndexOf(key);
            if (i < 0) { d.statIds.Add(key); d.statVals.Add(v); }
            else d.statVals[i] = v;
        }

        public static void AddStat(string key, int v) => SetStat(key, Stat(key) + v);


        public static int MasteryDiscoveries(string tower)
        {
            int found = 0;
            foreach (var r in ElementCatalog.All)
                if (r.TowerId == tower && Stat(ElementCatalog.DiscoveryKey(r)) > 0) found++;
            return found;
        }
        public static int MasteryRank(string tower, int branch) =>
            TowerMastery.Rank(MasteryDiscoveries(tower), branch, Stat(TowerMastery.Key(tower, branch)));
        public static bool UnlockMastery(string tower, int branch)
        {
            int found = MasteryDiscoveries(tower), rank = MasteryRank(tower, branch);
            if (!TowerMastery.CanUnlock(found, branch, rank)) return false;
            SetStat(TowerMastery.Key(tower, branch), rank + 1);
            Meta.Save();
            return true;
        }
        static int DayNumber => (int)(DateTime.UtcNow.Date-new DateTime(2020,1,1)).TotalDays+1;

        public static void RecordVisit()
        {
            int day=DayNumber;
            if(Stat("metrics:last-day")>=day)return;
            int first=Stat("metrics:first-day");
            if(first==0){first=day;SetStat("metrics:first-day",day);}
            if(day-first==7) SetStat("metrics:return-d7",1);
            SetStat("metrics:last-day",day);
            Meta.Save();
        }

        const string ShoppingTargetKey="ntd.kepeng-target";
        public static SkinDef ShoppingTarget
        {
            get
            {
                var target=Skin(PlayerPrefs.GetString(ShoppingTargetKey,""));
                return target!=null&&target.price>0&&!OwnsSkin(target.id)?target:null;
            }
        }

        public static void ToggleShoppingTarget(SkinDef skin)
        {
            if(skin==null||skin.price<=0||OwnsSkin(skin.id))return;
            if(ShoppingTarget==skin)PlayerPrefs.DeleteKey(ShoppingTargetKey);
            else PlayerPrefs.SetString(ShoppingTargetKey,skin.id);
            PlayerPrefs.Save();
        }

        public static bool BuyCosmetic(SkinDef skin)
        {
            if(skin==null||skin.price<=0||OwnsSkin(skin.id)||Meta.Data.kepeng<skin.price)return false;
            bool wasTarget=ShoppingTarget==skin;
            if(!GrantSkin(skin.id))return false;
            if(wasTarget){PlayerPrefs.DeleteKey(ShoppingTargetKey);PlayerPrefs.Save();}
            Meta.Data.kepeng-=skin.price;
            AddStat("economy:cosmetics",skin.price);
            AddStat("metrics:cosmetics-bought",1);
            if(Stat("metrics:first-cosmetic-day")==0)SetStat("metrics:first-cosmetic-day",DayNumber);
            Meta.Save();
            return true;
        }

        static string Get(List<string> map, string key)
        {
            if (map == null) return null;
            foreach (var s in map) if (s.StartsWith(key + "=")) return s.Substring(key.Length + 1);
            return null;
        }

        static void Put(List<string> map, string key, string val)
        {
            map.RemoveAll(s => s.StartsWith(key + "="));
            if (!string.IsNullOrEmpty(val)) map.Add(key + "=" + val);
        }

        // ================================================================= SKIN
        public static readonly List<SkinDef> Skins = new List<SkinDef>
        {
            new SkinDef { id = FeaturedSkin, name = "Panji Ekspedisi", source = "Ekspedisi Pilihan: menang tanpa kehilangan nyawa", tint = new Color(.92f,.85f,1f), energy = new Color(.68f,.44f,1f), fx = "sparks" },
            new SkinDef { id = "penjaga_nusantara", name = "Penjaga Nusantara", source = "Paket Pendukung", tint = new Color(.85f,1f,.94f), energy = new Color(.32f,1f,.67f), fx = "halo" },
            new SkinDef { id = "bara_krakatau", name = "Bara Krakatau", source = "Paket 4 Skin", tint = new Color(.62f,.5f,.5f), energy = new Color(1f,.36f,.1f), fx = "halo+flame" },
            new SkinDef { id = "salju_jayawijaya", name = "Salju Jayawijaya", source = "Paket 4 Skin", tint = new Color(.92f,1.02f,1.16f), energy = new Color(.62f,.92f,1f), fx = "halo+sparks" },
            new SkinDef { id = "emas_sriwijaya", name = "Emas Sriwijaya", source = "Paket 4 Skin", tint = new Color(1.22f,.98f,.5f), energy = new Color(1f,.76f,.22f), fx = "halo+sparks" },
            new SkinDef { id = "badai_selatan", name = "Badai Selatan", source = "Paket 4 Skin", tint = new Color(.5f,.72f,.78f), energy = new Color(.1f,1f,.8f), fx = "halo+smoke" },
            new SkinDef { id = "emas_keraton", name = "Emas Keraton", source = "Hadiah masuk hari ke-7", tint = new Color(1.1f, 0.94f, 0.62f), energy = new Color(1f, 0.8f, 0.3f), fx = "halo" },
            new SkinDef { id = "ombak_senja", name = "Ombak Senja", source = "Toko", tint = new Color(.72f,.90f,1.05f), energy = new Color(.23f,.78f,1f), fx = "halo", price = 450 },
            new SkinDef { id = "kilau_purnama", name = "Kilau Purnama", source = "Toko", tint = new Color(0.8f, 0.88f, 1.08f), energy = new Color(0.55f, 0.85f, 1f), fx = "sparks", price = 600 },
            new SkinDef { id = "giok_kahyangan", name = "Giok Kahyangan", source = "Toko", tint = new Color(0.72f, 1.02f, 0.86f), energy = new Color(0.4f, 1f, 0.7f), fx = "petals", price = 900 },
            new SkinDef { id = "bayang_suro", name = "Bayang Satu Suro", source = "Event Malam 1 Suro / bertahan 30 gelombang", tint = new Color(0.52f, 0.5f, 0.64f), energy = new Color(0.65f, 0.35f, 1f), fx = "smoke" },
            new SkinDef { id = "pelita_ramadan", name = "Pelita Ramadan", source = "Event Ngabuburit Gaib", tint = new Color(1.06f, 1.02f, 0.9f), energy = new Color(1f, 0.9f, 0.6f), fx = "halo" },
            new SkinDef { id = "ogoh_ogoh", name = "Amarah Ogoh-ogoh", source = "Event Pawai Ogoh-ogoh", tint = new Color(1f, 0.64f, 0.56f), energy = new Color(1f, 0.3f, 0.2f), fx = "flame" },
            new SkinDef { id = "merah_putih", name = "Pejuang Merah Putih", source = "Event Pejuang Merdeka", tint = new Color(1.06f, 0.88f, 0.88f), energy = new Color(1f, 0.25f, 0.25f), fx = "petals" },
            new SkinDef { id = "kembang_api", name = "Kembang Api", source = "Event Malam Tahun Baru", tint = new Color(1f, 0.95f, 1.05f), energy = new Color(1f, 0.4f, 0.9f), fx = "sparks" },
            new SkinDef { id = "pelita_kartini", name = "Pelita Kartini", source = "Event Cahaya Kartini", tint = new Color(1.05f, 0.98f, 0.86f), energy = new Color(1f, 0.86f, 0.5f), fx = "halo" },
            new SkinDef { id = "fajar_kebangkitan", name = "Fajar Kebangkitan", source = "Event Fajar Kebangkitan", tint = new Color(1.08f, 0.92f, 0.84f), energy = new Color(1f, 0.62f, 0.35f), fx = "petals" },
            new SkinDef { id = "layang_layang", name = "Layang Biru", source = "Event Festival Layang-layang", tint = new Color(0.84f, 0.96f, 1.08f), energy = new Color(0.4f, 0.75f, 1f), fx = "petals" },
            new SkinDef { id = "ombak_bahari", name = "Ombak Bahari", source = "Event Pekan Bahari", tint = new Color(0.7f, 0.95f, 1f), energy = new Color(0.2f, 0.9f, 0.9f), fx = "halo" },
            new SkinDef { id = "ikrar_pemuda", name = "Ikrar Pemuda", source = "Event Sumpah Pemuda", tint = new Color(1.02f, 0.92f, 0.98f), energy = new Color(1f, 0.35f, 0.5f), fx = "sparks" },
            new SkinDef { id = "nyala_pahlawan", name = "Nyala Pahlawan", source = "Event Malam Pahlawan", tint = new Color(1.06f, 0.86f, 0.7f), energy = new Color(1f, 0.45f, 0.15f), fx = "flame" },
            new SkinDef { id = "sayap_garuda", name = "Sayap Garuda", source = "Tantangan mingguan: 25 gelombang", tint = new Color(1.04f, 0.96f, 0.82f), energy = new Color(1f, 0.6f, 0.2f), fx = "flame" },
            new SkinDef { id = "pahlawan", name = "Pahlawan Nusantara", source = "Pencapaian: tamatkan semua bab", tint = new Color(1.08f, 0.98f, 0.78f), energy = new Color(1f, 0.85f, 0.4f), fx = "halo" },
        };

        public static SkinDef Skin(string id) => Skins.Find(s => s.id == id);
        public static bool OwnsSkin(string id) => PaidStore.IsPaidSkin(id) ? PaidStore.OwnsSkin(id) : Meta.Data.skins.Contains(id);
        /// <summary>Semua skin yang bisa dipasang sekarang (hadiah, toko kepeng, dan Toko Premium).</summary>
        public static List<string> UsableSkins() { var l = new List<string>(); foreach (var s in Skins) if (OwnsSkin(s.id)) l.Add(s.id); return l; }
        public static SkinDef SkinOf(string heroId) { var s = Skin(Get(Meta.Data?.heroSkin, heroId)); return s != null && OwnsSkin(s.id) ? s : null; }
        public static void SetSkin(string heroId, string skinId) { Put(Meta.Data.heroSkin, heroId, skinId); Meta.Save(); }

        public static bool GrantSkin(string id)
        {
            if (string.IsNullOrEmpty(id) || Skin(id) == null || OwnsSkin(id)) return false;
            Meta.Data.skins.Add(id);
            return true;
        }

        /// <summary>Pasang tampilan skin pada model hero (rona material karakter + warna energi + efek).</summary>
        public static void ApplySkin(Transform root, string heroId, SkinDef previewSkin = null)
        {
            var sk = previewSkin ?? SkinOf(heroId);
            if (sk == null || root == null) return;
            foreach (var rd in root.GetComponentsInChildren<Renderer>(true))
            {
                if (rd is ParticleSystemRenderer) continue;
                var ms = rd.materials;     // salinan khusus hero ini
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i];
                    if (m == null || !m.HasProperty("_BaseColor") || m.renderQueue >= 3000) continue;   // lewati aura/partikel transparan
                    if (m.IsKeywordEnabled("_EMISSION") && !m.HasProperty("_RimColor")) continue;   // bagian bercahaya dibiarkan
                    var c = m.GetColor("_BaseColor");
                    m.SetColor("_BaseColor", new Color(c.r * sk.tint.r, c.g * sk.tint.g, c.b * sk.tint.b, c.a));
                    if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", sk.energy * 1.2f);
                }
            }
            var glow = root.GetComponent<CharGlow>();
            if (glow != null) glow.energy = sk.energy;
            SkinFx(root, sk);
        }

        static void SkinFx(Transform root, SkinDef sk)
        {
            if (string.IsNullOrEmpty(sk.fx) || !CharFx.On) return;
            foreach (var fx in sk.fx.Split('+')) SkinFx(root, sk, fx);   // skin premium: lebih dari satu efek
        }

        static void SkinFx(Transform root, SkinDef sk, string fx)
        {
            if (fx == "halo")
            {
                var m = CharFx.Additive(CharFx.SealTex, new Color(sk.energy.r, sk.energy.g, sk.energy.b, 0.85f));
                if (m == null) return;
                var go = new GameObject("SkinHalo");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(0f, 1.32f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var sp = go.AddComponent<GlowSpin>();
                sp.size = 0.42f; sp.speed = 60f;
                return;
            }
            // efek naik (api, asap, kelopak, percikan) memakai butir GlowSpin di kaki hero
            var am = CharFx.Additive(CharFx.AuraTex, new Color(sk.energy.r, sk.energy.g, sk.energy.b, 0.35f));
            if (am == null) return;
            var g2 = new GameObject("SkinAura");
            g2.transform.SetParent(root, false);
            g2.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            g2.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
            var r2 = g2.AddComponent<MeshRenderer>();
            r2.sharedMaterial = am;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s2 = g2.AddComponent<GlowSpin>();
            s2.size = 1.1f; s2.speed = 30f;
            Color rise = fx == "smoke" ? new Color(0.35f, 0.2f, 0.5f) : fx == "petals" ? new Color(1f, 0.85f, 0.9f)
                       : fx == "sparks" ? Color.Lerp(sk.energy, Color.white, 0.4f) : new Color(1f, 0.55f, 0.2f);
            s2.rise = rise;
        }

        // ================================================================= PUSAKA PRIBADI
        public static readonly List<RelicDef> Relics = new List<RelicDef>
        {
            new RelicDef { id = "rencong", name = "Rencong Pusaka", chapter = 0, dmg = 0.06f, desc = "Serangan hero +6% per level" },
            new RelicDef { id = "songket", name = "Selempang Songket", chapter = 1, hp = 0.08f, desc = "HP hero +8% per level" },
            new RelicDef { id = "tombak_sriwijaya", name = "Tombak Sriwijaya", chapter = 2, range = 0.05f, dmg = 0.02f, desc = "Jangkauan +5% & serangan +2% per level" },
            new RelicDef { id = "kujang", name = "Kujang Pajajaran", chapter = 3, speed = 0.05f, desc = "Kecepatan serang +5% per level" },
            new RelicDef { id = "keris_gandring", name = "Keris Mpu Gandring", chapter = 4, cd = 0.05f, desc = "Jeda jurus -5% per level" },
            new RelicDef { id = "cemeti", name = "Cemeti Samandiman", chapter = 5, armor = 0.04f, desc = "Armor hero +4% per level" },
            new RelicDef { id = "gelang_barong", name = "Gelang Barong", chapter = 6, regen = 4f, hp = 0.02f, desc = "Pemulihan +4 HP/dtk & HP +2% per level" },
            new RelicDef { id = "mandau", name = "Mandau Panglima", chapter = 7, dmg = 0.04f, speed = 0.02f, desc = "Serangan +4% & kecepatan serang +2% per level" },
            new RelicDef { id = "badik", name = "Badik Lagecong", chapter = 8, dmg = 0.05f, hp = 0.03f, desc = "Serangan +5% & HP +3% per level" },
            new RelicDef { id = "mahkota_cenderawasih", name = "Mahkota Cenderawasih", chapter = 9, gold = 20, desc = "Emas awal +20 per level" },
        };

        public static RelicDef Relic(string id) => Relics.Find(r => r.id == id);
        public static int RelicLevel(string id) => Stat("relic:" + id);
        public static RelicDef RelicOf(string heroId) { var r = Relic(Get(Meta.Data?.heroRelic, heroId)); return r != null && RelicLevel(r.id) > 0 ? r : null; }
        public static void SetRelic(string heroId, string relicId) { Put(Meta.Data.heroRelic, heroId, relicId); Meta.Save(); }
        public static int RelicUpgradeCost(string id) => 150 * RelicLevel(id);
        public static int RelicsOwned { get { int n = 0; foreach (var r in Relics) if (RelicLevel(r.id) > 0) n++; return n; } }

        public static bool UpgradeRelic(string id)
        {
            int lv = RelicLevel(id), cost = RelicUpgradeCost(id);
            if (lv <= 0 || lv >= RelicMaxLevel || Meta.Data.kepeng < cost) return false;
            Meta.Data.kepeng -= cost;
            SetStat("relic:" + id, lv + 1);
            Meta.Save();
            return true;
        }

        /// <summary>Terapkan pusaka pribadi pada hero di awal battle.</summary>
        public static void ApplyRelic(Hero h)
        {
            var r = RelicOf(h.def.id);
            if (r == null) return;
            int lv = RelicLevel(r.id);
            h.maxHp *= 1f + r.hp * lv; h.hp = h.maxHp;
            h.dmg *= 1f + r.dmg * lv;
            h.armor = Mathf.Min(0.85f, h.armor + r.armor * lv);
            h.interval /= 1f + r.speed * lv;
            h.regen += r.regen * lv;
            h.reach *= 1f + r.range * lv;
            h.engage *= 1f + r.range * lv;
            h.relicCdMul = 1f - r.cd * lv;
            h.ScaleBaseDmg(1f + r.dmg * lv);
        }

        public static int RelicGold(string heroId) { var r = RelicOf(heroId); return r == null ? 0 : r.gold * RelicLevel(r.id); }

        /// <summary>Kemenangan Boss Stage pertama sebuah bab memberi pusaka pribadi bab itu. Mengembalikan pusaka baru (atau null).</summary>
        public static RelicDef GrantChapterRelic(StageDef st)
        {
            if (st == null || !st.bossStage || st.chapterIndex < 0) return null;
            var r = Relics.Find(x => x.chapter == st.chapterIndex);
            if (r == null || RelicLevel(r.id) > 0) return null;
            SetStat("relic:" + r.id, 1);
            if (RelicOf(Meta.Data.selectedHero) == null) Put(Meta.Data.heroRelic, Meta.Data.selectedHero, r.id);
            return r;
        }

        // ================================================================= MODE HEROIK & BESI
        public static bool ChallengeOpen(int stage) => stage >= 0 && stage < DB.CampaignStageCount && Meta.Data.stars[stage] >= 3;
        public static bool HeroicDone(int stage) => stage < Meta.Data.heroic.Length && Meta.Data.heroic[stage] > 0;
        public static bool IronDone(int stage) => stage < Meta.Data.iron.Length && Meta.Data.iron[stage] > 0;
        public static int ChallengeStars { get { int n = 0; foreach (var v in Meta.Data.heroic) n += v > 0 ? 1 : 0; foreach (var v in Meta.Data.iron) n += v > 0 ? 1 : 0; return n; } }

        static readonly TowerKind[][] IronPairs =
        {
            new[] { TowerKind.Panah, TowerKind.Meriam }, new[] { TowerKind.Panah, TowerKind.Pendekar },
            new[] { TowerKind.Dukun, TowerKind.Pendekar }, new[] { TowerKind.Dukun, TowerKind.Meriam }, new[] { TowerKind.Panah, TowerKind.Dukun },
        };

        /// <summary>Siapkan stage & aturan untuk mode yang dipilih. Stage asli tidak diubah.</summary>
        public static StageDef Prepare(StageDef st, PlayMode mode, out BattleRules rules)
        {
            rules = new BattleRules { mode = mode };
            switch (mode)
            {
                case PlayMode.Heroik:
                {
                    var c = st.Copy();
                    c.waveCount = st.waveCount + 2;
                    c.budgetMul = st.budgetMul * 1.15f;
                    c.normalMul = 1f;            // aturannya sudah berat (3 nyawa)
                    rules.lives = 3;
                    rules.title = "Mode Heroik";
                    rules.desc = "2 gelombang tambahan yang lebih kuat, hanya 3 nyawa.";
                    return c;
                }
                case PlayMode.Besi:
                {
                    var pair = IronPairs[Mathf.Abs(st.seed * 31 + st.index) % IronPairs.Length];
                    rules.allowed = new List<TowerKind>(pair);
                    rules.noSpells = true;
                    rules.lives = 5;
                    rules.title = "Mode Besi";
                    rules.desc = "Hanya " + DB.Towers[pair[0]].name + " & " + DB.Towers[pair[1]].name + ", tanpa mantra, 5 nyawa.";
                    var bc = st.Copy();
                    // Tanpa mantra & hanya dua jenis menara. Panah + Dukun tidak punya penahan maupun ledakan:
                    // melawan boss HP-nya diringankan supaya setiap stage bisa dimenangkan (diuji Tools/balance_sim/modes.py).
                    bool tanpaPenahan = pair[0] == TowerKind.Panah && pair[1] == TowerKind.Dukun;
                    bc.normalMul = st.bossStage && tanpaPenahan ? 0.5f : 0.85f;
                    return bc;
                }
                case PlayMode.Mingguan: return Weekly(out rules);
                case PlayMode.TanpaAkhir: return Endless(st, out rules);
                case PlayMode.CobaHero:
                {
                    var tc = st.Copy();
                    tc.normalMul = 0.9f; tc.waveCount = 5; tc.bossStage = false; tc.bossId = null; tc.startGold = 700;
                    rules.title = Loc.En ? "Hero Trial" : "Coba Hero"; rules.lives = 20;
                    return tc;
                }
                case PlayMode.UjiPerforma: rules.title = "Uji Performa"; return st.Copy();
                case PlayMode.LatihanFusi:
                    var lesson=DB.Stages[0].Copy(); lesson.normalMul=1f;
                    lesson.waveCount=1; lesson.endless=false; lesson.bossStage=false; lesson.bossId=null;
                    var arrow=DB.Towers[TowerKind.Panah];
                    int build=arrow.baseLevels[0].cost;
                    lesson.startGold=build+arrow.baseLevels[1].cost+arrow.baseLevels[2].cost+
                        arrow.branchA[0].cost+arrow.branchA[1].cost+
                        ElementProfile.Cost(build,false)+ElementProfile.Cost(build,true);
                    rules.title="Latihan Fusi"; rules.lives=15;
                    return lesson;
                case PlayMode.Ekspedisi: return Expedition(out rules, ExpeditionReplayCode, ExpeditionFeatured);
                case PlayMode.Event: return EventStage(ActiveEvent, out rules) ?? st;
            }
            return st;
        }

        /// <summary>Catat kemenangan mode Heroik/Besi. Mengembalikan kepeng yang didapat.</summary>
        public static int RecordChallengeWin(int stage, PlayMode mode)
        {
            var arr = mode == PlayMode.Heroik ? Meta.Data.heroic : Meta.Data.iron;
            bool first = stage < arr.Length && arr[stage] == 0;
            if (stage < arr.Length) arr[stage] = 1;
            AddStat(mode == PlayMode.Heroik ? "heroicwin" : "ironwin", 1);
            int k = first ? 150 : 40;
            Meta.Data.kepeng += k;
            Meta.Track("win", 1);
            Meta.Save();
            CloudSync.PushNow();
            return k;
        }

        // ================================================================= ENDLESS NUSANTARA
        // Satu peta tanpa akhir per wilayah: gelombang memakai kurva Malam Satu Suro, boss tiap 10 gelombang,
        // dan tiap 5 gelombang pemain memilih satu dari tiga berkah (Battle.Blessings).
        public const int EndlessEvery = 5;
        /// <summary>Pengali HP per wilayah: jalur pendek (Bab 3 & 10) diringankan agar boss gelombang 10 bisa dikalahkan.</summary>
        static readonly float[] EndlessHp = { 1f, 0.85f, 0.7f, 1f, 1f, 0.85f, 0.85f, 1f, 1f, 0.7f };
        public static readonly int[] EndlessGoals = { 10, 20, 30, 40 };
        public static readonly int[] EndlessPrizes = { 100, 200, 300, 500 };

        public static bool EndlessOpen(int chapter) => chapter == 0 || PaidStore.EndlessOwned;
        public static int EndlessBest(int chapter) => Stat("endless:" + chapter);

        public static StageDef Endless(StageDef st, out BattleRules rules)
        {
            rules = new BattleRules { mode = PlayMode.TanpaAkhir };
            var ch = DB.Chapters[Mathf.Clamp(st.chapterIndex, 0, DB.Chapters.Count - 1)];
            var c = DB.Stages[ch.firstStage + 9].Copy();
            c.endless = true; c.bossStage = false; c.bossId = null; c.waveCount = 9999;
            c.normalMul = EndlessHp[Mathf.Min(ch.index, EndlessHp.Length - 1)]; c.budgetMul = 1f; c.startGold = 500;
            // makhluk khas wilayah lebih dulu, lalu seluruh Nusantara
            var pool = new List<string>(ch.pool);
            foreach (var id in DB.Stages[DB.Stages.Count - 1].pool) if (!pool.Contains(id)) pool.Add(id);
            c.pool = pool.ToArray();
            rules.title = "Endless: " + ch.region;
            return c;
        }

        /// <summary>Catat hasil endless wilayah. Hadiah target hanya sekali per wilayah.</summary>
        public static int RecordEndless(int chapter, int waves, out bool newRecord)
        {
            newRecord = waves > EndlessBest(chapter);
            if (newRecord) SetStat("endless:" + chapter, waves);
            int k = 10 + Mathf.Min(waves, 60) * 4, done = Stat("endless-goal:" + chapter);
            for (int i = done; i < EndlessGoals.Length && waves >= EndlessGoals[i]; i++) { k += EndlessPrizes[i]; done = i + 1; }
            SetStat("endless-goal:" + chapter, done);
            AddStat("economy:endless", k);
            Meta.Data.kepeng += k;
            Meta.Save();
            CloudSync.PushNow();
            return k;
        }

        // ================================================================= TANTANGAN MINGGUAN
        /// <summary>Kunci minggu (Senin–Minggu, waktu lokal), mis. "2026-W50".</summary>
        public static string WeekId(DateTime now)
        {
            var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
            int w = cal.GetWeekOfYear(now, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            int y = now.Year;
            if (now.Month == 1 && w > 50) y--;
            if (now.Month == 12 && w == 1) y++;
            return y + "-W" + w.ToString("00");
        }

        public static string CurrentWeek => WeekId(DateTime.Now);

        static readonly string[] WeeklyNames =
        {
            "Badai Kencang", "Laskar Silat", "Tanpa Mantra", "Lumbung Kosong", "Malam Sakral", "Serbu!", "Gema Rimba", "Barisan Pesisir", "Ujian Pusaka",
        };

        static int WeekSeed(string week) { uint h = SaveCodec.Fnv1a(week); return (int)(h & 0x7fffffff); }

        /// <summary>Stage mingguan: peta & aturan sama untuk semua pemain minggu ini; gelombang tanpa akhir, skor = gelombang bertahan.</summary>
        public static StageDef Weekly(out BattleRules rules)
        {
            string wk = CurrentWeek;
            int seed = WeekSeed(wk);
            int maxStage = Mathf.Min(DB.CampaignStageCount, 50);
            var src = DB.Stages[seed % maxStage];
            var c = src.Copy();
            c.endless = true;
            c.normalMul = 1f;
            c.bossId = null;
            rules = new BattleRules { mode = PlayMode.Mingguan, weekId = wk };
            int kind = (seed / 7) % (string.CompareOrdinal(wk,"2027-W01")>=0 ? WeeklyNames.Length : 6);
            rules.title = "Tantangan Mingguan: " + WeeklyNames[kind];
            switch (kind)
            {
                case 0: rules.enemySpeed = 1.4f; rules.desc = "Musuh 40% lebih cepat."; break;
                case 1: rules.allowed = new List<TowerKind> { TowerKind.Pendekar, TowerKind.Panah }; rules.desc = "Hanya Padepokan & Menara Panah."; break;
                case 2: rules.noSpells = true; rules.goldMul = 1.5f; rules.desc = "Tanpa mantra, emas awal x1,5."; break;
                case 3: rules.goldMul = 0.6f; rules.lives = 10; rules.desc = "Emas awal x0,6, hanya 10 nyawa."; break;
                case 4: rules.allowed = new List<TowerKind> { TowerKind.Dukun, TowerKind.Meriam }; rules.desc = "Hanya Pondok Dukun & Meriam."; break;
                case 5: rules.enemySpeed = 1.25f; rules.noSpells = true; rules.desc = "Musuh 25% lebih cepat, tanpa mantra."; break;
                case 6: rules.allowed = new List<TowerKind>{TowerKind.Panah,TowerKind.Gamelan,TowerKind.Bambu}; rules.goldMul=1.25f; rules.desc="Panah, Gamelan dan Bambu. Emas awal x1,25."; break;
                case 7: rules.allowed = new List<TowerKind>{TowerKind.Meriam,TowerKind.Dukun,TowerKind.Pendekar}; rules.lives=12; rules.desc="Meriam, Dukun dan Pendekar. 12 nyawa."; break;
                default: rules.goldMul=.8f; rules.enemySpeed=1.15f; rules.desc="Emas awal x0,8 dan musuh 15% lebih cepat."; break;
            }
            rules.desc = src.name + " — " + rules.desc + " Bertahan selama mungkin!";
            return c;
        }


        public static int ExpeditionBlessing;
        public static bool ExpeditionRisk;
        public static string ExpeditionReplayCode;
        public static bool ExpeditionFeatured;
        public const string FeaturedSkin="panji_ekspedisi";

        public static string FeaturedExpeditionCode(DateTime date)
        {
            int daysSinceMonday=((int)date.DayOfWeek+6)%7;
            string monday=date.Date.AddDays(-daysSinceMonday).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            return ExpeditionCode.Encode(monday,WeekSeed(monday)%3,false);
        }

        public static int RecordFeaturedExpedition(string day,bool won,bool perfect,bool fusedGamelan=false,int conduction=0)
        {
            if(!won)return 0;
            int reward=0;
            if(Stat("featured-clear:"+day)==0)
            {
                SetStat("featured-clear:"+day,1);
                Meta.Data.kepeng+=80;
                AddStat("economy:expedition",80);
                reward=80;
            }
            if(perfect&&Stat("featured-perfect:"+day)==0)
            {
                SetStat("featured-perfect:"+day,1);
                GrantSkin(FeaturedSkin);
            }
            reward+=GrantStrategyReward(day,"gamelan",fusedGamelan,60);
            reward+=GrantStrategyReward(day,"conduction",conduction>=3,90);
            Meta.Save();
            return reward;
        }

        static int GrantStrategyReward(string day,string strategy,bool achieved,int amount)
        {
            string key="featured-strategy:"+strategy+":"+day;
            if(!achieved||Stat(key)>0)return 0;
            SetStat(key,1);
            Meta.Data.kepeng+=amount;
            AddStat("economy:expedition",amount);
            return amount;
        }

        public const int FusionOrnamentCount=2;
        public static string FusionOrnamentName(int id) => id==1?"Cincin Tembaga":"Mahkota Giok";
        public static int FusionOrnamentPrice(int id) => id==1?350:650;

        public static bool OwnsFusionOrnament(int id) =>
            id>=1&&id<=FusionOrnamentCount&&Stat("cosmetic:fusion:"+id)>0;

        public static int EquippedFusionOrnament
        {
            get
            {
                int id=PlayerPrefs.GetInt("ntd.fusion-ornament",0);
                return OwnsFusionOrnament(id)?id:0;
            }
        }

        public static bool BuyFusionOrnament(int id)
        {
            if(id<1||id>FusionOrnamentCount||OwnsFusionOrnament(id))return false;
            int price=FusionOrnamentPrice(id);
            if(Meta.Data.kepeng<price)return false;
            Meta.Data.kepeng-=price;
            SetStat("cosmetic:fusion:"+id,1);
            AddStat("economy:cosmetics",price);
            AddStat("metrics:cosmetics-bought",1);
            if(Stat("metrics:first-cosmetic-day")==0)SetStat("metrics:first-cosmetic-day",DayNumber);
            Meta.Save();
            return true;
        }

        public static void EquipFusionOrnament(int id)
        {
            if(id!=0&&!OwnsFusionOrnament(id))return;
            PlayerPrefs.SetInt("ntd.fusion-ornament",id);
            PlayerPrefs.Save();
        }

        public static StageDef Expedition(out BattleRules rules,string replayCode=null,bool featured=false)
        {
            string day=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            bool replay=ExpeditionCode.TryDecode(replayCode,out string selectedDay,out int selectedBlessing,out bool selectedRisk,out int referenceScore);
            if(replay)day=selectedDay;
            int blessing=replay?selectedBlessing:ExpeditionBlessing;
            int seed=WeekSeed(day);
            int cap=Math.Max(1,Math.Min(DB.CampaignStageCount,40));
            var stage=DB.Stages[seed%cap].Copy(); stage.normalMul=1f;
            stage.endless=false; stage.bossStage=false; stage.bossId=null; stage.waveCount=12;
            rules=new BattleRules {mode=PlayMode.Ekspedisi,weekId=day,title="Ekspedisi Nusantara",lives=15,elementalWeather=1+(seed/13)%4};
            rules.expeditionBlessing=blessing;
            rules.expeditionReplay=replay;
            rules.expeditionReferenceScore=replay?referenceScore:-1;
            rules.expeditionFeatured=featured&&replay;
            switch(blessing)
            {
                case 1:rules.enemySpeed=.9f;rules.desc="Berkah Bayu: musuh 10% lebih lambat.";break;
                case 2:rules.lives=20;rules.desc="Berkah Bumi: 20 nyawa.";break;
                default:rules.goldMul=1.25f;rules.desc="Berkah Surya: emas awal +25%.";break;
            }
            rules.expeditionRisk=replay?selectedRisk:ExpeditionRisk;
            if(rules.expeditionRisk)
            {
                rules.enemySpeed*=1.15f;
                rules.lives=Math.Max(10,rules.lives-3);
                rules.title+=" – Jalur Liar";
            }
            return stage;
        }
        public static int RecordExpedition(string day,bool win,int waves,bool risk)
        {
            int previous=Stat("expedition:"+day);
            SetStat("expedition:"+day,Math.Max(previous,Math.Max(0,waves)));
            int reward=0;
            if(win&&Stat("expedition-win:"+day)==0)
            {
                SetStat("expedition-win:"+day,1);
                AddStat("expedition-wins",1);
                reward+=150;
            }
            if(win&&risk&&Stat("expedition-risk:"+day)==0)
            {
                SetStat("expedition-risk:"+day,1);
                reward+=40;
            }
            if(reward>0){Meta.Data.kepeng+=reward;AddStat("economy:expedition",reward);}
            Meta.Save(); return reward;
        }
        public static int WeeklyBest(string week) => Stat("week:" + week);

        /// <summary>Catat skor mingguan (gelombang bertahan). Mengembalikan kepeng; newRecord bila rekor minggu ini.</summary>
        public static int RecordWeekly(string week, int waves, int infusedTypes, out bool newRecord)
        {
            int previous=WeeklyBest(week);
            newRecord = waves > previous;
            if (newRecord) SetStat("week:" + week, waves);
            AddStat("weekly", 1);
            int k=5*Math.Max(0,Math.Min(35,waves)-Math.Min(35,previous));
            if(waves>=12&&infusedTypes>=2&&Stat("weekly-fusion:"+week)==0)
            {
                SetStat("weekly-fusion:"+week,1);
                k+=120;
            }
            // bonus sekali per minggu saat mencapai 15 gelombang
            for (int tier = 0; tier < ReplayMilestones.Count; tier++)
            {
                string key = ReplayMilestones.Key(week,tier);
                if (!ReplayMilestones.Eligible(waves,tier,Stat(key))) continue;
                SetStat(key,1); k += ReplayMilestones.Reward(tier);
            }
            if (waves >= 25) GrantSkin("sayap_garuda");
            if (waves > Stat("weekbest")) SetStat("weekbest", waves);
            AddStat("economy:weekly",k);
            Meta.Data.kepeng += k;
            Meta.Save();
            PlayServices.ReportScore(PlayServices.BoardWeekly, waves);
            CloudSync.PushNow();
            return k;
        }

        // ================================================================= EVENT MUSIMAN
        public static readonly List<EventDef> Events = new List<EventDef>
        {
            new EventDef { id = "tahunbaru", name = "Malam Tahun Baru", skin = "kembang_api", stage = 13, waves = 12,
                pool = new[] { "pocong", "tuyul", "kuntilanak", "banaspati" }, boss = "raja_genderuwo",
                desc = "Makhluk gaib ikut berpesta kembang api! Pertahankan desa hingga fajar tahun baru.", windows = new[] { "12-20..12-31", "01-01..01-06" } },
            new EventDef { id = "ramadan", name = "Ngabuburit Gaib", skin = "pelita_ramadan", stage = 33, waves = 12,
                pool = new[] { "kuntilanak", "pocong", "wewe_gombel", "tuyul" }, boss = "nyi_blorong",
                desc = "Menjelang magrib, kuntilanak & pocong berkeliaran. Lindungi warga yang ngabuburit!", windows = new[] { "2027-02-08..2027-03-12", "2028-01-28..2028-03-01" } },
            new EventDef { id = "nyepi", name = "Pawai Ogoh-ogoh", skin = "ogoh_ogoh", stage = 63, waves = 12,
                pool = new[] { "leak", "genderuwo", "banaspati", "jenglot" }, boss = "calon_arang",
                desc = "Ogoh-ogoh diarak mengusir roh jahat. Bantu usir Leak sebelum Nyepi!", windows = new[] { "2027-03-01..2027-03-08", "2028-03-19..2028-03-26" } },
            new EventDef { id = "satusuro", name = "Malam 1 Suro", skin = "bayang_suro", stage = 43, waves = 12,
                pool = new[] { "pocong", "genderuwo", "kuntilanak", "wewe_gombel", "jenglot" }, boss = "raja_genderuwo",
                desc = "Malam paling sakral di tanah Jawa. Gerbang gaib terbuka lebar!", windows = new[] { "2027-06-01..2027-06-13", "2028-05-20..2028-06-01" } },
            new EventDef { id = "merdeka", name = "Pejuang Merdeka", skin = "merah_putih", stage = 23, waves = 12,
                pool = new[] { "tuyul", "babi_ngepet", "pocong", "genderuwo" }, boss = "buto_ijo",
                desc = "Semangat 17 Agustus! Bela desa dari serbuan makhluk gaib.", windows = new[] { "08-10..08-24" } },
            new EventDef { id = "kartini", name = "Cahaya Kartini", skin = "pelita_kartini", stage = 6, waves = 12,
                pool = new[] { "wewe_gombel", "kuntilanak", "kemamang", "jenglot" },
                desc = "Habis gelap terbitlah terang! Jaga sekolah desa dari makhluk yang membenci cahaya.", windows = new[] { "04-15..04-28" } },
            new EventDef { id = "kebangkitan", name = "Fajar Kebangkitan", skin = "fajar_kebangkitan", stage = 16, waves = 12,
                pool = new[] { "pocong", "bunian", "aul", "genderuwo" },
                desc = "Bangkit bersama! Usir makhluk rimba sebelum fajar menyingsing.", windows = new[] { "05-14..05-27" } },
            new EventDef { id = "layangan", name = "Festival Layang-layang", skin = "layang_layang", stage = 61, waves = 12,
                pool = new[] { "kuntilanak", "kuyang", "leak", "celuluk" },
                desc = "Langit penuh layang-layang, tetapi tidak semuanya layang-layang. Awasi musuh yang terbang!", windows = new[] { "07-08..07-21" } },
            new EventDef { id = "bahari", name = "Pekan Bahari", skin = "ombak_bahari", stage = 24, waves = 12,
                pool = new[] { "antu_banyu", "babi_ngepet", "jenglot", "pocong" },
                desc = "Laut pasang membawa penunggu air ke daratan. Pertahankan kampung nelayan!", windows = new[] { "09-16..09-29" } },
            new EventDef { id = "sumpah", name = "Sumpah Pemuda", skin = "ikrar_pemuda", stage = 47, waves = 12,
                pool = new[] { "aul", "kemamang", "longga", "tuyul" },
                desc = "Pemuda dari segala penjuru bersatu menghadapi gelombang makhluk gaib.", windows = new[] { "10-21..11-03" } },
            new EventDef { id = "pahlawan10", name = "Malam Pahlawan", skin = "nyala_pahlawan", stage = 50, waves = 12,
                pool = new[] { "genderuwo", "longga", "banaspati", "murid_suanggi" },
                desc = "Sepuluh November. Kenang para pahlawan dengan mempertahankan kota sampai akhir.", windows = new[] { "11-08..11-21" } },
        };

        static bool InWindow(string w, DateTime now)
        {
            var parts = w.Split(new[] { ".." }, StringSplitOptions.None);
            if (parts.Length != 2) return false;
            string today = parts[0].Length == 5 ? now.ToString("MM-dd") : now.ToString("yyyy-MM-dd");
            return string.CompareOrdinal(today, parts[0]) >= 0 && string.CompareOrdinal(today, parts[1]) <= 0;
        }

        public static EventDef ActiveEvent
        {
            get
            {
                var now = DateTime.Now;
                foreach (var e in Events) foreach (var w in e.windows) if (InWindow(w, now)) return e;
                return null;
            }
        }

        public static StageDef EventStage(EventDef e, out BattleRules rules)
        {
            rules = new BattleRules { mode = PlayMode.Event };
            if (e == null) return null;
            var src = DB.Stages[Mathf.Clamp(e.stage, 0, DB.CampaignStageCount - 1)];
            var c = src.Copy();
            c.normalMul = 1f;
            var pool = new List<string>();
            foreach (var id in e.pool) if (DB.Enemy(id) != null) pool.Add(id);
            if (pool.Count > 0) c.pool = pool.ToArray();
            c.bossId = null;                 // tanpa boss: event bisa dimenangkan semua pemain
            c.bossStage = false;
            c.waveCount = e.waves;
            rules.eventId = e.id;
            rules.title = "Event: " + e.name;
            rules.desc = e.desc;
            return c;
        }

        /// <summary>Kemenangan event: skin khusus (pertama kali) + kepeng.</summary>
        public static int RecordEventWin(string eventId, out string newSkin)
        {
            newSkin = null;
            var e = Events.Find(x => x.id == eventId);
            AddStat("eventwin", 1);
            int k = 80;
            if (e != null && GrantSkin(e.skin)) { newSkin = e.skin; k += 120; }
            Meta.Data.kepeng += k;
            Meta.Track("win", 1);
            Meta.Save();
            CloudSync.PushNow();
            return k;
        }

        // ================================================================= MASUK HARIAN
        public static readonly string[] LoginRewards =
        {
            "60 kepeng", "1 Jimat Emas", "100 kepeng", "1 Jimat Nyawa", "150 kepeng", "2 Jimat Emas + 2 Jimat Nyawa", "Skin Emas Keraton / 300 kepeng",
        };

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static bool LoginClaimable => Meta.Data != null && Meta.Data.loginLast != Today;

        /// <summary>Hari kalender (0..6) yang akan diambil hari ini.</summary>
        public static int LoginDayToday
        {
            get
            {
                var d = Meta.Data;
                if (string.IsNullOrEmpty(d.loginLast)) return 0;
                string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                if (d.loginLast == Today) return d.loginStreak;
                return d.loginLast == yesterday ? (d.loginStreak + 1) % 7 : 0;
            }
        }

        /// <summary>Ambil hadiah masuk hari ini. Mengembalikan teks hadiah.</summary>
        public static string ClaimLogin()
        {
            if (!LoginClaimable) return null;
            int day = LoginDayToday;
            var d = Meta.Data;
            string got = LoginRewards[day];
            switch (day)
            {
                case 0: d.kepeng += 60; break;
                case 1: d.jimatEmas += 1; break;
                case 2: d.kepeng += 100; break;
                case 3: d.jimatNyawa += 1; break;
                case 4: d.kepeng += 150; break;
                case 5: d.jimatEmas += 2; d.jimatNyawa += 2; break;
                default:
                    if (GrantSkin("emas_keraton")) got = "Skin Emas Keraton!";
                    else { d.kepeng += 300; got = "300 kepeng"; }
                    break;
            }
            d.loginLast = Today;
            d.loginStreak = day;
            AddStat("login", 1);
            Meta.Save();
            return got;
        }

        // ================================================================= PENCAPAIAN
        static int ChaptersCleared
        {
            get
            {
                int n = 0;
                for (int c = 0; c < DB.Chapters.Count && c < 10; c++)
                {
                    int boss = c * 10 + 9;
                    if (boss < Meta.Data.stars.Length && Meta.Data.stars[boss] > 0) n++;
                }
                return n;
            }
        }

        static bool ChapterCleared(int c) { int boss = c * 10 + 9; return boss < Meta.Data.stars.Length && Meta.Data.stars[boss] > 0; }

        public static readonly List<AchDef> Achievements = new List<AchDef>();

        static void A(string id, string name, string desc, int target, int reward, Func<int> p, string skin = null)
        {
            Achievements.Add(new AchDef { id = id, name = name, desc = desc, target = target, reward = reward, progress = p, skin = skin });
        }

        public static void Init()
        {
            if (Achievements.Count > 0) return;
            A("kill100", "Pemburu Gaib", "Kalahkan 100 makhluk gaib", 100, 50, () => Meta.Data.totalKills);
            A("kill1k", "Penumpas Siluman", "Kalahkan 1.000 makhluk gaib", 1000, 120, () => Meta.Data.totalKills);
            A("kill5k", "Momok Para Hantu", "Kalahkan 5.000 makhluk gaib", 5000, 300, () => Meta.Data.totalKills);
            A("kill20k", "Legenda Nusantara", "Kalahkan 20.000 makhluk gaib", 20000, 800, () => Meta.Data.totalKills);
            A("boss1", "Penakluk Raja", "Kalahkan 1 boss", 1, 60, () => Meta.Data.bossKills);
            A("boss10", "Pemburu Raja Gaib", "Kalahkan 10 boss", 10, 200, () => Meta.Data.bossKills);
            A("boss30", "Pembasmi Angkara", "Kalahkan 30 boss", 30, 500, () => Meta.Data.bossKills);
            A("build100", "Tukang Benteng", "Bangun 100 menara", 100, 60, () => Stat("build"));
            A("build500", "Arsitek Kerajaan", "Bangun 500 menara", 500, 180, () => Stat("build"));
            A("build2k", "Mpu Pembangun", "Bangun 2.000 menara", 2000, 400, () => Stat("build"));
            A("spell50", "Murid Dukun", "Gunakan mantra 50 kali", 50, 80, () => Stat("spell"));
            A("spell300", "Mantra Leluhur", "Gunakan mantra 300 kali", 300, 250, () => Stat("spell"));
            A("skill50", "Jurus Pertama", "Gunakan jurus hero 50 kali", 50, 80, () => Stat("heroskill"));
            A("skill300", "Pendekar Sakti", "Gunakan jurus hero 300 kali", 300, 250, () => Stat("heroskill"));
            A("branch20", "Ahli Strategi", "Pilih cabang menara 20 kali", 20, 80, () => Stat("branch"));
            A("branch100", "Panglima Perang", "Pilih cabang menara 100 kali", 100, 250, () => Stat("branch"));
            A("perfect5", "Tanpa Cela", "Menang tanpa kehilangan nyawa 5 kali", 5, 120, () => Stat("perfect"));
            A("perfect25", "Benteng Tak Tertembus", "Menang tanpa kehilangan nyawa 25 kali", 25, 400, () => Stat("perfect"));
            A("early30", "Pemberani", "Panggil gelombang lebih awal 30 kali", 30, 100, () => Stat("early"));
            A("star30", "Bintang Desa", "Kumpulkan 30 bintang", 30, 100, () => Meta.StarsEarned);
            A("star100", "Bintang Kerajaan", "Kumpulkan 100 bintang", 100, 250, () => Meta.StarsEarned);
            A("star200", "Bintang Nusantara", "Kumpulkan 200 bintang", 200, 450, () => Meta.StarsEarned);
            A("star300", "Bintang Kahyangan", "Kumpulkan 300 bintang", 300, 800, () => Meta.StarsEarned);
            for (int c = 0; c < 10; c++)
            {
                int ci = c;
                string reg = c < DB.Chapters.Count ? DB.Chapters[c].region : "Bab " + (c + 1);
                A("chapter" + c, "Penjaga " + reg, "Kalahkan boss Bab " + (c + 1) + " (" + reg + ")", 1, 150 + c * 20, () => ChapterCleared(ci) ? 1 : 0);
            }
            A("allchapters", "Pahlawan Nusantara", "Tamatkan seluruh 10 bab", 10, 1000, () => ChaptersCleared, "pahlawan");
            A("hero5", "Persekutuan", "Miliki 5 hero", 5, 100, () => Meta.Data.heroes.Count);
            A("hero10", "Dewan Pahlawan", "Miliki 10 hero", 10, 250, () => Meta.Data.heroes.Count);
            A("hero20", "Seluruh Nusantara", "Miliki semua 20 hero", 20, 800, () => Meta.Data.heroes.Count);
            A("heroic5", "Jiwa Heroik", "Menangkan 5 stage mode Heroik", 5, 200, () => Stat("heroicwin"));
            A("heroic25", "Ksatria Heroik", "Menangkan 25 stage mode Heroik", 25, 600, () => Stat("heroicwin"));
            A("iron5", "Tekad Besi", "Menangkan 5 stage mode Besi", 5, 200, () => Stat("ironwin"));
            A("iron25", "Benteng Besi", "Menangkan 25 stage mode Besi", 25, 600, () => Stat("ironwin"));
            A("endless10", "Penjaga Malam", "Bertahan 10 gelombang di Malam Satu Suro", 10, 100, () => Meta.Data.endlessBest);
            A("endless20", "Penakluk Malam", "Bertahan 20 gelombang di Malam Satu Suro", 20, 250, () => Meta.Data.endlessBest);
            A("endless30", "Penguasa Satu Suro", "Bertahan 30 gelombang di Malam Satu Suro", 30, 500, () => Meta.Data.endlessBest, "bayang_suro");
            A("weekly1", "Penantang", "Ikuti tantangan mingguan", 1, 60, () => Stat("weekly"));
            A("weekly10", "Penantang Sejati", "Ikuti tantangan mingguan 10 kali", 10, 250, () => Stat("weekly"));
            A("event1", "Meriah!", "Menangkan 1 stage event", 1, 100, () => Stat("eventwin"));
            A("event5", "Pesta Nusantara", "Menangkan 5 stage event", 5, 300, () => Stat("eventwin"));
            A("login7", "Setia", "Ambil hadiah masuk 7 hari", 7, 100, () => Stat("login"));
            A("login30", "Sahabat Desa", "Ambil hadiah masuk 30 hari", 30, 400, () => Stat("login"));
            A("relic3", "Kolektor Pusaka", "Miliki 3 pusaka pribadi", 3, 150, () => RelicsOwned);
            A("relic10", "Penjaga Pusaka", "Miliki semua 10 pusaka pribadi", 10, 600, () => RelicsOwned);
            A("skin3", "Busana Pusaka", "Miliki 3 skin hero", 3, 200, () => Meta.Data.skins.Count);
        }

        public static int Progress(AchDef a) => Mathf.Min(a.target, Mathf.Max(0, a.progress()));
        public static bool Done(AchDef a) => Progress(a) >= a.target;
        public static bool Claimed(AchDef a) => Meta.Data.achDone.Contains(a.id);
        public static int ClaimableAchievements { get { int n = 0; foreach (var a in Achievements) if (Done(a) && !Claimed(a)) n++; return n; } }

        public static bool ClaimAch(AchDef a)
        {
            if (!Done(a) || Claimed(a)) return false;
            Meta.Data.achDone.Add(a.id);
            Meta.Data.kepeng += a.reward;
            if (a.skin != null) GrantSkin(a.skin);
            Meta.Save();
            PlayServices.Unlock(a.id);
            return true;
        }
    }
}
