from PIL import Image
import numpy as np, os
base = r"D:\galagame\_art\v427_rgba"
exprs = ["normal","smile","shy","surprise","side","blink"]
for who in ["shio", "sui"]:
    cw, ch = 300, 450
    sheet = Image.new("RGB", (cw*6, ch), (40, 70, 90))
    for i, e in enumerate(exprs):
        im = Image.open(os.path.join(base, f"{who}_{e}.png")).convert("RGBA")
        a = np.asarray(im.getchannel("A"))
        print(f"{who}_{e}: size={im.size} alpha0={(a==0).mean()*100:.1f}% alpha255={(a==255).mean()*100:.1f}%")
        im2 = im.resize((cw, int(im.height*cw/im.width)), Image.LANCZOS)
        sheet.paste(im2, (i*cw, 0), im2)
    sheet.save(os.path.join(base, f"_preview_{who}.png"))
