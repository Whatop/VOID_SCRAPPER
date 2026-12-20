using System.Collections.Generic;

// Presentation only. Completion and projection are supplied by the run/settlement owners.
public static class RecoveryMissionText
{
    public static string Text(string key, params string[] pairs)
    {
        var service = VoidScrapperLocalizationService.Instance;
        if (service == null) return string.Empty;
        var args = new Dictionary<string, string>();
        for (int i = 0; i + 1 < pairs.Length; i += 2) args[pairs[i]] = pairs[i + 1];
        return service.FormatText("mission.recovery." + key, args);
    }
    public static string Reward(IReadOnlyList<RecoveryMissionReward> rewards)
    {
        var lines = new List<string>();
        foreach (var r in rewards) lines.Add(Text("currency." + r.currency) + " ×" + r.amount);
        return string.Join(" · ", lines);
    }
    public static string Hud(RecoveryMissionProgress mission) => Text("hud",
        "owned", mission.DisplayProgress.ToString(), "target", mission.Target.ToString(),
        "state", Text(mission.State == RecoveryMissionState.TargetSecured ? "secured" : "progress"),
        "reward", Reward(mission.Rewards));
    public static string Notice(RecoveryMissionProgress mission) => Text("notice",
        "target", mission.Target.ToString(), "reward", Reward(mission.Rewards));
    public static string Preview(RunResultData preview) => preview?.recoveryMission == null ? Text("unavailable") :
        Text("preview", "owned", preview.collectedScrapParts.ToString(),
            "committed", preview.committedScrapParts.ToString(), "target", preview.recoveryMission.target.ToString(),
            "outcome", preview.recoveryMission.state == RecoveryMissionState.Completed ? Text("expected_success") :
                Text("expected_shortfall", "shortfall", (preview.recoveryMission.target - preview.committedScrapParts).ToString()));
    public static string Result(RecoveryMissionResult mission) => Text("result",
        "state", Text(mission.state.ToString()), "committed", mission.committedScrap.ToString(),
        "target", mission.target.ToString(), "reward", mission.rewardGranted ? Reward(mission.rewards) : Text("no_reward"));
}
