local out=assert(app.params.outputDir);local art=assert(app.params.artRoot);local pc=app.pixelColor
local f=assert(io.open(out..'/asset_manifest.json','r'));local manifest=json.decode(f:read('*a'));f:close()
local palette={};for _,h in ipairs({'171E25','303941','515F67','78888C','ADB9B7','D6DEDA','F0F2E9','A77539','E3B260','64CDD9','C2F2EF','264C52','508C91','9FCBC8','823C44','E65C60','662C32','B84445','ED7563','6F3A26','E9913C','FFE0A2'})do palette[tonumber(h,16)]=true end
local report={passed=true,assets={},pixelsCompared=0,sourceCopyChecks={}}
for _,r in ipairs(manifest.assets)do
 local s=assert(app.open(out..'/'..r.source));local png=assert(Image{fromFile=out..'/'..r.export})
 assert(s.width==r.width and s.height==r.height and #s.frames==1 and #s.tags==0)
 assert(#s.layers==#r.layers and png.width==s.width and png.height==s.height)
 local flat=Image(s.width,s.height,ColorMode.RGB);flat:drawSprite(s,1,Point(0,0))
 local opaque=0;local colors={};local minX,minY,maxX,maxY=s.width,s.height,-1,-1
 for p in flat:pixels()do
  local v=p();assert(v==png:getPixel(p.x,p.y),r.id..' source/export mismatch')
  local a=pc.rgbaA(v);assert(a==0 or a==255,r.id..' non-binary alpha')
  if a==0 then assert(v==0,r.id..' nonzero transparent RGB') else
   local rgb=pc.rgbaR(v)*65536+pc.rgbaG(v)*256+pc.rgbaB(v);assert(palette[rgb],r.id..' off-palette')
   colors[rgb]=true;opaque=opaque+1;minX=math.min(minX,p.x);minY=math.min(minY,p.y);maxX=math.max(maxX,p.x);maxY=math.max(maxY,p.y)
  end
  assert(v==flat:getPixel(math.floor(p.x/2)*2,math.floor(p.y/2)*2),r.id..' broken 2px grid')
 end
 assert(opaque>0 and opaque<s.width*s.height)
 if r.id=='station_front_service_floor' then
  assert(s.width==96 and s.height==64 and minX==0 and minY==0 and maxX==95 and maxY==63,'Service marking must match approved outer boundary')
  for y=20,51 do for x=20,75 do assert(flat:getPixel(x,y)==0,'Arrival center must remain clear')end end
  for y=52,63 do for x=12,83 do assert(flat:getPixel(x,y)==0,'South approach must remain open')end end
  assert(opaque<.15*96*64,'Service paint must remain sparse')
 else
  assert(minX>=2 and minY>=2 and maxX<s.width-2 and maxY<s.height-2)
 end
 for i,l in ipairs(s.layers)do assert(l.name==r.layers[i]) end
 if r.id=='station_hostile_shield_intact' then
  local original=assert(app.open(art..'/Output/12_SalvageTradingStation/salvage_trading_station_shield_active.aseprite'))
  for i,old in ipairs(original.layers)do
   local new=s.layers[i];assert(new.name==old.name and new.isVisible==old.isVisible and new.opacity==old.opacity and new.blendMode==old.blendMode)
   local a,b=old:cel(1),new:cel(1);assert((a==nil)==(b==nil))
   if a then
    assert(a.position.x==b.position.x and a.position.y==b.position.y and a.image.width==b.image.width and a.image.height==b.image.height)
    for p in a.image:pixels()do assert(p()==b.image:getPixel(p.x,p.y),'Approved layer altered: '..old.name)end
   end
   report.sourceCopyChecks[#report.sourceCopyChecks+1]={layer=old.name,unchanged=true}
  end
  original:close()
 end
 local count=0;for _ in pairs(colors)do count=count+1 end
 report.assets[#report.assets+1]={id=r.id,dimensions={s.width,s.height},opaquePixels=opaque,colorCount=count,bounds={minX,minY,maxX+1,maxY+1},frames=1,animationTags=0,editableLayers=#s.layers,sourceExportEqual=true,binaryAlpha=true,grid2px=true,paletteValid=true}
 report.pixelsCompared=report.pixelsCompared+s.width*s.height;s:close()
end
-- The original sources were rendered without saving; compare those renders with their approved exports.
local originals={}
for _,id in ipairs({'raider_outpost','raider_turret','raider_power_node','raider_storage'})do
 for i,state in ipairs({'normal','active','damaged'})do originals[#originals+1]={id..'_'..i,id..'_'..state,'13_RaiderBase'}end
end
for _,state in ipairs({'neutral','shield_active','hostile_shield_broken'})do originals[#originals+1]={'salvage_trading_station_'..state..'_1','salvage_trading_station_'..state,'12_SalvageTradingStation'}end
report.approvedSourceExportChecks={}
for _,r in ipairs(originals)do
 local a=assert(Image{fromFile=out..'/Evidence/SourceInspection/'..r[1]..'.png'})
 local b=assert(Image{fromFile=art..'/Output/'..r[3]..'/'..r[2]..'.png'})
 assert(a.width==b.width and a.height==b.height)
 for p in a:pixels()do assert(p()==b:getPixel(p.x,p.y),'Original source/export mismatch: '..r[2])end
 report.approvedSourceExportChecks[#report.approvedSourceExportChecks+1]={id=r[2],equal=true}
end
f=assert(io.open(out..'/validation.json','w'));f:write(json.encode(report));f:close()
print('PASS: '..#report.assets..' new assets, '..report.pixelsCompared..' pixels, 11 unchanged station layers, 15 approved pose comparisons.')
