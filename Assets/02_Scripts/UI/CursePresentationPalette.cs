using System;
using TMPro;
using UnityEngine;

// Presentation references only. Possession remains owned by PermanentProgress.
public sealed class CursePresentationPalette : ScriptableObject
{
    [Serializable] public struct Pair
    {
        public string id;
        public Sprite pixel;
        public Sprite smooth;
    }
    public Pair[] pairs = Array.Empty<Pair>();
    [Serializable] public struct CraftPair
    {
        public string id;
        public Sprite canonical;
        public Sprite smooth;
        public Sprite pixel;
        // Existing breakup slot order: upper left, upper right, lower left, lower right.
        public Sprite[] smoothFragments;
        public Sprite[] pixelFragments;
    }
    public CraftPair[] craftPairs = Array.Empty<CraftPair>();
    public TMP_FontAsset ordinaryFont;
    public TMP_FontAsset pixelFont;

    public Sprite Resolve(Sprite pixel, bool cursed)
    {
        if (cursed || pixel == null) return pixel;
        foreach (var pair in pairs) if (pair.pixel == pixel) return pair.smooth;
        return pixel;
    }

    public Sprite ResolveBody(Sprite canonical, bool cursed)
    {
        foreach (var pair in craftPairs)
            if (pair.canonical == canonical) return cursed ? pair.pixel : pair.smooth;
        return canonical;
    }

    public Sprite ResolveFragment(Sprite canonical, bool cursed, int slot)
    {
        foreach (var pair in craftPairs)
        {
            if (pair.canonical != canonical) continue;
            var fragments = cursed ? pair.pixelFragments : pair.smoothFragments;
            return fragments != null && slot >= 0 && slot < fragments.Length ? fragments[slot] : null;
        }
        return null;
    }
}
