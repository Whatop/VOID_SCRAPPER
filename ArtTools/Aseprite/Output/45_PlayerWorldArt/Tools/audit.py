"""Read-only Unity/source audit. Every write is inside this new additive art folder."""
from pathlib import Path
import re,json,hashlib,subprocess,math,shutil
from PIL import Image
OUT=Path(__file__).resolve().parents[1];ROOT=OUT.parents[3]
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def rel(p):return p.relative_to(ROOT).as_posix()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(n,v):(OUT/n).write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf-8')
def field(t,k,default=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*)',t,re.M);return m[1] if m else default
def ref(t,k):
 m=re.search(r'\b'+re.escape(k)+r': \{fileID: (-?\d+)',t);return m[1] if m else ''
def blocks(p):return {m[2]:{'type':m[1],'text':m[3]} for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',read(p),re.S)}
def vec(t,k,default=(0,0,0)):
 s=field(t,k);return [float(x) for x in re.findall(r'[xyzw]: ([\d.eE+-]+)',s)] or list(default)
def inspect(path,guid):
 b=blocks(path);gos={i:field(v['text'],'m_Name') for i,v in b.items() if v['type']=='1'}
 trans={ref(v['text'],'m_GameObject'):i for i,v in b.items() if v['type'] in ['4','224']}
 def chain(go):
  out=[];seen=set()
  while go in trans and go not in seen:
   seen.add(go);t=b[trans[go]]['text'];out.append((gos.get(go,'?'),trans[go],t));par=ref(t,'m_Father')
   if par=='0' or par not in b:break
   go=ref(b[par]['text'],'m_GameObject')
  return list(reversed(out))
 render=[];owners=[];colliders=[];anchors=[]
 for ident,v in b.items():
  t=v['text'];go=ref(t,'m_GameObject');c=chain(go);name='/'.join(x[0] for x in c)
  scale=[1,1,1]
  for _,_,tr in c:
   local=vec(tr,'m_LocalScale',(1,1,1));scale=[a*z for a,z in zip(scale,local)]
  if v['type']=='212':
   sp=field(t,'m_Sprite');mg=re.search(r'guid: (\w+)',sp)
   if not mg or mg[1] not in guid:continue
   p=ROOT/guid[mg[1]];mt=read(Path(str(p)+'.meta'));pp=float(field(mt,'spritePixelsToUnits','100'))
   img=Image.open(p).convert('RGBA');sid=int(ref(t,'m_Sprite'));rect={'x':0,'y':0,'width':img.width,'height':img.height};pivot={'x':.5,'y':.5}
   al=int(field(mt,'alignment','0'));pv=vec(mt,'spritePivot',(.5,.5))
   if field(mt,'spriteMode')=='2':
    sub=next((s for s in re.split(r'    - serializedVersion:',mt.split('  spriteSheet:')[-1]) if re.search(r'      internalID: '+str(sid)+r'\b',s)),None)
    if sub:
     for k in rect:rect[k]=float(re.search(r'^        '+k+r': ([^\n]+)',sub,re.M)[1])
     al=int(re.search(r'      alignment: (\d+)',sub)[1]);pv=[float(x) for x in re.search(r'      pivot: \{x: ([\d.]+), y: ([\d.]+)\}',sub).groups()]
   pivots={0:(.5,.5),1:(0,1),2:(.5,1),3:(1,1),4:(0,.5),5:(1,.5),6:(0,0),7:(.5,0),8:(1,0),9:pv};pivot=dict(zip(['x','y'],pivots[al]))
   x,y,w,h=[round(rect[k]) for k in ['x','y','width','height']];img=img.crop((x,img.height-y-h,x+w,img.height-y))
   bound=img.getbbox();native=[w/pp*scale[0]*32,h/pp*scale[1]*32]
   key=path.stem+'_'+ident;fp=OUT/'References'/(key+'.png');img.save(fp)
   render.append({'fileID':ident,'path':name,'sprite':rel(p),'sprite_guid':mg[1],'sprite_fileID':sid,'rect':rect,'pivot':pivot,'ppu':pp,'scale_chain':[{ 'path_part':n,'fileID':i,'scale':vec(tr,'m_LocalScale',(1,1,1)),'position':vec(tr,'m_LocalPosition'),'rotation':vec(tr,'m_LocalRotation',(0,0,0,1))} for n,i,tr in c],'world_scale':scale,'native_canvas':native,'alpha_bounds':bound,'native_solid_size':[(bound[2]-bound[0])/pp*abs(scale[0])*32,(bound[3]-bound[1])/pp*abs(scale[1])*32] if bound else None,'extracted_reference':rel(fp),'enabled':field(t,'m_Enabled'),'color':field(t,'m_Color'),'flipX':field(t,'m_FlipX'),'flipY':field(t,'m_FlipY'),'sortingLayer':field(t,'m_SortingLayerID'),'sortingOrder':field(t,'m_SortingOrder')})
  if v['type']=='114':
   mg=re.search(r'm_Script:.*guid: (\w+)',t);script=guid.get(mg[1],'') if mg else ''
   if any(n in script for n in ['Player','Tutorial','Harvest','FieldNpc','Exhaust','Thruster','Ship','FieldBase']):owners.append({'fileID':ident,'path':name,'script':script,'serialized':t})
  if v['type'] in ['58','60','61','70']:colliders.append({'fileID':ident,'path':name,'type':v['type'],'world_scale':scale,'serialized':t})
  if v['type']=='4' and any(n in name.lower() for n in ['firepoint','exhaust','thruster','interact','prompt','spawnpoint']):anchors.append({'fileID':ident,'path':name,'position':vec(t,'m_LocalPosition'),'rotation':vec(t,'m_LocalRotation',(0,0,0,1)),'scale_chain':[{ 'name':n,'position':vec(tr,'m_LocalPosition'),'scale':vec(tr,'m_LocalScale',(1,1,1))} for n,i,tr in c]})
 return {'asset':rel(path),'renderers':render,'owners':owners,'colliders':colliders,'anchors':anchors,'nested_prefab_modifications':[v['text'] for v in b.values() if v['type']=='1001']}
if __name__=='__main__':
 for d in ['Evidence','References','Production/Sources','Production/Exports','Concepts/Sources','Concepts/Exports','Previews']:(OUT/d).mkdir(parents=True,exist_ok=True)
 if not(OUT/'Evidence/baseline.json').exists():
  paths=[p for base in ['Assets','ProjectSettings','Packages','ArtTools/Aseprite'] for p in (ROOT/base).rglob('*') if p.is_file() and OUT not in p.parents]
  save('Evidence/baseline.json',{rel(p):sha(p) for p in paths});(OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
 guid={}
 for p in (ROOT/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (\w+)',read(p),re.M)
  if m:guid[m[1]]=rel(p.with_suffix(''))
 save('Evidence/guid-map.json',guid)
 hg=next(k for k,v in guid.items() if v=='Assets/02_Scripts/HarvestObjectHealth.cs')
 harvest=[p for p in (ROOT/'Assets/03_Prefabs').rglob('*.prefab') if hg in read(p)]
 targets=harvest+[ROOT/p for p in ['Assets/03_Prefabs/NPC/FieldNPC_Base.prefab','Assets/03_Prefabs/NPC/NPC_Converter.prefab','Assets/03_Prefabs/NPC/NPC_BlackMarket.prefab','Assets/03_Prefabs/NPC/NPC_RescueContact.prefab','Assets/01_Scenes/Tutorial.unity','Assets/01_Scenes/Expedition.unity']]
 results=[inspect(p,guid) for p in targets];save('production-audit.json',results)
 for x in results:
  print(x['asset'])
  for r in x['renderers']:
   if '.unity' in x['asset'] and not any(s in r['path'].lower() for s in ['player','tutorialship','tutorialcraft']):continue
   print(' ',r['fileID'],r['path'],r['sprite'],r['rect'],'PPU',r['ppu'],'scale',r['world_scale'],'native',r['native_canvas'],'solid',r['native_solid_size'])
