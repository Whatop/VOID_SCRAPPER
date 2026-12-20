-- Aseprite-only pixel authoring. Periodic fields select flat palette colors;
-- there is no color interpolation, antialiasing, dither, or translucent bloom.
local out = assert(app.params.outputDir)
local src = assert(app.params.sourceDir)
local N, pc = 512, app.pixelColor
local function rgb(h)
  return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)
end
local hex = {'05080E','080D17','0B121F','101929','203045','30435A','42566D'}
local colors = {}; for i,h in ipairs(hex) do colors[i] = rgb(h) end
local function im(w,h) return Image(w or N,h or N,ColorMode.RGB) end
local function saveJSON(name,data)
  local f=assert(io.open(out..'/'..name,'w'));f:write(json.encode(data));f:close()
end
-- These inspected copies are palette/context references, never paint sources.
for _,name in ipairs({'BG_Tutorial.png','BG_RegionC.png'}) do
  local reference=Image{fromFile=src..'/'..name}
  assert(reference.width==480 and reference.height==270,'Unexpected reference size: '..name)
end

local randomState = 61247
local function random()
  randomState=(randomState*16807)%2147483647
  return (randomState-1)/2147483646
end
local function grid(nx,ny)
  local g={nx=nx,ny=ny}
  for y=0,ny-1 do for x=0,nx-1 do g[y*nx+x]=random() end end
  return g
end
local function noise(g,u,v)
  local x,y=(u%1)*g.nx,(v%1)*g.ny
  local ix,iy=math.floor(x),math.floor(y)
  local fx,fy=x-ix,y-iy
  fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
  local function value(a,b) return g[(b%g.ny)*g.nx+(a%g.nx)] end
  local top=value(ix,iy)*(1-fx)+value(ix+1,iy)*fx
  local bottom=value(ix,iy+1)*(1-fx)+value(ix+1,iy+1)*fx
  return top*(1-fy)+bottom*fy
end
local broad,folds,small=grid(4,3),grid(9,7),grid(17,13)
local layers={im(),im(),im(),im()}
layers[1]:clear(colors[1])
local function block(image,x,y,c)
  for dy=0,1 do for dx=0,1 do image:drawPixel(x+dx,y+dy,c) end end
end
for y=0,255 do for x=0,255 do
  -- Closed, toroidal sampling makes both pairs of tile edges match exactly.
  local u,v=x/255,y/255
  local wu=u+.105*math.sin(2*math.pi*v)+.038*math.cos(4*math.pi*v)
  local wv=v+.068*math.sin(2*math.pi*u)
  local field=.68*noise(broad,wu,wv)+.23*noise(folds,wu,wv)+.09*noise(small,wu,wv)
  if field>.55 then block(layers[2],x*2,y*2,colors[2]) end
  if field>.66 then block(layers[2],x*2,y*2,colors[3]) end
  if field>.76 then block(layers[3],x*2,y*2,colors[4]) end
end end

-- Widely spaced point stars. No flares, crosses, particle clusters or bright whites.
local stars={}
while #stars<58 do
  local x,y=math.floor(random()*511),math.floor(random()*511)
  local okay=true
  for _,s in ipairs(stars) do
    local dx,dy=math.abs(x-s.x),math.abs(y-s.y)
    dx=math.min(dx,N-dx);dy=math.min(dy,N-dy)
    if dx*dx+dy*dy<24*24 then okay=false;break end
  end
  if okay then
    local count=#stars+1
    local color=count<=4 and colors[7] or count<=18 and colors[6] or colors[5]
    layers[4]:drawPixel(x,y,color)
    if count%9==0 then layers[4]:drawPixel((x+1)%511,y,colors[5]) end
    stars[#stars+1]={x=x,y=y}
  end
end
-- The seam also matches in every independent editable layer.
for _,image in ipairs(layers) do
  for i=0,N-1 do image:drawPixel(N-1,i,image:getPixel(0,i)) end
  for i=0,N-1 do image:drawPixel(i,N-1,image:getPixel(i,0)) end
end

local names={'Void Base','Nebula - Broad Clouds','Nebula - Faint Crests','Sparse Distant Stars'}
local sprite=Sprite(N,N,ColorMode.RGB)
for i,name in ipairs(names) do
  local layer=i==1 and sprite.layers[1] or sprite:newLayer()
  layer.name=name;sprite:newCel(layer,1,layers[i],Point(0,0))
end
local palette=Palette(#hex+1);palette:setColor(0,Color{r=0,g=0,b=0,a=0})
for i,c in ipairs(colors) do palette:setColor(i,Color{r=pc.rgbaR(c),g=pc.rgbaG(c),b=pc.rgbaB(c),a=255}) end
sprite:setPalette(palette)
local tag=sprite:newTag(1,1);tag.name='Seamless Far Space'
sprite:saveAs(out..'/BG_FarSpace.aseprite')
local flat=im();flat:drawSprite(sprite,1,Point(0,0))
flat:saveAs(out..'/BG_FarSpace.png')
sprite:close()

-- No gutters, dividing lines, labels or resampling in the repetition proof.
local preview=im(N*2,N*2)
for y=0,1 do for x=0,1 do preview:drawImage(flat,Point(x*N,y*N)) end end
preview:saveAs(out..'/BG_FarSpace_TilePreview_2x2.png')
local native=im(480,270)
for p in native:pixels() do p(flat:getPixel((p.x+384)%N,(p.y+410)%N)) end
native:saveAs(out..'/BG_FarSpace_Native_480x270.png')

-- Validate actual saved Aseprite/PNG, palette/alpha, both axes and wrap preview.
local reopened=assert(app.open(out..'/BG_FarSpace.aseprite'))
assert(reopened.width==N and reopened.height==N and #reopened.layers==4 and #reopened.frames==1)
local rendered=im();rendered:drawSprite(reopened,1,Point(0,0))
local png=Image{fromFile=out..'/BG_FarSpace.png'}
local tiled=Image{fromFile=out..'/BG_FarSpace_TilePreview_2x2.png'}
local nativeSaved=Image{fromFile=out..'/BG_FarSpace_Native_480x270.png'}
local allowed,seen={},{};for _,c in ipairs(colors) do allowed[c]=true end
local sumLum,maxLum,nebulaPixels,starPixels=0,0,0,0
for p in png:pixels() do
  local c=p();assert(c==rendered:getPixel(p.x,p.y),'Editable source/export mismatch')
  assert(pc.rgbaA(c)==255 and allowed[c],'Unexpected alpha or palette interpolation')
  seen[c]=true
  local lum=.2126*pc.rgbaR(c)+.7152*pc.rgbaG(c)+.0722*pc.rgbaB(c)
  sumLum=sumLum+lum;maxLum=math.max(maxLum,lum)
  if pc.rgbaA(layers[2]:getPixel(p.x,p.y))>0 then nebulaPixels=nebulaPixels+1 end
  if pc.rgbaA(layers[4]:getPixel(p.x,p.y))>0 then starPixels=starPixels+1 end
end
for i=0,N-1 do
  assert(png:getPixel(0,i)==png:getPixel(N-1,i),'Horizontal seam mismatch')
  assert(png:getPixel(i,0)==png:getPixel(i,N-1),'Vertical seam mismatch')
end
for i,layer in ipairs(reopened.layers) do
  assert(layer.name==names[i] and layer.opacity==255 and layer.isVisible)
  for p in layers[i]:pixels() do local a=pc.rgbaA(p());assert(a==0 or a==255,'Soft layer alpha') end
  for k=0,N-1 do
    assert(layers[i]:getPixel(0,k)==layers[i]:getPixel(N-1,k),'Layer X seam')
    assert(layers[i]:getPixel(k,0)==layers[i]:getPixel(k,N-1),'Layer Y seam')
  end
end
for p in tiled:pixels() do assert(p()==png:getPixel(p.x%N,p.y%N),'Tiled preview mismatch') end
for p in nativeSaved:pixels() do assert(p()==png:getPixel((p.x+384)%N,(p.y+410)%N),'Native wrap mismatch') end
local colorCount=0;for _ in pairs(seen) do colorCount=colorCount+1 end
assert(colorCount<=7 and starPixels<=80 and sumLum/(N*N)<15 and maxLum<90,'Far-space noise/brightness budget')
assert(nebulaPixels>N*N*.05 and nebulaPixels<N*N*.5,'Cloud coverage budget')
reopened:close()
saveJSON('validation.json',{passed=true,canvas={512,512},frames=1,layers=4,paletteColors=colorCount,
  opaqueExport=true,binaryLayerAlpha=true,opposingEdgeMismatches=0,layerEdgeMismatches=0,
  sourcePNGPixelComparisons=N*N,tilePreviewPixelComparisons=N*N*4,nativeWrapPixelComparisons=480*270,
  meanLuminance=sumLum/(N*N),maxLuminance=maxLum,nebulaCoverage=nebulaPixels/(N*N),starPixels=starPixels,starGroups=#stars,
  unityIntegrated=false})
saveJSON('manifest.json',{generatorId='far-space-v1',canvas={width=512,height=512},seamlessX=true,seamlessY=true,
  palette=hex,layers=names,main='BG_FarSpace.png',editable='BG_FarSpace.aseprite',
  preview='BG_FarSpace_TilePreview_2x2.png',native='BG_FarSpace_Native_480x270.png',
  note='Opaque far-space tile. Palette-reference copies only; no approved source modified. No Unity integration.'})
