-- Sparse transparent parallax art, authored and exported entirely in Aseprite.
local out,src=assert(app.params.outputDir),assert(app.params.sourceDir)
local N,period,pc=512,511,app.pixelColor
local function image(w,h)return Image(w or N,h or N,ColorMode.RGB)end
local function rgb(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local hex={'2B4055','405972','5A7387','222B35','35404B','151D27','263340','3A4A57'}
local C={};for i,h in ipairs(hex)do C[i]=rgb(h)end
local names={'Medium-Distance Stars','Blue Micro Debris','Gray Salvage Flecks','Tiny Asteroid Fragments'}
local layers={image(),image(),image(),image()}
local far=Image{fromFile=src..'/BG_FarSpace.png'}
assert(far.width==N and far.height==N,'Unexpected copied far-space reference size')
local function jsonFile(name,data)local f=assert(io.open(out..'/'..name,'w'));f:write(json.encode(data));f:close()end
local seed=847123
local function random()seed=(seed*16807)%2147483647;return (seed-1)/2147483646 end
local function put(layer,x,y,color)layers[layer]:drawPixel(x%period,y%period,color)end
local occupied={}
local function reserve(x,y)occupied[#occupied+1]={x=x,y=y};return x,y end
local function location()
  for attempt=1,10000 do
    local x,y=math.floor(random()*period),math.floor(random()*period)
    local valid=true
    for _,q in ipairs(occupied)do
      local dx,dy=math.abs(x-q.x),math.abs(y-q.y)
      dx=math.min(dx,period-dx);dy=math.min(dy,period-dy)
      if dx*dx+dy*dy<30*30 then valid=false;break end
    end
    if valid then return reserve(x,y)end
  end
  error('Unable to place sparse object')
end

-- Tiny flat-shaded rock silhouettes. No outlines, large faces, or bright rims.
local rocks={
  {'..hh..','.hbbbs','bbsbs.','.sss..'},
  {'.hh.','hbb.','bsss','.ss.'},
  {'.hh..','hbbbs','.bss.','..s..'},
  {'..h.','.hbb','bbss','.ss.'},
  {'.hhh.','hbbbs','bbss.','.s...'},
  {'.hh..','hbbbs','.bss.'}
}
local rockColors={h=C[8],b=C[7],s=C[6]}
-- Two fragments cross opposite borders to exercise the actual wrapped construction.
local anchor={{508,317},{211,510}}
for i,mask in ipairs(rocks)do
  local x,y
  if anchor[i]then x,y=reserve(anchor[i][1],anchor[i][2])else x,y=location()end
  for dy,row in ipairs(mask)do for dx=1,#row do
    local color=rockColors[row:sub(dx,dx)]
    if color then put(4,x+dx-1,y+dy-1,color)end
  end end
end

-- Separate mid-distance points are slightly clearer than far stars, but never white.
for i=1,40 do
  local x,y=location()
  local color=i<=6 and C[3] or i<=22 and C[2] or C[1]
  put(1,x,y,color)
  if i%5==0 then put(1,x+1,y,C[1]) end
  if i%11==0 then put(1,x,y-1,C[1]);put(1,x+1,y,C[2])end
end
for i=1,14 do
  local x,y=location();put(2,x,y,C[1])
  if i%3==0 then put(2,x+1,y,C[4])elseif i%4==0 then put(2,x,y+1,C[4])end
end
for i=1,12 do
  local x,y=location();put(3,x,y,C[5])
  if i%2==0 then put(3,x-1,y,C[4])end
  if i%5==0 then put(3,x,y+1,C[4])end
end

-- A closed torus duplicates the boundary sample. Each editable layer matches on X/Y.
for _,im in ipairs(layers)do
  for i=0,N-1 do im:drawPixel(N-1,i,im:getPixel(0,i))end
  for i=0,N-1 do im:drawPixel(i,N-1,im:getPixel(i,0))end
end
local sprite=Sprite(N,N,ColorMode.RGB)
for i,name in ipairs(names)do
  local layer=i==1 and sprite.layers[1]or sprite:newLayer();layer.name=name
  sprite:newCel(layer,1,layers[i],Point(0,0))
end
local palette=Palette(#hex+1);palette:setColor(0,Color{r=0,g=0,b=0,a=0})
for i,c in ipairs(C)do palette:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255})end
sprite:setPalette(palette);local tag=sprite:newTag(1,1);tag.name='Seamless Mid Distance'
sprite:saveAs(out..'/BG_MidDistanceSpace.aseprite')
local flat=image();flat:drawSprite(sprite,1,Point(0,0))
flat:saveAs(out..'/BG_MidDistanceSpace.png');sprite:close()

local tileTransparent=image(1024,1024)
for y=0,1 do for x=0,1 do tileTransparent:drawImage(flat,Point(x*N,y*N))end end
tileTransparent:saveAs(out..'/BG_MidDistanceSpace_TransparentRepeat_2x2.png')
local composite=image()
for p in composite:pixels()do p(far:getPixel((p.x+177)%N,(p.y+89)%N))end
composite:drawImage(flat,Point(0,0))
local review=image(1024,1024)
for y=0,1 do for x=0,1 do review:drawImage(composite,Point(x*N,y*N))end end
review:saveAs(out..'/BG_MidDistanceSpace_TilePreview_2x2.png')
local native=image(480,270)
for p in native:pixels()do p(composite:getPixel((p.x+441)%N,(p.y+410)%N))end
native:saveAs(out..'/BG_MidDistanceSpace_Native_480x270.png')

-- Reopen exports to verify source agreement, binary transparency, density and seams.
local opened=assert(app.open(out..'/BG_MidDistanceSpace.aseprite'))
assert(opened.width==N and opened.height==N and #opened.layers==4 and #opened.frames==1)
local rendered=image();rendered:drawSprite(opened,1,Point(0,0))
local png=Image{fromFile=out..'/BG_MidDistanceSpace.png'}
local allowed,seen={},{};for _,c in ipairs(C)do allowed[c]=true end
local pixels,maximumLum=0,0
for p in png:pixels()do
  assert(p()==rendered:getPixel(p.x,p.y),'Editable source/export mismatch')
  local a=pc.rgbaA(p());assert(a==0 or a==255,'Antialiased alpha is prohibited')
  if a==255 then
    pixels=pixels+1;assert(allowed[p()],'Unexpected interpolated color');seen[p()]=true
    maximumLum=math.max(maximumLum,.2126*pc.rgbaR(p())+.7152*pc.rgbaG(p())+.0722*pc.rgbaB(p()))
  end
end
for k=0,N-1 do
  assert(png:getPixel(0,k)==png:getPixel(N-1,k),'X seam mismatch')
  assert(png:getPixel(k,0)==png:getPixel(k,N-1),'Y seam mismatch')
end
for i,layer in ipairs(opened.layers)do
  assert(layer.name==names[i]and layer.isVisible and layer.opacity==255)
  for p in layers[i]:pixels()do local a=pc.rgbaA(p());assert(a==0 or a==255,'Soft alpha in source layer')end
  for k=0,N-1 do
    assert(layers[i]:getPixel(0,k)==layers[i]:getPixel(N-1,k),'Layer X seam')
    assert(layers[i]:getPixel(k,0)==layers[i]:getPixel(k,N-1),'Layer Y seam')
  end
end

-- Flood-fill wrapped, eight-connected components: nothing can become a large object.
local visited={};local components,maxWidth,maxHeight,maxArea=0,0,0,0
for p in png:pixels()do
  local key=p.y*N+p.x
  if pc.rgbaA(p())>0 and not visited[key]then
    local queue={{x=p.x,y=p.y,u=0,v=0}};visited[key]=true
    local head,loX,hiX,loY,hiY=1,0,0,0,0
    while head<=#queue do
      local q=queue[head];head=head+1
      loX=math.min(loX,q.u);hiX=math.max(hiX,q.u);loY=math.min(loY,q.v);hiY=math.max(hiY,q.v)
      for dy=-1,1 do for dx=-1,1 do
        local x,y=(q.x+dx)%N,(q.y+dy)%N;local id=y*N+x
        if not visited[id]and pc.rgbaA(png:getPixel(x,y))>0 then
          visited[id]=true;queue[#queue+1]={x=x,y=y,u=q.u+dx,v=q.v+dy}
        end
      end end
    end
    components=components+1;maxWidth=math.max(maxWidth,hiX-loX+1);maxHeight=math.max(maxHeight,hiY-loY+1);maxArea=math.max(maxArea,#queue)
  end
end
assert(maxWidth<=7 and maxHeight<=6 and maxArea<=24,'Large or merged object')
assert(pixels>=120 and pixels<=280 and pixels/(N*N)<.0011 and maximumLum<115,'Density/brightness budget')
local count=0;for _ in pairs(seen)do count=count+1 end;assert(count==8,'Expected eight-color palette')
local savedRepeat=Image{fromFile=out..'/BG_MidDistanceSpace_TransparentRepeat_2x2.png'}
local savedReview=Image{fromFile=out..'/BG_MidDistanceSpace_TilePreview_2x2.png'}
for p in savedRepeat:pixels()do assert(p()==png:getPixel(p.x%N,p.y%N),'Transparent repeat mismatch')end
for p in savedReview:pixels()do assert(p()==composite:getPixel(p.x%N,p.y%N),'Composite tile repeat mismatch')end
local savedNative=Image{fromFile=out..'/BG_MidDistanceSpace_Native_480x270.png'}
for p in savedNative:pixels()do assert(p()==composite:getPixel((p.x+441)%N,(p.y+410)%N),'Native crop mismatch')end
opened:close()
jsonFile('validation.json',{passed=true,canvas={512,512},layers=4,frames=1,paletteColors=8,binaryAlpha=true,
  opaquePixels=pixels,coverage=pixels/(N*N),transparentFraction=1-pixels/(N*N),maximumLuminance=maximumLum,
  starGroups=40,blueDebris=14,grayDebris=12,asteroidFragments=6,connectedComponents=components,
  maxWrappedComponentWidth=maxWidth,maxWrappedComponentHeight=maxHeight,maxWrappedComponentPixels=maxArea,
  edgeMismatches=0,layerEdgeMismatches=0,sourcePNGPixelComparisons=N*N,repeatPixelComparisons=2*1024*1024,nativePixelComparisons=480*270,
  compositePreviewOnly=true,unityIntegrated=false})
jsonFile('manifest.json',{generatorId='mid-distance-space-v1',canvas={width=512,height=512},seamlessX=true,seamlessY=true,
  transparent=true,palette=hex,layers=names,editable='BG_MidDistanceSpace.aseprite',main='BG_MidDistanceSpace.png',
  tilePreview='BG_MidDistanceSpace_TilePreview_2x2.png',nativePreview='BG_MidDistanceSpace_Native_480x270.png',
  previewReference='Copied BG_FarSpace.png; composited in previews only, not in the transparent export.'})
