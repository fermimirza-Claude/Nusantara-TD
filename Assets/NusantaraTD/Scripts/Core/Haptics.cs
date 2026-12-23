using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Getaran pendek HP untuk momen penting (nyawa hilang, boss, upgrade). Bisa dimatikan di Setelan.</summary>
    public static class Haptics
    {
        const string Key = "NTD_Haptics";
        static int on = -1;

        public static bool Enabled
        {
            get { if (on < 0) on = PlayerPrefs.GetInt(Key, 1); return on == 1; }
            set { on = value ? 1 : 0; PlayerPrefs.SetInt(Key, on); PlayerPrefs.Save(); if (value) Play(30, 120); }
        }

        public static void Light() => Play(14, 70);
        public static void Medium() => Play(28, 140);
        public static void Heavy() => Play(70, 230);

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effect;
        static bool failed;
        static float last;

        static void Play(long ms, int amplitude)
        {
            if (!Enabled || failed || Time.unscaledTime - last < 0.08f) return;
            last = Time.unscaledTime;
            // tidak pernah benar (amplitudo maks 255), tetapi referensinya membuat Unity menambahkan izin VIBRATE ke manifest
            if (amplitude > 1000) { Handheld.Vibrate(); return; }
            try
            {
                if (vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) { failed = true; return; }
                    effect = new AndroidJavaClass("android.os.VibrationEffect");   // API 26+, sama dengan minSdk
                }
                using (var fx = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                    vibrator.Call("vibrate", fx);
            }
            catch (System.Exception e) { failed = true; Debug.LogWarning("Getar tidak tersedia: " + e.GetType().Name); }
        }
#else
        static void Play(long ms, int amplitude) { }
#endif
    }
}
