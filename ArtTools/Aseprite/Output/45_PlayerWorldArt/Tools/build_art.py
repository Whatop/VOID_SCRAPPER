"""Create additive layered pixel artwork, retaining production alpha silhouettes.
Layers are material-separated for direct editing in Aseprite. Does not touch Assets.
"""
from audit import *
from PIL import ImageDraw,ImageFilter,ImageChops
from collections import Counter
P={'ink':'101923','deep':'202D38','shade':'354650','steel':'566873','mid':'7F939B','light':'B8C5C5','white':'DFE7DC','rust':'6A4939','bronze':'A7754D','sand':'C59D69','teal':'306570','cyan':'69B3BC','violet':'9650C1','pale':'CF77EB'}
C={k:tuple(bytes.fromhex(v))+(255,) for k,v in P.items()}
a=json.loads((OUT/'production-audit.json').read_text(encoding='utf8'))
assets=[]
def newlayer(size):return Image.new('RGBA',size)
def material(ref,grid=1,kind='neutral'):
 mask=ref.getchannel('A').point(lambda v:255 if v else 0)
 base=newlayer(ref.size);px=base.load();orig=ref.load();m=mask.load()
 for y in range(ref.height):
  for x in range(ref.width):
   if not m[x,y]:continue
   # Fixed silhouette; clustered interior avoids one-pixel high-frequency texture.
   edge=any(not(0<=xx<ref.width and 0<=yy<ref.height) or not m[xx,yy] for xx,yy in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)])
   if edge:px[x,y]=C['ink'];continue
   vals=[orig[xx,yy] for yy in range(y//grid*grid,min(ref.height,y//grid*grid+grid)) for xx in range(x//grid*grid,min(ref.width,x//grid*grid+grid)) if m[xx,yy]]
   v=tuple(sum(p[i] for p in vals)/len(vals) for i in range(3));lum=.2126*v[0]+.7152*v[1]+.0722*v[2]
   key='deep' if lum<55 else 'shade' if lum<100 else 'steel' if lum<143 else 'mid' if lum<188 else 'light'
   if v[0]>v[2]*1.35 and v[0]>v[1]*1.13 and lum>62:key='rust' if lum<120 else 'bronze' if lum<182 else 'sand'
   if kind=='market':key={'light':'mid','mid':'steel'}.get(key,key)
   px[x,y]=C[key]
 return base,mask
def drawset(size):
 im=newlayer(size);d=ImageDraw.Draw(im)
 def rect(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),fill=C[c])
 def poly(points,c):d.polygon(points,fill=C[c])
 def line(points,c,width=1):d.line(points,fill=C[c],width=width)
 return im,rect,poly,line
def clip(im,mask):im.putalpha(ImageChops.multiply(im.getchannel('A'),mask));return im
def output(stem,ref,layers,group,record,notes):
 d=OUT/'Evidence/LayerPixels'/stem;d.mkdir(parents=True,exist_ok=True)
 paths=[];flat=newlayer(ref.size)
 for idx,(name,im) in enumerate(layers):
  p=d/(str(idx)+'_'+name.replace(' ','_')+'.png');im.save(p);paths.append({'name':name,'path':p.as_posix()});flat.alpha_composite(im)
 assert flat.getchannel('A').tobytes()==ref.getchannel('A').point(lambda v:255 if v else 0).tobytes(),stem+' silhouette changed'
 source=OUT/group/'Sources'/(stem+'.aseprite');export=OUT/group/'Exports'/(stem+'.png')
 if source.exists() or export.exists():raise RuntimeError('Refusing to overwrite authored output '+stem)
 assets.append({'id':stem,'status':'authorized production replacement' if group=='Production' else 'unapproved comparison concept','source':source.as_posix(),'export':export.as_posix(),'dimensions':list(ref.size),'layers':paths,'frameCount':1,'animation':False,'tags':[],'ppu':record.get('ppu',32),'pivot':record.get('pivot',{'x':.5,'y':.5}),'sourceForward':'+Y / image top' if not stem.startswith(('Supply','Wreck','Hull')) else 'preserve authored orientation; no new facing rule','production':record,'alphaBounds':flat.getbbox(),'notes':notes})
 return flat
def record(o,r):return {'asset':o['asset'],'rendererFileID':r['fileID'],'rendererPath':r['path'],'oldTexture':r['sprite'],'oldGUID':r['sprite_guid'],'oldSpriteFileID':r['sprite_fileID'],'oldRect':r['rect'],'ppu':r['ppu'],'pivot':r['pivot'],'worldScale':r['world_scale'],'nativeCanvas':r['native_canvas'],'nativeSolid':r['native_solid_size'],'reference':r['extracted_reference']}
# Tutorial normal ship: one existing pose; keep wing/muzzle and engine apertures.
o=next(o for o in a if o['asset'].endswith('/Tutorial.unity'));r=next(r for r in o['renderers'] if r['path'].endswith('/Body_StaticSprite'));refim=Image.open(ROOT/r['extracted_reference']).convert('RGBA')
base,mask=material(refim)
panel,rect,poly,line=drawset(refim.size)
poly([(12,10),(19,10),(23,19),(20,24),(11,24),(8,19)],'light');rect(14,15,4,10,'steel');rect(15,21,2,7,'bronze')
poly([(2,16),(10,16),(12,20),(5,20),(2,19)],'mid');poly([(21,16),(29,16),(29,19),(24,20),(20,20)],'mid')
rect(6,13,3,2,'bronze');rect(23,13,3,2,'bronze');rect(8,24,3,4,'deep');rect(21,24,3,4,'deep')
detail,rect,poly,line=drawset(refim.size)
rect(14,6,4,5,'ink');rect(14,7,4,3,'teal');rect(15,7,2,2,'cyan');rect(14,12,4,2,'deep');rect(13,18,1,3,'shade');rect(18,18,1,3,'shade');rect(6,16,3,1,'light');rect(23,16,3,1,'light')
output('Tutorial_Craft_Normal',refim,[('Hull silhouette',base),('Civilian panels',clip(panel,mask)),('Cockpit and existing fittings',clip(detail,mask))],'Production',record(o,r),'Tutorial-only normalMachineGunSprite plus initial body sprite. Do not replace the shared ShipDefinition or cursedBaseSprite. Runtime tint, recoil and break-up remain owned by existing components.')
# Harvest: all eleven currently bound object variants, keeping every opaque outline pixel.
for o in a:
 if '/Object/' not in o['asset']:continue
 r=o['renderers'][0];refim=Image.open(ROOT/r['extracted_reference']).convert('RGBA');p=Path(o['asset']).stem
 family='Supply' if 'Supply' in p else 'Wreck' if 'HighValue' in p else 'Hull'
 idx=int(p.rsplit(' ',1)[1])+1 if p[-1].isdigit() else 1
 if family!='Supply':idx=int(p.rsplit(' ',1)[1])+1 if ' ' in p else 1
 stem=f'{family}_{idx:02d}'
 base,mask=material(refim,3 if family=='Wreck' else 2)
 pan,rect,poly,line=drawset(refim.size);det,dr,dp,dl=drawset(refim.size)
 if family=='Supply':
  rect(17,6,30,19,'steel');rect(19,7,26,16,'light');rect(20,8,24,2,'white');rect(19,22,26,2,'mid')
  rect(14,7,3,18,'shade');rect(47,7,3,18,'shade')
  if idx==1:
   rect(19,7,3,17,'bronze');rect(42,7,3,17,'bronze');dr(28,15,8,3,'shade');dr(30,15,4,1,'mid')
  elif idx==2:
   rect(20,7,24,14,'mid');rect(22,9,20,10,'light');dr(29,22,6,3,'deep');dr(30,22,4,1,'steel')
  else:
   rect(28,7,8,17,'shade');dr(28,11,8,8,'deep');dr(30,13,4,4,'mid');dr(31,14,2,2,'shade');dr(20,10,3,3,'bronze');dr(41,18,3,3,'bronze')
 elif family=='Wreck':
  # Heavy broken plate over a dark exposed chassis. No pickup gems or reward emblems.
  shapes=[[(7,11),(30,7),(30,15),(21,21),(7,20)],[(9,9),(25,5),(45,23),(29,35),(8,16)],[(6,24),(34,5),(52,14),(33,34),(10,40)],[(9,14),(37,6),(46,17),(27,32),(11,24)]]
  poly(shapes[idx-1],'mid');line(shapes[idx-1][:2],'light',2)
  if idx==1:rect(13,32,18,15,'deep');rect(16,34,12,9,'steel');line([(18,34),(25,41)],'shade',2);rect(40,27,9,17,'shade');dr(42,30,4,9,'mid')
  elif idx==2:poly([(32,34),(44,31),(51,38),(48,53),(36,54),(32,48)],'rust');dr(37,37,9,3,'bronze');dr(39,41,3,11,'sand')
  elif idx==3:poly([(33,32),(48,26),(54,39),(40,52),(31,45)],'deep');dr(39,34,8,10,'steel');dr(41,36,4,2,'mid');dr(41,41,4,2,'shade')
  else:rect(31,28,20,19,'shade');rect(34,30,14,12,'steel');dr(34,30,3,12,'mid');dr(38,43,10,3,'deep')
  dl([(21,17),(24,22),(20,26)],'deep',2)
 else:
  # Keep torn contours/cables and separated structural masses; broad plates reduce shimmer.
  shapes=[[(13,42),(37,39),(50,51),(40,66),(18,64)],[(16,40),(41,37),(50,48),(40,59),(19,56)],[(13,42),(29,40),(40,51),(31,64),(17,62)],[(22,37),(40,35),(47,50),(42,70),(23,69)]]
  poly(shapes[idx-1],'mid');line(shapes[idx-1][:2],'light',2)
  if idx in (1,2):
   rect(81,47,22,9,'shade');rect(83,49,18,5,'bronze');rect(83,63,22,12,'deep');dr(85,64,18,2,'steel');dr(86,70,15,2,'steel')
  elif idx==3:
   rect(81,46,22,23,'shade');rect(85,49,16,5,'mid');rect(85,57,16,9,'deep');dr(88,59,10,2,'steel')
  else:
   rect(69,47,15,28,'deep');dr(72,50,10,3,'steel');dr(72,58,10,3,'steel');dr(72,67,10,3,'steel')
  dl([(43,54),(54,60),(63,58),(73,61)],'rust',2);dl([(42,62),(53,69),(68,68),(77,65)],'bronze',1)
  dl([(29,46),(34,52),(31,58)],'shade',2)
 output(stem,refim,[('Original contour and clustered material',base),('Broad intact and exposed masses',clip(pan,mask)),('Seams and fittings',clip(det,mask))],'Production',record(o,r),'Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.')
# NPC bodies: all four roles; visual service cues are fixed equipment, not availability states.
roles=['Technician','Converter','BlackMarket','RescueContact']
for o in a:
 if '/NPC/' not in o['asset']:continue
 role='Technician' if o['asset'].endswith('FieldNPC_Base.prefab') else Path(o['asset']).stem[4:]
 r=next(r for r in o['renderers'] if r['path'].endswith('/NPCSprite'));refim=Image.open(ROOT/r['extracted_reference']).convert('RGBA');base,mask=material(refim,2,'market' if role=='BlackMarket' else 'neutral')
 pan,rect,poly,line=drawset(refim.size);det,dr,dp,dl=drawset(refim.size)
 if role=='Technician':
  poly([(26,5),(37,5),(41,16),(39,45),(33,52),(25,48),(23,18)],'light')
  rect(22,10,3,25,'bronze');rect(39,10,3,25,'bronze');rect(27,11,9,18,'deep');rect(28,13,7,12,'teal');dr(29,13,5,3,'cyan')
  for x in [8,45]:
   rect(x,35,11,12,'shade');rect(x+1,37,9,8,'mid');dr(x+3,39,5,2,'deep');dr(x+3,43,5,2,'deep')
  rect(28,36,7,13,'shade');dr(29,37,5,2,'mid');dr(29,43,5,2,'mid')
  # Preserve the existing two open manipulators rather than adding weapons.
  line([(3,20),(3,24),(9,28),(14,24),(14,20)],'mid',2);line([(48,20),(48,24),(54,28),(59,24),(59,20)],'mid',2)
 elif role=='Converter':
  poly([(23,8),(41,8),(55,24),(55,39),(41,53),(23,53),(9,39),(9,24)],'mid');poly([(25,12),(39,12),(50,25),(50,37),(39,48),(25,48),(14,37),(14,25)],'shade')
  poly([(26,18),(38,18),(45,25),(45,37),(38,44),(26,44),(19,37),(19,25)],'light');poly([(27,22),(37,22),(41,26),(41,36),(37,40),(27,40),(23,36),(23,26)],'deep')
  rect(28,27,8,9,'steel');dr(28,27,8,2,'mid');dr(31,30,2,4,'deep')
  rect(23,10,17,3,'bronze');rect(23,49,17,3,'bronze')
  for x in [7,51]:rect(x,27,6,11,'deep');dr(x+2,28,2,4,'cyan')
 elif role=='BlackMarket':
  poly([(28,7),(36,7),(43,18),(42,43),(35,53),(27,53),(21,41),(21,18)],'steel');poly([(29,13),(35,13),(39,20),(39,32),(25,32),(25,20)],'deep')
  rect(27,17,10,3,'teal');dr(28,17,8,1,'mid')
  for x in [18,39]:
   rect(x,32,7,15,'shade');rect(x+1,33,5,5,'bronze');rect(x+1,40,5,5,'mid');dr(x+2,35,3,1,'sand');dr(x+2,42,3,1,'steel')
  rect(28,38,8,13,'deep');dr(30,40,4,2,'steel');dr(30,46,4,2,'steel');dr(28,8,8,1,'mid')
 else:
  rect(27,7,12,22,'light');rect(28,8,10,5,'deep');dr(29,9,8,2,'teal');rect(29,17,8,8,'bronze');dr(30,18,6,2,'sand')
  # Existing narrow communications mast and paired lower instrument pods.
  rect(30,30,6,12,'shade');dr(32,31,2,9,'mid')
  for x in [16,39]:
   rect(x,31,9,10,'light');rect(x+2,33,5,6,'deep');dr(x+3,34,3,2,'mid');rect(x,46,9,12,'light');rect(x+2,48,5,7,'bronze');dr(x+3,49,2,5,'sand')
  rect(28,46,10,9,'shade');dr(29,48,8,2,'mid');dr(44,12,3,7,'mid');dr(45,13,1,5,'deep')
 output('NPC_'+role,refim,[('Hull silhouette and chassis',base),('Role equipment and broad panels',clip(pan,mask)),('Cockpit and fixed fittings',clip(det,mask))],'Production',record(o,r),'One persistent body for WaitingForRescue, RescueCombat, Available, Exhausted and RewardPending. PromptAnchor, InteractionEffect, PLAT, thrusters and rescue/portal visuals remain separate. No baked availability markers.')
# Player square concepts at the existing 16x16 source size, never production-ready.
refim=Image.open(ROOT/'Assets/Art/ApprovedIntegration/Player/CurseBase.png').convert('RGBA')
for alt in [False,True]:
 base=newlayer(refim.size);base.paste(C['steel'],(0,0,16,16));pan,rect,poly,line=drawset(refim.size);det,dr,dp,dl=drawset(refim.size)
 rect(1,1,14,14,'light');rect(2,2,12,12,'white');rect(2,12,12,2,'mid')
 if not alt:dr(5,2,6,2,'shade');dr(6,2,4,1,'cyan');dr(2,3,1,9,'light');dr(13,3,1,9,'light')
 else:rect(3,4,10,7,'mid');rect(4,5,8,5,'light');dr(6,1,4,3,'deep');dr(7,1,2,2,'cyan');dr(6,6,4,3,'white');dr(5,12,6,1,'shade')
 rec={'oldTexture':'Assets/Art/ApprovedIntegration/Player/CurseBase.png','ppu':32,'pivot':{'x':.5,'y':.5},'nativeCanvasTutorial':[12,12],'nativeCanvasExpedition':[7.2,7.2]}
 output('Player_Square_'+('Alternative' if alt else 'Conservative'),refim,[('Square silhouette',base),('Body plane',pan),('Facing inset',det)],'Concepts',rec,'Unapproved comparison only; unchanged full square alpha mask. Compare at 7.2px Expedition and 12px Tutorial, not at 16px assumed native size. Weapon tint and effects remain runtime owned.')
# Static white fragment mask: receives the existing procedural violet tint/alpha.
# No new timing/trajectory; the top-right notch differentiates a fragment at 3px.
refim=newlayer((3,3));refim.paste((255,255,255,255),(0,0,3,3));refim.putpixel((2,0),(0,0,0,0))
base=newlayer((3,3));base.paste((255,255,255,255),(0,0,2,3));chip=newlayer((3,3));chip.paste((255,255,255,255),(2,1,3,3))
output('Curse_Fragment_Mask',refim,[('Fragment core',base),('Offset corner',chip)],'Concepts',{'ppu':32,'pivot':{'x':.5,'y':.5}},'Unapproved static mask for existing five procedural particles. White mask avoids double-purple tint. 1px and 2px footprints remain square; notch appears only at 3px. Material/texture sampling decision required. No animation tags or new timing.')
save('asset-map.json',assets);save('palette.json',P)
print('Prepared',len(assets),'layered art definitions. Aseprite build is next.')
