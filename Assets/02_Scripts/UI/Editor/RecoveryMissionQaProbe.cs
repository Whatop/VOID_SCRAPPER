using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Reuses the established recorder/input/isolated-save harness; never starts boss QA.
public static class RecoveryMissionQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void SetQ(string n, object value) => Harness.GetField(n, Static).SetValue(null, value);
    static object Call(string n, params object[] args) => Harness.GetMethod(n, Static).Invoke(null, args);
    static IEnumerable<float> Steps(string n, params object[] args) => (IEnumerable<float>)Call(n, args);
    static object Get(object o, string n) => o.GetType().GetField(n, Fields).GetValue(o);
    static void Set(object o, string n, object value) => o.GetType().GetField(n, Fields).SetValue(o, value);
    static object Invoke(object o, string n, params object[] args) => o.GetType().GetMethod(n, Fields).Invoke(o, args);
    static void Note(string s) => Call("Note", s);
    static void Require(bool ok, string s) { if (!ok) throw new Exception(s); }
    static void Keys(params Key[] keys) => Call("Keys", (object)keys);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static RunContext Run => RunManager.Instance.CurrentRun;
    static string stage = "setup";
    public static string State() => stage;
    public static void DriveCombat() { }
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        { Keys(); SetQ("desiredFire", false); SetQ("desiredDash", false); Note("USER ESCAPE: stopped; no retry"); throw new OperationCanceledException("User Escape"); }
    }
    public static void RunProbe() => DefenseOverseerQaProbe.RunScenario(typeof(RecoveryMissionQaProbe), "Logs/RecoveryMissionPhase1QA/", "Native");
    static void Capture(string name)
    {
        stage = name; Call("Capture", name);
        foreach (var text in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("RecoveryMission")))
        { text.ForceMeshUpdate(); Note("UI " + name + " " + text.name + " overflow=" + text.isTextOverflowing + " font=" + text.fontSize + " text=" + text.text.Replace('\n', '|')); }
    }
    static void FixtureAssignment()
    {
        // Explicit controlled supply proof; production was already checked Unassigned.
        // This is not an eligibility or naturally assigned campaign claim.
        var config = RecoveryMissionTests.TestDefinition();
        Set(Run, "recoveryAssignment", RecoveryMissionAssignment.PendingFirstMap);
        Invoke(Run, "AssignRecoveryMission", config, new RecoverySupplyEvidence(true, 40, "TEST ONLY accessible supply fixture"));
        Object.Destroy(config); Invoke(RunManager.Instance, "HandleWalletChanged");
        Require(Run.RecoveryMission != null, "Fixture assignment");
    }
    static RewardPickup FixturePickup(int amount)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup.prefab");
        var pickup = Object.Instantiate(prefab, Player.transform.position + Vector3.right * .7f, Quaternion.identity).GetComponent<RewardPickup>();
        pickup.InitializeCurrency(CurrencyType.ScrapParts, amount, Vector2.zero);
        Note("CONTROLLED PICKUP placement: production prefab, indivisible Scrap bundle=" + amount + "; real collection/input path.");
        return pickup;
    }
    static IEnumerable<float> Click(object owner, string field)
    { foreach (var d in Steps("ClickUi", (Button)Get(owner, field))) yield return d; }
    static IEnumerable<float> ContinueResult()
    {
        yield return 3;
        var result = Object.FindFirstObjectByType<RunResultPanelUI>();
        foreach (var d in Click(result, "continueButton")) yield return d;
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Capture(stage + "-Settlement"); yield return .2f;
    }
    static IEnumerable<float> StartExpedition()
    {
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach (var d in Steps("Scene", "Expedition")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Call("Ready"); SetQ("walking", true); Keys();
        Note("Loadout: " + JsonUtility.ToJson(Run));
        Require(Run.RecoveryAssignment == RecoveryMissionAssignment.Unassigned && Run.RecoveryMission == null, "Production remains unassigned and hidden");
    }
    public static IEnumerable<float> Check()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot", 80f)) yield return d;
        Call("InstallInputLoop");
        Note("VALIDATION ONLY: isolated seeded access/history profile; no normal save. Direct expedition launch. MG/selected saved ship and production loadout (logged below). Supply-proof override and placed production pickup bundles are explicit fixtures. No boss gameplay, health assistance, combat teleport, or balance edits. UI interactions use virtual input. Controlled safe/death results are not campaign victories.");
        foreach (var d in StartExpedition()) yield return d;
        var map = Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        Note("Production supply audit: " + RecoverySupplyEvidence.Inspect(map).Reason);
        foreach (var group in map.SpawnedHarvestObjects.Where(h => h != null).GroupBy(h => h.GetComponent<RewardDropper>()?.RewardDefinition))
            Note("Generated harvest loot (NOT reachable guarantee): " + (group.Key != null ? group.Key.name : "none") + " count=" + group.Count() +
                " fixed=" + (group.Key == null ? "none" : string.Join(";", group.Key.FixedRewards.Select(r => r.CurrencyType + ":" + r.Amount))));
        Call("BeginRecording", "InputCollectionDiscardEmergency"); Capture("01-production-disabled"); yield return .3f;
        FixtureAssignment();
        foreach (var d in Steps("Until", (Func<bool>)(() => Run.RecoveryMission.NoticeShown), "Deferred one-time start notice", 12f)) yield return d;
        yield return .4f; Capture("02-assignment-notice"); yield return 4f;
        Capture("02-assigned-field-and-recovery"); yield return .3f;
        FixturePickup(30); Keys(Key.D); yield return .12f; Keys(); yield return 1.5f;
        Require(Run.Wallet.PendingScrapParts == 30, "Production pickup collected 30"); Capture("03-owned-30"); yield return .3f;
        FixturePickup(10); yield return 1.8f;
        Require(Run.Wallet.PendingScrapParts == 40, "Production pickup collected to 40"); Capture("04-target-secured"); yield return .3f;
        Keys(Key.E); yield return .15f; Keys(); yield return .6f;
        var panel = Object.FindFirstObjectByType<PlayerBuildStatusPanelUI>();
        foreach (var d in Click(panel, "cargoTabButton")) yield return d;
        yield return .2f;
        foreach (var d in Click(panel, "cargoAutoPickupButton")) yield return d;
        foreach (var d in Click(panel, "cargoQuantityHalfButton")) yield return d;
        foreach (var d in Click(panel, "cargoJettisonButton")) yield return d;
        Require(Run.Wallet.PendingScrapParts == 20, "Input-driven half discard"); Capture("05-cargo-discard"); yield return .3f;
        Keys(Key.E); yield return .15f; Keys(); yield return .4f; Capture("06-progress-decreased"); yield return .3f;
        Require(Run.RecoveryMission.State == RecoveryMissionState.InProgress, "HUD owner reversed immediately");
        Note("Manual pickup limitation retained: production pickup layer 0 is excluded by the saved PlayerInteractor mask 4352. Prior attempt F found no target. No pickup/input balance correction in this pass.");
        Keys(Key.E); yield return .15f; Keys(); yield return .5f;
        foreach (var d in Click(panel, "cargoAutoPickupButton")) yield return d;
        Keys(Key.E); yield return .15f; Keys(); yield return .5f;
        if (Run.Wallet.PendingScrapParts < 40) FixturePickup(40 - Run.Wallet.PendingScrapParts);
        yield return 1.8f;
        Require(Run.Wallet.PendingScrapParts == 40, "Production auto collection restored target after discard");
        Capture("07-target-restored"); yield return .3f;
        var emergency = Player.GetComponent<EmergencyReturnController>();
        Keys(Key.R); yield return .8f;
        Require(emergency.IsPreparing, "R starts production anchor preparation"); Capture("08-emergency-estimate"); yield return .3f;
        var estimate = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Single(t => t.name == "RecoveryMissionEstimate");
        Require(estimate.text.Contains("40") && estimate.text.Contains("35") && estimate.text.Contains("예상") && !estimate.isTextOverflowing,
            "Real gauge must retain complete mission estimate text");
        Keys(Key.R, Key.D); yield return .15f; Keys(); yield return .35f;
        Require(!emergency.IsPreparing && Run.RecoveryMission.State == RecoveryMissionState.TargetSecured, "Movement cancels preparation, keeps mission"); Capture("09-preparation-cancelled"); yield return .3f;
        RunManager.Instance.TryPreviewEmergencyReturn(out var preview); Note("Expected Scrap import=" + preview.committedScrapParts);
        RunResultData actual = null; Action<RunResultData> ended = r => actual = r;
        RunManager.Instance.RunEnded += ended;
        Keys(Key.R); yield return (float)Invoke(emergency, "GetPrepareDuration") + .3f; Keys();
        foreach (var d in Steps("Until", (Func<bool>)(() => actual != null), "Input emergency settlement", 20f)) yield return d;
        RunManager.Instance.RunEnded -= ended;
        Require(actual.committedScrapParts == preview.committedScrapParts, "Preview matches actual input-driven emergency settlement");
        yield return 3; Capture("10-emergency-result");
        foreach (var d in ContinueResult()) yield return d;
        Call("EndRecording");
        foreach (var reason in new[] { RunEndReason.SafeReturn, RunEndReason.Death })
        {
            foreach (var d in StartExpedition()) yield return d;
            FixtureAssignment(); Run.Wallet.Add(CurrencyType.ScrapParts, reason == RunEndReason.Death ? 80 : 40);
            Note("CONTROLLED END STATE: " + reason + "; wallet seeded for settlement test, no boss or normal combat acceptance.");
            Call("BeginRecording", "Fixture-" + reason);
            RunManager.Instance.CompleteRun(reason); yield return 3; Capture("11-fixture-" + reason);
            foreach (var d in ContinueResult()) yield return d;
            Call("EndRecording");
        }
        Keys(); SetQ("walking", false); Note("PASS native presentation / input collection-discard-preparation-cancel-emergency / fixture safe and death / result continuation to Settlement. Human feel and production eligibility remain unvalidated.");
    }
}
