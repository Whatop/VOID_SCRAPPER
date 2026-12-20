from audit import *
import numpy as np,math
plans=json.loads(read(OUT/'Sources/construction.json'));images={r['key']:r for r in json.loads(read(OUT/'Evidence/images.json'))}
proof={r['id']:r for r in json.loads(read(OUT/'Evidence/source-export-validation.json'))}
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',10)
def export(p,i):return OUT/'Exports'/(p['id']+'_Smooth'+(''if len(p['frames'])==1 else'_f%02d'%i)+'.png')
def norm(im):
 b=im.getbbox();return[b[0]/im.width,b[1]/im.height,b[2]/im.width,b[3]/im.height]if b else None
def stamp(dst,im,pos,size,nearest=False):
 im=im.resize(tuple(max(1,round(v))for v in size),Image.Resampling.NEAREST if nearest else Image.Resampling.LANCZOS);dst.alpha_composite(im,(round(pos[0]-im.width/2),round(pos[1]-im.height/2)))
rows=[];checks=[];sheet=Image.new('RGBA',(1200,6*246),(14,21,30,255));d=ImageDraw.Draw(sheet)
for n,p in enumerate(plans):
 px=images[p['frames'][0]['key']];W,H=p['width']*8,p['height']*8;sc=p['ownerScale'];native=[p['width']/px['ppu']*32*sc[0],p['height']/px['ppu']*32*sc[1]]
 frames=[];x=n%3*400;y=n//3*246
 d.text((x+8,y+8),p['id'],fill='white',font=font);d.text((x+8,y+27),'pixel reference                 new smooth / editable',fill=(151,181,198),font=small)
 for i,f in enumerate(p['frames']):
  old=Image.open(ROOT/images[f['key']]['reference']).convert('RGBA');new=Image.open(export(p,i)).convert('RGBA');a=np.array(new)[:,:,3]
  if i==0:
   s=130/max(old.size);stamp(sheet,old,(x+100,y+106),(old.width*s,old.height*s),True);stamp(sheet,new,(x+290,y+106),(old.width*s,old.height*s))
   stamp(sheet,old,(x+100,y+201),native,True);stamp(sheet,new,(x+290,y+201),native)
  rr=images[f['key']];error=0 if norm(old)==norm(new)else None
  if norm(old)and norm(new):error=max(abs(norm(old)[k]-norm(new)[k])*[old.width,old.height][k%2]for k in range(4))
  checks.append(dict(id=p['id'],frame=i,dimensions=list(new.size),sourceExportPixelMismatches=proof[p['id']]['sourceExportPixelMismatches'][i],normalizedBoundsPixel=norm(old),normalizedBoundsSmooth=norm(new),envelopeDifferenceOriginalPixels=error,transparentPixels=int((a==0).sum()),partialAlphaPixels=int(((a>0)&(a<255)).sum()),opaquePixels=int((a==255).sum()),sameBlankState=(old.getbbox()is None)==(new.getbbox()is None),worldSizeEqual=W/p['ppu']==old.width/px['ppu']and H/p['ppu']==old.height/px['ppu'],sheetCell=[i*W,0,W,H],aseDurationMs=f['aseDurationMs'],durationExactSeconds=f['duration'],durationQuantizationMs=None if not f['duration']else f['aseDurationMs']-f['duration']*1000,edgeContactInherited=bool(norm(old)and any(v in(0,1)for v in norm(old)))))
  frames.append(dict(index=i,pixel=dict(path=rr['path'],guid=rr['GUID'],fileID=rr['fileID'],rectBottomLeft=rr['rectBottomLeft'],normalizedBounds=norm(old)),export=rel(export(p,i)),sheetRectBottomLeft=[i*W,0,W,H],normalizedBounds=norm(new),startSeconds=p['times'][i],durationExactSeconds=f['duration'],aseDurationMs=f['aseDurationMs'],blank=new.getbbox()is None))
 d.text((x+8,y+170),'Native display below / canvas '+str([round(v,2)for v in native])+' px',fill=(151,181,198),font=small)
 d.text((x+8,y+228),str(len(frames))+' frame(s) / '+str(p['ppu'])+' PPU / '+p['forward'],fill=(151,181,198),font=small)
 rows.append(dict(pairID='PC49_'+p['id'],classification='new',source=rel(OUT/'Sources'/(p['id']+'_Smooth.aseprite')),sourceSha256=sha(OUT/'Sources'/(p['id']+'_Smooth.aseprite')),dimensions=[W,H],pivot=p['pivot'],ppu=p['ppu'],pixelPPU=px['ppu'],forwardAxis=p['forward'],worldCanvas=[W/p['ppu'],H/p['ppu']],nativeCanvasPixels=native,ownerScale=sc,rendererBindings=p['rendererBindings'],uses=p['uses'],frames=frames,sheet=rel(OUT/'Exports'/(p['id']+'_Smooth_sheet.png'))if len(frames)>1 else None,tag=p['tag'],loop=p['loop'],clip=p.get('clip'),phaseOwner=p.get('phaseOwner'),clipStopSeconds=p['stop'],ownerLifetimeSeconds=p['lifetime'],notes=p.get('note','Preserve the owner transform, rotation correction, tint, animation phase and expiry. Static document duration is not animation.'),importSettings=dict(textureType='Sprite (2D and UI)',spriteMode='Multiple for horizontal sheet; Single for individual frames',filter='Bilinear proposed for smooth only; retained pixel remains Point',mipmaps=False,compression='None',sRGB=True,alphaIsTransparency=True,wrap='Clamp',mesh='Full Rect',trim=False,atlasRotation=False,maxTextureSize=2**math.ceil(math.log2(max(W*len(frames),H))))))
sheet.save(OUT/'Previews/Combat_Pairs_Inspection.png')
save('Evidence/art-validation.json',checks)
reused=[]
for p in json.loads(read(ROOT/'ArtTools/Aseprite/Output/48_PreCurseObjects/pair-manifest.json'))['pairs']:
 if p['role'].startswith('Craft_'):reused.append(dict(pairID=p['pairID'],classification='reused',role=p['role'],nonPixel=p['nonPixel'],pixel=p['pixel'],runtimeBodyRenderer=p['runtimeBodyRenderer'],effectiveRestScaleInTutorial=p['effectiveRestScaleInTutorial'],postCursePixelReference=p['postCursePixelReference'],sourceManifest='ArtTools/Aseprite/Output/48_PreCurseObjects/pair-manifest.json'))
save('combat-manifest.json',dict(status='ART ONLY. No Unity integration or acceptance.',units='Top-left normalized alpha bounds; Unity bottom-left pivot. At rest ortho 4.21875, 32 native pixels/world unit. New canvas and PPU both x8.',authority='Actual Curse possession, never scene name or Tutorial checkpoint. Preserve intentional player body -> CurseBase square.',new=rows,reused=reused))
print('Manifest:',len(rows),'new masters;',len(reused),'reused craft bodies;',len(checks),'frames; bound deltas',max(c['envelopeDifferenceOriginalPixels']or 0 for c in checks))
