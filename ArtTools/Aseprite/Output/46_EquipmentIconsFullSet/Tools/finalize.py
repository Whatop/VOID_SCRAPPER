from audit import *
from PIL import ImageChops
from html.parser import HTMLParser
M=json.loads(read(OUT/'manifest.json'));rows=M['entries'];validation=json.loads(read(OUT/'Evidence/source-export-validation.json'))
assert validation['passed'] and len(validation['assets'])==113
assert {r['id']for r in rows}=={r['id']for r in validation['assets']}
assert len(rows)==len({r['id']for r in rows})==113
assert len(list((OUT/'Sources').glob('*.aseprite')))==len(list((OUT/'Exports').glob('*.png')))==113
for count in M['counts'].values():assert sha(ROOT/count['catalog'])==count['catalogSHA256'],'Catalog drift'
hashes={s:{} for s in [64,24,18,10]};alphaHashes={s:{}for s in [64,18,10]};differences=[];layerContributions=[]
for r in rows:
 assert sha(ROOT/r['definition'])==r['definitionSHA256'],r['id']+' definition drift'
 src=ROOT/r['source'];png=ROOT/r['export'];assert src.exists() and png.exists()
 assert src.read_bytes()[4:6]==b'\xe0\xa5','Aseprite header'
 im=Image.open(png).convert('RGBA');assert im.size==(64,64)
 assert im.tobytes()==Image.open(OUT/'Evidence/Roundtrip'/png.name).convert('RGBA').tobytes()
 old=Image.open(ROOT/r['referencePreview']).convert('RGBA').resize((64,64),Image.Resampling.NEAREST);assert im.tobytes()!=old.tobytes(),r['id']+' unchanged original'
 for size in hashes:
  small=im.resize((size,size),Image.Resampling.NEAREST);h=hashlib.sha256(small.tobytes()).hexdigest();hashes[size].setdefault(h,[]).append(r['id'])
  if size in alphaHashes:alphaHashes[size].setdefault(hashlib.sha256(small.getchannel('A').tobytes()).hexdigest(),[]).append(r['id'])
 layers=[Image.open(OUT/'Evidence/LayerIntermediates'/(r['fileStem']+'__'+str(i)+'.png')).convert('RGBA')for i in range(5)]
 contribution=[]
 for skip in range(5):
  other=Image.new('RGBA',(64,64))
  for i,layer in enumerate(layers):
   if i!=skip:other.alpha_composite(layer)
  n=sum(a!=b for a,b in zip(im.get_flattened_data(),other.get_flattened_data()));contribution.append(n)
 layerContributions.append({'id':r['id'],'visibleChangedPixelsWhenLayerHidden':contribution})
 r.update({'sourceSHA256':sha(src),'exportSHA256':sha(png),'productionStatus':'complete editable art; not integrated in Unity','unresolvedMeaning':False})
 normalized=r['kind']=='Trait' and r['category'] in ['Board','Structural','Research Special']
 r['worldPickupReview']={'cameraPixelsPerUnit':32,'authoredRootScale':1,'authoredIconScale':1,'manufacturableNormalization':normalized,'expectedCanvasScreenPixels':64/100*32 if normalized else 64/r['expectedPPU']*32,'normalFieldDropAllowed':field(r['rawDefinition'],'preventFieldDrop','0')!='1'}
 r['localizationProvenance']='Trait localized key when populated, otherwise saved displayName/description fallback; Reinforcement uses saved fields. English review name is explanatory only.'
 if r['category']=='Structural':r['additionalMeaningEvidence']=['Assets/02_Scripts/Core/Flow/RunContext.cs','Assets/02_Scripts/Data/StructuralFrameProfile.cs','Assets/02_Scripts/Player/PlayerRuntimeStatApplier.cs','Docs/Design/EQUIPMENT_FINAL_ROSTER.md']
 if r['id']=='pixel_curse':r['additionalMeaningEvidence']=[r['definition'],'Assets/02_Scripts/Player/PlayerRuntimeStatApplier.cs'];r['worldPickupReview']['normalFieldDropAllowed']=False
 if r['id'] in ['rf_repair_drone','rf_guard_drone','rf_mg_guidance_drone']:r['additionalIconConsumer']={'path':'Assets/02_Scripts/Player/PlayerSupportDroneController.cs','line':100,'prefab':'Assets/03_Prefabs/Reinforcement/PF_PlayerSupportDrone.prefab','authoredScale':.42,'expectedScreenCanvasPixels':64/100*.42*32}
duplicates={str(s):[v for v in hashes[s].values()if len(v)>1]for s in hashes};maskduplicates={str(s):[v for v in alphaHashes[s].values()if len(v)>1]for s in alphaHashes}
assert not any(duplicates.values()),duplicates
save('Evidence/uniqueness-and-layers.json',{'rgbaDuplicates':duplicates,'alphaSilhouetteDuplicates':maskduplicates,'layerContributions':layerContributions,'meaning':'Exact uniqueness and visible layer contribution are not human recognition tests.'})
save('manifest.json',M)
mapping=[{k:r[k]for k in ['catalog','id','displayName','reviewNameEnglish','category','definition','definitionGUID','existingIcon','verifiedMeaning','source','sourceSHA256','export','exportSHA256','proposedImport','expectedImport','worldPickupReview','productionStatus']}for r in rows]
save('integration-map.json',mapping)
base=json.loads(read(OUT/'Evidence/baseline.json'));changed=[];missing=[]
for path,h in base.items():
 p=ROOT/path
 if not p.exists():missing.append(path)
 elif sha(p)!=h:changed.append(path)
protected=[p for p in base if p.startswith(('ArtTools/Aseprite/Output/41_EquipmentIcons/','ArtTools/Aseprite/Output/44_CursorEquipmentUI/')) or p in {r['existingIcon']['path']for r in rows} or p in {r['definition']for r in rows}]
assert not any(p in changed+missing for p in protected),'Protected source/catalog/icon changed'
before=read(OUT/'Evidence/git-status-before.txt').splitlines();after=subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT).decode('utf8',errors='replace');(OUT/'Evidence/git-status-after.txt').write_text(after,encoding='utf8')
newstatus=[x for x in after.splitlines()if x not in before];unexpected=[x for x in newstatus if '46_EquipmentIconsFullSet/' not in x]
pres={'baselineFiles':len(base),'unchangedFiles':len(base)-len(changed)-len(missing),'changedOutsidePack':changed,'missingOutsidePack':missing,'protectedReferenceFiles':len(protected),'protectedFilesUnchanged':True,'gitStatusNewOutsidePack':unexpected,'authorizedWriteScope':rel(OUT),'commitOrPushPerformed':False}
save('Evidence/preservation.json',pres)
counts=dict(collections.Counter(r['category']for r in rows));ppu=dict(collections.Counter(str(r['expectedPPU'])for r in rows));native=list((OUT/'Previews').glob('*_480x270.png'))
completion={'artCoverage':{'traits':72,'reinforcements':41,'total':113,'sources':113,'exports':113,'unresolvedEntries':0},'categories':counts,'excludedTemplates':M['exclusions'],'sourceValidation':validation['passed'],'sourceCompositePixels':validation['pixelsCompared'],'editableLayerPixels':validation['layerPixelsCompared'],'nativeMockups':len(native),'magnifiedMockups':len(list((OUT/'Previews').glob('*_4x.png'))),'rgbaDuplicatesAtReviewedSizes':duplicates,'expectedPPUCounts':ppu,'preservation':pres,'unityImportCompile':False,'unityTestRunner':False,'newPlayMode':False,'humanGameplayAcceptance':False}
save('Evidence/completion.json',completion)
print(json.dumps(completion,ensure_ascii=True,indent=2));print('Layers with no visible contribution',[(r['id'],r['visibleChangedPixelsWhenLayerHidden'])for r in layerContributions if 0 in r['visibleChangedPixelsWhenLayerHidden']])
