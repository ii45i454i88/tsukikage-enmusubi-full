# -*- coding: utf-8 -*-
"""剧本静态校验：标签、资源、条件、全分支结局可达性、时长估算。"""
import json, os, sys, io
from collections import defaultdict

ROOT = r"D:\galagame\Game\Assets\Resources\Story"
BG = r"D:\galagame\Game\Assets\Resources\BG"
CHAR = r"D:\galagame\Game\Assets\Resources\Char"
AUDIO = r"D:\galagame\Game\Assets\Resources\Audio"

def load(name):
    with io.open(os.path.join(ROOT, name + ".json"), encoding="utf-8") as f:
        return json.load(f)

with io.open(os.path.join(ROOT, "index.txt"), encoding="utf-8") as f:
    names = [x.strip() for x in f if x.strip() and not x.startswith("#")]

chapters = {}
order = []
for n in names:
    p = os.path.join(ROOT, n + ".json")
    if not os.path.exists(p):
        print("MISSING CHAPTER FILE", n); continue
    ch = load(n)
    chapters[ch["id"]] = ch
    order.append(ch["id"])

labels = {}
for cid in order:
    for i, ln in enumerate(chapters[cid]["lines"]):
        lab = ln.get("label")
        if lab:
            if lab in labels:
                print("DUPLICATE LABEL", lab, cid, i)
            labels[lab] = (cid, i)

# endings
with io.open(os.path.join(ROOT, "endings.json"), encoding="utf-8") as f:
    edata = json.load(f)
endings = {e["id"]: e for e in edata["endings"]}

bgs = {os.path.splitext(f)[0] for f in os.listdir(BG) if f.endswith(".png")}
chars = {os.path.splitext(f)[0] for f in os.listdir(CHAR) if f.endswith(".png")}
audios = {os.path.splitext(f)[0] for f in os.listdir(AUDIO) if f.endswith(".wav")}

errors = []
warnings = []

# resource and label checks
for cid in order:
    ch = chapters[cid]
    for i, ln in enumerate(ch["lines"]):
        tag = f"{cid}[{i}]"
        if ln.get("bg") and ln["bg"] not in bgs:
            errors.append(f"{tag} missing BG {ln['bg']}")
        if ln.get("bgm") and ln["bgm"] not in audios:
            warnings.append(f"{tag} missing BGM {ln['bgm']}")
        if ln.get("se") and ln["se"] not in audios:
            warnings.append(f"{tag} missing SE {ln['se']}")
        if ln.get("gotoLabel") and ln["gotoLabel"] not in labels:
            errors.append(f"{tag} missing label {ln['gotoLabel']}")
        if ln.get("end") and ln["end"] not in endings:
            errors.append(f"{tag} missing ending {ln['end']}")
        if ln.get("chara"):
            for w in ln["chara"].split(","):
                w = w.strip()
                if not w: continue
                if w not in ("sui", "shio"):
                    errors.append(f"{tag} unknown chara {w}")
                elif (w + "_normal") not in chars:
                    errors.append(f"{tag} missing portrait {w}_normal")
        for c in (ln.get("choice") or []):
            if c.get("gotoLabel") and c["gotoLabel"] not in labels:
                errors.append(f"{tag} choice missing label {c['gotoLabel']}")

# condition evaluation
def check_cond(expr, st):
    if not expr:
        return True
    for raw in expr.split("&&"):
        part = raw.strip()
        if not part: continue
        neg = False
        if part.startswith("!"):
            neg = True; part = part[1:].strip()
        if part.startswith("flag:"):
            ok = part[5:].strip() in st["flags"]
        elif part.startswith("sui"):
            ok = cmp_expr(part[3:].strip(), st["sui"])
        elif part.startswith("shio"):
            ok = cmp_expr(part[4:].strip(), st["shio"])
        else:
            ok = False
        if neg: ok = not ok
        if not ok: return False
    return True

def cmp_expr(rest, val):
    for op in (">=", "<=", "==", ">", "<"):
        if rest.startswith(op):
            try: n = int(rest[len(op):].strip())
            except: return False
            return {">=": val >= n, "<=": val <= n, "==": val == n, ">": val > n, "<": val < n}[op]
    return False

# DFS all branches
reachable_endings = set()
paths = {}
visited = set()
maxdepth = 40000
steps = 0

def clone(st):
    return {"sui": st["sui"], "shio": st["shio"], "flags": set(st["flags"])}

def run(cid, idx, st, path, depth):
    global steps
    steps += 1
    if depth > maxdepth:
        return
    ch = chapters.get(cid)
    if ch is None:
        errors.append("jump to missing chapter " + cid)
        return
    lines = ch["lines"]
    i = idx
    local = 0
    while True:
        local += 1
        if local > 100000:
            errors.append("possible infinite loop in " + cid)
            return
        if i >= len(lines):
            # auto next chapter in index order
            if cid in order:
                k = order.index(cid)
                if k + 1 < len(order):
                    cid = order[k + 1]; i = 0; continue
            errors.append("chapter ran out without end/goto: " + cid)
            return
        ln = lines[i]
        if ln.get("flag"):
            st["flags"].add(ln["flag"])
        if ln.get("affSui"):
            st["sui"] = max(0, min(100, st["sui"] + ln["affSui"]))
        if ln.get("affShio"):
            st["shio"] = max(0, min(100, st["shio"] + ln["affShio"]))
        if not check_cond(ln.get("require"), st):
            i += 1; continue
        if ln.get("end"):
            eid = ln["end"]
            reachable_endings.add(eid)
            paths.setdefault(eid, path)
            e = endings.get(eid)
            if e and e.get("after"):
                run(e["after"], 0, clone(st), path + ["AFTER:" + e["after"]], depth + 1)
            return
        choice = ln.get("choice")
        if choice:
            avail = []
            for c in choice:
                if check_cond(c.get("require"), st):
                    avail.append(c)
            if not avail:
                errors.append(f"{cid}[{i}] no available choice")
                i += 1; continue
            for c in avail:
                st2 = clone(st)
                if c.get("flag"): st2["flags"].add(c["flag"])
                if c.get("affSui"): st2["sui"] = max(0, min(100, st2["sui"] + c["affSui"]))
                if c.get("affShio"): st2["shio"] = max(0, min(100, st2["shio"] + c["affShio"]))
                target = c.get("gotoLabel")
                p2 = path + [c.get("text", "?")]
                if target and target in labels:
                    tcid, tidx = labels[target]
                    run(tcid, tidx, st2, p2, depth + 1)
                else:
                    run(cid, i + 1, st2, p2, depth + 1)
            return
        goto = ln.get("gotoLabel")
        if goto:
            if goto in labels:
                tcid, tidx = labels[goto]
                run(tcid, tidx, st, path, depth + 1)
            else:
                errors.append("missing label " + goto)
            return
        i += 1

run("ch00", 0, {"sui": 0, "shio": 0, "flags": set()}, [], 0)

print("chapters:", len(order), "labels:", len(labels), "steps:", steps)
print("endings defined:", len(endings), "reachable:", len(reachable_endings))
for eid in endings:
    if eid not in reachable_endings:
        print("  UNREACHABLE ENDING:", eid)

# after-story check
for eid, e in endings.items():
    after = e.get("after")
    if after:
        if after not in chapters:
            errors.append(f"ending {eid} after chapter missing {after}")
        else:
            print("after story:", eid, "->", after, "lines", len(chapters[after]["lines"]))

# text volume estimate
chars_total = 0
lines_total = 0
for cid in order:
    for ln in chapters[cid]["lines"]:
        txt = ln.get("text") or ""
        chars_total += len(txt)
        if txt: lines_total += 1
# 中文阅读 260 字/分钟，加点击/演出约 220 字/分钟
minutes = chars_total / 220.0
print(f"text chars: {chars_total}, text lines: {lines_total}, est minutes: {minutes:.0f} ({minutes/60:.2f} h)")

if errors:
    print("ERRORS:")
    for e in errors[:80]:
        print("  -", e)
else:
    print("NO ERRORS")

if warnings:
    print("WARNINGS:", len(warnings))
    for w in warnings[:20]:
        print("  -", w)

print("REACHABLE:", sorted(reachable_endings))
