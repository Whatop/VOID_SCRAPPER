"""Curve-defined additive combat art; source pixels are measurements, never upscaled paint."""
from audit import *
import numpy as np,math
exec(read(ROOT/'ArtTools/Aseprite/Output/47_CurseEnvironment/Tools/prepare_geometry.py').split("images={r['key']")[0].replace('rounds=3','rounds=2'))
energy_contours=contours
metal_code=read(ROOT/'ArtTools/Aseprite/Output/47_CurseEnvironment/Tools/prepare_geometry.py').split('def contours(mask,rounds=3):')[1].split('def norm_loops')[0]
exec('def metal_contours(mask,rounds=1):'+metal_code.replace('*.75','*.90').replace('*.25','*.10'))
images={r['key']:r for r in json.loads(read(OUT/'Evidence/images.json'))}
renderers=json.loads(read(OUT/'Evidence/renderers.json'))
owners=json.loads(read(OUT/'Evidence/owners.json'))
clips=json.loads(read(OUT/'Evidence/clip-timing.json'))
trans=json.loads(read(OUT/'Evidence/transforms.json'))
plans=[]
def getscale(r):
 tr=r['transform'];scale=[1.,1.]
 while tr:
  v=re.search(r'm_LocalScale: \{x: ([\d.eE+-]+), y: ([\d.eE+-]+)',tr)
  if v:scale=[scale[i]*float(v[i+1])for i in range(2)]
  parent=ref(tr,'m_Father');tr=next((x['serialized']for x in trans if x['asset']==r['asset']and x['fileID']==parent),'')
 return scale
def add(ident,keys,times=None,stop=None,loop=False,lifetime=None,axis='+Y',tag='OneShot',status='new'):
 global contours
 contours=metal_contours if ident=='Enemy_Basic'else energy_contours
 rs=[r for r in renderers if r['key']in keys and r['serialized'].startswith('SpriteRenderer:')]
 r=images[keys[0]];w,h=r['rectBottomLeft'][2:];times=times or[0.]
 # Keep repeated terminal sprite key: production projectile loops include a 5 ms first-frame hold.
 plan=dict(id=ident,width=w,height=h,scale=8,ppu=r['ppu']*8,pivot=r['pivot'],forward=axis,status=status,frames=[],times=times,stop=stop,loop=loop,lifetime=lifetime,tag=tag if len(keys)>1 else None,
     ownerScale=getscale(rs[0])if rs else[1,1],uses=[{k:v[k]for k in ['asset','fileID','path','field','script']}for v in renderers if v['key']in keys],rendererBindings=[dict(asset=v['asset'],fileID=v['fileID'],path=v['path'],scale=getscale(v),transform=v['transform'])for v in rs])
 for j,key in enumerate(keys):
  rr=images[key];im=Image.open(ROOT/rr['reference']).convert('RGBA');a=np.array(im);mask=a[:,:,3]>0;bb=im.getbbox();layers=[]
  if bb:
   colors,counts=np.unique(a[mask,:3],axis=0,return_counts=True);val=colors.astype(float);n=min(11 if ident=='Enemy_Basic'else 7,len(colors));centers=[val[np.argmax(counts)]]
   for _ in range(n-1):centers.append(val[np.argmax(np.min([np.sum((val-c)**2,axis=1)for c in centers],axis=0)*np.sqrt(counts))])
   centers=np.array(centers)
   for _ in range(12):
    labels=np.argmin(((val[:,None,:]-centers[None,:,:])**2).sum(2),axis=1)
    for k in range(n):
     if np.any(labels==k):centers[k]=np.average(val[labels==k],axis=0,weights=counts[labels==k])
   labelmap=np.argmin(((a[:,:,:3,None].transpose(0,1,3,2)-centers[None,None,:,:])**2).sum(3),axis=2);lum=centers@np.array([.2126,.7152,.0722]);order=np.argsort(lum)
   layers=[geo_layer(mask,'01 Continuous outer envelope',centers[order[0]].tolist(),bb)]
   for k in order[1:]:
    c=centers[k];name='02 Material shade'if lum[k]<100 else'03 Lit material'if lum[k]<190 else'05 Controlled core'
    if c.max()-c.min()>35:name='04 Role and energy color'
    layers.append(geo_layer(mask&(labelmap==k),name,c.tolist()))
   # Faction red and cockpit green have explicit top priority on the raider hull.
   if ident=='Enemy_Basic':
    for k in order:
     c=centers[k]
     if c.max()-c.min()>35:layers.append(geo_layer(mask&(labelmap==k),'06 Faction and cockpit insets',c.tolist()))
  end=times[j+1]if j+1<len(times)else stop
  duration=(end-times[j])if end is not None else None
  plan['frames'].append(dict(key=key,bounds=bb,layers=layers,duration=duration,aseDurationMs=round(duration*1000)if duration else None))
 plans.append(plan);return plan
def clip(ident,stem,life):
 c=next(c for c in clips if Path(c['path']).stem==stem)
 # Merge duplicate terminal keys for one-shots only; retain exact final hold for looping clips.
 fs=c['frames'] if c['loop']else[f for i,f in enumerate(c['frames'])if i==0 or f['key']!=c['frames'][i-1]['key']]
 p=add(ident,[f['key']for f in fs],[f['time']for f in fs],c['stop'],bool(c['loop']),life,tag='Flying'if c['loop']else'OneShot');p['clip']=c['path'];return p
add('Enemy_Basic',['b547449570c4fc047b26e72fbe0a305a_21300000'],tag=None)
add('Projectile_EnemyBasic',['bd88a430be5aadb459c36e304bcf413e_21300000'],lifetime=2,tag=None)
for w in ['MachineGun','Shotgun','Sniper']:
 clip('Projectile_'+w,'Shot_'+w,{'MachineGun':1,'Shotgun':2,'Sniper':1}[w])
 clip('Impact_'+w,w+'Impact',{'MachineGun':.16,'Shotgun':.2,'Sniper':.17999999}[w])
 o=next(o for o in owners if o['asset'].endswith('/'+w+'Muzzle.prefab')and o['script'].endswith('/PhaseCombatVfx.cs'))
 keys=[m[2]+'_'+m[1]for m in re.finditer(r'- \{fileID: (-?\d+), guid: (\w+)',o['serialized'])]
 ds=[float(x)for x in re.findall(r'^  - ([\d.]+)$',o['serialized'],re.M)]
 times=[sum(ds[:i])for i in range(len(ds))];p=add('Muzzle_'+w,keys,times,sum(ds),False,sum(ds));p['phaseOwner']=o['asset']
o=next(o for o in owners if o['asset'].endswith('/EnemyLightMuzzle.prefab')and o['script'].endswith('/PhaseCombatVfx.cs'))
keys=[m[2]+'_'+m[1]for m in re.finditer(r'- \{fileID: (-?\d+), guid: (\w+)',o['serialized'])]
ds=[float(x)for x in re.findall(r'^  - ([\d.]+)$',o['serialized'],re.M)]
p=add('Muzzle_EnemyLight',keys,[sum(ds[:i])for i in range(len(ds))],sum(ds),False,.07,axis='+X');p['phaseOwner']=o['asset'];p['note']='Dedicated Basic light-muzzle copy, not a replacement for the shared Raider boss sheet. At 0.07 s release only frames 0 and 1 are sampled. Later frames preserve the serialized array contract; they are not new timing.'
clip('Dash_Normal','Dash',.18)['forward']='+X'
clip('Hit_Generic','GenericHit',.18)['forward']='radial'
for k,part in [('-2121484141','UpperLeft'),('1283368532','UpperRight'),('1121910924','LowerLeft'),('1410795175','LowerRight')]:add('DeathPanel_'+part,['46dd9763acd779d43aa5d44bcfd28b1c_'+k],lifetime=2.5,tag=None)

def poly(name,color,points):return dict(name=name,color=color,loops=[points])
def ellipse(cx,cy,rx,ry):return[[cx+rx*math.cos(i*math.tau/96),cy+ry*math.sin(i*math.tau/96)]for i in range(96)]
def rounded(x,y,r,b,radius):
 pts=[]
 for cx,cy,st in[(r-radius,y+radius,-90),(r-radius,b-radius,0),(x+radius,b-radius,90),(x+radius,y+radius,180)]:
  pts += [[cx+radius*math.cos(math.radians(st+i*90/12)),cy+radius*math.sin(math.radians(st+i*90/12))]for i in range(13)]
 return pts
for p in plans:
 for j,f in enumerate(p['frames']):
  if not f['bounds']:continue
  x,y,r,b=f['bounds'];cx=(x+r)/2;cy=(y+b)/2;w=r-x;h=b-y
  if p['id'].startswith('Projectile_'):
   if p['id']=='Projectile_EnemyBasic':
    f['layers']=[dict(name='01 Red outer energy shell',color=[96,12,34],loops=[ellipse(cx,cy,w/2,h/2)],radial=[cx,cy,w/2,h/2],innerColor=[242,70,22]),dict(name='02 Orange mantle',color=[237,68,20],loops=[ellipse(cx,cy,w*.39,h*.39)],radial=[cx,cy,w*.39,h*.39],innerColor=[255,223,93]),dict(name='03 Yellow hot core',color=[255,211,64],loops=[ellipse(cx,cy,w*.29,h*.29)],radial=[cx,cy,w*.29,h*.29],innerColor=[255,255,221]),poly('04 White center',[255,255,220],ellipse(cx,cy,w*.19,h*.19))]
   else:
    shell=ellipse(cx,cy,w/2,h/2)if p['id'].endswith('Shotgun')else rounded(x,y,r,b,min(w*.36,h*.2))
    f['layers']=[poly('01 Dark compact jacket',[40,76,96],shell),poly('02 Cyan energy plane',[83+j%2*12,192,218],rounded(x+w*.25,y,r-w*.18,b-h*.12,min(w*.24,h*.1))),poly('03 White leading core',[224,252,249],rounded(x+w*.27,y,r-w*.21,y+h*.68,min(w*.2,h*.1)))]
    if p['id'].endswith('Sniper'):
     # Crossbar is the existing precision projectile cue, not an added trail.
     f['layers'][0]=poly('01 Precision jacket and stabilizer',[53,85,99],[[cx-.5,y],[cx+.5,y],[cx+1,b-3],[r,b-3],[r,b-2],[cx+1,b-2],[cx+.5,b],[cx-.5,b],[cx-1,b-2],[x,b-2],[x,b-3],[cx-1,b-3]])
  if p['id'].startswith('DeathPanel'):
   # Preserve current square-panel breakup rather than invent ship-specific debris motion.
   right='Right'in p['id'];lower='Lower'in p['id']
   f['layers']=[poly('01 Panel backing',[120,120,133],rounded(0,0,8,8,.22)),poly('02 Machined bevel',[151,174,184],rounded(.65,.65,7.35,7.35,.18)),poly('03 Ceramic face',[242,248,246],rounded(1.1 if not right else 0,1.1 if not lower else 0,8 if not right else 6.9,8 if not lower else 6.9,.12))]
  if p['id']=='Dash_Normal'and j==0:
   f['layers']=[dict(name='01 Continuous square wake',color=[77,186,201],loops=[rounded(10,8,26,24,1.1),rounded(12,10,24,22,.65)]),poly('02 Leading pale rim',[211,249,247],rounded(10,8,12,23,.5)),poly('03 Short wake streaks',[58,116,143],rounded(2,20,8,22,.65)),poly('03 Short wake streaks',[80,193,205],rounded(4,12,8,14,.65)),poly('04 Inner fragment',[39,78,102],rounded(18,18,22,22,.55))]
  # Align the authored envelope with the measured source envelope after curve construction.
  # Inner contours stay in the original coordinate system; anchors are never recentered.
  f['kind']='object'if p['id']=='Enemy_Basic'or p['id'].startswith('DeathPanel')else'energy'
save('Sources/construction.json',plans)
print('Prepared',len(plans),'layered masters;',sum(len(p['frames'])for p in plans),'timeline frames.')
