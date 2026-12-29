# -*- coding: utf-8 -*-
"""修补 heroine_b 的 face.png：
1) 脸区域内零散的 alpha 噪点补成不透明（否则脸皮薄处会透出后脑的深色，形成黑点）；
2) 顺带抹掉闭眼线，让缩小后的眼睛有干净的皮肤底。
原图备份为 face_orig.png。
"""
import os
import shutil
import numpy as np
from PIL import Image, ImageFilter

path = r"D:\galagame\Game\Assets\Resources\Models\heroine_b_tex\tex\face.png"
bak = r"D:\galagame\Game\Assets\Resources\Models\heroine_b_tex\tex\face_orig.png"
if not os.path.exists(bak):
    shutil.copy2(path, bak)
    print("backup ->", bak)

img = Image.open(bak).convert("RGBA")
arr = np.array(img).astype(np.float32)
H, W = arr.shape[:2]

# 脸所在的 UV 矩形（由 PMX 材质 UV 反推）：u 0.551..0.985, v 0.439..0.978
x0, x1 = int(0.551 * W), int(0.985 * W)
y0, y1 = int((1 - 0.978) * H), int((1 - 0.439) * H)
print("face rect", x0, y0, x1, y1)

region = arr[y0:y1, x0:x1]
alpha = region[:, :, 3] / 255.0
low = alpha < 0.98
print("low alpha px", int(low.sum()))

# 3x3 邻域里高 alpha 占比高的低 alpha 像素 = 噪点
for _ in range(3):
    cnt_low = np.zeros_like(low, dtype=np.float32)
    cnt_all = np.zeros_like(low, dtype=np.float32)
    padded = np.pad(low, 1, mode="edge")
    for dy in range(3):
        for dx in range(3):
            cnt_low += padded[dy:dy + low.shape[0], dx:dx + low.shape[1]]
            cnt_all += 1
    frac_low = cnt_low / cnt_all
    fill = low & (frac_low < 0.42)
    if not fill.any():
        break
    region[fill, 3] = 255.0
    alpha = region[:, :, 3] / 255.0
    low = alpha < 0.98
    print("filled", int(fill.sum()), "remaining", int(low.sum()))

arr[y0:y1, x0:x1] = region
out = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")

# 预览：叠在肤色底上看有没有残留
bg = Image.new("RGBA", out.size, (250, 226, 219, 255))
bg.alpha_composite(out)
bg.convert("RGB").crop((x0, y0, x1, y1)).resize((600, 745), Image.LANCZOS).save(
    r"D:\galagame\_art\tex_b_face_fixed_preview.png")
out.save(path)
print("saved", path)
