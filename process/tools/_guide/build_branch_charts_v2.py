# -*- coding: utf-8 -*-
"""《月影缘结》V4.0.0 全剧情分支图册（7页大字号版）。"""
import math
import os
from PIL import Image, ImageDraw, ImageFont

W, H = 3600, 2400
OUT = r'D:\unity\月影缘结-Ver4.0.0\剧情分支图'
os.makedirs(OUT, exist_ok=True)
FONT = r'C:\Windows\Fonts\msyh.ttc'
FONT_B = r'C:\Windows\Fonts\msyhbd.ttc'
FONT_H = r'C:\Windows\Fonts\simhei.ttf'

BG = (247, 243, 235)
INK = (28, 33, 48)
MUTED = (92, 97, 110)
LINE = (216, 207, 192)
PANEL = (255, 252, 247)
WHITE = (255, 255, 255)
SUI = (203, 72, 98)
SUI_L = (252, 230, 234)
SHIO = (30, 137, 135)
SHIO_L = (222, 242, 239)
COMMON = (110, 114, 129)
COMMON_L = (239, 238, 241)
DLC = (102, 86, 192)
DLC_L = (232, 227, 250)
YAN = (162, 51, 73)
YAN_L = (247, 224, 228)
GOLD = (181, 136, 40)
GOOD = (46, 126, 90)
BAD = (178, 53, 53)
NORMAL = (101, 104, 116)
AFTER = (50, 105, 171)
OMK = (139, 91, 156)

_fc = {}


def font(path, size):
    key = (path, size)
    if key not in _fc:
        _fc[key] = ImageFont.truetype(path, size, index=0)
    return _fc[key]


def wrap(d, text, f, max_w):
    lines = []
    for block in str(text).split('\n'):
        cur = ''
        for ch in block:
            w = d.textlength(cur + ch, font=f)
            if w <= max_w or not cur:
                cur += ch
            else:
                lines.append(cur)
                cur = ch
        lines.append(cur)
    return lines


def fit(d, text, max_w, max_h, size=26, color=INK, path=FONT, min_size=12,
        spacing=1.24, align='left', x=0, y=0):
    chosen = None
    lines = None
    for s in range(size, min_size - 1, -1):
        f = font(path, s)
        ls = wrap(d, text, f, max_w)
        lh = int(s * spacing)
        if len(ls) * lh <= max_h:
            chosen, lines = s, ls
            break
    if chosen is None:
        chosen = min_size
        f = font(path, min_size)
        lines = wrap(d, text, f, max_w)
    f = font(path, chosen)
    lh = int(chosen * spacing)
    for i, ln in enumerate(lines):
        tw = d.textlength(ln, font=f)
        dx = x
        if align == 'center':
            dx = x + (max_w - tw) / 2
        elif align == 'right':
            dx = x + (max_w - tw)
        d.text((dx, y + i * lh), ln, font=f, fill=color)
    return chosen, len(lines), len(lines) * lh


def pill(d, x, y, w, h, text, fill, fg=WHITE, size=18, bold=True):
    d.rounded_rectangle((x, y, x + w, y + h), radius=h // 2, fill=fill)
    f = font(FONT_B if bold else FONT, size)
    tw = d.textlength(text, font=f)
    d.text((x + (w - tw) / 2, y + (h - size * 1.2) / 2), text, font=f, fill=fg)


def head(d, a, b, color, size):
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    p1 = (b[0] - size * math.cos(ang - math.pi / 6), b[1] - size * math.sin(ang - math.pi / 6))
    p2 = (b[0] - size * math.cos(ang + math.pi / 6), b[1] - size * math.sin(ang + math.pi / 6))
    d.polygon([b, p1, p2], fill=color)


def arrow(d, p0, p1, color, width=5, size=16, curve=None):
    if curve is None:
        d.line([p0, p1], fill=color, width=width)
    else:
        pts = []
        for i in range(41):
            t = i / 40
            x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * curve[0] + t * t * p1[0]
            y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * curve[1] + t * t * p1[1]
            pts.append((x, y))
        d.line(pts, fill=color, width=width)
        head(d, pts[-2], pts[-1], color, size)
        return
    head(d, p0, p1, color, size)


def page(title, subtitle, pno, tag):
    img = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(img)
    d.ellipse((2700, -500, 3800, 600), fill=(238, 232, 219))
    d.ellipse((2850, -350, 3700, 500), fill=(244, 240, 230))
    d.text((80, 42), 'TSUKIKAGE ENMUSUBI  /  STORY BRANCH MAP', font=font(FONT, 18), fill=(151, 139, 121))
    d.text((78, 72), title, font=font(FONT_H, 54), fill=INK)
    d.text((80, 145), subtitle, font=font(FONT, 25), fill=MUTED)
    d.line((80, 195, 3520, 195), fill=LINE, width=3)
    d.text((80, 2300), '月影缘结  Ver 4.0.0  ·  ' + tag, font=font(FONT, 18), fill=(151, 140, 123))
    d.text((3300, 2300), '%02d / 07' % pno, font=font(FONT_B, 18), fill=(151, 140, 123))
    return img, d


def node(d, x, y, w, h, title, body, accent, fill=PANEL, badge=None,
         ts=30, bs=24, radius=18, tcolor=INK):
    d.rounded_rectangle((x, y, x + w, y + h), radius=radius, fill=fill, outline=accent, width=3)
    d.rectangle((x, y + 12, x + 10, y + h - 12), fill=accent)
    bw = 0
    if badge:
        f = font(FONT_B, 14)
        bw = int(d.textlength(badge, font=f)) + 28
        pill(d, x + w - bw - 14, y + 14, bw, 28, badge, accent, WHITE, 14)
    tw = w - 46 - (bw + 16 if badge else 0)
    _, nt, nh = fit(d, title, tw, h * 0.55, ts, tcolor, FONT_B, 14, 1.16, 'left', x + 24, y + 14)
    by = y + 18 + nh + 10
    fit(d, body, w - 48, h - (by - y) - 18, bs, MUTED, FONT, 11, 1.28, 'left', x + 24, by)
    return (x, y, w, h)


def chapter(d, x, y, w, h, title, body, accent, badge=None):
    return node(d, x, y, w, h, title, body, accent, PANEL, badge, 30, 24)


def ending(d, x, y, w, h, title, eid, cond, kind='good', ts=28, cs=20, desc=None):
    colors = {
        'true': (GOLD, (252, 245, 223)),
        'good': (GOOD, (228, 244, 236)),
        'bad': (BAD, (251, 230, 230)),
        'normal': (NORMAL, (238, 238, 241)),
        'after': (AFTER, (228, 239, 250)),
        'hidden': (YAN, (247, 225, 229)),
        'dlc': (DLC, (235, 231, 250)),
        'omake': (OMK, (240, 229, 244)),
    }
    c, fill = colors.get(kind, (COMMON, COMMON_L))
    d.rounded_rectangle((x, y, x + w, y + h), radius=14, fill=fill, outline=c, width=3)
    d.rectangle((x, y + 8, x + 8, y + h - 8), fill=c)
    fit(d, title, w - 26, h * 0.50, ts, INK, FONT_B, 12, 1.16, 'left', x + 16, y + 8)
    if h >= 300:
        cy = y + 105
        dy = y + 155
    else:
        cy = y + 48
        dy = y + 78
    fit(d, eid + '  ·  ' + cond, w - 26, h * 0.42, cs, MUTED, FONT, 10, 1.2, 'left', x + 16, cy)
    if desc:
        fit(d, desc, w - 32, h * 0.34, cs - 2, MUTED, FONT, 10, 1.28, 'left', x + 16, dy)
    return (x, y, w, h)


def arc(d, a, b, color, width=4):
    arrow(d, (a[0] + a[2], a[1] + a[3] / 2), (b[0], b[1] + b[3] / 2), color, width, 12)


# ---------------------------------------------------------
# 01 总览
# ---------------------------------------------------------
def p_overview():
    img, d = page('全剧情分支总图', '55 章 · 57 个选择节点 · 21 个结局 ｜ 原篇 · DLC「白夜花」· 隐藏故事线', 1, 'OVERVIEW')
    d.rounded_rectangle((80, 225, 3520, 700), radius=24, fill=PANEL, outline=LINE, width=2)
    d.text((115, 248), '三个入口，三条互不干涉的故事线', font=font(FONT_B, 30), fill=INK)
    entries = [
        (120, '开始游戏 · 原篇', '27 章 / 11 个结局', 'ch00 → ch05 → 5 条分流', SUI),
        (1220, 'DLC · 白夜花', '17 章 / 7 个结局', 'dlc00 → dlc08 → 7 条结局', DLC),
        (2320, '设置 · 隐藏开关', '11 章 / 3 个结局', '开关开启 → 隐藏故事线', YAN),
    ]
    for x, t, s1, s2, c in entries:
        d.rounded_rectangle((x, 315, x + 1040, 650), radius=20, fill=WHITE, outline=c, width=4)
        d.rectangle((x, 315, x + 1040, 350), fill=c)
        d.text((x + 28, 375), t, font=font(FONT_B, 31), fill=INK)
        d.text((x + 28, 445), s1, font=font(FONT, 25), fill=MUTED)
        d.text((x + 28, 505), s2, font=font(FONT, 23), fill=c)
        if x == 2320:
            pill(d, x + 28, 565, 560, 48, '默认关闭 · 标题界面不显示', YAN, WHITE, 19)
        else:
            pill(d, x + 28, 565, 340, 48, '标题界面入口', c, WHITE, 19)
    # 三栏
    cols = [
        (80, '原篇', '11 个结局', SUI, [
            ('共同线 10 章', 'ch00—ch05；第五章五向分流'),
            ('小穗线 7 章', 'True / Good / Bad / After'),
            ('小汐线 7 章', 'True / Good / Bad / After'),
            ('共同尾声 2 章', 'ch99 Bad · ch99n Normal'),
            ('三人隐藏 1 章', 'omake01；穗≥15 且 汐≥15'),
            ('结局总数', '原篇 11：穗 4 · 汐 4 · 共同 2 · 三人 1'),
        ]),
        (1250, 'DLC「白夜花」', '7 个结局', DLC, [
            ('前八章 30 个选择', 'dlc00—dlc07；祭典、旧日记、灯塔\n终章 6 个选项；6 普通 + 1 隐藏'),
            ('终章 6 个选项', 'dlc08；好感 55 与隐藏标记分流'),
            ('单女主 2 条', 'dlc_sui_good · dlc_shio_good'),
            ('双女主 2 条', 'dlc_yuri_good · dlc_yuri_bad'),
            ('离开 / 独行 2 条', 'dlc_leave · dlc_alone'),
            ('隐藏 1 条', '5 个普通结局后 → dlc_true'),
        ]),
        (2420, '隐藏故事线', '3 个结局', YAN, [
            ('前八章 8 个选择', 'yan00—yan05；家中、卧室、祭典'),
            ('终章三向分流', 'yan05 最后一次选择'),
            ('True End', 'yan_together · 门锁之外'),
            ('Bad End · 囚笼', 'yan_cage · 只属于我们的房间'),
            ('Bad End · 分离', 'yan_lost · 红线断口'),
            ('入口规则', '设置右下角小开关；标题/主界面不显示'),
        ]),
    ]
    for x, name, cnt, c, items in cols:
        d.rounded_rectangle((x, 760, x + 1080, 2030), radius=24, fill=PANEL, outline=c, width=3)
        d.rectangle((x, 760, x + 1080, 870), fill=c)
        d.text((x + 26, 780), name, font=font(FONT_B, 34), fill=WHITE)
        d.text((x + 26, 825), cnt + '  ·  独立入口', font=font(FONT, 22), fill=(255, 245, 245))
        yy = 915
        for t1, t2 in items:
            if t1:
                d.ellipse((x + 26, yy + 8, x + 44, yy + 26), fill=c)
                d.text((x + 56, yy), t1, font=font(FONT_B, 25), fill=INK)
                fit(d, t2, 980, 60, 23, MUTED, FONT, 15, 1.2, 'left', x + 56, yy + 34)
            else:
                fit(d, t2, 980, 60, 23, MUTED, FONT, 15, 1.2, 'left', x + 26, yy + 8)
            yy += 170
    # 底部统计
    d.rounded_rectangle((80, 2080, 3520, 2195), radius=18, fill=(235, 228, 214), outline=LINE, width=2)
    stats = [('55', '章节'), ('57', '选择节点'), ('21', '结局'), ('3', '故事线'), ('26,721', '文本行')]
    for i, (n, l) in enumerate(stats):
        xx = 140 + i * 680
        d.text((xx, 2098), n, font=font(FONT_B, 40), fill=INK)
        nb = d.textbbox((0, 0), n, font=font(FONT_B, 40))
        d.text((xx + (nb[2] - nb[0]) + 20, 2110), l, font=font(FONT, 22), fill=MUTED)
    img.save(os.path.join(OUT, '01_总览.png'))
    return img


# ---------------------------------------------------------
# 02 原篇共同线 + 五向分流
# ---------------------------------------------------------
def p_orig_common():
    img, d = page('原篇｜共同线与五向分流', '27 章 · 10 章共同线 · 第五章五向分流 · 11 个结局', 2, 'ORIGINAL / COMMON')
    # 左侧共同线时间轴
    d.text((70, 220), '共同线 10 章', font=font(FONT_B, 28), fill=INK)
    c1 = [
        ('序章 · 渡轮与海风', '渡轮切开灰蓝海面，胧月岛浮在远处。\n我提着行李箱，被父母“寄存”到岛上。'),
        ('第一章 · 缘结研究会', '神社在岛的最高处，石阶与鸟居像门。\n我加入缘结研究会，第一次靠近她们。'),
        ('间章 · 社团见学', '社团见学，黑板贴满招新海报。\n我在走廊撞见抱着面包篮的小穗。'),
        ('第二章 · 面粉与晨光', '清晨五点白麦亭灯亮，小穗满手面粉。\n晨光把面粉照成金色的雾。'),
        ('间章 · 梅雨与伞', '梅雨突至，商店街白茫茫一片。\n我买团子，顶着书包跑回白麦亭。'),
        ('第三章 · 海边的合宿', '周六海边合宿，她背着比她还大的包。\n我伸手接过，她愣了一下跟上来。'),
        ('间章 · 神社大扫除', '神社大扫除，小汐穿巫女服擦灯笼。\n小穗提着食盒从石阶下上来。'),
        ('第四章 · 夏天的面包', '夏天来得快，学生会提议卖面包。\n我们去找町内会长黑岩借摊位。'),
        ('间章 · 渡轮上的客人', '七月游客多，我在码头帮船长搬货。\n游客举着自拍杆对小穗猛拍。'),
    ]
    x0, w0 = 70, 720
    ys = []
    for i, (t, b) in enumerate(c1):
        y = 255 + i * 164
        node(d, x0, y, w0, 150, t, b, COMMON, PANEL, None, 26, 19)
        ys.append((x0, y, w0, 150))
        if i < len(c1) - 1:
            arrow(d, (x0 + w0 // 2, y + 150), (x0 + w0 // 2, y + 164), COMMON, 4, 10)
    ch05_y = 255 + 9 * 164
    ch05 = node(d, x0, ch05_y, w0, 280, '第五章 · 月见祭前夜', '秋天；月见祭前两周；活动室堆满灯笼、红绳与旧道具。\n三个人做纸花到很晚；她先低下头。\n\n最终分流：白麦亭 / 海边 / 神社 / 收起心意 / 隐藏', GOLD, (252, 246, 228), '5 选', 27, 19)
    arrow(d, (x0 + w0 // 2, ch05_y - 14), (x0 + w0 // 2, ch05_y), GOLD, 4, 10)
    # 右侧五条分流
    branches = [
        (850, 225, 1280, 430, '小穗线', 'sui01—sui07 · 7 章', '麦田告白 → 月见祭 → 妖精血脉反噬\n主角开始遗忘 → 缘种 → 终章',
         'True ≥65 · 小麦色的永远\nGood 35—64 · 面包与明天\nBad <35 · 会忘记的约定\nAfter True 后日谈 · 麦田里的婚礼', '情感主轴：被爱证明存在；越靠近，越失去记忆。', SUI),
        (2170, 225, 1280, 430, '小汐线', 'shio01—shio07 · 7 章', '海边告白 → 龙神约定 → 龙珠\n取出龙珠 → 失忆 → 夏日终章',
         'True ≥65 · 龙与海的诗\nGood 35—64 · 夏日不会结束\nBad <35 · 沉睡的龙神\nAfter True 后日谈 · 龙宫的新年', '情感主轴：把命运让渡给海；她忘记，你留下。', SHIO),
        (850, 700, 1280, 430, '擦肩 Bad', 'ch99 · 1 章', '神社线；没有跳成缘结之舞。\n祭典结束，两个人各自离开。',
         'Bad · 擦肩而过的缘分\ncommon_bad\n条件：第五章选“先去神社”', '情感主轴：没有说出口的告别。', BAD),
        (2170, 700, 1280, 430, '普通 Normal', 'ch99n · 1 章', '收起心意，离开胧月岛。\n没有告白，也没有留下来。',
         'Normal · 普通的夏天\ncommon_normal\n条件：第五章选“收起心意”', '情感主轴：至少完成了一次告别。', NORMAL),
        (1510, 1175, 1400, 430, '三人隐藏线', 'omake01 · 1 章', '同时满足小穗≥15 且 小汐≥15。\n第五章选隐藏选项，不进入单女主线。',
         '隐藏 · 月下的三人\nomake\n条件：穗≥15 且 汐≥15', '情感主轴：三个人都不愿先放手。', OMK),
    ]
    # 分流总线：先画总线与支线，再画卡片，避免连线压住文字
    bus = (191, 183, 170)
    d.line((810, 250, 810, ch05_y + 140), fill=bus, width=3)
    d.line((810, 1700, 2130, 1700), fill=bus, width=3)
    d.line((2130, 1700, 2130, 250), fill=bus, width=3)
    d.line((790, ch05_y + 140, 810, ch05_y + 140), fill=bus, width=3)
    d.text((822, 250), '分流', font=font(FONT, 14), fill=(160, 151, 137))
    arrow(d, (810, 440), (842, 440), SUI, 4, 11)
    arrow(d, (810, 915), (842, 915), BAD, 4, 11)
    arrow(d, (810, 1390), (1502, 1390), OMK, 4, 11)
    arrow(d, (2130, 440), (2162, 440), SHIO, 4, 11)
    arrow(d, (2130, 915), (2162, 915), NORMAL, 4, 11)
    for x, y, w, h, t, sub, mid, ends, theme, c in branches:
        d.rounded_rectangle((x, y, x + w, y + h), radius=20, fill=(250, 247, 240), outline=c, width=3)
        d.rectangle((x, y, x + w, y + 58), fill=c)
        d.text((x + 22, y + 10), t, font=font(FONT_B, 30), fill=WHITE)
        d.text((x + 22, y + 70), sub, font=font(FONT, 21), fill=c)
        fit(d, mid, w - 44, 120, 21, MUTED, FONT, 14, 1.25, 'left', x + 22, y + 105)
        fit(d, ends, w - 44, 100, 22, c, FONT, 14, 1.25, 'left', x + 22, y + 220)
        fit(d, theme, w - 44, 70, 19, MUTED, FONT, 13, 1.2, 'left', x + 22, y + 330)
    fit(d, '共同线按固定顺序推进；ch01、ch01b、ch02b、ch03b、ch04b 共 5 个早期选择，决定进入第五章时的小穗/小汐好感。',
         3400, 70, 22, MUTED, FONT, 14, 1.2, 'left', 70, 2110)
    # 第五章选择判定条
    d.rounded_rectangle((850, 1760, 3450, 2050), radius=18, fill=(252, 246, 228), outline=GOLD, width=2)
    d.text((875, 1780), '第五章选择判定｜五个选项的去向', font=font(FONT_B, 24), fill=INK)
    rows = [
        ('去白麦亭，见小穗', '+6 小穗 → 小穗线'),
        ('去海边，见小汐', '+6 小汐 → 小汐线'),
        ('先去神社 → 擦肩 Bad；收起心意 → 普通 Normal；牵手（穗≥15 且 汐≥15）→ 三人隐藏', ''),
    ]
    yy = 1825
    for a, b in rows:
        if b:
            d.ellipse((875, yy + 7, 889, yy + 21), fill=SUI)
            d.text((905, yy), a, font=font(FONT, 21), fill=INK)
            d.text((1700, yy), b, font=font(FONT_B, 21), fill=MUTED)
        else:
            d.ellipse((875, yy + 7, 889, yy + 21), fill=OMK)
            fit(d, a, 2500, 45, 21, MUTED, FONT, 13, 1.2, 'left', 905, yy)
        yy += 62
    img.save(os.path.join(OUT, '02_原篇共同线.png'))
    return img


# ---------------------------------------------------------
# 03 原篇路线详情
# ---------------------------------------------------------
def p_orig_routes():
    img, d = page('原篇｜五条路线与 11 个结局', '小穗线 / 小汐线 / 擦肩、普通、三人隐藏 ｜ 终章阈值：True ≥65 · Good ≥35 · Bad <35', 3, 'ORIGINAL / ROUTES')
    # 小穗线
    d.rounded_rectangle((70, 220, 3520, 905), radius=22, fill=(250, 247, 240), outline=(230, 222, 209), width=2)
    pill(d, 90, 245, 190, 50, '小穗线', SUI, WHITE, 22)
    sui = [
        ('sui01', '麦田里的告白', '白麦亭厨房只剩两人。晨光落在面包上。\n小穗绞着围裙，说“我……喜欢你”。\n主角愣住；她笑得勉强，声音有点抖。\n厨房里很安静。'),
        ('sui02', '月见祭', '祭典凌晨三点开始忙碌。她揉了二十公斤面团。\n她低头笑。主角放下手里的面团，走到她面前。\n她抬起头，看着他。'),
        ('sui03', '消失的代价', '祭典后她恢复，手又热了，能哼歌。\n面包递到手里，她笑得很开心。\n一切看起来都好——除了主角开始忘记事情。'),
        ('sui04', '看得见的手', '秋天深了，白麦亭生意变好。\n她站在柜台后笑；手又热了，脸色也好。\n可主角仍在遗忘；看得见的手也留不住。'),
        ('sui05', '缘种', '大雨，石阶一百零八级，鞋里全是水。\n神主爷爷撑伞站在拜殿前。\n他递来一个小布袋；缘种与去留。'),
        ('sui06', '小麦色的未来', '第二年春天，麦田长到膝盖高。\n她完全恢复；招牌多了一行“缘结面包”。\n平静到以为会一直这样。直到那张纸。'),
    ]
    x = 300
    last = None
    for cid, t, b in sui:
        n = node(d, x, 245, 450, 330, t, b, SUI, PANEL, cid, 29, 21)
        last = n
        x += 470
    for i in range(5):
        arrow(d, (300 + i * 470 + 450, 410), (300 + (i + 1) * 470, 410), SUI, 4, 12)
    wx, ww = 3140, 390
    cards = [
        (245, 'True · 小麦色的永远', 'sui_true', 'sui06 ≥65', 'true'),
        (405, 'After · 麦田里的婚礼', 'sui_after', 'True 后读后日谈', 'after'),
        (555, 'Good · 面包与明天', 'sui_good', '35—64', 'good'),
        (705, 'Bad · 会忘记的约定', 'sui_bad', '<35', 'bad'),
    ]
    rects = []
    for y, t, eid, cond, k in cards:
        rects.append(ending(d, wx, y, ww, 145, t, eid, cond, k, 23, 16))
    for y, *_ in cards[:3]:
        arrow(d, (last[0] + last[2], 410), (wx, y + 72), SUI, 3, 8)
    arrow(d, (wx + ww // 2, 390), (wx + ww // 2, 405), AFTER, 3, 8)
    # 小穗线 路线主轴
    d.rounded_rectangle((90, 610, 3100, 870), radius=18, fill=(252, 240, 240), outline=SUI, width=2)
    d.text((115, 632), '路线主轴｜被爱证明存在；越靠近，越失去记忆。', font=font(FONT_B, 25), fill=SUI)
    d.text((115, 682), '关键意象｜麦田 · 面包 · 热手 · 缘种 · 遗忘', font=font(FONT, 21), fill=MUTED)
    fit(d, '终章判定｜sui06 累计好感 ≥65 / 35—64 / <35；True 后解锁后日谈。',
         2920, 55, 21, MUTED, FONT, 13, 1.2, 'left', 115, 740)
    # 小汐线
    d.rounded_rectangle((70, 930, 3520, 1615), radius=22, fill=(250, 247, 240), outline=(230, 222, 209), width=2)
    pill(d, 90, 955, 190, 50, '小汐线', SHIO, WHITE, 22)
    shio = [
        ('shio01', '海边的告白', '清晨海边只有两人。太阳把海染成橘色。\n她赤脚站在沙滩上，海风吹起头发。\n她深吸一口气，告白。'),
        ('shio02', '龙神的约定', '第二天，我一头扎进图书馆。\n龙神记载大多是传说：海啸、丰收、沉睡。\n直到翻到一本手抄古文书。'),
        ('shio03', '龙珠', '洞窟里只有水声。她站了很久没有说话。\n龙珠与归还。她的声音在抖。\n洞窟里很安静。'),
        ('shio04', '最后的夏日', '祭典前一天，天气好得过分。\n她带主角走遍全岛：商店街、海边、学校、神社。\n她在每个地方都要停一停。'),
        ('shio05', '月见祭之夜', '月见祭夜，神社挤满人。灯笼像金色的河。\n她穿白色舞衣站在舞殿中央，手腕系引缘绳。\n木盒里是一块白布。'),
        ('shio06', '夏日不会结束', '失忆的小汐像一张白纸。\n她记得生活，不记得岛、小穗与主角。\n医生说可能恢复，也可能不会。'),
    ]
    x = 300
    last2 = None
    for cid, t, b in shio:
        n = node(d, x, 955, 450, 330, t, b, SHIO, PANEL, cid, 29, 21)
        last2 = n
        x += 470
    for i in range(5):
        arrow(d, (300 + i * 470 + 450, 1120), (300 + (i + 1) * 470, 1120), SHIO, 4, 12)
    cards2 = [
        (955, 'True · 龙与海的诗', 'shio_true', 'shio06 ≥65', 'true'),
        (1115, 'After · 龙宫的新年', 'shio_after', 'True 后读后日谈', 'after'),
        (1265, 'Good · 夏日不会结束', 'shio_good', '35—64', 'good'),
        (1415, 'Bad · 沉睡的龙神', 'shio_bad', '<35', 'bad'),
    ]
    for y, t, eid, cond, k in cards2:
        ending(d, wx, y, ww, 145, t, eid, cond, k, 23, 16)
    for y, *_ in cards2[:3]:
        arrow(d, (last2[0] + last2[2], 1120), (wx, y + 72), SHIO, 3, 8)
    arrow(d, (wx + ww // 2, 1100), (wx + ww // 2, 1115), AFTER, 3, 8)
    # 小汐线 路线主轴
    d.rounded_rectangle((90, 1320, 3100, 1580), radius=18, fill=(229, 242, 242), outline=SHIO, width=2)
    d.text((115, 1342), '路线主轴｜把命运让渡给海；她忘记，你留下。', font=font(FONT_B, 25), fill=SHIO)
    d.text((115, 1392), '关键意象｜海 · 龙神 · 龙珠 · 白布 · 失忆', font=font(FONT, 21), fill=MUTED)
    fit(d, '终章判定｜shio06 累计好感 ≥65 / 35—64 / <35；True 后解锁后日谈。',
         2920, 55, 21, MUTED, FONT, 13, 1.2, 'left', 115, 1450)
    # 其他三条
    groups = [
        (70, '擦肩 Bad', 'ch99 · 尾声', '神社线；没有跳成缘结之舞。\n祭典结束，两个人各自离开。\n没有告白，也没有留下来。', 'Bad · 擦肩而过的缘分\ncommon_bad', BAD),
        (1220, '普通 Normal', 'ch99n · 尾声', '收起心意，离开胧月岛。\n没有告白，也没有留下来。\n至少完成了一次告别。', 'Normal · 普通的夏天\ncommon_normal', NORMAL),
        (2370, '三人隐藏', 'omake01 · 隐藏', '同时满足小穗≥15 且 小汐≥15。\n第五章选隐藏选项。\n不进入任何单女主线。', '隐藏 · 月下的三人\nomake', OMK),
    ]
    for x, name, sub, mid, end, c in groups:
        d.rounded_rectangle((x, 1650, x + 1100, 2180), radius=20, fill=(250, 247, 240), outline=c, width=3)
        d.rectangle((x, 1650, x + 1100, 1718), fill=c)
        d.text((x + 22, 1664), name, font=font(FONT_B, 30), fill=WHITE)
        d.text((x + 22, 1734), sub, font=font(FONT, 21), fill=c)
        fit(d, mid, 1050, 170, 22, MUTED, FONT, 14, 1.25, 'left', x + 22, 1780)
        fit(d, end, 1050, 100, 23, c, FONT_B, 14, 1.2, 'left', x + 22, 1990)
    fit(d, '数值为进入终章时的累计值；小穗线满值 61、小汐线满值 59，终章选择后再结算。After 只能在 True 结局画面阅读后日谈解锁。',
         3400, 60, 21, MUTED, FONT, 13, 1.2, 'left', 70, 2200)
    img.save(os.path.join(OUT, '03_原篇路线.png'))
    return img


# ---------------------------------------------------------
# 04 DLC
# ---------------------------------------------------------
def p_dlc():
    img, d = page('DLC「白夜花」｜17 章与 7 个结局', '前八章 30 个选择节点 · 终章 6 个选项 · 6 个普通结局 + 1 个隐藏结局', 4, 'DLC')
    chs = [
        ('dlc00', 'DLC 序章 · 回到胧月岛', '年末渡轮回岛；白麦亭的灯亮着。\n手机草稿里，收件人是两个名字。', '4 选'),
        ('dlc01', '第一章 · 转学生与旧舞台', '转学生白石堇；旧舞台与台风胶带。\n她说，是为了白夜花祭而来。', '4 选'),
        ('dlc02', '第二章 · 白夜花祭实行委员会', '临时组成实行委员会；职务表像剧本角色表。\n空白签与摊位分工。', '4 选'),
        ('dlc03', '第三章 · 雨夜的灯塔', '暴雨全岛停电；旧校舍只剩应急灯。\n灯塔地下室；烫伤与鳞片。', '4 选'),
        ('dlc04', '第四章 · 旧日记与两个名字', '旧日记夹层：“白夜花是两个女孩的名字”。\n配方本、两个名字与真相。', '4 选'),
        ('dlc05', '第五章 · 祭典前夜', '最后一场排练；小穗在台上说“我喜欢你”。\n小汐没有按剧本别开脸；红线。', '4 选'),
        ('dlc06', '第六章 · 白夜花祭', '白夜花祭在潮声里开幕；灯笼全亮。\n谢幕后，走向谁。', '3 选'),
        ('dlc07', '第七章 · 潮声之下', '潮水冲进海洞；水已经漫到膝盖。\n洞壁白花全开，照亮深处。', '3 选'),
    ]
    xpos = [100, 960, 1820, 2680]
    ypos = [240, 520]
    boxes = []
    for i, (cid, t, b, badge) in enumerate(chs):
        x = xpos[i % 4]
        y = ypos[i // 4]
        node(d, x, y, 820, 240, t, b, DLC, PANEL, badge, 30, 22)
        boxes.append((x, y, 820, 240))
    for i in range(3):
        arrow(d, (xpos[i] + 820, ypos[0] + 120), (xpos[i + 1], ypos[0] + 120), DLC, 4, 12)
    arrow(d, (xpos[3] + 400, ypos[0] + 240), (xpos[3] + 400, ypos[1]), DLC, 4, 12)
    for i in range(3):
        arrow(d, (xpos[i] + 820, ypos[1] + 120), (xpos[i + 1], ypos[1] + 120), DLC, 4, 12)
    ch8 = node(d, 1400, 805, 800, 230, 'dlc08 · 终章「白夜之后」', '6 个选项：按小穗/小汐好感与隐藏标记分流\n终章本身不再增加好感', GOLD, (252, 246, 228), '6 选', 32, 22)
    arrow(d, (xpos[3] + 400, 760), (1800, 805), DLC, 5, 14, curve=(3000, 790))
    # 7 个结局排成一条结局带
    ends7 = [
        (60, '① 小穗 Good · 小麦色的白夜', 'dlc_sui_good', '小穗≥55；dlc_route_sui', 'dlc', '她留在岛上；白麦亭的灯与麦田都还在。'),
        (560, '② 小汐 Good · 龙与潮汐的黎明', 'dlc_shio_good', '小汐≥55；dlc_route_shio', 'dlc', '她记得海；两个人把龙神的故事讲成未来。'),
        (1060, '③A 双女主 Good · 两朵白夜花', 'dlc_yuri_good', '选 3 后祝她们幸福', 'dlc', '小穗与小汐选择彼此；主角退到祝福的位置。'),
        (1560, '③B 双女主 Bad · 潮汐带走了名字', 'dlc_yuri_bad', '选 3 后抓住小汐', 'dlc', '抓住小汐的手，却抓不住被潮声带走的名字。'),
        (2060, '④ 双人离开 · 没有告别的春天', 'dlc_leave', '一个人离开；dlc_route_leave', 'dlc', '一个人离开；春天没有告别。'),
        (2560, '⑤ 独行 Bad · 白夜之后', 'dlc_alone', '什么都不选；dlc_route_alone', 'dlc', '什么都不选；白夜之后只剩日常。'),
        (3060, '⑥ 隐藏 · 三个人的团圆', 'dlc_true', '5 个普通结局后；dlc_route_true', 'hidden', '三个人都留下；旧日记合上，新的名字写下。'),
    ]
    # 结局分配轨
    d.line((1800, 1035, 1800, 1072), fill=GOLD, width=6)
    d.line((300, 1072, 3300, 1072), fill=GOLD, width=6)
    for x, t, eid, cond, k, desc in ends7:
        cx = x + 240
        arrow(d, (cx, 1072), (cx, 1110), GOLD if k != 'hidden' else YAN, 4, 10)
    for x, t, eid, cond, k, desc in ends7:
        ending(d, x, 1110, 480, 420, t, eid, cond, k, 25, 18, desc)
        fit(d, '达成后自动归档，并开启下一周目。', 440, 36, 15, MUTED, FONT, 11, 1.1, 'left', x + 22, 1485)
    d.text((70, 1780), '7 个结局条目：单女主 2 + 双女主 2 + 离开 1 + 独行 1 + 隐藏 1。', font=font(FONT_B, 24), fill=INK)
    d.text((70, 1820), '选项 3 进入双女主分歧后，再二选一：祝幸福 → 3A；抓小汐 → 3B。', font=font(FONT, 20), fill=MUTED)
    fit(d, '选项 1、2 只在对应好感 ≥55 时出现；选项 6 只在已归档 5 个 DLC 普通结局后出现。选项 3、4、5 无条件显示。',
         3400, 60, 23, INK, FONT, 14, 1.2, 'left', 80, 1950)
    fit(d, '七条路线中段均有同一选择：握紧她们 +3/+3，松开手 -1/-1；只影响数值与台词气氛，不改变结局归属。',
         3400, 60, 23, MUTED, FONT, 14, 1.2, 'left', 80, 2005)
    fit(d, '普通结局 6 个：单女主 2 + 双女主 2 + 离开 1 + 独行 1；重复达成同一结局不重复计数。',
         3400, 60, 23, MUTED, FONT, 14, 1.2, 'left', 80, 2060)
    img.save(os.path.join(OUT, '04_DLC.png'))
    return img


# ---------------------------------------------------------
# 05 隐藏线剧情
# ---------------------------------------------------------
def p_hidden_story():
    img, d = page('隐藏故事线｜11 章与 3 个结局', '设置深处的小开关 → 隐藏故事 ｜ 前八章 8 个选择节点，后三章为 yan06_help / cage / lost', 5, 'HIDDEN / STORY')
    # gate
    d.rounded_rectangle((80, 240, 640, 500), radius=20, fill=(252, 238, 241), outline=YAN, width=4)
    d.text((104, 260), '设置面板右下角', font=font(FONT_B, 24), fill=INK)
    d.text((104, 302), '隐藏开关：关 → 开', font=font(FONT, 22), fill=YAN)
    pill(d, 104, 350, 260, 44, '进入隐藏故事', YAN, WHITE, 18)
    d.text((104, 410), '标题 / 主界面无入口与名称', font=font(FONT, 16), fill=MUTED)
    arrow(d, (640, 370), (690, 520), YAN, 5, 14)
    chs = [
        ('yan00', '月蚀序章 · 转校生', '另一条时间线；没有妖精与龙神。\n前桌女孩发梢系旧红绳；窗边女孩压平课本。', '3 选'),
        ('yan01', '第一章 · 只有她知道的结', '社团教室只有三人；小穗替小汐整理衣领。\n一杯茶递给小汐；她没有否认。', '3 选'),
        ('yan02', '第二章 · 雨夜的家', '暴雨；三人挤一把伞。小穗替小汐解鞋带、擦脚踝。\n卧室门缝；扣子一颗一颗扣上。', '3 选'),
        ('yan02b', '间章 · 同一张床的早晨', '清晨味噌汤；卧室门开着。\n小汐从被子里伸手，抓住小穗衣角。', '3 选'),
        ('yan03', '第三章 · 上锁的房间', '小穗像什么都没发生；小汐没系红绳。\n社团教室笔记本贴满照片，最早一张是七年前。', '3 选'),
        ('yan04', '第四章 · 月蚀祭前夜', '教室只剩两人；没有音乐的舞。\n鼻尖相碰；那个吻很轻，却停了很久。', '3 选'),
        ('yan04b', '间章 · 祭典之夜', '祭典夜；浴衣；捞金鱼；苹果糖。\n小穗把咬过一口的那串递过来。', '3 选'),
        ('yan05', '第五章 · 门后的两个人', '月蚀夜；小穗把小汐带回家。\n小汐穿小穗衬衫；小穗跪在身后替她编辫子。', '3 选'),
    ]
    xp = [680, 1400, 2120, 2840]
    yp = [245, 510]
    bx = []
    for i, (cid, t, b, badge) in enumerate(chs):
        node(d, xp[i % 4], yp[i // 4], 700, 225, t, b, YAN, (253, 239, 241), badge, 28, 20)
        bx.append((xp[i % 4], yp[i // 4], 700, 225))
    for i in range(3):
        arrow(d, (xp[i] + 700, 357), (xp[i + 1], 357), YAN, 4, 12)
    arrow(d, (xp[3] + 350, 470), (xp[3] + 350, 510), YAN, 4, 12)
    for i in range(3):
        arrow(d, (xp[i] + 700, 622), (xp[i + 1], 622), YAN, 4, 12)
    # 第二行回到左侧
    d.line((xp[3] + 350, 470, xp[3] + 350, 490), fill=YAN, width=5)
    d.line((xp[3] + 350, 490, xp[0] + 350, 490), fill=YAN, width=5)
    arrow(d, (xp[0] + 350, 490), (xp[0] + 350, 510), YAN, 5, 12)
    d.text((1800, 466), '转下一行', font=font(FONT, 15), fill=YAN)
    # endings
    ends = [
        (80, 840, 'True End · 门锁之外', 'yan_together', '选“伸出手：小汐，跟我走”\n小穗把钥匙交给小汐；门开着，灯也开着。', 'true'),
        (1240, 840, 'Bad End · 只属于我们的房间', 'yan_cage', '选“退后一步，把门关上”\n窗帘不再拉开；只剩没有出口的房间。', 'bad'),
        (2400, 840, 'Bad End · 红线断口', 'yan_lost', '选“拨通老师的电话”\n两个人被送上远行列车；明信片只剩“我们还活着”。', 'bad'),
    ]
    for x, y, t, eid, desc, k in ends:
        d.rounded_rectangle((x, y, x + 1100, y + 360), radius=20, fill=(252, 245, 223) if k == 'true' else (251, 230, 230), outline=GOLD if k == 'true' else BAD, width=4)
        fit(d, t, 1040, 70, 32, INK, FONT_B, 18, 1.15, 'left', x + 24, y + 18)
        d.text((x + 24, y + 100), eid, font=font(FONT_B, 18), fill=GOLD if k == 'true' else BAD)
        fit(d, desc, 1030, 190, 24, MUTED, FONT, 16, 1.3, 'left', x + 24, y + 140)
        fit(d, '达成后自动归档，并开启下一周目。', 1040, 36, 15, MUTED, FONT, 11, 1.1, 'left', x + 24, y + 310)
    # 终章分配轨
    d.line((3190, 735, 3190, 790), fill=YAN, width=5)
    d.line((630, 790, 3190, 790), fill=YAN, width=5)
    for cx, c in ((630, GOLD), (1790, BAD), (2950, BAD)):
        arrow(d, (cx, 790), (cx, 840), c, 4, 11)
    # relationship graph
    d.rounded_rectangle((80, 1350, 3520, 2200), radius=22, fill=(250, 247, 240), outline=LINE, width=2)
    d.text((110, 1370), '人物关系与情感主轴', font=font(FONT_B, 30), fill=INK)
    d.text((110, 1415), '恋爱核心是小穗与小汐；悠是旁观者/介入者，不是本条线的恋爱对象。', font=font(FONT, 22), fill=MUTED)
    # nodes
    n1 = node(d, 650, 1550, 380, 120, '小穗', '占有欲 / 害怕失去', YAN, (252, 238, 241), None, 34, 20)
    n2 = node(d, 1600, 1550, 380, 120, '小汐', '顺从 / 依赖 / 第一次说不', YAN, (252, 238, 241), None, 34, 20)
    n3 = node(d, 1125, 1900, 380, 120, '悠', '旁观 / 介入 / 把选择交还', COMMON, PANEL, None, 34, 20)
    # edges
    d.line((1030, 1610, 1600, 1610), fill=YAN, width=8)
    arrow(d, (1030, 1590), (1600, 1590), YAN, 6, 18)
    arrow(d, (1600, 1630), (1030, 1630), YAN, 6, 18)
    d.text((1120, 1495), '相互依赖 / 病娇占有 / 百合', font=font(FONT_B, 22), fill=YAN)
    arrow(d, (1250, 1900), (900, 1670), COMMON, 5, 16)
    arrow(d, (1380, 1900), (1700, 1670), COMMON, 5, 16)
    d.text((770, 1775), '观察 / 介入', font=font(FONT, 19), fill=COMMON)
    d.text((1640, 1775), '打开门 / 交还选择', font=font(FONT, 19), fill=COMMON)
    d.text((850, 2065), 'True End：小穗 ↔ 小汐彼此选择；两个 Bad End：囚笼或分离。', font=font(FONT, 22), fill=MUTED)
    img.save(os.path.join(OUT, '05_隐藏线.png'))
    return img


# ---------------------------------------------------------
# 06 隐藏线 8 选择
# ---------------------------------------------------------
def p_hidden_choices():
    img, d = page('隐藏故事线｜八个选择节点', '每章 3 选，共 8 个节点；结局只由 yan05 最后一次选择决定', 6, 'HIDDEN / CHOICES')
    opts = [
        ('yan00', '月蚀序章 · 转校生', ['① 主动并肩 +1/+3 ★', '② 回应小穗 +3/+1', '③ 保持距离 -2/-1']),
        ('yan01', '第一章 · 只有她知道的结', ['① 答应去 +2/+3 ★', '② 婉拒 -1/-3', '③ 只问小汐 0/+2']),
        ('yan02', '第二章 · 雨夜的家', ['① 敲卧室门 -3/+2 ★', '② 退回客房 +1/-1', '③ 叫小穗 +1/+1']),
        ('yan02b', '间章 · 同一张床的早晨', ['① 单独谈 -2/+3 ★', '② 退开 +2/-1', '③ 告诉老师 -5/-2']),
        ('yan03', '第三章 · 上锁的房间', ['① 答应她 +2/+3 ★', '② 说是病 -2/+1', '③ 甩开手 -5/-5']),
        ('yan04', '第四章 · 月蚀祭前夜', ['① 收红绳 +2/+1 ★', '② 还红绳 +1/+2', '③ 拒绝 -3/-2']),
        ('yan04b', '间章 · 祭典之夜', ['① 追上去 +2/+1 ★', '② 发消息 -3/-1', '③ 解红绳 -2/-2']),
        ('yan05', '第五章 · 门后的两个人', ['① 伸出手 → True', '② 关门 → Cage', '③ 拨电话 → Lost']),
    ]
    xp = [90, 965, 1840, 2715]
    yp = [240, 715]
    notes = [
        '节点作用：决定第一印象，以及谁先靠近。',
        '节点作用：决定是否接受“去她家”的邀请。',
        '节点作用：决定雨夜是否跨过卧室门。',
        '节点作用：决定第二天是否单独谈。',
        '节点作用：决定是否接受她的承诺。',
        '节点作用：决定红绳归谁、是否收下。',
        '节点作用：决定祭典夜追不追上去。',
        '节点作用：直接决定三个终章走向。',
    ]
    for i, (cid, title, lines) in enumerate(opts):
        x = xp[i % 4]
        y = yp[i // 4]
        c = YAN if i < 7 else GOLD
        d.rounded_rectangle((x, y, x + 830, y + 430), radius=18, fill=PANEL, outline=c, width=3)
        d.rectangle((x, y, x + 830, y + 55), fill=c)
        d.text((x + 18, y + 10), cid, font=font(FONT_B, 24), fill=WHITE)
        fit(d, title, 760, 50, 22, MUTED, FONT, 14, 1.2, 'left', x + 18, y + 68)
        yy = y + 130
        for ln in lines:
            star = '★' in ln
            fit(d, ln.replace(' ★', ''), 720, 60, 25, c if star else INK, FONT_B if star else FONT, 15, 1.2, 'left', x + 18, yy)
            if star:
                d.text((x + 770, yy), '★', font=font(FONT_B, 26), fill=GOLD)
            yy += 78
        fit(d, notes[i], 790, 55, 18, MUTED, FONT, 12, 1.18, 'left', x + 18, y + 355)
    # true path flow
    d.text((80, 1225), 'True End 推荐路径｜实测结算：小穗 4 / 小汐 21', font=font(FONT_B, 30), fill=INK)
    path = ['并肩', '答应去', '敲门', '单独谈', '答应', '收红绳', '追上去', '伸出手']
    x = 80
    for i, t in enumerate(path):
        pill(d, x, 1300, 390, 64, t, YAN if i < 7 else GOLD, WHITE, 22)
        if i < 7:
            arrow(d, (x + 390, 1332), (x + 445, 1332), MUTED, 3, 10)
        x += 445
    fit(d, 'True 线不设好感阈值：只要 yan05 选“伸出手”，就进入 yan06_help。前七步只改变台词、亲密场景与最终数值；数值在 0—100 截断，负数不会导致失败。',
         3400, 100, 24, MUTED, FONT, 15, 1.25, 'left', 80, 1420)
    fit(d, '结局收集：在 yan05 最后一次选择前手动存档（推荐槽位 01）。先选“伸出手”收 True；读档选“关门”收囚笼 Bad；再读档选“拨电话”收断线 Bad。每次结局后自动创建 yan00 新周目，手动槽不受影响。',
         3400, 120, 24, MUTED, FONT, 15, 1.25, 'left', 80, 1490)
    # option result map
    d.rounded_rectangle((80, 1660, 3520, 2200), radius=20, fill=(250, 247, 240), outline=LINE, width=2)
    d.text((110, 1680), 'yan05 三向终章图', font=font(FONT_B, 30), fill=INK)
    node(d, 700, 1750, 700, 130, '① 伸出手', '小汐，跟我走。你不是任何人的东西。', GOLD, (252, 246, 228), None, 28, 20)
    node(d, 1600, 1750, 700, 130, '② 退后一步', '把门轻轻关上。这是她们的事。', BAD, (251, 230, 230), None, 28, 20)
    node(d, 2500, 1750, 700, 130, '③ 拨通电话', '不能再让这间屋子关着两个人。', BAD, (251, 230, 230), None, 28, 20)
    ending(d, 700, 1970, 700, 150, 'True · 门锁之外', 'yan_together', 'yan06_help', 'true', 24, 17)
    ending(d, 1600, 1970, 700, 150, 'Bad · 只属于我们的房间', 'yan_cage', 'yan06_cage', 'bad', 24, 17)
    ending(d, 2500, 1970, 700, 150, 'Bad · 红线断口', 'yan_lost', 'yan06_lost', 'bad', 24, 17)
    for x0, kind in ((1050, GOLD), (1950, BAD), (2850, BAD)):
        arrow(d, (x0, 1880), (x0, 1970), kind, 4, 12)
    img.save(os.path.join(OUT, '06_隐藏线选择.png'))
    return img


# ---------------------------------------------------------
# 07 结局索引
# ---------------------------------------------------------
def p_endings():
    img, d = page('21 个结局索引', '原篇 11 · DLC 7 · 隐藏故事线 3 ｜ 名称、id 与达成条件', 7, 'ENDINGS')
    cols = [
        (80, '原篇｜11 个条目', SUI, [
            ('True · 小麦色的永远', 'sui_true', '小穗线；终章 ≥65', 'true'),
            ('Good · 面包与明天', 'sui_good', '小穗线；35—64', 'good'),
            ('Bad · 会忘记的约定', 'sui_bad', '小穗线；<35', 'bad'),
            ('After · 麦田里的婚礼', 'sui_after', 'sui_true 后读后日谈', 'after'),
            ('True · 龙与海的诗', 'shio_true', '小汐线；终章 ≥65', 'true'),
            ('Good · 夏日不会结束', 'shio_good', '小汐线；35—64', 'good'),
            ('Bad · 沉睡的龙神', 'shio_bad', '小汐线；<35', 'bad'),
            ('After · 龙宫的新年', 'shio_after', 'shio_true 后读后日谈', 'after'),
            ('Bad · 擦肩而过的缘分', 'common_bad', 'ch05 选“先去神社”', 'bad'),
            ('Normal · 普通的夏天', 'common_normal', 'ch05 选“收起心意”', 'normal'),
            ('隐藏 · 月下的三人', 'omake', 'ch05 隐藏选项；穗/汐≥15', 'omake'),
        ]),
        (1260, 'DLC「白夜花」｜7 个条目', DLC, [
            ('Good · 小麦色的白夜', 'dlc_sui_good', 'dlc08 选 1；小穗≥55', 'dlc'),
            ('Good · 龙与潮汐的黎明', 'dlc_shio_good', 'dlc08 选 2；小汐≥55', 'dlc'),
            ('Good · 两朵白夜花', 'dlc_yuri_good', '选 3 → 祝她们幸福', 'dlc'),
            ('Bad · 潮汐带走了名字', 'dlc_yuri_bad', '选 3 → 抓住小汐', 'dlc'),
            ('End · 没有告别的春天', 'dlc_leave', 'dlc08 选 4；一个人离开', 'dlc'),
            ('Bad · 白夜之后', 'dlc_alone', 'dlc08 选 5；什么都不选', 'dlc'),
            ('隐藏 · 三个人的团圆', 'dlc_true', '5 个普通结局后；选 6', 'hidden'),
        ]),
        (2440, '隐藏故事线｜3 个条目', YAN, [
            ('True · 门锁之外', 'yan_together', 'yan05 选“伸出手”；门打开', 'true'),
            ('Bad · 只属于我们的房间', 'yan_cage', 'yan05 选“退后一步”；门关上', 'bad'),
            ('Bad · 红线断口', 'yan_lost', 'yan05 选“拨通老师的电话”', 'bad'),
        ]),
    ]
    for x, head_t, c, items in cols:
        w = 1080
        d.rounded_rectangle((x, 230, x + w, 2220), radius=22, fill=(250, 247, 240), outline=LINE, width=2)
        d.rectangle((x, 230, x + w, 315), fill=c)
        d.text((x + 24, 252), head_t, font=font(FONT_B, 27), fill=WHITE)
        y = 345
        chh = 155 if len(items) == 11 else 210
        gap = 10
        for t, eid, cond, k in items:
            ending(d, x + 22, y, w - 44, chh, t, eid, cond, k, 26, 19 if len(items) == 11 else 20)
            y += chh + gap
    # 第二栏底部：DLC 终章判定
    d.rounded_rectangle((1260, 1890, 2340, 2190), radius=20, fill=(246, 242, 252), outline=DLC, width=2)
    d.text((1286, 1910), 'DLC 终章判定', font=font(FONT_B, 24), fill=INK)
    dlc_notes = [
        '选 1 / 2：对应小穗 / 小汐好感 ≥55。',
        '选 3：进入双女主分歧，再选 3A 或 3B。',
        '选 6：已归档 5 个普通 DLC 结局后出现。',
        '普通结局计数只统计 6 个 non-hidden 条目。',
    ]
    yy = 1955
    for t in dlc_notes:
        fit(d, t, 1020, 50, 19, MUTED, FONT, 13, 1.2, 'left', 1286, yy)
        yy += 56
    # 第三栏底部：入口、图鉴规则、收集路线
    d.rounded_rectangle((2440, 1020, 3520, 1260), radius=20, fill=(252, 238, 241), outline=YAN, width=2)
    d.text((2466, 1040), '入口与开关', font=font(FONT_B, 24), fill=INK)
    entry_notes = [
        '设置界面右下角的小开关；默认关闭。',
        '开启后，进入按钮才出现在设置界面。',
        '标题界面 / 主界面不显示名称与入口。',
        '关闭时，3 个条目显示“？？？ · 隐藏结局”。',
    ]
    yy = 1085
    for t in entry_notes:
        fit(d, t, 1000, 45, 19, MUTED, FONT, 13, 1.2, 'left', 2466, yy)
        yy += 43
    d.rounded_rectangle((2440, 1290, 3520, 1845), radius=20, fill=(252, 238, 241), outline=YAN, width=2)
    d.text((2466, 1310), '图鉴与归档规则', font=font(FONT_B, 26), fill=INK)
    rules = [
        '通关后自动归档当前结局；同一结局重复达成不重复计数。',
        '结局后自动保存“上一个存档”，并创建下一周目新存档。',
        '隐藏线 3 个条目在开关关闭时显示“？？？ · 隐藏结局”。',
        'DLC 隐藏结局需先归档 5 个普通 DLC 结局。',
        '推荐收集：原篇 11 → DLC 6 普通 → DLC 隐藏 → 隐藏 3。',
        '隐藏线可在 yan05 前存档，一次读档收齐 3 个结局。',
    ]
    yy = 1362
    for r in rules:
        d.ellipse((2466, yy + 9, 2482, yy + 25), fill=YAN)
        fit(d, r, 1000, 56, 19, MUTED, FONT, 13, 1.2, 'left', 2494, yy)
        yy += 78
    d.rounded_rectangle((2440, 1875, 3520, 2190), radius=20, fill=(252, 246, 228), outline=GOLD, width=2)
    d.text((2466, 1895), '收集路线与计数', font=font(FONT_B, 24), fill=INK)
    collect_notes = [
        '图鉴显示“已解锁 X / 21”。',
        'DLC 普通计数 N / 6；只统计 6 个 non-hidden DLC 结局。',
        '隐藏线 3 条可在 yan05 前存档，读档收齐。',
    ]
    yy = 1942
    for t in collect_notes:
        fit(d, t, 1000, 50, 19, MUTED, FONT, 13, 1.2, 'left', 2466, yy)
        yy += 55
    img.save(os.path.join(OUT, '07_21结局索引.png'))
    return img


imgs = [p_overview(), p_orig_common(), p_orig_routes(), p_dlc(), p_hidden_story(), p_hidden_choices(), p_endings()]
pdf = r'D:\unity\月影缘结-V4.0.0剧情分支图集.pdf'
imgs[0].save(pdf, save_all=True, append_images=imgs[1:], resolution=180.0)
print('pdf', pdf)
for i, im in enumerate(imgs, 1):
    print(i, im.size)
