from audit import *
import math,numpy as np
facts=json.loads(read(OUT/'Evidence/current-geometry.json'));images={r['key']:r for r in json.loads(read(OUT/'Evidence/images.json'))}
ids=['MachineGun','Shotgun','Sniper','EnemyBasic'];oldkeys=['2da69cc1c7dfd1642ae26cc7f68a2c85_-1300307241','d6e89a8e98ada984186b925f7de7f222_559467322','0a01a15354de8284084df96f5005102f_1093536261','b547449570c4fc047b26e72fbe0a305a_21300000']
scenes=[]
for f in facts:
 entries=f['entries'];enemy='Enemy_Basic' in f['asset'];body=next(x for x in entries if x['type']=='SpriteRenderer'and (x['transform']['path']=='Enemy_Basic'if enemy else x['transform']['path'].endswith('/Body_StaticSprite')));bt=body['transform'];sx,sy=bt['worldScale'];bx,by=bt['worldPositionAtSavedRest']
 anchors=[]
 for e in entries:
  if e['type']!='Transform':continue
  t=e['transform'];n=t['path'].split('/')[-1]
  if not any(a.lower()in n.lower()for a in ['firepoint','exhaust'])and e['fileID']not in ['4067529883599593599','3077860321395333832']:continue
  x,y=t['worldPositionAtSavedRest'];anchors.append(dict(name=n,path=t['path'],transformFileID=e['fileID'],localPosition=t['localPosition'],worldOffset=[x-bx,y-by],normalizedTopLeft=[.5+(x-bx)/sx,.5-(y-by)/sy],pixel32=[16+(x-bx)/sx*32,16-(y-by)/sy*32]))
 colliders=[{k:v for k,v in e.items()if k!='serialized'}for e in entries if 'Collider2D'in e['type']]
 scenes.append(dict(sceneOrPrefab=f['asset'],bodyRendererFileID=body['fileID'],path=bt['path'],bodyWorldScale=bt['worldScale'],bodyWorldPositionAtSavedRest=bt['worldPositionAtSavedRest'],newNativeCanvas=[sx*32,sy*32],anchors=anchors,colliders=colliders))
save('anchor-collider-map.json',scenes)
pairs=[]
for ident,key in zip(ids,oldkeys):
 old=images[key];r=dict(pairID='craft.'+ident,identity=ident,existingPixel=dict(path=old['path'],GUID=old['GUID'],fileID=old['fileID'],spriteRect=old['rectBottomLeft'],ppu=old['ppu'],normalizedBounds=[old['bounds'][i]/old['rectBottomLeft'][2+i%2]for i in range(4)]),styles={},forwardAxis='+Y (image up)',pivot=[.5,.5],canvasWorldSizeBeforeTransform=[1,1],animation='Static, one frame. No tags or playback timing.',ownerReference=scenes[-1]if ident=='EnemyBasic'else scenes[0])
 r['priorSmoothReference']=('ArtTools/Aseprite/Output/49_PreCurseCombat/Exports/Enemy_Basic_Smooth.png'if ident=='EnemyBasic'else'ArtTools/Aseprite/Output/48_PreCurseObjects/Exports/Craft_'+ident+'_Smooth.png')
 for style,n in [('Smooth',512),('Pixel',32)]:
  stem=ident+'_'+style;im=Image.open(OUT/'Exports'/(stem+'.png')).convert('RGBA');a=np.array(im);b=im.getchannel('A').getbbox();r['styles'][style]=dict(source=rel(OUT/'Sources'/(stem+'.aseprite')),export=rel(OUT/'Exports'/(stem+'.png')),dimensions=[n,n],PPU=n,pivot=[.5,.5],alphaBoundsTopLeftExclusive=list(b),normalizedBounds=[v/n for v in b],filter='Bilinear'if style=='Smooth'else'Point',alphaValues=len(np.unique(a[:,:,3])),visibleColorCount=len(np.unique(a[a[:,:,3]>0,:3],axis=0)))
 r['nativeCanvasTutorial']=[19.2,19.2]if ident=='EnemyBasic'else[24,24]
 r['obsoleteSquareNativeCanvas']=[12,12]if ident!='EnemyBasic'else None
 pairs.append(r)
fragments=[]
for ident in ids[:3]:
 for style,n in [('Smooth',512),('Pixel',32)]:
  for name,pivot,offset,fid in [('UpperLeft',[.3,.7],[-.25,.25],'1345951879'),('UpperRight',[.7,.7],[.25,.25],'53565300'),('LowerLeft',[.3,.3],[-.25,-.25],'905215247'),('LowerRight',[.7,.3],[.25,-.25],'1277484240')]:
   stem=f'{ident}_{style}_Death_{name}';fragments.append(dict(pairID=f'death.{ident}.{name}',style=style,source=rel(OUT/'Sources'/(stem+'.aseprite')),export=rel(OUT/'Exports'/(stem+'.png')),dimensions=[n,n],PPU=n/1.25,pivot=pivot,existingTutorialRendererFileID=fid,existingPartLocalPosition=offset,canvasWorldBeforeTransform=[1.25,1.25],tutorialPartWorldScale=.6,expeditionPartWorldScale=.36,quarter=name,filter='Bilinear'if style=='Smooth'else'Point',timing='Static; retain ShipDeathBreakup motion and lifetime.'))
matrix={'muchingun_ship':dict(MachineGun='MachineGun',Shotgun='MachineGun',Sniper='MachineGun'),'shotgun_ship':dict(MachineGun='MachineGun',Shotgun='Shotgun',Sniper='Shotgun'),'sniper_ship':dict(MachineGun='MachineGun',Shotgun='Sniper',Sniper='Sniper')}
save('pair-manifest.json',dict(contract='Resolve existing ship/weapon identity first, then actual loaded Curse possession. No square override.',pairs=pairs,deathFragments=fragments,existingIdentityFallbackMatrix=matrix,commonImport=dict(type='Sprite Single',mesh='Full Rect',wrap='Clamp',alphaIsTransparency=True,sRGB=True,mipmaps=False,compression='None',NPOTScale='None',trim=False,atlasRotation=False),runtimeBindingStatus='Not integrated; proposed additive imports.'))
print('4 hull pairs, 24 quarter exports, exact identity and owner maps.')
