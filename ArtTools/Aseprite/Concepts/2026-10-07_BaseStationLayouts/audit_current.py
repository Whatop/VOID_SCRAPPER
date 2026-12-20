"""Read-only saved-layout audit. All output stays in this concept folder."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import hashlib,json,re,subprocess
ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT/'ArtTools/Aseprite/Scripts'))
from audit_base_station_art import inspect_prefab,value,fileid,numbers

def write(name,data):
    p=OUT/name;p.parent.mkdir(parents=True,exist_ok=True)
    p.write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

baseline=OUT/'Evidence/starting_hashes.json'
if not baseline.exists():
    paths=subprocess.check_output(['git','ls-files','--cached','--others','--exclude-standard','-z'],cwd=ROOT).decode('utf-8').split('\0')
    own=OUT.relative_to(ROOT).as_posix()+'/'
    hashes={p:sha(ROOT/p) for p in sorted(set(paths)) if p and not p.startswith(own) and (ROOT/p).is_file()}
    write('Evidence/starting_hashes.json',hashes)
    (OUT/'Evidence/starting_git_status.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
metas={}
for p in (ROOT/'Assets').rglob('*.meta'):
    m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig',errors='replace'),re.M)
    if m:metas[m[1]]=p
reports=[]
for filename in ['PF_ShopStructure.prefab','PF_FactionBase_A.prefab','PF_FieldBasePortal.prefab']:
    path=ROOT/'Assets/03_Prefabs/Enemy'/filename
    report=inspect_prefab(path,metas)
    raw=path.read_text(encoding='utf-8-sig')
    docs={int(fid):(int(typ),b) for typ,fid,b in re.findall(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=--- !u!|\Z)',raw,re.S)}
    names={fid:value(b,'m_Name') for fid,(t,b) in docs.items() if t==1}
    transform={fileid(b,'m_GameObject'):(fid,b) for fid,(t,b) in docs.items() if t==4}
    report['colliders']=[];report['stateComponents']=[]
    for fid,(typ,b) in docs.items():
        go=fileid(b,'m_GameObject')
        if typ in (61,58,60,70):
            report['colliders'].append(dict(id=fid,type=typ,name=names.get(go),enabled=value(b,'m_Enabled'),trigger=value(b,'m_IsTrigger'),offset=value(b,'m_Offset'),size=value(b,'m_Size'),radius=value(b,'m_Radius'),transform=transform.get(go)))
        if typ==114:
            g=re.search(r'guid: (\w+)',value(b,'m_Script'));p=metas.get(g[1]) if g else None
            report['stateComponents'].append(dict(id=fid,name=names.get(go),script=p.relative_to(ROOT).as_posix()[:-5] if p else None,fields=b.split('  m_EditorClassIdentifier:',1)[-1]))
    report['fileSha256']=sha(path)
    reports.append(report)
write('Evidence/current_saved_layout.json',reports)

# Verify all eight integrated pack-42 images, rather than relying on the older handoff.
from PIL import Image
integrated=[]
for source in sorted((ROOT/'ArtTools/Aseprite/Output/42_BaseStationStates/Exports').glob('*.png')):
    runtime=ROOT/'Assets/Art/ApprovedIntegration/BaseStation'/source.name
    a=Image.open(source).convert('RGBA');b=Image.open(runtime).convert('RGBA')
    meta=Path(str(runtime)+'.meta').read_text(encoding='utf-8-sig')
    integrated.append(dict(asset=source.stem,source=source.relative_to(ROOT).as_posix(),runtime=runtime.relative_to(ROOT).as_posix(),dimensions=list(a.size),pixelEqual=a.size==b.size and a.tobytes()==b.tobytes(),guid=value(meta,'guid'),ppu=value(meta,'spritePixelsToUnits'),filter=value(meta,'filterMode'),mipmaps=value(meta,'enableMipMap'),pivot=value(meta,'spritePivot')))
assert len(integrated)==8 and all(r['pixelEqual'] for r in integrated)
write('Evidence/integrated_art_check.json',integrated)
for report in reports[:2]:
    print(report['prefab'])
    for c in report['stateComponents']:
        if c.get('script') and any(k in c['script'] for k in ['FieldBaseController.cs','CargoRoute','FieldBaseLaserGate','ShopDefenseController']):
            print(c['id'],c['name'],c['script'].split('/')[-1])
            keys=['gateMode','blockPlayerWhenClosed','waypointArrivalDistance','baseBoundsCollider','resourceDepositPoint','defenderZoneAnchors','turretSpawnPoints','resourceDepositArrivalDistance']
            print({k:value(c['fields'],k) for k in keys if value(c['fields'],k)})
    for c in report['colliders']:
        if c['id'] in [4347493345175611989,8404972499554514357]:print('Bounds',c)
print('Integrated exports match:',len(integrated),'Baseline files:',len(json.loads(baseline.read_text(encoding='utf-8'))))
