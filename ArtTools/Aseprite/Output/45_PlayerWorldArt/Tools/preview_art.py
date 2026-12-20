from audit import *
from PIL import ImageDraw,ImageFont,ImageChops
assets=json.loads((OUT/'asset-map.json').read_text(encoding='utf8'));byid={r['id']:r for r in assets}
contextrefs=json.loads((OUT/'Evidence/context-reference-bindings.json').read_text(encoding='utf8'))
productionaudit=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'))
F=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',10)
S=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',9)
L=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',14)
def openim(p):return Image.open(p).convert('RGBA')
def paste(im,sp,c,scale=1):
 if scale!=1:sp=sp.resize((max(1,round(sp.width*scale)),max(1,round(sp.height*scale))),Image.Resampling.NEAREST)
 im.alpha_composite(sp,(round(c[0]-sp.width/2),round(c[1]-sp.height/2)))
def text(im,pos,t,c='#B8C5C5',f=F):ImageDraw.Draw(im).text(pos,t,font=f,fill=c)
def save(im,name):
 im.convert('RGB').save(OUT/'Previews'/name)
 if im.size==(480,270):im.resize((1920,1080),Image.Resampling.NEAREST).convert('RGB').save(OUT/'Previews'/(Path(name).stem+'_4x.png'))
def reference(r):return openim(ROOT/r['production']['reference']) if 'reference' in r['production'] else openim(ROOT/r['production']['oldTexture'])
def native(r):return r['production'].get('nativeCanvas',[7.2,7.2])[0]/r['dimensions'][0]
def sheet(rows,name,cols=3):
 w=cols*330;h=math.ceil(len(rows)/cols)*230
 im=Image.new('RGBA',(w,h),'#101923')
 for i,r in enumerate(rows):
  x=(i%cols)*330;y=(i//cols)*230;text(im,(x+8,y+6),r['id'],f=L)
  scale=min(3,100/max(r['dimensions']));paste(im,reference(r),(x+80,y+95),scale);paste(im,openim(r['export']),(x+240,y+95),scale)
  text(im,(x+15,y+160),'CURRENT');text(im,(x+184,y+160),'REPLACEMENT')
  paste(im,reference(r),(x+80,y+201),native(r));paste(im,openim(r['export']),(x+240,y+201),native(r));text(im,(x+8,y+217),'Native footprint; bottom row',f=S)
 save(im,name)
sheet([r for r in assets if r['id'].startswith('NPC_')],'NPC_FourRole_Comparison.png',2)
sheet([r for r in assets if r['id'].startswith(('Supply','Wreck','Hull'))],'Harvest_AllVariants_Comparison.png',3)
sheet([byid['Tutorial_Craft_Normal']],'Tutorial_Inspection.png',1)
# Reference actual native framing; overwrite only a copy. Clearly marked as an offline composite.
background=ROOT/'Logs/CurseEquipmentPresentation/BoundaryTopRevision/accepted-final/Rendered/05-curse-moving-firing.png'
original=openim(background)
assert original.size==(480,270)
def context(title):
 im=original.copy()
 # Quiet repeated background swatch removes prior world objects in the study area.
 patch=original.crop((360,105,472,215))
 for y in [76,186]:
  for x in range(0,480,112):im.paste(patch,(x,y))
 ImageDraw.Draw(im).rectangle((0,252,479,269),fill='#101923');text(im,(5,255),'OFFLINE MOCKUP | '+title,f=S)
 return im
def player(im,c,concept=None,scale=.45):
 sp=openim(concept['export']) if concept else openim(ROOT/'Assets/Art/ApprovedIntegration/Player/CurseBase.png');paste(im,sp,c,scale)
def bodyrow(im,rows,y):
 for i,r in enumerate(rows):
  x=60+i*120;npcbody(im,r,(x,y));text(im,(x-49,y+28),r['id'].replace('NPC_',''),f=S)
def npcbody(im,r,c):
 o=next(o for o in productionaudit if o['asset']==r['production']['asset'])
 for plat in [v for v in o['renderers'] if v['path'].endswith('/PLAT_0')]:
  sp=openim(ROOT/plat['extracted_reference']);paste(im,sp,c,plat['native_canvas'][0]/sp.width)
 paste(im,openim(r['export']),c,native(r))
im=context('FOUR NPC ROLES / measured 44.8px canvases')
roles=[byid['NPC_'+n] for n in ['Technician','Converter','BlackMarket','RescueContact']]
bodyrow(im,roles,120)
for x in [60,180,300,420]:player(im,(x-22,191))
text(im,(16,219),'Player shown at saved Expedition 7.2px canvas.',f=S)
save(im,'NPC_Native_480x270.png')
im=context('HARVEST FAMILIES / native scale')
for i,fam in enumerate(['Supply','Wreck','Hull']):
 x=80+i*160;text(im,(x-45,78),{'Supply':'SupplyContainer','Wreck':'HighValueWreck','Hull':'DestroyedHull'}[fam],f=S)
 r=byid[fam+'_01'];paste(im,openim(r['export']),(x,130),native(r));player(im,(x-36,190));text(im,(x-55,218),f'{r["production"]["nativeCanvas"][0]:g}px canvas',f=S)
save(im,'Harvest_Native_480x270.png')
# Tutorial scale is intentionally different from Expedition; no camera/player scale change.
im=context('TUTORIAL CRAFT / current and replacement')
r=byid['Tutorial_Craft_Normal'];paste(im,reference(r),(120,140),.75);paste(im,openim(r['export']),(360,140),.75)
text(im,(82,91),'CURRENT');text(im,(317,91),'REPLACEMENT')
text(im,(38,204),'32px source x 0.75 = 24px canvas; 22.5 x 19.5px solid.',f=S)
text(im,(50,223),'Post-transformation square remains unchanged.',f=S)
save(im,'Tutorial_Native_480x270.png')
im=context('PLAYER SQUARE / UNAPPROVED CONCEPTS')
for x,name,r in [(80,'CURRENT',None),(240,'CONSERVATIVE',byid['Player_Square_Conservative']),(400,'ALTERNATIVE',byid['Player_Square_Alternative'])]:
 text(im,(x-45,87),name,f=S);player(im,(x,127),r);player(im,(x,187),r,.75)
text(im,(6,142),'Expedition: 7.2px canvas',f=S);text(im,(6,211),'Tutorial cursed: 12px canvas',f=S)
save(im,'Player_Comparison_Native_480x270.png')
# Standalone source-pixel inspection does not masquerade as native gameplay scale.
im=Image.new('RGBA',(600,210),'#101923')
for x,name,r in [(100,'CURRENT',None),(300,'CONSERVATIVE',byid['Player_Square_Conservative']),(500,'ALTERNATIVE',byid['Player_Square_Alternative'])]:
 text(im,(x-62,10),name,f=L);player(im,(x,110),r,8)
text(im,(10,187),'SOURCE PIXELS x8 | concepts only | square silhouettes unchanged',f=S);save(im,'Player_Inspection.png')
# Curse comparison uses the current C# particle motion, rounded to native pixels.
# Neutral traces are shown separately: the runtime suppresses them while cursed.
def smooth(a,b,t):t=min(1,max(0,t));return a+(b-a)*t*t*(3-2*t)
def particles(t,c,fragment=False):
 im=Image.new('RGBA',(480,270));d=ImageDraw.Draw(im);rad=max(8,math.sqrt(3.6**2+3.6**2)+4)
 for i in range(5):
  period=1.6+i*.13;age=(t/period+i*.21)%1
  energy=age/.18 if age<.18 else 1+(.65-1)*(age-.18)/.54 if age<.72 else .65*(1-(age-.72)/.28)
  growth=smooth(.6,1,age/.25) if age<.25 else smooth(1,.15,(age-.25)/.75)
  angle=i*1.31+.37+math.sin(t*.65+i)*.13;drift=rad+(i%2)*2+age*3
  size=max(1,min(3,round(3*growth)));x=round(c[0]+math.cos(angle)*drift);y=round(c[1]-math.sin(angle)*drift);col=(184,71,255,round(255*.78*energy))
  x-=size//2;y-=size//2;d.rectangle((x,y,x+size-1,y+size-1),fill=col)
  if fragment and size==3:d.point((x+2,y),fill=(0,0,0,0))
 return im
shot=openim(ROOT/'Assets/Art/ApprovedIntegration/PlayerReadability/Shot_Player_MachineGun_Flying.png').crop((0,0,16,16))
trace=openim(ROOT/'Assets/Art/ApprovedIntegration/PlayerReadability/VFX_Player_RectTraceStates_Neutral_Idle.png').crop((0,0,32,32));trace.putalpha(trace.getchannel('A').point(lambda x:round(x*.32)))
pickups=list((ROOT/'Assets/Art/ApprovedIntegration').rglob('*Credit*.png'))
enemy=list((ROOT/'Assets/Space Kit').rglob('*bullet*.png'))
enemyref=next(o for o in contextrefs if o['asset'].endswith('PF_Bullet_Enemy_Basic.prefab'))['renderers'][0]
pickupref=next(r for o in contextrefs if o['asset'].endswith('RewardPickup.prefab') for r in o['renderers'] if 'Pickup_Credit' in r['sprite'])
raiderref=next(o for o in contextrefs if o['asset'].endswith('PF_Enemy_DefenderBasic.prefab'))['renderers'][0]
def contextasset(im,r,c,rotation=0):
 sp=openim(ROOT/r['extracted_reference']);sp=sp.resize((round(r['native_canvas'][0]),round(r['native_canvas'][1])),Image.Resampling.NEAREST)
 if rotation:sp=sp.rotate(rotation,Image.Resampling.NEAREST,expand=True)
 paste(im,sp,c)
def curseframe(t):
 im=context('CURSE / current squares vs PROPOSED fragment')
 for x,title,kind in [(80,'NEUTRAL TRACE',None),(240,'CURRENT CURSE',False),(400,'FRAGMENT PROPOSAL',True)]:
  text(im,(x-44,85),title,f=S)
  if kind is None:
   paste(im,reference(byid['Tutorial_Craft_Normal']),(x,139),.45);paste(im,trace,(x,139))
  else:player(im,(x,139))
  if kind is None:pass
  else:im.alpha_composite(particles(t,(x,139),kind))
  for dy in [18,34,50]:paste(im,shot,(x,139-dy))
  contextasset(im,enemyref,(x+23,116),180);contextasset(im,enemyref,(x-26,158),180);contextasset(im,pickupref,(x+26,190))
 text(im,(10,220),'Same five slots, periods and size envelope. No outline.',f=S)
 text(im,(10,234),'Neutral traces yield to Curse; Tick = real level change.',f=S)
 return im
frames=[curseframe(i*.04) for i in range(80)];save(frames[25],'Curse_Comparison_Native_480x270.png')
frames[0].convert('RGB').save(OUT/'Previews/Curse_Motion_480x270.gif',save_all=True,append_images=[f.convert('RGB') for f in frames[1:]],duration=40,loop=0,optimize=False)
# Mixed world comparison uses saved prefab sizes, not a proposed gameplay layout.
im=context('MIXED WORLD / scale and material study')
npcbody(im,byid['NPC_Technician'],(97,142));text(im,(70,175),'NPC craft',f=S)
paste(im,openim(byid['Supply_01']['export']),(179,112),.5)
paste(im,openim(byid['Wreck_03']['export']),(291,171),.32)
paste(im,openim(byid['Hull_01']['export']),(385,126),.64)
contextasset(im,raiderref,(285,98));text(im,(262,76),'Raider',f=S)
player(im,(208,182));contextasset(im,pickupref,(240,217))
for c in [(238,122),(233,153)]:contextasset(im,enemyref,c,180)
for c in [(209,143),(209,118)]:paste(im,shot,c)
text(im,(10,235),'Positions are review fixtures; no gameplay placement proposed.',f=S)
save(im,'World_Readability_Native_480x270.png')
# Pixel-coordinate anchor diagrams: annotation only, never exported into runtime art.
anchorrows=json.loads((OUT/'Evidence/anchors-and-owners.json').read_text(encoding='utf8'))
im=Image.new('RGBA',(1000,560),'#101923')
for i,r in enumerate([byid['Tutorial_Craft_Normal']]+roles):
 x=i*200;text(im,(x+5,9),r['id'],f=S);sp=openim(r['export']);factor=2;origin=(x+36,60)
 im.alpha_composite(sp.resize((sp.width*factor,sp.height*factor),Image.Resampling.NEAREST),origin)
 row=next(v for v in anchorrows if v['asset']==r['production']['asset']);d=ImageDraw.Draw(im)
 for ac in row['anchors']:
  leaf=ac['path'].split('/')[-1]
  if leaf in ['ExhaustPoints','InteractionEffect','PromptAnchor']:continue
  px,py=ac['sourcePixelAtRest'];cx=origin[0]+px*factor;cy=origin[1]+py*factor
  col='#69B3BC' if 'Exhaust' in leaf else '#C59D69';d.line((cx-3,cy,cx+3,cy),fill=col);d.line((cx,cy-3,cx,cy+3),fill=col)
 text(im,(x+5,215),'SOURCE PIXELS x2',f=S);text(im,(x+5,233),'Center pivot (0.5,0.5)',f=S)
 for j,ac in enumerate(ac for ac in row['anchors'] if ac['path'].split('/')[-1] not in ['ExhaustPoints','InteractionEffect','PromptAnchor']):
  leaf=ac['path'].split('/')[-1].replace('MachineGun_','MG_');text(im,(x+5,259+j*31),leaf,f=S);text(im,(x+5,270+j*31),str([round(v,2) for v in ac['sourcePixelAtRest']]),f=S)
text(im,(8,493),'Anchor crosses are annotations only. Coordinates: image top-left; +Y flight = image up.',f=S)
text(im,(8,511),'NPC root trigger radius 0.5 world units; no collider changes. PromptAnchor objects have no bound',f=S)
text(im,(8,525),'InteractionPromptAnchor component: current UI uses renderer/collider bounds fallback.',f=S)
save(im,'Anchor_Inspection.png')
(OUT/'preview-provenance.json').write_text(json.dumps({'background':rel(background),'backgroundRole':'Existing saved native capture framing; copied and composited offline, never a new Play Mode capture','nativeSize':[480,270],'cameraOrthographicSize':4.21875,'pixelsPerWorldUnit':32,'method':'Point-sampled current canvas *32/PPU* saved ancestor scales; fractional footprints round to nearest for offline raster previews. Unity pixel phase/rotation require Play review.','curseMotion':'80 x40ms =3.2s offline loop-stage sample; not an exported sprite animation. Different particle periods need not loop at GIF seam.'},indent=2),encoding='utf8')
