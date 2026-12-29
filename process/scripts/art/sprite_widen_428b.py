# -*- coding: utf-8 -*-
"""V4.2.8 立绘加宽：在 v428_final（人物已降高 12%，1500x2250 RGBA）基础上只做水平拉伸。
- 左侧角色 小穗（sui）：宽度 ×1.10（+10%）
- 右侧角色 泠鸢（shio）：宽度 ×1.18（+18%）
以画布竖直中心线 x=750 为轴左右对称加宽；高度、脚底位置、水平中心均不变；不变更表情对齐关系。
做法：整幅图横向重采样到 1500×f 宽，再居中裁回 1500×2250（人物两侧留白充足，不会被裁到）。
"""
from PIL import Image
import numpy as np, os

SRC = r"D:\galagame\_art\v428_final"
DST = r"D:\galagame\_art\v429_final"
os.makedirs(DST, exist_ok=True)

EXPRS = ["normal", "smile", "shy", "surprise", "side", "blink"]
FACTOR = {"sui": 1.10, "shio": 1.18}   # 左：小穗 +10%；右：泠鸢 +18%

def bbox_of(im):
    a = np.asarray(im.getchannel("A"))
    ys, xs = np.where(a > 12)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1

W, H = 1500, 2250
for who, f in FACTOR.items():
    for e in EXPRS:
        im = Image.open(os.path.join(SRC, f"{who}_{e}.png")).convert("RGBA")
        assert im.size == (W, H), im.size
        l0, t0, r0, b0 = bbox_of(im)
        nw = int(round(W * f))
        wide = im.resize((nw, H), Image.LANCZOS)       # 仅水平方向拉伸
        dx = (nw - W) // 2
        out = wide.crop((dx, 0, dx + W, H))
        arr = np.asarray(out).copy()
        arr[arr[:, :, 3] < 6] = (0, 0, 0, 0)
        Image.fromarray(arr, "RGBA").save(os.path.join(DST, f"{who}_{e}.png"))
        l1, t1, r1, b1 = bbox_of(Image.fromarray(arr, "RGBA"))
        w0, w1 = r0 - l0, r1 - l1
        print(f"{who}_{e}: 宽 {w0}->{w1} ({w1/w0:.3f}x, 占画幅 {w1/W*100:.1f}%) "
              f"bbox x[{l1},{r1}] 余量 左{l1}/右{W-1-r1}  高 {b1-t1}({(b1-t1)/H*100:.1f}%) 顶{t1} 底{b1}9")

# 对比预览：每行 = 旧(左) + 新(右)，1500→缩略 250x375
cw, ch = 250, 375
for who, f in FACTOR.items():
    sheet = Image.new("RGB", (cw * len(EXPRS), ch * 2), (110, 160, 190))
    for i, e in enumerate(EXPRS):
        old = Image.open(os.path.join(SRC, f"{who}_{e}.png")).convert("RGBA").resize((cw, ch), Image.LANCZOS)
        new = Image.open(os.path.join(DST, f"{who}_{e}.png")).convert("RGBA").resize((cw, ch), Image.LANCZOS)
        sheet.paste(old, (i * cw, 0), old)
        sheet.paste(new, (i * cw, ch), new)
    sheet.save(os.path.join(DST, f"_preview_{who}.png"))
print("done")