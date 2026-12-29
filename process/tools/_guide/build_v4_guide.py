# -*- coding: utf-8 -*-
"""生成《月影缘结》V4.0.0 完整攻略（在 v3.1.3 攻略基础上增量更新）。"""
import copy
import os
import shutil
from docx import Document
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

SRC = r'D:\unity\月影缘结-v3.1.3攻略.docx'
DST = r'D:\unity\月影缘结-v4.0.0攻略.docx'

if not os.path.isfile(SRC):
    raise FileNotFoundError(SRC)
shutil.copy2(SRC, DST)
doc = Document(DST)


def set_run_font(run, cn='宋体', size=12, bold=False, color=(0, 0, 0)):
    run.font.name = 'Times New Roman'
    rPr = run._element.get_or_add_rPr()
    rFonts = rPr.find(qn('w:rFonts'))
    if rFonts is None:
        rFonts = OxmlElement('w:rFonts')
        rPr.append(rFonts)
    rFonts.set(qn('w:eastAsia'), cn)
    rFonts.set(qn('w:ascii'), 'Times New Roman')
    rFonts.set(qn('w:hAnsi'), 'Times New Roman')
    run.font.size = Pt(size)
    run.bold = bold
    run.font.color.rgb = RGBColor(*color)


def replace_text(p, text):
    if p.runs:
        p.runs[0].text = text
        for r in p.runs[1:]:
            r.text = ''
    else:
        r = p.add_run(text)
        set_run_font(r, '宋体', 12)


def find_p(text, start=0):
    for p in doc.paragraphs[start:]:
        if p.text.strip() == text:
            return p
    raise ValueError('paragraph not found: ' + text[:40])


def style_body(p, indent=True):
    pf = p.paragraph_format
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    pf.space_before = Pt(0)
    pf.space_after = Pt(0)
    pf.line_spacing = 1.5
    if indent:
        pf.first_line_indent = Pt(24)
    else:
        pf.first_line_indent = Pt(0)
    for r in p.runs:
        set_run_font(r, '宋体', 12)


def make_para(text, style='Normal', indent=True):
    p = doc.add_paragraph(style=style)
    p.add_run(text)
    style_body(p, indent)
    return p


def make_heading(text, level=2):
    p = doc.add_paragraph(style='Heading %d' % level)
    p.add_run(text)
    pf = p.paragraph_format
    pf.keep_with_next = True
    if level == 1:
        pf.page_break_before = True
        pf.space_before = Pt(14)
        pf.space_after = Pt(6)
        for r in p.runs:
            set_run_font(r, '黑体', 16, True)
    else:
        pf.space_before = Pt(11)
        pf.space_after = Pt(5)
        for r in p.runs:
            set_run_font(r, '黑体', 14, True)
    return p


def insert_after(cursor, element):
    cursor._p.addnext(element._p)
    return element


def append_before_final(text, style='Normal', indent=True):
    p = make_para(text, style, indent)
    return p


def set_cell_shading(cell, color):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement('w:shd')
    shd.set(qn('w:fill'), color)
    tcPr.append(shd)


def set_table_borders(table):
    tblPr = table._tbl.tblPr
    borders = OxmlElement('w:tblBorders')
    for edge in ('top', 'left', 'bottom', 'right', 'insideH', 'insideV'):
        el = OxmlElement('w:' + edge)
        el.set(qn('w:val'), 'single')
        el.set(qn('w:sz'), '4')
        el.set(qn('w:space'), '0')
        el.set(qn('w:color'), '000000')
        borders.append(el)
    tblPr.append(borders)


def mark_row(row, header=False):
    trPr = row._tr.get_or_add_trPr()
    cant = OxmlElement('w:cantSplit')
    trPr.append(cant)
    if header:
        hdr = OxmlElement('w:tblHeader')
        trPr.append(hdr)


def set_cell(cell, text, align=WD_ALIGN_PARAGRAPH.LEFT, bold=False, header=False):
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    p = cell.paragraphs[0]
    p.alignment = align
    pf = p.paragraph_format
    pf.first_line_indent = Pt(0)
    pf.left_indent = Pt(0)
    pf.right_indent = Pt(0)
    pf.space_before = Pt(0)
    pf.space_after = Pt(0)
    pf.line_spacing = 1.0
    if p.runs:
        p.runs[0].text = text
        for r in p.runs[1:]:
            r.text = ''
    else:
        p.add_run(text)
    for r in p.runs:
        set_run_font(r, '宋体', 10.5, bold)
    if header:
        set_cell_shading(cell, 'D9D9D9')


def add_table_with_caption(caption, headers, rows, widths, aligns, font_size=10.5):
    cap = doc.add_paragraph(style='Caption')
    cap.add_run(caption)
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.keep_with_next = True
    cap.paragraph_format.space_before = Pt(4)
    cap.paragraph_format.space_after = Pt(4)
    for r in cap.runs:
        set_run_font(r, '宋体', 10.5)
    table = doc.add_table(rows=0, cols=len(headers))
    table.style = 'Table Grid'
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    # 表宽 16cm
    tblW = table._tbl.tblPr.find(qn('w:tblW'))
    if tblW is None:
        tblW = OxmlElement('w:tblW')
        table._tbl.tblPr.append(tblW)
    tblW.set(qn('w:type'), 'dxa')
    tblW.set(qn('w:w'), str(int(16 * 567)))
    for i, w in enumerate(widths):
        table.columns[i].width = Cm(w)
    # header
    row = table.add_row()
    mark_row(row, header=True)
    for i, h in enumerate(headers):
        set_cell(row.cells[i], h, WD_ALIGN_PARAGRAPH.CENTER, True, True)
    for values in rows:
        row = table.add_row()
        mark_row(row, header=False)
        for i, v in enumerate(values):
            set_cell(row.cells[i], v, aligns[i], False, False)
    for row in table.rows:
        for i, w in enumerate(widths):
            row.cells[i].width = Cm(w)
    return table


def append_table19_rows(table, new_rows):
    last_tr = copy.deepcopy(table.rows[-1]._tr)
    for values in new_rows:
        tr = copy.deepcopy(last_tr)
        table._tbl.append(tr)
        row = table.rows[-1]
        for i, v in enumerate(values):
            cell = row.cells[i]
            p = cell.paragraphs[0]
            for extra in cell.paragraphs[1:]:
                extra._p.getparent().remove(extra._p)
            if p.runs:
                p.runs[0].text = v
                for r in p.runs[1:]:
                    r.text = ''
            else:
                p.add_run(v)
            for r in p.runs:
                set_run_font(r, '宋体', 10.5, False)


# ---------- 封面 ----------
replace_text(find_p('完整攻略与全结局达成条件'), '完整攻略与全结局达成条件 · V4.0.0')
replace_text(find_p('原篇 v3.0.0 · DLC 白夜花 v3.1.3 自定义表情版'), '原篇 v3.0.0 · DLC 白夜花 v3.1.3 · 隐藏故事线 v4.0.0')
# 封面提示：在日期段后插入一行
date_p = find_p('2026 年 12 月')
tip = make_para('含隐藏故事线完整剧透 · 作者完整版', 'Normal', indent=False)
tip.alignment = WD_ALIGN_PARAGRAPH.CENTER
insert_after(date_p, tip)

# ---------- 1.1 ----------
replace_text(find_p('本攻略覆盖原篇与 v3.1.3 DLC 自定义表情版。两个入口共用同一份全局结局与自定义数据，进入 DLC 不会清空原篇已经解锁的结局。攻略中的数值以当前构建的剧本数据为准。'),
             '本攻略覆盖原篇、DLC「白夜花」与 V4.0.0 隐藏故事线。三个入口共用同一份全局结局与自定义数据，进入 DLC 或隐藏线不会清空原篇已经解锁的结局。攻略中的数值以 V4.0.0 当前构建的剧本数据为准。')
v4_note = make_para('Ver 4.0.0 在原篇与 DLC 剧本完全不变的基础上，新增一条完全独立的隐藏故事线：11 章、738 句、8 个选择节点、3 个专属结局；新增按故事线独立的剧情动作立绘；修复安卓横屏角色自定义卡片重叠、存档卡片文字挤压与隐藏线动作被固定立绘跳过的问题。隐藏线默认关闭，开启方式与完整分支见第六章。')
v4_note_p = find_p('Ver 3.1.3 在 3.1.2 基础上新增玩家自行上传表情立绘：两位女主各有 8 个心情槽位，可按剧情情绪自动切换；未上传的槽位继续使用内置立绘。详细操作与心情判定规则见 1.6 节。')
insert_after(v4_note_p, v4_note)
replace_text(find_p('DLC · 白夜花：进入 v3.1.3 追加篇，从 dlc00 开始。'), 'DLC · 白夜花：进入追加篇，从 dlc00 开始。')
replace_text(find_p('角色自定义：修改两位女主的显示名与立绘，设置会全局保存。'), '角色自定义：修改两位女主的显示名与立绘，并按故事线分别上传剧情动作；设置会全局保存。')
custom_bullet = find_p('角色自定义：修改两位女主的显示名与立绘，并按故事线分别上传剧情动作；设置会全局保存。')
settings_bullet = make_para('设置：调整文字速度、自动播放间隔与音量；隐藏故事开关也在这里（默认关闭），详见 6.1 节。', 'List Bullet', indent=False)
insert_after(custom_bullet, settings_bullet)
replace_text(find_p('内容规模方面，原篇共 27 章、11 个图鉴条目；DLC 共 17 章、7 个图鉴条目；两者合计 18 个图鉴条目。DLC 单周目至少 32 次选择，走双女主线时为 33 次，满足多选择、多分支的设计目标。原篇单周目最多 8 次选择，集中在共同线、路线终章与后日谈。'),
             '内容规模方面，原篇共 27 章、11 个图鉴条目；DLC 共 17 章、7 个图鉴条目；隐藏故事线共 11 章、3 个图鉴条目。全工程合计 55 章、26,721 句文本、57 个选择节点、21 个图鉴条目。DLC 单周目至少 32 次选择，走双女主线时为 33 次；隐藏线单周目固定 8 次选择；原篇单周目最多 8 次选择。')

# ---------- 1.4 ----------
replace_text(find_p('游戏顶栏共有八个按钮：菜单、存档、读档、设置、自动、倍速、跳段、隐藏。倍速按钮在 1×、2×、3×、5×之间循环；选项出现时不能调整倍速，避免在关键选择前误操作。'),
             '游戏顶栏共有八个按钮：菜单、存档、读档、设置、自动、倍速、跳段、收起。倍速按钮在 1×、2×、3×、5×之间循环；选项出现时不能调整倍速，避免在关键选择前误操作。')
replace_text(find_p('跳段用于跳过本段已读剧情，遇到选项或结局会自动停下，因此不会替玩家做选择。自动播放只推进文本，不替玩家选择。隐藏按钮收起全部界面，便于观看背景与立绘。'),
             '跳段用于跳过本段已读剧情，遇到选项或结局会自动停下，因此不会替玩家做选择。自动播放只推进文本，不替玩家选择。收起按钮隐藏全部界面，便于观看背景与立绘；顶栏原名“隐藏”已改为“收起”，避免与隐藏故事线混淆。')
replace_text(find_p('图1 游戏主界面：左上为两位女主的好感度，右上为八个功能按钮，底部为剧情字幕'),
             '图1 游戏主界面：左上为两位女主的好感度，右上为功能按钮，底部为剧情字幕')

# ---------- 1.5 ----------
route_note = make_para('V4.0.0 的存档新增 route 字段，用于区分原篇、DLC 与隐藏故事线。隐藏线存档在隐藏开关关闭时，会在读档面板显示为“隐藏内容 · 未开启”并拒绝读取；重新开启后即可正常恢复。原篇与 DLC 存档不受这个开关影响。',
                       'Normal', True)
load_p = find_p('读档会恢复章节、行号、两位女主的好感、路线标记、隐藏标记，以及存档时的自定义名字与立绘。DLC 存档在读取时，如果全局已经满足隐藏解锁，会补写 hidden_unlocked，因此老存档也能看到终章第六项。')
insert_after(load_p, route_note)
replace_text(find_p('角色自定义中，两位女主的名字可以分别修改，立绘默认跟随剧情表情，也可以锁定为内置的 8 套立绘之一。自定义设置全局保存，读档时会恢复存档时的状态，而不是当前设置。'),
             '角色自定义中，两位女主的名字可以分别修改，立绘默认跟随剧情表情，也可以锁定为内置的 8 套立绘之一。自定义设置全局保存，读档时会恢复存档时的状态，而不是当前设置；V4.0.0 新增的剧情动作按故事线分别保存，不受读档影响，详见 1.7 节。')

# ---------- 1.7 插入到图2题注之后 ----------
cap2 = find_p('图2 v3.1.3 自定义表情立绘面板：八个心情槽位可分别上传、替换或清除')
cursor = cap2
h17 = make_heading('1.7 按故事线独立的剧情动作立绘（v4.0.0 新增）', 2)
insert_after(cursor, h17); cursor = h17
texts_17 = [
    'V4.0.0 在 1.6 的八个心情表情槽之外，新增了一组独立的“剧情动作立绘”。小穗与小汐各有三个动作槽，分别对应原篇、DLC「白夜花」与隐藏故事线。动作槽只负责“动作 / 侧身”这一情绪；平静、微笑、害羞、惊讶、眨眼、难过、生气等表情仍由 1.6 的八个心情槽控制。',
    '入口在角色自定义面板：先选择 A · 小穗或 B · 小汐，再点击“剧情动作立绘 · 按故事线独立”。面板顶部有三个页签“原篇动作 / DLC 白夜花动作 / 隐藏故事动作”；隐藏故事页签只在设置里开启隐藏开关后出现。每个页签下都有“上传动作”“替换动作”“清除本线动作”三个按钮。',
    '同一条故事线内上传的图片只会覆盖该线。例如在原篇页签上传小穗动作后，切到 DLC 页签，小穗仍显示“未上传 · 使用内置动作”；两条线的图片互不覆盖，隐藏线也独立保存。上传支持 PNG、JPG、JPEG、WEBP，单文件不超过 20MB，图片至少 64×64；导入时自动把最长边压缩到 1600 像素，并保存到本机 CustomPortraits 文件夹。',
    '动作图优先于固定立绘。进入某条剧情线后，“动作 / 侧身”情绪会优先使用该线已上传的动作图；即使玩家在角色自定义里锁定了一套固定立绘，动作槽仍然生效。其他情绪仍遵循固定立绘的选择。若动作图被手动删除或移动，游戏会回退到该线的内置动作，不会导致读档失败。',
    '推荐用法：原篇、DLC、隐藏线分别上传不同风格的动作图，用页签切换检查；清除只删除当前线路的当前角色动作，不影响另外两条线，也不影响八个表情槽、角色名字或存档。开关关闭时隐藏页签会隐藏，但已上传的隐藏线动作不会删除，重新开启后可继续使用。',
]
for t in texts_17:
    p = make_para(t, 'Normal', True); insert_after(cursor, p); cursor = p

# ---------- 4.1 全结局表说明 ----------
replace_text(find_p('表19汇总原篇与 DLC 的 18 个图鉴条目。达成条件一列给出路线、阈值与关键选项；追加内容一列标明是否有后日谈。结局名称后的英文 id 可用于对照游戏内的结局图鉴与存档。'),
             '表19汇总原篇、DLC 与隐藏故事线的 21 个图鉴条目。达成条件一列给出路线、阈值与关键选项；追加内容一列标明是否有后日谈。结局名称后的英文 id 可用于对照游戏内的结局图鉴与存档。')
replace_text(find_p('表中的“小穗≥65”“小汐≥55”等均为进入判定时的当前数值，不是历史最大值。原篇的 True/Good/Bad 按标签顺序自上而下判定：先看是否≥65，再看是否≥35，否则落入 Bad。DLC 终章则是按选项的显示条件判定，不满足条件的选项直接不显示。'),
             '表中的“小穗≥65”“小汐≥55”等均为进入判定时的当前数值，不是历史最大值。原篇的 True/Good/Bad 按标签顺序自上而下判定：先看是否≥65，再看是否≥35，否则落入 Bad。DLC 终章则是按选项的显示条件判定，不满足条件的选项直接不显示。隐藏线的三个结局由 yan05 最后一次选择直接决定，不做好感阈值判定。')
replace_text(find_p('按修复后的数值，18 个图鉴条目全部可达。原篇两个 Bad End（sui_bad、shio_bad）的判定条件是低于 35，而小穗线最低约 34、小汐线最低约 33，因此在低好感路线的终章选择不表态的 0 选项即可触发。DLC 的 7 个条目也全部可达。'),
             '按修复后的数值，21 个图鉴条目全部可达。原篇两个 Bad End（sui_bad、shio_bad）的判定条件是低于 35，而小穗线最低约 34、小汐线最低约 33，因此在低好感路线的终章选择不表态的 0 选项即可触发。DLC 的 7 个条目与隐藏线的 3 个条目也全部可达；隐藏线三条终章路径均已完成自动通关验证。')
replace_text(find_p('结局图鉴显示“已解锁 X / 18”和“DLC 普通结局 N / 6”。X 统计所有已归档的结局 id，包括原篇与 DLC、普通与隐藏；N 只统计 DLC 中 hidden 为假的 6 个普通结局，用于隐藏线解锁。'),
             '结局图鉴显示“已解锁 X / 21”和“DLC 普通结局 N / 6”。X 统计所有已归档的结局 id，包括原篇、DLC 与隐藏故事线；N 只统计 DLC 中 hidden 为假的 6 个普通结局，用于 DLC 隐藏结局解锁。隐藏线的 3 个结局为 secret 条目，未解锁前只显示“？？？ · 隐藏结局”，不会提前泄露标题。')
replace_text(find_p('达成任意结局时，系统会先把当前章节、行号、好感、路线标记与自定义名字写入结局存档，再把本周目信息加入归档列表，最后创建一个全新周目存档。原篇的新周目从 ch00 开始，DLC 的新周目从 dlc00 开始。整个过程不会覆盖 12 个手动槽。'),
             '达成任意结局时，系统会先把当前章节、行号、好感、路线标记与自定义名字写入结局存档，再把本周目信息加入归档列表，最后创建一个全新周目存档。原篇的新周目从 ch00 开始，DLC 的新周目从 dlc00 开始，隐藏线的新周目从 yan00 开始。整个过程不会覆盖 12 个手动槽。')
replace_text(find_p('如果想回到结局前继续尝试其他选项，应在终章最后一次选择前写一个手动存档，或使用自动存档。结局后直接点“继续游戏”会进入新周目，而不是回到结局画面。'),
             '如果想回到结局前继续尝试其他选项，应在终章最后一次选择前写一个手动存档，或使用自动存档。结局后直接点“继续游戏”会进入新周目，而不是回到结局画面。隐藏线若要一次收齐三个结局，应在 yan05 最后一次选择前存档，详见 6.7 节。')

# 表19 追加隐藏线 3 行
table19 = doc.tables[18]
append_table19_rows(table19, [
    ['19', '隐藏线 True End · 门锁之外（yan_together）', '隐藏故事线 · True', '设置开启隐藏开关 → 进入隐藏故事 → 走完 yan00—yan05；yan05 选“伸出手：小汐，跟我走” → yan06_help；读完全章', '—'],
    ['20', '隐藏线 Bad End · 只属于我们的房间（yan_cage）', '隐藏故事线 · Bad', '同上；yan05 选“退后一步，把门轻轻关上” → yan06_cage；读完全章', '—'],
    ['21', '隐藏线 Bad End · 红线断口（yan_lost）', '隐藏故事线 · Bad', '同上；yan05 选“拨通老师的电话” → yan06_lost；读完全章', '—'],
])

# ---------- 5.4 追加 FAQ ----------
last_faq = find_p('Android 上传：Android 点上传没有反应：第一次打开系统图片选择器需要几秒，等系统文件界面出现后选择一张本地图片；选择完成会回到表情面板并显示“已上传”。如果没有可选图片，可先把 PNG/JPG 放进手机相册或下载目录。')
cursor = last_faq
faqs = [
    '隐藏故事入口：看不到隐藏故事：先到设置界面右下角，把很小的“隐藏开关：关”点成“开”；开启后上方才会出现“进入隐藏故事”。标题界面与主界面不会出现该入口或名称。',
    '隐藏线读档：隐藏线存档读不了：先把隐藏开关打开。开关关闭时，读档面板会显示“隐藏内容 · 未开启”并拒绝读取，这是防止绕过隐藏入口的保护。',
    '隐藏动作页签：动作面板没有“隐藏故事”页签：同样需要先开启隐藏开关，再重新打开角色自定义的动作面板。已上传的隐藏线动作在开关关闭时不会删除。',
    '隐藏结局图鉴：图鉴里显示“？？？ · 隐藏结局”：这是 secret 条目的正常锁定状态，达成一次对应结局后才会显示标题。三个隐藏结局不提前显示名称，也不影响普通结局计数。',
    '隐藏线通关：三个隐藏结局能否一周目收齐：可以。在 yan05 最后一次选择前手动存档，分别选“伸出手”“退后一步”“拨通老师的电话”，每次结局后重新读档即可；详见 6.7 节。',
]
for t in faqs:
    p = make_para(t, 'List Bullet', indent=False); insert_after(cursor, p); cursor = p

# ---------- 删除旧结语，追加第 6 章 ----------
closing = find_p('按本攻略的顺序，原篇五个周目可以收齐全部 11 个条目，DLC 三个周目可以收齐 7 个条目，合计 18 个图鉴条目。若只想看剧情，不必追求全收集；在每个终章前留一个手动存档，就能用最少重复阅读看到最多分支。')
closing._p.getparent().remove(closing._p)

h6 = make_heading('6 V4.0.0 隐藏故事线（完整剧透）', 1)
body6 = make_para('本章包含隐藏线的入口位置、全部 8 个选择、三条终章路径与 3 个结局的完整剧透。若这份攻略要分发给玩家，请只保留第 1—5 章并删除本章；隐藏线的名称与入口不应出现在标题界面、宣传材料或公开攻略中。', 'Normal', True)
# 当前 body 末尾是 5.4 的最后一条；h6 已自动接在末尾

h61 = make_heading('6.1 开启方式与入口隔离', 2)
p61 = make_para('隐藏开关位于设置面板右下角，按钮尺寸刻意做得很小，文字为“隐藏开关：关”或“隐藏开关：开”。开启后，其上方才会出现“进入隐藏故事”按钮。标题界面与主界面都不会出现该线的按钮或名称；开关关闭时，设置里只保留小开关，不显示进入按钮。', 'Normal', True)
p62 = make_para('开关状态是全局设置，默认关闭。关闭时：读档面板会把隐藏线存档显示为“隐藏内容 · 未开启”并拒绝读取；角色自定义的动作面板不显示“隐藏故事”页签；结局图鉴中未解锁的隐藏结局只显示“？？？ · 隐藏结局”。这些限制用于防止从读档、动作面板或图鉴绕过隐藏性。', 'Normal', True)
p63 = make_para('重新开启后，已保存的隐藏线存档、已上传的隐藏线动作与已解锁的隐藏结局都会恢复可用，不需要重新上传或重走。原篇、DLC 的存档、结局与开关互不影响；隐藏线也不要求先通关原篇或 DLC。', 'Normal', True)

h62 = make_heading('6.2 故事定位与人物关系', 2)
p64 = make_para('隐藏线发生在另一条普通校园时间线，从 yan00 开始，与原篇、DLC 不共享剧情进度。主角悠是男性转学生，在这条线中更多承担旁观者与介入者的位置；恋爱关系的核心是小穗与小汐。小穗对小汐的占有欲、对小汐的依赖，以及小汐的顺从与恐惧，构成本条线的主要矛盾。', 'Normal', True)
p65 = make_para('内容包含雨夜家中、同床醒来的早晨、上锁的房间、月蚀祭前的红绳、祭典之夜、卧室门前的对峙等场景，包含百合关系、病娇占有欲、亲密肢体互动与大量语言、动作描写。三个结局都围绕两位女主的关系展开，不是玩家与其中一人的恋爱结局：True End 是两个人彼此选择，两个 Bad End 分别是囚笼与分离。', 'Normal', True)
p66 = make_para('这条线与原篇的三人隐藏线 omake、DLC 的隐藏结局 dlc_true 是三条不同内容。omake 是原篇共同线的三人短篇；dlc_true 需要 5 个 DLC 普通结局解锁；本条线只由设置里的隐藏开关控制，三者不要混为一谈。', 'Normal', True)

h63 = make_heading('6.3 章节结构', 2)
p67 = make_para('隐藏线共 11 章、738 句文本。前八章是共同铺垫，第五章最后一次选择才分流到三个终章；单条结局线约 350—360 句。三章终章不会同时出现，进入其中一个后本章结束即归档结局。', 'Normal', True)
add_table_with_caption(
    '表20 隐藏线章节结构',
    ['阶段', '章节', '章节标题', '功能'],
    [
        ['序章', 'yan00', '月蚀序章 · 转校生', '另一条时间线的开学日；校门初遇；第 1 个选择'],
        ['第一章', 'yan01', '第一章 · 只有她知道的结', '雨声、旧结与“去家里”的邀请；第 2 个选择'],
        ['第二章', 'yan02', '第二章 · 雨夜的家', '小穗家、卧室门缝与上锁前的夜晚；第 3 个选择'],
        ['间章', 'yan02b', '间章 · 同一张床的早晨', '同床醒来的早晨、手机与边界；第 4 个选择'],
        ['第三章', 'yan03', '第三章 · 上锁的房间', '钥匙、承诺与“这是病不是爱”的冲突；第 5 个选择'],
        ['第四章', 'yan04', '第四章 · 月蚀祭前夜', '天台、红绳与明晚的约定；第 6 个选择'],
        ['间章', 'yan04b', '间章 · 祭典之夜', '祭典人群、追上去与红绳的去留；第 7 个选择'],
        ['第五章', 'yan05', '第五章 · 门后的两个人', '卧室门前的最终分流；第 8 个选择'],
        ['终章 A', 'yan06_help', '第六章 · 门锁之外', 'True End：叫小汐走出房间'],
        ['终章 B', 'yan06_cage', '第六章 · 只属于我们的房间', 'Bad End：替她们关上门'],
        ['终章 C', 'yan06_lost', '第六章 · 红线断口', 'Bad End：拨通老师的电话'],
    ],
    [2.2, 2.3, 4.4, 7.1],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
)

h64 = make_heading('6.4 八个选择节点', 2)
p68 = make_para('隐藏线的八个选择全部无条件显示，没有好感门槛，也不会因为数值不足而锁死终章。小穗、小汐的增减会改变台词、场景强度与最终数值，但结局只由 yan05 的最后一次选择决定。好感下限为 0、上限为 100，负数不会让游戏失败。', 'Normal', True)
add_table_with_caption(
    '表21 隐藏线八个选择节点与好感',
    ['节点', '章节', '选项', '小穗', '小汐', '取向 / 用途'],
    [
        ['1', 'yan00', '主动和小汐并肩走进校门', '+1', '+3', '偏小汐；True 推荐'],
        ['1', 'yan00', '先回应小穗，和她聊两句', '+3', '+1', '偏小穗'],
        ['1', 'yan00', '什么都不说，保持距离', '-2', '-1', '双扣'],
        ['2', 'yan01', '答应去，想弄清楚她们之间到底是什么', '+2', '+3', '偏小汐；True 推荐'],
        ['2', 'yan01', '婉拒，不想介入两个人的关系', '-1', '-3', '双扣'],
        ['2', 'yan01', '只问小汐：你真的想去吗？', '0', '+2', '偏小汐'],
        ['3', 'yan02', '敲响卧室门，问小汐要不要回家', '-3', '+2', '偏小汐；True 推荐'],
        ['3', 'yan02', '悄悄退回客房，假装什么都没看见', '+1', '-1', '偏小穗'],
        ['3', 'yan02', '站在门外，叫小穗的名字', '+1', '+1', '平衡'],
        ['4', 'yan02b', '坚持和小汐单独说话', '-2', '+3', '偏小汐；True 推荐'],
        ['4', 'yan02b', '退开，把空间留给她们', '+2', '-1', '偏小穗'],
        ['4', 'yan02b', '把手机的事告诉老师', '-5', '-2', '重扣'],
        ['5', 'yan03', '答应她，暂时不说出去', '+2', '+3', '偏小汐；True 推荐'],
        ['5', 'yan03', '告诉她：这不是爱，是病，需要有人帮你们', '-2', '+1', '偏小汐但伤小穗'],
        ['5', 'yan03', '甩开她的手，说你要去告诉老师', '-5', '-5', '重扣'],
        ['6', 'yan04', '收下红绳，答应明晚去', '+2', '+1', 'True 推荐'],
        ['6', 'yan04', '把红绳还给她，说你会去，但不是为了抢人', '+1', '+2', '偏小汐'],
        ['6', 'yan04', '拒绝，告诉她你明天不会来', '-3', '-2', '双扣'],
        ['7', 'yan04b', '追上去，告诉她你会去', '+2', '+1', 'True 推荐'],
        ['7', 'yan04b', '留在天台，给老师发一条消息', '-3', '-1', '双扣'],
        ['7', 'yan04b', '解开红绳，回宿舍', '-2', '-2', '双扣'],
        ['8', 'yan05', '伸出手：小汐，跟我走。你不是任何人的东西。', '-2', '+5', '→ yan06_help / True'],
        ['8', 'yan05', '退后一步，把门轻轻关上。这是她们的事。', '+4', '-4', '→ yan06_cage / Bad'],
        ['8', 'yan05', '拨通老师的电话：不能再让这间屋子关着两个人。', '-6', '-4', '→ yan06_lost / Bad'],
    ],
    [1.1, 1.9, 7.6, 1.2, 1.2, 3.0],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
)

h65 = make_heading('6.5 True End 推荐走法', 2)
p69 = make_para('推荐按以下顺序选择：yan00“主动和小汐并肩走进校门” → yan01“答应去” → yan02“敲响卧室门” → yan02b“坚持和小汐单独说话” → yan03“答应她，暂时不说出去” → yan04“收下红绳” → yan04b“追上去” → yan05“伸出手：小汐，跟我走”。这条路径的实测结算为小穗 4、小汐 21，进入 yan06_help，抵达 yan_together。', 'Normal', True)
p70 = make_para('注意数值在 0—100 之间截断，不能简单把八个选项相加：前期的负值会把小穗好感压到 0，所以最终是 4 而不是 2。这条线不靠数值阈值触发，只要 yan05 选择“伸出手”，就会进入 True End；前七步改变的是两人关系的描写、亲密场景与最终数值，不会改变终点。', 'Normal', True)
p71 = make_para('True End 的核心不是玩家带走其中一人，而是主角把门打开，把选择交还给小穗与小汐。小穗最终把钥匙交给小汐，两人第一次在没有锁的房间里过夜；月蚀之后门开着，灯也开着，两个人都在。', 'Normal', True)

h66 = make_heading('6.6 三个结局与触发', 2)
add_table_with_caption(
    '表22 隐藏线三个结局触发条件',
    ['结局', 'id', '触发', '内容与基调', '图鉴'],
    [
        ['隐藏线 True End · 门锁之外', 'yan_together', 'yan05 选“伸出手：小汐，跟我走” → yan06_help；读完全章', '小穗把钥匙交给小汐；两人不再用门锁证明爱；百合治愈，两位女主相守', 'secret'],
        ['隐藏线 Bad End · 只属于我们的房间', 'yan_cage', 'yan05 选“退后一步，把门轻轻关上” → yan06_cage；读完全章', '窗帘不再拉开，学校没有她们的名字；病娇囚笼，只剩一间没有出口的房间', 'secret'],
        ['隐藏线 Bad End · 红线断口', 'yan_lost', 'yan05 选“拨通老师的电话” → yan06_lost；读完全章', '电话把两人送上同一班远行列车；多年后明信片只写“我们还活着”；分离悲剧', 'secret'],
    ],
    [3.5, 3.2, 3.7, 4.7, 0.9],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER],
)
p72 = make_para('三个结局共用前八章，分歧只在 yan05 的最后一次选择。选择“伸出手”进入 True；选择“退后一步”进入囚笼 Bad；选择“拨通老师的电话”进入断线 Bad。三个结局均会写入结局存档、加入结局图鉴，并自动创建从 yan00 开始的新周目存档；手动槽不会被覆盖。', 'Normal', True)
p73 = make_para('三条结局均已完成一次完整自动通关：True End 实测结算小穗 4、小汐 21、played=359；囚笼 Bad 实测小穗 10、小汐 12、played=348；断线 Bad 实测小穗 0、小汐 12、played=338。三条路径均无异常日志，且都能正常归档并创建新周目。', 'Normal', True)

h67 = make_heading('6.7 一周目收齐与动作独立', 2)
p74 = make_para('最高效的收集方法是在 yan05 最后一次选择前手动存档，推荐槽位 01。先选“伸出手”看完 True End；结局归档后会自动创建 yan00 新周目，但手动槽仍在。回到标题或读档面板，读取槽位 01，再选“退后一步”看囚笼 Bad；再次读档，选“拨通老师的电话”看断线 Bad。这样一周目可以收齐 3 个隐藏结局，不需要重走前八章。', 'Normal', True)
p75 = make_para('读档前必须保证隐藏开关仍为开启状态；若中途关闭，隐藏线存档会显示“隐藏内容 · 未开启”并拒绝读取。收齐后，结局图鉴的“已解锁 X / 21”会包含三个隐藏条目，未解锁时它们只显示“？？？ · 隐藏结局”。', 'Normal', True)
p76 = make_para('动作立绘同样按故事线独立：在“隐藏故事动作”页签上传的图，只会在本条隐藏线生效，不会覆盖原篇或 DLC；关闭隐藏开关时页签隐藏，但图片仍保留。建议给隐藏线单独上传更贴近家中、卧室与祭典场景的动作图，以免与原篇、DLC 的舞台感混淆。', 'Normal', True)

final_p = make_para('按本攻略的顺序，原篇五个周目可以收齐 11 个条目，DLC 三个周目可以收齐 7 个条目，隐藏故事线一周目可以收齐 3 个条目，合计 21 个图鉴条目。若只想看剧情，不必追求全收集；在每个终章前留一个手动存档，就能用最少重复阅读看到最多分支。隐藏线默认关闭，分发攻略时请删除第六章，避免泄露入口与结局。', 'Normal', True)

# ---------- 文档属性与目录刷新 ----------
doc.core_properties.title = '月影缘结 V4.0.0 完整攻略与全结局达成条件'
doc.core_properties.subject = '原篇、DLC 白夜花与隐藏故事线'
doc.core_properties.comments = 'V4.0.0 作者完整版，含隐藏线剧透'
settings = doc.settings.element
if settings.find(qn('w:updateFields')) is None:
    upd = OxmlElement('w:updateFields')
    upd.set(qn('w:val'), 'true')
    settings.append(upd)

doc.save(DST)
print('saved', DST)
print('tables', len(doc.tables), 'paras', len(doc.paragraphs))
print('table19 rows', len(doc.tables[18].rows))
