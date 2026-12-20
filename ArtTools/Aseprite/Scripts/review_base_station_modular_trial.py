"""Offline art assembly on exact developer polygons and retained native captures.
No Unity writes. Camera/player/HUD are retained, not reconstructed or improved.
"""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json,math,html,hashlib
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageOps
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'ArtTools/Aseprite/Output/43_BaseStationModularTrial'
manifest=json.loads((OUT/'asset_manifest.json').read_text(encoding='utf-8'))
geo=json.loads((OUT/'References/final-geometry.json').read_text(encoding='utf-8'))
NN=Image.Resampling.NEAREST;SIZE=1024;ORIGIN=512
FLOOR=(87,101,109);WALL=(142,153,158)
def save(name,obj):(OUT/name).write_text(json.dumps(obj,indent=2,ensure_ascii=False),encoding='utf-8')
def asset(id):return Image.open(OUT/'Exports'/(id+'.png')).convert('RGBA')
def label(im,xy,msg,size=10,color='#D6DEDA'):
    d=ImageDraw.Draw(im);d.fontmode='1';d.text(xy,msg,font=ImageFont.load_default(size=size),fill=color)
def checker(size):
    im=Image.new('RGBA',size,'#0B121F');d=ImageDraw.Draw(im)
    for y in range(0,size[1],8):
        for x in range(0,size[0],8):
            if (x//8+y//8)%2:d.rectangle([x,y,x+7,y+7],fill='#111820')
    return im
def pt(p):return (round(ORIGIN+p[0]*32),round(ORIGIN-p[1]*32))
def tile(sp,size):
    im=Image.new('RGBA',size)
    for y in range(0,size[1],sp.height):
        for x in range(0,size[0],sp.width):im.alpha_composite(sp,(x,y))
    return im
def mask_geometry(layout):
    deck=Image.new('L',(SIZE,SIZE));wall=Image.new('L',deck.size)
    d=ImageDraw.Draw(deck);w=ImageDraw.Draw(wall)
    for p in layout['decks']:d.polygon([pt(v) for v in p['polygon']],fill=255)
    for x0,y0,x1,y1 in layout['walls']:
        a,b=pt([x0,y1]),pt([x1,y0]);w.rectangle([a[0],a[1],b[0]-1,b[1]-1],fill=255)
    return deck,wall
def motif_mask(mask):
    a=np.asarray(mask)>0
    # Inward-only 2px motif blocks; never extend beyond the polygon raster.
    small=a.reshape(SIZE//2,2,SIZE//2,2).all(axis=(1,3))
    return Image.fromarray(np.repeat(np.repeat(small,2,axis=0),2,axis=1).astype('uint8')*255)
fit=[]
def assemble(layout):
    faction='civilian' if layout['id']=='station' else 'raider'
    raw,wm=mask_geometry(layout);m=motif_mask(raw)
    fill=tile(asset(faction+'_deck_fill'),(SIZE,SIZE));arr=np.array(fill)
    a=np.asarray(m)>0;e1=np.asarray(m.filter(ImageFilter.MinFilter(5)))>0;e2=np.asarray(m.filter(ImageFilter.MinFilter(9)))>0
    yy,xx=np.indices(a.shape);edge=np.asarray(asset(faction+'_deck_edge'))
    # Native 2px patch crops from the straight edge. No arbitrary-angle resampling.
    # Tangent uses world-Y on vertical boundaries, world-X otherwise.
    side=a & (~np.roll(a,4,axis=1)|~np.roll(a,-4,axis=1))
    u=np.where(side,yy,xx)%64
    arr[a&~e1]=edge[0,u[a&~e1]];arr[e1&~e2]=edge[2,u[e1&~e2]];arr[:,:,3]=np.asarray(m)
    deck=Image.fromarray(arr)
    # Reuse the authored 45-degree corner on exact 24/32px cuts; other angles use native patches.
    corners=[]
    for p in layout['decks']:
        points=[pt(v) for v in p['polygon']]
        for pa,pb in zip(points,points[1:]+points[:1]):
            dx,dy=pb[0]-pa[0],pb[1]-pa[1];n=abs(dx)
            if n!=abs(dy) or not 0<n<=32:continue
            x,y=min(pa[0],pb[0]),min(pa[1],pb[1])
            target=np.asarray(m.crop((x,y,x+n,y+n)))>0
            base=asset(faction+'_deck_corner').crop((32-n,0,32,n))
            candidates=[base.transpose(op) for op in [Image.Transpose.ROTATE_90,Image.Transpose.ROTATE_180,Image.Transpose.ROTATE_270]]+[base]
            sp=min(candidates,key=lambda s:np.count_nonzero((np.asarray(s)[:,:,3]>0)^target))
            # Respect the current polygon mask if raster edge conventions differ by one motif block.
            alpha=np.minimum(np.asarray(sp)[:,:,3],np.asarray(m.crop((x,y,x+n,y+n))))
            sp.putalpha(Image.fromarray(alpha));deck.alpha_composite(sp,(x,y));corners.append(dict(deck=p['id'],position=[x-ORIGIN,ORIGIN-y],cutPixels=n))
    walls=Image.new('RGBA',(SIZE,SIZE));wall_records=[]
    strip=asset(faction+'_wall_strip');cap=asset(faction+'_wall_endcap')
    t=12 if faction=='civilian' else 16;sy=2 if t==12 else 0;cy=10 if t==12 else 8
    for i,(x0,y0,x1,y1) in enumerate(layout['walls']):
        x,y=pt([x0,y1]);w,h=round((x1-x0)*32),round((y1-y0)*32);horizontal=w>=h;n=max(w,h)
        run=tile(strip.crop((0,sy,64,sy+t)),(n,t))
        # End faces stay within the existing rectangular band, never protruding.
        run.alpha_composite(cap.crop((0,cy,8,cy+t)),(0,0))
        run.alpha_composite(ImageOps.mirror(cap.crop((0,cy,8,cy+t))),(n-8,0))
        if not horizontal:run=run.transpose(Image.Transpose.ROTATE_90)
        walls.alpha_composite(run,(x,y));wall_records.append(dict(index=i,pixelSize=[w,h],nativeRun=n,terminalRemainder=n%64,stretched=False))
    wall_corners=[]
    if faction=='raider':
        corner=asset('raider_wall_corner');candidates=[]
        for op in [None,Image.Transpose.ROTATE_90,Image.Transpose.ROTATE_180,Image.Transpose.ROTATE_270]:candidates.append(corner if op is None else corner.transpose(op))
        points=set()
        for x0,y0,x1,y1 in layout['walls']:
            for p in [[x0,y0],[x0,y1],[x1,y0],[x1,y1]]:
                x,y=pt(p)
                for ox in [-32,-16,0]:
                    for oy in [-32,-16,0]:points.add((x+ox,y+oy))
        occupied=[]
        for x,y in sorted(points):
            if not(0<=x<SIZE-32 and 0<=y<SIZE-32):continue
            actual=np.asarray(wm.crop((x,y,x+32,y+32)))>0
            for rot,sp in enumerate(candidates):
                if np.array_equal(actual,np.asarray(sp)[:,:,3]>0) and all(abs(x-a)>=32 or abs(y-b)>=32 for a,b in occupied):
                    walls.alpha_composite(sp,(x,y));occupied.append((x,y));wall_corners.append(dict(positionPixels=[x-ORIGIN,ORIGIN-y],rotationDegrees=rot*90));break
    assert np.array_equal(np.asarray(walls)[:,:,3]>0,np.asarray(wm)>0),'Wall art must match exact union of physical rectangles'
    fit.append(dict(layout=layout['id'],deck45CornerUses=corners,wallSegments=wall_records,wallCornerUses=wall_corners,wallAlphaEqualsRectangleUnion=True,obliqueMethod='2px native edge patches clipped to inward polygon mask. No angle-specific sprite expansion; UV/masking integration required.'))
    return raw,wm,deck,walls
assembly={l['id']:assemble(l) for l in geo['layouts']}

# Contact sheet: 1:1 and nearest-neighbor 2x inspection views, labels external.
sheet=Image.new('RGBA',(960,890),'#101820');label(sheet,(20,15),'BASE / STATION MODULAR ART TRIAL - 11 STATIC MODULES',18)
label(sheet,(20,41),'Left: 2x inspection. Right: native 1:1. Checker is preview only. All assets PPU32.',11)
for i,a in enumerate(manifest['assets']):
    x=(i%3)*320;y=70+(i//3)*200;sp=asset(a['id'])
    cell=checker((200,140));big=sp.resize((sp.width*2,sp.height*2),NN);cell.alpha_composite(big,((200-big.width)//2,(140-big.height)//2))
    sheet.alpha_composite(cell,(x+8,y));native=checker((88,88));native.alpha_composite(sp,((88-sp.width)//2,(88-sp.height)//2));sheet.alpha_composite(native,(x+218,y+8))
    label(sheet,(x+8,y+148),a['id'],11);label(sheet,(x+8,y+166),f"{a['width']}x{a['height']} / pivot {a['pivot']} / 4 layers",9)
sheet.convert('RGB').save(OUT/'Previews/Contact_Sheet.png')

# Native seam exercises, using unscaled pixels only.
seam=Image.new('RGBA',(960,640),'#101820');label(seam,(18,12),'NATIVE PIXEL SEAM EXERCISES - NO SPRITE SCALING',17)
for row,faction in enumerate(['civilian','raider']):
    y=55+row*275;label(seam,(18,y),faction.upper(),13)
    rpt=tile(asset(faction+'_deck_fill'),(256,128));seam.alpha_composite(rpt,(18,y+26));label(seam,(18,y+160),'4 x 2 fill repeat; seam positions unmarked in art',10)
    edge=tile(asset(faction+'_deck_edge'),(256,16));seam.alpha_composite(edge,(310,y+26));label(seam,(310,y+48),'4 x straight edge',10)
    lengths=[40,56] if faction=='civilian' else [32,40,72,88,104,120,144,160]
    strip=asset(faction+'_wall_strip');end=asset(faction+'_wall_endcap');t=12 if faction=='civilian' else 16;sy=2 if t==12 else 0;cy=10 if t==12 else 8
    for j,n in enumerate(lengths):
        xx=310+(j%2)*190;yy=y+78+(j//2)*36
        run=tile(strip.crop((0,sy,64,sy+t)),(n,t));run.alpha_composite(end.crop((0,cy,8,cy+t)));run.alpha_composite(ImageOps.mirror(end.crop((0,cy,8,cy+t))),(n-8,0))
        seam.alpha_composite(run,(xx,yy));label(seam,(xx,yy+t+2),f'{n}px run / {t}px thickness',8)
    for k,n in enumerate([32,24,16]):
        s=asset(faction+'_deck_corner').crop((32-n,0,32,n));seam.alpha_composite(s,(750+k*58,y+34));label(seam,(746+k*58,y+72),f'{n}px cut',8)
    if faction=='raider':
        c=asset('raider_wall_corner');seam.alpha_composite(c,(750,y+110));seam.alpha_composite(asset('raider_wall_strip'),(782,y+110));seam.alpha_composite(asset('raider_wall_strip').transpose(Image.Transpose.ROTATE_90),(750,y+142));label(seam,(740,y+220),'L join / native strip connections',9)
label(seam,(18,615),'Corner / terminal samples are assembly examples, not new exports. Exact polygon angle examples are in Geometry_Fit.png.',10)
seam.convert('RGB').save(OUT/'Previews/Seams_Native.png')

# One same-scale geometry sheet, using exact corrected geometry and only new module pixels.
geometry=Image.new('RGBA',(1120,850),'#080E16');label(geometry,(22,16),'CORRECTED BLOCKOUT GEOMETRY / OFFLINE MATERIAL ASSEMBLY',18)
label(geometry,(22,42),'32 pixels/world unit. No hull/collider fitting. New art only; no exported whole-compound sprite.',11)
for k,l in enumerate(geo['layouts']):
    raw,wm,d,w=assembly[l['id']];comp=Image.new('RGBA',(SIZE,SIZE));comp.alpha_composite(d);comp.alpha_composite(w)
    crop=comp.crop((ORIGIN-272,ORIGIN-216,ORIGIN+272,ORIGIN+216));geometry.alpha_composite(crop,(8+k*560,105))
    label(geometry,(22+k*560,78),l['title'],13)
    label(geometry,(22+k*560,557),'Deck -4 / wall +2. Machinery and gates remain separate.',10)
# Isolated non-45 edge crops show tested slopes at native scale.
base=assembly['base'][2];station=assembly['station'][2]
examples=[('Station 2:1 shoulder','station',[-4.5,2.75]),('Base 3:2 security','base',[1,-1.5]),('Base 2:11 command','base',[-1.75,4.5]),('Base 3:4 command','base',[.875,5.25]),('Base 1:3 rescue','base',[1.875,4.875])]
for i,(title,lid,p) in enumerate(examples):
    x,y=pt(p);im=assembly[lid][2].crop((x-48,y-56,x+48,y+56));geometry.alpha_composite(im,(30+i*220,615));label(geometry,(22+i*220,744),title,10)
label(geometry,(22,785),'Non-45 slopes use clipped native edge patches. 45-degree source corner is not stretched to fake these angles.',11)
label(geometry,(22,808),'Geometry vertices remain at 4px increments. A 2px inward raster contour never enlarges physical walls.',11)
geometry.convert('RGB').save(OUT/'Previews/Geometry_Fit.png')

# Register corrected capture geometry at the existing 32px/u. Preserve all non-flat pixels.
# FFT finds only integer translation; no rotation, zoom, camera change or actor substitution.
fft_cache={}
for lid,(dm,wm,_,_) in assembly.items():
    fft_cache[lid]=(np.fft.rfft2(np.asarray(dm,dtype='float32')/255,s=(2048,2048)),np.fft.rfft2(np.asarray(wm,dtype='float32')/255,s=(2048,2048)))
def register(im,lid):
    a=np.asarray(im.convert('RGB'));fd=np.all(a==FLOOR,axis=2);fw=np.all(a==WALL,axis=2)
    df,wf=fft_cache[lid]
    score=np.fft.irfft2(df*np.conj(np.fft.rfft2(fd,s=(2048,2048)))+3*wf*np.conj(np.fft.rfft2(fw,s=(2048,2048))),s=(2048,2048))
    score=score[:SIZE-270+1,:SIZE-480+1];y,x=np.unravel_index(np.argmax(score),score.shape)
    dm,wm,_,_=assembly[lid];dm=np.asarray(dm)[y:y+270,x:x+480]>0;wm=np.asarray(wm)[y:y+270,x:x+480]>0
    matched=int(np.count_nonzero(fd&dm)+np.count_nonzero(fw&wm));total=int(fd.sum()+fw.sum());ratio=matched/max(total,1)
    assert ratio>.985,(lid,ratio,x,y)
    return int(x),int(y),fd&dm,fw&wm,ratio
cases=[('Station_Arrival','station','BlockoutFinalAll/Rendered/station-arrival.png'),
       ('Station_Service_HUD_Retained','station','BlockoutFinalAll/Rendered/station-service.png'),
       ('Station_Pickup','station','BlockoutTradeFinalRetry/Rendered/station-native-pickup.png'),
       ('Station_Warning','station','BlockoutFinalAll/Rendered/station-warning-shots.png'),
       ('Base_A_Security_HUD_Retained','base','BlockoutCorrectedBases/Rendered/base-A-security-online.png'),
       ('Base_A_Cargo','base','BlockoutEdgesFinal/Rendered/cargo-FieldBase_00-CargoRouteRight-deposit.png'),
       ('Base_B_Storage','base','BlockoutCorrectedBases/Rendered/base-B-storage-branch.png'),
       ('Base_B_Prison','base','BlockoutEdgesFinal/Rendered/edge-prison-protected.png')]
previews=[]
for id,lid,relative in cases:
    source=ROOT/'Logs/BaseStationBlockout'/relative;im=Image.open(source).convert('RGBA');assert im.size==(480,270)
    x,y,fd,fw,ratio=register(im,lid);orig=np.array(im);out=orig.copy();_,_,deck,wall=assembly[lid]
    dc=np.array(deck.crop((x,y,x+480,y+270)));wc=np.array(wall.crop((x,y,x+480,y+270)))
    # Tiny inward contour gaps retain the old deck only at its outermost <=2px raster edge.
    # Set those flat mesh pixels to the approved dark fill, not invented background pixels.
    dc[dc[:,:,3]==0]=[23,30,37,255]
    out[fd]=dc[fd];out[fw]=wc[fw]
    changed=np.any(orig!=out,axis=2)
    assert not np.any(changed&~(fd|fw))
    # HUD/actors/service paint/projectiles are unchanged before this explicit bottom review label.
    preview=Image.fromarray(out);d=ImageDraw.Draw(preview);d.rectangle((128,259,479,269),fill='#101820');label(preview,(133,261),'OFFLINE ART TRIAL / CAPTURE COMPOSITE / NOT PLAY MODE',8)
    target='Previews/'+id+'_480x270.png';preview.convert('RGB').save(OUT/target)
    previews.append(dict(id=id,file=target,reference=source.relative_to(ROOT).as_posix(),referenceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),layout=lid,dimensions=[480,270],screenPixelsPerWorldUnit=32,rootPixel=[ORIGIN-x,ORIGIN-y],integerRegisteredCameraRelative=[(240-(ORIGIN-x))/32,((ORIGIN-y)-135)/32],flatGeometryRegistrationMatch=ratio,replacedDeckPixels=int(fd.sum()),replacedWallPixels=int(fw.sum()),nonFlatPixelsChangedBeforeLabel=0,player='Actual captured player, unchanged; no substituted actor or resize',hud='Actual captured HUD and existing overlap retained. Baked translucent panel blends are retained, not recomputed.',caveat='Exact flat-mesh pixels replaced only; original lighting/blended edges and dynamic VFX stay captured. This is not a new runtime capture or import/sorting proof. Label replaces bottom x128..479,y259..269 only.'))
save('geometry_fit.json',dict(layouts=fit,authority='References/final-geometry.json',newAngleAssets=0,remaining='Developer needs native UV repetition/polygon masking for non-cardinal deck outlines; do not stretch 45-degree corner or alter tested polygon.'))
save('preview_manifest.json',dict(previews=previews,contact='Previews/Contact_Sheet.png',seams='Previews/Seams_Native.png',geometry='Previews/Geometry_Fit.png',mockupMethod='Only registered temporary flat deck/wall RGB pixels in corrected native captures replaced; all other pixels preserved before labeled footer.'))
page='''<!doctype html><html lang="en"><meta charset="utf-8"><title>VOID SCRAPPER modular art trial</title><style>body{max-width:1160px;margin:30px auto;background:#101820;color:#d6deda;font:15px system-ui;line-height:1.6}a{color:#64cdd9}h2{margin-top:40px;color:#e3b260}img{image-rendering:pixelated;max-width:none}.grid{display:grid;grid-template-columns:480px 480px;gap:24px}.scroll{overflow:auto}figure{margin:15px 0}figcaption{font-size:12px;max-width:1000px}.flag{padding:14px;border-left:4px solid #e9913c;background:#171e25}</style><h1>Base / Station — minimal modular art trial</h1><p class="flag">11 editable layered modules. Art trial only: no Unity import, no final layout approval. Capture composites below are OFFLINE MOCKUPS. Camera, player and the known HUD overlap remain as captured.</p><p><a href="HANDOFF.txt">English handoff</a> · <a href="asset_manifest.json">Asset inventory / pivots</a> · <a href="geometry_fit.json">Geometry fit</a> · <a href="validation.json">Executed checks</a></p>'''
for path,caption in [('Contact_Sheet.png','Native and 2x contact sheet; all annotations separate from exported assets.'),('Seams_Native.png','Native repeat / terminal / 45-degree corner exercises.'),('Geometry_Fit.png','Actual blockout polygons at 32px/world unit; diagram only, no final background export.')]:page+=f'<div class="scroll"><figure><img src="Previews/{path}"><figcaption>{caption}</figcaption></figure></div>'
page+='<h2>Native capture composites</h2><p>Original machinery, player, pickups, shots, gates and HUD pixels are retained. Only the temporary flat deck/wall colors change. Retained translucent UI blends and effects limit material/sorting conclusions. The bottom review label is the only annotation added to each 480×270 preview.</p><div class="scroll"><div class="grid">'
for r in previews:
    caution=' <b>Partial-composite limit:</b> gray warning/shield blend retains old blockout color; this is NOT a new deck band or final appearance.' if r['id']=='Station_Warning' else ''
    page+=f'<figure><img width="480" height="270" src="{r["file"]}"><figcaption>{r["id"]}: offline replacement on {html.escape(r["reference"])}. Original capture remains unchanged.{caution}</figcaption></figure>'
page+='</div></div><h2>Reuse audit</h2><p>Existing bright wall panels were inspected before authoring; their bevels, machinery, damage/hazard markings and physical widths do not fit the quiet 12px/16px trial. Approved hulls, state art and machinery remain reused, not redrawn.</p><div class="scroll"><img src="Evidence/existing_wall_audit.png"></div></html>'
(OUT/'REVIEW.html').write_text(page,encoding='utf-8')
print('Created 8 capture-preserving 480x270 art mockups, contact, native seams and geometry fit.')
for p in previews:print(p['id'],'origin',p['rootPixel'],'registration',round(p['flatGeometryRegistrationMatch'],5))
