# -*- coding: utf-8 -*-
import sys, os
sys.path.insert(0, r"D:\galagame\_art\render")
import numpy as np
from pmx import PMXReader

p = r"D:\galagame\_models\v42\a\2003.pmx"
pmx = PMXReader(p)
faces = pmx.faces.reshape(-1, 3)

off = 0
targets = []
for i, m in enumerate(pmx.materials):
    cnt = m['surface_count'] // 3
    name = m['name_jp']
    if ("瞳" in name) or ("目" in name) or ("eye" in name.lower()) or ("iris" in name.lower()):
        targets.append((i, name, off, cnt))
    off += cnt

print("targets:", [(t[0], t[1], t[3]) for t in targets])

for i, name, off, cnt in targets:
    tri = faces[off:off + cnt]
    idx = np.unique(tri)
    pos = pmx.positions[idx]
    uv = pmx.uvs[idx]
    print("\n=== mat %d %s tris=%d verts=%d tex=%s" % (i, name, cnt, len(idx), pmx.materials[i]['texture']))
    print("  uv u[%.4f,%.4f] v[%.4f,%.4f]" % (uv[:, 0].min(), uv[:, 0].max(), uv[:, 1].min(), uv[:, 1].max()))
    print("  pos x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]" % (
        pos[:, 0].min(), pos[:, 0].max(), pos[:, 1].min(), pos[:, 1].max(), pos[:, 2].min(), pos[:, 2].max()))
    for s, lab in ((-1, "LEFT(x<0)"), (1, "RIGHT(x>0)")):
        mask = (pos[:, 0] * s) > 0.001
        if mask.sum() == 0:
            continue
        u2 = uv[mask]
        p2 = pos[mask]
        print("  %s verts=%d u[%.4f,%.4f] v[%.4f,%.4f] x[%.2f,%.2f] y[%.2f,%.2f] z[%.2f,%.2f]" % (
            lab, mask.sum(), u2[:, 0].min(), u2[:, 0].max(), u2[:, 1].min(), u2[:, 1].max(),
            p2[:, 0].min(), p2[:, 0].max(), p2[:, 1].min(), p2[:, 1].max(), p2[:, 2].min(), p2[:, 2].max()))
    us = np.unique(np.round(uv[:, 0], 3))
    vs = np.unique(np.round(uv[:, 1], 3))
    print("  unique u(%d):" % len(us), us[:15])
    print("  unique v(%d):" % len(vs), vs[:15])

