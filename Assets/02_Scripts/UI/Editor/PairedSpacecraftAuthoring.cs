using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Pack 50 only. Canonical ship definitions and all gameplay geometry remain untouched.
public static class PairedSpacecraftAuthoring
{
    public const string Pack = "ArtTools/Aseprite/Output/50_PairedSpacecraft/";
    public const string Art = "Assets/Art/ApprovedIntegration/PairedSpacecraft/";
    public const string Enemy = "Assets/03_Prefabs/Enemy/Enemy_Basic.prefab";
    public static readonly string[] Scenes = { "Assets/01_Scenes/Tutorial.unity", "Assets/01_Scenes/Expedition.unity", "Assets/01_Scenes/Settlement.unity", "Assets/Development/BaseStationBlockout/Expedition.unity" };
    public static readonly string[] Slots = { "UpperLeft", "UpperRight", "LowerLeft", "LowerRight" };
    [Serializable] public class Export { public string source, @export, filter; public float PPU; public float[] pivot; public int[] dimensions; }
    [Serializable] public class Original { public string path, GUID, fileID; }
    [Serializable] public class Styles { public Export Smooth, Pixel; }
    [Serializable] public class Pair { public string identity; public Original existingPixel; public Styles styles; }
    [Serializable] public class Fragment : Export { public string pairID, style, quarter; }
    [Serializable] public class Manifest { public Pair[] pairs; public Fragment[] deathFragments; }
    [Serializable] class ValidationEntry { public string asset, sourceSha256, exportSha256; }
    [Serializable] class Validation { public ValidationEntry[] assets; }
    public static Manifest Read() => JsonUtility.FromJson<Manifest>(File.ReadAllText(Pack + "pair-manifest.json"));
    public static string Destination(Export e) => Art + Path.GetFileName(e.@export);
    public static Sprite Imported(Export e) => AssetDatabase.LoadAssetAtPath<Sprite>(Destination(e));
    public static Sprite Canonical(Pair pair)
    {
        Require(AssetDatabase.AssetPathToGUID(pair.existingPixel.path) == pair.existingPixel.GUID, "Canonical GUID " + pair.identity);
        return AssetDatabase.LoadAllAssetsAtPath(pair.existingPixel.path).OfType<Sprite>().Single(s =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string _, out long id);
            return id.ToString() == pair.existingPixel.fileID;
        });
    }
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static string Hash(string p) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-", "").ToLowerInvariant(); }
    static void Import(Export e)
    {
        string path = Destination(e);
        if (!File.Exists(path)) File.Copy(e.@export, path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = e.PPU; importer.spriteBorder = Vector4.zero;
        importer.filterMode = e.filter == "Point" ? FilterMode.Point : FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true; importer.sRGBTexture = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = e.dimensions.Max();
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(e.pivot[0], e.pivot[1]);
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
    }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        var manifest = Read();
        var exports = manifest.pairs.SelectMany(p => new[] { p.styles.Smooth, p.styles.Pixel }).Concat(manifest.deathFragments).ToArray();
        var validation = JsonUtility.FromJson<Validation>(File.ReadAllText(Pack + "Evidence/validation.json"));
        Require(exports.Length == 32, "Expected 8 bodies and 24 fragments");
        foreach (var p in manifest.pairs) Canonical(p);
        foreach (var e in exports)
        {
            var v = validation.assets.Single(x => x.asset == Path.GetFileNameWithoutExtension(e.@export));
            Require(Hash(e.source) == v.sourceSha256 && Hash(e.@export) == v.exportSha256, "Approved source/export hash " + e.@export);
            Require(!File.Exists(Destination(e)) || Hash(Destination(e)) == v.exportSha256, "Different existing destination " + Destination(e));
        }
        Directory.CreateDirectory(Art);
        foreach (var e in exports) Import(e);
        var palette = AssetDatabase.LoadAssetAtPath<CursePresentationPalette>(CursePresentationAuthoring.PalettePath);
        palette.craftPairs = manifest.pairs.Select(p => new CursePresentationPalette.CraftPair {
            id = p.identity, canonical = Canonical(p), smooth = Imported(p.styles.Smooth), pixel = Imported(p.styles.Pixel),
            smoothFragments = Fragments(manifest, p.identity, "Smooth"), pixelFragments = Fragments(manifest, p.identity, "Pixel")
        }).ToArray();
        EditorUtility.SetDirty(palette); AssetDatabase.SaveAssets();
        var enemyPair = palette.craftPairs.Single(p => p.id == "EnemyBasic");
        var root = PrefabUtility.LoadPrefabContents(Enemy);
        try
        {
            var body = root.GetComponent<SpriteRenderer>();
            var binding = root.GetComponent<CurseSpritePresentation>() ?? root.AddComponent<CurseSpritePresentation>();
            var so = new SerializedObject(binding);
            so.FindProperty("spriteRenderer").objectReferenceValue = body;
            so.FindProperty("pixelSprite").objectReferenceValue = enemyPair.pixel;
            so.FindProperty("smoothSprite").objectReferenceValue = enemyPair.smooth;
            so.ApplyModifiedPropertiesWithoutUndo(); body.sprite = enemyPair.pixel;
            PrefabUtility.SaveAsPrefabAsset(root, Enemy);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var sceneRoot in scene.GetRootGameObjects())
            {
                foreach (var visual in sceneRoot.GetComponentsInChildren<PlayerVisualStateController>(true))
                {
                    var so = new SerializedObject(visual);
                    var canonical = (Sprite)so.FindProperty("normalMachineGunSprite").objectReferenceValue;
                    // Keep the authored canonical body reference for unknown progress. Known loaded
                    // progress is resolved by the sole runtime body owner before the first frame.
                    foreach (string field in new[] { "weaponAccentRenderer", "curseEdgeRenderer", "curseAfterimageRenderer" })
                    {
                        var r = (SpriteRenderer)so.FindProperty(field).objectReferenceValue;
                        if (r != null) r.sprite = palette.ResolveBody(canonical, true);
                    }
                    visual.GetComponent<ShipDeathBreakup>()?.RefreshSprites(canonical, true);
                }
                foreach (var hud in sceneRoot.GetComponentsInChildren<SettlementHUD>(true))
                {
                    var so = new SerializedObject(hud);
                    foreach (string field in new[] { "curseGhostImage", "curseEdgeImage", "curseBaseImage", "curseAccentImage" })
                    {
                        var image = (Image)so.FindProperty(field).objectReferenceValue;
                        if (image != null) image.sprite = palette.craftPairs.Single(p => p.id == "MachineGun").pixel;
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("PAIRED SPACECRAFT: 32 exact additive imports; canonical identities retained; four scenes and Enemy_Basic saved; no geometry changes.");
    }
    static Sprite[] Fragments(Manifest m, string identity, string style) => identity == "EnemyBasic" ? Array.Empty<Sprite>() :
        Slots.Select(slot => Imported(m.deathFragments.Single(f => f.pairID == "death." + identity + "." + slot && f.style == style))).ToArray();
}
