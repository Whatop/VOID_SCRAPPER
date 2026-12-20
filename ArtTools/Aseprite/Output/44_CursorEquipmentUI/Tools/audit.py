"""Read-only project audit; writes exclusively into this additive handoff folder."""
from pathlib import Path
import hashlib,json,re,subprocess,collections
from PIL import Image
OUT=Path(__file__).resolve().parents[1]
ROOT=OUT.parents[3]
def read(p): return p.read_text(encoding='utf-8-sig',errors='replace')
def rel(p): return p.relative_to(ROOT).as_posix()
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,data): (OUT/name).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
def field(t,k,default=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*(?:\n    [^\n]+)*)',t,re.M)
 if not m:return default
 v=m[1].replace('\n    ',' ')
 if v.startswith('"'):
  try:return json.loads(v)
  except:pass
 return v
def blocks(p):return {m[2]:m[3] for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',read(p),re.S)}
def ref(t,k):
 m=re.search(re.escape(k)+r': \{fileID: (-?\d+)',t);return m[1] if m else ''
def enum(path,name):
 t=re.search(r'enum '+name+r'\s*\{(.*?)\}',read(ROOT/path),re.S)[1]
 t=re.sub(r'//[^\n]*','',t);out={};i=0
 for x in t.split(','):
  x=x.strip()
  if not x:continue
  if '=' in x:n,v=x.split('=');i=int(v.strip());x=n.strip()
  out[str(i)]=x;i+=1
 return out
if __name__=='__main__':
 for d in ['Evidence','Sources','Exports','Previews','Proposals']: (OUT/d).mkdir(exist_ok=True)
 if not (OUT/'Evidence/baseline.json').exists():
  paths=[p for base in ['Assets','ProjectSettings','Packages','ArtTools/Aseprite'] for p in (ROOT/base).rglob('*') if p.is_file() and OUT not in p.parents]
  save('Evidence/baseline.json',{rel(p):sha(p) for p in paths})
  (OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
 guid={}
 for p in (ROOT/'Assets').rglob('*.meta'):
  m=re.search(r'^guid: (\w+)',read(p),re.M)
  if m:guid[m[1]]=p.with_suffix('')
 save('Evidence/guid-paths.json',{k:rel(v) for k,v in guid.items()})
 scene=ROOT/'Assets/01_Scenes/Settlement.unity';b=blocks(scene)
 manager=next(t for t in b.values() if 'guid: e2606412dcdccc544a01f0fa71e517b6' in t)
 states=['Default','Hover','Pressed','Disabled','Upgrade','Select','Launch','Crosshair'];cursor=[]
 for m in re.finditer(r'  - cursorType: (\d+)\n(.*?)(?=  - cursorType:|\Z)',manager,re.S):
  t=m[2];g=re.search(r'texture:.*guid: (\w+)',t)[1];p=guid[g]
  cursor.append({'enum':int(m[1]),'state':states[int(m[1])],'texture':rel(p),'size':Image.open(p).size,'hotspot':field(t,'  hotspot'), 'serialized':t.strip()})
 targets=[]
 for p in list((ROOT/'Assets/01_Scenes').glob('*.unity'))+list((ROOT/'Assets/03_Prefabs').rglob('*.prefab')):
  bb=blocks(p)
  for ident,t in bb.items():
   if 'guid: 645391e4d39e06e448f9f71e90384a10' in t:
    targets.append({'asset':rel(p),'object':field(bb.get(ref(t,'m_GameObject'),''),'m_Name'),'fileID':ident,'hover':field(t,'hoverCursor'),'pressed':field(t,'pressedCursor'),'disabled':field(t,'disabledCursor'),'selectable':ref(t,'selectable') or ref(t,'referenceSelectable')})
 save('cursor-current.json',{'manager':rel(scene),'presets':cursor,'targets':targets})
 old=json.loads(read(ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/inventory.json'))
 old={x['id']:x for x in old}
 source_root=ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons'
 ct=read(ROOT/'Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset')
 cr=read(ROOT/'Assets/02_Scripts/Config/Catalog/Reinforcement Catalog.asset')
 types=enum('Assets/02_Scripts/Data/TraitDefinition.cs','TraitEffectType')
 rt=enum('Assets/02_Scripts/Data/ReinforcementDefinition.cs','ReinforcementEffectType')
 records=[]
 for kind in ['Trait','Reinforcement']:
  for p in sorted((ROOT/('Assets/02_Scripts/Config/'+kind+'Definition')).rglob('*.asset')):
   t=read(p);id=field(t,'traitId' if kind=='Trait' else 'equipmentId');g=re.search(r'guid: (\w+)',read(Path(str(p)+'.meta')))[1]
   icon=field(t,'icon');mi=re.search(r'guid: (\w+)',icon);ip=guid.get(mi[1]) if mi else None
   src=source_root/'Sources'/(p.stem+'.aseprite');exp=source_root/'Exports'/(p.stem+'.png')
   dedicated=src.exists() and exp.exists();catalog=g in (ct if kind=='Trait' else cr)
   roster=field(t,'developmentRoster','0')=='1';research=field(t,'requiredStoryPartAnalysis','0')!='0'
   status='development roster' if roster else 'research special' if research else 'hidden boss' if id.startswith('boss_') else 'story Curse' if 'curse' in id else 'compatibility legacy' if kind=='Trait' else 'catalog reinforcement' if catalog else 'uncatalogued reinforcement'
   rawfields={m[1]:field(t,m[1]) for m in re.finditer(r'^  ([a-zA-Z]\w*):',t,re.M) if not m[1].startswith('m_')}
   effects=[]
   for m in re.finditer(r'  - level: (\d+)\n    effectType: (\d+)\n    value: ([^\n]+)',t):effects.append({'level':int(m[1]),'effect':types.get(m[2],m[2]),'value':m[3]})
   if kind=='Reinforcement':
    for m in re.finditer(r'  - effectType: (\d+)(.*?)(?=\n  - effectType:|\n  \w|\Z)',t,re.S):effects.append({'effect':rt.get(m[1],m[1]),'parameters':m[2].strip()})
   records.append({'id':id,'kind':kind,'status':status,'in_catalog':catalog,'definition':rel(p),'definition_guid':g,'name':field(t,'displayName'),'description':field(t,'description'),'max_level':field(t,'maxLevel','not a levelled trait'),'effects':effects,'scrap_cost':field(t,'manufacturingScrapCost','not a manufacturing recipe'),'core_cost':field(t,'manufacturingCoreCost','not a manufacturing recipe'),'current_icon':rel(ip) if ip else None,'icon_guid':mi[1] if mi else None,'source':rel(src) if dedicated else old.get(id,{}).get('source'),'dedicated_41':dedicated,'prepared_export':rel(exp) if dedicated else None,'matches_prepared_pixels':Image.open(ip).convert('RGBA').tobytes()==Image.open(exp).convert('RGBA').tobytes() if dedicated and ip and ip.exists() else None,'proposed_asset':rel(ip) if ip else None,'decision':'reuse unchanged; do not rebind in this art pass','serialized_fields':rawfields})
 save('equipment-live-inventory.json',records)
 # Saved UI evidence: component references and RectTransforms, not inferred runtime geometry.
 ui=[]
 for p in [ROOT/'Assets/03_Prefabs/TestSlotButton.prefab',scene,ROOT/'Assets/01_Scenes/Expedition.unity']:
  if not p.exists():continue
  bb=blocks(p);obj={k:field(t,'m_Name') for k,t in bb.items() if t.startswith('GameObject:')}
  for k,t in bb.items():
   name=obj.get(ref(t,'m_GameObject'),'')
   if any(s in name.lower() for s in ['reward','reinforc','curitem','icon','frame','marker','equipment','description','detail','amount','kind']):
    if t.startswith('RectTransform:') or ('m_FontSize' in t):ui.append({'asset':rel(p),'name':name,'fileID':k,'serialized':t})
 save('Evidence/saved-ui-components.json',ui)
 print(json.dumps({'baseline_files':len(json.loads(read(OUT/'Evidence/baseline.json'))),'cursor_targets':len(targets),'equipment':len(records),'trait_catalog':sum(x['kind']=='Trait' and x['in_catalog'] for x in records),'reinforcement_catalog':sum(x['kind']=='Reinforcement' and x['in_catalog'] for x in records),'statuses':dict(collections.Counter(x['status'] for x in records)),'dedicated':sum(x['dedicated_41'] for x in records),'dedicated_bound_pixel_matches':sum(x['matches_prepared_pixels']==True for x in records)},indent=2))
