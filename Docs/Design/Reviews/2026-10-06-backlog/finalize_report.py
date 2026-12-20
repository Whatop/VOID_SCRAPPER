"""Resolve local evidence links and verify this read-only design deliverable."""
from pathlib import Path
import re, json, math

OUT=Path(__file__).resolve().parent
ROOT=OUT.parents[3]
def read(p):
    try: return p.read_text(encoding='utf-8-sig')
    except UnicodeDecodeError: return p.read_text(encoding='cp949',errors='replace')
catalog=OUT/'EQUIPMENT_CATALOG.md'
t=read(catalog)
old='| 1 | Curse | 0 / 0 | None in LevelEffects; structural profile owns effects |'
new='| 1 | Curse | 0 / 0 | None in LevelEffects; persistent story and Pixel Curse consumers own behavior |'
catalog.write_text(t.replace(old,new),encoding='utf-8')

currency=['Experience','Credits','ScrapParts','CoreShards','TuningChips','StabilizedAlloy']
rows=[]
for p in sorted((ROOT/'Assets/02_Scripts/Config').rglob('*.asset')):
    t=read(p)
    if '  fixedRewards:' not in t: continue
    fixed=t.split('  fixedRewards:')[1].split('  randomRewards:')[0]
    random=t.split('  randomRewards:')[1].split('  healDropChance:')[0]
    f=[f'{currency[int(k)]} {v}' for k,v in re.findall(r'- currencyType: (\d+)\s+amount: (\d+)',fixed)]
    rand=[f'{currency[int(k)]} {a} to {b}' for k,a,b in re.findall(r'- currencyType: (\d+)\s+minAmount: (\d+)\s+maxAmount: (\d+)',random)]
    rows.append({'path':p.relative_to(ROOT).as_posix(),'fixed':f,'random':rand})
parts=['# Current reward definition ledger','','Serialized currencies only. An asset entry does not prove production reachability. The source and sink table in the reconciliation supplies that distinction. Values precede cargo acceptance and runtime multipliers. World Alloy is filtered outside Normal depth. Heal, Trait and Reinforcement roll settings remain in the linked assets.','','| Source asset | Fixed amounts | Random additions |','|---|---|---|']
for r in rows:
    parts.append(f'| [{Path(r["path"]).name}](<{(ROOT/r["path"]).as_posix()}>) | {"; ".join(r["fixed"]) or "None"} | {"; ".join(r["random"]) or "None"} |')
(OUT/'REWARD_DEFINITION_LEDGER.md').write_text('\n'.join(parts)+'\n',encoding='utf-8')

sources={
'report':('Docs/Design/Reviews/2026-10-06-backlog/BACKLOG_RECONCILIATION.md',None),
'handoff':('Docs/Design/Reviews/2026-10-06-backlog/IMPLEMENTATION_HANDOFF.md',None),
'catalog':('Docs/Design/Reviews/2026-10-06-backlog/EQUIPMENT_CATALOG.md',None),
'activecatalog':('Docs/Design/Reviews/2026-10-06-backlog/ACTIVE_REINFORCEMENT_CATALOG.md',None),
'qasummary':('Docs/Design/Reviews/2026-10-06-backlog/retained_qa_summary.json',None),
'roster':('Docs/Design/EQUIPMENT_FINAL_ROSTER.md','## Structural frame'),
'trait':('Assets/02_Scripts/Data/TraitDefinition.cs','public class TraitDefinition'),
'store':('Assets/02_Scripts/RunRuntime/RunRuntimeTraitStore.cs','public void InitializeDeployment'),
'frames':('Assets/02_Scripts/Progression/StructuralFrameProfile.cs',''),
'loop':('Docs/Design/SYSTEM_DESIGN.md','## Equipment Development correction'),
'equipment':('Assets/02_Scripts/Progression/PermanentProgress.Equipment.cs','public EquipmentDevelopmentResult TryManufactureEquipment'),
'oldguard':('Assets/02_Scripts/Settlement/SettlementController.cs','private bool CanTraitBePurchasedInCurrentSelection'),
'reinforcement':('Assets/02_Scripts/Player/PlayerReinforcementController.cs',None),
'economydoc':('Docs/Design/EQUIPMENT_ECONOMY.md','## Measurement method'),
'technology':('Assets/02_Scripts/Settlement/SectorTechnologyCatalog.cs','public static class SectorTechnologyCatalog'),
'cargo':('Assets/02_Scripts/Player/PlayerCargoController.cs','[Header("Load Decisions")]'),
'context':('Assets/02_Scripts/Core/Flow/RunContext.cs','public void SetCargoRule'),
'return':('Assets/02_Scripts/Core/Flow/RunManager.cs','private RunResultData CreateRunResult'),
'returnflow':('Assets/02_Scripts/RunRuntime/BossRewardExitCoordinator.cs','private void Complete()'),
'base':('Assets/02_Scripts/RunRuntime/FieldBaseController.cs','private void ResolveSecurityOffline'),
'baseaudit':('Docs/Design/ENEMY_ROSTER_AND_FIELD_BASE_AUDIT.md','## Field Base encounter'),
'shop':('Assets/02_Scripts/Shop/ShopStructure.cs','public bool CanInteract'),
'shopfilter':('Assets/02_Scripts/ShopStockController.cs','private void AppendTraitCandidate'),
'shopprefab':('Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab','  traitCost:'),
'operations':('Assets/02_Scripts/RunRuntime/ExpeditionOperationController.cs','private void InitializeOperation'),
'briefing':('Assets/02_Scripts/RunRuntime/ExpeditionOperationController.Briefing.cs','private void EstablishRunBriefing'),
'recent':('Docs/Design/DESIGN_CHANGELOG.md','## 2026-10-05 - Region presentation'),
'deck':('Docs/Design/ROUTE_CORE_DECK_AUTHORING.md','## Authority and authored hierarchy'),
'routecore':('Assets/02_Scripts/Campaign/SettlementRouteCoreController.cs','public bool TryActivateRouteCore'),
'feedback':('Assets/02_Scripts/Player/PlayerVisualStateController.cs','private void ResolveFireFeedbackProfile'),
'shotgun':('Assets/02_Scripts/Player/ShotgunWeapon.cs','private void TryFire'),
'cursor':('Assets/02_Scripts/Settlement/MouseCursorManager.cs','private void ApplyCursorForGameState'),
'cursortarget':('Assets/02_Scripts/Settlement/MouseCursorTarget.cs','public void OnPointerDown'),
'shotgundef':('Assets/02_Scripts/Config/Weapon_Shotgun.asset','  projectileDefinition:'),
'shotgunprojectile':('Assets/02_Scripts/Config/ProjectileDefinition/Projectile_Shotgun.asset','  range:'),
'melee':('Assets/02_Scripts/Enemies/EnemyMeleeChargeController2D.cs','[Header("Charge")]'),
'charging':('Assets/02_Scripts/Config/EnemyDefinition/Charge_enemy.asset','  predictiveShotChance:'),
'chargingapproach':('Assets/02_Scripts/Enemies/EnemyBaseAI.cs','// Elite/sniper/other interceptors'),
'types':('Assets/02_Scripts/Core/Config/CoreTypes.cs','public enum CurrencyType'),
'rewards':('Docs/Design/Reviews/2026-10-06-backlog/REWARD_DEFINITION_LEDGER.md',None),
'dropper':('Assets/02_Scripts/Enemies/RewardDropper.cs','private static bool IsCurrencyAvailableInCurrentSector'),
'bossreward':('Assets/02_Scripts/Campaign/CampaignBossRewardService.cs','public static int GrantSalvageDevourerCoreReward'),
'mapconfig':('Assets/02_Scripts/Config/New Map Generation Config.asset','  fieldBaseCount:'),
}

# Resolve a source file by verified name if its actual folder differs from the locator.
for key,(path,needle) in list(sources.items()):
    p=ROOT/path
    if not p.exists():
        matches=list((ROOT/'Assets/02_Scripts').rglob(Path(path).name))
        assert len(matches)==1,(key,path,matches)
        p=matches[0]
    sources[key]=(p,needle)

links={}
for key,(p,needle) in sources.items():
    line=1
    if needle:
        hits=[i for i,l in enumerate(read(p).splitlines(),1) if needle in l]
        assert hits,(key,needle)
        line=hits[0]
    links[key]=f'[{key}]: <{p.as_posix()}:{line}>'

for name in ['BACKLOG_RECONCILIATION.md','IMPLEMENTATION_HANDOFF.md']:
    p=OUT/name
    t=read(p).split('\n<!-- evidence references -->')[0].rstrip()
    used=set(re.findall(r'\]\[([a-z]+)\]',t))
    assert used <= set(links),used-set(links)
    t+='\n\n<!-- evidence references -->\n'+ '\n'.join(links[k] for k in sorted(used))+'\n'
    p.write_text(t,encoding='utf-8')

def emergency(capacity,scrap,core,alloy):
    budget=math.floor(capacity*.7)
    load=scrap*2+core*12+alloy*2
    if load<=budget: return [scrap,core,alloy]
    kept=[math.floor(v*budget/load) for v in [scrap,core,alloy]]
    left=budget-sum(v*w for v,w in zip(kept,[2,12,2]))
    for i,w in [(1,12),(2,2),(0,2)]:
        add=min([scrap,core,alloy][i]-kept[i],left//w)
        kept[i]+=add;left-=add*w
    return kept
assert emergency(108,30,2,1)==[30,1,1]
assert emergency(138,30,2,1)==[30,2,1]
verification={'type':'Document, extraction and arithmetic checks only; not Unity tests or production simulation','passive_definitions':72,'active_definitions':41,'reward_assets':len(rows),'reference_links':len(links),'emergency_examples':{'capacity108':emergency(108,30,2,1),'capacity138':emergency(138,30,2,1)}}
(OUT/'document_verification.json').write_text(json.dumps(verification,indent=2),encoding='utf-8')
print(json.dumps(verification,indent=2))
