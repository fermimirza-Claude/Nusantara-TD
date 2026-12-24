using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Layar & panel fitur jangka panjang: hadiah masuk harian, Pencapaian, Tantangan (mingguan + event),
    /// pusaka pribadi & skin di layar Hero, serta skin di Toko.
    /// </summary>
    public partial class UI
    {
        int achPage;
        bool loginDismissed;
        float loginClaimT = -1f;
        string loginGot;

        // ------------------------------------------------------------------ lencana angka (merah)
        void Badge(float x, float y, int n)
        {
            if (n <= 0) return;
            Tex(new Rect(x, y, 30, 30), Icons.Circle, new Color(0.9f, 0.15f, 0.15f));
            Label(new Rect(x, y, 30, 30), n > 9 ? "9+" : n.ToString(), 16, Color.white, TextAnchor.MiddleCenter, true);
        }

        // ================================================================== MASUK HARIAN
        bool LoginPopupOpen => !loginDismissed && Meta.Data != null && Meta.Data.unlockedStage > 0 && (Live.LoginClaimable || loginClaimT >= 0f);

        void DrawLoginPopup()
        {
            Shade(0.6f);
            var r = new Rect(W / 2 - 520, 110, 1040, 470);
            Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.97f));
            Label(new Rect(r.x, r.y + 44, r.width, 44), "Hadiah Masuk Harian", 32, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x, r.y + 88, r.width, 26), "Masuk setiap hari berturut-turut untuk hadiah yang makin besar. Bolos sehari = kembali ke hari 1.", 16, Cream, TextAnchor.MiddleCenter, false, true);
            int today = Live.LoginDayToday;
            bool claimed = !Live.LoginClaimable;
            float cw = 124, gap = 12, x0 = r.x + (r.width - (7 * cw + 6 * gap)) / 2, y = r.y + 130;
            for (int i = 0; i < 7; i++)
            {
                var c = new Rect(x0 + i * (cw + gap), y, cw, 190);
                bool past = i < today || (claimed && i == today);
                bool now = i == today && !claimed;
                Color bg = now ? new Color(0.45f, 0.32f, 0.1f, 0.95f) : past ? new Color(0.12f, 0.28f, 0.14f, 0.9f) : new Color(0, 0, 0, 0.35f);
                Panel(c, bg, false, true);
                if (now) { if (Kit) CardGlow(c, new Color(1f, 0.88f, 0.5f, 0.6f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f))); else Fill(new Rect(c.x, c.y, c.width, 4), Gold); }
                Label(new Rect(c.x, c.y + 8, c.width, 26), "Hari " + (i + 1), 18, now ? Gold : Cream, TextAnchor.MiddleCenter, true, true);
                Texture tx = i == 6 ? Icons.Star : i == 3 ? Icons.Heart : i == 1 || i == 5 ? Icons.Coin : Icons.Kepeng;
                Color tc = i == 3 ? new Color(0.95f, 0.35f, 0.4f) : Gold;
                float pulse = now ? 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.06f : 1f;
                float sz = 56 * pulse;
                if (i == 5)
                {
                    Tex(new Rect(c.center.x - 44, c.y + 48, 42, 42), Icons.Coin, Gold);
                    Tex(new Rect(c.center.x + 2, c.y + 48, 42, 42), Icons.Heart, new Color(0.95f, 0.35f, 0.4f));
                }
                else Tex(new Rect(c.center.x - sz / 2, c.y + 40 + (56 - sz) / 2, sz, sz), tx, tc);
                Label(new Rect(c.x + 6, c.y + 102, c.width - 12, 80), Live.LoginRewards[i], 16, Cream, TextAnchor.UpperCenter, false, true, true);
                if (past) Label(new Rect(c.x, c.y + 150, c.width, 30), "Diambil", 16, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true, true);
            }
            var br = new Rect(r.center.x - 170, r.yMax - 100, 340, 66);
            if (!claimed)
            {
                if (Button(br, "AMBIL HADIAH", BtnGreen, 26))
                {
                    loginGot = Live.ClaimLogin();
                    loginClaimT = 0f;
                    Sfx.Play("levelup");
                }
            }
            else
            {
                if (loginClaimT >= 0f) loginClaimT += Time.unscaledDeltaTime;
                if (!string.IsNullOrEmpty(loginGot))
                    Label(new Rect(r.x, r.yMax - 150, r.width, 36), "Didapat: " + loginGot, 22, Gold, TextAnchor.MiddleCenter, true, true);
                if (Button(br, "Lanjut", BtnBlue, 24)) { loginDismissed = true; loginClaimT = -1f; }
            }
        }

        // ================================================================== PENCAPAIAN
        void DrawPencapaian()
        {
            Shade(0.5f);
            Title("Pencapaian");
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            var list = Live.Achievements;
            int done = 0; foreach (var a in list) if (Live.Claimed(a)) done++;
            Label(new Rect(0, 82, W, 28), done + " / " + list.Count + " pencapaian diselesaikan", 18, Cream, TextAnchor.MiddleCenter, true, true);

            // urutan: siap diambil -> berjalan -> selesai
            var sorted = new System.Collections.Generic.List<AchDef>(list);
            sorted.Sort((p, q) => Rank(p).CompareTo(Rank(q)));
            const int per = 8;
            int pages = Mathf.Max(1, (sorted.Count + per - 1) / per);
            achPage = Mathf.Clamp(achPage, 0, pages - 1);
            float pw = 1100, x0 = W / 2 - pw / 2, y = 120, rh = 60, gap = 8;
            for (int i = achPage * per; i < sorted.Count && i < (achPage + 1) * per; i++)
            {
                var a = sorted[i];
                var rr = new Rect(x0, y, pw, rh);
                bool claimed = Live.Claimed(a), ready = Live.Done(a) && !claimed;
                Panel(rr, ready ? new Color(0.3f, 0.24f, 0.08f, 0.92f) : claimed ? new Color(0.1f, 0.2f, 0.1f, 0.8f) : new Color(0, 0, 0, 0.45f), false, true);
                Tex(new Rect(rr.x + 12, rr.y + 12, 36, 36), Icons.Star, claimed ? Gold : ready ? new Color(1f, 0.9f, 0.4f) : new Color(0.45f, 0.45f, 0.45f));
                Label(new Rect(rr.x + 60, rr.y + 4, 420, 28), a.name, 19, claimed ? new Color(0.7f, 0.95f, 0.7f) : Gold, TextAnchor.MiddleLeft, true, true);
                Label(new Rect(rr.x + 60, rr.y + 30, 520, 26), a.desc, 16, Cream, TextAnchor.MiddleLeft, false, true);
                int pv = Live.Progress(a);
                Bar(new Rect(rr.x + 600, rr.y + 26, 200, 10), pv / (float)a.target, Gold, new Color(0, 0, 0, 0.6f));
                Label(new Rect(rr.x + 600, rr.y + 2, 200, 24), pv.ToString("N0") + " / " + a.target.ToString("N0"), 16, Dim, TextAnchor.MiddleCenter);
                string rw = "+" + a.reward + (a.skin != null ? " + skin" : "");
                var bb = new Rect(rr.xMax - 250, rr.y + 6, 236, rh - 12);
                if (claimed) Label(bb, "Selesai", 18, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true, true);
                else if (Button(bb, ready ? "Ambil " + rw : rw + " kepeng", ready ? BtnGreen : BtnGrey, 17, ready))
                {
                    if (Live.ClaimAch(a)) { Sfx.Play("koin"); Toast(a.name + "!"); }
                }
                y += rh + gap;
            }
            if (pages > 1)
            {
                float by = 120 + per * (rh + gap) + 4;
                if (Button(new Rect(W / 2 - 200, by, 120, 52), "<", BtnBrown, 24, achPage > 0)) achPage--;
                Label(new Rect(W / 2 - 70, by, 140, 52), (achPage + 1) + " / " + pages, 20, Cream, TextAnchor.MiddleCenter, true);
                if (Button(new Rect(W / 2 + 80, by, 120, 52), ">", BtnBrown, 24, achPage < pages - 1)) achPage++;
            }
        }

        static int Rank(AchDef a) => Live.Done(a) && !Live.Claimed(a) ? 0 : !Live.Claimed(a) ? 1 : 2;

        // ================================================================== TANTANGAN (mingguan + event)
        static string WeeklyMilestoneText(string week)
        {
            string text = "";
            for (int i=0;i<ReplayMilestones.Count;i++)
            {
                if(i>0) text += "  •  ";
                text += ReplayMilestones.Target(i) + ": +" + ReplayMilestones.Reward(i);
                if(Live.Stat(ReplayMilestones.Key(week,i))>0) text += " ✓";
            }
            return text + "\n" + (Loc.En ? "Wave 12 + fuse 2 tower types: +120" : "Gelombang 12 + fusi 2 jenis menara: +120") + (Live.Stat("weekly-fusion:"+week)>0?" ✓":"");
        }

        bool expeditionOpen, featuredOpen;
        string expeditionInput="";
        void DrawExpedition()
        {
            if(BackButton()){expeditionOpen=false;featuredOpen=false;return;}
            if(Button(new Rect(W/2-175,104,350,37),featuredOpen?(Loc.En?"Daily expedition":"Ekspedisi harian"):(Loc.En?"Weekly featured":"Pilihan minggu ini"),BtnPurple,18))featuredOpen=!featuredOpen;
            if(featuredOpen){DrawFeaturedExpedition();return;}
            var stage=Live.Expedition(out var rules);
            float w=Mathf.Min(850,W-40);var r=new Rect((W-w)/2,150,w,435);
            Panel(r,PanelBg);
            Label(new Rect(r.x+20,r.y+20,w-40,48),"EKSPEDISI NUSANTARA",26,Gold,TextAnchor.MiddleCenter,true);
            Label(new Rect(r.x+20,r.y+72,w-40,68),stage.name+" • "+ElementWeather.Name(rules.elementalWeather,Loc.En)+" — 12 "+(Loc.En?"waves":"gelombang")+"\n"+(Loc.En?"Choose a blessing":"Pilih satu berkah"),20,Cream,TextAnchor.MiddleCenter);
            string[] names=Loc.En?new[]{"Sun +25% gold","Wind -10% enemy speed","Earth: 20 lives"}:new[]{"Surya +25% emas","Bayu -10% laju musuh","Bumi: 20 nyawa"};
            for(int i=0;i<3;i++) if(Button(new Rect(r.x+24+i*(w-48)/3,r.y+155,(w-48)/3-4,88),names[i],Live.ExpeditionBlessing==i?BtnGreen:BtnBrown,18))Live.ExpeditionBlessing=i;
            Label(new Rect(r.x+20,r.y+288,w-40,40),(Loc.En?"First daily victory: 150 coins":"Kemenangan pertama harian: 150 kepeng")+"  •  "+Live.Stat("expedition-wins"),18,Gold,TextAnchor.MiddleCenter);
            if(Button(new Rect(r.x+24,r.y+244,w-48,40),Live.ExpeditionRisk?(Loc.En?"Wild route: faster enemies, -3 lives, +40 on first win":"Jalur Liar: musuh lebih cepat, -3 nyawa, +40 saat menang pertama"):(Loc.En?"Safe route  ›  Wild route":"Jalur Aman  ›  Jalur Liar"),Live.ExpeditionRisk?BtnPurple:BtnBrown,17))Live.ExpeditionRisk=!Live.ExpeditionRisk;
            expeditionInput=GUI.TextField(new Rect(r.x+24,r.y+337,w*.45f,40),expeditionInput,26);
            if(Button(new Rect(r.x+30+w*.45f,r.y+337,w*.18f,40),"Replay",BtnPurple,18))
            {
                if(!ExpeditionCode.TryDecode(expeditionInput,out _,out _,out _)){Toast(Loc.En?"Invalid replay code":"Kode replay tidak valid");return;}
                Live.ExpeditionFeatured=false;
                Live.ExpeditionReplayCode=expeditionInput;
                var replay=Live.Expedition(out _,expeditionInput);
                g.selStage=replay.index;g.selMode=PlayMode.Ekspedisi;g.StartBattle();
            }
            if(Button(new Rect(r.xMax-w*.31f-20,r.y+337,w*.31f,52),Loc.En?"START":"BERANGKAT",BtnRed,22))
            {
                Live.ExpeditionFeatured=false;
                Live.ExpeditionReplayCode=null;
                g.selStage=stage.index;g.selMode=PlayMode.Ekspedisi;g.StartBattle();
            }
        }

        void DrawFeaturedExpedition()
        {
            string code=Live.FeaturedExpeditionCode(System.DateTime.Now);
            var map=Live.Expedition(out var rules,code,true);
            float width=Mathf.Min(850,W-40);
            var panel=new Rect((W-width)/2,150,width,420);
            Panel(panel,PanelBg);
            Label(new Rect(panel.x+20,panel.y+24,width-40,50),Loc.En?"Weekly Featured Expedition":"Ekspedisi Pilihan Minggu Ini",27,Gold,TextAnchor.MiddleCenter,true);
            Label(new Rect(panel.x+20,panel.y+88,width-40,55),map.name+" • "+ElementWeather.Name(rules.elementalWeather,Loc.En)+" • "+code,20,Cream,TextAnchor.MiddleCenter);
            string clear=Live.Stat("featured-clear:"+rules.weekId)>0?" ✓":"";
            string perfect=Live.Stat("featured-perfect:"+rules.weekId)>0?" ✓":"";
            Label(new Rect(panel.x+24,panel.y+155,width-48,110),
                (Loc.En?"Win the expedition: 80 coins":"Menangkan ekspedisi: 80 kepeng")+clear+"\n"+
                (Loc.En?"Win without losing lives: Panji Ekspedisi skin":"Menang tanpa kehilangan nyawa: skin Panji Ekspedisi")+perfect+"\n"+
                (Loc.En?"Win with a fused Gamelan: 60 coins":"Menang dengan Gamelan terfusi: 60 kepeng")+(Live.Stat("featured-strategy:gamelan:"+rules.weekId)>0?" ✓":"")+"\n"+
                (Loc.En?"Win after 3 Conduction reactions: 90 coins":"Menang setelah 3 reaksi Konduksi: 90 kepeng")+(Live.Stat("featured-strategy:conduction:"+rules.weekId)>0?" ✓":""),
                21,Cream,TextAnchor.MiddleCenter);
            if(Button(new Rect(panel.center.x-156,panel.yMax-94,312,62),Loc.En?"Play featured":"Mainkan pilihan",BtnRed,22))
            {
                Live.ExpeditionFeatured=true;
                Live.ExpeditionReplayCode=code;
                g.selStage=map.index;
                g.selMode=PlayMode.Ekspedisi;
                g.StartBattle();
            }
        }
        void DrawTantangan()
        {
            Shade(0.5f);
            Title("Tantangan");
            if(Button(new Rect(40,66,250,38),Loc.En?"Fusion practice":"Latihan Fusi",BtnBlue,18)){g.selStage=0;g.selMode=PlayMode.LatihanFusi;g.StartBattle();return;}
            if(Button(new Rect(W/2-150,61,300,38),"Ekspedisi Nusantara",BtnPurple,18)) expeditionOpen=!expeditionOpen;
            if(expeditionOpen){DrawExpedition();return;}
            if (BackButton()) g.Go(GameScreen.Menu);
            Currency(W - 24, 24);
            float cw = 560, gap = 30, x0 = W / 2 - (2 * cw + gap) / 2, y = 100, ch = 520;

            // --- mingguan
            var wr = new Rect(x0, y, cw, ch);
            Panel(wr, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.94f));
            var wst = Live.Weekly(out var wrules);
            string wk = wrules.weekId;
            Label(new Rect(wr.x + 40, wr.y + 46, cw - 80, 36), "Tantangan Mingguan", 26, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(wr.x + 40, wr.y + 84, cw - 80, 30), wrules.title.Replace("Tantangan Mingguan: ", ""), 21, new Color(1f, 0.7f, 0.4f), TextAnchor.MiddleCenter, true, true);
            Label(new Rect(wr.x + 40, wr.y + 118, cw - 80, 84), wrules.desc, 16, Cream, TextAnchor.UpperCenter, false, true, true);
            int best = Live.WeeklyBest(wk);
            Label(new Rect(wr.x + 40, wr.y + 206, cw - 80, 30), "Rekor minggu ini: " + best + " gelombang", 20, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(wr.x + 40, wr.y + 238, cw - 80, 26), "Rekor mingguan terbaik: " + Live.Stat("weekbest") + "   •   Malam Satu Suro: " + Meta.Data.endlessBest, 16, Dim, TextAnchor.MiddleCenter, false, true);
            Label(new Rect(wr.x + 40, wr.y + 270, cw - 80, 84),
                (Loc.En ? "Weekly milestones: " : "Target mingguan: ") + WeeklyMilestoneText(wk),
                16, Cream, TextAnchor.UpperCenter, false, true, true);
            Label(new Rect(wr.x + 40, wr.y + 356, cw - 80, 48),
                PlayServices.BoardsReady ? "Skor dikirim ke papan peringkat Google Play Games." : "Papan peringkat online aktif setelah Google Play Games tersambung.",
                15, Dim, TextAnchor.UpperCenter, false, true, true);
            if (Button(new Rect(wr.x + 60, wr.yMax - 104, cw - 120, 66), "MAINKAN", BtnRed, 26))
            {
                g.selStage = wst.index; g.selMode = PlayMode.Mingguan; g.StartBattle();
            }

            // --- event musiman
            var er = new Rect(x0 + cw + gap, y, cw, ch);
            Panel(er, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.94f));
            var ev = Live.ActiveEvent;
            Label(new Rect(er.x + 40, er.y + 46, cw - 80, 36), "Event Musiman", 26, Gold, TextAnchor.MiddleCenter, true, true);
            if (ev != null)
            {
                Label(new Rect(er.x + 40, er.y + 84, cw - 80, 30), ev.name, 22, new Color(1f, 0.6f, 0.75f), TextAnchor.MiddleCenter, true, true);
                Label(new Rect(er.x + 40, er.y + 118, cw - 80, 84), ev.desc, 16, Cream, TextAnchor.UpperCenter, false, true, true);
                var sk = Live.Skin(ev.skin);
                bool own = sk != null && Live.OwnsSkin(sk.id);
                Label(new Rect(er.x + 40, er.y + 210, cw - 80, 60), sk == null ? "" : own ? "Skin " + sk.name + " sudah dimiliki — menang lagi untuk kepeng." : "Menangkan untuk skin khusus: " + sk.name + "!", 19, own ? Dim : Gold, TextAnchor.UpperCenter, true, true, true);
                if (sk != null) SkinSwatch(new Rect(er.center.x - 40, er.y + 276, 80, 80), sk);
                if (Button(new Rect(er.x + 60, er.yMax - 104, cw - 120, 66), "MAINKAN EVENT", BtnPurple, 24))
                {
                    var est = Live.EventStage(ev, out _);
                    g.selStage = est != null ? Mathf.Clamp(ev.stage, 0, DB.CampaignStageCount - 1) : 0;
                    g.selMode = PlayMode.Event; g.StartBattle();
                }
            }
            else
            {
                Label(new Rect(er.x + 40, er.y + 96, cw - 80, 60), "Belum ada event yang berlangsung.", 20, Cream, TextAnchor.MiddleCenter, true, true);
                Label(new Rect(er.x + 40, er.y + 160, cw - 80, 220),
                    "Event mendatang (masing-masing memberi skin khusus):\n• Malam Tahun Baru (20 Des – 6 Jan)\n• Ngabuburit Gaib (Ramadan)\n• Pawai Ogoh-ogoh (menjelang Nyepi)\n• Malam 1 Suro (Tahun Baru Islam)\n• Pejuang Merdeka (10–24 Agustus)",
                    16, Dim, TextAnchor.UpperLeft, false, true, true);
            }
        }

        /// <summary>Contoh warna skin (bulatan rona + cincin energi).</summary>
        void SkinSwatch(Rect r, SkinDef sk)
        {
            Tex(r, Icons.Circle, new Color(sk.energy.r, sk.energy.g, sk.energy.b, 0.55f));
            var inner = new Rect(r.x + r.width * 0.18f, r.y + r.height * 0.18f, r.width * 0.64f, r.height * 0.64f);
            Tex(inner, Icons.Circle, new Color(Mathf.Clamp01(sk.tint.r * 0.75f), Mathf.Clamp01(sk.tint.g * 0.75f), Mathf.Clamp01(sk.tint.b * 0.75f)));
        }

        // ================================================================== HERO: PUSAKA PRIBADI & SKIN
        void DrawHeroExtras(Rect pr, HeroDef hd)
        {
            float pw = pr.width, y = pr.y + 358;
            // pusaka pribadi
            var rel = Live.RelicOf(hd.id);
            Divider(pr.x + 20, y, pw - 40);
            string rt = rel == null ? "Pusaka: (kosong) — dapatkan dari boss tiap bab" : "Pusaka: " + rel.name + " Lv" + Live.RelicLevel(rel.id) + " — " + rel.desc;
            Label(new Rect(pr.x + 32, y + 6, pw - 242, 46), rt, 16, rel == null ? Dim : Cream, TextAnchor.MiddleLeft, false, false, true);
            if (Live.RelicsOwned > 0 && Button(new Rect(pr.xMax - 216, y + 8, 90, 44), "Ganti", BtnBlue, 16))
            {
                // putar ke pusaka berikutnya yang dimiliki
                int start = rel == null ? -1 : Live.Relics.IndexOf(rel);
                for (int k = 1; k <= Live.Relics.Count; k++)
                {
                    var nx = Live.Relics[(start + k + Live.Relics.Count) % Live.Relics.Count];
                    if (Live.RelicLevel(nx.id) > 0) { Live.SetRelic(hd.id, nx.id); break; }
                }
            }
            if (rel != null)
            {
                int lv = Live.RelicLevel(rel.id), cost = Live.RelicUpgradeCost(rel.id);
                bool max = lv >= Live.RelicMaxLevel;
                if (Button(new Rect(pr.xMax - 120, y + 8, 90, 44), max ? "MAKS" : "+" + cost, BtnGreen, 16, !max))
                {
                    if (Live.UpgradeRelic(rel.id)) { Sfx.Play("levelup"); Toast(rel.name + " Lv" + (lv + 1)); }
                    else Toast("Kepeng tidak cukup");
                }
            }
            // skin
            y += 56;
            var sk = Live.SkinOf(hd.id);
            Label(new Rect(pr.x + 32, y + 4, pw - 242, 40), "Skin: " + (sk == null ? "Asli" : sk.name) + "   (" + Meta.Data.skins.Count + " dimiliki)", 16, sk == null ? Dim : Gold, TextAnchor.MiddleLeft, false, true);
            if (sk != null) SkinSwatch(new Rect(pr.xMax - 252, y + 4, 40, 40), sk);
            if (Button(new Rect(pr.xMax - 216, y + 6, 186, 44), "Ganti Skin", BtnPurple, 16, Meta.Data.skins.Count > 0))
            {
                // asli -> skin dimiliki berurutan -> asli
                var owned = Meta.Data.skins;
                int idx = sk == null ? -1 : owned.IndexOf(sk.id);
                string next = idx + 1 < owned.Count ? owned[idx + 1] : null;
                Live.SetSkin(hd.id, next);
            }
        }

        // ================================================================== TOKO: SKIN
        SkinDef shopSkinPreview;
        void DrawSkinPreview()
        {
            if(BackButton()){shopSkinPreview=null;return;}
            var skin=shopSkinPreview;
            var panel=new Rect(W/2-350,122,700,510);
            Panel(panel,PanelBg);
            Label(new Rect(panel.x+20,panel.y+14,660,48),skin.name,27,Gold,TextAnchor.MiddleCenter,true);
            if(Rep)Tex(new Rect(panel.x+52,panel.y+67,300,300),HeroPortrait.Get(Meta.Data.selectedHero,skin),Color.white);
            SkinSwatch(new Rect(panel.x+425,panel.y+110,95,95),skin);
            string status=Live.OwnsSkin(skin.id)?(Loc.En?"Owned":"Dimiliki"):(skin.price>0?skin.price+" kepeng":(Loc.En?"Supporter Pack":"Paket Pendukung"));
            Label(new Rect(panel.x+345,panel.y+218,320,55),status,22,Cream,TextAnchor.MiddleCenter,true);
            if(skin.price>0&&!Live.OwnsSkin(skin.id))
            {
                if(Button(new Rect(panel.x+370,panel.y+300,290,56),Live.ShoppingTarget==skin?(Loc.En?"Clear goal":"Hapus target"):(Loc.En?"Set savings goal":"Jadikan target"),BtnPurple,19))
                    Live.ToggleShoppingTarget(skin);
                if(Button(new Rect(panel.x+370,panel.y+370,290,56),Loc.En?"Buy with coins":"Beli dengan kepeng",BtnGreen,19))
                {
                    if(Live.BuyCosmetic(skin))Toast(skin.name+" ✓");
                    else Toast(Loc.En?"Not enough coins":"Kepeng tidak cukup");
                }
            }
        }

        void DrawShopSkins(float x0, float y, float width)
        {
            Label(new Rect(x0, y, width, 30), "Skin Hero (berlaku untuk hero mana pun, pasang di menu Hero)", 19, Gold, TextAnchor.MiddleCenter, true, true);
            y += 36;
            float cw = (width - 24) / 3f;
            int i = 0;
            foreach (var sk in Live.Skins)
            {
                if (sk.price <= 0) continue;
                var r = new Rect(x0 + i * (cw + 12), y, cw, 150);
                Panel(r, new Color(PanelBg.r, PanelBg.g, PanelBg.b, 0.9f), true, true);
                SkinSwatch(new Rect(r.x + 16, r.y + 20, 72, 72), sk);
                Label(new Rect(r.x + 100, r.y + 14, r.width - 110, 30), sk.name, 20, Gold, TextAnchor.MiddleLeft, true, true);
                bool own = Live.OwnsSkin(sk.id);
                if (Button(new Rect(r.x + 100, r.y + 56, r.width - 116, 52), own ? "Dimiliki" : sk.price + " kepeng", own ? BtnGrey : BtnGreen, 19, !own))
                {
                    if (Meta.Data.kepeng < sk.price) Toast("Kepeng tidak cukup");
                    else if(Live.BuyCosmetic(sk)){Sfx.Play("koin");Toast(sk.name+" dibeli!");}
                }
                if(Button(new Rect(r.x+15,r.y+109,r.width-30,31),Loc.En?"3D preview":"Pratinjau 3D",BtnBrown,16))shopSkinPreview=sk;
                i++;
            }
            if(i>=3)return;
            // kotak ketiga: info skin lain (event & pencapaian)
            var ir = new Rect(x0 + i * (cw + 12), y, cw, 150);
            Panel(ir, new Color(0, 0, 0, 0.4f), true, true);
            Label(new Rect(ir.x + 14, ir.y + 10, ir.width - 28, 130), "Skin lain didapat dari event musiman, hadiah masuk hari ke-7, tantangan mingguan & pencapaian.", 16, Cream, TextAnchor.MiddleCenter, false, true, true);
        }
    }
}
