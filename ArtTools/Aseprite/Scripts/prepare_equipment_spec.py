import sys
sys.dont_write_bytecode = True
from audit_equipment_art import ROOT,OUT,read,write,sha
from PIL import Image
import json, re

concepts={
'shared_periodic_reflector':('cyan','Reflector plate with one folded return path; intermittent eligible-bullet reflection, no full immunity.'),
'shared_lightweight_frame':('cyan','Open triangular structural spars with a small center joint; mobility tradeoff, no engine or additional effect.'),
'shared_standard_frame':('amber','Balanced twin rails and center crossbeam; work-frame profile, not a cargo crate.'),
'shared_heavy_frame':('cyan','Broad stepped armor braces and reinforced center; heavy structural profile.'),
'special_sector_stabilization':('amber','Armored recovery cell, repair inset and return conduit; HP, healing and emergency cargo retention.'),
'special_matter_compression':('green','Four compression jaws around a compact cargo cell; cargo, yield and pickup reach.'),
'special_phase_navigation':('blue','Navigation scope with directional lens; radar, range and spread reduction, no teleport.'),
'mg_terminal_guidance':('cyan','Missile tracking head enclosed by a hooked acquisition rail; evolved homing, distinct from base guidance.'),
'mg_dash_missile_salvo':('cyan','Three staggered missile tubes on one launcher rack; existing dash-triggered three-missile salvo.'),
'mg_traverse_servo':('cyan','Lateral slide rail and motor spindle; movement and projectile delivery.'),
'mg_heat_exchanger':('cyan','Fin radiator with coolant return pipe; cooling rate and cooling-start delay, not infinite fire.'),
'mg_line_penetrator':('cyan','One long round through two guide collars; shallow lane penetration and delivery.'),
'mg_target_distributor':('cyan','Three separated routing sockets around a selector hub; successive targeting, no simultaneous three-shot promise.'),
'mg_twin_feed':('cyan','Staggered dual feed belts and shared timing bridge; periodic paired cadence, not constant projectile doubling.'),
'sg_close_quarters_overpressure':('amber','Broad compression muzzle with short pressure bands; close-range damage without explosion or stun.'),
'sg_cycle_actuator':('amber','Offset crank wheel and return piston; ordinary faster recovery cadence.'),
'sg_pellet_penetrator':('amber','Three separated pellet paths through one slotted plate; shallow spread penetration.'),
'sg_impact_ejector':('amber','Forward piston and narrow impact shoe; central-pellet displacement, no radial blast.'),
'sg_breach_compensator':('amber','Armored side buffer with exposed shock springs; brief post-dash damage reduction, no immunity.'),
'sg_slug_coupler':('amber','Two input rounds and a converging throat into one center slug; outer pellets remain a gameplay property.'),
'sg_breach_sequencer':('amber','Two offset timing chambers connected in sequence; post-dash follow-up opportunity, no automatic duplicate shot.'),
'sn_semi_auto_laser':('purple','Compact laser repeater with two separated pulse cells; alternate pooled-projectile click fire, not hitscan.'),
'sn_dash_echo_shot':('purple','Two spatially offset emitter heads with a residual link; one dash-origin snapshot echo.'),
'sn_ballistic_alignment':('purple','Long straight rail and spaced alignment collars; speed and reach, no damage increase.'),
'sn_mobile_charge_coupler':('purple','Diagonal charge coupling on a mobile bracket; reduced moving-charge loss.'),
'sn_charge_aperture':('purple','Wide open aperture and large lens face; charged-projectile width only.'),
'sn_anchor_optics':('purple','Anchored tripod scope with side optics; stationary charging view assist, not a stasis effect.'),
'sn_reserve_capacitor':('purple','Tall capacitor with partial retained charge and unlit reserve cells; one limited follow-up head start.'),
}
refs=[ROOT/'Assets/02_Scripts/Config/Icons/Trait'/x for x in ['Common/05_shared_engine_tuning.png','Common/15_shared_return_container.png','MachineGun/28_mg_stable_feed.png','Shotgun/31_sg_choke_barrel.png','Sniper/38_sn_focus_lens.png','Sniper/39_sn_high_output_core.png']]
colors={};
for p in refs:
    for c in Image.open(p).convert('RGBA').get_flattened_data():
        if c[3]==255: colors.setdefault(c[:3],p)
desired={'outline':'070919','dark':'181e22','shadow':'2e3844','steel':'657481','light':'9baab1','shine':'c4cccb','white':'f9fcfc','cyan':'4ba4bc','cyanLight':'b8fcfb','amber':'c06a2e','amberLight':'ffd977','green':'439c71','greenLight':'a5e8b4','blue':'336e98','blueLight':'83dcff','purple':'775fac','purpleLight':'c5a0fa'}
palette={}; provenance=[]
for key,h in desired.items():
    rgb=tuple(int(h[i:i+2],16)for i in (0,2,4)); found=min(colors,key=lambda c:sum((x-y)**2 for x,y in zip(rgb,c)))
    palette[key]=''.join(f'{x:02X}'for x in found);provenance.append({'name':key,'hex':palette[key],'sampled_from':colors[found].relative_to(ROOT).as_posix()})
rows=json.loads(read(OUT/'inventory.json'));icons=[]
for r in rows:
    if r['id'] not in concepts:continue
    accent,concept=concepts[r['id']];stem=ROOT.joinpath(r['definition']).stem
    r['decision']='create dedicated icon: shared placeholder overlaps another item or misstates role'
    r['new_source']=f'ArtTools/Aseprite/Output/41_EquipmentIcons/Sources/{stem}.aseprite'
    r['new_export']=f'ArtTools/Aseprite/Output/41_EquipmentIcons/Exports/{stem}.png'
    r['integration_destination']='Assets/Art/ApprovedIntegration/EquipmentIcons/'+stem+'.png'
    r['concept']=concept
    icons.append({'id':r['id'],'stem':stem,'accent':accent,'concept':concept,'definition':r['definition'],'old_binding':r['icon_binding'],'source':r['new_source'],'export':r['new_export'],'destination':r['integration_destination']})
assert len(icons)==len(concepts)
write('inventory.json',rows)
write('equipment_spec.json',{'generatorId':'void-equipment-icons-v1','canvas':[64,64],'construction_grid':2,'native_ui_icon':[18,18],'palette':palette,'palette_provenance':provenance,'icons':icons,'import':{'textureType':'Sprite (2D and UI)','spriteMode':'Single','PPU':32,'filter':'Point','mipmaps':False,'compression':'None on every target platform','alphaIsTransparency':True,'mesh':'Full Rect','pivot':[0.5,0.5],'border':[0,0,0,0],'wrap':'Clamp','sRGB':True,'npotScale':'None','maxSize':64}})
write('palette_reference_hashes.json',[{'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)} for p in refs])
print('Prepared',len(icons),'concepts and',len(palette),'exact sampled palette colors.')
