using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD
{
    /// <summary>
    /// Semua model 3D low-poly dibangun dari kode (kubus, silinder, kerucut, ikosahedron).
    /// Ganti fungsi di sini dengan prefab hasil Blender bila ingin aset custom.
    /// </summary>
    public static class Models
    {
        public static bool Shadows = true;
        /// <summary>Lewati efek energi karakter (dipakai saat merender atlas ikon).</summary>
        public static bool NoGlow;

        static Color H(string hex) => Mat.Hex(hex);

        public static Transform P(Transform parent, Mesh mesh, Color c, Vector3 pos, Vector3 scale, Vector3 euler = default(Vector3), float glow = 0f)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat.Get(c, glow);
            r.shadowCastingMode = Shadows && glow <= 0f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            return go.transform;
        }

        static Mesh Cube => MeshFactory.Cube();
        static Mesh Cyl(int s = 7) => MeshFactory.Cylinder(s);
        static Mesh Cone(int s = 6) => MeshFactory.Cone(s);
        static Mesh Ico(int s = 0) => MeshFactory.Ico(s);

        public static Transform Empty(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        // ================================================================ MENARA
        public static readonly Vector3 TowerBodyScale = new Vector3(1.32f, 1.55f, 1.32f);   // ~1,4-1,6x: menara dominan dibanding musuh

        public static GameObject Tower(TowerKind kind, int level, int branch, out Transform head, out Transform muzzle)
        {
            var outer = new GameObject("Tower_" + kind).transform;
            // badan menara diperbesar (lebih tinggi) agar menonjol di atas dekorasi & mudah dilihat.
            // Skala X = Z sehingga putaran kepala pada sumbu Y tidak menimbulkan distorsi.
            var root = new GameObject("Body").transform;
            root.SetParent(outer, false);
            root.localScale = TowerBodyScale;
            if (HdTower(root, kind, level, branch, out head, out muzzle)) return outer.gameObject;
            Color stone = H("#9a958c"), stoneDark = H("#7d786f");
            // fondasi batu
            P(root, Cyl(8), stoneDark, Vector3.zero, new Vector3(0.95f, 0.18f, 0.95f));
            P(root, Cyl(8), stone, new Vector3(0, 0.18f, 0), new Vector3(0.85f, 0.08f, 0.85f));
            switch (kind)
            {
                case TowerKind.Panah: BuildPanah(root, level, branch, out head, out muzzle); break;
                case TowerKind.Meriam: BuildMeriam(root, level, branch, out head, out muzzle); break;
                case TowerKind.Dukun: BuildDukun(root, level, branch, out head, out muzzle); break;
                case TowerKind.Gamelan: BuildGamelan(root, level, branch, out head, out muzzle); break;
                case TowerKind.Bambu: BuildBambu(root, level, branch, out head, out muzzle); break;
                default: BuildPendekar(root, level, branch, out head, out muzzle); break;
            }
            // bintang level kecil di fondasi
            for (int i = 0; i < Mathf.Min(level, 3); i++)
                P(root, Ico(), H("#ffd34a"), new Vector3(-0.2f + i * 0.2f, 0.22f, -0.44f), Vector3.one * 0.1f, default(Vector3), 0.6f);
            return outer.gameObject;
        }

        /// <summary>
        /// Menara HD dari Blender: tower_&lt;jenis&gt;_&lt;1|2|3|a1|a2|b1|b2&gt; berisi objek "head" (berputar) & "muzzle".
        /// Kepala dibungkus pivot yang +Z-nya = arah depan model.
        /// </summary>
        static bool HdTower(Transform root, TowerKind kind, int level, int branch, out Transform head, out Transform muzzle)
        {
            head = muzzle = null;
            string lv = branch == 0 ? Mathf.Clamp(level, 1, 3).ToString() : (branch == 1 ? "a" : "b") + Mathf.Clamp(level - 3, 1, 2);
            var holder = HdAssets.SpawnStatic("tower_" + kind.ToString().ToLowerInvariant() + "_" + lv, root, Color.white);
            if (holder == null) return false;
            var hh = FindDeep(holder, "head");
            muzzle = FindDeep(holder, "muzzle");
            if (hh != null)
            {
                var pivot = new GameObject("HeadPivot").transform;
                pivot.SetParent(root, false);
                pivot.position = hh.position;
                // arah depan = dari kepala ke moncong (terukur, bukan asumsi sumbu); menara tanpa moncong: sumbu depan kepala
                Vector3 front = muzzle != null ? muzzle.position - hh.position : Vector3.zero;
                front.y = 0f;
                pivot.rotation = Quaternion.LookRotation(front.sqrMagnitude > 0.0025f ? front : hh.forward, Vector3.up);
                hh.SetParent(pivot, true);
                head = pivot;
            }
            else head = holder;
            if (muzzle == null) muzzle = head;
            return true;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        static void BuildPanah(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color wood = H("#a8703f"), woodDark = H("#7a4e2a"), roof = H("#b5442e");
            if (branch == 1) roof = H("#3f8f4a");
            if (branch == 2) roof = H("#d9a93a");
            float hgt = 0.7f + level * 0.12f;
            // empat kaki kayu
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.25f, z = (i < 2 ? -1 : 1) * 0.25f;
                P(r, Cube, woodDark, new Vector3(x, 0.26f + hgt / 2, z), new Vector3(0.08f, hgt, 0.08f));
            }
            P(r, Cube, wood, new Vector3(0, 0.26f + hgt * 0.45f, 0), new Vector3(0.55f, 0.05f, 0.08f), new Vector3(0, 45, 0));
            P(r, Cube, wood, new Vector3(0, 0.26f + hgt * 0.45f, 0), new Vector3(0.55f, 0.05f, 0.08f), new Vector3(0, -45, 0));
            float top = 0.26f + hgt;
            P(r, Cube, wood, new Vector3(0, top, 0), new Vector3(0.7f, 0.08f, 0.7f));
            // pagar
            P(r, Cube, woodDark, new Vector3(0, top + 0.1f, -0.33f), new Vector3(0.7f, 0.14f, 0.05f));
            P(r, Cube, woodDark, new Vector3(0, top + 0.1f, 0.33f), new Vector3(0.7f, 0.14f, 0.05f));
            P(r, Cube, woodDark, new Vector3(-0.33f, top + 0.1f, 0), new Vector3(0.05f, 0.14f, 0.7f));
            P(r, Cube, woodDark, new Vector3(0.33f, top + 0.1f, 0), new Vector3(0.05f, 0.14f, 0.7f));
            // atap
            for (int i = 0; i < 4; i++)
                P(r, Cube, woodDark, new Vector3((i % 2 == 0 ? -1 : 1) * 0.3f, top + 0.3f, (i < 2 ? -1 : 1) * 0.3f), new Vector3(0.04f, 0.4f, 0.04f));
            P(r, Cone(4), roof, new Vector3(0, top + 0.48f, 0), new Vector3(1.05f, 0.45f + level * 0.04f, 1.05f), new Vector3(0, 45, 0));
            if (branch == 2)
            {   // sayap garuda emas
                P(r, Cube, H("#e8c04a"), new Vector3(-0.5f, top + 0.6f, 0), new Vector3(0.5f, 0.06f, 0.2f), new Vector3(0, 0, 25), 0.2f);
                P(r, Cube, H("#e8c04a"), new Vector3(0.5f, top + 0.6f, 0), new Vector3(0.5f, 0.06f, 0.2f), new Vector3(0, 0, -25), 0.2f);
            }
            if (branch == 1)
            {   // guci racun
                P(r, Ico(), H("#5fd35a"), new Vector3(0.22f, top + 0.12f, 0.22f), Vector3.one * 0.14f, default(Vector3), 0.8f);
            }
            head = Empty(r, "Head", new Vector3(0, top + 0.12f, 0));
            // pemanah kecil
            P(head, Cyl(6), H("#3a5f8f"), Vector3.zero, new Vector3(0.14f, 0.2f, 0.14f));
            P(head, Ico(), H("#e5b98f"), new Vector3(0, 0.27f, 0), Vector3.one * 0.12f);
            P(head, Cube, woodDark, new Vector3(0.05f, 0.15f, 0.12f), new Vector3(0.03f, 0.28f, 0.03f));
            muzzle = Empty(head, "Muzzle", new Vector3(0, 0.2f, 0.2f));
        }

        static void BuildMeriam(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color wood = H("#8a5a32"), metal = H("#3a3d44"), brass = H("#c9a03a");
            if (branch == 1) metal = H("#1d1f24");
            float baseH = 0.25f + level * 0.06f;
            P(r, Cyl(8), H("#8f8a80"), new Vector3(0, 0.26f, 0), new Vector3(0.8f, baseH, 0.8f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                P(r, Cube, H("#7d786f"), new Vector3(Mathf.Cos(a) * 0.36f, 0.26f + baseH + 0.06f, Mathf.Sin(a) * 0.36f), new Vector3(0.14f, 0.12f, 0.14f), new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            float top = 0.26f + baseH;
            head = Empty(r, "Head", new Vector3(0, top, 0));
            P(head, Cube, wood, new Vector3(0, 0.1f, 0), new Vector3(0.36f, 0.16f, 0.5f));
            P(head, Cyl(8), wood, new Vector3(-0.2f, 0.1f, -0.05f), new Vector3(0.22f, 0.05f, 0.22f), new Vector3(0, 0, 90));
            P(head, Cyl(8), wood, new Vector3(0.25f, 0.1f, -0.05f), new Vector3(0.22f, 0.05f, 0.22f), new Vector3(0, 0, 90));
            float len = 0.6f + level * 0.05f + (branch == 1 ? 0.2f : 0f);
            float thick = branch == 1 ? 0.3f : 0.22f;
            var barrel = P(head, Cyl(8), metal, new Vector3(0, 0.24f, -0.15f), new Vector3(thick, len, thick), new Vector3(80, 0, 0));
            P(head, Cyl(8), brass, new Vector3(0, 0.26f, 0.0f), new Vector3(thick * 1.15f, 0.05f, thick * 1.15f), new Vector3(80, 0, 0));
            if (level >= 3) P(head, Cyl(8), brass, new Vector3(0, 0.3f, 0.25f), new Vector3(thick * 1.2f, 0.05f, thick * 1.2f), new Vector3(80, 0, 0));
            if (branch == 2)
            {   // tungku api
                P(r, Cyl(6), H("#3a2a22"), new Vector3(0.32f, top, 0.32f), new Vector3(0.22f, 0.12f, 0.22f));
                P(r, Ico(), H("#ff7a1a"), new Vector3(0.32f, top + 0.16f, 0.32f), Vector3.one * 0.16f, default(Vector3), 1.5f);
            }
            muzzle = Empty(head, "Muzzle", new Vector3(0, 0.33f, 0.45f));
        }

        static void BuildDukun(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color wall = H("#c8a06a"), post = H("#6b4426"), roof = H("#4a3524");
            Color orb = branch == 1 ? H("#5ad0ff") : branch == 2 ? H("#a8fff0") : H("#c070ff");
            float hgt = 0.4f + level * 0.07f;
            // panggung
            for (int i = 0; i < 4; i++)
                P(r, Cube, post, new Vector3((i % 2 == 0 ? -1 : 1) * 0.28f, 0.26f + 0.12f, (i < 2 ? -1 : 1) * 0.28f), new Vector3(0.07f, 0.24f, 0.07f));
            P(r, Cube, post, new Vector3(0, 0.52f, 0), new Vector3(0.7f, 0.06f, 0.7f));
            P(r, Cube, wall, new Vector3(0, 0.55f + hgt / 2, 0), new Vector3(0.55f, hgt, 0.55f));
            P(r, Cube, H("#2a1a10"), new Vector3(0, 0.55f + 0.14f, -0.28f), new Vector3(0.16f, 0.26f, 0.02f));
            float top = 0.55f + hgt;
            // atap joglo bertingkat
            P(r, Cone(4), roof, new Vector3(0, top, 0), new Vector3(1.0f, 0.3f, 1.0f), new Vector3(0, 45, 0));
            P(r, Cone(4), roof, new Vector3(0, top + 0.22f, 0), new Vector3(0.6f, 0.45f + level * 0.05f, 0.6f), new Vector3(0, 45, 0));
            if (branch == 1) P(r, Cyl(5), H("#c0c8d0"), new Vector3(0, top + 0.5f, 0), new Vector3(0.04f, 0.6f, 0.04f));
            head = Empty(r, "Head", new Vector3(0, top + (branch == 1 ? 1.2f : 0.95f), 0));
            P(head, Ico(1), orb, Vector3.zero, Vector3.one * (0.2f + level * 0.02f), default(Vector3), 1.6f);
            if (branch == 2)
            {
                P(head, Ico(), new Color(0.7f, 1f, 0.95f), new Vector3(0.18f, -0.05f, 0), Vector3.one * 0.12f, default(Vector3), 0.8f);
                P(head, Ico(), new Color(0.7f, 1f, 0.95f), new Vector3(-0.18f, 0.02f, 0.05f), Vector3.one * 0.1f, default(Vector3), 0.8f);
            }
            muzzle = head;
        }

        /// <summary>Pendopo kecil beratap joglo berisi gong bergantung & deret bonang; gong berputar pelan (head).</summary>
        static void BuildGamelan(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color post = H("#5a3a22"), floor = H("#7a5634"), roof = branch == 1 ? H("#b0402a") : H("#4a3524"), gold = H("#d9a441"), bronze = H("#a8742e");
            float hgt = 0.62f + level * 0.06f;
            P(r, Cube, floor, new Vector3(0, 0.28f, 0), new Vector3(0.82f, 0.06f, 0.82f));
            for (int i = 0; i < 4; i++)
                P(r, Cube, post, new Vector3((i % 2 == 0 ? -1 : 1) * 0.34f, 0.31f + hgt / 2, (i < 2 ? -1 : 1) * 0.34f), new Vector3(0.06f, hgt, 0.06f));
            float top = 0.31f + hgt;
            P(r, Cone(4), roof, new Vector3(0, top, 0), new Vector3(1.15f, 0.32f, 1.15f), new Vector3(0, 45, 0));
            P(r, Cone(4), roof, new Vector3(0, top + 0.24f, 0), new Vector3(0.62f, 0.4f + level * 0.04f, 0.62f), new Vector3(0, 45, 0));
            P(r, Ico(), gold, new Vector3(0, top + 0.62f + level * 0.04f, 0), Vector3.one * 0.1f, default(Vector3), 0.8f);
            // deret bonang (pencon kecil) di lantai
            for (int i = 0; i < 2 + level; i++)
                P(r, Ico(), bronze, new Vector3(-0.26f + i * 0.52f / Mathf.Max(1, 1 + level), 0.36f, 0.18f), new Vector3(0.11f, 0.06f, 0.11f), default(Vector3), 0.25f);
            // gantungan gong
            P(r, Cube, post, new Vector3(0, 0.31f + hgt * 0.78f, -0.05f), new Vector3(0.6f, 0.04f, 0.04f));
            head = Empty(r, "Head", new Vector3(0, 0.31f + hgt * 0.48f, -0.05f));
            float gs = branch == 2 ? 0.46f : 0.34f + level * 0.02f;
            P(head, Cyl(12), bronze, Vector3.zero, new Vector3(gs, 0.03f, gs), new Vector3(90, 0, 0), 0.35f);
            P(head, Ico(), gold, new Vector3(0, 0, -0.03f), new Vector3(0.1f, 0.1f, 0.06f), default(Vector3), 1.2f);
            muzzle = head;
        }

        /// <summary>Rumpun bambu runcing bersilang di balik pagar rendah; cabang Pagar Duri lebih rapat.</summary>
        static void BuildBambu(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color bam = H("#9bbf52"), bamDark = H("#6f8f34"), tip = H("#e8e0a0"), rope = H("#8a6a3a");
            int n = 5 + level * 2 + (branch == 2 ? 4 : 0);
            var rng = new System.Random(level * 7 + branch);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                float rad = 0.22f + (float)rng.NextDouble() * 0.16f;
                float hgt = 0.55f + level * 0.08f + (float)rng.NextDouble() * 0.3f;
                var pos = new Vector3(Mathf.Cos(a) * rad, 0.26f + hgt / 2, Mathf.Sin(a) * rad);
                var tilt = new Vector3(Mathf.Sin(a) * 14f, 0, -Mathf.Cos(a) * 14f);
                P(r, Cyl(6), i % 2 == 0 ? bam : bamDark, pos, new Vector3(0.07f, hgt, 0.07f), tilt);
                P(r, Cone(6), tip, pos + Quaternion.Euler(tilt) * Vector3.up * (hgt / 2 + 0.06f), new Vector3(0.07f, 0.14f, 0.07f), tilt);
            }
            // ikatan tali
            P(r, Cyl(10), rope, new Vector3(0, 0.5f, 0), new Vector3(0.62f, 0.04f, 0.62f));
            if (branch == 1)
                for (int i = 0; i < 4; i++)
                    P(r, Cone(4), H("#d8c030"), new Vector3((i % 2 == 0 ? -1 : 1) * 0.36f, 0.3f, (i < 2 ? -1 : 1) * 0.36f), new Vector3(0.06f, 0.22f, 0.06f), default(Vector3), 0.2f);
            head = Empty(r, "Head", new Vector3(0, 0.9f, 0));
            muzzle = head;
        }

        static void BuildPendekar(Transform r, int level, int branch, out Transform head, out Transform muzzle)
        {
            Color wall = H("#e6d6b8"), roof = branch == 1 ? H("#c9962e") : H("#8a3a2a"), post = H("#5a3a22");
            float hgt = 0.35f + level * 0.04f;
            P(r, Cube, wall, new Vector3(0, 0.26f + hgt / 2, 0), new Vector3(0.7f, hgt, 0.55f));
            P(r, Cube, H("#3a2618"), new Vector3(0, 0.26f + 0.15f, -0.28f), new Vector3(0.2f, 0.3f, 0.02f));
            float top = 0.26f + hgt;
            P(r, Cone(4), roof, new Vector3(0, top, 0), new Vector3(1.1f, 0.45f, 0.95f), new Vector3(0, 45, 0));
            // tiang bendera
            P(r, Cyl(5), post, new Vector3(0.38f, 0.26f, 0.3f), new Vector3(0.04f, 1.0f, 0.04f));
            P(r, Cube, H("#d8312a"), new Vector3(0.52f, 1.12f, 0.3f), new Vector3(0.26f, 0.08f, 0.02f));
            P(r, Cube, Color.white, new Vector3(0.52f, 1.04f, 0.3f), new Vector3(0.26f, 0.08f, 0.02f));
            if (branch == 2)
                for (int i = 0; i < 5; i++)
                    P(r, Cone(4), H("#c9c060"), new Vector3(-0.42f + i * 0.08f, 0.26f, -0.4f), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(-10, 0, 0));
            if (branch == 1)
                P(r, Cube, H("#d0d4da"), new Vector3(-0.42f, 0.6f, 0), new Vector3(0.04f, 0.5f, 0.1f), new Vector3(0, 0, 20));
            head = Empty(r, "Head", new Vector3(0, top + 0.3f, 0));
            muzzle = head;
        }

        // ================================================================ MUSUH
        public static GameObject Enemy(EnemyDef d, out Transform body)
        {
            var root = new GameObject("Enemy_" + d.id).transform;
            body = Empty(root, "Body", Vector3.zero);
            if (HdAssets.Spawn("enemy_" + d.id, body, -1f) != null || HdAssets.Spawn("enemy_" + d.model, body, -1f) != null)
            {
                body.localScale = Vector3.one * d.size;
                if (!NoGlow) CharGlow.Attach(root, d.boss ? GlowKind.Boss : GlowKind.Enemy, CharFx.Energy(d.id, CharFx.Energy(d.model, CharFx.Blood)), 0.4f * d.size);
                return root.gameObject;
            }
            var b = body;
            Color c1 = d.c1, c2 = d.c2, eye = H("#ff2a1a");
            switch (d.model)
            {
                case "pocong":
                    P(b, Cyl(7), c1, new Vector3(0, 0.05f, 0), new Vector3(0.34f, 0.62f, 0.3f));
                    P(b, Ico(), c1, new Vector3(0, 0.78f, 0), new Vector3(0.36f, 0.38f, 0.34f));
                    P(b, Cube, H("#3a2a22"), new Vector3(0, 0.78f, -0.13f), new Vector3(0.18f, 0.16f, 0.06f));
                    P(b, Ico(), c2, new Vector3(0, 0.98f, 0), Vector3.one * 0.12f);
                    P(b, Cube, c2, new Vector3(0, 0.38f, 0), new Vector3(0.36f, 0.04f, 0.32f));
                    P(b, Cube, c2, new Vector3(0, 0.15f, 0), new Vector3(0.36f, 0.04f, 0.32f));
                    P(b, Cube, eye, new Vector3(0.04f, 0.8f, -0.17f), Vector3.one * 0.035f, default(Vector3), 1.5f);
                    P(b, Cube, eye, new Vector3(-0.04f, 0.8f, -0.17f), Vector3.one * 0.035f, default(Vector3), 1.5f);
                    break;
                case "tuyul":
                    P(b, Cyl(6), c1, new Vector3(0, 0.1f, 0), new Vector3(0.26f, 0.3f, 0.22f));
                    P(b, Ico(1), c1, new Vector3(0, 0.6f, 0), new Vector3(0.44f, 0.4f, 0.42f));
                    P(b, Cone(4), c1, new Vector3(0.22f, 0.62f, 0), new Vector3(0.12f, 0.18f, 0.06f), new Vector3(0, 0, -70));
                    P(b, Cone(4), c1, new Vector3(-0.22f, 0.62f, 0), new Vector3(0.12f, 0.18f, 0.06f), new Vector3(0, 0, 70));
                    P(b, Cube, H("#ffe24a"), new Vector3(0.08f, 0.64f, -0.19f), Vector3.one * 0.06f, default(Vector3), 1.2f);
                    P(b, Cube, H("#ffe24a"), new Vector3(-0.08f, 0.64f, -0.19f), Vector3.one * 0.06f, default(Vector3), 1.2f);
                    P(b, Cube, c2, new Vector3(0, 0.08f, 0), new Vector3(0.28f, 0.1f, 0.24f));
                    break;
                case "kunti":
                    P(b, Cone(7), c1, new Vector3(0, -0.1f, 0), new Vector3(0.55f, 0.95f, 0.5f), new Vector3(0, 0, 0));
                    P(b, Cyl(6), c1, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.45f, 0.26f));
                    P(b, Ico(), H("#e8e2d8"), new Vector3(0, 0.82f, 0), Vector3.one * 0.26f);
                    P(b, Cube, c2, new Vector3(0, 0.62f, 0.08f), new Vector3(0.34f, 0.7f, 0.12f));
                    P(b, Cube, c2, new Vector3(0, 0.95f, 0.02f), new Vector3(0.3f, 0.1f, 0.28f));
                    P(b, Cube, eye, new Vector3(0.05f, 0.83f, -0.12f), Vector3.one * 0.035f, default(Vector3), 1.5f);
                    P(b, Cube, eye, new Vector3(-0.05f, 0.83f, -0.12f), Vector3.one * 0.035f, default(Vector3), 1.5f);
                    break;
                case "babi":
                    P(b, Cube, c1, new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.32f, 0.65f));
                    P(b, Cube, c1, new Vector3(0, 0.38f, -0.4f), new Vector3(0.3f, 0.26f, 0.24f));
                    P(b, Cube, c2, new Vector3(0, 0.34f, -0.54f), new Vector3(0.16f, 0.12f, 0.06f));
                    for (int i = 0; i < 4; i++)
                        P(b, Cube, c1, new Vector3((i % 2 == 0 ? -1 : 1) * 0.14f, 0.08f, (i < 2 ? -1 : 1) * 0.2f), new Vector3(0.09f, 0.18f, 0.09f));
                    P(b, Cone(4), H("#e8e0d0"), new Vector3(0.1f, 0.3f, -0.55f), new Vector3(0.04f, 0.12f, 0.04f), new Vector3(-60, 0, 0));
                    P(b, Cone(4), H("#e8e0d0"), new Vector3(-0.1f, 0.3f, -0.55f), new Vector3(0.04f, 0.12f, 0.04f), new Vector3(-60, 0, 0));
                    P(b, Cube, eye, new Vector3(0.08f, 0.44f, -0.52f), Vector3.one * 0.04f, default(Vector3), 1.5f);
                    P(b, Cube, eye, new Vector3(-0.08f, 0.44f, -0.52f), Vector3.one * 0.04f, default(Vector3), 1.5f);
                    break;
                case "genderuwo":
                    P(b, Ico(1), c1, new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.8f, 0.55f));
                    P(b, Ico(), c1, new Vector3(0, 1.05f, -0.05f), Vector3.one * 0.4f);
                    P(b, Cyl(5), c1, new Vector3(0.36f, 0.75f, 0), new Vector3(0.16f, 0.6f, 0.16f), new Vector3(0, 0, 160));
                    P(b, Cyl(5), c1, new Vector3(-0.36f, 0.75f, 0), new Vector3(0.16f, 0.6f, 0.16f), new Vector3(0, 0, -160));
                    P(b, Cyl(5), c1, new Vector3(0.15f, 0f, 0), new Vector3(0.18f, 0.3f, 0.18f));
                    P(b, Cyl(5), c1, new Vector3(-0.15f, 0f, 0), new Vector3(0.18f, 0.3f, 0.18f));
                    P(b, Cube, c2, new Vector3(0.08f, 1.08f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    P(b, Cube, c2, new Vector3(-0.08f, 1.08f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    break;
                case "leak":
                    P(b, Ico(1), c1, new Vector3(0, 0.75f, 0), Vector3.one * 0.42f);
                    P(b, Cube, H("#1a1210"), new Vector3(0, 0.92f, 0.05f), new Vector3(0.46f, 0.16f, 0.4f));
                    P(b, Cube, c2, new Vector3(0, 0.48f, -0.12f), new Vector3(0.08f, 0.35f, 0.04f), default(Vector3), 0.6f);
                    P(b, Cone(4), H("#f0ece0"), new Vector3(0.07f, 0.6f, -0.18f), new Vector3(0.05f, 0.1f, 0.05f), new Vector3(180, 0, 0));
                    P(b, Cone(4), H("#f0ece0"), new Vector3(-0.07f, 0.6f, -0.18f), new Vector3(0.05f, 0.1f, 0.05f), new Vector3(180, 0, 0));
                    P(b, Ico(), H("#ff3a3a"), new Vector3(0, 0.35f, 0), Vector3.one * 0.12f, default(Vector3), 1.8f);
                    P(b, Cube, H("#ffe04a"), new Vector3(0.09f, 0.8f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    P(b, Cube, H("#ffe04a"), new Vector3(-0.09f, 0.8f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    break;
                case "api":
                    P(b, Ico(1), c2, new Vector3(0, 0.45f, 0), Vector3.one * 0.62f, default(Vector3), 1.6f);
                    P(b, Ico(), c1, new Vector3(0, 0.5f, -0.08f), Vector3.one * 0.42f, default(Vector3), 2.2f);
                    P(b, Cone(5), c2, new Vector3(0, 0.62f, 0.08f), new Vector3(0.4f, 0.55f, 0.4f), new Vector3(-20, 0, 0), 1.6f);
                    P(b, Cube, H("#2a0a00"), new Vector3(0.09f, 0.52f, -0.3f), Vector3.one * 0.07f);
                    P(b, Cube, H("#2a0a00"), new Vector3(-0.09f, 0.52f, -0.3f), Vector3.one * 0.07f);
                    break;
                case "jenglot":
                    P(b, Cyl(5), c1, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.4f, 0.18f));
                    P(b, Ico(), c1, new Vector3(0, 0.55f, 0), Vector3.one * 0.26f);
                    P(b, Cone(6), c2, new Vector3(0, 0.05f, 0.08f), new Vector3(0.38f, 0.72f, 0.3f));
                    P(b, Cube, H("#ff4a1a"), new Vector3(0.05f, 0.58f, -0.13f), Vector3.one * 0.04f, default(Vector3), 2f);
                    P(b, Cube, H("#ff4a1a"), new Vector3(-0.05f, 0.58f, -0.13f), Vector3.one * 0.04f, default(Vector3), 2f);
                    P(b, Cone(4), Color.white, new Vector3(0.03f, 0.47f, -0.12f), new Vector3(0.03f, 0.07f, 0.03f), new Vector3(180, 0, 0));
                    P(b, Cone(4), Color.white, new Vector3(-0.03f, 0.47f, -0.12f), new Vector3(0.03f, 0.07f, 0.03f), new Vector3(180, 0, 0));
                    break;
                case "wewe":
                    P(b, Cone(6), c1, new Vector3(0, 0, 0), new Vector3(0.6f, 1.2f, 0.5f));
                    P(b, Ico(), H("#7d6a5a"), new Vector3(0, 1.1f, 0), Vector3.one * 0.3f);
                    P(b, Cube, c2, new Vector3(0, 0.85f, 0.1f), new Vector3(0.38f, 0.75f, 0.14f));
                    P(b, Cyl(5), H("#7d6a5a"), new Vector3(0.28f, 0.75f, 0), new Vector3(0.08f, 0.6f, 0.08f), new Vector3(0, 0, 165));
                    P(b, Cyl(5), H("#7d6a5a"), new Vector3(-0.28f, 0.75f, 0), new Vector3(0.08f, 0.6f, 0.08f), new Vector3(0, 0, -165));
                    P(b, Cube, eye, new Vector3(0.06f, 1.12f, -0.14f), Vector3.one * 0.04f, default(Vector3), 2f);
                    P(b, Cube, eye, new Vector3(-0.06f, 1.12f, -0.14f), Vector3.one * 0.04f, default(Vector3), 2f);
                    break;
                case "buto":
                    P(b, Ico(1), c1, new Vector3(0, 0.6f, 0), new Vector3(0.75f, 0.75f, 0.6f));
                    P(b, Cube, H("#7a2a1a"), new Vector3(0, 0.35f, 0), new Vector3(0.62f, 0.2f, 0.52f));
                    P(b, Ico(1), c1, new Vector3(0, 1.08f, -0.05f), Vector3.one * 0.42f);
                    for (int i = -2; i <= 2; i++)
                        P(b, Cone(4), c2, new Vector3(i * 0.08f, 1.22f, 0), new Vector3(0.07f, 0.18f + (i == 0 ? 0.08f : 0), 0.07f), default(Vector3), 0.5f);
                    P(b, Cone(4), Color.white, new Vector3(0.08f, 0.98f, -0.2f), new Vector3(0.05f, 0.14f, 0.05f));
                    P(b, Cone(4), Color.white, new Vector3(-0.08f, 0.98f, -0.2f), new Vector3(0.05f, 0.14f, 0.05f));
                    P(b, Cube, H("#ffe24a"), new Vector3(0.1f, 1.12f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    P(b, Cube, H("#ffe24a"), new Vector3(-0.1f, 1.12f, -0.2f), Vector3.one * 0.06f, default(Vector3), 2f);
                    P(b, Cyl(5), c1, new Vector3(0.42f, 0.8f, 0), new Vector3(0.2f, 0.55f, 0.2f), new Vector3(0, 0, 155));
                    P(b, Cyl(5), c1, new Vector3(-0.42f, 0.8f, 0), new Vector3(0.2f, 0.55f, 0.2f), new Vector3(0, 0, -155));
                    P(b, Cyl(6), H("#6b4426"), new Vector3(0.62f, 0.3f, -0.1f), new Vector3(0.14f, 0.65f, 0.14f), new Vector3(-20, 0, 0));
                    P(b, Cyl(5), c1, new Vector3(0.18f, 0f, 0), new Vector3(0.2f, 0.3f, 0.2f));
                    P(b, Cyl(5), c1, new Vector3(-0.18f, 0f, 0), new Vector3(0.2f, 0.3f, 0.2f));
                    break;
                case "calon":
                    P(b, Cone(7), c1, new Vector3(0, 0, 0), new Vector3(0.75f, 1.25f, 0.65f));
                    P(b, Ico(1), H("#d8cbb0"), new Vector3(0, 1.08f, 0), Vector3.one * 0.32f);
                    P(b, Cube, c2, new Vector3(0, 0.95f, 0.1f), new Vector3(0.44f, 0.7f, 0.12f));
                    for (int i = -1; i <= 1; i++)
                        P(b, Cone(4), H("#e0b33a"), new Vector3(i * 0.1f, 1.22f, 0), new Vector3(0.08f, 0.22f, 0.08f), default(Vector3), 0.7f);
                    P(b, Cyl(5), H("#3a2a22"), new Vector3(0.36f, 0f, -0.1f), new Vector3(0.05f, 1.4f, 0.05f));
                    P(b, Ico(1), H("#b04aff"), new Vector3(0.36f, 1.45f, -0.1f), Vector3.one * 0.2f, default(Vector3), 2.2f);
                    P(b, Cube, H("#ff2adf"), new Vector3(0.07f, 1.1f, -0.15f), Vector3.one * 0.05f, default(Vector3), 2.5f);
                    P(b, Cube, H("#ff2adf"), new Vector3(-0.07f, 1.1f, -0.15f), Vector3.one * 0.05f, default(Vector3), 2.5f);
                    break;
                default:
                    P(b, Ico(1), c1, new Vector3(0, 0.4f, 0), Vector3.one * 0.6f);
                    break;
            }
            body.localScale = Vector3.one * d.size;
            return root.gameObject;
        }

        // ================================================================ HERO & PRAJURIT
        public static GameObject Hero(HeroDef h, out Transform body)
        {
            var root = new GameObject("Hero_" + h.id).transform;
            body = Empty(root, "Body", Vector3.zero);
            if (HdAssets.Spawn("hero_" + h.id, body, -1f) != null)
            {
                if (!NoGlow) CharGlow.Attach(root, GlowKind.Hero, CharFx.Energy(h.id, h.c2), h.id == "barong" || h.id == "lembuswana" ? 0.62f : 0.46f);
                return root.gameObject;
            }
            var b = body;
            Color skin = H("#c98a5a");
            // kaki
            P(b, Cube, h.c1, new Vector3(0.08f, 0.15f, 0), new Vector3(0.1f, 0.3f, 0.1f));
            P(b, Cube, h.c1, new Vector3(-0.08f, 0.15f, 0), new Vector3(0.1f, 0.3f, 0.1f));
            P(b, Cube, h.c1, new Vector3(0, 0.48f, 0), new Vector3(0.3f, 0.36f, 0.18f));
            P(b, Ico(1), skin, new Vector3(0, 0.78f, 0), Vector3.one * 0.24f);
            if (!string.IsNullOrEmpty(h.look)) HeroModels.Build(h, b, skin);   // hero daerah: penampilan dari kata kunci
            else switch (h.id == "gatotkaca" ? HeroSkill.HantamanBumi : h.id == "srikandi" ? HeroSkill.HujanPanah : HeroSkill.GolokKilat)
            {
                case HeroSkill.HantamanBumi: // Gatotkaca
                    P(b, Cube, h.c2, new Vector3(0, 0.56f, -0.1f), new Vector3(0.32f, 0.12f, 0.04f), default(Vector3), 0.3f);
                    P(b, Cube, H("#c8322a"), new Vector3(0, 0.5f, 0.12f), new Vector3(0.36f, 0.5f, 0.03f), new Vector3(10, 0, 0));
                    P(b, Cone(5), h.c2, new Vector3(0, 0.86f, 0.02f), new Vector3(0.22f, 0.24f, 0.22f), default(Vector3), 0.4f);
                    P(b, Cube, skin, new Vector3(0.2f, 0.5f, 0), new Vector3(0.08f, 0.3f, 0.08f));
                    P(b, Cube, skin, new Vector3(-0.2f, 0.5f, 0), new Vector3(0.08f, 0.3f, 0.08f));
                    P(b, Cube, h.c2, new Vector3(0.2f, 0.42f, 0), new Vector3(0.1f, 0.06f, 0.1f), default(Vector3), 0.3f);
                    P(b, Cube, h.c2, new Vector3(-0.2f, 0.42f, 0), new Vector3(0.1f, 0.06f, 0.1f), default(Vector3), 0.3f);
                    break;
                case HeroSkill.HujanPanah: // Srikandi
                    P(b, Cone(6), h.c1, new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.5f, 0.3f));
                    P(b, Ico(), H("#1a1210"), new Vector3(0, 0.9f, 0.08f), Vector3.one * 0.16f);
                    P(b, Cube, h.c2, new Vector3(0, 0.86f, 0), new Vector3(0.26f, 0.04f, 0.26f), default(Vector3), 0.3f);
                    P(b, Cube, H("#8a5a2a"), new Vector3(0.22f, 0.55f, -0.05f), new Vector3(0.03f, 0.6f, 0.03f), new Vector3(0, 0, 8));
                    P(b, Cube, Color.white, new Vector3(0.2f, 0.55f, -0.05f), new Vector3(0.005f, 0.56f, 0.005f));
                    break;
                default: // Si Pitung
                    P(b, Cyl(7), H("#111111"), new Vector3(0, 0.86f, 0), new Vector3(0.22f, 0.1f, 0.22f));
                    P(b, Cube, h.c2, new Vector3(0, 0.55f, 0), new Vector3(0.34f, 0.08f, 0.2f), new Vector3(0, 0, 30));
                    P(b, Cube, H("#d8dce2"), new Vector3(0.22f, 0.42f, -0.12f), new Vector3(0.03f, 0.05f, 0.34f), new Vector3(20, 0, 0));
                    P(b, Cube, skin, new Vector3(0.2f, 0.5f, 0), new Vector3(0.07f, 0.28f, 0.07f));
                    P(b, Cube, skin, new Vector3(-0.2f, 0.5f, 0), new Vector3(0.07f, 0.28f, 0.07f));
                    break;
            }
            body.localScale = Vector3.one * 1.25f;
            // cincin penanda hero
            P(root, MeshFactory.Ring(0.75f, 24), h.c2, new Vector3(0, 0.02f, 0), new Vector3(0.7f, 1, 0.7f), default(Vector3), 0.8f);
            return root.gameObject;
        }

        public static GameObject Soldier(bool militia, int tier, out Transform body)
        {
            var root = new GameObject(militia ? "Militia" : "Pendekar").transform;
            body = Empty(root, "Body", Vector3.zero);
            string uk = militia ? "milisi" : "pendekar" + Mathf.Clamp(tier, 1, 3);
            if (HdAssets.Spawn("unit_" + uk, body, -0.85f) != null)
            {
                if (!NoGlow) CharGlow.Attach(root, GlowKind.Unit, CharFx.Energy(uk, CharFx.Silver), 0.36f);
                return root.gameObject;
            }
            var b = body;
            Color cloth = militia ? H("#7a5a3a") : H("#1e1e24");
            Color skin = H("#c98a5a");
            P(b, Cube, cloth, new Vector3(0.06f, 0.12f, 0), new Vector3(0.08f, 0.24f, 0.08f));
            P(b, Cube, cloth, new Vector3(-0.06f, 0.12f, 0), new Vector3(0.08f, 0.24f, 0.08f));
            P(b, Cube, cloth, new Vector3(0, 0.38f, 0), new Vector3(0.24f, 0.28f, 0.14f));
            P(b, Ico(), skin, new Vector3(0, 0.6f, 0), Vector3.one * 0.18f);
            if (militia)
            {
                P(b, Cone(8), H("#d8c080"), new Vector3(0, 0.64f, 0), new Vector3(0.4f, 0.14f, 0.4f));
                P(b, Cyl(5), H("#9fb85a"), new Vector3(0.16f, 0f, -0.05f), new Vector3(0.03f, 0.8f, 0.03f));
            }
            else
            {
                Color band = tier >= 4 ? H("#e0b33a") : H("#d8312a");
                P(b, Cube, band, new Vector3(0, 0.64f, 0), new Vector3(0.2f, 0.04f, 0.2f));
                P(b, Cube, band, new Vector3(0, 0.3f, 0), new Vector3(0.26f, 0.05f, 0.16f));
                P(b, Cube, H("#d0d4da"), new Vector3(0.17f, 0.35f, -0.1f), new Vector3(0.025f, 0.04f, 0.26f), new Vector3(15, 0, 0));
            }
            body.localScale = Vector3.one * (1f + Mathf.Min(tier, 5) * 0.04f);
            return root.gameObject;
        }

        // ================================================================ PROYEKTIL
        /// <summary>
        /// Proyektil bergaya pusaka energi: inti menyala (ditangkap bloom) + bagian berputar ("Spin") yang diputar
        /// <see cref="ProjFx.Tick"/>; jejak cahaya & ledakan per jenis juga di ProjFx. Menghadap +Z (arah terbang).
        /// </summary>
        public static GameObject Projectile(string kind)
        {
            var root = new GameObject("Proj_" + kind).transform;
            Transform spin;
            switch (kind)
            {
                case "panah":
                    // panah dibuat besar & bercahaya agar jelas terlihat dari kamera (batang terang + ekor cahaya)
                    P(root, Cube, H("#f3d9a0"), new Vector3(0, 0, -0.06f), new Vector3(0.05f, 0.05f, 0.62f), default(Vector3), 1.2f);
                    P(root, Cone(4), H("#fff2b0"), new Vector3(0, 0, 0.3f), new Vector3(0.12f, 0.2f, 0.12f), new Vector3(90, 0, 0), 3f);
                    P(root, Cube, H("#ff5a32"), new Vector3(0, 0, -0.33f), new Vector3(0.012f, 0.15f, 0.17f), default(Vector3), 1.6f);
                    P(root, Cube, H("#ff5a32"), new Vector3(0, 0, -0.33f), new Vector3(0.15f, 0.012f, 0.17f), default(Vector3), 1.6f);
                    P(root, Ico(1), H("#ffd36a"), new Vector3(0, 0, -0.45f), new Vector3(0.09f, 0.09f, 0.7f), default(Vector3), 2.6f);
                    break;
                case "racun":
                    P(root, Cube, H("#4f7a3a"), new Vector3(0, 0, -0.06f), new Vector3(0.05f, 0.05f, 0.56f), default(Vector3), 1f);
                    P(root, Cone(4), H("#7aff5a"), new Vector3(0, 0, 0.27f), new Vector3(0.12f, 0.2f, 0.12f), new Vector3(90, 0, 0), 3f);
                    P(root, Ico(1), H("#b4ff6a"), new Vector3(0, 0, 0.12f), Vector3.one * 0.1f, default(Vector3), 2.4f);
                    P(root, Cube, H("#3aa84a"), new Vector3(0, 0, -0.3f), new Vector3(0.012f, 0.13f, 0.15f), default(Vector3), 1.4f);
                    P(root, Ico(1), H("#8aff5a"), new Vector3(0, 0, -0.42f), new Vector3(0.09f, 0.09f, 0.65f), default(Vector3), 2.6f);
                    break;
                case "peluru":
                    P(root, Ico(1), H("#2a2a30"), Vector3.zero, Vector3.one * 0.22f);
                    spin = new GameObject("Spin").transform; spin.SetParent(root, false);
                    P(spin, MeshFactory.Ring2(0.8f, 24), H("#ffb54a"), Vector3.zero, Vector3.one * 0.27f, new Vector3(90, 0, 0), 2.2f);
                    P(spin, MeshFactory.Ring2(0.8f, 24), H("#ffb54a"), Vector3.zero, Vector3.one * 0.27f, new Vector3(0, 0, 90), 1.6f);
                    break;
                case "peluru_api":
                    P(root, Ico(1), H("#ffd26a"), Vector3.zero, Vector3.one * 0.15f, default(Vector3), 3f);
                    spin = new GameObject("Spin").transform; spin.SetParent(root, false);
                    P(spin, Ico(0), H("#ff6a1a"), Vector3.zero, Vector3.one * 0.26f, new Vector3(20, 30, 0), 2.2f);
                    P(spin, Ico(0), H("#ff3a10"), new Vector3(0, 0, -0.08f), Vector3.one * 0.2f, new Vector3(50, 10, 30), 2f);
                    break;
                case "sihir":
                    P(root, Ico(1), H("#f0d0ff"), Vector3.zero, Vector3.one * 0.12f, default(Vector3), 3f);
                    P(root, Ico(1), H("#a050ff"), Vector3.zero, Vector3.one * 0.2f, default(Vector3), 1.6f);
                    spin = new GameObject("Spin").transform; spin.SetParent(root, false);
                    P(spin, MeshFactory.Ring2(0.86f, 24), H("#d090ff"), Vector3.zero, Vector3.one * 0.32f, new Vector3(60, 0, 0), 2.4f);
                    P(spin, MeshFactory.Ring2(0.86f, 24), H("#d090ff"), Vector3.zero, Vector3.one * 0.32f, new Vector3(-60, 0, 0), 2.4f);
                    break;
                case "es":
                    spin = new GameObject("Spin").transform; spin.SetParent(root, false);
                    P(spin, Cone(4), H("#dffcff"), new Vector3(0, 0, 0.06f), new Vector3(0.11f, 0.2f, 0.11f), new Vector3(90, 0, 0), 2.2f);
                    P(spin, Cone(4), H("#8ae8ff"), new Vector3(0, 0, -0.06f), new Vector3(0.11f, 0.14f, 0.11f), new Vector3(-90, 0, 0), 1.8f);
                    P(spin, Cone(4), H("#bff4ff"), new Vector3(0.05f, 0, -0.02f), new Vector3(0.05f, 0.1f, 0.05f), new Vector3(0, 0, -70), 2f);
                    break;
                default:
                    P(root, Ico(), Color.white, Vector3.zero, Vector3.one * 0.15f, default(Vector3), 1.5f);
                    break;
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root.gameObject;
        }

        // ================================================================ PROPERTI LINGKUNGAN
        static readonly Dictionary<string, int> hdVariants = new Dictionary<string, int>();

        /// <summary>Jumlah varian model HD "prefix_1", "prefix_2", ... yang tersedia (0 = belum ada).</summary>
        public static int HdVariants(string prefix)
        {
            if (hdVariants.TryGetValue(prefix, out int n)) return n;
            n = 0;
            while (HdAssets.Has(prefix + "_" + (n + 1))) n++;
            hdVariants[prefix] = n;
            return n;
        }

        /// <summary>Pohon & tanaman tinggi yang bisa menutupi pandangan ke menara/jalur.</summary>
        public static bool TallProp(string kind) =>
            kind == "pohon" || kind == "pohon2" || kind == "palem" || kind == "pohon_mati" || kind == "bambu";


        /// <summary>Bangunan & patung yang punya muka: jangan membelakangi kamera.</summary>
        static bool Building(string kind)
        {
            switch (kind)
            {
                case "pohon": case "pohon2": case "palem": case "pohon_mati": case "bambu": case "semak": case "rumput":
                case "batu": case "batu_api": case "karang": case "karst": case "beringin": case "cengkeh": case "gunung": return false;
                default: return true;
            }
        }

        public static GameObject Prop(string kind, System.Random rng) => Prop(kind, rng, false);

        /// <summary>
        /// Properti lingkungan. allowTall = false (area main): pohon diganti semak/rumpun rendah agar tidak menghalangi
        /// pandangan. allowTall = true: pohon dipakai sebagai bingkai di luar batas peta (warna doff, skala/rotasi acak).
        /// </summary>
        public static GameObject Prop(string kind, System.Random rng, bool allowTall)
        {
            bool tree = TallProp(kind) && allowTall;
            if (TallProp(kind) && !allowTall) kind = rng.NextDouble() < 0.75 ? "semak" : "rumput";
            var r = new GameObject("Prop_" + kind).transform;
            float j() => (float)rng.NextDouble();
            float shrink = 1f;
            if (kind == "cengkeh" && HdVariants("prop_pohon") > 0) { kind = "pohon"; shrink = 0.62f; }   // cengkih: pohon rindang kecil
            if (kind == "pura" && HdVariants("prop_candi_bentar") > 0) kind = "candi_bentar";   // gerbang pura memakai candi bentar HD
            int hv = HdVariants("prop_" + kind);
            if (hv > 0)
            {
                // model HD bertekstur (Blender); daun/rumput bergoyang lewat shader angin
                // pohon: rona sedikit lebih gelap & bervariasi (tidak mengilap seperti plastik)
                Color tint = tree ? Color.Lerp(new Color(0.72f, 0.76f, 0.7f), new Color(0.92f, 0.94f, 0.88f), Mathf.Round(j() * 3f) / 3f) : kind == "semak" ? new Color(0.74f, 0.86f, 0.67f) : Color.white;   // semak lebih tenang, siluet unit tetap utama
                HdAssets.SpawnStatic("prop_" + kind + "_" + (1 + rng.Next(hv)), r, tint);
                r.localScale = Vector3.one * (shrink * (tree ? 0.8f + j() * 0.55f : 0.85f + j() * 0.3f));
                // bangunan menghadap kamera (sedikit serong); petak sawah sejajar kisi; tanaman & batu bebas berputar
                float yaw = j();
                if (kind == "padi") { r.localScale = Vector3.one; yaw = Mathf.Floor(yaw * 4f) * 90f; }
                else yaw = Building(kind) ? (yaw - 0.5f) * 64f : yaw * 360f;
                r.localEulerAngles = new Vector3(0, yaw, 0);
                return r.gameObject;
            }
            switch (kind)
            {
                case "pohon":
                    P(r, Cyl(5), H("#6b4426"), Vector3.zero, new Vector3(0.14f, 0.5f, 0.14f));
                    P(r, Ico(), Color.Lerp(H("#3f8f3a"), H("#5aa845"), j()), new Vector3(0, 0.75f, 0), Vector3.one * (0.6f + j() * 0.2f));
                    P(r, Ico(), Color.Lerp(H("#4f9f42"), H("#6ab850"), j()), new Vector3(0.12f, 1.0f, 0.05f), Vector3.one * 0.42f);
                    break;
                case "pohon2":
                    P(r, Cyl(5), H("#5a3a22"), Vector3.zero, new Vector3(0.12f, 0.35f, 0.12f));
                    P(r, Cone(6), H("#2f7a3a"), new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.55f, 0.7f));
                    P(r, Cone(6), H("#3a8a42"), new Vector3(0, 0.55f, 0), new Vector3(0.55f, 0.5f, 0.55f));
                    P(r, Cone(6), H("#4a9a4a"), new Vector3(0, 0.82f, 0), new Vector3(0.38f, 0.45f, 0.38f));
                    break;
                case "padi":
                    for (int i = 0; i < 5; i++)
                        P(r, Cone(4), Color.Lerp(H("#9fcf4a"), H("#d8c84a"), j()), new Vector3(j() * 0.7f - 0.35f, 0, j() * 0.7f - 0.35f), new Vector3(0.12f, 0.3f + j() * 0.15f, 0.12f));
                    break;
                case "rumah":
                    P(r, Cube, H("#7a5a3a"), new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.65f));
                    P(r, Cube, H("#d8c09a"), new Vector3(0, 0.3f, 0), new Vector3(0.7f, 0.4f, 0.55f));
                    P(r, Cube, H("#5a3a22"), new Vector3(0, 0.25f, -0.28f), new Vector3(0.16f, 0.3f, 0.02f));
                    P(r, Cone(4), H("#9a3a2a"), new Vector3(0, 0.5f, 0), new Vector3(1.15f, 0.5f, 0.95f), new Vector3(0, 45, 0));
                    break;
                case "batu":
                    P(r, Ico(), Color.Lerp(H("#8a8680"), H("#a09a90"), j()), new Vector3(0, 0.1f, 0), new Vector3(0.5f + j() * 0.3f, 0.35f, 0.45f + j() * 0.2f), new Vector3(0, j() * 360, 0));
                    if (j() > 0.5f) P(r, Ico(), H("#7a766e"), new Vector3(0.25f, 0.05f, 0.1f), Vector3.one * 0.22f);
                    break;
                case "batu_api":
                    P(r, Ico(), H("#3a3430"), new Vector3(0, 0.12f, 0), new Vector3(0.6f, 0.4f, 0.5f), new Vector3(0, j() * 360, 0));
                    P(r, Ico(), H("#ff5a10"), new Vector3(0.1f, 0.18f, -0.12f), Vector3.one * 0.16f, default(Vector3), 2f);
                    break;
                case "bambu":
                    for (int i = 0; i < 4; i++)
                    {
                        float hgt = 1.1f + j() * 0.8f;
                        var x = new Vector3(j() * 0.5f - 0.25f, 0, j() * 0.5f - 0.25f);
                        P(r, Cyl(6), Color.Lerp(H("#6aa83a"), H("#9cc04a"), j()), x, new Vector3(0.08f, hgt, 0.08f), new Vector3(j() * 8 - 4, 0, j() * 8 - 4));
                        P(r, Cube, H("#5a9a3a"), x + new Vector3(0.06f, hgt * 0.9f, 0), new Vector3(0.22f, 0.02f, 0.06f), new Vector3(0, j() * 360, -20));
                    }
                    break;
                case "semak":
                    P(r, Ico(), Color.Lerp(H("#3f7f3a"), H("#5a9a45"), j()), new Vector3(0, 0.15f, 0), new Vector3(0.55f, 0.38f, 0.5f));
                    P(r, Ico(), H("#4a8a40"), new Vector3(0.2f, 0.12f, 0.1f), Vector3.one * 0.3f);
                    break;
                case "stupa":
                    P(r, Cube, H("#8a847a"), new Vector3(0, 0.08f, 0), new Vector3(0.7f, 0.16f, 0.7f));
                    P(r, Ico(1), H("#9a948a"), new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.45f, 0.5f));
                    P(r, Cone(4), H("#8a847a"), new Vector3(0, 0.5f, 0), new Vector3(0.12f, 0.5f, 0.12f), new Vector3(0, 45, 0));
                    break;
                case "reruntuhan":
                    for (int i = 0; i < 3; i++)
                        P(r, Cube, Color.Lerp(H("#8a847a"), H("#a09a8a"), j()), new Vector3(j() * 0.6f - 0.3f, 0.1f + i * 0.05f, j() * 0.6f - 0.3f), new Vector3(0.3f, 0.2f + j() * 0.3f, 0.25f), new Vector3(0, j() * 90, j() * 15));
                    break;
                case "palem":
                    {
                        Vector3 p = Vector3.zero;
                        float lean = j() * 20 - 10;
                        for (int i = 0; i < 4; i++)
                        {
                            P(r, Cyl(5), H("#9a7a4a"), p, new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0, 0, lean));
                            p += Quaternion.Euler(0, 0, lean) * new Vector3(0, 0.3f, 0);
                        }
                        for (int i = 0; i < 6; i++)
                            P(r, Cube, H("#4a9a3a"), p, new Vector3(0.7f, 0.03f, 0.14f), new Vector3(0, i * 60, -25));
                        P(r, Ico(), H("#6a4a2a"), p + new Vector3(0.05f, -0.05f, 0), Vector3.one * 0.12f);
                        break;
                    }
                case "pura":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 4; i++)
                            P(r, Cube, i % 2 == 0 ? H("#8a5a3a") : H("#a8a090"), new Vector3(s * 0.28f, 0.12f + i * 0.2f, 0), new Vector3(0.35f - i * 0.06f, 0.2f, 0.4f - i * 0.06f));
                        P(r, Cone(4), H("#8a5a3a"), new Vector3(s * 0.28f, 0.9f, 0), new Vector3(0.15f, 0.25f, 0.15f), new Vector3(0, 45, 0));
                    }
                    break;
                case "lentera":
                    P(r, Cyl(5), H("#3a2a22"), Vector3.zero, new Vector3(0.05f, 0.7f, 0.05f));
                    P(r, Cube, H("#ffc04a"), new Vector3(0, 0.75f, 0), Vector3.one * 0.14f, default(Vector3), 2.5f);
                    P(r, Cone(4), H("#3a2a22"), new Vector3(0, 0.82f, 0), new Vector3(0.22f, 0.12f, 0.22f), new Vector3(0, 45, 0));
                    break;
                case "pohon_mati":
                    P(r, Cyl(5), H("#3a2e26"), Vector3.zero, new Vector3(0.14f, 0.9f, 0.14f), new Vector3(j() * 10 - 5, 0, 0));
                    P(r, Cyl(4), H("#3a2e26"), new Vector3(0, 0.6f, 0), new Vector3(0.06f, 0.45f, 0.06f), new Vector3(0, 0, 40));
                    P(r, Cyl(4), H("#3a2e26"), new Vector3(0, 0.45f, 0), new Vector3(0.06f, 0.4f, 0.06f), new Vector3(0, 90, -45));
                    break;
                case "nisan":
                    P(r, Ico(), H("#5a4a3a"), new Vector3(0, 0, 0), new Vector3(0.6f, 0.18f, 0.35f));
                    P(r, Cube, H("#d8d4c8"), new Vector3(-0.2f, 0.18f, 0), new Vector3(0.1f, 0.3f, 0.12f));
                    P(r, Cube, H("#d8d4c8"), new Vector3(0.2f, 0.15f, 0), new Vector3(0.1f, 0.24f, 0.12f));
                    break;
                default:
                    // prop ikonik provinsi (rumah adat, monumen, hewan khas) — lihat Landmarks.cs
                    if (!Landmarks.Build(kind, r, rng))
                        P(r, Ico(), H("#8a8680"), new Vector3(0, 0.1f, 0), new Vector3(0.4f, 0.3f, 0.4f));
                    break;
            }
            float s2 = tree ? 0.8f + j() * 0.55f : 0.85f + j() * 0.35f;
            r.localScale = Vector3.one * s2;
            r.localEulerAngles = new Vector3(0, j() * 360f, 0);
            return r.gameObject;
        }

        public static GameObject Portal()
        {
            // Portal gaib: dua menhir batu tua berukir rune menyala + pusaran cahaya berputar di tengah
            // (PortalVortex). Rune tanah & butir naik ditambahkan Atmos.PortalGlow.
            var r = new GameObject("Portal").transform;
            Color stone = H("#3a3442"), stone2 = H("#2c2734"), rune = H("#b06aff");
            for (int s = -1; s <= 1; s += 2)
            {
                P(r, Ico(), stone, new Vector3(0.72f * s, 0.5f, 0), new Vector3(0.3f, 1.05f, 0.28f), new Vector3(0, 0, -6 * s));
                P(r, Ico(), stone2, new Vector3(0.78f * s, 0.12f, 0.05f), new Vector3(0.36f, 0.26f, 0.34f));
                for (int k = 0; k < 3; k++)   // rune bercahaya di muka menhir
                    P(r, Cube, rune, new Vector3(0.7f * s, 0.32f + k * 0.22f, -0.14f), new Vector3(0.1f - k * 0.02f, 0.035f, 0.02f), new Vector3(0, 0, 18 * s * (k % 2 == 0 ? 1 : -1)), 2.4f);
            }
            var vx = new GameObject("Pusaran").transform;
            vx.SetParent(r, false);
            vx.localPosition = new Vector3(0, 0.78f, 0);
            vx.gameObject.AddComponent<PortalVortex>().size = 1.35f;
            return r.gameObject;
        }

        public static GameObject VillageGate()
        {
            var r = new GameObject("Gerbang").transform;
            if (HdAssets.SpawnStatic("prop_gerbang_1", r, Color.white) != null) { r.localScale = Vector3.one * 1.12f; return r.gameObject; }
            P(r, Cube, H("#7a5232"), new Vector3(-0.5f, 0.55f, 0), new Vector3(0.14f, 1.1f, 0.14f));
            P(r, Cube, H("#7a5232"), new Vector3(0.5f, 0.55f, 0), new Vector3(0.14f, 1.1f, 0.14f));
            P(r, Cone(4), H("#a83a2a"), new Vector3(0, 1.05f, 0), new Vector3(1.6f, 0.4f, 0.5f), new Vector3(0, 45, 0));
            P(r, Cube, H("#e0c070"), new Vector3(0, 0.95f, -0.08f), new Vector3(0.6f, 0.16f, 0.02f), default(Vector3), 0.3f);
            return r.gameObject;
        }

        /// <summary>Ganti material bercahaya di bawah t dengan versi lebih redup (di bawah ambang bloom).</summary>
        static void DimGlow(Transform t, float glow)
        {
            foreach (var rd in t.GetComponentsInChildren<Renderer>())
            {
                var ms = rd.sharedMaterials;
                bool ch = false;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] != null && ms[i].IsKeywordEnabled("_EMISSION"))
                    {
                        Color c = ms[i].HasProperty("_BaseColor") ? ms[i].GetColor("_BaseColor") : ms[i].color;
                        ms[i] = Mat.Get(c * 0.85f, glow);
                        ch = true;
                    }
                if (ch) rd.sharedMaterials = ms;
            }
        }

        public static GameObject BuildSpot()
        {
            // Pondasi batu yang ditinggikan di atas rumput, dengan bingkai emas + tanda "+"
            // supaya jelas: "di sini menara bisa dibangun" dan jelas terpisah dari jalur.
            var r = new GameObject("BuildSpot").transform;
            if (HdAssets.SpawnStatic("prop_pondasi_1", r, Color.white) != null) { DimGlow(r, 0.25f); return r.gameObject; }
            P(r, Cyl(8), H("#4e463d"), Vector3.zero, new Vector3(0.8f, 0.1f, 0.8f), new Vector3(0, 22.5f, 0));
            P(r, Cyl(8), H("#7d7263"), new Vector3(0, 0.1f, 0), new Vector3(0.74f, 0.06f, 0.74f), new Vector3(0, 22.5f, 0));
            P(r, Cyl(8), H("#cdbf9f"), new Vector3(0, 0.16f, 0), new Vector3(0.62f, 0.025f, 0.62f), new Vector3(0, 22.5f, 0));
            P(r, MeshFactory.Ring(0.82f, 32), H("#e8c050"), new Vector3(0, 0.19f, 0), new Vector3(0.6f, 1f, 0.6f), default(Vector3), 0.4f);
            P(r, Cube, H("#e8c050"), new Vector3(0, 0.19f, 0), new Vector3(0.2f, 0.012f, 0.05f), default(Vector3), 0.4f);
            P(r, Cube, H("#e8c050"), new Vector3(0, 0.19f, 0), new Vector3(0.05f, 0.012f, 0.2f), default(Vector3), 0.4f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                P(r, Cube, H("#5a4632"), new Vector3(Mathf.Cos(a) * 0.35f, 0.16f, Mathf.Sin(a) * 0.35f), new Vector3(0.07f, 0.16f, 0.07f));
            }
            return r.gameObject;
        }
    }
}
