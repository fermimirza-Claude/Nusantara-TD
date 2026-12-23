using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Lapis "pusaka" pada UI: motif kawung samar di badan panel besar, mahkota ukiran emas di tepi atas panel,
    /// kilau yang menyapu tombol, angka emas/nyawa yang berdenyut saat berubah, transisi pudar antarlayar,
    /// serta efek layar menang (sinar berputar, kelopak berjatuhan, bintang meletup) dan kalah (vinyet merah, abu).
    /// Semua tekstur prosedural, dibuat sekali.
    /// </summary>
    public partial class UI
    {
        static Texture2D fxKawung, fxCrest, fxShine, fxRays, fxPetal, fxVignette;

        static Texture2D FxTex(int w, int h, string name, System.Func<float, float, Color> f, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear, name = name, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static float Petal(float u, float v, float cx, float cy, float ang, float a, float b)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            float px = u - cx, py = v - cy;
            float x = px * ca + py * sa, y = -px * sa + py * ca;
            return Mathf.Clamp01((1f - (x * x) / (a * a) - (y * y) / (b * b)) * 4f);
        }

        static void EnsureFxTex()
        {
            if (fxKawung != null) return;
            // ubin kawung: empat kelopak di tiap sudut sel + titik tengah (garis luar saja, samar)
            fxKawung = FxTex(64, 64, "UI_Kawung", (u, v) =>
            {
                float a = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float ang = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f;
                    float cx = 0.5f + Mathf.Cos(ang) * 0.25f, cy = 0.5f + Mathf.Sin(ang) * 0.25f;
                    float pOut = Petal(u, v, cx, cy, ang, 0.24f, 0.12f), pIn = Petal(u, v, cx, cy, ang, 0.19f, 0.08f);
                    a = Mathf.Max(a, pOut - pIn);
                }
                float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
                a = Mathf.Max(a, Mathf.Clamp01((0.06f - d) * 30f));
                return new Color(1f, 0.92f, 0.7f, a);
            }, TextureWrapMode.Repeat);
            // mahkota ukiran: gunungan kecil dengan sulur di kiri-kanan
            fxCrest = FxTex(160, 56, "UI_Crest", (u, v) =>
            {
                float x = (u - 0.5f) * 2f;               // -1..1
                float gun = Mathf.Clamp01((0.95f - v - Mathf.Abs(x) * 2.2f) * 12f) * Mathf.Clamp01(v * 10f);     // gunungan
                float inner = Mathf.Clamp01((0.72f - v - Mathf.Abs(x) * 2.6f) * 12f) * Mathf.Clamp01((v - 0.18f) * 12f);
                float body = Mathf.Clamp01(gun - inner * 0.65f);
                float gem = Mathf.Clamp01((0.12f - Mathf.Sqrt(x * x * 4f + (v - 0.38f) * (v - 0.38f) * 4f)) * 20f);
                // sulur: busur melengkung ke samping
                float ax = Mathf.Abs(x);
                float curl = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt((ax - 0.5f) * (ax - 0.5f) * 1.2f + (v - 0.05f) * (v - 0.05f) * 6f) - 0.3f) * 18f) * (ax > 0.24f && ax < 0.92f ? 1f : 0f) * Mathf.Clamp01(v * 3f);
                float a = Mathf.Max(body, Mathf.Max(curl, gem));
                float l = gem > 0.5f ? 1.25f : 0.75f + 0.35f * v;
                return new Color(l, l * 0.85f, l * 0.55f, a);
            });
            // kilau tombol: pita diagonal lembut
            fxShine = FxTex(64, 64, "UI_Shine", (u, v) =>
            {
                float d = Mathf.Abs((u - 0.5f) + (v - 0.5f) * 0.6f);
                float a = Mathf.Clamp01(1f - d / 0.18f);
                return new Color(1f, 1f, 1f, a * a * 0.55f);
            });
            // sinar kemenangan: 16 berkas memancar
            fxRays = FxTex(256, 256, "UI_Rays", (u, v) =>
            {
                float x = u * 2f - 1f, y = v * 2f - 1f;
                float d = Mathf.Sqrt(x * x + y * y);
                float ang = Mathf.Atan2(y, x);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 8f)), 6f);
                float a = ray * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 4f) + Mathf.Clamp01(1f - d * 1.6f) * 0.35f;
                return new Color(1f, 0.92f, 0.6f, Mathf.Clamp01(a));
            });
            // kelopak bunga (melati/kenanga)
            fxPetal = FxTex(32, 32, "UI_Petal", (u, v) =>
            {
                float a = Petal(u, v, 0.5f, 0.5f, 0.6f, 0.42f, 0.22f);
                float vein = Mathf.Clamp01(1f - Mathf.Abs((u - 0.5f) * 0.56f - (v - 0.5f) * 0.82f) * 30f) * 0.2f;
                return new Color(1f, 1f - vein, 1f - vein, a);
            });
            // vinyet (tepi gelap)
            fxVignette = FxTex(128, 128, "UI_Vignette", (u, v) =>
            {
                float x = u * 2f - 1f, y = v * 2f - 1f;
                float d = Mathf.Sqrt(x * x * 0.9f + y * y * 1.1f);
                float a = Mathf.Clamp01((d - 0.55f) / 0.65f);
                return new Color(1f, 1f, 1f, a * a);
            });
        }

        /// <summary>Motif kawung samar di badan panel besar + mahkota ukiran di tengah tepi atas.</summary>
        void PanelDeco(Rect r, Color c)
        {
            if (!Rep) return;
            EnsureFxTex();
            var sr = S(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20));
            var old = GUI.color;
            GUI.color = new Color(1f, 0.85f, 0.55f, 0.05f * c.a);
            float tile = 46f * s;
            GUI.DrawTextureWithTexCoords(sr, fxKawung, new Rect(0, 0, sr.width / tile, sr.height / tile), true);
            GUI.color = new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.95f * c.a);
            float cw = Mathf.Min(150f, r.width * 0.4f), ch = cw * 0.35f;
            GUI.DrawTexture(S(new Rect(r.center.x - cw / 2, r.y - ch * 0.62f, cw, ch)), fxCrest, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// <summary>Kilau yang menyapu badan tombol sesekali (fase berbeda per tombol).</summary>
        void ButtonShine(Rect br, bool hot)
        {
            if (!Rep) return;
            EnsureFxTex();
            float phase = Mathf.Repeat(Time.unscaledTime * 0.32f + (br.x * 0.013f + br.y * 0.007f), 1f);
            if (phase > 0.28f && !hot) return;
            // pelat ukir berujung lancip: kilau hanya menyapu bagian dalam pelat, tidak bocor ke sudut kosong
            var sr = S(Ornate ? new Rect(br.x + br.height * 0.3f, br.y + br.height * 0.14f, br.width - br.height * 0.6f, br.height * 0.72f) : br);
            if (sr.width < 8f) return;
            float k = hot ? 0.5f : phase / 0.28f;
            float w = sr.height * 1.6f;
            GUI.BeginClip(sr);
            var old = GUI.color;
            GUI.color = new Color(1f, 0.97f, 0.85f, hot ? 0.35f : 0.8f);
            GUI.DrawTexture(new Rect(Mathf.Lerp(-w, sr.width, k), -sr.height * 0.3f, w, sr.height * 1.6f), fxShine, ScaleMode.StretchToFill, true);
            GUI.color = old;
            GUI.EndClip();
        }

        // ------------------------------------------------------------ angka beranimasi
        class NumAnim { public float shown; public int target; public float pulse; public int dir; }
        readonly Dictionary<string, NumAnim> nums = new Dictionary<string, NumAnim>();

        /// <summary>Angka yang menghitung naik/turun dengan halus dan berdenyut saat berubah.</summary>
        int AnimNum(string key, int value, out float pulse, out int dir)
        {
            if (!nums.TryGetValue(key, out var n)) { n = new NumAnim { shown = value, target = value }; nums[key] = n; }
            if (value != n.target) { n.dir = value > n.target ? 1 : -1; n.target = value; n.pulse = 1f; }
            if (Rep)
            {
                float dt = Time.unscaledDeltaTime;
                n.shown = Mathf.MoveTowards(n.shown, value, Mathf.Max(12f, Mathf.Abs(value - n.shown) * 8f) * dt);
                n.pulse = Mathf.Max(0f, n.pulse - dt * 3f);
            }
            pulse = n.pulse; dir = n.dir;
            return Mathf.RoundToInt(n.shown);
        }

        /// <summary>Label angka HUD dengan denyut skala & kilat warna (hijau naik, merah turun).</summary>
        void NumLabel(string key, Rect r, int value, int size, Color c)
        {
            int v = AnimNum(key, value, out float p, out int dir);
            var col = p > 0f ? Color.Lerp(c, dir > 0 ? new Color(0.7f, 1f, 0.6f) : new Color(1f, 0.45f, 0.4f), p) : c;
            int sz = Mathf.RoundToInt(size * (1f + 0.28f * p * p));
            Label(r, v.ToString(), sz, col, TextAnchor.MiddleLeft, true, true);
        }

        // ------------------------------------------------------------ transisi antarlayar
        GameScreen fxLastScreen = GameScreen.Loading;
        float fxFade;

        /// <summary>Dipanggil di akhir OnGUI: layar baru muncul dari pudar gelap singkat.</summary>
        void ScreenFade()
        {
            if (g.screen != fxLastScreen) { fxLastScreen = g.screen; fxFade = 1f; }
            if (fxFade <= 0f) return;
            if (Rep) fxFade = Mathf.Max(0f, fxFade - Time.unscaledDeltaTime * 4.5f);
            var old = GUI.color;
            GUI.color = new Color(0.05f, 0.03f, 0.02f, fxFade * fxFade * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Icons.White);
            GUI.color = old;
        }

        // ------------------------------------------------------------ layar menang / kalah
        struct PetalP { public float x, y, vx, vy, rot, vr, size; public Color c; }
        readonly List<PetalP> petals = new List<PetalP>();
        float petalT;

        /// <summary>Latar efek menang/kalah (di belakang panel hasil).</summary>
        void EndFxBack(Battle b, Rect panel)
        {
            if (!Rep) return;
            EnsureFxTex();
            float t = endT - EndDelay;
            var old = GUI.color;
            if (b.won || b.stage.endless)
            {
                // sinar berputar di belakang judul
                float sz = 900f * Mathf.Clamp01(t * 2.5f);
                var c = new Vector2(panel.center.x, panel.y + 40);
                var sr = S(new Rect(c.x - sz / 2, c.y - sz / 2, sz, sz));
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(Time.unscaledTime * 12f, sr.center);
                GUI.color = new Color(1f, 0.85f, 0.45f, 0.5f);
                GUI.DrawTexture(sr, fxRays, ScaleMode.StretchToFill, true);
                GUI.matrix = m;
            }
            else
            {
                // vinyet merah berdenyut
                GUI.color = new Color(0.55f, 0.04f, 0.02f, 0.75f + 0.1f * Mathf.Sin(Time.unscaledTime * 2f));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fxVignette, ScaleMode.StretchToFill, true);
            }
            GUI.color = old;
        }

        /// <summary>Kelopak bunga (menang) atau abu (kalah) berjatuhan di depan layar.</summary>
        void EndFxFront(Battle b)
        {
            if (!Rep) return;
            EnsureFxTex();
            float dt = Time.unscaledDeltaTime;
            bool win = b.won || b.stage.endless;
            petalT -= dt;
            int cap = win ? 60 : 40;
            if (petalT <= 0f && petals.Count < cap)
            {
                petalT = win ? 0.06f : 0.1f;
                var c = win
                    ? (Random.value < 0.5f ? new Color(1f, 0.97f, 0.9f) : Random.value < 0.5f ? new Color(1f, 0.75f, 0.82f) : new Color(1f, 0.85f, 0.4f))
                    : new Color(0.35f, 0.32f, 0.3f, 0.8f);
                petals.Add(new PetalP { x = Random.Range(0f, W), y = -30f, vx = Random.Range(-30f, 30f), vy = Random.Range(60f, 130f), rot = Random.Range(0f, 360f), vr = Random.Range(-120f, 120f), size = Random.Range(14f, 26f) * (win ? 1f : 0.6f), c = c });
            }
            var old = GUI.color;
            var mtx = GUI.matrix;
            for (int i = petals.Count - 1; i >= 0; i--)
            {
                var p = petals[i];
                p.x += (p.vx + Mathf.Sin(Time.unscaledTime * 2f + i) * 25f) * dt;
                p.y += p.vy * dt;
                p.rot += p.vr * dt;
                if (p.y > H + 40) { petals.RemoveAt(i); continue; }
                petals[i] = p;
                var sr = S(new Rect(p.x - p.size / 2, p.y - p.size / 2, p.size, p.size));
                GUIUtility.RotateAroundPivot(p.rot, sr.center);
                GUI.color = p.c;
                GUI.DrawTexture(sr, fxPetal, ScaleMode.StretchToFill, true);
                GUI.matrix = mtx;
            }
            GUI.color = old;
        }

        /// <summary>Bintang hasil yang meletup satu per satu (skala melampaui lalu mantap + suara).</summary>
        int fxStarsPlayed;

        void EndStars(Battle b, Rect r, float y, float sz)
        {
            float sx = r.x + r.width / 2 - (3 * sz + 2 * 10) / 2;
            for (int i = 0; i < 3; i++)
            {
                float t0 = EndDelay + 0.45f * i;
                float k = Mathf.Clamp01((endT - t0) / 0.35f);
                bool on = i < b.stars && k > 0f;
                if (on && i >= fxStarsPlayed && Rep) { fxStarsPlayed = i + 1; Sfx.Play("bonang", 0.6f + 0.15f * i); }
                float e = on ? 1f + 0.5f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.3f) : 1f;
                float s2 = sz * e;
                var rr = new Rect(sx + i * (sz + 10) + (sz - s2) / 2, y + (sz - s2) / 2, s2, s2);
                if (on && k < 1f) Tex(new Rect(rr.x - 20, rr.y - 20, rr.width + 40, rr.height + 40), fxRays ?? Icons.Star, new Color(1f, 0.9f, 0.5f, 0.8f * (1f - k)));
                Tex(rr, Icons.Star, on ? Gold : new Color(0.25f, 0.2f, 0.17f));
            }
        }

        void ResetEndFx() { petals.Clear(); fxStarsPlayed = 0; }
    }
}
