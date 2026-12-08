using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace NusantaraTD
{
    /// <summary>
    /// Pengingat lokal (tanpa server) lewat paket com.unity.mobile.notifications:
    /// saat game ditinggal, dijadwalkan pengingat hadiah masuk harian (besok pukul 19.00) dan
    /// event musiman yang sedang berlangsung; semua dibatalkan saat game dibuka lagi.
    /// Bisa dimatikan di Setelan (SaveData.notif). Android 13+ meminta izin notifikasi sekali.
    /// </summary>
    public static class Notif
    {
        const string Channel = "ntd_pengingat";
        static bool inited;

#if UNITY_ANDROID && !UNITY_EDITOR
        static void Init()
        {
            if (inited) return;
            inited = true;
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, "Pengingat", "Hadiah harian & event", Importance.Default));
        }
#endif

        /// <summary>Minta izin (Android 13+) sekali, saat pemain pertama kali sampai di menu.</summary>
        public static void RequestPermissionOnce()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Meta.Data == null || !Meta.Data.notif || PlayerPrefs.GetInt("NTD_NotifAsked", 0) == 1) return;
            PlayerPrefs.SetInt("NTD_NotifAsked", 1);
            PlayerPrefs.Save();
            Init();
            new PermissionRequest();
#endif
        }

        /// <summary>Game ke latar / ditutup: jadwalkan pengingat.</summary>
        public static void Schedule()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Init();
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                if (Meta.Data == null || !Meta.Data.notif) return;
                var now = DateTime.Now;
                var tomorrow7pm = now.Date.AddDays(1).AddHours(19);
                bool en = Loc.En;
                int day = Mathf.Min(7, Meta.Data.loginStreak + 2);
                AndroidNotificationCenter.SendNotification(new AndroidNotification(
                    en ? "Daily reward is waiting!" : "Hadiah harian menunggu!",
                    en ? "Day " + day + " login reward and new daily quests are ready. Protect the villages tonight!" : "Hadiah masuk hari ke-" + day + " & misi harian baru sudah siap. Lindungi desa malam ini!",
                    tomorrow7pm), Channel);
                var ev = Live.ActiveEvent;
                if (ev != null)
                    AndroidNotificationCenter.SendNotification(new AndroidNotification(
                        "Event: " + ev.name,
                        en ? "A limited event is running. Win it to earn a special hero skin!" : "Event terbatas sedang berlangsung. Menangkan untuk skin hero khusus!",
                        now.AddHours(6)), Channel);
            }
            catch (Exception e) { Debug.LogWarning("Notif: " + e.Message); }
#endif
        }

        /// <summary>Game kembali dibuka: bersihkan pengingat yang belum muncul & yang tampil.</summary>
        public static void Clear()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { Init(); AndroidNotificationCenter.CancelAllNotifications(); } catch (Exception) { }
#endif
        }
    }
}
