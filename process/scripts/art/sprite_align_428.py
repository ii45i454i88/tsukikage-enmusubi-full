# -*- coding: utf-8 -*-
"""V4.2.8：在 V4.2.7 的对齐基础上把人物显示高度等比压低 12%（不变形、脚底与水平中心不动）。
原版：人物高占画面 70.4%、脚底 85.5%、水平居中；新：人物高占画面约 62.0%、脚底 85.5%、水平居中。
输出仍为 1500x2250 RGBA，与既有 .meta 的导入尺寸保持一致。"""
from PIL import Image
import numpy as np, os

SRC = r"D:\galagame\_art\v427_rgba"
DST = r"D:\galagame\_art\v428_final"
os.makedirs(DST, exist_ok=True)
EXPRS = ["normal", "smile", "shy", "surprise", "side", "blink"]

FRAC_H_OLD = 0.704
HEIGHT_SCALE = 0.88              # 显示高度 ×0.88（约压低 12%）
FRAC_H = FRAC_H_OLD * HEIGHT_SCALE   # ≈ 0.6195
FRAC_BOTTOM = 0.855
FRAC_CX = 0.5

def bbox_of(im):
    a = np.asarray(im.getchannel("A"))
    ys, xs = np.where(a > 12)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1

for who in ["shio", "sui"]:
    for e in EXPRS:
        im = Image.open(os.path.join(SRC, f"{who}_{e}.png")).convert("RGBA")
        W0, H0 = im.size  # 1254 x 1881
        l, t, r, b = bbox_of(im)
        h = b - t; w = r - l; cx = (l + r) / 2.0
        targetH = FRAC_H * H0
        targetBottom = FRAC_BOTTOM * H0
        targetCX = FRAC_CX * W0
        scale = targetH / float(h)          # 等比缩放：宽高用同一系数，不变形
        nw, nh = int(round(W0 * scale)), int(round(H0 * scale))
        rim = im.resize((nw, nh), Image.LANCZOS)
        dx = int(round(targetCX - cx * scale))
        dy = int(round(targetBottom - b * scale))
        canvas = Image.new("RGBA", (W0, H0), (0, 0, 0, 0))
        canvas.paste(rim, (dx, dy))
        final = canvas.resize((1500, 2250), Image.LANCZOS)
        arr = np.asarray(final).copy()
        arr[arr[:, :, 3] < 6] = (0, 0, 0, 0)
        Image.fromarray(arr, "RGBA").save(os.path.join(DST, f"{who}_{e}.png"))
        print(f"{who}_{e}: scale={scale:.3f} 人物高占{h*scale/H0*100:.1f}% 宽占{w*scale/W0*100:.1f}% 脚底{ (t*scale + targetBottom - b*scale + nh) / H0*100:.1f}%")

# 预览：左=旧版(normal) 右=新版 6 表情，同为 1500x2250 缩略
for who in ["shio", "sui"]:
    cw, ch = 250, 375
    sheet = Image.new("RGB", (cw * 7, ch), (110, 160, 190))
    old = Image.open(os.path.join(r"D:\galagame\GameWeb\Assets\Resources\Char", f"{who}_normal.png")).convert("RGBA").resize((cw, ch), Image.LANCZOS)
    sheet.paste(old, (0, 0), old)
    for i, e in enumerate(EXPRS):
        im = Image.open(os.path.join(DST, f"{who}_{e}.png")).convert("RGBA").resize((cw, ch), Image.LANCZOS)
        sheet.paste(im, ((i + 1) * cw, 0), im)
    sheet.save(os.path.join(DST, f"_preview_{who}.png"))
print("done")