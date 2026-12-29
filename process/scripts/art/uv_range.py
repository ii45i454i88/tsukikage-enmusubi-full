import sys
sys.path.insert(0, r"D:\galagame\_art\render")
from pmx import PMXReader
import numpy as np
for name, path in [("A", r"D:\galagame\Game\Assets\Resources\Models\heroine_a_pmx.bytes"),
                   ("B", r"D:\galagame\Game\Assets\Resources\Models\heroine_b_pmx.bytes")]:
    m = PMXReader(path)
    uv = np.asarray(m.uvs, dtype=np.float32)
    print(name, "uv min=", uv.min(axis=0), "max=", uv.max(axis=0), "n=", len(uv))
    print("  u<0:", int((uv[:,0] < -0.001).sum()), " v<0:", int((uv[:,1] < -0.001).sum()), " v>0.5:", int((uv[:,1] > 0.5).sum()))
