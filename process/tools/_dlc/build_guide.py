# -*- coding: utf-8 -*-
"""生成《月影缘结》v3.0.0 完整攻略 DOCX（含 DLC 白夜花 v3.1.2 修复版）。"""
from pathlib import Path
from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.enum.section import WD_SECTION
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

OUT = Path(r"D:\unity\月影缘结-v3.1.3攻略.docx")
SHOT = Path(r"D:\galagame\_shot\v310_dlc_v3.png")

doc = Document()

# ---------- 基础样式 ----------

def set_run_font(run, cn="宋体", size=12, bold=False, color=(0, 0, 0), italic=False):
    run.font.name = "Times New Roman"
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = RGBColor(*color)
    rpr = run._element.get_or_add_rPr()
    rfonts = rpr.get_or_add_rFonts()
    rfonts.set(qn("w:ascii"), "Times New Roman")
    rfonts.set(qn("w:hAnsi"), "Times New Roman")
    rfonts.set(qn("w:eastAsia"), cn)


def set_style_font(style, cn, size, bold=False, color=(0, 0, 0)):
    style.font.name = "Times New Roman"
    style.font.size = Pt(size)
    style.font.bold = bold
    style.font.color.rgb = RGBColor(*color)
    rpr = style.element.get_or_add_rPr()
    rfonts = rpr.get_or_add_rFonts()
    rfonts.set(qn("w:ascii"), "Times New Roman")
    rfonts.set(qn("w:hAnsi"), "Times New Roman")
    rfonts.set(qn("w:eastAsia"), cn)


# Normal
normal = doc.styles["Normal"]
set_style_font(normal, "宋体", 12)
normal.paragraph_format.line_spacing = 1.5
normal.paragraph_format.space_before = Pt(0)
normal.paragraph_format.space_after = Pt(0)
normal.paragraph_format.first_line_indent = Pt(24)
normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY

# Headings
for name, size, before, after in [
    ("Heading 1", 16, 14, 6),
    ("Heading 2", 14, 11, 5),
    ("Heading 3", 12, 9, 4),
]:
    st = doc.styles[name]
    set_style_font(st, "黑体", size, bold=True)
    st.paragraph_format.space_before = Pt(before)
    st.paragraph_format.space_after = Pt(after)
    st.paragraph_format.keep_with_next = True
    st.paragraph_format.line_spacing = 1.3
    st.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.LEFT

# Title / Subtitle / Caption
set_style_font(doc.styles["Title"], "黑体", 18, bold=True)
doc.styles["Title"].paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
doc.styles["Title"].paragraph_format.space_after = Pt(18)

set_style_font(doc.styles["Subtitle"], "楷体", 12)
doc.styles["Subtitle"].paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
doc.styles["Subtitle"].paragraph_format.space_after = Pt(12)

cap = doc.styles["Caption"]
set_style_font(cap, "宋体", 10.5)
cap.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
cap.paragraph_format.space_before = Pt(4)
cap.paragraph_format.space_after = Pt(4)
cap.paragraph_format.line_spacing = 1.0

# ---------- 工具 ----------

def body(text, indent=True, bold_prefix=None, size=12, color=(0, 0, 0), align=WD_ALIGN_PARAGRAPH.JUSTIFY, before=0, after=0):
    p = doc.add_paragraph()
    pf = p.paragraph_format
    pf.line_spacing = 1.5
    pf.space_before = Pt(before)
    pf.space_after = Pt(after)
    pf.alignment = align
    if indent:
        pf.first_line_indent = Pt(24)
    else:
        pf.first_line_indent = Cm(0)
    if bold_prefix:
        r = p.add_run(bold_prefix)
        set_run_font(r, "宋体", size, bold=True, color=color)
    r = p.add_run(text)
    set_run_font(r, "宋体", size, bold=False, color=color)
    return p


def bullet(text, bold_prefix=None):
    p = doc.add_paragraph(style="List Bullet")
    pf = p.paragraph_format
    pf.line_spacing = 1.5
    pf.space_before = Pt(0)
    pf.space_after = Pt(0)
    pf.first_line_indent = Cm(0)
    if bold_prefix:
        r = p.add_run(bold_prefix)
        set_run_font(r, "宋体", 12, bold=True)
    r = p.add_run(text)
    set_run_font(r, "宋体", 12, bold=False)
    return p


def note(text):
    p = doc.add_paragraph()
    pf = p.paragraph_format
    pf.line_spacing = 1.3
    pf.space_before = Pt(3)
    pf.space_after = Pt(6)
    pf.first_line_indent = Cm(0)
    pf.alignment = WD_ALIGN_PARAGRAPH.LEFT
    r = p.add_run(text)
    set_run_font(r, "宋体", 10.5, bold=False, color=(89, 89, 89))
    return p


def caption(text, keep_next=True):
    p = doc.add_paragraph(style="Caption")
    p.paragraph_format.keep_with_next = keep_next
    r = p.add_run(text)
    set_run_font(r, "宋体", 10.5, bold=False)
    return p


def heading(text, level=1, page_break=False):
    p = doc.add_heading(text, level=level)
    for r in p.runs:
        set_run_font(r, "黑体", {1: 16, 2: 14, 3: 12}[level], bold=True)
    p.paragraph_format.keep_with_next = True
    if page_break:
        p.paragraph_format.page_break_before = True
    return p


def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), fill)
    tcPr.append(shd)


def set_table_borders(table):
    tblPr = table._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), "4")
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), "000000")
        borders.append(el)
    tblPr.append(borders)


def set_cell_margins(table):
    tblPr = table._tbl.tblPr
    mar = OxmlElement("w:tblCellMar")
    for side, w in (("top", 40), ("left", 108), ("bottom", 40), ("right", 108)):
        el = OxmlElement(f"w:{side}")
        el.set(qn("w:w"), str(w))
        el.set(qn("w:type"), "dxa")
        mar.append(el)
    tblPr.append(mar)


def table_caption_and_grid(header, rows, widths, aligns, cap_text, font_size=10.5, zebra=False):
    caption(cap_text)
    table = doc.add_table(rows=1, cols=len(header))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    table.allow_autofit = False
    table.width = Cm(sum(widths))
    # fixed layout
    tblPr = table._tbl.tblPr
    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tblPr.append(layout)
    set_table_borders(table)
    set_cell_margins(table)

    # header
    hdr = table.rows[0]
    trPr = hdr._tr.get_or_add_trPr()
    cant = OxmlElement("w:cantSplit")
    trPr.append(cant)
    th = OxmlElement("w:tblHeader")
    trPr.append(th)
    for i, text in enumerate(header):
        cell = hdr.cells[i]
        cell.width = Cm(widths[i])
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        shade(cell, "D9D9D9")
        p = cell.paragraphs[0]
        p.paragraph_format.first_line_indent = Cm(0)
        p.paragraph_format.left_indent = Cm(0)
        p.paragraph_format.right_indent = Cm(0)
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        p.paragraph_format.line_spacing = 1.0
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r = p.add_run(text)
        set_run_font(r, "宋体", font_size, bold=True)

    # body
    for ridx, row in enumerate(rows):
        tr = table.add_row()
        trPr = tr._tr.get_or_add_trPr()
        cant = OxmlElement("w:cantSplit")
        trPr.append(cant)
        for i, text in enumerate(row):
            cell = tr.cells[i]
            cell.width = Cm(widths[i])
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            if zebra and ridx % 2 == 1:
                shade(cell, "F2F2F2")
            p = cell.paragraphs[0]
            p.paragraph_format.first_line_indent = Cm(0)
            p.paragraph_format.left_indent = Cm(0)
            p.paragraph_format.right_indent = Cm(0)
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.0
            p.alignment = aligns[i]
            r = p.add_run(str(text))
            set_run_font(r, "宋体", font_size, bold=False)
    return table


def add_page_field(paragraph):
    run = paragraph.add_run()
    set_run_font(run, "宋体", 10.5)
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    sep = OxmlElement("w:fldChar")
    sep.set(qn("w:fldCharType"), "separate")
    txt = OxmlElement("w:t")
    txt.text = "1"
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    for el in (begin, instr, sep, txt, end):
        run._r.append(el)


def setup_section(sec):
    sec.page_width = Cm(21.0)
    sec.page_height = Cm(29.7)
    sec.top_margin = Cm(2.5)
    sec.bottom_margin = Cm(2.5)
    sec.left_margin = Cm(2.5)
    sec.right_margin = Cm(2.5)


# ---------- 页面与分节 ----------

setup_section(doc.sections[0])
doc.sections[0].vertical_alignment = WD_ALIGN_VERTICAL.CENTER

# 封面
p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(30)
p.paragraph_format.space_after = Pt(10)
r = p.add_run("月影缘结")
set_run_font(r, "黑体", 30, bold=True)

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(24)
r = p.add_run("つきかげ えんむすび")
set_run_font(r, "楷体", 14, bold=False, color=(80, 80, 80))

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(6)
r = p.add_run("完整攻略与全结局达成条件")
set_run_font(r, "黑体", 18, bold=True)

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(10)
p.paragraph_format.space_after = Pt(4)
r = p.add_run("原篇 v3.0.0 · DLC 白夜花 v3.1.3 自定义表情版")
set_run_font(r, "宋体", 12)

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_after = Pt(4)
r = p.add_run("适用平台：Windows / Android")
set_run_font(r, "宋体", 12)

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(40)
r = p.add_run("2026 年 12 月")
set_run_font(r, "宋体", 12)

# 目录节
sec_toc = doc.add_section(WD_SECTION.NEW_PAGE)
setup_section(sec_toc)
sec_toc.vertical_alignment = WD_ALIGN_VERTICAL.TOP
sec_toc.footer.is_linked_to_previous = False

p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(0)
p.paragraph_format.space_after = Pt(12)
r = p.add_run("目录")
set_run_font(r, "黑体", 16, bold=True)

# TOC field
p = doc.add_paragraph()
p.paragraph_format.line_spacing = 1.0
p.paragraph_format.space_after = Pt(6)
run = p.add_run()
begin = OxmlElement("w:fldChar")
begin.set(qn("w:fldCharType"), "begin")
instr = OxmlElement("w:instrText")
instr.set(qn("xml:space"), "preserve")
instr.text = ' TOC \\o "1-2" \\h \\z \\u '
sep = OxmlElement("w:fldChar")
sep.set(qn("w:fldCharType"), "separate")
txt = OxmlElement("w:t")
txt.text = "目录将在打开文档后自动更新。若未显示，请右键此处选择“更新域”。"
end = OxmlElement("w:fldChar")
end.set(qn("w:fldCharType"), "end")
for el in (begin, instr, sep, txt, end):
    run._r.append(el)

p = doc.add_paragraph()
p.paragraph_format.space_before = Pt(10)
r = p.add_run("提示：本目录为动态目录，页码以 Word 更新域后的结果为准。")
set_run_font(r, "宋体", 10.5, color=(89, 89, 89))

# 正文节
sec_body = doc.add_section(WD_SECTION.NEW_PAGE)
setup_section(sec_body)
sec_body.vertical_alignment = WD_ALIGN_VERTICAL.TOP
sec_body.footer.is_linked_to_previous = False
# 页码从 1 开始
pgNum = OxmlElement("w:pgNumType")
pgNum.set(qn("w:start"), "1")
sec_body._sectPr.append(pgNum)
footer_p = sec_body.footer.paragraphs[0]
footer_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
add_page_field(footer_p)

# 让 Word 打开时更新目录
settings = doc.settings.element
updateFields = OxmlElement("w:updateFields")
updateFields.set(qn("w:val"), "true")
settings.append(updateFields)

# ---------- 1 攻略总览 ----------

heading("1 攻略总览", 1)
heading("1.1 版本、入口与内容规模", 2)

body("《月影缘结》是以胧月岛为舞台的校园恋爱视觉小说。原篇从转学生回到岛上、加入缘结研究会开始，围绕小穗与小汐展开；DLC「白夜花」把时间推进到半年之后，以白夜花祭为核心，加入新的选择、路线与结局。")
body("本攻略覆盖原篇与 v3.1.3 DLC 自定义表情版。两个入口共用同一份全局结局与自定义数据，进入 DLC 不会清空原篇已经解锁的结局。攻略中的数值以当前构建的剧本数据为准。")
body("Ver 3.1.2 修复了原篇两个 Bad End 不可达与自定义角色名二次替换的问题：Good 阈值由 30 调整为 35，True 仍为 65，路线、选项与 DLC 数值不变；名字替换改为占位符一次性替换，交换名字、名字互相包含都能正确显示。")
body("Ver 3.1.3 在 3.1.2 基础上新增玩家自行上传表情立绘：两位女主各有 8 个心情槽位，可按剧情情绪自动切换；未上传的槽位继续使用内置立绘。详细操作与心情判定规则见 1.6 节。")

body("标题界面主要入口如下：", indent=True)
bullet("DLC · 白夜花：进入 v3.1.3 追加篇，从 dlc00 开始。")
bullet("开始游戏 · 原篇：进入 v3.0.0 原篇，从 ch00 开始。")
bullet("继续游戏：读取最近一次存档，包含自动存档与新周目存档。")
bullet("读取存档：打开存档面板，可选择手动槽、自动存档、新周目或结局存档。")
bullet("角色自定义：修改两位女主的显示名与立绘，设置会全局保存。")

body("内容规模方面，原篇共 27 章、11 个图鉴条目；DLC 共 17 章、7 个图鉴条目；两者合计 18 个图鉴条目。DLC 单周目至少 32 次选择，走双女主线时为 33 次，满足多选择、多分支的设计目标。原篇单周目最多 8 次选择，集中在共同线、路线终章与后日谈。")

heading("1.2 主要人物与 NPC", 2)
body("小穗是白麦亭面包店的女孩，身上流着妖精的血脉。她的路线围绕麦田、面包、去东京还是留在岛上展开，核心矛盾是“以什么身份留下来”。")
body("小汐是海边的龙神巫女，长久以来把自己当作龙神的容器。她的路线围绕洞窟、龙珠、潮声与归还展开，核心矛盾是“要不要把自己交还给海”。")
body("主角是回到胧月岛的转学生，也是缘结研究会的新成员。玩家的选择决定主角看见谁、留下谁，以及最后是否愿意同时承担两份心意。")

body("攻略中反复出现的 NPC 如下：", indent=True)
bullet("早苗：缘结研究会的成员，负责传单与社团事务。")
bullet("健太：同班同学，常出现在操场与渡轮场景。")
bullet("源爷爷：神社神主，保管月见祭与龙神的传说。")
bullet("白石堇：DLC 中的转学生，参与旧舞台与剧本排练。")
bullet("三浦凛：学生会成员，负责祭典摊位与预算。")
bullet("白鸟纱良：神社一侧的协助者，DLC 中提供旧日记与仪式线索。")

body("攻略按默认名“小穗”“小汐”书写。使用角色自定义改名后，正文与选项中的名字会同步替换，但数值、路线与结局判定不变。")

heading("1.3 好感度、选项与路线", 2)
body("好感度分为两条：小穗（粉色）与小汐（金色），取值范围为 0 到 100。游戏主界面左上角显示两条数值与进度条，每次选择或剧情行结算时即时变化，并弹出增减提示。")
body("原篇共同线的选项全部为非负增量，选错不会直接扣分；但把增量分散到两个人，会让单侧在终章结算时达不到阈值。DLC 引入了负值，回避、沉默、伤害性的选择会实扣好感，连续选错可能跌到 55 以下。")
body("路线由第五章或 DLC 终章的选择决定，结局由进入路线后的累计好感对阈值判定。两者不是同一件事：例如原篇小穗线内几乎没有中途选项，但终章仍会按小穗好感分成 True、Good、Bad 三档。")
body("带条件的选项在不满足条件时不会显示，也不会灰显。原篇第五章的隐藏选项要求小穗不低于 15 且小汐不低于 15；DLC 终章前两项分别要求小穗不低于 55、小汐不低于 55；第六项要求隐藏标记 hidden_unlocked。")

heading("1.4 界面与演出", 2)
body("游戏顶栏共有八个按钮：菜单、存档、读档、设置、自动、倍速、跳段、隐藏。倍速按钮在 1×、2×、3×、5×之间循环；选项出现时不能调整倍速，避免在关键选择前误操作。")
body("跳段用于跳过本段已读剧情，遇到选项或结局会自动停下，因此不会替玩家做选择。自动播放只推进文本，不替玩家选择。隐藏按钮收起全部界面，便于观看背景与立绘。")
body("设置中可以调整文字速度、自动播放间隔与音量。文字速度与倍速相乘，5×加高文字速度适合快速推进已读章节；首次阅读建议保持 1×或 2×。主界面布局如图1所示。")

# 图1
p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(6)
p.paragraph_format.space_after = Pt(0)
p.paragraph_format.keep_with_next = True
run = p.add_run()
run.add_picture(str(SHOT), width=Cm(15.5))
caption("图1 游戏主界面：左上为两位女主的好感度，右上为八个功能按钮，底部为剧情字幕")

heading("1.5 存档、读档与自定义", 2)
body("存档系统包含 12 个手动槽、1 个自动存档、1 个新周目存档与 1 个结局存档。自动存档在进入新章节、遇到选择、跨章跳转时写入；手动存档可以在任意剧情位置写入，适合在终章前留分支点。")
body("达成结局时，系统会先把当前周目归档到结局存档与结局图鉴，再写入一个全新周目存档。原篇的新周目从 ch00 开始，DLC 的新周目从 dlc00 开始；手动存档不会被覆盖。")
body("读档会恢复章节、行号、两位女主的好感、路线标记、隐藏标记，以及存档时的自定义名字与立绘。DLC 存档在读取时，如果全局已经满足隐藏解锁，会补写 hidden_unlocked，因此老存档也能看到终章第六项。")
body("角色自定义中，两位女主的名字可以分别修改，立绘默认跟随剧情表情，也可以锁定为内置的 8 套立绘之一。自定义设置全局保存，读档时会恢复存档时的状态，而不是当前设置。")

heading("1.6 自定义表情立绘与心情自动切换（v3.1.3 新增）", 2)
body("v3.1.3 在原有“改名 + 换立绘”的基础上，增加了玩家自行上传表情立绘的功能。两位女主各有 8 个心情槽位，可以分别上传本地图片；剧情出现对应情绪时，游戏会优先切换到玩家上传的图片，未上传的槽位继续使用内置立绘，因此不会破坏原版画面。")
body("八个槽位依次为：01 平静、02 微笑、03 害羞、04 惊讶、05 眨眼、06 难过、07 生气、08 动作/侧身。进入“角色自定义”后，点击“A · 表情立绘”或“B · 表情立绘”即可打开对应角色的表情面板；每个槽位都有“上传/替换”和“清除”按钮。")
body("表情切换遵循两条规则。第一，剧本带有明确情绪标签时，按标签直接匹配槽位，例如微笑、害羞、惊讶、难过、生气或侧身动作。第二，绝大多数台词的情绪标签为“平静”，此时游戏会读取台词中的关键词推断心情：哭泣、眼泪、难过、孤独等优先判为难过；生气、讨厌、过分等判为生气；脸红、心跳、告白、喜欢你等判为害羞；惊讶、愣住、竟然、没想到等判为惊讶；笑、开心、温柔等判为微笑；转身、侧身、伸出手、拥抱、靠近等判为动作/侧身。只有在对应槽位已经上传图片时才会切换，否则保持内置表情。")
body("如果玩家在角色自定义里锁定了一套固定立绘（例如“小穗·微笑”），游戏会尊重这个选择，不再按心情自动切换；想使用表情自动切换，请选择“默认（随剧情表情）”。上传图片支持 PNG、JPG、JPEG、WEBP，单文件不超过 20MB，图片至少 64×64；导入时会自动把最长边压缩到 1600 像素，并保存到本机游戏目录的 CustomPortraits 文件夹。")
body("Windows 版点击“上传”会打开系统文件对话框；Android 版会打开系统图片选择器，选择后自动复制到游戏目录并刷新预览。图片只保存在本机，不会写入安装包。存档记录的是稳定的表情编号，读档时由当前的自定义设置解析文件；如果图片被手动删除或移动，游戏会回退到内置立绘，不会导致读档失败。")
body("小汐的内置表情只有“平静”和“侧身”两套，因此她的微笑、害羞、惊讶、眨眼、难过、生气槽位在未上传时会显示平静立绘作为回退。上传对应图片后，该槽位会立即替换并在剧情中生效。清除某个槽位只删除该槽位的自定义图片，不影响其他槽位、角色名字或存档。")
p = doc.add_paragraph()
p.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
run = p.add_run()
run.add_picture(str(Path(r"D:\galagame\_shot\win313_mooda.png")), width=Cm(15.5))
caption("图2 v3.1.3 自定义表情立绘面板：八个心情槽位可分别上传、替换或清除")

# ---------- 2 原篇 ----------

heading("2 原篇全流程攻略", 1, page_break=True)
heading("2.1 章节结构", 2)
body("原篇的推进顺序固定为 ch00 → ch01 → ch01b → ch02 → ch02b → ch03 → ch03b → ch04 → ch04b → ch05。四个间章穿插在主线之间，不能跳过；它们提供额外的好感增量，也是隐藏线凑够 15 点的重要来源。")

table_caption_and_grid(
    ["段落", "章节", "章数", "说明"],
    [
        ["共同线", "ch00—ch05（含 ch01b、ch02b、ch03b、ch04b）", "10", "从渡轮入岛到月见祭前夜，所有路线共用"],
        ["小穗线", "sui01—sui07", "7", "告白、月见祭、消失的代价、缘种、终章与后日谈"],
        ["小汐线", "shio01—shio07", "7", "海边告白、龙神约定、龙珠、最后夏日、终章与后日谈"],
        ["其他", "omake01、ch99、ch99n", "3", "三人隐藏线、擦肩 Bad、普通 Normal"],
    ],
    [2.2, 7.0, 1.4, 5.4],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT],
    "表1 原篇章节结构",
)

body("共同线结束后，第五章会把玩家分流到小穗线、小汐线、三人隐藏线、擦肩 Bad 或普通 Normal。小穗线与小汐线内部没有中途选项，好感主要由剧情行自动增加；真正的分档发生在终章最后一次选择之后。")

heading("2.2 共同线选项与好感", 2)
body("表2列出共同线全部选择节点。表中的“小穗”“小汐”为选择带来的增量，不含剧情行自动加成；第五章在选项前还有一行自动增加小汐 2 点，表中未计入。")

table_caption_and_grid(
    ["章节", "选项", "小穗", "小汐", "取向"],
    [
        ["ch01", "「我想和你们一起，把祭典办成。」", "+4", "+4", "平衡；隐藏线基础"],
        ["ch01", "「因为小穗做的面包很好吃。」", "+7", "+1", "小穗线最佳"],
        ["ch01", "「因为小汐看起来很有趣。」", "+1", "+7", "小汐线最佳"],
        ["ch01b", "帮早苗发传单，顺便看看这座岛。", "+3", "0", "偏小穗"],
        ["ch01b", "陪健太去操场打一局，再看台上的小汐。", "0", "+4", "偏小汐"],
        ["ch01b", "和小穗一起把面包送完。", "+5", "0", "小穗线最佳"],
        ["ch01b", "一个人去图书馆躲清静。", "0", "0", "无收益"],
        ["ch02b", "去白麦亭，把伞送给小穗。", "+6", "0", "小穗线最佳"],
        ["ch02b", "接过小汐的伞，送她回神社。", "0", "+6", "小汐线最佳"],
        ["ch02b", "三个人一起挤一把伞。", "+3", "+3", "平衡；隐藏线基础"],
        ["ch03b", "帮小汐把鸟居上的红绳重新系好。", "0", "+5", "小汐线最佳"],
        ["ch03b", "帮小穗收拾食盒，送她回白麦亭。", "+5", "0", "小穗线最佳"],
        ["ch03b", "留下来，听源爷爷把传说讲完。", "0", "0", "无收益；可看龙神背景"],
        ["ch04b", "挤进去，替小穗挡住镜头。", "+5", "0", "小穗线最佳"],
        ["ch04b", "先去海边，小汐那边好像也出事了。", "0", "+5", "小汐线最佳"],
        ["ch04b", "帮船长把剩下的货搬完，再回来看看。", "+2", "+2", "平衡"],
        ["ch05", "去白麦亭，见小穗。", "+6", "0", "进入小穗线"],
        ["ch05", "去海边，见小汐。", "0", "+6", "进入小汐线；另有自动 +2"],
        ["ch05", "先去神社，问问神主爷爷。", "0", "0", "进入擦肩 Bad"],
        ["ch05", "（隐藏）把两个人的手，同时牵起来。", "0", "0", "条件：小穗≥15 且小汐≥15"],
        ["ch05", "把心意收进毕业证书，选择离开这座岛。", "0", "0", "进入普通 Normal"],
    ],
    [1.6, 8.4, 1.4, 1.4, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表2 原篇共同线选项与好感增量",
    zebra=True,
)

note("说明：ch05的小汐选项在进入章节后先自动加 2 点小汐，再结算选项的 +6，所以小汐线在第五章的实际增幅是 +8。小穗线没有这项自动加成。")

heading("2.3 第五章分流", 2)
body("第五章是原篇唯一一次路线分流。五个去向的效果如下：")
bullet("去白麦亭，见小穗：小穗 +6，写入 route_sui，进入 sui01。")
bullet("去海边，见小汐：小汐 +6，另有剧情自动 +2，写入 route_shio，进入 shio01。")
bullet("先去神社：不加好感，写入 route_none，直接进入擦肩 Bad。")
bullet("隐藏选项：不满足小穗≥15且小汐≥15时不显示；选择后进入 omake01。")
bullet("把心意收进毕业证书，选择离开：进入 ch99n，最后到达普通 Normal。")
body("“先去神社”之所以是 Bad，是因为它把决定推给了神明，月见祭的缘结之舞没有跳成；“选择离开”是 Normal，因为主角至少做出了明确的告别，只是没有选择任何人。")
body("隐藏线的精确走法为：ch01 选“面包很好吃”（+7/+1）→ ch01b 选“和小穗送面包”（+5/0）→ ch02b 选“三个人挤一把伞”（+3/+3）→ ch03b 选“帮小汐系红绳”（0/+5）→ ch04b 选“先去海边”（0/+5）→ 进入 ch05 时自动 +2 小汐。此时小穗 15、小汐 16，隐藏选项出现。")
body("这条走法只用于三人隐藏线。它不会进入小穗或小汐的 True 线；想拿 True 结局，需要另开周目并专注同一人。")

heading("2.4 小穗线", 2)
body("在第五章选择去白麦亭后进入小穗线。sui01 是麦田里的告白，sui02 是月见祭，sui03 是消失的代价，sui04 是看得见的手，sui05 是缘种，sui06 是小麦色的未来，sui07 是后日谈。路线内没有中途选项，剧情行会依次增加好感：sui01 自动 +7，sui02 到 sui06 每章自动 +4，合计 +27。")
body("如果共同线按小穗线最佳选项走，进入路线前小穗为 34 点；加上路线自动的 27 点，终章选择前为 61 点。终章选项会决定最终落在哪一档。")

table_caption_and_grid(
    ["终章选项", "小穗增量", "满值路线结算", "结果"],
    [
        ["「去吧。我等你回来。」", "+10", "71", "True End（≥65）"],
        ["「留在岛上吧。我们一起经营白麦亭。」", "+6", "67", "True End（≥65）"],
        ["「这是你的人生，你自己决定。」", "0", "61", "Good End（35—64）"],
    ],
    [8.8, 2.0, 2.8, 2.4],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表3 小穗线终章选项与满值路线结算",
)

body("True 的阈值是 65。满值路线下，选 +10 或 +6 都能到 65 以上；选 0 会停在 61，落入 Good。若共同线没有全选小穗，终章前的数值会低于 61，选 +6 也可能不足以进入 True，需按实际数值判断。")
body("Good 的区间是 35 到 64，Bad 的条件是低于 35。满值路线不会落入 Bad；若共同线全偏小汐、第五章仍选白麦亭，进入终章时最低约 34，选 0 就会结算 34，触发 Bad。修复后三档均可正常到达。")
body("sui07 是 True End 的后日谈，只能在 sui_true 的结局画面点击“阅读后日谈 · 小穗”进入。后日谈有两个选项，均只加 3 点小穗，不改变结局，只影响婚礼场景的呈现。")

heading("2.5 小汐线", 2)
body("在第五章选择去海边后进入小汐线。shio01 是海边的告白，shio02 是龙神的约定，shio03 是龙珠，shio04 是最后的夏日，shio05 是月见祭之夜，shio06 是夏日不会结束，shio07 是后日谈。shio01 到 shio06 每章自动 +4，合计 +24。")
body("共同线按小汐线最佳选项走，进入路线前为 35 点（含第五章自动 +2）；加上路线自动的 24 点，终章选择前为 59 点。")

table_caption_and_grid(
    ["终章选项", "小汐增量", "满值路线结算", "结果"],
    [
        ["「小汐，我喜欢你。请和我交往。」", "+10", "69", "True End（≥65）"],
        ["「慢慢来吧。我们有的是时间。」", "+4", "63", "Good End（35—64）"],
        ["什么也不说，只是陪着她。", "0", "59", "Good End（35—64）"],
    ],
    [8.8, 2.0, 2.8, 2.4],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表4 小汐线终章选项与满值路线结算",
)

body("True 的阈值是 65。满值路线下只有告白 +10 能达到 69；选 +4 会停在 63，选 0 会停在 59，二者都是 Good。若共同线少选了小汐，告白也可能不足 65，建议尽量按小汐线最佳选项走。")
body("Good 的区间是 35 到 64，Bad 的条件是低于 35。满值路线不会落入 Bad；若共同线全偏小穗、第五章仍选海边，进入终章时最低约 33，选 0 就会结算 33，触发 Bad。修复后三档均可正常到达。")
body("shio07 是 True End 的后日谈，只能在 shio_true 的结局画面点击“阅读后日谈 · 小汐”进入。后日谈两个选项均只加 3 点小汐，不改变结局。")

heading("2.6 三人隐藏线", 2)
body("三人隐藏线由第五章的隐藏选项进入，进入后只有 omake01 一章，篇幅很短，结局为“月下的三人”。它不要求任何一条 True 线，只要求选择时小穗与小汐同时不低于 15。")
body("隐藏选项本身不加好感，选择后不再进入小穗或小汐路线。omake01 结束后直接到达 omake 结局，没有后日谈。它和 DLC 的隐藏结局“三个人的团圆”是两个独立条目，图鉴中分别占一格。")
body("如果本周目已经在小穗线或小汐线，第五章的分流已经固定，不能再回到隐藏线。想同时看路线结局与三人结局，必须在第五章选择前留一个手动存档，或另开周目。")

# ---------- 3 DLC ----------

heading("3 DLC「白夜花」全流程攻略", 1, page_break=True)
heading("3.1 开启方式与章节结构", 2)
body("在标题界面点击“DLC · 白夜花”即可进入追加篇，不要求先通关原篇。进入时游戏会创建一个新的 DLC 周目状态，写入 dlc_mode，并在满足条件时写入 hidden_unlocked；全局已解锁的原篇与 DLC 结局不会被清空。")
body("DLC 的章节顺序为 dlc00 → dlc01 → dlc02 → dlc03 → dlc04 → dlc05 → dlc06 → dlc07 → dlc08。前八章每章 3 到 4 个选择节点，终章 dlc08 有 6 个选项；选择“把两人的手交叠”后还会进入 dlc_route_yuri_fork，再进入对应的双女主路线。")

table_caption_and_grid(
    ["段落", "章节", "章数", "选择节点", "说明"],
    [
        ["序章至第七章", "dlc00—dlc07", "8", "30", "铺垫白夜花祭、旧日记与两个名字"],
        ["终章", "dlc08", "1", "1 节点 / 6 选项", "按好感与隐藏标记分流"],
        ["双女主分歧", "dlc_route_yuri_fork", "1", "1 节点 / 2 选项", "仅“交叠”线进入"],
        ["结局路线", "dlc_route_sui、shio、yuri_good、yuri_bad、leave、alone、true", "7", "每线 1 节点 / 2 选项", "中段选择只影响气氛，不改变结局"],
        ["合计", "—", "17", "32 次起", "双女主线为 33 次"],
    ],
    [2.6, 7.2, 1.2, 2.8, 2.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    "表5 DLC章节结构与选择节点",
)

body("DLC 单周目从 dlc00 到终章共有 31 次选择；进入任一路线后还会有一个中段选择，因此单周目至少 32 次；走双女主线再加一次分歧选择，合计 33 次。这个数量超过 28 次的设计要求，也保证了每条路线的选择密度。")

heading("3.2 好感增量与惩罚", 2)
body("DLC 的好感增量比原篇更陡：单章最高可增加 15 到 21 点，最低可扣到 -18。数值仍然限制在 0 到 100，因此表6中的理论累计只用于判断趋势，实际不会超过 100，也不会低于 0。")
body("如果目标是终章的小穗线或小汐线，只需要在八章中持续选择同一侧，通常在第 6 章前后就能超过 55。若频繁选择“两边都不表态”“一个人去”“装作没听见”“把日记烧掉”等选项，终章可能看不到前两项。")

table_caption_and_grid(
    ["章节", "节点", "小穗最高", "小穗最低", "小汐最高", "小汐最低"],
    [
        ["dlc00", "4", "+18", "-17", "+17", "-17"],
        ["dlc01", "4", "+19", "-14", "+20", "-14"],
        ["dlc02", "4", "+17", "-12", "+17", "-12"],
        ["dlc03", "4", "+18", "-9", "+20", "-12"],
        ["dlc04", "4", "+20", "-18", "+21", "-18"],
        ["dlc05", "4", "+19", "-14", "+19", "-14"],
        ["dlc06", "3", "+15", "-7", "+15", "-7"],
        ["dlc07", "3", "+15", "-9", "+16", "-9"],
        ["合计", "30", "+141", "-100", "+145", "-103"],
    ],
    [2.8, 1.6, 2.9, 2.9, 2.9, 2.9],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT],
    "表6 DLC各章好感的理论增量区间",
    zebra=False,
)

note("说明：最高与最低不能在同一周目同时取得；合计一行的正负值只是把各章极值相加，实际受 0—100 限制。终章只读取进入 dlc08 时的当前数值。")

body("最伤好感的几个选项需要特别避开：")
bullet("dlc00“说累了，回房间休息”：小穗 -6、小汐 -6。")
bullet("dlc01“什么都不说，装作没听见”：小穗 -6、小汐 -6。")
bullet("dlc04“把日记烧掉，当什么都没发生”：小穗 -7、小汐 -7。")
bullet("dlc04“把鳞片扔进海里”：小穗 -7、小汐 -7。")
bullet("dlc05“什么都不承诺”：小穗 -6、小汐 -6。")

heading("3.3 前八章选项全表", 2)
body("以下八张表按章节列出 DLC 前八章的全部选择节点。每一行给出选项文本、小穗增量、小汐增量与取向；“取向”只表示该选项对哪一侧更有利，不代表结局归属。终章的分流见 3.4 节。")

# dlc00
body("dlc00 是回到胧月岛的序章，四个节点分别是重逢、旧日记、气象塔与面包分配。这一章决定玩家回到岛上后先靠近谁，也决定旧日记是否被坦白。", before=6)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "陪小穗把第一炉面包分给岛上的人", "+5", "-1", "偏小穗"],
        ["1", "先去找小汐，问她这半年过得怎样", "-1", "+5", "偏小汐"],
        ["1", "说累了，回房间休息", "-6", "-6", "双扣"],
        ["2", "把旧日记的事告诉她们", "+3", "+3", "平衡"],
        ["2", "先瞒着，等祭典结束再说", "-5", "-5", "双扣"],
        ["2", "只告诉小穗一个人", "+4", "-4", "偏小穗"],
        ["3", "和小穗一起检查气象塔", "+5", "-2", "偏小穗"],
        ["3", "陪小汐去海边看潮", "-2", "+5", "偏小汐"],
        ["3", "留在活动室整理道具", "+1", "+1", "平衡"],
        ["4", "把第三份面包留给小汐", "+2", "+4", "偏小汐"],
        ["4", "把第三份面包留给小穗", "+4", "+2", "偏小穗"],
        ["4", "自己吃掉，装作没看见", "-4", "-4", "双扣"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表7 DLC序章选项",
)

# dlc01
body("dlc01 围绕转学生白石堇与旧舞台展开。四个节点分别是对台词、整理衣装、面对“替代”的心结与钥匙的保管。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "替小穗对台词，让她放松", "+5", "-2", "偏小穗"],
        ["1", "去后台陪小汐顺词", "-2", "+5", "偏小汐"],
        ["1", "让白石堇继续排，不插手", "-3", "-3", "双扣"],
        ["2", "帮小穗系好腰带，夸她好看", "+5", "-1", "偏小穗"],
        ["2", "帮小汐整理衣领，说她像龙神", "-1", "+5", "偏小汐"],
        ["2", "站在门口等她们", "+1", "+1", "平衡"],
        ["3", "告诉小穗「你不是任何人的替代」", "+5", "+1", "偏小穗"],
        ["3", "告诉小汐「你不用一个人扛」", "+1", "+5", "偏小汐"],
        ["3", "什么都不说，装作没听见", "-6", "-6", "双扣"],
        ["4", "收下小汐的钥匙，答应她", "+2", "+5", "偏小汐"],
        ["4", "把钥匙还给小汐，让她自己保管", "+4", "-2", "偏小穗"],
        ["4", "把钥匙交给白石堇", "-4", "-4", "双扣"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表8 DLC第一章选项",
)

# dlc02
body("dlc02 是白夜花祭实行委员会。四个节点分别是摊位、面包名字、学生会冲突与空白签。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "替小穗争取面包摊的位置", "+5", "-2", "偏小穗"],
        ["1", "替小汐争取海边舞台", "-2", "+5", "偏小汐"],
        ["1", "按三浦凛的方案，不争", "-2", "-2", "双扣"],
        ["2", "和小穗一起给两百个面包写名字", "+4", "+1", "偏小穗"],
        ["2", "和小汐去码头修旧船", "+1", "+4", "偏小汐"],
        ["2", "一个人去神社求签", "-3", "-3", "双扣"],
        ["3", "站在小穗这边，和学生会争到底", "+5", "-2", "偏小穗"],
        ["3", "站在小汐这边，先处理潮的问题", "-2", "+5", "偏小汐"],
        ["3", "让她们自己决定，我去买晚饭", "+1", "+1", "平衡"],
        ["4", "把三张空白签都收好", "+3", "+3", "平衡"],
        ["4", "偷偷看小穗的签", "+2", "-5", "偏小穗但伤小汐"],
        ["4", "偷偷看小汐的签", "-5", "+2", "偏小汐但伤小穗"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表9 DLC第二章选项",
)

# dlc03
body("dlc03 是雨夜的灯塔。四个节点分别是地下室、烫伤与鳞片、伞的偏向与牵手。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "和小汐一起下灯塔地下室", "-1", "+6", "偏小汐"],
        ["1", "拦住小穗，不让她跟去", "+4", "-4", "偏小穗"],
        ["1", "三个人一起下去", "+4", "+4", "平衡"],
        ["2", "替小穗处理烫伤", "+5", "-1", "偏小穗"],
        ["2", "替小汐按住鳞片", "-1", "+5", "偏小汐"],
        ["2", "叫白鸟纱良来帮忙", "+2", "+2", "平衡"],
        ["3", "把伞往小穗那边偏", "+4", "-2", "偏小穗"],
        ["3", "把伞往小汐那边偏", "-2", "+4", "偏小汐"],
        ["3", "把伞收起来，三个人一起淋雨", "+3", "+3", "平衡"],
        ["4", "牵住小穗的手", "+5", "-1", "偏小穗"],
        ["4", "牵住小汐的手", "-1", "+5", "偏小汐"],
        ["4", "把手插进口袋，走在最后", "-5", "-5", "双扣"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表10 DLC第三章选项",
)

# dlc04
body("dlc04 是旧日记与两个名字。四个节点分别是配方本、向谁求证、是否说出真相与鳞片的归属。这一章的 -7 选项最多，是 DLC 最容易掉下 55 的章节。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "帮小穗守住配方本", "+5", "-1", "偏小穗"],
        ["1", "帮小汐查海洞石刻", "-1", "+5", "偏小汐"],
        ["1", "把两件事都记在本子上", "+2", "+2", "平衡"],
        ["2", "和小穗去白麦亭问祖母", "+5", "-2", "偏小穗"],
        ["2", "和小汐去神社问白鸟", "-2", "+5", "偏小汐"],
        ["2", "一个人去旧祭坛", "-3", "-3", "双扣"],
        ["3", "告诉小穗真相，不让她被蒙在鼓里", "+5", "+2", "偏小穗"],
        ["3", "告诉小汐真相，让她自己决定", "+2", "+5", "偏小汐"],
        ["3", "把日记烧掉，当什么都没发生", "-7", "-7", "重罚"],
        ["4", "收下小汐的鳞片，答应替她保管", "+1", "+6", "偏小汐"],
        ["4", "把鳞片交给小穗，让她决定", "+5", "+1", "偏小穗"],
        ["4", "把鳞片扔进海里", "-7", "-7", "重罚"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表11 DLC第四章选项",
)

# dlc05
body("dlc05 是祭典前夜。四个节点分别是挂红绳与灯笼、接下钥匙或守夜、给出承诺与处理三张签。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "和小穗一起挂红绳", "+5", "-1", "偏小穗"],
        ["1", "和小汐一起挂灯笼", "-1", "+5", "偏小汐"],
        ["1", "和白石堇在后台对剧本", "+1", "+1", "平衡"],
        ["2", "替小穗接下白麦亭的钥匙", "+5", "-2", "偏小穗"],
        ["2", "替小汐去海边守夜", "-2", "+5", "偏小汐"],
        ["2", "两边都拒绝，让她们自己选", "-2", "-2", "双扣"],
        ["3", "告诉小穗「我会留下」", "+6", "-2", "偏小穗"],
        ["3", "告诉小汐「我陪你走」", "-2", "+6", "偏小汐"],
        ["3", "什么都不承诺", "-6", "-6", "双扣"],
        ["4", "把三张签都系在神社的树上", "+3", "+3", "平衡"],
        ["4", "把自己的签藏起来", "-2", "-2", "双扣"],
        ["4", "把签扔进火里", "-5", "-5", "双扣"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表12 DLC第五章选项",
)

# dlc06
body("dlc06 是白夜花祭。只有三个节点：侧幕、花束与谢幕后走向谁。这一章没有双扣选项，但“站在原地”会让两人同时 -4。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "在侧幕替小穗扶住幕布", "+4", "-1", "偏小穗"],
        ["1", "在后台替小汐整理耳麦", "-1", "+4", "偏小汐"],
        ["1", "坐在观众席第一排", "+1", "+1", "平衡"],
        ["2", "在谢幕时把花束递给小穗", "+5", "-2", "偏小穗"],
        ["2", "把花束递给小汐", "-2", "+5", "偏小汐"],
        ["2", "把花束拆开，三个人一人一半", "+3", "+3", "平衡"],
        ["3", "走向小穗", "+6", "-3", "偏小穗"],
        ["3", "走向小汐", "-3", "+6", "偏小汐"],
        ["3", "站在原地，等她们过来", "-4", "-4", "双扣"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表13 DLC第六章选项",
)

# dlc07
body("dlc07 是潮声之下。三个节点分别是落下的木板与海洞、争执中的站位、以及祭坛上按住谁的手。", before=8)
table_caption_and_grid(
    ["节点", "选项", "小穗", "小汐", "取向"],
    [
        ["1", "替小穗挡住落下来的木板", "+5", "-2", "偏小穗"],
        ["1", "替小汐跳进海洞", "-2", "+6", "偏小汐"],
        ["1", "大喊让她们都退后", "+1", "+1", "平衡"],
        ["2", "站在小穗这边，劝小汐留下", "+5", "-1", "偏小穗"],
        ["2", "站在小汐这边，劝小穗放手", "-1", "+5", "偏小汐"],
        ["2", "说「都别争了」", "-4", "-4", "双扣"],
        ["3", "把三个人一起按住祭坛", "+4", "+4", "平衡"],
        ["3", "只按住小穗的手", "+5", "-3", "偏小穗"],
        ["3", "只按住小汐的手", "-3", "+5", "偏小汐"],
    ],
    [1.2, 9.0, 1.3, 1.3, 3.2],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.RIGHT, WD_ALIGN_PARAGRAPH.LEFT],
    "表14 DLC第七章选项",
)

heading("3.4 终章六选项", 2)
body("dlc08 是终章“白夜之后”。这里不再增加好感，只读取进入终章时的数值与隐藏标记。六个选项的显示条件与去向如下：")

table_caption_and_grid(
    ["序号", "终章选项", "显示条件", "去向", "对应结局"],
    [
        ["1", "握住小穗的手，告诉她你不想再逃", "小穗≥55", "dlc_route_sui", "DLC 小穗 Good"],
        ["2", "追上小汐，陪她去看下一次日出", "小汐≥55", "dlc_route_shio", "DLC 小汐 Good"],
        ["3", "把两个人的手交叠在一起，让她们自己选择", "无", "dlc_route_yuri_fork", "双女主线"],
        ["4", "一个人离开，把海留给她们", "无", "dlc_route_leave", "双人离开"],
        ["5", "什么都不选，独自承担潮声", "无", "dlc_route_alone", "独行 Bad"],
        ["6", "呼唤她们的名字，许下三个人的约定", "hidden_unlocked", "dlc_route_true", "DLC 隐藏团圆"],
    ],
    [1.0, 7.2, 2.8, 2.6, 2.4],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    "表15 DLC终章六选项",
)

body("选项 1 与 2 只在对应好感达到 55 时出现；未达到时不会灰显，而是整项隐藏。选项 6 只在 hidden_unlocked 为真时出现，条件是全局已经归档 5 个 DLC 普通结局。选项 3、4、5 无条件显示，因此即使两边好感都不足 55，仍然可以进入双女主、离开或独行线。")
body("如果两边都达到 55，选项 1 到 5 会同时可见；此时选 1 或 2 走单女主，选 3 走双女主，选 4 或 5 走离开与独行。高好感不会锁死路线，只是多给选择。")

heading("3.5 双女主分歧与路线中段", 2)
body("选择“把两个人的手交叠”后进入 dlc_route_yuri_fork。这里只有两个选项，决定双女主线的两种结局：")
body("选择“把她们的手交叠在一起，祝她们幸福”进入 dlc_route_yuri_good，最后到达 dlc_yuri_good；选择“抓住小汐的手，求她留下来”进入 dlc_route_yuri_bad，最后到达 dlc_yuri_bad。前者是两人相守，后者是潮汐带走名字的悲剧。")
body("七条结局路线（sui、shio、yuri_good、yuri_bad、leave、alone、true）在中段都有同一个选择：“握紧她们，不让任何一个人先走”加小穗 3、小汐 3；“松开手，让她们自己决定”减 1、减 1。这个选择不改变结局归属，只影响数值与部分台词气氛。")

table_caption_and_grid(
    ["位置", "选项", "数值", "结果"],
    [
        ["双女主分歧", "把她们的手交叠在一起，祝她们幸福", "0 / 0", "进入 dlc_yuri_good"],
        ["双女主分歧", "抓住小汐的手，求她留下来", "0 / 0", "进入 dlc_yuri_bad"],
        ["七条结局路线中段", "握紧她们，不让任何一个人先走", "+3 / +3", "结局不变"],
        ["七条结局路线中段", "松开手，让她们自己决定", "-1 / -1", "结局不变"],
    ],
    [3.2, 8.8, 2.0, 2.0],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    "表16 DLC双女主分歧与路线中段选项",
)

heading("3.6 普通结局与隐藏结局", 2)
body("DLC 共有 6 个普通结局与 1 个隐藏结局。普通结局全部计入“DLC 普通结局 N/6”，包括双女主 Bad、双人离开与独行 Bad；隐藏结局不计入普通数量。")

table_caption_and_grid(
    ["结局", "终章走法", "前置条件", "类型"],
    [
        ["DLC 小穗 Good End · 小麦色的白夜", "选 1，握住小穗的手", "小穗≥55", "与主角相守"],
        ["DLC 小汐 Good End · 龙与潮汐的黎明", "选 2，追上小汐", "小汐≥55", "与主角相守"],
        ["DLC 双女主 Good End · 两朵白夜花", "选 3，交叠 → 分歧选“祝她们幸福”", "无", "两位女主相守"],
        ["DLC 双女主 Bad End · 潮汐带走了名字", "选 3，交叠 → 分歧选“抓住小汐”", "无", "两位女主悲剧"],
        ["DLC 双人离开 End · 没有告别的春天", "选 4，一个人离开", "无", "两人都远离主角"],
        ["DLC 独行 Bad End · 白夜之后", "选 5，什么都不选", "无", "主角独行"],
    ],
    [5.4, 7.2, 2.0, 1.4],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    "表17 DLC六个普通结局与终章走法",
)

body("隐藏结局“三个人的团圆”由终章第六项“呼唤她们的名字，许下三个人的约定”进入，条件是已完成 5 个 DLC 普通结局。普通结局的计数只看结局 id 是否已归档，不看结局好坏；双女主 Bad、双人离开、独行 Bad 都算数，重复达成同一个结局不会重复计数。")
body("稳妥的五周目刷法如下：每一轮只走最短路径，终章按表18选择。第五轮结束后，全局普通结局达到 5 个，hidden_unlocked 被写入；再从标题进入 DLC，终章会出现第六项。")

table_caption_and_grid(
    ["周目", "终章选择", "分歧选择", "目标结局", "好感要求"],
    [
        ["1", "握住小穗的手", "—", "dlc_sui_good", "小穗≥55"],
        ["2", "追上小汐", "—", "dlc_shio_good", "小汐≥55"],
        ["3", "把两人的手交叠", "祝她们幸福", "dlc_yuri_good", "无"],
        ["4", "把两人的手交叠", "抓住小汐的手", "dlc_yuri_bad", "无"],
        ["5", "一个人离开", "—", "dlc_leave", "无"],
        ["6", "呼唤她们的名字", "—", "dlc_true", "前 5 个普通结局已归档"],
    ],
    [1.2, 5.4, 3.0, 4.0, 2.4],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT],
    "表18 DLC稳妥五周目与隐藏解锁",
)

note("第五周目也可以选“什么都不选”取得 dlc_alone，用它替换 dlc_leave；两者都计入普通结局，任选其一即可凑满 5 个。若想收齐 6 个普通结局，需要再补一轮另一种选择。")

body("如果愿意在终章前手动存档，可以把 DLC 全收集压缩到三个周目。第一轮专注小穗，做到小穗不低于 55，进入 dlc08 前手动存档；读取该存档依次选择 1、3（分歧祝幸福）、3（分歧抓住小汐）、4、5，可以在一轮内收下 dlc_sui_good、dlc_yuri_good、dlc_yuri_bad、dlc_leave、dlc_alone 五个普通结局。第二轮专注小汐，做到小汐不低于 55，终章选 2 取得 dlc_shio_good；此时普通结局达到 6 个。第三轮从标题重新进入 DLC，终章第六项出现，选择它取得 dlc_true。")
body("注意：每达成一个结局，系统都会自动创建新周目存档，但不会覆盖你在 dlc08 前写下的手动存档。每次读完档后，终章选项会按当前全局普通结局数量重新计算；完成第 5 个普通结局后，读档进入 DLC 也会补写 hidden_unlocked。")

# ---------- 4 全结局 ----------

heading("4 全结局达成条件", 1, page_break=True)
heading("4.1 阅读说明", 2)
body("表19汇总原篇与 DLC 的 18 个图鉴条目。达成条件一列给出路线、阈值与关键选项；追加内容一列标明是否有后日谈。结局名称后的英文 id 可用于对照游戏内的结局图鉴与存档。")
body("表中的“小穗≥65”“小汐≥55”等均为进入判定时的当前数值，不是历史最大值。原篇的 True/Good/Bad 按标签顺序自上而下判定：先看是否≥65，再看是否≥35，否则落入 Bad。DLC 终章则是按选项的显示条件判定，不满足条件的选项直接不显示。")

table_caption_and_grid(
    ["序号", "结局名称（id）", "类别 / 路线", "达成条件", "追加"],
    [
        ["1", "小穗 True End · 小麦色的永远（sui_true）", "原篇 · 小穗线 · True", "第五章去白麦亭 → sui01—sui06；终章结算小穗≥65（满值路线选 +10 或 +6）", "后日谈 sui07"],
        ["2", "小穗 Good End · 面包与明天（sui_good）", "原篇 · 小穗线 · Good", "小穗线；终章结算 35≤小穗<65（满值路线选 0）", "—"],
        ["3", "小穗 Bad End · 会忘记的约定（sui_bad）", "原篇 · 小穗线 · Bad", "小穗线；终章结算小穗<35（低好感路线最低约34，选0触发）", "—"],
        ["4", "小穗 After · 麦田里的婚礼（sui_after）", "原篇 · 后日谈", "达成 sui_true 后，在结局画面点“阅读后日谈 · 小穗”", "sui07"],
        ["5", "小汐 True End · 龙与海的诗（shio_true）", "原篇 · 小汐线 · True", "第五章去海边 → shio01—shio06；终章结算小汐≥65（满值路线选告白 +10）", "后日谈 shio07"],
        ["6", "小汐 Good End · 夏日不会结束（shio_good）", "原篇 · 小汐线 · Good", "小汐线；终章结算 35≤小汐<65（满值路线选 +4 或 0）", "—"],
        ["7", "小汐 Bad End · 沉睡的龙神（shio_bad）", "原篇 · 小汐线 · Bad", "小汐线；终章结算小汐<35（低好感路线最低约33，选0触发）", "—"],
        ["8", "小汐 After · 龙宫的新年（shio_after）", "原篇 · 后日谈", "达成 shio_true 后，在结局画面点“阅读后日谈 · 小汐”", "shio07"],
        ["9", "Bad End · 擦肩而过的缘分（common_bad）", "原篇 · 共同线 · Bad", "第五章选“先去神社，问问神主爷爷”", "—"],
        ["10", "Normal End · 普通的夏天（common_normal）", "原篇 · 共同线 · Normal", "第五章选“把心意收进毕业证书，选择离开这座岛”", "—"],
        ["11", "隐藏 End · 月下的三人（omake）", "原篇 · 隐藏线", "第五章隐藏选项显示条件：小穗≥15 且小汐≥15；选择后进入 omake01", "—"],
        ["12", "DLC 小穗 Good End · 小麦色的白夜（dlc_sui_good）", "DLC · 小穗线 · Good", "dlc08 选 1“握住小穗的手”；小穗≥55", "—"],
        ["13", "DLC 小汐 Good End · 龙与潮汐的黎明（dlc_shio_good）", "DLC · 小汐线 · Good", "dlc08 选 2“追上小汐”；小汐≥55", "—"],
        ["14", "DLC 双女主 Good End · 两朵白夜花（dlc_yuri_good）", "DLC · 双女主线 · Good", "dlc08 选 3“交叠”；分歧选“祝她们幸福”", "—"],
        ["15", "DLC 双女主 Bad End · 潮汐带走了名字（dlc_yuri_bad）", "DLC · 双女主线 · Bad", "dlc08 选 3“交叠”；分歧选“抓住小汐的手”", "—"],
        ["16", "DLC 双人离开 End · 没有告别的春天（dlc_leave）", "DLC · 离开线", "dlc08 选 4“一个人离开”", "—"],
        ["17", "DLC 独行 Bad End · 白夜之后（dlc_alone）", "DLC · 独行线 · Bad", "dlc08 选 5“什么都不选”", "—"],
        ["18", "DLC 隐藏 End · 三个人的团圆（dlc_true）", "DLC · 隐藏线", "已归档 5 个 DLC 普通结局（图鉴显示 DLC 普通 5/6 以上）；再次进入 DLC，dlc08 选 6“呼唤她们的名字”", "—"],
    ],
    [1.0, 4.8, 3.0, 5.4, 1.8],
    [WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER],
    "表19 全结局达成条件总表",
    font_size=10.5,
    zebra=True,
)

heading("4.2 可达性与图鉴", 2)
body("按修复后的数值，18 个图鉴条目全部可达。原篇两个 Bad End（sui_bad、shio_bad）的判定条件是低于 35，而小穗线最低约 34、小汐线最低约 33，因此在低好感路线的终章选择不表态的 0 选项即可触发。DLC 的 7 个条目也全部可达。")
body("原篇 11 个条目包括小穗 4 个（True、Good、Bad、After）、小汐 4 个、共同 Bad 与普通 Normal 两个，以及三人隐藏 1 个；两个 After 条目随对应的 True 一起解锁。")
body("结局图鉴显示“已解锁 X / 18”和“DLC 普通结局 N / 6”。X 统计所有已归档的结局 id，包括原篇与 DLC、普通与隐藏；N 只统计 DLC 中 hidden 为假的 6 个普通结局，用于隐藏线解锁。")

heading("4.3 后日谈与结局归档", 2)
body("后日谈不是独立路线，而是 True End 的追加章节。sui_true 的结局画面会出现“阅读后日谈 · 小穗”，点击后进入 sui07；shio_true 会出现“阅读后日谈 · 小汐”，点击后进入 shio07。后日谈结束后会归档为 sui_after 或 shio_after，因此图鉴中的 After 条目是追加章节的归档结果。")
body("达成任意结局时，系统会先把当前章节、行号、好感、路线标记与自定义名字写入结局存档，再把本周目信息加入归档列表，最后创建一个全新周目存档。原篇的新周目从 ch00 开始，DLC 的新周目从 dlc00 开始。整个过程不会覆盖 12 个手动槽。")
body("如果想回到结局前继续尝试其他选项，应在终章最后一次选择前写一个手动存档，或使用自动存档。结局后直接点“继续游戏”会进入新周目，而不是回到结局画面。")

# ---------- 5 推荐顺序 ----------

heading("5 推荐攻略顺序与问题排查", 1, page_break=True)
heading("5.1 原篇五周目收齐 11 个条目", 2)
body("第一周目走小穗 True。共同线按表2中小穗线最佳的选项走：ch01 面包 +7、ch01b 送面包 +5、ch02b 送伞 +6、ch03b 食盒 +5、ch04b 挡镜头 +5、ch05 白麦亭 +6，进入路线前为 34。路线自动 +27，终章前为 61；在 sui06 最后一次选择前手动存档，选“去吧。我等你回来” +10，结算 71，进入 sui_true。看完结局后点“阅读后日谈 · 小穗”，再收下 sui_after。读完档回到终章存档，改选“这是你的人生，你自己决定” 0，结算 61，收下 sui_good。")
body("第二周目走小汐 True。共同线按小汐线最佳选项：ch01 小汐 +7、ch01b 陪健太 +4、ch02b 接伞 +6、ch03b 系红绳 +5、ch04b 去海边 +5、ch05 海边 +6，另有自动 +2，进入路线前为 35。路线自动 +24，终章前为 59；在 shio06 最后一次选择前手动存档，选告白 +10，结算 69，进入 shio_true，再看后日谈收下 shio_after。读完档改选“什么也不说，只是陪着她” 0，结算 59，收下 shio_good。")
body("第三周目走低好感小穗线，同时收共同结局。共同线尽量选小汐侧：ch01 小汐 +1、ch01b 陪健太 +4、ch02b 接伞 +6、ch03b 系红绳 +5、ch04b 去海边 +5，ch05 先手动存档。先选“先去神社”收下 common_bad；读档选“把心意收进毕业证书，选择离开”收下 common_normal；再读档选“去白麦亭”，进入小穗线，终章选“这是你的人生，你自己决定” 0，结算 34，收下 sui_bad。")
body("第四周目走低好感小汐线。共同线尽量选小穗侧：ch01 面包 +1、ch01b 送面包、ch02b 送伞、ch03b 食盒、ch04b 挡镜头，ch05 选“去海边”，进入小汐线，终章选“什么也不说，只是陪着她” 0，结算 33，收下 shio_bad。")
body("第五周目走三人隐藏线。按 2.3 节的精确走法，在 ch05 选择前把小穗凑到 15、小汐凑到 16，选择隐藏选项，收下 omake。这样五周目可以收齐原篇全部 11 个条目。")

heading("5.2 DLC 三周目收齐 7 个结局", 2)
body("第一周目专注小穗。前八章尽量选择小穗侧的选项，避开双扣与重罚，确保进入 dlc08 时小穗不低于 55。在终章选择前手动存档。先选 1 取得 dlc_sui_good；读档选 3，分歧选“祝她们幸福”取得 dlc_yuri_good；读档再选 3，分歧选“抓住小汐的手”取得 dlc_yuri_bad；读档选 4 取得 dlc_leave；读档选 5 取得 dlc_alone。此时普通结局达到 5 个，hidden_unlocked 已写入。")
body("第二周目专注小汐。前八章尽量选择小汐侧，确保小汐不低于 55；终章选 2 取得 dlc_shio_good。此时普通结局达到 6 个。第三周目从标题重新进入 DLC，终章第六项“呼唤她们的名字”出现，选择它进入 dlc_route_true，取得 dlc_true。")
body("如果不想频繁读档，可以按表18的稳妥五周目逐条走。两种方案都能解锁隐藏结局，区别只是收集速度与手动存档的使用频率。")

heading("5.3 读档分支技巧", 2)
body("终章前的手动存档是最高效的分支工具。原篇的 sui06、shio06 与 DLC 的 dlc08 都是“选择前”的理想存档点；在这些位置存档，读回后可以反复尝试不同终章选项，而不需要重走前八章。")
body("读档会恢复存档时的自定义名字与立绘。如果改过名字或立绘，读旧档后显示的是旧设置；想用新设置继续，需要在标题界面重新进入自定义，或从新周目开始。DLC 存档在读取时如果已满足 5 个普通结局，会自动补写 hidden_unlocked，所以老档也能看到第六项。")
body("跳段与倍速可以加速已读章节，但不会替玩家选择。选项出现时跳段会自动停止，倍速也会被锁定；这是防止误跳重要选择的保护机制。")

heading("5.4 常见问题", 2)
bullet("看不到原篇第五章的隐藏选项：选择时小穗或小汐未达到 15。按 2.3 节的精确走法可以稳定出现。", "原篇隐藏选项：")
bullet("看不到 DLC 终章第 1 或第 2 项：对应角色未达到 55。选项是整项隐藏，不是灰色不可选；需要在前八章集中选择同一侧。", "DLC 单女主选项：")
bullet("看不到 DLC 终章第 6 项：DLC 普通结局未达到 5 个，或达成后没有重新进入 DLC。达成第 5 个普通结局后，从标题重新进入 DLC，或读取任意 DLC 存档，标记会补写。", "DLC 隐藏选项：")
bullet("原篇两个 Bad End 怎么触发：小穗线终章结算低于 35，最低约 34；小汐线低于 35，最低约 33。按 5.1 的低好感走法，终章选择不表态的 0 选项即可触发。", "原篇 Bad End：")
bullet("结局后为什么回到序章：系统在归档结局后自动创建了新周目存档，原篇从 ch00、DLC 从 dlc00 开始。旧进度仍在结局存档与图鉴中，手动槽没有被覆盖。", "结局后的新周目：")
bullet("读档后名字或立绘变了：读档恢复的是存档时的自定义状态，不是当前设置。想继续用新设置，重新进入自定义或开新周目。", "读档与自定义：")
bullet("选择时不能调倍速或跳段：这是防止误操作的保护。选项与结局会被视为重要节点，跳段自动停止，倍速暂时锁定。", "选项时的操作：")
bullet("存档槽位怎么选：12 个手动槽适合在终章前留分支点；自动存档适合日常推进；新周目存档由系统在结局后写入；结局存档保存最近一次结局的最终状态。", "存档槽位：")
bullet("上传表情后没有自动切换：确认当前立绘选择是“默认（随剧情表情）”，而不是锁定的某套内置立绘；同时确认对应心情槽位已经显示“已上传”。锁定固定立绘时不会自动换表情。", "表情不切换：")
bullet("Android 点上传没有反应：第一次打开系统图片选择器需要几秒，等系统文件界面出现后选择一张本地图片；选择完成会回到表情面板并显示“已上传”。如果没有可选图片，可先把 PNG/JPG 放进手机相册或下载目录。", "Android 上传：")

body("按本攻略的顺序，原篇五个周目可以收齐全部 11 个条目，DLC 三个周目可以收齐 7 个条目，合计 18 个图鉴条目。若只想看剧情，不必追求全收集；在每个终章前留一个手动存档，就能用最少重复阅读看到最多分支。")

doc.core_properties.title = "月影缘结 v3.1.3 完整攻略与全结局达成条件（DLC 自定义表情版）"
doc.core_properties.subject = "原篇与 DLC 白夜花攻略"
doc.core_properties.author = "豆包"
doc.core_properties.comments = "覆盖原篇 11 个与 DLC 7 个结局的达成条件，并说明 v3.1.3 表情立绘上传与心情自动切换。"

OUT.parent.mkdir(parents=True, exist_ok=True)
doc.save(str(OUT))
print("SAVED", OUT, OUT.stat().st_size)
