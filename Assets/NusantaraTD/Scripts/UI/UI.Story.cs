using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Adegan cerita bab: gambar penuh dengan gerak kamera pelan, nama tokoh, dan teks yang mengetik.
    /// Ketuk = selesaikan teks / lanjut; tombol Lewati menutup semuanya.
    /// </summary>
    public partial class UI
    {
        struct Scene { public int chapter; public bool outro; }

        readonly Queue<Scene> storyQueue = new Queue<Scene>();
        Scene story;
        Story.Line[] storyLines;
        Texture2D storyTex;
        Action storyDone;
        int storyLine;
        float storyT, storySceneT;
        string storyShown = "";
        const float TypeSpeed = 42f;   // huruf per detik

        public bool StoryOpen => storyLines != null;

        /// <summary>Putar adegan yang belum pernah ditonton; <paramref name="then"/> langsung dijalankan bila sudah.</summary>
        void PlayStory(int chapter, bool outro, Action then)
        {
            string key = Story.SeenKey(chapter, outro);
            if (Story.Get(chapter, outro) == null || Live.Stat(key) > 0) { then?.Invoke(); return; }
            Live.SetStat(key, 1);
            Meta.Save();
            storyQueue.Enqueue(new Scene { chapter = chapter, outro = outro });
            storyDone = then;
            StoryNextScene();
        }

        void ReplayStory(int chapter)
        {
            storyQueue.Clear();
            storyQueue.Enqueue(new Scene { chapter = chapter, outro = false });
            var last = DB.Chapters[chapter].firstStage + 9;
            if (last < Meta.Data.stars.Length && Meta.Data.stars[last] > 0) storyQueue.Enqueue(new Scene { chapter = chapter, outro = true });
            storyDone = null;
            StoryNextScene();
        }

        void StoryNextScene()
        {
            if (storyTex != null) { Resources.UnloadAsset(storyTex); storyTex = null; }
            if (storyQueue.Count == 0)
            {
                storyLines = null;
                var done = storyDone; storyDone = null;
                done?.Invoke();
                return;
            }
            story = storyQueue.Dequeue();
            storyLines = Story.Get(story.chapter, story.outro);
            storyTex = Resources.Load<Texture2D>(Story.ImageKey(story.chapter, story.outro));
            storyLine = 0; storyT = 0f; storySceneT = 0f;
            Sfx.Play("gong", 0.5f);
        }

        /// <summary>Maju satu langkah: tampilkan seluruh teks dulu, lalu baris berikutnya.</summary>
        void StoryNext()
        {
            if (storyLines == null) return;
            if (storyT * TypeSpeed < storyLines[storyLine].Text.Length) { storyT = 999f; return; }
            storyT = 0f;
            Sfx.Play("klik", 0.4f);
            if (++storyLine >= storyLines.Length) StoryNextScene();
        }

#if UNITY_STANDALONE || UNITY_EDITOR
        // pintu masuk ShotRunner (foto QA)
        public void ShotStory(int chapter, bool outro)
        {
            storyQueue.Clear(); storyDone = null;
            if (chapter >= 0) storyQueue.Enqueue(new Scene { chapter = chapter, outro = outro });
            StoryNextScene();
        }
        public void ShotAccess(bool on) { accessPage = on; }
        public void ShotHoldEnd() { endT = 0f; }
        public void ShotCard() { shareCard = g.battle; shareQueued = true; }
#endif

        void StorySkip() { storyQueue.Clear(); StoryNextScene(); }

        static Texture2D storyFade;

        static Texture2D StoryFade()
        {
            if (storyFade != null) return storyFade;
            const int n = 64;
            storyFade = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "NTD_StoryFade" };
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01((1f - i / (n - 1f)) / 0.38f);   // baris 0 = bawah
                storyFade.SetPixel(0, i, new Color(0.03f, 0.02f, 0.04f, 0.86f * k * k * (3f - 2f * k)));
            }
            storyFade.Apply(false, true);
            return storyFade;
        }

        void DrawStory()
        {
            if (Rep) { storyT += Time.unscaledDeltaTime; storySceneT += Time.unscaledDeltaTime; }
            Block(new Rect(0, 0, W, H));
            var line = storyLines[Mathf.Min(storyLine, storyLines.Length - 1)];
            if (Rep)
            {
                float sw = Screen.width, sh = Screen.height;
                var full = new Rect(0, 0, sw, sh);
                var old = GUI.color;
                GUI.color = Color.black; GUI.DrawTexture(full, Icons.White);
                if (storyTex != null)
                {
                    float aspect = (float)storyTex.width / storyTex.height, w = Mathf.Max(sw, sh * aspect), h = w / aspect;
                    float k = 1f - Mathf.Exp(-storySceneT * 0.12f);
                    float z = 1.04f + 0.09f * k;
                    float dx = (story.outro ? -1f : 1f) * (k - 0.5f) * 0.05f * sw;
                    float a = Mathf.Clamp01(storySceneT / 0.6f);
                    GUI.color = new Color(a, a, a, 1f);
                    GUI.DrawTexture(new Rect((sw - w * z) / 2f + dx, (sh - h * z) * 0.18f, w * z, h * z), storyTex, ScaleMode.StretchToFill, false);
                }
                GUI.color = old;
            }
            // pita teks di bawah, memudar ke atas
            const float bh = 210f;
            if (Rep)
            {
                float top = uiOrigin.y + (H - bh - 110f) * s;   // satu gambar gradasi sampai tepi bawah layar: tanpa garis sambungan
                GUI.DrawTexture(new Rect(0, top, Screen.width, Screen.height - top), StoryFade(), ScaleMode.StretchToFill, true);
            }
            float x = Mathf.Max(60f, W / 2 - 520f), tw = W - 2 * x;
            Fill(new Rect(x, H - bh + 22, 5, 34), Gold);
            StoryText(new Rect(x + 18, H - bh + 18, tw, 42), line.Who, 26, Gold, true);
            int n = Mathf.Clamp((int)(storyT * TypeSpeed), 0, line.Text.Length);
            if (n != storyShown.Length || !line.Text.StartsWith(storyShown, StringComparison.Ordinal)) storyShown = line.Text.Substring(0, n);
            StoryText(new Rect(x + 18, H - bh + 66, tw - 18, 112), storyShown, 25, Cream, false);
            if (n >= line.Text.Length && Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.8f)
                StoryText(new Rect(W - x - 260, H - 44, 260, 30), Loc.En ? "Tap to continue" : "Ketuk untuk lanjut", 17, Dim, false, TextAnchor.MiddleRight);

            if (Button(new Rect(W - 184, 22, 160, 58), "Lewati", BtnBrown, 20)) { StorySkip(); return; }
            if (Event.current.type == EventType.MouseDown) { Event.current.Use(); StoryNext(); }
        }

        /// <summary>Label tanpa Loc: teks cerita sudah dua bahasa dan berubah tiap huruf (tidak boleh memenuhi cache terjemahan).</summary>
        void StoryText(Rect r, string text, int size, Color c, bool bold, TextAnchor a = TextAnchor.UpperLeft)
        {
            if (!Rep || string.IsNullOrEmpty(text)) return;
            var st = Style(size, bold, a, true);
            var sr = S(r);
            st.normal.textColor = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(sr.x + 2 * s, sr.y + 2 * s, sr.width, sr.height), text, st);
            st.normal.textColor = c;
            GUI.Label(sr, text, st);
        }

        /// <summary>Mulai stage terpilih, didahului cerita pembuka bila ini stage pertama sebuah bab dalam mode biasa.</summary>
        void StartWithStory()
        {
            var st = DB.Stages[g.selStage];
            if (g.selMode == PlayMode.Normal && !st.endless && st.chapterIndex >= 0 && st.stageInChapter == 0) PlayStory(st.chapterIndex, false, g.StartBattle);
            else g.StartBattle();
        }

        /// <summary>Tombol LANJUT setelah menang: cerita penutup bab diputar dulu bila boss bab baru saja dikalahkan.</summary>
        void ContinueAfterWin(Battle b)
        {
            var st = b.stage;
            void Next()
            {
                g.selStage = Mathf.Min(st.index + 1, DB.Stages.Count - 1);
                g.selMode = PlayMode.Normal; petaChapter = -1;
                g.QuitBattleToMap();
            }
            if (st.bossStage && !st.endless && st.chapterIndex >= 0) PlayStory(st.chapterIndex, true, Next);
            else Next();
        }
    }
}
