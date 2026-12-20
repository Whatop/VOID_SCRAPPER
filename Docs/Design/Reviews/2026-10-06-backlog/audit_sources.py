"""Read-only source inventory. Writes only new audit artifacts beside this script."""
from pathlib import Path
import collections
import hashlib
import json
import re
import subprocess
import sys
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent

def read(path):
    return path.read_text(encoding='utf-8-sig')

def scalar(text, key, default=''):
    match = re.search(r'^  ' + re.escape(key) + r':\s*([^\r\n]*)', text, re.M)
    return match.group(1).strip() if match else default

def link(path, label=None, needle=None):
    line = 1
    if needle:
        line = next((i for i, v in enumerate(read(path).splitlines(), 1) if needle in v), 1)
    return f'[{label or path.name}](<{path.as_posix()}:{line}>)'

def protected_files():
    for folder in ['Assets/01_Scenes', 'Assets/02_Scripts', 'Assets/03_Prefabs', 'Docs/Design', 'ProjectSettings', 'Packages']:
        for p in (ROOT / folder).rglob('*'):
            if p.is_file() and OUT not in p.parents:
                yield p

def hashes():
    return {p.relative_to(ROOT).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest() for p in protected_files()}

if len(sys.argv) > 1 and sys.argv[1] == 'verify':
    initial = json.loads(read(OUT / 'source_snapshot.json'))
    current = hashes()
    changed = [p for p,h in initial['hashes'].items() if current.get(p) != h]
    added = sorted(set(current) - set(initial['hashes']))
    report = {'checked_at_utc': datetime.now(timezone.utc).isoformat(), 'compared_files': len(initial['hashes']), 'changed_or_removed': changed, 'added_outside_audit': added}
    (OUT / 'preservation_check.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(report, indent=2))
    sys.exit(0)

snapshot = OUT / 'source_snapshot.json'
if snapshot.exists():
    raise SystemExit('Refusing to overwrite audit baseline')
snapshot.write_text(json.dumps({'captured_at_utc': datetime.now(timezone.utc).isoformat(), 'head': subprocess.check_output(['git','rev-parse','HEAD'], cwd=ROOT, text=True).strip(), 'hashes': hashes()}, indent=2), encoding='utf-8')
(OUT / 'working_tree_status_before.txt').write_bytes(subprocess.check_output(['git','status','--short'], cwd=ROOT))

enum_source = read(ROOT / 'Assets/02_Scripts/Data/TraitDefinition.cs')
effect_enum = re.search(r'public enum TraitEffectType\s*\{(.*?)\n\}', enum_source, re.S).group(1)
effect_enum = re.sub(r'//[^\n]*', '', effect_enum)
effects = [v.strip() for v in effect_enum.split(',') if v.strip()]
definitions = []
for path in (ROOT / 'Assets/02_Scripts/Config/TraitDefinition').rglob('*.asset'):
    data = read(path)
    trait_id = scalar(data, 'traitId')
    if not trait_id:
        continue
    guid = re.search(r'^guid: (\w+)', read(Path(str(path)+'.meta')), re.M).group(1)
    effect_rows = [{'level':int(a), 'effect':effects[int(b)], 'value':float(c)} for a,b,c in re.findall(r'- level: (\d+)\s+effectType: (\d+)\s+value: ([\d.eE+\-]+)', data)]
    item = {'id':trait_id, 'guid':guid, 'path':path.relative_to(ROOT).as_posix(), 'max':int(scalar(data,'maxLevel','3')), 'rarity':['Common','Rare','Special','Curse'][int(scalar(data,'rarity','0'))], 'branch':'Shared' if scalar(data,'category')=='0' else {'0':'Breacher','1':'Lancer','2':'Sweeper'}[scalar(data,'weaponTreeType')], 'row':int(scalar(data,'developmentResearchTier','-1'))+1, 'order':int(scalar(data,'developmentDisplayOrder','0')), 'scrap':int(scalar(data,'manufacturingScrapCost','0')), 'core':int(scalar(data,'manufacturingCoreCost','0')), 'analysis':int(scalar(data,'requiredStoryPartAnalysis','0')), 'effects':effect_rows}
    item['group'] = 'Story status' if scalar(data,'persistentStoryTrait')=='1' else 'Hidden boss protocol' if scalar(data,'shopItemType')=='3' else 'Research Special' if item['analysis'] else 'Active board' if scalar(data,'developmentRoster')=='1' else 'Legacy Shared'
    item['prerequisites'] = re.findall(r'- trait: \{fileID: \d+, guid: (\w+), type: \d+\}\s+requiredLevel: (\d+)', data)
    definitions.append(item)
by_guid = {d['guid']:d for d in definitions}
catalog = read(ROOT / 'Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset').split('  traitDefinitions:')[1]
catalog_guids = re.findall(r'guid: (\w+)', catalog)
assert len(catalog_guids)==len(set(catalog_guids))
assert all(g in by_guid for g in catalog_guids)
assert len({d['id'] for d in definitions}) == len(definitions)
for d in definitions:
    d['catalog_bound'] = d['guid'] in catalog_guids
    d['prerequisites'] = [{'id':by_guid[g]['id'], 'level':int(l)} for g,l in d['prerequisites']]
(OUT/'equipment_catalog.json').write_text(json.dumps(definitions, indent=2),encoding='utf-8')
parts = ['# Current equipment catalog', '', 'Source extraction from the local serialized TraitDefinition assets on 2026-10-06. Values are current implementation, not a new balance approval. All effect cells list the increment applied when that level is acquired; percentage composition and staged modes follow their runtime consumers. Empty structural effects resolve through StructuralFrameProfile. Manufacturing is available only to eligible active blueprints and research Special equipment; legacy and hidden recipes are not active sale offers.', '', f'Catalog: {link(ROOT / "Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset")}. {len(catalog_guids)} unique references and {len(definitions)} unique definitions; every reference resolves.', '']
for group in ['Active board','Research Special','Legacy Shared','Hidden boss protocol','Story status']:
    rows = sorted([d for d in definitions if d['group']==group],key=lambda d:(['Shared','Sweeper','Breacher','Lancer'].index(d['branch']),d['row'],d['order'],d['id']))
    parts += [f'## {group}', '', '| ID and source | Branch and row | Max | Rarity | Serialized Scrap / Core | Per level effects |', '|---|---|---:|---|---:|---|']
    for d in rows:
        by_level = collections.defaultdict(list)
        for e in d['effects']:
            by_level[e['level']].append(f'{e["effect"]} {e["value"]:g}')
        fx = '; '.join(f'Lv{l}: ' + ', '.join(v) for l,v in sorted(by_level.items())) or ('None in LevelEffects; persistent story and Pixel Curse consumers own behavior' if group=='Story status' else 'None in LevelEffects; structural profile owns effects')
        if d['prerequisites']:
            fx += '; requires ' + ', '.join(f'{p["id"]} Lv{p["level"]}' for p in d['prerequisites'])
        if d['analysis']:
            fx += '; completed analysis: ' + {1:'Sector Stabilizer',2:'Matter Compressor',3:'Phase Navigation Lens'}[d['analysis']]
        parts.append(f'| {link(ROOT/d["path"],d["id"],"traitId:")} | {d["branch"]} / {d["row"] if group=="Active board" else "outside board"} | {d["max"]} | {d["rarity"]} | {d["scrap"]} / {d["core"]} | {fx} |')
    parts.append('')
(OUT/'EQUIPMENT_CATALOG.md').write_text('\n'.join(parts),encoding='utf-8')
print(json.dumps({'definitions':len(definitions),'groups':dict(collections.Counter(d['group'] for d in definitions)), 'maxima':dict(collections.Counter(d['max'] for d in definitions)), 'active_total':[sum(d[k] for d in definitions if d['group']=='Active board') for k in ['scrap','core']], 'non_three':[(d['id'],d['max']) for d in definitions if d['max'] != 3]},indent=2))
