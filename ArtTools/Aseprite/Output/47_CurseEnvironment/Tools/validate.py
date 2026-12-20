"""Pack validation and preservation check. Does not open or modify Unity."""
from audit import *
import numpy as np, collections
manifest=json.loads(read(OUT/'pair-manifest.json'))
measure=json.loads(read(OUT/'Evidence/art-measurements.json'))
ase=json.loads(read(OUT/'Evidence/source-export-validation.json'))
assert len(ase)==14 and len(manifest['pairs'])==15
for r in ase:assert r['sourceExportMismatch']==0 and r['frames']==1 and r['tags']==0
for m in measure[:10]:
    assert m['boundsEqual'] and m['silhouetteIoUAtOriginalGrid']>.98
    assert max(map(abs,m['alphaCentroidDeltaInOriginalPixels']))<.25
    assert m['partialAlphaPixels']>0 and m['opaqueColors']>256
for m in measure[10:]:assert m['seamXEqual'] and m['seamYEqual'] and m['packExportMatchesProduction']
for p in manifest['pairs']:
    for state in ['pixel','nonPixel']:
        s=p[state]
        for key in ['source','export','packExport']:
            if s.get(key):assert (ROOT/s[key]).is_file(),s[key]
    if p['pairID'].startswith('MET_'):
        old=p['pixel'];new=p['nonPixel']
        assert [v/old['ppu']for v in old['dimensions']]==[v/new['ppu']for v in new['dimensions']]
        assert old['pivot']==new['pivot']
for p in(OUT/'Previews').glob('*480x270.png'):assert Image.open(p).size==(480,270)
def components(path):
    a=np.array(Image.open(path).convert('RGBA'))[:,:,3]>0;h,w=a.shape;seen=set();groups=[]
    for yy,xx in zip(*np.where(a)):
        if(yy,xx)in seen:continue
        q=[(int(yy),int(xx))];seen.add((yy,xx));i=0
        while i<len(q):
            y,x=q[i];i+=1
            for dy in[-1,0,1]:
                for dx in[-1,0,1]:
                    z=((y+dy)%h,(x+dx)%w)
                    if z not in seen and a[z]:seen.add(z);q.append(z)
        groups.append(q)
    return len(groups)
counts=[]
for n in ['BG_MidDistanceSpace','BG_NearDebris']:
    a=components(ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/f'{n}.png');b=components(OUT/'Exports'/f'{n}_Smooth.png');assert a==b;counts.append({'id':n,'pixel':a,'smooth':b})
baseline=json.loads(read(OUT/'Evidence/baseline.json'));changed=[];missing=[]
for name,digest in baseline.items():
    p=ROOT/name
    if not p.is_file():missing.append(name)
    elif sha(p)!=digest:changed.append(name)
current=subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT).decode('utf8',errors='replace')
(OUT/'Evidence/git-status-after.txt').write_text(current,encoding='utf8')
before=set(read(OUT/'Evidence/git-status-before.txt').splitlines());after=set(current.splitlines())
outsideAdded=sorted(l for l in after-before if '47_CurseEnvironment/'not in l);outsideRemoved=sorted(l for l in before-after if '47_CurseEnvironment/'not in l)
result={'artStaticChecksPassed':True,'asepriteMastersReopened':len(ase),'sourceExportMismatches':0,'staticFramesPerSource':1,'animationTags':0,'exactNormalizedMeteorBounds':10,'minimumSilhouetteIoU':min(m['silhouetteIoUAtOriginalGrid']for m in measure[:10]),'maximumAlphaCentroidAxisDriftInOriginalPixels':max(max(map(abs,m['alphaCentroidDeltaInOriginalPixels']))for m in measure[:10]),'worldFootprintEqual':10,'pivotEqual':10,'tileSeamsAndIndependentLayersPassed':3,'transparentWrappedComponents':counts,'nativeMockups':len(list((OUT/'Previews').glob('*480x270.png'))),'baselineFilesHashed':len(baseline),'baselineFilesChanged':changed,'baselineFilesMissing':missing,'gitStatusAddedOutsidePack':outsideAdded,'gitStatusRemovedOutsidePack':outsideRemoved,'allBaselinePreserved':not changed and not missing,'unityImportCompileTestsExecuted':False,'unityNativePlayModeExecuted':False,'humanAcceptance':False}
save('Evidence/final-validation.json',result)
save('Evidence/delivered-sha256.json',{rel(p):sha(p)for sub in ['Sources','Exports']for p in(OUT/sub).rglob('*')if p.is_file()})
print(json.dumps(result,indent=2))
