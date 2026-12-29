# -*- coding: utf-8 -*-
"""生成《月影缘结》V4.0.0 全剧情分支图表与 PDF 图集。"""
import os
from PIL import Image, ImageDraw, ImageFont

W, H = 3800, 2600
OUT = r'D:\unity\月影缘结-Ver4.0.0\剧情分支图'
os.makedirs(OUT, exist_ok=True)

FONT = r'C:\Windows\Fonts\msyh.ttc'
FONT_B = r'C:\Windows\Fonts\msyhbd.ttc'
FONT_H = r'C:\Windows\Fonts\simhei.ttf'

BG = (247, 243, 235)
INK = (28, 33, 48)
MUTED = (96, 101, 114)
LINE = (217, 208, 193)
PANEL = (255, 252, 247)
WHITE = (255, 255, 255)
SUI = (205, 74, 101)
SUI_L = (252, 231, 235)
SHIO = (32, 139, 137)
SHIO_L = (223, 243, 240)
COMMON = (111, 115, 130)
COMMON_L = (239, 238, 241)
DLC = (104, 88, 194)
DLC_L = (233, 228, 250)
YAN = (164, 53, 75)
YAN_L = (247, 225, 229)
GOLD = (184, 139, 42)
GOOD = (48, 128, 92)
BAD = (180, 55, 55)
NORMAL = (104, 107, 119)
AFTER = (52, 107, 173)

_font_cache = {}


def font(path, size):
    key = (path, size)
    if key not in _font_cache:
        _font_cache[key] = ImageFont.truetype(path, size, index=0)
    return _font_cache[key]


def text_w(draw, text, f):
    return draw.textlength(text, font=f)


def wrap(draw, text, f, max_w):
    lines = []
    for block in str(text).split('\n'):
        cur = ''
        for ch in block:
            try:
                w = draw.textlength(cur + ch, font=f)
            except Exception:
                w = len(cur) * f.size
            if w <= max_w or not cur:
                cur += ch
            else:
                lines.append(cur)
                cur = ch
        lines.append(cur)
    return lines


def fit_text(draw, text, max_w, max_h, size=26, color=INK, path=FONT,
             min_size=11, spacing=1.28, align='left', x=0, y=0):
    """自动缩小字号并绘制多行文本，返回 (最终字号, 行数, 高度)。"""
    chosen = None
    chosen_lines = None
    for s in range(size, min_size - 1, -1):
        f = font(path, s)
        lines = wrap(draw, text, f, max_w)
        lh = int(s * spacing)
        h = len(lines) * lh
        if h <= max_h:
            chosen, chosen_lines = s, lines
            break
    if chosen is None:
        chosen = min_size
        f = font(path, min_size)
        chosen_lines = wrap(draw, text, f, max_w)
    f = font(path, chosen)
    lh = int(chosen * spacing)
    for i, ln in enumerate(chosen_lines):
        tw = draw.textlength(ln, font=f)
        dx = x
        if align == 'center':
            dx = x + (max_w - tw) / 2
        elif align == 'right':
            dx = x + (max_w - tw)
        draw.text((dx, y + i * lh), ln, font=f, fill=color)
    return chosen, len(chosen_lines), len(chosen_lines) * lh


def pill(draw, x, y, w, h, text, fill, fg=WHITE, size=16, bold=True):
    draw.rounded_rectangle((x, y, x + w, y + h), radius=h // 2, fill=fill)
    f = font(FONT_B if bold else FONT, size)
    tw = draw.textlength(text, font=f)
    draw.text((x + (w - tw) / 2, y + (h - size * 1.25) / 2), text, font=f, fill=fg)


def arrow(draw, p0, p1, color, width=5, head=16, curve=None):
    if curve is None:
        draw.line([p0, p1], fill=color, width=width)
        _head(draw, p0, p1, color, head)
    else:
        pts = []
        for i in range(41):
            t = i / 40
            x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * curve[0] + t * t * p1[0]
            y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * curve[1] + t * t * p1[1]
            pts.append((x, y))
        draw.line(pts, fill=color, width=width)
        _head(draw, pts[-2], pts[-1], color, head)


def _head(draw, a, b, color, size):
    import math
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    left = (b[0] - size * math.cos(ang - math.pi / 6), b[1] - size * math.sin(ang - math.pi / 6))
    right = (b[0] - size * math.cos(ang + math.pi / 6), b[1] - size * math.sin(ang + math.pi / 6))
    draw.polygon([b, left, right], fill=color)


def page(title, subtitle, page_no, tag):
    img = Image.new('RGB', (W, H), BG)
    d = ImageDraw.Draw(img)
    # 淡月与装饰线
    d.ellipse((2900, -420, 3920, 580), fill=(238, 232, 219))
    d.ellipse((3020, -300, 3800, 480), fill=(244, 239, 229))
    d.text((90, 55), 'TSUKIKAGE ENMUSUBI  /  STORY BRANCH MAP', font=font(FONT, 18), fill=(149, 138, 120))
    d.text((90, 86), title, font=font(FONT_H, 54), fill=INK)
    d.text((92, 160), subtitle, font=font(FONT, 24), fill=MUTED)
    d.line((90, 210, 3710, 210), fill=LINE, width=3)
    d.text((90, 2490), '月影缘结  Ver 4.0.0  ·  ' + tag, font=font(FONT, 18), fill=(150, 140, 123))
    d.text((3550, 2490), '%02d / 05' % page_no, font=font(FONT_B, 18), fill=(150, 140, 123))
    return img, d


def node(d, x, y, w, h, title, body, accent, fill=PANEL, badge=None,
         title_size=24, body_size=16, title_color=INK, radius=18):
    d.rounded_rectangle((x, y, x + w, y + h), radius=radius, fill=fill, outline=accent, width=3)
    d.rectangle((x, y + 12, x + 9, y + h - 12), fill=accent)
    bw = 0
    if badge:
        f = font(FONT_B, 13)
        bw = int(d.textlength(badge, font=f)) + 24
        pill(d, x + w - bw - 12, y + 12, bw, 26, badge, accent, WHITE, 13)
    tx = x + 22
    tw = w - 42 - (bw + 14 if badge else 0)
    _, nt, nh = fit_text(d, title, tw, 60, title_size, title_color, FONT_B, 13, 1.18, 'left', tx, y + 14)
    by = y + 18 + nh + 10
    fit_text(d, body, w - 44, h - (by - y) - 16, body_size, MUTED, FONT, 10, 1.26, 'left', tx, by)
    return (x, y, w, h)


def ending_card(d, x, y, w, h, title, eid, cond, kind='good', compact=False):
    colors = {
        'true': (GOLD, (252, 245, 223)),
        'good': (GOOD, (228, 244, 236)),
        'bad': (BAD, (251, 230, 230)),
        'normal': (NORMAL, (238, 238, 241)),
        'after': (AFTER, (228, 239, 250)),
        'hidden': (YAN, (247, 225, 229)),
        'dlc': (DLC, (235, 231, 250)),
    }
    c, fill = colors.get(kind, (COMMON, COMMON_L))
    d.rounded_rectangle((x, y, x + w, y + h), radius=14, fill=fill, outline=c, width=3)
    d.rectangle((x, y + 8, x + 7, y + h - 8), fill=c)
    ts = 14 if compact else 21
    ss = 10 if compact else 12
    fit_text(d, title, w - 24, h * 0.48, ts, INK, FONT_B, 9, 1.18, 'left', x + 14, y + 7)
    fit_text(d, eid + '  ·  ' + cond, w - 24, h * 0.45, ss, MUTED, FONT, 8, 1.2, 'left', x + 14, y + h * 0.52)
    return (x, y, w, h)


def chapter_node(d, x, y, w, h, cid, title, body, accent, badge=None):
    return node(d, x, y, w, h, title, body, accent, PANEL, badge, 22, 15)


def connector(d, a, b, color, width=4):
    # a/b are boxes (x,y,w,h); connect right edge to left edge
    arrow(d, (a[0] + a[2], a[1] + a[3] / 2), (b[0], b[1] + b[3] / 2), color, width, 12)


# =========================================================
# 01 总览
# =========================================================
def page_overview():
    img, d = page('全剧情分支总图', '原篇 · DLC「白夜花」 · 隐藏故事线 ｜ 55 章 · 57 个选择节点 · 21 个结局', 1, 'OVERVIEW')
    # 三个入口
    entry_y = 300
    d.rounded_rectangle((90, entry_y, 3700, entry_y + 520), radius=26, fill=PANEL, outline=LINE, width=2)
    d.text((130, entry_y + 25), '三个入口，三条互不干涉的故事线', font=font(FONT_B, 26), fill=INK)
    entries = [
        (150, '开始游戏 · 原篇', '27 章 / 10 个共同章节', 'ch00 → ch05 → 5 条分流', SUI),
        (1320, 'DLC · 白夜花', '17 章 / 31 个选择节点', 'dlc00 → dlc08 → 7 个结局', DLC),
        (2490, '设置 · 隐藏开关', '11 章 / 8 个选择节点', '开关开启 → 隐藏故事线', YAN),
    ]
    for x, t1, t2, t3, c in entries:
        d.rounded_rectangle((x, entry_y + 90, x + 1050, entry_y + 430), radius=20, fill=WHITE, outline=c, width=4)
        d.rectangle((x, entry_y + 90, x + 1050, entry_y + 120), fill=c)
        d.text((x + 26, entry_y + 145), t1, font=font(FONT_B, 26), fill=INK)
        d.text((x + 26, entry_y + 205), t2, font=font(FONT, 20), fill=MUTED)
        d.text((x + 26, entry_y + 255), t3, font=font(FONT, 18), fill=c)
        if x == 2490:
            pill(d, x + 26, entry_y + 315, 400, 44, '默认关闭 · 入口藏在设置内', YAN, WHITE, 17)
        else:
            pill(d, x + 26, entry_y + 315, 290, 44, '标题界面入口', c, WHITE, 17)
    # 三栏
    cols = [
        (90, '原篇', '11 个结局', SUI, [
            ('共同线 10 章', 'ch00—ch05；第五章五向分流'),
            ('小穗线 7 章', 'sui01—sui07；True/Good/Bad + After'),
            ('小汐线 7 章', 'shio01—shio07；True/Good/Bad + After'),
            ('共同尾声 2 章', 'ch99 Bad · ch99n Normal'),
            ('三人隐藏 1 章', 'omake01；穗≥15 且 汐≥15'),
        ]),
        (1320, 'DLC「白夜花」', '7 个结局', DLC, [
            ('前八章 30 个选择', 'dlc00—dlc07；祭典、旧日记、灯塔'),
            ('终章 6 个选项', 'dlc08；按好感 55 与隐藏标记分流'),
            ('单女主 2 条', 'dlc_sui_good · dlc_shio_good'),
            ('双女主 2 条', 'dlc_yuri_good · dlc_yuri_bad'),
            ('离开/独行/隐藏 3 条', 'dlc_leave · dlc_alone · dlc_true'),
        ]),
        (2550, '隐藏故事线', '3 个结局', YAN, [
            ('前八章 8 个选择', 'yan00—yan05；家中、卧室、祭典'),
            ('终章三向分流', 'yan05 最后一次选择'),
            ('True End', 'yan_together · 门锁之外'),
            ('两个 Bad End', 'yan_cage · 只属于我们的房间；yan_lost · 红线断口'),
            ('默认关闭', '标题与主界面不显示名称/入口'),
        ]),
    ]
    col_y = 880
    for x, name, count, c, items in cols:
        d.rounded_rectangle((x, col_y, x + 1090, 2290), radius=26, fill=PANEL, outline=c, width=3)
        d.rectangle((x, col_y, x + 1090, col_y + 95), fill=c)
        d.text((x + 30, col_y + 20), name, font=font(FONT_B, 30), fill=WHITE)
        d.text((x + 30, col_y + 60), count + '  ·  独立入口', font=font(FONT, 17), fill=(255, 245, 245))
        yy = col_y + 125
        for t1, t2 in items:
            d.ellipse((x + 28, yy + 10, x + 42, yy + 24), fill=c)
            d.text((x + 58, yy), t1, font=font(FONT_B, 18), fill=INK)
            fit_text(d, t2, 960, 58, 16, MUTED, FONT, 11, 1.22, 'left', x + 58, yy + 30)
            yy += 105
    # 底部统计条
    d.rounded_rectangle((90, 2320, 3700, 2420), radius=18, fill=(235, 228, 214), outline=LINE, width=2)
    stats = [('55', '章节'), ('57', '选择节点'), ('21', '结局'), ('3', '故事线'), ('26,721', '文本行')]
    for i, (n, l) in enumerate(stats):
        xx = 160 + i * 700
        d.text((xx, 2335), n, font=font(FONT_B, 32), fill=INK)
        d.text((xx + 105, 2346), l, font=font(FONT, 17), fill=MUTED)
    img.save(os.path.join(OUT, '01_总览.png'))
    return img


# =========================================================
# 02 原篇
# =========================================================
def page_original():
    img, d = page('原篇｜共同线与 11 个结局', '27 章 · 10 章共同线 · 第五章五向分流 · 小穗 4 / 小汐 4 / 共同 2 / 三人隐藏 1', 2, 'ORIGINAL')
    common = [
        ('ch00', '序章 · 渡轮与海风', '回到胧月岛；渡轮上初遇小穗与小汐'),
        ('ch01', '第一章 · 缘结研究会', '加入研究会；第一个选择决定靠近谁'),
        ('ch01b', '间章 · 社团见学', '发传单 / 陪健太 / 和小穗送面包 / 图书馆'),
        ('ch02', '第二章 · 面粉与晨光', '白麦亭打工；面包与清晨拉近距离'),
        ('ch02b', '间章 · 梅雨与伞', '送伞给小穗 / 接小汐的伞 / 三人挤一把伞'),
        ('ch03', '第三章 · 海边的合宿', '海边合宿；两条心意同时升温'),
        ('ch03b', '间章 · 神社大扫除', '系红绳 / 收食盒 / 听源爷爷讲龙神传说'),
        ('ch04', '第四章 · 夏天的面包', '祭典准备；三角关系逐渐明朗'),
        ('ch04b', '间章 · 渡轮上的客人', '挡镜头 / 去海边 / 帮船长搬货'),
        ('ch05', '第五章 · 月见祭前夜', '最终分流：白麦亭 / 海边 / 神社 / 收起心意 / 隐藏选项'),
    ]
    x0, w0 = 90, 570
    y = 230
    boxes = []
    for i, (cid, title, body) in enumerate(common):
        h = 200 if cid == 'ch05' else 140
        badge = '5 选' if cid == 'ch05' else ('1 选' if cid in ('ch01', 'ch01b', 'ch02b', 'ch03b', 'ch04b') else '')
        if cid == 'ch05':
            body = '① 白麦亭 → 小穗线\n② 海边 → 小汐线\n③ 神社 → 擦肩 Bad\n④ 收起心意 → 普通 Normal\n⑤ 隐藏（穗≥15 且 汐≥15）→ 三人线'
        node(d, x0, y, w0, h, title, body, COMMON, PANEL, badge, 19, 12 if cid != 'ch05' else 13)
        boxes.append((x0, y, w0, h))
        y += h + 22
        if i < len(common) - 1:
            arrow(d, (x0 + w0 // 2, y - 22), (x0 + w0 // 2, y), COMMON, 4, 10)
    # 五条分流泳道
    lanes = [
        ('小穗线', SUI, 500, 310, 'Sui'),
        ('小汐线', SHIO, 840, 310, 'Shio'),
        ('擦肩 Bad', BAD, 1180, 310, 'Bad'),
        ('普通 Normal', NORMAL, 1520, 310, 'Normal'),
        ('三人隐藏线', YAN if False else (139, 92, 156), 1860, 310, 'Omake'),
    ]
    lane_x = 760
    for name, c, ly, lh, tag in lanes:
        d.rounded_rectangle((lane_x, ly, 3710, ly + lh), radius=22, fill=(250, 247, 240), outline=(230, 222, 209), width=2)
        pill(d, lane_x + 8, ly + lh // 2 - 24, 160, 48, name, c, WHITE, 17)
        # 从 ch05 到泳道标签
        arrow(d, (660, 1770), (lane_x + 4, ly + lh // 2), c, 4, 12,
              curve=(710, 1770) if ly < 1700 else (710, ly + lh // 2))
    # 小穗线
    sui_nodes = [
        ('sui01', '第六章 · 麦田里的告白', '麦田告白；自动 +7 小穗'),
        ('sui02', '第七章 · 月见祭', '月见祭之舞；自动 +4'),
        ('sui03', '第八章 · 消失的代价', '妖精血脉的代价；自动 +4'),
        ('sui04', '第九章 · 看得见的手', '能否被看见；自动 +4'),
        ('sui05', '第十章 · 缘种', '缘种与去留；自动 +4'),
        ('sui06', '终章 · 小麦色的未来', '终章选择 → True / Good / Bad'),
    ]
    xn = 950
    sn_boxes = []
    for cid, t, b in sui_nodes:
        node(d, xn, 530, 330, 245, t, b, SUI, PANEL, '1 选' if cid == 'sui06' else '', 18, 13)
        sn_boxes.append((xn, 530, 330, 245))
        xn += 348
    for a, b in zip(sn_boxes, sn_boxes[1:]):
        connector(d, a, b, SUI)
    # endings column
    ex, ew = 3090, 580
    true = ending_card(d, ex, 520, ew, 68, 'True · 小麦色的永远', 'sui_true', 'sui06 结算 ≥65', 'true', True)
    after = ending_card(d, ex, 596, ew, 62, 'After · 麦田里的婚礼', 'sui_after', 'True 后阅读后日谈', 'after', True)
    good = ending_card(d, ex, 666, ew, 60, 'Good · 面包与明天', 'sui_good', '35—64', 'good', True)
    bad = ending_card(d, ex, 734, ew, 60, 'Bad · 会忘记的约定', 'sui_bad', '<35', 'bad', True)
    for tgt in (true, good, bad):
        arrow(d, (3038, 650), (ex, tgt[1] + tgt[3] / 2), SUI, 3, 9)
    arrow(d, (ex + ew // 2, true[1] + true[3]), (ex + ew // 2, after[1]), AFTER, 3, 9)
    # 小汐线
    shio_nodes = [
        ('shio01', '第六章 · 海边的告白', '海边告白；自动 +4 小汐'),
        ('shio02', '第七章 · 龙神的约定', '龙神约定；自动 +4'),
        ('shio03', '第八章 · 龙珠', '龙珠与归还；自动 +4'),
        ('shio04', '第九章 · 最后的夏日', '最后的夏日；自动 +4'),
        ('shio05', '第十章 · 月见祭之夜', '月见祭之夜；自动 +4'),
        ('shio06', '终章 · 夏日不会结束', '终章选择 → True / Good / Bad'),
    ]
    xn = 950
    sh_boxes = []
    for cid, t, b in shio_nodes:
        node(d, xn, 870, 330, 245, t, b, SHIO, PANEL, '1 选' if cid == 'shio06' else '', 18, 13)
        sh_boxes.append((xn, 870, 330, 245))
        xn += 348
    for a, b in zip(sh_boxes, sh_boxes[1:]):
        connector(d, a, b, SHIO)
    true2 = ending_card(d, ex, 860, ew, 68, 'True · 龙与海的诗', 'shio_true', 'shio06 结算 ≥65', 'true', True)
    after2 = ending_card(d, ex, 936, ew, 62, 'After · 龙宫的新年', 'shio_after', 'True 后阅读后日谈', 'after', True)
    good2 = ending_card(d, ex, 1006, ew, 60, 'Good · 夏日不会结束', 'shio_good', '35—64', 'good', True)
    bad2 = ending_card(d, ex, 1074, ew, 60, 'Bad · 沉睡的龙神', 'shio_bad', '<35', 'bad', True)
    for tgt in (true2, good2, bad2):
        arrow(d, (3038, 990), (ex, tgt[1] + tgt[3] / 2), SHIO, 3, 9)
    arrow(d, (ex + ew // 2, true2[1] + true2[3]), (ex + ew // 2, after2[1]), AFTER, 3, 9)
    # 其他三条
    node(d, 950, 1210, 420, 245, '尾声 · 擦肩而过的缘分', '第五章选“先去神社”\n没有跳成缘结之舞', BAD, PANEL, '无选择', 19, 14)
    ending_card(d, 1440, 1210, 760, 245, 'Bad End · 擦肩而过的缘分', 'common_bad', 'ch05 → ch99', 'bad', False)
    node(d, 950, 1550, 420, 245, '尾声 · 普通的夏天', '第五章选“收起心意，离开岛”\n明确的告别', NORMAL, PANEL, '无选择', 19, 14)
    ending_card(d, 1440, 1550, 760, 245, 'Normal End · 普通的夏天', 'common_normal', 'ch05 → ch99n', 'normal', False)
    node(d, 950, 1890, 420, 245, '隐藏 · 三个人的缘结', '第五章隐藏选项\n小穗≥15 且 小汐≥15', (139, 92, 156), PANEL, '条件选项', 19, 14)
    ending_card(d, 1440, 1890, 760, 245, '隐藏 End · 月下的三人', 'omake', 'ch05 → omake01', 'hidden', False)
    # 底部注释
    fit_text(d, '原篇结局判定：小穗/小汐线在终章结算时先判 ≥65 为 True，再判 ≥35 为 Good，否则 Bad；两个 After 需在 True 结局画面阅读后日谈解锁。',
             3550, 100, 18, MUTED, FONT, 13, 1.2, 'left', 90, 2270)
    img.save(os.path.join(OUT, '02_原篇.png'))
    return img


# =========================================================
# 03 DLC
# =========================================================
def page_dlc():
    img, d = page('DLC「白夜花」｜17 章与 7 个结局', '32—33 个选择节点 · 终章 6 个选项 · 6 个普通结局 + 1 个隐藏结局', 3, 'DLC')
    chapters = [
        ('dlc00', 'DLC 序章 · 回到胧月岛', '重逢 / 旧日记 / 气象塔 / 面包分配', '4 选'),
        ('dlc01', '第一章 · 转学生与旧舞台', '对台词 / 衣装 / “替代”心结 / 钥匙', '4 选'),
        ('dlc02', '第二章 · 白夜花祭实行委员会', '摊位 / 面包名字 / 学生会 / 空白签', '4 选'),
        ('dlc03', '第三章 · 雨夜的灯塔', '地下室 / 烫伤与鳞片 / 伞 / 牵手', '4 选'),
        ('dlc04', '第四章 · 旧日记与两个名字', '配方本 / 求证 / 真相 / 鳞片归属', '4 选'),
        ('dlc05', '第五章 · 祭典前夜', '红绳 / 钥匙 / 承诺 / 三张签', '4 选'),
        ('dlc06', '第六章 · 白夜花祭', '侧幕 / 花束 / 谢幕后走向谁', '3 选'),
        ('dlc07', '第七章 · 潮声之下', '木板与海洞 / 争执站位 / 祭坛', '3 选'),
    ]
    x = 100
    boxes = []
    for cid, t, b, badge in chapters:
        node(d, x, 270, 430, 200, t, b, DLC, PANEL, badge, 19, 13)
        boxes.append((x, 270, 430, 200))
        x += 462
    for a, b in zip(boxes, boxes[1:]):
        connector(d, a, b, DLC)
    node(d, 1400, 570, 1000, 220, 'dlc08 · 终章「白夜之后」', '6 个选项：按当前小穗/小汐好感与隐藏标记分流\n终章本身不再增加好感', GOLD, (252, 246, 228), '6 选', 24, 16)
    arrow(d, (3640, 470), (2400, 570), DLC, 5, 14, curve=(3200, 540))
    # 7 ending cards
    top_y, bot_y = 960, 1550
    cards = []
    cards.append(ending_card(d, 100, top_y, 830, 420, '① 小穗 Good · 小麦色的白夜', 'dlc_sui_good', '小穗≥55；dlc_route_sui', 'dlc', False))
    cards.append(ending_card(d, 990, top_y, 830, 420, '② 小汐 Good · 龙与潮汐的黎明', 'dlc_shio_good', '小汐≥55；dlc_route_shio', 'dlc', False))
    # fork node
    node(d, 1900, 780, 760, 110, '③ 双女主分歧', 'dlc_route_yuri_fork：两个选择', DLC, (245, 240, 255), '1 选', 22, 14)
    cards.append(ending_card(d, 1900, top_y, 830, 420, '③A 双女主 Good · 两朵白夜花', 'dlc_yuri_good', '祝她们幸福；dlc_route_yuri_good', 'dlc', False))
    cards.append(ending_card(d, 2790, top_y, 830, 420, '③B 双女主 Bad · 潮汐带走了名字', 'dlc_yuri_bad', '抓住小汐的手；dlc_route_yuri_bad', 'dlc', False))
    cards.append(ending_card(d, 600, bot_y, 830, 400, '④ 双人离开 · 没有告别的春天', 'dlc_leave', '一个人离开；dlc_route_leave', 'dlc', False))
    cards.append(ending_card(d, 1500, bot_y, 830, 400, '⑤ 独行 Bad · 白夜之后', 'dlc_alone', '什么都不选；dlc_route_alone', 'dlc', False))
    cards.append(ending_card(d, 2400, bot_y, 830, 400, '⑥ 隐藏 · 三个人的团圆', 'dlc_true', '5 个普通结局后；dlc_route_true', 'hidden', False))
    # arrows from dlc08 / fork
    for tgt in cards[:2]:
        arrow(d, (1900, 790), (tgt[0] + tgt[2] / 2, tgt[1]), GOLD, 4, 12, curve=(1700, 850))
    for tgt in cards[2:4]:
        arrow(d, (2280, 890), (tgt[0] + tgt[2] / 2, tgt[1]), DLC, 4, 12, curve=(2350, 930))
    for tgt in cards[4:6]:
        arrow(d, (1600, 790), (tgt[0] + tgt[2] / 2, tgt[1]), GOLD, 4, 12, curve=(1500, 900))
    arrow(d, (2100, 790), (cards[6][0] + cards[6][2] / 2, cards[6][1]), YAN, 4, 12, curve=(2250, 1050))
    # notes
    d.rounded_rectangle((90, 2070, 3710, 2400), radius=20, fill=(250, 247, 240), outline=LINE, width=2)
    fit_text(d, '终章选项 1、2 只在对应好感 ≥55 时出现；选项 6 只在已归档 5 个 DLC 普通结局后出现。选项 3、4、5 无条件显示。',
             3500, 60, 18, INK, FONT, 13, 1.2, 'left', 120, 2090)
    fit_text(d, '七条结局路线中段都有同一选择：“握紧她们”小穗/小汐 +3/+3；“松开手” -1/-1。该选择只改变数值与台词气氛，不改变结局归属。',
             3500, 60, 18, MUTED, FONT, 13, 1.2, 'left', 120, 2145)
    fit_text(d, 'DLC 七个条目：普通 6 个（含双女主 Bad、双人离开、独行 Bad）+ 隐藏 1 个；普通结局计数只看是否归档，不看好坏，重复达成同一结局不重复计数。',
             3500, 100, 18, MUTED, FONT, 13, 1.2, 'left', 120, 2205)
    img.save(os.path.join(OUT, '03_DLC.png'))
    return img


# =========================================================
# 04 隐藏线
# =========================================================
def page_hidden():
    img, d = page('隐藏故事线｜11 章与 3 个结局', '设置深处的小开关 → 进入隐藏故事 ｜ 8 个选择节点 ｜ 支线与原篇/DLC 互不干涉', 4, 'HIDDEN（剧透）')
    # gate
    d.rounded_rectangle((90, 260, 700, 500), radius=22, fill=(252, 238, 241), outline=YAN, width=4)
    d.text((118, 282), '设置面板右下角', font=font(FONT_B, 22), fill=INK)
    d.text((118, 320), '隐藏开关：关 → 开', font=font(FONT, 19), fill=YAN)
    pill(d, 118, 370, 250, 42, '进入隐藏故事', YAN, WHITE, 16)
    d.text((118, 430), '标题/主界面无入口、无名称', font=font(FONT, 15), fill=MUTED)
    arrow(d, (700, 380), (750, 520), YAN, 5, 14)
    # 8 chapter cards one row
    chapters = [
        ('yan00', '月蚀序章 · 转校生', '另一条时间线；校门初遇', '3 选'),
        ('yan01', '第一章 · 只有她知道的结', '雨声；旧结；去家里的邀请', '3 选'),
        ('yan02', '第二章 · 雨夜的家', '卧室门缝；上锁前的夜晚', '3 选'),
        ('yan02b', '间章 · 同一张床的早晨', '同床醒来；手机与边界', '3 选'),
        ('yan03', '第三章 · 上锁的房间', '钥匙；承诺；“这是病不是爱”', '3 选'),
        ('yan04', '第四章 · 月蚀祭前夜', '天台；红绳；明晚的约定', '3 选'),
        ('yan04b', '间章 · 祭典之夜', '祭典人群；追上去；红绳去留', '3 选'),
        ('yan05', '第五章 · 门后的两个人', '卧室门前的最终分流', '3 选'),
    ]
    x = 750
    boxes = []
    for cid, t, b, badge in chapters:
        node(d, x, 420, 360, 230, t, b, YAN, (253, 239, 241), badge, 17, 12)
        boxes.append((x, 420, 360, 230))
        x += 382
    for a, b in zip(boxes, boxes[1:]):
        connector(d, a, b, YAN, 3)
    # final fork
    node(d, 2450, 760, 1050, 180, 'yan05 · 最后一次选择', '三条终章分支；前面 7 个选择不改变终点，只改变好感、台词与场景强度', GOLD, (252, 246, 228), '分支点', 24, 15)
    arrow(d, (boxes[-1][0] + 180, 650), (2980, 760), YAN, 5, 14, curve=(3250, 700))
    # ending cards
    ends = [
        (230, 'True End · 门锁之外', 'yan_together', '选“伸出手：小汐，跟我走”', '小穗把钥匙交给小汐；两人不再用门锁证明爱。\n月蚀之后，门开着，灯也开着，两个人都在。', 'true'),
        (1340, 'Bad End · 只属于我们的房间', 'yan_cage', '选“退后一步，把门轻轻关上”', '主角替她们关上门。窗帘不再拉开，学校不再有她们的名字。\n只剩一间没有出口的房间与彼此。', 'bad'),
        (2450, 'Bad End · 红线断口', 'yan_lost', '选“拨通老师的电话”', '电话把两人送上同一班远行列车。\n多年后明信片只有一句“我们还活着”。', 'bad'),
    ]
    for x, t, eid, trig, desc, kind in ends:
        c, fill = ((GOLD, (252, 245, 223)) if kind == 'true' else (BAD, (251, 230, 230)))
        d.rounded_rectangle((x, 1010, x + 1050, 1450), radius=18, fill=fill, outline=c, width=4)
        d.rectangle((x, 1010, x + 1050, 1042), fill=c)
        d.text((x + 24, 1022), eid, font=font(FONT_B, 15), fill=WHITE)
        fit_text(d, t, 1000, 60, 25, INK, FONT_B, 15, 1.15, 'left', x + 24, 1060)
        d.text((x + 24, 1125), trig, font=font(FONT, 17), fill=c)
        fit_text(d, desc, 980, 230, 18, MUTED, FONT, 13, 1.3, 'left', x + 24, 1175)
    arrow(d, (2700, 940), (755, 1010), GOLD, 4, 12, curve=(1900, 960))
    arrow(d, (2750, 940), (1865, 1010), BAD, 4, 12, curve=(2200, 960))
    arrow(d, (2850, 940), (2975, 1010), BAD, 4, 12, curve=(2900, 960))
    # choice strip
    d.text((90, 1510), '八个选择节点｜每章 3 选，结局只由 yan05 决定', font=font(FONT_B, 24), fill=INK)
    d.text((90, 1550), '★ 为 True End 推荐路径；数值在 0—100 截断，负数不会导致失败', font=font(FONT, 16), fill=MUTED)
    opts = [
        ('yan00', ['① 并肩 +1/+3 ★', '② 回应小穗 +3/+1', '③ 保持距离 -2/-1']),
        ('yan01', ['① 答应去 +2/+3 ★', '② 婉拒 -1/-3', '③ 只问小汐 0/+2']),
        ('yan02', ['① 敲门 -3/+2 ★', '② 退回 +1/-1', '③ 叫小穗 +1/+1']),
        ('yan02b', ['① 单独谈 -2/+3 ★', '② 退开 +2/-1', '③ 告诉老师 -5/-2']),
        ('yan03', ['① 答应 +2/+3 ★', '② 说是病 -2/+1', '③ 甩开手 -5/-5']),
        ('yan04', ['① 收红绳 +2/+1 ★', '② 还红绳 +1/+2', '③ 拒绝 -3/-2']),
        ('yan04b', ['① 追上去 +2/+1 ★', '② 发消息 -3/-1', '③ 解红绳 -2/-2']),
        ('yan05', ['① 伸出手 → True', '② 关门 → Cage', '③ 拨电话 → Lost']),
    ]
    x = 90
    for cid, lines in opts:
        d.rounded_rectangle((x, 1600, x + 430, 2180), radius=16, fill=PANEL, outline=(224, 215, 202), width=2)
        d.text((x + 18, 1612), cid, font=font(FONT_B, 18), fill=YAN)
        yy = 1650
        for line in lines:
            star = '★' in line
            fit_text(d, line.replace(' ★', ''), 390, 55, 15, YAN if star else MUTED, FONT_B if star else FONT, 11, 1.2, 'left', x + 18, yy)
            if star:
                d.text((x + 390, 1654 + (yy - 1650)), '★', font=font(FONT_B, 18), fill=GOLD)
            yy += 70
        x += 462
    fit_text(d, 'True 推荐路径：并肩 → 答应去 → 敲门 → 单独谈 → 答应 → 收红绳 → 追上去 → 伸出手；实测最终小穗 4 / 小汐 21，进入 yan06_help。',
             3580, 70, 18, INK, FONT, 13, 1.2, 'left', 90, 2220)
    fit_text(d, '三个结局共用前八章；在 yan05 前手动存档，可一次收齐 True、囚笼 Bad 与断线 Bad。每次结局后系统自动创建 yan00 新周目，手动槽不受影响。',
             3580, 70, 18, MUTED, FONT, 13, 1.2, 'left', 90, 2270)
    img.save(os.path.join(OUT, '04_隐藏线.png'))
    return img


# =========================================================
# 05 21 ending index
# =========================================================
def page_endings():
    img, d = page('21 个结局索引', '原篇 11 · DLC 7 · 隐藏故事线 3 ｜ 名称、id 与达成条件', 5, 'ENDINGS')
    cols = [
        (80, '原篇 ｜ 11 个条目', SUI, [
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
            ('隐藏 · 月下的三人', 'omake', 'ch05 隐藏选项；穗/汐≥15', 'hidden'),
        ]),
        (1320, 'DLC「白夜花」｜ 7 个条目', DLC, [
            ('Good · 小麦色的白夜', 'dlc_sui_good', 'dlc08 选 1；小穗≥55', 'dlc'),
            ('Good · 龙与潮汐的黎明', 'dlc_shio_good', 'dlc08 选 2；小汐≥55', 'dlc'),
            ('Good · 两朵白夜花', 'dlc_yuri_good', '选 3 → 祝她们幸福', 'dlc'),
            ('Bad · 潮汐带走了名字', 'dlc_yuri_bad', '选 3 → 抓住小汐', 'dlc'),
            ('End · 没有告别的春天', 'dlc_leave', 'dlc08 选 4；一个人离开', 'dlc'),
            ('Bad · 白夜之后', 'dlc_alone', 'dlc08 选 5；什么都不选', 'dlc'),
            ('隐藏 · 三个人的团圆', 'dlc_true', '5 个普通结局后；选 6', 'hidden'),
        ]),
        (2560, '隐藏故事线 ｜ 3 个条目', YAN, [
            ('True · 门锁之外', 'yan_together', 'yan05 选“伸出手”；门打开', 'true'),
            ('Bad · 只属于我们的房间', 'yan_cage', 'yan05 选“退后一步”；门关上', 'bad'),
            ('Bad · 红线断口', 'yan_lost', 'yan05 选“拨通老师的电话”', 'bad'),
        ]),
    ]
    for x, head, c, items in cols:
        w = 1160
        d.rounded_rectangle((x, 250, x + w, 2390), radius=22, fill=(250, 247, 240), outline=LINE, width=2)
        d.rectangle((x, 250, x + w, 330), fill=c)
        d.text((x + 24, 270), head, font=font(FONT_B, 24), fill=WHITE)
        y = 355
        ch = 176 if len(items) == 11 else (240 if len(items) == 7 else 300)
        gap = 12
        for t, eid, cond, kind in items:
            ending_card(d, x + 22, y, w - 44, ch, t, eid, cond, kind, False)
            y += ch + gap
    # bottom notes
    fit_text(d, '图鉴总数 X / 21：隐藏故事线的 3 个 secret 条目在未解锁前只显示“？？？ · 隐藏结局”；DLC 普通结局计数 N / 6 只统计 dlc_sui_good、dlc_shio_good、dlc_yuri_good、dlc_yuri_bad、dlc_leave、dlc_alone。',
             3550, 70, 17, MUTED, FONT, 12, 1.2, 'left', 90, 2330)
    img.save(os.path.join(OUT, '05_21结局索引.png'))
    return img


imgs = [page_overview(), page_original(), page_dlc(), page_hidden(), page_endings()]
pdf_path = r'D:\unity\月影缘结-V4.0.0剧情分支图集.pdf'
imgs[0].save(pdf_path, save_all=True, append_images=imgs[1:], resolution=180.0)
print('pdf', pdf_path)
for i, im in enumerate(imgs, 1):
    print(i, im.size)
