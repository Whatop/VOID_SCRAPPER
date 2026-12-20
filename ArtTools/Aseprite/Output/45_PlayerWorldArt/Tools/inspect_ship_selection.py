from audit import *
g=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'));rows=[]
for name in ['01_basic_ship','02_shotgun_ship','03_sniper_ship']:
 p=ROOT/'Assets/02_Scripts/Settlement'/(name+'.asset');t=read(p);m=re.search(r'previewSprite: \{fileID: (-?\d+), guid: (\w+)',t);sid=int(m[1]);png=ROOT/g[m[2]];mt=read(Path(str(png)+'.meta'));im=Image.open(png).convert('RGBA')
 sub=next(s for s in re.split(r'    - serializedVersion:',mt.split('  spriteSheet:')[-1]) if re.search(r'      internalID: '+str(sid)+r'\b',s));rect={k:int(float(re.search(r'^        '+k+r': ([^\n]+)',sub,re.M)[1])) for k in ['x','y','width','height']};x,y,w,h=[rect[k] for k in ['x','y','width','height']];im=im.crop((x,im.height-y-h,x+w,im.height-y));dest=OUT/'References'/(name+'_selection.png');im.save(dest)
 rows.append({'shipDefinition':rel(p),'shipId':field(t,'shipId'),'texture':rel(png),'GUID':m[2],'spriteFileID':sid,'rect':rect,'ppu':float(field(mt,'spritePixelsToUnits')),'previewReference':rel(dest),'status':'Existing selected-ship artwork; preserved. Only saved Tutorial MachineGun override has replacement art in this pack.'})
save('Evidence/weapon-ship-selection.json',rows)
print(json.dumps(rows,indent=2))
