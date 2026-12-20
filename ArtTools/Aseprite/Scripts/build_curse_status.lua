-- Compact debuff accents, authored at integer pixels. Player pixels never enter exports.
local src=assert(app.params.sourceDir);local out=assert(app.params.outputDir)
local H=dofile(assert(app.params.helperPath));local pc=app.pixelColor
local put,rect,line=H.put,H.rect,H.line
local function image(w,h)return Image(w,h,ColorMode.RGB)end
local function rgb(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local function write(n,t)local f=assert(io.open(out..'/'..n,'w'));f:write(json.encode(t));f:close()end
local function render(s,f)local im=image(s.width,s.height);im:drawSprite(s,f,Point(0,0));return im end
local extra={['5']={'111','100','110','001','110'},['7']={'111','001','010','010','010'},['9']={'111','101','111','001','110'}}
local function text(im,label,x,y,c,n)
 for i=1,#label do local ch=label:sub(i,i);local xx=x+(i-1)*4*n
  if extra[ch]then for yy,row in ipairs(extra[ch])do for k=1,3 do if row:sub(k,k)=='1'then rect(im,xx+(k-1)*n,y+(yy-1)*n,n,n,c)end end end
  else H.text(im,ch,xx,y,c,n)end
 end
end
-- Exact energy colors from the approved Purple Core, plus its darkest metal tone.
local hex={'151223','35204F','603785','9650C1','CF77EB','F0B3FB','FCE9FF'}
local C={};for i,h in ipairs(hex)do C[i]=rgb(h)end
local names={'Broken Brackets','Corrupted Packets','Void Splits','White Feedback'}
local function layers(n)local l={};for i=1,4 do l[i]=image(n,n)end;return l end
local function hook(l,x,y,dx,dy,len,color)
 -- Interrupted corner arms, with a displaced packet at the elbow.
 line(l[1],x,y,x+dx*(len-1),y,color);line(l[1],x,y,x,y+dy*(len-1),color)
 put(l[1],x+dx*2,y,0);put(l[2],x+dx,y+dy,C[3]);put(l[3],x,y,C[1])
end
local function packet(l,x,y,c)
 rect(l[2],x,y,3,2,c);put(l[2],x+1,y+2,c);put(l[3],x+1,y,C[1]);put(l[2],x+2,y+1,0)
end
local function status(f)
 local l=layers(32)
 hook(l,4+(f==3 and 1 or 0),4,1,1,5,C[4])
 hook(l,27,4+(f==5 and 1 or 0),-1,1,4,C[3])
 hook(l,27-(f==4 and 1 or 0),27,-1,-1,5,C[4])
 hook(l,4,27,1,-1,3,C[3])
 packet(l,2,13+(f==2 and 1 or 0),C[3]);packet(l,27,16-(f==5 and 1 or 0),C[4])
 local pts={{7,4},{4,7},{27,7},{24,27},{27,24},{8,4}}
 put(l[2],pts[f][1],pts[f][2],C[5]);put(l[2],9,28,C[3]);put(l[2],22,2,C[3])
 return l
end
local function activation(f)
 local l=layers(48);if f==5 then return l end
 local r=({18,16,13,12})[f];local c=f==1 and C[3]or f==2 and C[4]or f==3 and C[5]or C[4]
 local len=({4,5,6,4})[f]
 local q={{24-r,24-r,1,1},{23+r,24-r,-1,1},{23+r,23+r,-1,-1},{24-r,23+r,1,-1}}
 for _,p in ipairs(q)do hook(l,p[1],p[2],p[3],p[4],len,c)
  if f==2 or f==3 then
   put(l[2],p[1]+p[3]*(len-1),p[2]+p[4],C[6])
   if f==3 then put(l[4],p[1]+p[3],p[2],C[7])end
  end
 end
 if f<4 then
  packet(l,24-r-1,20,C[4]);packet(l,22+r,25,C[4])
  line(l[2],7,12,9,12,C[3]);line(l[2],38,35,40,35,C[3])
 else packet(l,10,21,C[3]);packet(l,35,24,C[3])end
 return l
end
local function tick(f)
 local l=layers(32);if f==4 then return l end
 if f==1 then
  hook(l,4,4,1,1,5,C[5]);hook(l,27,27,-1,-1,5,C[5]);packet(l,27,13,C[4]);packet(l,2,16,C[4])
  put(l[4],5,4,C[7]);put(l[4],26,27,C[7])
 elseif f==2 then
  hook(l,3,5,1,1,4,C[4]);hook(l,28,26,-1,-1,4,C[4]);line(l[2],26,5,29,5,C[4]);line(l[2],2,27,5,27,C[3])
  packet(l,27,16,C[3]);packet(l,2,13,C[3])
 elseif f==3 then
  line(l[2],3,4,5,4,C[3]);line(l[2],26,28,28,28,C[3]);put(l[2],28,13,C[4]);put(l[2],3,18,C[3])
 end
 return l
end
local function release(f)
 local l=layers(48);if f==5 then return l end
 if f==1 then
  hook(l,12,12,1,1,4,C[4]);hook(l,35,35,-1,-1,4,C[4]);hook(l,35,12,-1,1,3,C[3]);hook(l,12,35,1,-1,3,C[3])
  put(l[4],13,12,C[6]);put(l[4],34,35,C[6]);packet(l,10,22,C[3]);packet(l,35,24,C[3])
 elseif f==2 then
  line(l[1],9,9,13,9,C[4]);line(l[1],9,11,9,13,C[3]);line(l[1],34,38,38,38,C[4]);line(l[1],38,34,38,36,C[3])
  line(l[2],35,9,38,9,C[3]);line(l[2],9,38,12,38,C[3]);put(l[2],7,22,C[4]);put(l[2],40,26,C[4])
 elseif f==3 then
  line(l[2],6,7,8,7,C[3]);line(l[2],39,40,41,40,C[3]);line(l[2],39,6,40,6,C[3]);line(l[2],7,40,8,40,C[3]);put(l[2],5,22,C[3]);put(l[2],42,27,C[3])
 elseif f==4 then put(l[2],5,5,C[2]);put(l[2],42,42,C[2]);put(l[2],42,5,C[2]);put(l[2],5,42,C[2])end
 return l
end
local specs={
 {id='VFX_Player_Curse_StatusLoop',label='STATUS LOOP',n=32,frames=6,loop=true,ms={160,160,160,160,160,160},draw=status,tag='StatusLoop'},
 {id='VFX_Player_Curse_Activation',label='ACTIVATION',n=48,frames=5,ms={45,55,65,70,35},draw=activation,tag='Apply'},
 {id='VFX_Player_Curse_Tick',label='TICK FEEDBACK',n=32,frames=4,ms={40,55,65,40},draw=tick,tag='Tick'},
 {id='VFX_Player_Curse_Release',label='CLEANSE RELEASE',n=48,frames=5,ms={55,65,70,75,45},draw=release,tag='Release'}
}
local assets={};local manifest={generatorId='player-curse-status-v1',palette=hex,paletteReference='Purple Core energy and dark metal',families={},playerReference={w=16,h=16},clearCenter={w=20,h=20},frontFiringChannel={width=8},pixelsPerUnit=32,unityIntegrated=false,approvedArtModified=false,previewIsUnityCapture=false}
for _,spec in ipairs(specs)do
 local n=spec.n;local s=Sprite(n,n,ColorMode.RGB);for i,name in ipairs(names)do local l=i==1 and s.layers[1]or s:newLayer();l.name=name end
 local palette=Palette(8);palette:setColor(0,Color{r=0,g=0,b=0,a=0});for i,c in ipairs(C)do palette:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255})end;s:setPalette(palette)
 local a={spec=spec,flat={},layers={}};local metadata={};local sheet=image(n*spec.frames,n)
 for f=1,spec.frames do
  if f>1 then s:newEmptyFrame(f)end;local l=spec.draw(f);a.layers[f]=l
  for i,im in ipairs(l)do s:newCel(s.layers[i],f,im,Point(0,0))end;s.frames[f].duration=spec.ms[f]/1000
  a.flat[f]=render(s,f);sheet:drawImage(a.flat[f],Point((f-1)*n,0))
  metadata[f]={filename=spec.id..'_'..f,frame={x=(f-1)*n,y=0,w=n,h=n},rotated=false,trimmed=false,sourceSize={w=n,h=n},spriteSourceSize={x=0,y=0,w=n,h=n},duration=spec.ms[f]}
 end
 local tag=s:newTag(1,spec.frames);tag.name=spec.tag
 s:saveAs(out..'/'..spec.id..'.aseprite');s:close();sheet:saveAs(out..'/'..spec.id..'.png')
 local meta={name=spec.tag,from=0,to=spec.frames-1,direction='forward'}
 write(spec.id..'.json',{frames=metadata,meta={app='Aseprite CLI + Lua',image=spec.id..'.png',format='RGBA8888',size={w=n*spec.frames,h=n},frameTags={meta},scale='1'},unity={pixelsPerUnit=32,filterMode='Point',compression='None',mipmaps=false,meshType='FullRect',pivot={x=.5,y=.5},loop=spec.loop or false,clearCenter={x=n/2-10,y=n/2-10,w=20,h=20},notes='VFX only. Keep upright with the square player; do not rotate independently through the ship. Layer below gameplay projectiles and pickups. Apply/Tick/Release end clear.'}})
 manifest.families[#manifest.families+1]={id=spec.id,canvas={w=n,h=n},frames=spec.frames,tag=meta,loop=spec.loop or false,durationsMs=spec.ms,layers=names};assets[#assets+1]=a
end
local player=Image{fromFile=src..'/Px_Player.png'};assert(player.width==16 and player.height==16)
local bg=Image{fromFile=src..'/BG_FarSpace.png'};local credit=Image{fromFile=src..'/Pickup_Credit.png'}
local shots={};for i,k in ipairs({'MachineGun','Shotgun','Sniper'})do shots[i]=Image{fromFile=src..'/Shot_Player_'..k..'_Sprite.png'};assert(shots[i].width==16 and shots[i].height==16)end
local ink,muted,dark,panel=rgb('DFD4EA'),rgb('8E849D'),rgb('0D111B'),rgb('151726')
local function tile(a,f)
 local n=a.spec.n;local im=image(n,n);im:drawImage(player,Point(n/2-8,n/2-8));im:drawImage(a.flat[f],Point(0,0));return im
end
local contact=image(960,680);rect(contact,0,0,960,680,dark)
text(contact,'CURSE STATUS VFX',20,18,ink,3);text(contact,'PURPLE CORE LANGUAGE / PLAYER CLEAR / CONTROLLED CORRUPTION',20,46,muted,1)
for i,a in ipairs(assets)do
 local y=72+(i-1)*144;rect(contact,16,y,928,132,panel);text(contact,a.spec.label,28,y+12,ink,2)
 text(contact,a.spec.n..'X'..a.spec.n..' / '..a.spec.frames..'F',28,y+32,muted,1)
 text(contact,i==1 and '960MS LOOP'or i==2 and '270MS APPLY'or i==3 and '200MS TICK'or '310MS RELEASE',28,y+44,muted,1)
 for f=1,a.spec.frames do
  local x=228+(f-1)*116;local scale=a.spec.n==32 and 3 or 2
  contact:drawImage(H.scale(tile(a,f),scale),Point(x,y+8));text(contact,(not a.spec.loop and f==a.spec.frames)and 'CLEAR'or 'F'..f,x+32,y+114,muted,1)
 end
end
text(contact,'PLAYER SHOWN ONLY FOR SCALE / ALL VFX EXPORTS HAVE TRANSPARENT CENTERS',20,660,muted,1)
contact:saveAs(out..'/CurseStatus_ContactSheet.png')

-- One native scene with four states and untouched scale references.
local centers={{120,84},{360,84},{120,206},{360,206}}
local function drawAt(im,a,f,x,y)im:drawImage(a.flat[f],Point(x-a.spec.n/2,y-a.spec.n/2))end
local function native(frames)
 local im=image(480,270);im:drawImage(bg,Point(-16,-32))
 for i,a in ipairs(assets)do
  local x,y=centers[i][1],centers[i][2];text(im,a.spec.label,x-#a.spec.label*2,y-46,ink,1)
  im:drawImage(player,Point(x-8,y-8));im:drawImage(credit,Point(x+30,y+6))
  im:drawImage(shots[(i-1)%3+1],Point(x-8,y-34));drawAt(im,a,frames[i],x,y)
 end
 text(im,'NATIVE 480X270 / ART PREVIEW / PLAYER SHOTS AND PICKUPS FOR SCALE',12,256,muted,1)
 return im
end
native({2,3,1,2}):saveAs(out..'/CurseStatus_Native_480x270.png')
-- Motion review: two full loops bracket a single activation, a tick, and a release.
local sequence={}
for f=1,5 do sequence[#sequence+1]={a=2,f=f,ms=specs[2].ms[f]}end
for rep=1,2 do for f=1,6 do sequence[#sequence+1]={a=1,f=f,ms=specs[1].ms[f]}end end
for f=1,4 do sequence[#sequence+1]={a=3,f=f,ms=specs[3].ms[f]}end
for f=1,6 do sequence[#sequence+1]={a=1,f=f,ms=specs[1].ms[f]}end
for f=1,5 do sequence[#sequence+1]={a=4,f=f,ms=specs[4].ms[f]}end
sequence[#sequence+1]={a=4,f=5,ms=450}
local motion=Sprite(480,270,ColorMode.RGB);motion.layers[1].name='Debuff sequence review only'
local function sequenceScene(item,index)
 local im=image(480,270);im:drawImage(bg,Point(-16,-32));text(im,'CURSE STATUS SEQUENCE',16,16,ink,2);text(im,specs[item.a].label,16,38,muted,1)
 local x=226+math.floor(index/4)%5*2;local y=148
 im:drawImage(player,Point(x-8,y-8));im:drawImage(credit,Point(x+32,y+6));im:drawImage(shots[1],Point(x-8,y-38));im:drawImage(shots[3],Point(x-8,y-72))
 drawAt(im,assets[item.a],item.f,x,y)
 text(im,'NATIVE PIXELS / ILLUSTRATIVE TIMING / NOT A UNITY CAPTURE',16,256,muted,1);return im
end
for i,item in ipairs(sequence)do if i>1 then motion:newEmptyFrame(i)end;motion:newCel(motion.layers[1],i,sequenceScene(item,i),Point(0,0));motion.frames[i].duration=item.ms/1000 end
motion:saveAs(out..'/CurseStatus_Sequence_480x270.gif');motion:close()

local allowed={};for _,c in ipairs(C)do allowed[c]=true end
local function stats(im)
 local r={opaque=0,white=0,magenta=0,colors=0};local colors={};local n=im.width
 for p in im:pixels()do local c=p();local alpha=pc.rgbaA(c);assert(alpha==0 or alpha==255,'Soft alpha')
  if alpha>0 then
   assert(allowed[c],'Unexpected palette color');colors[c]=true;r.opaque=r.opaque+1
   if c==C[7]then r.white=r.white+1 end;if c==C[5]then r.magenta=r.magenta+1 end
   assert(p.x>0 and p.y>0 and p.x<n-1 and p.y<n-1,'Canvas clipping')
   assert(not(p.x>=n/2-10 and p.x<n/2+10 and p.y>=n/2-10 and p.y<n/2+10),'Player clear center violated')
   assert(not(p.x>=n/2-4 and p.x<n/2+4 and p.y<n/2-10),'Forward shot channel obstructed')
  end
 end
 for _ in pairs(colors)do r.colors=r.colors+1 end;return r
end
local function diff(a,b)local count=0;for p in a:pixels()do if p()~=b:getPixel(p.x,p.y)then count=count+1 end end;return count end
local report={passed=true,frames=0,families={},sourcePNGPixelComparisons=0,layerPixelComparisons=0,clearCenterPixelsChecked=0,binaryAlpha=true,palette=hex,previewIsUnityCapture=false,unityIntegrated=false}
local maxima={}
for i,a in ipairs(assets)do
 local sp=a.spec;local n=sp.n;local saved=assert(app.open(out..'/'..sp.id..'.aseprite'));assert(saved.width==n and saved.height==n and #saved.frames==sp.frames and #saved.layers==4 and #saved.tags==1)
 assert(saved.tags[1].name==sp.tag and saved.tags[1].fromFrame.frameNumber==1 and saved.tags[1].toFrame.frameNumber==sp.frames)
 local png=Image{fromFile=out..'/'..sp.id..'.png'};assert(png.width==n*sp.frames and png.height==n)
 local m={id=sp.id,frames={},maxVisible=0,maxWhite=0,loop=sp.loop or false}
 for f=1,sp.frames do
  local im=render(saved,f);local s=stats(im);m.frames[f]=s;m.maxVisible=math.max(m.maxVisible,s.opaque);m.maxWhite=math.max(m.maxWhite,s.white)
  assert(math.floor(saved.frames[f].duration*1000+.5)==sp.ms[f],'Timing mismatch')
  if not sp.loop and f==sp.frames then assert(s.opaque==0,'No transparent cleanup')else assert(s.opaque>0,'Unexpected empty frame')end
  for p in im:pixels()do assert(p()==png:getPixel((f-1)*n+p.x,p.y),'PNG mismatch');report.sourcePNGPixelComparisons=report.sourcePNGPixelComparisons+1 end
  for k,layer in ipairs(saved.layers)do
   assert(layer.name==names[k]and layer.opacity==255 and layer.isVisible);local li=image(n,n);local cel=layer:cel(f);if cel then li:drawImage(cel.image,cel.position)end;stats(li)
   for p in li:pixels()do assert(p()==a.layers[f][k]:getPixel(p.x,p.y),'Layer mismatch');report.layerPixelComparisons=report.layerPixelComparisons+1 end
  end
  report.frames=report.frames+1;report.clearCenterPixelsChecked=report.clearCenterPixelsChecked+400*5
 end
 if sp.loop then
  assert(m.maxVisible<=64 and m.maxWhite==0,'Loop brightness/density budget')
  m.adjacentPixelChanges={};for f=1,sp.frames do m.adjacentPixelChanges[f]=diff(a.flat[f],a.flat[f%sp.frames+1]);assert(m.adjacentPixelChanges[f]<=32,'Abrupt loop jump')end
  m.seamPixelChanges=m.adjacentPixelChanges[sp.frames]
 end
 assert(m.maxVisible<=120 and m.maxWhite<=4,'Effect budget');maxima[i]=m.maxVisible;report.families[i]=m;saved:close()
end
assert(maxima[2]>maxima[1]and maxima[2]>maxima[3],'Activation hierarchy')
-- Every exported effect frame keeps the actual player unchanged when composited.
report.playerPixelComparisons=0
for _,a in ipairs(assets)do for f=1,a.spec.frames do local im=tile(a,f);local n=a.spec.n
 for p in player:pixels()do assert(p()==im:getPixel(n/2-8+p.x,n/2-8+p.y),'Player modified');report.playerPixelComparisons=report.playerPixelComparisons+1 end
end end
local preview=Image{fromFile=out..'/CurseStatus_Native_480x270.png'};assert(preview.width==480 and preview.height==270)
local refs=Image{fromFile=src..'/core_purple_corrupted_active.png'};local seen={};for p in refs:pixels()do if pc.rgbaA(p())>0 then seen[p()]=true end end
report.approvedEnergyColorsMatched=0;for i=2,7 do if seen[C[i]]then report.approvedEnergyColorsMatched=report.approvedEnergyColorsMatched+1 end end
assert(report.approvedEnergyColorsMatched>=4,'Purple family palette changed')
-- Retain independent geometry: the 64px NULL reference is never sampled into outputs.
local null=Image{fromFile=src..'/VFX_NULL_CriticalLoop.png'};assert(null.height==64);report.nullReferenceHeight=null.height
report.motionFrames=#sequence;write('manifest.json',manifest);write('validation.json',report)
