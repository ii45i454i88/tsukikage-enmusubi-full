import bpy, os
from mathutils import Vector

root=r"D:\galagame\_newmodels"
cands=[]
for dp,_,fs in os.walk(root):
    for f in fs:
        if f.lower().endswith('.pmx'):
            p=os.path.join(dp,f)
            sz=os.path.getsize(p)
            if sz>3_000_000:
                cands.append((sz,p))
cands.sort()
for sz,p in cands:
    print("CAND", sz, p)
# 德蕾琪娜皮肤 = 3,745,107; 安魂曲 = 3,973,724
pick_dele=[p for sz,p in cands if 3_700_000 < sz < 3_800_000][0]
pick_an=[p for sz,p in cands if 3_900_000 < sz < 4_000_000][0]
pmxs=[(pick_dele,"dele"),(pick_an,"anmix")]

bpy.ops.wm.read_factory_settings(use_empty=True)
try:
    bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
except Exception as e:
    print("ENABLE_ERR", e)
for path, tag in pmxs:
    print("=== IMPORT", tag, path)
    before=set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08, types={'MESH','ARMATURE'}, clean_model=True, remove_doubles=False, rename_bones=True)
    new=[o for o in bpy.data.objects if o not in before]
    for o in new:
        if o.type=='ARMATURE':
            print("ARM", tag, o.name, "bones", len(o.data.bones))
            for b in o.data.bones:
                if any(k in b.name for k in ['腕','ひじ','肩','首','頭','上半身','下半身','足','ひざ']):
                    print("BONE", b.name)
        if o.type=='MESH':
            print("MESH", tag, o.name, "verts", len(o.data.vertices), "dims", tuple(round(v,3) for v in o.dimensions), "loc", tuple(round(v,3) for v in o.location))
            if o.data.shape_keys:
                print("MORPHS", [k.name for k in o.data.shape_keys.key_blocks][:80])
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
