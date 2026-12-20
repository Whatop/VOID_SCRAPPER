from audit import *
guid=json.loads(read(OUT/'Evidence/guid-paths.json'))
def vec(t,key):
 m=re.search(re.escape(key)+r': \{([^}]+)',t);return {a:float(b)for a,b in re.findall(r'(\w+): ([-+\d.e]+)',m[1])}if m else {}
records=[]
for asset in ['Assets/01_Scenes/Tutorial.unity','Assets/01_Scenes/Expedition.unity','Assets/03_Prefabs/Enemy/Enemy_Basic.prefab']:
 b=blocks(ROOT/asset);gos={k:field(t,'m_Name')for k,t in b.items()if t.startswith('GameObject:')};trs={ref(t,'m_GameObject'):k for k,t in b.items()if t.startswith('Transform:')}
 def chain(tid):
  chain=[]
  while tid in b:
   t=b[tid];chain.insert(0,tid);tid=ref(t,'m_Father')
  return chain
 def trdata(tid):
  sx=sy=1.;x=y=0.
  for k in chain(tid):
   t=b[k];p=vec(t,'m_LocalPosition');s=vec(t,'m_LocalScale');x+=p.get('x',0)*sx;y+=p.get('y',0)*sy;sx*=s.get('x',1);sy*=s.get('y',1)
  return dict(path='/'.join(gos.get(ref(b[k],'m_GameObject'),'?')for k in chain(tid)),fileID=tid,localPosition=vec(b[tid],'m_LocalPosition'),localScale=vec(b[tid],'m_LocalScale'),worldScale=[sx,sy],worldPositionAtSavedRest=[x,y],localRotation=vec(b[tid],'m_LocalRotation'))
 entries=[]
 for fid,t in b.items():
  gid=ref(t,'m_GameObject');tid=trs.get(gid);td=trdata(tid)if tid else {};path=td.get('path','')
  if not ('/Player' in path or 'Enemy_Basic'in path):continue
  sm=re.search(r'm_Script: \{fileID: \d+, guid: (\w+)',t);script=guid.get(sm[1],'')if sm else ''
  if t.startswith(('Transform:','CircleCollider2D:','PolygonCollider2D:','SpriteRenderer:','Rigidbody2D:'))or any(n in script for n in ['PlayerVisualState','PlayerShipVisual','ShipDeathBreakup','EnemyHealth','EnemyAttack','EnemyBaseAI','Thruster']):
   entry=dict(fileID=fid,type=t.split(':',1)[0],script=script,transform=td,serialized=t)
   if 'Collider2D:'in t:entry.update(radius=field(t,'m_Radius'),offset=vec(t,'m_Offset'),isTrigger=field(t,'m_IsTrigger'),polygon=[list(map(float,v))for v in re.findall(r'- \{x: ([-\d.e]+), y: ([-\d.e]+)\}',t)])
   entries.append(entry)
 records.append(dict(asset=asset,entries=entries))
save('Evidence/current-geometry.json',records)
definitions=[]
for n in ['01_basic_ship','02_shotgun_ship','03_sniper_ship']:
 path='Assets/02_Scripts/Settlement/'+n+'.asset';t=read(ROOT/path);definitions.append(dict(path=path,shipId=field(t,'shipId'),previewSprite=field(t,'previewSprite'),machineGunSprite=field(t,'machineGunSprite'),shotgunSprite=field(t,'shotgunSprite'),sniperSprite=field(t,'sniperSprite')))
t=read(ROOT/'Assets/01_Scenes/Tutorial.unity');roster=re.search(r'  combatEnemyPrefabs:\n(.*?)  combatEnemyArrivalPositions:',t,re.S)[1]
save('Evidence/identity-and-roster.json',dict(shipDefinitions=definitions,tutorialRoster=[guid[x]for x in re.findall(r'guid: (\w+)',roster)],uniqueEnemyDesigns=len(set(re.findall(r'guid: (\w+)',roster)))))
paths=['45_PlayerWorldArt/Production/Sources/Tutorial_Craft_Normal.aseprite','48_PreCurseObjects/Sources/Craft_MachineGun_Smooth.aseprite','48_PreCurseObjects/Sources/Craft_Shotgun_Smooth.aseprite','48_PreCurseObjects/Sources/Craft_Sniper_Smooth.aseprite','49_PreCurseCombat/Sources/Enemy_Basic_Smooth.aseprite','03_RaiderEnemy/raider_basic.aseprite']
lua="local out=app.params.out;local root=app.params.root;local r={}\n"
for p in paths:
 lua+="do local p="+json.dumps(p)+";local s=assert(app.open(root..'/ArtTools/Aseprite/Output/'..p));local l={};for _,v in ipairs(s.layers)do l[#l+1]=v.name end;r[#r+1]={path=p,width=s.width,height=s.height,layers=l,frames=#s.frames,tags=#s.tags};s:close()end\n"
lua+="local f=assert(io.open(out..'/Evidence/reference-source-inspection.json','w'));f:write(json.encode(r));f:close()"
(OUT/'Tools/inspect_sources.lua').write_text(lua,encoding='utf8')
r=subprocess.run(['D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe','-b','--script-param','out='+str(OUT),'--script-param','root='+str(ROOT),'--script',str(OUT/'Tools/inspect_sources.lua')],capture_output=True,creationflags=0x08000000)
(OUT/'Evidence/reference-source-inspection.log').write_bytes(r.stdout+r.stderr)
assert (OUT/'Evidence/reference-source-inspection.json').exists()
print('Saved live geometry, collider, identity and roster evidence; six original masters opened without saving.')
