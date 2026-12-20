from audit import *
g=json.loads(read(OUT/'Evidence/guid-paths.json'))
assets=['Assets/01_Scenes/Tutorial.unity','Assets/01_Scenes/Boot.unity','Assets/03_Prefabs/Object/PF_SupplyContainer.prefab','Assets/03_Prefabs/Object/HighValueWreck.prefab']
assets += [rel(p)for p in(ROOT/'Assets/02_Scripts/Settlement').glob('*ship.asset')]
scene=blocks(ROOT/assets[0]);flow=scene['1071186337']
for section,end in [('combatEnemyPrefabs','combatEnemyArrivalPositions')]:
 for uid in re.findall(r'guid: (\w+)',flow.split('  '+section+':')[1].split('  '+end+':')[0]):assets.append(g[uid])
# Follow prefab reward sources. This graph establishes references, not interval use.
pending=list(assets);seen=set();owners=[];renderers=[];images={};transforms=[];assetrefs=[]
while pending:
 filename=pending.pop(0)
 if filename in seen:continue
 seen.add(filename);path=ROOT/filename
 if not path.is_file():continue
 bb=blocks(path);go={k:field(t,'m_Name')for k,t in bb.items()if t.startswith('GameObject:')};trs={ref(t,'m_GameObject'):(k,t)for k,t in bb.items()if t.startswith(('Transform:','RectTransform:'))}
 def hierarchy(gid):
  parts=[go.get(gid,'?')];parents=set()
  while gid in trs:
   par=ref(trs[gid][1],'m_Father')
   if par not in bb or par in parents:break
   parents.add(par);gid=ref(bb[par],'m_GameObject');parts.insert(0,go.get(gid,'?'))
  return '/'.join(parts)
 for fid,t in bb.items():
  gid=ref(t,'m_GameObject');h=hierarchy(gid);tr=trs.get(gid,('',''))[1]
  sm=re.search(r'm_Script: \{fileID: \d+, guid: (\w+)',t);script=g.get(sm[1],'')if sm else ''
  relevant=any(script.endswith('/'+s+'.cs')for s in ['TutorialFlowController','PlayerShipVisualController','PlayerVisualStateController','PlayerRuntimeStatApplier','HarvestObjectHealth','RewardDropper','RewardPickup','TraitPickup','ReinforcementPickup','SpriteRandomizer','HarvestObjectVisual','HarvestObjectDamageVisual','ShipDefinition','ShipCatalog','RewardDefinition','EnemyHealth','PoolManager'])
  if script and (relevant or ('Object/'in filename and 'Meteor'not in filename)):owners.append(dict(asset=filename,fileID=fid,path=h,script=script,serialized=t,transform=tr))
  if t.startswith(('Transform:','RectTransform:')):transforms.append(dict(asset=filename,fileID=fid,path=h,serialized=t))
  if 'm_SourcePrefab:'in t:
   uid=re.search(r'm_SourcePrefab:.*guid: (\w+)',t)[1];assetrefs.append(dict(asset=filename,fileID=fid,prefab=g.get(uid),serialized=t))
  if (relevant or 'm_SourcePrefab:'in t)and filename not in ['Assets/01_Scenes/Boot.unity']:
   for uid in re.findall(r'guid: (\w+)',t):
    target=g.get(uid,'')
    if target.endswith(('.prefab','.asset')) and not any(s in target for s in ['Dialogue','Localization','TraitDefinition','ReinforcementDefinition']):pending.append(target)
  for match in re.finditer(r'^\s*(\w+): \{fileID: (-?\d+), guid: (\w+)',t,re.M):
   fieldname,sid,uid=match.groups();ip=g.get(uid,'')
   if not ip.lower().endswith('.png'):continue
   key=uid+'_'+sid
   if key not in images:
    try:im,meta=sprite(ROOT/ip,sid)
    except Exception:continue
    name=key+'.png';im.save(OUT/'References'/name);images[key]=dict(key=key,path=ip,GUID=uid,fileID=sid,reference=rel(OUT/'References'/name),**meta)
   renderers.append(dict(asset=filename,fileID=fid,path=h,key=key,field=fieldname,script=script,serialized=t,transform=tr))
save('Evidence/owners.json',owners);save('Evidence/renderers.json',renderers);save('Evidence/images.json',list(images.values()));save('Evidence/transforms.json',transforms);save('Evidence/prefab-instances.json',assetrefs);save('Evidence/scanned-assets.json',sorted(seen))
for o in owners:
 if o['script'].endswith(('HarvestObjectHealth.cs','RewardDropper.cs','RewardPickup.cs','ShipDefinition.cs'))or o['asset']in assets[2:4]:
  print('\n',o['asset'],o['fileID'],o['script'])
  if o['script'].endswith('RewardPickup.cs')or o['asset']in assets[2:4]:
   print('\n'.join(l for l in o['serialized'].splitlines()if any(x in l for x in ['Sprite','sprites','sprite','reward','Reward','Definition','visual','Visual','objectKind','maxHp','damage','Damage'])))
  for uid in re.findall(r'guid: (\w+)',o['serialized']):
   if g.get(uid,'').endswith(('.prefab','.asset')):print(' ->',g[uid])
print('Scanned',len(seen),'files;',len(images),'unique sprite refs')
