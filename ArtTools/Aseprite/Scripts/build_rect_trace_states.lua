-- Three quiet presentation states, preserving the approved square-player anchor layout.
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
local layers={'Rectangular Traces','Scan Nodes','Blocked State Marker'}
local palettes={
 {id='Neutral',label='NEUTRAL',hex={'3C5861','719EA9','ABCED6','E4F1EF','202A33','42515B'}},
 {id='Green',label='GREEN',hex={'37584D','669F83','A2D2B3','E5F1E8','202A33','42515B'}},
 {id='Orange',label='ORANGE',hex={'65513B','B38C59','EDC98A','F5EAD5','202A33','42515B'}},
 {id='Blue',label='BLUE',hex={'3E5369','739FC8','AACFEB','E5F0F6','202A33','42515B'}},
 {id='Purple',label='PURPLE',hex={'554663','A17BBF','D0ABE8','F0E7F6','202A33','42515B'}}
}
local clips={
 {name='Idle',label='IDLE TRACE',first=1,last=4,ms=300,loop=true},
 {name='Active',label='SELECTED ACTIVE',first=5,last=8,ms=220,loop=true},
 {name='Disabled',label='LOCKED DISABLED',first=9,last=12,ms=400,loop=true}}
local corners={{4,4,1,1},{27,4,-1,1},{27,27,-1,-1},{4,27,1,-1}}
local function corner(im,x,y,dx,dy,len,c)line(im,x,y,x+dx*(len-1),y,c);line(im,x,y,x,y+dy*(len-1),c)end
local function draw(kind,f,C)
 local l={image(32,32),image(32,32),image(32,32)}
 if kind=='Idle'then
  corner(l[1],5,5,1,1,3,C[1]);corner(l[1],26,26,-1,-1,3,C[1]);put(l[1],26,5,C[1]);put(l[1],5,26,C[1])
  local p=({{5,5},{6,5},{26,26},{25,26}})[f];put(l[2],p[1],p[2],C[2])
  rect(l[2],2,({14,15,14,13})[f],2,1,C[1])
 elseif kind=='Active'then
  for _,q in ipairs(corners)do corner(l[1],q[1],q[2],q[3],q[4],3,C[2]);put(l[1],q[1]+q[3],q[2]+q[4],C[1])end
  local q=corners[f];put(l[2],q[1],q[2],C[3]);put(l[2],q[1]+q[3],q[2],C[4])
  put(l[2],2,15,C[1]);put(l[2],29,16,C[1])
 elseif kind=='Disabled'then
  -- Detached arms plus a persistent small lock below, outside the clear player window.
  line(l[1],5,4,6,4,C[5]);line(l[1],27,5,27,6,C[5]);line(l[1],25,27,26,27,C[5]);line(l[1],4,25,4,26,C[5])
  put(l[2],2,({14,15,14,13})[f],C[5]);put(l[2],29,16,C[5])
  line(l[3],15,26,16,26,C[6]);put(l[3],14,27,C[6]);put(l[3],17,27,C[6]);rect(l[3],14,28,4,2,C[5]);put(l[3],16,28,0)
  local p=({{5,4},{27,5},{26,27},{4,26}})[f];put(l[2],p[1],p[2],C[1])
 end
 return l
end
local player=Image{fromFile=src..'/Px_Player.png'};assert(player.width==16 and player.height==16)
local approved=assert(app.open(src..'/VFX_Player_RectTrace_Neutral.aseprite'));assert(approved.width==32 and approved.height==32 and #approved.layers==3);approved:close()
local assets={};local manifest={generatorId='player-rect-trace-states-v1',canvas={w=32,h=32},families={},clips=clips,clearCenter={x=6,y=6,w=20,h=20},frontChannel={x=12,w=8},approvedArtModified=false,unityIntegrated=false,previewIsUnityCapture=false}
for r,palette in ipairs(palettes)do
 local C={};for i,h in ipairs(palette.hex)do C[i]=rgb(h)end
 local id='VFX_Player_RectTraceStates_'..palette.id;local s=Sprite(32,32,ColorMode.RGB)
 for i,name in ipairs(layers)do local l=i==1 and s.layers[1]or s:newLayer();l.name=name end
 local pal=Palette(7);pal:setColor(0,Color{r=0,g=0,b=0,a=0});for i,c in ipairs(C)do pal:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255})end;s:setPalette(pal)
 local a={id=id,C=C,palette=palette,flat={},source={},times={}};local frames,tags={},{};local sheet=image(384,32)
 for _,clip in ipairs(clips)do
  local strip=image(128,32)
  for f=clip.first,clip.last do
   if f>1 then s:newEmptyFrame(f)end;local l=draw(clip.name,f-clip.first+1,C);a.source[f]=l
   for k,im in ipairs(l)do s:newCel(s.layers[k],f,im,Point(0,0))end;s.frames[f].duration=clip.ms/1000;a.times[f]=clip.ms
   a.flat[f]=render(s,f);sheet:drawImage(a.flat[f],Point((f-1)*32,0));strip:drawImage(a.flat[f],Point((f-clip.first)*32,0))
   frames[f]={filename=id..'_'..clip.name..'_'..(f-clip.first+1),frame={x=(f-1)*32,y=0,w=32,h=32},rotated=false,trimmed=false,sourceSize={w=32,h=32},spriteSourceSize={x=0,y=0,w=32,h=32},duration=clip.ms}
  end
  strip:saveAs(out..'/'..id..'_'..clip.name..'.png');tags[#tags+1]={name=clip.name,from=clip.first-1,to=clip.last-1,direction='forward'}
 end
 for _,clip in ipairs(clips)do local tag=s:newTag(clip.first,clip.last);tag.name=clip.name end
 s:saveAs(out..'/'..id..'.aseprite');s:close();sheet:saveAs(out..'/'..id..'.png')
 write(id..'.json',{frames=frames,meta={app='Aseprite CLI + Lua',image=id..'.png',format='RGBA8888',size={w=384,h=32},frameTags=tags,scale='1'},unity={pixelsPerUnit=32,filterMode='Point',compression='None',mipmaps=false,meshType='FullRect',pivot={x=.5,y=.5},clips=clips,clearCenter=manifest.clearCenter,notes='Choose one state and palette. Keep aligned to square player; no arbitrary independent rotation. Prefer Curse status instead of stacking both. Effects are presentation only.'}})
 assets[r]=a;manifest.families[r]={id=id,palette=palette.hex,layers=layers,frames=12,tags=tags}
end
local function tile(r,f)local im=image(32,32);im:drawImage(player,Point(8,8));im:drawImage(assets[r].flat[f],Point(0,0));return im end
local ink,muted,dark,panel=rgb('C5DBE2'),rgb('819AA6'),rgb('0C131C'),rgb('111E28')
local contact=image(880,720);rect(contact,0,0,880,720,dark)
text(contact,'PLAYER RECTANGULAR TRACE STATES',20,18,ink,3);text(contact,'PASSIVE ACCENTS / NATIVE 32X32 / PLAYER SHOWN ONLY FOR SCALE',20,48,muted,1)
for k,clip in ipairs(clips)do
 local y=72+(k-1)*144;rect(contact,16,y,848,132,panel);text(contact,clip.label,28,y+16,ink,2)
 text(contact,clip.ms*4 ..'MS LOOP / 4 FRAMES',28,y+40,muted,1)
 for f=clip.first,clip.last do local x=228+(f-clip.first)*122;contact:drawImage(H.scale(tile(1,f),3),Point(x,y+10));text(contact,'F'..(f-clip.first+1),x+36,y+114,muted,1)end
 text(contact,'NATIVE',766,y+28,muted,1);contact:drawImage(tile(1,clip.first),Point(770,y+55))
end
text(contact,'MATCHED REGION PALETTES / ACTIVE STATE',20,520,ink,2)
for r,p in ipairs(palettes)do local x=40+(r-1)*168;text(contact,p.label,x,550,assets[r].C[3],2);contact:drawImage(H.scale(tile(r,5),3),Point(x,572))end
text(contact,'NO HALO / CLEAR PLAYER CENTER / DISABLED LOCK STAYS OUTSIDE THE SHIP',20,694,muted,1)
contact:saveAs(out..'/PlayerRectTraceStates_ContactSheet.png')
local bg=Image{fromFile=src..'/BG_FarSpace.png'};local credit=Image{fromFile=src..'/Pickup_Credit.png'}
local shots={};for i,k in ipairs({'MachineGun','Shotgun','Sniper'})do shots[i]=Image{fromFile=src..'/Shot_Player_'..k..'_Sprite.png'}end
local function native(fs)
 local im=image(480,270);im:drawImage(bg,Point(-16,-32));text(im,'PLAYER TRACE STATES',16,14,ink,2)
 for k,clip in ipairs(clips)do
  local x=80+(k-1)*160;text(im,clip.name:upper(),x-#clip.name*2,54,ink,1)
  im:drawImage(tile(1,clip.first+fs[k]-1),Point(x-16,94));im:drawImage(shots[k],Point(x-8,69));im:drawImage(credit,Point(x+25,108))
 end
 text(im,'ACTIVE PALETTE OPTIONS',16,160,muted,1)
 for r,p in ipairs(palettes)do local x=48+(r-1)*96;text(im,p.label,x-#p.label*2,188,assets[r].C[3],1);im:drawImage(tile(r,5+fs[2]-1),Point(x-16,202))end
 text(im,'NATIVE 480X270 / ART PREVIEW / NO UNITY CAPTURE',16,256,muted,1);return im
end
native({1,1,1}):saveAs(out..'/PlayerRectTraceStates_Native_480x270.png')
-- Event-aligned 4.8 second motion sample preserves authored per-state timing.
-- Preview 4.8 seconds; each source tag has its own independently verified loop.
local motion=Sprite(480,270,ColorMode.RGB);motion.layers[1].name='Native state motion review only'
local timeline={0,4800};for _,clip in ipairs(clips)do for t=clip.ms,4780,clip.ms do timeline[#timeline+1]=t end end
table.sort(timeline);local times={};for _,t in ipairs(timeline)do if #times==0 or times[#times]~=t then times[#times+1]=t end end
for i=1,#times-1 do
 if i>1 then motion:newEmptyFrame(i)end;local fs={};for k,clip in ipairs(clips)do fs[k]=math.floor(times[i]/clip.ms)%4+1 end
 motion:newCel(motion.layers[1],i,native(fs),Point(0,0));motion.frames[i].duration=(times[i+1]-times[i])/1000
end
motion:saveAs(out..'/PlayerRectTraceStates_Motion_480x270.gif');motion:close()

local function difference(a,b,alpha)local d=0;for p in a:pixels()do local x,y=p(),b:getPixel(p.x,p.y);if alpha then x,y=pc.rgbaA(x),pc.rgbaA(y)end;if x~=y then d=d+1 end end;return d end
local function stats(im,C)
 local m={opaque=0,white=0,luminance=0};local allowed={};for _,c in ipairs(C)do allowed[c]=true end
 for p in im:pixels()do local c=p();local a=pc.rgbaA(c);assert(a==0 or a==255,'Soft alpha')
  if a>0 then
   assert(allowed[c],'Unexpected palette color');m.opaque=m.opaque+1;if c==C[4]then m.white=m.white+1 end
   m.luminance=m.luminance+.2126*pc.rgbaR(c)+.7152*pc.rgbaG(c)+.0722*pc.rgbaB(c)
   assert(p.x>0 and p.y>0 and p.x<31 and p.y<31,'Clipped frame')
   assert(not(p.x>=6 and p.x<=25 and p.y>=6 and p.y<=25),'Player window occupied')
   assert(not(p.x>=12 and p.x<=19 and p.y<6),'Forward firing channel occupied')
  end
 end;return m
end
local report={passed=true,frames=0,tags=0,families={},sourcePNGPixelComparisons=0,tagPixelComparisons=0,layerPixelComparisons=0,playerPixelComparisons=0,binaryAlpha=true,clearCenter=manifest.clearCenter,unityIntegrated=false,previewIsUnityCapture=false}
local curse=Image{fromFile=src..'/VFX_Player_Curse_StatusLoop.png'};local curseMax=0
for f=0,5 do local count=0;for y=0,31 do for x=0,31 do if pc.rgbaA(curse:getPixel(f*32+x,y))>0 then count=count+1 end end end;curseMax=math.max(curseMax,count)end
for r,a in ipairs(assets)do
 local s=assert(app.open(out..'/'..a.id..'.aseprite'));assert(s.width==32 and s.height==32 and #s.frames==12 and #s.layers==3 and #s.tags==3)
 local png=Image{fromFile=out..'/'..a.id..'.png'};assert(png.width==384 and png.height==32)
 local family={id=a.id,clips={}};local metrics={}
 for f=1,12 do
  local im=render(s,f);metrics[f]=stats(im,a.C);assert(metrics[f].opaque>0 and metrics[f].opaque<curseMax and metrics[f].white<=1,'Passive density/brightness limit')
  assert(math.floor(s.frames[f].duration*1000+.5)==a.times[f])
  for p in im:pixels()do assert(p()==png:getPixel((f-1)*32+p.x,p.y),'Export mismatch');report.sourcePNGPixelComparisons=report.sourcePNGPixelComparisons+1 end
  assert(difference(im,assets[1].flat[f],true)==0,'Palette geometry mismatch')
  for k,l in ipairs(s.layers)do
   assert(l.name==layers[k]and l.opacity==255 and l.isVisible);local li=image(32,32);local cel=l:cel(f);if cel then li:drawImage(cel.image,cel.position)end;stats(li,a.C)
   for p in li:pixels()do assert(p()==a.source[f][k]:getPixel(p.x,p.y),'Layer mismatch');report.layerPixelComparisons=report.layerPixelComparisons+1 end
  end
  local review=tile(r,f);for p in player:pixels()do assert(p()==review:getPixel(p.x+8,p.y+8),'Player obscured');report.playerPixelComparisons=report.playerPixelComparisons+1 end
  if f<=4 or f>=9 then assert(metrics[f].white==0,'White flash in Idle/Disabled')end
  if f>=9 then for y=26,29 do for x=14,17 do assert(a.source[f][3]:getPixel(x,y)==a.source[9][3]:getPixel(x,y),'Disabled lock flickers')end end end
  report.frames=report.frames+1
 end
 for k,clip in ipairs(clips)do
  local tag=s.tags[k];assert(tag.name==clip.name and tag.fromFrame.frameNumber==clip.first and tag.toFrame.frameNumber==clip.last)
  local strip=Image{fromFile=out..'/'..a.id..'_'..clip.name..'.png'};assert(strip.width==128 and strip.height==32)
  local m={name=clip.name,maxVisible=0,maxLuminance=0,seamPixelChanges=0,adjacentPixelChanges={}}
  for f=clip.first,clip.last do
   m.maxVisible=math.max(m.maxVisible,metrics[f].opaque);m.maxLuminance=math.max(m.maxLuminance,metrics[f].luminance)
   local next=f==clip.last and clip.first or f+1;local d=difference(a.flat[f],a.flat[next],false);m.adjacentPixelChanges[#m.adjacentPixelChanges+1]=d;assert(d>0 and d<=12,'Abrupt or duplicate loop frame')
   for p in a.flat[f]:pixels()do assert(p()==strip:getPixel((f-clip.first)*32+p.x,p.y));report.tagPixelComparisons=report.tagPixelComparisons+1 end
  end
  m.seamPixelChanges=m.adjacentPixelChanges[4];family.clips[k]=m;report.tags=report.tags+1
 end
 assert(family.clips[2].maxVisible>family.clips[1].maxVisible and family.clips[2].maxLuminance>family.clips[1].maxLuminance,'Active hierarchy')
 assert(family.clips[3].maxLuminance<family.clips[1].maxLuminance,'Disabled is not weaker than Idle')
 report.families[r]=family;s:close()
end
local preview=Image{fromFile=out..'/PlayerRectTraceStates_Native_480x270.png'};assert(preview.width==480 and preview.height==270)
report.curseStatusMaxVisibleReference=curseMax;report.motionPreviewFrames=#times-1
write('validation.json',report);write('manifest.json',manifest)
