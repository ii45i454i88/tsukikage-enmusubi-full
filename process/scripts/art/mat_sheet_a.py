# -*- coding: utf-8 -*-
import sys, os
sys.path.insert(0, r'D:\galagame\_art\render')
import numpy as np
from PIL import Image, ImageDraw
from pmx import PMXReader

PMX = r'D:\galagame\_models\v42\a\2003.pmx'
ROOT = r'D:\galagame\Game\Assets\Resources\Models\heroine_a_tex'

m = PMXReader(PMX)

bounds = []
start = 0
for mat in m.materials:
    sc = mat['surface_count'] // 3
    bounds.append((start, start + sc))
    start += sc

CELL = 150
cols = 6
rows = (len(m.materials) + cols - 1) // cols
sheet = Image.new('RGB', (cols * CELL, rows * (CELL + 18)), (25, 25, 28))
draw = ImageDraw.Draw(sheet)

cache = {}
for i, mat in enumerate(m.materials):
    a, b = bounds[i]
    tris = m.faces[a:b]
    uv = m.uvs[tris] + np.array([0.0, 1.0], dtype=np.float32)
    u0, u1 = uv[:, :, 0].min(), uv[:, :, 0].max()
    v0, v1 = uv[:, :, 1].min(), uv[:, :, 1].max()
    tname = m.textures[mat['texture']] if 0 <= mat['texture'] < len(m.textures) else None
    cell = Image.new('RGB', (CELL, CELL), (40, 40, 44))
    if tname:
        path = os.path.join(ROOT, tname.replace('/', os.sep))
        if path not in cache:
            try:
                cache[path] = Image.open(path).convert('RGB')
            except Exception:
                cache[path] = None
        tex = cache[path]
        if tex is not None:
            W, H = tex.size
            # UV 外扩 2% 便于看清
            pad = 0.02
            x0 = int(max(0, (u0 - pad)) * W)
            x1 = int(min(1, (u1 + pad)) * W)
            y0 = int(max(0, (1 - v1 - pad)) * H)
            y1 = int(min(1, (1 - v0 + pad)) * H)
            if x1 - x0 > 2 and y1 - y0 > 2:
                crop = tex.crop((x0, y0, x1, y1))
                crop.thumbnail((CELL, CELL), Image.LANCZOS)
                cell.paste(crop, ((CELL - crop.width) // 2, (CELL - crop.height) // 2))
    cx = (i % cols) * CELL
    cy = (i // cols) * (CELL + 18)
    sheet.paste(cell, (cx, cy))
    draw.text((cx + 4, cy + CELL + 3), '%d %s' % (i, mat['name_jp']), fill=(230, 230, 230))

sheet.save(r'D:\galagame\_art\mat_sheet_a.png')
print('saved', sheet.size)
