using System;
using System.Collections.Generic;

namespace JiaoMeiMei.Core
{
    public enum Emotion
    {
        Calm,
        Thinking,
        Happy,
        Shy,
        Confused,
        Pout,
        Sad,
        Proud,
        Impatient
    }

    public enum Subject
    {
        Math,
        Chinese,
        English,
        Science,
        Physics,
        Chemistry,
        Biology,
        History,
        Geography,
        Politics
    }

    public enum TutorIntent
    {
        OffTopic,
        Praise,
        Encourage,
        Scold,
        Partial,
        GoodHint,
        SubmitCorrect,
        SubmitWrong,
        Skip
    }

    public enum Grade
    {
        S,
        A,
        B,
        C,
        D
    }

    public enum GamePhase
    {
        Playing,
        Finished
    }

    /// <summary>v1.4 失败原因：无 = 正常完成；Overtime = 合计用时超出总时限 3 分钟以上；MoodDepleted = 心情值 &lt; 1 持续超过 1 分钟。</summary>
    public enum FailReason
    {
        None,
        Overtime,
        MoodDepleted
    }

    public static class GameConfig
    {
        // ---------------- v1.3 题量 / 时长 / 年级 ----------------
        public const int SessionQuestionCount = 12;   // 每轮 12 道题（难度由易到难递进）
        public const double MaxSeconds = 900.0;       // 15:00 -> time points reach 0
        public const double FullTimeSeconds = 420.0;  // 7:00 -> full 30 time points

        // ---------------- v1.4 失败判定 ----------------
        public const double FailOvertimeSeconds = 180.0; // 超出总时限 3 分钟以上（合计 > 18:00）直接判负
        public const int MoodFailThreshold = 1;          // 心情值 < 1（即心情见底到 0）
        public const double MoodFailSeconds = 60.0;      // 且持续超过 1 分钟 → 直接判负

        // 年级：0..11 = 小学一年级..小学五年级、初中一年级..初中四年级（初四）、高中一年级..高中三年级（高一..高三）
        public const int GradeCount = 12;
        public const int DefaultGrade = 6;            // 默认初二（与林小焰人设一致）
        public const int PrimaryLastGrade = 4;        // 0..4 为小学
        public const int JuniorFirstGrade = 5;        // 5..8 为初中
        public const int JuniorLastGrade = 8;
        public const int SeniorFirstGrade = 9;        // 9..11 为高中（含微积分等）

        private static readonly string[] GradeNames =
        {
            "小学一年级", "小学二年级", "小学三年级", "小学四年级", "小学五年级",
            "初中一年级", "初中二年级", "初中三年级", "初中四年级",
            "高中一年级", "高中二年级", "高中三年级"
        };

        private static readonly string[] GradeShorts =
        {
            "小一", "小二", "小三", "小四", "小五",
            "初一", "初二", "初三", "初四",
            "高一", "高二", "高三"
        };

        private static readonly int[] GradeAges = { 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 };

        /// <summary>把任意整数夹到合法年级下标 0..11。</summary>
        public static int ClampGrade(int grade)
        {
            if (grade < 0) return 0;
            if (grade >= GradeCount) return GradeCount - 1;
            return grade;
        }

        /// <summary>学段：0 = 小学，1 = 初中，2 = 高中。</summary>
        public static int StageOf(int grade)
        {
            int g = ClampGrade(grade);
            if (g <= PrimaryLastGrade) return 0;
            if (g <= JuniorLastGrade) return 1;
            return 2;
        }

        public static string StageName(int stage)
        {
            if (stage <= 0) return "小学";
            if (stage == 1) return "初中";
            return "高中";
        }

        public static bool IsSeniorGrade(int grade)
        {
            return ClampGrade(grade) >= SeniorFirstGrade;
        }

        public static bool IsJuniorGrade(int grade)
        {
            int g = ClampGrade(grade);
            return g >= JuniorFirstGrade && g <= JuniorLastGrade;
        }

        /// <summary>v1.4：去掉专业名之前的学科短名（高中“道法”在口语里更常说“政治”）。</summary>
        public static string SubjectPlainName(Subject subject)
        {
            if (subject == Subject.Politics) return "政治";
            return SubjectName(subject);
        }

        /// <summary>完整年级名，如“小学三年级”“初中二年级”。</summary>
        public static string GradeName(int grade)
        {
            return GradeNames[ClampGrade(grade)];
        }

        /// <summary>短年级名，如“小三”“初二”。</summary>
        public static string GradeShort(int grade)
        {
            return GradeShorts[ClampGrade(grade)];
        }

        /// <summary>拍立得/角色牌上的班级落款：小学用“小学三年级”，初中用“初二（3）班”。</summary>
        public static string GradeClassLine(int grade)
        {
            int g = ClampGrade(grade);
            return g <= PrimaryLastGrade ? GradeNames[g] : GradeShorts[g] + "（3）班";
        }

        /// <summary>小焰在该年级的年龄（7–15 岁），用于在线提示词。</summary>
        public static int GradeAge(int grade)
        {
            return GradeAges[ClampGrade(grade)];
        }

        public static bool IsPrimaryGrade(int grade)
        {
            return ClampGrade(grade) <= PrimaryLastGrade;
        }

        public const double AccuracyWeight = 70.0;
        public const double TimeWeight = 30.0;
        public const int MaxHintsPerQuestion = 2;
        public const double HintPenaltySeconds = 8.0;
        public const float FeedbackLockSeconds = 2.2f;
        public const float IdlePromptSeconds = 22f;

        // ---------------- v1.7 时间理解机制 ----------------
        // 妹妹在每道题里待着，会随着时间自己琢磨：入题约 1.5 分钟（90 秒）悟出第一个尚未点亮的关键点，
        // 之后每过 90 秒再悟出下一个，直到达到本题的“解出阈值”为止（不直接跳过题目，仍由小老师完成最后引导）。
        public const double UnderstandFirstSeconds = 90.0;
        public const double UnderstandStepSeconds = 90.0;
        public const int UnderstandMoodGain = 2;

        // ---------------- v1.2 心情与“小情绪” ----------------
        // 初始心情从 72 下调到 60，再配合更小的加分与更大的扣分，让她的情绪更容易起波澜。
        // v2.0：超过 40 秒没有互动，妹妹会“开小差”（盯着窗外/画小猫）；隐藏陪伴模式长静默会经历 想戳你 → 急躁 → 担心
        public const double MindWanderSeconds = 40.0;
        public const double ChatIdleStage1Seconds = 25.0;
        public const double ChatIdleStage2Seconds = 55.0;
        public const double ChatIdleStage3Seconds = 95.0;
        public const int InitialMood = 60;
        public const int MoodPraise = 7;          // 夸夸（原 +10）
        public const int MoodEncourage = 6;       // 安慰（原 +8）
        public const int MoodCorrect = 6;         // 答对 / 引导到位（原 +8）
        public const int MoodPartial = 3;         // 有效推进（原 +4）
        public const int MoodPartialStall = -2;   // 原地踏步（原 -1）
        public const int MoodScold = -24;         // 责备（原 -22）
        public const int MoodWrong = -18;         // 答错（原 -14）
        public const int MoodSkip = -12;          // 跳过（原 -8）
        public const int MoodOffTopic = -3;       // 跑题（原 -2）
        public const int MoodOffTopicStreak = -6; // 连续跑题（原 -4）

        // 心情阈值整体下调：她更敏感，负面情绪在更高的心情值就会触发。
        public const int ScoldSadMood = 45;       // 责备后心情低于此值直接委屈（原 34），否则生气
        public const int ScoldDraftMood = 50;     // 责备后低于此值写不下草稿（原 40）
        public const int ShyMoodLine = 58;        // 安慰/夸奖时心情低于此值会害羞/软化（原 45）
        public const int MoodLowLine = 45;        // 心情条低于此值变色（原 35）

        // 小情绪：隔一会儿不理她，她就会不耐烦，每闹一次再扣一点心情。
        public const int ImpatientPenaltyBase = 5;
        public const int ImpatientLevelCap = 4;

        /// <summary>第 stageIndex 次（从 0 开始）不耐烦需要的“无有效输入”秒数：12、24、37、50…</summary>
        public static double ImpatienceThreshold(int stageIndex)
        {
            if (stageIndex <= 0) return 12.0;
            if (stageIndex == 1) return 24.0;
            return 24.0 + (stageIndex - 1) * 13.0;
        }

        /// <summary>v1.4：带难度档位的“无有效输入”秒数（简单更耐心，地狱更急躁）。</summary>
        public static double ImpatienceThreshold(int stageIndex, int tier)
        {
            return ImpatienceThreshold(stageIndex) * DifficultyRules.ImpatienceScale(tier);
        }

        public static int ImpatientPenalty(int level)
        {
            int lv = Math.Max(1, level);
            return ImpatientPenaltyBase + (lv - 1);
        }

        /// <summary>v1.4：学科数量（全部 + 10 个学科用于学科筛选）。</summary>
        public const int SubjectCount = 10;

        public static string SubjectName(Subject subject)
        {
            switch (subject)
            {
                case Subject.Math: return "数学";
                case Subject.Chinese: return "语文";
                case Subject.English: return "英语";
                case Subject.Physics: return "物理";
                case Subject.Chemistry: return "化学";
                case Subject.Biology: return "生物";
                case Subject.History: return "历史";
                case Subject.Geography: return "地理";
                case Subject.Politics: return "道法";
                default: return "科学";
            }
        }

        public static string SubjectEmoji(Subject subject)
        {
            switch (subject)
            {
                case Subject.Math: return "∑";
                case Subject.Chinese: return "文";
                case Subject.English: return "ABC";
                case Subject.Physics: return "⚡";
                case Subject.Chemistry: return "⚗";
                case Subject.Biology: return "生";
                case Subject.History: return "史";
                case Subject.Geography: return "地";
                case Subject.Politics: return "道";
                default: return "科";
            }
        }

        public static string EmotionName(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Calm: return "平静";
                case Emotion.Thinking: return "思考中";
                case Emotion.Happy: return "开心";
                case Emotion.Shy: return "害羞";
                case Emotion.Confused: return "疑惑";
                case Emotion.Pout: return "生气";
                case Emotion.Sad: return "委屈";
                case Emotion.Impatient: return "不耐烦";
                default: return "得意";
            }
        }

        public static string EmotionAsset(Emotion emotion)
        {
            switch (emotion)
            {
                case Emotion.Calm: return "calm";
                case Emotion.Thinking: return "thinking";
                case Emotion.Happy: return "happy";
                case Emotion.Shy: return "shy";
                case Emotion.Confused: return "confused";
                case Emotion.Pout: return "pout";
                case Emotion.Sad: return "sad";
                case Emotion.Impatient: return "impatient";
                default: return "proud";
            }
        }

        public static string GradeLetter(Grade grade)
        {
            switch (grade)
            {
                case Grade.S: return "S";
                case Grade.A: return "A";
                case Grade.B: return "B";
                case Grade.C: return "C";
                default: return "D";
            }
        }
    }

    public class ConceptRule
    {
        public string Name;
        public string[] AnyTokens;
        public string[] AllTokens;
        public string Nudge;
        public int Weight;

        public ConceptRule(string name, string[] anyTokens, string nudge, int weight = 1, string[] allTokens = null)
        {
            Name = name;
            AnyTokens = anyTokens ?? new string[0];
            AllTokens = allTokens ?? new string[0];
            Nudge = nudge;
            Weight = Math.Max(1, weight);
        }
    }

    public class Question
    {
        public string Id;
        public Subject Subject;
        public string Topic;
        public int Difficulty;
        public string Prompt;
        public string AnswerDisplay;
        public string InitialDraft;
        public string Explanation;
        public int SolveThreshold;
        public ConceptRule[] Concepts;
        public string[] Hints;
        public string[] AcceptedAnswers;
        public string[] AcceptedPatterns;
        public string[] WrongAnswers;
        public string[] WrongPatterns;
        public string[] WrongFeedback;
        public string[] ExtraFacts;
        /// <summary>参考引导语（小老师的一段标准讲解）：既能点亮关键思路点、又带出正确结论，供自动测试与示例使用。</summary>
        public string Gold;

        public int TotalWeight
        {
            get
            {
                int sum = 0;
                if (Concepts != null)
                {
                    for (int i = 0; i < Concepts.Length; i++) sum += Math.Max(1, Concepts[i].Weight);
                }
                return sum;
            }
        }
    }

    public class TutorContext
    {
        public Question Question;
        public int ProgressMask;
        public int Mood = GameConfig.InitialMood;
        public int OffTopicStreak;
        public int Combo;
        public int Attempts;
        public int CurrentProgressWeight;
        public string LastPlayerMessage = "";
        public List<string> RecentMessages = new List<string>();

        public bool HasConcept(int index)
        {
            return (ProgressMask & (1 << index)) != 0;
        }
    }

    public class TutorDecision
    {
        public TutorIntent Intent;
        public string Reply;
        public Emotion Emotion;
        public List<int> HitIndices = new List<int>();
        public bool Submit;
        public bool SubmitCorrect;
        public string SubmitAnswer = "";
        public string Tip = "";
        public string Draft = "";
        public string Source = "local";
        public bool AutoSolvedByThreshold;
        public bool OnlineUnderstandingBoost;
        /// <summary>v1.5：妹妹没说出口的心声/心理活动（非“元气”人格会有；张心怡的百合病娇心理最强烈）。</summary>
        public string InnerVoice = "";

        public bool IsScold { get { return Intent == TutorIntent.Scold; } }
        public bool IsPraise { get { return Intent == TutorIntent.Praise; } }
        public bool IsEncourage { get { return Intent == TutorIntent.Encourage; } }
        public bool IsOffTopic { get { return Intent == TutorIntent.OffTopic; } }
    }

    public class QuestionRecord
    {
        public int Index;
        public string QuestionId;
        public Subject Subject;
        public string Topic;
        public string Prompt;
        public string FinalAnswer;
        public string CorrectAnswer;
        public bool IsCorrect;
        public bool Skipped;
        public bool DirectOnly;
        public double TimeSpent;
        public int Attempts;
        public int HintsUsed;
        public int ProgressWeightHit;
        public int ProgressWeightTotal;
        public int ScoldCount;
        public string GuidanceTag;
    }

    public class BadgeInfo
    {
        public string Title;
        public string Description;
        public string Symbol;
    }

    public class SessionResult
    {
        public int CorrectCount;
        public int TotalCount;
        public double Accuracy;
        public double AccuracyPoints;
        public double TimePoints;
        public double TotalPoints;
        public double ElapsedSeconds;
        public double PenaltySeconds;
        public double TotalSeconds;
        public Grade Grade;
        public string GradeTitle;
        public string GradeDialogue;
        public Emotion FinalEmotion;
        public int MaxCombo;
        public int DirectOnlyCount;
        public int ScoldCount;
        public int HintsUsed;
        public int SkippedCount;
        public int TotalAttempts;
        public double MaxSeconds;
        public double FullTimeSeconds;
        // v1.4 失败判定与难度
        public bool Failed;
        public FailReason FailReason = FailReason.None;
        public string FailTitle = "";
        public string FailDetail = "";
        public int Difficulty = DifficultyRules.DefaultTier;
        public double OvertimeSeconds;
        public double MoodLowSeconds;
        public List<QuestionRecord> Records = new List<QuestionRecord>();
        public List<BadgeInfo> Badges = new List<BadgeInfo>();
    }

    public class TurnOutcome
    {
        public bool Applied;
        public bool FinishedQuestion;
        public bool IsCorrect;
        public bool AutoSolved;
        public bool IsSkip;
        public int MoodBefore;
        public int MoodAfter;
        public int ComboAfter;
        public List<int> NewlyHitIndices = new List<int>();
        public string Reply = "";
        public string InnerVoice = "";
        public Emotion Emotion = Emotion.Calm;
        public QuestionRecord Record;
    }

    public class HintResult
    {
        public bool Available;
        public string Text = "";
        public int HintsUsed;
        public double PenaltyAdded;
        public string Message = "";
    }

    /// <summary>一次“不耐烦”小情绪触发的结果。</summary>
    public class ImpatienceEvent
    {
        public bool Triggered;
        public int Level;
        public int MoodBefore;
        public int MoodAfter;
        public double WaitedSeconds;
    }

    /// <summary>v1.7：妹妹在题内待够时间后，自己悟出一个关键点的结果。</summary>
    public class UnderstandEvent
    {
        public bool Triggered;
        public string QuestionId = "";
        public int ConceptIndex = -1;
        public string ConceptName = "";
        public int ConceptWeight = 1;
        public int UnderstandCount;
        public double AtQuestionSeconds;
        public bool ReachedThreshold;
        public int MoodBefore;
        public int MoodAfter;
    }

    [Serializable]
    public class AppSettings
    {
        // AI 是唯一的正常反馈通道：在线大模型或内置“本地模型”负责生成小焰的每一句话。
        // localModel = true 表示使用内置本地模型（无需 API Key、无需联网）。
        public bool localModel = false;
        public int grade = GameConfig.DefaultGrade; // 0..11：小学一年级..初中四年级、高中一年级..高中三年级
        // v1.4：称呼 / 妹妹名字 / 隐藏形象 / 难度 / 学科筛选
        public string playerName = Persona.DefaultPlayerName;   // 妹妹对你的称呼（可自行输入）
        public string studentName = Persona.DefaultStudentName; // 妹妹的名字（可改名；输入“张心怡”触发隐藏机制）
        public int difficulty = DifficultyRules.DefaultTier;    // 0 简单 / 1 普通 / 2 困难 / 3 地狱
        public int subjectFilter = -1;                          // -1 = 全部学科；0..9 = 指定学科（Subject）
        public bool zhangxinyiUnlocked = false;                 // 是否已触发隐藏机制（触发后“百合病娇”人格永久可选）
        public int portraitStyle = 0;                           // 0 = 林小焰形象；1 = 张心怡形象（仅解锁后生效）
        public int personality = PersonalityRules.Default;      // v1.5：0 元气 / 1 温柔 / 2 傲娇 / 3 高冷 / 4 百合病娇（需解锁）
        public bool onlineEnabled = true;
        public string endpoint = "https://api.deepseek.com/v1/chat/completions";
        public string apiKey = "";
        public string model = "deepseek-chat";
        public bool webRelay = true; // 仅网页版：通过本地服务同源转发，避免浏览器跨域
        public bool ttsEnabled = true;
        public string voiceName = "Microsoft Huihui Desktop";
        public int ttsRate = 1;
        public float masterVolume = 0.85f;
        // v1.7：可更换配音 + MamboTTS 本地 AI 配音
        // v1.8：默认使用游戏内置声线合成（Windows 用随包 SpeechBridge + 内置变声 DSP，网页端用捆绑 meSpeak.js），离线也能换声线
        public string ttsEngine = VoicePresetRules.DefaultEngine; // "builtin" 内置合成 / "system" 系统语音 / "mambotts" 本地 AI 配音
        public int voicePreset = 0;                              // 0..11 配音风格（原声/元气少女/温柔学姐/傲娇学妹/高冷御姐/病娇低语/曼波/初音未来/洛天依/芙宁娜/雷电将军/猫娘）
        public string mamboTtsUrl = VoicePresetRules.DefaultMamboTtsUrl;
        // v1.9：CosyVoice3（网页版按需拉取）选用的角色音色与情绪；角色元数据见 CosyVoiceCatalog
        public string cosyRoleId = CosyVoiceCatalog.DefaultRoleId;
        public string cosyEmotion = "neutral";
        // v1.8：玩家上传的妹妹形象（base64 JPEG/PNG，只保存在本机/浏览器本地）；为空时自动使用林小焰立绘
        public string customPortraitData = "";
        // v2.0：可选模型参数（活人感）、设备自适应、无障碍与隐藏陪伴模式的亲密值
        public double aiTemperature = 0.7;                      // 0.1..1.5 越高越灵动、越发散
        public double aiTopP = 0.9;                             // 0.3..1.0 核采样
        public int aiMaxTokens = 360;                           // 96..1024 单次回复长度上限
        public int humanStyle = 1;                              // 0 稳重 / 1 自然 / 2 活泼 / 3 黏人
        public int deviceTier = 0;                              // 0 自动 / 1 轻量 / 2 均衡 / 3 高配
        public bool reduceMotion = false;                       // 无障碍：减少立绘动作幅度
        public int companionAffection = 12;                     // 隐藏陪伴模式亲密值 0..100
        public bool companionRomance = false;                   // 隐藏陪伴模式是否进入恋爱模式

        public AppSettings Clone()
        {
            return new AppSettings
            {
                localModel = localModel,
                grade = grade,
                playerName = playerName,
                studentName = studentName,
                difficulty = difficulty,
                subjectFilter = subjectFilter,
                zhangxinyiUnlocked = zhangxinyiUnlocked,
                portraitStyle = portraitStyle,
                personality = personality,
                onlineEnabled = onlineEnabled,
                endpoint = endpoint,
                apiKey = apiKey,
                model = model,
                webRelay = webRelay,
                ttsEnabled = ttsEnabled,
                voiceName = voiceName,
                ttsRate = ttsRate,
                masterVolume = masterVolume,
                ttsEngine = ttsEngine,
                voicePreset = voicePreset,
                mamboTtsUrl = mamboTtsUrl,
                cosyRoleId = cosyRoleId,
                cosyEmotion = cosyEmotion,
                customPortraitData = customPortraitData,
                aiTemperature = aiTemperature,
                aiTopP = aiTopP,
                aiMaxTokens = aiMaxTokens,
                humanStyle = humanStyle,
                deviceTier = deviceTier,
                reduceMotion = reduceMotion,
                companionAffection = companionAffection,
                companionRomance = companionRomance
            };
        }

        /// <summary>把上传的形象数据规范成纯 base64（去掉 data URL 前缀、空白与非法字符）；无效或过大时清空。</summary>
        public static string SanitizePortraitData(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return "";
            int comma = s.IndexOf(',');
            if (s.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma >= 0 && comma < 80)
            {
                s = s.Substring(comma + 1);
            }
            var sb = new System.Text.StringBuilder(Math.Min(s.Length, 800000));
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '+' || c == '/' || c == '=')
                {
                    sb.Append(c);
                }
            }
            string b64 = sb.ToString();
            if (b64.Length < 64 || b64.Length > 800000) return "";
            return b64;
        }

        public void Sanitize()
        {
            if (endpoint == null) endpoint = "";
            if (apiKey == null) apiKey = "";
            if (model == null) model = "";
            if (string.IsNullOrEmpty(voiceName)) voiceName = "Microsoft Huihui Desktop";
            endpoint = endpoint.Trim();
            apiKey = apiKey.Trim();
            model = model.Trim();
            if (ttsRate < -4) ttsRate = -4;
            if (ttsRate > 4) ttsRate = 4;
            ttsEngine = VoicePresetRules.NormalizeEngine(ttsEngine);
            voicePreset = VoicePresetRules.Clamp(voicePreset);
            mamboTtsUrl = VoicePresetRules.NormalizeBaseUrl(mamboTtsUrl);
            cosyRoleId = CosyVoiceCatalog.NormalizeRoleId(cosyRoleId);
            cosyEmotion = CosyVoiceCatalog.NormalizeEmotion(cosyEmotion);
            customPortraitData = SanitizePortraitData(customPortraitData);
            if (double.IsNaN(aiTemperature) || double.IsInfinity(aiTemperature)) aiTemperature = 0.7;
            if (aiTemperature < 0.1) aiTemperature = 0.1;
            if (aiTemperature > 1.5) aiTemperature = 1.5;
            if (double.IsNaN(aiTopP) || double.IsInfinity(aiTopP)) aiTopP = 0.9;
            if (aiTopP < 0.3) aiTopP = 0.3;
            if (aiTopP > 1.0) aiTopP = 1.0;
            if (aiMaxTokens < 96) aiMaxTokens = 96;
            if (aiMaxTokens > 1024) aiMaxTokens = 1024;
            if (humanStyle < 0 || humanStyle > 3) humanStyle = 1;
            if (deviceTier < 0 || deviceTier > 3) deviceTier = 0;
            if (companionAffection < 0) companionAffection = 0;
            if (companionAffection > 100) companionAffection = 100;
            if (masterVolume < 0f) masterVolume = 0f;
            if (masterVolume > 1f) masterVolume = 1f;
            grade = GameConfig.ClampGrade(grade);
            playerName = Persona.CleanName(playerName, Persona.DefaultPlayerName, 10);
            studentName = Persona.CleanName(studentName, Persona.DefaultStudentName, 10);
            difficulty = DifficultyRules.Clamp(difficulty);
            if (subjectFilter < -1) subjectFilter = -1;
            if (subjectFilter > 9) subjectFilter = -1;
            if (portraitStyle != 0 && portraitStyle != 1) portraitStyle = 0;
            if (personality < 0 || personality >= PersonalityRules.Count) personality = PersonalityRules.Default;
            // 名字是“张心怡”→ 首次触发隐藏机制：解锁并自动启用百合病娇人格
            if (!zhangxinyiUnlocked && Persona.IsHiddenName(studentName))
            {
                zhangxinyiUnlocked = true;
                portraitStyle = 1;
                personality = PersonalityRules.Yandere;
            }
            // v1.6：形象只由当前名字决定，不能再通过 portraitStyle 直接切换
            portraitStyle = Persona.IsHiddenName(studentName) ? 1 : 0;
            if (!zhangxinyiUnlocked)
            {
                portraitStyle = 0;
                if (personality == PersonalityRules.Yandere) personality = PersonalityRules.Genki;
            }
        }

        /// <summary>v1.8：玩家是否上传了自定义妹妹形象（上传后所有表情统一使用该图片）。</summary>
        public bool HasCustomPortrait
        {
            get { return !string.IsNullOrEmpty(customPortraitData); }
        }

        /// <summary>v1.8：未上传图片且名字恰为隐藏角色名时，显示隐藏立绘。</summary>
        public bool UseZhangXinyi
        {
            get { return !HasCustomPortrait && Persona.IsHiddenName(studentName); }
        }

        /// <summary>v1.8：未上传图片时自动使用林小焰立绘（包括默认名和其他名字）。</summary>
        public bool UseXiaoyan
        {
            get { return !HasCustomPortrait && !Persona.IsHiddenName(studentName); }
        }

        /// <summary>v1.8：是否使用玩家上传的自定义图片。</summary>
        public bool UsesCustomPortrait
        {
            get { return HasCustomPortrait; }
        }

        public bool OnlineReady
        {
            get
            {
                return onlineEnabled && ProviderCatalog.IsReady(endpoint, model, apiKey);
            }
        }

        /// <summary>是否已选定“本地模型”（无需 API Key，离线也能陪学）。</summary>
        public bool LocalReady
        {
            get { return localModel; }
        }

        /// <summary>是否已有可用的反馈引擎：本地模型 或 在线大模型配置完整。</summary>
        public bool FeedbackReady
        {
            get { return localModel || OnlineReady; }
        }
    }
}