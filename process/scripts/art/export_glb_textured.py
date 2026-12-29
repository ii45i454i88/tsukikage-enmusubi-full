import bpy, os

SRC = r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx'
OUT = r'D:\galagame\_art\test_a_tex.glb'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')
bpy.ops.mmd_tools.import_model(filepath=SRC, scale=0.08,
    types={'MESH','ARMATURE'}, clean_model=True,
    remove_doubles=False, rename_bones=True, use_mipmap=True)
mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')

for mat in list(mesh.data.materials):
    if mat is None:
        continue
    base_img = None
    if mat.use_nodes:
        for n in mat.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                if n.name.startswith('mmd_base_tex') or base_img is None:
                    base_img = n.image
                    if n.name.startswith('mmd_base_tex'):
                        break
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = 0.72
    bsdf.inputs['Metallic'].default_value = 0.0
    if base_img is not None:
        try: base_img.pack()
        except Exception as e: print('PACK_ERR', mat.name, e)
        tex = nt.nodes.new('ShaderNodeTexImage')
        tex.image = base_img
        nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
        nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
    nt.links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])
    try:
        mat.blend_method = 'BLEND'
    except Exception:
        pass
    print('MAT', mat.name, 'IMG', base_img.name if base_img else None)

bpy.ops.object.select_all(action='DESELECT')
mesh.select_set(True); arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=True,
    export_apply=False, export_animations=False, export_skins=True,
    export_morph=False, export_yup=True, export_cameras=False, export_lights=False,
    export_texcoords=True, export_normals=True, export_materials='EXPORT',
    export_image_format='AUTO')
print('WROTE', OUT, os.path.getsize(OUT))
