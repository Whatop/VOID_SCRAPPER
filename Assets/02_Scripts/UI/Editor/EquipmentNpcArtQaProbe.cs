using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Presentation/service fixtures using the established isolated save, input and real-time recorder.
// No boss encounter is started. All state shortcuts are recorded alongside the captures.
public static class EquipmentNpcArtQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void Set(string n, object v) => Harness.GetField(n, Static).SetValue(null, v);
    static object Call(string n, params object[] v) => Harness.GetMethod(n, Static).Invoke(null, v);
    static IEnumerable<float> Steps(string n, params object[] v) => (IEnumerable<float>)Call(n, v);
    static object Get(object o, string n) => Call("Get", o, n);
    static object Invoke(object o, string n, params object[] a) => EnemyRosterRenderProbe.Call(o, n, a);
    static void Field(object o, string n, object v) => EnemyRosterRenderProbe.Set(o, n, v);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static string label = "setup";
    static void Note(string s) => Call("Note", s);
    static void Require(bool value, string text) { if (!value) throw new InvalidOperationException(text); Note("PASS " + text); }
    static void Keys(params Key[] keys) => Call("Keys", (object)keys);
    static void StopInput() { Keys(); Set("desiredFire", false); Set("desiredDash", false); }
    public static string State() => label;
    public static void DriveCombat() { }
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        { StopInput(); Note("USER ESCAPE: cancelled; no automatic retry"); throw new OperationCanceledException("User Escape"); }
    }
    public static void Run() => DefenseOverseerQaProbe.RunScenario(typeof(EquipmentNpcArtQaProbe), "Logs/EquipmentNpcIntegrationQA/", "Native");
    public static void RunFollowup() => DefenseOverseerQaProbe.RunScenario(typeof(EquipmentNpcArtQaProbe), "Logs/EquipmentNpcIntegrationQA/", "NativeFollowup");
    public static void RunContact() => DefenseOverseerQaProbe.RunScenario(typeof(EquipmentNpcArtQaProbe), "Logs/EquipmentNpcIntegrationQA/", "NativeContact");
    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        var lines = new List<string>();
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            t.ForceMeshUpdate();
            lines.Add(t.name + " overflow=" + t.isTextOverflowing + " font=" + t.fontSize + " rect=" + t.rectTransform.rect + " text=" + t.text.Replace('\n', '|'));
        }
        File.WriteAllLines(Dir + name + "-tmp.txt", lines); Call("Capture", name);
    }
    static IEnumerable<float> Scroll(ScrollRect scroll) => (IEnumerable<float>)typeof(RemainingUiEquipmentQaProbe).GetMethod("Scroll", Static).Invoke(null, new object[] { scroll });
    static IEnumerable<float> Navigate(Vector3 target, float seconds = 6)
    {
        Set("walking", true); double limit = EditorApplication.timeSinceStartup + seconds;
        while (!Player.IsDead && Vector2.Distance(Player.transform.position, target) > .2f && EditorApplication.timeSinceStartup < limit)
        { Call("SetMove", (Vector2)(target - Player.transform.position)); yield return .04f; }
        Keys(); yield return .2f;
    }
    static void FixtureMove(Vector3 at) { StopInput(); Call("SetupMove", at); Note("FIXTURE relocation for presentation: " + at); }
    static void Isolate()
    {
        int count = 0;
        foreach (var enemy in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) { enemy.gameObject.SetActive(false); count++; }
        Note("PRESENTATION FIXTURE: disabled " + count + " generated enemy objects; no combat acceptance, invulnerability or health floor.");
    }
    static IEnumerable<float> StartRegion(ExpeditionDepth depth)
    {
        StopInput(); SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        UnityEngine.Random.InitState(74211 + (int)depth);
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        if (depth != ExpeditionDepth.Normal)
        {
            RunManager.Instance.CurrentRun.PrepareNextRegion(depth, RunManager.Instance.CurrentRun.SeaRegionType);
            Note("REGION FIXTURE: precombat depth set to " + depth + "; not campaign progression.");
        }
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Steps("Scene", "Expedition")) yield return d;
        Call("Ready"); Set("walking", true); foreach (var d in Steps("Dialogue")) yield return d;
        Isolate(); File.WriteAllText(Dir + "setup-" + depth + ".json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
        Note("PRODUCTION MG ship=" + RunManager.Instance.CurrentRun.SelectedShipId + " hp=" + Player.CurrentHp + " capacity=" + RunManager.Instance.CurrentRun.MaxCargoCapacity);
        var map = Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        var generatedRoot = (Transform)Get(map, "generatedRoot");
        var generatedNpcs = generatedRoot.GetComponentsInChildren<FieldNpcObjective>().Where(n => !n.UseBaseRescueFlow && n.GetComponent<MiniTrader>() == null).ToArray();
        Note("ACTUAL generated field NPC count=" + generatedNpcs.Length + "; scene-authored FieldNPC_Base is not generated evidence.");
        foreach (var npc in generatedNpcs)
        {
            var body = EquipmentNpcIntegrationTests.Body(npc.gameObject);
            Require(AssetDatabase.GetAssetPath(body.sprite).EndsWith("NPC_" + npc.ServiceType + ".png"), "generated " + npc.name + " role=" + npc.ServiceType);
        }
    }
    public static IEnumerable<float> Check()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        Call("InstallInputLoop");
        Note("Isolated seeded profile; state-aware virtual keyboard/mouse; actual production scenes. No boss combat or natural campaign claim. Hardware Escape stops input and this run.");
        if (SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("NativeContact"))
        { foreach (var d in ContactAcceptance()) yield return d; yield break; }
        foreach (var d in Settlement()) yield return d;
        foreach (var d in StartRegion(ExpeditionDepth.Normal)) yield return d;
        if (!SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("NativeFollowup"))
        {
            foreach (var d in EquipmentUi()) yield return d;
            foreach (var d in WorldEquipment()) yield return d;
            foreach (var d in Npcs()) yield return d;
        }
        else Note("FOLLOWUP: retain prior UI, pickup/drone and four-role service evidence; resume captive/portal, MiniTrader and region teardown in a fresh isolated run.");
        foreach (var d in Captives()) yield return d;
        foreach (var d in StartRegion(ExpeditionDepth.DeepZone1)) yield return d;
        foreach (var d in Trader()) yield return d;
        foreach (var d in StartRegion(ExpeditionDepth.DeepZone2)) yield return d;
        label = "region-c-cleanup"; Call("BeginRecording", label); Capture(label); yield return 2;
        StopInput(); SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        Require(!Object.FindObjectsByType<FieldNpcObjective>(FindObjectsSortMode.None).Any(), "region unload removes NPC instances");
        Require(!Object.FindObjectsByType<PlayerSupportDroneController>(FindObjectsSortMode.None).Any(), "region unload removes active drones");
        Require(!Object.FindObjectsByType<FieldBaseTransferPortal>(FindObjectsSortMode.None).Any(), "region unload removes portals");
        Require(!GameplayPauseManager.IsPaused, "teardown releases UI pause ownership");
        Capture("99-settlement-teardown"); yield return .4f; Call("EndRecording"); Note("All fixture steps completed; human recognition and natural campaign acceptance remain separate.");
    }
    static IEnumerable<float> Settlement()
    {
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        var ui = Object.FindFirstObjectByType<SettlementUIController>(); ui.ShowTraitPanel();
        var tree = Object.FindObjectsByType<ShipTraitTreePanel>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => (bool)Get(t, "equipmentDevelopmentMode"));
        var catalog = PermanentProgress.Instance.EquipmentCatalog;
        label = "settlement-icons-costs"; Call("BeginRecording", label);
        foreach (string id in new[] { "mg_twin_feed", "shared_cargo_bay", "shared_lightweight_frame", "sn_ballistic_alignment" })
        { tree.InspectEquipment(catalog.FindById(id)); yield return .5f; Capture("settlement-" + id); yield return .2f; }
        var cargo = catalog.FindById("shared_cargo_bay"); tree.InspectEquipment(cargo); yield return .3f;
        if (!PermanentProgress.Instance.IsEquipmentManufactured(cargo.TraitId)) foreach (var d in Steps("ClickUi", (Button)Get(tree, "equipmentActivationButton"))) yield return d;
        if (!PermanentProgress.Instance.IsEquipmentFitted(cargo.TraitId)) foreach (var d in Steps("ClickUi", (Button)Get(tree, "equipmentActivationButton"))) yield return d;
        Require(PermanentProgress.Instance.IsEquipmentFitted(cargo.TraitId), "real manufacture/fitting prepares cargo module");
        Capture("settlement-fitted"); yield return .3f; ui.ShowMainPanel(); Call("EndRecording");
    }
    static IEnumerable<float> EquipmentUi()
    {
        var entries = EquipmentNpcArtAuthoring.ReadEntries();
        var choice = Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();
        var cards = (RunTraitChoiceButtonUI[])Get(choice, "choiceButtons");
        label = "all-113-reward-icons"; Call("BeginRecording", label);
        Note("DISPLAY fixture: all catalog entries including locked/legacy/hidden; these are not natural reward offers and no item is granted.");
        for (int i = 0; i < entries.Length; i += 3)
        {
            var options = entries.Skip(i).Take(3).Select(e => e.catalog == "TraitCatalog_Main" ? RunRewardOption.FromTrait(AssetDatabase.LoadAssetAtPath<TraitDefinition>(e.definition)) : RunRewardOption.FromReinforcement(AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(e.definition))).ToList();
            Invoke(choice, "ShowOptions", "Equipment art fixture", "Production icons and complete text; catalog visibility unchanged.", options, (Vector2)Player.transform.position, null, 0);
            yield return .25f; Capture("icons-" + i.ToString("D3")); yield return .1f;
            if (i == 0 || i == 72 || i == 102) foreach (var card in cards.Where(c => c.gameObject.activeInHierarchy)) foreach (var d in Scroll((ScrollRect)Get(card, "detailScrollRect"))) yield return d;
            if (i == 0 || i == 72 || i == 102) { Capture("icons-scrolled-" + i); yield return .2f; Require(choice.IsShowing, "scroll does not choose reward"); }
            Invoke(choice, "CloseChoice");
        }
        Call("EndRecording");
        label = "inventory-states"; Call("BeginRecording", label); Keys(Key.E); yield return .15f; Keys(); yield return .6f;
        var panel = Object.FindFirstObjectByType<PlayerBuildStatusPanelUI>(FindObjectsInactive.Include);
        Capture("inventory-current-active-detail"); yield return .3f;
        var slot = ((IEnumerable<BuildStatusSlotButtonUI>)Get(panel, "passiveSlotInstances")).First();
        var definition = PermanentProgress.Instance.EquipmentCatalog.FindById("mg_twin_feed");
        Note("DISPLAY-only slot state matrix on existing UI; no ownership grant.");
        for (int bits = 0; bits < 8; bits++)
        {
            slot.Bind(definition.Icon, "Lv 1", definition.GetRarityColor(), false, null); slot.SetKindLabel("Passive");
            slot.SetOwned((bits & 1) == 0); slot.SetEquipped((bits & 2) != 0); slot.SetLocked((bits & 1) != 0); slot.SetSelected((bits & 4) != 0);
            yield return .2f; Capture("slot-state-" + bits); yield return .15f;
        }
        Keys(Key.E); yield return .15f; Keys(); yield return .3f; Call("EndRecording");
    }
    static IEnumerable<float> WorldEquipment()
    {
        label = "pickup-reuse-and-drones"; Call("BeginRecording", label);
        var origin = Player.transform.position;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/TraitPickup.prefab");
        var catalog = PermanentProgress.Instance.EquipmentCatalog;
        foreach (string id in new[] { "mg_twin_feed", "shared_cargo_bay", "mg_twin_feed" })
        {
            var root = PoolManager.Instance.Get(prefab, origin + Vector3.up, Quaternion.identity);
            root.GetComponent<TraitPickup>().Initialize(catalog.FindById(id), 0);
            yield return .6f; Capture("world-" + id); yield return .3f;
            Note("POOLED trait " + id + " root=" + root.transform.localScale + " icon=" + ((SpriteRenderer)Get(root.GetComponent<TraitPickup>(), "iconRenderer")).bounds.size);
            PoolManager.Instance.Release(root);
        }
        var controller = Player.GetComponent<PlayerReinforcementController>();
        foreach (string id in new[] { "rf_repair_drone", "rf_guard_drone", "rf_mg_guidance_drone" })
        {
            var entry = EquipmentNpcArtAuthoring.ReadEntries().Single(e => e.id == id);
            var definition = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(entry.definition);
            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/ReinforcementPickup.prefab");
            var root = PoolManager.Instance.Get(pickupPrefab, Player.transform.position + Vector3.up, Quaternion.identity);
            root.GetComponent<ReinforcementPickup>().Initialize(definition, -1); yield return .6f; Capture("pickup-" + id); yield return .2f;
            PoolManager.Instance.Release(root);
            Note("EQUIPMENT FIXTURE: equip " + id + " through existing owner; R uses production effect, lifetime and movement. Not natural acquisition/combat.");
            Require(controller.Equip(definition), "equip " + id); Keys(Key.R); yield return .15f; Keys(); yield return .3f;
            var drone = Object.FindObjectsByType<PlayerSupportDroneController>(FindObjectsSortMode.None).FirstOrDefault(d => d.GetComponent<SpriteRenderer>().sprite == definition.Icon);
            Require(drone != null, "R spawned " + id); Capture("drone-" + id); yield return .2f;
            Set("desiredAim", new Vector2(440, 135)); Set("walking", true); Set("desiredFire", true); Keys(Key.D); yield return .8f;
            Keys(Key.A); yield return .8f; StopInput();
            float lifetime = definition.Effects.Where(e => e.EffectType == ReinforcementEffectType.SpawnPrefabAtPlayer).Max(e => e.PrefabLifetime);
            Note("Await authored drone lifetime " + lifetime + " seconds for " + id);
            foreach (var d in Steps("Until", (Func<bool>)(() => !Object.FindObjectsByType<PlayerSupportDroneController>(FindObjectsSortMode.None).Any(a => a.GetComponent<SpriteRenderer>().sprite == definition.Icon)), "production lifetime released " + id, lifetime + 15f)) yield return d;
        }
        Call("EndRecording");
    }
    static IEnumerable<float> Npcs()
    {
        var npcs = Object.FindObjectsByType<FieldNpcObjective>(FindObjectsSortMode.None).Where(n => n.name.StartsWith("FieldNPC_")).OrderBy(n => n.ServiceType).ToList();
        Note("World NPCs including scene-authored FieldNPC_Base=" + npcs.Count + ". Missing roles below are authored-prefab fixtures, not a spawn-count change; generated count is recorded separately.");
        for (int role = 0; role < 4; role++)
            if (!npcs.Any(n => (int)n.ServiceType == role))
            {
                var root = Object.Instantiate(EquipmentNpcIntegrationTests.Npc(role), Player.transform.position + Vector3.right * (role * 4), Quaternion.identity);
                root.name = "AuthoredRoleFixture_" + (FieldNpcServiceType)role;
                npcs.Add(root.GetComponent<FieldNpcObjective>());
            }
        Require(npcs.Select(n => n.ServiceType).Distinct().Count() == 4, "generated plus authored fixtures cover all four roles");
        RunManager.Instance.CurrentRun.Wallet.Add(CurrencyType.Credits, 500); RunManager.Instance.CurrentRun.Wallet.Add(CurrencyType.TuningChips, 8);
        Note("SERVICE FIXTURE: wallet +500 credits/+8 tuning chips; generated NPC rescue requirement bypassed via existing Configure for focused service presentation.");
        foreach (var npc in npcs)
        {
            label = "npc-" + npc.ServiceType; Call("BeginRecording", label);
            npc.Configure(npc.ServiceType, false, null, null, npc.TraitCatalog, npc.ReinforcementCatalog, Object.FindFirstObjectByType<RunLevelTraitSelectionUI>());
            FixtureMove(npc.transform.position + Vector3.down * 3); yield return 5;
            Capture(label + "-moving"); yield return .3f;
            foreach (var d in Navigate(npc.transform.position + Vector3.down * .7f)) yield return d;
            Capture(label + "-approach"); yield return .3f;
            Require(npc.CanInteract(Player.gameObject), label + " available");
            // Direct target call only if another co-located interaction owns F; record that assistance.
            if (ReferenceEquals(Player.GetComponent<PlayerInteractor>().CurrentTarget, npc)) foreach (var d in Steps("PressInteract")) yield return d;
            else { Note("TARGET FIXTURE direct Interact: another object owns F"); npc.Interact(Player.gameObject); }
            Capture(label + "-dialogue"); yield return .3f;
            foreach (var d in Steps("Dialogue")) yield return d; yield return .6f;
            Capture(label + "-service"); yield return .3f;
            var choice = Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();
            if (choice.IsShowing)
            {
                var cards = (RunTraitChoiceButtonUI[])Get(choice, "choiceButtons");
                var card = cards.FirstOrDefault(c => c.gameObject.activeInHierarchy && ((Button)Get(c, "button")).interactable);
                if (card != null) foreach (var d in Steps("ClickUi", (Button)Get(card, "button"))) yield return d;
                else Invoke(choice, "CloseChoice");
            }
            Note(label + " state=" + npc.State + " credits=" + RunManager.Instance.CurrentRun.Wallet.Credits + " chips=" + RunManager.Instance.CurrentRun.Wallet.TuningChips);
            Require(!GameplayPauseManager.IsPaused, label + " service cleanup"); Call("EndRecording");
        }
    }
    static IEnumerable<float> Captives()
    {
        var shop = Object.FindFirstObjectByType<ShopStructure>();
        var bases = Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).OrderBy(b => b.name).Take(2).ToArray();
        Require(bases.Length == 2 && shop != null, "generated A/B bases and destination station");
        foreach (var owner in bases)
        {
            label = "captive-" + owner.name; Call("BeginRecording", label);
            var captive = owner.GetComponentInChildren<FieldNpcObjective>(true);
            Require(captive.ServiceType == FieldNpcServiceType.RescueContact && captive.UseBaseRescueFlow, "nested RescueContact retains base ownership");
            Require(EquipmentNpcIntegrationTests.Body(captive.gameObject).sprite == EquipmentNpcIntegrationTests.Body(EquipmentNpcIntegrationTests.Npc(3)).sprite, "nested captive inherits final art");
            FixtureMove(captive.transform.position + Vector3.down * 2); yield return .7f; Capture(label + "-locked"); yield return .3f;
            Note("BASE STATE FIXTURE: security disabled and prison damaged through existing owners; generated enemies isolated. No combat victory claim.");
            foreach (var node in owner.GetComponentsInChildren<FieldBaseSecurityNode>()) node.ForceDisable(false);
            var prison = (HarvestObjectHealth)Get(owner, "npcPrisonMachine"); prison.TakeDamage(999); yield return .2f;
            Capture(label + "-rescue-lock"); yield return 4;
            Require(owner.IsPortalSpawned, "rescue creates portal"); Require(Player.GetComponent<PlayerController2D>().ControlEnabled, "rescue releases existing control lock");
            Capture(label + "-released"); yield return .3f;
            var portal = ((GameObject)Get(owner, "activePortal")).GetComponent<FieldBaseTransferPortal>();
            var destination = portal.DestinationPoint;
            Require(portal.Availability == FieldBasePortalAvailability.Available && FieldBaseTransferPortal.ResolveStation(destination) != null, "portal retains eligible generated station destination");
            Vector3 expectedArrival = destination.position + (Vector3)(Vector2)Get(portal, "destinationOffset");
            Note("Portal destination=" + destination.parent.name + " expected=" + expectedArrival + "; arbitrary first station=" + shop.PortalArrivalPoint.position);
            FixtureMove(portal.transform.position + Vector3.down * .4f); yield return .3f;
            foreach (var d in Navigate(portal.transform.position)) yield return d;
            Require(ReferenceEquals(Player.GetComponent<PlayerInteractor>().CurrentTarget, portal), "portal owns F after input approach past nearby captive");
            foreach (var d in Steps("PressInteract")) yield return d;
            Note("After portal input position=" + Player.transform.position);
            Require(Vector2.Distance(Player.transform.position, expectedArrival) < .8f, "F uses existing portal to its bound station");
            Capture(label + "-arrival"); yield return .3f; Call("EndRecording");
        }
    }
    static IEnumerable<float> Trader()
    {
        var trader = Object.FindFirstObjectByType<MiniTrader>(); Require(trader != null, "Region B generated MiniTrader");
        label = "mini-trader"; Call("BeginRecording", label);
        Require(EquipmentNpcIntegrationTests.Body(trader.gameObject).sprite == EquipmentNpcIntegrationTests.Body(EquipmentNpcIntegrationTests.Npc(2)).sprite, "MiniTrader reuses BlackMarket craft");
        FixtureMove(trader.transform.position + Vector3.down * 3); yield return 4; Capture(label + "-moving"); yield return .3f;
        foreach (var d in Navigate(trader.transform.position + Vector3.down * .7f)) yield return d;
        foreach (var d in Steps("PressInteract")) yield return d;
        var trade = Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include); Require(trade.IsOpen, "MiniTrader F opens its existing trade service");
        Capture(label + "-trade"); yield return .3f;
        foreach (var d in Steps("ClickUi", (Button)Get(trade, "exitButton"))) yield return d;
        Require(!GameplayPauseManager.IsPaused, "MiniTrader closes without leaked pause"); Call("EndRecording");
    }
    static IEnumerable<float> ContactAcceptance()
    {
        foreach (var d in StartRegion(ExpeditionDepth.Normal)) yield return d;
        var root = Object.Instantiate(EquipmentNpcIntegrationTests.Npc(3), Player.transform.position + Vector3.up * 2, Quaternion.identity);
        var npc = root.GetComponent<FieldNpcObjective>();
        npc.Configure(FieldNpcServiceType.RescueContact, false, null, null, null, null, Object.FindFirstObjectByType<RunLevelTraitSelectionUI>(), "art_contact_acceptance");
        Note("RESCUE CONTACT FIXTURE: authored prefab placed nearby and configured Available; no rescue combat claim. Real F and response-button input; no objective grant.");
        FixtureMove(npc.transform.position + Vector3.down * .6f); yield return .4f;
        label = "rescue-contact-acceptance"; Call("BeginRecording", label);
        Require(ReferenceEquals(Player.GetComponent<PlayerInteractor>().CurrentTarget, npc), "RescueContact owns F");
        int before = RunManager.Instance.CurrentRun.CompletedObjectiveIds.Count;
        foreach (var d in Steps("PressInteract")) yield return d;
        PixelCrushers.DialogueSystem.StandardUIResponseButton accept = null;
        foreach (var d in Steps("Until", (Func<bool>)(() =>
        {
            accept = Object.FindObjectsByType<PixelCrushers.DialogueSystem.StandardUIResponseButton>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.response != null && b.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("공유")));
            return accept != null;
        }), "RescueContact accept response", 25f)) yield return d;
        Capture("contact-accept-choice"); yield return .2f;
        foreach (var d in Steps("ClickUi", accept.GetComponent<Button>())) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Require((bool)Get(npc, "serviceUsed"), "accept dispatches the existing service owner");
        Require(RunManager.Instance.CurrentRun.CompletedObjectiveIds.Count == before + 1, "accept registers exactly one navigation objective");
        Require(!npc.TryExecuteRescueContactDialogueService(Player.gameObject), "repeat service cannot grant another objective");
        Capture("contact-accepted-once"); yield return 1;
        StopInput(); SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        Require(!GameplayPauseManager.IsPaused, "contact acceptance teardown releases pause");
        Capture("contact-settlement-teardown"); yield return .3f; Call("EndRecording");
    }
}
