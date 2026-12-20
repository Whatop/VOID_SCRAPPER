using System.Collections.Generic;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class BaseStationInteractionTests
{
    const string ShopPath = "Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab";
    readonly List<GameObject> objects = new List<GameObject>();
    GameObject Track(GameObject go) { objects.Add(go); return go; }
    static object Get(object owner, string name) => EnemyRosterRenderProbe.Get<object>(owner, name);
    static void Set(object owner, string name, object value) => EnemyRosterRenderProbe.Set(owner, name, value);
    static object Call(object owner, string name, params object[] args) => EnemyRosterRenderProbe.Call(owner, name, args);
    ShopStructure Shop()
    {
        var shop = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ShopPath))).GetComponent<ShopStructure>();
        Call(shop,"Awake"); shop.ResetShop(); return shop;
    }
    [TearDown] public void Cleanup()
    {
        foreach (var go in objects) if (go != null) Object.DestroyImmediate(go);
        objects.Clear(); ShopStructure.ResetGlobalHostility(false);
    }
    [Test] public void StationBodyDoesNotOfferService()
    {
        var shop = Shop(); var player = Track(new GameObject("Player"));
        player.transform.position = shop.transform.position;
        Assert.That(shop.CanInteract(player), Is.False, "Body and rear access must not bypass the front service area");
    }
    [Test] public void LocalPlaceholderCannotTransferPlayer()
    {
        var root = Track(new GameObject("Portal")); root.AddComponent<CircleCollider2D>();
        var portal = root.AddComponent<FieldBaseTransferPortal>();
        var placeholder = Track(new GameObject("Base local placeholder"));
        var player = Track(new GameObject("Player"));
        portal.ConfigureDestination(placeholder.transform, Vector2.zero);
        placeholder.transform.position = Vector3.right * 10;
        Assert.That(portal.Availability, Is.EqualTo(FieldBasePortalAvailability.MissingStation));
        portal.Interact(player);
        Assert.That(player.transform.position, Is.EqualTo(Vector3.zero));
    }

    [TestCase(-1.49f, .99f, true)] [TestCase(1.49f, -.99f, true)]
    [TestCase(1.51f, 0, false)] [TestCase(0, -1.01f, false)]
    public void FrontBoundaryMatchesAuthoredMarking(float x, float y, bool eligible)
    {
        var shop = Shop(); var player = Track(new GameObject("Player"));
        player.transform.position = shop.PortalArrivalPoint.position + new Vector3(x,y);
        Assert.That(shop.CanUseService(player), Is.EqualTo(eligible));
        var area = (BoxCollider2D)Get(shop, "serviceArea");
        Assert.That(area.excludeLayers.value, Is.EqualTo(-1), "A service query must not absorb or deal projectile damage");
        Assert.That(area.GetComponent<SpriteRenderer>().bounds.size.x, Is.EqualTo(3).Within(.001f));
        Assert.That(area.GetComponent<SpriteRenderer>().bounds.size.y, Is.EqualTo(2).Within(.001f));
    }

    [Test] public void WarningAllowsServiceAndPortalButHostilityAndDeathRejectBoth()
    {
        var shop = Shop(); var player = Track(new GameObject("Player"));
        player.transform.position = shop.PortalArrivalPoint.position;
        typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop, ShopStructureState.Warning);
        Assert.That(shop.CanUseService(player), Is.True);
        Assert.That(FieldBaseTransferPortal.Evaluate(shop, shop.PortalArrivalPoint), Is.EqualTo(FieldBasePortalAvailability.Available));
        ShopStructure.SetGlobalHostile();
        Assert.That(shop.CanUseService(player), Is.False);
        Assert.That(FieldBaseTransferPortal.Evaluate(shop, shop.PortalArrivalPoint), Is.EqualTo(FieldBasePortalAvailability.HostileStation));
        typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop, ShopStructureState.Dead);
        Assert.That(shop.CanUseService(player), Is.False);
        Assert.That(FieldBaseTransferPortal.Evaluate(shop, shop.PortalArrivalPoint), Is.EqualTo(FieldBasePortalAvailability.DestroyedStation));
    }

    [Test] public void PortalRechecksBoundStationAndResetsVelocityWithoutOpeningService()
    {
        var shop = Shop(); var other = Shop(); other.transform.position += Vector3.right * 20;
        var portalRoot = Track(new GameObject("Portal")); portalRoot.AddComponent<CircleCollider2D>();
        var portal = portalRoot.AddComponent<FieldBaseTransferPortal>();
        var player = Track(new GameObject("Player")); var rb = player.AddComponent<Rigidbody2D>();
        portal.ConfigureDestination(shop.PortalArrivalPoint, Vector2.zero);
        typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop, ShopStructureState.Dead);
        portal.Interact(player); Assert.That(rb.position, Is.EqualTo(Vector2.zero));
        Assert.That(portal.DestinationPoint, Is.SameAs(shop.PortalArrivalPoint));
        typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop, ShopStructureState.Neutral);
        rb.linearVelocity = Vector2.one * 3; portal.Interact(player);
        Assert.That(Vector2.Distance(rb.position, shop.PortalArrivalPoint.position), Is.LessThan(.001f));
        Assert.That(rb.linearVelocity, Is.EqualTo(Vector2.zero));
    }

    [Test] public void BaseDoesNotRetargetDeadBindingAndCompletionIsExactOnce()
    {
        var shop = Shop(); var other = Shop();
        var owner = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(EnemyRosterAuthoring.BaseA))).GetComponent<FieldBaseController>();
        owner.ConfigurePortalDestination(shop.PortalArrivalPoint, Vector2.zero);
        typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop, ShopStructureState.Dead);
        Assert.That(owner.PortalAvailability, Is.EqualTo(FieldBasePortalAvailability.DestroyedStation));
        Assert.That(Call(owner,"SpawnOrRefreshPortal"), Is.False);
        Assert.That(Get(owner,"shopPortalDestinationPoint"), Is.SameAs(shop.PortalArrivalPoint));
        int completed = 0; owner.ObjectiveCompleted += _ => completed++;
        Call(owner,"ResolveSecurityOffline"); Call(owner,"ResolveSecurityOffline");
        Assert.That(completed, Is.EqualTo(1));
        Set(owner,"autoCreatePortalAfterNpcRescue",false);
        var npc=(FieldNpcObjective)Get(owner,"captiveNpc"); int rescued=0; npc.CaptivityReleased+= _ => rescued++;
        Call(owner,"ResolveNpcRescue"); Call(owner,"ResolveNpcRescue");
        Assert.That(rescued, Is.EqualTo(1)); Assert.That(owner.IsPortalSpawned, Is.False);
    }

    [Test] public void InterruptedPreparationReleasesOnlyItsOwnInputLock()
    {
        var player=Track(new GameObject("Player")); player.AddComponent<Rigidbody2D>();
        var controller=player.AddComponent<PlayerController2D>(); var externalOwner=new object();
        controller.SetExternalControlLocked(externalOwner,true);
        var owner=Track(new GameObject("Base")).AddComponent<FieldBaseController>();
        var routine=(IEnumerator)Call(owner,"PortalActivationRoutine",player);
        Assert.That(routine.MoveNext(),Is.True);
        Call(owner,"OnDisable");
        Assert.That(controller.ControlEnabled,Is.False,"Do not remove another owner's lock");
        controller.SetExternalControlLocked(externalOwner,false);
        Assert.That(controller.ControlEnabled,Is.True);
        Assert.That(Get(owner,"portalActivationRunning"),Is.False);
    }

    [Test] public void FullStationStockRejectsBodySideAndNullSessionBypassesBeforeSpending()
    {
        var shop=Shop(); var player=Track(new GameObject("Player")); player.transform.position=shop.transform.position;
        Assert.That(shop.TryBuyRepair(player),Is.False);
        Assert.That(shop.StockController.TryBuyTrait(shop,null,player),Is.False);
        Assert.That(shop.StockController.TryBuyReinforcement(shop,null,player),Is.False);
        player.transform.position=shop.PortalArrivalPoint.position;
        Assert.That(Call(shop.StockController,"CanUseFullStationStock",null,player),Is.False);
        Assert.That(Call(shop.StockController,"CanUseFullStationStock",shop,player),Is.True);
    }

    [TestCase("outside")] [TestCase("hostile")] [TestCase("dead")] [TestCase("area-disabled")]
    public void InvalidatedOpenSessionClosesAndPreservesOtherPauseOwners(string invalidation)
    {
        var shop=Shop();var player=Track(new GameObject("Player"));player.transform.position=shop.PortalArrivalPoint.position;
        var ui=Track(new GameObject("Trade UI")).AddComponent<ShopTradeUI>();
        Set(ui,"currentShop",shop);Set(ui,"currentPlayer",player);Set(ui,"isOpen",true);
        var pauses=Track(new GameObject("Test pause owner")).AddComponent<GameplayPauseManager>();
        var other=new object();pauses.PushPause(other);
        Call(ui,"RequestPause");Assert.That(pauses.PauseRequestCount,Is.EqualTo(2));
        if(invalidation=="outside")player.transform.position=shop.transform.position;
        else if(invalidation=="hostile")ShopStructure.SetGlobalHostile();
        else if(invalidation=="dead")typeof(ShopStructure).GetProperty("CurrentState").SetValue(shop,ShopStructureState.Dead);
        else ((BoxCollider2D)Get(shop,"serviceArea")).enabled=false;
        Call(ui,"Update");
        Assert.That(ui.IsOpen,Is.False);Assert.That(Get(ui,"currentShop"),Is.Null);
        Assert.That(pauses.PauseRequestCount,Is.EqualTo(1));pauses.PopPause(other);
    }

    [Test] public void PausedMaintenanceCannotMoveStoredItemAfterLeavingServiceArea()
    {
        var shop=Shop();var player=Track(new GameObject("Player"));player.transform.position=shop.transform.position;
        var ui=Track(new GameObject("Maintenance UI")).AddComponent<ShopMaintenanceBayUI>();
        var bay=shop.ActiveMaintenanceBay;
        var definition=AssetDatabase.FindAssets("t:ReinforcementDefinition");
        var item=AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(definition[0]));
        var before=bay.GetAt(0);var before1=bay.GetAt(1);
        Assert.That(before,Is.Null);Assert.That(before1,Is.Null);
        Assert.That(bay.TryStoreAt(0,item,-1),Is.True);
        try
        {
            Set(ui,"currentShop",shop);Set(ui,"currentPlayer",player);Set(ui,"currentBay",bay);
            Assert.That(ui.HandleSlotDrop(ShopMaintenanceBaySlotKind.Storage,0,ShopMaintenanceBaySlotKind.Storage,1),Is.False);
            Assert.That(bay.GetAt(0),Is.SameAs(item));Assert.That(bay.GetAt(1),Is.Null);
            player.transform.position=shop.PortalArrivalPoint.position;
            Assert.That(ui.HandleSlotDrop(ShopMaintenanceBaySlotKind.Storage,0,ShopMaintenanceBaySlotKind.Storage,1),Is.True);
            Assert.That(bay.GetAt(1),Is.SameAs(item));
        }
        finally {bay.RemoveAt(0,out _,out _);bay.RemoveAt(1,out _,out _);}
    }

    [Test] public void RemoteHostilityDoesNotSelectPhysicalShieldBreakArt()
    {
        var shop=Shop();var presentation=shop.GetComponent<ShopStatePresentation>();
        Call(presentation,"OnEnable");ShopStructure.SetGlobalHostile();Call(shop,"HandleGlobalHostilityChanged");
        var hull=(SpriteRenderer)Get(presentation,"hull");
        Assert.That(hull.sprite,Is.SameAs(Get(presentation,"hostileIntact")));
        Assert.That(shop.CurrentShield,Is.EqualTo(shop.MaxShield));
        Set(shop,"currentShield",0f);Call(presentation,"Refresh",shop);
        Assert.That(hull.sprite,Is.SameAs(Get(presentation,"shieldBroken")));
        Call(presentation,"OnDisable");
    }

    [Test] public void DisabledPortalRejectsAStaleInteractionEvenWithAnAvailableStation()
    {
        var shop=Shop();var player=Track(new GameObject("Player"));
        var root=Track(new GameObject("Portal"));root.AddComponent<CircleCollider2D>();
        var portal=root.AddComponent<FieldBaseTransferPortal>();portal.ConfigureDestination(shop.PortalArrivalPoint,Vector2.zero);
        root.SetActive(false);
        Assert.That(portal.CanInteract(player),Is.False);
        portal.Interact(player);Assert.That(player.transform.position,Is.EqualTo(Vector3.zero));
    }

    [Test] public void ServicePaintIsAboveStationDeckAndBelowCargoPickup()
    {
        var shop=Shop();var presentation=shop.GetComponent<ShopStatePresentation>();
        var hull=(SpriteRenderer)Get(presentation,"hull");
        var marking=(SpriteRenderer)Get(presentation,"serviceMarking");
        var pickup=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup_Scrab.prefab")
            .GetComponentInChildren<SpriteRenderer>();
        Assert.That(marking.sortingLayerID,Is.EqualTo(hull.sortingLayerID));
        Assert.That(marking.sortingLayerID,Is.EqualTo(pickup.sortingLayerID));
        Assert.That(marking.sortingOrder,Is.GreaterThan(hull.sortingOrder));
        Assert.That(marking.sortingOrder,Is.LessThan(pickup.sortingOrder));
    }
}
