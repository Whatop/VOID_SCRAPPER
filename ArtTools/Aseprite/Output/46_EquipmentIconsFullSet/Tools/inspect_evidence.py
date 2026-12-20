from audit import *
m=json.loads(read(OUT/'manifest.json')); rows=m['entries'];guid=json.loads(read(OUT/'Evidence/guid-paths.json'))
font=ImageFont.load_default(size=10)
for group in ['Trait','Reinforcement']:
 rr=[r for r in rows if r['kind']==group];im=Image.new('RGB',(800,((len(rr)+9)//10)*92),(18,25,35));d=ImageDraw.Draw(im)
 for i,r in enumerate(rr):
  x=i%10*80;y=i//10*92;ic=Image.open(ROOT/r['referencePreview']);im.paste(ic,(x+8,y),ic);d.text((x+3,y+66),r['fileStem'][:2]+' '+r['id'].split('_')[-1][:8],font=font,fill='white')
 im.save(OUT/'References'/(group+'_current_contact.png'))
scripts={k:v for k,v in guid.items() if v.endswith(('TraitDefinition.cs','ReinforcementDefinition.cs'))}
excluded=[]
members={r['definitionGUID'] for r in rows}
for p in (ROOT/'Assets').rglob('*.asset'):
 t=read(p)
 if not any('guid: '+g in t for g in scripts):continue
 uid=re.search(r'^guid: (\w+)',read(Path(str(p)+'.meta')),re.M)[1]
 if uid in members:continue
 refs=[rel(q) for q in (ROOT/'Assets').rglob('*') if q.is_file() and q.suffix in ['.asset','.prefab','.unity'] and q!=p and uid in read(q)]
 excluded.append({'path':rel(p),'GUID':uid,'id':field(t,'traitId') or field(t,'equipmentId'),'reason':'Uncataloged blank authoring template; no identity/effects.','serializedConsumers':refs})
m['exclusions']=excluded;save('manifest.json',m)
lines=[]
for r in rows:
 if r['kind']=='Reinforcement':
  for e in r['effects']:
   if e['type']!='SpawnPrefabAtPlayer':continue
   pg=re.search(r'guid: (\w+)',e['parameters'].get('prefab',''));p=ROOT/guid[pg[1]];t=read(p)
   components=[guid[g] for g in re.findall(r'm_Script: \{fileID: \d+, guid: (\w+)',t) if g in guid]
   r['spawnedPrefabEvidence']={'prefab':rel(p),'components':components};lines.append(r['id']+' '+rel(p)+'\n'+'\n'.join(components))
save('manifest.json',m)
(OUT/'Evidence/spawned-prefab-consumers.txt').write_text('\n\n'.join(lines),encoding='utf8')
print('Excluded',excluded);print('\n\n'.join(lines))
