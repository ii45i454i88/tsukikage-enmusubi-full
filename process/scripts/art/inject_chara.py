import json, os, io

STORY = r"D:\galagame\Game\Assets\Resources\Story"

def cid(who):
    if who == "小穗": return "sui"
    if who == "小汐": return "shio"
    return None

def guess(text):
    t = text or ""
    if any(k in t for k in ["脸红", "红着脸", "害羞", "通红", "不好意思"]): return "shy"
    if any(k in t for k in ["微笑", "笑了", "笑着说", "笑得很", "笑出", "噗嗤"]): return "smile"
    if any(k in t for k in ["诶", "咦", "惊讶", "瞪大", "什么？！", "骗人"]): return "surprise"
    if any(k in t for k in ["闭眼", "眨眼", "闭上眼睛"]): return "blink"
    return "normal"

files = [f for f in os.listdir(STORY) if f.endswith(".json") and f.startswith(("ch", "sui", "shio"))]
for f in files:
    p = os.path.join(STORY, f)
    with io.open(p, encoding="utf-8") as fp:
        data = json.load(fp)
    lines = data.get("lines", [])
    ids = [cid(l.get("who")) for l in lines]
    n = len(lines)
    changed = 0
    for i, l in enumerate(lines):
        c = ids[i]
        if not c: continue
        if l.get("chara"):  # 已显式指定
            continue
        r = 12
        lo, hi = max(0, i - r), min(n, i + r + 1)
        others = [ids[j] for j in range(lo, hi) if ids[j] and ids[j] != c]
        pos = ("l" if c == "sui" else "r") if others else "c"
        l["chara"] = c
        l["pos"] = pos
        l["emo"] = guess(l.get("text", ""))
        changed += 1
    with io.open(p, "w", encoding="utf-8") as fp:
        json.dump(data, fp, ensure_ascii=False, indent=1)
    print(f, "lines", n, "chara", changed)
print("OK")
