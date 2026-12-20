local out=assert(app.params.outputDir)
local root=assert(app.params.artRoot)
local sources={
 {'12_SalvageTradingStation','salvage_trading_station_neutral'},
 {'12_SalvageTradingStation','salvage_trading_station_shield_active'},
 {'12_SalvageTradingStation','salvage_trading_station_hostile_shield_broken'},
 {'12_SalvageTradingStation','salvage_trading_station_states'},
 {'13_RaiderBase','raider_outpost'}, {'13_RaiderBase','raider_turret'},
 {'13_RaiderBase','raider_power_node'}, {'13_RaiderBase','raider_storage'}
}
local records={}
for _,r in ipairs(sources) do
 local path=root..'/Output/'..r[1]..'/'..r[2]..'.aseprite'
 local s=assert(app.open(path)); local row={path=path,width=s.width,height=s.height,layers={},frames={},tags={}}
 for _,layer in ipairs(s.layers)do row.layers[#row.layers+1]={name=layer.name,visible=layer.isVisible,opacity=layer.opacity,celCount=#layer.cels} end
 for _,frame in ipairs(s.frames)do
  row.frames[#row.frames+1]={number=frame.frameNumber,duration=frame.duration}
  local im=Image(s.width,s.height,ColorMode.RGB);im:drawSprite(s,frame.frameNumber,Point(0,0))
  im:saveAs(out..'/Evidence/SourceInspection/'..r[2]..'_'..frame.frameNumber..'.png')
 end
 for _,tag in ipairs(s.tags)do row.tags[#row.tags+1]={name=tag.name,from=tag.fromFrame.frameNumber,to=tag.toFrame.frameNumber} end
 records[#records+1]=row;s:close()
end
local f=assert(io.open(out..'/Evidence/editable_source_inventory.json','w'));f:write(json.encode(records));f:close()
print('Read 8 approved editable sources. Originals were opened read-only and not saved.')
