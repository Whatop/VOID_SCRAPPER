from audit import *
guid=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'));prior=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'))
for name in ['Tutorial','Expedition']:
 p=ROOT/'Assets/01_Scenes'/(name+'.unity');old=next(o for o in prior if o['asset']==rel(p));new=inspect(p,guid)
 before=next(r for r in old['renderers'] if r['path'].endswith('/Body_StaticSprite'));after=next(r for r in new['renderers'] if r['path'].endswith('/Body_StaticSprite'))
 print(name)
 for k in before:
  if before[k]!=after[k]:print('BODY',k,before[k],'=>',after[k])
 b={v['fileID']:v for v in old['anchors'] if '/Player/' in v['path']};n={v['fileID']:v for v in new['anchors'] if '/Player/' in v['path']}
 for k in set(b)|set(n):
  if b.get(k)!=n.get(k):print('ANCHOR',k,b.get(k),'=>',n.get(k))
 save('Evidence/latest-'+name+'.json',new)
