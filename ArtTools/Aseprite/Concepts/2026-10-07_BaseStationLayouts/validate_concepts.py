"""Evidence checks only. No Unity process, production writes, or asset import."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json,hashlib,subprocess,struct,math
from PIL import Image
ROOT=Path(__file__).resolve().parents[4];OUT=Path(__file__).resolve().parent
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
data=json.loads((OUT/'layout_proposals.json').read_text())
manifest=json.loads((OUT/'preview_manifest.json').read_text())
roundtrips=[]
jobs=[]
p12=ROOT/'ArtTools/Aseprite/Output/12_SalvageTradingStation'
for name in ['neutral','shield_active','hostile_shield_broken']:
    stem='salvage_trading_station_'+name;jobs.append((p12/(stem+'.aseprite'),p12/(stem+'.png')))
p13=ROOT/'ArtTools/Aseprite/Output/13_RaiderBase'
for name in ['outpost','turret','power_node','storage']:
    stem='raider_'+name;jobs.append((p13/(stem+'.aseprite'),p13/(stem+'_normal.png')))
p42=ROOT/'ArtTools/Aseprite/Output/42_BaseStationStates'
for p in sorted((p42/'Sources').glob('*.aseprite')):jobs.append((p,p42/'Exports'/(p.stem+'.png')))
dest=OUT/'Evidence/SourceChecks';dest.mkdir(exist_ok=True)
for source,expected in jobs:
    target=dest/(source.stem+'.png')
    if not target.exists():
        result=subprocess.run(['D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe','--batch',str(source),'--frame-range','0,0','--save-as',str(target)],capture_output=True,timeout=30)
        (dest/(source.stem+'.log')).write_bytes(result.stdout+result.stderr)
        assert result.returncode==0,(source,result.returncode)
    raw=source.read_bytes();length,magic,frames,width,height,depth=struct.unpack_from('<IHHHHH',raw)
    assert magic==0xA5E0 and length==len(raw)
    layer_names=[];durations=[];offset=128
    for f in range(frames):
        size,frame_magic,chunks,duration=struct.unpack_from('<IHHH',raw,offset);assert frame_magic==0xF1FA
        durations.append(duration);c=offset+16
        for n in range(chunks):
            clen,ctype=struct.unpack_from('<IH',raw,c)
            if ctype==0x2004:
                name_len=struct.unpack_from('<H',raw,c+22)[0];layer_names.append(raw[c+24:c+24+name_len].decode('utf-8'))
            c+=clen
        offset+=size
    a=Image.open(target).convert('RGBA');b=Image.open(expected).convert('RGBA')
    equal=a.size==b.size and a.tobytes()==b.tobytes()
    assert equal,(source,'first frame differs from approved export')
    roundtrips.append(dict(source=source.relative_to(ROOT).as_posix(),reference=expected.relative_to(ROOT).as_posix(),size=[width,height],frames=frames,layers=layer_names,storedFrameDurationsMs=durations,durationsMeaning='Inspection metadata only; no animation produced or timing approved',firstFramePixelEqual=equal,alphaValues=sorted(set(a.getchannel('A').get_flattened_data())),approvedSourceSha256=sha(source)))
def inside(p,r):return r[0]<=p[0]<=r[2] and r[1]<=p[1]<=r[3]
route_checks=[]
base=next(l for l in data['layouts'] if l['id']=='base')
for path in base['paths'][:2]:
    samples=[]
    for a,b in zip(path['points'],path['points'][1:]):
        steps=max(1,math.ceil(math.dist(a,b)*128))
        samples.extend([[a[k]+(b[k]-a[k])*t/steps for k in (0,1)] for t in range(steps+1)])
    hits=[i for i,r in enumerate(base['walls']) if any(inside(p,r) for p in samples)]
    assert not hits,(path['id'],hits)
    route_checks.append(dict(route=path['id'],waypoints=len(path['points']),sampleCount=len(samples),wallCenterlineIntersections=hits,endpoint=path['points'][-1],limitation='Point samples only. No swept collider, gate volume, guard, navigation or cargo steering simulation.'))
native=[]
for p in manifest['mockups']:
    im=Image.open(OUT/p['file']);assert im.size==(480,270)
    v=next(v for v in data['views'] if v['id']==p['id']);lead=math.dist(v['camera'],v['player']);assert lead<=.750001
    native.append(dict(file=p['file'],size=list(im.size),aimLeadWorld=lead,sha256=sha(OUT/p['file'])))
assert sum(g['group']=='storage (4)' for g in base['gates'])==4
assert sum(g['group']=='portal corner (4)' for g in base['gates'])==4
assert sum(g['group']=='perimeter (6)' for g in base['gates'])==6
assert len(base['guards'])==4 and len([g for g in base['guards'] if g['presence']=='A+B'])==3
assert len([m for m in base['modules'] if m['kind']=='turret' and m['presence']=='A+B'])==3
refs=[]
for r in manifest['references']:
    same=sha(OUT/r['copy'])==sha(ROOT/r['original']);assert same
    refs.append(dict(**r,byteIdentical=same))
baseline=json.loads((OUT/'Evidence/starting_hashes.json').read_text(encoding='utf-8'))
changed=[p for p,h in baseline.items() if not (ROOT/p).is_file() or sha(ROOT/p)!=h]
result=dict(status='PASS: offline concept checks; Unity acceptance not executed',native=native,overviews=manifest['overviews'],approvedSourceRoundtrips=roundtrips,integratedExports=json.loads((OUT/'Evidence/integrated_art_check.json').read_text()),routeCenterlines=route_checks,gateSlots=dict(station=4,baseStorage=4,basePortalCorner=4,basePerimeter=6,prison=0),references=refs,preservation=dict(baselineFiles=len(baseline),changedPreexistingPaths=changed,meaning='Compared against current task starting state; do not attribute concurrent edits without inspection'),notExecuted=['Unity asset import or bindings','EditMode/PlayMode Test Runner','Movement and swept collision','Targeting and defender territories','Cargo delivery and return','Service / portal / rescue behavior','Native full-speed Play Mode readability','Human visual acceptance'])
(OUT/'Evidence/validation.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print('Native:',len(native),'Source roundtrips:',len(roundtrips),'Preservation changed:',len(changed))
for p in changed:print('CHANGED PRE-EXISTING:',p)
