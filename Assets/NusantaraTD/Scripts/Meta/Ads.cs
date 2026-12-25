using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace NusantaraTD
{
    /// <summary>ID AdMob. Isi dua konstanta Real* dari akun AdMob pemilik (bukan rahasia: ikut terbaca di APK).</summary>
    public static class AdIds
    {
        public const string RealApp = "";        // ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY
        public const string RealRewarded = "";   // ca-app-pub-XXXXXXXXXXXXXXXX/ZZZZZZZZZZ

        // ID uji resmi Google (developers.google.com/admob/unity/test-ads): iklannya contoh, tanpa pendapatan
        public const string TestApp = "ca-app-pub-3940256099942544~3347511713";
        public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>ID aplikasi untuk manifest. Tidak boleh kosong: SDK iklan menutup paksa aplikasi tanpa ID.</summary>
        public static string App => RealApp.Length > 0 ? RealApp : TestApp;
    }

    /// <summary>
    /// Iklan berhadiah (AdMob): hanya diputar bila pemain menekan tombolnya di layar hasil, hadiahnya kepeng dilipatduakan.
    /// Tidak ada banner atau iklan yang muncul sendiri. Izin privasi (UMP) diminta dulu bila hukum wilayahnya mewajibkan.
    /// Build uji (versi 0.x) selalu memakai iklan contoh agar akun AdMob tidak kena klik tidak sah; rilis (1.x) memakai ID asli,
    /// dan tanpa ID asli tombolnya tidak muncul.
    /// Callback SDK bisa datang dari thread lain, jadi hanya menaikkan penanda yang dibaca <see cref="Tick"/>.
    /// </summary>
    public static class Ads
    {
        public const int DailyMax = 8;
        const string DayKey = "NTD_AdDay", CountKey = "NTD_AdCount";

        static int CountToday
        {
            get => PlayerPrefs.GetString(DayKey, "") == Live.Today ? PlayerPrefs.GetInt(CountKey, 0) : 0;
            set { PlayerPrefs.SetString(DayKey, Live.Today); PlayerPrefs.SetInt(CountKey, value); PlayerPrefs.Save(); }
        }
        public static int LeftToday => Mathf.Max(0, DailyMax - CountToday);

        /// <summary>Tombol iklan boleh ditampilkan di layar hasil pertempuran ini.</summary>
        public static bool CanDouble(Battle b) => b != null && b.ended && b.kepengEarned > 0 && !b.kepengDoubled && LeftToday > 0 && Ready;

        static Battle target;
        static void Grant()
        {
            var b = target; target = null;
            if (b == null || b.kepengDoubled) return;
            b.kepengDoubled = true;
            CountToday = CountToday + 1;
            Meta.Data.kepeng += b.kepengEarned;
            b.kepengEarned *= 2;
            Live.AddStat("metrics:ad-double", 1);
            Meta.Save();
            Sfx.Play("koin");
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static string Unit => Application.version.StartsWith("0.") ? AdIds.TestRewarded : AdIds.RealRewarded;

        static bool started, sdkReady, loading, showing;
        static float retryAt, retryDelay = 15f;
        static RewardedAd ad;
        static volatile bool fConsent, fInit, fLoaded, fFailed, fEarned, fClosed;
        static RewardedAd fresh;

        public static bool Ready => !showing && ad != null && ad.CanShowAd();
        /// <summary>Wilayah pemain mewajibkan tombol untuk mengubah pilihan privasi iklan.</summary>
        public static bool PrivacyButton => started && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public static void OpenPrivacy() => ConsentForm.ShowPrivacyOptionsForm(e => { if (e != null) Debug.LogWarning("Iklan: formulir privasi " + e.ErrorCode); });

        /// <summary>Dipanggil saat membuka peta setelah stage pertama dimenangkan: izin -> SDK -> muat iklan.</summary>
        public static void Warm()
        {
            if (started || Unit.Length == 0 || Meta.Data.unlockedStage < 1) return;
            started = true;
            try
            {
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
                ConsentInformation.Update(new ConsentRequestParameters(), e =>
                {
                    if (e != null) { fConsent = true; return; }   // offline: pakai izin dari sesi sebelumnya bila ada
                    ConsentForm.LoadAndShowConsentFormIfRequired(_ => fConsent = true);
                });
            }
            catch (Exception e) { Debug.LogWarning("Iklan: " + e.GetType().Name); }
        }

        static void Load()
        {
            loading = true;
            RewardedAd.Load(Unit, new AdRequest(), (a, e) =>
            {
                if (e != null || a == null) { fFailed = true; return; }
                a.OnAdFullScreenContentClosed += () => fClosed = true;
                a.OnAdFullScreenContentFailed += _ => fClosed = true;
                fresh = a; fLoaded = true;
            });
        }

        public static void Tick()
        {
            if (!started) return;
            if (fConsent)
            {
                fConsent = false;
                if (!sdkReady && ConsentInformation.CanRequestAds())
                {
                    MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.PG });
                    MobileAds.Initialize(_ => fInit = true);
                }
            }
            if (fInit) { fInit = false; sdkReady = true; }
            if (fLoaded) { fLoaded = false; loading = false; retryDelay = 15f; ad = fresh; fresh = null; }
            if (fFailed) { fFailed = false; loading = false; retryAt = Time.unscaledTime + retryDelay; retryDelay = Mathf.Min(retryDelay * 2f, 600f); }
            if (fEarned) { fEarned = false; Grant(); }
            if (fClosed)
            {
                fClosed = false; showing = false;
                AudioListener.pause = false;
                if (ad != null) { ad.Destroy(); ad = null; }
            }
            if (sdkReady && ad == null && !loading && !showing && LeftToday > 0 && Time.unscaledTime >= retryAt) Load();
        }

        public static void ShowDouble(Battle b)
        {
            if (!CanDouble(b)) return;
            target = b; showing = true;
            AudioListener.pause = true;
            try { ad.Show(_ => fEarned = true); }
            catch (Exception e) { fClosed = true; Debug.LogWarning("Iklan: " + e.GetType().Name); }
        }
#else
        /// <summary>Editor & player pemotretan: tidak ada SDK, tombol hanya muncul bila diminta ShotRunner.</summary>
        public static bool ShotReady;
        public static bool Ready => ShotReady;
        public static bool PrivacyButton => ShotReady;
        public static void OpenPrivacy() { }
        public static void Warm() { }
        public static void Tick() { }
        public static void ShowDouble(Battle b) { if (!CanDouble(b)) return; target = b; Grant(); }
#endif
    }
}
