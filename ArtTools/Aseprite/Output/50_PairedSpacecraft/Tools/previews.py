"""Offline inspection compositor. Never modifies any production sprite or scene."""
from audit import *
import numpy as np,math
manifest=json.loads(read(OUT/'pair-manifest.json'));pairs=manifest['pairs'];geometry=json.loads(read(OUT/'anchor-collider-map.json'))
ENV=ROOT/'ArtTools/Aseprite/Output/47_CurseEnvironment';COMBAT=ROOT/'ArtTools/Aseprite/Output/49_PreCurseCombat'
cache={}
def tex(path):
 path=str(path)
 if path not in cache:cache[path]=Image.open(path).convert('RGBA')
 return cache[path]
def font(n):return ImageFont.truetype('C:/Windows/Fonts/arial.ttf',n)
def stamp(dst,im,center,size,angle=0,smooth=True):
 im=im.resize((max(1,round(size[0])),max(1,round(size[1]))),Image.Resampling.LANCZOS if smooth else Image.Resampling.NEAREST)
 if angle:im=im.rotate(angle,Image.Resampling.BICUBIC if smooth else Image.Resampling.NEAREST,expand=True)
 dst.alpha_composite(im,(round(center[0]-im.width/2),round(center[1]-im.height/2)))
def xy(pos,S=1):return((240+pos[0]*32)*S,(135-pos[1]*32)*S)
def body(im,id,pos,ang=0,style='Smooth',S=1,canvas=None):
 size=(19.2 if id=='EnemyBasic'else 24)if canvas is None else canvas
 stamp(im,tex(OUT/'Exports'/f'{id}_{style}.png'),xy(pos,S),(size*S,size*S),ang,style=='Smooth')
def tint(im,c):return Image.fromarray(np.clip(np.array(im).astype(float)*np.array(c),0,255).astype('uint8'))
def background(S=1,pixel=False):
 key=('bg',S,pixel)
 if key in cache:return cache[key].copy()
 W,H=480*S,270*S;im=Image.new('RGBA',(W,H),(3,7,13,255));wx=(np.arange(W)+.5)/(32*S)-7.5;wy=4.21875-(np.arange(H)+.5)/(32*S)
 for n in ['BG_FarSpace','BG_MidDistanceSpace','BG_NearDebris']:
  path=ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/(n+'.png')if pixel else ENV/'Exports'/(n+'_Smooth.png');a=np.array(tex(path));N=len(a);u=wx*32-.5;v=N-.5-wy*32;ix=np.floor(u).astype(int);iy=np.floor(v).astype(int)
  if pixel:res=a[np.round(v).astype(int)[:,None]%N,np.round(u).astype(int)[None,:]%N]
  else:
   fx=(u-ix)[None,:,None];fy=(v-iy)[:,None,None]
   res=(a[iy[:,None]%N,ix[None,:]%N]*(1-fx)+a[iy[:,None]%N,(ix[None,:]+1)%N]*fx)*(1-fy)+(a[(iy[:,None]+1)%N,ix[None,:]%N]*(1-fx)+a[(iy[:,None]+1)%N,(ix[None,:]+1)%N]*fx)*fy
  im.alpha_composite(tint(Image.fromarray(res.astype('uint8')),[.7,.9,1,1]))
 for p,pos,ang in [('MET_tutorial_small1',(-5.7,1.5),20),('MET_tutorial_small2',(5.8,-2.2),-35)]:
  rec=next(x for x in json.loads(read(ENV/'pair-manifest.json'))['pairs']if x['pairID']==p);path=ROOT/(rec['pixel']['retainedReference']if pixel else rec['nonPixel']['export']);s=rec['tutorialSpawn']['canvasPixelsAt480']*S;stamp(im,tex(path),xy(pos,S),(s,s),ang,not pixel)
 cache[key]=im.copy();return im
capture=ROOT/'Logs/CursePresentationIntegrationQA/Fixtures-2/Rendered/shotgun-smooth-native.png';raw=tex(capture);hud=Image.new('RGBA',(480,270))
for r in [(6,0,106,24),(134,11,347,56)]:hud.paste(raw.crop(r),r[:2])
def label(im,title,S=1,hudOn=True):
 if hudOn:im.alpha_composite(hud.resize(im.size,Image.Resampling.NEAREST))
 d=ImageDraw.Draw(im);d.rectangle((0,257*S,480*S,270*S),fill=(10,16,23));d.text((4*S,259*S),'OFFLINE ART MOCKUP / '+title,font=font(9*S),fill='#bdd0df');return im
def curse(im,pos,S=1,age=.55,scale=.75):
 # Snapshot of current CurseStatus.cs loop formula; no Unity particle emulation claimed.
 d=ImageDraw.Draw(im,'RGBA');radius=max(.25,math.sqrt(2)*(scale/2)+.125)
 for i in range(5):
  a=(age/(1.6+i*.13)+i*.21)%1;energy=a/.18 if a<.18 else 1+(a-.18)/.54*(.65-1)if a<.72 else .65*(1-(a-.72)/.28)
  t=a/.25 if a<.25 else(a-.25)/.75;t=max(0,min(1,t));s=t*t*(3-2*t);growth=.6+.4*s if a<.25 else 1-.85*s
  angle=i*1.31+.37+math.sin(age*.65+i)*.13;drift=radius+(i%2)*.0625+a*.09375
  x=round((pos[0]+math.cos(angle)*drift)*32)/32;y=round((pos[1]+math.sin(angle)*drift)*32)/32;p=xy((x,y),S);sz=max(1,min(3,round(3*growth)))*S
  d.rectangle((p[0]-sz/2,p[1]-sz/2,p[0]+sz/2-1,p[1]+sz/2-1),fill=(184,71,255,round(255*.78*energy)))
combatplans={p['id']:p for p in json.loads(read(COMBAT/'Sources/construction.json'))};oldrefs={r['key']:r for r in json.loads(read(COMBAT/'Evidence/images.json'))}
def projectile(im,id,pos,ang,style,S=1):
 p=combatplans[id];path=COMBAT/'Exports'/(id+'_Smooth'+('_f00'if len(p['frames'])>1 else'')+'.png')if style=='Smooth'else ROOT/oldrefs[p['frames'][0]['key']]['reference'];size=p['width']/(p['ppu']/8)*32*p['ownerScale'][0]*S;stamp(im,tex(path),xy(pos,S),(size,size),ang,style=='Smooth')
def context(id,style,S=1):
 im=background(S,style=='Pixel');pos=(-1.25,-.3);angle=-40;body(im,id,pos,angle,style,S);body(im,'EnemyBasic',(2.75,1.3),145,style,S);body(im,'EnemyBasic',(-3.7,1.8),-120,style,S)
 for j in range(3):projectile(im,'Projectile_'+id,(-.4+j*.6,.6+j*.7),angle,style,S)
 projectile(im,'Projectile_EnemyBasic',(1.9,.6),145,style,S)
 # Current commodity shapes are context only; no pickup or environment production changes.
 for n,p in [('Resource_Credits',(-3.7,-1.9)),('Resource_Scrap',(-3.1,-1.7)),('Resource_Alloy',(3.8,-1.5))]:
  obj=next(r for r in json.loads(read(ROOT/'ArtTools/Aseprite/Output/48_PreCurseObjects/pair-manifest.json'))['pairs']if r['role']==n)
  if style=='Smooth':img=tex(ROOT/obj['nonPixel']['export'])
  else:img=sprite(ROOT/obj['pixel']['retainedReference'],obj['pixel']['fileID'])[0]
  stamp(im,img,xy(p,S),[v*S for v in obj['nativeCanvasPixelsAt480']],smooth=style=='Smooth')
 if style=='Pixel':curse(im,pos,S)
 return label(im,id+' / '+style+' / same transforms',S)
for ident in ['MachineGun','Shotgun','Sniper']:
 for style in ['Smooth','Pixel']:
  im=context(ident,style);stem=ident+'_'+style;im.save(OUT/'Previews'/(stem+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/(stem+'_Native4x_1920x1080.png'));context(ident,style,4).save(OUT/'Previews'/(stem+'_DirectOutput_1920x1080.png'))
 # Instant alternating inspection, not proposed game transition duration.
 ims=[context(ident,s).convert('RGB')for s in ['Smooth','Pixel']];ims[0].save(OUT/'Previews'/(ident+'_Compare_Toggle.webp'),save_all=True,append_images=ims[1:],duration=[1200,1200],loop=0,lossless=True)

# 480x270 cardinal + diagonal grid. Native-size bodies, no zoom-out/player resizing.
for style in ['Smooth','Pixel']:
 im=background(pixel=style=='Pixel');d=ImageDraw.Draw(im);angs=[0,45,90,135,180,225,270,315]
 for row,id in enumerate(['MachineGun','Shotgun','Sniper','EnemyBasic']):
  y=48+row*57;d.text((4,y-30),id+' / '+style,font=font(9),fill='#c9d9e3')
  for col,a in enumerate(angs):
   pos=((28+col*60-240)/32,(135-y)/32);body(im,id,pos,a,style)
   if style=='Pixel'and row<3:curse(im,pos,age=.9)
   d.text((18+col*60,y+19),str(a),font=font(8),fill='#849ba9')
 label(im,'cardinal + diagonal / actual canvas sizes',hudOn=False);im.save(OUT/'Previews'/('Rotations_'+style+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/('Rotations_'+style+'_Inspection4x.png'))

# Same-axis comparison with all old and new references. Old square retained as evidence.
sheet=Image.new('RGBA',(1280,1160),'#121c25');d=ImageDraw.Draw(sheet);cols=[128,384,640,896,1152]
for x,n in zip(cols,['Current pixel','Previous smooth','NEW smooth','NEW pixel','Retired square / native']):d.text((x-110,18),n,font=font(16),fill='white')
for row,r in enumerate(pairs):
 y=155+row*280;id=r['identity'];old=sprite(ROOT/r['existingPixel']['path'],r['existingPixel']['fileID'])[0]
 for col,im in enumerate([old,tex(ROOT/r['priorSmoothReference']),tex(ROOT/r['styles']['Smooth']['export']),tex(ROOT/r['styles']['Pixel']['export'])]):stamp(sheet,im,(cols[col],y),(192,192),smooth=col in [1,2])
 d.text((12,y+115),id,font=font(16),fill='#c1dce5')
 if row<3:stamp(sheet,tex(ROOT/'Assets/Art/ApprovedIntegration/Player/CurseBase.png'),(1152,y-40),(72,72),smooth=False)
 for j,style in enumerate(['Smooth','Pixel']):
  size=19.2 if row==3 else 24;stamp(sheet,tex(OUT/'Exports'/f'{id}_{style}.png'),(1118+j*66,y+40),(size,size),smooth=style=='Smooth')
 d.text((1052,y+70),'Native: '+str(19.2 if row==3 else 24)+'px canvas',font=font(13),fill='#9bbbc9')
d.text((12,1138),'OFFLINE ART COMPARISON / source-scale inspection, native samples at right / no Unity integration',font=font(13),fill='#9bbbc9')
sheet.convert('RGB').save(OUT/'Previews/Current_vs_New.png')

# Functional registration sheets: measured colliders and anchors; never baked into exports.
for stage,g in [('Tutorial',geometry[0]),('Expedition',geometry[1]),('Enemy',geometry[2])]:
 names=['EnemyBasic']if stage=='Enemy'else['MachineGun','Shotgun','Sniper'];im=Image.new('RGBA',(480*len(names),570),'#121d26');d=ImageDraw.Draw(im)
 for col,id in enumerate(names):
  origin=(col*480+240,260);N=320;stamp(im,tex(OUT/'Exports'/f'{id}_Smooth.png'),origin,(N,N));sx,sy=g['bodyWorldScale'];bx,by=g['bodyWorldPositionAtSavedRest']
  def pt(x,y):return(origin[0]+x/sx*N,origin[1]-y/sy*N)
  for c in g['colliders']:
   ct=c['transform'];cx,cy=ct['worldPositionAtSavedRest'];csx,csy=ct['worldScale'];color='#f7bf55'if c['isTrigger']=='1'else'#fa6e7b';off=c['offset'];ox=cx-bx+off.get('x',0)*csx;oy=cy-by+off.get('y',0)*csy
   if c['radius']:
    rr=float(c['radius']);a=pt(ox-rr*csx,oy+rr*csy);b=pt(ox+rr*csx,oy-rr*csy);d.ellipse((*a,*b),outline=color,width=2)
   elif c['polygon']:
    pts=[pt(ox+x*csx,oy+y*csy)for x,y in c['polygon']];d.line(pts+[pts[0]],fill=color,width=2)
  for a in g['anchors']:
   x=origin[0]+(a['normalizedTopLeft'][0]-.5)*N;y=origin[1]+(a['normalizedTopLeft'][1]-.5)*N
   color='#65e5ef'if 'fire'in a['name'].lower()else'#b0ec78';d.line((x-6,y,x+6,y),fill=color,width=2);d.line((x,y-6,x,y+6),fill=color,width=2)
   d.text((x+7,y-8),a['name'].replace('MachineGun_','MG_'),font=font(10),fill=color)
  d.text((col*480+12,15),stage+' / '+id+' / existing geometry',font=font(18),fill='white')
  d.text((col*480+12,485),'Gold = trigger | red = solid collider',font=font(14),fill='#f7bf55');d.text((col*480+12,508),'Cyan = fire | green = exhaust | center pivot unchanged',font=font(13),fill='#b2cbd6');d.text((col*480+12,535),'OFFLINE REGISTRATION / NO GAMEPLAY CHANGES',font=font(13),fill='#c4d7e1')
 im.convert('RGB').save(OUT/'Previews'/('Anchors_Colliders_'+stage+'.png'))

im=Image.new('RGBA',(1200,720),'#131d27');d=ImageDraw.Draw(im)
for col,id in enumerate(['MachineGun','Shotgun','Sniper']):
 for row,style in enumerate(['Smooth','Pixel']):
  x=col*400+200;y=row*340+180;d.text((col*400+12,row*340+15),id+' / '+style+' / four existing slots',font=font(16),fill='white')
  for q,off in [('UpperLeft',(-1,-1)),('UpperRight',(1,-1)),('LowerLeft',(-1,1)),('LowerRight',(1,1))]:stamp(im,tex(OUT/'Exports'/f'{id}_{style}_Death_{q}.png'),(x+off[0]*12,y+off[1]*12),(256,256),smooth=style=='Smooth')
d.text((12,696),'OFFLINE EXPLODED INSPECTION / spacing is diagrammatic, no animation timing proposed',font=font(15),fill='#bcd1dc');im.convert('RGB').save(OUT/'Previews/Death_Quarters.png')
save('Previews/provenance.json',dict(kind='Offline art compositions; not Play Mode captures.',cameraOrthographicSize=4.21875,native=[480,270],pixelsPerWorldUnit=32,playerCanvas=24,enemyCanvas=19.2,actualOutputReference=[1920,1080],actualOutputEvidence='Logs/CursePresentationIntegrationQA/Fixtures-2/shotgun-smooth-output-1920-render-state.txt',liveWindowMeasured=False,hudCrop=rel(capture),toggleTiming='1.2 second review holds only; no runtime animation proposal',position=(-1.25,-.3),playerRotation=-40,enemyPoses=[[[2.75,1.3],145],[[-3.7,1.8],-120]],sameStyleSwitchTransforms=True,curse='Current five-particle formula sampled at .55s; offline approximation, not Unity renderer.',outputSampling='DirectOutput samples full-resolution sprites at output dimensions; Native4x enlarges native pixels. Neither changes camera or body world dimensions.'))
family=Image.new('RGBA',(1280,700),'#17202a');d=ImageDraw.Draw(family)
for i,id in enumerate(['MachineGun','Shotgun','Sniper','EnemyBasic']):
 for j,s in enumerate(['Smooth','Pixel']):
  stamp(family,tex(OUT/'Exports'/f'{id}_{s}.png'),(i*320+160,168+j*330),(256,256),smooth=s=='Smooth');d.text((i*320+15,10+j*330),id+' / '+s,font=font(18),fill='white')
d.text((15,680),'OFFLINE ART INSPECTION / pixel masters at exact 8x / smooth masters at half-size',font=font(13),fill='#a4becf');family.convert('RGB').save(OUT/'Previews/Family_Inspection.png')
print('Native, output-size, rotation, comparison, collider/anchor and death review sheets saved.')
