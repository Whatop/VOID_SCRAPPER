-- Correct only this task's new crosshair to mirror exactly about hotspot (32,32).
local out=assert(app.params.outputDir);assert(out:match('44_CursorEquipmentUI$'))
local s=assert(app.open(out..'/Sources/07_Crosshair.aseprite'))
local pc=app.pixelColor;local C={B=pc.rgba(7,9,25,255),W=pc.rgba(249,252,252,255),C=pc.rgba(75,164,188,255)}
local ims={Image(64,64,ColorMode.RGB),Image(64,64,ColorMode.RGB),Image(64,64,ColorMode.RGB)}
local function dot(l,x,y,c)for yy=y*4,y*4+3 do for xx=x*4,x*4+3 do ims[l]:drawPixel(xx,yy,C[c])end end end
local cells={};for _,a in ipairs({2,3,4,11,12,13})do for _,b in ipairs({7,8})do cells[#cells+1]={b,a};cells[#cells+1]={a,b}end end
for _,p in ipairs(cells)do for dy=-1,1 do for dx=-1,1 do dot(1,p[1]+dx,p[2]+dy,'B')end end end
for _,p in ipairs(cells)do dot(2,p[1],p[2],'W')end
for _,a in ipairs({4,11})do for _,b in ipairs({7,8})do dot(3,b,a,'C');dot(3,a,b,'C')end end
for i,im in ipairs(ims)do s.layers[i]:cel(1).image=im end
s:saveAs(out..'/Sources/07_Crosshair.aseprite');local flat=Image(64,64,ColorMode.RGB);flat:drawSprite(s,1);flat:saveAs(out..'/Exports/07_Crosshair.png')
local logical=Image(16,16,ColorMode.RGB);for y=0,15 do for x=0,15 do logical:drawPixel(x,y,flat:getPixel(x*4,y*4))end end
logical:saveAs(out..'/Previews/07_Crosshair_logical16.png');s:close()
