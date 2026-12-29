using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Tsukikage
{
    [Serializable]
    public class StoryChoice
    {
        public string text;
        public string gotoLabel;
        public int affSui;
        public int affShio;
        public string flag;
        public string require;
    }

    [Serializable]
    public class StoryLine
    {
        public string label;
        public string who;
        public string text;
        public string bg;
        public string bgm;
        public string se;
        public string chara;
        public string pos;
        public string emo;
        public string fx;
        public string card;
        public string gotoLabel;
        public string end;
        public string require;
        public string flag;
        public int affSui;
        public int affShio;
        public StoryChoice[] choice;
        public float wait;
    }

    [Serializable]
    public class StoryChapter
    {
        public string id;
        public string title;
        public string bgm;
        public StoryLine[] lines;
    }

    [Serializable]
    public class StoryBook
    {
        public StoryChapter[] chapters;
    }

    /// <summary>剧本库与条件求值。</summary>
    public class StoryLib
    {
        public List<StoryChapter> Chapters = new List<StoryChapter>();
        private Dictionary<string, StoryChapter> _byId = new Dictionary<string, StoryChapter>();
        private Dictionary<string, KeyValuePair<StoryChapter, int>> _labels =
            new Dictionary<string, KeyValuePair<StoryChapter, int>>();

        public void LoadAll()
        {
            var index = Resources.Load<TextAsset>("Story/index");
            var names = new List<string>();
            if (index != null)
            {
                foreach (var l in index.text.Split('\n'))
                {
                    var s = l.Trim();
                    if (s.Length > 0 && !s.StartsWith("#")) names.Add(s);
                }
            }
            foreach (var n in names)
            {
                var ta = Resources.Load<TextAsset>("Story/" + n);
                if (ta == null)
                {
                    Debug.LogWarning("missing story " + n);
                    continue;
                }
                var ch = JsonUtility.FromJson<StoryChapter>(ta.text);
                if (ch == null || ch.lines == null) continue;
                Chapters.Add(ch);
                _byId[ch.id] = ch;
                for (int i = 0; i < ch.lines.Length; i++)
                {
                    var lab = ch.lines[i].label;
                    if (!string.IsNullOrEmpty(lab)) _labels[lab] = new KeyValuePair<StoryChapter, int>(ch, i);
                }
            }
            Debug.Log("[Story] chapters=" + Chapters.Count + " labels=" + _labels.Count);
        }

        public StoryChapter Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return Chapters.Count > 0 ? Chapters[0] : null;
            return _byId.TryGetValue(id, out var c) ? c : null;
        }

        public bool TryGetLabel(string label, out StoryChapter ch, out int idx)
        {
            if (_labels.TryGetValue(label, out var kv))
            {
                ch = kv.Key;
                idx = kv.Value;
                return true;
            }
            ch = null;
            idx = -1;
            return false;
        }

        public int IndexOf(StoryChapter ch, string label)
        {
            for (int i = 0; i < ch.lines.Length; i++)
                if (ch.lines[i].label == label) return i;
            return -1;
        }
    }

    /// <summary>运行时状态。</summary>
    [Serializable]
    public class GameState
    {
        public int affSui;
        public int affShio;
        public List<string> flags = new List<string>();
        public string chapterId = "";
        public int lineIndex = 0;
        public string chapterTitle = "";
        public float playedSeconds = 0f;

        public bool HasFlag(string f) { return flags != null && flags.Contains(f); }
        public void SetFlag(string f)
        {
            if (flags == null) flags = new List<string>();
            if (!string.IsNullOrEmpty(f) && !flags.Contains(f)) flags.Add(f);
        }
    }

    public static class Condition
    {
        public static bool Check(string expr, GameState st)
        {
            if (string.IsNullOrEmpty(expr)) return true;
            foreach (var raw in expr.Split(new[] { "&&" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var part = raw.Trim();
                if (part.Length == 0) continue;
                bool neg = false;
                if (part.StartsWith("!")) { neg = true; part = part.Substring(1).Trim(); }
                bool ok;
                if (part.StartsWith("flag:"))
                {
                    ok = st.HasFlag(part.Substring(5).Trim());
                }
                else if (part.StartsWith("sui"))
                {
                    ok = Compare(part, "sui", st.affSui);
                }
                else if (part.StartsWith("shio"))
                {
                    ok = Compare(part, "shio", st.affShio);
                }
                else
                {
                    ok = false;
                }
                if (neg) ok = !ok;
                if (!ok) return false;
            }
            return true;
        }

        private static bool Compare(string expr, string key, int value)
        {
            var rest = expr.Substring(key.Length).Trim();
            string op;
            if (rest.StartsWith(">=")) op = ">=";
            else if (rest.StartsWith("<=")) op = "<=";
            else if (rest.StartsWith("==")) op = "==";
            else if (rest.StartsWith(">")) op = ">";
            else if (rest.StartsWith("<")) op = "<";
            else return false;
            var numStr = rest.Substring(op.Length).Trim();
            if (!int.TryParse(numStr, out var n)) return false;
            switch (op)
            {
                case ">=": return value >= n;
                case "<=": return value <= n;
                case "==": return value == n;
                case ">": return value > n;
                case "<": return value < n;
            }
            return false;
        }
    }
}
