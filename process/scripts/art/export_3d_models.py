import bpy, os, time

MODELS = {
    'heroine_a': r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx',
    'heroine_b': r'D:\galagame\_newmodels\安魂曲\anmix.pmx',
}
OUT = r'D:\galagame\Game\Assets\Resources\Models'
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')

for key, path in MODELS.items():
    while bpy.data.objects:
        bpy.data.objects.remove(bpy.data.objects[0], do_unlink=True)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m, do_unlink=True)
    for a in list(bpy.data.armatures): bpy.data.armatures.remove(a, do_unlink=True)
    before = set(bpy.data.objects)
    bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08,
        types={'MESH','ARMATURE'}, clean_model=True,
        remove_doubles=False, rename_bones=True, use_mipmap=True)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    arms = [o for o in new if o.type == 'ARMATURE']
    print('EXPORT', key, 'meshes', len(meshes), 'arms', len(arms))
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes + arms:
        o.hide_set(False)
        o.hide_viewport = False
        o.select_set(True)
    if arms:
        bpy.context.view_layer.objects.active = arms[0]
    out = os.path.join(OUT, key + '.glb')
    bpy.ops.export_scene.gltf(
        filepath=out,
        export_format='GLB',
        use_selection=True,
        export_apply=False,
        export_animations=False,
        export_skins=True,
        export_morph=False,
        export_yup=True,
        export_cameras=False,
        export_lights=False,
        export_extras=False,
        export_texcoords=True,
        export_normals=True,
        export_materials='EXPORT',
    )
    print('WROTE', out, os.path.getsize(out))
