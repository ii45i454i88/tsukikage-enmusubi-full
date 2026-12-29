# -*- coding: utf-8 -*-
import sys
sys.path.insert(0, r"D:\galagame\_art\render")
import numpy as np
from pmx import PMXReader

pmx = PMXReader(r"D:\galagame\Game\Assets\Resources\Models\heroine_b_pmx.bytes")
faces = pmx.faces.reshape(-1, 3)
off = 0
eyeMats = {}
for i, m in enumerate(pmx.materials):
    cnt = m['surface_count'] // 3
    tri = faces[off:off + cnt]
    off += cnt
    name = m['name_jp']
    if name in ("眼白", "眼", "高光", "眼高光", "睫眉", "头 左侧", "头 右侧"):
        idx = np.unique(tri)
        uv = pmx.uvs[idx]
        pos = pmx.positions[idx]
        tex = pmx.textures[m['texture']] if 0 <= m['texture'] < len(pmx.textures) else "-"
        eyeMats[name] = dict(uvmin=uv.min(axis=0), uvmax=uv.max(axis=0),
                             xmin=pos[:, 0].min(), xmax=pos[:, 0].max(),
                             ymin=pos[:, 1].min(), ymax=pos[:, 1].max(),
                             tex=tex, tris=cnt, verts=len(idx))
        print("%-8s tex=%-12s tris=%4d u[%.3f,%.3f] v[%.3f,%.3f] x[%.2f,%.2f] y[%.2f,%.2f]" % (
            name, tex.split("\\")[-1], cnt,
            uv[:, 0].min(), uv[:, 0].max(), uv[:, 1].min(), uv[:, 1].max(),
            pos[:, 0].min(), pos[:, 0].max(), pos[:, 1].min(), pos[:, 1].max()))

# 导出 face.png 上「头 左侧」UV 覆盖的区域，便于看清眼部在贴图上的位置
from PIL import Image
img = Image.open(r"D:\galagame\Game\Assets\Resources\Models\heroine_b_tex\tex\face.png").convert("RGBA")
W, H = img.size
for nm in ("头 左侧", "头 右侧"):
    d = eyeMats[nm]
    x0 = int(d['uvmin'][0] * W); x1 = int(d['uvmax'][0] * W)
    y0 = int((1 - d['uvmax'][1]) * H); y1 = int((1 - d['uvmin'][1]) * H)
    print(nm, "tex rect", x0, y0, x1, y1)
crop = img.crop((int(0.55 * W), int(0.15 * H), W, H)).resize((640, 1200), Image.LANCZOS)
crop.save(r"D:\galagame\_art\tex_b_head_rect.png")
print("saved tex_b_head_rect.png", img.size)
