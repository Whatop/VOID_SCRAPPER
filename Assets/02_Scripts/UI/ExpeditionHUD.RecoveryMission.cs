using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEngine;

public partial class ExpeditionHUD
{
    [SerializeField] private TextMeshProUGUI recoveryMissionText;
    private RunManager recoveryRunManager;
    private VoidScrapperLocalizationService recoveryLocalization;
    private float recoveryNoticeReadyAt;
    private Vector2 recoveryRestPosition;
    private bool RecoveryFieldBriefingVisible => operationRoot != null && operationRoot.activeInHierarchy &&
        operationCanvasGroup != null && operationCanvasGroup.alpha > .01f;

    private void BindRecoveryMission()
    {
        UnbindRecoveryMission();
        recoveryRunManager = RunManager.Instance;
        recoveryLocalization = VoidScrapperLocalizationService.Instance;
        if (recoveryRunManager != null)
        {
            recoveryRunManager.RecoveryMissionChanged += RefreshRecoveryMission;
            recoveryRunManager.RunStarted += RecoveryRunStarted;
            recoveryRunManager.RunEnded += RecoveryRunEnded;
        }
        if (recoveryLocalization != null) recoveryLocalization.LanguageChanged += RecoveryLanguageChanged;
        recoveryNoticeReadyAt = Time.unscaledTime + 1f;
        if (recoveryMissionText != null) recoveryRestPosition = recoveryMissionText.rectTransform.anchoredPosition;
        RefreshRecoveryMission();
    }
    private void UnbindRecoveryMission()
    {
        if (recoveryRunManager != null)
        {
            recoveryRunManager.RecoveryMissionChanged -= RefreshRecoveryMission;
            recoveryRunManager.RunStarted -= RecoveryRunStarted;
            recoveryRunManager.RunEnded -= RecoveryRunEnded;
        }
        if (recoveryLocalization != null) recoveryLocalization.LanguageChanged -= RecoveryLanguageChanged;
        recoveryRunManager = null; recoveryLocalization = null;
        if (recoveryMissionText != null)
        {
            if (recoveryRestPosition != Vector2.zero) recoveryMissionText.rectTransform.anchoredPosition = recoveryRestPosition;
            recoveryMissionText.gameObject.SetActive(false);
        }
    }
    private void RecoveryRunStarted(RunContext run) => RefreshRecoveryMission();
    private void RecoveryRunEnded(RunResultData result) => RefreshRecoveryMission();
    private void RecoveryLanguageChanged(string language) => RefreshRecoveryMission();
    private void RefreshRecoveryMission()
    {
        if (recoveryMissionText == null) return;
        var mission = recoveryRunManager != null && recoveryRunManager.HasActiveRun && !recoveryRunManager.IsCompletingRun
            ? recoveryRunManager.CurrentRun.RecoveryMission : null;
        recoveryMissionText.gameObject.SetActive(mission != null);
        if (mission != null) recoveryMissionText.text = RecoveryMissionText.Hud(mission);
    }
    private void UpdateRecoveryNotice()
    {
        if (recoveryRunManager != RunManager.Instance) BindRecoveryMission();
        if (recoveryMissionText != null && recoveryMissionText.gameObject.activeSelf)
        {
            // The transient field briefing occupies the rows beneath its summary.
            // Move only this new label below it, then restore the authored position.
            recoveryMissionText.rectTransform.anchoredPosition = recoveryRestPosition +
                (RecoveryFieldBriefingVisible ? Vector2.down * 46f : Vector2.zero);
        }
        var mission = recoveryRunManager != null && recoveryRunManager.HasActiveRun
            ? recoveryRunManager.CurrentRun.RecoveryMission : null;
        if (mission == null || mission.NoticeShown || recoveryRunManager.IsCompletingRun) return;
        if (DialogueManager.isConversationActive || GameplayPauseManager.IsPaused || IsOperationBriefingSuppressed ||
            (SceneFlowManager.Instance != null && SceneFlowManager.Instance.IsLoading) ||
            RecoveryFieldBriefingVisible)
        { recoveryNoticeReadyAt = Time.unscaledTime + 1f; return; }
        if (Time.unscaledTime < recoveryNoticeReadyAt || warningMessageUI == null || !warningMessageUI.CanShowInformation) return;
        ShowCommunication(ShipCommunicationChannel.Navigation, RecoveryMissionText.Notice(mission),
            ShipCommunicationSeverity.Information, 4f);
        recoveryRunManager.MarkRecoveryNoticeShown();
    }
}
