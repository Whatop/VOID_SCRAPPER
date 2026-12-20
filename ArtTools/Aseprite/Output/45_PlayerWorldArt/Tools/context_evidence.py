from audit import *
g=json.loads((OUT/'Evidence/guid-map.json').read_text(encoding='utf8'))
paths=['Assets/03_Prefabs/Bullet/PF_Bullet_Enemy_Basic.prefab','Assets/03_Prefabs/Bullet/PF_Bullet_Player_MachineGun.prefab','Assets/03_Prefabs/Object/RewardPickup.prefab','Assets/03_Prefabs/Object/RewardPickup_Scrab.prefab','Assets/03_Prefabs/Enemy/PF_Enemy_DefenderBasic.prefab']
out=[inspect(ROOT/p,g) for p in paths];save('Evidence/context-reference-bindings.json',out)
for o in out:
 print(o['asset'])
 for r in o['renderers']:print(' ',r['sprite'],r['native_canvas'],r['enabled'],r['path'])
# Preserve exact relevant NPC instance overrides and prompt offsets for handoff.
facts=[]
for p in [ROOT/'Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab',ROOT/'Assets/03_Prefabs/Enemy/PF_FactionBase_B.prefab']:
 b=blocks(p);npcmods=[v['text'] for v in b.values() if v['type']=='1001' and ('c08256a8bc183934294388071e49c07b' in v['text'] or p.stem.endswith('_B'))]
 root=b.get('8074732933343397856',{}).get('text','')
 facts.append({'asset':rel(p),'rootTransform':root,'relevantInstanceOverrides':npcmods})
save('Evidence/nested-base-rescue.json',facts)
promptguid=next(k for k,v in g.items() if v.endswith('/InteractionPromptAnchor.cs'))
details=[]
for p in (ROOT/'Assets/03_Prefabs/NPC').glob('*.prefab'):
 for id,v in blocks(p).items():
  if promptguid in v['text']:details.append({'asset':rel(p),'fileID':id,'serialized':v['text']})
save('Evidence/prompt-anchor-bindings.json',details)
print('Base A root',facts[0]['rootTransform'])
