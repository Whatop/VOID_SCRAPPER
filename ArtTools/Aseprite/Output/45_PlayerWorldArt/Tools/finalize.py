from audit import *
rows=json.loads((OUT/'asset-map.json').read_text(encoding='utf8'))
lines=['# Exact asset mapping','', 'All paths below are relative to this pack unless they begin with `Assets/`. Production means authorized artwork delivery; Unity integration and acceptance remain pending. No existing production file was replaced.','', '| New asset | Existing owner | Old texture | Canvas / PPU / scale |','|---|---|---|---|']
for r in rows:
 p=r['production'];n=r['id'];dims='x'.join(map(str,r['dimensions']));sc=p.get('worldScale','see concept note')
 lines.append(f'| {n} | `{p.get("asset","Concept only")}` | `{p.get("oldTexture","Procedural particles; no current sprite replacement")}` | {dims} / {r["ppu"]:g} / {sc} |')
lines+=['','Every asset uses center pivot (0.5,0.5), Single Sprite, no trimming, no animation. Sources and PNGs have matching stems.','']
for r in rows:
 p=r['production'];lines+=['## '+r['id'],'',f'- Editable: [{Path(r["source"]).name}]({Path(r["source"]).relative_to(OUT).as_posix()})',f'- Export: [{Path(r["export"]).name}]({Path(r["export"]).relative_to(OUT).as_posix()})',f'- Status: {r["status"]}.']
 if 'rendererFileID' in p:
  lines +=[f'- Renderer: `{p["rendererPath"]}` / fileID `{p["rendererFileID"]}`.',f'- Old reference: GUID `{p["oldGUID"]}`, sprite fileID `{p["oldSpriteFileID"]}`, rect `{p["oldRect"]}`.',f'- Native canvas: `{p["nativeCanvas"]}`; solid bounds size: `{p["nativeSolid"]}` pixels.',f'- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/{r["id"]}.png`.']
 lines +=['- '+r['notes'],'']
(OUT/'ASSET_MAPPING.md').write_text('\n'.join(lines),encoding='utf8')
guid=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'));prior=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'));checks=[]
for name in ['Tutorial','Expedition']:
 p=ROOT/'Assets/01_Scenes'/(name+'.unity');old=next(o for o in prior if o['asset']==rel(p));new=inspect(p,guid)
 def presentation(o):
  return {'body':[r for r in o['renderers'] if r['path'].endswith('/Body_StaticSprite')],'anchors':[r for r in o['anchors'] if '/Player/' in r['path']]}
 checks.append({'scene':rel(p),'bodyAndAnchorsUnchangedSinceAudit':json.dumps(presentation(old),sort_keys=True)==json.dumps(presentation(new),sort_keys=True),'currentSceneSHA256':sha(p)})
 assert checks[-1]['bodyAndAnchorsUnchangedSinceAudit'],name+' presentation changed; refresh previews before delivery'
save('Evidence/final-geometry-recheck.json',checks)
pres=json.loads((OUT/'Evidence/preservation.json').read_text(encoding='utf8'))
originals=[k for k in json.loads((OUT/'Evidence/baseline.json').read_text(encoding='utf8')) if k.startswith(('ArtTools/Aseprite/','Assets/Art/','Assets/Space Kit/'))]
assert not set(originals)&set(pres['changed'])
save('Evidence/approved-art-preservation.json',{'artFilesChecked':len(originals),'allUnchanged':True,'scope':['ArtTools/Aseprite excluding this pack','Assets/Art','Assets/Space Kit'],'geometryRechecked':checks})
print('Final mapping written; original art unchanged:',len(originals),'; saved player geometry unchanged in both scenes.')
