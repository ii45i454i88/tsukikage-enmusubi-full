# -*- coding: utf-8 -*-
import sys
sys.path.insert(0, r"D:\galagame\_art\render")
import numpy as np
from pmx import PMXReader

for tag, path in [("A", r"D:\galagame\Game\Assets\Resources\Models\heroine_a_pmx.bytes"),
                  ("B", r"D:\galagame\Game\Assets\Resources\Models\heroine_b_pmx.bytes")]:
    pmx = PMXReader(path)
    faces = pmx.faces.reshape(-1, 3)
    off = 0
    print("\n########## %s  %s  verts=%d mats=%d" % (tag, path.split("\\")[-1], len(pmx.positions), len(pmx.materials)))
    for i, m in enumerate(pmx.materials):
        cnt = m['surface_count'] // 3
        tri = faces[off:off + cnt]
        off += cnt
        flags = m['flags']
        ds = "DS" if (flags & 0x01) else "  "
        edge = "EDGE" if (flags & 0x10) else "    "
        bbox = ""
        if cnt > 0:
            idx = np.unique(tri)
            p = pmx.positions[idx]
            bbox = "x[%.1f,%.1f] y[%.1f,%.1f] z[%.1f,%.1f]" % (
                p[:, 0].min(), p[:, 0].max(), p[:, 1].min(), p[:, 1].max(), p[:, 2].min(), p[:, 2].max())
        tex = pmx.textures[m['texture']] if 0 <= m['texture'] < len(pmx.textures) else "-"
        print("%2d | %-18s | tex=%-22s | tris=%5d | %s %s | a=%.2f | %s" % (
            i, m['name_jp'][:18], tex.split('/')[-1][:22], cnt, ds, edge, m['diffuse'][3], bbox))
    print("total tris", off)
