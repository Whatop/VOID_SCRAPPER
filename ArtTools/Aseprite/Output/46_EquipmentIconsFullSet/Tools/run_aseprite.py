from audit import *
import sys
ASE=Path('D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe')
phase=sys.argv[1] if len(sys.argv)>1 else 'validate'
assert phase in ['assemble','validate','revise']
cmd=[str(ASE),'-b','--script-param','outputDir='+str(OUT).replace('\\','/'),'--script-param','referenceDir='+str(ROOT/'ArtTools/Aseprite/Output/41_EquipmentIcons/Sources').replace('\\','/'),'--script',str(OUT/'Tools'/(phase+'.lua'))]
if phase=='revise' and len(sys.argv)>2:cmd[2:2]=['--script-param','revisionFolder='+sys.argv[2]]
r=subprocess.run(cmd,capture_output=True,creationflags=subprocess.CREATE_NO_WINDOW)
(OUT/'Evidence'/(phase+'.log')).write_bytes(r.stdout+r.stderr)
print((r.stdout+r.stderr).decode('utf8',errors='replace')[-5000:]);print('exit',r.returncode)
if r.returncode:raise SystemExit(r.returncode)
