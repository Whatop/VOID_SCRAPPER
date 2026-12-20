local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/manifest.json','r'));local m=json.decode(f:read('*a'));f:close()
f=assert(io.open(out..'/palette.json','r'));local p=json.decode(f:read('*a'));f:close()
local allowed={};for _,v in pairs(p)do allowed[tonumber(v,16)]=true end
local pc=app.pixelColor
local report={passed=true,assets={},pixelsCompared=0,layerPixelsCompared=0,unityRun=false}
for _,row in ipairs(m.entries)do
 local s=assert(app.open(out..'/Sources/'..row.fileStem..'.aseprite'))
 assert(s.width==64 and s.height==64 and #s.frames==1 and #s.layers==5 and #s.tags==0,row.id..' document')
 local im=Image(64,64,ColorMode.RGB);im:drawSprite(s,1,Point(0,0))
 local png=assert(Image{fromFile=out..'/Exports/'..row.fileStem..'.png'})
 local reference=assert(Image{fromFile=out..'/Evidence/LayerIntermediates/'..row.fileStem..'__composite.png'})
 local bounds={64,64,0,0};local colors={};local opaque=0;local layerCounts={}
 for i,layer in ipairs(s.layers)do
  assert(layer.name==row.layers[i] and layer.isVisible,row.id..' layer name')
  local cel=assert(layer:cel(1));local check=Image(64,64,ColorMode.RGB);check:drawImage(cel.image,cel.position)
  local original=assert(Image{fromFile=out..'/Evidence/LayerIntermediates/'..row.fileStem..'__'..(i-1)..'.png'})
  local n=0
  for q in check:pixels()do assert(q()==original:getPixel(q.x,q.y),row.id..' layer equality');if pc.rgbaA(q())>0 then n=n+1 end end
  assert(n>0,row.id..' empty layer');layerCounts[#layerCounts+1]={name=layer.name,opaquePixels=n};report.layerPixelsCompared=report.layerPixelsCompared+4096
 end
 for q in im:pixels()do
  local v=q();assert(v==png:getPixel(q.x,q.y) and v==reference:getPixel(q.x,q.y),row.id..' flattened equality')
  local alpha=pc.rgbaA(v);assert(alpha==0 or alpha==255,row.id..' alpha')
  if alpha==0 then assert(v==0,row.id..' transparent RGB')else
   local rgb=pc.rgbaR(v)*65536+pc.rgbaG(v)*256+pc.rgbaB(v);assert(allowed[rgb],row.id..' palette');colors[rgb]=true;opaque=opaque+1
   bounds[1]=math.min(bounds[1],q.x);bounds[2]=math.min(bounds[2],q.y);bounds[3]=math.max(bounds[3],q.x+1);bounds[4]=math.max(bounds[4],q.y+1)
  end
  assert(v==im:getPixel(math.floor(q.x/2)*2,math.floor(q.y/2)*2),row.id..' grid')
 end
 assert(bounds[1]>=2 and bounds[2]>=2 and bounds[3]<=62 and bounds[4]<=62,row.id..' clipped margin')
 local nc=0;for _ in pairs(colors)do nc=nc+1 end
 im:saveAs(out..'/Evidence/Roundtrip/'..row.fileStem..'.png')
 report.assets[#report.assets+1]={id=row.id,canvas={64,64},bounds=bounds,opaquePixels=opaque,colors=nc,layers=layerCounts,frames=1,animation=false}
 report.pixelsCompared=report.pixelsCompared+4096;s:close()
end
f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(report));f:close()
print('PASS '..#report.assets..' reopened sources; '..report.pixelsCompared..' composite pixels; '..report.layerPixelsCompared..' layer pixels.')
