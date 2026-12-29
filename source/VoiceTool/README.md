# VoiceTool · V4.2.8 语音工程（CosyVoice3 预渲染 / 情绪清单）

本目录是把「每一句台词都用 CosyVoice3 的芭芭拉 / 哥伦比娅 / 派蒙三条声线、带情绪地朗读」落地的工具链。
网页版在浏览器里**运行时**按需推理；Windows 版播放**预先渲染**好的音频（本目录产物），没渲染到的句子由随包的 `TsukiVoice.exe`（系统中文语音 + 情绪/声线语速音高）兜底。

## 为什么没有全量预渲染（实测数据）

| 项目 | 数值 |
| --- | --- |
| 剧本文件 | 56 个 JSON |
| 带文本的台词行 | 26,721 句（旁白 11,290 / 小穗 5,182 / 悠 4,960 / 小汐 4,868 / 其他 421） |
| 去重后（who+text） | 14,734 句，337,920 字；全量 620,598 字 |
| 成品音频估算 | 全量约 40 小时（按 4.3 字/秒） |
| 本机实测渲染速度 | 每句约 106～255 秒（i7-8550U + Radeon 530 2GB，WebGPU，10 步 DiT；短句 ~106s，长句 ~255s） |
| 全量预渲染所需时间 | 去重后 14,734 句 × 约 150 秒 ≈ **256 天**（单机 7×24 不停） |
| WAV 体积估算 | 24kHz 16bit 单声道 ≈ 172MB/小时 → 全量约 6.9GB |

所以本次交付：**内置可承担的首批 CosyVoice3 预渲染样本** + 完整情绪/声线清单 + 一键续渲脚本 + 运行时兜底。
在更强的显卡机器（如 RTX 4070 级以上，每句约数秒）上，可以直接用同一套脚本把 `manifest/voice_jobs.jsonl` 全部渲完，再跑 `pack_voice_bank.py` 重新打包 Windows 版即可，无需改任何游戏代码。

## 文件说明

| 文件 | 用途 |
| --- | --- |
| `voice_manifest.py` | 扫描 `GameWeb/Assets/Resources/Story/*.json` → 每句推断情绪（剧本 emo 字段优先，其次文本关键词，其次上下文）→ 输出 `manifest/voice_jobs.jsonl`（去重 14,734 条任务）、`manifest/voice_lines.jsonl`（逐句 26,721 条）、`manifest/voice_stats.json` |
| `render_batch.mjs` | 批量预渲染器：Node 起本地静态站点 + 无头 Edge（CDP 9336，复用 `_art/edge_tts_profile` 里的模型缓存）→ 调用 `TsukiTTS._synth(text, cosyId, instruct)` → 写 24kHz 单声道 16bit WAV 到 `clips/` 并更新 `clips/index.json`；自动跳过已有条目，可断点续渲 |
| `clips/` | 已渲染的 wav 与 `index.json`（键 = `声线短名|sha1(who+"|"+text)[:16]`） |
| `pack_voice_bank.py` | 把 `clips/` 同步进 Unity 工程 `Assets/Resources/Voice/`（wav + `index.json` 并行数组版，供 `JsonUtility` 读取）；`--prune` 可清理不在索引里的旧 wav |
| `TsukiVoice/TsukiVoice.cs` → `TsukiVoice.exe` | Windows 兜底朗读器（.NET Framework System.Speech，32 位编译以使用系统全部中文语音；SSML 调音高、Rate 调语速、Volume 调音量） |
| `site/` | `selftest.html` + `tts` 联接（指向 `WebTTS/dist`），供渲染器与面板自检复用 |
| `probe.mjs` / `voice_panel_check.mjs` | CDP 状态探测 / 语音面板自检 |

## 声线与默认映射

| 短名 | CosyVoice3 声线 id | 说明 | 默认分配给 |
| --- | --- | --- | --- |
| `barbara` | `hydro_083` | 芭芭拉 | 小穗、其他角色 |
| `columbia` | `hydro_022` | 哥伦比娅 | 悠、旁白 |
| `paimon` | `paimon` | 派蒙 | 小汐 |

游戏内「设置 → 声线设置」/ 网页「语音」面板可把 小穗 / 悠 / 小汐 / 旁白 任一角色改选为三条中的任意一条。

## 情绪体系

`happy` 开心明快 · `gentle` 温柔柔和（旁白默认）· `shy` 害羞轻声 · `sad` 难过失落 · `surprise` 惊讶 · `angry` 有点生气 · `neutral` 自然口语。
`voice_manifest.py`（Python）、`VoicePlayer.cs`（C#）、`tts-main.js`（JS）三处规则保持一致。

## 续渲步骤（更强机器 / 后续版本）

```powershell
# 1) 重新生成清单（可选）
python D:\galagame\VoiceTool\voice_manifest.py
# 2) 批量渲染全部剩余句子（示例：先跑前 500 句；不加 --limit 则全部；可随时 Ctrl+C，下次自动跳过已完成）
& "D:\Program Files\notejs\node.exe" D:\galagame\VoiceTool\render_batch.mjs `
    --jobs D:\galagame\VoiceTool\manifest\voice_jobs.jsonl `
    --out  D:\galagame\VoiceTool\clips --limit 500
# 3) 打进 Unity 工程并重新构建 Windows 版
python D:\galagame\VoiceTool\pack_voice_bank.py
```

注意：`voice_jobs.jsonl` 里的默认声线是「小穗=芭芭拉 / 悠=哥伦比娅 / 小汐=派蒙 / 旁白=哥伦比娅」。
玩家若在游戏里给某角色换了别的声线，该角色的预渲染片段键（`声线|hash`）对不上，会走系统语音兜底——这是刻意设计，保证「换声线立刻生效」。