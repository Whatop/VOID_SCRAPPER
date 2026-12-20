from audit import *
def vec(s):
 return [float(re.search(k+r': ([\d.-]+)',s)[1]) for k in ['x','y']] if s else [0,0]
allrows=[]
for filename in ['Assets/01_Scenes/Settlement.unity','Assets/01_Scenes/Expedition.unity','Assets/03_Prefabs/UI/PF_ExpeditionMapInventoryMenu.prefab']:
 p=ROOT/filename
 if not p.exists():continue
 bb=blocks(p);go={k:field(t,'m_Name')for k,t in bb.items()if t.startswith('GameObject:')};rt={k:t for k,t in bb.items()if t.startswith('RectTransform:')};cache={}
 def rect(k):
  if k in cache:return cache[k]
  t=rt[k];parent=ref(t,'m_Father');name=go.get(ref(t,'m_GameObject'),'?')
  if parent not in rt:ret=([0,0,480,270],name)
  else:
   pr,pn=rect(parent);amin=vec(field(t,'m_AnchorMin'));amax=vec(field(t,'m_AnchorMax'));pv=vec(field(t,'m_Pivot'));sd=vec(field(t,'m_SizeDelta'));ap=vec(field(t,'m_AnchoredPosition'))
   sz=[pr[i+2]*(amax[i]-amin[i])+sd[i]for i in range(2)];xy=[pr[i]+pr[i+2]*(amin[i]+(amax[i]-amin[i])*pv[i])+ap[i]-sz[i]*pv[i]for i in range(2)];ret=(xy+sz,pn+'/'+name)
  cache[k]=ret;return ret
 for k,t in rt.items():
  rr,path=rect(k)
  if 'EquipmentDevelopment' in path or 'RunLevelTraitSelectionPanel' in path or 'PlayerBuildStatus' in path or 'InventoryMenu.prefab' in filename:
   allrows.append({'asset':filename,'path':path,'fileID':k,'bottomLeftRect':rr,'topLeftRect':[rr[0],270-rr[1]-rr[3],rr[2],rr[3]],'sizeDelta':vec(field(t,'m_SizeDelta'))})
save('Evidence/ui-rectangles.json',allrows)
for x in allrows:
 if x['sizeDelta'] in [[10,10],[18,18],[24,24]]:print(x['path'],x['topLeftRect'])
