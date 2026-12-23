using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD
{
    /// <summary>
    /// Model HD hasil Blender (Tools/blender -> Resources/HD/&lt;kunci&gt;.fbx). Kunci: enemy_&lt;model&gt;,
    /// tower_&lt;id&gt;, hero_&lt;id&gt;. Bila FBX untuk sebuah kunci belum ada, pemanggil memakai model prosedural lama.
    /// Material FBX diganti material NTD (URP Simple Lit + instancing) berdasarkan nama "ntd_#rrggbb[_gX]".
    /// </summary>
    public static class HdAssets
    {
        /// <summary>Matikan untuk memaksa model prosedural (mis. perangkat sangat lemah).</summary>
        public static bool Enabled = true;

        const int PrefabCacheLimit = 48;

        /// <summary>
        /// Lepaskan prefab & material model yang tidak lagi terpasang (dipanggil saat berpindah stage/menu), lalu biarkan Unity
        /// membuang tekstur yang tak terpakai. Tanpa ini tekstur semua bab yang pernah dikunjungi menumpuk di RAM.
        /// </summary>
        public static void Trim()
        {
            cache.Clear(); prefabOrder.Clear(); remap.Clear(); texMats.Clear(); charRemap.Clear();
            Mat.TrimCharacters();
            Resources.UnloadUnusedAssets();
        }

        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static readonly Queue<string> prefabOrder = new Queue<string>();
        static readonly HashSet<string> missing = new HashSet<string>();
        static readonly Dictionary<Material, Material> remap = new Dictionary<Material, Material>();

        public static bool Has(string key) => Enabled && Load(key) != null;

        static GameObject Load(string key)
        {
            if (missing.Contains(key)) return null;
            if (!cache.TryGetValue(key, out var go))
            {
                go = Resources.Load<GameObject>("HD/" + key);
                if (go == null) { missing.Add(key); return null; }
                if (cache.Count >= PrefabCacheLimit) cache.Remove(prefabOrder.Dequeue());
                cache[key] = go;
                prefabOrder.Enqueue(key);
            }
            return go;
        }

        /// <summary>
        /// Memasang model di bawah <paramref name="parent"/>, dinormalkan ke tinggi <paramref name="height"/>
        /// dengan kaki di y = 0 dan menghadap -Z lokal (arah maju model game). Null bila belum ada model HD.
        /// </summary>
        public static Transform Spawn(string key, Transform parent, float height) => Spawn(key, parent, height, Color.white);

        /// <summary>
        /// Model statis (lingkungan, menara) dalam ukuran asli Blender (1 m = 1 petak), tanpa normalisasi tinggi.
        /// <paramref name="tint"/> mengalikan warna tekstur (mis. rumput diwarnai sesuai bioma).
        /// </summary>
        public static Transform SpawnStatic(string key, Transform parent, Color tint) => Spawn(key, parent, 0f, tint);

        public static Transform Spawn(string key, Transform parent, float height, Color tint)
        {
            if (!Enabled) return null;
            var pf = Load(key);
            if (pf == null) return null;
            var holder = new GameObject("HD_" + key).transform;
            holder.SetParent(parent, false);
            // FBX hasil impor menghadap +Z, sedangkan seluruh game memakai -Z sebagai arah depan model. Dibalik di pembungkus
            // (bukan di objek FBX, yang rotasinya bisa ditimpa klip animasi).
            var flip = new GameObject("Muka").transform;
            flip.SetParent(holder, false);
            flip.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var go = Object.Instantiate(pf, flip, false);
            go.transform.localPosition = Vector3.zero;

            bool any = false; Bounds b = default;
            // karakter (hero/prajurit/makhluk): shader karakter dengan rim light & efek energi bila tersedia
            Color? rim = CharFx.RimFor(key);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                float glow = 0f;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material cm = rim.HasValue ? RemapChar(mats[i], tint, rim.Value) : null;
                    if (cm != null) { mats[i] = cm; continue; }
                    mats[i] = Remap(mats[i], out float g, tint); glow = Mathf.Max(glow, g);
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = Models.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (r is SkinnedMeshRenderer sk)
                {
                    sk.quality = SkinQuality.Bone2;          // cukup untuk bobot 2 tulang dari Blender
                    sk.updateWhenOffscreen = false;
                }
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any && b.size.y > 0.001f)
            {
                // model Blender berkaki di z = 0. height > 0: dinormalkan ke tinggi itu.
                // height < 0: normalisasi lunak ke |height| (maks +/-30%) agar proporsi asli antar model tetap terasa
                // (babi lebih pendek, Singa Barong lebih tinggi), dengan koreksi bila satuan FBX meleset 100x.
                float native = b.size.y / Mathf.Max(0.0001f, holder.lossyScale.y);
                if (native > 8f) native *= 0.01f; else if (native < 0.08f) native *= 100f;
                float k = height > 0f ? height / native : height < 0f ? Mathf.Clamp(-height / native, 0.7f, 1.3f) : 1f;
                float unit = (b.size.y / Mathf.Max(0.0001f, holder.lossyScale.y)) / native;   // 1, 100 atau 0.01
                k /= unit;
                holder.localScale = Vector3.one * k;
            }
            var anim = go.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                anim.cullingType = AnimationCullingType.BasedOnRenderers;
                if (anim.GetClip("walk") != null) anim.Play("walk");
                else if (anim.GetClip("idle") != null) anim.Play("idle");
                // acak fase supaya gerombolan musuh tidak melangkah serempak
                foreach (AnimationState s in anim) s.normalizedTime = Random.value;
            }
            return holder;
        }

        static readonly Dictionary<string, Material> texMats = new Dictionary<string, Material>();

        static readonly Dictionary<Material, Material> charRemap = new Dictionary<Material, Material>();

        /// <summary>Material FBX karakter -> material shader karakter (null bila shader tidak tersedia).</summary>
        static Material RemapChar(Material m, Color tint, Color rim)
        {
            if (m == null || !Mat.CharReady) return null;
            string n = m.name;
            int ti = n.IndexOf("ntd_tex_");
            if (ti >= 0)
            {
                string key = n.Substring(ti + 8).Split(' ')[0];
                var tex = Resources.Load<Texture2D>("HD/" + key + "_tex");
                return tex != null ? Mat.Char(tex, tint, Color.black, rim, key) : null;
            }
            if (charRemap.TryGetValue(m, out var hit) && hit != null && hit.GetColor("_RimColor") == rim) return hit;
            Color c = Color.gray; float glow = 0f;
            int i = n.IndexOf("ntd_#");
            if (i < 0 || n.Length < i + 11) return null;
            ColorUtility.TryParseHtmlString(n.Substring(i + 4, 7), out c);
            int gi = n.IndexOf("_g", i + 11);
            if (gi >= 0)
            {
                string num = n.Substring(gi + 2);
                int end = 0;
                while (end < num.Length && (char.IsDigit(num[end]) || num[end] == '.')) end++;
                float.TryParse(num.Substring(0, end), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out glow);
            }
            // garis energi: warna dasar terang + emisi HDR (di atas ambang bloom)
            var res = Mat.Char(null, glow > 0f ? c * tint * 0.45f : c * tint, glow > 0f ? Mat.Glow(c, glow) : Color.black, rim, glow > 0f ? "energi" : "polos");
            charRemap[m] = res;
            return res;
        }

        static Material Remap(Material m, out float glow, Color tint)
        {
            glow = 0f;
            if (m == null) return Mat.Get(Color.gray);
            string n = m.name;
            // tekstur hasil bake: ntd_tex_<kunci> (biasa) / ntd_texw_<kunci> (bergoyang angin); cache per kunci + warna
            bool windy = n.Contains("ntd_texw_");
            int ti = windy ? n.IndexOf("ntd_texw_") + 9 : n.IndexOf("ntd_tex_") >= 0 ? n.IndexOf("ntd_tex_") + 8 : -1;
            if (ti >= 0)
            {
                string key = n.Substring(ti).Split(' ')[0];
                string ck = key + "|" + (windy ? "wind|" : "static|") + ColorUtility.ToHtmlStringRGBA(tint);
                if (texMats.TryGetValue(ck, out var cached) && cached != null) return cached;
                var tex = Resources.Load<Texture2D>("HD/" + key + "_tex");
                if (tex != null)
                {
                    Material tm;
                    if (windy) tm = Mat.Wind(tex, tint);
                    else tm = Mat.Static(tex, tint);
                    tm.name = "HD_" + key;
                    texMats[ck] = tm;
                    return tm;
                }
            }
            if (remap.TryGetValue(m, out var hit) && hit != null)
            {
                glow = hit.IsKeywordEnabled("_EMISSION") ? 1f : 0f;
                return hit;
            }
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.color : Color.gray;
            int i = n.IndexOf("ntd_#");
            if (i >= 0 && n.Length >= i + 11)
            {
                ColorUtility.TryParseHtmlString(n.Substring(i + 4, 7), out c);
                int gi = n.IndexOf("_g", i + 11);
                if (gi >= 0)
                {
                    string num = n.Substring(gi + 2);
                    int end = 0;
                    while (end < num.Length && (char.IsDigit(num[end]) || num[end] == '.')) end++;
                    float.TryParse(num.Substring(0, end), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out glow);
                }
            }
            var res = Mat.Get(c, glow);
            remap[m] = res;
            return res;
        }

        // ------------------------------------------------------------ animasi
        public static Animation Anim(Transform root) => root != null ? root.GetComponentInChildren<Animation>() : null;

        /// <summary>Pastikan klip berulang (walk/idle) jalan, kecuali klip sekali (attack) sedang diputar.</summary>
        public static void Loop(Animation a, string clip, float speed = 1f)
        {
            if (a == null) return;
            var st = a[clip];
            if (st == null) return;
            st.speed = speed;
            if (Busy(a, "attack") || Busy(a, "skill") || a.IsPlaying(clip)) return;
            a.CrossFade(clip, 0.15f);
        }

        /// <summary>Klip sekali jalan masih bergerak. Klip impor bersifat ClampForever, jadi IsPlaying saja tidak pernah selesai.</summary>
        static bool Busy(Animation a, string clip)
        {
            var st = a[clip];
            return st != null && st.enabled && st.time < st.length - 0.04f;
        }

        /// <summary>Jeda dari awal klip serang sampai senjata mengenai sasaran (bingkai 9 dari 24 fps).</summary>
        public const float Windup = 0.34f;

        public static void Attack(Animation a) => OneShot(a, "attack");

        /// <summary>
        /// Raungan boss di lapisan atas: hanya tulang punggung ke atas, kaki tetap melangkah.
        /// Murni visual, tidak menahan langkah boss (angka pertempuran tidak berubah).
        /// </summary>
        public static void Roar(Animation a, float seconds)
        {
            var st = a != null ? a["roar"] : null;
            if (st == null) return;
            if (st.layer != 2)
            {
                st.layer = 2;
                st.wrapMode = WrapMode.Once;
                var spine = FindBone(a.transform, "spine") ?? FindBone(a.transform, "head");
                if (spine != null) st.AddMixingTransform(spine, true);
            }
            st.time = 0f;
            st.speed = st.length / Mathf.Max(0.3f, seconds);
            a.CrossFade("roar", 0.1f);
        }

        public static Transform FindBone(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindBone(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        /// <summary>Klip sekali jalan (attack/skill); klip berulang dilanjutkan oleh Loop() setelahnya.</summary>
        public static void OneShot(Animation a, string clip)
        {
            if (a == null || a[clip] == null) return;
            a.Stop(clip);
            a.CrossFade(clip, 0.06f);
        }

        /// <summary>Memutar klip "die". Mengembalikan durasinya (0 bila tidak ada).</summary>
        public static float Die(Animation a)
        {
            if (a == null || a["die"] == null) return 0f;
            a.CrossFade("die", 0.08f);
            return a["die"].length;
        }
    }
}
