import bpy, os, math
from mathutils import Vector

ROOT = r"D:\galagame\_newmodels"
OUT = r"D:\galagame\_art"
DELE = r"D:\galagame\_newmodels\clean\德蕾琪娜皮肤\德蕾琪娜皮肤\德蕾琪娜皮肤.pmx"
AN = r"D:\galagame\_newmodels\安魂曲\anmix.pmx"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")

scene = bpy.context.scene
try: scene.render.engine = 'BLENDER_EEVEE_NEXT'
except Exception: scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 512
scene.render.resolution_y = 768
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'None'
scene.view_settings.exposure = -0.85
if hasattr(scene, 'eevee'):
    try: scene.eevee.taa_render_samples = 16
    except Exception: pass

world = bpy.data.worlds.new("W"); scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get('Background')
bg.inputs[0].default_value = (0.75, 0.78, 0.85, 1)
bg.inputs[1].default_value = 0.20

cam_data = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam); scene.camera = cam
cam_data.lens = 62

def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat('-Z','Y').to_euler()

def add_area(name, loc, energy, size, target):
    d = bpy.data.lights.new(name, 'AREA'); d.energy = energy; d.shape='DISK'; d.size=size
    o = bpy.data.objects.new(name, d); scene.collection.objects.link(o); o.location=loc
    look_at(o,target); return o

add_area("key", (-2.2, -3.2, 3.0), 130, 3.2, (0,0,0.8))
add_area("fill", (2.4, -2.6, 2.2), 70, 3.0, (0,0,0.7))
add_area("rim", (0.5, 2.8, 3.0), 110, 2.6, (0,0,1.0))

def import_model(path):
    before=set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08, types={'MESH','ARMATURE','MORPHS'},
        clean_model=True, remove_doubles=False, rename_bones=True, use_mipmap=True)
    new=[o for o in bpy.data.objects if o not in before]
    arm=next(o for o in new if o.type=='ARMATURE')
    mesh=next(o for o in new if o.type=='MESH' and o.name.endswith('_mesh'))
    return new, arm, mesh, arm.parent

def bbox_world(mesh):
    mw=mesh.matrix_world; pts=[mw @ Vector(c) for c in mesh.bound_box]
    mn=Vector((min(p.x for p in pts),min(p.y for p in pts),min(p.z for p in pts)))
    mx=Vector((max(p.x for p in pts),max(p.y for p in pts),max(p.z for p in pts)))
    return mn,mx

def pose_arms(arm, targets):
    for side, tgt in targets.items():
        pb=arm.pose.bones.get('腕.'+side)
        if not pb:
            print("NO BONE", side); continue
        e=bpy.data.objects.new("aim_"+side, None); scene.collection.objects.link(e)
        e.location=tgt
        c=pb.constraints.new('DAMPED_TRACK'); c.target=e; c.track_axis='TRACK_Y'; c.influence=0.9
        print("POSE", side, "head", tuple(round(v,3) for v in pb.head), "tail", tuple(round(v,3) for v in pb.tail))

def run(tag, path):
    new, arm, mesh, root = import_model(path)
    mn,mx=bbox_world(mesh)
    root.location.x -= (mn.x+mx.x)/2
    root.location.y -= (mn.y+mx.y)/2
    root.location.z -= mn.z
    bpy.context.view_layer.update()
    mn,mx=bbox_world(mesh)
    zc=(mn.z+mx.z)/2
    # targets at hips, relative to model bbox
    targets={'L': (0.20, -0.02, 0.62), 'R': (-0.20, -0.02, 0.62)}
    pose_arms(arm, targets)
    bpy.context.view_layer.update()
    cam.location=(0,-3.6,zc)
    look_at(cam,(0,0,zc))
    scene.render.filepath=os.path.join(OUT,f"preview_pose_{tag}.png")
    bpy.ops.render.render(write_still=True)
    print("WROTE",scene.render.filepath)

run("dele", DELE)

