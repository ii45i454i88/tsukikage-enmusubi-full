// v1.9：自动生成 —— 来源为《提瓦特神之嘴》(BV1eJyyzVEWo) 公开页面中的 122 个角色音色元数据。
// 仅保存 id/名称/元素/参考文本等元数据；音色特征(.bin) 与模型权重不随游戏打包，网页版按需拉取后缓存在浏览器中。
using System;
using System.Collections.Generic;

namespace JiaoMeiMei.Core
{
    public class CosyVoiceRole
    {
        public string Id;
        public string DisplayName;
        public string Element;
        public string ElementLabel;
        public string Badge;
        public string PromptText;
        public string SourcePath;
    }

    public static class CosyVoiceCatalog
    {
        public const string DefaultRoleId = "dendro_077";
        public const string ModelId = "cosyvoice3-0.5b-zh-dit-q8-v1";
        public const string ModelBaseUrl = "https://modelscope.cn/models/HZYgrandma/cosyvoice3-0.5b-zh-v1/resolve/master/";
        public const string ToyAssetBase = "/api/toy/";
        public const int ModelTotalBytes = 1182485223;
        public static readonly string[] ElementOrder = { "pyro", "hydro", "anemo", "electro", "dendro", "cryo", "geo", "other" };
        public static readonly string[] ElementLabels = { "火", "水", "风", "雷", "草", "冰", "岩", "其他" };
        public static readonly string[] EmotionIds = { "happy", "neutral", "sad" };
        public static readonly string[] EmotionLabels = { "开心", "自然", "悲伤" };
        public static readonly string[] EmotionInstructs = { "用开心、轻快的语气来表达。", "", "用悲伤、低沉失落的语气来表达。" };

        public static readonly CosyVoiceRole[] Roles = new CosyVoiceRole[]
        {
            new CosyVoiceRole { Id = "aether", DisplayName = "空", Element = "other", ElementLabel = "其他", Badge = "空", PromptText = "梅洛彼得堡的胎海喷发、枫丹人可以溶解于胎海水的事实，已经大大提高了预言成真的可能。", SourcePath = "./voices/roles/aether.bin?v=c27eb2f4" },
            new CosyVoiceRole { Id = "lumine", DisplayName = "荧", Element = "other", ElementLabel = "其他", Badge = "荧", PromptText = "这之间…好像构不成什么有效的联想。", SourcePath = "./voices/roles/lumine.bin?v=d7f5e870" },
            new CosyVoiceRole { Id = "paimon", DisplayName = "派蒙", Element = "other", ElementLabel = "其他", Badge = "派", PromptText = "好了，既然已经许过愿了，那我们就在这里等仪式开始吧。", SourcePath = "./voices/roles/paimon.bin?v=cb8041c5" },
            new CosyVoiceRole { Id = "cryo_001", DisplayName = "七七", Element = "cryo", ElementLabel = "冰", Badge = "七", PromptText = "「椰羊」，是传说中的，半仙之兽。", SourcePath = "./voices/roles/cryo_001.bin?v=5c44fa15" },
            new CosyVoiceRole { Id = "cryo_002", DisplayName = "丝柯克", Element = "cryo", ElementLabel = "冰", Badge = "丝", PromptText = "我不过是闭关修炼了一阵没想到徒弟就和师傅的宠物打起来了", SourcePath = "./voices/roles/cryo_002.bin?v=d0d2f734" },
            new CosyVoiceRole { Id = "electro_003", DisplayName = "丽莎", Element = "electro", ElementLabel = "雷", Badge = "丽", PromptText = "找莎拉小姐聊聊还书的事吧。", SourcePath = "./voices/roles/electro_003.bin?v=6c549cd7" },
            new CosyVoiceRole { Id = "electro_004", DisplayName = "久岐忍", Element = "electro", ElementLabel = "雷", Badge = "久", PromptText = "被对方三回合拿下可不叫有来有回。", SourcePath = "./voices/roles/electro_004.bin?v=22e51f69" },
            new CosyVoiceRole { Id = "electro_117", DisplayName = "九条裟罗", Element = "electro", ElementLabel = "雷", Badge = "九", PromptText = "只有保持心、弓、箭三位一体，才能命中正鹄。", SourcePath = "./voices/roles/electro_117.bin?v=17c29b9d" },
            new CosyVoiceRole { Id = "geo_005", DisplayName = "云堇", Element = "geo", ElementLabel = "岩", Badge = "云", PromptText = "但只从一场演出，就能瞧出这许多细节的客人，却实在不多见。", SourcePath = "./voices/roles/geo_005.bin?v=ef83c17e" },
            new CosyVoiceRole { Id = "geo_006", DisplayName = "五郎", Element = "geo", ElementLabel = "岩", Badge = "五", PromptText = "战争结束后，珊瑚宫大人精简军队，许多兄弟被调去做别的事情。", SourcePath = "./voices/roles/geo_006.bin?v=2155ade2" },
            new CosyVoiceRole { Id = "electro_007", DisplayName = "伊安珊", Element = "electro", ElementLabel = "雷", Badge = "伊", PromptText = "不过蘑菇吗？还不错呢，很有生命力，我喜欢。", SourcePath = "./voices/roles/electro_007.bin?v=fe54650a" },
            new CosyVoiceRole { Id = "anemo_008", DisplayName = "伊法", Element = "anemo", ElementLabel = "风", Badge = "伊", PromptText = "看到卡库库没有和你们一起出现我已经做好心理准备了", SourcePath = "./voices/roles/anemo_008.bin?v=dfaa1e69" },
            new CosyVoiceRole { Id = "electro_009", DisplayName = "伊涅芙", Element = "electro", ElementLabel = "雷", Badge = "伊", PromptText = "之前为了防止在外清理时丢失，我将密码桶留在了花羽会里，请跟我一起去查看。", SourcePath = "./voices/roles/electro_009.bin?v=cebe8cf4" },
            new CosyVoiceRole { Id = "cryo_010", DisplayName = "优菈", Element = "cryo", ElementLabel = "冰", Badge = "优", PromptText = "因为肉很好吃，吃多了有点胀肚，还影响了喝酒的兴致…", SourcePath = "./voices/roles/cryo_010.bin?v=abfa9f6b" },
            new CosyVoiceRole { Id = "electro_011", DisplayName = "克洛琳德", Element = "electro", ElementLabel = "雷", Badge = "克", PromptText = "很遗憾，我不能说。", SourcePath = "./voices/roles/electro_011.bin?v=b3673a15" },
            new CosyVoiceRole { Id = "electro_012", DisplayName = "八重神子", Element = "electro", ElementLabel = "雷", Badge = "八", PromptText = "你们的宗派，叫做「明镜止水流」，对吧？", SourcePath = "./voices/roles/electro_012.bin?v=11bf6dcb" },
            new CosyVoiceRole { Id = "geo_013", DisplayName = "凝光", Element = "geo", ElementLabel = "岩", Badge = "凝", PromptText = "璃月有句老话，叫「此地无银三百两」。", SourcePath = "./voices/roles/geo_013.bin?v=77e03e81" },
            new CosyVoiceRole { Id = "cryo_014", DisplayName = "凯亚", Element = "cryo", ElementLabel = "冰", Badge = "凯", PromptText = "虽然「四风守护」已经不再有人祭祀，但古老的风不会消散…", SourcePath = "./voices/roles/cryo_014.bin?v=16c15e76" },
            new CosyVoiceRole { Id = "electro_015", DisplayName = "刻晴", Element = "electro", ElementLabel = "雷", Badge = "刻", PromptText = "二贤其一，名为瓠真人，擅使葫芦，其二名为鉴真人，擅使铜镜。", SourcePath = "./voices/roles/electro_015.bin?v=050a7ab6" },
            new CosyVoiceRole { Id = "electro_016", DisplayName = "北斗", Element = "electro", ElementLabel = "雷", Badge = "北", PromptText = "那以前我只知道，自己的名字是天上的星星。", SourcePath = "./voices/roles/electro_016.bin?v=033b42cf" },
            new CosyVoiceRole { Id = "geo_017", DisplayName = "千织", Element = "geo", ElementLabel = "岩", Badge = "千", PromptText = "店里的衣服上，其实也有许多现成的饰品可供使用。", SourcePath = "./voices/roles/geo_017.bin?v=25e45b30" },
            new CosyVoiceRole { Id = "dendro_018", DisplayName = "卡维", Element = "dendro", ElementLabel = "草", Badge = "卡", PromptText = "而想要解决安全问题，就得完整、系统地学习建筑结构学。", SourcePath = "./voices/roles/dendro_018.bin?v=c91f9ab1" },
            new CosyVoiceRole { Id = "geo_019", DisplayName = "卡齐娜", Element = "geo", ElementLabel = "岩", Badge = "卡", PromptText = "嘿嘿，太谢谢你们了，能帮到阿尤的忙。", SourcePath = "./voices/roles/geo_019.bin?v=d0f621a3" },
            new CosyVoiceRole { Id = "pyro_020", DisplayName = "可莉", Element = "pyro", ElementLabel = "火", Badge = "可", PromptText = "谢谢你总是陪我一起收集研究用的材料！如果你想学习炸弹的制作方法，我也可以来教你哦。", SourcePath = "./voices/roles/pyro_020.bin?v=16132ba9" },
            new CosyVoiceRole { Id = "geo_021", DisplayName = "叶洛亚", Element = "geo", ElementLabel = "岩", Badge = "叶", PromptText = "嗯我是按照给值灯师们准备晚餐的分量做的对三个人来说可能确实有点多了", SourcePath = "./voices/roles/geo_021.bin?v=974a1e4f" },
            new CosyVoiceRole { Id = "hydro_022", DisplayName = "哥伦比娅", Element = "hydro", ElementLabel = "水", Badge = "哥", PromptText = "（动物头饰…总听菈乌玛说头上的角冠很重…到底是什么感觉呢？）", SourcePath = "./voices/roles/hydro_022.bin?v=fe4b63c3" },
            new CosyVoiceRole { Id = "pyro_023", DisplayName = "嘉明", Element = "pyro", ElementLabel = "火", Badge = "嘉", PromptText = "但这件事，说到底也是我和我老爸日积月累的矛盾。", SourcePath = "./voices/roles/pyro_023.bin?v=a4c7397b" },
            new CosyVoiceRole { Id = "hydro_024", DisplayName = "坎蒂丝", Element = "hydro", ElementLabel = "水", Badge = "坎", PromptText = "赤王作为沙漠之神，用黄沙与赤岩建造了被称为「阿赫塔蒙」的王都。", SourcePath = "./voices/roles/hydro_024.bin?v=d864c1f8" },
            new CosyVoiceRole { Id = "cryo_025", DisplayName = "埃洛伊", Element = "cryo", ElementLabel = "冰", Badge = "埃", PromptText = "你到底是怎么训练的？或者…是谁教你这些技巧的？", SourcePath = "./voices/roles/cryo_025.bin?v=cf4bd430" },
            new CosyVoiceRole { Id = "dendro_026", DisplayName = "基尼奇", Element = "dendro", ElementLabel = "草", Badge = "基", PromptText = "这种场合不需要它吧，吃得最多，嘴巴最臭。", SourcePath = "./voices/roles/dendro_026.bin?v=5aba2fc0" },
            new CosyVoiceRole { Id = "hydro_027", DisplayName = "塔利雅", Element = "hydro", ElementLabel = "水", Badge = "塔", PromptText = "但目前看来接下来要查明的就只有死者的具体身份和炼金术的实施细节了", SourcePath = "./voices/roles/hydro_027.bin?v=4f3ba160" },
            new CosyVoiceRole { Id = "pyro_028", DisplayName = "夏沃蕾", Element = "pyro", ElementLabel = "火", Badge = "夏", PromptText = "我倒是还带了很多其他罪恶的食品，薯条、炸鸡、洋葱圈…", SourcePath = "./voices/roles/pyro_028.bin?v=206ce9b2" },
            new CosyVoiceRole { Id = "cryo_029", DisplayName = "夏洛蒂", Element = "cryo", ElementLabel = "冰", Badge = "夏", PromptText = "我在附近留影取材的时候，遇见了这位乐平波琳小姐，听说了她的研究和你们的事。", SourcePath = "./voices/roles/cryo_029.bin?v=5f421855" },
            new CosyVoiceRole { Id = "electro_030", DisplayName = "多莉", Element = "electro", ElementLabel = "雷", Badge = "多", PromptText = "那…那个…这道菜的价格是…", SourcePath = "./voices/roles/electro_030.bin?v=5cfe1518" },
            new CosyVoiceRole { Id = "hydro_031", DisplayName = "夜兰", Element = "hydro", ElementLabel = "水", Badge = "夜", PromptText = "我们是知易的朋友，听他说您这里的货好看不贵，就想过来看看。", SourcePath = "./voices/roles/hydro_031.bin?v=a7675f23" },
            new CosyVoiceRole { Id = "dendro_032", DisplayName = "奈芙尔", Element = "dendro", ElementLabel = "草", Badge = "奈", PromptText = "沙漠的故事居然会流传到至冬去真是有意思", SourcePath = "./voices/roles/dendro_032.bin?v=0a970932" },
            new CosyVoiceRole { Id = "cryo_033", DisplayName = "奥黛塔", Element = "cryo", ElementLabel = "冰", Badge = "奥", PromptText = "看样子你好像不认识这东西这是个音乐盒小时候母亲送我的生日礼物", SourcePath = "./voices/roles/cryo_033.bin?v=aff8480a" },
            new CosyVoiceRole { Id = "hydro_034", DisplayName = "妮露", Element = "hydro", ElementLabel = "水", Badge = "妮", PromptText = "赛诺先生和莱依拉小姐各有4点积分，并列第一。往后依次是提纳里、珐露珊、卡维和阿帽选手。", SourcePath = "./voices/roles/hydro_034.bin?v=045bbcb8" },
            new CosyVoiceRole { Id = "geo_035", DisplayName = "娜维娅", Element = "geo", ElementLabel = "岩", Badge = "娜", PromptText = "每个人应该都有对别人来说稀松平常，但自己无论如何都得不到的东西吧。", SourcePath = "./voices/roles/geo_035.bin?v=fe61966c" },
            new CosyVoiceRole { Id = "pyro_036", DisplayName = "安柏", Element = "pyro", ElementLabel = "火", Badge = "安", PromptText = "风暴爆发时又经常有人受伤…所以骑士团要分心防御。", SourcePath = "./voices/roles/pyro_036.bin?v=fec90631" },
            new CosyVoiceRole { Id = "pyro_037", DisplayName = "宵宫", Element = "pyro", ElementLabel = "火", Badge = "宵", PromptText = "嘿嘿，我也感觉和可莉很合拍哦，我们一定能成为好朋友。", SourcePath = "./voices/roles/pyro_037.bin?v=1c19e056" },
            new CosyVoiceRole { Id = "pyro_038", DisplayName = "尼可", Element = "pyro", ElementLabel = "火", Badge = "尼", PromptText = "在你们收到邀请信来到蒙德的时候爱丽丝就趁你们不注意将你们放了进去", SourcePath = "./voices/roles/pyro_038.bin?v=4f41034f" },
            new CosyVoiceRole { Id = "anemo_039", DisplayName = "布伦妮", Element = "anemo", ElementLabel = "风", Badge = "布", PromptText = "刚才的冰霜片片花是种典型的拟态植物魔物不像是魔女派来的魔物", SourcePath = "./voices/roles/anemo_039.bin?v=d88011d1" },
            new CosyVoiceRole { Id = "hydro_040", DisplayName = "希格雯", Element = "hydro", ElementLabel = "水", Badge = "希", PromptText = "嗯…确实会有一些难受的感觉。", SourcePath = "./voices/roles/hydro_040.bin?v=8d907f7a" },
            new CosyVoiceRole { Id = "geo_041", DisplayName = "希诺宁", Element = "geo", ElementLabel = "岩", Badge = "希", PromptText = "我要订正一下，我听出来了那是玩笑，只是因为之前我们都在很认真地讨论制作方式，所以我想用这种方法接她的话。", SourcePath = "./voices/roles/geo_041.bin?v=707505ec" },
            new CosyVoiceRole { Id = "anemo_042", DisplayName = "恰斯卡", Element = "anemo", ElementLabel = "风", Badge = "恰", PromptText = "身为一名调停人，我很清楚用武力无法解决所有矛盾。但很多时候持有武力本身，就是让人愿意听你说话的前提。", SourcePath = "./voices/roles/anemo_042.bin?v=e3ed3aff" },
            new CosyVoiceRole { Id = "pyro_043", DisplayName = "托马", Element = "pyro", ElementLabel = "火", Badge = "托", PromptText = "这把扇子确实不像是家主大人平时会用的…", SourcePath = "./voices/roles/pyro_043.bin?v=032a7b57" },
            new CosyVoiceRole { Id = "dendro_044", DisplayName = "提纳里", Element = "dendro", ElementLabel = "草", Badge = "提", PromptText = "也算是对曾经教令院种种过错的一个微不足道的补偿吧。", SourcePath = "./voices/roles/dendro_044.bin?v=47fbd80e" },
            new CosyVoiceRole { Id = "anemo_045", DisplayName = "早柚", Element = "anemo", ElementLabel = "风", Badge = "早", PromptText = "是我太着急，结果被神惩罚了…", SourcePath = "./voices/roles/anemo_045.bin?v=7d7ff575" },
            new CosyVoiceRole { Id = "pyro_046", DisplayName = "杜林", Element = "pyro", ElementLabel = "火", Badge = "杜", PromptText = "您没有当面向我说过这些话但不知道为什么我一直能感受到您说的期待和爱", SourcePath = "./voices/roles/pyro_046.bin?v=9c20899f" },
            new CosyVoiceRole { Id = "pyro_047", DisplayName = "林尼", Element = "pyro", ElementLabel = "火", Badge = "林", PromptText = "我们想找她问点事。听说她经常来墓园？", SourcePath = "./voices/roles/pyro_047.bin?v=0c64e95a" },
            new CosyVoiceRole { Id = "anemo_048", DisplayName = "枫原万叶", Element = "anemo", ElementLabel = "风", Badge = "枫", PromptText = "「此身恰如秋叶，浮流远山海。」", SourcePath = "./voices/roles/anemo_048.bin?v=ad5271ae" },
            new CosyVoiceRole { Id = "dendro_049", DisplayName = "柯莱", Element = "dendro", ElementLabel = "草", Badge = "柯", PromptText = "提纳里师父吗，他最近刚刚离开了道成林，到禅那园去了。", SourcePath = "./voices/roles/dendro_049.bin?v=ccd3f810" },
            new CosyVoiceRole { Id = "cryo_050", DisplayName = "桑多涅", Element = "cryo", ElementLabel = "冰", Badge = "桑", PromptText = "这话该由我来问你们才对吧我可是负责考核此次清剿任务的执行官", SourcePath = "./voices/roles/cryo_050.bin?v=34e4bbe8" },
            new CosyVoiceRole { Id = "anemo_051", DisplayName = "梦见月瑞希", Element = "anemo", ElementLabel = "风", Badge = "梦", PromptText = "她不愿意帮我倒也情有可原，毕竟我和她算是商业对手。", SourcePath = "./voices/roles/anemo_051.bin?v=3ee16e9e" },
            new CosyVoiceRole { Id = "electro_052", DisplayName = "欧洛伦", Element = "electro", ElementLabel = "雷", Badge = "欧", PromptText = "而且滥用元素力，对于烟谜主的视力也会有影响。", SourcePath = "./voices/roles/electro_052.bin?v=c338c896" },
            new CosyVoiceRole { Id = "hydro_119", DisplayName = "沃雅妮莎", Element = "hydro", ElementLabel = "水", Badge = "沃", PromptText = "早上好，我刚好也开完嗓了，你听见了？嗯，那也正常，毕竟我的歌声很有穿透力嘛。", SourcePath = "./voices/roles/hydro_119.bin?v=97166dea" },
            new CosyVoiceRole { Id = "anemo_053", DisplayName = "法尔伽", Element = "anemo", ElementLabel = "风", Badge = "法", PromptText = "是战还是撤你会怎么选呢最强的北风骑士", SourcePath = "./voices/roles/anemo_053.bin?v=dff034e1" },
            new CosyVoiceRole { Id = "cryo_054", DisplayName = "洛恩", Element = "cryo", ElementLabel = "冰", Badge = "洛", PromptText = "谢谢咯各位，也带我向幕后人员们都问声好。", SourcePath = "./voices/roles/cryo_054.bin?v=34d1dbc1" },
            new CosyVoiceRole { Id = "anemo_055", DisplayName = "流浪者", Element = "anemo", ElementLabel = "风", Badge = "流", PromptText = "…我听说因论派有个叫亚卡巴的学者在研究踏鞴砂事件，就写了几篇文章驳斥他的观点。", SourcePath = "./voices/roles/anemo_055.bin?v=58745287" },
            new CosyVoiceRole { Id = "anemo_056", DisplayName = "温迪", Element = "anemo", ElementLabel = "风", Badge = "温", PromptText = "这不是有很多主意吗？哈哈，让我们先把想法写下来，然后由凯亚….", SourcePath = "./voices/roles/anemo_056.bin?v=49a2eabe" },
            new CosyVoiceRole { Id = "pyro_057", DisplayName = "烟绯", Element = "pyro", ElementLabel = "火", Badge = "烟", PromptText = "我不知道姥姥有没有和你们说过，「翠珏岩」这种材料生长在地底深处，携带着很浓厚的元素力。", SourcePath = "./voices/roles/pyro_057.bin?v=65a70409" },
            new CosyVoiceRole { Id = "cryo_058", DisplayName = "爱可菲", Element = "cryo", ElementLabel = "冰", Badge = "爱", PromptText = "好了这些就是分离后的风味物质了你们之前切好的水果我也一并处理了", SourcePath = "./voices/roles/cryo_058.bin?v=0f202c32" },
            new CosyVoiceRole { Id = "hydro_059", DisplayName = "爱诺", Element = "hydro", ElementLabel = "水", Badge = "爱", PromptText = "谢谢你们这下我有了一个更厉害的淘金小弟", SourcePath = "./voices/roles/hydro_059.bin?v=031fbded" },
            new CosyVoiceRole { Id = "hydro_060", DisplayName = "玛拉妮", Element = "hydro", ElementLabel = "水", Badge = "玛", PromptText = "不过所幸的是在这么多年之后，深渊给部族留下的问题都被一代代的火神解决了。", SourcePath = "./voices/roles/hydro_060.bin?v=d48c847f" },
            new CosyVoiceRole { Id = "pyro_061", DisplayName = "玛薇卡", Element = "pyro", ElementLabel = "火", Badge = "玛", PromptText = "这样的力量也充分激活了「夜神之国」中容纳的记忆与灵魂，它们都凝聚成了生前的形态。", SourcePath = "./voices/roles/pyro_061.bin?v=ded9e1b0" },
            new CosyVoiceRole { Id = "hydro_062", DisplayName = "珊瑚宫心海", Element = "hydro", ElementLabel = "水", Badge = "珊", PromptText = "千里之行始于足下，有了良好的开端，之后也会顺利起来的。", SourcePath = "./voices/roles/hydro_062.bin?v=98c34a5a" },
            new CosyVoiceRole { Id = "anemo_063", DisplayName = "珐露珊", Element = "anemo", ElementLabel = "风", Badge = "珐", PromptText = "太舒服了，还是空气流通的环境好啊。", SourcePath = "./voices/roles/anemo_063.bin?v=957afc6f" },
            new CosyVoiceRole { Id = "pyro_064", DisplayName = "班尼特", Element = "pyro", ElementLabel = "火", Badge = "班", PromptText = "凯瑟琳小姐出于好心，才没有把「班尼冒险团」的登记注销。", SourcePath = "./voices/roles/pyro_064.bin?v=a8418bf3" },
            new CosyVoiceRole { Id = "anemo_065", DisplayName = "琳妮特", Element = "anemo", ElementLabel = "风", Badge = "琳", PromptText = "贝努瓦昨天夜里收到了皮埃尔的信件，说自己正在潜逃…这封信有什么问题吗？", SourcePath = "./voices/roles/anemo_065.bin?v=be35abba" },
            new CosyVoiceRole { Id = "anemo_066", DisplayName = "琴", Element = "anemo", ElementLabel = "风", Badge = "琴", PromptText = "但对我来说，可能更多是意味着责任吧。", SourcePath = "./voices/roles/anemo_066.bin?v=e7c55194" },
            new CosyVoiceRole { Id = "dendro_067", DisplayName = "瑶瑶", Element = "dendro", ElementLabel = "草", Badge = "瑶", PromptText = "那我差不多也该回去了，出来太久的话，会让爸爸妈妈担心…", SourcePath = "./voices/roles/dendro_067.bin?v=b25a8c31" },
            new CosyVoiceRole { Id = "electro_068", DisplayName = "瓦雷莎", Element = "electro", ElementLabel = "雷", Badge = "瓦", PromptText = "你回来啦，我也吃饱啦，咱们开始留影吧。", SourcePath = "./voices/roles/electro_068.bin?v=b94ddb59" },
            new CosyVoiceRole { Id = "cryo_069", DisplayName = "甘雨", Element = "cryo", ElementLabel = "冰", Badge = "甘", PromptText = "如果将所有重点都放在这个庆典上…风险不小。", SourcePath = "./voices/roles/cryo_069.bin?v=2bf15d9f" },
            new CosyVoiceRole { Id = "cryo_070", DisplayName = "申鹤", Element = "cryo", ElementLabel = "冰", Badge = "申", PromptText = "没关系，我很喜欢方才你讲的那一版。", SourcePath = "./voices/roles/cryo_070.bin?v=424f3813" },
            new CosyVoiceRole { Id = "dendro_071", DisplayName = "白术", Element = "dendro", ElementLabel = "草", Badge = "白", PromptText = "刚才我与长生在屋内发现了一处暗格，里面装的…就是此物。", SourcePath = "./voices/roles/dendro_071.bin?v=3dff49b5" },
            new CosyVoiceRole { Id = "anemo_072", DisplayName = "砂糖", Element = "anemo", ElementLabel = "风", Badge = "砂", PromptText = "如果遇到了特别不顺的时候，连做几天也是常有的事。", SourcePath = "./voices/roles/anemo_072.bin?v=87fea6e4" },
            new CosyVoiceRole { Id = "hydro_073", DisplayName = "神里绫人", Element = "hydro", ElementLabel = "水", Badge = "神", PromptText = "当某些人出现言行不一的情况时，要从行为判断他们的真心。", SourcePath = "./voices/roles/hydro_073.bin?v=b8c07572" },
            new CosyVoiceRole { Id = "cryo_074", DisplayName = "神里绫华", Element = "cryo", ElementLabel = "冰", Badge = "神", PromptText = "这都是由于社奉行统管祭祀事务的特殊性，许多时候需要旁人回避。", SourcePath = "./voices/roles/cryo_074.bin?v=51345805" },
            new CosyVoiceRole { Id = "cryo_075", DisplayName = "米卡", Element = "cryo", ElementLabel = "冰", Badge = "米", PromptText = "我自己没试过…被你一说，倒有点心动了…", SourcePath = "./voices/roles/cryo_075.bin?v=9dd3614c" },
            new CosyVoiceRole { Id = "dendro_076", DisplayName = "纳西妲", Element = "dendro", ElementLabel = "草", Badge = "纳", PromptText = "所以我提出，让更熟悉这方面内容的散兵代替我到世界树里搜寻所有与「降临者」有关的内容。", SourcePath = "./voices/roles/dendro_076.bin?v=c603f93c" },
            new CosyVoiceRole { Id = "dendro_077", DisplayName = "绮良良", Element = "dendro", ElementLabel = "草", Badge = "绮", PromptText = "凯茨莱茵家族的迪奥娜小姐，货物我确实收下了，再次感谢您选择「狛荷屋」！", SourcePath = "./voices/roles/dendro_077.bin?v=c124c2fa" },
            new CosyVoiceRole { Id = "cryo_078", DisplayName = "罗莎莉亚", Element = "cryo", ElementLabel = "冰", Badge = "罗", PromptText = "教会的值班修女应该也找不到这里来，能不受打扰地休息会儿了。", SourcePath = "./voices/roles/cryo_078.bin?v=75b377b9" },
            new CosyVoiceRole { Id = "pyro_079", DisplayName = "胡桃", Element = "pyro", ElementLabel = "火", Badge = "胡", PromptText = "哈哈，想你了呀，不能来看看你吗？", SourcePath = "./voices/roles/pyro_079.bin?v=33f4450a" },
            new CosyVoiceRole { Id = "dendro_080", DisplayName = "艾尔海森", Element = "dendro", ElementLabel = "草", Badge = "艾", PromptText = "想象一下，如果你从出生起就使用着虚空般的装置，总在你需要时提供支持和帮助…", SourcePath = "./voices/roles/dendro_080.bin?v=3d707e9c" },
            new CosyVoiceRole { Id = "dendro_081", DisplayName = "艾梅莉埃", Element = "dendro", ElementLabel = "草", Badge = "艾", PromptText = "厄德先生，布莱斯先生，你们两位…", SourcePath = "./voices/roles/dendro_081.bin?v=c882762b" },
            new CosyVoiceRole { Id = "hydro_082", DisplayName = "芙宁娜", Element = "hydro", ElementLabel = "水", Badge = "芙", PromptText = "我的耳目曾经遍及整个大陆，为我探查情报。", SourcePath = "./voices/roles/hydro_082.bin?v=515f60ee" },
            new CosyVoiceRole { Id = "hydro_083", DisplayName = "芭芭拉", Element = "hydro", ElementLabel = "水", Badge = "芭", PromptText = "如果是平时遇见这种人的话，我应该也只是会建议他去教会里找人治疗。", SourcePath = "./voices/roles/hydro_083.bin?v=c97163b5" },
            new CosyVoiceRole { Id = "cryo_084", DisplayName = "茜特菈莉", Element = "cryo", ElementLabel = "冰", Badge = "茜", PromptText = "他们一旦因为施法出现问题，就约等于无药可救。", SourcePath = "./voices/roles/cryo_084.bin?v=c6b960d0" },
            new CosyVoiceRole { Id = "geo_085", DisplayName = "荒泷一斗", Element = "geo", ElementLabel = "岩", Badge = "荒", PromptText = "只抢东西，不对人下手，看来他还有底线。", SourcePath = "./voices/roles/geo_085.bin?v=841c1e4a" },
            new CosyVoiceRole { Id = "geo_086", DisplayName = "莉奈娅", Element = "geo", ElementLabel = "岩", Badge = "莉", PromptText = "好那么接下来我们继续来讲诺德卡莱的冒险小知识", SourcePath = "./voices/roles/geo_086.bin?v=7097cad9" },
            new CosyVoiceRole { Id = "hydro_087", DisplayName = "莫娜", Element = "hydro", ElementLabel = "水", Badge = "莫", PromptText = "但现在山体坍塌，植物和水脉无法连通。", SourcePath = "./voices/roles/hydro_087.bin?v=dc905b88" },
            new CosyVoiceRole { Id = "cryo_088", DisplayName = "莱依拉", Element = "cryo", ElementLabel = "冰", Badge = "莱", PromptText = "如果仙灵打算让我回想起一些过去的事，那它把线索放在这些特别的地方，才是最合理的。", SourcePath = "./voices/roles/cryo_088.bin?v=767b501f" },
            new CosyVoiceRole { Id = "cryo_089", DisplayName = "莱欧斯利", Element = "cryo", ElementLabel = "冰", Badge = "莱", PromptText = "预言是种麻烦东西。光是听说就会带来第一次恐慌，发现征兆是第二次，应验是第三次。", SourcePath = "./voices/roles/cryo_089.bin?v=9ee88bd0" },
            new CosyVoiceRole { Id = "dendro_090", DisplayName = "菈乌玛", Element = "dendro", ElementLabel = "草", Badge = "菈", PromptText = "这本书应该放在这里哎这里怎么缺了一本", SourcePath = "./voices/roles/dendro_090.bin?v=030f57a4" },
            new CosyVoiceRole { Id = "electro_091", DisplayName = "菲林斯", Element = "electro", ElementLabel = "雷", Badge = "菲", PromptText = "确切来说是控制了昔日魔神的另一个意志染血骑士罗兰", SourcePath = "./voices/roles/electro_091.bin?v=4e699021" },
            new CosyVoiceRole { Id = "cryo_092", DisplayName = "菲米尼", Element = "cryo", ElementLabel = "冰", Badge = "菲", PromptText = "其实我觉得「水煮黑背鲈」还挺好吃的…", SourcePath = "./voices/roles/cryo_092.bin?v=b1a55d60" },
            new CosyVoiceRole { Id = "electro_093", DisplayName = "菲谢尔", Element = "electro", ElementLabel = "雷", Badge = "菲", PromptText = "恩准你为本皇女的恩泽尽情顶礼！喜悦吧，吾之辉光将在清泉小镇永恒闪烁！", SourcePath = "./voices/roles/electro_093.bin?v=b3b2a04b" },
            new CosyVoiceRole { Id = "anemo_094", DisplayName = "蓝砚", Element = "anemo", ElementLabel = "风", Badge = "蓝", PromptText = "好的藤器经篾薄如绸，纬条细若丝，经久不坏…说它能跟银器一样当传家宝一点都不夸张。", SourcePath = "./voices/roles/anemo_094.bin?v=60f5bd3a" },
            new CosyVoiceRole { Id = "anemo_118", DisplayName = "薇斯纳", Element = "anemo", ElementLabel = "风", Badge = "薇", PromptText = "这身仪装好看吧？陛下亲赐的，多看几眼也无妨。", SourcePath = "./voices/roles/anemo_118.bin?v=bbcdae1c" },
            new CosyVoiceRole { Id = "hydro_095", DisplayName = "行秋", Element = "hydro", ElementLabel = "水", Badge = "行", PromptText = "「衣裓贮文章，自言学雕虫。」", SourcePath = "./voices/roles/hydro_095.bin?v=746370f6" },
            new CosyVoiceRole { Id = "geo_096", DisplayName = "诺艾尔", Element = "geo", ElementLabel = "岩", Badge = "诺", PromptText = "关键时候，还是得靠「荣誉骑士」才能解决问题…", SourcePath = "./voices/roles/geo_096.bin?v=e1c5f2ae" },
            new CosyVoiceRole { Id = "electro_097", DisplayName = "赛索斯", Element = "electro", ElementLabel = "雷", Badge = "赛", PromptText = "我又不住在雨林，大风纪官哪是想见就能见到的？", SourcePath = "./voices/roles/electro_097.bin?v=1e06f823" },
            new CosyVoiceRole { Id = "electro_098", DisplayName = "赛诺", Element = "electro", ElementLabel = "雷", Badge = "赛", PromptText = "听起来，激进派与你们交情不深。", SourcePath = "./voices/roles/electro_098.bin?v=2d74e52d" },
            new CosyVoiceRole { Id = "pyro_099", DisplayName = "辛焱", Element = "pyro", ElementLabel = "火", Badge = "辛", PromptText = "嗯，她似乎不太愿意跟我们一起行动，说是另有冒险家的工作。", SourcePath = "./voices/roles/pyro_099.bin?v=7984e25a" },
            new CosyVoiceRole { Id = "hydro_100", DisplayName = "达达利亚", Element = "hydro", ElementLabel = "水", Badge = "达", PromptText = "哈哈…可能我也没有那么了解自己吧。", SourcePath = "./voices/roles/hydro_100.bin?v=6c9de301" },
            new CosyVoiceRole { Id = "pyro_101", DisplayName = "迪卢克", Element = "pyro", ElementLabel = "火", Badge = "迪", PromptText = "——愚人众十一执行官，第八席，代号「女士」。", SourcePath = "./voices/roles/pyro_101.bin?v=82477c63" },
            new CosyVoiceRole { Id = "cryo_102", DisplayName = "迪奥娜", Element = "cryo", ElementLabel = "冰", Badge = "迪", PromptText = "对于已附着冰元素的敌人，「火元素伤害」会引发元素反应：融化。", SourcePath = "./voices/roles/cryo_102.bin?v=b8a1eaa8" },
            new CosyVoiceRole { Id = "pyro_103", DisplayName = "迪希雅", Element = "pyro", ElementLabel = "火", Badge = "迪", PromptText = "你们有没有觉得这次学院庆典有些奇怪？", SourcePath = "./voices/roles/pyro_103.bin?v=81a6a695" },
            new CosyVoiceRole { Id = "hydro_104", DisplayName = "那维莱特", Element = "hydro", ElementLabel = "水", Badge = "那", PromptText = "魔术表演正式开始，装有少女的魔术箱进入地道，钩绳被逐渐收紧，刮破灌有「原始胎海之水」的气球。", SourcePath = "./voices/roles/hydro_104.bin?v=a974ff0e" },
            new CosyVoiceRole { Id = "cryo_105", DisplayName = "重云", Element = "cryo", ElementLabel = "冰", Badge = "重", PromptText = "我叫重云，是璃月的「方士」。「妖邪」是我们方士一派，对各路妖魔邪祟的统称。", SourcePath = "./voices/roles/cryo_105.bin?v=4a81251f" },
            new CosyVoiceRole { Id = "geo_106", DisplayName = "钟离", Element = "geo", ElementLabel = "岩", Badge = "钟", PromptText = "此处的玄机，藏于一句讲述魔神战争的话中。", SourcePath = "./voices/roles/geo_106.bin?v=d14c70f2" },
            new CosyVoiceRole { Id = "anemo_107", DisplayName = "闲云", Element = "anemo", ElementLabel = "风", Badge = "闲", PromptText = "本仙从不在意生活在何处，只求心安罢了。", SourcePath = "./voices/roles/anemo_107.bin?v=7bd92c91" },
            new CosyVoiceRole { Id = "electro_108", DisplayName = "阿罗夏", Element = "electro", ElementLabel = "雷", Badge = "阿", PromptText = "这个是…看上去不是这个时代的，我对这些古代造物了解得不多。", SourcePath = "./voices/roles/electro_108.bin?v=b5ca0d9d" },
            new CosyVoiceRole { Id = "pyro_109", DisplayName = "阿蕾奇诺", Element = "pyro", ElementLabel = "火", Badge = "阿", PromptText = "两位如果好奇，我可以解答你们的疑惑。", SourcePath = "./voices/roles/pyro_109.bin?v=06fc590f" },
            new CosyVoiceRole { Id = "geo_110", DisplayName = "阿贝多", Element = "geo", ElementLabel = "岩", Badge = "阿", PromptText = "哦？原来论文才是学术家庭的核心。", SourcePath = "./voices/roles/geo_110.bin?v=1b328d38" },
            new CosyVoiceRole { Id = "anemo_111", DisplayName = "雅珂达", Element = "anemo", ElementLabel = "风", Badge = "雅", PromptText = "嗯慢着慢着我还没理解呢那个罗兰不是五百年前的蒙德人吗", SourcePath = "./voices/roles/anemo_111.bin?v=5696923c" },
            new CosyVoiceRole { Id = "electro_112", DisplayName = "雷泽", Element = "electro", ElementLabel = "雷", Badge = "雷", PromptText = "你…可靠，放心。", SourcePath = "./voices/roles/electro_112.bin?v=186dfd3c" },
            new CosyVoiceRole { Id = "electro_113", DisplayName = "雷电将军", Element = "electro", ElementLabel = "雷", Badge = "雷", PromptText = "在这段时间里，鹰司家就依然像以前一样，为九条家提供帮助吧。", SourcePath = "./voices/roles/electro_113.bin?v=21a22055" },
            new CosyVoiceRole { Id = "pyro_114", DisplayName = "香菱", Element = "pyro", ElementLabel = "火", Badge = "香", PromptText = "嘿嘿…我会加油的，谢谢你们！", SourcePath = "./voices/roles/pyro_114.bin?v=98fcc6e8" },
            new CosyVoiceRole { Id = "anemo_115", DisplayName = "魈", Element = "anemo", ElementLabel = "风", Badge = "魈", PromptText = "明日我会继续提高修炼的难度，你要…", SourcePath = "./voices/roles/anemo_115.bin?v=60a51005" },
            new CosyVoiceRole { Id = "anemo_116", DisplayName = "鹿野院平藏", Element = "anemo", ElementLabel = "风", Badge = "鹿", PromptText = "假定曾有一块很大的遮光布悬挂在树上，树枝因此被压弯。", SourcePath = "./voices/roles/anemo_116.bin?v=07990c9e" },
        };

        private static readonly Dictionary<string, CosyVoiceRole> _byId = BuildMap();
        private static List<int> _ordered;

        private static Dictionary<string, CosyVoiceRole> BuildMap()
        {
            var map = new Dictionary<string, CosyVoiceRole>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Roles.Length; i++) map[Roles[i].Id] = Roles[i];
            return map;
        }

        public static int Count { get { return Roles.Length; } }

        public static CosyVoiceRole Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            CosyVoiceRole r;
            return _byId.TryGetValue(id.Trim(), out r) ? r : null;
        }

        public static string NormalizeRoleId(string id)
        {
            CosyVoiceRole r = Find(id);
            return r != null ? r.Id : DefaultRoleId;
        }

        public static string NormalizeEmotion(string emotion)
        {
            string e = (emotion ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < EmotionIds.Length; i++) if (EmotionIds[i] == e) return e;
            return "neutral";
        }

        public static int EmotionIndex(string emotion)
        {
            string e = NormalizeEmotion(emotion);
            for (int i = 0; i < EmotionIds.Length; i++) if (EmotionIds[i] == e) return i;
            return 1;
        }

        public static string EmotionInstruct(string emotion)
        {
            return EmotionInstructs[EmotionIndex(emotion)];
        }

        /// <summary>按元素分组排序后的角色索引（默认角色绮良良排在最前），用于下拉框展示。</summary>
        public static List<int> OrderedIndices
        {
            get
            {
                if (_ordered != null) return _ordered;
                var list = new List<int>();
                int def = -1;
                for (int i = 0; i < Roles.Length; i++) if (Roles[i].Id == DefaultRoleId) { def = i; break; }
                if (def >= 0) list.Add(def);
                for (int e = 0; e < ElementOrder.Length; e++)
                {
                    string el = ElementOrder[e];
                    for (int i = 0; i < Roles.Length; i++)
                    {
                        if (i == def) continue;
                        if (Roles[i].Element == el) list.Add(i);
                    }
                }
                for (int i = 0; i < Roles.Length; i++) if (!list.Contains(i)) list.Add(i);
                _ordered = list;
                return _ordered;
            }
        }

        public static string DropdownLabel(CosyVoiceRole r)
        {
            if (r == null) return "绮良良 · 草";
            return r.DisplayName + " · " + r.ElementLabel;
        }
    }
}
