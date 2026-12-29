# -*- coding: utf-8 -*-
"""《月影缘结》DLC v3 剧本生成器：以场景为单位做“情绪阶段 × 场景话题”的分块写作，
让每个场景按 日常→试探→秘密→冲突→靠近→失去预感→告白→抉择→风暴→余韵 推进，
修正 v2 的十行循环、名词拼接与万能尾巴问题。"""
import os, sys, json, random, re

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_dlc as base
from prologue_lines import FERRY as PROLOGUE_FERRY, BAKERY as PROLOGUE_BAKERY
from ending_lines import ALL as ENDING_LINES

OUT = base.OUT
YOU = base.YOU
random.seed(311)

# ---------------------------------------------------------------- 场景细节池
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
    "被雨泡皱的节目单", "写着「别忘了」的便签", "没有关紧的水龙头", "阳台上半干的校服",
    "被猫踩过的稿纸", "门槛上磨出的凹痕", "台风前贴的胶带", "收音机上的天线",
    "被人遗忘的许愿牌", "绑在栏杆上的红绳", "被太阳晒褪色的海报", "手电筒里的最后一格电",
    "蜡烛烧出的凹坑", "墙角堆着的纸箱", "用报纸包着的花", "还没有送出去的信",
    "被谁握热的硬币", "冰箱里剩下的半个柠檬", "洗到发白的毛巾", "窗玻璃上写的字",
    "被海浪推上来的贝壳", "沙滩上的两道脚印", "停在电线上的麻雀", "路灯下打转的飞蛾",
    "被风翻开的书页", "教室里多出来的一把椅子", "黑板角落没擦干净的名字", "讲台上没收走的水杯",
    "走廊尽头亮着的灯", "更衣柜里掉出来的照片", "餐桌上多摆的一副碗筷", "锅里还温着的汤",
    "面包篮里最后一只可颂", "写着「留给你」的纸条", "被雨淋湿的刘海", "粘在脸颊上的一缕头发",
    "发梢滴下来的水", "冻得发红的指尖", "被谁轻轻拉住的袖口", "靠得很近的呼吸",
    "停在半空的手", "被海风吹乱的衣领", "肩头落着的一小片花瓣", "鞋带松开的那一瞬",
    "转身时扬起的裙角", "被灯光拉长的影子", "玻璃上重叠的倒影", "掌心留下的温度",
    "被咬住的下唇", "笑到一半僵住的表情", "别开脸时红掉的耳尖", "偷偷攥紧的衣角",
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
]

# ---------------------------------------------------------------- 情绪阶段（10 行 / 阶段）
STAGES = [
    {  # 0 日常
        "n1": "{detail}就在最显眼的地方。",
        "s1": "「{you}，你看，{topic}又回到这里了。」",
        "h1": "「别说得像它自己会走路。是有人放回来的。」",
        "y1": "「{topic}的事，我们慢慢说。」",
        "n2": "{detail}落在{place}的角落里，像谁匆忙间留下的证据。",
        "i1": "我忽然想起{memory}。那时候我们都以为，这样的日子会一直有。",
        "s2": "「我昨晚梦见同一件事。醒来时，{detail}还在。」",
        "h2": "「梦都是反的。可你每次都要当真。」",
        "v1": "{npcbeat}",
        "n3": "风从门外绕进来，带着{sense}。谁都没有先走。",
    },
    {  # 1 试探
        "n1": "{place}比平时安静。{detail}被谁挪动过，又放回原处。",
        "s1": "「{you}，你有没有觉得，{topic}最近不太对劲？」",
        "h1": "「她不是不对劲。她只是终于装不下去了。」",
        "y1": "「你们两个，能不能先把话说完？」",
        "n2": "我看见{detail}底下压着一张折过的纸。",
        "i1": "想起{memory}，我会不会说得更早一点。",
        "s2": "「我不是在担心这些。我是在担心你。」",
        "h2": "「担心有什么用。海又不会听。」",
        "v1": "{npcbeat}",
        "n3": "{detail}在风里动了一下。{place}里没有人接话。",
    },
    {  # 2 秘密
        "n1": "我在{place}最里面找到了{detail}。它不该出现在这里。",
        "s1": "「{you}，{topic}的事，你早就知道了吧？」",
        "h1": "「别念出来。念出来就会变成真的。」",
        "y1": "「那就让它变成真的。至少我们知道了。」",
        "n2": "{detail}上有一道新的折痕，像被人反复打开又合上。",
        "i1": "原来这件事，和{memory}里的不一样。",
        "s2": "「所以{topic}，从一开始就不是意外？」",
        "h2": "「岛上没有意外。只有没人愿意说的事。」",
        "v1": "{npcbeat}",
        "n3": "光线从{place}的窗格间移过去。{detail}一半亮，一半暗。",
    },
    {  # 3 冲突
        "n1": "争吵是从{detail}开始的。很小的一件事，却像把整间{place}掀翻。",
        "s1": "「你能不能不要每次都替别人决定？」",
        "h1": "「那你呢？你每次决定的时候，问过谁？」",
        "y1": "「都停下。{topic}不是你们任何一个人的。」",
        "n2": "{detail}被碰倒在地上，滚到桌脚边。",
        "i1": "我想起{memory}。那时候我们连吵架都不会。",
        "s2": "「我不是想赢。我只是不想再失去。」",
        "h2": "「失去？你连拥有过都不肯承认。」",
        "v1": "{npcbeat}",
        "n3": "{detail}安静地躺在地上。谁都没有去捡。",
    },
    {  # 4 靠近
        "n1": "雨把{place}关了起来。{detail}就在我们之间，很近。",
        "s1": "「{you}，你站那么远做什么？」",
        "h1": "「她怕靠太近，就舍不得走了。」",
        "y1": "「我没有要走。至少今晚没有。」",
        "n2": "我看见{detail}上沾了一点水，像谁没有擦干的眼泪。",
        "i1": "如果时间能停在{memory}那样的傍晚，我也许就足够了。",
        "s2": "「你手很冷。和海水一样。」",
        "h2": "「那你就握久一点。握到暖为止。」",
        "v1": "{npcbeat}",
        "n3": "{detail}在我们之间轻轻晃。谁都没有先松开手。",
    },
    {  # 5 失去的预感
        "n1": "{place}的灯忽然暗了一格。{detail}在阴影里看不清了。",
        "s1": "「{you}，如果有一天我忘了{theme}，你会提醒我吗？」",
        "h1": "「别问这种问题。问了就会成真。」",
        "y1": "「不会。我不会让你忘。」",
        "n2": "{detail}上落着一层很薄的水汽，像一场没有下完的雨。",
        "i1": "我忽然很怕，{memory}会变成只有我一个人记得的事。",
        "s2": "「我不是在害怕离开。我是害怕留下的人太难过。」",
        "h2": "「那就一起难过。总比一个人好。」",
        "v1": "{npcbeat}",
        "n3": "潮声从很远的地方压过来。{detail}跟着震了一下。",
    },
    {  # 6 告白
        "n1": "{place}里只剩下{detail}和两个人的呼吸。",
        "s1": "「{you}，我喜欢你。不是今天才开始的。」",
        "h1": "「你终于说出来了。我还以为你要带到下辈子。」",
        "y1": "「我听见了。我会记住，记得很清楚。」",
        "n2": "{detail}被谁握在手里，握得发皱。",
        "i1": "原来我一直在等这一句话。",
        "s2": "「我不需要你现在回答。我只是不想再瞒着。」",
        "h2": "「她不需要回答。她只要别逃走。」",
        "v1": "{npcbeat}",
        "n3": "风停了一拍。{detail}在灯下亮得几乎透明。",
    },
    {  # 7 抉择
        "n1": "{place}外面传来潮声。{detail}被放在我们三个人中间。",
        "s1": "「选吧。{theme}，还是我们。」",
        "h1": "「别逼她。她已经够难受了。」",
        "y1": "「我不想选。可我知道，不选也是一种选择。」",
        "n2": "{detail}上倒映着三张脸，谁都不像自己。",
        "i1": "我想从{memory}里找出一个答案，哪怕要用最珍贵的东西去换。",
        "s2": "「不管你怎么选，我都不会怪你。」",
        "h2": "「我会。我会怪你，也会等你。」",
        "v1": "{npcbeat}",
        "n3": "{detail}被推回桌子中央，像一颗没有落下的棋子。",
    },
    {  # 8 风暴 / 告别
        "n1": "台风把{place}吹得东倒西歪。{detail}是唯一没有动的东西。",
        "s1": "「抓住我。别松手。」",
        "h1": "「你才是。别又一个人往前冲。」",
        "y1": "「这次不会。我保证。」",
        "n2": "雨水打在{detail}上，发出很小的声音。",
        "i1": "我想起{memory}。那时候我以为我们会一直这样。",
        "s2": "「如果过不去，你要记得我在这里。」",
        "h2": "「我不要记得地方。我要记得你。」",
        "v1": "{npcbeat}",
        "n3": "浪声盖过了一切。{detail}在黑暗里闪了一下，又灭了。",
    },
    {  # 9 余韵
        "n1": "天亮的时候，{place}安静得像什么都没发生。{detail}还在原处。",
        "s1": "「{you}，我们以后还会来这里吗？」",
        "h1": "「会。只要你还愿意来。」",
        "y1": "「我会来。带着{prop}来。」",
        "n2": "{detail}上留着一道新的痕迹，像谁刚刚来过。",
        "i1": "我知道，{memory}那样的日子已经回不去了。可我还是想再站一会儿。",
        "s2": "「有些话，等下一次再说吧。」",
        "h2": "「下一次。你说的。」",
        "v1": "{npcbeat}",
        "n3": "{detail}被晨光照亮。{place}之外，海还在响。",
    },
]

# 第二轮（同一场景超过 10 块时）使用的替代表达，避免同一场景内句子重复。
ALT = {
    0: {"s1": "「{you}，{topic}又在这里。像它从来没走过。」", "h1": "「东西不会自己回来。是有人舍不得。」",
        "y1": "「那就别装作没看见。」", "s2": "「我梦见你在{place}门口等我。醒得比闹钟早。」", "h2": "「梦是反的。你今天还是迟到了。」",
        "n3": "{sense}从门外漫进来。{place}里安静了一瞬。", "i1": "我忽然想起{memory}。那时候我们谁都没想过会分开。"},
    1: {"s1": "「{you}，你觉不觉得，{topic}在躲着我们？」", "h1": "「不是它躲。是有人不敢看。」",
        "y1": "「我没有不敢看。」", "s2": "「我担心的不是{topic}。是你又一个人扛。」", "h2": "「扛不动的时候，你会说吗？」"},
    2: {"s1": "「{you}，关于{topic}，你是不是有话没说？」", "h1": "「说出来就收不回去了。」",
        "y1": "「那就别收回去。」", "s2": "「所以{topic}的事，从一开始就有人在瞒？」", "h2": "「不是瞒。是怕你知道了会走。」"},
    3: {"s1": "「你每次都这样，什么都不说就替我们决定。」", "h1": "「你也一样。你只是说得比我好听。」",
        "y1": "「够了。{topic}不该变成吵架的理由。」", "s2": "「我不是要赢。我是怕再一次来不及。」", "h2": "「来不及也比不说好。」"},
    4: {"s1": "「你站那么远，是怕我听见你心跳吗？」", "h1": "「她怕。她一直都怕。」",
        "y1": "「今晚不走。明天再说。」", "s2": "「你的手很凉。我替你捂一会儿。」", "h2": "「别捂太久。我会当真。」"},
    5: {"s1": "「如果有一天我忘了{topic}，你还会来找我吗？」", "h1": "「别问。问了我就得回答。」",
        "y1": "「会。就算你忘了，我也会来。」", "s2": "「我不怕走。我怕留下的人一直等。」", "h2": "「那就让我等。至少我还在。」"},
    6: {"s1": "「我喜欢你。这句话我练了很久，还是说得很笨。」", "h1": "「不笨。比台词好听。」",
        "y1": "「我记住了。一个字都不会忘。」", "s2": "「你不用现在回答。你只要别假装没听见。」", "h2": "「她听见了。她只是不敢点头。」"},
    7: {"s1": "「{topic}，还是我们。你选一个。」", "h1": "「别逼她。她已经站在悬崖边了。」",
        "y1": "「我不选。可我知道，不选也会伤人。」", "s2": "「你选谁，我都不怪你。」", "h2": "「我会怪你。可我也会等你回来。」"},
    8: {"s1": "「别松手。这一次别松。」", "h1": "「你先松开看看。我不会走。」",
        "y1": "「谁都不许走。」", "s2": "「如果过不去，你要记得回家的路。」", "h2": "「路我会记。你我更会记。」"},
    9: {"s1": "「以后还会回来吗？回到{place}。」", "h1": "「会。只要这里还有人等。」",
        "y1": "「我会来。带着{prop}，也带着我们三个人的份。」", "s2": "「下一次，我们把没说出口的都说完。」", "h2": "「说好了。下一次。」"},
}

ALT2 = {
    0: {"s1": "「{you}，{topic}怎么又摆在这儿了？」", "h1": "「不是摆。是有人特意放回来的。」",
        "y1": "「那就当没看见，先把手上的事做完。」", "s2": "「昨晚的梦太真了，醒来还以为{topic}会说话。」", "h2": "「梦话少信。信一次，就得多想三天。」",
        "n3": "窗外的风换了方向，带着{sense}。", "i1": "我又想起{memory}。有些日子过去之后，才知道它有多重。"},
    1: {"s1": "「{you}，{topic}这两天是不是有点不对劲？」", "h1": "「东西没问题。是人心里有鬼。」",
        "y1": "「有鬼也得先把饭吃完。」", "s2": "「我不怕{topic}出事，我怕你又不吭声。」", "h2": "「吭声有什么用。你又不会听。」"},
    2: {"s1": "「{you}，{topic}的事，你打算瞒到什么时候？」", "h1": "「瞒到你不再追问为止。」",
        "y1": "「那我现在就问，一次问清楚。」", "s2": "「所以{topic}不是意外，是有人安排好的？」", "h2": "「岛上的人情，比台风还难躲。」"},
    3: {"s1": "「你每次都替我们决定，问过我们吗？」", "h1": "「你决定的时候，也没问过谁。」",
        "y1": "「别把{topic}当成吵架的借口。」", "s2": "「我不想赢。我只是不想再站在门外。」", "h2": "「门外冷。可你从来不肯敲门。」"},
    4: {"s1": "「你站那么远，怕我听见你心跳？」", "h1": "「她怕的不是你听见，是她自己听见。」",
        "y1": "「那就都别走。今晚谁也别走。」", "s2": "「你的手凉，放我口袋里吧。」", "h2": "「放久了，我会不想拿出来。」"},
    5: {"s1": "「如果有一天我把{topic}忘了，你还会来吗？」", "h1": "「别拿这种话试我。」",
        "y1": "「会来。忘了也来。」", "s2": "「我不怕走，我怕你一个人守着这里。」", "h2": "「守就守。反正我也没别的地方去。」"},
    6: {"s1": "「我喜欢你。说出口比排练一百遍还难。」", "h1": "「难才要说。容易的话都不值钱。」",
        "y1": "「我听见了，我不会当没听见。」", "s2": "「你不用回答，你只要别躲。」", "h2": "「她没躲。她只是手在抖。」"},
    7: {"s1": "「{theme}，还是我们。你给个准话。」", "h1": "「别把她逼到墙角。」",
        "y1": "「我不选。可我知道不选也会伤人。」", "s2": "「你选谁，我都不恨你。」", "h2": "「我会恨。可我更怕你不见了。」"},
    8: {"s1": "「抓紧我。这次别松。」", "h1": "「你先松手看看，我走不走。」",
        "y1": "「谁都不许走。听见没有。」", "s2": "「要是过不去，你得记得回家的路。」", "h2": "「路我记。你我也记。」"},
    9: {"s1": "「以后还回{place}吗？」", "h1": "「回。只要这里还有人。」",
        "y1": "「我会来。带上{prop}，也带上她们那一份。」", "s2": "「下一次，把没说完的都说完。」", "h2": "「说定了。下一次。」"},
}

SLOTS = ["n1", "s1", "h1", "y1", "n2", "i1", "s2", "h2", "v1", "n3"]

TOPIC_POOL = [
    "红绳", "白夜花", "旧日记", "那盏灯", "海洞", "神社的铃", "面包篮", "围裙", "钥匙", "旧船票",
    "灯塔", "码头", "旧舞台", "剧本", "校服", "围巾", "汽水罐", "贝壳", "便签", "照片",
    "收音机", "蜡烛", "纸箱", "雨伞", "许愿牌", "车票", "手电筒", "毛毯", "烤盘", "窗台上的花",
]

THEMES = ["约定", "记忆", "名字", "明天", "离开", "留下", "这座岛", "我们三个人"]

LEADS = [
    "这一刻，我必须做点什么。所有人都在等我开口。",
    "话到了嘴边，又被我咽回去。可时间不等人。",
    "风从门缝里挤进来。我知道，再沉默下去就来不及了。",
    "她看着我，像在等一个答案。我不能再装作没听见。",
    "潮声停了一拍。该说的话，总要有人说出来。",
    "我攥紧手里的东西，掌心全是汗。该选了。",
    "没有人催我。可这份安静比催促更难熬。",
    "路灯把三个人的影子拉得很长。我抬起头。",
    "这一次，我不想再让别人替我做决定。",
    "我深吸一口气。海风很咸，像眼泪的味道。",
]


def clean(s):
    return base.txt(s)


def npc_lines(sc):
    npc = getattr(sc, "npc", "无")
    raw = getattr(sc, "npc_line", "")
    if not npc or npc == "无" or not raw:
        return []
    raw = raw.strip()
    if raw.startswith("「") and raw.endswith("」"):
        raw = raw[1:-1]
    parts = [p.strip() for p in re.split(r"(?<=。)", raw) if p.strip()]
    return ["「" + p.rstrip("。") + "。」" for p in parts] or ["「" + raw + "」"]


def pick_topics(sc, route, count):
    mood_map = {
        "温暖": ["烤盘", "面包篮", "围裙", "窗台上的花"],
        "冷清": ["那盏灯", "雨伞", "旧船票", "毛毯"],
        "不安": ["旧日记", "手电筒", "纸箱", "车票"],
        "神秘": ["旧日记", "神社的铃", "白夜花", "照片"],
        "暧昧": ["红绳", "围巾", "贝壳", "汽水罐"],
        "温柔": ["面包篮", "毛毯", "窗台上的花", "许愿牌"],
        "悲伤": ["照片", "旧船票", "围巾", "便签"],
        "压迫": ["手电筒", "收音机", "蜡烛", "钥匙"],
    }
    pool = [sc.prop] + mood_map.get(sc.mood, []) + TOPIC_POOL
    if route:
        pool = base.ROUTE_WORDS.get(route, []) + pool
    out = []
    for cand in pool:
        if cand and cand not in out:
            out.append(cand)
        if len(out) >= count:
            break
    while len(out) < count:
        cand = TOPIC_POOL[len(out) % len(TOPIC_POOL)]
        if cand not in out:
            out.append(cand)
        else:
            out.append(cand + "那件事")
    return out[:count]


def stage_for(block, blocks, arc=0):
    if blocks <= 1:
        return min(9, arc)
    s0, s1, s2 = max(0, arc - 1), min(9, arc), min(9, arc + 1)
    a = max(1, int(round(blocks * 0.3)))
    b_end = max(a + 1, int(round(blocks * 0.7)))
    if block < a:
        return s0
    if block < b_end:
        return s1
    return s2


ACTIONS_HER = [
    "她把头发别到耳后。", "她往我这边挪了半步。", "她低头笑了一下。", "她把杯子转了半圈。",
    "她用手指敲了敲桌面。", "她抬眼看了我一下。", "她捏了捏自己的袖口。", "她把话停在一半。",
    "她别开脸，又转回来。", "她把裙角理顺。",
]
ACTIONS_ME = [
    "我把手从口袋里拿出来。", "我听见自己吸了一口气。", "我挪开视线，又移回去。",
    "我攥紧了手里的东西。", "我往前半步，又停住。", "我低头看了一眼桌面。",
]
LOCAL = set()
ACT_I = [0]


def emit(ch, who, text, force=False, **kw):
    text = clean(text)
    if not text:
        return
    if (not force) and text in LOCAL:
        if text.startswith("「"):
            acts = ACTIONS_ME if who == YOU else ACTIONS_HER
            act = acts[ACT_I[0] % len(acts)]
            ACT_I[0] += 1
            cand = act + text
            if cand not in LOCAL:
                text = cand
        if text in LOCAL:
            for k in range(len(TAILS)):
                cand = text + ("" if text.endswith("。") else " ") + TAILS[(ACT_I[0] + k) % len(TAILS)]
                if cand not in LOCAL:
                    text = cand
                    break
    LOCAL.add(text)
    base.used.add(text)
    d = {"who": who, "text": text}
    d.update({k: v for k, v in kw.items() if v not in (None, "")})
    ch["lines"].append(d)


def line_attrs(slot, sc):
    if slot in ("s1", "s2"):
        return {"chara": "sui", "pos": "l", "emo": base.emo(sc.mood)}
    if slot in ("h1", "h2"):
        return {"chara": "shio", "pos": "r", "emo": base.emo(sc.mood)}
    return {}


def speaker(slot, sc):
    if slot in ("s1", "s2"):
        return "小穗"
    if slot in ("h1", "h2"):
        return "小汐"
    if slot in ("y1", "i1"):
        return YOU
    return "旁白"


def write_scene(ch, sc, total, route=None, arc=0, prefix=None, seen_scene=0, intro=True, scene_no=0, reset=False):
    if reset:
        LOCAL.clear()
    prefix = prefix or []
    for who, text in prefix[:total]:
        emit(ch, who, text, force=True, **line_attrs("s1" if who == "小穗" else "h1", sc))
    n = min(total, len(prefix)) if prefix else 0

    # 场景锚点：用人工分镜里的事件 / 天气 / 秘密 / NPC 台词落地，保证每个场景各有其事。
    anchors = [
        ("旁白", sc.event),
        ("旁白", "{0}，{1}。{2}。".format(getattr(sc, "time", "那天"), sc.place, getattr(sc, "weather", "风从海面吹过来"))),
        ("旁白", sc.secret),
    ]
    npc = getattr(sc, "npc", "无")
    npcl = npc_lines(sc)
    if not intro:
        anchors = []
    for who, text in anchors:
        if n >= total: break
        emit(ch, who, text, force=True)
        n += 1

    remain = total - n
    if remain <= 0: return
    blocks = max(1, int(round(remain / 10.0)))
    topics = pick_topics(sc, route, blocks)
    themes = THEMES
    stage_use = {}
    idx = 0
    for b in range(blocks):
        stage_i = stage_for(b, blocks, arc)
        stage = STAGES[stage_i]
        used_n = stage_use.get(stage_i, 0)
        stage_use[stage_i] = used_n + 1
        pick = (scene_no + used_n) % 3
        variant = ("base", "alt", "alt2")[pick]
        left = remain - idx
        if left <= 0: break
        count = 10 if left >= 10 else left
        topic = topics[b % len(topics)]
        for s in range(count):
            slot = SLOTS[s]
            detail = DETAILS[(seen_scene * 13 + b * 5 + s * 3) % len(DETAILS)]
            sense = SENSES[(seen_scene * 7 + b * 3 + s) % len(SENSES)]
            memory = MEMORIES[(seen_scene * 11 + b + s * 2) % len(MEMORIES)]
            theme = themes[(seen_scene + b) % len(themes)]
            who = speaker(slot, sc)
            if slot == "v1":
                # NPC 台词按句轮换，用完就交给旁白，避免同一句在每个段落重复。
                if npcl and b < len(npcl):
                    emit(ch, npc, npcl[b], **line_attrs(slot, sc))
                else:
                    emit(ch, "旁白", "（没有人说话。{0}里只剩呼吸声。）".format(sc.place), **line_attrs(slot, sc))
                idx += 1
                continue
            tpl = stage[slot]
            if variant == "alt" and slot in ALT.get(stage_i, {}):
                tpl = ALT[stage_i][slot]
            elif variant == "alt2" and slot in ALT2.get(stage_i, {}):
                tpl = ALT2[stage_i][slot]
            ctx = dict(you=YOU, place=sc.place, time=getattr(sc, "time", "那天"),
                       weather=getattr(sc, "weather", "风从海面吹过来"),
                       event=sc.event, secret=sc.secret, prop=sc.prop, topic=topic,
                       theme=theme, detail=detail, sense=sense, memory=memory,
                       npc=npc, npcline=base.strip_quotes(getattr(sc, "npc_line", "")),
                       mood=sc.mood)
            try:
                text = tpl.format(**ctx)
            except Exception:
                text = tpl
            emit(ch, who, text, **line_attrs(slot, sc))
            idx += 1


def add_choices(ch, cid, idx, lead_counter):
    items = base.CHOICES.get(cid, [])
    for scene_idx, options in items:
        if scene_idx != idx:
            continue
        lead = LEADS[lead_counter[0] % len(LEADS)]
        lead_counter[0] += 1
        emit(ch, "旁白", lead, force=True)
        ch["lines"].append({"choice": options})


def build_common():
    chapters = []
    lead_counter = [0]
    seen = 0
    for ci, (cid, title, bgm, scenes) in enumerate(base.COMMON):
        ch = base.new_chapter(cid, title, scenes[0].bg, scenes[0].bgm or bgm)
        for si, sc in enumerate(scenes):
            base.setup(ch, sc.bg, sc.bgm, sc.chars, sc.mood)
            arc = max(0, min(9, round(ci * 8 / 7) + si // 4))
            prefix = None
            if cid == "dlc00" and si == 0:
                prefix = PROLOGUE_FERRY
            elif cid == "dlc00" and si == 1:
                prefix = PROLOGUE_BAKERY
            write_scene(ch, sc, 100, None, arc, prefix, seen, True, si, reset=(si == 0))
            seen += 1
            add_choices(ch, ci, si, lead_counter)
        chapters.append(ch)

    cid, title = "dlc08", "DLC 终章 · 白夜之后"
    ch = base.new_chapter(cid, title, base.FINALE_SCENES[0].bg, base.FINALE_SCENES[0].bgm)
    for sc in base.FINALE_SCENES:
        base.setup(ch, sc.bg, sc.bgm, sc.chars, sc.mood)
        write_scene(ch, sc, 125, None, 8, None, seen)
        seen += 1
    emit(ch, "旁白", "我抬起头。白夜花已经谢了，可海面上还留着一点没有散尽的光。", force=True)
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
    write_scene(ch, act, 100, "yuri_good", 7, None, 100, True, 0, reset=True)
    write_scene(ch, act, 60, "yuri_good", 8, None, 101, True, 3)
    emit(ch, "旁白", "我退后一步。红绳在她们之间绷紧，又在下一阵风里轻轻松开。", force=True)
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
    lead_counter = [5]
    for ai, act in enumerate(data["acts"]):
        base.setup(ch, act.bg, act.bgm or data["bgm"], ("sui", "shio"), act.mood)
        write_scene(ch, act, 100, route_key, ai, None, 110 + ai + hash(route_key) % 7, True, ai * 2, reset=(ai == 0))
        base.setup(ch, act.bg, act.bgm or data["bgm"], ("sui", "shio"), act.mood)
        write_scene(ch, act, 100, route_key, min(9, ai + 1), None, 120 + ai + hash(route_key) % 7, intro=False, scene_no=ai * 2 + 1)
        if ai == 4:
            emit(ch, "旁白", LEADS[lead_counter[0] % len(LEADS)], force=True)
            lead_counter[0] += 1
            ch["lines"].append({"choice": [
                base.O("握紧她们，不让任何一个人先走", 3, 3),
                base.O("松开手，让她们自己决定", -1, -1),
            ]})
    manual = ENDING_LINES.get(route_key) or []
    if manual:
        # 手工结尾替换生成器最后同样长度的收束句
        removed = 0
        while ch["lines"] and removed < len(manual):
            line = ch["lines"][-1]
            if line.get("text"):
                ch["lines"].pop()
                removed += 1
            else:
                ch["lines"].pop()
        for who, text in manual:
            emit(ch, who, text, force=True, **line_attrs("s1" if who == "小穗" else "h1", data["acts"][-1]))
    else:
        emit(ch, "旁白", "白夜花谢了。可有些东西，从谢掉的地方重新长出来。", force=True)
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
        print("{0:28s} text={1:5d} choices={2}".format(
            ch["id"], n, sum(1 for l in ch["lines"] if l.get("choice"))))
        with open(os.path.join(OUT, ch["id"] + ".json"), "w", encoding="utf-8") as f:
            json.dump(ch, f, ensure_ascii=False, indent=1)
    print("total", total)












