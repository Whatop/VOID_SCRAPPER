"""Read-only Unity/source inventory for additive pack 42; never authors Unity data."""
import hashlib
import json
import math
from pathlib import Path
import re
import subprocess
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'ArtTools/Aseprite/Output/42_BaseStationStates'

def write(name, data):
    path = OUT / name
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding='utf-8')

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def value(body, key, default=''):
    match = re.search(r'^\s*' + re.escape(key) + r':\s*([^\n]*)', body, re.M)
    return match.group(1).strip() if match else default

def numbers(s):
    return {k: float(v) for k, v in re.findall(r'(\w+):\s*(-?[\d.eE+-]+)', s)}

def fileid(body, key):
    match = re.search(r'fileID:\s*(-?\d+)', value(body, key))
    return int(match[1]) if match else 0

def inspect_prefab(path, metas):
    raw = path.read_text(encoding='utf-8-sig')
    docs = {int(fid): (int(typ), body) for typ, fid, body in re.findall(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=--- !u!|\Z)', raw, re.S)}
    names = {fid: value(b, 'm_Name') for fid, (t, b) in docs.items() if t == 1}
    transforms = {fid: b for fid, (t, b) in docs.items() if t in (4, 224)}
    by_go = {fileid(b, 'm_GameObject'): fid for fid, b in transforms.items()}
    def pose(fid):
        b = transforms[fid]
        go = fileid(b, 'm_GameObject')
        p = numbers(value(b, 'm_LocalPosition')); s = numbers(value(b, 'm_LocalScale'))
        rot = numbers(value(b, 'm_LocalRotation')); ang = 2 * math.atan2(rot.get('z', 0), rot.get('w', 1))
        parent = fileid(b, 'm_Father')
        active = value(docs.get(go, (0, ''))[1], 'm_IsActive', '1') == '1'
        if parent in transforms:
            up = pose(parent)
            x, y = p.get('x', 0)*up['scale'][0], p.get('y', 0)*up['scale'][1]
            pos = [up['world'][0]+x*math.cos(up['angle'])-y*math.sin(up['angle']), up['world'][1]+x*math.sin(up['angle'])+y*math.cos(up['angle'])]
            return dict(path=up['path']+'/'+names.get(go, '?'), world=pos, scale=[s.get('x', 1)*up['scale'][0], s.get('y', 1)*up['scale'][1]], angle=ang+up['angle'], active=active and up['active'])
        return dict(path=names.get(go, '?'), world=[p.get('x', 0), p.get('y', 0)], scale=[s.get('x', 1), s.get('y', 1)], angle=ang, active=active)
    rows = []
    root_pose = next(pose(fid) for fid, b in transforms.items() if fileid(b, 'm_Father') == 0)
    for fid, (typ, b) in docs.items():
        go = fileid(b, 'm_GameObject')
        if go not in by_go:
            continue
        p = pose(by_go[go])
        p['rootRelativeWorld'] = [round(p['world'][i]-root_pose['world'][i], 6) for i in (0,1)]
        p['fileID'] = fid; p['type'] = typ
        if typ == 212:
            guid = re.search(r'guid: (\w+)', value(b, 'm_Sprite'))
            p['spriteGUID'] = guid[1] if guid else None
            meta = metas.get(p['spriteGUID'])
            p['sprite'] = str(meta.relative_to(ROOT))[:-5].replace('\\', '/') if meta else None
            p['spriteFileID'] = fileid(b, 'm_Sprite')
            p['drawMode'] = int(value(b, 'm_DrawMode', '0'))
            p['size'] = numbers(value(b, 'm_Size'))
            p['sortingOrder'] = int(value(b, 'm_SortingOrder', '0'))
            p['enabled'] = value(b, 'm_Enabled', '1') == '1'
            p['flipX'] = value(b, 'm_FlipX', '0') == '1'
            p['flipY'] = value(b, 'm_FlipY', '0') == '1'
            p['color'] = numbers(value(b, 'm_Color'))
            if meta:
                m = meta.read_text(encoding='utf-8-sig')
                p['ppu'] = float(value(m, 'spritePixelsToUnits', '100'))
                p['import'] = {k: value(m,k) for k in ('filterMode','enableMipMap','spriteMode','textureCompression','spritePivot','spriteMeshType')}
                png = Path(str(meta)[:-5])
                if png.suffix.lower() == '.png':
                    with Image.open(png) as im:
                        p['textureDimensions'] = list(im.size)
                    p['canvasPixelsAtPPU32'] = [round(p['textureDimensions'][i]/p['ppu']*p['scale'][i]*32, 3) for i in (0,1)]
            rows.append(p)
        elif typ == 114:
            g = re.search(r'guid: (\w+)', value(b,'m_Script'))
            m = metas.get(g[1]) if g else None
            if m and any(x in m.stem for x in ('FieldBase','Shop','HarvestObjectHealth')):
                p['script'] = str(m.relative_to(ROOT))[:-5].replace('\\','/')
                p['fields'] = b.split('  m_EditorClassIdentifier:',1)[-1].strip()
                rows.append(p)
        elif typ == 4 and re.search('Portal|Prison|Console|Arrival|NPC|FIXED|Visual|CoinBox', p['path'], re.I):
            rows.append(p)
    return dict(prefab=str(path.relative_to(ROOT)).replace('\\','/'), root=root_pose, components=rows)

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    baseline = OUT/'Evidence/preservation_baseline.json'
    if not baseline.exists():
        paths = subprocess.check_output(['git','ls-files','-z','--cached','--others','--exclude-standard'], cwd=ROOT).decode('utf-8').split('\0')
        own = ('ArtTools/Aseprite/Output/42_BaseStationStates/', 'ArtTools/Aseprite/Scripts/audit_base_station_art.py')
        hashes = {p: sha(ROOT/p) for p in sorted(set(paths)) if p and not p.startswith(own) and (ROOT/p).is_file()}
        for folder in ('12_SalvageTradingStation','13_RaiderBase'):
            for path in (ROOT/'ArtTools/Aseprite/Output'/folder).rglob('*'):
                if path.is_file(): hashes[path.relative_to(ROOT).as_posix()] = sha(path)
        write('Evidence/preservation_baseline.json', hashes)
        (OUT/'Evidence/starting_git_status.txt').write_bytes(subprocess.check_output(['git','status','--short'], cwd=ROOT))
    metas = {}
    for path in (ROOT/'Assets').rglob('*.meta'):
        m = re.search(r'^guid: (\w+)',path.read_text(encoding='utf-8-sig', errors='replace'),re.M)
        if m: metas[m[1]] = path
    reports = [inspect_prefab(ROOT/'Assets/03_Prefabs/Enemy'/name, metas) for name in ('PF_ShopStructure.prefab','PF_FactionBase_A.prefab','PF_FieldBasePortal.prefab')]
    write('Evidence/saved_layout_inventory.json',reports)
    for report in reports:
        print(report['prefab'], 'root:', report['root'])
        for r in report['components']:
            if r['type']==212 and re.search('NeutralShop|Raider|Prison|FIXED|NPC|Portal|VisualRoot', str(r)):
                print(r['path'], r['sprite'], 'PPU',r.get('ppu'), 'pixels',r.get('canvasPixelsAtPPU32'), 'relative',r['rootRelativeWorld'],'scale',r['scale'])
    print('Original hash baseline:', len(json.loads(baseline.read_text(encoding='utf-8'))))

if __name__=='__main__': main()
