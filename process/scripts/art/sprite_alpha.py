from PIL import Image
for n in ["shio_normal", "sui_normal", "shio_blink"]:
    im = Image.open(r"D:\galagame\GameWeb\Assets\Resources\Char" + "\\" + n + ".png")
    print(n, im.mode, im.size)
    rgba = im.convert("RGBA")
    a = rgba.getchannel("A")
    print("  alpha extrema:", a.getextrema(), " corner:", rgba.getpixel((2,2)), " (750,100):", rgba.getpixel((750,100)))
    # alpha 分布
    hist = a.histogram()
    print("  alpha=0:", hist[0], " alpha=255:", hist[255], " others:", sum(hist[1:255]))
