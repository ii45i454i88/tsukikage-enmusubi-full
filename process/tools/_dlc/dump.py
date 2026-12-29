import json,glob,os
S=r'D:\galagame\Game\Assets\Resources\Story'
idx=[l.strip() for l in open(os.path.join(S,'index.txt'),encoding='utf-8') if l.strip()]
for cid in idx:
    p=os.path.join(S,cid+'.json')
    if not os.path.exists(p): print('MISSING',cid); continue
    d=json.load(open(p,encoding='utf-8'))
    print('\n#### %s | %s | lines=%d'%(d['id'],d['title'],len(d['lines'])))
    for i,l in enumerate(d['lines']):
        if 'label' in l: print('  LBL',l['label'])
        if 'choice' in l:
            print('  CHOICE@%d'%i)
            for o in l['choice']:
                print('    -',o.get('text'),'| sui%+d shio%+d'%(o.get('affSui',0),o.get('affShio',0)),'| req=',o.get('require'),'| goto=',o.get('gotoLabel'),'| flag=',o.get('flag'))
        if 'end' in l: print('  END',l['end'],'@',i)
