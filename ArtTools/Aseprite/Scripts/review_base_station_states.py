"""Offline native-size mockups from saved renderer transforms, never Play Mode evidence."""
import sys
sys.dont_write_bytecode = True
from pathlib import Path
import json
import math
import re
import html
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT/'ArtTools/Aseprite/Output/42_BaseStationStates'
PRE = OUT/'Previews'
PRE.mkdir(exist_ok=True)
layouts = json.loads((OUT/'Evidence/saved_layout_inventory.json').read_text(encoding='utf-8'))
manifest = json.loads((OUT/'asset_manifest.json').read_text(encoding='utf-8'))
assert not any(r['id']=='station_front_service_floor' for r in manifest['assets']), 'Initial review is frozen. Use review_station_service_floor.py for the service addendum.'
FONT = ImageFont.load_default(size=9)
SMALL = ImageFont.load_default(size=8)
NN = Image.Resampling.NEAREST
INK = '#D6DEDA'
provenance = []

def load(path):
    return Image.open(ROOT/path).convert('RGBA')

def text(im, xy, msg, color=INK, small=False):
    d = ImageDraw.Draw(im);d.fontmode = '1'
    d.text(xy,msg,font=SMALL if small else FONT,fill=color)

def sprite_file(path, fileid=None):
    im=load(path)
    if fileid is None: return im
    meta=(ROOT/(path+'.meta')).read_text(encoding='utf-8-sig')
    for block in re.split(r'    - serializedVersion:', meta.split('  spriteSheet:')[-1])[1:]:
        if re.search(r'internalID:\s*'+str(fileid)+r'\b',block):
            rect=re.search(r'      rect:\n(.*?)(?=\n      \S)',block,re.S)
            if rect:
                nums={k:int(v) for k,v in re.findall(r'(x|y|width|height): (\d+)',rect[1])}
                x,y,w,h=[nums[k] for k in ('x','y','width','height')]
                return im.crop((x,im.height-y-h,x+w,im.height-y))
    return im

def transformed(row, replacement=None):
    im=replacement or sprite_file(row['sprite'],row.get('spriteFileID'))
    size=tuple(max(1,round(im.size[i]/row['ppu']*abs(row['scale'][i])*32)) for i in (0,1))
    im=im.resize(size,NN)
    if (row['scale'][0]<0)^row.get('flipX',False): im=ImageOps.mirror(im)
    if (row['scale'][1]<0)^row.get('flipY',False): im=ImageOps.flip(im)
    if abs(row['angle'])>.001: im=im.rotate(math.degrees(row['angle']),resample=NN,expand=True)
    return im

def point(world,cam): return (round(240+(world[0]-cam[0])*32),round(135-(world[1]-cam[1])*32))

def stamp(im, sp, center):
    im.alpha_composite(sp,(round(center[0]-sp.width/2),round(center[1]-sp.height/2)))

def native_scene(layout,cam,replace=None,hide=()):
    im=Image.new('RGBA',(480,270),'#080E16')
    # Unmodified native space crop from the inspected earlier local capture.
    sky=load('Logs/EnemyRoster/Rendered/13-base-security-off.png').crop((364,0,480,270))
    for x in range(0,480,116): im.alpha_composite(sky,(x,0))
    for row in sorted(layout['components'],key=lambda r:r.get('sortingOrder',0)):
        if row['type']!=212 or not row.get('sprite') or not row.get('active',True) or not row.get('enabled',True):continue
        if any(h in row['path'] for h in hide):continue
        if Path(row['sprite']).suffix.lower()!='.png':continue
        substitute=(replace or {}).get(row['path'])
        sp=transformed(row,substitute)
        stamp(im,sp,point(row['rootRelativeWorld'],cam))
    return im

def asset(id): return Image.open(OUT/'Exports'/(id+'.png')).convert('RGBA')

def label_frame(im,title,footer):
    d=ImageDraw.Draw(im);d.rectangle((0,0,479,15),fill='#111820');d.rectangle((0,247,479,269),fill='#111820')
    text(im,(6,3),'MOCKUP / '+title)
    text(im,(6,250),footer,small=True)
    text(im,(6,260),'480x270 / 32 screen px per world unit / offline, not Play Mode',small=True)

def save(im,name,notes):
    assert im.size==(480,270)
    im.convert('RGB').save(PRE/name)
    provenance.append(dict(file=name,label='MOCKUP',dimensions=[480,270],notes=notes))

# These actors are copied from current runtime art, including the saved +25% player transform.
player=sprite_file('Assets/Space Kit/Player/MuchineGun.png',-1300307241)
player=player.resize((round(player.width*.45),round(player.height*.45)),NN)
projectile=sprite_file('Assets/Art/ApprovedIntegration/PlayerReadability/Shot_Player_MachineGun_Flying.png',-1461676572)
assert max(player.size)<100 and max(projectile.size)<=32, 'Unexpected sprite-sheet extraction'
cargo=load('ArtTools/Aseprite/Output/13_RaiderBase/raider_storage_active.png').resize((16,16),NN)

def actors(im,xy=(240,204)):
    stamp(im,player,xy)
    stamp(im,projectile,(xy[0]+28,xy[1]-16))
    # Cargo test uses existing artwork as a conservative 16px carried silhouette, not a new pickup asset.
    stamp(im,cargo,(xy[0]-27,xy[1]+1))
    d=ImageDraw.Draw(im);d.rectangle((xy[0]-65,xy[1]+17,xy[0]+65,xy[1]+31),fill='#171E25')
    text(im,(xy[0]-57,xy[1]+20),'[LOCALIZED UI PROMPT]',small=True)

shop=layouts[0]
hull=next(r for r in shop['components'] if r.get('sprite','') and r['sprite'].endswith('/NeutralShop.png'))
for hostile in (False,True):
    replace={hull['path']:asset('station_hostile_shield_intact') if hostile else load('ArtTools/Aseprite/Output/12_SalvageTradingStation/salvage_trading_station_shield_active.png')}
    cam=(0,-1.0);im=native_scene(shop,cam,replace)
    actors(im,point((.032,-1.95),cam))
    text(im,(13,31),'Current hull: 71.23px canvas',small=True)
    text(im,(13,43),'South approach / no service-floor export',small=True)
    label_frame(im,'STATION / HOSTILE + INTACT SHIELD' if hostile else 'STATION / SERVICE AVAILABLE + INTACT SHIELD','Saved hull / approach proportions. Service footprint is awaiting developer layout.')
    save(im,'Station_'+('Hostile' if hostile else 'Available')+'_480x270.png',dict(layout=shop['prefab'],cameraRootRelative=cam,shield='Approved source pose reused',serviceArea='Not drawn; dimensions unapproved',arrivalWorldOffset=[.032,-2.682005],actorWorldOffset=[.032,-1.95],actorPlacement='Art sample 0.732 world units north of arrival, nearer the interaction box. Localized prompt is an illustrative UI placeholder, not a reachability result.'))

base=layouts[1]
prison=next(r for r in base['components'] if r['type']==212 and r['path'].endswith('/NPC Prison Machine'))
power=next(r for r in base['components'] if r['type']==212 and r['path'].endswith('/FIXED_MUCHINE'))
for protected in (True,False):
    cam=tuple(prison['rootRelativeWorld']);im=native_scene(base,cam)
    stamp(im,transformed(prison,asset('base_prison_'+('protected' if protected else 'vulnerable')+'_overlay')),point(cam,cam))
    badge=asset('portal_route_available' if protected else 'portal_route_unavailable').resize((16,16),NN)
    stamp(im,badge,(300,107))
    actors(im,(240,207))
    label_frame(im,'PRISON / '+('PROTECTED - ROUTE AVAILABLE' if protected else 'VULNERABLE - ROUTE UNAVAILABLE'),'Prison stays intact until rescue. Independent route badge; no prison gate exists.')
    save(im,'Prison_'+('Protected' if protected else 'Vulnerable')+'_480x270.png',dict(layout=base['prefab'],cameraRootRelative=cam,prisonCanvas=98.304,overlayTransform='Exact bound prison renderer',routeBadge='Proposed presentation-only sidecar +1.875,+0.875 world; 16px canvas; independent of protection',floor='Only saved SpriteRenderers reconstructed; generated floor/particles are omitted'))
    # Bright native reference: same unchanged prison art; badge/overlay/caption only are composited.
    bright=load('Logs/EnemyRoster/Rendered/12-base-powered-prison.png')
    stamp(bright,transformed(prison,asset('base_prison_'+('protected' if protected else 'vulnerable')+'_overlay')),(240,135))
    stamp(bright,badge,(300,107))
    label_frame(bright,'PRISON / '+('PROTECTED' if protected else 'VULNERABLE')+' / BRIGHT REFERENCE','Earlier local capture under art overlays. Background state is not new runtime evidence.')
    save(bright,'Prison_'+('Protected' if protected else 'Vulnerable')+'_Bright_480x270.png',dict(background='Logs/EnemyRoster/Rendered/12-base-powered-prison.png',editedAreas='Prison overlay, route badge and captions',limitation='Historical reference capture; existing background power links are not a new offline-state capture'))

for online in (True,False):
    cam=(5.327,-7.158);hide=() if online else ('/FIXED_MUCHINE/VisualRoot',)
    im=native_scene(base,cam,hide=hide)
    stamp(im,transformed(power,asset('base_power_'+('energized' if online else 'offline')+'_overlay')),point(power['rootRelativeWorld'],cam))
    actors(im,(215,214))
    label_frame(im,'POWER / '+('ENERGIZED' if online else 'OFFLINE'),'Existing parent and offset child retained. Offline mockup hides energized child only.')
    save(im,'Power_'+('Energized' if online else 'Offline')+'_480x270.png',dict(layout=base['prefab'],cameraRootRelative=cam,powerOwnerCanvas=61.44,energizedChildCanvas=81.92,rotationDegrees=90,offlineVisibility='Developer must bind existing energized child to power state; no Unity changes made',guardSemantics='No mobile guard is removed or marked safe'))

# Cross combinations show that prison protection and destination viability are independent.
for protected,available in ((True,False),(False,True)):
    cam=tuple(prison['rootRelativeWorld']);im=native_scene(base,cam)
    stamp(im,transformed(prison,asset('base_prison_'+('protected' if protected else 'vulnerable')+'_overlay')),point(cam,cam))
    stamp(im,asset('portal_route_'+('available' if available else 'unavailable')).resize((16,16),NN),(300,107))
    actors(im,(240,207))
    state=('Protected_RouteUnavailable' if protected else 'Vulnerable_RouteAvailable')
    label_frame(im,'PRISON / '+('PROTECTED - ROUTE UNAVAILABLE' if protected else 'VULNERABLE - ROUTE AVAILABLE'),'Destination viability is independent of security state. Neither badge rescues the NPC.')
    save(im,'Prison_'+state+'_480x270.png',dict(layout=base['prefab'],cameraRootRelative=cam,protection=protected,destinationViable=available,purpose='Cross-state independence before rescue; not a promise of immediate portal use'))

spawn=(-.768,-.122)
portal=next(r for r in layouts[2]['components'] if r['type']==212)
for available in (True,False):
    im=native_scene(base,spawn)
    if available:stamp(im,transformed(portal),point(spawn,spawn))
    stamp(im,asset('portal_route_'+('available' if available else 'unavailable')).resize((16,16),NN),(268,117))
    actors(im,(240,203))
    label_frame(im,'PORTAL / '+('VALID ROUTE + READY' if available else 'DESTINATION UNAVAILABLE'),'Sidecar marks route status; localized UI supplies reason. No new portal VFX.')
    save(im,'Portal_'+('Available' if available else 'Unavailable')+'_480x270.png',dict(layout=base['prefab'],cameraRootRelative=spawn,existingPortalCanvas=32,routeBadgeCanvas=16,badgeWorldOffset=[.875,.5625],unavailablePortal='Ready-travel art omitted in mockup; developer must bind eligibility and interaction together',runtimeState='Conditional illustration of approved behavior, not current implementation proof'))

# Grayscale and real-size comparison separates visual state reading from color.
im=Image.new('RGBA',(480,270),'#111820')
items=[('Station / intact shield',load('ArtTools/Aseprite/Output/12_SalvageTradingStation/salvage_trading_station_shield_active.png'),asset('station_hostile_shield_intact'),71),('Power / overlay',asset('base_power_energized_overlay'),asset('base_power_offline_overlay'),61),('Prison / overlay',asset('base_prison_protected_overlay'),asset('base_prison_vulnerable_overlay'),98),('Route / badge',asset('portal_route_available'),asset('portal_route_unavailable'),16)]
for i,(title,a,b,size) in enumerate(items):
    x=9+i*117;text(im,(x,28),title,small=True)
    for j,sp in enumerate((a,b)):
        if i==1:
            body=load('ArtTools/Aseprite/Output/13_RaiderBase/raider_power_node_'+('active' if j==0 else 'normal')+'.png');body.alpha_composite(sp);sp=body
        if i==2:
            body=load('Assets/Space Kit/Walls/DIx2.png');body.alpha_composite(sp);sp=body
        grey=ImageOps.grayscale(sp).convert('RGBA');grey.putalpha(sp.getchannel('A'))
        stamp(im,grey.resize((size,size),NN),(x+52,99+j*99))
label_frame(im,'STATE SYMBOLS / GRAYSCALE / REAL DISPLAY SIZES','No color-only distinctions. Station 71px; power 61px; prison 98px; badge 16px.')
save(im,'State_Shapes_Grayscale_480x270.png',dict(displaySizes=[71,61,98,16],purpose='Shape reading, no runtime claim'))

# Overlap stress mockup: actors are rendered above the new indicator, and the prompt is separate UI.
im=load('Logs/EnemyRoster/Rendered/12-base-powered-prison.png')
stamp(im,transformed(prison,asset('base_prison_protected_overlay')),(240,135))
stamp(im,player,(240,95));stamp(im,projectile,(267,92));stamp(im,cargo,(212,94))
ImageDraw.Draw(im).rectangle((16,195,466,237),fill='#171E25')
text(im,(22,199),'Player uses current +25% transform (net 0.45).',small=True)
text(im,(22,211),'Projectile is current MG sprite. Cargo is a 16px silhouette probe.',small=True)
text(im,(22,223),'Foreground ordering is a handoff requirement, not a Unity result.',small=True)
label_frame(im,'OVERLAP STRESS / ACTORS ABOVE INDICATOR','Prompts stay in UI. Indicator may be occluded by actors; it must not cover them.')
save(im,'Actor_Overlap_480x270.png',dict(background='Logs/EnemyRoster/Rendered/12-base-powered-prison.png',playerSource='Assets/Space Kit/Player/MuchineGun.png#-1300307241',playerNetScale=.45,playerSpritePixels=list(player.size),projectileSource='Assets/Art/ApprovedIntegration/PlayerReadability/Shot_Player_MachineGun_Flying.png#-1461676572',cargo='Existing storage art scaled to a conservative 16px test silhouette, not a production pickup',sorting='Deliberately composed below actors; developer must validate actual render order'))

(OUT/'preview_manifest.json').write_text(json.dumps(provenance,indent=2),encoding='utf-8')
cards=''.join('<figure><img width="480" height="270" src="Previews/'+html.escape(r['file'])+'"><figcaption>'+html.escape(r['file'])+'</figcaption></figure>' for r in provenance)
assets=''.join('<tr><td>'+html.escape(r['id'])+'</td><td>'+str(r['width'])+'x'+str(r['height'])+'</td><td><a href="'+r['source']+'">Editable</a> / <a href="'+r['export']+'">PNG</a></td><td>'+html.escape(r['description'])+'</td></tr>' for r in manifest['assets'])
(OUT/'REVIEW.html').write_text('<!doctype html><meta charset="utf-8"><title>VOID SCRAPPER - State Art Review</title><style>body{background:#101820;color:#d6deda;font:15px system-ui;max-width:1140px;margin:32px auto}h1{font-size:26px}a{color:#64cdd9}table{border-collapse:collapse}td,th{padding:10px;border-bottom:1px solid #303941;text-align:left}figure{margin:16px 0}img{image-rendering:pixelated;border:1px solid #515f67}main{display:grid;grid-template-columns:1fr 1fr;gap:16px}figcaption{font-size:12px;color:#adb9b7}p{line-height:1.6}.flag{border-left:4px solid #e9913c;padding:12px;background:#171e25}</style><h1>Raider Base / Trading Station: additive state art</h1><p class="flag">Seven static sources + exports. Service-floor marking is BLOCKED by undefined developer dimensions. Portal availability binding is BLOCKED by missing runtime eligibility enforcement. All images below are labeled offline MOCKUPS, not new Play Mode captures.</p><p><a href="HANDOFF.txt">English handoff</a> · <a href="runtime_state_map.json">State/placement map</a> · <a href="validation.json">Pixel validation</a> · <a href="preview_manifest.json">Preview provenance</a></p><p>Images are displayed at native 480x270. Saved transform/import proportions are retained. Renderer-only reconstructions omit generated floor, particles, motion and live UI. Bright references reuse older local captures. Actor ordering is illustrative and requires Unity validation.</p><table><tr><th>Asset</th><th>Canvas</th><th>Files</th><th>Meaning</th></tr>'+assets+'</table><main>'+cards+'</main>',encoding='utf-8')
print('Created',len(provenance),'native 480x270 labeled mockups; player sample',player.size,'projectile',projectile.size)
