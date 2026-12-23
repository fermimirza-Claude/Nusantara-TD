using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Tutorial sambil main: tiap langkah maju karena pemain MELAKUKAN aksinya, bukan menekan "Oke".
    /// Langkah lanjutan (hero, upgrade, mantra) baru muncul saat memang berguna, dan sasarannya ditunjuk panah.
    /// </summary>
    public partial class UI
    {
        const int TutTap = 0, TutBuild = 1, TutWave = 2, TutHero = 3, TutUpgrade = 4, TutSpell = 5, TutEnd = 6;
        bool tutHeroMoved;
        float tutShownT;

        static readonly string[] TutGoals =
        {
            "Ketuk salah satu titik bercahaya di samping jalan.",
            "Pilih <b>Menara Panah</b>, lalu tekan <b>BANGUN</b>.",
            "Desa siap! Tekan <b>MULAI</b> untuk memanggil musuh.",
            "Ketuk potret <b>hero</b>, lalu ketuk jalan untuk menghadang musuh.",
            "Emasmu cukup! Ketuk menara, lalu tekan <b>upgrade</b>.",
            "Musuh berkerumun! Tekan <b>Petir</b>, lalu ketuk kerumunan itu.",
        };

        void ResetTutorial()
        {
            tutHeroMoved = false; tutShownT = 0f;
            tutStep = !Meta.Data.tutorialDone && g.selStage == 0 && g.selMode == PlayMode.Normal ? TutTap : -1;
        }

        void AdvanceTut(int step)
        {
            tutStep = step; tutShownT = 0f;
            Sfx.Play("bonang", 0.6f, 1f + step * 0.06f);
            if (step >= TutEnd) FinishTutorial();
        }

        void FinishTutorial()
        {
            tutStep = -1;
            Meta.Data.tutorialDone = true;
            Meta.Save();
        }

        bool TutUpgradeReady(Battle b) => b.towers.Exists(t => t.level < 3 && t.NextCost > 0 && b.gold >= t.NextCost);

        bool TutCrowd(Battle b)
        {
            int n = 0;
            foreach (var e in b.enemies) if (e.Active) n++;
            return n >= 4 && b.spells.PetirReady;
        }

        void DrawTutorial()
        {
            var b = g.battle;
            if (BlocksTime || Cinema.IntroActive) return;
            // --- maju sesuai aksi pemain (hanya sekali per frame, saat Layout, agar gambar tidak berubah di tengah frame)
            if (Event.current.type == EventType.Layout)
            {
                tutShownT += Time.unscaledDeltaTime;
                if (tutStep == TutTap && selSpot != null) AdvanceTut(TutBuild);
                else if (tutStep == TutBuild && b.towers.Count == 0 && selSpot == null) tutStep = TutTap;   // menu ditutup tanpa membangun
                if (tutStep <= TutBuild && b.towers.Count > 0) AdvanceTut(TutWave);
                else if (tutStep == TutWave && b.waves.Started) AdvanceTut(TutHero);
                else if (tutStep == TutHero && (tutHeroMoved || tutShownT > 25f)) AdvanceTut(TutUpgrade);
                else if (tutStep == TutUpgrade && b.towers.Exists(t => t.level > 1)) AdvanceTut(TutSpell);
                else if (tutStep == TutSpell && b.spells.petirT > b.spells.PetirCd - 3f) AdvanceTut(TutEnd);
                if (tutStep < 0) return;
            }
            // langkah lanjutan menunggu saat yang tepat; sampai itu layar dibiarkan bersih
            if (tutStep == TutUpgrade && !TutUpgradeReady(b)) return;
            if (tutStep == TutSpell && cast != 1 && !TutCrowd(b)) return;

            float px = W / 2 - 300;
            if (selSpot != null)   // menu bangun terbuka (lebar 490) di satu sisi: panel tutorial pindah ke sisi lain
            {
                var sv = WorldToVirt(selSpot.pos, out bool sVis);
                px = !sVis || sv.x < W / 2 ? 24 : 520;
            }
            var r = new Rect(px, 140, 600, 64);
            Panel(r, new Color(0.18f, 0.12f, 0.06f, 0.94f));
            for (int i = 0; i < TutEnd; i++)   // titik kemajuan
                Tex(new Rect(r.center.x - TutEnd * 9 + i * 18 + 4, r.yMax - 14, 9, 9), Icons.Circle, i < tutStep ? Gold : i == tutStep ? Cream : new Color(0.4f, 0.33f, 0.25f));
            Label(new Rect(r.x + 16, r.y + 4, r.width - 32, 44), TutGoals[Mathf.Clamp(tutStep, 0, TutEnd - 1)], 19, Cream, TextAnchor.MiddleCenter, false, true, true);
            if (Button(new Rect(r.xMax + 8, r.y + 6, 104, 52), "Lewati", BtnGrey, 18)) { FinishTutorial(); return; }

            switch (tutStep)
            {
                case TutWave: PointAt(new Rect(W - 236, H - 104, 220, 88)); break;
                case TutHero: if (!heroSel) PointAt(new Rect(16, H - 112, 96, 96)); break;
                case TutSpell: if (cast != 1) PointAt(new Rect(222, H - 108, 92, 92)); break;
                case TutUpgrade:
                    if (selTower != null) break;
                    var t = b.towers.Find(x => x.level < 3 && x.NextCost > 0 && b.gold >= x.NextCost);
                    if (t == null) break;
                    var v = WorldToVirt(t.Pos + Vector3.up * 1.6f, out bool vis);
                    if (vis) PointAt(new Rect(v.x - 20, v.y, 40, 10));
                    break;
            }
        }

        /// <summary>Panah memantul di atas sasaran.</summary>
        void PointAt(Rect target)
        {
            if (!Rep) return;
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 14f;
            float cx = target.center.x, tip = target.y - 8f - bob;
            // panah dari bilah menyempit (tanpa tekstur tambahan)
            for (int i = 0; i < 9; i++)
            {
                float w = 4f + i * 4f;
                Fill(new Rect(cx - w / 2 - 2, tip - 3f * i - 4, w + 4, 4), new Color(0.15f, 0.08f, 0.02f, 0.8f));
                Fill(new Rect(cx - w / 2, tip - 3f * i - 3, w, 3), Gold);
            }
            Fill(new Rect(cx - 7, tip - 48, 14, 20), Gold);
        }
    }
}
