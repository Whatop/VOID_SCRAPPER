-- Review-only glyphs. No enum IDs, bindings or targeting rules are assigned.
local out=assert(app.params.outputDir)
assert(out:match('44_CursorEquipmentUI$'))
local pc=app.pixelColor
local ink=pc.rgba(249,252,252,255);local edge=pc.rgba(7,9,25,255)
for _,id in ipairs({'EnemyCandidate','InteractionEligible'})do
 local dest=out..'/Proposals/Sources/'..id..'.aseprite'
 local f=io.open(dest,'rb');if f then f:close();if app.params.revision~='true'then error('Refusing overwrite without explicit same-task revision')end end
 local s=Sprite(64,64,ColorMode.RGB);s.layers[1].name='PROPOSAL ONLY - contrast'
 local b=Image(64,64,ColorMode.RGB);s:newCel(s.layers[1],1,b)
 local l=s:newLayer();l.name='PROPOSAL ONLY - target glyph';local im=Image(64,64,ColorMode.RGB);s:newCel(l,1,im)
 local points={}
 if id=='EnemyCandidate'then
  -- Broken corner brackets, not a lock-on ring or hit confirmation.
  for _,corner in ipairs({{3,3,1,1},{12,3,-1,1},{3,12,1,-1},{12,12,-1,-1}})do
   for i=0,2 do points[#points+1]={corner[1]+i*corner[3],corner[2]};points[#points+1]={corner[1],corner[2]+i*corner[4]}end
  end
 else
  -- Two open facing brackets with a free centre; no baked key or localized text.
  points={{4,6},{4,7},{4,8},{4,9},{5,6},{5,9},{11,6},{11,7},{11,8},{11,9},{10,6},{10,9}}
 end
 local function dot(img,x,y,c)for yy=y*4,y*4+3 do for xx=x*4,x*4+3 do img:drawPixel(xx,yy,c)end end end
 for _,p in ipairs(points)do for dy=-1,1 do for dx=-1,1 do dot(b,p[1]+dx,p[2]+dy,edge)end end end
 for _,p in ipairs(points)do dot(im,p[1],p[2],ink)end
 s.layers[1]:cel(1).image=b;s.layers[2]:cel(1).image=im;s:saveAs(dest)
 local flat=Image(64,64,ColorMode.RGB);flat:drawSprite(s,1);flat:saveAs(out..'/Proposals/Exports/'..id..'.png');s:close()
end
