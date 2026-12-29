# -*- coding: utf-8 -*-
import os
from PIL import Image, ImageDraw

src = r"D:\galagame\_art\axis"
labels = ["bind", "xp30", "xm30", "yp30", "ym30", "zp30", "zm30"]
cw, ch = 300, 380
sheet = Image.new("RGB", (cw * 4, ch * 2), (245, 245, 248))
d = ImageDraw.Draw(sheet)
for i, a in enumerate(labels):
    p = os.path.join(src, "axis_" + a + ".png")
    if not os.path.exists(p):
        continue
    im = Image.open(p).convert("RGB").resize((cw, ch - 20), Image.LANCZOS)
    x = (i % 4) * cw
    y = (i // 4) * ch
    sheet.paste(im, (x, y + 20))
    d.text((x + 6, y + 4), a, fill=(20, 20, 20))
sheet.save(r"D:\galagame\_art\sheet_axis.png")
print("ok", sheet.size)
