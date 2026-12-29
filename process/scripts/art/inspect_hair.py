import bpy
p=r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx'
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools'); bpy.ops.mmd_tools.import_model(filepath=p,scale=0.08,types={'MESH','ARMATURE'},clean_model=True,remove_doubles=False,rename_bones=True,use_mipmap=True)
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
for name in ['发','发+','目影','发饰']:
    mat=bpy.data.materials.get(name)
    if not mat: continue
    print('MAT',name,'diffuse',mat.mmd_material.diffuse_color if hasattr(mat,'mmd_material') else None)
    for n in mat.node_tree.nodes:
        print(' NODE',n.type,n.name, getattr(n,'image',None).name if n.type=='TEX_IMAGE' and n.image else '')
