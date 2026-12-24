using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Peta Nusantara (pemilihan bab): gambar peta penuh layar (envelope, tak gepeng di rasio apa pun) dengan
    /// penanda bab di atas wilayah masing-masing. Penanda = medali emas berisi makhluk boss khas daerahnya;
    /// bab terbuka berdenyut bercahaya, bab terkunci gelap bergembok emas. Ketuk penanda -> popup ringkas
    /// (nama bab, makhluk gaib, tingkat kesulitan, bintang) dengan tombol MASUK (daftar stage) & BATTLE
    /// (langsung ke stage berikutnya). Tanpa gambar peta: kembali ke tampilan kartu lama.
    /// </summary>
    public partial class UI
    {
        static Texture2D oMap, oLock;
        int mapPopup = -1;          // bab yang popupnya terbuka
        bool mapStages;             // true = daftar 10 stage bab (tampilan kartu), false = peta
        float mapPopupT;

        // posisi penanda bab pada gambar peta (0..1, y dari atas), urutan = DB.Chapters
        static readonly Vector2[] MapPos =
        {
            new Vector2(0.095f, 0.31f),   // Aceh & Sumatra Utara
            new Vector2(0.155f, 0.45f),   // Sumatra Barat, Riau & Jambi
            new Vector2(0.225f, 0.585f),  // Sumsel, Bengkulu, Lampung & Babel
            new Vector2(0.29f, 0.70f),    // Jakarta, Banten & Jawa Barat
            new Vector2(0.355f, 0.725f),  // Jawa Tengah & DIY
            new Vector2(0.41f, 0.72f),    // Jawa Timur & Madura
            new Vector2(0.545f, 0.755f),  // Bali & Nusa Tenggara
            new Vector2(0.43f, 0.43f),    // Kalimantan
            new Vector2(0.565f, 0.55f),   // Sulawesi
            new Vector2(0.865f, 0.60f),   // Maluku & Papua
        };

        static readonly string[] Kesulitan = { "Mudah", "Mudah", "Sedang", "Sedang", "Sedang", "Sulit", "Sulit", "Sulit", "Neraka", "Neraka" };

        static bool MapReady
        {
            get
            {
                if (oMap == null) oMap = Resources.Load<Texture2D>("UI/map_stage_selection");
                return oMap != null && Ornate;
            }
        }

        /// <summary>Gembok emas prosedural.</summary>
        static Texture2D LockTex
        {
            get
            {
                if (oLock != null) return oLock;
                const int n = 64;
                oLock = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (y + 0.5f) / n;   // v = 0 bawah
                        float a = 0f, l = 1f;
                        // badan
                        float bx = Mathf.Abs(u - 0.5f) - 0.3f, by = Mathf.Abs(v - 0.3f) - 0.22f;
                        float body = Mathf.Max(bx, by);
                        if (body < 0.02f) { a = Mathf.Clamp01((0.02f - body) * 60f); l = 0.75f + 0.45f * v; }
                        // gelang
                        float dx = u - 0.5f, dy = v - 0.56f;
                        float rr = Mathf.Sqrt(dx * dx + dy * dy);
                        if (v > 0.5f && Mathf.Abs(rr - 0.2f) < 0.055f) { a = Mathf.Max(a, Mathf.Clamp01((0.055f - Mathf.Abs(rr - 0.2f)) * 40f)); l = 0.9f; }
                        // lubang kunci
                        float kx = u - 0.5f, ky = v - 0.33f;
                        if ((kx * kx + ky * ky < 0.004f) || (Mathf.Abs(kx) < 0.025f && ky < 0f && ky > -0.12f)) l = 0.25f;
                        px[y * n + x] = new Color(1f * l, 0.8f * l, 0.38f * l, a);
                    }
                oLock.SetPixels32(px);
                oLock.Apply(false, true);
                return oLock;
            }
        }

        /// <summary>Persegi layar (piksel) tempat gambar peta digambar: envelope + sedikit zoom bernapas.</summary>
        Rect MapScreenRect()
        {
            float sw = Screen.width, sh = Screen.height, aspect = (float)oMap.width / oMap.height;
            float w = sw, h = sw / aspect;
            if (h < sh) { h = sh; w = sh * aspect; }
            float z = 1.015f + 0.008f * Mathf.Sin(Time.unscaledTime * 0.25f);
            w *= z; h *= z;
            return new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h);
        }

        Vector2 MapToVirt(Rect mr, Vector2 p) => new Vector2((mr.x + p.x * mr.width) / s, (mr.y + p.y * mr.height) / s);

        void DrawPeta()
        {
            if (!MapReady) { DrawPetaKartu(); return; }
            if (mapStages) { DrawPetaKartu(); return; }

            var mr = MapScreenRect();
            if (Rep) GUI.DrawTexture(mr, oMap, ScaleMode.StretchToFill, false);
            if (!Kit) Fill(new Rect(0, 0, W, 96), new Color(0.03f, 0.02f, 0.05f, 0.35f));
            Title("Peta Nusantara", Kit ? 24 : 18);
            if (BackButton()) { if (mapPopup >= 0) mapPopup = -1; else g.Go(GameScreen.Menu); }
            Currency(W - 24, 24);

            int nCh = Mathf.Min(DB.Chapters.Count, MapPos.Length);
            float t = Time.unscaledTime;
            EnsureFxTex();
            for (int c = 0; c < nCh; c++)
            {
                var ch = DB.Chapters[c];
                bool open = ch.firstStage <= Meta.Data.unlockedStage;
                int got = ChapterStars(ch);
                bool done = got >= 30;
                var p = MapToVirt(mr, MapPos[c]);
                float size = Kit ? 74f : 66f;
                float pulse = open && !done ? 1f + 0.08f * Mathf.Sin(t * 3f + c) : 1f;
                float sz = size * pulse;
                var nr = new Rect(p.x - sz / 2, p.y - sz / 2, sz, sz);
                if (open)
                {
                    // cahaya berdenyut di belakang penanda (bab aktif)
                    float gsz = size * (1.9f + 0.25f * Mathf.Sin(t * 3f + c));
                    Tex(new Rect(p.x - gsz / 2, p.y - gsz / 2, gsz, gsz), fxRays, done ? new Color(1f, 0.85f, 0.4f, 0.35f) : new Color(1f, 0.85f, 0.45f, 0.65f));
                }
                // medali emas + makhluk boss khas daerah
                if (Kit) Tex(nr, kOrb, open ? new Color(0.75f, 0.42f, 0.24f) : new Color(0.3f, 0.28f, 0.3f));
                else Tex(nr, oRound != null ? oRound : Icons.Circle, open ? Color.white : new Color(0.45f, 0.43f, 0.42f, 1f));
                var ir = new Rect(nr.x + sz * 0.16f, nr.y + sz * 0.14f, sz * 0.68f, sz * 0.68f);
                if (open) Icon(ir, "e_" + ch.bossId);
                else
                {
                    var old = GUI.color; GUI.color = new Color(0.25f, 0.25f, 0.28f, 1f);
                    Icon(ir, "e_" + ch.bossId);
                    GUI.color = old;
                    Tex(new Rect(p.x - 18, p.y - 14, 36, 36), LockTex, Color.white);
                }
                if (Kit) Tex(nr, kRing, open ? Color.white : new Color(0.6f, 0.56f, 0.55f));
                // nomor bab & bintang
                if (Kit)
                {
                    // pelat nama berselang atas-bawah di Jawa yang rapat agar tidak bertumpuk
                    bool above = c == 4;
                    float tw = TextWidth("Bab " + (c + 1), 16, true), lw = open ? tw + 74 : tw + 32;
                    var lr = new Rect(p.x - lw / 2, above ? p.y - size / 2 - 34 : p.y + size / 2 - 2, lw, 32);
                    Panel(lr, new Color(0, 0, 0, 0.55f), false);
                    if (open)
                    {
                        Label(new Rect(lr.x + 15, lr.y - 1, tw + 2, lr.height), "Bab " + (c + 1), 16, Gold, TextAnchor.MiddleLeft, true, true);
                        Tex(new Rect(lr.xMax - 54, lr.y + 6, 19, 19), Icons.Star, Gold);
                        Label(new Rect(lr.xMax - 34, lr.y - 1, 30, lr.height), got.ToString(), 16, Cream, TextAnchor.MiddleLeft, true, true);
                    }
                    else Label(new Rect(lr.x, lr.y - 1, lr.width, lr.height), "Bab " + (c + 1), 16, Dim, TextAnchor.MiddleCenter, true, true);
                }
                else Label(new Rect(p.x - 70, nr.yMax - 4, 140, 24), "Bab " + (c + 1) + (open ? "  ★" + got : ""), 16, open ? Gold : Dim, TextAnchor.MiddleCenter, true, true);
                if (mapPopup < 0 && Hit(new Rect(p.x - size / 2 - 6, p.y - size / 2 - 6, size + 12, size + 30)))
                {
                    Sfx.Play("klik", 0.6f);
                    mapPopup = c; mapPopupT = 0f;
                }
            }

            // mode tanpa akhir: pojok kanan bawah
            var en = DB.Stages[DB.Stages.Count - 1];
            if (en.endless && mapPopup < 0)
            {
                bool eo = StageUnlocked(en);
                if (Button(new Rect(W - 330, H - 84, 306, 64), eo ? "Malam Satu Suro" : "Tanpa Akhir: tamatkan Bab 1", eo ? BtnRed : BtnGrey, 19, eo))
                { g.selStage = en.index; g.Go(GameScreen.Persiapan); }
            }

            if (mapPopup >= 0 && mapPopup < nCh) DrawChapterPopup(DB.Chapters[mapPopup], MapToVirt(mr, MapPos[mapPopup]));
        }

        int ChapterStars(ChapterDef ch)
        {
            int got = 0;
            for (int i = 0; i < 10 && ch.firstStage + i < DB.Stages.Count; i++) got += Meta.Data.stars[ch.firstStage + i];
            return got;
        }

        void DrawChapterPopup(ChapterDef ch, Vector2 near)
        {
            if (Rep) mapPopupT = Mathf.Min(1f, mapPopupT + Time.unscaledDeltaTime * 6f);
            float e = 1f - Mathf.Pow(1f - mapPopupT, 3f);
            float pw = 620, ph = 540;
            // di sisi penanda yang lapang
            float px = near.x < W * 0.5f ? Mathf.Min(near.x + 70, W - pw - 20) : Mathf.Max(near.x - 70 - pw, 20);
            float py = Mathf.Clamp(near.y - ph / 2, 104, H - ph - 20);
            var r = new Rect(px, py + (1f - e) * 30f, pw, ph);
            Block(new Rect(0, 0, W, H));
            var old = GUI.color; GUI.color = new Color(1, 1, 1, e);
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.97f));
            bool open = ch.firstStage <= Meta.Data.unlockedStage;
            float x = r.x + 40, y = r.y + 34;
            int nsz = 25; while (nsz > 18 && TextWidth(ch.name, nsz, true) > pw - 136) nsz--;   // nama bab panjang mengecil, tidak menabrak tombol tutup
            Label(new Rect(x, y, pw - 130, 36), ch.name, nsz, Gold, TextAnchor.MiddleLeft, true, true);
            if (oClose != null) { if (Hit(new Rect(r.xMax - 82, r.y + 20, 48, 48))) mapPopup = -1; Tex(new Rect(r.xMax - 82, r.y + 20, 48, 48), oClose, Color.white); }
            y += 38;
            Label(new Rect(x, y, pw - 80, 24), ch.region + "  •  " + ch.theme.name, 16, Cream, TextAnchor.MiddleLeft, false, true);
            y += 32;
            // makhluk gaib khas daerah
            var boss = DB.Enemy(ch.bossId);
            Icon(new Rect(x, y, 74, 74), "e_" + ch.bossId);
            Label(new Rect(x + 84, y, pw - 180, 26), "Penguasa: " + boss.name, 19, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleLeft, true, true);
            Label(new Rect(x + 84, y + 26, pw - 170, 78), boss.lore, 20, Cream, TextAnchor.UpperLeft, false, true, true);
            y += 110;
            string kaum = "";
            for (int i = 0; i < ch.pool.Length && i < 5; i++) { var ed = DB.Enemy(ch.pool[i]); if (ed != null) kaum += (kaum.Length > 0 ? ", " : "") + ed.name; }
            Label(new Rect(x, y, pw - 80, 54), "Makhluk gaib: " + kaum, 20, Dim, TextAnchor.UpperLeft, false, true, true);
            y += 60;
            // tingkat kesulitan (tengkorak) & bintang
            int lvl = Mathf.Clamp(ch.index / 2, 0, 4);
            Label(new Rect(x, y, 200, 30), "Kesulitan: " + Kesulitan[Mathf.Clamp(ch.index, 0, Kesulitan.Length - 1)], 18, Gold, TextAnchor.MiddleLeft, true, true);
            for (int i = 0; i < 5; i++)
                Tex(new Rect(x + 206 + i * 26, y + 4, 22, 22), Icons.Circle, i <= lvl ? new Color(0.95f, 0.35f, 0.25f) : new Color(0.25f, 0.2f, 0.18f));
            Tex(new Rect(x + 360, y + 2, 26, 26), Icons.Star, Gold);
            Label(new Rect(x + 390, y, 120, 30), ChapterStars(ch) + "/30", 18, Cream, TextAnchor.MiddleLeft, true, true);
            y += 36;
            Label(new Rect(x, y, pw - 80, 78), ch.intro, 20, Dim, TextAnchor.UpperLeft, false, true, true);

            float by = r.yMax - 92;
            if (open)
            {
                if (Button(new Rect(r.x + 40, by, 220, 64), "MASUK", BtnBrown, 24)) { petaChapter = ch.index; mapStages = true; mapPopup = -1; }
                if (Button(new Rect(r.xMax - 260, by, 220, 64), "BATTLE", BtnRed, 26))
                {
                    // stage berikutnya yang belum berbintang di bab ini (atau stage terakhir yang terbuka)
                    int pick = ch.firstStage;
                    for (int i = 0; i < 10; i++)
                    {
                        int si = ch.firstStage + i;
                        if (si >= DB.Stages.Count || si > Meta.Data.unlockedStage) break;
                        pick = si;
                        if (Meta.Data.stars[si] == 0) break;
                    }
                    g.selStage = pick; mapPopup = -1;
                    g.Go(GameScreen.Persiapan);
                }
            }
            else
            {
                Tex(new Rect(r.x + 40, by + 12, 40, 40), LockTex, Color.white);
                Label(new Rect(r.x + 90, by, pw - 130, 64), "Terkunci — tamatkan bab sebelumnya untuk membuka wilayah ini.", 17, Dim, TextAnchor.MiddleLeft, true, false, true);
            }
            GUI.color = old;
            // ketuk di luar popup: tutup
            if (Event.current.type == EventType.MouseUp && !S(r).Contains(Event.current.mousePosition)) mapPopup = -1;
        }
    }
}
