"""Extracts supplemental catalog and retained QA evidence without loading Unity."""
from pathlib import Path
from datetime import datetime, timezone
import re, json, collections, xml.etree.ElementTree as ET

OUT=Path(__file__).resolve().parent
ROOT=OUT.parents[3]
def read(p): return p.read_text(encoding='utf-8-sig')
def scalar(t,k,d='0'):
    m=re.search(r'^  '+re.escape(k)+r': *([^\r\n]*)',t,re.M)
    return m.group(1).strip().strip('"') if m else d
def enum(name):
    text=read(ROOT/'Assets/02_Scripts/Data/ReinforcementDefinition.cs')
    b=re.search(r'public enum '+name+r'\s*\{(.*?)\n\}',text,re.S).group(1)
    return [v.split('=')[0].strip() for v in re.sub(r'//[^\n]*','',b).split(',') if v.strip()]
def link(p,label=None): return f'[{label or p.name}](<{p.as_posix()}>)'
defs=[]
effect_names=enum('ReinforcementEffectType')
for p in sorted((ROOT/'Assets/02_Scripts/Config/ReinforcementDefinition').rglob('*.asset')):
    t=read(p)
    if '  equipmentId:' not in t: continue
    d={k:scalar(t,k) for k in ['equipmentId','useType','availability','rarity','cost','maxCharges','rechargeSeconds','canAppearInShop','canAppearAsRandomDrop']}
    d['path']=p.relative_to(ROOT).as_posix()
    d['guid']=re.search(r'^guid: (\w+)',read(Path(str(p)+'.meta')),re.M).group(1)
    d['effects']=[f'{effect_names[int(a)]} {v} (radius {r}, duration {s}s)' for a,v,r,s in re.findall(r'- effectType: (\d+)\s+value: ([\d.eE+\-]+)\s+radius: ([\d.eE+\-]+)\s+duration: ([\d.eE+\-]+)',t)]
    defs.append(d)
cat=ROOT/'Assets/02_Scripts/Config/Catalog/Reinforcement Catalog.asset'
cat_guids=re.findall(r'guid: (\w+)',read(cat).split('reinforcementDefinitions:')[1])
assert len(set(cat_guids))==len(cat_guids)
assert set(cat_guids)=={d['guid'] for d in defs}
parts=['# Active Reinforcement catalog', '', 'This is the separate in-run active slot system, not Settlement passive equipment leveling. These definitions have charges, recharge and effects rather than MaxLevel or per-level purchases. Current serialized values are recorded below. Shop availability also requires runtime weapon, use-type and duplicate eligibility. Base Credits are multiplied by the effective rarity and region multipliers before rounding; they are not manufacturing recipes.', '', f'{len(defs)} unique catalog definitions verified against {link(cat)}. Default price multipliers are Common 1, Rare 1.35, Epic 1.8 and Legendary 2.5; region A/B/C multipliers are 1/1.2/1.35. Definition overrides and runtime eligibility remain authoritative.', '', '| ID and source | Use type and weapon | Rarity | Base Credits | Charges / recharge seconds | Shop / drop flags | Effects |', '|---|---|---|---:|---|---|---|']
for d in defs:
    parts.append(f'| {link(ROOT/d["path"],d["equipmentId"])} | {enum("ReinforcementUseType")[int(d["useType"])]} / {enum("ReinforcementAvailability")[int(d["availability"])]} | {enum("ReinforcementRarity")[int(d["rarity"])]} | {d["cost"]} | {d["maxCharges"]} / {d["rechargeSeconds"]} | {d["canAppearInShop"]} / {d["canAppearAsRandomDrop"]} | {"; ".join(d["effects"])} |')
(OUT/'ACTIVE_REINFORCEMENT_CATALOG.md').write_text('\n'.join(parts)+'\n',encoding='utf-8')
(OUT/'active_reinforcement_catalog.json').write_text(json.dumps(defs,indent=2),encoding='utf-8')
qa=[]
for folder in ['RegionPresentation','EnemyRoster','Region3Repeat','RouteCoreCombat','HudHangar','PlayerReadability','PlayAcceptance']:
    for p in (ROOT/'Logs'/folder).glob('*.xml'):
        if p.name not in ['focused.xml','full.xml','editmode.xml']: continue
        root=ET.parse(p).getroot()
        qa.append({'path':p.relative_to(ROOT).as_posix(), 'summary':root.attrib,'failures':[{'name':n.attrib.get('fullname',n.attrib.get('name')), 'message':n.findtext('failure/message')} for n in root.iter('test-case') if n.attrib.get('result')=='Failed']})
(OUT/'retained_qa_summary.json').write_text(json.dumps(qa,indent=2),encoding='utf-8')
items=json.loads(read(OUT/'equipment_catalog.json'))
print('Active Reinforcement definitions:',len(defs),collections.Counter(d['useType'] for d in defs))
for branch in ['Shared','Sweeper','Breacher','Lancer']:
    a=[d for d in items if d['group']=='Active board' and d['branch']==branch]
    print(branch,sum(d['scrap'] for d in a),sum(d['core'] for d in a))
for q in qa:
    if 'HudHangar' in q['path']: print(q['path'],[f['name'] for f in q['failures']])
