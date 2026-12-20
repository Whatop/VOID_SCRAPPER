"""Offline art/layout mockups and traceable handoff tables. Never Unity evidence."""
from audit import *
from PIL import ImageDraw,ImageFont,ImageChops
import csv,itertools,math,html
P=OUT/'Previews';P.mkdir(exist_ok=True)
BG=(13,22,32,255);INK=(223,237,240,255);SUB=(143,164,176,255)
font=ImageFont.load_default(size=9);small=ImageFont.load_default(size=8)
def label(im,xy,t,c=INK,tiny=False):
 d=ImageDraw.Draw(im);d.fontmode='1';d.text(xy,t,font=small if tiny else font,fill=c)
def load(p):return Image.open(ROOT/p).convert('RGBA')
def native(name,im):
 assert im.size==(480,270);im.convert('RGB').save(P/(name+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).convert('RGB').save(P/(name+'_4x.png'))
def blank(title):
 im=Image.new('RGBA',(480,270),BG);label(im,(8,5),'MOCKUP / '+title);return im
def box(im,xy,fill=BG,outline=(81,95,103,255)):ImageDraw.Draw(im).rectangle(xy,fill,outline)
rows=json.loads(read(OUT/'equipment-live-inventory.json'));ded=sorted([x for x in rows if x['dedicated_41']],key=lambda x:x['prepared_export'])
byid={x['id']:x for x in rows}
initial={x['id']:x for x in json.loads(read(OUT/'Evidence/initial-equipment-inventory.json'))}
# Accurate hotspot fields, separate proposed exports from current production bindings.
cur=json.loads(read(OUT/'cursor-current.json'))
symbols=['plain pointer','open bracket','compressed bars','barred circle','up arrow','diamond','double chevron','open centre crosshair']
new=[]
for x in cur['presets']:
 m=re.search(r'hotspot: \{x: ([\d.]+), y: ([\d.]+)\}',x['serialized']);x['hotspot']=[float(m[1]),float(m[2])]
 n=x['enum'];stem=f'{n:02d}_{x["state"]}'
 new.append({'enum':n,'state':x['state'],'source':rel(OUT/'Sources'/(stem+'.aseprite')),'export':rel(OUT/'Exports'/(stem+'.png')),'old_texture':x['texture'],'old_hotspot':x['hotspot'],'hotspot_texture_top_left':[32,32] if n==7 else [0,0],'canvas':[64,64],'logical_reference':[16,16],'construction_grid':4,'frames':1,'animation_tags':[],'symbol':symbols[n],'import':{'textureType':'Cursor (7)','readWrite':True,'filter':'Point','wrap':'Clamp','mipmaps':False,'compression':'None','NPOT':'None','maxSize':64,'alpha':'RGBA, alpha is transparency','cursorMode':'retain Auto (0)','PPU':'not used by Cursor.SetCursor'}})
save('cursor-current.json',cur);save('cursor-delivery.json',new)
for r in rows:
 r['proposed_asset']=r['prepared_export'] if r['dedicated_41'] else r['current_icon']
 r['initial_icon']=initial[r['id']]['current_icon'];r['initial_icon_guid']=initial[r['id']]['icon_guid']
 r['decision']='retain concurrently integrated pack 41 binding' if r['matches_prepared_pixels'] else 'reuse prepared pack 41 artwork; developer-only future rebind' if r['dedicated_41'] else 'retain current binding unchanged'
save('equipment-live-inventory.json',rows)
columns=['id','kind','status','in_catalog','initial_icon','initial_icon_guid','current_icon','icon_guid','source','proposed_asset','decision','max_level','scrap_cost','core_cost']
with (OUT/'equipment-asset-map.csv').open('w',encoding='utf-8-sig',newline='')as f:
 w=csv.DictWriter(f,columns,extrasaction='ignore');w.writeheader();w.writerows(rows)
lines=['# Current equipment values — audit, not a balance proposal','',
 'Captured from the current local saved assets. Effect rows below are serialized level increments/settings; see HANDOFF.txt for accumulation and special consumers. Manufacturing costs are Scrap Parts / Core Shards. A serialized zero recipe on legacy/reinforcement entries does not grant free manufacturing. Full raw fields, prerequisites, cooldowns and reinforcement effects are in equipment-live-inventory.json.','',
 '| ID | Catalog status | Max level | Scrap / Core | Serialized level effects |','|---|---|---:|---:|---|']
for r in rows:
 if r['kind']!='Trait':continue
 effects='; '.join('L'+str(e['level'])+' '+e['effect']+' '+e['value'] for e in r['effects']) or ('StructuralFrameProfile deployment combination' if 'frame' in r['id'] else 'See dedicated status consumer')
 lines.append('| '+r['id']+' | '+r['status']+' | '+r['max_level']+' | '+str(r['scrap_cost'])+' / '+str(r['core_cost'])+' | '+effects+' |')
(OUT/'EQUIPMENT_VALUES.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
# Current and replacement cursor construction/native comparison, no DPI simulation.
im=blank('CURSOR ART / native footprint at saved 1920x1080')
for i,r in enumerate(new):
 x=10+i%4*118;y=28+i//4*111
 label(im,(x,y),str(i)+' '+r['state']);old=load(r['old_texture']).resize((16,16),Image.Resampling.NEAREST);ni=load(r['export']).resize((16,16),Image.Resampling.NEAREST)
 label(im,(x,y+16),'Old  New',tiny=True);im.alpha_composite(old,(x,y+30));im.alpha_composite(ni,(x+31,y+30));im.alpha_composite(ni.resize((48,48),Image.Resampling.NEAREST),(x+64,y+28))
 label(im,(x,y+83),'TIP '+str(r['hotspot_texture_top_left']),tiny=True)
label(im,(8,253),'64 hardware px = 16 logical px only at 4x; OS/DPI not verified.',tiny=True);native('Cursor_States',im)
world_path='Logs/BaseStationUI/BlockoutUISecurityAfter/Rendered/security-approach.png'
shop_path='Logs/BaseStationUI/BlockoutUIShopAfterStable/Rendered/shop-long-en.png'
provenance=[]
for name,bg,idx,pos in [('Cursor_Combat',world_path,7,(56,49)),('Cursor_UI',shop_path,1,(140,197))]:
 im=load(bg);assert im.size==(480,270)
 sprite=load(new[idx]['export']).resize((16,16),Image.Resampling.NEAREST);hp=(8,8) if idx==7 else(0,0)
 im.alpha_composite(sprite,(pos[0]-hp[0],pos[1]-hp[1]));box(im,(2,266-13,478,269));label(im,(7,256),'MOCKUP / cursor composite on prior capture; not a new Play run.',tiny=True);native(name,im)
 provenance.append({'preview':name,'background':bg,'background_sha256':sha(ROOT/bg),'added':'cursor at 1 logical pixel per 4 export pixels; footer label','unchanged':'background framing, player, HUD, projectiles'})
# Light and dark backgrounds show silhouette independence from hue.
im=blank('CURSOR CONTRAST / authored background samples')
for row,col in enumerate([(6,12,13,255),(81,95,103,255),(196,204,203,255)]):
 box(im,(8,27+row*71,471,87+row*71),col)
 for i,r in enumerate(new):
  x=22+i*56;y=37+row*71;im.alpha_composite(load(r['export']).resize((16,16),Image.Resampling.NEAREST),(x,y))
  label(im,(x-1,y+25),r['state'][:7],(7,9,25,255) if row==2 else INK,tiny=True)
native('Cursor_Contrast',im)
# Every prepared icon shown at both actual current UI sizes, originals unmodified.
def icon(r,size,prepared=True):return load(r['prepared_export'] if prepared and r['dedicated_41'] else initial[r['id']]['current_icon']).resize((size,size),Image.Resampling.NEAREST)
for size in [10,18]:
 im=blank(f'EQUIPMENT / audit-start -> now integrated / {size}px')
 for i,r in enumerate(ded):
  x=8+i%7*67;y=28+i//7*54
  label(im,(x,y),Path(r['prepared_export']).stem[:2]+' '+r['id'].split('_')[0],tiny=True)
  im.alpha_composite(icon(r,size,False),(x+3,y+15));im.alpha_composite(icon(r,size),(x+34,y+15));label(im,(x+24,y+15),'>',tiny=True)
  label(im,(x,y+36),r['id'].split('_')[-1][:11],tiny=True)
 label(im,(8,252),'Reuse all 28; no item redraw. Names/details remain required.',tiny=True);native('Equipment_'+str(size)+'px',im)
frames={s:load('Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_'+s+'.png') for s in ['Idle','Selected','Equipped','Locked','EquippedMarker']}
lock=load('ArtTools/Aseprite/Output/33_EquipmentSlotUI/UI_EquipmentSlot_64_LockedMarker.png')
def sliced(src,w=44,h=44,b=12):
 if not b:return src.resize((w,h),Image.Resampling.NEAREST)
 out=Image.new('RGBA',(w,h));ss=[0,b,64-b,64];xx=[0,b,w-b,w];yy=[0,b,h-b,h]
 for y in range(3):
  for x in range(3):out.alpha_composite(src.crop((ss[x],ss[y],ss[x+1],ss[y+1])).resize((xx[x+1]-xx[x],yy[y+1]-yy[y]),Image.Resampling.NEAREST),(xx[x],yy[y]))
 return out
overlap=[]
for r in ded:
 mask=Image.new('L',(44,44));mask.paste(icon(r,18).getchannel('A'),(13,5))
 fm=sliced(frames['Locked']).getchannel('A');pm=Image.new('L',(44,44));pm.paste(lock.resize((8,6),Image.Resampling.NEAREST).getchannel('A'),(33,4))
 overlap.append({'id':r['id'],'initial_locked_frame_intersection':sum(a>0 and b>0 for a,b in zip(mask.get_flattened_data(),fm.get_flattened_data())),'current_corner_marker_intersection':sum(a>0 and b>0 for a,b in zip(mask.get_flattened_data(),pm.get_flattened_data()))})
save('Evidence/frame-overlap.json',{'method':'integer nearest approximation, not Unity rasterization; latest saved 44 card / 18 icon at 13,5 / marker8x8 at33,3 preserve aspect =>8x6 at33,4. Initial frame retained for before/after evidence only.','rows':overlap})
im=blank('UI STATES / saved geometry, icon pack 41 reused')
states=[(False,False,False),(True,False,False),(False,True,False),(True,True,False),(False,False,True),(True,False,True),(False,True,True),(True,True,True)]
r=byid['mg_terminal_guidance']
for i,(sel,eq,lk) in enumerate(states):
 x=9+i*58;label(im,(x,27),f'S{int(sel)} E{int(eq)}',tiny=True);label(im,(x,38),'L'+str(int(lk)),tiny=True)
 card=Image.new('RGBA',(44,44),BG);fr='Selected' if sel else 'Idle'
 card.alpha_composite(sliced(frames[fr],b=0 if fr=='Equipped' else 12))
 pic=icon(r,18)
 if lk:pic.putdata([(round(rr*.35),round(gg*.35),round(bb*.35),round(aa*.7)) for rr,gg,bb,aa in pic.get_flattened_data()])
 card.alpha_composite(pic,(13,5))
 if eq and not lk:card.alpha_composite(frames['EquippedMarker'].resize((8,6),Image.Resampling.NEAREST),(33,3))
 if lk:card.alpha_composite(lock.resize((8,6),Image.Resampling.NEAREST),(33,4))
 label(card,(7,25),'ITEM',tiny=True);label(card,(12,34),'Lv 1',tiny=True);im.alpha_composite(card,(x,53))
label(im,(8,105),'S = Selected / E = Equipped / L = Locked (latest saved renderer)',tiny=True)
label(im,(8,121),'CURRENT: separate top-right marker; selection remains visible')
for i,r in enumerate(ded[:7]):
 x=10+i*67;card=Image.new('RGBA',(44,44),BG);card.alpha_composite(sliced(frames['Idle']));card.alpha_composite(icon(r,18),(13,5));card.alpha_composite(lock.resize((8,6),Image.Resampling.NEAREST),(33,4));label(card,(7,25),'ITEM',tiny=True);label(card,(12,34),'Lv 1',tiny=True);im.alpha_composite(card,(x,141))
label(im,(8,193),'Concurrent developer work preserved; this art pass changed no bindings.',tiny=True)
label(im,(8,210),'Current Active: 32px frame / 18px icon; charge/duration stay UI-owned.',tiny=True)
active=frames['Equipped'].resize((32,32),Image.Resampling.NEAREST);active.alpha_composite(icon(byid['rf_burst_barrier'],18,False),(7,7));im.alpha_composite(active,(12,227));label(im,(55,231),'Existing current-slot role; not a permanent item property.',tiny=True)
native('Equipment_UI_States',im)
# Unresolved reward typography: one presentation proposal, same three choices/click semantics.
im=blank('SUPERSEDED / pre-concurrent Reward concept')
box(im,(24,23,455,253),(8,17,26,255),(75,164,188,255));label(im,(40,29),'CHOOSE A REWARD  /  3 existing choices')
contents=[('sg_slug_coupler','Slug Coupler','SHOTGUN  |  Lv 1 > 2','Two central pellets combine into one slug. Others remain.','L2 slug speed x1.15; slug pierce +1. No hit guarantee.'),('mg_heat_exchanger','Heat Exchanger','MACHINE GUN  |  Lv 1 > 2','Improves cooling after sustained fire.','L2 increment: cooling delay -0.05s; retain L1 rate +20%.'),('shared_periodic_reflector','Periodic Reflector','SHARED  |  NEW Lv 1','A periodic shield reflects a hostile projectile.','L1 recharge setting: 20s. Higher levels replace this setting.')]
for i,(id,title,meta,desc,effect) in enumerate(contents):
 y=49+i*61;box(im,(35,y,444,y+56),(17,34,46,255),(81,95,103,255));im.alpha_composite(icon(byid[id],18),(42,y+7));label(im,(69,y+3),title);label(im,(69,y+16),meta,tiny=True);label(im,(43,y+29),desc,tiny=True);label(im,(43,y+41),effect,tiny=True)
label(im,(40,235),'Click a card to choose. Full localized body may scroll; never shrink.',tiny=True)
sup=OUT/'Evidence/Superseded';sup.mkdir(exist_ok=True)
im.convert('RGB').save(sup/'Reward_PreConcurrentConcept_480x270.png')
im.resize((1920,1080),Image.Resampling.NEAREST).convert('RGB').save(sup/'Reward_PreConcurrentConcept_4x.png')
# Separate state proposals, no enum extension or world-selection guarantee.
im=blank('UNAPPROVED / WORLD STATE GLYPHS')
for i,(id,title,desc) in enumerate([('EnemyCandidate','Hostile candidate','Broken brackets: target candidate, not lock-on.'),('InteractionEligible','Interaction eligible','At CurrentTarget prompt anchor; not mouse hover.')]):
 p=OUT/'Proposals/Exports'/(id+'.png');spr=Image.open(p).convert('RGBA');y=41+i*96
 im.alpha_composite(spr.resize((16,16),Image.Resampling.NEAREST),(20,y));im.alpha_composite(spr,(55,y-10));label(im,(133,y),title);label(im,(133,y+19),desc,tiny=True)
label(im,(12,246),'Developer must approve acquisition and priority before use.',tiny=True);native('World_State_Proposals',im)
# Shotgun diagram uses the current 32px/unit scale, not a combat capture or predicted impact map.
shot_cases=[('Base',0,0,False),('FullChoke',1,0,False),('SlugL3',0,3,True)]
shotdata=[]
for name,choke,slug,overpressure in shot_cases:
 im=blank('UNAPPROVED SHOTGUN GUIDE / '+name+' / 32px per unit')
 origin=(98,139);R=8*32;spread=max(12,40*(1-.4*choke)) if choke else 40
 box(im,(8,24,471,247),(6,12,13,255),(46,56,68,255))
 d=ImageDraw.Draw(im);d.ellipse((94,135,102,143),outline=INK);label(im,(34,152),'Muzzle origin',tiny=True)
 angles=[]
 for i in range(6):
  if slug and i==3:continue
  nominal=0 if slug and i==2 else math.copysign(abs(i/5*2-1)**1.55,i/5*2-1)*spread/2
  radius=R*(1.1 if slug and i==2 else 1);angles.append(nominal)
  # Small uncertainty strokes span saved +/-1.25 degree jitter and +/-3% range.
  for jitter in [-1.25,0,1.25]:
   if slug and i==2 and jitter:continue
   a=math.radians(nominal+jitter);p1=(round(origin[0]+radius*.97*math.cos(a)),round(origin[1]+radius*.97*math.sin(a)));p2=(round(origin[0]+radius*1.03*math.cos(a)),round(origin[1]+radius*1.03*math.sin(a)))
   d.line([p1,p2],fill=(101,116,129,255))
  # Very short angle ticks near muzzle, never full bright ray bands.
  a=math.radians(nominal);d.line([(round(origin[0]+30*math.cos(a)),round(origin[1]+30*math.sin(a))),(round(origin[0]+34*math.cos(a)),round(origin[1]+34*math.sin(a)))],fill=INK)
 if overpressure:
  for distance in [1.25,4]:
   x=origin[0]+round(distance*32);d.line([(x,origin[1]+5),(x,origin[1]+8)],fill=(192,106,46,255))
  label(im,(121,165),'Conditional bonus markers: 1.25u / 4u',tiny=True)
 label(im,(16,32),'Envelope samples, not guaranteed trajectories or hits.',tiny=True)
 label(im,(16,46),f'6 base pellets | spread {spread:g} deg | jitter +/-1.25 deg',tiny=True)
 label(im,(16,213),'Range uses runtime modifiers, variation, slug level and lifetime.',tiny=True)
 label(im,(16,227),'Collisions may stop shots earlier. No target damage prediction.',tiny=True)
 native('Shotgun_'+name+'_Proposal',im)
 shotdata.append({'case':name,'approval':'proposal only','basePellets':6,'aimChokeStrength':choke,'spreadDegrees':spread,'baseRangeUnits':8,'rangeVariation':.03,'jitterDegrees':1.25,'centerWeightExponent':1.55,'slugLevel':slug,'overpressureEquipped':overpressure,'nominalAngles':angles,'scalePixelsPerUnit':32})
save('Proposals/shotgun-preview-data.json',shotdata);save('preview-provenance.json',provenance)
# Palette, bounds, size sampling and uniqueness evidence.
allowed=set(json.loads(read(ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/equipment_spec.json'))['palette'].values())
qa=[]
for p in list((OUT/'Exports').glob('*.png'))+list((OUT/'Proposals/Exports').glob('*.png')):
 im=Image.open(p).convert('RGBA');colors={f'{r:02X}{g:02X}{b:02X}' for r,g,b,a in im.get_flattened_data() if a};assert colors<=allowed
 assert set(im.getchannel('A').get_flattened_data())=={0,255};assert im.size==(64,64)
 qa.append({'file':rel(p),'bounds':im.getbbox(),'colors':sorted(colors),'binary_alpha':True,'dimensions':im.size})
distinct=[]
for size in [10,18]:
 equal=[(a['id'],b['id']) for a,b in itertools.combinations(ded,2) if icon(a,size).tobytes()==icon(b,size).tobytes()]
 distinct.append({'size':size,'identical_pairs':equal,'caution':'No identical pixels is not proof of perceptual discrimination.'})
save('Evidence/art-checks.json',{'new_art':qa,'equipment_native_duplicate_check':distinct})
print({'previews':len(list(P.glob('*480x270.png'))),'initial_locked_intersections_range':[min(x['initial_locked_frame_intersection'] for x in overlap),max(x['initial_locked_frame_intersection'] for x in overlap)],'current_marker_intersections':sum(x['current_corner_marker_intersection'] for x in overlap),'palette_pass':True})
