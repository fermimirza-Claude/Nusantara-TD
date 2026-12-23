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
            if (Want("model")) yield return Portraits(g);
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

        /// <summary>Barisan semua musuh lalu semua hero dari dekat, memakai cahaya bab 1.</summary>
        IEnumerator Portraits(Game g)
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
                }
                g.rig.pitch = 18f; g.rig.dist = 9f; g.rig.focus = new Vector3(0f, 3.7f, -2f);
                yield return Frames(6);
                yield return Shot("model_" + (from < enemies ? "musuh" : "hero") + "_" + (from / 6).ToString("00"));
                Destroy(root.gameObject);
            }
        }
    }
}
#endif
