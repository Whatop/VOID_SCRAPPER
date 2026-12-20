-- New, dedicated equipment art only. Existing artwork and Unity assets are read-only.
-- Geometry is authored at 32x32 and expanded to the established 2px construction grid.
local out=assert(app.params.outputDir)
local specPath=assert(app.params.specPath)
local f=assert(io.open(specPath,'r'));local spec=json.decode(f:read('*a'));f:close()
local pc=app.pixelColor
local C={}
for k,h in pairs(spec.palette) do C[k]=pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255) end
local function img(w,h)return Image(w or 32,h or 32,ColorMode.RGB)end
local function put(im,x,y,c)if x>=0 and y>=0 and x<im.width and y<im.height then im:drawPixel(x,y,c)end end
local function rect(im,x,y,w,h,c)for yy=y,y+h-1 do for xx=x,x+w-1 do put(im,xx,yy,c)end end end
local function line(im,x0,y0,x1,y1,c)
 local dx,dy=math.abs(x1-x0),-math.abs(y1-y0);local sx=x0<x1 and 1 or -1;local sy=y0<y1 and 1 or -1;local e=dx+dy
 while true do put(im,x0,y0,c);if x0==x1 and y0==y1 then break end;local e2=2*e;if e2>=dy then e=e+dy;x0=x0+sx end;if e2<=dx then e=e+dx;y0=y0+sy end end
end
local function poly(im,p,c)
 for y=0,31 do
  local xs={};for i=1,#p do local a=p[i];local b=p[i%#p+1];if(a[2]<=y and b[2]>y)or(b[2]<=y and a[2]>y)then xs[#xs+1]=a[1]+(y-a[2])*(b[1]-a[1])/(b[2]-a[2])end end
  table.sort(xs);for i=1,#xs-1,2 do for x=math.ceil(xs[i]),math.floor(xs[i+1]) do put(im,x,y,c)end end
 end
 for i=1,#p do local a,b=p[i],p[i%#p+1];line(im,a[1],a[2],b[1],b[2],c)end
end
local function oct(im,x,y,w,h,c)
 local n=math.max(1,math.min(3,math.floor(math.min(w,h)/4)))
 poly(im,{{x+n,y},{x+w-1-n,y},{x+w-1,y+n},{x+w-1,y+h-1-n},{x+w-1-n,y+h-1},{x+n,y+h-1},{x,y+h-1-n},{x,y+n}},c)
end
local function ring(im,x,y,w,h,col,inside)
 oct(im,x,y,w,h,C.outline);oct(im,x+1,y+1,w-2,h-2,col);oct(im,x+3,y+3,w-6,h-6,inside or C.dark)
 line(im,x+3,y+1,x+w-4,y+1,C.shine);line(im,x+1,y+3,x+1,y+h-4,C.light)
end
local function panel(im,x,y,w,h)
 oct(im,x,y,w,h,C.outline);oct(im,x+1,y+1,w-2,h-2,C.shadow)
 if w>5 and h>5 then oct(im,x+2,y+1,w-4,h-3,C.steel);line(im,x+3,y+1,x+w-4,y+1,C.shine);line(im,x+1,y+3,x+1,y+h-4,C.light)end
end
local function bolt(im,x,y)rect(im,x,y,2,2,C.outline);put(im,x,y,C.shine)end
local function band(im,x,y,w,h,a)rect(im,x,y,w,h,C.outline);rect(im,x+1,y+1,math.max(1,w-2),math.max(1,h-2),a)end
local function slug(im,x,y,a)
 poly(im,{{x+2,y},{x+4,y+2},{x+4,y+9},{x,y+9},{x,y+2}},C.outline)
 rect(im,x+1,y+3,3,6,a);line(im,x+1,y+2,x+2,y+1,C.shine);rect(im,x+1,y+7,3,2,C.steel)
end
local function expand(im)
 local dst=img(64,64);for p in im:pixels()do if pc.rgbaA(p())>0 then rect(dst,p.x*2,p.y*2,2,2,p())end end;return dst
end
local names={'Hardware and Shadow','Metal Housing','Functional Mechanism','Energy and Role Accent','Edge Highlights'}
local function build(recipe)
 local ls={img(),img(),img(),img(),img()};local b,m,r,e,h=table.unpack(ls)
 local a=C[recipe.accent];local bright=C[recipe.accent..'Light'];local id=recipe.id
 if id=='shared_lightweight_frame' then
  poly(b,{{15,4},{27,23},{24,28},{7,28},{4,23}},C.outline)
  poly(m,{{15,6},{24,23},{22,24},{15,13},{9,24},{6,23}},C.steel)
  poly(m,{{7,25},{24,25},{22,28},{9,28}},C.shadow)
  line(h,15,7,7,22,C.shine);line(h,17,10,24,23,C.light)
  rect(r,13,15,5,5,C.dark);band(e,14,16,3,3,a);rect(e,9,25,4,2,a);bolt(h,15,8)
 elseif id=='shared_standard_frame' then
  panel(b,6,5,20,23);rect(b,10,9,12,14,0)
  panel(m,7,6,5,20);panel(m,20,6,5,20);panel(m,11,13,10,6)
  line(h,12,6,19,6,C.shine);line(r,11,25,20,25,C.light);band(e,13,14,6,4,a)
  bolt(h,8,7);bolt(h,22,23)
 elseif id=='shared_heavy_frame' then
  panel(b,4,5,24,23);panel(m,5,6,9,20);panel(m,19,6,8,20);panel(m,12,10,9,18)
  rect(r,12,4,8,6,C.dark);rect(r,13,5,6,3,C.steel);band(e,13,14,7,5,a)
  for y=20,24,2 do line(r,8,y,11,y,C.dark);line(r,22,y,24,y,C.dark)end
  bolt(h,7,9);bolt(h,23,9);line(h,14,25,18,25,C.light)
 elseif id=='shared_periodic_reflector' then
  ring(b,5,5,21,23,C.steel);rect(b,20,9,9,15,0)
  poly(m,{{8,9},{14,6},{19,9},{18,20},{13,25},{8,21}},C.shadow)
  line(h,9,10,14,8,C.shine);line(h,9,11,9,20,C.light)
  line(e,18,10,23,14,bright);line(e,23,14,18,19,bright);line(e,18,19,27,19,a)
  poly(e,{{25,17},{28,19},{25,21}},a);band(r,10,14,6,7,a)
 elseif id=='special_sector_stabilization' then
  panel(b,7,6,19,21);panel(m,9,9,10,17);panel(m,19,7,6,16)
  band(e,11,12,6,8,a);rect(e,13,13,2,6,bright);rect(e,12,15,4,2,bright)
  line(r,4,13,4,6,C.light);line(r,4,6,15,6,C.light);poly(r,{{13,3},{17,6},{13,9}},a)
  bolt(h,20,10);line(h,11,23,16,23,C.shine)
 elseif id=='special_matter_compression' then
  panel(b,9,9,14,15);panel(m,11,11,10,11);band(e,13,13,6,6,a);rect(e,14,14,3,2,bright)
  for _,p in ipairs({{4,6},{23,6},{4,23},{23,23}})do panel(m,p[1],p[2],5,5)end
  line(r,8,10,11,13,C.light);line(r,23,10,20,13,C.light);line(r,8,23,11,20,C.light);line(r,23,23,20,20,C.light)
  line(h,12,21,19,21,C.shine)
 elseif id=='special_phase_navigation' then
  panel(b,10,21,13,7);ring(m,6,5,22,20,C.steel);oct(r,10,9,14,12,C.dark)
  line(e,16,10,16,20,a);line(e,11,15,22,15,a);poly(e,{{16,10},{20,18},{16,16},{12,18}},bright)
  rect(h,10,6,7,1,C.white);bolt(h,11,24);bolt(h,20,24)
 elseif id=='mg_traverse_servo' then
  panel(b,3,19,26,7);panel(m,10,7,13,17);ring(r,11,8,11,12,C.light)
  band(e,14,11,5,5,a);rect(e,5,21,5,2,a);rect(e,23,21,4,2,a)
  panel(m,7,6,5,6);bolt(h,5,23);bolt(h,25,23);line(h,12,20,19,20,C.shine)
 elseif id=='mg_heat_exchanger' then
  panel(b,6,5,20,23);rect(m,8,7,16,18,C.dark)
  for x=9,22,4 do panel(r,x,7,3,17)end
  rect(e,5,8,2,14,a);rect(e,7,22,17,2,a);rect(e,24,11,2,13,a)
  band(e,10,4,10,4,bright);bolt(h,8,25);bolt(h,22,25)
 elseif id=='mg_line_penetrator' then
  panel(b,11,6,10,23);panel(m,7,11,18,6);panel(m,7,21,18,6)
  rect(r,13,6,6,22,C.dark);slug(e,14,3,a);rect(e,15,15,2,5,bright);rect(e,15,23,2,4,a)
  bolt(h,9,13);bolt(h,22,23)
 elseif id=='mg_target_distributor' then
  panel(b,11,12,11,12)
  for _,p in ipairs({{4,5},{23,5},{14,25}})do panel(m,p[1]-1,p[2]-1,7,6)end
  line(r,8,8,15,17,C.light);line(r,25,8,18,17,C.light);line(r,17,21,17,26,C.light)
  ring(m,10,11,13,13,C.steel);oct(e,14,15,5,5,a)
  rect(e,5,6,3,2,bright);rect(e,24,6,3,2,a);rect(e,15,26,3,2,a)
 elseif id=='mg_terminal_guidance' then
  ring(b,5,6,23,22,C.steel);rect(b,3,18,9,12,0)
  panel(m,12,13,9,14);slug(r,14,5,a);rect(e,15,19,2,6,bright)
  line(e,9,10,9,15,a);line(e,9,10,16,10,a);poly(e,{{14,8},{18,10},{14,12}},bright)
  panel(m,5,22,6,6);bolt(h,23,9)
 elseif id=='mg_dash_missile_salvo' then
  panel(b,5,19,23,9);panel(m,7,17,18,8)
  slug(r,6,9,a);slug(r,14,3,a);slug(r,22,9,a)
  for _,p in ipairs({{7,19},{15,13},{23,19}})do rect(e,p[1],p[2],2,4,bright)end
  line(h,9,25,22,25,C.light);bolt(h,8,22);bolt(h,24,22)
 elseif id=='mg_twin_feed' then
  panel(b,4,6,24,22);panel(m,5,7,9,19);panel(m,18,7,9,19)
  for y=9,21,4 do band(r,6,y,6,3,a);band(r,20,y+1,6,3,a)end
  panel(m,12,13,9,8);rect(e,14,15,4,4,bright);line(h,7,7,11,7,C.white);line(h,21,7,24,7,C.white)
 elseif id=='sg_close_quarters_overpressure' then
  panel(b,8,13,16,15);panel(m,11,19,10,9);ring(m,5,9,23,13,C.steel)
  oct(r,10,12,14,7,C.dark);band(e,12,12,10,5,a)
  line(e,8,7,24,7,a);line(e,11,4,21,4,bright);bolt(h,13,24)
 elseif id=='sg_cycle_actuator' then
  ring(b,4,9,19,19,C.steel);oct(e,10,15,7,7,a)
  panel(m,17,6,10,14);rect(r,20,4,4,9,C.light);band(e,18,12,8,4,a)
  line(r,12,18,21,10,C.outline);line(h,12,17,21,9,C.shine);bolt(h,11,17)
 elseif id=='sg_pellet_penetrator' then
  panel(b,4,16,24,12);panel(m,5,19,22,5)
  for _,p in ipairs({{5,7},{14,4},{23,7}})do slug(r,p[1],p[2],a)end
  rect(e,6,24,2,3,bright);rect(e,15,24,2,5,bright);rect(e,24,24,2,3,bright)
  bolt(h,10,20);bolt(h,20,20)
 elseif id=='sg_impact_ejector' then
  panel(b,6,18,20,10);panel(m,10,14,12,12);rect(r,14,5,4,12,C.light)
  panel(m,7,6,18,6);band(e,11,18,10,4,a);line(e,9,3,23,3,bright)
  for y=16,23,3 do line(h,12,y,19,y,C.shine)end;bolt(h,8,23)
 elseif id=='sg_breach_compensator' then
  panel(b,5,6,23,21);panel(m,5,7,8,18);panel(m,22,10,6,15)
  rect(r,12,11,11,12,C.dark)
  for x=13,20,3 do line(r,x,12,x+1,21,C.light)end
  band(e,6,11,6,8,a);line(h,7,9,10,9,C.shine);rect(e,15,24,7,2,a)
 elseif id=='sg_slug_coupler' then
  panel(b,8,15,18,13);panel(m,10,18,13,9)
  slug(r,5,5,a);slug(r,22,5,a)
  poly(m,{{8,14},{13,14},{16,18},{21,14},{25,14},{18,23},{14,23}},C.light)
  rect(r,14,22,5,7,C.outline);rect(e,15,22,3,6,bright)
  line(h,10,15,15,20,C.shine)
 elseif id=='sg_breach_sequencer' then
  panel(b,6,6,20,23);panel(m,8,8,9,11);panel(m,17,16,8,11)
  band(e,10,10,5,6,bright);band(e,18,18,5,6,a)
  line(r,16,10,23,10,C.light);line(r,23,10,23,15,C.light)
  line(r,8,23,15,23,C.light);line(r,15,23,15,19,C.light);bolt(h,9,26)
 elseif id=='sn_ballistic_alignment' then
  panel(b,10,3,13,26);rect(m,12,5,9,23,C.shadow)
  rect(r,15,5,3,21,C.light);panel(m,7,8,20,5);panel(m,7,21,20,5)
  rect(e,15,4,3,24,a);rect(e,16,5,1,21,bright);bolt(h,9,9);bolt(h,24,22)
 elseif id=='sn_mobile_charge_coupler' then
  poly(b,{{5,22},{18,4},{27,10},{15,28}},C.outline)
  poly(m,{{7,22},{18,6},{25,11},{14,26}},C.steel)
  line(h,9,20,19,7,C.shine);line(r,11,24,23,10,C.dark)
  for k=0,3 do line(e,10+k*3,19-k*4,14+k*3,22-k*4,a)end
  panel(m,4,22,8,6);panel(m,21,20,7,6);line(r,18,20,24,22,C.light)
 elseif id=='sn_charge_aperture' then
  panel(b,9,22,15,6);ring(m,4,4,25,23,C.steel)
  oct(r,9,9,15,13,C.dark);oct(e,11,10,11,11,a);oct(e,13,12,7,7,bright)
  for _,p in ipairs({{7,9},{22,7},{24,20},{8,23}})do bolt(h,p[1],p[2])end
  line(r,8,10,11,13,C.shadow);line(r,21,9,18,12,C.shadow);line(r,22,21,19,18,C.shadow)
 elseif id=='sn_anchor_optics' then
  poly(b,{{14,18},{19,18},{27,28},{22,28},{17,23},{10,28},{5,28}},C.outline)
  line(m,15,20,8,26,C.light);line(m,19,20,24,26,C.light)
  panel(m,9,8,17,13);ring(r,5,7,13,14,C.steel)
  oct(e,9,11,5,6,a);rect(e,10,12,2,2,bright);rect(r,19,6,5,3,C.light)
  line(h,18,10,23,10,C.shine)
 elseif id=='sn_semi_auto_laser' then
  panel(b,6,13,22,13);panel(m,9,11,17,12);ring(r,4,12,11,13,C.light)
  oct(e,8,16,4,5,bright);panel(m,20,8,7,9)
  band(e,9,5,5,4,a);band(e,17,5,5,4,bright);rect(e,18,15,6,2,a)
  line(h,16,12,22,12,C.shine);bolt(h,21,21)
 elseif id=='sn_dash_echo_shot' then
  panel(b,4,5,11,17);panel(m,5,6,9,14);oct(r,6,8,7,8,C.dark);oct(e,8,10,3,4,a)
  panel(b,17,12,11,17);panel(m,18,13,9,14);oct(r,19,15,7,8,C.dark);oct(e,21,17,3,4,bright)
  line(e,7,25,12,25,a);line(e,12,25,12,23,a);line(e,14,24,16,24,a)
  bolt(h,7,18);bolt(h,20,25)
 elseif id=='sn_reserve_capacitor' then
  panel(b,8,5,17,24);panel(m,9,7,15,19);rect(r,12,9,9,14,C.dark)
  rect(e,13,16,7,6,a);rect(e,13,16,7,2,bright)
  rect(r,12,10,7,2,C.shadow);rect(r,12,13,7,2,C.shadow)
  rect(m,12,3,8,4,C.light);line(h,11,7,21,7,C.shine);bolt(h,11,25);bolt(h,21,25)
 else error('Missing approved concept: '..id) end
 -- Small hardware highlights are separate and never include UI ownership markers.
 local sprite=Sprite(64,64,ColorMode.RGB)
 for i,name in ipairs(names)do local l=i==1 and sprite.layers[1]or sprite:newLayer();l.name=name;sprite:newCel(l,1,expand(ls[i]),Point(0,0))end
 local pal=Palette();local keys={};for k in pairs(C)do keys[#keys+1]=k end;table.sort(keys)
 pal:resize(#keys+1);pal:setColor(0,Color{r=0,g=0,b=0,a=0})
 for i,k in ipairs(keys)do local col=C[k];pal:setColor(i,Color{r=pc.rgbaR(col),g=pc.rgbaG(col),b=pc.rgbaB(col),a=255})end;sprite:setPalette(pal)
 sprite.frames[1].duration=.1;local tag=sprite:newTag(1,1);tag.name='Icon'
 sprite:saveAs(out..'/Sources/'..recipe.stem..'.aseprite')
 local flat=img(64,64);flat:drawSprite(sprite,1,Point(0,0));flat:saveAs(out..'/Exports/'..recipe.stem..'.png');sprite:close()
end
for _,r in ipairs(spec.icons)do build(r)end
print('GENERATED '..#spec.icons..' layered equipment sources and exports')
