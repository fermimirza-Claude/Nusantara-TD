using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Layar hasil pertempuran bergambar: latar penuh (envelope, tak gepeng) yang perlahan zoom-out,
    /// isi muncul pudar 0,3 dtk dan ditata di ruang gelap gambar — Menang: di bawah candi bercahaya
    /// (judul, 3 bintang meletup berurutan, hadiah, LANJUT & ULANGI); Kalah: di pita kabut tengah
    /// (judul, tips strategi, COBA LAGI & KEMBALI KE PETA). Tanpa gambar: panel lama.
    /// </summary>
    public partial class UI
    {
        static Texture2D oWin, oLose;
        static bool oEndTried;

        static readonly string[] DefeatTips =
        {
            "Tingkatkan menara di tikungan jalur: musuh berjalan lebih lama di jangkauannya.",
            "Pendekar menahan musuh di jalan — pasang di depan menara Panah atau Meriam.",
            "Makhluk terbang kebal Meriam: siapkan Panah atau Dukun di sepanjang jalur.",
            "Musuh berzirah tebal? Damage Magis Dukun menembus zirah fisik.",
            "Pilih cabang menara (tingkat 4) yang cocok dengan musuh bab ini.",
            "Simpan mantra untuk gelombang boss, dan pakai jurus hero saat musuh berkerumun.",
            "Tingkatkan Pusaka dengan bintang untuk bonus menara permanen.",
        };

        bool DrawEndArt(Battle b)
        {
            if (!oEndTried)
            {
                oEndTried = true;
                oWin = Resources.Load<Texture2D>("UI/bg_victory");
                oLose = Resources.Load<Texture2D>("UI/bg_defeat");
            }
            bool win = b.won || (b.stage.endless && b.newRecord);
            var bg = win ? oWin : oLose;
            if (bg == null || !Ornate) return false;

            Block(new Rect(0, 0, W, H));
            float t = endT - EndDelay;
            float fade = Mathf.Clamp01(t / 0.3f);
            if (Rep)
            {
                // latar: envelope + zoom-out lembut 1.12 -> 1.0 (ease-out), lalu napas sangat pelan
                float sw = Screen.width, sh = Screen.height, aspect = (float)bg.width / bg.height;
                float w = sw, h = sw / aspect;
                if (h < sh) { h = sh; w = sh * aspect; }
                float k = Mathf.Clamp01(t / 1.6f);
                float z = Mathf.Lerp(1.12f, 1.0f, 1f - Mathf.Pow(1f - k, 3f)) + 0.006f * Mathf.Sin(Time.unscaledTime * 0.4f);
                w *= z; h *= z;
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.DrawTexture(new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h), bg, ScaleMode.StretchToFill, false);
                GUI.color = old;
            }
            var oc = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            float cx = W / 2f;
            if (win) DrawVictoryArt(b, cx, fade);
            else DrawDefeatArt(b, cx);
            GUI.color = oc;
            EndFxFront(b);
            return true;
        }

        void DrawVictoryArt(Battle b, float cx, float fade)
        {
            // ruang gelap: tengah-bawah di depan candi (~y 0.58..0.95, x 0.33..0.67)
            string extra = EndExtra(b);
            float y = H * 0.565f - (extra != null ? 26f : 0f) - (b.perfect && !b.stage.endless ? 18f : 0f);   // baris tambahan tidak boleh tertutup tombol
            float rise = (1f - fade) * 20f;
            string title = b.stage.endless ? "REKOR BARU!" : "KEMENANGAN!";
            Label(new Rect(cx - 400, y - 40 + rise, 800, 76), title, 58, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(cx - 400, y + 30 + rise, 800, 30), b.stage.endless ? "Bertahan " + Mathf.Max(0, b.waves.current) + " gelombang" : "Desa selamat — " + b.stage.name, 20, Cream, TextAnchor.MiddleCenter, true, true);
            y += 70;
            if (!b.stage.endless)
            {
                float sz = 64;
                EndStars(b, new Rect(cx - 200, 0, 400, 0), y, sz);
                y += sz + 10;
                if (b.perfect) { Label(new Rect(cx - 300, y, 600, 24), "Sempurna! Tanpa kehilangan nyawa", 17, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, true, true); y += 26; }
            }
            // hadiah
            int xp = b.hero != null ? b.hero.xpEarned + (b.won ? 60 + b.stage.index * 15 : 20) : 0;
            KepengIcon(cx - 170, y + 4, 30);
            Label(new Rect(cx - 134, y, 170, 38), "+" + b.kepengEarned, 24, Gold, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(cx + 10, y, 200, 38), "XP hero +" + xp, 22, new Color(0.65f, 0.9f, 1f), TextAnchor.MiddleLeft, true, true);
            y += 36;
            Label(new Rect(cx - 300, y, 600, 22), "Musuh dikalahkan: " + b.kills, 16, Dim, TextAnchor.MiddleCenter, false, true);
            if (extra != null) { y += 24; Label(new Rect(cx - 400, y, 800, 26), extra, 18, new Color(1f, 0.82f, 0.4f), TextAnchor.MiddleCenter, true, true); }
            float by = Mathf.Max(y + 28, H * 0.84f);
            by = Mathf.Min(by, H - 80);
            if (b.stage.endless)
            {
                if (Button(new Rect(cx - 250, by, 240, 62), "Coba Lagi", BtnGreen, 22)) g.Restart();
                if (Button(new Rect(cx + 10, by, 240, 62), "Ke Peta", BtnBrown, 22)) g.QuitBattleToMap();
                return;
            }
            if (Button(new Rect(cx - 250, by, 240, 62), "ULANGI", BtnBlue, 22)) g.Restart();
            if (!b.rules.IsNormal)
            {
                if (Button(new Rect(cx + 10, by, 240, 62), "KEMBALI", BtnBrown, 22)) g.QuitBattleToMap();
                return;
            }
            if (Button(new Rect(cx + 10, by, 240, 62), "LANJUT", BtnGreen, 24))
            ContinueAfterWin(b);
        }

        /// <summary>Rekor terbaik yang relevan: mingguan (minggu ini) atau Malam Satu Suro.</summary>
        static int EndBest(Battle b) => b.rules.mode == PlayMode.Mingguan ? Live.WeeklyBest(b.rules.weekId) : b.rules.mode == PlayMode.TanpaAkhir ? Live.EndlessBest(b.stage.chapterIndex) : Meta.Data.endlessBest;

        /// <summary>Hadiah tambahan yang perlu diumumkan (pusaka pribadi / skin baru / mode tantangan).</summary>
        static string EndExtra(Battle b)
        {
            if (b.newRelic != null) return "Pusaka pribadi baru: " + b.newRelic.name + "!";
            if (!string.IsNullOrEmpty(b.newSkin)) { var sk = Live.Skin(b.newSkin); if (sk != null) return "Skin baru: " + sk.name + "!"; }
            if (b.won && b.rules.mode == PlayMode.Heroik) return "Mode Heroik ditaklukkan! +1 bintang";
            if (b.won && b.rules.mode == PlayMode.Besi) return "Mode Besi ditaklukkan! +1 bintang";
            return null;
        }

        void DrawDefeatArt(Battle b, float cx)
        {
            // pita kabut gelap di tengah (~x 0.36..0.64, sepanjang tinggi layar)
            float y = H * 0.22f;
            Label(new Rect(cx - 400, y, 800, 76), b.stage.endless ? "MALAM BERAKHIR" : "KEKALAHAN", 58, new Color(1f, 0.42f, 0.32f), TextAnchor.MiddleCenter, true, true);
            Label(new Rect(cx - 400, y + 70, 800, 30), b.stage.endless ? "Rekor terbaik: " + EndBest(b) : "Desa jatuh di gelombang " + Mathf.Max(1, b.waves.current + 1), 20, Cream, TextAnchor.MiddleCenter, true, true);
            y += 130;
            // tips strategi (berganti per stage)
            string tip = DefeatTips[Mathf.Abs(b.stage.index * 7 + b.waves.current) % DefeatTips.Length];
            Fill(new Rect(cx - 220, y, 440, 2), new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.6f));
            Label(new Rect(cx - 220, y + 10, 440, 28), "Saran Pusaka", 19, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(cx - 220, y + 40, 440, 84), tip, 18, Cream, TextAnchor.UpperCenter, false, true, true);
            Fill(new Rect(cx - 220, y + 128, 440, 2), new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.6f));
            y += 146;
            KepengIcon(cx - 90, y + 4, 28);
            Label(new Rect(cx - 56, y, 200, 36), "+" + b.kepengEarned, 22, Gold, TextAnchor.MiddleLeft, true, true);
            float by = Mathf.Min(Mathf.Max(y + 56, H * 0.78f), H - 150);
            if (Button(new Rect(cx - 160, by, 320, 62), "COBA LAGI", BtnGreen, 24)) g.Restart();
            if (Button(new Rect(cx - 160, by + 72, 320, 58), "KEMBALI KE PETA", BtnBrown, 21)) g.QuitBattleToMap();
        }
    }
}
