using System;
using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    public enum GlowKind { Hero, Unit, Enemy, Boss }

    /// <summary>
    /// Efek energi satu karakter (dipasang Models pada model HD):
    /// - cincin aura bermotif kawung berputar di bawah kaki (hero emas, prajurit perak, boss merah),
    /// - jejak tebasan saat menyerang jarak dekat,
    /// - terbentuk dari serpihan cahaya saat muncul & terurai jadi bara saat mati (shader karakter, _DISSOLVE),
    /// - riak perisai energi + kilat saat kena pukul,
    /// - butir cahaya mengorbit saat jurus siap & segel menyala di atas kepala saat jurus aktif.
    /// Efek mahal mengikuti <see cref="CharFx.On"/> (mati di grafis Rendah); aura, tebasan & segel tetap (1 quad).
    /// </summary>
    public class CharGlow : MonoBehaviour
    {
        public GlowKind kind;
        public Color energy = Color.white;
        public float radius = 0.45f, height = 1.1f;
        /// <summary>Diisi hero tiap frame: butir cahaya mengorbit selama jurus siap.</summary>
        [NonSerialized] public bool skillReady;

        Renderer[] rends;
        Material[][] baseMats, dissolveMats;
        MaterialPropertyBlock mpb;
        bool mpbActive;

        Transform aura, slash, seal;
        Renderer slashR, sealR;
        static MaterialPropertyBlock fxMpb;
        float slashT, sealT, sealDur, hitT, flashT, orbitT, orbitA, auraSpin;
        float slashAngle, slashSide;
        float dissolve = 0f, dissolveDir, dissolveSpeed;
        Action dissolveDone;
        bool dissolving;
        static Camera cam;

        static readonly int HitId = Shader.PropertyToID("_Hit"), DissolveId = Shader.PropertyToID("_Dissolve"),
            BaseColorId = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        /// <summary>Pasang efek energi pada akar karakter. Hanya untuk model HD (bukan model prosedural).</summary>
        public static CharGlow Attach(Transform root, GlowKind kind, Color energy, float radius)
        {
            var g = root.gameObject.AddComponent<CharGlow>();
            g.kind = kind; g.energy = energy; g.radius = radius;
            g.Setup();
            return g;
        }

        void Setup()
        {
            var list = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r is SkinnedMeshRenderer || r is MeshRenderer) list.Add(r);
            rends = list.ToArray();
            baseMats = new Material[rends.Length][];
            float top = 0f;
            for (int i = 0; i < rends.Length; i++)
            {
                baseMats[i] = rends[i].sharedMaterials;
                top = Mathf.Max(top, rends[i].bounds.max.y - transform.position.y);
            }
            if (top > 0.2f) height = top;
            mpb = new MaterialPropertyBlock();

            // cincin aura
            Color ac = kind == GlowKind.Hero ? CharFx.Gold : kind == GlowKind.Unit ? CharFx.Silver : kind == GlowKind.Boss ? CharFx.Blood : Color.clear;
            if (ac.a > 0f)
            {
                var m = CharFx.Additive(CharFx.AuraTex, new Color(ac.r, ac.g, ac.b, kind == GlowKind.Unit ? 0.55f : 0.8f));
                if (m != null)
                {
                    aura = Quad("Aura", CharFx.FlatQuad, m, out _);
                    aura.localPosition = new Vector3(0f, 0.03f, 0f);
                    aura.localScale = Vector3.one * radius * 2.2f;
                }
            }
            // Quad tebasan dibuat saat serangan pertama: musuh tanpa serangan melee tidak membayar GameObject.
            if (kind == GlowKind.Hero)
            {
                var gm = CharFx.Additive(CharFx.SealTex, Color.white);
                if (gm != null) { seal = Quad("Segel", CharFx.UpQuad, gm, out sealR); seal.gameObject.SetActive(false); }
            }
            Atmos.Blob(transform, radius * (kind == GlowKind.Boss ? 1.3f : 1.1f), 0.5f);   // kaki menapak tanah
            OnEnable();   // kemunculan pertama juga terbentuk dari cahaya
        }

        Transform Quad(string name, Mesh mesh, Material m, out Renderer rend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            rend = r;
            return go.transform;
        }

        void OnEnable()
        {
            // muncul / bangkit kembali: tubuh terbentuk dari serpihan cahaya
            if (rends != null && CharFx.On && Mat.CharReady) Dissolve(false, kind == GlowKind.Enemy ? 0.45f : 0.6f, null);
        }

        void OnDisable()
        {
            if (dissolving) { dissolving = false; RestoreMats(); }
            hitT = flashT = 0f;
            ApplyMpb();
            if (slash != null) slash.gameObject.SetActive(false);
            if (seal != null) seal.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ API
        /// <summary>Kena pukul: kilat putih singkat + riak perisai energi (heksagon) di permukaan.</summary>
        public void Hit(bool white = true)
        {
            if (flashT > 0.05f) return;
            hitT = 1f;
            if (white) flashT = 0.08f;
            ApplyMpb();
        }

        /// <summary>Jejak tebasan di depan karakter (arah serangan = -Z lokal).</summary>
        public void Slash()
        {
            if (slash == null)
            {
                var sm = CharFx.Additive(CharFx.SlashTex, Color.white);
                if (sm == null) return;
                slash = Quad("Tebasan", CharFx.UpQuad, sm, out slashR);
            }
            slash.gameObject.SetActive(true);
            slashT = 0.2f;
            slashSide = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            slashAngle = slashSide * UnityEngine.Random.Range(15f, 40f);
            slash.localPosition = new Vector3(0f, height * 0.5f, -radius * 0.85f);
            TickSlash(0f);
            if (kind == GlowKind.Hero && CharFx.On && Particles.Ready)
                Particles.Sparks(slash.position, energy, 4, 2.1f);
        }

        /// <summary>Segel jurus menyala di atas kepala selama <paramref name="dur"/> detik.</summary>
        public void ShowSeal(float dur)
        {
            if (seal == null) return;
            seal.gameObject.SetActive(true);
            sealT = sealDur = Mathf.Max(1.2f, dur);
            if (CharFx.On && Particles.Ready)
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Particles.Dot(transform.position + Vector3.up * 0.1f + d * radius, d * 1.4f + Vector3.up * 1.6f, energy, 0.08f, 0.6f);
                }
        }

        /// <summary>
        /// Terurai (out) menjadi bara atau terbentuk (in) dari serpihan cahaya. <paramref name="done"/> dipanggil saat
        /// selesai. Tanpa shader karakter / grafis Rendah: langsung selesai.
        /// </summary>
        public void Dissolve(bool outward, float dur, Action done)
        {
            if (!CharFx.On || !Mat.CharReady || rends == null) { done?.Invoke(); return; }
            if (!dissolving)
            {
                if (dissolveMats == null)
                {
                    dissolveMats = new Material[rends.Length][];
                    for (int i = 0; i < rends.Length; i++)
                    {
                        var src = baseMats[i];
                        var dm = new Material[src.Length];
                        for (int k = 0; k < src.Length; k++) dm[k] = Mat.Dissolving(src[k]);
                        dissolveMats[i] = dm;
                    }
                }
                for (int i = 0; i < rends.Length; i++)
                    if (rends[i] != null) rends[i].sharedMaterials = dissolveMats[i];
                dissolve = outward ? 0f : 1f;
            }
            // Jika mati ketika spawn masih berlangsung, lanjut dari cut saat ini, bukan pop kembali penuh.
            dissolving = true;
            dissolveDir = outward ? 1f : -1f;
            dissolveSpeed = 1f / Mathf.Max(0.05f, dur);
            dissolveDone = done;
            ApplyMpb();
            if (Particles.Ready)
            {
                var c = outward ? Color.Lerp(energy, new Color(1f, 0.55f, 0.2f), 0.5f) : energy;
                if (outward) Particles.Embers(transform.position + Vector3.up * height * 0.5f, c, 14);
                else Particles.Magic(transform.position + Vector3.up * height * 0.4f, c, 10);
            }
        }

        void RestoreMats()
        {
            for (int i = 0; i < rends.Length; i++) if (rends[i] != null) rends[i].sharedMaterials = baseMats[i];
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            float dt = Time.deltaTime;
            if (aura != null)
            {
                auraSpin += dt * (kind == GlowKind.Boss ? -40f : 22f);
                float pulse = 1f + Mathf.Sin(Time.time * 2.4f + radius * 7f) * 0.04f;
                aura.localRotation = Quaternion.Euler(0f, auraSpin, 0f);
                aura.localScale = Vector3.one * radius * 2.2f * pulse;
            }
            if (slashT > 0f) TickSlash(dt);
            if (sealT > 0f) TickSeal(dt);

            bool changed = false;
            if (hitT > 0f) { hitT = Mathf.Max(0f, hitT - dt * 3.5f); changed = true; }
            if (flashT > 0f) { flashT -= dt; changed = true; }
            if (dissolving)
            {
                dissolve += dissolveDir * dissolveSpeed * dt;
                changed = true;
                if (dissolveDir > 0f && Particles.Ready && CharFx.On && UnityEngine.Random.value < 0.5f)
                    Particles.Dot(transform.position + new Vector3(UnityEngine.Random.Range(-radius, radius) * 0.6f, UnityEngine.Random.Range(0.1f, height), UnityEngine.Random.Range(-radius, radius) * 0.6f),
                        Vector3.up * UnityEngine.Random.Range(0.4f, 1.2f), Color.Lerp(energy, new Color(1f, 0.5f, 0.15f), 0.6f), 0.06f, 0.7f);
                if (dissolve >= 1f || dissolve <= 0f)
                {
                    dissolve = Mathf.Clamp01(dissolve);
                    dissolving = false;
                    if (dissolveDir < 0f) RestoreMats();
                    var cb = dissolveDone; dissolveDone = null;
                    cb?.Invoke();
                }
            }
            if (changed) ApplyMpb();

            // butir cahaya mengorbit selama jurus siap
            if (skillReady && CharFx.On && Particles.Ready)
            {
                orbitT -= dt;
                orbitA += dt * 3.2f;
                if (orbitT <= 0f)
                {
                    orbitT = 0.07f;
                    for (int k = 0; k < 2; k++)
                    {
                        float a = orbitA + k * Mathf.PI;
                        var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 0.95f;
                        float y = height * (0.25f + 0.25f * Mathf.Sin(orbitA * 0.7f + k));
                        var tang = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.35f;
                        Particles.Dot(transform.position + o + Vector3.up * y, tang + Vector3.up * 0.25f, energy, 0.07f, 0.55f);
                    }
                }
            }
        }

        void TickSlash(float dt)
        {
            slashT -= dt;
            if (slashT <= 0f) { slash.gameObject.SetActive(false); return; }
            float k = 1f - slashT / 0.2f;                      // 0 -> 1
            float a = k < 0.25f ? k / 0.25f : 1f - (k - 0.25f) / 0.75f;
            float sweep = 1f - (1f - k) * (1f - k);
            slash.localRotation = Quaternion.Euler(-75f, 0f, slashAngle + slashSide * (sweep - 0.5f) * 42f);
            slash.localScale = new Vector3(radius * (1.55f + 0.95f * sweep), radius * (0.82f + 0.18f * sweep), 1f);
            SetFx(slashR, energy * 1.6f, a);
        }

        void TickSeal(float dt)
        {
            sealT -= dt;
            if (sealT <= 0f) { seal.gameObject.SetActive(false); return; }
            float life = 1f - sealT / sealDur;
            float a = Mathf.Clamp01(life * 6f) * Mathf.Clamp01(sealT * 2.5f);
            if (cam == null) cam = Camera.main;
            seal.position = transform.position + Vector3.up * (height + 0.32f + Mathf.Sin(Time.time * 3f) * 0.04f);
            if (cam != null) seal.rotation = Quaternion.LookRotation(seal.position - cam.transform.position) * Quaternion.Euler(0f, 0f, Time.time * 60f);
            float s = 0.42f * (1f + 0.25f * (1f - Mathf.Clamp01(life * 5f))) * (1f + Mathf.Sin(Time.time * 6f) * 0.05f);
            seal.localScale = Vector3.one * s / Mathf.Max(0.001f, transform.lossyScale.x);
            SetFx(sealR, energy * 1.8f, a);
        }

        static void SetFx(Renderer r, Color c, float a)
        {
            if (r == null) return;
            if (fxMpb == null) fxMpb = new MaterialPropertyBlock();
            c.a = Mathf.Clamp01(a);
            fxMpb.SetColor(BaseColorId, c);
            fxMpb.SetColor(ColorId, c);
            r.SetPropertyBlock(fxMpb);
        }

        void ApplyMpb()
        {
            if (rends == null) return;
            bool any = hitT > 0f || flashT > 0f || dissolving;
            if (!any)
            {
                if (mpbActive) { foreach (var r in rends) if (r != null) r.SetPropertyBlock(null); mpbActive = false; }
                return;
            }
            mpb.Clear();
            mpb.SetFloat(HitId, CharFx.On ? hitT : 0f);
            mpb.SetFloat(DissolveId, Mathf.Clamp01(dissolve));
            if (flashT > 0f)
            {
                var c = new Color(2.2f, 2.1f, 1.9f, 1f);
                mpb.SetColor(BaseColorId, c); mpb.SetColor(ColorId, c);
            }
            foreach (var r in rends) if (r != null) r.SetPropertyBlock(mpb);
            mpbActive = true;
        }
    }
}
