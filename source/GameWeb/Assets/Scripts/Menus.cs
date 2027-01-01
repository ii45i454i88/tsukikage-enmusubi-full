using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>设置 / 存档 / 自定义 / 图鉴 / 结局记录 等弹窗。</summary>
    public static class Menus
    {
        private static GameObject _current;
        private static string _moodPanelWho = "";
        private static int _actionPanelRoute = -1;
        private static string _modelPanelWho = "";
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public static bool IsOpen { get { return _current != null; } }

        public static void Close()
        {
            if (_current != null) UnityEngine.Object.Destroy(_current);
            _current = null;
            _moodPanelWho = "";
            _actionPanelRoute = -1;
            _modelPanelWho = "";
        }

        private static RectTransform OpenPanel(string title, float w = 1400, float h = 840)
        {
            Close();
            if (GameApp.I.PopupRoot != null) GameApp.I.PopupRoot.SetAsLastSibling();
            var root = UIUtil.Rect(GameApp.I.PopupRoot, "panel");
            UIUtil.Stretch(root);
            _current = root.gameObject;
            var veil = root.gameObject.AddComponent<Image>();
            veil.color = new Color(0.01f, 0.01f, 0.03f, 0.78f);
            veil.raycastTarget = true;

            var box = UIUtil.Rect(root, "box");
            UIUtil.Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = UIUtil.Round(96, 30, new Color(0.08f, 0.085f, 0.12f, 0.985f));
            bg.type = Image.Type.Sliced;

            var head = UIUtil.Label(box, title, 42, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft, true);
            UIUtil.Place((RectTransform)head.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -34), new Vector2(800, 56));

            var line = UIUtil.Img(box, UIUtil.Solid(new Color(1, 1, 1, 0.10f)), Color.white, "line");
            UIUtil.Place((RectTransform)line.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -100), new Vector2(w - 112, 2));

            var close = UIUtil.Btn(box, "关闭", new Vector2(140, 58), new Color(0.22f, 0.24f, 0.32f), Color.white, 24, Close);
            UIUtil.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(140, 58));
            return box;
        }

        private static Sprite LoadSprite(string folder, string id)
        {
            if (folder == "Char" && CustomPortraits.IsCustomId(id)) return CustomPortraits.Load(id);
            string key = folder + "/" + id;
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>(folder + "/" + id);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        // ---------------- 暂停 ----------------

        public static void OpenPause()
        {
            var box = OpenPanel("菜单", 800, 760);
            var holder = UIUtil.Rect(box, "items");
            UIUtil.Place(holder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(460, 560));
            var vlg = holder.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            MakeItem(holder, "继续游戏", () => Close());
            MakeItem(holder, "保存进度", () => OpenSaveLoad(true));
            MakeItem(holder, "读取存档", () => OpenSaveLoad(false));
            MakeItem(holder, "角色自定义", () => OpenCustomize());
            MakeItem(holder, "结局记录", () => OpenArchive());
            MakeItem(holder, "设置", () => OpenSettings());
            MakeItem(holder, "返回标题", () =>
            {
                Close();
                if (GameApp.I.Game != null) GameApp.I.Game.Stop();
                GameApp.I.ReturnToTitle();
            });
        }

        private static void MakeItem(RectTransform parent, string text, Action act, Color? color = null)
        {
            var b = UIUtil.Btn(parent, text, new Vector2(420, 64), color ?? new Color(0.16f, 0.18f, 0.25f), Color.white, 26, act);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 420;
            le.preferredHeight = 64;
        }

        // ---------------- 设置 ----------------

        public static void OpenSettings()
        {
            var box = OpenPanel("设置", 1200, 1000);
            var set = GameApp.I.Set;
            float y = -170;

            AddSlider(box, "文字速度", ref y, 0.5f, 3f, set.textSpeed, v =>
            {
                set.textSpeed = v;
                SaveSystem.SaveSettings(set);
            });
            AddSlider(box, "自动播放等待", ref y, 0.6f, 4f, set.autoDelay, v =>
            {
                set.autoDelay = v;
                SaveSystem.SaveSettings(set);
            });
            AddSlider(box, "音乐音量", ref y, 0f, 1f, set.bgmVolume, v =>
            {
                set.bgmVolume = v;
                SaveSystem.SaveSettings(set);
                AudioManager.I.ApplySettings(set);
            });
            AddSlider(box, "音效音量", ref y, 0f, 1f, set.seVolume, v =>
            {
                set.seVolume = v;
                SaveSystem.SaveSettings(set);
                // V4.2.6：AudioManager.PlaySE 读的是它自己缓存的 Settings 实例，
                // 之前这里只存盘不推送，音效音量拖到底也完全没反应。
                if (AudioManager.I != null) AudioManager.I.ApplySettings(set);
            });
            // V4.2.8：角色语音音量（网页版实时同步到 TsukiTTS；Windows 版调节预渲染音频 / 系统朗读的音量）
            AddSlider(box, "语音音量", ref y, 0f, 1f, set.voiceVolume, v =>
            {
                set.voiceVolume = v;
                SaveSystem.SaveSettings(set);
                VoicePlayer.ApplySettings(set);
            });

            var fs = UIUtil.Btn(box, set.fullscreen ? "全屏：开" : "全屏：关", new Vector2(250, 64),
                new Color(0.16f, 0.18f, 0.25f), Color.white, 25, () =>
                {
                    set.fullscreen = !set.fullscreen;
                    Screen.fullScreen = set.fullscreen;
                    SaveSystem.SaveSettings(set);
                    Close();
                    OpenSettings();
                });
            UIUtil.Place((RectTransform)fs.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y), new Vector2(250, 64));

            var custom = UIUtil.Btn(box, "角色自定义", new Vector2(250, 64), new Color(0.55f, 0.36f, 0.45f), Color.white, 25, () => OpenCustomize());
            UIUtil.Place((RectTransform)custom.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(328, y), new Vector2(250, 64));

            // V4.2.9：edge-tts 全部 309 条声线任选；V4.3.0：另增「云端 API 语音」面板（OpenAI 兼容接口）
            var voiceBtn = UIUtil.Btn(box, "声线设置", new Vector2(250, 64), new Color(0.32f, 0.42f, 0.58f), Color.white, 25, () => OpenVoiceSettings());
            UIUtil.Place((RectTransform)voiceBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(592, y), new Vector2(250, 64));

            bool cloudOn = VoicePlayer.IsCloudEngine(set);
            var cloudBtn = UIUtil.Btn(box, cloudOn ? "云端 API 语音 ●" : "云端 API 语音", new Vector2(270, 64),
                cloudOn ? new Color(0.58f, 0.34f, 0.46f) : new Color(0.24f, 0.34f, 0.44f), Color.white, 24, () => OpenCloudApiSettings());
            UIUtil.Place((RectTransform)cloudBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(856, y), new Vector2(270, 64));

            // V5：显示模式（Q版立绘 / 原版立绘 / 3D 模型）与抗锯齿档位（关 / 2x / 4x / 8x）
            int mode = Custom.Data.use3D ? 2 : (set.chibi ? 0 : 1);
            string[] modeNames = { "Q版立绘", "原版立绘", "3D 模型" };
            var chibiBtn = UIUtil.Btn(box, "显示模式：" + modeNames[mode], new Vector2(270, 60),
                mode == 0 ? new Color(0.34f, 0.50f, 0.44f) : mode == 2 ? new Color(0.30f, 0.40f, 0.54f) : new Color(0.16f, 0.18f, 0.25f), Color.white, 24, () =>
                {
                    int m = Custom.Data.use3D ? 2 : (set.chibi ? 0 : 1);
                    m = (m + 1) % 3;
                    set.chibi = m == 0;
                    Custom.Use3D = m == 2;
                    SaveSystem.SaveSettings(set);
                    if (GameApp.I.Game != null) { GameApp.I.Game.ApplyCustomization(); GameApp.I.Game.ApplyQuality(); }
                    Close();
                    OpenSettings();
                });
            UIUtil.Place((RectTransform)chibiBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y - 76), new Vector2(270, 60));

            int[] aaVals = { 0, 2, 4, 8 };
            string[] aaNames = { "抗锯齿：关", "抗锯齿：2x", "抗锯齿：4x", "抗锯齿：8x" };
            int aaIdx = 0;
            for (int i = 0; i < aaVals.Length; i++) if (set.antiAlias == aaVals[i]) aaIdx = i;
            var aaBtn = UIUtil.Btn(box, aaNames[aaIdx], new Vector2(270, 60), new Color(0.24f, 0.34f, 0.44f), Color.white, 24, () =>
            {
                int cur = 0;
                for (int i = 0; i < aaVals.Length; i++) if (set.antiAlias == aaVals[i]) cur = i;
                set.antiAlias = aaVals[(cur + 1) % aaVals.Length];
                SaveSystem.SaveSettings(set);
                GameApp.I.ApplySettings();
                Close();
                OpenSettings();
            });
            UIUtil.Place((RectTransform)aaBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(352, y - 76), new Vector2(270, 60));

            var aiBtn = UIUtil.Btn(box, "AI 设置（作业辅导）", new Vector2(270, 60), new Color(0.30f, 0.34f, 0.50f), Color.white, 23, () => OpenAiSettings());
            UIUtil.Place((RectTransform)aiBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(640, y - 76), new Vector2(270, 60));

            // V5：设置内直接改名（应用到剧情与全部小游戏）
            var rn1 = UIUtil.Label(box, "改名 · 小穗", 21, new Color(0.95f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)rn1.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y - 142), new Vector2(150, 44));
            var inSui = UIUtil.Input(box, Custom.Data.nameSui, 22, new Vector2(250, 44), v =>
            {
                Custom.Data.nameSui = string.IsNullOrEmpty(v) ? "小穗" : v;
                Custom.Save();
                if (GameApp.I.Game != null) GameApp.I.Game.ApplyCustomization();
            });
            inSui.characterLimit = 8;
            UIUtil.Place((RectTransform)inSui.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(220, y - 140), new Vector2(250, 44));
            var rn2 = UIUtil.Label(box, "小汐", 21, new Color(0.95f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)rn2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(490, y - 142), new Vector2(70, 44));
            var inShio = UIUtil.Input(box, Custom.Data.nameShio, 22, new Vector2(250, 44), v =>
            {
                Custom.Data.nameShio = string.IsNullOrEmpty(v) ? "小汐" : v;
                Custom.Save();
                if (GameApp.I.Game != null) GameApp.I.Game.ApplyCustomization();
            });
            inShio.characterLimit = 8;
            UIUtil.Place((RectTransform)inShio.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(560, y - 140), new Vector2(250, 44));

            var qTip = UIUtil.Label(box, "显示模式：Q版立绘（默认）/ 原版立绘 / 3D 模型，剧情与小游戏统一生效；改名即时应用到剧情与全部小游戏；抗锯齿作用于 3D 舞台与整体画面。", 19,
                new Color(1, 1, 1, 0.45f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)qTip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y - 200), new Vector2(1060, 44));

            var tip = UIUtil.Label(box, "提示：空格 / 回车 / 点击画面可推进对话；F5 快速保存，F9 快速读取，Esc 呼出菜单。", 21,
                new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft);
            UIUtil.Place((RectTransform)tip.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64, 40), new Vector2(760, 30));

            // 隐藏故事线开关：只在设置界面右下角出现，尺寸刻意做得很小。
            // 标题界面与主界面不会出现这个入口，也不会出现故事线名称。
            var hiddenToggle = UIUtil.Btn(box, set.yandereEnabled ? "隐藏开关：开" : "隐藏开关：关", new Vector2(150, 38),
                set.yandereEnabled ? new Color(0.38f, 0.24f, 0.30f, 0.95f) : new Color(0.12f, 0.13f, 0.18f, 0.8f),
                new Color(1, 1, 1, 0.72f), 17, () =>
                {
                    set.yandereEnabled = !set.yandereEnabled;
                    SaveSystem.SaveSettings(set);
                    Close();
                    OpenSettings();
                });
            UIUtil.Place((RectTransform)hiddenToggle.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 28), new Vector2(150, 38));

            if (set.yandereEnabled)
            {
                var hiddenEntry = UIUtil.Btn(box, "进入隐藏故事", new Vector2(190, 54),
                    new Color(0.34f, 0.20f, 0.28f, 0.95f), new Color(1f, 0.92f, 0.86f), 22,
                    () =>
                    {
                        Close();
                        GameApp.I.StartYandere();
                    });
                UIUtil.Place((RectTransform)hiddenEntry.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 78), new Vector2(190, 54));
            }
        }

        // ---------------- 声线设置（V4.2.9：edge-tts 全部 309 条声线） ----------------

        private static string _voiceFilter = "";

        public static void OpenVoiceSettings()
        {
            var box = OpenPanel("声线设置", 1240, 840);
            var set = GameApp.I.Set;
            var all = VoicePlayer.AllVoices;
            int total = all.Length;
            int cnCount = 0;
            for (int i = 0; i < total; i++) if (all[i].cn != 0) cnCount++;

            var hint = UIUtil.Label(box,
                "全部 " + total + " 条 edge-tts 声线（中文 " + cnCount + " 条 + 其他语言 " + (total - cnCount) + " 条）均可选；输入关键字筛选，如：晓晓 / Xiaoxiao / 日语 / English。"
                + "当前引擎：" + (VoicePlayer.IsCloudEngine(set) ? "云端 API（本页声线用于 edge-tts 引擎）" : "edge-tts"),
                21, new Color(1, 1, 1, 0.68f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)hint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -110), new Vector2(1120, 40));

            // 筛选输入框（实时刷新下方匹配数量与四个角色「上一条 / 下一条」的轮换范围）
            var input = UIUtil.Input(box, _voiceFilter, 22, new Vector2(560, 50), v => { _voiceFilter = v ?? ""; });
            input.characterLimit = 24;
            if (input.placeholder != null)
            {
                var ph = input.placeholder as Text;
                if (ph != null) ph.text = "输入关键字筛选声线（如 晓晓 / Xiaoxiao / 日语）";
            }
            UIUtil.Place((RectTransform)input.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -158), new Vector2(560, 50));

            var status = UIUtil.Label(box, "", 21, new Color(0.82f, 0.86f, 1f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)status.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(644, -158), new Vector2(540, 50));

            var labelByRole = new Dictionary<string, Text>();
            var matched = new List<VoicePlayer.EdgeVoiceInfo>();

            Action refresh = () =>
            {
                string f = (_voiceFilter ?? "").Trim().ToLowerInvariant();
                matched.Clear();
                for (int i = 0; i < all.Length; i++)
                {
                    var v = all[i];
                    if (f.Length == 0) { matched.Add(v); continue; }
                    string hay = (v.name + " " + v.label + " " + v.locale + " " + v.localeName + " " + v.gender + " " + v.personalities).ToLowerInvariant();
                    if (hay.Contains(f)) matched.Add(v);
                }
                status.text = "当前筛选匹配 " + matched.Count + " / " + total + " 条";
                for (int r = 0; r < VoicePlayer.RoleKeys.Length; r++)
                {
                    string role = VoicePlayer.RoleKeys[r];
                    Text t;
                    if (!labelByRole.TryGetValue(role, out t) || t == null) continue;
                    string cur = VoicePlayer.VoiceOf(role, set);
                    t.text = VoicePlayer.VoiceLabel(cur) + "\n[" + cur + "]" + (cur == VoicePlayer.DefaultVoiceOf(role) ? "  · 默认声线" : "");
                }
            };

            Action<string, int> cycle = (role, dir) =>
            {
                int cnt = matched.Count;
                if (cnt == 0) return;
                string cur = VoicePlayer.VoiceOf(role, set);
                int idx = matched.FindIndex(v => v.name == cur);
                int next = idx < 0 ? (dir > 0 ? 0 : cnt - 1) : ((idx + dir) % cnt + cnt) % cnt;
                VoicePlayer.SetRoleVoice(set, role, matched[next].name);
                SaveSystem.SaveSettings(set);
                VoicePlayer.ApplySettings(set);
                refresh();
            };

            float y = -212;
            for (int r = 0; r < VoicePlayer.RoleKeys.Length; r++)
            {
                string role = VoicePlayer.RoleKeys[r];
                var lab = UIUtil.Label(box, role, 30, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)lab.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y), new Vector2(92, 80));

                var vlab = UIUtil.Label(box, "", 21, Color.white, TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)vlab.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, y), new Vector2(560, 80));
                vlab.horizontalOverflow = HorizontalWrapMode.Wrap;
                vlab.verticalOverflow = VerticalWrapMode.Truncate;
                labelByRole[role] = vlab;

                var prev = UIUtil.Btn(box, "◀ 上一条", new Vector2(128, 58), new Color(0.16f, 0.18f, 0.25f), new Color(1, 1, 1, 0.85f), 20, () => cycle(role, -1));
                UIUtil.Place((RectTransform)prev.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(728, y), new Vector2(128, 58));
                var next = UIUtil.Btn(box, "下一条 ▶", new Vector2(128, 58), new Color(0.16f, 0.18f, 0.25f), new Color(1, 1, 1, 0.85f), 20, () => cycle(role, 1));
                UIUtil.Place((RectTransform)next.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(864, y), new Vector2(128, 58));
                var test = UIUtil.Btn(box, "试听", new Vector2(92, 58), new Color(0.52f, 0.34f, 0.46f), Color.white, 21, () =>
                {
                    string sample = role == "小穗" ? "你好呀，我是小穗。今天的海风很温柔，要不要一起去海边走走？"
                        : role == "悠" ? "……你来了。今天的夜色，和那天一样温柔。"
                        : role == "小汐" ? "「你好呀！我是小汐，今天也要一起玩哦！」"
                        : "海风轻轻吹过，夜色温柔地落了下来。";
                    VoicePlayer.ApplySettings(set);
                    VoicePlayer.Speak(role, sample, "smile");
                });
                UIUtil.Place((RectTransform)test.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(1000, y), new Vector2(92, 58));
                y -= 100;
            }

            // 说明文字，位于声线行下方、底部按钮上方
            var note = UIUtil.Label(box,
                "· 四个角色可各自任选全部 " + total + " 条 edge-tts 声线（中文 " + cnCount + " 条 + 其他语言 " + (total - cnCount) + " 条），「其他」配角沿用「小穗」声线。\n"
                + "· 输入关键字筛选后在匹配结果中轮换，点「试听」立即朗读示例台词。\n"
                + "· Windows 版：随包 EdgeVoice 运行时逐句在线合成（约 1~3 秒）并缓存，断网自动改用系统语音兜底。\n"
                + "· 网页版：浏览器内直连合成，推荐 Microsoft Edge（Chrome / Firefox 会自动回退浏览器自带朗读）。",
                17, new Color(1, 1, 1, 0.58f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)note.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -600), new Vector2(1112, 150));

            var reset = UIUtil.Btn(box, "恢复默认声线", new Vector2(230, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 22, () =>
            {
                set.voiceShio = VoicePlayer.DefaultVoiceOf("小穗");
                set.voiceYou = VoicePlayer.DefaultVoiceOf("悠");
                set.voiceXi = VoicePlayer.DefaultVoiceOf("小汐");
                set.voiceNarr = VoicePlayer.DefaultVoiceOf("旁白");
                set.voiceOther = VoicePlayer.DefaultVoiceOf("其他");
                SaveSystem.SaveSettings(set);
                VoicePlayer.ApplySettings(set);
                refresh();
            });
            UIUtil.Place((RectTransform)reset.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64, 28), new Vector2(230, 54));

            var back = UIUtil.Btn(box, "返回设置", new Vector2(200, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 24, () => { Close(); OpenSettings(); });
            UIUtil.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 28), new Vector2(200, 54));

            // 输入变化时刷新筛选（InputField 的 onValueChanged 同时触发 _voiceFilter 更新与刷新）
            var inputField = input.GetComponent<InputField>();
            if (inputField != null) inputField.onValueChanged.AddListener(_ => refresh());
            refresh();
        }

        // ---------------- 云端 API 语音（V4.3.1：五家服务商：OpenAI 兼容 / Azure / Qwen-TTS / Qwen 实时 / 火山引擎） ----------------

        private static string CloudSampleFor(string role)
        {
            return role == "小穗" ? "你好呀，我是小穗。今天的海风很温柔，要不要一起去海边走走？"
                : role == "悠" ? "……你来了。今天的夜色，和那天一样温柔。"
                : role == "小汐" ? "「你好呀！我是小汐，今天也要一起玩哦！」"
                : "海风轻轻吹过，夜色温柔地落了下来。";
        }

        private static InputField CloudInput(RectTransform box, float x, float y, float w, float h, string value, string placeholder, int limit, Action<string> onChange, int fontSize = 20)
        {
            var input = UIUtil.Input(box, value ?? "", fontSize, new Vector2(w, h), onChange);
            // UIUtil.Input 默认 characterLimit=8，先设 text 会把较长的初始值（如接口地址）截成 8 个字符；
            // 这里放宽上限后把完整初始值重新写回（不触发回调）。
            input.characterLimit = limit;
            input.SetTextWithoutNotify(value ?? "");
            if (input.placeholder != null)
            {
                var ph = input.placeholder as Text;
                if (ph != null) ph.text = placeholder;
            }
            UIUtil.Place((RectTransform)input.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h));
            return input;
        }

        private static IEnumerator CloudStatusPoller(Text label)
        {
            string last = null;
            for (int i = 0; i < 200; i++)
            {
                if (label == null) yield break;
                string s = VoicePlayer.LastCloudStatus ?? "";
                if (s != last)
                {
                    last = s;
                    label.text = "最近云端请求：" + (string.IsNullOrEmpty(s) ? "（暂无）点「试听」后这里显示结果" : s);
                    label.color = (VoicePlayer.LastCloudOk) ? new Color(0.72f, 0.95f, 0.78f) : new Color(1f, 0.82f, 0.72f);
                }
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }

        public static void OpenCloudApiSettings()
        {
            var box = OpenPanel("云端 API 语音 · 多服务商", 1240, 930);
            var set = GameApp.I.Set;
            string provider = VoicePlayer.CloudProvider(set);

            var hint = UIUtil.Label(box,
                "五家云端语音：OpenAI 兼容 / Azure OpenAI / 阿里云 Qwen-TTS / 阿里云 Qwen 实时（WebSocket）/ 火山引擎豆包语音。点下方服务商按钮切换并套用默认接口、模型与声线（保留 Key / AppID）；修改任一项即保存并启用云端 API。",
                16, new Color(1, 1, 1, 0.68f), TextAnchor.MiddleLeft);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIUtil.Place((RectTransform)hint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -96), new Vector2(1120, 46));

            Action persist = () =>
            {
                SaveSystem.SaveSettings(set);
                VoicePlayer.ApplySettings(set);
            };

            var engineLabel = UIUtil.Label(box, "", 20, new Color(0.82f, 0.86f, 1f), TextAnchor.MiddleLeft);
            Action refreshEngine = () =>
            {
                bool on = VoicePlayer.IsCloudEngine(set);
                engineLabel.text = "当前引擎：" + (on ? "云端 API（" + VoicePlayer.CloudProviderLabel(provider) + "）· 所有台词走云端" : "edge-tts（309 条声线）");
                engineLabel.color = on ? new Color(1f, 0.78f, 0.85f) : new Color(0.82f, 0.86f, 1f);
            };

            var useEdge = UIUtil.Btn(box, "使用 edge-tts", new Vector2(200, 46), new Color(0.22f, 0.24f, 0.32f), Color.white, 21, () =>
            {
                VoicePlayer.SetEngine(set, "edge");
                persist(); refreshEngine();
            });
            UIUtil.Place((RectTransform)useEdge.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -154), new Vector2(200, 46));
            var useCloud = UIUtil.Btn(box, "使用云端 API", new Vector2(200, 46), new Color(0.55f, 0.36f, 0.45f), Color.white, 21, () =>
            {
                VoicePlayer.SetEngine(set, "cloud");
                persist(); refreshEngine();
            });
            UIUtil.Place((RectTransform)useCloud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(272, -154), new Vector2(200, 46));
            UIUtil.Place((RectTransform)engineLabel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(486, -154), new Vector2(700, 46));

            // —— 服务商切换（五个按钮；点击即套用该家默认接口 / 模型 / 格式 / 五条声线）
            var pLabels = new[] { "OpenAI 兼容", "Azure OpenAI", "阿里·Qwen-TTS", "阿里·Qwen 实时", "火山·豆包语音" };
            for (int i = 0; i < VoicePlayer.CloudProviders.Length; i++)
            {
                string pid = VoicePlayer.CloudProviders[i];
                bool active = pid == provider;
                var pb = UIUtil.Btn(box, (active ? "● " : "") + pLabels[i], new Vector2(212, 42),
                    active ? new Color(0.58f, 0.34f, 0.46f) : new Color(0.20f, 0.26f, 0.36f), Color.white, 19, () =>
                    {
                        if (VoicePlayer.CloudProvider(set) == pid)
                        {
                            VoicePlayer.SetEngine(set, "cloud");
                            persist(); refreshEngine();
                            return;
                        }
                        VoicePlayer.ApplyCloudProviderPreset(set, pid);
                        VoicePlayer.SetEngine(set, "cloud");
                        persist();
                        OpenCloudApiSettings();
                    });
                UIUtil.Place((RectTransform)pb.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64 + i * 220, -208), new Vector2(212, 42));
            }

            // 修改云端配置时自动切到云端 API 引擎并保存
            Action<string> bindText = (val) =>
            {
                if (!VoicePlayer.IsCloudEngine(set)) VoicePlayer.SetEngine(set, "cloud");
                persist();
                refreshEngine();
            };

            // —— 接口地址 + 节点 / 说明
            var lUrl = UIUtil.Label(box, "接口地址", 20, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)lUrl.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -262), new Vector2(112, 46));
            CloudInput(box, 180, -262, 610, 46, set.cloudApiBase, VoicePlayer.CloudDefaultBaseOf(provider), 300, v => { set.cloudApiBase = (v ?? "").Trim(); bindText(v); });

            if (provider == "qwen-tts" || provider == "qwen-realtime")
            {
                string low = (set.cloudApiBase ?? "").ToLowerInvariant();
                bool intl = low.Contains("-intl") || low.Contains("ap-southeast-1");
                Action<bool> setRegion = (toIntl) =>
                {
                    if (provider == "qwen-tts") set.cloudApiBase = toIntl ? "https://dashscope-intl.aliyuncs.com" : "https://dashscope.aliyuncs.com";
                    else set.cloudApiBase = toIntl ? "wss://dashscope-intl.aliyuncs.com/api-ws/v1/realtime" : "wss://dashscope.aliyuncs.com/api-ws/v1/realtime";
                    VoicePlayer.SetEngine(set, "cloud");
                    persist();
                    OpenCloudApiSettings();
                };
                var rbBj = UIUtil.Btn(box, "北京节点", new Vector2(150, 46), !intl ? new Color(0.50f, 0.36f, 0.5f) : new Color(0.20f, 0.26f, 0.36f), Color.white, 19, () => setRegion(false));
                UIUtil.Place((RectTransform)rbBj.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(806, -262), new Vector2(150, 46));
                var rbSg = UIUtil.Btn(box, "新加坡节点", new Vector2(150, 46), intl ? new Color(0.50f, 0.36f, 0.5f) : new Color(0.20f, 0.26f, 0.36f), Color.white, 19, () => setRegion(true));
                UIUtil.Place((RectTransform)rbSg.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(964, -262), new Vector2(150, 46));
            }
            else
            {
                string urlNote = provider == "azure" ? "资源终结点（Azure 门户「终结点」）"
                    : provider == "volcengine" ? "默认官方地址即可"
                    : "OpenAI / 硅基流动 / one-api 网关地址";
                var un = UIUtil.Label(box, urlNote, 15, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)un.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(806, -262), new Vector2(360, 46));
            }
            var epPreview = UIUtil.Label(box, "实际请求：" + VoicePlayer.CloudFullEndpoint(set), 15, new Color(0.7f, 0.82f, 1f, 0.75f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)epPreview.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(180, -308), new Vector2(996, 22));

            // —— API Key + AppID（仅火山引擎）
            var lKey = UIUtil.Label(box, "API Key", 20, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)lKey.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -342), new Vector2(112, 46));
            string keyPh = provider == "azure" ? "Azure api-key"
                : provider == "qwen-tts" ? "百炼按量付费 Key（sk-…）"
                : provider == "qwen-realtime" ? "百炼 Key（sk-… 或 sk-ws-…）"
                : provider == "volcengine" ? "Access Token（Bearer;…）"
                : "sk-…（本地网关可留空）";
            CloudInput(box, 180, -342, 410, 46, set.cloudApiKey, keyPh, 400, v => { set.cloudApiKey = (v ?? "").Trim(); bindText(v); });
            Color appIdColor = provider == "volcengine" ? new Color(1f, 0.95f, 0.9f) : new Color(0.62f, 0.64f, 0.72f);
            var lApp = UIUtil.Label(box, "AppID", 20, appIdColor, TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)lApp.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(604, -342), new Vector2(74, 46));
            CloudInput(box, 682, -342, 360, 46, set.cloudAppId, provider == "volcengine" ? "火山引擎 AppID（必填）" : "仅火山引擎需要", 80, v => { set.cloudAppId = (v ?? "").Trim(); bindText(v); });

            string keyHintText = provider == "azure" ? "请求头 api-key: <Key>；Key 仅保存在本机设置里"
                : provider == "qwen-tts" ? "Authorization: Bearer <Key>（百炼按量付费 Key，sk- 开头；北京 / 新加坡的 Key 必须与节点一致）"
                : provider == "qwen-realtime" ? "Authorization: Bearer <Key>（百炼 Key；Coding Plan 的 sk-ws- Key 已实测可用；实时接口仅 Windows 版可用）"
                : provider == "volcengine" ? "Authorization: Bearer;<Access Token>；AppID + Token 来自火山引擎语音技术控制台"
                : "Authorization: Bearer <Key>；本地网关可留空；Key 仅保存在本机设置里";
            var keyHint = UIUtil.Label(box, keyHintText, 15, new Color(1, 1, 1, 0.52f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)keyHint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(180, -389), new Vector2(996, 22));

            // —— 模型 + 输出格式
            var lModel = UIUtil.Label(box, provider == "azure" ? "部署名" : "模型", 20, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)lModel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -416), new Vector2(112, 46));
            CloudInput(box, 180, -416, 430, 46, set.cloudModel, VoicePlayer.CloudDefaultModelOf(provider), 160, v => { set.cloudModel = (v ?? "").Trim(); bindText(v); });
            if (provider == "openai" || provider == "azure")
            {
                var fmtBtn = UIUtil.Btn(box, "格式：" + VoicePlayer.CloudFormat(set), new Vector2(150, 46), new Color(0.24f, 0.30f, 0.40f), Color.white, 19, () => { });
                var fmtText = fmtBtn.GetComponentInChildren<Text>();
                fmtBtn.onClick.AddListener(() =>
                {
                    set.cloudFormat = VoicePlayer.CloudFormat(set) == "wav" ? "mp3" : "wav";
                    if (fmtText != null) fmtText.text = "格式：" + VoicePlayer.CloudFormat(set);
                    bindText(set.cloudFormat);
                });
                UIUtil.Place((RectTransform)fmtBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(628, -416), new Vector2(150, 46));
            }
            else
            {
                var fmtLab = UIUtil.Label(box, "格式：" + VoicePlayer.CloudFormat(set) + "（服务商决定）", 17, new Color(0.8f, 0.85f, 0.95f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)fmtLab.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(630, -416), new Vector2(280, 46));
            }

            string modelHintText;
            switch (provider)
            {
                case "azure":
                    modelHintText = "填部署名（deployment），如 tts / gpt-4o-mini-tts 的部署名；实际地址自动拼 /openai/deployments/{部署名}/audio/speech?api-version=2024-10-21；部署名含 gpt-4o 时附带情感 instructions。";
                    break;
                case "qwen-tts":
                    modelHintText = "模型例：qwen3-tts-flash / qwen3-tts-plus / qwen-tts；走百炼原生 HTTP，返回 output.audio.data 或 audio.url（自动下载并转 24k WAV）。需按量付费 API Key（sk- 开头）。";
                    break;
                case "qwen-realtime":
                    modelHintText = "模型例：qwen-audio-3.1-realtime-flash（默认）/ qwen-audio-3.1-realtime-plus / qwen-audio-3.0-realtime-flash；WebSocket 实时对话式合成，按情绪自动写入 instructions 与 speech_rate；仅 Windows 版可用（浏览器无法给 WebSocket 带鉴权头）。";
                    break;
                case "volcengine":
                    modelHintText = "「模型」= 集群 cluster（默认 volcano_tts）；voice 填音色 voice_type，如 zh_female_shuangkuaisisi_moon_bigtts；返回 base64 mp3 自动解码。";
                    break;
                default:
                    modelHintText = "模型例：tts-1 / gpt-4o-mini-tts（含 gpt-4o 时附带情感 instructions）；硅基流动：FunAudioLLM/CosyVoice2-0.5B；Groq：playai-tts；本地网关可自填模型名。";
                    break;
            }
            var modelHint = UIUtil.Label(box, modelHintText, 16, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);
            modelHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIUtil.Place((RectTransform)modelHint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(180, -460), new Vector2(996, 40));

            // —— 角色声线名
            var sec = UIUtil.Label(box, "角色声线 / 音色（写给该服务商的 voice 参数，按各家文档自由填写；点「试听」用当前引擎朗读该角色示例台词）", 18, new Color(0.96f, 0.72f, 0.79f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)sec.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -506), new Vector2(1112, 26));

            float ry = -540;
            foreach (var role in VoicePlayer.CloudRoleKeys)
            {
                string r = role;
                var lab = UIUtil.Label(box, r == "其他" ? "其他配角" : r, 20, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)lab.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, ry), new Vector2(112, 44));
                string ph = r == "其他" ? "其余配角的 voice" : ("voice，如 " + VoicePlayer.CloudDefaultVoiceOf(provider, r));
                CloudInput(box, 180, ry, 610, 44, VoicePlayer.CloudVoiceOfRole(set, r), ph, 120,
                    v => { VoicePlayer.SetCloudVoice(set, r, v); bindText(v); });
                if (r != "其他")
                {
                    var test = UIUtil.Btn(box, "试听" + r, new Vector2(150, 44), new Color(0.52f, 0.34f, 0.46f), Color.white, 19, () =>
                    {
                        VoicePlayer.Speak(r, CloudSampleFor(r), "smile");
                    });
                    UIUtil.Place((RectTransform)test.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(806, ry), new Vector2(150, 44));
                }
                ry -= 46;
            }

            // —— 最近一次云端请求状态（打开面板时启动轮询，面板关闭后自动结束）
            var status = UIUtil.Label(box, "最近云端请求：…", 18, new Color(1f, 0.85f, 0.75f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)status.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -778), new Vector2(1112, 36));
            if (GameApp.I != null) GameApp.I.StartCoroutine(CloudStatusPoller(status));

            var reset = UIUtil.Btn(box, "恢复默认", new Vector2(230, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 22, () =>
            {
                set.cloudProvider = "openai";
                set.cloudAppId = "";
                set.cloudApiKey = "";
                VoicePlayer.ApplyCloudProviderPreset(set, "openai");
                VoicePlayer.SetEngine(set, "edge");
                persist();
                OpenCloudApiSettings();
            });
            UIUtil.Place((RectTransform)reset.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64, 26), new Vector2(230, 54));

            var back = UIUtil.Btn(box, "返回设置", new Vector2(200, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 24, () => { Close(); OpenSettings(); });
            UIUtil.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 26), new Vector2(200, 54));

            refreshEngine();
        }

        private static void AddSlider(RectTransform box, string label, ref float y, float min, float max, float value, Action<float> onChange)
        {
            var t = UIUtil.Label(box, label, 28, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)t.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, y), new Vector2(300, 50));
            var s = UIUtil.Slider(box, (value - min) / (max - min), new Vector2(560, 40), v =>
            {
                onChange(min + v * (max - min));
            });
            UIUtil.Place((RectTransform)s.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(380, y - 5), new Vector2(560, 40));
            var val = UIUtil.Label(box, value.ToString("0.0"), 24, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)val.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(970, y), new Vector2(120, 50));
            s.onValueChanged.AddListener(v => val.text = (min + v * (max - min)).ToString("0.0"));
            y -= 92;
        }

        // ---------------- 存档 ----------------

        public static void OpenSaveLoad(bool saveMode)
        {
            var box = OpenPanel(saveMode ? "保存进度" : "读取存档", 1660, 940);

            var hint = UIUtil.Label(box,
                saveMode ? "自动存档与新周目存档由系统维护，不会被你手动覆盖。" : "自动存档在每章开始与每次选择后更新；结局存档保留最近一次通关。",
                21, new Color(1, 1, 1, 0.48f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)hint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -108), new Vector2(1200, 32));

            var grid = UIUtil.Rect(box, "grid");
            UIUtil.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -46), new Vector2(1580, 750));
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(500, 132);
            glg.spacing = new Vector2(18, 12);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;

            var slots = new List<int> { SaveSystem.SlotAuto, SaveSystem.SlotNewRun, SaveSystem.SlotEnding };
            for (int i = 0; i < SaveSystem.SlotCount; i++) slots.Add(i);

            foreach (var slot in slots)
            {
                int s = slot;
                var data = SaveSystem.LoadSlot(s);
                bool lockedSecret = data.used && !string.IsNullOrEmpty(data.chapterId)
                    && data.chapterId.StartsWith("yan") && (GameApp.I.Set == null || !GameApp.I.Set.yandereEnabled);
                var cell = UIUtil.Rect(grid, "slot" + s);
                var img = cell.gameObject.AddComponent<Image>();
                bool special = s < 0;
                Color cellColor = !data.used ? new Color(0.10f, 0.11f, 0.15f, 0.85f)
                    : special ? new Color(0.16f, 0.14f, 0.19f, 0.95f) : new Color(0.14f, 0.16f, 0.22f, 0.95f);
                img.sprite = UIUtil.Round(64, 18, cellColor);
                img.type = Image.Type.Sliced;
                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    if (lockedSecret)
                    {
                        GameApp.I.Toast("该存档属于尚未开启的隐藏故事");
                        return;
                    }
                    if (saveMode)
                    {
                        if (special) { GameApp.I.Toast("该存档位由系统管理，不能手动覆盖"); return; }
                        GameApp.I.SaveToSlot(s);
                        Close();
                        GameApp.I.Toast("已保存到 " + SaveSystem.SlotLabel(s) + " 号存档");
                    }
                    else
                    {
                        if (!data.used) { GameApp.I.Toast("这个存档位是空的"); return; }
                        Close();
                        GameApp.I.LoadSlot(s);
                    }
                });

                string tagText = SaveSystem.SlotLabel(s);
                var idx = UIUtil.Label(cell, tagText, special ? 24 : 30, new Color(0.9f, 0.75f, 0.55f), TextAnchor.UpperLeft);
                UIUtil.Place((RectTransform)idx.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -12), new Vector2(150, 34));

                string title = data.used ? (string.IsNullOrEmpty(data.chapterTitle) ? data.chapterId : data.chapterTitle) : "—— 空 ——";
                if (lockedSecret) title = "隐藏内容 · 未开启";
                var ct = UIUtil.Label(cell, title, 22, new Color(1f, 0.97f, 0.93f), TextAnchor.UpperLeft);
                UIUtil.Place((RectTransform)ct.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(120, -14), new Vector2(360, 32));

                string prev = data.used ? Trim(data.preview, special ? 34 : 42) : (saveMode ? (special ? "由系统写入" : "点击保存当前进度") : "暂无存档");
                if (lockedSecret) prev = "开启隐藏开关后可读取";
                var pv = UIUtil.Label(cell, prev, 18, new Color(1, 1, 1, 0.62f), TextAnchor.UpperLeft);
                UIUtil.Place((RectTransform)pv.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -54), new Vector2(460, 40));

                string tm = data.used ? data.time : "";
                var tt = UIUtil.Label(cell, tm, 16, new Color(1, 1, 1, 0.4f), TextAnchor.LowerLeft);
                UIUtil.Place((RectTransform)tt.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 6), new Vector2(300, 20));

                if (data.used)
                {
                    string aff = Custom.Text("小穗") + " " + data.affSui + " · " + Custom.Text("小汐") + " " + data.affShio;
                    var at = UIUtil.Label(cell, aff, 17, new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight);
                    UIUtil.Place((RectTransform)at.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 10), new Vector2(300, 24));
                }
            }

            var arcBtn = UIUtil.Btn(box, "结局记录", new Vector2(200, 54), new Color(0.20f, 0.18f, 0.26f), Color.white, 23, OpenArchive);
            UIUtil.Place((RectTransform)arcBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(200, 54));

            var exportBtn = UIUtil.Btn(box, "导出全部存档", new Vector2(220, 54), new Color(0.20f, 0.30f, 0.27f), Color.white, 22, () =>
            {
                try
                {
                    string p = SaveTransfer.ExportAll();
                    string where = p.StartsWith(SaveTransfer.PublicExportDir) ? "下载/月影缘结存档" : "存档导出";
                    GameApp.I.Toast("已导出到 " + where + "：" + Path.GetFileName(p));
                }
                catch (Exception e)
                {
                    GameApp.I.Toast("导出失败：" + e.Message);
                }
            });
            UIUtil.Place((RectTransform)exportBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 28), new Vector2(220, 54));

            var importBtn = UIUtil.Btn(box, "导入存档", new Vector2(180, 54), new Color(0.24f, 0.26f, 0.36f), Color.white, 22, OpenImport);
            UIUtil.Place((RectTransform)importBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-296, 28), new Vector2(180, 54));

            var pathTip = UIUtil.Label(box, "导出位置：" + SaveTransfer.PublicExportDir, 15, new Color(1, 1, 1, 0.34f), TextAnchor.LowerRight);
            UIUtil.Place((RectTransform)pathTip.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 92), new Vector2(900, 24));
        }

        /// <summary>选择并导入一个导出的存档包（Windows / 安卓通用）。</summary>
        private static void OpenImport()
        {
            List<string> files = SaveTransfer.FindBundles();
            if (files.Count == 0)
            {
                GameApp.I.Toast("没有找到存档文件，请查看存档界面的导出目录");
                return;
            }

            var box = OpenPanel("导入存档", 1180, 760);

            var hint = UIUtil.Label(box,
                "选择要导入的存档文件；同编号的本地存档会被覆盖，自动存档、结局存档与全局设置也会一并更新。",
                20, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)hint.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -108), new Vector2(1060, 30));

            float y = -152;
            int shown = 0;
            foreach (var file in files)
            {
                if (shown >= 8) break;
                string path = file;
                string fname = Path.GetFileName(path);

                var row = UIUtil.Rect(box, "file" + shown);
                UIUtil.Place(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1060, 60));
                var img = row.gameObject.AddComponent<Image>();
                img.sprite = UIUtil.Round(32, 14, new Color(0.14f, 0.16f, 0.22f, 0.95f));
                img.type = Image.Type.Sliced;
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    string err;
                    int n = SaveTransfer.Import(path, out err);
                    if (n <= 0)
                    {
                        GameApp.I.Toast("导入失败：" + (string.IsNullOrEmpty(err) ? "未知错误" : err));
                        return;
                    }
                    Close();
                    GameApp.I.Toast("已导入 " + n + " 个存档");
                    OpenSaveLoad(false);
                });

                var nameLbl = UIUtil.Label(row, fname, 21, new Color(1f, 0.97f, 0.93f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)nameLbl.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(760, 40));

                string when = "";
                try { when = File.GetLastWriteTime(path).ToString("yyyy/MM/dd HH:mm"); } catch { }
                var timeLbl = UIUtil.Label(row, when, 17, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleRight);
                UIUtil.Place((RectTransform)timeLbl.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(260, 30));

                y -= 68;
                shown++;
            }

            if (files.Count > shown)
            {
                var more = UIUtil.Label(box, "还有 " + (files.Count - shown) + " 个文件未显示，请清理导出目录后重试", 17,
                    new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)more.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(58, 26), new Vector2(1060, 24));
            }
        }

        private static string Trim(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }

        // ---------------- 角色自定义 ----------------

        private static int _customizeActive = 0;

        public static void OpenCustomize(int active = -1)
        {
            if (active < 0) active = _customizeActive;
            active = Mathf.Clamp(active, 0, 1);
            _customizeActive = active;

            var box = OpenPanel("角色自定义", 1500, 940);

            var tip = UIUtil.Label(box,
                "名字会替换剧情中所有「小穗」「小汐」；立绘可互换，也可为 8 种心情上传自己的表情/动作图。剧情动作按故事线独立保存，互不覆盖。",
                19, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)tip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -108), new Vector2(1380, 30));

            var tabA = UIUtil.Btn(box, "A · " + Custom.NameOf("sui"), new Vector2(300, 50),
                active == 0 ? new Color(0.55f, 0.34f, 0.44f) : new Color(0.20f, 0.21f, 0.27f), Color.white, 22,
                () => OpenCustomize(0));
            UIUtil.Place((RectTransform)tabA.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-160, -146), new Vector2(300, 50));

            var tabB = UIUtil.Btn(box, "B · " + Custom.NameOf("shio"), new Vector2(300, 50),
                active == 1 ? new Color(0.55f, 0.34f, 0.44f) : new Color(0.20f, 0.21f, 0.27f), Color.white, 22,
                () => OpenCustomize(1));
            UIUtil.Place((RectTransform)tabB.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(160, -146), new Vector2(300, 50));

            BuildCustomColumn(box, active == 0);

            var reset = UIUtil.Btn(box, "恢复默认", new Vector2(200, 54), new Color(0.30f, 0.20f, 0.24f), Color.white, 23, () =>
            {
                Custom.Reset();
                RefreshCustomization();
                Close();
                OpenCustomize(active);
            });
            UIUtil.Place((RectTransform)reset.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(200, 54));

            var mood = UIUtil.Btn(box, "当前角色 · 表情立绘", new Vector2(240, 54), new Color(0.22f, 0.28f, 0.38f), Color.white, 21,
                () => OpenCustomPortraits(active == 0));
            UIUtil.Place((RectTransform)mood.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(270, 28), new Vector2(240, 54));

            var actionBtn = UIUtil.Btn(box, "剧情动作 · 分线独立", new Vector2(240, 54), new Color(0.30f, 0.24f, 0.34f), Color.white, 21,
                () => OpenActionPortraits(GameApp.I.RouteIndex));
            UIUtil.Place((RectTransform)actionBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(526, 28), new Vector2(240, 54));

            var modelBtn = UIUtil.Btn(box, "3D 模型 · 上传", new Vector2(240, 54), new Color(0.24f, 0.30f, 0.40f), Color.white, 21,
                () => OpenModelPanel(_customizeActive == 0));
            UIUtil.Place((RectTransform)modelBtn.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(782, 28), new Vector2(240, 54));

            var applyTip = UIUtil.Label(box, "改动会立即生效，并从下一句对话开始使用新的名字与立绘。", 19,
                new Color(1, 1, 1, 0.42f), TextAnchor.LowerRight);
            UIUtil.Place((RectTransform)applyTip.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 94), new Vector2(800, 28));
        }

        // ---------------- 3D 模型 ----------------

        public static void OnModelUploaded(string who)
        {
            if (_current != null && _modelPanelWho == who)
                OpenModelPanel(who == "sui");
        }

        public static void OpenModelPanel(bool isSui)
        {
            string who = isSui ? "sui" : "shio";
            var box = OpenPanel("3D 角色模型", 1260, 720);
            _modelPanelWho = who;

            var tabA = UIUtil.Btn(box, "A · " + Custom.NameOf("sui"), new Vector2(260, 48),
                isSui ? new Color(0.55f, 0.34f, 0.44f) : new Color(0.20f, 0.21f, 0.27f), Color.white, 21,
                () => OpenModelPanel(true));
            UIUtil.Place((RectTransform)tabA.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-140, -112), new Vector2(260, 48));

            var tabB = UIUtil.Btn(box, "B · " + Custom.NameOf("shio"), new Vector2(260, 48),
                !isSui ? new Color(0.55f, 0.34f, 0.44f) : new Color(0.20f, 0.21f, 0.27f), Color.white, 21,
                () => OpenModelPanel(false));
            UIUtil.Place((RectTransform)tabB.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(140, -112), new Vector2(260, 48));

            string status = Custom.HasCustomModel(who) ? "当前：自定义 · " + Custom.ModelLabel(who) : "当前：内置 3D · " + (isSui ? "新月冰冰" : "泠鸢");
            var name = UIUtil.Label(box, status, 26, new Color(1f, 0.93f, 0.84f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)name.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -196), new Vector2(1100, 38));

            var info = UIUtil.Label(box,
                "支持 PMX / GLB / GLTF / VRM / OBJ / ZIP。PMX 需要同目录贴图；安卓请优先把 PMX 与 tex、sp、toon 文件夹一起压成 ZIP。\n" +
                "上传后立即替换当前角色的 3D 显示，动作由程序实时驱动；切换回经典 2D 立绘后仍可使用原来的表情/动作图。",
                20, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)info.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -248), new Vector2(1080, 92));

            var upload = UIUtil.Btn(box, "上传模型（PMX / GLB / OBJ / ZIP）", new Vector2(430, 62),
                new Color(0.34f, 0.40f, 0.56f), Color.white, 23, () => ModelUploader.Pick(who));
            UIUtil.Place((RectTransform)upload.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -360), new Vector2(430, 62));

            var reset = UIUtil.Btn(box, "恢复内置 3D", new Vector2(240, 62),
                new Color(0.30f, 0.24f, 0.34f), Color.white, 22, () =>
                {
                    Custom.SetModel(who, "", "");
                    Custom.Use3D = true;
                    if (GameApp.I != null) { GameApp.I.Refresh3DStage(); GameApp.I.Toast("已恢复内置 3D 模型"); }
                    OpenModelPanel(isSui);
                });
            UIUtil.Place((RectTransform)reset.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(540, -360), new Vector2(240, 62));

            var toggle = UIUtil.Btn(box, Custom.Data.use3D ? "实时 3D：开" : "实时 3D：关（经典立绘）", new Vector2(330, 62),
                Custom.Data.use3D ? new Color(0.24f, 0.46f, 0.38f) : new Color(0.30f, 0.22f, 0.26f), Color.white, 21, () =>
                {
                    Custom.Use3D = !Custom.Data.use3D;
                    if (GameApp.I != null) { GameApp.I.ApplyCustomization(); GameApp.I.Toast(Custom.Data.use3D ? "已开启实时 3D" : "已切换经典 2D 立绘"); }
                    OpenModelPanel(isSui);
                });
            UIUtil.Place((RectTransform)toggle.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -448), new Vector2(330, 62));

            var builtin = UIUtil.Label(box,
                "内置模型：" + (isSui ? "新月冰冰 PMX（骨骼 298 / 44,333 顶点）" : "泠鸢 PMX（骨骼 388 / 42,791 顶点）") +
                "\n实时动作：呼吸、发梢、裙摆、头部与手臂情绪姿态；切换选项/情绪会平滑过渡。",
                19, new Color(1, 1, 1, 0.45f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)builtin.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(460, -454), new Vector2(720, 76));

            var back = UIUtil.Btn(box, "返回角色自定义", new Vector2(260, 54), new Color(0.22f, 0.24f, 0.32f), Color.white, 21,
                () => OpenCustomize(isSui ? 0 : 1));
            UIUtil.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(260, 54));
        }

        private static void BuildCustomColumn(RectTransform box, bool isSui)
        {
            var head = UIUtil.Label(box, "女主角 " + (isSui ? "A" : "B") + " · 剧本代号「" + (isSui ? "sui" : "shio") + "」",
                26, new Color(0.95f, 0.82f, 0.62f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)head.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -196), new Vector2(700, 34));

            var nameLabel = UIUtil.Label(box, "名字", 24, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)nameLabel.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -242), new Vector2(100, 40));

            var input = UIUtil.Input(box, isSui ? Custom.Data.nameSui : Custom.Data.nameShio, 26,
                new Vector2(520, 56), v =>
                {
                    if (isSui) Custom.Data.nameSui = string.IsNullOrEmpty(v) ? "小穗" : v;
                    else Custom.Data.nameShio = string.IsNullOrEmpty(v) ? "小汐" : v;
                    Custom.Save();
                    RefreshCustomization();
                });
            UIUtil.Place((RectTransform)input.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(180, -242), new Vector2(520, 56));

            var pick = UIUtil.Label(box, "立绘（9 种可选 · 带「换用」的是另一位角色的立绘）", 20,
                new Color(1, 1, 1, 0.62f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)pick.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(80, -290), new Vector2(1000, 28));

            string current = isSui ? Custom.Data.spriteSui : Custom.Data.spriteShio;
            var ids = new List<string> { isSui ? "sui" : "shio" };
            ids.AddRange(Custom.PortraitIds);
            var names = new List<string> { "默认（随剧情表情）" };
            names.AddRange(Custom.PortraitNames);

            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                float x = (i % 3 - 1) * 380f;
                float y = -404f - (i / 3) * 172f;
                var cell = UIUtil.Rect(box, "portrait" + i);
                UIUtil.Place(cell, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(360, 164));

                var img = cell.gameObject.AddComponent<Image>();
                bool selected = current == id;
                img.sprite = UIUtil.Round(48, 12, selected ? new Color(0.55f, 0.36f, 0.45f, 0.95f) : new Color(0.13f, 0.14f, 0.19f, 0.9f));
                img.type = Image.Type.Sliced;
                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    if (isSui) Custom.Data.spriteSui = id;
                    else Custom.Data.spriteShio = id;
                    Custom.Save();
                    RefreshCustomization();
                    Close();
                    OpenCustomize();
                });

                if (i > 0)
                {
                    var sp = LoadSprite("Char", id);
                    if (sp != null)
                    {
                        var pv = UIUtil.Img(cell, sp, Color.white, "preview");
                        var prt = (RectTransform)pv.transform;
                        prt.anchorMin = new Vector2(0.5f, 1f);
                        prt.anchorMax = new Vector2(0.5f, 1f);
                        prt.pivot = new Vector2(0.5f, 1f);
                        prt.anchoredPosition = new Vector2(0, -6);
                        float ratio = sp.rect.width / sp.rect.height;
                        prt.sizeDelta = new Vector2(106 * ratio, 106);
                        pv.preserveAspect = true;
                    }
                }
                else
                {
                    var star = UIUtil.Label(cell, "★", 42, new Color(0.95f, 0.8f, 0.5f), TextAnchor.MiddleCenter);
                    UIUtil.Place((RectTransform)star.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(100, 56));
                }

                string label = names[i];
                if (i > 0 && !id.StartsWith(isSui ? "sui" : "shio", StringComparison.Ordinal))
                    label = "换用 · " + label;
                var lb = UIUtil.Label(cell, label, 18, selected ? new Color(1f, 0.9f, 0.8f) : new Color(1, 1, 1, 0.62f), TextAnchor.LowerCenter);
                UIUtil.Place((RectTransform)lb.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(348, 24));
            }
        }

        // ---------------- 自定义表情立绘 ----------------

        public static void OpenCustomPortraits(bool isSui)
        {
            string who = isSui ? "sui" : "shio";
            var box = OpenPanel("自定义表情立绘 · " + Custom.NameOf(who), 1500, 900);
            _moodPanelWho = who;
            _actionPanelRoute = -1;

            var tip = UIUtil.Label(box,
                "为 8 种心情上传 PNG / JPG / WEBP。剧情出现对应情绪时会自动切换；未上传的心情继续使用内置立绘。",
                20, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)tip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -108), new Vector2(1340, 32));

            var grid = UIUtil.Rect(box, "moodGrid");
            UIUtil.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(1300, 548));
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(310, 260);
            glg.spacing = new Vector2(16, 14);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;

            for (int i = 0; i < Custom.MoodCount; i++)
            {
                int mood = i;
                var cell = UIUtil.Rect(grid, "mood" + mood);
                var bg = cell.gameObject.AddComponent<Image>();
                bg.sprite = UIUtil.Round(48, 14, new Color(0.13f, 0.14f, 0.19f, 0.92f));
                bg.type = Image.Type.Sliced;

                bool has = Custom.HasCustomMood(who, mood);
                var title = UIUtil.Label(cell, (mood + 1).ToString("00") + " · " + Custom.MoodNameAt(mood), 21,
                    new Color(1f, 0.92f, 0.82f), TextAnchor.MiddleLeft);
                UIUtil.Place((RectTransform)title.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(210, 28));

                var status = UIUtil.Label(cell, has ? "已上传" : "内置", 17,
                    has ? new Color(0.78f, 0.9f, 0.72f) : new Color(1, 1, 1, 0.38f), TextAnchor.MiddleRight);
                UIUtil.Place((RectTransform)status.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -8), new Vector2(100, 28));

                Sprite preview = null;
                if (has) preview = CustomPortraits.Load(Custom.CustomSpriteId(who, mood));
                if (preview == null) preview = BuiltinMoodSprite(who, mood);
                if (preview != null)
                {
                    var pv = UIUtil.Img(cell, preview, new Color(1, 1, 1, has ? 1f : 0.55f), "preview");
                    var prt = (RectTransform)pv.transform;
                    prt.anchorMin = new Vector2(0.5f, 1f);
                    prt.anchorMax = new Vector2(0.5f, 1f);
                    prt.pivot = new Vector2(0.5f, 1f);
                    prt.anchoredPosition = new Vector2(0, -38);
                    float ratio = preview.rect.width / preview.rect.height;
                    prt.sizeDelta = new Vector2(148 * ratio, 148);
                    pv.preserveAspect = true;
                }

                var up = UIUtil.Btn(cell, has ? "替换" : "上传", new Vector2(116, 36),
                    new Color(0.44f, 0.28f, 0.38f, 0.95f), Color.white, 19, () => PortraitUploader.Pick(who, mood));
                UIUtil.Place((RectTransform)up.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 8), new Vector2(116, 36));

                if (has)
                {
                    var clear = UIUtil.Btn(cell, "清除", new Vector2(86, 36),
                        new Color(0.22f, 0.22f, 0.27f, 0.95f), new Color(1, 1, 1, 0.7f), 18,
                        () => { Custom.ClearMood(who, mood); OpenCustomPortraits(who == "sui"); });
                    UIUtil.Place((RectTransform)clear.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 8), new Vector2(86, 36));
                }
            }

            var back = UIUtil.Btn(box, "返回角色自定义", new Vector2(260, 54), new Color(0.20f, 0.22f, 0.30f), Color.white, 22,
                () => { Close(); OpenCustomize(); });
            UIUtil.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(260, 54));

            var note = UIUtil.Label(box, "图片会自动压缩到最长边 1600 像素，并保存在本机游戏目录。", 18,
                new Color(1, 1, 1, 0.42f), TextAnchor.LowerRight);
            UIUtil.Place((RectTransform)note.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 32), new Vector2(850, 26));
        }

        // ---------------- 按故事线独立的剧情动作 ----------------

        public static void OpenActionPortraits(int route = -1)
        {
            if (route < 0 || route >= Custom.RouteCount) route = GameApp.I.RouteIndex;
            // 隐藏开关关闭时，连“隐藏故事”这个页签也不显示，避免从标题的自定义面板泄露入口。
            if (route == Custom.RouteHidden && (GameApp.I.Set == null || !GameApp.I.Set.yandereEnabled))
                route = Custom.RouteOriginal;

            var box = OpenPanel("剧情动作立绘 · 按故事线独立", 1400, 840);
            _moodPanelWho = "";
            _actionPanelRoute = route;

            var tip = UIUtil.Label(box,
                "每个故事线的“动作 / 侧身”立绘单独保存、互不覆盖。进入某条线后再上传，只会改变该线的动作。",
                20, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)tip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -108), new Vector2(1260, 32));

            float tabX = 58;
            float tabY = -154;
            for (int i = 0; i < Custom.RouteCount; i++)
            {
                if (i == Custom.RouteHidden && (GameApp.I.Set == null || !GameApp.I.Set.yandereEnabled)) continue;
                int r = i;
                bool selected = route == r;
                string label = Custom.RouteNameAt(r) + "动作";
                var tab = UIUtil.Btn(box, label, new Vector2(210, 48),
                    selected ? new Color(0.50f, 0.30f, 0.40f, 0.98f) : new Color(0.14f, 0.16f, 0.22f, 0.8f),
                    selected ? Color.white : new Color(1, 1, 1, 0.62f), 20, () => OpenActionPortraits(r));
                UIUtil.Place((RectTransform)tab.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(tabX, tabY), new Vector2(210, 48));
                tabX += 224;
            }

            BuildActionCard(box, -350, "sui", route, "女主角 A · " + Custom.NameOf("sui"));
            BuildActionCard(box, 350, "shio", route, "女主角 B · " + Custom.NameOf("shio"));

            var back = UIUtil.Btn(box, "返回角色自定义", new Vector2(260, 54), new Color(0.20f, 0.22f, 0.30f), Color.white, 22,
                () => { Close(); OpenCustomize(); });
            UIUtil.Place((RectTransform)back.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(260, 54));

            var note = UIUtil.Label(box, "支持 PNG / JPG / WEBP；Android 会自动压缩并保存为本地纹理。", 18,
                new Color(1, 1, 1, 0.42f), TextAnchor.LowerRight);
            UIUtil.Place((RectTransform)note.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 32), new Vector2(820, 26));
        }

        private static void BuildActionCard(RectTransform box, float x, string who, int route, string title)
        {
            var card = UIUtil.Rect(box, "action_" + who);
            UIUtil.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -54), new Vector2(600, 470));

            var bg = card.gameObject.AddComponent<Image>();
            bg.sprite = UIUtil.Round(48, 18, new Color(0.12f, 0.13f, 0.18f, 0.92f));
            bg.type = Image.Type.Sliced;

            var head = UIUtil.Label(card, title, 24, new Color(0.95f, 0.82f, 0.62f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)head.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(360, 34));

            bool has = Custom.HasCustomAction(who, route);
            var status = UIUtil.Label(card, has ? "已上传 · 仅本线生效" : "未上传 · 使用内置动作", 18,
                has ? new Color(0.78f, 0.9f, 0.72f) : new Color(1, 1, 1, 0.4f), TextAnchor.MiddleRight);
            UIUtil.Place((RectTransform)status.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -14), new Vector2(240, 34));

            Sprite preview = null;
            if (has) preview = CustomPortraits.Load(Custom.ActionSpriteId(who, route));
            if (preview == null) preview = BuiltinMoodSprite(who, Custom.MoodPose);
            if (preview != null)
            {
                var pv = UIUtil.Img(card, preview, new Color(1, 1, 1, has ? 1f : 0.62f), "preview");
                var prt = (RectTransform)pv.transform;
                prt.anchorMin = new Vector2(0.5f, 1f);
                prt.anchorMax = new Vector2(0.5f, 1f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.anchoredPosition = new Vector2(0, -58);
                float ratio = preview.rect.width / preview.rect.height;
                float h = 280f;
                prt.sizeDelta = new Vector2(h * ratio, h);
                pv.preserveAspect = true;
            }

            string actionLabel = Custom.RouteNameAt(route) + " · 动作 / 侧身";
            var note = UIUtil.Label(card, actionLabel, 17, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
            UIUtil.Place((RectTransform)note.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 72), new Vector2(420, 26));

            var up = UIUtil.Btn(card, has ? "替换动作" : "上传动作", new Vector2(150, 44),
                new Color(0.44f, 0.28f, 0.38f, 0.95f), Color.white, 20, () => PortraitUploader.PickAction(who, route));
            UIUtil.Place((RectTransform)up.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 20), new Vector2(150, 44));

            if (has)
            {
                var clear = UIUtil.Btn(card, "清除本线动作", new Vector2(160, 44),
                    new Color(0.22f, 0.22f, 0.27f, 0.95f), new Color(1, 1, 1, 0.7f), 18,
                    () => { Custom.ClearAction(who, route); OpenActionPortraits(route); });
                UIUtil.Place((RectTransform)clear.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 20), new Vector2(160, 44));
            }
        }

        /// <summary>文件导入完成后刷新当前表情面板或剧情动作面板；Android 回调与 Windows 对话框共用。</summary>
        public static void OnPortraitUploaded(string who)
        {
            if (_actionPanelRoute >= 0)
            {
                OpenActionPortraits(_actionPanelRoute);
                return;
            }
            if (_moodPanelWho != who) return;
            OpenCustomPortraits(who == "sui");
        }

        private static Sprite BuiltinMoodSprite(string who, int mood)
        {
            string id;
            if (mood == Custom.MoodSad || mood == Custom.MoodAngry) id = who + "_normal";
            else if (mood == Custom.MoodPose) id = who + "_side";
            else id = who + "_" + Custom.MoodIdAt(mood);
            var sprite = LoadSprite("Char", id);
            if (sprite == null && id != who + "_normal") sprite = LoadSprite("Char", who + "_normal");
            if (sprite == null && id != who + "_side") sprite = LoadSprite("Char", who + "_side");
            return sprite;
        }

        private static void RefreshCustomization()
        {
            if (GameApp.I.Game != null) GameApp.I.Game.ApplyCustomization();
        }

        // ---------------- 结局记录 ----------------

        public static void OpenArchive()
        {
            var box = OpenPanel("结局记录", 1500, 900);
            var list = SaveSystem.LoadArchives();
            int n = list.items != null ? list.items.Count : 0;

            var counter = UIUtil.Label(box, "共 " + n + " 次通关（最多保留 30 条）", 22, new Color(0.95f, 0.8f, 0.55f), TextAnchor.MiddleRight);
            UIUtil.Place((RectTransform)counter.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-210, -40), new Vector2(420, 36));

            var grid = UIUtil.Rect(box, "grid");
            UIUtil.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(1380, 720));
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(670, 168);
            glg.spacing = new Vector2(18, 12);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;

            if (n == 0)
            {
                var empty = UIUtil.Label(box, "还没有通关记录。去和她们相遇吧。", 30, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter);
                UIUtil.Place((RectTransform)empty.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 60));
            }
            else
            {
                int show = Mathf.Min(8, n);
                for (int i = 0; i < show; i++)
                {
                    var e = list.items[i];
                    var cell = UIUtil.Rect(grid, "a" + i);
                    var img = cell.gameObject.AddComponent<Image>();
                    img.sprite = UIUtil.Round(64, 16, new Color(0.15f, 0.14f, 0.19f, 0.95f));
                    img.type = Image.Type.Sliced;

                    var t = UIUtil.Label(cell, e.endingTitle, 25, new Color(1f, 0.94f, 0.86f), TextAnchor.UpperLeft);
                    UIUtil.Place((RectTransform)t.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -16), new Vector2(620, 34));

                    string sub = (e.chapterTitle ?? e.chapterId) + " · " + e.time;
                    var s2 = UIUtil.Label(cell, sub, 18, new Color(1, 1, 1, 0.45f), TextAnchor.UpperLeft);
                    UIUtil.Place((RectTransform)s2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -54), new Vector2(620, 26));

                    string aff = "好感度  " + Custom.Text("小穗") + " " + e.affSui + "  ·  " + Custom.Text("小汐") + " " + e.affShio + "  ·  " + FormatTime(e.played);
                    var s3 = UIUtil.Label(cell, aff, 18, new Color(0.95f, 0.78f, 0.6f, 0.8f), TextAnchor.UpperLeft);
                    UIUtil.Place((RectTransform)s3.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -86), new Vector2(620, 26));

                    var pv = UIUtil.Label(cell, Trim(e.preview, 62), 17, new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft);
                    UIUtil.Place((RectTransform)pv.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -116), new Vector2(630, 40));
                }
            }

            var clear = UIUtil.Btn(box, "清空记录", new Vector2(180, 52), new Color(0.28f, 0.18f, 0.22f), Color.white, 22, () =>
            {
                SaveSystem.ClearArchives();
                Close();
                OpenArchive();
            });
            UIUtil.Place((RectTransform)clear.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 28), new Vector2(180, 52));
        }

        private static string FormatTime(float sec)
        {
            if (sec < 60) return Mathf.RoundToInt(sec) + " 秒";
            int m = Mathf.RoundToInt(sec / 60f);
            if (m < 60) return m + " 分钟";
            return (m / 60) + " 小时 " + (m % 60) + " 分";
        }

        // ---------------- 图鉴 ----------------

        public static void OpenGallery()
        {
            var box = OpenPanel("结局图鉴", 1500, 900);
            var list = Endings.All();
            var global = GameApp.I.Global;
            int unlocked = 0;
            int visibleTotal = 0;
            foreach (var e in list)
            {
                bool got = global.endings.Contains(e.id);
                if (e.secret && !got) continue;
                visibleTotal++;
                if (got) unlocked++;
            }

            var counter = UIUtil.Label(box, "已解锁 " + unlocked + " / " + visibleTotal + "  ·  DLC 普通结局 " + Endings.DlcNormalCount(global) + " / 6", 24, new Color(0.95f, 0.8f, 0.55f), TextAnchor.MiddleRight);
            UIUtil.Place((RectTransform)counter.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-210, -40), new Vector2(700, 40));

            var grid = UIUtil.Rect(box, "grid");
            UIUtil.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(1380, 740));
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(446, 108);
            glg.spacing = new Vector2(14, 10);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;

            foreach (var e in list)
            {
                bool got = global.endings.Contains(e.id);
                if (e.secret && !got) continue;
                bool lockedHidden = e.hidden && !got;
                var cell = UIUtil.Rect(grid, e.id);
                var img = cell.gameObject.AddComponent<Image>();
                img.sprite = UIUtil.Round(64, 18, got ? new Color(0.16f, 0.15f, 0.20f, 0.96f) : new Color(0.09f, 0.09f, 0.12f, 0.8f));
                img.type = Image.Type.Sliced;
                var t = UIUtil.Label(cell, got ? e.title : (lockedHidden ? "？？？ · 隐藏结局" : "？？？"), 22, got ? new Color(1f, 0.94f, 0.86f) : new Color(1, 1, 1, 0.35f), TextAnchor.UpperLeft);
                UIUtil.Place((RectTransform)t.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(414, 30));
                string desc = got ? e.desc : (lockedHidden ? "完成 5 个 DLC 普通结局后解锁。" : "尚未抵达的结局。");
                var d = UIUtil.Label(cell, Trim(desc, 54), 16, new Color(1, 1, 1, got ? 0.6f : 0.3f), TextAnchor.UpperLeft);
                UIUtil.Place((RectTransform)d.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -46), new Vector2(414, 48));
                if (got && !string.IsNullOrEmpty(e.after))
                {
                    var tag = UIUtil.Label(cell, "含后日谈", 15, new Color(0.95f, 0.8f, 0.5f, 0.9f), TextAnchor.LowerRight);
                    UIUtil.Place((RectTransform)tag.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 6), new Vector2(140, 22));
                }
            }
        }
        // ---------------- AI 设置（V5：移植《教妹妹写作业》原作的在线 AI / 本地导师设置） ----------------

        public static void OpenAiSettings()
        {
            var box = OpenPanel("AI 设置 · 作业辅导", 1220, 860);
            var cfg = MiniGames.LoadTutorSettings();
            float y = -130f;
            var tip = UIUtil.Label(box, "在线 AI 使用 OpenAI 兼容的 /chat/completions 接口（DeepSeek / OpenAI / 硅基流动等）；留空 Key 或关闭开关时使用内置本地导师 AI，逐句反馈照常生成。", 20, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)tip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -104), new Vector2(1100, 40));

            var l1 = UIUtil.Label(box, "接口地址 endpoint", 22, new Color(0.95f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)l1.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y), new Vector2(220, 48));
            var in1 = UIUtil.Input(box, cfg.endpoint ?? "", 22, new Vector2(880, 48), v => { cfg.endpoint = v; });
            in1.characterLimit = 240;
            UIUtil.Place((RectTransform)in1.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(280, y - 2), new Vector2(880, 48));
            y -= 64;

            var l2 = UIUtil.Label(box, "API Key", 22, new Color(0.95f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)l2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y), new Vector2(220, 48));
            var in2 = UIUtil.Input(box, cfg.apiKey ?? "", 22, new Vector2(880, 48), v => { cfg.apiKey = v; });
            in2.characterLimit = 240;
            UIUtil.Place((RectTransform)in2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(280, y - 2), new Vector2(880, 48));
            y -= 64;

            var l3 = UIUtil.Label(box, "模型 model", 22, new Color(0.95f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)l3.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y), new Vector2(220, 48));
            var in3 = UIUtil.Input(box, cfg.model ?? "", 22, new Vector2(880, 48), v => { cfg.model = v; });
            in3.characterLimit = 120;
            UIUtil.Place((RectTransform)in3.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(280, y - 2), new Vector2(880, 48));
            y -= 74;

            var p1 = UIUtil.Btn(box, "预设：DeepSeek", new Vector2(230, 50), new Color(0.24f, 0.34f, 0.44f), Color.white, 21, () =>
            {
                cfg.endpoint = "https://api.deepseek.com/v1/chat/completions"; cfg.model = "deepseek-chat"; MiniGames.SaveTutorSettings(cfg); Close(); OpenAiSettings();
            });
            UIUtil.Place((RectTransform)p1.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y), new Vector2(230, 50));
            var p2 = UIUtil.Btn(box, "预设：OpenAI", new Vector2(210, 50), new Color(0.24f, 0.34f, 0.44f), Color.white, 21, () =>
            {
                cfg.endpoint = "https://api.openai.com/v1/chat/completions"; cfg.model = "gpt-4o-mini"; MiniGames.SaveTutorSettings(cfg); Close(); OpenAiSettings();
            });
            UIUtil.Place((RectTransform)p2.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, y), new Vector2(210, 50));
            var p3 = UIUtil.Btn(box, "预设：硅基流动", new Vector2(230, 50), new Color(0.24f, 0.34f, 0.44f), Color.white, 21, () =>
            {
                cfg.endpoint = "https://api.siliconflow.cn/v1/chat/completions"; cfg.model = "Qwen/Qwen2.5-7B-Instruct"; MiniGames.SaveTutorSettings(cfg); Close(); OpenAiSettings();
            });
            UIUtil.Place((RectTransform)p3.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(524, y), new Vector2(230, 50));
            y -= 70;

            var onBtn = UIUtil.Btn(box, cfg.onlineEnabled ? "在线 AI：开" : "在线 AI：关", new Vector2(260, 56), cfg.onlineEnabled ? new Color(0.34f, 0.50f, 0.42f) : new Color(0.20f, 0.22f, 0.30f), Color.white, 23, () =>
            {
                cfg.onlineEnabled = !cfg.onlineEnabled; MiniGames.SaveTutorSettings(cfg); Close(); OpenAiSettings();
            });
            UIUtil.Place((RectTransform)onBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y), new Vector2(260, 56));

            var svBtn = UIUtil.Btn(box, "保存并返回", new Vector2(220, 56), new Color(0.86f, 0.42f, 0.52f), Color.white, 24, () =>
            {
                cfg.endpoint = (cfg.endpoint ?? "").Trim(); cfg.apiKey = (cfg.apiKey ?? "").Trim(); cfg.model = (cfg.model ?? "").Trim();
                MiniGames.SaveTutorSettings(cfg);
                GameApp.I.Toast("AI 设置已保存");
                Close(); OpenSettings();
            });
            UIUtil.Place((RectTransform)svBtn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(336, y), new Vector2(220, 56));

            string note = "当前状态：" + (cfg.onlineEnabled && !string.IsNullOrEmpty(cfg.apiKey) ? "在线 AI 已配置（" + cfg.model + "）；请求失败会自动回退到本地导师 AI。" : "未配置在线 Key —— 使用内置本地导师 AI（LocalTutorAI），完全离线可用。") +
                          "\n语音识别：Windows 随包 StreamingAssets/Tools/SpeechBridge.exe；网页版使用浏览器 Web Speech API（需允许麦克风，建议 Edge/Chrome）。语音朗读沿用游戏内 edge-tts / 系统语音。";
            var noteL = UIUtil.Label(box, note, 20, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
            UIUtil.Place((RectTransform)noteL.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, y - 84), new Vector2(1100, 90));
        }

    }
}
