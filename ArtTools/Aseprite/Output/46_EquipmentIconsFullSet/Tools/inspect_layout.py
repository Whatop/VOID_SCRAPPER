from audit import *
paths=[ROOT/'Assets/01_Scenes/Settlement.unity',ROOT/'Assets/01_Scenes/Expedition.unity',ROOT/'Assets/03_Prefabs/TestSlotButton.prefab',ROOT/'Assets/03_Prefabs/UI/PF_ExpeditionMapInventoryMenu.prefab']
guid=json.loads(read(OUT/'Evidence/guid-paths.json'))
scripts={v:k for k,v in guid.items()}
owners=['RunTraitChoiceButtonUI','RunLevelTraitSelectionUI','PlayerBuildStatusPanelUI','ShipTraitTreePanel','ReinforcementSlotUI','BuildStatusSlotButtonUI']
allrows=[]
for p in paths:
 bb=blocks(p)
 go={k:field(t,'m_Name') for k,t in bb.items() if t.startswith('GameObject:')}
 rects={ref(t,'m_GameObject'):(k,t) for k,t in bb.items() if t.startswith('RectTransform:')}
 def pathof(obj):
  parts=[go.get(obj,'?')];seen=set()
  while obj in rects:
   parent=ref(rects[obj][1],'m_Father')
   if parent=='0' or parent not in bb or parent in seen:break
   seen.add(parent);obj=ref(bb[parent],'m_GameObject');parts.insert(0,go.get(obj,'?'))
  return '/'.join(parts)
 for ident,t in bb.items():
  matched=next((name for name in owners if any('guid: '+g in t for g,pp in guid.items() if pp.endswith('/'+name+'.cs'))),None) if 'm_Script:' in t else None
  if not matched:continue
  owner={'asset':rel(p),'owner':matched,'path':pathof(ref(t,'m_GameObject')),'fileID':ident,'fields':{},'serialized':t}
  for m in re.finditer(r'^  (\w+): \{fileID: (-?\d+)\}',t,re.M):
   k,r=m.groups()
   if r not in bb:continue
   ob=ref(bb[r],'m_GameObject') or r
   rt=rects.get(ob,('',''))[1]
   owner['fields'][k]={'path':pathof(ob),'rect':{k:field(rt,k) for k in ['m_AnchorMin','m_AnchorMax','m_AnchoredPosition','m_SizeDelta','m_Pivot']},'text':{k:field(bb[r],k) for k in ['m_fontSize','m_fontSizeMin','m_fontSizeMax','m_enableAutoSizing','m_overflowMode','m_text'] if field(bb[r],k)}}
  allrows.append(owner)
save('ui-live-layout.json',allrows)
for x in allrows:
 if x['owner'] in ['RunTraitChoiceButtonUI','BuildStatusSlotButtonUI']:
  print(x['asset'],x['path'])
  print({k:v['rect']['m_SizeDelta']+' @ '+v['rect']['m_AnchoredPosition'] for k,v in x['fields'].items() if k in ['iconImage','titleText','descriptionText','effectText','levelText','categoryText','kindText','amountText','equippedMarkerImage','stateFrameImage']})
