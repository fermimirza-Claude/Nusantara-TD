using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Membuat ikon UI dengan merender model 3D ke satu atlas RenderTexture saat game mulai,
    /// plus tekstur prosedural (bintang, hati, koin, kepeng, sudut membulat) untuk IMGUI.
    /// </summary>
    public static class Icons
    {
        /// <summary>
        /// Atlas ikon sebagai Texture2D biasa (bukan RenderTexture): isinya tidak hilang saat aplikasi masuk background
        /// di Android, dan tidak bergantung pada dukungan MSAA render texture di GPU.
        /// </summary>
        public static Texture2D Atlas;
        static readonly Dictionary<string, Rect> uv = new Dictionary<string, Rect>();
        static readonly HashSet<string> bad = new HashSet<string>();
        const int Cols = 10;   // 56 ikon (12 menara, 21 musuh, 20 hero, 3 mantra) -> 10 x 6 sel
        static int Rows = 5;   // dihitung dari jumlah ikon (menara, musuh termasuk 10 boss provinsi, hero, mantra)
        /// <summary>Piksel per sel. Dirender 192 px lalu diperkecil lewat mipmap = supersampling, tajam tanpa MSAA.</summary>
        const int Cell = 192;
        public static bool Ready;
        public static int BadCount => bad.Count;

        public static Texture2D White, Round, RoundSmall, Star, Heart, Coin, Kepeng, Circle, Glow;

        public static bool Has(string key) => Ready && uv.ContainsKey(key) && !bad.Contains(key);

        public static void Draw(Rect r, string key)
        {
            if (Event.current.type != EventType.Repaint) return;
            float d = Mathf.Min(r.width, r.height);      // ikon selalu persegi: tidak gepeng di kotak lebar
            var q = new Rect(r.center.x - d * 0.5f, r.center.y - d * 0.5f, d, d);
            if (Has(key)) { GUI.DrawTextureWithTexCoords(q, Atlas, uv[key], true); return; }
            DrawFallback(r, key);
        }

        /// <summary>Cadangan bila ikon belum siap / gagal dirender: lingkaran berwarna khas + huruf awal nama.</summary>
        static void DrawFallback(Rect r, string key)
        {
            if (Circle == null) return;
            FallbackInfo(key, out Color c, out string letter);
            float d = Mathf.Min(r.width, r.height) * 0.8f;
            var cr = new Rect(r.center.x - d / 2, r.center.y - d / 2, d, d);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(cr, Circle, ScaleMode.StretchToFill, true);
            GUI.color = old;
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.Max(10, Mathf.RoundToInt(d * 0.5f)) };
            st.normal.textColor = Color.white;
            GUI.Label(cr, letter, st);
        }

        static void FallbackInfo(string key, out Color c, out string letter)
        {
            c = new Color(0.45f, 0.35f, 0.25f); letter = "?";
            if (key.StartsWith("e_"))
            {
                var e = DB.Enemy(key.Substring(2));
                c = Color.Lerp(e.c1, e.c2, 0.5f); letter = e.name.Substring(0, 1);
            }
            else if (key.StartsWith("h_"))
            {
                var h = DB.Hero(key.Substring(2));
                c = h.c1; letter = h.name.Substring(0, 1);
            }
            else if (key.StartsWith("t_"))
            {
                foreach (var t in DB.Towers.Values)
                    if (key.StartsWith("t_" + t.id)) { c = t.color; letter = t.name.Substring(0, 1); }
            }
            else if (key == "s_petir") { c = new Color(0.4f, 0.65f, 1f); letter = "P"; }
            else if (key == "s_bala") { c = new Color(0.55f, 0.42f, 0.25f); letter = "B"; }
            else if (key == "s_pendekar") { c = new Color(0.7f, 0.2f, 0.18f); letter = "P"; }
        }

        public static IEnumerator Render(Color clear)
        {
            Ready = false;
            var keys = new List<string>();
            var objs = new List<GameObject>();
            foreach (var kv in DB.Towers)
            {
                var d = kv.Value;
                objs.Add(Models.Tower(d.kind, 3, 0, out _, out _)); keys.Add("t_" + d.id);
                objs.Add(Models.Tower(d.kind, 5, 1, out _, out _)); keys.Add("t_" + d.id + "_A");
                objs.Add(Models.Tower(d.kind, 5, 2, out _, out _)); keys.Add("t_" + d.id + "_B");
            }
            Models.NoGlow = true;   // ikon: tanpa aura/efek muncul
            foreach (var e in DB.EnemyList) { objs.Add(Models.Enemy(e, out _)); keys.Add("e_" + e.id); }
            foreach (var h in DB.Heroes) { objs.Add(Models.Hero(h, out _)); keys.Add("h_" + h.id); }
            objs.Add(Models.Soldier(true, 1, out _)); keys.Add("s_bala");
            objs.Add(Models.Soldier(false, 3, out _)); keys.Add("s_pendekar");
            Models.NoGlow = false;
            var orb = new GameObject("orb");
            Models.P(orb.transform, MeshFactory.Ico(1), new Color(0.6f, 0.85f, 1f), Vector3.up * 0.5f, Vector3.one * 0.7f, default(Vector3), 2f);
            Models.P(orb.transform, MeshFactory.Cube(), new Color(1f, 1f, 0.7f), Vector3.up * 0.5f, new Vector3(0.12f, 1.1f, 0.12f), new Vector3(0, 0, 25), 3f);
            objs.Add(orb); keys.Add("s_petir");

            Rows = Mathf.Max(1, (objs.Count + Cols - 1) / Cols);
            int w = Cols * Cell, hgt = Rows * Cell;
            // Tanpa MSAA (antiAliasing = 1): beberapa GPU Android gagal me-resolve MSAA render texture -> ikon hitam.
            var rt = new RenderTexture(w, hgt, 24, RenderTextureFormat.ARGB32) { name = "IconRT", antiAliasing = 1 };
            rt.Create();

            var camGo = new GameObject("IconCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Rows * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = clear;
            cam.targetTexture = rt;
            cam.aspect = Cols / (float)Rows;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;
            cam.depth = -50;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            Quaternion rot = Quaternion.Euler(18f, 0f, 0f);
            Vector3 camPos = new Vector3(0, -1000f, 0);
            cam.transform.SetPositionAndRotation(camPos, rot);

            for (int i = 0; i < objs.Count && i < Cols * Rows; i++)
            {
                int cx = i % Cols, cy = i / Cols;
                var o = objs[i].transform;
                bool character = keys[i].StartsWith("h_") || keys[i].StartsWith("e_") || keys[i] == "s_bala" || keys[i] == "s_pendekar";
                bool hdCharacter = false;
                if (character)
                    foreach (var child in o.GetComponentsInChildren<Transform>())
                        if (child.name.StartsWith("HD_")) { hdCharacter = true; break; }
                // FBX karakter hasil import menghadap +Z; prosedural tetap -Z.
                o.rotation = rot * Quaternion.Euler(-18f, hdCharacter ? 205f : 25f, 0f);
                var rends = o.GetComponentsInChildren<Renderer>();
                Bounds bnd = new Bounds(o.position, Vector3.zero);
                bool first = true;
                foreach (var r in rends) { if (first) { bnd = r.bounds; first = false; } else bnd.Encapsulate(r.bounds); }
                float size = Mathf.Max(bnd.size.x, bnd.size.y, bnd.size.z);
                float sc = 0.82f / Mathf.Max(0.01f, size);
                o.localScale *= sc;
                Vector3 centerOffset = (bnd.center - o.position) * sc;
                Vector3 local = new Vector3(cx + 0.5f - Cols * 0.5f, Rows * 0.5f - cy - 0.5f, 10f);
                o.position = camPos + rot * local - centerOffset;
                foreach (var r in rends) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                uv[keys[i]] = new Rect(cx / (float)Cols, 1f - (cy + 1) / (float)Rows, 1f / Cols, 1f / Rows);
            }

            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var prevRp = Gfx.PushHigh();   // grafis Rendah memakai skala render 0.8 -> render ikon di aset Tinggi agar tetap tajam
            yield return null;
            yield return new WaitForEndOfFrame();

            // Salin ke Texture2D bermipmap (tajam saat diperkecil, tidak hilang saat context GPU di-reset)
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, true) { name = "IconAtlas", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1, hideFlags = HideFlags.DontSave };
            tex.ReadPixels(new Rect(0, 0, w, hgt), 0, 0, false);
            tex.Apply(true, false);
            RenderTexture.active = prev;

            cam.targetTexture = null;
            cam.enabled = false;
            RenderSettings.fog = fog;
            Gfx.Restore(prevRp);
            Object.Destroy(camGo);
            rt.Release();
            Object.Destroy(rt);
            foreach (var o in objs) Object.Destroy(o);

            if (Atlas != null) Object.Destroy(Atlas);
            Atlas = tex;
            Validate(keys);
            CropTight(keys);
            Ready = true;
            if (bad.Count > 0) Debug.LogWarning("[NusantaraTD] " + bad.Count + " ikon gagal dirender (hitam/kosong), memakai ikon cadangan: " + string.Join(", ", bad));
        }

        /// <summary>
        /// Rapatkan UV tiap ikon ke gambar yang benar-benar terisi. Batas (bounds) model beranimasi jauh lebih besar dari posenya,
        /// sehingga tanpa ini karakter tampak mungil di kotaknya. Hero dipotong setengah badan ala potret.
        /// </summary>
        static void CropTight(List<string> keys)
        {
            var px = Atlas.GetPixels32(0);
            int w = Atlas.width, h = Atlas.height;
            foreach (var k in keys)
            {
                if (bad.Contains(k)) continue;
                var r = uv[k];
                int cx = Mathf.RoundToInt(r.x * w), cy = Mathf.RoundToInt(r.y * h);
                int x0 = Cell, x1 = -1, y0 = Cell, y1 = -1;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        if (px[(cy + y) * w + cx + x].a < 40) continue;
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
                if (x1 < x0) continue;
                float bw = x1 - x0 + 1, bh = y1 - y0 + 1, side = Mathf.Max(bw, bh), midX = (x0 + x1) * 0.5f, midY = (y0 + y1) * 0.5f;
                if (k.StartsWith("h_") && bh > bw * 0.9f)
                {
                    side = bh * 0.66f;                       // kepala sampai pinggul
                    midY = y1 + 1 - side * 0.5f;
                    float sum = 0f; int n = 0;               // pusat datar = badan (rata-rata), bukan ujung senjata
                    for (int y = Mathf.Max(0, (int)(y1 - side)); y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                            if (px[(cy + y) * w + cx + x].a >= 40) { sum += x; n++; }
                    if (n > 0) midX = sum / n;
                }
                side = Mathf.Min(side * 1.06f, Cell);
                // tetap di dalam sel sendiri agar ikon tetangga tidak ikut terlihat
                float ux = Mathf.Clamp(midX - side * 0.5f, 0f, Cell - side), uy = Mathf.Clamp(midY - side * 0.5f, 0f, Cell - side);
                uv[k] = new Rect((cx + ux) / w, (cy + uy) / h, side / w, side / h);
            }
        }

        /// <summary>Periksa tiap sel: ikon yang kosong (transparan) atau hitam pekat ditandai rusak -> pakai cadangan.</summary>
        static void Validate(List<string> keys)
        {
            bad.Clear();
            var px = Atlas.GetPixels32(0);
            int w = Atlas.width;
            foreach (var k in keys)
            {
                var r = uv[k];
                int x0 = Mathf.RoundToInt(r.x * w), y0 = Mathf.RoundToInt(r.y * Atlas.height);
                int opaque = 0, lit = 0, samples = 0;
                for (int y = y0 + Cell / 8; y < y0 + Cell * 7 / 8; y += 6)
                    for (int x = x0 + Cell / 8; x < x0 + Cell * 7 / 8; x += 6)
                    {
                        var c = px[y * w + x];
                        samples++;
                        if (c.a > 200) { opaque++; if (c.r + c.g + c.b > 60) lit++; }
                    }
                // kosong (<3% piksel model) atau hampir semua piksel model hitam = gagal
                if (opaque < samples * 0.03f || lit < opaque * 0.2f) bad.Add(k);
            }
        }

        // ------------------------------------------------------------ tekstur prosedural
        public static void MakeTextures()
        {
            if (White != null) return;
            White = Solid(Color.white);
            Round = Rounded(48, 14);
            RoundSmall = Rounded(24, 7);
            Circle = Shape(64, (x, y) => SdCircle(x, y, 0.47f));
            Star = Relief(96, (x, y) => SdStar(x, y));
            Heart = Relief(96, (x, y) => SdHeart(x, y));
            Coin = Relief(96, (x, y) => SdCircle(x, y, 0.46f), true);
            Kepeng = Relief(96, (x, y) => Mathf.Max(SdCircle(x, y, 0.46f), -(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.12f)), true);
            Glow = Shape(64, (x, y) => SdCircle(x, y, 0.1f), 0.4f);
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        static Texture2D Rounded(int size, int radius)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        delegate float Sdf(float x, float y);

        static Texture2D Shape(int size, Sdf f, float soft = 0f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float px = 1f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size - 0.5f, v = (y + 0.5f) / size - 0.5f;
                    float d = f(u, v);
                    float a = soft > 0 ? Mathf.Clamp01(1f - d / soft) : Mathf.Clamp01(0.5f - d / px);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            return t;
        }

        // Relief monokrom: tint UI tetap menentukan warna, sementara tepi dan kilau
        // memberi bentuk medali/permata pada ikon tanpa sprite tambahan.
        static Texture2D Relief(int size, Sdf f, bool coin = false)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float px = 1f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size - 0.5f, v = (y + 0.5f) / size - 0.5f;
                    float d = f(u, v);
                    float a = Mathf.Clamp01(0.5f - d / px);
                    float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(-d / 0.065f));
                    float light = Mathf.Clamp01(0.67f + v * 0.42f - u * 0.16f);
                    float shine = Mathf.Exp(-((u + 0.16f) * (u + 0.16f) + (v - 0.2f) * (v - 0.2f)) * 19f) * 0.27f;
                    float value = Mathf.Clamp01(light + shine - edge * 0.30f);
                    if (coin)
                    {
                        float radius = Mathf.Sqrt(u * u + v * v);
                        float ring = 1f - Mathf.Clamp01(Mathf.Abs(radius - 0.37f) / 0.025f);
                        value = Mathf.Clamp01(value + ring * (v > 0 ? 0.24f : -0.18f));
                    }
                    t.SetPixel(x, y, new Color(value, value, value, a));
                }
            t.Apply(false, true);
            return t;
        }

        static float SdCircle(float x, float y, float r) => Mathf.Sqrt(x * x + y * y) - r;

        static float SdStar(float x, float y)
        {
            // titik di dalam bintang 5 sudut (uji poligon) -> jarak kasar
            float ang = Mathf.Atan2(y, x) + Mathf.PI / 2f;
            float seg = Mathf.PI * 2f / 5f;
            float a = Mathf.Repeat(ang, seg) - seg / 2f;
            float r = Mathf.Sqrt(x * x + y * y);
            float outer = 0.48f, inner = 0.2f;
            float k = Mathf.Abs(a) / (seg / 2f);
            float edge = Mathf.Lerp(outer, inner, k);
            return r - edge;
        }

        static float SdHeart(float x, float y)
        {
            x *= 2.4f; y = y * 2.4f + 0.15f;
            float v = Mathf.Pow(x * x + y * y - 1f, 3f) - x * x * y * y * y;
            return v > 0 ? 0.02f : -0.02f;
        }
    }
}
