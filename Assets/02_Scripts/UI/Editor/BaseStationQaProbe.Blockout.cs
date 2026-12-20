using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class BaseStationQaProbe
{
    static readonly List<string> blockoutResults=new List<string>{"check,pass"};
    static readonly List<string> cargoMotion=new List<string>{"case,realtime,actor,x,y,waypoint,returning,leaving,cargo,phase"};
    static void Observed(bool pass,string check)
    {
        Note((pass?"PASS ":"OBSERVED FAILURE ")+check);
        blockoutResults.Add("\""+check.Replace("\"","'")+"\","+pass);File.WriteAllLines(Dir+"blockout-checks.csv",blockoutResults);
    }
    static Vector3 At(Component c,float x,float y)=>c.transform.position+new Vector3(x,y);
    static FieldBaseController PreviewBase(bool b)=>Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None)
        .Single(v=>BaseStationBlockout.Refs<Transform>(v,"defenderZoneAnchors").Length==(b?3:4));
    static IEnumerable<float> Settle(Vector3 point)
    {FixtureMove(point);Set("desiredAim",new Vector2(240,135));yield return 1.5f;}
    static IEnumerable<float> BlockoutChecks()
    {
        string group=SessionState.GetString("DefenseOverseerQA.Group","");
        if(group.Contains("Completion"))
        {
            foreach(var d in FollowupRescue(false))yield return d;
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutArtSurfaces())yield return d;
            foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutArtContours())yield return d;
            foreach(bool b in new[]{false,true})
            {foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutGeometry(PreviewBase(b)))yield return d;}
            foreach(var d in ProductionRegions())yield return d;
        }
        else if(group.Contains("Regions")){foreach(var d in ProductionRegions())yield return d;}
        else if(group.Contains("Visuals"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutArtSurfaces())yield return d;
            foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutArtContours())yield return d;
            foreach(bool b in new[]{false,true})
            {foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutGeometry(PreviewBase(b)))yield return d;}
        }
        else if(group.Contains("Edges")){foreach(var d in Edges())yield return d;yield break;}
        else if(group.Contains("FollowupGameplay"))
        {
            foreach(bool b in new[]{false,true})foreach(var d in FollowupGeometry(b))yield return d;
            foreach(bool b in new[]{false,true})foreach(var d in FollowupRescue(b))yield return d;
            foreach(bool b in new[]{false,true})
            {foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutCargo(PreviewBase(b)))yield return d;}
            foreach(var d in StartRun(74205))yield return d;foreach(var d in BlockoutDestinations())yield return d;
            foreach(var d in FollowupLifecycle())yield return d;
        }
        else if(group.Contains("FollowupBefore"))
        {
            foreach(var d in FollowupBefore())yield return d;
        }
        else if(group.Contains("FollowupGeometry"))
        {
            foreach(var d in FollowupGeometry(group.EndsWith("B")))yield return d;
        }
        else if(group.Contains("FollowupRescue"))
        {
            foreach(var d in FollowupRescue(group.EndsWith("B")))yield return d;
        }
        else if(group.Contains("UIFinal"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutStation())yield return d;
            foreach(var d in StartRun(74202))yield return d;foreach(var d in UiSecurity())yield return d;
            foreach(var d in StartRun(74201))yield return d;foreach(var d in UiShop())yield return d;
        }
        else if(group.Contains("UIShop"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in UiShop())yield return d;
        }
        else if(group.Contains("UISecurity"))
        {
            foreach(var d in StartRun(74202))yield return d;foreach(var d in UiSecurity())yield return d;
        }
        else if(group.Contains("ArtContourViews"))
        {
            foreach(var d in StartRun(74204))yield return d;foreach(var d in BlockoutArtContours())yield return d;
        }
        else if(group.Contains("ArtSurfaces"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutArtSurfaces())yield return d;
        }
        else if(group.Contains("TradeFinal"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutTrade())yield return d;
        }
        else if(group.Contains("CorrectedBases"))
        {
            foreach(bool b in new[]{false,true})
            {
                foreach(var d in StartRun(74202))yield return d;foreach(var d in BlockoutBase(PreviewBase(b)))yield return d;
            }
            foreach(var d in StartRun(74204))yield return d;
            foreach(bool b in new[]{false,true})
            {
                var owner=PreviewBase(b);foreach(var d in BlockoutGeometry(owner))yield return d;
                foreach(var d in CargoBatch(owner,owner.GetComponentsInChildren<FieldBaseCargoRoute2D>(),"shared-apron"))yield return d;
            }
            foreach(var d in StartRun(74205))yield return d;foreach(var d in BlockoutDestinations())yield return d;
        }
        else if(group.Contains("FinalAll"))
        {
            foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutStation())yield return d;
            foreach(var d in StartRun(74202))yield return d;foreach(var d in BlockoutBase(PreviewBase(false)))yield return d;
            foreach(var d in StartRun(74205))yield return d;foreach(var d in BlockoutDestinations())yield return d;
            foreach(var d in StartRun(74204))yield return d;
            foreach(bool b in new[]{false,true})
            {
                var owner=PreviewBase(b);foreach(var d in BlockoutGeometry(owner))yield return d;
                foreach(var d in CargoBatch(owner,owner.GetComponentsInChildren<FieldBaseCargoRoute2D>(),"shared-apron"))yield return d;
            }
        }
        else if(group.Contains("Destinations"))
        {
            foreach(var d in StartRun(74205))yield return d;
            foreach(var d in BlockoutDestinations())yield return d;
        }
        else if(group.Contains("Cargo"))
        {
            foreach(var d in StartRun(74204))yield return d;
            foreach(var d in BlockoutCargo(PreviewBase(group.Contains("CargoB"))))yield return d;
        }
        else if(group.Contains("BaseA")||group.Contains("BaseB"))
        {
            foreach(var d in StartRun(74202))yield return d;
            foreach(var d in BlockoutBase(PreviewBase(group.Contains("BaseB"))))yield return d;
        }
        else {foreach(var d in StartRun(74201))yield return d;foreach(var d in BlockoutStation())yield return d;}
        StopInput();Set("desiredAim",new Vector2(479,269));yield return .3f;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Steps("Scene","Settlement"))yield return d;
        Observed(!GameplayPauseManager.IsPaused,"completed compound QA teardown releases service pause");Capture("99-settlement-teardown");yield return .2f;
    }
    static IEnumerable<float> BlockoutArtContours()
    {
        foreach(bool b in new[]{false,true})
        {
            var owner=PreviewBase(b);label="art-contours-"+(b?"B":"A");
            foreach(var d in Settle(At(owner,0,-16)))yield return d;Call("BeginRecording",label);
            Note("ART CAMERA FIXTURE: player outside guard range; actual unchanged camera projection and live guards/VFX; no traversal acceptance.");
            foreach(bool offline in new[]{false,true})
            {
                if(offline){owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);Note("STATE FIXTURE shutdown to reveal independent deck/wall silhouettes");}
                int index=0;
                foreach(var offset in new[]{new Vector2(-3,4),new Vector2(3,4),new Vector2(-5,-4.5f),new Vector2(5,-4.5f)})
                {
                    GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),At(owner,offset.x,offset.y),true);
                    yield return .7f;Capture(label+(offline?"-offline-":"-online-")+(index++));yield return .2f;
                }
            }
            GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);Call("EndRecording");
        }
    }
    static IEnumerable<float> BlockoutArtSurfaces()
    {
        var shop=Object.FindFirstObjectByType<ShopStructure>();
        var bindings=new List<string>();
        foreach(var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.transform.parent!=null&&f.transform.parent.name=="BlockoutGeometry"))
        {
            var renderer=filter.GetComponent<MeshRenderer>();
            Require(filter.sharedMesh!=null&&renderer.sharedMaterials.All(m=>m!=null&&m.mainTexture!=null),"live modular bindings "+filter.name);
            bindings.Add(filter.transform.root.name+"/"+filter.name+" mesh="+AssetDatabase.GetAssetPath(filter.sharedMesh)+" vertices="+filter.sharedMesh.vertexCount+" sorting="+renderer.sortingLayerName+":"+renderer.sortingOrder+" materials="+string.Join(";",renderer.sharedMaterials.Select(m=>AssetDatabase.GetAssetPath(m)+" -> "+AssetDatabase.GetAssetPath(m.mainTexture))));
        }
        File.WriteAllLines(Dir+"runtime-bindings.txt",bindings);
        label="native-surfaces-aim-lead";foreach(var d in Settle(At(shop,-5.25f,-.5f)))yield return d;Call("BeginRecording",label);
        Note("ART VISUAL FIXTURE: initial relocation; subsequent WASD and mouse aim use production movement/camera with unchanged player scale.");
        Capture("art-station-west-wall");yield return .2f;
        int panIndex=0;
        foreach(var point in new[]{new Vector2(-5.25f,1.5f),new Vector2(-4.75f,3.25f),new Vector2(-5.25f,1.5f),new Vector2(-5.25f,-.5f)})
        {Set("desiredAim",new Vector2(point.y>1?479:0,point.y>1?269:0));foreach(var d in Navigate(At(shop,point.x,point.y),5))yield return d;Capture("art-pan-"+(panIndex++)+"-"+point.x+"-"+point.y);yield return .2f;}
        foreach(var d in Settle(shop.PortalArrivalPoint.position))yield return d;
        foreach(var p in new[]{new Vector2(0,0),new Vector2(479,0),new Vector2(479,269),new Vector2(0,269)})
        {Set("desiredAim",p);yield return 1;Capture("art-aim-"+p.x+"-"+p.y);yield return .2f;}
        Set("desiredAim",new Vector2(240,135));yield return 1;Capture("art-neutral-shield");yield return .2f;
        shop.TakeDamage(1);Note("STATE FIXTURE shield damage for Warning visuals");yield return .4f;Capture("art-warning-shield");yield return .2f;
        ShopStructure.SetGlobalHostile();Note("STATE FIXTURE hostile intact shield; live turrets/drones remain enabled");yield return 1;Capture("art-hostile-shield");yield return .2f;
        shop.TakeDamage(shop.CurrentShield);Note("STATE FIXTURE shield break for independent state art");yield return .5f;Capture("art-hostile-broken-shield");yield return .2f;
        StopInput();Call("EndRecording");
    }
    static IEnumerable<float> BlockoutStation()
    {
        label="station-approach-service";var shop=Object.FindFirstObjectByType<ShopStructure>();Require(shop!=null,"preview generator placed station through production placement search");
        Require(shop.transform.Find("BlockoutGeometry")!=null,"runtime station contains the saved modular compound");
        Require(shop.GetComponentsInChildren<MeshFilter>().All(m=>m.sharedMesh!=null),"runtime preview deck/wall meshes are bound");
        Note("COMPOUND scene="+shop.gameObject.scene.path+"; primary and fallback source paths are recorded separately; reservation/neutral zone unchanged");
        Note("STATION neutral bounds="+shop.GetComponentInChildren<ShopNeutralZone2D>().GetComponent<Collider2D>().bounds+
            " service="+BaseStationBlockout.Ref<BoxCollider2D>(shop,"serviceArea").bounds+" hull="+shop.transform.Find("Visual").GetComponent<SpriteRenderer>().bounds);
        Note("PLAYER colliders "+string.Join("; ",Player.GetComponentsInChildren<Collider2D>().Select(c=>c.GetType().Name+" "+c.bounds.size+" trigger="+c.isTrigger)));
        foreach(var d in Settle(At(shop,-3.5f,-4.25f)))yield return d;Call("BeginRecording",label);Capture("station-arrival");yield return .2f;
        foreach(var d in Navigate(At(shop,-2,-3.5f),5))yield return d;
        foreach(var d in Navigate(shop.PortalArrivalPoint.position,5))yield return d;
        Note("ARRIVAL contact colliders="+string.Join(";",Physics2D.OverlapCircleAll(shop.PortalArrivalPoint.position,.18f).Where(c=>!c.isTrigger&&c.GetComponentInParent<PlayerHealth>()==null).Select(c=>c.name)));
        Observed(shop.CanUseService(Player.gameObject),"normal southwest approach reaches service without parking alignment");Capture("station-service");yield return .2f;
        var ui=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        Observed(!ui.IsOpen,"portal/service arrival alone does not open UI");
        foreach(var d in Steps("PressInteract"))yield return d;Observed(ui.IsOpen,"normal F opens production trade UI");Capture("station-trade");yield return .2f;
        if(ui.IsOpen)
        {
            ShopRunBridge.AddCredits(200);Player.TakeDamage(1);Note("TRANSACTION FIXTURE 200 credits and 1 damage; production prices/loadout unchanged");
            ShopRunBridge.TryGetCredits(out int before);
            foreach(var d in Steps("ClickUi",(Button)Get(ui,"repairButton")))yield return d;
            foreach(var d in Steps("ClickUi",(Button)Get(ui,"buyButton")))yield return d;
            ShopRunBridge.TryGetCredits(out int after);Observed(before-after==shop.RepairCost,"real repair UI spends production cost");
            foreach(var d in Steps("ClickUi",(Button)Get(ui,"maintenanceTabButton")))yield return d;
            var maintenance=(ShopMaintenanceBayUI)Get(ui,"maintenanceBayUI");Observed(maintenance.IsOpen,"real pointer opens production maintenance");Capture("station-maintenance");yield return .2f;
            foreach(var d in Steps("ClickUi",(Button)Get(maintenance,"exitButton")))yield return d;
            foreach(var d in Steps("ClickUi",(Button)Get(ui,"exitButton")))yield return d;
        }
        foreach(var d in Navigate(At(shop,2,-3.5f),5))yield return d;
        foreach(var d in Navigate(At(shop,3.5f,-4.25f),5))yield return d;
        Observed(!shop.CanUseService(Player.gameObject)&&!GameplayPauseManager.IsPaused,"normal southeast departure releases service");Capture("station-departure");yield return .2f;Call("EndRecording");
        label="station-warning-defense";foreach(var d in Settle(shop.PortalArrivalPoint.position))yield return d;Call("BeginRecording",label);
        aim=shop.transform.Find("Visual");firing=true;yield return .12f;StopInput();yield return .7f;
        Note("NORMAL SHOTS station state="+shop.CurrentState+" shield="+shop.CurrentShield);Capture("station-warning-shots");yield return .2f;
        shop.TakeDamage(1);Note("STATE FIXTURE ensures recoverable Warning through authority");yield return .3f;
        Observed(shop.CanUseService(Player.gameObject),"Warning permits service");Capture("station-warning");yield return 6.5f;
        Observed(shop.CurrentState==ShopStructureState.Neutral,"Warning recovers normally");
        foreach(var d in Steps("PressInteract"))yield return d;float shield=shop.CurrentShield;ShopStructure.SetGlobalHostile();
        Note("STATE FIXTURE shared hostility with intact shield; production drone/turret response remains active");yield return .2f;
        Observed(!ui.IsOpen&&!GameplayPauseManager.IsPaused&&shop.CurrentShield==shield,"hostility closes session without shield break");Capture("station-hostile-intact");yield return 2.5f;
        Note("DEFENSE runtime turrets="+shop.GetComponentsInChildren<BaseTurretController>().Length+" HP="+Player.CurrentHp);Capture("station-defense-arrival");yield return .2f;
        var power=shop.GetComponentsInChildren<FieldBaseSecurityNode>().First();power.ForceDisable(false);Note("STATE FIXTURE power group disabled; preserve other group and all four barrier owners");yield return .5f;
        Capture("station-one-power-group-off");yield return .2f;Call("EndRecording");
    }
    static IEnumerable<float> BlockoutTrade()
    {
        label="trade-purchase-fixture";var shop=Object.FindFirstObjectByType<ShopStructure>();
        foreach(var d in Settle(shop.PortalArrivalPoint.position))yield return d;Call("BeginRecording",label);
        var pickup=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup_Scrab.prefab"),shop.PortalArrivalPoint.position+new Vector3(-1.25f,.65f),Quaternion.identity);
        pickup.GetComponent<RewardPickup>().InitializeOwnedCurrency(CurrencyType.ScrapParts,1,Vector2.zero,5);
        Note("VISUAL FIXTURE production pickup over service paint with existing five-second collection delay");yield return .5f;Capture("station-native-pickup");yield return .2f;Object.Destroy(pickup);
        var offered=shop.StockController.RollReinforcementChoices().First();int cost=shop.StockController.GetReinforcementCost(offered);
        ShopRunBridge.AddCredits(cost);Note("TRANSACTION FIXTURE grants exactly one offered active-equipment price; purchase uses production UI/stock/maintenance authority");
        foreach(var d in Steps("PressInteract"))yield return d;yield return .5f;
        var ui=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        var original=Player.GetComponent<PlayerReinforcementController>().EquippedDefinition;ShopRunBridge.TryGetCredits(out int before);
        foreach(var d in Steps("ClickUi",((Button[])Get(ui,"reinforcementButtons"))[0]))yield return d;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"buyButton")))yield return d;yield return .5f;
        ShopRunBridge.TryGetCredits(out int after);
        Observed(before-after==cost&&shop.StockController.WasReinforcementPurchased(offered)&&Player.GetComponent<PlayerReinforcementController>().EquippedDefinition==offered,"real stock card and Buy input spend exact cost and equip "+offered.EquipmentId);
        Observed(shop.ActiveMaintenanceBay.GetAt(0)==original,"stock purchase preserves previous active equipment in maintenance storage");
        Capture("station-equipment-purchased");yield return .2f;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"exitButton")))yield return d;Call("EndRecording");
    }
    static IEnumerable<float> BlockoutBase(FieldBaseController owner)
    {
        label="base-"+(BaseStationBlockout.Refs<Transform>(owner,"defenderZoneAnchors").Length==4?"A":"B");
        Note("PREVIEW "+label+" root="+owner.transform.position+" guards="+owner.GetComponentsInChildren<EnemyRoleController>().Length+" turrets="+owner.GetComponentsInChildren<BaseTurretController>().Length);
        Note("BOUNDS "+BaseStationBlockout.Ref<Collider2D>(owner,"baseBoundsCollider").bounds+" turret entryEligible="+owner.CanExteriorTurretTargetPlayer(At(owner,0,-7))+" exteriorEligible="+owner.CanExteriorTurretTargetPlayer(At(owner,0,-12)));
        foreach(var d in Settle(At(owner,0,-7)))yield return d;Call("BeginRecording",label);Capture(label+"-south-entry");yield return .2f;
        foreach(var d in Navigate(At(owner,0,-4.4f),6))yield return d;
        var node=owner.GetComponentInChildren<FieldBaseSecurityNode>();
        Note("SECURITY colliders "+string.Join("; ",node.GetComponentsInChildren<Collider2D>().Select(c=>c.name+" "+c.bounds+" trigger="+c.isTrigger)));
        Capture(label+"-security-online");yield return .2f;
        Keys(Key.F);double limit=EditorApplication.timeSinceStartup+5;
        while(!node.IsDisabled&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .05f;
        StopInput();Observed(node.IsDisabled,"normal south entry / F hold shuts down security "+label);
        if(Player.IsDead){Capture(label+"-death-entry");yield return .3f;Call("EndRecording");foreach(var d in BlockoutDeathResult())yield return d;yield break;}
        if(!node.IsDisabled){node.ForceDisable(false);Note("SEPARATE FIXTURE force-disables security after retained failed normal input attempt");}
        yield return .5f;Capture(label+"-security-offline");yield return .2f;
        Observed(owner.GetComponentsInChildren<BaseTurretController>().All(t=>!t.PoweredOn),"shutdown disables existing turret roster "+label);
        Observed(owner.GetComponentsInChildren<EnemyRoleController>().Any(g=>g.RoleType==EnemyRoleType.Defender&&!g.GetComponent<EnemyHealth>().IsDead),"surviving guards retained "+label);
        foreach(var d in Navigate(At(owner,-2.3f,-1.5f),5))yield return d;
        foreach(var d in Navigate(At(owner,-3.5f,.8f),5))yield return d;
        Observed(Vector2.Distance(Player.transform.position,At(owner,-3.5f,.8f))<.4f,"storage branch reachable after shutdown "+label);Capture(label+"-storage-branch");yield return .2f;
        foreach(var d in Navigate(At(owner,0,-1),5))yield return d;
        foreach(var d in Navigate(At(owner,3.5f,.7f),5))yield return d;
        Observed(Vector2.Distance(Player.transform.position,At(owner,3.5f,.7f))<.4f,"rescue branch reachable after shutdown "+label);Capture(label+"-rescue-branch");yield return .2f;
        if(Player.IsDead){Capture(label+"-death-branches");yield return .3f;Call("EndRecording");foreach(var d in BlockoutDeathResult())yield return d;yield break;}
        var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");var npc=(FieldNpcObjective)Get(owner,"captiveNpc");
        var npcBefore=npc.transform.position;aim=prison.transform;firing=true;limit=EditorApplication.timeSinceStartup+10;
        while(!prison.IsDead&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .05f;
        StopInput();Observed(prison.IsDead,"normal MG shots destroy vulnerable prison "+label);Capture(label+"-rescue-start");yield return .5f;
        Note("NPC movement "+npcBefore+" -> "+npc.transform.position+" locked="+!Player.GetComponent<PlayerController2D>().ControlEnabled);Capture(label+"-npc-moving");yield return 2.4f;
        Observed(owner.IsPortalSpawned,"existing NPC sequence prepares actual portal "+label);Capture(label+"-portal");yield return .2f;
        if(owner.IsPortalSpawned&&!Player.IsDead)
        {
            var portal=((GameObject)Get(owner,"activePortal")).GetComponent<FieldBaseTransferPortal>();
            foreach(var d in Navigate(portal.transform.position+Vector3.down*.55f,5))yield return d;
            foreach(var d in Steps("PressInteract"))yield return d;yield return 1.5f;
            Observed(Vector2.Distance(Player.transform.position,portal.DestinationPoint.position)<.7f,"normal portal use arrives at generated station "+label);Capture(label+"-station-arrival");yield return .2f;
        }
        Note("RESCUE existing input-lock damage is not corrected by blockout; final HP="+Player.CurrentHp);Call("EndRecording");
        if(Player.IsDead)foreach(var d in BlockoutDeathResult())yield return d;
    }
    static IEnumerable<float> BlockoutDeathResult()
    {
        label+="-death-result";Call("BeginRecording",label);StopInput();yield return 4;
        Capture(label);yield return .2f;
        var result=Object.FindFirstObjectByType<RunResultPanelUI>(FindObjectsInactive.Include);
        foreach(var d in Steps("ClickUi",(Button)Get(result,"continueButton")))yield return d;
        foreach(var d in Steps("Scene","Settlement"))yield return d;
        Note("NORMAL DEATH result continued through production button before independent next fixture");Call("EndRecording");
    }
    static IEnumerable<float> BlockoutDestinations()
    {
        label="destination-state-fixtures";var owner=PreviewBase(true);var shop=Object.FindFirstObjectByType<ShopStructure>();
        foreach(var d in Settle(At(owner,0,-16)))yield return d;Call("BeginRecording",label);
        owner.ConfigurePortalDestination(null,Vector2.zero);Observed(owner.PortalAvailability==FieldBasePortalAvailability.MissingStation,"missing destination before rescue");
        owner.ConfigurePortalDestination(shop.PortalArrivalPoint,Vector2.zero);shop.gameObject.SetActive(false);
        Observed(owner.PortalAvailability==FieldBasePortalAvailability.MissingStation,"inactive destination before rescue");shop.gameObject.SetActive(true);
        owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
        var npc=(FieldNpcObjective)Get(owner,"captiveNpc");var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");var initial=npc.transform.position;
        prison.TakeDamage(999);Note("RESCUE FIXTURE production prison destruction; player outside guard range; no health/invulnerability/equipment assistance");
        GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),npc.transform.position,true);
        yield return .5f;Capture("fixture-npc-moving");Note("NPC positions "+initial+" -> "+npc.transform.position);yield return .2f;
        shop.gameObject.SetActive(false);yield return 4;
        Observed(!owner.IsPortalSpawned&&Player.GetComponent<PlayerController2D>().ControlEnabled,"inactive station during preparation rejects portal and releases input");Capture("fixture-inactive-preparation");yield return .2f;
        shop.gameObject.SetActive(true);owner.TryActivatePortal(Player.gameObject);double until=EditorApplication.timeSinceStartup+8;
        while(!owner.IsPortalSpawned&&EditorApplication.timeSinceStartup<until)yield return .1f;
        Observed(owner.IsPortalSpawned,"recovered station prepares portal via existing console");Capture("fixture-portal-prepared");yield return .2f;
        if(owner.IsPortalSpawned)
        {
            var portal=((GameObject)Get(owner,"activePortal")).GetComponent<FieldBaseTransferPortal>();
            foreach(string state in new[]{"inactive","missing","hostile"})
            {
                if(state=="inactive")shop.gameObject.SetActive(false);
                if(state=="missing")portal.ConfigureDestination(null,Vector2.zero);
                if(state=="hostile")ShopStructure.SetGlobalHostile();
                Vector3 before=Player.transform.position;portal.Interact(Player.gameObject);yield return .2f;
                Observed(portal.Availability!=FieldBasePortalAvailability.Available&&Vector2.Distance(before,Player.transform.position)<.05f,state+" invalidation after preparation prevents transfer");
                Capture("fixture-prepared-"+state);yield return .2f;
                shop.gameObject.SetActive(true);ShopStructure.ResetGlobalHostility(true);portal.ConfigureDestination(shop.PortalArrivalPoint,Vector2.zero);
            }
            shop.TakeDamage(1);GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);
            portal.Interact(Player.gameObject);Note("PORTAL USE FIXTURE invokes real Interact remotely to isolate arrival from surviving guards");yield return 1.5f;
            Observed(Vector2.Distance(Player.transform.position,shop.PortalArrivalPoint.position)<.2f,"actual Warning station portal arrival remains clear");
            Capture("fixture-portal-arrival-native");yield return .2f;
            foreach(var d in Navigate(At(shop,2,-3.5f),5))yield return d;
            Observed(Vector2.Distance(Player.transform.position,At(shop,2,-3.5f))<.4f,"normal movement leaves real portal arrival");
            shop.TakeDamage(shop.CurrentShield);shop.TakeDamage(shop.CurrentBodyHp);Vector3 old=Player.transform.position;portal.Interact(Player.gameObject);yield return .2f;
            Observed(portal.Availability==FieldBasePortalAvailability.DestroyedStation&&Vector2.Distance(old,Player.transform.position)<.05f,"destroyed station after preparation prevents transfer");Capture("fixture-destroyed-destination");yield return .2f;
        }
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);Call("EndRecording");
    }
    static IEnumerable<float> BlockoutGeometry(FieldBaseController owner)
    {
        label="geometry-"+(BaseStationBlockout.Refs<Transform>(owner,"defenderZoneAnchors").Length==4?"A":"B");
        foreach(var d in Settle(At(owner,0,-16)))yield return d;Call("BeginRecording",label);
        Note("GEOMETRY FIXTURE production MG projectile prefab/definition launched at copied wall and gate; player remains outside guard range");
        var definition=AssetDatabase.LoadAssetAtPath<ProjectileDefinition>("Assets/02_Scripts/Config/ProjectileDefinition/Projectile_MachineGun.asset");
        var wall=owner.transform.Find("BlockoutGeometry/base_wall_01").GetComponent<BoxCollider2D>();
        foreach(bool corner in new[]{false,true})
        {
            Vector3 start=new Vector3(corner?wall.bounds.max.x-.08f:wall.bounds.center.x,wall.bounds.min.y-.8f);
            var shot=Object.Instantiate(definition.ProjectilePrefab,start,Quaternion.identity).GetComponent<Bullet>();shot.Initialize(Vector2.up,ProjectileOwner.Player,definition);
            GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),wall.bounds.center,true);
            yield return .8f/definition.Speed+.08f;
            Observed(shot==null||!shot.gameObject.activeInHierarchy,"actual MG projectile blocked by "+(corner?"wall corner ":"wall face ")+label);
            if(shot!=null&&shot.gameObject.activeInHierarchy)Object.Destroy(shot.gameObject);
        }
        var gate=BaseStationBlockout.Refs<FieldBaseLaserGate>(owner,"perimeterGates")[0];var gateBox=BaseStationBlockout.Ref<Collider2D>(gate,"blockingCollider");
        foreach(bool offline in new[]{false,true})
        {
            if(offline)owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
            Vector3 start=gate.transform.position+Vector3.left*.8f;var shot=Object.Instantiate(definition.ProjectilePrefab,start,Quaternion.identity).GetComponent<Bullet>();shot.Initialize(Vector2.right,ProjectileOwner.Player,definition);
            GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),gate.transform.position,true);yield return .8f/definition.Speed+.035f;
            bool alive=shot!=null&&shot.gameObject.activeInHierarchy;
            Observed(offline?alive&&shot.transform.position.x>gate.transform.position.x:!alive,"actual MG projectile "+(offline?"crosses open gate ":"stops at closed gate ")+label);
            Observed(gate.IsOpen==offline&&gateBox.enabled!=offline,"gate state and physical blocker agree "+label+" offline="+offline);
            Capture(label+(offline?"-gate-open":"-gate-closed"));yield return .2f;if(shot!=null&&shot.gameObject.activeInHierarchy)Object.Destroy(shot.gameObject);
        }
        // Use the production player's maximum collider AABB, not a route centerline.
        var size=Player.GetComponentsInChildren<Collider2D>().Select(c=>(Vector2)c.bounds.size).Aggregate(Vector2.zero,Vector2.Max);
        foreach(var segment in new[]{new[]{new Vector2(0,-7),new Vector2(0,-4.4f)},new[]{new Vector2(-2.3f,-1.5f),new Vector2(-3.5f,.8f)},new[]{new Vector2(0,-1),new Vector2(3.5f,.7f)}})
        {
            Vector2 from=(Vector2)owner.transform.position+segment[0],to=(Vector2)owner.transform.position+segment[1];
            var hits=Physics2D.BoxCastAll(from,size,0,(to-from).normalized,Vector2.Distance(from,to)).Where(h=>h.collider!=null&&!h.collider.isTrigger&&h.collider.transform.IsChildOf(owner.transform)&&h.collider.GetComponentInParent<EnemyBaseAI>()==null).ToArray();
            Note("PLAYER EXTENT SWEEP "+label+" "+segment[0]+" -> "+segment[1]+" size="+size+" fixed blockers="+string.Join(";",hits.Select(h=>h.collider.name)));
        }
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);Call("EndRecording");
    }
    static IEnumerable<float> BlockoutCargo(FieldBaseController owner)
    {
        var routes=owner.GetComponentsInChildren<FieldBaseCargoRoute2D>();
        foreach(bool offline in new[]{false,true})
        {
            if(offline){owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);Note("STATE FIXTURE security shutdown for route comparison");}
            foreach(var route in routes)foreach(var d in CargoBatch(owner,new[]{route},offline?"offline":"online"))yield return d;
        }
        foreach(var d in CargoBatch(owner,routes,"concurrent-offline"))yield return d;
        foreach(var d in CargoBatch(owner,routes,"shared-apron"))yield return d;
    }
    static IEnumerable<float> CargoBatch(FieldBaseController owner,FieldBaseCargoRoute2D[] routes,string state)
    {
        label="cargo-"+(BaseStationBlockout.Refs<Transform>(owner,"defenderZoneAnchors").Length==4?"A":"B")+"-"+state+"-"+string.Join("+",routes.Select(r=>r.name));
        foreach(var d in Settle(At(owner,0,-16)))yield return d;
        var actors=new List<EnemyRoleController>();var deposited=new HashSet<EnemyRoleController>();var departed=new HashSet<EnemyRoleController>();
        int before=owner.GetComponentInChildren<FieldBaseResourceChest>().StoredWeight;
        foreach(var route in routes)
        {
            var prefab=EnemyRosterAudit.Definitions.Single(d=>d.EnemyId=="rival_harvester").EnemyPrefab;
            bool apron=state=="shared-apron";bool left=route.GetEntryPosition().x<owner.transform.position.x;
            Vector2 outside=apron?(Vector2)owner.ResourceDepositPoint.position+(left?Vector2.left:Vector2.right)*2:
                route.GetEntryPosition()+(left?Vector2.left:Vector2.right)*1.5f;
            var actor=Object.Instantiate(prefab,outside,Quaternion.identity);actor.name="PreviewCargo-"+route.name;
            var role=actor.GetComponent<EnemyRoleController>();var ai=actor.GetComponent<EnemyBaseAI>();
            role.ConfigureAsRivalHarvester(Object.FindFirstObjectByType<ExpeditionMapGenerator>().MapBounds);role.SetHomeBase(owner);
            actor.GetComponent<EnemyRoleSimulationGate>().ForceActive(90);role.CargoHold.Add(CurrencyType.ScrapParts,apron?1:6);ai.SetTarget(Player.transform);Invoke(role,"BeginEscape",ai);actors.Add(role);
            if(apron){Field(role,"activeCargoRoute",route);Field(role,"cargoRouteWaypointIndex",3);Field(role,"currentPhase",EnemyRolePhase.Fleeing);Note("SHARED APRON FIXTURE seeded Fleeing/final-waypoint progress and opposite two-unit approach positions; one scrap each; production irreversible deposit slot, AI, physical collision and exit retained");}
            Note("CARGO FIXTURE seeded scrap="+(apron?1:6)+"; production AI/collision/route selection/return. "+route.name+" colliders="+string.Join(";",actor.GetComponentsInChildren<Collider2D>().Select(c=>c.GetType().Name+":"+c.bounds.size+" trigger="+c.isTrigger))+" enemySelfIgnore="+Physics2D.GetIgnoreLayerCollision(actor.layer,actor.layer));
        }
        Call("BeginRecording",label);double deadline=EditorApplication.timeSinceStartup+45;float closest=float.MaxValue;
        while(departed.Count<actors.Count&&EditorApplication.timeSinceStartup<deadline)
        {
            foreach(var actor in actors.Where(a=>a!=null))
            {
                if(!actor.CargoHold.HasCargo)deposited.Add(actor);
                if(deposited.Contains(actor)&&!(bool)Get(actor,"returningCargoToBase")&&!(bool)Get(actor,"leavingCargoBase"))departed.Add(actor);
                Vector3 p=actor.transform.position-owner.transform.position;
                cargoMotion.Add(label+","+Time.realtimeSinceStartupAsDouble+","+actor.name+","+p.x+","+p.y+","+Get(actor,"cargoRouteWaypointIndex")+","+Get(actor,"returningCargoToBase")+","+Get(actor,"leavingCargoBase")+","+actor.CargoHold.HasCargo+","+actor.CurrentPhase);
            }
            var active=actors.FirstOrDefault(a=>a!=null&&!departed.Contains(a))??actors.First();
            GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),active.transform.position,true);
            if(actors.Count==2)closest=Mathf.Min(closest,Vector2.Distance(actors[0].transform.position,actors[1].transform.position));
            File.WriteAllLines(Dir+"cargo-motion.csv",cargoMotion);yield return .15f;
        }
        Capture(label+"-end");yield return .2f;
        Observed(deposited.Count==actors.Count,"all actors deposit "+label);Observed(departed.Count==actors.Count,"all actors turn and reverse-depart "+label);
        Note("CARGO RESULT storage "+before+" -> "+owner.GetComponentInChildren<FieldBaseResourceChest>().StoredWeight+" concurrent nearest center distance="+closest);
        foreach(var actor in actors)if(actor!=null)Object.Destroy(actor.gameObject);
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);Call("EndRecording");
    }
}
