using System;
using System.Collections.Generic;
using UnityEngine;

public enum RecoveryMissionState { InProgress, TargetSecured, Completed, NotAchieved, Failed }
public enum RecoveryMissionAssignment { PendingFirstMap, Unassigned, Assigned }

public readonly struct RecoverySupplyEvidence
{
    public readonly bool Verified;
    public readonly int AccessibleScrap;
    public readonly string Reason;
    public RecoverySupplyEvidence(bool verified, int accessibleScrap, string reason)
    { Verified = verified; AccessibleScrap = accessibleScrap; Reason = reason; }

    public static RecoverySupplyEvidence Inspect(ExpeditionMapGenerator map)
    {
        // Local clearance / POI placement does not prove a route from the player to a
        // harvest object and its scattered pickups. Do not count expected drops as proof.
        return new RecoverySupplyEvidence(false, 0, map == null ? "Generated map unavailable." :
            "Generated map has no verified player-accessible deterministic Scrap supply contract " +
            "(" + map.SpawnedHarvestObjects.Count + " harvest placements; none certified)." );
    }
}

[Serializable]
public sealed class RecoveryMissionProgress
{
    [SerializeField] private string missionId;
    [SerializeField] private string conditionId;
    [SerializeField] private int target;
    [SerializeField] private int currentOwned;
    [SerializeField] private RecoveryMissionState state;
    [SerializeField] private bool noticeShown;
    [SerializeField] private List<RecoveryMissionReward> rewards;
    public string MissionId => missionId;
    public string ConditionId => conditionId;
    public int Target => target;
    public int CurrentOwned => currentOwned;
    public int DisplayProgress => Mathf.Min(currentOwned, target);
    public RecoveryMissionState State => state;
    public bool NoticeShown => noticeShown;
    public IReadOnlyList<RecoveryMissionReward> Rewards => rewards;

    internal RecoveryMissionProgress(RecoveryMissionDefinition definition, int owned)
    {
        missionId = definition.MissionId; conditionId = definition.Condition.conditionId;
        target = definition.Condition.target;
        rewards = new List<RecoveryMissionReward>();
        foreach (var reward in definition.Rewards) rewards.Add(reward.Copy());
        Refresh(owned);
    }
    internal void Refresh(int owned)
    {
        if (state >= RecoveryMissionState.Completed) return;
        currentOwned = Mathf.Max(0, owned);
        state = currentOwned >= target ? RecoveryMissionState.TargetSecured : RecoveryMissionState.InProgress;
    }
    internal void MarkNoticeShown() => noticeShown = true;
    internal void Finalize(RecoveryMissionState finalState) => state = finalState;
    internal RecoveryMissionResult Evaluate(string expeditionId, RunEndReason reason, int committed)
    {
        var result = new RecoveryMissionResult
        {
            expeditionId = expeditionId, missionId = missionId, target = target, committedScrap = committed,
            state = reason == RunEndReason.Death || reason == RunEndReason.DebugAbort || reason == RunEndReason.None
                ? RecoveryMissionState.Failed : committed >= target ? RecoveryMissionState.Completed : RecoveryMissionState.NotAchieved
        };
        foreach (var reward in rewards) result.rewards.Add(reward.Copy());
        return result;
    }
}

[Serializable]
public sealed class RecoveryMissionResult
{
    public string expeditionId, missionId;
    public int target, committedScrap;
    public RecoveryMissionState state;
    public bool rewardGranted;
    public List<RecoveryMissionReward> rewards = new List<RecoveryMissionReward>();
    public string ReceiptKey => expeditionId + ":" + missionId;
}

public partial class RunContext
{
    [SerializeField] private string expeditionId;
    [SerializeField] private RecoveryMissionAssignment recoveryAssignment;
    [SerializeField] private string recoveryAssignmentReason;
    [SerializeField] private RecoveryMissionProgress recoveryMission;
    public string ExpeditionId => expeditionId;
    public RecoveryMissionAssignment RecoveryAssignment => recoveryAssignment;
    public string RecoveryAssignmentReason => recoveryAssignmentReason;
    public RecoveryMissionProgress RecoveryMission => recoveryMission;

    private void BeginRecoveryMission()
    {
        expeditionId = Guid.NewGuid().ToString("N");
        recoveryAssignment = RecoveryMissionAssignment.PendingFirstMap;
        recoveryAssignmentReason = null; recoveryMission = null;
    }
    internal bool AssignRecoveryMission(RecoveryMissionDefinition definition, RecoverySupplyEvidence supply)
    {
        if (!isActive || recoveryAssignment != RecoveryMissionAssignment.PendingFirstMap) return false;
        recoveryAssignment = RecoveryMissionAssignment.Unassigned;
        if (definition == null) recoveryAssignmentReason = "Recovery mission definition missing.";
        else if (!definition.MissionEnabled) recoveryAssignmentReason = "Production mission disabled pending reward approval and verified supply.";
        else if (!definition.Validate(out recoveryAssignmentReason)) { }
        else if (!supply.Verified) recoveryAssignmentReason = supply.Reason ?? "Accessible supply evidence unavailable.";
        else if (supply.AccessibleScrap < definition.Condition.target) recoveryAssignmentReason = "Verified first-map Scrap supply is below target.";
        else if ((long)definition.Condition.target * GetCargoWeight(CurrencyType.ScrapParts) > MaxCargoCapacity)
            recoveryAssignmentReason = "Current maximum cargo cannot hold the target Scrap.";
        else
        {
            recoveryMission = new RecoveryMissionProgress(definition, wallet.PendingScrapParts);
            recoveryAssignment = RecoveryMissionAssignment.Assigned; recoveryAssignmentReason = null;
        }
        return true;
    }
    internal void RefreshRecoveryMission() => recoveryMission?.Refresh(wallet.PendingScrapParts);
    internal void MarkRecoveryNoticeShown() => recoveryMission?.MarkNoticeShown();
    internal RecoveryMissionResult EvaluateRecoveryMission(RunEndReason reason, int committed) =>
        recoveryMission?.Evaluate(expeditionId, reason, committed);
    internal void FinalizeRecoveryMission(RecoveryMissionResult result)
    { if (result != null) recoveryMission?.Finalize(result.state); }
}
