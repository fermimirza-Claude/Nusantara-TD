using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Cache material berwarna. Material dasar diambil dari primitive bawaan Unity,
    /// sehingga otomatis cocok dengan Built-in Render Pipeline maupun URP, dan ikut ter-build ke APK.
    /// </summary>
    public static class Mat
    {
        static Material baseMat;
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();

        static Material Base
        {
            get
            {
                if (baseMat == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    baseMat = new Material(go.GetComponent<MeshRenderer>().sharedMaterial);
                    Object.Destroy(go);
                    if (baseMat.HasProperty("_Glossiness")) baseMat.SetFloat("_Glossiness", 0.08f);
                    if (baseMat.HasProperty("_Smoothness")) baseMat.SetFloat("_Smoothness", 0.08f);
                    if (baseMat.HasProperty("_Metallic")) baseMat.SetFloat("_Metallic", 0f);
                    baseMat.mainTexture = null;
                }
                return baseMat;
            }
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
            m = new Material(Base) { color = c, name = "LP_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * glow);
            }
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

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
