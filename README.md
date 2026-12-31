# 月影缘结 · 完整工程归档（V5.0.0）

> ## 🎮 [▶ 点开即玩 · 网页版（在线试玩）](https://ii45i454i88.github.io/tsukikage-enmusubi/)
>
> 无需安装、无需下载，电脑 / 平板 / 手机浏览器直接打开。线上为 **V4.3.1** WebGL 版本。
> 游戏内「设置 → 存档管理」支持**导出存档 / 导入存档**，网页版与 Android 版存档互通。
>
> 🇨🇳 **国内镜像（花生壳文件托管，国内线路）**：**https://gicp.fun/s/r3z8t5/** —— 镜像当前为 V4.2.7 网页版构建，最新 V4.3.1 以 GitHub Pages 为准。

《月影缘结》自制 GalGame 的完整开发归档：**游戏源代码 + 游戏资源 + 制作过程文件 + 全部版本发行包**。
覆盖 **V4.0.0 → V5.0.0**（最新，2027-01-01），Windows / WebGL 构建（Android 在 V5 未构建）。

> **V5.0.0 要点**：DLC《白夜花》全篇手写重写并加长（1,383 句 / 29,622 字，33 个选择与 7 个结局不变）；新增小游戏（教妹妹写作业·移植原作引擎、缘结翻牌、红绳猜拳、白麦亭接面包、和她们聊天）；两位女主 Q 版立绘 8 表情可选、逐句动作表情；抗锯齿设置与 3D 舞台 1920×1080；移植《教妹妹写作业》原作的动态题库 / 本地导师 AI / 5 人格 / 4 难度 / AI 评分 / 在线 AI 设置 / 语音识别朗读。

## 快速入口

| 我想…… | 入口 |
|---|---|
| **直接在线玩**（免安装，最新版） | 🌐 **[https://ii45i454i88.github.io/tsukikage-enmusubi/](https://ii45i454i88.github.io/tsukikage-enmusubi/)** |
| **国内镜像在线玩**（国内线路） | 🇨🇳 **https://gicp.fun/s/r3z8t5/** （花生壳文件托管 · 镜像版本 V4.2.7） |
| 下载安装包（Windows / Web / Android） | [Releases](https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases) · 资产清单见 [`VERSIONS.md`](VERSIONS.md) |
| 看攻略（21 个结局达成条件） | [docs/攻略/](docs/攻略/)（Markdown 版，下方有直达链接） |
| 看游戏截图 | [下方截图墙](#游戏截图) · `docs/screenshots/` |
| 看源码 | `source/GameWeb/`（当前 Unity 工程）· `source/Game/`（早期工程） |
| 看制作过程 | `process/scripts/`、`process/logs/` · Release [`archive-v1`](https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/archive-v1) |

## 游戏截图

实机截图（V4.3.1，Windows 版 / 网页版）：

| 标题画面 | 2D 立绘剧情 |
|:---:|:---:|
| ![标题画面](docs/screenshots/01-title.jpg) | ![2D 立绘剧情](docs/screenshots/02-story-2d.jpg) |
| **2D 立绘剧情 · 对话** | **实时 3D 角色模式** |
| ![2D 立绘剧情 · 对话](docs/screenshots/03-story-2d-2.jpg) | ![实时 3D 角色模式](docs/screenshots/04-3d-characters.jpg) |
| **网页版 · 云端 API 语音面板** | **网页版 · 声线选择** |
| ![网页版云端 API 面板](docs/screenshots/05-web-cloud-panel.jpg) | ![网页版声线选择](docs/screenshots/06-web-voices.jpg) |
| **Windows 版 · 云端 API 面板** | **Windows 版 · Qwen Realtime 面板** |
| ![Windows 版云端 API 面板](docs/screenshots/07-win-cloud-panel.jpg) | ![Windows 版 Qwen Realtime 面板](docs/screenshots/08-win-qwen-realtime.jpg) |
| **Windows 版 · 设置界面** | **Windows 版 · 语音面板** |
| ![Windows 版设置界面](docs/screenshots/09-win-settings.jpg) | ![Windows 版语音面板](docs/screenshots/10-win-voice-panel.jpg) |

## 攻略

- **[V4.1.1.2 全剧情攻略 · Markdown](docs/攻略/V4.1.1.2-全剧情攻略.md)** —— 原篇 / DLC《白夜花》/ 隐藏线《月蚀》，**21 个结局**完整达成条件（适用于 V4.0.0 及以后版本）
- **[V4.0.0 完整攻略 · Markdown](docs/攻略/V4.0.0-完整攻略.md)** —— 初版完整线路攻略（含剧情分支图）
- 原件也在 `docs/` 内：`月影缘结-v4.0.0攻略.docx`、`月影缘结-V4.1.1.2-全剧情攻略.docx`、`月影缘结-V4.0.0剧情分支图集.pdf`
- 剧情小说与设定：`月影缘结-全线路小说.docx`、`月影缘结-全线路小说更新域.docx`、`月影缘结-全线路更新域.pdf`、`游戏说明.md`

## 顶层目录

| 顶层目录 | 内容 |
|---|---|
| `source/` | 游戏源代码与工程内资源：Unity 工程、网页语音面板、语音工具、网页模板 |
| `docs/` | 游戏说明、攻略、小说、剧情分支图、各版本版本说明与预览图 |
| `process/` | 制作过程文件：构建/测试脚本（`scripts/`、`tools/`）、构建与测试日志（`logs/`）直接在仓库内；**测试截图（`screenshots/`）与美术/模型中间产物（`artwork/`）体积过大，见下方「归档附件」** |
| `resources/` | 原始 3D 模型源文件（`_models` / `_newmodels`）——**体积过大，见下方「归档附件」** |
| **Releases** | 每个版本的 Windows / Web / Android 发行包（zip / 7z / apk）、版本说明、预览图（资产名统一为 ASCII，如 `Tsukikage-4.3.1-Windows.zip`） |

> 仓库 `main` 分支内约 **650 MB / 2900 文件**（docs / source / process 脚本·日志·工具）。
> 体积最大的过程截图、美术中间产物与模型资源（合计约 1.7 GB）以 zip 附件放在 Release
> **[`archive-v1`](../../releases/tag/archive-v1)（过程素材与模型资源归档）** 中，解压后按目录放回仓库根即可还原：
>
> | 附件 | 还原到 | 内容 |
> |---|---|---|
> | `process-screenshots-shot.zip` | `process/screenshots/shot/` | 游戏过程截图 557 张（486 MB） |
> | `process-screenshots-art.zip` | `process/screenshots/art/` | 过程测试截图 217 张（162 MB） |
> | `process-artwork.zip` | `process/artwork/` | 美术与模型中间产物 30 个子目录 / 1302 个文件（361 MB） |
> | `resources-models.zip` | `resources/models/` | `_models` 模型资源 442 个文件（500 MB） |
> | `resources-newmodels.zip` | `resources/newmodels/` | `_newmodels` 新模型资源 220 个文件（461 MB） |
>
> 另有约 **2.85 GB** 的 15 个版本发行包通过各版本 Release 提供（GitHub 单个文件上限 100 MB，大包只能走 Releases）。
> 说明：上述大体积目录之所以不直接入 git，是因为中国大陆直连 GitHub 的 git 推送链路无法稳定传完 500 MB+ 的 pack（多次中断），改走上传速度更稳定的 Release 附件接口。

---

## 1. 源代码 `source/`

| 目录 | 说明 | 对应版本 |
|---|---|---|
| `source/GameWeb/` | **当前 Unity 工程**（Unity 2022.3.62f3c1）：`Assets/`（脚本、场景、Plugins、`Resources/` 全部内置游戏资源）、`Packages/`、`ProjectSettings/` | V4.2.7 – V4.3.1（当前） |
| `source/Game/` | 早期 Unity 中国版工程（Tuanjie 1.11.2 / 2022.3.62t19）：`Assets/`、`Packages/`、`ProjectSettings/` | V4.0.0 – V4.1.x |
| `source/WebTTS/` | 网页端语音面板（不含 `node_modules`，`npm ci` 可还原）：`src/`（`tts-main.js`、`cosyvoice3.worker.js`、`tts-ui.css`）、`dist/` 构建产物、`voices/` 声线表、`model_local/`、`edge/` | V4.2.7+ |
| `source/VoiceTool/` | 语音工具：`TsukiVoice/` 系统语音兜底朗读器、`EdgeRuntime/`（内嵌 Python + edge_tts 运行环境 + `edge_tts_server.py` 五服务商云端 TTS 本地服务）、`manifest/` 声线清单、`clips/` 预渲染片段、`site/` 网页语音面板构建产物、工具脚本 | V4.2.8+ |
| `source/WebTpl/` | 网页版外壳模板：`index.html`、`style.css`、`pkg_extra/`（使用说明、启动网页版.bat、serve.ps1） | V4.2.7+ |

### `source/GameWeb/Assets/` 速览

- `Scripts/`（27 个 C#）：`GameApp.cs` 主流程与命令行参数；`GameScreen.cs` 剧情画面；`Menus.cs` 设置 / 语音 / 云端 API 面板；`Story.cs` 剧本；`SaveSystem.cs` / `SaveTransfer.cs` 存档与导出互通；`VoicePlayer.cs` / `WebTts.cs` 语音合成、缓存与播放；`CharacterRig.cs` / `PMXModelBuilder.cs` / `GLBLoader.cs` / `OBJLoader.cs` / `PMXLoader.cs` / `CharacterStage3D.cs` / `CharacterAnimator3D.cs` / `ModelLoader3D.cs` / `ModelUploader.cs` / `PortraitUploader.cs` / `CharIdleMotion2D.cs` / `TextureDecoder.cs` / `TitleScreen.cs` / `AudioManager.cs` / `UIUtil.cs` / `Customization.cs` / `Bootstrap.cs` 等
- `Editor/`（9 个 C#）：`BuildScript.cs`（`BuildWindows` / `BuildWebGL` / `BuildAndroid` / `BuildAndroidArm64` 一键构建入口，版本号定义处）、`ActionCheck.cs`、`AxisProbe.cs`、`Preview3D.cs`、`PreviewCompose.cs`、`QuickPose.cs`、`SaveExportCheck.cs`、`UiCheck.cs`、`AndroidDebug.cs`
- `Plugins/`：`WebGL/MoonTTS.jslib`、`Android/AndroidManifest.xml`、`Android/CustomPickerActivity.java`
- `Resources/`：**全部内置游戏资源** —— `BG/` 背景、`Models/` 3D 模型、`Audio/` 音乐音效、`Voice/`（预渲染语音 + `edge_voices.json` 309 条 edge-tts 声线表）、`Fonts/` 字体、`Char/` 2D 立绘（含 AI 重绘表情）、`Story/` 剧本 JSON、`Shaders/` 着色器

### 重新构建（GameWeb）

```
Unity.exe -batchmode -quit -projectPath <GameWeb 路径> -executeMethod Tsukikage.EditorTools.BuildScript.BuildWindows -logFile build_win.log
Unity.exe -batchmode -quit -projectPath <GameWeb 路径> -executeMethod Tsukikage.EditorTools.BuildScript.BuildWebGL   -logFile build_webgl.log
```

需要 Unity 2022.3.62f3c1 及 Android / WebGL Build Support 模块。`Library/`、`Logs/`、`UserSettings/` 为 Unity 生成缓存，未入库（首次打开自动重建）。

---

## 2. 文档 `docs/`

- `游戏说明.md` —— 游戏总说明
- `screenshots/` —— GitHub 页面展示用的 10 张压缩实机截图（JPEG，见[上方截图墙](#游戏截图)）
- `攻略/` —— **Markdown 版攻略**（由 docx 转换，页面内可直接阅读）：
  - [`攻略/V4.1.1.2-全剧情攻略.md`](docs/攻略/V4.1.1.2-全剧情攻略.md)（含 `images/v400-01.png`、`images/v400-02.png` 插图）
  - [`攻略/V4.0.0-完整攻略.md`](docs/攻略/V4.0.0-完整攻略.md)
- 攻略原件：`月影缘结-v4.0.0攻略.docx`、`月影缘结-V4.1.1.2-全剧情攻略.docx`、`月影缘结-V4.0.0剧情分支图集.pdf`
- 小说：`月影缘结-全线路小说.docx`、`月影缘结-全线路小说更新域.docx`、`月影缘结-全线路更新域.pdf`
- `版本说明/<版本>/` —— 每个版本的 `版本说明.txt`、`SHA256.txt` / `校验值.txt`、`网页版使用说明.txt`、3D 模型说明与测试报告
- `预览图/<版本>/` —— V4.2.9 / V4.3.0 / V4.3.1 的实机预览图

---

## 3. 制作过程文件 `process/`

| 目录 | 说明 | 规模 |
|---|---|---|
| `process/scripts/art/` | 制作 `_art/` 目录下的构建、测试、打包、对齐脚本（.py / .mjs / .ps1 / .cjs / .json 等） | 177 个 |
| `process/scripts/root/` | `一键更新网页版.bat` / `一键更新网页版.ps1` | 2 个 |
| `process/tools/` | `_tools`（PMX 解析等）、`_dlc`（DLC 剧本生成脚本）、`_guide`（攻略/分支图生成脚本） | 63 个 |
| `process/logs/` | 构建日志（`root/` 246 个、`_logs/`）与测试运行日志（`art/` 167 个） | 53.3 MB / 458 个 |
| `process/screenshots/` | 开发过程中的测试截图：`art/` 217 张（`_art` 根目录）、`shot/` 557 张（`_shot`）——见 Release `archive-v1` 附件 | 648 MB / 774 张 |
| `process/artwork/` | 美术与模型中间产物、备份：`v42_sprites`、`v427_*`、`v428_*`、`v429_final`、`char_backup_*`、`actions`（动作对照图）、`axis`、`render`、`sprites_raw`、`ettest`、`vm_tts_upload` 等 30 个子目录——见 Release `archive-v1` 附件 | 361 MB / 1302 个文件 |

---

## 4. 原始模型素材 `resources/`（见 Release `archive-v1` 附件）

- `resources/models/` —— `_models/`：`elsa_home`、`elsa_new`、`v42`、`qingque`、`qingque_bare`、`xilian`、`derequina`、`silverwolf`、`huohuo`、`tokini`（`resources-models.zip`）
- `resources/newmodels/` —— `_newmodels/`：`挽昼`、`安魂曲`、`clean`、`xinyue_bingbing`、`lingyuan`（`resources-newmodels.zip`）

（工程内实际使用的模型已转成 Unity 可读格式放在 `source/GameWeb/Assets/Resources/Models/`，这里是原始/中间版本。）

---

## 5. 各版本发行包（GitHub Releases）

每个版本对应一个 Release（tag 为 `v<版本号>`），资产为对应版本的 Windows / Web / Android 发行包与文档。
完整清单（资产名、大小、来源）见 [`VERSIONS.md`](VERSIONS.md)。

| 版本 | 日期 | 主要发行物 |
|---|---|---|
| V4.3.1 | 2026-12-27 | Windows.zip、Web.zip、**Android arm64.apk / armv7.apk**、版本说明、预览图（五家云端 TTS 服务商） |
| V4.3.0 | 2026-12-27 | Windows.zip、Web.zip、版本说明、预览图（云端 API 语音） |
| V4.2.9 | 2026-12-27 | Windows.zip、Web.zip、版本说明、预览图（edge-tts 全声线） |
| V4.2.8 | 2026-12-26 | Windows.zip、Web.zip、版本说明 |
| V4.2.7 | 2026-12-26 | Web.zip、版本说明（AI 重绘立绘、网页 CosyVoice3） |
| V4.2.6 | 2026-12-13 | arm64.apk、armv7.apk、Web.zip、Windows.7z、版本说明 |
| V4.2.5 | 2026-12-12 | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.2.4 | — | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.2.3 | — | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.2.2 | — | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.2.1 | 2026-12-12 | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.2 | 2026-12-11 | Windows.7z、arm64.apk、armv7.apk、SHA256 |
| V4.1.1.2 | — | Android arm64-v8a / armeabi-v7a APK、Windows 最高压缩 7z、攻略与说明 |
| V4.1.1.1 | — | Android arm64-v8a / armeabi-v7a APK、Windows 最高压缩 7z、说明文档 |
| V4.0.0 | 2026-12-09 | 7z 整包、Windows.zip、Android APK、剧情分支图、版本说明 |

---

## 6. 未收录的内容（可本地重新生成，均为缓存/中间产物/第三方安装包）

| 未收录 | 大小 | 原因 |
|---|---|---|
| `GameWeb/Library`、`Game/Library` | 966 MB + 4.6 GB | Unity 导入缓存，打开工程自动重建 |
| `_setup/` | 2.66 GB | Android SDK / NDK / JDK / cmdline-tools 第三方安装包（与游戏源码无关，可从官网重新下载） |
| `_art/edge_*_profile` 等 Edge 浏览器测试配置 | ~5 GB | 自动化测试用浏览器缓存 |
| `WebTTS/node_modules` | 150 MB | `npm ci` 由 `package.json` 还原 |
| `Build_*`、`Build_Android*`、`Build_WebGL_*`、`Build_Win_*` | 数 GB | 构建输出目录；对应发布包已在 Releases。其中解包后的 Windows 构建含 `resources.assets.resS`（约 112–125 MB），超过 GitHub 单文件 100 MB 限制 |
| `WebPkg_*`、`_stage_*`、`Release/`、`adeo/` | — | 打包中间目录 / 早期解包目录 |
| `_shot` 之外的多余截图、Edge/浏览器 profile 日志（`web_edge*.log`）、`hsk_host_*.log` | — | 与开发过程无关的临时文件，或含临时托管凭据（已排除） |

---

## 7. 相关仓库

- 网页版在线游玩（GitHub Pages，Brotli 版 WebGL）：https://github.com/ii45i454i88/tsukikage-enmusubi
- V4.2.6 发行包仓库：https://github.com/ii45i454i88/tsukikage-enmusubi-v4.2.6
- 本仓库（完整工程归档）：https://github.com/ii45i454i88/tsukikage-enmusubi-full

---

## 8. 脱敏说明

归档前对过程日志做了自动脱敏，以下内容已替换为 `<REDACTED>`，不会进入仓库：

- 日志里打印的环境变量 `DOUBAO_OFFICE_*`（含 access token / CLI token）的值
- 调试命令行参数 `-cloudkey=...` 的值（都是本地 mock 测试用的假 key）

游戏本体（`source/`、`docs/`、`resources/`）不包含任何 API Key；云端 TTS 的 Key 由玩家在游戏内自行填写。