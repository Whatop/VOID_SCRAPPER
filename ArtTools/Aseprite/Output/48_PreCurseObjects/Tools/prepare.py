"""Additive native construction. Bitmap references are analyzed, never resampled into production art."""
from audit import *
import numpy as np, math

# Reuse the established curve-fitting authoring helpers, without executing pack 47 production.
geometry=ROOT/'ArtTools/Aseprite/Output/47_CurseEnvironment/Tools/prepare_geometry.py'
helpers=read(geometry).split("images={r['key']")[0]
helpers=helpers.replace('def contours(mask,rounds=3):','def contours(mask,rounds=1):')
helpers=helpers.replace('a[0]*.75+b[0]*.25,a[1]*.75+b[1]*.25','a[0]*.90+b[0]*.10,a[1]*.90+b[1]*.10')
helpers=helpers.replace('a[0]*.25+b[0]*.75,a[1]*.25+b[1]*.75','a[0]*.10+b[0]*.90,a[1]*.10+b[1]*.90')
exec(helpers)
rows=json.loads(read(OUT/'Evidence/selected-references.json'))
images={v['key']:v for v in json.loads(read(OUT/'Evidence/images.json'))}
ids=['Device_SignalRelay','Core_Purple','Craft_MachineGun','Harvest_Supply01','Harvest_Wreck03','Craft_Shotgun','Craft_Sniper','Resource_Credits','Resource_Scrap','Resource_Alloy','Resource_Heal','Item_ShieldCell']
plans=[]
for row,ident in zip(rows,ids):
    r=images[row['key']];im=Image.open(ROOT/r['reference']).convert('RGBA');a=np.array(im);mask=a[:,:,3]>0
    colors,counts=np.unique(a[mask,:3],axis=0,return_counts=True);values=colors.astype(float)
    # Deterministic material groups; separation by hue prevents gray/cyan/red identities merging.
    n=min(12 if 'Wreck'in ident or 'Alloy'in ident else 10,len(colors))
    centers=[values[np.argmax(counts)]]
    for _ in range(n-1):
        distance=np.min([np.sum((values-c)**2,axis=1)for c in centers],axis=0)
        centers.append(values[np.argmax(distance*np.sqrt(counts))])
    centers=np.array(centers)
    for _ in range(16):
        labels=np.argmin(((values[:,None,:]-centers[None,:,:])**2).sum(2),axis=1)
        for j in range(n):
            if np.any(labels==j):centers[j]=np.average(values[labels==j],axis=0,weights=counts[labels==j])
    labelmap=np.argmin(((a[:,:,:3,None].transpose(0,1,3,2)-centers[None,None,:,:])**2).sum(3),axis=2)
    lum=centers@np.array([.2126,.7152,.0722]);order=np.argsort(lum)
    base=centers[order[0]].tolist();layers=[geo_layer(mask,'01 Continuous silhouette',base,im.getbbox())]
    for j in order[1:]:
        c=centers[j];mx,mn=c.max(),c.min();hue=int(np.argmax(c))
        name='02 Structural shade'if lum[j]<80 else'03 Material face'if lum[j]<165 else'05 Edge and inset light'
        if mx-mn>35:name='04 Warm identification panels'if hue==0 and c[0]>c[2]*1.2 else'04 Cool identification panels'if c[1]>c[0]*1.15 else'04 Core energy planes'
        # A nested luminance foundation removes false black gaps between adjoining panels.
        selected=mask&(labelmap==j)
        if mx-mn<55:
            selected=mask&((a[:,:,:3]@np.array([.2126,.7152,.0722]))>=lum[j]-8)
        l=geo_layer(selected,name,list(c));layers.append(l)
    # Colored inset regions sit above the neutral metal foundation, so light hull
    # planes cannot paint over the established cyan cockpit or warm hull stripes.
    for j in order:
        c=centers[j]
        if c.max()-c.min()>35:
            name='07 Warm inset identity'if c[0]>c[2]*1.2 else'07 Cool inset identity'
            layers.append(geo_layer(mask&(labelmap==j),name,list(c)))
    plans.append(dict(id=ident,key=row['key'],width=im.width,height=im.height,scale=8,kind='object',bounds=im.getbbox(),layers=layers))

# Art-directed planar geometry for the clean supply case: broad uninterrupted face,
# upright safety bands, restrained bevels. Existing dimensions and cyan corner centers stay fixed.
p=next(x for x in plans if x['id']=='Harvest_Supply01')
def poly(name,color,points):return dict(name=name,color=color,loops=[points])
# Preserve sampled structural features underneath; simplify the dominant face only.
p['layers'] += [poly('06 Case face - broad bevel',[172,178,191],[[21,8],[44,8],[45,9],[45,24],[44,25],[21,25],[20,24],[20,9]]),
 poly('06 Case face - broad bevel',[207,211,222],[[21,8],[44,8],[45,9],[21,9],[21,24],[20,24],[20,9]]),
 poly('06 Case face - broad bevel',[124,132,148],[[21,24],[44,24],[44,10],[45,10],[45,24],[44,25],[21,25]])]

def set_manual(ident,layers):
    p=next(x for x in plans if x['id']==ident)
    # Original fitted outer contour remains the normalization and anchor envelope.
    p['layers']=p['layers'][:1]+layers

set_manual('Resource_Credits',[
 poly('02 Back credit plate',[129,87,35],[[2.6,7],[10.7,7],[11,7.4],[11,13.4],[10.5,14],[2.5,14],[2,13.5],[2,8]]),
 poly('03 Front plate bevel',[222,179,83],[[5,3],[13,3],[14,4],[14,10],[13,11],[5,11],[4,10],[4,4]]),
 poly('04 Front gold face',[189,143,56],[[6,4.5],[13.5,4.5],[13.5,10],[12.7,10.5],[6,10.5]]),
 poly('05 Credit inset - continuous mark',[255,215,125],[[5,4],[12,4],[12,5],[6,5],[6,10],[5,10]]),
 poly('05 Credit inset - continuous mark',[255,215,125],[[7,9],[11,9],[11,10],[7,10]]),
 poly('05 Credit inset - continuous mark',[245,205,113],[[10,5],[11,5],[11,8],[10,8]])])
set_manual('Resource_Heal',[
 poly('02 Rigid handle',[59,75,83],[[12,4],[20,4],[20,10],[18,10],[18,6],[14,6],[14,10],[12,10]]),
 poly('03 Case edge',[82,103,111],[[6,12],[26,12],[28,14],[28,24],[25,28],[7,28],[4,25],[4,14]]),
 poly('04 Ceramic face',[179,200,199],[[7,13],[25,13],[26,14],[26,24],[24,26],[8,26],[6,24],[6,14]]),
 poly('05 Upper bevel',[226,237,230],[[7,12],[25,12],[26,13],[7,14],[6,23],[6,14]]),
 poly('06 Maintenance cross',[40,108,79],[[13,15],[19,15],[19,18],[23,18],[23,22],[19,22],[19,25],[13,25],[13,22],[9,22],[9,18],[13,18]]),
 poly('06 Maintenance cross',[95,195,119],[[13,14],[19,14],[19,18],[13,18]])])
set_manual('Item_ShieldCell',[
 poly('02 Shield steel bevel',[68,82,99],[[16,14],[48,14],[48,45],[44,49],[32,58],[20,49],[16,45]]),
 poly('03 Recessed shield face',[24,34,45],[[19,17],[45,17],[45,44],[32,54],[19,44]]),
 poly('04 Cell body',[76,137,132],[[27,24],[38,24],[38,40],[34,40],[34,50],[30,50],[30,40],[26,40],[26,25]]),
 poly('05 Cell cap and steel edge',[149,210,195],[[29,22],[35,22],[35,24],[39,24],[39,26],[26,26],[26,24],[29,24]]),
 poly('05 Cell cap and steel edge',[158,176,189],[[24,8],[40,8],[41,10],[23,10]]),
 poly('05 Cell cap and steel edge',[136,155,174],[[16,14],[48,14],[48,16],[18,16],[18,44],[16,44]])])
# The thin pixel rays are diagonally disconnected squares. They must be drawn as
# continuous filaments, not rounded individually. Keep the recognizable asymmetric
# left-up/right-down filament, center, diamond orientation and exact outer envelope.
p=next(x for x in plans if x['id']=='Core_Purple')
outer=[[32,8],[52,31],[32,56],[10,32]]
inner=[[32,11],[49,31],[32,53],[13,32]]
p['layers']=[
 dict(name='01 Outer diamond rim',color=[70,46,85],loops=[outer,inner]),
 poly('02 Crystal housing',[74,38,101],[[32,12],[49,31],[32,52],[14,32]]),
 poly('03 Crystal bevel',[126,56,168],[[32,16],[46,31],[33,47],[18,32]]),
 poly('04 Lit crystal plane',[201,113,240],[[32,20],[43,31],[33,44],[21,32]]),
 poly('05 Crystal face',[241,188,255],[[32,22],[41,31],[33,41],[23,32]])]
curve=[[6.5,27.5],[8,30],[13,30],[20,25],[27,22],[33,23],[40,28],[47,34],[52,35],[55.5,38.5]]
for _ in range(3):curve=[curve[0]]+[z for a,b in zip(curve,curve[1:])for z in[(.75*a[0]+.25*b[0],.75*a[1]+.25*b[1]),(.25*a[0]+.75*b[0],.25*a[1]+.75*b[1])]]+[curve[-1]]
left=[];right=[]
for i,c in enumerate(curve):
    a=np.array(curve[max(0,i-1)]);b=np.array(curve[min(len(curve)-1,i+1)]);v=b-a;v=v/np.linalg.norm(v);n=np.array([-v[1],v[0]])*.65
    left.append((np.array(c)+n).tolist());right.append((np.array(c)-n).tolist())
p['layers'].append(poly('06 Asymmetric continuous filament',[153,66,194],left+right[::-1]))
# Register the new crystal planes to the measured existing bright-center landmark
# (31.21,32.35 source pixels), rather than assuming the drawing is canvas-centered.
for i,l in enumerate(p['layers'][:5]):
    dx,dy=(-.60,0)if i==0 else(-.70,.20)if i==1 else(-.97,.65)
    l['loops']=[[[v[0]+dx,v[1]+dy]for v in loop]for loop in l['loops']]
# Keep canvas bounds exact without moving the pivot or resizing the object.
pts=np.array([v for l in p['layers']for loop in l['loops']for v in loop]);mn=pts.min(0);mx=pts.max(0)
for l in p['layers']:
    l['loops']=[[[float((v[k]-mn[k])/(mx[k]-mn[k])*(p['bounds'][k+2]-p['bounds'][k])+p['bounds'][k])for k in range(2)]for v in loop]for loop in l['loops']]
# No generated symbols, FX halos, state badges or text. All plans are one static body pose.
save('Sources/construction.json',plans)
save('Evidence/production-ids.json',dict(zip(ids,[r['key']for r in rows])))
print('Prepared',len(plans),'curve-based native construction plans')

