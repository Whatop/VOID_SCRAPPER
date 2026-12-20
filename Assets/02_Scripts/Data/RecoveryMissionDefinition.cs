using System;
using System.Collections.Generic;
using UnityEngine;

public enum RecoveryMissionConditionType { ResourceOwned }

[Serializable]
public sealed class RecoveryMissionCondition
{
    public string conditionId = "C_SCRAP_01";
    public string missionId = "M_REC_SCRAP_40";
    public RecoveryMissionConditionType conditionType;
    public CurrencyType currency = CurrencyType.ScrapParts;
    public int target = 40;
}

[Serializable]
public sealed class RecoveryMissionReward
{
    public string rewardId;
    public string missionId;
    public CurrencyType currency;
    public int amount;

    public RecoveryMissionReward Copy() => (RecoveryMissionReward)MemberwiseClone();
}

// Phase 1 only: expedition lifetime, first map, current ownership, committed final basis,
// no target consumption. These are rules, not speculative configuration switches.
[CreateAssetMenu(menuName = "VOID SCRAPPER/Recovery Mission")]
public sealed class RecoveryMissionDefinition : ScriptableObject
{
    public const string Phase1Id = "M_REC_SCRAP_40";
    [SerializeField] private bool missionEnabled;
    [SerializeField] private string missionId = Phase1Id;
    [SerializeField] private RecoveryMissionCondition condition = new RecoveryMissionCondition();
    [SerializeField] private List<RecoveryMissionReward> rewards = new List<RecoveryMissionReward>();

    public bool MissionEnabled => missionEnabled;
    public string MissionId => missionId;
    public RecoveryMissionCondition Condition => condition;
    public IReadOnlyList<RecoveryMissionReward> Rewards => rewards;

    public bool Validate(out string reason)
    {
        reason = null;
        if (missionId != Phase1Id) reason = "Missing or unsupported Phase 1 MissionID.";
        else if (condition == null || condition.conditionId != "C_SCRAP_01" || condition.missionId != missionId)
            reason = "Missing condition or invalid condition reference.";
        else if (condition.conditionType != RecoveryMissionConditionType.ResourceOwned ||
                 condition.currency != CurrencyType.ScrapParts || condition.target != 40)
            reason = "Phase 1 requires CurrentOwned / CommittedAmount ScrapParts >= 40.";
        else if (rewards == null || rewards.Count == 0) reason = "Reward configuration awaits approval; no reward rows.";
        else
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reward in rewards)
                if (reward == null || string.IsNullOrWhiteSpace(reward.rewardId) || !ids.Add(reward.rewardId) ||
                    reward.missionId != missionId || reward.amount <= 0 || !IsSettlementCurrency(reward.currency))
                { reason = "Invalid reward ID, mission reference, amount, or settlement currency."; break; }
        }
        return reason == null;
    }

    public static bool IsSettlementCurrency(CurrencyType currency) => currency == CurrencyType.ScrapParts ||
        currency == CurrencyType.CoreShards || currency == CurrencyType.StabilizedAlloy;
}
