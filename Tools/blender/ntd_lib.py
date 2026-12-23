"""Pustaka pembuat aset HD Nusantara TD untuk Blender (dijalankan di mode background).

Konvensi (penting untuk Unity):
- Satuan meter, sumbu Z ke atas, karakter MENGHADAP +Y Blender (= -Z Unity = arah maju di game).
- Kaki di z = 0. Tinggi model bebas: runtime Unity menormalkan tinggi per jenis (HdAssets).
- Nama material = "ntd_#rrggbb" atau "ntd_#rrggbb_g1.5" (cahaya). Runtime Unity membaca warna dari
  nama ini lalu memakai material NTD sendiri (URP Simple Lit + instancing), jadi shader FBX diabaikan.
- Setiap bagian tubuh 100% ikut satu tulang (rigid skinning): animasi halus tanpa artefak weight.
- Action = klip animasi: "idle", "walk", "attack", "die" (Unity memotong prefiks "Rig|").
"""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix, Quaternion, Euler

OUT = os.environ.get("NTD_OUT") or os.path.join(os.path.expanduser("~"), "Documents", "NusantaraTD_HD")
DARK = os.environ.get("NTD_DARK") == "1"   # pratinjau malam + bloom untuk menilai efek cahaya
FPS = 30


def reset():
    _parts.clear()   # buang sisa bagian dari model sebelumnya (mis. setelah galat)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def mat(hex_, glow=0.0, rough=0.62, metal=0.0):
    name = "ntd_" + hex_.lower() + ("_g%.1f" % glow if glow > 0 else "")
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    h = hex_.lstrip("#")
    c = [_lin(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4)]
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*c, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if glow > 0:  # kekuatan dibatasi agar pratinjau tidak pucat; nilai asli tersimpan di nama material
        b.inputs["Emission Color"].default_value = (*c, 1)
        b.inputs["Emission Strength"].default_value = glow * 1.6 if DARK else min(glow, 1.2) * 0.6
    m.diffuse_color = (*c, 1)
    return m


# ---------------------------------------------------------------- bagian tubuh
_parts = []


def part(kind, loc, scale, bone, m, rot=(0, 0, 0), seg=16, smooth=True, taper=1.0):
    """kind: sphere | cyl | cone | box | capsule. scale = ukuran penuh (diameter/tinggi) per sumbu."""
    bm = bmesh.new()
    if kind == "sphere":
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg * 5 // 8), radius=0.5)
    elif kind in ("cyl", "cone"):
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg,
                              radius1=0.5, radius2=0.0 if kind == "cone" else 0.5 * taper, depth=1.0)
    elif kind == "capsule":
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg * 5 // 8), radius=0.5)
        for v in bm.verts:  # bulat panjang: tengah diregangkan
            v.co.z = v.co.z * 0.5 + (0.25 if v.co.z > 0 else -0.25)
    else:
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.12, segments=2, affect='EDGES', profile=0.5)
    M = (Matrix.Translation(Vector(loc)) @ Euler([math.radians(a) for a in rot], 'XYZ').to_matrix().to_4x4()
         @ Matrix.Diagonal((*scale, 1)))
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    me = bpy.data.meshes.new("p")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new("p", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(m)
    vg = ob.vertex_groups.new(name=bone)
    vg.add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    _parts.append(ob)
    return ob


def mirror(kind, loc, scale, bone, m, rot=(0, 0, 0), sided=True, **kw):
    """Bagian kiri-kanan; loc x positif = sisi kanan (+X). sided=True: tulang berakhiran .R/.L,
    sided=False: kedua sisi ikut tulang yang sama (mis. mata ikut "head")."""
    part(kind, loc, scale, bone + (".R" if sided else ""), m, rot, **kw)
    part(kind, (-loc[0], loc[1], loc[2]), scale, bone + (".L" if sided else ""), m, (rot[0], -rot[1], -rot[2]), **kw)


def ring(kind, n, radius, z, scale, bone, m, rot=(0, 0, 0), y0=0.0, phase=0.0, tilt=0.0, **kw):
    """n bagian melingkar (mis. rumbai baju, duri, bulu)."""
    for i in range(n):
        a = phase + 2 * math.pi * i / n
        part(kind, (math.cos(a) * radius, y0 + math.sin(a) * radius, z), scale, bone, m,
             (rot[0] + tilt * math.sin(a), rot[1] - tilt * math.cos(a), rot[2] + math.degrees(a)), **kw)


PI = math.pi


# ---------------------------------------------------------------- tubuh organik (metaball)
MB_K = 1.148  # diameter permukaan = MB_K * radius * size (threshold 0.6, stiffness 2; diukur di Blender 5.2)


def seg(bone, a, b, r0, r1=None, n=None):
    """Elemen bulat berderet dari titik a ke b (lengan, kaki, ekor). r = jari-jari permukaan."""
    r1 = r0 if r1 is None else r1
    a, b = Vector(a), Vector(b)
    L_ = (b - a).length
    n = n or max(2, int(L_ / (min(r0, r1) * 0.9)) + 1)
    return [(bone, tuple(a.lerp(b, i / (n - 1))), (2 * (r0 + (r1 - r0) * i / (n - 1)),) * 3, (0, 0, 0)) for i in range(n)]


def sym(elems):
    """Cerminkan elemen sisi kanan (+X, tulang .R) ke kiri (.L)."""
    out = []
    for bone, co, ext, rot in elems:
        out.append((bone.replace(".R", ".L"), (-co[0], co[1], co[2]), ext, (rot[0], -rot[1], -rot[2])))
    return out


def blob(elems, m, tris=2600, res=0.016, name="blob"):
    """elems: list (tulang, pusat, ukuran_penuh_xyz, rotasi_derajat). Elemen yang berdekatan menyatu
    jadi satu permukaan mulus. Bobot tulang dihitung dari pengaruh tiap elemen (2 tulang terkuat)."""
    mb = bpy.data.metaballs.new(name)
    mb.resolution = mb.render_resolution = res
    mb.threshold = 0.6
    ob = bpy.data.objects.new(name + "_mb", mb)
    bpy.context.scene.collection.objects.link(ob)
    info = []
    for bone, co, ext, rot in elems:
        r = max(ext) / MB_K
        e = mb.elements.new(type='ELLIPSOID')
        e.co = co
        e.radius = r
        e.size_x, e.size_y, e.size_z = (x / max(ext) for x in ext)
        q = Euler([math.radians(a) for a in rot], 'XYZ').to_quaternion()
        e.rotation = q
        e.stiffness = 2.0
        info.append((bone, Vector(co), q.inverted(), Vector((e.size_x, e.size_y, e.size_z)) * r))
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob)
    mo = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(mo)
    cur = len(me.polygons) * 2
    sm = mo.modifiers.new("halus", 'SMOOTH')   # hilangkan gelombang khas metaball sebelum dirampingkan
    sm.factor, sm.iterations = 0.6, 6
    if tris and cur > tris:
        d = mo.modifiers.new("dec", 'DECIMATE')
        d.ratio = tris / cur
    dg = bpy.context.evaluated_depsgraph_get()
    me2 = bpy.data.meshes.new_from_object(mo.evaluated_get(dg))
    mo.modifiers.clear()
    mo.data = me2
    me = me2
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(m)
    groups = {}
    for v in me.vertices:
        w = {}
        for bone, c, qi, sz in info:
            q = qi @ (v.co - c)
            t = (q.x / sz.x) ** 2 + (q.y / sz.y) ** 2 + (q.z / sz.z) ** 2
            f = max(0.0, 1.0 - t) ** 2 + 1e-6 / (1.0 + t)   # suku kecil: vertex di luar semua elemen tetap dapat tulang terdekat
            w[bone] = w.get(bone, 0.0) + f
        top = sorted(w.items(), key=lambda kv: -kv[1])[:2]
        tot = sum(x for _, x in top)
        for bone, x in top:
            if x / tot < 0.08:
                continue
            g = groups.get(bone) or mo.vertex_groups.new(name=bone)
            groups[bone] = g
            g.add([v.index], x / tot, 'REPLACE')
    _parts.append(mo)
    return mo


def join(name):
    global _parts
    bpy.ops.object.select_all(action='DESELECT')
    for o in _parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = _parts[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    _parts = []
    return ob


# ---------------------------------------------------------------- rig
def rig(bones, mesh):
    """bones: list (nama, head, tail, parent). Nama berakhiran .R otomatis dicerminkan ke .L."""
    full = []
    for n, h, t, p in bones:
        full.append((n, h, t, p))
        if n.endswith(".R"):
            pl = p[:-2] + ".L" if p and p.endswith(".R") else p
            full.append((n[:-2] + ".L", (-h[0], h[1], h[2]), (-t[0], t[1], t[2]), pl))
    arm = bpy.data.armatures.new("Rig")
    ob = bpy.data.objects.new("Rig", arm)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, h, t, p in full:
        eb = arm.edit_bones.new(n)
        eb.head, eb.tail = Vector(h), Vector(t)
        if p:
            eb.parent = arm.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    mesh.parent = ob
    md = mesh.modifiers.new("Armature", 'ARMATURE')
    md.object = ob
    for pb in ob.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return ob


def _wq(pb, rx=0, ry=0, rz=0):
    """Rotasi dalam sumbu DUNIA (pose istirahat) -> kuaternion lokal tulang."""
    qw = (Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ')).to_quaternion()
    R = pb.bone.matrix_local.to_quaternion()
    return R.inverted() @ qw @ R


def _wl(pb, v):
    R = pb.bone.matrix_local.to_3x3()
    return R.transposed() @ Vector(v)


def anim(ob, name, frames, keys, loop=True):
    """keys: {tulang: [(frame, (rx,ry,rz) derajat dunia, (dx,dy,dz) atau None[, skala]), ...]}.
    Tulang yang tidak disebut dikunci di pose istirahat agar klip tidak mewarisi pose klip lain."""
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    ob.animation_data_create()
    ob.animation_data.action = act
    try:
        if act.slots and ob.animation_data.action_slot is None:
            ob.animation_data.action_slot = act.slots[0]
    except Exception:
        pass
    for pb in ob.pose.bones:
        ks = keys.get(pb.name) or [(0, (0, 0, 0), None), (frames, (0, 0, 0), None)]
        if loop and ks[-1][0] != frames:  # tutup loop dengan pose awal
            ks = ks + [(frames,) + tuple(ks[0][1:])]
        for k in ks:
            f, r, l = k[0], k[1], k[2]
            sc = k[3] if len(k) > 3 and k[3] is not None else 1.0
            pb.rotation_quaternion = _wq(pb, *r)
            pb.location = _wl(pb, l) if l else Vector((0, 0, 0))
            pb.scale = Vector((sc, sc, sc)) if isinstance(sc, (int, float)) else Vector(sc)
            pb.keyframe_insert("rotation_quaternion", frame=f)
            pb.keyframe_insert("location", frame=f)
            pb.keyframe_insert("scale", frame=f)
    act.frame_range = (0, frames)
    try:
        act.use_cyclic = loop
    except Exception:
        pass
    return act


def flick(frames, n=7, a=12.0, s0=0.85, s1=1.15, seed=1, axis=1):
    """Kunci acak-berulang untuk lidah api: goyang + skala berdenyut (tutup loop sendiri)."""
    import random
    rnd = random.Random(seed)
    out = []
    for i in range(n):
        f = round(frames * i / (n - 1))
        if i == n - 1:
            out.append((f,) + tuple(out[0][1:]))
            break
        v = [0, 0, 0]
        v[axis] = rnd.uniform(-a, a)
        out.append((f, tuple(v), None, rnd.uniform(s0, s1)))
    return out


def sway(a, n=5, frames=20, phase=0.0, axis=0, base=(0, 0, 0)):
    """Kunci sinus sederhana di satu sumbu dunia: osilasi +/-a derajat selama `frames`."""
    out = []
    for i in range(n):
        f = round(frames * i / (n - 1))
        v = list(base)
        v[axis] += a * math.sin(2 * math.pi * (i / (n - 1)) + phase)
        out.append((f, tuple(v), None))
    return out


# ---------------------------------------------------------------- ekspor & cek
def export(ob_rig, key):
    path = os.path.join(OUT, "export", key + ".fbx")
    ob_rig.animation_data.action = None
    for pb in ob_rig.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
        pb.scale = Vector((1, 1, 1))
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, use_armature_deform_only=False, mesh_smooth_type='FACE',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, use_mesh_modifiers=False)
    return path


def stats(mesh):
    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    bb = [mesh.matrix_world @ Vector(c) for c in mesh.bound_box]
    return {"tris": tris, "height": round(max(v.z for v in bb) - min(v.z for v in bb), 3),
            "width": round(max(v.x for v in bb) - min(v.x for v in bb), 3)}


def verify(path):
    """Impor ulang FBX ke adegan kosong: cek klip animasi & ukuran yang benar-benar terekspor."""
    before = set(bpy.data.actions.keys())
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=path)
    acts = sorted(a for a in bpy.data.actions.keys() if a not in before)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    return {"actions": acts, "meshes": len(meshes), "bones": sum(len(o.data.bones) for o in bpy.data.objects if o.type == 'ARMATURE')}


# ---------------------------------------------------------------- pratinjau
def _bloom(sc):
    """Pendar (glare bloom) di compositor; API compositor berbeda antar versi Blender, jadi dicoba bertahap."""
    try:
        try:
            ng = bpy.data.node_groups.new("NTD_Comp", "CompositorNodeTree")
            sc.compositing_node_group = ng
            rl = ng.nodes.new("CompositorNodeRLayers")
            out = ng.nodes.new("NodeGroupOutput")
            ng.interface.new_socket("Image", in_out='OUTPUT', socket_type='NodeSocketColor')
            gl = ng.nodes.new("CompositorNodeGlare")
            for nm, v in (("Type", "Bloom"), ("Quality", "High")):
                try:
                    gl.inputs[nm].default_value = v
                except Exception:
                    pass
            try:
                gl.glare_type = 'BLOOM'
            except Exception:
                pass
            for nm, v in (("Threshold", 0.8), ("Strength", 1.8), ("Size", 0.8)):
                try:
                    gl.inputs[nm].default_value = v
                except Exception:
                    pass
            ng.links.new(rl.outputs["Image"], gl.inputs["Image"])
            ng.links.new(gl.outputs["Image"], out.inputs[0])
        except Exception:
            sc.use_nodes = True
            nt = sc.node_tree
            rl = nt.nodes.get("Render Layers") or nt.nodes.new("CompositorNodeRLayers")
            comp = nt.nodes.get("Composite") or nt.nodes.new("CompositorNodeComposite")
            gl = nt.nodes.new("CompositorNodeGlare")
            gl.glare_type = 'BLOOM' if hasattr(gl, "glare_type") else gl.glare_type
            gl.threshold = 0.9
            nt.links.new(rl.outputs["Image"], gl.inputs["Image"])
            nt.links.new(gl.outputs["Image"], comp.inputs["Image"])
    except Exception as e:
        print("NTD bloom gagal:", e)


def preview(ob_rig, key, shots, target=(0, 0, 0.4), dist=2.0, size=640):
    """shots: list (nama_action, frame, sudut_kamera_derajat). Sudut 0 = tampak depan (+Y)."""
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
        try:
            sc.render.engine = eng
            break
        except Exception:
            continue
    sc.render.resolution_x = sc.render.resolution_y = size
    try:
        sc.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    sc.render.film_transparent = False
    w = bpy.data.worlds.new("W")
    sc.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.03, 0.04, 0.09, 1) if DARK else (0.30, 0.34, 0.42, 1)
    bg.inputs[1].default_value = 1.0 if DARK else 0.9
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy = 1.1 if DARK else 3.5
    if DARK:
        sun.data.color = (0.6, 0.7, 1.0)
        _bloom(sc)
    sun.rotation_euler = Euler((math.radians(-48), 0, math.radians(-30)))   # menyinari muka (+Y)
    sc.collection.objects.link(sun)
    if not DARK:   # lampu tepi dari belakang, meniru rim light shader game
        rim = bpy.data.objects.new("Rim", bpy.data.lights.new("Rim", 'SUN'))
        rim.data.energy = 1.6; rim.data.color = (1.0, 0.85, 0.6)
        rim.rotation_euler = Euler((math.radians(65), 0, math.radians(40)))
        sc.collection.objects.link(rim)
    floor = bpy.data.meshes.new("F")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=3)
    bm.to_mesh(floor)
    bm.free()
    fo = bpy.data.objects.new("Floor", floor)
    fo.data.materials.append(mat("#1e2a22" if DARK else "#4d5560", rough=0.9))
    sc.collection.objects.link(fo)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = 50
    sc.collection.objects.link(cam)
    sc.camera = cam
    outs = []
    if os.environ.get("NTD_FAST"):
        shots, dist = shots[2:3] if os.environ.get("NTD_ATK") else shots[:1], dist * 0.72
        if os.environ.get("NTD_SHOT"):      # mis. NTD_SHOT="win:20:25"
            q = os.environ["NTD_SHOT"].split(":")
            if q[0] in bpy.data.actions:
                shots = [(q[0], int(q[1]), float(q[2]))]
    for i, (act, frame, ang) in enumerate(shots):
        ob_rig.animation_data.action = bpy.data.actions[act]
        try:
            ob_rig.animation_data.action_slot = bpy.data.actions[act].slots[0]
        except Exception:
            pass
        sc.frame_set(frame)
        a = math.radians(ang)
        t = Vector(target)
        cam.location = t + Vector((math.sin(a) * dist, math.cos(a) * dist, dist * 0.55))
        cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
        p = os.path.join(OUT, "preview", "%s_%d_%s.png" % (key, i, act))
        sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        outs.append(p)
    return outs


# ---------------------------------------------------------------- tekstur bake (warna bertekstur + AO)
def _sock(node, ident, out=False):
    for sk in (node.outputs if out else node.inputs):
        if sk.identifier == ident:
            return sk
    return (node.outputs if out else node.inputs)[0]


HEIGHT_HINT = 1.0

# ---------------------------------------------------------------- keausan tepi & id detail
# Id detail disimpan di alfa tekstur bake: shader NTD_Static di game memilih kanal tekstur detail bersama
# (Resources/GroundTiles/detail_materials.png: R batu, G kayu, B serat/anyaman, A logam) berdasarkan nilai ini.
DET_ID = {"none": 1.0, "stone": 0.8, "wood": 0.6, "fiber": 0.4, "metal": 0.2}


def det_kind(m):
    """Jenis detail material: tag eksplisit m["det"], atau tebakan dari warna/kekasaran/logam."""
    if m.get("det"):
        return m["det"]
    if "_g" in m.name.split("ntd_")[-1]:
        return "none"
    b = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
    if b is None:
        return "none"
    if b.inputs["Metallic"].default_value >= 0.5:
        return "metal"
    if m.get("moss"):
        return "stone"
    import colorsys
    c = b.inputs["Base Color"].default_value
    srgb = [(1.055 * x ** (1 / 2.4) - 0.055) if x > 0.0031308 else x * 12.92 for x in c[:3]]
    h, s, v = colorsys.rgb_to_hsv(*[max(0.0, min(1.0, x)) for x in srgb])
    h *= 360
    rough = b.inputs["Roughness"].default_value
    if s < 0.18:
        return "stone" if rough >= 0.75 else "none"
    if 70 <= h <= 170:
        return "none"           # daun, rumput, lumut
    if (h <= 22 or h >= 340) and s > 0.45:
        return "stone"          # bata, genteng
    if 15 <= h <= 60:
        return "wood" if v < 0.62 else "fiber"
    return "none"


def edge_wear(nt, col, amount=0.32, radius=0.012):
    """Tepi cembung lebih terang & sedikit pudar (aus), putus-putus oleh noise. Mengembalikan soket warna baru."""
    S = _sock
    bev = nt.nodes.new("ShaderNodeBevel")
    bev.inputs["Radius"].default_value = radius
    try:
        bev.samples = 6
    except Exception:
        pass
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    dot = nt.nodes.new("ShaderNodeVectorMath"); dot.operation = 'DOT_PRODUCT'
    nt.links.new(bev.outputs["Normal"], dot.inputs[0]); nt.links.new(geo.outputs["Normal"], dot.inputs[1])
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = 0.985; mr.inputs["From Max"].default_value = 0.86
    mr.inputs["To Min"].default_value = 0.0; mr.inputs["To Max"].default_value = 1.0
    nt.links.new(S(dot, "Value", out=True), mr.inputs["Value"])
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 18.0; nz.inputs["Detail"].default_value = 4.0
    nt.links.new(geo.outputs["Position"], nz.inputs["Vector"])
    br = nt.nodes.new("ShaderNodeMapRange")
    br.inputs["From Min"].default_value = 0.38; br.inputs["From Max"].default_value = 0.62
    nt.links.new(nz.outputs["Fac"], br.inputs["Value"])
    mm = nt.nodes.new("ShaderNodeMath"); mm.operation = 'MULTIPLY'; mm.use_clamp = True
    nt.links.new(mr.outputs["Result"], mm.inputs[0]); nt.links.new(br.outputs["Result"], mm.inputs[1])
    am = nt.nodes.new("ShaderNodeMath"); am.operation = 'MULTIPLY'
    nt.links.new(mm.outputs[0], am.inputs[0]); am.inputs[1].default_value = amount
    scr = nt.nodes.new("ShaderNodeMix"); scr.data_type = 'RGBA'; scr.blend_type = 'SCREEN'
    nt.links.new(am.outputs[0], S(scr, "Factor_Float"))
    nt.links.new(col, S(scr, "A_Color"))
    S(scr, "B_Color").default_value = (1.0, 0.93, 0.8, 1)
    return S(scr, "Result_Color", out=True)


def bake_ids(meshes, size, margin=4):
    """Bake id detail (lihat DET_ID) ke gambar Non-Color lewat pass EMIT; mengembalikan array (size, size)."""
    import numpy as np
    img = bpy.data.images.new("ntd_ids", size, size)
    try:
        img.colorspace_settings.name = 'Non-Color'
    except Exception:
        pass
    saved = []
    mats = list(dict.fromkeys(m for o in meshes for m in o.data.materials if m))
    for m in mats:
        nt = m.node_tree
        b = nt.nodes.get("Principled BSDF")
        v = DET_ID.get(det_kind(m), 1.0)
        ec, es = b.inputs["Emission Color"], b.inputs["Emission Strength"]
        links = [l for l in nt.links if l.to_socket == ec]
        saved.append((m, tuple(ec.default_value), es.default_value))
        for l in links:
            nt.links.remove(l)
        ec.default_value = (v, v, v, 1)
        es.default_value = 1.0
        for nd in nt.nodes:
            if nd.type == 'TEX_IMAGE' and nd.image is None:
                pass
        im = None
        for nd in nt.nodes:
            if nd.type == 'TEX_IMAGE' and nd.get("ntd_bake"):
                im = nd
        if im is None:
            im = nt.nodes.new("ShaderNodeTexImage"); im["ntd_bake"] = 1
        im.image = img
        nt.nodes.active = im
    bpy.ops.object.bake(type='EMIT', margin=margin, use_clear=True)
    for m, c, s in saved:
        b = m.node_tree.nodes.get("Principled BSDF")
        b.inputs["Emission Color"].default_value = c
        b.inputs["Emission Strength"].default_value = s
    return np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)[..., 0]


def char_kind(m):
    """Jenis bahan karakter untuk relief & kilau lukisan: tag m["kind"], atau tebakan dari kekasaran/logam/kecerahan."""
    if m.get("kind"):
        return m["kind"]
    b = m.node_tree.nodes.get("Principled BSDF")
    if b.inputs["Metallic"].default_value >= 0.4:
        return "metal"
    c = b.inputs["Base Color"].default_value
    if max(c[:3]) < 0.02:
        return "hair"
    return "cloth" if b.inputs["Roughness"].default_value >= 0.78 else "skin"


# skala noise (xyz), detail, kedalaman relief (m), kekuatan relief yang dilukis, variasi warna
KIND = {
    "skin": ((9, 9, 9), 4.0, 0.030, 1.0, 0.20),
    "face": ((7, 7, 7), 2.0, 0.012, 0.35, 0.07),      # kulit manusia: halus, tanpa bintil
    "fur": ((26, 26, 5), 4.0, 0.035, 1.3, 0.32),
    "hair": ((34, 34, 2.5), 2.0, 0.020, 1.10, 0.18),
    "cloth": ((13, 13, 2.2), 3.0, 0.034, 1.1, 0.14),
    "metal": ((16, 16, 16), 2.0, 0.008, 0.90, 0.10),
}
FLAME = ((1.0, 0.60, 0.09), (1.0, 0.22, 0.012), (0.55, 0.022, 0.008))   # pangkal -> tengah -> ujung lidah api (linear)
PAINT_LIGHT = (0.32, 0.45, 0.83)   # arah cahaya lukisan: atas-depan-kanan (muka model = +Y)


def paint_flame(m):
    """Api bergradasi: kuning terang di pangkal ke merah di ujung, dijilat noise. m["span"] = (z pangkal, z ujung).
    Mengembalikan masker cahaya (alfa tekstur) supaya tetap menyala tanpa warna rata."""
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    z0, z1 = m["span"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (11, 11, 4)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Detail"].default_value = 3.0; nz.inputs["Scale"].default_value = 1.0
    nt.links.new(mp.outputs[0], nz.inputs["Vector"])
    sep = nt.nodes.new("ShaderNodeSeparateXYZ"); nt.links.new(tc.outputs["Object"], sep.inputs[0])
    mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["From Min"].default_value = z0; mr.inputs["From Max"].default_value = z1
    nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
    ad = nt.nodes.new("ShaderNodeMath"); ad.operation = 'MULTIPLY_ADD'; ad.inputs[1].default_value = 0.9
    nt.links.new(nz.outputs[0], ad.inputs[0]); nt.links.new(mr.outputs[0], ad.inputs[2])
    su = nt.nodes.new("ShaderNodeMath"); su.operation = 'SUBTRACT'; su.inputs[1].default_value = 0.45; su.use_clamp = True
    nt.links.new(ad.outputs[0], su.inputs[0])
    cr = nt.nodes.new("ShaderNodeValToRGB")
    cr.color_ramp.elements[0].color = (*FLAME[0], 1); cr.color_ramp.elements[1].color = (*FLAME[2], 1)
    cr.color_ramp.elements.new(0.5).color = (*FLAME[1], 1)
    nt.links.new(su.outputs[0], cr.inputs[0])
    nt.links.new(cr.outputs["Color"], bsdf.inputs["Base Color"])
    ms = nt.nodes.new("ShaderNodeMapRange"); ms.inputs["To Min"].default_value = 0.62; ms.inputs["To Max"].default_value = 0.40
    nt.links.new(su.outputs[0], ms.inputs["Value"])
    return ms.outputs[0]


def flame_mat(name, z0, z1):
    """Bahan api bergradasi untuk karakter (lihat paint_flame)."""
    m = mat("#ff8a%02x" % (int(name) % 256), rough=0.9)
    m["kind"] = "flame"; m["span"] = (z0, z1)
    return m


def fur(src, bone, m, n=140, length=0.09, width=0.03, zmin=0.0, zmax=9.9, droop=0.75, seed=3, pred=None):
    """Jumbai bulu kerucut kecil tersebar di permukaan `src`, rebah ke bawah: siluet berbulu tanpa tekstur transparan."""
    import random
    rnd = random.Random(seed)
    src.data.calc_loop_triangles()
    tris = [t for t in src.data.loop_triangles if zmin < t.center.z < zmax and (pred is None or pred(t.center, t.normal))]
    acc, tot = [], 0.0
    for t in tris:
        tot += t.area; acc.append(tot)
    import bisect
    bm = bmesh.new()
    for _ in range(n):
        t = tris[min(len(tris) - 1, bisect.bisect(acc, rnd.random() * tot))]
        a, b_, c = (src.data.vertices[i].co for i in t.vertices)
        u, v = rnd.random(), rnd.random()
        if u + v > 1:
            u, v = 1 - u, 1 - v
        p = a + (b_ - a) * u + (c - a) * v
        nrm = t.normal.copy()
        d = (nrm * (1 - droop) + Vector((rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), -droop)))
        d = (d - nrm * min(0.0, d.dot(nrm) - 0.22)).normalized()   # selalu sedikit keluar dari kulit
        side = d.cross(nrm).normalized()
        L_ = length * rnd.uniform(0.7, 1.25); w = width * rnd.uniform(0.8, 1.2)
        base = p - nrm * w * 0.35
        q = [bm.verts.new(base + side * w), bm.verts.new(base + nrm * w * 0.9), bm.verts.new(base - side * w), bm.verts.new(p + d * L_)]
        for tri in ((q[0], q[1], q[3]), (q[1], q[2], q[3])):
            f = bm.faces.new(tri); f.normal_update()
            if f.normal.dot(nrm) < 0:
                f.normal_flip()
    me = bpy.data.meshes.new("bulu"); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("bulu", me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(m)
    for f in me.polygons:
        f.use_smooth = True
    ob.vertex_groups.new(name=bone).add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    _parts.append(ob)
    return ob


def paint_char(m, vein=None):
    """Bangun warna "lukisan tangan" untuk satu bahan karakter: variasi rona, relief bahan yang disinari dari atas,
    gradasi hangat (atas) ke dingin (bawah), dan tepi terang. Mengembalikan soket masker urat (atau None)."""
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    base = tuple(bsdf.inputs["Base Color"].default_value)
    kind = char_kind(m)
    if kind == "flame":
        return paint_flame(m)
    sc, det, depth, relief, var = KIND[kind]
    if min(base[:3]) > 0.45 and kind == "cloth":
        var *= 0.4      # kain putih: bercak halus saja, jangan tampak kotor
    N = nt.nodes.new
    L = nt.links.new

    def math_(op, a, b_=None, c=None, clamp=False):
        n = N("ShaderNodeMath"); n.operation = op; n.use_clamp = clamp
        for i_, v in enumerate((a, b_, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                n.inputs[i_].default_value = v
            else:
                L(v, n.inputs[i_])
        return n.outputs[0]

    def noise_(scale, detail, vec):
        n = N("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
        L(vec, n.inputs["Vector"])
        return n.outputs[0]

    def dot_(a, vec):
        n = N("ShaderNodeVectorMath"); n.operation = 'DOT_PRODUCT'; n.inputs[1].default_value = vec
        L(a, n.inputs[0])
        return _sock(n, "Value", out=True)

    def mix_(mode, fac, a, b_):
        n = N("ShaderNodeMix"); n.data_type = 'RGBA'; n.blend_type = mode
        for ident, v in (("Factor_Float", fac), ("A_Color", a), ("B_Color", b_)):
            s = _sock(n, ident)
            if isinstance(v, (int, float, tuple)):
                s.default_value = v
            else:
                L(v, s)
        return _sock(n, "Result_Color", out=True)

    obj = N("ShaderNodeTexCoord").outputs["Object"]
    nrm = N("ShaderNodeNewGeometry").outputs["Normal"]
    mp = N("ShaderNodeMapping"); mp.inputs["Scale"].default_value = sc
    L(obj, mp.inputs["Vector"])
    h = noise_(1.0, det, mp.outputs[0])
    # rona: bercak besar ke arah lebih gelap-jenuh dan lebih terang-hangat
    big = noise_(4.5, 3.0, obj)
    dark = tuple(max(0.0, x * (1 - 1.6 * var)) for x in base[:3]) + (1,)
    lite = tuple(min(1.0, x * (1 + 1.3 * var) + 0.02 * var * k) for x, k in zip(base[:3], (3, 2, 1))) + (1,)
    col = mix_('MIX', math_('MULTIPLY_ADD', big, 3.0, -1.0, clamp=True), dark, lite)
    # lembah relief sedikit lebih gelap, lalu punggung relief disinari
    col = mix_('MULTIPLY', math_('MULTIPLY_ADD', h, -4.0 * var - 1.0, 2.0 * var + 0.62, clamp=True), col, (0.42, 0.36, 0.40, 1))
    bp = N("ShaderNodeBump"); bp.inputs["Strength"].default_value = 1.0; bp.inputs["Distance"].default_value = depth
    L(h, bp.inputs["Height"])
    lit = math_('SUBTRACT', dot_(bp.outputs["Normal"], PAINT_LIGHT), dot_(nrm, PAINT_LIGHT))
    lit = math_('MULTIPLY_ADD', lit, relief, 0.5, clamp=True)
    cmb = N("ShaderNodeCombineColor")
    for k in range(3):
        L(lit, cmb.inputs[k])
    col = mix_('OVERLAY', 0.85, col, cmb.outputs[0])
    # cahaya atas hangat, bawah kebiruan; kaki lebih gelap supaya karakter "berdiri" di tanah
    up = math_('MULTIPLY_ADD', dot_(nrm, (0.0, 0.25, 0.97)), 0.5, 0.5, clamp=True)
    col = mix_('MULTIPLY', 1.0, col, mix_('MIX', up, (0.60, 0.60, 0.78, 1), (1.16, 1.10, 1.0, 1)))
    sep = N("ShaderNodeSeparateXYZ"); L(obj, sep.inputs[0])
    foot = math_('MULTIPLY_ADD', sep.outputs["Z"], 1.0 / max(0.3, HEIGHT_HINT * 0.55), 0.0, clamp=True)
    col = mix_('MULTIPLY', 1.0, col, mix_('MIX', foot, (0.68, 0.66, 0.74, 1), (1.04, 1.03, 1.0, 1)))
    col = edge_wear(nt, col, amount=0.42 if kind in ("metal", "skin") else 0.12 if kind == "face" else 0.24, radius=0.010)
    mask = None
    if vein is not None:
        color, (vs, vw, vc, vk) = vein
        # garis kontur noise; tebal-tipis dan putus oleh noise kedua sehingga tampak seperti urat, bukan jaring rata
        d = math_('ABSOLUTE', math_('SUBTRACT', noise_(vs, 1.5, obj), 0.5))
        area = math_('MULTIPLY_ADD', noise_(2.3, 1.0, obj), 9.0, -9.0 * (1.0 - vc), clamp=True)
        w = math_('MULTIPLY_ADD', area, vw, 1e-4)
        core = math_('MULTIPLY', math_('SUBTRACT', 1.0, math_('DIVIDE', d, w), clamp=True), area)
        halo = math_('MULTIPLY', math_('SUBTRACT', 1.0, math_('DIVIDE', d, math_('MULTIPLY', w, 3.5)), clamp=True), area)
        col = mix_('MULTIPLY', math_('MULTIPLY', halo, 0.75), col, (0.35, 0.25, 0.28, 1))   # kulit gosong di sekitar urat
        mask = math_('MULTIPLY', math_('POWER', core, 0.7), vk, clamp=True)
        col = mix_('MIX', mask, col, (*color, 1))
    L(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0   # bake DIFFUSE mengalikan warna dengan (1 - logam): emas jadi cokelat kusam
    return mask


def drop_hidden(mesh):
    """Buang wajah yang seluruhnya terkubur di dalam bagian lain (alas silinder, pangkal lengan, dst.): segitiga
    lebih sedikit dan ruang tekstur dipakai untuk permukaan yang terlihat. Hanya bagian tertutup rapat & diikat ke tulang
    yang sama dengan wajah itu yang dihitung, supaya tidak ada lubang yang muncul saat sendi bergerak."""
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(mesh.data); bm.faces.ensure_lookup_table(); bm.verts.ensure_lookup_table()
    dl = bm.verts.layers.deform.active
    seen, isl = set(), []
    for f in bm.faces:
        if f.index in seen:
            continue
        st, fs = [f], []
        seen.add(f.index)
        while st:
            x = st.pop(); fs.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y.index not in seen:
                        seen.add(y.index); st.append(y)
        isl.append(fs)

    def bones(vs):
        return {k for v in vs for k, w in v[dl].items() if w > 0.05} if dl is not None else set()

    solid = []
    for k, fs in enumerate(isl):
        if len(fs) < 12 or any(len(e.link_faces) != 2 for f in fs for e in f.edges):
            continue
        vs = list({v for f in fs for v in f.verts}); ix = {v: i for i, v in enumerate(vs)}
        lo = Vector([min(v.co[a] for v in vs) for a in range(3)]); hi = Vector([max(v.co[a] for v in vs) for a in range(3)])
        solid.append((k, BVHTree.FromPolygons([v.co for v in vs], [[ix[v] for v in f.verts] for f in fs]), lo, hi, bones(vs)))
    dirs = [Vector(d).normalized() for d in ((0.31, 0.92, 0.22), (-0.72, 0.13, 0.68), (0.25, -0.55, -0.8))]

    def inside(p, t, lo, hi):
        if any(p[a] < lo[a] or p[a] > hi[a] for a in range(3)):
            return False
        for d in dirs:
            _, n, _, _ = t.ray_cast(p, d)
            if n is None or n.dot(d) < 0:
                return False
        return True

    dead = []
    for k, fs in enumerate(isl):
        for f in fs:
            fb = bones(f.verts)
            pts = [f.calc_center_median()] + [v.co for v in f.verts]
            if any(sk != k and fb <= sb and all(inside(q, t, lo, hi) for q in pts) for sk, t, lo, hi, sb in solid):
                dead.append(f)
    n = len(dead)
    bmesh.ops.delete(bm, geom=dead, context='FACES')
    bm.to_mesh(mesh.data); bm.free()
    return n


def bake_vein(mesh, masks, imgs, size):
    """Bake masker urat (0..1) lewat pass EMIT. masks: {material: soket masker atau None}."""
    import numpy as np
    img = bpy.data.images.new("ntd_vein", size, size)
    try:
        img.colorspace_settings.name = 'Non-Color'
    except Exception:
        pass
    undo = []
    for m, im in imgs:
        nt = m.node_tree
        b = nt.nodes.get("Principled BSDF")
        ec, es = b.inputs["Emission Color"], b.inputs["Emission Strength"]
        undo.append((b, tuple(ec.default_value), es.default_value, nt))
        ec.default_value = (0, 0, 0, 1); es.default_value = 1.0
        if masks.get(m.name) is not None:
            nt.links.new(masks[m.name], ec)
        im.image = img
        nt.nodes.active = im
    bpy.ops.object.bake(type='EMIT', margin=4, use_clear=True)
    for b, c, s, nt in undo:
        for l in [l for l in nt.links if l.to_socket == b.inputs["Emission Color"]]:
            nt.links.remove(l)
        b.inputs["Emission Color"].default_value = c
        b.inputs["Emission Strength"].default_value = s
    return np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)[..., :1]


def bake(mesh, key, size=512, samples=24, grain=0.22):
    """UV otomatis, tambahkan variasi noise ke tiap warna, bake warna + ambient occlusion ke satu tekstur,
    lalu ganti semua material non-cahaya dengan satu material "ntd_tex_<kunci>" (tekstur ikut disimpan
    sebagai export/<kunci>_tex.png). Material bercahaya (nama berakhiran _gX) dipertahankan."""
    import numpy as np
    global HEIGHT_HINT
    HEIGHT_HINT = max((mesh.matrix_world @ Vector(c)).z for c in mesh.bound_box)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = samples
    try:
        sc.cycles.use_denoising = False
    except Exception:
        pass
    arm = mesh.parent
    if arm is not None and arm.type == 'ARMATURE':
        arm.data.pose_position = 'REST'
    print("NTD wajah terkubur dibuang:", drop_hidden(mesh), "sisa", len(mesh.data.polygons))
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    col = bpy.data.images.new(key + "_col", size, size)
    ao = bpy.data.images.new(key + "_ao", size, size)
    mats = list(dict.fromkeys(m for m in mesh.data.materials if m))
    nodes_img = []
    imgs, masks = [], {}
    body = None
    if mesh.get("vein"):
        area = {}
        for p in mesh.data.polygons:
            n = mesh.data.materials[p.material_index].name
            area[n] = area.get(n, 0.0) + p.area
        body = max((n for n in area if "_g" not in n.split("ntd_")[-1]), key=lambda n: area[n])
    for m in mats:
        nt = m.node_tree
        if "_g" not in m.name.split("ntd_")[-1] and not m.name.startswith("ntd_tex"):
            masks[m.name] = paint_char(m, (list(mesh["vein"]), list(mesh["vein_set"])) if m.name == body else None)
        im = nt.nodes.new("ShaderNodeTexImage")
        nodes_img.append((nt, im))
        imgs.append((m, im))
    # bake dengan lengan terentang: bagian dalam lengan & sisi badan tidak ikut tergelapkan karena saling menempel
    if arm is not None and arm.type == 'ARMATURE':
        if arm.animation_data:
            arm.animation_data.action = None
        for pb in arm.pose.bones:
            sd = 1 if pb.name.endswith(".R") else -1
            up = pb.name.split(".")[0]
            pb.rotation_quaternion = _wq(pb, 0, -55 * sd if up == "arm" else -7 * sd if up == "leg" else 0, 0)
            pb.location = Vector(); pb.scale = Vector((1, 1, 1))
        arm.data.pose_position = 'POSE'
        bpy.context.view_layer.update()
    # jangkauan AO pendek: ketiak & selangkangan tidak jadi bercak hitam ketika anggota badan terangkat
    if sc.world is None:
        sc.world = bpy.data.worlds.new("AO")
    sc.world.light_settings.distance = 0.11 * HEIGHT_HINT
    for img, typ in ((col, 'DIFFUSE'), (ao, 'AO')):
        for nt, im in nodes_img:
            im.image = img
            nt.nodes.active = im
        if typ == 'DIFFUSE':
            bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=4, use_clear=True)
        else:
            bpy.ops.object.bake(type='AO', margin=4, use_clear=True)
    c = np.array(col.pixels[:], dtype=np.float32).reshape(size, size, 4)
    a = np.array(ao.pixels[:], dtype=np.float32).reshape(size, size, 4)
    # lekukan digelapkan ke rona keunguan (bukan hitam) supaya bayangan tetap berwarna
    occ = np.clip(a[..., :1] * 1.05, 0, 1) ** 1.25
    shade = np.array([0.46, 0.42, 0.50], dtype=np.float32)
    out_px = c.copy()
    out_px[..., :3] = c[..., :3] * (shade + (1 - shade) * occ)
    out_px[..., 3] = 1.0
    if any(x is not None for x in masks.values()):
        v = np.clip(bake_vein(mesh, masks, imgs, size), 0, 1)
        out_px[..., :3] = out_px[..., :3] * (1 - v) + c[..., :3] * v
        # alfa = 1 - porsi cahaya (dibaca NTD_CharLit); warna urat diambil dari RGB
        out_px[..., 3] = 1.0 - v[..., 0]
    tex = bpy.data.images.new(key + "_tex", size, size, alpha=any(x is not None for x in masks.values()))
    tex.alpha_mode = 'CHANNEL_PACKED'
    tex.pixels = out_px.ravel()
    path = os.path.join(OUT, "export", key + "_tex.png")
    tex.filepath_raw = path
    tex.file_format = 'PNG'
    tex.save()
    # satu material bertekstur menggantikan semua material non-cahaya
    tm = bpy.data.materials.new("ntd_tex_" + key)
    try:
        tm.use_nodes = True
    except Exception:
        pass
    tb = tm.node_tree.nodes.get("Principled BSDF")
    tb.inputs["Roughness"].default_value = 0.65
    ti = tm.node_tree.nodes.new("ShaderNodeTexImage")
    ti.image = tex
    tm.node_tree.links.new(ti.outputs["Color"], tb.inputs["Base Color"])
    if any(x is not None for x in masks.values()):
        inv = tm.node_tree.nodes.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
        tm.node_tree.links.new(ti.outputs["Alpha"], inv.inputs[1])
        ml = tm.node_tree.nodes.new("ShaderNodeMath"); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = 1.6
        tm.node_tree.links.new(inv.outputs[0], ml.inputs[0])
        tm.node_tree.links.new(ti.outputs["Color"], tb.inputs["Emission Color"])
        tm.node_tree.links.new(ml.outputs[0], tb.inputs["Emission Strength"])
    me = mesh.data
    keep = [m for m in me.materials if m and ("_g" in m.name.split("ntd_")[-1])]
    old = [me.materials[p.material_index] for p in me.polygons]
    me.materials.clear()
    me.materials.append(tm)
    for m in keep:
        me.materials.append(m)
    for p, m in zip(me.polygons, old):
        p.material_index = (keep.index(m) + 1) if m in keep else 0
    if arm is not None and arm.type == 'ARMATURE':
        for pb in arm.pose.bones:
            pb.rotation_quaternion = Quaternion()
        arm.data.pose_position = 'POSE'
    return path


def finish(key, mesh, ob_rig, shots, texture=True, **kw):
    if texture:
        tex = bake(mesh, key, size=int(os.environ.get("NTD_TEX", "1024")))
    st = stats(mesh)      # setelah wajah terkubur dibuang
    if texture:
        st["tex"] = tex
    path = export(ob_rig, key)          # ekspor dulu: lantai & lampu pratinjau tidak ikut masuk FBX
    pv = preview(ob_rig, key, shots, **kw)
    st.update(verify(path))
    st["fbx"] = path
    st["previews"] = pv
    with open(os.path.join(OUT, "export", key + ".json"), "w") as f:
        json.dump(st, f, indent=1)
    return st


# ================================================================ KIT HUMANOID
def _skin_body(nodes, edges, name="body", subdiv=2, tris=1800):
    """Tubuh organik satu permukaan dari kerangka titik (Skin modifier + Subdivision).
    nodes: list (pusat, (rx, ry)). Menghasilkan mesh tertutup mulus seperti hasil sculpt sederhana."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([n[0] for n in nodes], edges, [])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    sk = ob.modifiers.new("skin", 'SKIN')
    sk.branch_smoothing = 0.85
    sk.use_smooth_shade = True
    ss = ob.modifiers.new("sub", 'SUBSURF')
    ss.levels = ss.render_levels = subdiv
    sv = me.skin_vertices[0].data
    for i, (_, r) in enumerate(nodes):
        sv[i].radius = (r[0] * 1.18, r[1] * 1.18)   # kompensasi penyusutan Subdivision
    sv[0].use_root = True
    dg = bpy.context.evaluated_depsgraph_get()
    me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob)
    mo = bpy.data.objects.new(name, me2)
    bpy.context.scene.collection.objects.link(mo)
    cur = len(me2.polygons) * 2
    if tris and cur > tris:
        d = mo.modifiers.new("dec", 'DECIMATE')
        d.ratio = tris / cur
        dg = bpy.context.evaluated_depsgraph_get()
        me3 = bpy.data.meshes.new_from_object(mo.evaluated_get(dg))
        mo.modifiers.clear()
        mo.data = me3
    for p_ in mo.data.polygons:
        p_.use_smooth = True
    return mo


def _seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab))))
    return (p - (a + ab * t)).length, t


def _geodesic(me, start):
    """Jarak terpendek lewat rusuk mesh dari vertex `start` ke semua vertex."""
    import heapq
    adj = [[] for _ in me.vertices]
    for e in me.edges:
        a, c = e.vertices
        L_ = (me.vertices[a].co - me.vertices[c].co).length
        adj[a].append((c, L_)); adj[c].append((a, L_))
    dist = [1e9] * len(adj); dist[start] = 0.0
    q = [(0.0, start)]
    while q:
        d, v = heapq.heappop(q)
        if d > dist[v]:
            continue
        for n, L_ in adj[v]:
            if d + L_ < dist[n]:
                dist[n] = d + L_
                heapq.heappush(q, (d + L_, n))
    return dist


def _weights_by_bones(mo, segs, radii):
    """Bobot halus dari jarak ke ruas tulang DIBAGI tebal anggota badan (2 terdekat). Lengan dipisahkan dari badan memakai
    jarak menyusuri permukaan dari ujung tangan: pinggang yang kebetulan berdekatan dengan tangan menggantung tidak ikut
    tertarik (dulu membentuk selaput saat tangan terangkat).
    segs: {tulang: (a, b)}, radii: {tulang tanpa sisi: jari-jari}."""
    me = mo.data
    member = {}
    for sfx in (".R", ".L"):
        sh, el = segs["arm" + sfx]; hd = segs["forearm" + sfx][1]
        tip = min(me.vertices, key=lambda v: (v.co - hd).length).index
        geo = _geodesic(me, tip)
        l1, l2 = (el - sh).length, (hd - el).length
        for v in me.vertices:
            d1, t1 = _seg_dist(v.co, sh, el); d2, t2 = _seg_dist(v.co, el, hd)
            along = (1 - t2) * l2 if d2 < d1 else l2 + (1 - t1) * l1
            if geo[v.index] < along * 1.25 + 1.6 * radii["arm"]:
                member[v.index] = (sfx, 0.0 if d2 < d1 else 1 - t1)
    W = []
    for v in me.vertices:
        w = []
        mb = member.get(v.index)
        for bone, (a, b) in segs.items():
            kind = bone.split(".")[0]
            if bone.endswith(".R") and v.co.x < -0.02 or bone.endswith(".L") and v.co.x > 0.02:
                continue
            isarm = kind in ("arm", "forearm")
            if isarm and (mb is None or not bone.endswith(mb[0])):
                continue
            if mb is not None and not isarm and (kind != "spine" or mb[1] < 0.62):
                continue      # di bawah pangkal bahu, lengan hanya milik tulang lengan
            d, _ = _seg_dist(v.co, a, b)
            w.append((1.0 / (d / radii[kind] + 0.1) ** 6, bone))
        w.sort(reverse=True)
        tot = sum(x for x, _ in w[:2])
        W.append({bone: x / tot for x, bone in w[:2]})
    # haluskan bobot menyusuri permukaan: tanpa ini kain di ketiak & bahu robek bergerigi saat lengan terangkat tinggi
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        a, c = e.vertices
        nb[a].append(c); nb[c].append(a)
    for _ in range(14):
        N_ = []
        for v, w in enumerate(W):
            acc = {b_: x * 0.4 for b_, x in w.items()}
            k_ = 0.6 / max(1, len(nb[v]))
            for n in nb[v]:
                for b_, x in W[n].items():
                    acc[b_] = acc.get(b_, 0.0) + x * k_
            N_.append(acc)
        W = N_
    groups = {}
    for v, w in enumerate(W):
        top = sorted(((x, b_) for b_, x in w.items()), reverse=True)[:2]
        tot = sum(x for x, _ in top)
        for x, bone in top:
            if x / tot < 0.04:
                continue
            g = groups.get(bone) or mo.vertex_groups.new(name=bone)
            groups[bone] = g
            g.add([v], x / tot, 'REPLACE')


def _bump(p, c, r, amp):
    """Tonjolan gauss: besar dorongan di titik p untuk pusat c, jari-jari (rx, ry, rz)."""
    d = sum(((p[k] - c[k]) / r[k]) ** 2 for k in range(3))
    return amp * math.exp(-d) if d < 6 else 0.0


def _sculpt(mo, bumps):
    """Dorong permukaan sepanjang normal dengan daftar (pusat, jari-jari, besar): otot, tulang pipi, rongga mata."""
    me = mo.data
    push = [sum(_bump(v.co, c, r, a) for c, r, a in bumps) for v in me.vertices]
    nor = [v.normal.copy() for v in me.vertices]
    for v, n, d in zip(me.vertices, nor, push):
        v.co += n * d
    me.update()


def _head_mesh(center, rx, ry, rz, m, name="kepala", hero=0):
    """Kepala bergaya modern: tengkorak bulat, rahang menyempit ke dagu, pipi lembut, sedikit maju di wajah."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=48 if hero else 28, v_segments=34 if hero else 16, radius=1.0)
    for v in bm.verts:
        x, y, z = v.co
        if z < 0:  # rahang & dagu
            k = -z
            x *= 1.0 - 0.3 * k ** 1.4
            y = y * (1.0 - 0.12 * k) + 0.18 * k * max(0.0, y)
            z *= 1.0 + 0.08 * k
        if y < 0:  # belakang kepala sedikit lebih penuh
            y *= 1.08
        if y > 0.3 and -0.2 < z < 0.25:  # pipi
            x *= 1.04
        v.co = Vector((x * rx, y * ry, z * rz)) + Vector(center)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    mo = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(mo)
    cx, cy, cz = center
    at = lambda x, y, z: (cx + x * rx, cy + y * ry, cz + z * rz)
    rr = lambda k: (k * rx, 0.7 * ry, k * rz)
    _sculpt(mo, [b_ for sd in (1, -1) for b_ in (
        (at(sd * 0.40, 0.90, 0.10), rr(0.26), -0.070 * ry),    # rongga mata
        (at(sd * 0.36, 0.90, 0.46), rr(0.26), 0.060 * ry),     # tulang alis
        (at(sd * 0.60, 0.72, -0.22), rr(0.24), 0.070 * ry),    # tulang pipi
        (at(sd * 0.52, 0.70, -0.60), rr(0.20), -0.050 * ry),   # cekung pipi
    )] + [(at(0, 0.8, -0.95), rr(0.28), 0.090 * ry)])          # dagu
    if hero:   # hidung menyatu dengan wajah (batang, ujung, cuping), alur filtrum, bantalan bibir; hero=2: perempuan, lebih halus
        n = 0.75 if hero == 2 else 1.0
        e3 = lambda a, b_, c: (a * rx, b_ * ry, c * rz)
        _sculpt(mo, [(at(0, 1.0, 0.10), e3(0.13, 0.5, 0.30), 0.11 * n * ry),
                     (at(0, 1.0, -0.13), e3(0.17, 0.5, 0.17), 0.20 * n * ry),
                     (at(0.13, 0.98, -0.18), e3(0.11, 0.4, 0.10), 0.07 * n * ry),
                     (at(-0.13, 0.98, -0.18), e3(0.11, 0.4, 0.10), 0.07 * n * ry),
                     (at(0, 0.95, -0.46), e3(0.34, 0.4, 0.17), 0.055 * ry),
                     (at(0, 0.92, -0.66), e3(0.28, 0.4, 0.09), -0.03 * ry)])
    for p_ in me.polygons:
        p_.use_smooth = True
    me.materials.append(m)
    g = mo.vertex_groups.new(name="head")
    g.add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    _parts.append(mo)
    return mo


def fingers(bone, wrist, sd, k, m, claws=None):
    """Empat jari setengah menggenggam + ibu jari di ujung telapak `wrist` (tangan menggantung). k = skala tubuh (m)."""
    x, y0, z0 = wrist
    for q in range(4):
        y = y0 + (0.036 - 0.0185 * q) * k
        ln = (0.040, 0.046, 0.044, 0.036)[q] * k
        part("capsule", (x + sd * 0.006 * k, y, z0 - ln * 0.35), (0.0205 * k, 0.0205 * k, ln * 1.25), bone, m, rot=(0, sd * 12, 0), seg=6)
        part("capsule", (x - sd * 0.010 * k, y, z0 - ln * 0.95), (0.0185 * k, 0.0185 * k, ln), bone, m, rot=(0, sd * 58, 0), seg=6)
        if claws is not None:
            part("cone", (x - sd * 0.030 * k, y, z0 - ln * 1.32), (0.014 * k, 0.014 * k, 0.042 * k), bone, claws, rot=(0, sd * -130, 0), seg=5)
    part("capsule", (x - sd * 0.014 * k, y0 + 0.044 * k, z0 + 0.022 * k), (0.024 * k, 0.024 * k, 0.052 * k), bone, m, rot=(38, sd * 25, 0), seg=6)


def foot(bone, ankle, k, m, toes=True, claws=None, sd=1):
    """Telapak kaki menapak di z = 0 di bawah pergelangan `ankle` (x, y, 0), dengan jari kaki & cakar bila telanjang."""
    x, y, z = ankle
    part("sphere", (x + sd * 0.004 * k, y + 0.055 * k, z + 0.034 * k), (0.088 * k, 0.185 * k, 0.072 * k), bone, m, seg=14)
    if not toes:
        part("sphere", (x + sd * 0.006 * k, y + 0.1 * k, z + 0.03 * k), (0.092 * k, 0.12 * k, 0.062 * k), bone, m, seg=12)
        return
    for q in range(4):
        r = (0.036, 0.029, 0.027, 0.024)[q] * k
        tx = x + sd * (-0.030 + 0.0215 * q) * k
        part("sphere", (tx, y + (0.136 - 0.008 * q) * k, z + 0.018 * k), (r, r * 1.5, r), bone, m, seg=8)
        if claws is not None:
            part("cone", (tx, y + (0.166 - 0.008 * q) * k, z + 0.015 * k), (r * 0.6, r * 0.6, r * 1.5), bone, claws, rot=(-100, 0, 0), seg=5)


def humanoid(skin, h=1.0, girth=1.0, head=1.0, hunch=0.0, arm=1.0, leg=1.0, belly=0.0, tris=2200, legs_skin=None, shoes=None, muscle=0.7, claws=None, hero=0):
    """Tubuh manusia organik bergaya game modern: satu permukaan mulus (bahu, siku, pinggul, lutut, kaki),
    kepala berahang + telinga, tangan bulat dengan ibu jari. Menghadap +Y.
    Mengembalikan titik-titik penting (P) untuk aksesori & rig (kunci sama dengan versi lama)."""
    s = h
    g = girth
    hipZ = 0.48 * s * leg
    shZ = hipZ + 0.31 * s
    headZ = shZ + 0.1 * s + 0.1 * s * head
    hy = hunch * 0.12 * s
    sx = 0.13 * s * g + 0.01 * s
    hand = (sx + 0.035 * s, hy + 0.035 * s, hipZ - 0.04 * s * arm)
    elbow = (sx + 0.025 * s, hy - 0.01 * s, (shZ + hand[2]) * 0.5 + 0.02 * s)
    lx = 0.072 * s * g
    knee = (lx * 0.96, 0.012 * s, hipZ * 0.52)
    bl = 1.0 + belly
    # kerangka: indeks 0 = panggul (akar)
    N = [
        ((0, 0, hipZ + 0.02 * s), (0.125 * s * g, 0.095 * s * g)),                         # 0 panggul
        ((0, hy * 0.4, hipZ + 0.13 * s), (0.115 * s * g * bl, 0.088 * s * g * bl)),        # 1 perut
        ((0, hy, shZ - 0.075 * s), (0.138 * s * g, 0.092 * s * g)),                         # 2 dada
        ((0, hy, shZ - 0.012 * s), (0.11 * s * g, 0.075 * s * g)),                          # 3 pangkal bahu
        ((0, hy + 0.012 * s, shZ + 0.05 * s), (0.042 * s, 0.042 * s)),                       # 4 leher
        ((0, hy + 0.02 * s, shZ + 0.1 * s), (0.04 * s, 0.04 * s)),                           # 5 leher atas
    ]
    E = [(0, 1), (1, 2), (2, 3), (3, 4), (4, 5)]
    for sd in (1, -1):
        b = len(N)
        N += [
            ((sd * sx, hy, shZ - 0.018 * s), (0.05 * s * g, 0.05 * s * g)),                  # bahu
            ((sd * (sx + 0.012 * s), hy, shZ - 0.07 * s), (0.044 * s * g, 0.044 * s * g)),   # lengan atas
            ((sd * elbow[0], elbow[1], elbow[2]), (0.035 * s * g, 0.035 * s * g)),            # siku
            ((sd * (hand[0] - 0.004 * s), hand[1] - 0.004 * s, hand[2] + 0.05 * s), (0.027 * s * g, 0.025 * s * g)),  # pergelangan
            ((sd * hand[0], hand[1] + 0.004 * s, hand[2] + 0.005 * s), (0.036 * s * g, 0.03 * s * g)),        # telapak
            ((sd * hand[0], hand[1] + 0.008 * s, hand[2] - 0.018 * s), (0.034 * s * g, 0.026 * s * g)),       # buku jari
        ]
        E += [(3, b), (b, b + 1), (b + 1, b + 2), (b + 2, b + 3), (b + 3, b + 4), (b + 4, b + 5)]
        c = len(N)
        N += [
            ((sd * lx, 0, hipZ - 0.015 * s), (0.068 * s * g, 0.066 * s * g)),                 # pangkal paha
            ((sd * lx, 0.006 * s, hipZ * 0.76), (0.058 * s * g, 0.056 * s * g)),              # paha
            ((sd * knee[0], knee[1], knee[2]), (0.045 * s * g, 0.046 * s * g)),               # lutut
            ((sd * lx * 0.95, -0.004 * s, hipZ * 0.3), (0.042 * s * g, 0.042 * s * g)),        # betis
            ((sd * lx * 0.94, -0.006 * s, 0.065 * s), (0.032 * s * g, 0.032 * s * g)),        # pergelangan kaki
            ((sd * lx * 0.98, 0.03 * s, 0.038 * s), (0.044 * s * g, 0.036 * s)),              # telapak
            ((sd * lx * 1.04, 0.118 * s, 0.03 * s), (0.044 * s * g, 0.029 * s)),              # ujung kaki
        ]
        E += [(0, c), (c, c + 1), (c + 1, c + 2), (c + 2, c + 3), (c + 3, c + 4), (c + 4, c + 5), (c + 5, c + 6)]
    body = _skin_body(N, E, "badan", subdiv=2, tris=tris)
    if muscle > 0:
        k = muscle * s * g
        fy_ = hy + 0.09 * s * g
        bumps = [((0, fy_, shZ - 0.075 * s), (0.016 * s * g, 0.08 * s, 0.06 * s), -0.010 * k),                 # alur dada
                 ((0, hy * 0.5 + 0.09 * s * g, hipZ + 0.12 * s), (0.012 * s * g, 0.08 * s, 0.08 * s), -0.007 * k),   # alur perut
                 ((0, hy - 0.09 * s * g, shZ - 0.1 * s), (0.016 * s * g, 0.08 * s, 0.13 * s), -0.010 * k)]     # alur punggung
        for sd in (1, -1):
            bumps += [
                ((sd * 0.062 * s * g, fy_, shZ - 0.07 * s), (0.055 * s * g, 0.07 * s, 0.042 * s), 0.020 * k),          # dada
                ((sd * (sx + 0.03 * s), hy, shZ - 0.035 * s), (0.045 * s * g, 0.06 * s, 0.05 * s), 0.013 * k),         # bahu
                ((sd * (sx + 0.018 * s), hy + 0.04 * s, (shZ + elbow[2]) * 0.5), (0.05 * s, 0.05 * s, 0.045 * s), 0.011 * k),   # bisep
                ((sd * (elbow[0] + 0.01 * s), elbow[1], elbow[2] - 0.045 * s), (0.05 * s, 0.05 * s, 0.035 * s), 0.009 * k),      # lengan bawah
                ((sd * 0.075 * s * g, hy - 0.07 * s * g, shZ - 0.06 * s), (0.055 * s * g, 0.06 * s, 0.06 * s), 0.013 * k),       # belikat
                ((sd * lx * 1.1, 0.05 * s, hipZ * 0.76), (0.05 * s, 0.05 * s, 0.075 * s), 0.011 * k),                  # paha
                ((sd * lx, -0.045 * s, hipZ * 0.34), (0.045 * s, 0.045 * s, 0.055 * s), 0.013 * k),                    # betis
            ]
            if belly < 0.2:
                bumps += [((sd * 0.032 * s * g, hy * 0.5 + 0.09 * s * g, hipZ + z_ * s), (0.024 * s * g, 0.07 * s, 0.016 * s), 0.009 * k) for z_ in (0.075, 0.12, 0.165)]
        _sculpt(body, bumps)
    # material: kulit; celana dari pinggul ke bawah bila legs_skin; alas kaki
    me = body.data
    me.materials.append(skin)
    mats = [skin]
    if legs_skin is not None and legs_skin is not skin:
        me.materials.append(legs_skin); mats.append(legs_skin)
    if shoes is not None:
        me.materials.append(shoes); mats.append(shoes)
    for p_ in me.polygons:
        c_ = p_.center
        if shoes is not None and c_.z < 0.075 * s and abs(c_.x) > 0.02 * s:
            p_.material_index = mats.index(shoes)
        elif legs_skin is not None and legs_skin is not skin and c_.z < hipZ + 0.06 * s and abs(c_.x) < sx + 0.004 * s:
            p_.material_index = mats.index(legs_skin)
    segs = {
        "hips": (Vector((0, 0, hipZ - 0.04 * s)), Vector((0, 0, hipZ + 0.07 * s))),
        "spine": (Vector((0, hy * 0.4, hipZ + 0.09 * s)), Vector((0, hy, shZ))),
        "head": (Vector((0, hy + 0.012 * s, shZ + 0.06 * s)), Vector((0, hy + 0.02 * s, shZ + 0.14 * s))),
    }
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        segs["arm" + sfx] = (Vector((sd * (sx - 0.02 * s), hy, shZ - 0.02 * s)), Vector((sd * elbow[0], elbow[1], elbow[2])))
        segs["forearm" + sfx] = (Vector((sd * elbow[0], elbow[1], elbow[2])), Vector((sd * hand[0], hand[1], hand[2] - 0.04 * s)))
        segs["leg" + sfx] = (Vector((sd * lx, 0, hipZ)), Vector((sd * knee[0], knee[1], knee[2])))
        segs["shin" + sfx] = (Vector((sd * knee[0], knee[1], knee[2])), Vector((sd * lx * 0.94, 0.1 * s, 0.03 * s)))
    _weights_by_bones(body, segs, dict(hips=0.125 * s * g * (1 + 0.6 * belly), spine=0.12 * s * g * (1 + 0.6 * belly), head=0.05 * s,
                                       arm=0.05 * s * g, forearm=0.036 * s * g, leg=0.064 * s * g, shin=0.044 * s * g))
    _parts.append(body)
    # kepala
    hr = 0.1 * s * head
    headobj = _head_mesh((0, hy + 0.03 * s, headZ), 0.096 * s * head, 0.106 * s * head, 0.118 * s * head, skin, hero=hero)
    mirror("sphere", (0.094 * s * head, hy + 0.02 * s, headZ - 0.005 * s), (0.03 * s, 0.045 * s, 0.05 * s), "head", skin, sided=False, seg=10)  # telinga
    fk = s * (0.85 + 0.15 * g)
    for sd, sfx in ((1, ".R"), (-1, ".L")):
        fingers("forearm" + sfx, (sd * hand[0], hand[1], hand[2] - 0.026 * s), sd, fk, skin, claws)
        foot("shin" + sfx, (sd * lx * 0.98, 0.0, 0.0), fk, shoes or skin, toes=shoes is None, claws=claws, sd=sd)
    P = dict(s=s, hipZ=hipZ, shZ=shZ, headZ=headZ, hy=hy, sx=sx,
             face=(0, hy + 0.03 * s + 0.105 * s * head, headZ), headR=hr, hand=hand, legx=lx,
             elbow=elbow, knee=knee, body=body, headobj=headobj)
    return P


def shell(src, pred, m, inflate, name="pakaian", cuts=()):
    """Pakaian/rambut yang menempel pas di tubuh: salinan permukaan `src` (badan/kepala) pada bagian yang
    memenuhi pred(pusat_wajah, tulang_dominan) lalu digembungkan `inflate` keluar. Bobot tulang ikut tersalin.
    cuts: bidang potong [(titik, normal)] agar tepi kain (ujung lengan, pinggang) rapi lurus, tidak bergerigi."""
    me = src.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for g_ in src.vertex_groups:
        if g_.name not in ob.vertex_groups:
            ob.vertex_groups.new(name=g_.name)
    gname = {g_.index: g_.name for g_ in ob.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(me)
    for co, no in cuts:
        geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=Vector(co), plane_no=Vector(no))
    dl = bm.verts.layers.deform.active
    bm.faces.ensure_lookup_table()
    kill = []
    for f in bm.faces:
        acc = {}
        if dl is not None:
            for v in f.verts:
                for gi, w in v[dl].items():
                    acc[gi] = acc.get(gi, 0.0) + w
        b = gname.get(max(acc, key=acc.get)) if acc else ""
        if not pred(f.calc_center_median(), b):
            kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * inflate
    # tepi kain sedikit menebal ke dalam agar tidak tampak setipis kertas
    edge = [e for e in bm.edges if e.is_boundary]
    if edge:
        ext = bmesh.ops.extrude_edge_only(bm, edges=edge)
        for v in [g for g in ext["geom"] if isinstance(g, bmesh.types.BMVert)]:
            v.co -= v.normal * inflate * 1.6
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    me.materials.append(m)
    for p_ in me.polygons:
        p_.use_smooth = True
        p_.material_index = 0
    _parts.append(ob)
    return ob


def lathe(center, profile, bone, m, folds=0, amp=0.0, seg=24, ry=1.0, name="kain", full=False, solid=0.012):
    """Permukaan putar halus (rok, kain, sorban): profile = [(jari-jari, z), ...] dari atas ke bawah.
    folds/amp: lipatan kain bergelombang yang makin dalam ke bawah. ry: rasio kedalaman (elips)."""
    bm = bmesh.new()
    rings = []
    n = len(profile)
    for i, (r, z) in enumerate(profile):
        ring_ = []
        depth = 1.0 if full else i / max(1, n - 1)
        for k in range(seg):
            a = 2 * math.pi * k / seg
            rr = r * (1.0 + amp * depth * math.sin(folds * a)) if folds else r
            ring_.append(bm.verts.new((center[0] + math.cos(a) * rr, center[1] + math.sin(a) * rr * ry, z)))
        rings.append(ring_)
    for i in range(n - 1):
        for k in range(seg):
            a, b = rings[i][k], rings[i][(k + 1) % seg]
            c, d = rings[i + 1][(k + 1) % seg], rings[i + 1][k]
            bm.faces.new((a, d, c, b))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    sol = ob.modifiers.new("tebal", 'SOLIDIFY')
    sol.thickness = solid
    dg = bpy.context.evaluated_depsgraph_get()
    me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob)
    ob = bpy.data.objects.new(name, me2)
    bpy.context.scene.collection.objects.link(ob)
    for p_ in me2.polygons:
        p_.use_smooth = True
    me2.materials.append(m)
    g_ = ob.vertex_groups.new(name=bone)
    g_.add(list(range(len(me2.vertices))), 1.0, 'REPLACE')
    _parts.append(ob)
    return ob


def band(src, z0, z1, m, inflate, pred=None, name="garis_energi"):
    """Garis energi melingkar mengikuti permukaan tubuh/pakaian antara ketinggian z0..z1 (tepi rapi)."""
    return shell(src, lambda c, b: z0 < c.z < z1 and (pred is None or pred(c, b)), m, inflate, name=name,
                 cuts=[((0, 0, z0), (0, 0, 1)), ((0, 0, z1), (0, 0, 1))])


def surface_y(ob, x, z, y0=1.0):
    """Titik depan permukaan objek pada (x, z): tembakkan sinar dari depan (+Y) ke belakang."""
    ok, loc, nor, _ = ob.ray_cast(Vector((x, y0, z)), Vector((0, -1, 0)))
    return (loc.y, nor) if ok else (None, None)


def kawung(center, size, bone, m, depth=0.006):
    """Lambang kawung (empat kelopak + titik tengah) menghadap +Y — motif batik tertua, dipakai sebagai segel pusaka."""
    x, y, z = center
    for a in (45, 135, 225, 315):
        r = math.radians(a)
        part("sphere", (x + math.cos(r) * size * 0.42, y, z + math.sin(r) * size * 0.42), (size * 0.5, depth, size * 0.28),
             bone, m, rot=(0, -a, 0), seg=10)
    part("sphere", (x, y + depth * 0.3, z), (size * 0.16, depth, size * 0.16), bone, m, seg=8)


def veins(mesh, hex_, scale=5.0, width=0.02, cover=0.45, strength=1.0):
    """Urat energi di kulit makhluk. Tidak mengubah mesh: hanya menitipkan setelan untuk bake(), yang melukisnya sebagai
    garis kontur noise yang halus pada bahan terluas tubuh. Porsi cahaya disimpan di alfa tekstur (lihat bake)."""
    mesh["vein"] = [_lin(int(hex_.lstrip("#")[i:i + 2], 16) / 255.0) for i in (0, 2, 4)]
    mesh["vein_set"] = [scale, width, cover, strength]


def humanoid_rig(mesh, P, extra=()):
    """Rig dengan siku & lutut (arm/forearm, leg/shin). Aksesori lama yang diikat ke 'arm.R'/'leg.R'
    otomatis dipindah ke ruas bawah bila letaknya melewati siku/lutut (senjata di tangan ikut lengan bawah)."""
    s = P["s"]
    el, kn, hd = P["elbow"], P["knee"], P["hand"]
    bones = [
        ("root", (0, 0, 0), (0, 0, 0.1 * s), None),
        ("hips", (0, 0, P["hipZ"] - 0.05 * s), (0, 0, P["hipZ"] + 0.08 * s), "root"),
        ("spine", (0, 0, P["hipZ"] + 0.08 * s), (0, P["hy"], P["shZ"]), "hips"),
        ("head", (0, P["hy"], P["shZ"]), (0, P["hy"] + 0.03 * s, P["headZ"] + 0.12 * s), "spine"),
        ("arm.R", (P["sx"], P["hy"], P["shZ"] - 0.02 * s), el, "spine"),
        ("forearm.R", el, hd, "arm.R"),
        ("leg.R", (P["legx"], 0, P["hipZ"]), kn, "hips"),
        ("shin.R", kn, (P["legx"], 0, 0.03 * s), "leg.R"),
    ] + list(extra)
    # pindahkan bobot aksesori ruas atas -> ruas bawah menurut posisi
    vg = mesh.vertex_groups
    for sfx, sd in ((".R", 1), (".L", -1)):
        pairs = (("arm" + sfx, "forearm" + sfx, Vector((sd * P["sx"], P["hy"], P["shZ"])), Vector((sd * el[0], el[1], el[2])), Vector((sd * hd[0], hd[1], hd[2]))),
                 ("leg" + sfx, "shin" + sfx, Vector((sd * P["legx"], 0, P["hipZ"])), Vector((sd * kn[0], kn[1], kn[2])), Vector((sd * P["legx"], 0.1 * s, 0.0))))
        for up, low, a, mid, b in pairs:
            if up not in vg:
                continue
            gu = vg[up]
            gl = vg.get(low) or vg.new(name=low)
            move = []
            for v in mesh.data.vertices:
                ws = {mesh.vertex_groups[x.group].name: x.weight for x in v.groups}
                if len(ws) != 1 or up not in ws:
                    continue
                d1, _ = _seg_dist(v.co, a, mid)
                d2, _ = _seg_dist(v.co, mid, b)
                if d2 < d1:
                    move.append(v.index)
            if move:
                gu.remove(move)
                gl.add(move, 1.0, 'REPLACE')
    return rig(bones, mesh)


def _bend(amount, frames, phase=0.0, n=9, base=0.0):
    """Tekuk satu arah (siku/lutut): sumbu X dunia, hanya separuh siklus positif."""
    out = []
    for i in range(n):
        t = i / (n - 1)
        out.append((round(frames * t), (base + amount * max(0.0, math.sin(2 * math.pi * t + phase)), 0, 0), None))
    return out


def humanoid_anims(R, P, attack="melee", gait="walk", extra=None):
    """Animasi standar: walk, attack (melee/cast/bow/smash), die, idle, skill. extra: {klip: {tulang: kunci}}
    untuk menimpa/menambah kunci tulang (mis. rambut, ekor, senjata)."""
    s = P["s"]
    ex = extra or {}
    heavy = gait == "heavy"
    F = 30 if heavy else 24
    A = 18 if heavy else 26
    lean = {"walk": -6, "heavy": -10, "sneak": -20, "float": -8}.get(gait, -6)
    bob = 0.02 * s if gait != "float" else 0.04 * s
    walk = {
        "leg.R": sway(A, frames=F), "leg.L": sway(A, frames=F, phase=PI),
        "arm.R": sway(A * 0.8, frames=F, phase=PI), "arm.L": sway(A * 0.8, frames=F),
        "root": [(0, (0, 0, 0), (0, 0, 0)), (F // 4, (0, 0, 0), (0, 0, bob)), (F // 2, (0, 0, 0), (0, 0, 0)), (3 * F // 4, (0, 0, 0), (0, 0, bob)), (F, (0, 0, 0), (0, 0, 0))],
        "hips": sway(5, frames=F, axis=2), "spine": sway(5, frames=F, axis=2, phase=PI, base=(lean, 0, 0)),
        "head": sway(3, n=9, frames=F, base=(-lean * 0.5, 0, 0)),
    }
    if gait == "float":
        walk["leg.R"] = sway(6, frames=F, base=(-10, 0, 0))
        walk["leg.L"] = sway(6, frames=F, phase=PI, base=(-14, 0, 0))
    if "shin.R" in R.pose.bones:
        walk.setdefault("shin.R", _bend(-38 if not heavy else -28, F, phase=PI * 0.5))
        walk.setdefault("shin.L", _bend(-38 if not heavy else -28, F, phase=PI * 1.5))
        walk.setdefault("forearm.R", sway(10, frames=F, phase=PI, base=(22, 0, 0)))
        walk.setdefault("forearm.L", sway(10, frames=F, base=(22, 0, 0)))
    walk.update(ex.get("walk", {}))
    anim(R, "walk", F, walk)
    if attack == "cast":
        atk = {
            "arm.R": [(0, (0, 0, 0), None), (6, (60, 0, 25), None), (10, (95, 0, -5), None), (18, (0, 0, 0), None)],
            "arm.L": [(0, (0, 0, 0), None), (6, (60, 0, -25), None), (10, (95, 0, 5), None), (18, (0, 0, 0), None)],
            "spine": [(0, (lean, 0, 0), None), (6, (12, 0, 0), None), (10, (-12, 0, 0), None), (18, (lean, 0, 0), None)],
            "head": [(0, (0, 0, 0), None), (6, (-12, 0, 0), None), (18, (0, 0, 0), None)],
        }
        AF = 18
    elif attack == "bow":
        atk = {
            "arm.L": [(0, (0, 0, 0), None), (5, (88, 0, -12), None), (12, (88, 0, -12), None), (18, (0, 0, 0), None)],
            "arm.R": [(0, (0, 0, 0), None), (5, (85, 0, 30), None), (10, (80, 0, 55), None), (12, (85, 0, 20), None), (18, (0, 0, 0), None)],
            "spine": [(0, (0, 0, 0), None), (5, (0, 0, 25), None), (12, (0, 0, 25), None), (18, (0, 0, 0), None)],
        }
        AF = 18
    elif attack == "smash":
        atk = {
            "arm.R": [(0, (0, 0, 0), None), (6, (145, 0, -15), None), (9, (172, 0, -15), None), (11, (15, 0, 0), None), (14, (6, 0, 0), None), (20, (0, 0, 0), None)],
            "arm.L": [(0, (0, 0, 0), None), (6, (145, 0, 15), None), (9, (172, 0, 15), None), (11, (15, 0, 0), None), (14, (6, 0, 0), None), (20, (0, 0, 0), None)],
            "spine": [(0, (lean, 0, 0), None), (6, (13, 0, 0), None), (9, (19, 0, 0), None), (11, (-28, 0, 0), None), (14, (-32, 0, 0), None), (20, (lean, 0, 0), None)],
            "root": [(0, (0, 0, 0), (0, 0, 0)), (11, (0, 0, 0), (0, 0, -0.03 * s)), (20, (0, 0, 0), (0, 0, 0))],
        }
        AF = 20
    else:  # melee: tebasan tangan kanan
        atk = {
            "arm.R": [(0, (0, 0, 0), None), (5, (142, 0, 25), None), (7, (158, 0, 30), None), (9, (22, 0, -38), None), (11, (10, 0, -44), None), (16, (0, 0, 0), None)],
            "arm.L": [(0, (0, 0, 0), None), (6, (30, 0, -20), None), (9, (-10, 0, 0), None), (16, (0, 0, 0), None)],
            "spine": [(0, (lean, 0, 0), None), (5, (9, 0, 20), None), (7, (11, 0, 25), None), (9, (-15, 0, -24), None), (11, (-18, 0, -30), None), (16, (lean, 0, 0), None)],
            "leg.R": [(0, (0, 0, 0), None), (9, (25, 0, 0), None), (16, (0, 0, 0), None)],
            "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, -0.045 * s, -0.02 * s)), (9, (0, 0, 0), (0, 0.10 * s, -0.01 * s)), (12, (0, 0, 0), (0, 0.10 * s, -0.015 * s)), (16, (0, 0, 0), (0, 0, 0))],
        }
        AF = 16
    if "forearm.R" in R.pose.bones:
        if attack == "melee":   # siku: tarik lalu ayun lurus
            atk.setdefault("forearm.R", [(0, (15, 0, 0), None), (6, (70, 0, 0), None), (9, (0, 0, 0), None), (AF, (15, 0, 0), None)])
            atk.setdefault("forearm.L", [(0, (15, 0, 0), None), (6, (40, 0, 0), None), (AF, (15, 0, 0), None)])
        elif attack == "bow":   # tangan kanan menarik tali
            atk.setdefault("forearm.R", [(0, (15, 0, 0), None), (5, (20, 0, 0), None), (10, (95, 0, 0), None), (12, (20, 0, 0), None), (AF, (15, 0, 0), None)])
        elif attack == "smash":
            atk.setdefault("forearm.R", [(0, (15, 0, 0), None), (8, (60, 0, 0), None), (11, (0, 0, 0), None), (AF, (15, 0, 0), None)])
            atk.setdefault("forearm.L", [(0, (15, 0, 0), None), (8, (60, 0, 0), None), (11, (0, 0, 0), None), (AF, (15, 0, 0), None)])
        else:                   # cast: dorong telapak ke depan
            atk.setdefault("forearm.R", [(0, (15, 0, 0), None), (6, (50, 0, 0), None), (10, (5, 0, 0), None), (AF, (15, 0, 0), None)])
            atk.setdefault("forearm.L", [(0, (15, 0, 0), None), (6, (50, 0, 0), None), (10, (5, 0, 0), None), (AF, (15, 0, 0), None)])
        atk.setdefault("shin.R", [(0, (0, 0, 0), None), (int(AF * 0.55), (-18, 0, 0), None), (AF, (0, 0, 0), None)])
    atk.update(ex.get("attack", {}))
    anim(R, "attack", AF, atk, loop=False)
    die = {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (5, (-8, 0, 0), (0, 0, 0.03 * s)), (15, (84, 0, 8), (0, -0.04 * s, 0.03 * s)), (19, (92, 0, 8), (0, -0.05 * s, 0.0)), (24, (88, 0, 8), (0, -0.05 * s, 0.02 * s))],
        "arm.R": [(0, (0, 0, 0), None), (10, (-50, 0, 45), None), (24, (-30, 0, 75), None)],
        "arm.L": [(0, (0, 0, 0), None), (10, (-50, 0, -45), None), (24, (-30, 0, -75), None)],
        "leg.R": [(0, (0, 0, 0), None), (14, (35, 0, 0), None), (24, (20, 0, 0), None)],
        "head": [(0, (0, 0, 0), None), (24, (-10, 0, 25), None)],
    }
    if "shin.R" in R.pose.bones:
        die.setdefault("shin.R", [(0, (0, 0, 0), None), (8, (-55, 0, 0), None), (24, (-20, 0, 0), None)])
        die.setdefault("shin.L", [(0, (0, 0, 0), None), (10, (-40, 0, 0), None), (24, (-10, 0, 0), None)])
        die.setdefault("forearm.R", [(0, (15, 0, 0), None), (10, (50, 0, 0), None), (24, (20, 0, 0), None)])
        die.setdefault("forearm.L", [(0, (15, 0, 0), None), (10, (50, 0, 0), None), (24, (20, 0, 0), None)])
    die.update(ex.get("die", {}))
    anim(R, "die", 24, die, loop=False)
    idle = {
        "spine": sway(2.5, n=9, frames=40, base=(lean * 0.5, 0, 0)),
        "head": [(0, (0, 0, 0), None), (12, (0, 0, 18), None), (18, (0, 0, 18), None), (30, (0, 0, -12), None), (40, (0, 0, 0), None)],
        "arm.R": sway(4, n=9, frames=40, base=(6, 0, 0)), "arm.L": sway(4, n=9, frames=40, phase=PI, base=(6, 0, 0)),
    }
    if "forearm.R" in R.pose.bones:   # siku sedikit menekuk & napas di dada
        idle.setdefault("forearm.R", sway(5, n=9, frames=40, base=(18, 0, 0)))
        idle.setdefault("forearm.L", sway(5, n=9, frames=40, phase=PI, base=(18, 0, 0)))
        idle.setdefault("shin.R", [(0, (-4, 0, 0), None), (40, (-4, 0, 0), None)])
        idle.setdefault("shin.L", [(0, (-4, 0, 0), None), (40, (-4, 0, 0), None)])
    idle.update(ex.get("idle", {}))
    anim(R, "idle", 40, idle)
    skill = {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, -0.04 * s)), (11, (0, 0, 0), (0, 0, 0.14 * s)), (16, (0, 0, 0), (0, 0, 0)), (22, (0, 0, 0), (0, 0, 0))],
        "arm.R": [(0, (0, 0, 0), None), (8, (170, 0, -20), None), (14, (60, 0, 40), None), (22, (0, 0, 0), None)],
        "arm.L": [(0, (0, 0, 0), None), (8, (170, 0, 20), None), (14, (60, 0, -40), None), (22, (0, 0, 0), None)],
        "spine": [(0, (0, 0, 0), None), (8, (14, 0, 0), None), (14, (-16, 0, 0), None), (22, (0, 0, 0), None)],
        "leg.R": [(0, (0, 0, 0), None), (11, (30, 0, 0), None), (22, (0, 0, 0), None)],
        "leg.L": [(0, (0, 0, 0), None), (11, (-15, 0, 0), None), (22, (0, 0, 0), None)],
    }
    if "shin.R" in R.pose.bones:   # jongkok lalu melompat
        skill.setdefault("shin.R", [(0, (0, 0, 0), None), (6, (-45, 0, 0), None), (11, (0, 0, 0), None), (16, (-30, 0, 0), None), (22, (0, 0, 0), None)])
        skill.setdefault("shin.L", [(0, (0, 0, 0), None), (6, (-45, 0, 0), None), (11, (0, 0, 0), None), (16, (-30, 0, 0), None), (22, (0, 0, 0), None)])
        skill.setdefault("forearm.R", [(0, (15, 0, 0), None), (8, (10, 0, 0), None), (14, (40, 0, 0), None), (22, (15, 0, 0), None)])
        skill.setdefault("forearm.L", [(0, (15, 0, 0), None), (8, (10, 0, 0), None), (14, (40, 0, 0), None), (22, (15, 0, 0), None)])
    skill.update(ex.get("skill", {}))
    anim(R, "skill", 22, skill, loop=False)
    if ex.get("win") is not None:
        win = {   # pose menang: ancang rendah, acungkan tangan kanan, lompat kecil, lalu tahan dengan napas
            "root": [(0, (0, 0, 0), (0, 0, 0)), (6, (0, 0, 0), (0, 0, -0.05 * s)), (11, (0, 0, 0), (0, 0, 0.12 * s)), (16, (0, 0, 0), (0, 0, -0.02 * s)), (20, (0, 0, 0), (0, 0, 0)), (44, (0, 0, 0), (0, 0, 0))],
            "spine": [(0, (0, 0, 0), None), (6, (-14, 0, -10), None), (11, (10, 0, 12), None), (20, (7, 0, 8), None), (32, (9, 0, 8), None), (44, (7, 0, 8), None)],
            "head": [(0, (0, 0, 0), None), (6, (-10, 0, 0), None), (12, (12, 0, 0), None), (44, (8, 0, -6), None)],
            "arm.R": [(0, (0, 0, 0), None), (6, (-25, 0, 10), None), (11, (162, 20, 0), None), (20, (152, 24, 0), None), (32, (156, 24, 0), None), (44, (152, 24, 0), None)],
            "forearm.R": [(0, (15, 0, 0), None), (6, (80, 0, 0), None), (11, (4, 0, 0), None), (44, (8, 0, 0), None)],
            "arm.L": [(0, (0, 0, 0), None), (6, (20, 0, 0), None), (12, (-18, 38, 0), None), (44, (-14, 34, 0), None)],
            "forearm.L": [(0, (15, 0, 0), None), (12, (60, 0, -50), None), (44, (58, 0, -50), None)],
            "leg.R": [(0, (0, 0, 0), None), (6, (20, 0, 0), None), (11, (-12, 0, 0), None), (18, (0, 8, 0), None), (44, (0, 8, 0), None)],
            "leg.L": [(0, (0, 0, 0), None), (6, (20, 0, 0), None), (11, (28, 0, 0), None), (18, (6, -8, 0), None), (44, (6, -8, 0), None)],
            "shin.R": [(0, (0, 0, 0), None), (6, (-42, 0, 0), None), (11, (-10, 0, 0), None), (20, (0, 0, 0), None), (44, (0, 0, 0), None)],
            "shin.L": [(0, (0, 0, 0), None), (6, (-42, 0, 0), None), (11, (-50, 0, 0), None), (20, (-4, 0, 0), None), (44, (-4, 0, 0), None)],
        }
        win.update(ex["win"])
        anim(R, "win", 44, win, loop=False)
    if ex.get("roar") is not None:
        roar = {   # raungan boss: menghimpun tenaga, busungkan dada & rentangkan lengan, getar, mengendur
            "root": [(0, (0, 0, 0), (0, 0, 0)), (9, (0, 0, 0), (0, -0.03 * s, -0.05 * s)), (15, (0, 0, 0), (0, 0.05 * s, 0.03 * s)), (30, (0, 0, 0), (0, 0.05 * s, 0.02 * s)), (40, (0, 0, 0), (0, 0, 0))],
            "spine": [(0, (lean, 0, 0), None), (9, (-28, 0, 0), None), (15, (20, 0, 0), None)] + [(17 + 2 * k, (18 + (3 if k % 2 else -1), 0, 2 if k % 2 else -2), None) for k in range(7)] + [(40, (lean, 0, 0), None)],
            "head": [(0, (0, 0, 0), None), (9, (-22, 0, 0), None), (15, (28, 0, 0), None)] + [(17 + 2 * k, (26, 0, 5 if k % 2 else -5), None) for k in range(7)] + [(40, (0, 0, 0), None)],
            "arm.R": [(0, (0, 0, 0), None), (9, (45, 0, -30), None), (15, (30, -62, 0), None), (30, (34, -66, 0), None), (40, (0, 0, 0), None)],
            "arm.L": [(0, (0, 0, 0), None), (9, (45, 0, 30), None), (15, (30, 62, 0), None), (30, (34, 66, 0), None), (40, (0, 0, 0), None)],
            "forearm.R": [(0, (15, 0, 0), None), (9, (95, 0, 0), None), (15, (35, 0, 0), None), (30, (45, 0, 0), None), (40, (15, 0, 0), None)],
            "forearm.L": [(0, (15, 0, 0), None), (9, (95, 0, 0), None), (15, (35, 0, 0), None), (30, (45, 0, 0), None), (40, (15, 0, 0), None)],
            "shin.R": [(0, (0, 0, 0), None), (9, (-30, 0, 0), None), (15, (-8, 0, 0), None), (40, (0, 0, 0), None)],
            "shin.L": [(0, (0, 0, 0), None), (9, (-30, 0, 0), None), (15, (-8, 0, 0), None), (40, (0, 0, 0), None)],
        }
        roar.update(ex["roar"])
        anim(R, "roar", 40, roar, loop=False)


def tube(points, radius, bone, m, res=6, taper=None, name="tabung"):
    """Tabung halus mengikuti titik-titik (busur, cambuk, tanduk melengkung). taper: (r_awal, r_akhir) relatif."""
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.bevel_depth = radius
    cu.bevel_resolution = 2
    cu.resolution_u = res
    cu.use_fill_caps = True
    sp = cu.splines.new('NURBS')
    sp.points.add(len(points) - 1)
    for i, pt in enumerate(points):
        w = 1.0
        if taper:
            t = i / max(1, len(points) - 1)
            w = taper[0] + (taper[1] - taper[0]) * t
        sp.points[i].co = (pt[0], pt[1], pt[2], 1.0)
        sp.points[i].radius = w
    sp.use_endpoint_u = True
    sp.order_u = min(4, len(points))
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob)
    mo = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(mo)
    me.materials.clear()
    me.materials.append(m)
    for p_ in me.polygons:
        p_.use_smooth = True
    g_ = mo.vertex_groups.new(name=bone)
    g_.add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    _parts.append(mo)
    return mo


def face(P, eye, white=None, mouth=None, fang=None, brow=None, es=1.0, spread=1.0, lift=0.0, bone="head", hero=False):
    """Wajah bergaya game modern. Dengan `white`: mata besar ekspresif (putih mata, iris berwarna `eye`,
    pupil, kilau cahaya, kelopak atas tebal). Tanpa `white`: mata menyala ala makhluk gaib."""
    s, hr = P["s"], P["headR"]
    fx, fy, fz = P["face"]
    ex, ez = 0.4 * hr * spread, fz + 0.1 * hr + lift * hr
    if white and not hero:   # makhluk: putih mata dengan iris kecil menyala, tatapan tajam
        ew, eh = 0.32 * hr * es, 0.3 * hr * es
        mirror("sphere", (ex, fy - 0.1 * hr, ez), (ew, 0.2 * hr, eh), bone, white, rot=(0, 0, -12), sided=False, seg=12)
        mirror("sphere", (ex * 0.98, fy - 0.0 * hr, ez), (ew * 0.42, 0.07 * hr, eh * 0.5), bone, eye, sided=False, seg=10)
        mirror("sphere", (ex, fy - 0.05 * hr, ez + eh * 0.55), (ew * 1.15, 0.13 * hr, 0.09 * hr), bone, mat("#14100e", rough=0.4), rot=(0, 0, -16), sided=False, seg=8)
    elif white:
        ink = mat("#14100e", rough=0.4)
        shine = mat("#ffffff", glow=1.0, rough=0.2)
        ew, eh = 0.36 * hr * es, 0.44 * hr * es
        mirror("sphere", (ex, fy - 0.1 * hr, ez), (ew, 0.22 * hr, eh), bone, white, sided=False, seg=14)                       # putih mata
        mirror("sphere", (ex * 0.98, fy + 0.0 * hr, ez - 0.02 * hr), (ew * 0.72, 0.08 * hr, eh * 0.72), bone, eye, sided=False, seg=12)   # iris
        mirror("sphere", (ex * 0.98, fy + 0.03 * hr, ez - 0.02 * hr), (ew * 0.36, 0.05 * hr, eh * 0.38), bone, ink, sided=False, seg=10)  # pupil
        mirror("sphere", (ex * 0.9 + 0.06 * hr, fy + 0.05 * hr, ez + 0.12 * hr * es), (0.09 * hr * es, 0.03 * hr, 0.09 * hr * es), bone, shine, sided=False, seg=6)  # kilau
        mirror("sphere", (ex, fy - 0.06 * hr, ez + eh * 0.42), (ew * 1.12, 0.14 * hr, 0.1 * hr), bone, ink, rot=(0, 0, -6), sided=False, seg=10)   # kelopak atas
    else:
        mirror("sphere", (ex, fy - 0.02 * hr, ez), (0.24 * hr * es, 0.14 * hr, 0.2 * hr * es), bone, eye, sided=False, seg=10)
    if brow:
        mirror("sphere", (ex * 1.02, fy - 0.05 * hr, ez + 0.36 * hr * es), (0.36 * hr, 0.07 * hr, 0.055 * hr), bone, brow, rot=(0, 0, -8), sided=False, seg=8)
    if mouth:
        part("sphere", (0, fy - 0.1 * hr, fz - 0.42 * hr), (0.55 * hr, 0.15 * hr, 0.16 * hr), bone, mouth, seg=10)
    if fang:
        mirror("cone", (0.18 * hr, fy - 0.05 * hr, fz - 0.5 * hr), (0.1 * hr, 0.1 * hr, 0.3 * hr), bone, fang, rot=(180, 0, 0), sided=False, seg=6)


# ================================================================ MODEL STATIS (menara, props, landmark, efek)
def face_hero(P, iris, white, hair, lip, skin, fem=False, stern=0.5):
    """Wajah manusia: mata berbentuk almon yang duduk di rongganya, garis bulu mata, alis meruncing, dan bibir.
    Semua titik ditempelkan ke permukaan kepala (surface_y), jadi tidak ada bagian yang melotot keluar."""
    s, hr, ho = P["s"], P["headR"], P["headobj"]
    fz = P["face"][2]
    ink = mat("#120d0b", rough=0.45)
    shine = mat("#ffffff", glow=0.8, rough=0.2)

    def Y(x, z, off=0.0):
        y, _ = surface_y(ho, x, z)
        return (P["face"][1] if y is None else y) + off * hr

    ew, eh = (0.235, 0.165) if fem else (0.225, 0.135)      # setengah lebar/tinggi mata (x headR)
    ex, ez = 0.40 * hr, fz + 0.10 * hr
    for sd in (1, -1):
        cx = sd * ex
        y0 = Y(cx, ez)
        yaw = -sd * 16
        part("sphere", (cx, y0 - 0.075 * hr, ez), (2 * ew * hr, 0.30 * hr, 2 * eh * hr), "head", white, rot=(0, 0, yaw), seg=14)
        yf = y0 + 0.065 * hr
        part("sphere", (cx * 0.98, yf, ez + 0.005 * hr), (0.235 * hr, 0.05 * hr, 0.27 * hr), "head", iris, rot=(0, 0, yaw), seg=14)
        part("sphere", (cx * 0.98, yf + 0.016 * hr, ez + 0.005 * hr), (0.12 * hr, 0.04 * hr, 0.14 * hr), "head", ink, rot=(0, 0, yaw), seg=10)
        part("sphere", (cx * 0.98 + 0.045 * hr, yf + 0.032 * hr, ez + 0.06 * hr), (0.05 * hr, 0.02 * hr, 0.05 * hr), "head", shine, seg=6)
        lid, low, brow = [], [], []
        for k in range(7):
            t = k / 6 * 2 - 1                      # -1 = pangkal (dekat hidung), +1 = ekor mata
            x = cx + sd * t * ew * 1.08 * hr
            tail = 0.035 * hr * max(0.0, t)
            bulge = 0.085 * (1 - t * t)
            z = ez + eh * 1.02 * hr * math.sqrt(max(0.0, 1 - t * t * 0.96)) + tail
            lid.append((x, Y(x, z, 0.015 + bulge), z))
            z2 = ez - eh * 1.0 * hr * math.sqrt(max(0.0, 1 - t * t * 0.96)) + tail
            low.append((x, Y(x, z2, 0.0 + bulge * 0.8), z2))
            bz = ez + (0.33 + 0.07 * (1 - (t - 0.3) ** 2) + 0.05 * stern * t) * hr
            bx = cx + sd * t * 0.30 * hr
            brow.append((bx, Y(bx, bz, 0.005), bz))
        tube(lid, (0.040 if fem else 0.032) * hr, "head", ink, res=3, taper=(0.5, 1.15), name="bulu_mata")
        tube(low, 0.024 * hr, "head", skin, res=3, taper=(0.7, 0.9), name="kelopak_bawah")
        tube(brow, (0.034 if fem else 0.052) * hr, "head", hair, res=3, taper=(1.15, 0.35), name="alis")
    w = 0.27 if fem else 0.31
    up, dn = [], []
    for k in range(9):
        t = k / 8 * 2 - 1
        x = t * w * hr
        zu = fz + (-0.50 + 0.035 * (1 - abs(t)) - 0.03 * max(0.0, 1 - abs(t) * 5) + 0.012 * abs(t)) * hr
        zl = fz + (-0.565 - 0.03 * (1 - t * t) + 0.055 * t * t) * hr
        up.append((x, Y(x, zu, 0.0), zu)); dn.append((x * 0.88, Y(x * 0.88, zl, 0.0), zl))
    for pts, rad in ((up, 0.036), (dn, 0.050 if fem else 0.042)):
        mid = len(pts) // 2
        tube(pts[:mid + 1], rad * hr, "head", lip, res=3, taper=(0.35, 1.0), name="bibir")
        tube(pts[mid:], rad * hr, "head", lip, res=3, taper=(1.0, 0.35), name="bibir")


def group(name, pivot=(0, 0, 0), parent=None):
    """Gabungkan bagian yang sudah dibuat menjadi satu objek bernama `name` dengan titik putar `pivot`.
    Vertex group diabaikan (tidak ada rig). parent = objek induk (mis. kepala menara di atas badan)."""
    global _parts
    bpy.ops.object.select_all(action='DESELECT')
    for o in _parts:
        o.vertex_groups.clear()
        o.select_set(True)
    bpy.context.view_layer.objects.active = _parts[0]
    if len(_parts) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    _parts = []
    pv = Vector(pivot)
    ob.data.transform(Matrix.Translation(-pv))
    ob.location = pv
    ob.name = name
    ob.data.name = name
    if parent:
        ob.parent = parent
        ob.matrix_parent_inverse = parent.matrix_world.inverted()
    return ob


def empty(name, loc, parent=None):
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = loc
    if parent:
        e.parent = parent
        e.matrix_parent_inverse = parent.matrix_world.inverted()
    return e


def finish_static(key, objs, angles=(30, 210), target=(0, 0, 0.5), dist=2.6):
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs if o.type == 'MESH')
    zs = [(o.matrix_world @ Vector(c)).z for o in objs if o.type == 'MESH' for c in o.bound_box]
    path = os.path.join(OUT, "export", key + ".fbx")
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        if o.type in ('MESH', 'EMPTY'):
            o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
                             bake_anim=False, use_mesh_modifiers=False, colors_type='LINEAR')
    # pratinjau: pakai rig palsu supaya preview() bisa dipakai ulang
    arm = bpy.data.armatures.new("PV")
    pv = bpy.data.objects.new("PV", arm)
    bpy.context.scene.collection.objects.link(pv)
    pv.animation_data_create()
    act = bpy.data.actions.new("static")
    pv.animation_data.action = act
    shots = [("static", 0, a) for a in angles]
    outs = preview(pv, key, shots, target=target, dist=dist)
    st = {"tris": tris, "height": round(max(zs) - min(zs), 3) if zs else 0, "objects": [o.name for o in objs], "fbx": path, "previews": outs}
    with open(os.path.join(OUT, "export", key + ".json"), "w") as f:
        json.dump(st, f, indent=1)
    return st


def role(name, hex_, rough=0.85):
    """Material berperan: nama "ntd_role_<peran>" -> di game diwarnai sesuai tema bioma (grassA, grassB,
    path, pathEdge, water, earth, leaf, trunk, rock). hex_ hanya untuk pratinjau Blender."""
    nm = "ntd_role_" + name
    if nm in bpy.data.materials:
        return bpy.data.materials[nm]
    m = mat(hex_, rough=rough)
    m = m.copy()
    m.name = nm
    return m
