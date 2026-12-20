-- Create-only additive state artwork. Never save an approved input or rebuild a pack.
local out=assert(app.params.outputDir)
local art=assert(app.params.artRoot)
local pc=app.pixelColor
local function color(hex) return pc.rgba(tonumber(hex:sub(1,2),16),tonumber(hex:sub(3,4),16),tonumber(hex:sub(5,6),16),255) end
local C={dark=color('171E25'),steel=color('303941'),rim=color('515F67'),light=color('ADB9B7'),white=color('D6DEDA'),red=color('E65C60'),redDark=color('823C44'),amber=color('E9913C'),warm=color('FFE0A2'),cyan=color('64CDD9'),ice=color('C2F2EF')}
local records={}
local function exists(path) local f=io.open(path,'rb');if f then f:close();return true end;return false end
local function pixel(im,x,y,c) for yy=y*2,y*2+1 do for xx=x*2,x*2+1 do im:drawPixel(xx,yy,c) end end end
local function rect(im,x,y,w,h,c) for yy=y,y+h-1 do for xx=x,x+w-1 do pixel(im,xx,yy,c) end end end
local function line(im,x0,y0,x1,y1,c)
 local dx,dy=math.abs(x1-x0),-math.abs(y1-y0);local sx,sy=x0<x1 and 1 or -1,y0<y1 and 1 or -1;local e=dx+dy
 while true do pixel(im,x0,y0,c);if x0==x1 and y0==y1 then break end;local e2=e*2;if e2>=dy then e=e+dy;x0=x0+sx end;if e2<=dx then e=e+dx;y0=y0+sy end end
end
local function outline(im,x,y,w,h,c) rect(im,x,y,w,1,c);rect(im,x,y+h-1,w,1,c);rect(im,x,y,1,h,c);rect(im,x+w-1,y,1,h,c) end
local function newSprite(size) local s=Sprite(size,size,ColorMode.RGB);s:deleteLayer(s.layers[1]);return s end
local function layer(s,name)
 local l=s:newLayer();l.name=name;local im=Image(s.width,s.height,ColorMode.RGB);s:newCel(l,1,im,Point(0,0));return l,im
end
local function attach(s,l,im) l:cel(1).image=im end
local function copyFrame(path,frame)
 local original=assert(app.open(path));local s=newSprite(original.width)
 for _,l in ipairs(original.layers) do
  local n=s:newLayer();n.name=l.name;n.isVisible=l.isVisible;n.opacity=l.opacity;n.blendMode=l.blendMode
  local c=l:cel(frame);if c then s:newCel(n,1,Image(c.image),c.position) end
 end
 original:close();return s
end
local function save(s,id,description,reuse)
 assert(#s.frames==1 and #s.tags==0,'Static poses have no animation tags')
 local src=out..'/Sources/'..id..'.aseprite';local png=out..'/Exports/'..id..'.png'
 assert(not exists(src) and not exists(png),'Refusing to replace previous output: '..id)
 -- Duration is merely an Aseprite still-frame container value, never an animation contract.
 s.frames[1].duration=0.1;s:saveAs(src)
 local flat=Image(s.width,s.height,ColorMode.RGB);flat:drawSprite(s,1,Point(0,0));flat:saveAs(png)
 local layers={};for _,l in ipairs(s.layers)do layers[#layers+1]=l.name end
 records[#records+1]={id=id,source='Sources/'..id..'.aseprite',export='Exports/'..id..'.png',width=s.width,height=s.height,anchor={s.width/2,s.height/2},frameCount=1,animation=false,tags={},layers=layers,description=description,reusedSource=reuse}
 s:close()
end

-- Intact hull and cyan shield are copied layer-for-layer; only the service sign and lamps change.
local original=art..'/Output/12_SalvageTradingStation/salvage_trading_station_shield_active.aseprite'
local s=copyFrame(original,1)
local l,im=layer(s,'Hostile service sign - no physical barrier')
rect(im,24,15,16,7,C.dark)
line(im,29,15,35,15,C.red);line(im,29,21,35,21,C.red)
line(im,28,16,28,20,C.red);line(im,36,16,36,20,C.red)
line(im,29,18,35,18,C.white)
rect(im,24,23,16,1,C.redDark);rect(im,24,23,4,1,C.red);rect(im,36,23,4,1,C.red)
attach(s,l,im)
l,im=layer(s,'Hostile warning lamps')
rect(im,20,20,1,2,C.red);rect(im,43,20,1,2,C.red);pixel(im,30,7,C.red)
attach(s,l,im)
save(s,'station_hostile_shield_intact','Remote hostility / unavailable service; unchanged intact hull, emitters and cyan shield. No gate is added.',original)

-- Power badges align with the existing 64px power-node canvas. Reuse the original active/normal hull poses.
for _,online in ipairs({true,false})do
 s=newSprite(64);l,im=layer(s,'Quiet indicator backplate')
 rect(im,20,1,11,11,C.dark);outline(im,21,2,9,9,C.rim);rect(im,22,3,7,7,C.dark);attach(s,l,im)
 l,im=layer(s,online and 'Energized bolt' or 'Offline open circuit')
 if online then
  rect(im,25,3,3,1,C.warm);rect(im,24,4,3,1,C.warm);rect(im,23,5,3,1,C.amber)
  rect(im,23,6,5,1,C.amber);rect(im,25,7,2,1,C.warm);rect(im,24,8,2,1,C.warm);pixel(im,24,9,C.amber)
 else
  rect(im,22,7,2,2,C.light);rect(im,27,7,2,2,C.light)
  line(im,23,6,26,3,C.light);pixel(im,28,4,C.rim)
 end
 attach(s,l,im)
 save(s,online and 'base_power_energized_overlay' or 'base_power_offline_overlay',online and 'Bolt: energized security node. Pair with approved active power-node pose.' or 'Open circuit: intact but offline security node. Pair with approved normal pose; surviving guards remain dangerous.','13_RaiderBase/raider_power_node.aseprite')
end

-- Prison machine overlays: shield protection, never an unbound gate or an open cell.
for _,protected in ipairs({true,false})do
 s=newSprite(128);l,im=layer(s,'Protection indicator backplate')
 rect(im,23,1,18,14,C.dark);rect(im,24,2,16,12,C.steel);rect(im,25,3,14,10,C.dark);attach(s,l,im)
 l,im=layer(s,protected and 'Closed shield symbol' or 'Split shield symbol')
 local col=protected and C.amber or C.light
 if protected then
  line(im,27,4,36,4,col);line(im,27,4,27,8,col);line(im,36,4,36,8,col)
  line(im,27,8,31,11,col);line(im,36,8,32,11,col);line(im,31,11,32,11,col)
  rect(im,30,6,4,2,C.warm)
 else
  line(im,25,4,29,4,col);line(im,25,4,25,8,col);line(im,25,8,29,11,col)
  line(im,34,4,38,4,col);line(im,38,4,38,8,col);line(im,38,8,34,11,col)
  rect(im,31,5,2,4,C.amber)
 end
 attach(s,l,im)
 l,im=layer(s,protected and 'Connected protection brackets' or 'Withdrawn protection ticks')
 for _,x in ipairs({7,56})do
  local d=x==7 and 1 or -1
  if protected then
   line(im,x,20,x,26,C.dark);line(im,x,20,x+d*5,20,C.dark)
   line(im,x+d,21,x+d,25,col);line(im,x+d,21,x+d*4,21,col)
   line(im,x,38,x,44,C.dark);line(im,x,44,x+d*5,44,C.dark)
   line(im,x+d,39,x+d,43,col);line(im,x+d,43,x+d*4,43,col)
  else
   rect(im,x==7 and 6 or 55,21,3,2,C.dark);rect(im,x==7 and 6 or 55,42,3,2,C.dark)
   rect(im,x==7 and 6 or 55,21,2,1,col);rect(im,x==7 and 6 or 55,43,2,1,col)
  end
 end
 attach(s,l,im)
 save(s,protected and 'base_prison_protected_overlay' or 'base_prison_vulnerable_overlay',protected and 'Closed shield / connected brackets. Protected machine remains physically intact.' or 'Split shield / withdrawn ticks. Machine can be attacked; NPC is not yet rescued.','Runtime prison: Assets/Space Kit/Walls/DIx2.png, unchanged')
end

-- A compact route-status badge, reused before rescue and beside the spawned portal.
for _,available in ipairs({true,false})do
 s=newSprite(32);l,im=layer(s,'Route status backplate')
 rect(im,1,3,14,10,C.dark);rect(im,2,2,12,12,C.dark);attach(s,l,im)
 l,im=layer(s,available and 'Connected route' or 'Disconnected route')
 if available then
  outline(im,3,5,6,6,C.cyan);outline(im,7,5,6,6,C.cyan)
  rect(im,6,7,4,2,C.ice)
 else
  line(im,3,5,5,5,C.light);line(im,3,5,3,10,C.light);line(im,3,10,5,10,C.light)
  line(im,10,5,12,5,C.light);line(im,12,5,12,10,C.light);line(im,10,10,12,10,C.light)
  line(im,6,10,9,5,C.amber)
 end
 attach(s,l,im)
 save(s,available and 'portal_route_available' or 'portal_route_unavailable',available and 'Connected route: developer-confirmed living non-hostile destination. Before rescue this is route viability, not permission to enter.' or 'Broken route: destination unavailable. Detailed reason belongs to localized UI. Do not show a ready travel effect.',nil)
end
local f=assert(io.open(out..'/asset_manifest.json','w'));f:write(json.encode({pack='42_BaseStationStates',grid=2,transparent=true,animationProduced=false,assets=records}));f:close()
print('CREATED '..#records..' static editable sources and transparent PNGs. No service-floor export: layout approval required.')
