import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module="bl_ext.blender_org.mmd_tools")
t=bpy.ops.mmd_tools.import_model.get_rna_type().properties['types']
for i in t.enum_items:
    print("ITEM", i.identifier, i.name)
