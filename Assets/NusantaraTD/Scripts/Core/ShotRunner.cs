#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Pemotret otomatis untuk QA visual di CI: jalankan player PC dengan argumen "-ntdshots &lt;folder&gt;".
    /// Memotret menu, lalu satu stage tiap bab dengan menara, hero, dan musuh terpasang (jauh + dekat), kemudian keluar.
    /// Tidak ikut terkompilasi ke APK Android.
    /// </summary>
    public class ShotRunner : MonoBehaviour
    {
        static readonly GameScreen[] Menus = { GameScreen.Menu, GameScreen.Peta, GameScreen.Hero, GameScreen.Bestiari };
        string dir;
        string[] only;

        bool Want(string part)
        {
            if (only == null) return true;
            foreach (var o in only) if (o == part) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-ntdshots");
            if (i < 0 || i + 1 >= a.Length) return;
            var go = new GameObject("ShotRunner");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<ShotRunner>();
            s.dir = a[i + 1];
            int o = System.Array.IndexOf(a, "-ntdonly");   // mis. "bab03,model": hanya bagian itu
            if (o >= 0 && o + 1 < a.Length) s.only = a[o + 1].Split(',');
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;   // Xvfb tanpa pengelola jendela: jendela tidak pernah mendapat fokus
            Directory.CreateDirectory(dir);
            Random.InitState(7);
            Time.captureDeltaTime = 1f / 20f;   // GPU perangkat lunak lambat: waktu game tetap maju teratur
            while (Game.I == null || Game.I.screen == GameScreen.Loading) yield return null;
            var g = Game.I;
            Meta.Data.tutorialDone = true;
            Meta.Data.unlockedStage = DB.CampaignStageCount - 1;
            g.SetGraphicsMode(1);   // Tinggi, tanpa penurunan otomatis

            int n = 0;
            foreach (var s in Menus)
            {
                if (!Want("menu")) break;
                g.Go(s);
                yield return Frames(12);
                yield return Shot((n++).ToString("00") + "_" + s);
            }
            for (int c = 0; c < DB.CampaignStageCount / 10; c++)
            {
                if (!Want("bab" + (c + 1).ToString("00"))) continue;
                // bab 1 difoto di stage pertama (kesan pertama pemain); bab lain di stage ke-5
                g.selStage = c == 0 ? 0 : c * 10 + 4;
                g.selMode = PlayMode.UjiPerforma;   // tanpa hadiah & statistik
                g.StartBattle();
                Populate(g.battle);
                yield return Frames(26);
                string name = "bab" + (c + 1).ToString("00");
                yield return Shot(name + "_jauh");
                g.rig.dist = g.rig.minDist;
                g.rig.focus = CloseUp(g.battle);
                yield return Frames(4);
                yield return Shot(name + "_dekat");
            }
            if (Want("model")) yield return Portraits(g, null);
            if (Want("pose")) yield return Portraits(g, "pose");
            if (Want("fitur")) yield return Features(g);
            if (Want("layar")) yield return Screens(g);
            if (Want("lanjut")) yield return ResumeCheck(g);
            if (Want("toko")) yield return StoreShots(g);
            for (int k = 1; k <= 6; k++) if (Want("klip" + k)) yield return Clip(g, k);
            File.WriteAllText(Path.Combine(dir, "selesai.txt"), Diag.Errors.Length > 0 ? Diag.Errors : "tanpa galat");
            Application.Quit();
        }

        bool skip;

        // Kamera hanya menggambar di dua frame terakhir sebelum foto: GPU perangkat lunak butuh beberapa detik per frame.
        void LateUpdate() { if (skip && Game.I != null && Game.I.rig != null) Game.I.rig.cam.enabled = false; }

        IEnumerator Frames(int n)
        {
            skip = true;
            for (int i = 0; i < n - 2; i++) yield return null;
            skip = false;
            yield return null; yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);   // layar akhir, termasuk UI IMGUI
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(90));
            Destroy(tex);
            File.AppendAllText(Path.Combine(dir, "audit_ukuran.txt"), name + "\n" + Game.I.ui.AuditReport());
            Debug.Log("[ShotRunner] " + name);
        }

        /// <summary>Menara berbagai jenis & tingkat di titik bangun, musuh tersebar di jalur.</summary>
        static void Populate(Battle b)
        {
            b.lives = b.maxLives = 9999;
            var kinds = (TowerKind[])System.Enum.GetValues(typeof(TowerKind));
            int n = 0;
            foreach (var sp in b.level.spots.ToArray())
            {
                if (n >= 9) break;   // sisakan titik kosong agar alas bangun ikut terlihat
                b.gold = 999999;
                var tw = b.Build(sp, kinds[n % kinds.Length]) ?? b.Build(sp, kinds[n % 4]);
                if (tw == null) continue;
                if (n % 3 > 0) { b.Upgrade(tw); b.Upgrade(tw); }
                if (n % 3 == 2) b.Branch(tw, 1 + n / 3 % 2);
                n++;
            }
            b.gold = 480;
            var ids = new System.Collections.Generic.List<string>();
            foreach (var e in DB.EnemyList) if (string.IsNullOrEmpty(e.splitId)) ids.Add(e.id);
            for (int i = 0; i < 16; i++)
            {
                int path = i % b.level.paths.Count;
                var e = b.SpawnEnemy(ids[(b.stage.chapterIndex * 5 + i) % ids.Count], path, b.level.PathLength(path) * (0.12f + 0.045f * i), true);
                if (e != null) e.hp = e.maxHp = 1e6f;   // bertahan sampai terpotret
            }
        }

        static Vector3 CloseUp(Battle b)
        {
            var sum = Vector3.zero; int n = 0;
            for (int i = 0; i < b.enemies.Count && n < 5; i++, n++) sum += b.enemies[i].pos;
            return n > 0 ? sum / n : Vector3.zero;
        }

        /// <summary>Semua layar menu + panel pertempuran (menu bangun, panel menara, jeda) untuk pemeriksaan tata letak.</summary>
        IEnumerator Screens(Game g)
        {
            g.ui.ShotState("menu"); g.Go(GameScreen.Menu);
            yield return Frames(8); yield return Shot("l_menu");
            g.selStage = 12; g.selMode = PlayMode.Normal;
            g.Go(GameScreen.Peta); g.ui.ShotState("popup");
            yield return Frames(10); yield return Shot("l_peta_popup");
            g.ui.ShotState("stage");
            yield return Frames(8); yield return Shot("l_stage");
            g.ui.ShotState("");
            foreach (var s in new[] { GameScreen.Persiapan, GameScreen.Pusaka, GameScreen.Misi, GameScreen.Toko, GameScreen.Bestiari, GameScreen.Pencapaian, GameScreen.Tantangan })
            {
                g.Go(s);
                yield return Frames(8); yield return Shot("l_" + s);
            }
            // Toko Premium, hero khusus, dan Endless (harga contoh; tidak ada pembelian di player ini)
            PaidStore.ShotSetup("nusantara_hero_hanoman");
            g.ui.ShotPremium(true); g.Go(GameScreen.Toko);
            yield return Frames(8); yield return Shot("l_premium");
            g.ui.ShotPremium(false);
            foreach (var id in SaveData.PaidHeroes)
            {
                g.ui.ShotHero(id); g.Go(GameScreen.Hero);
                yield return Frames(12); yield return Shot("l_hero_" + id);
            }
            Meta.Data.stars[9] = 3; Live.SetStat("endless:0", 23); Live.SetStat("endless-goal:0", 2);
            g.Go(GameScreen.Endless);
            yield return Frames(8); yield return Shot("l_endless");
            PaidStore.ShotSetup("nusantara_hero_bundle", "nusantara_endless", "nusantara_skin_pack");
            yield return Frames(4); yield return Shot("l_endless_milik");
            foreach (var id in new[] { "bara_krakatau", "salju_jayawijaya", "emas_sriwijaya", "badai_selatan" })
            {
                Live.SetSkin("hanoman", id); Meta.Data.selectedHero = "hanoman";
                g.ui.ShotSkin(id); g.Go(GameScreen.Toko);
                yield return Frames(12); yield return Shot("l_skin_" + id);
            }
            g.ui.ShotSkin(null);
            g.selStage = 29; g.selMode = PlayMode.TanpaAkhir; g.StartBattle();
            Populate(g.battle);
            yield return Frames(12);
            g.battle.newEnemyPopup = null; g.battle.OfferBlessing();
            yield return Frames(4); yield return Shot("l_berkah");
            g.battle.BlessingOffer = null;
            yield return Frames(3); yield return Shot("l_endless_battle");
            g.selStage = 4; g.selMode = PlayMode.UjiPerforma; g.StartBattle();
            Populate(g.battle);
            yield return Frames(16);
            g.battle.newEnemyPopup = null;
            foreach (var t in new[] { "bangun", "menara", "jeda" })
            {
                g.ui.ShotState(t);
                yield return Frames(4); yield return Shot("l_" + t);
            }
            g.ui.ShotState("");
        }

        // ------------------------------------------------------------------ materi toko
        /// <summary>Progres contoh agar layar koleksi terisi seperti milik pemain yang sudah jauh.</summary>
        static void SampleProgress()
        {
            var d = Meta.Data;
            d.kepeng = 2450;
            for (int i = 0; i < 64; i++) { d.stars[i] = i % 5 == 3 ? 2 : 3; d.bestDiff[i] = 1; }
            d.unlockedStage = 64;
            foreach (var h in DB.Heroes) if (h.chapter < 6 && !d.heroes.Contains(h.id)) d.heroes.Add(h.id);
            foreach (var e in DB.EnemyList) Meta.MarkSeen(e.id);
            foreach (var u in Meta.Upgrades) if (u.tier <= 4 && !d.upgrades.Contains(u.id)) d.upgrades.Add(u.id);
            Meta.AddHeroXp("gatotkaca", 14000);
        }

        /// <summary>Pertempuran wajar: menara bertingkat campuran di titik terbaik, gelombang campuran berjalan di jalur.</summary>
        static void Stage(Game g, int stage, float hp, int count, float from, float step)
        {
            g.selStage = stage; g.selMode = PlayMode.UjiPerforma; g.StartBattle();
            var b = g.battle;
            var kinds = (TowerKind[])System.Enum.GetValues(typeof(TowerKind));
            int n = 0;
            foreach (var sp in b.level.spots.ToArray())
            {
                if (n >= 10) break;
                b.gold = 999999;
                var tw = b.Build(sp, kinds[n % kinds.Length]) ?? b.Build(sp, kinds[n % 4]);
                if (tw == null) continue;
                b.Upgrade(tw); b.Upgrade(tw);
                if (n % 2 == 0) { b.Branch(tw, 1 + n / 2 % 2); b.Upgrade(tw); }
                n++;
            }
            b.gold = 340 + stage; b.maxLives = 24; b.lives = 21; b.waves.current = Mathf.Min(7, b.stage.waveCount - 2);
            var pool = b.stage.pool;
            for (int i = 0; i < count; i++)
            {
                int path = i % b.level.paths.Count;
                var e = b.SpawnEnemy(pool[i % pool.Length], path, b.level.PathLength(path) * (from + step * i), true);
                if (e != null) e.hp = e.maxHp = e.maxHp * hp;
            }
            b.newEnemyPopup = null;
        }

        IEnumerator StoreShots(Game g)
        {
            SampleProgress();
            foreach (bool en in new[] { false, true })
            {
                Loc.Set(en); g.ui.InvalidateStyles();
                string p = en ? "toko_en_" : "toko_id_";
                int n = 1;
                foreach (int st in new[] { 0, 34, 64 })
                {
                    Stage(g, st, 6f, 14, 0.12f, 0.045f);
                    yield return Frames(34); g.battle.newEnemyPopup = null; yield return Frames(3);
                    yield return Shot(p + n++ + "_battle" + st);
                }
                Stage(g, 49, 6f, 8, 0.1f, 0.04f);
                var boss = g.battle.SpawnEnemy("buto_ijo", 0, g.battle.level.PathLength(0) * 0.3f, true);
                Cinema.Reset();
                yield return Frames(30); g.battle.newEnemyPopup = null;
                g.rig.dist = Mathf.Lerp(g.rig.minDist, g.rig.maxDist, 0.45f); if (boss != null) g.rig.focus = boss.pos;
                yield return Frames(4); yield return Shot(p + n++ + "_boss");
                g.ui.ShotState("menara"); yield return Frames(4); yield return Shot(p + n++ + "_menara"); g.ui.ShotState("");
                g.QuitBattleToMap();
                foreach (var s in new[] { GameScreen.Hero, GameScreen.Bestiari, GameScreen.Pusaka, GameScreen.Peta })
                { g.Go(s); yield return Frames(14); yield return Shot(p + n++ + "_" + s); }
            }
        }

        /// <summary>Klip promosi tanpa UI: 4 detik, 24 fps, satu JPG per frame (dirangkai Tools/store/make_store.py).</summary>
        IEnumerator Clip(Game g, int k)
        {
            SampleProgress();
            int[] stages = { 0, 34, 49, 64, 74, 98 };
            Stage(g, stages[k - 1], k == 3 ? 5f : 2.2f, k == 3 ? 7 : 18, 0.08f, 0.032f);
            Enemy boss = null;
            if (k == 3) { boss = g.battle.SpawnEnemy("buto_ijo", 0, g.battle.level.PathLength(0) * 0.32f, true); Cinema.Reset(); }
            yield return Frames(10);
            Game.HideUI = true;
            Time.captureDeltaTime = 1f / 24f;
            float d0 = Mathf.Lerp(g.rig.minDist, g.rig.maxDist, k % 2 == 1 ? 0.75f : 0.35f), d1 = Mathf.Lerp(g.rig.minDist, g.rig.maxDist, k % 2 == 1 ? 0.35f : 0.7f);
            Vector3 f0 = CloseUp(g.battle);
            const int total = 96;
            for (int i = 0; i < total; i++)
            {
                float t = Mathf.SmoothStep(0f, 1f, i / (total - 1f));
                g.rig.dist = Mathf.Lerp(d0, d1, t);
                g.rig.focus = boss != null ? Vector3.Lerp(g.rig.focus, boss.pos, 0.2f) : Vector3.Lerp(f0, f0 * 0.4f, t);
                if (i == 20 && g.battle.hero != null) { g.battle.hero.skillT = 0f; g.battle.hero.UseSkill(); }
                if (i == 48 && g.battle.enemies.Count > 0) { g.battle.spells.petirT = 0f; g.battle.spells.CastPetir(g.battle.enemies[g.battle.enemies.Count / 2].pos); }
                if (i == 60 && boss != null) HdAssets.Roar(boss.hd, 1f);
                g.battle.newEnemyPopup = null;
                yield return Shot("klip" + k + "_" + i.ToString("000"));
                yield return null;
            }
            Game.HideUI = false;
            Time.captureDeltaTime = 1f / 20f;
        }

        /// <summary>
        /// Uji simpan-lanjut: bertempur sampai gelombang 3, "tutup paksa" di tengah gelombang, baca berkas, lalu bandingkan.
        /// Hasil di lanjut.txt; galat ditulis sebagai GAGAL.
        /// </summary>
        IEnumerator ResumeCheck(Game g)
        {
            var log = new System.Text.StringBuilder();
            bool ok = true;
            void Check(string what, object a, object b) { bool s = Equals(a, b); ok &= s; log.AppendLine((s ? "ok    " : "GAGAL ") + what + ": " + a + " / " + b); }
            foreach (var e in DB.EnemyList) Meta.MarkSeen(e.id);   // popup musuh baru menghentikan waktu
            BattleSave.Clear();
            g.selStage = 65; g.selMode = PlayMode.Normal; g.selDiff = Difficulty.Normal; g.StartBattle();
            var b0 = g.battle;
            b0.gold = 100000;
            var spots = b0.level.spots.ToArray();
            var kinds = new[] { TowerKind.Panah, TowerKind.Pendekar, TowerKind.Dukun, TowerKind.Bambu, TowerKind.Gamelan };
            for (int i = 0; i < kinds.Length; i++)
            {
                var t = b0.Build(spots[i], kinds[i]);
                for (int k = 0; k < Mathf.Min(i, 2); k++) b0.Upgrade(t);
                if (i == 2) { b0.Infuse(t, TowerElement.Fire); b0.Branch(t, 2); b0.Upgrade(t); b0.Infuse(t, TowerElement.Water); t.mode = TargetMode.Terkuat; }
            }
            Vector2Int free = default;   // satu menara di petak bebas, bukan titik saran
            for (int x = 0; x < b0.stage.w && free == default; x++) for (int z = 1; z < b0.stage.h; z++)
            { var q = new Vector2Int(x, z); if (b0.level.CanBuild(q) && !System.Array.Exists(spots, s => s.tile == q)) { free = q; break; } }
            b0.Build(b0.level.SpotFor(free), TowerKind.Meriam);
            b0.gold = 777; b0.lives -= 4;
            string State(Battle b)
            {
                var sb = new System.Text.StringBuilder("emas " + b.gold + " nyawa " + b.lives + "/" + b.maxLives + " gel " + b.waves.current + " |");
                foreach (var t in b.towers) sb.Append(' ').Append(t.def.id).Append(t.spot.tile).Append('L').Append(t.level).Append('c').Append(t.branch).Append(t.firstElement).Append(t.secondElement).Append(t.mode).Append(t.spent);
                return sb.ToString();
            }
            b0.waves.Call();
            yield return Frames(40);
            for (int guard = 0; b0.waves.spawning && guard < 2000; guard++) { skip = true; yield return null; }   // tanpa kamera: jauh lebih cepat di CI
            skip = false;
            string before = State(b0); int alive = 0; foreach (var e in b0.enemies) if (e.Active) alive++;
            // panggil gelombang 2: simpanan ditulis tepat sebelum dimulai, ketika musuh gelombang 1 masih hidup
            int gold0 = b0.gold; b0.waves.Call();
            before = before.Replace("emas " + gold0 + " ", "emas " + b0.gold + " ");
            yield return Frames(30);
            BattleSave.ForgetCache();     // tutup paksa: tidak ada penyimpanan lain setelah ini
            g.battle.Cleanup(); g.battle = null;
            g.Go(GameScreen.Menu);
            yield return Frames(8); yield return Shot("lanjut_tawaran");
            Check("simpanan ditemukan", true, BattleSave.Pending != null);
            Check("berhasil dilanjutkan", true, g.ResumeBattle());
            Check("keadaan", before, State(g.battle));
            yield return Frames(6);
            int now = 0; foreach (var e in g.battle.enemies) if (e.Active) now++;
            Check("musuh tersisa", alive, now);
            g.battle.newEnemyPopup = null;
            yield return Frames(4); yield return Shot("lanjut_battle");
            int bonus = g.battle.gold; g.battle.waves.Call();
            Check("tanpa bonus berulang", bonus, g.battle.gold);
            Check("gelombang berikutnya", 1, g.battle.waves.current);

            // perilaku musuh daerah di mesin game (bukan simulator)
            var bt = g.battle;
            float Far() => bt.level.PathLength(0) * 0.5f;
            foreach (var t in bt.towers.ToArray()) bt.Sell(t);
            var bun = bt.SpawnEnemy("bunian", 0, Far(), true); var antu = bt.SpawnEnemy("antu_banyu", 0, Far(), true);
            var kuy = bt.SpawnEnemy("kuyang", 0, Far(), true); var cel = bt.SpawnEnemy("celuluk", 0, Far(), true); var kem = bt.SpawnEnemy("kemamang", 0, Far(), true);
            bool hid = false; float dmgHidden = -1f, haste = 0f;   // haste dicatat terus: Antu Banyu yang dipercepat lama-lama meninggalkan Celuluk
            for (int i = 0; i < 2000 && !hid; i++) { skip = true; yield return null; haste = Mathf.Max(haste, antu.HasteNow); if (bun.Hidden) { hid = true; dmgHidden = bun.Damage(50f, DamageType.Magis); } }
            skip = false; Check("Bunian menghilang", true, hid); Check("Bunian kebal saat hilang", 0f, dmgHidden);
            antu.Slow(0.5f, 3f); Check("Antu Banyu kebal lambat", 0f, antu.slow);
            bool flew = kuy.Flying; kuy.Damage(kuy.hp * 0.7f, DamageType.Murni); Check("Kuyang jatuh saat terluka", true, flew && kuy.Active && !kuy.Flying);
            Check("Celuluk mempercepat kawan", true, haste > 1.2f);
            var hr = bt.hero; hr.pos = hr.home = kem.pos; float hp0 = hr.hp; kem.Damage(99999f, DamageType.Murni);
            Check("Kemamang meledak saat mati", true, kem.dead && hr.hp < hp0);
            g.QuitBattleToMap();
            BattleSave.ForgetCache();
            Check("keluar sengaja menghapus simpanan", true, BattleSave.Pending == null);

            // Endless Nusantara: gerbang berkah, efeknya, simpan-lanjut, rekor, dan hadiah target sekali saja
            PaidStore.ShotSetup();
            Check("wilayah berbayar terkunci", false, Live.EndlessOpen(3)); Check("Bab 1 gratis", true, Live.EndlessOpen(0));
            PaidStore.ShotSetup("nusantara_endless", "nusantara_hero_hanoman");
            Check("wilayah terbuka setelah dibeli", true, Live.EndlessOpen(3));
            Check("hanya hero yang dibeli dimiliki", true, Meta.OwnsHero("hanoman") && !Meta.OwnsHero("lembuswana"));
            Meta.Data.selectedHero = "hanoman";
            g.selStage = 39; g.selMode = PlayMode.TanpaAkhir; g.StartBattle();
            var en = g.battle; en.gold = 5000;
            var tw = en.Build(en.level.spots[0], TowerKind.Panah);
            en.waves.current = 4; en.waves.countdown = 5f;
            for (int i = 0; i < 400 && en.BlessingOffer == null; i++) { skip = true; yield return null; }
            skip = false;
            Check("berkah ditawarkan setelah 5 gelombang", true, en.BlessingOffer != null);
            Check("gelombang menunggu pilihan", false, en.waves.CanCall);
            float dmg0 = tw.gBuff, hero0 = en.hero.maxHp;
            en.BlessingOffer[0] = Battle.Blessing.Damage; en.ChooseBlessing(0);
            Check("berkah damage bekerja", true, tw.gBuff > dmg0 * 1.1f);
            Check("gelombang bisa dipanggil lagi", true, en.waves.CanCall);
            en.BlessingOffer = new[] { Battle.Blessing.Hero, Battle.Blessing.Hero, Battle.Blessing.Hero }; en.ChooseBlessing(1);
            Check("berkah hero bekerja", true, en.hero.maxHp > hero0 * 1.19f);
            float heroMax = en.hero.maxHp;
            en.waves.current = 6; en.waves.Call(); yield return null;
            BattleSave.ForgetCache(); g.battle.Cleanup(); g.battle = null; g.Go(GameScreen.Menu); yield return null;
            Check("endless dilanjutkan", true, g.ResumeBattle());
            en = g.battle;
            Check("berkah ikut tersimpan", "1 1", en.blessings[0] + " " + en.blessings[2]);
            Check("HP hero setelah lanjut", Mathf.RoundToInt(heroMax), Mathf.RoundToInt(en.hero.maxHp));
            Check("hero khusus ikut lanjut", "hanoman", en.hero.def.id);
            Live.SetStat("endless:3", 0); Live.SetStat("endless-goal:3", 0);
            int k1 = Live.RecordEndless(3, 21, out bool rec1), k2 = Live.RecordEndless(3, 21, out bool rec2);
            Check("hadiah target sekali saja", "394 94", k1 + " " + k2); Check("rekor baru", "True False", rec1 + " " + rec2);
            g.QuitBattleToMap();
            Check("kembali ke layar Endless", GameScreen.Endless, g.screen);
            g.TryHero("lembuswana");
            Check("coba hero tanpa memiliki", "lembuswana hanoman", g.battle.hero.def.id + " " + Meta.Data.selectedHero);
            int kp = Meta.Data.kepeng, xp0 = Meta.HeroXp("lembuswana"); g.battle.ShotWin();
            Check("percobaan tanpa hadiah", "0 0", (Meta.Data.kepeng - kp) + " " + (Meta.HeroXp("lembuswana") - xp0));
            g.QuitBattleToMap(); Check("kembali ke layar Hero", GameScreen.Hero, g.screen);
            // iklan berhadiah: kepeng berlipat sekali per pertempuran, ada batas harian, dan tidak ditawarkan tanpa hadiah
            PlayerPrefs.DeleteKey("NTD_AdDay");
            g.selStage = 0; g.selMode = PlayMode.Normal; g.StartBattle(); g.battle.ShotWin(); yield return null;
            Check("tanpa iklan siap: tidak ditawarkan", false, Ads.CanDouble(g.battle));
            Ads.ShotReady = true;
            int ke = g.battle.kepengEarned, kb = Meta.Data.kepeng;
            Check("iklan ditawarkan", true, ke > 0 && Ads.CanDouble(g.battle));
            Ads.ShowDouble(g.battle); Ads.ShowDouble(g.battle);
            Check("kepeng berlipat sekali saja", ke + " " + ke * 2, (Meta.Data.kepeng - kb) + " " + g.battle.kepengEarned);
            Check("jatah harian berkurang", Ads.DailyMax - 1, Ads.LeftToday);
            g.QuitBattleToMap();
            g.TryHero("hanoman"); g.battle.ShotWin();
            Check("percobaan hero tanpa iklan", false, Ads.CanDouble(g.battle));
            g.QuitBattleToMap(); Ads.ShotReady = false;
            Check("kode peninjau salah ditolak", false, PaidStore.RedeemReview("AAAA-BBBB-CCCC-DDDD"));
            PaidStore.ShotSetup(); Meta.EnsureHero();
            Check("hero dicabut bila pembelian dibatalkan", "gatotkaca", Meta.Data.selectedHero);
            log.Insert(0, ok ? "SEMUA LULUS\n" : "ADA YANG GAGAL\n");
            File.WriteAllText(Path.Combine(dir, "lanjut.txt"), log.ToString());
        }

        /// <summary>Layar baru: cerita, aksesibilitas (teks besar), pose kemenangan, layar hasil, kartu berbagi.</summary>
        IEnumerator Features(Game g)
        {
            foreach (int c in new[] { 0, 6 })
                foreach (bool outro in new[] { false, true })
                {
                    g.Go(GameScreen.Peta);
                    g.ui.ShotStory(c, outro);
                    yield return Frames(30);
                    yield return Shot("cerita_bab" + (c + 1) + (outro ? "_out" : "_in"));
                    g.ui.ShotStory(-1, false);
                }
            Access.TextSize = 2; Access.ColorSafe = true; g.ui.InvalidateStyles();
            g.ui.ShotAccess(true); g.Go(GameScreen.Setelan);
            yield return Frames(8); yield return Shot("akses_teks_besar");
            g.ui.ShotAccess(false);
            yield return Frames(8); yield return Shot("setelan_teks_besar");
            g.Go(GameScreen.Hero);
            yield return Frames(8); yield return Shot("hero_teks_besar");
            Access.TextSize = 0; Access.ColorSafe = false; g.ui.InvalidateStyles();
            g.Go(GameScreen.Setelan);
            Ads.ShotReady = true;
            yield return Frames(8); yield return Shot("setelan");
            Cinema.Motion = true;
            g.selStage = 9;
            g.selMode = PlayMode.Normal; g.StartBattle();
            yield return Frames(20);
            var boss = g.battle.SpawnEnemy(g.battle.stage.bossId, 0, 4f, false);
            g.battle.newEnemyPopup = null;
            yield return Frames(24); g.battle.newEnemyPopup = null; yield return Frames(4); yield return Shot("boss_raung");
            Cinema.Reset();
            boss.hp = 1f;
            g.battle.ShotWin();
            for (int i = 0; i < 24; i++) { g.battle.endedFor = 0.5f; g.ui.ShotHoldEnd(); skip = i < 22; yield return null; }
            g.battle.endedFor = 0.5f; g.ui.ShotHoldEnd();
            yield return Shot("pose_menang");
            float guard = 0f;
            skip = true;   // tanpa kamera: frame cepat, layar hasil pasti sempat muncul
            while (g.battle.endedFor < 4.5f && guard < 2000f) { guard++; yield return null; }
            yield return Frames(4); yield return Shot("hasil_menang");
            g.ui.ShotCard(); Ads.ShotReady = false;
            yield return Frames(2); yield return Shot("kartu_berbagi");
        }

        /// <summary>Barisan semua musuh lalu semua hero dari dekat, memakai cahaya bab 1. pose = "pose": klip raungan/menang.</summary>
        IEnumerator Portraits(Game g, string pose)
        {
            g.selStage = 0;
            g.selMode = PlayMode.UjiPerforma;
            g.StartBattle();
            var keys = new System.Collections.Generic.List<string>();
            foreach (var e in DB.EnemyList) { string k = HdAssets.Has("enemy_" + e.id) ? "enemy_" + e.id : "enemy_" + e.model; if (!keys.Contains(k) && HdAssets.Has(k)) keys.Add(k); }
            int enemies = keys.Count;
            foreach (var h in DB.Heroes) { string k = "hero_" + h.id; if (HdAssets.Has(k)) keys.Add(k); }
            for (int from = 0; from < keys.Count; from += 6)
            {
                var root = new GameObject("Barisan").transform;
                for (int i = 0; i < 6 && from + i < keys.Count; i++)
                {
                    var t = HdAssets.Spawn(keys[from + i], root, 1.5f);
                    if (t == null) continue;
                    t.position = new Vector3((i - 2.5f) * 1.45f, 3f, -2f);
                    t.rotation = Quaternion.Euler(0f, 18f, 0f);   // muka model = -Z = ke kamera
                    var an = pose != null ? HdAssets.Anim(t) : null;
                    if (an != null)
                    {
                        string clip = an["win"] != null ? "win" : an["roar"] != null ? "roar" : "attack";
                        an.Stop();
                        var st = an[clip];
                        st.enabled = true; st.weight = 1f; st.speed = 0f;
                        st.time = clip == "win" ? 1.1f : clip == "roar" ? 0.85f : 0.32f;
                    }
                }
                g.rig.pitch = 18f; g.rig.dist = 9f; g.rig.focus = new Vector3(0f, 3.7f, -2f);
                yield return Frames(6);
                yield return Shot((pose ?? "model") + "_" + (from < enemies ? "musuh" : "hero") + "_" + (from / 6).ToString("00"));
                Destroy(root.gameObject);
            }
        }
    }
}
#endif
