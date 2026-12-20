using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor;
using Object = UnityEngine.Object;

public static partial class BaseStationQaProbe
{
    static IEnumerable<float> StatusChecks()
    {
        bool finalLayout=SessionState.GetString("DefenseOverseerQA.Group","")=="StatusFinalLayout";
        foreach(var d in StartRun(74106))yield return d;
        label="final-native-status";Call("BeginRecording",label);
        var shop=Object.FindFirstObjectByType<ShopStructure>();
        var trade=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        var maintenance=(ShopMaintenanceBayUI)Get(trade,"maintenanceBayUI");
        FixtureMove(shop.PortalArrivalPoint.position);yield return 6;
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("StatusFloor") || finalLayout)
        {
            var pickup=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup_Scrab.prefab"),
                shop.PortalArrivalPoint.position+new Vector3(-1.45f,.95f),Quaternion.identity);
            pickup.GetComponent<RewardPickup>().InitializeOwnedCurrency(CurrencyType.ScrapParts,1,Vector2.zero,5);
            Note("VISUAL FIXTURE actual production scrap pickup placed across service paint with 5-second existing collection block; not an economy or collection test");
            yield return .3f;
            var pickupView=pickup.GetComponentInChildren<SpriteRenderer>();
            Require(pickupView!=null&&pickupView.enabled&&pickupView.isVisible,"production pickup remains visible over floor paint");
            Note("PICKUP screen="+View.WorldToScreenPoint(pickupView.transform.position)+" order="+pickupView.sortingOrder+" sprite="+pickupView.sprite.name);
            Capture("final-service-pickup-overlap");yield return .4f;
            Object.Destroy(pickup);
        }
        shop.TakeDamage(1);yield return .2f;
        foreach(var d in Steps("PressInteract"))yield return d;
        Capture("final-warning-service");yield return .2f;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"maintenanceTabButton")))yield return d;
        Capture("final-maintenance-fit");yield return .2f;
        foreach(string field in new[]{"selectedNameText","selectedTypeText","selectedDescriptionText"})
        {
            var text=(TMPro.TMP_Text)Get(maintenance,field);Require(!text.isTextOverflowing,"native maintenance "+field+" fits");
            for(int i=0;i<text.textInfo.lineCount;i++)
            {
                var line=text.textInfo.lineInfo[i];
                if(finalLayout&&i>0)
                    Require(text.textInfo.lineInfo[i-1].descender-line.ascender>.8f,
                        "native maintenance "+field+" line "+i+" has visible vertical separation");
                Note("TEXT LINE "+field+" "+i+" font="+text.fontSize+" baseline="+line.baseline+
                    " ascender="+line.ascender+" descender="+line.descender+" extents="+line.lineExtents.min+".."+line.lineExtents.max);
            }
        }
        foreach(var d in Steps("ClickUi",(Button)Get(maintenance,"exitButton")))yield return d;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"exitButton")))yield return d;
        if(SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("StatusMaintenance") ||
            SessionState.GetString("DefenseOverseerQA.Group","").StartsWith("StatusFloor") || finalLayout)
        {
            StopInput();Set("desiredAim",new Vector2(479,269));yield return .3f;
            SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
            Capture("final-maintenance-teardown");yield return .2f;Call("EndRecording");yield break;
        }
        yield return 6.1f;Capture("final-station-neutral");yield return .2f;
        var owner=Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).First();
        var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");
        FixtureMove(prison.transform.position+Vector3.down*2);yield return .6f;
        var prompt=(TMPro.TMP_Text)Get(Object.FindFirstObjectByType<InteractionPromptUI>(),"promptText");
        foreach(string state in new[]{"available","missing","hostile","warning","destroyed"})
        {
            if(state=="missing")owner.ConfigurePortalDestination(owner.transform,Vector2.zero);
            else owner.ConfigurePortalDestination(shop.PortalArrivalPoint,Vector2.zero);
            if(state=="hostile")ShopStructure.SetGlobalHostile();
            if(state=="warning"){ShopStructure.ResetGlobalHostility(true);shop.TakeDamage(1);}
            if(state=="destroyed"){shop.TakeDamage(shop.CurrentShield);shop.TakeDamage(shop.CurrentBodyHp);}
            yield return .3f;
            Require(prompt.text.Contains(owner.PortalStatusText),"stationary pre-rescue prompt refreshes "+state);
            Require(!prompt.isTextOverflowing,"pre-rescue prompt fits "+state);
            Capture("final-pre-rescue-"+state);yield return .2f;
        }
        StopInput();Set("desiredAim",new Vector2(479,269));yield return .3f;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
        Capture("final-status-teardown");yield return .2f;Call("EndRecording");
    }

    static IEnumerable<float> Edges()
    {
        foreach(var d in StartRun(74103))yield return d;
        var shop=Object.FindFirstObjectByType<ShopStructure>();
        var trade=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        var maintenance=(ShopMaintenanceBayUI)Get(trade,"maintenanceBayUI");
        label="service-transactions-fixture";Call("BeginRecording",label);
        FixtureMove(shop.PortalArrivalPoint.position);yield return 6;
        Capture("edge-service-settled");yield return .2f;
        ShopRunBridge.AddCredits(200);Player.TakeDamage(1);
        Note("FIXTURE grants 200 run credits and applies 1 damage for transaction validation only; production prices/equipment unchanged");
        foreach(var d in Steps("PressInteract"))yield return d;
        ShopRunBridge.TryGetCredits(out int credits);float hp=Player.CurrentHp;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"repairButton")))yield return d;
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"buyButton")))yield return d;
        ShopRunBridge.TryGetCredits(out int after);
        Require(after==credits-shop.RepairCost&&Player.CurrentHp>hp,"real repair selection spends exactly existing cost and heals");
        foreach(var d in Steps("ClickUi",(Button)Get(trade,"maintenanceTabButton")))yield return d;
        var bay=shop.ActiveMaintenanceBay;var equipped=Player.GetComponent<PlayerReinforcementController>().EquippedDefinition;
        Require(equipped!=null,"production starting active equipment");
        Require(maintenance.HandleSlotDrop(ShopMaintenanceBaySlotKind.CurrentEquipped,0,ShopMaintenanceBaySlotKind.Storage,0),"fixture drag callback stores actual starting equipment");
        Require(bay.GetAt(0)==equipped,"existing storage authority receives equipment");
        Require(maintenance.HandleSlotDrop(ShopMaintenanceBaySlotKind.Storage,0,ShopMaintenanceBaySlotKind.CurrentEquipped,0),"fixture drag callback re-equips same stored item");
        Capture("edge-maintenance");yield return .2f;
        var texts=new[]{"selectedNameText","selectedTypeText","selectedDescriptionText"};
        foreach(string field in texts)
        {
            var text=(TMPro.TMP_Text)Get(maintenance,field);var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
            Note("UI GEOMETRY "+field+" font="+text.fontSize+" min="+corners[0]+" max="+corners[2]+" rect="+text.rectTransform.rect+" parent="+text.transform.parent.name+" local="+text.rectTransform.anchoredPosition);
        }
        var slot=(ShopMaintenanceBaySlotUI)Get(maintenance,"currentEquippedSlotUI");
        slot.OnBeginDrag(new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,slot.transform.position)});
        Require(GameObject.Find("Dragging_Reinforcement_Icon")!=null,"fixture began actual maintenance drag");
        ShopStructure.SetGlobalHostile();yield return .3f;
        Require(!trade.IsOpen&&!maintenance.IsOpen&&!GameplayPauseManager.IsPaused,"invalidated maintenance closes both pages and pause");
        Require(!maintenance.HandleSlotDrop(ShopMaintenanceBaySlotKind.CurrentEquipped,0,ShopMaintenanceBaySlotKind.Storage,0),"stale maintenance callback cannot move equipment");
        Require(!shop.StockController.TryBuyTrait(shop,shop.StockController.RollTraitChoices().FirstOrDefault(),Player.gameObject),"stale stock purchase rejected");
        ShopRunBridge.TryGetCredits(out int staleAfter);Require(staleAfter==after,"stale transaction preserves wallet");
        var orphan=GameObject.Find("Dragging_Reinforcement_Icon");Require(orphan==null,"invalidation destroys root-Canvas drag icon");
        Capture("edge-invalidated-drag");yield return .2f;
        if(orphan!=null){Object.Destroy(orphan);Note("FIXTURE removed recorded orphan before independent checks");}
        Call("EndRecording");

        foreach(var d in StartRun(74104))yield return d;
        shop=Object.FindFirstObjectByType<ShopStructure>();
        var owner=Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).First();
        var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");
        label="portal-preparation-fixture";Call("BeginRecording",label);
        FixtureMove(prison.transform.position+Vector3.down*2);yield return .5f;
        Require(!prison.TakesDamageFromPlayerProjectiles,"powered prison remains protected");Capture("edge-prison-protected");yield return .2f;
        owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
        FixtureMove(owner.transform.position+Vector3.down*14);yield return .3f;
        int rescues=0;var npc=(FieldNpcObjective)Get(owner,"captiveNpc");npc.CaptivityReleased+=_=>rescues++;
        owner.ConfigurePortalDestination(shop.PortalArrivalPoint,Vector2.zero);
        prison.TakeDamage(999);yield return .3f;ShopStructure.SetGlobalHostile();
        Note("FIXTURE actual prison death then bound station becomes hostile during preparation; player kept outside guard range");
        yield return 3;
        Require(rescues==1&&!npc.IsCaptiveInBase,"unavailable travel does not prevent exact-once rescue");
        Require(!owner.IsPortalSpawned&&owner.PortalAvailability==FieldBasePortalAvailability.HostileStation,"preparation rechecks hostile destination");
        Require(Player.GetComponent<PlayerController2D>().ControlEnabled,"failed preparation releases input");Capture("edge-preparation-denied");yield return .2f;
        Invoke(owner,"ResolveNpcRescue");Require(rescues==1,"repeat callback does not duplicate rescue");
        ShopStructure.ResetGlobalHostility(true);owner.TryActivatePortal(Player.gameObject);yield return 1.7f;
        Require(owner.IsPortalSpawned,"existing console can prepare recovered destination");
        var portal=((GameObject)Get(owner,"activePortal")).GetComponent<FieldBaseTransferPortal>();
        owner.TryActivatePortal(Player.gameObject);yield return .2f;
        Require(Object.FindObjectsByType<FieldBaseTransferPortal>(FindObjectsSortMode.None).Length==1,"re-preparation refreshes one portal");
        FixtureMove(portal.transform.position+Vector3.down*.5f);yield return .3f;
        ShopStructure.SetGlobalHostile();Vector3 before=Player.transform.position;
        portal.Interact(Player.gameObject);yield return .2f;
        Require(Vector2.Distance(before,Player.transform.position)<.05f,"station invalidation at use rejects transfer");Capture("edge-use-hostile");yield return .2f;
        ShopStructure.ResetGlobalHostility(true);shop.TakeDamage(1);yield return .1f;
        Require(portal.Availability==FieldBasePortalAvailability.Available,"Warning remains valid at actual portal use");
        portal.Interact(Player.gameObject);yield return .2f;
        Require(Vector2.Distance(Player.transform.position,shop.PortalArrivalPoint.position)<.1f,"Warning station transfer succeeds");
        Require(Player.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude<.01f,"transfer zeroes player velocity");
        FixtureMove(portal.transform.position+Vector3.down*.5f);yield return .3f;
        shop.TakeDamage(shop.CurrentShield);shop.TakeDamage(shop.CurrentBodyHp);yield return .2f;
        Require(portal.Availability==FieldBasePortalAvailability.DestroyedStation,"prepared route reflects destroyed station");
        before=Player.transform.position;portal.Interact(Player.gameObject);yield return .1f;
        Require(Vector2.Distance(before,Player.transform.position)<.05f,"destroyed station cannot transfer player");Capture("edge-use-destroyed");yield return .2f;
        var other=Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).First(b=>b!=owner);
        other.ConfigurePortalDestination(shop.PortalArrivalPoint,Vector2.zero);
        var otherPrison=(HarvestObjectHealth)Get(other,"npcPrisonMachine");
        FixtureMove(otherPrison.transform.position+Vector3.down*2);yield return .3f;Capture("edge-pre-rescue-destroyed");yield return .2f;
        other.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
        FixtureMove(other.transform.position+Vector3.down*14);otherPrison.TakeDamage(999);yield return .35f;
        Require(!Player.GetComponent<PlayerController2D>().ControlEnabled,"rescue fixture acquired its input lock");
        other.gameObject.SetActive(false);yield return .2f;
        Require(Player.GetComponent<PlayerController2D>().ControlEnabled,"base interruption releases input immediately");
        Require(!(bool)Get(other,"npcRescueCutsceneRunning")&&!(bool)Get(other,"portalActivationRunning"),"interruption clears running flags");
        Note("FIXTURE base disabled mid-rescue; no forced player health, no duplicated progress");Capture("edge-rescue-interrupted");yield return .2f;Call("EndRecording");

        foreach(var d in StartRun(74105))yield return d;
        foreach(var b in Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None))
        {
            label="cargo-"+b.name;Call("BeginRecording",label);
            b.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
            var chest=b.GetComponentInChildren<FieldBaseResourceChest>();int initialWeight=chest.StoredWeight;
            foreach(var route in b.GetComponentsInChildren<FieldBaseCargoRoute2D>())
            {
                Vector2 entry=route.GetEntryPosition();FixtureMove(entry+Vector2.down*9);
                var actor=Object.Instantiate(EnemyRosterAudit.Definitions.Single(d=>d.EnemyId=="rival_harvester").EnemyPrefab,entry+Vector2.down*2,Quaternion.identity);
                var role=actor.GetComponent<EnemyRoleController>();var ai=actor.GetComponent<EnemyBaseAI>();
                role.ConfigureAsRivalHarvester(Object.FindFirstObjectByType<ExpeditionMapGenerator>().MapBounds);role.SetHomeBase(b);
                actor.GetComponent<EnemyRoleSimulationGate>().ForceActive(60);role.CargoHold.Add(CurrencyType.ScrapParts,6);ai.SetTarget(Player.transform);
                Invoke(role,"BeginEscape",ai);
                Note("FIXTURE production Rival spawned at existing "+route.name+" with 6 seeded scrap; real AI route/deposit; camera follows actor; other production actors remain active");
                int weight=chest.StoredWeight;double deadline=EditorApplication.timeSinceStartup+45;
                while(role.CargoHold.HasCargo&&EditorApplication.timeSinceStartup<deadline)
                {
                    GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),actor.transform.position,true);
                    yield return .1f;
                }
                Capture(label+"-"+route.name+"-deposit");yield return .2f;
                Require(chest.StoredWeight==weight+6&&!role.CargoHold.HasCargo,"actual AI delivered six cargo through "+route.name);
                Note("ROUTE delivered="+route.name+" weight="+chest.StoredWeight+" multiplier="+chest.CurrentRewardMultiplier);
                Object.Destroy(actor);GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);
            }
            Require(chest.StoredWeight>initialWeight&&chest.CurrentRewardMultiplier>1,"existing storage grows with delivered cargo");
            Require(((FieldNpcObjective)Get(b,"captiveNpc")).IsCaptiveInBase,"cargo/security progression does not auto-rescue NPC");
            FixtureMove(chest.transform.position+Vector3.down*2);yield return .4f;Capture(label+"-storage-unsealed-grown");yield return .2f;
            var chestHealth=chest.GetComponent<HarvestObjectHealth>();chestHealth.TakeDamage(999);Note("FIXTURE destroys filled storage through existing damage/drop owner");yield return .5f;
            Capture(label+"-storage-drops");yield return .2f;Call("EndRecording");
        }
        StopInput();SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
        Require(!GameplayPauseManager.IsPaused,"edge fixture teardown clears service pause");Capture("edge-final-settlement");yield return .2f;
    }
}
