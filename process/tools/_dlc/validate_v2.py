# -*- coding: utf-8 -*-
"""DLC 剧本静态校验：章节、标签、跳转、结局、选择数、扣好感选项。"""
import json, os, re, sys
from collections import Counter

ROOT = r"D:\galagame\Game\Assets\Resources\Story"
ENDINGS = json.load(open(os.path.join(ROOT, "endings.json"), encoding="utf-8-sig"))
if isinstance(ENDINGS, dict):
    ENDINGS = ENDINGS.get("endings", ENDINGS)
END_IDS = {e["id"] for e in ENDINGS}

names = [x.strip() for x in open(os.path.join(ROOT, "index.txt"), encoding="utf-8-sig") if x.strip()]
chapters = {}
for n in names:
    with open(os.path.join(ROOT, n + ".json"), encoding="utf-8-sig") as f:
        chapters[n] = json.load(f)

labels = {}
errors = []
for cid, ch in chapters.items():
    for i, line in enumerate(ch.get("lines", [])):
        lab = line.get("label")
        if lab:
            if lab in labels:
                errors.append(f"duplicate label {lab} in {cid} and {labels[lab]}")
            labels[lab] = (cid, i)

text_count = 0
choice_count = 0
neg_choices = 0
for cid, ch in chapters.items():
    for line in ch.get("lines", []):
        if line.get("text"):
            text_count += 1
        if line.get("gotoLabel") and line["gotoLabel"] not in labels:
            errors.append(f"{cid}: missing gotoLabel {line['gotoLabel']}")
        if line.get("choice"):
            choice_count += 1
            for opt in line["choice"]:
                if opt.get("gotoLabel") and opt["gotoLabel"] not in labels:
                    errors.append(f"{cid}: missing choice target {opt['gotoLabel']}")
                if opt.get("affSui", 0) < 0 or opt.get("affShio", 0) < 0:
                    neg_choices += 1
                req = opt.get("require", "")
                if req:
                    for part in req.split("&&"):
                        part = part.strip()
                        if part.startswith("flag:"):
                            continue
                        m = re.fullmatch(r"(sui|shio)\s*>=\s*(-?\d+)", part)
                        if not m:
                            errors.append(f"{cid}: bad require {req}")
        if line.get("end") and line["end"] not in END_IDS:
            errors.append(f"{cid}: missing ending {line['end']}")

# 每条路线从 dlc00 到 end 的最短选择数：共通 8 章 + 终章 1 + 路线 1
common_choices = sum(1 for cid in [f"dlc0{i}" for i in range(8)] for l in chapters[cid]["lines"] if l.get("choice"))
final_choices = sum(1 for l in chapters["dlc08"]["lines"] if l.get("choice"))
route_choices = {k: sum(1 for l in chapters["dlc_route_" + k]["lines"] if l.get("choice")) for k in ("sui", "shio", "yuri_good", "yuri_bad", "leave", "alone", "true")}
print("chapters", len(chapters), "labels", len(labels))
print("text", text_count, "choice nodes", choice_count, "negative options", neg_choices)
print("common choice nodes", common_choices, "final", final_choices, "route", route_choices)
print("route playthrough choices ~", common_choices + final_choices + 1 + 1)
print("endings", len(ENDINGS), "dlc normal", sum(1 for e in ENDINGS if e.get("category") == "dlc" and not e.get("hidden")), "hidden", sum(1 for e in ENDINGS if e.get("hidden")))
print("errors", len(errors))
for e in errors[:40]:
    print(" -", e)
