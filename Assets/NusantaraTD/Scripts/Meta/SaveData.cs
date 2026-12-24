using System;
using System.Collections.Generic;

namespace NusantaraTD
{
    [Serializable]
    public class QuestState
    {
        public string id;
        public int progress;
        public bool claimed;

        public QuestState Clone() => new QuestState { id = id, progress = progress, claimed = claimed };
    }

    /// <summary>
    /// Seluruh progres pemain. Disimpan sebagai JSON (JsonUtility) di file lokal dan di Google Play Games Saved Games.
    /// Kelas ini C# murni (tanpa API Unity) agar logika merge bisa diuji di luar Unity.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public int stageLayout;               // 0/1 = 9 stage lama (+ tanpa akhir di indeks 9), 2 = 10 bab x 10 stage
        public int[] stars = new int[0];
        public int[] bestDiff = new int[0];   // -1 belum menang, 0..2 tingkat kesulitan tertinggi yang dimenangkan
        public int unlockedStage = 0;
        public int kepeng = 100;
        /// <summary>Hero Toko Premium: kepemilikannya dari Google Play (PaidStore), bukan dari daftar `heroes`.</summary>
        public static readonly string[] PaidHeroes = { "hanoman", "candrakirana", "lembuswana" };
        public List<string> heroes = new List<string> { "gatotkaca" };
        public string selectedHero = "gatotkaca";
        public List<string> heroXpIds = new List<string>();
        public List<int> heroXp = new List<int>();
        public List<string> upgrades = new List<string>();
        public List<string> seen = new List<string>();
        public int jimatEmas = 1;
        public int jimatNyawa = 1;
        public string questDate = "";
        public List<QuestState> quests = new List<QuestState>();
        public int totalKills;
        public int bossKills;
        public int endlessBest;

        // --- v3: tantangan, masuk harian, pencapaian, skin, pusaka pribadi
        public int[] heroic = new int[0];             // 1 = mode Heroik stage ini dimenangkan
        public int[] iron = new int[0];               // 1 = mode Besi stage ini dimenangkan
        public List<string> statIds = new List<string>();   // penghitung umum (kill, build, login, relic:<id>, week:<id>, ...)
        public List<int> statVals = new List<int>();
        public List<string> achDone = new List<string>();   // pencapaian yang hadiahnya sudah diambil
        public List<string> skins = new List<string>();     // skin dimiliki
        public List<string> heroSkin = new List<string>();  // "hero=skin" terpasang
        public List<string> heroRelic = new List<string>(); // "hero=pusaka" terpasang
        public string loginLast = "";                       // tanggal (yyyy-MM-dd) hadiah masuk terakhir diambil
        public int loginStreak;                             // hari berturut-turut (0..6 posisi kalender)
        public bool notif = true;                           // pengingat lokal (setelan perangkat)

        // --- setelan perangkat (tidak ikut dari cloud; tiap HP punya setelannya sendiri)
        public bool sfx = true;
        public bool shadows = true;      // lama, dipertahankan agar simpanan lama tetap terbaca
        public int graphics = 0;         // 0 = Otomatis, 1 = Tinggi, 2 = Rendah, 3 = Sedang
        public bool showFps;
        public bool dmgNumbers = true;
        public bool tutorialDone;

        // --- metadata simpanan & sinkronisasi (v2)
        public long savedAtUtc;          // DateTime.UtcNow.Ticks saat terakhir disimpan
        public int saveCounter;          // naik tiap simpan
        public long epoch;               // diganti saat "Hapus Semua Progres" -> reset menang atas progres lama di cloud
        public float playSeconds;        // total waktu main (metadata Play Games + penentu konflik)
        public bool cloudDirty;          // ada perubahan lokal yang belum terkirim ke cloud
        public string syncId = "";       // id snapshot ini saat dikirim ke cloud
        public string lastSyncId = "";   // id snapshot terakhir yang dikonfirmasi tersimpan di cloud (lokal)

        public SaveData Clone()
        {
            var c = (SaveData)MemberwiseClone();
            c.stars = (int[])(stars ?? new int[0]).Clone();
            c.bestDiff = (int[])(bestDiff ?? new int[0]).Clone();
            c.heroes = new List<string>(heroes ?? new List<string>());
            c.heroXpIds = new List<string>(heroXpIds ?? new List<string>());
            c.heroXp = new List<int>(heroXp ?? new List<int>());
            c.upgrades = new List<string>(upgrades ?? new List<string>());
            c.seen = new List<string>(seen ?? new List<string>());
            c.heroic = (int[])(heroic ?? new int[0]).Clone();
            c.iron = (int[])(iron ?? new int[0]).Clone();
            c.statIds = new List<string>(statIds ?? new List<string>());
            c.statVals = new List<int>(statVals ?? new List<int>());
            c.achDone = new List<string>(achDone ?? new List<string>());
            c.skins = new List<string>(skins ?? new List<string>());
            c.heroSkin = new List<string>(heroSkin ?? new List<string>());
            c.heroRelic = new List<string>(heroRelic ?? new List<string>());
            c.quests = new List<QuestState>();
            if (quests != null) foreach (var q in quests) if (q != null) c.quests.Add(q.Clone());
            return c;
        }
    }
}
