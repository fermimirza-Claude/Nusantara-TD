using System.Collections;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Kartu hasil kemenangan: digambar satu frame di atas layar hasil, dipotret, lalu dibagikan.</summary>
    public partial class UI
    {
        Battle shareCard;
        bool shareQueued;

        void DrawShareButton(Battle b)
        {
            if (b.rules.mode == PlayMode.Ekspedisi || !(b.won || (b.stage.endless && b.newRecord))) return;
            if (Rep) HeroPortrait.Get(b.hero != null ? b.hero.def.id : Meta.Data.selectedHero);   // siapkan potret 3D tajam untuk kartu
            if (Button(new Rect(W - 236, 20, 212, 64), "Bagikan", BtnPurple, 22)) shareCard = b;
        }

        void DrawShareCard()
        {
            if (shareCard == null || !Rep) return;
            var b = shareCard;
            const float cw = 1080f, ch = 608f;
            var r = new Rect((W - cw) / 2f, (H - ch) / 2f, cw, ch);
            Fill(r, new Color(0.05f, 0.06f, 0.10f));
            if (oWin != null)
            {
                // potong tengah gambar kemenangan ke rasio kartu
                float ta = (float)oWin.width / oWin.height, ra = cw / ch;
                var uv = ta > ra ? new Rect((1f - ra / ta) / 2f, 0f, ra / ta, 1f) : new Rect(0f, (1f - ta / ra) / 2f, 1f, ta / ra);
                GUI.DrawTextureWithTexCoords(S(r), oWin, uv);
            }
            Fill(new Rect(r.x, r.y, cw, 150), new Color(0.03f, 0.02f, 0.05f, 0.62f));
            Fill(new Rect(r.x, r.yMax - 232, cw, 232), new Color(0.03f, 0.02f, 0.05f, 0.78f));
            foreach (var e in new[] { new Rect(r.x, r.y, cw, 6), new Rect(r.x, r.yMax - 6, cw, 6), new Rect(r.x, r.y, 6, ch), new Rect(r.xMax - 6, r.y, 6, ch) }) Fill(e, Gold);
            Label(new Rect(r.x, r.y + 22, cw, 64), "NUSANTARA TD", 50, Gold, TextAnchor.MiddleCenter, true, true);
            Label(new Rect(r.x, r.y + 88, cw, 40), b.stage.endless ? b.rules.IsNormal ? b.stage.name : b.rules.title : b.stage.chapter, 24, Cream, TextAnchor.MiddleCenter, false, true);

            string hid = b.hero != null ? b.hero.def.id : Meta.Data.selectedHero;
            var hr = new Rect(r.x + 44, r.yMax - 268, 216, 216);
            Panel(hr, new Color(0.1f, 0.08f, 0.07f, 0.95f), false);
            var portrait = HeroPortrait.Get(hid);
            if (portrait != null) Tex(new Rect(hr.x + 14, hr.y - 40, hr.width - 28, (hr.width - 28) * 178f / 136f), portrait, Color.white);
            else Icon(new Rect(hr.x + 16, hr.y + 16, hr.width - 32, hr.height - 32), "h_" + hid);

            float x = hr.xMax + 34, y = r.yMax - 216, w = r.xMax - x - 40;
            Label(new Rect(x, y, w, 56), b.stage.endless ? Mathf.Max(0, b.waves.current) + " gelombang" : b.stage.name, 40, Gold, TextAnchor.MiddleLeft, true, true);
            if (!b.stage.endless) Stars(x, y + 62, 46, b.stars, 3);
            else Label(new Rect(x, y + 62, w, 46), "REKOR BARU!", 30, Cream, TextAnchor.MiddleLeft, true, true);
            Label(new Rect(x + 170, y + 62, w - 170, 46), b.perfect && !b.stage.endless ? "Sempurna! Tanpa kehilangan nyawa" : "", 20, new Color(0.7f, 1f, 0.7f), TextAnchor.MiddleLeft, true, true);
            Label(new Rect(x, y + 120, w, 32), (b.hero != null ? b.hero.def.name + "   •   " : "") + "Musuh dikalahkan: " + b.kills, 22, Cream, TextAnchor.MiddleLeft, false, true);
            Label(new Rect(x, y + 156, w, 30), "Lawan makhluk gaib, lindungi desa-desa Nusantara!", 18, Dim, TextAnchor.MiddleLeft, false, true);

            if (shareQueued) return;
            shareQueued = true;
            g.StartCoroutine(CaptureShareCard(S(r), b));
        }

        IEnumerator CaptureShareCard(Rect px, Battle b)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = null;
            try
            {
                int x = Mathf.Max(0, Mathf.CeilToInt(px.xMin)), y = Mathf.Max(0, Mathf.CeilToInt(Screen.height - px.yMax));
                int w = Mathf.Min(Screen.width - x, Mathf.FloorToInt(px.width)), h = Mathf.Min(Screen.height - y, Mathf.FloorToInt(px.height));
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(x, y, w, h), 0, 0, false);
                tex.Apply(false);
                string text = Loc.En ? "I just protected " + b.stage.name + " in Nusantara TD!" : "Aku baru saja melindungi " + b.stage.name + " di Nusantara TD!";
                bool opened = Share.Image(tex.EncodeToPNG(), "NusantaraTD-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png", text);
                if (!opened) Toast("Teks hasil disalin");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Kartu hasil: " + e.GetType().Name);
                Toast("Kartu gagal dibuat");
            }
            finally
            {
                if (tex != null) Object.Destroy(tex);
                shareCard = null;
                shareQueued = false;
            }
        }
    }
}
