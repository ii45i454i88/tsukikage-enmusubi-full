import bpy, os, math
from mathutils import Vector

DELE = r"D:\galagame\_newmodels\clean\德蕾琪娜皮肤\德蕾琪娜皮肤\德蕾琪娜皮肤.pmx"
OUT = r"D:\galagame\_art\expr"
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
scene=bpy.context.scene
try: scene.render.engine='BLENDER_EEVEE_NEXT'
except Exception: scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=512; scene.render.resolution_y=768
scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG'; scene.render.image_settings.color_mode='RGBA'
scene.view_settings.view_transform='AgX'; scene.view_settings.look='None'; scene.view_settings.exposure=-0.55
if hasattr(scene,'eevee'):
    try: scene.eevee.taa_render_samples=16
    except Exception: pass
world=bpy.data.worlds.new('W'); scene.world=world; world.use_nodes=True
bg=world.node_tree.nodes.get('Background'); bg.inputs[0].default_value=(0.75,0.78,0.85,1); bg.inputs[1].default_value=0.25

cam_data=bpy.data.cameras.new('Cam'); cam=bpy.data.objects.new('Cam',cam_data); scene.collection.objects.link(cam); scene.camera=cam
cam_data.lens=72
def look_at(o,t):
    d=Vector(t)-o.location; o.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
def add_area(n,loc,en,size,t):
    d=bpy.data.lights.new(n,'AREA'); d.energy=en; d.shape='DISK'; d.size=size
    o=bpy.data.objects.new(n,d); scene.collection.objects.link(o); o.location=loc; look_at(o,t); return o
add_area('key',(-2.2,-3.2,3.0),180,3.2,(0,0,0.8))
add_area('fill',(2.4,-2.6,2.2),90,3.0,(0,0,0.7))
add_area('rim',(0.5,2.8,3.0),130,2.6,(0,0,1.0))

bpy.ops.mmd_tools.import_model(filepath=DELE, scale=0.08, types={'MESH','ARMATURE','MORPHS'}, clean_model=True, remove_doubles=False, rename_bones=True, use_mipmap=True)
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.data.objects if o.type=='MESH' and o.name.endswith('_mesh'))
root=arm.parent
def bbox():
    mw=mesh.matrix_world; pts=[mw @ Vector(c) for c in mesh.bound_box]
    return Vector((min(p.x for p in pts),min(p.y for p in pts),min(p.z for p in pts))), Vector((max(p.x for p in pts),max(p.y for p in pts),max(p.z for p in pts)))
mn,mx=bbox(); root.location.x-=(mn.x+mx.x)/2; root.location.y-=(mn.y+mx.y)/2; root.location.z-=mn.z
bpy.context.view_layer.update()
mn,mx=bbox(); zc=(mn.z+mx.z)/2
cam.location=(0,-3.6,zc); look_at(cam,(0,0,zc))
# arms down, targets parented to armature so they follow root rotation
for side,sx in [('L',1),('R',-1)]:
    pb=arm.pose.bones.get('腕.'+side)
    e=bpy.data.objects.new('aim_'+side,None); scene.collection.objects.link(e); e.parent=arm; e.location=(sx*0.20,-0.02,0.62)
    c=pb.constraints.new('DAMPED_TRACK'); c.target=e; c.track_axis='TRACK_Y'; c.influence=0.9

keys=mesh.data.shape_keys.key_blocks
def reset():
    for k in keys: k.value=0
    arm.pose.bones['頭'].rotation_mode='QUATERNION'
    arm.pose.bones['頭'].rotation_quaternion=(1,0,0,0)
    root.rotation_euler=(0,0,0)

def setm(name,val):
    if name in keys: keys[name].value=val
    else: print('MISSING',name)

def head_tilt(x=0,z=0):
    pb=arm.pose.bones['頭']; pb.rotation_mode='XYZ'; pb.rotation_euler=(math.radians(x),0,math.radians(z))

def shot(name, angle=0, morphs=(), tilt=(0,0)):
    reset()
    for n,v in morphs: setm(n,v)
    if angle: root.rotation_euler[2]=math.radians(angle)
    if tilt!=(0,0): head_tilt(*tilt)
    bpy.context.view_layer.update()
    scene.render.filepath=os.path.join(OUT,name+'.png')
    bpy.ops.render.render(write_still=True)
    print('SHOT',name)

shot('normal')
shot('smile', morphs=[('笑い',0.85),('口角上げ',0.4)])
shot('blink', morphs=[('まばたき',1.0)])
shot('shy', morphs=[('口角上げ',0.45),('下',0.18),('じと目',0.2)], tilt=(7,4))
shot('surprise', morphs=[('びっくり',0.9),('あ',0.45)])
shot('side', angle=20)
