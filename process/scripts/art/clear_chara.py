import json, os, io
STORY = r"D:\galagame\Game\Assets\Resources\Story"
for f in os.listdir(STORY):
    if not f.endswith(".json"): continue
    if not f.startswith(("ch", "sui", "shio")): continue
    p = os.path.join(STORY, f)
    with io.open(p, encoding="utf-8") as fp:
        data = json.load(fp)
    lines = data.get("lines", [])
    if not lines: continue
    # 章节开头清空立绘，避免串场
    first = lines[0]
    first["chara"] = ""
    # 每个 card 行也清空
    for l in lines:
        if l.get("card") and "chara" not in l:
            l["chara"] = ""
    with io.open(p, "w", encoding="utf-8") as fp:
        json.dump(data, fp, ensure_ascii=False, indent=1)
    print(f, "ok")
print("DONE")
