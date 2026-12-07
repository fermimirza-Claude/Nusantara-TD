"""Render grafis promosi dari aset HD yang sudah diekspor (bukan dari skrip model):
  blender -b --factory-startup --python render_promo.py -- icon|feature|splash
- icon    : Gatotkaca setengah badan, latar transparan, 1024x1024 -> preview/promo_icon_fg.png
- feature : barisan hero vs monster di medan bersinar senja, 2048x1000 -> preview/promo_feature_raw.png
- splash  : Gatotkaca & Srikandi berdiri, latar transparan, 1400x1000 -> preview/promo_splash_raw.png
Teks & komposisi akhir dikerjakan terpisah (PIL)."""
import bpy, os, sys, math
from mathutils import Vector

OUT = os.path.expanduser("~/Documents/NusantaraTD_HD")
EXP = os.path.join(OUT, "export")
mode = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "icon"


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def tex_material(m):
    """Material ntd_tex_<kunci> / ntd_texw_<kunci> -> node gambar tekstur hasil bake."""
    n = m.name
    key = None
    for pre in ("ntd_texw_", "ntd_tex_"):
        if pre in n:
            key = n.split(pre, 1)[1].split(".")[0]
    if not key:
        return
    path = os.path.join(EXP, key + "_tex.png")
    if not os.path.exists(path):
        return
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    bsdf = next((x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is None:
        return
    im = nt.nodes.new("ShaderNodeTexImage")
    im.image = bpy.data.images.load(path, check_existing=True)
    nt.links.new(im.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.75


def glow_material(m):
    """Material ntd_#rrggbb_gX: beri emisi agar bersinar di render."""
    n = m.name
    if "_g" not in n or "ntd_#" not in n:
        return
    try:
        h = n.split("ntd_#", 1)[1][:6]
        g = float(n.split("_g", 1)[1].split(".")[0])
    except Exception:
        return
    c = tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    bsdf = next((x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'), None) if m.node_tree else None
    if bsdf is None:
        return
    bsdf.inputs["Emission Color"].default_value = c + (1,)
    bsdf.inputs["Emission Strength"].default_value = 2.0 * max(0.5, g)


def load(key, loc=(0, 0, 0), rot=0.0, clip="idle", frac=0.3, scale=1.0):
    before = set(bpy.data.objects)
    acts0 = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=os.path.join(EXP, key + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        for slot in getattr(o, "material_slots", []):
            if slot.material:
                tex_material(slot.material)
                glow_material(slot.material)
    # bungkus dengan empty: animasi FBX mengunci transform objek akar, jadi posisi diatur lewat induk
    holder = bpy.data.objects.new("pos_" + key, None)
    bpy.context.scene.collection.objects.link(holder)
    holder.location = Vector(loc)
    holder.rotation_euler = (0, 0, math.radians(rot))
    holder.scale = (scale, scale, scale)
    for r in [o for o in new if o.parent is None]:
        r.parent = holder
    arm = next((o for o in new if o.type == 'ARMATURE'), None)
    acts = [a for a in bpy.data.actions if a not in acts0]
    if arm is not None and acts:
        act = next((a for a in acts if a.name.split("|")[-1].startswith(clip)), acts[0])
        if arm.animation_data is None:
            arm.animation_data_create()
        arm.animation_data.action = act
        try:
            if getattr(act, "slots", None) and len(act.slots) > 0:
                arm.animation_data.action_slot = act.slots[0]
        except Exception:
            pass
        f0, f1 = act.frame_range
        arm["pose_frame"] = f0 + (f1 - f0) * frac
    return new, arm


def light(kind, loc, rot, energy, color, size=1.0):
    d = bpy.data.lights.new(kind, kind)
    d.energy = energy
    d.color = color
    if kind == 'AREA':
        d.size = size
    o = bpy.data.objects.new(kind, d)
    o.location = loc
    o.rotation_euler = [math.radians(a) for a in rot]
    bpy.context.scene.collection.objects.link(o)
    return o


def camera(loc, look, lens=50):
    c = bpy.data.cameras.new("cam")
    c.lens = lens
    o = bpy.data.objects.new("cam", c)
    o.location = loc
    bpy.context.scene.collection.objects.link(o)
    d = Vector(look) - Vector(loc)
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = o
    return o


def world(color, strength=1.0):
    w = bpy.data.worlds.new("w")
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = color + (1,)
    bg.inputs[1].default_value = strength
    bpy.context.scene.world = w


def setup_render(w, h, transparent):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'BLENDER_EEVEE_NEXT'
    except Exception:
        sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.film_transparent = transparent
    sc.view_settings.view_transform = 'AgX'
    try:
        sc.view_settings.look = 'AgX - Medium High Contrast'
    except Exception:
        pass
    try:
        sc.eevee.use_shadows = True
        sc.eevee.taa_render_samples = 64
    except Exception:
        pass


def pose_all():
    """Setiap armature diposekan pada frame pilihannya masing-masing (frame adegan dipakai bersama)."""
    sc = bpy.context.scene
    for o in bpy.data.objects:
        if o.type == 'ARMATURE' and "pose_frame" in o and o.animation_data and o.animation_data.action:
            # geser NLA: ubah action menjadi strip agar tiap rig bisa pada frame berbeda
            act = o.animation_data.action
            tr = o.animation_data.nla_tracks.new()
            st = tr.strips.new(act.name, 1, act)
            st.action_frame_start = o["pose_frame"]
            st.action_frame_end = o["pose_frame"] + 1
            o.animation_data.action = None
    sc.frame_set(1)


def bbox(objs=None):
    """Kotak pembatas dunia semua mesh (setelah pose/deformasi)."""
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for o in (objs or bpy.data.objects):
        if o.type != 'MESH':
            continue
        e = o.evaluated_get(dg)
        for c in e.bound_box:
            p = e.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    return lo, hi


def ortho_front(center, scale, dist=8.0, tilt=8.0, yaw=0.0):
    """Kamera ortografis di depan (+Y) sedikit dari atas, menyorot center."""
    c = bpy.data.cameras.new("cam")
    c.type = 'ORTHO'
    c.ortho_scale = scale
    o = bpy.data.objects.new("cam", c)
    bpy.context.scene.collection.objects.link(o)
    t, y = math.radians(tilt), math.radians(yaw)
    d = Vector((math.sin(y) * math.cos(t), math.cos(y) * math.cos(t), math.sin(t)))
    o.location = Vector(center) + d * dist
    o.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = o
    return o


def ground(size, color):
    bpy.ops.mesh.primitive_circle_add(vertices=64, radius=size, fill_type='NGON', location=(0, 0, 0))
    g = bpy.context.active_object
    m = bpy.data.materials.new("tanah")
    try:
        m.use_nodes = True
    except Exception:
        pass
    m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = color + (1,)
    m.node_tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value = 0.95
    g.data.materials.append(m)
    return g


clear()
if mode == "icon":
    setup_render(1024, 1024, True)
    world((0.55, 0.5, 0.48), 1.0)
    load("hero_gatotkaca", (0, 0, 0), 0, "idle", 0.25)
    light('SUN', (0, 0, 5), (55, 0, 155), 4.5, (1.0, 0.9, 0.75))
    light('AREA', (-1.8, -1.4, 2.6), (60, 0, -130), 700, (1.0, 0.55, 0.25), 2.0)   # rim jingga
    light('AREA', (1.9, -1.2, 2.2), (65, 0, 130), 450, (0.45, 0.65, 1.0), 2.0)     # rim biru
    pose_all()
    lo, hi = bbox()
    H = hi.z - lo.z
    # setengah badan atas: kepala & sayap mengisi bingkai
    ortho_front(((lo.x + hi.x) / 2, 0, hi.z - H * 0.33), max(H * 0.62, (hi.x - lo.x) * 0.9), tilt=10, yaw=14)
    out = os.path.join(OUT, "preview", "promo_icon_fg.png")
elif mode == "splash":
    setup_render(1400, 1000, True)
    world((0.55, 0.5, 0.48), 1.0)
    load("hero_gatotkaca", (-0.55, 0, 0), 14, "idle", 0.25)
    load("hero_srikandi", (0.6, 0.15, 0), -16, "idle", 0.6)
    light('SUN', (0, 0, 5), (55, 0, 155), 4.2, (1.0, 0.9, 0.75))
    light('AREA', (-2, -1.5, 2.5), (60, 0, -130), 800, (1.0, 0.55, 0.25), 2.5)
    light('AREA', (2.2, -1.2, 2.2), (65, 0, 130), 500, (0.45, 0.65, 1.0), 2.5)
    pose_all()
    lo, hi = bbox()
    H = hi.z - lo.z
    ortho_front(((lo.x + hi.x) / 2, 0, lo.z + H * 0.5), max((hi.x - lo.x) * 1.12, H * 1.1 * 1400 / 1000), tilt=6)   # skala ortografis = lebar (lanskap)
    out = os.path.join(OUT, "preview", "promo_splash_raw.png")
else:
    setup_render(2048, 1000, False)
    world((0.98, 0.62, 0.38), 1.0)
    ground(40, (0.2, 0.36, 0.13))
    # model menghadap +Y (ke kamera). Hero di kiri menyerong ke kanan, monster di kanan menyerong ke kiri.
    heroes = [("hero_gatotkaca", (1.0, 0.2), 40, "attack", 0.35), ("hero_srikandi", (2.2, 1.1), 35, "attack", 0.4),
              ("hero_diponegoro", (2.0, -0.7), 45, "idle", 0.3), ("hero_barong", (3.0, 0.2), 40, "idle", 0.5),
              ("hero_cutnyak", (3.1, 1.6), 30, "attack", 0.3)]
    foes = [("enemy_genderuwo", (-1.3, 0.3), -40, "attack", 0.4, 1.0), ("enemy_kuntilanak", (-2.4, 1.4), -35, "walk", 0.3, 1.0),
            ("enemy_pocong", (-2.0, -0.8), -45, "walk", 0.5, 1.0), ("enemy_singa_barong", (-3.2, 1.2), -40, "attack", 0.35, 1.0),
            ("enemy_tuyul", (-1.1, -1.3), -40, "walk", 0.2, 1.0), ("enemy_banaspati", (-2.7, -1.2), -35, "walk", 0.5, 1.0)]
    for k, (x, y), r, c, f in heroes:
        load(k, (x, y, 0), r, c, f)
    for k, (x, y), r, c, f, sc_ in foes:
        load(k, (x, y, 0), r, c, f, sc_)
    for k, (x, y), sc_ in (("prop_pohon_1", (5.5, -4.5), 1.4), ("prop_pohon_2", (-6.0, -5.0), 1.5), ("prop_palem_1", (7.5, -2.0), 1.3),
                           ("prop_pohon2_1", (-0.5, -7.5), 1.3), ("prop_batu_1", (-4.6, -2.2), 1.0), ("prop_semak_1", (4.0, -3.0), 1.2),
                           ("prop_bambu_1", (-8.5, -2.5), 1.3), ("prop_pohon_3", (9.5, -5.5), 1.6)):
        load(k, (x, y, 0), 0, "idle", 0, sc_)
    light('SUN', (0, 0, 6), (55, 0, 160), 4.5, (1.0, 0.82, 0.6))
    light('AREA', (0, -3.0, 3.0), (60, 0, 0), 1200, (1.0, 0.5, 0.25), 5.0)       # cahaya senja dari belakang
    light('AREA', (0.2, 3.0, 2.5), (-55, 0, 0), 700, (1.0, 0.92, 0.8), 6.0)      # isi depan
    pose_all()
    camera((0.0, 7.0, 2.3), (0.0, 0.1, 0.85), 40)
    out = os.path.join(OUT, "preview", "promo_feature_raw.png")

bpy.context.scene.render.filepath = out
bpy.ops.render.render(write_still=True)
print("NTD_PROMO", out)
