using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Melukis satu tekstur tanah utuh per peta dari tekstur foto CC0 (Poly Haven, Resources/Ground/*.bytes):
    /// rumput dua lapis yang berbaur, jalur tanah berbatu dengan tepi bergerigi & bayangan, kolam bertepi
    /// membulat dengan pasir, cahaya lembut dan vignette. Warna diselaraskan dengan tema bioma.
    /// Prototipe & penyetelan: /tmp prototipe Python (algoritma sama).
    /// </summary>
    public static class GroundPainter
    {
        public static bool Enabled = true;
        public const int Margin = 4;          // petak lukisan di luar peta di tiap sisi

        class Tex { public Color32[] px; public int size; public float meanLum; }
        static readonly Dictionary<string, Tex> cache = new Dictionary<string, Tex>();

        // set tekstur per bab: rumput utama, rumput kedua, jalur utama, jalur kedua
        static readonly string[][] Sets = {
            new[] { "forest_ground_04", "leafy_grass", "brown_mud_rocks_01", "stony_dirt_path" },     // 1 Aceh-Sumut
            new[] { "leafy_grass", "aerial_grass_rock", "aerial_mud_1", "brown_mud_rocks_01" },        // 2 Sumbar-Riau
            new[] { "sparse_grass", "coast_sand_01", "aerial_sand", "stony_dirt_path" },               // 3 Sumsel-Babel
            new[] { "leafy_grass", "aerial_grass_rock", "stony_dirt_path", "rocky_trail" },            // 4 Jabar-DKI
            new[] { "leafy_grass", "sparse_grass", "rocky_trail", "dry_ground_rocks" },                // 5 Jateng-DIY
            new[] { "dry_ground_rocks", "sparse_grass", "aerial_rocks_02", "rocky_trail" },            // 6 Jatim
            new[] { "leafy_grass", "sparse_grass", "stony_dirt_path", "coast_sand_01" },               // 7 Bali-NTT
            new[] { "forest_ground_04", "forest_leaves_02", "red_laterite_soil_stones", "aerial_mud_1" }, // 8 Kalimantan
            new[] { "aerial_grass_rock", "leafy_grass", "rocky_trail", "stony_dirt_path" },            // 9 Sulawesi
            new[] { "forest_ground_04", "leafy_grass", "red_laterite_soil_stones", "brown_mud_rocks_01" }, // 10 Maluku-Papua
            new[] { "forest_leaves_02", "aerial_rocks_02", "dry_ground_rocks", "rocky_trail" },        // tanpa akhir / malam
        };

        static Tex Load(string name)
        {
            if (cache.TryGetValue(name, out var t)) return t;
            t = null;
            var ta = Resources.Load<TextAsset>("Ground/" + name);
            if (ta != null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(ta.bytes, false))
                {
                    t = new Tex { px = tex.GetPixels32(), size = tex.width };
                    double sum = 0;
                    for (int i = 0; i < t.px.Length; i += 7) sum += Lum(t.px[i]);
                    t.meanLum = (float)(sum / (t.px.Length / 7.0));
                }
                Object.Destroy(tex);
                Resources.UnloadAsset(ta);
            }
            cache[name] = t;
            return t;
        }

        static float Lum(Color32 c) => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;

        static Color Sample(Tex t, float u, float v)
        {
            int s = t.size;
            int x = ((int)(u * s) % s + s) % s, y = ((int)(v * s) % s + s) % s;
            var c = t.px[y * s + x];
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f);
        }

        /// <summary>Warna akhir = sebagian warna asli + warna tema dikali terang-gelap tekstur (detail tetap, warna mengikuti bioma).</summary>
        static Color Colorize(Tex t, Color c, Color target, float keep)
        {
            float l = Mathf.Clamp((0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / Mathf.Max(0.01f, t.meanLum), 0f, 2f);
            l = Mathf.Pow(l, 1.1f);
            return c * keep + target * (l * (1f - keep));
        }

        // value noise halus (frekuensi per petak)
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
            }
        }

        static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>
        /// Lukis tanah untuk level. Mengembalikan null bila tekstur tidak ada (pemanggil memakai petak lama).
        /// Area lukisan: peta + Margin petak di tiap sisi. pathSegs dalam koordinat petak (x,z).
        /// </summary>
        public static Texture2D Paint(int w, int h, List<Vector2[]> pathSegs, List<RectInt> water, Theme th, int set, int seed)
        {
            if (!Enabled) return null;
            var S = Sets[Mathf.Clamp(set, 0, Sets.Length - 1)];
            Tex g1 = Load(S[0]), g2 = Load(S[1]), p1 = Load(S[2]), p2 = Load(S[3]);
            if (g1 == null || g2 == null || p1 == null || p2 == null) return null;

            int W = w + 2 * Margin, H = h + 2 * Margin;
            int ppt = Mathf.Clamp(1024 / Mathf.Max(W, H), 16, 40);
            int X = W * ppt, Y = H * ppt;
            var outPx = new Color32[X * Y];
            Color gA = th.grassA, gB = th.grassB * 0.92f, pc = th.path, pe = th.pathEdge, wc = th.water, sand = new Color(0.85f, 0.77f, 0.6f);
            const float hw = 0.56f;
            float cxm = (w - 1) * 0.5f, czm = (h - 1) * 0.5f;

            for (int py = 0; py < Y; py++)
            {
                float tz = (py + 0.5f) / ppt - Margin - 0.5f;               // koordinat petak (z ke atas, baris 0 = bawah)
                for (int px = 0; px < X; px++)
                {
                    float tx = (px + 0.5f) / ppt - Margin - 0.5f;
                    float u = (px + 0.5f) / ppt, v = (py + 0.5f) / ppt;  // dalam petak, untuk ubin tekstur
                    // rumput dua lapis berbaur menurut noise besar
                    Color a = Colorize(g1, Sample(g1, u / 3f, v / 3f), gA, 0.25f);
                    Color b = Colorize(g2, Sample(g2, u / 4.5f, v / 4.5f), gB, 0.25f);
                    float n1 = Noise(tx * 0.3f, tz * 0.3f, seed + 1);
                    Color col = Color.Lerp(a, b, Mathf.Clamp01((n1 - 0.4f) * 2.5f));

                    // jarak ke jalur (+ posisi menyamping & sepanjang ruas terdekat untuk detail jalan)
                    float d = 99f, lat = 0f, along = 0f;
                    foreach (var sg in pathSegs)
                    {
                        Vector2 A = sg[0], B = sg[1], AB = B - A;
                        float t = Mathf.Clamp01(((tx - A.x) * AB.x + (tz - A.y) * AB.y) / Mathf.Max(1e-6f, AB.sqrMagnitude));
                        float dx = tx - (A.x + AB.x * t), dz = tz - (A.y + AB.y * t);
                        float dd = dx * dx + dz * dz;
                        if (dd < d)
                        {
                            d = dd;
                            float len = Mathf.Max(1e-4f, AB.magnitude);
                            lat = (AB.x * (tz - A.y) - AB.y * (tx - A.x)) / len;
                            along = t * len + A.x * 0.37f + A.y * 0.61f;
                        }
                    }
                    d = Mathf.Sqrt(d);
                    float en = (Noise(tx * 1.4f, tz * 1.4f, seed + 3) - 0.5f) * 0.3f + (Noise(tx * 5f, tz * 5f, seed + 4) - 0.5f) * 0.12f;
                    if (d < hw + 0.7f)
                    {
                        float pm = Mathf.Clamp01((hw - (d + en)) / 0.08f + 0.5f);
                        if (pm > 0f)
                        {
                            Color q1 = Colorize(p1, Sample(p1, u / 2.2f, v / 2.2f), pc, 0.35f);
                            Color q2 = Colorize(p2, Sample(p2, u / 2.8f, v / 2.8f), pe, 0.35f);
                            Color path = Color.Lerp(q1, q2, Noise(tx * 0.7f, tz * 0.7f, seed + 2) * 0.55f);
                            path *= 1f - 0.18f * Mathf.Clamp01((d - (hw - 0.25f)) / 0.25f);     // tepi jalur sedikit gelap
                            // jejak roda pedati: dua alur gelap sejajar, putus-putus mengikuti noise
                            float rut = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(lat) - 0.22f) / 0.045f), 0f);
                            rut *= Mathf.Clamp01((Noise(along * 1.3f, lat * 0.5f, seed + 9) - 0.3f) * 3f);
                            path *= 1f - 0.2f * rut;
                            path += Color.white * (0.05f * Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(lat) - 0.29f) / 0.03f) * rut);
                            // batu pijakan pipih di tengah jalan (sel acak sepanjang jalur)
                            float cell = Mathf.Floor(along / 0.55f);
                            float hsh = Hash((int)cell, (int)Mathf.Floor(lat / 0.5f + 0.5f), seed + 11);
                            if (hsh > 0.62f && d < hw - 0.12f)
                            {
                                float cu = (along / 0.55f - cell - 0.5f) * 0.55f, cv = lat - Mathf.Floor(lat / 0.5f + 0.5f) * 0.5f + (hsh - 0.8f) * 0.3f;
                                float rr = 0.11f + 0.06f * hsh;
                                float e2 = (cu * cu) / (rr * rr * 1.4f) + (cv * cv) / (rr * rr);
                                if (e2 < 1.25f)
                                {
                                    float sm = Mathf.Clamp01((1f - e2) * 5f);
                                    Color stoneC = Color.Lerp(new Color(0.66f, 0.63f, 0.58f), pe, 0.3f) * (0.92f + 0.16f * Noise(tx * 9f, tz * 9f, seed + 12));
                                    stoneC += Color.white * 0.08f * Mathf.Clamp01(-cv / rr);          // sisi terkena cahaya
                                    path = Color.Lerp(path * (1f - 0.25f * Mathf.Clamp01((e2 - 0.8f) * 3f)), stoneC, sm);
                                }
                            }
                            // helai rumput menjuntai di tepi jalan
                            float fringe = Noise(tx * 14f, tz * 14f, seed + 13);
                            if (d > hw - 0.14f && fringe > 0.58f) pm *= Mathf.Clamp01(1f - (fringe - 0.58f) * 4f * Mathf.Clamp01((d - (hw - 0.14f)) / 0.14f));
                            col = Color.Lerp(col, path, pm);
                        }
                        float band = Mathf.Clamp01(1f - (d - hw) / 0.4f) * (1f - pm);
                        col *= 1f - 0.28f * band;                                              // bayangan rumput di tepi jalur
                    }

                    // kolam: persegi membulat + pasir + kilau tepi
                    foreach (var r in water)
                    {
                        float cx = r.x + r.width * 0.5f - 0.5f, cz = r.y + r.height * 0.5f - 0.5f;
                        const float rad = 0.45f;
                        float qx = Mathf.Abs(tx - cx) - (r.width * 0.5f - rad), qz = Mathf.Abs(tz - cz) - (r.height * 0.5f - rad);
                        if (qx > 0.8f || qz > 0.8f) continue;
                        float sd = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0) - rad + en * 0.5f;
                        float sm = Mathf.Clamp01(1f - Mathf.Abs(sd + 0.05f) / 0.16f) * 0.6f;
                        col = Color.Lerp(col, sand, sm);
                        float wm = Mathf.Clamp01(-sd / 0.05f);
                        if (wm > 0f)
                        {
                            float depth = Mathf.Clamp01(-sd);
                            Color wcol = wc * (1.15f - 0.45f * depth) + Color.white * ((Noise(tx * 3f, tz * 3f, seed + 5) - 0.5f) * 0.06f);
                            col = Color.Lerp(col, wcol, wm);
                            col += Color.white * (Mathf.Clamp01(1f - Mathf.Abs(sd + 0.12f) / 0.05f) * wm * 0.22f);
                        }
                    }

                    // cahaya lembut, saturasi, vignette (lebih gelap di luar peta)
                    col *= 0.9f + 0.2f * Noise(tx * 0.22f, tz * 0.22f, seed + 6);
                    float l = (col.r + col.g + col.b) / 3f;
                    col = new Color(l + (col.r - l) * 1.18f, l + (col.g - l) * 1.18f, l + (col.b - l) * 1.18f);
                    float vx = (tx - cxm) / (w * 0.5f), vz = (tz - czm) / (h * 0.5f);
                    col *= 1f - 0.08f * Mathf.Clamp01((vx * vx + vz * vz) * 0.5f - 0.15f);
                    // menuju tepi lukisan warnanya menyatu dengan tanah luar (PaintOuter) agar sambungan tak terlihat
                    float ex = Mathf.Min(tx + Margin + 0.5f, w - 0.5f + Margin - tx), ez = Mathf.Min(tz + Margin + 0.5f, h - 0.5f + Margin - tz);
                    float edge = Mathf.Clamp01(1f - Mathf.Min(ex, ez) / 1.5f);
                    if (edge > 0f) col = Color.Lerp(col, OuterColor(g1, g2, gA, gB, u, v), edge * edge);
                    outPx[py * X + px] = col;
                }
            }
            var res = new Texture2D(X, Y, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2, name = "NTD_Ground" };
            res.SetPixels32(outPx);
            res.Apply(true, true);   // mipmap lalu bebaskan salinan di RAM
            return res;
        }

        /// <summary>
        /// Masker peta untuk shader tanah bioma (NusantaraTD/Ground): R = jalur (tepi bergerigi + helai rumput),
        /// G = pasir tepi air, B = bayangan (tepi jalur, jejak roda, vinyet), A = dasar air. Linear, resolusi
        /// 24 px/petak (tepi jalur halus, tidak bergerigi) — detail visual datang dari tekstur berulang, bukan dari masker.
        /// </summary>
        public static Texture2D PaintMask(int w, int h, List<Vector2[]> pathSegs, List<RectInt> water, int seed)
        {
            const int ppt = 24;
            int W = w + 2 * Margin, H = h + 2 * Margin;
            int X = W * ppt, Y = H * ppt;
            var px = new Color32[X * Y];
            const float hw = 0.56f;
            float cxm = (w - 1) * 0.5f, czm = (h - 1) * 0.5f;
            for (int py = 0; py < Y; py++)
            {
                float tz = (py + 0.5f) / ppt - Margin - 0.5f;
                for (int pxi = 0; pxi < X; pxi++)
                {
                    float tx = (pxi + 0.5f) / ppt - Margin - 0.5f;
                    float d = 99f, lat = 0f, along = 0f;
                    foreach (var sg in pathSegs)
                    {
                        Vector2 A = sg[0], B = sg[1], AB = B - A;
                        float t = Mathf.Clamp01(((tx - A.x) * AB.x + (tz - A.y) * AB.y) / Mathf.Max(1e-6f, AB.sqrMagnitude));
                        float dx = tx - (A.x + AB.x * t), dz = tz - (A.y + AB.y * t);
                        float dd = dx * dx + dz * dz;
                        if (dd < d) { d = dd; float len = Mathf.Max(1e-4f, AB.magnitude); lat = (AB.x * (tz - A.y) - AB.y * (tx - A.x)) / len; along = t * len + A.x * 0.37f + A.y * 0.61f; }
                    }
                    d = Mathf.Sqrt(d);
                    float en = (Noise(tx * 1.4f, tz * 1.4f, seed + 3) - 0.5f) * 0.3f + (Noise(tx * 5f, tz * 5f, seed + 4) - 0.5f) * 0.12f;
                    float pm = Mathf.Clamp01((hw - (d + en)) / 0.1f + 0.5f);
                    float fringe = Noise(tx * 9f, tz * 9f, seed + 13);
                    if (d > hw - 0.14f && fringe > 0.58f) pm *= Mathf.Clamp01(1f - (fringe - 0.58f) * 4f * Mathf.Clamp01((d - (hw - 0.14f)) / 0.14f));
                    float shade = 0.5f * Mathf.Clamp01(1f - (d - hw) / 0.4f) * (1f - pm);               // bayangan rumput di tepi jalur
                    float rut = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(lat) - 0.22f) / 0.045f) * Mathf.Clamp01((Noise(along * 1.3f, lat * 0.5f, seed + 9) - 0.3f) * 3f);
                    shade += 0.35f * rut * pm;
                    float vx = (tx - cxm) / (w * 0.5f), vz = (tz - czm) / (h * 0.5f);
                    shade += 0.25f * Mathf.Clamp01((vx * vx + vz * vz) * 0.5f - 0.25f);
                    float sandM = 0f, wm = 0f;
                    foreach (var r in water)
                    {
                        float cx = r.x + r.width * 0.5f - 0.5f, cz = r.y + r.height * 0.5f - 0.5f;
                        // tepi kolam alami: RUMUS SAMA dengan Shore() di NTD_Water.shader (ubah keduanya)
                        float rad = Mathf.Min(1.3f, Mathf.Min(r.width, r.height) * 0.46f);
                        float qx = Mathf.Abs(tx - cx) - (r.width * 0.5f - rad), qz = Mathf.Abs(tz - cz) - (r.height * 0.5f - rad);
                        if (qx > rad + 1f || qz > rad + 1f) continue;
                        float lx = tx - cx + r.width * 0.5f, lz = tz - cz + r.height * 0.5f;
                        float wob = 0.10f * Mathf.Sin(lx * 1.7f + r.height) + 0.09f * Mathf.Sin(lz * 2.3f + r.width * 1.3f) + 0.06f * Mathf.Sin((lx + lz) * 3.1f);
                        float sd = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0) - rad + 0.12f + wob;
                        sandM = Mathf.Max(sandM, Mathf.Clamp01(1f - Mathf.Abs(sd + 0.02f) / 0.28f));
                        wm = Mathf.Max(wm, Mathf.Clamp01(-sd / 0.08f));
                    }
                    px[py * X + pxi] = new Color(pm, sandM * (1f - pm), Mathf.Clamp01(shade), wm);
                }
            }
            var res = new Texture2D(X, Y, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "NTD_GroundMask" };
            res.SetPixels32(px);
            res.Apply(false, true);
            return res;
        }

        // span ubin tekstur luar (petak): kelipatan periode rumput 1 (3) & rumput 2 (4,5) agar mulus saat diulang
        public const float OuterSpan = 9f;

        /// <summary>Warna tanah luar di titik (u, v) dalam petak; periodik terhadap OuterSpan.</summary>
        static Color OuterColor(Tex g1, Tex g2, Color gA, Color gB, float u, float v)
        {
            Color a = Colorize(g1, Sample(g1, u / 3f, v / 3f), gA, 0.25f);
            Color b = Colorize(g2, Sample(g2, u / 4.5f, v / 4.5f), gB, 0.25f);
            float k = Mathf.PI * 2f / OuterSpan;
            float n = 0.5f + 0.22f * Mathf.Sin(u * k + 1.3f) * Mathf.Cos(v * k * 2f) + 0.18f * Mathf.Sin((u + v) * k * 3f);
            Color col = Color.Lerp(a, b, Mathf.Clamp01((n - 0.4f) * 2.5f));
            col *= 0.93f + 0.07f * Mathf.Sin(u * k * 2f + v * k);
            float l = (col.r + col.g + col.b) / 3f;
            col = new Color(l + (col.r - l) * 1.18f, l + (col.g - l) * 1.18f, l + (col.b - l) * 1.18f);
            return col * 0.94f;
        }

        /// <summary>
        /// Tekstur tanah di luar peta yang bisa diulang (wrap Repeat, satu ubin = OuterSpan petak),
        /// supaya area di sekeliling medan tetap tampak seperti alam saat kamera digeser.
        /// </summary>
        public static Texture2D PaintOuter(Theme th, int set)
        {
            if (!Enabled) return null;
            var S = Sets[Mathf.Clamp(set, 0, Sets.Length - 1)];
            Tex g1 = Load(S[0]), g2 = Load(S[1]);
            if (g1 == null || g2 == null) return null;
            const int N = 512;
            var px = new Color32[N * N];
            Color gA = th.grassA, gB = th.grassB * 0.92f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    px[y * N + x] = OuterColor(g1, g2, gA, gB, (x + 0.5f) / N * OuterSpan, (y + 0.5f) / N * OuterSpan);
            var res = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2, name = "NTD_GroundOuter" };
            res.SetPixels32(px);
            res.Apply(true, true);
            return res;
        }

        /// <summary>Indeks set tekstur untuk bab (0..9), selain itu set malam/tanpa akhir.</summary>
        public static int SetFor(int chapterIndex) => chapterIndex >= 0 && chapterIndex < 10 ? chapterIndex : 10;
    }
}
