import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r"D:\bl\end2.blend")
sc=bpy.context.scene
cam=sc.camera
print("CAMTYPE", cam.data.type, "lens", cam.data.lens, "ortho", cam.data.ortho_scale)
print("CAMROT", tuple(round(v,3) for v in cam.rotation_euler), "loc", tuple(round(v,3) for v in cam.location))
for name in ["面光"]:
    o=bpy.data.objects.get(name)
    if o:
        l=o.data
        print("LIGHT", name, l.type, l.energy, l.color[:], "size", getattr(l,'size',None), "loc", tuple(round(v,3) for v in o.location), "rot", tuple(round(v,3) for v in o.rotation_euler))
print("WORLD", sc.world.color[:] if sc.world else None, sc.world.use_nodes if sc.world else None)
print("FILM", sc.render.film_transparent, "VIEW", sc.view_settings.view_transform, sc.view_settings.look)
print("EEVEE", getattr(sc.eevee,'taa_render_samples',None))
print("RANGE", sc.frame_start, sc.frame_end, "fps", sc.render.fps)
for o in bpy.data.objects:
    if o.type=='MESH' and o.name.endswith('_mesh'):
        print("MODEL", o.name, "dims", tuple(round(v,3) for v in o.dimensions), "bbox", tuple(round(v,3) for v in o.location))
        print("MATS", [m.name for m in o.data.materials])
for m in bpy.data.materials:
    if m.use_nodes:
        print("MAT", m.name, "blend", m.blend_method if hasattr(m,'blend_method') else None)
