using System;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// v1.4 难度四档：简单 / 普通 / 困难 / 地狱。
    /// 不同难度下妹妹的“智商”（解出答案所需的关键知识点数量）与耐心都不同：
    ///  - 简单：机灵，点到 1 个关键点就能自己推出答案；更有耐心；夸奖更有效。
    ///  - 普通：正常发挥，按题目原本的 SolveThreshold（通常 2 个关键点）解出。
    ///  - 困难：有点转不过弯，需要比题目要求多讲 1 个关键点；更容易不耐烦。
    ///  - 地狱：小迷糊，必须把题目的全部关键知识点都讲透才能解出；耐心最差、更难哄。
    /// </summary>
    public static class DifficultyRules
    {
        public const int TierCount = 4;
        public const int Easy = 0;
        public const int Normal = 1;
        public const int Hard = 2;
        public const int Hell = 3;
        public const int DefaultTier = Normal;

        private static readonly string[] Names = { "简单", "普通", "困难", "地狱" };
        private static readonly string[] IqLabels = { "机灵·一点就通", "正常·按部就班", "迷糊·要多讲一步", "小迷糊·得全讲透" };
        private static readonly string[] Descriptions =
        {
            "妹妹很机灵：讲到一个关键知识点就能自己写出答案，更有耐心，夸一夸就开心。",
            "妹妹正常发挥：按题目原本的关键点门槛解出（通常 2 个），耐心一般。",
            "妹妹有点转不过弯：要比题目要求多讲 1 个关键知识点才能解出，更容易不耐烦。",
            "妹妹是小迷糊：必须把题目的全部关键知识点都讲清楚才能解出，耐心最差、更难哄。"
        };

        public static int Clamp(int tier)
        {
            if (tier < 0) return 0;
            if (tier >= TierCount) return TierCount - 1;
            return tier;
        }

        public static string Name(int tier) { return Names[Clamp(tier)]; }

        public static string IqLabel(int tier) { return IqLabels[Clamp(tier)]; }

        public static string Describe(int tier) { return Descriptions[Clamp(tier)]; }

        /// <summary>该难度下解出本题所需的“关键思路权重”。普通 = 题目原始门槛。</summary>
        public static int ThresholdFor(Question q, int tier)
        {
            if (q == null) return 1;
            int total = Math.Max(1, q.TotalWeight);
            int authored = q.SolveThreshold <= 0 ? 2 : q.SolveThreshold;
            if (authored > total) authored = total;
            if (authored < 1) authored = 1;
            switch (Clamp(tier))
            {
                case Easy: return 1;
                case Hard: return Math.Min(total, authored + 1);
                case Hell: return total;
                default: return authored;
            }
        }

        /// <summary>不耐烦间隔的缩放系数：简单更耐心（间隔更长），地狱更没耐心（间隔更短）。</summary>
        public static double ImpatienceScale(int tier)
        {
            switch (Clamp(tier))
            {
                case Easy: return 1.5;
                case Hard: return 0.85;
                case Hell: return 0.7;
                default: return 1.0;
            }
        }

        /// <summary>正向心情增量的难度修正：简单 +1，地狱 -2（至少 +1）。负向心情不变。</summary>
        public static int MoodGain(int delta, int tier)
        {
            if (delta <= 0) return delta;
            switch (Clamp(tier))
            {
                case Easy: return delta + 1;
                case Hell: return Math.Max(1, delta - 2);
                default: return delta;
            }
        }
    }

    /// <summary>
    /// v1.5 人格五档：元气 / 温柔 / 傲娇 / 高冷 / 百合病娇。
    /// 不同人格共用同一套“理解—判定—引导”逻辑，只在台词、心声与情绪表达上有所区别；
    /// 「百合病娇」是张心怡的专属隐藏人格，需要把妹妹名字改成“张心怡”并保存后解锁。
    /// 纯 C#（不依赖 UnityEngine），可被核心单测编译。
    /// </summary>
    public static class PersonalityRules
    {
        public const int Genki = 0;
        public const int Gentle = 1;
        public const int Tsundere = 2;
        public const int Kuudere = 3;
        public const int Yandere = 4;
        public const int Count = 5;
        public const int Default = Genki;

        private static readonly string[] Names = { "元气", "温柔", "傲娇", "高冷", "病娇" };
        private static readonly string[] FullNames = { "元气少女", "温柔治愈", "傲娇大小姐", "高冷学霸", "百合病娇" };
        private static readonly string[] Tags =
        {
            "认真好强 · 有点小迷糊",
            "轻声细语 · 会安慰人的治愈系",
            "嘴硬心软 · 明明关心却不肯承认",
            "惜字如金 · 清冷学霸偶尔脸红",
            "只属于你的偏执爱意"
        };
        private static readonly string[] Descriptions =
        {
            "元气的林小焰：认真、好强、有点小迷糊，被夸会害羞，被凶会委屈或鼓腮帮子。",
            "温柔治愈：说话轻声细语，会先接住你的情绪再慢慢引导；答对时软软地夸你，被凶了会安静地难过。",
            "傲娇大小姐：嘴上不饶人，心里却很在意你的评价；答对会嘴硬说“才不是因为你”，被夸会炸毛脸红。",
            "高冷学霸：话少、理性、偶尔毒舌吐槽你讲得太慢；其实都听进去了，答对时只会轻轻勾一下嘴角。",
            "百合 × 病娇：她把你当成唯一喜欢的女生，温柔黏人又占有欲极强；每一句都会附带没说出口的心声。"
        };

        public static int Clamp(int personality)
        {
            if (personality < 0) return 0;
            if (personality >= Count) return Count - 1;
            return personality;
        }

        public static string Name(int personality) { return Names[Clamp(personality)]; }

        public static string FullName(int personality) { return FullNames[Clamp(personality)]; }

        public static string Tag(int personality) { return Tags[Clamp(personality)]; }

        public static string Describe(int personality) { return Descriptions[Clamp(personality)]; }

        public static bool RequiresUnlock(int personality) { return Clamp(personality) == Yandere; }
    }

    /// <summary>
    /// v1.4 角色与称呼 + v1.5 人格：
    ///  - 玩家自定义“对你的称呼”和妹妹的名字；妹妹改名“张心怡”时触发隐藏机制。
    ///  - 隐藏机制：名字为“张心怡”→ 形象换成张心怡（zhangxinyi_*.png），人格自动切到“百合病娇”，
    ///  - v1.6：形象只由当前名字决定——名字恰为“林小焰”/“张心怡”时才显示对应角色，其他名字使用 custom 占位图；
    ///    人格不再绑定形象，解锁后可自由选择。
    ///  - 五档人格：元气 / 温柔 / 傲娇 / 高冷 / 百合病娇（见 PersonalityRules 与 LocalTutorAI.Persona）。
    /// 纯 C#（不依赖 UnityEngine），可被核心单测编译。
    /// </summary>
    public static class Persona
    {
        public const string DefaultPlayerName = "小老师";
        public const string DefaultStudentName = "林小焰";
        public const string HiddenStudentName = "张心怡";

        public static string PlayerName = DefaultPlayerName;
        public static string StudentName = DefaultStudentName;
        /// <summary>当前是否使用张心怡形象（v1.8：未上传自定义图片且妹妹名字为“张心怡”时）。</summary>
        public static bool ZhangXinyi = false;
        /// <summary>v1.8：玩家是否已上传自定义妹妹形象（优先于所有角色立绘）。</summary>
        public static bool HasUploadedPortrait = false;
        public static int Difficulty = DifficultyRules.DefaultTier;
        /// <summary>当前生效的人格（PersonalityRules.Genki..Yandere）。</summary>
        public static int Personality = PersonalityRules.Default;

        /// <summary>v1.8：名字是否为“林小焰”。</summary>
        public static bool XiaoyanName { get { return IsDefaultName(StudentName); } }
        /// <summary>v1.8：未上传自定义图片时总有可用立绘（林小焰，或隐藏角色立绘）。</summary>
        public static bool HasCharacterPortrait { get { return !HasUploadedPortrait; } }

        public static string PortraitPrefix
        {
            get
            {
                if (HasUploadedPortrait) return "upload";
                return ZhangXinyi ? "zhangxinyi" : "xiaoyan";
            }
        }

        /// <summary>是否启用“百合病娇”人格（解锁「张心怡」后可选，与当前形象独立）。</summary>
        public static bool IsYandere { get { return Personality == PersonalityRules.Yandere; } }

        public static string PersonalityName { get { return PersonalityRules.Name(Personality); } }

        public static string CleanName(string raw, string fallback, int maxLen)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return fallback;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length && sb.Length < maxLen; i++)
            {
                char c = s[i];
                if (c == '\n' || c == '\r' || c == '\t') continue;
                if (char.IsControl(c)) continue;
                if (c == '<' || c == '>') continue;
                sb.Append(c);
            }
            s = sb.ToString().Trim();
            return s.Length == 0 ? fallback : s;
        }

        public static bool IsHiddenName(string name)
        {
            return string.Equals((name ?? "").Trim(), HiddenStudentName, StringComparison.Ordinal);
        }

        /// <summary>v1.6：名字是否恰为默认角色名“林小焰”。</summary>
        public static bool IsDefaultName(string name)
        {
            return string.Equals((name ?? "").Trim(), DefaultStudentName, StringComparison.Ordinal);
        }

        public static void Configure(AppSettings s)
        {
            if (s == null) return;
            Configure(s.playerName, s.studentName, s.zhangxinyiUnlocked, s.portraitStyle, s.difficulty, s.personality, s.HasCustomPortrait);
        }

        /// <summary>v1.4 兼容重载：未指定人格时，张心怡/隐藏名字 → 病娇，其余 → 元气。</summary>
        public static void Configure(string player, string student, bool unlocked, int portraitStyle, int difficulty)
        {
            int persona = unlocked ? (portraitStyle == 1 ? PersonalityRules.Yandere : PersonalityRules.Genki) : PersonalityRules.Genki;
            Configure(player, student, unlocked, portraitStyle, difficulty, persona, false);
        }

        public static void Configure(string player, string student, bool unlocked, int portraitStyle, int difficulty, int personality)
        {
            Configure(player, student, unlocked, portraitStyle, difficulty, personality, false);
        }

        public static void Configure(string player, string student, bool unlocked, int portraitStyle, int difficulty, int personality, bool hasUploadedPortrait)
        {
            PlayerName = CleanName(player, DefaultPlayerName, 10);
            StudentName = CleanName(student, DefaultStudentName, 10);
            Difficulty = DifficultyRules.Clamp(difficulty);
            HasUploadedPortrait = hasUploadedPortrait;
            // v1.8：立绘优先级——玩家上传的图片 > 名字恰为隐藏角色名时的专属立绘 > 林小焰立绘。
            ZhangXinyi = !HasUploadedPortrait && IsHiddenName(StudentName);
            int p = PersonalityRules.Clamp(personality);
            if (!unlocked && p == PersonalityRules.Yandere) p = PersonalityRules.Genki;
            if (!unlocked && IsHiddenName(StudentName)) p = PersonalityRules.Yandere;
            Personality = p;
        }

        public static void Reset()
        {
            PlayerName = DefaultPlayerName;
            StudentName = DefaultStudentName;
            ZhangXinyi = false;
            HasUploadedPortrait = false;
            Difficulty = DifficultyRules.DefaultTier;
            Personality = PersonalityRules.Default;
        }

        /// <summary>把台词/文案里的“林小焰 / 小焰 / 小老师”替换成玩家自定义的称呼与妹妹名字。</summary>
        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            if (text.IndexOf("小焰", StringComparison.Ordinal) < 0 && text.IndexOf("小老师", StringComparison.Ordinal) < 0) return text;
            string s = text.Replace("林小焰", "\u0001");
            s = s.Replace("小焰", StudentName);
            s = s.Replace("\u0001", StudentName);
            s = s.Replace("小老师", PlayerName);
            return s;
        }
    }
}