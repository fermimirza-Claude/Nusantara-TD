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
        public static RenderTexture Atlas;
        static readonly Dictionary<string, Rect> uv = new Dictionary<string, Rect>();
        const int Cols = 8, Rows = 4, Cell = 128;
        public static bool Ready;

        public static Texture2D White, Round, RoundSmall, Star, Heart, Coin, Kepeng, Circle, Glow;

        public static bool Has(string key) => Ready && uv.ContainsKey(key);

        public static void Draw(Rect r, string key)
        {
            if (!Ready || !uv.TryGetValue(key, out var u)) return;
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTextureWithTexCoords(r, Atlas, u, true);
        }

        public static IEnumerator Render(Color clear)
        {
            var keys = new List<string>();
            var objs = new List<GameObject>();
            foreach (var kv in DB.Towers)
            {
                var d = kv.Value;
                objs.Add(Models.Tower(d.kind, 3, 0, out _, out _)); keys.Add("t_" + d.id);
                objs.Add(Models.Tower(d.kind, 5, 1, out _, out _)); keys.Add("t_" + d.id + "_A");
                objs.Add(Models.Tower(d.kind, 5, 2, out _, out _)); keys.Add("t_" + d.id + "_B");
            }
            foreach (var e in DB.EnemyList) { objs.Add(Models.Enemy(e, out _)); keys.Add("e_" + e.id); }
            foreach (var h in DB.Heroes) { objs.Add(Models.Hero(h, out _)); keys.Add("h_" + h.id); }
            objs.Add(Models.Soldier(true, 1, out _)); keys.Add("s_bala");
            objs.Add(Models.Soldier(false, 3, out _)); keys.Add("s_pendekar");
            var orb = new GameObject("orb");
            Models.P(orb.transform, MeshFactory.Ico(1), new Color(0.6f, 0.85f, 1f), Vector3.up * 0.5f, Vector3.one * 0.7f, default(Vector3), 2f);
            Models.P(orb.transform, MeshFactory.Cube(), new Color(1f, 1f, 0.7f), Vector3.up * 0.5f, new Vector3(0.12f, 1.1f, 0.12f), new Vector3(0, 0, 25), 3f);
            objs.Add(orb); keys.Add("s_petir");

            Atlas = new RenderTexture(Cols * Cell, Rows * Cell, 16, RenderTextureFormat.ARGB32) { name = "IconAtlas", antiAliasing = 2 };
            Atlas.Create();

            var camGo = new GameObject("IconCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Rows * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = clear;
            cam.targetTexture = Atlas;
            cam.aspect = Cols / (float)Rows;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;
            cam.depth = -50;
            Quaternion rot = Quaternion.Euler(18f, 0f, 0f);
            Vector3 camPos = new Vector3(0, -1000f, 0);
            cam.transform.SetPositionAndRotation(camPos, rot);

            for (int i = 0; i < objs.Count && i < Cols * Rows; i++)
            {
                int cx = i % Cols, cy = i / Cols;
                var o = objs[i].transform;
                o.rotation = rot * Quaternion.Euler(-18f, 25f, 0f);
                // normalisasi ukuran
                var rends = o.GetComponentsInChildren<Renderer>();
                Bounds bnd = new Bounds(o.position, Vector3.zero);
                bool first = true;
                foreach (var r in rends) { if (first) { bnd = r.bounds; first = false; } else bnd.Encapsulate(r.bounds); }
                float size = Mathf.Max(bnd.size.x, bnd.size.y, bnd.size.z);
                float s = 0.82f / Mathf.Max(0.01f, size);
                o.localScale *= s;
                Vector3 centerOffset = (bnd.center - o.position) * s;
                Vector3 local = new Vector3(cx + 0.5f - Cols * 0.5f, Rows * 0.5f - cy - 0.5f, 10f);
                o.position = camPos + rot * local - centerOffset;
                foreach (var r in rends) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // UV (DrawTextureWithTexCoords: asal di kiri-bawah)
                uv[keys[i]] = new Rect(cx / (float)Cols, 1f - (cy + 1) / (float)Rows, 1f / Cols, 1f / Rows);
            }

            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            yield return null;
            yield return new WaitForEndOfFrame();
            cam.enabled = false;
            RenderSettings.fog = fog;
            Object.Destroy(camGo);
            foreach (var o in objs) Object.Destroy(o);
            Ready = true;
        }

        // ------------------------------------------------------------ tekstur prosedural
        public static void MakeTextures()
        {
            if (White != null) return;
            White = Solid(Color.white);
            Round = Rounded(48, 14);
            RoundSmall = Rounded(24, 7);
            Circle = Shape(64, (x, y) => SdCircle(x, y, 0.47f));
            Star = Shape(64, (x, y) => SdStar(x, y));
            Heart = Shape(64, (x, y) => SdHeart(x, y));
            Coin = Shape(64, (x, y) => SdCircle(x, y, 0.46f));
            Kepeng = Shape(64, (x, y) => Mathf.Max(SdCircle(x, y, 0.46f), -(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.12f)));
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
