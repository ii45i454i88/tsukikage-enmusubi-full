using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>游戏主画面：背景、立绘、对话、选项、好感度、结局。</summary>
    public class GameScreen
    {
        public bool Running;
        public bool UiHidden;
        public bool OverlayActive;

        public string CurrentBody { get { return _bodyText != null ? _bodyText.text : ""; } }
        public string CurrentName { get { return _nameText != null ? _nameText.text : ""; } }
        public string CurrentPreview = "";
        public string CurrentBg { get { return _bgId; } }
        public string CurrentBgm { get { return AudioManager.I != null ? AudioManager.I.CurrentId : ""; } }
        public string CurrentCharLId { get { return _charLId; } }
        public string CurrentCharCId { get { return _charCId; } }
        public string CurrentCharRId { get { return _charRId; } }
        public float CurrentCharLX { get { return ((RectTransform)_charL.transform).anchorMin.x; } }
        public float CurrentCharCX { get { return ((RectTransform)_charC.transform).anchorMin.x; } }
        public float CurrentCharRX { get { return ((RectTransform)_charR.transform).anchorMin.x; } }
        public bool ChoiceVisible { get { return _choiceRoot != null && _choiceRoot.gameObject.activeSelf; } }
        public bool EndingVisible { get { return _endingRoot != null; } }
        public int PlaybackSpeed { get { return _speed; } }
        public bool SkipSceneActive { get { return _skipScene; } }

        private RectTransform _root;
        private Image _bgA;
        private Image _bgB;
        private bool _bgUseA = true;
        private string _bgId = "";
        private Image _charL, _charC, _charR;
        private string _charLId = "", _charCId = "", _charRId = "";
        private RawImage _stageImage;
        private CharacterStage3D _stage3D;
        private string _lastWho = "", _lastPos = "c", _lastEmo = "normal";
        private string _lastSpeaker = "", _lastText = "";
        private Image _cgImage;
        private Image _dialogBg;
        private RectTransform _dialogInner;
        private float _dialogBoxW;
        private Image _nameBg;
        private Text _nameText;
        private Text _bodyText;
        private Image _nextArrow;
        private RectTransform _choiceRoot;
        private CanvasGroup _uiGroup;
        private RectTransform _affRoot;
        private Text _affSuiText, _affShioText;
        private Text _affNameSui, _affNameShio;
        private Image _affSuiFill, _affShioFill;
        private RectTransform _chapterCard;
        private Text _chapterCardText;
        private Text _autoLabel;
        private GameObject _darkVeil;

        private bool _clickPending;
        private bool _auto;
        private float _autoTimer;
        private Coroutine _runner;
        private bool _advanceSuppressed;
        private GameObject _endingRoot;
        private int _speed = 1;
        private bool _skipScene;
        private Text _speedLabel;
        private Text _skipSceneLabel;

        private Settings Set => GameApp.I.Set;
        private GameState St => GameApp.I.State;
        private StoryLib Lib => GameApp.I.Lib;

        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public GameScreen(RectTransform parent)
        {
            _root = UIUtil.Rect(parent, "GameScreen");
            UIUtil.Stretch(_root);
            BuildUI();
        }

        public void Destroy()
        {
            Running = false;
            VoicePlayer.Stop();
            if (_runner != null) GameApp.I.StopCoroutine(_runner);
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        public void Stop()
        {
            Running = false;
            VoicePlayer.Stop();
            if (_runner != null) GameApp.I.StopCoroutine(_runner);
            _root.gameObject.SetActive(false);
        }

        /// <summary>
        /// 窗口/画布尺寸变化后，按当前虚拟宽度重新计算对话框正文框的宽度。
        /// 原先 boxW 只在 BuildUI 时算一次，网页版里拖动窗口或切换分辨率后对话框不会跟着变宽变窄。
        /// </summary>
        public void RefreshDialogLayout()
        {
            if (_dialogInner == null || GameApp.I == null || GameApp.I.Canvas == null) return;
            float uiScale = GameApp.I.Canvas.scaleFactor;
            if (uiScale <= 0.001f) return;
            float virtualW = Screen.width / uiScale;
            float boxW = Mathf.Clamp(virtualW * 0.86f, 900f, 1800f);
            if (Mathf.Abs(boxW - _dialogBoxW) < 2f) return;
            _dialogBoxW = boxW;
            _dialogInner.sizeDelta = new Vector2(boxW, 260f);
            Debug.Log("[UI] dialog inner re-layout screen=" + Screen.width + "x" + Screen.height + " scale=" + uiScale + " boxW=" + boxW);
        }

        private Sprite LoadSprite(string folder, string id)
        {
            if (folder == "Char" && CustomPortraits.IsCustomId(id))
                return CustomPortraits.Load(id);
            string key = folder + "/" + id;
            if (_spriteCache.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>(folder + "/" + id);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = s;
            return s;
        }

        private void BuildUI()
        {
            _root.gameObject.SetActive(true);

            // 背景双层
            _bgA = UIUtil.Img(_root, null, Color.white, "bgA");
            UIUtil.Stretch((RectTransform)_bgA.transform);
            // 背景独立 Canvas：-10，位于 3D 舞台(5)和主 UI(10)之下。
            var bgCanvasA = _bgA.gameObject.AddComponent<Canvas>();
            bgCanvasA.overrideSorting = true;
            bgCanvasA.sortingOrder = -10;
            _bgB = UIUtil.Img(_root, null, new Color(1, 1, 1, 0), "bgB");
            UIUtil.Stretch((RectTransform)_bgB.transform);
            var bgCanvasB = _bgB.gameObject.AddComponent<Canvas>();
            bgCanvasB.overrideSorting = true;
            bgCanvasB.sortingOrder = -9;

            // CG 层
            _cgImage = UIUtil.Img(_root, null, new Color(1, 1, 1, 0), "cg");
            UIUtil.Stretch((RectTransform)_cgImage.transform);
            _cgImage.preserveAspect = true;

            // V4.1.1.1：3D 角色舞台（渲染到透明 RenderTexture，叠在背景/CG 上、对话框下）
            var stageRect = UIUtil.Rect(_root, "stage3d");
            UIUtil.Stretch(stageRect);
            _stageImage = stageRect.gameObject.AddComponent<RawImage>();
            _stageImage.raycastTarget = false;
            _stageImage.color = Color.white;
            _stage3D = stageRect.gameObject.AddComponent<CharacterStage3D>();
            _stage3D.Initialize(_stageImage);

            // 立绘
            _charL = MakeChar("charL", new Vector2(0.26f, 0.02f));
            _charC = MakeChar("charC", new Vector2(0.50f, 0.02f));
            _charR = MakeChar("charR", new Vector2(0.74f, 0.02f));

            // 点击层
            var click = UIUtil.Rect(_root, "clickLayer");
            UIUtil.Stretch(click);
            var cimg = click.gameObject.AddComponent<Image>();
            cimg.color = new Color(0, 0, 0, 0);
            cimg.raycastTarget = true;
            var cbtn = click.gameObject.AddComponent<Button>();
            cbtn.transition = Selectable.Transition.None;
            cbtn.onClick.AddListener(OnAdvance);

            // 对话框：全屏底部渐变层
            _dialogBg = UIUtil.Img(_root, UIUtil.Gradient(new Color(0.02f, 0.02f, 0.05f, 0f), new Color(0.02f, 0.02f, 0.05f, 0.96f), 256), Color.white, "dialog");
            UIUtil.Stretch((RectTransform)_dialogBg.transform);
            _dialogBg.raycastTarget = false;
            var dlg = (RectTransform)_dialogBg.transform;

            var inner = UIUtil.Rect(dlg, "inner");
            _dialogInner = inner;
            // 不能依赖 _root.rect.width：首次进入时 Canvas 布局尚未刷新，超宽屏会拿到 0，
            // 导致对话框贴到屏幕最左边。这里用屏幕宽度 / Canvas 缩放换算虚拟宽度。
            float uiScale = (GameApp.I != null && GameApp.I.Canvas != null) ? GameApp.I.Canvas.scaleFactor : 1f;
            float virtualW = Screen.width / Mathf.Max(0.01f, uiScale);
            float boxW = Mathf.Clamp(virtualW * 0.86f, 900f, 1800f);
            _dialogBoxW = boxW;
            UIUtil.Place(inner, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(boxW, 260));
            Debug.Log("[UI] dialog inner screen=" + Screen.width + "x" + Screen.height + " scale=" + uiScale
                + " boxW=" + boxW + " inner=" + inner.rect + " pos=" + inner.anchoredPosition);

            _nameBg = UIUtil.Img(inner, UIUtil.Solid(new Color(0.86f, 0.42f, 0.52f, 1f)), Color.white, "namebg");
            UIUtil.Place((RectTransform)_nameBg.transform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(0, 4), new Vector2(240, 56));
            _nameText = UIUtil.Label((RectTransform)_nameBg.transform, "", 28, Color.white, TextAnchor.MiddleCenter);
            UIUtil.Stretch((RectTransform)_nameText.transform, 10, 2, 10, 2);

            _bodyText = UIUtil.Label(inner, "", 33, new Color(0.98f, 0.97f, 0.95f), TextAnchor.UpperLeft);
            // Ver 3.1.0：字幕整体下移 25%（260 × 25% = 65），保持文本区域高度不变。
            UIUtil.Stretch((RectTransform)_bodyText.transform, 0, -65, 0, 65);
            _bodyText.lineSpacing = 1.42f;

            _nextArrow = UIUtil.Img(inner, UIUtil.Heart(new Color(1f, 0.72f, 0.8f, 1f)), Color.white, "next");
            UIUtil.Place((RectTransform)_nextArrow.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 6), new Vector2(22, 22));

            // 选项层
            _choiceRoot = UIUtil.Rect(_root, "choices");
            UIUtil.Place(_choiceRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 720));
            var cvlg = _choiceRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.spacing = 14;
            cvlg.childAlignment = TextAnchor.MiddleCenter;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = false;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            _choiceRoot.gameObject.SetActive(false);

            // 好感度
            BuildAffection();

            // 对话框置于最上层，避免被背景/立绘遮挡
            ((RectTransform)_dialogBg.transform).SetAsLastSibling();

            // 顶部菜单
            BuildTopMenu();

            // 章节卡
            BuildChapterCard();

            // 黑幕
            var veil = UIUtil.Img(_root, UIUtil.Solid(Color.black), Color.black, "veil");
            UIUtil.Stretch((RectTransform)veil.transform);
            _darkVeil = veil.gameObject;
            _darkVeil.SetActive(false);
        }

        private Image MakeChar(string name, Vector2 anchor)
        {
            var img = UIUtil.Img(_root, null, new Color(1, 1, 1, 0), name);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(560, 840);
            rt.anchoredPosition = Vector2.zero;
            img.preserveAspect = true;
            return img;
        }

        private void BuildAffection()
        {
            _affRoot = UIUtil.Rect(_root, "affection");
            UIUtil.Place(_affRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -52), new Vector2(560, 116));

            _affSuiText = MakeAffRow(_affRoot, Custom.NameOf("sui"), new Color(0.95f, 0.62f, 0.68f), 0, out _affSuiFill, out _affNameSui);
            _affShioText = MakeAffRow(_affRoot, Custom.NameOf("shio"), new Color(0.98f, 0.74f, 0.25f), 1, out _affShioFill, out _affNameShio);
        }

        private Text MakeAffRow(RectTransform parent, string name, Color color, int idx, out Image fill, out Text nameLabel)
        {
            var row = UIUtil.Rect(parent, "row" + idx);
            UIUtil.Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -idx * 56), new Vector2(560, 48));

            var heart = UIUtil.Img(row, UIUtil.Heart(color), Color.white, "icon");
            UIUtil.Place((RectTransform)heart.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2(30, 30));

            var label = UIUtil.Label(row, name, 24, color, TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)label.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(38, 0), new Vector2(110, 32));
            nameLabel = label;

            var barBg = UIUtil.Img(row, UIUtil.Round(32, 12, new Color(0f, 0f, 0f, 0.45f)), Color.white, "barbg");
            UIUtil.Place((RectTransform)barBg.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(128, 0), new Vector2(280, 18));

            fill = UIUtil.Img((RectTransform)barBg.transform, UIUtil.Round(32, 12, color), Color.white, "fill");
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(0, 1);
            frt.pivot = new Vector2(0, 0.5f);
            frt.anchoredPosition = Vector2.zero;
            frt.sizeDelta = new Vector2(0, 0);

            var val = UIUtil.Label(row, "0", 24, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleLeft);
            UIUtil.Place((RectTransform)val.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(420, 0), new Vector2(80, 32));
            return val;
        }

        private void BuildTopMenu()
        {
            var bar = UIUtil.Rect(_root, "topbar");
            // 手动从右往左排 8 个按钮。之前用 HorizontalLayoutGroup + 右 pivot，
            // 布局组会把子项排到父矩形之外；在 1280×720 下只能看见最后两个。
            UIUtil.Place(bar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -52), new Vector2(920, 52));

            MakeTopBtn(bar, 0, "菜单", () => Menus.OpenPause());
            MakeTopBtn(bar, 1, "存档", () => Menus.OpenSaveLoad(true));
            MakeTopBtn(bar, 2, "读档", () => Menus.OpenSaveLoad(false));
            MakeTopBtn(bar, 3, "设置", () => Menus.OpenSettings());
            var autoBtn = MakeTopBtn(bar, 4, "自动", () => { _auto = !_auto; _autoLabel.text = _auto ? "自动●" : "自动"; });
            _autoLabel = autoBtn.GetComponentInChildren<Text>();
            var speedBtn = MakeTopBtn(bar, 5, "倍速1x", CycleSpeed);
            _speedLabel = speedBtn.GetComponentInChildren<Text>();
            var jumpBtn = MakeTopBtn(bar, 6, "跳段", ToggleSkipScene);
            _skipSceneLabel = jumpBtn.GetComponentInChildren<Text>();
            MakeTopBtn(bar, 7, "收起", ToggleUI);
            GameApp.I.StartCoroutine(LogTopbarLayout(bar));
        }

        private IEnumerator LogTopbarLayout(RectTransform bar)
        {
            yield return null;
            yield return null;
            string dump = "[UI] topbar rect=" + bar.rect + " pos=" + bar.anchoredPosition + " children=" + bar.childCount;
            for (int i = 0; i < bar.childCount; i++)
            {
                var c = bar.GetChild(i) as RectTransform;
                dump += "\n  " + i + " " + c.name + " pos=" + c.anchoredPosition + " size=" + c.sizeDelta;
            }
            Debug.Log(dump);
        }

        private void RefreshSpeedLabel()
        {
            if (_speedLabel != null) _speedLabel.text = "倍速" + _speed + "x";
            if (_skipSceneLabel != null) _skipSceneLabel.text = _skipScene ? "跳段●" : "跳段";
        }

        private void CycleSpeed()
        {
            if (ChoiceVisible)
            {
                GameApp.I.Toast("正在做重要选择，暂时不能调整倍速");
                return;
            }
            _speed = _speed == 1 ? 2 : _speed == 2 ? 3 : _speed == 3 ? 5 : 1;
            RefreshSpeedLabel();
            GameApp.I.Toast("播放速度 " + _speed + "x");
        }

        private void ToggleSkipScene()
        {
            if (ChoiceVisible)
            {
                GameApp.I.Toast("重要选择不能跳过");
                return;
            }
            _skipScene = !_skipScene;
            if (_skipScene) _auto = false;
            if (_autoLabel != null) _autoLabel.text = _auto ? "自动●" : "自动";
            RefreshSpeedLabel();
            GameApp.I.Toast(_skipScene ? "跳过本段剧情：遇到重要选择会自动停下" : "已取消跳过本段");
        }

        private Button MakeTopBtn(RectTransform parent, int slot, string text, Action act)
        {
            var b = UIUtil.Btn(parent, text, new Vector2(98, 46), new Color(0.06f, 0.07f, 0.11f, 0.55f), new Color(1, 1, 1, 0.9f), 22, act);
            // slot 0 = 最左（菜单），slot 7 = 最右（隐藏）；父级 pivot 在右上角。
            float x = -8f - (7 - slot) * 106f;
            UIUtil.Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -3), new Vector2(98, 46));
            return b;
        }

        private void ToggleUI()
        {
            var dg = _dialogBg.GetComponent<CanvasGroup>();
            if (dg == null) dg = _dialogBg.gameObject.AddComponent<CanvasGroup>();
            bool visible = dg.alpha > 0.5f;
            dg.alpha = visible ? 0f : 1f;
            _affRoot.gameObject.SetActive(!visible);
            UiHidden = visible;
        }

        private void BuildChapterCard()
        {
            _chapterCard = UIUtil.Rect(_root, "chapterCard");
            UIUtil.Stretch(_chapterCard);
            var bg = _chapterCard.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.04f, 0.94f);
            _chapterCard.gameObject.SetActive(false);
            _chapterCardText = UIUtil.Label(_chapterCard, "", 62, new Color(1f, 0.95f, 0.9f), TextAnchor.MiddleCenter, true);
            UIUtil.Stretch((RectTransform)_chapterCardText.transform, 100, 100, 100, 100);
        }

        // ================= 主流程 =================

        public void Begin(string chapterId, int index, SaveSlot restore = null)
        {
            // 读档/新游戏都可能复用同一个 GameScreen：先停掉旧协程并清掉上一幕的
            // 结局黑屏、选项按钮、章节卡、隐藏 UI 等临时状态，否则读档会被旧遮罩挡住。
            if (_runner != null) { GameApp.I.StopCoroutine(_runner); _runner = null; }
            Menus.Close();
            ResetTransientUI();

            var cvs = _root.GetComponentInParent<Canvas>();
            var drt = (RectTransform)_dialogBg.transform;
            Debug.Log("[UI] dialog active=" + _dialogBg.gameObject.activeSelf
                + " rect=" + drt.rect + " pos=" + drt.anchoredPosition
                + " sprite=" + (_dialogBg.sprite != null)
                + " canvasScale=" + (cvs != null ? cvs.scaleFactor : -1f)
                + " rootRect=" + _root.rect + " screen=" + Screen.width + "x" + Screen.height
                + " sibling=" + drt.GetSiblingIndex() + "/" + drt.parent.childCount
                + " worldPos=" + drt.position + " rootPos=" + _root.anchoredPosition
                + " rootScale=" + _root.localScale + " dlgScale=" + drt.localScale
                + " activeHier=" + _dialogBg.gameObject.activeInHierarchy
                + " bgEnabled=" + _dialogBg.enabled + " cull=" + _dialogBg.canvasRenderer.cull
                + " rootSibling=" + _root.GetSiblingIndex() + "/" + _root.parent.childCount
                + " dgAlpha=" + ((_dialogBg.GetComponent<CanvasGroup>() != null) ? _dialogBg.GetComponent<CanvasGroup>().alpha : -1f));
            _root.gameObject.SetActive(true);
            if (_dialogBg != null)
            {
                var dg = _dialogBg.GetComponent<CanvasGroup>();
                if (dg != null) dg.alpha = 1f;
            }
            Running = true;
            UiHidden = false;
            OverlayActive = false;
            ApplyCustomization();
            ApplyQuality();
            RefreshAffection();
            _speed = 1;
            _skipScene = false;
            if (GameApp.I.Autoplay) { _speed = 5; _auto = true; }
            else { _auto = false; }
            if (_autoLabel != null) _autoLabel.text = _auto ? "自动●" : "自动";
            RefreshSpeedLabel();
            if (restore != null) RestorePresentation(restore);
            _runner = GameApp.I.StartCoroutine(Run(chapterId, index));
        }

        /// <summary>清理上一幕遗留的遮罩、按钮与临时动画，避免读档后仍在放旧结局。</summary>
        private void ResetTransientUI()
        {
            if (_endingRoot != null)
            {
                _endingRoot.SetActive(false);
                UnityEngine.Object.Destroy(_endingRoot);
                _endingRoot = null;
            }
            if (_choiceRoot != null)
            {
                _choiceRoot.gameObject.SetActive(false);
                for (int i = _choiceRoot.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(_choiceRoot.GetChild(i).gameObject);
                var cg = _choiceRoot.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
            }
            if (_chapterCard != null)
            {
                _chapterCard.gameObject.SetActive(false);
                var cg = _chapterCard.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
            }
            if (_darkVeil != null) _darkVeil.SetActive(false);
            if (_uiGroup != null) _uiGroup.alpha = 1f;
            if (_affRoot != null) _affRoot.gameObject.SetActive(true);
            if (_dialogBg != null) _dialogBg.gameObject.SetActive(true);
            if (_bodyText != null) _bodyText.text = "";
            if (_nameText != null) _nameText.text = "";
            if (_nextArrow != null) _nextArrow.gameObject.SetActive(false);

            // 读档可能发生在震屏/闪白中途；已停止的协程不会自己收尾。
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                var child = _root.GetChild(i);
                if (child.name == "flash") UnityEngine.Object.Destroy(child.gameObject);
            }

            _clickPending = false;
            _pendingGoto = null;
            _autoTimer = 0f;
            OverlayActive = false;
            UiHidden = false;
            _root.anchoredPosition = Vector2.zero;
        }

        private bool ChibiOn
        {
            get { return GameApp.I != null && GameApp.I.Set != null && GameApp.I.Set.chibi; }
        }

        /// <summary>V5：应用抗锯齿（3D 舞台 RT 重建）。</summary>
        public void ApplyQuality()
        {
            if (_stage3D != null) _stage3D.SetAntiAlias(GameApp.I != null && GameApp.I.Set != null ? GameApp.I.Set.antiAlias : 4);
        }

        /// <summary>V5：把 emo / 台词映射成 Q 版表情文件名后缀。</summary>
        private static string ChibiMood(string emo, string text)
        {
            string e = (emo ?? "").Trim().ToLowerInvariant();
            switch (e)
            {
                case "smile": case "happy": return "smile";
                case "shy": case "blush": return "shy";
                case "surprise": return "surprise";
                case "sad": case "cry": return "sad";
                case "angry": return "angry";
                case "blink": return "blink";
                case "side": case "action": case "pose": return "action";
            }
            return InferMoodFromText(text);
        }

        private static string InferMoodFromText(string text)
        {
            string t = text ?? "";
            if (t.Length == 0) return "normal";
            if (t.Contains("笨蛋") || t.Contains("哼") || t.Contains("生气") || t.Contains("不许") || t.Contains("过分") || t.Contains("可恶")) return "angry";
            if (t.Contains("呜") || t.Contains("对不起") || t.Contains("难过") || t.Contains("眼泪") || t.Contains("舍不得") || t.Contains("不要走")) return "sad";
            if (t.Contains("！？") || t.Contains("？！") || t.Contains("诶？") || t.Contains("欸？") || t.Contains("真的吗") || t.Contains("怎么会") || t.Contains("居然") || t.Contains("竟然")) return "surprise";
            if (t.Contains("害羞") || t.Contains("脸红") || t.Contains("才不是") || t.Contains("别说了") || t.Contains("别、别") || t.Contains("好难为情")) return "shy";
            if (t.Contains("哈哈") || t.Contains("嘿嘿") || t.Contains("嘻嘻") || t.Contains("太好了") || t.Contains("好开心") || t.Contains("太好了")) return "smile";
            if (t.Contains("！") && (t.EndsWith("！") || t.EndsWith("！」") || t.EndsWith("。」"))) return "smile";
            return "normal";
        }

        private bool IsChibiId(string id) { return id != null && id.StartsWith("q_"); }

        /// <summary>V5：每句话给出合适的表情与动作（Q版 / 普通立绘通用，按说话人定位）。</summary>
        private void ReactLine(string who, string emo, string text)
        {
            if (Custom.Data.use3D) return;
            string mood = ChibiMood(emo, text);
            string act = CharIdleMotion2D.InferAction(text, mood);
            // 说话人 -> 立绘槽位
            string key = null;
            if (who == "小穗") key = "sui";
            else if (who == "小汐") key = "shio";
            if (key == null)
            {
                // 旁白 / 其他角色：若画面中只有一位女主，则让她给出轻量反应
                if (_charLId.StartsWith("sui") || _charLId.StartsWith("q_sui")) key = "sui";
                else if (_charRId.StartsWith("shio") || _charRId.StartsWith("q_shio")) key = "shio";
                else if (_charCId.StartsWith("sui") || _charCId.StartsWith("q_sui")) key = "sui";
                else if (_charCId.StartsWith("shio") || _charCId.StartsWith("q_shio")) key = "shio";
            }
            if (key == "sui") ReactChar(_charL, "L", mood, act, true);
            else if (key == "shio") ReactChar(_charR, "R", mood, act, true);
            // 另一位在场者：安静地做个反应动作（不换说话人的表情图）
            string other = key == "sui" ? "shio" : (key == "shio" ? "sui" : null);
            if (other != null)
            {
                if (other == "sui") ReactChar(_charL, "L", null, act == "jump" ? "nod" : "tilt", false);
                else ReactChar(_charR, "R", null, act == "jump" ? "nod" : "tilt", false);
            }
        }

        private void ReactChar(Image img, string slot, string mood, string act, bool changeSprite)
        {
            if (img == null || !img.gameObject.activeSelf) return;
            string curId = slot == "L" ? _charLId : slot == "R" ? _charRId : _charCId;
            if (string.IsNullOrEmpty(curId)) return;
            bool isSui = curId.Contains("sui");
            bool isShio = curId.Contains("shio");
            if (!isSui && !isShio) return;
            string key = isSui ? "sui" : "shio";
            var motion = img.GetComponent<CharIdleMotion2D>();
            if (changeSprite && !string.IsNullOrEmpty(mood))
            {
                Sprite sp = null, bl = null;
                if (ChibiOn)
                {
                    string mid = mood == "blink" ? "normal" : mood;
                    sp = LoadSprite("Char", "q_" + key + "_" + mid);
                    if (sp == null) sp = LoadSprite("Char", "q_" + key + "_normal");
                    bl = LoadSprite("Char", "q_" + key + "_blink");
                }
                else
                {
                    sp = LoadSprite("Char", key + "_" + (mood == "action" ? "side" : mood));
                    if (sp == null) sp = LoadSprite("Char", key + "_normal");
                    bl = LoadSprite("Char", key + "_blink");
                }
                if (sp != null)
                {
                    var rt = (RectTransform)img.transform;
                    float h = ChibiOn ? 440f : 780f;
                    rt.sizeDelta = new Vector2(h * (sp.rect.width / sp.rect.height), h);
                    if (img.sprite != sp) { img.sprite = sp; img.color = new Color(1, 1, 1, 1); }
                    if (slot == "L") _charLId = (ChibiOn ? "q_" : "") + key + "_" + mood;
                    else if (slot == "R") _charRId = (ChibiOn ? "q_" : "") + key + "_" + mood;
                    else _charCId = (ChibiOn ? "q_" : "") + key + "_" + mood;
                }
                if (motion != null) { motion.SetSprites(sp, bl); motion.SetMood(mood); motion.Speaking = true; motion.PlayAction(mood == "blink" && bl != null ? "nod" : act); if (mood == "blink" && bl != null) motion.PlayBlinkOnce(); }
            }
            else if (motion != null)
            {
                motion.Speaking = true;
                motion.PlayAction(act);
            }
        }

        public void ApplyCustomization()
        {
            if (_affNameSui != null) _affNameSui.text = Custom.NameOf("sui");
            if (_affNameShio != null) _affNameShio.text = Custom.NameOf("shio");
            if (_autoLabel != null) _autoLabel.text = _auto ? "自动●" : "自动";

            bool use3D = Custom.Data.use3D;
            Debug.Log("[3D] Apply use3D=" + use3D + " stage=" + (_stage3D != null) + " lastWho=" + _lastWho);
            if (_charL != null) _charL.gameObject.SetActive(!use3D);
            if (_charC != null) _charC.gameObject.SetActive(!use3D);
            if (_charR != null) _charR.gameObject.SetActive(!use3D);
            if (_stage3D != null)
            {
                _stage3D.SetVisible(use3D);
                if (use3D && !string.IsNullOrEmpty(_lastWho))
                    _stage3D.ShowChars(_lastWho, _lastPos, _lastEmo, _lastSpeaker, _lastText);
            }
            // V5：切换 Q 版 / 普通立绘后，立刻按上一句重新显示（无需等到下一句）
            if (!use3D && !string.IsNullOrEmpty(_lastWho) && _charL != null)
            {
                string prevWho = _lastWho;
                string prevPos = _lastPos;
                string prevEmo = _lastEmo;
                _charLId = _charCId = _charRId = "";
                SetChars(prevWho, string.IsNullOrEmpty(prevPos) ? "c" : prevPos, prevEmo, _lastText, _lastSpeaker, true);
            }
        }

        public void Refresh3DStage()
        {
            if (_stage3D == null) return;
            _stage3D.ReloadModels();
            if (Custom.Data.use3D && !string.IsNullOrEmpty(_lastWho))
                _stage3D.ShowChars(_lastWho, _lastPos, _lastEmo, _lastSpeaker, _lastText);
        }

        private IEnumerator Run(string chapterId, int index)
        {
            var ch = Lib.Get(chapterId);
            if (ch == null)
            {
                Debug.LogError("chapter not found: " + chapterId);
                GameApp.I.ReturnToTitle();
                yield break;
            }
            int i = Mathf.Clamp(index, 0, Mathf.Max(0, ch.lines.Length - 1));
            GameApp.I.SaveAuto(true);

            while (Running)
            {
                if (i >= ch.lines.Length)
                {
                    var next = NextChapter(ch);
                    if (next == null) { GameApp.I.ReturnToTitle(); yield break; }
                    ch = next;
                    i = 0;
                    GameApp.I.SaveAuto(true);
                    continue;
                }

                var line = ch.lines[i];
                St.chapterId = ch.id;
                St.lineIndex = i;
                St.chapterTitle = ch.title;

                if (!Condition.Check(line.require, St)) { i++; continue; }

                // 跳过本段只跳过叙事；遇到选项或结局立刻停下，重要选择绝不自动跳过。
                bool important = (line.choice != null && line.choice.Length > 0) || !string.IsNullOrEmpty(line.end);
                if (_skipScene && important)
                {
                    _skipScene = false;
                    RefreshSpeedLabel();
                    GameApp.I.Toast("检测到重要选择，已停止跳过");
                }

                if (!string.IsNullOrEmpty(line.flag)) St.SetFlag(line.flag);

                if (!string.IsNullOrEmpty(line.bg)) SetBg(line.bg, 0.45f);
                if (!string.IsNullOrEmpty(line.bgm)) AudioManager.I.PlayBGM(line.bgm);
                if (!string.IsNullOrEmpty(line.se)) AudioManager.I.PlaySE(line.se);

                Debug.Log("[Line] i=" + i + " who=" + line.who + " chara=" + line.chara + " pos=" + line.pos + " emo=" + line.emo);
                if (line.chara != null)
                {
                    if (line.chara == "") ClearChars();
                    else SetChars(line.chara, line.pos, line.emo, line.text, line.who);
                }
                else if (Custom.Data.use3D && _stage3D != null && !string.IsNullOrEmpty(line.text))
                {
                    // 没有重复写 chara 的对白行也要刷新动作与倾听状态。
                    _stage3D.ReactToLine(line.who, line.emo, line.text);
                }

                if (line.affSui != 0 || line.affShio != 0)
                {
                    if (line.affSui != 0) { St.affSui = Mathf.Clamp(St.affSui + line.affSui, 0, 100); ShowAffToast("sui", line.affSui); }
                    if (line.affShio != 0) { St.affShio = Mathf.Clamp(St.affShio + line.affShio, 0, 100); ShowAffToast("shio", line.affShio); }
                    RefreshAffection();
                }

                if (!string.IsNullOrEmpty(line.card))
                {
                    yield return ShowChapterCard(line.card);
                }

                if (line.fx == "shake") yield return Shake();
                if (line.fx == "flash") yield return Flash();

                if (!string.IsNullOrEmpty(line.text))
                {
                    CurrentPreview = Custom.Text(line.text);
                    string who = line.who;
                    yield return ShowText(who, line.text, line.emo);
                }

                if (line.choice != null && line.choice.Length > 0)
                {
                    yield return ShowChoices(line.choice);
                    GameApp.I.SaveAuto(true);
                    if (!string.IsNullOrEmpty(_pendingGoto))
                    {
                        var label = _pendingGoto;
                        _pendingGoto = null;
                        if (Lib.TryGetLabel(label, out var pch, out var pidx))
                        {
                            ch = pch; i = pidx; GameApp.I.SaveAuto(true); continue;
                        }
                    }
                }

                if (line.wait > 0 && !GameApp.I.Autoplay && !_skipScene)
                    yield return new WaitForSecondsRealtime(line.wait / Mathf.Max(1, _speed));

                if (!string.IsNullOrEmpty(line.end))
                {
                    yield return ShowEnding(line.end);
                    yield break;
                }

                if (!string.IsNullOrEmpty(line.gotoLabel))
                {
                    if (Lib.TryGetLabel(line.gotoLabel, out var tch, out var tidx))
                    {
                        ch = tch; i = tidx; continue;
                    }
                    Debug.LogWarning("label not found: " + line.gotoLabel);
                }

                i++;
            }
        }

        private StoryChapter NextChapter(StoryChapter cur)
        {
            int idx = Lib.Chapters.IndexOf(cur);
            if (idx >= 0 && idx + 1 < Lib.Chapters.Count) return Lib.Chapters[idx + 1];
            return null;
        }

        // ================= 演出 =================

        private void SetBg(string id, float fade)
        {
            var sprite = LoadSprite("BG", id);
            if (sprite == null) { Debug.LogWarning("bg missing " + id); return; }
            _bgId = id;
            var incoming = _bgUseA ? _bgB : _bgA;
            var outgoing = _bgUseA ? _bgA : _bgB;
            _bgUseA = !_bgUseA;
            incoming.sprite = sprite;
            incoming.color = new Color(1, 1, 1, 1);
            outgoing.color = new Color(1, 1, 1, 1);
            GameApp.I.StartCoroutine(CrossFadeBg(incoming, outgoing, fade));
        }

        private IEnumerator CrossFadeBg(Image incoming, Image outgoing, float dur)
        {
            float t = 0;
            var c = incoming.color;
            c.a = 0;
            incoming.color = c;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                c.a = k;
                incoming.color = c;
                yield return null;
            }
            c.a = 1;
            incoming.color = c;
        }

        private void ClearChars(bool immediate = false)
        {
            _charLId = _charCId = _charRId = "";
            if (Custom.Data.use3D && _stage3D != null)
            {
                _stage3D.Clear();
                _lastWho = "";
                _lastSpeaker = "";
                _lastText = "";
                return;
            }
            if (immediate)
            {
                SetCharAlpha(_charL, 0f);
                SetCharAlpha(_charC, 0f);
                SetCharAlpha(_charR, 0f);
                _charL.sprite = null;
                _charC.sprite = null;
                _charR.sprite = null;
                return;
            }
            GameApp.I.StartCoroutine(FadeOutChar(_charL));
            GameApp.I.StartCoroutine(FadeOutChar(_charC));
            GameApp.I.StartCoroutine(FadeOutChar(_charR));
        }

        private static void SetCharAlpha(Image img, float a)
        {
            if (img == null) return;
            var c = img.color;
            c.a = a;
            img.color = c;
        }

        private IEnumerator FadeOutChar(Image img)
        {
            if (img == null) yield break;
            var c = img.color;
            float a = c.a;
            float t = 0;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(a, 0, t / 0.25f);
                img.color = c;
                yield return null;
            }
            img.color = new Color(1, 1, 1, 0);
        }

        private void SetChars(string who, string pos, string emo, string text = null, string speaker = "", bool immediate = false)
        {
            Debug.Log("[SetChars] who=" + who + " speaker=" + speaker + " pos=" + pos + " emo=" + emo + " use3D=" + Custom.Data.use3D + " stage=" + (_stage3D != null));
            _lastWho = who ?? "";
            _lastPos = string.IsNullOrEmpty(pos) ? "c" : pos;
            _lastEmo = string.IsNullOrEmpty(emo) ? "normal" : emo;
            _lastSpeaker = speaker ?? "";
            _lastText = text ?? "";
            if (Custom.Data.use3D && _stage3D != null)
            {
                _charLId = _charCId = _charRId = "";
                _stage3D.ShowChars(who, pos, emo, speaker, text);
                return;
            }

            var targets = who.Split(',');
            foreach (var raw in targets)
            {
                var w = raw.Trim();
                if (w.Length == 0) continue;
                string spriteId = Custom.PortraitId(w, emo, text, GameApp.I.RouteIndex);
                if (spriteId == "sui" || spriteId == "shio")
                    spriteId = spriteId + "_" + (string.IsNullOrEmpty(emo) ? "normal" : emo);

                string baseId = Custom.BaseSprite(w);
                // V5：Q版立绘模式（小穗 / 小汐；Q版池齐全，不套用自定义立绘）
                if (ChibiOn && (w == "sui" || w == "shio"))
                {
                    string cm = ChibiMood(emo, text);
                    spriteId = "q_" + w + "_" + (cm == "blink" ? "blink" : cm);
                    if (LoadSprite("Char", spriteId) == null) spriteId = "q_" + w + "_normal";
                    baseId = "q_" + w + "_normal";
                }
                string usedId = spriteId;
                var sprite = LoadSprite("Char", spriteId);
                if (sprite == null)
                {
                    // 自定义图片丢失或情绪图不存在时，回退到内置基础立绘。
                    usedId = baseId;
                    sprite = LoadSprite("Char", baseId);
                }
                if (sprite == null) { usedId = w + "_normal"; sprite = LoadSprite("Char", usedId); }
                if (sprite == null) { Debug.LogWarning("char missing " + spriteId); continue; }

                Image img = _charC;
                float anchorX = 0.5f;
                if (pos == "l") { img = _charL; anchorX = 0.26f; }
                else if (pos == "r") { img = _charR; anchorX = 0.74f; }
                else if (pos == "lc") { img = _charL; anchorX = 0.3f; }
                else if (pos == "rc") { img = _charR; anchorX = 0.7f; }

                ApplyChar(img, usedId, sprite, anchorX, immediate);

                var motion = img.GetComponent<CharIdleMotion2D>();
                if (motion != null)
                {
                    motion.Speaking = IsSpeakerOf(speaker, w);
                    motion.SetMood(emo);
                }
            }
        }

        private void ApplyChar(Image img, string id, Sprite sprite, float anchorX, bool immediate)
        {
            if (img == null || sprite == null) return;

            // 剧本里 emo = "blink" 会解析成 xxx_blink，也就是那张静态闭眼图。
            // 以前直接把它当立绘显示，结果角色一直闭着眼直到下一句台词。
            // 现在改成：显示 xxx_normal，把闭眼图交给 CharIdleMotion2D 做一次性眨眼。
            bool blinkMood = id != null && id.EndsWith("_blink");
            Sprite display = sprite;
            Sprite blinkSprite = null;
            if (blinkMood)
            {
                string baseId = id.Substring(0, id.Length - "_blink".Length);
                Sprite norm = LoadSprite("Char", baseId + "_normal");
                if (norm != null) { display = norm; blinkSprite = sprite; }
            }
            else if (id != null && id.EndsWith("_normal"))
            {
                blinkSprite = LoadSprite("Char", id.Substring(0, id.Length - "_normal".Length) + "_blink");
                if (blinkSprite == display) blinkSprite = null;
            }

            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, 0f);
            img.preserveAspect = true;
            float h = (id != null && id.StartsWith("q_")) ? 440f : 780f; // V5：Q版立绘统一 440 高，保持 512 画布比例
            float ratio = display.rect.width / display.rect.height;
            rt.sizeDelta = new Vector2(h * ratio, h);

            // 同一张立绘只移动位置，避免反复淡入闪烁
            bool same = img.sprite == display && img.color.a > 0.95f;
            img.sprite = display;
            if (immediate)
            {
                SetCharAlpha(img, 1f);
            }
            else if (!same)
            {
                SetCharAlpha(img, 0f);
                GameApp.I.StartCoroutine(FadeInChar(img));
            }

            if (img == _charL) _charLId = id;
            else if (img == _charC) _charCId = id;
            else if (img == _charR) _charRId = id;

            // 2D 立绘同样要“活着”：呼吸/摇摆交给 CharIdleMotion2D，换图时同步眨眼素材。
            var motion = img.GetComponent<CharIdleMotion2D>();
            if (motion == null)
            {
                motion = img.gameObject.AddComponent<CharIdleMotion2D>();
                motion.Bind();
            }
            motion.SetSprites(display, blinkSprite);
            // 剧本写了 blink 就当场眨一下，不会留下闭眼状态。
            if (blinkMood && blinkSprite != null && display != sprite) motion.PlayBlinkOnce();
        }

        private static bool IsSpeakerOf(string speaker, string who)
        {
            string s = (speaker ?? "").Trim();
            if (s.Length == 0) return true;
            if (s == who) return true;
            string name = Custom.NameOf(who);
            return !string.IsNullOrEmpty(name) && s.Contains(name);
        }

        private void SetBgImmediate(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var sprite = LoadSprite("BG", id);
            if (sprite == null) { Debug.LogWarning("bg missing " + id); return; }
            _bgId = id;
            _bgUseA = true;
            _bgA.sprite = sprite;
            _bgA.color = Color.white;
            _bgB.sprite = null;
            _bgB.color = new Color(1f, 1f, 1f, 0f);
        }

        /// <summary>读档后恢复背景、BGM 与三位立绘；旧存档缺少视觉字段时按章节回放重建。</summary>
        public void RestorePresentation(SaveSlot s)
        {
            bool hasVisual = !string.IsNullOrEmpty(s.bgId)
                || !string.IsNullOrEmpty(s.charLId)
                || !string.IsNullOrEmpty(s.charCId)
                || !string.IsNullOrEmpty(s.charRId);
            if (!hasVisual)
            {
                ReplayPresentation(s.chapterId, s.lineIndex);
                return;
            }

            if (Custom.Data.use3D && _stage3D != null)
            {
                // 3D 模式不依赖旧的立绘 id：按当前章节回放视觉状态，动作由 3D 舞台重建。
                ReplayPresentation(s.chapterId, s.lineIndex);
                return;
            }

            if (!string.IsNullOrEmpty(s.bgId)) SetBgImmediate(s.bgId);
            if (!string.IsNullOrEmpty(s.bgmId)) AudioManager.I.PlayBGM(s.bgmId, 0.35f);

            RestoreChar(_charL, s.charLId, s.charLX);
            RestoreChar(_charC, s.charCId, s.charCX);
            RestoreChar(_charR, s.charRId, s.charRX);
        }

        private void RestoreChar(Image img, string id, float anchorX)
        {
            if (img == null) return;
            if (string.IsNullOrEmpty(id))
            {
                img.sprite = null;
                SetCharAlpha(img, 0f);
                if (img == _charL) _charLId = "";
                else if (img == _charC) _charCId = "";
                else if (img == _charR) _charRId = "";
                return;
            }
            var sprite = LoadSprite("Char", id);
            string usedId = id;
            if (sprite == null && CustomPortraits.IsCustomId(id))
            {
                // 自定义图片可能在存档之后被删除；回退到内置静立图，避免整张立绘消失。
                string tail = id.Substring("custom_".Length);
                int split = tail.IndexOf('_');
                string who = split > 0 ? tail.Substring(0, split) : "";
                string baseId = Custom.BaseSprite(who);
                usedId = (baseId == "sui" || baseId == "shio") ? baseId + "_normal" : baseId;
                sprite = LoadSprite("Char", usedId);
            }
            if (sprite == null)
            {
                Debug.LogWarning("load char missing " + id);
                img.sprite = null;
                SetCharAlpha(img, 0f);
                return;
            }
            ApplyChar(img, usedId, sprite, anchorX, true);
        }

        /// <summary>兼容 2.2 及以前没有 bg/char 字段的存档：只回放演出，不重复加好感/flag。</summary>
        private void ReplayPresentation(string chapterId, int index)
        {
            var ch = Lib.Get(chapterId);
            if (ch == null) return;
            int end = Mathf.Clamp(index, 0, ch.lines.Length);
            for (int i = 0; i < end; i++)
            {
                var line = ch.lines[i];
                if (!Condition.Check(line.require, St)) continue;
                if (!string.IsNullOrEmpty(line.bg)) SetBgImmediate(line.bg);
                if (!string.IsNullOrEmpty(line.bgm)) AudioManager.I.PlayBGM(line.bgm, 0.2f);
                if (line.chara != null)
                {
                    if (line.chara == "") ClearChars(true);
                    else SetChars(line.chara, line.pos, line.emo, line.text, line.who, true);
                }
            }
        }

        private IEnumerator FadeInChar(Image img)
        {
            float t = 0;
            var c = img.color;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Clamp01(t / 0.3f);
                img.color = c;
                yield return null;
            }
            c.a = 1;
            img.color = c;
        }

        private void RefreshAffection()
        {
            if (_affSuiFill == null) return;
            SetFill(_affSuiFill, St.affSui / 100f);
            SetFill(_affShioFill, St.affShio / 100f);
            _affSuiText.text = St.affSui.ToString();
            _affShioText.text = St.affShio.ToString();
        }

        private void SetFill(Image fill, float v)
        {
            var rt = (RectTransform)fill.transform;
            var parent = (RectTransform)rt.parent;
            rt.sizeDelta = new Vector2(parent.rect.width * Mathf.Clamp01(v), 0);
        }

        private void ShowAffToast(string who, int delta)
        {
            if (delta == 0) return;
            string display = Custom.NameOf(who);
            string sign = delta > 0 ? "+" : "";
            GameApp.I.Toast(display + " 好感度 " + sign + delta);
        }

        private IEnumerator ShowChapterCard(string title)
        {
            OverlayActive = true;
            _chapterCard.gameObject.SetActive(true);
            _chapterCardText.text = title;
            var cg = _chapterCard.GetComponent<CanvasGroup>();
            if (cg == null) cg = _chapterCard.gameObject.AddComponent<CanvasGroup>();
            float t = 0;
            while (t < 0.5f) { t += Time.unscaledDeltaTime; cg.alpha = t / 0.5f; yield return null; }
            cg.alpha = 1;
            float wait = 0;
            while (wait < 2.0f / Mathf.Max(1, _speed) && !_clickPending && !_skipScene) { wait += Time.unscaledDeltaTime; yield return null; }
            _clickPending = false;
            t = 0;
            while (t < 0.5f) { t += Time.unscaledDeltaTime; cg.alpha = 1 - t / 0.5f; yield return null; }
            _chapterCard.gameObject.SetActive(false);
            OverlayActive = false;
        }

        private IEnumerator Shake()
        {
            var rt = _root;
            var basePos = rt.anchoredPosition;
            float t = 0;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                rt.anchoredPosition = basePos + new Vector2(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(-8f, 8f));
                yield return null;
            }
            rt.anchoredPosition = basePos;
        }

        private IEnumerator Flash()
        {
            var img = UIUtil.Img(_root, UIUtil.Solid(Color.white), new Color(1, 1, 1, 0), "flash");
            UIUtil.Stretch((RectTransform)img.transform);
            float t = 0;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                img.color = new Color(1, 1, 1, Mathf.Lerp(0.9f, 0f, t / 0.35f));
                yield return null;
            }
            UnityEngine.Object.Destroy(img.gameObject);
        }

        // ================= 文本 =================

        private IEnumerator ShowText(string who, string text, string emo = null)
        {
            text = Custom.Text(text);
            // V5：每一句台词都给出合适的动作与表情（Q版 / 普通立绘均生效）
            ReactLine(who, emo ?? "", text);
            // 网页版：每一句台词都交给页面里的 TsukiTTS 逐句朗读（CosyVoice3 情感语音；模型未加载时页面会自动退回系统朗读）。
            // 跳读模式下不朗读，避免快进时积压大量合成任务。
            if (!_skipScene) VoicePlayer.Speak(who, text, emo ?? "");
            // V4.1.1.1 诊断与兜底：确保对话框始终可见并位于最上层（选项/菜单会自行覆盖）。
            if (_dialogBg != null)
            {
                _dialogBg.gameObject.SetActive(true);
                var dg = _dialogBg.GetComponent<CanvasGroup>();
                if (dg == null) dg = _dialogBg.gameObject.AddComponent<CanvasGroup>();
                dg.alpha = 1f;
                _dialogBg.transform.SetAsLastSibling();
                Debug.Log("[Text] who=" + who + " len=" + text.Length + " dgAlpha=" + dg.alpha + " body=" + _bodyText.text);
            }
            string displayName = Custom.Display(who);
            Color nameColor = new Color(0.86f, 0.42f, 0.52f, 1f);
            if (who == "小穗") nameColor = new Color(0.90f, 0.55f, 0.62f, 1f);
            else if (who == "小汐") nameColor = new Color(0.95f, 0.72f, 0.25f, 1f);
            else if (who == "悠") nameColor = new Color(0.42f, 0.55f, 0.72f, 1f);
            else if (who == "祖母") nameColor = new Color(0.55f, 0.5f, 0.45f, 1f);
            else if (who == "松本老师") nameColor = new Color(0.55f, 0.62f, 0.55f, 1f);
            else if (who == "早苗") nameColor = new Color(0.88f, 0.62f, 0.45f, 1f);
            else if (who == "健太") nameColor = new Color(0.55f, 0.68f, 0.85f, 1f);
            else if (who == "福子婆婆") nameColor = new Color(0.78f, 0.66f, 0.55f, 1f);
            else if (who == "源爷爷") nameColor = new Color(0.72f, 0.60f, 0.42f, 1f);
            else if (who == "船长" || who == "阿海") nameColor = new Color(0.45f, 0.58f, 0.70f, 1f);
            else if (who == "白石堇") nameColor = new Color(0.72f, 0.55f, 0.82f, 1f);
            else if (who == "三浦凛") nameColor = new Color(0.48f, 0.62f, 0.82f, 1f);
            else if (who == "小森茉子") nameColor = new Color(0.92f, 0.66f, 0.55f, 1f);
            else if (who == "白鸟纱良") nameColor = new Color(0.85f, 0.72f, 0.45f, 1f);
            else if (who == "滨口彻") nameColor = new Color(0.52f, 0.60f, 0.55f, 1f);
            else if (who == "游客" || who == "阿姨" || who == "店主") nameColor = new Color(0.62f, 0.58f, 0.66f, 1f);
            else if (who == "旁白" || string.IsNullOrEmpty(who)) nameColor = new Color(0.3f, 0.3f, 0.36f, 1f);

            _nameBg.gameObject.SetActive(!string.IsNullOrEmpty(displayName));
            _nameBg.color = nameColor;
            _nameText.text = displayName ?? "";

            var nameRt = (RectTransform)_nameBg.transform;
            nameRt.sizeDelta = new Vector2(Mathf.Clamp(44 + (displayName != null ? displayName.Length : 0) * 30, 180, 380), 56);

            bodyTextClear();
            _clickPending = false;
            _typing = true;
            float cps = 34f * Mathf.Max(0.4f, Set.textSpeed) * Mathf.Max(1, _speed);
            float acc = 0;
            int shown = 0;
            int total = text.Length;
            if (_skipScene) { _bodyText.text = text; shown = total; }
            while (shown < total)
            {
                if (_clickPending || _skipScene)
                {
                    shown = total;
                    break;
                }
                acc += Time.unscaledDeltaTime * cps;
                int add = (int)acc;
                if (add > 0)
                {
                    acc -= add;
                    shown = Mathf.Min(total, shown + add);
                    _bodyText.text = text.Substring(0, shown);
                }
                yield return null;
            }
            _bodyText.text = text;
            _typing = false;
            _clickPending = false;
            _autoTimer = 0;

            // 等待推进
            while (Running)
            {
                if (_clickPending) { _clickPending = false; break; }
                if (_skipScene) { yield return new WaitForSecondsRealtime(0.01f); break; }
                if (_auto)
                {
                    _autoTimer += Time.unscaledDeltaTime;
                    if (_autoTimer > (Set.autoDelay + text.Length * 0.012f) / Mathf.Max(1, _speed)) break;
                }
                yield return null;
            }
            _clickPending = false;
            // 网页版：本句已翻页，停掉仍在朗读的语音（下一句会立刻开始新的朗读）。
            VoicePlayer.Stop();
        }

        private bool _typing;
        private string _pendingGoto;

        private void bodyTextClear()
        {
            _bodyText.text = "";
        }

        public void OnAdvance()
        {
            if (!Running) return;
            if (_choiceRoot.gameObject.activeSelf) return;
            _clickPending = true;
        }

        // ================= 选项 =================

        private IEnumerator ShowChoices(StoryChoice[] choices)
        {
            _skipScene = false;
            RefreshSpeedLabel();
            AudioManager.I.PlaySE("click");
            _choiceRoot.gameObject.SetActive(true);
            for (int i = _choiceRoot.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_choiceRoot.GetChild(i).gameObject);

            int picked = -1;
            var available = new List<int>();
            for (int i = 0; i < choices.Length; i++)
            {
                var c = choices[i];
                if (!Condition.Check(c.require, St)) continue;
                available.Add(i);
                int idx = i;
                var btn = UIUtil.Btn(_choiceRoot, c.text, new Vector2(1000, 88),
                    new Color(0.08f, 0.09f, 0.14f, 0.92f), new Color(1f, 0.97f, 0.92f), 28,
                    () => { picked = idx; AudioManager.I.PlaySE("select"); });
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 1000;
                le.preferredHeight = 88;
                var outline = btn.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.85f, 0.6f, 0.55f, 0.35f);
                outline.effectDistance = new Vector2(2, -2);
            }

            // 等一帧让布局生效
            yield return null;
            var cg = _choiceRoot.GetComponent<CanvasGroup>();
            if (cg == null) cg = _choiceRoot.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            float t = 0;
            while (t < 0.25f) { t += Time.unscaledDeltaTime; cg.alpha = t / 0.25f; yield return null; }
            cg.alpha = 1;

            if (GameApp.I.Autoplay && available.Count > 0)
            {
                yield return new WaitForSecondsRealtime(0.2f);
                int pick = available[0];
                if (!string.IsNullOrEmpty(GameApp.I.PreferRoute))
                {
                    int bestScore = int.MinValue;
                    foreach (var ai in available)
                    {
                        var c = choices[ai];
                        var gl = c.gotoLabel ?? "";
                        int score = 0;
                        if (gl.Contains(GameApp.I.PreferRoute)) score += 1000;
                        if (GameApp.I.PreferRoute == "sui") score += c.affSui * 10 - c.affShio;
                        else if (GameApp.I.PreferRoute == "shio") score += c.affShio * 10 - c.affSui;
                        if (score > bestScore) { bestScore = score; pick = ai; }
                    }
                }
                picked = pick;
                Debug.Log("[TEST] choice=" + choices[pick].text + " goto=" + choices[pick].gotoLabel);
            }

            while (picked < 0) yield return null;
            var chosen = choices[picked];

            t = 0;
            while (t < 0.18f) { t += Time.unscaledDeltaTime; cg.alpha = 1 - t / 0.18f; yield return null; }
            _choiceRoot.gameObject.SetActive(false);
            cg.alpha = 1;

            if (!string.IsNullOrEmpty(chosen.flag)) St.SetFlag(chosen.flag);
            if (chosen.affSui != 0)
            {
                St.affSui = Mathf.Clamp(St.affSui + chosen.affSui, 0, 100);
                ShowAffToast("sui", chosen.affSui);
            }
            if (chosen.affShio != 0)
            {
                St.affShio = Mathf.Clamp(St.affShio + chosen.affShio, 0, 100);
                ShowAffToast("shio", chosen.affShio);
            }
            RefreshAffection();

            if (!string.IsNullOrEmpty(chosen.gotoLabel)) _pendingGoto = chosen.gotoLabel;
        }

        // ================= 结局 =================

        private IEnumerator ShowEnding(string endingId)
        {
            OverlayActive = true;
            GameApp.I.UnlockEnding(endingId);
            GameApp.I.ArchiveEndingRun(endingId);
            Debug.Log("[TEST] ENDING=" + endingId + " affSui=" + St.affSui + " affShio=" + St.affShio + " played=" + Mathf.RoundToInt(St.playedSeconds));

            AudioManager.I.PlayBGM("sakura");
            var data = Endings.Get(endingId);
            var rt = UIUtil.Rect(_root, "ending");
            UIUtil.Stretch(rt);
            _endingRoot = rt.gameObject;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.035f, 1f);
            rt.SetAsLastSibling();

            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;

            var tag = UIUtil.Label(rt, "ENDING", 26, new Color(0.9f, 0.75f, 0.5f), TextAnchor.MiddleCenter);
            UIUtil.Place((RectTransform)tag.transform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 40));
            var title = UIUtil.Label(rt, data != null ? data.title : endingId, 66, new Color(1f, 0.96f, 0.92f), TextAnchor.MiddleCenter, true);
            UIUtil.Place((RectTransform)title.transform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 100));
            var desc = UIUtil.Label(rt, data != null ? data.desc : "", 28, new Color(0.9f, 0.88f, 0.85f), TextAnchor.UpperCenter);
            UIUtil.Place((RectTransform)desc.transform, new Vector2(0.5f, 0.47f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1100, 220));

            var note = UIUtil.Label(rt, "本周目已自动归档到「结局存档」 · 新的周目存档已创建", 21,
                new Color(0.85f, 0.78f, 0.65f, 0.8f), TextAnchor.MiddleCenter);
            UIUtil.Place((RectTransform)note.transform, new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 34));

            float t = 0;
            while (t < 1.2f) { t += Time.unscaledDeltaTime; cg.alpha = Mathf.Clamp01(t / 1.2f); yield return null; }
            cg.alpha = 1;

            yield return new WaitForSecondsRealtime(1.0f);

            bool hasAfter = data != null && !string.IsNullOrEmpty(data.after);
            float btnY = hasAfter ? 0.25f : 0.24f;

            if (hasAfter)
            {
                var btnAfter = UIUtil.Btn(rt, "阅读后日谈 · " + (data.afterTitle ?? "后日谈"), new Vector2(380, 72),
                    new Color(0.95f, 0.78f, 0.42f), new Color(0.15f, 0.1f, 0.05f), 27, () =>
                    {
                        UnityEngine.Object.Destroy(rt.gameObject);
                        GameApp.I.EnterGame(data.after, 0);
                    });
                UIUtil.Place((RectTransform)btnAfter.transform, new Vector2(0.5f, btnY), new Vector2(0.5f, 0.5f), new Vector2(0, 62), new Vector2(380, 72));
            }

            var btnNew = UIUtil.Btn(rt, "开始新周目", new Vector2(320, 72), new Color(0.86f, 0.42f, 0.52f), Color.white, 28,
                () => { UnityEngine.Object.Destroy(rt.gameObject); Running = false; if (endingId.StartsWith("yan_")) GameApp.I.StartYandere(); else if (endingId.StartsWith("dlc_")) GameApp.I.StartDlc(); else GameApp.I.StartNewGame(); });
            UIUtil.Place((RectTransform)btnNew.transform, new Vector2(0.5f, btnY), new Vector2(0.5f, 0.5f), new Vector2(hasAfter ? -190 : 0, hasAfter ? -20 : 0), new Vector2(320, 72));

            var btn1 = UIUtil.Btn(rt, "返回标题", new Vector2(280, 72), new Color(0.12f, 0.14f, 0.2f), Color.white, 27,
                () => { Running = false; GameApp.I.ReturnToTitle(); });
            UIUtil.Place((RectTransform)btn1.transform, new Vector2(0.5f, btnY), new Vector2(0.5f, 0.5f), new Vector2(hasAfter ? 180 : 200, hasAfter ? -20 : 0), new Vector2(280, 72));

            var btn2 = UIUtil.Btn(rt, "读取存档", new Vector2(280, 72), new Color(0.12f, 0.14f, 0.2f), Color.white, 27,
                () => Menus.OpenSaveLoad(false));
            UIUtil.Place((RectTransform)btn2.transform, new Vector2(0.5f, btnY), new Vector2(0.5f, 0.5f), new Vector2(hasAfter ? 0 : 0, hasAfter ? -104 : -90), new Vector2(280, 72));

            if (GameApp.I.Autoplay)
            {
                if (hasAfter)
                {
                    yield return new WaitForSecondsRealtime(1.2f);
                    UnityEngine.Object.Destroy(rt.gameObject);
                    GameApp.I.EnterGame(data.after, 0);
                    yield break;
                }
                yield return new WaitForSecondsRealtime(2.0f);
                Debug.Log("[TEST] autoplay finished, quitting");
                Application.Quit();
            }

            // 等待用户操作
            while (Running) yield return null;
        }
    }

    [Serializable]
    public class EndingEntry
    {
        public string id;
        public string title;
        public string desc;
        public string after;
        public string afterTitle;
        public string category;
        public bool hidden;
        // V4.0.0：隐藏故事线的结局在解锁前不显示标题，避免从标题界面的图鉴泄露入口。
        public bool secret;
    }

    [Serializable]
    public class EndingList
    {
        public EndingEntry[] endings;
    }

    public static class Endings
    {
        private static Dictionary<string, EndingEntry> _map;

        public static void Load()
        {
            _map = new Dictionary<string, EndingEntry>();
            var ta = Resources.Load<TextAsset>("Story/endings");
            if (ta == null) return;
            var list = JsonUtility.FromJson<EndingList>(ta.text);
            if (list == null || list.endings == null) return;
            foreach (var e in list.endings) _map[e.id] = e;
        }

        public static EndingEntry Get(string id)
        {
            if (_map == null) Load();
            return _map != null && _map.TryGetValue(id, out var e) ? e : null;
        }

        public static EndingEntry[] All()
        {
            if (_map == null) Load();
            var arr = new List<EndingEntry>(_map.Values).ToArray();
            return arr;
        }

        /// <summary>DLC 普通结局数量（不含隐藏结局，也不含原篇旧结局）。</summary>
        public static int DlcNormalCount(GlobalData g)
        {
            if (g == null || g.endings == null) return 0;
            int n = 0;
            foreach (var id in g.endings)
            {
                var e = Get(id);
                if (e != null && e.category == "dlc" && !e.hidden) n++;
            }
            return n;
        }

        public static bool IsHidden(string id)
        {
            var e = Get(id);
            return e != null && e.hidden;
        }

        public static bool HiddenUnlocked(GlobalData g)
        {
            return DlcNormalCount(g) >= 5;
        }
    }
}

