import json,os
S=r'D:\galagame\Game\Assets\Resources\Story'
e=json.load(open(os.path.join(S,'endings.json'),encoding='utf-8'))['endings']
for x in e:
    print(x['id'],'|',x.get('title'),'|',x.get('category'),'|hidden=',x.get('hidden',False),'|after=',x.get('after',''),'|',x.get('sub',''),'|',x.get('desc',''))
