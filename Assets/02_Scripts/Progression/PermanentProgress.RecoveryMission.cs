using System.Collections.Generic;
using UnityEngine;

public partial class PermanentProgress
{
    [SerializeField] private List<string> recoveryMissionReceipts = new List<string>();

    private bool ApplyRecoveryMissionSettlement(RunResultData result)
    {
        var mission = result.recoveryMission;
        if (mission == null) return false; // Existing field/unassigned settlement unchanged.
        if (string.IsNullOrWhiteSpace(mission.expeditionId) || mission.missionId != RecoveryMissionDefinition.Phase1Id)
            throw new System.InvalidOperationException("Recovery settlement requires ExpeditionID + MissionID.");
        if (recoveryMissionReceipts.Contains(mission.ReceiptKey)) return true;

        // Finish currency, statistics and the receipt before any Changed callback can
        // save or replay this result. SaveManager writes all of them in one atomic save.
        scrapParts += Mathf.Max(0, result.committedScrapParts);
        coreShards += Mathf.Max(0, result.committedCoreShards);
        stabilizedAlloy += Mathf.Max(0, result.committedStabilizedAlloy);
        if (mission.state == RecoveryMissionState.Completed)
        {
            foreach (var reward in mission.rewards)
            {
                switch (reward.currency)
                {
                    case CurrencyType.ScrapParts: scrapParts += reward.amount; break;
                    case CurrencyType.CoreShards: coreShards += reward.amount; break;
                    case CurrencyType.StabilizedAlloy: stabilizedAlloy += reward.amount; break;
                }
            }
            mission.rewardGranted = true;
        }
        RecordRunStats(result);
        recoveryMissionReceipts.Add(mission.ReceiptKey);
        SetLastSelectedWeaponTree(result.selectedWeaponTree);
        if (!string.IsNullOrWhiteSpace(result.selectedShipId)) SetSelectedShipId(result.selectedShipId);
        Changed?.Invoke();
        return true;
    }
}
