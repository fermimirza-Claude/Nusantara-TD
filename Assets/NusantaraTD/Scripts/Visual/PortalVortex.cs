using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Pusaran gaib portal musuh: dua cakram spiral aditif tegak yang berputar berlawanan arah (selalu menghadap
    /// kamera pada sumbu Y), inti cahaya berdenyut dengan "riak" skala (kesan distorsi), dan butir cahaya yang
    /// tersedot berputar ke pusat. Semua mesh/material dibuat sekali; tanpa partikel/URP hanya inti emisif.
    /// </summary>
    public class PortalVortex : MonoBehaviour
    {
        public Color colA = new Color(0.62f, 0.25f, 1f, 0.95f);
        public Color colB = new Color(1f, 0.3f, 0.55f, 0.8f);
        public float size = 1.5f;

        Transform discA, discB, core, cam;
        float t, emitT;
        static Texture2D swirlTex;

        /// <summary>Tekstur spiral 4 lengan dengan tepi lembut (dibuat sekali, 128 px).</summary>
        static Texture2D SwirlTex
        {
            get
            {
                if (swirlTex != null) return swirlTex;
                const int n = 128;
                swirlTex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "NTD_Swirl", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(u * u + v * v);
                        float ang = Mathf.Atan2(v, u);
                        float arms = 0.5f + 0.5f * Mathf.Sin(ang * 4f + d * 11f);
                        arms = Mathf.Pow(arms, 3f);
                        float fall = Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 4f);
                        float glow = Mathf.Clamp01(1f - d * 2.2f);
                        float a = Mathf.Clamp01(arms * fall * 1.4f + glow * glow * 0.9f);
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                swirlTex.SetPixels32(px);
                swirlTex.Apply(true, true);
                return swirlTex;
            }
        }

        Transform Quad(string name, Material m, float s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * s;
            go.AddComponent<MeshFilter>().sharedMesh = CharFx.UpQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        void Start()
        {
            var ma = CharFx.Additive(SwirlTex, colA);
            var mb = CharFx.Additive(SwirlTex, colB);
            var mc = CharFx.Additive(CharFx.AuraTex, new Color(1f, 0.75f, 1f, 0.7f));
            if (ma != null && mb != null)
            {
                discA = Quad("PusaranA", ma, size);
                discB = Quad("PusaranB", mb, size * 0.72f);
                if (mc != null) core = Quad("Inti", mc, size * 0.45f);
            }
            else
            {
                // cadangan (grafis Rendah / tanpa partikel): inti emisif sederhana
                var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(transform, false);
                c.transform.localScale = Vector3.one * size * 0.35f;
                c.GetComponent<MeshRenderer>().sharedMaterial = Mat.Get(colA, 2.4f);
                core = c.transform;
            }
            var cm = Camera.main;
            if (cm != null) cam = cm.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            // menghadap kamera tetapi tetap tegak
            if (cam != null)
            {
                Vector3 f = transform.position - cam.position; f.y = 0f;
                if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            }
            // riak: skala bergoyang tak seragam -> kesan udara terdistorsi
            float w1 = 1f + Mathf.Sin(t * 3.1f) * 0.05f, w2 = 1f + Mathf.Sin(t * 2.3f + 1f) * 0.05f;
            if (discA != null) { discA.localRotation = Quaternion.Euler(0, 0, t * 70f); discA.localScale = new Vector3(size * w1, size * w2, 1f); }
            if (discB != null) { discB.localRotation = Quaternion.Euler(0, 0, -t * 110f); discB.localScale = new Vector3(size * 0.72f * w2, size * 0.72f * w1, 1f); }
            if (core != null) core.localScale = Vector3.one * size * (0.42f + 0.08f * Mathf.Sin(t * 5.3f));
            // butir cahaya tersedot berputar ke pusat
            if (CharFx.On && Particles.Ready)
            {
                emitT -= dt;
                if (emitT <= 0f)
                {
                    emitT = 0.07f;
                    float a = Random.value * Mathf.PI * 2f, r = size * 0.75f;
                    Vector3 off = transform.right * Mathf.Cos(a) * r + Vector3.up * Mathf.Sin(a) * r;
                    Vector3 tang = Vector3.Cross(transform.forward, off).normalized;
                    Vector3 vel = -off * 1.3f + tang * 1.1f;
                    Particles.Dot(transform.position + off, vel, Color.Lerp(colA, colB, Random.value), 0.07f, 0.6f);
                }
            }
        }
    }
}
