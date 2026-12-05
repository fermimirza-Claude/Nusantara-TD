using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Cache material berwarna. Basis material adalah aset eksplisit di Resources yang dibuat skrip editor
    /// (URP Simple Lit, GPU instancing aktif):
    ///   NTD_LitBase      — permukaan biasa
    ///   NTD_LitEmissive  — keyword _EMISSION menyala (mata musuh, lava, orb dukun, api)
    /// Karena keduanya ikut ter-build lewat Resources, varian shader emisi pasti ada di APK/AAB.
    /// Cadangan bila aset belum dibuat/tidak cocok pipeline: material primitive bawaan Unity.
    /// </summary>
    public static class Mat
    {
        public const string BaseAsset = "NTD_LitBase";
        public const string EmissiveAsset = "NTD_LitEmissive";

        static Material baseMat, glowMat;
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();

        static Material Base => baseMat != null ? baseMat : (baseMat = LoadBase(false));
        static Material GlowBase => glowMat != null ? glowMat : (glowMat = LoadBase(true));

        static Material LoadBase(bool glow)
        {
            var src = Resources.Load<Material>(glow ? EmissiveAsset : BaseAsset);
            Material m;
            if (Gfx.Matches(src)) m = new Material(src);
            else
            {
                if (src != null) Debug.LogWarning("[NusantaraTD] " + src.name + " tidak cocok dengan render pipeline aktif, memakai material primitive.");
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                m = new Material(go.GetComponent<MeshRenderer>().sharedMaterial);
                Object.Destroy(go);
                if (glow)
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            m.mainTexture = null;
            m.enableInstancing = true;
            return m;
        }

        static long Key(Color c, float glow)
        {
            Color32 k = c;
            return ((long)k.r << 40) | ((long)k.g << 32) | ((long)k.b << 24) | ((long)k.a << 16) | (long)Mathf.Clamp(Mathf.RoundToInt(glow * 100), 0, 65535);
        }

        public static Material Get(Color c, float glow = 0f)
        {
            long key = Key(c, glow);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            // GPU instancing: musuh/menara/prop yang memakai mesh + material sama digambar dalam satu draw call
            m = new Material(glow > 0f ? GlowBase : Base) { color = c, name = "LP_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (glow > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * glow);
            cache[key] = m;
            return m;
        }

        /// <summary>Material unik (tidak di-cache) — untuk objek yang warnanya dianimasikan.</summary>
        public static Material Unique(Color c, float glow = 0f)
        {
            var m = new Material(Get(c, glow));
            return m;
        }

        public static void SetColor(Material m, Color c, float glow = 0f)
        {
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (glow > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * glow);
        }

        public const string WindAsset = "NTD_Wind";
        static Material windBase;
        static bool windTried;

        /// <summary>
        /// Material bertekstur yang bergoyang angin (shader NusantaraTD/WindLit, bobot dari warna vertex R).
        /// Tanpa URP / shader tidak didukung: material bertekstur biasa (tidak bergoyang).
        /// </summary>
        public static Material Wind(Texture2D tex, Color tint, float strength = 0.07f)
        {
            if (!windTried)
            {
                windTried = true;
                var src = Resources.Load<Material>(WindAsset);
                if (Gfx.Matches(src)) windBase = src;
            }
            Material m;
            if (windBase != null)
            {
                m = new Material(windBase);
                m.SetFloat("_Wind", strength);
            }
            else m = Unique(Color.white);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            SetColor(m, tint);
            return m;
        }

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
