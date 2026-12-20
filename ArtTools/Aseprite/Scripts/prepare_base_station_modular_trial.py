"""Create-only audit and copied references for the modular art trial."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json,hashlib,subprocess,math,shutil
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'ArtTools/Aseprite/Output/43_BaseStationModularTrial'
assert not OUT.exists(),'Unused output directory required'
OUT.mkdir();(OUT/'Evidence').mkdir();(OUT/'References').mkdir();(OUT/'Previews').mkdir()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,obj): (OUT/name).write_text(json.dumps(obj,indent=2,ensure_ascii=False),encoding='utf-8')
own_scripts={'prepare_base_station_modular_trial.py','build_base_station_modular_trial.lua','Generate-BaseStationModularTrial.ps1','review_base_station_modular_trial.py','validate_base_station_modular_trial.py'}
paths=set(p for p in subprocess.check_output(['git','ls-files','--cached','--others','--exclude-standard','-z'],cwd=ROOT).decode('utf-8').split('\0') if p)
for directory in ['Input','Output','Scripts']:
    paths.update(p.relative_to(ROOT).as_posix() for p in (ROOT/'ArtTools/Aseprite'/directory).rglob('*') if p.is_file() and OUT not in p.parents)
paths.update(p.relative_to(ROOT).as_posix() for p in (ROOT/'Logs/BaseStationBlockout').rglob('*') if p.is_file() and p.suffix.lower() in ('.txt','.json','.html'))
hashes={s:sha(ROOT/s) for s in sorted(paths) if (ROOT/s).is_file() and OUT not in (ROOT/s).parents and not (s.startswith('ArtTools/Aseprite/Scripts/') and Path(s).name in own_scripts)}
save('Evidence/preservation_baseline.json',hashes)
(OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
geo=json.loads((ROOT/'Logs/BaseStationBlockout/final-geometry.json').read_text(encoding='utf-8-sig'))
shutil.copyfile(ROOT/'Logs/BaseStationBlockout/final-geometry.json',OUT/'References/final-geometry.json')
angles=[];segments=[]
for layout in geo['layouts']:
    for deck in layout['decks']:
        pts=deck['polygon']
        for a,b in zip(pts,pts[1:]+pts[:1]):
            dx,dy=[round((b[i]-a[i])*32) for i in (0,1)]
            g=math.gcd(abs(dx),abs(dy)); ratio=[abs(dx)//g,abs(dy)//g]
            angles.append(dict(layout=layout['id'],deck=deck['id'],a=a,b=b,deltaPixels=[dx,dy],reducedSlopeXY=ratio,on4pxGrid=all(abs(v*8-round(v*8))<1e-6 for v in a+b)))
    for i,r in enumerate(layout['walls']):
        w,h=round((r[2]-r[0])*32),round((r[3]-r[1])*32)
        segments.append(dict(layout=layout['id'],index=i,rect=r,pixelSize=[w,h],length=max(w,h),thickness=min(w,h)))
save('Evidence/geometry_audit.json',dict(deckEdges=angles,walls=segments,nonCardinalRatios=sorted(set(tuple(e['reducedSlopeXY']) for e in angles if all(e['reducedSlopeXY']))),conclusion='Multiple oblique runs. Trial tests polygon clipping and native axis-aligned edge crops; no arbitrary texture rotation or whole-polygon stretch.'))
files=sorted((ROOT/'Assets/Space Kit/Walls').glob('wall*.png'))+sorted((ROOT/'Assets/Space Kit/Walls/corner').glob('*.png'))
sheet=Image.new('RGB',(960,math.ceil(len(files)/8)*128),'#111820');d=ImageDraw.Draw(sheet);font=ImageFont.load_default(size=10)
inventory=[]
for i,p in enumerate(files):
    im=Image.open(p).convert('RGBA');x=(i%8)*120;y=(i//8)*128
    # Inspection thumbnails only. Originals retain their exact dimensions.
    thumb=im.copy();thumb.thumbnail((100,98),Image.Resampling.NEAREST);sheet.paste(thumb,(x+10,y+15),thumb)
    d.text((x+4,y+114),p.stem[:20],font=font,fill='#D6DEDA')
    inventory.append(dict(path=p.relative_to(ROOT).as_posix(),size=list(im.size),bounds=im.getbbox(),sha256=sha(p)))
sheet.save(OUT/'Evidence/existing_wall_audit.png');save('Evidence/existing_wall_inventory.json',inventory)
reference_files=[]
for folder in ['12_SalvageTradingStation','13_RaiderBase','42_BaseStationStates']:
    base=ROOT/'ArtTools/Aseprite/Output'/folder
    for p in base.rglob('*'):
        if p.is_file() and p.suffix in ('.aseprite','.png','.json') and not any(s in p.parts for s in ['Previews','Evidence']):
            dst=OUT/'References'/folder/p.relative_to(base);dst.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(p,dst)
            reference_files.append(dict(original=p.relative_to(ROOT).as_posix(),copy=dst.relative_to(OUT).as_posix(),sha256=sha(p)))
for p in [ROOT/'Assets/Space Kit/Walls/DIx2.png',ROOT/'Assets/Space Kit/Walls/Muchin.png',ROOT/'Assets/Space Kit/UI/portal.png']:
    dst=OUT/'References'/p.name;shutil.copyfile(p,dst);reference_files.append(dict(original=p.relative_to(ROOT).as_posix(),copy=dst.relative_to(OUT).as_posix(),sha256=sha(p)))
save('reference_hashes.json',reference_files)
print('Protected files',len(hashes),'Wall sources',len(files),'Deck edge ratios',sorted(set(tuple(e['reducedSlopeXY']) for e in angles if all(e['reducedSlopeXY']))))
print('Wall lengths:',sorted(set((s['layout'],s['length'],s['thickness']) for s in segments)))
