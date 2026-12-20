-- Native Aseprite production: generated material painting is registered to measured
-- attachment coordinates. Pixel bodies are independent, authored cluster plans.
local out=assert(app.params.out); local pc=app.pixelColor
local function readjson(p)local f=assert(io.open(p));local s=f:read('*a');f:close();return json.decode(s)end
local function rgba(r,g,b,a)return pc.rgba(math.floor(r+.5),math.floor(g+.5),math.floor(b+.5),math.floor(a or 255))end
local function blank(n)return Image(n,n,ColorMode.RGB)end
local function lerpmap(x,pts)
 for i=1,#pts-1 do local a,b=pts[i],pts[i+1];if x<=b[1] then return a[2]+(b[2]-a[2])*(x-a[1])/(b[1]-a[1])end end
 local a,b=pts[#pts-1],pts[#pts];return a[2]+(b[2]-a[2])*(x-a[1])/(b[1]-a[1])
end
local function lerp(a,b,t)return a+(b-a)*t end
local specs={
 {id='MachineGun',file='MachineGun_Generated.png',ys={{0,-35},{2.12,58},{7.63,264},{14,505},{21,850},{27.82,1136},{28.2,1150},{32,1300}},top={{0,0},{6.85,356},{16,627},{25.23,897},{32,1254}},bottom={{0,0},{9.728,400},{16,627},{21.914,847},{32,1254}}},
 {id='Shotgun',file='Shotgun_Generated.png',ys={{0,-40},{2.125,51},{12,434},{20,840},{27.82,1175},{28.15,1188},{32,1350}},top={{0,0},{16,626},{32,1254}},bottom={{0,0},{9.728,389},{16,626},{21.914,853},{32,1254}}},
 {id='Sniper',file='Sniper_Generated.png',ys={{0,-70},{2.125,36},{10,460},{17,775},{23,1160},{27.82,1462},{28.1,1474},{32,1680}},top={{0,-80},{13,400},{16,512},{19,627},{32,1104}},bottom={{0,0},{9.728,400},{16,512},{21.914,627},{32,1024}}},
 {id='EnemyBasic',file='EnemyBasic_Generated.png',ys={{0,-30},{1.6,43},{12,430},{22,850},{27.52,1098},{31.168,1203},{31.4,1212},{32,1240}},top={{0,0},{16,625},{32,1254}},bottom={{0,0},{13.728,465},{16,625},{18.528,783},{32,1254}}}
}
local function sample(im,x,y)
 local ix,iy=math.floor(x),math.floor(y);local fx,fy=x-ix,y-iy;local rr,gg,bb,aa=0,0,0,0
 for dy=0,1 do for dx=0,1 do
  local xx,yy=ix+dx,iy+dy
  if xx>=0 and yy>=0 and xx<im.width and yy<im.height then
   local p=im:getPixel(xx,yy);local a=pc.rgbaA(p);if a<16 then a=0 end
   local wt=(dx==0 and 1-fx or fx)*(dy==0 and 1-fy or fy)*a/255
   rr=rr+pc.rgbaR(p)*wt;gg=gg+pc.rgbaG(p)*wt;bb=bb+pc.rgbaB(p)*wt;aa=aa+wt
  end
 end end
 if aa<.035 then return 0 end
 return rgba(rr/aa,gg/aa,bb/aa,math.min(255,aa*255+.5))
end
local function finish(s,stem)
 s.frames[1].duration=.1 -- Static document storage only; no animation schedule or tags.
 local source=out..'/Sources/'..stem..'.aseprite';local export=out..'/Exports/'..stem..'.png'
 s:saveAs(source);local im=blank(s.width);im:drawSprite(s,1,Point(0,0));im:saveAs(export);s:close()
 local check=assert(app.open(source));local ri=blank(check.width);ri:drawSprite(check,1,Point(0,0));local mismatch=0
 for p in im:pixels()do if p()~=ri:getPixel(p.x,p.y)then mismatch=mismatch+1 end end
 assert(mismatch==0,stem..' roundtrip mismatch');local layers={};for _,l in ipairs(check.layers)do layers[#layers+1]=l.name end
 check:close();return {id=stem,width=im.width,height=im.height,layers=layers,frames=1,tags=0,reopenExportMismatch=mismatch}
end
local results={}
for _,p in ipairs(specs)do
 local src=Image{fromFile=out..'/References/'..p.file};local s=Sprite(512,512,ColorMode.RGB)
 local names={'Mechanics and recesses','Armor material','Faction paint','Cockpit glass'};local ims={};local ls={}
 for i,n in ipairs(names)do ls[i]=i==1 and s.layers[1]or s:newLayer();ls[i].name=n;ims[i]=blank(512)end
 for y=0,511 do for x=0,511 do
  local u,v=(x+.5)/16,(y+.5)/16;local t=math.max(0,math.min(1,(v-16)/8));t=t*t*(3-2*t)
  local sx=lerp(lerpmap(u,p.top),lerpmap(u,p.bottom),t);local sy=lerpmap(v,p.ys);local c=sample(src,sx,sy)
  if c~=0 then
   local r,g,b=pc.rgbaR(c),pc.rgbaG(c),pc.rgbaB(c);local l=math.max(r,g,b);local target=1
   if (p.id=='EnemyBasic'and g>r*1.14 and g>b*1.10)or(p.id~='EnemyBasic'and g>r*1.16 and b>r*1.20)then target=4
   elseif r>g*1.28 and r>b*1.35 then target=3
   elseif l>128 and math.max(r,g,b)-math.min(r,g,b)<50 then target=2 end
   ims[target]:drawPixel(x,y,c)
  end
 end end
 for i,l in ipairs(ls)do s:newCel(l,1,ims[i],Point(0,0))end
 results[#results+1]=finish(s,p.id..'_Smooth')
end
-- Independent pixel construction. All coordinates are deliberate 32px-grid clusters.
local plans=readjson(out..'/Sources/pixel-construction.json')
local function inside(x,y,pts)
 local c=false;local j=#pts
 for i=1,#pts do local a,b=pts[i],pts[j];if (a[2]>y)~=(b[2]>y)and x<(b[1]-a[1])*(y-a[2])/(b[2]-a[2])+a[1]then c=not c end;j=i end
 return c
end
for _,p in ipairs(plans)do
 local s=Sprite(32,32,ColorMode.RGB)
 for i,layer in ipairs(p.layers)do
  local l=i==1 and s.layers[1]or s:newLayer();l.name=layer.name;local im=blank(32)
  for _,shape in ipairs(layer.shapes)do
   local col=p.palette[shape.color];local c=rgba(col[1],col[2],col[3],255)
   for y=0,31 do for x=0,31 do if inside(x+.5,y+.5,shape.points)then im:drawPixel(x,y,c)end end end
  end
  s:newCel(l,1,im,Point(0,0))
 end
 results[#results+1]=finish(s,p.id..'_Pixel')
end
-- Four existing rigidbody slots: exact disjoint quarter masks, no new destruction system.
local quadrants={{'UpperLeft',0,0},{'UpperRight',1,0},{'LowerLeft',0,1},{'LowerRight',1,1}}
for _,id in ipairs({'MachineGun','Shotgun','Sniper'})do for _,style in ipairs({'Smooth','Pixel'})do
 local body=assert(app.open(out..'/Sources/'..id..'_'..style..'.aseprite'));local N=body.width
 for _,q in ipairs(quadrants)do
  local s=Sprite(N,N,ColorMode.RGB)
  for i,ol in ipairs(body.layers)do
   local l=i==1 and s.layers[1]or s:newLayer();l.name=ol.name;local im=blank(N);local cel=ol:cel(1)
   if cel then for y=q[3]*N/2,(q[3]+1)*N/2-1 do for x=q[2]*N/2,(q[2]+1)*N/2-1 do
    local cx,cy=x-cel.position.x,y-cel.position.y
    if cx>=0 and cy>=0 and cx<cel.image.width and cy<cel.image.height then im:drawPixel(x,y,cel.image:getPixel(cx,cy))end
   end end end
   s:newCel(l,1,im,Point(0,0))
  end
  results[#results+1]=finish(s,id..'_'..style..'_Death_'..q[1])
 end;body:close()
end end
local f=assert(io.open(out..'/Evidence/source-export-check.json','w'));f:write(json.encode(results));f:close()
local f=assert(io.open(out..'/Sources/registration.json','w'));f:write(json.encode(specs));f:close()
print('32 layered masters reopened; all export pixels agree.')
