import bpy, sys, json, os

path = r"D:\bl\end2.blend"
bpy.ops.wm.open_mainfile(filepath=path)
print("SCENE", bpy.context.scene.name, "engine", bpy.context.scene.render.engine)
print("RES", bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y)
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, "loc", tuple(round(v,3) for v in o.location), "scale", tuple(round(v,3) for v in o.scale), "parent", o.parent.name if o.parent else None)
print("CAM", bpy.context.scene.camera.name if bpy.context.scene.camera else None)
print("MATS", len(bpy.data.materials))
print("WORLD", bpy.context.scene.world.name if bpy.context.scene.world else None)
