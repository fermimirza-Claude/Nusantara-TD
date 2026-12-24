using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Partikel GPU-ringan (ParticleSystem Unity) untuk efek serangan & suasana:
    /// - Efek sekali (Sparks, Smoke, Flash, Embers, Magic, Coins): satu sistem per jenis di ruang dunia,
    ///   partikel dipancarkan manual lewat Emit (tanpa alokasi, ratusan partikel = 1 draw call per jenis).
    /// - Suasana (Ambient): daun gugur, debu cahaya / kunang-kunang, kabut tipis; ikut dihancurkan bersama level.
    /// Material dari Resources (NTD_ParticleAdd / NTD_ParticleAlpha, dibuat NusantaraSetup, URP Particles/Unlit).
    /// Tanpa URP / material tidak cocok: semua fungsi no-op (efek mesh lama di Fx tetap jalan).
    /// </summary>
    public static class Particles
    {
        public const string AddAsset = "NTD_ParticleAdd";
        public const string AlphaAsset = "NTD_ParticleAlpha";

        static bool tried, ok;
        static Material add, alpha, leafMat, ringMat;
        static Texture2D soft, leaf;
        static Transform root;
        static readonly Dictionary<string, ParticleSystem> sys = new Dictionary<string, ParticleSystem>();

        public static bool Ready => Init();

        static bool Init()
        {
            if (tried) return ok;
            tried = true;
            var a = Resources.Load<Material>(AddAsset);
            var b = Resources.Load<Material>(AlphaAsset);
            if (!Gfx.Matches(a) || !Gfx.Matches(b)) return ok = false;
            soft = SoftTex(64);
            leaf = LeafTex(32);
            add = new Material(a) { name = "Partikel_Add" };
            alpha = new Material(b) { name = "Partikel_Alpha" };
            leafMat = new Material(b) { name = "Partikel_Daun" };
            SetTex(add, soft); SetTex(alpha, soft); SetTex(leafMat, leaf);
            ringMat = new Material(a) { name = "Partikel_Cincin" };
            SetTex(ringMat, RingTex(128));
            var go = new GameObject("Partikel");
            Object.DontDestroyOnLoad(go);
            root = go.transform;
            return ok = true;
        }

        /// <summary>Salinan material aditif dengan tekstur sendiri (aura, tebasan, segel). Null tanpa URP.</summary>
        public static Material AdditiveCopy(Texture2D t, string name)
        {
            if (!Init()) return null;
            var m = new Material(add) { name = name };
            SetTex(m, t);
            return m;
        }

        static void SetTex(Material m, Texture2D t)
        {
            m.mainTexture = t;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        }

        static Texture2D SoftTex(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "NTD_Soft" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Cincin cahaya tipis: tepi luar tajam, ke dalam memudar panjang (gelombang kejut).</summary>
        static Texture2D RingTex(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "NTD_Cincin" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.055f);
                    float inner = d < 0.9f ? Mathf.Pow(Mathf.Clamp01((d - 0.45f) / 0.45f), 3f) * 0.38f : 0f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(edge * edge * 0.85f, inner)));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D LeafTex(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "NTD_Daun" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float w = 0.55f * (1f - v * v);                 // bentuk daun meruncing di kedua ujung
                    float e = Mathf.Abs(u) / Mathf.Max(0.001f, w);
                    float a = Mathf.Clamp01((1f - e) * 6f);
                    float vein = Mathf.Abs(u) < 0.06f ? 0.82f : 1f;   // tulang daun
                    float shade = 0.85f + 0.15f * (u + 1f) * 0.5f;
                    px[y * n + x] = new Color(vein * shade, vein * shade, vein * shade, a);
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ------------------------------------------------------------ pembuat sistem
        static ParticleSystem Make(string name, Material m, int max, Transform parent = null)
        {
            var go = new GameObject("P_" + name);
            go.transform.SetParent(parent != null ? parent : root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 0;
            return ps;
        }

        static void FadeOut(ParticleSystem ps, float growFrom = 1f, float growTo = 1f)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, growFrom, 1f, growTo));
        }

        static ParticleSystem Get(string kind)
        {
            if (!Init()) return null;
            if (sys.TryGetValue(kind, out var ps) && ps != null) return ps;
            switch (kind)
            {
                case "spark":   // percikan bercahaya (terkena serangan, ledakan)
                    ps = Make(kind, add, 400);
                    { var m = ps.main; m.gravityModifier = 1.2f; }
                    { var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.2f; }
                    FadeOut(ps, 1f, 0.2f);
                    break;
                case "flash":   // kilat cahaya lembut singkat
                    ps = Make(kind, add, 80);
                    FadeOut(ps, 0.5f, 1.4f);
                    break;
                case "smoke":   // asap/debu lembut naik
                    ps = Make(kind, alpha, 220);
                    { var m = ps.main; m.gravityModifier = -0.05f; }
                    { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f); }
                    FadeOut(ps, 0.6f, 1.8f);
                    break;
                case "ember":   // bara api naik berkelip
                    ps = Make(kind, add, 200);
                    { var m = ps.main; m.gravityModifier = -0.25f; }
                    { var n = ps.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 1.2f; n.quality = ParticleSystemNoiseQuality.Low; }
                    FadeOut(ps, 1f, 0.3f);
                    break;
                case "magic":   // butiran sihir berputar naik
                    ps = Make(kind, add, 200);
                    { var m = ps.main; m.gravityModifier = -0.15f; }
                    { var n = ps.noise; n.enabled = true; n.strength = 0.9f; n.frequency = 2f; n.quality = ParticleSystemNoiseQuality.Low; }
                    FadeOut(ps, 1f, 0f);
                    break;
                case "ring":    // gelombang kejut rebah di tanah
                    ps = Make(kind, ringMat, 60);
                    { var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; r.maxParticleSize = 3f; }
                    FadeOut(ps, 0.15f, 1f);
                    break;
                case "dot":     // butir cahaya diam (orbit jurus siap, serpihan terbentuk)
                    ps = Make(kind, add, 900);
                    FadeOut(ps, 1f, 0.1f);
                    break;
                default:
                    return null;
            }
            ps.Play();
            sys[kind] = ps;
            return ps;
        }

        static void Emit(string kind, Vector3 p, Color c, int n, float speed, float size, float life, float spread = 0.1f, float up = 0.5f)
        {
            var ps = Get(kind);
            if (ps == null) return;
            if (Fx.LowFx) n = Mathf.Max(1, n / 2);
            int cap = Fx.LowFx ? ps.main.maxParticles / 2 : ps.main.maxParticles;
            n = Mathf.Min(n, cap - ps.particleCount);
            if (n <= 0) return;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                var d = Random.insideUnitSphere;
                d.y = Mathf.Abs(d.y) * up + (1f - up) * d.y;
                e.position = p + d * spread;
                e.velocity = d * speed * Random.Range(0.5f, 1.1f);
                e.startColor = Color.Lerp(c, new Color(1f, 1f, 1f, c.a), Random.Range(0f, kind == "smoke" ? 0.08f : 0.25f));
                e.startSize = size * Random.Range(0.6f, 1.3f);
                e.startLifetime = life * Random.Range(0.6f, 1.2f);
                e.rotation = Random.Range(0f, 360f);
                ps.Emit(e, 1);
            }
        }

        // ------------------------------------------------------------ API efek serangan
        public static void Sparks(Vector3 p, Color c, int n = 10, float speed = 3f) => Emit("spark", p, c, n, speed, 0.07f, 0.45f, 0.05f, 0.7f);
        /// <summary>Satu butir cahaya dengan kecepatan tertentu (tanpa acak arah).</summary>
        public static void Dot(Vector3 p, Vector3 vel, Color c, float size, float life)
        {
            var ps = Get("dot");
            if (ps == null) return;
            if (ps.particleCount >= (Fx.LowFx ? 450 : 900)) return;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false, position = p, velocity = vel, startColor = c, startSize = size, startLifetime = life };
            ps.Emit(e, 1);
        }

        public static void Flash(Vector3 p, Color c, float size = 1f) => Emit("flash", p, c, 1, 0f, size, 0.22f, 0f);
        /// <summary>Gelombang kejut: cincin cahaya yang melebar sampai <paramref name="radius"/>.</summary>
        public static void Ring(Vector3 p, Color c, float radius, float life)
        {
            var ps = Get("ring");
            if (ps == null || ps.particleCount >= 60) return;
            c.a = 0.8f;
            ps.Emit(new ParticleSystem.EmitParams { applyShapeToPosition = false, position = p, startColor = c, startSize = radius * 2.2f, startLifetime = life * 1.25f }, 1);
        }
        public static void Smoke(Vector3 p, Color c, int n = 6, float size = 0.5f) => Emit("smoke", p, c, n, 0.7f, size, 1.1f, 0.25f, 0.9f);
        public static void Embers(Vector3 p, Color c, int n = 8) => Emit("ember", p, c, n, 1.2f, 0.06f, 1.0f, 0.2f, 0.9f);
        public static void Magic(Vector3 p, Color c, int n = 10) => Emit("magic", p, c, n, 1.4f, 0.09f, 0.8f, 0.15f, 0.6f);

        /// <summary>Ledakan lengkap: kilat, percikan, bara, asap.</summary>
        public static void Explosion(Vector3 p, float radius)
        {
            if (!Ready) return;
            Flash(p + Vector3.up * 0.2f, new Color(1f, 0.7f, 0.3f), radius * 2.4f);
            Sparks(p + Vector3.up * 0.15f, new Color(1f, 0.75f, 0.35f), 12 + (int)(radius * 10), 4.5f);
            Embers(p, new Color(1f, 0.5f, 0.15f), 8);
            Smoke(p + Vector3.up * 0.1f, new Color(0.35f, 0.32f, 0.3f, 0.7f), 6 + (int)(radius * 4), 0.55f + radius * 0.3f);
        }

        /// <summary>Kepulan debu saat menara dibangun / di-upgrade.</summary>
        public static void BuildPuff(Vector3 p)
        {
            if (!Ready) return;
            var e = new Color(0.78f, 0.68f, 0.52f, 0.75f);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Smoke(p + new Vector3(Mathf.Cos(a) * 0.45f, 0.08f, Mathf.Sin(a) * 0.45f), e, 1, 0.45f);
            }
            Sparks(p + Vector3.up * 0.6f, new Color(1f, 0.88f, 0.45f), 14, 2.5f);
        }

        // ------------------------------------------------------------ suasana
        /// <summary>
        /// Partikel suasana untuk satu level (anak dari <paramref name="parent"/>, ikut hancur bersama level):
        /// daun gugur, debu cahaya di siang hari atau kunang-kunang di peta gelap, dan kabut tipis di tepi peta.
        /// </summary>
        public static void Ambient(Transform parent, Theme th, float halfW, float halfH, string kind = null)
        {
            // kind (ChapterBiome.ambient): daun (bawaan) | debu (sabana) | abu (kawah) | kabut (hutan/rawa/pantai)
            kind = string.IsNullOrEmpty(kind) ? "daun" : kind;
            if (!Init() || Fx.LowFx || parent == null) return;
            bool night = th != null && th.sunIntensity < 0.9f;
            var size = new Vector3(halfW * 2f + 6f, 0f, halfH * 2f + 6f);

            // daun gugur melayang tertiup angin
            var lf = Make("daun", leafMat, 60, parent);
            {
                var m = lf.main; m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); m.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.7f, 0.25f), new Color(0.95f, 0.72f, 0.25f));
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.gravityModifier = 0.02f;
                var em = lf.emission; em.enabled = true; em.rateOverTime = night ? 2f : 4.5f;
                var sh = lf.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x, 0.5f, size.z);
                sh.position = new Vector3(0f, 3.2f, 0f);
                var v = lf.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); v.y = new ParticleSystem.MinMaxCurve(-0.35f, -0.2f); v.z = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
                var n = lf.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.6f; n.quality = ParticleSystemNoiseQuality.Low;
                var rot = lf.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
                if (kind == "debu")       // debu halus melayang rendah, tertiup angin kering
                {
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.72f, 0.52f, 0.55f), new Color(0.95f, 0.85f, 0.65f, 0.4f));
                    m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); m.gravityModifier = 0f;
                    em.rateOverTime = 16f; sh.position = new Vector3(0f, 0.8f, 0f);
                    v.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); v.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
                }
                else if (kind == "abu")   // abu vulkanik jatuh + bara sesekali
                {
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.33f, 0.33f, 0.9f), new Color(1f, 0.45f, 0.15f, 0.9f));
                    m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f); m.gravityModifier = 0.04f;
                    em.rateOverTime = 14f;
                    v.x = new ParticleSystem.MinMaxCurve(0.05f, 0.25f); v.y = new ParticleSystem.MinMaxCurve(-0.5f, -0.3f);
                }
                FadeOut(lf);
            }
            lf.Play();
            lf.Simulate(8f, true, true);   // mulai dengan daun sudah tersebar
            lf.Play();

            // debu cahaya (siang) / kunang-kunang (malam)
            var mt = Make(night ? "kunang" : "debu", add, night ? 70 : 50, parent);
            {
                var m = mt.main; m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
                m.startSize = night ? new ParticleSystem.MinMaxCurve(0.08f, 0.14f) : new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
                m.startColor = night ? new ParticleSystem.MinMaxGradient(new Color(0.75f, 1f, 0.35f), new Color(1f, 0.9f, 0.4f))
                                     : new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.75f, 0.6f), new Color(1f, 0.85f, 0.55f, 0.45f));
                var em = mt.emission; em.enabled = true; em.rateOverTime = night ? 12f : 8f;
                var sh = mt.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x - 4f, 1.2f, size.z - 4f);
                sh.position = new Vector3(0f, night ? 0.6f : 1.0f, 0f);
                var n = mt.noise; n.enabled = true; n.strength = night ? 0.7f : 0.35f; n.frequency = 0.5f; n.quality = ParticleSystemNoiseQuality.Low;
                var col = mt.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                if (night)  // berkelip
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.2f, 0.35f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0.3f, 0.75f), new GradientAlphaKey(0f, 1f) });
                else
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }
            mt.Play();
            mt.Simulate(6f, true, true);
            mt.Play();

            // kabut tipis rendah di tepi peta
            var fg = Make("kabut", alpha, 24, parent);
            {
                Color fc = th != null ? Color.Lerp(th.fog, Color.white, 0.35f) : new Color(0.9f, 0.92f, 0.95f);
                fc.a = (night ? 0.22f : 0.14f) * (kind == "kabut" ? 1.7f : kind == "abu" ? 1.3f : 1f);
                var m = fg.main; m.startLifetime = new ParticleSystem.MinMaxCurve(10f, 14f); m.startSize = new ParticleSystem.MinMaxCurve(3f, 5f);
                m.startColor = fc; m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var em = fg.emission; em.enabled = true; em.rateOverTime = kind == "kabut" ? 3.2f : 1.8f;
                var sh = fg.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x + 6f, 0.2f, size.z + 6f);
                sh.position = new Vector3(0f, 0.4f, 0f);
                var v = fg.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(0.08f, 0.2f); v.y = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0.05f);
                FadeOut(fg, 0.8f, 1.2f);
                var r = fg.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            fg.Play();
            fg.Simulate(12f, true, true);
            fg.Play();
        }

        /// <summary>Bersihkan partikel efek yang masih melayang (pindah layar / akhir battle).</summary>
        public static void Clear()
        {
            foreach (var kv in sys) if (kv.Value != null) kv.Value.Clear();
        }
    }
}
