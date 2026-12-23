using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Tampilan sinematik: bingkai layar lebar & nama boss, spanduk gelombang, dan kilatan saat nyawa hilang.</summary>
    public partial class UI
    {
        void DrawBossIntro()
        {
            if (!Cinema.IntroActive || BlocksTime) return;
            float w = Cinema.Weight;
            float bar = 92f * w;
            Fill(new Rect(-400, 0, W + 800, bar), Color.black);
            Fill(new Rect(-400, H - bar, W + 800, bar), Color.black);
            var d = Cinema.Boss;
            var c = new Color(1f, 0.42f, 0.28f, w);
            float slide = (1f - w) * 120f;
            Label(new Rect(70 - slide, H - bar - 128, W - 140, 30), "RAJA MAKHLUK GAIB", 20, new Color(1f, 0.85f, 0.55f, w), TextAnchor.MiddleLeft, true, true);
            Label(new Rect(70 - slide, H - bar - 100, W - 140, 72), d.name.ToUpperInvariant(), 58, c, TextAnchor.MiddleLeft, true, true);
            Fill(new Rect(70, H - bar - 24, 460f * w, 4), c);
        }

        void DrawLifeFlash(Battle b)
        {
            if (b.lifeLostT <= 0f || !Rep) return;
            EnsureFxTex();
            var old = GUI.color;
            GUI.color = new Color(0.85f, 0.06f, 0.03f, Mathf.Clamp01(b.lifeLostT / 0.6f) * 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fxVignette, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        string bannerSeen;
        float bannerAge;

        void DrawBanner(Battle b)
        {
            if (b.bannerT <= 0 || string.IsNullOrEmpty(b.banner)) { bannerSeen = null; return; }
            if (Cinema.IntroActive) return;
            if (bannerSeen != b.banner) { bannerSeen = b.banner; bannerAge = 0f; }
            if (Rep) bannerAge += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(b.bannerT * 2f);
            // masuk: membesar melewati ukuran akhir lalu mantap
            float k = Mathf.Clamp01(bannerAge / 0.28f) - 1f;
            float pop = 1f + 2.7f * k * k * k + 1.7f * k * k;
            float half = Mathf.Min(W * 0.5f, 420f) * Mathf.Clamp01(pop);
            const float h = 66f;
            float y = tutStep >= 0 ? 216f : 150f;   // di bawah panel tutorial
            for (int i = 0; i < 6; i++)   // pita gelap yang memudar ke kiri-kanan
            {
                float w = half * (1f - i * 0.13f);
                Fill(new Rect(W / 2 - w, y, w * 2, h), new Color(0.05f, 0.03f, 0.02f, 0.14f * a));
            }
            Fill(new Rect(W / 2 - half * 0.62f, y, half * 1.24f, 2), new Color(Gold.r, Gold.g, Gold.b, 0.8f * a));
            Fill(new Rect(W / 2 - half * 0.62f, y + h - 2, half * 1.24f, 2), new Color(Gold.r, Gold.g, Gold.b, 0.8f * a));
            var c = b.bannerColor; c.a = a;
            int size = Mathf.Max(16, Mathf.RoundToInt(42 * Mathf.Clamp(pop, 0.4f, 1.12f) / 2f) * 2);
            Label(new Rect(0, y, W, h), b.banner, size, c, TextAnchor.MiddleCenter, true, true);
        }

        // ------------------------------------------------------------------ uji performa
        void DrawPerfProgress()
        {
            var r = new Rect(W / 2 - 230, 84, 460, 50);
            Panel(r, new Color(0, 0, 0, 0.7f), false);
            Label(new Rect(r.x, r.y + 2, r.width, 28), "Uji performa berjalan, jangan sentuh layar...", 18, Cream, TextAnchor.MiddleCenter, true, true);
            Bar(new Rect(r.x + 16, r.y + 33, r.width - 32, 8), PerfTest.Progress, Gold, new Color(0, 0, 0, 0.7f));
        }

        void DrawPerfReport()
        {
            Shade(0.7f);
            var r = new Rect(W / 2 - 370, H / 2 - 200, 740, 400);
            Panel(r, PanelBg);
            Label(new Rect(r.x, r.y + 38, r.width, 40), "Hasil Uji Performa", 28, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x + 40, r.y + 84, r.width - 80, 150), PerfTest.Report, 20, Cream, TextAnchor.MiddleCenter, false, true, true);
            Label(new Rect(r.x + 40, r.y + 236, r.width - 80, 48), Diag.Device, 16, Dim, TextAnchor.MiddleCenter, false, false, true);
            if (Button(new Rect(r.x + 60, r.yMax - 100, 300, 62), "Salin Laporan", BtnBlue, 22)) { GUIUtility.systemCopyBuffer = PerfTest.FullReport; Toast("Laporan disalin"); }
            if (Button(new Rect(r.xMax - 360, r.yMax - 100, 300, 62), "Tutup", BtnBrown, 22)) PerfTest.Report = null;
        }
    }
}
