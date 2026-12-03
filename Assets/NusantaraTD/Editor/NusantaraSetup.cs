using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Menu "Nusantara TD" di Unity Editor + entry point build otomatis (GitHub Actions / GameCI / PC sendiri):
    ///  1. Siapkan Proyek Android   -> nama, package, orientasi, IL2CPP/ARM64, input, scene, shader.
    ///  2. Build APK                -> Builds/NusantaraTD.apk
    ///  3. Build APK (Development)  -> Builds/NusantaraTD-dev.apk (log & profiler aktif, untuk uji di HP)
    ///  4. Build AAB                -> Builds/NusantaraTD.aab (Play Store)
    ///  CIBuild()                   -> dipanggil lewat -executeMethod (GameCI atau runner di PC)
    /// </summary>
    public static class NusantaraSetup
    {
        const string ScenePath = "Assets/NusantaraTD/Scenes/Main.unity";
        const string KeeperPath = "Assets/NusantaraTD/Resources/NTD_ShaderKeeper.mat";
        const string KeeperPlainPath = "Assets/NusantaraTD/Resources/NTD_ShaderKeeperPlain.mat";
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
#if UNITY_6000_1_OR_NEWER
            // Tombol/gestur Back dibaca game lewat KeyCode.Escape (membuka menu jeda).
            // Dengan predictive back aktif, Android 13+ tidak mengirim event itu ke game.
            PlayerSettings.Android.predictiveBackSupport = false;
#endif
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            bool inputChanged = false;
            if (changeInputHandler)
            {
                // Input System saja (1) -> Both (2). Kode game mendukung keduanya, IMGUI butuh event sentuh yang stabil.
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var prop = so.FindProperty("activeInputHandler");
                    if (prop != null && prop.intValue == 1)
                    {
                        prop.intValue = 2;
                        so.ApplyModifiedProperties();
                        inputChanged = true;
                    }
                }
            }

            EnsureScene();
            EnsureFogVariants();
            EnsureShaderKeeper();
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

        /// <summary>
        /// Game menyalakan kabut (linear) lewat kode. Dengan stripping "Automatic", Unity membuang varian shader
        /// kabut karena scene kosong tidak memakai kabut, sehingga di APK kabut tidak muncul. Pertahankan varian Linear.
        /// </summary>
        static void EnsureFogVariants()
        {
            var gs = GraphicsSettings.GetGraphicsSettings();
            if (gs == null) return;
            var so = new SerializedObject(gs);
            var strip = so.FindProperty("m_FogStripping");
            var keepLinear = so.FindProperty("m_FogKeepLinear");
            if (strip == null || keepLinear == null) return;
            if (strip.intValue != 1 || !keepLinear.boolValue)
            {
                strip.intValue = 1;          // Custom
                keepLinear.boolValue = true;
                so.ApplyModifiedProperties();
            }
            // GPU instancing diaktifkan lewat kode (Mat.cs): pertahankan varian instancing agar tidak terbuang saat build.
            var inst = so.FindProperty("m_InstancingStripping");
            if (inst != null && inst.intValue != 2)
            {
                inst.intValue = 2;           // Keep All
                so.ApplyModifiedProperties();
            }
        }

        /// <summary>
        /// Material emisi dibuat lewat kode saat game jalan, jadi varian shader _EMISSION terbuang saat build
        /// (mata musuh, lava, orb dukun jadi redup). Satu material di folder Resources menjaga varian itu ikut ter-build.
        /// Shader = material bawaan render pipeline aktif (Standard untuk Built-in, Lit untuk URP).
        /// </summary>
        static void EnsureShaderKeeper()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            Shader shader = rp != null && rp.defaultMaterial != null ? rp.defaultMaterial.shader : Shader.Find("Standard");
            if (shader == null) return;

            WriteKeeper(shader, KeeperPath, true);
            WriteKeeper(shader, KeeperPlainPath, false);
        }

        static void WriteKeeper(Shader shader, string path, bool emission)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader == shader && existing.enableInstancing && existing.IsKeywordEnabled("_EMISSION") == emission) return;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            if (emission)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white);
            }
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }

        // ------------------------------------------------------------------ menu editor
        [MenuItem("Nusantara TD/1. Siapkan Proyek Android", priority = 1)]
        public static void Setup()
        {
            if (!EnsureAndroidTarget()) return;
            bool inputChanged = ApplySettings(true);
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
            string msg = "Proyek siap untuk Android!\n\nTekan Play untuk mencoba di Editor, atau pilih menu Nusantara TD > 2. Build APK.";
            if (inputChanged) msg += "\n\nActive Input Handling diubah ke 'Both'. Unity akan meminta restart Editor — pilih Yes.";
            EditorUtility.DisplayDialog("Nusantara TD", msg, "Oke");
        }

        [MenuItem("Nusantara TD/2. Build APK", priority = 2)]
        public static void BuildApk() { BuildFromMenu("Builds/NusantaraTD.apk", false, false); }

        [MenuItem("Nusantara TD/3. Build APK (Development)", priority = 3)]
        public static void BuildApkDev() { BuildFromMenu("Builds/NusantaraTD-dev.apk", false, true); }

        [MenuItem("Nusantara TD/4. Build AAB (Play Store)", priority = 4)]
        public static void BuildAab() { BuildFromMenu("Builds/NusantaraTD.aab", true, false); }

        [MenuItem("Nusantara TD/Hapus Data Simpanan (PlayerPrefs)", priority = 20)]
        public static void ClearSave()
        {
            if (EditorUtility.DisplayDialog("Nusantara TD", "Hapus semua progres simpanan di Editor?", "Hapus", "Batal"))
                PlayerPrefs.DeleteAll();
        }

        static void BuildFromMenu(string path, bool aab, bool development)
        {
            if (!EnsureAndroidTarget()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var started = DateTime.Now;
            bool ok = Build(path, aab, development, out string summary);
            var minutes = (DateTime.Now - started).TotalMinutes;
            if (ok)
            {
                EditorUtility.DisplayDialog("Nusantara TD",
                    "Build berhasil (" + minutes.ToString("0.0") + " menit):\n" + path + "\n" + summary +
                    "\n\nSalin ke HP lalu instal, atau unggah ke GitHub Releases.", "Buka folder");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                EditorUtility.DisplayDialog("Nusantara TD", "Build gagal.\n" + summary +
                    "\n\nLihat Console untuk detail. Penyebab umum:\n• Modul Android Build Support (SDK, NDK, OpenJDK) belum lengkap di Unity Hub\n• Error kompilasi script (cek Console)", "Oke");
            }
        }

        /// <summary>Pastikan modul Android terpasang dan target aktif = Android (sekali switch, bisa beberapa menit).</summary>
        static bool EnsureAndroidTarget()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Nusantara TD",
                    "Modul Android Build Support belum terpasang untuk Unity " + Application.unityVersion +
                    ".\n\nBuka Unity Hub > Installs > (versi ini) > Add modules > centang Android Build Support, OpenJDK, dan Android SDK & NDK Tools.", "Oke");
                return false;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (Application.isBatchMode ||
                    EditorUtility.DisplayDialog("Nusantara TD", "Target build aktif belum Android. Pindah ke Android sekarang? (sekali saja, bisa beberapa menit)", "Pindah", "Batal"))
                    return EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                return false;
            }
            return true;
        }

        static bool Build(string path, bool aab, bool development, out string summary)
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
                options = development ? (BuildOptions.Development | BuildOptions.ConnectWithProfiler) : BuildOptions.None
            });
            EditorUserBuildSettings.buildAppBundle = false;
            var s = report.summary;
            long mb = (long)(s.totalSize / (1024UL * 1024UL));
            summary = "Hasil: " + s.result + ", ukuran " + mb + " MB, " + s.totalErrors + " error, " + s.totalWarnings + " warning";
            Debug.Log("[NusantaraTD] Build " + path + " — " + summary);
            return s.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }

        // ------------------------------------------------------------------ build otomatis (GameCI / runner PC)
        /// <summary>
        /// -executeMethod NusantaraTD.EditorTools.NusantaraSetup.CIBuild
        /// Argumen opsional: -customBuildPath &lt;file.apk|.aab|folder&gt; -buildVersion &lt;x.y.z&gt; -androidVersionCode &lt;n&gt; -devBuild
        /// </summary>
        public static void CIBuild()
        {
            string path = "build/Android/NusantaraTD.apk";
            bool dev = false;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-devBuild") dev = true;
                if (i >= args.Length - 1) continue;
                if (args[i] == "-customBuildPath") path = args[i + 1];
                if (args[i] == "-buildVersion") PlayerSettings.bundleVersion = args[i + 1];
                if (args[i] == "-androidVersionCode" && int.TryParse(args[i + 1], out int vc)) PlayerSettings.Android.bundleVersionCode = vc;
            }
            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path = Path.Combine(path, "NusantaraTD.apk");
            bool ok = EnsureAndroidTarget() && Build(path, path.EndsWith(".aab"), dev, out _);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
