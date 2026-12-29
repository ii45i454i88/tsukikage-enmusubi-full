# -*- coding: utf-8 -*-
"""V4.2: render 8 high-res standing sprites for the two new models."""
import bpy, os, math
from mathutils import Vector

A_PMX = r"D:\galagame\_models\v42\a_fix\2003.pmx"
B_PMX = r"D:\galagame\_models\v42\b_fix\天文馆猫泠鸢改jk泠鸢配布\石英式泠鸢yousa.pmx"
OUT = r"D:\galagame\_art\v42_sprites_v2"
os.makedirs(OUT, exist_ok=True)

W, H = 1500, 2250

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
scene = bpy.context.scene
try:
    scene.render.engine = 'BLENDER_EEVEE_NEXT'
except Exception:
    scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = W
scene.render.resolution_y = H
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.image_settings.color_depth = '8'
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'None'
if hasattr(scene, 'eevee'):
    try:
        scene.eevee.taa_render_samples = 32
    except Exception:
        pass

world = bpy.data.worlds.new("W")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get('Background')
bg.inputs[0].default_value = (0.75, 0.78, 0.85, 1)
bg.inputs[1].default_value = 0.22

cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam_data.lens = 72


def look_at(o, t):
    d = Vector(t) - o.location
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()


def add_area(name, loc, energy, size, target):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.shape = 'DISK'
    d.size = size
    o = bpy.data.objects.new(name, d)
    scene.collection.objects.link(o)
    o.location = loc
    look_at(o, target)
    return o


key = add_area('key', (-2.2, -3.2, 3.0), 145, 3.2, (0, 0, 0.8))
fill = add_area('fill', (2.4, -2.6, 2.2), 75, 3.0, (0, 0, 0.7))
rim = add_area('rim', (0.5, 2.8, 3.0), 105, 2.6, (0, 0, 1.0))


def import_model(path):
    before = set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08,
        types={'MESH', 'ARMATURE', 'MORPHS'}, clean_model=True,
        remove_doubles=False, rename_bones=True, use_mipmap=True)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == 'ARMATURE')
    mesh = next(o for o in new if o.type == 'MESH' and o.name.endswith('_mesh'))
    return new, arm, mesh, arm.parent


def bbox_world(mesh):
    mw = mesh.matrix_world
    pts = [mw @ Vector(c) for c in mesh.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def setup_model(path, exposure, energies, world_strength, target_z=0.62, arm_influence=0.9, cam_dist=4.97):
    for o in list(scene.objects):
        if o.type in {'MESH', 'ARMATURE'} or (o.type == 'EMPTY' and o.name in {'aim_L', 'aim_R'}):
            bpy.data.objects.remove(o, do_unlink=True)
    scene.view_settings.exposure = exposure
    key.data.energy, fill.data.energy, rim.data.energy = energies
    bg.inputs[1].default_value = world_strength
    new, arm, mesh, root = import_model(path)
    mn, mx = bbox_world(mesh)
    root.location.x -= (mn.x + mx.x) / 2
    root.location.y -= (mn.y + mx.y) / 2
    root.location.z -= mn.z
    bpy.context.view_layer.update()
    mn, mx = bbox_world(mesh)
    zc = (mn.z + mx.z) / 2
    cam.location = (0, -cam_dist, zc)
    look_at(cam, (0, 0, zc))
    posed = []
    for side, sx in [('L', 1), ('R', -1)]:
        pb = arm.pose.bones.get('腕.' + side)
        if not pb:
            print('NO ARM BONE', side)
            continue
        e = bpy.data.objects.new('aim_' + side, None)
        scene.collection.objects.link(e)
        e.parent = arm
        e.location = (sx * 0.20, -0.02, target_z)
        c = pb.constraints.new('DAMPED_TRACK')
        c.target = e
        c.track_axis = 'TRACK_Y'
        c.influence = arm_influence
        posed.append(side)
    print('POSED ARMS', posed, 'bbox', tuple(round(v, 2) for v in mn), tuple(round(v, 2) for v in mx))
    bpy.context.view_layer.update()
    return new, arm, mesh, root


def shot(name, angle=0, morphs=(), tilt=(0, 0)):
    for k in keys:
        k.value = 0
    hb = arm.pose.bones.get('頭')
    if hb:
        hb.rotation_mode = 'QUATERNION'
        hb.rotation_quaternion = (1, 0, 0, 0)
    root.rotation_euler = (0, 0, 0)
    for n, v in morphs:
        if n in keys:
            keys[n].value = v
        else:
            print('MISSING MORPH', n)
    if angle:
        root.rotation_euler[2] = math.radians(angle)
    if tilt != (0, 0) and hb:
        hb.rotation_mode = 'XYZ'
        hb.rotation_euler = (math.radians(tilt[0]), 0, math.radians(tilt[1]))
    bpy.context.view_layer.update()
    scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
    print('RENDERED', name)


# ---- A: 新月冰冰（小穗）----
new, arm, mesh, root = setup_model(A_PMX, -0.75, (145, 75, 105), 0.22)
keys = mesh.data.shape_keys.key_blocks
print('A MORPHS', [k.name for k in keys][:80])
shot('sui_normal')
shot('sui_smile', morphs=[('笑い', 0.85), ('口角上げ', 0.4)])
shot('sui_blink', morphs=[('まばたき', 1.0)])
shot('sui_shy', morphs=[('困る', 0.55), ('口角上げ', 0.3)], tilt=(7, 4))
shot('sui_surprise', morphs=[('びっくり', 0.9), ('あ', 0.45)])
shot('sui_side', angle=20)
for o in new:
    bpy.data.objects.remove(o, do_unlink=True)

# ---- B: 泠鸢（小汐）----
new, arm, mesh, root = setup_model(B_PMX, -0.35, (260, 130, 180), 0.32, cam_dist=4.35)
keys = mesh.data.shape_keys.key_blocks
print('B MORPHS', [k.name for k in keys][:80])
shot('shio_normal')
shot('shio_side', angle=20)
shot('shio_smile', morphs=[('にこり', 0.8), ('口角上げ', 0.35)])
shot('shio_blink', morphs=[('まばたき', 1.0)])
shot('shio_shy', morphs=[('照れ', 0.8), ('口角上げ', 0.3)], tilt=(7, 4))
shot('shio_surprise', morphs=[('びっくり', 0.9), ('あ', 0.45)])
for o in new:
    bpy.data.objects.remove(o, do_unlink=True)
print('ALL DONE')
