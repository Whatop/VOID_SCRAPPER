-- Additive native Aseprite authoring. Original bitmaps are construction references only.
-- Curve scan conversion + continuous material gradients; no bitmap blur/upscale.
local out=assert(app.params.out)
local pc=app.pixelColor
local function load(path)local f=assert(io.open(path,'r'));local t=f:read('*a');f:close();return json.decode(t)end
local specs=load(out..'/Sources/construction.json')
local function rgba(c,a)return pc.rgba(math.floor(c[1]+.5),math.floor(c[2]+.5),math.floor(c[3]+.5),a or 255)end
local function clamp(x,a,b)return math.max(a,math.min(b,x))end
local function image(w,h)return Image(w,h,ColorMode.RGB)end
local function paint(plan,layer)
 local S,W,H=plan.scale,plan.width*plan.scale,plan.height*plan.scale
 local im=image(W,H);local edges={};local lo,hi=H,0
 for _,loop in ipairs(layer.loops)do
  for i,a in ipairs(loop)do
   local b=loop[i%#loop+1];local x1,y1,x2,y2=a[1]*S,a[2]*S,b[1]*S,b[2]*S
   if y1~=y2 then
    edges[#edges+1]={x1,y1,x2,y2};lo=math.min(lo,y1,y2);hi=math.max(hi,y1,y2)
   end
  end
 end
 for y=math.max(0,math.floor(lo)),math.min(H-1,math.ceil(hi))do
  local coverage={}
  for sample=1,4 do
   local yy=y+(sample-.5)/4;local xs={}
   for _,e in ipairs(edges)do
    if(yy>=e[2]and yy<e[4])or(yy>=e[4]and yy<e[2])then xs[#xs+1]=e[1]+(yy-e[2])*(e[3]-e[1])/(e[4]-e[2])end
   end
   table.sort(xs)
   for k=1,#xs-1,2 do
    local left,right=xs[k],xs[k+1]
    for x=math.max(0,math.floor(left)),math.min(W-1,math.floor(right))do
     local a=math.max(0,math.min(x+1,right)-math.max(x,left))/4
     coverage[x]=(coverage[x]or 0)+a
    end
   end
  end
  for x,a in pairs(coverage)do
   local factor=1
   if plan.kind=='meteor'then
    local u,v=(x+.5)/S,(y+.5)/S
    -- Directional stone modeling within each curve-defined physical plane.
    local b=plan.bounds;local nx=(u-(b[1]+b[3])*.5)/((b[3]-b[1])*.5);local ny=(v-(b[2]+b[4])*.5)/((b[4]-b[2])*.5)
    factor=.99-.055*nx-.045*ny+.025*math.cos(u*.39+math.sin(v*.23))+.012*math.sin(u*.7-v*.61)
   end
   local c={};for k=1,3 do c[k]=clamp(layer.color[k]*factor,0,255)end
   im:drawPixel(x,y,rgba(c,math.floor(clamp(a,0,1)*255+.5)))
  end
 end
 return im
end
local function closeSeam(im)
 for k=0,im.height-1 do im:drawPixel(im.width-1,k,im:getPixel(0,k))end
 for k=0,im.width-1 do im:drawPixel(k,im.height-1,im:getPixel(k,0))end
end
local results={}
local function save(id,W,H,layers,seam)
 local s=Sprite(W,H,ColorMode.RGB);local names={}
 for i,l in ipairs(layers)do
  if seam then closeSeam(l.im)end
  local layer=i==1 and s.layers[1]or s:newLayer();layer.name=l.name
  s:newCel(layer,1,l.im,Point(0,0));names[#names+1]=l.name
 end
 -- One static pose. No animation tags or timing claims.
 s:saveAs(out..'/Sources/'..id..'.aseprite')
 local flat=image(W,H);flat:drawSprite(s,1,Point(0,0));flat:saveAs(out..'/Exports/'..id..'.png');s:close()
 local reopened=assert(app.open(out..'/Sources/'..id..'.aseprite'));local proof=image(W,H);proof:drawSprite(reopened,1,Point(0,0))
 local png=Image{fromFile=out..'/Exports/'..id..'.png'};local mismatch=0
 for p in png:pixels()do if p()~=proof:getPixel(p.x,p.y)then mismatch=mismatch+1 end end
 assert(mismatch==0,'Source/export mismatch '..id)
 local seamMismatch=0
 if seam then
  for _,l in ipairs(layers)do
   for k=0,H-1 do if l.im:getPixel(0,k)~=l.im:getPixel(W-1,k)then seamMismatch=seamMismatch+1 end end
   for k=0,W-1 do if l.im:getPixel(k,0)~=l.im:getPixel(k,H-1)then seamMismatch=seamMismatch+1 end end
  end
 end
 assert(seamMismatch==0);assert(#reopened.frames==1 and #reopened.tags==0)
 results[#results+1]={id=id,width=W,height=H,layers=names,frames=1,tags=0,sourceExportMismatch=mismatch,independentLayerSeamMismatch=seam and seamMismatch or nil}
 reopened:close()
end
for _,plan in ipairs(specs)do
 local layers={};local byName={}
 for _,l in ipairs(plan.layers)do
  local painted=paint(plan,l)
  if not byName[l.name]then local row={name=l.name,im=image(painted.width,painted.height)};layers[#layers+1]=row;byName[l.name]=row end
  byName[l.name].im:drawImage(painted,Point(0,0))
 end
 save(plan.id..(plan.kind=='meteor'and'_Smooth'or''),plan.width*plan.scale,plan.height*plan.scale,layers,plan.kind=='tile')
end

-- Re-evaluate the approved toroidal field continuously, using its original seed.
local N=512;local state=61247
local function random()state=(state*16807)%2147483647;return(state-1)/2147483646 end
local function grid(nx,ny)local g={nx=nx,ny=ny};for y=0,ny-1 do for x=0,nx-1 do g[y*nx+x]=random()end end;return g end
local function noise(g,u,v)
 local x,y=(u%1)*g.nx,(v%1)*g.ny;local ix,iy=math.floor(x),math.floor(y);local fx,fy=x-ix,y-iy
 fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
 local function value(a,b)return g[(b%g.ny)*g.nx+(a%g.nx)]end
 return(value(ix,iy)*(1-fx)+value(ix+1,iy)*fx)*(1-fy)+(value(ix,iy+1)*(1-fx)+value(ix+1,iy+1)*fx)*fy
end
local broad,folds,small=grid(4,3),grid(9,7),grid(17,13)
local function smooth(a,b,x)local t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)end
local far={{name='Void Base',im=image(N,N)},{name='Nebula - Broad Clouds',im=image(N,N)},{name='Nebula - Faint Crests',im=image(N,N)},{name='Sparse Distant Stars',im=image(N,N)}}
far[1].im:clear(pc.rgba(5,8,14,255))
for y=0,N-1 do for x=0,N-1 do
 local u,v=x/(N-1),y/(N-1);local wu=u+.105*math.sin(2*math.pi*v)+.038*math.cos(4*math.pi*v);local wv=v+.068*math.sin(2*math.pi*u)
 local f=.68*noise(broad,wu,wv)+.23*noise(folds,wu,wv)+.09*noise(small,wu,wv)
 far[2].im:drawPixel(x,y,pc.rgba(11,18,31,math.floor(255*smooth(.48,.78,f)+.5)))
 far[3].im:drawPixel(x,y,pc.rgba(16,25,41,math.floor(220*smooth(.72,.88,f)+.5)))
end end
-- Same 58 seeded star groups and centers. Smooth subpixel light discs, no added halos.
local stars={}
while #stars<58 do
 local x,y=math.floor(random()*511),math.floor(random()*511);local ok=true
 for _,s in ipairs(stars)do local dx,dy=math.abs(x-s.x),math.abs(y-s.y);dx=math.min(dx,N-dx);dy=math.min(dy,N-dy);if dx*dx+dy*dy<24*24 then ok=false;break end end
 if ok then
  local i=#stars+1;local c=i<=4 and{66,86,109}or i<=18 and{48,67,90}or{32,48,69}
  far[4].im:drawPixel(x,y,rgba(c,215))
  if i%9==0 then far[4].im:drawPixel((x+1)%511,y,pc.rgba(32,48,69,130))end
  stars[#stars+1]={x=x,y=y}
 end
end
save('BG_FarSpace_Smooth',N,N,far,true)

local star=image(32,32)
for y=0,31 do for x=0,31 do
 local d=math.sqrt(((x-15.5)/16)^2+((y-15.5)/16)^2)
 local a=(1-smooth(.65,1,d))*255
 star:drawPixel(x,y,pc.rgba(255,255,255,math.floor(a+.5)))
end end
save('UI_MenuStar_Smooth',32,32,{{name='White star disc - instance tint remains UI-owned',im=star}},false)
local f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(results));f:close()
