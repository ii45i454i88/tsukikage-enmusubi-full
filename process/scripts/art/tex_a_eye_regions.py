# -*- coding: utf-8 -*-
import numpy as np
from PIL import Image

p = r'D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex\材质.png'
im = Image.open(p).convert('RGBA')
a = np.asarray(im).astype(np.float32)
h, w = a.shape[:2]
print('tex', w, h)

regions = {
    '瞳':   (0.006, 0.097, 0.020, 0.295),
    '五官': (0.125, 0.277, 0.033, 1.000),
    '高光': (0.202, 0.304, 0.166, 0.485),
    '睫毛': (0.024, 0.125, 0.369, 0.915),
}
for name, (u0, u1, v0, v1) in regions.items():
    x0, x1 = int(u0 * w), int(u1 * w)
    # Unity v 向上；PIL 行 0 在上，所以 v=1 对应 row 0
    y0, y1 = int((1 - v1) * h), int((1 - v0) * h)
    sub = a[y0:y1, x0:x1]
    al = sub[:, :, 3] / 255.0
    tot = al.size
    hi = (al > 0.9).sum()
    mid = ((al > 0.3) & (al <= 0.9)).sum()
    lo = (al <= 0.3).sum()
    rgb = sub[:, :, :3]
    opaque_rgb = rgb[al > 0.9]
    if len(opaque_rgb) == 0:
        opaque_rgb = rgb.reshape(-1, 3)
    print('%-3s rect px=%4dx%-4d  alpha>0.9 %.1f%%  0.3-0.9 %.1f%%  <=0.3 %.1f%%  avgRGB(opaque)=(%.0f,%.0f,%.0f)' % (
        name, x1 - x0, y1 - y0, 100.0 * hi / tot, 100.0 * mid / tot, 100.0 * lo / tot,
        opaque_rgb[:, 0].mean(), opaque_rgb[:, 1].mean(), opaque_rgb[:, 2].mean()))

# 导出各区域缩略，便于直接看
for name, (u0, u1, v0, v1) in regions.items():
    x0, x1 = int(u0 * w), int(u1 * w)
    y0, y1 = int((1 - v1) * h), int((1 - v0) * h)
    sub = Image.open(p).convert('RGBA').crop((x0, y0, x1, y1))
    bg = Image.new('RGBA', sub.size, (30, 30, 30, 255))
    bg.alpha_composite(sub)
    bg = bg.convert('RGB')
    s = 3 if sub.width < 400 else 1
    bg = bg.resize((sub.width * s, sub.height * s), Image.LANCZOS)
    bg.save(r'D:\galagame\_art\tex_a_%s.png' % name)
print('saved regions')
