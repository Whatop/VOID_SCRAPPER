local out,root=app.params.out,app.params.root
local paths={
'03_RaiderEnemy/raider_basic.aseprite',
'38_PlayerProjectiles/Shot_Player_MachineGun.aseprite',
'38_PlayerProjectiles/Shot_Player_Shotgun.aseprite',
'38_PlayerProjectiles/Shot_Player_Sniper.aseprite',
'38_PlayerProjectiles/VFX_Player_ShotImpact.aseprite',
'38_PlayerProjectiles/VFX_Player_CompactMuzzle.aseprite',
'15_GameplayVFX/VFX_Player_Dash.aseprite',
'15_GameplayVFX/VFX_Hit_Generic.aseprite',
'18_RaiderBossVFX/VFX_Raider_HeavyMuzzle.aseprite',
'48_PreCurseObjects/Sources/Craft_MachineGun_Smooth.aseprite',
'48_PreCurseObjects/Sources/Craft_Shotgun_Smooth.aseprite',
'48_PreCurseObjects/Sources/Craft_Sniper_Smooth.aseprite'}
local result={}
for _,path in ipairs(paths)do
 local full=root..'/ArtTools/Aseprite/Output/'..path
 if app.fs.isFile(full)then
 local s=assert(app.open(full));local r={path=path,width=s.width,height=s.height,layers={},frames={},tags={}}
 for _,l in ipairs(s.layers)do r.layers[#r.layers+1]=l.name end
 for i,f in ipairs(s.frames)do r.frames[i]=f.duration end
 for _,t in ipairs(s.tags)do r.tags[#r.tags+1]={name=t.name,from=t.fromFrame.frameNumber,to=t.toFrame.frameNumber}end
 result[#result+1]=r;s:close()
 else result[#result+1]={path=path,missing=true}end
end
local f=assert(io.open(out..'/Evidence/source-inspection.json','w'));f:write(json.encode(result));f:close()
