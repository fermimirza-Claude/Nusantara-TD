using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Post-processing grafis Tinggi (URP): bloom, tonemapping, warna hangat, vignette, efek miniatur (depth of field).
    /// Profil dibuat editor di Resources/NTD_PostHigh (NusantaraSetup.EnsurePostProfile); renderer grafis Rendah
    /// tidak punya PostProcessData sehingga efek otomatis mati. Semua lewat refleksi: tanpa paket URP semua no-op.
    /// </summary>
    public static class PostFx
    {
        public const string ProfileAsset = "NTD_PostHigh";

        static bool init;
        static Type tVolume, tCamData;
        static Component volume;
        static object dofStart, dofEnd;
        static PropertyInfo dofValue;
        static bool on;

        static Type Find(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }

        static void Set(object o, string member, object v)
        {
            if (o == null) return;
            var t = o.GetType();
            try
            {
                var p = t.GetProperty(member, BindingFlags.Public | BindingFlags.Instance);
                if (p != null && p.CanWrite) { p.SetValue(o, v); return; }
                var f = t.GetField(member, BindingFlags.Public | BindingFlags.Instance);
                if (f != null) f.SetValue(o, v);
            }
            catch (Exception e) { Debug.Log("[NusantaraTD] PostFx " + member + ": " + e.Message); }
        }

        static void Init()
        {
            if (init) return;
            init = true;
            tVolume = Find("UnityEngine.Rendering.Volume");
            tCamData = Find("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
        }

        /// <summary>Nyalakan/matikan post-processing untuk kamera utama.</summary>
        public static void Apply(Camera cam, bool enable)
        {
            if (!Gfx.Srp || cam == null) return;
            Init();
            on = enable;
            if (tCamData != null)
            {
                var cd = cam.GetComponent(tCamData);
                if (cd == null) cd = cam.gameObject.AddComponent(tCamData);
                Set(cd, "renderPostProcessing", enable);
                Set(cd, "dithering", false);
            }
            if (tVolume == null) return;
            if (volume == null && enable)
            {
                var prof = Resources.Load(ProfileAsset);
                if (prof == null) { Debug.Log("[NusantaraTD] Profil post-processing belum ada (jalankan setup)."); return; }
                var go = new GameObject("PostFx");
                UnityEngine.Object.DontDestroyOnLoad(go);
                volume = go.AddComponent(tVolume);
                Set(volume, "isGlobal", true);
                Set(volume, "priority", 1f);
                Set(volume, "sharedProfile", prof);
                FindDof(prof);
            }
            if (volume is Behaviour b) b.enabled = enable;
        }

        static void FindDof(UnityEngine.Object prof)
        {
            var list = prof.GetType().GetField("components", BindingFlags.Public | BindingFlags.Instance)?.GetValue(prof) as IList;
            if (list == null) return;
            foreach (var c in list)
            {
                if (c == null || c.GetType().Name != "DepthOfField") continue;
                dofStart = c.GetType().GetField("gaussianStart")?.GetValue(c);
                dofEnd = c.GetType().GetField("gaussianEnd")?.GetValue(c);
                dofValue = dofStart?.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
            }
        }

        static float lastDist = -1f;
        static bool dofOn = true;

        /// <summary>Efek miniatur (depth of field) bisa dimatikan terpisah (grafis Sedang).</summary>
        public static void SetDof(bool enable)
        {
            dofOn = enable;
            var prof = Resources.Load(ProfileAsset);
            if (prof == null) return;
            var list = prof.GetType().GetField("components", BindingFlags.Public | BindingFlags.Instance)?.GetValue(prof) as IList;
            if (list == null) return;
            foreach (var c in list)
                if (c != null && c.GetType().Name == "DepthOfField")
                    c.GetType().GetField("active", BindingFlags.Public | BindingFlags.Instance)?.SetValue(c, enable);
        }

        /// <summary>Efek miniatur: blur mulai sedikit di belakang titik fokus kamera (bagian atas layar).</summary>
        public static void Focus(float camDist)
        {
            if (!on || !dofOn || dofValue == null || Mathf.Abs(camDist - lastDist) < 0.05f) return;
            lastDist = camDist;
            try
            {
                dofValue.SetValue(dofStart, camDist * 1.12f + 1.5f);
                dofValue.SetValue(dofEnd, camDist * 2.3f + 6f);
            }
            catch (Exception) { dofValue = null; }
        }
    }
}
