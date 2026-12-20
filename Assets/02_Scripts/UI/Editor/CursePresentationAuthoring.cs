using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Additive pack 47/48 integration. Existing pixel references remain serialized on their original owners.
public static class CursePresentationAuthoring
{
    public const string PalettePath = "Assets/02_Scripts/Resources/CursePresentationPalette.asset";
    public const string OrdinaryFontPath = "Assets/07_Txt/온글잎 나나양 SDF.asset";
    public const string PixelFontPath = "Assets/07_Txt/neodgm_pro.asset";
    [Serializable] public class Art { public string retainedReference, guid, fileID, export, sha256, source, sourceSha256; public float ppu; public int[] dimensions; }
    [Serializable] public class Use { public string asset, fileID, path, field; }
    [Serializable] public class Pair { public string pairID; public Art pixel, nonPixel; public Use[] uses; }
    [Serializable] class Manifest { public Pair[] pairs; }
    public static Pair[] ReadPairs() => new[] { "47_CurseEnvironment", "48_PreCurseObjects" }
        .SelectMany(p => JsonUtility.FromJson<Manifest>(File.ReadAllText("ArtTools/Aseprite/Output/" + p + "/pair-manifest.json")).pairs).ToArray();
    public static string Destination(Pair p) => "Assets/Art/ApprovedIntegration/CursePresentation/" + Path.GetFileName(p.nonPixel.export);
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static string Hash(string path)
    {
        using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }
    public static Sprite Pixel(Pair p)
    {
        if (string.IsNullOrEmpty(p.pixel.guid)) return null;
        Require(AssetDatabase.AssetPathToGUID(p.pixel.retainedReference) == p.pixel.guid, "Pixel GUID changed: " + p.pairID);
        return AssetDatabase.LoadAllAssetsAtPath(p.pixel.retainedReference).OfType<Sprite>().Single(s =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string _, out long id);
            return id.ToString() == p.pixel.fileID;
        });
    }
    static bool FixedBody(Pair p) => p.pairID.StartsWith("MET_") || p.pairID.StartsWith("BG_") ||
        p.pairID == "UI_MenuStar" || p.pairID.StartsWith("PCO_Device_") || p.pairID.StartsWith("PCO_Core_") || p.pairID.StartsWith("PCO_Harvest_");
    static Component Find(GameObject[] roots, string id) => roots.SelectMany(r => r.GetComponentsInChildren<Component>(true))
        .Where(c => c != null).Single(c =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local);
            return local.ToString() == id || GlobalObjectId.GetGlobalObjectIdSlow(c).targetObjectId.ToString() == id;
        });
    static void ValidateBinding(Component target, Pair pair, Use use)
    {
        string field = string.IsNullOrEmpty(use.field) ? "m_Sprite" : use.field;
        var property = new SerializedObject(target).FindProperty(field);
        Require(property != null && property.objectReferenceValue == Pixel(pair), "Current binding differs from handoff: " + pair.pairID + " / " + use.asset + " / " + field);
    }
    static void Bind(Component target, Pair pair)
    {
        var binding = target.GetComponent<CurseSpritePresentation>() ?? target.gameObject.AddComponent<CurseSpritePresentation>();
        var data = new SerializedObject(binding);
        data.FindProperty("spriteRenderer").objectReferenceValue = target as SpriteRenderer;
        data.FindProperty("image").objectReferenceValue = target as Image;
        data.FindProperty("pixelSprite").objectReferenceValue = Pixel(pair);
        data.FindProperty("smoothSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Destination(pair));
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Import(Pair pair)
    {
        string destination = Destination(pair);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination)) File.Copy(pair.nonPixel.export, destination);
        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pair.nonPixel.ppu; importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = pair.pairID.StartsWith("BG_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.sRGBTexture = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = Mathf.Max(pair.nonPixel.dimensions.Max(), 32);
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(.5f, .5f); importer.SetTextureSettings(settings); importer.SaveAndReimport();
    }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        var pairs = ReadPairs().Where(p => !string.IsNullOrEmpty(p.nonPixel.export)).ToArray();
        Require(pairs.Length == 26, "Expected 26 new exports.");
        foreach (var p in pairs)
        {
            Require(Hash(p.nonPixel.export) == p.nonPixel.sha256, "Final export changed: " + p.pairID);
            if (!string.IsNullOrEmpty(p.nonPixel.sourceSha256)) Require(Hash(p.nonPixel.source) == p.nonPixel.sourceSha256, "Source changed: " + p.pairID);
            if (!string.IsNullOrEmpty(p.pixel.guid)) { Pixel(p); Require(Hash(p.pixel.retainedReference) == p.pixel.sha256, "Retained original changed: " + p.pairID); }
            Require(!File.Exists(Destination(p)) || Hash(Destination(p)) == p.nonPixel.sha256, "Different existing destination: " + p.pairID);
        }
        foreach (var p in pairs) Import(p);
        var palette = AssetDatabase.LoadAssetAtPath<CursePresentationPalette>(PalettePath);
        if (palette == null) { palette = ScriptableObject.CreateInstance<CursePresentationPalette>(); AssetDatabase.CreateAsset(palette, PalettePath); }
        palette.pairs = pairs.Select(p => new CursePresentationPalette.Pair { id = p.pairID, pixel = Pixel(p), smooth = AssetDatabase.LoadAssetAtPath<Sprite>(Destination(p)) }).ToArray();
        palette.ordinaryFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OrdinaryFontPath);
        palette.pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontPath);
        Require(palette.ordinaryFont != null && palette.pixelFont != null, "Both existing fonts are required.");
        // The ordinary static atlas omits punctuation used by current localization (including arrows
        // and ellipsis). Reuse the approved pixel font for missing glyphs; never substitute another font.
        if (!palette.ordinaryFont.fallbackFontAssetTable.Contains(palette.pixelFont))
        {
            palette.ordinaryFont.fallbackFontAssetTable.Add(palette.pixelFont);
            EditorUtility.SetDirty(palette.ordinaryFont);
        }
        // Existing one-line HUD roles have a one-em height. The ordinary font's 1.044-em
        // ascent/descent box made TMP's Truncate mode remove even "HP". Keep glyph metrics,
        // point size, line spacing and layout; fit the first-line box to the authored em.
        var face = palette.ordinaryFont.faceInfo;
        face.descentLine = face.ascentLine - face.pointSize;
        palette.ordinaryFont.faceInfo = face;
        EditorUtility.SetDirty(palette.ordinaryFont);
        Require(AssetDatabase.AssetPathToGUID(OrdinaryFontPath) == "62b13855a598f1942a4de472746735ba" &&
            AssetDatabase.AssetPathToGUID(PixelFontPath) == "a515e1cce8497f2428a48929b1d41724", "Font GUID changed.");
        EditorUtility.SetDirty(palette); AssetDatabase.SaveAssets();

        foreach (string path in pairs.Where(FixedBody).SelectMany(p => p.uses).Select(u => u.asset).Distinct())
        {
            var entries = pairs.Where(FixedBody).SelectMany(p => p.uses.Where(u => u.asset == path).Select(u => (pair: p, use: u))).ToArray();
            if (path.EndsWith(".unity"))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var e in entries) ValidateBinding(Find(scene.GetRootGameObjects(), e.use.fileID), e.pair, e.use);
                foreach (var e in entries) Bind(Find(scene.GetRootGameObjects(), e.use.fileID), e.pair);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            else
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var original = Find(new[] { asset }, entries[0].use.fileID);
                ValidateBinding(original, entries[0].pair, entries[0].use);
                string relative = AnimationUtility.CalculateTransformPath(original.transform, asset.transform);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var target = (string.IsNullOrEmpty(relative) ? root.transform : root.transform.Find(relative)).GetComponent(original.GetType());
                    Bind(target, entries[0].pair); PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        Debug.Log("CURSE PRESENTATION: 26 additive pairs; saved body bindings; existing font assets; pixel originals retained.");
    }
}
