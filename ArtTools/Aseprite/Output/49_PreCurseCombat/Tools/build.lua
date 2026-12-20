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
   elseif plan.bounds then
    local b=plan.bounds;local ny=((y+.5)/S-b[2])/math.max(1,b[4]-b[2])
    factor=1.04-.12*ny
   end
   local c={};for k=1,3 do
    local v=layer.color[k]
    if layer.radial then
     local r=layer.radial;local nx=((x+.5)/S-r[1])/r[3];local ny=((y+.5)/S-r[2])/r[4]
     local q=clamp(math.sqrt(nx*nx+ny*ny),0,1);v=layer.innerColor[k]*(1-q)+v*q
    end
    c[k]=clamp(v*factor,0,255)
   end
   local alpha=math.floor(clamp(a,0,1)*255+.5)
   if alpha>0 then im:drawPixel(x,y,rgba(c,alpha))end
  end
 end
 return im
end

local results={}
for _,p in ipairs(specs)do
 local W,H=p.width*p.scale,p.height*p.scale
 local s=Sprite(W,H,ColorMode.RGB)
 for i=2,#p.frames do s:newFrame()end
 local names={};local layers={}
 for _,f in ipairs(p.frames)do for _,l in ipairs(f.layers)do
  if not layers[l.name]then
   local layer=#names==0 and s.layers[1]or s:newLayer();layer.name=l.name;layers[l.name]=layer;names[#names+1]=l.name
  end
 end end
 if #names==0 then error('Empty entire asset '..p.id)end
 for i,f in ipairs(p.frames)do
  s.frames[i].duration=f.aseDurationMs and f.aseDurationMs/1000 or .1
  local painted={}
  for _,name in ipairs(names)do painted[name]=image(W,H)end
  for _,l in ipairs(f.layers)do
   local im=paint({width=p.width,height=p.height,scale=p.scale,kind=f.kind,bounds=f.bounds},l)
   painted[l.name]:drawImage(im,Point(0,0))
  end
  for _,name in ipairs(names)do s:newCel(layers[name],i,painted[name],Point(0,0))end
 end
 if p.tag then local t=s:newTag(1,#s.frames);t.name=p.tag;t.aniDir=AniDir.FORWARD end
 local stem=p.id..'_Smooth';local source=out..'/Sources/'..stem..'.aseprite';s:saveAs(source)
 local sheet=image(W*#s.frames,H);local exports={}
 for i=1,#s.frames do
  local im=image(W,H);im:drawSprite(s,i,Point(0,0));local suffix=#s.frames==1 and ''or string.format('_f%02d',i-1)
  local path=out..'/Exports/'..stem..suffix..'.png';im:saveAs(path);exports[#exports+1]=path
  sheet:drawImage(im,Point((i-1)*W,0))
 end
 if #s.frames>1 then sheet:saveAs(out..'/Exports/'..stem..'_sheet.png')end
 s:close();local reopened=assert(app.open(source));local counts={};local durs={}
 for i,path in ipairs(exports)do
  local png=Image{fromFile=path};local proof=image(W,H);proof:drawSprite(reopened,i,Point(0,0));local mismatch=0
  for q in png:pixels()do if q()~=proof:getPixel(q.x,q.y)then mismatch=mismatch+1 end end
  assert(mismatch==0,'Export mismatch '..stem);counts[i]=mismatch;durs[i]=reopened.frames[i].duration
  if p.frames[i].aseDurationMs then assert(math.abs(durs[i]-p.frames[i].aseDurationMs/1000)<.000001)end
 end
 results[#results+1]={id=p.id,width=W,height=H,frames=#reopened.frames,layers=names,tag=p.tag or 'none',sourceExportPixelMismatches=counts,reopenedDurations=durs}
 reopened:close()
end
local f=assert(io.open(out..'/Evidence/source-export-validation.json','w'));f:write(json.encode(results));f:close()

