from audit import *
a=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'))
g=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'))
refs=[]
for pack in ['39_CurseStatusVFX','40_PlayerRectTraceStates']:
 for p in (ROOT/'ArtTools/Aseprite/Output'/pack).glob('*.aseprite'):
  if pack.startswith('40') and 'Neutral' not in p.name:continue
  dst=OUT/'References/Sources'/p.name;dst.parent.mkdir(exist_ok=True)
  if not dst.exists():shutil.copy2(p,dst)
  refs.append(dst.as_posix())
save('Evidence/reference-source-list.json',refs)
targets={str(v):k for k,v in g.items() if any(v==o['asset'] for o in a if '/Object/' in o['asset'] or '/NPC/' in o['asset'])}
uses={p:[] for p in targets}
for folder in ['Assets/01_Scenes','Assets/03_Prefabs','Assets/02_Scripts/Config']:
 for p in (ROOT/folder).rglob('*'):
  if p.suffix not in ['.unity','.prefab','.asset']:continue
  t=read(p)
  for target,uid in targets.items():
   for n,line in enumerate(t.splitlines(),1):
    if uid in line:uses[target].append({'path':rel(p),'line':n,'binding':line.strip()})
save('Evidence/prefab-consumers.json',uses)
report=[]
for o in a:
 if '/NPC/' not in o['asset'] and '.unity' not in o['asset']:continue
 r=next((r for r in o['renderers'] if r['path'].endswith('/NPCSprite') or r['path'].endswith('/Body_StaticSprite')),None)
 if not r:continue
 bodychain=r['scale_chain'];bodyScale=r['world_scale']
 # Coordinates relative to body in its unrotated rest hierarchy. Each chain is retained in the audit.
 def absolute(c):
  pos=[0,0];sc=[1,1]
  for tr in c:
   for i in range(2):pos[i]+=sc[i]*tr['position'][i];sc[i]*=tr['scale'][i]
  return pos
 bodypos=absolute(bodychain);anchors=[]
 for ac in o['anchors']:
  if '/Player/' not in ac['path'] and '.unity' in o['asset']:continue
  pos=absolute(ac['scale_chain']);px=[(pos[0]-bodypos[0])/bodyScale[0]*r['ppu']+r['rect']['width']*r['pivot']['x'],r['rect']['height']*(1-r['pivot']['y'])-(pos[1]-bodypos[1])/bodyScale[1]*r['ppu']]
  anchors.append({'path':ac['path'],'fileID':ac['fileID'],'localPosition':ac['position'],'sourcePixelAtRest':px,'worldOffsetAtRest':[pos[i]-bodypos[i] for i in range(2)]})
 owners=[]
 for v in o['owners']:
  if any(k in v['script'] for k in ['FieldNpc','Thruster','PlayerVisualState','PlayerShip','TutorialFlow']):owners.append(v)
 report.append({'asset':o['asset'],'body':r,'anchors':anchors,'owners':owners,'colliders':[c for c in o['colliders'] if '/Player' in c['path'] or '/NPC/' in o['asset']]})
save('Evidence/anchors-and-owners.json',report)
for o in report:
 print(o['asset']);print('BODY',o['body']['native_canvas'],o['body']['alpha_bounds']);print('ANCHORS',o['anchors'])
