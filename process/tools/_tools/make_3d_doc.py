# -*- coding: utf-8 -*-
import os
from docx import Document
from docx.shared import Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH

OUT = r"D:\unity\月影缘结-Ver4.1.1.1\月影缘结-V4.1.1.1-3D模型适配说明（修订版）.docx"

doc = Document()
style = doc.styles['Normal']
style.font.name = 'Microsoft YaHei'
style.font.size = Pt(10.5)
style.paragraph_format.line_spacing = 1.35


def h(text, level=1):
    p = doc.add_heading(text, level=level)
    for r in p.runs:
        r.font.name = 'Microsoft YaHei'
        r.font.color.rgb = RGBColor(0x1F, 0x3A, 0x5F)
    return p


def para(text, bold=False):
    p = doc.add_paragraph()
    r = p.add_run(text)
    r.bold = bold
    return p


def bullet(text):
    p = doc.add_paragraph(text, style='List Bullet')
    p.paragraph_format.space_after = Pt(2)
    return p


def table(rows, widths=None):
    t = doc.add_table(rows=len(rows), cols=len(rows[0]))
    t.style = 'Light Grid Accent 1'
    for i, row in enumerate(rows):
        for j, cell in enumerate(row):
            c = t.cell(i, j)
            c.text = str(cell)
            for p in c.paragraphs:
                for r in p.runs:
                    r.font.size = Pt(9.5)
                    r.font.name = 'Microsoft YaHei'
                    if i == 0:
                        r.bold = True
    doc.add_paragraph()
    return t


doc.add_heading('《月影缘结》V4.1.1.1', 0)
p = doc.add_paragraph()
p.alignment = WD_ALIGN_PARAGRAPH.CENTER
r = p.add_run('3D 角色模型适配 / 表情 / 手足动作 / 眼部渲染 修订说明')
r.bold = True
r.font.size = Pt(13)
p2 = doc.add_paragraph()
p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
p2.add_run('版本号：V4.1.1.1（第二次修订构建）　适用平台：Windows / Android').font.size = Pt(9)

h('一、这一版做了什么', 1)
para('V4.1.1.1 把原来“只能读固定几只内置模型”的 3D 立绘，补成了“玩家自己上传任意常见 MMD 模型也能正常显示、会眨眼、会说话、会摆手抬腿”的完整链路。核心改动集中在解析、材质、表情、骨骼动作四层：')
bullet('PMX 解析补齐了表情（morph）、球面贴图（SPH/SPA）、骨骼 IK 段、SDEF/QDEF 权重；此前遇到带表情或 QDEF 的模型会直接报错。')
bullet('贴图新增 TGA / BMP / DDS 运行时解码，并统一使用 Repeat 采样，修掉了“整张脸糊成纯色”“眼睛变两个白球”的一大类问题。')
bullet('材质按 PMX 的双面标记决定是否背面剔除。之前一律双面渲染，背面用反向法线受光，模型轮廓会浮出一圈发黑的“脏描边”。')
bullet('骨骼上限从 256 提到 1024。长发、裙摆、饰品骨骼多的模型不会再被强行绑到胯骨上，发丝不会被拉成细条糊住脸。')
bullet('新增表情驱动（自动眨眼、说话口型、喜怒哀惊羞）与 18 种手/臂/足/腿动作，由台词关键词自动触发。')
bullet('动作旋转改为“绕身体轴、在父骨骼姿态之上叠加”：抬上臂会带着前臂走，屈肘是相对上臂弯，不再出现把胳膊拧到侧面、前臂和上臂脱节的情况。')

h('二、支持哪些模型、怎么上传', 1)
para('支持格式：', bold=True)
table([
    ['格式', '支持情况', '说明'],
    ['PMX（MMD）', '完整支持', '含表情、球面贴图、物理骨骼（物理不模拟，只做静态摆动）'],
    ['PMD（旧版 MMD）', '不支持', '请用 PMX 编辑器另存为 PMX 2.0'],
    ['GLB / GLTF', '支持', 'VRM 0.x/1.0 的 .vrm 可改名为 .glb 直接上传'],
    ['OBJ', '支持（无骨骼）', '只能静态站立，不做动作'],
    ['ZIP 打包', '支持', '模型 + tex/textures/toon/sp 等同级目录一起压缩上传'],
    ['RAR / 7Z', '不支持', '请解压后重新压成 ZIP，或直接选 PMX 文件'],
], )

para('上传路径：', bold=True)
bullet('Windows：主界面「设置」→「角色外观 / 3D 模型」→「上传模型」，选择 .pmx / .glb / .zip。')
bullet('Android：同上入口，调用系统文件选择器；建议先把模型解压到手机「Download」目录再选 PMX，贴图目录要和 PMX 放在一起。')
bullet('两位女主可以分别上传，互不影响；每条故事线（原篇 / DLC / 隐藏线）的自定义动作也各自独立保存。')

h('三、上传后引擎会自动做哪些处理', 1)
table([
    ['步骤', '处理内容', '目的'],
    ['1 解析', '顶点 / 面 / 材质 / 骨骼 / 表情 / 贴图索引', '建立可蒙皮网格'],
    ['2 权重', 'BDEF1/2/4、SDEF、QDEF 全部读入，最多 1024 根骨骼', '长发、裙摆不被错误合并'],
    ['3 归一化', '按包围盒身高缩放到 1.66 m，脚底对齐 y=0，水平居中', '所有模型在舞台上一样高'],
    ['4 朝向', '用眼睛类材质重心与头骨前后关系判断正反，必要时整体转 180°', '不会把后脑勺对着镜头'],
    ['5 材质', '双面标记→剔除；Alpha 裁剪；SPH 乘算 / SPA 加算；眼睛材质单独提亮', '轮廓干净、眼神有光'],
    ['6 贴图', 'PNG/JPG 直接读；TGA/BMP/DDS 运行时解码；缺失贴图在日志里列出文件名', '贴图格式不再挑食'],
    ['7 表情', '按 morph 名打分挑选眨眼 / 笑 / 怒 / 悲 / 惊 / 羞 / 口型 / 眉', '没有表情的模型自动降级为骨骼表情'],
], )

h('四、表情系统', 1)
para('每个模型加载后会在日志里打印一行 [3D][MorphMap]，列出识别到的表情通道。运行时的规则：')
bullet('眨眼：每 2~5 秒一次，单次 0.17 秒，20% 概率连眨两下；没有「まばたき/眨眼」 morph 时自动跳过。')
bullet('口型：只有当前说话的角色张嘴，按 あ/い/う 三个口型轮换，开合幅度随语句节奏起伏，停止说话后 0.2 秒内闭合。')
bullet('情绪表情：由台词情绪字段驱动。笑（62）、羞（70+轻微笑）、悲（62+泪 10）、哭（70+悲 46）、怒（68）、惊（72），通道权重平滑过渡，不会瞬切。')
bullet('眉毛 / 眼睛高光类 morph 只在对应情绪下轻量叠加，避免“表情过火”。')

h('五、手 / 臂 / 足 / 腿动作', 1)
para('动作由台词自动推断（例如出现“捂住嘴”“握紧拳头”“踮起脚”“踢”“跪下”“靠在她肩上”），也可以在自定义动作里手动指定。本版新增/重做的动作：')
table([
    ['类别', '动作', '触发关键词示例'],
    ['手部', '掩口 cover / 抚胸 chest / 背手 behind / 摸头 headpat / 理头发 hair', '捂住嘴、放在胸口、背在身后、摸摸头、别到耳后'],
    ['手部', '握拳 fist / 合十 pray / 抱臂 crossarm / 放膝 lap / 捧脸 stroke / 指 point / 耸肩 shrug / 拍手 clap', '握紧拳头、双手合十、抱着胳膊、放在膝上、捧着脸、指着、耸肩、拍手'],
    ['腿部', '踮脚 tiptoe / 踢 kick / 跺脚 stomp / 跪 kneel', '踮起脚、踢、跺脚、跪下'],
    ['身体', '靠肩 shoulder / 拥抱 hug / 牵手 handhold / 鞠躬 bow / 转身 turn', '靠在她肩上、抱住、牵住手、鞠躬、转身'],
], )
para('说明：MMD 标准骨架（センター/上半身/腕/ひじ/手首/足/ひざ/足首，或 VRM Humanoid 命名）都能直接驱动；手指按 指/finger/thumb/index 等关键词成组绑定，握拳时逐节内收。模型缺少某段骨骼时，对应动作自动跳过，不会把模型扭变形。')

h('六、眼部渲染：修了什么、还剩什么', 1)
para('已修：', bold=True)
bullet('贴图采样由 Clamp 改 Repeat。很多模型脸部 UV 的 V 是负值（导出时整体下移了 1），Clamp 会把眼睛、嘴采成贴图边缘的纯色，看起来就是“白眼球 + 没有五官”。')
bullet('虹膜材质（名字含“瞳孔 / iris / pupil”）改为最后绘制且不受深度影响，解决虹膜和眼白几乎共面、被深度测试判负后只剩白眼球的问题。')
bullet('眼睛材质单独降低 Alpha 裁剪阈值、提高自发光与球面贴图强度，瞳孔边缘不再被裁出锯齿。')
bullet('双面渲染改按材质标记剔除，睫毛、刘海不再因为背面法线受光而在脸上压出一层灰黑。')
para('仍然存在的模型侧问题（非引擎 bug）：', bold=True)
bullet('有的模型虹膜是一颗小球，藏在眼白球体内部，靠眼白贴图的透明孔透出来。这类模型的眼白贴图一旦被作者合并成不透明，虹膜就只能露出一小条——属于模型本身结构，换一只同作者的其他模型通常正常。')
bullet('部分模型的前发/鬓发本来就盖住眼睛（人物设定如此，例如德蕾琪娜）。这不是渲染错误。')
bullet('个别模型缺失贴图时会出现纯白/纯灰人形。日志会打印「[3D] 贴图缺失：xxx.png」，按提示把贴图放回同名目录即可。')

h('七、九款样本模型实测结果', 1)
table([
    ['模型', '顶点/骨骼/表情', '结果', '备注'],
    ['德蕾琪娜（内置女主A）', '31,626 / 957 / 63', '通过', '刘海遮眼属设定；表情、动作正常'],
    ['安魂曲·小汐（内置女主B）', '— / 542 / —', '通过', '游戏内实测正脸、眼神正常'],
    ['青雀（分桦）', '23,144 / 356 / 81', '部分通过', '模型包缺 服一/服二/Face_Color 等 5 张贴图，显示为白模；补图即可'],
    ['青雀裸足', '25,229 / — / —', '通过', 'V 坐标为负，Repeat 采样后眼睛正常'],
    ['艾尔莎·水手服', '71,250 / 363 / 1', '通过', '贴图完整，表情靠骨骼驱动'],
    ['艾尔莎·无外套', '89,331 / 199 / 217', '通过', '表情通道多，自动挑选 22 个常用表情'],
    ['时依水手服', '39,548 / 388 / 52', '基本通过', '虹膜球藏在眼白内，只露出一部分；面部与服装正常'],
    ['银狼（清凉版）', '20,913 / 440 / 85', '未通过', '压缩包内文件名是乱码，贴图全部找不到，显示灰模；重新用 UTF-8 解压即可'],
    ['昔涟（裸足）', '25,943 / 494 / 102', '通过', '附加 UV 通道模型，正常加载'],
    ['藿藿', '29,289 / 532 / 58', '通过', '贴图完整，粉瞳正常'],
], )

h('八、常见问题排查', 1)
para('1）模型一片纯白 / 纯灰：', bold=True)
para('打开日志 %USERPROFILE%\\AppData\\LocalLow\\Tsukikage Studio\\月影缘结\\Player.log，搜索「贴图缺失」。缺哪张就把同名文件放回 PMX 同级目录（注意大小写和全半角）。')
para('2）模型背对镜头：', bold=True)
para('日志搜「[3D][Facing]」，rotated=180 表示已自动翻转。若仍背对，多半是该模型眼睛材质命名特殊，可把模型旋转 180° 后重新导出。')
para('3）动作幅度怪异 / 胳膊穿模：', bold=True)
para('多为模型骨骼比例特殊（例如手臂极短或肩骨在很外侧）。可在「设置 → 3D 动作强度」调低，或换用标准身高比例的模型。')
para('4）安卓上模型很卡：', bold=True)
para('超过 6 万顶点的模型在中低端机建议先减面；本版已把骨骼上限提高，但蒙皮开销与顶点数成正比。')

doc.add_paragraph()
para('附：本次构建同时修复了材质双面剔除、球面贴图、表情冻结开关、单模型预览工具（-preview 参数），方便逐只模型验收。')

os.makedirs(os.path.dirname(OUT), exist_ok=True)
doc.save(OUT)
print('saved', OUT)
