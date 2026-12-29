# -*- coding: utf-8 -*-
"""为新月冰冰（小穗）单独绘制实心瞳孔贴图 pupil_a.png（512x512 RGBA）。
二次元风格：上深下亮的红紫虹膜、清晰黑瞳孔、大片主高光 + 小副高光，边缘干净。
原模型「瞳」层采样的是贴图空白处（一条 92x281px 白条），虹膜是空的，这张图用来补上。
"""
import numpy as np
from PIL import Image

S = 1024
cx = cy = (S - 1) / 2.0
R = S * 0.480
yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
dx = xx - cx
dy = yy - cy
r = np.sqrt(dx * dx + dy * dy)
t = np.clip(r / R, 0.0, 1.0)
ang = np.arctan2(dy, dx)

# 竖向渐变：上深（受眼睑遮挡）下亮（反光），同时保留径向边缘压暗
STOPS = [
    (0.00, (0x38, 0x0B, 0x1C)),
    (0.26, (0x63, 0x18, 0x35)),
    (0.52, (0x7E, 0x20, 0x40)),
    (0.74, (0x9E, 0x3A, 0x52)),
    (0.90, (0x9A, 0x33, 0x50)),
    (1.00, (0x40, 0x0D, 0x16)),
]
col = np.zeros((S, S, 3), np.float32)
for i in range(len(STOPS) - 1):
    t0, c0 = STOPS[i]
    t1, c1 = STOPS[i + 1]
    m = (t >= t0) & (t <= t1)
    if not m.any():
        continue
    f = ((t[m] - t0) / max(t1 - t0, 1e-6))[:, None]
    col[m] = np.array(c0, np.float32) * (1.0 - f) + np.array(c1, np.float32) * f

# 上半部整体压暗（睫毛/上眼睑投影），二次元眼睛里上半虹膜明显更暗
shadow = np.clip((cy - yy) / (S * 0.50), 0, 1) ** 0.95
col = col * (1.0 - 0.70 * shadow[:, :, None]) + np.array([0x1E, 0x04, 0x0C], np.float32) * (0.70 * shadow[:, :, None])

# 下半部反光弧（水润感），位置低于瞳孔
band = np.exp(-(((yy - (cy + R * 0.50)) / (R * 0.17)) ** 2)) * np.clip(1.0 - np.abs(dx) / (R * 0.78), 0, 1)
col = col * (1.0 - 0.50 * band[:, :, None]) + np.array([0xDA, 0x86, 0x8E], np.float32) * (0.50 * band[:, :, None])

# 实心瞳孔（略小，二次元感），边缘柔化
pr = R * 0.375
pm = 1.0 - np.clip((r - pr * 0.82) / (pr * 0.24), 0, 1)
col = col * (1.0 - pm[:, :, None]) + np.array([0x06, 0x01, 0x05], np.float32) * pm[:, :, None]

# 瞳孔上缘的一点内反光（让瞳孔不死板）
inner = np.exp(-(((yy - (cy - R * 0.16)) / (R * 0.055)) ** 2)) * np.clip(1.0 - np.abs(dx) / (R * 0.22), 0, 1) * np.clip((t - 0.0) / 0.34, 0, 1)
col = col * (1.0 - 0.30 * inner[:, :, None]) + np.array([0x5A, 0x22, 0x30], np.float32) * (0.30 * inner[:, :, None])


def ell(x0, y0, rx, ry, color, strength):
    d = np.sqrt(((xx - x0) / rx) ** 2 + ((yy - y0) / ry) ** 2)
    m = np.clip(1.0 - (d - 0.88) / 0.16, 0, 1)
    return m * strength, np.array(color, np.float32)


# 主高光（左上，大）、副高光（右下，小）、点光
for h in [
    (cx - R * 0.28, cy - R * 0.25, R * 0.235, R * 0.200, (0xFF, 0xFD, 0xF6), 1.00),
    (cx + R * 0.29, cy + R * 0.30, R * 0.085, R * 0.078, (0xFF, 0xF4, 0xEA), 0.85),
    (cx - R * 0.42, cy + R * 0.10, R * 0.050, R * 0.046, (0xFF, 0xEE, 0xEC), 0.60),
]:
    m, rgb = ell(*h)
    col = col * (1.0 - m[:, :, None]) + rgb * m[:, :, None]

alpha = np.clip((1.0 - t) / 0.028, 0, 1) * 255.0
rgba = np.dstack([np.clip(col, 0, 255), alpha]).astype(np.uint8)
img = Image.fromarray(rgba, "RGBA").resize((512, 512), Image.LANCZOS)
out = r"D:\galagame\Game\Assets\Resources\Models\heroine_a_tex\tex\pupil_a.png"
img.save(out)
print("saved", out, img.size)

bg = Image.new("RGBA", (512, 512), (232, 226, 230, 255))
bg.alpha_composite(img)
bg.convert("RGB").save(r"D:\galagame\_art\pupil_a_preview.png")
print("preview saved")

