# -*- coding: utf-8 -*-
"""V4.2: re-render A (新月冰冰) with warmer, brighter lighting."""
import bpy, os, math
from mathutils import Vector

A_PMX = r"D:\galagame\_models\v42\a_fix\2003.pmx"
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
bg.inputs[0].default_value = (0.82, 0.80, 0.78, 1)
bg.inputs[1].default_value = 0.30

cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam_data.lens = 72


def look_at(o, t):
    o.rotation_euler = (Vector(t) - o.location).to_track_quat('-Z', 'Y').to_euler()


def add_area(name, loc, energy, size, target, color=(1, 1, 1)):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.shape = 'DISK'
    d.size = size
    d.color = color
    o = bpy.data.objects.new(name, d)
    scene.collection.objects.link(o)
    o.location = loc
    look_at(o, target)
    return o


key = add_area('key', (-2.2, -3.2, 3.0), 230, 3.2, (0, 0, 0.8), (1.0, 0.96, 0.90))
fill = add_area('fill', (2.4, -2.6, 2.2), 115, 3.0, (0, 0, 0.7), (0.95, 0.97, 1.0))
rim = add_area('rim', (0.5, 2.8, 3.0), 160, 2.6, (0, 0, 1.0), (1.0, 0.98, 0.95))
scene.view_settings.exposure = -0.45

before = set(bpy.data.objects)
bpy.ops.mmd_tools.import_model(filepath=A_PMX, scale=0.08,
    types={'MESH', 'ARMATURE', 'MORPHS'}, clean_model=True,
    remove_doubles=False, rename_bones=True, use_mipmap=True)
new = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in new if o.type == 'ARMATURE')
mesh = next(o for o in new if o.type == 'MESH' and o.name.endswith('_mesh'))
root = arm.parent


def bbox_world(m):
    mw = m.matrix_world
    pts = [mw @ Vector(c) for c in m.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


mn, mx = bbox_world(mesh)
root.location.x -= (mn.x + mx.x) / 2
root.location.y -= (mn.y + mx.y) / 2
root.location.z -= mn.z
bpy.context.view_layer.update()
mn, mx = bbox_world(mesh)
zc = (mn.z + mx.z) / 2
cam.location = (0, -4.97, zc)
look_at(cam, (0, 0, zc))
for side, sx in [('L', 1), ('R', -1)]:
    pb = arm.pose.bones.get('腕.' + side)
    if not pb:
        continue
    e = bpy.data.objects.new('aim_' + side, None)
    scene.collection.objects.link(e)
    e.parent = arm
    e.location = (sx * 0.20, -0.02, 0.62)
    c = pb.constraints.new('DAMPED_TRACK')
    c.target = e
    c.track_axis = 'TRACK_Y'
    c.influence = 0.9
bpy.context.view_layer.update()

keys = mesh.data.shape_keys.key_blocks
hb = arm.pose.bones.get('頭')


def shot(name, angle=0, morphs=(), tilt=(0, 0)):
    for k in keys:
        k.value = 0
    if hb:
        hb.rotation_mode = 'XYZ'
        hb.rotation_euler = (0, 0, 0)
    root.rotation_euler = (0, 0, 0)
    for n, v in morphs:
        if n in keys:
            keys[n].value = v
        else:
            print('MISSING MORPH', n)
    if angle:
        root.rotation_euler[2] = math.radians(angle)
    if tilt != (0, 0) and hb:
        hb.rotation_euler = (math.radians(tilt[0]), 0, math.radians(tilt[1]))
    bpy.context.view_layer.update()
    scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
    print('RENDERED', name)


shot('sui_normal')
shot('sui_smile', morphs=[('笑い', 0.85), ('口角上げ', 0.4)])
shot('sui_blink', morphs=[('まばたき', 1.0)])
shot('sui_shy', morphs=[('困る', 0.55), ('口角上げ', 0.3)], tilt=(7, 4))
shot('sui_surprise', morphs=[('びっくり', 0.9), ('あ', 0.45)])
shot('sui_side', angle=20)
print('A2 DONE')
