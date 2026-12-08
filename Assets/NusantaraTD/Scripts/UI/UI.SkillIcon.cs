using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Ikon jurus & mantra bergaya pusaka: pelat bundar bergradasi (diwarnai per jurus) dengan bayangan dalam,
    /// cincin logam keemasan, kilap atas, dan glif timbul (petir, perisai, ledakan) berbayang.
    /// Semua tekstur prosedural dibuat sekali (128 px) — tanpa aset tambahan.
    /// Teks damage melayang: garis tepi hitam tebal + animasi "pop" (lihat DrawFloatText).
    /// </summary>
    public partial class UI
    {
        static Texture2D plateFill, plateRim, plateGloss, glyphBolt, glyphShield, glyphBurst;

        static Texture2D NewUiTex(string name)
        {
            return new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }

        static void Finish(Texture2D t, Color32[] px) { t.SetPixels32(px); t.Apply(true, true); }

        /// <summary>Pelat (diwarnai GUI.color): gradasi atas terang -> bawah gelap + bayangan dalam di tepi atas.</summary>
        static void BuildPlates()
        {
            if (plateFill != null) return;
            const int n = 128;
            plateFill = NewUiTex("NTD_PlateFill");
            plateRim = NewUiTex("NTD_PlateRim");
            plateGloss = NewUiTex("NTD_PlateGloss");
            var f = new Color32[n * n]; var r = new Color32[n * n]; var g = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;   // v: +1 = atas
                    float d = Mathf.Sqrt(u * u + v * v);
                    float edgeIn = Mathf.Clamp01((0.84f - d) * 60f);
                    // isi: gradasi vertikal + gelap di pinggir (cekung) + bayangan dalam di sisi atas
                    float lum = Mathf.Lerp(0.55f, 1f, v * 0.5f + 0.5f);
                    lum *= 1f - 0.45f * Mathf.Clamp01((d - 0.55f) / 0.29f);
                    float inner = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.1f) * Mathf.Clamp01(v + 0.4f);
                    lum *= 1f - 0.5f * inner;
                    f[y * n + x] = new Color(lum, lum, lum, edgeIn);
                    // cincin logam: emas-perunggu dengan pantulan atas terang & bawah gelap
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.07f);
                    ring = Mathf.Clamp01(ring * 3f) * Mathf.Clamp01((0.985f - d) * 60f);
                    float sh = 0.55f + 0.45f * Mathf.Clamp01(v * 0.8f + 0.5f) + 0.25f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.Atan2(v, u) - 2.1f)), 6f);
                    var gold = new Color(0.95f * sh, 0.74f * sh, 0.38f * sh, ring);
                    float groove = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.012f) * 0.5f;   // alur tengah cincin
                    gold.r *= 1f - groove; gold.g *= 1f - groove; gold.b *= 1f - groove;
                    r[y * n + x] = gold;
                    // kilap: elips putih lembut di atas
                    float ex = u / 0.55f, ey = (v - 0.42f) / 0.28f;
                    float gl = Mathf.Clamp01(1f - (ex * ex + ey * ey)) * 0.55f * edgeIn;
                    g[y * n + x] = new Color(1f, 1f, 1f, gl * gl);
                }
            Finish(plateFill, f); Finish(plateRim, r); Finish(plateGloss, g);
            glyphBolt = Glyph("NTD_GlyphBolt", new[] { new Vector2(0.12f, 0.78f), new Vector2(-0.3f, 0.02f), new Vector2(-0.02f, 0.02f),
                new Vector2(-0.16f, -0.78f), new Vector2(0.32f, 0.08f), new Vector2(0.04f, 0.08f), new Vector2(0.24f, 0.78f) });
            glyphShield = Glyph("NTD_GlyphShield", new[] { new Vector2(0f, 0.7f), new Vector2(0.52f, 0.5f), new Vector2(0.46f, -0.12f),
                new Vector2(0f, -0.72f), new Vector2(-0.46f, -0.12f), new Vector2(-0.52f, 0.5f) });
            var burst = new Vector2[16];
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f + Mathf.PI / 2f, rr = i % 2 == 0 ? 0.74f : 0.3f;
                burst[i] = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
            }
            glyphBurst = Glyph("NTD_GlyphBurst", burst);
        }

        /// <summary>Glif putih dari poligon (koordinat -1..1, y ke atas), tepi halus 4x supersampling.</summary>
        static Texture2D Glyph(string name, Vector2[] poly)
        {
            const int n = 128;
            var t = NewUiTex(name);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = (x + 0.25f + 0.5f * sx) / n * 2f - 1f, v = (y + 0.25f + 0.5f * sy) / n * 2f - 1f;
                            if (Inside(poly, u, v)) hit++;
                        }
                    px[y * n + x] = new Color(1f, 1f, 1f, hit / 4f);
                }
            Finish(t, px);
            return t;
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        /// <summary>Pelat ikon jurus/mantra: glyph = "bolt" | "shield" | "burst".</summary>
        void SkillPlate(Rect r, string glyph, Color col, bool ready)
        {
            if (!Rep) return;
            BuildPlates();
            Color c = ready ? col : Color.Lerp(col, new Color(0.3f, 0.3f, 0.32f), 0.65f);
            Tex(new Rect(r.x + 2, r.y + 3, r.width, r.height), plateFill, new Color(0, 0, 0, 0.45f));   // bayangan jatuh
            Tex(r, plateFill, c);
            var gt = glyph == "bolt" ? glyphBolt : glyph == "shield" ? glyphShield : glyphBurst;
            var gr = new Rect(r.x + r.width * 0.2f, r.y + r.height * 0.2f, r.width * 0.6f, r.height * 0.6f);
            Tex(new Rect(gr.x + 1.5f, gr.y + 2.5f, gr.width, gr.height), gt, new Color(0, 0, 0, 0.55f));    // glif timbul: bayangan
            Tex(gr, gt, ready ? new Color(1f, 0.95f, 0.8f) : new Color(0.7f, 0.7f, 0.7f));
            Tex(r, plateGloss, Color.white);
            Tex(r, plateRim, ready ? Color.white : new Color(0.7f, 0.7f, 0.7f));
        }

        // ------------------------------------------------------------ teks damage melayang
        static readonly Vector2[] OutlineDirs =
        {
            new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1),
            new Vector2(-1.4f, 0), new Vector2(1.4f, 0), new Vector2(0, -1.4f), new Vector2(0, 1.4f),
        };

        /// <summary>Teks bergaris tepi hitam tebal (8 arah untuk teks penting, 4 arah untuk angka damage).</summary>
        void OutlineLabel(Rect r, string text, int size, Color c, float thick, bool full)
        {
            if (!Rep) return;
            text = Loc.Tr(text);
            var st = Style(size, true, TextAnchor.MiddleCenter, false);
            var sr = S(r);
            float o = thick * s;
            st.normal.textColor = new Color(0.02f, 0.01f, 0.03f, 0.92f * c.a);
            int nDir = full ? 8 : 4;
            for (int i = 0; i < nDir; i++)
                GUI.Label(new Rect(sr.x + OutlineDirs[i].x * o, sr.y + OutlineDirs[i].y * o, sr.width, sr.height), text, st);
            st.normal.textColor = c;
            GUI.Label(sr, text, st);
        }

        /// <summary>Pop: membesar cepat lalu mengecil ke ukuran normal (ease-out-back), memudar di akhir hidup.</summary>
        void DrawFloatText(Fx.FloatText t, Vector2 v)
        {
            float age = t.age;
            float pop = age < 0.14f ? Mathf.LerpUnclamped(1.75f, 1f, EaseOutBack(age / 0.14f)) : 1f;
            var c = t.color; c.a = Mathf.Clamp01(t.life * 2.2f);
            int size = Mathf.Max(MinFont, Mathf.RoundToInt((t.minor ? 19f : 22f) * t.size * pop));
            OutlineLabel(new Rect(v.x - 110, v.y - 18, 220, 36), t.text, size, c, t.minor ? 1.6f : 2.2f, !t.minor);
        }

        static float EaseOutBack(float k)
        {
            k = Mathf.Clamp01(k);
            const float c1 = 1.9f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
        }
    }
}
