-- Add only the developer-dimensioned service marking; never rebuild packs 12/13/42.
local out=assert(app.params.outputDir)
local id='station_front_service_floor'
local function absent(path) local f=io.open(path,'rb');if f then f:close();error('Refusing to overwrite '..path)end end
local source=out..'/Sources/'..id..'.aseprite';local export=out..'/Exports/'..id..'.png'
absent(source);absent(export)
local pc=app.pixelColor
local function col(h)return pc.rgba(tonumber(h:sub(1,2),16),tonumber(h:sub(3,4),16),tonumber(h:sub(5,6),16),255)end
local dark,dim,light=col('171E25'),col('A77539'),col('E3B260')
local function pixel(im,x,y,c)for yy=y*2,y*2+1 do for xx=x*2,x*2+1 do if xx>=0 and xx<96 and yy>=0 and yy<64 then im:drawPixel(xx,yy,c)end end end end
local function rect(im,x,y,w,h,c)for yy=y,y+h-1 do for xx=x,x+w-1 do pixel(im,xx,yy,c)end end end
local s=Sprite(96,64,ColorMode.RGB);s:deleteLayer(s.layers[1])
local function layer(name)local l=s:newLayer();l.name=name;return l,Image(96,64,ColorMode.RGB)end
local function attach(l,im)s:newCel(l,1,im,Point(0,0))end
local l,im=layer('Boundary underpaint - outer extent is usable boundary')
for _,x in ipairs({0,46})do
 rect(im,x,0,2,6,dark);rect(im,x,26,2,6,dark);rect(im,x,15,2,3,dark)
end
rect(im,0,0,8,2,dark);rect(im,40,0,8,2,dark)
rect(im,0,30,6,2,dark);rect(im,42,30,6,2,dark)
attach(l,im)
l,im=layer('Open service-edge paint')
for _,x in ipairs({1,46})do rect(im,x,1,1,4,light);rect(im,x,27,1,4,dim);pixel(im,x,16,dim)end
rect(im,1,1,6,1,light);rect(im,41,1,6,1,light)
rect(im,1,30,4,1,dim);rect(im,43,30,4,1,dim)
attach(l,im)
l,im=layer('North service wrench underpaint')
local glyph={'##...##','.##.##.','..###..','...##..','..##...','.##....','##.....'}
for y,row in ipairs(glyph)do for x=1,#row do if row:sub(x,x)=='#'then
 for dy=-1,1 do for dx=-1,1 do pixel(im,20+x+dx,1+y+dy,dark)end end
end end end
attach(l,im)
l,im=layer('North service wrench paint - no text')
for y,row in ipairs(glyph)do for x=1,#row do if row:sub(x,x)=='#'then pixel(im,20+x,1+y,y<4 and light or dim)end end end
attach(l,im)
s.frames[1].duration=.1 -- One still-frame container, not approved animation timing.
s:saveAs(source)
local flat=Image(96,64,ColorMode.RGB);flat:drawSprite(s,1,Point(0,0));flat:saveAs(export)
local names={};for _,a in ipairs(s.layers)do names[#names+1]=a.name end;s:close()
local f=assert(io.open(out..'/asset_manifest.json','r'));local m=json.decode(f:read('*a'));f:close()
for _,a in ipairs(m.assets)do assert(a.id~=id,'Manifest already contains service marking')end
m.assets[#m.assets+1]={id=id,source='Sources/'..id..'.aseprite',export='Exports/'..id..'.png',width=96,height=64,anchor={48,32},frameCount=1,animation=false,tags={},layers=names,description='Developer-approved 3x2 world-unit front service marking. Open southern edge, quiet arrival center, no docking reticle or text.',constructionGrid=2,edgePolicy='Intentional artwork at canvas extrema: outer extent is usable player-center boundary, not a collider.'}
f=assert(io.open(out..'/asset_manifest.json','w'));f:write(json.encode(m));f:close()
print('Created only station_front_service_floor: 96x64, four editable layers, transparent PNG.')
