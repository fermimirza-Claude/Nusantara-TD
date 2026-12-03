using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Model prosedural hero daerah. HeroDef.look berisi kata kunci dipisah spasi, misalnya "kerudung gaun rencong".
    /// Tubuh dasar (kaki, badan warna c1, kepala) dibuat Models.Hero; di sini ditambah tutup kepala, pakaian, senjata,
    /// dan tunggangan. Ganti dengan model HD Blender di tahap aset.
    ///
    /// Kata kunci: kerudung tanjak tingkuluak ikat mahkota caping konde sorban helm udeng bulu |
    ///             gaun jubah sarung rok | rencong keris tongkat ketapel kantong perisai tombak celurit sumpit mandau
    ///             badik parang | kuda | barong
    /// </summary>
    public static class HeroModels
    {
        static Mesh Cube => MeshFactory.Cube();
        static Mesh Cyl(int s = 7) => MeshFactory.Cylinder(s);
        static Mesh Cone(int s = 6) => MeshFactory.Cone(s);
        static Mesh Ico(int s = 0) => MeshFactory.Ico(s);
        static Color H(string hex) => Mat.Hex(hex);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Transform P(Transform r, Mesh m, Color c, Vector3 pos, Vector3 sc, Vector3 eu = default(Vector3), float glow = 0f) => Models.P(r, m, c, pos, sc, eu, glow);

        static readonly Color Steel = Mat.Hex("#d8dce2"), Wood = Mat.Hex("#6b4426"), Gold = Mat.Hex("#e8c040"), Straw = Mat.Hex("#d8c07a");

        public static void Build(HeroDef h, Transform b, Color skin)
        {
            var look = " " + h.look + " ";
            bool Has(string k) => look.Contains(" " + k + " ");

            if (Has("barong")) { Barong(h, b); return; }

            // lengan
            P(b, Cube, skin, V(0.2f, 0.5f, 0), V(0.07f, 0.28f, 0.07f));
            P(b, Cube, skin, V(-0.2f, 0.5f, 0), V(0.07f, 0.28f, 0.07f));

            // ---- tutup kepala
            if (Has("kerudung")) P(b, Ico(1), h.c1, V(0, 0.8f, 0.02f), V(0.3f, 0.3f, 0.3f));
            if (Has("tanjak")) P(b, Cube, h.c2, V(0, 0.9f, 0), V(0.26f, 0.08f, 0.2f), V(0, 0, 12));
            if (Has("tingkuluak"))
                for (int s = -1; s <= 1; s += 2) P(b, Cone(4), h.c2, V(s * 0.15f, 0.9f, 0), V(0.1f, 0.24f, 0.1f), V(0, 0, -s * 60), 0.2f);
            if (Has("ikat")) P(b, Cyl(8), h.c2, V(0, 0.84f, 0), V(0.26f, 0.04f, 0.26f));
            if (Has("mahkota"))
            {
                P(b, Cyl(8), Gold, V(0, 0.88f, 0), V(0.24f, 0.07f, 0.24f), default(Vector3), 0.4f);
                for (int i = 0; i < 3; i++) P(b, Cone(4), Gold, V((i - 1) * 0.08f, 0.94f, -0.06f), V(0.05f, 0.1f, 0.05f), default(Vector3), 0.4f);
            }
            if (Has("caping")) P(b, Cone(10), Straw, V(0, 0.86f, 0), V(0.52f, 0.16f, 0.52f));
            if (Has("konde")) P(b, Ico(), H("#1a1210"), V(0, 0.84f, 0.12f), Vector3.one * 0.14f);
            if (Has("sorban")) P(b, Ico(1), H("#f4f0e6"), V(0, 0.88f, 0), V(0.28f, 0.18f, 0.28f));
            if (Has("helm"))
            {
                P(b, Ico(1), h.c2, V(0, 0.84f, 0), V(0.27f, 0.2f, 0.27f), default(Vector3), 0.2f);
                P(b, Cone(5), h.c2, V(0, 0.94f, 0), V(0.06f, 0.14f, 0.06f), default(Vector3), 0.3f);
            }
            if (Has("udeng"))
            {
                P(b, Cyl(8), H("#2a1a12"), V(0, 0.86f, 0), V(0.25f, 0.06f, 0.25f));
                P(b, Cube, H("#1a1210"), V(0, 0.74f, -0.12f), V(0.12f, 0.02f, 0.02f));   // kumis
            }
            if (Has("bulu"))
                for (int i = -2; i <= 2; i++)
                    P(b, Cube, i % 2 == 0 ? h.c2 : Color.white, V(i * 0.05f, 0.96f, 0.04f), V(0.03f, 0.22f, 0.02f), V(0, 0, i * 14));

            // ---- pakaian
            if (Has("gaun")) P(b, Cone(7), h.c1, V(0, 0.02f, 0), V(0.38f, 0.52f, 0.32f));
            if (Has("jubah")) P(b, Cube, Color.Lerp(h.c1, Color.black, 0.25f), V(0, 0.45f, 0.11f), V(0.34f, 0.55f, 0.03f), V(8, 0, 0));
            if (Has("sarung")) P(b, Cube, h.c1, V(0, 0.3f, 0), V(0.32f, 0.14f, 0.2f));
            if (Has("rok")) P(b, Cone(8), Straw, V(0, 0.12f, 0), V(0.36f, 0.24f, 0.3f));
            P(b, Cube, h.c2, V(0, 0.38f, 0), V(0.31f, 0.05f, 0.19f), default(Vector3), 0.15f);   // sabuk

            // ---- senjata & perlengkapan (tangan kanan x+, kiri x-)
            if (Has("rencong")) Blade(b, V(0.22f, 0.36f, -0.08f), 0.18f, Gold);
            if (Has("keris")) { Blade(b, V(0.22f, 0.38f, -0.1f), 0.26f, Gold); }
            if (Has("badik")) Blade(b, V(0.22f, 0.37f, -0.08f), 0.2f, H("#5a3a22"));
            if (Has("parang") || Has("mandau")) Blade(b, V(0.23f, 0.38f, -0.12f), 0.34f, H("#2a1a12"));
            if (Has("celurit"))
            {
                P(b, Cube, Steel, V(0.24f, 0.42f, -0.14f), V(0.03f, 0.04f, 0.18f), V(0, 25, 0));
                P(b, Cube, Steel, V(0.3f, 0.42f, -0.24f), V(0.03f, 0.04f, 0.12f), V(0, 75, 0));
            }
            if (Has("tongkat"))
            {
                P(b, Cyl(5), Wood, V(0.24f, 0.05f, -0.04f), V(0.04f, 0.9f, 0.04f));
                P(b, Ico(), h.c2, V(0.24f, 0.98f, -0.04f), Vector3.one * 0.09f, default(Vector3), 1f);
            }
            if (Has("ketapel"))
            {
                P(b, Cube, Wood, V(0.23f, 0.45f, -0.1f), V(0.03f, 0.14f, 0.03f));
                P(b, Cube, Wood, V(0.26f, 0.55f, -0.1f), V(0.02f, 0.08f, 0.02f), V(0, 0, -25));
                P(b, Cube, Wood, V(0.2f, 0.55f, -0.1f), V(0.02f, 0.08f, 0.02f), V(0, 0, 25));
            }
            if (Has("kantong")) P(b, Ico(), H("#b08a50"), V(-0.2f, 0.32f, -0.06f), Vector3.one * 0.12f);
            if (Has("tombak"))
            {
                P(b, Cyl(5), Wood, V(0.24f, 0.05f, -0.05f), V(0.03f, 1.05f, 0.03f));
                P(b, Cone(4), Steel, V(0.24f, 1.1f, -0.05f), V(0.05f, 0.16f, 0.05f));
            }
            if (Has("sumpit"))
            {
                P(b, Cyl(5), H("#3a2a1a"), V(0.24f, 0.05f, -0.05f), V(0.03f, 1.1f, 0.03f));
                P(b, Cone(4), Steel, V(0.24f, 1.15f, -0.05f), V(0.03f, 0.08f, 0.03f));
            }
            if (Has("perisai")) P(b, Cyl(10), h.c2, V(-0.24f, 0.5f, -0.04f), V(0.24f, 0.03f, 0.24f), V(0, 0, 90), 0.1f);

            if (Has("kuda")) Horse(b, h);
        }

        static void Blade(Transform b, Vector3 at, float len, Color hilt)
        {
            P(b, Cube, hilt, at, V(0.04f, 0.04f, 0.06f));
            P(b, Cube, Steel, at + V(0, 0, -len * 0.55f), V(0.025f, 0.035f, len), V(0, 8, 0));
        }

        /// <summary>Kuda tunggangan: semua bagian penunggang diangkat lalu kuda ditaruh di bawahnya.</summary>
        static void Horse(Transform b, HeroDef h)
        {
            foreach (Transform c in b) c.localPosition += V(0, 0.32f, 0);
            Color coat = H("#2a1e18");
            P(b, Cube, coat, V(0, 0.3f, 0), V(0.3f, 0.24f, 0.7f));
            P(b, Cube, coat, V(0, 0.48f, -0.4f), V(0.16f, 0.32f, 0.16f), V(-30, 0, 0));
            P(b, Cube, coat, V(0, 0.62f, -0.52f), V(0.14f, 0.12f, 0.24f));
            P(b, Cube, h.c2, V(0, 0.44f, 0), V(0.34f, 0.04f, 0.3f));
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                    P(b, Cube, coat, V(i * 0.1f, 0.0f, k * 0.25f), V(0.07f, 0.32f, 0.07f));
            P(b, Cube, H("#111111"), V(0, 0.38f, 0.38f), V(0.05f, 0.24f, 0.05f), V(30, 0, 0));
        }

        /// <summary>Barong: roh berkaki empat bertopeng merah-emas dengan surai lebat.</summary>
        static void Barong(HeroDef h, Transform b)
        {
            foreach (Transform c in b) c.gameObject.SetActive(false);   // ganti tubuh manusia
            Color fur = H("#f0e8d0");
            P(b, Ico(1), fur, V(0, 0.42f, 0.05f), V(0.46f, 0.38f, 0.7f));
            for (int i = 0; i < 6; i++)
                P(b, Ico(), i % 2 == 0 ? fur : h.c2, V((i % 3 - 1) * 0.14f, 0.55f + (i / 3) * 0.08f, 0.1f + (i % 2) * 0.12f), Vector3.one * 0.16f);
            P(b, Cube, h.c1, V(0, 0.66f, -0.36f), V(0.32f, 0.3f, 0.2f));
            P(b, Cube, Gold, V(0, 0.84f, -0.36f), V(0.36f, 0.1f, 0.22f), default(Vector3), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                P(b, Ico(), Color.white, V(s * 0.08f, 0.7f, -0.47f), Vector3.one * 0.08f);
                P(b, Cube, Steel, V(s * 0.08f, 0.52f, -0.47f), V(0.03f, 0.08f, 0.03f));
            }
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                    P(b, Cube, h.c1, V(i * 0.14f, 0.0f, k * 0.22f), V(0.09f, 0.3f, 0.09f));
            P(b, Cone(5), Gold, V(0, 0.45f, 0.42f), V(0.08f, 0.3f, 0.08f), V(-60, 0, 0), 0.3f);
        }

        /// <summary>Sekutu panggilan jurus Panggil: harimau (Siliwangi) atau prajurit Dayak (lainnya).</summary>
        public static GameObject Summon(HeroDef h, out Transform body)
        {
            var root = new GameObject("Panggilan_" + h.id).transform;
            body = new GameObject("Body").transform;
            body.SetParent(root, false);
            var b = body;
            if (h.id == "siliwangi")
            {
                Color orange = H("#d8862a"), dark = H("#1e1410");
                P(b, Cube, orange, V(0, 0.28f, 0), V(0.26f, 0.22f, 0.6f));
                for (int i = -1; i <= 1; i++) P(b, Cube, dark, V(0, 0.4f, i * 0.16f), V(0.27f, 0.02f, 0.04f));
                P(b, Cube, orange, V(0, 0.4f, -0.36f), V(0.22f, 0.2f, 0.18f));
                P(b, Cube, Color.white, V(0, 0.34f, -0.45f), V(0.14f, 0.08f, 0.04f));
                for (int s = -1; s <= 1; s += 2) P(b, Cone(4), orange, V(s * 0.08f, 0.52f, -0.34f), V(0.05f, 0.07f, 0.05f));
                for (int i = -1; i <= 1; i += 2)
                    for (int k = -1; k <= 1; k += 2)
                        P(b, Cube, orange, V(i * 0.09f, 0.0f, k * 0.2f), V(0.07f, 0.2f, 0.07f));
                P(b, Cube, orange, V(0, 0.36f, 0.4f), V(0.04f, 0.04f, 0.3f), V(-30, 0, 0));
                body.localScale = Vector3.one * 1.3f;
            }
            else
            {
                Color skin = H("#b07a4a");
                P(b, Cube, h.c1, V(0.07f, 0.14f, 0), V(0.08f, 0.28f, 0.08f));
                P(b, Cube, h.c1, V(-0.07f, 0.14f, 0), V(0.08f, 0.28f, 0.08f));
                P(b, Cube, skin, V(0, 0.44f, 0), V(0.26f, 0.32f, 0.16f));
                P(b, Cube, h.c1, V(0, 0.3f, 0), V(0.28f, 0.1f, 0.18f));
                P(b, Ico(1), skin, V(0, 0.7f, 0), Vector3.one * 0.2f);
                for (int i = -1; i <= 1; i++) P(b, Cube, i == 0 ? h.c2 : Color.white, V(i * 0.04f, 0.86f, 0.03f), V(0.025f, 0.16f, 0.02f), V(0, 0, i * 15));
                P(b, Cube, h.c2, V(-0.19f, 0.44f, -0.04f), V(0.04f, 0.4f, 0.16f));
                Blade(b, V(0.18f, 0.36f, -0.1f), 0.3f, H("#2a1a12"));
                body.localScale = Vector3.one * 1.1f;
            }
            return root.gameObject;
        }
    }
}
