-- Create-only modular art trial. No approved source or Unity asset is written.
local out=assert(app.params.outputDir)
local function absent(p)local f=io.open(p,'rb');if f then f:close();error('Refusing to overwrite '..p)end end
local pc=app.pixelColor
local function color(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local C={void=color('171E25'),metal=color('303941'),edge=color('515F67'),teal=color('264C52'),red=color('662C32')}
local assets={}
local function produce(faction,kind,w,h)
  local id=faction..'_'..kind
  absent(out..'/Sources/'..id..'.aseprite');absent(out..'/Exports/'..id..'.png')
  local s=Sprite(w,h,ColorMode.RGB);s:deleteLayer(s.layers[1])
  local ims={};local names={'Structural fill','Edge metal - inside footprint','Quiet plate joints','Faction cladding accents'}
  for i,name in ipairs(names)do local l=s:newLayer();l.name=name;ims[i]=Image(w,h,ColorMode.RGB);s:newCel(l,1,ims[i],Point(0,0)) end
  -- All design work is on a 2-source-pixel motif grid. Rectangles below are logical pixels.
  local function dot(layer,x,y,c)
    for yy=y*2,y*2+1 do for xx=x*2,x*2+1 do
      if xx>=0 and yy>=0 and xx<w and yy<h then ims[layer]:drawPixel(xx,yy,c) end
    end end
  end
  local function rect(layer,x,y,rw,rh,c)for yy=y,y+rh-1 do for xx=x,x+rw-1 do dot(layer,xx,yy,c)end end end
  local accent=faction=='civilian' and C.teal or C.red
  local footprint,connections,rule
  if kind=='deck_fill' then
    rect(1,0,0,32,32,C.void)
    if faction=='civilian' then
      rect(3,6,8,5,1,C.metal);rect(3,6,8,1,3,C.metal)
      rect(3,23,22,3,1,C.metal);rect(3,25,20,1,2,C.metal)
      rect(4,8,9,2,1,accent)
    else
      rect(3,7,8,6,1,C.metal);rect(3,7,9,1,4,C.metal)
      for i=0,3 do dot(3,21+i,20+i,C.metal)end
      rect(3,24,20,1,3,C.metal);rect(4,8,10,2,1,accent)
    end
    footprint={0,0,64,64};connections='All four edges repeat; outer 8 pixels have no seam line.'
    rule='Tile at native texels; root-relative phase shared by adjacent masked chunks. Full opaque fill canvas is intentional.'
  elseif kind=='deck_edge' then
    rect(1,0,0,32,8,C.void);rect(2,0,0,32,1,C.metal)
    rect(4,8,1,4,1,accent)
    if faction=='raider' then rect(3,24,2,1,3,C.metal);rect(3,21,4,3,1,C.metal)end
    footprint={0,0,64,16};connections='Left/right identical; interior rows return to fill color. North-facing edge.'
    rule='Repeat along tangent; crop terminal at 4px increments. Cardinal quarter-turns only. Oblique boundary uses masked native 2px edge patches, not a stretched/rotated full strip.'
  elseif kind=='deck_corner' then
    -- North-west 45-degree clipped corner; half-plane filled toward bottom/right.
    for y=0,15 do for x=0,15 do
      if x+y>=16 then dot(1,x,y,C.void);if x+y==16 then dot(2,x,y,C.metal)end end
    end end
    rect(4,12,13,2,1,accent)
    footprint={0,0,32,32};connections='45-degree clip; solid inside is south/east. Cardinal rotations/reflections.'
    rule='Native crop for 24px or 16px 45-degree cuts. Does not claim to represent non-45 slopes; see geometry-fit report and mask assembly rules.'
  elseif kind=='wall_strip' then
    local y0=faction=='civilian' and 1 or 0;local thick=faction=='civilian' and 6 or 8
    rect(1,0,y0,32,thick,C.metal);rect(2,0,y0,32,1,C.edge);rect(2,0,y0+thick-1,32,1,C.void)
    rect(3,15,y0+1,1,thick-2,C.void);rect(3,16,y0+1,1,thick-2,C.edge)
    rect(4,5,y0+2,4,1,accent)
    footprint={0,y0*2,64,(y0+thick)*2};connections='Repeat left/right. No end face in repeating strip.'
    rule='Opaque width is 12px civilian or 16px Raider. Civilian transparent padding is 2px north/south, not collision.'
  elseif kind=='wall_endcap' then
    local y0=faction=='civilian' and 5 or 4;local thick=faction=='civilian' and 6 or 8
    rect(1,0,y0,16,thick,C.metal);rect(2,0,y0,16,1,C.edge);rect(2,0,y0+thick-1,16,1,C.void)
    rect(2,0,y0+1,1,thick-2,C.edge);rect(3,2,y0+2,1,thick-4,C.void)
    rect(4,4,y0+2,2,1,accent)
    footprint={0,y0*2,32,(y0+thick)*2};connections='Exposed face west; open connection east. Mirror for east end.'
    rule='Use first 8px for a compact end, crop/continue remaining body natively. Solid footprint never protrudes beyond rectangle.'
  elseif kind=='wall_corner' then
    assert(faction=='raider','Current station rectangles have no connected L corner; do not add one.')
    rect(1,0,0,16,8,C.metal);rect(1,0,8,8,8,C.metal)
    rect(2,0,0,16,1,C.edge);rect(2,0,1,1,15,C.edge)
    rect(2,8,7,8,1,C.void);rect(2,7,8,1,8,C.void)
    rect(3,4,4,2,1,C.void);rect(4,3,2,2,1,accent)
    footprint={0,0,32,32};connections='L union: top 16px band + left 16px band. South/east open arms.'
    rule='Fit only an existing union of 16px wall boxes. Cardinal rotation/reflection. Never fill the transparent 16x16 inner quadrant.'
  end
  -- Cels hold independently editable paint, never a single flattened imported PNG.
  for i,l in ipairs(s.layers)do l:cel(1).image=ims[i]end
  s.frames[1].duration=.1
  s:saveAs(out..'/Sources/'..id..'.aseprite')
  local flat=Image(w,h,ColorMode.RGB);flat:drawSprite(s,1,Point(0,0));flat:saveAs(out..'/Exports/'..id..'.png')
  assets[#assets+1]={id=id,faction=faction,kind=kind,width=w,height=h,pivot={w/2,h/2},normalizedPivot={.5,.5},ppu=32,source='Sources/'..id..'.aseprite',export='Exports/'..id..'.png',layers=names,frameCount=1,animation=false,tags={},sourceMotifGrid=2,geometryGrid=4,footprintXYXY=footprint,connection=connections,placementRule=rule,sorting=kind:find('deck') and 'Default -4, below hull -2 and service paint -1' or 'Default +2; retain existing state/VFX/actor ownership'}
  s:close()
end
for _,faction in ipairs({'civilian','raider'})do
  produce(faction,'deck_fill',64,64);produce(faction,'deck_edge',64,16);produce(faction,'deck_corner',32,32)
  produce(faction,'wall_strip',64,16);produce(faction,'wall_endcap',32,32)
end
produce('raider','wall_corner',32,32)
local manifest={pack='43_BaseStationModularTrial',status='ART TRIAL - not final layout approval or Unity integration',assets=assets,palette={'171E25','303941','515F67','264C52','662C32'},geometryAuthority='Logs/BaseStationBlockout/final-geometry.json',animationProduced=false,frameDurationMeaning='100ms single-frame file container only; no animation timing proposal'}
absent(out..'/asset_manifest.json');local f=assert(io.open(out..'/asset_manifest.json','w'));f:write(json.encode(manifest));f:close()
print('Created '..#assets..' layered static Aseprite modules and transparent RGBA PNG exports.')
