using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Kulit UI "pusaka" dari gambar (Resources/UI): bingkai emas berukir dengan inlay biru menyala,
    /// perkamen, mahkota Garuda, permata sisi, tombol pelat emas, bilah kemajuan berbingkai, medali bundar,
    /// spanduk judul & ornamen sudut layar, serta latar layar utama yang "bernapas".
    /// Gambar 9-slice digambar per potong (DrawTextureWithTexCoords) sehingga ukuran sudut bebas di setiap
    /// panel. Bila gambar tidak ada, UI kembali ke kulit prosedural lama.
    /// </summary>
    public partial class UI
    {
        static Texture2D oClose, oFrame, oParch, oCrest, oGemSide, oGemBottom, oButton, oBar, oRound, oBanner, oCorner, oSlot, oMenuBg, oGrad;
        static bool oTried;

        // ukuran sumber (piksel) — lihat Tools/uikit/build.py
        const float FrameC = 122f, FrameInL = 68f, FrameInT = 64f, FrameInR = 70f, FrameInB = 65f, CrestBar = 50f;
        const float BtnCap = 52f, BarCapL = 24f, BarCapR = 25f, BarChT = 21f, BarChB = 21f;

        static bool Ornate
        {
            get
            {
                if (!oTried)
                {
                    oTried = true;
                    Texture2D L(string n) => Resources.Load<Texture2D>("UI/" + n);
                    oFrame = L("ui_frame"); oParch = L("ui_parchment"); oCrest = L("ui_crest"); oGemSide = L("ui_gem_side");
                    oGemBottom = L("ui_gem_bottom"); oButton = L("ui_button"); oBar = L("ui_bar"); oRound = L("ui_round");
                    oBanner = L("ui_banner"); oCorner = L("ui_corner"); oSlot = L("ui_slot"); oClose = L("ui_close"); oMenuBg = L("bg_main_menu");
                }
                return oFrame != null && oButton != null && oParch != null;
            }
        }

        const float FrameMax = 36f;

        /// <summary>Gambar satu bagian tekstur (koordinat piksel sumber, y dari atas) ke persegi layar.</summary>
        static void Part(Rect screen, Texture2D t, float sx, float sy, float sw, float sh, bool flipX = false)
        {
            if (screen.width <= 0.5f || screen.height <= 0.5f) return;
            float W = t.width, H = t.height;
            var uv = new Rect(sx / W, 1f - (sy + sh) / H, sw / W, sh / H);
            if (flipX) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            GUI.DrawTextureWithTexCoords(screen, t, uv, true);
        }

        /// <summary>9-slice manual: batas sumber (piksel) & ukuran batas di layar ditentukan per panggilan.</summary>
        static void Nine(Rect r, Texture2D t, float l, float tp, float rt, float b, float k)
        {
            float W = t.width, H = t.height;
            float L = l * k, T = tp * k, R = rt * k, B = b * k;
            // jaga agar sudut tidak saling tumpang
            float fx = Mathf.Min(1f, r.width / Mathf.Max(1f, L + R)), fy = Mathf.Min(1f, r.height / Mathf.Max(1f, T + B));
            L *= fx; R *= fx; T *= fy; B *= fy;
            // batas dibulatkan ke piksel layar: potongan bersebelahan tidak menyisakan garis hitam setipis rambut
            float x0 = Mathf.Round(r.x), x3 = Mathf.Round(r.xMax), y0 = Mathf.Round(r.y), y3 = Mathf.Round(r.yMax);
            float x1 = Mathf.Round(x0 + L), x2 = fx < 1f ? x1 : Mathf.Round(x3 - R), y1 = Mathf.Round(y0 + T), y2 = fy < 1f ? y1 : Mathf.Round(y3 - B);
            L = x1 - x0; R = x3 - x2; T = y1 - y0; B = y3 - y2;
            float mw = W - l - rt, mh = H - tp - b;
            Part(new Rect(x0, y0, L, T), t, 0, 0, l, tp);
            Part(new Rect(x1, y0, x2 - x1, T), t, l, 0, mw, tp);
            Part(new Rect(x2, y0, R, T), t, W - rt, 0, rt, tp);
            Part(new Rect(x0, y1, L, y2 - y1), t, 0, tp, l, mh);
            Part(new Rect(x1, y1, x2 - x1, y2 - y1), t, l, tp, mw, mh);
            Part(new Rect(x2, y1, R, y2 - y1), t, W - rt, tp, rt, mh);
            Part(new Rect(x0, y2, L, B), t, 0, H - b, l, b);
            Part(new Rect(x1, y2, x2 - x1, B), t, l, H - b, mw, b);
            Part(new Rect(x2, y2, R, B), t, W - rt, H - b, rt, b);
        }

        static void WithColor(Color c, System.Action draw)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r * old.r, c.g * old.g, c.b * old.b, c.a * old.a);
            draw();
            GUI.color = old;
        }

        /// <summary>Panel berbingkai emas berukir di atas perkamen.</summary>
        void OrnatePanel(Rect r, Color c, bool big)
        {
            var sr = S(r);
            float cs = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.4f, 16f, FrameMax) * s;   // ukuran sudut di layar (ramping: ruang isi lebih lega)
            float k = cs / FrameC;                                                    // piksel layar per piksel sumber
            if (big && !Kit) Skin(skShadow, new Rect(r.x - 8, r.y - 4, r.width + 16, r.height + 18), new Color(1, 1, 1, 0.55f * c.a));
            // perkamen: digelapkan sedikit agar teks krem tetap terbaca; panel HUD tembus pandang mengikuti alfa
            float pa = c.a >= 0.9f ? 1f : Mathf.Clamp01(c.a + 0.3f);
            var pr = new Rect(sr.x + FrameInL * k * 0.9f, sr.y + FrameInT * k * 0.9f, sr.width - (FrameInL + FrameInR) * k * 0.9f, sr.height - (FrameInT + FrameInB) * k * 0.9f);
            if (!Kit) WithColor(new Color(0.72f, 0.66f, 0.6f, pa), () => GUI.DrawTexture(pr, oParch, ScaleMode.StretchToFill, true));
            WithColor(new Color(1f, 1f, 1f, Mathf.Max(0.85f, c.a)), () => Nine(sr, oFrame, FrameC, FrameC, FrameC, FrameC, k));
            if (!big) return;
            k = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.4f, 16f, 50f) * s / FrameC;   // ornamen tetap megah walau bingkai ramping
            // ornamen: mahkota Garuda di tengah atas, permata di kedua sisi & tengah bawah
            if (oCrest != null && r.width >= 260f)
                WithColor(Color.white, () => GUI.DrawTexture(new Rect(sr.center.x - oCrest.width * k / 2, sr.y - CrestBar * k - 4f * s, oCrest.width * k, oCrest.height * k), oCrest, ScaleMode.StretchToFill, true));
            if (oGemSide != null && r.height >= 200f)
                WithColor(Color.white, () =>
                {
                    float gw = oGemSide.width * k, gh = oGemSide.height * k;
                    Part(new Rect(sr.x - 14f * k, sr.center.y - gh / 2, gw, gh), oGemSide, 0, 0, oGemSide.width, oGemSide.height);
                    Part(new Rect(sr.xMax - gw + 14f * k, sr.center.y - gh / 2, gw, gh), oGemSide, 0, 0, oGemSide.width, oGemSide.height, true);
                });
            if (oGemBottom != null && r.width >= 260f)
                WithColor(Color.white, () => GUI.DrawTexture(new Rect(sr.center.x - oGemBottom.width * k / 2, sr.yMax - 73f * k, oGemBottom.width * k, oGemBottom.height * k), oGemBottom, ScaleMode.StretchToFill, true));
        }

        /// <summary>Tombol pelat emas berujung permata; warna tombol menjadi rona pelat.</summary>
        void OrnateButton(Rect br, Color col, bool enabled, bool hot)
        {
            var sr = S(br);
            float k = sr.height / oButton.height;
            Skin(skShadow, new Rect(br.x - 4, br.y + 3, br.width + 8, br.height + 8), new Color(1, 1, 1, hot ? 0.25f : 0.45f));
            // rona: emas murni untuk coklat, selain itu campur warna tombol (hijau = zamrud, merah = tembaga, dst.)
            float lum = (col.r + col.g + col.b) / 3f;
            Color tint = Color.Lerp(Color.white, col / Mathf.Max(0.2f, lum) * 0.55f + new Color(0.45f, 0.45f, 0.45f), 0.55f);
            if (!enabled) tint = new Color(0.55f, 0.55f, 0.55f);
            if (hot) tint *= 0.82f;
            tint.a = 1f;
            WithColor(tint, () => Nine(sr, oButton, BtnCap, 0f, BtnCap, 0f, k));
        }

        /// <summary>Warna teks di atas pelat emas: coklat tua terukir dengan sorot terang.</summary>
        static readonly Color EngraveInk = new Color(0.2f, 0.11f, 0.04f), EngraveLight = new Color(1f, 0.93f, 0.7f, 0.55f);

        void EngravedLabel(Rect r, string text, int size, bool enabled)
        {
            if (!Rep) return;
            text = Loc.Tr(text);
            var st = FitStyle(text, size, true, TextAnchor.MiddleCenter, false, new Rect(r.x + 20, r.y, r.width - 40, r.height));
            var sr = S(r);
            st.normal.textColor = enabled ? EngraveLight : new Color(1, 1, 1, 0.25f);
            GUI.Label(new Rect(sr.x, sr.y + 1.5f * s, sr.width, sr.height), text, st);
            st.normal.textColor = enabled ? EngraveInk : new Color(0.25f, 0.22f, 0.2f);
            GUI.Label(sr, text, st);
        }

        /// <summary>Bilah kemajuan berbingkai emas; isi digambar di alur gelapnya.</summary>
        bool OrnateBar(Rect r, float f, Color fg)
        {
            if (oBar == null || r.height < 14f || r.width < 60f) return false;
            var sr = S(r);
            float k = sr.height / oBar.height;
            WithColor(Color.white, () => Nine(sr, oBar, BarCapL, 0f, BarCapR, 0f, k));
            var ch = new Rect(sr.x + (BarCapL - 1f) * k, sr.y + BarChT * k, sr.width - (BarCapL + BarCapR - 2f) * k, sr.height - (BarChT + BarChB) * k);
            var fill = new Rect(ch.x, ch.y, ch.width * Mathf.Clamp01(f), ch.height);
            WithColor(fg, () => GUI.DrawTexture(fill, Icons.White));
            WithColor(new Color(1f, 1f, 1f, 0.25f), () => GUI.DrawTexture(new Rect(fill.x, fill.y, fill.width, fill.height * 0.4f), Icons.White));
            return true;
        }

        // ------------------------------------------------------------ layar utama
        /// <summary>Layar utama tertutup penuh oleh gambar latar (kamera 3D boleh berhenti merender).</summary>
        public bool MenuArtCovers => g != null && ((g.screen == GameScreen.Menu && Ornate && oMenuBg != null && !exitAsk) || SoftScreen);

        /// <summary>Latar layar utama: gambar penuh "envelope" (tak gepeng di rasio apa pun), napas zoom & geser pelan.</summary>
        bool DrawMenuBackground()
        {
            if (!Ornate || oMenuBg == null) return false;
            if (!Rep) return true;
            float t = Time.unscaledTime;
            float sw = Screen.width, sh = Screen.height;
            float aspect = (float)oMenuBg.width / oMenuBg.height;
            // envelope: tutupi layar penuh, sisanya terpotong
            float w = sw, h = sw / aspect;
            if (h < sh) { h = sh; w = sh * aspect; }
            float zoom = 1.06f + 0.025f * Mathf.Sin(t * 0.21f);
            w *= zoom; h *= zoom;
            // geser pelan (parallax lambat) — tetap dalam batas gambar; condong ke kanan agar candi tetap utuh
            float ex = (w - sw) * 0.5f, ey = (h - sh) * 0.5f;
            float px = Mathf.Sin(t * 0.13f) * ex * 0.6f + ex * 0.25f, py = Mathf.Cos(t * 0.17f) * ey * 0.5f;
            var r = new Rect((sw - w) * 0.5f - px, (sh - h) * 0.5f - py, w, h);
            GUI.DrawTexture(r, oMenuBg, ScaleMode.StretchToFill, false);
            // keterbacaan: gelap lembut di sisi kiri (area tombol) dan di bawah
            if (oGrad == null)
            {
                oGrad = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int x = 0; x < 64; x++) { float a = Mathf.Clamp01(1f - x / 40f); oGrad.SetPixel(x, 0, new Color(0.04f, 0.02f, 0.08f, a * a * 0.75f)); }
                oGrad.Apply();
            }
            GUI.DrawTexture(new Rect(0, 0, sw * 0.62f, sh), oGrad, ScaleMode.StretchToFill, true);
            // kunang-kunang: titik cahaya yang melayang naik-turun
            EnsureFxTex();
            for (int i = 0; i < 18; i++)
            {
                float seed = i * 12.9898f;
                float fx = Mathf.Repeat(Mathf.Sin(seed) * 43758.5453f, 1f);
                float fy = Mathf.Repeat(Mathf.Sin(seed * 1.7f) * 24634.6345f, 1f);
                float x = (fx * 0.9f + 0.05f + Mathf.Sin(t * 0.3f + i) * 0.02f) * sw;
                float y = (0.45f + fy * 0.5f + Mathf.Sin(t * 0.5f + i * 2.1f) * 0.03f) * sh;
                float a = 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(t * (0.8f + fx) + i * 3f));
                float d = (4f + fx * 5f) * s;
                WithColor(new Color(1f, 0.86f, 0.45f, a), () => GUI.DrawTexture(new Rect(x - d, y - d, d * 2, d * 2), Icons.Circle, ScaleMode.StretchToFill, true));
            }
            return true;
        }

        /// <summary>Spanduk judul dengan mahkota Garuda (gambar), berayun pelan.</summary>
        bool DrawTitleBanner(Rect r)
        {
            if (!Ornate || oBanner == null) return false;
            if (!Rep) return true;
            float t = Time.unscaledTime;
            var sr = S(r);
            float h = sr.width * oBanner.height / oBanner.width;
            var br = new Rect(sr.x, sr.y + Mathf.Sin(t * 1.2f) * 3f * s, sr.width, h);
            WithColor(Color.white, () => GUI.DrawTexture(br, oBanner, ScaleMode.StretchToFill, true));
            return true;
        }

        /// <summary>Ornamen sudut layar (empat sudut, dicerminkan).</summary>
        void DrawScreenCorners(float size)
        {
            if (!Rep || !Ornate || oCorner == null) return;
            float d = size * s, sw = Screen.width, sh = Screen.height, cw = oCorner.width, chh = oCorner.height;
            WithColor(new Color(1f, 1f, 1f, 0.9f), () =>
            {
                Part(new Rect(6 * s, 6 * s, d, d), oCorner, 0, 0, cw, chh);
                Part(new Rect(sw - d - 6 * s, 6 * s, d, d), oCorner, 0, 0, cw, chh, true);
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(1f, -1f), new Vector2(0, sh - d / 2 - 6 * s));
                Part(new Rect(6 * s, sh - d - 6 * s, d, d), oCorner, 0, 0, cw, chh);
                Part(new Rect(sw - d - 6 * s, sh - d - 6 * s, d, d), oCorner, 0, 0, cw, chh, true);
                GUI.matrix = m;
            });
        }
    }
}
