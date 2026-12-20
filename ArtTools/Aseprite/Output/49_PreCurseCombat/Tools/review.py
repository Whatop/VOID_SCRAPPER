from audit import *
exec(read(OUT/'Tools/previews.py').split('records=[]')[0])
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',11)
# Each animation frame is visible here; no arbitrary new timing is assigned.
anim=[p for p in P if len(p['frames'])>1];board=Image.new('RGBA',(1100,len(anim)*144),(14,21,30,255));d=ImageDraw.Draw(board)
for row,p in enumerate(anim):
 y=row*144;d.text((5,y+5),p['id'],font=font,fill='white')
 for i,f in enumerate(p['frames']):
  old=tex(ROOT/images[f['key']]['reference']);new=tex(OUT/'Exports'/(p['id']+'_Smooth_f%02d.png'%i));x=225+i*210
  k=80/max(old.size);stamp(board,old,(x,y+66),[old.width*k,old.height*k],smooth=False);stamp(board,new,(x+95,y+66),[old.width*k,old.height*k]);d.text((x-36,y+122),'t=%.6f s'%p['times'][i],font=font,fill=(166,192,207))
  if not f['bounds']:d.text((x-20,y+60),'clear',font=font,fill=(120,145,160))
board.save(OUT/'Previews/Animation_Timelines.png')
for weapon in ['Shotgun','Sniper','EnemyBasic']:
 im=background(context=False);d=ImageDraw.Draw(im)
 for i,ang in enumerate([0,45,90,135,180,225,270,315]):
  pos=(-5.5+(i%4)*3.6,1.3-(i//4)*2.6)
  if weapon=='EnemyBasic':
   asset(im,'Enemy_Basic',pos,ang-90);origin=plus(pos,mul(rotate((1,0),ang),.27));asset(im,'Muzzle_EnemyLight',origin,ang,age=.02);asset(im,'Projectile_EnemyBasic',plus(origin,mul(rotate((1,0),ang),.7)),ang-90)
  else:
   object_sprite(im,'Craft_'+weapon,pos,ang-90);origin=plus(pos,rotate((0,.542*.6),ang-90));asset(im,'Muzzle_'+weapon,origin,ang-90,age=.02);asset(im,'Projectile_'+weapon,plus(origin,mul(rotate((1,0),ang),.7)),ang-90,age=.02)
  d.text((xy(pos)[0]-12,xy(pos)[1]+42),str(ang)+' deg',fill=(150,181,201))
 finish(im,weapon+' / cardinal and diagonal attachment inspection').save(OUT/'Previews'/('Orientation_'+weapon+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/('Orientation_'+weapon+'_Inspection4x.png'))
for cursed in [False,True]:
 im=combat('MachineGun',.49,smooth=not cursed,curse=cursed)
 finish(im,'STAGED switch comparison / '+('Curse present'if cursed else'Curse absent'))
 im.save(OUT/'Previews'/('Switch_'+('Present'if cursed else'Absent')+'_480x270.png'))
# Native resolution storyboard cells extracted from the lossless motion exports.
for name in ['MachineGun_Fire','Shotgun_Fire','Sniper_Fire','Arrival','Dash_Death']:
 src=Image.open(OUT/'Previews'/(name+'_480x270.webp'));board=Image.new('RGBA',(960,4*290),(14,21,30,255));d=ImageDraw.Draw(board)
 decoded=[];elapsed=0
 for j in range(src.n_frames):
  src.seek(j);src.load();decoded.append((elapsed,src.convert('RGBA').copy()));elapsed+=src.info['duration']
 for k,index in enumerate([0,18,29,48,65,72,84,112]):
  frame=next(im for start,im in reversed(decoded)if start<=index*1000/60);x=k%2*480;y=k//2*290;board.alpha_composite(frame,(x,y+20));d.text((x+5,y+3),'Offline t=%.3f s'%(index/60),font=font,fill='white')
 board.save(OUT/'Previews'/(name+'_NativeStoryboard.png'))
print('Reviewed frame sheets, native motion storyboards, additional direction boards and staged possession comparison.')
