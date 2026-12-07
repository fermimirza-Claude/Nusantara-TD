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
            c.quests = new List<QuestState>();
            if (quests != null) foreach (var q in quests) if (q != null) c.quests.Add(q.Clone());
            return c;
        }
    }
}
