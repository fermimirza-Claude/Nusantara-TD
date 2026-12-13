using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Prop ikonik tiap provinsi (Theme.iconic), low-poly dari bentuk dasar. Dipanggil Models.Prop untuk id yang
    /// tidak dikenalnya. Ukuran 1 = satu petak. Ganti dengan model HD Blender di tahap aset.
    /// </summary>
    public static class Landmarks
    {
        static Mesh Cube => MeshFactory.Cube();
        static Mesh Cyl(int s = 7) => MeshFactory.Cylinder(s);
        static Mesh Cone(int s = 6) => MeshFactory.Cone(s);
        static Mesh Ico(int s = 0) => MeshFactory.Ico(s);
        static Color H(string hex) => Mat.Hex(hex);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Transform P(Transform r, Mesh m, Color c, Vector3 pos, Vector3 sc, Vector3 eu = default(Vector3), float glow = 0f) => Models.P(r, m, c, pos, sc, eu, glow);

        static readonly Color Wood = Mat.Hex("#6b4426"), DarkWood = Mat.Hex("#3e2a1c"), Thatch = Mat.Hex("#8a6a3a"), Stone = Mat.Hex("#9a948a"), White = Mat.Hex("#ece6da");

        /// <summary>Rumah panggung dasar: tiang, lantai, dinding. Kembalikan tinggi atas dinding.</summary>
        static float Stilt(Transform r, float w, float d, float stilt, float wall, Color wallC)
        {
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    P(r, Cyl(5), DarkWood, V(i * w * 0.42f, 0, j * d * 0.4f), V(0.06f, stilt, 0.06f));
            P(r, Cube, Wood, V(0, stilt, 0), V(w, 0.06f, d));
            P(r, Cube, wallC, V(0, stilt + wall * 0.5f, 0), V(w * 0.9f, wall, d * 0.85f));
            return stilt + wall;
        }

        public static bool Build(string kind, Transform r, System.Random rng)
        {
            float j() => (float)rng.NextDouble();
            switch (kind)
            {
                // ---------------- Aceh & Sumatra Utara
                case "masjid_kubah":
                    {
                        // Miniatur arsitektur Aceh: siluet kubah dan menara, fasad berlapis.
                        Color plaster = H("#d7c7ac"), trim = H("#b09b75"), roof = H("#273d42");
                        Color baseStone = H("#696456"), recess = H("#39403b"), gold = H("#c8a66a");
                        P(r, Cube, baseStone, V(0, 0.045f, 0), V(1.25f, 0.09f, 1.02f));
                        P(r, Cube, trim, V(0, 0.12f, 0), V(1.16f, 0.08f, 0.94f));
                        P(r, Cube, plaster, V(0, 0.36f, 0), V(1.06f, 0.43f, 0.82f));
                        P(r, Cube, trim, V(0, 0.59f, 0), V(1.15f, 0.06f, 0.90f));
                        P(r, Cube, roof, V(0, 0.64f, 0), V(1.06f, 0.045f, 0.82f));
                        // Kubah utama di atas drum segi delapan dan dua kubah kecil.
                        P(r, Cyl(12), trim, V(0, 0.66f, 0), V(0.51f, 0.10f, 0.51f));
                        P(r, Ico(2), roof, V(0, 0.83f, 0), V(0.57f, 0.40f, 0.57f));
                        P(r, Cone(12), roof, V(0, 0.87f, 0), V(0.42f, 0.22f, 0.42f));
                        P(r, Cone(8), gold, V(0, 1.09f, 0), V(0.055f, 0.13f, 0.055f));
                        // Pintu tengah dan panel jendela melengkung, pilaster dan undakan.
                        for (int n = -1; n <= 1; n++)
                        {
                            float x = n * 0.31f;
                            float width = n == 0 ? 0.22f : 0.16f;
                            P(r, Cube, trim, V(x, 0.34f, -0.425f), V(width + 0.045f, 0.27f, 0.035f));
                            P(r, Cube, recess, V(x, 0.31f, -0.45f), V(width, 0.20f, 0.025f));
                            P(r, Ico(1), recess, V(x, 0.41f, -0.45f), V(width, width, 0.035f));
                        }
                        for (int side = -1; side <= 1; side += 2)
                        {
                            P(r, Cube, plaster, V(side * 0.48f, 0.36f, -0.45f), V(0.075f, 0.44f, 0.075f));
                            P(r, Cyl(8), trim, V(side * 0.40f, 0.66f, 0.18f), V(0.24f, 0.06f, 0.24f));
                            P(r, Ico(1), roof, V(side * 0.40f, 0.78f, 0.18f), V(0.26f, 0.21f, 0.26f));
                            float x = side * 0.57f;
                            P(r, Cyl(8), trim, V(x, 0.09f, -0.33f), V(0.18f, 0.14f, 0.18f));
                            P(r, Cyl(8), plaster, V(x, 0.23f, -0.33f), V(0.12f, 0.67f, 0.12f));
                            P(r, Cyl(8), trim, V(x, 0.85f, -0.33f), V(0.19f, 0.075f, 0.19f));
                            P(r, Cone(8), roof, V(x, 0.925f, -0.33f), V(0.18f, 0.17f, 0.18f));
                            P(r, Cone(6), gold, V(x, 1.095f, -0.33f), V(0.035f, 0.09f, 0.035f));
                        }
                        P(r, Cube, baseStone, V(0, 0.06f, -0.51f), V(0.31f, 0.09f, 0.16f));
                        P(r, Cube, trim, V(0, 0.12f, -0.47f), V(0.27f, 0.06f, 0.16f));
                        return true;
                    }
                case "rumah_bolon":
                    {
                        float t = Stilt(r, 0.9f, 0.55f, 0.3f, 0.25f, H("#7a2a1a"));
                        P(r, Cube, H("#e0d0b0"), V(0, t - 0.1f, -0.29f), V(0.7f, 0.06f, 0.02f));
                        P(r, Cube, Thatch, V(0, t + 0.22f, 0), V(0.75f, 0.45f, 0.62f), V(45, 0, 0));
                        for (int s = -1; s <= 1; s += 2)
                            P(r, Cone(4), Thatch, V(s * 0.55f, t + 0.42f, 0), V(0.18f, 0.5f, 0.3f), V(0, 0, -s * 55));
                        return true;
                    }
                case "sigale":
                    P(r, Cube, Wood, V(0, 0.05f, 0), V(0.5f, 0.1f, 0.4f));
                    P(r, Cyl(6), H("#3a2a20"), V(0, 0.1f, 0), V(0.16f, 0.45f, 0.14f));
                    P(r, Ico(), H("#8a5a3a"), V(0, 0.65f, 0), Vector3.one * 0.18f);
                    P(r, Cube, H("#c23b2a"), V(0, 0.42f, 0), V(0.3f, 0.12f, 0.18f));
                    P(r, Cube, H("#3a2a20"), V(0.17f, 0.4f, -0.05f), V(0.05f, 0.25f, 0.05f), V(0, 0, 30));
                    P(r, Cube, H("#3a2a20"), V(-0.17f, 0.4f, -0.05f), V(0.05f, 0.25f, 0.05f), V(0, 0, -30));
                    return true;

                // ---------------- Sumatra Barat, Riau & Jambi
                case "rumah_gadang":
                    {
                        float t = Stilt(r, 1.2f, 0.5f, 0.25f, 0.3f, H("#7a3a22"));
                        P(r, Cube, H("#d8a83a"), V(0, t - 0.15f, -0.22f), V(1f, 0.08f, 0.02f), default(Vector3), 0.2f);
                        P(r, Cube, H("#4a3a2a"), V(0, t + 0.12f, 0), V(1.1f, 0.2f, 0.6f));
                        for (int i = -2; i <= 2; i++)
                        {
                            float x = i * 0.3f, h = 0.45f + Mathf.Abs(i) * 0.12f;
                            P(r, Cone(4), H("#4a3a2a"), V(x, t + 0.2f, 0), V(0.14f, h, 0.32f), V(0, 0, -i * 12));
                        }
                        return true;
                    }
                case "jam_gadang":
                    P(r, Cube, White, V(0, 0.6f, 0), V(0.35f, 1.2f, 0.35f));
                    P(r, Cube, H("#2a2a2a"), V(0, 1f, -0.18f), V(0.22f, 0.22f, 0.02f));
                    P(r, Cyl(10), White, V(0, 1f, -0.19f), V(0.18f, 0.01f, 0.18f), V(90, 0, 0), 0.4f);
                    P(r, Cube, H("#4a3a2a"), V(0, 1.25f, 0), V(0.42f, 0.1f, 0.42f));
                    for (int i = -1; i <= 1; i += 2)
                        P(r, Cone(4), H("#4a3a2a"), V(i * 0.14f, 1.4f, 0), V(0.12f, 0.35f, 0.4f), V(0, 0, -i * 15));
                    return true;

                // ---------------- Sumsel, Bengkulu, Lampung & Babel
                case "rumah_limas":
                    {
                        float t = Stilt(r, 1f, 0.7f, 0.3f, 0.25f, H("#8a4a2a"));
                        P(r, Cone(4), H("#9a3a2a"), V(0, t, 0), V(1.25f, 0.45f, 0.95f), V(0, 45, 0));
                        P(r, Cube, H("#d8b84a"), V(0, t + 0.42f, 0), V(0.04f, 0.15f, 0.04f), default(Vector3), 0.4f);
                        return true;
                    }
                case "menara_ampera":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        P(r, Cube, H("#c8322a"), V(s * 0.45f, 0.6f, 0), V(0.14f, 1.2f, 0.2f));
                        P(r, Cube, H("#c8322a"), V(s * 0.45f, 1.2f, 0), V(0.22f, 0.08f, 0.26f));
                    }
                    P(r, Cube, H("#c8322a"), V(0, 1.1f, 0), V(1.05f, 0.08f, 0.12f));
                    P(r, Cube, H("#5a5a5a"), V(0, 0.35f, 0), V(1.4f, 0.06f, 0.35f));
                    return true;
                case "gajah":
                    P(r, Ico(1), H("#7a7670"), V(0, 0.45f, 0), V(0.75f, 0.5f, 0.45f));
                    P(r, Ico(), H("#7a7670"), V(0.42f, 0.55f, 0), Vector3.one * 0.3f);
                    P(r, Cyl(5), H("#6a6660"), V(0.58f, 0.3f, 0), V(0.07f, 0.35f, 0.07f), V(0, 0, 15));
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P(r, Cube, H("#6a6660"), V(0.4f, 0.55f, i * 0.17f), V(0.04f, 0.25f, 0.2f));
                        P(r, Cyl(5), H("#6a6660"), V(0.2f, 0, i * 0.14f), V(0.12f, 0.3f, 0.12f));
                        P(r, Cyl(5), H("#6a6660"), V(-0.22f, 0, i * 0.14f), V(0.12f, 0.3f, 0.12f));
                    }
                    return true;

                // ---------------- DKI, Banten & Jawa Barat
                case "monas":
                    P(r, Cube, White, V(0, 0.08f, 0), V(0.9f, 0.16f, 0.9f));
                    P(r, Cube, White, V(0, 0.22f, 0), V(0.55f, 0.12f, 0.55f));
                    P(r, Cone(4), White, V(0, 0.28f, 0), V(0.22f, 1.6f, 0.22f), V(0, 45, 0));
                    P(r, Cyl(6), H("#2a2a2a"), V(0, 1.25f, 0), V(0.14f, 0.06f, 0.14f));
                    P(r, Ico(), H("#ffcf3a"), V(0, 1.38f, 0), V(0.12f, 0.2f, 0.12f), default(Vector3), 1.8f);
                    return true;
                case "ondel_ondel":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * 0.22f;
                        Color face = s < 0 ? H("#c8322a") : H("#f0ead8");
                        P(r, Cone(7), s < 0 ? H("#2a5a9a") : H("#d84a7a"), V(x, 0, 0), V(0.32f, 0.85f, 0.32f));
                        P(r, Ico(1), face, V(x, 0.92f, 0), Vector3.one * 0.24f);
                        for (int i = 0; i < 5; i++)
                            P(r, Cube, H("#e8c040"), V(x + (i - 2) * 0.05f, 1.1f, 0), V(0.03f, 0.18f, 0.03f), V(0, 0, (i - 2) * 15), 0.3f);
                    }
                    return true;
                case "rumah_julang":
                    {
                        float t = Stilt(r, 0.9f, 0.6f, 0.2f, 0.28f, H("#c8b07a"));
                        P(r, Cube, H("#5a4030"), V(0, t + 0.15f, 0), V(0.75f, 0.35f, 0.5f), V(45, 0, 0));
                        for (int s = -1; s <= 1; s += 2)
                            P(r, Cube, H("#5a4030"), V(s * 0.5f, t + 0.05f, 0), V(0.35f, 0.04f, 0.6f), V(0, 0, s * 25));
                        return true;
                    }

                // ---------------- Jawa Tengah & DIY
                case "prambanan":
                    for (int i = 0; i < 5; i++)
                        P(r, Cube, Color.Lerp(Stone, H("#7a746a"), i * 0.15f), V(0, 0.1f + i * 0.22f, 0), V(0.8f - i * 0.13f, 0.22f, 0.8f - i * 0.13f));
                    P(r, Cone(4), Stone, V(0, 1.15f, 0), V(0.25f, 0.45f, 0.25f), V(0, 45, 0));
                    for (int i = -1; i <= 1; i += 2)
                        P(r, Cone(4), Stone, V(i * 0.55f, 0, -0.5f), V(0.22f, 0.7f, 0.22f), V(0, 45, 0));
                    return true;
                case "joglo":
                    for (int i = -1; i <= 1; i += 2)
                        for (int k = -1; k <= 1; k += 2)
                            P(r, Cyl(5), Wood, V(i * 0.4f, 0, k * 0.35f), V(0.06f, 0.4f, 0.06f));
                    P(r, Cube, H("#8a5a3a"), V(0, 0.05f, 0), V(1f, 0.1f, 0.9f));
                    P(r, Cone(4), H("#7a3a22"), V(0, 0.38f, 0), V(1.5f, 0.25f, 1.3f), V(0, 45, 0));
                    P(r, Cone(4), H("#7a3a22"), V(0, 0.55f, 0), V(0.7f, 0.45f, 0.6f), V(0, 45, 0));
                    return true;

                // ---------------- Jawa Timur & Madura
                case "gunung":
                    P(r, Cone(8), H("#6a6052"), V(0, 0, 0), V(2.6f, 1.6f, 2.4f));
                    P(r, Cone(8), H("#8a8070"), V(0, 1.05f, 0), V(0.9f, 0.5f, 0.85f));
                    P(r, Cyl(8), H("#3a3028"), V(0, 1.45f, 0), V(0.35f, 0.04f, 0.35f));
                    if (j() > 0.5f) P(r, Ico(), H("#d8d4cc"), V(0.05f, 1.75f, 0), V(0.4f, 0.25f, 0.4f));
                    return true;
                case "tugu_pahlawan":
                    P(r, Cube, White, V(0, 0.06f, 0), V(0.6f, 0.12f, 0.6f));
                    P(r, Cone(10), White, V(0, 0.12f, 0), V(0.3f, 1.5f, 0.3f));
                    return true;
                case "sapi_karapan":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        P(r, Ico(), H("#8a4a2a"), V(0, 0.3f, s * 0.18f), V(0.55f, 0.28f, 0.22f));
                        P(r, Ico(), H("#8a4a2a"), V(0.3f, 0.38f, s * 0.18f), Vector3.one * 0.16f);
                        P(r, Cube, H("#e8c040"), V(0.3f, 0.48f, s * 0.18f), V(0.04f, 0.12f, 0.2f), default(Vector3), 0.3f);
                    }
                    P(r, Cube, Wood, V(-0.1f, 0.2f, 0), V(0.05f, 0.05f, 0.5f));
                    P(r, Cube, Wood, V(-0.45f, 0.1f, 0), V(0.5f, 0.05f, 0.12f));
                    return true;

                // ---------------- Bali & Nusa Tenggara
                case "komodo":
                    P(r, Ico(), H("#6a6a4a"), V(0, 0.12f, 0), V(0.7f, 0.18f, 0.28f));
                    P(r, Ico(), H("#6a6a4a"), V(0.42f, 0.14f, 0), V(0.25f, 0.12f, 0.15f));
                    P(r, Cone(4), H("#5a5a3a"), V(-0.35f, 0.1f, 0), V(0.1f, 0.6f, 0.1f), V(0, 0, 95));
                    for (int i = -1; i <= 1; i += 2)
                        for (int k = -1; k <= 1; k += 2)
                            P(r, Cube, H("#5a5a3a"), V(i * 0.18f, 0.04f, k * 0.17f), V(0.07f, 0.08f, 0.1f));
                    P(r, Cube, H("#ff7a6a"), V(0.58f, 0.12f, 0), V(0.12f, 0.01f, 0.03f));
                    return true;
                case "mbaru_niang":
                    P(r, Cyl(8), H("#5a4030"), V(0, 0, 0), V(0.75f, 0.2f, 0.75f));
                    P(r, Cone(8), Thatch, V(0, 0.1f, 0), V(0.8f, 1.3f, 0.8f));
                    P(r, Cube, H("#3a2a20"), V(0, 0.2f, -0.36f), V(0.12f, 0.18f, 0.02f));
                    return true;

                // ---------------- Kalimantan
                case "rumah_betang":
                    {
                        float t = Stilt(r, 1.8f, 0.45f, 0.35f, 0.22f, H("#8a6a4a"));
                        P(r, Cube, Thatch, V(0, t + 0.12f, 0), V(1.9f, 0.3f, 0.45f), V(45, 0, 0));
                        for (int i = -2; i <= 2; i++)
                            P(r, Cube, H("#e8e0d0"), V(i * 0.35f, t - 0.1f, -0.21f), V(0.12f, 0.12f, 0.01f));
                        return true;
                    }
                case "sapundu":
                    P(r, Cyl(6), DarkWood, V(0, 0, 0), V(0.14f, 1.2f, 0.14f));
                    for (int i = 0; i < 3; i++)
                        P(r, Ico(), i % 2 == 0 ? H("#c23b2a") : H("#e8e0d0"), V(0, 0.4f + i * 0.28f, -0.06f), V(0.18f, 0.16f, 0.12f));
                    P(r, Cone(4), H("#2a2a2a"), V(0, 1.2f, 0), V(0.2f, 0.25f, 0.2f));
                    return true;
                case "enggang":
                    P(r, Cyl(5), DarkWood, V(0, 0, 0), V(0.08f, 0.6f, 0.08f));
                    P(r, Ico(), H("#1a1a1a"), V(0, 0.7f, 0), V(0.3f, 0.2f, 0.18f));
                    P(r, Ico(), H("#f0ead8"), V(-0.18f, 0.66f, 0), V(0.2f, 0.06f, 0.14f));
                    P(r, Cone(4), H("#e8a030"), V(0.2f, 0.78f, 0), V(0.07f, 0.28f, 0.07f), V(0, 0, -100));
                    P(r, Cube, H("#c8322a"), V(0.16f, 0.82f, 0), V(0.12f, 0.05f, 0.05f));
                    return true;

                // ---------------- Sulawesi
                case "tongkonan":
                    {
                        float t = Stilt(r, 0.9f, 0.5f, 0.35f, 0.25f, H("#7a2a1a"));
                        P(r, Cube, H("#e8c040"), V(0, t - 0.12f, -0.22f), V(0.7f, 0.06f, 0.02f), default(Vector3), 0.2f);
                        P(r, Cube, H("#2a2a2a"), V(0, t + 0.1f, 0), V(0.8f, 0.12f, 0.6f));
                        for (int s = -1; s <= 1; s += 2)
                            P(r, Cube, H("#2a2a2a"), V(s * 0.6f, t + 0.32f, 0), V(0.55f, 0.08f, 0.62f), V(0, 0, -s * 35));
                        P(r, Cube, H("#2a2a2a"), V(0, t + 0.2f, 0), V(0.6f, 0.06f, 0.62f));
                        return true;
                    }
                case "pinisi":
                    P(r, Cube, H("#7a4a2a"), V(0, 0.12f, 0), V(1.3f, 0.22f, 0.4f));
                    P(r, Cone(4), H("#7a4a2a"), V(0.75f, 0.14f, 0), V(0.25f, 0.4f, 0.28f), V(0, 0, -90));
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P(r, Cyl(5), DarkWood, V(i * 0.3f, 0.2f, 0), V(0.04f, 1f, 0.04f));
                        P(r, Cube, White, V(i * 0.3f + 0.12f, 0.75f, 0), V(0.3f, 0.6f, 0.02f), V(0, 0, 8));
                    }
                    return true;

                // ---------------- Maluku & Papua
                case "honai":
                    P(r, Cyl(8), H("#6a4a30"), V(0, 0, 0), V(0.7f, 0.35f, 0.7f));
                    P(r, Ico(1), Thatch, V(0, 0.42f, 0), V(0.85f, 0.55f, 0.85f));
                    P(r, Cube, H("#2a1a10"), V(0, 0.12f, -0.34f), V(0.12f, 0.2f, 0.02f));
                    return true;
                case "cengkeh":
                    P(r, Cyl(5), H("#5a3a22"), V(0, 0, 0), V(0.12f, 0.45f, 0.12f));
                    P(r, Cone(7), H("#2f6a3a"), V(0, 0.3f, 0), V(0.6f, 1.1f, 0.6f));
                    for (int i = 0; i < 4; i++)
                        P(r, Ico(), H("#c84a2a"), V(j() * 0.4f - 0.2f, 0.5f + j() * 0.5f, j() * 0.4f - 0.2f), Vector3.one * 0.07f, default(Vector3), 0.3f);
                    return true;
                case "benteng":
                    P(r, Cube, H("#8a7a66"), V(0, 0.25f, 0), V(1.2f, 0.5f, 0.25f));
                    for (int i = -2; i <= 2; i++)
                        P(r, Cube, H("#8a7a66"), V(i * 0.26f, 0.56f, 0), V(0.14f, 0.12f, 0.25f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        P(r, Cyl(8), H("#7a6a56"), V(s * 0.65f, 0, 0), V(0.35f, 0.7f, 0.35f));
                        P(r, Cone(8), H("#5a4a3a"), V(s * 0.65f, 0.7f, 0), V(0.4f, 0.3f, 0.4f));
                    }
                    return true;

                // ---------------- prop bioma tambahan (ChapterBiomeManager)
                case "beringin":   // beringin tua: batang besar, akar gantung, tajuk lebar
                    P(r, Cyl(8), H("#5a4232"), V(0, 0, 0), V(0.32f, 0.75f, 0.32f));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f + j() * 20f, rr = 0.42f + j() * 0.18f;
                        var o = Quaternion.Euler(0, a, 0) * V(rr, 0, 0);
                        P(r, Cyl(4), H("#6a5040"), V(o.x, 0, o.z), V(0.03f, 0.7f + j() * 0.15f, 0.03f));   // akar gantung
                    }
                    P(r, Ico(1), H("#3f6e34"), V(0, 1.0f, 0), V(1.35f, 0.62f, 1.25f));
                    P(r, Ico(1), H("#4a7d3a"), V(0.3f, 1.25f, -0.15f), V(0.85f, 0.45f, 0.8f));
                    P(r, Ico(1), H("#35632e"), V(-0.35f, 1.15f, 0.2f), V(0.8f, 0.42f, 0.75f));
                    return true;
                case "karang":     // batu karang laut berlubang + karang bercabang
                    P(r, Ico(1), H("#4a4a4e"), V(0, 0.12f, 0), V(0.7f, 0.32f, 0.55f), V(0, j() * 90f, 0));
                    P(r, Ico(), H("#3a3a40"), V(0.25f, 0.2f, 0.12f), V(0.32f, 0.36f, 0.3f));
                    for (int i = 0; i < 3; i++)
                        P(r, Cyl(4), i % 2 == 0 ? H("#e07a6a") : H("#f0c0a0"), V(-0.2f + i * 0.15f, 0.25f, -0.15f), V(0.04f, 0.28f, 0.04f), V(j() * 30f - 15f, 0, j() * 30f - 15f));
                    return true;
                case "candi_bentar":   // gapura terbelah Bali: dua menara bertingkat
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            float w = 0.42f - k * 0.07f;
                            P(r, Cube, k % 2 == 0 ? H("#8a5a3a") : H("#a8a090"), V(s * 0.38f, 0.12f + k * 0.24f, 0), V(w, 0.24f, w * 0.8f));
                        }
                        P(r, Cone(4), H("#6a4a30"), V(s * 0.38f, 1.3f, 0), V(0.12f, 0.25f, 0.12f));
                    }
                    P(r, Cube, H("#7a5a3a"), V(0, 0.03f, 0), V(1.3f, 0.06f, 0.5f));
                    return true;
                case "patung_poleng":   // arca penjaga berkain poleng (kotak hitam-putih)
                    P(r, Cube, H("#8a8478"), V(0, 0.1f, 0), V(0.4f, 0.2f, 0.4f));
                    P(r, Cyl(6), H("#7a7468"), V(0, 0.2f, 0), V(0.26f, 0.45f, 0.22f));
                    for (int k = 0; k < 4; k++)
                        P(r, Cube, k % 2 == 0 ? H("#1c1c1c") : H("#f0ece4"), V(-0.09f + (k % 2) * 0.18f, 0.3f + (k / 2) * 0.14f, -0.12f), V(0.18f, 0.14f, 0.02f));
                    P(r, Ico(), H("#7a7468"), V(0, 0.78f, 0), V(0.24f, 0.26f, 0.22f));
                    P(r, Ico(), H("#e8c040"), V(0, 0.92f, 0), V(0.12f, 0.08f, 0.12f), default(Vector3), 0.3f);   // hiasan kepala
                    return true;
                case "prasasti":    // batu bertulis berlumut
                    P(r, Cube, H("#7c786c"), V(0, 0.35f, 0), V(0.42f, 0.7f, 0.16f), V(0, 0, j() * 8f - 4f));
                    for (int k = 0; k < 4; k++) P(r, Cube, H("#4a463e"), V(0, 0.2f + k * 0.12f, -0.085f), V(0.3f, 0.025f, 0.01f));
                    P(r, Ico(), H("#5a7a3a"), V(0.1f, 0.68f, 0), V(0.3f, 0.1f, 0.2f));
                    return true;
                case "karst":       // tebing kapur menjulang
                    for (int k = 0; k < 3; k++)
                        P(r, Cyl(6), k == 0 ? H("#cfc8b8") : H("#b8b0a0"), V(-0.25f + k * 0.28f, 0, (j() - 0.5f) * 0.3f), V(0.45f - k * 0.08f, 1.3f + j() * 0.7f, 0.42f), V(0, j() * 60f, 0));
                    P(r, Ico(), H("#5a8a40"), V(-0.25f, 1.45f, 0), V(0.4f, 0.18f, 0.35f));
                    return true;
                case "megalit":     // batu menhir/dolmen Nusa Tenggara
                    P(r, Cube, H("#8a8274"), V(-0.25f, 0.35f, 0), V(0.2f, 0.7f, 0.2f), V(0, 0, 4));
                    P(r, Cube, H("#8a8274"), V(0.25f, 0.35f, 0), V(0.2f, 0.7f, 0.2f), V(0, 0, -3));
                    P(r, Cube, H("#7a7266"), V(0, 0.74f, 0), V(0.8f, 0.12f, 0.36f));
                    P(r, Cube, H("#958d7e"), V(0.6f, 0.45f, 0.2f), V(0.18f, 0.9f, 0.18f), V(0, 0, -6));
                    return true;
                case "patung_asmat":   // patung kayu ukir Papua
                    P(r, Cyl(6), H("#4a2e1c"), V(0, 0, 0), V(0.16f, 1.1f, 0.14f));
                    for (int k = 0; k < 4; k++)
                    {
                        P(r, Ico(), H("#5a3a24"), V(0, 0.2f + k * 0.24f, -0.07f), V(0.16f, 0.16f, 0.1f));
                        P(r, Cube, H("#e8e0d0"), V(0, 0.2f + k * 0.24f, -0.12f), V(0.1f, 0.02f, 0.01f));
                        P(r, Cube, H("#b03020"), V(0, 0.26f + k * 0.24f, -0.12f), V(0.06f, 0.02f, 0.01f));
                    }
                    P(r, Cube, H("#4a2e1c"), V(0.12f, 0.95f, 0), V(0.25f, 0.08f, 0.04f), V(0, 0, 30));
                    return true;
            }
            return false;
        }
    }
}
