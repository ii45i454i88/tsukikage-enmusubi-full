# -*- coding: utf-8 -*-
"""把 VoiceTool/clips 里由 CosyVoice3 预渲染好的台词打进 Unity 工程 Resources/Voice。
- 复制 *.wav → GameWeb/Assets/Resources/Voice/
- 生成 Resources/Voice/index.json：{"keys":["<voice>|<hash16>",...],"files":["<voice>_<hash16>",...]}
  （与 VoicePlayer.cs 中 Hash16(who+"|"+text) 的规则一致）
- 生成 clips/clips_manifest.json 供版本说明使用。
用法: python pack_voice_bank.py [--prune]
"""
import json, os, sys, shutil, glob, struct

CLIPS = r"D:\galagame\VoiceTool\clips"
DEST = r"D:\galagame\GameWeb\Assets\Resources\Voice"
os.makedirs(DEST, exist_ok=True)

idx_path = os.path.join(CLIPS, "index.json")
index = json.load(open(idx_path, encoding="utf-8")) if os.path.exists(idx_path) else {"clips": {}}
clips = index.get("clips", {})

keep = set()
keys, files, manifest = [], [], []
for k, v in sorted(clips.items()):
    wav = os.path.join(CLIPS, v + ".wav")
    if not os.path.exists(wav):
        print("skip missing", wav); continue
    dst = os.path.join(DEST, v + ".wav")
    shutil.copyfile(wav, dst)
    raw = open(wav, "rb").read()
    # 读 wav 头里的采样率与 data 大小估算时长
    sr = struct.unpack("<I", raw[24:28])[0] if len(raw) > 44 else 24000
    data_len = struct.unpack("<I", raw[40:44])[0] if len(raw) > 44 else 0
    sec = round(data_len / 2.0 / max(1, sr), 2)
    keys.append(k); files.append(v); keep.add(v + ".wav")
    manifest.append({"key": k, "file": v + ".wav", "sec": sec, "bytes": len(raw)})

json.dump({"version": "4.2.8", "keys": keys, "files": files},
          open(os.path.join(DEST, "index.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
json.dump({"count": len(manifest), "clips": manifest}, open(os.path.join(CLIPS, "clips_manifest.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

if "--prune" in sys.argv:
    for p in glob.glob(os.path.join(DEST, "*.wav")):
        if os.path.basename(p) not in keep:
            os.remove(p); print("pruned", p)

total = sum(m["bytes"] for m in manifest); secs = sum(m["sec"] for m in manifest)
print("packed clips=%d total=%.2f MB audio=%.1f s" % (len(manifest), total / 1048576.0, secs))
for m in manifest:
    print("  ", m["file"], m["sec"], "s", m["bytes"])