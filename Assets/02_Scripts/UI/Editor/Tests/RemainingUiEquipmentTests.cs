using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class RemainingUiEquipmentTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Get(object o, string n) => o.GetType().GetField(n, Flags)?.GetValue(o);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, Flags).SetValue(o, v);
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Flags).Invoke(o, a);
    readonly List<GameObject> owned = new List<GameObject>();
    MouseCursorManager oldCursor;
    bool replacedCursor;
    GameObject Own(string name) { var g = new GameObject(name); owned.Add(g); return g; }
    [TearDown] public void Cleanup()
    {
        foreach (var g in owned) if (g != null) Object.DestroyImmediate(g);
        owned.Clear();
        if (replacedCursor) typeof(MouseCursorManager).GetProperty("Instance").SetValue(null, oldCursor);
        replacedCursor = false;
    }
    TraitPickup Pickup(Vector3 at)
    {
        var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/TraitPickup.prefab")); owned.Add(g); g.transform.position = at;
        var pickup = g.GetComponent<TraitPickup>();
        pickup.Initialize(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Common/01_shared_cargo_bay.asset"), 0);
        return pickup;
    }
    [Test] public void DisabledNearestPickupDoesNotMaskTheNextAvailableInteraction()
    {
        var player = Own("Interaction lifecycle player"); player.transform.position = Vector3.one * 10000;
        var interactor = player.AddComponent<PlayerInteractor>();
        var nearest = Pickup(player.transform.position + Vector3.right * .2f);
        var available = Pickup(player.transform.position + Vector3.right * .8f);
        Physics2D.SyncTransforms(); Call(interactor, "UpdateCurrentTarget");
        Assert.That(interactor.CurrentTarget, Is.SameAs(nearest));
        nearest.enabled = false; Call(interactor, "UpdateCurrentTarget");
        Assert.That(interactor.CurrentTarget, Is.SameAs(available), "Disabled components still expose colliders, but must not own F.");
    }
    MouseCursorManager CursorManager()
    {
        oldCursor = MouseCursorManager.Instance; replacedCursor = true;
        typeof(MouseCursorManager).GetProperty("Instance").SetValue(null, null);
        var g = Own("Cursor fixture"); g.SetActive(false); var manager = g.AddComponent<MouseCursorManager>();
        Set(manager, "dontDestroyOnLoad", false); Set(manager, "changeCursorByGameState", false); Call(manager, "Awake");
        manager.SetSceneDefaultCursor(GameCursorType.Crosshair, true); return manager;
    }
    MouseCursorTarget Target()
    {
        var g = Own("Cursor target fixture"); g.AddComponent<RectTransform>(); g.AddComponent<Button>();
        var t = g.AddComponent<MouseCursorTarget>(); Call(t, "Awake"); return t;
    }
    [Test] public void UnrelatedTargetDisableAndLateExitCannotResetCurrentHover()
    {
        var manager = CursorManager(); var first = Target(); var second = Target();
        first.OnPointerEnter(null); second.OnPointerEnter(null); first.OnPointerExit(null);
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Hover));
        Call(first, "OnDisable"); Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Hover));
        Call(second, "OnDisable"); Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Crosshair));
    }
    [Test] public void PressedControlBecomingUnavailableShowsDisabledAndRestoresOnRelease()
    {
        var manager = CursorManager(); var target = Target(); target.OnPointerEnter(null); target.OnPointerDown(null);
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Pressed));
        target.GetComponent<Button>().interactable = false; Call(target, "Update");
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Disabled));
        target.OnPointerUp(null); target.GetComponent<Button>().interactable = true; Call(target, "Update");
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Hover));
    }
    [Test] public void LoadingKeepsAuthorityAndRestoresAStillValidUiOwner()
    {
        var manager = CursorManager(); var target = Target(); target.OnPointerEnter(null);
        Call(manager, "ApplyCursorForGameState", GameState.ExpeditionLoading);
        Call(target, "Update"); Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Disabled));
        Call(manager, "ApplyCursorForGameState", GameState.Expedition);
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Hover));
    }
    [Test] public void PausedGameplayDoesNotRetainCombatCrosshair()
    {
        var manager = CursorManager();
        var pause = GameplayPauseManager.Instance;
        pause.PushPause(this, "Cursor regression fixture");
        try
        {
            Call(manager, "Update");
            typeof(MouseCursorManager).GetMethod("LateUpdate", Flags)?.Invoke(manager, null);
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Default));
        }
        finally { pause.PopPause(this); }
    }
    [TestCase(GameState.Tutorial)]
    [TestCase(GameState.Expedition)]
    [TestCase(GameState.BossBattle)]
    [TestCase(GameState.SettlementDefense)]
    [TestCase(GameState.FinalBossBattle)]
    public void CursorUsesCrosshairInExistingGameplayStates(GameState state)
    {
        var manager = CursorManager();
        Call(manager, "ApplyCursorForGameState", state);
        Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Crosshair));
    }
    [Test] public void WorldCursorFollowsOnlyTheCurrentFInteractionAndItsLifetime()
    {
        var player = Own("World cursor player"); player.transform.position = Vector3.one * 10000;
        var interactor = player.AddComponent<PlayerInteractor>();
        var nearest = Pickup(player.transform.position + Vector3.right * .3f);
        var other = Pickup(player.transform.position + Vector3.left * 1.2f);
        Physics2D.SyncTransforms(); Call(interactor, "UpdateCurrentTarget");
        bool Over(Vector3 point) => (bool)Call(interactor, "IsPointerOverCurrentTarget", (Vector2)point);
        Assert.That(Over(nearest.transform.position), Is.True);
        Assert.That(Over(other.transform.position), Is.False);
        Assert.That(interactor.CurrentTarget, Is.SameAs(nearest), "Hover cannot retarget F.");
        interactor.SetExternalInputLocked(this, true);
        Assert.That(Over(nearest.transform.position), Is.False);
        interactor.SetExternalInputLocked(this, false); Call(interactor, "UpdateCurrentTarget");
        nearest.enabled = false;
        Assert.That(Over(nearest.transform.position), Is.False);
        Call(interactor, "UpdateCurrentTarget");
        Assert.That(Over(other.transform.position), Is.True);
        Object.DestroyImmediate(other.gameObject);
        Assert.That(Over(player.transform.position), Is.False, "Destroyed selected pickup cannot retain a cursor.");
        nearest.enabled = true; Call(interactor, "UpdateCurrentTarget");
        nearest.transform.position += Vector3.right * 10; Physics2D.SyncTransforms(); Call(interactor, "UpdateCurrentTarget");
        Assert.That(Over(nearest.transform.position), Is.False, "Out-of-range pickup cannot advertise interaction.");
    }
    [Test] public void CursorUsesFrontmostGraphicAndRestoresAfterModalRemoval()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            Assert.Ignore("Requires rendered UI depth. The native cursor scenario separately checks actual overlap and modal input.");
        var previousEvents = EventSystem.current;
        var oldMouse = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var events = Own("Cursor event system").AddComponent<EventSystem>(); Call(events, "OnEnable"); EventSystem.current = events;
        try
        {
            var manager = CursorManager();
            var canvas = Own("Cursor overlap canvas").AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>(); Call(raycaster, "OnEnable");
            var lower = Target(); lower.transform.SetParent(canvas.transform, false); lower.gameObject.AddComponent<Image>();
            var upper = Target(); upper.transform.SetParent(canvas.transform, false); upper.gameObject.AddComponent<Image>();
            Set(lower, "hoverCursor", GameCursorType.Upgrade); Set(upper, "hoverCursor", GameCursorType.Launch);
            var dimmer = Own("Cursor modal backdrop").AddComponent<RectTransform>();
            dimmer.SetParent(canvas.transform, false); dimmer.gameObject.AddComponent<Image>(); dimmer.gameObject.SetActive(false);
            foreach (var rect in new[] { (RectTransform)lower.transform, (RectTransform)upper.transform, dimmer })
            { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
            Canvas.ForceUpdateCanvases();
            InputSystem.QueueDeltaStateEvent(mouse.position, new Vector2(Screen.width * .5f, Screen.height * .5f)); InputSystem.Update();
            void Refresh() => Call(manager, "LateUpdate");
            upper.OnPointerEnter(null); lower.OnPointerEnter(null); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Launch), "Later updates from an obscured target must not win.");
            upper.OnPointerDown(null); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Pressed));
            upper.GetComponent<Button>().interactable = false; Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Disabled));
            Call(manager, "ApplyCursorForGameState", GameState.ExpeditionLoading); lower.OnPointerEnter(null); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Disabled));
            Call(manager, "ApplyCursorForGameState", GameState.Expedition);
            dimmer.gameObject.SetActive(true); Canvas.ForceUpdateCanvases(); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Default), "Non-action modal background masks the underlying control.");
            dimmer.gameObject.SetActive(false); upper.gameObject.SetActive(false); Canvas.ForceUpdateCanvases(); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Upgrade));
            lower.gameObject.SetActive(false); Canvas.ForceUpdateCanvases(); Refresh();
            Assert.That(Get(manager, "currentCursorType"), Is.EqualTo(GameCursorType.Crosshair));
        }
        finally
        {
            Call(events, "OnDisable"); if (previousEvents != null) EventSystem.current = previousEvents;
            InputSystem.RemoveDevice(mouse); if (oldMouse != null && oldMouse.added) oldMouse.MakeCurrent();
        }
    }
    [Test] public void ApprovedIconsUseExactExportsAndKeepPickupCanvasSizeAcrossReuse()
    {
        var entries = EquipmentNpcArtAuthoring.ReadEntries().Where(e => e.catalog == "TraitCatalog_Main" && AssetDatabase.LoadAssetAtPath<TraitDefinition>(e.definition).IsManufacturableBlueprint).ToArray();
        Assert.That(entries.Length, Is.EqualTo(51));
        var pickup = Pickup(Vector3.one * 10000); var icon = (SpriteRenderer)Get(pickup, "iconRenderer");
        var collider = pickup.GetComponent<Collider2D>(); Vector3 rootScale = pickup.transform.localScale;
        Vector3 colliderSize = collider.bounds.size; Vector3 retainedScale = icon.transform.localScale;
        foreach (var entry in entries)
        {
            var trait = AssetDatabase.LoadAssetAtPath<TraitDefinition>(entry.definition);
            Assert.That(trait.TraitId, Is.EqualTo(entry.id)); Assert.That(AssetDatabase.GetAssetPath(trait.Icon), Is.EqualTo(entry.proposedImport));
            Assert.That(File.ReadAllBytes(entry.proposedImport), Is.EqualTo(File.ReadAllBytes(entry.export)));
            var importer = (TextureImporter)AssetImporter.GetAtPath(entry.proposedImport);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(entry.expectedImport.pixelsPerUnit)); Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False); Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            pickup.Initialize(trait, 0); pickup.Initialize(trait, 0);
            Assert.That(icon.sprite.bounds.size.x * icon.transform.localScale.x, Is.EqualTo(.64f).Within(.0001f), entry.id);
            Assert.That(pickup.transform.localScale, Is.EqualTo(rootScale)); Assert.That(collider.bounds.size, Is.EqualTo(colliderSize));
            var retained = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Common/01_shared_cargo_bay.asset");
            pickup.Initialize(retained, 0); Assert.That(icon.transform.localScale, Is.EqualTo(retainedScale));
        }
        pickup.Initialize(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset"), 0);
        Assert.That(icon.transform.localScale, Is.EqualTo(retainedScale), "The retained story icon keeps its authored footprint.");
    }
    [Test] public void RewardCardsKeepFullTextInBoundedScrollAtReadableSize()
    {
        var scene = AuthoredRuntimeFixture.Open("Expedition");
        try
        {
            var cards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RunTraitChoiceButtonUI>(true)).ToArray();
            Assert.That(cards.Length, Is.EqualTo(3));
            foreach (var card in cards)
            {
                Call(card, "Awake"); var scroll = (ScrollRect)Get(card, "detailScrollRect"); Assert.That(scroll, Is.Not.Null);
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
                foreach (string field in new[] { "descriptionText", "effectText" })
                {
                    var text = (TMP_Text)Get(card, field); Assert.That(text.transform.parent, Is.EqualTo(scroll.content));
                    Assert.That(text.enableAutoSizing, Is.False); Assert.That(text.fontSize, Is.GreaterThanOrEqualTo(8));
                    Assert.That(text.overflowMode, Is.EqualTo(TextOverflowModes.Overflow));
                }
                Assert.That(((TMP_Text)Get(card, "levelText")).transform.IsChildOf(scroll.content), Is.False);
                Assert.That(((TMP_Text)Get(card, "titleText")).transform.IsChildOf(scroll.content), Is.False);
            }
        }
        finally { AuthoredRuntimeFixture.Close(scene); }
    }
    [Test] public void LockedSelectedAndEquippedMarkersDoNotCoverTheIconOrEachOther()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/03_Prefabs/TestSlotButton.prefab");
        try
        {
            var slot = root.GetComponent<BuildStatusSlotButtonUI>(); var marker = (Image)Get(slot, "lockedMarkerImage"); Assert.That(marker, Is.Not.Null);
            var icon = (Image)Get(slot, "iconImage"); var equipped = (Image)Get(slot, "equippedMarkerImage");
            foreach (var badge in new[] { marker, equipped })
            {
                var a = RectTransformUtility.CalculateRelativeRectTransformBounds(root.transform, badge.transform);
                var b = RectTransformUtility.CalculateRelativeRectTransformBounds(root.transform, icon.transform);
                Assert.That(new Rect(a.min, a.size).Overlaps(new Rect(b.min, b.size)), Is.False);
            }
            slot.SetLocked(true); slot.SetSelected(true);
            Assert.That(marker.enabled, Is.True); Assert.That(equipped.enabled, Is.False);
            Assert.That(((Image)Get(slot, "stateFrameImage")).sprite, Is.EqualTo(Get(slot, "selectedFrame")));
            slot.SetOwned(true); slot.SetEquipped(true);
            Assert.That(marker.enabled, Is.False); Assert.That(equipped.enabled, Is.True);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    [Test] public void NestedScrollbarClickCannotSelectRewardButCardSelectionStillWorks()
    {
        var scene = AuthoredRuntimeFixture.Open("Expedition"); var previous = EventSystem.current;
        var events = Own("Reward scrollbar event fixture").AddComponent<EventSystem>();
        Call(events, "OnEnable"); EventSystem.current = events;
        try
        {
            var card = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RunTraitChoiceButtonUI>(true)).First();
            var definition = AssetDatabase.FindAssets("t:ReinforcementDefinition").Select(g => AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(g))).First();
            int calls = 0; card.SetupReward(RunRewardOption.FromReinforcement(definition), _ => calls++);
            events.SetSelectedGameObject(((ScrollRect)Get(card, "detailScrollRect")).verticalScrollbar.gameObject);
            card.HandleButtonClicked(); Assert.That(calls, Is.Zero);
            events.SetSelectedGameObject(((Button)Get(card, "button")).gameObject);
            card.HandleButtonClicked(); Assert.That(calls, Is.EqualTo(1));
        }
        finally { Call(events, "OnDisable"); if (previous != null) EventSystem.current = previous; AuthoredRuntimeFixture.Close(scene); }
    }
    [Test] public void SavedCursorPresetsUseEightExactStaticExportsAndSpecifiedHotspots()
    {
        var scene = AuthoredRuntimeFixture.Open("Settlement");
        try
        {
            var manager = AuthoredRuntimeFixture.Single<MouseCursorManager>(scene);
            var presets = (List<MouseCursorPreset>)Get(manager, "cursorPresets");
            var names = new[] { "Default", "Hover", "Pressed", "Disabled", "Upgrade", "Select", "Launch", "Crosshair" };
            Assert.That(presets.Count, Is.EqualTo(8));
            for (int i = 0; i < 8; i++)
            {
                Assert.That(((GameCursorType)i).ToString(), Is.EqualTo(names[i]));
                var preset = presets.Single(p => (int)p.cursorType == i);
                string file = i.ToString("00") + "_" + names[i] + ".png";
                string path = "Assets/Art/ApprovedIntegration/Cursors/" + file;
                Assert.That(AssetDatabase.GetAssetPath(preset.texture), Is.EqualTo(path));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes("ArtTools/Aseprite/Output/44_CursorEquipmentUI/Exports/" + file)));
                Assert.That(preset.hotspot, Is.EqualTo(i == 7 ? new Vector2(32, 32) : Vector2.zero));
                Assert.That(preset.cursorMode, Is.EqualTo(CursorMode.Auto)); Assert.That(preset.HasAnimation, Is.False);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Cursor)); Assert.That(importer.isReadable, Is.True);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point)); Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(preset.texture.width, Is.EqualTo(64)); Assert.That(preset.texture.height, Is.EqualTo(64));
            }
        }
        finally { AuthoredRuntimeFixture.Close(scene); }
    }
}

public sealed partial class SettlementAdditionalTraitsUIAuthoringTests
{
    [TestCase("special_sector_stabilization")]
    [TestCase("special_matter_compression")]
    [TestCase("special_phase_navigation")]
    public void ResearchSpecialPriceRowsFollowManufacturableBlueprintState(string id)
    {
        OpenEquipment(); var trait = catalog.FindById(id); panel.InspectEquipment(trait);
        var scrap = Get<EquipmentManufacturingCostRow>(panel, "equipmentScrapCost");
        var core = Get<EquipmentManufacturingCostRow>(panel, "equipmentCoreCost");
        Assert.That(scrap.root.activeSelf || core.root.activeSelf, Is.False, "Research-locked recipes retain the established hidden-cost presentation.");
        ResearchAndResources(); panel.InspectEquipment(trait);
        Assert.That(progress.GetManufacturingAvailability(trait), Is.EqualTo(EquipmentDevelopmentResult.Success));
        Assert.That(scrap.root.activeSelf && core.root.activeSelf, Is.True, "An executable Special manufacture must expose both prices.");
        Assert.That(scrap.amount.text, Does.Contain(trait.ManufacturingScrapCost.ToString()));
        Assert.That(core.amount.text, Does.Contain(trait.ManufacturingCoreCost.ToString()));
        var empty = progress.CreateSaveData(); empty.scrapParts = empty.coreShards = 0; progress.LoadFromSave(empty); panel.RefreshPanel();
        Assert.That(progress.GetManufacturingAvailability(trait), Is.EqualTo(EquipmentDevelopmentResult.InsufficientResources));
        Assert.That(scrap.root.activeSelf && core.root.activeSelf, Is.True);
        Assert.That(scrap.amount.color, Is.Not.EqualTo(Color.white)); Assert.That(core.amount.color, Is.Not.EqualTo(Color.white));
        ResearchAndResources(); Set(state, "currentState", GameState.Expedition); panel.RefreshPanel();
        Assert.That(Get<Button>(panel, "equipmentActivationButton").interactable, Is.False);
        Assert.That(scrap.root.activeSelf && core.root.activeSelf, Is.True);
        Assert.That(progress.TryManufactureEquipment(trait), Is.EqualTo(EquipmentDevelopmentResult.UnsafeState));
        Set(state, "currentState", GameState.Settlement);
        File.WriteAllText(savePath, "blocked parent"); Set(save, "fileName", Path.Combine(savePath, "blocked.json"));
        string before = JsonUtility.ToJson(progress.CreateSaveData());
        UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Save write failed.*"));
        Assert.That(panel.TryExecuteEquipmentAction(), Is.EqualTo(EquipmentDevelopmentResult.SaveFailed));
        Assert.That(JsonUtility.ToJson(progress.CreateSaveData()), Is.EqualTo(before));
        Assert.That(scrap.root.activeSelf && core.root.activeSelf, Is.True);
        Set(save, "fileName", savePath); ManufactureAndFit(trait); panel.RefreshPanel();
        Assert.That(scrap.root.activeSelf || core.root.activeSelf, Is.False, "Already manufactured equipment does not advertise another purchase.");
    }
}
