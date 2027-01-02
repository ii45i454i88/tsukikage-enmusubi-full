using JiaoMeiMei.Speech;
using JiaoMeiMei.AI;
using JiaoMeiMei.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    [Serializable] public class ChatEmoDef { public string mood; public string[] strong; public string[] normal; }
    [Serializable] public class ChatTopicDef { public string id; public string[] words; }
    [Serializable] public class ChatReplyDef { public string who; public string topic; public string mood; public string text; public string action; }
    [Serializable] public class ChatModelDoc { public int version; public ChatEmoDef[] emotions; public ChatTopicDef[] topics; public ChatReplyDef[] replies; }
    [Serializable] public class HwOption { public string key; public string text; }
    [Serializable] public class HwConcept { public string name; public string nudge; }
    [Serializable]
    public class HwQuestion
    {
        public string id; public int grade; public string subject; public string topic; public int difficulty;
        public string kind; public string prompt; public string answer; public string draft; public string explanation;
        public string[] hints; public HwConcept[] concepts; public string[] accepted; public string[] wrong;
        public string gold; public HwOption[] options;
    }
    [Serializable] public class HomeworkBank { public int count; public int grades; public HwQuestion[] questions; }

    /// <summary>
    /// V5.0.0 小游戏合集（完成至少一个结局后解锁）：
    ///   《教妹妹写作业》—— 与小穗 / 小汐互相出题、批改（288 道 12 年级题库）；
    ///   《缘结翻牌》—— 4×4 记忆配对；
    ///   《红绳猜拳》—— 三局两胜制的石头剪刀布；
    ///   《白麦亭接面包》—— 30 秒接住掉落的面包。
    /// 全部用代码即时生成 UI，不依赖场景资源。
    /// </summary>
    public static class MiniGames
    {
        private static GameObject _root;
        private static RectTransform _body;
        private static Text _sayName;
        private static Text _say;
        private static Image _sayChar;
        private static CharIdleMotion2D _sayMotion;
        private static readonly Dictionary<string, Sprite> _charCache = new Dictionary<string, Sprite>();
        private static string _sayWho = "小穗";
        private static int _token;
        private static float _pw = 1560f, _ph = 920f;
        private static HomeworkBank _bank;
        private static readonly System.Random Rng = new System.Random();

        // 颜色
        private static readonly Color Ink = new Color(0.07f, 0.075f, 0.11f, 0.985f);
        private static readonly Color Pink = new Color(0.90f, 0.52f, 0.60f, 1f);
        private static readonly Color Gold = new Color(0.96f, 0.80f, 0.48f, 1f);
        private static readonly Color Mint = new Color(0.45f, 0.72f, 0.64f, 1f);
        private static readonly Color Cream = new Color(0.98f, 0.95f, 0.90f, 1f);
        private static readonly Color SuiCol = new Color(0.93f, 0.62f, 0.68f, 1f);
        private static readonly Color ShioCol = new Color(0.96f, 0.76f, 0.34f, 1f);

        public static bool IsOpen { get { return _root != null; } }

        public static bool ForceUnlocked;

        public static bool IsUnlocked
        {
            get
            {
                if (ForceUnlocked) return true;
                var g = GameApp.I != null ? GameApp.I.Global : null;
                return g != null && g.endings != null && g.endings.Count > 0;
            }
        }

        private static string CompanYoung(string who)
        {
            string n = Custom.NameOf(who);
            if (string.IsNullOrEmpty(n)) n = who == "sui" ? "小穗" : "小汐";
            return n;
        }

        // ============================================================ 基础设施

        public static void Open()
        {
            if (GameApp.I == null || GameApp.I.PopupRoot == null) return;
            if (!IsUnlocked)
            {
                GameApp.I.Toast("完成任意一个结局后，就能和她们一起玩小游戏了");
                return;
            }
            Menus.Close();
            Close();
            _token++;
            if (GameApp.I.PopupRoot != null) GameApp.I.PopupRoot.SetAsLastSibling();
            var rt = UIUtil.Rect(GameApp.I.PopupRoot, "MiniGames");
            UIUtil.Stretch(rt);
            _root = rt.gameObject;
            var dim = rt.gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.01f, 0.03f, 0.8f);
            dim.raycastTarget = true;

            var box = UIUtil.Rect(rt, "box");
            UIUtil.Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_pw, _ph));
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = UIUtil.Round(96, 30, Ink);
            bg.type = Image.Type.Sliced;

            var head = UIUtil.Label(box, "和她们一起的小游戏", 42, Cream, TextAnchor.MiddleLeft, true);
            UIUtil.Place((RectTransform)head.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -28), new Vector2(800, 56));
            var sub = UIUtil.Label(box, "已解锁 · 完成结局后的特别时光", 21, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)sub.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(470, -46), new Vector2(600, 30));
            var line = UIUtil.Img(box, UIUtil.Solid(new Color(1, 1, 1, 0.09f)), Color.white, "line");
            UIUtil.Place((RectTransform)line.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -94), new Vector2(_pw - 100, 2));
            var close = UIUtil.Btn(box, "关闭", new Vector2(130, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 24, Close);
            UIUtil.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -26), new Vector2(130, 54));

            _body = UIUtil.Rect(box, "body");
            UIUtil.Place(_body, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -110), new Vector2(_pw - 100, _ph - 340));

            // 底部台词条
            var sayBg = UIUtil.Rect(box, "saybg");
            UIUtil.Place(sayBg, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(_pw - 100, 200));
            var sImg = sayBg.gameObject.AddComponent<Image>();
            sImg.sprite = UIUtil.Round(64, 20, new Color(1, 1, 1, 0.07f));
            sImg.type = Image.Type.Sliced;
            _sayName = UIUtil.Label(sayBg, "小穗", 24, SuiCol, TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)_sayName.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(238, -12), new Vector2(280, 32));
            _sayChar = UIUtil.Img(sayBg, null, Color.white, "sayChar");
            var crt = (RectTransform)_sayChar.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0, 0);
            crt.pivot = new Vector2(0, 0);
            crt.anchoredPosition = new Vector2(16, 4);
            crt.sizeDelta = new Vector2(196, 196);
            _sayChar.preserveAspect = true;
            _sayChar.raycastTarget = false;
            _sayMotion = _sayChar.gameObject.AddComponent<CharIdleMotion2D>();
            _sayMotion.Bind();
            _say = UIUtil.Label(sayBg, "", 26, new Color(1f, 0.96f, 0.92f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)_say.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(238, -46), new Vector2(_pw - 100 - 270, 140));
            Say("小穗", "想玩什么？今天我陪你。");

            ShowMenu();
            Debug.Log("[MiniGames] opened");
        }

        public static void DebugOpen(string panel)
        {
            ForceUnlocked = true;
            Open();
            if (_root == null) return;
            if (panel == "hw") ShowHomeworkSetup("sui");
            else if (panel == "hwsui") StartHomework("sui");
            else if (panel == "hwshio") StartHomework("shio");
            else if (panel == "mem") StartMemory("shio");
            else if (panel == "rps") StartRps("sui");
            else if (panel == "catch") StartCatch("shio");
            else if (panel == "chat") { StartChat("sui"); if (_chatInput != null) { _chatInput.text = "今天好累啊，作业也不会做"; ChatSend(); } }
            else if (panel == "chatshio") { StartChat("shio"); if (_chatInput != null) { _chatInput.text = "我喜欢你，想和你一直在一起"; ChatSend(); } }
            else if (panel == "tutor") { StartTutorSession("sui"); if (_tuInput != null) { _tuInput.text = "先通分，1/2 等于 3/6，3/6 加 1/6 等于 4/6，约分得 2/3"; SendTutorInput(); } }
        }

        public static void Close()
        {
            _token++;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null; _body = null; _say = null; _sayChar = null; _sayMotion = null;
        }

        private static void RefreshRoot()
        {
            if (_root == null) return;
        }

        private static void Say(string who, string line)
        {
            if (_say == null) return;
            _sayWho = who;
            bool sui = who == "sui";
            _say.text = line;
            _say.color = new Color(1f, 0.96f, 0.92f);
            if (_sayName != null)
            {
                _sayName.text = sui ? CompanYoung("sui") : CompanYoung("shio");
                _sayName.color = sui ? SuiCol : ShioCol;
            }
            UpdateSayChar(who, line);
        }

        private static Sprite LoadCharTex(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_charCache.TryGetValue(id, out var sp)) return sp;
            var tex = Resources.Load<Texture2D>("Char/" + id);
            if (tex == null) { _charCache[id] = null; return null; }
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _charCache[id] = sp;
            return sp;
        }

        private static string MiniMood(string text)
        {
            string t = text ?? "";
            if (t.Contains("笨蛋") || t.Contains("哼") || t.Contains("生气") || t.Contains("不许") || t.Contains("可恶") || t.Contains("过分")) return "angry";
            if (t.Contains("呜") || t.Contains("对不起") || t.Contains("难过") || t.Contains("舍不得") || t.Contains("眼泪")) return "sad";
            if (t.Contains("！？") || t.Contains("？！") || t.Contains("诶") || t.Contains("欸") || t.Contains("真的吗") || t.Contains("居然") || t.Contains("竟然") || t.Contains("怎么会")) return "surprise";
            if (t.Contains("害羞") || t.Contains("脸红") || t.Contains("才不是") || t.Contains("别说了") || t.Contains("难为情") || t.Contains("耳根")) return "shy";
            if (t.Contains("哈哈") || t.Contains("嘿嘿") || t.Contains("嘻嘻") || t.Contains("太好了") || t.Contains("好开心") || t.Contains("答对") || t.Contains("赢") || t.Contains("笑")) return "smile";
            return "normal";
        }

        /// <summary>V5：小游戏台词条左侧的立绘（支持 Q版 / 普通立绘），每句话换表情并触发动作。</summary>
        private static void UpdateSayChar(string who, string line)
        {
            if (_sayChar == null) return;
            bool chibi = GameApp.I != null && GameApp.I.Set != null && GameApp.I.Set.chibi;
            string key = who == "sui" ? "sui" : "shio";
            string mood = MiniMood(line);
            Sprite sp = null, bl = null;
            if (chibi)
            {
                sp = LoadCharTex("q_" + key + "_" + (mood == "blink" ? "normal" : mood));
                if (sp == null) sp = LoadCharTex("q_" + key + "_normal");
                bl = LoadCharTex("q_" + key + "_blink");
            }
            else
            {
                string nm = mood == "action" ? "side" : mood;
                sp = LoadCharTex(key + "_" + nm);
                if (sp == null) sp = LoadCharTex(key + "_normal");
                bl = LoadCharTex(key + "_blink");
            }
            if (sp != null) { _sayChar.sprite = sp; _sayChar.color = Color.white; }
            if (_sayMotion != null)
            {
                _sayMotion.SetSprites(sp, bl);
                _sayMotion.SetMood(mood);
                _sayMotion.Speaking = true;
                _sayMotion.PlayAction(CharIdleMotion2D.InferAction(line, mood));
            }
        }

        private static void SaySui(string s) { Say("sui", s); }
        private static void SayShio(string s) { Say("shio", s); }

        private static string Pick(string[] arr)
        {
            if (arr == null || arr.Length == 0) return "……";
            return arr[Rng.Next(arr.Length)];
        }

        private static readonly string[] SuiGood = {
            "答对啦！……啊不对，现在是我在教你，应该是我夸你才对。",
            "嗯！就是这个！我就知道你可以的。",
            "对了对了！思路很清楚嘛。",
            "完全正确！等会儿给你留最大的那个面包。",
        };
        private static readonly string[] SuiBad = {
            "唔……差一点点，再想想看？",
            "诶，不是这个啦……没关系，我也不会，我们一起看。",
            "没关系没关系，我讲慢一点，你再听一遍？",
        };
        private static readonly string[] ShioGood = {
            "……对。",
            "嗯。你比我想的聪明。",
            "答对了。很好。",
            "……不错。比上次快。",
        };
        private static readonly string[] ShioBad = {
            "……错。重新想。",
            "不对。再看一遍题。",
            "唔……不是这个。……我也不会了。",
            "……这个都不会？坐下，听我讲。",
        };

        private static RectTransform Area(RectTransform parent, string name)
        {
            var rt = UIUtil.Rect(parent, name);
            UIUtil.Stretch(rt);
            return rt;
        }

        private static void Clear(RectTransform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }

        private static RectTransform TL(RectTransform parent, float x, float y, float w, float h, string name = "rt")
        {
            var rt = UIUtil.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static Text Txt(RectTransform parent, string text, int size, Color col, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var t = UIUtil.Label(parent, text, size, col, anchor);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return t;
        }

        private static Image Card(RectTransform parent, float x, float y, float w, float h, Color fill)
        {
            var rt = TL(parent, x, y, w, h, "card");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIUtil.Round(64, 22, fill);
            img.type = Image.Type.Sliced;
            return img;
        }

        private static Button Btn(RectTransform parent, string text, float x, float y, float w, float h, Color fill, Action act, int fs = 26)
        {
            var b = UIUtil.Btn(parent, text, new Vector2(w, h), fill, Color.white, fs, act, "btn");
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return b;
        }

        private static void BackToMenu(float x = 0, float y = 0)
        {
            Btn(_body, "← 返回小游戏", x, y, 220, 48, new Color(0.20f, 0.22f, 0.30f), ShowMenu, 22);
        }

        // ============================================================ 主菜单

        private static void ShowMenu()
        {
            if (_root == null) return;
            _token++;
            Clear(_body);
            Say("小穗", "想玩什么？今天我可以当老师，也可以陪你玩别的。");
            float cw = 690, ch = 200, gx = 34, gy = 10;
            float x0 = (_pw - 100 - cw * 2 - gx) / 2f, y0 = 66;

            // V5：⑤ 和她们聊天（本地情绪识别 + 实时台词生成 + 语音）
            Card(_body, x0, 4, cw * 2 + gx, 56, new Color(0.26f, 0.22f, 0.36f, 0.95f));
            Txt(_body, "⑤ 和她们聊天", 27, Cream, x0 + 22, 14, 240, 38, TextAnchor.MiddleLeft);
            Txt(_body, "本地情绪识别 · 实时对话 · 语音朗读", 20, new Color(1, 1, 1, 0.62f), x0 + 236, 18, 420, 32, TextAnchor.MiddleLeft);
            Btn(_body, "和小穗聊天", x0 + 720, 11, 190, 42, Pink, () => StartChat("sui"), 21);
            Btn(_body, "和小汐聊天", x0 + 924, 11, 190, 42, new Color(0.80f, 0.58f, 0.22f), () => StartChat("shio"), 21);

            // 卡片1 教妹妹写作业
            Card(_body, x0, y0, cw, ch, new Color(0.30f, 0.20f, 0.28f, 0.92f));
            Txt(_body, "① 教妹妹写作业（原版）", 32, Cream, x0 + 34, y0 + 12, 520, 42, TextAnchor.UpperLeft);
            Txt(_body, "直接启动你原来做好的完整《教妹妹写作业》：在线 AI、人格、语音识别与配音全部是原版功能。", 19, new Color(1, 1, 1, 0.7f), x0 + 34, y0 + 54, cw - 68, 44);
            Btn(_body, "启动原版游戏", x0 + 34, y0 + 128, 380, 46, Pink, LaunchOriginalHomework, 24);
            Btn(_body, "内置辅导模式", x0 + 428, y0 + 128, 228, 46, new Color(0.24f, 0.26f, 0.36f), () => ShowHomeworkSetup("sui"), 20);

            // 卡片2 缘结翻牌
            float x1 = x0 + cw + gx;
            Card(_body, x1, y0, cw, ch, new Color(0.20f, 0.27f, 0.34f, 0.92f));
            Txt(_body, "② 缘结翻牌", 34, Cream, x1 + 34, y0 + 12, 500, 42);
            Txt(_body, "4×4 的牌阵里藏着 8 对缘结符号。\n翻开两张一样的，就能替她们把缘分系上。", 19, new Color(1, 1, 1, 0.7f), x1 + 34, y0 + 54, cw - 68, 44);
            Btn(_body, "和 " + CompanYoung("sui") + " 翻牌", x1 + 34, y0 + 128, 290, 46, Pink, () => StartMemory("sui"), 24);
            Btn(_body, "和 " + CompanYoung("shio") + " 翻牌", x1 + 348, y0 + 128, 290, 46, new Color(0.80f, 0.58f, 0.22f), () => StartMemory("shio"), 24);

            // 卡片3 红绳猜拳
            float y1 = y0 + ch + gy;
            Card(_body, x0, y1, cw, ch, new Color(0.24f, 0.30f, 0.24f, 0.92f));
            Txt(_body, "③ 红绳猜拳", 34, Cream, x0 + 34, y1 + 12, 500, 42);
            Txt(_body, "石头、剪刀、布。先赢 3 局的，可以让对方答应一件小事。\n（她们会认真出拳的，别指望放水。）", 19, new Color(1, 1, 1, 0.7f), x0 + 34, y1 + 54, cw - 68, 44);
            Btn(_body, "和 " + CompanYoung("sui") + " 猜拳", x0 + 34, y1 + 128, 290, 46, Pink, () => StartRps("sui"), 24);
            Btn(_body, "和 " + CompanYoung("shio") + " 猜拳", x0 + 348, y1 + 128, 290, 46, new Color(0.80f, 0.58f, 0.22f), () => StartRps("shio"), 24);

            // 卡片4 接面包
            Card(_body, x1, y1, cw, ch, new Color(0.34f, 0.26f, 0.18f, 0.92f));
            Txt(_body, "④ 白麦亭接面包", 34, Cream, x1 + 34, y1 + 12, 500, 42);
            Txt(_body, "30 秒内，用篮子接住从窗口掉下来的面包。\n按 A / S / D 或点下面的按钮移动篮子。", 19, new Color(1, 1, 1, 0.7f), x1 + 34, y1 + 54, cw - 68, 44);
            Btn(_body, "和 " + CompanYoung("sui") + " 接面包", x1 + 34, y1 + 128, 290, 46, Pink, () => StartCatch("sui"), 24);
            Btn(_body, "和 " + CompanYoung("shio") + " 接面包", x1 + 348, y1 + 128, 290, 46, new Color(0.80f, 0.58f, 0.22f), () => StartCatch("shio"), 24);
        }

        // ============================================================ ① 教妹妹写作业

        private static string _hwStudent = "sui";
        private static int _hwGrade = 6;
        private static List<HwQuestion> _hwList = new List<HwQuestion>();
        private static int _hwIndex, _hwCorrect, _hwMood = 5, _hwHints = 2;
        private static bool _hwAnswered;
        private static RectTransform _hwQ;
        private static Text _hwTitle;
        private static InputField _hwInput;
        private static string[] GradeNames = {
            "小学一年级", "小学二年级", "小学三年级", "小学四年级", "小学五年级",
            "初中一年级", "初中二年级", "初中三年级", "初中四年级",
            "高中一年级", "高中二年级", "高中三年级"
        };

        private static string SubjectName(string s)
        {
            switch (s)
            {
                case "Math": return "数学";
                case "Chinese": return "语文";
                case "English": return "英语";
                case "Science": return "科学";
                case "Physics": return "物理";
                case "Chemistry": return "化学";
                case "Biology": return "生物";
                case "History": return "历史";
                case "Geography": return "地理";
                case "Politics": return "道法";
                default: return s ?? "";
            }
        }

        private static void LoadBank()
        {
            if (_bank != null && _bank.questions != null && _bank.questions.Length > 0) return;
            var ta = Resources.Load<TextAsset>("MiniGames/homework_bank");
            if (ta != null)
            {
                try { _bank = JsonUtility.FromJson<HomeworkBank>(ta.text); }
                catch (Exception e) { Debug.LogWarning("[MiniGames] homework_bank parse failed: " + e.Message); }
            }
            if (_bank == null || _bank.questions == null) _bank = new HomeworkBank { questions = new HwQuestion[0] };
            Debug.Log("[MiniGames] homework bank count=" + _bank.questions.Length);
        }

        private static void ShowHomeworkSetup(string student)
        {
            if (_root == null) return;
            _token++;
            _hwStudent = student;
            Clear(_body);
            Say(student, student == "sui"
                ? "诶，让我写作业？……好吧，如果我答错了，你要好好讲给我听哦。"
                : "……我写作业。你出题。不许出太难的。");

            Card(_body, 240, 14, 1040, 500, new Color(0.16f, 0.17f, 0.23f, 0.95f));
            string cn = CompanYoung(student);
            Txt(_body, "教 " + cn + " 写作业", 38, Cream, 300, 40, 760, 52, TextAnchor.MiddleLeft);
            Txt(_body, student == "sui"
                ? "「我想选个年级…简单一点的？不对，难一点的！我要证明我也能学会！」"
                : "「年级你定。难的也行。……别放水。」", 23, new Color(1, 1, 1, 0.72f), 300, 100, 900, 60);

            Txt(_body, "年级", 26, Gold, 300, 228, 100, 40, TextAnchor.MiddleLeft);
            Btn(_body, "◀", 410, 222, 64, 48, new Color(0.30f, 0.32f, 0.42f), () => { _hwGrade = (_hwGrade + 11) % 12; ShowHomeworkSetup(student); }, 24);
            Txt(_body, GradeNames[Mathf.Clamp(_hwGrade, 0, 11)], 30, Cream, 490, 222, 300, 48, TextAnchor.MiddleCenter);
            Btn(_body, "▶", 810, 222, 64, 48, new Color(0.30f, 0.32f, 0.42f), () => { _hwGrade = (_hwGrade + 1) % 12; ShowHomeworkSetup(student); }, 24);

            Txt(_body, "难度", 26, Gold, 300, 280, 90, 40, TextAnchor.MiddleLeft);
            Btn(_body, "◀", 400, 276, 60, 44, new Color(0.30f, 0.32f, 0.42f), () => { _tuDiff = (_tuDiff + 3) % 4; ShowHomeworkSetup(student); }, 22);
            Txt(_body, TuDiffName(_tuDiff), 26, Cream, 470, 276, 200, 44, TextAnchor.MiddleCenter);
            Btn(_body, "▶", 676, 276, 60, 44, new Color(0.30f, 0.32f, 0.42f), () => { _tuDiff = (_tuDiff + 1) % 4; ShowHomeworkSetup(student); }, 22);
            Txt(_body, "人格", 26, Gold, 760, 280, 90, 40, TextAnchor.MiddleLeft);
            Btn(_body, "◀", 840, 276, 60, 44, new Color(0.30f, 0.32f, 0.42f), () => { _tuPersona = (_tuPersona + 4) % 5; ShowHomeworkSetup(student); }, 22);
            Txt(_body, TuPersonaName(_tuPersona), 24, Cream, 900, 276, 180, 44, TextAnchor.MiddleCenter);
            Btn(_body, "▶", 1086, 276, 60, 44, new Color(0.30f, 0.32f, 0.42f), () => { _tuPersona = (_tuPersona + 1) % 5; ShowHomeworkSetup(student); }, 22);
            Txt(_body, "移植原作：动态题库（12 题 / 15:00）· 本地导师 AI 逐句反馈 · 5 种人格 · 提示 / 跳过 / 领悟 · 在线 AI 与语音识别可在「设置 → AI 设置」配置。", 18, new Color(1, 1, 1, 0.5f), 300, 326, 940, 48);
            Btn(_body, "开始辅导", 300, 390, 300, 58, student == "sui" ? Pink : new Color(0.80f, 0.58f, 0.22f), () => StartTutorSession(student), 28);
            Btn(_body, "换一位", 620, 390, 170, 58, new Color(0.24f, 0.26f, 0.36f), () => ShowHomeworkSetup(student == "sui" ? "shio" : "sui"), 24);
            Btn(_body, "AI 设置", 810, 390, 170, 58, new Color(0.30f, 0.40f, 0.54f), () => Menus.OpenAiSettings(), 24);
            BackToMenu(1000, 390);
        }

        private static void StartHomework(string student)
        {
            LoadBank();
            _hwStudent = student;
            List<HwQuestion> pool = new List<HwQuestion>();
            foreach (var q in _bank.questions) if (q.grade == _hwGrade + 1) pool.Add(q);
            if (pool.Count == 0) { GameApp.I.Toast("这个年级的题库还没准备好"); return; }
            // 洗牌
            for (int i = pool.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            _hwList = pool.GetRange(0, Mathf.Min(10, pool.Count));
            _hwIndex = 0; _hwCorrect = 0; _hwMood = 5; _hwHints = 2;
            Say(student, student == "sui" ? "好！开始吧！……第一题是什么？" : "……开始。");
            ShowQuestion();
        }

        private static void ShowQuestion()
        {
            if (_root == null) return;
            _token++;
            Clear(_body);
            if (_hwIndex >= _hwList.Count || _hwMood <= 0) { ShowHomeworkResult(); return; }
            var q = _hwList[_hwIndex];
            _hwAnswered = false;
            string cn = CompanYoung(_hwStudent);
            bool sui = _hwStudent == "sui";

            Txt(_body, "第 " + (_hwIndex + 1) + " / " + _hwList.Count + " 题   ·   " + GradeNames[Mathf.Clamp(_hwGrade, 0, 11)] + "   ·   " + SubjectName(q.subject) + "   ·   " + q.topic,
                24, Gold, 30, 8, 900, 38);
            Txt(_body, "心情  " + new string('♥', Mathf.Max(0, _hwMood)) + new string('♡', Mathf.Max(0, 5 - _hwMood)) + "    提示剩 " + _hwHints + " 次",
                24, new Color(1f, 0.72f, 0.78f), 860, 8, 580, 38, TextAnchor.UpperRight);

            var card = TL(_body, 30, 48, 1460, 262, "qcard");
            var img = card.gameObject.AddComponent<Image>();
            img.sprite = UIUtil.Round(64, 24, new Color(0.16f, 0.17f, 0.23f, 0.96f));
            img.type = Image.Type.Sliced;
            Txt(card, "【" + cn + "的作业】" + (string.IsNullOrEmpty(q.draft) ? "" : "\n" + q.draft), 22, new Color(1, 1, 1, 0.6f), 30, 10, 1400, 62);
            Txt(card, q.prompt, 30, Cream, 30, 72, 1400, 180);

            _hwQ = TL(_body, 30, 318, 1460, 208, "answerArea");
            ShowAnswerArea(q);

            if (q.options != null && q.options.Length > 0)
            {
                for (int i = 0; i < q.options.Length && i < 4; i++)
                {
                    var o = q.options[i];
                    Btn(_body, o.key + ". " + Trim(o.text, 26), 30 + i * 362, 532, 350, 54, new Color(0.24f, 0.27f, 0.36f),
                        () => SubmitHomework(o.key), 22);
                }
            }
            else
            {
                _hwInput = UIUtil.Input(_body, "", 28, new Vector2(760, 58), null);
                var irt = (RectTransform)_hwInput.transform;
                irt.anchorMin = irt.anchorMax = new Vector2(0, 1);
                irt.pivot = new Vector2(0, 1);
                irt.anchoredPosition = new Vector2(30, -532);
                irt.sizeDelta = new Vector2(760, 54);
                _hwInput.characterLimit = 40;
                var ph = _hwInput.placeholder != null ? _hwInput.placeholder.GetComponent<Text>() : null;
                if (ph != null) ph.text = "在这里输入答案（数字或文字）";
                Btn(_body, "交作业", 810, 532, 180, 54, sui ? Pink : new Color(0.80f, 0.58f, 0.22f), () =>
                {
                    if (_hwInput != null) SubmitHomework(_hwInput.text);
                }, 26);
            }
            Btn(_body, "喝口茶 · 提示", 1010, 532, 220, 54, new Color(0.26f, 0.32f, 0.30f), ShowHint, 22);
            BackToMenu(1250, 532);
        }

        private static void ShowAnswerArea(HwQuestion q)
        {
            Clear(_hwQ);
        }

        private static string Trim(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }

        private static void ShowHint()
        {
            if (_hwAnswered) return;
            if (_hwHints <= 0) { Say(_hwStudent, "提示用完了啦……自己再想想嘛。"); return; }
            _hwHints--;
            var q = _hwList[_hwIndex];
            string hint = "";
            if (q.hints != null && q.hints.Length > 0) hint = q.hints[Mathf.Min(q.hints.Length - 1, 1 - _hwHints)];
            if (string.IsNullOrEmpty(hint) && q.concepts != null && q.concepts.Length > 0) hint = q.concepts[0].nudge;
            if (string.IsNullOrEmpty(hint)) hint = "仔细读题，答案就藏在题目里。";
            Txt(_hwQ, "提示：" + hint, 24, new Color(0.96f, 0.86f, 0.62f), 10, 6, 1420, 80);
            Say(_hwStudent, _hwStudent == "sui" ? "唔……提示借你一个。这样应该就能想到了吧？" : "……只能帮你到这。");
        }

        private static string NormAns(string s)
        {
            if (s == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s.Trim().ToLowerInvariant())
            {
                if (c >= 0xFF01 && c <= 0xFF5E) sb.Append((char)(c - 0xFEE0));
                else if (c == '　') continue;
                else sb.Append(c);
            }
            string t = sb.ToString();
            t = t.Replace(" ", "").Replace("。", "").Replace("，", "").Replace(",", "").Replace(".", "")
                 .Replace("！", "").Replace("!", "").Replace("？", "").Replace("?", "").Replace("：", "").Replace(":", "")
                 .Replace("；", "").Replace(";", "").Replace("、", "").Replace("“", "").Replace("”", "").Replace("\"", "")
                 .Replace("‘", "").Replace("’", "").Replace("'", "").Replace("「", "").Replace("」", "").Replace("『", "").Replace("』", "")
                 .Replace("（", "(").Replace("）", ")").Replace("＝", "=");
            return t;
        }

        private static bool HwCheck(HwQuestion q, string raw)
        {
            string n = NormAns(raw);
            if (n.Length == 0) return false;
            if (q.kind == "Choice")
            {
                string key = NormAns(q.answer);
                if (n == key || n == "选" + key || n == "答案" + key || n == key + "项") return true;
                if (q.options != null)
                    foreach (var o in q.options)
                        if (NormAns(o.text) == n || NormAns(o.key + o.text) == n || NormAns(o.key + "." + o.text) == n) return o.key == q.answer;
                if (q.accepted != null)
                    foreach (var a in q.accepted) if (NormAns(a) == n) return true;
                return false;
            }
            // 数字答案：精确比较，避免 "1" 命中 "12"
            string ans = NormAns(q.answer);
            bool numeric = Regex.IsMatch(ans, @"^-?\d+(\.\d+)?$");
            if (q.accepted != null)
            {
                foreach (var a in q.accepted)
                {
                    string na = NormAns(a);
                    if (na.Length == 0) continue;
                    if (n == na) return true;
                    if (!numeric && na.Length >= 2 && n.Contains(na)) return true;
                }
            }
            if (ans.Length == 0) return false;
            if (n == ans) return true;
            if (n.EndsWith("=" + ans) || n.EndsWith("答案" + ans) || n.EndsWith("是" + ans)) return true;
            if (!numeric)
            {
                if (ans.Length >= 2 && n.Contains(ans)) return true;
                // 允许轻微差异（如“更上一层楼”少一个字）
                if (ans.Length >= 3 && n.Length >= 2 && ans.Contains(n)) return true;
            }
            return false;
        }

        private static void SubmitHomework(string raw)
        {
            if (_hwAnswered || string.IsNullOrEmpty(raw)) return;
            var q = _hwList[_hwIndex];
            bool ok = HwCheck(q, raw);
            _hwAnswered = true;
            bool sui = _hwStudent == "sui";
            Clear(_hwQ);
            if (ok)
            {
                _hwCorrect++;
                string head = sui ? Pick(SuiGood) : Pick(ShioGood);
                Say(_hwStudent, head);
                Txt(_hwQ, "✔ 答对了！正确答案：" + q.answer, 30, Mint, 10, 4, 1420, 44);
                Txt(_hwQ, "讲解：" + q.explanation, 24, new Color(1, 1, 1, 0.82f), 10, 56, 1420, 110);
            }
            else
            {
                _hwMood = Mathf.Max(0, _hwMood - 1);
                string head = sui ? Pick(SuiBad) : Pick(ShioBad);
                Say(_hwStudent, head);
                string tip = (q.concepts != null && q.concepts.Length > 0) ? q.concepts[0].nudge : (q.hints != null && q.hints.Length > 0 ? q.hints[0] : q.draft);
                Txt(_hwQ, "✘ 这个答案不对…… 你的回答：「" + Trim(raw, 16) + "」   正确答案：" + q.answer, 26, new Color(1f, 0.56f, 0.56f), 10, 4, 1420, 44);
                Txt(_hwQ, "知识点提示：" + (string.IsNullOrEmpty(tip) ? "再读一遍题目。" : tip), 24, new Color(1f, 0.86f, 0.62f), 10, 52, 1420, 50);
                Txt(_hwQ, "讲解：" + q.explanation, 23, new Color(1, 1, 1, 0.75f), 10, 104, 1420, 100);
            }
            _hwIndex++;
            Btn(_body, _hwIndex >= _hwList.Count || _hwMood <= 0 ? "看看成绩" : "下一题 →", 1130, 532, 280, 54,
                _hwStudent == "sui" ? Pink : new Color(0.80f, 0.58f, 0.22f), ShowQuestion, 26);
        }

        private static void ShowHomeworkResult()
        {
            Clear(_body);
            bool sui = _hwStudent == "sui";
            string cn = CompanYoung(_hwStudent);
            int total = _hwList.Count;
            float rate = total > 0 ? (float)_hwCorrect / total : 0f;
            string grade = rate >= 0.9f ? "S" : rate >= 0.75f ? "A" : rate >= 0.6f ? "B" : rate >= 0.4f ? "C" : "D";
            string comment = sui
                ? (rate >= 0.8f ? "哇，好厉害！……不过，怎么感觉是你被教得更认真了？不管，下次还要一起写！"
                   : rate >= 0.5f ? "嗯……大部分都答上来了。没答对的那几题，我已经记在小本本上了，明天再考你。"
                   : "呜……我们两个都还要加油呢。不过没关系，明天继续，我烤面包给你打气！")
                : (rate >= 0.8f ? "……很强。下次我出更难的。"
                   : rate >= 0.5f ? "……勉强及格。错的那几题，我再给你讲一遍。"
                   : "……看来得从基础补起。明天同一时间，别迟到。");
            Say(_hwStudent, comment);
            Card(_body, 300, 20, 860, 520, new Color(0.16f, 0.17f, 0.23f, 0.96f));
            Txt(_body, "作业成绩单", 40, Cream, 360, 48, 700, 56, TextAnchor.MiddleLeft);
            Txt(_body, "学生：" + cn + "（" + GradeNames[Mathf.Clamp(_hwGrade, 0, 11)] + "）", 26, new Color(1, 1, 1, 0.75f), 360, 112, 700, 40);
            Txt(_body, "答对 " + _hwCorrect + " / " + total + " 题", 46, Gold, 360, 166, 700, 60);
            Txt(_body, "评价等级  " + grade + "　　剩余心情  " + _hwMood + " / 5", 30, sui ? SuiCol : ShioCol, 360, 240, 760, 48);
            Txt(_body, "评语：" + comment, 25, Cream, 360, 300, 740, 110);
            Btn(_body, "再写一局", 360, 430, 260, 60, sui ? Pink : new Color(0.80f, 0.58f, 0.22f), () => StartHomework(_hwStudent), 26);
            Btn(_body, "换年级", 636, 430, 220, 60, new Color(0.24f, 0.27f, 0.36f), () => ShowHomeworkSetup(_hwStudent), 24);
            BackToMenu(872, 430);
        }

        // ============================================================ ② 缘结翻牌

        private static readonly string[] MemSymbols = { "樱", "月", "海", "风", "缘", "绳", "龙", "岛" };
        private static string[] _memCards;      // 每格符号
        private static bool[] _memOpen;
        private static bool[] _memDone;
        private static int _memFirst = -1, _memSecond = -1, _memTries, _memMatches, _memMoves;
        private static bool _memLock;
        private static string _memWho = "sui";
        private static Button[] _memBtns;

        private static void StartMemory(string who)
        {
            if (_root == null) return;
            _token++;
            _memWho = who;
            Clear(_body);
            Say(who, who == "sui" ? "翻牌呀！我记性可好了……大概。你先翻。" : "……翻牌。找到一样的就行吧。");
            _memCards = new string[16];
            _memOpen = new bool[16]; _memDone = new bool[16];
            _memFirst = -1; _memSecond = -1; _memTries = 0; _memMatches = 0; _memMoves = 0; _memLock = false;
            List<string> pool = new List<string>();
            foreach (var s in MemSymbols) { pool.Add(s); pool.Add(s); }
            for (int i = pool.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = pool[i]; pool[i] = pool[j]; pool[j] = t; }
            for (int i = 0; i < 16; i++) _memCards[i] = pool[i];

            Txt(_body, "找出 8 对缘结符号", 28, Gold, 30, 4, 700, 40);
            Txt(_body, "已配对 0 / 8　　翻牌次数 0", 22, new Color(1, 1, 1, 0.7f), 760, 8, 520, 36, TextAnchor.UpperRight);
            _memBtns = new Button[16];
            float cell = 118, gap = 8, grid = cell * 4 + gap * 3;
            float gx = (1460 - grid) / 2f, gy = 48;
            for (int i = 0; i < 16; i++)
            {
                int idx = i;
                int r = i / 4, c = i % 4;
                var b = Btn(_body, "？", gx + c * (cell + gap), gy + r * (cell + gap), cell, cell, new Color(0.24f, 0.22f, 0.34f), () => MemClick(idx), 36);
                _memBtns[i] = b;
            }
            BackToMenu(1300, 2);
        }

        private static void MemClick(int i)
        {
            if (_memLock || _memDone[i] || _memOpen[i]) return;
            _memOpen[i] = true;
            _memMoves++;
            if (_memFirst < 0) _memFirst = i;
            else if (_memSecond < 0) _memSecond = i;
            RefreshMemory();
            if (_memFirst >= 0 && _memSecond >= 0) GameApp.I.StartCoroutine(MemResolve(_token));
        }

        private static void RefreshMemory()
        {
            if (_memBtns == null) return;
            for (int i = 0; i < 16 && i < _memBtns.Length; i++)
            {
                if (_memBtns[i] == null) continue;
                var t = _memBtns[i].GetComponentInChildren<Text>();
                var img = _memBtns[i].GetComponent<Image>();
                if (_memDone[i]) { if (t != null) { t.text = _memCards[i]; t.color = new Color(0.55f, 0.75f, 0.62f); } }
                else if (_memOpen[i]) { if (t != null) { t.text = _memCards[i]; t.color = Cream; } }
                else { if (t != null) { t.text = "？"; t.color = new Color(1, 1, 1, 0.75f); } }
            }
        }

        private static IEnumerator MemResolve(int tok)
        {
            _memLock = true;
            yield return new WaitForSecondsRealtime(0.55f);
            if (tok != _token || _root == null) yield break;
            int a = _memFirst, b = _memSecond;
            _memFirst = -1; _memSecond = -1;
            if (a >= 0 && b >= 0 && _memCards[a] == _memCards[b])
            {
                _memDone[a] = true; _memDone[b] = true;
                _memMatches++; _memTries++;
                if (_memWho == "sui") SaySui(Pick(new[] { "配对成功！我就说嘛，这个我记得。", "嗯！这两个是一对的。", "找到了——和我的记性一样准！" }));
                else SayShio(Pick(new[] { "……配上了。", "嗯。这两个是一对。", "继续。" }));
            }
            else
            {
                _memTries++;
                if (a >= 0) _memOpen[a] = false;
                if (b >= 0) _memOpen[b] = false;
                if (_memWho == "sui") SaySui(Pick(new[] { "唔，翻错了。没关系，记住位置就行！", "诶？不是这两个吗……", "下一个下一个！" }));
                else SayShio(Pick(new[] { "……不对。", "记错了。再来。", "……这两张不一样。" }));
            }
            _memLock = false;
            RefreshMemory();
            // 更新顶部计数文本
            for (int i = 0; i < _body.childCount; i++)
            {
                var txt = _body.GetChild(i).GetComponent<Text>();
                if (txt != null && txt.text.StartsWith("已配对")) txt.text = "已配对 " + _memMatches + " / 8　　翻牌次数 " + _memMoves;
            }
            if (_memMatches >= 8)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                if (tok != _token || _root == null) yield break;
                Clear(_body);
                string cn = CompanYoung(_memWho);
                Say(_memWho, _memWho == "sui" ? "全部配对啦！……其实我偷偷记了一下，好像是我比较厉害？" : "……全找到了。还行。");
                Card(_body, 320, 24, 820, 500, new Color(0.16f, 0.17f, 0.23f, 0.96f));
                Txt(_body, "缘结翻牌 · 完成", 40, Cream, 380, 54, 700, 56, TextAnchor.MiddleLeft);
                Txt(_body, "和 " + cn + " 一起，用 " + _memMoves + " 次翻牌找出全部 8 对缘结。", 26, new Color(1, 1, 1, 0.75f), 380, 126, 700, 40);
                Txt(_body, "评价：" + (_memMoves <= 22 ? "过目不忘" : _memMoves <= 32 ? "默契十足" : "默契需要多练练"), 34, Gold, 380, 190, 700, 50);
                Btn(_body, "再翻一局", 380, 380, 240, 60, _memWho == "sui" ? Pink : new Color(0.80f, 0.58f, 0.22f), () => StartMemory(_memWho), 26);
                Btn(_body, "换一位", 640, 380, 200, 60, new Color(0.24f, 0.27f, 0.36f), () => StartMemory(_memWho == "sui" ? "shio" : "sui"), 24);
                BackToMenu(860, 380);
            }
        }

        // ============================================================ ③ 红绳猜拳

        private static string _rpsWho = "sui";
        private static int _rpsWin, _rpsLose, _rpsDraw;
        private static Text _rpsYour, _rpsHer, _rpsScore, _rpsResult;

        private static void StartRps(string who)
        {
            if (_root == null) return;
            _token++;
            _rpsWho = who;
            _rpsWin = 0; _rpsLose = 0; _rpsDraw = 0;
            Clear(_body);
            Say(who, who == "sui" ? "猜拳？先说好，我不会让着你的。三局两胜——不对，先赢三局！" : "……猜拳。可以。我不会放水。");
            Card(_body, 250, 20, 960, 400, new Color(0.16f, 0.17f, 0.23f, 0.95f));
            Txt(_body, "红绳猜拳 · 先赢 3 局", 34, Cream, 310, 50, 700, 50, TextAnchor.MiddleLeft);
            _rpsScore = Txt(_body, "你 0 胜 · 她 0 胜 · 平 0", 30, Gold, 310, 112, 820, 44, TextAnchor.MiddleLeft);
            _rpsYour = Txt(_body, "你：——", 34, new Color(0.62f, 0.82f, 0.96f), 310, 190, 380, 56, TextAnchor.MiddleLeft);
            _rpsHer = Txt(_body, CompanYoung(who) + "：——", 34, who == "sui" ? SuiCol : ShioCol, 700, 190, 460, 56, TextAnchor.MiddleLeft);
            _rpsResult = Txt(_body, "出拳吧。", 32, Cream, 310, 290, 820, 60, TextAnchor.MiddleLeft);

            string[] moves = { "石头", "剪刀", "布" };
            for (int i = 0; i < 3; i++)
            {
                int mv = i;
                Btn(_body, moves[i], 250 + i * 340, 460, 280, 86, i == 0 ? new Color(0.34f, 0.30f, 0.42f) : i == 1 ? new Color(0.30f, 0.38f, 0.46f) : new Color(0.40f, 0.32f, 0.26f),
                    () => RpsPlay(mv), 34);
            }
            BackToMenu(250, 536);
        }

        private static int RpsPick()
        {
            // 她也会“猜”你：稍微偏向克制你上一次出拳，增加趣味
            return Rng.Next(3);
        }

        private static void RpsPlay(int mine)
        {
            if (_root == null || _rpsWin >= 3 || _rpsLose >= 3) return;
            int her = RpsPick();
            string[] names = { "石头", "剪刀", "布" };
            string res;
            bool sui = _rpsWho == "sui";
            if (mine == her)
            {
                _rpsDraw++;
                res = "平局！";
                Say(_rpsWho, sui ? "诶——平局！再来再来！" : "……平局。继续。");
            }
            else if ((mine == 0 && her == 1) || (mine == 1 && her == 2) || (mine == 2 && her == 0))
            {
                _rpsWin++;
                res = "你赢了！";
                Say(_rpsWho, sui ? Pick(new[] { "唔……输了。再来！这次我认真了！", "啊！你居然赢了！……不算不算，下一局！", "可恶……我可没有放水哦。" })
                                 : Pick(new[] { "……你赢了。", "嗯。这一局算你的。", "……下一局不会了。" }));
            }
            else
            {
                _rpsLose++;
                res = "她赢了！";
                Say(_rpsWho, sui ? Pick(new[] { "嘿嘿，我赢啦！服不服？", "赢——了！我就说我很厉害吧。", "看吧，我可没让着你。" })
                                 : Pick(new[] { "……赢了。", "嗯。这一局是我的。", "……还要继续吗？" }));
            }
            if (_rpsYour != null) _rpsYour.text = "你：" + names[mine];
            if (_rpsHer != null) _rpsHer.text = CompanYoung(_rpsWho) + "：" + names[her];
            if (_rpsScore != null) _rpsScore.text = "你 " + _rpsWin + " 胜 · 她 " + _rpsLose + " 胜 · 平 " + _rpsDraw;
            if (_rpsResult != null) _rpsResult.text = "你出" + names[mine] + "，" + CompanYoung(_rpsWho) + "出" + names[her] + " → " + res;
            if (_rpsWin >= 3 || _rpsLose >= 3)
            {
                foreach (var b in _body.GetComponentsInChildren<Button>())
                {
                    if (b == null) continue;
                    var t = b.GetComponentInChildren<Text>();
                    if (t != null && (t.text == "石头" || t.text == "剪刀" || t.text == "布")) { b.interactable = false; b.GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f, 0.6f); }
                }
                bool won = _rpsWin >= 3;
                Say(_rpsWho, won
                    ? (sui ? "输、输了……好吧，我答应你一件事。只一件！" : "……我输了。说吧，什么条件。")
                    : (sui ? "我赢啦！那说好了，你要陪我多玩一会儿！" : "……我赢了。你欠我一次。"));
                Btn(_body, "再来一局", 250, 536, 280, 54, sui ? Pink : new Color(0.80f, 0.58f, 0.22f), () => StartRps(_rpsWho), 28);
                Btn(_body, "换一位", 560, 536, 240, 54, new Color(0.24f, 0.27f, 0.36f), () => StartRps(_rpsWho == "sui" ? "shio" : "sui"), 24);
                Btn(_body, "返回小游戏", 830, 536, 260, 54, new Color(0.24f, 0.27f, 0.36f), ShowMenu, 24);
            }
        }

        // ============================================================ ④ 白麦亭接面包

        private class CatchItem { public RectTransform rt; public int lane; public float y; public float speed; }
        private static string _catchWho = "sui";
        private static List<CatchItem> _catchItems;
        private static RectTransform _catchArea;
        private static RectTransform _catchBasket;
        private static Text _catchScoreTxt, _catchTimeTxt;
        private static int _catchScore, _catchMiss, _catchLane = 1;
        private static float _catchTime = 30f;
        private static readonly float[] LaneX = { 130f, 430f, 730f }; // 面包中心 x（相对 900 宽区域）

        private static void StartCatch(string who)
        {
            if (_root == null) return;
            _token++;
            _catchWho = who;
            _catchScore = 0; _catchMiss = 0; _catchLane = 1; _catchTime = 30f;
            _catchItems = new List<CatchItem>();
            Clear(_body);
            Say(who, who == "sui" ? "接面包！掉在地上的就不能给客人了哦，加油！" : "……接住。别浪费。");
            Card(_body, 240, 2, 980, 560, new Color(0.16f, 0.15f, 0.20f, 0.95f));
            _catchScoreTxt = Txt(_body, "已接 0　漏掉 0", 26, Gold, 280, 12, 500, 38, TextAnchor.MiddleLeft);
            _catchTimeTxt = Txt(_body, "剩余 30.0 秒", 26, Cream, 760, 12, 420, 38, TextAnchor.UpperRight);
            _catchArea = TL(_body, 280, 54, 900, 444, "catchArea");
            var bg = _catchArea.gameObject.AddComponent<Image>();
            bg.sprite = UIUtil.Round(64, 22, new Color(0.10f, 0.11f, 0.16f, 0.9f));
            bg.type = Image.Type.Sliced;
            // 三条轨道的分隔线
            for (int i = 1; i < 3; i++)
            {
                var l = UIUtil.Img(_catchArea, UIUtil.Solid(new Color(1, 1, 1, 0.05f)), Color.white, "lane");
                var lrt = (RectTransform)l.transform;
                lrt.anchorMin = lrt.anchorMax = new Vector2(0, 1); lrt.pivot = new Vector2(0, 1);
                lrt.anchoredPosition = new Vector2(i * 300, 0); lrt.sizeDelta = new Vector2(2, 444);
            }
            var shelf = Txt(_catchArea, "白麦亭 · 出炉窗口", 20, new Color(1, 1, 1, 0.35f), 20, 8, 400, 30);
            var tray = UIUtil.Rect(_catchArea, "tray");
            tray.anchorMin = tray.anchorMax = new Vector2(0, 1); tray.pivot = new Vector2(0, 1);
            tray.anchoredPosition = new Vector2(0, -388); tray.sizeDelta = new Vector2(900, 4);
            var timg = tray.gameObject.AddComponent<Image>(); timg.sprite = UIUtil.Solid(new Color(1, 1, 1, 0.10f)); timg.raycastTarget = false;

            _catchBasket = UIUtil.Rect(_catchArea, "basket");
            _catchBasket.anchorMin = _catchBasket.anchorMax = new Vector2(0, 1); _catchBasket.pivot = new Vector2(0, 1);
            _catchBasket.sizeDelta = new Vector2(180, 56);
            var bimg = _catchBasket.gameObject.AddComponent<Image>();
            bimg.sprite = UIUtil.Round(64, 18, who == "sui" ? new Color(0.86f, 0.52f, 0.44f, 0.95f) : new Color(0.86f, 0.70f, 0.32f, 0.95f));
            bimg.type = Image.Type.Sliced;
            var bl = UIUtil.Label(_catchBasket, "篮子", 24, Color.white, TextAnchor.MiddleCenter);
            UIUtil.Stretch((RectTransform)bl.transform);
            PlaceBasket();

            string[] laneNames = { "左 A", "中 S", "右 D" };
            for (int i = 0; i < 3; i++)
            {
                int ln = i;
                Btn(_body, laneNames[i], 280 + i * 300, 506, 260, 50, new Color(0.24f, 0.27f, 0.36f), () => MoveBasket(ln), 26);
            }
            BackToMenu(1300, 2);
            GameApp.I.StartCoroutine(CatchLoop(_token));
        }

        private static void PlaceBasket()
        {
            if (_catchBasket == null) return;
            _catchBasket.anchoredPosition = new Vector2(LaneX[Mathf.Clamp(_catchLane, 0, 2)] - 90f, -384f);
        }

        private static void MoveBasket(int lane)
        {
            _catchLane = Mathf.Clamp(lane, 0, 2);
            PlaceBasket();
        }

        private static void SpawnBread()
        {
            if (_catchArea == null) return;
            int lane = Rng.Next(0, 3);
            var rt = UIUtil.Rect(_catchArea, "bread");
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(96, 52);
            rt.anchoredPosition = new Vector2(LaneX[lane] - 48f, -4f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIUtil.Round(48, 14, new Color(0.88f, 0.66f, 0.36f, 1f));
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var t = UIUtil.Label(rt, "面包", 22, new Color(0.28f, 0.18f, 0.10f), TextAnchor.MiddleCenter);
            UIUtil.Stretch((RectTransform)t.transform);
            _catchItems.Add(new CatchItem { rt = rt, lane = lane, y = 0f, speed = Rng.Next(210, 290) });
        }

        private static IEnumerator CatchLoop(int tok)
        {
            float spawnT = 0.2f;
            while (tok == _token && _root != null && _catchTime > 0f)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                _catchTime -= dt;
                spawnT -= dt;
                if (spawnT <= 0f) { spawnT = Mathf.Lerp(0.55f, 0.95f, _catchTime / 30f); SpawnBread(); }
                for (int i = _catchItems.Count - 1; i >= 0; i--)
                {
                    var it = _catchItems[i];
                    it.y += it.speed * dt;
                    if (it.rt != null) it.rt.anchoredPosition = new Vector2(LaneX[it.lane] - 48f, -(4f + it.y));
                    if (it.y + 52f >= 384f)
                    {
                        bool caught = it.lane == _catchLane;
                        if (caught) _catchScore++; else _catchMiss++;
                        if (tok == _token)
                        {
                            if (caught) Say(_catchWho, _catchWho == "sui" ? Pick(new[] { "接住了——！好样的！", "漂亮！这个可以拿去给客人。", "嗯嗯，稳！" }) : Pick(new[] { "……接到了。", "嗯。放好。", "好。" }));
                            else Say(_catchWho, _catchWho == "sui" ? Pick(new[] { "啊——掉地上了！没关系，下一个！", "唔，可惜了这一个……", "别急别急，看准了再接！" }) : Pick(new[] { "……漏了一个。", "可惜。下一个。", "……看准再动。" }));
                        }
                        if (it.rt != null) UnityEngine.Object.Destroy(it.rt.gameObject);
                        _catchItems.RemoveAt(i);
                    }
                }
                if (_catchScoreTxt != null) _catchScoreTxt.text = "已接 " + _catchScore + "　漏掉 " + _catchMiss;
                if (_catchTimeTxt != null) _catchTimeTxt.text = "剩余 " + Mathf.Max(0f, _catchTime).ToString("0.0") + " 秒";
                // 键盘 A/S/D 或方向键
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) MoveBasket(0);
                else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) MoveBasket(1);
                else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) MoveBasket(2);
                yield return null;
            }
            if (tok == _token && _root != null) FinishCatch();
        }

        private static void FinishCatch()
        {
            foreach (var it in _catchItems) if (it.rt != null) UnityEngine.Object.Destroy(it.rt.gameObject);
            _catchItems.Clear();
            bool sui = _catchWho == "sui";
            string eval = _catchScore >= 24 ? "白麦亭首席接包手" : _catchScore >= 16 ? "熟练工" : _catchScore >= 9 ? "见习生" : "还得再练练";
            Say(_catchWho, sui
                ? (_catchScore >= 16 ? "哇，接了好多！今晚加餐，我请客——用你接住的面包。" : "唔……掉了好多。没关系，我们明天再练一次！")
                : (_catchScore >= 16 ? "……手很稳。可以来帮忙了。" : "……浪费了。明天重来。"));
            Card(_body, 340, 24, 800, 500, new Color(0.16f, 0.15f, 0.20f, 0.97f));
            Txt(_body, "白麦亭接面包 · 结算", 38, Cream, 400, 58, 680, 52, TextAnchor.MiddleLeft);
            Txt(_body, "30 秒内接住 " + _catchScore + " 个面包，漏掉 " + _catchMiss + " 个。", 28, new Color(1, 1, 1, 0.8f), 400, 140, 700, 44);
            Txt(_body, "评价：" + eval, 34, Gold, 400, 210, 700, 50);
            Btn(_body, "再来一次", 400, 380, 240, 60, sui ? Pink : new Color(0.80f, 0.58f, 0.22f), () => StartCatch(_catchWho), 26);
            Btn(_body, "换一位", 660, 380, 200, 60, new Color(0.24f, 0.27f, 0.36f), () => StartCatch(_catchWho == "sui" ? "shio" : "sui"), 24);
            BackToMenu(880, 380);
        }
        // ============================================================ ⑤ 和她们聊天（本地情绪识别 · 实时台词 · 语音）

        private static ChatModelDoc _chatDoc;
        private static string _chatWho = "sui";
        private static string _chatLastReply = "";
        private static bool _chatVoice = true;
        private static Image _chatPortrait;
        private static CharIdleMotion2D _chatMotion;
        private static Text _chatLogText;
        private static Text _chatMoodText;
        private static InputField _chatInput;
        private static readonly List<string> _chatLines = new List<string>();
        private static List<OnlineChatMessage> _chatHist;
        private static CompanionContext _chatCtx;
        private static string _chatSrc = "local";

        private static void LoadChatDoc()
        {
            if (_chatDoc != null && _chatDoc.replies != null && _chatDoc.replies.Length > 0) return;
            var ta = Resources.Load<TextAsset>("MiniGames/chat_model");
            if (ta != null)
            {
                try { _chatDoc = JsonUtility.FromJson<ChatModelDoc>(ta.text); }
                catch (Exception e) { Debug.LogWarning("[MiniGames] chat_model parse failed: " + e.Message); }
            }
            if (_chatDoc == null) _chatDoc = new ChatModelDoc { emotions = new ChatEmoDef[0], topics = new ChatTopicDef[0], replies = new ChatReplyDef[0] };
            Debug.Log("[MiniGames] chat model replies=" + _chatDoc.replies.Length + " emotions=" + _chatDoc.emotions.Length);
        }

        /// <summary>本地实时情绪识别：词典加权 + 否定翻转（不/没/别 + 词），不联网。</summary>
        private static string ClassifyEmotion(string text, out float bestScore)
        {
            bestScore = 0f;
            string t = text ?? "";
            string best = "neutral";
            if (_chatDoc == null || _chatDoc.emotions == null) return best;
            string[] negs = { "不", "没", "别", "不太", "不是", "并不" };
            foreach (var e in _chatDoc.emotions)
            {
                float sc = 0f;
                if (e.strong != null)
                    foreach (var w in e.strong)
                    {
                        if (string.IsNullOrEmpty(w)) continue;
                        int idx = t.IndexOf(w, StringComparison.Ordinal);
                        while (idx >= 0)
                        {
                            bool neg = idx >= 1 && (t[idx - 1] == '不' || t[idx - 1] == '没' || t[idx - 1] == '别');
                            sc += neg ? -2.2f : 3.0f;
                            idx = t.IndexOf(w, idx + 1, StringComparison.Ordinal);
                        }
                    }
                if (e.normal != null)
                    foreach (var w in e.normal)
                    {
                        if (string.IsNullOrEmpty(w)) continue;
                        int idx = t.IndexOf(w, StringComparison.Ordinal);
                        while (idx >= 0)
                        {
                            bool neg = idx >= 1 && (t[idx - 1] == '不' || t[idx - 1] == '没' || t[idx - 1] == '别');
                            sc += neg ? -1.6f : 2.0f;
                            idx = t.IndexOf(w, idx + 1, StringComparison.Ordinal);
                        }
                    }
                if (sc > bestScore) { bestScore = sc; best = e.mood; }
            }
            return bestScore > 0.5f ? best : "neutral";
        }

        private static string ClassifyTopic(string text)
        {
            if (_chatDoc == null || _chatDoc.topics == null) return "greeting";
            string t = text ?? "";
            string best = ""; int bestHits = 0;
            foreach (var tp in _chatDoc.topics)
            {
                int hits = 0;
                if (tp.words != null)
                    foreach (var w in tp.words) if (!string.IsNullOrEmpty(w) && t.IndexOf(w, StringComparison.Ordinal) >= 0) hits++;
                if (hits > bestHits) { bestHits = hits; best = tp.id; }
            }
            return bestHits > 0 ? best : "";
        }

        private static string EmoToMood(string emo)
        {
            switch (emo)
            {
                case "joy": return "smile";
                case "sadness": return "sad";
                case "anger": return "angry";
                case "shy": return "shy";
                case "surprise": return "surprise";
                case "anxious": return "sad";
                case "tired": return "sad";
                default: return "normal";
            }
        }

        private static string EmoLabel(string emo)
        {
            switch (emo)
            {
                case "joy": return "开心";
                case "sadness": return "难过";
                case "anger": return "生气";
                case "shy": return "害羞 / 心动";
                case "surprise": return "惊讶";
                case "anxious": return "不安";
                case "tired": return "疲惫";
                default: return "平静";
            }
        }

        private static ChatReplyDef PickChatReply(string who, string emo, string topic)
        {
            if (_chatDoc == null || _chatDoc.replies == null) return null;
            string wantMood = EmoToMood(emo);
            var topicPool = new List<ChatReplyDef>();
            var emoPool = new List<ChatReplyDef>();
            var anyPool = new List<ChatReplyDef>();
            foreach (var r in _chatDoc.replies)
            {
                if (r == null || r.who != who) continue;
                if (r.topic == topic && !string.IsNullOrEmpty(topic)) topicPool.Add(r);
                if (r.topic == "_emotion") { emoPool.Add(r); if (r.mood == wantMood) emoPool.Insert(0, r); }
                anyPool.Add(r);
            }
            List<ChatReplyDef> pool = topicPool.Count > 0 ? topicPool : emoPool.Count > 0 ? emoPool : anyPool;
            if (pool.Count == 0) return null;
            // 同一句尽量不连续重复
            for (int tries = 0; tries < 5; tries++)
            {
                var r = pool[Rng.Next(pool.Count)];
                if (r.text != _chatLastReply || pool.Count == 1) return r;
            }
            return pool[0];
        }

        private static void StartChat(string who)
        {
            if (_root == null) return;
            _token++;
            _chatWho = who;
            _chatLines.Clear();
            _chatLastReply = "";
            _chatHist = new List<OnlineChatMessage>();
            _chatCtx = new CompanionContext
            {
                PlayerName = "悠",
                StudentName = CompanYoung(who),
                Personality = Mathf.Clamp(_tuPersona, 0, 4),
                Mode = LocalCompanionAI.ModeChat,
                Affection = 40,
                Turns = 0,
            };
            LoadChatDoc();
            Clear(_body);
            bool sui = who == "sui";
            string cn = CompanYoung(who);
            Color whoCol = sui ? SuiCol : ShioCol;

            Card(_body, 20, 4, 1040, 434, new Color(0.10f, 0.11f, 0.16f, 0.95f));
            Txt(_body, "和 " + cn + " 聊天 · 本地情绪识别 / 实时对话 / 语音朗读", 22, Gold, 38, 14, 760, 32);
            _chatLogText = Txt(_body, "", 23, Cream, 38, 52, 1004, 368);
            _chatLogText.lineSpacing = 1.38f;

            Card(_body, 1074, 4, 392, 434, new Color(0.14f, 0.15f, 0.22f, 0.95f));
            _chatPortrait = UIUtil.Img(_body, null, Color.white, "chatPortrait");
            var prt = (RectTransform)_chatPortrait.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0, 1); prt.pivot = new Vector2(0, 1);
            prt.anchoredPosition = new Vector2(1118, -30); prt.sizeDelta = new Vector2(304, 304);
            _chatPortrait.preserveAspect = true;
            _chatPortrait.raycastTarget = false;
            _chatMotion = _chatPortrait.gameObject.AddComponent<CharIdleMotion2D>();
            _chatMotion.Bind();
            _chatMoodText = Txt(_body, "等待你的第一句话……", 20, new Color(1, 1, 1, 0.72f), 1084, 356, 372, 66, TextAnchor.UpperCenter);

            _chatInput = UIUtil.Input(_body, "", 24, new Vector2(700, 52), null);
            var irt = (RectTransform)_chatInput.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0, 1); irt.pivot = new Vector2(0, 1);
            irt.anchoredPosition = new Vector2(20, -456); irt.sizeDelta = new Vector2(700, 52);
            _chatInput.characterLimit = 80;
            var ph = _chatInput.placeholder != null ? _chatInput.placeholder.GetComponent<Text>() : null;
            if (ph != null) ph.text = "和" + cn + "说点什么……（例如：今天好累 / 我喜欢你 / 作业不会做）";
            _chatInput.onEndEdit.AddListener(v => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ChatSend(); });

            Btn(_body, "发送", 732, 456, 120, 52, sui ? Pink : new Color(0.80f, 0.58f, 0.22f), ChatSend, 24);
            Btn(_body, "换一位", 864, 456, 150, 52, new Color(0.24f, 0.27f, 0.36f), () => StartChat(_chatWho == "sui" ? "shio" : "sui"), 22);
            Btn(_body, _chatVoice ? "朗读：开" : "朗读：关", 1026, 456, 170, 52, _chatVoice ? new Color(0.30f, 0.46f, 0.40f) : new Color(0.24f, 0.27f, 0.36f), () => { _chatVoice = !_chatVoice; StartChat(_chatWho); }, 22);
            BackToMenu(1208, 456);

            string openLine = sui ? "悠！来聊天吧——今天过得怎么样？" : "……嗯。想说什么，我在听。";
            ChatAppend(cn, openLine, sui ? "#EE9AA6" : "#F2C15A");
            ChatApplyPortrait(sui ? "smile" : "smile", "nod");
            Say(who, openLine);
        }

        private static void ChatAppend(string name, string text, string colorHex)
        {
            _chatLines.Add("<color=" + colorHex + ">" + name + "</color>：" + text);
            while (_chatLines.Count > 9) _chatLines.RemoveAt(0);
            if (_chatLogText != null) _chatLogText.text = string.Join("\n", _chatLines.ToArray());
        }

        private static void ChatApplyPortrait(string mood, string action)
        {
            if (_chatPortrait == null) return;
            bool chibi = GameApp.I != null && GameApp.I.Set != null && GameApp.I.Set.chibi;
            string key = _chatWho;
            Sprite sp, bl;
            if (chibi)
            {
                sp = LoadCharTex("q_" + key + "_" + (mood == "blink" ? "normal" : mood));
                if (sp == null) sp = LoadCharTex("q_" + key + "_normal");
                bl = LoadCharTex("q_" + key + "_blink");
            }
            else
            {
                sp = LoadCharTex(key + "_" + (mood == "action" ? "side" : mood));
                if (sp == null) sp = LoadCharTex(key + "_normal");
                bl = LoadCharTex(key + "_blink");
            }
            if (sp != null) { _chatPortrait.sprite = sp; _chatPortrait.color = Color.white; }
            if (_chatMotion != null)
            {
                _chatMotion.SetSprites(sp, bl);
                _chatMotion.SetMood(mood);
                _chatMotion.Speaking = true;
                _chatMotion.PlayAction(action);
                if (mood == "blink" && bl != null) _chatMotion.PlayBlinkOnce();
            }
        }

        private static string TopicLabel(string id)
        {
            switch (id)
            {
                case "greeting": return "问候"; case "thanks": return "道谢"; case "love": return "心意";
                case "sad": return "难过"; case "angry": return "生气"; case "tired": return "疲惫";
                case "hungry": return "想吃东西"; case "homework": return "作业"; case "festival": return "祭典";
                case "praise": return "夸奖"; case "self": return "关于她"; case "night": return "夜晚";
                case "weather": return "天气"; case "game": return "小游戏"; case "future": return "未来";
                case "apologize": return "道歉"; default: return "日常";
            }
        }

        private static void ChatSend()
        {
            if (_chatInput == null || _root == null) return;
            string raw = (_chatInput.text ?? "").Trim();
            if (raw.Length == 0) return;
            _chatInput.text = "";
            bool sui = _chatWho == "sui";
            string cn = CompanYoung(_chatWho);
            ChatAppend("你", raw, "#8FB8E8");
            float score;
            string emo = ClassifyEmotion(raw, out score);
            string topic = ClassifyTopic(raw);
            Debug.Log("[MiniGames] chat emo=" + emo + " score=" + score.ToString("0.0") + " topic=" + (topic.Length > 0 ? topic : "-") + " text=" + raw);
            // V5.1.0：简单办事——本地直接执行指令（切换立绘/抗锯齿/打开面板/回标题等）
            string chore = ChatChore(raw);
            if (chore != null)
            {
                ChatFinishTurn(chore, sui, cn, emo, topic, score, "chore");
                return;
            }
            // V5.1.1：本地快速问答（算术 / 时间日期 / 常识小知识）
            string quick = ChatQuickAnswer(raw);
            if (quick != null)
            {
                ChatFinishTurn(quick, sui, cn, emo, topic, score, "qa");
                return;
            }
            _chatHist.Add(new OnlineChatMessage { role = "user", content = raw });
            if (_chatCtx != null) _chatCtx.Turns++;
            if (TutorOnlineReady(_tuCfgSafe()))
            {
                _chatSrc = "ai";
                GameApp.I.StartCoroutine(ChatOnlineTurn(raw, emo, topic, sui, cn, score));
                return;
            }
            ChatFinishTurn(ChatLocalReply(raw, emo, topic), sui, cn, emo, topic, score, "local");
        }

        private static AppSettings _tuCfgSafe()
        {
            var c = LoadTutorSettings();
            c.grade = Mathf.Clamp(_hwGrade, 0, 11);
            c.difficulty = Mathf.Clamp(_tuDiff, 0, 3);
            c.personality = Mathf.Clamp(_tuPersona, 0, 4);
            c.studentName = CompanYoung(_chatWho);
            c.playerName = "悠";
            c.zhangxinyiUnlocked = true;
            return c;
        }

        /// <summary>本地兜底：优先原作 LocalCompanionAI（人格/好感/情绪价值），其次模板库。</summary>
        private static string ChatLocalReply(string raw, string emo, string topic)
        {
            try
            {
                var r = LocalCompanionAI.Respond(raw, _chatCtx);
                if (r != null && !string.IsNullOrEmpty(r.Text)) return r.Text;
            }
            catch (Exception e) { Debug.LogWarning("[MiniGames] local companion failed: " + e.Message); }
            var reply = PickChatReply(_chatWho, emo, topic);
            string t = reply != null ? reply.text : "……我在听。";
            if (t.Contains("{name}")) t = t.Replace("{name}", CompanYoung(_chatWho));
            return t;
        }

        private static IEnumerator ChatOnlineTurn(string raw, string emo, string topic, bool sui, string cn, float score)
        {
            var cfg = _tuCfgSafe();
            string moodHint = EmoLabel(emo);
            string sys = OnlineAIClient.BuildCompanionSystemPrompt(cfg, LocalCompanionAI.ModeChat, cfg.companionAffection, moodHint);
            string reply = null; string err = null;
            yield return OnlineAIClient.RequestCompanionChat(cfg, raw, sys, _chatHist, delegate (string r, string e) { reply = r; err = e; });
            string text;
            if (!string.IsNullOrEmpty(reply)) { text = reply.Trim(); _chatHist.Add(new OnlineChatMessage { role = "assistant", content = text }); }
            else
            {
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[MiniGames] chat online failed: " + err);
                _chatHist.RemoveAt(_chatHist.Count - 1);
                text = ChatLocalReply(raw, emo, topic);
            }
            ChatFinishTurn(text, sui, cn, emo, topic, score, reply != null ? "ai" : "local");
        }

        private static void ChatFinishTurn(string text, bool sui, string cn, string emo, string topic, float score, string src)
        {
            string mood;
            string act;
            try { var r = LocalCompanionAI.Respond(text, _chatCtx); mood = MoodFromEmotion(r.Emotion); act = CharIdleMotion2D.InferAction(text, mood); }
            catch { mood = EmoToMood(emo); act = CharIdleMotion2D.InferAction(text, mood); }
            if (mood == "normal" && !string.IsNullOrEmpty(topic)) mood = EmoToMood(emo);
            _chatLastReply = text;
            ChatAppend(cn, text, sui ? "#EE9AA6" : "#F2C15A");
            if (_chatMoodText != null) _chatMoodText.text = "识别情绪：" + EmoLabel(emo) + "（" + score.ToString("0.0") + "）· 话题：" + TopicLabel(topic) + " · 来源：" + (src == "ai" ? "在线 AI" : "本地 AI（原作陪伴引擎）");
            ChatApplyPortrait(mood, act);
            Say(_chatWho, text);
            if (_chatVoice)
            {
                try
                {
                    VoicePlayer.Stop();
                    VoicePlayer.Speak(sui ? "小穗" : "小汐", text, mood);
                }
                catch (Exception e) { Debug.LogWarning("[MiniGames] chat voice failed: " + e.Message); }
            }
        }

        // ============================================================ ① 教妹妹写作业 · 移植《教妹妹写作业》原作引擎
        // 核心全部来自原作 JiaoMeiMei.Core：QuestionBank（动态抽题）、GameSession（心情/连击/领悟/失败判定）、
        // LocalTutorAI（本地导师 AI + 5 种人格）、GameScorer（AI 评分）、OnlineAIClient（在线 AI 对话）、
        // SpeechServices.VoiceInputService（语音识别）+ JmmWebSpeech.jslib / SpeechBridge.exe。

        private static int _tuDiff = 1, _tuPersona = 0;
        private static GameSession _tuSession;
        private static AppSettings _tuCfg;
        private static string _tuWho = "sui";
        private static int _tuTok;
        private static bool _tuBusy, _tuActive, _tuListening;
        private static InputField _tuInput;
        private static Text _tuLogText, _tuInfoText, _tuPromptText, _tuMoodText;
        private static readonly List<string> _tuLog = new List<string>();
        private static VoiceInputService _tuVoice;

        private static void LaunchOriginalHomework()
        {
            string[] candidates = {
                @"D://tdgame//Windows//教妹妹写作业.exe",
                @"D://tdgame//教妹妹写作业.exe",
                @"D://tdd//deliverables//Windows//教妹妹写作业.exe",
            };
#if UNITY_WEBGL && !UNITY_EDITOR
            GameApp.I.Toast("网页版无法启动本地程序：请使用 Windows 版进入该入口");
            return;
#else
            foreach (var p in candidates)
            {
                if (!string.IsNullOrEmpty(p) && System.IO.File.Exists(p))
                {
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(p) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(p) });
                        GameApp.I.Toast("已启动原版《教妹妹写作业》：" + p);
                        Debug.Log("[MiniGames] launch original: " + p);
                        return;
                    }
                    catch (Exception e) { Debug.LogWarning("[MiniGames] launch failed: " + e.Message); }
                }
            }
            GameApp.I.Toast("未找到原版游戏：请确认 D:////tdgame////Windows////教妹妹写作业.exe 是否存在");
#endif
        }

        private static string TuDiffName(int d) { return d == 0 ? "简单" : d == 1 ? "普通" : d == 2 ? "困难" : "地狱"; }
        private static string TuPersonaName(int p) { return p == 0 ? "元气" : p == 1 ? "温柔" : p == 2 ? "傲娇" : p == 3 ? "高冷" : "百合病娇"; }

        public static AppSettings LoadTutorSettings()
        {
            AppSettings cfg = null;
            try
            {
                string raw = PlayerPrefs.GetString("tsukikage_tutor_ai", "");
                if (!string.IsNullOrEmpty(raw)) cfg = JsonUtility.FromJson<AppSettings>(raw);
            }
            catch { }
            if (cfg == null) cfg = new AppSettings();
            if (string.IsNullOrEmpty(cfg.endpoint)) cfg.endpoint = "https://api.deepseek.com/v1/chat/completions";
            if (string.IsNullOrEmpty(cfg.model)) cfg.model = "deepseek-chat";
            return cfg;
        }

        public static void SaveTutorSettings(AppSettings cfg)
        {
            if (cfg == null) return;
            try { PlayerPrefs.SetString("tsukikage_tutor_ai", JsonUtility.ToJson(cfg)); PlayerPrefs.Save(); } catch { }
        }

        private static bool TutorOnlineReady(AppSettings cfg)
        {
            return cfg != null && cfg.onlineEnabled && !string.IsNullOrEmpty(cfg.apiKey) && !string.IsNullOrEmpty(cfg.endpoint) && !string.IsNullOrEmpty(cfg.model);
        }

        private static void TuAppend(string who, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string col = who == "you" ? "#8FB8E8" : "#F0B6A8";
            string nm = who == "you" ? "你" : (who == "sys" ? "提示" : _tuCfg != null ? _tuCfg.studentName : "学生");
            _tuLog.Add("<color=" + col + ">" + nm + "</color>：" + text);
            while (_tuLog.Count > 5) _tuLog.RemoveAt(0);
            if (_tuLogText != null) _tuLogText.text = string.Join("\n", _tuLog.ToArray());
        }

        private static void StartTutorSession(string student)
        {
            if (_root == null) return;
            _token++;
            _tuTok++;
            _tuWho = student;
            _tuBusy = false; _tuActive = true; _tuListening = false;
            _tuCfg = LoadTutorSettings();
            _tuCfg.grade = Mathf.Clamp(_hwGrade, 0, 11);
            _tuCfg.subjectFilter = -1;
            _tuCfg.difficulty = Mathf.Clamp(_tuDiff, 0, 3);
            _tuCfg.personality = Mathf.Clamp(_tuPersona, 0, 4);
            _tuCfg.studentName = CompanYoung(student); // V5：跟随设置里的改名
            _tuCfg.playerName = "悠";
            _tuCfg.zhangxinyiUnlocked = true;
            Persona.Configure(_tuCfg);
            var qs = QuestionBank.DrawRandom(_tuCfg.grade, _tuCfg.subjectFilter, GameConfig.SessionQuestionCount, TimeSeed());
            if (qs == null || qs.Count == 0) { GameApp.I.Toast("这个年级暂时没有可用题目"); return; }
            _tuSession = new GameSession(qs);
            _tuLog.Clear();
            Clear(_body);
            EnsureTutorVoice();
            bool sui = student == "sui";
            string cn = CompanYoung(student);
            Color accent = sui ? Pink : new Color(0.80f, 0.58f, 0.22f);

            _tuInfoText = Txt(_body, "", 22, Gold, 20, 0, 1420, 34);
            var card = TL(_body, 20, 38, 1020, 170, "qcard");
            var cimg = card.gameObject.AddComponent<Image>();
            cimg.sprite = UIUtil.Round(64, 22, new Color(0.15f, 0.16f, 0.22f, 0.95f)); cimg.type = Image.Type.Sliced;
            _tuPromptText = Txt(card, "", 27, Cream, 26, 14, 968, 146);

            var logCard = TL(_body, 20, 218, 1020, 168, "logcard");
            var limg = logCard.gameObject.AddComponent<Image>();
            limg.sprite = UIUtil.Round(64, 22, new Color(0.11f, 0.12f, 0.18f, 0.95f)); limg.type = Image.Type.Sliced;
            _tuLogText = Txt(logCard, "", 21, Cream, 24, 12, 972, 146);
            _tuLogText.lineSpacing = 1.3f;
            _tuMoodText = Txt(_body, "", 21, new Color(1f, 0.72f, 0.78f), 1060, 44, 380, 140);

            _tuInput = UIUtil.Input(_body, "", 23, new Vector2(640, 50), null);
            var irt = (RectTransform)_tuInput.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0, 1); irt.pivot = new Vector2(0, 1);
            irt.anchoredPosition = new Vector2(20, -396); irt.sizeDelta = new Vector2(640, 50);
            _tuInput.characterLimit = 120;
            var ph = _tuInput.placeholder != null ? _tuInput.placeholder.GetComponent<Text>() : null;
            if (ph != null) ph.text = "给小老师讲解思路，或直接说出答案（如：先通分 / 答案是13 / 不会）";
            _tuInput.onEndEdit.AddListener(v => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SendTutorInput(); });

            Btn(_body, "发送", 670, 396, 110, 50, accent, SendTutorInput, 23);
            Btn(_body, "提示", 790, 396, 100, 50, new Color(0.26f, 0.34f, 0.30f), TutorHint, 22);
            Btn(_body, "跳过", 900, 396, 100, 50, new Color(0.30f, 0.26f, 0.34f), TutorSkip, 22);
            Btn(_body, "语音", 1010, 396, 110, 50, new Color(0.28f, 0.36f, 0.48f), TutorMicToggle, 22);
            BackToMenu(1130, 396);
            Btn(_body, "换一位", 20, 460, 150, 44, new Color(0.24f, 0.27f, 0.36f), () => StartTutorSession(_tuWho == "sui" ? "shio" : "sui"), 21);
            Btn(_body, "重新开始", 180, 460, 150, 44, new Color(0.24f, 0.27f, 0.36f), () => StartTutorSession(_tuWho), 21);
            Txt(_body, "在线 AI：" + (TutorOnlineReady(_tuCfg) ? "已启用（" + _tuCfg.model + "，失败自动回退本地模型）" : "未启用（使用内置本地导师 AI）") + "　·　语音识别：" + TuVoiceStatusText(), 19, new Color(1, 1, 1, 0.5f), 350, 466, 1090, 36);

            RefreshTutorUi();
            string greet = "小老师，这道题我不太会……你能给我讲讲吗？";
            try { var g = LocalTutorAI.BuildGreeting(_tuSession.Current, 0, _tuTotal, false, 1, ""); if (g != null && !string.IsNullOrEmpty(g.Reply)) greet = g.Reply; } catch { }
            TuAppend("her", greet);
            Say(_tuWho, greet);
            SpeakTutorReply(greet, "normal");
            GameApp.I.StartCoroutine(TutorTickLoop(_tuTok));
            Debug.Log("[Tutor] start who=" + student + " grade=" + _tuCfg.grade + " diff=" + _tuCfg.difficulty + " persona=" + _tuCfg.personality + " qs=" + qs.Count + " first=" + _tuSession.Current.Id);
        }

        private static int TimeSeed()
        {
            unchecked { return (int)(DateTime.Now.Ticks & 0x7fffffff) ^ Environment.TickCount; }
        }

        private static int _tuTotal { get { return _tuSession != null ? _tuSession.TotalQuestions : 0; } }

        private static void RefreshTutorUi()
        {
            if (_tuSession == null) return;
            var q = _tuSession.Current;
            if (q == null) return;
            if (_tuPromptText != null) _tuPromptText.text = "【" + PeopleGradeName(_tuCfg.grade) + " · " + SubjectName(q.Subject.ToString()) + " · " + q.Topic + "】\n" + q.Prompt;
            if (_tuMoodText != null) _tuMoodText.text = "心情 " + _tuSession.Mood + " / 100\n连击 ×" + _tuSession.Combo + "\n进度 " + _tuSession.CurrentProgressWeight + " / " + Mathf.Max(1, q.TotalWeight) + "\n" + (string.IsNullOrEmpty(_tuSession.CurrentDraft) ? "草稿：（还没有）" : "草稿：" + _tuSession.CurrentDraft);
            if (_tuInfoText != null) _tuInfoText.text = "第 " + (_tuSession.Index + 1) + " / " + _tuSession.TotalQuestions + " 题　·　" + TuDiffName(_tuCfg.difficulty) + "　·　人格：" + TuPersonaName(_tuCfg.personality) + "　·　用时 " + GameScorer.FormatTime(_tuSession.EffectiveSeconds) + "　·　剩余 " + GameScorer.FormatTime(Mathf.Max(0f, (float)(GameConfig.MaxSeconds - _tuSession.EffectiveSeconds)));
        }

        private static string PeopleGradeName(int g)
        {
            return GradeNames[Mathf.Clamp(g, 0, GradeNames.Length - 1)];
        }

        private static string TuVoiceStatusText()
        {
            if (_tuVoice == null) return "未就绪";
            if (_tuListening) return "正在听…";
            return "就绪（Windows 用 SpeechBridge / 网页用浏览器语音）";
        }

        private static void EnsureTutorVoice()
        {
            if (_tuVoice == null && GameApp.I != null)
            {
                _tuVoice = GameApp.I.GetComponent<VoiceInputService>();
                if (_tuVoice == null) _tuVoice = GameApp.I.gameObject.AddComponent<VoiceInputService>();
                _tuVoice.Initialize();
                _tuVoice.OnFinal += OnTutorVoiceFinal;
                _tuVoice.OnError += OnTutorVoiceError;
                _tuVoice.OnStopped += OnTutorVoiceStopped;
                _tuVoice.OnPartial += OnTutorVoicePartial;
            }
        }

        private static void OnTutorVoicePartial(string text) { if (_tuInput != null && _tuActive) _tuInput.text = text; }
        private static void OnTutorVoiceFinal(string text) { _tuListening = false; if (_tuInput != null) _tuInput.text = text; SendTutorInput(); }
        private static void OnTutorVoiceError(string err) { _tuListening = false; GameApp.I.Toast("语音识别：" + err); }
        private static void OnTutorVoiceStopped() { _tuListening = false; }

        private static void TutorMicToggle()
        {
            if (_tuVoice == null) { GameApp.I.Toast("语音组件未就绪"); return; }
            if (_tuListening) { try { _tuVoice.CancelListening(); } catch { } _tuListening = false; return; }
            _tuListening = true;
            bool ok = false;
            try { ok = _tuVoice.StartListening(10); } catch (Exception e) { GameApp.I.Toast("语音识别启动失败：" + e.Message); }
            if (!ok) _tuListening = false;
            else GameApp.I.Toast("请说话……（10 秒内识别，结果会填入输入框并自动发送）");
        }

        private static void SpeakTutorReply(string text, string mood)
        {
            try
            {
                VoicePlayer.Stop();
                string voiceEmo = mood == "smile" ? "happy" : mood == "shy" ? "shy" : mood == "sad" ? "sad" : mood == "angry" ? "angry" : mood == "surprise" ? "surprise" : "neutral";
                VoicePlayer.Speak(_tuWho == "sui" ? "小穗" : "小汐", text, voiceEmo);
            }
            catch { }
        }

        private static string MoodFromEmotion(Emotion e)
        {
            switch (e)
            {
                case Emotion.Happy: return "smile";
                case Emotion.Shy: return "shy";
                case Emotion.Sad: return "sad";
                case Emotion.Pout: return "angry";
                case Emotion.Impatient: return "angry";
                case Emotion.Proud: return "smile";
                case Emotion.Confused: return "surprise";
                default: return "normal";
            }
        }

        private static void SendTutorInput()
        {
            if (!_tuActive || _tuBusy || _tuSession == null || _tuSession.Failed) return;
            string text = _tuInput != null ? (_tuInput.text ?? "").Trim() : "";
            if (text.Length == 0) return;
            if (_tuInput != null) _tuInput.text = "";
            _tuBusy = true;
            TuAppend("you", text);
            TutorContext ctx = _tuSession.BuildContext(text);
            TutorDecision local = LocalTutorAI.Analyze(text, ctx);
            if (TutorOnlineReady(_tuCfg) && _tuSession.Current != null)
            {
                GameApp.I.StartCoroutine(TutorOnlineTurn(text, ctx, local, _tuSession, _tuTok));
            }
            else
            {
                ApplyTutorDecision(local, text, "local");
            }
        }

        private static IEnumerator TutorOnlineTurn(string text, TutorContext ctx, TutorDecision local, GameSession sess, int tok)
        {
            TutorAIJson ai = null; string err = "";
            yield return OnlineAIClient.RequestTutorDecision(_tuCfg, sess.Current, ctx, text, local.Intent.ToString(), local.HitIndices, delegate (TutorAIJson r, string e) { ai = r; err = e; });
            if (!_tuActive || tok != _tuTok || sess != _tuSession) yield break;
            TutorDecision decision = local;
            if (ai != null)
            {
                if (!string.IsNullOrEmpty(ai.reply)) { decision = LocalTutorAI.Analyze(text, ctx); decision.Reply = ai.reply; if (!string.IsNullOrEmpty(ai.innerVoice)) decision.InnerVoice = ai.innerVoice; decision.Source = "ai"; }
            }
            else if (!string.IsNullOrEmpty(err)) TuAppend("sys", "在线 AI 不可用，已回退本地导师：" + err);
            ApplyTutorDecision(decision, text, ai != null ? "ai" : "local");
        }

        private static void ApplyTutorDecision(TutorDecision decision, string text, string source)
        {
            _tuBusy = false;
            if (_tuSession == null) return;
            TurnOutcome outcome = null;
            try { outcome = _tuSession.ApplyDecision(decision, text); } catch (Exception e) { Debug.LogWarning("[Tutor] ApplyDecision failed: " + e.Message); }
            if (outcome == null || !outcome.Applied) { RefreshTutorUi(); return; }
            if (!string.IsNullOrEmpty(outcome.Reply)) TuAppend("her", outcome.Reply);
            if (!string.IsNullOrEmpty(outcome.InnerVoice)) TuAppend("her", "（心声）" + outcome.InnerVoice);
            Say(_tuWho, outcome.Reply);
            SpeakTutorReply(outcome.Reply, MoodFromEmotion(outcome.Emotion));
            RefreshTutorUi();
            Debug.Log("[Tutor] turn src=" + source + " correct=" + outcome.IsCorrect + " finished=" + outcome.FinishedQuestion + " mood=" + outcome.MoodAfter + " reply=" + (outcome.Reply ?? "").Substring(0, Mathf.Min(40, (outcome.Reply ?? "").Length)));
            if (outcome.FinishedQuestion) GameApp.I.StartCoroutine(TutorNextRoutine(_tuTok));
        }

        private static IEnumerator TutorNextRoutine(int tok)
        {
            yield return new WaitForSecondsRealtime(1.4f);
            if (!_tuActive || tok != _tuTok || _tuSession == null) yield break;
            AdvanceTutorQuestion();
        }

        private static void AdvanceTutorQuestion()
        {
            if (_tuSession == null) { return; }
            if (_tuSession.Failed) { FinishTutor(); return; }
            bool more = false;
            try { more = _tuSession.Advance(); } catch { }
            if (!more) { FinishTutor(); return; }
            _tuBusy = false;
            RefreshTutorUi();
            string greet = "下一题……";
            try { var g = LocalTutorAI.BuildGreeting(_tuSession.Current, _tuSession.Index, _tuSession.TotalQuestions, true, _tuSession.Index + 1, ""); if (g != null && !string.IsNullOrEmpty(g.Reply)) greet = g.Reply; } catch { }
            TuAppend("her", greet);
            Say(_tuWho, greet);
            SpeakTutorReply(greet, "normal");
        }

        private static void TutorHint()
        {
            if (!_tuActive || _tuSession == null) return;
            var h = _tuSession.RequestHint();
            if (h == null) return;
            TuAppend("her", h.Available ? h.Text : h.Message);
            Say(_tuWho, h.Available ? h.Text : h.Message);
            SpeakTutorReply(h.Available ? h.Text : h.Message, "normal");
            RefreshTutorUi();
        }

        private static void TutorSkip()
        {
            if (!_tuActive || _tuSession == null || _tuBusy) return;
            _tuBusy = true;
            var outcome = _tuSession.ApplySkip();
            if (outcome != null)
            {
                if (!string.IsNullOrEmpty(outcome.Reply)) { TuAppend("her", outcome.Reply); Say(_tuWho, outcome.Reply); SpeakTutorReply(outcome.Reply, MoodFromEmotion(outcome.Emotion)); }
                RefreshTutorUi();
                if (outcome.FinishedQuestion) GameApp.I.StartCoroutine(TutorNextRoutine(_tuTok));
            }
        }

        private static IEnumerator TutorTickLoop(int tok)
        {
            while (_tuActive && tok == _tuTok && _root != null && _tuSession != null)
            {
                float dt = Time.unscaledDeltaTime;
                try { _tuSession.Tick(dt); } catch { }
                var ue = _tuSession.TakePendingUnderstandEvent();
                if (ue != null && ue.Triggered)
                {
                    string line = "……啊，我好像有点明白了：" + (string.IsNullOrEmpty(ue.ConceptName) ? "这个关键点" : ue.ConceptName) + "。";
                    TuAppend("her", line);
                    Say(_tuWho, line);
                    SpeakTutorReply(line, "smile");
                    RefreshTutorUi();
                }
                if (_tuSession.Failed) { FinishTutor(); yield break; }
                if (_tuSession.Phase != GamePhase.Playing) { FinishTutor(); yield break; }
                if (Time.frameCount % 20 == 0) RefreshTutorUi();
                yield return null;
            }
        }

        private static void FinishTutor()
        {
            if (!_tuActive && _tuSession == null) return;
            _tuActive = false; _tuBusy = false;
            SessionResult r = null;
            try { r = _tuSession.BuildResult(); } catch { }
            Clear(_body);
            bool sui = _tuWho == "sui";
            Color accent = sui ? Pink : new Color(0.80f, 0.58f, 0.22f);
            Card(_body, 230, 14, 1000, 520, new Color(0.16f, 0.17f, 0.23f, 0.96f));
            Txt(_body, "辅导成绩单", 40, Cream, 290, 44, 700, 54, TextAnchor.MiddleLeft);
            if (r == null) { Txt(_body, "结算数据读取失败。", 26, Cream, 290, 140, 800, 40); BackToMenu(290, 430); return; }
            string title = r.Failed ? (!string.IsNullOrEmpty(r.FailTitle) ? r.FailTitle : "辅导失败") : (r.GradeTitle ?? r.Grade.ToString());
            Txt(_body, "评价：" + title + "　·　" + TuDiffName(_tuCfg.difficulty) + "　·　" + TuPersonaName(_tuCfg.personality) + "人格", 30, Gold, 290, 112, 900, 44);
            Txt(_body, "答对 " + r.CorrectCount + " / " + r.TotalCount + "　·　正确率 " + (r.Accuracy * 100f).ToString("0") + "%　·　总分 " + r.TotalPoints.ToString("0.0") + " / 100", 27, Cream, 290, 168, 900, 40);
            Txt(_body, "用时 " + GameScorer.FormatTime(r.TotalSeconds) + "　·　最高连击 ×" + r.MaxCombo + "　·　提示 " + r.HintsUsed + " 次　·　跳过 " + r.SkippedCount + " 题", 24, new Color(1, 1, 1, 0.75f), 290, 216, 900, 36);
            string comment = r.Failed ? (r.FailDetail ?? "") : (r.GradeDialogue ?? "");
            if (!string.IsNullOrEmpty(comment)) { TuAppend("her", comment); Say(_tuWho, comment); SpeakTutorReply(comment, r.Failed ? "sad" : "smile"); }
            Txt(_body, comment, 24, new Color(1f, 0.9f, 0.82f), 290, 268, 880, 96);
            if (r.Failed && !string.IsNullOrEmpty(r.FailDetail)) Txt(_body, "失败原因：" + r.FailDetail, 22, new Color(1f, 0.62f, 0.62f), 290, 360, 880, 36);
            Btn(_body, "再来一局", 290, 430, 250, 58, accent, () => StartTutorSession(_tuWho), 26);
            Btn(_body, "换一位", 560, 430, 190, 58, new Color(0.24f, 0.27f, 0.36f), () => StartTutorSession(_tuWho == "sui" ? "shio" : "sui"), 23);
            BackToMenu(770, 430);
            Debug.Log("[Tutor] finish grade=" + r.Grade + " title=" + title + " score=" + r.TotalPoints.ToString("0.0") + " failed=" + r.Failed);
            _tuSession = null;
        }

        /// <summary>V5.1.0：本地 AI「简单办事」——在聊天里直接执行游戏内指令。</summary>
        private static string ChatChore(string raw)
        {
            string t = (raw ?? "").Trim();
            if (t.Length == 0 || t.Length > 24) return null;
            string done = null;
            try
            {
                if (t.Contains("Q版") || t.Contains("Q版立绘") || t.Contains("q版"))
                {
                    GameApp.I.Set.chibi = true; Custom.Use3D = false; SaveSystem.SaveSettings(GameApp.I.Set);
                    if (GameApp.I.Game != null) { GameApp.I.Game.ApplyCustomization(); GameApp.I.Game.ApplyQuality(); }
                    done = "好的，已切换到 Q 版立绘。";
                }
                else if (t.Contains("原版立绘") || t.Contains("普通立绘") || t.Contains("2D"))
                {
                    GameApp.I.Set.chibi = false; Custom.Use3D = false; SaveSystem.SaveSettings(GameApp.I.Set);
                    if (GameApp.I.Game != null) { GameApp.I.Game.ApplyCustomization(); GameApp.I.Game.ApplyQuality(); }
                    done = "嗯，已切回原版 2D 立绘。";
                }
                else if (t.Contains("3D") || t.Contains("模型"))
                {
                    Custom.Use3D = true; SaveSystem.SaveSettings(GameApp.I.Set);
                    if (GameApp.I.Game != null) { GameApp.I.Game.ApplyCustomization(); GameApp.I.Game.ApplyQuality(); }
                    done = "3D 模型已开启（设置里也可随时切回）。";
                }
                else if (t.Contains("抗锯齿"))
                {
                    int[] vals = { 0, 2, 4, 8 };
                    int cur = 0; for (int i = 0; i < vals.Length; i++) if (GameApp.I.Set.antiAlias == vals[i]) cur = i;
                    GameApp.I.Set.antiAlias = vals[(cur + 1) % vals.Length];
                    GameApp.I.ApplySettings(); SaveSystem.SaveSettings(GameApp.I.Set);
                    done = "抗锯齿已切换到 " + GameApp.I.Set.antiAlias + "x。";
                }
                else if (t.Contains("打开设置") || t.Contains("设置面板"))
                {
                    Menus.Close(); Menus.OpenSettings(); done = "设置面板打开了，就在你面前～";
                }
                else if (t.Contains("打开存档") || t.Contains("读档"))
                {
                    Menus.Close(); Menus.OpenSaveLoad(false); done = "读档面板打开了。";
                }
                else if (t.Contains("回标题") || t.Contains("返回标题"))
                {
                    Menus.Close(); if (GameApp.I.Game != null) GameApp.I.Game.Stop(); GameApp.I.ReturnToTitle();
                    return "好，回到标题界面了。（聊天面板已关闭，点「小游戏」可以再回来找我）";
                }
                else if (t.Contains("讲个笑话") || t.Contains("说个笑话"))
                {
                    done = "面包对面团说：你发什么呆？面团说：我在发酵心情。";
                }
                else if (t.Contains("打开语音") || t.Contains("声线设置"))
                {
                    Menus.Close(); Menus.OpenVoiceSettings(); done = "声线设置面板打开了，去挑一个喜欢的声音吧。";
                }
                else if (t.Contains("打开图鉴") || t.Contains("结局图鉴"))
                {
                    Menus.Close(); Menus.OpenGallery(); done = "结局图鉴打开了。";
                }
                else if (t.Contains("打开角色自定义") || t.Contains("角色自定义"))
                {
                    Menus.Close(); Menus.OpenCustomize(); done = "角色自定义面板打开了。";
                }
                else if (t.Contains("打开云端") || t.Contains("云端设置"))
                {
                    Menus.Close(); Menus.OpenCloudApiSettings(); done = "云端 API 语音面板打开了。";
                }
                else if (t.Contains("开始游戏") || t.Contains("开始新游戏"))
                {
                    Menus.Close(); Close(); GameApp.I.StartNewGame(); done = null; return null;
                }
                else if (t.Contains("打开小游戏") || t.Contains("小游戏菜单"))
                {
                    ShowMenu(); done = "回到小游戏菜单啦，还想玩哪个？";
                }
            }
            catch (Exception e) { Debug.LogWarning("[MiniGames] chore failed: " + e.Message); }
            return done;
        }

        /// <summary>V5.1.1：本地快速问答——四则运算、时间/日期/星期、少量常识，离线直接给出正确答案。</summary>
        private static string ChatQuickAnswer(string raw)
        {
            string t = (raw ?? "").Trim();
            if (t.Length == 0) return null;
            try
            {
                // 时间
                if (t.Contains("几点") || t.Contains("现在时间") || t.Contains("现在几点"))
                    return "现在是 " + DateTime.Now.ToString("HH:mm") + "。";
                // 日期 / 星期
                if (t.Contains("星期几") || t.Contains("周几"))
                {
                    string[] wd = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };
                    return "今天是 " + DateTime.Now.ToString("yyyy 年 M 月 d 日") + "，" + wd[(int)DateTime.Now.DayOfWeek] + "。";
                }
                if (t.Contains("今天几号") || t.Contains("今天日期") || t.Contains("今天是什么日子"))
                    return "今天是 " + DateTime.Now.ToString("yyyy 年 M 月 d 日") + "。";
                // 四则运算：形如 12+7、3.5*4、100/8、9-15
                string expr = t.Replace("等于几", "").Replace("等于多少", "").Replace("等于", "").Replace("=", "").Replace("？", "").Replace("?", "").Replace("算一算", "").Replace("计算", "").Replace("×", "*").Replace("x", "*").Replace("X", "*").Replace("÷", "/").Replace(" ", "").Trim();
                int op = -1; char opc = ' ';
                for (int i = 1; i < expr.Length; i++)
                {
                    char c = expr[i];
                    if ((c == '+' || c == '-' || c == '*' || c == '/') && i < expr.Length - 0)
                    {
                        // 允许负号开头
                        op = i; opc = c; break;
                    }
                }
                if (op > 0)
                {
                    string sa = expr.Substring(0, op), sb = expr.Substring(op + 1);
                    double a, b;
                    if (double.TryParse(sa, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out a)
                        && double.TryParse(sb, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out b))
                    {
                        double r;
                        switch (opc)
                        {
                            case '+': r = a + b; break;
                            case '-': r = a - b; break;
                            case '*': r = a * b; break;
                            default:
                                if (Math.Abs(b) < 1e-9) return "除数不能为 0 哦。";
                                r = a / b; break;
                        }
                        return sa + " " + (opc == '*' ? "×" : opc == '/' ? "÷" : opc.ToString()) + " " + sb + " = " + r.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) + "。";
                    }
                }
                // 少量常识
                if (t.Contains("中国首都") || t.Contains("中国的首都")) return "中国的首都是北京。";
                if (t.Contains("日本首都") || t.Contains("日本的首都")) return "日本的首都是东京。";
                if (t.Contains("光速")) return "真空中的光速约 299,792,458 米/秒（约 30 万公里/秒）。";
                if (t.Contains("一年有多少天") || t.Contains("一年几天")) return "平年 365 天，闰年 366 天。";
                if (t.Contains("圆周率")) return "圆周率 π ≈ 3.14159265。";
                if (t.Contains("水的沸点")) return "标准大气压下，水的沸点是 100 摄氏度。";
                if (t.Contains("你叫什么") || t.Contains("你是谁")) return "我是" + CompanYoung(_chatWho) + "，会一直在这里陪你。";
            }
            catch (Exception e) { Debug.LogWarning("[MiniGames] quick answer failed: " + e.Message); }
            return null;
        }

    }
}
