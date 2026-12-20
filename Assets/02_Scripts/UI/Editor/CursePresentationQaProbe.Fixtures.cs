using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class CursePresentationQaProbe
{
    public static void RunCrafts() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/CursePresentationIntegrationQA/", "Crafts");
    static IEnumerable<float> Crafts()
    {
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("ASSISTED CRAFT BINDING FIXTURE: isolated reset and direct production Expedition entry with saved ship/weapon selection. No equipment grants, forced damage, attack disabling or boss encounter. Tutorial intentionally retains its authored default ship; this checks ExpeditionBootstrap's real selected-ship path.");
        foreach (var selection in new[] { (WeaponTreeType.Shotgun, "shotgun_ship"), (WeaponTreeType.Sniper, "sniper_ship") })
        {
            Require(GameBootstrap.Instance.TryResetProgress(), "isolated reset before craft selection");
            RunManager.Instance.StartNewRun(selection.Item1, ExpeditionDepth.Normal, selection.Item2);
            SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Scene("Expedition")) yield return d;
            H("Ready"); foreach (var d in Dialogue()) yield return d;
            var ship = player.GetComponent<PlayerShipVisualController>();
            Require(ship.CurrentShipDefinition.ShipId == selection.Item2, "production selected craft " + selection.Item2);
            Output(480, 270); yield return .5f;
            H("BeginRecording", selection.Item2 + "-native"); Capture(selection.Item2 + "-native");
            walking = true; desiredAim = new Vector2(380, 160); desiredFire = true; yield return 2; StopInput(); H("EndRecording");
            Output(1920, 1080); yield return .5f; Capture(selection.Item2 + "-output-1920"); yield return .2f;
            SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
        }
        InputSystem.onBeforeUpdate -= FeedScan; StopInput();
        Note("COMPLETE selected-craft production binding fixtures; not naturally reached campaign evidence.");
    }
    public static void RunFixtures()
    {
        DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/CursePresentationIntegrationQA/", "Fixtures");
        // Reuse the save earned by the completed normal-input Tutorial, never the user's profile.
        foreach (string suffix in new[] { "", ".bak" })
            File.Copy("Logs/CursePresentationIntegrationQA/Native-2/probe-save.json", Dir + "probe-save.json" + suffix, true);
    }
    static void Output(int width, int height)
    {
        var assembly = typeof(Editor).Assembly; var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new object[] { Enum.ToObject(assembly.GetType("UnityEditor.GameViewSizeType"), 1), width, height, "Curse QA output" });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.maximized = true;
        view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1);
        var zoom = view.GetType().GetField("m_ZoomArea", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(view);
        var scale = zoom?.GetType().GetProperty("scale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (scale?.CanWrite == true) scale.SetValue(zoom, Vector2.one);
        Note("OUTPUT requested=" + width + "x" + height + " GameView window=" + view.position + " zoom=" + scale?.GetValue(zoom));
    }
    static void FixturePosition(Vector3 position) { H("SetupMove", position); Note("FIXTURE precombat inspection position=" + position); }
    static IEnumerable<float> FreshTutorial(WeaponTreeType weapon, string ship)
    {
        StopInput(); SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
        Require(GameBootstrap.Instance.TryResetProgress(), "isolated new-game reset");
        PermanentProgress.Instance.SetLastSelectedWeaponTree(weapon); PermanentProgress.Instance.SetSelectedShipId(ship);
        Note("FIXTURE saved-selection setup: " + weapon + " / " + ship + "; no equipment grant");
        SceneFlowManager.Instance.LoadTutorial(); foreach (var d in Scene("Tutorial")) yield return d;
        H("Ready"); foreach (var d in Dialogue()) yield return d;
    }
    static void InspectGlyphs(string label)
    {
        var lines = new List<string>();
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            text.ForceMeshUpdate(); var info = text.textInfo;
            var visible = info.characterInfo.Take(info.characterCount).Where(c => c.isVisible).ToArray();
            lines.Add(text.name + " overflow=" + text.isTextOverflowing + " visible=" + visible.Length + "/" + info.characterCount + " rect=" + text.rectTransform.rect + " bounds=" + text.textBounds + " colorAlpha=" + text.color.a + " canvasAlpha=" + (text is TextMeshProUGUI ui ? ui.canvasRenderer.GetInheritedAlpha() : -1));
            if (text.name == "HPLabel") Require(visible.Length == 2 && !text.isTextOverflowing, "HP label retains both visible glyphs at original size " + text.fontSize);
        }
        File.WriteAllLines(Dir + label + "-glyphs.txt", lines);
    }
    static IEnumerable<float> Fixtures()
    {
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("ASSISTED PRESENTATION / LIFECYCLE FIXTURES: saved Curse from completed Native-2; precombat ship selection, checkpoint selection and relocation; explicit pickup instances; authoritative state reset/grant for continuity. No boss QA or normal-campaign claim.");
        Require(CursePresentation.TryGetState(out bool cursed) && cursed, "saved Curse resolves in Boot before any player");
        Capture("saved-cursed-boot-native"); yield return .3f;
        Output(1920, 1080); yield return 1; H("BeginRecording", "saved-menu-output"); Capture("saved-cursed-menu-output-1920"); yield return 2; H("EndRecording");

        foreach (var d in FreshTutorial(WeaponTreeType.Shotgun, "shotgun_ship")) yield return d;
        var flow = Object.FindFirstObjectByType<TutorialFlowController>(); flow.SetStep(TutorialStep.AimAndFire);
        yield return .5f; H("BeginRecording", "smooth-shotgun-output");
        Capture("shotgun-smooth-output-1920"); InspectGlyphs("shotgun-output");
        walking = true; Keys(Key.D); desiredAim = new Vector2(1450, 620); desiredFire = true; yield return 1.5f; StopInput(); H("EndRecording");
        Output(480, 270); yield return .5f; Capture("shotgun-smooth-native"); InspectGlyphs("shotgun-native"); yield return .3f;

        // Keep real moving, pooled and static objects alive while only possession changes.
        flow.SetStep(TutorialStep.FindSignalDevice); foreach (var d in Dialogue()) yield return d;
        var relay = (GameObject)Get(flow, "interactionTarget"); FixturePosition(relay.transform.position + Vector3.down * 2);
        var meteor = Object.FindObjectsByType<MeteorObstacle>(FindObjectsSortMode.None).First(m => m.GetComponent<Rigidbody2D>() != null);
        meteor.transform.position = player.transform.position + new Vector3(3, 2);
        Note("FIXTURE moved one existing meteor into inspection viewport; its identity, physics and motion settings retained.");
        var pickups = new List<GameObject>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup.prefab");
        int index = 0;
        foreach (CurrencyType type in new[] { CurrencyType.Credits, CurrencyType.ScrapParts, CurrencyType.StabilizedAlloy })
        {
            var root = Object.Instantiate(prefab, player.transform.position + new Vector3(-3 + index * 1.4f, 3), Quaternion.identity);
            root.GetComponent<RewardPickup>().InitializeCurrency(type, 1, new Vector2(.2f, 0)); pickups.Add(root); index++;
        }
        var heal = Object.Instantiate(prefab, player.transform.position + new Vector3(1.2f, 3), Quaternion.identity);
        heal.GetComponent<RewardPickup>().InitializeHeal(1, new Vector2(.2f, 0)); pickups.Add(heal);
        H("BeginRecording", "live-style-continuity"); yield return 1; Capture("relay-meteor-resources-smooth"); yield return .3f;
        var identities = Object.FindObjectsByType<CurseSpritePresentation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(b => b.GetInstanceID()).OrderBy(x => x).ToArray();
        var position = meteor.transform.position; var rotation = meteor.transform.rotation; var velocity = meteor.GetComponent<Rigidbody2D>().linearVelocity;
        Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset")), "fixture authoritative grant");
        Require(meteor.transform.position == position && meteor.transform.rotation == rotation && meteor.GetComponent<Rigidbody2D>().linearVelocity == velocity, "style switch leaves live meteor pose and velocity untouched");
        Require(identities.SequenceEqual(Object.FindObjectsByType<CurseSpritePresentation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(b => b.GetInstanceID()).OrderBy(x => x)), "no replacement presentation objects");
        yield return .8f; Capture("relay-meteor-resources-pixel"); yield return 1;
        PermanentProgress.Instance.ResetProgress(); yield return .5f; Capture("relay-meteor-resources-reset-smooth"); yield return 1; H("EndRecording");
        foreach (var pickup in pickups) if (pickup != null) Object.Destroy(pickup);

        // Replay just the real core interaction, with an explicit lifecycle interruption before grant.
        flow.SetStep(TutorialStep.RevealPurpleCore);
        foreach (var d in Until(() => flow.CurrentStep == TutorialStep.TravelPurpleCore, "fixture core reveal")) yield return d;
        var core = (GameObject)Get(flow, "alienSignal"); FixturePosition(core.transform.position + Vector3.left * .6f);
        foreach (var d in Until(() => flow.CurrentStep == TutorialStep.InteractPurpleCore, "core ready")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        H("BeginRecording", "core-interruption-retry");
        foreach (var d in Tap("Interact")) yield return d;
        foreach (var d in Until(() => flow.CurrentStep == TutorialStep.CurseTransformation, "core transfer begins")) yield return d;
        yield return .15f; Call(flow, "StopCurseTransformation"); StopInput();
        Require(!PermanentProgress.Instance.HasPersistentStoryTrait(PixelCurseProgressionIds.TraitId), "interruption before grant preserves absence");
        Capture("core-interrupted-smooth"); yield return .3f;
        flow.SetStep(TutorialStep.InteractPurpleCore); yield return .5f;
        foreach (var d in Tap("Interact")) yield return d;
        foreach (var d in Until(() => PermanentProgress.Instance.HasPersistentStoryTrait(PixelCurseProgressionIds.TraitId), "retry actual grant")) yield return d;
        foreach (var d in Until(() => flow.CurrentStep == TutorialStep.SettlementCommunication || flow.CurrentStep > TutorialStep.SettlementCommunication, "retry cleanup")) yield return d;
        var coreRenderer = (SpriteRenderer)Get(flow, "alienSignalCoreRenderer");
        Require(!core.activeInHierarchy || !coreRenderer.enabled || coreRenderer.color.a == 0, "successful retry consumes core with no visible replacement");
        Capture("core-retry-consumed-pixel"); yield return 1; H("EndRecording");

        foreach (var d in FreshTutorial(WeaponTreeType.Sniper, "sniper_ship")) yield return d;
        flow = Object.FindFirstObjectByType<TutorialFlowController>(); flow.SetStep(TutorialStep.AimAndFire); yield return .5f;
        H("BeginRecording", "smooth-sniper-native"); Capture("sniper-smooth-native");
        walking = true; desiredAim = new Vector2(380, 160); desiredFire = true; yield return 1.2f; desiredFire = false; yield return .7f; StopInput(); H("EndRecording");
        InspectGlyphs("sniper-native");
        SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
        Capture("reset-uncursed-menu-native"); Output(1920, 1080); yield return 1; Capture("reset-uncursed-menu-output-1920"); yield return .5f;
        InputSystem.onBeforeUpdate -= FeedScan; StopInput();
        Require(Object.FindFirstObjectByType<MeteorObstacle>() == null && Object.FindFirstObjectByType<RewardPickup>() == null, "world fixtures removed by scene teardown");
        Note("COMPLETE supplemental state/output/interruption fixtures; human feel remains separate.");
    }
}
