"""Native art mockups and precise read-only integration audit. Never Unity evidence."""
import sys
sys.dont_write_bytecode = True
from audit_equipment_art import ROOT,OUT,read,write,sha,field
from PIL import Image,ImageDraw,ImageFont
import json,re,collections,html,itertools

PRE=OUT/'Previews';PRE.mkdir(exist_ok=True)
spec=json.loads(read(OUT/'equipment_spec.json'));rows=json.loads(read(OUT/'inventory.json'))
font=ImageFont.load_default(size=8); small=ImageFont.load_default(size=7)
BG=(13,22,32,255);INK=(223,237,240,255);SUB=(126,152,163,255)
def label(im,xy,text,color=INK,tiny=False):
    d=ImageDraw.Draw(im);d.fontmode='1';d.text(xy,text,font=small if tiny else font,fill=color)
def load(path):return Image.open(ROOT/path).convert('RGBA')
def paste(im,sprite,xy):im.alpha_composite(sprite,xy)
def save(im,name):im.convert('RGB').save(PRE/name)
def icon(r,size=18,new=True):return load(r['new_export'] if new and r.get('new_export') else r['current_icon']).resize((size,size),Image.Resampling.NEAREST)
def enum_names(path,name):
    t=re.search(r'enum '+name+r'\s*\{(.*?)\}',read(ROOT/path),re.S)[1]
    return [v.strip().split('=')[0].strip() for v in re.sub(r'//[^\n]*','',t).split(',') if v.strip()]
reinforcement_effects=enum_names('Assets/02_Scripts/Data/ReinforcementDefinition.cs','ReinforcementEffectType')
cat=read(ROOT/'Assets/02_Scripts/Config/Catalog/Reinforcement Catalog.asset')
rf_members=set(re.findall(r'guid: (\w+)',cat.split('  reinforcementDefinitions:')[1]))
import_settings=[]
for r in rows:
    t=read(ROOT/r['definition'])
    if r['kind']=='Reinforcement':
        r['in_reinforcement_catalog']=r['definition_guid'] in rf_members
        r['use_type']={'0':'legacy one-shot','1':'rechargeable consumable','2':'active equipment'}.get(field(t,'useType'))
        r['effects']=[{'type':reinforcement_effects[int(typ)],'value':v,'radius':radius,'duration':duration} for typ,v,radius,duration in re.findall(r'- effectType: (\d+)\s+value: ([^\n]+)\s+radius: ([^\n]+)\s+duration: ([^\n]+)',t)]
    r['role_english']='; '.join(dict.fromkeys(e['type'] for e in r['effects'])) or {'shared_lightweight_frame':'Structural mobility profile, reduced HP/cargo','shared_standard_frame':'Structural balanced work profile','shared_heavy_frame':'Structural durability/cargo profile, reduced mobility','pixel_curse':'Persistent negative story status'}.get(r['id'],r['description'])
    if r['current_icon']:
        mt=read(ROOT/(r['current_icon']+'.meta'))
        r['existing_import']={k:re.search(r'\b'+k+r': ([^\n]+)',mt)[1] for k in ('spritePixelsToUnits','filterMode','enableMipMap','alphaIsTransparency','spriteMode')}
        if not r['source']:r['source_note']='No matching editable source identified in current production tree; current runtime PNG is the retained source of record.'
        else:r['source_note']='Existing numbered PNG original; no layered equipment Aseprite source found in the current tree.'
write('inventory.json',rows)
new=[r for r in rows if r.get('new_export')];new.sort(key=lambda r:r['new_export'])
frames={s:load('Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_'+s+'.png') for s in ('Idle','Selected','Equipped','Locked')}
marker=load('Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_EquippedMarker.png')
locked_marker=load('ArtTools/Aseprite/Output/33_EquipmentSlotUI/UI_EquipmentSlot_64_LockedMarker.png')

def slice_frame(src,w,h,border):
    if not border:return src.resize((w,h),Image.Resampling.NEAREST)
    out=Image.new('RGBA',(w,h));sc=[0,border,64-border,64];dx=[0,border,w-border,w];dy=[0,border,h-border,h]
    for yi in range(3):
        for xi in range(3):
            tile=src.crop((sc[xi],sc[yi],sc[xi+1],sc[yi+1])).resize((dx[xi+1]-dx[xi],dy[yi+1]-dy[yi]),Image.Resampling.NEAREST)
            out.alpha_composite(tile,(dx[xi],dy[yi]))
    return out
def card(r,state):
    im=Image.new('RGBA',(44,44),BG)
    # Existing 12px borders apply only to Idle/Selected/Locked; Equipped has zero border.
    paste(im,slice_frame(frames['Selected' if state=='Selected+equipped' else state],44,44,0 if state=='Equipped' else 12),(0,0))
    item=icon(r)
    if state=='Locked':item.putdata([(round(rr*.35),round(gg*.35),round(bb*.35),round(aa*.7)) for rr,gg,bb,aa in item.get_flattened_data()])
    paste(im,item,(13,5))
    if state=='Selected+equipped':paste(im,marker.resize((11,8),Image.Resampling.NEAREST),(16,0))
    label(im,(8,25),'ITEM',tiny=True);label(im,(11,34),'Lv1',tiny=True)
    return im
def badge_overlap(r):
    # Pixel model is integer-rounded. Runtime subpixel rasterization must be checked in Unity.
    pic=icon(r);mask=Image.new('L',(44,44));mask.paste(pic.getchannel('A'),(13,5))
    mk=Image.new('L',(44,44));mk.paste(marker.resize((11,8),Image.Resampling.NEAREST).getchannel('A'),(16,0))
    full= slice_frame(frames['Locked'],44,44,12).getchannel('A')
    locked=Image.new('L',(44,44));locked.paste(full.crop((0,0,44,12)),(0,0))
    isolated=Image.new('RGBA',(64,64));isolated.alpha_composite(locked_marker,(24,0))
    lock_only=slice_frame(isolated,44,44,12).getchannel('A')
    return {'selected_equipped_marker_overlap_pixels':sum(a>0 and b>0 for a,b in zip(mask.get_flattened_data(),mk.get_flattened_data())),
            'locked_top_frame_overlap_pixels':sum(a>0 and b>0 for a,b in zip(mask.get_flattened_data(),locked.get_flattened_data())),
            'locked_badge_only_overlap_pixels':sum(a>0 and b>0 for a,b in zip(mask.get_flattened_data(),lock_only.get_flattened_data()))}
layout=[]
for r in new:layout.append({'id':r['id'],'native_icon_bounds':list(icon(r).getbbox()),**badge_overlap(r)})
write('frame_layout_measurements.json',{'evidence':'Art mockup, integer-rounded sampling, not Unity rendering','card':[44,44],'icon_rect':[13,5,18,18],'kind_rect':[4,24.5,36,9],'amount_rect':[2,33.5,40,9],'marker_rect':[16.5,0,11,8.25],'detail_and_current_frames':[32,32],'layout':layout})

# All generated icons beside their current borrowed icon, at exactly 18x18.
im=Image.new('RGBA',(480,270),BG);label(im,(7,5),'ART MOCKUP / CURRENT -> DEDICATED / 18px ICONS')
for i,r in enumerate(new):
    x=3+i%7*68;y=22+i//7*57
    label(im,(x+3,y),ROOT.joinpath(r['definition']).stem[:2]+' '+r['id'].split('_')[0].upper())
    paste(im,icon(r,new=False),(x+6,y+14));paste(im,icon(r),(x+39,y+14));label(im,(x+27,y+18),'>')
    label(im,(x+3,y+38),r['id'].split('_')[-1][:12],tiny=True)
label(im,(7,257),'Real display size. Existing originals retained. No Unity run.',tiny=True);save(im,'Equipment_18px_Comparison_480x270.png')

im=Image.new('RGBA',(480,270),BG);label(im,(7,5),'ART MOCKUP / SETTLEMENT 10px ICONS / CURRENT -> NEW')
for i,r in enumerate(new):
    x=3+i%7*68;y=23+i//7*56
    label(im,(x+3,y),ROOT.joinpath(r['definition']).stem[:2]+' '+r['id'].split('_')[0].upper())
    paste(im,icon(r,10,False),(x+10,y+16));paste(im,icon(r,10),(x+42,y+16));label(im,(x+27,y+17),'>')
    label(im,(x+3,y+33),r['id'].split('_')[-1][:12],tiny=True)
label(im,(7,255),'10px is a recognition limit: retain names and state labels.',tiny=True);save(im,'Settlement_10px_Comparison_480x270.png')

# All icons tested against each existing frame state; 7 native-size pages.
states=['Idle','Selected','Equipped','Locked','Selected+equipped']
for page in range(7):
    im=Image.new('RGBA',(480,270),BG);label(im,(8,5),f'ART MOCKUP / EXISTING 44px CARDS / PAGE {page+1}/7')
    for col,s in enumerate(states):label(im,(158+col*61,21),s.replace('Selected+equipped','SEL+EQ'),tiny=True)
    for k,r in enumerate(new[page*4:page*4+4]):
        y=36+k*54;label(im,(5,y+4),ROOT.joinpath(r['definition']).stem[:2]+' '+r['id'].split('_')[0].upper())
        label(im,(5,y+16),r['id'].split('_',1)[1][:28],tiny=True)
        for col,s in enumerate(states):paste(im,card(r,s),(158+col*61,y))
    label(im,(6,256),'Labels stand in for TMP. Badge sampling/overlap needs Unity review.',tiny=True);save(im,f'Frame_States_{page+1:02}_480x270.png')

# Actual saved UI capture is the framing reference. Only bounded art/text regions change.
reference='Logs/CurseEquipmentPresentation/accepted-02/Rendered/inventory-en-current-active.png'
groups=[('Shared',[r for r in new if r['id'].startswith('shared_')]),('Research',[r for r in new if r['id'].startswith('special_')]),('Sweeper',[r for r in new if r['id'].startswith('mg_')]),('Breacher',[r for r in new if r['id'].startswith('sg_')]),('Lancer',[r for r in new if r['id'].startswith('sn_')])]
provenance=[]
for group,items in groups:
    im=load(reference);d=ImageDraw.Draw(im)
    # Four slot centers and the existing detail icon are measured from this native capture.
    for k,r in enumerate(items[:4]):
        x=50+k*48;d.rectangle((x,193,x+17,210),fill=(8,18,24,255));paste(im,icon(r),(x,193))
    r=items[0];d.rectangle((413,69,430,86),fill=(8,18,24,255));paste(im,icon(r),(413,69))
    d.rectangle((249,64,394,91),fill=(8,18,24,255));label(im,(251,70),r['id'].replace('_',' ')[:28])
    d.rectangle((247,96,439,111),fill=(8,18,24,255))
    label(im,(254,100),{'0':'Common','1':'Rare','2':'Special'}.get(r['rarity'],'Equipment'),tiny=True)
    label(im,(347,100),'Lv1 / '+r['max_level'],tiny=True)
    d.rectangle((248,112,438,220),fill=(8,18,24,255));label(im,(252,118),'ART PLACEMENT ONLY')
    label(im,(252,132),'Equipment effect data unchanged.',tiny=True);label(im,(252,145),'Current Active retains its',tiny=True);label(im,(252,155),'existing Reinforcement icon.',tiny=True)
    d.rectangle((24,254,454,263),fill=BG);label(im,(30,255),'ART MOCKUP / '+group.upper()+' / SAVED UI CAPTURE + ICON SUBSTITUTIONS',tiny=True)
    file=f'Inventory_{group}_Mockup_480x270.png';save(im,file);provenance.append({'preview':file,'background_capture':reference,'capture_status':'Pre-existing local capture, not rerun for this delivery','edited_areas':'Four storage icon rectangles, selected icon and explanatory detail text; Current Active retained','label':'ART MOCKUP'})

byid={r['id']:r for r in rows}
for name,bg,ids,row_y,selected in [
 ('Structural','Logs/DarkUISettlement/Rendered/en-structural.png',['shared_lightweight_frame','shared_standard_frame','shared_heavy_frame'],130,'shared_heavy_frame'),
 ('Research','Logs/DarkUISettlement/Rendered/en-special.png',['special_sector_stabilization','special_matter_compression','special_phase_navigation'],94,'special_matter_compression')]:
    im=load(bg);d=ImageDraw.Draw(im)
    for k,ident in enumerate(ids):
        x=74+k*73;fill=(70,57,14,255) if ident==selected else (14,28,37,255)
        d.rectangle((x,row_y,x+9,row_y+9),fill=fill);paste(im,icon(byid[ident],10),(x,row_y))
    d.rectangle((313,27,330,44),fill=(4,9,12,255));paste(im,icon(byid[selected]),(313,27))
    d.rectangle((0,258,479,269),fill=BG);label(im,(6,260),'ART MOCKUP / 10px CARDS + 18px DETAIL / EXISTING LABELS RETAINED',tiny=True)
    file=f'Settlement_{name}_Mockup_480x270.png';save(im,file);provenance.append({'preview':file,'background_capture':bg,'label':'ART MOCKUP','edited_areas':'Only three card icons, selected detail icon and mockup caption; same corresponding equipment IDs'})

# Current Active uses Reinforcements. Preview existing current-active frame and icon sizes.
im=Image.new('RGBA',(480,270),BG);label(im,(8,5),'ART MOCKUP / CURRENT ACTIVE / EXISTING REINFORCEMENT ART')
active=[r for r in rows if r['kind']=='Reinforcement'][:8]
for i,r in enumerate(active):
    x=10+i%4*118;y=30+i//4*105
    paste(im,frames['Equipped'].resize((32,32),Image.Resampling.NEAREST),(x,y))
    paste(im,icon(r),(x+7,y+8));label(im,(x,y+39),ROOT.joinpath(r['definition']).stem[:18],tiny=True)
    label(im,(x,y+51),'32px frame / 18px art',tiny=True)
label(im,(8,254),'UI owns check badge, recharge fill, state, tint and text.',tiny=True);save(im,'Current_Active_Reuse_480x270.png')

# Current cursor textures at file-native size on both representative backgrounds.
cursor_paths=['Assets/Space Kit/Mouse/Pressed_Mouse.png','Assets/Space Kit/Mouse/Crosshair.png']
cursor_info=[]
for path,hotspot,state in zip(cursor_paths,[(0,0),(32,32)],['Default (static fallback)','Crosshair (Expedition scene default)']):
    src=load(path);cursor_info.append({'state':state,'texture':path,'dimensions':list(src.size),'hotspot_top_left_pixels':hotspot,'sha256':sha(ROOT/path),'decision':'reuse current texture; new semantic states unresolved'})
for name,bg in [('Dark','Logs/CurseEquipmentPresentation/accepted-02/Rendered/05-curse-moving-firing.png'),('BrightBase','Logs/EnemyRoster/Rendered/12-base-powered-prison.png')]:
    im=load(bg)
    for k,path in enumerate(cursor_paths):paste(im,load(path),(80+k*200,115))
    d=ImageDraw.Draw(im);d.rectangle((0,0,479,23),fill=BG);label(im,(8,4),'CURSOR REUSE MOCKUP / FILE-NATIVE 64px TEXTURES')
    label(im,(8,14),'No OS DPI / hardware cursor / target-state verification.',tiny=True)
    save(im,f'Cursor_Existing_{name}_480x270.png')
    provenance.append({'preview':f'Cursor_Existing_{name}_480x270.png','background_capture':bg,'label':'MOCKUP','cursor_scale':'one PNG pixel per mockup pixel, not proof of OS cursor scale'})
write('cursor_existing_mapping.json',cursor_info);write('preview_provenance.json',provenance)

# Distinctness checks supplement inspection, rather than claiming gameplay acceptance.
comparisons=[]
for a,b in itertools.combinations(new,2):
    aa=icon(a);bb=icon(b);diff=sum(x!=y for x,y in zip(aa.get_flattened_data(),bb.get_flattened_data()))
    maskdiff=sum((x>0)!=(y>0) for x,y in zip(aa.getchannel('A').get_flattened_data(),bb.getchannel('A').get_flattened_data()))
    comparisons.append({'a':a['id'],'b':b['id'],'different_pixels_at_18px':diff,'silhouette_difference_pixels':maskdiff})
assert min(x['different_pixels_at_18px'] for x in comparisons)>0
write('native_distinctness.json',{'count':len(comparisons),'closest_color_pairs':sorted(comparisons,key=lambda x:x['different_pixels_at_18px'])[:10],'closest_silhouette_pairs':sorted(comparisons,key=lambda x:x['silhouette_difference_pixels'])[:10],'note':'Pairwise difference is a mechanical aid, not perceptual or Play Mode acceptance.'})
ten_pairs=[{'a':a['id'],'b':b['id'],'different_pixels_at_10px':sum(x!=y for x,y in zip(icon(a,10).get_flattened_data(),icon(b,10).get_flattened_data()))} for a,b in itertools.combinations(new,2)]
assert min(p['different_pixels_at_10px']for p in ten_pairs)>0
write('settlement_10px_distinctness.json',{'count':len(ten_pairs),'closest_pairs':sorted(ten_pairs,key=lambda p:p['different_pixels_at_10px'])[:12],'note':'No identical raster pair; item text is still required for recognition at 10px.'})
print('Previews created:',len(list(PRE.glob('*.png'))),'Reinforcements in catalog:',sum(r.get('in_reinforcement_catalog',False)for r in rows))
print('Marker overlap:',[(r['id'],r['selected_equipped_marker_overlap_pixels'],r['locked_top_frame_overlap_pixels'])for r in layout if r['selected_equipped_marker_overlap_pixels'] or r['locked_top_frame_overlap_pixels']])
