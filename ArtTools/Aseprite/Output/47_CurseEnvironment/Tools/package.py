"""Read-only binding audit, artwork measurements and offline comparison composition.
Production art is authored by build.lua, never by this inspection script.
"""
from audit import *
import numpy as np, math, shutil

def vec(t,key,axes='xy'):
    raw=field(t,key);return [float(re.search(a+r': ([\d.eE+-]+)',raw)[1])for a in axes]
def color(t):return vec(t,'m_Color','rgba')
def norm_bounds(im):
    b=im.getbbox();return [round(v/(im.width if i%2==0 else im.height),7)for i,v in enumerate(b)]if b else None
def centroid(a):
    yy,xx=np.indices(a.shape);return [float((xx*a).sum()/a.sum()+.5),float((yy*a).sum()/a.sum()+.5)]
ims={i['key']:i for i in json.loads(read(OUT/'Evidence/image-inventory.json'))};rows=json.loads(read(OUT/'Evidence/renderer-inventory.json'));ids=json.loads(read(OUT/'Evidence/meteor-pair-ids.json'));guid=json.loads(read(OUT/'Evidence/guid-paths.json'))
boot=blocks(ROOT/'Assets/01_Scenes/Boot.unity');tut=blocks(ROOT/'Assets/01_Scenes/Tutorial.unity')
allpairs=[];validation=[]
common={'spriteMode':'Single','meshType':'Full Rect','sRGB':True,'mipmaps':False,'compression':'None','alphaIsTransparency':True,'wrap':'Clamp','filter':'Bilinear','pivotNormalized':[.5,.5],'preserveOriginalGUID':True,'integrationStatus':'not integrated'}

for key,ident in ids.items():
    old=ims[key];new=OUT/'Exports'/f'{ident}_Smooth.png';im=Image.open(new).convert('RGBA');pi=Image.open(ROOT/old['reference']).convert('RGBA');a=np.array(im)[:,:,3];pa=np.array(pi)[:,:,3]
    down=a.reshape(pi.height,8,pi.width,8).mean((1,3));union=np.logical_or(down>127,pa>0).sum();iou=float(np.logical_and(down>127,pa>0).sum()/union)
    center=centroid(a);pc=centroid(pa);delta=[center[i]/8-pc[i]for i in range(2)]
    uses=[]
    for r in rows:
        if r['key']!=key or not('MenuAsteroid'in r['path']or'Meteor'in r['asset']):continue
        use={k:r[k]for k in ['asset','fileID','path','rendererType']};use['transformSerialized']=r['transform'];use['tint']=color(r['serialized'])
        if 'Boot'in r['asset']:
            use['rectLogicalPixels']=vec(r['transform'],'m_SizeDelta');use['savedPositionLogicalPixels']=vec(r['transform'],'m_AnchoredPosition');use['preserveAspect']=True
        uses.append(use)
    pair={'pairID':ident,'role':'moving menu UI asteroid'if 'menu'in ident else'Tutorial MeteorObstacle visual','pixel':{'retainedReference':old['path'],'source':None,'sourceNote':'Existing Space Kit PNG is the original master available locally; no editable source found for this asset. Retained unchanged.','guid':old['GUID'],'fileID':old['fileID'],'dimensions':list(pi.size),'pivot':old['pivot'],'ppu':old['ppu'],'normalizedVisibleBoundsTopLeft':norm_bounds(pi),'sha256':sha(ROOT/old['path'])},'nonPixel':{'source':rel(OUT/'Sources'/f'{ident}_Smooth.aseprite'),'export':rel(new),'dimensions':list(im.size),'pivot':[.5,.5],'ppu':800,'normalizedVisibleBoundsTopLeft':norm_bounds(im),'sha256':sha(new),'layers':6,'import':dict(common,maxSize=max(im.size))},'uses':uses,'worldCanvasSizeUnscaled':[pi.width/old['ppu'],pi.height/old['ppu']],'sizingRule':'Keep explicit UI RectTransform size; do not SetNativeSize.'if'menu'in ident else'Canvas / PPU unchanged: new dimensions are 8x and PPU 100 -> 800. Keep all root/visual transforms, colliders, runtime scale and rotation.','persistsAcrossCurse':'Yes while object is alive; no replacement/reinstantiation is needed for art selection.','damageVariants':'None required by current MeteorObstacle; hit/break VFX remain owned by gameplay.'}
    allpairs.append(pair)
    validation.append({'pairID':ident,'silhouetteIoUAtOriginalGrid':round(iou,6),'alphaCentroidDeltaInOriginalPixels':delta,'originalBounds':norm_bounds(pi),'smoothBounds':norm_bounds(im),'boundsEqual':norm_bounds(pi)==norm_bounds(im),'partialAlphaPixels':int(((a>0)&(a<255)).sum()),'opaqueColors':len(np.unique(np.array(im)[a==255,:3],axis=0))})

for n,pack,factor,renderer in [('BG_FarSpace','35_FarSpace',.08,'1311494684'),('BG_MidDistanceSpace','36_MidDistanceSpace',.28,'1528254395'),('BG_NearDebris','37_NearDebris',.6,'683212591')]:
    old=ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/f'{n}.png';new=OUT/'Exports'/f'{n}_Smooth.png';im=Image.open(new).convert('RGBA');a=np.array(im)
    r=next(r for r in rows if r['fileID']==renderer and 'Tutorial'in r['asset']);oi=ims[r['key']]
    allpairs.append({'pairID':n,'role':{'BG_FarSpace':'opaque far space / four authoring layers','BG_MidDistanceSpace':'transparent middle plane / four authoring layers','BG_NearDebris':'transparent near salvage / four authoring layers'}[n],'pixel':{'source':f'ArtTools/Aseprite/Output/{pack}/{n}.aseprite','retainedReference':rel(old),'packExport':f'ArtTools/Aseprite/Output/{pack}/{n}.png','guid':oi['GUID'],'fileID':oi['fileID'],'dimensions':list(im.size),'ppu':32,'pivot':[.5,.5],'normalizedVisibleBoundsTopLeft':norm_bounds(Image.open(old).convert('RGBA')),'sha256':sha(old)},'nonPixel':{'source':rel(OUT/'Sources'/f'{n}_Smooth.aseprite'),'export':rel(new),'dimensions':list(im.size),'ppu':32,'pivot':[.5,.5],'normalizedVisibleBoundsTopLeft':norm_bounds(im),'sha256':sha(new),'layers':4,'import':dict(common,wrap='Repeat',maxSize=max(im.size),alphaIsTransparency=n!='BG_FarSpace')},'uses':[{'asset':r['asset'],'fileID':r['fileID'],'path':r['path'],'rendererType':'SpriteRenderer','savedRendererSerialized':r['serialized']}],'tileWorldSize':[im.width/32,im.height/32],'phaseFactorUnchanged':factor,'tutorialTintUnchanged':[.7,.9,1,1],'sizingRule':'Preserve SpriteRenderer Tiled Continuous and the current camera coverage algorithm; no trim, padding or atlas rotation. Same canvas and PPU also retain phase quantization.','persistsAcrossCurse':'Same live RegionParallax renderer before and after acquisition.'})
    validation.append({'pairID':n,'seamXEqual':bool(np.array_equal(a[:,0],a[:,-1])),'seamYEqual':bool(np.array_equal(a[0],a[-1])),'partialAlphaPixels':int(((a[:,:,3]>0)&(a[:,:,3]<255)).sum()),'meanLuma':float((a[:,:,:3]@np.array([.2126,.7152,.0722])).mean()),'packExportMatchesProduction':sha(old)==sha(ROOT/f'ArtTools/Aseprite/Output/{pack}/{n}.png')})

stars=[]
for m in re.finditer(r'  - \{fileID: (\d+)\}',boot['224558126'].split('  authoredAsteroidRects:')[0]):
    tid=m[1];tr=boot[tid];gid=ref(tr,'m_GameObject');ir=next((k for k,t in boot.items()if ref(t,'m_GameObject')==gid and'm_Sprite:'in t),None)
    stars.append({'asset':'Assets/01_Scenes/Boot.unity','fileID':ir,'path':'BootMainMenuUI/Background/'+field(boot[gid],'m_Name'),'rectFileID':tid,'position':vec(tr,'m_AnchoredPosition'),'size':vec(tr,'m_SizeDelta'),'tint':color(boot[ir]),'pixelReference':'Unity UI Image null sprite / built-in white quad'})
allpairs.append({'pairID':'UI_MenuStar','role':'30 independently tinted stationary menu UI stars','pixel':{'retainedReference':'Unity UI Image null sprite, built-in white quad','source':None,'dimensions':'per-instance RectTransform, typically 1 or 2 logical pixels','pivot':[.5,.5]},'nonPixel':{'source':rel(OUT/'Sources/UI_MenuStar_Smooth.aseprite'),'export':rel(OUT/'Exports/UI_MenuStar_Smooth.png'),'dimensions':[32,32],'pivot':[.5,.5],'ppu':100,'normalizedVisibleBoundsTopLeft':[0,0,1,1],'import':dict(common,maxSize=32)},'uses':stars,'sizingRule':'Keep each existing RectTransform and Image.color/alpha. Do not set native size; no parallax or drift added.','persistsAcrossCurse':'Same authored star Images; only sprite selection differs.'})
allpairs.append({'pairID':'UI_MenuVoid','role':'untextured menu void base, shared by both treatments','pixel':{'retainedReference':'Boot.unity Image 224558127, null sprite; color [0.025,0.035,0.055,1]','source':None},'nonPixel':{'retainedReference':'Same untextured solid-color UI fill; smooth already, no new bitmap needed.'},'uses':[{'asset':'Assets/01_Scenes/Boot.unity','fileID':'224558127','path':'BootMainMenuUI/Background'}],'dimensions':'stretch to parent 480x270 logical Canvas','pivot':[.5,.5],'ppu':'not applicable, UI fill','normalizedVisibleBoundsTopLeft':[0,0,1,1],'sizingRule':'Preserve anchors (0,0)..(1,1), sizeDelta zero, tint and hierarchy.'})

# Resolve the actual six spawn references, including the duplicate-looking Small_3 filename.
flow=next(c for c in json.loads(read(OUT/'Evidence/consumer-inventory.json'))if c['script'].endswith('TutorialFlowController.cs'))
uids=re.findall(r'guid: (\w+)',flow['serialized'].split('  decorationPrefabs:')[1].split('  decorationPositions:')[0]);positions=[[-14,5],[-8,14],[-2,-15],[7,14],[15,-6],[3,7]]
decor=[]
for i,uid in enumerate(uids):
    pf=guid[uid];r=next(r for r in rows if r['asset']==pf and r['key']in ids);ident=ids[r['key']];scale=.72+(i%4)*.11;p=next(p for p in allpairs if p['pairID']==ident)
    behavior=next(c for c in json.loads(read(OUT/'Evidence/consumer-inventory.json'))if c['asset']==pf and c['script'].endswith('MeteorObstacle.cs'))
    decor.append({'index':i,'prefab':pf,'prefabGUID':uid,'pairID':ident,'position':positions[i],'rotationDegrees':(i*53+17)%360,'runtimeScaleMultiplier':scale,'rootAndVisualLocalScale':[1,1,1],'canvasPixelsAt480':p['pixel']['dimensions'][0]/100*scale*32,'motionModeSerialized':field(behavior['serialized'],'motionMode'),'spawnOwner':'TutorialFlowController.CreateAuthoredDecorations','lifetime':'Created at Start; retained across steps/Curse until destroyed by gameplay or OnDestroy.','movingRule':'Existing movingSmallMeteorCount=1; only first RigidbodyDrift decoration is enabled to move. No art-owned motion.'})
    p['tutorialSpawn']=decor[-1]
manifest={'version':1,'status':'art deliverables; Unity integration and acceptance pending','contract':{'curseAbsent':'nonPixel','cursePresent':'pixel','stateAuthority':'PermanentProgress.HasPersistentStoryTrait(bound pixel_curse definition). Existing gameplay presentation adapter: PlayerVisualStateController.IsCursed / CurseStateChanged. Menu must query saved possession via developer-owned lifecycle.','noSceneOrTimerInference':True},'pairCount':len(allpairs),'newSources':14,'newExports':14,'pairs':allpairs,'tutorialDecorations':decor,'excluded':[{'asset':'31_RegionBackground/BG_Tutorial','reason':'Inactive RegionPlateVisual metadata in active three-layer Tutorial parallax path; not a main menu plate.'},{'asset':'Tutorial __Generated_SpaceBackground / AuthoredStarfield, planet and old debris','reason':'Legacy root deactivated by BeginRegionPresentation.'},{'asset':'PF_DynamicSpaceBackgroundLite','reason':'Tutorial dynamicLitePrefab binding is null; not a live background consumer here.'},{'asset':'Menu CursedPasser','reason':'Existing timed Curse character/VFX, not an environment meteor or an authoritative Curse possession indicator. Preserved, no new treatment assigned.'},{'asset':'Other region backgrounds, gameplay rewards, damage VFX','reason':'Outside scope.'}],'renderingEvidence':{'nativeReview':[480,270],'tutorialOrthoSize':4.21875,'worldPixelsPerUnitAtNative':32,'menuCanvas':'Screen Space Overlay / 480x270 reference / not PixelPerfect','tutorialCameraTargetTexture':None,'tutorialPixelPerfectCameraComponentFound':False,'configuredStandaloneResolution':[1920,1080],'liveWindowResolution':'Not measured in this art-only pass; display settings and OS can override project defaults.','note':'No rendering-resolution change is proposed. Smooth artwork can still appear pixelated when sampled/rendered at 480x270 and enlarged. Verify the actual runtime render path; saved Tutorial camera has no target RT or PixelPerfectCamera component.'}}
starPair=next(p for p in allpairs if p['pairID']=='UI_MenuStar')
starPair['pixel'].update(normalizedVisibleBoundsTopLeft=[0,0,1,1],ppu=100,textureFileID=0,guid=None)
starPair['nonPixel'].update(sha256=sha(ROOT/starPair['nonPixel']['export']),layers=1)
save('pair-manifest.json',manifest);save('Evidence/art-measurements.json',validation)

# Offline review composition only. Capture pixels are reused as UI/player review overlays.
font=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',10);tiny=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',7)
def label(im,text):
    d=ImageDraw.Draw(im);box=d.textbbox((0,0),text,font=tiny);w=box[2]+4;d.rectangle((im.width-w,im.height-10,im.width,im.height),fill=(3,8,14,255));d.text((im.width-w+2,im.height-10),text,font=tiny,fill=(180,205,215,255))
def tint(im,c):return Image.fromarray((np.array(im).astype(float)*np.array(c)).clip(0,255).astype('uint8'))
def stamp(dst,src,center,size,angle,smooth):
    src=src.resize((max(1,round(size[0])),max(1,round(size[1]))),Image.Resampling.LANCZOS if smooth else Image.Resampling.NEAREST)
    if angle:src=src.rotate(angle,resample=Image.Resampling.BICUBIC if smooth else Image.Resampling.NEAREST,expand=True)
    dst.alpha_composite(src,(round(center[0]-src.width/2),round(center[1]-src.height/2)))
def comparison(name,left,right):
    sheet=Image.new('RGBA',(960,296),(14,21,29,255));sheet.alpha_composite(left,(0,26));sheet.alpha_composite(right,(480,26));d=ImageDraw.Draw(sheet);d.text((6,5),'MOCKUP / CURSE ABSENT - smooth',font=font,fill='white');d.text((486,5),'MOCKUP / CURSE PRESENT - retained pixel',font=font,fill='white');sheet.save(OUT/'Previews'/f'{name}_Comparison.png')

menuCapture=ROOT/'Logs/PlayAcceptance/ResultCheck/Rendered/boot-native.png';tutCapture=ROOT/'Logs/FeedbackPolish3/Tutorial/Rendered/01-dash-instruction-anticipation.png'
menuUI=Image.new('RGBA',(480,270));menuRaw=Image.open(menuCapture).convert('RGBA');menuUI.paste(menuRaw.crop((8,31,210,240)),(8,31))
tutUI=Image.new('RGBA',(480,270));tutRaw=Image.open(tutCapture).convert('RGBA')
for rect in [(6,0,106,24),(134,11,347,56)]:tutUI.paste(tutRaw.crop(rect),rect[:2])
playerRect=(197,125,242,171);pcrop=tutRaw.crop(playerRect);ar=np.array(pcrop);ar[:,:,3]=np.where(ar[:,:,:3].max(2)>35,255,0);pcrop=Image.fromarray(ar)
menuRows=sorted([r for r in rows if 'Boot.unity'in r['asset']and'MenuAsteroid'in r['path']],key=lambda r:r['path'])
menuPos=[(105,8),(224,217),(351,43),(426,118),(298,197),(443,245),(350,141)]
reviewRecords=[]
def menu(smooth,output=1,startup=False):
    im=Image.new('RGBA',(480*output,270*output),(6,9,14,255))
    for s in stars:
        tex=Image.open(OUT/'Exports/UI_MenuStar_Smooth.png').convert('RGBA')if smooth else Image.new('RGBA',(2,2),'white')
        stamp(im,tint(tex,s['tint']),((240+s['position'][0])*output,(135-s['position'][1])*output),(s['size'][0]*output,s['size'][1]*output),0,smooth)
    for i,r in enumerate(menuRows):
        pair=next(p for p in allpairs if p['pairID']==ids[r['key']]);src=ROOT/pair['nonPixel']['export']if smooth else ROOT/pair['pixel']['retainedReference'];size=vec(r['transform'],'m_SizeDelta');q=vec(r['transform'],'m_LocalRotation','zw');angle=math.degrees(2*math.atan2(*q));position=vec(r['transform'],'m_AnchoredPosition')
        center=(240+position[0],135-position[1])if startup else menuPos[i]
        stamp(im,tint(Image.open(src).convert('RGBA'),color(r['serialized'])),(center[0]*output,center[1]*output),(size[0]*output,size[1]*output),angle,smooth)
    im.alpha_composite(menuUI.resize(im.size,Image.Resampling.NEAREST));label(im,'OFFLINE MOCKUP'if output==1 else'OFFLINE MOCKUP - configured 1920x1080 comparison, not measured live output')
    return im

for startup in [False,True]:
    name='Menu_SavedStartup'if startup else'Menu_DriftInspection';pair=[]
    for smooth,state in [(True,'CurseAbsent'),(False,'CursePresent')]:
        im=menu(smooth,startup=startup);im.save(OUT/'Previews'/f'{name}_{state}_480x270.png');pair.append(im)
    comparison(name,*pair)
    reviewRecords.append({'name':name,'menuPositions':'saved offscreen initial positions'if startup else'explicit illustrative in-bounds motion snapshot; not a simulated runtime timestamp','positions':None if startup else menuPos,'sharedState':'Same Rect sizes, positions, rotations, instance tints, UI and canvas across treatment pair.'})
menu(True,4).save(OUT/'Previews/Menu_Smooth_DirectOutput_1920x1080.png')
menu(True).resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews/Menu_Smooth_LowResolutionPath_1920x1080.png')

def bg(smooth,camera,output):
    W,H=480*output,270*output;im=Image.new('RGBA',(W,H))
    wx=(np.arange(W)+.5)/(32*output)-7.5+camera[0];wy=4.21875-(np.arange(H)+.5)/(32*output)+camera[1]
    for n,f in [('BG_FarSpace',.08),('BG_MidDistanceSpace',.28),('BG_NearDebris',.6)]:
        path=OUT/'Exports'/f'{n}_Smooth.png'if smooth else ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/f'{n}.png';a=np.array(Image.open(path).convert('RGBA'));N=len(a)
        phase=[round(c*f*32)/32 for c in camera];cx,cy=camera[0]-phase[0],camera[1]-phase[1]
        u=(wx-cx)*32-.5;v=N-.5-(wy-cy)*32
        ix=np.floor(u).astype(int);iy=np.floor(v).astype(int)
        if smooth:
            fx=(u-ix)[None,:,None];fy=(v-iy)[:,None,None];res=(a[iy[:,None]%N,ix[None,:]%N]*(1-fx)+a[iy[:,None]%N,(ix[None,:]+1)%N]*fx)*(1-fy)+(a[(iy[:,None]+1)%N,ix[None,:]%N]*(1-fx)+a[(iy[:,None]+1)%N,(ix[None,:]+1)%N]*fx)*fy
        else:res=a[np.round(v).astype(int)[:,None]%N,np.round(u).astype(int)[None,:]%N]
        im.alpha_composite(tint(Image.fromarray(res.astype('uint8')),[.7,.9,1,1]))
    return im
def tutorial(smooth,camera,output=1):
    im=bg(smooth,camera,output)
    for d in decor:
        p=next(p for p in allpairs if p['pairID']==d['pairID']);src=ROOT/p['nonPixel']['export']if smooth else ROOT/p['pixel']['retainedReference']
        xy=((240+(d['position'][0]-camera[0])*32)*output,(135-(d['position'][1]-camera[1])*32)*output);s=d['canvasPixelsAt480']*output
        if -100<xy[0]<im.width+100 and -100<xy[1]<im.height+100:stamp(im,Image.open(src).convert('RGBA'),xy,(s,s),d['rotationDegrees'],smooth)
    im.alpha_composite(tutUI.resize(im.size,Image.Resampling.NEAREST));im.alpha_composite(pcrop.resize((pcrop.width*output,pcrop.height*output),Image.Resampling.NEAREST),(playerRect[0]*output,playerRect[1]*output));label(im,'OFFLINE MOCKUP')
    return im
for name,camera in [('Tutorial_Large1',[-3.5,-14]),('Tutorial_Large2',[13.5,-5]),('Tutorial_MovingSmall',[-13,4])]:
    pair=[]
    for smooth,state in [(True,'CurseAbsent'),(False,'CursePresent')]:
        im=tutorial(smooth,camera);im.save(OUT/'Previews'/f'{name}_{state}_480x270.png');im.resize((1920,1080),Image.Resampling.NEAREST).save(OUT/'Previews'/f'{name}_{state}_Inspection4x.png');pair.append(im)
    comparison(name,*pair);reviewRecords.append({'name':name,'cameraWorld':camera,'orthoSize':4.21875,'state':'Same camera, decorations at authored spawn pose, rotation and scale; first moving meteor frozen at spawn for comparison; HUD/player/warning pixels held constant. Not a Tutorial checkpoint capture.'})
tutorial(True,[-3.5,-14],4).save(OUT/'Previews/Tutorial_Smooth_DirectOutput_1920x1080.png')

# Geometric comparison boards: consistent canvas position and scale, not cropped to fit.
sheet=Image.new('RGBA',(1000,900),(17,24,31,255));dd=ImageDraw.Draw(sheet)
for i,p in enumerate(allpairs[:10]):
    x=(i%5)*200;y=(i//5)*450;old=Image.open(ROOT/p['pixel']['retainedReference']).convert('RGBA');new=Image.open(ROOT/p['nonPixel']['export']).convert('RGBA')
    dd.text((x+4,y+4),p['pairID'].replace('MET_',''),font=font,fill='white')
    for j,(im,smooth)in enumerate([(old,False),(new,True)]):
        stamp(sheet,im,(x+100,y+120+j*205),(176,176),0,smooth);dd.text((x+4,y+24+j*205),'PIXEL retained'if j==0 else'SMOOTH / matched canvas',font=font,fill=(145,184,202,255))
sheet.save(OUT/'Previews/Meteor_Pairs_Inspection.png')
for n in ['BG_FarSpace','BG_MidDistanceSpace','BG_NearDebris']:
    for smooth,state in [(True,'Smooth'),(False,'Pixel')]:
        p=OUT/'Exports'/f'{n}_Smooth.png'if smooth else ROOT/'Assets/Art/ApprovedIntegration/ParallaxBackground'/f'{n}.png';tile=Image.open(p).convert('RGBA');repeat=Image.new('RGBA',(tile.width*2,tile.height*2))
        for y in range(2):
            for x in range(2):repeat.alpha_composite(tile,(x*tile.width,y*tile.height))
        repeat.save(OUT/'Previews'/f'{n}_{state}_Seam2x2.png')
save('Previews/mockup-provenance.json',{'label':'All composed images are offline mockups, not new Play Mode captures. Seam proofs and material boards are inspection views.','menuUIReference':rel(menuCapture),'tutorialUIPlayerWarningReference':rel(tutCapture),'captureHashes':[sha(menuCapture),sha(tutCapture)],'menuCrop':[8,31,210,240],'tutorialCrops':[[6,0,106,24],[134,11,347,56]],'playerWarningCrop':playerRect,'uiCaveat':'Reused saved capture pixels. Current Boot menu strings and Tutorial dash-instruction role inspected; values/active objective are illustrative and not current session evidence. No essential UI text regenerated or baked into runtime exports.','pairs':reviewRecords,'largeOutput':'1920x1080 is the saved project/display label baseline, not an observed live window. Direct-output mockups are sampling comparisons, not a proposed render-path change.'})
print('Pack:',len(allpairs),'manifest records; measurements',len(validation),'native mockups',len(list((OUT/'Previews').glob('*480x270.png'))))
