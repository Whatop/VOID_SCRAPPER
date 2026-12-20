"""Record additive asset/state contract and preservation checks, without touching Unity."""
import sys
sys.dont_write_bytecode=True
from pathlib import Path
import json
import hashlib
import subprocess
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'ArtTools/Aseprite/Output/42_BaseStationStates'
def read(p):return p.read_text(encoding='utf-8')
def write(name,data): (OUT/name).write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
manifest=json.loads(read(OUT/'asset_manifest.json'))
assert not any(r['id']=='station_front_service_floor' for r in manifest['assets']), 'Initial-pass finalizer is frozen after the service addendum. Do not overwrite current state mapping.'
base=json.loads(read(OUT/'Evidence/preservation_baseline.json'))
changed=[p for p,h in base.items() if not (ROOT/p).is_file() or sha(ROOT/p)!=h]
approved={p:h for p,h in base.items() if p.startswith(('ArtTools/Aseprite/Output/12_SalvageTradingStation/','ArtTools/Aseprite/Output/13_RaiderBase/'))}
write('Evidence/approved_original_hashes.json',approved)
write('preservation_validation.json',dict(baselineFiles=len(base),unchangedFiles=len(base)-len(changed),changedOrMissing=changed,approvedPackFiles=len(approved),approvedPacksPreserved=not any(p in approved for p in changed),unityFilesChangedAgainstBaseline=[p for p in changed if p.startswith(('Assets/','Packages/','ProjectSettings/'))],sha256=True))
assert not changed, 'Pre-existing work changed. Review preservation_validation.json; do not claim full preservation.'

settings=dict(textureType='Sprite (2D and UI)',spriteMode='Single',filterMode='Point',compression='None',mipmaps=False,wrap='Clamp',alphaIsTransparency=True,meshType='Full Rect',pivot=[.5,.5],trim=False,extrude=0,maxTextureSize=128,automaticPhysicsShape=False,note='Create additive runtime assets through Unity; do not replace approved originals or their .meta/GUIDs. Camera reference is 32 screen pixels per world unit; fitted sprite import PPUs below are separate.')
maprows=[]
for r in manifest['assets']:
    row={k:r[k] for k in ('id','source','export','width','height','anchor','description')}
    id=r['id']
    if id.startswith('station'):
        row.update(owner='ShopStructure',predicate='!IsDead && IsHostile && CurrentShield > 0',prefab='Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab',anchorPath='Visual',rootRelativeWorld=[0,0],sourceKind='Revised intact-shield copy; 11 original layers preserved, two additive indicator layers',expectedImportPPU=40.25157,localScale=[1,1],effectiveWorldScale=[.7,.7],nativeCanvasPixels=[71.232,71.232],placement='Same sprite pivot/renderer footprint as existing NeutralShop; no hull motion changes',ppu32Alternative='If using a separate renderer imported at PPU32, local scale 0.795 under the 0.7 station root gives identical footprint. Do not change original importer.',stateNotes='Warning is still service-available. Hostility alone must not select shield-broken art. Dead clears service indicators. No new gate/collider.')
    elif 'power' in id:
        row.update(owner='FieldBaseSecurityNode',predicate='!IsDisabled' if 'energized' in id else 'IsDisabled',prefab='Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab',anchorPath='Visual/Object/FIXED_MUCHINE',rootRelativeWorld=[4.59,-7.158],sourceKind='State overlay; reuse existing 64px power body sources',expectedImportPPU=32,childLocalPosition=[0,0,0],childLocalScale=[.32,.32,1],effectiveWorldScale=[.96,.96],nativeCanvasPixels=[61.44,61.44],worldRotationDegrees=90,placement='Overlay on the security owner canvas, not on its differently placed VisualRoot child',stateNotes='Bind activeVisuals/disabledVisuals through existing owner. Keep the normal body intact. Existing energized VisualRoot is offset at (+6.064001,-7.139999), 81.92px canvas, +90deg. Offline mockup hides that energized child; developer must validate this binding without merging/moving anchors. Surviving guards remain dangerous.')
    elif 'prison' in id:
        protected='protected' in id
        row.update(owner='FieldBaseController.ApplyPowerDependentDamageState',predicate='Prison alive && protectNpcPrisonMachineWhilePowerOnline && !IsSecurityOffline' if protected else 'Prison alive && (!protectNpcPrisonMachineWhilePowerOnline || IsSecurityOffline)',prefab='Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab',anchorPath='Visual/Walls_Trigger/NPC Prison Machine',rootRelativeWorld=[-.758001,6.774002],sourceKind='Transparent protection-symbol overlay; original DIx2.png machine remains unchanged',expectedImportPPU=32,childLocalPosition=[0,0,0],childLocalScale=[.32,.32,1],effectiveWorldScale=[.768,.768],nativeCanvasPixels=[98.304,98.304],placement='Centered on current 128px prison-machine canvas at effective scale2.4 / existing PPU100',stateNotes='Use existing npcProtectionOnlineVisuals/npcProtectionOfflineVisuals. Hide after machine destruction/rescue. Vulnerable is not rescued/open. prisonGates is empty: no gate artwork or binding is supplied. Existing cyan machine core remains structural art; the protection badge and brackets carry the protection state.')
    else:
        row.update(owner='Developer-provided read-only projection of validated destination eligibility',predicate='Living non-hostile shop destination is valid now' if id.endswith('_available') else 'No currently valid living non-hostile shop destination',prefab='Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab + PF_FieldBasePortal.prefab',anchorPath='Pre-rescue: proposed sidecar of NPC Prison Machine. After rescue: sidecar of bound PortalSpawnPoint / spawned portal.',expectedImportPPU=32,effectiveWorldScale=[.5,.5],nativeCanvasPixels=[16,16],pivot=[.5,.5],preRescuePlacement=dict(rootRelativeWorld=[1.116999,7.649002],offsetFromPrisonWorld=[1.875,.875],childLocalOffsetIfUnderPrison=[.78125,.364583],childLocalScaleIfUnderPrison=[.208333,.208333]),portalPlacement=dict(rootRelativeWorld=[.107,.4405],offsetFromPortalWorld=[.875,.5625],localScaleUnderUnparentedPortal=[.5,.5]),placementStatus='Presentation-only suggested sidecars, not currently bound. Developer confirms against moving actors/prompts before integration.',stateNotes='Before rescue this badge reports route viability only; it does not open/spawn a portal or promise immediate travel. After rescue, ready-travel art and interaction also require existing rescue/charge readiness. Keep detailed failure reason in localized UI. Do not derive availability solely from non-null destination, current cached transform, shield health, or base power. Current runtime eligibility is incomplete; do not wire optimistically.')
    maprows.append(row)
write('runtime_state_map.json',dict(status='Art delivery only; seven static assets; service floor blocked',commonImport=settings,assets=maprows,animation=dict(produced=False,tags=[],timing='None approved. New one-frame containers are not loops; original 200ms inspection poses remain unchanged.'),serviceArea=dict(status='BLOCKED - no final source/export produced',developerThread='01a11004-2a89-79d0-b86d-a8d81a8d41ac',required=['center and width/depth in station-root coordinates','parent transform, display scale, sorting','confirmed reachable front service approach and unchanged arrival clearance'],forbiddenSubstitutes=['NeutralSafeZone size','portal arrival clearance radius','player interaction query radius','source README approach pixel']),sorting='Composite state overlays above their own machine/hull body and below player, projectiles, cargo/pickups and prompts. Actual sorting layer/order/material and depth must be verified by developer; the preview draws this ordering explicitly.'))

reuse=[
 ('station neutral / service open','12_SalvageTradingStation/salvage_trading_station_neutral.aseprite','12_SalvageTradingStation/salvage_trading_station_neutral.png','Assets/Art/ApprovedIntegration/World/NeutralShop.png','Keep approved original. Source and imported PNG match.'),
 ('station intact shield','12_SalvageTradingStation/salvage_trading_station_shield_active.aseprite','12_SalvageTradingStation/salvage_trading_station_shield_active.png',None,'All 11 source layers copied unchanged into new hostile-intact pose; shield shape not recolored or broken.'),
 ('station broken physical pose','12_SalvageTradingStation/salvage_trading_station_hostile_shield_broken.aseprite','12_SalvageTradingStation/salvage_trading_station_hostile_shield_broken.png',None,'Retained, not used for remote hostility. Contains actual machinery damage and a barrier.'),
 ('base command / defenses','13_RaiderBase/raider_outpost.aseprite','13_RaiderBase/raider_outpost_normal.png','Assets/Art/ApprovedIntegration/World/RaiderOutpost.png','Reuse intact outpost. No new base hull/layout.'),
 ('turret','13_RaiderBase/raider_turret.aseprite','13_RaiderBase/raider_turret_normal.png','Assets/Art/ApprovedIntegration/World/RaiderTurret.png','Existing normal/active/damaged poses retained; no mobile-guard safe-state artwork.'),
 ('power energized','13_RaiderBase/raider_power_node.aseprite','13_RaiderBase/raider_power_node_active.png','Assets/Art/ApprovedIntegration/World/RaiderPowerNodeActive.png','Active = energized. Existing offset child is distinct from owner.'),
 ('power intact offline','13_RaiderBase/raider_power_node.aseprite','13_RaiderBase/raider_power_node_normal.png','Assets/Art/ApprovedIntegration/World/RaiderPowerNode.png','Normal pose already supplies closed/unlit machinery. Add open-circuit indicator; do not substitute damaged pose for shutdown.'),
 ('storage sealed / unsealed','13_RaiderBase/raider_storage.aseprite','13_RaiderBase/raider_storage_normal.png;13_RaiderBase/raider_storage_active.png','Assets/Art/ApprovedIntegration/World/RaiderStorage.png','Active = unsealed, not energized. No new storage asset needed.'),
 ('prison machine',None,None,'Assets/Space Kit/Walls/DIx2.png','128px PNG is existing source of record. New overlays are layered Aseprite. Original machine remains unchanged; no prison gate is bound.'),
 ('transfer portal',None,None,'Assets/Space Kit/UI/portal.png','Reuse existing 64px portal at PPU64 / scale1. New badge adds availability only; no VFX redesign.')]
write('reuse_inventory.json',[dict(role=a,editableSource=('ArtTools/Aseprite/Output/'+b if b else None),approvedExport=('ArtTools/Aseprite/Output/'+c if c else None),productionAsset=d,decision=e) for a,b,c,d,e in reuse])

files={p.relative_to(OUT).as_posix():sha(p) for folder in ('Sources','Exports') for p in (OUT/folder).glob('*') if p.is_file()}
write('asset_hashes.json',files)
previews=json.loads(read(OUT/'preview_manifest.json'))
assert len(previews)==14
for r in previews:
    with Image.open(OUT/'Previews'/r['file']) as im:assert im.size==(480,270)
write('preview_validation.json',dict(nativePreviewCount=len(previews),all480x270=True,allLabeledMockup=True,manualReview='All 14 inspected at native output size, including grayscale, bright floor, state cross combinations and foreground overlap.',playerSample='Current scene body transform 1.25 x 0.6 x 0.6 = 0.45, 32px sprite -> 14px nearest-neighbor sample. Original +25% transform preserved.',projectileSample='Existing 16px MG sprite, existing prefab net scale 5 x 0.2 = 1; no edits.',cargoSample='16px conservative storage-art silhouette probe, not a new or validated runtime cargo sprite.',limitations=['No new Unity run','No full-speed motion, hover, sorting, hit-flash or UI validation','Earlier bright background capture does not prove current state transitions','Renderer reconstruction omits generated floor, line renderers, particles and live UI','Current noninteger fitted scales may shimmer; static nearest samples cannot prove camera-motion stability']))
(OUT/'Evidence/final_git_status.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
print('Preserved',len(base),'baseline files, including',len(approved),'approved pack files. Seven sources/exports and 14 native mockups recorded.')
