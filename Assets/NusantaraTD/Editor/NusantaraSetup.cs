using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Menu "Nusantara TD" di Unity Editor + entry point build otomatis di cloud (GitHub Actions / GameCI):
    ///  1. Siapkan Proyek Android  -> nama, package, orientasi, IL2CPP/ARM64, input, scene.
    ///  2. Build APK               -> Builds/NusantaraTD.apk
    ///  3. Build AAB               -> Builds/NusantaraTD.aab (Play Store)
    ///  CIBuild()                  -> dipanggil GameCI lewat -executeMethod
    /// </summary>
    public static class NusantaraSetup
    {
        const string ScenePath = "Assets/NusantaraTD/Scenes/Main.unity";
        const string PackageId = "com.fermimirza.nusantaratd";

        // ------------------------------------------------------------------ pengaturan bersama
        static bool ApplySettings(bool changeInputHandler)
        {
            PlayerSettings.productName = "Nusantara TD";
            PlayerSettings.companyName = "Fermi Mirza";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = "0.1.0";
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            bool inputChanged = false;
            if (changeInputHandler)
            {
                // Active Input Handling = Both (sentuhan & tombol Back selalu terbaca)
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var prop = so.FindProperty("activeInputHandler");
                    if (prop != null && prop.intValue != 2 && prop.intValue != 0)
                    {
                        prop.intValue = 2;
                        so.ApplyModifiedProperties();
                        inputChanged = true;
                    }
                }
            }

            EnsureScene();
            AssetDatabase.SaveAssets();
            return inputChanged;
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ------------------------------------------------------------------ menu editor
        [MenuItem("Nusantara TD/1. Siapkan Proyek Android", priority = 1)]
        public static void Setup()
        {
            bool inputChanged = ApplySettings(true);
            EditorSceneManager.OpenScene(ScenePath);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            string msg = "Proyek siap untuk Android!\n\nTekan Play untuk mencoba di Editor, atau pilih menu Nusantara TD > 2. Build APK.";
            if (inputChanged) msg += "\n\nActive Input Handling diubah ke 'Both'. Unity akan meminta restart Editor — pilih Yes.";
            EditorUtility.DisplayDialog("Nusantara TD", msg, "Oke");
        }

        [MenuItem("Nusantara TD/2. Build APK", priority = 2)]
        public static void BuildApk()
        {
            bool ok = Build("Builds/NusantaraTD.apk", false);
            EditorUtility.DisplayDialog("Nusantara TD", ok
                ? "APK berhasil dibuat:\nBuilds/NusantaraTD.apk\n\nSalin ke HP lalu instal."
                : "Build gagal. Lihat Console untuk detail.\nPastikan modul Android Build Support (SDK, NDK, OpenJDK) sudah terpasang di Unity Hub.", "Oke");
            if (ok) EditorUtility.RevealInFinder("Builds/NusantaraTD.apk");
        }

        [MenuItem("Nusantara TD/3. Build AAB (Play Store)", priority = 3)]
        public static void BuildAab()
        {
            bool ok = Build("Builds/NusantaraTD.aab", true);
            EditorUtility.DisplayDialog("Nusantara TD", ok
                ? "AAB berhasil dibuat di Builds/NusantaraTD.aab.\nUntuk Play Store, atur keystore di Player Settings > Publishing Settings."
                : "Build gagal. Lihat Console.", "Oke");
        }

        [MenuItem("Nusantara TD/Hapus Data Simpanan (PlayerPrefs)", priority = 20)]
        public static void ClearSave()
        {
            if (EditorUtility.DisplayDialog("Nusantara TD", "Hapus semua progres simpanan di Editor?", "Hapus", "Batal"))
                PlayerPrefs.DeleteAll();
        }

        static bool Build(string path, bool aab)
        {
            ApplySettings(false);
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            EditorUserBuildSettings.buildAppBundle = aab;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            EditorUserBuildSettings.buildAppBundle = false;
            var s = report.summary;
            Debug.Log("[NusantaraTD] Build " + s.result + " -> " + path + " (" + s.totalSize / (1024 * 1024) + " MB, " + s.totalErrors + " error)");
            return s.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }

        // ------------------------------------------------------------------ build di cloud (GameCI)
        /// <summary>
        /// Dipanggil oleh GitHub Actions: -executeMethod NusantaraTD.EditorTools.NusantaraSetup.CIBuild
        /// Membaca -customBuildPath (dari GameCI) dan -buildVersion bila ada.
        /// </summary>
        public static void CIBuild()
        {
            string path = "build/Android/NusantaraTD.apk";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-customBuildPath") path = args[i + 1];
                if (args[i] == "-buildVersion") PlayerSettings.bundleVersion = args[i + 1];
                if (args[i] == "-androidVersionCode" && int.TryParse(args[i + 1], out int vc)) PlayerSettings.Android.bundleVersionCode = vc;
            }
            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path = Path.Combine(path, "NusantaraTD.apk");
            bool ok = Build(path, path.EndsWith(".aab"));
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
