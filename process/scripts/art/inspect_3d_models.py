import bpy, os

MODELS = {
    'A': r'D:\galagame\_newmodels\clean\德蕾琪娜\德蕾琪娜\德蕾琪娜.pmx',
    'B': r'D:\galagame\_newmodels\安魂曲\anmix.pmx',
}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')
for key, path in MODELS.items():
    before = set(bpy.data.objects)
    try:
        bpy.ops.mmd_tools.import_model(filepath=path, scale=0.08,
            types={'MESH','ARMATURE','MORPHS'}, clean_model=True,
            remove_doubles=False, rename_bones=True, use_mipmap=True)
    except Exception as e:
        print('IMPORT_ERROR', key, e)
        continue
    new = [o for o in bpy.data.objects if o not in before]
    print('MODEL', key, 'objects', [(o.name, o.type) for o in new])
    for o in new:
        if o.type == 'ARMATURE':
            print('BONES', key, len(o.data.bones))
            print('BONE_NAMES', key, [b.name for b in o.data.bones][:80])
        if o.type == 'MESH':
            print('MESH', key, o.name, 'verts', len(o.data.vertices), 'polys', len(o.data.polygons), 'shape_keys', bool(o.data.shape_keys))
            print('MATERIALS', key, [m.name for m in o.data.materials])
    for o in list(new):
        bpy.data.objects.remove(o, do_unlink=True)
