using UnityEngine;

public partial class PlayerVisualStateController
{
    [Header("Approved Curse Status Presentation")]
    [SerializeField] private PhaseCombatVfx curseStatusVfx;
    // Retain the old serialized reference for migration, but never play the outline.
    [SerializeField] private ParticleSystem curseStatusParticles;
    private readonly ParticleSystem.Particle[] curseSquares = new ParticleSystem.Particle[5];
    private float curseHoverElapsed;
    private bool HasCurseStatusPresentation => curseStatusParticles != null || curseStatusVfx != null;
    public enum CursePresentationStage { Hidden, Activation, Loop, Tick, Release }
    public CursePresentationStage CurseStage { get; private set; }
    private float curseStatusElapsed;
    private bool curseStatusActive;
    private bool playerPresentationEnded;

    private void SetCurseStatusPresentation(bool active)
    {
        if (playerPresentationEnded || !isActiveAndEnabled || playerHealth != null && playerHealth.IsDead)
        { ClearCurseStatusPresentation(); return; }
        if (active == curseStatusActive) return;
        curseStatusActive = active;
        StartCurseStatusStage(active ? CursePresentationStage.Activation : CursePresentationStage.Release);
    }
    private void HandleCurseLevelPresentation(int previous, int current)
    {
        // A persistent Curse has no periodic damage tick. Only a real level update
        // gets a brief fragment pulse; acquisition already has its Activation.
        if (previous > 0 && current > 0 && previous != current && curseStatusActive &&
            isActiveAndEnabled && (playerHealth == null || !playerHealth.IsDead))
            StartCurseStatusStage(CursePresentationStage.Tick);
    }
    private void StartCurseStatusStage(CursePresentationStage stage)
    {
        CurseStage = stage; curseStatusElapsed = 0;
        rectTraceStart = 0; rectTraceElapsed = 0; // Suppressed accents must not replay after Curse clears.
        if (stage != CursePresentationStage.Hidden && rectTraceRenderer != null) rectTraceRenderer.enabled = false;
        SampleCurseStatus();
    }
    private void AdvanceCurseStatus(float deltaTime)
    {
        if (!HasCurseStatusPresentation || CurseStage == CursePresentationStage.Hidden) return;
        curseStatusElapsed += Mathf.Max(0, deltaTime);
        curseHoverElapsed += Mathf.Max(0, deltaTime);
        float duration = CurseStage == CursePresentationStage.Activation ? .270f :
            CurseStage == CursePresentationStage.Tick ? .200f : CurseStage == CursePresentationStage.Release ? .310f : .960f;
        if (curseStatusElapsed >= duration)
        {
            if (CurseStage == CursePresentationStage.Release) { ClearCurseStatusPresentation(); return; }
            curseStatusElapsed = (curseStatusElapsed - duration) % .960f;
            CurseStage = CursePresentationStage.Loop;
        }
        SampleCurseStatus();
    }
    private void SampleCurseStatus()
    {
        if (curseStatusVfx != null) curseStatusVfx.Clear();
        if (curseStatusParticles == null) return;
        if (CurseStage == CursePresentationStage.Hidden)
        { curseStatusParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); return; }
        // Reuse the boundary's untextured square particle language. Five paused,
        // manually sampled particles; no emission, simulation noise, or new objects.
        curseStatusParticles.Pause(false);
        Vector3 center = baseSpriteRenderer != null ? baseSpriteRenderer.bounds.center : transform.position;
        float bodyRadius = baseSpriteRenderer != null ? ((Vector2)baseSpriteRenderer.bounds.extents).magnitude : .14f;
        float radius = Mathf.Max(.25f, bodyRadius + .125f);
        float release = CurseStage == CursePresentationStage.Release ? 1 - Mathf.Clamp01(curseStatusElapsed / .310f) : 1;
        float pulse = CurseStage == CursePresentationStage.Activation ? Mathf.Sin(Mathf.Clamp01(curseStatusElapsed / .270f) * Mathf.PI) :
            CurseStage == CursePresentationStage.Tick ? Mathf.Sin(Mathf.Clamp01(curseStatusElapsed / .200f) * Mathf.PI) : 0;
        for (int i = 0; i < curseSquares.Length; i++)
        {
            // Boundary_Top's language: staggered growth, outward drift, then shrink/fade.
            // The same five slots renew invisibly; these are presentation ages, not Curse ticks.
            float period = 1.6f + i * .13f;
            float age = Mathf.Repeat(curseHoverElapsed / period + i * .21f, 1);
            float energy = age < .18f ? age / .18f : age < .72f ?
                Mathf.Lerp(1, .65f, (age - .18f) / .54f) : Mathf.Lerp(.65f, 0, (age - .72f) / .28f);
            float growth = age < .25f ? Mathf.SmoothStep(.6f, 1, age / .25f) :
                Mathf.SmoothStep(1, .15f, (age - .25f) / .75f);
            float angle = i * 1.31f + .37f + Mathf.Sin(curseHoverElapsed * .65f + i) * .13f;
            float drift = radius + (i % 2) * .0625f + age * .09375f + pulse * .0625f;
            float pixels = Mathf.Clamp(Mathf.Round(3 * growth + pulse * .5f), 1, 3);
            Vector3 position = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * drift;
            // Whole visual pixels and stable, unrotated squares. Gameplay transforms stay untouched.
            position.x = Mathf.Round(position.x * 32) / 32; position.y = Mathf.Round(position.y * 32) / 32;
            curseSquares[i] = new ParticleSystem.Particle {
                position = position, startSize = Mathf.Max(1, pixels) / 32,
                startColor = new Color(.72f + pulse * .15f, .28f + pulse * .1f, 1, Mathf.Lerp(.78f * energy, .9f, pulse) * release),
                startLifetime = 3600, remainingLifetime = 3600
            };
        }
        curseStatusParticles.SetParticles(curseSquares, curseSquares.Length);
    }

    private void ClearCurseStatusPresentation()
    {
        curseStatusActive = false; curseStatusElapsed = 0; curseHoverElapsed = 0;
        CurseStage = CursePresentationStage.Hidden;
        if (curseStatusVfx != null) curseStatusVfx.Clear();
        if (curseStatusParticles != null) curseStatusParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
