-- Original compact player shots. References are copied and used only in review images.
local src=assert(app.params.sourceDir);local out=assert(app.params.outputDir)
local H=dofile(assert(app.params.helperPath));local pc=app.pixelColor
local put,rect,line,diamond=H.put,H.rect,H.line,H.diamond
local function image(w,h)return Image(w,h,ColorMode.RGB)end
local function rgb(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local function write(name,value)local f=assert(io.open(out..'/'..name,'w'));f:write(json.encode(value));f:close()end
local function render(s,f)local im=image(s.width,s.height);im:drawSprite(s,f,Point(0,0));return im end
local extra={['5']={'111','100','110','001','110'},['7']={'111','001','010','010','010'},['9']={'111','101','111','001','110'}}
local function text(im,label,x,y,c,n)
 for i=1,#label do local ch=label:sub(i,i);local xx=x+(i-1)*4*n
  if extra[ch]then for yy,row in ipairs(extra[ch])do for k=1,3 do if row:sub(k,k)=='1'then rect(im,xx+(k-1)*n,y+(yy-1)*n,n,n,c)end end end
  else H.text(im,ch,xx,y,c,n)end
 end
end
local hex={'294B65','536E80','438FC4','69CFDF','B9EFF5','F4FCFF'}
local C={};for i,h in ipairs(hex)do C[i]=rgb(h)end
local layerNames={'Jacket / Primary Shape','Cool Energy','White Core','Spark Residue'}
local function layers(w,h)local l={};for i=1,4 do l[i]=image(w,h)end;return l end
local function flight(kind,f)
 local l=layers(16,16)
 if kind=='MachineGun'then
  -- 3x6 jacketed dart: stable nose, a single alternating shoulder glint.
  line(l[1],8,5,8,10,C[2]);rect(l[1],7,6,3,4,C[1])
  line(l[2],7,6,7,8,f==1 and C[4]or C[3]);line(l[2],9,6,9,8,f==1 and C[3]or C[4])
  line(l[3],8,5,8,7,C[6]);put(l[2],8,8,C[5]);put(l[2],8,9,C[3])
 elseif kind=='Shotgun'then
  -- Broad bevelled pellet, not a baked multi-pellet cluster.
  H.poly(l[1],{{7,5},{9,5},{10,6},{10,9},{8,11},{6,9},{6,6}},C[1])
  rect(l[2],7,6,3,3,C[4]);line(l[2],7,5,9,5,C[5]);put(l[2],6,7,C[3]);put(l[2],10,7,C[3])
  rect(l[3],7,6,2,2,C[6]);put(l[2],f==1 and 7 or 9,9,C[5]);put(l[1],8,10,C[2])
 elseif kind=='Sniper'then
  -- Needle nose and tiny stabilizer shoulders, with no bloom or extended trail.
  line(l[1],8,2,8,13,C[1]);rect(l[1],7,5,3,7,C[1]);line(l[1],6,11,10,11,C[2])
  line(l[2],7,5,7,10,f==1 and C[4]or C[3]);line(l[2],9,5,9,10,f==1 and C[3]or C[4])
  line(l[3],8,2,8,8,C[6]);line(l[2],8,9,8,11,C[5]);put(l[2],8,12,C[3])
 end
 return l
end
local function muzzle(kind,f)
 local l=layers(16,16);if f==3 then return l end
 if kind=='MachineGun'then
  if f==1 then
   H.poly(l[1],{{8,7},{10,10},{9,13},{7,13},{6,10}},C[3]);line(l[2],8,8,8,13,C[5]);line(l[3],8,9,8,12,C[6]);put(l[2],7,11,C[4]);put(l[2],9,11,C[4])
  else line(l[2],8,10,8,12,C[4]);put(l[4],6,8,C[3]);put(l[4],10,9,C[4])end
 elseif kind=='Shotgun'then
  if f==1 then
   H.poly(l[1],{{8,6},{9,9},{12,7},{11,11},{9,13},{7,13},{5,11},{4,7},{7,9}},C[3])
   H.poly(l[2],{{8,8},{10,10},{9,13},{7,13},{6,10}},C[4]);rect(l[3],7,10,3,2,C[6]);put(l[3],8,9,C[6]);put(l[2],5,8,C[5]);put(l[2],11,8,C[5])
  else line(l[2],7,11,9,11,C[4]);put(l[2],8,12,C[5]);line(l[4],4,6,5,7,C[3]);line(l[4],11,7,12,6,C[4]);put(l[4],8,5,C[3])end
 elseif kind=='Sniper'then
  if f==1 then
   line(l[1],8,3,8,13,C[3]);rect(l[2],7,9,3,4,C[4]);line(l[3],8,5,8,12,C[6]);put(l[2],8,3,C[5]);line(l[2],5,10,6,10,C[3]);line(l[2],10,10,11,10,C[3])
  else line(l[2],8,5,8,10,C[4]);put(l[3],8,8,C[5]);put(l[4],6,8,C[3]);put(l[4],10,8,C[3])end
 end
 return l
end
local function impact(kind,f)
 local l=layers(32,32);if f==4 then return l end
 if kind=='Light'then
  if f==1 then
   diamond(l[1],16,16,2,C[3]);line(l[2],16,13,16,19,C[4]);line(l[2],13,16,19,16,C[4]);diamond(l[3],16,16,1,C[6])
  elseif f==2 then
   line(l[4],12,12,13,13,C[5]);line(l[4],19,13,20,12,C[4]);line(l[4],12,20,13,19,C[3]);line(l[4],19,19,20,20,C[4]);put(l[2],16,16,C[5])
  else put(l[4],11,11,C[3]);put(l[4],21,12,C[4]);put(l[4],20,21,C[3])end
 elseif kind=='Heavy'then
  if f==1 then
   diamond(l[1],16,16,4,C[3]);diamond(l[2],16,16,3,C[4]);diamond(l[3],16,16,1,C[6])
   rect(l[3],15,15,3,2,C[6]);line(l[2],10,16,12,16,C[5]);line(l[2],20,16,22,16,C[5]);line(l[2],16,10,16,12,C[5])
  elseif f==2 then
   line(l[2],13,12,15,11,C[4]);line(l[2],17,11,19,12,C[3]);line(l[2],11,15,11,17,C[3]);line(l[2],21,15,21,17,C[4]);line(l[2],13,20,15,21,C[3])
   line(l[4],9,9,11,11,C[5]);line(l[4],22,10,24,8,C[4]);line(l[4],8,22,10,20,C[3]);line(l[4],21,21,23,23,C[4]);put(l[2],16,16,C[5])
  else line(l[4],8,8,9,9,C[3]);line(l[4],24,24,25,25,C[3]);put(l[4],25,7,C[4]);put(l[4],7,23,C[3])end
 elseif kind=='Precision'then
  if f==1 then
   line(l[1],16,8,16,23,C[3]);line(l[2],16,10,16,21,C[5]);line(l[3],16,12,16,19,C[6])
   line(l[2],10,16,22,16,C[4]);line(l[3],14,16,18,16,C[6]);line(l[1],13,14,13,18,C[3]);line(l[1],19,14,19,18,C[3])
  elseif f==2 then
   line(l[4],16,6,16,9,C[4]);line(l[4],16,23,16,25,C[3]);line(l[2],9,14,11,12,C[4]);line(l[2],21,20,23,18,C[4]);line(l[4],7,16,9,16,C[5]);line(l[4],23,16,25,16,C[5])
  else line(l[4],16,5,16,6,C[3]);put(l[4],16,26,C[3]);put(l[4],6,16,C[4]);put(l[4],26,16,C[3])end
 end
 return l
end
local kinds={'MachineGun','Shotgun','Sniper'}
local specs={}
for i,k in ipairs(kinds)do specs[#specs+1]={id='Shot_Player_'..k,size=16,type='projectile',clips={{name='Flying',kind=k,count=2,loop=true,ms={80,80}}},pivot={x=.5,y=.5}}end
specs[2].clips[1].ms={100,100};specs[3].clips[1].ms={60,60}
specs[#specs+1]={id='VFX_Player_ShotImpact',size=32,type='impact',pivot={x=.5,y=.5},clips={
 {name='Light',kind='Light',count=4,ms={30,45,55,30}},{name='Heavy',kind='Heavy',count=4,ms={35,55,70,40}},{name='Precision',kind='Precision',count=4,ms={30,50,60,40}}}}
specs[#specs+1]={id='VFX_Player_CompactMuzzle',size=16,type='muzzle',pivot={x=.5,y=.1875},clips={
 {name='MachineGun',kind='MachineGun',count=3,ms={30,40,30}},{name='Shotgun',kind='Shotgun',count=3,ms={35,55,30}},{name='Sniper',kind='Sniper',count=3,ms={30,50,40}}}}
local assets={};local manifest={generatorId='player-projectiles-v1',palette=hex,families={},sourceForward='up / Unity local +Y',pixelsPerUnit=32,unityIntegrated=false,approvedArtModified=false,previewIsUnityCapture=false}
for _,spec in ipairs(specs)do
 local s=Sprite(spec.size,spec.size,ColorMode.RGB);for i,name in ipairs(layerNames)do local l=i==1 and s.layers[1]or s:newLayer();l.name=name end
 local pal=Palette(7);pal:setColor(0,Color{r=0,g=0,b=0,a=0});for i,c in ipairs(C)do pal:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255})end;s:setPalette(pal)
 local a={spec=spec,flat={},layers={},clips={},times={}};local meta,tags={},{};local n=0
 for _,clip in ipairs(spec.clips)do
  local start=n+1;clip.first=start
  for f=1,clip.count do
   n=n+1;if n>1 then s:newEmptyFrame(n)end
   local l=spec.type=='projectile'and flight(clip.kind,f)or spec.type=='muzzle'and muzzle(clip.kind,f)or impact(clip.kind,f)
   for i,im in ipairs(l)do s:newCel(s.layers[i],n,im,Point(0,0))end;s.frames[n].duration=clip.ms[f]/1000
   a.flat[n]=render(s,n);a.layers[n]=l;a.times[n]=clip.ms[f]
   meta[n]={filename=spec.id..'_'..clip.name..'_'..f,frame={x=(n-1)*spec.size,y=0,w=spec.size,h=spec.size},rotated=false,trimmed=false,sourceSize={w=spec.size,h=spec.size},spriteSourceSize={x=0,y=0,w=spec.size,h=spec.size},duration=clip.ms[f]}
  end
  clip.last=n;tags[#tags+1]={name=clip.name,from=start-1,to=n-1,direction='forward'}
  local strip=image(spec.size*clip.count,spec.size);for f=start,n do strip:drawImage(a.flat[f],Point((f-start)*spec.size,0))end
  strip:saveAs(out..'/'..spec.id..'_'..clip.name..'.png');a.clips[clip.name]=clip
 end
 -- Tag only after all frames exist: adding frames can extend the last Aseprite tag.
 for _,clip in ipairs(spec.clips)do local tag=s:newTag(clip.first,clip.last);tag.name=clip.name end
 local sheet=image(spec.size*n,spec.size);for f=1,n do sheet:drawImage(a.flat[f],Point((f-1)*spec.size,0))end
 sheet:saveAs(out..'/'..spec.id..'.png');s:saveAs(out..'/'..spec.id..'.aseprite');s:close()
 if spec.type=='projectile'then a.flat[1]:saveAs(out..'/'..spec.id..'_Sprite.png')end
 write(spec.id..'.json',{frames=meta,meta={app='Aseprite CLI + Lua',image=spec.id..'.png',format='RGBA8888',size={w=n*spec.size,h=spec.size},frameTags=tags,scale='1'},unity={pixelsPerUnit=32,filterMode='Point',compression='None',mipmaps=false,meshType='FullRect',pivot=spec.pivot,clips=spec.clips,forward='up / local +Y',notes='No trimming. Play each tag separately. Muzzle anchor is pixel (8,13); impacts are centered. Final one-shot frames are transparent.'}})
 assets[#assets+1]=a;manifest.families[#manifest.families+1]={id=spec.id,size=spec.size,frames=n,layers=layerNames,tags=tags,pivot=spec.pivot,clips=spec.clips}
end

local player=Image{fromFile=src..'/Px_Player.png'};assert(player.width==16 and player.height==16)
local background=Image{fromFile=src..'/BG_FarSpace.png'};assert(background.width==512 and background.height==512)
local enemy=Image{fromFile=src..'/raider_basic.png'};assert(enemy.width==64 and enemy.height==64)
local ink,muted,base,panel=rgb('C7E3EB'),rgb('7896A6'),rgb('0B111B'),rgb('111D29')
local labels={'MACHINE GUN','SHOTGUN','SNIPER'};local roles={'SMALL DART','BROAD PELLET','PRECISION NEEDLE'}
local contact=image(816,666);rect(contact,0,0,816,666,base)
text(contact,'PLAYER PROJECTILE PACK',20,18,ink,3);text(contact,'COOL PLAYER IDENTITY / FORWARD UP / NATIVE AND 4X REVIEW',20,45,muted,1)
for k=1,3 do
 local x=20+(k-1)*264;rect(contact,x,66,248,568,panel);text(contact,labels[k],x+12,80,ink,2);text(contact,roles[k],x+12,100,muted,1)
 text(contact,'FLYING / 16X16 / 2F',x+12,120,muted,1)
 for f=1,2 do contact:drawImage(H.scale(assets[k].flat[f],4),Point(x+32+(f-1)*96,136));text(contact,'F'..f,x+50+(f-1)*96,204,muted,1)end
 text(contact,'NATIVE / PLAYER SCALE',x+12,230,muted,1);contact:drawImage(player,Point(x+40,250));contact:drawImage(assets[k].flat[1],Point(x+100,250));contact:drawImage(assets[k].flat[2],Point(x+148,250))
 text(contact,'COMPACT MUZZLE / 16X16 / 3F',x+12,282,muted,1)
 for f=1,3 do local ox=x+12+(f-1)*76;contact:drawImage(H.scale(assets[5].flat[(k-1)*3+f],4),Point(ox,302));text(contact,f==3 and 'CLEAR'or 'F'..f,ox+16,374,muted,1)end
 text(contact,'IMPACT / 32X32 / 4F',x+12,410,muted,1)
 for f=1,4 do local ox=x+16+((f-1)%2)*116;local oy=432+math.floor((f-1)/2)*96
  contact:drawImage(H.scale(assets[4].flat[(k-1)*4+f],2),Point(ox+12,oy));text(contact,f==4 and 'CLEAR'or 'F'..f,ox+30,oy+70,muted,1)
 end
end
text(contact,'FULL ALPHA OR CLEAR / SIX COLORS / SOURCE LAYERS / NO BLOOM',20,650,muted,1)
contact:saveAs(out..'/PlayerProjectiles_ContactSheet.png')

-- Review-only scene: unchanged player and enemy images. No boss beams or backdrop in exports.
local function blit(im,a,f,cx,cy)local n=a.spec.size;im:drawImage(a.flat[f],Point(cx-math.floor(n/2),cy-math.floor(n/2)))end
local function native(frame,still)
 local im=image(480,270);im:drawImage(background,Point(-16,-16))
 for k=1,3 do
  local x=80+(k-1)*160;text(im,labels[k],x-#labels[k]*2,12,ink,1)
  im:drawImage(enemy,Point(x-32,40));im:drawImage(player,Point(x-8,218))
  if still then
   if k==1 then blit(im,assets[k],1,x,150);blit(im,assets[k],2,x,183)
   elseif k==2 then for j=-2,2 do blit(im,assets[k],1,x+j*12,146+math.abs(j)*9)end
   else blit(im,assets[k],1,x,149)end
   im:drawImage(assets[5].flat[(k-1)*3+1],Point(x-8,204));blit(im,assets[4],(k-1)*4+2,x,99)
  else
   local period=({6,12,24})[k];local phase=frame%period
   for age=phase,8,period do
    local y=208-age*14
    if k==2 then for j=-2,2 do blit(im,assets[k],age%2+1,x+j*(2+age),y+math.abs(j)*2)end
    else blit(im,assets[k],age%2+1,x,y)end
   end
   if phase<=1 then im:drawImage(assets[5].flat[(k-1)*3+phase+1],Point(x-8,204))end
   local hitPhase=(frame-8)%period;if hitPhase<=2 then blit(im,assets[4],(k-1)*4+hitPhase+1,x,99)end
  end
 end
 text(im,'NATIVE 480X270 / ART MOTION REVIEW / NOT A UNITY CAPTURE',12,254,muted,1)
 return im
end
native(0,true):saveAs(out..'/PlayerProjectiles_Native_480x270.png')
local motion=Sprite(480,270,ColorMode.RGB);motion.layers[1].name='Native motion review only'
for f=1,48 do if f>1 then motion:newEmptyFrame(f)end;motion:newCel(motion.layers[1],f,native(f-1,false),Point(0,0));motion.frames[f].duration=.06 end
motion:saveAs(out..'/PlayerProjectiles_Motion_480x270.gif');motion:close()

-- Reopen saved sources and compare each sheet, tag export, frame time, layer and palette.
local allowed={};for _,c in ipairs(C)do allowed[c]=true end
local function stats(im)
 local r={opaque=0,white=0,x0=im.width,y0=im.height,x1=-1,y1=-1,colors=0};local colors={}
 for p in im:pixels()do local c=p();local alpha=pc.rgbaA(c);assert(alpha==0 or alpha==255,'Soft alpha')
  if alpha>0 then assert(allowed[c],'Unapproved color');r.opaque=r.opaque+1;colors[c]=true;if c==C[6]then r.white=r.white+1 end
   r.x0=math.min(r.x0,p.x);r.y0=math.min(r.y0,p.y);r.x1=math.max(r.x1,p.x);r.y1=math.max(r.y1,p.y)
   assert(p.x>0 and p.y>0 and p.x<im.width-1 and p.y<im.height-1,'Clipped canvas edge')
  end
 end
 for _ in pairs(colors)do r.colors=r.colors+1 end;r.w=r.opaque>0 and r.x1-r.x0+1 or 0;r.h=r.opaque>0 and r.y1-r.y0+1 or 0;return r
end
local report={passed=true,families={},frames=0,sourcePNGPixelComparisons=0,tagPixelComparisons=0,layerPixelComparisons=0,binaryAlpha=true,palette=hex,unityIntegrated=false,previewIsUnityCapture=false}
local geometry={}
for i,a in ipairs(assets)do
 local spec=a.spec;local saved=assert(app.open(out..'/'..spec.id..'.aseprite'));local n=spec.size
 assert(saved.width==n and saved.height==n and #saved.frames==#a.flat and #saved.layers==4 and #saved.tags==#spec.clips)
 local png=Image{fromFile=out..'/'..spec.id..'.png'};assert(png.width==n*#a.flat and png.height==n)
 local metrics={id=spec.id,frames={},maxVisiblePixels=0,maxWidth=0,maxHeight=0}
 for f=1,#a.flat do
  local im=render(saved,f);local m=stats(im);metrics.frames[f]=m;metrics.maxVisiblePixels=math.max(metrics.maxVisiblePixels,m.opaque);metrics.maxWidth=math.max(metrics.maxWidth,m.w);metrics.maxHeight=math.max(metrics.maxHeight,m.h)
  assert(math.floor(saved.frames[f].duration*1000+.5)==a.times[f],'Frame timing mismatch')
  for p in im:pixels()do assert(p()==png:getPixel((f-1)*n+p.x,p.y),'PNG mismatch');report.sourcePNGPixelComparisons=report.sourcePNGPixelComparisons+1 end
  for l,layer in ipairs(saved.layers)do
   assert(layer.name==layerNames[l]and layer.opacity==255 and layer.isVisible)
   local cel=layer:cel(f);local li=image(n,n);if cel then li:drawImage(cel.image,cel.position)end
   for p in li:pixels()do assert(p()==a.layers[f][l]:getPixel(p.x,p.y),'Editable layer mismatch');report.layerPixelComparisons=report.layerPixelComparisons+1 end
  end
  report.frames=report.frames+1
 end
 for k,clip in ipairs(spec.clips)do
  local tag=saved.tags[k];assert(tag.name==clip.name and tag.fromFrame.frameNumber==clip.first and tag.toFrame.frameNumber==clip.last,'Tag mismatch')
  local strip=Image{fromFile=out..'/'..spec.id..'_'..clip.name..'.png'};assert(strip.width==n*clip.count and strip.height==n)
  for f=clip.first,clip.last do
   for p in a.flat[f]:pixels()do assert(p()==strip:getPixel((f-clip.first)*n+p.x,p.y));report.tagPixelComparisons=report.tagPixelComparisons+1 end
   if not clip.loop and f==clip.last then assert(metrics.frames[f].opaque==0,'One-shot cleanup not clear')else assert(metrics.frames[f].opaque>0,'Unexpected empty frame')end
  end
 end
 if spec.type=='projectile'then
  local standalone=Image{fromFile=out..'/'..spec.id..'_Sprite.png'}
  for p in standalone:pixels()do assert(p()==a.flat[1]:getPixel(p.x,p.y))end
  for p in a.flat[1]:pixels()do assert(pc.rgbaA(p())==pc.rgbaA(a.flat[2]:getPixel(p.x,p.y)),'Flying silhouette changes')end
  geometry[i]=metrics.frames[1];assert(metrics.maxVisiblePixels<50 and metrics.maxWidth<=5 and metrics.maxHeight<=12)
 elseif spec.type=='muzzle'then assert(metrics.maxVisiblePixels<65 and metrics.maxWidth<=9 and metrics.maxHeight<=11)
 else assert(metrics.maxVisiblePixels<80 and metrics.maxWidth<=21 and metrics.maxHeight<=22)end
 saved:close();report.families[i]=metrics
end
assert(geometry[1].w<geometry[2].w and geometry[1].opaque<geometry[2].opaque,'MG and shotgun hierarchy')
assert(geometry[3].h>geometry[2].h and geometry[3].h>=geometry[1].h*2,'Sniper hierarchy')
local preview=Image{fromFile=out..'/PlayerProjectiles_Native_480x270.png'};assert(preview.width==480 and preview.height==270)
local baseline=image(480,270);baseline:drawImage(background,Point(-16,-16))
for k=1,3 do local x=80+(k-1)*160;baseline:drawImage(player,Point(x-8,218))
 for p in player:pixels()do assert(baseline:getPixel(x-8+p.x,218+p.y)==preview:getPixel(x-8+p.x,218+p.y),'Player covered in preview')end
end
local ref=Image{fromFile=src..'/VFX_Raider_Muzzle.png'};local sourceColors={};for p in ref:pixels()do if pc.rgbaA(p())>0 then sourceColors[p()]=true end end
report.exactRaiderPaletteOverlap=0;for _,c in ipairs(C)do if sourceColors[c]then report.exactRaiderPaletteOverlap=report.exactRaiderPaletteOverlap+1 end end
assert(report.exactRaiderPaletteOverlap==0,'Player/Raider palette overlap')
report.playerPixelsUnchangedInPreview=3*16*16;report.motionPreviewFrames=48;report.totalTags=9
write('manifest.json',manifest);write('validation.json',report)
