"""Append only service-floor mockups and handoff metadata; preserve existing state art."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import ast
import json
import math
import re
import hashlib
from PIL import Image,ImageDraw,ImageFont,ImageOps
from audit_base_station_art import inspect_prefab

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'ArtTools/Aseprite/Output/42_BaseStationStates'
PRE=OUT/'Previews'
NN=Image.Resampling.NEAREST
FONT=ImageFont.load_default(size=9);SMALL=ImageFont.load_default(size=8);INK='#D6DEDA'
# Reuse existing pure renderer helpers without rerunning or overwriting the 14 prior mockups.
tree=ast.parse((Path(__file__).parent/'review_base_station_states.py').read_text(encoding='utf-8'))
helper_names={'load','text','sprite_file','transformed','point','stamp'}
exec(compile(ast.Module(body=[n for n in tree.body if isinstance(n,ast.FunctionDef) and n.name in helper_names],type_ignores=[]),'review_helpers','exec'))
metas={}
for p in (ROOT/'Assets').rglob('*.meta'):
    m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig',errors='replace'),re.M)
    if m:metas[m[1]]=p
layout=inspect_prefab(ROOT/'Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab',metas)
(OUT/'Evidence/service_saved_layout.json').write_text(json.dumps(layout,indent=2),encoding='utf-8')
assert layout['root']['scale'][:2]==[.7,.7]
cam=(0,-1.125)
world=(.032,-2.682005)
paint=load('ArtTools/Aseprite/Output/42_BaseStationStates/Exports/station_front_service_floor.png')
player=sprite_file('Assets/Space Kit/Player/MuchineGun.png',-1300307241).resize((14,14),NN)
bullet=sprite_file('Assets/Art/ApprovedIntegration/PlayerReadability/Shot_Player_MachineGun_Flying.png',-1461676572)
cargo=load('ArtTools/Aseprite/Output/13_RaiderBase/raider_storage_active.png').resize((16,16),NN)
previews=[]
for mode in ('Dark','Bright','Overlap'):
    im=Image.new('RGBA',(480,270),'#080E16')
    if mode=='Bright':
        # A native tile crop used only as a visibility stress background, not new floor art.
        tile=load('Logs/EnemyRoster/Rendered/12-base-powered-prison.png').crop((336,100,368,132))
        for y in range(0,270,32):
            for x in range(0,480,32):im.alpha_composite(tile,(x,y))
    else:
        sky=load('Logs/EnemyRoster/Rendered/13-base-security-off.png').crop((364,0,480,270))
        for x in range(0,480,116):im.alpha_composite(sky,(x,0))
    stamp(im,paint,point(world,cam))
    for row in sorted(layout['components'],key=lambda r:r.get('sortingOrder',0)):
        if row['type']!=212 or not row.get('sprite') or not row.get('active',True) or not row.get('enabled',True):continue
        if Path(row['sprite']).suffix.lower()!='.png':continue
        stamp(im,transformed(row),point(row['rootRelativeWorld'],cam))
    center=point(world,cam)
    if mode=='Overlap':
        stamp(im,player,(center[0],center[1]-24))
        stamp(im,bullet,(center[0]-46,center[1]))
        stamp(im,cargo,(center[0]+42,center[1]+26))
    else:
        stamp(im,player,center)
        stamp(im,bullet,(center[0]+22,center[1]-8))
        stamp(im,cargo,(center[0]-26,center[1]+1))
    d=ImageDraw.Draw(im);d.rectangle((176,226,306,239),fill='#171E25')
    text(im,(184,229),'[LOCALIZED SERVICE UI]',small=True)
    d.rectangle((0,0,479,16),fill='#111820');d.rectangle((0,247,479,269),fill='#111820')
    text(im,(6,4),'MOCKUP / SERVICE FLOOR / '+mode.upper()+' / 3 x 2 WORLD UNITS')
    text(im,(6,250),'96x64 at PPU32. Open south; no docking target. Preview only, not Play Mode.',small=True)
    text(im,(6,260),'Saved station proportions; '+('bright tile is a visibility reference.' if mode=='Bright' else 'floor centered on the existing arrival anchor.'),small=True)
    name='Service_Floor_'+mode+'_480x270.png'
    im.convert('RGB').save(PRE/name)
    previews.append(dict(file=name,dimensions=[480,270],label='MOCKUP',cameraRootRelative=cam,serviceWorldCenter=world,serviceWorldSize=[3,2],serviceCanvasPixels=[96,64],stationCanvasPixels=71.232,playerCanvasPixels=[14,14],foregroundOrder='Illustrative composition only; developer must validate Unity sorting',background='Earlier native floor tile crop for contrast stress' if mode=='Bright' else 'Earlier native space crop',limitation='No new Play Mode capture, reachable-area test or live prompt validation. Cargo is a conservative existing-art silhouette probe.'))
(OUT/'service_preview_manifest.json').write_text(json.dumps(previews,indent=2),encoding='utf-8')
state=json.loads((OUT/'runtime_state_map.json').read_text(encoding='utf-8'))
entry=dict(id='station_front_service_floor',source='Sources/station_front_service_floor.aseprite',export='Exports/station_front_service_floor.png',width=96,height=64,anchor=[48,32],owner='ShopStructure / developer service-area presentation',state='Front service area; developer maps visibility to service availability independently of shield health',prefab='Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab',parent='Direct station-root child, not bobbing Visual',localPosition=[.045714423,-3.8314352,0],localScale=[1.42857143,1.42857143,1],expectedImportPPU=32,pivot=[.5,.5],worldCenterRelativeToStation=[.032,-2.682005],worldSize=[3,2],nativeCanvasPixels=[96,64],outerExtentMeaning='Usable player-center boundary, no collider authored',sorting='Floor below actors, projectiles, pickups/cargo and prompts. Developer chooses/validates existing floor layer and order.',quietCenterPixels=[20,20,76,52],openSouthPixels=[12,52,84,64],animation=False,placementStatus='Developer contract supplied after initial handoff; art prepared against that contract')
state['assets']=[r for r in state['assets'] if r['id']!=entry['id']]+[entry]
state['status']='Eight static art assets delivered; Unity integration/validation owned by developer'
state['serviceArea']=dict(status='ART DELIVERED against developer-supplied dimensions',developerThread='01a11004-2a89-79d0-b86d-a8d81a8d41ac',worldSize=[3,2],centerAnchor='Saved PortalArrivalPoint',noColliders=True,remaining='Developer confirms runtime reachability, availability visibility and sorting in Play Mode')
(OUT/'runtime_state_map.json').write_text(json.dumps(state,indent=2),encoding='utf-8')
hashes=json.loads((OUT/'asset_hashes.json').read_text(encoding='utf-8'))
for p in [OUT/entry['source'],OUT/entry['export']]:hashes[p.relative_to(OUT).as_posix()]=hashlib.sha256(p.read_bytes()).hexdigest()
(OUT/'asset_hashes.json').write_text(json.dumps(hashes,indent=2),encoding='utf-8')
page=(OUT/'REVIEW.html').read_text(encoding='utf-8')
page=page.replace('Seven static sources + exports. Service-floor marking is BLOCKED by undefined developer dimensions.','Eight static sources + exports. Service-floor art is delivered against the subsequent developer dimension contract.')
page=page.replace('Portal availability binding is BLOCKED by missing runtime eligibility enforcement.','Portal binding and destination eligibility require implementation-owner verification.')
if 'SERVICE FLOOR ADDENDUM' not in page:
    new='<h2>SERVICE FLOOR ADDENDUM</h2><p><a href="SERVICE_FLOOR_HANDOFF.txt">Developer contract and validation</a> · <a href="Sources/station_front_service_floor.aseprite">Editable source</a> · <a href="Exports/station_front_service_floor.png">Transparent PNG</a></p><p>96x64 at PPU32, 3x2 world units. Centered on PortalArrivalPoint. Local scale 1.42857143 under the 0.7 station root. Original 14 mockups below are retained as the earlier state-art review; their service-area pending captions are historical.</p><main>'
    new+=''.join('<figure><img width="480" height="270" src="Previews/'+p['file']+'"><figcaption>'+p['file']+'</figcaption></figure>' for p in previews)+'</main>'
    page=page.replace('<table><tr><th>Asset</th>',new+'<table><tr><th>Asset</th>',1)
(OUT/'REVIEW.html').write_text(page,encoding='utf-8')
print('Added three 480x270 service mockups and precise state/scale map; prior state art/previews untouched.')
