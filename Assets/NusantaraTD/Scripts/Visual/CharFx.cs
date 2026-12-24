using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Bahan efek karakter bergaya "mitologi + energi": warna energi per hero/makhluk, warna rim per jenis,
    /// tekstur prosedural (cincin aura bermotif kawung, tebasan, segel jurus), mesh quad, dan material aditif.
    /// Semua dibuat sekali (tanpa aset tambahan). Efek dipasang per karakter oleh <see cref="CharGlow"/>.
    /// </summary>
    public static class CharFx
    {
        /// <summary>Efek mahal (rim light, terurai, perisai energi, partikel orbit). Mati di grafis Rendah.</summary>
        public static bool On { get; private set; } = true;

        static readonly int GlobalId = Shader.PropertyToID("_NTD_CharFx");

        public static void SetEnabled(bool on)
        {
            On = on;
            Shader.SetGlobalFloat(GlobalId, on ? 1f : 0f);
        }

        // warna energi (sama dengan tabel EN di Tools/blender/heroes.py & VEIN di batch.py)
        static readonly Dictionary<string, string> energy = new Dictionary<string, string>
        {
            { "gatotkaca", "#4ad8ff" }, { "srikandi", "#ff5ad0" }, { "pitung", "#ff3a3a" }, { "cutnyak", "#ffd24a" },
            { "hangtuah", "#3affd0" }, { "bundo", "#ffb03a" }, { "pahitlidah", "#b04aff" }, { "siliwangi", "#ffcf3a" },
            { "kabayan", "#7aff5a" }, { "timunmas", "#ffe04a" }, { "diponegoro", "#4aff8a" }, { "gajahmada", "#ff8a2a" },
            { "sakera", "#ff4a4a" }, { "mandalika", "#4ae0ff" }, { "panglimaburung", "#ff9a2a" }, { "tambunbungai", "#ff5a2a" },
            { "sawerigading", "#3a9aff" }, { "pattimura", "#ff3a5a" }, { "biwar", "#5affb0" }, { "barong", "#ffd84a" },
            { "hanoman", "#ffb02a" }, { "candrakirana", "#5affd8" }, { "lembuswana", "#4affd0" },
            { "pendekar1", "#ff6a3a" }, { "pendekar2", "#5a8aff" }, { "pendekar3", "#ffc83a" }, { "milisi", "#c8ff6a" },
            { "kuntilanak", "#7af0ff" }, { "pocong", "#8aff7a" }, { "tuyul", "#ffe04a" }, { "buto_ijo", "#ff8a2a" },
            { "genderuwo", "#ff3a2a" }, { "raja_genderuwo", "#ff2a5a" }, { "leak", "#ff7a2a" }, { "banaspati", "#ff9a2a" },
            { "api_kecil", "#ffb03a" }, { "nyi_blorong", "#ffd03a" }, { "wewe_gombel", "#c86aff" }, { "jenglot", "#ff3a3a" },
            { "babi_ngepet", "#ff5a8a" }, { "buaya_putih", "#5ad8ff" }, { "singa_barong", "#ffb03a" }, { "raja_kuyang", "#ff3a6a" },
            { "calon_arang", "#b04aff" }, { "suanggi", "#6affc8" }, { "begu_ganjang", "#9a7aff" }, { "cindaku", "#ffb02a" },
            { "parakang", "#ff6a4a" }, { "bunian", "#8affd0" }, { "antu_banyu", "#f2ff5a" }, { "aul", "#ffb02a" }, { "kemamang", "#ff7a1a" },
            { "celuluk", "#2ad8ff" }, { "kuyang", "#ff4a2a" }, { "longga", "#ffd23a" }, { "murid_suanggi", "#5affc8" },
        };

        public static Color Energy(string id, Color fallback)
        {
            return id != null && energy.TryGetValue(id, out var h) ? Mat.Hex(h) : fallback;
        }

        public static readonly Color Gold = new Color(1f, 0.78f, 0.36f);
        public static readonly Color Silver = new Color(0.62f, 0.8f, 1f);
        public static readonly Color Blood = new Color(1f, 0.26f, 0.2f);

        /// <summary>Warna rim untuk kunci model HD karakter; null untuk menara/prop.</summary>
        public static Color? RimFor(string key)
        {
            if (key.StartsWith("hero_")) return Gold * 0.95f;
            if (key.StartsWith("unit_")) return Silver * 0.85f;
            if (key.StartsWith("enemy_")) return Blood * 0.9f;
            return null;
        }

        // ------------------------------------------------------------ mesh
        static Mesh quadFlat, quadUp;

        /// <summary>Quad 1x1 berbaring di bidang XZ (untuk cincin aura di tanah).</summary>
        public static Mesh FlatQuad => quadFlat != null ? quadFlat : (quadFlat = Quad(true));

        /// <summary>Quad 1x1 tegak di bidang XY (billboard segel, tebasan).</summary>
        public static Mesh UpQuad => quadUp != null ? quadUp : (quadUp = Quad(false));

        static Mesh Quad(bool flat)
        {
            var m = new Mesh { name = flat ? "NTD_QuadFlat" : "NTD_QuadUp" };
            var v = flat
                ? new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) }
                : new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            m.vertices = v;
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = flat ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };   // tegak: dua sisi
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ tekstur prosedural
        static Texture2D auraTex, slashTex, sealTex;

        static Texture2D NewTex(int w, int h, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = name };

        static float Band(float d, float c, float w) => Mathf.Clamp01(1f - Mathf.Abs(d - c) / w);

        /// <summary>Kelopak kawung: elips pada sudut tertentu.</summary>
        static float Petal(float x, float y, float ang, float dist, float a, float b)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            float px = x - ca * dist, py = y - sa * dist;
            float u = px * ca + py * sa, v = -px * sa + py * ca;
            float e = (u * u) / (a * a) + (v * v) / (b * b);
            return Mathf.Clamp01((1f - e) * 3f);
        }

        /// <summary>Cincin aura: dua lingkar, deretan kelopak kawung, dan garis jam di antaranya.</summary>
        public static Texture2D AuraTex
        {
            get
            {
                if (auraTex != null) return auraTex;
                const int n = 192;
                auraTex = NewTex(n, n, "NTD_Aura");
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(u * u + v * v);
                        float ang = Mathf.Atan2(v, u);
                        float a = Band(d, 0.93f, 0.035f) + 0.7f * Band(d, 0.62f, 0.02f);
                        // 12 kelopak kawung kecil di antara dua lingkar
                        float seg = Mathf.PI * 2f / 12f;
                        float k = Mathf.Round(ang / seg) * seg;
                        float lx = Mathf.Cos(-k) * u - Mathf.Sin(-k) * v, ly = Mathf.Sin(-k) * u + Mathf.Cos(-k) * v;
                        float p = Petal(lx, ly, 0f, 0.78f, 0.1f, 0.05f);
                        a += 0.85f * p * (1f - Mathf.Clamp01(Mathf.Abs(ly) / 0.07f) * 0.3f);
                        // garis jam halus
                        float tick = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 2f) * 48f, 1f) - 0.5f);
                        a += 0.5f * Band(d, 0.69f, 0.03f) * (tick < 0.12f ? 1f : 0f);
                        // pendar dalam yang sangat lembut
                        a += 0.12f * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 1.6f);
                        a = Mathf.Clamp01(a) * Mathf.Clamp01((1f - d) * 20f);
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                auraTex.SetPixels32(px);
                auraTex.Apply(true, true);
                return auraTex;
            }
        }

        /// <summary>Busur tebasan: sabit tipis, terang di tengah, memudar di kedua ujung.</summary>
        public static Texture2D SlashTex
        {
            get
            {
                if (slashTex != null) return slashTex;
                const int w = 128, h = 64;
                slashTex = NewTex(w, h, "NTD_Tebasan");
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h;
                        // dua lingkaran bergeser -> sabit
                        float d1 = Mathf.Sqrt(u * u + (v - 0.05f) * (v - 0.05f) * 4f);
                        float d2 = Mathf.Sqrt(u * u * 1.1f + (v + 0.12f) * (v + 0.12f) * 4f);
                        float a = Mathf.Clamp01((0.98f - d1) * 9f) * Mathf.Clamp01((d2 - 0.9f) * 7f);
                        float ends = Mathf.Clamp01(1f - Mathf.Abs(u) * 1.05f);
                        a *= ends * ends;
                        float core = Mathf.Clamp01((0.98f - d1) * 4f);
                        px[y * w + x] = new Color(1f, 1f, 0.95f + 0.05f * core, a);
                    }
                slashTex.SetPixels32(px);
                slashTex.Apply(true, true);
                return slashTex;
            }
        }

        /// <summary>Segel jurus: lingkar ganda, empat kelopak kawung, belah ketupat di tengah, delapan sinar.</summary>
        public static Texture2D SealTex
        {
            get
            {
                if (sealTex != null) return sealTex;
                const int n = 128;
                sealTex = NewTex(n, n, "NTD_Segel");
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(u * u + v * v);
                        float ang = Mathf.Atan2(v, u);
                        float a = Band(d, 0.9f, 0.04f) + 0.6f * Band(d, 0.78f, 0.025f);
                        for (int i = 0; i < 4; i++)
                            a += Petal(u, v, Mathf.PI * 0.25f + i * Mathf.PI * 0.5f, 0.34f, 0.3f, 0.15f);
                        a += Mathf.Clamp01((0.13f - (Mathf.Abs(u) + Mathf.Abs(v))) * 14f);
                        float ray = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 2f) * 8f + 0.5f, 1f) - 0.5f);
                        a += 0.6f * (ray < 0.04f ? 1f : 0f) * Band(d, 0.84f, 0.12f);
                        a = Mathf.Clamp01(a) * Mathf.Clamp01((1f - d) * 16f);
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                sealTex.SetPixels32(px);
                sealTex.Apply(true, true);
                return sealTex;
            }
        }

        // ------------------------------------------------------------ material aditif
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        /// <summary>Material aditif bertekstur (URP Particles/Unlit). Null bila partikel tidak tersedia.</summary>
        public static Material Additive(Texture2D tex, Color c)
        {
            string k = tex.name + ColorUtility.ToHtmlStringRGBA(c);
            if (mats.TryGetValue(k, out var m) && m != null) return m;
            m = Particles.AdditiveCopy(tex, "FX_" + tex.name);
            if (m == null) return null;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            mats[k] = m;
            return m;
        }
    }
}
