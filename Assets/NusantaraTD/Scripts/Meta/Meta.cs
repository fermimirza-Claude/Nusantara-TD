using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    public class UpgradeDef
    {
        public string id, cat, name, desc;
        public int tier, cost;
    }

    public class QuestDef
    {
        public string id, key, desc;
        public int target, reward;
    }

    /// <summary>
    /// Progres meta: simpan/muat, Pusaka (pohon upgrade), misi harian, toko, XP hero.
    /// Simpanan: file lokal (SaveStore) + Google Play Games Saved Games (CloudSync). Lihat SaveMerge untuk aturan gabung.
    /// </summary>
    public static class Meta
    {
        public static SaveData Data;

        public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef>();
        public static readonly List<QuestDef> QuestPool = new List<QuestDef>();
        public static readonly string[] Categories = { "Panah", "Meriam", "Dukun", "Pendekar", "Mantra", "Kerajaan" };

        static void U(string id, string cat, int tier, int cost, string name, string desc)
        {
            Upgrades.Add(new UpgradeDef { id = id, cat = cat, tier = tier, cost = cost, name = name, desc = desc });
        }

        public static void Init()
        {
            if (Upgrades.Count == 0)
            {
                U("panah1", "Panah", 1, 1, "Busur Lentur", "Jangkauan Menara Panah +10%");
                U("panah2", "Panah", 2, 2, "Mata Panah Besi", "Damage Menara Panah +15%");
                U("panah3", "Panah", 3, 3, "Ilmu Bidik", "Racun & kritikal cabang Panah +50%");
                U("meriam1", "Meriam", 1, 1, "Mesiu Halus", "Radius ledakan Meriam +15%");
                U("meriam2", "Meriam", 2, 2, "Peluru Tembaga", "Damage Meriam +15%");
                U("meriam3", "Meriam", 3, 3, "Awak Terlatih", "Waktu isi ulang Meriam -15%");
                U("dukun1", "Dukun", 1, 1, "Kemenyan Wangi", "Damage Pondok Dukun +15%");
                U("dukun2", "Dukun", 2, 2, "Mantra Jauh", "Jangkauan Pondok Dukun +10%");
                U("dukun3", "Dukun", 3, 3, "Ilmu Kebatinan", "Petir +1 lompatan, efek lambat +0.5 detik");
                U("pendekar1", "Pendekar", 1, 1, "Latihan Silat", "HP pendekar +20%");
                U("pendekar2", "Pendekar", 2, 2, "Rompi Kulit", "Armor pendekar +10%");
                U("pendekar3", "Pendekar", 3, 3, "Semangat Juang", "Waktu bangkit pendekar -30%");
                U("mantra1", "Mantra", 1, 1, "Petir Batara+", "Damage Petir Batara +40%");
                U("mantra2", "Mantra", 2, 2, "Bala Tambahan", "Bala Bantuan memanggil +1 prajurit");
                U("mantra3", "Mantra", 3, 3, "Doa Leluhur", "Cooldown semua mantra -20%");
                U("kerajaan1", "Kerajaan", 1, 1, "Lumbung Emas", "Emas awal +60");
                U("kerajaan2", "Kerajaan", 2, 2, "Tembok Desa", "Nyawa +3");
                U("kerajaan3", "Kerajaan", 3, 3, "Pajak Gaib", "Emas dari musuh +12%");

                // Pusaka Luhur: empat tingkat lanjutan tiap cabang, agar bintang tetap berguna sampai Bab 10
                string[] rom = { "I", "II", "III", "IV" };
                for (int k = 0; k < LuhurCost.Length; k++)
                {
                    U("panah" + (k + 4), "Panah", k + 4, LuhurCost[k], "Panah Luhur " + rom[k], "Damage Menara Panah +6%");
                    U("meriam" + (k + 4), "Meriam", k + 4, LuhurCost[k], "Meriam Luhur " + rom[k], "Damage Meriam +6%");
                    U("dukun" + (k + 4), "Dukun", k + 4, LuhurCost[k], "Dukun Luhur " + rom[k], "Damage Pondok Dukun +6%");
                    U("pendekar" + (k + 4), "Pendekar", k + 4, LuhurCost[k], "Silat Luhur " + rom[k], "HP & damage pendekar +8%");
                    U("mantra" + (k + 4), "Mantra", k + 4, LuhurCost[k], "Mantra Luhur " + rom[k], "Kekuatan Petir & Bala +10%");
                    U("kerajaan" + (k + 4), "Kerajaan", k + 4, LuhurCost[k], "Kerajaan Luhur " + rom[k], "Emas awal +40, nyawa +1");
                }

                QuestPool.Add(new QuestDef { id = "q_kill150", key = "kill", target = 150, reward = 60, desc = "Kalahkan {0} makhluk gaib" });
                QuestPool.Add(new QuestDef { id = "q_kill400", key = "kill", target = 400, reward = 120, desc = "Kalahkan {0} makhluk gaib" });
                QuestPool.Add(new QuestDef { id = "q_build12", key = "build", target = 12, reward = 50, desc = "Bangun {0} menara" });
                QuestPool.Add(new QuestDef { id = "q_win2", key = "win", target = 2, reward = 90, desc = "Menangkan {0} stage" });
                QuestPool.Add(new QuestDef { id = "q_spell8", key = "spell", target = 8, reward = 60, desc = "Gunakan mantra {0} kali" });
                QuestPool.Add(new QuestDef { id = "q_boss1", key = "boss", target = 1, reward = 150, desc = "Kalahkan {0} boss" });
                QuestPool.Add(new QuestDef { id = "q_branch4", key = "branch", target = 4, reward = 80, desc = "Pilih cabang menara {0} kali" });
                QuestPool.Add(new QuestDef { id = "q_perfect", key = "perfect", target = 1, reward = 120, desc = "Menang tanpa kehilangan nyawa ({0}x)" });
                QuestPool.Add(new QuestDef { id = "q_skill10", key = "heroskill", target = 10, reward = 60, desc = "Gunakan jurus hero {0} kali" });
                QuestPool.Add(new QuestDef { id = "q_early5", key = "early", target = 5, reward = 50, desc = "Panggil gelombang lebih awal {0} kali" });
            }
            Load();
            Live.Init();
            RefreshQuests();
        }

        public static void Load()
        {
            Data = SaveStore.Read() ?? new SaveData();
            Normalize(Data);
        }

        /// <summary>Lengkapi/rapikan simpanan (jumlah stage berubah, daftar kosong, hero terpilih tidak dimiliki).</summary>
        public static void Normalize(SaveData d)
        {
            int n = DB.Stages.Count;
            if (d.stageLayout < 2)
            {
                // simpanan susunan lama: 9 stage + tanpa akhir di indeks 9 -> 9 stage pertama Bab 1, bintang tanpa akhir dibuang
                if (d.stars != null && d.stars.Length > 9) d.stars[9] = 0;
                if (d.bestDiff != null && d.bestDiff.Length > 9) d.bestDiff[9] = -1;
                d.unlockedStage = Mathf.Min(d.unlockedStage, 9);
                d.stageLayout = 2;
            }
            if (d.stars == null || d.stars.Length != n || d.bestDiff == null || d.bestDiff.Length != n)
            {
                var s = new int[n]; var b = new int[n];
                for (int i = 0; i < n; i++) { s[i] = 0; b[i] = -1; }
                if (d.stars != null) for (int i = 0; i < Mathf.Min(n, d.stars.Length); i++) s[i] = d.stars[i];
                if (d.bestDiff != null) for (int i = 0; i < Mathf.Min(n, d.bestDiff.Length); i++) b[i] = d.bestDiff[i];
                d.stars = s; d.bestDiff = b;
            }
            if (d.heroes == null) d.heroes = new List<string>();
            if (!d.heroes.Contains("gatotkaca")) d.heroes.Insert(0, "gatotkaca");
            if (!d.heroes.Contains(d.selectedHero) && !PaidStore.OwnsHero(d.selectedHero)) d.selectedHero = "gatotkaca";
            if (d.heroXpIds == null) d.heroXpIds = new List<string>();
            if (d.heroXp == null) d.heroXp = new List<int>();
            while (d.heroXp.Count < d.heroXpIds.Count) d.heroXp.Add(0);
            if (d.upgrades == null) d.upgrades = new List<string>();
            if (d.seen == null) d.seen = new List<string>();
            if (d.quests == null) d.quests = new List<QuestState>();
            if (d.questDate == null) d.questDate = "";
            if (d.syncId == null) d.syncId = "";
            // v3
            if (d.heroic == null || d.heroic.Length != n) { var a = new int[n]; if (d.heroic != null) Array.Copy(d.heroic, a, Mathf.Min(n, d.heroic.Length)); d.heroic = a; }
            if (d.iron == null || d.iron.Length != n) { var a = new int[n]; if (d.iron != null) Array.Copy(d.iron, a, Mathf.Min(n, d.iron.Length)); d.iron = a; }
            if (d.statIds == null || d.statVals == null) { d.statIds = new List<string>(); d.statVals = new List<int>(); }
            while (d.statVals.Count < d.statIds.Count) d.statVals.Add(0);
            if (d.achDone == null) d.achDone = new List<string>();
            if (d.skins == null) d.skins = new List<string>();
            if (d.heroSkin == null) d.heroSkin = new List<string>();
            if (d.heroRelic == null) d.heroRelic = new List<string>();
            if (d.loginLast == null) d.loginLast = "";
            if (d.lastSyncId == null) d.lastSyncId = "";
            d.unlockedStage = Mathf.Clamp(d.unlockedStage, 0, n - 1);
            d.version = 2;
        }

        public static bool OwnsHero(string id) => PaidStore.IsPaidHero(id) ? PaidStore.OwnsHero(id) : Data.heroes.Contains(id);
        /// <summary>Hero terpilih harus dimiliki (dipanggil setelah kepemilikan Google Play berubah).</summary>
        public static void EnsureHero() { if (Data != null && !OwnsHero(Data.selectedHero)) Data.selectedHero = "gatotkaca"; }

        /// <summary>Simpan progres ke HP lalu tandai untuk dikirim ke cloud.</summary>
        public static void Save() => SaveLocal(true);

        public static void SaveLocal(bool markCloudDirty)
        {
            if (Data == null) return;
            Data.saveCounter++;
            Data.savedAtUtc = DateTime.UtcNow.Ticks;
            if (markCloudDirty) Data.cloudDirty = true;
            SaveStore.Write(Data);
        }

        /// <summary>Ganti seluruh progres (hasil gabungan dari cloud).</summary>
        public static void Replace(SaveData d)
        {
            Normalize(d);
            Data = d;
            RefreshQuests();
            SaveLocal(false);
        }

        /// <summary>Hapus semua progres di HP. Epoch baru membuat reset ini juga menimpa progres di cloud.</summary>
        public static void ResetAll()
        {
            var old = Data;
            SaveStore.DeleteAll();
            Data = new SaveData { epoch = DateTime.UtcNow.Ticks };
            if (old != null) { Data.lastSyncId = old.lastSyncId; Data.saveCounter = old.saveCounter; }
            Normalize(Data);
            RefreshQuests();
            Save();
            CloudSync.PushNow();
        }

        public static void AddPlayTime(float seconds) { if (Data != null && seconds > 0f && seconds < 5f) Data.playSeconds += seconds; }

        // ----------------------------------------------------------- Bintang & Pusaka
        public static int StarsEarned => StarsEarnedOf(Data);
        public static int StarsSpent => StarsSpentOf(Data);

        public static int StarsEarnedOf(SaveData d)
        {
            int t = 0;
            for (int i = 0; i < d.stars.Length; i++)
            {
                t += d.stars[i];
                if (i < d.bestDiff.Length && d.bestDiff[i] >= (int)Difficulty.Neraka) t += 1; // bonus tengkorak
            }
            // +1 bintang per kemenangan mode Heroik & Besi
            if (d.heroic != null) foreach (var v in d.heroic) if (v > 0) t++;
            if (d.iron != null) foreach (var v in d.iron) if (v > 0) t++;
            return t;
        }

        public static int StarsSpentOf(SaveData d)
        {
            int t = 0; foreach (var id in d.upgrades) { var u = GetUpgrade(id); if (u != null) t += u.cost; } return t;
        }

        /// <summary>Pusaka sah: bintang cukup dan tiap tingkat punya tingkat sebelumnya (dipakai saat menggabung simpanan).</summary>
        public static bool UpgradesValid(SaveData d)
        {
            if (StarsSpentOf(d) > StarsEarnedOf(d)) return false;
            foreach (var id in d.upgrades)
            {
                var u = GetUpgrade(id);
                if (u != null && u.tier > 1 && !d.upgrades.Contains(u.cat.ToLower() + (u.tier - 1))) return false;
            }
            return true;
        }

        public static int StarsFree => StarsEarned - StarsSpent;

        public static UpgradeDef GetUpgrade(string id) { foreach (var u in Upgrades) if (u.id == id) return u; return null; }
        public static bool Has(string id) => Data != null && Data.upgrades.Contains(id);

        public static bool CanBuyUpgrade(UpgradeDef u)
        {
            if (Has(u.id) || StarsFree < u.cost) return false;
            if (u.tier > 1) { var prev = u.cat.ToLower() + (u.tier - 1); if (!Has(prev)) return false; }
            return true;
        }

        public static void BuyUpgrade(UpgradeDef u)
        {
            if (!CanBuyUpgrade(u)) return;
            Data.upgrades.Add(u.id);
            Save();
        }

        public static void ResetUpgrades() { Data.upgrades.Clear(); Save(); }

        // ----------------------------------------------------------- Hasil stage
        public static int StarsFor(int lives, int maxLives)
        {
            float r = (float)lives / Mathf.Max(1, maxLives);
            if (r >= 0.9f) return 3;
            if (r >= 0.5f) return 2;
            return 1;
        }

        /// <summary>Mencatat kemenangan. Mengembalikan kepeng yang didapat.</summary>
        public static int RecordWin(int stage, int stars, Difficulty diff, bool perfect)
        {
            bool first = Data.stars[stage] == 0;
            Data.stars[stage] = Mathf.Max(Data.stars[stage], stars);
            Data.bestDiff[stage] = Mathf.Max(Data.bestDiff[stage], (int)diff);
            if (stage + 1 < DB.CampaignStageCount) Data.unlockedStage = Mathf.Max(Data.unlockedStage, stage + 1);
            if (stage + 1 >= DB.CampaignStageCount) Data.unlockedStage = Mathf.Max(Data.unlockedStage, DB.Stages.Count - 1);
            int k = 25 + stars * 15 + (int)diff * 25 + (first ? 50 : 0);
            Data.kepeng += k;
            Live.AddStat("economy:campaign",k);
            Track("win", 1);
            if (perfect) Track("perfect", 1);
            Save();
            CloudSync.PushNow();   // momen penting: kirim ke cloud sekarang
            return k;
        }

        // ----------------------------------------------------------- Hero XP
        public static int HeroXp(string id)
        {
            int i = Data.heroXpIds.IndexOf(id);
            return i < 0 ? 0 : Data.heroXp[i];
        }

        public static void AddHeroXp(string id, int xp)
        {
            int i = Data.heroXpIds.IndexOf(id);
            if (i < 0) { Data.heroXpIds.Add(id); Data.heroXp.Add(0); i = Data.heroXp.Count - 1; }
            Data.heroXp[i] += xp;
        }

        public static int HeroLevel(string id)
        {
            int xp = HeroXp(id), lvl = 1;
            while (lvl < HeroMaxLevel && xp >= XpForLevel(lvl + 1)) lvl++;
            return lvl;
        }

        public const int HeroMaxLevel = 20;
        /// <summary>Pengali HP & damage hero: +10% per level sampai level 10, lalu +4% (sama dengan sim.py).</summary>
        public static float HeroStat(int l) => 1f + 0.1f * (Mathf.Min(l, 10) - 1) + 0.04f * Mathf.Max(0, l - 10);
        /// <summary>Pengali kekuatan jurus hero.</summary>
        public static float HeroSkill(int l) => 1f + 0.12f * (Mathf.Min(l, 10) - 1) + 0.05f * Mathf.Max(0, l - 10);

        public static int XpForLevel(int lvl) => (lvl - 1) * (lvl - 1) * 120;

        // ----------------------------------------------------------- Misi harian
        public static void RefreshQuests()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (Data.questDate == today && Data.quests.Count == 3) return;
            Data.questDate = today;
            Data.quests.Clear();
            var rng = new System.Random(today.GetHashCode());
            var pool = new List<QuestDef>(QuestPool);
            var usedKeys = new HashSet<string>();
            while (Data.quests.Count < 3 && pool.Count > 0)
            {
                var q = pool[rng.Next(pool.Count)];
                pool.Remove(q);
                if (usedKeys.Contains(q.key)) continue;
                usedKeys.Add(q.key);
                Data.quests.Add(new QuestState { id = q.id });
            }
            Save();
        }

        public static QuestDef GetQuest(string id) { foreach (var q in QuestPool) if (q.id == id) return q; return null; }

        public static void Track(string key, int amount)
        {
            if (Data == null) return;
            foreach (var qs in Data.quests)
            {
                var q = GetQuest(qs.id);
                if (q != null && q.key == key && !qs.claimed) qs.progress = Mathf.Min(q.target, qs.progress + amount);
            }
            if (key == "kill") Data.totalKills += amount;
            else if (key == "boss") Data.bossKills += amount;
            else Live.AddStat(key, amount);   // penghitung pencapaian (build, spell, branch, perfect, ...)
        }

        public static bool ClaimQuest(QuestState qs)
        {
            var q = GetQuest(qs.id);
            if (q == null || qs.claimed || qs.progress < q.target) return false;
            qs.claimed = true;
            Data.kepeng += q.reward;
            Live.AddStat("economy:quests",q.reward);
            Save();
            return true;
        }

        public static int ClaimableQuests
        {
            get { int n = 0; foreach (var qs in Data.quests) { var q = GetQuest(qs.id); if (q != null && !qs.claimed && qs.progress >= q.target) n++; } return n; }
        }

        // ----------------------------------------------------------- Bestiari
        public static bool MarkSeen(string enemyId)
        {
            if (Data.seen.Contains(enemyId)) return false;
            Data.seen.Add(enemyId);
            return true;
        }

        // ----------------------------------------------------------- Modifier gameplay dari Pusaka
        public static float Mod(string id, float value) => Has(id) ? value : 0f;

        public static readonly int[] LuhurCost = { 6, 8, 10, 12 };

        /// <summary>Jumlah tingkat Pusaka Luhur yang dimiliki pada satu cabang (0..4), mis. "panah".</summary>
        public static int Luhur(string cat)
        {
            if (Data == null) return 0;
            int n = 0;
            foreach (var id in LuhurIds[cat]) if (Data.upgrades.Contains(id)) n++;
            return n;
        }
        static readonly Dictionary<string, string[]> LuhurIds = MakeLuhurIds();
        static Dictionary<string, string[]> MakeLuhurIds()
        {
            var d = new Dictionary<string, string[]>();
            foreach (var c in Categories) { string k = c.ToLowerInvariant(); d[k] = new[] { k + 4, k + 5, k + 6, k + 7 }; }
            return d;
        }
    }
}
