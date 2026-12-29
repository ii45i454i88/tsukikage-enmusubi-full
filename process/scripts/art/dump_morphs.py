import bpy, os
root=r"D:\galagame\_newmodels"
cands=[]
for dp,_,fs in os.walk(root):
    for f in fs:
        if f.lower().endswith('.pmx'):
            p=os.path.join(dp,f); sz=os.path.getsize(p)
            if sz>3_000_000: cands.append((sz,p))
pick_dele=[p for sz,p in cands if 3_700_000 < sz < 3_800_000][0]
pick_an=[p for sz,p in cands if 3_900_000 < sz < 4_000_000][0]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
for path, tag in [(pick_dele,"dele"),(pick_an,"anmix")]:
    before=set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08, types={'MESH','ARMATURE'}, clean_model=True, remove_doubles=False, rename_bones=True)
    new=[o for o in bpy.data.objects if o not in before]
    for o in new:
        if o.type=='MESH' and o.name.endswith('_mesh'):
            print("MESH", tag, o.name)
            if o.data.shape_keys:
                for k in o.data.shape_keys.key_blocks:
                    print("MORPH", k.name)
            else:
                print("NO_SHAPEKEYS")
    for o in new: bpy.data.objects.remove(o, do_unlink=True)
