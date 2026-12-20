using UnityEngine;

// Projects the frame chosen by the existing Animator/sampler; never owns its clock or lease.
[DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
public sealed class CurseCombatSpritePresentation : MonoBehaviour
{
    [SerializeField] private CursePresentationPalette.Pair[] frames;
    private SpriteRenderer visual;
    private bool applying;

    private void OnEnable()
    {
        visual = GetComponent<SpriteRenderer>();
        visual.RegisterSpriteChangeCallback(SpriteChanged);
        CursePresentation.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        visual.UnregisterSpriteChangeCallback(SpriteChanged);
        CursePresentation.Changed -= Refresh;
    }

    private void SpriteChanged(SpriteRenderer _) => Refresh();

    public void Refresh()
    {
        if (applying || frames == null || !CursePresentation.TryGetState(out bool cursed)) return;
        foreach (var frame in frames)
        {
            // Both identities are retained so a live state change can restore the same pixel frame.
            if (visual.sprite != frame.pixel && visual.sprite != frame.smooth) continue;
            Sprite next = cursed ? frame.pixel : frame.smooth;
            if (visual.sprite == next) return;
            applying = true;
            try { visual.sprite = next; }
            finally { applying = false; }
            return;
        }
    }
}
