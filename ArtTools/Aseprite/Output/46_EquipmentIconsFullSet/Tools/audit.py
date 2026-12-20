"""Read-only live-catalog audit. All writes are inside this additive full-set pack."""
from pathlib import Path
import re,json,hashlib,subprocess,collections,csv,shutil
from PIL import Image,ImageDraw,ImageFont
OUT=Path(__file__).resolve().parents[1];ROOT=OUT.parents[3]
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def rel(p):return p.relative_to(ROOT).as_posix()
def save(n,o):(OUT/n).write_text(json.dumps(o,ensure_ascii=False,indent=2),encoding='utf8')
def field(t,k,d=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*(?:\n    [^\n]+)*)',t,re.M)
 if not m:return d
 v=m[1].replace('\n    ',' ')
 if v.startswith('"'):
  try:return json.loads(v)
  except ValueError:pass
 return v
def blocks(p):return {m[2]:m[3] for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',read(p),re.S)}
def ref(t,k):
 m=re.search(re.escape(k)+r': \{fileID: (-?\d+)',t);return m[1] if m else ''
def enum(path,name):
 t=re.search(r'enum '+name+r'\s*\{(.*?)\}',read(ROOT/path),re.S)[1];t=re.sub(r'//[^\n]*','',t);out={};i=0
 for x in t.split(','):
  x=x.strip()
  if not x:continue
  if '=' in x:n,v=x.split('=');i=int(v.strip());x=n.strip()
  out[str(i)]=x;i+=1
 return out
def iconmeta(path,sid):
 mt=read(Path(str(path)+'.meta'));im=Image.open(path).convert('RGBA');rect=[0,0,*im.size];pivot=[.5,.5];alignment=field(mt,'alignment','0')
 if field(mt,'spriteMode')=='2':
  sub=next((s for s in re.split(r'    - serializedVersion:',mt.split('  spriteSheet:')[-1]) if re.search(r'      internalID: '+str(sid)+r'\b',s)),None)
  assert sub is not None,(path,sid)
  rect=[int(float(re.search(r'^        '+k+r': ([^\n]+)',sub,re.M)[1])) for k in ['x','y','width','height']]
 x,y,w,h=rect;im=im.crop((x,im.height-y-h,x+w,im.height-y))
 return im,{'rect':rect,'ppu':float(field(mt,'spritePixelsToUnits','100')),'pivot':pivot,'filterMode':field(mt,'filterMode'),'spriteMeshType':field(mt,'spriteMeshType'),'textureCompression':field(mt,'textureCompression'),'alphaBounds':im.getbbox()}
if __name__=='__main__':
 for d in ['Evidence','Sources','Exports','Previews','References','Evidence/Roundtrip']:(OUT/d).mkdir(parents=True,exist_ok=True)
 if not (OUT/'Evidence/baseline.json').exists():
  paths=[p for base in ['Assets','ArtTools/Aseprite','Docs/Design','ProjectSettings','Packages'] for p in (ROOT/base).rglob('*') if p.is_file() and OUT not in p.parents]
  save('Evidence/baseline.json',{rel(p):sha(p) for p in paths});(OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT))
 guid={}
 for p in (ROOT/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (\w+)',read(p),re.M)
  if m:guid[m[1]]=rel(p.with_suffix(''))
 save('Evidence/guid-paths.json',guid)
 local={r['TextKey']:r for r in csv.DictReader(read(ROOT/'Assets/02_Scripts/Config/Localization/Source/Localization.csv').splitlines())}
 types=enum('Assets/02_Scripts/Data/TraitDefinition.cs','TraitEffectType');rtypes=enum('Assets/02_Scripts/Data/ReinforcementDefinition.cs','ReinforcementEffectType')
 runtime={rel(p):read(p).splitlines() for p in (ROOT/'Assets/02_Scripts').rglob('*.cs') if 'Editor' not in p.parts}
 entries=[];counts={};catalogmembers=set();exclusions=[]
 for kind,catname,key in [('Trait','TraitCatalog_Main','traitDefinitions'),('Reinforcement','Reinforcement Catalog','reinforcementDefinitions')]:
  cat=ROOT/'Assets/02_Scripts/Config/Catalog'/(catname+'.asset');ct=read(cat)
  block=re.search(r'^  '+key+r':\s*\n((?:  - .*\n)+)',ct,re.M)[1];members=re.findall(r'guid: (\w+)',block);catalogmembers.update(members);counts[kind]={'references':len(members),'uniqueDefinitions':len(set(members)),'catalog':rel(cat),'catalogSHA256':sha(cat)}
  assert len(members)==len(set(members))
  for uid in members:
   p=ROOT/guid[uid];t=read(p);id=field(t,'traitId' if kind=='Trait' else 'equipmentId');assert id
   icon=field(t,'icon');ig=re.search(r'guid: (\w+)',icon);sid=int(ref(t,'icon'));old=ROOT/guid[ig[1]];im,meta=iconmeta(old,sid);rp=OUT/'References'/(p.stem+'.png');im.save(rp)
   board=field(t,'developmentRoster','0')=='1';special=field(t,'requiredStoryPartAnalysis','0')!='0';legacy=kind=='Trait' and not board and not special and not id.startswith('boss_') and id!='pixel_curse'
   category=('Structural' if 'shared_' in id and id.endswith('_frame') and board else 'Board' if board else 'Research Special' if special else 'Hidden Boss' if id.startswith('boss_') else 'Story Curse' if id=='pixel_curse' else 'Legacy') if kind=='Trait' else {'0':'Legacy One Shot','1':'Rechargeable Consumable','2':'Active Reinforcement'}[field(t,'useType','1')]
   effects=[]
   if kind=='Trait':
    for lev,typ,val in re.findall(r'  - level: (\d+)\s+effectType: (\d+)\s+value: ([^\n]+)',t):effects.append({'level':int(lev),'type':types[typ],'value':float(val)})
   else:
    for m in re.finditer(r'  - effectType: (\d+)(.*?)(?=\n  - effectType:|\n  \w|\Z)',t,re.S):
     pars={x[1]:x[2] for x in re.finditer(r'^    (\w+): ([^\n]*)',m[2],re.M)};effects.append({'type':rtypes[m[1]],'parameters':pars})
   evidence=[]
   for typ in sorted({e['type'] for e in effects}):
    hits=[]
    for f,lines in runtime.items():
     if f.endswith(('TraitDefinition.cs','ReinforcementDefinition.cs')):continue
     for n,line in enumerate(lines,1):
      if ('TraitEffectType.' if kind=='Trait' else 'ReinforcementEffectType.')+typ in line:hits.append({'path':f,'line':n,'text':line.strip()})
    evidence.append({'effect':typ,'consumers':hits})
   names={lang:local.get(field(t,'displayNameKey'),{}).get(lang,'') for lang in ['ko','en']};descs={lang:local.get(field(t,'descriptionKey'),{}).get(lang,'') for lang in ['ko','en']}
   source=ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/Sources'/(p.stem+'.aseprite')
   entries.append({'catalog':catname,'catalogPath':rel(cat),'kind':kind,'id':id,'fileStem':p.stem,'displayName':field(t,'displayName'),'localizedName':names,'description':field(t,'description'),'localizedDescription':descs,'category':category,'branch':p.parent.name,'definition':rel(p),'definitionGUID':uid,'definitionSHA256':sha(p),'existingIcon':{'path':rel(old),'GUID':ig[1],'spriteFileID':sid,'binding':icon,**meta},'existingEditableReference':rel(source) if source.exists() else None,'referencePreview':rel(rp),'effects':effects,'consumerEvidence':evidence,'rawDefinition':t,'source':rel(OUT/'Sources'/(p.stem+'.aseprite')),'export':rel(OUT/'Exports'/(p.stem+'.png')),'proposedImport':'Assets/Art/ApprovedIntegration/EquipmentIconsFullSet/'+p.stem+'.png','expectedPPU':meta['ppu'],'verifiedMeaning':'PENDING REVIEW','productionStatus':'pending art'})
 for folder,script in [('TraitDefinition','TraitDefinition'),('ReinforcementDefinition','ReinforcementDefinition')]:
  for p in (ROOT/'Assets/02_Scripts/Config'/folder).rglob('*.asset'):
   uid=re.search(r'guid: (\w+)',read(Path(str(p)+'.meta')))[1]
   if uid in catalogmembers:continue
   hits=[]
   for target in list((ROOT/'Assets/01_Scenes').glob('*.unity'))+list((ROOT/'Assets/03_Prefabs').rglob('*.prefab')):
    if uid in read(target):hits.append(rel(target))
   exclusions.append({'path':rel(p),'GUID':uid,'reason':'not a live catalog member; blank template/experimental candidate','directScenePrefabConsumers':hits,'raw':read(p)})
 assert len({r['id'] for r in entries})==len(entries)
 entries.sort(key=lambda r:(r['kind']=='Reinforcement',int(re.match(r'(\d+)',r['fileStem'])[1]) if re.match(r'(\d+)',r['fileStem']) else 999))
 save('manifest.json',{'date':'2026-10-17','counts':counts,'entries':entries,'exclusions':exclusions});save('palette.json',json.loads(read(ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/equipment_spec.json'))['palette'])
 summary=[]
 for r in entries:
  eff='; '.join(sorted({e['type'] for e in r['effects']}));summary.append(f'{r["fileStem"]} | {r["category"]} | {r["displayName"]}\n  {r["description"]}\n  {eff}')
 (OUT/'Evidence/roster-summary.txt').write_text('\n'.join(summary),encoding='utf8')
 print('COUNTS',counts,'categories',dict(collections.Counter(r['category'] for r in entries)),'PPU',dict(collections.Counter(r['expectedPPU'] for r in entries)),'exclusions',[(r['path'],r['directScenePrefabConsumers']) for r in exclusions])
