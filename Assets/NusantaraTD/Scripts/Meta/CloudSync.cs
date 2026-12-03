using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    public enum CloudState { TidakTersedia, BelumMasuk, Menghubungkan, Menyinkron, Tersinkron, Offline }

    /// <summary>
    /// Sinkronisasi simpanan lokal &lt;-&gt; Google Play Games Saved Games.
    /// Lokal selalu menjadi sumber utama: game menyimpan ke file dulu, lalu menandai cloudDirty.
    /// CloudSync mengirim perubahan (muat cloud -> gabung -> kirim) paling sering tiap 60 detik, segera setelah
    /// menang stage dan saat aplikasi ke background. Saat offline/gagal, tanda cloudDirty tetap tersimpan di file
    /// dan pengiriman dicoba ulang dengan jeda bertambah (30 dtk s.d. 10 mnt) serta saat aplikasi dibuka lagi.
    /// Data cloud tidak pernah diterapkan di tengah pertempuran; ditunda sampai pemain keluar dari battle.
    /// </summary>
    public static class CloudSync
    {
        const float PushInterval = 60f;
        const float RetryMin = 30f, RetryMax = 600f;

        static ICloudSave provider = new NullCloudSave();
        static readonly Queue<Action> mainQueue = new Queue<Action>();
        static readonly object queueLock = new object();
        static bool busy;
        static float pushTimer, retryTimer, retryDelay = RetryMin;
        static SaveData pendingCloud;

        public static CloudState State { get; private set; } = CloudState.TidakTersedia;
        public static DateTime LastSyncLocal { get; private set; }
        /// <summary>Boleh menerapkan data cloud sekarang? (diisi Game: tidak di tengah pertempuran)</summary>
        public static Func<bool> CanApply = () => true;
        /// <summary>Dipanggil saat progres lokal diganti hasil gabungan dari cloud.</summary>
        public static event Action Restored;

        public static bool Available => provider.Available;
        public static bool SignedIn => provider.SignedIn;

        public static void Init()
        {
#if NTD_GPGS && UNITY_ANDROID && !UNITY_EDITOR
            try { provider = new GpgsCloudSave(); }
            catch (Exception e) { Debug.LogWarning("[NusantaraTD] Play Games tidak bisa diaktifkan: " + e.Message); provider = new NullCloudSave(); }
#endif
            if (!provider.Available) { State = CloudState.TidakTersedia; return; }
            SignIn(false);
        }

        /// <summary>Tombol "Masuk Google Play" di Setelan.</summary>
        public static void SignIn(bool interactive)
        {
            if (!provider.Available || busy) return;
            busy = true;
            State = CloudState.Menghubungkan;
            provider.SignIn(interactive, ok => Post(() =>
            {
                busy = false;
                if (ok) Sync();
                else State = CloudState.BelumMasuk;
            }));
        }

        /// <summary>Tombol "Sinkronkan Sekarang" atau momen penting (menang stage, aplikasi ke background).</summary>
        public static void PushNow()
        {
            if (!provider.SignedIn) return;
            if (busy || pendingCloud != null) { pushTimer = PushInterval; return; }
            Sync();
        }

        /// <summary>Panggil tiap frame dari Game.Update (waktu tanpa skala).</summary>
        public static void Tick(float dt)
        {
            while (true)
            {
                Action a;
                lock (queueLock) { if (mainQueue.Count == 0) break; a = mainQueue.Dequeue(); }
                try { a(); } catch (Exception e) { Debug.LogException(e); busy = false; }
            }
            if (!provider.SignedIn || busy) return;

            if (pendingCloud != null)
            {
                if (!CanApply()) return;
                var c = pendingCloud; pendingCloud = null;
                busy = true;
                MergeAndPush(c);
                return;
            }
            if (State == CloudState.Offline)
            {
                retryTimer -= dt;
                if (retryTimer <= 0f) Sync();
                return;
            }
            if (Meta.Data != null && Meta.Data.cloudDirty)
            {
                pushTimer += dt;
                if (pushTimer >= PushInterval) Sync();
            }
        }

        public static string StatusText
        {
            get
            {
                switch (State)
                {
                    case CloudState.TidakTersedia: return "Simpanan cloud tidak tersedia (hanya di HP)";
                    case CloudState.BelumMasuk: return "Belum masuk Google Play Games";
                    case CloudState.Menghubungkan: return "Menghubungkan ke Google Play...";
                    case CloudState.Menyinkron: return "Menyinkronkan...";
                    case CloudState.Offline: return "Offline — progres aman di HP, dikirim nanti";
                    default:
                        string t = "Tersinkron " + LastSyncLocal.ToString("HH:mm");
                        if (Meta.Data != null && Meta.Data.cloudDirty) t += " (ada perubahan baru)";
                        return t;
                }
            }
        }

        // ------------------------------------------------------------------ alur sinkron
        static void Sync()
        {
            if (busy || !provider.SignedIn) return;
            busy = true;
            pushTimer = 0f;
            State = CloudState.Menyinkron;
            provider.Load((ok, bytes) => Post(() => OnLoaded(ok, bytes)));
        }

        static void OnLoaded(bool ok, byte[] bytes)
        {
            if (!ok) { Fail("muat"); return; }
            SaveData cloud = null;
            if (bytes != null && bytes.Length > 0)
            {
                cloud = SaveStore.FromBytes(bytes);
                if (cloud == null) Debug.LogWarning("[NusantaraTD] Simpanan cloud rusak/tidak terbaca, akan ditimpa progres lokal.");
            }
            if (cloud != null && !CanApply())
            {
                pendingCloud = cloud;   // terapkan setelah keluar dari battle
                busy = false;
                return;
            }
            MergeAndPush(cloud);
        }

        static void MergeAndPush(SaveData cloud)
        {
            var local = Meta.Data;
            if (cloud != null && !string.IsNullOrEmpty(local.lastSyncId) && cloud.syncId == local.lastSyncId && !local.cloudDirty)
            {
                Done();   // tidak ada yang berubah di kedua sisi
                return;
            }

            if (cloud != null) Meta.Normalize(cloud);   // samakan susunan stage sebelum digabung
            var merged = SaveMerge.Merge(local, cloud, Meta.UpgradesValid);
            if (!ReferenceEquals(merged, local))
            {
                Meta.Replace(merged);
                Restored?.Invoke();
            }

            var snapshot = Meta.Data.Clone();
            string id = Guid.NewGuid().ToString("N");
            snapshot.syncId = id;
            snapshot.cloudDirty = false;
            int counterAtPush = Meta.Data.saveCounter;
            string desc = "Bintang " + Meta.StarsEarnedOf(snapshot) + " • Stage " + (snapshot.unlockedStage + 1);

            provider.Save(SaveStore.ToBytes(snapshot), TimeSpan.FromSeconds(snapshot.playSeconds), desc, done => Post(() =>
            {
                if (!done) { Fail("kirim"); return; }
                Meta.Data.lastSyncId = id;
                if (Meta.Data.saveCounter == counterAtPush) Meta.Data.cloudDirty = false;
                Meta.SaveLocal(false);
                Done();
            }));
        }

        static void Done()
        {
            busy = false;
            State = CloudState.Tersinkron;
            LastSyncLocal = DateTime.Now;
            retryDelay = RetryMin;
        }

        static void Fail(string step)
        {
            busy = false;
            State = CloudState.Offline;
            retryTimer = retryDelay;
            retryDelay = Mathf.Min(retryDelay * 2f, RetryMax);
            Debug.Log("[NusantaraTD] Sinkron cloud gagal (" + step + "), dicoba lagi dalam " + Mathf.RoundToInt(retryTimer) + " detik.");
        }

        static void Post(Action a) { lock (queueLock) mainQueue.Enqueue(a); }
    }
}
