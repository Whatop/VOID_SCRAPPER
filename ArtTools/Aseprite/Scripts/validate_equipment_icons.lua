local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/equipment_spec.json','r'));local spec=json.decode(f:read('*a'));f:close()
local pc=app.pixelColor;local allowed={};for _,v in pairs(spec.palette)do allowed[tonumber(v,16)]=true end
local report={passed=true,assets={},pixelsCompared=0,checks={'Reopened layered Aseprite versus PNG','64x64 full canvas','One static frame and Icon tag','Five named editable layers','Binary alpha and transparent RGB zero','Sampled approved palette only','Exact 2px construction blocks','Transparent frame margins'}}
for _,r in ipairs(spec.icons)do
 local s=assert(app.open(out..'/Sources/'..r.stem..'.aseprite'))
 assert(s.width==64 and s.height==64 and #s.frames==1 and #s.layers==5)
 assert(#s.tags==1 and s.tags[1].name=='Icon' and s.tags[1].fromFrame.frameNumber==1 and s.tags[1].toFrame.frameNumber==1)
 local im=Image(64,64,ColorMode.RGB);im:drawSprite(s,1,Point(0,0))
 local png=assert(Image{fromFile=out..'/Exports/'..r.stem..'.png'});assert(png.width==64 and png.height==64)
 local colors={};local minX,minY,maxX,maxY=64,64,-1,-1;local opaque=0
 for p in im:pixels()do
  local v=p();assert(v==png:getPixel(p.x,p.y),r.id..' source mismatch')
  local a=pc.rgbaA(v);assert(a==0 or a==255)
  if a==0 then assert(v==0)else
   assert(allowed[pc.rgbaR(v)*65536+pc.rgbaG(v)*256+pc.rgbaB(v)],r.id..' off-palette')
   colors[v]=true;opaque=opaque+1;minX=math.min(minX,p.x);minY=math.min(minY,p.y);maxX=math.max(maxX,p.x);maxY=math.max(maxY,p.y)
  end
  assert(v==im:getPixel(math.floor(p.x/2)*2,math.floor(p.y/2)*2),r.id..' broken 2px grid')
 end
 assert(minX>=2 and minY>=2 and maxX<=61 and maxY<=61,r.id..' touches margin')
 local n=0;for _ in pairs(colors)do n=n+1 end;assert(n<=17)
 local layers={};for _,l in ipairs(s.layers)do layers[#layers+1]=l.name end
 report.assets[#report.assets+1]={id=r.id,source=r.source,export=r.export,dimensions={64,64},bounds={minX,minY,maxX+1,maxY+1},opaquePixels=opaque,colors=n,layers=layers,pivot={0.5,0.5},frameCount=1,tag='Icon'}
 report.pixelsCompared=report.pixelsCompared+4096;s:close()
end
f=assert(io.open(out..'/source_export_validation.json','w'));f:write(json.encode(report));f:close()
print('VALIDATED '..#report.assets..' icons / '..report.pixelsCompared..' pixels')
