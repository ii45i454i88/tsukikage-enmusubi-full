import json,os,collections
S=r"D:\galagame\Game\Assets\Resources\Story"
ids=[l.strip() for l in open(os.path.join(S,"index.txt"),encoding="utf-8") if l.strip()]
allc=collections.Counter(); per=collections.Counter()
cards={}
for cid in ids:
    if not cid.startswith("dlc"): continue
    j=json.load(open(os.path.join(S,cid+".json"),encoding="utf-8"))
    cards[cid]=sum(1 for l in j["lines"] if l.get("card"))
    for l in j["lines"]:
        t=l.get("text")
        if t: allc[t]+=1; per[cid]+=1
tot=sum(allc.values())
uniq=len(allc)
print("DLC total",tot,"unique",uniq,"repeat ratio %.1f%%"%((tot-uniq)/tot*100))
print("cards per chapter:",cards)
print("top repeated:")
for t,n in allc.most_common(15):
    print(n, t[:60])
