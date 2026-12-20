using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Read-only projection, initialized by the existing bootstrap after progress has loaded.
public static class CursePresentation
{
    static PermanentProgress progress;
    static GameBootstrap bootstrap;
    static CursePresentationPalette palette;
    static bool? lastNotified;
    static bool handlingText;
    public static event Action Changed;
    public static CursePresentationPalette Palette => palette != null ? palette :
        palette = Resources.Load<CursePresentationPalette>("CursePresentationPalette");

    public static bool TryGetState(out bool cursed)
    {
        cursed = false;
        if (bootstrap == null || !bootstrap.IsProgressLoaded || progress == null) return false;
        cursed = progress.HasPersistentStoryTrait(PixelCurseProgressionIds.TraitId);
        return true;
    }
    public static Sprite Resolve(Sprite pixel)
        => TryGetState(out bool cursed) && Palette != null ? Palette.Resolve(pixel, cursed) : pixel;

    public static Sprite ResolveBody(Sprite canonical)
        => TryGetState(out bool cursed) && Palette != null ? Palette.ResolveBody(canonical, cursed) : canonical;

    public static void Initialize(GameBootstrap owner, PermanentProgress source)
    {
        Shutdown();
        bootstrap = owner; progress = source;
        if (progress != null) progress.Changed += Refresh;
        SceneManager.sceneLoaded += SceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(TextChanged);
        Refresh();
        BindSceneText();
    }
    public static void Shutdown()
    {
        if (progress != null) progress.Changed -= Refresh;
        SceneManager.sceneLoaded -= SceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(TextChanged);
        bootstrap = null; progress = null; lastNotified = null;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Shutdown(); Changed = null; palette = null; handlingText = false;
    }
    static void Refresh()
    {
        if (!TryGetState(out bool cursed) || lastNotified == cursed) return;
        lastNotified = cursed;
        Changed?.Invoke();
    }
    static void SceneLoaded(Scene scene, LoadSceneMode mode) => BindSceneText();
    static void BindSceneText()
    {
        // Once at load, including inactive panels. Late runtime text is caught by TMP's mesh event.
        foreach (var text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Bind(text);
    }
    static CurseTextPresentation Bind(TMP_Text text)
    {
        if (text == null || !text.gameObject.scene.IsValid() || !TryGetState(out _) || Palette == null) return null;
        return text.GetComponent<CurseTextPresentation>() ?? text.gameObject.AddComponent<CurseTextPresentation>();
    }
    static void TextChanged(UnityEngine.Object target)
    {
        if (handlingText || !(target is TMP_Text text)) return;
        handlingText = true;
        try
        {
            var previousFont = text.font;
            var binding = Bind(text);
            // TMP raises this after geometry upload. Regenerate now so a late label's first displayed
            // frame uses the resolved font, rather than waiting for the following canvas rebuild.
            if (binding != null && (binding.Refresh() || previousFont != text.font)) text.ForceMeshUpdate();
        }
        finally { handlingText = false; }
    }
}
