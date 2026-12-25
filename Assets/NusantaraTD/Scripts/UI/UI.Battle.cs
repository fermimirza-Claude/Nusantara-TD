using UnityEngine;

namespace NusantaraTD
{
    /// <summary>HUD dan interaksi saat bertempur.</summary>
    public partial class UI
    {
        public BuildSpot selSpot;
        public Tower selTower;
        public bool heroSel;
        public int cast;            // 0 tidak ada, 1 petir, 2 bala bantuan, 3 titik kumpul pendekar
        string armed;               // konfirmasi ketuk dua kali
        float endT;
        float EndDelay => g.battle != null && g.battle.celebrating ? Battle.CelebrateTime : 1f;
        bool showPause;
        int tutStep = -1;
        Transform rangeRing, heroRing;

        public bool BlocksTime => g.battle != null && (g.battle.newEnemyPopup != null || showPause || g.battle.ExpeditionChoice || g.battle.BlessingOffer != null || (g.battle.LessonTower!=null&&g.battle.LessonTower.secondElement==TowerElement.None));

        public void ResetBattleUI()
        {
            selSpot = null; selTower = null; heroSel = false; cast = 0; armed = null; endT = 0; showPause = false; ResetEndFx();
            ResetTutorial();
        }

        void Deselect() { selSpot = null; selTower = null; heroSel = false; armed = null; if (cast == 3 || cast == 4) cast = 0; }

        /// <summary>Dipanggil saat aplikasi masuk background: hentikan permainan dengan menu jeda.</summary>
        public void OpenPause()
        {
            if (g.battle == null || g.battle.ended || PerfTest.Running) return;
            showPause = true;
        }

        void BattleBack()
        {
            if (g.battle == null) return;
            if (PerfTest.Running) { PerfTest.Cancel(g); return; }
            if (g.battle.ended) { if (endT >= EndDelay) g.QuitBattleToMap(); return; }
            if (showPause) { showPause = false; return; }
            if (g.battle.newEnemyPopup != null) { g.battle.newEnemyPopup = null; return; }
            if (cast != 0) { cast = 0; return; }
            if (selSpot != null || selTower != null || heroSel) { Deselect(); return; }
            showPause = !showPause;
        }

        void WorldTap(Vector2 px)
        {
            if (g.screen != GameScreen.Battle || g.battle == null || g.battle.ended || BlocksTime || Cinema.IntroActive || PerfTest.Running) return;
            var b = g.battle;
            if (!g.rig.ScreenToGround(new Vector2(px.x, Screen.height - px.y), out var w)) return;

            if (cast == 1) { b.spells.CastPetir(w); cast = 0; return; }
            if (cast == 2) { b.spells.CastBala(w); cast = 0; return; }
            if (cast == 3 && selTower != null) { selTower.SetRally(w); cast = 0; Sfx.Play("klik"); return; }
            if (cast == 4 && selTower != null)
            {
                var mt = b.level.WorldToTile(w);
                if (b.Move(selTower, mt)) { cast = 0; Sfx.Play("klik"); }
                else Toast(b.level.CanBuild(mt, selTower) ? "Pilih petak lain." : "Tidak bisa di jalan, air, atau petak berisi menara.");
                return;
            }

            if (b.hero != null && !b.hero.dead)
            {
                Vector3 hs = g.rig.cam.WorldToScreenPoint(b.hero.pos + Vector3.up * 0.5f);
                if (hs.z > 0 && Vector2.Distance(new Vector2(hs.x, Screen.height - hs.y), px) < 55f * s)
                {
                    bool was = heroSel; Deselect(); heroSel = !was; Sfx.Play("klik"); return;
                }
            }
            if (heroSel && b.hero != null) { b.hero.Command(w); tutHeroMoved = true; heroSel = false; Sfx.Play("klik", 0.6f, 1.3f); return; }

            // menara terdekat dari titik ketukan
            Tower near = null; float bd = 0.6f;
            foreach (var t in b.towers)
            {
                float d = Vector2.Distance(new Vector2(t.Pos.x, t.Pos.z), new Vector2(w.x, w.z));
                if (d < bd) { bd = d; near = t; }
            }
            if (near != null) { Deselect(); selTower = near; Sfx.Play("klik"); return; }

            // bangun bebas: titik saran terdekat bila dekat, selain itu petak kosong mana pun di luar jalan & air
            BuildSpot best = null; float sd = 0.6f;
            foreach (var sp in b.level.spots)
            {
                if (sp.tower != null) continue;
                float d = Vector2.Distance(new Vector2(sp.pos.x, sp.pos.z), new Vector2(w.x, w.z));
                if (d < sd) { sd = d; best = sp; }
            }
            var tile = best != null ? best.tile : b.level.WorldToTile(w);
            if (b.level.CanBuild(tile))
            {
                bool same = selSpot != null && selSpot.tile == tile;
                string keep = armed;
                Deselect();
                selSpot = b.level.SpotFor(tile);
                if (!same && keep != null && keep.StartsWith("build_")) armed = keep;   // pindah petak tanpa kehilangan pilihan menara
                Sfx.Play("klik");
                return;
            }
            Deselect();
        }

        void UpdateBattleWorldUI()
        {
            bool inBattle = g.screen == GameScreen.Battle && g.battle != null;
            if (rangeRing == null)
            {
                rangeRing = Models.P(g.transform, MeshFactory.Ring(0.96f, 64), new Color(1f, 0.95f, 0.7f), Vector3.zero, Vector3.one, default(Vector3), 1.2f);
                heroRing = Models.P(g.transform, MeshFactory.Ring(0.85f, 32), new Color(0.5f, 1f, 0.6f), Vector3.zero, Vector3.one, default(Vector3), 1.5f);
            }
            if (inBattle && selTower != null && selTower.root != null)
            {
                rangeRing.gameObject.SetActive(true);
                rangeRing.position = selTower.Pos + Vector3.up * 0.06f;
                float r = selTower.Range * 2f;
                rangeRing.localScale = new Vector3(r, 1, r);
            }
            else rangeRing.gameObject.SetActive(false);

            // menara yang dipilih di menu bangun: tampilkan jangkauannya di slot
            if (inBattle && selSpot != null && armed != null && armed.StartsWith("build_"))
            {
                foreach (TowerKind k in System.Enum.GetValues(typeof(TowerKind)))
                    if ("build_" + DB.Towers[k].id == armed)
                    {
                        rangeRing.gameObject.SetActive(true);
                        rangeRing.position = selSpot.pos + Vector3.up * 0.06f;
                        float r = DB.Towers[k].baseLevels[0].range * 2f;
                        rangeRing.localScale = new Vector3(r, 1, r);
                    }
            }

            if (inBattle) g.battle.level.ShowPreview(g.battle.level.IsPreview(selSpot));

            UpdateRoutePreview(inBattle);

            if (inBattle && heroSel && g.battle.hero != null && !g.battle.hero.dead)
            {
                heroRing.gameObject.SetActive(true);
                heroRing.position = g.battle.hero.pos + Vector3.up * 0.05f;
                float k = 1.2f + Mathf.Sin(Time.unscaledTime * 6f) * 0.1f;
                heroRing.localScale = new Vector3(k, 1, k);
            }
            else heroRing.gameObject.SetActive(false);
        }

        // Titik cahaya yang mengalir dari portal ke gerbang desa saat tidak ada musuh di peta:
        // menunjukkan dari mana monster keluar dan ke mana mereka berjalan.
        readonly System.Collections.Generic.List<Transform> routeDots = new System.Collections.Generic.List<Transform>();

        void UpdateRoutePreview(bool inBattle)
        {
            int used = 0;
            var b = g.battle;
            bool show = inBattle && !b.ended && !b.enemies.Exists(e => e.Active);
            if (show)
            {
                const float gap = 1.5f, speed = 2.6f;
                float t = Time.unscaledTime * speed;
                for (int p = 0; p < b.level.paths.Count; p++)
                {
                    float len = b.level.PathLength(p);
                    for (float d = t % gap - gap * 0.5f; d < len; d += gap)
                    {
                        if (d < 0) continue;
                        if (used >= routeDots.Count)
                        {
                            var dot = Models.P(g.transform, MeshFactory.Ico(), new Color(1f, 0.45f, 0.25f), Vector3.zero, Vector3.one * 0.16f, default(Vector3), 2f);
                            routeDots.Add(dot);
                        }
                        var tr = routeDots[used++];
                        tr.gameObject.SetActive(true);
                        tr.position = b.level.PathPoint(p, d, out _) + Vector3.up * 0.12f;
                        // muncul pelan di portal, mengecil di gerbang
                        float k = Mathf.Clamp01(d / 1.5f) * Mathf.Clamp01((len - d) / 1.5f);
                        tr.localScale = Vector3.one * (0.17f * k);
                    }
                }
            }
            for (int i = used; i < routeDots.Count; i++) routeDots[i].gameObject.SetActive(false);
        }

        Vector2 WorldToVirt(Vector3 p, out bool visible)
        {
            Vector3 sp = g.rig.cam.WorldToScreenPoint(p);
            visible = sp.z > 0;
            return ToVirt(new Vector2(sp.x, Screen.height - sp.y));
        }

        // =================================================================== GAMBAR
        void DrawBattle()
        {
            var b = g.battle;
            if (b == null) return;
            if (selTower != null && !b.towers.Contains(selTower)) selTower = null;

            // ketukan saat sinematik boss = lewati (sebelum tombol lain sempat menangkapnya)
            if (Cinema.IntroActive && !BlocksTime && Event.current.type == EventType.MouseDown) { Cinema.Skip(); Event.current.Use(); }

            DrawWorldOverlays(b);
            DrawLifeFlash(b);
            if (PerfTest.Running) { DrawPerfProgress(); return; }
            DrawTopHud(b);
            DrawBossBar(b);
            DrawBanner(b);
            if (!b.ended)
            {
                DrawBottomLeft(b);
                DrawWaveButton(b);
                if (selSpot != null) DrawBuildMenu(b);
                if (selTower != null) DrawTowerPanel(b);
                DrawHints(b);
                if (tutStep >= 0) DrawTutorial();
                DrawBossIntro();
                if (b.newEnemyPopup != null) DrawNewEnemy(b);
                if (showPause) DrawPause(b);
                if(b.ExpeditionChoice) DrawExpeditionChoice(b);
                if (b.BlessingOffer != null) DrawBlessingChoice(b);
                if(b.LessonTower!=null&&b.LessonTower.secondElement==TowerElement.None)DrawFusionLesson(b);
            }
            else DrawEnd(b);
        }


        void DrawFusionLesson(Battle battle)
        {
            float width=Mathf.Min(W-40,710);
            var panel=new Rect((W-width)/2,160,width,225);
            Panel(panel,PanelBg);
            Label(new Rect(panel.x+20,panel.y+16,width-40,62),Loc.En?"Add a second element to the Ember Arrow tower":"Tambahkan elemen kedua ke Menara Panah Bara",22,Gold,TextAnchor.MiddleCenter,true);
            if(Button(new Rect(panel.x+20,panel.y+90,width/2-28,74),Loc.En?"Water → Steam":"Air → Uap",BtnBlue,21))
                battle.FinishFusionLesson(TowerElement.Water);
            if(Button(new Rect(panel.center.x+8,panel.y+90,width/2-28,74),Loc.En?"Frost → Thermal Shock":"Es → Kejut Termal",BtnPurple,21))
                battle.FinishFusionLesson(TowerElement.Ice);
            Label(new Rect(panel.x+20,panel.y+174,width-40,38),Loc.En?"Choose, then call the wave.":"Pilih fusi, lalu panggil gelombang.",17,Cream,TextAnchor.MiddleCenter);
        }

        void DrawExpeditionChoice(Battle b)
        {
            Shade(.75f);
            float w=Mathf.Min(850,W-40); var r=new Rect((W-w)/2,H/2-145,w,290);
            Panel(r,PanelBg);
            Label(new Rect(r.x+20,r.y+25,w-40,60),Loc.En?"Choose your expedition blessing":"Pilih berkah ekspedisi",26,Gold,TextAnchor.MiddleCenter,true);
            string[] names=Loc.En?new[]{"Supply\n+110 gold","Restoration\n+3 lives","Mantra\n-15s cooldown"}:new[]{"Perbekalan\n+110 emas","Pemulihan\n+3 nyawa","Mantra\n-15 dtk cooldown"};
            for(int i=0;i<3;i++)if(Button(new Rect(r.x+20+i*(w-40)/3,r.y+105,(w-40)/3-6,100),names[i],BtnPurple,20))b.ChooseExpedition(i);
        }
        void DrawWorldOverlays(Battle b)
        {
            if (!Rep) return;
            // bar HP musuh
            foreach (var e in b.enemies)
            {
                if (!e.Active || e.def.boss) continue;
                if (e.hp >= e.maxHp && e.shield <= 0 && e.poisonT <= 0 && e.stunT <= 0) continue;
                var v = WorldToVirt(e.root.position + Vector3.up * (0.95f * e.def.size + 0.35f), out bool vis);
                if (!vis) continue;
                float bw = 34 * Mathf.Clamp(e.def.size, 0.8f, 1.6f);
                var r = new Rect(v.x - bw / 2, v.y, bw, 5);
                Bar(r, e.hp / e.maxHp, e.poisonT > 0 ? Access.Poison : Access.Foe, new Color(0, 0, 0, 0.7f));
                if (e.shield > 0) Fill(new Rect(r.x, r.y - 3, r.width * Mathf.Clamp01(e.shield / (e.def.shield * e.dmgScale)), 2), new Color(0.5f, 0.85f, 1f));
                if (e.stunT > 0) Label(new Rect(v.x - 30, v.y - 24, 60, 22), "zzz", 16, new Color(0.7f, 0.9f, 1f), TextAnchor.MiddleCenter, true, true);
            }
            // bar HP sekutu
            foreach (var u in b.units)
            {
                if (u.dead) continue;
                bool hero = u.isHero;
                if (!hero && u.hp >= u.maxHp) continue;
                var v = WorldToVirt(u.root.position + Vector3.up * (hero ? 1.35f : 0.9f), out bool vis);
                if (!vis) continue;
                float bw = hero ? 44 : 26;
                Bar(new Rect(v.x - bw / 2, v.y, bw, hero ? 6 : 4), u.hp / u.maxHp, Access.Ally, new Color(0, 0, 0, 0.7f));
                if (u.stunT > 0) Label(new Rect(v.x - 40, v.y - 24, 80, 22), "pusing", 16, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter, true, true);
            }
            // teks melayang
            foreach (var t in Fx.I.texts)
            {
                var v = WorldToVirt(t.pos, out bool vis);
                if (!vis) continue;
                DrawFloatText(t, v);
            }
            // penanda titik bangun kosong saat tutorial
            if (tutStep == TutTap || tutStep == TutBuild)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                foreach (var sp in b.level.spots)
                {
                    if (sp.tower != null) continue;
                    var v = WorldToVirt(sp.pos + Vector3.up * 0.6f, out bool vis);
                    if (vis) Tex(new Rect(v.x - 7, v.y - 24 - pulse * 6, 14, 14), Icons.Circle, new Color(1f, 0.82f, 0.3f, 0.72f));
                }
            }
        }

        void DrawTopHud(Battle b)
        {
            string wv = b.stage.endless ? "Gel. " + Mathf.Max(1, b.waves.current + 1) : "Gel. " + Mathf.Max(0, b.waves.current + 1) + "/" + b.stage.waveCount;
            float x = W - 16;
            if (Kit)
            {
                Block(new Rect(12, 10, 440, 62));
                HudPill(new Rect(22, 14, 108, 54), Icons.Heart, new Color(1f, 0.3f, 0.34f), "nyawa", b.lives, b.lives <= 5 ? new Color(1f, 0.55f, 0.5f) : Cream);
                HudPill(new Rect(148, 14, 132, 54), Icons.Coin, Gold, "emas", b.gold, new Color(1f, 0.88f, 0.5f));
                var wr = new Rect(292, 14, 156, 54);
                Panel(wr, new Color(0, 0, 0, 0.5f), false);
                Label(new Rect(wr.x, wr.y - 4, wr.width, wr.height), wv, 21, Cream, TextAnchor.MiddleCenter, true, true);
                if (!b.stage.endless)   // garis kemajuan gelombang di dasar kapsul
                {
                    var pb = new Rect(wr.x + 26, wr.yMax - 15, wr.width - 52, 4);
                    Fill(pb, new Color(0, 0, 0, 0.6f));
                    Fill(new Rect(pb.x, pb.y, pb.width * Mathf.Clamp01((b.waves.current + 1f) / b.stage.waveCount), pb.height), Gold);
                }
                x -= 80; if (IconButton(new Rect(x, 10, 80, 66), icPause, "II", BtnBrown)) showPause = true;
                x -= 102; var sr = new Rect(x, 10, 92, 66);
                if (Button(sr, "", g.speed > 1 ? BtnBlue : BtnBrown, 24)) g.speed = g.speed >= 3 ? 1 : g.speed + 1;
                Tex(new Rect(sr.x + 15, sr.y + 18, 28, 28), icPlay, Color.white);
                if (Rep) StrokeText(new Rect(sr.x + 42, sr.y - 1, 34, sr.height), "x" + g.speed, RawStyle(24, true, TextAnchor.MiddleCenter, false), Cream, 1.3f);
                x -= 90; if (IconButton(new Rect(x, 10, 80, 66), icPlus, "+", BtnBrown)) g.rig.Zoom(0.85f);
                x -= 90; if (IconButton(new Rect(x, 10, 80, 66), icMinus, "-", BtnBrown)) g.rig.Zoom(1.18f);
                return;
            }
            var r = new Rect(16, 12, 420, 64);
            Panel(r, new Color(0, 0, 0, 0.55f));
            Tex(new Rect(r.x + 12, r.y + 15, 34, 34), Icons.Heart, new Color(0.95f, 0.25f, 0.3f));
            NumLabel("nyawa", new Rect(r.x + 52, r.y, 70, 64), b.lives, 26, Cream);
            Coin(r.x + 122, r.y + 15, 34);
            NumLabel("emas", new Rect(r.x + 162, r.y, 90, 64), b.gold, 26, Gold);
            Label(new Rect(r.x + 262, r.y, 150, 64), wv, 22, Cream, TextAnchor.MiddleLeft, true, true);

            // kanan atas
            x -= 76; if (Button(new Rect(x, 12, 72, 64), "II", BtnBrown, 26)) showPause = true;
            x -= 92; if (Button(new Rect(x, 12, 88, 64), "x" + g.speed, g.speed > 1 ? BtnBlue : BtnBrown, 26)) g.speed = g.speed >= 3 ? 1 : g.speed + 1;
            x -= 76; if (Button(new Rect(x, 12, 72, 64), "+", BtnBrown, 30)) g.rig.Zoom(0.85f);
            x -= 76; if (Button(new Rect(x, 12, 72, 64), "-", BtnBrown, 30)) g.rig.Zoom(1.18f);
        }

        void HudPill(Rect r, Texture icon, Color tint, string key, int value, Color c)
        {
            Panel(r, new Color(0, 0, 0, 0.5f), false);
            const float d = 48;
            Tex(new Rect(r.x - 9, r.center.y - d / 2 + 2, d, d), icon, new Color(0, 0, 0, 0.5f));
            Tex(new Rect(r.x - 10, r.center.y - d / 2 - 1, d, d), icon, tint);
            NumLabel(key, new Rect(r.x + d - 6, r.y - 1, r.width - d - 4, r.height), value, 27, c);
        }

        float bossGhost = 1f; Enemy bossShown;   // sisa HP boss yang menyusul pelan setelah pukulan besar

        void DrawBossBar(Battle b)
        {
            foreach (var e in b.enemies)
            {
                if (!e.Active || !e.def.boss) continue;
                float f = e.hp / e.maxHp;
                if (Kit)
                {
                    if (bossShown != e) { bossShown = e; bossGhost = f; }
                    if (Rep) bossGhost = Mathf.Max(f, Mathf.MoveTowards(bossGhost, f, Time.unscaledDeltaTime * 0.22f));
                    var br = new Rect(W / 2 - 250, 104, 520, 28);
                    var m = new Rect(br.x - 58, 74, 76, 76);
                    KitBar(new Rect(br.x - 6, br.y, br.width, br.height), f, e.enraged ? new Color(1f, 0.32f, 0.1f) : new Color(0.86f, 0.13f, 0.17f), true, bossGhost);
                    Tex(m, kOrb, new Color(0.62f, 0.16f, 0.16f));
                    Icon(new Rect(m.x + 11, m.y + 9, 54, 54), "e_" + e.def.id);
                    Tex(m, kRing, Color.white);
                    if (Rep)
                    {
                        StrokeText(new Rect(br.x + 26, 76, 420, 28), Loc.Tr(e.def.name) + (e.enraged ? "  <color=#ff7a4a>" + Loc.Tr("MENGAMUK") + "</color>" : ""), RawStyle(Access.Scale(24), true, TextAnchor.MiddleLeft, false), new Color(1f, 0.9f, 0.72f), 1.6f);
                        StrokeText(new Rect(br.x, br.y - 1, br.width - 12, br.height), Mathf.CeilToInt(f * 100f) + "%", RawStyle(Access.Scale(17), true, TextAnchor.MiddleCenter, false), Cream, 1.2f);
                    }
                    break;
                }
                var r = new Rect(W / 2 - 280, 84, 560, 46);
                Panel(r, new Color(0, 0, 0, 0.6f), false);
                Icon(new Rect(r.x + 4, r.y - 6, 54, 54), "e_" + e.def.id);
                Label(new Rect(r.x + 62, r.y + 2, 400, 20), e.def.name + (e.enraged ? "  <color=#ff5040>MENGAMUK</color>" : ""), 18, Cream, TextAnchor.MiddleLeft, true, true);
                Bar(new Rect(r.x + 62, r.y + 26, r.width - 76, 12), f, new Color(0.85f, 0.15f, 0.2f), new Color(0.1f, 0.05f, 0.05f));
                break;
            }
        }

        void DrawBottomLeft(Battle b)
        {
            float y = H - 112;
            var h = b.hero;
            if (h != null)
            {
                var pr = new Rect(16, y, 96, 96);
                if (heroSel) CardGlow(pr, new Color(0.6f, 1f, 0.55f, 0.9f));
                if (Kit) { Block(pr); Panel(pr, heroSel ? new Color(0.35f, 0.6f, 0.3f) : new Color(0.3f, 0.2f, 0.16f, 0.95f), false, true); }
                else Panel(pr, heroSel ? new Color(0.35f, 0.6f, 0.3f) : new Color(0, 0, 0, 0.6f));
                Icon(new Rect(pr.x + 6, pr.y + 5, 84, 76), "h_" + h.def.id);
                CardPlate(pr, 34);
                Label(new Rect(pr.x + 10, pr.y + 6, 56, 20), "Lv" + h.level, 16, Gold, TextAnchor.MiddleLeft, true, true);
                if (h.dead)
                {
                    Fill(new Rect(pr.x + 4, pr.y + 4, 88, 80), new Color(0, 0, 0, 0.6f));
                    Label(new Rect(pr.x, pr.y, 96, 86), Mathf.CeilToInt(h.respawnT) + "s", 26, Cream, TextAnchor.MiddleCenter, true, true);
                }
                Bar(new Rect(pr.x + 9, pr.y + 79, 78, Kit ? 11 : 7), h.hp / h.maxHp, Access.Ally, new Color(0, 0, 0, 0.7f));
                if (Hit(pr) && !h.dead)
                {
                    bool was = heroSel; Deselect(); heroSel = !was;
                    if (heroSel) { g.rig.focus = Vector3.Lerp(g.rig.focus, h.pos, 0.5f); }
                }
                // jurus hero
                var sr = new Rect(120, y + 4, 92, 92);
                if (Kit)
                {
                    if (SkillMedal(new Rect(122, y, 84, 100), "burst", Color.Lerp(h.def.c2, new Color(0.55f, 0.3f, 0.9f), 0.35f), h.SkillReady && !h.dead, false, h.dead ? 1f : h.skillT / h.SkillCd, h.skillT, h.def.skillName)) h.UseSkill();
                }
                else if (Button(sr, "", BtnPurple, 18, h.SkillReady))
                {
                    h.UseSkill();
                }
                if (!Kit) {
                SkillPlate(new Rect(sr.x + 22, sr.y + 5, 48, 48), "burst", Color.Lerp(h.def.c2, new Color(0.55f, 0.3f, 0.9f), 0.35f), h.SkillReady && !h.dead);
                Label(new Rect(sr.x, sr.y + 50, sr.width, 40), h.def.skillName, 16, Cream, TextAnchor.MiddleCenter, true, true, true);
                Cooldown(sr, h.dead ? 1f : h.skillT / h.SkillCd, h.skillT); }
            }
            // mantra (dimatikan oleh aturan mode Besi / tantangan tertentu)
            if (b.rules.noSpells) return;
            if (Kit)
            {
                if (SkillMedal(new Rect(224, y, 84, 100), "bolt", new Color(0.3f, 0.55f, 1f), b.spells.PetirReady, cast == 1, b.spells.petirT / b.spells.PetirCd, b.spells.petirT, "Petir")) { cast = cast == 1 ? 0 : 1; selSpot = null; selTower = null; heroSel = false; }
                if (SkillMedal(new Rect(326, y, 84, 100), "shield", new Color(0.35f, 0.62f, 0.3f), b.spells.BalaReady, cast == 2, b.spells.balaT / b.spells.BalaCd, b.spells.balaT, "Bala")) { cast = cast == 2 ? 0 : 2; selSpot = null; selTower = null; heroSel = false; }
                return;
            }
            var pr2 = new Rect(222, y + 4, 92, 92);
            if (Button(pr2, "", cast == 1 ? BtnGreen : BtnBlue, 18, b.spells.PetirReady)) { cast = cast == 1 ? 0 : 1; selSpot = null; selTower = null; heroSel = false; }
            SkillPlate(new Rect(pr2.x + 17, pr2.y + 4, 58, 58), "bolt", new Color(0.3f, 0.55f, 1f), b.spells.PetirReady);
            Label(new Rect(pr2.x, pr2.y + 62, pr2.width, 24), "Petir", 16, Cream, TextAnchor.MiddleCenter, true, true);
            Cooldown(pr2, b.spells.petirT / b.spells.PetirCd, b.spells.petirT);

            var pr3 = new Rect(324, y + 4, 92, 92);
            if (Button(pr3, "", cast == 2 ? BtnGreen : BtnBrown, 18, b.spells.BalaReady)) { cast = cast == 2 ? 0 : 2; selSpot = null; selTower = null; heroSel = false; }
            SkillPlate(new Rect(pr3.x + 17, pr3.y + 4, 58, 58), "shield", new Color(0.35f, 0.62f, 0.3f), b.spells.BalaReady);
            Label(new Rect(pr3.x, pr3.y + 62, pr3.width, 24), "Bala", 16, Cream, TextAnchor.MiddleCenter, true, true);
            Cooldown(pr3, b.spells.balaT / b.spells.BalaCd, b.spells.balaT);
        }

        void Cooldown(Rect r, float frac, float secs)
        {
            if (frac <= 0) return;
            frac = Mathf.Clamp01(frac);
            Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, (r.height - 6) * frac), new Color(0, 0, 0, 0.55f));
            if (secs > 0) Label(r, Mathf.CeilToInt(secs).ToString(), 24, Cream, TextAnchor.MiddleCenter, true, true);
        }

        void DrawWaveButton(Battle b)
        {
            var wm = b.waves;
            if (!wm.CanCall) return;
            var r = new Rect(W - 236, H - 104, 220, 88);
            string label;
            if (!wm.Started) label = "MULAI!";
            else label = wm.EarlyBonus > 0 ? "PANGGIL\n+" + wm.EarlyBonus + " emas" : "PANGGIL";
            float pulse = wm.Started ? 0 : Mathf.Sin(Time.unscaledTime * 4f) * 0.08f;
            if (Button(r, label, Color.Lerp(BtnRed, Color.white, pulse), 24))
            {
                wm.Call();
            }
            if (wm.Started && wm.countdown > 0)
            {
                Fill(new Rect(r.x + 8, r.yMax - 12, (r.width - 16) * (wm.countdown / WaveManager.Gap), 5), Gold);
            }
            // pratinjau gelombang berikutnya (disembunyikan saat panel menara/menu bangun terbuka agar tidak bertumpuk)
            if (selTower != null || selSpot != null) return;
            var next = wm.Next;
            if (next == null) return;
            var ids = new System.Collections.Generic.List<string>();
            var counts = new System.Collections.Generic.List<int>();
            foreach (var grp in next.groups)
            {
                int i = ids.IndexOf(grp.enemyId);
                if (i < 0) { ids.Add(grp.enemyId); counts.Add(grp.count); } else counts[i] += grp.count;
            }
            int n = Mathf.Min(ids.Count, 4);
            const float tile = 72;
            var pr = new Rect(W - 16 - n * tile - 10, r.y - tile - 16, n * tile + 10, tile + 8);
            Panel(pr, new Color(0, 0, 0, 0.55f));
            for (int i = 0; i < n; i++)
            {
                var ir = new Rect(pr.x + 6 + i * tile, pr.y + 4, tile - 4, tile - 4);
                bool seen = Meta.Data.seen.Contains(ids[i]);
                if (seen) Icon(ir, "e_" + ids[i]);
                else Label(ir, "?", 30, Dim, TextAnchor.MiddleCenter, true);
                Label(new Rect(ir.x, ir.yMax - 22, ir.width - 2, 22), "x" + counts[i], 18, DB.Enemy(ids[i]).boss ? new Color(1f, 0.4f, 0.3f) : Cream, TextAnchor.MiddleRight, true, true);
                if (DB.Enemy(ids[i]).flying)
                {
                    Fill(new Rect(ir.x, ir.y, ir.width, 20), new Color(0.1f, 0.25f, 0.4f, 0.85f));
                    Label(new Rect(ir.x, ir.y, ir.width, 20), "udara", 16, new Color(0.75f, 0.92f, 1f), TextAnchor.MiddleCenter, true);
                }
            }
            Label(new Rect(pr.x - 60, pr.y - 25, pr.width + 60, 24), "Berikutnya:", 17, Cream, TextAnchor.MiddleRight, true, true);
        }

        void DrawHints(Battle b)
        {
            string hint = null;
            if (cast == 1) hint = "Ketuk lokasi untuk menjatuhkan PETIR BATARA";
            else if (cast == 2) hint = "Ketuk dekat jalan untuk memanggil BALA BANTUAN";
            else if (cast == 3) hint = "Ketuk dekat jalan untuk memindahkan titik kumpul pendekar";
            else if (cast == 4) hint = "Ketuk tanah kosong untuk memindahkan menara (gratis)";
            else if (heroSel) hint = "Ketuk peta untuk memindahkan " + b.hero.def.name;
            if(hint==null&&selTower!=null&&selTower.level>=3&&selTower.firstElement==TowerElement.None)
                hint=Loc.En?"Select an element twice to infuse a tower.":"Ketuk elemen dua kali untuk menginfus menara.";
            if(hint==null&&Live.Stat("tutorial:first-fusion")==0&&selTower!=null&&selTower.level>=3&&selTower.secondElement==TowerElement.None&&selTower.firstElement!=TowerElement.None)
                hint=Loc.En?"Reach level 5 and add a different element to fuse.":"Capai level 5 dan tambahkan elemen berbeda untuk fusi.";
            if (hint == null && b.rules.expeditionFeatured)
            {
                string gamelan = b.HasFusedGamelan ? "✓" : "0/1";
                hint = ElementWeather.Name(b.rules.elementalWeather, Loc.En) + "  •  Gamelan " + gamelan +
                    "  •  " + (Loc.En ? "Conduction " : "Konduksi ") + b.FeaturedConduction + "/3";
            }
            if(hint==null&&b.rules.elementalWeather>0)
                hint=ElementWeather.Name(b.rules.elementalWeather,Loc.En)+" • "+(Loc.En?"Matching elements: +5% damage":"Elemen sesuai cuaca: +5% damage");
            if (hint == null) return;
            var r = new Rect(W / 2 - 330, 84, 660, 44);
            if (b.enemies.Exists(e => e.def.boss && e.Active)) r.y = Kit ? 154 : 140;
            Panel(r, new Color(0, 0, 0, 0.6f), false);
            Label(r, hint, 20, Gold, TextAnchor.MiddleCenter, true, true);
            if (cast != 0 && Button(new Rect(r.xMax + 8, r.y - 4, 104, 52), "Batal", BtnRed, 20)) cast = 0;
        }

        // ---------------------------------------------------------------- menu bangun
        void DrawBuildMenu(Battle b)
        {
            // Panel samping (di sisi layar yang jauh dari slot) supaya slot & jangkauan tetap terlihat.
            var v = WorldToVirt(selSpot.pos, out bool vis);
            const float cw = 150, ch = 156, gap = 8, pad = 12;
            const int cols = 3;   // 6 menara: 3 kolom x 2 baris
            float pw = cols * cw + (cols - 1) * gap + 2 * pad, ph = pad + 40 + 2 * ch + gap + 8 + 60 + 8 + 54 + pad;
            float px = (!vis || v.x < W / 2) ? W - pw - 16 : 16;
            if (Kit) px += px > W / 2 ? -14 : 14;
            var pr = new Rect(px, Kit ? 96 : 84, pw, ph);
            Panel(Kit ? new Rect(pr.x - 16, pr.y - 8, pw + 32, ph + 22) : pr, new Color(0.1f, 0.07f, 0.05f, 0.92f));
            Label(new Rect(pr.x + pad, pr.y + pad, pw - 2 * pad - 50, 36), "BANGUN MENARA", 22, Gold, TextAnchor.MiddleLeft, true, true);
            if (IconButton(new Rect(pr.xMax - pad - 62, pr.y + pad - 12, 62, 50), icClose, "X", BtnRed, 20)) { selSpot = null; armed = null; return; }

            TowerDef pick = null; TowerKind pickKind = TowerKind.Panah;
            int i = 0;
            foreach (TowerKind k in System.Enum.GetValues(typeof(TowerKind)))
            {
                var d = DB.Towers[k];
                var L = d.baseLevels[0];
                var r = new Rect(pr.x + pad + (i % cols) * (cw + gap), pr.y + pad + 40 + (i / cols) * (ch + gap), cw, ch);
                bool afford = b.gold >= L.cost;
                bool allowedK = b.rules.Allows(k) && d.Unlocked;   // mode Besi / menara baru yang belum terbuka
                string key = "build_" + d.id;
                bool isArmed = armed == key && allowedK;
                if (Button(r, "", isArmed ? BtnGreen : BtnBrown, 16, allowedK))
                {
                    if (isArmed && afford) { DoBuild(b, k); return; }
                    armed = key;
                }
                if (!allowedK) Label(new Rect(r.x, r.y + r.height / 2 - 14, r.width, 28), d.Unlocked ? "Tidak tersedia" : d.unlockText, 16, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleCenter, true, true);
                if (isArmed) { pick = d; pickKind = k; if (Kit) CardGlow(r, new Color(0.65f, 1f, 0.6f, 0.85f)); else Fill(new Rect(r.x, r.y, r.width, 4), Gold); }
                CardPlate(r, 84);
                Icon(new Rect(r.x + (cw - 78) / 2, r.y + 6, 78, 70), "t_" + d.id);
                Label(new Rect(r.x + 4, r.y + 76, cw - 8, 24), L.name, 16, Cream, TextAnchor.MiddleCenter, true, true);
                string tag = k == TowerKind.Pendekar ? "Penghadang" : k == TowerKind.Gamelan ? "Pendukung" : d.hitsAir ? "Darat + Udara" : "Darat saja";
                Label(new Rect(r.x + 4, r.y + 100, cw - 8, 22), tag, 16, d.hitsAir ? new Color(0.7f, 0.9f, 1f) : Dim, TextAnchor.MiddleCenter, false, true);
                Coin(r.x + cw / 2 - 34, r.y + 124, 24);
                Label(new Rect(r.x + cw / 2 - 6, r.y + 122, 70, 28), L.cost.ToString(), 22, afford ? Gold : new Color(1f, 0.42f, 0.36f), TextAnchor.MiddleLeft, true, true);
                i++;
            }

            float y = pr.y + pad + 40 + 2 * ch + gap + 8;
            var dr = new Rect(pr.x + pad, y, pw - 2 * pad, 60);
            Fill(dr, new Color(0, 0, 0, 0.35f));
            var br = new Rect(pr.x + pad, y + 68, pw - 2 * pad, 54);
            if (pick == null)
            {
                Label(dr, "Pilih menara untuk melihat kemampuan & jangkauannya.", 16, Dim, TextAnchor.MiddleCenter, false, false, true);
                Button(br, "BANGUN", BtnGrey, 22, false);
                return;
            }
            var L0 = pick.baseLevels[0];
            string stat = pickKind == TowerKind.Gamelan
                ? "Menara di sekitar +" + Mathf.RoundToInt(L0.buff * 100) + "% damage, jangkauan " + L0.range.ToString("0.#")
                : pickKind == TowerKind.Pendekar
                ? L0.soldiers + " pendekar, HP " + L0.soldierHp + ", jangkauan " + L0.range.ToString("0.#")
                : "Serang " + L0.damage + " tiap " + L0.interval.ToString("0.0#") + " dtk, jangkauan " + L0.range.ToString("0.#") + (L0.splash > 0 ? ", ledakan area" : "");
            Label(new Rect(dr.x + 8, dr.y + 2, dr.width - 16, dr.height - 4), pick.desc + "\n<color=#ffd34a>" + stat + "</color>", 16, Cream, TextAnchor.MiddleCenter, false, false, true);
            bool can = b.gold >= L0.cost;
            if (Button(br, can ? "BANGUN  (" + L0.cost + " emas)" : "Emas kurang (" + L0.cost + ")", BtnGreen, 22, can)) DoBuild(b, pickKind);
        }

        void DoBuild(Battle b, TowerKind k)
        {
            var t = b.Build(selSpot, k);
            selSpot = null; armed = null;
            if (t != null) Haptics.Light();
        }

        // ---------------------------------------------------------------- panel menara
        void DrawTowerPanel(Battle b)
        {
            var t = selTower;
            var L = t.L;
            float pw = Mathf.Min(800, W - 40), ph = t.level >= 3 ? 372 : 190;
            var pr = new Rect(W / 2 - pw / 2, H - (Kit ? 132 : 118) - ph, pw, ph);
            Panel(Kit ? new Rect(pr.x - 18, pr.y - 12, pw + 36, ph + 26) : pr, new Color(0.1f, 0.07f, 0.05f, 0.92f));
            string key = "t_" + t.def.id + (t.branch == 1 ? "_A" : t.branch == 2 ? "_B" : "");
            Icon(new Rect(pr.x + 8, pr.y + 8, 110, 110), key);
            Stars(pr.x + 18, pr.y + 124, 16, Mathf.Min(t.level, 5), 5);
            Label(new Rect(pr.x + 126, pr.y + 6, pw - 140 - 220, 32), t.Recipe == null ? L.name : (Loc.En ? t.Recipe.TitleEn : t.Recipe.TitleId), 24, Gold, TextAnchor.MiddleLeft, true, true);
            if (Button(new Rect(pr.xMax - 210, pr.y - 4, 134, 50), cast == 4 ? "Batal" : "Pindah", cast == 4 ? BtnGreen : BtnBrown, 18)) cast = cast == 4 ? 0 : 4;

            string stats;
            if (t.def.kind == TowerKind.Pendekar)
                stats = "Prajurit: " + L.soldiers + "   HP: " + L.soldierHp + "   Serang: " + L.soldierDmg + "   Armor: " + Mathf.RoundToInt(L.soldierArmor * 100) + "%";
            else if (t.def.kind == TowerKind.Gamelan)
                stats = "Aura: +" + Mathf.RoundToInt(L.buff * 100) + "% damage" + (L.buffSpd > 0 ? ", +" + Mathf.RoundToInt(L.buffSpd * 100) + "% kecepatan" : "") + "   Jangkauan: " + t.Range.ToString("0.0") + (L.damage > 0 ? "   Gong: " + L.damage + " tiap " + L.interval.ToString("0.#") + "s" : "");
            else
            {
                stats = "Damage: " + Mathf.RoundToInt(t.Dmg) + "   Jeda: " + t.Interval.ToString("0.0") + "s   Jangkauan: " + t.Range.ToString("0.0") + "   DPS: " + Mathf.RoundToInt(t.Dps);
                if (L.splash > 0) stats += "   Area: " + t.Splash.ToString("0.0");
            }
            Label(new Rect(pr.x + 126, pr.y + 44, pw - 140, 24), stats + "   Kill: " + t.kills, 16, Cream, TextAnchor.MiddleLeft, false, false);
            string extra = !string.IsNullOrEmpty(L.desc) ? L.desc : t.def.desc;
            Label(new Rect(pr.x + 126, pr.y + 67, pw - 140, 24), extra, 16, Dim, TextAnchor.MiddleLeft, false, false);

            float by = pr.y + 95, bh = 87;
            float bx = pr.x + 126;
            // upgrade / cabang
            if (t.NeedsBranch)
            {
                for (int k = 1; k <= 2; k++)
                {
                    var bl = (k == 1 ? t.def.branchA : t.def.branchB)[0];
                    var r = new Rect(bx, by, 190, bh);
                    string ak = "br" + k;
                    bool afford = b.gold >= bl.cost;
                    if (Button(r, "", armed == ak ? BtnGreen : BtnPurple, 16, true))
                    {
                        if (!afford) Toast("Emas tidak cukup!");
                        else if (armed == ak) { b.Branch(t, k); armed = null; }
                        else armed = ak;
                    }
                    Icon(new Rect(r.x + 4, r.y + 6, 62, 62), "t_" + t.def.id + (k == 1 ? "_A" : "_B"));
                    Label(new Rect(r.x + 70, r.y + 8, 112, 46), bl.name, 16, Cream, TextAnchor.UpperLeft, true, true, true);
                    Coin(r.x + 70, r.yMax - 30, 20);
                    Label(new Rect(r.x + 94, r.yMax - 32, 80, 24), bl.cost.ToString(), 18, afford ? Gold : new Color(0.9f, 0.4f, 0.35f), TextAnchor.MiddleLeft, true, true);
                    if (armed == ak)
                    {
                        var dr = new Rect(pr.x, pr.y - (Kit ? 72 : 58), pw, 52);
                        Panel(dr, new Color(0, 0, 0, 0.8f));
                        Label(new Rect(dr.x + 10, dr.y, dr.width - 20, dr.height), "<b>" + bl.name + "</b>: " + bl.desc + "  <color=#ffd34a>Ketuk lagi untuk memilih.</color>", 16, Cream, TextAnchor.MiddleCenter, false, false, true);
                    }
                    bx += 198;
                }
            }
            else if (!t.IsMax)
            {
                int c = t.NextCost;
                var next = t.def.Get(t.level + 1, t.branch);
                var r = new Rect(bx, by, 200, bh);
                bool afford = b.gold >= c;
                if (Button(r, "", armed == "up" ? BtnGreen : BtnBlue, 16, true))
                {
                    if (!afford) Toast("Emas tidak cukup!");
                    else if (armed == "up") { b.Upgrade(t); armed = null; Haptics.Light(); }
                    else armed = "up";
                }
                Label(new Rect(r.x, r.y + 6, r.width, 26), armed == "up" ? "Yakin?" : "UPGRADE", 20, Cream, TextAnchor.MiddleCenter, true, true);
                Label(new Rect(r.x, r.y + 30, r.width, 24), "ke: " + next.name, 16, Dim, TextAnchor.MiddleCenter, false, false);
                Coin(r.x + 62, r.yMax - 32, 22);
                Label(new Rect(r.x + 88, r.yMax - 34, 80, 26), c.ToString(), 20, afford ? Gold : new Color(0.9f, 0.4f, 0.35f), TextAnchor.MiddleLeft, true, true);
                bx += 208;
            }
            else
            {
                Label(new Rect(bx, by, 200, bh), "LEVEL MAKS", 20, Gold, TextAnchor.MiddleCenter, true, true);
                bx += 208;
            }

            float right = pr.xMax - 8;
            // jual
            var sr = new Rect(right - 116, by, 116, bh);
            if (Button(sr, armed == "sell" ? "Yakin?" : "Jual\n+" + t.SellValue, BtnRed, 17))
            {
                if (armed == "sell") { b.Sell(t); selTower = null; armed = null; return; }
                armed = "sell";
            }
            right -= 124;
            // target / titik kumpul
            var tr = new Rect(right - 116, by, 116, bh);
            if (t.def.kind == TowerKind.Pendekar)
            {
                if (Button(tr, "Titik\nKumpul", cast == 3 ? BtnGreen : BtnBrown, 17)) { cast = cast == 3 ? 0 : 3; }
            }
            else if (t.def.kind != TowerKind.Gamelan && Button(tr, "Target:\n" + t.mode, BtnBrown, 17))
            {
                t.mode = (TargetMode)(((int)t.mode + 1) % 4);
            }
            if (t.level >= 3)
            {
                float cw = (pw - 40) / 4f;
                for (int i = 1; i <= ElementCatalog.ElementCount; i++)
                {
                    var e = (TowerElement)i;
                    string n = ElementName(e);
                    string token = "element_" + i;
                    bool can = t.CanInfuse(e);
                    var er = new Rect(pr.x + 12 + ((i - 1) % 4) * (cw + 4), pr.y + 189 + ((i - 1) / 4) * 90, cw, 82);
                    string caption = t.HasElement(e) ? n + " ✓" : can ? n + "\n" + t.ElementCost : n;
                    if (can && Button(er, armed == token ? "Yakin?" : caption, Tower.ElementColor(e), 20))
                    {
                        if (b.gold < t.ElementCost) Toast("Emas tidak cukup!");
                        else if (armed == token) { b.Infuse(t, e); armed = null; }
                        else armed = token;
                    }
                    else if (!can) Label(er, caption, 17, t.HasElement(e) ? Gold : Dim, TextAnchor.MiddleCenter, true, true);
                }
            }
            // tombol tutup
            if (IconButton(new Rect(pr.xMax - 64, pr.y - 4, 56, 50), icClose, "x", BtnRed, 18)) Deselect();
        }

        // ---------------------------------------------------------------- popup & tutorial
        void DrawNewEnemy(Battle b)
        {
            var e = b.newEnemyPopup;
            Shade(0.5f);
            var r = new Rect(W / 2 - 350, H / 2 - 215, 700, 420);
            Panel(r, PanelBg);
            Label(new Rect(r.x, r.y + 28, r.width, 30), e.boss ? "BOSS DATANG!" : "MUSUH BARU!", 22, e.boss ? new Color(1f, 0.4f, 0.3f) : Gold, TextAnchor.MiddleCenter, true, true);
            Panel(new Rect(r.x + 34, r.y + 72, 190, 190), new Color(0.25f, 0.18f, 0.12f));
            Icon(new Rect(r.x + 39, r.y + 77, 180, 180), "e_" + e.id);
            Label(new Rect(r.x + 244, r.y + 70, r.width - 280, 40), e.name, 32, Cream, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(r.x + 244, r.y + 114, r.width - 280, 194), EnemyStats(e) + "\n" + e.lore, 20, Cream, TextAnchor.UpperLeft, false, false, true);
            if (Button(new Rect(r.x + r.width / 2 - 120, r.yMax - 102, 240, 74), "Siap!", BtnGreen, 24)) b.newEnemyPopup = null;
        }

        static string EnemyStats(EnemyDef e)
        {
            string sp = e.speed >= 2f ? "Sangat cepat" : e.speed >= 1.5f ? "Cepat" : e.speed >= 1f ? "Sedang" : "Lambat";
            string s = "HP: <b>" + e.hp + "</b>   Kecepatan: <b>" + sp + "</b>";
            if (e.armor > 0) s += "\nArmor: <b>" + Mathf.RoundToInt(e.armor * 100) + "%</b>";
            if (e.mres > 0) s += (e.armor > 0 ? "   " : "\n") + "Tahan sihir: <b>" + Mathf.RoundToInt(e.mres * 100) + "%</b>";
            if (e.flying) s += "\n<color=#9fd8ff>Terbang</color>";
            if (e.lives > 1) s += "   Nyawa diambil: " + e.lives;
            return s;
        }

        void DrawPause(Battle b)
        {
            Shade(0.6f);
            var r = new Rect(W / 2 - 230, H / 2 - 250, 460, 500);
            Panel(r, PanelBg);
            Label(new Rect(r.x, r.y + 16, r.width, 50), "JEDA", 40, Gold, TextAnchor.MiddleCenter, true, true);
            float y = r.y + 96;
            if (Button(new Rect(r.x + 50, y, 360, 78), "Lanjutkan", BtnGreen, 24)) showPause = false;
            y += 88;
            if (Button(new Rect(r.x + 50, y, 360, 78), "Ulangi Stage", BtnBlue, 24)) { showPause = false; g.Restart(); }
            y += 88;
            float sv = Sfx.Enabled ? Sfx.Master : 0f, nv = SliderRow(new Rect(r.x + 50, y, 360, 78), "Suara", sv);
            if (nv != sv) SetMasterVolume(nv, true);
            y += 88;
            if (Button(new Rect(r.x + 50, y, 360, 78), "Keluar ke Peta", BtnRed, 24)) { showPause = false; g.QuitBattleToMap(); }
        }



        Battle expeditionCard;
        bool expeditionCardQueued;
        void DrawExpeditionCard()
        {
            if(expeditionCard==null||Event.current.type!=EventType.Repaint)return;
            var battle=expeditionCard;
            float width=Mathf.Min(940,W-36);
            var card=new Rect((W-width)/2,105,width,510);
            Fill(card,new Color(.075f,.12f,.13f));
            Fill(new Rect(card.x,card.y,card.width,7),Gold);
            Fill(new Rect(card.x+32,card.y+309,card.width-64,2),Gold);
            Label(new Rect(card.x+22,card.y+28,card.width-44,66),"EKSPEDISI NUSANTARA",36,Gold,TextAnchor.MiddleCenter,true);
            Label(new Rect(card.x+24,card.y+101,card.width-48,54),battle.stage.name,28,Cream,TextAnchor.MiddleCenter,true);
            string route=battle.rules.expeditionRisk?(Loc.En?"Wild route":"Jalur Liar"):(Loc.En?"Safe route":"Jalur Aman");
            string climate=ElementWeather.Name(battle.rules.elementalWeather,Loc.En);
            Label(new Rect(card.x+24,card.y+165,card.width-48,40),route+"  •  "+climate+"  •  "+battle.rules.weekId,20,Dim,TextAnchor.MiddleCenter);
            Label(new Rect(card.x+24,card.y+218,card.width-48,73),battle.wavesSurvived+"/12 "+(Loc.En?"waves":"gelombang"),39,Gold,TextAnchor.MiddleCenter,true);
            Label(new Rect(card.x+24,card.y+340,card.width-48,48),Loc.En?"REPLAY CODE":"KODE REPLAY",20,Dim,TextAnchor.MiddleCenter);
            string code=ExpeditionCode.WithScore(ExpeditionCode.Encode(battle.rules.weekId,battle.rules.expeditionBlessing,battle.rules.expeditionRisk),battle.wavesSurvived);
            Label(new Rect(card.x+24,card.y+392,card.width-48,75),code,35,Cream,TextAnchor.MiddleCenter,true);
            if(expeditionCardQueued)return;
            expeditionCardQueued=true;
            g.StartCoroutine(SaveExpeditionCard(S(card),code));
        }

        System.Collections.IEnumerator SaveExpeditionCard(Rect pixels,string code)
        {
            yield return new WaitForEndOfFrame();
            Texture2D texture=null;
            try
            {
                int x=Mathf.CeilToInt(pixels.xMin), right=Mathf.FloorToInt(pixels.xMax);
                int y=Mathf.CeilToInt(Screen.height-pixels.yMax), top=Mathf.FloorToInt(Screen.height-pixels.yMin);
                if(x<0||y<0||right>Screen.width||top>Screen.height||right<=x||top<=y)
                    throw new System.InvalidOperationException("Card is outside the render area.");
                texture=new Texture2D(right-x,top-y,TextureFormat.RGB24,false);
                texture.ReadPixels(new Rect(x,y,right-x,top-y),0,0,false);
                texture.Apply(false);
                string name="Ekspedisi-"+code+".png";
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,name),texture.EncodeToPNG());
                Toast((Loc.En?"Saved: ":"Tersimpan: ")+name);
            }
            catch(System.Exception ex)
            {
                Debug.LogWarning("Expedition card export: "+ex.GetType().Name);
                Toast(Loc.En?"Could not save card":"Kartu gagal disimpan");
            }
            finally
            {
                if(texture!=null)UnityEngine.Object.Destroy(texture);
                expeditionCard=null;
                expeditionCardQueued=false;
            }
        }
        void DrawExpeditionResultCode(Battle b)
        {
            if(b.rules.mode!=PlayMode.Ekspedisi)return;
            var tag=new Rect(W/2-190,16,380,52);
            Panel(tag,PanelBg,false);
            Label(tag,ExpeditionCode.WithScore(ExpeditionCode.Encode(b.rules.weekId,b.rules.expeditionBlessing,b.rules.expeditionRisk),b.wavesSurvived),21,Gold,TextAnchor.MiddleCenter,true);
            if(b.rules.expeditionReferenceScore>=0)
            {
                var row=new Rect(W/2-210,72,420,40);
                Panel(row,PanelBg,false);
                string comparison=(Loc.En?"You":"Kamu")+" "+b.wavesSurvived+"/12  •  "+(Loc.En?"Shared score":"Skor yang dibagikan")+" "+b.rules.expeditionReferenceScore+"/12";
                Label(row,comparison,18,Cream,TextAnchor.MiddleCenter,true);
            }
        }
        void DrawEnd(Battle b)
        {
            endT += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * (Rep ? 1f : 0f);   // bingkai tersendat tidak melompati pose menang
            if (endT < EndDelay) return;
            if(b.rules.mode==PlayMode.Ekspedisi && Button(new Rect(W-220,16,200,52),Loc.En?"Copy result":"Salin hasil",BtnPurple,18))
            {
                string route=b.rules.expeditionRisk?(Loc.En?"Wild":"Liar"):(Loc.En?"Safe":"Aman");
                GUIUtility.systemCopyBuffer="Ekspedisi Nusantara | "+b.rules.weekId+" | "+b.stage.name+" | "+ElementWeather.Name(b.rules.elementalWeather,Loc.En)+" | "+route+" | "+b.wavesSurvived+"/12 | "+ExpeditionCode.WithScore(ExpeditionCode.Encode(b.rules.weekId,b.rules.expeditionBlessing,b.rules.expeditionRisk),b.wavesSurvived);
                Toast(Loc.En?"Result copied":"Hasil disalin");
            }
            if(b.rules.mode==PlayMode.Ekspedisi && Button(new Rect(W-430,16,200,52),Loc.En?"Save PNG":"Simpan PNG",BtnBlue,18))
            {
                expeditionCard=b;
            }
            if (DrawEndArt(b)) { DrawShareButton(b); DrawAdButton(b); DrawExpeditionResultCode(b); return; }   // layar hasil bergambar (bg_victory / bg_defeat)
            Shade(0.55f);
            DrawExpeditionResultCode(b);
            var r = new Rect(W / 2 - 300, H / 2 - 250, 600, 500);
            EndFxBack(b, r);
            Panel(r, PanelBg);
            float y = r.y + 20;
            if (b.stage.endless)
            {
                Label(new Rect(r.x, y, r.width, 60), b.newRecord ? "REKOR BARU!" : "MALAM BERAKHIR", 42, b.newRecord ? Gold : Cream, TextAnchor.MiddleCenter, true, true);
                y += 80;
                Label(new Rect(r.x, y, r.width, 40), "Bertahan " + Mathf.Max(0, b.waves.current) + " gelombang", 28, Cream, TextAnchor.MiddleCenter, true, true);
                y += 44;
                Label(new Rect(r.x, y, r.width, 30), "Rekor terbaik: " + EndBest(b), 20, Dim, TextAnchor.MiddleCenter);
                y += 50;
            }
            else if (b.won)
            {
                Label(new Rect(r.x, y, r.width, 60), "DESA SELAMAT!", 46, Gold, TextAnchor.MiddleCenter, true, true);
                y += 76;
                float sz = 70;
                EndStars(b, r, y, sz);
                y += sz + 16;
                if (b.perfect) { Label(new Rect(r.x, y, r.width, 26), "Sempurna! Tanpa kehilangan nyawa", 18, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true); y += 28; }
            }
            else
            {
                Label(new Rect(r.x, y, r.width, 60), "DESA JATUH...", 46, new Color(1f, 0.45f, 0.35f), TextAnchor.MiddleCenter, true, true);
                y += 80;
                Label(new Rect(r.x, y, r.width, 34), "Kamu bertahan hingga gelombang " + Mathf.Max(1, b.waves.current + 1), 22, Cream, TextAnchor.MiddleCenter);
                y += 40;
                Label(new Rect(r.x + 30, y, r.width - 60, 60), "Tips: coba pilih cabang menara yang berbeda, atau tingkatkan Pusaka dengan bintang.", 17, Dim, TextAnchor.MiddleCenter, false, false, true);
                y += 70;
            }
            KepengIcon(r.x + r.width / 2 - 110, y + 4, 30);
            Label(new Rect(r.x + r.width / 2 - 72, y, 300, 38), "+" + b.kepengEarned + " kepeng", 24, Gold, TextAnchor.MiddleLeft, true, true);
            y += 40;
            Label(new Rect(r.x, y, r.width, 28), "Musuh dikalahkan: " + b.kills + "    XP hero: +" + (b.hero != null ? b.hero.xpEarned + (b.won ? 60 + b.stage.index * 15 : 20) : 0), 17, Dim, TextAnchor.MiddleCenter);
            string extra = EndExtra(b);
            if (extra != null) Label(new Rect(r.x, y + 28, r.width, 26), extra, 18, new Color(1f, 0.82f, 0.4f), TextAnchor.MiddleCenter, true, true);

            float by = r.yMax - 84;
            if (b.won && !b.stage.endless && b.rules.IsNormal)
            {
                if (Button(new Rect(r.x + 40, by, 250, 64), "Ulangi", BtnBlue, 24)) g.Restart();
                if (Button(new Rect(r.xMax - 290, by, 250, 64), "Lanjut", BtnGreen, 26)) ContinueAfterWin(b);
            }
            else
            {
                if (Button(new Rect(r.x + 40, by, 250, 64), "Coba Lagi", BtnGreen, 24)) g.Restart();
                if (Button(new Rect(r.xMax - 290, by, 250, 64), "Ke Peta", BtnBrown, 24)) g.QuitBattleToMap();
            }
            DrawAdButton(b);
            EndFxFront(b);
        }
    }
}


