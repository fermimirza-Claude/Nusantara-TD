using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Kulit UI gen-2 (gambar vektor dari Tools/uikit/skin.py + font OFL): tombol enamel berwarna berbingkai emas,
    /// kartu item, kapsul HUD, pita judul layar, medali jurus dengan sapuan cooldown melingkar, bilah HP tebal,
    /// sakelar nyala/mati, dan latar menu lembut. Badan tombol/kartu abu-abu diwarnai GUI.color; bingkai emas tetap.
    /// Semua fungsi aman dipanggil tanpa gambar (Kit = false): pemanggil memakai kulit lama.
    /// </summary>
    public partial class UI
    {
        static Texture2D kBtn, kBtnRim, kCard, kCardRim, kGlow, kPill, kPanel, kKawung, kHeader, kDivider, kRing, kOrb, kBarBg, kBarRim, kBarFill,
                         kSwitch, kKnob, kPlate, kRadial, kSoft, icPause, icPlay, icPlus, icMinus, icBack, icClose;
        static Font fBody, fBold, fTitle;
        static bool kTried;

        static bool Kit
        {
            get
            {
                if (!kTried)
                {
                    kTried = true;
                    Texture2D L(string n) => Resources.Load<Texture2D>("UI/" + n);
                    kBtn = L("sk_btn_body"); kBtnRim = L("sk_btn_rim"); kCard = L("sk_card_body"); kCardRim = L("sk_card_rim"); kGlow = L("sk_glow");
                    kPill = L("sk_pill"); kPanel = L("sk_panel"); kKawung = L("sk_kawung"); kHeader = L("sk_header"); kDivider = L("sk_divider");
                    kRing = L("sk_ring"); kOrb = L("sk_orb"); kBarBg = L("sk_bar_bg"); kBarRim = L("sk_bar_rim"); kBarFill = L("sk_bar_fill");
                    kSwitch = L("sk_switch"); kKnob = L("sk_knob"); kPlate = L("sk_plate"); kRadial = L("sk_radial"); kSoft = L("bg_menu_soft");
                    icPause = L("sk_ic_pause"); icPlay = L("sk_ic_play"); icPlus = L("sk_ic_plus"); icMinus = L("sk_ic_minus"); icBack = L("sk_ic_back"); icClose = L("sk_ic_close");
                }
                return kBtn != null && kBtnRim != null && kCard != null && kPill != null && kPanel != null;
            }
        }

        // ------------------------------------------------------------ font
        const int TitleFrom = 24;   // teks tebal sebesar ini ke atas memakai huruf judul

        /// <summary>Font sesuai peran: judul (Philosopher), tebal & isi (Alegreya Sans). Null = font bawaan.</summary>
        static Font FontFor(int size, bool bold)
        {
            if (fBody == null)
            {
                fBody = Resources.Load<Font>("Fonts/NTD_Body");
                fBold = Resources.Load<Font>("Fonts/NTD_BodyBold");
                fTitle = Resources.Load<Font>("Fonts/NTD_Title");
            }
            return !bold ? fBody : size >= TitleFrom && fTitle != null ? fTitle : fBold;
        }

        static readonly Color StrokeInk = new Color(0.1f, 0.035f, 0.03f);

        /// <summary>Teks bergaris tepi gelap tipis: terbaca di atas warna apa pun.</summary>
        void StrokeText(Rect r, string text, GUIStyle st, Color c, float w)
        {
            var sr = S(r);
            w *= s;
            st.normal.textColor = new Color(StrokeInk.r, StrokeInk.g, StrokeInk.b, 0.9f * c.a);
            GUI.Label(new Rect(sr.x - w, sr.y - w * 0.4f, sr.width, sr.height), text, st);
            GUI.Label(new Rect(sr.x + w, sr.y - w * 0.4f, sr.width, sr.height), text, st);
            GUI.Label(new Rect(sr.x, sr.y + w * 1.7f, sr.width, sr.height), text, st);
            st.normal.textColor = c;
            GUI.Label(sr, text, st);
        }

        // ------------------------------------------------------------ tombol & kartu
        static Color Tint(Color c, float k, float a = 1f) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), a);

        void KitButton(Rect br, Color col, bool enabled, bool hot, bool empty)
        {
            var sr = S(br);
            bool card = br.height >= (empty ? 80f : 100f);   // tombol tanpa teks yang tinggi = kartu berisi gambar
            float lift = Mathf.Min(1.62f, 1.07f / Mathf.Max(0.05f, Mathf.Max(col.r, Mathf.Max(col.g, col.b))) * (col.maxColorComponent > 0.72f ? 0.85f : 1f));   // warna yang sudah terang tidak memutih
            Color body = enabled ? Tint(col, hot ? lift * 0.8f : lift) : new Color(0.42f, 0.38f, 0.37f);
            Color rim = enabled ? Color.white : new Color(0.58f, 0.52f, 0.48f);
            Skin(skShadow, new Rect(br.x - 4, br.y + 3, br.width + 8, br.height + 8), new Color(1, 1, 1, hot ? 0.25f : 0.5f));
            if (card)
            {
                float ck = 0.62f * s;
                WithColor(body, () => Nine(sr, kCard, 30, 30, 30, 30, ck));
                WithColor(rim, () => Nine(sr, kCardRim, 30, 30, 30, 30, ck));
                return;
            }
            float k = Mathf.Min(br.height, 66f) * s / kBtn.height;
            WithColor(body, () => Nine(sr, kBtn, 58, 52, 58, 52, k));
            WithColor(rim, () => Nine(sr, kBtnRim, 58, 52, 58, 52, k));
        }

        void KitButtonText(Rect r, string text, int size, bool enabled)
        {
            if (!Rep || string.IsNullOrEmpty(text)) return;
            text = Loc.Tr(text);
            float pad = Mathf.Min(r.height * 0.24f, 18f);
            var box = new Rect(r.x + pad, r.y, r.width - pad * 2f, r.height);
            // huruf mengecil bila teks (mis. terjemahan) tidak muat di pelat
            int sz = Access.Scale(Mathf.Max(size, BodyFont));
            fitContent.text = text;
            var st = RawStyle(sz, true, TextAnchor.MiddleCenter, false);
            while (sz > 12 && st.CalcSize(fitContent).x > box.width * s) st = RawStyle(--sz, true, TextAnchor.MiddleCenter, false);
            AuditText(text, st);
            StrokeText(new Rect(r.x, r.y - 1f, r.width, r.height), text, st, enabled ? new Color(1f, 0.97f, 0.88f) : new Color(0.78f, 0.73f, 0.68f), 1.3f);
        }

        /// <summary>Tombol kotak berisi glif (jeda, zoom, kembali).</summary>
        bool IconButton(Rect r, Texture tex, string fallback, Color c, int size = 26)
        {
            if (!Kit || tex == null) return Button(r, fallback, c, size);
            bool hit = Button(r, "", c, size);
            float d = Mathf.Min(r.width, r.height) * 0.56f;
            Tex(new Rect(r.center.x - d / 2, r.center.y - d / 2, d, d), tex, Color.white);
            return hit;
        }

        /// <summary>Pelat gelap memudar di bagian bawah kartu, tempat nama/harga (teks tidak menimpa gambar).</summary>
        void CardPlate(Rect r, float h)
        {
            if (!Kit) return;
            Tex(new Rect(r.x + 5, r.yMax - h - 5, r.width - 10, h), kPlate, Color.white);
        }

        void CardGlow(Rect r, Color c)
        {
            if (!Rep || !Kit) return;
            var sr = S(new Rect(r.x - 11, r.y - 11, r.width + 22, r.height + 22));
            WithColor(c, () => Nine(sr, kGlow, 40, 40, 40, 40, 0.62f * s));
        }

        // ------------------------------------------------------------ panel
        void KitPanel(Rect r, Color c, bool big, bool small)
        {
            var sr = S(r);
            bool hue = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) > 0.27f;                     // panel berwarna = status (aktif, selesai, terpilih)
            if (!small && !big && r.height <= 78f && r.width >= r.height * 1.6f)        // kapsul HUD
            {
                WithColor(new Color(1, 1, 1, Mathf.Clamp01(c.a + 0.42f)), () => Nine(sr, kPill, 36, 0, 36, 0, sr.height / kPill.height));
                return;
            }
            if (small || !big)
            {
                Color body = hue ? Tint(c, 1.75f, Mathf.Clamp01(c.a + 0.1f)) : new Color(0.36f, 0.25f, 0.22f, Mathf.Clamp01(c.a + 0.4f));
                float k = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.0052f, 0.3f, 0.6f) * s;
                WithColor(body, () => Nine(sr, kCard, 30, 30, 30, 30, k));
                WithColor(hue ? Color.white : new Color(0.72f, 0.6f, 0.5f, 0.9f), () => Nine(sr, kCardRim, 30, 30, 30, 30, k));
                return;
            }
            float cs = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.4f, 16f, FrameMax) * s, fk = cs / FrameC;
            Skin(skShadow, new Rect(r.x - 10, r.y - 4, r.width + 20, r.height + 22), new Color(1, 1, 1, 0.7f));
            var pr = new Rect(sr.x + FrameInL * fk * 0.9f, sr.y + FrameInT * fk * 0.9f, sr.width - (FrameInL + FrameInR) * fk * 0.9f, sr.height - (FrameInT + FrameInB) * fk * 0.9f);
            float pa = Mathf.Clamp01(c.a + 0.25f);
            WithColor(new Color(1, 1, 1, pa), () => GUI.DrawTexture(pr, kPanel, ScaleMode.StretchToFill, true));
            float tile = 58f * s;
            WithColor(new Color(1f, 0.8f, 0.5f, 0.06f), () => GUI.DrawTextureWithTexCoords(pr, kKawung, new Rect(0, 0, pr.width / tile, pr.height / tile), true));
        }

        /// <summary>Garis pemisah emas dengan intan di tengah.</summary>
        void Divider(float x, float y, float w)
        {
            if (Kit && kDivider != null) Tex(new Rect(x, y - 5, w, 10), kDivider, Color.white);
            else Fill(new Rect(x, y, w, 2), new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.5f));
        }

        // ------------------------------------------------------------ pita judul & latar layar
        void HeaderBand()
        {
            if (!Rep || !Kit || kHeader == null) return;
            float h = 104f * s + Mathf.Max(0f, uiOrigin.y);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, h), kHeader, ScaleMode.StretchToFill, true);
        }

        bool backdropDrawn;

        /// <summary>Layar menu selain peta & pertempuran memakai latar gambar (kamera 3D boleh berhenti).</summary>
        bool SoftScreen => Kit && kSoft != null && g.screen != GameScreen.Battle && g.screen != GameScreen.Menu && g.screen != GameScreen.Loading
                           && !(g.screen == GameScreen.Peta && MapReady && !mapStages);

        void Backdrop()
        {
            backdropDrawn = true;
            if (!Rep) return;
            float sw = Screen.width, sh = Screen.height, t = Time.unscaledTime, aspect = (float)kSoft.width / kSoft.height;
            float w = sw, h = sw / aspect;
            if (h < sh) { h = sh; w = sh * aspect; }
            float z = 1.08f + 0.02f * Mathf.Sin(t * 0.17f);
            w *= z; h *= z;
            GUI.DrawTexture(new Rect((sw - w) * 0.5f + Mathf.Sin(t * 0.11f) * (w - sw) * 0.35f, (sh - h) * 0.5f, w, h), kSoft, ScaleMode.StretchToFill, false);
            float tile = 120f * s;
            WithColor(new Color(1f, 0.8f, 0.55f, 0.022f), () => GUI.DrawTextureWithTexCoords(new Rect(0, 0, sw, sh), kKawung, new Rect(0, 0, sw / tile, sh / tile), true));
        }

        // ------------------------------------------------------------ bilah
        /// <summary>Bilah HP/kemajuan. rim = berbingkai emas; ghost = sisa HP yang menyusul pelan (0..1).</summary>
        void KitBar(Rect r, float f, Color fg, bool rim, float ghost = 0f)
        {
            if (!Rep) return;
            var sr = S(r);
            float k = sr.height / kBarBg.height;
            WithColor(Color.white, () => Nine(sr, kBarBg, 20, 0, 20, 0, k));
            float pad = rim ? sr.height * 0.2f : Mathf.Max(1f, sr.height * 0.14f);
            var ch = new Rect(sr.x + pad, sr.y + pad, sr.width - pad * 2, sr.height - pad * 2);
            if (ghost > f) WithColor(new Color(1f, 0.85f, 0.6f, 0.75f), () => GUI.DrawTexture(new Rect(ch.x, ch.y, ch.width * Mathf.Clamp01(ghost), ch.height), Icons.White));
            if (f > 0f) WithColor(Tint(fg, 1.25f, fg.a), () => GUI.DrawTexture(new Rect(ch.x, ch.y, ch.width * Mathf.Clamp01(f), ch.height), kBarFill));
            if (rim) WithColor(Color.white, () => Nine(sr, kBarRim, 20, 0, 20, 0, k));
        }

        // ------------------------------------------------------------ medali jurus
        /// <summary>Tombol jurus bundar: bola berwarna, glif, cincin emas, sapuan cooldown melingkar, dan nama di bawahnya.</summary>
        bool SkillMedal(Rect r, string glyph, Color col, bool ready, bool active, float frac, float secs, string name)
        {
            Block(r);
            if (Rep)
            {
                BuildPlates();
                float d = Mathf.Min(r.width, r.height);
                bool hot = GUIUtility.hotControl != 0 && S(r).Contains(Event.current.mousePosition);
                var m = new Rect(r.center.x - d / 2, r.y + (hot ? 2 : 0), d, d);
                if (active || ready)
                {
                    float p = active ? 1f : 0.35f + 0.2f * Mathf.Sin(Time.unscaledTime * 3f);
                    Tex(new Rect(m.x - 12, m.y - 12, d + 24, d + 24), fxRays ?? Icons.Circle, active ? new Color(0.6f, 1f, 0.6f, 0.9f) : new Color(1f, 0.85f, 0.5f, p * 0.6f));
                }
                Tex(new Rect(m.x + 2, m.y + 5, d, d), plateFill, new Color(0, 0, 0, 0.5f));
                Tex(m, kOrb, ready ? Tint(col, 1.3f) : Tint(Color.Lerp(col, new Color(0.3f, 0.3f, 0.32f), 0.55f), 0.9f));
                var gt = glyph == "bolt" ? glyphBolt : glyph == "shield" ? glyphShield : glyphBurst;
                float gs = d * 0.5f;
                var gr = new Rect(m.center.x - gs / 2, m.center.y - gs / 2, gs, gs);
                Tex(new Rect(gr.x + 1.5f, gr.y + 3f, gs, gs), gt, new Color(0, 0, 0, 0.5f));
                Tex(gr, gt, ready ? new Color(1f, 0.97f, 0.86f) : new Color(0.72f, 0.7f, 0.7f));
                if (frac > 0f)
                {
                    int i = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(frac) * 32f) - 1, 0, 31);
                    var rr = S(new Rect(m.x + d * 0.09f, m.y + d * 0.09f, d * 0.82f, d * 0.82f));
                    WithColor(new Color(1, 1, 1, 0.66f), () => Part(rr, kRadial, i % 8 * 128, i / 8 * 128, 128, 128));
                }
                Tex(m, kRing, ready ? Color.white : new Color(0.75f, 0.7f, 0.66f));
                if (frac > 0f && secs > 0f)
                    StrokeText(m, Mathf.CeilToInt(secs).ToString(), RawStyle(Access.Scale(28), true, TextAnchor.MiddleCenter, false), Cream, 1.6f);
                string nm = Loc.Tr(name);
                var nr = new Rect(r.x - 16, m.yMax - 11, r.width + 32, 24);
                int sz = Access.Scale(BodyFont); fitContent.text = nm;
                var st = RawStyle(sz, true, TextAnchor.MiddleCenter, false);
                while (sz > 12 && st.CalcSize(fitContent).x > (r.width + 14) * s) st = RawStyle(--sz, true, TextAnchor.MiddleCenter, false);
                StrokeText(nr, nm, st, ready ? Cream : Dim, 1.3f);
            }
            bool clicked = GUI.Button(S(TouchRect(r)), GUIContent.none, GUIStyle.none);
            if (clicked && ready) Sfx.Play("klik", 0.5f);
            return clicked && ready;
        }

        /// <summary>Hanya untuk ShotRunner: buka keadaan layar tertentu tanpa sentuhan.</summary>
        public void ShotState(string st)
        {
            loginDismissed = true;
            mapPopup = st == "popup" ? 1 : -1; mapStages = st == "stage"; petaChapter = 1;
            showPause = st == "jeda";
            if (g.battle == null) return;
            selTower = st == "menara" && g.battle.towers.Count > 0 ? g.battle.towers[1] : null;
            selSpot = st == "bangun" ? g.battle.level.spots.Find(x => x.tower == null) : null;
            armed = st == "bangun" ? "build_" + DB.Towers[TowerKind.Panah].id : null;
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        public void ShotPremium(bool on) { premiumShop = on; ornamentShop = false; shopSkinPreview = null; }
        public void ShotHero(string id) { heroFocus = id; }
        public void ShotSkin(string id) { premiumShop = true; ornamentShop = false; shopSkinPreview = id == null ? null : Live.Skin(id); }
#endif

        // ------------------------------------------------------------ baris setelan
        /// <summary>Baris setelan dengan sakelar. Mengembalikan true saat diketuk.</summary>
        bool ToggleRow(Rect r, string label, bool on, bool enabled = true)
        {
            if (!Kit) return Button(r, Loc.Tr(label + ": ") + Loc.Tr(on ? "Nyala" : "Mati"), BtnBrown, 18, enabled);
            Block(r);
            Panel(r, new Color(0, 0, 0, 0.4f), false, true);
            float a = enabled ? 1f : 0.45f, sh = 32f, sw = 60f;
            if (Rep)
            {
                float lw = r.width - sw - 46f; string tl = Loc.Tr(label); int sz = Access.Scale(BodyFont); fitContent.text = tl;
                var st = RawStyle(sz, true, TextAnchor.MiddleLeft, false);
                while (sz > 12 && st.CalcSize(fitContent).x > lw * s) st = RawStyle(--sz, true, TextAnchor.MiddleLeft, false);   // label panjang mengecil, tidak tertutup sakelar
                StrokeText(new Rect(r.x + 20, r.y - 1, lw, r.height), tl, st, new Color(Cream.r, Cream.g, Cream.b, a), 1f);
            }
            var t = new Rect(r.xMax - sw - 16, r.center.y - sh / 2, sw, sh);
            Tex(t, kSwitch, on ? new Color(0.45f, 1f, 0.5f, a) : new Color(0.55f, 0.48f, 0.46f, a));
            Tex(new Rect(on ? t.xMax - sh + 1 : t.x - 1, t.y, sh, sh), kKnob, new Color(1, 1, 1, a));
            bool hit = GUI.Button(S(TouchRect(r)), GUIContent.none, GUIStyle.none) && enabled;
            if (hit) Sfx.Play("klik", 0.5f);
            return hit;
        }

        /// <summary>Penggeser 0..1 (volume). Mengembalikan nilai baru; 0 = senyap.</summary>
        float SliderRow(Rect r, string label, float v)
        {
            Block(r);
            Panel(r, new Color(0, 0, 0, 0.4f), false, true);
            Label(new Rect(r.x + 18, r.y + 3, r.width - 90, 28), label, 20, Cream, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(r.xMax - 78, r.y + 3, 62, 28), Mathf.RoundToInt(v * 100f) + "%", 20, v > 0f ? Gold : Dim, TextAnchor.MiddleRight, true, true);
            var t = new Rect(r.x + 30, r.yMax - 24, r.width - 60, 12);
            Bar(t, v, Gold, new Color(0, 0, 0, 0.6f));
            if (Kit) Tex(new Rect(t.x + t.width * v - 14, t.center.y - 14, 28, 28), kKnob, Color.white);
            else Tex(new Rect(t.x + t.width * v - 12, t.center.y - 12, 24, 24), Icons.Circle, Gold);
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (Rep) touchNow.Add(r);
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(ToVirt(e.mousePosition))) { GUIUtility.hotControl = id; e.Use(); }
            else if (GUIUtility.hotControl == id && e.type == EventType.MouseUp) { GUIUtility.hotControl = 0; e.Use(); }
            else if (GUIUtility.hotControl != id || e.type != EventType.MouseDrag) return v;
            else e.Use();
            return Mathf.Round(Mathf.Clamp01((ToVirt(e.mousePosition).x - t.x) / t.width) * 20f) / 20f;   // langkah 5%
        }

        /// <summary>Baris pilihan bernilai (mis. kualitas grafis): label kiri, nilai di pelat kanan.</summary>
        bool ValueRow(Rect r, string label, string value)
        {
            if (!Kit) return Button(r, Loc.Tr(label + ": ") + Loc.Tr(value), BtnBrown, 18);
            Panel(r, new Color(0, 0, 0, 0.4f), false, true);
            Label(new Rect(r.x + 20, r.y, r.width * 0.45f, r.height), label, 19, Cream, TextAnchor.MiddleLeft, true, true);
            return Button(new Rect(r.x + r.width * 0.46f, r.y + 5, r.width * 0.54f - 8, r.height - 10), value, BtnBlue, 18);
        }
    }
}
