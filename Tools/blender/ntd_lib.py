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

OUT = os.path.join(os.path.expanduser("~"), "Documents", "NusantaraTD_HD")
FPS = 30


def reset():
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
    if glow > 0:
        b.inputs["Emission Color"].default_value = (*c, 1)
        b.inputs["Emission Strength"].default_value = glow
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
    sc.render.film_transparent = False
    w = bpy.data.worlds.new("W")
    sc.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.42, 0.55, 0.38, 1)
    bg.inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy = 3.5
    sun.rotation_euler = Euler((math.radians(50), 0, math.radians(35)))
    sc.collection.objects.link(sun)
    floor = bpy.data.meshes.new("F")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=3)
    bm.to_mesh(floor)
    bm.free()
    fo = bpy.data.objects.new("Floor", floor)
    fo.data.materials.append(mat("#6f9e55", rough=0.9))
    sc.collection.objects.link(fo)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = 50
    sc.collection.objects.link(cam)
    sc.camera = cam
    outs = []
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


def finish(key, mesh, ob_rig, shots, **kw):
    st = stats(mesh)
    path = export(ob_rig, key)          # ekspor dulu: lantai & lampu pratinjau tidak ikut masuk FBX
    pv = preview(ob_rig, key, shots, **kw)
    st.update(verify(path))
    st["fbx"] = path
    st["previews"] = pv
    with open(os.path.join(OUT, "export", key + ".json"), "w") as f:
        json.dump(st, f, indent=1)
    return st
