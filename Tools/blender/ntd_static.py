"""Aset statis HD (lingkungan & menara): pemodelan organik + bake tekstur bergaya "lukisan".

- bake_static(objs, key): UV bersama untuk beberapa objek (mis. badan + kepala menara), lalu bake
  warna (grain, variasi warna besar, gradasi tinggi, sisi atas lebih terang & hangat, bawah lebih gelap,
  lumut opsional) + ambient occlusion ke SATU tekstur export/<key>_tex.png.
- Material hasil: "ntd_tex_<key>" (biasa) atau "ntd_texw_<key>" (bergoyang angin di game).
  Bobot angin disimpan di warna vertex (R: 0 = diam/pangkal, 1 = ujung bergoyang penuh).
- Material bercahaya (nama berakhiran _gX) dipertahankan apa adanya.
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler, noise
import ntd_lib as L
from ntd_lib import mat, part, blob, seg, PI

# ------------------------------------------------------------------ penanda material
def tag(m, **kv):
    """Tandai material dengan opsi bake: moss=warna lumut, var=kekuatan variasi warna besar, hi=sorot atas."""
    for k, v in kv.items():
        m[k] = v
    return m


def leafmat(hex_, **kv):
    return tag(mat(hex_, rough=0.8), var=0.26, hi=0.14, **kv)


# ------------------------------------------------------------------ pemodelan organik
def _finish_mesh(mo, tris=None, smooth=True, m=None):
    me = mo.data
    if tris:
        cur = len(me.polygons) * 2
        if cur > tris:
            d = mo.modifiers.new("dec", 'DECIMATE')
            d.ratio = max(0.02, tris / cur)
            dg = bpy.context.evaluated_depsgraph_get()
            me2 = bpy.data.meshes.new_from_object(mo.evaluated_get(dg))
            mo.modifiers.clear()
            mo.data = me2
            me = me2
    for p in me.polygons:
        p.use_smooth = smooth
    if m is not None:
        me.materials.clear()
        me.materials.append(m)
    return mo


def _displace(mo, strength, scale, seed=0, axis_bias=(1, 1, 1)):
    """Geser vertex sepanjang normal dengan noise 3D (gumpalan daun / permukaan batu)."""
    me = mo.data
    me.calc_loop_triangles()
    off = Vector((seed * 7.31, seed * 3.17, seed * 5.93))
    for v in me.vertices:
        p = v.co * (1.0 / scale) + off
        n = noise.noise(p) * 0.7 + noise.noise(p * 2.3) * 0.3
        d = Vector((v.normal.x * axis_bias[0], v.normal.y * axis_bias[1], v.normal.z * axis_bias[2]))
        v.co += d * n * strength
    me.update()


def foliage(clusters, m, tris=900, lump=0.05, scale=0.16, seed=1, res=0.03):
    """clusters: list (pusat, ukuran_xyz). Gumpalan daun menyatu mulus, permukaan bergelombang."""
    el = [("x", c, s, (0, 0, 0)) for c, s in clusters]
    mo = blob(el, m, tris=0, res=res, name="daun")
    L._parts.remove(mo)
    _displace(mo, lump, scale, seed)
    _finish_mesh(mo, tris, True)
    L._parts.append(mo)
    return mo


def trunk(points, r0, r1, m, tris=360, res=0.02):
    """Batang/dahan melengkung dari deret titik (metaball)."""
    el = []
    n = len(points)
    for i in range(n - 1):
        ra = r0 + (r1 - r0) * i / (n - 1)
        rb = r0 + (r1 - r0) * (i + 1) / (n - 1)
        el += seg("x", points[i], points[i + 1], ra, rb)
    if not m.get("det"):
        m["det"] = "wood"
    mo = blob(el, m, tris=tris, res=res, name="batang")
    return mo


def rock(loc, size, m, seed=1, tris=260, facet=True, flat=0.35):
    """Batu: ikosfer dengan noise, dasar dipipihkan. facet=True: bidang bersudut ala stylized."""
    if not m.get("det"):
        m["det"] = "stone"
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.5)
    rnd = random.Random(seed)
    off = Vector((rnd.uniform(0, 50), rnd.uniform(0, 50), rnd.uniform(0, 50)))
    for v in bm.verts:
        n = noise.noise(v.co * 2.2 + off) * 0.22 + noise.noise(v.co * 5 + off) * 0.07
        v.co *= 1 + n
        if v.co.z < -0.5 * (1 - flat):
            v.co.z = -0.5 * (1 - flat) + (v.co.z + 0.5 * (1 - flat)) * 0.15
    S = Matrix.Diagonal((size[0], size[1], size[2], 1))
    R = Euler((0, 0, rnd.uniform(0, 2 * PI))).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(loc) + Vector((0, 0, size[2] * 0.5 * (1 - flat) * 0.9))) @ R @ S, verts=bm.verts)
    me = bpy.data.meshes.new("batu")
    bm.to_mesh(me)
    bm.free()
    mo = bpy.data.objects.new("batu", me)
    bpy.context.scene.collection.objects.link(mo)
    _finish_mesh(mo, tris, not facet, m)
    L._parts.append(mo)
    return mo


def blades(cx, cy, n, h, m, seed=1, spread=0.09, width=0.022, bend=0.35, lean=0.0, steps=4):
    """Rumpun rumput: helai pipih meruncing yang melengkung keluar."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    for i in range(n):
        a = rnd.uniform(0, 2 * PI)
        r = rnd.uniform(0, spread)
        x0, y0 = cx + math.cos(a) * r, cy + math.sin(a) * r
        hh = h * rnd.uniform(0.65, 1.15)
        out = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-math.sin(a), math.cos(a), 0)) * width * rnd.uniform(0.8, 1.2)
        prev = None
        for s in range(steps + 1):
            t = s / steps
            p = Vector((x0, y0, 0)) + out * (bend * hh * t * t + lean * t) + Vector((0, 0, hh * t))
            w = 1 - t * 0.92
            a1 = bm.verts.new(p - side * w * 0.5)
            a2 = bm.verts.new(p + side * w * 0.5)
            if prev:
                bm.faces.new((prev[0], prev[1], a2, a1))
            prev = (a1, a2)
    me = bpy.data.meshes.new("rumput")
    bm.to_mesh(me)
    bm.free()
    mo = bpy.data.objects.new("rumput", me)
    bpy.context.scene.collection.objects.link(mo)
    _finish_mesh(mo, None, True, m)
    L._parts.append(mo)
    return mo


def leaves(items, m, fine=True):
    """Daun lebar sungguhan (bukan gumpalan): items = [(pangkal, arah, panjang, lebar, rebah)]. Tiap daun 3 ruas melipat di tulang daun."""
    bm = bmesh.new()
    prof = ((0.0, 0.12), (0.35, 1.0), (0.72, 0.72), (1.0, 0.0)) if fine else ((0.0, 0.2), (0.42, 1.0), (1.0, 0.0))
    for base, d, ln, w, droop in items:
        d = Vector(d).normalized()
        side = d.cross(Vector((0, 0, 1)))
        side = side.normalized() if side.length > 1e-3 else Vector((1, 0, 0))
        up = side.cross(d).normalized()
        prev = None
        for t, k in prof:
            c = Vector(base) + d * (ln * t) - Vector((0, 0, 1)) * (droop * ln * t * t)
            row = [bm.verts.new(c - side * w * 0.5 * k + up * w * 0.16 * k), bm.verts.new(c), bm.verts.new(c + side * w * 0.5 * k + up * w * 0.16 * k)] if k > 0 else [bm.verts.new(c)]
            if prev:
                if len(row) == 3:
                    bm.faces.new((prev[0], prev[1], row[1], row[0])); bm.faces.new((prev[1], prev[2], row[2], row[1]))
                else:
                    bm.faces.new((prev[0], prev[1], row[0])); bm.faces.new((prev[1], prev[2], row[0]))
            prev = row
    me = bpy.data.meshes.new("daun"); bm.to_mesh(me); bm.free()
    mo = bpy.data.objects.new("daun", me)
    bpy.context.scene.collection.objects.link(mo)
    _finish_mesh(mo, None, True, m)
    L._parts.append(mo)
    return mo


def leafy(src, m, n=120, ln=0.12, w=0.07, seed=1, up=0.35, droop=0.25, zmin=0.05):
    """Tebarkan daun di permukaan gumpalan `src`, mengarah keluar: siluet rimbun berdaun, bukan bola tanah liat."""
    import bisect
    rnd = random.Random(seed)
    src.data.calc_loop_triangles()
    tr = [t for t in src.data.loop_triangles if t.center.z > zmin and t.normal.z > -0.35]
    acc, tot = [], 0.0
    for t in tr:
        tot += t.area; acc.append(tot)
    items = []
    for _ in range(n):
        t = tr[min(len(tr) - 1, bisect.bisect(acc, rnd.random() * tot))]
        nrm = t.normal
        tang = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        tang = (tang - nrm * tang.dot(nrm)).normalized()
        d = nrm * 0.55 + tang * 0.75 + Vector((0, 0, up))
        k = rnd.uniform(0.75, 1.25)
        items.append((t.center - nrm * ln * 0.12, d, ln * k, w * k, droop))
    return leaves(items, m, fine=False)


def leaf_cards(src, m, n=400, ln=0.12, w=0.075, seed=1, up=0.35, zmin=0.05, nmin=-0.35):
    """Daun kecil rapat (2 segitiga per daun, terlipat di tulang daun): tajuk pohon berbutir halus dengan biaya rendah."""
    import bisect
    rnd = random.Random(seed)
    src.data.calc_loop_triangles()
    tr = [t for t in src.data.loop_triangles if t.center.z > zmin and t.normal.z > nmin]
    acc, tot = [], 0.0
    for t in tr:
        tot += t.area; acc.append(tot)
    bm = bmesh.new(); nrms = []
    for _ in range(n):
        t = tr[min(len(tr) - 1, bisect.bisect(acc, rnd.random() * tot))]
        a, b, c = (Vector(src.data.vertices[i].co) for i in t.vertices)
        u, v = rnd.random(), rnd.random()
        if u + v > 1: u, v = 1 - u, 1 - v
        nrm = t.normal; k = rnd.uniform(0.7, 1.3)
        base = a + (b - a) * u + (c - a) * v - nrm * ln * 0.25
        tang = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        tang = (tang - nrm * tang.dot(nrm)).normalized()
        d = (nrm * 0.6 + tang * 0.8 + Vector((0, 0, up))).normalized()
        side = d.cross(nrm)
        side = side.normalized() if side.length > 1e-3 else Vector((1, 0, 0))
        mid = base + d * ln * k * 0.45 + nrm * ln * 0.12
        v0, v1 = bm.verts.new(base), bm.verts.new(base + d * ln * k - Vector((0, 0, ln * 0.18)))
        l, r = bm.verts.new(mid + side * w * k * 0.5), bm.verts.new(mid - side * w * k * 0.5)
        bm.faces.new((v0, l, v1)); bm.faces.new((v0, v1, r))
        nrms += [(nrm + Vector((0, 0, 0.35)) + tang * 0.22).normalized()] * 4   # normal tajuk, bukan normal kertas: cahaya lembut menyatu
    me = bpy.data.meshes.new("daun"); bm.to_mesh(me); bm.free()
    mo = bpy.data.objects.new("daun", me)
    bpy.context.scene.collection.objects.link(mo)
    _finish_mesh(mo, None, True, m)
    me.normals_split_custom_set_from_vertices(nrms)
    L._parts.append(mo)
    return mo


def frond(base, ang, length, droop, m, leaflets=9, lw=0.16, seed=1):
    """Pelepah daun palem: tulang daun melengkung + anak daun di kedua sisi."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    d = Vector((math.cos(ang), math.sin(ang), 0))
    side = Vector((-math.sin(ang), math.cos(ang), 0))
    pts = []
    for i in range(leaflets + 1):
        t = i / leaflets
        pts.append(Vector(base) + d * length * t + Vector((0, 0, length * (0.35 * t - droop * t * t))))
    for i in range(1, leaflets + 1):
        t = i / leaflets
        p = pts[i]
        w = lw * math.sin(PI * min(1, t * 1.1)) + 0.02
        for sd in (1, -1):
            tip = p + side * sd * w + d * w * 0.6 + Vector((0, 0, -w * 0.45))
            v0, v1, v2 = bm.verts.new(pts[i - 1]), bm.verts.new(p), bm.verts.new(tip)
            bm.faces.new((v0, v1, v2) if sd > 0 else (v1, v0, v2))
    me = bpy.data.meshes.new("pelepah")
    bm.to_mesh(me)
    bm.free()
    mo = bpy.data.objects.new("pelepah", me)
    bpy.context.scene.collection.objects.link(mo)
    _finish_mesh(mo, None, True, m)
    L._parts.append(mo)
    return mo


def flowers(cx, cy, n, cols, seed=1, spread=0.25, h=0.12):
    """Bunga liar sederhana (hemat poligon): tangkai + kepala bunga pipih + putik."""
    rnd = random.Random(seed)
    stem = mat("#5a8a3a", rough=0.8)
    for i in range(n):
        x, y = cx + rnd.uniform(-spread, spread), cy + rnd.uniform(-spread, spread)
        hh = h * rnd.uniform(0.7, 1.2)
        part("cyl", (x, y, hh / 2), (0.012, 0.012, hh), "x", stem, seg=4, smooth=False)
        part("sphere", (x, y, hh), (0.075, 0.075, 0.02), "x", cols[i % len(cols)], seg=6)
        part("sphere", (x, y, hh + 0.008), (0.025, 0.025, 0.015), "x", mat("#ffd84a", rough=0.6), seg=5)


# ------------------------------------------------------------------ bake
def _n(nt, typ, **kv):
    nd = nt.nodes.new(typ)
    for k, v in kv.items():
        setattr(nd, k, v)
    return nd


def _shade_nodes(m, H):
    """Ganti Base Color material dengan versi bergaya: grain + variasi + gradasi tinggi + sorot atas (+ lumut)."""
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    base = tuple(bsdf.inputs["Base Color"].default_value)
    S = L._sock
    geo = _n(nt, "ShaderNodeNewGeometry")
    sep_p = _n(nt, "ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Position"], sep_p.inputs[0])
    sep_n = _n(nt, "ShaderNodeSeparateXYZ"); nt.links.new(geo.outputs["Normal"], sep_n.inputs[0])
    # grain halus
    nz = _n(nt, "ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 22.0; nz.inputs["Detail"].default_value = 5.0
    nt.links.new(geo.outputs["Position"], nz.inputs["Vector"])
    mix = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='OVERLAY')
    S(mix, "Factor_Float").default_value = 0.18
    S(mix, "A_Color").default_value = base
    nt.links.new(nz.outputs["Color"], S(mix, "B_Color"))
    col = S(mix, "Result_Color", out=True)
    # variasi warna besar (bercak terang-gelap & sedikit kuning)
    var = float(m.get("var", 0.12))
    nz2 = _n(nt, "ShaderNodeTexNoise"); nz2.inputs["Scale"].default_value = 2.6; nz2.inputs["Detail"].default_value = 2.0
    nt.links.new(geo.outputs["Position"], nz2.inputs["Vector"])
    vmix = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='MIX')
    nt.links.new(nz2.outputs["Fac"], S(vmix, "Factor_Float"))
    S(vmix, "A_Color").default_value = tuple(min(1, c * (1 - var)) for c in base[:3]) + (1,)
    S(vmix, "B_Color").default_value = (min(1, base[0] * (1 + var) + var * 0.06), min(1, base[1] * (1 + var * 0.8) + var * 0.04), base[2] * (1 - var * 0.3), 1)
    vblend = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='MIX')
    S(vblend, "Factor_Float").default_value = 0.6
    nt.links.new(col, S(vblend, "A_Color"))
    nt.links.new(S(vmix, "Result_Color", out=True), S(vblend, "B_Color"))
    col = S(vblend, "Result_Color", out=True)
    # lumut di sisi atas
    if m.get("moss"):
        h = m["moss"].lstrip("#")
        mc = tuple(L._lin(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4)) + (1,)
        mr = _n(nt, "ShaderNodeMapRange"); mr.inputs["From Min"].default_value = 0.45; mr.inputs["From Max"].default_value = 0.85
        nt.links.new(sep_n.outputs["Z"], mr.inputs["Value"])
        nz3 = _n(nt, "ShaderNodeTexNoise"); nz3.inputs["Scale"].default_value = 6.0
        nt.links.new(geo.outputs["Position"], nz3.inputs["Vector"])
        mm = _n(nt, "ShaderNodeMath", operation='MULTIPLY'); nt.links.new(mr.outputs["Result"], mm.inputs[0]); nt.links.new(nz3.outputs["Fac"], mm.inputs[1])
        mm2 = _n(nt, "ShaderNodeMath", operation='MULTIPLY', use_clamp=True); nt.links.new(mm.outputs[0], mm2.inputs[0]); mm2.inputs[1].default_value = 1.8
        mo = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='MIX')
        nt.links.new(mm2.outputs[0], S(mo, "Factor_Float"))
        nt.links.new(col, S(mo, "A_Color"))
        S(mo, "B_Color").default_value = mc
        col = S(mo, "Result_Color", out=True)
    # gradasi tinggi (pangkal gelap) x arah normal (bawah gelap, atas terang)
    gh = _n(nt, "ShaderNodeMapRange"); gh.inputs["From Min"].default_value = 0.0; gh.inputs["From Max"].default_value = max(0.3, H)
    gh.inputs["To Min"].default_value = 0.74; gh.inputs["To Max"].default_value = 1.06
    nt.links.new(sep_p.outputs["Z"], gh.inputs["Value"])
    gn = _n(nt, "ShaderNodeMapRange"); gn.inputs["From Min"].default_value = -1.0; gn.inputs["From Max"].default_value = 1.0
    gn.inputs["To Min"].default_value = 0.72; gn.inputs["To Max"].default_value = 1.1
    nt.links.new(sep_n.outputs["Z"], gn.inputs["Value"])
    g = _n(nt, "ShaderNodeMath", operation='MULTIPLY'); nt.links.new(gh.outputs["Result"], g.inputs[0]); nt.links.new(gn.outputs["Result"], g.inputs[1])
    mul = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='MULTIPLY')
    S(mul, "Factor_Float").default_value = 1.0
    nt.links.new(col, S(mul, "A_Color")); nt.links.new(g.outputs[0], S(mul, "B_Color"))
    col = S(mul, "Result_Color", out=True)
    # sorot hangat di sisi atas (kesan cahaya matahari dilukis)
    hi = float(m.get("hi", 0.22))
    hr = _n(nt, "ShaderNodeMapRange"); hr.inputs["From Min"].default_value = 0.5; hr.inputs["From Max"].default_value = 1.0
    hr.inputs["To Min"].default_value = 0.0; hr.inputs["To Max"].default_value = hi
    nt.links.new(sep_n.outputs["Z"], hr.inputs["Value"])
    scr = _n(nt, "ShaderNodeMix", data_type='RGBA', blend_type='SCREEN')
    nt.links.new(hr.outputs["Result"], S(scr, "Factor_Float"))
    nt.links.new(col, S(scr, "A_Color"))
    S(scr, "B_Color").default_value = (1.0, 0.86, 0.55, 1)
    col = S(scr, "Result_Color", out=True)
    # keausan tepi (bukan untuk daun/rumput)
    if L.det_kind(m) != "none" or m.get("wear"):
        col = L.edge_wear(nt, col)
    nt.links.new(col, bsdf.inputs["Base Color"])


def wind_weights(objs, z0, z1, power=1.4):
    """Bobot angin (warna vertex R) dari tinggi dunia: z0 = mulai bergoyang, z1 = goyang penuh."""
    for o in objs:
        if o.type != 'MESH':
            continue
        me = o.data
        ca = me.color_attributes.get("Col") or me.color_attributes.new("Col", 'BYTE_COLOR', 'POINT')
        mw = o.matrix_world
        for i, v in enumerate(me.vertices):
            z = (mw @ v.co).z
            w = max(0.0, min(1.0, (z - z0) / max(1e-4, z1 - z0))) ** power
            ca.data[i].color = (w, w, w, 1.0)
        me.color_attributes.active_color = ca


def bake_static(objs, key, size=1024, samples=24, wind=False):
    import numpy as np
    if wind:
        size = min(size, 512)      # daun/rumput kecil di layar & bergoyang: 512 px cukup, hemat APK
    meshes = [o for o in objs if o.type == 'MESH']
    H = max((o.matrix_world @ Vector(c)).z for o in meshes for c in o.bound_box)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
    # UV bersama: semua objek di-unwrap bersama dalam satu ruang UV
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.01)
    bpy.ops.object.mode_set(mode='OBJECT')
    col = bpy.data.images.new(key + "_col", size, size)
    ao = bpy.data.images.new(key + "_ao", size, size)
    mats = list(dict.fromkeys(m for o in meshes for m in o.data.materials if m))
    imgs = []
    for m in mats:
        if "_g" not in m.name.split("ntd_")[-1]:
            _shade_nodes(m, H)
        im = m.node_tree.nodes.new("ShaderNodeTexImage")
        imgs.append((m.node_tree, im))
    for nt, im in imgs:
        im["ntd_bake"] = 1
    ids = L.bake_ids(meshes, size)     # sebelum pass warna: emisi sementara dipulihkan sesudahnya
    for m in mats:      # bake DIFFUSE mengalikan warna dengan (1 - logam): tanpa ini emas & perunggu jadi cokelat kusam
        m.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 0.0
    for img, typ in ((col, 'DIFFUSE'), (ao, 'AO')):
        for nt, im in imgs:
            im.image = img
            nt.nodes.active = im
        if typ == 'DIFFUSE':
            bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=4, use_clear=True)
        else:
            bpy.ops.object.bake(type='AO', margin=4, use_clear=True)
    c = np.array(col.pixels[:], dtype=np.float32).reshape(size, size, 4)
    a = np.array(ao.pixels[:], dtype=np.float32).reshape(size, size, 4)
    occ = 0.4 + 0.6 * np.clip(a[..., :1] * 1.08, 0, 1)
    px = c.copy()
    px[..., :3] = np.clip(c[..., :3] * occ, 0, 1)
    px[..., 3] = 1.0 if wind else np.clip(ids, 0, 1)   # alfa = id detail (daun bergoyang: tanpa detail)
    tex = bpy.data.images.new(key + "_tex", size, size, alpha=not wind)   # alfa = id detail
    tex.pixels = px.ravel()
    path = os.path.join(L.OUT, "export", key + "_tex.png")
    tex.filepath_raw = path
    tex.file_format = 'PNG'
    tex.save()
    tm = bpy.data.materials.new(("ntd_texw_" if wind else "ntd_tex_") + key)
    try:
        tm.use_nodes = True
    except Exception:
        pass
    tb = tm.node_tree.nodes.get("Principled BSDF")
    tb.inputs["Roughness"].default_value = 0.7
    ti = tm.node_tree.nodes.new("ShaderNodeTexImage")
    ti.image = tex
    tm.node_tree.links.new(ti.outputs["Color"], tb.inputs["Base Color"])
    for o in meshes:
        me = o.data
        keep = [m for m in me.materials if m and ("_g" in m.name.split("ntd_")[-1])]
        old = [me.materials[p.material_index] if p.material_index < len(me.materials) else None for p in me.polygons]
        me.materials.clear()
        me.materials.append(tm)
        for m in keep:
            me.materials.append(m)
        for p, m in zip(me.polygons, old):
            p.material_index = (keep.index(m) + 1) if m in keep else 0
    return path
