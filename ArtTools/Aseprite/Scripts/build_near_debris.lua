-- Aseprite CLI authoring: sparse, unlit salvage silhouettes for a near parallax plane.
local out,src=assert(app.params.outputDir),assert(app.params.sourceDir)
local N,P,pc=1024,1023,app.pixelColor
local function image(w,h)return Image(w or N,h or N,ColorMode.RGB)end
local function rgb(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local hex={'171D25','29333E','3C4956','53606A','212932','343A42','4A5056','3D3732'}
local C={};for i,h in ipairs(hex)do C[i]=rgb(h)end
local names={'Torn Hull Plates','Broken Ribs and Machinery','Tiny Asteroid Pieces','Metal Wear and Edge Facets'}
local layers={image(),image(),image(),image()}
local far=Image{fromFile=src..'/BG_FarSpace.png'}
local mid=Image{fromFile=src..'/BG_MidDistanceSpace.png'}
assert(far.width==512 and far.height==512 and mid.width==512 and mid.height==512)
local function write(name,data)local f=assert(io.open(out..'/'..name,'w'));f:write(json.encode(data));f:close()end
local seed=270401
local function random()seed=(seed*16807)%2147483647;return(seed-1)/2147483646 end
local anchors={};local records={}
local function reserve(x,y)anchors[#anchors+1]={x=x,y=y};return x,y end
local function distance(x,y,q)
  local dx,dy=math.abs(x-q.x),math.abs(y-q.y);dx=math.min(dx,P-dx);dy=math.min(dy,P-dy)
  return math.sqrt(dx*dx+dy*dy)
end
local function location()
  for attempt=1,10000 do
    local x,y=math.floor(random()*P),math.floor(random()*P);local valid=true
    for _,q in ipairs(anchors)do if distance(x,y,q)<158 then valid=false;break end end
    if valid then return reserve(x,y)end
  end
  error('Sparse placement failed')
end
local function put(layer,x,y,c)layers[layer]:drawPixel(x%P,y%P,c)end

-- Broken, open contours; none are intact containers, weapons or UI-like rectangles.
local metal={
  {layer=1,rows={'.....hhhhhhh..','...hhmmmmmbbs.','..hmmmmmdbbbs.','.hmmmddbbbbbs.','hbbddbbbbbbss.','sbbbbwbbbsss..','.ssbbwbss.....','...ssss.......'}},
  {layer=2,rows={'hh..............','hb..............','hb..............','hbs.............','.hbbhh..........','..ssbbhhhh......','....ssbbbbs.....','......ssbbwws...','.........sss....'}},
  {layer=2,rows={'...hh....','..hbb....','.hbs.....','hbs......','hbbhh....','.ssbb....','...hb....','...hbbh..','....sbb..','.....sb..','.....ss..'}},
  {layer=2,rows={'....hhhh....','..hhbbbbb...','.hbbssssbb..','hbss....sbs.','hbs......bs.','hbs......bs.','.hbs....bs..','..bbwwssb...','...sssbb....','......ss....'}},
  {layer=1,rows={'...hhh....','.hhbbbb...','hbbdbdbbs.','hbbbbbbbs.','.bbdbdbss.','.sbbwbss..','..ssss....'}},
  {layer=1,rows={'.....hh.','...hhbb.','..hbbbs.','.hbbbbss','hbbwwss.','hbbsss..','.bbss...','..ss....'}},
  {layer=2,rows={'...hhhh.....','..hbbbbb....','.hbbssbbhh..','hbbss.sbbbb.','bbss...sbbbs','.ss.....bbs.','.........ss.'}}
}
local map={d=C[1],s=C[1],b=C[2],h=C[3],m=C[3],w=C[2]}
local function stamp(mask,layer,x,y,turn,flip,rock)
  local height,width=#mask,0;for _,row in ipairs(mask)do width=math.max(width,#row)end
  for yy,row in ipairs(mask)do for xx=1,#row do
    local ch=row:sub(xx,xx);local c=rock and ({h=C[7],b=C[6],s=C[5]})[ch]or map[ch]
    if c then
      local u,v=xx-1,yy-1;if flip then u=width-1-u end
      if turn==1 then u,v=height-1-v,u elseif turn==2 then u,v=width-1-u,height-1-v end
      put(layer,x+u,y+v,c)
      if not rock and ch=='h'then put(4,x+u,y+v,C[4])end
      if not rock and ch=='w'then put(4,x+u,y+v,C[8])end
    end
  end end
  return turn==1 and height or width,turn==1 and width or height
end
for i=1,14 do
  local x,y
  if i==1 then x,y=reserve(1016,711)elseif i==2 then x,y=reserve(388,1020)else x,y=location()end
  local spec=metal[(i-1)%7+1];local turn=i<=7 and 0 or(i%2==0 and 1 or 2)
  local w,h=stamp(spec.rows,spec.layer,x,y,turn,i>7,false)
  records[#records+1]={kind='metal',x=x,y=y,width=w,height=h}
end
local rocks={
 { '..hh...','.hbbb..','hbbbbbs','bbbbbss','.bbsss.','..ss...'},
 { '...hh..','..hbbb.','.hbbbbs','hbbbbs.','bbsss..','.ss....'},
 { '..hhh...','.hbbbbs.','hbbbbbss','.bbbbss.','..sss...'},
 { '..hh..','.hbbb.','hbbbs.','bbbss.','.bsss.','..ss..'},
 { '.hhh...','hbbbb..','.bbbbs.','..bbss.','...ss..'},
 { '..hh..','.hbbbs','hbbbb.','bbsss.','.ss...'}
}
for i,mask in ipairs(rocks)do
  local x,y=location();local w,h=stamp(mask,3,x,y,i%3,i%2==0,true)
  records[#records+1]={kind='asteroid',x=x,y=y,width=w,height=h}
end
-- Closed toroidal sampling: crossed fragments remain continuous in tiled views.
for _,im in ipairs(layers)do
  for k=0,N-1 do im:drawPixel(N-1,k,im:getPixel(0,k))end
  for k=0,N-1 do im:drawPixel(k,N-1,im:getPixel(k,0))end
end
local sprite=Sprite(N,N,ColorMode.RGB)
for i,name in ipairs(names)do local layer=i==1 and sprite.layers[1]or sprite:newLayer();layer.name=name;sprite:newCel(layer,1,layers[i],Point(0,0))end
local palette=Palette(#hex+1);palette:setColor(0,Color{r=0,g=0,b=0,a=0})
for i,c in ipairs(C)do palette:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255})end
sprite:setPalette(palette);sprite:newTag(1,1).name='Seamless Near Debris'
sprite:saveAs(out..'/BG_NearDebris.aseprite')
local flat=image();flat:drawSprite(sprite,1,Point(0,0));flat:saveAs(out..'/BG_NearDebris.png');sprite:close()

local transparentRepeat=image(N*2,N*2)
for y=0,1 do for x=0,1 do transparentRepeat:drawImage(flat,Point(x*N,y*N))end end
transparentRepeat:saveAs(out..'/BG_NearDebris_TransparentRepeat_2x2.png')
local composite=image()
for p in composite:pixels()do
  local mc=mid:getPixel((p.x+291)%512,(p.y+69)%512)
  p(pc.rgbaA(mc)>0 and mc or far:getPixel((p.x+117)%512,(p.y+203)%512))
end
composite:drawImage(flat,Point(0,0))
local review=image(N*2,N*2)
for y=0,1 do for x=0,1 do review:drawImage(composite,Point(x*N,y*N))end end
review:saveAs(out..'/BG_NearDebris_TilePreview_2x2.png')
local ox,oy=900,590
local native=image(480,270)
for p in native:pixels()do p(composite:getPixel((p.x+ox)%N,(p.y+oy)%N))end
native:saveAs(out..'/BG_NearDebris_Native_480x270.png')

local opened=assert(app.open(out..'/BG_NearDebris.aseprite'))
assert(opened.width==N and opened.height==N and #opened.layers==4 and #opened.frames==1)
local rendered=image();rendered:drawSprite(opened,1,Point(0,0))
local png=Image{fromFile=out..'/BG_NearDebris.png'}
local allowed,seen={},{};for _,c in ipairs(C)do allowed[c]=true end
local pixels,maxLum=0,0
for p in png:pixels()do
  assert(p()==rendered:getPixel(p.x,p.y),'Editable source/PNG mismatch')
  local a=pc.rgbaA(p());assert(a==0 or a==255,'Soft alpha')
  if a>0 then pixels=pixels+1;seen[p()]=true;assert(allowed[p()],'Unexpected palette color')
    maxLum=math.max(maxLum,.2126*pc.rgbaR(p())+.7152*pc.rgbaG(p())+.0722*pc.rgbaB(p()))end
end
for k=0,N-1 do
  assert(png:getPixel(0,k)==png:getPixel(N-1,k),'X seam mismatch')
  assert(png:getPixel(k,0)==png:getPixel(k,N-1),'Y seam mismatch')
end
for i,layer in ipairs(opened.layers)do
  assert(layer.name==names[i]and layer.isVisible and layer.opacity==255)
  for p in layers[i]:pixels()do local a=pc.rgbaA(p());assert(a==0 or a==255,'Soft source alpha')end
  for k=0,N-1 do
    assert(layers[i]:getPixel(0,k)==layers[i]:getPixel(N-1,k),'Layer X seam')
    assert(layers[i]:getPixel(k,0)==layers[i]:getPixel(k,N-1),'Layer Y seam')
  end
end
-- Wrapped component bounds include objects that straddle the texture edge.
local visited={};local components,maxW,maxH,maxArea=0,0,0,0
for p in png:pixels()do
  local key=p.y*N+p.x
  if pc.rgbaA(p())>0 and not visited[key]then
    local queue={{x=p.x,y=p.y,u=0,v=0}};visited[key]=true
    local head,lx,hx,ly,hy=1,0,0,0,0
    while head<=#queue do
      local q=queue[head];head=head+1;lx=math.min(lx,q.u);hx=math.max(hx,q.u);ly=math.min(ly,q.v);hy=math.max(hy,q.v)
      for dy=-1,1 do for dx=-1,1 do
        local x,y=(q.x+dx)%N,(q.y+dy)%N;local id=y*N+x
        if not visited[id]and pc.rgbaA(png:getPixel(x,y))>0 then
          visited[id]=true;queue[#queue+1]={x=x,y=y,u=q.u+dx,v=q.v+dy}
        end
      end end
    end
    components=components+1;maxW=math.max(maxW,hx-lx+1);maxH=math.max(maxH,hy-ly+1);maxArea=math.max(maxArea,#queue)
  end
end
local minimumAnchor=math.huge
for i=1,#anchors do for j=i+1,#anchors do minimumAnchor=math.min(minimumAnchor,distance(anchors[i].x,anchors[i].y,anchors[j]))end end
assert(components==20 and maxW<=18 and maxH<=17 and maxArea<110,'Unexpected large or disconnected object')
assert(minimumAnchor>=158 and pixels<1200 and pixels>500 and maxLum<96,'Spacing/density/brightness budget')
local count=0;for _ in pairs(seen)do count=count+1 end;assert(count==8,'Expected eight flat colors')
local repeatSaved=Image{fromFile=out..'/BG_NearDebris_TransparentRepeat_2x2.png'}
local reviewSaved=Image{fromFile=out..'/BG_NearDebris_TilePreview_2x2.png'}
for p in repeatSaved:pixels()do assert(p()==png:getPixel(p.x%N,p.y%N),'Transparent repeat mismatch')end
for p in reviewSaved:pixels()do assert(p()==composite:getPixel(p.x%N,p.y%N),'Composite repeat mismatch')end
local nativeSaved=Image{fromFile=out..'/BG_NearDebris_Native_480x270.png'}
for p in nativeSaved:pixels()do assert(p()==composite:getPixel((p.x+ox)%N,(p.y+oy)%N),'Native preview mismatch')end
opened:close()
write('validation.json',{passed=true,canvas={1024,1024},frames=1,layers=4,paletteColors=8,binaryAlpha=true,
  opaquePixels=pixels,coverage=pixels/(N*N),transparentFraction=1-pixels/(N*N),maxLuminance=maxLum,
  metallicFragments=14,asteroidPieces=6,wrappedComponents=components,maxWrappedWidth=maxW,maxWrappedHeight=maxH,maxObjectPixels=maxArea,
  minimumWrappedAnchorDistance=minimumAnchor,edgeMismatches=0,layerEdgeMismatches=0,
  sourcePNGPixelComparisons=N*N,repeatPixelComparisons=2*4*N*N,nativePixelComparisons=480*270,unityIntegrated=false})
write('manifest.json',{generatorId='near-debris-v1',canvas={width=1024,height=1024},transparent=true,seamlessX=true,seamlessY=true,
  palette=hex,layers=names,objects=records,editable='BG_NearDebris.aseprite',main='BG_NearDebris.png',
  tilePreview='BG_NearDebris_TilePreview_2x2.png',nativePreview='BG_NearDebris_Native_480x270.png',
  previewReference='Copied Far Space and Mid Distance layers appear only in opaque review previews.'})
