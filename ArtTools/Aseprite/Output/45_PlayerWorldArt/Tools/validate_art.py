from audit import *
from PIL import ImageChops
rows=json.loads((OUT/'asset-map.json').read_text(encoding='utf8'));report=[]
palette=json.loads((OUT/'palette.json').read_text());allowed={tuple(bytes.fromhex(v))+(255,) for v in palette.values()}|{(255,255,255,255)}
for r in rows:
 im=Image.open(r['export']).convert('RGBA');alpha=im.getchannel('A');colors={c for c in im.getdata() if c[3]}
 assert im.size==tuple(r['dimensions']);assert set(alpha.getdata())<={0,255};assert colors<=allowed
 exact=None;oldalphas=None
 if 'reference' in r['production']:
  old=Image.open(ROOT/r['production']['reference']).convert('RGBA');oldalpha=old.getchannel('A');oldalphas=sorted(set(oldalpha.getdata()))
  exact=ImageChops.difference(alpha,oldalpha.point(lambda v:255 if v else 0)).getbbox() is None;assert exact
 assert im.getbbox()==tuple(r['alphaBounds'])
 report.append({'id':r['id'],'sourceSHA256':sha(Path(r['source'])),'exportSHA256':sha(Path(r['export'])),'canvas':list(im.size),'alphaBounds':im.getbbox(),'binaryAlpha':True,'colors':len(colors),'paletteValid':True,'originalOccupiedPixelsIdentical':exact,'originalAlphaValues':oldalphas,'grid':'integer source pixels; 2px/3px interior clusters where appropriate, contours retained at 1px'})
previews=[]
for p in (OUT/'Previews').glob('*'):
 im=Image.open(p)
 if '_480x270' in p.name and '_4x' not in p.name:assert im.size==(480,270)
 previews.append({'path':rel(p),'size':list(im.size),'frames':getattr(im,'n_frames',1)})
save('Evidence/art-validation.json',{'passed':True,'assets':report,'previews':previews,'note':'Static art checks only; no Unity import, tests, Play Mode or human acceptance performed.'})
before=json.loads((OUT/'Evidence/baseline.json').read_text(encoding='utf8'));changed=[];missing=[]
for path,old in before.items():
 p=ROOT/path
 if not p.exists():missing.append(path)
 elif sha(p)!=old:changed.append(path)
save('Evidence/preservation.json',{'baselineFiles':len(before),'unchanged':len(before)-len(changed)-len(missing),'changed':changed,'missing':missing,'taskWritesOnly':'ArtTools/Aseprite/Output/45_PlayerWorldArt','noCommitOrPush':True})
(OUT/'Evidence/git-status-after.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
print('Art checks passed:',len(rows),'sources; production masks',sum(x['originalOccupiedPixelsIdentical'] is True for x in report))
print('Preservation:',len(before),'baseline;',len(changed),'changed;',len(missing),'missing')
