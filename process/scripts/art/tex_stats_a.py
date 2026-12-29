from PIL import Image
import os
base = r"D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex"
files = ["材质.001.png","N00_000_00_Face_00_SKIN (Instance).png","材质.009.png","材质.007.png","N00_000_00_FaceMouth_00_FACE (Instance).png","材质.png"]
for f in files:
    p = os.path.join(base, f)
    if not os.path.exists(p):
        print(f, "MISSING"); continue
    im = Image.open(p).convert("RGBA")
    w,h = im.size
    px = list(im.getdata())
    n = len(px)
    step = max(1, n // 20000)
    rs=gs=bs=aa=0; cnt=0; amin=255; amax=0
    for i in range(0, n, step):
        r,g,b,a = px[i]
        rs+=r; gs+=g; bs+=b; aa+=a; cnt+=1
        amin=min(amin,a); amax=max(amax,a)
    print("%-46s %dx%d  avgRGB=(%d,%d,%d) avgA=%d  A=%d..%d" % (f, w, h, rs/cnt, gs/cnt, bs/cnt, aa/cnt, amin, amax))
