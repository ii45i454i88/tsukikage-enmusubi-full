# -*- coding: utf-8 -*-
"""把云主机双实例渲染回来的 clips_w / clips_w2 合并进 D:\galagame\VoiceTool\clips。"""
import json, os, shutil, sys

CLIPS = r"D:\galagame\VoiceTool\clips"
SRC_ROOT = r"D:\galagame\_art\clips_cloud"
idx_path = os.path.join(CLIPS, "index.json")
index = json.load(open(idx_path, encoding="utf-8"))
local = index.get("clips", {})
backup = os.path.join(CLIPS, "index_before_cloud.json")
if not os.path.exists(backup):
    shutil.copyfile(idx_path, backup)
before = len(local)
added, skipped = [], []
for d in ("clips_w", "clips_w2"):
    p = os.path.join(SRC_ROOT, d, "index.json")
    if not os.path.exists(p):
        continue
    j = json.load(open(p, encoding="utf-8"))
    for k, v in j.get("clips", {}).items():
        wav = os.path.join(SRC_ROOT, d, v + ".wav")
        if not os.path.exists(wav):
            skipped.append((k, "missing wav")); continue
        if k in local:
            skipped.append((k, "dup")); continue
        shutil.copyfile(wav, os.path.join(CLIPS, v + ".wav"))
        local[k] = v
        added.append((k, v, os.path.getsize(wav)))
index["clips"] = dict(sorted(local.items()))
json.dump(index, open(idx_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("before=%d added=%d dup/skip=%d total=%d" % (before, len(added), len(skipped), len(local)))
for k, v, b in added:
    print("  +", k, v, b)
for s in skipped:
    print("  skip", s)