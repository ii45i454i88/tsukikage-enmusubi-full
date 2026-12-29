from PIL import Image
p = r"D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex\材质.009.png"
im = Image.open(p).convert("RGBA")
w,h = im.size
print("size", w, h)
for name, box in [("left",(0,0,w//3,h)), ("mid",(w//3,0,2*w//3,h)), ("right",(2*w//3,0,w,h))]:
    crop = im.crop(box)
    a = crop.split()[3]
    px = list(a.getdata()); n=len(px)
    print(name, "alpha min=%d max=%d avg=%.1f  <26 count=%d (%.1f%%)" % (min(px), max(px), sum(px)/n, sum(1 for v in px if v<26), sum(1 for v in px if v<26)/n*100))
im.resize((1536,512), Image.LANCZOS).save(r"D:\galagame\_art\tex_a_009_small.png")
print("saved")
