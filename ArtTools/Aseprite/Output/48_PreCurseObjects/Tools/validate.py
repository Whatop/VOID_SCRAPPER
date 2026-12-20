from audit import *
import numpy as np,concurrent.futures
manifest=json.loads(read(OUT/'pair-manifest.json'));pairs=manifest['pairs'];checks=json.loads(read(OUT/'Evidence/art-validation.json'))
fail=[]
def check(condition,message):
    if not condition:fail.append(message)
check(len(pairs)==12,'Expected 12 scoped bodies')
check(len({p['pairID']for p in pairs})==12,'Duplicate pair ID')
check(len(list((OUT/'Sources').glob('*.aseprite')))==12,'Unexpected source count')
check(len(list((OUT/'Exports').glob('*.png')))==12,'Unexpected export count')
allGUID=json.loads(read(OUT/'Evidence/guid-paths.json'))
for p,c in zip(pairs,checks):
    a,b=p['pixel'],p['nonPixel'];name=p['pairID']
    check(allGUID[a['guid']]==a['retainedReference'],name+' GUID reference mismatch')
    old,_=sprite(ROOT/a['retainedReference'],a['fileID']);new=Image.open(ROOT/b['export'])
    check(new.mode=='RGBA',name+' export must be RGBA')
    check(all(new.size[i]==old.size[i]*8 for i in range(2)),name+' canvas ratio')
    check(a['ppu']*8==b['ppu'],name+' PPU ratio')
    check(a['pivot']==b['pivot']==[.5,.5],name+' effective pivot')
    check(all(old.size[i]/a['ppu']==new.size[i]/b['ppu']for i in range(2)),name+' world canvas')
    check(c['normalizedBoundsEqual'],name+' normalized bounds')
    check(c['transparentPixelCount']>0 and c['partialAlphaPixelCount']>0,name+' alpha')
    check(c['opaqueRGBColors']>32,name+' continuous material shading missing')
    check(c['sourceExportMismatch']==0 and c['frames']==1 and c['tags']==0,name+' Aseprite proof')
    check(max(map(abs,c['alphaCentroidDeltaOriginalPixels']))<.25,name+' centroid deviation > quarter original pixel')
    check(sha(ROOT/b['source'])==b['sourceSha256'],name+' master hash')
    check(sha(ROOT/a['retainedReference'])==a['sha256'],name+' original modified')
    check(sha(ROOT/b['export'])==b['sha256'],name+' export hash')

originalChecks=[]
for i,ident in[(1,'Resource_Credits'),(2,'Resource_Scrap'),(3,'Resource_Heal'),(7,'Core_Purple'),(8,'Item_ShieldCell')]:
    p=next(p for p in pairs if p['role']==ident)
    a=Image.open(OUT/'References'/f'Editable_{i}.png').convert('RGBA');b,_=sprite(ROOT/p['pixel']['retainedReference'],p['pixel']['fileID'])
    equal=a.size==b.size and np.array_equal(np.array(a),np.array(b));check(equal,'Approved source differs: '+ident)
    originalChecks.append({'role':ident,'editableSourceFirstFrameMatchesProduction':equal})
native=list((OUT/'Previews').glob('*480x270.png'))
check(len(native)==10,'Expected ten native mockups')
for p in native:check(Image.open(p).size==(480,270),'Native dimensions: '+p.name)

base=json.loads(read(OUT/'Evidence/baseline.json'))
def compare(item):
    path,old=item;p=ROOT/path
    return path if not p.exists()or sha(p)!=old else None
with concurrent.futures.ThreadPoolExecutor(max_workers=8)as pool:changed=[p for p in pool.map(compare,base.items())if p]
status=subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT)
(OUT/'Evidence/git-status-after.txt').write_bytes(status)
def outside(s):return set(line for line in s.splitlines()if'48_PreCurseObjects'not in line)
before=outside(read(OUT/'Evidence/git-status-before.txt'));after=outside(status.decode('utf8',errors='replace'))
pres={'baselineFiles':len(base),'unchanged':len(base)-len(changed),'changedOrMissing':changed,'gitStatusOutsidePackAdded':sorted(after-before),'gitStatusOutsidePackRemoved':sorted(before-after),'writesAllowed':'ArtTools/Aseprite/Output/48_PreCurseObjects only','commitOrPushExecuted':False}
save('Evidence/preservation.json',pres)
check(not changed,'Preservation baseline changed')
check(before==after,'Git status outside pack changed; inspect external changes')
save('Evidence/final-validation.json',{'result':'PASS'if not fail else'FAIL','failures':fail,'bodyPairs':len(pairs),'editableMasters':12,'transparentPNGExports':12,'nativeMockups':len(native),'approvedSourceComparisons':originalChecks,'allNormalizedBoundsExact':all(c['normalizedBoundsEqual']for c in checks),'maxAlphaCentroidDeltaOriginalPixels':max(max(map(abs,c['alphaCentroidDeltaOriginalPixels']))for c in checks),'minimumSilhouetteIoUAtOriginalGrid':min(c['silhouetteIoUAtOriginalGrid']for c in checks),'sourceExportRGBAComparison':'12/12 reopened with Aseprite, zero different pixels','preservation':pres,'notExecuted':['Unity import/compile','Unity Test Runner','new Play Mode capture','full-speed movement/combat/interaction tests','human gameplay acceptance']})
print('Validation:', 'PASS'if not fail else'FAIL',len(pairs),'pairs;',len(native),'native mockups;',pres['unchanged'],'of',len(base),'original baseline files unchanged.')
for f in fail:print('FAIL:',f)
sys.exit(bool(fail))
