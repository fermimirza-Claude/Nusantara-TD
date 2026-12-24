using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Potret hero hidup untuk kartu hero di menu utama: model 3D hero (beranimasi) dirender kamera kecil terpisah
    /// ke RenderTexture berlatar transparan. Hero diam bernapas (idle) lalu tiap beberapa detik beraksi
    /// (serang / jurus) sambil sedikit menerjang dan berputar pamer. Layer 30 hanya terlihat oleh kamera ini.
    /// Kamera hanya menyala selama Get() dipanggil (layar menu); objek dibuang saat tidak dipakai lama.
    /// </summary>
    public class HeroPortrait : MonoBehaviour
    {
        public const int Layer = 30;
        static HeroPortrait inst;

        RenderTexture rt;
        Camera cam;
        Transform stage, model;
        Animation anim;
        string heroId;
        int lastUse;
        float t, actT = 1.2f, lungeT;
        int act;

        /// <summary>Tekstur potret hero (null bila belum siap). Panggil tiap frame selama kartu tampil.</summary>
        public static Texture Get(string id,SkinDef previewSkin=null)
        {
            if (inst == null)
            {
                var go = new GameObject("HeroPortrait");
                Object.DontDestroyOnLoad(go);
                inst = go.AddComponent<HeroPortrait>();
            }
            inst.lastUse = Time.frameCount;
            inst.Show(id,previewSkin);
            return inst.rt;
        }

        void Setup()
        {
            if (cam != null)
            {
                if (rt != null && !rt.IsCreated()) rt.Create();
                return;
            }
            stage = new GameObject("PanggungPotret").transform;
            stage.SetParent(transform, false);
            stage.position = new Vector3(0f, -400f, 0f);      // jauh di bawah dunia
            rt = new RenderTexture(384, 384, 16, RenderTextureFormat.ARGB32) { antiAliasing = 1, name = "NTD_HeroPortrait" };
            var cgo = new GameObject("KameraPotret");
            cgo.transform.SetParent(transform, false);
            cam = cgo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.targetTexture = rt;
            cam.allowHDR = false;
            cam.allowMSAA = false; // hindari render texture hitam pada GPU Android yang gagal resolve MSAA
            cam.depth = -10f;
        }

        void Show(string id,SkinDef previewSkin)
        {
            Setup();
            cam.enabled = true;
            var sk = previewSkin ?? Live.SkinOf(id);
            string key = id + "|" + (sk != null ? sk.id : "");
            if (key == heroId && model != null) return;
            heroId = key;
            if (model != null) Destroy(model.gameObject);
            var def = DB.Hero(id);
            model = Models.Hero(def, out _).transform;
            model.SetParent(stage, false);
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.Euler(0f, 20f, 0f);
            Live.ApplySkin(model, id, previewSkin);
            SetLayer(model, Layer);
            anim = HdAssets.Anim(model);
            HdAssets.Loop(anim, "idle");
            // bingkai kamera mengikuti tinggi model
            float top = 1.2f;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                if (r.enabled && !(r is ParticleSystemRenderer)) top = Mathf.Max(top, r.bounds.max.y - stage.position.y);
            // model HD: ukur dari tulang kepala (batas skinned mesh ikut melebar oleh pose menang, hero jadi tampak kecil)
            var head = anim != null ? HdAssets.FindBone(anim.transform, "head") : null;
            if (head != null) top = (head.position.y - stage.position.y) * 1.56f;
            if (anim != null && HdAssets.FindBone(anim.transform, "leg_f.R") != null) top *= 1.75f;   // Barong & Lembuswana: berkaki empat, kepala rendah tapi badan panjang
            float h = Mathf.Clamp(top, 0.6f, 3f);
            float dist = h * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.18f;
            cam.transform.position = stage.position + new Vector3(0f, h * 0.55f, -dist);
            cam.transform.LookAt(stage.position + new Vector3(0f, h * 0.5f, 0f));
            t = 0f; actT = 1.2f; act = 0;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        void Update()
        {
            if (cam == null) return;
            if (Time.frameCount - lastUse > 3)
            {
                cam.enabled = false;                                   // kartu tidak tampil: hemat GPU
                if (model != null && Time.frameCount - lastUse > 600) { Destroy(model.gameObject); model = null; heroId = null; }
                return;
            }
            if (model == null) return;
            float dt = Time.unscaledDeltaTime;
            t += dt;
            // putar pamer pelan bolak-balik + napas
            float yaw = 20f + Mathf.Sin(t * 0.5f) * 22f;
            float lunge = 0f;
            if (lungeT > 0f)
            {
                lungeT = Mathf.Max(0f, lungeT - dt);
                float k = 1f - lungeT / 0.7f;
                lunge = Mathf.Sin(k * Mathf.PI) * 0.18f;              // menerjang ke depan lalu kembali
            }
            model.localRotation = Quaternion.Euler(0f, yaw, 0f);
            model.localPosition = new Vector3(0f, 0f, -lunge);
            // aksi berkala: serang, lalu jurus, bergantian
            actT -= dt;
            if (actT <= 0f)
            {
                actT = 3.2f;
                string clip = (act++ % 3) switch { 0 => "attack", 1 => "skill", _ => "win" };
                if (anim != null && anim[clip] == null) clip = "attack";
                HdAssets.OneShot(anim, clip);
                lungeT = 0.7f;
            }
            HdAssets.Loop(anim, "idle");
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
