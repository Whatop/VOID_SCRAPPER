"""Read-only production inventory; writes exclusively to additive pack 47."""
from pathlib import Path
import re,json,hashlib,subprocess,collections,sys
from PIL import Image,ImageDraw,ImageFont
OUT=Path(__file__).resolve().parents[1];ROOT=OUT.parents[3]
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def rel(p):return p.relative_to(ROOT).as_posix()
def save(n,v):(OUT/n).write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def field(t,k,d=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*(?:\n    [^\n]+)*)',t,re.M)
 if not m:return d
 v=m[1].replace('\n    ',' ')
 if v.startswith('"'):
  try:return json.loads(v)
  except ValueError:pass
 return v
def blocks(p):return {m[2]:m[3]for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',read(p),re.S)}
def ref(t,k):
 m=re.search(re.escape(k)+r': \{fileID: (-?\d+)',t);return m[1]if m else ''
def sprite(path,sid):
 im=Image.open(path).convert('RGBA');mt=read(Path(str(path)+'.meta'));rect=[0,0,*im.size];pivot=[.5,.5]
 if field(mt,'spriteMode')=='2':
  sub=next(s for s in re.split(r'    - serializedVersion:',mt.split('  spriteSheet:')[-1])if re.search(r'      internalID: '+str(sid)+r'\b',s))
  rect=[int(float(re.search(r'^        '+k+r': ([^\n]+)',sub,re.M)[1]))for k in ['x','y','width','height']]
  pm=re.search(r'      pivot: \{x: ([\d.-]+), y: ([\d.-]+)',sub)
  if pm:pivot=list(map(float,pm.groups()))
 x,y,w,h=rect;im=im.crop((x,im.height-y-h,x+w,im.height-y));return im,{'rectBottomLeft':rect,'pivot':pivot,'ppu':float(field(mt,'spritePixelsToUnits','100')),'textureDimensions':list(Image.open(path).size),'bounds':im.getbbox(),'importText':mt}
if __name__=='__main__':
 for d in ['Evidence','References','Sources','Exports','Previews']:(OUT/d).mkdir(exist_ok=True)
 if not(OUT/'Evidence/baseline.json').exists():
  paths=[p for folder in ['Assets','ArtTools/Aseprite','ProjectSettings','Packages','Docs/Design'] for p in (ROOT/folder).rglob('*')if p.is_file()and OUT not in p.parents]
  save('Evidence/baseline.json',{rel(p):sha(p)for p in paths});(OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT))
 guid={}
 for p in (ROOT/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (\w+)',read(p),re.M)
  if m:guid[m[1]]=rel(p.with_suffix(''))
 save('Evidence/guid-paths.json',guid)
 owners=['MainMenuSpaceBackground','TutorialFlowController','SpaceBackgroundGenerator2D','SpaceParallaxLayer2D','SpaceBackgroundDrift2D','MeteorObstacle','PixelPerfectCamera','CameraOutputScaler']
 assets=['Assets/01_Scenes/Boot.unity','Assets/01_Scenes/Tutorial.unity'];assets+=['Assets/03_Prefabs/Environment/PF_DynamicSpaceBackgroundLite.prefab'];assets += [rel(p)for p in (ROOT/'Assets/03_Prefabs/Object').glob('*Meteor*.prefab')]
 rows=[];images={};scripts=[];texts=[]
 for filename in assets:
  bb=blocks(ROOT/filename);go={k:field(t,'m_Name')for k,t in bb.items()if t.startswith('GameObject:')};trs={ref(t,'m_GameObject'):(k,t)for k,t in bb.items()if t.startswith(('Transform:','RectTransform:'))}
  def pathof(g):
   parts=[go.get(g,'?')];seen=set()
   while g in trs:
    par=ref(trs[g][1],'m_Father')
    if par not in bb or par in seen:break
    seen.add(par);g=ref(bb[par],'m_GameObject');parts.insert(0,go.get(g,'?'))
   return '/'.join(parts)
  for ident,t in bb.items():
   g=ref(t,'m_GameObject');path=pathof(g);tr=trs.get(g,('',''))[1]
   sm=re.search(r'm_Script: \{fileID: \d+, guid: (\w+)',t);script=guid.get(sm[1],'')if sm else ''
   if any(script.endswith('/'+n+'.cs')for n in owners):scripts.append({'asset':filename,'fileID':ident,'path':path,'script':script,'serialized':t,'transform':tr})
   if 'm_text:' in t:texts.append({'asset':filename,'path':path,'text':field(t,'m_text'),'fontSize':field(t,'m_fontSize'),'serialized':t,'transform':tr})
   for fieldname in ['m_Sprite','m_Texture']:
    m=re.search(fieldname+r': \{fileID: (-?\d+), guid: (\w+)',t)
    if not m:continue
    sid,uid=m.groups();ip=guid.get(uid,'');p=ROOT/ip
    if not p.is_file()or p.suffix.lower()not in ['.png','.jpg','.tga']:continue
    key=uid+'_'+sid
    if key not in images:
     try:im,meta=sprite(p,sid)
     except Exception:continue
     name=key+'.png';im.save(OUT/'References'/name);images[key]={'key':key,'path':ip,'GUID':uid,'fileID':sid,'reference':rel(OUT/'References'/name),**meta}
    rows.append({'asset':filename,'fileID':ident,'path':path,'key':key,'rendererType':t.split(':')[0]if not script else script,'transform':tr,'serialized':t})
 save('Evidence/renderer-inventory.json',rows);save('Evidence/image-inventory.json',list(images.values()));save('Evidence/consumer-inventory.json',scripts);save('Evidence/text-inventory.json',texts)
 for row in scripts:
  if row['script'].endswith(('MainMenuSpaceBackground.cs','TutorialFlowController.cs','SpaceParallaxLayer2D.cs','SpaceBackgroundGenerator2D.cs')):print('\nOWNER',row['asset'],row['path'],row['fileID']);print(row['serialized'][:1600])
 print('\nRELEVANT IMAGES')
 for r in rows:
  if ('Boot.unity' in r['asset']and any(x in r['path'] for x in ['Star','Asteroid','Background','Cursed']))or 'Meteor' in r['asset']or ('Tutorial.unity'in r['asset']and any(x in r['path']for x in ['FarSpace','MidDistance','NearDebris','Background'])):
   im=images[r['key']];print(r['asset'],r['path'],r['fileID'],im['path'],im['rectBottomLeft'],im['ppu'])
