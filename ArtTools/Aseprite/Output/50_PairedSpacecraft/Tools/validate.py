from audit import *
import numpy as np
m=json.loads(read(OUT/'pair-manifest.json'));roundtrip=json.loads(read(OUT/'Evidence/source-export-check.json'))
assert len(roundtrip)==32 and all(r['reopenExportMismatch']==0 and r['frames']==1 and r['tags']==0 for r in roundtrip)
rows=[];paired=[];quarters=[]
for r in roundtrip:
 p=OUT/'Exports'/(r['id']+'.png');im=Image.open(p).convert('RGBA');a=np.array(im);aa=a[:,:,3];b=im.getchannel('A').getbbox();edge=np.concatenate([aa[0],aa[-1],aa[:,0],aa[:,-1]])
 assert im.size==(r['width'],r['height']) and aa.min()==0 and aa.max()>0 and not edge.any()
 assert np.all(a[aa==0,:3]==0)
 if '_Pixel'in r['id']:assert set(np.unique(aa))=={0,255}
 rows.append(dict(asset=r['id'],dimensions=im.size,alphaBounds=b,edgePixelsOccupied=int(np.count_nonzero(edge)),hiddenRgbPixels=int(np.count_nonzero(np.any(a[aa==0,:3]!=0,axis=1))),partialAlphaPixels=int(np.count_nonzero((aa>0)&(aa<255))),layers=r['layers'],sourceSha256=sha(OUT/'Sources'/(r['id']+'.aseprite')),exportSha256=sha(p)))
for p in m['pairs']:
 a,b=[p['styles'][s]for s in ['Smooth','Pixel']];assert a['dimensions'][0]/a['PPU']==b['dimensions'][0]/b['PPU']==1 and a['pivot']==b['pivot']==[.5,.5]
 delta=[abs(x-y)*32 for x,y in zip(a['normalizedBounds'],b['normalizedBounds'])];assert max(delta)<=1
 cent=[]
 for q in [a,b]:
  ar=np.array(Image.open(ROOT/q['export']))[:,:,3]/255;yy,xx=np.indices(ar.shape);cent.append([float(((xx+.5)*ar).sum()/ar.sum()/ar.shape[1]),float(((yy+.5)*ar).sum()/ar.sum()/ar.shape[0])])
 paired.append(dict(pairID=p['pairID'],worldCanvasEqual=True,centerPivotEqual=True,alphaEdgeDifferenceIn32pxCoordinates=delta,alphaCentroidsNormalizedTopLeft=cent,centroidDifferenceInTutorialScreenPixels=[(cent[1][i]-cent[0][i])*p['nativeCanvasTutorial'][0]for i in [0,1]],note='Raster occupancy differences measured, not gameplay acceptance. Same transform/pivot/PPU ratio; no automatic centroid recentering.'))
for id in ['MachineGun','Shotgun','Sniper']:
 for style,n in [('Smooth',512),('Pixel',32)]:
  body=np.array(Image.open(OUT/'Exports'/f'{id}_{style}.png'));combined=np.zeros_like(body,dtype=np.uint16);coverage=np.zeros(body.shape[:2],dtype=np.uint8)
  for name in ['UpperLeft','UpperRight','LowerLeft','LowerRight']:
   ar=np.array(Image.open(OUT/'Exports'/f'{id}_{style}_Death_{name}.png'));combined+=ar;coverage+=(ar[:,:,3]>0)
   f=next(f for f in m['deathFragments']if f['pairID']==f'death.{id}.{name}'and f['style']==style)
   assert n/f['PPU']==1.25
   for parentScale in [.6,.36]:
    center=[f['existingPartLocalPosition'][i]*parentScale+(.5-f['pivot'][i])*1.25*parentScale for i in [0,1]]
    assert max(abs(v)for v in center)<1e-9
  assert not np.any(coverage>1)and np.array_equal(combined,body)
  quarters.append(dict(identity=id,style=style,pixelExactReconstruction=True,overlapPixels=0,restCenterReconstructsTutorialAndExpedition=True))
native=[dict(path=rel(p),dimensions=Image.open(p).size)for p in(OUT/'Previews').glob('*480x270.png')];assert len(native)==8 and all(x['dimensions']==(480,270)for x in native)
outputs=list((OUT/'Previews').glob('*1920x1080.png'));assert len(outputs)==12 and all(Image.open(p).size==(1920,1080)for p in outputs)
baseline=json.loads(read(OUT/'Evidence/baseline.json'));changes=[p for p,h in baseline.items()if not(ROOT/p).exists()or sha(ROOT/p)!=h]
assert not changes,changes
before=(OUT/'Evidence/git-status-before.txt').read_bytes();after=subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT);(OUT/'Evidence/git-status-after.txt').write_bytes(after)
beforeSet=set(before.splitlines());afterSet=set(after.splitlines());added=afterSet-beforeSet;removed=beforeSet-afterSet
assert not removed and all(b'50_PairedSpacecraft/'in s for s in added)
save('Evidence/validation.json',dict(result='PASS: art/static checks only',masters=len(roundtrip),transparentExports=len(rows),nativePreviews=len(native),outputSizePreviews=len(outputs),sourceReopenAgreement=True,assets=rows,pairs=paired,deathReconstruction=quarters,nativeFiles=native,preservedBaselineFiles=len(baseline),changedBaselineFiles=changes,gitRemovedLines=[v.decode('utf8',errors='replace')for v in removed],gitAddedOnlyOwnPack=True,notExecuted=['Unity import/compile','Test Runner','new Play Mode','human gameplay acceptance']))
save('Evidence/preservation.json',dict(baselineFiles=len(baseline),allHashesUnchanged=True,changed=[],gitStatusOutsidePackUnchanged=True,sourcePacksPreserved=[45,48,49],productionEdits=False,commits=False,pushes=False))
print('PASS:',len(roundtrip),'source roundtrips;',len(rows),'transparent exports;',len(baseline),'original hashes unchanged.')
for p in paired:print(p['pairID'],'edge delta',p['alphaEdgeDifferenceIn32pxCoordinates'],'centroid delta native',p['centroidDifferenceInTutorialScreenPixels'])
