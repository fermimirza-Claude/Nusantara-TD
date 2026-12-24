using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Pengatur bioma per bab: memilih <see cref="ChapterBiome"/> untuk tiap stage (bawaan kode, bisa ditimpa
    /// aset Resources/Biomes), menerapkannya ke tema stage (cahaya, kabut, langit, prop) saat DB dimuat,
    /// dan membuat material tanah (shader NusantaraTD/Ground) untuk Level. 6 tekstur 1024 dipakai ulang di
    /// 10 bab dengan rona, skala & cahaya berbeda — ukuran APK tetap kecil.
    /// </summary>
    public static class ChapterBiomeManager
    {
        static List<ChapterBiome> all;

        static Color C(string hex) => Mat.Hex(hex);

        static ChapterBiome B(string ch, string name, string ground, string path, string gTint, string pTint)
        {
            var b = ScriptableObject.CreateInstance<ChapterBiome>();
            b.name = "biome_" + ch;
            b.chapterId = ch; b.displayName = name; b.groundTex = ground; b.pathTex = path;
            b.groundTint = C(gTint); b.pathTint = C(pTint);
            return b;
        }

        /// <summary>Bioma bawaan untuk 10 bab + mode tanpa akhir (Alam Gaib).</summary>
        static List<ChapterBiome> Defaults()
        {
            var L = new List<ChapterBiome>();
            const string grass = "tex_ground_grass_lush", stone = "tex_path_cobble", sand = "tex_ground_coastal_sand",
                         sav = "tex_ground_dry_savanna", lava = "tex_ground_volcanic_lava", wood = "tex_path_wood", dirt = "tex_path_dirt";

            // Sumatra – Hutan Bukit Barisan (Aceh & Sumut): tanah gambut kemerahan, kabut hutan lembap
            var b = B("aceh", "Sumatra – Hutan Bukit Barisan", grass, stone, "#b9cfa0", "#d8d0c0");
            b.pathDesaturate = 0.25f; b.sunColor = C("#fff0d8"); b.fogColor = C("#b8ccc0"); b.fogMul = 0.78f; b.ambient = "kabut";
            b.props = "pohon2:4 pohon:2 semak:2 batu:1"; b.iconicExtra = "prasasti";
            L.Add(b);
            // Sumatra – Ngarai & dataran tinggi (Sumbar, Riau, Jambi)
            b = B("minang", "Sumatra – Ngarai Sianok", grass, stone, "#e6dfae", "#e8d6b8");
            b.sunColor = C("#fff3dc"); b.fogColor = C("#cfe0d8"); b.fogMul = 0.9f; b.iconicExtra = "prasasti";
            L.Add(b);
            // Sumatra – Rawa & Sungai Musi: lumpur gelap basah, titian kayu
            b = B("musi", "Sumatra – Rawa & Sungai Musi", grass, wood, "#a9b088", "#e8d2b4");
            b.smoothness = 0.45f; b.pathSmoothness = 0.3f; b.normalStrength = 0.8f;
            b.sunColor = C("#f0f0d8"); b.fogColor = C("#a8bca8"); b.waterColor = C("#4a7a6a"); b.fogMul = 0.8f; b.ambient = "kabut";
            b.props = "palem:3 semak:3 pohon:2 bambu:1"; L.Add(b);
            // Jawa – Pesisir Selatan (DKI, Banten, Jabar): pasir pantai, batu karang gelap, cahaya biru-hijau mistis
            b = B("pasundan", "Jawa – Pesisir Selatan", sand, stone, "#f0e8d8", "#a9b2ac");
            b.shoreTint = C("#e8dcc0"); b.sunColor = C("#d8f4ee"); b.sunIntensity = 1.05f; b.fogColor = C("#a8d8d0"); b.skyColor = C("#8fd0d8");
            b.fogMul = 0.85f; b.ambient = "kabut"; b.props = "palem:4 semak:2 batu:1.5"; b.iconicExtra = "karang karang";
            L.Add(b);
            // Jawa – Pedalaman & Candi (Jateng & DIY): cahaya senja hangat, beringin & batu candi
            b = B("mataram", "Jawa – Pedalaman & Candi", grass, stone, "#ffffff", "#ffffff");
            b.sunColor = C("#ffd8a0"); b.sunIntensity = 1.12f; b.fogColor = C("#f0d8b8"); b.skyColor = C("#f4c890");
            b.props = "pohon:2.5 padi:2.5 reruntuhan:1.5 batu:1.5"; b.iconicExtra = "beringin beringin";
            L.Add(b);
            // Jawa Timur – Kaldera Bromo: sabana berpasir abu vulkanik
            b = B("majapahit", "Jawa Timur – Kaldera Bromo", sav, stone, "#c8c0b0", "#b4a392");
            b.groundDesaturate = 0.45f;
            b.sunColor = C("#ffe8c8"); b.fogColor = C("#d8ccc0"); b.ambient = "debu"; L.Add(b);
            // Bali – Pura & Terasering: hijau subur cerah, batu padas abu-abu
            b = B("dewata", "Bali – Pura & Terasering", grass, stone, "#d2dda6", "#c9c4ba");
            b.sunColor = C("#fff4dc"); b.fogColor = C("#d8ecd8"); b.props = "palem:3 padi:3 semak:2 lentera:1"; b.iconicExtra = "candi_bentar patung_poleng";
            L.Add(b);
            // Nusa Tenggara – Sabana Kering (stage 6-10 bab Bali & NT): terik, debu halus, megalitik
            b = B("dewata", "Nusa Tenggara – Sabana Kering", sav, dirt, "#e0c496", "#b98a62");
            b.fromStage = 5; b.sunColor = C("#fff0c8"); b.sunIntensity = 1.25f; b.fogColor = C("#f0dcb8"); b.skyColor = C("#a8d4f0");
            b.ambient = "debu"; b.props = "batu:2.5 semak:2 palem:1.5 pohon_mati:1"; b.iconicExtra = "megalit megalit";
            L.Add(b);
            // Kalimantan – Rimba Pedalaman: hijau lumut gelap, papan kayu ulin, cahaya kehijauan
            b = B("borneo", "Kalimantan – Rimba Pedalaman", grass, wood, "#92ac86", "#d9b68c");
            b.sunColor = C("#e0f4c8"); b.sunIntensity = 1.0f; b.fogColor = C("#a8c4a0"); b.fogMul = 0.75f; b.ambient = "kabut";
            b.props = "pohon2:4 pohon:3 semak:2"; b.iconicExtra = "sapundu";
            L.Add(b);
            // Sulawesi – Pegunungan Kapur: kapur pucat, tebing karst & tongkonan
            b = B("celebes", "Sulawesi – Pegunungan Kapur", grass, stone, "#f0ece4", "#e8e4dc");
            b.groundTint = new Color(1.06f, 1.02f, 0.98f); b.pathTint = new Color(1.16f, 1.14f, 1.1f);   // rumput pucat di atas kapur, jalur kapur terang
            b.groundDesaturate = 0.32f; b.pathDesaturate = 0.7f; b.patchTint = new Color(1.25f, 1.32f, 1.4f);
            b.sunColor = C("#fffaf0"); b.fogColor = C("#e4ecf0"); b.props = "batu:3 pohon:2 padi:1.5"; b.iconicExtra = "karst karst";
            L.Add(b);
            // Maluku & Papua – Lembah Baliem: batu vulkanik berlumut, langit jingga senja, kabut tebal
            b = B("timur", "Papua – Lembah Baliem", grass, dirt, "#7a8a6a", "#c4a286");
            b.groundTint = new Color(0.98f, 0.9f, 0.72f);   // padang lembah berlumut kekuningan: cukup terang agar siluet musuh gelap terbaca
            b.groundDesaturate = 0.2f;
            b.sunColor = C("#ffc890"); b.sunIntensity = 1.05f; b.fogColor = C("#d8a888"); b.skyColor = C("#f0a070"); b.fogMul = 0.7f;
            b.ambient = "kabut"; b.iconicExtra = "patung_asmat patung_asmat";
            L.Add(b);
            // Alam Gaib / Kawah Merapi (mode tanpa akhir "Malam Satu Suro"): magma menyala, abu jatuh
            // Jalur abu hangat cukup terang agar siluet musuh gelap tetap terlihat di antara bara.
            b = B("endless", "Kawah Merapi – Alam Gaib", lava, stone, "#ffffff", "#e5d1b8");
            b.emission = 1.4f; b.smoothness = 0.25f; b.pathSmoothness = 0.15f; b.normalStrength = 1.2f;
            b.sunColor = C("#ff9a8a"); b.sunIntensity = 0.85f; b.fogColor = C("#3a1e2a"); b.skyColor = C("#4a1830"); b.fogMul = 0.8f;
            b.ambient = "abu"; b.props = "batu:3 pohon_mati:2 batu_api:1.5";
            L.Add(b);
            return L;
        }

        static List<ChapterBiome> All
        {
            get
            {
                if (all != null) return all;
                all = Defaults();
                // aset desainer menimpa bawaan dengan chapterId + fromStage yang sama
                foreach (var a in Resources.LoadAll<ChapterBiome>("Biomes"))
                {
                    int i = all.FindIndex(x => x.chapterId == a.chapterId && x.fromStage == a.fromStage);
                    if (i >= 0) all[i] = a; else all.Add(a);
                }
                return all;
            }
        }

        /// <summary>Daftar bioma bawaan (untuk ekspor aset di editor).</summary>
        public static List<ChapterBiome> DefaultList() => Defaults();

        /// <summary>Bioma untuk stage (null bila tidak ada).</summary>
        public static ChapterBiome For(StageDef st)
        {
            if (st == null) return null;
            string id = st.endless && st.chapterIndex < 0 ? "endless" : (st.chapterIndex >= 0 && st.chapterIndex < DB.Chapters.Count ? DB.Chapters[st.chapterIndex].id : null);
            if (id == null) return null;
            ChapterBiome best = null;
            foreach (var b in All)
                if (b.chapterId == id && st.stageInChapter >= b.fromStage && (best == null || b.fromStage > best.fromStage)) best = b;
            return best;
        }

        /// <summary>Terapkan bioma ke tema setiap stage (dipanggil sekali setelah DB dimuat).</summary>
        public static void ApplyAll()
        {
            var cache = new Dictionary<string, Theme>();
            foreach (var st in DB.Stages)
            {
                var b = For(st);
                if (b == null) continue;
                string key = st.theme.name + "|" + b.name + b.fromStage;
                if (!cache.TryGetValue(key, out var t)) { t = Themed(st.theme, b); cache[key] = t; }
                st.theme = t;
            }
        }

        static Theme Themed(Theme o, ChapterBiome b)
        {
            var t = new Theme
            {
                name = o.name, grassA = o.grassA, grassB = o.grassB, path = o.path, pathEdge = o.pathEdge, water = o.water, sky = o.sky,
                fog = o.fog, light = o.light, earth = o.earth, waterGlow = o.waterGlow, props = o.props, propWeights = o.propWeights,
                propDensity = o.propDensity, iconic = o.iconic, iconicChance = o.iconicChance, fogMul = o.fogMul, sunIntensity = o.sunIntensity,
            };
            if (b.sunColor.a > 0f) t.light = b.sunColor;
            if (b.sunIntensity > 0f) t.sunIntensity = b.sunIntensity;
            if (b.fogColor.a > 0f) t.fog = b.fogColor;
            if (b.skyColor.a > 0f) t.sky = b.skyColor;
            if (b.waterColor.a > 0f) t.water = b.waterColor;
            if (b.fogMul > 0f) t.fogMul = b.fogMul;
            // warna rumput/jalur tema mengikuti rona tekstur (dipakai rumput 3D, prop, & jalur cadangan)
            t.grassA = Color.Lerp(o.grassA, o.grassA * b.groundTint, 0.6f); t.grassA.a = 1f;
            t.grassB = Color.Lerp(o.grassB, o.grassB * b.groundTint, 0.6f); t.grassB.a = 1f;
            if (!string.IsNullOrEmpty(b.props))
            {
                var ids = new List<string>(); var ws = new List<float>();
                foreach (var tok in b.props.Split(' '))
                {
                    var kv = tok.Split(':');
                    if (kv.Length != 2 || !float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float wv)) continue;
                    ids.Add(kv[0]); ws.Add(wv);
                }
                if (ids.Count > 0) { t.props = ids.ToArray(); t.propWeights = ws.ToArray(); }
            }
            if (!string.IsNullOrEmpty(b.iconicExtra))
            {
                var ic = new List<string>(o.iconic ?? new string[0]);
                ic.AddRange(b.iconicExtra.Split(' '));
                t.iconic = ic.ToArray();
                t.iconicChance = Mathf.Max(o.iconicChance, 0.05f);
            }
            return t;
        }

        // ------------------------------------------------------------ material tanah
        static Material groundBase;
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (texCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("GroundTiles/" + name);
            texCache[name] = t;
            return t;
        }

        /// <summary>Material tanah bioma untuk peta (null = pakai lukisan CPU lama).</summary>
        public static Material GroundMaterial(StageDef st, Texture2D mask, Rect maskRect)
        {
            var b = For(st);
            if (b == null || mask == null) return null;
            if (groundBase == null)
            {
                var src = Resources.Load<Material>("NTD_Ground");
                if (!Gfx.Matches(src)) return null;
                groundBase = src;
            }
            Texture2D g = Tex(b.groundTex), gn = Tex(b.groundTex + "_n"), p = Tex(b.pathTex), pn = Tex(b.pathTex + "_n");
            if (g == null || p == null) return null;
            var m = new Material(groundBase) { name = "Tanah_" + b.name };
            bool lush = b.groundTex == "tex_ground_grass_lush", painted = b.pathTex.StartsWith("tex_path_");
            var patch = Tex("tex_path_dirt");
            if (patch != null) m.SetTexture("_PatchTex", patch);
            // bibir jalur & bercak: tanah di padang rumput; pasir/sabana/lava memakai warna tanahnya sendiri
            bool sandy = b.groundTex.Contains("sand"), ember = b.emission > 0f;
            m.SetColor("_PatchTint", ember ? new Color(0.28f, 0.24f, 0.24f) : sandy ? new Color(1.25f, 1.32f, 1.4f) : b.patchTint);
            m.SetFloat("_PatchAmt", lush ? 0.7f : 0f);
            m.SetFloat("_Painted", painted ? 1f : 0f);
            m.SetTexture("_GroundTex", g); if (gn != null) m.SetTexture("_GroundNrm", gn);
            m.SetTexture("_PathTex", p); if (pn != null) m.SetTexture("_PathNrm", pn);
            m.SetTexture("_Mask", mask);
            m.SetVector("_MaskRect", new Vector4(maskRect.x, maskRect.y, maskRect.width, maskRect.height));
            m.SetColor("_GroundTint", b.groundTint);
            m.SetColor("_PathTint", b.pathTint);
            m.SetColor("_ShoreTint", b.shoreTint);
            m.SetColor("_WaterTint", st.theme.water * 0.6f);
            // lukisan digambar untuk skala lebih besar: helai rumput & batu terbaca dari kamera
            m.SetFloat("_GroundScale", lush ? 0.31f : b.groundScale);
            m.SetFloat("_PathScale", b.pathTex == "tex_path_dirt" ? 0.36f : b.pathTex == "tex_path_wood" ? 0.5f : painted ? 0.43f : b.pathScale);
            m.SetFloat("_NrmStr", b.normalStrength * (b.emission > 0f ? 0.85f : 0.60f));
            // Kurangi noise & kontras mikro agar menara dan musuh lebih menonjol.
            m.SetFloat("_GroundSat", lush ? 0.86f : 1.2f);
            m.SetFloat("_PathDark", ember ? 0.62f : painted ? 1.24f : 1.42f);   // jalur = benda paling terang di tanah: rute musuh terbaca sekilas
            m.SetFloat("_BorderStr", 0.8f);
            m.SetColor("_BorderColor", new Color(0.66f, 0.6f, 0.52f));
            m.SetFloat("_Smooth", b.smoothness);
            m.SetFloat("_PathSmooth", b.pathSmoothness);
            m.SetFloat("_Emit", b.emission);
            m.SetFloat("_GroundDesat", b.groundDesaturate);
            m.SetFloat("_PathDesat", b.pathDesaturate);
            m.SetColor("_EmitColor", b.emissionColor);
            return m;
        }
    }
}
