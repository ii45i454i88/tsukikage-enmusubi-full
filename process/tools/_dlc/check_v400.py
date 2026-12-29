# -*- coding: utf-8 -*-
"""V4.0.0 剧本静态审计：原篇/DLC/隐藏线标签、结局、资源、可达性与选择。"""
import json, os, collections, sys

STORY = r"D:\galagame\Game\Assets\Resources\Story"
ROOT = r"D:\galagame\Game\Assets\Resources"
BG = os.path.join(ROOT, "BG")
CHAR = os.path.join(ROOT, "Char")
AUDIO = os.path.join(ROOT, "Audio")

ids = [l.strip() for l in open(os.path.join(STORY, "index.txt"), encoding="utf-8") if l.strip()]
errors, warns = [], []
def err(m): errors.append(m)
def warn(m): warns.append(m)

chapters = {}
for cid in ids:
    p = os.path.join(STORY, cid + ".json")
    if not os.path.isfile(p):
        err("missing chapter " + cid); continue
    try: chapters[cid] = json.load(open(p, encoding="utf-8"))
    except Exception as e: err("json %s: %s" % (cid, e))

bg = {os.path.splitext(f)[0] for f in os.listdir(BG) if f.endswith(".png")}
ch = {os.path.splitext(f)[0] for f in os.listdir(CHAR) if f.endswith(".png")}
audio = {os.path.splitext(f)[0] for f in os.listdir(AUDIO) if f.endswith(".wav")}
labels = {}
for cid, data in chapters.items():
    for i, ln in enumerate(data.get("lines", [])):
        lab = ln.get("label")
        if lab:
            if lab in labels: err("duplicate label %s" % lab)
            labels[lab] = (cid, i)

endings = json.load(open(os.path.join(STORY, "endings.json"), encoding="utf-8"))["endings"]
eids = {e["id"] for e in endings}
ending_ch = {}
total_text = 0
choice_nodes = 0
yan_text = 0
for cid, data in chapters.items():
    for i, ln in enumerate(data.get("lines", [])):
        if ln.get("bg") and ln["bg"] not in bg: err("%s:%d bg %s" % (cid, i, ln["bg"]))
        if ln.get("bgm") and ln["bgm"] not in audio: err("%s:%d bgm %s" % (cid, i, ln["bgm"]))
        if ln.get("se") and ln["se"] not in audio: err("%s:%d se %s" % (cid, i, ln["se"]))
        if ln.get("chara"):
            for part in ln["chara"].split(","):
                w = part.strip()
                if not w: continue
                emo = ln.get("emo") or "normal"
                if not any(c in ch for c in (w + "_" + emo, w + "_normal", w)):
                    err("%s:%d chara %s/%s" % (cid, i, w, emo))
        if ln.get("text"):
            total_text += 1
            if cid.startswith("yan"): yan_text += 1
            if ln["text"].count("「") != ln["text"].count("」"):
                warn("%s:%d quote mismatch" % (cid, i))
            if len(ln["text"]) > 180:
                warn("%s:%d very long text %d" % (cid, i, len(ln["text"])))
        if ln.get("gotoLabel") and ln["gotoLabel"] not in labels:
            err("%s:%d missing goto %s" % (cid, i, ln["gotoLabel"]))
        if ln.get("end"):
            ending_ch.setdefault(ln["end"], cid)
            if ln["end"] not in eids: err("%s:%d missing ending %s" % (cid, i, ln["end"]))
        if ln.get("choice"):
            choice_nodes += 1
            if len(ln["choice"]) < 2: err("%s:%d choice less than 2" % (cid, i))
            for o in ln["choice"]:
                if not o.get("text"): err("%s:%d empty choice" % (cid, i))
                if o.get("gotoLabel") and o["gotoLabel"] not in labels:
                    err("%s:%d choice missing goto %s" % (cid, i, o["gotoLabel"]))
                if o.get("goto") and o["goto"] not in labels:
                    err("%s:%d choice missing goto(old) %s" % (cid, i, o["goto"]))

for e in endings:
    if e["id"] not in ending_ch: err("ending not referenced: " + e["id"])

# 章节流：NextChapter = index 顺序；有 end/goto 的章节不会自然落入下一章。
adj = collections.defaultdict(set)
for i, cid in enumerate(ids):
    data = chapters[cid]
    lines = data.get("lines", [])
    last = None
    for ln in reversed(lines):
        if ln.get("text") or ln.get("end") or ln.get("gotoLabel") or ln.get("choice"): last = ln; break
    terminal = bool(last and (last.get("end") or last.get("gotoLabel")))
    if not terminal and i + 1 < len(ids):
        adj[cid].add(ids[i + 1])
    for ln in lines:
        if ln.get("gotoLabel"):
            t = labels.get(ln["gotoLabel"])
            if t: adj[cid].add(t[0])
        for o in (ln.get("choice") or []):
            gl = o.get("gotoLabel") or o.get("goto")
            if gl in labels: adj[cid].add(labels[gl][0]

)

def reach(start):
    seen = set(); stack = [start]
    while stack:
        n = stack.pop()
        if n in seen: continue
        seen.add(n)
        stack.extend(adj[n])
    return seen

for start in ("ch00", "dlc00", "yan00"):
    r = reach(start)
    missing = [c for c in ids if c.startswith(start[:3]) and c not in r]
    if missing: err("unreachable from %s: %s" % (start, missing))

# 隐藏线必须与旧线隔离：只允许 yan 前缀进入 yan 结局，不检查旧线全局可达性。
yan_ids = [c for c in ids if c.startswith("yan")]
for c in yan_ids:
    for nxt in adj[c]:
        if nxt.startswith("dlc") or nxt.startswith("ch"):
            err("hidden chapter %s leaks to %s" % (c, nxt))

# 选择节点与关键选择
yan_choices = 0
for cid in yan_ids:
    for ln in chapters[cid].get("lines", []):
        if ln.get("choice"): yan_choices += 1

print("chapters=%d text=%d choices=%d endings=%d yan_text=%d yan_choices=%d" %
      (len(chapters), total_text, choice_nodes, len(eids), yan_text, yan_choices))
print("yan chapter counts:", {c: len(chapters[c].get("lines", [])) for c in yan_ids})
print("ERRORS", len(errors))
for e in errors: print(" [ERR]", e)
print("WARNS", len(warns))
for w in warns[:20]: print(" [WARN]", w)
sys.exit(1 if errors else 0)
