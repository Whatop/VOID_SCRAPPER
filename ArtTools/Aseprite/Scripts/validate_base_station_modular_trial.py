"""Reopen sources and validate art, native crops and preservation; no Unity calls."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json,struct,subprocess,hashlib,zlib
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'ArtTools/Aseprite/Output/43_BaseStationModularTrial'
manifest=json.loads((OUT/'asset_manifest.json').read_text(encoding='utf-8'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
dest=OUT/'Evidence/Roundtrip';dest.mkdir(exist_ok=True)
palette={tuple(bytes.fromhex(h)) for h in manifest['palette']}
checks=[]
for a in manifest['assets']:
    source=OUT/a['source'];export=OUT/a['export'];target=dest/(a['id']+'.png')
    if not target.exists():
        p=subprocess.run(['D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe','--batch',str(source),'--save-as',str(target)],capture_output=True,timeout=30)
        (dest/(a['id']+'.log')).write_bytes(p.stdout+p.stderr);assert p.returncode==0
    b=source.read_bytes();length,magic,frames,w,h,depth=struct.unpack_from('<IHHHHH',b)
    assert length==len(b) and magic==0xA5E0 and frames==1 and (w,h)==(a['width'],a['height']) and depth==32
    frameSize,frameMagic,chunks,duration=struct.unpack_from('<IHHH',b,128);assert frameMagic==0xF1FA
    offset=144;layers=[];cel_layers=[];tags=0
    for i in range(chunks):
        n,t=struct.unpack_from('<IH',b,offset);d=b[offset+6:offset+n]
        if t==0x2004:
            nameLength=struct.unpack_from('<H',d,16)[0];layers.append(d[18:18+nameLength].decode('utf-8'))
        elif t==0x2005:
            index=struct.unpack_from('<H',d)[0];celType=struct.unpack_from('<H',d,7)[0]
            if celType==2:
                cw,ch=struct.unpack_from('<HH',d,16);rgba=np.frombuffer(zlib.decompress(d[20:]),dtype=np.uint8).reshape(ch,cw,4)
                cel_layers.append(dict(index=index,nonTransparentPixels=int(np.count_nonzero(rgba[:,:,3]))))
            elif celType==0:cel_layers.append(dict(index=index,raw=True))
        elif t==0x2018:tags=struct.unpack_from('<H',d)[0]
        offset+=n
    assert layers==a['layers'] and len(layers)==4 and tags==0
    assert sum(c.get('nonTransparentPixels',0)>0 for c in cel_layers)>=3,(a['id'],'needs independent editable paint')
    im=np.array(Image.open(export).convert('RGBA'));rt=np.array(Image.open(target).convert('RGBA'))
    assert np.array_equal(im,rt),(a['id'],'source/export mismatch')
    colors={tuple(v) for v in im[im[:,:,3]>0,:3]};assert colors<=palette
    alphas=sorted(map(int,np.unique(im[:,:,3])));assert set(alphas)<={0,255}
    assert not np.any(im[im[:,:,3]==0,:3]),'Transparent RGB must be zero'
    assert np.array_equal(im[::2,::2],im[1::2,::2]) and np.array_equal(im[::2,::2],im[::2,1::2]) and np.array_equal(im[::2,::2],im[1::2,1::2]),'2px motif grid'
    if a['kind'] in ('deck_fill','deck_edge','wall_strip'):assert np.array_equal(im[:,0],im[:,-1]),'horizontal repeat seam'
    if a['kind']=='deck_fill':assert np.array_equal(im[0],im[-1]),'vertical repeat seam'
    bounds=Image.fromarray(im).getbbox()
    if a['kind'].startswith('wall') and a['faction']=='civilian':assert bounds[3]-bounds[1]==12
    if a['kind']=='wall_strip' and a['faction']=='raider':assert bounds[3]-bounds[1]==16
    checks.append(dict(id=a['id'],source=a['source'],export=a['export'],dimensions=[w,h],layers=layers,cels=cel_layers,frameCount=frames,tags=tags,storedDurationMs=duration,animationProduced=False,alphaValues=alphas,opaquePixels=int(np.count_nonzero(im[:,:,3])),rgbaPixelEqual=True,comparedPixels=w*h,motifGrid2=True,colors=['%02X%02X%02X'%c for c in sorted(colors)],bounds=list(bounds),sourceSha256=sha(source),exportSha256=sha(export)))
# Raider L connections meet the repeating strip without a false end face.
strip=np.array(Image.open(OUT/'Exports/raider_wall_strip.png'))
corner=np.array(Image.open(OUT/'Exports/raider_wall_corner.png'))
assert np.array_equal(corner[:16,31],strip[:,0])
assert np.array_equal(corner[31,:16],strip[:,0])
g=json.loads((OUT/'Evidence/geometry_audit.json').read_text(encoding='utf-8'))
assert all(e['on4pxGrid'] for e in g['deckEdges'])
assert all(s['length']%4==0 and s['thickness'] in (12,16) for s in g['walls'])
assert sha(OUT/'References/final-geometry.json')==sha(ROOT/'Logs/BaseStationBlockout/final-geometry.json')
pm=json.loads((OUT/'preview_manifest.json').read_text());previews=[]
for p in pm['previews']:
    a=np.array(Image.open(ROOT/p['reference']).convert('RGB'));b=np.array(Image.open(OUT/p['file']).convert('RGB'));assert a.shape==b.shape==(270,480,3)
    modified=np.any(a!=b,axis=2);flat=np.all(a==[87,101,109],axis=2)|np.all(a==[142,153,158],axis=2)
    label=np.zeros((270,480),bool);label[259:270,128:480]=True
    assert not np.any(modified&~flat&~label),'Captured HUD/actor/paint pixel unexpectedly changed'
    previews.append(dict(file=p['file'],native=True,nonFlatPixelChangesOutsideLabel=0,sha256=sha(OUT/p['file']),registrationMatch=p['flatGeometryRegistrationMatch']))
baseline=json.loads((OUT/'Evidence/preservation_baseline.json').read_text(encoding='utf-8'))
changed=[p for p,h in baseline.items() if not (ROOT/p).is_file() or sha(ROOT/p)!=h]
assert not changed,changed
ref=json.loads((OUT/'reference_hashes.json').read_text(encoding='utf-8'))
assert all(sha(ROOT/r['original'])==r['sha256']==sha(OUT/r['copy']) for r in ref)
result=dict(status='PASS - offline art trial only',assets=checks,totalSources=len(checks),totalComparedPixels=sum(c['comparedPixels'] for c in checks),raiderLConnectionsEqual=True,geometry=dict(allVerticesOn4pxGrid=True,wallLengths=sorted(set(s['length'] for s in g['walls'])),nonCardinalRatios=g['nonCardinalRatios'],nativeUVMaskingRequired=True),previews=previews,preservation=dict(protectedFiles=len(baseline),changed=[],approvedReferenceCopies=len(ref)),toolWarning='Existing PixelLab handle-pose nil-dialog warning; Aseprite processes exited 0 and reopened pixel checks passed.',notExecuted=['Unity import or asset wiring','Unity Test Runner for this art','New Play Mode captures','Full-speed movement/collision/targeting/cargo/service/portal validation','Final layout or human gameplay acceptance'])
(OUT/'validation.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print('PASS:',len(checks),'layered source/export pairs;',result['totalComparedPixels'],'pixels;',len(previews),'native previews;',len(baseline),'protected files unchanged.')
