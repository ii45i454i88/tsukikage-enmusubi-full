# -*- coding: utf-8 -*-
import sys, os
sys.path.insert(0, r'D:\galagame\_art\render')
import numpy as np
from PIL import Image, ImageDraw
from pmx import PMXReader

PMX = r'D:\galagame\_models\v42\a\2003.pmx'
TEX = r'D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex\材质.png'

m = PMXReader(PMX)
base = Image.open(TEX).convert('RGB')
w, h = base.size

# 只取左栏
left = base.crop((0, 0, w // 3, h))
over = left.copy()
draw = ImageDraw.Draw(over, 'RGBA')

bounds = []
start = 0
for mat in m.materials:
    sc = mat['surface_count'] // 3
    bounds.append((start, start + sc))
    start += sc

colors = {
    '瞳': (255, 0, 0, 110),
    '五官': (0, 255, 0, 90),
    '高光': (0, 128, 255, 110),
    '睫毛': (255, 255, 0, 130),
    '脸': (255, 0, 255, 60),
}

W3 = w // 3
for i, mat in enumerate(m.materials):
    name = mat['name_jp']
    if name not in colors:
        continue
    a, b = bounds[i]
    tris = m.faces[a:b]
    uv = m.uvs[tris]
    col = colors[name]
    for t in uv[:1200]:
        pts = []
        for u, v in t:
            x = u * w
            y = (1.0 - (v + 1.0)) * h if v < 0 else (1.0 - v) * h
            pts.append((x, y))
        draw.polygon(pts, fill=col)

over = over.resize((left.width // 2, left.height // 2), Image.LANCZOS)
over.save(r'D:\galagame\_art\uv_overlay_a.png')
print('saved', over.size)
