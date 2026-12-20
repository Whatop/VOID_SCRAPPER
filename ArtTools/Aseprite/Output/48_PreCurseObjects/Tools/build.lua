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
   if plan.kind=='object'then
    local u,v=(x+.5)/S,(y+.5)/S
    -- Directional stone modeling within each curve-defined physical plane.
    local b=plan.bounds;local nx=(u-(b[1]+b[3])*.5)/((b[3]-b[1])*.5);local ny=(v-(b[2]+b[4])*.5)/((b[4]-b[2])*.5)
    factor=1.015-.075*nx-.065*ny+.024*math.cos((nx+ny)*3.4)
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
 save(plan.id..'_Smooth',plan.width*plan.scale,plan.height*plan.scale,layers,plan.kind=='tile')
end

local f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(results));f:close()
