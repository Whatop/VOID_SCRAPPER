"""Offline timing samples. No Unity execution, physics, target prediction or acceptance."""
from audit import *
import numpy as np,math,random,shutil
P=json.loads(read(OUT/'Sources/construction.json'));plans={p['id']:p for p in P}
images={r['key']:r for r in json.loads(read(OUT/'Evidence/images.json'))}
OBJ=ROOT/'ArtTools/Aseprite/Output/48_PreCurseObjects';ENV=ROOT/'ArtTools/Aseprite/Output/47_CurseEnvironment'
obj={p['role']:p for p in json.loads(read(OBJ/'pair-manifest.json'))['pairs']}
cache={}
def tex(path):
 path=str(path)
 if path not in cache:cache[path]=Image.open(path).convert('RGBA')
 return cache[path]
def tint(im,color):return Image.fromarray(np.clip(np.array(im).astype(float)*np.array(color),0,255).astype('uint8'))
def stamp(dst,im,xy,size,pivot=(.5,.5),angle=0,smooth=True,alpha=1):
 im=im.resize(tuple(max(1,round(v))for v in size),Image.Resampling.LANCZOS if smooth else Image.Resampling.NEAREST)
 if alpha!=1:im=tint(im,[1,1,1,alpha])
 dx=(pivot[0]-.5)*im.width;dy=(.5-pivot[1])*im.height;a=math.radians(angle)
 px=dx*math.cos(a)+dy*math.sin(a);py=-dx*math.sin(a)+dy*math.cos(a)
 if angle:im=im.rotate(angle,Image.Resampling.BICUBIC if smooth else Image.Resampling.NEAREST,expand=True)
 dst.alpha_composite(im,(round(xy[0]-im.width/2-px),round(xy[1]-im.height/2-py)))
def xy(pos,S=1):return((240+pos[0]*32)*S,(135-pos[1]*32)*S)
def asset(dst,ident,pos,angle=0,age=0,S=1,smooth=True,alpha=1,scale=None):
 p=plans[ident]
 if len(p['frames'])>1:
  if age<0:return
  if p['loop']:age%=p['stop']
  elif age>=p['lifetime']:return
  i=max(i for i,t in enumerate(p['times'])if t<=age)
 else:i=0
 f=p['frames'][i]
 path=OUT/'Exports'/(ident+'_Smooth'+(''if len(p['frames'])==1 else'_f%02d'%i)+'.png')if smooth else ROOT/images[f['key']]['reference']
 sc=scale or p['ownerScale'];size=[p['width']/(p['ppu']/8)*32*sc[0]*S,p['height']/(p['ppu']/8)*32*sc[1]*S]
 if ident.startswith('Muzzle_')and p['lifetime']:
  t=max(0,min(1,(age/p['lifetime']-.2)/.8));alpha*=1-t*t*(3-2*t)
 stamp(dst,tex(path),xy(pos,S),size,p['pivot'],angle,smooth,alpha)
def object_sprite(dst,ident,pos,angle=0,S=1,smooth=True,curse=False):
 p=obj[ident]
 if curse and ident.startswith('Craft_'):im=tex(ROOT/p['postCursePixelReference']['path']);size=[12,12]
 else:
  if smooth:im=tex(ROOT/p['nonPixel']['export'])
  else:
   key=('objectPixel',ident)
   if key not in cache:cache[key]=sprite(ROOT/p['pixel']['retainedReference'],p['pixel']['fileID'])[0]
   im=cache[key]
  size=p['nativeCanvasPixelsAt480']
 stamp(dst,tint(im,p['runtimeTintRest']),xy(pos,S),[v*S for v in size],(.5,.5),angle,smooth and not curse)
def background(smooth=True,S=1,context=True):
 key=('BG',smooth,S,context)
 if key in cache:return cache[key].copy()
 W,H=480*S,270*S;im=Image.new('RGBA',(W,H));wx=(np.arange(W)+.5)/(32*S)-7.5;wy=4.21875-(np.arange(H)+.5)/(32*S)
 for n in ['BG_FarSpace','BG_MidDistanceSpace','BG_NearDebris']:
  path=ENV/'Exports'/(n+'_Smooth.png')if smooth else ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/(n+'.png');a=np.array(tex(path));N=len(a);u=wx*32-.5;v=N-.5-wy*32;ix=np.floor(u).astype(int);iy=np.floor(v).astype(int)
  if smooth:
   fx=(u-ix)[None,:,None];fy=(v-iy)[:,None,None]
   res=(a[iy[:,None]%N,ix[None,:]%N]*(1-fx)+a[iy[:,None]%N,(ix[None,:]+1)%N]*fx)*(1-fy)+(a[(iy[:,None]+1)%N,ix[None,:]%N]*(1-fx)+a[(iy[:,None]+1)%N,(ix[None,:]+1)%N]*fx)*fy
  else:res=a[np.round(v).astype(int)[:,None]%N,np.round(u).astype(int)[None,:]%N]
  im.alpha_composite(tint(Image.fromarray(res.astype('uint8')),[.7,.9,1,1]))
 # Reused environment references, staged positions for a combined readability check.
 ep=json.loads(read(ENV/'pair-manifest.json'))['pairs']
 for ident,pos,ang in [('MET_tutorial_small1',(-5.8,1.2),30),('MET_tutorial_small2',(5.5,-1.9),-25)]:
  p=next(p for p in ep if p['pairID']==ident);path=ROOT/(p['nonPixel']['export']if smooth else p['pixel']['retainedReference']);im0=tex(path)
  # Preserve measured native footprint; this texture's PPU mapping is from pack 47.
  size=[p['tutorialSpawn']['canvasPixelsAt480']*S]*2
  stamp(im,im0,xy(pos,S),size,angle=ang,smooth=smooth)
 if context:
  object_sprite(im,'Harvest_Supply01',(-4.7,-2.55),S=S,smooth=smooth)
  object_sprite(im,'Harvest_Wreck03',(4.4,2.6),S=S,smooth=smooth)
 cache[key]=im.copy();return im
capture=ROOT/'Logs/CursePresentationIntegrationQA/Fixtures-2/Rendered/shotgun-smooth-native.png'
raw=tex(capture);hud=Image.new('RGBA',(480,270))
for rect in[(6,0,106,24),(134,11,347,56)]:hud.paste(raw.crop(rect),rect[:2])
def finish(im,title,S=1):
 im.alpha_composite(hud.resize(im.size,Image.Resampling.NEAREST));d=ImageDraw.Draw(im);d.rectangle((0,257*S,480*S,270*S),fill=(9,14,21,255));f=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',9*S)
 d.text((4*S,259*S),'OFFLINE MOCKUP / '+title,font=f,fill=(182,203,215));return im
def rotate(v,a):
 a=math.radians(a);return(v[0]*math.cos(a)-v[1]*math.sin(a),v[0]*math.sin(a)+v[1]*math.cos(a))
def plus(a,b):return(a[0]+b[0],a[1]+b[1])
def mul(a,b):return(a[0]*b,a[1]*b)
rng=random.Random(4901);sg=[]
for i in range(6):
 v=(i/5)*2-1;sg.append((math.copysign(abs(v)**1.55,v)*20+rng.uniform(-1.25,1.25),12*rng.uniform(.96,1.04),8*rng.uniform(.97,1.03)))
mg=[rng.uniform(-3,3)for i in range(21)]
def combat(weapon,t,S=1,smooth=True,curse=False):
 im=background(smooth,S);pos=(-2.8,-.45);angle=12;direction=rotate((1,0),angle);rot=angle-90
 enemy=(2.75,1.15);erot=205-90
 object_sprite(im,'Craft_'+weapon,pos,rot,S,smooth,curse)
 asset(im,'Enemy_Basic',enemy,erot,S=S,smooth=smooth)
 # Attach to saved owner points (.6 player root); art has no authority over attachment.
 def muzzlepoint(side=0):
  local=(0,.542)
  if weapon=='MachineGun':local=(-.358,.324)if side%2==0 else(.362,.330)
  return plus(pos,rotate(mul(local,.6),rot))
 if weapon=='Sniper'and t<1.2:
  p=xy(muzzlepoint(),S);e=xy(plus(muzzlepoint(),mul(direction,16)),S);r=min(t/1.2,1);d=ImageDraw.Draw(im,'RGBA');color=tuple(round((a+(b-a)*r)*255)for a,b in zip([.2,.85,1,.25],[1,.9,.2,.95]));d.line([p,e],fill=color,width=max(1,round((.025+.06*r)*32*S)))
 shots=[.15+i*.1 for i in range(18)]if weapon=='MachineGun'else[.15,1.,1.85]if weapon=='Shotgun'else[1.2]
 for n,start in enumerate(shots):
  age=t-start
  if age<0:continue
  origin=muzzlepoint(n);asset(im,'Muzzle_'+weapon,origin,rot,age,S,smooth)
  pellets=[(mg[n],14,9)]if weapon=='MachineGun'else sg if weapon=='Shotgun'else[(0,22,16)]
  for k,(off,speed,ran)in enumerate(pellets):
   dr=rotate(direction,off);dist=speed*age
   # Explicit display fixture: stop at a fixed 4.5-world-unit inspection plane.
   # This does not simulate collision, aim assist, damage, guaranteed hits or homing.
   hit=4.5/speed
   if age<hit and age<plans['Projectile_'+weapon]['lifetime']and dist<ran:asset(im,'Projectile_'+weapon,plus(origin,mul(dr,dist)),rot+off,age,S,smooth)
   elif age>=hit:asset(im,'Impact_'+weapon,plus(origin,mul(dr,4.5)),rot+off,age-hit,S,smooth)
 # Enemy attack samples use the current 1.2 s interval, one projectile, 8 units/s.
 enemyAngle=205;enemyDir=rotate((1,0),enemyAngle)
 for start in[.3,1.5]:
  age=t-start
  if age<0:continue
  origin=plus(enemy,mul(enemyDir,.45*.6));asset(im,'Muzzle_EnemyLight',origin,enemyAngle,age,S,smooth)
  if age<1.:asset(im,'Projectile_EnemyBasic',plus(origin,mul(enemyDir,8*age)),enemyAngle-90,age,S,smooth)
 if .8<=t<.98:asset(im,'Hit_Generic',plus(pos,(.25,.2)),age=t-.8,S=S,smooth=smooth)
 return finish(im,weapon+' / '+('pixel comparison'if not smooth else'smooth')+' / illustrative fire at %.2fs'%t,S)
def ring(im,pos,radius,alpha,S=1):
 p=xy(pos,S);r=radius*32*S;d=ImageDraw.Draw(im,'RGBA');d.ellipse((p[0]-r,p[1]-r,p[0]+r,p[1]+r),outline=(255,13,8,round(alpha*255)),width=max(1,round(.045*32*S)))
 for a in[0,120,240]:
  d.line([xy(plus(pos,mul(rotate((1,0),a-12),radius*1.2)),S),xy(plus(pos,mul(rotate((1,0),a),radius*.85)),S),xy(plus(pos,mul(rotate((1,0),a+12),radius*1.2)),S)],fill=(255,13,8,round(alpha*255)),width=max(1,round(.045*32*S)))
def arrival(t,S=1):
 im=background(True,S);object_sprite(im,'Craft_MachineGun',(-.5,-2),-20,S)
 for n,dest in enumerate([(-2.75,1.75),(2.75,-1.5)]):
  if t<.75:
   q=t/.75;e=1-(1-q)**2;r=.85*(1.75+(.65-1.75)*e);ring(im,dest,r,.9*(.55+.45*e)*(.65+math.sin(t*28)*.2),S)
  elif t<1.1:
   q=(t-.75)/.35;e=1-(1-q)**3;entry=(-8.7,3.5)if n==0 else(8.7,-2.8);pos=(entry[0]+(dest[0]-entry[0])*e,entry[1]+(dest[1]-entry[1])*e)
   for j in range(1,5):
    old=t-j*.055
    if old>=.75:
     qq=(old-.75)/.35;ee=1-(1-qq)**3;pp=(entry[0]+(dest[0]-entry[0])*ee,entry[1]+(dest[1]-entry[1])*ee);asset(im,'Enemy_Basic',pp,-90 if n==0 else 90,S=S,alpha=.35*(1-j*.055/.22))
   asset(im,'Enemy_Basic',pos,-90 if n==0 else 90,S=S)
  else:
   asset(im,'Enemy_Basic',dest,-90 if n==0 else 90,S=S)
   if t<1.32:
    q=(t-1.1)/.22;e=1-(1-q)**2;ring(im,dest,.85*.75*(.35+1.3*e),.9*(1-e),S)
 return finish(im,'arrival / measured .75 + .35 + .25s / staged entry path',S)
def dash(t,S=1):
 im=background(True,S);start=.3;age=t-start;travel=min(1,max(0,age/.12));pos=(-2+2.5*travel,-.8)
 for k in range(4):
  tt=k*.035
  if age>=tt and tt<.12:asset(im,'Dash_Normal',(-2+2.5*tt/.12,-.8),0,age-tt,S)
 if t<1.:object_sprite(im,'Craft_Shotgun',pos,-90,S)
 else:
  # Existing four panels: fixed illustrative trajectories within saved speed range,
  # no new ship-specific breakup or physics is implied.
  age=t-1
  for part,v in [('UpperLeft',(-1,1)),('UpperRight',(1,1)),('LowerLeft',(-1,-1)),('LowerRight',(1,-1))]:
   origin=plus(pos,mul(v,.15));asset(im,'DeathPanel_'+part,plus(origin,mul(v,age*2.5/math.sqrt(2))),age*180,S=S)
 return finish(im,'dash .12s / wake .18s / existing panel death fixture',S)

def save_motion(name,fn,duration=2.):
 ffmpeg=shutil.which('ffmpeg');assert ffmpeg
 video=OUT/'Previews'/(name+'_480x270.mp4');cmd=[ffmpeg,'-hide_banner','-loglevel','error','-y','-f','rawvideo','-pixel_format','rgb24','-video_size','480x270','-framerate','60','-i','pipe:0','-an','-c:v','libx264','-preset','fast','-crf','12','-pix_fmt','yuv420p',str(video)]
 proc=subprocess.Popen(cmd,stdin=subprocess.PIPE,stderr=subprocess.PIPE,creationflags=0x08000000);frames=[]
 for i in range(round(duration*60)):
  im=fn(i/60).convert('RGB');proc.stdin.write(im.tobytes());frames.append(im)
 proc.stdin.close();err=proc.stderr.read();code=proc.wait();assert code==0,err
 durations=[round((i+1)*1000/60)-round(i*1000/60)for i in range(len(frames))]
 frames[0].save(OUT/'Previews'/(name+'_480x270.webp'),save_all=True,append_images=frames[1:],duration=durations,loop=0,lossless=True)
 return dict(name=name,frameCount=len(frames),fps=60,seconds=len(frames)/60,mp4=rel(video),webp=rel(OUT/'Previews'/(name+'_480x270.webp')))

records=[]
for weapon,t in [('MachineGun',.49),('Shotgun',.49),('Sniper',1.35)]:
 for smooth,label in[(True,'Smooth'),(False,'PixelReference')]:
  im=combat(weapon,t,smooth=smooth);im.save(OUT/'Previews'/(weapon+'_'+label+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/(weapon+'_'+label+'_Inspection4x.png'))
 records.append(save_motion(weapon+'_Fire',lambda t,w=weapon:combat(w,t)))
for name,fn in [('Arrival',arrival),('Dash_Death',dash)]:
 records.append(save_motion(name,fn));fn(.55 if name=='Arrival'else.39).save(OUT/'Previews'/(name+'_480x270.png'))
# Cardinal/diagonal contact and exact-pivot check at native size.
im=background(context=False);d=ImageDraw.Draw(im)
for i,ang in enumerate([0,45,90,135,180,225,270,315]):
 pos=(-5.5+(i%4)*3.6,1.3-(i//4)*2.6);object_sprite(im,'Craft_MachineGun',pos,ang-90)
 point=plus(pos,rotate((-.358*.6,.324*.6),ang-90));asset(im,'Muzzle_MachineGun',point,ang-90,age=.02)
 asset(im,'Projectile_MachineGun',plus(point,mul(rotate((1,0),ang),.7)),ang-90,age=.02)
 d.text((xy(pos)[0]-12,xy(pos)[1]+42),str(ang)+' deg',fill=(150,181,201))
finish(im,'8 directions / saved +Y art and -90 degree correction').save(OUT/'Previews/Orientation_480x270.png');im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews/Orientation_Inspection4x.png')
direct=combat('Shotgun',.49,4);direct.save(OUT/'Previews/Sampling_Direct_1920x1080.png');low=combat('Shotgun',.49).resize((1920,1080),Image.Resampling.NEAREST);low.save(OUT/'Previews/Sampling_NativeUpscale_1920x1080.png')
save('Previews/motion-provenance.json',dict(label='All new scenes are OFFLINE MOCKUPS, not Play Mode or a physics simulation.',motion=records,camera=dict(worldCenter=[0,0],orthographicSize=4.21875,native=[480,270],nativePixelsPerWorldUnit=32),outputComparison=dict(configured=[1920,1080],liveWindow='Not measured. User window, quality and camera overrides require developer verification.',sampling='Direct high-resolution composition versus nearest 4x enlargement of 480x270. Neither claims the Unity filter pipeline.'),uiReference=rel(capture),uiSHA256=sha(capture),uiCrops=[[6,0,106,24],[134,11,347,56]],uiNotice='Saved Korean HUD/objective pixels retained as context; objective is an illustrative capture reference, not current live state.',scope='Smooth pack47 background/meteors and pack48 craft/harvest reused. Player is 24px canvas; Basic enemy 19.2px; never enlarged for native mockups.',fixtures=dict(machineGun=dict(interval=.1,first=.15,shots=18,speed=14,range=9,spread=6,homing='unacquired straight sample only'),shotgun=dict(interval=.85,pellets=sg,seed=4901,spread=40,centerWeightExponent=1.55),sniper=dict(stationaryCharge=1.2,speed=22,range=16),enemy=dict(interval=1.2,speed=8,range=8,instances=2,uniqueTypes=1),impactPlane='4.5 world units: explicit display fixture, not collision, damage or guaranteed hits.',arrival='Warning/travel/ready durations are production. Entry paths are staged; runtime camera-relative entry computation is not simulated.',dash='2.5 units over .12 s, wakes .035 interval/.18 lifetime. Exhaust procedural material omitted from motion compositor, retained in reuse manifest.',death='Illustrative fixed diagonal velocities; Unity randomized physics and interruption not simulated.'),timing='MP4 60 fps. Lossless WebP 16/17 ms timestamps approximate 60 Hz to 1 ms. Exact live key times remain in combat-manifest; never infer animation timing from encoded preview.'))
print('Created native comparisons, orientation board, five 60 fps motion samples and configured-output sampling pair.')

