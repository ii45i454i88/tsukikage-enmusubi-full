import json,os,collections
S=r"D:\galagame\Game\Assets\Resources\Story"; A=r"D:\galagame\Game\Assets\Resources\Audio"
ids=[l.strip() for l in open(os.path.join(S,"index.txt"),encoding="utf-8") if l.strip()]
have={os.path.splitext(f)[0] for f in os.listdir(A) if f.endswith(".wav")}
miss=collections.Counter(); use=collections.Counter()
for cid in ids:
    for ln in json.load(open(os.path.join(S,cid+".json"),encoding="utf-8"))["lines"]:
        for k in ("bgm","se"):
            v=ln.get(k)
            if not v: continue
            use[(k,v)]+=1
            if v not in have: miss[(k,v)]+=1
print("missing:",dict(miss))
print("all bgm:",sorted({v for (k,v) in use if k=="bgm"}))
print("all se:",sorted({v for (k,v) in use if k=="se"}))
