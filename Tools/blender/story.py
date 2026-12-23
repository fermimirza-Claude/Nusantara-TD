"""Gambar cerita bab (Resources/Story/babNN_in.jpg & babNN_out.jpg), dirakit dari model HD game sendiri.
in  = malam: boss bab mengaum di depan landmark, cahaya dingin + sumbu api.
out = fajar: hero daerah berpose menang, keping Cermin Penjaga melayang, warga menyalakan pelita.
Pemakaian: blender -b --factory-startup --python story.py -- <folder_fbx> <folder_keluar> bab01_in bab01_out ...
"""
import bpy, sys, os, math, random
from mathutils import Vector, Euler

A = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT, WANT = A[0], A[1], A[2:]
os.makedirs(OUT, exist_ok=True)

# boss, hero, landmark utama, landmark samping, pohon, warna tanah, warna langit malam, warna fajar
CH = [
    ("begu_ganjang", "cutnyak", ["rumah_bolon", "sigale"], ["pohon", "pohon2"], "#3f5a34", "#1c2f5a", "#f0a060"),
    ("cindaku", "bundo", ["rumah_gadang", "jam_gadang"], ["pohon", "bambu"], "#4a5a30", "#1a2a4c", "#f2a868"),
    ("buaya_putih", "pahitlidah", ["rumah_limas", "menara_ampera"], ["palem", "semak"], "#5a5a3a", "#16324e", "#f6b878"),
    ("nyi_blorong", "siliwangi", ["rumah_julang", "monas", "ondel_ondel"], ["pohon", "bambu"], "#46552f", "#22265a", "#f0a878"),
    ("buto_ijo", "timunmas", ["prambanan", "joglo"], ["pohon", "palem"], "#55602f", "#1c2a50", "#f4a45a"),
    ("singa_barong", "gajahmada", ["gunung", "tugu_pahlawan", "sapi_karapan"], ["semak", "pohon_mati"], "#5e553c", "#2a2450", "#f29a62"),
    ("calon_arang", "barong", ["candi_bentar", "mbaru_niang", "patung_poleng"], ["palem", "semak"], "#4e5a34", "#281c4c", "#ff9a6a"),
    ("raja_kuyang", "tambunbungai", ["rumah_betang", "sapundu", "enggang"], ["pohon2", "pohon"], "#33502c", "#14303a", "#e8b070"),
    ("parakang", "sawerigading", ["tongkonan", "pinisi"], ["pohon", "palem"], "#4c5a36", "#1a2c54", "#f6b080"),
    ("suanggi", "biwar", ["honai", "patung_asmat", "benteng"], ["pohon2", "palem"], "#3c5434", "#1c2048", "#ffb06a"),
]


def rgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c]


def principled(name, col, rough=0.8, emit=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = rough
    if emit:
        b.inputs["Emission Color"].default_value = (*col, 1); b.inputs["Emission Strength"].default_value = emit
    return m


def fix_materials(objs):
    for o in objs:
        if o.type != 'MESH':
            continue
        for s in o.material_slots:
            m = s.material
            if m is None:
                continue
            n = m.name
            key = None
            for tag in ("ntd_texw_", "ntd_tex_"):
                if tag in n:
                    key = n.split(tag)[1].split(".")[0]
            if key:
                p = os.path.join(SRC, key + "_tex.png")
                if not os.path.exists(p):
                    continue
                m.use_nodes = True
                nt = m.node_tree; nt.nodes.clear()
                out = nt.nodes.new("ShaderNodeOutputMaterial"); b = nt.nodes.new("ShaderNodeBsdfPrincipled"); t = nt.nodes.new("ShaderNodeTexImage")
                img = bpy.data.images.load(p, check_existing=True); img.alpha_mode = 'CHANNEL_PACKED'
                t.image = img
                nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.75
                if key.split("_")[0] in ("hero", "enemy", "unit"):      # alfa = 1 - porsi cahaya
                    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
                    nt.links.new(t.outputs["Alpha"], inv.inputs[1])
                    mul = nt.nodes.new("ShaderNodeMath"); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 3.0
                    nt.links.new(inv.outputs[0], mul.inputs[0]); nt.links.new(mul.outputs[0], b.inputs["Emission Strength"])
                    nt.links.new(t.outputs["Color"], b.inputs["Emission Color"])
                nt.links.new(b.outputs[0], out.inputs[0])
            elif "_g" in n and "ntd_#" in n:
                h = n[n.index("ntd_#") + 4:][:7]
                m.use_nodes = True
                b = m.node_tree.nodes.get("Principled BSDF")
                if b:
                    b.inputs["Emission Color"].default_value = (*rgb(h), 1); b.inputs["Emission Strength"].default_value = 3.0


def ground_z(x, y, ch=0):
    return 0.05 * math.sin(x * 1.1) * math.cos(y * 0.9) + max(0.0, math.hypot(x, y) - 9) * 0.10 * (1 + 0.4 * math.sin(x * 0.5 + ch))


def spawn(key, loc, height=None, scale=1.0, yaw=0.0, clip=None, frame=0, chin=None):
    """Muka model setelah impor ke Blender = +Y; yaw 180 = menghadap kamera (kamera di -Y)."""
    p = os.path.join(SRC, key + ".fbx")
    if not os.path.exists(p):
        print("TIDAK ADA", key); return None
    old = set(bpy.data.objects); acts = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=p)
    new = [o for o in bpy.data.objects if o not in old]
    fix_materials(new)
    arm = next((o for o in new if o.type == 'ARMATURE'), None)
    if arm:
        a = next((x for x in bpy.data.actions if x not in acts and clip and x.name.split(".")[0].endswith(clip)), None)
        if a:
            arm.animation_data_create(); arm.animation_data.action = a
            if getattr(a, "slots", None):
                arm.animation_data.action_slot = a.slots[0]
            sh = frame
            bpy.context.scene.frame_set(sh)
            bpy.context.view_layer.update()
            # bekukan pose supaya model lain boleh memakai bingkai berbeda
            for pb in arm.pose.bones:
                q, l, s = pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()
                pb["_p"] = [*q, *l, *s]
            arm.animation_data.action = None
            for pb in arm.pose.bones:
                v = pb["_p"]; pb.rotation_quaternion = v[:4]; pb.location = v[4:7]; pb.scale = v[7:10]
            if chin is not None:      # kamera cerita rendah: kepala & punggung ditegakkan supaya wajah terlihat
                from mathutils import Quaternion
                for bn, k in (("head", chin), ("spine", 0.45)):
                    pb = arm.pose.bones.get(bn)
                    if pb:
                        pb.rotation_quaternion = Quaternion().slerp(pb.rotation_quaternion, k)
        else:
            arm.animation_data_clear()
    e = bpy.data.objects.new("akar_" + key, None); bpy.context.scene.collection.objects.link(e)
    for o in new:
        if o.parent is None:
            o.parent = e
    bpy.context.view_layer.update()
    if height:
        ms = [o for o in new if o.type == 'MESH']
        zs = [(o.matrix_world @ Vector(c)).z for o in ms for c in o.bound_box]
        scale = height / max(0.01, max(zs) - min(zs))
    e.scale = (scale,) * 3; e.location = (loc[0], loc[1], loc[2] + ground_z(loc[0], loc[1])); e.rotation_euler = (0, 0, math.radians(yaw))
    return e


def variant(kind, r):
    n = 0
    while os.path.exists(os.path.join(SRC, "prop_%s_%d.fbx" % (kind, n + 1))):
        n += 1
    return "prop_%s_%d" % (kind, r.randint(1, n)) if n else None


def light(kind, loc, energy, col, rot=(0, 0, 0), size=1.0):
    l = bpy.data.lights.new("L", kind); l.energy = energy; l.color = col
    if kind == 'AREA':
        l.size = size
    if kind == 'POINT':
        l.shadow_soft_size = size * 0.2
    if kind == 'SUN':
        l.angle = 0.03
    o = bpy.data.objects.new("L", l); o.location = loc; o.rotation_euler = Euler([math.radians(x) for x in rot])
    bpy.context.scene.collection.objects.link(o)
    return o


def scene(ch, outro):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    boss, hero, marks, trees, ground, night, dawn = CH[ch]
    r = random.Random(ch * 7 + outro)
    sc = bpy.context.scene
    sky = rgb(dawn if outro else night)
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    nt = w.node_tree; bg = nt.nodes["Background"]
    tc = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ"); cr = nt.nodes.new("ShaderNodeValToRGB")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0]); nt.links.new(sep.outputs["Z"], cr.inputs[0]); nt.links.new(cr.outputs[0], bg.inputs[0])
    cr.color_ramp.elements[0].position = 0.0; cr.color_ramp.elements[1].position = 0.55
    if outro:
        cr.color_ramp.elements[0].color = (*sky, 1); cr.color_ramp.elements[1].color = (*rgb("#4a6fae"), 1); bg.inputs[1].default_value = 0.9
    else:
        cr.color_ramp.elements[0].color = (*[c * 2.6 for c in sky], 1); cr.color_ramp.elements[1].color = (*[c * 0.35 for c in sky], 1); bg.inputs[1].default_value = 0.75
    # tanah bergelombang
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=90, y_subdivisions=90, size=60)
    g = bpy.context.object
    for v in g.data.vertices:
        d = math.hypot(v.co.x, v.co.y)
        v.co.z = 0.05 * math.sin(v.co.x * 1.1) * math.cos(v.co.y * 0.9) + max(0.0, d - 9) * 0.10 * (1 + 0.4 * math.sin(v.co.x * 0.5 + ch))
    for p in g.data.polygons:
        p.use_smooth = True
    gm = principled("tanah", rgb(ground), 0.95); g.data.materials.append(gm)
    n2 = gm.node_tree; nz = n2.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 2.2; nz.inputs["Detail"].default_value = 6
    rp = n2.nodes.new("ShaderNodeValToRGB"); c0 = rgb(ground)
    rp.color_ramp.elements[0].position = .35; rp.color_ramp.elements[0].color = (*[c * .55 for c in c0], 1); rp.color_ramp.elements[1].position = .7; rp.color_ramp.elements[1].color = (*[min(1, c * 1.5) for c in c0], 1)
    co = n2.nodes.new("ShaderNodeTexCoord"); n2.links.new(co.outputs["Object"], nz.inputs["Vector"])
    n2.links.new(nz.outputs[0], rp.inputs[0]); n2.links.new(rp.outputs[0], n2.nodes["Principled BSDF"].inputs["Base Color"])
    # landmark di belakang
    xs = [2.6, -3.1, 4.9] if not outro else [-2.7, 3.0, -5.0]
    for i, k in enumerate(marks):
        big = k == "gunung"
        spawn("prop_%s_1" % k, (xs[i] * (1.6 if big else 1), 11.0 if big else 3.0 + 1.0 * i, 0.5 if big else 0), scale=(5.0 if big else 2.3 if i == 0 else 1.8), yaw=180 + (-14 if xs[i] > 0 else 14))
    # pohon membingkai
    for i in range(26):
        side = -1 if i % 2 else 1
        y = r.uniform(1.2, 4.0) if i < 6 else r.uniform(5.5, 14)
        x = side * (2.9 + y * 0.5 + r.uniform(0, 1.6)) if i < 6 else r.uniform(-9.5, 9.5)
        k = variant(trees[i % len(trees)], r)
        if k:
            spawn(k, (x, y, -0.05), scale=r.uniform(1.6, 2.4), yaw=r.uniform(0, 360))
    for i in range(22):       # rumput & batu di latar depan
        k = variant("rumput" if i % 4 else "batu", r)
        x, y = r.uniform(-4.5, 4.5), r.uniform(-2.4, 2.4)
        if k and (abs(x) > 1.5 or y > 1.2):
            spawn(k, (x, y, 0.0), scale=r.uniform(0.9, 1.3), yaw=r.uniform(0, 360))
    for x, y in ((-2.1, 0.9), (2.2, 0.2), (-3.3, 2.2), (3.6, 2.0)):
        spawn("prop_lentera_1", (x, y, 0), scale=1.1, yaw=180)
        light('POINT', (x, y - 0.15, 0.95), 26 if outro else 34, (1.0, 0.55, 0.2), size=0.6)
    if outro:
        spawn("hero_" + hero, (0.55, -0.7, 0), height=1.5 if hero != "barong" else 1.35, yaw=180 - 16, clip="win", frame=26)
        for i, (x, y, k) in enumerate(((-1.35, 0.9, "unit_milisi"), (-2.0, 1.6, "unit_pendekar1"), (2.05, 1.5, "unit_milisi"))):
            spawn(k, (x, y, 0), height=1.1, yaw=180 + (24 if x < 0 else -24), clip="win" if i != 1 else "idle", frame=30 - 4 * i)
        # keping Cermin Penjaga
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.07, radius2=0.0, depth=0.26, location=(-0.42, -0.6, 1.5), rotation=(0.25, 0.35, 0.4))
        sh = bpy.context.object; sh.scale.y = 0.35; sh.data.materials.append(principled("keping", (0.05, 0.42, 0.95), 0.05, 0.9))
        light('POINT', (-0.5, -1.0, 1.5), 30, (0.45, 0.85, 1.0), size=0.8)
        light('SUN', (0, 0, 5), 3.2, (1.0, 0.72, 0.45), rot=(62, 0, -38))
        light('AREA', (-3, -4, 3.5), 160, (0.6, 0.75, 1.0), rot=(55, 0, -35), size=4)
    else:
        hb = {"buaya_putih": 1.05, "raja_kuyang": 1.25, "singa_barong": 2.15, "begu_ganjang": 2.0}.get(boss, 1.85)
        z = {"raja_kuyang": 0.25, "nyi_blorong": -0.16}.get(boss, -0.03)
        spawn("enemy_" + boss, (-0.35, 0.1, z), height=hb, yaw=180 + (48 if boss == "buaya_putih" else 14), clip="roar", frame=21, chin=0.1)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=2.1, segments=48, ring_count=24, location=(-7.5 if ch % 2 else 8.0, 34, 12.5))      # bulan purnama
        mo = bpy.context.object; mo.data.materials.append(principled("bulan", (0.85, 0.9, 1.0), 1.0, 2.6))
        for i, (x, y) in enumerate(((-2.5, 1.8), (1.9, 1.7), (3.0, 0.7))):
            spawn(("enemy_pocong", "enemy_kuntilanak", "enemy_tuyul")[(i + ch) % 3], (x, y, 0), height=1.05, yaw=180 + (18 if x < 0 else -18), clip="walk", frame=8 + i * 5)
        light('SUN', (0, 0, 5), 1.0, (0.55, 0.7, 1.0), rot=(48, 0, 150))                     # bulan dari belakang: garis tepi
        light('AREA', (-2.4, -2.6, 0.7), 170, (1.0, 0.42, 0.16), rot=(78, 0, -42), size=1.4)    # api dari kiri depan
        light('AREA', (3.6, -3.0, 3.2), 190, (0.45, 0.6, 1.0), rot=(52, 0, 48), size=3)
    # kabut tipis
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 8, 2.5)); fg = bpy.context.object; fg.scale = (46, 30, 6)
    fm = bpy.data.materials.new("kabut"); fm.use_nodes = True; fn = fm.node_tree; fn.nodes.clear()
    fo = fn.nodes.new("ShaderNodeOutputMaterial"); vs = fn.nodes.new("ShaderNodeVolumeScatter"); vs.inputs["Density"].default_value = 0.018 if outro else 0.026
    vs.inputs["Color"].default_value = (*[min(1, .5 + c) for c in sky], 1); fn.links.new(vs.outputs[0], fo.inputs["Volume"]); fg.data.materials.append(fm)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 34
    cam.location = (0.35 if outro else 0.15, -4.7, 1.05 if not outro else 1.25)
    t = Vector((0.1, 0.4, 0.95))           # ruang bawah disisakan untuk pita teks
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 4.3; cam.data.dof.aperture_fstop = 2.2


def render(name):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = int(os.environ.get("STORY_SPP", "96")); sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 5; sc.cycles.volume_bounces = 0
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        for t in ("OPTIX", "CUDA", "HIP", "ONEAPI"):
            try:
                pr.compute_device_type = t; pr.get_devices()
                if any(d.type == t for d in pr.devices):
                    for d in pr.devices:
                        d.use = True
                    sc.cycles.device = 'GPU'; break
            except Exception:
                continue
    except Exception:
        pass
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    sc.view_settings.view_transform = 'AgX'
    try:
        sc.view_settings.look = 'AgX - Punchy'
    except Exception:
        pass
    sc.view_settings.exposure = 0.5 if name.endswith('_out') else 0.95
    sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88
    sc.render.filepath = os.path.join(OUT, name + ".jpg")
    bpy.ops.render.render(write_still=True)
    print("CERITA", name, sc.cycles.device)


for name in WANT:
    scene(int(name[3:5]) - 1, name.endswith("_out"))
    render(name)
