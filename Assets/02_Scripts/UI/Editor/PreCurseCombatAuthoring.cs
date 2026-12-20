using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Explicit pack 49 import. Pack 50 bodies/fragments and the original animation assets stay authoritative.
public static class PreCurseCombatAuthoring
{
    public const string Root = "Assets/Art/ApprovedIntegration/PreCurseCombat/";
    [Serializable] public class Pixel { public string path, guid, fileID; }
    [Serializable] public class Frame { public Pixel pixel; public string export; public float startSeconds; }
    [Serializable] public class Binding { public string asset, path; }
    [Serializable] public class Art
    {
        public string pairID, clip, phaseOwner;
        public float ppu, ownerLifetimeSeconds;
        public float[] pivot;
        public int[] dimensions;
        public Frame[] frames;
        public Binding[] rendererBindings;
    }
    [Serializable] class Manifest { public Art[] @new; }
    public static Art[] Read() => JsonUtility.FromJson<Manifest>(File.ReadAllText(
        "ArtTools/Aseprite/Output/49_PreCurseCombat/combat-manifest.json")).@new
        .Where(a => a.pairID != "PC49_Enemy_Basic" && !a.pairID.StartsWith("PC49_DeathPanel_")).ToArray();
    public static Frame[] UniqueFrames(Art art) => art.frames.GroupBy(f => f.pixel.guid + ":" + f.pixel.fileID).Select(g => g.First()).ToArray();
    public static string Destination(Frame frame) => Root + Path.GetFileName(frame.export);
    public static Sprite Original(Frame frame)
    {
        Require(AssetDatabase.AssetPathToGUID(frame.pixel.path) == frame.pixel.guid, "Original GUID changed: " + frame.pixel.path);
        return AssetDatabase.LoadAllAssetsAtPath(frame.pixel.path).OfType<Sprite>().Single(s =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string _, out long id);
            return id.ToString() == frame.pixel.fileID;
        });
    }
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static void Import(Art art, Frame frame)
    {
        string path = Destination(frame);
        Require(!File.Exists(path) || File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(frame.export)), "Different destination artwork: " + path);
        if (!File.Exists(path)) File.Copy(frame.export, path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = art.ppu; importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.sRGBTexture = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = art.dimensions.Max();
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(art.pivot[0], art.pivot[1]); importer.SetTextureSettings(settings); importer.SaveAndReimport();
    }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        var arts = Read(); Require(arts.Length == 13, "Expected 13 combat consumers.");
        // Validate every reference and repeated loop frame before any prefab write.
        foreach (var art in arts)
        {
            foreach (var frame in art.frames) Original(frame);
            foreach (var group in art.frames.GroupBy(f => f.pixel.guid + ":" + f.pixel.fileID))
                foreach (var frame in group) Require(File.ReadAllBytes(frame.export).SequenceEqual(File.ReadAllBytes(group.First().export)), "Conflicting loop frame: " + art.pairID);
        }
        Directory.CreateDirectory(Root);
        foreach (var art in arts)
        {
            var frames = UniqueFrames(art);
            foreach (var frame in frames) Import(art, frame);
            var use = art.rendererBindings.Single();
            var root = PrefabUtility.LoadPrefabContents(use.asset);
            try
            {
                Require(use.path == root.name || use.path.StartsWith(root.name + "/"), "Unexpected renderer path: " + use.path);
                var target = use.path == root.name ? root.transform : root.transform.Find(use.path.Substring(root.name.Length + 1));
                var renderer = target.GetComponent<SpriteRenderer>();
                Require(renderer.sprite == Original(frames[0]), "Saved first frame changed: " + art.pairID);
                var binding = target.GetComponent<CurseCombatSpritePresentation>() ?? target.gameObject.AddComponent<CurseCombatSpritePresentation>();
                var data = new SerializedObject(binding); var pairs = data.FindProperty("frames"); pairs.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++)
                {
                    var entry = pairs.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("id").stringValue = art.pairID + ":" + i;
                    entry.FindPropertyRelative("pixel").objectReferenceValue = Original(frames[i]);
                    entry.FindPropertyRelative("smooth").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Destination(frames[i]));
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, use.asset);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/PreCurseCombatIntegrationQA/authoring-summary.txt", "PASS: " + arts.Length + " consumers, " + arts.Sum(a => UniqueFrames(a).Length) + " imported frames. Existing clips, phase timings and palette unchanged.");
    }
}
