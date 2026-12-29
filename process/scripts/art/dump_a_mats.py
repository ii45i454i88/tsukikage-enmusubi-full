import sys
sys.path.insert(0, r"D:\galagame\_art\render")
from pmx import PMXReader
m = PMXReader(r"D:\galagame\Game\Assets\Resources\Models\heroine_a_pmx.bytes")
print("materials:", len(m.materials), "textures:", len(m.textures))
for i, mat in enumerate(m.materials):
    d = mat.get("diffuse", (1,1,1,1))
    print(i, "|", mat.get("name_jp"), "| tex=", mat.get("texture"), "| a=%.2f" % d[3], "| rgb=(%.2f,%.2f,%.2f)" % (d[0],d[1],d[2]), "| faces=", mat.get("surface_count"))
print("--- textures ---")
for i, t in enumerate(m.textures[:40]):
    print(i, t)
