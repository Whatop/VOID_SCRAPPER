using System;
using UnityEngine;

public partial class RunManager
{
    [SerializeField] private RecoveryMissionDefinition recoveryMissionDefinition;
    public event Action RecoveryMissionChanged;

    private void OnEnable()
    {
        if (Instance != this) return;
        ExpeditionMapGenerator.AnyMapGenerated -= HandleRecoveryMapGenerated;
        ExpeditionMapGenerator.AnyMapGenerated += HandleRecoveryMapGenerated;
        UnsubscribeWallet();
        if (HasActiveRun)
        {
            currentRun.Wallet.Changed += HandleWalletChanged;
            currentRun.RefreshRecoveryMission();
        }
    }

    private void HandleRecoveryMapGenerated(ExpeditionMapGenerator map)
    {
        if (!HasActiveRun || IsCompletingRun || map == null ||
            map.gameObject.scene.name != (SceneFlowManager.Instance != null ? SceneFlowManager.Instance.ExpeditionSceneName : "Expedition")) return;
        if (currentRun.AssignRecoveryMission(recoveryMissionDefinition, RecoverySupplyEvidence.Inspect(map)))
        {
            Debug.Log("Recovery mission assignment: " + currentRun.RecoveryAssignment + " " + currentRun.RecoveryAssignmentReason, this);
            RecoveryMissionChanged?.Invoke();
        }
    }

    public void MarkRecoveryNoticeShown()
    { if (HasActiveRun && !IsCompletingRun) currentRun.MarkRecoveryNoticeShown(); }

    // CreateRunResult only reads the wallet/config and builds a snapshot. Completion,
    // progression, receipts, audio and saves remain exclusively in CompleteRun.
    public bool TryPreviewEmergencyReturn(out RunResultData preview)
    {
        preview = null;
        if (!HasActiveRun || IsCompletingRun) return false;
        preview = CreateRunResult(RunEndReason.EmergencyReturn, currentRun);
        preview.recoveryMission = currentRun.EvaluateRecoveryMission(RunEndReason.EmergencyReturn, preview.committedScrapParts);
        return true;
    }
}
