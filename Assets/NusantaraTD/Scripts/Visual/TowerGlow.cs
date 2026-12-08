using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Denyut energi menara: setiap menembak, semua bagian menyala (garis pusaka, segel kawung, pelita, inti)
    /// memancar lebih terang lalu meredup, plus kilat cahaya di moncong. Bagian bercahaya dikenali dari material
    /// ber-_EMISSION; tiap slot material diberi PropertyBlock sendiri sehingga warna aslinya tetap.
    /// </summary>
    public class TowerGlow : MonoBehaviour
    {
        struct Slot { public Renderer r; public int index; public Color emission; }

        readonly List<Slot> slots = new List<Slot>();
        MaterialPropertyBlock mpb;
        float pulse;
        bool active;
        public Color energy = new Color(1f, 0.82f, 0.4f);

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public static TowerGlow Attach(GameObject root, Color energy)
        {
            var g = root.AddComponent<TowerGlow>();
            g.energy = energy;
            g.Scan();
            Atmos.Blob(root.transform, 0.68f, 0.42f);
            return g;
        }

        void Scan()
        {
            mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(EmissionId) || !m.IsKeywordEnabled("_EMISSION")) continue;
                    var e = m.GetColor(EmissionId);
                    if (e.maxColorComponent < 0.05f) continue;
                    slots.Add(new Slot { r = r, index = i, emission = e });
                }
            }
        }

        /// <summary>Menara menembak / naik tingkat: energi berdenyut.</summary>
        public void Pulse(float strength = 1f, Vector3? muzzle = null)
        {
            pulse = Mathf.Max(pulse, strength);
            active = true;
            if (muzzle.HasValue && Particles.Ready && !Fx.LowFx) Particles.Flash(muzzle.Value, energy, 0.55f);
        }

        void Update()
        {
            if (!active || slots.Count == 0) return;
            pulse = Mathf.Max(0f, pulse - Time.deltaTime * 3f);
            float k = 1f + 2.2f * pulse * pulse;
            foreach (var s in slots)
            {
                if (s.r == null) continue;
                if (pulse <= 0f) { s.r.SetPropertyBlock(null, s.index); continue; }
                mpb.Clear();
                mpb.SetColor(EmissionId, s.emission * k);
                s.r.SetPropertyBlock(mpb, s.index);
            }
            if (pulse <= 0f) active = false;
        }

        /// <summary>Warna energi menara per jenis & cabang (sama dengan ENERGY di Tools/blender/towers.py).</summary>
        public static Color EnergyOf(TowerKind k, int branch)
        {
            switch (k)
            {
                case TowerKind.Panah: return Mat.Hex(branch == 1 ? "#7aff5a" : branch == 2 ? "#ffe08a" : "#ffd26a");
                case TowerKind.Meriam: return Mat.Hex(branch == 2 ? "#ff5a1a" : branch == 1 ? "#ffb04a" : "#ff9a3a");
                case TowerKind.Dukun: return Mat.Hex(branch == 1 ? "#7ad8ff" : branch == 2 ? "#bff4ff" : "#c07aff");
                case TowerKind.Gamelan: return Mat.Hex(branch == 1 ? "#ffcf5a" : branch == 2 ? "#ff9a3a" : "#ffd98a");
                case TowerKind.Bambu: return Mat.Hex(branch == 1 ? "#d8ff6a" : branch == 2 ? "#9aff8a" : "#c8f07a");
                default: return Mat.Hex(branch == 2 ? "#ff6a4a" : "#5ae0ff");
            }
        }
    }
}
