local out=assert(app.params.out)
local root=assert(app.params.root)
local files={
 '19_WorldPickups/Pickup_Credit.aseprite','19_WorldPickups/Pickup_Scrap.aseprite','19_WorldPickups/Pickup_Heal.aseprite',
 '45_PlayerWorldArt/Production/Sources/Tutorial_Craft_Normal.aseprite','45_PlayerWorldArt/Production/Sources/Supply_01.aseprite','45_PlayerWorldArt/Production/Sources/Wreck_03.aseprite',
 '02_Core/purple_corrupted/core_purple_corrupted_active.aseprite','46_EquipmentIconsFullSet/Sources/03_rf_shield_cell.aseprite'}
local result={}
for i,path in ipairs(files)do
 local s=assert(app.open(root..'/ArtTools/Aseprite/Output/'..path));local ls={};local ts={}
 for _,l in ipairs(s.layers)do ls[#ls+1]={name=l.name,visible=l.isVisible,opacity=l.opacity}end
 for _,t in ipairs(s.tags)do ts[#ts+1]={name=t.name,from=t.fromFrame.frameNumber,to=t.toFrame.frameNumber}end
 local im=Image(s.width,s.height,ColorMode.RGB);im:drawSprite(s,1,Point(0,0));im:saveAs(out..'/References/Editable_'..i..'.png')
 result[#result+1]={path=path,width=s.width,height=s.height,frames=#s.frames,layers=ls,tags=ts};s:close()
end
local f=assert(io.open(out..'/Evidence/editable-source-inspection.json','w'));f:write(json.encode(result));f:close()

