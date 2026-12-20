using UnityEngine;
using UnityEngine.UI;

// Fixed body reference only; never changes visibility, transforms, tint, physics or lifetime.
[DisallowMultipleComponent]
public sealed class CurseSpritePresentation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Image image;
    [SerializeField] private Sprite pixelSprite;
    [SerializeField] private Sprite smoothSprite;

    void OnEnable() { CursePresentation.Changed += Refresh; Refresh(); }
    void OnDisable() => CursePresentation.Changed -= Refresh;
    public void Refresh()
    {
        if (!CursePresentation.TryGetState(out bool cursed)) return;
        Sprite next = cursed ? pixelSprite : smoothSprite;
        if (spriteRenderer != null && spriteRenderer.sprite != next)
        {
            spriteRenderer.sprite = next;
            spriteRenderer.GetComponentInParent<SpriteHitFlash2D>()?.RefreshSprites();
        }
        if (image != null) image.sprite = next; // Null intentionally restores the menu's original white quad.
    }
}
