using UnityEngine;

public partial class PlayerVisualStateController
{
    [Header("Approved Rectangular Trace")]
    [SerializeField] private SpriteRenderer rectTraceRenderer;
    [SerializeField] private Sprite[] rectTraceFrames;
    private PlayerDash rectTraceDash;
    private PlayerArmor rectTraceArmor;
    private RunManager rectTraceRun;
    private float rectTracePreviousArmor;
    private float rectTraceElapsed;
    private int rectTraceStart;
    private bool rectTraceRunning;
    public int RectTraceFrame { get; private set; }
    private bool UsesRectTraceStates => rectTraceFrames != null && rectTraceFrames.Length == 8;
    private void BeginRectTrace()
    {
        rectTraceRun = RunManager.Instance;
        if (rectTraceRun != null) { rectTraceRun.RunEnded -= OnRectTraceRunEnded; rectTraceRun.RunEnded += OnRectTraceRunEnded; }
        if (rectTraceRenderer == null || rectTraceFrames == null || (!UsesRectTraceStates && rectTraceFrames.Length != 14) || playerHealth != null && playerHealth.IsDead) return;
        rectTraceDash = GetComponent<PlayerDash>();
        if (rectTraceDash != null) { rectTraceDash.DashStarted -= OnRectTraceDash; rectTraceDash.DashStarted += OnRectTraceDash; }
        rectTraceArmor = GetComponent<PlayerArmor>();
        if (rectTraceArmor != null) { rectTracePreviousArmor = rectTraceArmor.CurrentArmor; rectTraceArmor.Changed -= OnRectTraceArmor; rectTraceArmor.Changed += OnRectTraceArmor; }
        rectTraceRunning = true;
        PlayRectTrace(0);
    }
    private void OnRectTraceDash(Vector2 direction) => PlayRectTrace(6);
    private void OnRectTraceArmor(float current, float maximum)
    { if (current < rectTracePreviousArmor) PlayRectTrace(10); rectTracePreviousArmor = current; }
    private void OnRectTraceRunEnded(RunResultData result) { playerPresentationEnded = true; StopRectTrace(); ClearCurseStatusPresentation(); }
    private void PlayRectTrace(int start)
    {
        if (!rectTraceRunning || isCursed || CurseStage != CursePresentationStage.Hidden || playerHealth != null && playerHealth.IsDead) return;
        if (UsesRectTraceStates && start != 0) start = 4;
        rectTraceStart = start; rectTraceElapsed = 0f;
        SetRectTraceFrame(start);
    }
    private void Update()
    {
        AdvanceCurseStatus(Time.deltaTime);
        if (!rectTraceRunning || rectTraceRenderer == null) return;
        if (isCursed || CurseStage != CursePresentationStage.Hidden) { rectTraceRenderer.enabled = false; return; }
        rectTraceElapsed += Time.deltaTime;
        if (UsesRectTraceStates)
        {
            if (rectTraceStart != 0 && rectTraceElapsed >= .88f) { PlayRectTrace(0); return; }
            SetRectTraceFrame(rectTraceStart + (int)(rectTraceElapsed / (rectTraceStart == 0 ? .30f : .22f)) % 4);
            return;
        }
        if (rectTraceStart == 0) SetRectTraceFrame(((int)(rectTraceElapsed / .4f)) % 2);
        else
        {
            if (rectTraceElapsed >= .22f) { PlayRectTrace(0); return; }
            SetRectTraceFrame(rectTraceStart + (rectTraceElapsed < .04f ? 0 : rectTraceElapsed < .09f ? 1 : rectTraceElapsed < .16f ? 2 : 3));
        }
    }
    private void SetRectTraceFrame(int frame)
    {
        RectTraceFrame = frame;
        rectTraceRenderer.sprite = rectTraceFrames[frame];
        rectTraceRenderer.enabled = !isCursed && CurseStage == CursePresentationStage.Hidden;
    }
    private void StopRectTrace()
    {
        if (rectTraceDash != null) rectTraceDash.DashStarted -= OnRectTraceDash;
        if (rectTraceArmor != null) rectTraceArmor.Changed -= OnRectTraceArmor;
        if (rectTraceRun != null) rectTraceRun.RunEnded -= OnRectTraceRunEnded;
        rectTraceRunning = false;
        if (rectTraceRenderer != null) rectTraceRenderer.enabled = false;
    }
}
