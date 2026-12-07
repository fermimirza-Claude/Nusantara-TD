using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Membuat mesh low-poly dengan flat shading (setiap segitiga punya vertex sendiri),
    /// sehingga tampilan "faceted" khas low-poly didapat tanpa aset 3D eksternal.
    /// </summary>
    public static class MeshFactory
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> t = new List<int>();

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

            public void Box(Vector3 center, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z), p100 = center + new Vector3(h.x, -h.y, -h.z);
                Vector3 p010 = center + new Vector3(-h.x, h.y, -h.z), p110 = center + new Vector3(h.x, h.y, -h.z);
                Vector3 p001 = center + new Vector3(-h.x, -h.y, h.z), p101 = center + new Vector3(h.x, -h.y, h.z);
                Vector3 p011 = center + new Vector3(-h.x, h.y, h.z), p111 = center + new Vector3(h.x, h.y, h.z);
                Quad(p010, p011, p111, p110); // atas
                Quad(p000, p100, p101, p001); // bawah
                Quad(p000, p010, p110, p100); // depan (-z)
                Quad(p101, p111, p011, p001); // belakang
                Quad(p001, p011, p010, p000); // kiri
                Quad(p100, p110, p111, p101); // kanan
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            cache[key] = m;
            return m;
        }

        /// <summary>Kubus 1x1x1 berpusat di origin.</summary>
        public static Mesh Cube() => Cached("cube", () => { var b = new Builder(); b.Box(Vector3.zero, Vector3.one); return b.Build("LP_Cube"); });

        /// <summary>Silinder/prisma bersisi n, tinggi 1, radius 0.5, dasar di y=0.</summary>
        public static Mesh Cylinder(int sides = 7) => Cached("cyl" + sides, () =>
        {
            var b = new Builder();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f, d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f;
                Vector3 up = Vector3.up;
                b.Quad(d0, d0 + up, d1 + up, d1);
                b.Tri(up, d1 + up, d0 + up);
                b.Tri(Vector3.zero, d0, d1);
            }
            return b.Build("LP_Cyl" + sides);
        });

        /// <summary>Kerucut/limas bersisi n, tinggi 1, radius 0.5, dasar di y=0.</summary>
        public static Mesh Cone(int sides = 6) => Cached("cone" + sides, () =>
        {
            var b = new Builder();
            Vector3 top = Vector3.up;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f, d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f;
                b.Tri(d0, top, d1);
                b.Tri(Vector3.zero, d0, d1);
            }
            return b.Build("LP_Cone" + sides);
        });

        /// <summary>Ikosahedron (bola low-poly), radius 0.5.</summary>
        public static Mesh Ico(int subdiv = 0) => Cached("ico" + subdiv, () =>
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3> {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var tris = new List<Vector3[]>();
            for (int i = 0; i < f.Length; i += 3)
                tris.Add(new[] { verts[f[i]].normalized * 0.5f, verts[f[i + 1]].normalized * 0.5f, verts[f[i + 2]].normalized * 0.5f });
            for (int s = 0; s < subdiv; s++)
            {
                var nt = new List<Vector3[]>();
                foreach (var tr in tris)
                {
                    Vector3 a = ((tr[0] + tr[1]) * 0.5f).normalized * 0.5f, bb = ((tr[1] + tr[2]) * 0.5f).normalized * 0.5f, c = ((tr[2] + tr[0]) * 0.5f).normalized * 0.5f;
                    nt.Add(new[] { tr[0], a, c }); nt.Add(new[] { tr[1], bb, a }); nt.Add(new[] { tr[2], c, bb }); nt.Add(new[] { a, bb, c });
                }
                tris = nt;
            }
            var b = new Builder();
            foreach (var tr in tris) b.Tri(tr[0], tr[1], tr[2]);
            return b.Build("LP_Ico" + subdiv);
        });

        /// <summary>Cincin datar (untuk indikator jangkauan). Radius luar 0.5.</summary>
        public static Mesh Ring(float inner = 0.94f, int seg = 48) => Cached("ring" + inner + "_" + seg, () =>
        {
            var b = new Builder();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 o0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f, o1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f;
                b.Quad(o0 * inner, o1 * inner, o1, o0);
            }
            return b.Build("LP_Ring");
        });

        /// <summary>Cincin datar dua sisi (terlihat dari atas & bawah; untuk benda yang berputar).</summary>
        public static Mesh Ring2(float inner = 0.8f, int seg = 24) => Cached("ring2" + inner + "_" + seg, () =>
        {
            var b = new Builder();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 o0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f, o1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f;
                b.Quad(o0 * inner, o1 * inner, o1, o0);
                b.Quad(o0, o1, o1 * inner, o0 * inner);
            }
            return b.Build("LP_Ring2");
        });

        /// <summary>Cakram datar.</summary>
        public static Mesh Disc(int seg = 24) => Cached("disc" + seg, () =>
        {
            var b = new Builder();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                b.Tri(Vector3.zero, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.5f, new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.5f);
            }
            return b.Build("LP_Disc");
        });
    }
}
