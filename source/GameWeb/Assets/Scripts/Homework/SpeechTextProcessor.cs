using System;
using System.Collections.Generic;
using System.Text;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// v2.0：语音识别结果清洗与学科纠错（纯 C#，可被核心单测编译）。
    /// 网页 Web Speech API 与 Windows SAPI 识别都会经过这里：去掉口头填充词、规整全角字符，
    /// 并按当前学科把常见同音误识别词纠正回学科术语，提高识别准确率。
    /// </summary>
    public static class SpeechTextProcessor
    {
        private static readonly string[] LeadingFillers = { "嗯嗯嗯", "嗯嗯", "嗯", "呃呃", "呃", "啊这", "啊", "那个那个", "那个", "就是说", "额" };

        private static readonly Dictionary<string, string> MathFixes = new Dictionary<string, string>
        {
            { "通风", "通分" }, { "通份", "通分" }, { "约份", "约分" }, { "月分", "约分" },
            { "根豪", "根号" }, { "更号", "根号" }, { "倒树", "倒数" }, { "到数", "倒数" },
            { "平房根", "平方根" }, { "平方跟", "平方根" }, { "分只", "分子" }, { "分母子", "分母" },
            { "公因式", "公因式" }, { "解防程", "解方程" }, { "方成", "方程" }, { "不等试", "不等式" },
            { "三角行", "三角形" }, { "平行四边行", "平行四边形" }, { "圆住", "圆柱" }, { "圆追", "圆锥" }
        };

        private static readonly Dictionary<string, string> ChineseFixes = new Dictionary<string, string>
        {
            { "比玉", "比喻" }, { "拟仁", "拟人" }, { "夸章", "夸张" }, { "修词", "修辞" },
            { "主胃", "主谓" }, { "兵语", "宾语" }, { "定雨", "定语" }, { "状雨", "状语" },
            { "中心句", "中心句" }, { "过渡句", "过渡句" }, { "借物喻人", "借物喻人" }
        };

        private static readonly Dictionary<string, string> ScienceFixes = new Dictionary<string, string>
        {
            { "光树", "光速" }, { "滑动变组器", "滑动变阻器" }, { "化何价", "化合价" },
            { "元速", "元素" }, { "分只式", "分子式" }, { "光和作用", "光合作用" },
            { "呼吸做用", "呼吸作用" }, { "蒸腾做用", "蒸腾作用" }, { "浮礼", "浮力" }, { "压墙", "压强" }
        };

        public static string CleanRecognized(string raw, Subject subject, string currentDraft, out string note)
        {
            note = "";
            string s = Normalize(raw);
            if (s.Length == 0) return "";

            // 去掉开头口头填充词（保留至少 1 个有效字符）
            bool stripped = true;
            while (stripped)
            {
                stripped = false;
                for (int i = 0; i < LeadingFillers.Length; i++)
                {
                    string f = LeadingFillers[i];
                    if (s.Length > f.Length && s.StartsWith(f, StringComparison.Ordinal))
                    {
                        string rest = s.Substring(f.Length).TrimStart(' ', ',', '，', '、', '。', '…');
                        if (rest.Length >= 2)
                        {
                            s = rest;
                            stripped = true;
                            break;
                        }
                    }
                }
            }

            // 若当前输入框已有草稿，识别结果重复了草稿开头，则去掉重复部分
            string draft = Normalize(currentDraft);
            if (draft.Length >= 2 && s.Length > draft.Length && s.StartsWith(draft, StringComparison.Ordinal))
            {
                string rest = s.Substring(draft.Length).TrimStart(' ', ',', '，', '、');
                if (rest.Length >= 1)
                {
                    s = rest;
                    note = "已去掉与草稿重复的部分";
                }
            }

            int fixes = 0;
            s = ApplyFixes(s, MathFixes, ref fixes);
            switch (subject)
            {
                case Subject.Math:
                case Subject.Physics:
                case Subject.Chemistry:
                    s = ApplyFixes(s, MathFixes, ref fixes);
                    if (subject != Subject.Math) s = ApplyFixes(s, ScienceFixes, ref fixes);
                    break;
                case Subject.Chinese:
                    s = ApplyFixes(s, ChineseFixes, ref fixes);
                    break;
                case Subject.Science:
                case Subject.Biology:
                    s = ApplyFixes(s, ScienceFixes, ref fixes);
                    break;
            }
            if (fixes > 0)
            {
                note = (string.IsNullOrEmpty(note) ? "" : note + "；") + "已按学科纠正 " + fixes + " 处";
            }
            return s.Trim();
        }

        public static string CleanRecognized(string raw, Subject subject, string currentDraft)
        {
            string note;
            return CleanRecognized(raw, subject, currentDraft, out note);
        }

        /// <summary>空白折叠 + 全角英文/数字转半角 + 中文标点规整（不改变汉字）。</summary>
        public static string Normalize(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return "";
            var sb = new StringBuilder(s.Length);
            bool lastSpace = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '０' && c <= '９') c = (char)('0' + (c - '０'));
                else if (c >= 'Ａ' && c <= 'Ｚ') c = (char)('A' + (c - 'Ａ'));
                else if (c >= 'ａ' && c <= 'ｚ') c = (char)('a' + (c - 'ａ'));
                if (c == '　') c = ' ';
                if (char.IsWhiteSpace(c))
                {
                    if (!lastSpace) { sb.Append(' '); lastSpace = true; }
                    continue;
                }
                lastSpace = false;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private static string ApplyFixes(string s, Dictionary<string, string> map, ref int count)
        {
            if (string.IsNullOrEmpty(s)) return s;
            foreach (KeyValuePair<string, string> kv in map)
            {
                if (kv.Key == kv.Value) continue;
                if (s.IndexOf(kv.Key, StringComparison.Ordinal) >= 0)
                {
                    s = s.Replace(kv.Key, kv.Value);
                    count++;
                }
            }
            return s;
        }
    }
}