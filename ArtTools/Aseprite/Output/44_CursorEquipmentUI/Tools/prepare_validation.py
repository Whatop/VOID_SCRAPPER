from audit import *
rows=[]
for p in sorted((OUT/'Sources').glob('*.aseprite')): rows.append({'id':p.stem,'source':p.as_posix(),'export':(OUT/'Exports'/(p.stem+'.png')).as_posix(),'grid':4})
for p in sorted((OUT/'Proposals/Sources').glob('*.aseprite')): rows.append({'id':p.stem,'source':p.as_posix(),'export':(OUT/'Proposals/Exports'/(p.stem+'.png')).as_posix(),'grid':4})
for p in sorted((ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/Sources').glob('*.aseprite')): rows.append({'id':p.stem,'source':p.as_posix(),'export':(p.parent.parent/'Exports'/(p.stem+'.png')).as_posix(),'grid':2})
(OUT/'Evidence/Roundtrip').mkdir(exist_ok=True)
save('Evidence/source-check-list.json',rows)
exe='D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe'
cmd=[exe,'--batch','--script-param','outputDir='+OUT.as_posix(),'--script',(OUT/'Tools/validate_sources.lua').as_posix()]
r=subprocess.run(cmd,capture_output=True)
(OUT/'Evidence/aseprite-validation.log').write_bytes(r.stdout+r.stderr)
assert r.returncode==0,r.stderr
v=json.loads(read(OUT/'Evidence/source-export-validation.json'));print({'assets':len(v['assets']),'pixels':v['pixelsCompared'],'passed':v['passed']})
