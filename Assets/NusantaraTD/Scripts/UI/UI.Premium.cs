using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Toko Premium (Google Play), layar Endless Nusantara, dan pilihan berkah di tengah pertempuran.</summary>
    public partial class UI
    {
        static string T(string id, string en) => Loc.En ? en : id;

        // ================================================================== TOKO PREMIUM
        void DrawPremiumShop()
        {
            if (BackButton()) { premiumShop = false; return; }
            const int cols = 4;
            float gap = 14, cw = Mathf.Min(330, (W - 48 - (cols - 1) * gap) / cols), ch = 264;
            float x0 = W / 2 - (cols * cw + (cols - 1) * gap) / 2, y0 = 150;
            for (int i = 0; i < PaidStore.Products.Count; i++)
                PremiumCard(new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + gap), cw, ch), PaidStore.Products[i]);

            // kotak terakhir: janji toko & pemulihan pembelian
            int n = PaidStore.Products.Count;
            var r = new Rect(x0 + (n % cols) * (cw + gap), y0 + (n / cols) * (ch + gap), cw, ch);
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.8f));
            Label(new Rect(r.x + 26, r.y + 34, cw - 52, 146),
                T("Sekali beli, selamanya. Tanpa undian. Iklan hanya bila kamu memilihnya. Semua stage bisa ditamatkan gratis. Hero khusus setara hero biasa.",
                  "Buy once, keep forever. No random boxes. Ads only when you choose one. Every stage can be beaten for free. Special heroes match regular ones."),
                18, Cream, TextAnchor.UpperLeft, false, false, true);
            if (Button(new Rect(r.x + 24, r.yMax - 80, cw - 48, 58), PaidStore.Busy ? T("Memeriksa…", "Checking…") : T("Pulihkan pembelian", "Restore purchases"), BtnBrown, 18, !PaidStore.Busy))
                PaidStore.Refresh();
        }

        void PremiumCard(Rect r, PaidProduct p)
        {
            bool own = PaidStore.Owned(p);
            Panel(r, own ? new Color(0.2f, 0.3f, 0.16f, 0.95f) : new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.94f));
            // gambar isi paket
            var art = new Rect(r.x + 24, r.y + 20, r.width - 48, 84);
            if (p.heroes.Length > 0)
            {
                float s = p.heroes.Length == 1 ? 96 : 84;
                for (int i = 0; i < p.heroes.Length; i++)
                    Icon(new Rect(art.center.x - s * p.heroes.Length / 2 + i * s, art.y - 4, s, s), "h_" + p.heroes[i]);
            }
            else if (p.skins.Length > 0)
            {
                float s = p.skins.Length == 1 ? 80 : Mathf.Min(66, art.width / p.skins.Length);
                for (int i = 0; i < p.skins.Length; i++)
                    SkinSwatch(new Rect(art.center.x - s * p.skins.Length / 2 + i * s, art.y + (84 - s) / 2, s, s), Live.Skin(p.skins[i]));
            }
            else Label(art, "∞", 84, Gold, TextAnchor.MiddleCenter, true, true);

            Label(new Rect(r.x + 20, r.y + 106, r.width - 40, 30), p.Name, 22, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x + 22, r.y + 136, r.width - 44, 60), p.Desc, 16, Cream, TextAnchor.UpperCenter, false, false, true);

            // coba / lihat dulu sebelum membeli
            bool look = p.heroes.Length == 1 || p.skins.Length > 0;
            float bw = look ? (r.width - 48) * 0.36f : 0f;
            if (look && Button(new Rect(r.x + 20, r.yMax - 64, bw, 50), p.heroes.Length == 1 ? T("Coba", "Try") : "3D", BtnBlue, 18))
            {
                if (p.heroes.Length == 1) { g.TryHero(p.heroes[0]); return; }
                shopSkinPreview = Live.Skin(p.skins[premiumSkinTurn++ % p.skins.Length]);
                return;
            }
            var br = new Rect(r.x + 20 + (look ? bw + 8 : 0), r.yMax - 64, r.width - 40 - (look ? bw + 8 : 0), 50);
            string price = PaidStore.Price(p.id);
            if (own) Label(br, T("Dimiliki", "Owned"), 20, Gold, TextAnchor.MiddleCenter, true);
            else if (PaidStore.Busy) Label(br, T("Memeriksa…", "Checking…"), 17, Cream, TextAnchor.MiddleCenter);
            else if (string.IsNullOrEmpty(price)) Label(br, T("Belum tersedia", "Not available"), 17, Dim, TextAnchor.MiddleCenter);
            else if (Button(br, price, BtnGreen, 20)) PaidStore.Buy(p.id);
        }

        // ================================================================== IKLAN BERHADIAH
        /// <summary>Tombol sukarela di layar hasil: tonton iklan, kepeng pertempuran ini dilipatduakan.</summary>
        void DrawAdButton(Battle b)
        {
            var r = new Rect(W - 276, 96, 252, 78);
            if (b.kepengDoubled)
            {
                Label(r, T("Kepeng x2 diterima!", "Kepeng doubled!"), 20, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true, true);
                return;
            }
            if (!Ads.CanDouble(b)) return;
            if (Button(r, T("Tonton iklan\nKepeng x2", "Watch an ad\nKepeng x2"), BtnGreen, 20)) Ads.ShowDouble(b);
            Label(new Rect(r.x, r.yMax + 2, r.width, 26), T("Sisa hari ini: ", "Left today: ") + Ads.LeftToday, 16, Cream, TextAnchor.MiddleCenter, false, true);
        }

        // ================================================================== KODE PENINJAU
        int versionTaps;
        TouchScreenKeyboard reviewKeys;
        void DrawReviewEntry(Rect version)
        {
            if (GUI.Button(S(version), GUIContent.none, GUIStyle.none) && ++versionTaps >= 5)
            {
                versionTaps = 0;
                reviewKeys = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.ASCIICapable, false, false, false, false, T("Kode peninjau", "Review code"));
            }
            if (reviewKeys == null || reviewKeys.status == TouchScreenKeyboard.Status.Visible) return;
            if (reviewKeys.status == TouchScreenKeyboard.Status.Done)
                Toast(PaidStore.RedeemReview(reviewKeys.text) ? T("Semua isi terbuka", "All content unlocked") : T("Kode salah", "Wrong code"));
            reviewKeys = null;
        }

        // ================================================================== ENDLESS NUSANTARA
        void DrawEndless()
        {
            Shade(0.5f);
            Title("Endless Nusantara");
            if (BackButton()) g.Go(GameScreen.Peta);
            Currency(W - 24, 24);
            Label(new Rect(W / 2 - 560, 88, 1120, 50),
                T("Bertahan selama mungkin. Pilih satu berkah tiap 5 gelombang, hadapi boss tiap 10. Target 10, 20, 30, dan 40 gelombang memberi hadiah sekali per wilayah.",
                  "Survive as long as you can. Pick a blessing every 5 waves, face a boss every 10. Reaching 10, 20, 30 and 40 waves pays a one-time prize per region."),
                17, Cream, TextAnchor.MiddleCenter, false, true, true);

            const int cols = 4;
            float gap = 14, cw = Mathf.Min(330, (W - 48 - (cols - 1) * gap) / cols), ch = 168;
            float x0 = W / 2 - (cols * cw + (cols - 1) * gap) / 2, y0 = 148;
            Rect Cell(int i) => new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + gap), cw, ch);

            // Malam Satu Suro: gratis, peta khusus
            var suro = DB.Stages[DB.Stages.Count - 1];
            if (EndlessCard(Cell(0), suro.name, suro.theme, Meta.Data.endlessBest, -1, true)) { g.selStage = suro.index; g.Go(GameScreen.Peta); g.Go(GameScreen.Persiapan); return; }
            for (int c = 0; c < DB.Chapters.Count; c++)
            {
                var chd = DB.Chapters[c];
                bool open = Live.EndlessOpen(c);
                if (!EndlessCard(Cell(c + 1), chd.region, chd.theme, Live.EndlessBest(c), c, open)) continue;
                if (open) { g.selStage = chd.firstStage + 9; g.selMode = PlayMode.TanpaAkhir; g.StartBattle(); }
                else OpenPremium();
                return;
            }
            // kotak ke-12: tawaran membuka semua wilayah, atau hero yang akan dibawa
            var r = Cell(DB.Chapters.Count + 1);
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.85f));
            if (PaidStore.EndlessOwned)
            {
                var hd = DB.Hero(Meta.Data.selectedHero);
                Icon(new Rect(r.x + 18, r.y + 22, 96, 96), "h_" + hd.id);
                Label(new Rect(r.x + 122, r.y + 28, cw - 140, 60), hd.name, 19, Gold, TextAnchor.UpperLeft, true, false, true);
                if (Button(new Rect(r.x + 20, r.yMax - 62, cw - 40, 48), T("Ganti hero", "Change hero"), BtnBlue, 18)) g.Go(GameScreen.Hero);
            }
            else
            {
                Label(new Rect(r.x + 20, r.y + 20, cw - 40, 84), T("Buka 9 wilayah lain dengan sekali beli.", "Unlock 9 more regions with one purchase."), 18, Cream, TextAnchor.MiddleCenter, false, false, true);
                if (Button(new Rect(r.x + 20, r.yMax - 62, cw - 40, 48), T("Lihat di toko", "See in shop"), BtnPurple, 18)) OpenPremium();
            }
        }

        bool EndlessCard(Rect r, string name, Theme theme, int best, int chapter, bool open)
        {
            Color c = open ? Color.Lerp(theme.grassA, PanelBg, 0.45f) : new Color(0.17f, 0.16f, 0.17f, 0.96f);
            bool hit = Button(r, "", c, 18);
            Label(new Rect(r.x + 18, r.y + 16, r.width - 36, 54), name, 20, open ? Gold : Dim, TextAnchor.UpperLeft, true, true, true);
            if (!open)
            {
                Tex(new Rect(r.xMax - 66, r.yMax - 70, 44, 44), LockTex, new Color(1, 1, 1, 0.8f));
                Label(new Rect(r.x + 18, r.yMax - 58, r.width - 90, 28), "Endless Nusantara", 17, Dim, TextAnchor.MiddleLeft);
                return hit;
            }
            Label(new Rect(r.x + 18, r.y + 74, r.width - 36, 28), T("Rekor: ", "Best: ") + best + T(" gelombang", " waves"), 19, Cream, TextAnchor.MiddleLeft, true, true);
            if (chapter >= 0)
            {
                int done = Live.Stat("endless-goal:" + chapter);
                string goal = done >= Live.EndlessGoals.Length ? T("Semua target tercapai", "All goals reached")
                    : T("Target ", "Goal ") + Live.EndlessGoals[done] + ": +" + Live.EndlessPrizes[done] + " kepeng";
                Label(new Rect(r.x + 18, r.y + 108, r.width - 36, 28), goal, 17, done >= Live.EndlessGoals.Length ? new Color(0.6f, 1f, 0.6f) : Dim, TextAnchor.MiddleLeft, false, true);
            }
            else Label(new Rect(r.x + 18, r.y + 108, r.width - 36, 28), T("Kawah tanpa ampun", "The merciless crater"), 17, Dim, TextAnchor.MiddleLeft, false, true);
            return hit;
        }

        void OpenPremium() { ornamentShop = false; shopSkinPreview = null; premiumShop = true; PaidStore.Refresh(); g.Go(GameScreen.Toko); }

        // ================================================================== BERKAH
        static string BlessingText(Battle b, Battle.Blessing k)
        {
            switch (k)
            {
                case Battle.Blessing.Damage: return T("Pusaka Tajam\nDamage semua menara +12%", "Sharp Heirloom\nAll tower damage +12%");
                case Battle.Blessing.Tempo: return T("Irama Gendang\nKecepatan serang menara +8%", "Drum Rhythm\nTower attack speed +8%");
                case Battle.Blessing.Hero: return T("Darah Ksatria\nHP & damage hero +20%", "Knight's Blood\nHero HP & damage +20%");
                case Battle.Blessing.Jurus: return T("Ilmu Kanuragan\nJurus hero pulih 12% lebih cepat", "Inner Arts\nHero skill recharges 12% faster");
                case Battle.Blessing.Emas: return T("Peti Karun\nLangsung +", "Buried Chest\nInstantly +") + b.BlessingGold + T(" emas", " gold");
                case Battle.Blessing.Nyawa: return T("Doa Desa\n+3 nyawa", "Village Prayer\n+3 lives");
                case Battle.Blessing.Mantra: return T("Mantra Leluhur\nMantra pulih 15% lebih cepat", "Ancestral Chant\nSpells recharge 15% faster");
                default: return T("Panen Raya\nEmas dari musuh +15%", "Great Harvest\nGold from enemies +15%");
            }
        }

        void DrawBlessingChoice(Battle b)
        {
            Shade(0.72f);
            float w = Mathf.Min(1080, W - 40), cw = (w - 40 - 28) / 3f;
            var r = new Rect((W - w) / 2, H / 2 - 190, w, 380);
            Panel(r, PanelBg);
            Label(new Rect(r.x + 20, r.y + 26, w - 40, 44), T("Pilih satu berkah", "Choose a blessing"), 30, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x + 20, r.y + 70, w - 40, 28), T("Berlaku sampai pertempuran selesai", "Lasts until the battle ends"), 18, Dim, TextAnchor.MiddleCenter);
            for (int i = 0; i < b.BlessingOffer.Length; i++)
            {
                var k = b.BlessingOffer[i];
                var cr = new Rect(r.x + 20 + i * (cw + 14), r.y + 112, cw, 236);
                bool hit = Button(cr, "", BtnPurple, 18);
                var parts = BlessingText(b, k).Split('\n');
                Label(new Rect(cr.x + 16, cr.y + 34, cw - 32, 60), parts[0], 24, Gold, TextAnchor.MiddleCenter, true, true, true);
                Label(new Rect(cr.x + 20, cr.y + 102, cw - 40, 70), parts[1], 20, Cream, TextAnchor.UpperCenter, false, false, true);
                int have = b.blessings[(int)k];
                if (have > 0) Label(new Rect(cr.x + 16, cr.yMax - 46, cw - 32, 26), T("Sudah punya ", "Owned ") + "x" + have, 17, Dim, TextAnchor.MiddleCenter);
                if (hit) { b.ChooseBlessing(i); return; }
            }
        }
    }
}
