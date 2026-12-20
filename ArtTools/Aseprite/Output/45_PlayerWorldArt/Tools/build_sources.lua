local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/asset-map.json','r'));local rows=json.decode(f:read('*a'));f:close()
local function absent(path)local f=io.open(path,'rb');if f then f:close();error('Refusing overwrite: '..path)end end
for _,r in ipairs(rows)do
 absent(r.source);absent(r.export)
 local s=Sprite(r.dimensions[1],r.dimensions[2],ColorMode.RGB);s:deleteLayer(s.layers[1])
 for _,v in ipairs(r.layers)do local l=s:newLayer();l.name=v.name;s:newCel(l,1,assert(Image{fromFile=v.path}),Point(0,0))end
 s:saveAs(r.source);local flat=Image(s.width,s.height,ColorMode.RGB);flat:drawSprite(s,1);flat:saveAs(r.export);s:close()
 print(r.id..': editable static pose')
end
