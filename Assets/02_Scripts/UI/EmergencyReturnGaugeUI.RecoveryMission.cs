using TMPro;
using UnityEngine;

public partial class EmergencyReturnGaugeUI
{
    [SerializeField] private TextMeshProUGUI recoveryPreviewText;
    private void RefreshRecoveryPreview()
    {
        if (recoveryPreviewText == null) return;
        var manager = RunManager.Instance;
        bool assigned = manager != null && manager.HasActiveRun && manager.CurrentRun.RecoveryMission != null;
        recoveryPreviewText.gameObject.SetActive(assigned);
        if (assigned) recoveryPreviewText.text = manager.TryPreviewEmergencyReturn(out var preview)
            ? RecoveryMissionText.Preview(preview) : RecoveryMissionText.Text("unavailable");
    }
}
