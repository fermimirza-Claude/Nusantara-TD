using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Momen sinematik saat bertempur: kemunculan boss (kamera mendekat, waktu melambat, bingkai layar lebar),
    /// jeda pukulan (hit-stop), dan gerak lambat saat boss tumbang.
    /// Hanya mengubah kamera & Time.timeScale; tidak menyentuh logika maupun angka pertempuran.
    /// </summary>
    public static class Cinema
    {
        const float IntroTime = 3.0f, Blend = 0.55f;
        const string MotionKey = "NTD_Motion";   // setelan perangkat

        static float introT, stopT, slowT, slowScale = 1f, winT = -1f;
        static Vector3 focus;
        static Enemy follow;

        public static EnemyDef Boss { get; private set; }
        public static bool IntroActive => introT > 0f && Boss != null;

        /// <summary>Guncangan kamera & sinematik. Bisa dimatikan bagi yang mudah pusing.</summary>
        public static bool Motion
        {
            get { if (motion < 0) motion = PlayerPrefs.GetInt(MotionKey, 1); return motion == 1; }
            set { motion = value ? 1 : 0; PlayerPrefs.SetInt(MotionKey, motion); PlayerPrefs.Save(); if (!value) Reset(); }
        }
        static int motion = -1;

        public static void Reset() { introT = stopT = slowT = 0f; winT = -1f; slowScale = 1f; Boss = null; follow = null; }

        public static void BossIntro(Enemy e)
        {
            if (!Motion || e == null || IntroActive) return;
            Boss = e.def; follow = e; focus = e.pos; introT = IntroTime;
        }

        /// <summary>Kamera mendekat ke hero yang berpose menang; bertahan sampai pertempuran dibersihkan.</summary>
        public static void Victory(Vector3 at)
        {
            if (!Motion) return;
            introT = 0f; Boss = null; follow = null; stopT = 0f;
            focus = at; winT = 0f;
        }

        /// <summary>Tahan waktu sekejap agar pukulan besar terasa berat.</summary>
        public static void HitStop(float t) { if (Motion) stopT = Mathf.Max(stopT, t); }

        public static void SlowMotion(float t, float scale) { if (!Motion) return; slowT = t; slowScale = scale; }

        /// <summary>Lewati sinematik (pemain mengetuk layar).</summary>
        public static void Skip() { if (introT > Blend) introT = Blend; }

        public static void Tick(float udt, bool paused)
        {
            if (paused) return;   // popup / menu jeda: tahan sinematik sampai ditutup
            if (stopT > 0f) stopT -= udt;
            if (slowT > 0f) slowT -= udt;
            if (winT >= 0f) winT += udt;
            if (introT <= 0f) return;
            introT -= udt;
            if (follow != null && follow.Active) focus = follow.pos;
            if (introT <= 0f) { Boss = null; follow = null; }
        }

        /// <summary>Kecepatan waktu akhir dari kecepatan pilihan pemain (1x/2x/3x).</summary>
        public static float TimeScale(float speed)
        {
            if (stopT > 0f) return 0.03f;
            if (IntroActive) return 0.35f;
            return slowT > 0f ? Mathf.Min(speed, slowScale) : speed;
        }

        /// <summary>Bobot kamera sinematik 0..1 (masuk & keluar halus).</summary>
        public static float Weight
        {
            get
            {
                if (winT >= 0f) { float v = Mathf.Clamp01(winT / 0.8f); return v * v * (3f - 2f * v); }
                if (!IntroActive) return 0f;
                float w = Mathf.Min(Mathf.Clamp01((IntroTime - introT) / Blend), Mathf.Clamp01(introT / Blend));
                return w * w * (3f - 2f * w);
            }
        }

        public static Vector3 Focus => focus;
    }
}
