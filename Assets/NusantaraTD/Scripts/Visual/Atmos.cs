using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Suasana stage: siang (biasa), senja, malam, badai (Boss Stage).</summary>
    public enum Mood { Siang, Senja, Malam, Badai }

    /// <summary>
    /// Atmosfer dunia: kubah langit bergradasi berawan, air bergerak di atas genangan lukisan, bayangan awan
    /// melintas, suasana waktu per stage (senja/malam/badai + kilat), bayangan lembut di kaki benda, dan pendar
    /// gaib di bawah portal musuh. Shader khusus hanya di URP; tanpa itu semua jalur ini tidak membuat apa pun.
    /// </summary>
    public static class Atmos
    {
        public static Mood Current { get; private set; }

        static Material Load(string name)
        {
            var m = Resources.Load<Material>(name);
            return Gfx.Matches(m) ? m : null;
        }

        // ------------------------------------------------------------ suasana per stage
        /// <summary>
        /// Suasana stage (pilihan pemilik: campuran): stage biasa = senja mistis, Boss Stage & mode tanpa akhir
        /// = malam bulan purnama.
        /// </summary>
        public static Mood MoodOf(StageDef st)
        {
            if (st == null) return Mood.Senja;
            if (st.endless || st.bossStage) return Mood.Malam;
            return Mood.Senja;
        }

        static Theme Clone(Theme t)
        {
            return new Theme
            {
                name = t.name, grassA = t.grassA, grassB = t.grassB, path = t.path, pathEdge = t.pathEdge, water = t.water,
                sky = t.sky, fog = t.fog, light = t.light, earth = t.earth, waterGlow = t.waterGlow, props = t.props,
                propWeights = t.propWeights, propDensity = t.propDensity, iconic = t.iconic, iconicChance = t.iconicChance,
                fogMul = t.fogMul, sunIntensity = t.sunIntensity,
            };
        }

        /// <summary>Tema pencahayaan untuk suasana stage (salinan; tema bioma asli tidak diubah).</summary>
        public static Theme Variant(StageDef st)
        {
            var b = st.theme;
            var m = MoodOf(st);
            if (m == Mood.Siang || b.sunIntensity < 0.9f) return b;   // bioma yang sudah gelap (Satu Suro) tetap
            var t = Clone(b);
            switch (m)
            {
                case Mood.Senja:
                    // senja mistis: langit indigo-ungu, kabut lavender-amber, matahari amber rendah
                    t.sky = Color.Lerp(b.sky, new Color(0.36f, 0.36f, 0.6f), 0.7f);
                    t.fog = Color.Lerp(b.fog, new Color(0.6f, 0.55f, 0.68f), 0.7f);
                    t.light = new Color(1f, 0.74f, 0.5f);
                    t.sunIntensity = Mathf.Clamp(b.sunIntensity, 1.02f, 1.18f);
                    t.waterGlow = Mathf.Max(b.waterGlow, 0.15f);
                    break;
                case Mood.Malam:
                    // malam purnama: bayangan indigo pekat, cahaya bulan amber pucat
                    t.sky = new Color(0.1f, 0.15f, 0.32f);
                    t.fog = Color.Lerp(b.fog, new Color(0.24f, 0.3f, 0.48f), 0.85f);
                    t.light = new Color(0.98f, 0.86f, 0.68f);
                    t.sunIntensity = 1.0f;
                    t.waterGlow = Mathf.Max(b.waterGlow, 0.4f);
                    break;
                case Mood.Badai:
                    t.sky = new Color(0.28f, 0.12f, 0.16f);
                    t.fog = Color.Lerp(b.fog, new Color(0.35f, 0.2f, 0.24f), 0.7f);
                    t.light = new Color(1f, 0.62f, 0.55f);
                    t.sunIntensity = 0.82f;
                    t.fogMul = b.fogMul * 0.85f;
                    break;
            }
            return t;
        }

        static Quaternion? sunBase;
        static readonly int RimId = Shader.PropertyToID("_NTD_Rim");

        /// <summary>Dipanggil Game.ApplyTheme: arah matahari, langit, bayangan awan, kilat badai.</summary>
        public static void Apply(Theme t, Mood m, Light sun, Camera cam)
        {
            Current = m;
            if (sun != null)
            {
                if (!sunBase.HasValue) sunBase = sun.transform.rotation;
                var e = sunBase.Value.eulerAngles;
                // senja: matahari rendah -> bayangan panjang; malam: bulan agak tinggi dari samping
                if (m == Mood.Senja) sun.transform.rotation = Quaternion.Euler(26f, e.y + 35f, 0f);
                else if (m == Mood.Malam) sun.transform.rotation = Quaternion.Euler(40f, e.y - 50f, 0f);
                else sun.transform.rotation = sunBase.Value;
            }
            // bayangan (cahaya ambien) teal-indigo: sisi yang tidak kena matahari/bulan berwarna dingin
            if (m == Mood.Senja)
            {
                // isian cahaya hemisfer biru-ungu yang cukup terang: bayangan berwarna, bukan hitam
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.6f, 0.86f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.62f);
                RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.32f);
            }
            else if (m == Mood.Malam)
            {
                // malam terang bulan / blue hour: isian indigo terang
                RenderSettings.ambientSkyColor = new Color(0.46f, 0.54f, 0.86f);
                RenderSettings.ambientEquatorColor = new Color(0.34f, 0.4f, 0.62f);
                RenderSettings.ambientGroundColor = new Color(0.2f, 0.21f, 0.28f);
            }
            // cahaya tepi (rim) global untuk menara & properti (NTD_StaticLit / NTD_WindLit): memisahkan siluet dari tanah
            Color rim = m == Mood.Malam ? new Color(0.35f, 0.55f, 1f) * 0.55f : m == Mood.Senja ? new Color(1f, 0.6f, 0.3f) * 0.45f : new Color(1f, 0.9f, 0.75f) * 0.2f;
            Shader.SetGlobalColor(RimId, rim);
            Shader.SetGlobalFloat("_NTD_FoliageDesat", 0.42f);
            stormT = Random.Range(3f, 6f);
            sunRef = sun;
            baseIntensity = sun != null ? sun.intensity : 1f;
            Sky(t, m, cam);
            if (cloudMat != null) cloudMat.SetFloat("_Strength", m == Mood.Malam ? 0.12f : m == Mood.Badai ? 0.3f : 0.2f);
        }

        // ------------------------------------------------------------ langit
        static GameObject dome;
        static Material skyMat;

        static void Sky(Theme t, Mood m, Camera cam)
        {
            if (skyMat == null)
            {
                var src = Load("NTD_Sky");
                if (src == null) return;
                skyMat = new Material(src) { name = "NTD_SkyLive" };
            }
            if (dome == null)
            {
                dome = new GameObject("KubahLangit");
                Object.DontDestroyOnLoad(dome);
                dome.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Ico(2);
                var r = dome.AddComponent<MeshRenderer>();
                r.sharedMaterial = skyMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                dome.transform.localScale = Vector3.one * 600f;
            }
            Color top = t.sky, hor = Color.Lerp(t.fog, t.sky, 0.25f);
            if (m == Mood.Siang) top = Color.Lerp(t.sky, new Color(0.22f, 0.45f, 0.85f), 0.35f);
            skyMat.SetColor("_Top", top);
            skyMat.SetColor("_Horizon", hor);
            skyMat.SetColor("_SunCol", m == Mood.Malam ? new Color(0.5f, 0.6f, 0.9f) : Color.Lerp(t.light, Color.white, 0.3f));
            skyMat.SetColor("_Cloud", m == Mood.Malam ? new Color(0.22f, 0.27f, 0.42f) : m == Mood.Badai ? new Color(0.35f, 0.22f, 0.26f) : Color.Lerp(Color.white, t.light, 0.25f));
            skyMat.SetFloat("_CloudAmt", m == Mood.Badai ? 0.95f : m == Mood.Malam ? 0.35f : 0.55f);
            skyMat.SetFloat("_Stars", m == Mood.Malam ? 1f : 0f);
            dome.SetActive(true);
        }

        // ------------------------------------------------------------ kilat badai
        static float stormT, flashT, baseIntensity;
        static Light sunRef;

        /// <summary>Dipanggil tiap frame: kilat sesekali di Boss Stage.</summary>
        public static void Tick(float dt)
        {
            if (Current != Mood.Badai || sunRef == null) return;
            if (flashT > 0f)
            {
                flashT -= dt;
                float k = flashT > 0.12f ? 1f : Mathf.Clamp01(flashT / 0.12f);
                sunRef.intensity = baseIntensity * (1f + 1.6f * k);
                if (skyMat != null) skyMat.SetFloat("_CloudAmt", 0.95f - 0.5f * k);
                if (flashT <= 0f) { sunRef.intensity = baseIntensity; if (skyMat != null) skyMat.SetFloat("_CloudAmt", 0.95f); }
                return;
            }
            stormT -= dt;
            if (stormT <= 0f)
            {
                stormT = Random.Range(6f, 12f);
                flashT = 0.22f;
                Sfx.Play("petir", 0.25f);
            }
        }

        // ------------------------------------------------------------ air & awan per peta
        static Material waterSrc, cloudMat;
        static MaterialPropertyBlock wmpb;

        /// <summary>Air bergerak di atas genangan + bayangan awan melintas. Dipanggil Level saat membangun peta.</summary>
        public static void Decorate(Level lv, StageDef d, Transform root, bool painted)
        {
            if (painted && d.water.Count > 0)
            {
                if (waterSrc == null) waterSrc = Load("NTD_Water");
                if (waterSrc != null)
                {
                    var wm = new Material(waterSrc) { name = "NTD_WaterLive" };
                    var th = d.theme;
                    wm.SetColor("_Shallow", Color.Lerp(th.water, Color.white, 0.12f));
                    wm.SetColor("_Deep", th.water * 0.62f);
                    wm.SetColor("_Sky", Color.Lerp(th.sky, Color.white, 0.4f));
                    wm.SetFloat("_Glow", th.waterGlow);
                    if (wmpb == null) wmpb = new MaterialPropertyBlock();
                    foreach (var r in d.water)
                    {
                        // petak (x, z) -> dunia: TileToWorld; genangan mencakup petak r.x..r.x+w-1
                        Vector3 a = lv.TileToWorld(r.x, r.y), b = lv.TileToWorld(r.x + r.width - 1, r.y + r.height - 1);
                        var c = (a + b) * 0.5f;
                        var go = new GameObject("Air");
                        go.transform.SetParent(root, false);
                        go.transform.position = new Vector3(c.x, 0.012f, c.z);
                        go.transform.localScale = new Vector3(r.width, 1f, r.height);
                        go.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
                        var mr = go.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = wm;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        wmpb.Clear();
                        wmpb.SetVector("_Size", new Vector4(r.width, r.height, 0, 0));
                        mr.SetPropertyBlock(wmpb);
                    }
                }
            }
            if (painted && CharFx.On)
            {
                if (cloudMat == null) { var src = Load("NTD_CloudShadow"); if (src != null) cloudMat = new Material(src) { name = "NTD_CloudLive" }; }
                if (cloudMat != null)
                {
                    var go = new GameObject("BayanganAwan");
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(0f, 0.02f, 0f);
                    go.transform.localScale = new Vector3(d.w + 30f, 1f, d.h + 30f);
                    go.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = cloudMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
        }

        // ------------------------------------------------------------ bayangan lembut & pendar portal
        static Material blobMat;

        /// <summary>Bayangan lembut (ambient occlusion palsu) di bawah benda. Mati di grafis Rendah.</summary>
        public static void Blob(Transform parent, float radius, float strength = 0.45f)
        {
            if (!CharFx.On) return;
            if (blobMat == null) { var src = Load("NTD_Blob"); if (src == null) return; blobMat = src; }
            var go = new GameObject("BayanganLembut");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            go.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            go.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = blobMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (strength != 0.45f)
            {
                var b = new MaterialPropertyBlock();
                b.SetFloat("_Strength", strength);
                mr.SetPropertyBlock(b);
            }
        }

        /// <summary>Lingkaran gaib berputar & butir cahaya naik di bawah portal musuh.</summary>
        public static void PortalGlow(Transform portal)
        {
            var m = CharFx.Additive(CharFx.AuraTex, new Color(0.75f, 0.3f, 1f, 0.9f));
            if (m == null) return;
            var go = new GameObject("PendarGaib");
            go.transform.SetParent(portal, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var sp = go.AddComponent<GlowSpin>();
            sp.size = 2.6f;
            sp.speed = -30f;
            sp.rise = new Color(0.8f, 0.4f, 1f);
            // rune tanah: segel kawung menyala lembut, berputar pelan berlawanan arah
            var rm = CharFx.Additive(CharFx.SealTex, new Color(0.85f, 0.45f, 1f, 0.55f));
            if (rm == null) return;
            var rg = new GameObject("RuneTanah");
            rg.transform.SetParent(portal, false);
            rg.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            rg.AddComponent<MeshFilter>().sharedMesh = CharFx.FlatQuad;
            var rr = rg.AddComponent<MeshRenderer>();
            rr.sharedMaterial = rm;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rr.receiveShadows = false;
            var rs = rg.AddComponent<GlowSpin>();
            rs.size = 1.9f;
            rs.speed = 14f;
        }
    }
}
