-- Additive, create-only Aseprite authoring. Never touches approved originals.
local out=assert(app.params.outputDir)
local function absent(p)local f=io.open(p,'rb');if f then f:close();error('Refusing overwrite: '..p)end end
local pc=app.pixelColor
local function rgb(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local C={B=rgb('070919'),S=rgb('657481'),L=rgb('C4CCCB'),W=rgb('F9FCFC'),C=rgb('4BA4BC'),A=rgb('F9E36B')}
local states={'Default','Hover','Pressed','Disabled','Upgrade','Select','Launch','Crosshair'}
for n,state in ipairs(states)do
 local stem=string.format('%02d_%s',n-1,state)
 local sp=out..'/Sources/'..stem..'.aseprite';local ep=out..'/Exports/'..stem..'.png'
 absent(sp);absent(ep)
 local s=Sprite(64,64,ColorMode.RGB);s:deleteLayer(s.layers[1])
 local ims={}
 for i,name in ipairs({'Contrast silhouette','Pointer or aim body','State symbol - no gameplay authority'})do
  local l=s:newLayer();l.name=name;ims[i]=Image(64,64,ColorMode.RGB);s:newCel(l,1,ims[i],Point(0,0))
 end
 local function dot(layer,x,y,c)
  if x<0 or x>15 or y<0 or y>15 then return end
  for yy=y*4,y*4+3 do for xx=x*4,x*4+3 do ims[layer]:drawPixel(xx,yy,C[c])end end
 end
 local function rect(layer,x,y,w,h,c)for yy=y,y+h-1 do for xx=x,x+w-1 do dot(layer,xx,yy,c)end end end
 if state~='Crosshair' then
  local arrow={'WB','WWB','WLWB','WLLWB','WLLLWB','WLLLLWB','WLLLLLWB','WLLLLLLWB','WLLWBBBBBB','WLWBSWB','WWB BSWB','WB   BB','B'}
  for y,row in ipairs(arrow)do for x=1,#row do local c=row:sub(x,x);if C[c]then dot(c=='B' and 1 or 2,x-1,y-1,state=='Pressed' and c=='L' and 'S' or c)end end end
  if state~='Default' then
   -- A separate outlined badge at the tail leaves the click tip invariant.
   local patterns={
    Hover={'WW..WW','W....W','......','......','W....W','WW..WW'},
    Pressed={'......','WWWWWW','.WWWW.','......','.WWWW.','......'},
    Disabled={'.WWWW.','WW..WW','W..WWW','W.WW.W','WWW..W','.WWWW.'},
    Upgrade={'..WW..','.WWWW.','WW..WW','..WW..','..WW..','..WW..'},
    Select={'..WW..','.W..W.','W....W','W....W','.W..W.','..WW..'},
    Launch={'W..W..','WW.WW.','.WW.WW','.WW.WW','WW.WW.','W..W..'} }
   local pat=patterns[state]
   for y,row in ipairs(pat)do for x=1,#row do if row:sub(x,x)=='W'then
    for dy=-1,1 do for dx=-1,1 do dot(1,x+8+dx,y+8+dy,'B')end end
   end end end
   for y,row in ipairs(pat)do for x=1,#row do if row:sub(x,x)=='W'then dot(3,x+8,y+8,state=='Disabled' and 'L' or state=='Upgrade' and 'A' or 'W')end end end
  end
 else
  -- Hotspot (32,32), logical (8,8); open centre shows the actual target.
  local cells={}
  for _,a in ipairs({2,3,4,11,12,13})do for _,b in ipairs({7,8})do cells[#cells+1]={b,a};cells[#cells+1]={a,b}end end
  for _,p in ipairs(cells)do for dy=-1,1 do for dx=-1,1 do dot(1,p[1]+dx,p[2]+dy,'B')end end end
  for _,p in ipairs(cells)do dot(2,p[1],p[2],'W')end
  for _,a in ipairs({4,11})do for _,b in ipairs({7,8})do dot(3,b,a,'C');dot(3,a,b,'C')end end
 end
 for i,im in ipairs(ims)do s.layers[i]:cel(1).image=im end
 s:saveAs(sp)
 local flat=Image(64,64,ColorMode.RGB);flat:drawSprite(s,1);flat:saveAs(ep)
 local logical=Image(16,16,ColorMode.RGB)
 for y=0,15 do for x=0,15 do logical:drawPixel(x,y,flat:getPixel(x*4,y*4))end end
 logical:saveAs(out..'/Previews/'..stem..'_logical16.png')
 s:close()
 print(stem..': single frame, 3 editable layers, 64px export, no animation tags')
end
