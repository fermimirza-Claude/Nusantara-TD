using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Jejak cahaya & ledakan proyektil per jenis (panah, racun, peluru, peluru api, sihir, es).
    /// Jejak = butir cahaya partikel di sepanjang lintasan (pool partikel bersama, tanpa alokasi per tembakan).
    /// </summary>
    public static class ProjFx
    {
        struct Style
        {
            public Color c, c2;
            public float size, life, spacing, spin;
        }

        static Style Of(string kind)
        {
            switch (kind)
            {
                case "panah": return new Style { c = new Color(1f, 0.9f, 0.55f), c2 = new Color(1f, 0.55f, 0.25f), size = 0.11f, life = 0.32f, spacing = 0.08f };
                case "racun": return new Style { c = new Color(0.5f, 1f, 0.35f), c2 = new Color(0.2f, 0.8f, 0.3f), size = 0.11f, life = 0.4f, spacing = 0.08f };
                case "peluru": return new Style { c = new Color(1f, 0.7f, 0.3f), c2 = new Color(0.55f, 0.5f, 0.45f), size = 0.1f, life = 0.35f, spacing = 0.14f, spin = 540f };
                case "peluru_api": return new Style { c = new Color(1f, 0.55f, 0.15f), c2 = new Color(1f, 0.25f, 0.05f), size = 0.16f, life = 0.45f, spacing = 0.08f, spin = 420f };
                case "sihir": return new Style { c = new Color(0.78f, 0.5f, 1f), c2 = new Color(0.5f, 0.3f, 1f), size = 0.1f, life = 0.4f, spacing = 0.09f, spin = 360f };
                case "es": return new Style { c = new Color(0.7f, 0.95f, 1f), c2 = new Color(0.4f, 0.8f, 1f), size = 0.08f, life = 0.4f, spacing = 0.1f, spin = 300f };
                default: return new Style { c = Color.white, c2 = Color.white, size = 0.06f, life = 0.25f, spacing = 0.15f };
            }
        }

        /// <summary>Dipanggil Projectile tiap frame setelah bergerak dari <paramref name="from"/> ke <paramref name="to"/>.</summary>
        public static void Tick(string kind, Transform tr, Vector3 from, Vector3 to, float dt)
        {
            var s = Of(kind);
            if (tr != null && s.spin != 0f)
            {
                var sp = tr.Find("Spin");
                if (sp != null) sp.Rotate(0f, 0f, s.spin * dt, Space.Self);
            }
            if (!Particles.Ready) return;
            float spacing = Fx.LowFx ? s.spacing * 2.2f : s.spacing;
            float dist = Vector3.Distance(from, to);
            int n = Mathf.Min(8, Mathf.FloorToInt(dist / spacing + Random.value));
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(from, to, (i + Random.value) / Mathf.Max(1, n));
                var col = Color.Lerp(s.c, s.c2, Random.value);
                var jitter = Random.insideUnitSphere * s.size * 0.4f;
                Particles.Dot(p + jitter, jitter * 2f + (kind == "peluru_api" || kind == "peluru" ? Vector3.up * 0.4f : Vector3.zero),
                    col, s.size * Random.Range(0.7f, 1.2f), s.life * Random.Range(0.8f, 1.2f));
            }
        }

        /// <summary>Ledakan/percikan saat proyektil mengenai sasaran.</summary>
        public static void Impact(string kind, Vector3 p)
        {
            if (!Particles.Ready) return;
            bool low = Fx.LowFx;
            switch (kind)
            {
                case "panah":
                    Particles.Sparks(p, new Color(1f, 0.85f, 0.5f), low ? 5 : 10, 2.6f);
                    Particles.Flash(p, new Color(1f, 0.8f, 0.4f), 0.55f);
                    break;
                case "racun":
                    Particles.Magic(p, new Color(0.45f, 1f, 0.3f), low ? 4 : 8);
                    Particles.Smoke(p, new Color(0.35f, 0.6f, 0.25f, 0.6f), low ? 1 : 3, 0.35f);
                    break;
                case "peluru":
                    Particles.Sparks(p + Vector3.up * 0.1f, new Color(1f, 0.75f, 0.35f), low ? 6 : 14, 4f);
                    Particles.Smoke(p + Vector3.up * 0.2f, new Color(0.5f, 0.45f, 0.4f, 0.8f), low ? 2 : 5, 0.6f);
                    Particles.Flash(p + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.45f), 1.1f);
                    break;
                case "peluru_api":
                    Particles.Flash(p + Vector3.up * 0.2f, new Color(1f, 0.55f, 0.15f), 1.5f);
                    Particles.Embers(p + Vector3.up * 0.2f, new Color(1f, 0.5f, 0.1f), low ? 8 : 18);
                    Particles.Smoke(p + Vector3.up * 0.3f, new Color(0.3f, 0.22f, 0.18f, 0.8f), low ? 2 : 5, 0.7f);
                    break;
                case "sihir":
                    Particles.Magic(p, new Color(0.8f, 0.5f, 1f), low ? 6 : 14);
                    Particles.Flash(p, new Color(0.7f, 0.45f, 1f), 0.8f);
                    break;
                case "es":
                    Particles.Sparks(p, new Color(0.75f, 0.97f, 1f), low ? 5 : 12, 2.6f);
                    Particles.Flash(p, new Color(0.6f, 0.9f, 1f), 0.8f);
                    break;
            }
        }
    }
}
