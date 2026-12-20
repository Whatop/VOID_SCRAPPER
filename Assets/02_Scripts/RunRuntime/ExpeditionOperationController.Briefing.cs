using System.Collections;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEngine;

public sealed partial class ExpeditionOperationController
{
    public const string BriefingConversation = "EXPEDITION_RecoveryOperation";
    [Header("Run Briefing / Existing Objective")]
    [SerializeField] private bool enableRunBriefing;
    [SerializeField] private DialogueStoryEntryPoint operationDialogue;
    [SerializeField] private TextMeshProUGUI runOperationLabel;
    private Coroutine runBriefing;
    private RunContext briefingRun;
    private ExpeditionObjectiveDirector briefingObjectives;
    private VoidScrapperLocalizationService briefingLocalization;
    private bool UsesCoreSignalFallback => state == ExpeditionOperationState.Inactive ||
        state == ExpeditionOperationState.Failed || state == ExpeditionOperationState.Cancelled;
    private static string OperationText(string key) => VoidScrapperLocalizationService.Instance != null
        ? VoidScrapperLocalizationService.Instance.GetText(key) : key;

    private void EstablishRunBriefing()
    {
        if (!enableRunBriefing || RunManager.Instance == null || !RunManager.Instance.HasActiveRun) return;
        briefingRun = RunManager.Instance.CurrentRun;
        briefingRun.EstablishRecoveryOperation();
        UnbindBriefingPresentation();
        briefingObjectives = ExpeditionObjectiveDirector.Instance;
        if (briefingObjectives != null) briefingObjectives.ObjectiveCompleted += HandleFallbackObjective;
        briefingLocalization = VoidScrapperLocalizationService.Instance;
        if (briefingLocalization != null) briefingLocalization.LanguageChanged += HandleBriefingLanguageChanged;
        RefreshRunOperationLabel();
        if (!briefingRun.RecoveryOperationBriefed && runBriefing == null)
            runBriefing = StartCoroutine(BriefOperationWhenReady());
    }
    private IEnumerator BriefOperationWhenReady()
    {
        expeditionHUD?.SetOperationBriefingSuppressed(this, true);
        // Yield to map/player initialization and earlier story ownership; no new pause authority.
        yield return null;
        while (isActiveAndEnabled && briefingRun != null && briefingRun.IsActive &&
               RunManager.Instance != null && RunManager.Instance.CurrentRun == briefingRun && !RunManager.Instance.IsCompletingRun)
        {
            if ((SceneFlowManager.Instance == null || !SceneFlowManager.Instance.IsLoading) &&
                !DialogueManager.isConversationActive && !GameplayPauseManager.IsPaused && operationDialogue != null)
            {
                if (operationDialogue.TryStartConversation(BriefingConversation))
                {
                    briefingRun.MarkRecoveryOperationBriefed();
                    while (operationDialogue != null && DialogueManager.isConversationActive) yield return null;
                    break;
                }
                // Missing production dialogue is an authoring fault; do not spam retries each frame.
                break;
            }
            yield return null;
        }
        expeditionHUD?.SetOperationBriefingSuppressed(this, false);
        RefreshRunOperationLabel();
        runBriefing = null;
    }
    private void HandleBriefingLanguageChanged(string language) => RefreshRunOperationLabel();
    private void HandleFallbackObjective(int count)
    {
        // If no eligible local target survives, the existing Core Signal authority supplies a real objective.
        var manager = RunManager.Instance;
        if (!enableRunBriefing || !UsesCoreSignalFallback || manager == null || !manager.HasActiveRun ||
            manager.IsCompletingRun || manager.CurrentRun.RecoveryOperationCompleted) return;
        state = ExpeditionOperationState.Identified;
        CompleteOperation();
    }
    private void UnbindBriefingPresentation()
    {
        if (briefingObjectives != null) briefingObjectives.ObjectiveCompleted -= HandleFallbackObjective;
        if (briefingLocalization != null) briefingLocalization.LanguageChanged -= HandleBriefingLanguageChanged;
        briefingObjectives = null;
        briefingLocalization = null;
    }
    private void StopRunBriefing()
    {
        UnbindBriefingPresentation();
        if (runBriefing != null) StopCoroutine(runBriefing);
        runBriefing = null;
        expeditionHUD?.SetOperationBriefingSuppressed(this, false);
        if (runOperationLabel != null) runOperationLabel.gameObject.SetActive(false);
    }
    internal void RefreshRunOperationLabel()
    {
        if (runOperationLabel == null || !enableRunBriefing) return;
        RunContext run = RunManager.Instance != null && RunManager.Instance.HasActiveRun ? RunManager.Instance.CurrentRun : null;
        // Region B/C boss health occupies this label's row. Use their existing lifetime owners;
        // the operation and its text remain authoritative through language/state refreshes.
        bool visible = run != null && run.RecoveryOperationAssigned &&
            FrigateTriadBossController.ActiveDefenseEncounter == null &&
            PhaseGatekeeperBossController.ActivePhaseEncounter == null &&
            RaiderSalvageCarrierBossController.ActiveEncounter == null;
        runOperationLabel.gameObject.SetActive(visible);
        if (!visible) return;
        runOperationLabel.text = OperationText(run.RecoveryOperationCompleted
            ? "operation.recovery.complete" : UsesCoreSignalFallback ? "operation.recovery.fallback" : "operation.recovery.hud");
    }
}
