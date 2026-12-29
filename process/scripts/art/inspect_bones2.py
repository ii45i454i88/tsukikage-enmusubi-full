import bpy
MODELS={'A':r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx','B':r'D:\galagame\_newmodels\安魂曲\anmix.pmx'}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')
for k,p in MODELS.items():
    before=set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=p,scale=0.08,types={'MESH','ARMATURE','MORPHS'},clean_model=True,remove_doubles=False,rename_bones=True,use_mipmap=True)
    new=[o for o in bpy.data.objects if o not in before]
    arm=next(o for o in new if o.type=='ARMATURE')
    names=[b.name for b in arm.data.bones]
    print('KEY',k,'TOTAL',len(names))
    for token in ['腕','手','指','肩','首','頭','上半身','下半身','目','口','髪']:
        print(token,[n for n in names if token in n][:40])
    for o in list(new): bpy.data.objects.remove(o,do_unlink=True)
