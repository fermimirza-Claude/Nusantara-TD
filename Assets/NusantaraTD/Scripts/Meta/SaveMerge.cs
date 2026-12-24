using System;
using System.Collections.Generic;
using System.Text;

namespace NusantaraTD
{
    /// <summary>
    /// Format teks simpanan: baris pertama "NTD1 &lt;fnv1a-hex&gt; &lt;panjang&gt;", lalu JSON.
    /// Checksum mendeteksi file terpotong/rusak (HP mati saat menulis, penyimpanan penuh) sehingga dipakai cadangan.
    /// </summary>
    public static class SaveCodec
    {
        const string Magic = "NTD1";

        public static string Encode(string json) => Magic + " " + Fnv1a(json).ToString("x8") + " " + json.Length + "\n" + json;

        public static bool TryDecode(string text, out string json)
        {
            json = null;
            if (string.IsNullOrEmpty(text)) return false;
            text = text.TrimStart('﻿');
            if (text.StartsWith("{")) { json = text; return true; }   // JSON polos (versi lama / PlayerPrefs)
            int nl = text.IndexOf('\n');
            if (nl < 0 || !text.StartsWith(Magic + " ")) return false;
            var head = text.Substring(0, nl).Split(' ');
            if (head.Length < 3) return false;
            string body = text.Substring(nl + 1);
            if (!int.TryParse(head[2], out int len) || len != body.Length) return false;
            if (!uint.TryParse(head[1], System.Globalization.NumberStyles.HexNumber, null, out uint sum) || sum != Fnv1a(body)) return false;
            json = body;
            return true;
        }

        public static uint Fnv1a(string s)
        {
            uint h = 2166136261;
            var bytes = Encoding.UTF8.GetBytes(s);
            for (int i = 0; i < bytes.Length; i++) { h ^= bytes[i]; h *= 16777619; }
            return h;
        }
    }

    /// <summary>
    /// Penggabungan simpanan lokal dengan simpanan cloud. Aturan:
    ///  • Cloud belum berubah sejak sinkron terakhir perangkat ini -> pakai lokal apa adanya (fast-forward).
    ///  • Epoch berbeda (salah satu pernah "Hapus Semua Progres") -> epoch terbaru menang utuh.
    ///  • Selain itu digabung per kolom:
    ///      progres (bintang, tingkat kesulitan, stage terbuka, XP hero, statistik, waktu main) -> nilai terbesar
    ///      koleksi (hero dimiliki, bestiari) -> gabungan; tutorial selesai -> OR
    ///      Pusaka -> gabungan bila bintangnya cukup, kalau tidak milik simpanan yang dominan
    ///      mata uang & pilihan (kepeng, jimat, hero terpilih, misi harian) -> simpanan dominan:
    ///         perangkat yang belum pernah sinkron -> cloud (akun) dominan; sudah pernah -> yang paling baru disimpan
    ///      v3: Heroik/Besi & penghitung (stat, level pusaka pribadi, rekor mingguan) -> terbesar;
    ///          pencapaian diambil & skin -> gabungan; skin/pusaka terpasang -> dominan; masuk harian -> tanggal terbaru
    ///      setelan perangkat (suara, grafis, FPS, angka damage, notifikasi) -> selalu milik lokal
    /// </summary>
    public static class SaveMerge
    {
        public static SaveData Merge(SaveData local, SaveData cloud, Func<SaveData, bool> upgradesValid)
        {
            if (cloud == null) return local;
            if (local == null) return cloud.Clone();
            if (!string.IsNullOrEmpty(local.lastSyncId) && local.lastSyncId == cloud.syncId) return local;

            if (local.epoch != cloud.epoch)
            {
                if (local.epoch > cloud.epoch) return local;
                var c = cloud.Clone();
                KeepDeviceSettings(c, local);
                c.lastSyncId = cloud.syncId;
                c.syncId = "";
                c.cloudDirty = false;
                return c;
            }

            bool cloudDominant = string.IsNullOrEmpty(local.lastSyncId) || IsNewer(cloud, local);
            var dom = cloudDominant ? cloud : local;
            var sub = cloudDominant ? local : cloud;
            var r = dom.Clone();

            r.stars = MaxArray(local.stars, cloud.stars, 0);
            r.bestDiff = MaxArray(local.bestDiff, cloud.bestDiff, -1);
            r.unlockedStage = Math.Max(local.unlockedStage, cloud.unlockedStage);
            r.totalKills = Math.Max(local.totalKills, cloud.totalKills);
            r.bossKills = Math.Max(local.bossKills, cloud.bossKills);
            r.endlessBest = Math.Max(local.endlessBest, cloud.endlessBest);
            r.playSeconds = Math.Max(local.playSeconds, cloud.playSeconds);
            r.tutorialDone = local.tutorialDone || cloud.tutorialDone;
            r.heroes = Union(dom.heroes, sub.heroes);
            r.seen = Union(dom.seen, sub.seen);
            MergeXp(r, local, cloud);
            // v3: tantangan & penghitung -> terbesar; koleksi -> gabungan; pilihan (skin/pusaka terpasang) -> dominan
            r.heroic = MaxArray(local.heroic, cloud.heroic, 0);
            r.iron = MaxArray(local.iron, cloud.iron, 0);
            MergeCounters(r, local, cloud);
            r.achDone = Union(dom.achDone, sub.achDone);
            r.skins = Union(dom.skins, sub.skins);
            // masuk harian: yang terakhir mengambil hadiah menang (cegah ambil dua kali dari dua HP)
            var lg = string.CompareOrdinal(local.loginLast ?? "", cloud.loginLast ?? "") >= 0 ? local : cloud;
            r.loginLast = lg.loginLast ?? "";
            r.loginStreak = lg.loginStreak;

            r.upgrades = Union(dom.upgrades, sub.upgrades);
            if (upgradesValid != null && !upgradesValid(r)) r.upgrades = new List<string>(dom.upgrades ?? new List<string>());

            if (r.heroes.Count == 0) r.heroes.Add("gatotkaca");
            if (!r.heroes.Contains(r.selectedHero) && Array.IndexOf(SaveData.PaidHeroes, r.selectedHero) < 0) r.selectedHero = r.heroes[0];

            r.savedAtUtc = Math.Max(local.savedAtUtc, cloud.savedAtUtc);
            r.saveCounter = Math.Max(local.saveCounter, cloud.saveCounter);
            r.epoch = local.epoch;
            KeepDeviceSettings(r, local);
            // hasil ini sudah memuat snapshot cloud tsb.: bila pengiriman gagal lalu dicoba lagi,
            // cloud yang belum berubah dianggap fast-forward (belanja setelah gabung tidak tertimpa lagi)
            r.lastSyncId = cloud.syncId;
            r.syncId = "";
            r.cloudDirty = true;   // hasil gabungan harus dikirim balik ke cloud
            return r;
        }

        static bool IsNewer(SaveData a, SaveData b)
        {
            if (a.savedAtUtc != b.savedAtUtc) return a.savedAtUtc > b.savedAtUtc;
            return a.saveCounter > b.saveCounter;
        }

        static void KeepDeviceSettings(SaveData r, SaveData local)
        {
            r.sfx = local.sfx;
            r.notif = local.notif;
            r.shadows = local.shadows;
            r.graphics = local.graphics;
            r.showFps = local.showFps;
            r.dmgNumbers = local.dmgNumbers;
        }

        static int[] MaxArray(int[] a, int[] b, int fill)
        {
            a = a ?? new int[0]; b = b ?? new int[0];
            var r = new int[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < r.Length; i++)
            {
                int x = i < a.Length ? a[i] : fill, y = i < b.Length ? b[i] : fill;
                r[i] = Math.Max(x, y);
            }
            return r;
        }

        static List<string> Union(List<string> a, List<string> b)
        {
            var r = new List<string>();
            if (a != null) foreach (var s in a) if (!string.IsNullOrEmpty(s) && !r.Contains(s)) r.Add(s);
            if (b != null) foreach (var s in b) if (!string.IsNullOrEmpty(s) && !r.Contains(s)) r.Add(s);
            return r;
        }

        static void MergeCounters(SaveData r, SaveData a, SaveData b)
        {
            var ids = new List<string>(); var v = new List<int>();
            void Add(SaveData s)
            {
                if (s.statIds == null || s.statVals == null) return;
                for (int i = 0; i < s.statIds.Count && i < s.statVals.Count; i++)
                {
                    int k = ids.IndexOf(s.statIds[i]);
                    if (k < 0) { ids.Add(s.statIds[i]); v.Add(s.statVals[i]); }
                    else v[k] = Math.Max(v[k], s.statVals[i]);
                }
            }
            Add(a); Add(b);
            r.statIds = ids; r.statVals = v;
        }

        static void MergeXp(SaveData r, SaveData a, SaveData b)
        {
            var ids = new List<string>(); var xp = new List<int>();
            void Add(SaveData s)
            {
                if (s.heroXpIds == null || s.heroXp == null) return;
                for (int i = 0; i < s.heroXpIds.Count && i < s.heroXp.Count; i++)
                {
                    int k = ids.IndexOf(s.heroXpIds[i]);
                    if (k < 0) { ids.Add(s.heroXpIds[i]); xp.Add(s.heroXp[i]); }
                    else xp[k] = Math.Max(xp[k], s.heroXp[i]);
                }
            }
            Add(a); Add(b);
            r.heroXpIds = ids; r.heroXp = xp;
        }
    }
}
