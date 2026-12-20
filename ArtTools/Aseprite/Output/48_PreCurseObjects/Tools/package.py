"""Pair inventory, measured art checks, and explicitly offline inspection composites."""
from audit import *
import numpy as np,math
plans=json.loads(read(OUT/'Sources/construction.json'))
ims={v['key']:v for v in json.loads(read(OUT/'Evidence/images.json'))}
rows=json.loads(read(OUT/'Evidence/renderers.json'))
for key,r in ims.items():
    _,meta=sprite(ROOT/r['path'],r['fileID']);r.update(meta)
save('Evidence/images.json',list(ims.values()))
proof={r['id']:r for r in json.loads(read(OUT/'Evidence/source-export-validation.json'))}
def bounds(im):
    b=im.getbbox();return[b[0]/im.width,b[1]/im.height,b[2]/im.width,b[3]/im.height]
sourceRoot='ArtTools/Aseprite/Output/'
masters={'Core_Purple':'02_Core/purple_corrupted/core_purple_corrupted_active.aseprite','Resource_Credits':'19_WorldPickups/Pickup_Credit.aseprite','Resource_Scrap':'19_WorldPickups/Pickup_Scrap.aseprite','Resource_Heal':'19_WorldPickups/Pickup_Heal.aseprite','Item_ShieldCell':'46_EquipmentIconsFullSet/Sources/03_rf_shield_cell.aseprite'}
scales={'Device_SignalRelay':2.25,'Core_Purple':1.15,'Craft_MachineGun':.75,'Craft_Shotgun':.75,'Craft_Sniper':.75,'Harvest_Supply01':1,'Harvest_Wreck03':1,'Resource_Credits':.28,'Resource_Scrap':.29,'Resource_Alloy':.31,'Resource_Heal':.32,'Item_ShieldCell':1}
intervals={
 'Device_SignalRelay':'FindSignalDevice (16) onward. Interaction only InteractSignalDevice (17), relay phase Idle. Remains after acquisition.',
 'Core_Purple':'RevealPurpleCore (20) through CurseTransformation (23), only without possessed Curse. Reveals/floats/receives hit feedback, transfers and is absorbed. Hidden on successful grant.',
 'Craft_MachineGun':'Player creation onward while Curse absent; all MachineGun weapon selections use the explicit normalMachineGunSprite override. Also muchingun_ship fallback art for other weapons.',
 'Craft_Shotgun':'Conditional saved shotgun_ship with non-MachineGun weapon before Curse. Not an assertion that this ship is unlocked on the first Tutorial.',
 'Craft_Sniper':'Conditional saved sniper_ship with non-MachineGun weapon before Curse. Not an assertion that this ship is unlocked on the first Tutorial.',
 'Harvest_Supply01':'RadarDiscoverSalvage (4) through CollectResources (9), while alive. Tutorial instance scale override 1, not prefab default 0.5. Destroyed before Curse.',
 'Harvest_Wreck03':'Runtime CreateHighValueSalvage at (0,0), active TravelHighValue (11) / DestroyHighValue (12) while alive. Destroyed before Curse.',
 'Resource_Credits':'Normal reward random 0..2; high-value fixed 6 plus random 0..3. Each live body expires after 30 s or collection.',
 'Resource_Scrap':'Normal reward fixed 1; high-value fixed 2 plus random 0..1. Each live body expires after 30 s or collection.',
 'Resource_Alloy':'High-value fixed 1 StabilizedAlloy at Normal expedition depth; fresh Tutorial starts Normal. Each live body expires after 30 s or collection.',
 'Resource_Heal':'Normal reward 25% / high-value 35%, healAmount 1. Conditional spawn; no healing or drop changes.',
 'Item_ShieldCell':'High-value teaching reward: enabled reinforcement drop, chance 1, count 1, explicit pool rf_shield_cell only. Equip/use teaching follows before combat and Curse.'}
owners={
 'Device_SignalRelay':['TutorialFlowController.ApplyCurrentStepWorldState','TutorialInteractionTarget','Tutorial.unity SpriteRenderer 511745484'],
 'Core_Purple':['TutorialFlowController.ApplyCurrentStepWorldState / CurseTransformationRoutine / RestoreAlienSignalCoreTravelTransform','Tutorial.unity SpriteRenderer 910300022'],
 'Harvest_Supply01':['TutorialFlowController.harvestTarget / TutorialSupplyProgression','HarvestObjectHealth','RewardDropper with TutorialCargoTeaching override','PF_SupplyContainer SpriteRenderer 7660012157684558576'],
 'Harvest_Wreck03':['TutorialFlowController.CreateHighValueSalvage','HarvestObjectHealth','RewardDropper with TutorialHighValueTeaching override','HighValueWreck SpriteRenderer 8775469340773344928'],
 'Item_ShieldCell':['ReinforcementPickup.ApplyVisual','03_rf_shield_cell.asset icon','ReinforcementPickup SpriteRenderer 5290708778530801848']}
tints={'Device_SignalRelay':[.15,.85,.95,1],'Core_Purple':[.82,.42,1,1],'Resource_Alloy':[.82,.95,1,1]}
pairs=[];checks=[]
for p in plans:
    ident=p['id'];r=ims[p['key']];old=Image.open(ROOT/r['reference']).convert('RGBA');newPath=OUT/'Exports'/(ident+'_Smooth.png');new=Image.open(newPath).convert('RGBA');a=np.array(new)[:,:,3];oa=np.array(old)[:,:,3]
    yy,xx=np.indices(a.shape);oy,ox=np.indices(oa.shape)
    c=[float(((xx+.5)*a).sum()/a.sum()/8),float(((yy+.5)*a).sum()/a.sum()/8)]
    oc=[float(((ox+.5)*oa).sum()/oa.sum()),float(((oy+.5)*oa).sum()/oa.sum())]
    reduced=np.array(new.resize(old.size,Image.Resampling.BOX))[:,:,3]>127;mask=oa>0;iou=float((reduced&mask).sum()/(reduced|mask).sum())
    roles=owners.get(ident,['PlayerRuntimeStatApplier.Apply -> PlayerShipVisualController.ApplyVisual -> PlayerVisualStateController.ResolveUncursedBaseSprite / ApplyBaseSpriteState']if ident.startswith('Craft')else['RewardDropper.SpawnPickupObject','PoolManager.Get / Release','RewardPickup.InitializeCurrency / InitializeHeal / ApplyVisual','RewardPickup SpriteRenderer 4039176787043260158'])
    post='Intentional transformation to retained CurseBase, NOT this original ship sprite.'if ident.startswith('Craft')else'Not present at normal successful acquisition: destroyed or absorbed earlier.'if ident.startswith(('Harvest','Core'))else'Yes: same live relay.'if ident.startswith('Device')else'Only if still live, not collected or expired; reselect art whenever pooled kind/type is initialized.'
    pair={'pairID':'PCO_'+ident,'role':ident,'productionOwner':roles,'appearanceInterval':intervals[ident],'requiredVisualStates':'One static body pose; runtime color, motion, alpha, visibility and effects remain separate. No authored animation tags or timing.','persistsAcrossCurse':post,
      'pixel':{'retainedReference':r['path'],'guid':r['GUID'],'fileID':r['fileID'],'rectBottomLeft':r['rectBottomLeft'],'source':sourceRoot+masters[ident]if ident in masters else None,'sourceStatus':'Editable approved source inspected.'if ident in masters else'Authoritative production PNG retained; no exact editable master verified. Pack 45 alternatives are not current bindings.','dimensions':list(old.size),'pivot':r['pivot'],'ppu':r['ppu'],'normalizedVisibleBoundsTopLeft':bounds(old),'sha256':sha(ROOT/r['path'])},
      'nonPixel':{'source':rel(OUT/'Sources'/(ident+'_Smooth.aseprite')),'export':rel(newPath),'dimensions':list(new.size),'pivot':r['pivot'],'ppu':r['ppu']*8,'normalizedVisibleBoundsTopLeft':bounds(new),'sha256':sha(newPath),'layers':proof[ident+'_Smooth']['layers'],'import':{'spriteMode':'Single','spriteAlignment':'Center','filterMode':'Bilinear (review actual render path)','wrapMode':'Clamp','meshType':'FullRect','mipmaps':False,'compression':'None','sRGB':True,'alphaIsTransparency':True,'maxTextureSize':max(new.size),'packing':'No trim, atlas rotation, extruded visible borders, or automatic transform resize.'}},
      'uses':[{'asset':v['asset'],'fileID':v['fileID'],'path':v['path'],'field':v['field'],'script':v['script']}for v in rows if v['key']==p['key']],
      'forwardAxis':'+Y in Unity / up in artwork'if ident.startswith('Craft')else'Preserve saved orientation; no new directional gameplay axis.',
      'worldCanvasBeforeTransform':[old.width/r['ppu'],old.height/r['ppu']],'effectiveRestScaleInTutorial':scales[ident],'nativeCanvasPixelsAt480':[old.width/r['ppu']*scales[ident]*32,old.height/r['ppu']*scales[ident]*32],'runtimeTintRest':tints.get(ident,[1,1,1,1]),'sizingRule':'Dimensions and PPU both x8. Preserve owner transforms, colliders, anchors and runtime scale restoration; do not SetNativeSize or compensate transform.'}
    if ident=='Item_ShieldCell':pair['uses']=[{'asset':'Assets/02_Scripts/Config/ReinforcementDefinition/Common/03_rf_shield_cell.asset','field':'icon','equipmentId':'rf_shield_cell','consumerPrefab':'Assets/03_Prefabs/Object/ReinforcementPickup.prefab','rendererFileID':'5290708778530801848','scope':'World pickup appearance only; do not replace catalog/UI icon binding.'}]
    if ident.startswith('Craft'):pair['postCursePixelReference']={'path':'Assets/Art/ApprovedIntegration/Player/CurseBase.png','guid':'d93ae4718d718314e8e3542d556782db','fileID':'21300000','dimensions':[16,16],'ppu':32,'pivot':[.5,.5],'nativeCanvasPixelsAt480':[12,12],'exception':'Approved intentional 32px craft -> 16px square transformation; never scale new ship to erase this difference.'}
    pair['nonPixel']['sourceSha256']=sha(ROOT/pair['nonPixel']['source'])
    if ident.startswith('Craft'):pair['runtimeBodyRenderer']={'asset':'Assets/01_Scenes/Tutorial.unity','fileID':'1059251391'}
    pairs.append(pair)
    checks.append({'pairID':pair['pairID'],'sourceExportMismatch':proof[ident+'_Smooth']['sourceExportMismatch'],'dimensions8x':new.size==(old.width*8,old.height*8),'worldCanvasEqual':[new.width/(r['ppu']*8),new.height/(r['ppu']*8)]==[old.width/r['ppu'],old.height/r['ppu']],'normalizedBoundsEqual':bounds(old)==bounds(new),'originalBounds':bounds(old),'newBounds':bounds(new),'alphaCentroidDeltaOriginalPixels':[round(c[i]-oc[i],4)for i in range(2)],'silhouetteIoUAtOriginalGrid':round(iou,5),'transparentPixelCount':int((a==0).sum()),'partialAlphaPixelCount':int(((a>0)&(a<255)).sum()),'opaqueRGBColors':len(np.unique(np.array(new)[a==255,:3],axis=0)),'edgeContactInheritedFromReference':any(v in(0,1)for v in bounds(old)),'frames':1,'tags':0})
save('pair-manifest.json',{'status':'Art-only deliverable. No Unity integration or runtime acceptance.','stateAuthority':'Actual possessed 45_pixel_curse persistent story trait; retain PlayerVisualStateController authority and grant result. Never switch by scene or TutorialStep.','units':'Normalized bounds [left,top,right,bottom] in full untrimmed canvas; pivot Unity bottom-left; native camera 480x270 / ortho 4.21875 = 32 px/world unit at rest.','pairs':pairs})
save('Evidence/art-validation.json',checks)

font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',9)
def tint(im,rgba):
    a=np.array(im).astype(float);a*=np.array(rgba);return Image.fromarray(np.clip(a,0,255).astype('uint8'))
def stamp(dst,im,center,size,angle=0,smooth=True):
    im=im.resize(tuple(max(1,round(x))for x in size),Image.Resampling.LANCZOS if smooth else Image.Resampling.NEAREST)
    if angle:im=im.rotate(angle,Image.Resampling.BICUBIC if smooth else Image.Resampling.NEAREST,expand=True)
    dst.alpha_composite(im,(round(center[0]-im.width/2),round(center[1]-im.height/2)))
def body(ident,smooth):
    p=next(p for p in plans if p['id']==ident)
    return Image.open(OUT/'Exports'/(ident+'_Smooth.png')if smooth else ROOT/ims[p['key']]['reference']).convert('RGBA')

sheet=Image.new('RGBA',(1200,1050),(15,23,30,255));d=ImageDraw.Draw(sheet)
for i,p in enumerate(pairs):
    x=i%4*300;y=i//4*350;ident=p['role'];d.text((x+8,y+8),ident,font=font,fill='white')
    for j,smooth in enumerate([False,True]):
        im=body(ident,smooth);s=136/max(im.size);stamp(sheet,im,(x+76+j*146,y+120),(im.width*s,im.height*s),smooth=smooth)
        d.text((x+8+j*146,y+30),['Retained pixel','Smooth body'][j],font=font,fill=(145,184,202))
        stamp(sheet,tint(im,p['runtimeTintRest']),(x+76+j*146,y+265),p['nativeCanvasPixelsAt480'],smooth=smooth)
    d.text((x+8,y+222),'Below: actual native footprint / rest tint',font=font,fill=(145,184,202))
    d.text((x+8,y+310),str([round(v,2)for v in p['nativeCanvasPixelsAt480']])+' px canvas',font=font,fill='white')
sheet.save(OUT/'Previews/Body_Pairs_Inspection.png')

# Backgrounds are held fixed for object comparison and remain outside this art pack.
# Reuse the approved far-space tile only; no layer, speed or environmental art is authored here.
bgpath=ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground/BG_FarSpace.png'
bgim=Image.open(bgpath).convert('RGBA')
capture=ROOT/'Logs/PlayAcceptance/Native-3/Rendered/tutorial-22-InteractPurpleCore.png'
hudraw=Image.open(capture).convert('RGBA');hud=Image.new('RGBA',(480,270))
for rect in[(6,0,107,25),(445,0,480,48)]:hud.paste(hudraw.crop(rect),rect[:2])
def background(camera,output=1):
    a=np.array(bgim);w,h=480*output,270*output
    xx=(np.arange(w)/output-240+camera[0]*32*.08).astype(int)%bgim.width
    yy=(np.arange(h)/output-135-camera[1]*32*.08).astype(int)%bgim.height
    return tint(Image.fromarray(a[yy[:,None],xx[None,:]]),[.7,.9,1,1])
def scene(name,smooth,positions,camera=(0,0),after=False,output=1,bubbles=False):
    im=background(camera,output)
    for ident,pos,angle in positions:
        if after and ident=='Core_Purple':continue
        p=next(p for p in pairs if p['role']==ident);tex=body(ident,smooth);size=p['nativeCanvasPixelsAt480'];col=p['runtimeTintRest']
        if after and ident.startswith('Craft'):
            tex=Image.open(ROOT/p['postCursePixelReference']['path']).convert('RGBA');size=[12,12];col=[1,1,1,1]
        xy=[(240+(pos[0]-camera[0])*32)*output,(135-(pos[1]-camera[1])*32)*output]
        if bubbles and ident.startswith('Resource'):
            bc={'Resource_Credits':[1,.78,.12,.85],'Resource_Scrap':[.9,.42,.14,.85],'Resource_Alloy':[.72,.9,.96,.9],'Resource_Heal':[.35,1,.35,.85]}[ident]
            bubble=Image.open(ROOT/'Assets/Space Kit/UI/bubble.png').convert('RGBA')
            stamp(im,tint(bubble,bc),xy,[20.48*output,20.48*output],smooth=False)
        stamp(im,tint(tex,col),xy,[s*output for s in size],angle,smooth and not(after and ident.startswith('Craft')))
    im.alpha_composite(hud.resize(im.size,Image.Resampling.NEAREST))
    d=ImageDraw.Draw(im);d.rectangle((0,im.height-13*output,im.width,im.height),fill=(9,13,20,240))
    f=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',9*output)
    d.text((4*output,im.height-12*output),'OFFLINE MOCKUP / '+name+(' / pixel'if not smooth else' / smooth'),font=f,fill=(177,199,217))
    return im
records=[]
def compare(name,positions,camera,statePair):
    frames=[]
    for smooth,after,label in[(True,False,'Before'),(False,statePair,'After')]:
        im=scene(name,smooth,positions,camera,after);im.save(OUT/'Previews'/(name+'_'+label+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/(name+'_'+label+'_Inspection4x.png'));frames.append(im)
    board=Image.new('RGBA',(960,296),(14,21,29,255));dd=ImageDraw.Draw(board)
    for i,im in enumerate(frames):board.alpha_composite(im,(480*i,26));dd.text((480*i+5,5),['Curse absent / proposed smooth bodies','Curse present / current pixel bodies'if statePair else'Pixel-reference comparison / NOT an acquisition state'][i],font=font,fill='white')
    board.save(OUT/'Previews'/(name+'_Comparison.png'))
    records.append({'name':name,'camera':camera,'positions':positions,'statePair':statePair,'rotationAndScale':'Same pose and transforms in both; intentional Curse square and consumed core are explicit exceptions.'if statePair else'All objects held at identical pose/scale. Staged coverage sheet, not a reachable Tutorial checkpoint.'})

coverage=[('Craft_MachineGun',(-4.8,1.7),0),('Craft_Shotgun',(-2.6,1.7),0),('Craft_Sniper',(-.4,1.7),0),('Device_SignalRelay',(2.1,1.6),0),('Core_Purple',(4.7,1.2),0),('Harvest_Supply01',(-4.5,-.5),0),('Harvest_Wreck03',(-1.3,-.5),0),('Item_ShieldCell',(1,-.5),0),('Resource_Credits',(-3.4,-2.2),0),('Resource_Scrap',(-1.4,-2.2),0),('Resource_Alloy',(.6,-2.2),0),('Resource_Heal',(2.6,-2.2),0)]
compare('Coverage_Staged',coverage,(0,0),False)
compare('Relay_Persistent',[('Device_SignalRelay',(-8.9,15.33),0),('Craft_MachineGun',(-9.8,14.45),-35)],(-9.0,14.6),True)
compare('Core_Consumption',[('Core_Purple',(16,13),0),('Craft_MachineGun',(14,12.5),-55)],(14.5,12.5),True)
# A surviving uncollected pickup can retain its world position through acquisition.
compare('Pickup_Persistence_Conditional',[('Craft_MachineGun',(0,0),0),('Resource_Credits',(-1.7,.5),0),('Resource_Scrap',(-.8,.7),0),('Resource_Alloy',(.9,.7),0),('Resource_Heal',(1.8,.5),0)],(0,0),True)
scene('Coverage_Staged_direct_output',True,coverage,output=4).save(OUT/'Previews/Coverage_Smooth_DirectOutput_1920x1080.png')
for smooth,label in[(True,'Smooth'),(False,'PixelReference')]:
    im=scene('Coverage_with_existing_pickup_bubbles',smooth,coverage,bubbles=True)
    im.save(OUT/'Previews'/('Coverage_WithBubbles_'+label+'_480x270.png'))
    im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/('Coverage_WithBubbles_'+label+'_Inspection4x.png'))

# Anchor overlay is inspection-only, never part of exported art.
anchors={'centerFire':[16,2.1248],'machineGunLeft':[6.8352,7.7056],'machineGunRight':[25.2672,7.552],'exhaustLeft':[9.728,27.7248],'exhaustRight':[21.9136,27.904]}
anchorboard=Image.new('RGBA',(900,330),(15,23,30,255));dd=ImageDraw.Draw(anchorboard)
for i,ident in enumerate(['Craft_MachineGun','Craft_Shotgun','Craft_Sniper']):
    anchorboard.alpha_composite(body(ident,True),(i*300+22,40));dd.text((i*300+8,8),ident+' / +Y up',font=font,fill='white')
    for n,(x,y)in anchors.items():
        xx=i*300+22+x*8;yy=40+y*8;c=(255,193,88)if'Fire'in n or'Gun'in n else(110,230,203)
        dd.line((xx-4,yy,xx+4,yy),fill=c);dd.line((xx,yy-4,xx,yy+4),fill=c)
    dd.text((i*300+8,308),'Inherited anchors / no reposition proposed',font=font,fill=(151,184,205))
anchorboard.save(OUT/'Previews/Craft_Anchor_Inspection.png')
save('anchor-map.json',{'coordinateSystem':'Body source pixels, top-left; center at (16,16); multiply by 8 for new source coordinates. Inspection derives owner transforms, not runtime firing verification.','craftInheritedAnchorCoordinates':anchors,'playerTransforms':{'player':.6,'body':1.25,'effectiveBody':.75,'FirePointLocalAimRoot':[0,.542],'MGLeftLocalFirePoint':[-.358,-.218],'MGRightLocalFirePoint':[.362,-.212],'exhaustLeftLocalVisualRoot':[-.245,-.458],'exhaustRightLocalVisualRoot':[.231,-.465]},'deviceInteractionAnchorLocal':[0,1],'coreInteractionAnchorLocal':[0,1.2],'shieldPickupPromptAnchorLocal':[0,1.18],'pickupCenter':'Full canvas center; preserve SpriteRenderer visualRoot bob/pulse and PoolManager transforms.'})
save('Previews/mockup-provenance.json',{'label':'Offline art mockups, not Play Mode captures or Unity integration evidence.','native':[480,270],'orthographicSize':4.21875,'worldPixelsPerUnit':32,'background':'Existing pixel far-space held identical to isolate object changes. Other parallax layers, moving meteors and unrelated VFX omitted. Environment style switching belongs to pack 47.','backgroundReference':rel(bgpath),'hudReference':rel(capture),'hudCrops':[[6,0,107,25],[445,0,480,48]],'hudCaveat':'Saved capture HP/resource counters reused only as an overlap reference; not a new runtime state claim. Quest/dialogue omitted to avoid inventing a checkpoint.','effects':'Body-only comparisons omit pulse bubbles, aim/interaction markers, hits, projectiles and warnings. Additional WithBubbles views retain original RewardPickup bubble.png at 64/100 * root0.5 * child2 * 32 = 20.48 native pixels, current per-resource tints. No new bubble art. All still require integrated overlap checks.','poseRecords':records,'outputResolution':'1920x1080 direct sample is an illustration at saved project output baseline, not measured current window. Compare against 4x nearest native proof; no render-path change approved.'})
print('Packaged',len(pairs),'pairs;',sum(c['normalizedBoundsEqual']for c in checks),'exact normalized bounds;',len(list((OUT/'Previews').glob('*480x270.png'))),'native mockups')
