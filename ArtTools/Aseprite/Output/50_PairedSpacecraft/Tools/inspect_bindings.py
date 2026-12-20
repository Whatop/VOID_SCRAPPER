from audit import *
g=json.loads(read(OUT/'Evidence/guid-paths.json'))
assets=['Assets/01_Scenes/Tutorial.unity','Assets/03_Prefabs/Enemy/Enemy_Basic.prefab']
assets += ['Assets/02_Scripts/Config/ProjectileDefinition/'+n+'.asset'for n in ['Projectile_MachineGun','Projectile_Shotgun','Projectile_Sniper','Projectile_Enemy']]
assets += [rel(p)for p in(ROOT/'Assets/02_Scripts/Settlement').glob('*ship.asset')]
assets += [rel(p)for p in(ROOT/'Assets/02_Scripts/Resources/VFX/Approved').glob('*.prefab')]
assets += ['Assets/03_Prefabs/PF_FX_Death_Common.prefab','Assets/03_Prefabs/PF_FX_MoveExhaust.prefab','Assets/03_Prefabs/Explosion.prefab','Assets/03_Prefabs/Object/HighValueWreck.prefab','Assets/03_Prefabs/Object/PF_SupplyContainer.prefab']
owners=[];renderers=[];images={};transforms=[];references=[];unresolved=[];seen=set();pending=list(assets)
while pending:
 filename=pending.pop(0)
 if filename in seen:continue
 seen.add(filename);path=ROOT/filename
 if not path.is_file():continue
 bb=blocks(path);go={k:field(t,'m_Name')for k,t in bb.items()if t.startswith('GameObject:')};trs={ref(t,'m_GameObject'):(k,t)for k,t in bb.items()if t.startswith(('Transform:','RectTransform:'))}
 def hierarchy(gid):
  parts=[go.get(gid,'?')];ps=set()
  while gid in trs:
   par=ref(trs[gid][1],'m_Father')
   if par not in bb or par in ps:break
   ps.add(par);gid=ref(bb[par],'m_GameObject');parts.insert(0,go.get(gid,'?'))
  return '/'.join(parts)
 for fid,t in bb.items():
  gid=ref(t,'m_GameObject');h=hierarchy(gid);tr=trs.get(gid,('',''))[1]
  sm=re.search(r'm_Script: \{fileID: \d+, guid: (\w+)',t);script=g.get(sm[1],'UNRESOLVED:'+sm[1])if sm else ''
  if script:owners.append(dict(asset=filename,fileID=fid,path=h,script=script,serialized=t,transform=tr))
  if t.startswith(('Transform:','RectTransform:')):transforms.append(dict(asset=filename,fileID=fid,path=h,serialized=t))
  follow=filename!='Assets/01_Scenes/Tutorial.unity' or any(s in script for s in ['/Player/','TutorialFlowController','PlayerHealth','PlayerArmor','PlayerDash','PlayerRuntime','PlayerWorldCharge','PlayerVisual','PlayerShip','Shield'])or t.startswith('Animator:')
  for uid in re.findall(r'guid: (\w+)',t):
   target=g.get(uid,'')
   if not target and uid!='0000000000000000f000000000000000':unresolved.append(dict(asset=filename,fileID=fid,guid=uid))
   if follow and target.endswith(('.prefab','.controller','.anim','.mat','.asset'))and not any(s in target for s in ['Dialogue','Localization','Catalog/','TraitDefinition','ReinforcementDefinition','Settlement/ShipCatalog','Background','Meteor','Asteroid','RegionDefinition','StructuralFrame']):pending.append(target)
   if target:references.append(dict(asset=filename,fileID=fid,fieldOwner=script,path=h,target=target,guid=uid))
  activeField=''
  for line in t.splitlines():
   fm=re.match(r'\s*(\w+):',line)
   if fm:activeField=fm[1]
   m=re.search(r'\{fileID: (-?\d+), guid: (\w+)',line)
   if not m:continue
   sid,uid=m.groups();ip=g.get(uid,'')
   if not ip.lower().endswith('.png'):continue
   key=uid+'_'+sid
   if key not in images:
    try:im,meta=sprite(ROOT/ip,sid)
    except Exception:continue
    target=OUT/'References'/(key+'.png');im.save(target);images[key]=dict(key=key,path=ip,GUID=uid,fileID=sid,reference=rel(target),**meta)
   renderers.append(dict(asset=filename,fileID=fid,path=h,key=key,field=activeField,script=script,serialized=t,transform=tr))
save('Evidence/owners.json',owners);save('Evidence/renderers.json',renderers);save('Evidence/images.json',list(images.values()));save('Evidence/transforms.json',transforms);save('Evidence/reference-graph.json',references);save('Evidence/scanned-assets.json',sorted(seen));save('Evidence/unresolved-guids.json',unresolved)
print('Read-only graph:',len(seen),'files;',len(owners),'owners;',len(images),'sprite references. Graph is not proof of active use.')
for o in owners:
 if o['asset']=='Assets/03_Prefabs/Enemy/Enemy_Basic.prefab' or (o['asset'].endswith('Tutorial.unity')and any(s in o['script']for s in ['/Player/','PlayerDash','PlayerHealth','PlayerArmor'])):
  print(o['fileID'],o['path'],o['script'])
