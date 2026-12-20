using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// UI-only adapter for the existing isolated-save, virtual-input and native recorder.
public static partial class RemainingUiEquipmentQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void Set(string n, object v) => Harness.GetField(n, Static).SetValue(null, v);
    static object Call(string n, params object[] v) => Harness.GetMethod(n, Static).Invoke(null, v);
    static IEnumerable<float> Steps(string n, params object[] v) => (IEnumerable<float>)Call(n, v);
    static object Get(object o, string n) => Call("Get", o, n);
    static object Invoke(object o, string n, params object[] a) => EnemyRosterRenderProbe.Call(o, n, a);
    static void Note(string s) => Call("Note", s);
    static void CheckResult(bool pass, string s) => Note((pass ? "PASS " : "FAIL ") + s);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static string label = "setup";
    static void Keys(params Key[] keys) => Call("Keys", (object)keys);
    static void StopInput() { Keys(); Set("desiredFire", false); Set("desiredDash", false); }
    public static string State() => label;
    public static void DriveCombat() { }
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        { StopInput(); Note("USER ESCAPE: cancelled; no automatic retry"); throw new OperationCanceledException("User Escape"); }
    }
    public static void Run()
    {
        string group = "Baseline"; var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-remainingUiGroup") group = args[i + 1];
        DefenseOverseerQaProbe.RunScenario(typeof(RemainingUiEquipmentQaProbe), "Logs/RemainingUiEquipmentQA/", group);
    }
    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None)) text.ForceMeshUpdate();
        Call("Capture", name);
        var rows = new List<string>();
        foreach (var text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
        {
            if (string.IsNullOrWhiteSpace(text.text)) continue;
            var corners = new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
            rows.Add(PathOf(text.transform) + " font=" + text.fontSize + " overflow=" + text.isTextOverflowing + " preferred=" + text.preferredHeight + " rect=" + text.rectTransform.rect + " screen=" + corners[0] + ".." + corners[2] + " text=" + text.text.Replace('\n', '|'));
        }
        File.WriteAllLines(Dir + "Rendered/" + name + "-layout.txt", rows);
    }
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    static IEnumerable<float> Scroll(ScrollRect scroll)
    {
        if (scroll == null || scroll.verticalScrollbar == null || !scroll.verticalScrollbar.gameObject.activeInHierarchy) yield break;
        var corners = new Vector3[4]; var handle = new Vector3[4];
        scroll.verticalScrollbar.GetComponent<RectTransform>().GetWorldCorners(corners);
        scroll.verticalScrollbar.handleRect.GetWorldCorners(handle);
        var pointer = (Vector2)((handle[0] + handle[2]) * .5f);
        var raycasts = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pointer }, raycasts);
        Note("SCROLL pointer=" + pointer + " bar=" + corners[0] + ".." + corners[2] + " content=" + scroll.content.rect + " viewport=" + scroll.viewport.rect + " hits=" + string.Join(";", raycasts.Take(4).Select(r => PathOf(r.gameObject.transform))));
        Set("clickingUi", true); Set("desiredFire", false);
        Set("desiredAim", (Vector2)((handle[0] + handle[2]) * .5f)); yield return .15f;
        Set("desiredFire", true); yield return .15f;
        Set("desiredAim", new Vector2((corners[0].x + corners[2].x) * .5f, corners[0].y + 1)); yield return .5f;
        Set("desiredFire", false); yield return .2f; Set("clickingUi", false);
        CheckResult(scroll.verticalNormalizedPosition < .05f, "pointer scroll reaches end: " + PathOf(scroll.transform));
    }
    public static IEnumerable<float> Check()
    {
        if (Dir.Contains("CursorWorldQA"))
        { foreach (var d in CheckCursor()) yield return d; yield break; }
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        Call("InstallInputLoop");
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Note("UI FIXTURE: existing isolated fresh profile, seeded access and state-aware virtual inputs. No boss encounters; not natural campaign evidence.");
        var settlement = Object.FindFirstObjectByType<SettlementUIController>();
        settlement.ShowTraitPanel(); settlement.SelectTraitById("mg_twin_feed"); yield return .7f;
        Capture("settlement-equipment-baseline"); yield return .3f;
        var prepared = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Common/01_shared_cargo_bay.asset");
        var tree = Object.FindObjectsByType<ShipTraitTreePanel>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => (bool)Get(t, "equipmentDevelopmentMode"));
        if (Dir.Contains("SpecialBefore") || Dir.Contains("FinalLanguages"))
        {
            label = "research-special-prices"; Call("BeginRecording", label);
            Note("SPECIAL PRICE FIXTURE: seed completed research checkpoint in the isolated profile; no equipment grant or price override.");
            var research = (SaveData)typeof(DebugItemGrantUI).GetMethod("CreateCampaignCheckpoint", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { PermanentProgress.Instance.CreateSaveData(), 11 });
            PermanentProgress.Instance.LoadFromSave(research);
            foreach (var trait in PermanentProgress.Instance.EquipmentCatalog.TraitDefinitions.Where(t => t != null && t.IsResearchSpecialEquipment))
            {
                tree.InspectEquipment(trait); yield return .5f;
                Note("SPECIAL " + trait.TraitId + " availability=" + PermanentProgress.Instance.GetManufacturingAvailability(trait) + " scrap=" + ((EquipmentManufacturingCostRow)Get(tree, "equipmentScrapCost")).root.activeSelf + " core=" + ((EquipmentManufacturingCostRow)Get(tree, "equipmentCoreCost")).root.activeSelf);
                Capture("special-price-" + trait.TraitId); yield return .3f;
            }
            Call("EndRecording");
            if (Dir.Contains("SpecialBefore")) yield break;
        }
        tree.InspectEquipment(prepared); yield return .4f;
        label = "settlement-manufacture-fit"; Call("BeginRecording", label);
        int scrapBefore = PermanentProgress.Instance.ScrapParts;
        Capture("settlement-price-before"); yield return .3f;
        foreach (var d in Steps("ClickUi", (Button)Get(tree, "equipmentActivationButton"))) yield return d;
        CheckResult(PermanentProgress.Instance.IsEquipmentManufactured(prepared.TraitId) && !PermanentProgress.Instance.IsEquipmentFitted(prepared.TraitId), "manufacture spends price without fitting or runtime levels");
        CheckResult(scrapBefore - PermanentProgress.Instance.ScrapParts == prepared.ManufacturingScrapCost, "manufacture charges unchanged recipe exactly once");
        Capture("settlement-manufactured-unfitted"); yield return .3f;
        foreach (var d in Steps("ClickUi", (Button)Get(tree, "equipmentActivationButton"))) yield return d;
        CheckResult(PermanentProgress.Instance.IsEquipmentFitted(prepared.TraitId), "real fitting input prepares deployment");
        Capture("settlement-fitted"); yield return .3f; Call("EndRecording");
        settlement.ShowMainPanel();
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Steps("Scene", "Expedition")) yield return d;
        Call("Ready"); Set("walking", true); foreach (var d in Steps("Dialogue")) yield return d;
        int disabled = 0; foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) { ai.gameObject.SetActive(false); disabled++; }
        Note("ISOLATED UI: disabled " + disabled + " generated AI. Original player spawn and production UI; no combat acceptance.");
        File.WriteAllText(Dir + "run-setup.json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
        var catalog = AssetDatabase.LoadAssetAtPath<TraitCatalog>("Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset");
        var traits = catalog.TraitDefinitions.Where(t => t != null).ToArray();
        var reinforcements = AssetDatabase.FindAssets("t:ReinforcementDefinition").Select(g => AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        var choice = Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();
        if (Dir.Contains("Languages"))
        {
            foreach (var d in LanguageFixture(choice, traits, reinforcements)) yield return d;
            SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
            Note("HARDWARE SETTLEMENT WINDOW: 45 seconds for physical UI hover/press/exit on the saved cursor targets.");
            label = "hardware-cursor-settlement"; Call("BeginRecording", label); yield return 45;
            Capture("hardware-settlement-gameview-omits-os-cursor"); yield return .3f; Call("EndRecording");
            Note("HARDWARE SETTLEMENT END cursor=" + Get(MouseCursorManager.Instance, "currentCursorType"));
            Note("Language and physical-cursor fixture complete; no combat or campaign acceptance.");
            yield break;
        }
        var options = new List<RunRewardOption> {
            RunRewardOption.FromReinforcement(reinforcements.Where(t => t.CanUseFor(WeaponTreeType.MachineGun)).OrderByDescending(t => t.Description.Length).First()),
            RunRewardOption.FromTrait(traits.OrderByDescending(t => t.Description.Length).First()),
            RunRewardOption.FromTrait(catalog.FindById("mg_twin_feed")) };
        label = "reward-long-text"; Call("BeginRecording", label);
        Invoke(choice, "ShowOptions", "Reward readability fixture", "Production definitions; complete descriptions and effects.", options, (Vector2)Player.transform.position, null, 0);
        yield return .7f; Capture("reward-long-text"); yield return .4f;
        var cards = (RunTraitChoiceButtonUI[])Get(choice, "choiceButtons");
        foreach (var card in cards)
        {
            var button = (Button)Get(card, "button");
            button.onClick.AddListener(() => Note("CARD CLICK " + card.name + " pointer=" + Q("desiredAim") + " selected=" + EventSystem.current.currentSelectedGameObject));
        }
        foreach (var card in cards)
        {
            var scroll = card.GetComponentInChildren<ScrollRect>(true);
            if (scroll != null) foreach (var d in Scroll(scroll)) yield return d;
        }
        Capture("reward-description-end"); yield return .4f;
        Call("Require", choice.IsShowing, "scrolling must not choose a reward");
        foreach (var d in Steps("ClickUi", (Button)Get(cards[0], "button"))) yield return d;
        CheckResult(!choice.IsShowing && !GameplayPauseManager.IsPaused, "real reward selection closes and releases pause");
        yield return .5f; Capture("reward-complete-pickup"); yield return .4f; Call("EndRecording");
        label = "inventory-state-fixture"; Call("BeginRecording", label);
        Keys(Key.E); yield return .15f; Keys(); yield return .7f;
        var panel = Object.FindFirstObjectByType<PlayerBuildStatusPanelUI>(FindObjectsInactive.Include);
        Capture("inventory-current-selected-locked"); yield return .4f;
        foreach (var d in Scroll((ScrollRect)Get(panel, "activeEffectsScrollRect"))) yield return d;
        Capture("inventory-active-description-end"); yield return .4f;
        var slots = ((IEnumerable<BuildStatusSlotButtonUI>)Get(panel, "passiveSlotInstances")).ToArray();
        if (slots.Length > 0)
        {
            Note("DISPLAY-ONLY fixture: show real new-icon candidate in existing slot states; no runtime equipment grant.");
            var slot = slots[0]; slot.Bind(catalog.FindById("mg_twin_feed").Icon, "Lv 1", Color.white, false, null);
            slot.SetKindLabel("Passive"); Capture("slot-locked"); yield return .3f;
            slot.SetOwned(true); slot.SetEquipped(true); slot.SetSelected(true); Capture("slot-selected-equipped"); yield return .3f;
            var integrated = traits.Where(t => AssetDatabase.GetAssetPath(t.Icon).StartsWith("Assets/Art/ApprovedIntegration/EquipmentIconsFullSet/")).ToArray();
            foreach (var trait in integrated)
            {
                slot.Bind(trait.Icon, "Lv 1", trait.GetRarityColor(), false, null); slot.SetKindLabel("Passive"); slot.SetSelected(true);
                Capture("slot-locked-selected-" + trait.TraitId); yield return .15f;
                slot.SetOwned(true); slot.SetEquipped(true); slot.SetSelected(true);
                Capture("slot-equipped-selected-" + trait.TraitId); yield return .15f;
            }
        }
        Keys(Key.E); yield return .15f; Keys(); yield return .5f; Call("EndRecording");
        label = "pickup-lifecycle"; Call("BeginRecording", label);
        Note("PICKUP isolation: pre-test move four units away from the active equipment dropped by the reward swap; preserve that real pickup.");
        Call("SetupMove", Player.transform.position + Vector3.down * 4); yield return 1;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/TraitPickup.prefab");
        var pickupObject = PoolManager.Instance.Get(prefab, Player.transform.position + Vector3.up * .8f, Quaternion.identity);
        var pickup = pickupObject.GetComponent<TraitPickup>(); pickup.Initialize(catalog.FindById("mg_twin_feed"), 0);
        yield return .7f; Capture("pickup-candidate"); yield return .3f;
        var icon = (SpriteRenderer)Get(pickup, "iconRenderer");
        Note("PICKUP icon=" + AssetDatabase.GetAssetPath(icon.sprite) + " bounds=" + icon.bounds.size + " visualScale=" + icon.transform.localScale + " rootScale=" + pickup.transform.localScale);
        var interactor = Player.GetComponent<PlayerInteractor>();
        CheckResult(ReferenceEquals(interactor.CurrentTarget, pickup), "nearby pickup is current target");
        pickup.enabled = false;
        yield return .3f; CheckResult(!ReferenceEquals(interactor.CurrentTarget, pickup), "disabled pickup cannot remain interaction target");
        Capture("pickup-component-disabled"); yield return .3f;
        PoolManager.Instance.Release(pickupObject); yield return .3f;
        var reused = PoolManager.Instance.Get(prefab, Player.transform.position + Vector3.up * .8f, Quaternion.identity).GetComponent<TraitPickup>();
        reused.enabled = true; reused.Initialize(catalog.FindById("shared_cargo_bay"), 0); yield return .5f;
        icon = (SpriteRenderer)Get(reused, "iconRenderer"); Note("POOLED retained icon bounds=" + icon.bounds.size + " visualScale=" + icon.transform.localScale);
        Capture("pickup-retained-reuse"); yield return .4f;
        foreach (var d in Steps("PressInteract")) yield return d;
        yield return .4f; CheckResult(!reused.gameObject.activeSelf, "normal F picks up pooled trait"); Capture("pickup-cleared"); yield return .3f;
        Call("EndRecording"); StopInput();
        var cursor = MouseCursorManager.Instance;
        if (cursor != null)
        {
            var a = new GameObject("Cursor unrelated target fixture", typeof(RectTransform), typeof(Button), typeof(MouseCursorTarget));
            var b = new GameObject("Cursor hovered target fixture", typeof(RectTransform), typeof(Button), typeof(MouseCursorTarget));
            var target = b.GetComponent<MouseCursorTarget>();
            target.OnPointerEnter(new PointerEventData(EventSystem.current));
            CheckResult((GameCursorType)Get(cursor, "currentCursorType") == GameCursorType.Hover, "cursor enters existing hover state");
            a.SetActive(false);
            CheckResult((GameCursorType)Get(cursor, "currentCursorType") == GameCursorType.Hover, "unrelated target disable preserves active hover owner");
            target.OnPointerDown(new PointerEventData(EventSystem.current));
            b.GetComponent<Button>().interactable = false; yield return .2f;
            CheckResult((GameCursorType)Get(cursor, "currentCursorType") == GameCursorType.Disabled, "pressed control becoming disabled displays disabled cursor");
            Object.Destroy(a); Object.Destroy(b); yield return .2f;
            CheckResult((GameCursorType)Get(cursor, "currentCursorType") == GameCursorType.Crosshair, "target teardown restores Expedition cursor");
        }
        foreach (var d in RewardReturnFixture()) yield return d;
        Note("UI fixture complete; no boss combat or natural campaign acceptance.");
    }
    static IEnumerable<float> LanguageFixture(RunLevelTraitSelectionUI choice, TraitDefinition[] traits, ReinforcementDefinition[] reinforcements)
    {
        var service = VoidScrapperLocalizationService.Instance;
        string original = service.CurrentLanguageCode;
        var setting = typeof(GameSettingsRuntime).GetField("languageCode", BindingFlags.Static | BindingFlags.NonPublic);
        string originalSetting = GameSettingsRuntime.LanguageCode;
        var cards = (RunTraitChoiceButtonUI[])Get(choice, "choiceButtons");
        try
        {
            foreach (string language in LocalizationLanguageCodes.All)
            {
                setting.SetValue(null, language);
                Invoke(service, "ApplyLanguage", language); // Runtime only; never persist the user's language preference.
                var longestTrait = traits.OrderByDescending(t => t.Description.Length).First();
                var longestActive = reinforcements.OrderByDescending(t => t.Description.Length).First();
                var longestName = traits.OrderByDescending(t => t.DisplayName.Length).First();
                Note("LANGUAGE display-only " + language + " longest trait=" + longestTrait.TraitId + " active=" + longestActive.EquipmentId + " name=" + longestName.TraitId);
                var options = new List<RunRewardOption> { RunRewardOption.FromReinforcement(longestActive), RunRewardOption.FromTrait(longestTrait), RunRewardOption.FromTrait(longestName) };
                label = "language-" + language; Call("BeginRecording", label);
                Invoke(choice, "ShowOptions", "Localized reward text", "Display-only longest definitions; no equipment grant.", options, (Vector2)Player.transform.position, null, 0);
                yield return .7f; Capture(label + "-top"); yield return .3f;
                foreach (var card in cards)
                {
                    var scroll = card.GetComponentInChildren<ScrollRect>(true);
                    CheckResult(scroll.verticalNormalizedPosition > .99f, "new options reset detail scroll " + card.name);
                    foreach (var d in Scroll(scroll)) yield return d;
                }
                Call("Require", choice.IsShowing, "localized scrolling must not select a reward");
                Capture(label + "-end"); yield return .3f;
                Invoke(choice, "CloseChoice"); Call("EndRecording"); yield return .3f;
            }
        }
        finally { setting.SetValue(null, originalSetting); Invoke(service, "ApplyLanguage", original); }
        var confirm = Object.FindFirstObjectByType<ReturnChoiceUI>();
        typeof(ExpeditionTravelConfirmationUI).GetMethod("OpenModal", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(confirm, new object[] { "안전 귀환", "정착지로 귀환하시겠습니까?", "취소", "귀환" });
        yield return .5f;
        StopInput();
        var virtualMouse = (Mouse)Q("qaMouse"); Set("qaMouse", null); InputSystem.RemoveDevice(virtualMouse);
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        Note("HARDWARE CURSOR WINDOW: virtual mouse disabled for 60 seconds. Native computer-use can hover/cancel this presentation-only modal. No return target is bound.");
        label = "hardware-cursor-modal"; Call("BeginRecording", label);
        yield return 60;
        Note("HARDWARE END cursor=" + Get(MouseCursorManager.Instance, "currentCursorType") + " modalOpen=" + confirm.IsOpen);
        if (confirm.IsOpen) Invoke(confirm, "Close");
        Capture("hardware-cursor-gameview-omits-os-cursor"); yield return .3f; Call("EndRecording");
    }
    static IEnumerable<float> RewardReturnFixture()
    {
        label = "post-defeat-reward-return-fixture"; Call("BeginRecording", label);
        Note("POST-DEFEAT UI FIXTURE: seed RunContext.BossDefeated without spawning/fighting a boss, then use the production reward/exit owner and actual input. This is not a victory.");
        RunManager.Instance.CurrentRun.MarkBossDefeated();
        var at = Player.transform.position;
        var owner = new GameObject("Post-defeat UI fixture").AddComponent<BossRewardExitCoordinator>(); owner.transform.position = at + Vector3.up;
        owner.Initialize(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/ReturnBeacon.prefab"), at + Vector3.right * 2,
            null, at + Vector3.left * 2, true, 3, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardCapsule.prefab"), at + Vector3.up);
        RewardCapsule capsule = null;
        foreach (var d in Steps("Until", (Func<bool>)(() => { capsule = Object.FindObjectsByType<RewardCapsule>(FindObjectsSortMode.None).FirstOrDefault(c => c.PayloadType == RewardCapsulePayloadType.BossReward); return capsule != null && capsule.CanInteract(Player.gameObject); }), "reward capsule landed", 30f)) yield return d;
        foreach (var d in Steps("WalkTo", capsule.transform)) yield return d;
        foreach (var d in Steps("PressInteract")) yield return d;
        var choice = Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();
        foreach (var d in Steps("Until", (Func<bool>)(() => choice.IsShowing), "production reward choices", 15f)) yield return d;
        yield return .5f; Capture("production-reward-choice"); yield return .4f;
        var cards = (RunTraitChoiceButtonUI[])Get(choice, "choiceButtons");
        foreach (var d in Steps("ClickUi", (Button)Get(cards[0], "button"))) yield return d;
        foreach (var d in Steps("Until", (Func<bool>)(() => !choice.IsShowing), "production reward selected", 10f)) yield return d;
        ReturnBeacon beacon = null;
        foreach (var d in Steps("Until", (Func<bool>)(() => { beacon = Object.FindFirstObjectByType<ReturnBeacon>(); return beacon != null && beacon.PresentationReady; }), "beacon reveal", 25f)) yield return d;
        Capture("reward-exits-revealed"); yield return .3f;
        foreach (var d in Steps("WalkTo", beacon.transform)) yield return d;
        yield return .2f;
        CheckResult(ReferenceEquals(Player.GetComponent<PlayerInteractor>().CurrentTarget, beacon), "walking to Beacon reacquires it after reward/pickup lifecycle");
        foreach (var d in Steps("PressInteract")) yield return d;
        var confirm = Object.FindFirstObjectByType<ReturnChoiceUI>(); yield return .4f;
        Capture("safe-return-confirm"); yield return .3f;
        foreach (var d in Steps("ClickUi", (Button)Get(confirm, "noButton"))) yield return d;
        CheckResult(!confirm.IsOpen && !GameplayPauseManager.IsPaused, "return cancel releases pause and modal input ownership");
        var next = Object.FindFirstObjectByType<WormholeChoiceUI>();
        Note("NEXT REGION PRESENTATION ONLY: invoke existing modal with its existing text; no eligibility override or region transition.");
        typeof(ExpeditionTravelConfirmationUI).GetMethod("OpenModal", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(next, new object[] { "다음 해역 진입", "다음 해역으로 이동하시겠습니까?", "취소", "진입" });
        yield return .4f; Capture("next-region-confirm-fixture"); yield return .3f;
        foreach (var d in Steps("ClickUi", (Button)Get(next, "noButton"))) yield return d;
        CheckResult(!next.IsOpen && !GameplayPauseManager.IsPaused, "next-region cancel releases pause and modal input ownership");
        foreach (var d in Steps("PressInteract")) yield return d; yield return .4f;
        foreach (var d in Steps("ClickUi", (Button)Get(confirm, "yesButton"))) yield return d;
        yield return 5; Capture("safe-return-result"); yield return .3f;
        var result = Object.FindFirstObjectByType<RunResultPanelUI>();
        foreach (var d in Steps("ClickUi", (Button)Get(result, "continueButton"))) yield return d;
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        Capture("safe-return-settlement"); yield return .3f; Call("EndRecording");
        CheckResult(!GameplayPauseManager.IsPaused, "actual return/result continuation arrives in Settlement without leaked pause");
    }
}
