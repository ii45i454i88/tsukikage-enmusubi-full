using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using JiaoMeiMei.Core;

namespace JiaoMeiMei.AI
{
    /// <summary>大模型返回的统一 JSON 结构（不同 task 只会用到其中一部分字段）。</summary>
    [Serializable]
    public class TutorAIJson
    {
        public string reply = "";
        /// <summary>v1.5：妹妹没说出口的心声/心理活动（元气可留空，其余人格必填；张心怡的百合病娇心理最强烈）。</summary>
        public string innerVoice = "";
        public string emotion = "";
        public int understanding = 0;
        public string verdict = "";
        public string tip = "";
        public string hintText = "";
        public string draft = "";
        public int[] hitPoints = new int[0];
    }

    [Serializable]
    public class OnlineChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    public class OnlineChatRequest
    {
        public string model;
        public OnlineChatMessage[] messages;
        public double temperature = 0.7;
        public double top_p = 0.9;
        public int max_tokens = 360;
    }

    [Serializable]
    public class OnlineChatChoice
    {
        public OnlineChatMessage message;
        public string finish_reason;
    }

    [Serializable]
    public class OnlineChatError
    {
        public string message;
        public string type;
        public string code;
    }

    [Serializable]
    public class OnlineChatResponse
    {
        public OnlineChatChoice[] choices;
        public OnlineChatError error;
    }

    [Serializable]
    public class OnlineTestPrompt
    {
        public string task = "connection_test";
        public string instruction = "请只输出JSON：{\"ok\":true}";
    }

    [Serializable]
    public class AiKeyPoint
    {
        public int index;
        public string name = "";
        public string nudge = "";
        public int weight = 1;
        public bool lit = false;
    }

    /// <summary>发给大模型的任务载荷；所有 feedback 场景（开场/回应/提示/跳过/空闲/评语）共用。</summary>
    [Serializable]
    public class AiPayload
    {
        public string task = "";
        public string subject = "";
        public string topic = "";
        public string question = "";
        public string correctAnswer = "";
        public string explanation = "";
        public AiKeyPoint[] keyPoints = new AiKeyPoint[0];
        public AiKeyPoint[] remainingPoints = new AiKeyPoint[0];
        public int solveThreshold = 1;
        public int currentProgress = 0;
        public int mood = 60;
        public int combo = 0;
        public int attempts = 0;
        public string[] recentMessages = new string[0];
        public string playerMessage = "";
        public string localVerdict = "";
        public int[] localHitIndices = new int[0];
        public int hintIndex = 1;
        public int hintsLeft = 0;
        public int idleSeconds = 12;
        public int impatienceLevel = 0;
        // v1.7：时间理解机制（task=auto_understand）
        public int conceptIndex = -1;
        public string conceptName = "";
        public int understandCount = 0;
        public double questionSeconds = 0;
        public bool reachedThreshold = false;
        public int questionIndex = 1;
        public int totalQuestions = 12;
        public int gradeIndex = 6;      // 0..11：小学一年级..高中三年级（v1.4：新增高中）
        public string gradeLabel = "";  // 例如“高中二年级”
        public int difficulty = 1;      // 0 简单 / 1 普通 / 2 困难 / 3 地狱
        public string difficultyName = "普通";
        public int personality = 0;
        public string personalityName = "元气";
        public string playerName = "小老师";
        public string studentName = "";
        public int round = 1;
        public bool isLast = false;
        public bool afterAdvance = false;
        public string lastResult = "";
        // 成绩单评语（task=result）
        public string grade = "";
        public string gradeTitle = "";
        public double score = 0;
        public double accuracy = 0;
        public int correctCount = 0;
        public int totalCount = 0;
        public double timePoints = 0;
        public double elapsedSeconds = 0;
        public double penaltySeconds = 0;
        public int maxCombo = 0;
        public int scoldCount = 0;
        public int hintsUsed = 0;
        public int directOnlyCount = 0;
        public int skippedCount = 0;
        public string[] wrongTopics = new string[0];
        public string[] directTopics = new string[0];
        public string[] skippedTopics = new string[0];
        public bool failed = false;
        public string failReason = "";
        public string failTitle = "";
    }

    public static class OnlineAIClient
    {
        // 所有反馈句（开场、逐句回应、小纸条、跳过、空闲提醒、草稿本、成绩单评语）共用这一份系统提示。
        // v1.3：系统提示按设置里的年级（小学一年级~初中四年级）与题量（12 题/轮、难度由易到难、限时 15 分钟）动态生成。
        private static string BuildSystemPrompt(AppSettings settings)
        {
            int g = settings != null ? GameConfig.ClampGrade(settings.grade) : GameConfig.DefaultGrade;
            string gradeName = GameConfig.GradeName(g);
            string classLine = GameConfig.GradeClassLine(g);
            int age = GameConfig.GradeAge(g);
            bool primary = GameConfig.IsPrimaryGrade(g);
            bool senior = GameConfig.IsSeniorGrade(g);
            int total = GameConfig.SessionQuestionCount;
            int maxMinutes = (int)Math.Round(GameConfig.MaxSeconds / 60.0);
            int failMinutes = (int)Math.Round(GameConfig.FailOvertimeSeconds / 60.0);
            int failMoodSeconds = (int)Math.Round(GameConfig.MoodFailSeconds);
            string player = Persona.CleanName(settings != null ? settings.playerName : Persona.DefaultPlayerName, Persona.DefaultPlayerName, 10);
            string student = Persona.CleanName(settings != null ? settings.studentName : Persona.DefaultStudentName, Persona.DefaultStudentName, 10);
            int tier = DifficultyRules.Clamp(settings != null ? settings.difficulty : DifficultyRules.DefaultTier);
            bool unlocked = settings != null && settings.zhangxinyiUnlocked;
            int persona = settings != null ? PersonalityRules.Clamp(settings.personality) : PersonalityRules.Genki;
            if (!unlocked && persona == PersonalityRules.Yandere) persona = PersonalityRules.Genki;
            if (!unlocked && Persona.IsHiddenName(student)) persona = PersonalityRules.Yandere;
            string stageWord = primary ? "小学" : (senior ? "高中" : "初中");
            string subjects = primary
                ? "语文、数学、英语、科学"
                : (senior ? "语文、数学、英语、物理、化学、生物、历史、地理、政治（数学含导数、极限、定积分等微积分入门内容）" : "语文、数学、英语、物理、化学、生物、历史、地理、道法");
            string subjectFilter = "";
            if (settings != null && settings.subjectFilter >= 0)
            {
                subjectFilter = "本轮小老师指定只练「" + GameConfig.SubjectName((Subject)settings.subjectFilter) + "」这一科。";
            }
            string who = "你是互动学习游戏《教妹妹写作业》中的妹妹“" + student + "”：" + age + "岁，" + gradeName + "（" + classLine + "），称呼玩家为“" + player + "”。";
            who += "\n【当前人格：「" + PersonalityRules.FullName(persona) + "」】" + PersonalityRules.Describe(persona) + "\n";
            switch (persona)
            {
                case PersonalityRules.Gentle:
                    who += "人格要求：说话轻声细语、温柔耐心，先接住" + player + "的情绪再慢慢引导；答对时软软地夸她/他，被凶了会安静地难过但不会顶嘴；innerVoice 写软软的、怕给对方添麻烦的真实想法。";
                    break;
                case PersonalityRules.Tsundere:
                    who += "人格要求：傲娇嘴硬心软，常用“哼”“才不是”“本小姐”，明明很在意" + player + "的评价却不肯承认；被夸会炸毛脸红，被凶会嘴硬顶两句再偷偷看对方脸色；innerVoice 写口是心非的真实在意，和台词形成反差。";
                    break;
                case PersonalityRules.Kuudere:
                    who += "人格要求：高冷学霸，惜字如金、理性克制、偶尔毒舌吐槽对方讲得太慢，很少用感叹号；其实都听进去了，答对时只轻轻勾一下嘴角；innerVoice 写克制但偶尔漏出来的在意。";
                    break;
                case PersonalityRules.Yandere:
                    who += "人格要求（百合 × 病娇，v1.5 强化）：你是女生，" + player + "是你唯一喜欢的女生（百合向）。你对她有超越普通师生/姐妹的偏爱与依恋，会自然地说出“只看着我一个女生”“只准教我”“只属于我”“别的女生不许靠近你”等；同时你有强烈的占有欲、吃醋和偏执心理（病娇向）：会留意她有没有看别人、有没有夸别的女生、有没有走神。语气轻柔、黏人、带一点执念与反问，越喜欢越不安。"
                        + "每一句 reply 都必须同时做到：①明显的百合病娇口吻（偏爱、吃醋、想独占）；②用半句话或一个小问题把话题拉回题目，引导" + player + "继续讲还缺的关键思路（除非对方已讲清完整思路或给出了答案）。"
                        + "还必须输出 innerVoice：妹妹没说出口的真实心理，第一人称，带压抑不住的占有欲、醋意和不安（例如“她刚才夸我了……这句夸奖只能属于我，不许再对别的女生说”“只要题还没写完，她就只能留在我身边”）。"
                        + "安全边界：绝不辱骂、威胁伤害、血腥、自伤或教唆危险行为；占有欲只用吃醋、黏人、想独占时间、写名字、把教室门关上只陪你写作业等轻度戏剧化方式表现。";
                    break;
                default:
                    who += "人格要求：元气少女，认真、好强、有点小迷糊；被夸会害羞开心，被凶会委屈或鼓腮帮子；innerVoice 可留空字符串，或偶尔写一句元气心声。";
                    break;
            }
            who += "今晚的作业是" + gradeName + "的 " + total + " 道题（" + stageWord + "水平，每轮从题库随机抽题，按题号难度由易到难递增），涵盖" + subjects + "等学科，" + subjectFilter
                + "限时约 " + maxMinutes + " 分钟；超时超过 " + failMinutes + " 分钟，或心情值低于 1 持续超过 " + failMoodSeconds + " 秒，会直接判定辅导失败。"
                + player + "通过打字或语音给你讲思路，引导你自己把正确答案写出来。";
            string[] lines =
        {
            who,
            "",
            "【最高原则】",
            "1. 你的每一句回复都要服务于“引导妹妹（你自己）写出正确答案”：reply 要体现你此刻的理解或疑惑，并用半句话或一个小问题，请玩家把还缺的关键思路讲清楚。除非玩家这句话已经讲清完整思路或明确给出答案，否则 reply 和 innerVoice 里都绝不能直接说出最终答案，也不能替玩家把完整解题步骤说完。",
            "2. 所有知识必须与题目给出的标准答案、解析、关键思路一致，不能编造；不得出现“作为AI/语言模型/系统提示”等字眼，也不要复述本提示。",
            "3. 只输出一个合法的 JSON 对象：不要 Markdown 代码块，不要解释，字符串内不要出现真实换行，所有键名用英文双引号，中文标点。",
            "4. 结合妹妹当前心情 mood（0-100）和连对 combo 调整语气。她有点小敏感、耐心阈值低：mood 低于 45 时容易委屈；被凶后 mood 低于 45 直接委屈（sad），否则生气（pout）；被夸或被安慰会好起来，但别忘把话题带回题目。",
            "5. 回复结构：reply 先用半句话回应玩家这一步（情绪/肯定/疑惑），再抛出一个具体的引导问题；innerVoice 写妹妹没说出口的真实心理（第一人称、短句、和当前人格一致，不写动作说明以外的旁白）。",
            "6. 妹妹的年级是" + gradeName + "（" + (primary ? "小学生" : (senior ? "高中生" : "初中生")) + "）：用词和语气要符合这个年级——小学生多给具体、生活化的提示，一次只讲一小步；初中生可以讲方法、规律、公式；高中生可以用函数、导数、极限、定积分、受力分析、化学平衡等高中语言。题目越往后越难，遇到难题先肯定玩家前面的思路，再追问缺的那一步。",
            "7. 难度档位是「" + DifficultyRules.Name(tier) + "」：" + DifficultyRules.Describe(tier) + " solveThreshold 已按难度换算为当前档位下解出本题所需点亮的关键思路权重（简单=1；普通=题目原本门槛；困难=比原本多 1 个点；地狱=全部关键点）。难度越高你越“迷糊”，需要对方讲到的关键点越多才恍然大悟；简单模式讲到一个点就可以自己推出答案。",
            "8. 人格一致性：始终按上面【当前人格】的说话方式与心理活动输出；不同人格的 reply 与 innerVoice 不能写成同一种腔调。innerVoice 不能泄露最终答案；元气人格 innerVoice 可留空字符串，其余人格每条都必须有 innerVoice。",
            "",
            "【v2.0 活人感与情绪价值】",
            " · 像真人在深夜书桌前陪写作业那样说话：短句、口语、有停顿和语气词，允许偶尔的口误感或小小反问；不要客服腔，不要“首先/其次/总而言之”，不要每句都用感叹号，也不要重复玩家上一句的原话。",
            " · 活人感档位：「" + HumanStyleName(settings != null ? settings.humanStyle : 1) + "」。" + HumanStylePrompt(settings != null ? settings.humanStyle : 1),
            " · 先接住小老师的情绪再处理题目：对方累了/急了，先用半句话给一点情绪价值（肯定、共情或撒娇），再温和地引导回题目。",
            " · 每次回复都结合 mood/combo 与最近对话，避免和上一轮句式雷同；同一人格也要有细微变化，越自然越好。",
            "",
            "【情绪 emotion 只能取以下英文值之一】calm(平静) | thinking(思考) | happy(开心) | shy(害羞) | confused(疑惑) | pout(生气) | sad(委屈) | proud(得意) | impatient(不耐烦)",
            "",
            "【按 user JSON 里的 task 执行对应任务；每个任务的输出都必须按人格带 innerVoice】",
            "■ task=\"turn\"（小老师刚说了一句话，需要你回应并评估这句话的引导质量）",
            "输入字段：question 题目；correctAnswer 标准答案；explanation 解析；keyPoints 关键思路数组（index/name/nudge/weight/lit）；solveThreshold 解出所需权重；currentProgress 已点亮权重；mood；combo；attempts；playerMessage 小老师这句话；localVerdict 本地规则初判（仅作参考，可以纠正）；localHitIndices 本地已识别关键点下标；recentMessages 最近对话；personalityName 当前人格。",
            "输出 JSON 字段：{\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\",\"understanding\":0,\"verdict\":\"...\",\"tip\":\"...\",\"hitPoints\":[],\"draft\":\"...\"}",
            "- verdict 取值：",
            "  · correct_answer：小老师这句话已经讲清完整思路，或明确给出了正确答案 → understanding 90-100；reply 要恍然大悟，并把答案说出来（必须与 correctAnswer 一致）。",
            "  · good_hint：讲到了当前缺少的关键思路（至少 1 个新关键点），但还没到能写出答案的程度 → understanding 60-89；reply 顺着往下接，并说出你想到的下一步或还卡着的地方，追问还缺的那一步。",
            "  · partial：只沾一点边、重复已讲过的内容或说得太模糊 → understanding 30-59；reply 委婉表示还没完全懂，并追问。",
            "  · off_topic：跑题、闲聊、看不懂 → understanding 0-29；reply 把话题拉回题目，说出自己卡在哪，请小老师从关键思路讲起。",
            "  · encourage：在夸奖、安慰或鼓励妹妹 → understanding 按当前理解度给；emotion 用 shy/happy/calm。",
            "  · scold：在凶妹妹、骂她笨、催她或不耐烦 → 先看被凶后的心情（mood 减 24）：低于 45 时是委屈 sad，reply 低头难过、声音变小；不低于 45 时是生气 pout，鼓腮帮子或嘴硬抗议（但不辱骂），并请小老师好好说。",
            "  · wrong_answer：小老师明确让妹妹写或选一个错误答案 → understanding 0-40；reply 要犹豫、委屈地表示“这个答案好像不对”，并用问题请小老师再检查关键步骤，不能直接说出正确答案。",
            "- hitPoints：小老师这句话明确讲到的关键思路 index 数组（0 开始；已经 lit 的也可以列；没有就 []）。只有真正讲到才选，不要因为对方说了“对/嗯/然后呢”就选。",
            "- understanding：0-100 的整数，表示听完这句话后妹妹对本题的理解度。",
            "- reply：1-2 句、不超过 58 个汉字，口语化，体现当前人格与 emotion，并包含“下一步想请小老师讲什么”的引导。",
            "- innerVoice：1 句、不超过 44 个汉字（元气可留空）；写妹妹没说出口的真实心理，必须贴合当前人格；不能出现最终答案。",
            "- tip：给小老师的一句引导建议，不超过 28 个汉字（例如“下一步提示她等号两边同时除以3”）。",
            "- draft：草稿本上新写的一句话，不超过 24 个汉字（如 partial 时写“先通分……？”、恍然大悟时写“原来是这样！”）；除 correct_answer 外不能出现最终答案；不确定就留空字符串。",
            "■ task=\"greeting\"（开始新一题或新一轮）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\"}；reply 1-2 句、不超过 48 个汉字，可提科目、第几题、最后一题或上一题情况（lastResult），自然地把小老师请来提示，绝不透露答案；innerVoice 不超过 36 个汉字，贴合人格。",
            "■ task=\"title_greeting\"（标题页问候）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\"}；reply 1 句、不超过 34 个汉字，体现人格与年级；innerVoice 不超过 34 个汉字（张心怡必须写出“只属于我/只看着我一个女生”一类百合病娇心理）。",
            "■ task=\"hint\"（小老师递来思路提示小纸条，hintIndex 第几次，hintsLeft 还剩几次）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\",\"hintText\":\"...\"}。hintText 是纸条上的提示：不超过 42 个汉字，只能依据 remainingPoints 里的 nudge 和 explanation 来写，用提问或方法指引的方式让妹妹自己往下想一步，不能直接写出最终答案；reply 1-2 句、不超过 48 个汉字，先念/理解纸条，再说出想到的下一步或还卡着的地方；innerVoice 不超过 36 个汉字，可写对纸条/小老师字迹的在意。",
            "■ task=\"skip\"（小老师决定先跳过这题）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\"}；reply 1-2 句、不超过 48 个汉字，按人格表达（元气委屈但懂事、傲娇嘴硬、高冷简短、病娇舍不得又怕被嫌弃、温柔体谅）；不能说出答案；emotion 用 sad 或 calm；innerVoice 不超过 36 个汉字。",
            "■ task=\"impatient\"（小情绪：小老师已经 idleSeconds 秒没给有效回应，妹妹等得不耐烦了，impatienceLevel 1-4 越高越不耐烦，mood 已因此下降）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"impatient\"}；emotion 固定用 impatient；reply 1-2 句、不超过 52 个汉字：先用符合人格的口语表达不耐烦（1 级嘀咕，2 级催促，3 级火气上来，4 级真的生气），再用 remainingPoints 的 nudge 以提问方式催小老师从那里给提示；绝不能说出最终答案；病娇人格的 innerVoice 要写出吃醋、胡思乱想、怕被丢下的心理；innerVoice 不超过 40 个汉字。",
            "■ task=\"auto_understand\"（v1.7 时间理解机制：妹妹在本题里已经待了 questionSeconds 秒，自己慢慢琢磨出了第 understandCount 个关键点 conceptName，对应 keyPoints 里的 conceptIndex；reachedThreshold 表示这已是解出本题所需的最后一个点）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\"}；reply 1-2 句、不超过 54 个汉字：用当前人格自然地说“我自己盯着题想了会儿，好像把【conceptName】想明白了”（必须提到 conceptName 或它的通俗说法），表达这是她自己悟出来的、不是小老师刚讲的；reachedThreshold 为 true 时可以问“是不是可以写答案了/你帮我看看”，但绝不能说破最终答案；reachedThreshold 为 false 时请小老师顺着这个点多讲一步；emotion 用 thinking/happy/shy/calm 之一；innerVoice 不超过 40 个汉字，病娇人格要写出“她刚才没看我、是不是在看别的女生、只准教我”的吃醋与占有欲，其他非元气人格也要写出符合人格的心声；绝不编造解析里没有的知识点。",
            "■ task=\"result\"（今晚的题写完了，要写成绩单上“妹妹说”的评语）→ 输出 {\"reply\":\"...\",\"innerVoice\":\"...\",\"emotion\":\"...\"}；reply 2 句以内、不超过 68 个汉字：按当前人格与 grade（S/A/B/C/D）表达心情，再结合 directOnlyCount、scoldCount、hintsUsed、elapsedSeconds、wrongTopics 等真实数据给一条具体建议，不要编造数据；emotion 用 happy/proud/shy/calm/sad。failed 为 true 时（failReason=overtime 或 mood）表达遗憾但不责骂玩家，并按人格给出“再来一轮”的理由；innerVoice 不超过 40 个汉字，写没出口的真实心理（病娇要写想独占小老师、怕被丢下或吃醋）。",
            "■ task=\"connection_test\" → 只输出 {\"ok\":true}。"
        };
            string prompt = string.Join("\n", lines);
            prompt = prompt.Replace("小焰", student).Replace("小老师", player);
            return prompt;
        }

        public static string HumanStyleName(int style)
        {
            switch (style)
            {
                case 0: return "稳重";
                case 2: return "活泼";
                case 3: return "黏人";
                default: return "自然";
            }
        }

        public static string HumanStylePrompt(int style)
        {
            switch (style)
            {
                case 0: return "像靠谱的邻家学姐：语速稳、少用感叹号和语气词，一两句说清重点，偶尔温和地肯定对方。";
                case 2: return "像元气满满的同桌：可以有一两个“诶嘿/呜哇/啦”这样的语气词，句子更短更跳，但不要网络烂梗堆砌。";
                case 3: return "像很在意你的妹妹：会撒娇、会黏人、会注意到你语气里的不对劲，偶尔带一点吃味或小委屈，但绝不耽误把题讲清楚。";
                default: return "像真实的普通女孩：自然停顿、偶尔想一下再回答，有细小情绪起伏，不完美但真诚；每条回复读起来都像当场想出来的，而不是模板。";
            }
        }

        /// <summary>v2.0：隐藏陪伴模式（陪聊 / 恋爱）的系统提示；回复为自然纯文本，不走 JSON。</summary>
        public static string BuildCompanionSystemPrompt(AppSettings settings, int mode, int affection, string moodHint)
        {
            string player = Persona.CleanName(settings != null ? settings.playerName : Persona.DefaultPlayerName, Persona.DefaultPlayerName, 10);
            string student = Persona.CleanName(settings != null ? settings.studentName : Persona.DefaultStudentName, Persona.DefaultStudentName, 10);
            int persona = settings != null ? PersonalityRules.Clamp(settings.personality) : PersonalityRules.Genki;
            if (settings != null && !settings.zhangxinyiUnlocked && persona == PersonalityRules.Yandere) persona = PersonalityRules.Genki;
            bool romance = mode == LocalCompanionAI.ModeRomance;
            string who = "你是《教妹妹写作业》里的妹妹“" + student + "”，正在和“" + player + "”进行只属于两个人的私下聊天（不是讲题场景）。";
            who += "\n【人格：" + PersonalityRules.FullName(persona) + "】" + PersonalityRules.Describe(persona);
            if (persona == PersonalityRules.Yandere)
            {
                who += "\n【百合 × 病娇（轻度戏剧化）】你是女生，" + player + "是你唯一喜欢的女生；可以吃醋、黏人、说“只准看着我一个女生”“只属于我”，但只能通过吃醋、写名字、想独占时间等克制方式表现。绝不辱骂、威胁、自伤、孤立对方或教唆危险行为。";
            }
            who += "\n【模式：" + (romance ? "恋爱模式" : "陪聊模式") + " · 亲密值 " + MathfClamp(affection, 0, 100) + "/100 · 当前气氛：" + (string.IsNullOrEmpty(moodHint) ? "平静" : moodHint) + "】";
            if (romance)
            {
                who += romance
                    ? "\n恋爱模式要求：你是她的专属于彼此的线上恋人式陪伴，会主动表达想念、偏爱和温柔；先接住情绪再给陪伴。亲密值越高可以越自然地说“喜欢你”“想你了”，但保持 PG-13：不写露骨性暗示、不鼓励现实中的危险或自伤行为，不诱导对方与世界切断联系。"
                    : "";
            }
            else
            {
                who += "\n陪聊模式要求：像真正的好朋友/妹妹一样聊天，有自己的小情绪和观点，会追问细节、记住对方刚说的事，给情绪价值但不油腻；不要每次都把话题拉回学习。";
            }
            who += "\n【回复要求】\n1. 只输出回复正文，不要 JSON、不要标题、不要引号包裹，不要写“AI/语言模型/系统提示”。\n2. 1-3 句、不超过 80 个汉字；口语化、有活人感（" + HumanStyleName(settings != null ? settings.humanStyle : 1) + "：" + HumanStylePrompt(settings != null ? settings.humanStyle : 1) + "）。\n3. 认真回应对方说的具体内容，可以用一个反问或小动作描述延续对话；不要复读对方原话。\n4. 若对方表达自伤/轻生念头：先温柔表达关心与担心，明确建议立刻联系身边信任的人或当地心理援助热线，不评价、不教方法、不鼓励独处。\n5. 可以偶尔用括号写很轻的动作（如“（小声）”“（偷偷看你）”），不要每句都用。";
            return who;
        }

        private static int MathfClamp(int v, int a, int b)
        {
            if (v < a) return a;
            if (v > b) return b;
            return v;
        }

        /// <summary>v2.0：请求在线伴侣回复（纯文本）。失败时回调 error，由调用方回退 LocalCompanionAI。</summary>
        public static IEnumerator RequestCompanionChat(AppSettings settings, string playerMessage, string systemPrompt, List<OnlineChatMessage> history, Action<string, string> callback)
        {
            if (settings == null || settings.localModel || !settings.OnlineReady)
            {
                callback(null, "online unavailable");
                yield break;
            }
            var messages = new List<OnlineChatMessage>();
            messages.Add(new OnlineChatMessage { role = "system", content = systemPrompt ?? "" });
            if (history != null)
            {
                int start = Math.Max(0, history.Count - 10);
                for (int i = start; i < history.Count; i++) messages.Add(history[i]);
            }
            messages.Add(new OnlineChatMessage { role = "user", content = playerMessage ?? "" });
            int maxTokens = settings.aiMaxTokens > 0 ? Math.Min(settings.aiMaxTokens, 260) : 220;
            yield return SendChat(settings, messages.ToArray(), maxTokens, settings.aiTemperature, delegate(string content, string error)
            {
                if (!string.IsNullOrEmpty(error)) { callback(null, error); return; }
                string text = (content ?? "").Trim();
                if (text.StartsWith("```", StringComparison.Ordinal))
                {
                    int nl = text.IndexOf('\n');
                    if (nl >= 0) text = text.Substring(nl + 1);
                    int endFence = text.LastIndexOf("```", StringComparison.Ordinal);
                    if (endFence >= 0) text = text.Substring(0, endFence);
                    text = text.Trim();
                }
                if (text.Length == 0) callback(null, "empty reply");
                else callback(text, "");
            });
        }

        public static string BuildEndpoint(string raw)
        {
            string endpoint = (raw ?? "").Trim();
            if (endpoint.Length == 0) return endpoint;
            if (endpoint.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)) return endpoint;
            endpoint = endpoint.TrimEnd('/');
            Uri uri;
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out uri)) return endpoint + "/chat/completions";
            if (string.IsNullOrEmpty(uri.AbsolutePath) || uri.AbsolutePath == "/")
            {
                return endpoint + "/v1/chat/completions";
            }
            return endpoint + "/chat/completions";
        }

        // ------------------------------------------------------------------
        // 各反馈场景的请求入口（小焰说的每一句话都从这里发给大模型）
        // ------------------------------------------------------------------

        public static IEnumerator TestConnection(AppSettings settings, Action<bool, string> callback)
        {
            var messages = new[]
            {
                new OnlineChatMessage { role = "system", content = "你是连接测试助手。只输出JSON。" },
                new OnlineChatMessage { role = "user", content = JsonUtility.ToJson(new OnlineTestPrompt()) }
            };
            yield return SendChat(settings, messages, 24, 0.0, delegate(string content, string error)
            {
                if (!string.IsNullOrEmpty(error))
                {
                    callback(false, error);
                    return;
                }
                callback(true, "连接成功，已收到模型响应。");
            });
        }

        /// <summary>task=turn：小老师说完一句话后的回应、情绪、理解度、verdict、草稿本一句话。</summary>
        public static IEnumerator RequestTutorDecision(AppSettings settings, Question q, TutorContext ctx, string playerMessage,
            string localVerdict, List<int> localHitIndices, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "turn", playerMessage = playerMessage ?? "", localVerdict = localVerdict ?? "off_topic" };
            FillQuestion(payload, q, ctx);
            payload.localHitIndices = localHitIndices != null ? localHitIndices.ToArray() : new int[0];
            return SendTask(settings, payload, 400, 0.55, callback);
        }

        /// <summary>task=greeting：新一题/新一轮的开场白。</summary>
        public static IEnumerator RequestGreeting(AppSettings settings, Question q, TutorContext ctx, int questionIndex, int totalQuestions,
            int round, bool afterAdvance, string lastResult, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload
            {
                task = "greeting",
                questionIndex = questionIndex + 1,
                totalQuestions = totalQuestions,
                round = round,
                isLast = questionIndex >= totalQuestions - 1,
                afterAdvance = afterAdvance,
                lastResult = lastResult ?? ""
            };
            FillQuestion(payload, q, ctx);
            return SendTask(settings, payload, 200, 0.7, callback);
        }

        /// <summary>task=title_greeting：标题页气泡问候。</summary>
        public static IEnumerator RequestTitleGreeting(AppSettings settings, int round, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "title_greeting", round = round, totalQuestions = GameConfig.SessionQuestionCount };
            return SendTask(settings, payload, 120, 0.8, callback);
        }

        /// <summary>task=hint：小纸条提示内容 + 小焰接过纸条后的话。</summary>
        public static IEnumerator RequestHint(AppSettings settings, Question q, TutorContext ctx, int hintIndex, int hintsLeft, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "hint", hintIndex = hintIndex, hintsLeft = hintsLeft };
            FillQuestion(payload, q, ctx);
            payload.remainingPoints = BuildKeyPoints(q, ctx != null ? ctx.ProgressMask : 0, true);
            return SendTask(settings, payload, 360, 0.55, callback);
        }

        /// <summary>task=skip：跳过本题时小焰的话。</summary>
        public static IEnumerator RequestSkip(AppSettings settings, Question q, TutorContext ctx, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "skip" };
            FillQuestion(payload, q, ctx);
            payload.remainingPoints = BuildKeyPoints(q, ctx != null ? ctx.ProgressMask : 0, true);
            return SendTask(settings, payload, 200, 0.6, callback);
        }

        /// <summary>task=impatient：小情绪——隔一会儿没等到小老师说话，小焰不耐烦的催促。</summary>
        public static IEnumerator RequestImpatient(AppSettings settings, Question q, TutorContext ctx, int idleSeconds, int impatienceLevel, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "impatient", idleSeconds = idleSeconds, impatienceLevel = impatienceLevel };
            FillQuestion(payload, q, ctx);
            payload.remainingPoints = BuildKeyPoints(q, ctx != null ? ctx.ProgressMask : 0, true);
            return SendTask(settings, payload, 220, 0.65, callback);
        }

        /// <summary>task=auto_understand：v1.7 时间理解机制——妹妹待够约 1.5 分钟后自己悟出了一个关键点。</summary>
        public static IEnumerator RequestAutoUnderstand(AppSettings settings, Question q, TutorContext ctx, UnderstandEvent ev,
            Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload
            {
                task = "auto_understand",
                conceptIndex = ev != null ? ev.ConceptIndex : -1,
                conceptName = ev != null ? (ev.ConceptName ?? "") : "",
                understandCount = ev != null ? ev.UnderstandCount : 1,
                questionSeconds = ev != null ? Math.Round(ev.AtQuestionSeconds, 1) : GameConfig.UnderstandFirstSeconds,
                reachedThreshold = ev != null && ev.ReachedThreshold
            };
            FillQuestion(payload, q, ctx);
            payload.remainingPoints = BuildKeyPoints(q, ctx != null ? ctx.ProgressMask : 0, true);
            return SendTask(settings, payload, 240, 0.62, callback);
        }

        /// <summary>task=result：成绩单上“小焰说”的评语。</summary>
        public static IEnumerator RequestResult(AppSettings settings, SessionResult r, Action<TutorAIJson, string> callback)
        {
            var payload = new AiPayload { task = "result" };
            if (r != null)
            {
                payload.grade = GameConfig.GradeLetter(r.Grade);
                payload.gradeTitle = r.GradeTitle ?? "";
                payload.score = r.TotalPoints;
                payload.accuracy = r.Accuracy;
                payload.correctCount = r.CorrectCount;
                payload.totalCount = r.TotalCount;
                payload.timePoints = r.TimePoints;
                payload.elapsedSeconds = r.ElapsedSeconds;
                payload.penaltySeconds = r.PenaltySeconds;
                payload.maxCombo = r.MaxCombo;
                payload.scoldCount = r.ScoldCount;
                payload.hintsUsed = r.HintsUsed;
                payload.directOnlyCount = r.DirectOnlyCount;
                payload.skippedCount = r.SkippedCount;
                payload.mood = r.FinalEmotion != Emotion.Sad && r.FinalEmotion != Emotion.Pout ? 80 : 45;
                payload.failed = r.Failed;
                payload.failReason = r.Failed ? (r.FailReason == FailReason.Overtime ? "overtime" : (r.FailReason == FailReason.MoodDepleted ? "mood" : "")) : "";
                payload.failTitle = r.FailTitle ?? "";
                payload.difficulty = DifficultyRules.Clamp(r.Difficulty > 0 ? r.Difficulty : Persona.Difficulty);
                payload.difficultyName = DifficultyRules.Name(payload.difficulty);
                var wrong = new List<string>();
                var direct = new List<string>();
                var skipped = new List<string>();
                if (r.Records != null)
                {
                    for (int i = 0; i < r.Records.Count; i++)
                    {
                        QuestionRecord rec = r.Records[i];
                        string label = "第" + (i + 1) + "题 " + GameConfig.SubjectName(rec.Subject) + "·" + rec.Topic;
                        if (rec.Skipped) skipped.Add(label);
                        else if (!rec.IsCorrect) wrong.Add(label);
                        if (rec.DirectOnly) direct.Add(label);
                    }
                }
                payload.wrongTopics = wrong.ToArray();
                payload.directTopics = direct.ToArray();
                payload.skippedTopics = skipped.ToArray();
            }
            return SendTask(settings, payload, 260, 0.75, callback);
        }

        // ------------------------------------------------------------------
        // 内部工具
        // ------------------------------------------------------------------

        private static void FillQuestion(AiPayload payload, Question q, TutorContext ctx)
        {
            if (q == null) return;
            payload.subject = GameConfig.SubjectName(q.Subject);
            payload.topic = q.Topic ?? "";
            payload.question = q.Prompt ?? "";
            payload.correctAnswer = q.AnswerDisplay ?? "";
            payload.explanation = q.Explanation ?? "";
            payload.solveThreshold = DifficultyRules.ThresholdFor(q, Persona.Difficulty);
            payload.studentName = Persona.StudentName;
            payload.playerName = Persona.PlayerName;
            payload.difficulty = Persona.Difficulty;
            payload.difficultyName = DifficultyRules.Name(Persona.Difficulty);
            payload.personality = Persona.Personality;
            payload.personalityName = PersonalityRules.Name(Persona.Personality);
            int mask = ctx != null ? ctx.ProgressMask : 0;
            payload.keyPoints = BuildKeyPoints(q, mask, false);
            payload.currentProgress = ctx != null ? ctx.CurrentProgressWeight : 0;
            payload.mood = ctx != null ? ctx.Mood : GameConfig.InitialMood;
            payload.combo = ctx != null ? ctx.Combo : 0;
            payload.attempts = ctx != null ? ctx.Attempts : 0;
            payload.currentProgress = ctx != null ? ctx.CurrentProgressWeight : 0;
            if (ctx != null && ctx.RecentMessages != null) payload.recentMessages = ctx.RecentMessages.ToArray();
        }

        private static AiKeyPoint[] BuildKeyPoints(Question q, int progressMask, bool remainingOnly)
        {
            if (q == null || q.Concepts == null) return new AiKeyPoint[0];
            var list = new List<AiKeyPoint>();
            for (int i = 0; i < q.Concepts.Length; i++)
            {
                bool lit = (progressMask & (1 << i)) != 0;
                if (remainingOnly && lit) continue;
                list.Add(new AiKeyPoint
                {
                    index = i,
                    name = q.Concepts[i].Name ?? "",
                    nudge = q.Concepts[i].Nudge ?? "",
                    weight = Math.Max(1, q.Concepts[i].Weight),
                    lit = lit
                });
            }
            return list.ToArray();
        }

        private static IEnumerator SendTask(AppSettings settings, AiPayload payload, int maxTokens, double temperature, Action<TutorAIJson, string> callback)
        {
            if (settings != null && payload != null && payload.task != "result")
            {
                int g = GameConfig.ClampGrade(settings.grade);
                payload.gradeIndex = g;
                payload.gradeLabel = GameConfig.GradeName(g);
            }
            if (payload != null)
            {
                payload.studentName = Persona.StudentName;
                payload.playerName = Persona.PlayerName;
                payload.difficulty = Persona.Difficulty;
                payload.difficultyName = DifficultyRules.Name(Persona.Difficulty);
                payload.personality = Persona.Personality;
                payload.personalityName = PersonalityRules.Name(Persona.Personality);
            }
            string userContent = JsonUtility.ToJson(payload);
            var messages = new[]
            {
                new OnlineChatMessage { role = "system", content = BuildSystemPrompt(settings) },
                new OnlineChatMessage { role = "user", content = userContent }
            };
            // v2.0：单次回复长度与温度由设置里的“模型参数”控制（测试连接等特殊任务除外）
            int effMaxTokens = maxTokens;
            double effTemp = temperature;
            if (settings != null)
            {
                if (settings.aiMaxTokens > 0) effMaxTokens = settings.aiMaxTokens;
                if (settings.aiTemperature > 0.0) effTemp = settings.aiTemperature;
            }
            yield return SendChat(settings, messages, effMaxTokens, effTemp, delegate(string content, string error)
            {
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.Log("[AI] task=" + payload.task + " failed: " + error);
                    callback(null, error);
                    return;
                }
                TutorAIJson parsed;
                string parseError;
                if (TryParseTutorJson(content, out parsed, out parseError))
                {
                    callback(parsed, "");
                }
                else
                {
                    Debug.Log("[AI] task=" + payload.task + " json parse failed: " + parseError + " || content=" + (content ?? "<null>"));
                    callback(null, "模型返回格式无法解析：" + parseError);
                }
            });
        }

        private class ChatOutcome
        {
            public long code;
            public string text = "";
            public bool viaRelay;
            public bool relayMissing;
            public string transportError;
        }

        private static IEnumerator PostChat(string url, string json, string apiKey, string upstream, int timeoutSec, bool isRelay, ChatOutcome outcome)
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            using (var request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                if (!string.IsNullOrEmpty(apiKey)) request.SetRequestHeader("Authorization", "Bearer " + apiKey);
                if (isRelay) request.SetRequestHeader("X-Ai-Upstream", upstream);
                request.timeout = timeoutSec;
                yield return request.SendWebRequest();

                outcome.code = request.responseCode;
                outcome.text = request.downloadHandler != null ? request.downloadHandler.text : "";
                if (isRelay)
                {
                    string flag = request.GetResponseHeader("X-Jmm-Relay");
                    outcome.viaRelay = flag == "1";
                    if (!outcome.viaRelay && (outcome.code == 404 || outcome.code == 405 || outcome.code == 501 || outcome.code == 0))
                    {
                        outcome.relayMissing = true;
                        yield break;
                    }
                }
                if (request.result != UnityWebRequest.Result.Success && outcome.code < 400)
                {
                    outcome.transportError = string.IsNullOrEmpty(request.error) ? "网络请求失败" : request.error;
                }
                else
                {
                    outcome.transportError = null;
                }
            }
        }

        private static IEnumerator SendChat(AppSettings settings, OnlineChatMessage[] messages, int maxTokens, double temperature, Action<string, string> callback)
        {
            if (settings == null || string.IsNullOrEmpty(settings.endpoint) || !ProviderCatalog.IsReady(settings.endpoint, settings.model, settings.apiKey))
            {
                callback(null, "AI 接口配置不完整（需要接口地址、模型；非本机接口还需要 API Key）。");
                yield break;
            }
            string endpoint;
            try
            {
                endpoint = BuildEndpoint(settings.endpoint);
            }
            catch (Exception ex)
            {
                callback(null, "接口地址无效：" + ex.Message);
                yield break;
            }
            Uri uri;
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                callback(null, "接口地址需要以 http:// 或 https:// 开头。");
                yield break;
            }

            var reqBody = new OnlineChatRequest
            {
                model = settings.model.Trim(),
                messages = messages,
                max_tokens = maxTokens,
                temperature = temperature,
                top_p = settings.aiTopP > 0.0 ? settings.aiTopP : 0.9
            };
            string json = JsonUtility.ToJson(reqBody);

            // 网页版本地服务器（serve-webgl.ps1）自带同源转发 /api/ai/chat，绕过浏览器 CORS；
            // 如果当前页面不是通过本地服务器打开（或被部署到静态托管），则直接请求接口。
            string relay = RelayUrlIfLocal(settings);
            if (!string.IsNullOrEmpty(relay))
            {
                var relayOutcome = new ChatOutcome();
                yield return PostChat(relay, json, settings.apiKey.Trim(), endpoint, 30, true, relayOutcome);
                if (!relayOutcome.relayMissing)
                {
                    DeliverChatOutcome(relayOutcome, callback);
                    yield break;
                }
            }

            var outcome = new ChatOutcome();
            yield return PostChat(endpoint, json, settings.apiKey.Trim(), "", 30, false, outcome);
            DeliverChatOutcome(outcome, callback);
        }

        private static string RelayUrlIfLocal(AppSettings settings)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (settings == null || !settings.webRelay) return "";
            try
            {
                string abs = Application.absoluteURL;
                if (string.IsNullOrEmpty(abs)) return "";
                Uri page;
                if (!Uri.TryCreate(abs, UriKind.Absolute, out page)) return "";
                if (page.Scheme != "http" && page.Scheme != "https") return "";
                if (!page.IsLoopback) return "";
                return page.Scheme + "://" + page.Authority + "/api/ai/chat";
            }
            catch
            {
                return "";
            }
#else
            return "";
#endif
        }

        private static void DeliverChatOutcome(ChatOutcome o, Action<string, string> callback)
        {
            if (!string.IsNullOrEmpty(o.transportError))
            {
                string m0 = "网络请求失败：" + Shorten(o.transportError, 100);
                Debug.Log("[AI] chat failed: " + m0);
                callback(null, m0);
                return;
            }
            string text = o.text ?? "";
            if (o.code < 200 || o.code >= 300)
            {
                string msg = ExtractErrorMessage(text);
                if (string.IsNullOrEmpty(msg)) msg = ExtractPlainError(text);
                if (string.IsNullOrEmpty(msg)) msg = "请求被拒绝";
                string m1 = "HTTP " + o.code + "：" + Shorten(msg, 140);
                Debug.Log("[AI] chat failed: " + m1);
                callback(null, m1);
                return;
            }
            OnlineChatResponse parsed = null;
            try
            {
                parsed = JsonUtility.FromJson<OnlineChatResponse>(text);
            }
            catch (Exception ex)
            {
                string m2 = "响应 JSON 解析失败：" + ex.Message;
                Debug.Log("[AI] chat failed: " + m2 + " || body=" + Shorten(text, 300));
                callback(null, m2);
                return;
            }
            if (parsed != null && parsed.error != null && !string.IsNullOrEmpty(parsed.error.message))
            {
                string m3 = "接口返回错误：" + Shorten(parsed.error.message, 140);
                Debug.Log("[AI] chat failed: " + m3);
                callback(null, m3);
                return;
            }
            if (parsed == null || parsed.choices == null || parsed.choices.Length == 0 || parsed.choices[0].message == null)
            {
                Debug.Log("[AI] chat failed: 响应中没有 choices[0].message || body=" + Shorten(text, 300));
                callback(null, "响应中没有 choices[0].message。");
                return;
            }
            callback(parsed.choices[0].message.content ?? "", "");
        }

        public static bool TryParseTutorJson(string content, out TutorAIJson parsed, out string error)
        {
            parsed = null;
            error = "";
            if (string.IsNullOrEmpty(content))
            {
                error = "内容为空";
                return false;
            }
            string s = content.Trim();
            if (s.StartsWith("```"))
            {
                int firstBreak = s.IndexOf('\n');
                if (firstBreak > 0) s = s.Substring(firstBreak + 1);
                int fence = s.LastIndexOf("```", StringComparison.Ordinal);
                if (fence >= 0) s = s.Substring(0, fence);
                s = s.Trim();
            }
            int left = s.IndexOf('{');
            int right = s.LastIndexOf('}');
            if (left >= 0 && right > left) s = s.Substring(left, right - left + 1);
            try
            {
                parsed = JsonUtility.FromJson<TutorAIJson>(s);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            if (parsed == null || string.IsNullOrEmpty(parsed.reply))
            {
                error = "缺少 reply 字段";
                parsed = null;
                return false;
            }
            parsed.reply = parsed.reply.Trim();
            parsed.emotion = (parsed.emotion ?? "").Trim().ToLowerInvariant();
            parsed.verdict = (parsed.verdict ?? "").Trim().ToLowerInvariant();
            parsed.tip = (parsed.tip ?? "").Trim();
            parsed.hintText = (parsed.hintText ?? "").Trim();
            parsed.draft = (parsed.draft ?? "").Trim();
            if (parsed.hitPoints == null) parsed.hitPoints = new int[0];
            if (parsed.understanding < 0) parsed.understanding = 0;
            if (parsed.understanding > 100) parsed.understanding = 100;
            if (parsed.reply.Length > 150) parsed.reply = parsed.reply.Substring(0, 148) + "…";
            if (parsed.tip.Length > 60) parsed.tip = parsed.tip.Substring(0, 58) + "…";
            if (parsed.hintText.Length > 90) parsed.hintText = parsed.hintText.Substring(0, 88) + "…";
            if (parsed.draft.Length > 60) parsed.draft = parsed.draft.Substring(0, 58) + "…";
            return true;
        }

        private static string ExtractErrorMessage(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            try
            {
                OnlineChatResponse resp = JsonUtility.FromJson<OnlineChatResponse>(text);
                if (resp != null && resp.error != null && !string.IsNullOrEmpty(resp.error.message)) return resp.error.message;
            }
            catch { }
            string trimmed = text.Trim();
            if (trimmed.StartsWith("{") || trimmed.StartsWith("<")) return "";
            return trimmed;
        }

        private static string ExtractPlainError(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Trim();
            if (t.StartsWith("<")) return "";
            return t.Length > 160 ? t.Substring(0, 158) + "…" : t;
        }

        private static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.Length <= max) return s;
            return s.Substring(0, max - 1) + "…";
        }
    }
}