local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/manifest.json','r'));local m=json.decode(f:read('*a'));f:close()
local ref=assert(app.params.referenceDir)
local prior={}
for _,filename in ipairs(app.fs.listFiles(ref)) do
 if app.fs.fileExtension(filename)=='aseprite' then
  local s=assert(app.open(ref..'/'..filename)); local names={}
  for _,layer in ipairs(s.layers)do names[#names+1]=layer.name end
  prior[#prior+1]={path=filename,width=s.width,height=s.height,frames=#s.frames,layers=names}
  s:close()
 end
end
assert(#prior==28,'Expected 28 editable reference sources')
f=assert(io.open(out..'/Evidence/reference-source-inspection.json','w'));f:write(json.encode(prior));f:close()
for _,row in ipairs(m.entries)do
 local source=out..'/Sources/'..row.fileStem..'.aseprite'
 local export=out..'/Exports/'..row.fileStem..'.png'
 assert(not app.fs.isFile(source) and not app.fs.isFile(export),'Create-only: output already exists '..source)
 local s=Sprite(64,64,ColorMode.RGB)
 for i,name in ipairs(row.layers)do
  local layer=i==1 and s.layers[1] or s:newLayer();layer.name=name
  local im=assert(Image{fromFile=out..'/Evidence/LayerIntermediates/'..row.fileStem..'__'..(i-1)..'.png'})
  s:newCel(layer,1,im,Point(0,0))
 end
 s.frames[1].duration=0.1 -- Static inspection frame only. No animation or tag.
 local pal=Palette(18);pal:setColor(0,Color{r=0,g=0,b=0,a=0})
 local pf=assert(io.open(out..'/palette.json','r'));local p=json.decode(pf:read('*a'));pf:close()
 local idx=1;for _,name in ipairs({'outline','dark','shadow','steel','light','shine','white','cyan','cyanLight','amber','amberLight','green','greenLight','blue','blueLight','purple','purpleLight'})do
  local v=tonumber(p[name],16);pal:setColor(idx,Color{r=math.floor(v/65536),g=math.floor(v/256)%256,b=v%256,a=255});idx=idx+1
 end
 s:setPalette(pal);s:saveAs(source)
 local im=Image(64,64,ColorMode.RGB);im:drawSprite(s,1,Point(0,0));im:saveAs(export);s:close()
end
print('Created '..#m.entries..' layered Aseprite sources and exports; inspected '..#prior..' reference sources.')
