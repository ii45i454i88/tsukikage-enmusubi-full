import json,glob,collections,os
files=sorted(glob.glob(r"D:\galagame\Game\Assets\Resources\Story\dlc*.json"))
alltexts=[]; per=[]
for f in files:
    j=json.load(open(f,encoding="utf-8-sig"))
    ts=[l.get("text","") for l in j["lines"] if l.get("text")]
    alltexts+=ts; per.append((os.path.basename(f),len(ts),len(set(ts))))
c=collections.Counter(alltexts)
print("files",len(files),"text",len(alltexts),"unique",len(c))
print("dup ratio",round(1-len(c)/len(alltexts),3))
for f,n,u in per: print(f,n,u,round(1-u/n,2))
print("top",c.most_common(15))
