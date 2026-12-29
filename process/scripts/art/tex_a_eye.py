from PIL import Image
p = r"D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex\材质.png"
im = Image.open(p).convert("RGBA")
w,h = im.size
print("size", w, h)
im.resize((1536,512), Image.LANCZOS).save(r"D:\galagame\_art\tex_a_eye_small.png")
a = im.split()[3]
px = list(a.getdata()); n = len(px)
print("alpha min=%d max=%d avg=%.1f  zero=%d (%.1f%%)" % (min(px), max(px), sum(px)/n, sum(1 for v in px if v==0), sum(1 for v in px if v==0)/n*100))
