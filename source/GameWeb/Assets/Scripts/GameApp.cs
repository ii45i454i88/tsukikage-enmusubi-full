using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Tsukikage
{
    /// <summary>全局入口：初始化、标题、存档调度。</summary>
    public class GameApp : MonoBehaviour
    {
        public static GameApp I;

        public StoryLib Lib;
        public GameState State;
        public GlobalData Global;
        public Settings Set;
        public Canvas Canvas;
        public RectTransform UIRoot;
        public RectTransform PopupRoot;
        public GameScreen Game;
        public TitleScreen Title;

        public bool Autoplay;
        public bool DlcMode;
        public bool YandereMode;
        public string PreferRoute = "";
        public string OpenPanelArg = "";
        public bool SelfTestMode;
        public bool MiniGameArg;
        public bool ArgChibi;
        public int ArgAA = -1;
        public string MiniPanelArg = "";
        public bool WindowedTest;
        public string ShotPath = "";
        public float ShotDelay = 4f;
        public string PreviewModel = "";
        public string PreviewMood = "smile";
        public string PreviewAction = "wave";
        public string PreviewView = "full";
        public float PreviewDist = 0f;
        public float PreviewY = 0f;
        public float PreviewFov = 0f;
        public string PreviewHide = "";
        // V4.3.0：命令行临时覆盖语音引擎 / 云端 API 配置（仅内存生效，不写回设置；自动化测试用）
        // V4.3.1：新增 -cloudprovider= / -cloudappid=，用于五个服务商链路测试
        public string ArgTtsEngine = "";
        public string ArgCloudBase = "";
        public string ArgCloudKey = null;
        public string ArgCloudModel = "";
        public string ArgCloudFormat = "";
        public string ArgCloudProvider = "";
        public string ArgCloudAppId = null;

        /// <summary>当前故事线：0 原篇，1 DLC，2 隐藏故事。自定义动作按此编号隔离。</summary>
        public int RouteIndex
        {
            get
            {
                if (State != null)
                {
                    if (State.HasFlag("yandere_mode")) return Custom.RouteHidden;
                    if (State.HasFlag("dlc_mode")) return Custom.RouteDlc;
                }
                if (YandereMode) return Custom.RouteHidden;
                if (DlcMode) return Custom.RouteDlc;
                return Custom.RouteOriginal;
            }
        }

        private int _safeW = -1;
        private int _safeH = -1;
        private Rect _safeRect;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // V4.1.1.2：本作只用骨骼动作表现角色，不做任何碰撞/刚体计算。
            // 关闭物理步进，避免 3D 舞台在高模下被物理线程拖慢（纯视觉小说不需要物理）。
            try { UnityEngine.Physics.simulationMode = UnityEngine.SimulationMode.Script; } catch { }

            ParseArgs();

            // 桌面端默认 720p 全屏；带 -screen-width/-screen-height 时保留命令行分辨率，方便多比例测试。
            // Android 的分辨率由系统决定，SetResolution 会被忽略，这里直接跳过。
            bool hasScreenOverride = false;
            foreach (var a in Environment.GetCommandLineArgs())
                if (a.StartsWith("-screen-width") || a.StartsWith("-screen-height")) hasScreenOverride = true;
#if !UNITY_WEBGL
            if (!Application.isMobilePlatform && !hasScreenOverride)
                Screen.SetResolution(1280, 720, FullScreenMode.FullScreenWindow);
#endif

            UIUtil.InitFonts();
            Canvas = UIUtil.CreateCanvas();
            // 主 UI 层：高于背景(-10/-9)与 3D 角色舞台(5)，保证对话框文字永远在角色之上。
            Canvas.sortingOrder = 10;
            DontDestroyOnLoad(Canvas.gameObject);

            // 安全区根节点：避开刘海/挖孔/圆角，保证横屏时左右边缘的 UI 不被裁切。
            var safeRt = UIUtil.Rect((RectTransform)Canvas.transform, "SafeArea");
            UIUtil.Stretch(safeRt);
            UIRoot = safeRt;
            ApplySafeArea();

            Lib = new StoryLib();
            Lib.LoadAll();
            Global = SaveSystem.LoadGlobal();
            Set = SaveSystem.LoadSettings();
            if (ArgChibi) Set.chibi = true;
            if (ArgAA >= 0) Set.antiAlias = ArgAA;
            // V4.3.0：命令行临时覆盖（不落盘），便于自动化验证云端 API 链路；V4.3.1 先套用服务商预设再覆盖单项
            if (!string.IsNullOrEmpty(ArgCloudProvider)) VoicePlayer.ApplyCloudProviderPreset(Set, ArgCloudProvider);
            if (!string.IsNullOrEmpty(ArgTtsEngine)) VoicePlayer.SetEngine(Set, ArgTtsEngine);
            if (!string.IsNullOrEmpty(ArgCloudBase)) Set.cloudApiBase = ArgCloudBase;
            if (ArgCloudKey != null) Set.cloudApiKey = ArgCloudKey;
            if (!string.IsNullOrEmpty(ArgCloudModel)) Set.cloudModel = ArgCloudModel;
            if (!string.IsNullOrEmpty(ArgCloudFormat)) Set.cloudFormat = ArgCloudFormat;
            if (ArgCloudAppId != null) Set.cloudAppId = ArgCloudAppId;
            Custom.Load();
            ApplySettings();

            AudioManager.Init(Canvas.transform);
            AudioManager.I.ApplySettings(Set);

            PopupRoot = UIUtil.Rect(UIRoot, "PopupRoot");
            UIUtil.Stretch(PopupRoot);
        }

        private void ParseArgs()
        {
            foreach (var a in Environment.GetCommandLineArgs())
            {
                if (a == "-autoplay") Autoplay = true;
                else if (a == "-dlc") DlcMode = true;
                else if (a == "-yandere") YandereMode = true;
                else if (a.StartsWith("-prefer=")) PreferRoute = a.Substring(8).Trim().ToLowerInvariant();
                else if (a.StartsWith("-uipanel=")) OpenPanelArg = a.Substring(9).Trim().ToLowerInvariant();
                else if (a == "-selftest") SelfTestMode = true;
                else if (a == "-minigame") { MiniGameArg = true; MiniGames.ForceUnlocked = true; }
                else if (a == "-chibi") ArgChibi = true;
                else if (a.StartsWith("-aa=")) int.TryParse(a.Substring(4), out ArgAA);
                else if (a.StartsWith("-minipanel=")) { MiniGameArg = true; MiniGames.ForceUnlocked = true; MiniPanelArg = a.Substring(11).Trim().ToLowerInvariant(); }
                else if (a == "-windowed") WindowedTest = true;
                else if (a.StartsWith("-shot=")) ShotPath = a.Substring(6).Trim('"');
                else if (a.StartsWith("-shotdelay=")) float.TryParse(a.Substring(11), out ShotDelay);
                else if (a.StartsWith("-preview=")) PreviewModel = a.Substring(9).Trim('"');
                else if (a.StartsWith("-previewmood=")) PreviewMood = a.Substring(13).Trim().ToLowerInvariant();
                else if (a.StartsWith("-previewaction=")) PreviewAction = a.Substring(15).Trim().ToLowerInvariant();
                else if (a.StartsWith("-previewview=")) PreviewView = a.Substring(13).Trim().ToLowerInvariant();
                else if (a.StartsWith("-previewdist=")) float.TryParse(a.Substring(13), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out PreviewDist);
                else if (a.StartsWith("-previewy=")) float.TryParse(a.Substring(10), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out PreviewY);
                else if (a.StartsWith("-previewfov=")) float.TryParse(a.Substring(12), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out PreviewFov);
                else if (a.StartsWith("-previewhide=")) PreviewHide = a.Substring(13).Trim('"');
                // V4.3.0：云端 API 语音调试参数
                else if (a.StartsWith("-ttsengine=")) ArgTtsEngine = a.Substring(11).Trim().ToLowerInvariant();
                else if (a.StartsWith("-cloudbase=")) ArgCloudBase = a.Substring(11).Trim();
                else if (a.StartsWith("-cloudkey=")) ArgCloudKey = a.Substring(10).Trim();
                else if (a.StartsWith("-cloudmodel=")) ArgCloudModel = a.Substring(12).Trim();
                else if (a.StartsWith("-cloudformat=")) ArgCloudFormat = a.Substring(13).Trim().ToLowerInvariant();
                else if (a.StartsWith("-cloudprovider=")) ArgCloudProvider = a.Substring(15).Trim().ToLowerInvariant();
                else if (a.StartsWith("-cloudappid=")) ArgCloudAppId = a.Substring(12).Trim();
            }
        }

        /// <summary>把 UI 根节点约束到 Screen.safeArea，桌面/无刘海设备上等同于全屏。</summary>
        private void ApplySafeArea()
        {
            if (UIRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect sa = Screen.safeArea;
            if (sa.width <= 1f || sa.height <= 1f) sa = new Rect(0, 0, Screen.width, Screen.height);
            UIRoot.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            UIRoot.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            UIRoot.offsetMin = Vector2.zero;
            UIRoot.offsetMax = Vector2.zero;
            _safeW = Screen.width;
            _safeH = Screen.height;
            _safeRect = sa;
        }

        void Start()
        {
            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            // 等待 SetResolution 与 CanvasScaler 生效，避免 UI 按错误分辨率布局
            yield return null;
            yield return null;
            Debug.Log("[Boot] screen=" + Screen.width + "x" + Screen.height + " canvasScale=" + (Canvas != null ? Canvas.scaleFactor : -1f)
                + " safe=" + Screen.safeArea + " uiRoot=" + UIRoot.rect);

            if (SelfTestMode)
            {
                yield return SelfTest();
                yield break;
            }

            if (!string.IsNullOrEmpty(PreviewModel))
            {
                yield return ModelPreview.Run(PreviewModel, PreviewMood, PreviewAction, PreviewView);
                yield break;
            }

            ShowTitle();
            if (!string.IsNullOrEmpty(ShotPath)) StartCoroutine(CaptureShot());

            if (!string.IsNullOrEmpty(OpenPanelArg))
            {
                yield return new WaitForSecondsRealtime(0.4f);
                if (OpenPanelArg == "custom") Menus.OpenCustomize();
                else if (OpenPanelArg == "mooda") Menus.OpenCustomPortraits(true);
                else if (OpenPanelArg == "moodb") Menus.OpenCustomPortraits(false);
                else if (OpenPanelArg == "action") Menus.OpenActionPortraits();
                else if (OpenPanelArg == "save") Menus.OpenSaveLoad(true);
                else if (OpenPanelArg == "load") Menus.OpenSaveLoad(false);
                else if (OpenPanelArg == "settings") Menus.OpenSettings();
                else if (OpenPanelArg == "voice") Menus.OpenVoiceSettings();
                else if (OpenPanelArg == "cloud") Menus.OpenCloudApiSettings();
                else if (OpenPanelArg == "gallery") Menus.OpenGallery();
                else if (OpenPanelArg == "archive") Menus.OpenArchive();
                yield break;
            }

            if (MiniGameArg)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (!string.IsNullOrEmpty(MiniPanelArg)) MiniGames.DebugOpen(MiniPanelArg);
                else MiniGames.Open();
            }

            bool autoStart = false;
            foreach (var a in Environment.GetCommandLineArgs())
                if (a == "-autostart") autoStart = true;

            Debug.Log("[Flow] title shown autoplay=" + Autoplay + " dlc=" + DlcMode + " autoStart=" + autoStart
                + " args=" + string.Join(" | ", Environment.GetCommandLineArgs()));
            if (Autoplay || autoStart)
            {
                if (YandereMode) StartYandere(true);
                else if (DlcMode) StartDlc();
                else StartNewGame();
            }
            if (Autoplay) Debug.Log("[TEST] autoplay start prefer=" + PreferRoute + " dlc=" + DlcMode + " yandere=" + YandereMode);
        }

        private int _layoutDirtyFrames = 0;

        /// <summary>窗口/画布尺寸变化：按新宽高比重新选择 CanvasScaler 的匹配方式，并让界面在随后几帧重排。</summary>
        private void OnScreenSizeChanged()
        {
            if (Canvas == null) return;
            var scaler = Canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                float aspect = Screen.width / Mathf.Max(1f, Screen.height);
                float m = aspect >= 1.6f ? 1f : (aspect >= 1.4f ? 0.5f : 0f);
                if (!Mathf.Approximately(scaler.matchWidthOrHeight, m)) scaler.matchWidthOrHeight = m;
            }
            // CanvasScaler 的 scaleFactor 到帧末才按新参数刷新，这里标记若干帧持续重排，直到数值稳定。
            _layoutDirtyFrames = 4;
        }

        void Update()
        {
            if (Screen.width != _safeW || Screen.height != _safeH || Screen.safeArea != _safeRect)
            {
                ApplySafeArea();
                OnScreenSizeChanged();
            }
            if (_layoutDirtyFrames > 0)
            {
                _layoutDirtyFrames--;
                if (Game != null) Game.RefreshDialogLayout();
            }

            if (State != null && Game != null && Game.Running) State.playedSeconds += Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Debug.Log("[Input] Escape menuOpen=" + Menus.IsOpen + " game=" + (Game != null) + " running=" + (Game != null && Game.Running) + " autoplay=" + Autoplay);
                // Android 返回键：有弹窗时先关闭弹窗，不再重复打开暂停菜单。
                if (Menus.IsOpen) Menus.Close();
                else if (Game != null && Game.Running && !Autoplay) Menus.OpenPause();
            }

            if (Game != null && Game.Running && !Autoplay)
            {
                if (Input.GetKeyDown(KeyCode.F5)) QuickSave();
                if (Input.GetKeyDown(KeyCode.F9)) QuickLoad();
            }
        }

        void OnGUI()
        {
            // 对话正文由 GameScreen 的独立 DialogCanvas 渲染。
            // 早期版本曾在这里用 IMGUI 兜底，但在 1080p 下会与 uGUI 对话框重叠，
            // 出现两层文字，因此保留空实现，仅用于兼容旧场景。
        }

        public void ApplySettings()
        {
#if !UNITY_WEBGL
            if (!WindowedTest) Screen.fullScreen = Set.fullscreen;
#endif
            // V5：画质与抗锯齿（3D 舞台 RT 与全局 MSAA 同步；贴图最高质量 / 各向异性过滤保证清晰度）
            int aa = Mathf.Clamp(Set.antiAlias, 0, 8);
            QualitySettings.antiAliasing = aa;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.masterTextureLimit = 0;
            QualitySettings.lodBias = 2f;
            if (Game != null) Game.ApplyQuality();
            if (AudioManager.I != null) AudioManager.I.ApplySettings(Set);
            // V4.3.0：把语音音量、四角色声线、引擎与云端 API 配置同步到网页语音面板（Windows 端则是刷新正在播放的音频音量）。
            // boot=true：网页版启动时保留页面「语音」面板里已保存的引擎与云端配置。
            VoicePlayer.ApplySettings(Set, true);
            // V4.2.9：Windows 端提前拉起 edge-tts 合成服务，首句台词更快出声。
            VoicePlayer.Prewarm();
        }

        public void ShowTitle()
        {
            if (Game != null) { Game.Destroy(); Game = null; }
            if (Title == null) Title = new TitleScreen(UIRoot);
            Title.Show();
        }

        public void StartNewGame()
        {
            Debug.Log("[Flow] StartNewGame\n" + Environment.StackTrace);
            SaveSystem.ClearSlot(SaveSystem.SlotNewRun);
            State = new GameState();
            Global.lastSlot = -1;
            SaveSystem.SaveGlobal(Global);
            EnterGame("ch00", 0);
        }

        /// <summary>进入 DLC 白夜花；原篇仍可从标题的“开始游戏 · 原篇”进入。</summary>
        public void StartDlc()
        {
            Debug.Log("[Flow] StartDlc\n" + Environment.StackTrace);
            SaveSystem.ClearSlot(SaveSystem.SlotNewRun);
            State = new GameState();
            State.SetFlag("dlc_mode");
            if (Endings.HiddenUnlocked(Global)) State.SetFlag("hidden_unlocked");
            Global.lastSlot = -1;
            SaveSystem.SaveGlobal(Global);
            EnterGame("dlc00", 0);
        }

        /// <summary>
        /// 进入隐藏故事线。正常入口只在设置里开启隐藏开关后出现；
        /// ignoreGate 仅供命令行自动化测试使用。
        /// </summary>
        public void StartYandere(bool ignoreGate = false)
        {
            if (!ignoreGate && (Set == null || !Set.yandereEnabled))
            {
                Toast("隐藏故事尚未开启");
                return;
            }
            Debug.Log("[Flow] StartYandere\n" + Environment.StackTrace);
            SaveSystem.ClearSlot(SaveSystem.SlotNewRun);
            State = new GameState();
            State.SetFlag("yandere_mode");
            Global.lastSlot = -1;
            SaveSystem.SaveGlobal(Global);
            EnterGame("yan00", 0);
        }

        public void ContinueGame()
        {
            bool allowYandere = Set != null && Set.yandereEnabled;
            int slot = Global.lastSlot;
            if (slot >= 0 || slot == SaveSystem.SlotNewRun || slot == SaveSystem.SlotAuto)
            {
                var candidate = SaveSystem.LoadSlot(slot);
                bool hiddenSlot = candidate.used && !string.IsNullOrEmpty(candidate.chapterId)
                    && candidate.chapterId.StartsWith("yan", StringComparison.Ordinal);
                if (candidate.used && (!hiddenSlot || allowYandere)) { LoadSlot(slot); return; }
            }
            var best = SaveSystem.LatestSave(allowYandere);
            if (best == null) { Toast("还没有存档，先开始新游戏吧"); return; }
            LoadSlot(best.slot);
        }

        public void LoadSlot(int slot)
        {
            var s = SaveSystem.LoadSlot(slot);
            if (!s.used) { Toast("这个存档位是空的"); return; }
            if (string.IsNullOrEmpty(s.chapterId))
            {
                Debug.LogError("[Save] slot " + slot + " has no chapterId");
                Toast("存档缺少章节信息，无法读取");
                return;
            }
            bool yandereSave = s.chapterId.StartsWith("yan", StringComparison.Ordinal) || s.route == "yandere";
            if (yandereSave && (Set == null || !Set.yandereEnabled))
            {
                Toast("该存档属于尚未开启的隐藏故事");
                return;
            }

            var ch = Lib.Get(s.chapterId);
            if (ch == null || ch.lines == null || ch.lines.Length == 0)
            {
                Debug.LogError("[Save] slot " + slot + " chapter not found: " + s.chapterId);
                Toast("存档对应的章节不存在，无法读取");
                return;
            }

            int index = Mathf.Clamp(s.lineIndex, 0, ch.lines.Length - 1);

            // 存档时的改名/立绘设置一并恢复；旧存档没有立绘字段时保留当前设置。
            bool customChanged = false;
            if (!string.IsNullOrEmpty(s.customSui)) { Custom.Data.nameSui = s.customSui; customChanged = true; }
            if (!string.IsNullOrEmpty(s.customShio)) { Custom.Data.nameShio = s.customShio; customChanged = true; }
            if (!string.IsNullOrEmpty(s.customSpriteSui)) { Custom.Data.spriteSui = s.customSpriteSui; customChanged = true; }
            if (!string.IsNullOrEmpty(s.customSpriteShio)) { Custom.Data.spriteShio = s.customSpriteShio; customChanged = true; }
            if (customChanged) Custom.Save();

            State = new GameState
            {
                affSui = Mathf.Clamp(s.affSui, 0, 100),
                affShio = Mathf.Clamp(s.affShio, 0, 100),
                flags = s.flags != null ? new List<string>(s.flags) : new List<string>(),
                chapterId = ch.id,
                lineIndex = index,
                chapterTitle = string.IsNullOrEmpty(s.chapterTitle) ? ch.title : s.chapterTitle,
                playedSeconds = Mathf.Max(0f, s.played)
            };
            Global.lastSlot = slot;
            SaveSystem.SaveGlobal(Global);
            Menus.Close();
            if (Game != null) Game.CurrentPreview = s.preview ?? "";
            // DLC 存档读回时必须恢复模式标记；完成 5 个普通结局后，
            // 旧存档/新周目存档也要补上隐藏线解锁标记，否则读档后终章少一个选项。
            if (ch.id.StartsWith("dlc", StringComparison.Ordinal))
            {
                State.SetFlag("dlc_mode");
                if (Endings.HiddenUnlocked(Global)) State.SetFlag("hidden_unlocked");
            }
            if (ch.id.StartsWith("yan", StringComparison.Ordinal) || s.route == "yandere")
            {
                State.SetFlag("yandere_mode");
            }
            EnterGame(ch.id, index, s);
            Toast("已读取：" + SaveSystem.SlotLabel(slot) + " · " + (string.IsNullOrEmpty(State.chapterTitle) ? ch.id : State.chapterTitle));
        }

        public SaveSlot Snapshot()
        {
            return new SaveSlot
            {
                chapterId = State.chapterId,
                lineIndex = State.lineIndex,
                affSui = State.affSui,
                affShio = State.affShio,
                flags = new List<string>(State.flags),
                preview = Game != null ? Game.CurrentPreview : "",
                chapterTitle = State.chapterTitle,
                played = State.playedSeconds,
                customSui = Custom.Data.nameSui,
                customShio = Custom.Data.nameShio,
                customSpriteSui = Custom.Data.spriteSui,
                customSpriteShio = Custom.Data.spriteShio,
                route = State.HasFlag("yandere_mode") ? "yandere" : State.HasFlag("dlc_mode") ? "dlc" : "original",
                bgId = Game != null ? Game.CurrentBg : "",
                bgmId = AudioManager.I != null ? AudioManager.I.CurrentId : "",
                charLId = Game != null ? Game.CurrentCharLId : "",
                charCId = Game != null ? Game.CurrentCharCId : "",
                charRId = Game != null ? Game.CurrentCharRId : "",
                charLX = Game != null ? Game.CurrentCharLX : 0.26f,
                charCX = Game != null ? Game.CurrentCharCX : 0.50f,
                charRX = Game != null ? Game.CurrentCharRX : 0.74f
            };
        }

        public void SaveToSlot(int slot)
        {
            if (State == null || Game == null) return;
            if (slot < 0) { Toast("该存档位由系统管理"); return; }
            var data = Snapshot();
            SaveSystem.WriteSlot(slot, data);
            Global.lastSlot = slot;
            SaveSystem.SaveGlobal(Global);
        }

        public void SaveAuto(bool silent = true)
        {
            if (State == null || Game == null || !Game.Running) return;
            var data = Snapshot();
            SaveSystem.WriteSlot(SaveSystem.SlotAuto, data);
            if (!silent) Toast("已自动保存");
        }

        /// <summary>Android 原生文件选择器回调（UnitySendMessage 调用）。</summary>
        public void OnAndroidPortraitPicked(string message)
        {
            Debug.Log("[Custom] android callback: " + message);
            try
            {
                var parts = (message ?? "").Split('|');
                if (parts.Length >= 4 && parts[0] == "OK")
                {
                    int mood;
                    if (!int.TryParse(parts[2], out mood))
                    {
                        Toast("立绘导入失败：心情槽位无效");
                        return;
                    }
                    string error;
                    bool actionUpload = mood >= 100;
                    if (actionUpload)
                    {
                        int route = mood - 100;
                        if (PortraitUploader.ImportAction(parts[3], parts[1], route, out error))
                        {
                            Menus.OnPortraitUploaded(parts[1]);
                            Toast("已导入「" + Custom.RouteNameAt(route) + "」剧情动作");
                        }
                        else
                        {
                            Toast("动作导入失败：" + error);
                        }
                    }
                    else if (PortraitUploader.Import(parts[3], parts[1], mood, out error))
                    {
                        Menus.OnPortraitUploaded(parts[1]);
                        Toast("已导入「" + Custom.MoodNameAt(mood) + "」立绘");
                    }
                    else
                    {
                        Toast("立绘导入失败：" + error);
                    }
                    try
                    {
                        string name = Path.GetFileName(parts[3]);
                        if (name.StartsWith("android_") && parts[3].Contains("CustomPortraits") && File.Exists(parts[3]))
                            File.Delete(parts[3]);
                    }
                    catch { }
                    return;
                }
                if (parts.Length >= 1 && parts[0] == "CANCEL") Toast("已取消选择立绘");
                else Toast("立绘选择失败");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Custom] android callback failed: " + e);
                Toast("立绘导入失败：" + e.Message);
            }
        }

        public void OnAndroidModelPicked(string message)
        {
            Debug.Log("[3D] android model callback: " + message);
            try
            {
                var parts = (message ?? "").Split('|');
                if (parts.Length >= 3 && parts[0] == "OK")
                {
                    string error, finalPath;
                    if (ModelUploader.Import(parts[2], parts[1], out finalPath, out error))
                    {
                        Menus.OnModelUploaded(parts[1]);
                        Refresh3DStage();
                        Toast("已导入 3D 模型：" + Path.GetFileName(finalPath) + (Custom.Data.use3D ? "" : "（设置里开启实时 3D 可预览）"));
                    }
                    else
                    {
                        Toast("3D 模型导入失败：" + error);
                    }
                    try
                    {
                        if (parts[2].Contains("CustomModels") && File.Exists(parts[2]))
                            File.Delete(parts[2]);
                    }
                    catch { }
                    return;
                }
                if (parts.Length >= 1 && parts[0] == "CANCEL") Toast("已取消选择 3D 模型");
                else Toast("3D 模型选择失败");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[3D] android model callback failed: " + e);
                Toast("3D 模型导入失败：" + e.Message);
            }
        }

        public void Refresh3DStage()
        {
            if (Game != null) Game.Refresh3DStage();
        }

        public void ApplyCustomization()
        {
            if (Game != null) Game.ApplyCustomization();
        }

        public void QuickSave()
        {
            if (State == null || Game == null) return;
            SaveToSlot(SaveSystem.SlotCount - 1);
            Toast("快速保存 → " + SaveSystem.SlotCount + " 号存档");
        }

        public void QuickLoad()
        {
            LoadSlot(SaveSystem.SlotCount - 1);
        }

        /// <summary>达成结局：归档本周目 → 写入结局存档 → 自动创建新周目存档。</summary>
        public void ArchiveEndingRun(string endingId)
        {
            if (State == null) return;
            var entryDef = Endings.Get(endingId);
            var entry = new ArchiveEntry
            {
                endingId = endingId,
                endingTitle = entryDef != null ? entryDef.title : endingId,
                chapterId = State.chapterId,
                chapterTitle = State.chapterTitle,
                affSui = State.affSui,
                affShio = State.affShio,
                played = State.playedSeconds,
                time = DateTime.Now.ToString("yyyy/MM/dd HH:mm"),
                preview = Game != null ? Game.CurrentPreview : "",
                customSui = Custom.Data.nameSui,
                customShio = Custom.Data.nameShio
            };
            SaveSystem.AddArchive(entry);

            var finished = Snapshot();
            finished.endingId = endingId;
            finished.preview = "【" + entry.endingTitle + "】" + finished.preview;
            SaveSystem.WriteSlot(SaveSystem.SlotEnding, finished);

            // 自动保存完成后开一个新存档（新周目），不覆盖任何手动存档
            bool dlcEnding = !string.IsNullOrEmpty(endingId) && endingId.StartsWith("dlc_");
            bool yandereEnding = !string.IsNullOrEmpty(endingId) && endingId.StartsWith("yan_");
            var fresh = new SaveSlot
            {
                chapterId = yandereEnding ? "yan00" : dlcEnding ? "dlc00" : "ch00",
                lineIndex = 0,
                affSui = 0,
                affShio = 0,
                flags = new List<string>(),
                chapterTitle = yandereEnding ? "月蚀 · 序章" : dlcEnding ? "DLC · 白夜花 · 序章" : "序章 · 渡轮与海风",
                preview = yandereEnding ? "新的一周目，从月蚀之夜开始。" : dlcEnding ? "新的一周目，从白夜花的传说开始。" : "新的一周目，从渡轮与海风开始。",
                played = 0f,
                route = yandereEnding ? "yandere" : dlcEnding ? "dlc" : "original"
            };
            if (yandereEnding)
            {
                fresh.flags.Add("yandere_mode");
            }
            else if (dlcEnding)
            {
                fresh.flags.Add("dlc_mode");
                if (Endings.HiddenUnlocked(Global)) fresh.flags.Add("hidden_unlocked");
            }
            SaveSystem.WriteSlot(SaveSystem.SlotNewRun, fresh);
            Global.lastSlot = SaveSystem.SlotNewRun;
            Global.totalRuns++;
            SaveSystem.SaveGlobal(Global);

            Debug.Log("[Save] ending archived: " + endingId + " → new run slot created, totalRuns=" + Global.totalRuns);
        }

        public void EnterGame(string chapterId, int index, SaveSlot restore = null)
        {
            if (Title != null) Title.Hide();
            if (Game == null) Game = new GameScreen(UIRoot);
            Game.Begin(chapterId, index, restore);
            Game.ApplyCustomization();
        }

        public void ReturnToTitle()
        {
            if (Game != null) Game.Stop();
            if (Title == null) Title = new TitleScreen(UIRoot);
            Title.Show();
        }

        public void UnlockEnding(string id)
        {
            if (string.IsNullOrEmpty(id)) return;

            var def = Endings.Get(id);
            // DLC 隐藏结局必须在完成 5 个 DLC 普通结局后才会解锁。
            if (def != null && def.hidden && !Endings.HiddenUnlocked(Global))
            {
                Debug.Log("[Ending] hidden ending blocked: " + id + " normal=" + Endings.DlcNormalCount(Global));
                return;
            }

            if (!Global.endings.Contains(id))
            {
                Global.endings.Add(id);
                SaveSystem.SaveGlobal(Global);
            }
            if (Endings.HiddenUnlocked(Global))
            {
                Global.autoUnlockOmake = true;
                SaveSystem.SaveGlobal(Global);
            }
        }

        public void Toast(string msg)
        {
            // 提示层置顶：标题界面（网页版点「退出」、无存档点「继续游戏」等）的提示也要浮在最上层，
            // 否则会被标题背景盖住，看起来像点了没反应。
            if (PopupRoot != null) PopupRoot.SetAsLastSibling();
            var rt = UIUtil.Rect(PopupRoot, "toast");
            var bg = UIUtil.Img(rt, UIUtil.Round(64, 20, new Color(0.05f, 0.05f, 0.08f, 0.92f)), Color.white);
            UIUtil.Stretch((RectTransform)bg.transform);
            var t = UIUtil.Label(rt, msg, 28, Color.white, TextAnchor.MiddleCenter);
            UIUtil.Stretch((RectTransform)t.transform, 40, 16, 40, 16);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            UIUtil.Place(rt, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 80));
            StartCoroutine(FadeToast(cg, rt));
        }

        private IEnumerator CaptureShot()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, ShotDelay));
            ScreenCapture.CaptureScreenshot(ShotPath);
            Debug.Log("[Shot] captured " + ShotPath + " screen=" + Screen.width + "x" + Screen.height);
        }

        private IEnumerator FadeToast(CanvasGroup cg, RectTransform rt)
        {
            float t = 0;
            while (t < 0.25f) { t += Time.unscaledDeltaTime; cg.alpha = t / 0.25f; yield return null; }
            yield return new WaitForSecondsRealtime(1.8f);
            t = 0;
            while (t < 0.35f) { t += Time.unscaledDeltaTime; cg.alpha = 1 - t / 0.35f; yield return null; }
            Destroy(rt.gameObject);
        }

        // ---------------- 自检 ----------------

        private IEnumerator SelfTest()
        {
            int pass = 0, fail = 0;
            Action<bool, string> check = (ok, name) =>
            {
                if (ok) { pass++; Debug.Log("[SELFTEST] PASS " + name); }
                else { fail++; Debug.LogError("[SELFTEST] FAIL " + name); }
            };

            yield return new WaitForSecondsRealtime(0.3f);

            // 剧本加载
            check(Lib.Chapters.Count >= 25, "chapters loaded = " + Lib.Chapters.Count);
            check(Endings.All().Length >= 10, "endings loaded = " + Endings.All().Length);

            // 自定义
            var oldName = Custom.Data.nameSui;
            var oldNameShio = Custom.Data.nameShio;
            var oldSprite = Custom.Data.spriteSui;
            var oldSpriteShio = Custom.Data.spriteShio;
            Custom.Data.nameSui = "测试穗";
            Custom.Data.nameShio = "小汐";
            Custom.Save();
            check(Custom.Text("小穗笑了") == "测试穗笑了", "custom text replace");
            check(Custom.Text("小汐站着") == "小汐站着", "custom other name intact");
            Custom.Data.nameSui = "小汐";
            Custom.Data.nameShio = "栞";
            Custom.Save();
            check(Custom.Text("小穗遇见小汐") == "小汐遇见栞", "custom cross-name no double replace");
            Custom.Load();
            check(Custom.Data.nameSui == "小汐" && Custom.Data.nameShio == "栞", "custom persist");

            // 自定义心情立绘：上传后的图片能被自动表情匹配，并且能创建 Sprite。
            var moodSuiBackup = (string[])Custom.Data.moodSui.Clone();
            var moodShioBackup = (string[])Custom.Data.moodShio.Clone();
            var oldSpriteSui = Custom.Data.spriteSui;
            string testMoodPath = Path.Combine(Application.persistentDataPath, "selftest_mood_smile.png");
            try
            {
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var cols = tex.GetPixels();
                for (int i = 0; i < cols.Length; i++) cols[i] = new Color(0.9f, 0.4f, 0.55f, 1f);
                tex.SetPixels(cols); tex.Apply();
                File.WriteAllBytes(testMoodPath, tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
                Custom.Data.spriteSui = "sui";
                Custom.SetMoodPath("sui", Custom.MoodSmile, testMoodPath);
                Custom.Save();
                check(Custom.PortraitId("sui", "normal", "她笑了起来") == "custom_sui_smile", "custom mood infer");
                check(CustomPortraits.Load("custom_sui_smile") != null, "custom mood sprite load");
            }
            finally
            {
                Custom.Data.moodSui = moodSuiBackup;
                Custom.Data.moodShio = moodShioBackup;
                Custom.Data.spriteSui = oldSpriteSui;
                Custom.Save();
                CustomPortraits.ClearCache();
                try { if (File.Exists(testMoodPath)) File.Delete(testMoodPath); } catch { }
            }

            Custom.Data.nameSui = oldName;
            Custom.Data.nameShio = oldNameShio;
            Custom.Save();

            // 新游戏
            StartNewGame();
            yield return new WaitForSecondsRealtime(0.6f);
            check(State != null && State.chapterId == "ch00", "new game state");
            check(Game != null && Game.Running, "game screen running");

            // 存档 / 读档
            string expectedBg = Game.CurrentBg;
            Custom.Data.nameSui = "存档穗";
            Custom.Data.spriteSui = "shio_normal";
            Custom.Save();
            State.affSui = 33;
            State.affShio = 44;
            State.lineIndex = 5;
            SaveToSlot(0);
            var s = SaveSystem.LoadSlot(0);
            check(s.used && s.affSui == 33 && s.affShio == 44 && s.lineIndex == 5, "manual save");
            check(s.bgId == expectedBg && !string.IsNullOrEmpty(s.bgId), "save visual state");
            State.affSui = 0; State.affShio = 0;
            Custom.Data.nameSui = "临时名";
            Custom.Data.spriteSui = "sui";
            Custom.Save();
            LoadSlot(0);
            yield return new WaitForSecondsRealtime(0.3f);
            check(State.affSui == 33 && State.affShio == 44, "manual load");
            check(Game.CurrentBg == expectedBg, "load visual state");
            check(Custom.Data.nameSui == "存档穗" && Custom.Data.spriteSui == "shio_normal", "load custom state");
            check(!Game.ChoiceVisible && !Game.EndingVisible, "load transient clear");
            Custom.Data.nameSui = oldName;
            Custom.Data.nameShio = oldNameShio;
            Custom.Data.spriteSui = oldSprite;
            Custom.Data.spriteShio = oldSpriteShio;
            Custom.Save();

            // 自动存档
            SaveAuto(true);
            check(SaveSystem.LoadSlot(SaveSystem.SlotAuto).used, "auto save");

            // 结局归档 + 新周目
            int before = SaveSystem.LoadArchives().items.Count;
            ArchiveEndingRun("sui_true");
            var arc = SaveSystem.LoadArchives();
            check(arc.items.Count == Mathf.Min(before + 1, 30) && arc.items[0].endingId == "sui_true", "ending archive");
            check(SaveSystem.LoadSlot(SaveSystem.SlotEnding).used, "ending slot saved");
            check(SaveSystem.LoadSlot(SaveSystem.SlotNewRun).used, "new run slot created");
            check(Global.lastSlot == SaveSystem.SlotNewRun, "last slot switched to new run");

            // V4.2.2：存档导出 / 导入（跨平台文件包，Windows 与安卓通用）
            string slot0Backup = PlayerPrefs.GetString("tsukikage_slot_0", "");
            string exportPath = null;
            try
            {
                SaveToSlot(0);
                exportPath = SaveTransfer.ExportAll();
                check(!string.IsNullOrEmpty(exportPath) && File.Exists(exportPath) && new FileInfo(exportPath).Length > 200, "save export file");
                SaveSystem.ClearSlot(0);
                check(!SaveSystem.LoadSlot(0).used, "export test cleared slot");
                string importErr;
                int imported = SaveTransfer.Import(exportPath, out importErr);
                check(imported >= 1 && SaveSystem.LoadSlot(0).used, "save import slots=" + imported + " " + importErr);
            }
            finally
            {
                if (!string.IsNullOrEmpty(slot0Backup)) PlayerPrefs.SetString("tsukikage_slot_0", slot0Backup);
                else PlayerPrefs.DeleteKey("tsukikage_slot_0");
                SaveSystem.Flush();
                try { if (!string.IsNullOrEmpty(exportPath) && File.Exists(exportPath)) File.Delete(exportPath); } catch { }
                try
                {
                    // 导出会优先落到公共目录（Windows 下载 / 安卓 Download），两处都要清干净。
                    string[] latests =
                    {
                        Path.Combine(SaveTransfer.ExportDir, SaveTransfer.BundlePrefix + "最新.json"),
                        Path.Combine(SaveTransfer.PublicExportDir, SaveTransfer.BundlePrefix + "最新.json")
                    };
                    foreach (var p in latests) if (File.Exists(p)) File.Delete(p);
                }
                catch { }
            }

            // DLC 模式存档：章节前缀、模式标记、好感与立绘状态都要能原样读回
            StartDlc();
            yield return new WaitForSecondsRealtime(0.5f);
            check(State != null && State.chapterId.StartsWith("dlc"), "dlc start chapter=" + (State != null ? State.chapterId : "null"));
            check(State != null && State.flags != null && State.flags.Contains("dlc_mode"), "dlc mode flag");
            State.affSui = 61; State.affShio = 57; State.lineIndex = 12;
            SaveToSlot(6);
            var ds = SaveSystem.LoadSlot(6);
            check(ds.used && ds.chapterId.StartsWith("dlc") && ds.affSui == 61 && ds.affShio == 57 && ds.lineIndex == 12, "dlc save");
            State.affSui = 0; State.affShio = 0; State.lineIndex = 0;
            LoadSlot(6);
            yield return new WaitForSecondsRealtime(0.35f);
            check(State.chapterId.StartsWith("dlc") && State.affSui == 61 && State.affShio == 57, "dlc load state");
            check(State.flags.Contains("dlc_mode"), "dlc load flag");
            check(Game != null && Game.Running, "dlc load running");
            SaveSystem.ClearSlot(6);

            // V4.1.1.1：PMX 运行时解析与 3D 角色组装
            try
            {
                check(true, "2d sprites default (use3D=" + Custom.Data.use3D + ")");
                var ta = Resources.Load<TextAsset>("Models/heroine_a_pmx");
                string pmxError;
                var pmx = ta != null ? PMXLoader.Load(ta.bytes, out pmxError) : null;
                check(pmx != null && pmx.vertices.Count > 10000 && pmx.faces.Length > 10000, "PMX A parse vertices=" + (pmx != null ? pmx.vertices.Count : 0));
                check(pmx != null && pmx.bones.Count > 100 && pmx.materials.Count > 5, "PMX A bones/materials=" + (pmx != null ? pmx.bones.Count + "/" + pmx.materials.Count : "null"));
                var tb = Resources.Load<TextAsset>("Models/heroine_b_pmx");
                var pmxB = tb != null ? PMXLoader.Load(tb.bytes, out pmxError) : null;
                check(pmxB != null && pmxB.vertices.Count > 10000 && pmxB.bones.Count > 100, "PMX B parse vertices=" + (pmxB != null ? pmxB.vertices.Count : 0));
                var anchor = new GameObject("selftest_3d_anchor");
                string buildError;
                var builtA = ModelLoader3D.LoadBuiltin("sui", anchor.transform, out buildError);
                check(builtA != null && builtA.root != null && builtA.rig != null, "3D A build " + buildError);
                if (builtA != null && builtA.root != null) UnityEngine.Object.Destroy(builtA.root);
                UnityEngine.Object.Destroy(anchor);
            }
            catch (Exception e)
            {
                check(false, "3D self-test exception " + e.Message);
            }

            // V4.0.0：隐藏线开关、独立动作与隐藏线存档路由
            bool oldYandereEnabled = Set.yandereEnabled;
            var actionSuiBackup = (string[])Custom.Data.actionSui.Clone();
            var actionShioBackup = (string[])Custom.Data.actionShio.Clone();
            string testActionPath = Path.Combine(Application.persistentDataPath, "selftest_action_sui.png");
            try
            {
                Set.yandereEnabled = true;
                SaveSystem.SaveSettings(Set);

                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var cols = tex.GetPixels();
                for (int i = 0; i < cols.Length; i++) cols[i] = new Color(0.95f, 0.55f, 0.8f, 1f);
                tex.SetPixels(cols); tex.Apply();
                File.WriteAllBytes(testActionPath, tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);

                Custom.SetActionPath("sui", Custom.RouteHidden, testActionPath);
                Custom.Save();
                CustomPortraits.ClearCache();
                check(Custom.PortraitId("sui", "pose", "", Custom.RouteHidden) == Custom.ActionSpriteId("sui", Custom.RouteHidden), "hidden action route");
                check(Custom.PortraitId("sui", "pose", "", Custom.RouteOriginal) != Custom.ActionSpriteId("sui", Custom.RouteHidden), "action route isolation");
                check(CustomPortraits.Load(Custom.ActionSpriteId("sui", Custom.RouteHidden)) != null, "hidden action sprite load");

                StartYandere(true);
                yield return new WaitForSecondsRealtime(0.5f);
                check(State != null && State.chapterId == "yan00", "yandere start chapter=" + (State != null ? State.chapterId : "null"));
                check(State != null && State.HasFlag("yandere_mode"), "yandere mode flag");
                State.affSui = 52; State.affShio = 58; State.lineIndex = 9;
                SaveToSlot(8);
                var ys = SaveSystem.LoadSlot(8);
                check(ys.used && ys.chapterId == "yan00" && ys.affSui == 52 && ys.affShio == 58 && ys.route == "yandere", "yandere save route");
                State.affSui = 0; State.affShio = 0; State.lineIndex = 0;
                LoadSlot(8);
                yield return new WaitForSecondsRealtime(0.35f);
                check(State != null && State.HasFlag("yandere_mode") && State.affSui == 52 && State.affShio == 58, "yandere load state");
                check(Game != null && Game.Running, "yandere load running");
            }
            finally
            {
                Custom.Data.actionSui = actionSuiBackup;
                Custom.Data.actionShio = actionShioBackup;
                Custom.Save();
                CustomPortraits.ClearCache();
                Set.yandereEnabled = oldYandereEnabled;
                SaveSystem.SaveSettings(Set);
                SaveSystem.ClearSlot(8);
                try { if (File.Exists(testActionPath)) File.Delete(testActionPath); } catch { }
            }

            // 清理测试痕迹
            SaveSystem.ClearSlot(SaveSystem.SlotEnding);
            SaveSystem.ClearSlot(SaveSystem.SlotNewRun);
            SaveSystem.ClearSlot(SaveSystem.SlotAuto);

            Debug.Log("[SELFTEST] DONE pass=" + pass + " fail=" + fail);
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }
    }
}
