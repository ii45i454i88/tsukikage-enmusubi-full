# -*- coding: utf-8 -*-
"""V3.1.0 DLC 全量内容检查：连贯性、资源引用、选择覆盖、好感与结局可达性。"""
import json, os, re, sys, collections

ROOT = r"D:\galagame\Game\Assets\Resources"
STORY = os.path.join(ROOT, "Story")
BG = os.path.join(ROOT, "BG")
CHAR = os.path.join(ROOT, "Char")
AUDIO = os.path.join(ROOT, "Audio")

errors, warns = [], []

def err(m): errors.append(m)
def warn(m): warns.append(m)

ids = [l.strip() for l in open(os.path.join(STORY, "index.txt"), encoding="utf-8") if l.strip()]
chapters = {}
for cid in ids:
    p = os.path.join(STORY, cid + ".json")
    if not os.path.exists(p):
        err("缺失章节文件: " + cid); continue
    try:
        chapters[cid] = json.load(open(p, encoding="utf-8"))
    except Exception as e:
        err("JSON 解析失败 " + cid + ": " + e)

bgids = {os.path.splitext(f)[0] for f in os.listdir(BG) if f.endswith(".png")}
charids = {os.path.splitext(f)[0] for f in os.listdir(CHAR) if f.endswith(".png")}
bgmids = {os.path.splitext(f)[0] for f in os.listdir(AUDIO) if f.endswith(".wav")}
seids = bgmids

known_speakers = {"旁白", "", "悠", "小穗", "小汐", "祖母", "松本老师", "早苗", "健太", "福子婆婆", "源爷爷",
                  "船长", "阿海", "白石堇", "三浦凛", "小森茉子", "白鸟纱良", "滨口彻", "游客", "阿姨", "店主",
                  "？", "??", "广播", "店员", "乘客", "女孩", "男孩", "老人", "母亲", "孩子", "阿穗", "阿潮", "阿婆", "医师"}

endings = json.load(open(os.path.join(STORY, "endings.json"), encoding="utf-8"))
eids = [e.get("id") for e in (endings if isinstance(endings, list) else endings.get("endings", endings.get("items", [])))]
dup_end = [k for k, v in collections.Counter(eids).items() if v > 1]
if dup_end: err("结局 id 重复: " + str(dup_end))

labels = {}
for cid, ch in chapters.items():
    for i, ln in enumerate(ch.get("lines", [])):
        if ln.get("label"):
            if ln["label"] in labels: err("label 重复 %s (%s, %s)" % (ln["label"], labels[ln["label"]], (cid, i)))
            labels[ln["label"]] = (cid, i)

total_lines = 0
per_chapter = {}
choice_nodes = 0
neg_options = 0
all_text = collections.defaultdict(set)
speakers = collections.Counter()

for cid, ch in chapters.items():
    lines = ch.get("lines", [])
    texts = 0
    for i, ln in enumerate(lines):
        for k in ("bg", "bgm", "se"):
            v = ln.get(k)
            if v:
                pool = bgids if k == "bg" else bgmids
                if v not in pool: err("%s:%d %s 资源缺失 %s" % (cid, i, k, v))
        if ln.get("chara"):
            for part in ln["chara"].split(","):
                w = part.strip()
                if not w: continue
                base = w
                emo = ln.get("emo") or "normal"
                cand = [base + "_" + emo, base + "_normal", base]
                if not any(c in charids for c in cand):
                    err("%s:%d 立绘缺失 chara=%s emo=%s" % (cid, i, base, emo))
        who = ln.get("who")
        if who is not None:
            speakers[who] += 1
            if who not in known_speakers:
                warn("%s:%d 未知说话人: %s" % (cid, i, who))
        t = ln.get("text")
        if t:
            texts += 1
            total_lines += 1
            if t.count("「") != t.count("」"):
                warn("%s:%d 引号不配对: %s" % (cid, i, t[:40]))
            if len(t) > 150:
                warn("%s:%d 单句过长(%d): %s" % (cid, i, len(t), t[:30]))
            all_text[cid].add(t)
        ch_ = ln.get("choice")
        if ch_:
            choice_nodes += 1
            if len(ch_) < 2: err("%s:%d 选项少于2个" % (cid, i))
            for o in ch_:
                if not o.get("text"): err("%s:%d 选项缺文本" % (cid, i))
                n = 0
                for a in ("affSui", "affShio"):
                    v = o.get(a) or 0
                    if v < 0: n += 1
                if n: neg_options += 1
        gl = ln.get("gotoLabel")
        if gl and gl not in labels: err("%s:%d gotoLabel 不存在 %s" % (cid, i, gl))
        en = ln.get("end")
        if en and en not in eids: err("%s:%d end 结局不存在 %s" % (cid, i, en))
    per_chapter[cid] = (len(lines), texts, len(all_text[cid]))

# 重复句统计
print("=== 重复句审计（同一章内相同文本出现次数 > 3）===")
rep_total = 0
for cid in chapters:
    lines = chapters[cid].get("lines", [])
    c = collections.Counter(ln.get("text") for ln in lines if ln.get("text"))
    worst = [(t, n) for t, n in c.most_common(4) if n > 3]
    if worst:
        rep_total += 1
        print(cid, len(lines), "句", "重复:", [(w[1], w[0][:18]) for w in worst])

# 章节连贯：每章结尾与下一章开头抽样
print("\n=== 章节衔接抽样 ===")
fallthrough = []
for idx, cid in enumerate(ids):
    ch = chapters[cid]; lines = ch.get("lines", [])
    last = next((ln for ln in reversed(lines) if ln.get("text") or ln.get("end") or ln.get("gotoLabel") or ln.get("choice")), None)
    if last is None: err(cid + " 空章节"); continue
    pass  # 选项未跳转时按顺序继续，属正常
    if not (last.get("end") or last.get("gotoLabel")):
        fallthrough.append((cid, idx))
    nxt = ids[idx + 1] if idx + 1 < len(ids) else None
    if nxt:
        nch = chapters[nxt]; nl = [ln for ln in nch.get("lines", []) if ln.get("text")][:2]
        print("%-22s 尾: %-28s | 下一章 %-22s 首: %s" % (cid, (last.get("text") or ("END:" + str(last.get("end"))) or ("GOTO:" + str(last.get("gotoLabel"))))[:28], nxt, (nl[0].get("text") if nl else "")[:28]))

# 可达性
adj = collections.defaultdict(set)
start_nodes = {"ch00", "dlc00"}
for cid, ch in chapters.items():
    for ln in ch.get("lines", []):
        if ln.get("gotoLabel"):
            t = labels.get(ln["gotoLabel"])
            if t: adj[cid].add(t[0])
        for o in (ln.get("choice") or []):
            lab = o.get("gotoLabel") or o.get("goto")
            if lab and lab in labels: adj[cid].add(labels[lab][0])
        if ln.get("end"):
            adj[cid].add("__END__")
    if cid in start_nodes:
        pass
# 章节顺序 fall-through 边
for i in range(len(ids) - 1):
    ch = chapters[ids[i]]; lines = ch.get("lines", [])
    last = next((ln for ln in reversed(lines) if ln.get("text") or ln.get("end") or ln.get("gotoLabel") or ln.get("choice")), None)
    if last and not last.get("end") and not last.get("gotoLabel"):
        adj[ids[i]].add(ids[i + 1])

# 每个结局对应章节与后日谈入口；必须在可达性遍历之前加入边。
ending_chapters = {}
for cid, ch in chapters.items():
    for ln in ch.get("lines", []):
        if ln.get("end"): ending_chapters.setdefault(ln["end"], cid)
missing = [e for e in eids if e not in ending_chapters]
if missing: err("无剧本引用的结局: " + str(missing))
for e in (endings if isinstance(endings, list) else endings.get("endings", endings.get("items", []))):
    after = e.get("after")
    if not after: continue
    src = ending_chapters.get(e.get("id"))
    if src and after in chapters:
        adj[src].add(after)
    elif after:
        err("结局 %s 的后日谈章节不存在: %s" % (e.get("id"), after))

reach = set()
stack = list(start_nodes)
while stack:
    n = stack.pop()
    if n in reach: continue
    reach.add(n)
    stack.extend(adj[n])
unreach = [c for c in ids if c not in reach]
if unreach: err("不可达章节: " + str(unreach))

# 好感可达性：共通线每个角色最高好感累计
max_sui = max_shio = 0
common = [c for c in ids if c.startswith("dlc") and c not in ("dlc_route_sui", "dlc_route_shio", "dlc_route_yuri_good",
          "dlc_route_yuri_bad", "dlc_route_leave", "dlc_route_alone", "dlc_route_true", "dlc_route_yuri_fork")]
for cid in common:
    for ln in chapters[cid].get("lines", []):
        for o in (ln.get("choice") or []):
            max_sui += max(0, o.get("affSui") or 0)
            max_shio += max(0, o.get("affShio") or 0)
print("\n共通线理论上限 好感 sui=%d shio=%d（路线门槛 55）" % (max_sui, max_shio))

# 单次通关选择数（到每个结局的最长链）
# 用 BFS 统计从 dlc00 到结局的最少/最多选择节点
def path_choices(start, target_end):
    from collections import deque
    best = {}
    dq = deque([(start, 0)])
    while dq:
        node, c = dq.popleft()
        if node == "__END__":
            continue
        if node in best and best[node] >= c: continue
        best[node] = c
        for n2 in adj[node]:
            if n2 == "__END__": continue
            dq.append((n2, c + (1 if any((ln.get("choice") for ln in chapters[node].get("lines", [])) ) else 0)))
    return best.get(target_end)

print("\n=== 章节/文本统计 ===")
print("章节数=%d 文本句=%d 选择节点=%d 负好感选项=%d 结局=%d" % (len(chapters), total_lines, choice_nodes, neg_options, len(eids)))
dlc_lines = sum(v[1] for k, v in per_chapter.items() if k.startswith("dlc"))
print("DLC 文本句=%d" % dlc_lines)

print("\n=== 说话人统计 ===")
for k, v in speakers.most_common():
    print("  %-8s %d" % (k, v))

print("\n=== 错误 %d ===" % len(errors))
for e in errors: print("  [ERR]", e)
print("=== 警告 %d（前40）===" % len(warns))
for w in warns[:40]: print("  [WARN]", w)

print("\nfallthrough chapters:", len(fallthrough))
sys.exit(1 if errors else 0)

