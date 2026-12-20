using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class RecoveryMissionTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Flags).Invoke(o, args);
    static void Set(object o, string n, object value) => o.GetType().GetField(n, Flags).SetValue(o, value);
    readonly List<Object> owned = new List<Object>();
    RunManager manager, oldManager;
    PermanentProgress progress, oldProgress;
    AudioManager oldAudio;
    RecoveryMissionDefinition definition;
    RunContext run;

    public static RecoveryMissionDefinition TestDefinition()
    {
        var d = ScriptableObject.CreateInstance<RecoveryMissionDefinition>();
        d.name = "TEST ONLY - illustrative Alloy x1 is NOT approved production balance";
        Set(d, "missionEnabled", true);
        Set(d, "rewards", new List<RecoveryMissionReward> { new RecoveryMissionReward {
            rewardId = "TEST_ONLY_ALLOY_1", missionId = RecoveryMissionDefinition.Phase1Id,
            currency = CurrencyType.StabilizedAlloy, amount = 1 } });
        return d;
    }
    T Component<T>() where T : Component
    { var go = new GameObject(typeof(T).Name + " mission test"); go.SetActive(false); owned.Add(go); return go.AddComponent<T>(); }
    [SetUp] public void Setup()
    {
        oldManager = RunManager.Instance; oldProgress = PermanentProgress.Instance; oldAudio = AudioManager.Instance;
        manager = Component<RunManager>(); progress = Component<PermanentProgress>();
        typeof(RunManager).GetProperty("Instance").SetValue(null, manager);
        typeof(PermanentProgress).GetProperty("Instance").SetValue(null, progress);
        definition = TestDefinition(); owned.Add(definition);
        run = new RunContext(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        Set(manager, "currentRun", run); Set(manager, "recoveryMissionDefinition", definition);
        Call(manager, "OnEnable");
    }
    [TearDown] public void Cleanup()
    {
        Call(manager, "OnDisable");
        for (int i = owned.Count - 1; i >= 0; i--) if (owned[i] != null) Object.DestroyImmediate(owned[i]);
        owned.Clear();
        if (oldAudio == null && AudioManager.Instance != null) Object.DestroyImmediate(AudioManager.Instance.gameObject);
        typeof(RunManager).GetProperty("Instance").SetValue(null, oldManager);
        typeof(PermanentProgress).GetProperty("Instance").SetValue(null, oldProgress);
    }
    bool Assign(int supply = 40, bool verified = true) => (bool)Call(run, "AssignRecoveryMission", definition,
        new RecoverySupplyEvidence(verified, supply, "TEST ONLY controlled supply evidence"));
    RunResultData Result(RunEndReason reason)
    {
        var r = (RunResultData)Call(manager, "CreateRunResult", reason, run);
        r.recoveryMission = (RecoveryMissionResult)Call(run, "EvaluateRecoveryMission", reason, r.committedScrapParts);
        return r;
    }
    [Test] public void ProductionDefinitionIsBoundDisabledAndHasNoIllustrativeReward()
    {
        var d = AssetDatabase.LoadAssetAtPath<RecoveryMissionDefinition>(RecoveryMissionAuthoring.DefinitionPath);
        Assert.That(d, Is.Not.Null); Assert.That(d.MissionEnabled, Is.False); Assert.That(d.Rewards, Is.Empty);
        Assert.That(d.Validate(out var reason), Is.False); Assert.That(reason, Does.Contain("approval"));
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity", OpenSceneMode.Additive);
        try
        {
            var owner = AuthoredRuntimeFixture.Single<RunManager>(scene);
            Assert.That(new SerializedObject(owner).FindProperty("recoveryMissionDefinition").objectReferenceValue, Is.SameAs(d));
            var result = AuthoredRuntimeFixture.Single<RunResultPanelUI>(scene);
            Assert.That(new SerializedObject(result).FindProperty("recoveryMissionResultText").objectReferenceValue, Is.Not.Null);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
    [Test] public void ExpeditionPresentationBindingsAreSaved()
    {
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity", OpenSceneMode.Additive);
        try
        {
            Assert.That(new SerializedObject(AuthoredRuntimeFixture.Single<ExpeditionHUD>(scene)).FindProperty("recoveryMissionText").objectReferenceValue, Is.Not.Null);
            var owner = new SerializedObject(AuthoredRuntimeFixture.Single<EmergencyReturnGaugeUI>(scene));
            var preview = owner.FindProperty("recoveryPreviewText").objectReferenceValue;
            Assert.That(preview, Is.Not.Null);
            var gauge = (GaugeBarUI)owner.FindProperty("gauge").objectReferenceValue;
            Assert.That(gauge.ValueText, Is.SameAs(owner.FindProperty("messageText").objectReferenceValue));
            Assert.That(gauge.ValueText, Is.Not.SameAs(preview), "The gauge must never overwrite the mission estimate with a percentage.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
    [TestCase("missing_id")] [TestCase("condition_ref")] [TestCase("unsupported")] [TestCase("target")]
    [TestCase("reward_id")] [TestCase("reward_ref")] [TestCase("reward_amount")] [TestCase("reward_currency")]
    [TestCase("duplicate_reward")] [TestCase("missing_reward")]
    public void InvalidConfigurationCannotAssign(string fault)
    {
        var row = definition.Rewards[0];
        switch (fault)
        {
            case "missing_id": Set(definition, "missionId", ""); break;
            case "condition_ref": definition.Condition.missionId = "bad"; break;
            case "unsupported": definition.Condition.conditionType = (RecoveryMissionConditionType)99; break;
            case "target": definition.Condition.target = 0; break;
            case "reward_id": row.rewardId = ""; break;
            case "reward_ref": row.missionId = "bad"; break;
            case "reward_amount": row.amount = 0; break;
            case "reward_currency": row.currency = CurrencyType.Credits; break;
            case "duplicate_reward": Set(definition, "rewards", new List<RecoveryMissionReward> { row, row }); break;
            case "missing_reward": Set(definition, "rewards", null); break;
        }
        Assert.That(definition.Validate(out var reason), Is.False); Assert.That(reason, Is.Not.Empty);
        Assign(); Assert.That(run.RecoveryAssignment, Is.EqualTo(RecoveryMissionAssignment.Unassigned));
        Assert.That(run.RecoveryMission, Is.Null);
    }
    [TestCase(39, true, 100, 2, false)] [TestCase(40, true, 80, 2, true)]
    [TestCase(40, true, 79, 2, false)] [TestCase(40, true, 120, 3, true)]
    [TestCase(40, true, 119, 3, false)] [TestCase(9999, false, 100, 2, false)]
    public void AssignmentRequiresVerifiedSupplyAndAuthoritativeCargo(int supply, bool verified, int capacity, int weight, bool expected)
    {
        run.SetCargoRule(capacity, .7f, weight); Assign(supply, verified);
        Assert.That(run.RecoveryMission != null, Is.EqualTo(expected));
    }
    [TestCase(true)] [TestCase(false)] public void AssignmentIsOnceIncludingUnassignedAcrossRegions(bool enabled)
    {
        Set(definition, "missionEnabled", enabled); Assert.That(Assign(), Is.True);
        var mission = run.RecoveryMission; var id = run.ExpeditionId;
        Set(definition, "missionEnabled", true); run.PrepareNextRegion(ExpeditionDepth.DeepZone1, SeaRegionType.DenseDebris);
        Assert.That(Assign(999), Is.False); Assert.That(run.RecoveryMission, Is.SameAs(mission)); Assert.That(run.ExpeditionId, Is.EqualTo(id));
        run.Begin(WeaponTreeType.Shotgun, ExpeditionDepth.Normal);
        Assert.That(run.ExpeditionId, Is.Not.EqualTo(id)); Assert.That(run.RecoveryMission, Is.Null);
        Assert.That(run.RecoveryAssignment, Is.EqualTo(RecoveryMissionAssignment.PendingFirstMap)); Assert.That(Assign(), Is.True);
    }
    [Test] public void ProgressUsesWalletIncludingSpendAndDiscardAndKeepsOverflowOwnership()
    {
        Assign(); int events = 0; manager.RecoveryMissionChanged += () => events++;
        run.Wallet.Add(CurrencyType.ScrapParts, 30); Assert.That(run.RecoveryMission.CurrentOwned, Is.EqualTo(30));
        manager.AddCurrency(CurrencyType.ScrapParts, 10); Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.TargetSecured));
        manager.TryRemoveCargoCurrency(CurrencyType.ScrapParts, 10); Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.InProgress));
        run.Wallet.Add(CurrencyType.ScrapParts, 20); Assert.That(run.RecoveryMission.DisplayProgress, Is.EqualTo(40));
        Assert.That(run.Wallet.PendingScrapParts, Is.EqualTo(50)); Assert.That(events, Is.EqualTo(4));
        run.PrepareNextRegion(ExpeditionDepth.DeepZone1, SeaRegionType.DenseDebris);
        definition.Rewards[0].amount = 999;
        Assert.That(run.RecoveryMission.CurrentOwned, Is.EqualTo(50)); Assert.That(run.RecoveryMission.Rewards[0].amount, Is.EqualTo(1));
    }
    [Test] public void DisableReenableAndEndingCleanUpWalletSubscription()
    {
        Assign(); int events = 0; manager.RecoveryMissionChanged += () => events++;
        Call(manager, "OnDisable"); run.Wallet.Add(CurrencyType.ScrapParts, 30); Assert.That(events, Is.Zero);
        Call(manager, "OnEnable"); Call(manager, "OnEnable"); run.Wallet.Add(CurrencyType.ScrapParts, 10);
        Assert.That(events, Is.EqualTo(1)); Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.TargetSecured));
        manager.CompleteRun(RunEndReason.SafeReturn); run.Wallet.Add(CurrencyType.ScrapParts, 1); Assert.That(events, Is.EqualTo(1));
    }
    [TestCase(RunEndReason.SafeReturn, 40, RecoveryMissionState.Completed, 40)]
    [TestCase(RunEndReason.SafeReturn, 39, RecoveryMissionState.NotAchieved, 39)]
    [TestCase(RunEndReason.FinalVictory, 50, RecoveryMissionState.Completed, 50)]
    [TestCase(RunEndReason.Death, 80, RecoveryMissionState.Failed, 40)]
    [TestCase(RunEndReason.DebugAbort, 40, RecoveryMissionState.Failed, 0)]
    public void EndingUsesCommittedAmountAndPreservesOrdinaryIncome(RunEndReason reason, int ownedAmount, RecoveryMissionState state, int committed)
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, ownedAmount);
        var result = manager.CompleteRun(reason);
        Assert.That(result.recoveryMission.state, Is.EqualTo(state)); Assert.That(run.RecoveryMission.State, Is.EqualTo(state));
        Assert.That(result.committedScrapParts, Is.EqualTo(committed)); Assert.That(progress.ScrapParts, Is.EqualTo(committed));
        Assert.That(progress.StabilizedAlloy, Is.EqualTo(state == RecoveryMissionState.Completed ? 1 : 0));
        Assert.That(run.Wallet.PendingScrapParts, Is.EqualTo(ownedAmount)); Assert.That(manager.CompleteRun(reason), Is.Null);
    }
    [TestCase(100, .7f, 40, 0, 0, 35)] [TestCase(144, .7f, 40, 1, 0, 40)]
    [TestCase(144, .7f, 40, 4, 2, 30)] [TestCase(144, .7f, 40, 3, 0, 38)]
    [TestCase(100, 0f, 40, 0, 0, 0)]
    public void PreviewIsPureAndMatchesActualPacking(int capacity, float ratio, int scrap, int core, int alloy, int expected)
    {
        Assign(); run.SetCargoRule(capacity, ratio); run.Wallet.Add(CurrencyType.ScrapParts, scrap);
        run.Wallet.Add(CurrencyType.CoreShards, core); run.Wallet.Add(CurrencyType.StabilizedAlloy, alloy);
        string before = JsonUtility.ToJson(progress.CreateSaveData());
        Assert.That(manager.TryPreviewEmergencyReturn(out var preview), Is.True);
        Assert.That(preview.committedScrapParts, Is.EqualTo(expected)); Assert.That(preview.recoveryMission.rewardGranted, Is.False);
        Assert.That(run.IsActive, Is.True); Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.TargetSecured));
        Assert.That(JsonUtility.ToJson(progress.CreateSaveData()), Is.EqualTo(before)); Assert.That(run.Wallet.PendingScrapParts, Is.EqualTo(scrap));
        var actual = manager.CompleteRun(RunEndReason.EmergencyReturn);
        Assert.That(actual.committedScrapParts, Is.EqualTo(preview.committedScrapParts));
        Assert.That(actual.committedCoreShards, Is.EqualTo(preview.committedCoreShards));
        Assert.That(actual.committedStabilizedAlloy, Is.EqualTo(preview.committedStabilizedAlloy));
        Assert.That(actual.recoveryMission.state, Is.EqualTo(preview.recoveryMission.state));
    }
    [Test] public void ProtectedCoreDoesNotAlterScrapProjectionOrSelfSatisfyMission()
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 39); run.Wallet.Add(CurrencyType.CoreShards, 4);
        Set(run, "guaranteedBossCoreShardsThisRun", 4);
        manager.TryPreviewEmergencyReturn(out var preview);
        Assert.That(preview.committedCoreShards, Is.EqualTo(4)); Assert.That(preview.recoveryMission.state, Is.EqualTo(RecoveryMissionState.NotAchieved));
        var actual = manager.CompleteRun(RunEndReason.EmergencyReturn);
        Assert.That(actual.committedScrapParts, Is.EqualTo(preview.committedScrapParts)); Assert.That(actual.committedCoreShards, Is.EqualTo(4));
    }
    [Test] public void ReceiptAndCurrencyAreAtomicToCallbacksAndSurviveSaveReloadReplay()
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 40); var result = Result(RunEndReason.SafeReturn);
        int callbacks = 0;
        progress.Changed += () => { callbacks++; Assert.That(progress.ScrapParts, Is.EqualTo(40));
            Assert.That(progress.CreateSaveData().recoveryMissionReceipts, Does.Contain(result.recoveryMission.ReceiptKey)); progress.ApplyRunResult(result); };
        progress.ApplyRunResult(result); Assert.That(callbacks, Is.GreaterThan(0));
        var saved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(progress.CreateSaveData()));
        var reloaded = Component<PermanentProgress>(); reloaded.LoadFromSave(saved);
        reloaded.ApplyRunResult(JsonUtility.FromJson<RunResultData>(JsonUtility.ToJson(result)));
        Assert.That(reloaded.ScrapParts, Is.EqualTo(40)); Assert.That(reloaded.StabilizedAlloy, Is.EqualTo(1)); Assert.That(reloaded.TotalRunCount, Is.EqualTo(1));
    }
    [Test] public void OldSaveAndUnassignedRunUseExistingSettlement()
    {
        progress.LoadFromSave(JsonUtility.FromJson<SaveData>("{\"version\":8,\"scrapParts\":7}"));
        Assert.That(progress.CreateSaveData().recoveryMissionReceipts, Is.Empty);
        run.Wallet.Add(CurrencyType.ScrapParts, 40); var result = manager.CompleteRun(RunEndReason.SafeReturn);
        Assert.That(result.recoveryMission, Is.Null); Assert.That(progress.ScrapParts, Is.EqualTo(47)); Assert.That(progress.StabilizedAlloy, Is.Zero);
    }
    [Test] public void FieldOperationLatchRemainsIndependent()
    {
        Assign(); Assert.That(run.EstablishRecoveryOperation(), Is.True); Assert.That(run.CompleteRecoveryOperation(), Is.True);
        Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.InProgress));
        run.Wallet.Add(CurrencyType.ScrapParts, 40); run.Wallet.TrySpend(CurrencyType.ScrapParts, 10);
        Assert.That(run.RecoveryOperationCompleted, Is.True); Assert.That(run.CompleteRecoveryOperation(), Is.False);
        Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.InProgress));
    }
    [Test] public void RepeatedRealMapReadyCallbacksDoNotRetryUnverifiedSupply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity", OpenSceneMode.Additive);
        try
        {
            var map = AuthoredRuntimeFixture.Single<ExpeditionMapGenerator>(scene);
            int notices = 0; manager.RecoveryMissionChanged += () => notices++;
            var callback = (Action<ExpeditionMapGenerator>)typeof(ExpeditionMapGenerator)
                .GetField("AnyMapGenerated", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            callback(map); callback(map);
            Assert.That(run.RecoveryAssignment, Is.EqualTo(RecoveryMissionAssignment.Unassigned));
            Assert.That(run.RecoveryAssignmentReason, Does.Contain("no verified")); Assert.That(notices, Is.EqualTo(1));
            run.PrepareNextRegion(ExpeditionDepth.DeepZone1, SeaRegionType.DenseDebris); callback(map);
            Assert.That(notices, Is.EqualTo(1)); Assert.That(run.RecoveryMission, Is.Null);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
    [Test] public void ExplicitAbandonFailsMissionWithoutCreatingASecondIncomePath()
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 40);
        Assert.That(manager.AbandonActiveRunWithoutRewards(), Is.True);
        Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.Failed));
        Assert.That(progress.ScrapParts, Is.Zero); Assert.That(progress.StabilizedAlloy, Is.Zero);
        Assert.That(manager.CurrentRun, Is.Null);
    }
    [Test] public void EmergencyPreparationCancellationDoesNotChangeMission()
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 40);
        var controller = Component<EmergencyReturnController>(); Set(controller, "isPreparing", true);
        Call(controller, "CancelEmergencyReturn", false, null);
        Assert.That(controller.IsPreparing, Is.False); Assert.That(run.IsActive, Is.True);
        Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.TargetSecured));
        Assert.That(progress.CreateSaveData().recoveryMissionReceipts, Is.Empty);
    }
    [Test] public void SaveManagerRoundTripKeepsReceiptWithCurrency()
    {
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 40); var result = Result(RunEndReason.SafeReturn);
        progress.ApplyRunResult(result);
        var save = Component<SaveManager>();
        var directory = Path.Combine(Path.GetTempPath(), "VoidRecoveryMission-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory); var path = Path.Combine(directory, "fixture.json"); Set(save, "fileName", path);
        save.Save(progress);
        Assert.That(File.Exists(path), Is.True);
        var reloaded = Component<PermanentProgress>(); reloaded.LoadFromSave(save.LoadOrCreate()); reloaded.ApplyRunResult(result);
        Assert.That(reloaded.ScrapParts, Is.EqualTo(40)); Assert.That(reloaded.StabilizedAlloy, Is.EqualTo(1));
        Assert.That(reloaded.CreateSaveData().recoveryMissionReceipts, Has.Count.EqualTo(1));
        // Leave the isolated file available for a failed-test investigation; never use the player save.
        TestContext.WriteLine("Isolated save fixture: " + path);
    }
    [Test] public void HudRebindAndDisableBalanceSubscriptionsAndHideOnlyNewLabel()
    {
        Assign();
        var hud = Component<ExpeditionHUD>(); var label = Component<TMPro.TextMeshProUGUI>();
        Set(hud, "recoveryMissionText", label);
        label.rectTransform.anchoredPosition = new Vector2(0, -52);
        var field = Component<CanvasGroup>(); field.alpha = 1;
        Set(hud, "operationRoot", field.gameObject); Set(hud, "operationCanvasGroup", field);
        int before = Subscribers(manager, "RecoveryMissionChanged");
        Call(hud, "BindRecoveryMission"); Call(hud, "BindRecoveryMission");
        Assert.That(Subscribers(manager, "RecoveryMissionChanged"), Is.EqualTo(before + 1));
        Assert.That(label.gameObject.activeSelf, Is.True);
        Call(hud, "UpdateRecoveryNotice");
        Assert.That(label.rectTransform.anchoredPosition.y, Is.EqualTo(-52), "Inactive field panel with alpha=1 is not visible.");
        field.gameObject.SetActive(true); Call(hud, "UpdateRecoveryNotice");
        Assert.That(label.rectTransform.anchoredPosition.y, Is.EqualTo(-98), "Visible field briefing gets separate rows.");
        field.gameObject.SetActive(false);
        Call(hud, "UnbindRecoveryMission");
        Assert.That(Subscribers(manager, "RecoveryMissionChanged"), Is.EqualTo(before));
        Assert.That(label.gameObject.activeSelf, Is.False);
        Call(hud, "BindRecoveryMission");
        Assert.That(label.gameObject.activeSelf, Is.True); Call(hud, "UnbindRecoveryMission");
    }
    static int Subscribers(object owner, string field) =>
        ((Delegate)owner.GetType().GetField(field, Flags).GetValue(owner))?.GetInvocationList().Length ?? 0;
    [Test] public void ScrapRewardCannotCompleteItsOwnCondition()
    {
        definition.Rewards[0].currency = CurrencyType.ScrapParts; definition.Rewards[0].amount = 10;
        Assign(); run.Wallet.Add(CurrencyType.ScrapParts, 39);
        var result = manager.CompleteRun(RunEndReason.SafeReturn);
        Assert.That(result.recoveryMission.state, Is.EqualTo(RecoveryMissionState.NotAchieved));
        Assert.That(progress.ScrapParts, Is.EqualTo(39)); Assert.That(result.recoveryMission.rewardGranted, Is.False);
    }
    [Test] public void ExistingFieldOperationStillAwardsCargoImmediatelyAndOnlyOnce()
    {
        Assign(); run.EstablishRecoveryOperation(); run.Wallet.Add(CurrencyType.ScrapParts, 40);
        var operation = Component<ExpeditionOperationController>();
        Set(operation, "enableRunBriefing", true); Set(operation, "state", ExpeditionOperationState.Identified);
        Set(operation, "operationType", ExpeditionOperationType.HighValueSalvage); Set(operation, "resolvedHudDuration", 0f);
        Call(operation, "CompleteOperation"); Call(operation, "CompleteOperation");
        Assert.That(run.RecoveryOperationCompleted, Is.True);
        Assert.That(run.Wallet.PendingStabilizedAlloy, Is.EqualTo(1), "Existing field reward is still immediate cargo.");
        Assert.That(progress.StabilizedAlloy, Is.Zero, "New recovery reward waits for settlement.");
        Assert.That(run.RecoveryMission.State, Is.EqualTo(RecoveryMissionState.TargetSecured));
        var result = manager.CompleteRun(RunEndReason.SafeReturn);
        Assert.That(result.committedStabilizedAlloy, Is.EqualTo(1), "Base cargo remains distinct from the extra reward.");
        Assert.That(progress.StabilizedAlloy, Is.EqualTo(2)); Assert.That(result.recoveryMission.rewardGranted, Is.True);
    }
}
