using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Iklan (Google Mobile Ads, paket di Packages/com.google.ads.mobile) tanpa External Dependency Manager:
    /// ID aplikasi diisi ke setelan plugin, dan pustaka Android-nya ditambahkan langsung ke Gradle hasil ekspor Unity.
    /// Versi pustaka harus sama dengan GoogleMobileAds/Editor/*Dependencies.xml di paket itu.
    /// </summary>
    class AdsBuild : IPostGenerateGradleAndroidProject
    {
        static readonly string[] Libs =
        {
            "com.google.android.gms:play-services-ads:25.6.0",
            "com.google.android.ump:user-messaging-platform:4.0.0",
            "androidx.constraintlayout:constraintlayout:2.1.4",
            "androidx.lifecycle:lifecycle-process:2.6.2",
            "androidx.fragment:fragment:1.7.1",
        };

        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "build.gradle");
            string text = File.ReadAllText(file);
            if (text.Contains(Libs[0])) return;
            var sb = new StringBuilder(text).Append("\n\n// NusantaraTD: pustaka iklan (AdsBuild.cs)\ndependencies {\n");
            foreach (var l in Libs) sb.Append("    implementation '").Append(l).Append("'\n");
            File.WriteAllText(file, sb.Append("}\n").ToString());
            Debug.Log("[NusantaraTD] Pustaka iklan ditambahkan ke " + file);
        }

        /// <summary>Dipanggil NusantaraSetup sebelum build: plugin menolak build bila ID aplikasi kosong.</summary>
        public static void EnsureSettings()
        {
            Type type = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                if ((type = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings", false)) != null) break;
            var load = type?.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (load == null) { Debug.LogWarning("[NusantaraTD] Paket Google Mobile Ads belum terimpor."); return; }
            var asset = (ScriptableObject)load.Invoke(null, null);
            var so = new SerializedObject(asset);
            so.FindProperty("adMobAndroidAppId").stringValue = AdIds.App;
            so.FindProperty("enableGradleBuildPreProcessor").boolValue = false;
            so.FindProperty("enableExternalDependencyManager").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            if (AdIds.RealApp.Length == 0 || AdIds.RealRewarded.Length == 0)
                Debug.LogWarning("[NusantaraTD] ID AdMob asli belum diisi (Meta/Ads.cs): build rilis berjalan TANPA iklan.");
        }
    }
}
