# -*- coding: utf-8 -*-
import docx
from docx.shared import Inches, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn

path = r"D:\unity\月影缘结-Ver4.1.1.2\月影缘结-V4.1.1.2-3D模型适配说明.docx"
doc = docx.Document(path)

def set_font(run, size=10.5, bold=False):
    run.font.name = "微软雅黑"
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "微软雅黑")
    run.font.size = Pt(size)
    run.bold = bold

doc.add_page_break()
h = doc.add_paragraph()
set_font(h.add_run("V4.1.1.2 修订：默认 2D 立绘 / 关闭物理 / 白模修复 / 亮度回调"), 15, True)

intro = doc.add_paragraph()
set_font(intro.add_run(
    "本版只改角色显示与性能，剧情、选项、结局、存档格式均未改动，V4.1.1.1 及更早的存档可以直接读取。"
))

sections = [
    ("一、默认启用 2D 立绘", [
        "全新安装和旧偏好升级后，游戏都以经典 2D 立绘启动；实时 3D 改为设置里手动开启。",
        "设置页的按钮文案为“实时 3D：开 / 实时 3D：关（经典立绘）”，点击立即生效并写入偏好。",
        "导入 3D 模型不再自动切换 3D，只提示“设置里开启实时 3D 可预览”，避免低配设备被切到高负载模式。",
        "关闭 3D 时，舞台相机与角色世界整体禁用，不参与渲染，也不再有骨骼/材质开销。",
    ]),
    ("二、只保留动作，不计算碰撞与物理", [
        "工程内没有 Rigidbody、Collider 或任何物理交互；角色只有骨骼动作、morph 表情与呼吸摆动。",
        "启动时执行 Physics.simulationMode = Script，彻底停掉物理步进，避免高模场景被物理线程拖慢。",
        "移动端 3D 舞台渲染纹理降为 960×540，桌面保持 1280×720；动作仍按 60fps 更新，连贯度不变。",
    ]),
    ("三、白模修复（重点）", [
        "旧版导入模型时只复制 tex / sp / toon / textures 这几个固定目录，扩展名也只允许少数几种。",
        "很多模型把贴图放在“材质 / Texture / img / Sph / 其他子文件夹”里，贴图被漏拷，模型便显示为白模或灰模。",
        "现改为递归复制模型目录下全部素材：png/jpg/jpeg/bmp/tga/dds/gif、spa/sph、mtl/obj/pmx/pmd/glb/gltf/vrm、txt/json/bin，并保留原始相对路径（PMX 内贴图路径相对模型文件）。",
        "限制：最多 4 层子目录、素材总量 800MB 上限，自动跳过隐藏目录与 __MACOSX。",
        "贴图匹配顺序：同目录精确匹配 → 忽略扩展名 → 全目录模糊匹配（忽略空格、下划线、全半角）。",
        "若贴图确实缺失（模型包本身少图），材质使用中性陶土色兜底，并在 Player.log 写入“[3D] 贴图缺失→中性色兜底：材质名 tex=路径”，不再出现刺眼纯白模型。",
    ]),
    ("四、亮度与表情回调", [
        "主光 0.95、补光 0.40、环境光 (0.46,0.49,0.56)；着色器环境项 SH×0.55+0.24、漫反射 0.58；球面贴图 SPH×1.45、SPA×0.45。",
        "表情幅度收窄：笑 62→28、羞 70→42、悲 62→32、哭 70→44、怒 68→34、惊 72→38；说话口型 38→18。",
        "动作角度收敛：掩口、抚胸、摸头、理头发、合十、抱臂、拥抱、哭、踢等不再甩到夸张角度。",
        "上一版“第一次压暗”的参数已废弃，本版为中间值，实机截图见文末。",
    ]),
    ("五、实测结论", [
        "Windows 实机：默认启动 Player.log 记录 use3D=False，画面为 2D 立绘；设置手动开启后 3D 舞台正常显示，动作与表情连续。",
        "九款玩家模型复测：德蕾琪娜、安魂曲·小汐、青雀裸足、艾尔莎×2、昔涟、藿藿 正常；青雀（分桦）模型包缺 5 张贴图、银狼（清凉版）压缩包内文件名乱码，属于模型包自身问题，现以中性色兜底并写日志，不再纯白。",
        "Android：arm64-v8a 与 armeabi-v7a 均构建成功，versionCode 4112 / versionName 4.1.1.2，清单固定横屏。",
    ]),
]

for title, items in sections:
    p = doc.add_paragraph()
    set_font(p.add_run(title), 12, True)
    for it in items:
        b = doc.add_paragraph(style="List Bullet")
        set_font(b.add_run(it))

cap = doc.add_paragraph()
set_font(cap.add_run("实机截图：默认 2D 立绘"), 10, True)
doc.add_picture(r"D:\galagame\_shot\v4112_default2d.png", width=Inches(6.2))
cap2 = doc.add_paragraph()
set_font(cap2.add_run("实机截图：设置里手动开启实时 3D"), 10, True)
doc.add_picture(r"D:\galagame\_shot\v4112_3d_on.png", width=Inches(6.2))

doc.save(path)
print("saved", path)
