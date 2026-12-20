from audit import *
images={x['key']:x for x in json.loads(read(OUT/'Evidence/images.json'))}
renderers=json.loads(read(OUT/'Evidence/renderers.json'))
trans=json.loads(read(OUT/'Evidence/transforms.json'))
owners=json.loads(read(OUT/'Evidence/owners.json'))
clips=[]
for name in json.loads(read(OUT/'Evidence/scanned-assets.json')):
 if not name.endswith('.anim') or 'Curse'in name:continue
 t=read(ROOT/name);frames=[{'time':float(m[1]),'key':m[3]+'_'+m[2]} for m in re.finditer(r'- time: ([\d.eE+-]+)\s+value: \{fileID: (-?\d+), guid: (\w+)',t)]
 if not frames:continue
 clips.append(dict(path=name,frames=frames,stop=float(field(t,'m_AnimationClipSettings').split('m_StopTime: ')[-1].split()[0]) if False else float(re.search(r'm_StopTime: (.+)',t)[1]),loop=int(re.search(r'm_LoopTime: (\d)',t)[1])))
save('Evidence/clip-timing.json',clips)
for c in clips:
 if any(s in c['path']for s in ['PlayerReadability','GenericHit','ShieldHit','/Dash.anim']):print(c)
selected=[]
for r in renderers:
 if r['serialized'].startswith('SpriteRenderer:') and (any(s in r['asset']for s in ['Enemy_Basic','PlayerReadability','/Dash.prefab','/GenericHit.prefab','/ShieldHit.prefab','EnemyLightMuzzle'])or'DeathParts/'in r['path']):
  im=images[r['key']];tr=r['transform'];scale=[1.,1.];chain=[]
  while tr:
   v=re.search(r'm_LocalScale: \{x: ([\d.eE+-]+), y: ([\d.eE+-]+)',tr)
   if v:scale=[scale[i]*float(v[i+1])for i in range(2)]
   chain.append(field(tr,'m_LocalPosition'));parent=ref(tr,'m_Father');tr=next((x['serialized']for x in trans if x['asset']==r['asset']and x['fileID']==parent),'')
  print(r['asset'],r['path'],r['fileID'],r['key'],'cell',im['rectBottomLeft'][2:],'PPU',im['ppu'],'pivot',im['pivot'],'scale',scale,'posChain',chain)
  selected.append(r['key'])
unique=list(dict.fromkeys(selected+[f['key']for c in clips if any(s in c['path']for s in ['PlayerReadability','GenericHit','ShieldHit','/Dash.anim'])for f in c['frames']]))
canvas=Image.new('RGB',(1000,((len(unique)+5)//6)*155),(15,20,29));d=ImageDraw.Draw(canvas)
for j,k in enumerate(unique):
 r=images[k];im=Image.open(ROOT/r['reference']).convert('RGBA');im.thumbnail((110,110),Image.Resampling.NEAREST);s=max(1,min(110//im.width,110//im.height));im=im.resize((im.width*s,im.height*s),Image.Resampling.NEAREST);x=(j%6)*166;y=(j//6)*155
 canvas.paste(im,(x+5,y+25),im);d.text((x+4,y+3),str(j)+' '+Path(r['path']).stem[:20],fill='white');d.text((x+4,y+137),r['fileID'],fill=(140,160,180))
canvas.save(OUT/'Evidence/pixel-reference-contact.png');save('Evidence/contact-keys.json',unique)
for o in owners:
 if any(s in o['script']for s in ['Thruster','PlayerArmor','CombatFeedback','WorldCharge','PlayerDeathSequence']):print(o['asset'],o['fileID'],o['script'],o['serialized'])
