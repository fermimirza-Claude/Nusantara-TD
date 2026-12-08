using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Efek visual ringan (ledakan, serpihan, petir, gelombang kejut, teks melayang) dengan pooling.</summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        class Item
        {
            public Transform t;
            public float life, max;
            public Vector3 vel;
            public Vector3 baseScale;
            public int mode; // 0 = mengembang lalu mengecil, 1 = serpihan, 2 = petir (mengecil), 3 = cincin mengembang
        }

        public class FloatText
        {
            public Vector3 pos;
            public string text;
            public Color color;
            public float life;
            public float size;
            public bool minor;
            public float age;          // detik sejak muncul (animasi pop di UI)
            public Vector3 drift;      // arah lengkung (kiri/kanan bergantian agar angka tidak bertumpuk)
        }

        int driftSide = 1;

        readonly List<Item> items = new List<Item>();
        readonly Dictionary<string, Stack<Transform>> pool = new Dictionary<string, Stack<Transform>>();
        public readonly List<FloatText> texts = new List<FloatText>();
        public static bool DamageNumbers = true;
        /// <summary>Mode grafis rendah: serpihan dikurangi separuh.</summary>
        public static bool LowFx;

        // Batas teks melayang: setiap teks = 2 GUI.Label (bayangan + isi) per frame, mahal di HP saat gelombang besar.
        public const int MaxTexts = 28;            // total di layar
        public const int MaxMinorPerFrame = 3;     // angka damage baru per frame
        public const int MaxTextsLow = 16;
        int textFrame, minorThisFrame;

        void Awake() { I = this; }

        Transform Get(string key, Mesh mesh, Color c, float glow)
        {
            string k = key + ColorUtility.ToHtmlStringRGB(c) + glow;
            if (pool.TryGetValue(k, out var st) && st.Count > 0)
            {
                var t = st.Pop();
                t.gameObject.SetActive(true);
                return t;
            }
            var tr = Models.P(transform, mesh, c, Vector3.zero, Vector3.one, default(Vector3), glow);
            tr.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.name = k;
            return tr;
        }

        void Release(Item it)
        {
            it.t.gameObject.SetActive(false);
            if (!pool.TryGetValue(it.t.name, out var st)) { st = new Stack<Transform>(); pool[it.t.name] = st; }
            st.Push(it.t);
        }

        public void Burst(Vector3 pos, Color c, float radius, float dur = 0.35f)
        {
            var t = Get("burst", MeshFactory.Ico(1), c, 1.6f);
            t.position = pos;
            t.rotation = Random.rotation;
            items.Add(new Item { t = t, life = dur, max = dur, mode = 0, baseScale = Vector3.one * radius * 2f });
            // partikel: kilat lembut + percikan; ledakan besar ditambah asap & bara
            if (Particles.Ready)
            {
                Particles.Flash(pos, c, radius * 1.8f);
                Particles.Sparks(pos, c, 5 + Mathf.RoundToInt(radius * 8f), 2.2f + radius * 2f);
                if (radius >= 0.9f)
                {
                    Particles.Smoke(pos, new Color(0.38f, 0.35f, 0.33f, 0.65f), 3 + Mathf.RoundToInt(radius * 2f), 0.4f + radius * 0.25f);
                    if (c.r > 0.8f && c.g < 0.75f && c.b < 0.5f) Particles.Embers(pos, new Color(1f, 0.55f, 0.15f), 6);
                }
            }
        }

        public void Debris(Vector3 pos, Color c, int n, float speed = 3f, float size = 0.09f)
        {
            if (Particles.Ready && n >= 8) Particles.Smoke(pos, new Color(c.r * 0.6f + 0.3f, c.g * 0.6f + 0.28f, c.b * 0.6f + 0.25f, 0.55f), n / 4, 0.35f);
            if (LowFx) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                var t = Get("deb", MeshFactory.Cube(), c, 0f);
                t.position = pos;
                t.rotation = Random.rotation;
                var v = Random.insideUnitSphere * speed;
                v.y = Mathf.Abs(v.y) + speed * 0.6f;
                float l = Random.Range(0.4f, 0.8f);
                items.Add(new Item { t = t, life = l, max = l, vel = v, mode = 1, baseScale = Vector3.one * size * Random.Range(0.7f, 1.3f) });
            }
        }

        public void Shockwave(Vector3 pos, Color c, float radius, float dur = 0.4f)
        {
            var t = Get("ring", MeshFactory.Ring(0.8f, 32), c, 1.5f);
            t.position = pos + Vector3.up * 0.05f;
            t.rotation = Quaternion.identity;
            items.Add(new Item { t = t, life = dur, max = dur, mode = 3, baseScale = new Vector3(radius * 2f, 1f, radius * 2f) });
            if (Particles.Ready) Particles.Magic(pos + Vector3.up * 0.2f, c, 6 + Mathf.RoundToInt(radius * 4f));
        }

        public void Lightning(Vector3 a, Vector3 b, Color c)
        {
            if (Particles.Ready) { Particles.Flash(b, c, 0.9f); Particles.Sparks(b, c, 6, 3f); }
            int segs = 5;
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)segs);
                if (i < segs) p += Random.insideUnitSphere * 0.18f;
                var t = Get("bolt", MeshFactory.Cube(), c, 2.5f);
                Vector3 d = p - prev;
                t.position = (p + prev) * 0.5f;
                t.rotation = Quaternion.LookRotation(d.sqrMagnitude > 0.0001f ? d : Vector3.forward);
                items.Add(new Item { t = t, life = 0.18f, max = 0.18f, mode = 2, baseScale = new Vector3(0.05f, 0.05f, d.magnitude) });
                prev = p;
            }
        }

        /// <summary>
        /// Teks melayang. <paramref name="minor"/> = angka damage/"Hindar!": dibatasi per frame dan dibuang lebih dulu.
        /// Teks penting (emas, "BEKU!", "MENGAMUK!") selalu tampil; bila penuh, teks minor tertua digeser keluar.
        /// </summary>
        public void Text(Vector3 pos, string text, Color c, float size = 1f, bool minor = false)
        {
            if (textFrame != Time.frameCount) { textFrame = Time.frameCount; minorThisFrame = 0; }
            int cap = LowFx ? MaxTextsLow : MaxTexts;
            if (minor)
            {
                if (minorThisFrame >= MaxMinorPerFrame || texts.Count >= cap) return;
                minorThisFrame++;
            }
            else if (texts.Count >= cap)
            {
                int idx = texts.FindIndex(t => t.minor);
                texts.RemoveAt(idx >= 0 ? idx : 0);
            }
            driftSide = -driftSide;
            var drift = new Vector3(driftSide * Random.Range(0.35f, 0.75f), 0f, Random.Range(-0.15f, 0.15f));
            texts.Add(new FloatText { pos = pos, text = text, color = c, life = 1f, size = size, minor = minor, drift = minor ? drift : drift * 0.25f });
        }

        public void ClearAll()
        {
            foreach (var it in items) Release(it);
            items.Clear();
            texts.Clear();
            Particles.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                it.life -= dt;
                float k = 1f - Mathf.Clamp01(it.life / it.max); // 0 -> 1
                switch (it.mode)
                {
                    case 0:
                        float s = k < 0.3f ? k / 0.3f : 1f - (k - 0.3f) / 0.7f;
                        it.t.localScale = it.baseScale * Mathf.Max(0.01f, s);
                        break;
                    case 1:
                        it.vel += Vector3.down * 12f * dt;
                        it.t.position += it.vel * dt;
                        if (it.t.position.y < 0.03f) { it.t.position = new Vector3(it.t.position.x, 0.03f, it.t.position.z); it.vel *= 0.3f; }
                        it.t.localScale = it.baseScale * (1f - k * 0.8f);
                        break;
                    case 2:
                        it.t.localScale = new Vector3(it.baseScale.x * (1f - k), it.baseScale.y * (1f - k), it.baseScale.z);
                        break;
                    case 3:
                        it.t.localScale = new Vector3(it.baseScale.x * (0.2f + 0.8f * k), 1f, it.baseScale.z * (0.2f + 0.8f * k));
                        break;
                }
                if (it.life <= 0f) { Release(it); items.RemoveAt(i); }
            }
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                var t = texts[i];
                t.life -= dt;
                t.age += dt;
                // lengkung: naik cepat lalu melambat (gravitasi ringan) sambil bergeser ke samping
                float up = Mathf.Max(0.15f, 2.1f - t.age * 3.2f);
                t.pos += (Vector3.up * up + t.drift * Mathf.Max(0f, 1f - t.age * 1.4f)) * dt;
                if (texts[i].life <= 0) texts.RemoveAt(i);
            }
        }
    }
}
