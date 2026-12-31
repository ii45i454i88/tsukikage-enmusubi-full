using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// v1.3 题库：9 个年级（小学一年级 → 小学五年级、初中一年级 → 初中四年级），
    /// 每个年级 2 套题卷（A 卷 / B 卷），每卷 12 题；卷内难度按 1 → 2 → 3 递进（每档 4 题，由易到难）。
    /// 覆盖数学、语文、英语、科学、物理、化学、生物、历史、地理、道法 10 个学科。
    /// 每道题都带有“关键思路点（ConceptRule）”“两条思路提示”“可接受答案 / 错误答案”和一段“参考引导语（Gold）”。
    /// 题目数据按年级拆分在同目录的 Bank 子目录（Grade01.cs ~ Grade09.cs），本文件只放注册表与构造辅助方法。
    /// 注意：本文件会被 csc（C# 5 编译器）编译进核心测试，请勿使用 C# 6+ 语法。
    /// </summary>
    public static partial class QuestionBank
    {
        private static List<Question> _all;
        private static Dictionary<string, Question> _index;
        private static string[][][] _gradeSets;   // [grade][setIndex][questionIndex]，卷内按难度升序

        public static readonly int GradeCount = GameConfig.GradeCount;
        public const int SetsPerGrade = 2;
        public const int QuestionsPerSet = GameConfig.SessionQuestionCount;
        public const int QuestionsPerGrade = QuestionsPerSet * SetsPerGrade;

        /// <summary>兼容旧接口：A 卷 = 默认年级（初二）的 A 卷。</summary>
        public static string[] SetAIds { get { EnsureBuilt(); return _gradeSets[GameConfig.DefaultGrade][0]; } }

        /// <summary>兼容旧接口：B 卷 = 默认年级（初二）的 B 卷。</summary>
        public static string[] SetBIds { get { EnsureBuilt(); return _gradeSets[GameConfig.DefaultGrade][1]; } }

        public static int SetCount { get { return SetsPerGrade; } }

        public static string[] GetSetIds(int grade, int setIndex)
        {
            EnsureBuilt();
            return _gradeSets[GameConfig.ClampGrade(grade)][NormalizeSet(setIndex)];
        }

        public static string[] SetAt(int grade, int setIndex)
        {
            return GetSetIds(grade, setIndex);
        }

        private static int NormalizeSet(int setIndex)
        {
            int s = setIndex % SetsPerGrade;
            return s < 0 ? s + SetsPerGrade : s;
        }

        public static List<Question> All()
        {
            EnsureBuilt();
            return new List<Question>(_all);
        }

        public static Question Get(string id)
        {
            EnsureBuilt();
            if (string.IsNullOrEmpty(id)) return null;
            Question q;
            return _index.TryGetValue(id, out q) ? q : null;
        }

        public static List<Question> GetSet(string[] ids)
        {
            var list = new List<Question>();
            if (ids == null) return list;
            for (int i = 0; i < ids.Length; i++)
            {
                Question q = Get(ids[i]);
                if (q != null) list.Add(q);
            }
            return list;
        }

        /// <summary>取某年级某套题卷的 12 道题（按难度由易到难排序）。</summary>
        public static List<Question> GetGradeSet(int grade, int setIndex)
        {
            return GetSet(GetSetIds(grade, setIndex));
        }

        /// <summary>取某年级全部 24 道题（A 卷 12 题 + B 卷 12 题）。</summary>
        public static List<Question> GetGrade(int grade)
        {
            var list = GetGradeSet(grade, 0);
            list.AddRange(GetGradeSet(grade, 1));
            return list;
        }

        private static void EnsureBuilt()
        {
            if (_all != null) return;
            var bank = new List<Question>(GradeCount * QuestionsPerGrade);
            AddGrade1(bank);
            AddGrade2(bank);
            AddGrade3(bank);
            AddGrade4(bank);
            AddGrade5(bank);
            AddGrade6(bank);
            AddGrade7(bank);
            AddGrade8(bank);
            AddGrade9(bank);
            AddGrade10(bank);
            AddGrade11(bank);
            AddGrade12(bank);

            _index = new Dictionary<string, Question>();
            for (int i = 0; i < bank.Count; i++)
            {
                Question q = bank[i];
                if (q == null || string.IsNullOrEmpty(q.Id)) continue;
                if (!_index.ContainsKey(q.Id)) _index[q.Id] = q;
            }

            var buckets = new List<Question>[GradeCount][];
            for (int g = 0; g < GradeCount; g++)
            {
                buckets[g] = new List<Question>[SetsPerGrade];
                for (int s = 0; s < SetsPerGrade; s++) buckets[g][s] = new List<Question>();
            }
            for (int i = 0; i < bank.Count; i++)
            {
                Question q = bank[i];
                if (q == null || string.IsNullOrEmpty(q.Id) || q.Id.Length < 4) continue;
                // 题号格式：g{年级数字}{a|b}_q{01..12}，例如 g7a_q01 = 初二 A 卷第 1 题；v1.4 起年级可以是两位（g10a_q01 = 高一 A 卷第 1 题）
                if (q.Id[0] != 'g') continue;
                int p = 1;
                int gnum = 0;
                int digits = 0;
                while (p < q.Id.Length && q.Id[p] >= '0' && q.Id[p] <= '9')
                {
                    gnum = gnum * 10 + (q.Id[p] - '0');
                    p++;
                    digits++;
                }
                if (digits == 0 || p >= q.Id.Length) continue;
                int g = gnum - 1;
                int s = q.Id[p] == 'a' ? 0 : (q.Id[p] == 'b' ? 1 : -1);
                if (g < 0 || g >= GradeCount || s < 0) continue;
                buckets[g][s].Add(q);
            }

            _gradeSets = new string[GradeCount][][];
            for (int g = 0; g < GradeCount; g++)
            {
                _gradeSets[g] = new string[SetsPerGrade][];
                for (int s = 0; s < SetsPerGrade; s++)
                {
                    List<Question> ordered = SortByDifficulty(buckets[g][s]);
                    var ids = new string[ordered.Count];
                    for (int i = 0; i < ordered.Count; i++) ids[i] = ordered[i].Id;
                    _gradeSets[g][s] = ids;
                }
            }
            _all = bank;
        }

        /// <summary>稳定排序：按 Difficulty 升序，难度相同的保持录入顺序。</summary>
        private static List<Question> SortByDifficulty(List<Question> list)
        {
            var result = new List<Question>(list);
            for (int i = 1; i < result.Count; i++)
            {
                Question cur = result[i];
                int j = i - 1;
                while (j >= 0 && result[j].Difficulty > cur.Difficulty)
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = cur;
            }
            return result;
        }

        // ------------------------------------------------------------------
        // v1.4 随机抽题：每次打开/重开都从题库随机抽 12 题，并按难度由易到难排序
        // ------------------------------------------------------------------

        /// <summary>从题号里解析年级下标（g1a_q01 → 0，g10a_q01 → 9）；解析失败返回 -1。</summary>
        public static int GradeOfId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length < 4 || id[0] != 'g') return -1;
            int p = 1;
            int gnum = 0;
            int digits = 0;
            while (p < id.Length && id[p] >= '0' && id[p] <= '9')
            {
                gnum = gnum * 10 + (id[p] - '0');
                p++;
                digits++;
            }
            if (digits == 0 || p >= id.Length) return -1;
            return gnum - 1;
        }

        private static List<Question> FilterPool(int grade, int stage, int subjectFilter, int mode)
        {
            var list = new List<Question>();
            for (int i = 0; i < _all.Count; i++)
            {
                Question q = _all[i];
                if (q == null) continue;
                int qg = GradeOfId(q.Id);
                if (qg < 0) continue;
                if (mode == 0) { if (qg != grade) continue; }
                else { if (qg == grade || GameConfig.StageOf(qg) != stage) continue; }
                if (subjectFilter >= 0 && (int)q.Subject != subjectFilter) continue;
                list.Add(q);
            }
            return list;
        }

        private static void AddPool(List<Question> picked, HashSet<string> pickedIds, List<Question> pool, int want, Random rng)
        {
            if (pool == null || pool.Count == 0) return;
            var copy = new List<Question>(pool);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Question tmp = copy[i];
                copy[i] = copy[j];
                copy[j] = tmp;
            }
            for (int i = 0; i < copy.Count && picked.Count < want; i++)
            {
                Question q = copy[i];
                if (q == null || pickedIds.Contains(q.Id)) continue;
                pickedIds.Add(q.Id);
                picked.Add(q);
            }
        }

        /// <summary>稳定排序：按 Difficulty 升序（同难度保留抽题时的随机顺序）。</summary>
        private static List<Question> SortMixedByDifficulty(List<Question> list)
        {
            var result = new List<Question>(list);
            for (int i = 1; i < result.Count; i++)
            {
                Question cur = result[i];
                int j = i - 1;
                while (j >= 0 && result[j].Difficulty > cur.Difficulty)
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = cur;
            }
            return result;
        }

        /// <summary>
        /// 随机抽一组题（默认 12 题）：
        ///  1. 先抽「本年级 + 选定学科」的全部题目；
        ///  2. 不够时从「同学段其他年级 + 选定学科」补；
        ///  3. 仍不够时从「本年级其他学科」补，再不够就从「同学段其他学科」补，最后从全库补。
        /// subjectFilter = -1 表示不限学科。抽完按 Difficulty 由易到难排序（同难度内保持随机顺序）。
        /// </summary>
        public static List<Question> DrawRandom(int grade, int subjectFilter, int count, int seed)
        {
            EnsureBuilt();
            int g = GameConfig.ClampGrade(grade);
            int stage = GameConfig.StageOf(g);
            int want = count > 0 ? count : QuestionsPerSet;
            if (subjectFilter < -1 || subjectFilter > 9) subjectFilter = -1;
            if (want > _all.Count) want = _all.Count;
            var rng = new Random(seed);
            var picked = new List<Question>();
            var pickedIds = new HashSet<string>();
            AddPool(picked, pickedIds, FilterPool(g, stage, subjectFilter, 0), want, rng);
            if (picked.Count < want) AddPool(picked, pickedIds, FilterPool(g, stage, subjectFilter, 1), want, rng);
            if (picked.Count < want && subjectFilter >= 0) AddPool(picked, pickedIds, FilterPool(g, stage, -1, 0), want, rng);
            if (picked.Count < want) AddPool(picked, pickedIds, FilterPool(g, stage, -1, 1), want, rng);
            if (picked.Count < want) AddPool(picked, pickedIds, _all, want, rng);
            return SortMixedByDifficulty(picked);
        }

        /// <summary>当前时间种子：每次打开/重开都不一样。</summary>
        public static int TimeSeed()
        {
            return unchecked((int)(DateTime.UtcNow.Ticks & 0x7fffffff));
        }

        // ------------------------------------------------------------------
        // 题目构造辅助（供各年级 Bank 文件使用）
        // ------------------------------------------------------------------

        /// <summary>把 "a|b|c" 这样的竖线分隔字符串拆成数组。</summary>
        private static string[] T(string pipe)
        {
            if (string.IsNullOrEmpty(pipe)) return new string[0];
            string[] raw = pipe.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new List<string>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                string t = raw[i].Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list.ToArray();
        }

        /// <summary>关键思路点：tokens 用 "|" 分隔多个可命中的关键词/短语。</summary>
        private static ConceptRule C(string name, string tokens, string nudge, int weight = 1)
        {
            return new ConceptRule(name, T(tokens), nudge, weight);
        }

        private static string Esc(string s)
        {
            return Regex.Escape(s ?? "");
        }

        private static int SafeThreshold(int threshold, ConceptRule[] concepts)
        {
            int total = 0;
            if (concepts != null)
            {
                for (int i = 0; i < concepts.Length; i++) total += Math.Max(1, concepts[i].Weight);
            }
            if (total <= 0) return 1;
            if (threshold <= 0) threshold = Math.Min(2, total);
            if (threshold > total) threshold = total;
            return threshold;
        }

        private static Question Assemble(string id, Subject subject, string topic, int difficulty, string prompt,
            string answer, string draft, string explanation, ConceptRule[] concepts, string[] hints,
            string[] accepted, string[] acceptedPatterns, string[] wrong, string[] wrongPatterns, string gold)
        {
            return new Question
            {
                Id = id,
                Subject = subject,
                Topic = topic,
                Difficulty = difficulty,
                Prompt = prompt,
                AnswerDisplay = answer,
                InitialDraft = draft,
                Explanation = explanation,
                SolveThreshold = SafeThreshold(0, concepts),
                Concepts = concepts ?? new ConceptRule[0],
                Hints = hints ?? new string[0],
                AcceptedAnswers = accepted ?? new string[0],
                AcceptedPatterns = acceptedPatterns ?? new string[0],
                WrongAnswers = wrong ?? new string[0],
                WrongPatterns = wrongPatterns ?? new string[0],
                WrongFeedback = new string[0],
                ExtraFacts = new string[0],
                Gold = gold ?? ""
            };
        }

        // ---- 1) 数值 / 含未知数答案的填空或计算题 ----
        // answer 例："69"、"x=16"、"0.48"、"1/2"；wrongPipe 例："66|63|59"（竖线分隔的错误答案）
        private static Question Num(string id, Subject subject, string topic, int difficulty, string prompt,
            string answer, string draft, string explanation, ConceptRule[] concepts,
            string hint1, string hint2, string wrongPipe, string gold, int threshold = 2)
        {
            string ans = (answer ?? "").Trim();
            string an = LocalTutorAI.Normalize(ans);
            var accepted = new List<string>();
            var patterns = new List<string>();
            if (an.Length > 0)
            {
                accepted.Add(ans);
                Match vm = Regex.Match(an, "^([a-z])=(-?[0-9]+(?:\\.[0-9]+)?)$");
                if (vm.Success)
                {
                    string varName = vm.Groups[1].Value;
                    string rhs = vm.Groups[2].Value;
                    accepted.Add(varName + "=" + rhs);
                    if (!accepted.Contains(rhs)) accepted.Add(rhs);
                    patterns.Add("^" + varName + "=" + Esc(rhs) + "$");
                    patterns.Add("^" + Esc(rhs) + "$");
                    patterns.Add("(等于|得|是|答案|结果|填|为|得到|所以|因此|=)" + Esc(rhs) + "$");
                }
                else
                {
                    string esc = Esc(an);
                    patterns.Add("^" + esc + "$");
                    patterns.Add("(等于|得|是|答案|结果|填|为|得到|所以|因此|=)" + esc + "$");
                }
            }
            string[] wrongs = T(wrongPipe);
            var wrong = new List<string>();
            var wrongPatterns = new List<string>();
            for (int i = 0; i < wrongs.Length; i++)
            {
                string wn = LocalTutorAI.Normalize(wrongs[i]);
                if (wn.Length == 0) continue;
                wrong.Add(wrongs[i]);
                string we = Esc(wn);
                wrongPatterns.Add("^" + we + "$");
                wrongPatterns.Add("(答案|结果是|所以是|就是|等于|填|得|是|选|写|=)" + we + "$");
            }
            return Assemble(id, subject, topic, difficulty, prompt, ans, draft, explanation, concepts,
                new[] { hint1, hint2 }, accepted.ToArray(), patterns.ToArray(), wrong.ToArray(), wrongPatterns.ToArray(), gold);
        }

        // ---- 2) 单项选择题（A–D），给出正确选项字母与选项关键词（可为空） ----
        // wrongKeywordsPipe：其他干扰项的关键词（可选），例："any|an|a"
        private static Question Choice(string id, Subject subject, string topic, int difficulty, string prompt,
            string letter, string keyword, string wrongKeywordsPipe,
            string draft, string explanation, ConceptRule[] concepts,
            string hint1, string hint2, string gold, int threshold = 2)
        {
            string L = (letter ?? "").Trim().ToUpperInvariant();
            string l = L.ToLowerInvariant();
            string kw = (keyword ?? "").Trim();
            string kwn = LocalTutorAI.Normalize(kw);
            string display = string.IsNullOrEmpty(kw) ? L : L + "（" + kw + "）";

            var accepted = new List<string> { L, "选" + L, "答案" + L, "答案是" + L, L + "项", "选项" + L, "应该选" + L, "应选" + L, "所以选" + L };
            var patterns = new List<string>();
            patterns.Add("^" + l + "(项|选项)?$");
            patterns.Add("(选|答案|应该选|应选|所以选|填|就是|是|为|用)" + l + "(项|选项)?$");
            if (kwn.Length > 0)
            {
                accepted.Add(kw);
                accepted.Add("选" + kw);
                accepted.Add("答案是" + kw);
                string ke = Esc(kwn);
                patterns.Add("^" + ke + "$");
                patterns.Add("(选|答案|应该选|应选|所以选|填|用|是|就是|为)" + ke + "$");
            }

            var wrong = new List<string>();
            var wrongPatterns = new List<string>();
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < letters.Length; i++)
            {
                if (letters[i] == L) continue;
                string wl = letters[i].ToLowerInvariant();
                wrong.Add(letters[i]);
                wrong.Add("选" + letters[i]);
                wrong.Add(letters[i] + "项");
                wrong.Add("选项" + letters[i]);
                wrongPatterns.Add("^" + wl + "(项|选项)?$");
                wrongPatterns.Add("(选|答案|应该选|应选|所以选|填|就是|是|为|用)" + wl + "(项|选项)?$");
            }
            string[] wks = T(wrongKeywordsPipe);
            for (int i = 0; i < wks.Length; i++)
            {
                string wkn = LocalTutorAI.Normalize(wks[i]);
                if (wkn.Length == 0 || wkn == kwn || wkn == l) continue;
                if (wrong.Contains(wks[i])) continue;
                wrong.Add(wks[i]);
                string we = Esc(wkn);
                wrongPatterns.Add("^" + we + "$");
                wrongPatterns.Add("(选|答案|应该选|应选|所以选|填|用|是|就是|为)" + we + "$");
            }
            return Assemble(id, subject, topic, difficulty, prompt, display, draft, explanation, concepts,
                new[] { hint1, hint2 }, accepted.ToArray(), patterns.ToArray(), wrong.ToArray(), wrongPatterns.ToArray(), gold);
        }

        // ---- 3) 文字 / 关键词 / 短语题 ----
        // acceptedPipe：可接受的写法（第一个通常是标准答案）；wrongPipe：典型错误写法
        private static Question Text(string id, Subject subject, string topic, int difficulty, string prompt,
            string answer, string draft, string explanation, ConceptRule[] concepts,
            string hint1, string hint2, string acceptedPipe, string wrongPipe, string gold, int threshold = 2)
        {
            string ans = (answer ?? "").Trim();
            string[] accs = T(acceptedPipe);
            var accepted = new List<string>();
            if (ans.Length > 0) accepted.Add(ans);
            for (int i = 0; i < accs.Length; i++)
            {
                if (!accepted.Contains(accs[i])) accepted.Add(accs[i]);
            }
            var patterns = new List<string>();
            for (int i = 0; i < accepted.Count; i++)
            {
                string an = LocalTutorAI.Normalize(accepted[i]);
                if (an.Length == 0) continue;
                string ae = Esc(an);
                patterns.Add("^" + ae + "$");
                patterns.Add("(是|答案|选|填|就是|应该是|所以是|为|叫做?|称为|即)" + ae + "$");
            }
            string[] wrongs = T(wrongPipe);
            var wrong = new List<string>();
            var wrongPatterns = new List<string>();
            for (int i = 0; i < wrongs.Length; i++)
            {
                string wn = LocalTutorAI.Normalize(wrongs[i]);
                if (wn.Length == 0) continue;
                if (accepted.Contains(wrongs[i])) continue;
                wrong.Add(wrongs[i]);
                string we = Esc(wn);
                wrongPatterns.Add("^" + we + "$");
                wrongPatterns.Add("(答案|结果是|所以是|就是|应该选|应该填|是|填|选|写)" + we + "$");
            }
            return Assemble(id, subject, topic, difficulty, prompt, ans, draft, explanation, concepts,
                new[] { hint1, hint2 }, accepted.ToArray(), patterns.ToArray(), wrong.ToArray(), wrongPatterns.ToArray(), gold);
        }

        // ---- 4) 判断题：answer 传 "对" 或 "错" ----
        private static Question Judge(string id, Subject subject, string topic, int difficulty, string prompt,
            bool correct, string draft, string explanation, ConceptRule[] concepts,
            string hint1, string hint2, string gold, int threshold = 2)
        {
            string ans = correct ? "对" : "错";
            string acceptedPipe = correct ? "对|正确|对的|是的|没错|true|yes" : "错|错误|错的|不对|不是|false|no";
            string wrongPipe = correct ? "错|错误|错的|不对|不是|false" : "对|正确|对的|是的|true";
            Question q = Text(id, subject, topic, difficulty, prompt, ans, draft, explanation, concepts,
                hint1, hint2, acceptedPipe, wrongPipe, gold, threshold);
            q.AnswerDisplay = correct ? "√（对）" : "×（错）";
            return q;
        }

        // ---- 5) 全手写题（翻译、改错、多空、复杂阅读表达等） ----
        private static Question Raw(string id, Subject subject, string topic, int difficulty, string prompt,
            string answer, string draft, string explanation, int threshold, ConceptRule[] concepts,
            string[] hints, string[] accepted, string[] acceptedPatterns, string[] wrong, string[] wrongPatterns, string gold)
        {
            Question q = Assemble(id, subject, topic, difficulty, prompt, answer, draft, explanation, concepts, hints,
                accepted, acceptedPatterns, wrong, wrongPatterns, gold);
            q.SolveThreshold = Math.Max(1, Math.Min(threshold, Math.Max(1, q.TotalWeight)));
            return q;
        }
    }
}