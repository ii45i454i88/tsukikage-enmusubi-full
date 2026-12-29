import bpy
print("ADDONS", [a.module for a in bpy.context.preferences.addons])
print("HAS_IMPORT", hasattr(bpy.ops.mmd_tools, "import_model"))
if hasattr(bpy.ops.mmd_tools, "import_model"):
    print(bpy.ops.mmd_tools.import_model.get_rna_type().description)
    for p in bpy.ops.mmd_tools.import_model.get_rna_type().properties:
        print("PROP", p.identifier, p.type)
