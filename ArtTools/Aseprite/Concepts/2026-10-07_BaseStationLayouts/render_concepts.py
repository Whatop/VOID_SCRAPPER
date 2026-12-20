"""Offline composition study. Writes only this concept folder; no Unity authoring."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import ast, json, math, html, shutil, hashlib, re
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
NN=Image.Resampling.NEAREST
FONT=ImageFont.load_default(size=9); SMALL=ImageFont.load_default(size=8)
INK='#D6DEDA'
tree=ast.parse((ROOT/'ArtTools/Aseprite/Scripts/review_base_station_states.py').read_text(encoding='utf-8'))
exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef) and n.name in {'load','text','sprite_file','stamp'}],type_ignores=[]),'read_only_image_helpers','exec'))
for directory in ['Previews','Overviews','References','Evidence']:(OUT/directory).mkdir(exist_ok=True)
P12='ArtTools/Aseprite/Output/12_SalvageTradingStation/'
P13='ArtTools/Aseprite/Output/13_RaiderBase/'
P42='ArtTools/Aseprite/Output/42_BaseStationStates/Exports/'

def module(id,kind,xy,size,source,**kw):
    return dict(id=id,kind=kind,center=xy,canvasWorld=size,source=source,anchor='center',**kw)
station=dict(id='station',title='CIVILIAN SERVICE HUB',rootScale=.7,envelope=[-6.5,-4.5,6.5,5.5],
    modules=[module('S','hull',[0,.5],[3,3],P12+'salvage_trading_station_shield_active.png'),
             module('F','service',[0,-2],[3,2],P42+'station_front_service_floor.png'),
             module('PA','power',[-5.75,3.75],[1.344,1.344],'Assets/Space Kit/Walls/Muchin.png'),
             module('PB','power',[5.75,3.75],[1.344,1.344],'Assets/Space Kit/Walls/Muchin.png')],
    decks=[dict(id='central',polygon=[[-2,-3.25],[2,-3.25],[2.75,-2.5],[2.75,1.5],[1.75,2.5],[-1.75,2.5],[-2.75,1.5],[-2.75,-2.5]]),
           dict(id='west',polygon=[[-6.5,-.75],[-4.5,-.75],[-4.5,2.75],[-3,3.5],[-3,4.75],[-6.5,4.75]]),
           dict(id='east',polygon=[[6.5,-.75],[4.5,-.75],[4.5,2.75],[3,3.5],[3,4.75],[6.5,4.75]])],
    walls=[[-6.5,4.875,-4.75,5.25],[4.75,4.875,6.5,5.25],[-6.5,1,-6.125,2.25],[6.125,1,6.5,2.25]],
    gates=[dict(id='SG1',a=[-6.5,2.5],b=[-6.5,3.5],group='existing shop barrier; ownership review'),
           dict(id='SG2',a=[6.5,2.5],b=[6.5,3.5],group='existing shop barrier; ownership review'),
           dict(id='SG3',a=[-4.5,4.75],b=[-3,4.75],group='existing shop barrier; ownership review'),
           dict(id='SG4',a=[3,4.75],b=[4.5,4.75],group='existing shop barrier; ownership review')],
    paths=[dict(id='APPROACH / DEPART',color='#64CDD9',points=[[-3.5,-4.25],[-2,-3.5],[0,-2]]),
           dict(id='DEPART',color='#64CDD9',points=[[0,-2],[2,-3.5],[3.5,-4.25]])],
    openings=[dict(id='Front',rect=[-2,-4.5,2,-3.25],width=4),dict(id='West bypass',rect=[-4.5,-3.5,-2.75,1.5],width=1.75),dict(id='East bypass',rect=[2.75,-3.5,4.5,1.5],width=1.75)],
    portalArrival=[0,-2],serviceSize=[3,2],mapReservation=[28,28],
    notes=['Two power groups, six candidate turret slots. Runtime still selects 4/5/6/6; this is one shared composition.',
           'Service remains a 3x2 player-center rectangle. No direction, parking angle or new collision threshold.',
           'Four existing station barriers shown outboard as proposals; state ownership and collision migration need review.'])
for group,positions in [('A',[[-5.25,0],[-5.25,2],[-3.75,4]]),('B',[[5.25,0],[5.25,2],[3.75,4]])]:
    for i,xy in enumerate(positions):station['modules'].append(module(f'{group}{i}','turret',xy,[.68,.68],P13+'raider_turret_active.png',presence='existing regional count/order',group=group))
base=dict(id='base',title='SALVAGE REDOUBT',rootScale=2,envelope=[-8,-6.5,8,6.5],
    modules=[module('SEC','security',[0,-3],[2,2],P13+'raider_power_node_active.png'),
             module('CMD','command',[-.5,4.25],[2.56,2.56],P13+'raider_outpost_normal.png'),
             module('STO','storage',[-3.5,2.5],[2.5,2.5],P13+'raider_storage_normal.png'),
             module('PRI','prison',[3.5,3],[3.072,3.072],'Assets/Space Kit/Walls/DIx2.png'),
             module('POR','portal',[3.5,0],[1,1],'Assets/Space Kit/UI/portal.png'),
             module('DEP','deposit',[-3.5,-.5],[3,1.5],None),
             module('NPC','npc',[3.5,1.5],[.5,.5],None)],
    decks=[dict(id='security',polygon=[[-1.75,-4.75],[1.75,-4.75],[1.75,-2],[1,-1.5],[-1,-1.5],[-1.75,-2]]),
           dict(id='storage',polygon=[[-5.5,-1.5],[-1.75,-1.5],[-1.75,3.75],[-2.5,4.25],[-5.5,4.25]]),
           dict(id='command',polygon=[[-2,3],[-1.5,5.75],[.5,5.75],[1.25,4.75],[1.25,3]]),
           dict(id='rescue',polygon=[[1.75,-1],[5.5,-1],[5.5,4.5],[4.75,5.25],[2,5.25],[1.75,4.5]]),
           dict(id='west_bastion',polygon=[[-7.75,2.5],[-5.5,2.5],[-5.5,5.25],[-7.25,5.25],[-7.75,4.75]]),
           dict(id='east_bastion',polygon=[[5.5,2.5],[7.75,2.5],[7.75,5.25],[5.5,5.25]]),
           dict(id='sw_bastion',polygon=[[-7,-5.75],[-4.75,-5.75],[-4.75,-3.5],[-7,-3.5]]),
           dict(id='se_bastion',polygon=[[4.75,-5.75],[7,-5.75],[7,-3.5],[4.75,-3.5]])],
    walls=[[-8,-6.25,-6.75,-5.75],[-5,-6.25,-1.75,-5.75],[1.75,-6.25,5,-5.75],[6.75,-6.25,8,-5.75],
           [-8,-5.75,-7.5,-3.75],[-8,-1.25,-7.5,1],[-8,2.5,-7.5,5.25],
           [7.5,-5.75,8,-3.75],[7.5,-1.25,8,1],[7.5,2.5,8,6.25],
           [-8,5.25,-5.5,5.75],[-5.5,5.25,-5,6.25],[-5.5,5.75,-4.5,6.25],[-3,5.75,1.5,6.25],[3,5.75,8,6.25]],
    gates=[],
    paths=[dict(id='CargoRoute_Left',color='#E3B260',points=[[-9,-2.5],[-7.5,-2.5],[-5.5,-2.5],[-3.5,-.5]]),
           dict(id='CargoRouteRight',color='#9FCBC8',points=[[9,-2.5],[7.5,-2.5],[4.75,-1.375],[-3.5,-.5]]),
           dict(id='ENTRY / DEPART',color='#64CDD9',points=[[0,-7],[0,-5.25],[0,-4.25]]),
           dict(id='OPTIONAL STORAGE',color='#E3B260',points=[[-1.25,-2],[-2.25,0],[-3.5,1.5]]),
           dict(id='OPTIONAL RESCUE',color='#64CDD9',points=[[1.25,-2],[1.5,1.5],[3.5,1.5]])],
    openings=[dict(id='South always open',rect=[-1.75,-6.5,1.75,-5.5],width=3.5),
              dict(id='Cargo west always open',rect=[-8.25,-3.75,-7.25,-1.25],width=2.5),
              dict(id='Cargo east always open',rect=[7.25,-3.75,8.25,-1.25],width=2.5)],
    guards=[dict(id='G0',role='Basic',center=[-2.25,-2.25],presence='A+B'),dict(id='G1',role='Shotgun',center=[-4.75,1],presence='A+B'),dict(id='G2',role='Basic',center=[1.25,2],presence='A+B'),dict(id='G3',role='Shotgun',center=[5,1.75],presence='A only')],
    mapReservation=[28,28],baseBoundsCurrentSize=[21.46333,21.465023],baseBoundsInset=.75,
    notes=['A: 2 Basic + 2 Shotgun guards, 3 turrets. B: 2 Basic + 1 Shotgun guards, 4 turrets.',
           'Guard dots are anchors, not invented territory or range boundaries. Preserve existing controller radii/behavior.',
           'Security, storage and portal gates remain separate state owners. No prison gate.',
           'Two existing four-waypoint cargo routes return in reverse; shared apron needs congestion validation.'])
for id,xy,presence in [('TW',[-6.5,3.75],'A+B'),('TE',[6.5,3.75],'A+B'),('TSW',[-5.75,-4.5],'A+B'),('TSE',[5.75,-4.5],'B only')]:
    base['modules'].append(module(id,'turret',xy,[1.36,1.36],P13+'raider_turret_active.png',presence=presence))
for prefix,rect,group in [('ST',[-5,1,-2,4],'storage (4)'),('PT',[2.75,-.75,4.25,.75],'portal corner (4)')]:
    x0,y0,x1,y1=rect
    for i,(a,b) in enumerate([([x0,y0],[x1,y0]),([x1,y0],[x1,y1]),([x1,y1],[x0,y1]),([x0,y1],[x0,y0])]):base['gates'].append(dict(id=f'{prefix}{i}',a=a,b=b,group=group))
for i,(a,b) in enumerate([([-8,1],[-8,2.5]),([8,1],[8,2.5]),([-4.5,6],[ -3,6]),([1.5,6],[3,6]),([-6.75,-6],[-5,-6]),([5,-6],[6.75,-6])]):base['gates'].append(dict(id=f'PER{i}',a=a,b=b,group='perimeter (6)'))

views=[dict(id='Station_Arrival',layout='station',player=[-3.5,-1.5],camera=[-3.5,-1.5],state='online',prompt=None,caption='Southwest arrival; front service is one open area.'),
       dict(id='Station_Service',layout='station',player=[0,-1.75],camera=[0,-1.0],state='online',prompt='[LOCALIZED TRADE / REPAIR / MAINTENANCE UI]',caption='Inside unchanged 3x2 service footprint; 0.75u north aim lead.'),
       dict(id='Station_Hostile_Intact',layout='station',player=[0,-1.75],camera=[0,-1.0],state='hostile',prompt='[LOCALIZED SERVICE UNAVAILABLE UI]',caption='Hostility closes service; structure and shield remain intact.'),
       dict(id='Base_Arrival_A',layout='base',player=[0,-6.25],camera=[0,-5.5],state='online',variant='A',prompt=None,caption='A entry: security ahead; fixed 480x270 camera, no zoom.'),
       dict(id='Base_Security_A',layout='base',player=[0,-4.375],camera=[0,-3.625],state='online',variant='A',prompt=None,caption='Security is the first objective. Cargo lanes pass behind it.'),
       dict(id='Base_Shutdown_B',layout='base',player=[0,-1.75],camera=[0,-1],state='offline',variant='B',prompt=None,caption='B after shutdown: optional branches; surviving guards remain.'),
       dict(id='Base_Cargo_Storage',layout='base',player=[-3.5,0],camera=[-3.5,.75],state='offline',variant='A',prompt='[LOCALIZED STORAGE UI WHEN IN RANGE]',caption='Deposit apron outside storage gates; both routes converge.'),
       dict(id='Base_PreRescue_Unavailable',layout='base',player=[3.5,1.25],camera=[3.5,2],state='offline_unavailable',variant='B',prompt='[LOCALIZED DESTINATION REASON UI]',caption='Vulnerable prison + unavailable route; no operational gate.'),
       dict(id='Base_Portal_Available',layout='base',player=[3.5,-1.125],camera=[3.5,-.375],state='rescued',variant='A',prompt='[LOCALIZED PORTAL UI WHEN ELIGIBLE]',caption='Conditional ready portal; destination must still be valid.')]
data=dict(status='PROPOSED LAYOUTS / REVIEW ONLY',units='World offsets from unchanged prefab root; +Y north',camera=dict(native=[480,270],screenPixelsPerWorldUnit=32,orthographicSize=4.21875,maxAimOffset=.75),player=dict(source='Assets/Space Kit/Player/MuchineGun.png',fileID=-1300307241,netScale=.45,sourceCanvas=32,exactCanvasPixels=14.4,rasterPreviewPixels=14),layouts=[station,base],views=views,warning='Concept images are not runtime exports. Functional objects remain separate. No approved gameplay relocation or collision result.')
(OUT/'layout_proposals.json').write_text(json.dumps(data,indent=2),encoding='utf-8')

def point(p,cam,size):return (round(size[0]/2+(p[0]-cam[0])*32),round(size[1]/2-(p[1]-cam[1])*32))
def rectpx(r,cam,size):
    a=point([r[0],r[3]],cam,size);b=point([r[2],r[1]],cam,size);return [*a,*b]
def label(im,xy,s,c=INK,scale=9):
    d=ImageDraw.Draw(im);d.fontmode='1';font=ImageFont.load_default(size=scale)
    box=d.textbbox(xy,s,font=font);d.rectangle([box[0]-2,box[1]-1,box[2]+2,box[3]+1],fill='#10171F');d.text(xy,s,font=font,fill=c)
def dashed(d,a,b,color,width=1):
    length=math.dist(a,b)
    for k in range(0,round(length),9):
        p=[round(a[i]+(b[i]-a[i])*k/max(length,1)) for i in (0,1)]
        q=[round(a[i]+(b[i]-a[i])*min(k+5,length)/max(length,1)) for i in (0,1)]
        d.line([tuple(p),tuple(q)],fill=color,width=width)
def arrow(d,pts,color,width=2):
    d.line(pts,fill=color,width=width)
    a,b=pts[-2:];theta=math.atan2(b[1]-a[1],b[0]-a[0]);r=7
    d.polygon([b,(b[0]-r*math.cos(theta-.5),b[1]-r*math.sin(theta-.5)),(b[0]-r*math.cos(theta+.5),b[1]-r*math.sin(theta+.5))],fill=color)
player=sprite_file(data['player']['source'],data['player']['fileID']).resize((14,14),NN)
projectile=sprite_file('Assets/Art/ApprovedIntegration/PlayerReadability/Shot_Player_MachineGun_Flying.png',-1461676572)
guard=load('Assets/Art/ApprovedIntegration/World/PF_Enemy_DefenderBasic.png').resize((22,22),NN)
background_sources=['ArtTools/Aseprite/Output/35_FarSpace/BG_FarSpace.png','ArtTools/Aseprite/Output/36_MidDistanceSpace/BG_MidDistanceSpace.png','ArtTools/Aseprite/Output/37_NearDebris/BG_NearDebris.png']
background_layers=[load(p) for p in background_sources]
coverage={}

def render(layout,cam,size=(480,270),state='online',variant='A',diagram=False,show_ids=False):
    im=Image.new('RGBA',size,'#080E16')
    if not diagram:
        # Reuse approved background pixels at 1:1 for representative static context.
        # This does not reconstruct region tint, parallax phase or animated runtime blending.
        for layer in background_layers:
            for y in range(0,size[1],layer.height):
                for x in range(0,size[0],layer.width):im.alpha_composite(layer,(x,y))
    d=ImageDraw.Draw(im)
    for deck in layout['decks']:
        pts=[point(p,cam,size) for p in deck['polygon']]
        d.polygon(pts,fill='#171E25',outline='#303941',width=2)
        if not diagram:
            for x,y in pts[::2]:d.rectangle((x+4,y+4,x+5,y+5),fill='#515F67')
    for n,wall in enumerate(layout['walls']):
        r=rectpx(wall,cam,size);d.rectangle(r,fill='#303941',outline='#515F67',width=2)
        x0,y0,x1,y1=r
        if x1-x0>y1-y0:
            d.rectangle([x0+4,y0+2,min(x1-2,x0+14),y0+4],fill='#B84445' if layout['id']=='base' else '#508C91')
        else:d.rectangle([x0+2,y0+4,x0+4,min(y1-2,y0+14)],fill='#B84445' if layout['id']=='base' else '#508C91')
    online=state in ('online','hostile')
    for gate in layout['gates']:
        a,b=[point(gate[k],cam,size) for k in ('a','b')]
        d.line([a,b],fill='#264C52',width=4)
        if online:d.line([a,b],fill='#64CDD9',width=1)
        for p in (a,b):d.rectangle([p[0]-2,p[1]-2,p[0]+2,p[1]+2],fill='#515F67')
    for m in layout['modules']:
        if m.get('presence')=='B only' and variant=='A' and not diagram:continue
        pos=point(m['center'],cam,size);source=m['source'];kind=m['kind']
        if kind=='service' and state=='hostile':continue
        if kind=='portal' and state!='rescued':source=None
        if kind=='prison' and state=='rescued':source=None
        if kind=='hull' and state=='hostile':source=P42+'station_hostile_shield_intact.png'
        if kind=='security' and not online:source=P13+'raider_power_node_normal.png'
        if kind=='storage' and not online:source=P13+'raider_storage_active.png'
        if kind=='turret' and not online:source=P13+'raider_turret_normal.png'
        if kind=='deposit':
            r=rectpx([m['center'][0]-1.5,m['center'][1]-.75,m['center'][0]+1.5,m['center'][1]+.75],cam,size)
            if diagram:
                d.rectangle(r,outline='#E3B260',width=2);label(im,(r[0]+4,r[3]-13),'DEP / SHARED APRON','#E3B260')
            continue
        if source:
            sp=load(source);target=tuple(round(v*32) for v in m['canvasWorld'])
            if kind=='security':sp.alpha_composite(load(P42+'base_power_'+('energized' if online else 'offline')+'_overlay.png'))
            if kind=='prison':sp.alpha_composite(load(P42+'base_prison_'+('protected' if online else 'vulnerable')+'_overlay.png'))
            stamp(im,sp.resize(target,NN),pos)
        if kind=='prison' and state!='rescued':
            badge=load(P42+'portal_route_'+('unavailable' if state.endswith('unavailable') else 'available')+'.png').resize((16,16),NN)
            stamp(im,badge,point([m['center'][0]+1.875,m['center'][1]+.875],cam,size))
        if kind=='portal' and state=='rescued':stamp(im,load(P42+'portal_route_available.png').resize((16,16),NN),point([m['center'][0]+.875,m['center'][1]+.5625],cam,size))
        if show_ids or diagram:
            suffix=' B' if m.get('presence')=='B only' else ''
            label(im,(pos[0]-10,pos[1]-round(m['canvasWorld'][1]*16)-11),m['id']+suffix,'#E3B260' if kind in ('security','service') else INK)
    if layout['id']=='base':
        for g in layout['guards']:
            if g['presence']=='A only' and variant=='B' and not diagram:continue
            p=point(g['center'],cam,size)
            if diagram:
                d.ellipse([p[0]-6,p[1]-6,p[0]+6,p[1]+6],outline='#ED7563',width=2);label(im,(p[0]+7,p[1]-6),g['id']+' '+g['role']+(' (A)' if g['presence']=='A only' else ''),'#ED7563')
            else:stamp(im,guard,p)
    if diagram:
        for path in layout['paths']:
            pts=[point(p,cam,size) for p in path['points']];arrow(d,pts,path['color'])
            if not path['id'].startswith('OPTIONAL'):label(im,(pts[0][0]+5,pts[0][1]+7),path['id'],path['color'])
        for opening in layout['openings']:
            r=rectpx(opening['rect'],cam,size)
            for a,b in [((r[0],r[1]),(r[2],r[1])),((r[2],r[1]),(r[2],r[3])),((r[2],r[3]),(r[0],r[3])),((r[0],r[3]),(r[0],r[1]))]:dashed(d,a,b,'#508C91')
        r=rectpx(layout['envelope'],cam,size)
        for a,b in [((r[0],r[1]),(r[2],r[1])),((r[2],r[1]),(r[2],r[3])),((r[2],r[3]),(r[0],r[3])),((r[0],r[3]),(r[0],r[1]))]:dashed(d,a,b,'#515F67')
    return im

previews=[]
for view in views:
    layout=station if view['layout']=='station' else base
    im=render(layout,view['camera'],state=view['state'],variant=view.get('variant','A'))
    p=point(view['player'],view['camera'],im.size);stamp(im,player,p)
    # Current projectile and small cargo silhouette are explicit overlap probes, not new assets.
    stamp(im,projectile,(p[0]+31,p[1]-8))
    if view['id']=='Base_Cargo_Storage':stamp(im,load(P13+'raider_storage_active.png').resize((16,16),NN),(p[0]-24,p[1]+1))
    if view['prompt']:label(im,(max(6,p[0]-119),min(219,p[1]+21)),view['prompt'],scale=8)
    d=ImageDraw.Draw(im);d.rectangle([0,0,479,15],fill='#10171F');d.rectangle([0,244,479,269],fill='#10171F')
    text(im,(5,3),'PROPOSED MOCKUP / '+view['id'].replace('_',' ').upper(),small=True)
    text(im,(5,247),view['caption'],small=True)
    text(im,(5,258),'480x270 / 32px per unit / player 14.4px -> 14px raster / not Play Mode',small=True)
    name=view['id']+'_480x270.png';im.convert('RGB').save(OUT/'Previews'/name)
    previews.append(dict(file='Previews/'+name,**view,dimensions=list(im.size),ui='Localized UI placeholders, not rendered TMP; preview title/footer occupy 41px; HUD not reconstructed',actors='Existing player and projectile; guard silhouette uses current Basic art for both roles, not a role-art redesign',backgroundSources=background_sources,background='Approved layers reused at 1:1; representative static composite, not runtime parallax/tint reconstruction'))

overviews=[]
for layout in (station,base):
    for diagram in (False,True):
        im=render(layout,[0,0],(960,720),variant='B' if diagram else 'A',diagram=diagram,show_ids=True)
        d=ImageDraw.Draw(im);label(im,(24,20),'PROPOSED LAYOUT / '+layout['title'],scale=19)
        label(im,(24,48),'FUNCTIONAL DIAGRAM' if diagram else 'COMPOSITION OVERVIEW',' #D6DEDA'.strip(),12)
        label(im,(24,68),'32 px per world unit, same scale as gameplay. Larger canvas, not a zoomed-out camera.',scale=10)
        x0,y0,x1,y1=layout['envelope'];label(im,(24,90),f'Visible envelope: {x1-x0:g} x {y1-y0:g} world units. North is up.',scale=10)
        if diagram:
            for v in [r for r in views if r['layout']==layout['id'] and ('Arrival' in r['id'] or r['id'] in ('Station_Service','Base_PreRescue_Unavailable'))]:
                cx,cy=v['camera'];r=rectpx([cx-7.5,cy-4.21875,cx+7.5,cy+4.21875],[0,0],im.size)
                # Some camera rectangles run beyond this overview by design.
                for a,b in [((r[0],r[1]),(r[2],r[1])),((r[2],r[1]),(r[2],r[3])),((r[2],r[3]),(r[0],r[3])),((r[0],r[3]),(r[0],r[1]))]:dashed(d,a,b,'#264C52')
            legend=['SOLID METAL = proposed blockers; CYAN lines = existing gate slots (closed state).',
                    'TEAL dashed openings = permanently traversable. Dark deck has no implied collision.',
                    'AMBER / PALE TEAL = cargo centerlines; return follows reverse route. Not new AI.',
                    'G0..G3 = guard anchors only. TSE exists in B only; all current roles/counts preserved.'] if layout['id']=='base' else [
                    'S = one civilian station. F = 3x2 service / arrival. PA,PB = defense power groups.',
                    'A0..A2 / B0..B2 = candidate anchors, not six guaranteed turrets in every region.',
                    'SOLID METAL = proposed blockers. CYAN gate slots retained outboard pending ownership review.',
                    'Front and side flight paths stay open. Current safe zone/reservation not silently resized.']
        else:legend=layout['notes']+['IDs are review annotations. Gates, guard positions and active poses are illustrative static states.']
        for i,s in enumerate(legend):label(im,(24,623+i*18),s,scale=11)
        name=layout['id']+('_functional' if diagram else '_composition')+'_960x720.png'
        im.convert('RGB').save(OUT/'Overviews'/name);overviews.append(dict(file='Overviews/'+name,diagram=diagram,layout=layout['id'],size=[960,720],scale=32))
    mask=Image.new('1',(round((x1-x0)*32),round((y1-y0)*32)));md=ImageDraw.Draw(mask)
    for deck in layout['decks']:md.polygon([(round((x-x0)*32),round((y1-y)*32)) for x,y in deck['polygon']],fill=1)
    covered=sum(mask.get_flattened_data())
    coverage[layout['id']]=dict(visibleEnvelopeWorldArea=(x1-x0)*(y1-y0),proposedDeckAreaWorld=covered/1024,proposedDeckCoverage=round(covered/(mask.width*mask.height),4),method='Raster union of proposed deck only at 32px/u; walls excluded. No claim of measured current floor area.')

references=[('Station_current.png','Logs/BaseStationPass/CorrectedApproach/Rendered/01-station-approach.png'),('Base_security_current.png','Logs/BaseStationPass/CorrectedApproach/Rendered/FieldBase_00-power-online.png'),('Base_rescue_current.png','Logs/BaseStationPass/CorrectedApproach/Rendered/FieldBase_01-pre-rescue-available.png'),('Base_cargo_current.png','Logs/BaseStationPass/EdgesFinal/Rendered/cargo-FieldBase_01-CargoRouteRight-deposit.png')]
for dest,src in references:shutil.copyfile(ROOT/src,OUT/'References'/dest)
(OUT/'preview_manifest.json').write_text(json.dumps(dict(mockups=previews,overviews=overviews,references=[dict(copy='References/'+d,original=s,meaning='Unmodified prior BaseStationPass capture, not new QA') for d,s in references],coverage=coverage),indent=2),encoding='utf-8')

def card(path,caption,w,h):return f'<figure><a href="{path}"><img width="{w}" height="{h}" src="{path}"></a><figcaption>{html.escape(caption)}</figcaption></figure>'
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>VOID SCRAPPER | Compound layout concepts</title><style>body{margin:32px auto;max-width:1040px;background:#0c141d;color:#d6deda;font:15px system-ui;line-height:1.65;padding:0 20px}h1{font-size:30px}h2{margin-top:42px;color:#e3b260}a{color:#64cdd9}p{max-width:900px}.flag{padding:15px;border-left:4px solid #e9913c;background:#171e25}.grid{display:grid;grid-template-columns:480px 480px;gap:24px}figure{margin:14px 0}img{image-rendering:pixelated;max-width:none;border:1px solid #303941}figcaption{font-size:12px;max-width:960px}table{border-collapse:collapse}td,th{border-bottom:1px solid #303941;padding:10px;text-align:left}details{margin:20px 0}.scroll{overflow:auto}</style>'''
page+='<h1>Trading Station & Raider Base</h1><p class="flag"><b>PROPOSED LAYOUTS — REVIEW ONLY.</b> One composition per structure. No gameplay or production Unity assets changed. Every proposed view is an offline mockup. Original BaseStationPass captures below are prior evidence, not this pass\'s Play Mode results.</p>'
page+='<p><a href="HANDOFF.txt">English production brief / risks</a> · <a href="layout_proposals.json">Editable spatial specification</a> · <a href="preview_manifest.json">Camera / asset provenance</a> · <a href="Evidence/validation.json">Validation</a></p>'
page+='<p>The station becomes a compact civilian hub with detached defense shoulders. The base becomes an asymmetric salvage redoubt with security at the entrance, storage to the west and rescue to the east. Dark, separated deck plates replace continuous bright flooring. The current player size and camera scale are retained.</p>'
for layout in (station,base):
    page+='<h2>'+layout['title']+'</h2><p>'+('One 3×2 service location, open front and lateral escape paths; two defense groups sit outboard.' if layout['id']=='station' else 'A shared layout accommodates A and B rosters. Security first; storage, rescue and departure remain choices. Both existing cargo routes reach an external deposit apron.')+'</p><div class="scroll">'
    for r in overviews:
        if r['layout']==layout['id']:page+=card(r['file'],('Annotated functional layout' if r['diagram'] else 'Composition overview')+' — 960×720 at the SAME 32 px/world unit. IDs are review labels.',960,720)
    page+='</div><p>Native views below are fixed 480×270. Scroll horizontally on narrow displays; images are never fit-to-window scaled.</p><div class="scroll"><div class="grid">'
    for r in previews:
        if r['layout']==layout['id']:page+=card(r['file'],r['caption'],480,270)
    page+='</div></div>'
page+='<h2>Current integrated evidence</h2><p>Unmodified copies of four inspected BaseStationPass frames. Their bright floor coverage, repetitive walls and dispersed targets establish the assembly problem. Some arrival-named base captures still show the station during fixture/camera transitions; they were not used as base-overview evidence.</p><div class="scroll"><div class="grid">'
for dest,src in references:page+=card('References/'+dest,src,480,270)
page+='</div></div><h2>Review boundary</h2><p>Accepting the visual direction does not approve collision, defender territory, firing-lane or travel-distance changes. The handoff identifies these dependencies. Final modular Aseprite production follows layout selection; prefab rewiring and movement/interaction verification belong to the later development pass.</p></html>'
(OUT/'REVIEW.html').write_text(page,encoding='utf-8')
print('Rendered',len(previews),'native mockups and',len(overviews),'same-scale overviews. Deck coverage:',coverage)
