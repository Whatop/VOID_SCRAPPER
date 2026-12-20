from audit import *
ASE='D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe'
name=sys.argv[1]
p=subprocess.run([ASE,'--batch','--script-param','out='+OUT.as_posix(),'--script-param','root='+ROOT.as_posix(),'--script',(OUT/'Tools'/name).as_posix()],capture_output=True,creationflags=0x08000000)
(OUT/'Evidence'/(Path(name).stem+'-log.txt')).write_bytes(p.stdout+p.stderr)
print('Aseprite',name,'exit',p.returncode,p.stdout.decode('utf8',errors='replace')[-500:]);sys.exit(p.returncode)
