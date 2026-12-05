using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Kulit UI bergaya Nusantara: panel bergradasi dengan bayangan lembut, bingkai emas bergaris ganda
    /// dan ornamen wajik di sudut, tombol bergradasi mengilap dengan bibir bawah (efek 3D) dan bingkai tipis.
    /// Semua tekstur dibuat prosedural sesuai skala layar (sudut tetap tajam di HP resolusi tinggi)
    /// dan digambar sebagai 9-slice lewat GUIStyle (satu panggilan per lapis).
    /// </summary>
    public partial class UI
    {
        GUIStyle skPanel, skFrame, skShadow, skBtn, skBtnFrame;
        Texture2D[] skTex;
        float skinScale = -1f;
        public static readonly Color FrameGold = new Color(0.96f, 0.78f, 0.38f);

        void EnsureSkin()
        {
            float k = Mathf.Clamp(s, 0.75f, 3f);
            if (skPanel != null && Mathf.Abs(k - skinScale) < 0.05f) return;
            if (skTex != null) foreach (var t in skTex) if (t != null) Object.Destroy(t);
            skinScale = k;
            int P(float v) => Mathf.Max(2, Mathf.RoundToInt(v * k));

            // tekstur tinggi: baris tengah (yang direntang 9-slice) memuat seluruh gradasi -> gradasi mulus di semua ukuran
            int pr = P(18), pn = pr * 2 + 8, ph = pr * 2 + 128;
            var panel = Gen(pn, ph, pr, (x, y, n) => Grad(y, n, 1.0f, 0.8f));
            var frame = Frame(pn, pr, P(2.6f), P(7f), P(5.5f));
            int sr = P(24), sn = sr * 2 + 8;
            var shadow = Shadow(sn, sr);
            int br = P(12), bn = br * 2 + 8, bh = br * 2 + 96;
            int lip = P(5);
            var btn = Gen(bn, bh, br, (x, y, n) =>
            {
                float g = Grad(y, n, 0.95f, 0.74f);                      // y = 0 di bawah
                if (y < lip) g *= 0.6f;                                  // bibir bawah lebih gelap (kesan timbul)
                float top = (y - n * 0.55f) / (n * 0.45f);
                if (top > 0f) g += 0.1f * Mathf.Clamp01(1f - top * 0.5f);    // kilap di setengah atas
                return g;
            });
            var bframe = BtnFrame(bn, br, P(1.6f));
            skTex = new[] { panel, frame, shadow, btn, bframe };
            skPanel = Slice(panel, pr + 2);
            skFrame = Slice(frame, pr + 2);
            skShadow = Slice(shadow, sr + 2);
            skBtn = Slice(btn, br + 2);
            skBtnFrame = Slice(bframe, br + 2);
        }

        static GUIStyle Slice(Texture2D t, int b) => new GUIStyle { normal = { background = t }, border = new RectOffset(b, b, b, b) };

        static float Grad(int y, int n, float top, float bottom) => Mathf.Lerp(bottom, top, (y + 0.5f) / n);

        /// <summary>Jarak bertanda ke tepi persegi membulat (negatif = di dalam).</summary>
        static float RoundDist(float x, float y, int n, float r) => RoundDist(x, y, n, n, r);

        static float RoundDist(float x, float y, int nw, int nh, float r)
        {
            float hw = nw * 0.5f, hh = nh * 0.5f;
            float qx = Mathf.Abs(x - hw) - (hw - r - 0.5f), qy = Mathf.Abs(y - hh) - (hh - r - 0.5f);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Texture2D NewTex(int n, string name) =>
            new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = name, hideFlags = HideFlags.DontSave };

        static Texture2D Gen(int nw, int nh, int r, System.Func<int, int, int, float> lum)
        {
            var t = new Texture2D(nw, nh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "UI_Skin", hideFlags = HideFlags.DontSave };
            var px = new Color32[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {
                    float d = RoundDist(x + 0.5f, y + 0.5f, nw, nh, r);
                    float a = Mathf.Clamp01(0.5f - d);
                    float l = Mathf.Clamp01(lum(x, y, nh));
                    px[y * nw + x] = new Color(l, l, l, a);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Bingkai emas: garis tebal di tepi + garis tipis di dalam + wajik kecil di keempat sudut.</summary>
        static Texture2D Frame(int n, int r, int w, int inset, int dia)
        {
            var t = NewTex(n, "UI_Frame");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float d = RoundDist(fx, fy, n, r);
                    float a = 0f, l = 1f;
                    // garis luar (sedikit gelap di tepi paling luar, terang di dalam = kesan timbul)
                    if (d > -w - 1f && d < 0.5f)
                    {
                        float k = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + w + 0.5f);
                        a = Mathf.Max(a, k);
                        l = Mathf.Lerp(0.62f, 1.0f, Mathf.Clamp01(-d / w));
                    }
                    // garis tipis di dalam
                    float dd = RoundDist(fx, fy, n, r) + inset;
                    float k3 = Mathf.Clamp01(1f - Mathf.Abs(dd) * 1.4f) * 0.55f;
                    if (k3 > a) { a = k3; l = 0.9f; }
                    // wajik di sudut
                    float c = inset + dia * 1.1f;
                    foreach (var cx in new[] { c, n - c })
                        foreach (var cy in new[] { c, n - c })
                        {
                            float m = Mathf.Abs(fx - cx) + Mathf.Abs(fy - cy);
                            float kd = Mathf.Clamp01(dia - m + 0.5f);
                            if (kd > 0f) { a = Mathf.Max(a, kd); l = 1f - 0.25f * Mathf.Clamp01(m / dia); }
                        }
                    px[y * n + x] = new Color(l, l * 0.98f, l * 0.94f, a);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Texture2D BtnFrame(int n, int r, int w)
        {
            var t = NewTex(n, "UI_BtnFrame");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = RoundDist(x + 0.5f, y + 0.5f, n, r);
                    float a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + w + 0.5f);
                    float l = Mathf.Lerp(0.55f, 1f, (y + 0.5f) / n);      // atas terang, bawah gelap
                    px[y * n + x] = new Color(l, l, l, a);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Texture2D Shadow(int n, int r)
        {
            var t = NewTex(n, "UI_Shadow");
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = RoundDist(x + 0.5f, y + 0.5f, n, r);
                    float a = Mathf.Clamp01(-d / (r * 0.9f) + 0.15f);
                    a = a * a;
                    px[y * n + x] = new Color(0f, 0f, 0f, a);
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>Gambar satu lapis kulit dengan warna (dikalikan GUI.color).</summary>
        void Skin(GUIStyle st, Rect r, Color c)
        {
            if (!Rep || st == null) return;
            var old = GUI.color;
            GUI.color = new Color(c.r * old.r, c.g * old.g, c.b * old.b, c.a * old.a);
            st.Draw(S(r), false, false, false, false);
            GUI.color = old;
        }
    }
}
