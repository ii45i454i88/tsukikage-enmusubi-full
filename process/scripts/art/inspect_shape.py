import bpy, os
root=r"D:\galagame\_newmodels"
cands=[]
for dp,_,fs in os.walk(root):
    for f in fs:
        if f.lower().endswith('.pmx'):
            p=os.path.join(dp,f); sz=os.path.getsize(p)
            if sz>3_000_000: cands.append((sz,p))
pick_dele=[p for sz,p in cands if 3_700_000 < sz < 3_800_000][0]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
bpy.ops.mmd_tools.import_model(filepath=pick_dele, scale=0.08, types={'MESH','ARMATURE','MORPHS'}, clean_model=True, remove_doubles=False, rename_bones=True)
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, "shapekeys", bool(getattr(o.data,'shape_keys',None)) if o.type=='MESH' else '')
    if o.type=='MESH' and o.data.shape_keys:
        print("  keys", [k.name for k in o.data.shape_keys.key_blocks])
    if o.type=='MESH':
        print("  mods", [(m.name,m.type) for m in o.modifiers])
for a in bpy.data.armatures:
    print("ARMdata", a.name, "pose_position", a.pose_position)
    for pb in a.pose.bones:
        pass

