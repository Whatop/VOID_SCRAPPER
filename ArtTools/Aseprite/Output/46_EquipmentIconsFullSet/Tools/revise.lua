-- Revises only our freshly authored pack-46 documents, with byte-for-byte backups.
local out=assert(app.params.outputDir)
local backupFolder=app.params.revisionFolder or 'FirstDraft'
local f=assert(io.open(out..'/manifest.json','r'));local m=json.decode(f:read('*a'));f:close()
local revised={}
for _,row in ipairs(m.entries)do
 local target=assert(Image{fromFile=out..'/Evidence/LayerIntermediates/'..row.fileStem..'__composite.png'})
 local current=assert(Image{fromFile=out..'/Exports/'..row.fileStem..'.png'})
 local differs=false
 for p in target:pixels()do if p()~=current:getPixel(p.x,p.y) then differs=true;break end end
 if differs then
  for _,pair in ipairs({{'Sources','.aseprite'},{'Exports','.png'}})do
   local src=out..'/'..pair[1]..'/'..row.fileStem..pair[2];local backup=out..'/Evidence/'..backupFolder..'/'..row.fileStem..pair[2]
   assert(not app.fs.isFile(backup),'First draft backup must remain immutable')
   f=assert(io.open(src,'rb'));local bytes=f:read('*a');f:close();f=assert(io.open(backup,'wb'));f:write(bytes);f:close()
  end
  local s=assert(app.open(out..'/Sources/'..row.fileStem..'.aseprite'))
  for i,l in ipairs(s.layers)do
   local im=assert(Image{fromFile=out..'/Evidence/LayerIntermediates/'..row.fileStem..'__'..(i-1)..'.png'})
   s:newCel(l,1,im,Point(0,0))
  end
  s:saveAs(out..'/Sources/'..row.fileStem..'.aseprite');target:saveAs(out..'/Exports/'..row.fileStem..'.png');s:close();revised[#revised+1]=row.id
 end
end
f=assert(io.open(out..'/Evidence/art-revisions-'..backupFolder..'.json','w'));f:write(json.encode(revised));f:close()
print('Refined '..#revised..' mechanisms; prior drafts retained in Evidence/'..backupFolder..'.')
