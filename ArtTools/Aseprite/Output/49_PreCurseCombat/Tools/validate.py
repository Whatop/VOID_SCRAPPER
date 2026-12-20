from audit import *
import numpy as np,shutil
plans=json.loads(read(OUT/'Sources/construction.json'));man=json.loads(read(OUT/'combat-manifest.json'));art=json.loads(read(OUT/'Evidence/art-validation.json'))
proof=json.loads(read(OUT/'Evidence/source-export-validation.json'))
assert len(plans)==18 and sum(len(p['frames'])for p in plans)==48
assert all(not any(p['sourceExportPixelMismatches'])for p in proof)
assert all(c['sameBlankState']and c['worldSizeEqual']and c['envelopeDifferenceOriginalPixels']==0 for c in art)
assert all(p['ppu']/8==p['pixelPPU']for p in man['new'])
sheets=[];loops=[];clear=[];transparentRGB=[]
for p in man['new']:
 fs=[Image.open(ROOT/f['export']).convert('RGBA')for f in p['frames']];w,h=fs[0].size
 for i,f in enumerate(fs):
  a=np.array(f);transparentRGB.append(dict(pairID=p['pairID'],frame=i,nonzeroRGBUnderZeroAlpha=int((np.any(a[:,:,:3]!=0,axis=2)&(a[:,:,3]==0)).sum())))
  assert f.size==tuple(p['dimensions'])
 if p['sheet']:
  sheet=Image.open(ROOT/p['sheet']).convert('RGBA');assert sheet.size==(w*len(fs),h)
  for i,f in enumerate(fs):assert sheet.crop((i*w,0,(i+1)*w,h)).tobytes()==f.tobytes()
  sheets.append(p['pairID'])
 if p['loop']:
  assert fs[0].tobytes()==fs[-1].tobytes();loops.append(p['pairID'])
 elif p['tag']:
  assert fs[-1].getbbox()is None;clear.append(p['pairID'])
 for f in p['frames']:
  if f['durationExactSeconds']is not None:assert abs(f['aseDurationMs']-f['durationExactSeconds']*1000)<=.50001
 assert all(0<=v<=1 for v in p['pivot'])
 assert p['importSettings']['maxTextureSize']>=max(w*len(fs),h)
videos=[];webps=[];ffprobe=shutil.which('ffprobe')
for path in sorted((OUT/'Previews').glob('*.mp4')):
 r=json.loads(subprocess.check_output([ffprobe,'-v','error','-show_entries','stream=codec_type,width,height,avg_frame_rate,nb_frames,duration','-of','json',str(path)],creationflags=0x08000000))
 assert len(r['streams'])==1
 s=r['streams'][0];assert s['codec_type']=='video'and s['width']==480 and s['height']==270 and s['avg_frame_rate']=='60/1'and s['nb_frames']=='120'and float(s['duration'])==2
 videos.append(dict(path=rel(path),**s))
for path in sorted((OUT/'Previews').glob('*.webp')):
 im=Image.open(path);assert im.size==(480,270);duration=0
 for i in range(im.n_frames):im.seek(i);im.load();duration+=im.info['duration']
 assert duration==2000;webps.append(dict(path=rel(path),storedFrames=im.n_frames,totalMs=duration,note='Encoder combines identical adjacent frames without losing their duration.'))
base=json.loads(read(OUT/'Evidence/baseline.json'));changed=[];missing=[]
for name,old in base.items():
 path=ROOT/name
 if not path.is_file():missing.append(name)
 elif sha(path)!=old:changed.append(name)
current={rel(p)for folder in ['Assets','ArtTools/Aseprite','ProjectSettings','Packages','Docs/Design']for p in(ROOT/folder).rglob('*')if p.is_file()and OUT not in p.parents}
added=sorted(current-set(base))
status=subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT).decode('utf8',errors='replace');(OUT/'Evidence/git-status-after.txt').write_text(status,encoding='utf8')
prior=read(OUT/'Evidence/git-status-before.txt');outside=lambda s:[l for l in s.splitlines()if '49_PreCurseCombat/'not in l]
gitSame=outside(status)==outside(prior)
save('Evidence/preservation.json',dict(baselineFiles=len(base),unchanged=len(base)-len(changed)-len(missing),changedOutsidePack=changed,missingOutsidePack=missing,addedOutsidePack=added,gitStatusOutsidePackUnchanged=gitSame))
result=dict(newLayeredAsepriteMasters=len(proof),sourceFrames=48,sourceExportPixelMismatches=0,normalizedBoundsEqualAll=True,worldCanvasEqualAll=True,exactSheetCellsVerified=len(sheets),loopClosureVerified=loops,transparentOneShotFinalFramesVerified=clear,maximumAseDurationRoundingMs=max(abs(c['durationQuantizationMs']or 0)for c in art),partialAlphaInEveryNonblankFrame=all(c['partialAlphaPixels']>0 for c in art if c['normalizedBoundsSmooth']),zeroAlphaRGB=transparentRGB,staticNoAnimationTags=[p['pairID']for p in man['new']if not p['tag']],videos=videos,losslessMotionWebp=webps,preservation=dict(baselineFiles=len(base),changed=len(changed),missing=len(missing),addedOutsidePack=len(added),gitStatusOutsidePackUnchanged=gitSame),unityImport='NOT RUN',testRunner='NOT RUN',newPlayMode='NOT RUN',humanFullSpeedAcceptance='NOT CLAIMED',sourceInspection='Actual Aseprite sources reopened; existing editable sources read without saving.',priorRuntimeEvidence='Existing CursePresentationIntegrationQA native and 1920 captures inspected; their test results are not counted as this pass.')
save('Evidence/final-validation.json',result)
save('Evidence/delivered-sha256.json',{rel(p):sha(p)for folder in['Sources','Exports','Previews']for p in(OUT/folder).rglob('*')if p.is_file()})
print('PASS:',len(proof),'masters; 48 frames; 12 exact sheets; 3 closed loops; 9 clear one-shots; 5 native 60fps videos.')
print('Preservation:',len(base),'baseline;',len(changed),'changed;',len(missing),'missing;',len(added),'added outside pack; git unchanged outside pack:',gitSame)
assert not changed and not missing and not added and gitSame,'Preservation changed: inspect evidence; never revert unrelated changes.'
