using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// UI berbasis IMGUI yang diskalakan ke resolusi virtual tinggi 720.
    /// Dipilih karena tidak butuh prefab/Canvas dan bekerja di semua versi Unity & sistem input.
    /// Bagian ini berisi helper gambar, gaya teks, dan penanganan input dunia (tap, geser, zoom).
    /// </summary>
    public partial class UI
    {
        readonly Game g;
        public static readonly Color PanelBg = new Color(0.14f, 0.10f, 0.08f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Cream = new Color(1f, 0.95f, 0.85f);
        public static readonly Color Dim = new Color(0.75f, 0.68f, 0.6f);
        public static readonly Color BtnGreen = new Color(0.24f, 0.55f, 0.28f);
        public static readonly Color BtnRed = new Color(0.66f, 0.22f, 0.18f);
        public static readonly Color BtnBrown = new Color(0.45f, 0.29f, 0.17f);
        public static readonly Color BtnBlue = new Color(0.2f, 0.38f, 0.62f);
        public static readonly Color BtnPurple = new Color(0.42f, 0.25f, 0.6f);
        public static readonly Color BtnGrey = new Color(0.3f, 0.28f, 0.27f);

        /// <summary>Batas bawah mutlak teks (pt virtual, tinggi layar 720): hanya dipakai bila kotaknya sempit.</summary>
        public const int MinFont = 16;
        /// <summary>Ukuran teks isi yang dituju: 20 pt x 1,12 (Alegreya Sans) = 12 sp di HP bertinggi 400 dp. Mengecil ke MinFont hanya bila tidak muat.</summary>
        public const int BodyFont = 20;
        /// <summary>Sisi terkecil area sentuh: 48 dp di HP yang sama. Gambar tombol boleh lebih kecil, area ketuknya diperluas (<see cref="TouchRect"/>).</summary>
        const float TouchMin = 87f;
        float s = 1f;          // skala piksel per unit virtual
        Vector2 uiOrigin;     // titik kiri-atas area aman dalam piksel IMGUI
        float W = 1280f;       // lebar virtual
        const float H = 720f;  // tinggi virtual
        readonly List<Rect> blockers = new List<Rect>();
        readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        GUIStyle panelStyle, panelSmallStyle;
        Vector2 mouse;         // posisi mouse dalam unit virtual

        // input dunia
        bool down, dragging, downOnUI;
        Vector2 downPos;
        bool pinching;
        float pinchLast;

        string toast; float toastT;
        bool exitAsk;                 // dialog "keluar dari game?" di menu utama
        // pengukur FPS & penurunan grafis otomatis
        float fpsSmooth = 60f, slowTime;
        const float AutoLowFps = 45f, AutoLowAfter = 6f;

        public UI(Game game) { g = game; }

        // ================================================================== ENTRY
        public void OnGUI()
        {
            var layout = CalculateSafeLayout(Screen.safeArea, Screen.width, Screen.height);
            float ns = layout.scale;
            if (Mathf.Abs(ns - s) > 0.001f) styles.Clear();
            s = ns;
            W = layout.width;
            uiOrigin = layout.origin;
            blockers.Clear();
            backdropDrawn = false;
            if (Rep) { var swap = touchPrev; touchPrev = touchNow; touchNow = swap; touchNow.Clear(); AuditFrame(); }
            if (panelStyle == null)
            {
                panelStyle = new GUIStyle { normal = { background = Icons.Round }, border = new RectOffset(14, 14, 14, 14) };
                panelSmallStyle = new GUIStyle { normal = { background = Icons.RoundSmall }, border = new RectOffset(7, 7, 7, 7) };
            }
            var e = Event.current;
            mouse = ToVirt(e.mousePosition);

            if (StoryOpen) { DrawStory(); ScreenFade(); return; }
            switch (g.screen)
            {
                case GameScreen.Loading: DrawLoading(); break;
                case GameScreen.Menu: DrawMenu(); break;
                case GameScreen.Peta: DrawPeta(); break;
                case GameScreen.Persiapan: DrawPersiapan(); break;
                case GameScreen.Battle: DrawBattle(); break;
                case GameScreen.Pusaka: DrawPusaka(); break;
                case GameScreen.Hero: DrawHeroes(); break;
                case GameScreen.Misi: DrawMisi(); break;
                case GameScreen.Toko: DrawToko(); break;
                case GameScreen.Bestiari: DrawBestiari(); break;
                case GameScreen.Setelan: if (accessPage) DrawAksesibilitas(); else if (PerfTest.Report != null) DrawPerfReport(); else DrawSetelan(); break;
                case GameScreen.Pencapaian: DrawPencapaian(); break;
                case GameScreen.Tantangan: DrawTantangan(); break;
                case GameScreen.Endless: DrawEndless(); break;
            }

            if (exitAsk && g.screen == GameScreen.Menu) DrawExitAsk();
            if (Meta.Data != null && Meta.Data.showFps) DrawFps();

            if (toastT > 0 && !string.IsNullOrEmpty(toast))
            {
                var r = new Rect(W / 2 - 260, H - 230, 520, 50);
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(toastT * 2f));
                Panel(r, new Color(0, 0, 0, 0.75f), false);
                Label(r, toast, 22, Cream, TextAnchor.MiddleCenter, true);
                GUI.color = Color.white;
            }

            ScreenFade();
            DrawExpeditionCard();
            DrawShareCard();
            HandleInput(e);
        }

        public void Update()
        {
            if (toastT > 0) toastT -= Time.unscaledDeltaTime;
            UpdateFps();
            UpdateBattleWorldUI();
            UpdatePinch();
            // tombol Back Android = Escape
            bool back = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            back = Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            back = kb != null && kb.escapeKey.wasPressedThisFrame;
#endif
            if (back) Back();
        }

        public void Toast(string t) { toast = t; toastT = 2f; }

        // ================================================================== HELPERS
        Rect S(Rect r) => new Rect(uiOrigin.x + r.x * s, uiOrigin.y + r.y * s, r.width * s, r.height * s);
        Vector2 ToVirt(Vector2 p) => (p - uiOrigin) / s;

        // Screen.safeArea memakai origin kiri-bawah; IMGUI memakai kiri-atas. Pada
        // layar sempit, pusatkan kanvas 1280x720 di dalam area aman.
        internal static (float scale, float width, Vector2 origin) CalculateSafeLayout(Rect safe, float screenW, float screenH)
        {
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0, 0, screenW, screenH);
            float scale = Mathf.Max(0.01f, Mathf.Min(safe.height / H, safe.width / 1280f));
            float width = safe.width / scale;
            return (scale, width, new Vector2(safe.xMin, screenH - safe.yMax + (safe.height - H * scale) * 0.5f));
        }
        bool Rep => Event.current.type == EventType.Repaint;

        GUIStyle Style(int size, bool bold, TextAnchor a, bool wrap)
        {
            size = Mathf.Max(size, BodyFont);
            return RawStyle(Access.Scale(size), bold, a, wrap);
        }

        GUIStyle RawStyle(int size, bool bold, TextAnchor a, bool wrap)
        {
            int key = size * 1000 + (bold ? 500 : 0) + (int)a * 10 + (wrap ? 1 : 0);
            if (!styles.TryGetValue(key, out var st))
            {
                var font = FontFor(size, bold);
                st = new GUIStyle(GUI.skin.label)
                {
                    // Alegreya Sans berhuruf kecil lebih pendek dari font bawaan: diperbesar sedikit agar setara
                    fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s * (font == null || (bold && size >= TitleFrom) ? 1f : 1.12f))),
                    font = font,
                    fontStyle = bold && font == null ? FontStyle.Bold : FontStyle.Normal,
                    alignment = a,
                    wordWrap = wrap,
                    richText = true,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                styles[key] = st;
            }
            return st;
        }

        /// <summary>Gaya yang muat di kotaknya: teks besar (aksesibilitas) mengecil lagi bila melewati kotak, paling kecil ke ukuran asli.</summary>
        GUIStyle FitStyle(string text, int size, bool bold, TextAnchor a, bool wrap, Rect r)
        {
            int min = Mathf.Max(size, MinFont), big = Access.Scale(Mathf.Max(size, BodyFont));
            var st = RawStyle(big, bold, a, wrap);
            if (big == min) return st;
            fitContent.text = text;
            while (big > min && (wrap ? st.CalcHeight(fitContent, r.width * s) > r.height * s + 2f : st.CalcSize(fitContent).x > r.width * s + 2f))
                st = RawStyle(--big, bold, a, wrap);
            return st;
        }
        readonly GUIContent fitContent = new GUIContent();

        public void InvalidateStyles() { styles.Clear(); }

        void Block(Rect r) { blockers.Add(r); }

        bool OverUI(Vector2 virt)
        {
            foreach (var r in blockers) if (r.Contains(virt)) return true;
            return false;
        }

        void Panel(Rect r, Color c, bool block = true, bool small = false)
        {
            if (block) Block(r);
            if (!Rep) return;
            EnsureSkin();
            if (small && Kit) { KitPanel(r, c, false, true); return; }
            if (small)
            {
                var old = GUI.color;
                GUI.color = new Color(c.r * old.r, c.g * old.g, c.b * old.b, c.a * old.a);
                panelSmallStyle.Draw(S(r), false, false, false, false);
                GUI.color = old;
                return;
            }
            bool big = r.width >= 110f && r.height >= 56f && c.a >= 0.5f;
            if (Kit) { KitPanel(r, c, big && r.height > 78f, false); if (big && r.height > 78f && Ornate) OrnatePanel(r, c, r.width >= 300f && r.height >= 160f); return; }
            if (Ornate && c.a >= 0.45f && r.width >= 60f && r.height >= 40f) { OrnatePanel(r, c, big && r.width >= 300f && r.height >= 160f); return; }
            // bayangan lembut, badan bergradasi, bingkai emas berornamen (panel besar)
            if (big) Skin(skShadow, new Rect(r.x - 8, r.y - 4, r.width + 16, r.height + 18), new Color(1, 1, 1, 0.5f * c.a));
            Skin(skPanel, r, new Color(c.r * 1.12f, c.g * 1.12f, c.b * 1.12f, c.a));
            if (big) Skin(skFrame, r, new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.85f * c.a));
            if (big && r.width >= 300f && r.height >= 160f) PanelDeco(r, c);   // kulit prosedural (tanpa gambar UI)
        }

        void Fill(Rect r, Color c)
        {
            if (!Rep) return;
            var old = GUI.color;
            GUI.color = new Color(c.r * old.r, c.g * old.g, c.b * old.b, c.a * old.a);
            GUI.DrawTexture(S(r), Icons.White);
            GUI.color = old;
        }

        void Tex(Rect r, Texture t, Color c)
        {
            if (!Rep || t == null) return;
            var old = GUI.color;
            GUI.color = new Color(c.r * old.r, c.g * old.g, c.b * old.b, c.a * old.a);
            GUI.DrawTexture(S(r), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        void Icon(Rect r, string key) { Icons.Draw(S(r), key); }

        void Label(Rect r, string text, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false, bool shadow = false, bool wrap = false)
        {
            if (!Rep) return;
            text = Loc.Tr(text);
            var st = FitStyle(text, size, bold, a, wrap, r);
            AuditText(text, st);
            var sr = S(r);
            var old = GUI.color;
            if (shadow)
            {
                st.normal.textColor = new Color(0, 0, 0, 0.75f * c.a);
                GUI.Label(new Rect(sr.x + 2 * s, sr.y + 2 * s, sr.width, sr.height), text, st);
            }
            st.normal.textColor = c;
            GUI.Label(sr, text, st);
            GUI.color = old;
        }

        float TextWidth(string text, int size, bool bold)
        {
            var st = Style(size, bold, TextAnchor.MiddleLeft, false);
            return st.CalcSize(new GUIContent(Loc.Tr(text))).x / s;
        }

        bool Button(Rect r, string text, Color c, int size = 22, bool enabled = true, string icon = null, Texture tex = null, Color? texColor = null)
        {
            Block(r);
            var full = r;
            var sr = S(r);
            bool hot = GUIUtility.hotControl != 0 && sr.Contains(Event.current.mousePosition);
            Color col = enabled ? c : Color.Lerp(c, BtnGrey, 0.7f);
            if (hot && enabled) col = Color.Lerp(col, Color.black, 0.25f);
            // bayangan, badan bergradasi mengilap (ditekan: turun 3 unit), bingkai tipis keemasan
            EnsureSkin();
            float press = hot && enabled ? 3f : 0f;
            var br = new Rect(r.x, r.y + press, r.width, r.height - press);
            bool orn = Ornate && Rep;
            if (Kit) { if (Rep) KitButton(br, c, enabled, hot && enabled, string.IsNullOrEmpty(text) && tex == null); }
            else if (orn) OrnateButton(br, c, enabled, hot && enabled);
            else if (Rep)
            {
                Skin(skShadow, new Rect(r.x - 4, r.y + 2, r.width + 8, r.height + 8), new Color(1, 1, 1, press > 0 ? 0.25f : 0.45f));
                var bc = Color.Lerp(col, Color.white, 0.08f);
                Skin(skBtn, br, new Color(bc.r * 1.25f, bc.g * 1.25f, bc.b * 1.25f, 1f));
                Skin(skBtnFrame, br, enabled ? new Color(1f, 0.88f, 0.6f, 0.75f) : new Color(0.6f, 0.6f, 0.6f, 0.5f));
            }
            if (enabled && !(Kit && br.height >= 100f)) ButtonShine(br, hot);
            r = br;
            float tx = r.x;
            if (icon != null || tex != null)
            {
                float isz = r.height - 12;
                var ir = new Rect(r.x + 8, r.y + 6, isz, isz);
                if (icon != null) Icon(ir, icon);
                if (tex != null) Tex(ir, tex, texColor ?? Color.white);
                tx = r.x + isz + 6;
                if (Kit) KitButtonText(new Rect(tx, r.y, r.xMax - tx - 6, r.height), text, size, enabled);
                else if (Ornate) EngravedLabel(new Rect(tx, r.y, r.xMax - tx - 6, r.height), text, size, enabled);
                else Label(new Rect(tx, r.y, r.xMax - tx - 6, r.height), text, size, enabled ? Cream : Dim, TextAnchor.MiddleCenter, true, true);
            }
            else if (Kit) KitButtonText(r, text, size, enabled);
            else if (Ornate) EngravedLabel(r, text, size, enabled);
            else Label(r, text, size, enabled ? Cream : Dim, TextAnchor.MiddleCenter, true, true);
            bool clicked = GUI.Button(S(TouchRect(full)), GUIContent.none, GUIStyle.none);
            if (clicked && enabled) Sfx.Play("klik", 0.5f);
            return clicked && enabled;
        }

        /// <summary>Area tak terlihat yang bisa ditekan.</summary>
        bool Hit(Rect r)
        {
            Block(r);
            return GUI.Button(S(TouchRect(r)), GUIContent.none, GUIStyle.none);
        }

        // ------------------------------------------------------------------ area sentuh
        List<Rect> touchNow = new List<Rect>(64), touchPrev = new List<Rect>(64);

        /// <summary>
        /// Perluas area ketuk sampai 48 dp tanpa mengubah gambar. Perluasan berhenti di tengah jarak ke tombol lain
        /// (daftar tombol dari gambar layar terakhir), jadi dua area tidak pernah bertumpuk.
        /// </summary>
        Rect TouchRect(Rect r)
        {
            var type = Event.current.type;
            if (type == EventType.Repaint) touchNow.Add(r);
            else if (type != EventType.MouseDown && type != EventType.MouseUp) return r;
#if !(UNITY_STANDALONE || UNITY_EDITOR)
            if (type == EventType.Repaint) return r;
#endif
            return Expand(r);
        }

        Rect Expand(Rect r)
        {
            float gx = Mathf.Max(0f, TouchMin - r.width), gy = Mathf.Max(0f, TouchMin - r.height);
            if (gx <= 0f && gy <= 0f) return r;
            // ruang terbanyak di tiap sisi; sisi yang mepet tepi layar dikompensasi sisi seberangnya
            float left = Mathf.Min(gx, r.x), right = Mathf.Min(gx, W - r.xMax), up = Mathf.Min(gy, r.y), dn = Mathf.Min(gy, H - r.yMax);
            foreach (var o in touchPrev)
            {
                if (o.Overlaps(r)) continue;             // dirinya sendiri / tombol di atas kartu
                bool rowHit = o.yMin < r.yMax + dn && o.yMax > r.yMin - up, colHit = o.xMin < r.xMax && o.xMax > r.xMin;
                if (colHit)
                {
                    if (o.yMin >= r.yMax) dn = Mathf.Min(dn, (o.yMin - r.yMax) * 0.5f);
                    else if (o.yMax <= r.yMin) up = Mathf.Min(up, (r.yMin - o.yMax) * 0.5f);
                }
                else if (rowHit)
                {
                    if (o.xMin >= r.xMax) right = Mathf.Min(right, (o.xMin - r.xMax) * 0.5f);
                    else if (o.xMax <= r.xMin) left = Mathf.Min(left, (r.xMin - o.xMax) * 0.5f);
                }
            }
            Split(gx, ref left, ref right);
            Split(gy, ref up, ref dn);
            return Rect.MinMaxRect(r.xMin - left, r.yMin - up, r.xMax + right, r.yMax + dn);
        }

        /// <summary>Bagi tambahan sama rata ke dua sisi sejauh ruangnya cukup.</summary>
        static void Split(float need, ref float a, ref float b)
        {
            float ma = Mathf.Max(0f, a), mb = Mathf.Max(0f, b);
            a = Mathf.Min(need * 0.5f, ma);
            b = Mathf.Min(need - a, mb);
            a = Mathf.Min(need - b, ma);
        }

        // ------------------------------------------------------------------ audit ukuran (hanya player PC / CI)
#if UNITY_STANDALONE || UNITY_EDITOR
        readonly List<string> auditText = new List<string>();
        List<string> auditLast = new List<string>();
        void AuditFrame() { auditLast = new List<string>(auditText); auditText.Clear(); }
        void AuditText(string text, GUIStyle st)
        {
            float pt = st.fontSize / s;                   // unit virtual; 21,6 = 12 sp
            if (pt < 21.4f && text.Trim().Length > 1) auditText.Add("  teks " + (pt * 400f / 720f).ToString("0.0") + " sp: " + text.Replace("\n", " "));
        }
        /// <summary>Daftar teks di bawah 12 sp dan area sentuh di bawah 48 dp pada layar yang sedang tampil.</summary>
        public string AuditReport()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in auditLast) sb.Append(l).Append('\n');
            foreach (var r in touchPrev)
            {
                var e = Expand(r); float m = Mathf.Min(e.width, e.height);
                if (m < TouchMin - 0.6f) sb.Append("  sentuh ").Append((m * 400f / 720f).ToString("0")).Append(" dp: ").Append(r.ToString("0")).Append('\n');
            }
            return sb.ToString();
        }
#else
        void AuditFrame() { }
        void AuditText(string text, GUIStyle st) { }
#endif

        void Bar(Rect r, float f, Color fg, Color bg)
        {
            if (Kit && r.height >= 9f) { KitBar(r, f, fg, r.height >= 16f); return; }
            if (Ornate && Rep && OrnateBar(r, f, fg)) return;
            Fill(r, bg);
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(f), r.height), fg);
        }

        void Stars(float x, float y, float size, int have, int max, bool skull = false)
        {
            for (int i = 0; i < max; i++)
                Tex(new Rect(x + i * (size + 2), y, size, size), Icons.Star, i < have ? Gold : Kit ? new Color(0.46f, 0.39f, 0.36f, 0.95f) : new Color(0.2f, 0.17f, 0.15f, 0.9f));
            if (skull)
            {
                var r = new Rect(x + max * (size + 2) + 2, y, size, size);
                Tex(r, Icons.Circle, new Color(0.7f, 0.1f, 0.1f));
                Label(r, "N", Mathf.RoundToInt(size * 0.6f), Color.white, TextAnchor.MiddleCenter, true);
            }
        }

        void Coin(float x, float y, float size) => Tex(new Rect(x, y, size, size), Icons.Coin, Gold);
        void KepengIcon(float x, float y, float size) => Tex(new Rect(x, y, size, size), Icons.Kepeng, new Color(0.85f, 0.7f, 0.45f));

        void Shade(float a = 0.6f)
        {
            // panggilan pertama di layar menu = latar gambar; berikutnya (popup) = penggelap biasa
            if (SoftScreen && !backdropDrawn) { Backdrop(); Block(new Rect(0, 0, W, H)); return; }
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, a)); Block(new Rect(0, 0, W, H));
        }

        void Title(string text, float y = 24)
        {
            if (!Rep) return;
            HeaderBand();
            // Sisakan ruang tombol kembali (kiri) dan saldo (kanan).
            var titleRect = new Rect(165, y, Mathf.Max(200f, W - 540f), 60);
            int size = 44;
            while (size > 24 && TextWidth(text, size, true) > titleRect.width - 12) size -= 2;
            if (Kit)
            {
                titleRect.y -= 13f;
                float tw = TextWidth(text, size, true) * 0.5f + 16f, room = Mathf.Min(150f, titleRect.width * 0.5f - tw);
                if (room > 50f) { Divider(titleRect.center.x - tw - room, titleRect.center.y + 2, room); Divider(titleRect.center.x + tw, titleRect.center.y + 2, room); }
                StrokeText(titleRect, Loc.Tr(text), RawStyle(size, true, TextAnchor.MiddleCenter, false), Gold, 1.8f);
                return;
            }
            Label(titleRect, text, size, Gold, TextAnchor.MiddleCenter, true, true);
        }

        bool BackButton() => Kit && icBack != null ? Button(new Rect(20, 10, 166, 60), "Kembali", BtnBrown, 20, true, null, icBack) : Button(new Rect(24, 24, 130, 54), "< Kembali", BtnBrown, 20);

        void Currency(float right, float y)
        {
            if (Kit)
            {
                y = Mathf.Min(y, 14f);
                float cw = 158f, sw = 142f;
                var a = new Rect(right - sw, y, sw, 50); var b = new Rect(a.x - cw - 12, y, cw, 50);
                Pill(b, Icons.Kepeng, new Color(0.95f, 0.78f, 0.45f), Meta.Data.kepeng.ToString("N0"));
                Pill(a, Icons.Star, Gold, Meta.StarsFree + "/" + Meta.StarsEarned);
                return;
            }
            var r = new Rect(right - 330, y, 330, 52);
            Panel(r, new Color(0, 0, 0, 0.55f), false);
            KepengIcon(r.x + 12, r.y + 10, 32);
            Label(new Rect(r.x + 50, r.y, 120, 52), Meta.Data.kepeng.ToString("N0"), 24, Cream, TextAnchor.MiddleLeft, true, true);
            Tex(new Rect(r.x + 180, r.y + 10, 32, 32), Icons.Star, Gold);
            Label(new Rect(r.x + 218, r.y, 110, 52), Meta.StarsFree + "/" + Meta.StarsEarned, 24, Cream, TextAnchor.MiddleLeft, true, true);
        }

        /// <summary>Kapsul sumber daya: ikon besar sedikit keluar dari kapsul + angka.</summary>
        void Pill(Rect r, Texture icon, Color tint, string text)
        {
            Panel(r, new Color(0, 0, 0, 0.5f), false);
            float d = r.height * 0.86f;
            Tex(new Rect(r.x - 3, r.center.y - d / 2 + 2, d, d), icon, new Color(0, 0, 0, 0.5f));
            Tex(new Rect(r.x - 4, r.center.y - d / 2 - 1, d, d), icon, tint);
            Label(new Rect(r.x + d - 2, r.y - 1, r.width - d - 12, r.height), text, 24, Cream, TextAnchor.MiddleCenter, true, true);
        }

        // ================================================================== INPUT DUNIA
        void HandleInput(Event e)
        {
            Vector2 virt = ToVirt(e.mousePosition);
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0) break;
                    down = true; dragging = false;
                    downPos = e.mousePosition;
                    downOnUI = OverUI(virt) || !new Rect(0, 0, W, H).Contains(virt);
                    break;
                case EventType.MouseDrag:
                    if (!down || downOnUI || pinching) break;
                    if (!dragging && (e.mousePosition - downPos).sqrMagnitude > (14f * s) * (14f * s)) dragging = true;
                    if (dragging && g.screen == GameScreen.Battle) g.rig.Pan(new Vector2(e.delta.x, -e.delta.y));
                    break;
                case EventType.MouseUp:
                    if (e.button != 0) break;
                    if (down && !dragging && !downOnUI && !pinching && !OverUI(virt) && new Rect(0, 0, W, H).Contains(virt)) WorldTap(e.mousePosition);
                    down = false; dragging = false;
                    break;
                case EventType.ScrollWheel:
                    if (g.screen == GameScreen.Battle && !OverUI(virt) && new Rect(0, 0, W, H).Contains(virt)) g.rig.Zoom(1f + e.delta.y * 0.04f);
                    break;
            }
        }

        void UpdatePinch()
        {
            if (g.screen != GameScreen.Battle) { pinching = false; return; }
            int n = 0; Vector2 a = Vector2.zero, b = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            n = Input.touchCount;
            if (n >= 2) { a = Input.GetTouch(0).position; b = Input.GetTouch(1).position; }
#elif ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (n == 0) a = t.position.ReadValue(); else if (n == 1) b = t.position.ReadValue();
                    n++;
                }
            }
#endif
            if (n >= 2)
            {
                float d = Vector2.Distance(a, b);
                if (pinching && pinchLast > 1f) g.rig.Zoom(pinchLast / Mathf.Max(1f, d));
                pinching = true; pinchLast = d;
                dragging = true; // jangan dianggap tap
            }
            else if (n < 2) { pinching = false; pinchLast = 0f; }
        }

        /// <summary>
        /// Tombol Back Android (KeyCode.Escape): menutup lapisan teratas dulu (popup, mantra, pilihan, menu jeda),
        /// membuka menu jeda saat bertempur, kembali satu layar di menu, dan bertanya sebelum keluar dari game.
        /// </summary>
        void Back()
        {
            if (StoryOpen) { StoryNext(); return; }
            if (accessPage && g.screen == GameScreen.Setelan) { accessPage = false; return; }
            switch (g.screen)
            {
                case GameScreen.Loading: break;
                case GameScreen.Battle: BattleBack(); break;
                case GameScreen.Menu: exitAsk = !exitAsk; Sfx.Play("klik", 0.5f); break;
                case GameScreen.Persiapan: case GameScreen.Endless: g.Go(GameScreen.Peta); break;
                default: g.Go(GameScreen.Menu); break;
            }
        }

        void DrawExitAsk()
        {
            Shade(0.6f);
            var r = new Rect(W / 2 - 240, H / 2 - 120, 480, 240);
            Panel(r, PanelBg);
            Label(new Rect(r.x, r.y + 24, r.width, 50), "Keluar dari Nusantara TD?", 28, Cream, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x, r.y + 74, r.width, 30), "Progres sudah tersimpan otomatis.", 18, Dim, TextAnchor.MiddleCenter);
            if (Button(new Rect(r.x + 40, r.yMax - 92, 180, 68), "Batal", BtnBrown, 24)) exitAsk = false;
            if (Button(new Rect(r.xMax - 220, r.yMax - 92, 180, 68), "Keluar", BtnRed, 24)) { Meta.Save(); Application.Quit(); }
        }

        // ------------------------------------------------------------------ FPS
        void UpdateFps()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.5f) return; // abaikan jeda besar (loading, kembali dari background)
            fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / dt, 0.05f);
            // Mode Otomatis: turunkan grafis bila FPS di bawah 45 selama 6 detik saat bertempur
            bool fighting = g.screen == GameScreen.Battle && g.battle != null && !g.battle.ended && Time.timeScale > 0f;
            // Otomatis turun bertahap: Tinggi -> Sedang -> Rendah
            if (Meta.Data.graphics == 0 && g.gfxTier < 2 && fighting)
            {
                slowTime = fpsSmooth < AutoLowFps ? slowTime + dt : 0f;
                if (slowTime > AutoLowAfter)
                {
                    g.ApplyGraphics(g.gfxTier + 1);
                    slowTime = 0f;
                    Toast(g.gfxTier == 1 ? "Grafis diturunkan ke Sedang agar lancar" : "Grafis diturunkan ke Rendah agar lancar");
                }
            }
        }

        void DrawFps()
        {
            var r = new Rect(W / 2 - 60, 2, 120, 24);
            Fill(r, new Color(0, 0, 0, 0.5f));
            Color c = fpsSmooth >= 50 ? new Color(0.5f, 1f, 0.5f) : fpsSmooth >= 30 ? Gold : new Color(1f, 0.45f, 0.4f);
            Label(r, Mathf.RoundToInt(fpsSmooth) + " FPS" + (g.gfxTier == 2 ? " (R)" : g.gfxTier == 1 ? " (S)" : ""), 16, c, TextAnchor.MiddleCenter, true);
        }

        void DrawLoading()
        {
            Fill(new Rect(0, 0, W, H), PanelBg);
            Label(new Rect(0, H / 2 - 60, W, 60), "NUSANTARA TD", 48, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(0, H / 2 + 10, W, 40), "Menyiapkan sesajen...", 22, Dim, TextAnchor.MiddleCenter);
        }
    }
}
