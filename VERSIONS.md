# 各版本发行包清单（GitHub Releases）

每个版本对应一个 Release（tag 为 `v<版本号>`），下表列出各 Release 的资产文件名与大小。
下载入口：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases

> 附件说明：GitHub 的 Release 附件名只保留 ASCII 字符，中文原名会被截断，因此附件统一命名为 `Tsukikage-<版本>-<类型>.<后缀>`。
> 另外还有 1 个**非发行包**的附件 Release：`archive-v1`（过程素材与模型资源归档 zip），见文末。

## v5.1.0 · 月影缘结 V5.1.0（默认Q版 · 显示模式三态 · 设置内改名 · 本地AI办事 · 原作陪伴AI）

> Android 未构建；WebGL 线上（GitHub Pages）已更新到 V5.1.0。
| 资产 | 大小 | sha256 |
|---|---|---|
| 月影缘结-V5.1.0-Windows.zip | 96,121,088 字节 | 526adc9fe4bf2c21fba9cc2b42589d827aa30dc9158a151d56a1f74b45db2800 |
| 月影缘结-V5.1.0-Web.zip（含 CosyVoice3 按需拉取引擎） | 81,039,618 字节 | 6064259219a717f489b1614ffe71711d3438c0756647740ee3b2fc4c646c26f1 |

## v5.0.0 · 月影缘结 V5.0.0（DLC 重写加长 · 小游戏合集 · 移植原作作业引擎）

> 说明：V5.0.0 按用户要求未构建 Android；Release 附件（如未创建）可从本地 D://unity//月影缘结-V5.0.0 获取。
> Windows 与网页版均包含：DLC 17 个剧本手写重写并加长（1,383 句 / 29,622 字，33 选择与 7 结局不变）、
> 小游戏（教妹妹写作业·移植原作引擎 / 缘结翻牌 / 红绳猜拳 / 白麦亭接面包 / 和她们聊天）、
> Q 版立绘 8 表情、逐句动作表情、抗锯齿设置、3D 舞台 1920×1080、本地情绪聊天模型、原作 AI 设置与语音识别朗读。

| 资产 | 大小 | 备注 |
|---|---|---|
| 月影缘结-V5.0.0-Windows.zip（r3，默认Q版/显示模式/改名/作业入口原版/原作陪伴AI） | 96,120,484 字节 | 491 个文件，sha256 ec67eb73388f6ce21f2886968d6798b1b6f1f8deb8c9024bbd1db3b7195595b8 |
| 月影缘结-V5.0.0-Web.zip（r2） | 69,427,308 字节 | 25 个文件，sha256 032a20068f7d79b2e890920f628251c82c049d1cad768f5ead7d15a01e5fea14 |
| 版本说明.txt | 10 KB | docs/版本说明/V5.0.0/版本说明.txt |

网页版线上（GitHub Pages）已更新到 V5.0.0（Build_WebGL_500 + tts 面板），提交 af75716。

## v4.3.1 · 月影缘结 V4.3.1

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.3.1

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.3.1-Windows.zip` | 90.5 MB | 月影缘结-V4.3.1-Windows.zip |
| `Tsukikage-4.3.1-Web.zip` | 65 MB | 月影缘结-V4.3.1-Web.zip |
| `Tsukikage-4.3.1-Android-arm64.apk` | 67.1 MB | 月影缘结-V4.3.1-arm64.apk（Android arm64-v8a · IL2CPP） |
| `Tsukikage-4.3.1-Android-armv7.apk` | 74.7 MB | 月影缘结-V4.3.1-armv7.apk（Android armeabi-v7a · Mono2x） |
| `Tsukikage-4.3.1-ReleaseNotes.txt` | 11 KB | 版本说明.txt |
| `Tsukikage-4.3.1-Preview.zip` | 6.5 MB | 月影缘结-V4.3.1-预览图.zip |

> Android 两包为 V4.3.1 补打包（versionCode 431 / versionName 4.3.1，minSdk 24 / targetSdk 34），与 Windows / Web 同源于 `source/GameWeb` 工程；
> 构建脚本 `BuildScript.BuildAndroid` / `BuildAndroidArm64`，输出目录 `Build_Android_431` / `Build_Android_arm64_431`。
> 另：线上网页版 GitHub Pages（https://ii45i454i88.github.io/tsukikage-enmusubi/）已更新为 V4.3.1 构建（Build_WebGL_431 + `tts/` 网页语音面板）。

## v4.3.0 · 月影缘结 V4.3.0

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.3.0

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.3.0-Windows.zip` | 90.5 MB | 月影缘结-V4.3.0-Windows.zip |
| `Tsukikage-4.3.0-Web.zip` | 65 MB | 月影缘结-V4.3.0-Web.zip |
| `Tsukikage-4.3.0-ReleaseNotes.txt` | 7 KB | 版本说明.txt |
| `Tsukikage-4.3.0-Preview.zip` | 3.1 MB | 月影缘结-V4.3.0-预览图.zip |

## v4.2.9 · 月影缘结 V4.2.9

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.9

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.9-Windows.zip` | 90.4 MB | 月影缘结-V4.2.9-Windows.zip |
| `Tsukikage-4.2.9-Web.zip` | 64.9 MB | 月影缘结-V4.2.9-Web.zip |
| `Tsukikage-4.2.9-ReleaseNotes.txt` | 11 KB | 版本说明.txt |
| `Tsukikage-4.2.9-Preview.zip` | 2.1 MB | 月影缘结-V4.2.9-预览图.zip |

## v4.2.8 · 月影缘结 V4.2.8

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.8

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.8-Windows.zip` | 78.1 MB | 月影缘结-V4.2.8-Windows.zip |
| `Tsukikage-4.2.8-Web.zip` | 75.7 MB | 月影缘结-V4.2.8-Web.zip |
| `Tsukikage-4.2.8-ReleaseNotes.txt` | 22 KB | 版本说明.txt |

## v4.2.7 · 月影缘结 V4.2.7

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.7

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.7-Web.zip` | 75.3 MB | 月影缘结-V4.2.7-Web.zip |
| `Tsukikage-4.2.7-ReleaseNotes.txt` | 9 KB | 版本说明.txt |

## v4.2.6 · 月影缘结 V4.2.6

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.6

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.6-Android-arm64.apk` | 67.7 MB | 月影缘结-V4.2.6-arm64.apk |
| `Tsukikage-4.2.6-Android-armv7.apk` | 75.3 MB | 月影缘结-V4.2.6-armv7.apk |
| `Tsukikage-4.2.6-Web.zip` | 63.3 MB | 月影缘结-V4.2.6-Web.zip |
| `Tsukikage-4.2.6-Windows.7z` | 61.4 MB | 月影缘结-V4.2.6-Windows.7z |
| `Tsukikage-4.2.6-ReleaseNotes.txt` | 9 KB | 版本说明.txt |

## v4.2.5 · 月影缘结 V4.2.5

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.5

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.5-Windows.7z` | 61.4 MB | 月影缘结-V4.2.5-Windows.7z |
| `Tsukikage-4.2.5-Android-arm64.apk` | 67.7 MB | 月影缘结-V4.2.5-arm64.apk |
| `Tsukikage-4.2.5-Android-armv7.apk` | 75.3 MB | 月影缘结-V4.2.5-armv7.apk |
| `Tsukikage-4.2.5-ReleaseNotes.txt` | 3 KB | 版本说明.txt |
| `Tsukikage-4.2.5-SHA256.txt` | 0 KB | SHA256.txt |

## v4.2.4 · 月影缘结 V4.2.4

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.4

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.4-Android-arm64.apk` | 67.5 MB | 月影缘结-V4.2.4-arm64.apk |
| `Tsukikage-4.2.4-Android-armv7.apk` | 75.1 MB | 月影缘结-V4.2.4-armv7.apk |
| `Tsukikage-4.2.4-Windows.7z` | 61.4 MB | 月影缘结-V4.2.4-Windows.7z |
| `Tsukikage-4.2.4-ReleaseNotes.txt` | 4 KB | 版本说明.txt |
| `Tsukikage-4.2.4-SHA256.txt` | 0 KB | SHA256.txt |

## v4.2.3 · 月影缘结 V4.2.3

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.3

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.3-Android-arm64.apk` | 67.4 MB | 月影缘结-V4.2.3-arm64.apk |
| `Tsukikage-4.2.3-Android-armv7.apk` | 75 MB | 月影缘结-V4.2.3-armv7.apk |
| `Tsukikage-4.2.3-Windows.7z` | 59.8 MB | 月影缘结-V4.2.3-Windows.7z |
| `Tsukikage-4.2.3-ReleaseNotes.txt` | 2 KB | 版本说明.txt |
| `Tsukikage-4.2.3-SHA256.txt` | 0 KB | SHA256.txt |

## v4.2.2 · 月影缘结 V4.2.2

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.2

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.2-Android-arm64.apk` | 67.4 MB | 月影缘结-V4.2.2-arm64.apk |
| `Tsukikage-4.2.2-Android-armv7.apk` | 75 MB | 月影缘结-V4.2.2-armv7.apk |
| `Tsukikage-4.2.2-Windows.7z` | 59.8 MB | 月影缘结-V4.2.2-Windows.7z |
| `Tsukikage-4.2.2-ReleaseNotes.txt` | 2 KB | 版本说明.txt |
| `Tsukikage-4.2.2-SHA256.txt` | 0 KB | SHA256.txt |

## v4.2.1 · 月影缘结 V4.2.1

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2.1

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2.1-Android-arm64.apk` | 67.4 MB | 月影缘结-V4.2.1-arm64.apk |
| `Tsukikage-4.2.1-Android-armv7.apk` | 75 MB | 月影缘结-V4.2.1-armv7.apk |
| `Tsukikage-4.2.1-Windows.7z` | 59.8 MB | 月影缘结-V4.2.1-Windows.7z |
| `Tsukikage-4.2.1-ReleaseNotes.txt` | 2 KB | 版本说明.txt |
| `Tsukikage-4.2.1-SHA256.txt` | 0 KB | SHA256.txt |

## v4.2 · 月影缘结 V4.2

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.2

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.2-Android-arm64.apk` | 66.7 MB | 月影缘结-V4.2-arm64.apk |
| `Tsukikage-4.2-Android-armv7.apk` | 74.3 MB | 月影缘结-V4.2-armv7.apk |
| `Tsukikage-4.2-Windows.7z` | 60.1 MB | 月影缘结-V4.2-Windows.7z |
| `Tsukikage-4.2-ReleaseNotes.txt` | 3 KB | 版本说明.txt |
| `Tsukikage-4.2-SHA256.txt` | 0 KB | SHA256.txt |

## v4.1.1.2 · 月影缘结 V4.1.1.2

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.1.1.2

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.1.1.2-Android-arm64-v8a.apk` | 62.3 MB | 月影缘结-V4.1.1.2-arm64-v8a.apk |
| `Tsukikage-4.1.1.2-Android-armeabi-v7a.apk` | 69.9 MB | 月影缘结-V4.1.1.2-armeabi-v7a.apk |
| `Tsukikage-4.1.1.2-Windows.7z` | 59.4 MB | 月影缘结-V4.1.1.2-Windows-最高压缩.7z |
| `Tsukikage-4.1.1.2-ReleaseNotes.txt` | 7 KB | 版本说明.txt |
| `Tsukikage-4.1.1.2-Walkthrough.docx` | 49 KB | 月影缘结-V4.1.1.2-全剧情攻略.docx |
| `Tsukikage-4.1.1.2-3DModelNotes.docx` | 3.2 MB | 月影缘结-V4.1.1.2-3D模型适配说明.docx |
| `Tsukikage-4.1.1.2-SkeletonAnimTestReport.txt` | 11 KB | 3D骨骼动画测试报告.txt |

## v4.1.1.1 · 月影缘结 V4.1.1.1

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.1.1.1

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.1.1.1-Android-arm64-v8a.apk` | 60.8 MB | 月影缘结-V4.1.1.1-arm64-v8a.apk |
| `Tsukikage-4.1.1.1-Android-armeabi-v7a.apk` | 69.9 MB | 月影缘结-V4.1.1.1-armeabi-v7a.apk |
| `Tsukikage-4.1.1.1-Windows.7z` | 59.4 MB | 月影缘结-V4.1.1.1-Windows-最高压缩.7z |
| `Tsukikage-4.1.1.1-ReleaseNotes.txt` | 8 KB | 版本说明.txt |
| `Tsukikage-4.1.1.1-3DFeatureNotes.docx` | 40 KB | 月影缘结-V4.1.1.1-3D模型功能说明.docx |
| `Tsukikage-4.1.1.1-3DModelNotes-revised.docx` | 42 KB | 月影缘结-V4.1.1.1-3D模型适配说明（修订版）.docx |
| `Tsukikage-4.1.1.1-SkeletonAnimTestReport.txt` | 10 KB | 3D骨骼动画测试报告.txt |

## v4.0.0 · 月影缘结 V4.0.0

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/v4.0.0

| 资产文件 | 大小 | 原文件名 |
|---|---|---|
| `Tsukikage-4.0.0-All.7z` | 201.5 MB | 月影缘结-Ver4.0.0.7z |
| `Tsukikage-4.0.0-Windows.zip` | 75.3 MB | 月影缘结-Ver4.0.0-Windows.zip |
| `Tsukikage-4.0.0-Android.apk` | 63.1 MB | 月影缘结-Ver4.0.0-Android.apk |
| `Tsukikage-4.0.0-ReleaseNotes.txt` | 6 KB | 版本说明.txt |
| `Tsukikage-4.0.0-Checksums.txt` | 0 KB | 校验值.txt |
| `Tsukikage-4.0.0-StoryBranchCharts.pdf` | 3.2 MB | 月影缘结-V4.0.0剧情分支图集.pdf |

## archive-v1 · 过程素材与模型资源归档（非发行包）

Release 页面：https://github.com/ii45i454i88/tsukikage-enmusubi-full/releases/tag/archive-v1

| 资产文件 | 大小 | 解压后还原到 | 内容 |
|---|---|---|---|
| `process-screenshots-shot.zip` | 478 MB | `process/screenshots/shot/` | 游戏过程截图 557 张 |
| `process-screenshots-art.zip` | 162.2 MB | `process/screenshots/art/` | 过程测试截图 217 张 |
| `process-artwork.zip` | 303 MB | `process/artwork/` | 美术与模型中间产物 30 个子目录 / 1302 个文件 |
| `resources-models.zip` | 386.1 MB | `resources/models/` | `_models` 模型源文件 442 个 |
| `resources-newmodels.zip` | 351.6 MB | `resources/newmodels/` | `_newmodels` 模型源文件 220 个 |

