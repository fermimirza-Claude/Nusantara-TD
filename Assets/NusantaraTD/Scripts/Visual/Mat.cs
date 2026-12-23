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

        /// <summary>
        /// Emisi HDR yang mempertahankan rona. Warna dikali angka besar membuat ketiga kanal jenuh dan tampil putih polos;
        /// di sini rona dihitung di ruang linear dan kekuatannya dibatasi, sehingga biru tetap biru dan api tetap jingga di bawah bloom.
        /// </summary>
        public static Color Glow(Color c, float glow)
        {
            Color l = c.linear;      // properti [HDR] dibaca shader apa adanya (linear); nilai sRGB di sini membuat warna pucat
            float mx = Mathf.Max(0.05f, l.maxColorComponent);
            Color h = l / mx;
            float k = Mathf.Min(glow, 2.6f) * 0.62f;
            return new Color(h.r * k, h.g * k, h.b * k, 1f);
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
            // albedo non-cahaya dibatasi: putih murni (tembok masjid, rumah adat) jadi krem kapur usang,
            // supaya tidak silau & tidak memicu bloom di bawah cahaya senja/bulan
            if (glow <= 0f)
            {
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                if (l > 0.72f)
                {
                    float a = c.a;
                    c = Color.Lerp(c * (0.72f / l), new Color(0.76f, 0.71f, 0.6f), 0.3f);
                    c.a = a;
                }
            }
            // GPU instancing: musuh/menara/prop yang memakai mesh + material sama digambar dalam satu draw call
            m = new Material(glow > 0f ? GlowBase : Base) { color = c, name = "LP_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
            if (glow > 0f) { m.color = c * 0.45f; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c * 0.45f); }   // cahaya berasal dari emisi, bukan pantulan matahari
            else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (glow > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Glow(c, glow));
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
            if (glow > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Glow(c, glow));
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

        public const string StaticAsset = "NTD_Static";
        static Material staticBase;
        static bool staticTried;

        /// <summary>
        /// Material menara/properti HD: tekstur bake + detail bersama triplanar (shader NusantaraTD/StaticLit,
        /// id bahan di alfa tekstur). Tanpa URP / shader tidak didukung: material bertekstur biasa.
        /// </summary>
        public static Material Static(Texture2D tex, Color tint)
        {
            if (!staticTried)
            {
                staticTried = true;
                var src = Resources.Load<Material>(StaticAsset);
                if (Gfx.Matches(src))
                {
                    staticBase = src;
                    var det = Resources.Load<Texture2D>("GroundTiles/detail_materials");
                    if (det != null) staticBase.SetTexture("_DetailMap", det);
                    else staticBase.SetFloat("_DetailStr", 0f);
                }
            }
            Material m;
            if (staticBase != null)
            {
                m = new Material(staticBase) { enableInstancing = false };
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", tint);
                m.mainTexture = tex;
                return m;
            }
            m = Unique(tint);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            return m;
        }

        public const string CharAsset = "NTD_Char";
        static Material charBase;
        static bool charTried;
        static readonly Dictionary<string, Material> charCache = new Dictionary<string, Material>();
        static readonly Dictionary<Material, Material> dissolveCache = new Dictionary<Material, Material>();

        /// <summary>Lupakan material karakter (dibuat ulang bila perlu); yang masih dipakai renderer tetap hidup.</summary>
        public static void TrimCharacters() { charCache.Clear(); dissolveCache.Clear(); }

        /// <summary>Shader karakter (rim light, emisi, perisai energi, dissolve) tersedia di pipeline aktif.</summary>
        public static bool CharReady
        {
            get
            {
                if (!charTried)
                {
                    charTried = true;
                    var src = Resources.Load<Material>(CharAsset);
                    if (Gfx.Matches(src)) charBase = src;
                }
                return charBase != null;
            }
        }

        /// <summary>
        /// Material karakter: tekstur (atau warna polos) + emisi HDR + warna rim. Di-cache per kombinasi agar
        /// karakter sejenis tetap satu batch. Tanpa shader karakter: null (pemanggil memakai material biasa).
        /// </summary>
        public static Material Char(Texture2D tex, Color tint, Color emission, Color rim, string key)
        {
            if (!CharReady) return null;
            string ck = key + "|" + ColorUtility.ToHtmlStringRGBA(tint) + "|" + ColorUtility.ToHtmlStringRGB(emission) + emission.maxColorComponent.ToString("0.0") + "|" + ColorUtility.ToHtmlStringRGB(rim);
            if (charCache.TryGetValue(ck, out var m) && m != null) return m;
            m = new Material(charBase) { name = "CH_" + key };
            if (tex != null) { m.mainTexture = tex; m.SetTexture("_BaseMap", tex); }
            m.SetColor("_BaseColor", tint);
            m.color = tint;
            m.SetColor("_EmissionColor", emission);
            m.SetColor("_RimColor", rim);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", 0.85f);   // siluet menonjol dari jalur
            m.SetColor("_DissolveColor", rim * 2.2f + new Color(0.3f, 0.3f, 0.3f));
            charCache[ck] = m;
            return m;
        }

        /// <summary>Varian material karakter dengan keyword _DISSOLVE (dipakai sementara selama efek terurai).</summary>
        public static Material Dissolving(Material m)
        {
            if (m == null) return null;
            if (dissolveCache.TryGetValue(m, out var d) && d != null) return d;
            if (!m.HasProperty("_Dissolve")) return dissolveCache[m] = m;
            d = new Material(m) { name = m.name + "_Dissolve" };
            d.EnableKeyword("_DISSOLVE");
            dissolveCache[m] = d;
            return d;
        }

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
