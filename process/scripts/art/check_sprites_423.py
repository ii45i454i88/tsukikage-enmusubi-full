from PIL import Image
import os, glob
d = r"D:\galagame\Game\Assets\Resources\Char"
files = sorted(glob.glob(os.path.join(d, "*.png")))
print("count =", len(files))
for f in files:
    im = Image.open(f).convert("RGBA")
    w, h = im.size
    bbox = im.split()[3].getbbox()
    if not bbox:
        print(os.path.basename(f), "EMPTY"); continue
    x0, y0, x1, y1 = bbox
    print("%-22s %dx%d  bodyH=%.1f%%  top=%.1f%%  bottom=%.1f%%  cx=%.1f%%  bodyW=%.1f%%" % (
        os.path.basename(f), w, h, (y1-y0)/h*100, y0/h*100, (h-y1)/h*100, (x0+x1)/2/w*100, (x1-x0)/w*100))
