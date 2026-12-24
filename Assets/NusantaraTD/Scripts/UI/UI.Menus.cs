using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Layar menu: utama, peta stage, persiapan, Pusaka, hero, misi, toko, bestiari, setelan.</summary>
    public partial class UI
    {
        int bestiSel;
        bool elementBook, masteryBook, legendaryBook;
        int elementTower, elementPage;
        ElementRecipe elementPreview; int previewBranch=1;
        static string ElementName(TowerElement e)
        {
            switch(e)
            {
                case TowerElement.Fire:return Loc.En?"Fire":"Api";
                case TowerElement.Water:return Loc.En?"Water":"Air";
                case TowerElement.Earth:return Loc.En?"Earth":"Tanah";
                case TowerElement.Wind:return Loc.En?"Wind":"Angin";
                case TowerElement.Thunder:return Loc.En?"Thunder":"Petir";
                case TowerElement.Ice:return Loc.En?"Ice":"Es";
                case TowerElement.Light:return Loc.En?"Light":"Cahaya";
                case TowerElement.Dark:return Loc.En?"Dark":"Kegelapan";
                default:return "";
            }
        }
        int resetConfirm;

        // =================================================================== MENU UTAMA
        sealed class MenuItem
        {
            public string name; public GameScreen screen; public int need; public Color color;
            public string Key => "NTD_Menu_" + screen;
        }

        /// <summary>Tombol menu & jumlah stage yang harus dimenangkan agar muncul.</summary>
        static readonly MenuItem[] MenuItems =
        {
            new MenuItem { name = "Hero", screen = GameScreen.Hero, need = 0, color = BtnBlue },
            new MenuItem { name = "Setelan", screen = GameScreen.Setelan, need = 0, color = BtnGrey },
            new MenuItem { name = "Pusaka", screen = GameScreen.Pusaka, need = 1, color = BtnPurple },
            new MenuItem { name = "Bestiari", screen = GameScreen.Bestiari, need = 1, color = BtnBrown },
            new MenuItem { name = "Misi Harian", screen = GameScreen.Misi, need = 2, color = BtnGreen },
            new MenuItem { name = "Toko", screen = GameScreen.Toko, need = 3, color = BtnBrown },
            new MenuItem { name = "Pencapaian", screen = GameScreen.Pencapaian, need = 3, color = BtnPurple },
            new MenuItem { name = "Tantangan", screen = GameScreen.Tantangan, need = 5, color = BtnRed },
        };

        /// <summary>Lencana BARU! hanya untuk menu yang baru saja terbuka (pemain lama tidak melihatnya).</summary>
        static bool MenuIsNew(MenuItem m) =>
            m.need > 0 && Meta.Data.unlockedStage <= m.need + 3 && PlayerPrefs.GetInt(m.Key, 0) == 0;

        static void MarkMenuSeen(MenuItem m) { if (MenuIsNew(m)) PlayerPrefs.SetInt(m.Key, 1); }

        void DrawMenu()
        {
            float t = Time.unscaledTime;
            if (!resumeLater && BattleSave.Pending != null) { DrawMenuBackground(); DrawResumePopup(); return; }   // pertempuran yang terputus didahulukan
            if (LoginPopupOpen) { DrawMenuBackground(); DrawLoginPopup(); return; }   // hadiah masuk harian dulu
            bool art = DrawMenuBackground();   // latar candi pusaka (gambar), judul & tombol di sisi kiri
            if (!art) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.15f));
            if (art) DrawScreenCorners(110f);
            if (DrawTitleBanner(new Rect(36, 18, 440, 190)))
                Label(new Rect(68, 214, 560, 34), "Lawan makhluk gaib, lindungi desa-desa Nusantara!", 20, Cream, TextAnchor.MiddleLeft, false, true);
            else
            {
                Label(new Rect(60, 60 + Mathf.Sin(t * 1.5f) * 4, 700, 90), "NUSANTARA", 84, Gold, TextAnchor.MiddleLeft, true, true);
                Label(new Rect(66, 146, 700, 50), "TOWER DEFENSE", 40, Cream, TextAnchor.MiddleLeft, true, true);
                Label(new Rect(68, 196, 700, 34), "Lawan makhluk gaib, lindungi desa-desa Nusantara!", 20, Cream, TextAnchor.MiddleLeft, false, true);
            }
            Currency(W - 24, 24);

            float x = 64, y = 262, bw = 360, bh = 60, gap = 10;
            if (Button(new Rect(x, y, bw, bh + 10), "MAIN", BtnRed, 30))
            {
                // pemain baru langsung bertempur di stage 1 (tutorial), tanpa melewati peta & persiapan
                if (Meta.Data.unlockedStage == 0 && !Meta.Data.tutorialDone) { g.selStage = 0; g.selMode = PlayMode.Normal; StartWithStory(); }
                else g.Go(GameScreen.Peta);
                return;
            }
            y += bh + 10 + gap;
            // menu terbuka bertahap: yang belum relevan disembunyikan agar pemain baru tidak kewalahan
            int slot = 0;
            foreach (var m in MenuItems)
            {
                if (Meta.Data.unlockedStage < m.need) continue;
                var br = new Rect(x + (slot % 2) * (bw / 2 + 5), y + (slot / 2) * (bh + gap), bw / 2 - 5, bh);
                slot++;
                bool ev = m.screen == GameScreen.Tantangan && Live.ActiveEvent != null;
                if (Button(br, ev ? "Event!" : m.name, m.color, 20)) { MarkMenuSeen(m); g.Go(m.screen); return; }
                int n = m.screen == GameScreen.Misi ? Meta.ClaimableQuests : m.screen == GameScreen.Pencapaian ? Live.ClaimableAchievements
                    : m.screen == GameScreen.Tantangan ? (ev ? 1 : 0) + (Live.WeeklyBest(Live.CurrentWeek) == 0 ? 1 : 0) : 0;
                if (MenuIsNew(m))
                {
                    var nr = new Rect(br.xMax - 58, br.y - 12, 66, 26);
                    Fill(nr, new Color(0.85f, 0.18f, 0.12f));
                    Label(nr, "BARU!", 16, Color.white, TextAnchor.MiddleCenter, true);
                }
                else Badge(br.xMax - 25, br.y - 8, n);
            }

            var hd = DB.Hero(Meta.Data.selectedHero);
            // kartu hero: dengan latar gambar, di tengah-kiri bawah agar candi di kanan tetap terlihat utuh
            var hr = art ? new Rect(64 + 360 + 24, H - 230, 318, 206) : new Rect(W - 342, H - 230, 318, 206);
            Panel(hr, new Color(0, 0, 0, 0.5f));
            // hero 3D hidup (idle + aksi berkala) memenuhi kiri kartu; ikon statis bila potret belum siap
            var portrait = Rep ? HeroPortrait.Get(hd.id) : null;
            var pr = new Rect(hr.x + 14, hr.y - 18, 136, 178);       // sedikit keluar dari atas bingkai: kesan pop-out
            if (portrait != null) Tex(pr, portrait, Color.white);
            else Icon(new Rect(hr.x + 20, hr.y + 18, 124, 124), "h_" + hd.id);
            Label(new Rect(hr.x + 152, hr.y + 36, hr.width - 170, 58), hd.name, 20, Gold, TextAnchor.UpperLeft, true, true, true);
            Label(new Rect(hr.x + 152, hr.y + 98, hr.width - 170, 26), "Level " + Meta.HeroLevel(hd.id), 18, Cream, TextAnchor.MiddleLeft, false, true);
            Label(new Rect(hr.x + 24, hr.y + 155, hr.width - 48, 30), "Total musuh dikalahkan: " + Meta.Data.totalKills.ToString("N0"), 16, Dim, TextAnchor.MiddleCenter, false, true);
        }

        // =================================================================== PETA STAGE (10 bab x 10 stage)
        int petaChapter = -1;

        /// <summary>Daftar 10 stage satu bab (kartu). Dengan peta Nusantara: dibuka dari tombol MASUK di popup bab.</summary>
        void DrawPetaKartu()
        {
            Shade(0.35f);
            Title("Pilih Stage");
            if (BackButton()) { if (MapReady && mapStages) mapStages = false; else g.Go(GameScreen.Menu); }
            Currency(W - 24, 24);

            int nCh = DB.Chapters.Count;
            if (petaChapter < 0 || petaChapter >= nCh)
            {
                var cur = DB.Stages[Mathf.Clamp(g.selStage, 0, DB.Stages.Count - 1)];
                petaChapter = cur.chapterIndex >= 0 ? cur.chapterIndex : Mathf.Clamp(DB.Stages[Mathf.Clamp(Meta.Data.unlockedStage, 0, DB.Stages.Count - 1)].chapterIndex, 0, nCh - 1);
            }
            var ch = DB.Chapters[petaChapter];

            // judul bab + panah ganti bab
            float cw = 220, chh = 184, gap = 14;
            float total = 5 * cw + 4 * gap;
            float x0 = W / 2 - total / 2;
            var head = new Rect(x0, 92, total, 72);
            Panel(head, Color.Lerp(ch.theme.grassA, PanelBg, 0.7f));
            if (Button(new Rect(head.x + 6, head.y + 4, 64, 64), "<", BtnBrown, 30, petaChapter > 0)) petaChapter--;
            if (Button(new Rect(head.xMax - 70, head.y + 4, 64, 64), ">", BtnBrown, 30, petaChapter < nCh - 1)) petaChapter++;
            Label(new Rect(head.x + 80, head.y + 2, total - 160, 40), ch.name, 26, Gold, TextAnchor.MiddleCenter, true, true);
            int got = 0;
            for (int i = 0; i < 10 && ch.firstStage + i < DB.Stages.Count; i++) got += Meta.Data.stars[ch.firstStage + i];
            Label(new Rect(head.x + 80, head.y + 40, total - 160, 28), ch.theme.name + "   •   " + got + "/30 bintang   •   Boss: " + DB.Enemy(ch.bossId).name, 17, Cream, TextAnchor.MiddleCenter, false, true);

            // 10 stage: 2 baris x 5
            for (int i = 0; i < 10; i++)
            {
                int si = ch.firstStage + i;
                if (si >= DB.Stages.Count || DB.Stages[si].chapterIndex != ch.index) break;
                StageCard(new Rect(x0 + (i % 5) * (cw + gap), 176 + (i / 5) * (chh + gap), cw, chh), DB.Stages[si]);
            }

            // titik bab + mode tanpa akhir
            float dy = 176 + 2 * (chh + gap) + 6;
            float dw = 30, dx = W / 2 - nCh * dw / 2;
            for (int c = 0; c < nCh; c++)
            {
                bool open = DB.Chapters[c].firstStage <= Meta.Data.unlockedStage;
                var dr = new Rect(dx + c * dw + 4, dy + 8, dw - 8, dw - 8);
                Tex(dr, Icons.Circle, c == petaChapter ? Gold : open ? Cream : new Color(0.35f, 0.32f, 0.3f));
            }
            var en = DB.Stages[DB.Stages.Count - 1];
            if (en.endless)
            {
                var er = new Rect(x0 + total - 300, dy, 300, 64);
                bool eo = StageUnlocked(en);
                if (Button(er, eo ? "Malam Satu Suro  •  Rekor " + Meta.Data.endlessBest : "Tanpa Akhir: selesaikan Bab 1", eo ? BtnRed : BtnGrey, 18, eo))
                { g.selStage = en.index; g.Go(GameScreen.Persiapan); }
            }
        }

        bool StageUnlocked(StageDef st)
        {
            if (st.endless) return DB.Chapters.Count > 0 && Meta.Data.stars[DB.Chapters[0].firstStage + 9] > 0;
            return st.index <= Meta.Data.unlockedStage;
        }

        void StageCard(Rect r, StageDef st)
        {
            bool open = StageUnlocked(st);
            Color c = open ? Color.Lerp(st.theme.grassA, PanelBg, 0.55f) : new Color(0.15f, 0.14f, 0.14f, 0.95f);
            if (Button(r, "", c, 18, open))
            {
                g.selStage = st.index;
                g.Go(GameScreen.Persiapan);
            }
            if (!open)
            {
                if (Kit) { Tex(new Rect(r.center.x - 24, r.center.y - 30, 48, 48), LockTex, new Color(1, 1, 1, 0.8f)); Label(new Rect(r.x, r.center.y + 16, r.width, 26), "Terkunci", 17, Dim, TextAnchor.MiddleCenter, true); }
                else Label(r, "Terkunci", 22, Dim, TextAnchor.MiddleCenter, true);
                Label(new Rect(r.x, r.y + 14, r.width, 24), st.name, 16, new Color(0.5f, 0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                if (st.bossStage) Label(new Rect(r.x, r.yMax - 40, r.width, 26), "BOSS", 18, new Color(0.7f, 0.4f, 0.35f), TextAnchor.MiddleCenter, true);
                return;
            }
            if (Kit && !st.endless) { StageCardArt(r, st); return; }
            Label(new Rect(r.x + 12, r.y + 8, r.width - 24, 56), (st.endless ? "" : (st.index + 1) + ". ") + st.name, 19, Cream, TextAnchor.UpperLeft, true, true, true);
            if (st.endless)
            {
                Label(new Rect(r.x + 14, r.y + 52, r.width - 28, 120), st.desc, 16, Cream, TextAnchor.UpperLeft, false, true, true);
                Label(new Rect(r.x + 14, r.yMax - 60, r.width - 28, 40), "Rekor: " + Meta.Data.endlessBest + " gelombang", 20, Gold, TextAnchor.MiddleLeft, true, true);
                return;
            }
            Label(new Rect(r.x + 14, r.y + 66, r.width - 28, 24), st.waveCount + " gelombang" + (st.bossStage ? "  •  BOSS" : ""), 16, st.bossStage ? new Color(1f, 0.6f, 0.5f) : Dim, TextAnchor.MiddleLeft, true, true);
            int stars = Meta.Data.stars[st.index];
            Stars(r.x + 14, r.yMax - 46, 32, stars, 3, Meta.Data.bestDiff[st.index] >= 2);
            if (stars == 0) Label(new Rect(r.x + 14, r.y + 92, r.width - 28, 24), "BARU!", 18, Gold, TextAnchor.MiddleLeft, true, true);
        }

        Texture2D stageArt; int stageArtCh = -1;

        /// <summary>Kartu stage bergambar: potongan lukisan bab (berbeda tiap stage), medali nomor, nama, dan bintang.</summary>
        void StageCardArt(Rect r, StageDef st)
        {
            if (!Rep) return;
            if (stageArtCh != st.chapterIndex)   // satu gambar bab saja di memori
            {
                stageArtCh = st.chapterIndex;
                stageArt = Resources.Load<Texture2D>("Story/bab" + (st.chapterIndex + 1).ToString("00") + "_in");
            }
            int k = st.stageInChapter;
            var ar = new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12);
            if (stageArt != null)
            {
                float vw = 0.44f, vh = vw * (ar.height / ar.width) * stageArt.width / stageArt.height;
                var uv = new Rect((k % 5) * (1f - vw) / 4f, Mathf.Clamp01(k < 5 ? 0.92f - vh : 0.42f - vh * 0.5f), vw, vh);
                var old = GUI.color; GUI.color = st.bossStage ? new Color(1f, 0.72f, 0.68f, old.a) : new Color(1f, 1f, 1f, old.a);
                GUI.DrawTextureWithTexCoords(S(ar), stageArt, uv, false);
                GUI.color = old;
                WithColor(Color.white, () => Nine(S(r), kCardRim, 30, 30, 30, 30, 0.62f * s));
            }
            CardPlate(r, 104);
            var m = new Rect(r.x + 8, r.y + 8, 50, 50);
            Tex(m, kOrb, st.bossStage ? new Color(0.8f, 0.2f, 0.17f) : new Color(0.5f, 0.3f, 0.2f)); Tex(m, kRing, Color.white);
            StrokeText(new Rect(m.x, m.y - 1, m.width, m.height), (st.index + 1).ToString(), RawStyle(Access.Scale(19), true, TextAnchor.MiddleCenter, false), Cream, 1.2f);
            int stars = Meta.Data.stars[st.index];
            if (stars == 0) Label(new Rect(r.x + 60, r.y + 14, r.width - 76, 24), "BARU!", 17, Gold, TextAnchor.MiddleRight, true, true);
            else if (st.bossStage) Label(new Rect(r.x + 60, r.y + 14, r.width - 76, 24), "BOSS", 17, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleRight, true, true);
            Label(new Rect(r.x + 16, r.yMax - 98, r.width - 32, 48), st.name, 19, Cream, TextAnchor.LowerLeft, true, true, true);
            Stars(r.x + 15, r.yMax - 44, 26, stars, 3, Meta.Data.bestDiff[st.index] >= 2);
            Label(new Rect(r.x + 100, r.yMax - 44, r.width - 116, 26), st.waveCount + " gelombang", 16, Dim, TextAnchor.MiddleRight, true, true);
        }

        // =================================================================== PERSIAPAN
        void DrawPersiapan()
        {
            var st = DB.Stages[g.selStage];
            Shade(0.45f);
            Title(st.name);
            if (BackButton()) g.Go(GameScreen.Peta);
            Currency(W - 24, 24);

            float pw = 1100, x0 = W / 2 - pw / 2;
            var r = new Rect(x0, 100, pw, 568);
            Panel(new Rect(r.x - 20, r.y - 6, r.width + 40, r.height + 18), new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
            Label(new Rect(r.x + 24, r.y + 16, pw - 48, 56), st.desc, 19, Cream, TextAnchor.UpperLeft, false, false, true);
            string info = st.endless ? "Gelombang tanpa akhir  •  Emas awal " + st.startGold : st.chapter + "  •  " + st.waveCount + " gelombang  •  Emas awal " + st.startGold + "  •  " + st.paths.Count + " jalur";
            Label(new Rect(r.x + 24, r.y + 72, pw - 48, 26), info, 17, Gold, TextAnchor.MiddleLeft, true);

            // tingkat kesulitan
            Label(new Rect(r.x + 24, r.y + 110, 300, 26), "Tingkat Kesulitan & Mode", 19, Gold, TextAnchor.MiddleLeft, true);
            string[] dn = { "Santai", "Normal", "Neraka" };
            string[] dd = { "Musuh lebih lemah, +10 nyawa. Maks 2 bintang.", "Pengalaman seimbang.", "Musuh +20% HP & lebih banyak, hanya 10 nyawa. Bonus bintang tengkorak!" };
            Color[] dc = { BtnGreen, BtnBlue, BtnRed };
            bool camp = !st.endless;
            bool chOpen = camp && Live.ChallengeOpen(st.index);
            if (!chOpen && (g.selMode == PlayMode.Heroik || g.selMode == PlayMode.Besi)) g.selMode = PlayMode.Normal;
            for (int i = 0; i < 3; i++)
            {
                var br = new Rect(r.x + 24 + i * 110, r.y + 140, 104, 54);
                bool on = g.selMode == PlayMode.Normal && (int)g.selDiff == i;
                if (Button(br, dn[i], on ? dc[i] : BtnGrey, 19)) { g.selDiff = (Difficulty)i; g.selMode = PlayMode.Normal; }
            }
            if (camp)
            {
                // mode tantangan: terbuka setelah 3 bintang di stage ini
                var hr2 = new Rect(r.x + 24 + 3 * 110, r.y + 140, 104, 54);
                var ir2 = new Rect(r.x + 24 + 4 * 110, r.y + 140, 104, 54);
                if (Button(hr2, "Heroik", g.selMode == PlayMode.Heroik ? BtnPurple : BtnGrey, 19, chOpen)) g.selMode = PlayMode.Heroik;
                if (Button(ir2, "Besi", g.selMode == PlayMode.Besi ? BtnBrown : BtnGrey, 19, chOpen)) g.selMode = PlayMode.Besi;
                if (Live.HeroicDone(st.index)) Tex(new Rect(hr2.xMax - 22, hr2.y - 8, 26, 26), Icons.Star, Gold);
                if (Live.IronDone(st.index)) Tex(new Rect(ir2.xMax - 22, ir2.y - 8, 26, 26), Icons.Star, Gold);
            }
            string md = g.selMode == PlayMode.Normal ? dd[(int)g.selDiff]
                      : (Live.Prepare(st, g.selMode, out var mr) != null ? mr.desc : "") + " Hadiah: +1 bintang & 150 kepeng.";
            if (camp && !chOpen) md += "   (Heroik & Besi terbuka setelah 3 bintang)";
            Label(new Rect(r.x + 24, r.y + 198, 560, 40), md, 16, g.selMode == PlayMode.Normal ? Dim : new Color(1f, 0.75f, 0.5f), TextAnchor.UpperLeft, false, false, true);

            // hero (hanya yang dimiliki, 4 per halaman)
            Label(new Rect(r.x + 24, r.y + 240, 300, 26), "Hero", 19, Gold, TextAnchor.MiddleLeft, true);
            var mine = DB.Heroes.FindAll(h => Meta.Data.heroes.Contains(h.id));
            int pages = Mathf.Max(1, (mine.Count + 3) / 4);
            heroPage = Mathf.Clamp(heroPage, 0, pages - 1);
            if (pages > 1)
            {
                if (Button(new Rect(r.x + 400, r.y + 228, 64, 40), "<", BtnBrown, 22, heroPage > 0)) heroPage--;
                if (Button(new Rect(r.x + 476, r.y + 228, 64, 40), ">", BtnBrown, 22, heroPage < pages - 1)) heroPage++;
                Label(new Rect(r.x + 300, r.y + 236, 96, 26), (heroPage + 1) + "/" + pages, 16, Dim, TextAnchor.MiddleRight);
            }
            float hx = r.x + 24;
            for (int i = heroPage * 4; i < mine.Count && i < heroPage * 4 + 4; i++)
            {
                var h = mine[i];
                var hr = new Rect(hx, r.y + 272, 126, 124);
                bool sel = Meta.Data.selectedHero == h.id;
                if (Button(hr, "", sel ? BtnGreen : BtnBrown, 16)) { Meta.Data.selectedHero = h.id; Meta.Save(); }
                if (sel) CardGlow(hr, new Color(0.65f, 1f, 0.6f, 0.85f));
                Icon(new Rect(hr.x + 12, hr.y + 5, 102, 90), "h_" + h.id);
                CardPlate(hr, 46);
                Label(new Rect(hr.x, hr.yMax - 33, hr.width, 26), h.name + " L" + Meta.HeroLevel(h.id), 16, Cream, TextAnchor.MiddleCenter, true, true);
                hx += 134;
            }

            // jimat
            Label(new Rect(r.x + 24, r.y + 410, 300, 26), "Jimat (sekali pakai)", 19, Gold, TextAnchor.MiddleLeft, true);
            var jr1 = new Rect(r.x + 24, r.y + 440, 255, 58);
            if (Button(jr1, "Jimat Emas x" + Meta.Data.jimatEmas + (g.useEmas ? " [aktif]" : ""), g.useEmas ? BtnGreen : BtnBrown, 17, Meta.Data.jimatEmas > 0)) g.useEmas = !g.useEmas;
            var jr2 = new Rect(r.x + 290, r.y + 440, 255, 58);
            if (Button(jr2, "Jimat Nyawa x" + Meta.Data.jimatNyawa + (g.useNyawa ? " [aktif]" : ""), g.useNyawa ? BtnGreen : BtnBrown, 17, Meta.Data.jimatNyawa > 0)) g.useNyawa = !g.useNyawa;
            Label(new Rect(r.x + 24, r.y + 500, 540, 24), "Emas: +150 emas awal  •  Nyawa: +5 nyawa", 16, Dim, TextAnchor.MiddleLeft);

            // musuh di stage ini
            float ex = r.x + 600;
            Label(new Rect(ex, r.y + 110, 400, 26), "Musuh di stage ini", 19, Gold, TextAnchor.MiddleLeft, true);
            int k = 0;
            foreach (var id in st.pool)
            {
                var er = new Rect(ex + (k % 4) * 124, r.y + 140 + (k / 4) * 106, 118, 100);
                Panel(er, new Color(0, 0, 0, 0.35f), false);
                if (Meta.Data.seen.Contains(id))
                {
                    Icon(new Rect(er.x + 22, er.y + 2, 74, 72), "e_" + id);
                    Label(new Rect(er.x + 2, er.yMax - 26, er.width - 4, 24), DB.Enemy(id).name, 16, Cream, TextAnchor.MiddleCenter, true, true);
                }
                else Label(er, "?", 36, Dim, TextAnchor.MiddleCenter, true);
                k++;
            }
            if (st.bossId != null)
            {
                var br = new Rect(ex + (k % 4) * 124, r.y + 140 + (k / 4) * 106, 118, 100);
                Panel(br, new Color(0.4f, 0.05f, 0.05f, 0.6f), false);
                if (Meta.Data.seen.Contains(st.bossId)) Icon(new Rect(br.x + 22, br.y + 2, 74, 72), "e_" + st.bossId);
                else Label(br, "?", 36, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleCenter, true);
                Label(new Rect(br.x, br.yMax - 26, br.width, 24), "BOSS", 16, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleCenter, true, true);
            }

            if (Button(new Rect(r.xMax - 340, r.yMax - 84, 316, 72), "BERTEMPUR!", BtnRed, 30)) StartWithStory();
        }

        // =================================================================== PUSAKA
        void DrawPusaka()
        {
            Shade(0.5f);
            Title("Pusaka Leluhur");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            if (Button(new Rect(172, 12, 132, 56), "Reset", BtnRed, 20, Meta.Data.upgrades.Count > 0)) { Meta.ResetUpgrades(); Toast("Bintang dikembalikan"); }

            int cols = Meta.Categories.Length;
            float cw = Mathf.Min(232, (W - 60) / cols - 8), ch = 137, gap = 8;
            float total = cols * cw + (cols - 1) * gap;
            float x0 = W / 2 - total / 2;
            for (int c = 0; c < cols; c++)
            {
                string cat = Meta.Categories[c];
                float x = x0 + c * (cw + gap);
                Label(new Rect(x, 92, cw, 34), cat, 24, Gold, TextAnchor.MiddleCenter, true, true);
                for (int tier = 1; tier <= 3; tier++)
                {
                    var u = Meta.Upgrades.Find(q => q.cat == cat && q.tier == tier);
                    if (u == null) continue;
                    var r = new Rect(x, 128 + (tier - 1) * (ch + gap), cw, ch);
                    bool owned = Meta.Has(u.id);
                    bool can = Meta.CanBuyUpgrade(u);
                    Color col = owned ? new Color(0.62f, 0.47f, 0.12f) : can ? BtnGreen : BtnGrey;
                    if (Button(r, "", col, 16, true))
                    {
                        if (owned) Toast("Sudah dimiliki");
                        else if (can) { Meta.BuyUpgrade(u); Sfx.Play("levelup"); }
                        else if (Meta.StarsFree < u.cost) Toast("Bintang tidak cukup");
                        else Toast("Buka tingkat sebelumnya dulu");
                    }
                    Label(new Rect(r.x + 8, r.y + 7, r.width - 16, 26), u.name, 20, Cream, TextAnchor.MiddleCenter, true, true);
                    Label(new Rect(r.x + 10, r.y + 35, r.width - 20, 68), u.desc, 20, Cream, TextAnchor.UpperCenter, false, false, true);
                    if (owned) Label(new Rect(r.x, r.yMax - 34, r.width, 26), "DIMILIKI", 20, Gold, TextAnchor.MiddleCenter, true, true);
                    else
                    {
                        Tex(new Rect(r.x + r.width / 2 - 24, r.yMax - 34, 24, 24), Icons.Star, Gold);
                        Label(new Rect(r.x + r.width / 2 + 4, r.yMax - 36, 40, 28), u.cost.ToString(), 20, Cream, TextAnchor.MiddleLeft, true, true);
                    }
                }
            }
            // baris Pusaka Luhur: satu kartu per cabang yang naik empat tingkat
            for (int c = 0; c < cols; c++)
            {
                string cat = Meta.Categories[c];
                int have = Meta.Luhur(cat.ToLowerInvariant()), max = Meta.LuhurCost.Length;
                var u = Meta.Upgrades.Find(q => q.cat == cat && q.tier == 4 + Mathf.Min(have, max - 1));
                var r = new Rect(x0 + c * (cw + gap), 128 + 3 * (ch + gap), cw, ch);
                bool full = have >= max, can = !full && Meta.CanBuyUpgrade(u);
                if (Button(r, "", full ? new Color(0.62f, 0.47f, 0.12f) : can ? BtnPurple : BtnGrey, 16, true))
                {
                    if (full) Toast("Sudah dimiliki");
                    else if (can) { Meta.BuyUpgrade(u); Sfx.Play("levelup"); }
                    else if (Meta.StarsFree < u.cost) Toast("Bintang tidak cukup");
                    else Toast("Buka tingkat sebelumnya dulu");
                }
                Label(new Rect(r.x + 8, r.y + 7, r.width - 16, 26), u.name, 20, Gold, TextAnchor.MiddleCenter, true, true);
                Label(new Rect(r.x + 10, r.y + 35, r.width - 20, 46), u.desc, 20, Cream, TextAnchor.UpperCenter, false, false, true);
                for (int k = 0; k < max; k++)
                    Tex(new Rect(r.center.x - max * 11 + k * 22, r.yMax - 52, 16, 16), Icons.Circle, k < have ? Gold : new Color(0.25f, 0.2f, 0.2f));
                if (full) Label(new Rect(r.x, r.yMax - 34, r.width, 26), "DIMILIKI", 20, Gold, TextAnchor.MiddleCenter, true, true);
                else
                {
                    Tex(new Rect(r.center.x - 24, r.yMax - 34, 24, 24), Icons.Star, Gold);
                    Label(new Rect(r.center.x + 4, r.yMax - 36, 50, 28), u.cost.ToString(), 20, Cream, TextAnchor.MiddleLeft, true, true);
                }
            }
        }

        // =================================================================== HERO (20 hero: kisi + panel rincian)
        string heroFocus;
        int heroPage;

        static bool HeroOpen(HeroDef h) => h.chapter < 0 || (h.chapter < DB.Chapters.Count && Meta.Data.unlockedStage >= DB.Chapters[h.chapter].firstStage);

        void DrawHeroes()
        {
            Shade(0.5f);
            Title("Hero Nusantara");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            if (heroFocus == null || DB.Hero(heroFocus) == null) heroFocus = Meta.Data.selectedHero;

            // kisi 5 x 4
            float cs = 118, gap = 10, x0 = W / 2 - 610, y0 = 96;
            int owned = 0;
            for (int i = 0; i < DB.Heroes.Count; i++)
            {
                var h = DB.Heroes[i];
                bool own = Meta.Data.heroes.Contains(h.id);
                if (own) owned++;
                var r = new Rect(x0 + (i % 5) * (cs + gap), y0 + (i / 5) * (cs + gap), cs, cs);
                bool foc = heroFocus == h.id, sel = Meta.Data.selectedHero == h.id;
                if (Button(r, "", sel ? BtnGreen : own ? BtnBrown : Kit ? new Color(0.2f, 0.21f, 0.33f) : foc ? BtnBlue : BtnGrey, 16)) heroFocus = h.id;
                if (Kit && foc) CardGlow(r, new Color(1f, 0.88f, 0.5f, 0.9f));
                Icon(new Rect(r.x + 10, r.y + 5, cs - 20, cs - 26), "h_" + h.id);
                CardPlate(r, 44);
                Label(new Rect(r.x + 2, r.yMax - 32, cs - 4, 24), own ? h.name : HeroOpen(h) ? h.unlockCost + " kp" : "Bab " + (h.chapter + 1), 16, own ? Cream : Dim, TextAnchor.MiddleCenter, true, true);
            }
            Label(new Rect(x0, y0 + 4 * (cs + gap) + 2, 5 * (cs + gap), 26), "Dimiliki " + owned + " / " + DB.Heroes.Count + "   •   hero daerah bisa direkrut setelah mencapai bab asalnya", 16, Dim, TextAnchor.MiddleLeft);

            // panel rincian
            var hd = DB.Hero(heroFocus);
            float px = x0 + 5 * (cs + gap) + 14, pw = W / 2 + 610 - px;
            var pr = new Rect(px, y0 + 4, pw, 590);
            bool hown = Meta.Data.heroes.Contains(hd.id), hsel = Meta.Data.selectedHero == hd.id;
            Panel(pr, hsel ? new Color(0.2f, 0.3f, 0.16f, 0.95f) : new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
            Panel(new Rect(pr.x + 16, pr.y + 16, 170, 170), new Color(0, 0, 0, 0.3f), false);
            var focusPortrait = Rep ? HeroPortrait.Get(hd.id) : null;
            if (focusPortrait != null) Tex(new Rect(pr.x + 20, pr.y + 20, 162, 162), focusPortrait, Color.white);
            else Icon(new Rect(pr.x + 20, pr.y + 20, 162, 162), "h_" + hd.id);
            Label(new Rect(pr.x + 200, pr.y + 18, pw - 214, 40), hd.name, 28, Gold, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(pr.x + 200, pr.y + 54, pw - 224, 50), hd.title + "  •  " + hd.region, 16, Cream, TextAnchor.UpperLeft, false, true, true);
            int lvl = Meta.HeroLevel(hd.id), xp = Meta.HeroXp(hd.id);
            float frac = lvl >= Meta.HeroMaxLevel ? 1f : (xp - Meta.XpForLevel(lvl)) / (float)Mathf.Max(1, Meta.XpForLevel(lvl + 1) - Meta.XpForLevel(lvl));
            Label(new Rect(pr.x + 200, pr.y + 104, 110, 24), "Level " + lvl, 18, Cream, TextAnchor.MiddleLeft, true);
            Bar(new Rect(pr.x + 300, pr.y + 112, pw - 324, 10), frac, Gold, new Color(0, 0, 0, 0.6f));
            float m = Meta.HeroStat(lvl);
            string role = hd.ranged ? (hd.magic ? "Penyihir jarak jauh (sihir, bisa menyerang musuh terbang)" : "Jarak jauh (bisa menyerang musuh terbang)")
                                    : hd.antiAir > 0 ? "Jarak dekat, menghadang & bisa menyerang musuh terbang" : "Jarak dekat (menghadang musuh)";
            Label(new Rect(pr.x + 200, pr.y + 132, pw - 224, 62), "HP " + Mathf.RoundToInt(hd.hp * m) + "   Serang " + Mathf.RoundToInt(hd.dmg * m) + "   Armor " + Mathf.RoundToInt(hd.armor * 100) + "%\n" + role, 16, Cream, TextAnchor.UpperLeft, false, false, true);
            Label(new Rect(pr.x + 32, pr.y + 205, pw - 64, 89), "<b><color=#ffd34a>" + hd.skillName + "</color></b> (" + hd.skillCd + " dtk): " + hd.SkillText(lvl), 17, Cream, TextAnchor.UpperLeft, false, false, true);
            if (hown) { Label(new Rect(pr.x + 32, pr.y + 296, pw - 64, 58), hd.lore, 16, Dim, TextAnchor.UpperLeft, false, false, true); DrawHeroExtras(pr, hd); }
            else Label(new Rect(pr.x + 32, pr.y + 300, pw - 64, 110), hd.lore, 16, Dim, TextAnchor.UpperLeft, false, false, true);
            var br = new Rect(pr.x + 40, pr.yMax - 80, pw - 80, 62);
            if (hown)
            {
                if (Button(br, hsel ? "Dipilih" : "Pilih", hsel ? BtnGreen : BtnBlue, 22, !hsel)) { Meta.Data.selectedHero = hd.id; Meta.Save(); }
            }
            else if (!HeroOpen(hd))
                Button(br, "Terbuka setelah mencapai Bab " + (hd.chapter + 1) + " (" + DB.Chapters[hd.chapter].region + ")", BtnGrey, 17, false);
            else if (Button(br, "Rekrut  " + hd.unlockCost + " kepeng", BtnRed, 20, true))
            {
                if (Meta.Data.kepeng < hd.unlockCost) Toast("Kepeng tidak cukup");
                else { Meta.Data.kepeng -= hd.unlockCost; Meta.Data.heroes.Add(hd.id); Meta.Data.selectedHero = hd.id; Meta.Save(); Sfx.Play("levelup"); Toast(hd.name + " bergabung!"); }
            }
        }

        // =================================================================== MISI HARIAN
        void DrawMisi()
        {
            Shade(0.5f);
            Title("Misi Harian");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            float pw = 900, x0 = W / 2 - pw / 2, y = 120;
            foreach (var qs in Meta.Data.quests)
            {
                var q = Meta.GetQuest(qs.id);
                if (q == null) continue;
                var r = new Rect(x0, y, pw, 110);
                Panel(new Rect(r.x - 18, r.y - 4, r.width + 36, r.height + 8), new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
                Label(new Rect(r.x + 24, r.y + 14, 560, 34), string.Format(q.desc, q.target), 24, Cream, TextAnchor.MiddleLeft, true, true);
                Bar(new Rect(r.x + 24, r.y + 62, 480, 18), qs.progress / (float)q.target, BtnGreen, new Color(0, 0, 0, 0.5f));
                Label(new Rect(r.x + 24, r.y + 58, 480, 26), qs.progress + " / " + q.target, 16, Cream, TextAnchor.MiddleCenter, true, true);
                KepengIcon(r.x + 530, r.y + 56, 28);
                Label(new Rect(r.x + 564, r.y + 52, 100, 36), "+" + q.reward, 22, Gold, TextAnchor.MiddleLeft, true, true);
                var br = new Rect(r.xMax - 200, r.y + 25, 176, 60);
                if (qs.claimed) Label(br, "SELESAI", 22, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true, true);
                else if (Button(br, "Klaim", BtnGreen, 22, qs.progress >= q.target)) { Meta.ClaimQuest(qs); Sfx.Play("koin"); }
                y += 126;
            }
            var sr = new Rect(x0, y + 10, pw, 120);
            Panel(sr, new Color(0, 0, 0, 0.45f));
            Label(new Rect(sr.x + 24, sr.y + 10, pw, 30), "Statistik", 22, Gold, TextAnchor.MiddleLeft, true);
            Label(new Rect(sr.x + 24, sr.y + 44, pw - 48, 66),
                "Makhluk dikalahkan: " + Meta.Data.totalKills.ToString("N0") + "     Boss dikalahkan: " + Meta.Data.bossKills +
                "\nRekor Malam Satu Suro: " + Meta.Data.endlessBest + " gelombang     Bestiari: " + Meta.Data.seen.Count + "/" + DB.EnemyList.Count,
                18, Cream, TextAnchor.UpperLeft, false, false, true);
            Label(new Rect(0, H - 50, W, 30), "Misi baru tersedia setiap hari.", 16, Dim, TextAnchor.MiddleCenter, false, true);
        }

        // =================================================================== TOKO
        bool supporterShop, ornamentShop;
        int ornamentPreview=1;
        void DrawToko()
        {
            Shade(0.5f);
            Title(ornamentShop?(Loc.En?"Fusion ornaments":"Ornamen Fusi"):supporterShop?"Paket Pendukung":"Toko Kepeng");
            if(ornamentShop){DrawOrnamentShop();return;}
            if(!supporterShop&&shopSkinPreview==null&&Button(new Rect(24,90,228,40),Loc.En?"Fusion ornaments":"Ornamen Fusi",BtnBlue,17))ornamentShop=true;
            if(Button(new Rect(W-234,90,210,40),supporterShop?"Toko Kepeng":"Paket Pendukung",BtnPurple,17)){supporterShop=!supporterShop;if(supporterShop)SupporterPack.Restore();}
            if(shopSkinPreview!=null){DrawSkinPreview();return;}
            if(supporterShop){DrawSupporterShop();return;}
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            float cw = 330, ch = 300, gap = 24;
            float x0 = W / 2 - (3 * cw + 2 * gap) / 2;
            ShopItem(new Rect(x0, 130, cw, ch), "Jimat Emas", "+150 emas awal di satu stage.\nDimiliki: " + Meta.Data.jimatEmas, 80, Icons.Coin, Gold, () => Meta.Data.jimatEmas++);
            ShopItem(new Rect(x0 + cw + gap, 130, cw, ch), "Jimat Nyawa", "+5 nyawa di satu stage.\nDimiliki: " + Meta.Data.jimatNyawa, 80, Icons.Heart, new Color(0.95f, 0.3f, 0.35f), () => Meta.Data.jimatNyawa++);
            ShopItem(new Rect(x0 + 2 * (cw + gap), 130, cw, ch), "Paket Sesajen", "3 Jimat Emas + 3 Jimat Nyawa.\nHemat 80 kepeng!", 400, Icons.Star, Gold, () => { Meta.Data.jimatEmas += 3; Meta.Data.jimatNyawa += 3; });
            DrawShopSkins(x0,450,3*cw+2*gap);
            var target=Live.ShoppingTarget;
            if(target!=null)
            {
                int missing=Mathf.Max(0,target.price-Meta.Data.kepeng);
                string amount=missing==0?(Loc.En?"Ready to buy":"Siap dibeli"):missing+" kepeng "+(Loc.En?"left":"lagi");
                Label(new Rect(x0,641,3*cw+2*gap,45),target.name+" • "+amount,19,Gold,TextAnchor.MiddleCenter,true);
            }
        }


        void DrawOrnamentShop()
        {
            if(BackButton()){ornamentShop=false;return;}
            Currency(W-24,24);
            float width=Mathf.Min(820,W-40);
            var panel=new Rect((W-width)/2,126,width,510);
            Panel(panel,PanelBg);
            float half=width/2;
            if(Rep&&ElementCatalog.TryGet("panah",TowerElement.Fire,TowerElement.Water,out var recipe))
                Tex(new Rect(panel.x+25,panel.y+75,half-48,half-48),TowerPortrait.Get(recipe,1,ornamentPreview),Color.white);
            for(int id=1;id<=Live.FusionOrnamentCount;id++)
                if(Button(new Rect(panel.x+half,panel.y+35+(id-1)*67,half-25,57),Live.FusionOrnamentName(id),ornamentPreview==id?BtnPurple:BtnBrown,18))
                    ornamentPreview=id;
            bool owned=Live.OwnsFusionOrnament(ornamentPreview);
            bool equipped=Live.EquippedFusionOrnament==ornamentPreview;
            string label=owned?(equipped?(Loc.En?"Unequip":"Lepas"):(Loc.En?"Equip":"Pakai")):Live.FusionOrnamentPrice(ornamentPreview)+" kepeng";
            if(Button(new Rect(panel.x+half,panel.y+225,half-25,60),label,BtnGreen,21))
            {
                if(owned)Live.EquipFusionOrnament(equipped?0:ornamentPreview);
                else if(Live.BuyFusionOrnament(ornamentPreview))Live.EquipFusionOrnament(ornamentPreview);
                else Toast(Loc.En?"Not enough coins":"Kepeng tidak cukup");
            }
            Label(new Rect(panel.x+20,panel.yMax-80,width-40,52),Loc.En?"Appears on fused towers. Cosmetic only.":"Tampil pada menara yang sudah difusi. Hanya kosmetik.",17,Cream,TextAnchor.MiddleCenter);
        }

        void DrawSupporterShop()
        {
            if(BackButton()){supporterShop=false;return;}
            var panel=new Rect(W/2-300,150,600,400);
            Panel(panel,PanelBg);
            SkinSwatch(new Rect(panel.center.x-45,panel.y+32,90,90),Live.Skin(SupporterPack.SkinId));
            Label(new Rect(panel.x+25,panel.y+132,550,62),"Penjaga Nusantara",29,Gold,TextAnchor.MiddleCenter,true);
            Label(new Rect(panel.x+25,panel.y+194,550,60),Loc.En?"One-time cosmetic hero skin":"Skin hero kosmetik, pembelian sekali",20,Cream,TextAnchor.MiddleCenter);
            string price=SupporterPack.Price;
            if(SupporterPack.Owned) Label(new Rect(panel.x+25,panel.y+265,550,50),Loc.En?"Owned":"Dimiliki",23,Gold,TextAnchor.MiddleCenter,true);
            else if(SupporterPack.Busy) Label(new Rect(panel.x+25,panel.y+265,550,50),Loc.En?"Checking Google Play…":"Memeriksa Google Play…",20,Cream,TextAnchor.MiddleCenter);
            else if(!string.IsNullOrEmpty(price)&&Button(new Rect(panel.center.x-140,panel.y+265,280,50),price,BtnGreen,22))SupporterPack.Buy();
            else if(string.IsNullOrEmpty(price))Label(new Rect(panel.x+25,panel.y+265,550,50),Loc.En?"Unavailable in this store":"Belum tersedia di toko ini",20,Cream,TextAnchor.MiddleCenter);
            if(Button(new Rect(panel.x+20,panel.y+328,115,48),"3D",BtnBlue,17))shopSkinPreview=Live.Skin(SupporterPack.SkinId);
            if(Button(new Rect(panel.center.x-140,panel.y+328,280,48),Loc.En?"Restore purchase":"Pulihkan pembelian",BtnBrown,19))SupporterPack.Restore();
        }
        void ShopItem(Rect r, string name, string desc, int cost, Texture tex, Color tc, System.Action give)
        {
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
            Tex(new Rect(r.x + r.width / 2 - 45, r.y + 18, 90, 90), tex, tc);
            Label(new Rect(r.x, r.y + 116, r.width, 34), name, 26, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x + 20, r.y + 152, r.width - 40, 60), desc, 16, Cream, TextAnchor.UpperCenter, false, false, true);
            if (Button(new Rect(r.x + 40, r.yMax - 74, r.width - 80, 58), cost + " kepeng", BtnGreen, 22))
            {
                if (Meta.Data.kepeng < cost) { Toast("Kepeng tidak cukup"); return; }
                Meta.Data.kepeng -= cost; Live.AddStat("economy:charms",cost); give(); Meta.Save(); Sfx.Play("koin"); Toast(name + " dibeli!");
            }
        }

        // =================================================================== BESTIARI
        void DrawBestiari()
        {
            Shade(0.5f);
            Title(elementBook ? "Kamus Pusaka" : "Bestiari Gaib");
            if (Button(new Rect(W - 220, 12, 200, 56), elementBook ? "Bestiari" : "Kamus Pusaka", BtnPurple, 19)) elementBook = !elementBook;
            if (elementBook) { if (BackButton()) { elementBook = false; elementPreview = null; g.Go(GameScreen.Menu); } DrawElementBook(); return; }
            if (BackButton()) g.Go(GameScreen.Menu);
            float x0 = Mathf.Max(30, W / 2 - 600), y0 = 104, cs = 98;
            const int cols = 6;
            for (int i = 0; i < DB.EnemyList.Count; i++)
            {
                var e = DB.EnemyList[i];
                var r = new Rect(x0 + (i % cols) * (cs + 8), y0 + (i / cols) * (cs + 8), cs, cs);
                bool seen = Meta.Data.seen.Contains(e.id);
                if (Button(r, "", bestiSel == i ? BtnGreen : e.boss ? new Color(0.4f, 0.12f, 0.1f) : BtnBrown, 16)) bestiSel = i;
                if (seen) Icon(new Rect(r.x + 6, r.y + 4, cs - 12, cs - 12), "e_" + e.id);
                else Label(r, "?", 40, Dim, TextAnchor.MiddleCenter, true);
            }
            var d = DB.EnemyList[Mathf.Clamp(bestiSel, 0, DB.EnemyList.Count - 1)];
            bool s2 = Meta.Data.seen.Contains(d.id);
            var pr = new Rect(x0 + cols * (cs + 8) + 16, y0, Mathf.Min(620, W - (x0 + cols * (cs + 8) + 46)), 540);
            Panel(pr, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
            if (!s2)
            {
                Label(pr, "Belum pernah ditemui.\nLanjutkan petualanganmu!", 24, Dim, TextAnchor.MiddleCenter, true, false, true);
                return;
            }
            Icon(new Rect(pr.x + 20, pr.y + 20, 200, 200), "e_" + d.id);
            Label(new Rect(pr.x + 236, pr.y + 30, pr.width - 250, 40), d.name, 34, d.boss ? new Color(1f, 0.5f, 0.4f) : Gold, TextAnchor.MiddleLeft, true, true);
            if (d.boss) Label(new Rect(pr.x + 236, pr.y + 70, 200, 26), "BOSS", 18, new Color(1f, 0.5f, 0.4f), TextAnchor.MiddleLeft, true);
            Label(new Rect(pr.x + 236, pr.y + 100, pr.width - 250, 120), EnemyStats(d) + "\nHadiah: " + d.bounty + " emas", 17, Cream, TextAnchor.UpperLeft, false, false, true);
            Label(new Rect(pr.x + 24, pr.y + 240, pr.width - 48, 240), d.lore, 19, Cream, TextAnchor.UpperLeft, false, false, true);
        }

        void DrawElementBook()
        {
            if (elementPreview != null) { DrawElementPreview(elementPreview); return; }
            var ids = new[] { "panah", "meriam", "dukun", "pendekar", "gamelan", "bambu" };
            var names = new[] { "Panah", "Meriam", "Dukun", "Pendekar", "Gamelan", "Bambu" };
            float left = Mathf.Max(20, W / 2f - 570), width = Mathf.Min(1140, W - 40);
            int found = 0;
            foreach (var r in ElementCatalog.All) if (Live.Stat(ElementCatalog.DiscoveryKey(r)) > 0) found++;
            Label(new Rect(left, 86, width, 36), "Resep ditemukan: " + found + "/" + ElementCatalog.All.Count, 22, Gold, TextAnchor.MiddleCenter, true);
            if (Button(new Rect(left, 86, 185, 38), masteryBook ? (Loc.En ? "Recipes" : "Resep") : "Mastery", BtnPurple, 18)) { masteryBook = !masteryBook; legendaryBook=false; }
            if(Button(new Rect(left+width-185,86,185,38),legendaryBook?(Loc.En?"Recipes":"Resep"):"Legendary",BtnPurple,18)){legendaryBook=!legendaryBook;masteryBook=false;}
            float tw = width / 6f;
            for (int i = 0; i < 6; i++)
                if (Button(new Rect(left + i * tw, 130, tw - 4, 64), names[i], elementTower == i ? BtnGreen : BtnBrown, 17)) { elementTower = i; elementPage = 0; elementPreview = null; }
            if (masteryBook) { DrawTowerMastery(ids[elementTower], left, width); return; }
            if(legendaryBook){DrawLegendary(ids[elementTower],left,width);return;}
            float rw = (width - 8) / 2f;
            int k = 0, index = 0;
            foreach (var recipe in ElementCatalog.All)
            {
                if (recipe.TowerId != ids[elementTower]) continue;
                int ri = index++; if (ri < elementPage * 8 || ri >= (elementPage + 1) * 8) continue;
                bool known = Live.Stat(ElementCatalog.DiscoveryKey(recipe)) > 0;
                var r = new Rect(left + (k % 2) * (rw + 8), 205 + (k / 2) * 94, rw, 86);
                if (Button(r, "", known ? BtnBrown : BtnGrey, 17)) { elementPreview = recipe; previewBranch=1; }
                Icon(new Rect(r.x + 8, r.y + 7, 70, 70), "t_" + recipe.TowerId);
                string title = known ? (Loc.En ? recipe.TitleEn : recipe.TitleId) : "Belum ditemukan";
                Label(new Rect(r.x + 86, r.y + 5, rw - 110, 34), title, 19, known ? Gold : Dim, TextAnchor.MiddleLeft, true);
                string hint = ElementName(recipe.First) + (recipe.IsFusion ? " + " + ElementName(recipe.Second) : "");
                Label(new Rect(r.x + 86, r.y + 38, rw - 110, 40), hint, 17, Cream, TextAnchor.MiddleLeft);
                k++;
            }

            if (Button(new Rect(left, 590, 130, 64), "<", BtnBrown, 20) && elementPage > 0) elementPage--;
            Label(new Rect(left+140,590,width-280,64), (elementPage+1)+"/5", 21, Gold, TextAnchor.MiddleCenter,true);
            if (Button(new Rect(left+width-130,590,130,64), ">", BtnBrown,20) && elementPage < 4) elementPage++;
        }



        void DrawLegendary(string tower,float left,float width)
        {
            int found=Live.MasteryDiscoveries(tower);
            Label(new Rect(left,200,width,50),(Loc.En?"Legendary recipes unlock at 24 discoveries":"Resep legendaris terbuka setelah 24 penemuan")+" ("+found+"/24)",20,Gold,TextAnchor.MiddleCenter,true);
            var combos=new[]{new[]{1,3,5},new[]{2,6,4},new[]{7,1,4},new[]{8,6,3}};
            for(int i=0;i<4;i++){
                var r=new Rect(left+(i%2)*width/2,265+(i/2)*135,width/2-8,120);
                Panel(r,PanelBg);
                bool known=Live.Stat(LegendaryFusion.Key(tower,i+1))>0;
                string name=LegendaryFusion.Name(i+1,Loc.En)+"  "+(known?"✓":found>=24?"◇":"–");
                Label(new Rect(r.x+10,r.y+12,r.width-20,40),name,23,known?Gold:Cream,TextAnchor.MiddleCenter,true);
                string combo=ElementName((TowerElement)combos[i][0])+" + "+ElementName((TowerElement)combos[i][1])+" + "+ElementName((TowerElement)combos[i][2]);
                Label(new Rect(r.x+10,r.y+53,r.width-20,55),combo+"\n+3% Damage • +2% Tempo",18,Cream,TextAnchor.MiddleCenter);
            }
        }
        void DrawTowerMastery(string tower, float left, float width)
        {
            int found = Live.MasteryDiscoveries(tower);
            Label(new Rect(left,202,width,44), (Loc.En ? "Discover recipes to unlock permanent elemental skills" : "Temukan resep untuk membuka keahlian elemen permanen") + " (" + found + "/36)", 19, Cream, TextAnchor.MiddleCenter);
            string[] names = Loc.En ? new[] { "Power", "Tempo", "Reach" } : new[] { "Daya", "Tempo", "Jangkauan" };
            float cw = (width - 20) / 3f;
            for (int branch=0;branch<TowerMastery.BranchCount;branch++)
            {
                float x=left+branch*(cw+10);
                int rank=Live.MasteryRank(tower,branch);
                Label(new Rect(x,250,cw,52),names[branch]+"  "+rank+"/3",23,Gold,TextAnchor.MiddleCenter,true);
                for(int tier=1;tier<=3;tier++)
                {
                    bool active=rank>=tier, ready=tier==rank+1 && TowerMastery.CanUnlock(found,branch,rank);
                    string label = (active ? "[✓] " : ready ? "[+] " : "[–] ") + "+"+tier+"%  •  "+TowerMastery.Required(branch,tier)+"/36";
                    if(Button(new Rect(x,315+(tier-1)*83,cw,72),label,active?BtnGreen:ready?BtnPurple:BtnGrey,19)&&ready) Live.UnlockMastery(tower,branch);
                }
            }
            Label(new Rect(left,575,width,60),Loc.En?"Applies to infused towers constructed in the next battle.":"Berlaku pada menara berelemen yang dibangun di pertempuran berikutnya.",18,Cream,TextAnchor.MiddleCenter);
        }
        void DrawElementPreview(ElementRecipe recipe)
        {
            Shade(.75f);
            float w=Mathf.Min(900,W-40), h=530;
            var r=new Rect(W/2-w/2,H/2-h/2,w,h);
            Panel(r,PanelBg);
            bool known=Live.Stat(ElementCatalog.DiscoveryKey(recipe))>0;
            Label(new Rect(r.x+12,r.y+18,w-24,46),known?(Loc.En?recipe.TitleEn:recipe.TitleId):"Belum ditemukan",26,Gold,TextAnchor.MiddleCenter,true);
            if(Button(new Rect(r.xMax-78,r.y+8,62,62),"X",BtnRed,20)){elementPreview=null;return;}
            float pic=Mathf.Min(300,w*.39f);
            var view=new Rect(r.x+24,r.y+76,pic,pic);
            if(known)Tex(view,TowerPortrait.Get(recipe,previewBranch),Color.white);
            else Label(view,"?",64,Dim,TextAnchor.MiddleCenter,true);
            var p=new ElementProfile(recipe.First,recipe.Second);
            string hint=ElementName(recipe.First)+(recipe.IsFusion?" + "+ElementName(recipe.Second):"");
            string info=hint+"\n\nDamage x"+p.Damage.ToString("0.00")+"   Speed x"+p.Speed.ToString("0.00")+"\nRange x"+p.Range.ToString("0.00");
            if(p.Burn>0)info+="\n"+(Loc.En?"Burn per second: ":"Bakar per detik: ")+(p.Burn*100).ToString("0")+"%";
            if(p.Slow>0)info+="\n"+(Loc.En?"Slow: ":"Lambat: ")+(p.Slow*100).ToString("0")+"%";
            if(p.Stun>0)info+="\n"+(Loc.En?"Stun (limited): ":"Stun (terbatas): ")+p.Stun.ToString("0.00")+"s";
            if(p.Shock>0)info+="\n"+(Loc.En?"Shock bonus: ":"Kilat tambahan: ")+(p.Shock*100).ToString("0")+"%";
            if(p.Purify>0)info+="\n"+(Loc.En?"Boss/shield bonus: ":"Bonus boss/perisai: ")+(p.Purify*100).ToString("0")+"%";
            if(p.Curse>0)info+="\n"+(Loc.En?"Curse bonus: ":"Kutukan tambahan: ")+(p.Curse*100).ToString("0")+"%";
            if(p.Armor>0)info+="\nArmor +"+(p.Armor*100).ToString("0")+"%";
            Label(new Rect(r.x+pic+48,r.y+84,w-pic-72,290),info,18,Cream,TextAnchor.UpperLeft,false,false,true);
            if(known && Button(new Rect(view.x,view.yMax+4,view.width*.49f,42),previewBranch==1?"A  →  B":"B  →  A",BtnPurple,17)) previewBranch=3-previewBranch;
            if(known&&Button(new Rect(view.x+view.width*.51f,view.yMax+4,view.width*.49f,42),Loc.En?"Attack":"Serang",BtnGreen,17)) TowerPortrait.PlayAttack();
            if(known) Label(new Rect(r.x+20,r.yMax-100,w-40,42), PusakaLore.Recipe(recipe,Loc.En),17,Cream,TextAnchor.MiddleCenter,false,false,true);
            Label(new Rect(r.x+20,r.yMax-55,w-40,40),known?((Loc.En?"Level 5, branch ":"Pratinjau level 5, cabang ")+(previewBranch==1?"A":"B")):(Loc.En?"Infuse in battle to unlock the 3D model.":"Lakukan infus di pertempuran untuk membuka model 3D."),17,Dim,TextAnchor.MiddleCenter,false,false,true);
        }

        // =================================================================== SETELAN
        void DrawSimpanan(float x, float y, float bw, float bh, float gap)
        {
            // isi diberi jarak dari bingkai ukir (±40) dan judul di bawah mahkota Garuda
            float PH = CloudSync.Available ? 380f : 330f; const float pad = 42f;
            Panel(new Rect(x, y, bw, PH), new Color(0.12f, 0.09f, 0.07f, 0.75f));
            float cx = x + pad, cw = bw - pad * 2, cy = y + 44;
            Label(new Rect(cx, cy, cw, 36), "Simpanan Progres", 24, Gold, TextAnchor.MiddleCenter, true, true);
            cy += 40;
            bool ok = CloudSync.State == CloudState.Tersinkron;
            bool warn = CloudSync.State == CloudState.Offline || CloudSync.State == CloudState.BelumMasuk;
            Label(new Rect(cx, cy, cw, 48), CloudSync.StatusText, 18,
                ok ? new Color(0.6f, 0.95f, 0.6f) : warn ? new Color(1f, 0.78f, 0.5f) : Cream, TextAnchor.MiddleCenter, true, true, true);
            cy += 54;
            bool working = CloudSync.State == CloudState.Menghubungkan || CloudSync.State == CloudState.Menyinkron;
            // tanpa Google Play Games tidak ada tombol mati yang membingungkan: status di atas sudah menjelaskan
            if (CloudSync.Available)
            {
                var br = new Rect(cx, cy, cw, 58);
                if (!CloudSync.SignedIn)
                {
                    if (Button(br, "Masuk Google Play Games", BtnGreen, 20, !working)) CloudSync.SignIn(true);
                }
                else if (Button(br, working ? "Menyinkronkan..." : "Sinkronkan Sekarang", BtnBlue, 20, !working)) CloudSync.PushNow();
                cy += 66;
            }
            Label(new Rect(cx, cy, cw, y + PH - 40 - cy),
                "Progres selalu tersimpan di HP, juga saat offline. Setelah masuk Google Play Games, progres dicadangkan ke akun Google dan dipulihkan otomatis saat pindah HP atau instal ulang.",
                16, Cream, TextAnchor.UpperCenter, false, true, true);

            y += PH + gap * 2;
            string rl = resetConfirm == 0 ? "Hapus Semua Progres" : resetConfirm == 1 ? "Yakin? Ketuk lagi" : "BENAR-BENAR YAKIN?";
            if (Button(new Rect(x, y, bw, bh), rl, BtnRed, 22))
            {
                resetConfirm++;
                if (resetConfirm >= 3) { Meta.ResetAll(); resetConfirm = 0; Toast("Progres dihapus"); }
            }
            if (resetConfirm > 0)
                Label(new Rect(x, y + bh + 6, bw, 48), "Menghapus progres di HP ini dan di cloud.", 17, new Color(1f, 0.6f, 0.5f), TextAnchor.UpperCenter, false, true, true);
        }

        void SetMasterVolume(float v, bool battle)
        {
            bool on = v > 0f;
            if (on) Sfx.Master = v;
            if (on == Sfx.Enabled) return;
            Sfx.Enabled = on; Meta.Data.sfx = on; Meta.Save();
            if (on) Sfx.I.SetMusic(battle); else Sfx.I.StopMusic();
        }

        bool resumeLater;   // pemain memilih "Nanti": tidak ditanya lagi sampai game dibuka ulang

        /// <summary>Tawaran melanjutkan pertempuran yang terputus (game ditutup Android di tengah stage).</summary>
        bool DrawResumePopup()
        {
            var p = BattleSave.Pending;
            if (p == null || resumeLater) return false;
            Shade(0.6f);
            var st = DB.Stages[p.stage];
            var r = new Rect(W / 2 - 310, H / 2 - 170, 620, 340);
            Panel(r, PanelBg);
            Label(new Rect(r.x + 30, r.y + 34, r.width - 60, 46), "Lanjutkan pertempuran?", 32, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x + 30, r.y + 88, r.width - 60, 34), st.name, 26, Cream, TextAnchor.MiddleCenter, true, true);
            string wave = Loc.En ? "Wave " + (p.wave + 2) : "Gelombang " + (p.wave + 2);
            if (!st.endless) wave += "/" + st.waveCount;
            Label(new Rect(r.x + 30, r.y + 126, r.width - 60, 30), wave + "   •   " + (Loc.En ? "Lives " : "Nyawa ") + p.lives + "/" + p.maxLives + "   •   " + (Loc.En ? "Gold " : "Emas ") + p.gold, 21, Cream, TextAnchor.MiddleCenter);
            Label(new Rect(r.x + 30, r.y + 160, r.width - 60, 30), "Memulai stage lain akan menghapus pertempuran ini.", 20, Dim, TextAnchor.MiddleCenter);
            if (Button(new Rect(r.x + 44, r.yMax - 118, 250, 88), "Nanti", BtnBrown, 24)) resumeLater = true;
            if (Button(new Rect(r.xMax - 294, r.yMax - 118, 250, 88), "Lanjutkan", BtnGreen, 26) && !g.ResumeBattle()) BattleSave.Clear();
            return true;
        }

        void DrawSetelan()
        {
            Shade(0.5f);
            Title("Setelan");
            if (BackButton()) { resetConfirm = 0; g.Go(GameScreen.Menu); }
            // bahasa (pojok kanan atas; label sengaja dwibahasa, tidak diterjemahkan Loc)
            if (Button(new Rect(W - 296, 12, 276, 56), Loc.En ? "Language: English" : "Bahasa: Indonesia", BtnBlue, 20))
                Loc.Set(!Loc.En);
            // dua kolom: kiri setelan perangkat, kanan simpanan progres (lokal + cloud)
            float x = W / 2 - 480, y = 120, bw = 460, bh = 62, gap = 14;
            float hw = (bw - 10) / 2, x2 = x + hw + 10;
            float sv = Sfx.Enabled ? Sfx.Master : 0f, nv = SliderRow(new Rect(x, y, hw, bh), "Suara", sv);
            if (nv != sv) SetMasterVolume(nv, false);
            float mu = Sfx.MusicEnabled ? Sfx.MusicLevel : 0f, nm = SliderRow(new Rect(x2, y, hw, bh), "Musik", mu);
            if (nm != mu)
            {
                bool was = Sfx.MusicEnabled;
                if (nm > 0f) Sfx.MusicLevel = nm;
                if (was != nm > 0f) { Sfx.MusicEnabled = nm > 0f; Sfx.I.SetMusic(false); }
            }
            y += bh + gap;
            // urutan tombol: Otomatis -> Tinggi -> Sedang -> Rendah (nilai simpanan 3 = Sedang demi kompatibilitas)
            string[] gm = { "Otomatis", "Tinggi", "Rendah (hemat baterai)", "Sedang" };
            int[] next = { 1, 3, 0, 2 };
            if (ValueRow(new Rect(x, y, bw, bh), "Grafis", gm[Mathf.Clamp(Meta.Data.graphics, 0, 3)]))
                g.SetGraphicsMode(next[Mathf.Clamp(Meta.Data.graphics, 0, 3)]);
            y += bh + gap;
            if (ToggleRow(new Rect(x, y, hw, bh), "Getar", Haptics.Enabled)) Haptics.Enabled = !Haptics.Enabled;
            if (ToggleRow(new Rect(x2, y, hw, bh), "Guncangan", Cinema.Motion)) Cinema.Motion = !Cinema.Motion;
            y += bh + gap;
            if (ToggleRow(new Rect(x, y, hw, bh), "Angka Damage", Meta.Data.dmgNumbers))
            {
                Meta.Data.dmgNumbers = !Meta.Data.dmgNumbers; Fx.DamageNumbers = Meta.Data.dmgNumbers; Meta.Save();
            }
            if (ToggleRow(new Rect(x2, y, hw, bh), "Pengingat", Meta.Data.notif))
            { Meta.Data.notif = !Meta.Data.notif; Meta.Save(); if (!Meta.Data.notif) Notif.Clear(); }
            y += bh + gap;
            if (ToggleRow(new Rect(x, y, hw, bh), "Tampilkan FPS", Meta.Data.showFps))
            { Meta.Data.showFps = !Meta.Data.showFps; Meta.Save(); }
            if (Button(new Rect(x2, y, hw, bh), "Ulangi Tutorial", BtnBrown, 18)) { Meta.Data.tutorialDone = false; Meta.Save(); Toast("Tutorial aktif lagi di stage 1"); }
            y += bh + gap;
            if (Button(new Rect(x, y, hw, bh), "Uji Performa", BtnBrown, 18)) { PerfTest.Start(g); return; }
            if (Button(new Rect(x2, y, hw, bh), "Aksesibilitas", BtnBlue, 18)) { accessPage = true; return; }

            DrawSimpanan(W / 2 + 20, 120, bw, bh, gap);
            Label(new Rect(0, H - 60, W, 30), "Nusantara TD  •  Versi " + Application.version, 16, Dim, TextAnchor.MiddleCenter, false, true, true);
        }
    }
}



