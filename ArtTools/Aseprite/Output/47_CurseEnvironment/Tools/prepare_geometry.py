"""Extract construction boundaries, not resampled or blurred artwork.
All production painting/rasterization/export happens in Aseprite (build.lua).
"""
from audit import *
import numpy as np, collections, math

def simplify_open(points,epsilon):
    if len(points)<=2:return points
    p=np.array(points);a=p[0];b=p[-1];v=b-a;den=float(v@v)
    t=np.clip((p-a)@v/den,0,1)if den else np.zeros(len(p))
    d=np.linalg.norm(p-(a+t[:,None]*v),axis=1);j=int(d.argmax())
    if d[j]<=epsilon:return [points[0],points[-1]]
    return simplify_open(points[:j+1],epsilon)[:-1]+simplify_open(points[j:],epsilon)

def contours(mask,rounds=3):
    edges={}
    def add(a,b):edges.setdefault(a,[]).append(b)
    h,w=mask.shape
    for y,x in zip(*np.where(mask)):
        if y==0 or not mask[y-1,x]:add((x,y),(x+1,y))
        if x==w-1 or not mask[y,x+1]:add((x+1,y),(x+1,y+1))
        if y==h-1 or not mask[y+1,x]:add((x+1,y+1),(x,y+1))
        if x==0 or not mask[y,x-1]:add((x,y+1),(x,y))
    loops=[]
    while edges:
        start=next(iter(edges));p=start;loop=[]
        while True:
            loop.append(p);q=edges[p].pop()
            if not edges[p]:del edges[p]
            p=q
            if p==start:break
        # Fit long physical contours first; do not preserve each staircase of the raster.
        # Major indentations remain; subpixel stair steps become continuous curves.
        if len(loop)>8:
            j=max(range(len(loop)),key=lambda i:(loop[i][0]-loop[0][0])**2+(loop[i][1]-loop[0][1])**2)
            epsilon=.65 if max(w,h)<=64 else 1.1
            loop=simplify_open(loop[:j+1],epsilon)[:-1]+simplify_open(loop[j:]+loop[:1],epsilon)[:-1]
        # Quadratic subdivision gives editable smooth material contours.
        for _ in range(rounds):
            loop=[z for a,b in zip(loop,loop[1:]+loop[:1]) for z in
                  [(a[0]*.75+b[0]*.25,a[1]*.75+b[1]*.25),(a[0]*.25+b[0]*.75,a[1]*.25+b[1]*.75)]]
        loops.append(loop)
    return loops

def norm_loops(loops,bounds):
    p=np.array([p for loop in loops for p in loop]);mn=p.min(0);mx=p.max(0)
    b=np.array(bounds);scale=(b[2:]-b[:2])/(mx-mn)
    return [[list((np.array(p)-mn)*scale+b[:2])for p in loop]for loop in loops]

def geo_layer(mask,name,color,normalize=None):
    loops=contours(mask)
    if normalize and loops:loops=norm_loops(loops,normalize)
    return dict(name=name,color=color,loops=loops)

images={r['key']:r for r in json.loads(read(OUT/'Evidence/image-inventory.json'))}
keys=json.loads(read(OUT/'Evidence/meteor-keys.json'))
ids=['MET_menu_mid32','MET_menu_small12','MET_menu_mid1','MET_menu_mid17','MET_tutorial_large1','MET_tutorial_large2','MET_tutorial_small1','MET_tutorial_small2','MET_tutorial_small3b','MET_tutorial_small3']
spec=[]
tones=[(15,'Fractured shadow',[39,48,52]),(60,'Stone shade and crater walls',[83,97,91]),(105,'Stone face',[120,129,111]),(145,'Raised planes and rims',[164,163,141]),(190,'Rim light',[202,199,173])]
for key,ident in zip(keys,ids):
    ref=images[key];im=Image.open(ROOT/ref['reference']).convert('RGBA');a=np.array(im);solid=a[:,:,3]>0;lum=a[:,:,:3]@np.array([.2126,.7152,.0722])
    layers=[geo_layer(solid,'Continuous outer contour',[10,15,18],im.getbbox())]
    for threshold,name,color in tones:layers.append(geo_layer(solid&(lum>threshold),name,color))
    spec.append(dict(id=ident,key=key,width=im.width,height=im.height,scale=8,kind='meteor',pixel=ref['path'],bounds=im.getbbox(),layers=layers))
for bg in json.loads(read(OUT/'Evidence/approved-layers.json')):
    if bg['id']=='BG_FarSpace':continue
    layers=[]
    for layer in bg['layers']:
        a=np.array(Image.open(layer['path']).convert('RGBA'))
        # A periodic border copy is re-established after rendering; no asset positions change.
        colors=collections.Counter(map(tuple,a[a[:,:,3]>0]))
        for color in sorted(colors,key=lambda c:sum(map(int,c[:3]))):
            mask=np.all(a==color,axis=2)
            l=geo_layer(mask,layer['name'],list(map(int,color[:3])));layers.append(l)
    spec.append(dict(id=bg['id']+'_Smooth',width=bg['width'],height=bg['height'],scale=1,kind='tile',layers=layers))
save('Sources/construction.json',spec)
save('Evidence/meteor-pair-ids.json',dict(zip(keys,ids)))
print('Construction plans:',len(spec),'meteor contours:',sum(len(l['loops'])for s in spec[:10]for l in s['layers']))
