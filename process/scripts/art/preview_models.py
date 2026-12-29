import bpy, os, math
from mathutils import Vector

ROOT = r"D:\galagame\_newmodels"
OUT = r"D:\galagame\_art"
os.makedirs(OUT, exist_ok=True)

def find_pmx():
    cands=[]
    for dp,_,fs in os.walk(ROOT):
        for f in fs:
            if f.lower().endswith('.pmx'):
                p=os.path.join(dp,f)
                sz=os.path.getsize(p)
                if sz > 3_000_000:
                    cands.append((sz,p))
    cands.sort()
    dele=[p for sz,p in cands if 3_700_000 < sz < 3_800_000][0]
    an=[p for sz,p in cands if 3_900_000 < sz < 4_000_000][0]
    return dele, an

DELE = r"D:\galagame\_newmodels\clean\德蕾琪娜皮肤\德蕾琪娜皮肤\德蕾琪娜皮肤.pmx"
AN = find_pmx()[1]
print("MODELS", DELE, AN)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")

scene = bpy.context.scene
try:
    scene.render.engine = 'BLENDER_EEVEE_NEXT'
except Exception:
    scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 512
scene.render.resolution_y = 768
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.image_settings.color_depth = '8'
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'None'
if hasattr(scene, 'eevee'):
    try: scene.eevee.taa_render_samples = 16
    except Exception: pass

# world ambient
world = bpy.data.worlds.new("W")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get('Background')
bg.inputs[0].default_value = (0.75, 0.78, 0.85, 1)
bg.inputs[1].default_value = 0.55

# camera
cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
cam_data.lens = 50
scene.camera = cam

def look_at(obj, target):
    d = Vector(target) - obj.location
    obj.rotation_euler = d.to_track_quat('-Z','Y').to_euler()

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

add_area("key", (-2.2, -3.2, 3.0), 500, 3.2, (0,0,0.8))
add_area("fill", (2.4, -2.6, 2.2), 260, 3.0, (0,0,0.7))
add_area("rim", (0.5, 2.8, 3.0), 300, 2.6, (0,0,1.0))

def import_model(path):
    before=set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08, types={'MESH','ARMATURE','MORPHS'},
        clean_model=True, remove_doubles=False, rename_bones=True, use_mipmap=True)
    new=[o for o in bpy.data.objects if o not in before]
    arm=next(o for o in new if o.type=='ARMATURE')
    mesh=next(o for o in new if o.type=='MESH' and o.name.endswith('_mesh'))
    root=arm.parent
    return new, arm, mesh, root

def bbox_world(mesh):
    mw=mesh.matrix_world
    pts=[mw @ Vector(c) for c in mesh.bound_box]
    mn=Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx=Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn,mx

def render_model(tag, path, angle=0):
    new, arm, mesh, root = import_model(path)
    mn,mx=bbox_world(mesh)
    print("BOUNDS", tag, tuple(round(v,3) for v in mn), tuple(round(v,3) for v in mx), "root", root.name if root else None)
    # center x/y, feet at z=0
    root.location.x -= (mn.x+mx.x)/2
    root.location.y -= (mn.y+mx.y)/2
    root.location.z -= mn.z
    if angle:
        root.rotation_euler[2] = math.radians(angle)
    bpy.context.view_layer.update()
    mn,mx=bbox_world(mesh)
    zc=(mn.z+mx.z)/2
    h=mx.z-mn.z
    dist = max(3.6, h*2.35)
    cam.location = (0, -dist, zc)
    look_at(cam, (0,0,zc))
    cam_data.lens = 62
    print("FRAME", tag, "h", round(h,3), "zc", round(zc,3), "dist", round(dist,3))
    scene.render.filepath = os.path.join(OUT, f"preview_{tag}.png")
    bpy.ops.render.render(write_still=True)
    print("WROTE", scene.render.filepath)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)

render_model("dele", DELE, 0)
render_model("anmix", AN, 0)
