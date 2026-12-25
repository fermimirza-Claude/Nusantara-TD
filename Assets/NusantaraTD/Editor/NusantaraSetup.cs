using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD.EditorTools
{
    /// <summary>
    /// Menu "Nusantara TD" di Unity Editor + entry point build otomatis (GitHub Actions / GameCI / PC sendiri):
    ///  1. Siapkan Proyek Android   -> nama, package, orientasi, IL2CPP/ARM64, input, scene, URP, material.
    ///  2. Build APK                -> Builds/NusantaraTD.apk
    ///  3. Build APK (Development)  -> Builds/NusantaraTD-dev.apk (log & profiler aktif, untuk uji di HP)
    ///  4. Build AAB                -> Builds/NusantaraTD.aab (Play Store)
    ///  CIBuild()                   -> dipanggil lewat -executeMethod (GameCI atau runner di PC)
    /// </summary>
    public static class NusantaraSetup
    {
        const string ScenePath = "Assets/NusantaraTD/Scenes/Main.unity";
        const string ResourcesDir = "Assets/NusantaraTD/Resources";
        const string SettingsDir = "Assets/NusantaraTD/Settings";
        const string RendererPath = SettingsDir + "/NTD_URP_Renderer.asset";
        const string RendererHighPath = SettingsDir + "/NTD_URP_Renderer_High.asset";   // dengan post-processing
        const string PostProfilePath = ResourcesDir + "/NTD_PostHigh.asset";             // nama = PostFx.ProfileAsset
        const string UrpHighPath = ResourcesDir + "/NTD_URP_High.asset";   // nama = Gfx.HighAsset
        const string UrpLowPath = ResourcesDir + "/NTD_URP_Low.asset";     // nama = Gfx.LowAsset
        const string LitBasePath = ResourcesDir + "/NTD_LitBase.mat";       // nama = Mat.BaseAsset
        const string LitEmissivePath = ResourcesDir + "/NTD_LitEmissive.mat"; // nama = Mat.EmissiveAsset
        const string WindPath = ResourcesDir + "/NTD_Wind.mat";             // nama = Mat.WindAsset
        const string CharPath = ResourcesDir + "/NTD_Char.mat";             // nama = Mat.CharAsset

        /// <summary>Buat/perbarui material Resources untuk shader kustom (dipakai runtime lewat Resources.Load).</summary>
        static void EnsureShaderMat(string path, string shaderName, string matName)
        {
            var sh = Shader.Find(shaderName);
            if (sh == null) { Debug.LogWarning("[NusantaraTD] Shader " + shaderName + " tidak ditemukan."); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.shader == sh) return;
            if (m != null) AssetDatabase.DeleteAsset(path);
            m = new Material(sh) { name = matName };
            AssetDatabase.CreateAsset(m, path);
        }
        const string ParticleAddPath = ResourcesDir + "/NTD_ParticleAdd.mat";     // nama = Particles.AddAsset
        const string ParticleAlphaPath = ResourcesDir + "/NTD_ParticleAlpha.mat"; // nama = Particles.AlphaAsset
        static readonly string[] OldKeepers = { ResourcesDir + "/NTD_ShaderKeeper.mat", ResourcesDir + "/NTD_ShaderKeeperPlain.mat" };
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
#if UNITY_6000_6_OR_NEWER
            // Google Play menerima app baru/update dengan target API 36 atau lebih tinggi.
            if ((int)PlayerSettings.Android.targetSdkVersion == 0 || (int)PlayerSettings.Android.targetSdkVersion < 36)
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
#endif
            ApplyBranding();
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
            EnsureURP();
            EnsureFogVariants();
            EnsureLitMaterials();
            EnsureGpgsDefine();
            AdsBuild.EnsureSettings();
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
            var keepExp2 = so.FindProperty("m_FogKeepExp2");   // kabut eksponensial (Game.ApplyTheme)
            if (strip == null || keepLinear == null) return;
            if (strip.intValue != 1 || !keepLinear.boolValue || (keepExp2 != null && !keepExp2.boolValue))
            {
                strip.intValue = 1;          // Custom
                keepLinear.boolValue = true;
                if (keepExp2 != null) keepExp2.boolValue = true;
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

        // ------------------------------------------------------------------ Universal Render Pipeline
        /// <summary>
        /// Membuat & memasang aset URP yang dioptimalkan untuk Android 60 fps (forward, tanpa HDR/MSAA/post-processing,
        /// tanpa depth/opaque texture, 1 lampu utama dengan bayangan keras 1 cascade, tanpa lampu tambahan, SRP Batcher aktif).
        /// Ditulis lewat refleksi + SerializedObject agar skrip editor tetap terkompilasi walau paket URP belum terimpor
        /// (proyek tidak masuk Safe Mode). Mengembalikan false bila paket URP tidak ada -> proyek tetap Built-in.
        /// </summary>
        static bool EnsureURP()
        {
            var assetType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            var rendererType = FindType("UnityEngine.Rendering.Universal.UniversalRendererData");
            if (assetType == null || rendererType == null)
            {
                Debug.LogWarning("[NusantaraTD] Paket Universal RP belum terimpor (cek Packages/manifest.json). Proyek tetap memakai Built-in RP.");
                return false;
            }
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(ResourcesDir);

            var renderer = AssetDatabase.LoadAssetAtPath(RendererPath, rendererType) as ScriptableObject;
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance(rendererType);
                renderer.name = "NTD_URP_Renderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            Configure(renderer, new Dictionary<string, object>
            {
                { "m_RenderingMode", 0 },            // Forward (paling murah untuk 1 lampu)
                { "m_DepthPrimingMode", 0 },         // Disabled
                { "m_IntermediateTextureMode", 0 },  // Auto: langsung ke backbuffer bila bisa
                { "m_AccurateGbufferNormals", false },
                { "postProcessData", null },         // post-processing mati (hemat bandwidth GPU)
            });

            // renderer grafis Tinggi: sama, tetapi dengan post-processing (bloom, tonemapping, warna, vignette, efek miniatur)
            var rendererHigh = AssetDatabase.LoadAssetAtPath(RendererHighPath, rendererType) as ScriptableObject;
            if (rendererHigh == null)
            {
                rendererHigh = ScriptableObject.CreateInstance(rendererType);
                rendererHigh.name = "NTD_URP_Renderer_High";
                AssetDatabase.CreateAsset(rendererHigh, RendererHighPath);
            }
            var ppd = FindPostProcessData();
            Configure(rendererHigh, new Dictionary<string, object>
            {
                { "m_RenderingMode", 0 },
                { "m_DepthPrimingMode", 0 },
                { "m_IntermediateTextureMode", 0 },
                { "m_AccurateGbufferNormals", false },
                { "postProcessData", ppd },
            });
            if (ppd == null) Debug.LogWarning("[NusantaraTD] PostProcessData URP tidak ditemukan: grafis Tinggi tanpa post-processing.");
            EnsurePostProfile();

            var high = GetOrCreatePipeline(assetType, rendererHigh, UrpHighPath);
            var low = GetOrCreatePipeline(assetType, renderer, UrpLowPath);
            if (high == null || low == null) return false;
            ConfigurePipeline(high, rendererHigh, false);
            ConfigurePipeline(low, renderer, true);

            var rp = high as RenderPipelineAsset;
            if (rp != null && GraphicsSettings.defaultRenderPipeline != rp) GraphicsSettings.defaultRenderPipeline = rp;
            ClearQualityPipelineOverrides();
            return true;
        }

        static ScriptableObject GetOrCreatePipeline(Type assetType, ScriptableObject renderer, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath(path, assetType) as ScriptableObject;
            if (existing != null) return existing;
            MethodInfo create = null;
            foreach (var m in assetType.GetMethods(BindingFlags.Public | BindingFlags.Static))
                if (m.Name == "Create" && m.GetParameters().Length == 1) { create = m; break; }
            ScriptableObject asset = create != null
                ? create.Invoke(null, new object[] { renderer }) as ScriptableObject
                : ScriptableObject.CreateInstance(assetType);
            if (asset == null) { Debug.LogError("[NusantaraTD] Gagal membuat aset URP " + path); return null; }
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void ConfigurePipeline(ScriptableObject asset, ScriptableObject renderer, bool low)
        {
            Configure(asset, new Dictionary<string, object>
            {
                { "m_RendererDataList.Array.data[0]", renderer },
                { "m_DefaultRendererIndex", 0 },
                { "m_RequireDepthTexture", !low },            // Tinggi: efek miniatur (depth of field) butuh tekstur kedalaman
                { "m_RequireOpaqueTexture", false },
                { "m_SupportsHDR", !low },                    // Tinggi: HDR agar bloom & cahaya sihir bersinar
                { "m_HDRColorBufferPrecision", 0 },           // 32 bit (R11G11B10), hemat bandwidth
                { "m_MSAA", low ? 1 : 4 },                    // Tinggi: MSAA 4x (tepi halus, murah di GPU tile-based)
                { "m_RenderScale", low ? 0.8f : 1f },
                { "m_UpscalingFilter", 0 },                   // Auto (bilinear)
                { "m_MainLightRenderingMode", 1 },            // Per Pixel
                { "m_MainLightShadowsSupported", !low },
                { "m_MainLightShadowmapResolution", low ? 512 : 2048 },
                { "m_AdditionalLightsRenderingMode", 0 },     // Disabled: game hanya memakai matahari
                { "m_AdditionalLightShadowsSupported", false },
                { "m_ShadowDistance", 30f },
                { "m_ShadowCascadeCount", 1 },
                { "m_SoftShadowsSupported", !low },           // Tinggi: bayangan lembut
                { "m_MixedLightingSupported", false },
                { "m_SupportsLightLayers", false },
                { "m_ReflectionProbeBlending", false },
                { "m_ReflectionProbeBoxProjection", false },
                { "m_SupportsTerrainHoles", false },
                { "m_UseSRPBatcher", true },
                { "m_SupportsDynamicBatching", false },
                { "m_ColorGradingMode", 0 },                  // LDR
                { "m_StoreActionsOptimization", 0 },          // Auto (penting untuk GPU tile-based Android)
                { "m_EnableLODCrossFade", false },
                { "m_GPUResidentDrawerMode", 0 },             // mati: tidak menguntungkan untuk mesh sederhana di mobile
                { "m_UseAdaptivePerformance", false },
            });
        }

        /// <summary>Isi properti serial; nama yang tidak ada di versi URP ini dilewati dan dicatat.</summary>
        static void Configure(UnityEngine.Object target, Dictionary<string, object> values)
        {
            var so = new SerializedObject(target);
            var missing = new List<string>();
            foreach (var kv in values)
            {
                var p = so.FindProperty(kv.Key);
                if (p == null) { missing.Add(kv.Key); continue; }
                switch (p.propertyType)
                {
                    case SerializedPropertyType.Boolean: p.boolValue = Convert.ToBoolean(kv.Value); break;
                    case SerializedPropertyType.Float: p.floatValue = Convert.ToSingle(kv.Value); break;
                    case SerializedPropertyType.Integer: p.intValue = Convert.ToInt32(kv.Value); break;
                    case SerializedPropertyType.Enum: p.intValue = Convert.ToInt32(kv.Value); break;
                    case SerializedPropertyType.ObjectReference: p.objectReferenceValue = kv.Value as UnityEngine.Object; break;
                    default: missing.Add(kv.Key + " (" + p.propertyType + ")"); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            if (missing.Count > 0) Debug.Log("[NusantaraTD] " + target.name + ": properti tidak ada di versi URP ini (dilewati): " + string.Join(", ", missing));
        }

        /// <summary>Semua level Quality memakai pipeline default (aset High); pergantian Tinggi/Rendah dilakukan game lewat Gfx.Use.</summary>
        static void ClearQualityPipelineOverrides()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var levels = so.FindProperty("m_QualitySettings");
            if (levels == null || !levels.isArray) return;
            for (int i = 0; i < levels.arraySize; i++)
            {
                var p = levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline");
                if (p != null) p.objectReferenceValue = null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ ikon, splash, privasi
        const string ArtDir = "Assets/NusantaraTD/Art";

        static Texture2D ArtTex(string file, bool sprite)
        {
            string path = ArtDir + "/" + file;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            bool dirty = false;
            if (sprite && imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Ikon adaptif Android (latar + Gatotkaca, Art/icon_bg.png & icon_fg.png), splash bergaya game
        /// (Art/splash_logo.png di latar gelap), dan analitik/pelaporan bawaan Unity dimatikan
        /// (game tidak mengumpulkan data; sesuai kebijakan privasi & formulir Data safety).
        /// </summary>
        static void ApplyBranding()
        {
#if UNITY_ANDROID
            var bg = ArtTex("icon_bg.png", false);
            var fg = ArtTex("icon_fg.png", false);
            if (bg != null && fg != null)
            {
                var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var ic in icons) ic.SetTextures(bg, fg);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
#endif
            var logoTex = ArtTex("splash_logo.png", true);
            var logo = logoTex != null ? AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/splash_logo.png") : null;
            PlayerSettings.SplashScreen.show = true;
            try { PlayerSettings.SplashScreen.showUnityLogo = false; } catch (Exception) { }
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.11f, 0.063f, 0.047f);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            if (logo != null) PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2.2f, logo) };
            try
            {
                UnityEditor.Analytics.AnalyticsSettings.enabled = false;
                UnityEditor.Analytics.PerformanceReportingSettings.enabled = false;
            }
            catch (Exception) { }
        }

        static UnityEngine.Object FindPostProcessData()
        {
            var t = FindType("UnityEngine.Rendering.Universal.PostProcessData");
            if (t == null) return null;
            var o = AssetDatabase.LoadAssetAtPath("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset", t);
            if (o != null) return o;
            foreach (var guid in AssetDatabase.FindAssets("t:PostProcessData"))
            {
                o = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), t);
                if (o != null) return o;
            }
            return null;
        }

        /// <summary>
        /// Profil post-processing grafis Tinggi (Resources/NTD_PostHigh): gaya TD modern yang hangat & bersinar.
        /// Ditulis lewat refleksi (VolumeProfile.Add + VolumeParameter.value) agar tetap terkompilasi tanpa paket URP.
        /// Dijalankan ulang tiap setup: nilai di sini adalah sumber kebenaran.
        /// </summary>
        static void EnsurePostProfile()
        {
            var profType = FindType("UnityEngine.Rendering.VolumeProfile");
            if (profType == null) return;
            var prof = AssetDatabase.LoadAssetAtPath(PostProfilePath, profType) as ScriptableObject;
            if (prof == null)
            {
                prof = ScriptableObject.CreateInstance(profType);
                prof.name = "NTD_PostHigh";
                AssetDatabase.CreateAsset(prof, PostProfilePath);
            }
            const string U = "UnityEngine.Rendering.Universal.";
            SetVolume(prof, U + "Bloom", new Dictionary<string, object> {
                // ambang tinggi: hanya bahan bercahaya HDR (portal, sihir, mata & aura musuh, garis energi) yang berpendar
                { "threshold", 1.15f }, { "intensity", 0.6f }, { "scatter", 0.62f },
                { "tint", new Color(1f, 0.9f, 0.8f) }, { "highQualityFiltering", false } });
            SetVolume(prof, U + "Tonemapping", new Dictionary<string, object> { { "mode", 2 } });   // ACES (filmic)
            SetVolume(prof, U + "ColorAdjustments", new Dictionary<string, object> {
                { "postExposure", 0.55f }, { "contrast", 4f }, { "saturation", 10f }, { "colorFilter", new Color(1f, 0.98f, 0.96f) } });
            SetVolume(prof, U + "WhiteBalance", new Dictionary<string, object> { { "temperature", 0f } });
            // palet menyatu: bayangan teal-indigo, sorotan amber
            SetVolume(prof, U + "SplitToning", new Dictionary<string, object> {
                { "shadows", new Color(0.38f, 0.44f, 0.6f) }, { "highlights", new Color(0.62f, 0.54f, 0.42f) }, { "balance", -10f } });
            SetVolume(prof, U + "Vignette", new Dictionary<string, object> {
                { "intensity", 0.22f }, { "smoothness", 0.5f }, { "color", new Color(0.05f, 0.06f, 0.12f) } });
            // efek miniatur: bagian jauh (atas layar) sedikit buram; jarak diperbarui PostFx.Focus mengikuti zoom
            SetVolume(prof, U + "DepthOfField", new Dictionary<string, object> {
                { "mode", 1 }, { "gaussianStart", 22f }, { "gaussianEnd", 42f }, { "gaussianMaxRadius", 1.1f }, { "highQualitySampling", false } });
            EditorUtility.SetDirty(prof);
        }

        static void SetVolume(ScriptableObject prof, string typeName, Dictionary<string, object> values)
        {
            var t = FindType(typeName);
            if (t == null) { Debug.Log("[NusantaraTD] Efek " + typeName + " tidak ada di versi URP ini (dilewati)."); return; }
            var list = prof.GetType().GetField("components")?.GetValue(prof) as System.Collections.IList;
            ScriptableObject comp = null;
            if (list != null) foreach (var c in list) if (c != null && c.GetType() == t) { comp = (ScriptableObject)c; break; }
            if (comp == null)
            {
                var add = prof.GetType().GetMethod("Add", new[] { typeof(Type), typeof(bool) });
                if (add == null) return;
                comp = add.Invoke(prof, new object[] { t, false }) as ScriptableObject;
                if (comp == null) return;
                comp.name = t.Name;
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, prof);
            }
            foreach (var kv in values)
            {
                var f = t.GetField(kv.Key, BindingFlags.Public | BindingFlags.Instance);
                var param = f?.GetValue(comp);
                if (param == null) { Debug.Log("[NusantaraTD] " + t.Name + "." + kv.Key + " tidak ada (dilewati)."); continue; }
                var pt = param.GetType();
                var vp = pt.GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
                try
                {
                    object v = kv.Value;
                    if (vp != null && vp.PropertyType.IsEnum) v = Enum.ToObject(vp.PropertyType, Convert.ToInt32(v));
                    else if (vp != null && vp.PropertyType == typeof(float)) v = Convert.ToSingle(v);
                    vp?.SetValue(param, v);
                    pt.GetProperty("overrideState", BindingFlags.Public | BindingFlags.Instance)?.SetValue(param, true);
                }
                catch (Exception e) { Debug.Log("[NusantaraTD] Gagal mengisi " + t.Name + "." + kv.Key + ": " + e.Message); }
            }
            comp.GetType().GetField("active", BindingFlags.Public | BindingFlags.Instance)?.SetValue(comp, true);
            EditorUtility.SetDirty(comp);
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        /// <summary>
        /// Material dasar eksplisit di Resources (dipakai Mat.cs sebagai basis semua warna):
        ///   NTD_LitBase.mat     — URP Simple Lit (Blinn-Phong, termurah yang tetap menerima bayangan & kabut)
        ///   NTD_LitEmissive.mat — sama + keyword _EMISSION (mata musuh, lava, orb dukun)
        /// Material di Resources pasti ikut ter-build beserta varian keyword-nya, jadi efek cahaya tetap menyala di APK/AAB.
        /// Sengaja TIDAK memakai "Always Included Shaders": untuk Lit/Simple Lit itu memaksa Unity mengompilasi semua
        /// kombinasi varian (ribuan) -> build lama & APK membengkak.
        /// </summary>
        static void EnsureLitMaterials()
        {
            Shader shader = null;
            var rp = GraphicsSettings.defaultRenderPipeline;
            if (rp != null)
            {
                shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (shader == null && rp.defaultMaterial != null) shader = rp.defaultMaterial.shader;
            }
            else shader = Shader.Find("Standard");
            if (shader == null) { Debug.LogWarning("[NusantaraTD] Shader dasar tidak ditemukan, material Resources tidak dibuat."); return; }

            WriteMaterial(shader, LitBasePath, false);
            WriteMaterial(shader, LitEmissivePath, true);
            // daun & rumput bergoyang angin (hanya URP; tanpa URP game memakai material biasa)
            var wind = rp != null ? Shader.Find("NusantaraTD/WindLit") : null;
            if (wind != null)
            {
                var wm = AssetDatabase.LoadAssetAtPath<Material>(WindPath);
                if (wm == null || wm.shader != wind)
                {
                    if (wm != null) AssetDatabase.DeleteAsset(WindPath);
                    wm = new Material(wind) { name = "NTD_Wind" };
                    AssetDatabase.CreateAsset(wm, WindPath);
                }
            }
            else if (rp != null) Debug.LogWarning("[NusantaraTD] Shader NusantaraTD/WindLit tidak ditemukan: daun tidak bergoyang.");
            // shader khusus URP: karakter (rim/perisai/terurai), air bergerak, kubah langit, bayangan awan
            if (rp != null)
            {
                EnsureShaderMat(CharPath, "NusantaraTD/CharLit", "NTD_Char");
                EnsureShaderMat(ResourcesDir + "/NTD_Water.mat", "NusantaraTD/Water", "NTD_Water");
                EnsureShaderMat(ResourcesDir + "/NTD_Sky.mat", "NusantaraTD/Sky", "NTD_Sky");
                EnsureShaderMat(ResourcesDir + "/NTD_CloudShadow.mat", "NusantaraTD/CloudShadow", "NTD_CloudShadow");
                EnsureShaderMat(ResourcesDir + "/NTD_Blob.mat", "NusantaraTD/BlobShadow", "NTD_Blob");
                EnsureShaderMat(ResourcesDir + "/NTD_Ground.mat", "NusantaraTD/Ground", "NTD_Ground");
                EnsureShaderMat(ResourcesDir + "/NTD_Static.mat", "NusantaraTD/StaticLit", "NTD_Static");
            }
            // partikel efek & suasana (URP Particles/Unlit, transparan): aditif (cahaya) & alpha (asap, daun, kabut)
            var ps = rp != null ? Shader.Find("Universal Render Pipeline/Particles/Unlit") : null;
            if (ps != null)
            {
                WriteParticleMaterial(ps, ParticleAddPath, true);
                WriteParticleMaterial(ps, ParticleAlphaPath, false);
            }
            foreach (var old in OldKeepers)
                if (File.Exists(old)) AssetDatabase.DeleteAsset(old);
        }

        static void WriteMaterial(Shader shader, string path, bool emission)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader == shader && existing.enableInstancing && existing.IsKeywordEnabled("_EMISSION") == emission) return;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (emission)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white);
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }

        static void WriteParticleMaterial(Shader shader, string path, bool additive)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = m == null || m.shader != shader;
            if (fresh)
            {
                if (m != null) AssetDatabase.DeleteAsset(path);
                m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            }
            // setelan transparan seperti yang dibuat inspector URP (Surface Transparent, Blend Alpha/Additive)
            void F(string n, float v) { if (m.HasProperty(n)) m.SetFloat(n, v); }
            F("_Surface", 1f);
            F("_Blend", additive ? 2f : 0f);
            F("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            F("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            F("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            F("_DstBlendAlpha", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            F("_ZWrite", 0f);
            F("_Cull", 0f);
            F("_ColorMode", 0f);
            F("_SoftParticlesEnabled", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHAMODULATE_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ Google Play Games (cloud save)
        const string GpgsDefine = "NTD_GPGS";

        /// <summary>
        /// Define NTD_GPGS menyalakan GpgsCloudSave. Ditambahkan hanya bila plugin Google Play Games terimpor,
        /// dan dilepas lagi bila plugin dihapus — jadi proyek tidak pernah gagal kompilasi karena plugin tidak ada.
        /// </summary>
        static void EnsureGpgsDefine()
        {
            bool hasPlugin = FindType("GooglePlayGames.PlayGamesPlatform") != null;
#if UNITY_2021_2_OR_NEWER
            string defs = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
#else
            string defs = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
#endif
            var list = new List<string>();
            foreach (var d in defs.Split(';')) if (!string.IsNullOrEmpty(d.Trim()) && d.Trim() != GpgsDefine) list.Add(d.Trim());
            if (hasPlugin) list.Add(GpgsDefine);
            string next = string.Join(";", list);
            if (next == defs) return;
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, next);
#else
            PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, next);
#endif
            Debug.Log("[NusantaraTD] Cloud save Google Play Games " + (hasPlugin ? "AKTIF (define NTD_GPGS)." : "nonaktif: plugin belum terimpor."));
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

        [MenuItem("Nusantara TD/Hapus Data Simpanan (Editor)", priority = 20)]
        public static void ClearSave()
        {
            if (!EditorUtility.DisplayDialog("Nusantara TD", "Hapus semua progres simpanan di Editor?\n(" + Application.persistentDataPath + ")", "Hapus", "Batal")) return;
            string main = Path.Combine(Application.persistentDataPath, NusantaraTD.SaveStore.FileName);
            foreach (var p in new[] { main, main + ".bak", main + ".tmp" }) if (File.Exists(p)) File.Delete(p);
            PlayerPrefs.DeleteAll();
        }

        [MenuItem("Nusantara TD/Buka Folder Simpanan", priority = 21)]
        public static void OpenSaveFolder() { EditorUtility.RevealInFinder(Application.persistentDataPath); }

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
            string ksName = null, ksPass = null, kaName = null, kaPass = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-devBuild") dev = true;
                if (i >= args.Length - 1) continue;
                if (args[i] == "-customBuildPath") path = args[i + 1];
                if (args[i] == "-buildVersion") PlayerSettings.bundleVersion = args[i + 1];
                if (args[i] == "-androidVersionCode" && int.TryParse(args[i + 1], out int vc)) PlayerSettings.Android.bundleVersionCode = vc;
                // tanda tangan rilis (GameCI menulis keystore dari secret lalu meneruskan argumen ini)
                if (args[i] == "-androidKeystoreName") ksName = args[i + 1];
                if (args[i] == "-androidKeystorePass") ksPass = args[i + 1];
                if (args[i] == "-androidKeyaliasName") kaName = args[i + 1];
                if (args[i] == "-androidKeyaliasPass") kaPass = args[i + 1];
            }
            if (!string.IsNullOrEmpty(ksName) && File.Exists(ksName) && !string.IsNullOrEmpty(kaName))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ksName);
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = kaName;
                PlayerSettings.Android.keyaliasPass = kaPass;
                Debug.Log("[NusantaraTD] Build ditandatangani dengan keystore rilis (alias " + kaName + ").");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                if (path.EndsWith(".aab")) Debug.LogWarning("[NusantaraTD] AAB tanpa keystore rilis: hanya bertanda tangan debug, TIDAK bisa diunggah ke Play Store.");
            }

            if (!path.EndsWith(".apk") && !path.EndsWith(".aab")) path = Path.Combine(path, "NusantaraTD.apk");
            bool ok = EnsureAndroidTarget() && Build(path, path.EndsWith(".aab"), dev, out _);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// Player Linux untuk pemotretan QA di CI (lihat ShotRunner dan .github/workflows/visual-shots.yml).
        /// </summary>
        public static void CIShots()
        {
            string path = "build/Shots/NusantaraTD.x86_64";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-customBuildPath") path = args[i + 1];
            if (!path.EndsWith(".x86_64")) path += ".x86_64";
            ApplySettings(false);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });
            bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            Debug.Log("[NusantaraTD] Player pemotretan: " + report.summary.result);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
