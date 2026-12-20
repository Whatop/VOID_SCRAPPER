local out=assert(app.params.outputDir)
local f=assert(io.open(out..'/Evidence/reference-source-list.json','r'));local paths=json.decode(f:read('*a'));f:close()
local report={}
for _,path in ipairs(paths)do
 local s=assert(app.open(path));local layers,tags,durations={},{},{}
 for _,l in ipairs(s.layers)do layers[#layers+1]=l.name end
 for _,t in ipairs(s.tags)do tags[#tags+1]={name=t.name,first=t.fromFrame.frameNumber,last=t.toFrame.frameNumber}end
 for _,fr in ipairs(s.frames)do durations[#durations+1]=fr.duration end
 report[#report+1]={source=path,width=s.width,height=s.height,layers=layers,tags=tags,frameDurations=durations}
 local im=Image(s.width,s.height,ColorMode.RGB);im:drawSprite(s,1);im:saveAs(out..'/References/'..app.fs.fileTitle(path)..'_inspection.png');s:close()
end
f=assert(io.open(out..'/Evidence/approved-source-inspection.json','w'));f:write(json.encode(report));f:close()
print('Read-only source inspection completed: '..#report)
