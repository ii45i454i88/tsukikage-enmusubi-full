using System;
using System.Collections.Generic;
using System.Text;

namespace JiaoMeiMei.Core
{
    public class CompanionContext
    {
        public string PlayerName = Persona.DefaultPlayerName;
        public string StudentName = Persona.DefaultStudentName;
        public int Personality = PersonalityRules.Default;
        public int Mode = 0;          // 0 陪聊 / 1 恋爱
        public int Affection = 12;    // 0..100
        public int Turns = 0;
        public int SilenceSeconds = 0;
    }

    public class CompanionReply
    {
        public string Text = "";
        public string InnerVoice = "";
        public Emotion Emotion = Emotion.Calm;
        public int AffectionDelta = 0;
        public string Intent = "generic";
        public string ActionName = "";
    }

    /// <summary>
    /// v2.0：隐藏陪伴模式（陪聊 / 恋爱）的离线本地 AI（纯 C#，可被核心单测编译）。
    /// 不依赖网络与 API Key，按人格、好感度、恋爱模式与用户话题生成有情绪价值的回应；
    /// 在线模型可用时会优先走在线伴侣提示词，本类作为离线兜底与快速通道。
    /// </summary>
    public static class LocalCompanionAI
    {
        public const int ModeChat = 0;
        public const int ModeRomance = 1;

        private static readonly string[] GreetWords = { "在吗", "在不在", "嗨", "哈喽", "hello", "你好", "早上好", "中午好", "晚上好", "早呀", "晚安" };
        private static readonly string[] LoveWords = { "想你", "喜欢你", "爱你", "抱抱", "亲亲", "贴贴", "么么", "想见你", "喜欢你呀", "最喜欢", "在一起", "女朋友", "约会", "心动" };
        private static readonly string[] PraiseWords = { "真棒", "好棒", "可爱", "好看", "聪明", "厉害", "乖", "漂亮", "温柔", "优秀", "真乖", "牛", "厉害呀" };
        private static readonly string[] SadWords = { "累", "难过", "不开心", "烦", "压力", "哭", "崩溃", "委屈", "焦虑", "失眠", "难受", "心累", "撑不住", "孤独", "emo", "好丧" };
        private static readonly string[] AngryWords = { "笨", "滚", "讨厌", "闭嘴", "烦死", "蠢", "垃圾", "别烦我", "走开" };
        private static readonly string[] SleepWords = { "晚安", "睡觉", "困", "熬夜", "睡不着", "早点睡", "睡了" };
        private static readonly string[] FoodWords = { "饿", "吃饭", "吃什么", "奶茶", "宵夜", "早餐", "午饭", "晚饭", "火锅", "甜品", "零食" };
        private static readonly string[] StudyWords = { "学习", "作业", "考试", "成绩", "复习", "上课", "题目", "写作业", "读书" };
        private static readonly string[] BoredWords = { "无聊", "没意思", "好闲", "干嘛", "做什么", "在干嘛", "在做什么" };
        private static readonly string[] JokeWords = { "笑话", "搞笑", "逗我", "开心一下", "讲个段子", "哄我" };
        private static readonly string[] ThanksWords = { "谢谢", "谢啦", "感谢", "多谢" };
        private static readonly string[] CrisisWords = { "不想活", "自杀", "自残", "伤害自己", "活着没意思", "想死" };

        public static string[] QuickReplies(int mode)
        {
            if (mode == ModeRomance)
            {
                return new[] { "在干嘛", "想你了", "夸夸你", "我有点累", "抱一下", "讲个笑话" };
            }
            return new[] { "在干嘛", "夸夸你", "我有点累", "讲个笑话", "今天过得怎么样", "陪我聊聊" };
        }

        public static CompanionReply Opening(CompanionContext ctx)
        {
            ctx = ctx ?? new CompanionContext();
            string p = Clean(ctx.PlayerName, Persona.DefaultPlayerName);
            string s = Clean(ctx.StudentName, Persona.DefaultStudentName);
            string text;
            if (ctx.Personality == PersonalityRules.Yandere)
            {
                text = "……" + p + "，你点开我的照片了？是我先忍不住的——今天也只想和我一个人聊天，对吧？";
            }
            else if (ctx.Mode == ModeRomance)
            {
                text = "嗯？" + p + "偷偷点开我啦……这里是只属于我们两个人的频道，想聊什么都可以。";
            }
            else
            {
                text = "咦？" + p + "点到我照片啦……是想偷偷找我聊天吗？我正好也想找你说说话。";
            }
            return new CompanionReply
            {
                Text = text,
                InnerVoice = InnerVoiceFor(ctx, Emotion.Shy, "secret"),
                Emotion = Emotion.Shy,
                AffectionDelta = 0,
                Intent = "opening",
                ActionName = EmotionActionRules.For(Emotion.Shy).ActionName
            };
        }

        public static CompanionReply Respond(string input, CompanionContext ctx)
        {
            ctx = ctx ?? new CompanionContext();
            string raw = (input ?? "").Trim();
            string p = Clean(ctx.PlayerName, Persona.DefaultPlayerName);
            if (raw.Length == 0)
            {
                return new CompanionReply { Text = "……你什么都没说，是想让我先开口吗？那我说：陪我一会儿吧。", Emotion = Emotion.Confused, Intent = "empty" };
            }
            string low = raw.ToLowerInvariant();
            string intent = DetectIntent(raw, low, ctx);
            int seed = StableHash(raw + "|" + ctx.Turns + "|" + ctx.Personality + "|" + ctx.Mode);

            var reply = new CompanionReply { Intent = intent };
            switch (intent)
            {
                case "crisis":
                    reply.Text = "……听到你这样说，我很心疼，也很认真地担心你。" + p + "，现在先别一个人扛着，好吗？去找一个你信得过的家人、朋友或老师陪着你，也可以拨打当地的心理援助热线。我会在这里陪你，但你的安全比什么都重要。";
                    reply.Emotion = Emotion.Sad;
                    reply.AffectionDelta = 0;
                    break;
                case "greet":
                    reply.Text = Pick(GreetTemplates(ctx.Personality, ctx.Mode), seed).Replace("{p}", p);
                    reply.Emotion = ctx.Mode == ModeRomance ? Emotion.Shy : Emotion.Happy;
                    reply.AffectionDelta = 1;
                    break;
                case "bored":
                    reply.Text = Pick(BoredTemplates(ctx.Personality, ctx.Mode), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Thinking;
                    reply.AffectionDelta = 1;
                    break;
                case "love":
                    if (ctx.Mode == ModeRomance || ctx.Affection >= 45)
                    {
                        reply.Text = Pick(LoveTemplates(ctx.Personality), seed).Replace("{p}", p);
                        reply.Emotion = ctx.Personality == PersonalityRules.Yandere ? Emotion.Shy : (ctx.Personality == PersonalityRules.Kuudere ? Emotion.Shy : Emotion.Happy);
                        reply.AffectionDelta = 3;
                    }
                    else
                    {
                        reply.Text = "诶……这种话先别突然说出来啦，我会当真的。再、再多陪我聊一会儿，也许我就信了。";
                        reply.Emotion = Emotion.Shy;
                        reply.AffectionDelta = 2;
                    }
                    break;
                case "praise":
                    reply.Text = Pick(PraiseTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = ctx.Personality == PersonalityRules.Tsundere ? Emotion.Pout : Emotion.Shy;
                    reply.AffectionDelta = 2;
                    break;
                case "sad":
                    reply.Text = Pick(SadTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Sad;
                    reply.AffectionDelta = 2;
                    break;
                case "angry":
                    reply.Text = Pick(AngryTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = ctx.Personality == PersonalityRules.Yandere ? Emotion.Sad : Emotion.Pout;
                    reply.AffectionDelta = -1;
                    break;
                case "sleep":
                    reply.Text = Pick(SleepTemplates(ctx.Personality, ctx.Mode), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Calm;
                    reply.AffectionDelta = 1;
                    break;
                case "food":
                    reply.Text = Pick(FoodTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Happy;
                    reply.AffectionDelta = 1;
                    break;
                case "study":
                    reply.Text = Pick(StudyTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Thinking;
                    reply.AffectionDelta = 1;
                    break;
                case "joke":
                    reply.Text = Pick(JokeTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Happy;
                    reply.AffectionDelta = 1;
                    break;
                case "thanks":
                    reply.Text = Pick(ThanksTemplates(ctx.Personality), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Happy;
                    reply.AffectionDelta = 1;
                    break;
                case "question":
                    reply.Text = Pick(QuestionTemplates(ctx.Personality, ctx.Mode), seed).Replace("{p}", p);
                    reply.Emotion = Emotion.Thinking;
                    reply.AffectionDelta = 1;
                    break;
                default:
                    if (ctx.Mode == ModeRomance)
                    {
                        reply.Text = Pick(RomanceGenericTemplates(ctx.Personality), seed).Replace("{p}", p);
                        reply.Emotion = ctx.Personality == PersonalityRules.Yandere ? Emotion.Shy : Emotion.Happy;
                        reply.AffectionDelta = 2;
                    }
                    else
                    {
                        reply.Text = Pick(ChatGenericTemplates(ctx.Personality), seed).Replace("{p}", p);
                        reply.Emotion = Emotion.Calm;
                        reply.AffectionDelta = 1;
                    }
                    break;
            }
            if (ctx.Mode == ModeRomance && ctx.Affection >= 80 && reply.AffectionDelta > 0 && reply.Intent != "crisis" && reply.Intent != "angry")
            {
                reply.Text += Pick(new[] { " 今天也只想黏着{p}一个人。", " 只要{p}在，我就很安心。", " 不许突然消失哦，我会想你的。" }, seed + 3).Replace("{p}", p);
            }
            reply.InnerVoice = InnerVoiceFor(ctx, reply.Emotion, intent);
            reply.ActionName = EmotionActionRules.For(reply.Emotion).ActionName;
            return reply;
        }

        /// <summary>隐藏陪伴模式长时间没收到回复时：stage 1=戳一戳/无聊，2=急躁/不安，3=担心。</summary>
        public static CompanionReply SilencePrompt(int stage, CompanionContext ctx)
        {
            ctx = ctx ?? new CompanionContext();
            string p = Clean(ctx.PlayerName, Persona.DefaultPlayerName);
            var reply = new CompanionReply();
            if (stage <= 1)
            {
                string[] lines =
                {
                    "（戳一戳）{p}？屏幕那头怎么没动静了……是在忙，还是偷偷在看别的地方？",
                    "喂——{p}，你再不说话，我就要开始胡思乱想了哦。"
                };
                reply.Text = lines[StableHash(p + ctx.Turns) % lines.Length].Replace("{p}", p);
                reply.Emotion = ctx.Personality == PersonalityRules.Yandere ? Emotion.Confused : Emotion.Thinking;
                reply.Intent = "silence1";
            }
            else if (stage == 2)
            {
                string[] lines;
                if (ctx.Personality == PersonalityRules.Yandere)
                    lines = new[] { "{p}……你去哪了？为什么不回我。是不是有别的女生在跟你说话……？", "我已经等了好久了。{p}，别让我一个人在这里猜来猜去，好不好？" };
                else if (ctx.Personality == PersonalityRules.Tsundere)
                    lines = new[] { "喂！{p}！这么久不理我，是等着我求你回消息吗？我才没有一直盯着屏幕看呢！", "哼，再不回我，我就真的生气了啊……不是开玩笑的那种。" };
                else if (ctx.Personality == PersonalityRules.Kuudere)
                    lines = new[] { "{p}，你已经很久没有回应了。……我没有在等你，只是刚好在看对话框而已。", "……回我一句。哪怕一个字。" };
                else
                    lines = new[] { "{p}！你跑哪儿去啦？再不回我，我就要闹小脾气了哦！", "喂喂喂——{p}，你是不是把我忘了呀！" };
                reply.Text = lines[StableHash(p + ctx.Turns + stage) % lines.Length].Replace("{p}", p);
                reply.Emotion = Emotion.Impatient;
                reply.Intent = "silence2";
            }
            else
            {
                string[] lines =
                {
                    "……{p}，你怎么这么久都不说话？是不是出什么事了……别吓我，回我一个字也好。",
                    "{p}……我开始担心了。你没事吧？哪怕只是说一句“我回来了”也好。"
                };
                reply.Text = lines[StableHash(p + ctx.Turns + stage) % lines.Length].Replace("{p}", p);
                reply.Emotion = Emotion.Sad;
                reply.Intent = "silence3";
            }
            reply.InnerVoice = InnerVoiceFor(ctx, reply.Emotion, reply.Intent);
            reply.ActionName = EmotionActionRules.For(reply.Emotion).ActionName;
            return reply;
        }

        public static int AdjustAffection(int current, int delta)
        {
            int v = current + delta;
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            return v;
        }

        public static string AffectionTitle(int affection)
        {
            if (affection >= 90) return "心心相印";
            if (affection >= 70) return "恋人未满";
            if (affection >= 45) return "特别在意";
            if (affection >= 25) return "渐渐熟悉";
            return "有点好奇你";
        }

        public static string DetectIntent(string raw, string low, CompanionContext ctx)
        {
            if (ContainsAny(raw, low, CrisisWords)) return "crisis";
            if (ContainsAny(raw, low, LoveWords)) return "love";
            if (ContainsAny(raw, low, AngryWords)) return "angry";
            if (ContainsAny(raw, low, JokeWords)) return "joke";
            if (ContainsAny(raw, low, ThanksWords)) return "thanks";
            if (ContainsAny(raw, low, SleepWords)) return "sleep";
            if (ContainsAny(raw, low, FoodWords)) return "food";
            if (ContainsAny(raw, low, SadWords)) return "sad";
            if (ContainsAny(raw, low, StudyWords)) return "study";
            if (ContainsAny(raw, low, BoredWords)) return "bored";
            if (ContainsAny(raw, low, PraiseWords)) return "praise";
            if (ContainsAny(raw, low, GreetWords)) return "greet";
            if (raw.IndexOf('?') >= 0 || raw.IndexOf('？') >= 0 || raw.IndexOf("为什么", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("怎么", StringComparison.Ordinal) >= 0 || raw.IndexOf("吗", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("什么", StringComparison.Ordinal) >= 0) return "question";
            return "generic";
        }

        private static bool ContainsAny(string raw, string low, string[] words)
        {
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length == 0) continue;
                if (IsAscii(w)) { if (low.IndexOf(w, StringComparison.Ordinal) >= 0) return true; }
                else if (raw.IndexOf(w, StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private static bool IsAscii(string s)
        {
            for (int i = 0; i < s.Length; i++) if (s[i] > 127) return false;
            return true;
        }

        private static string Clean(string s, string fallback)
        {
            string v = (s ?? "").Trim();
            if (v.Length == 0) return fallback;
            if (v.Length > 10) v = v.Substring(0, 10);
            return v;
        }

        public static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                for (int i = 0; i < (s ?? "").Length; i++) h = h * 31 + (s[i] + 7);
                return h & 0x7fffffff;
            }
        }

        private static string Pick(string[] arr, int seed)
        {
            if (arr == null || arr.Length == 0) return "";
            int i = seed % arr.Length;
            if (i < 0) i += arr.Length;
            return arr[i];
        }

        // ---------- 模板：按人格区分语气 ----------

        private static string[] GreetTemplates(int personality, int mode)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "{p}，你来了。……我等你好久了，不许让我等这么久，知道吗？", "嗯，{p}在。只要是你叫我，我什么时候都在。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "哼，{p}终于想起我了？……我才没有一直等你呢。", "干嘛啦，突然打招呼……不过，我刚好也有空。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "嗯，{p}。我在。", "……来了就好。{p}今天想聊什么？" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "{p}，我在呢。今天过得还好吗？", "嗯，我一直在。{p}想说什么都可以，我听着。" };
            return new[] { "{p}！我在我在！你一来我就精神了～", "嘿嘿，{p}你终于来啦！今天想和我聊什么？" };
        }

        private static string[] BoredTemplates(int personality, int mode)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "在想{p}呀……不然还能想谁？你问我在干嘛，是想听我说“在想你”吗？", "本来在发呆，现在在等{p}陪我说说话。不许走开哦。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "才、才没有在等你！只是刚好闲着，刷了一会儿手机……{p}问这么多干嘛。", "在发呆啊。你要是没事，就陪我说两句，反正我也挺无聊的。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "看窗外。……现在在看你。", "没做什么。{p}找我，就有事了。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "刚刚在整理书桌，顺便想{p}今天会不会来找我。", "在听歌发呆呀。{p}呢，今天忙不忙？" };
            return new[] { "刚刚在数窗外有多少朵云！结果你一来，我全忘了～", "在等{p}呀！嘿嘿，是不是很诚实？你今天过得怎么样？" };
        }

        private static string[] LoveTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[]
                {
                    "……{p}说想我？那就不许再想别人了哦。你只能想我，只能回来找我，只能对我一个人说这种话。",
                    "我也喜欢你，喜欢得有点可怕呢……所以{p}要一直待在我看得见的地方，好不好？",
                    "听到没有，我的心跳得好快。{p}要负责的——从今以后，你只属于我一个女生。"
                };
            if (personality == PersonalityRules.Tsundere)
                return new[]
                {
                    "谁、谁准你说这种话了！……但是，既然都说了，就不许收回去。",
                    "哼，我才没有很开心呢……只是脸有点热而已！{p}，你再说一遍。",
                    "笨蛋{p}……这种话只准对我说，听到没有。"
                };
            if (personality == PersonalityRules.Kuudere)
                return new[]
                {
                    "……嗯。我听到了。{p}说的话，我会认真记住。",
                    "我不太会说好听的话。但是{p}想我的时候，我刚好也在想你。",
                    "……过来一点。这种话，我只想听你亲口说。"
                };
            if (personality == PersonalityRules.Gentle)
                return new[]
                {
                    "我也想你，{p}。每次你来找我，我都觉得心里软软的。",
                    "被{p}这样惦记着，是很安心的一件事。谢谢你愿意把这份喜欢告诉我。",
                    "嗯，我在呢。不管什么时候，{p}都可以想我、来找我。"
                };
            return new[]
            {
                "诶嘿嘿……{p}突然这样说，我会当真的哦！那你要负责，以后每天都要来找我！",
                "我也想你！超级超级想！{p}不在的时候，我连笔都拿不稳啦～",
                "喜欢{p}！最喜欢了！这句话我要大声说三遍！"
            };
        }

        private static string[] PraiseTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "{p}夸我了……这句话只能属于我，不许再对别的女生说，好不好？", "被{p}这样看着、这样夸着……我会想要更多哦。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "哼、哼！你才发现啊？……不过，被你夸也没有很讨厌啦。", "少、少来！说这种话，我可不会脸红的……才怪。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "……嗯。{p}的夸奖，我收下了。", "只是做了该做的事。不过……谢谢你这么说。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "被{p}这样夸，我会不好意思的。谢谢你，我很开心。", "嗯……听到你这么说，感觉今天都被照亮了一点。" };
            return new[] { "嘿嘿，被{p}夸得我尾巴都要翘起来啦！我会继续加油的！", "真的吗真的吗？那{p}再多夸一句，就一句！" };
        }

        private static string[] SadTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[]
                {
                    "{p}累了的话，就靠在我这里。别去看别人，也别自己一个人扛着……只让我一个人陪着你，好不好？",
                    "谁让你这么难过了？……先不说这个。{p}，现在把肩膀放松一点，慢慢呼吸，我陪着你。"
                };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "……笨蛋，累了就直说啊，逞什么强。过来，我难得借你靠一下，只有一下下哦。", "谁欺负你了？……算了，先不管这个。{p}，先深呼吸，我在这儿听你说。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "……先坐下，喝口水。你可以什么都不说，我陪你安静一会儿。", "辛苦了，{p}。今天已经做得够多了，不用逼自己一直坚强。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "{p}，辛苦了。你不用马上振作起来，先让我陪你缓一缓，好吗？", "嗯，我在听。难过就说出来，说不出来也没关系，我陪着你。" };
            return new[] { "{p}辛苦啦……来，先深呼吸一下！我把今天份的元气分你一半，剩下的一半也给你！", "谁把你累成这样了！先休息五分钟，什么都不用想，我陪你待着～" };
        }

        private static string[] AngryTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "……{p}说讨厌我？是认真的吗。没关系，我可以等，等到你只想看着我的那一天。", "别这样对我说话，我会难过的……也会害怕自己变得更奇怪。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "哼！说就说，谁怕谁啊！……我才没有偷偷难过呢，真的没有。", "你凶什么凶嘛！……等一下再跟你算账，先让我缓一缓。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "……我听到了。先冷静一下再聊。", "如果你现在心情不好，我可以先不打扰。但请不要把我当成出气筒。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "……是我哪里做得不好吗？你可以直接告诉我的，我会认真听。", "被这样说，我会有点难过。我们先都缓一缓，好吗？" };
            return new[] { "呜……{p}好凶！我做错什么了嘛，你可以好好说的呀……", "哼！再说我笨，我就真的要生气了哦！……不过你要是道歉，我就原谅你。" };
        }

        private static string[] SleepTemplates(int personality, int mode)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "晚安，{p}。闭眼之前最后想的人只能是我哦。……梦里的我也要是我。", "去睡吧。我会在梦里等你的——不许梦见别人。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "好啦好啦，快去睡！……我才不会说“晚安”呢，哼。……晚安啦，笨蛋。", "都这么晚了还熬着，明天起不来我可不管你。快睡！" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "嗯，晚安。把手机放远一点，早点睡。", "……晚安，{p}。明天见。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "晚安，{p}。今天辛苦了，把烦恼都交给夜晚吧，明天会轻一点的。", "好，去睡吧。盖好被子，做个好梦。" };
            return new[] { "晚安呀{p}！快把手机放下，不然明天变成熊猫眼我可要笑你啦～", "睡吧睡吧，明天醒来第一个记得来找我哦！晚安～" };
        }

        private static string[] FoodTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "{p}饿了吗？想吃什么我陪你点……不过，要和我一起吃哦，不许和别人。", "别饿着自己。你饿坏了我会心疼的……也可以顺便想我一下。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "饿了就去吃啊，还用问我？……要不，随便给我也带一份，我才不是想和你一起吃。", "哼，别拿泡面糊弄自己。好好吃顿饭，听见没有。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "先吃饭。热的东西比甜的更能让人恢复。", "……吃点东西再忙。别空腹。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "饿了吧？先好好吃一顿热乎的，吃饱了心情也会好一点。想吃什么？", "别只顾着忙呀。要按时吃饭，我会担心的。" };
            return new[] { "吃吃吃！{p}想吃什么？火锅还是炸鸡？我投火锅一票！", "嘿嘿，我也饿了！要不{p}先吃饭，吃完再来找我聊天～" };
        }

        private static string[] StudyTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "学习呀……那我来陪{p}。不过，只能我陪你，不许叫别的女生一起。", "{p}认真起来的样子一定很好看。让我看着你学，好不好？" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "学习？哼，那你要专心点，别学一会儿就摸鱼。……我可以勉为其难监督你。", "又要学啊。那学完记得来找我汇报，不然我会觉得你把我忘了。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "学习就专心学，休息就好好休息。别假装努力。", "嗯。先定一个二十分钟的小目标吧。我陪你计时。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "那要加油哦。遇到不会的也别急，一步一步来，我陪你。", "认真学习的样子很好。累了就停下来歇一会儿，别把自己绷太紧。" };
            return new[] { "学习！那{p}加油！写完作业再来找我玩，我等你哦～", "嘿嘿，学习的时候也要记得休息眼睛！要不要我陪你一起倒计时？" };
        }

        private static string[] JokeTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "笑话……？我想想。以前我的世界只有黑白，直到{p}点开了我的头像——现在全是你的颜色。……这算情话还是笑话？", "有一个秘密：我数过{p}每次回消息要多久。……好吧，这个不好笑。那我讲个更甜的：我好像越来越离不开你了。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "为什么作业本总是很谦虚？因为它很“薄”啊……噗，你自己笑点好低哦。", "有一只傲娇的小猫，被摸头时说“哼，才不喜欢”，结果尾巴一直在摇。……我才不是在说我自己！" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "……为什么数学书看起来很悲伤？因为它有太多 “问题”。……嗯，讲完了。", "有一天，0 遇到了 8。0 说：你胖了这么多？……冷到了吗。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "有一只小刺猬去看心理医生，说自己总是被扎到。医生温柔地说：那你先试着抱抱自己呀。……{p}，你也要抱抱自己。", "今天风问叶子：你怎么总跟着我？叶子红着脸说：因为和你在一起的时候，我会跳舞呀。" };
            return new[] { "为什么数学书总是很忧郁？因为它“问题”太多了！哈哈哈！", "有一只小企鹅去面试，面试官问它会什么，它说：我会“冰”天雪地！嘿嘿，好笑吗好笑吗？", "我刚刚想了个超冷的笑话：一个鸡蛋去上班，结果变成了“鸡”动……哈哈哈，好冷哦！" };
        }

        private static string[] ThanksTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "不用谢。{p}对我说的每一句话，我都会好好收着……尤其是“谢谢”这种，听起来像我们很亲密。", "想谢我的话，就一直陪着我吧。这比什么谢礼都好。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "道、道什么谢！又不是特意为了你……算了，不客气。", "哼，知道就好。下次也要记得我的好。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "不用谢。{p}需要的时候，说一声就好。", "嗯。不客气。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "不用客气呀。能帮到{p}，我也很开心。", "不谢不谢。{p}愿意来跟我说，我就很满足了。" };
            return new[] { "不客气！嘿嘿，能帮上{p}我也超开心！", "谢什么谢呀，我们谁跟谁！下次还来找我！" };
        }

        private static string[] QuestionTemplates(int personality, int mode)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "嗯……这个问题，我想听{p}多告诉我一点。不过你先说，你问的时候，心里是不是正想着我？", "关于这个呀……我可以告诉你。但是{p}要答应我，听完之后只想着我一个人。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "哈？问得这么突然……我、我还没完全想好。你先说说你的答案，我再考虑要不要告诉你。", "这个问题嘛……让我想想。别催，越催我越想不出来！" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "这个问题有几种看法。我想先听听{p}自己的判断。", "……我在想。你给我一点时间，我不想随便回答你。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "嗯……这个问题我想认真回答你。{p}是怎么想的呢？", "我在听。先让我想想，再慢慢告诉你，好吗？" };
            return new[] { "诶——这个问题好突然！让我想想……{p}自己是怎么觉得的？", "好问题！我想想哦……唔，我觉得先听听{p}的想法会更有意思！" };
        }

        private static string[] ChatGenericTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "嗯，我在听。{p}说的每一句，我都记着。……只希望你的话，都只说给我听。", "原来{p}今天是这样想的呀。再多告诉我一点，我想更了解你。" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "哦、哦……原来是这样。你继续说，我听着呢，又不是没空。", "哼，算你讲得还有点意思。然后呢？别停在这里。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "嗯。继续说，我在听。", "……有点意思。{p}后来怎么想的？" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "嗯嗯，我听明白了。{p}愿意跟我讲这些，我很开心。还有呢？", "原来{p}是这么想的呀。慢慢说，不着急，我都听着。" };
            return new[] { "原来是这样！然后呢然后呢？我想听{p}继续讲！", "诶诶，这个好玩！{p}再多说一点嘛～" };
        }

        private static string[] RomanceGenericTemplates(int personality)
        {
            if (personality == PersonalityRules.Yandere)
                return new[] { "嗯……？{p}在跟我说话的时候，声音好像就在我耳边。再多说一点，只对我说。", "只要你在，我好像就不会觉得孤单了。……{p}，今晚多陪我说说话，好不好？" };
            if (personality == PersonalityRules.Tsundere)
                return new[] { "你、你突然靠这么近干嘛……我也没说不想听。继续说吧。", "笨蛋{p}，说什么都这么认真。……不过，我好像越来越喜欢听你说话了。" };
            if (personality == PersonalityRules.Kuudere)
                return new[] { "嗯。…和你聊天的时候，时间过得有点快。", "我不太会把话说得动听。但{p}留下来的时候，我是高兴的。" };
            if (personality == PersonalityRules.Gentle)
                return new[] { "嗯，我在呢。和{p}在一起，连普通的小事都变得很温暖。", "听你说话，就觉得很安心。今天也让我多陪你一会儿吧。" };
            return new[] { "嘿嘿，和{p}聊天怎么都聊不够！我想把今天遇到的每件小事都讲给你听！", "嗯嗯！{p}说什么我都爱听～来，坐近一点，再跟我说说嘛！" };
        }

        private static string InnerVoiceFor(CompanionContext ctx, Emotion emotion, string intent)
        {
            string p = Clean(ctx.PlayerName, Persona.DefaultPlayerName);
            bool romance = ctx.Mode == ModeRomance;
            if (ctx.Personality == PersonalityRules.Yandere)
            {
                if (intent == "silence2" || intent == "silence3") return p + "……你是不是在看别的女生？只看着我一个人，好不好。";
                if (romance) return "她只看我、只对我说话就好了。只属于我一个人的" + p + "。";
                return "能像这样只和我聊天的时间，真想把它全部留下来。";
            }
            if (ctx.Personality == PersonalityRules.Tsundere)
            {
                if (emotion == Emotion.Pout) return "……其实也没有真的很生气啦，{p}快来哄我。";
                return "哼，才没有因为被夸就开心呢……（尾巴在摇）";
            }
            if (ctx.Personality == PersonalityRules.Kuudere) return "……原来被人惦记着，是这种感觉。";
            if (ctx.Personality == PersonalityRules.Gentle)
            {
                if (emotion == Emotion.Sad) return "希望我的安慰，真的能让" + p + "轻松一点点。";
                return "只要" + p + "愿意回来，我就会一直在这里。";
            }
            if (emotion == Emotion.Sad) return "好想把" + p + "的坏心情全都装进我的口袋里扔掉！";
            if (emotion == Emotion.Shy) return "被" + p + "这样说，心跳得有点快……";
            return "和" + p + "聊天的时候，连时间都过得特别快！";
        }
    }
}