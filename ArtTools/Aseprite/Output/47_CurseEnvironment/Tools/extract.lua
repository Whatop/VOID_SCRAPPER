-- Read approved masters; write inspection copies only inside pack 47.
local root,out=app.params.root,app.params.out
local packs={{'35_FarSpace','BG_FarSpace'},{'36_MidDistanceSpace','BG_MidDistanceSpace'},{'37_NearDebris','BG_NearDebris'}}
local inventory={}
for _,p in ipairs(packs) do
 local source=root..'/ArtTools/Aseprite/Output/'..p[1]..'/'..p[2]..'.aseprite'
 local s=assert(app.open(source));local row={id=p[2],source=source,layers={},width=s.width,height=s.height}
 for i,l in ipairs(s.layers) do
  local im=Image(s.width,s.height,ColorMode.RGB)
  local cel=l:cel(1);if cel then im:drawImage(cel.image,cel.position) end
  local path=out..'/References/'..p[2]..'_layer'..i..'.png';im:saveAs(path)
  row.layers[#row.layers+1]={name=l.name,path=path}
 end
 inventory[#inventory+1]=row;s:close()
end
local f=assert(io.open(out..'/Evidence/approved-layers.json','w'));f:write(json.encode(inventory));f:close()
