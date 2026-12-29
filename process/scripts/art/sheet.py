# -*- coding: utf-8 -*-
import os
from PIL import Image, ImageDraw

src = r"D:\galagame\_art\actions"
order = ["angry","behind","blush","bow","chest","clap","cover","crossarm","cry","fist",
         "grab","hair","handhold","happy","headpat","hug","kick","kiss","kneel","lap",
         "lean","lie","listen","look","nod","point","pose","pray","reach","recoil",
         "run","sad","shake","shoulder","shrug","shy","sigh","sit","smile","stand",
         "stomp","stroke","surprise","surprised","think","tiptoe","touch","tremble",
         "turn","walk","wave"]
cw, ch = 200, 248
cols = 7
for who in ("sui", "shio"):
    files = []
    for a in order:
        p = os.path.join(src, who + "_" + a + ".png")
        if os.path.exists(p):
            files.append((a, p))
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cw, rows * ch), (245, 245, 248))
    d = ImageDraw.Draw(sheet)
    for i, (a, p) in enumerate(files):
        im = Image.open(p).convert("RGB").resize((cw, ch - 18), Image.LANCZOS)
        x = (i % cols) * cw
        y = (i // cols) * ch
        sheet.paste(im, (x, y + 18))
        d.text((x + 4, y + 3), a, fill=(20, 20, 20))
    out = r"D:\galagame\_art\sheet_" + who + ".png"
    sheet.save(out)
    print(out, sheet.size, len(files))
