local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/asset-map.json','r'));local rows=json.decode(f:read('*a'));f:close()
local pc=app.pixelColor;local report={passed=true,assets={},exportPixelsCompared=0,layerPixelsCompared=0}
for _,r in ipairs(rows)do
 local s=assert(app.open(r.source));local png=assert(Image{fromFile=r.export})
 assert(s.width==r.dimensions[1] and s.height==r.dimensions[2] and #s.frames==1 and #s.tags==0,r.id)
 assert(#s.layers==#r.layers)
 local flat=Image(s.width,s.height,ColorMode.RGB);flat:drawSprite(s,1)
 for p in flat:pixels()do
  assert(p()==png:getPixel(p.x,p.y),r.id..' source/export mismatch')
  assert(pc.rgbaA(p())==0 or pc.rgbaA(p())==255,r.id..' non-binary alpha')
 end
 local names={}
 for i,l in ipairs(s.layers)do
  names[#names+1]=l.name;assert(l.name==r.layers[i].name)
  local expected=assert(Image{fromFile=r.layers[i].path});local cel=l:cel(1);assert(cel.position.x==0 and cel.position.y==0)
  for p in expected:pixels()do assert(p()==cel.image:getPixel(p.x,p.y),r.id..' layer mismatch')end
  report.layerPixelsCompared=report.layerPixelsCompared+s.width*s.height
 end
 flat:saveAs(out..'/Evidence/Roundtrip/'..r.id..'.png')
 report.exportPixelsCompared=report.exportPixelsCompared+s.width*s.height
 report.assets[#report.assets+1]={id=r.id,dimensions={s.width,s.height},layers=names,frameCount=1,tags=0,animation=false,frameDurationMetadata=s.frames[1].duration}
 s:close()
end
f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(report));f:close()
print('PASS '..#rows..' sources; '..report.exportPixelsCompared..' export pixels; '..report.layerPixelsCompared..' editable layer pixels')
