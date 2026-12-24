using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Simpanan pertempuran per perangkat (tidak ikut cloud): keadaan dicatat tepat sebelum tiap gelombang dimulai,
    /// jadi bila Android menutup game, pemain melanjutkan dari gelombang yang sama.
    /// Musuh yang masih hidup ikut disimpan supaya menutup game tidak menghapus ancaman.
    /// Berlaku untuk mode Normal, Heroik, Besi, dan Endless Nusantara.
    /// </summary>
    public static class BattleSave
    {
        [Serializable] public class TowerState
        {
            public int kind, x, z, level, branch, spent, mode, kills, e1, e2, e3;
            public Vector3 rally;
        }

        [Serializable] public class EnemyState { public string id; public int path; public float dist, hp, shield; }

        [Serializable] public class State
        {
            public int format = 1;
            public string version;           // angka balancing bisa berubah antarversi: simpanan versi lain dibuang
            public int stage, diff, playMode;
            public string hero;
            public int[] bless; public int blessSeed;   // Endless Nusantara
            public int wave;                 // gelombang terakhir yang sudah dimulai (-1 = belum ada)
            public int gold, lives, maxLives, kills, xp;
            public bool perfect;
            public float elapsed, petir, bala, heroHp, heroSkill;
            public Vector3 heroHome;
            public List<TowerState> towers = new List<TowerState>();
            public List<EnemyState> enemies = new List<EnemyState>();
        }

        static string FilePath => Path.Combine(Application.persistentDataPath, "nusantaratd_battle.json");
        static State cached;
        static bool read;

        /// <summary>Pertempuran yang bisa dilanjutkan, atau null.</summary>
        public static State Pending
        {
            get
            {
                if (!read) { read = true; cached = Load(); }
                return cached;
            }
        }

        public static bool Supports(Battle b) =>
            b.rules.mode == PlayMode.Normal || b.rules.mode == PlayMode.Heroik || b.rules.mode == PlayMode.Besi || b.rules.mode == PlayMode.TanpaAkhir;

        static State Load()
        {
            try
            {
                if (!File.Exists(FilePath) || !SaveCodec.TryDecode(File.ReadAllText(FilePath, Encoding.UTF8), out string json)) return null;
                var s = JsonUtility.FromJson<State>(json);
                bool ok = s != null && s.format == 1 && s.version == Application.version && s.lives > 0
                          && s.stage >= 0 && s.stage < DB.Stages.Count && DB.Heroes.Exists(h => h.id == s.hero);
                return ok ? s : null;
            }
            catch (Exception e) { Debug.LogWarning("[NusantaraTD] Simpanan pertempuran tidak terbaca: " + e.Message); return null; }
        }

        public static void Write(Battle b)
        {
            if (b == null || b.ended || !Supports(b)) return;
            var s = new State
            {
                version = Application.version, stage = b.stage.index, diff = (int)b.diff, playMode = (int)b.rules.mode, hero = b.hero.def.id,
                wave = b.waves.current, gold = b.gold, lives = b.lives, maxLives = b.maxLives, kills = b.kills, xp = b.hero.xpEarned,
                bless = (int[])b.blessings.Clone(), blessSeed = b.blessSeed,
                perfect = b.perfect, elapsed = b.elapsed, petir = b.spells.petirT, bala = b.spells.balaT,
                heroHp = b.hero.dead ? 0f : b.hero.hp, heroSkill = b.hero.skillT, heroHome = b.hero.moveCmd ?? b.hero.home
            };
            foreach (var t in b.towers)
                s.towers.Add(new TowerState
                {
                    kind = (int)t.def.kind, x = t.spot.tile.x, z = t.spot.tile.y, level = t.level, branch = t.branch, spent = t.spent,
                    mode = (int)t.mode, kills = t.kills, e1 = (int)t.firstElement, e2 = (int)t.secondElement, e3 = (int)t.thirdElement, rally = t.rally
                });
            foreach (var e in b.enemies)
                if (e.Active) s.enemies.Add(new EnemyState { id = e.def.id, path = e.path, dist = e.dist, hp = e.hp, shield = e.shield });
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, SaveCodec.Encode(JsonUtility.ToJson(s)), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                cached = s; read = true;
            }
            catch (Exception e) { Debug.LogWarning("[NusantaraTD] Gagal menyimpan pertempuran: " + e.Message); }
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        /// <summary>Hanya ShotRunner: lupakan salinan di memori, seolah game baru dibuka (dibaca lagi dari berkas).</summary>
        public static void ForgetCache() { cached = null; read = false; }
#endif

        public static void Clear()
        {
            cached = null; read = true;
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("[NusantaraTD] Gagal menghapus simpanan pertempuran: " + e.Message); }
        }
    }
}
