using TMPro;
using UnityEngine;

// Runtime-only typography binding. RectTransform, wording, size, alignment and input areas stay owned by UI.
[DisallowMultipleComponent]
public sealed class CurseTextPresentation : MonoBehaviour
{
    TMP_Text text;
    TMP_FontAsset originalFont;
    Material originalMaterial;
    Material pairedMaterial;
    TMP_FontAsset appliedFont;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        originalFont = text.font; originalMaterial = text.fontSharedMaterial;
    }
    void OnEnable() { CursePresentation.Changed += Apply; Apply(); }
    void OnDisable() => CursePresentation.Changed -= Apply;
    void OnDestroy() => ReleaseMaterial();
    void ReleaseMaterial()
    {
        if (pairedMaterial != null) TMP_MaterialManager.RemoveFallbackMaterialReference(pairedMaterial);
        pairedMaterial = null;
    }
    void Apply() => Refresh();
    public bool Refresh()
    {
        if (text == null || !CursePresentation.TryGetState(out bool cursed) || CursePresentation.Palette == null) return false;
        var target = cursed ? CursePresentation.Palette.pixelFont : CursePresentation.Palette.ordinaryFont;
        if (target == null || (text.font == target && appliedFont == target)) return false;
        ReleaseMaterial();
        Material material = originalMaterial;
        if (target != originalFont && originalMaterial != null)
        {
            // TMP preserves SDF presets, but uses the target defaults for bitmap <-> SDF.
            // Carry the shared bitmap/SDF role settings without replacing either atlas or shader.
            pairedMaterial = TMP_MaterialManager.GetFallbackMaterial(originalMaterial, target.material);
            TMP_MaterialManager.AddFallbackMaterialReference(pairedMaterial);
            if (originalMaterial.HasProperty("_FaceColor") && pairedMaterial.HasProperty("_FaceColor"))
                pairedMaterial.SetColor("_FaceColor", originalMaterial.GetColor("_FaceColor"));
            foreach (string property in new[] { "_VertexOffsetX", "_VertexOffsetY", "_MaskSoftnessX", "_MaskSoftnessY" })
                if (originalMaterial.HasProperty(property) && pairedMaterial.HasProperty(property))
                    pairedMaterial.SetFloat(property, originalMaterial.GetFloat(property));
            material = pairedMaterial;
        }
        text.font = target;
        text.fontSharedMaterial = material != null ? material : target.material;
        appliedFont = target;
        return true;
    }
}
