using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Uji performa sekali tekan di HP: pertempuran terberat (banyak musuh, menara penuh, kecepatan 3x) selama 40 detik,
    /// lalu laporan FPS yang bisa disalin. Tidak memberi hadiah dan tidak mengubah statistik pemain.
    /// </summary>
    public static class PerfTest
    {
        const float Warmup = 5f, Duration = 40f;
        const int EnemyTarget = 70, StageIndex = 90;

        static readonly List<float> frames = new List<float>(8192);
        static readonly List<string> pool = new List<string>();
        static float t;
        static int gc0, tier0, spawnN;
        static bool setup;

        public static bool Running { get; private set; }
        public static string Report { get; set; }
        public static float Progress => Mathf.Clamp01(t / (Warmup + Duration));

        public static void Start(Game g)
        {
            Report = null; t = 0f; setup = false; spawnN = 0; frames.Clear(); pool.Clear();
            foreach (var e in DB.EnemyList) if (!e.boss && string.IsNullOrEmpty(e.splitId)) pool.Add(e.id);
            if (pool.Count == 0) return;
            g.selStage = Mathf.Min(StageIndex, DB.Stages.Count - 1);
            g.selMode = PlayMode.UjiPerforma;
            Running = true;
            g.StartBattle();
            tier0 = g.gfxTier;
        }

        public static void Tick(Game g)
        {
            if (!Running) return;
            var b = g.battle;
            if (b == null || g.screen != GameScreen.Battle || b.rules.mode != PlayMode.UjiPerforma) { Running = false; return; }
            float dt = Time.unscaledDeltaTime;
            if (dt > 1f) return;   // kembali dari latar belakang: bukan bagian pengukuran
            if (!setup) Setup(b);
            b.lives = b.maxLives = 9999;
            g.speed = 3;
            int alive = b.enemies.Count;
            for (int i = 0; i < 3 && alive < EnemyTarget; i++, alive++)
            {
                int path = spawnN % b.level.paths.Count;
                b.SpawnEnemy(pool[spawnN % pool.Count], path, (spawnN * 1.7f) % (b.level.PathLength(path) * 0.7f), true);
                spawnN++;
            }
            float before = t;
            t += dt;
            if (before < Warmup) { gc0 = System.GC.CollectionCount(0); return; }
            frames.Add(dt);
            if (t >= Warmup + Duration) Finish(g);
        }

        public static void Cancel(Game g)
        {
            Running = false;
            g.selMode = PlayMode.Normal;
            g.selStage = Mathf.Clamp(Meta.Data.unlockedStage, 0, DB.Stages.Count - 1);
            g.GoMenu();
        }

        static void Setup(Battle b)
        {
            setup = true;
            var kinds = (TowerKind[])System.Enum.GetValues(typeof(TowerKind));
            int n = 0;
            foreach (var sp in b.level.spots.ToArray())
            {
                if (n >= 12) break;
                b.gold = 999999;
                var tw = b.Build(sp, kinds[n % kinds.Length]) ?? b.Build(sp, kinds[n % 4]);
                if (tw == null) continue;
                b.Upgrade(tw); b.Upgrade(tw); b.Branch(tw, 1 + n % 2); b.Upgrade(tw);
                n++;
            }
        }

        static void Finish(Game g)
        {
            Report = Summarize(frames, System.GC.CollectionCount(0) - gc0, tier0, g.gfxTier);
            Cancel(g);
            g.screen = GameScreen.Setelan;
        }

        static readonly string[] Tiers = { "Tinggi", "Sedang", "Rendah" };

        static string Summarize(List<float> f, int gcs, int tierA, int tierB)
        {
            if (f.Count == 0) return "Tidak ada data.";
            float sum = 0f; int slow = 0, hitch = 0;
            foreach (var x in f) { sum += x; if (x > 1f / 30f) slow++; if (x > 0.1f) hitch++; }
            var s = new List<float>(f); s.Sort();
            int k = Mathf.Max(1, s.Count / 100);
            float worst = 0f;
            for (int i = s.Count - k; i < s.Count; i++) worst += s[i];
            float avg = f.Count / sum, low = k / worst;
            string verdict = avg >= 55f && low >= 40f ? "SANGAT LANCAR" : avg >= 45f && low >= 28f ? "LANCAR" : avg >= 30f ? "CUKUP" : "BERAT";
            long mem = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            return verdict +
                "\nFPS rata-rata: " + avg.ToString("0") + "   |   1% terendah: " + low.ToString("0") +
                "\nFrame di bawah 30 FPS: " + (100f * slow / f.Count).ToString("0.0") + "%   |   Tersendat (>0,1 dtk): " + hitch + "x" +
                "\nMemori: " + mem + " MB   |   Pembersihan memori: " + gcs + "x" +
                "\nGrafis: " + Tiers[Mathf.Clamp(tierA, 0, 2)] + (tierA != tierB ? " -> " + Tiers[Mathf.Clamp(tierB, 0, 2)] : "");
        }

        public static string FullReport => "Nusantara TD " + Application.version + "\n" + Diag.Device + "\n" + Report +
            (Diag.Errors.Length > 0 ? "\n--- Galat tercatat ---\n" + Diag.Errors : "\nTidak ada galat tercatat.");
    }
}
