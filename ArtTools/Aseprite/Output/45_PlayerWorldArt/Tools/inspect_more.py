from audit import *
from PIL import ImageDraw,ImageFont
a=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'))
g=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'))
rows=[]
for o in a:
 if '/Object/' in o['asset'] or '/NPC/' in o['asset']:
  rows.append((Path(o['asset']).stem,o['renderers'][0]))
for name in ['Tutorial','Expedition']:
 o=next(o for o in a if o['asset'].endswith(name+'.unity'))
 r=next(r for r in o['renderers'] if r['path'].endswith('/Body_StaticSprite'))
 rows.append((name,r))
 for v in o['owners']:
  if 'ShipVisualController' in v['script']:
   m=re.search(r'defaultShipDefinition:.*guid: (\w+)',v['serialized']);print('SHIP DEF',g.get(m[1]) if m else '?')
 print(name,'BODY CHAIN',r['scale_chain'])
img=Image.new('RGB',(1000,((len(rows)+4)//5)*210),(15,20,30));d=ImageDraw.Draw(img)
for i,(name,r) in enumerate(rows):
 x=(i%5)*200;y=(i//5)*210;im=Image.open(ROOT/r['extracted_reference']);fac=min(3,150//max(im.size));im=im.resize((im.width*fac,im.height*fac),Image.Resampling.NEAREST)
 img.paste(im,(x+(200-im.width)//2,y+25),im);d.text((x+4,y+3),name,fill='white');d.text((x+4,y+180),str(r['native_canvas'])+' px',fill='#8fa7ba')
img.save(OUT/'References/Bound-art-contact.png')
for o in a:
 if '/NPC/' not in o['asset']:continue
 print('\nNPC',o['asset'])
 for x in o['owners']:
  if 'FieldNpcObjective' in x['script']:print(x['serialized'])
 print('ANCHORS',o['anchors'])
 print('COLLIDERS',o['colliders'])
