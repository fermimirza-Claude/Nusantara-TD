using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    public class BuildSpot
    {
        public Vector2Int tile;
        public Vector3 pos;
        public Tower tower;
        public Transform marker;
        public bool dynamic;   // dibuat pemain (bangun bebas), bukan titik saran bawaan peta
    }

    /// <summary>Membangun peta dari StageDef: tanah low-poly, jalur, air, titik bangun, dan dekorasi.</summary>
    public class Level
    {
        /// <summary>Kawah Malam Satu Suro (tanpa rumput). Endless wilayah & tantangan mingguan memakai alam daerahnya.</summary>
        bool Suro => def.endless && def.chapterIndex < 0;
        public const int Grass = 0, Path = 1, Water = 2, Spot = 3, Prop = 4;

        /// <summary>Mode grafis rendah: dekorasi di luar peta dikurangi.</summary>
        public static bool LowDetail;
        public static float Density = 1f;   // kepadatan rumput & dekorasi luar (grafis Sedang < 1)

        public StageDef def;
        public int w, h;
        public int[,] grid;
        public readonly List<List<Vector3>> paths = new List<List<Vector3>>();
        readonly List<float[]> cum = new List<float[]>();
        readonly List<Vector3[]> pathDirections = new List<Vector3[]>();
        public readonly List<BuildSpot> spots = new List<BuildSpot>();
        readonly Dictionary<Vector2Int, Transform> propAt = new Dictionary<Vector2Int, Transform>();
        BuildSpot preview;   // penanda sementara saat memilih petak kosong
        public Transform root;
        LevelResources resources;

        public Vector3 TileToWorld(int x, int z) => new Vector3(x - (w - 1) * 0.5f, 0f, z - (h - 1) * 0.5f);
        public Vector3 TileToWorld(Vector2Int t) => TileToWorld(t.x, t.y);
        public Vector2Int WorldToTile(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x + (w - 1) * 0.5f), Mathf.RoundToInt(p.z + (h - 1) * 0.5f));
        public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < w && z < h;
        public float HalfW => w * 0.5f;
        public float HalfH => h * 0.5f;

        public Level(StageDef d, Transform parent)
        {
            def = d; w = d.w; h = d.h;
            grid = new int[w, h];
            root = new GameObject("Level_" + d.name).transform;
            root.SetParent(parent, false);
            resources = root.gameObject.AddComponent<LevelResources>();
            var rng = new System.Random(d.seed);

            foreach (var r in d.water)
                for (int x = r.xMin; x < r.xMax; x++)
                    for (int z = r.yMin; z < r.yMax; z++)
                        if (InBounds(x, z)) grid[x, z] = Water;

            // jalur
            foreach (var wp in d.paths)
            {
                var list = new List<Vector3>();
                for (int i = 0; i < wp.Length; i++)
                {
                    list.Add(TileToWorld(wp[i]));
                    if (i == 0) continue;
                    Vector2Int a = wp[i - 1], b = wp[i];
                    int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
                    for (int s = 0; s <= steps; s++)
                    {
                        int x = a.x + (int)Mathf.Sign(b.x - a.x) * Mathf.Min(s, Mathf.Abs(b.x - a.x));
                        int z = a.y + (int)Mathf.Sign(b.y - a.y) * Mathf.Min(s, Mathf.Abs(b.y - a.y));
                        if (InBounds(x, z)) grid[x, z] = Path;
                    }
                }
                // perpanjang titik awal & akhir keluar peta agar musuh muncul dari luar layar
                Vector3 d0 = (list[0] - list[1]).normalized;
                list[0] += d0 * 1.5f;
                Vector3 d1 = (list[list.Count - 1] - list[list.Count - 2]).normalized;
                list[list.Count - 1] += d1 * 1.0f;
                paths.Add(list);
                var c = new float[list.Count];
                var dirs = new Vector3[list.Count];
                for (int i = 1; i < list.Count; i++)
                {
                    c[i] = c[i - 1] + Vector3.Distance(list[i - 1], list[i]);
                    dirs[i] = (list[i] - list[i - 1]).normalized;
                }
                cum.Add(c);
                pathDirections.Add(dirs);
            }

            PickBuildSpots(rng);
            BuildGround(rng);
            BuildProps(rng);
            BuildGrass(rng);
            BuildGates();
            // Semua isi level diam: gabungkan per material agar draw call turun drastis (ratusan -> puluhan).
            StaticBatchingUtility.Combine(root.gameObject);
            // setelah batching (benda bergerak/berputar tidak boleh ikut digabung): air, awan, pendar portal
            Atmos.Decorate(this, d, root, painted);
            foreach (var pg in portals) { var pr = new GameObject("PortalFx").transform; pr.SetParent(root, false); pr.position = pg.position; Atmos.PortalGlow(pr); }
            // suasana: daun gugur, debu cahaya / kunang-kunang, kabut tipis (grafis Tinggi)
            if (painted) Particles.Ambient(root, Atmos.Variant(def), HalfW, HalfH, ChapterBiomeManager.For(def)?.ambient);
        }

        // --------------------------------------------------------------- jalur
        public float PathLength(int p) { var c = cum[p]; return c[c.Length - 1]; }

        public Vector3 PathPoint(int p, float d, out Vector3 dir)
        {
            var list = paths[p]; var c = cum[p]; var dirs = pathDirections[p];
            if (d <= 0f) { dir = dirs[1]; return list[0] + dir * d; }
            int last = c.Length - 1;
            if (!(d <= c[last])) { dir = dirs[last]; return list[last]; }
            // Lower bound: tetap pilih segmen pertama pada jarak tepat di tikungan.
            int lo = 1, hi = last;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (d <= c[mid]) hi = mid;
                else lo = mid + 1;
            }
            float seg = c[lo] - c[lo - 1];
            float t = seg > 0 ? (d - c[lo - 1]) / seg : 0f;
            dir = dirs[lo];
            return Vector3.Lerp(list[lo - 1], list[lo], t);
        }

        public Vector3 ClosestPathPoint(Vector3 p, out float distance)
        {
            float best = float.MaxValue; Vector3 bp = p;
            foreach (var list in paths)
                for (int i = 1; i < list.Count; i++)
                {
                    Vector3 a = list[i - 1], b = list[i];
                    Vector3 ab = b - a;
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                    Vector3 q = a + ab * t;
                    float dd = (q - p).sqrMagnitude;
                    if (dd < best) { best = dd; bp = q; }
                }
            distance = Mathf.Sqrt(best);
            return bp;
        }

        public bool Walkable(Vector3 p)
        {
            var t = WorldToTile(p);
            if (!InBounds(t.x, t.y)) return false;
            return grid[t.x, t.y] != Water;
        }

        public Vector3 ClampToMap(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -HalfW + 0.3f, HalfW - 0.3f);
            p.z = Mathf.Clamp(p.z, -HalfH + 0.3f, HalfH - 0.3f);
            p.y = 0;
            return p;
        }

        // --------------------------------------------------------------- titik bangun
        void PickBuildSpots(System.Random rng)
        {
            var cands = new List<KeyValuePair<Vector2Int, float>>();
            for (int x = 0; x < w; x++)
                for (int z = 0; z < h; z++)
                {
                    if (grid[x, z] != Grass) continue;
                    if (x == 0 || z == 0 || x == w - 1 || z == h - 1) continue;
                    bool adj = false; float cover = 0;
                    for (int dx = -3; dx <= 3; dx++)
                        for (int dz = -3; dz <= 3; dz++)
                        {
                            int nx = x + dx, nz = z + dz;
                            if (!InBounds(nx, nz) || grid[nx, nz] != Path) continue;
                            int cheb = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                            if (cheb == 1) adj = true;
                            float dist = Mathf.Sqrt(dx * dx + dz * dz);
                            if (dist <= 3f) cover += 1f;
                        }
                    if (!adj) continue;
                    cands.Add(new KeyValuePair<Vector2Int, float>(new Vector2Int(x, z), cover + (float)rng.NextDouble() * 3f));
                }
            cands.Sort((a, b) => b.Value.CompareTo(a.Value));
            foreach (var c in cands)
            {
                if (spots.Count >= def.spotCount) break;
                bool ok = true;
                foreach (var s in spots)
                    if (Mathf.Max(Mathf.Abs(s.tile.x - c.Key.x), Mathf.Abs(s.tile.y - c.Key.y)) < 2) { ok = false; break; }
                if (!ok) continue;
                var sp = new BuildSpot { tile = c.Key, pos = TileToWorld(c.Key) };
                grid[c.Key.x, c.Key.y] = Spot;
                sp.marker = Models.BuildSpot().transform;
                sp.marker.SetParent(root, false);
                sp.marker.position = sp.pos;
                spots.Add(sp);
            }
        }

        // --------------------------------------------------------------- bangun bebas
        /// <summary>Petak bisa ditempati menara: di dalam peta, bukan jalan/air, dan belum ada menara (selain <paramref name="ignore"/>).</summary>
        public bool CanBuild(Vector2Int t, Tower ignore = null)
        {
            if (!InBounds(t.x, t.y)) return false;
            int g = grid[t.x, t.y];
            if (g == Path || g == Water) return false;
            foreach (var s in spots)
                if (s.tile == t && s.tower != null && s.tower != ignore) return false;
            return true;
        }

        /// <summary>Titik bangun di petak: titik saran bawaan bila ada, selain itu penanda sementara (Commit saat dibangun).</summary>
        public BuildSpot SpotFor(Vector2Int t)
        {
            foreach (var s in spots) if (s.tile == t) return s;
            if (preview == null)
            {
                preview = new BuildSpot { dynamic = true };
                preview.marker = Models.BuildSpot().transform;
                preview.marker.SetParent(root, false);
            }
            preview.tile = t;
            preview.pos = TileToWorld(t);
            preview.marker.position = preview.pos;
            return preview;
        }

        public bool IsPreview(BuildSpot s) => s != null && s == preview;

        public void ShowPreview(bool on)
        {
            if (preview != null && preview.marker.gameObject.activeSelf != on) preview.marker.gameObject.SetActive(on);
        }

        /// <summary>Jadikan penanda sementara titik bangun tetap; dekorasi di petak itu disingkirkan.</summary>
        public BuildSpot Commit(BuildSpot s)
        {
            if (!IsPreview(s)) return s;
            var n = new BuildSpot { tile = s.tile, pos = s.pos, dynamic = true };
            n.marker = Models.BuildSpot().transform;
            n.marker.SetParent(root, false);
            n.marker.position = n.pos;
            spots.Add(n);
            if (propAt.TryGetValue(n.tile, out var p) && p != null) p.gameObject.SetActive(false);
            ShowPreview(false);
            return n;
        }

        /// <summary>Hapus titik bangun buatan pemain yang sudah kosong (setelah dijual/dipindah).</summary>
        public void Release(BuildSpot s)
        {
            if (s.tower != null) return;
            if (!s.dynamic) { s.marker.gameObject.SetActive(true); return; }
            spots.Remove(s);
            if (s.marker != null) Object.Destroy(s.marker.gameObject);
        }

        // --------------------------------------------------------------- tanah
        /// <summary>True bila tanah memakai tekstur lukisan (GroundPainter); props & panah lalu berpijak di y = 0.</summary>
        public bool painted;

        /// <summary>
        /// Tanah bioma (shader NusantaraTD/Ground): satu bidang besar bertekstur berulang + normal map, dicampur
        /// masker jalur/air peta ini. False bila shader/tekstur tidak tersedia (lalu pakai lukisan CPU).
        /// </summary>
        bool BuildBiomeGround(List<Vector2[]> segs)
        {
            Texture2D mask;
            try { mask = GroundPainter.PaintMask(w, h, segs, def.water, def.seed); }
            catch (System.Exception e) { Debug.LogWarning("[NusantaraTD] Gagal membuat masker tanah: " + e.Message); return false; }
            float m = GroundPainter.Margin;
            var rect = new Rect(-HalfW - m, -HalfH - m, w + 2 * m, h + 2 * m);
            var mat = ChapterBiomeManager.GroundMaterial(def, mask, rect);
            if (mat == null) { Object.Destroy(mask); return false; }
            float R = Mathf.Max(w, h) + 40f;
            resources.Own(mask); resources.Own(mat);
            var mesh = resources.Own(new Mesh { name = "BiomeGround" });
            mesh.vertices = new[] { new Vector3(-R, 0, -R), new Vector3(R, 0, -R), new Vector3(R, 0, R), new Vector3(-R, 0, R) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            var go = new GameObject("BiomeGround");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.receiveShadows = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        bool BuildPaintedGround()
        {
            var segs = new List<Vector2[]>();
            foreach (var wp in def.paths)
                for (int i = 1; i < wp.Length; i++)
                    segs.Add(new[] { new Vector2(wp[i - 1].x, wp[i - 1].y), new Vector2(wp[i].x, wp[i].y) });
            if (BuildBiomeGround(segs)) return true;
            Texture2D tex;
            try { tex = GroundPainter.Paint(w, h, segs, def.water, def.theme, GroundPainter.SetFor(def.chapterIndex), def.seed); }
            catch (System.Exception e) { Debug.LogWarning("[NusantaraTD] Gagal melukis tanah: " + e.Message); tex = null; }
            if (tex == null) return false;
            float m = GroundPainter.Margin;
            float x0 = -HalfW - m, x1 = HalfW + m, z0 = -HalfH - m, z1 = HalfH + m;
            resources.Own(tex);
            var mesh = resources.Own(new Mesh { name = "PaintedGround" });
            mesh.vertices = new[] { new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            var go = new GameObject("PaintedGround");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var mat = resources.Own(Mat.Unique(Color.white));
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            r.sharedMaterial = mat;
            r.receiveShadows = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // tanah luar bertekstur (diulang) sejauh kamera bisa melihat, sedikit di bawah lukisan
            var otex = GroundPainter.PaintOuter(def.theme, GroundPainter.SetFor(def.chapterIndex));
            if (otex != null)
            {
                float R = Mathf.Max(w, h) + 40f, span = GroundPainter.OuterSpan;
                // UV mengikuti koordinat petak lukisan (petak 0 = -HalfW + 0.5) agar pola menyambung di tepi
                float ox = -HalfW, oz = -HalfH;
                resources.Own(otex);
                var om = resources.Own(new Mesh { name = "OuterGround" });
                var ov = new[] { new Vector3(-R, -0.015f, -R), new Vector3(R, -0.015f, -R), new Vector3(R, -0.015f, R), new Vector3(-R, -0.015f, R) };
                om.vertices = ov;
                var ouv = new Vector2[4];
                for (int i = 0; i < 4; i++) ouv[i] = new Vector2((ov[i].x - ox + m) / span, (ov[i].z - oz + m) / span);
                om.uv = ouv;
                om.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                om.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                om.RecalculateBounds();
                var og = new GameObject("OuterGround");
                og.transform.SetParent(root, false);
                og.AddComponent<MeshFilter>().sharedMesh = om;
                var orr = og.AddComponent<MeshRenderer>();
                var omat = resources.Own(Mat.Unique(Color.white));
                omat.mainTexture = otex;
                if (omat.HasProperty("_BaseMap")) omat.SetTexture("_BaseMap", otex);
                orr.sharedMaterial = omat;
                orr.receiveShadows = true;
                orr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // tepi luar (di balik lukisan) agar tidak ada celah ke langit
            var outer = new MeshFactory.Builder();
            outer.Box(new Vector3(0, -0.26f, 0), new Vector3(w + 80f, 0.5f, h + 80f));
            Color oc = Color.Lerp(def.theme.grassB, def.theme.earth, 0.35f) * 0.82f; oc.a = 1f;
            AddMesh(outer, oc, 0f, "Outer");
            return true;
        }

        void BuildGround(System.Random rng)
        {
            var th = def.theme;
            painted = !LowDetail && BuildPaintedGround();
            if (painted) { BuildSurroundings(rng); return; }   // tanpa panah: jalur terbaca dari kontras & tepi kerikil
            var gA = new MeshFactory.Builder();
            var gB = new MeshFactory.Builder();
            var pth = new MeshFactory.Builder();
            var pthE = new MeshFactory.Builder();
            var curb = new MeshFactory.Builder();
            var wat = new MeshFactory.Builder();
            // Jalur = parit tanah gelap yang sedikit cekung, dibatasi batu di tepinya,
            // supaya jelas berbeda dari rumput tempat slot menara.
            const float inner = 0.8f, lip = (1f - inner) * 0.5f;
            for (int x = 0; x < w; x++)
                for (int z = 0; z < h; z++)
                {
                    Vector3 c = TileToWorld(x, z);
                    int g = grid[x, z];
                    if (g == Path)
                    {
                        // batu tepi (seluruh petak), lalu tanah jalur di atasnya
                        curb.Box(c + new Vector3(0, -0.25f, 0), new Vector3(1f, 0.5f, 1f));
                        var b = ((x * 3 + z * 5) % 4 == 0) ? pthE : pth;
                        b.Box(c + new Vector3(0, -0.29f, 0), new Vector3(inner, 0.5f, inner));
                        // sambungan ke petak jalur tetangga agar parit menerus tanpa batu melintang
                        if (IsPath(x + 1, z)) b.Box(c + new Vector3(0.5f - lip * 0.5f, -0.29f, 0), new Vector3(lip + 0.002f, 0.5f, inner));
                        if (IsPath(x - 1, z)) b.Box(c + new Vector3(-0.5f + lip * 0.5f, -0.29f, 0), new Vector3(lip + 0.002f, 0.5f, inner));
                        if (IsPath(x, z + 1)) b.Box(c + new Vector3(0, -0.29f, 0.5f - lip * 0.5f), new Vector3(inner, 0.5f, lip + 0.002f));
                        if (IsPath(x, z - 1)) b.Box(c + new Vector3(0, -0.29f, -0.5f + lip * 0.5f), new Vector3(inner, 0.5f, lip + 0.002f));
                    }
                    else if (g == Water)
                    {
                        wat.Box(c + new Vector3(0, -0.45f, 0), new Vector3(1f, 0.5f, 1f));
                    }
                    else
                    {
                        float top = (float)rng.NextDouble() * 0.05f;
                        var b = ((x * 7 + z * 13 + rng.Next(3)) % 3 == 0) ? gB : gA;
                        b.Box(c + new Vector3(0, -0.25f + top, 0), new Vector3(1f, 0.5f, 1f));
                    }
                }
            AddMesh(gA, th.grassA, 0f, "GrassA");
            AddMesh(gB, th.grassB, 0f, "GrassB");
            // tanah jalur digelapkan & dibuat lebih jenuh agar kontras dengan rumput di bawah cahaya terang
            Color dirt = Color.Lerp(th.path, th.pathEdge, 0.55f) * 0.82f; dirt.a = 1f;
            Color dirtB = dirt * 0.92f; dirtB.a = 1f;
            Color stone = Color.Lerp(new Color(0.62f, 0.6f, 0.56f), th.pathEdge, 0.25f);
            AddMesh(curb, stone, 0f, "PathCurb");
            AddMesh(pth, dirt, 0f, "Path");
            AddMesh(pthE, dirtB, 0f, "PathB");
            AddMesh(wat, th.water, th.waterGlow, "Water");

            // dasar tanah & sekeliling peta
            var earth = new MeshFactory.Builder();
            earth.Box(new Vector3(0, -0.9f, 0), new Vector3(w + 0.2f, 0.8f, h + 0.2f));
            AddMesh(earth, th.earth, 0f, "Earth");
            var outer = new MeshFactory.Builder();
            outer.Box(new Vector3(0, -0.85f, 0), new Vector3(w + 60f, 0.5f, h + 60f));
            AddMesh(outer, Color.Lerp(th.grassB, th.earth, 0.45f), 0f, "Outer");

            BuildSurroundings(rng);
        }

        void BuildSurroundings(System.Random rng)
        {
            var th = def.theme;
            float baseY = painted ? 0f : -0.6f;
            // landmark ikonik provinsi di sekeliling peta (lebih besar, jelas terlihat dari kamera)
            var iconic = th.iconic ?? new string[0];
            int landmarks = iconic.Length == 0 ? 0 : (LowDetail ? 3 : 6);
            for (int i = 0; i < landmarks; i++)
            {
                float ang = (i + 0.3f + (float)rng.NextDouble() * 0.4f) / landmarks * Mathf.PI * 2f;
                float x = Mathf.Cos(ang) * (HalfW + 2.5f + (float)rng.NextDouble() * 3f);
                float z = Mathf.Sin(ang) * (HalfH + 2.2f + (float)rng.NextDouble() * 2f);
                string landmarkKind = iconic[i % iconic.Length];
                float margin = landmarkKind == "gunung" ? 4.2f : 2.2f;
                // Elips penempatan dapat jatuh di DALAM peta rectangular; dorong ke luar area.
                if (Mathf.Abs(x) < HalfW + margin && Mathf.Abs(z) < HalfH + margin)
                {
                    if (Mathf.Abs(x) / HalfW > Mathf.Abs(z) / HalfH)
                        x = Mathf.Sign(x) * (HalfW + margin);
                    else z = Mathf.Sign(z) * (HalfH + margin);
                }
                // Jangan letakkan gunung di depan kamera atau landmark di pintu jalur.
                if (landmarkKind == "gunung" && z < -HalfH)
                    x = Mathf.Sign(x) * Mathf.Max(Mathf.Abs(x), HalfW + margin);
                ClosestPathPoint(new Vector3(x, 0f, z), out float pathClearance);
                if (pathClearance < margin) continue;
                var p = Models.Prop(landmarkKind, rng).transform;
                p.SetParent(root, false);
                p.position = new Vector3(x, baseY, z);
                p.localScale *= 1.7f;
                Atmos.Blob(p, 0.85f, 0.5f);   // AO: bangunan menapak tanah
            }

            // dekorasi di luar peta (lebih rimbun bila tanah dilukis: hutan mengelilingi medan seperti TD modern)
            // Bingkai alami: rumpun pohon berkelompok di sisi kiri, kanan & belakang peta (tidak di sisi depan kamera,
            // agar tidak menutupi jalur); sisi depan hanya semak & batu rendah.
            int outerProps = LowDetail ? 30 : Mathf.RoundToInt((painted ? 220 : 70) * Mathf.Lerp(0.6f, 1f, Density));
            string[] trees = System.Array.FindAll(th.props, Models.TallProp);
            if (trees.Length == 0) trees = new[] { "pohon", "pohon2" };
            int placed = 0;
            while (placed < outerProps)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float reach = painted ? 12f : 6f;
                float cx = Mathf.Cos(ang) * (HalfW + 1.8f + (float)rng.NextDouble() * reach);
                float cz = Mathf.Sin(ang) * (HalfH + 1.8f + (float)rng.NextDouble() * reach * 0.85f);
                bool front = cz < -HalfH + 1f;                    // sisi dekat kamera
                int n = front ? 1 : 3 + rng.Next(4);              // rumpun 3-6 pohon
                for (int k = 0; k < n && placed < outerProps; k++, placed++)
                {
                    float ox = ((float)rng.NextDouble() - 0.5f) * 2.4f, oz = ((float)rng.NextDouble() - 0.5f) * 2.4f;
                    float x = cx + ox, z = cz + oz;
                    if (Mathf.Abs(x) < HalfW + 1.2f && Mathf.Abs(z) < HalfH + 1.2f) continue;   // jangan masuk area main
                    string kind = front ? th.props[rng.Next(th.props.Length)]
                                        : (rng.NextDouble() < 0.7 ? trees[rng.Next(trees.Length)] : th.props[rng.Next(th.props.Length)]);
                    if (Suro && front && Models.TallProp(kind)) kind = "batu_api";
                    var p = Models.Prop(kind, rng, !front).transform;
                    p.SetParent(root, false);
                    p.position = new Vector3(x, baseY, z);
                    p.localScale *= 1.3f;
                }
            }
        }

        bool IsPath(int x, int z) => InBounds(x, z) && grid[x, z] == Path;

        /// <summary>
        /// Tanaman kecil & detail tanah: rumput berkelompok mengikuti noise (padang lebat <-> sela lapang), petak bunga
        /// liar satu warna per rumpun, dan kerikil di bibir jalur. Semuanya rendah (di bawah lutut hero) sehingga tidak
        /// menutupi musuh, tanpa bayangan, dan ikut static batching. Hanya pada tanah lukisan & grafis Tinggi.
        /// </summary>
        void BuildGrass(System.Random rng)
        {
            if (!painted || LowDetail) return;
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Put(string key, int n, float x, float z, float s, Color c)
            {
                var t = new GameObject(key).transform;
                t.SetParent(root, false);
                var hdg = HdAssets.SpawnStatic(key + "_" + (1 + n), t, c);
                if (hdg != null)
                    foreach (var rr in hdg.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.position = new Vector3(x, 0f, z);
                t.localEulerAngles = new Vector3(0, R(0, 360f), 0);
                t.localScale = Vector3.one * s;
            }
            // kerikil di sisi jalur (juga di kawah)
            int nk = Models.HdVariants("prop_kerikil");
            if (nk > 0)
                for (int x = 0; x < w; x++)
                    for (int z = 0; z < h; z++)
                    {
                        if (grid[x, z] != Path) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            int dx = k == 0 ? 1 : k == 1 ? -1 : 0, dz = k == 2 ? 1 : k == 3 ? -1 : 0;
                            if (IsPath(x + dx, z + dz) || rng.NextDouble() > 0.3 * Density) continue;
                            var c = TileToWorld(x, z);
                            float al = R(-0.4f, 0.4f), o = R(0.56f, 0.68f);
                            Put("prop_kerikil", rng.Next(nk), c.x + dx * o + dz * al, c.z + dz * o + dx * al, R(0.6f, 1.05f), Suro ? new Color(0.4f, 0.36f, 0.38f) : Color.white);
                        }
                    }
            if (Suro) return;   // kawah panas: tidak ada rumput hidup
            int nv = Models.HdVariants("prop_rumput"), nf = Models.HdVariants("prop_bunga");
            if (nv == 0) return;
            var biome = ChapterBiomeManager.For(def);
            bool lush = biome != null && biome.groundTex == "tex_ground_grass_lush";
            Color g = Color.Lerp(def.theme.grassA, def.theme.grassB, 0.4f);
            if (lush) g = new Color(0.42f * biome.groundTint.r, 0.60f * biome.groundTint.g, 0.26f * biome.groundTint.b);   // rata-rata tekstur rumput, sedikit lebih terang
            // tekstur rumput dibake dari hijau muda (~0.62, 0.81, 0.48): rasio -> warna rumput bioma
            var tint = new Color(Mathf.Clamp(g.r / 0.62f * 1.12f, 0.3f, 1.6f), Mathf.Clamp(g.g / 0.81f * 1.12f, 0.3f, 1.6f), Mathf.Clamp(g.b / 0.48f * 1.12f, 0.3f, 1.6f));
            float ox = def.seed * 0.173f, oz = def.seed * 0.091f;
            float Field(float x, float z) => Mathf.PerlinNoise(x * 0.24f + ox + 40f, z * 0.24f + oz + 40f);
            float Bloom(float x, float z) => Mathf.PerlinNoise(x * 0.31f + ox + 90f, z * 0.31f + oz + 70f);
            void Tile(float x, float z, float scale)
            {
                float f = Field(x, z), fl = Bloom(x, z);
                int n = f > 0.62f ? 2 : f > 0.47f ? 1 : rng.NextDouble() < 0.12 ? 1 : 0;
                for (int i = 0; i < n; i++)
                    if (rng.NextDouble() < Density) Put("prop_rumput", rng.Next(Mathf.Min(nv, 2)), x + R(-0.38f, 0.38f), z + R(-0.38f, 0.38f), scale * R(0.75f, 1.2f) * (0.8f + 0.35f * f), tint);
                if (nf > 0 && lush && fl > 0.6f && rng.NextDouble() < 0.6 * Density)
                {
                    int col = Mathf.Clamp((int)(Mathf.PerlinNoise(x * 0.09f + ox, z * 0.09f + oz) * 4.2f - 0.6f), 0, nf - 1);   // satu warna per petak bunga
                    Put("prop_bunga", col, x + R(-0.3f, 0.3f), z + R(-0.3f, 0.3f), scale * R(0.8f, 1.15f), Color.white);
                }
            }
            for (int x = 0; x < w; x++)
                for (int z = 0; z < h; z++)
                    if (grid[x, z] == Grass || grid[x, z] == Prop) { var p = TileToWorld(x, z); Tile(p.x, p.z, 1f); }
            // sekeliling peta (yang terlihat saat kamera digeser)
            int outer = Mathf.RoundToInt((w + h) * 5f * Density);
            for (int i = 0; i < outer; i++)
            {
                float ang = R(0, Mathf.PI * 2f);
                float x = Mathf.Cos(ang) * (HalfW + R(0.6f, 8.6f)), z = Mathf.Sin(ang) * (HalfH + R(0.6f, 6.6f));
                if (Mathf.Abs(x) < HalfW && Mathf.Abs(z) < HalfH) continue;
                Tile(x, z, 1.2f);
            }
        }

        /// <summary>Panah samar di lantai jalur yang menunjukkan arah musuh berjalan (dari portal ke gerbang desa).</summary>
        void BuildFlowArrows(Color dirt)
        {
            var b = new MeshFactory.Builder();
            var done = new List<Vector3>();
            for (int p = 0; p < paths.Count; p++)
            {
                float len = PathLength(p);
                for (float d = 2.6f; d < len - 1.6f; d += 3.6f)   // lebih jarang: jalur kini terbaca dari tepinya
                {
                    Vector3 c = PathPoint(p, d, out Vector3 dir);
                    if (Mathf.Abs(c.x) > HalfW - 0.5f || Mathf.Abs(c.z) > HalfH - 0.5f) continue;
                    bool dup = false;
                    foreach (var q in done) if ((q - c).sqrMagnitude < 1.2f) { dup = true; break; }
                    if (dup) continue;
                    done.Add(c);
                    c.y = painted ? 0.012f : -0.035f;
                    Vector3 f = new Vector3(dir.x, 0, dir.z).normalized, s = new Vector3(f.z, 0, -f.x);
                    Vector3 tip = c + f * 0.12f, back = f * 0.07f;   // panah kecil & tipis
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 arm = c - f * 0.06f + s * (0.14f * side);
                        Chev(b, tip, tip - back, arm - back, arm);
                    }
                }
            }
            Color mark = Color.Lerp(dirt * 0.62f, new Color(0.85f, 0.8f, 0.68f), 0.22f); mark.a = 1f;   // samar: sedikit lebih terang dari jalur gelap
            AddMesh(b, mark, 0f, "PathArrows");
        }

        static void Chev(MeshFactory.Builder b, Vector3 a, Vector3 c, Vector3 d, Vector3 e)
        {
            b.Quad(a, c, d, e); b.Quad(e, d, c, a); // dua sisi: aman untuk arah lengan kiri & kanan
        }

        void AddMesh(MeshFactory.Builder b, Color c, float glow, string name)
        {
            if (b.v.Count == 0) return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = resources.Own(b.Build(name));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat.Get(c, glow);
            r.receiveShadows = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void BuildProps(System.Random rng)
        {
            var th = def.theme;
            float total = 0; foreach (var wgt in th.propWeights) total += wgt;
            for (int x = 0; x < w; x++)
                for (int z = 0; z < h; z++)
                {
                    if (grid[x, z] != Grass) continue;
                    // jangan menempel jalur terlalu rapat agar jalur tetap terlihat
                    bool nearPath = false;
                    for (int dx = -1; dx <= 1 && !nearPath; dx++)
                        for (int dz = -1; dz <= 1; dz++)
                            if (InBounds(x + dx, z + dz) && (grid[x + dx, z + dz] == Path)) { nearPath = true; break; }
                    double dens = th.propDensity * (painted ? 1.3f : 1f);   // tanah lukisan: medan lebih rimbun
                    double chance = nearPath ? dens * 0.35f : dens;
                    // rumpun: peluang mengikuti noise frekuensi rendah -> properti mengelompok, bukan pola titik merata
                    float cl = Mathf.PerlinNoise(x * 0.32f + def.seed * 0.137f, z * 0.32f + def.seed * 0.071f);
                    chance *= Mathf.Clamp01((cl - 0.28f) * 2.2f) * 1.6f;
                    if (rng.NextDouble() > chance) continue;
                    string kind;
                    if (!nearPath && th.iconic != null && th.iconic.Length > 0 && rng.NextDouble() < th.iconicChance)
                        kind = th.iconic[rng.Next(th.iconic.Length)];
                    else
                    {
                        float pick = (float)rng.NextDouble() * total; int k = 0;
                        for (; k < th.propWeights.Length - 1; k++) { pick -= th.propWeights[k]; if (pick <= 0) break; }
                        kind = th.props[k];
                    }
                    // pohon menempel jalur menutupi musuh/menara dari kamera -> ganti semak/batu rendah
                    if (kind == "gunung") kind = "batu";   // landmark besar hanya di luar arena
                    if (Suro && Models.TallProp(kind)) kind = "batu_api";
                    if (nearPath && Models.TallProp(kind)) kind = rng.NextDouble() < 0.6 ? "semak" : "batu";
                    var p = Models.Prop(kind, rng).transform;
                    p.SetParent(root, false);
                    var shift = new Vector3((float)rng.NextDouble() * 0.4f - 0.2f, 0, (float)rng.NextDouble() * 0.4f - 0.2f);
                    p.position = TileToWorld(x, z) + (kind == "padi" ? Vector3.zero : shift);   // sawah rapat ke kisi: petak bersebelahan menyambung
                    // Semak menyebar rendah seperti vegetasi alami, tidak seperti bola hijau seragam.
                    // Gunakan noise yang sudah dihitung: urutan RNG, grid, dan slot bangun tidak berubah.
                    if (kind == "semak" || kind == "rumput")
                    {
                        float patch = Mathf.Lerp(0.78f, 1.08f, cl);
                        float edge = nearPath ? 0.78f : 1f;
                        p.localScale = Vector3.Scale(p.localScale, new Vector3(patch * edge, patch * edge * 0.72f, patch * edge));
                    }
                    grid[x, z] = Prop;
                    propAt[new Vector2Int(x, z)] = p;
                    // bayangan kontak (AO palsu) agar semak, batu & rumah menapak tanah
                    Atmos.Blob(p, Models.TallProp(kind) ? 0.42f : kind == "rumput" ? 0.26f : kind == "batu" ? 0.36f : kind == "semak" ? 0.42f : 0.55f, 0.38f);
                    // semak/rumput kecil menempel di kaki batu (rumpun alami)
                    if (!Suro && kind == "batu" && rng.NextDouble() < 0.75)
                    {
                        var q = Models.Prop(rng.NextDouble() < 0.6 ? "semak" : "rumput", rng).transform;
                        q.SetParent(p, true);
                        float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                        q.position = p.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.3f;
                        q.localScale *= 0.65f;
                    }
                }
        }

        readonly List<Transform> portals = new List<Transform>();

        void BuildGates()
        {
            for (int i = 0; i < paths.Count; i++)
            {
                var list = paths[i];
                var start = list[0]; var dirS = (list[1] - list[0]).normalized;
                var portal = Models.Portal().transform;
                portal.SetParent(root, false);
                portal.position = start + dirS * 1.2f;
                portal.rotation = Quaternion.LookRotation(dirS);
                portals.Add(portal);
                // gerbang keluar (sekali per titik akhir unik)
                var end = list[list.Count - 1];
                bool dup = false;
                for (int j = 0; j < i; j++) if ((paths[j][paths[j].Count - 1] - end).sqrMagnitude < 0.1f) dup = true;
                if (dup) continue;
                var dirE = (list[list.Count - 1] - list[list.Count - 2]).normalized;
                var gate = Models.VillageGate().transform;
                gate.SetParent(root, false);
                gate.position = end - dirE * 1.3f;
                gate.rotation = Quaternion.LookRotation(dirE);
            }
        }
    }
}
