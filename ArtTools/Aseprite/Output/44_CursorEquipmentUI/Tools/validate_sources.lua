local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/Evidence/source-check-list.json','r'));local rows=json.decode(f:read('*a'));f:close()
local pc=app.pixelColor;local report={passed=true,assets={},pixelsCompared=0}
for _,r in ipairs(rows)do
 local s=assert(app.open(r.source));local png=assert(Image{fromFile=r.export})
 assert(s.width==64 and s.height==64 and #s.frames==1)
 local im=Image(64,64,ColorMode.RGB);im:drawSprite(s,1,Point(0,0))
 local layers={};for _,l in ipairs(s.layers)do layers[#layers+1]=l.name end
 local tags={};for _,t in ipairs(s.tags)do tags[#tags+1]=t.name end
 for p in im:pixels()do
  local v=p();assert(v==png:getPixel(p.x,p.y),r.id..' source/export mismatch')
  assert(pc.rgbaA(v)==0 or pc.rgbaA(v)==255)
  assert(v==im:getPixel(math.floor(p.x/r.grid)*r.grid,math.floor(p.y/r.grid)*r.grid),r.id..' grid mismatch')
 end
 im:saveAs(out..'/Evidence/Roundtrip/'..r.id..'.png')
 report.assets[#report.assets+1]={id=r.id,layers=layers,tags=tags,frames=#s.frames,dimensions={s.width,s.height},grid=r.grid,frameDurationMetadata=s.frames[1].duration,animation=false}
 report.pixelsCompared=report.pixelsCompared+4096;s:close()
end
f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(report));f:close()
print('Verified '..#rows..' sources and '..report.pixelsCompared..' pixels. Single poses, no animation claim.')
