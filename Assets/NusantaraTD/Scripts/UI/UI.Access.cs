using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Halaman Aksesibilitas di dalam Setelan: ukuran teks, warna ramah buta warna, guncangan, dan tonton ulang cerita.</summary>
    public partial class UI
    {
        bool accessPage;
        static readonly string[] TextSizeNames = { "Normal", "Besar", "Sangat besar" };

        void DrawAksesibilitas()
        {
            Shade(0.5f);
            Title("Aksesibilitas");
            if (BackButton()) { accessPage = false; return; }
            float bw = 460, bh = 62, gap = 14, x = W / 2 - 480, y = 120;
            if (Button(new Rect(x, y, bw, bh), "Ukuran Teks: " + TextSizeNames[Access.TextSize], BtnBrown, 20))
            { Access.TextSize = (Access.TextSize + 1) % 3; InvalidateStyles(); }
            y += bh + gap;
            if (Button(new Rect(x, y, bw, bh), "Warna Aman (buta warna): " + (Access.ColorSafe ? "Nyala" : "Mati"), BtnBrown, 20)) Access.ColorSafe = !Access.ColorSafe;
            y += bh + gap;
            if (Button(new Rect(x, y, bw, bh), "Guncangan: " + (Cinema.Motion ? "Nyala" : "Mati"), BtnBrown, 20)) Cinema.Motion = !Cinema.Motion;

            // contoh langsung supaya pilihan bisa dinilai tanpa masuk pertempuran
            var r = new Rect(W / 2 + 20, 120, bw, bh * 3 + gap * 2);
            Panel(r, PanelBg);
            Label(new Rect(r.x + 28, r.y + 22, r.width - 56, 30), "Contoh", 20, Gold, TextAnchor.MiddleLeft, true, true);
            string[] names = { "Hero & prajurit", "Musuh", "Musuh keracunan" };
            Color[] cols = { Access.Ally, Access.Foe, Access.Poison };
            for (int i = 0; i < 3; i++)
            {
                float yy = r.y + 64 + i * 46;
                Fill(new Rect(r.x + 28, yy + 10, 130, 14), new Color(0, 0, 0, 0.7f));
                Fill(new Rect(r.x + 28, yy + 10, 130 * (0.85f - 0.2f * i), 14), cols[i]);
                Label(new Rect(r.x + 176, yy, r.width - 200, 34), names[i], 18, Cream, TextAnchor.MiddleLeft, false, true);
            }

            // cerita bab yang sudah terbuka bisa ditonton lagi
            y = 120 + 3 * (bh + gap) + 14;
            Label(new Rect(x, y, 940, 30), "Tonton ulang cerita", 20, Gold, TextAnchor.MiddleLeft, true, true);
            y += 38;
            float cw = (940 - 4 * 10) / 5f;
            for (int c = 0; c < DB.Chapters.Count; c++)
            {
                bool open = Meta.Data.unlockedStage >= DB.Chapters[c].firstStage;
                var br = new Rect(x + c % 5 * (cw + 10), y + c / 5 * 72, cw, 62);
                if (Button(br, "Bab " + (c + 1), open ? BtnPurple : BtnGrey, 20, open)) { ReplayStory(c); return; }
            }
        }
    }
}
