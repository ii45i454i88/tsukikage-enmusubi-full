# -*- coding: utf-8 -*-
"""
《月影缘结》DLC「白夜花」剧本生成器 v2。
保留 v1 的人工分镜、选择支、结局结构；重写场景扩写层，
用“情绪阶段 + 场景细节”的组合替代少量句池的机械重复。
"""
import os, sys, json, random, re

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_dlc as base
from prologue_lines import FERRY as PROLOGUE_FERRY, BAKERY as PROLOGUE_BAKERY
from ending_lines import ALL as ENDING_LINES

OUT = base.OUT
random.seed(310)
YOU = base.YOU

# 场景细节：全部是可在任何地点成立的小物件 / 小动作 / 光与声音。
# 每个细节都带一点“有人在生活”的痕迹，避免空泛的风景描写。
DETAILS = [
    "窗台上的薄灰", "围裙口袋里的半截铅笔", "被热气熏白的玻璃", "桌角磕掉的一小块漆",
    "晾在椅背上的围巾", "没有写完的便签", "杯沿留下的淡淡口红印", "被雨打湿的鞋尖",
    "门缝里漏进来的一线光", "墙上的旧挂历", "用了一半的橡皮", "卷起边的剧本",
    "冰箱上贴着的便签", "被海风吹歪的风铃", "烤盘边缘焦掉的糖霜", "袖口沾着的面粉",
    "手背上浅浅的烫痕", "没有合拢的伞", "被翻到卷边的旧书", "窗台外停着的海鸥",
    "地板上并排的两双鞋", "桌下偷偷碰到的膝盖", "还没拆封的创可贴", "被谁咬了一口的饭团",
    "写着两个名字的纸杯", "被海盐磨白的木栏杆", "挂在门后的旧钥匙", "没有寄出的明信片",
    "被风吹散的粉笔灰", "灯罩上落着的小飞虫", "煮到一半的牛奶", "裂了一道缝的杯子",
    "被谁重新摆正的相框", "压在玻璃下的车票", "抽屉深处的红线", "已经过期的汽水",
    "被雨泡皱的节目单", "写着“别忘了”的便签", "没有关紧的水龙头", "阳台上半干的校服",
    "被猫踩过的稿纸", "门槛上磨出的凹痕", "台风前贴的胶带", "收音机上的天线",
    "从海那边飘来的塑料袋", "被人遗忘的许愿牌", "绑在栏杆上的红绳", "被太阳晒褪色的海报",
    "手电筒里的最后一格电", "蜡烛烧出的凹坑", "墙角堆着的纸箱", "用报纸包着的花",
    "还没有送出去的信", "被谁握热的硬币", "冰箱里剩下的半个柠檬", "洗到发白的毛巾",
    "窗玻璃上写的字", "被海浪推上来的贝壳", "沙滩上的两道脚印", "停在电线上的麻雀",
    "路灯下打转的飞蛾", "被风翻开的书页", "教室里多出来的一把椅子", "黑板角落没擦干净的名字",
    "讲台上没收走的水杯", "走廊尽头亮着的灯", "更衣柜里掉出来的照片", "被谁调暗的台灯",
    "餐桌上多摆的一副碗筷", "锅里还温着的汤", "面包篮里最后一只可颂", "写着“留给你”的纸条",
    "被雨淋湿的刘海", "粘在脸颊上的一缕头发", "发梢滴下来的水", "冻得发红的指尖",
    "被谁轻轻拉住的袖口", "靠得很近的呼吸", "停在半空的手", "没有说出口的唇形",
    "被海风吹乱的衣领", "肩头落着的一小片花瓣", "鞋带松开的那一瞬", "转身时扬起的裙角",
    "被灯光拉长的影子", "玻璃上重叠的倒影", "掌心留下的温度", "手背上未干的泪痕",
    "被咬住的下唇", "笑到一半僵住的表情", "别开脸时红掉的耳尖", "偷偷攥紧的衣角",
    "装作不经意的回头", "隔着人群的对视", "同时伸出的手", "又同时缩回去的指尖",
]

SENSES = [
    "海水留下的咸味", "烤焦的麦香", "旧木头的潮气", "雨前的土腥味", "蜡烛熄灭后的烟味",
    "面包出炉的甜香", "校服上的洗衣粉味", "海风里的铁锈味", "神社线香的苦味", "热牛奶的奶香",
    "被太阳晒暖的棉布味", "码头柴油机的味道", "教室粉笔灰的味道", "刚割过的草味", "夜里的凉意",
    "从窗缝钻进来的风", "远处汽笛的低鸣", "屋檐滴水的声音", "翻动书页的沙沙声", "谁压低的呼吸",
]

MEMORIES = [
    "小时候在码头等船的那个下午", "第一次学揉面时满手的面粉", "台风夜里祖母唱的摇篮曲",
    "三个人在屋顶分一罐汽水的夏天", "小汐第一次牵我过礁石的那天", "小穗把烤焦的面包藏进袖子里的样子",
    "旧校舍走廊里数过的瓷砖", "白夜花祭上那盏没有点亮的灯", "毕业那天没有说出口的再见",
    "渡轮靠岸时她站在人群最后面", "海洞入口那股冷得刺骨的风", "她把围巾分我一半的冬夜",
    "写在课桌上的那个名字", "被雨困在公交站的傍晚", "第一次听见龙神传说的夜晚",
    "祖母把店钥匙放在我掌心的重量", "三个人一起淋雨走回家的路", "阿穗和阿潮被撕掉的那页日记",
]

FUTURES = [
    "明年春天还能一起看海", "白麦亭的灯一直亮着", "小汐不再被潮声叫走", "小穗能烤出自己想要的面包",
    "三个人可以不用再选", "这座岛不再需要谁留下", "台风过去之后还有晴天", "名字不会被海抹掉",
    "车站的下一班车会晚点", "东京的雪落不到胧月岛", "旧船还能再出一次海", "神社的签上写着“同行”",
    "海洞的门永远关上", "白夜花只开在岸上", "谁都不用说对不起", "明天还能在这张桌子前见面",
]

TOPICS = [
    "白夜花", "海", "面包", "红绳", "祭典", "明天", "离开", "留下", "名字", "记忆",
    "台风", "旧日记", "灯塔", "神社", "学校", "东京", "龙神", "阿穗", "阿潮", "旧船",
    "春天", "雪", "日出", "潮声", "烤箱", "围裙", "车站", "码头", "海洞", "约定",
]

TAILS = [
    "灯光轻轻晃了一下。", "远处传来一声潮响。", "谁都没有再说话。", "海风从门缝里钻进来。",
    "窗外的雨又密了一点。", "我听见自己的心跳。", "她低下头，又抬起来。", "空气里留下一点甜味。",
    "这句话落在桌面上，像一粒盐。", "我记住了这个瞬间。", "风把她的头发吹到脸侧。",
    "灯光把两个人的影子叠在一起。", "远处有船鸣。", "夜比刚才更深了。", "杯里的水纹还在晃。",
    "谁的手指轻轻碰了一下。", "我忽然不敢看她的眼睛。", "她笑了一下，又收回去。",
    "门外的脚步声远了。", "海面像一块没有写完的纸。", "这句话之后，什么都回不去了。",
    "我把手插进口袋。", "她的睫毛上像挂着水。", "烤箱发出很轻的一声响。",
    "神社的铃在风里响了一下。", "教室里只剩下钟表声。", "站台的广播响了一遍又一遍。",
    "潮水漫过脚背，又退回去。", "窗玻璃上映出三个人的脸。", "红绳在灯下亮了一瞬。",
    "谁也没有去开那盏更亮的灯。", "面包的香气慢慢冷下来。", "她的影子落在我的鞋面上。",
    "我听见衣料摩擦的细响。", "海风把话吹散了一半。", "这一刻长得像一整个冬天。",
    "她终于把手伸过来。", "我握住了，又怕握疼她。", "谁都没有先松开。",
    "天边露出一线很淡的光。", "这句话像一根线，绷得很紧。", "她别开脸，耳尖却红了。",
]

# ---------------------------------------------------------------- 情绪阶段模板
# 每个阶段 10 行：旁白 / 小穗 / 小汐 / 悠 / 旁白 / 心内 / 小穗 / 小汐 / NPC / 旁白。
# 所有模板都带 detail / topic / npc 变量，保证同一场景内不会出现完全相同的句子。
STAGES = [
    {  # 0 日常
        "n1": "{time}，{place}。{weather}。{detail}就在最显眼的地方。",
        "s1": "「{you}，你看，{topic}又回到这里了。」",
        "h1": "「别说得像它自己会走路。是有人放回来的。」",
        "y1": "「{topic}的事，我们慢慢说。」",
        "n2": "{prop}旁边落着{detail}，像谁匆忙间留下的证据。",
        "i1": "我忽然想起{memory}。",
        "s2": "「我昨晚梦见{topic}。醒来时，{detail}还在。」",
        "h2": "「梦都是反的。可你每次都要当真。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "风从门外绕进来，带着{sense}。谁都没有先走。",
    },
    {  # 1 试探
        "n1": "{place}比平时安静。{detail}被谁挪动过，又放回原处。",
        "s1": "「{you}，你有没有觉得，{topic}最近不太对劲？」",
        "h1": "「她不是不对劲。她只是终于装不下去了。」",
        "y1": "「你们两个，能不能先把话说完？」",
        "n2": "我看见{detail}底下压着一张折过的纸。",
        "i1": "如果{memory}能重来一次，我会不会说得更早一点。",
        "s2": "「我不是在担心{topic}。我是在担心你。」",
        "h2": "「担心有什么用。海又不会听。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "{detail}被风吹得轻轻响。{place}里没有人接话。",
    },
    {  # 2 秘密
        "n1": "我在{prop}后面找到了{detail}。它不该出现在这里。",
        "s1": "「{you}，{topic}的事，你早就知道了吧？」",
        "h1": "「别念出来。念出来就会变成真的。」",
        "y1": "「那就让它变成真的。至少我们知道了。」",
        "n2": "{detail}上有一道新的折痕，像被人反复打开又合上。",
        "i1": "原来{memory}不是我想的那样。",
        "s2": "「所以{topic}，从一开始就不是意外？」",
        "h2": "「岛上没有意外。只有没人愿意说的事。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "光线从{place}的窗格间移过去。{detail}一半亮，一半暗。",
    },
    {  # 3 冲突
        "n1": "争吵是从{detail}开始的。很小的一件事，却像把整间{place}掀翻。",
        "s1": "「你能不能不要每次都替别人决定？」",
        "h1": "「那你呢？你每次决定的时候，问过谁？」",
        "y1": "「都停下。{topic}不是你们任何一个人的。」",
        "n2": "{prop}被碰倒在地上。{detail}滚到桌脚边。",
        "i1": "我想起{memory}，想起那时候我们连吵架都不会。",
        "s2": "「我不是想赢。我只是不想再失去。」",
        "h2": "「失去？你连拥有过都不肯承认。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "{detail}安静地躺在地上。谁都没有去捡。",
    },
    {  # 4 靠近
        "n1": "雨把{place}关了起来。{detail}就在我们之间，很近。",
        "s1": "「{you}，你站那么远做什么？」",
        "h1": "「她怕靠太近，就舍不得走了。」",
        "y1": "「我没有要走。至少今晚没有。」",
        "n2": "我看见{detail}上沾了一点水，像谁没有擦干的眼泪。",
        "i1": "如果{memory}能停在这里，也许我需要的东西已经够了。",
        "s2": "「你手很冷。和海水一样。」",
        "h2": "「那你就握久一点。握到暖为止。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "{detail}在我们之间轻轻晃。谁都没有先松开手。",
    },
    {  # 5 失去的预感
        "n1": "{place}的灯忽然暗了一格。{detail}在阴影里看不清了。",
        "s1": "「{you}，如果有一天我忘了{topic}，你会提醒我吗？」",
        "h1": "「别问这种问题。问了就会成真。」",
        "y1": "「不会。我不会让你忘。」",
        "n2": "{prop}上落着{detail}，像一场很轻的雪。",
        "i1": "我忽然很怕{memory}变成只有我一个人记得的事。",
        "s2": "「我不是在害怕离开。我是害怕留下的人太难过。」",
        "h2": "「那就一起难过。总比一个人好。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "潮声从很远的地方压过来。{detail}跟着震了一下。",
    },
    {  # 6 告白
        "n1": "{place}里只剩下{detail}和两个人的呼吸。",
        "s1": "「{you}，我喜欢你。不是今天才开始的。」",
        "h1": "「你终于说出来了。我还以为你要带到下辈子。」",
        "y1": "「我听见了。我会记住，记得很清楚。」",
        "n2": "{detail}被谁握在手里，握得发皱。",
        "i1": "原来{memory}一直在等这一句话。",
        "s2": "「我不需要你现在回答。我只是不想再瞒着。」",
        "h2": "「她不需要回答。她只要别逃走。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "风停了一拍。{detail}在灯下亮得几乎透明。",
    },
    {  # 7 抉择
        "n1": "{place}外面传来潮声。{detail}被放在我们三个人中间。",
        "s1": "「选吧。{topic}，还是我们。」",
        "h1": "「别逼她。她已经够难受了。」",
        "y1": "「我不想选。可我知道，不选也是一种选择。」",
        "n2": "{detail}上倒映着三张脸，谁都不像自己。",
        "i1": "如果{memory}能给我一个答案，我愿意拿{prop}去换。",
        "s2": "「不管你怎么选，我都不会怪你。」",
        "h2": "「我会。我会怪你，也会等你。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "{detail}被推回桌子中央。像一颗没有落下的棋子。",
    },
    {  # 8 风暴 / 告别
        "n1": "台风把{place}吹得东倒西歪。{detail}是唯一没有动的东西。",
        "s1": "「抓住我。别松手。」",
        "h1": "「你才是。别又一个人往前冲。」",
        "y1": "「这次不会。我保证。」",
        "n2": "雨水打在{detail}上，发出很小的声音。",
        "i1": "我想起{memory}，想起那时候我以为我们会一直这样。",
        "s2": "「如果过不去，你要记得{prop}在哪里。」",
        "h2": "「我不要记得东西。我要记得你。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "浪声盖过了一切。{detail}在黑暗里闪了一下，又灭了。",
    },
    {  # 9 余韵 / hook
        "n1": "天亮的时候，{place}安静得像什么都没发生。{detail}还在原处。",
        "s1": "「{you}，我们以后还会来这里吗？」",
        "h1": "「会。只要你还愿意来。」",
        "y1": "「我会来。带着{prop}来。」",
        "n2": "{detail}上留着一道新的痕迹，像谁刚刚来过。",
        "i1": "我知道{memory}已经回不去了。可我还是想再站一会儿。",
        "s2": "「有些话，等下一次再说吧。」",
        "h2": "「下一次。你说的。」",
        "v1": "{npcline}  {detail}在旁边轻轻响了一下。",
        "n3": "{detail}被晨光照亮。{place}之外，海还在响。",
    },
]

STAGE_SLOTS = ["n1", "s1", "h1", "y1", "n2", "i1", "s2", "h2", "v1", "n3"]


def clean(s):
    return base.txt(s)


def emit(ch, who, text, detail="", sense="", memory="", force=False, **kw):
    text = clean(text)
    if not text:
        return
    if (not force) and text in base.used:
        # 同一句式再次出现时，用本场景的物件与感官细节把它变成另一句话，
        # 而不是原样重复。这样既保留节奏，也不会让玩家连续看到同一句。
        choices = []
        for d in (detail, sense, memory):
            if d:
                # 保留原句的引号/句号，把细节作为独立的旁白动作接在后面。
                sep = " " if text.endswith("」") else ""
                choices.append(text + sep + d + "。")
                choices.append(text + sep + d + "轻轻晃了一下。")
        for d in (detail, sense, memory):
            if not d:
                continue
            for tail in TAILS:
                sep = " " if text.endswith("」") else ""
                choices.append(text + sep + d + "，" + tail)
        for tail in TAILS:
            sep = " " if text.endswith("」") else ""
            choices.append(text + sep + tail)
        for cand in choices:
            if cand and cand not in base.used:
                text = cand
                break
    base.used.add(text)
    d = {"who": who, "text": text}
    d.update({k: v for k, v in kw.items() if v not in (None, "")})
    ch["lines"].append(d)


def write_manual(ch, lines):
    for who, text in lines:
        attrs = {}
        if who == "小穗":
            attrs = {"chara": "sui", "pos": "l", "emo": "normal"}
        elif who == "小汐":
            attrs = {"chara": "shio", "pos": "r", "emo": "normal"}
        emit(ch, who, text, force=True, **attrs)


def remove_last_text(ch, count):
    removed = 0
    while ch["lines"] and removed < count:
        line = ch["lines"][-1]
        if line.get("text"):
            ch["lines"].pop()
            removed += 1
        else:
            ch["lines"].pop()


def pick_topic(sc, route, idx):
    pool = [sc.prop, sc.place, "白夜花", "海", "明天", "留下", "记忆", "名字"]
    if route:
        pool = base.ROUTE_WORDS.get(route, []) + pool
    pool += TOPICS
    return pool[(idx * 5 + len(sc.place)) % len(pool)]


def pick_detail(sc, idx):
    return DETAILS[(idx * 7 + len(sc.place) + len(sc.prop)) % len(DETAILS)]


def make_context(sc, route, idx):
    topic = pick_topic(sc, route, idx)
    detail = pick_detail(sc, idx)
    return dict(
        you=YOU, place=sc.place, time=getattr(sc, "time", "那天"),
        weather=getattr(sc, "weather", "风从海面吹过来"),
        event=sc.event, secret=sc.secret, prop=sc.prop,
        npc=getattr(sc, "npc", "无"),
        npcline=base.strip_quotes(getattr(sc, "npc_line", "（没有人接话，只有风从门缝里穿过。）")),
        mood=sc.mood, topic=topic, detail=detail,
        sense=SENSES[idx % len(SENSES)],
        memory=MEMORIES[(idx * 3 + len(sc.place)) % len(MEMORIES)],
        future=FUTURES[(idx * 5 + len(sc.prop)) % len(FUTURES)],
    )


def line_for(slot, sc, route, idx, stage):
    stage = STAGES[max(0, min(9, stage))]
    tpl = stage[slot]
    ctx = make_context(sc, route, idx)
    try:
        text = tpl.format(**ctx)
    except Exception:
        text = tpl
    who = {
        "s1": "小穗", "s2": "小穗",
        "h1": "小汐", "h2": "小汐",
        "y1": YOU,
        "i1": YOU,
        "v1": getattr(sc, "npc", "无") if getattr(sc, "npc", "无") and getattr(sc, "npc", "无") != "无" else "旁白",
    }.get(slot, "旁白")
    attrs = {}
    if slot in ("s1", "s2"):
        attrs = {"chara": "sui", "pos": "l", "emo": base.emo(sc.mood)}
    elif slot in ("h1", "h2"):
        attrs = {"chara": "shio", "pos": "r", "emo": base.emo(sc.mood)}
    return who, text, attrs, ctx["detail"], ctx["sense"], ctx["memory"]


TOTAL_HINT = 100


def write_scene(ch, sc, total, route=None, scene_key="", arc=0, prefix=None):
    global TOTAL_HINT
    TOTAL_HINT = total
    # 一个场景只走 3 个相邻情绪阶段，不再从日常一路演到生离死别；
    # 整章 / 整条路线的 arc 决定这一幕站在故事的哪一段。
    a = max(0, min(9, arc))
    stages = [max(0, a - 1), a, min(9, a + 1)]
    line_no = 0
    prefix = prefix or []
    for who, text in prefix[:total]:
        attrs = {}
        if who == "小穗":
            attrs = {"chara": "sui", "pos": "l", "emo": "normal"}
        elif who == "小汐":
            attrs = {"chara": "shio", "pos": "r", "emo": "normal"}
        emit(ch, who, text, force=True, **attrs)
        line_no += 1
    for i in range(line_no, total):
        if i < total * 0.28:
            st = stages[0]
        elif i < total * 0.76:
            st = stages[1]
        else:
            st = stages[2]
        # 每个阶段内部按 10 个说话位置循环；第二轮自动换细节。
        slot = STAGE_SLOTS[i % len(STAGE_SLOTS)]
        idx = line_no
        who, text, attrs, detail, sense, memory = line_for(slot, sc, route, idx, st)
        emit(ch, who, text, detail=detail, sense=sense, memory=memory, **attrs)
        line_no += 1


def build_common():
    chapters = []
    for ci, (cid, title, bgm, scenes) in enumerate(base.COMMON):
        ch = base.new_chapter(cid, title, scenes[0].bg, scenes[0].bgm or bgm)
        for si, sc in enumerate(scenes):
            base.setup(ch, sc.bg, sc.bgm, sc.chars, sc.mood)
            arc = max(0, min(9, round(ci * 9 / 7 + si * 0.12)))
            prefix = None
            if cid == "dlc00" and si == 0:
                prefix = PROLOGUE_FERRY
            elif cid == "dlc00" and si == 1:
                prefix = PROLOGUE_BAKERY
            write_scene(ch, sc, 100, None, cid + "_" + str(si), arc, prefix)
            base.add_choices(ch, ci, si)
        chapters.append(ch)

    cid, title = "dlc08", "DLC 终章 · 白夜之后"
    ch = base.new_chapter(cid, title, base.FINALE_SCENES[0].bg, base.FINALE_SCENES[0].bgm)
    for sc in base.FINALE_SCENES:
        base.setup(ch, sc.bg, sc.bgm, sc.chars, sc.mood)
        write_scene(ch, sc, 125, None, cid, 8)
    base.add(ch, "旁白", "我抬起头。白夜花已经谢了，可海面上还留着一点没有散尽的光。")
    ch["lines"].append({"choice": [
        base.O("握住小穗的手，告诉她你不想再逃", 0, 0),
        base.O("追上小汐，陪她去看下一次日出", 0, 0),
        base.O("把两个人的手交叠在一起，让她们自己选择", 0, 0),
        base.O("一个人离开，把海留给她们", 0, 0),
        base.O("什么都不选，独自承担潮声", 0, 0),
    ]})
    fc = ch["lines"][-1]["choice"]
    fc[0].update({"require": "sui>=55", "gotoLabel": "dlc_route_sui_start"})
    fc[1].update({"require": "shio>=55", "gotoLabel": "dlc_route_shio_start"})
    fc[2].update({"gotoLabel": "dlc_route_yuri_fork_start"})
    fc[3].update({"gotoLabel": "dlc_route_leave_start"})
    fc[4].update({"gotoLabel": "dlc_route_alone_start"})
    hidden = base.O("呼唤她们的名字，许下三个人的约定", 0, 0)
    hidden.update({"require": "flag:hidden_unlocked", "gotoLabel": "dlc_route_true_start"})
    fc.append(hidden)
    chapters.append(ch)
    return chapters


def build_route_fork():
    cid = "dlc_route_yuri_fork"
    act = base.Act("分歧 · 把谁的手握紧", "seaside", "sad", "海边",
                   "潮水退去后，小穗和小汐站在白夜花中间。",
                   "她们都没有先走，像在等我把最后一句台词说完。", "红绳", "临界", "无")
    ch = base.new_chapter(cid, "DLC 双女主线 · 分歧", act.bg, act.bgm)
    base.setup(ch, act.bg, act.bgm, ("sui", "shio"), act.mood)
    write_scene(ch, act, 150, "yuri_good", cid, 8)
    base.add(ch, "旁白", "我退后一步。红绳在她们之间绷紧，又在下一阵风里轻轻松开。")
    ch["lines"].append({"choice": [
        base.O("把她们的手交叠在一起，祝她们幸福", 0, 0),
        base.O("抓住小汐的手，求她留下来", 0, 0),
    ]})
    fc = ch["lines"][-1]["choice"]
    fc[0]["gotoLabel"] = "dlc_route_yuri_good_start"
    fc[1]["gotoLabel"] = "dlc_route_yuri_bad_start"
    return ch


def build_route(route_key):
    data = base.ROUTES[route_key]
    cid = "dlc_route_" + route_key
    ch = base.new_chapter(cid, data["title"], data["acts"][0].bg, data["acts"][0].bgm or data["bgm"])
    for ai, act in enumerate(data["acts"]):
        base.setup(ch, act.bg, act.bgm or data["bgm"], ("sui", "shio"), act.mood)
        write_scene(ch, act, 200, route_key, cid + "_" + str(ai), ai)
        if ai == 4:
            base.add(ch, "旁白", "我忽然发现，所谓结局，不过是某个人先松开了手。")
            ch["lines"].append({"choice": [
                base.O("握紧她们，不让任何一个人先走", 3, 3),
                base.O("松开手，让她们自己决定", -1, -1),
            ]})
    manual = ENDING_LINES.get(route_key) or []
    if manual:
        # 手工结尾替换生成器最后同样长度的收束句，保证每条线都有真正的落点。
        remove_last_text(ch, len(manual))
        write_manual(ch, manual)
    else:
        base.add(ch, "旁白", "白夜花谢了。可有些东西，从谢掉的地方重新长出来。")
    ch["lines"].append({"end": data["ending"]})
    return ch


def build_all():
    chapters = build_common()
    chapters.append(build_route_fork())
    for r in ("sui", "shio", "yuri_good", "yuri_bad", "leave", "alone", "true"):
        chapters.append(build_route(r))
    return chapters


if __name__ == "__main__":
    base.used.clear()
    chapters = build_all()
    total = 0
    for ch in chapters:
        n = sum(1 for l in ch["lines"] if l.get("text"))
        total += n
        print(f"{ch['id']:28s} text={n:5d} choices={sum(1 for l in ch['lines'] if l.get('choice'))}")
        with open(os.path.join(OUT, ch["id"] + ".json"), "w", encoding="utf-8") as f:
            json.dump(ch, f, ensure_ascii=False, indent=1)
    print("DLC text total =", total)
    base.DLC_CHAPTERS = chapters
    print("endings total =", base.write_endings())
    print("index =", ",".join(base.write_index()))
