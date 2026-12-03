using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Layar menu: utama, peta stage, persiapan, Pusaka, hero, misi, toko, bestiari, setelan.</summary>
    public partial class UI
    {
        int bestiSel;
        int resetConfirm;

        // =================================================================== MENU UTAMA
        void DrawMenu()
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.15f));
            float t = Time.unscaledTime;
            Label(new Rect(60, 60 + Mathf.Sin(t * 1.5f) * 4, 700, 90), "NUSANTARA", 84, Gold, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(66, 146, 700, 50), "TOWER DEFENSE", 40, Cream, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(68, 196, 700, 34), "Lawan makhluk gaib, lindungi desa-desa Nusantara!", 20, Cream, TextAnchor.MiddleLeft, false, true);
            Currency(W - 24, 24);

            float x = 64, y = 262, bw = 360, bh = 60, gap = 10;
            if (Button(new Rect(x, y, bw, bh + 10), "MAIN", BtnRed, 30)) g.Go(GameScreen.Peta);
            y += bh + 10 + gap;
            if (Button(new Rect(x, y, bw / 2 - 5, bh), "Hero", BtnBlue, 22)) g.Go(GameScreen.Hero);
            if (Button(new Rect(x + bw / 2 + 5, y, bw / 2 - 5, bh), "Pusaka", BtnPurple, 22)) g.Go(GameScreen.Pusaka);
            y += bh + gap;
            int claim = Meta.ClaimableQuests;
            if (Button(new Rect(x, y, bw / 2 - 5, bh), "Misi Harian", BtnGreen, 20)) g.Go(GameScreen.Misi);
            if (claim > 0)
            {
                Tex(new Rect(x + bw / 2 - 30, y - 8, 30, 30), Icons.Circle, new Color(0.9f, 0.15f, 0.15f));
                Label(new Rect(x + bw / 2 - 30, y - 8, 30, 30), claim.ToString(), 16, Color.white, TextAnchor.MiddleCenter, true);
            }
            if (Button(new Rect(x + bw / 2 + 5, y, bw / 2 - 5, bh), "Toko", BtnBrown, 22)) g.Go(GameScreen.Toko);
            y += bh + gap;
            if (Button(new Rect(x, y, bw / 2 - 5, bh), "Bestiari", BtnBrown, 22)) g.Go(GameScreen.Bestiari);
            if (Button(new Rect(x + bw / 2 + 5, y, bw / 2 - 5, bh), "Setelan", BtnGrey, 22)) g.Go(GameScreen.Setelan);

            var hd = DB.Hero(Meta.Data.selectedHero);
            var hr = new Rect(W - 300, H - 230, 276, 206);
            Panel(hr, new Color(0, 0, 0, 0.5f));
            Icon(new Rect(hr.x + 8, hr.y + 8, 130, 130), "h_" + hd.id);
            Label(new Rect(hr.x + 140, hr.y + 20, 130, 30), hd.name, 22, Gold, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(hr.x + 140, hr.y + 50, 130, 26), "Level " + Meta.HeroLevel(hd.id), 18, Cream, TextAnchor.MiddleLeft, false, true);
            Label(new Rect(hr.x + 12, hr.y + 146, 256, 52), "Total musuh dikalahkan: " + Meta.Data.totalKills.ToString("N0"), 16, Dim, TextAnchor.MiddleLeft, false, true, true);
        }

        // =================================================================== PETA STAGE (10 bab x 10 stage)
        int petaChapter = -1;

        void DrawPeta()
        {
            Shade(0.35f);
            Title("Pilih Stage");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);

            int nCh = DB.Chapters.Count;
            if (petaChapter < 0 || petaChapter >= nCh)
            {
                var cur = DB.Stages[Mathf.Clamp(g.selStage, 0, DB.Stages.Count - 1)];
                petaChapter = cur.chapterIndex >= 0 ? cur.chapterIndex : Mathf.Clamp(DB.Stages[Mathf.Clamp(Meta.Data.unlockedStage, 0, DB.Stages.Count - 1)].chapterIndex, 0, nCh - 1);
            }
            var ch = DB.Chapters[petaChapter];

            // judul bab + panah ganti bab
            float cw = 214, chh = 176, gap = 16;
            float total = 5 * cw + 4 * gap;
            float x0 = W / 2 - total / 2;
            var head = new Rect(x0, 96, total, 72);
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
                StageCard(new Rect(x0 + (i % 5) * (cw + gap), 186 + (i / 5) * (chh + gap), cw, chh), DB.Stages[si]);
            }

            // titik bab + mode tanpa akhir
            float dy = 186 + 2 * (chh + gap) + 6;
            float dw = 30, dx = W / 2 - nCh * dw / 2;
            for (int c = 0; c < nCh; c++)
            {
                bool open = DB.Chapters[c].firstStage <= Meta.Data.unlockedStage;
                var dr = new Rect(dx + c * dw + 4, dy + 8, dw - 8, dw - 8);
                Fill(dr, c == petaChapter ? Gold : open ? Cream : new Color(0.35f, 0.32f, 0.3f));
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
                Label(r, "Terkunci", 22, Dim, TextAnchor.MiddleCenter, true);
                Label(new Rect(r.x, r.y + 14, r.width, 24), st.name, 16, new Color(0.5f, 0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                if (st.bossStage) Label(new Rect(r.x, r.yMax - 40, r.width, 26), "BOSS", 18, new Color(0.7f, 0.4f, 0.35f), TextAnchor.MiddleCenter, true);
                return;
            }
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

        // =================================================================== PERSIAPAN
        void DrawPersiapan()
        {
            var st = DB.Stages[g.selStage];
            Shade(0.45f);
            Title(st.name);
            if (BackButton()) g.Go(GameScreen.Peta);
            Currency(W - 24, 24);

            float pw = 1100, x0 = W / 2 - pw / 2;
            var r = new Rect(x0, 92, pw, 568);
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
            Label(new Rect(r.x + 24, r.y + 16, pw - 48, 56), st.desc, 19, Cream, TextAnchor.UpperLeft, false, false, true);
            string info = st.endless ? "Gelombang tanpa akhir  •  Emas awal " + st.startGold : st.chapter + "  •  " + st.waveCount + " gelombang  •  Emas awal " + st.startGold + "  •  " + st.paths.Count + " jalur";
            Label(new Rect(r.x + 24, r.y + 72, pw - 48, 26), info, 17, Gold, TextAnchor.MiddleLeft, true);

            // tingkat kesulitan
            Label(new Rect(r.x + 24, r.y + 110, 300, 26), "Tingkat Kesulitan", 19, Gold, TextAnchor.MiddleLeft, true);
            string[] dn = { "Santai", "Normal", "Neraka" };
            string[] dd = { "Musuh lebih lemah, +10 nyawa. Maks 2 bintang.", "Pengalaman seimbang.", "Musuh +20% HP & lebih banyak, hanya 10 nyawa. Bonus bintang tengkorak!" };
            Color[] dc = { BtnGreen, BtnBlue, BtnRed };
            for (int i = 0; i < 3; i++)
            {
                var br = new Rect(r.x + 24 + i * 180, r.y + 140, 170, 54);
                if (Button(br, dn[i], (int)g.selDiff == i ? dc[i] : BtnGrey, 21)) g.selDiff = (Difficulty)i;
            }
            Label(new Rect(r.x + 24, r.y + 198, 540, 26), dd[(int)g.selDiff], 16, Dim, TextAnchor.MiddleLeft);

            // hero
            Label(new Rect(r.x + 24, r.y + 236, 300, 26), "Hero", 19, Gold, TextAnchor.MiddleLeft, true);
            float hx = r.x + 24;
            foreach (var h in DB.Heroes)
            {
                bool own = Meta.Data.heroes.Contains(h.id);
                var hr = new Rect(hx, r.y + 266, 120, 130);
                bool sel = Meta.Data.selectedHero == h.id;
                if (Button(hr, "", sel ? BtnGreen : own ? BtnBrown : BtnGrey, 16, own)) { Meta.Data.selectedHero = h.id; Meta.Save(); }
                Icon(new Rect(hr.x + 10, hr.y + 4, 100, 92), "h_" + h.id);
                Label(new Rect(hr.x, hr.yMax - 34, hr.width, 26), own ? h.name + " L" + Meta.HeroLevel(h.id) : "Terkunci", 16, own ? Cream : Dim, TextAnchor.MiddleCenter, true, true);
                hx += 130;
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

            if (Button(new Rect(r.xMax - 340, r.yMax - 84, 316, 72), "BERTEMPUR!", BtnRed, 30)) g.StartBattle();
        }

        // =================================================================== PUSAKA
        void DrawPusaka()
        {
            Shade(0.5f);
            Title("Pusaka Leluhur");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            Label(new Rect(0, 82, W, 30), "Gunakan bintang dari stage untuk membuka kekuatan permanen. Reset kapan saja tanpa biaya.", 17, Cream, TextAnchor.MiddleCenter, false, true);

            int cols = Meta.Categories.Length;
            float cw = Mathf.Min(196, (W - 80) / cols - 10), ch = 132, gap = 10;
            float total = cols * cw + (cols - 1) * gap;
            float x0 = W / 2 - total / 2;
            for (int c = 0; c < cols; c++)
            {
                string cat = Meta.Categories[c];
                float x = x0 + c * (cw + gap);
                Label(new Rect(x, 120, cw, 34), cat, 22, Gold, TextAnchor.MiddleCenter, true, true);
                for (int tier = 1; tier <= 3; tier++)
                {
                    var u = Meta.Upgrades.Find(q => q.cat == cat && q.tier == tier);
                    if (u == null) continue;
                    var r = new Rect(x, 160 + (tier - 1) * (ch + gap), cw, ch);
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
                    Label(new Rect(r.x + 8, r.y + 8, r.width - 16, 26), u.name, 17, Cream, TextAnchor.MiddleCenter, true, true);
                    Label(new Rect(r.x + 8, r.y + 34, r.width - 16, 62), u.desc, 16, Cream, TextAnchor.UpperCenter, false, false, true);
                    if (owned) Label(new Rect(r.x, r.yMax - 34, r.width, 26), "DIMILIKI", 16, Gold, TextAnchor.MiddleCenter, true, true);
                    else
                    {
                        Tex(new Rect(r.x + r.width / 2 - 24, r.yMax - 34, 24, 24), Icons.Star, Gold);
                        Label(new Rect(r.x + r.width / 2 + 4, r.yMax - 36, 40, 28), u.cost.ToString(), 20, Cream, TextAnchor.MiddleLeft, true, true);
                    }
                }
            }
            if (Button(new Rect(W / 2 - 130, H - 84, 260, 60), "Reset Pusaka", BtnRed, 20, Meta.Data.upgrades.Count > 0)) { Meta.ResetUpgrades(); Toast("Bintang dikembalikan"); }
        }

        // =================================================================== HERO
        void DrawHeroes()
        {
            Shade(0.5f);
            Title("Hero");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            float cw = 370, ch = 590, gap = 20;
            float x0 = W / 2 - (3 * cw + 2 * gap) / 2;
            for (int i = 0; i < DB.Heroes.Count; i++)
            {
                var h = DB.Heroes[i];
                var r = new Rect(x0 + i * (cw + gap), 96, cw, ch);
                bool own = Meta.Data.heroes.Contains(h.id);
                bool sel = Meta.Data.selectedHero == h.id;
                Panel(r, sel ? new Color(0.2f, 0.3f, 0.16f, 0.95f) : new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
                Panel(new Rect(r.x + 85, r.y + 14, 200, 190), new Color(0, 0, 0, 0.3f), false);
                Icon(new Rect(r.x + 90, r.y + 18, 190, 180), "h_" + h.id);
                Label(new Rect(r.x, r.y + 208, cw, 36), h.name, 30, Gold, TextAnchor.MiddleCenter, true, true);
                Label(new Rect(r.x, r.y + 242, cw, 24), h.title, 17, Cream, TextAnchor.MiddleCenter, false, true);
                int lvl = Meta.HeroLevel(h.id);
                int xp = Meta.HeroXp(h.id);
                float frac = lvl >= 10 ? 1f : (xp - Meta.XpForLevel(lvl)) / (float)Mathf.Max(1, Meta.XpForLevel(lvl + 1) - Meta.XpForLevel(lvl));
                Label(new Rect(r.x + 24, r.y + 272, 120, 24), "Level " + lvl, 18, Cream, TextAnchor.MiddleLeft, true);
                Bar(new Rect(r.x + 130, r.y + 280, cw - 154, 10), frac, Gold, new Color(0, 0, 0, 0.6f));
                float m = 1f + 0.1f * (lvl - 1);
                string stats = "HP " + Mathf.RoundToInt(h.hp * m) + "   Serang " + Mathf.RoundToInt(h.dmg * m) + "   Armor " + Mathf.RoundToInt(h.armor * 100) + "%\n" + (h.ranged ? "Jarak jauh (bisa menembak musuh terbang)" : "Jarak dekat (menghadang musuh)");
                Label(new Rect(r.x + 24, r.y + 298, cw - 48, 44), stats, 16, Cream, TextAnchor.UpperLeft, false, false, true);
                Label(new Rect(r.x + 24, r.y + 344, cw - 48, 84), "<b><color=#ffd34a>" + h.skillName + "</color></b> (" + h.skillCd + " dtk): " + h.skillDesc, 16, Cream, TextAnchor.UpperLeft, false, false, true);
                Label(new Rect(r.x + 24, r.y + 430, cw - 48, 60), h.lore, 16, Dim, TextAnchor.UpperLeft, false, false, true);
                var br = new Rect(r.x + 40, r.yMax - 74, cw - 80, 58);
                if (own)
                {
                    if (Button(br, sel ? "Dipilih" : "Pilih", sel ? BtnGreen : BtnBlue, 22, !sel)) { Meta.Data.selectedHero = h.id; Meta.Save(); }
                }
                else
                {
                    bool afford = Meta.Data.kepeng >= h.unlockCost;
                    if (Button(br, "Rekrut  " + h.unlockCost + " kepeng", BtnRed, 20, true))
                    {
                        if (!afford) Toast("Kepeng tidak cukup");
                        else { Meta.Data.kepeng -= h.unlockCost; Meta.Data.heroes.Add(h.id); Meta.Data.selectedHero = h.id; Meta.Save(); Sfx.Play("levelup"); Toast(h.name + " bergabung!"); }
                    }
                }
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
                Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.93f));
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
        void DrawToko()
        {
            Shade(0.5f);
            Title("Toko Kepeng");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            float cw = 330, ch = 300, gap = 24;
            float x0 = W / 2 - (3 * cw + 2 * gap) / 2;
            ShopItem(new Rect(x0, 130, cw, ch), "Jimat Emas", "+150 emas awal di satu stage.\nDimiliki: " + Meta.Data.jimatEmas, 80, Icons.Coin, Gold, () => Meta.Data.jimatEmas++);
            ShopItem(new Rect(x0 + cw + gap, 130, cw, ch), "Jimat Nyawa", "+5 nyawa di satu stage.\nDimiliki: " + Meta.Data.jimatNyawa, 80, Icons.Heart, new Color(0.95f, 0.3f, 0.35f), () => Meta.Data.jimatNyawa++);
            ShopItem(new Rect(x0 + 2 * (cw + gap), 130, cw, ch), "Paket Sesajen", "3 Jimat Emas + 3 Jimat Nyawa.\nHemat 80 kepeng!", 400, Icons.Star, Gold, () => { Meta.Data.jimatEmas += 3; Meta.Data.jimatNyawa += 3; });
            Label(new Rect(0, 460, W, 60), "Dapatkan kepeng dengan menyelesaikan stage, misi harian, dan mode Malam Satu Suro.\nHero baru bisa direkrut di menu Hero.", 18, Cream, TextAnchor.MiddleCenter, false, true, true);
            if (Button(new Rect(W / 2 - 150, 540, 300, 60), "Lihat Hero", BtnBlue, 22)) g.Go(GameScreen.Hero);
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
                Meta.Data.kepeng -= cost; give(); Meta.Save(); Sfx.Play("koin"); Toast(name + " dibeli!");
            }
        }

        // =================================================================== BESTIARI
        void DrawBestiari()
        {
            Shade(0.5f);
            Title("Bestiari Gaib");
            if (BackButton()) g.Go(GameScreen.Menu);
            float x0 = Mathf.Max(30, W / 2 - 600), y0 = 110, cs = 104;
            for (int i = 0; i < DB.EnemyList.Count; i++)
            {
                var e = DB.EnemyList[i];
                var r = new Rect(x0 + (i % 5) * (cs + 8), y0 + (i / 5) * (cs + 8), cs, cs);
                bool seen = Meta.Data.seen.Contains(e.id);
                if (Button(r, "", bestiSel == i ? BtnGreen : e.boss ? new Color(0.4f, 0.12f, 0.1f) : BtnBrown, 16)) bestiSel = i;
                if (seen) Icon(new Rect(r.x + 6, r.y + 4, cs - 12, cs - 12), "e_" + e.id);
                else Label(r, "?", 40, Dim, TextAnchor.MiddleCenter, true);
            }
            var d = DB.EnemyList[Mathf.Clamp(bestiSel, 0, DB.EnemyList.Count - 1)];
            bool s2 = Meta.Data.seen.Contains(d.id);
            var pr = new Rect(x0 + 5 * (cs + 8) + 20, y0, Mathf.Min(620, W - (x0 + 5 * (cs + 8) + 50)), 500);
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

        // =================================================================== SETELAN
        void DrawSimpanan(float x, float y, float bw, float bh, float gap)
        {
            Panel(new Rect(x, y, bw, 310), new Color(0.12f, 0.09f, 0.07f, 0.75f));
            Label(new Rect(x + 16, y + 8, bw - 32, 40), "Simpanan Progres", 26, Gold, TextAnchor.MiddleLeft, true, true);
            bool ok = CloudSync.State == CloudState.Tersinkron;
            bool warn = CloudSync.State == CloudState.Offline || CloudSync.State == CloudState.BelumMasuk;
            Label(new Rect(x + 16, y + 50, bw - 32, 56), CloudSync.StatusText, 19,
                ok ? new Color(0.6f, 0.95f, 0.6f) : warn ? new Color(1f, 0.75f, 0.45f) : Cream, TextAnchor.MiddleLeft, true, false, true);
            var br = new Rect(x + 16, y + 112, bw - 32, bh);
            bool working = CloudSync.State == CloudState.Menghubungkan || CloudSync.State == CloudState.Menyinkron;
            if (!CloudSync.Available) Button(br, "Google Play Games tidak aktif", BtnGrey, 20, false);
            else if (!CloudSync.SignedIn)
            {
                if (Button(br, "Masuk Google Play Games", BtnGreen, 22, !working)) CloudSync.SignIn(true);
            }
            else if (Button(br, working ? "Menyinkronkan..." : "Sinkronkan Sekarang", BtnBlue, 22, !working)) CloudSync.PushNow();
            Label(new Rect(x + 16, y + 112 + bh + 8, bw - 32, 116),
                "Progres selalu tersimpan di HP, juga saat offline. Setelah masuk Google Play Games, progres dicadangkan ke akun Google dan dipulihkan otomatis saat pindah HP atau instal ulang.",
                17, Dim, TextAnchor.UpperLeft, false, false, true);

            y += 310 + gap * 2;
            string rl = resetConfirm == 0 ? "Hapus Semua Progres" : resetConfirm == 1 ? "Yakin? Ketuk lagi" : "BENAR-BENAR YAKIN?";
            if (Button(new Rect(x, y, bw, bh), rl, BtnRed, 22))
            {
                resetConfirm++;
                if (resetConfirm >= 3) { Meta.ResetAll(); resetConfirm = 0; Toast("Progres dihapus"); }
            }
            if (resetConfirm > 0)
                Label(new Rect(x, y + bh + 6, bw, 48), "Menghapus progres di HP ini dan di cloud.", 17, new Color(1f, 0.6f, 0.5f), TextAnchor.UpperCenter, false, true, true);
        }

        void DrawSetelan()
        {
            Shade(0.5f);
            Title("Setelan");
            if (BackButton()) { resetConfirm = 0; g.Go(GameScreen.Menu); }
            // dua kolom: kiri setelan perangkat, kanan simpanan progres (lokal + cloud)
            float x = W / 2 - 480, y = 120, bw = 460, bh = 62, gap = 14;
            if (Button(new Rect(x, y, bw, bh), "Suara & Musik: " + (Sfx.Enabled ? "Nyala" : "Mati"), BtnBrown, 22))
            {
                Sfx.Enabled = !Sfx.Enabled; Meta.Data.sfx = Sfx.Enabled; Meta.Save();
                if (Sfx.Enabled) Sfx.I.SetMusic(false); else Sfx.I.StopMusic();
            }
            y += bh + gap;
            string[] gm = { "Otomatis", "Tinggi", "Rendah (hemat baterai)" };
            if (Button(new Rect(x, y, bw, bh), "Grafis: " + gm[Mathf.Clamp(Meta.Data.graphics, 0, 2)], BtnBrown, 20))
                g.SetGraphicsMode((Meta.Data.graphics + 1) % 3);
            y += bh + gap;
            if (Button(new Rect(x, y, bw, bh), "Tampilkan FPS: " + (Meta.Data.showFps ? "Nyala" : "Mati"), BtnBrown, 22))
            { Meta.Data.showFps = !Meta.Data.showFps; Meta.Save(); }
            y += bh + gap;
            if (Button(new Rect(x, y, bw, bh), "Angka Damage: " + (Meta.Data.dmgNumbers ? "Nyala" : "Mati"), BtnBrown, 22))
            {
                Meta.Data.dmgNumbers = !Meta.Data.dmgNumbers; Fx.DamageNumbers = Meta.Data.dmgNumbers; Meta.Save();
            }
            y += bh + gap;
            if (Button(new Rect(x, y, bw, bh), "Ulangi Tutorial", BtnBlue, 22)) { Meta.Data.tutorialDone = false; Meta.Save(); Toast("Tutorial aktif lagi di stage 1"); }

            DrawSimpanan(W / 2 + 20, 120, bw, bh, gap);
            Label(new Rect(0, H - 90, W, 60), "Nusantara TD  •  Semua model 3D, suara, dan musik gamelan dibuat dari kode.\nVersi " + Application.version, 16, Dim, TextAnchor.MiddleCenter, false, true, true);
        }
    }
}
