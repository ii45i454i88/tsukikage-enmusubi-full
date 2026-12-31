using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// 内置“本地模型”：不依赖网络、不需要 API Key，负责自然语言归一化、答案识别、关键思路点评、
    /// 情绪安抚与角色化回应。没有 API Key 时它就是主引擎（设置里选“本地模型”）；
    /// 选择在线大模型时，它负责本地即时回应，保证每一句反馈都不冷场。
    /// 说话风格：先回应小老师这一步（情绪/肯定/疑问），再抛出下一步的引导问题，绝不直接报答案。
    /// </summary>
    public static partial class LocalTutorAI
    {
        private static readonly Regex FractionRegex = new Regex("([一二两三四五六七八九十]+)分之([一二两三四五六七八九十]+)", RegexOptions.Compiled);

        private static readonly string[] ScoldTokens =
        {
            "笨", "蠢", "猪头", "猪脑子", "废物", "垃圾", "白痴", "傻子", "傻死", "闭嘴", "滚开", "滚蛋",
            "没救了", "没救", "真烦", "烦死了", "这都不会", "太差了", "太笨", "磨蹭", "磨叽", "快点写",
            "你怎么这么", "蠢货", "笨蛋", "stfu", "idiot", "stupid", "dumb", "shutup"
        };

        private static readonly string[] PraiseTokens =
        {
            "真棒", "聪明", "厉害", "可爱", "真乖", "好乖", "不错", "很好", "做得好", "有进步", "加油",
            "你可以的", "相信你", "辛苦", "谢谢", "喜欢你", "太棒", "棒棒", "好厉害", "真聪明", "小天才",
            "good", "great", "nice", "clever", "goodjob", "welldone", "awesome", "bravo"
        };

        private static readonly string[] EncourageTokens =
        {
            "别急", "慢慢来", "不着急", "没关系", "我们一起", "陪着你", "再想想", "别慌", "放松",
            "深呼吸", "慢慢想", "我陪你", "不要怕", "不怕", "别有压力", "慢慢说", "慢慢教"
        };

        private static readonly string[] StrongWrongMarkers =
        {
            "答案是", "答案为", "答案", "结果是", "结果", "得数是", "得数", "应该选", "应该填", "应该是",
            "应当选", "所以选", "所以是", "所以", "就是", "选", "填", "写", "最终是", "最终", "最后是",
            "最后", "应是", "应为", "答"
        };

        private static readonly string[] ShortAnswerMarkers =
        {
            "答案是", "答案为", "答案", "结果", "得数", "应该选", "应该填", "应该是", "选", "填", "写",
            "等于", "就是", "得到", "所以", "因此", "是", "为", "=", "答"
        };

        // ------------------------------------------------------------------
        // 文本归一化
        // ------------------------------------------------------------------

        public static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string s = input.Trim();

            // 全角字符 -> 半角
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\u3000') sb.Append(' ');
                else if (c >= '\uFF01' && c <= '\uFF5E') sb.Append((char)(c - 0xFEE0));
                else sb.Append(c);
            }
            s = sb.ToString();

            // 带声调的拼音字母 -> 基础字母 + 声调数字，保留声调信息（qiè -> qie4，qiē -> qie1）
            s = ConvertTones(s);

            // 中文分数 -> a/b（三分之二 -> 2/3，六分之四 -> 4/6）
            try
            {
                s = FractionRegex.Replace(s, m =>
                {
                    int num = ParseChineseNumber(m.Groups[2].Value);
                    int den = ParseChineseNumber(m.Groups[1].Value);
                    if (num > 0 && den > 0) return num.ToString(CultureInfo.InvariantCulture) + "/" + den.ToString(CultureInfo.InvariantCulture);
                    return m.Value;
                });
            }
            catch
            {
                // 保持原文，后续仍可继续处理
            }

            s = s.ToLowerInvariant();

            // v1.4 精度提升：保留数学符号语义（上标/下标/不等号/根号/圆周率/常用分数），不再直接丢弃
            s = s.Replace("²", "^2").Replace("³", "^3").Replace("⁴", "^4").Replace("⁰", "^0")
                 .Replace("¹", "^1").Replace("⁵", "^5").Replace("⁶", "^6").Replace("⁷", "^7").Replace("⁸", "^8").Replace("⁹", "^9")
                 .Replace("⁻", "^-").Replace("⁺", "+")
                 .Replace("₀", "0").Replace("₁", "1").Replace("₂", "2").Replace("₃", "3").Replace("₄", "4")
                 .Replace("₅", "5").Replace("₆", "6").Replace("₇", "7").Replace("₈", "8").Replace("₉", "9")
                 .Replace("≥", ">=").Replace("≤", "<=").Replace("≠", "!=")
                 .Replace("√", "sqrt").Replace("π", "pi")
                 .Replace("½", "1/2").Replace("¼", "1/4").Replace("¾", "3/4");

            var outSb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '×' || c == '✕' || c == '✖' || c == '＊') c = '*';
                else if (c == '÷' || c == '／') c = '/';
                else if (c == '−' || c == '—' || c == '–' || c == '－') c = '-';
                else if (c == '＋') c = '+';
                else if (c == '＝') c = '=';
                else if (c == '％') c = '%';
                else if (c == '＞') c = '>';
                else if (c == '＜') c = '<';

                bool keep =
                    (c >= 'a' && c <= 'z') ||
                    (c >= '0' && c <= '9') ||
                    c == '+' || c == '-' || c == '*' || c == '/' || c == '=' || c == '%' ||
                    c == '^' || c == '<' || c == '>' ||
                    (c == '!' && i + 1 < s.Length && s[i + 1] == '=') ||
                    (c >= '\u4e00' && c <= '\u9fff');
                if (!keep && c == '.')
                {
                    // 只保留小数点（两侧都是数字），去掉句末句点
                    char prev = i > 0 ? s[i - 1] : '\0';
                    char next = i + 1 < s.Length ? s[i + 1] : '\0';
                    keep = prev >= '0' && prev <= '9' && next >= '0' && next <= '9';
                }
                if (keep) outSb.Append(c);
            }
            return outSb.ToString();
        }

        private static string ConvertTones(string s)
        {
            var sb = new StringBuilder(s.Length + 4);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case 'ā': case 'Ā': sb.Append("a1"); break;
                    case 'á': case 'Á': sb.Append("a2"); break;
                    case 'ǎ': case 'Ǎ': sb.Append("a3"); break;
                    case 'à': case 'À': sb.Append("a4"); break;
                    case 'ē': case 'Ē': sb.Append("e1"); break;
                    case 'é': case 'É': sb.Append("e2"); break;
                    case 'ě': case 'Ě': sb.Append("e3"); break;
                    case 'è': case 'È': sb.Append("e4"); break;
                    case 'ī': case 'Ī': sb.Append("i1"); break;
                    case 'í': case 'Í': sb.Append("i2"); break;
                    case 'ǐ': case 'Ǐ': sb.Append("i3"); break;
                    case 'ì': case 'Ì': sb.Append("i4"); break;
                    case 'ō': case 'Ō': sb.Append("o1"); break;
                    case 'ó': case 'Ó': sb.Append("o2"); break;
                    case 'ǒ': case 'Ǒ': sb.Append("o3"); break;
                    case 'ò': case 'Ò': sb.Append("o4"); break;
                    case 'ū': case 'Ū': sb.Append("u1"); break;
                    case 'ú': case 'Ú': sb.Append("u2"); break;
                    case 'ǔ': case 'Ǔ': sb.Append("u3"); break;
                    case 'ù': case 'Ù': sb.Append("u4"); break;
                    case 'ǖ': case 'Ǖ': sb.Append("v1"); break;
                    case 'ǘ': case 'Ǘ': sb.Append("v2"); break;
                    case 'ǚ': case 'Ǚ': sb.Append("v3"); break;
                    case 'ǜ': case 'Ǜ': sb.Append("v4"); break;
                    case 'ü': case 'Ü': sb.Append('v'); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private static int ParseChineseNumber(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int tenIndex = s.IndexOf('十');
            if (tenIndex >= 0)
            {
                int tens = tenIndex == 0 ? 1 : Digit(s[tenIndex - 1]);
                int ones = tenIndex == s.Length - 1 ? 0 : Digit(s[tenIndex + 1]);
                return tens * 10 + ones;
            }
            int value = 0;
            bool any = false;
            for (int i = 0; i < s.Length; i++)
            {
                int d = Digit(s[i]);
                if (d < 0) return 0;
                value = value * 10 + d;
                any = true;
            }
            return any ? value : 0;
        }

        private static int Digit(char c)
        {
            switch (c)
            {
                case '零': return 0;
                case '一': return 1;
                case '二': case '两': return 2;
                case '三': return 3;
                case '四': return 4;
                case '五': return 5;
                case '六': return 6;
                case '七': return 7;
                case '八': return 8;
                case '九': return 9;
                default: return -1;
            }
        }

        // ------------------------------------------------------------------
        // 关键思路点匹配
        // ------------------------------------------------------------------

        public static List<int> MatchConcepts(Question q, string normalized)
        {
            var hits = new List<int>();
            if (q == null || q.Concepts == null) return hits;
            for (int i = 0; i < q.Concepts.Length; i++)
            {
                ConceptRule rule = q.Concepts[i];
                bool anyOk = true;
                if (rule.AnyTokens != null && rule.AnyTokens.Length > 0)
                {
                    anyOk = false;
                    for (int k = 0; k < rule.AnyTokens.Length; k++)
                    {
                        string token = Normalize(rule.AnyTokens[k]);
                        if (token.Length > 0 && TokenFound(normalized, token))
                        {
                            anyOk = true;
                            break;
                        }
                    }
                }
                bool allOk = true;
                if (rule.AllTokens != null && rule.AllTokens.Length > 0)
                {
                    for (int k = 0; k < rule.AllTokens.Length; k++)
                    {
                        string token = Normalize(rule.AllTokens[k]);
                        if (token.Length > 0 && !TokenFound(normalized, token))
                        {
                            allOk = false;
                            break;
                        }
                    }
                }
                if (anyOk && allOk) hits.Add(i);
            }
            return hits;
        }

        /// <summary>v1.4 精度提升：纯数字/字母/运算符类关键点按“边界完整”匹配，避免 "1" 命中 "0.1"、"3" 命中 "13" 之类的误报；中文关键点仍按包含匹配。</summary>
        private static bool TokenFound(string norm, string token)
        {
            bool ascii = true;
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (c < 32 || c > 126) { ascii = false; break; }
            }
            if (!ascii) return norm.Contains(token);
            // 含运算符/符号的式子（如 8+2、x^2、1/2）或带负号、括号的 token：按包含匹配
            for (int i = 0; i < token.Length; i++)
            {
                char c = token[i];
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))) return norm.Contains(token);
            }
            if (ContainsAsAnswer(norm, token)) return true;
            return MarkerBefore(norm, token, ShortAnswerMarkers);
        }

        /// <summary>v1.4：给归一化文本追加“等价写法”变体（小数↔常用分数），提升数值答案召回率。</summary>
        private static string WithEquivalents(string norm)
        {
            if (string.IsNullOrEmpty(norm)) return "";
            string alt = norm;
            alt = ReplaceNumberEquivalent(alt, "0.5", "1/2");
            alt = ReplaceNumberEquivalent(alt, "0.25", "1/4");
            alt = ReplaceNumberEquivalent(alt, "0.75", "3/4");
            alt = ReplaceNumberEquivalent(alt, "0.2", "1/5");
            alt = ReplaceNumberEquivalent(alt, "0.1", "1/10");
            if (alt == norm) return norm;
            return norm + "|" + alt;
        }

        private static string ReplaceNumberEquivalent(string s, string decimalForm, string fractionForm)
        {
            if (s.IndexOf(decimalForm, StringComparison.Ordinal) < 0 && s.IndexOf(fractionForm, StringComparison.Ordinal) < 0) return s;
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                int len = 0;
                if (MatchAt(s, i, decimalForm)) len = decimalForm.Length;
                else if (MatchAt(s, i, fractionForm)) len = fractionForm.Length;
                if (len > 0)
                {
                    bool leftOk = i == 0 || !(char.IsDigit(s[i - 1]) || s[i - 1] == '.' || s[i - 1] == '/');
                    int end = i + len;
                    bool rightOk = end >= s.Length || !(char.IsDigit(s[end]) || s[end] == '.' || s[end] == '/');
                    if (leftOk && rightOk)
                    {
                        sb.Append(decimalForm).Append('/').Append(fractionForm);
                        i = end - 1;
                        continue;
                    }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        private static bool MatchAt(string s, int idx, string token)
        {
            if (idx + token.Length > s.Length) return false;
            return string.CompareOrdinal(s, idx, token, 0, token.Length) == 0;
        }

        public static int ComputeProgressWeight(Question q, IEnumerable<int> indices)
        {
            if (q == null || q.Concepts == null || indices == null) return 0;
            int sum = 0;
            var seen = new HashSet<int>();
            foreach (int idx in indices)
            {
                if (idx < 0 || idx >= q.Concepts.Length) continue;
                if (!seen.Add(idx)) continue;
                sum += Math.Max(1, q.Concepts[idx].Weight);
            }
            return sum;
        }

        public static int FirstMissingConcept(Question q, int progressMask)
        {
            if (q == null || q.Concepts == null) return -1;
            for (int i = 0; i < q.Concepts.Length; i++)
            {
                if ((progressMask & (1 << i)) == 0) return i;
            }
            return -1;
        }

        /// <summary>当前最该引导的那一步：返回一条以提问结尾的引导语。</summary>
        public static string NudgeFor(Question q, int progressMask)
        {
            int next = FirstMissingConcept(q, progressMask);
            if (q != null && q.Concepts != null && next >= 0 && next < q.Concepts.Length) return q.Concepts[next].Nudge;
            return "我们再把题目读一遍，看看还差哪一步？";
        }

        // ------------------------------------------------------------------
        // 主分析入口：小老师发来一句话 → 小焰的情绪、回应与判定
        // ------------------------------------------------------------------

        /// <summary>小老师发来一句话 → 小焰的情绪、回应与判定（对外入口：统一套用当前称呼与隐藏人格）。</summary>
        public static TutorDecision Analyze(string rawInput, TutorContext ctx)
        {
            TutorDecision d = AnalyzeCore(rawInput, ctx);
            if (d != null)
            {
                // v1.5：先按当前人格改写台词与心声，再统一套用自定义称呼与名字。
                ApplyPersonaToDecision(d, ctx);
                d.Reply = Persona.Apply(d.Reply);
                if (!string.IsNullOrEmpty(d.InnerVoice)) d.InnerVoice = Persona.Apply(d.InnerVoice);
            }
            return d;
        }

        private static TutorDecision AnalyzeCore(string rawInput, TutorContext ctx)
        {
            Question q = ctx != null ? ctx.Question : null;
            if (ctx == null) ctx = new TutorContext();
            string text = (rawInput ?? "").Trim();
            string norm = Normalize(text);
            string normM = WithEquivalents(norm);
            var decision = new TutorDecision { Source = "local" };

            if (q == null)
            {
                decision.Intent = TutorIntent.OffTopic;
                decision.Reply = "咦，作业本怎么不见了？";
                decision.Emotion = Emotion.Confused;
                return decision;
            }

            // 空输入
            if (norm.Length == 0)
            {
                decision.Intent = TutorIntent.OffTopic;
                decision.Reply = Pick(new[]
                {
                    "小老师，你还没说话呢～我在认真等着哦。",
                    "（眨眨眼）小老师？你是不是忘记打字啦～"
                }, CtxSeed(1, ctx));
                decision.Emotion = Emotion.Confused;
                decision.Tip = "输入一句引导，例如先提示一个解题步骤。";
                return decision;
            }

            // 1. 先判断是否有责备/不耐心的话（按“被凶之后”的心情决定是委屈还是生气）
            if (IsScoldText(norm))
            {
                int moodAfter = Math.Max(0, Math.Min(100, ctx.Mood + GameConfig.MoodScold));
                bool hurt = moodAfter < GameConfig.ScoldSadMood;
                decision.Intent = TutorIntent.Scold;
                decision.Emotion = hurt ? Emotion.Sad : Emotion.Pout;
                if (hurt)
                {
                    decision.Reply = Pick(new[]
                    {
                        "呜……小老师是不是觉得我很笨呀？我明明在认真想了……",
                        "你越凶，我的脑袋越像一团浆糊……可以先别生气吗？",
                        "我、我已经很努力在跟了……你这么一说，我鼻子都酸了。",
                        "（低下头，声音变小）……对不起嘛，我是不是拖你后腿了？",
                        "呜哇……你凶我，我的眼泪都要掉在作业本上了……"
                    }, CtxSeed(2, ctx));
                }
                else
                {
                    decision.Reply = Pick(new[]
                    {
                        "哼！你凶我，我的思路都被吓跑了……我才不笨呢！",
                        "小老师，好好说话嘛！你一着急，我就更紧张了。",
                        "唔……再凶我就要鼓成河豚啦！我们重新好好说，好不好？",
                        "喂！我可是很认真在写的，你这一吼，我的草稿都画歪了！",
                        "（把笔一放）哼，先给我道个歉，不然我不写了！"
                    }, CtxSeed(3, ctx));
                }
                decision.Tip = "责备会让小焰掉心情、断连对。换一句鼓励，再继续讲思路。";
                return decision;
            }

            // 2. 先做关键思路匹配（用于判断是否已经讲到位）
            List<int> allHits = MatchConcepts(q, normM);
            var newlyHit = new List<int>();
            if (q.Concepts != null)
            {
                for (int i = 0; i < allHits.Count; i++)
                {
                    if (!ctx.HasConcept(allHits[i])) newlyHit.Add(allHits[i]);
                }
            }
            int addedWeight = ComputeProgressWeight(q, newlyHit);
            int totalAfter = ctx.CurrentProgressWeight + addedWeight;
            int needWeight = DifficultyRules.ThresholdFor(q, Persona.Difficulty);
            bool reachedThreshold = totalAfter >= needWeight;

            // 3. 判断是否明确给出了最终答案
            string matchedCorrect = null;
            bool correctDetected = DetectAccepted(q, normM, out matchedCorrect);
            string matchedWrong = null;
            bool wrongDetected = !correctDetected && DetectWrong(q, normM, out matchedWrong);

            if (correctDetected)
            {
                decision.HitIndices = allHits;
                decision.Submit = true;
                decision.SubmitCorrect = true;
                decision.SubmitAnswer = q.AnswerDisplay;
                if (reachedThreshold && addedWeight > 0)
                {
                    decision.Intent = TutorIntent.GoodHint;
                    decision.Emotion = Emotion.Happy;
                    decision.Reply = Pick(new[]
                    {
                        "哦——我明白了！所以答案是【" + q.AnswerDisplay + "】，对不对？",
                        "原来是这样！思路一通，答案【" + q.AnswerDisplay + "】就自己跑出来啦！",
                        "等等，我全串起来了！答案是【" + q.AnswerDisplay + "】吧？我这就写上去！",
                        "哈！难怪！原来答案就是【" + q.AnswerDisplay + "】，我懂啦～",
                        "（眼睛一亮）关键原来在这儿！答案【" + q.AnswerDisplay + "】，对不对？"
                    }, CtxSeed(4, ctx));
                    decision.Tip = "讲得很清楚，小焰自己推出了答案。";
                }
                else
                {
                    decision.Intent = TutorIntent.SubmitCorrect;
                    decision.Emotion = Emotion.Happy;
                    decision.Reply = addedWeight > 0
                        ? Pick(new[]
                        {
                            "哦！原来是这样，答案是【" + q.AnswerDisplay + "】，我懂啦！",
                            "跟着你的提示一想，答案就是【" + q.AnswerDisplay + "】！嘿嘿，我写下来啦。",
                            "啊哈！被小老师一点拨，【" + q.AnswerDisplay + "】就跳出来了！"
                        }, CtxSeed(5, ctx))
                        : Pick(new[]
                        {
                            "诶？答案是【" + q.AnswerDisplay + "】吗？我算算看……好像真的对耶！",
                            "小老师直接告诉我答案啦？那我先写下来：【" + q.AnswerDisplay + "】……我再倒着想一遍。",
                            "哇，【" + q.AnswerDisplay + "】！我先记下来……不过小老师，下次能不能只提示我一步，让我自己推出来呀？"
                        }, CtxSeed(6, ctx));
                    decision.Tip = addedWeight > 0
                        ? "答案正确，还带上了关键思路，很棒。"
                        : "这次是直接报答案。下次试着只提示一个关键步骤，让她自己推出来。";
                }
                return decision;
            }

            if (wrongDetected)
            {
                decision.Intent = TutorIntent.SubmitWrong;
                decision.Emotion = Emotion.Sad;
                decision.Submit = true;
                decision.SubmitCorrect = false;
                decision.SubmitAnswer = string.IsNullOrEmpty(matchedWrong) ? text : matchedWrong;
                decision.HitIndices = allHits;
                decision.Reply = Pick(new[]
                {
                    "啊……要写【" + decision.SubmitAnswer + "】吗？我总觉得哪里怪怪的……",
                    "唔，真的是【" + decision.SubmitAnswer + "】吗？那我先写下来，小老师待会儿帮我看看呀。",
                    "（咬着笔头）写【" + decision.SubmitAnswer + "】……我怎么觉得不太对劲呢……",
                    "诶，是【" + decision.SubmitAnswer + "】吗？我写上去心里有点没底……"
                }, CtxSeed(7, ctx));
                decision.Tip = "这个答案不对。先别急着报答案，可以点“思路提示”看看关键步骤。";
                return decision;
            }

            // 4. 给出了新的关键思路点
            if (addedWeight > 0 && reachedThreshold)
            {
                decision.Intent = TutorIntent.GoodHint;
                decision.HitIndices = allHits;
                decision.Emotion = Emotion.Happy;
                decision.Reply = Pick(new[]
                {
                    "哦——我明白了！这么一想，答案就是【" + q.AnswerDisplay + "】！",
                    "等等，我接上了！所以应该写【" + q.AnswerDisplay + "】，对吧？",
                    "原来关键在这一步！那答案就是【" + q.AnswerDisplay + "】啦，我这就写！",
                    "思路全通了！答案是【" + q.AnswerDisplay + "】，小老师你看我推得对不对？"
                }, CtxSeed(8, ctx));
                decision.Tip = "关键点都点亮了，小焰自己得出了答案。";
                return decision;
            }

            if (addedWeight > 0)
            {
                decision.Intent = TutorIntent.Partial;
                decision.HitIndices = allHits;
                decision.Emotion = Emotion.Thinking;
                int next = FirstMissingAfter(q, ctx.ProgressMask, newlyHit);
                string nudge = next >= 0 ? q.Concepts[next].Nudge : "再往下想一步，答案就出来啦。";
                string prefix = Pick(new[]
                {
                    "嗯嗯，这个思路我记下啦！",
                    "哦，好像有点头绪了……",
                    "对哦，这一步我之前没想到！",
                    "原来要先这样做呀，我赶紧记在草稿本上！",
                    "唔……你这么一说，我好像开窍了一点点！",
                    "（认真点头）这一步我懂啦。"
                }, CtxSeed(9 + newlyHit.Count, ctx));
                decision.Reply = prefix + nudge;
                decision.Tip = "已经点亮一个关键点，继续顺着她的问题往下引导。";
                return decision;
            }

            // 5. 夸奖 / 安慰
            bool praise = ContainsAny(norm, PraiseTokens);
            bool encourage = ContainsAny(norm, EncourageTokens);
            if (praise || encourage)
            {
                if (encourage && (!praise || ctx.Mood < GameConfig.ShyMoodLine))
                {
                    decision.Intent = TutorIntent.Encourage;
                    decision.Emotion = ctx.Mood < GameConfig.ShyMoodLine ? Emotion.Shy : Emotion.Calm;
                    decision.Reply = Pick(new[]
                    {
                        "嗯！我不慌，小老师陪着我慢慢想。",
                        "呼——深呼吸。好，我重新看题，这次不急啦。",
                        "谢谢小老师，我心情好多了，我们再试一次！",
                        "嗯嗯……有你在我就没那么紧张了，我再试一次！",
                        "好，我把眼泪擦掉，我们慢慢来～",
                        "（吸了吸鼻子）小老师别嫌我慢哦，我再认真想想。"
                    }, CtxSeed(10, ctx));
                    decision.Tip = "安抚有效。等她平静下来，再给一个具体的思路提示。";
                }
                else
                {
                    decision.Intent = TutorIntent.Praise;
                    decision.Emotion = Emotion.Shy;
                    decision.Reply = Pick(new[]
                    {
                        "嘿嘿，被小老师一夸，我的脑袋都灵光啦！",
                        "真的吗？那我更有动力了！这题我们再一起看看～",
                        "嘻嘻，谢谢小老师！我会继续认真想的。",
                        "（脸有点红）小老师这么相信我，我一定不辜负你！",
                        "嘿嘿嘿……那我再想想，不能辜负小老师的夸奖！"
                    }, CtxSeed(11, ctx));
                    decision.Tip = "夸奖会提升心情，但别忘了把话题带回题目。";
                }
                return decision;
            }

            // 6. 重复了已经点亮的关键点
            if (allHits.Count > 0)
            {
                string nudge = NudgeFor(q, ctx.ProgressMask);
                decision.Intent = TutorIntent.Partial;
                decision.Emotion = Emotion.Thinking;
                decision.Reply = Pick(new[]
                {
                    "这个思路我刚才记住啦～然后呢？" + nudge,
                    "这一步我已经写在草稿上咯，换一个我还不确定的地方点拨我呗？" + nudge,
                    "嘿嘿，这点小老师讲过了哦～我还卡在后面这里：" + nudge
                }, CtxSeed(12, ctx));
                decision.Tip = "这一步已经讲过了，换下一个关键点试试。";
                return decision;
            }

            // 7. 跑题 / 没听懂
            bool confusedAbout = norm.Contains("不知道") || norm.Contains("不会") || norm.Contains("不懂");
            if (ctx.OffTopicStreak >= 2)
            {
                decision.Intent = TutorIntent.OffTopic;
                decision.Emotion = Emotion.Pout;
                decision.Reply = Pick(new[]
                {
                    "小老师！你是不是在逗我玩呀，作业还写不写啦？",
                    "哼，再说闲话我可要生气啦！我们明明还在写作业呢。",
                    "小老师——你再跑题，我就真的要闹脾气了哦！"
                }, CtxSeed(13, ctx));
                decision.Tip = "连续跑题会让小焰生气。点“思路提示”，把方向拉回题目。";
            }
            else if (confusedAbout)
            {
                decision.Intent = TutorIntent.OffTopic;
                decision.Emotion = Emotion.Confused;
                decision.Reply = Pick(new[]
                {
                    "诶？小老师是在考我吗？那我先说说我的卡点：",
                    "唔……小老师也没想好吗？那我先坦白我卡在哪儿：",
                    "没关系，小老师别急，我先把我不会的地方说出来："
                }, CtxSeed(14, ctx)) + NudgeFor(q, ctx.ProgressMask);
                decision.Tip = "不确定时可以先点击“思路提示”，再用自己的话讲给她听。";
            }
            else
            {
                decision.Intent = TutorIntent.OffTopic;
                decision.Emotion = Emotion.Confused;
                decision.Reply = Pick(new[]
                {
                    "诶？这个和题目有什么关系呀，我有点跟不上……",
                    "小老师，我刚刚没听懂，你是不是说到别的啦？",
                    "唔……这句话我听得云里雾里的，我们是在说这道题吗？",
                    "（歪头）小老师你说的我好像没接上……"
                }, CtxSeed(15, ctx)) + NudgeFor(q, ctx.ProgressMask);
                decision.Tip = "小焰没抓到重点。直接提示当前缺少的关键思路点会更有效。";
            }
            return decision;
        }

        // ------------------------------------------------------------------
        // 本地模型的其他“说话”场景：标题问候 / 开场白 / 提示 / 跳过 / 不耐烦 / 成绩单评语
        // 每一句都由这里生成，保证选择“本地模型”时也做到“每一句反馈都由 AI（本地模型）生成”。
        // ------------------------------------------------------------------

        /// <summary>标题页气泡问候（默认年级）。</summary>
        public static string TitleGreeting(int round)
        {
            return TitleGreeting(round, GameConfig.DefaultGrade);
        }

        /// <summary>标题页气泡问候（v1.3：带年级，切换年级后问候语也会跟着变）。</summary>
        public static string TitleGreeting(int round, int grade)
        {
            int g = GameConfig.ClampGrade(grade);
            string gname = GameConfig.GradeName(g);
            if (Persona.Personality != PersonalityRules.Genki)
            {
                return Persona.Apply(PersonaTitleGreeting(round, g));
            }
            return Persona.Apply(Pick(new[]
            {
                "小老师，我是" + gname + "的林小焰！今晚的作业也拜托你啦～我保证认真听！",
                "嘿嘿，小老师来啦！今晚是" + gname + "的题，好像有点难，你可要好好教我呀。",
                "（抱着" + gname + "的作业本跑过来）小老师小老师，今天也教教我嘛！",
                gname + "的作业我早就准备好啦——小老师，今晚也要耐心教我哦～",
                "本地模型已就位，不用 API Key 也能陪学——" + gname + "的小焰，我们开始吧！"
            }, unchecked(round * 131 + g * 19 + 17)));
        }

        /// <summary>每题开场白（支持换题后的衔接，以及重开一轮的轮次问候）。</summary>
        public static TutorDecision BuildGreeting(Question q, int index, int total, bool afterAdvance, int round, string lastResult)
        {
            var d = new TutorDecision { Source = "local" };
            if (q == null)
            {
                d.Emotion = Emotion.Calm;
                d.Reply = "小老师，我们开始吧！";
                return d;
            }
            string subject = GameConfig.SubjectName(q.Subject);
            string draft = q.InitialDraft ?? "";
            int seed = unchecked(index * 37 + round * 101 + total * 7 + 3);
            if (afterAdvance)
            {
                d.Emotion = Emotion.Thinking;
                string praisePrev = !string.IsNullOrEmpty(lastResult) && lastResult.StartsWith("对") ? "刚才那题讲得真清楚！" : "";
                d.Reply = Pick(new[]
                {
                    (praisePrev.Length > 0 ? praisePrev : "") + "第 " + (index + 1) + " 题来啦！是" + subject + "的「" + q.Topic + "」。" + draft,
                    "呼——下一题！" + subject + "「" + q.Topic + "」，我先看看题……" + draft,
                    "第 " + (index + 1) + " 题，" + subject + "「" + q.Topic + "」。小老师，这题也拜托你啦！" + draft
                }, seed);
            }
            else if (index == 0)
            {
                string extra = round > 1
                    ? "第 " + round + " 轮开始咯！"
                    : "今晚的作业一共 " + total + " 道题，我们一题一题来。";
                d.Emotion = Emotion.Calm;
                d.Reply = Pick(new[]
                {
                    extra + "第一题是" + subject + "的「" + q.Topic + "」。" + draft,
                    extra + "先看第一题：" + subject + "「" + q.Topic + "」。" + draft,
                    extra + "第一题是" + subject + "「" + q.Topic + "」，我先读一遍题：" + draft
                }, seed);
            }
            else
            {
                d.Emotion = Emotion.Calm;
                d.Reply = "第 " + (index + 1) + " 题：" + subject + "「" + q.Topic + "」。" + draft;
            }
            d.Reply = PersonaGreetingReply(d.Reply, q, index, total, afterAdvance, round, seed);
            d.InnerVoice = Persona.Apply(PersonaGreetingInnerVoice(q, index, afterAdvance, round));
            d.Reply = Persona.Apply(d.Reply);
            return d;
        }

        /// <summary>标题页问候时妹妹没说出口的心声（v1.5，张心怡/非元气人格有）。</summary>
        public static string TitleInnerVoice(int round, int grade)
        {
            return Persona.Apply(PersonaTitleInnerVoice(round, GameConfig.ClampGrade(grade)));
        }

        /// <summary>小焰拿到“思路提示”小纸条后的回应（提示正文由题目自带，本地模型负责递纸条与追问）。</summary>
        public static TutorDecision BuildHintReaction(Question q, string hintText, int hintIndex, int hintsLeft, TutorContext ctx)
        {
            if (ctx == null) ctx = new TutorContext();
            var d = new TutorDecision { Source = "local", Emotion = Emotion.Thinking };
            string lead;
            if (hintIndex <= 0)
            {
                lead = Pick(new[]
                {
                    "（撕下一张小纸条……）",
                    "（翻开思路提示本……）",
                    "（偷偷瞄了一眼小纸条）",
                    "（从铅笔盒里摸出一张纸条）"
                }, CtxSeed(20, ctx));
            }
            else
            {
                lead = hintsLeft > 0
                    ? Pick(new[] { "（再撕一张小纸条……）", "（翻到提示本的第二行……）" }, CtxSeed(21, ctx))
                    : Pick(new[] { "（今天是最后一张小纸条啦！）", "（把最后一张纸条摊开……）" }, CtxSeed(22, ctx));
            }
            string tail;
            if (hintsLeft > 0)
            {
                tail = Pick(new[]
                {
                    " 小老师，你会顺着这一步往下讲吗？",
                    " 看懂这一步之后，下一步该你来提醒我咯～",
                    " 唔……我好像抓住一点线头了，接下来呢？",
                    " 有这小纸条真好！不过我还是想听小老师讲一遍。"
                }, CtxSeed(23, ctx));
            }
            else
            {
                tail = Pick(new[]
                {
                    " 纸条用完啦，剩下的就靠小老师你讲给我听咯！",
                    " 没有小纸条了……小老师，你可要慢慢讲清楚呀。"
                }, CtxSeed(24, ctx));
            }
            d.Reply = lead + (hintText ?? "") + tail;
            d.Reply = PersonaHintReply(d.Reply, hintText, hintIndex, hintsLeft, ctx);
            d.InnerVoice = Persona.Apply(PersonaHintInnerVoice(hintText, hintIndex, hintsLeft, ctx));
            d.Reply = Persona.Apply(d.Reply);
            return d;
        }

        /// <summary>跳过本题时小焰的回应。</summary>
        public static TutorDecision BuildSkipReaction(Question q, TutorContext ctx)
        {
            if (ctx == null) ctx = new TutorContext();
            var d = new TutorDecision { Source = "local", Emotion = Emotion.Sad };
            if (ctx.Mood < GameConfig.ShyMoodLine)
            {
                d.Reply = Pick(new[]
                {
                    "呜……这题我真的想不出来，先空着吧……小老师下一题一定要讲慢一点。",
                    "对不起小老师，这题我脑子转不动了，先跳过好不好……我回头再订正。",
                    "（委屈地把笔放下）这题先空着吧……我是不是让你失望了？"
                }, CtxSeed(30, ctx));
            }
            else
            {
                d.Reply = Pick(new[]
                {
                    "唔……这题先空着吧，我把不会的地方圈起来，等会儿再订正。",
                    "好吧，这题先跳过……不过小老师，下一题你可要讲得再清楚一点哦。",
                    "（叹了口气）这题我先放一放，下一题我一定认真听！"
                }, CtxSeed(31, ctx));
            }
            d.Reply = PersonaSkipReply(d.Reply, ctx);
            d.InnerVoice = Persona.Apply(PersonaSkipInnerVoice(ctx));
            d.Reply = Persona.Apply(d.Reply);
            return d;
        }

        /// <summary>
        /// 小情绪：隔一会儿没等到小老师说话，小焰就不耐烦（level 1 撅嘴 → 4 火大）。
        /// </summary>
        public static TutorDecision BuildImpatientReaction(Question q, int level, TutorContext ctx)
        {
            if (ctx == null) ctx = new TutorContext();
            int lv = Math.Max(1, Math.Min(GameConfig.ImpatientLevelCap, level));
            var d = new TutorDecision { Source = "local", Emotion = Emotion.Impatient };
            string line;
            if (lv == 1)
            {
                line = Pick(new[]
                {
                    "唔……小老师？我笔尖都停半天啦，你还在吗？",
                    "小老师——我等了一小会儿咯，是不是在忙呀？",
                    "（轻轻叹了口气）……这题我还空着呢，小老师快理理我呀。",
                    "（用铅笔戳了戳草稿本）小老师，你怎么还不说话呀？"
                }, CtxSeed(40, ctx));
            }
            else if (lv == 2)
            {
                line = Pick(new[]
                {
                    "小老师，你怎么还不说话呀？我都开始咬笔头了！",
                    "喂——小老师！我的耐心快要见底啦，给点提示嘛～",
                    "哼，再不理我，我就要自己乱写一个答案糊弄过去啦！",
                    "（鼓起腮帮子）小老师——你到底有没有在听我说话呀？"
                }, CtxSeed(41, ctx));
            }
            else if (lv == 3)
            {
                line = Pick(new[]
                {
                    "我、我不耐烦了！小老师你再不讲，我就要闹小情绪啦！",
                    "等得我火气都上来了……小老师，快点给我指个方向嘛！",
                    "（敲了敲桌子）小老师——我等到花儿都谢啦！",
                    "哼！我都快没耐心了，小老师你倒是说句话呀！"
                }, CtxSeed(42, ctx));
            }
            else
            {
                line = Pick(new[]
                {
                    "哼！我真的生气啦！小老师你再不理我，这题我就空着不写了！",
                    "我不管我不管！小老师你太磨蹭了，快给我讲题！",
                    "（把作业本往前一推）不写了不写了——除非小老师马上给我提示！"
                }, CtxSeed(43, ctx));
            }
            string nudge = NudgeFor(q, ctx.ProgressMask);
            if (lv >= 2)
            {
                line += Pick(new[]
                {
                    " 我都卡在这儿了：" + nudge,
                    " 你倒是提醒我一下嘛：" + nudge
                }, CtxSeed(44 + lv, ctx));
            }
            line = PersonaImpatientReply(line, q, lv, ctx);
            d.Reply = Persona.Apply(line);
            d.InnerVoice = Persona.Apply(PersonaImpatientInnerVoice(q, lv, ctx));
            return d;
        }

        /// <summary>
        /// v1.7 时间理解机制：妹妹在题里待了约 1.5 分钟（之后每 90 秒），自己悟出了下一个关键点。
        /// 由本地模型生成此刻的台词与心声（在线模式走 online_ai 的 task=auto_understand），不直接给最终答案。
        /// </summary>
        public static TutorDecision BuildAutoUnderstandReaction(Question q, int conceptIndex, int understandCount, bool reachedThreshold, double seconds, TutorContext ctx)
        {
            if (ctx == null) ctx = new TutorContext();
            string concept = "这一步";
            if (q != null && q.Concepts != null && conceptIndex >= 0 && conceptIndex < q.Concepts.Length)
            {
                concept = q.Concepts[conceptIndex].Name ?? concept;
            }
            int seed = CtxSeed(50 + Math.Max(0, conceptIndex) * 5 + Math.Max(1, understandCount), ctx);
            var d = new TutorDecision { Source = "local", Emotion = reachedThreshold ? Emotion.Happy : Emotion.Thinking };
            string line;
            string inner;
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    line = reachedThreshold
                        ? Pick(new[] { "（自己对着题想了一会儿）唔……“" + concept + "”我好像自己琢磨明白了。小老师，接下来是不是可以试着写答案了？", "“" + concept + "”……我刚才自己慢慢想通了。小老师，你能帮我看看接下来该怎么写吗？" }, seed)
                        : Pick(new[] { "（自己盯着题看了一会儿）“" + concept + "”……我好像自己琢磨出一点了。小老师，我们顺着这里往下讲好不好？", "唔……“" + concept + "”这一步，我刚才一个人想了想，好像有点明白了。小老师，我有没有想对？" }, seed);
                    inner = Pick(new[] { "不想让小老师太累，我自己也悄悄试着想了想……原来真的能想通一点。", "一个人慢慢琢磨，好像也没那么难。……等她回来，我要告诉她我也有认真想。" }, seed);
                    break;
                case PersonalityRules.Tsundere:
                    line = reachedThreshold
                        ? Pick(new[] { "哼，别小看我——“" + concept + "”我自己想通了！小老师，接下来该写什么，你倒是说呀？", "（把笔一转）“" + concept + "”而已，本小姐自己想明白了。小老师，快看看我是不是可以写答案了？" }, seed)
                        : Pick(new[] { "哼……“" + concept + "”这一点，我自己也琢磨出来了，才不是非要小老师讲呢。……不过，后面你还是要负责讲完的。", "别以为只有小老师你会——“" + concept + "”我想通了一点。接下来你打算怎么教我？" }, seed);
                    inner = Pick(new[] { "才不是想在她面前表现……只是不想被她小看而已。", "她要是知道我一个人也想到了，会不会多夸我一句？……才不会承认我在等这句话。" }, seed);
                    break;
                case PersonalityRules.Kuudere:
                    line = reachedThreshold
                        ? "（安静地想了一会儿）“" + concept + "”通了。小老师，可以写答案了——你来确认。"
                        : "（安静地想了一会儿）“" + concept + "”……我自己想通了。小老师，下一步，讲。";
                    inner = Pick(new[] { "脑子自己转起来了。……比预想快。", "她不在的这几十秒，题反而清晰了。……有点安静得不习惯。" }, seed);
                    break;
                case PersonalityRules.Yandere:
                    line = reachedThreshold
                        ? "（自己盯着题看了一会儿，忽然轻声开口）“" + concept + "”……我好像自己琢磨明白了。小老师，你刚才在想谁呀？……现在看着我，教我把答案写完好不？"
                        : "（自己盯着题看了一会儿，忽然轻声开口）“" + concept + "”……我好像自己琢磨出一点了。小老师，你刚才没看我，是不是在看别的女生？……那你继续只教我一个，好不好？";
                    inner = Pick(new[] { "她没看我，我就自己把题想通……这样她会不会多看我一眼？只准看我一个女生。", "一个人想着题，脑子里却全是她……她只属于我就好了，只教我、只看我。" }, seed);
                    break;
                default:
                    line = reachedThreshold
                        ? Pick(new[] { "（自己想了半天，眼睛突然一亮）“" + concept + "”我懂啦！小老师，接下来是不是可以写答案了？", "啊！我自己把“" + concept + "”琢磨出来了！小老师，你看我是不是可以往下写了？" }, seed)
                        : Pick(new[] { "（自己想了半天，眼睛突然一亮）“" + concept + "”……我好像自己琢磨出一点了！小老师，我们接着往下讲吧？", "诶？我自己盯着题看了一会儿，“" + concept + "”好像有点明白了！小老师，我想得对不对呀？" }, seed);
                    inner = Pick(new[] { "嘿嘿，自己琢磨出来一点点，等她回来我一定要告诉她！", "一个人盯着题也能想通一点，我是不是变厉害了？" }, seed);
                    break;
            }
            d.Reply = Persona.Apply(line);
            d.InnerVoice = Persona.Apply(inner);
            return d;
        }

        /// <summary>成绩单上“妹妹说”的评语（本地模型版；失败时给出失败评语，隐藏人格使用专属评语）。</summary>
        public static string BuildResultComment(SessionResult r)
        {
            if (r == null) return "";
            return Persona.Apply(PersonaResultComment(r));
        }

        /// <summary>成绩单评语附带的心声（v1.5；张心怡/非元气人格有，供成绩单气泡追加显示）。</summary>
        public static string ResultInnerVoice(SessionResult r)
        {
            if (r == null) return "";
            return Persona.Apply(PersonaResultInnerVoice(r));
        }

        private static string YandereResultComment(SessionResult r)
        {
            int seed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + (int)r.Grade * 7 + r.TotalAttempts * 3) ^ (r.Failed ? 0x5bd1e995 : 0));
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "……时间到了呢。小老师，是你自己超时的哦，不是我的错。不过没关系——超时了，你就得留下来，再陪我久一点、再久一点，直到把每一道题都讲给我一个人听。",
                        "超——时——啦。小老师，你刚才是不是走神了？没关系，我等你，等多久都可以……只是下次，你的眼睛里不许有别的题目，也不许有别人。",
                        "三分钟过去了哦……小老师，你知不知道，等你的每一秒，我都在心里把你的名字默念一遍。罚你……再来一轮，只准教我。"
                    }, seed);
                }
                return Pick(new[]
                {
                    "……小老师，我的心掉到零度以下了。是你让我难过的哦。所以你要负责，把我哄回来——用一整晚，一整晚都不许走。",
                    "我的心……好像被冷落到结冰了呢。小老师，你要是不想看我难过，就一直一直陪着我，好不好？只陪着我一个人。",
                    "（低着头，声音发抖）……你是不是不喜欢我了？……不是？那就证明给我看。再教我一轮，不准看别人。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "全对哦，小老师。" + r.CorrectCount + "/" + r.TotalCount + "，用了 " + r.TotalSeconds.ToString("0", CultureInfo.InvariantCulture) + " 秒左右呢……真厉害。厉害得让我想把你藏起来，只教我一个人。",
                        "S 级呀……小老师这么会教，是不是也这样教过别人？……（小声）没有就好。从今以后，你只能教我。",
                        "满分呢。小老师，你夸我的时候，我心跳得好快。所以……你以后，只夸我一个人，好不好？"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级哦，小老师。就差一点点……你是不是故意留了一道题，好有理由下次再来教我？……真狡猾。不过我很喜欢。",
                        "嗯，A 级。小老师讲的每一句话我都记住了，一个字都没漏——就像我把你的名字记在心里一样。",
                        "答对 " + r.CorrectCount + " 题呢……小老师，下一次，我们把最后那一题也拿下。然后，你就只属于这本作业了哦。"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级……小老师，是不是我太笨了，你才讲得那么快？……没关系，下次你慢慢讲，我慢慢听，我们就有一整个晚上可以待在一起了。",
                        "答对 " + r.CorrectCount + "/" + r.TotalCount + "。有几题我明明会的……是不是因为看着你，就走神了？你要负责哦。",
                        "唔……B 级。小老师，别皱眉呀。你皱眉的样子，会让我想把那些做错的题全部擦掉——连同让你不开心的一切。"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级……小老师，是我还不够好，对不对？那你更要留下来教我了呀，一直教到我会为止。",
                        "才 " + r.CorrectCount + "/" + r.TotalCount + "……我把不会的地方都圈起来了，每一个圈旁边，都写了你的名字。",
                        "……分数不高呢。小老师，你不会因为这个就不理我了吧？不会的，对吧？那就再来一轮，看着我。"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级……小老师，你是不是对我失望了？……不要走。我改，我全都改。只要你还愿意教我。",
                        "分数好低呀……可是小老师，只要你还肯坐在我对面，我就觉得……比考满分还开心。",
                        "（拉住衣袖）这次不算……再来一轮，好不好？就我们两个人。"
                    }, seed);
            }
        }

        /// <summary>隐藏人格（张心怡）：同一判定结果下，用“百合 + 病娇”的口吻改写回应。</summary>
        private static string YandereRewrite(TutorDecision d, TutorContext ctx)
        {
            Question q = ctx != null ? ctx.Question : null;
            if (ctx == null) ctx = new TutorContext();
            string ans = q != null ? q.AnswerDisplay : "";
            switch (d.Intent)
            {
                case TutorIntent.Scold:
                    if (d.Emotion == Emotion.Sad)
                    {
                        return Pick(new[]
                        {
                            "……小老师，你凶我了。没关系的哦，我只允许你一个人凶我。因为你的每一句话，我都会一字不落地记下来呀。",
                            "（眼圈红了，却还在笑）你生气的时候，声音我也好喜欢……可是，下次能不能只对我一个人凶？不许对别人这样。",
                            "呜……被你凶了。可是比起难过，我更怕的是——你会不会也这样对别的女生说话？"
                        }, CtxSeed(60, ctx));
                    }
                    return Pick(new[]
                    {
                        "呵……小老师是在凶我吗？好啊，那我就把这股委屈记在小本本上……以后你要用一百句“喜欢”来还哦。",
                        "（歪头微笑）小老师，你凶我的样子……也好好看。不过我记仇的哦，全部记在这道题下面了。",
                        "哼……你凶我，我就当你是太在乎我了。可是，不许再有下次，不然我就把你的草稿本藏起来，让你只能来找我。"
                    }, CtxSeed(61, ctx));
                case TutorIntent.SubmitCorrect:
                    if (d.Reply != null && d.Reply.Contains("答案是【"))
                    {
                        return Pick(new[]
                        {
                            "哦——我明白了！答案是【" + ans + "】……对不对？小老师，你讲课的时候眼里只有这道题，可我眼里，从刚才到现在，只有你。",
                            "原来是这样……【" + ans + "】。小老师，你刚才那句话，我心跳都漏了一拍。答案我写下来了——这样，你就不能丢下我不管了哦。",
                            "关键原来在这儿……所以我应该写【" + ans + "】。小老师，这是你亲口告诉我的答案，我会一直记着，像记着你的声音一样。"
                        }, CtxSeed(62, ctx));
                    }
                    return Pick(new[]
                    {
                        "小老师说什么，我就写什么哦。【" + d.SubmitAnswer + "】……不过，下次只准告诉我一个人答案，不许再去教别的妹妹了。",
                        "诶？答案是【" + d.SubmitAnswer + "】呀……我信你。因为是小老师说的嘛，就算错了，我也愿意跟你一起错。",
                        "（认真写下）【" + d.SubmitAnswer + "】。小老师，你看，我多听你的话……是不是该奖励我，多陪我一会儿？"
                    }, CtxSeed(63, ctx));
                case TutorIntent.SubmitWrong:
                    return Pick(new[]
                    {
                        "写【" + d.SubmitAnswer + "】吗……小老师，你是故意的吧？让我写错，这样我就会多请教你一会儿，多依赖你一点，对不对？",
                        "唔……【" + d.SubmitAnswer + "】。我明明觉得不对，可我还是乖乖写了。因为是你说的呀……小老师，你要对我负责哦。",
                        "（咬着嘴唇）【" + d.SubmitAnswer + "】……我写了。要是错的话，小老师就得留下来，帮我一道一道改到对为止，不许走。"
                    }, CtxSeed(64, ctx));
                case TutorIntent.GoodHint:
                    return Pick(new[]
                    {
                        "哦——我明白了！这么一想，答案就是【" + ans + "】！……小老师，你刚才那句话，让我心跳了好快。你只能是我一个人的小老师哦。",
                        "接上了，接上了！所以是【" + ans + "】……小老师，我们好像心有灵犀一样。再靠近一点，好不好？",
                        "原来关键在这一步！那答案就是【" + ans + "】啦。小老师，你讲题的样子太温柔了……我会忍不住想一直装不会的。"
                    }, CtxSeed(65, ctx));
                case TutorIntent.Partial:
                    {
                        string nudge = NudgeFor(q, ctx.ProgressMask);
                        return Pick(new[]
                        {
                            "嗯……我记下来了。不过小老师，你对我这么耐心，是不是也想让我一直、一直依赖你呢？",
                            "（在草稿本上认真记下，旁边画了一颗小小的心）……这一步我懂啦。小老师，然后呢？你还想教我什么？",
                            "原来要先这样做呀……小老师说的每一句，我都想收藏起来。"
                        }, CtxSeed(66, ctx)) + nudge;
                    }
                case TutorIntent.Praise:
                    return Pick(new[]
                    {
                        "小老师夸我了……（脸红）那我可不可以贪心一点，让你以后只夸我一个人？别的女生，看一眼都不行哦。",
                        "嘿嘿……被小老师夸，比考一百分还开心。不过，这声夸奖，是只给我一个人的吧？",
                        "（把脸埋进作业本）……小老师，你再说一遍嘛。就一遍，我要把它记在心里最里面。"
                    }, CtxSeed(67, ctx));
                case TutorIntent.Encourage:
                    return Pick(new[]
                    {
                        "……好，我听你的。只要是小老师说的，我都听。因为……你是我的，对吧？",
                        "嗯……我不难过了。小老师只要还愿意哄我，我就什么都听你的。",
                        "（吸了吸鼻子，轻轻笑）小老师让我慢慢来，那我就慢慢来……反正，你会一直等我的，对吗？"
                    }, CtxSeed(68, ctx));
                default:
                    {
                        if (d.Emotion == Emotion.Pout)
                        {
                            return Pick(new[]
                            {
                                "小老师，你又在说别的事了呢……是我还不够吸引你吗？那我就把你的注意力，全部收回来哦。",
                                "哼……你再跑题，我就要生气了。我生气起来，可是会一直一直缠着你的哦。",
                                "小老师——你的脑子里，现在只能有我和这道题。别的，统统不许想。"
                            }, CtxSeed(69, ctx));
                        }
                        if (ctx.OffTopicStreak >= 2)
                        {
                            return Pick(new[]
                            {
                                "小老师，你再说闲话，我就把你的名字写到作业本封面上去……让所有人都知道，你是我的。",
                                "……别的话题，我不爱听。我只想听你讲题，听你叫我的名字。"
                            }, CtxSeed(70, ctx));
                        }
                        string lastMsg = Normalize(ctx.LastPlayerMessage ?? "");
                        if (lastMsg.Contains("不知道") || lastMsg.Contains("不会") || lastMsg.Contains("不懂"))
                        {
                            return Pick(new[]
                            {
                                "唔……小老师也没想好吗？没关系，那我先说说我卡在哪儿，小老师只要听着我就很开心了：",
                                "小老师别急，我把我不会的地方告诉你……你要认真听哦，只准听我一个人的："
                            }, CtxSeed(71, ctx)) + NudgeFor(q, ctx.ProgressMask);
                        }
                        return Pick(new[]
                        {
                            "唔……小老师说什么我都愿意听。不过，我们先写完作业好不好？写完了，你就只属于我了。",
                            "诶？这句话……我好像没听懂。小老师，你能不能看着我，再说一遍？",
                            "（歪着头，目光黏在你脸上）小老师，你刚才说什么呀？我光顾着看你了。"
                        }, CtxSeed(72, ctx)) + NudgeFor(q, ctx.ProgressMask);
                    }
            }
        }

        private static string BuildResultCommentNormal(SessionResult r)
        {
            if (r.Failed)
            {
                int failSeed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + r.TotalAttempts * 7) ^ 0x2545f491);
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "呜……超时太久，这一轮被判定失败了。小老师，后面是不是走神了呀？下次我们快一点、果断一点，把时间留给真正卡住的题！",
                        "时间超出了三分钟以上，辅导失败……小老师别灰心，下次我们提前看提示，别在一道题上耗太久，好吗？",
                        "超时被判负了……（抱着作业本）其实前面有几题我都快想出来了，下次小老师早点给我指个方向吧！"
                    }, failSeed);
                }
                return Pick(new[]
                {
                    "心情掉到谷底太久了，这一轮辅导失败……小老师，我其实不是真的生你的气，只是想要你多一点耐心。下次我们温柔一点，重新开始好不好？",
                    "呜……我的心情值见底超过一分钟，作业写不下去了。小老师，下次别凶我、别让我等太久，我们慢慢来。",
                    "这一轮因为我心情太差失败了……（低头）小老师，对不起。下次多夸夸我、别着急，我一定好好配合你。"
                }, failSeed);
            }
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            int correct = r.CorrectCount;
            int total = r.TotalCount;
            string seedKey = correct + "/" + total + "/" + quality(r);
            int seed = unchecked(seedKey.GetHashCode() * 31 + r.TotalAttempts * 7 + r.MaxCombo * 3);
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "哇——" + total + " 道题答对了 " + correct + " 道，才用了 " + time + "，拿到 " + score + " 分！小老师讲得太清楚了，我现在觉得自己什么题都不怕啦！",
                        "S 级！" + correct + "/" + total + " 全对，用时 " + time + "，连对最多 " + r.MaxCombo + " 题！小老师你就是我的专属名师～",
                        "嘿嘿，" + score + " 分！小老师每一句提示都像给我点了小灯泡，今晚的作业写得超开心！"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级！" + correct + "/" + total + " 题答对，拿到 " + score + " 分，用时 " + time + "。大部分题我都真的听懂啦，明天晚上还能继续教我吗？",
                        "金牌辅导官！就差一点点就满分啦～" + score + " 分，我先把错的那题圈起来，下次一定拿下！",
                        "嗯！" + score + " 分，A 级！小老师讲的思路我记在草稿本上了，下次我要自己推出来。"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级，" + score + " 分：答对 " + correct + "/" + total + "，用时 " + time + "。虽然有几题绕了远路，但我已经学会一步一步想啦。",
                        "唔，B 级！有几题小老师讲得太快了，我还没拐过弯来……下次慢一点，我一定能拿 A！",
                        "稳步带飞！" + score + " 分，错题我已经标出来了，下次我们先把这些再讲一遍好不好？"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级，" + score + " 分：对 " + correct + "/" + total + "，用时 " + time + "。唔……有几题我还是晕晕的，下次慢一点教我，我一定能跟上！",
                        "才拿到 " + score + " 分……小老师别急，我把我不会的地方都圈起来了，我们再来一遍吧！",
                        "C 级……（小声）其实有几题我差点就懂了，就是小老师催得太急啦，下次我们慢慢来好不好？"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级，" + score + " 分……小老师别叹气，我把我不会的地方都圈起来了，我们明天再一起加油！",
                        "唔，只答对 " + correct + "/" + total + " 题……不过我真的有在认真听！小老师，下次从最简单的开始教好不好？",
                        "这次只有 " + score + " 分……（低头）小老师，是不是我太笨了呀？……才不是！明天再教教我嘛。"
                    }, seed);
            }
        }

        private static string quality(SessionResult r)
        {
            return r.GradeTitle ?? "";
        }

        /// <summary>设置页“本地自检”：跑一遍理解、引导、小情绪三条链路，确认本地模型可用。</summary>
        public static bool SelfTest(out string summary)
        {
            Question q = QuestionBank.Get(QuestionBank.SetAIds[0]);
            if (q == null)
            {
                summary = "题库为空，本地模型不可用。";
                return false;
            }
            var ctx = new TutorContext { Question = q, Mood = GameConfig.InitialMood };
            TutorDecision partial = Analyze("先通分，把1/2化成3/6", ctx);
            TutorDecision off = Analyze("这道题先空着行吗，今晚吃火锅吧", ctx);
            TutorDecision imp = BuildImpatientReaction(q, 2, ctx);
            TutorDecision greetingDecision = BuildGreeting(q, 0, GameConfig.SessionQuestionCount, false, 1, "");
            bool ok = partial.Intent == TutorIntent.Partial && partial.Reply != null && partial.Reply.Length >= 8
                && off.Intent == TutorIntent.OffTopic && off.Reply != null && off.Reply.Length >= 6
                && imp.Emotion == Emotion.Impatient && imp.Reply != null && imp.Reply.Length >= 8
                && greetingDecision != null && !string.IsNullOrEmpty(greetingDecision.Reply);
            summary = ok
                ? "本地自检通过：理解、引导、开场与不耐烦小情绪台词均正常。"
                : "本地自检未通过：请检查题库与本地模型文件是否完整。";
            return ok;
        }

        // ------------------------------------------------------------------
        // 答案与情绪检测
        // ------------------------------------------------------------------

        public static bool IsScoldText(string input)
        {
            string norm = Normalize(input);
            if (norm.Length == 0) return false;
            // 玩家自嘲“我好笨/我真笨/我是不是很笨”不算责备小焰
            string scrubbed = norm;
            string[] selfMocks = { "我是不是很笨", "我好笨", "我真笨", "我太笨", "我笨死了", "我笨", "我太傻了", "我好傻" };
            for (int i = 0; i < selfMocks.Length; i++) scrubbed = scrubbed.Replace(selfMocks[i], "");
            return ContainsAny(scrubbed, ScoldTokens);
        }

        public static bool DetectAccepted(Question q, string norm, out string matchedRaw)
        {
            matchedRaw = q.AnswerDisplay;
            if (q == null) return false;
            if (q.AcceptedAnswers != null)
            {
                for (int i = 0; i < q.AcceptedAnswers.Length; i++)
                {
                    string raw = q.AcceptedAnswers[i];
                    string ans = Normalize(raw);
                    if (ans.Length == 0) continue;
                    bool hit = false;
                    if (norm == ans || norm.StartsWith(ans + "|")) hit = true;
                    else if (ans.Length >= 3 && ContainsAsAnswer(norm, ans)) hit = true;
                    else hit = MarkerBefore(norm, ans, ShortAnswerMarkers);
                    if (hit && !IsNegated(norm, ans))
                    {
                        matchedRaw = q.AnswerDisplay;
                        return true;
                    }
                }
            }
            if (q.AcceptedPatterns != null)
            {
                for (int i = 0; i < q.AcceptedPatterns.Length; i++)
                {
                    if (RegexMatchesNotNegated(q.AcceptedPatterns[i], norm))
                    {
                        matchedRaw = q.AnswerDisplay;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool DetectWrong(Question q, string norm, out string matchedWrongDisplay)
        {
            matchedWrongDisplay = null;
            if (q == null) return false;
            if (q.WrongAnswers != null)
            {
                for (int i = 0; i < q.WrongAnswers.Length; i++)
                {
                    string raw = q.WrongAnswers[i];
                    string ans = Normalize(raw);
                    if (ans.Length == 0) continue;
                    bool hit = norm == ans || norm.StartsWith(ans + "|") || MarkerBefore(norm, ans, StrongWrongMarkers);
                    if (hit && !IsNegated(norm, ans))
                    {
                        matchedWrongDisplay = raw;
                        return true;
                    }
                }
            }
            if (q.WrongPatterns != null)
            {
                for (int i = 0; i < q.WrongPatterns.Length; i++)
                {
                    if (RegexMatchesNotNegated(q.WrongPatterns[i], norm))
                    {
                        matchedWrongDisplay = ExtractWrongDisplay(q, norm);
                        return true;
                    }
                }
            }
            return false;
        }

        private static string ExtractWrongDisplay(Question q, string norm)
        {
            if (q.WrongAnswers != null)
            {
                for (int i = 0; i < q.WrongAnswers.Length; i++)
                {
                    string raw = q.WrongAnswers[i];
                    string n = Normalize(raw);
                    if (n.Length > 0 && norm.Contains(n)) return raw;
                }
            }
            // 回退：返回去掉首尾空白的原句的简短形式
            return null;
        }

        /// <summary>
        /// 判断 norm 中是否“完整地”出现了答案 ans（v1.3）：
        /// 避免把“1000”里的“100”、“3.5”里的“3”、“are”里的“a”误判成正确答案。
        /// </summary>
        private static bool ContainsAsAnswer(string norm, string ans)
        {
            if (string.IsNullOrEmpty(ans)) return false;
            int start = 0;
            while (start <= norm.Length - ans.Length)
            {
                int idx = norm.IndexOf(ans, start, StringComparison.Ordinal);
                if (idx < 0) return false;
                bool leftOk = true, rightOk = true;
                char first = ans[0];
                if (first >= '0' && first <= '9')
                {
                    char prev = idx > 0 ? norm[idx - 1] : '\0';
                    if ((prev >= '0' && prev <= '9') || prev == '.' || prev == '-') leftOk = false;
                }
                else if (first >= 'a' && first <= 'z')
                {
                    char prev = idx > 0 ? norm[idx - 1] : '\0';
                    if ((prev >= 'a' && prev <= 'z') || prev == '-') leftOk = false;
                }
                char last = ans[ans.Length - 1];
                int end = idx + ans.Length;
                if ((last >= '0' && last <= '9') || last == '.')
                {
                    char next = end < norm.Length ? norm[end] : '\0';
                    char next2 = end + 1 < norm.Length ? norm[end + 1] : '\0';
                    if (next >= '0' && next <= '9') rightOk = false;
                    if (next == '.' && next2 >= '0' && next2 <= '9') rightOk = false;
                }
                else if (last >= 'a' && last <= 'z')
                {
                    char next = end < norm.Length ? norm[end] : '\0';
                    if (next >= 'a' && next <= 'z') rightOk = false;
                }
                if (leftOk && rightOk) return true;
                start = idx + 1;
            }
            return false;
        }

        private static bool MarkerBefore(string norm, string answer, string[] markers)
        {
            if (string.IsNullOrEmpty(answer)) return false;
            char lastChar = answer[answer.Length - 1];
            string lookahead = "(?![0-9])";
            if (lastChar >= 'a' && lastChar <= 'z') lookahead = "(?![a-z0-9])";
            else if ((lastChar >= '0' && lastChar <= '9') || lastChar == '.') lookahead = "(?![0-9]|\\.[0-9])";
            for (int i = 0; i < markers.Length; i++)
            {
                string marker = Normalize(markers[i]);
                string pattern = Regex.Escape(marker) + Regex.Escape(answer) + lookahead;
                Match m = Regex.Match(norm, pattern);
                while (m.Success)
                {
                    bool negative = false;
                    if (m.Index > 0)
                    {
                        string before = norm.Substring(0, m.Index);
                        if (before.EndsWith("不") || before.EndsWith("别") || before.EndsWith("不要") ||
                            before.EndsWith("不是") || before.EndsWith("并非") || before.EndsWith("怎么会"))
                        {
                            negative = true;
                        }
                    }
                    if (!negative) return true;
                    m = m.NextMatch();
                }
            }
            return false;
        }

        private static bool IsNegated(string norm, string answerNorm)
        {
            if (string.IsNullOrEmpty(answerNorm)) return false;
            string[] negs = { "不是" + answerNorm, "并非" + answerNorm, "不写" + answerNorm, "别写" + answerNorm, "怎么会是" + answerNorm, "难道是" + answerNorm };
            for (int i = 0; i < negs.Length; i++)
            {
                if (norm.Contains(negs[i])) return true;
            }
            return false;
        }

        private static bool RegexMatchesNotNegated(string pattern, string norm)
        {
            if (string.IsNullOrEmpty(pattern)) return false;
            try
            {
                Match m = Regex.Match(norm, pattern);
                while (m.Success)
                {
                    bool negated = false;
                    if (m.Index > 0)
                    {
                        char prev = norm[m.Index - 1];
                        if (prev == '不' || prev == '别') negated = true;
                        if (m.Index >= 2)
                        {
                            string before2 = norm.Substring(m.Index - 2, 2);
                            if (before2 == "不是" || before2 == "并非" || before2 == "不要" || before2 == "难道" || before2 == "别写") negated = true;
                        }
                    }
                    if (!negated) return true;
                    m = m.NextMatch();
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            return false;
        }

        private static bool ContainsAny(string norm, string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string t = Normalize(tokens[i]);
                if (t.Length > 0 && norm.Contains(t)) return true;
            }
            return false;
        }

        private static int FirstMissingAfter(Question q, int existingMask, List<int> newlyHit)
        {
            if (q == null || q.Concepts == null) return -1;
            for (int i = 0; i < q.Concepts.Length; i++)
            {
                bool has = (existingMask & (1 << i)) != 0;
                if (!has && newlyHit != null && newlyHit.Contains(i)) has = true;
                if (!has) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // 台词挑选：混合上下文种子 + 位混合散列，让同样的意图也能说出不一样的话
        // ------------------------------------------------------------------

        private static int CtxSeed(int salt, TutorContext ctx)
        {
            unchecked
            {
                int s = salt * 7919 + 104729;
                if (ctx != null)
                {
                    s = s * 31 + ctx.Attempts * 17;
                    s = s * 31 + ctx.Combo * 7;
                    s = s * 31 + ctx.Mood * 3;
                    s = s * 31 + ctx.OffTopicStreak * 13;
                    s = s * 31 + (ctx.ProgressMask & 0xffff);
                    s = s * 31 + ctx.CurrentProgressWeight;
                    string m = ctx.LastPlayerMessage ?? "";
                    for (int i = 0; i < m.Length && i < 48; i++) s = s * 31 + m[i];
                    if (ctx.RecentMessages != null)
                    {
                        s = s * 31 + ctx.RecentMessages.Count * 997;
                        if (ctx.RecentMessages.Count > 0)
                        {
                            string last = ctx.RecentMessages[ctx.RecentMessages.Count - 1] ?? "";
                            s = s * 31 + last.Length * 131;
                        }
                    }
                }
                return s;
            }
        }

        private static string Pick(string[] arr, int seed)
        {
            if (arr == null || arr.Length == 0) return "";
            unchecked
            {
                uint h = (uint)seed;
                h ^= h >> 16; h *= 0x7feb352d;
                h ^= h >> 15; h *= 0x846ca68b;
                h ^= h >> 16;
                int idx = (int)(h % (uint)arr.Length);
                return arr[idx];
            }
        }
    }
}