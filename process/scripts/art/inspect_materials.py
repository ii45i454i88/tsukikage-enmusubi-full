import bpy
p=r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')
bpy.ops.mmd_tools.import_model(filepath=p,scale=0.08,types={'MESH','ARMATURE'},clean_model=True,remove_doubles=False,rename_bones=True,use_mipmap=True)
mesh=next(o for o in bpy.data.objects if o.type=='MESH')
for mat in mesh.data.materials[:5]:
    print('MAT',mat.name)
    print('mmd?',hasattr(mat,'mmd_material'))
    if hasattr(mat,'mmd_material'):
        mm=mat.mmd_material
        for prop in ['base_texture','sphere_texture','toon_texture','diffuse_color','ambient_color','specular_color','alpha']:
            try: print(' ',prop,getattr(mm,prop))
            except Exception as e: print(' ',prop,'ERR',e)
    if mat.use_nodes:
        for n in mat.node_tree.nodes:
            if n.type=='TEX_IMAGE':
                print('  IMG',n.name, n.image.name if n.image else None, n.image.filepath if n.image else None)
