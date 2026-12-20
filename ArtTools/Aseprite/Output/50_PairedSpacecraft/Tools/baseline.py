from audit import *
paths=[p for folder in ['Assets','ArtTools/Aseprite','ProjectSettings','Packages','Docs/Design'] for p in (ROOT/folder).rglob('*')if p.is_file()and OUT not in p.parents]
assert not(OUT/'Evidence/baseline.json').exists()
save('Evidence/baseline.json',{rel(p):sha(p)for p in paths})
(OUT/'Evidence/git-status-before.txt').write_bytes(subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT))
guid={}
for p in(ROOT/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',read(p),re.M)
 if m:guid[m[1]]=rel(p.with_suffix(''))
save('Evidence/guid-paths.json',guid)
print('Baseline files:',len(paths),'GUIDs:',len(guid))
