from PIL import Image
import os
a = Image.open(r"D:\galagame\GameWeb\Assets\Resources\Char\shio_normal.png")
print("orig", a.size, a.mode)
b = Image.open(r"D:\galagame\_art\v427_sprites\shio_normal.png")
print("new", b.size, b.mode)
def bbox(im):
    rgb = im.convert("RGB")
    # 非白像素
    from PIL import ImageChops
    bg = Image.new("RGB", im.size, (255,255,255))
    diff = ImageChops.difference(rgb, bg)
    return diff.convert("L").point(lambda v: 255 if v > 18 else 0).getbbox()
for n in ["shio_normal","shio_smile","shio_blink","sui_normal","sui_smile","sui_blink"]:
    o = Image.open(r"D:\galagame\GameWeb\Assets\Resources\Char" + "\\" + n + ".png")
    nw = Image.open(r"D:\galagame\_art\v427_sprites" + "\\" + n + ".png")
    print(n, "orig bbox", bbox(o), "| new bbox", bbox(nw))
