"""Read-only production inventory; writes only the new equipment review package."""
from pathlib import Path
import collections, hashlib, json, re, subprocess
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'ArtTools/Aseprite/Output/41_EquipmentIcons'
def read(p): return p.read_text(encoding='utf-8-sig', errors='replace')
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def rel(p): return p.relative_to(ROOT).as_posix()
def field(text, name, default=''):
    m = re.search(r'^  '+re.escape(name)+r': (.*(?:\n    [^\n]*)*)', text, re.M)
    if not m: return default
    value = re.sub(r'\n    ', ' ', m[1])
    if value.startswith('"'):
        try: return json.loads(value)
        except ValueError: pass
    return value
def write(name, obj): (OUT/name).write_text(json.dumps(obj, ensure_ascii=False, indent=2),encoding='utf-8')

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    baseline = OUT/'preservation_baseline.json'
    if not baseline.exists():
        protected=[]
        for root in ['Assets/01_Scenes','Assets/02_Scripts','Assets/03_Prefabs','Assets/Art','Assets/WeaponTrait_Numbered','ArtTools/Aseprite/Input','ArtTools/Aseprite/Output','ArtTools/Aseprite/Scripts','Docs/Design']:
            for p in (ROOT/root).rglob('*'):
                if p.is_file() and OUT not in p.parents and p != Path(__file__).resolve():
                    protected.append({'path':rel(p),'sha256':sha(p)})
        write('preservation_baseline.json',protected)
        (OUT/'git_status_before.txt').write_bytes(subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT))
    metas={}
    for root in ['Assets/02_Scripts/Config','Assets/Art','Assets/WeaponTrait_Numbered','Assets/Space Kit','Assets/DinV']:
        for p in (ROOT/root).rglob('*.meta'):
            m=re.search(r'^guid: (\w+)',read(p),re.M)
            if m: metas[m[1]]=p.with_suffix('')
    cat=read(ROOT/'Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset')
    members=set(re.findall(r'guid: (\w+)',cat.split('  traitDefinitions:')[1]))
    code=read(ROOT/'Assets/02_Scripts/Data/TraitDefinition.cs')
    enum=re.search(r'enum TraitEffectType\s*\{(.*?)\}',code,re.S)[1]
    enum=re.sub(r'//[^\n]*','',enum)
    effects=[x.strip() for x in enum.split(',') if x.strip()]
    rows=[]
    for kind, folder, key in [('Trait','TraitDefinition','traitId'),('Reinforcement','ReinforcementDefinition','equipmentId')]:
        for p in sorted((ROOT/'Assets/02_Scripts/Config'/folder).rglob('*.asset')):
            t=read(p); ident=field(t,key)
            if not ident: continue
            guid=re.search(r'^guid: (\w+)',read(Path(str(p)+'.meta')),re.M)[1]
            iconfield=field(t,'icon'); mi=re.search(r'guid: (\w+)',iconfield)
            ip=metas.get(mi[1]) if mi else None
            status=('board' if field(t,'developmentRoster')=='1' else 'research Special' if field(t,'requiredStoryPartAnalysis','0')!='0' else 'hidden boss' if ident.startswith('boss_') else 'story Curse' if ident=='pixel_curse' else 'legacy') if kind=='Trait' else 'active reinforcement'
            in_cat=guid in members if kind=='Trait' else None
            e=[]
            for lev,typ,val in re.findall(r'- level: (\d+)\s+effectType: (\d+)\s+value: ([^\n]+)',t):
                e.append({'level':int(lev),'type':effects[int(typ)],'value':val.strip()})
            icon=rel(ip) if ip and ip.exists() else None
            row={'id':ident,'kind':kind,'status':status,'in_trait_catalog':in_cat,'definition':rel(p),'definition_guid':guid,'display_name':field(t,'displayName'),'description':field(t,'description'),'effects':e,'effectType':field(t,'effectType'),'icon_binding':iconfield,'current_icon':icon,'source':None,'decision':'retain existing','max_level':field(t,'maxLevel'),'weaponTreeType':field(t,'weaponTreeType'),'rarity':field(t,'rarity'),'shopItemType':field(t,'shopItemType')}
            if icon:
                im=Image.open(ip).convert('RGBA')
                row.update(icon_size=list(im.size),icon_bounds=list(im.getbbox()),icon_colors=len(im.getcolors(im.width*im.height)),icon_alpha=sorted({c[3] for c in im.get_flattened_data()}))
                original=ROOT/'Assets/WeaponTrait_Numbered'/ip.relative_to(ROOT/'Assets/02_Scripts/Config/Icons') if 'Assets/02_Scripts/Config/Icons/' in icon else None
                if original and original.exists(): row['source']=rel(original);row['source_export_bytes_equal']=sha(original)==sha(ip)
            if kind=='Trait' and status in ('board','research Special') and ip and ident not in ip.stem:
                row['decision']='dedicated icon absent; inspect reuse'
            if not icon: row['decision']='missing icon binding'
            rows.append(row)
    write('inventory.json',rows)
    counts=collections.Counter(x['status'] for x in rows)
    print('INVENTORY',dict(counts),'traits in catalog',sum(x['in_trait_catalog'] is True for x in rows),'total',len(rows))
    for r in rows:
        if r['decision']!='retain existing': print(r['id'],r['status'],Path(r['current_icon']).name if r['current_icon'] else 'NULL','; '.join(sorted({e['type'] for e in r['effects']})))
    # Existing artwork contact sheet: copies for inspection, never a runtime export.
    icons=[r for r in rows if r['current_icon']]
    sheet=Image.new('RGB',(800,((len(icons)+7)//8)*100),(13,22,32)); d=ImageDraw.Draw(sheet)
    for i,r in enumerate(icons):
        x=(i%8)*100;y=(i//8)*100
        im=Image.open(ROOT/r['current_icon']).convert('RGBA');im.thumbnail((64,64),Image.Resampling.NEAREST)
        sheet.paste(im,(x+(100-im.width)//2,y),im)
        d.text((x+2,y+65),Path(r['definition']).stem[:17],fill='white')
        d.text((x+2,y+78),r['status'][:17],fill=(130,170,185))
    sheet.save(OUT/'Existing_Icons_ContactSheet.png')

if __name__=='__main__':main()
