using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Narrow saved-state integration of the final pack-46 icons and four pack-45 NPC bodies.
public static class EquipmentNpcArtAuthoring
{
    public const string MapPath = "ArtTools/Aseprite/Output/46_EquipmentIconsFullSet/integration-map.json";
    [Serializable] public class ImportSettings { public float pixelsPerUnit; public float[] pivot; public int maxTextureSize; }
    [Serializable] public class OldIcon { public string path, GUID; }
    [Serializable] public class Entry
    {
        public string catalog, id, definition, definitionGUID, source, sourceSHA256, export, exportSHA256, proposedImport;
        public ImportSettings expectedImport;
        public OldIcon existingIcon;
    }
    [Serializable] class Entries { public Entry[] entries; }
    [Serializable] class NpcProduction { public string asset, rendererFileID, rendererPath, oldGUID; }
    [Serializable] class NpcEntry { public string id, export; public float ppu; public NpcProduction production; }
    [Serializable] class NpcEntries { public NpcEntry[] entries; }
    public static Entry[] ReadEntries() => JsonUtility.FromJson<Entries>("{\"entries\":" + File.ReadAllText(MapPath) + "}").entries;
    public static Sprite IconForTrait(string id)
    {
        var entry = ReadEntries().Single(e => e.catalog == "TraitCatalog_Main" && e.id == id);
        return AssetDatabase.LoadAssetAtPath<Sprite>(entry.proposedImport) ?? throw new InvalidOperationException("Import final equipment artwork first: " + id);
    }
    static string Hash(string path)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static void ValidateCopy(string source, string destination)
    {
        Require(File.Exists(source), "Missing final export: " + source);
        Require(!File.Exists(destination) || File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(destination)), "Different existing artwork: " + destination);
    }
    internal static Sprite Import(string source, string destination, float ppu)
    {
        ValidateCopy(source, destination);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination)) File.Copy(source, destination);
        AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu; importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.sRGBTexture = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 64;
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(.5f, .5f); importer.SetTextureSettings(settings); importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(destination);
    }
    public static void ImportEquipment()
    {
        ApprovedVisualIntegration.Guard();
        var entries = ReadEntries();
        Require(entries.Length == 113 && entries.Select(e => e.definitionGUID).Distinct().Count() == 113, "Expected 113 distinct definitions.");
        var traits = AssetDatabase.LoadAssetAtPath<TraitCatalog>("Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset").TraitDefinitions;
        var active = AssetDatabase.LoadAssetAtPath<ReinforcementCatalog>("Assets/02_Scripts/Config/Catalog/Reinforcement Catalog.asset").ReinforcementDefinitions;
        Require(traits.Count == 72 && active.Count == 41, "Catalog membership changed; reconcile handoff first.");
        Require(traits.Cast<Object>().Concat(active).Select(AssetDatabase.GetAssetPath).OrderBy(p => p).SequenceEqual(entries.Select(e => e.definition).OrderBy(p => p)), "Map must cover the exact live catalogs.");
        foreach (var e in entries)
        {
            var definition = AssetDatabase.LoadMainAssetAtPath(e.definition);
            string id = definition is TraitDefinition t ? t.TraitId : ((ReinforcementDefinition)definition).EquipmentId;
            Require(id == e.id && AssetDatabase.AssetPathToGUID(e.definition) == e.definitionGUID, "ID/GUID mismatch: " + e.id);
            Require(Hash(e.source) == e.sourceSHA256 && Hash(e.export) == e.exportSHA256, "Final art hash mismatch: " + e.id);
            ValidateCopy(e.export, e.proposedImport);
            var icon = new SerializedObject(definition).FindProperty("icon").objectReferenceValue;
            string current = AssetDatabase.GetAssetPath(icon);
            Require(current == e.existingIcon.path || current == e.proposedImport, "Unexpected icon binding: " + e.id);
            Require(e.expectedImport.pixelsPerUnit == 100 || e.expectedImport.pixelsPerUnit == 32, "Unexpected per-item PPU: " + e.id);
        }
        foreach (var e in entries)
        {
            Sprite icon = Import(e.export, e.proposedImport, e.expectedImport.pixelsPerUnit);
            var data = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(e.definition));
            data.FindProperty("icon").objectReferenceValue = icon; data.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("EQUIPMENT ART: 113 exact ID/GUID bindings; per-item PPU retained.");
    }
    public static void AuthorNpcBodies()
    {
        ApprovedVisualIntegration.Guard();
        var entries = JsonUtility.FromJson<NpcEntries>("{\"entries\":" + File.ReadAllText("ArtTools/Aseprite/Output/45_PlayerWorldArt/asset-map.json") + "}").entries.Where(e => e.id.StartsWith("NPC_", StringComparison.Ordinal)).ToArray();
        Require(entries.Length == 4, "Expected exactly four NPC roles.");
        foreach (var e in entries)
        {
            string path = "Assets/Art/ApprovedIntegration/PlayerWorldArt/" + e.id + ".png";
            ValidateCopy(e.export, path);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(e.production.asset);
            string relative = e.production.rendererPath.Substring(e.production.rendererPath.IndexOf('/') + 1);
            var renderer = source.transform.Find(relative).GetComponent<SpriteRenderer>();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer, out string _, out long fileId);
            Require(fileId.ToString() == e.production.rendererFileID, "NPC renderer identity changed: " + e.id);
            string current = AssetDatabase.GetAssetPath(renderer.sprite);
            Require(AssetDatabase.AssetPathToGUID(current) == e.production.oldGUID || current == path, "NPC body changed: " + e.id);
            Require(e.ppu == 32, "NPC PPU changed: " + e.id);
        }
        foreach (var e in entries)
        {
            var sprite = Import(e.export, "Assets/Art/ApprovedIntegration/PlayerWorldArt/" + e.id + ".png", e.ppu);
            var root = PrefabUtility.LoadPrefabContents(e.production.asset);
            try
            {
                string relative = e.production.rendererPath.Substring(e.production.rendererPath.IndexOf('/') + 1);
                var renderer = root.transform.Find(relative).GetComponent<SpriteRenderer>();
                if (renderer.sprite != sprite) { renderer.sprite = sprite; PrefabUtility.SaveAsPrefabAsset(root, e.production.asset); }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets(); Debug.Log("NPC ART: four mapped body renderers updated; complete authored craft hierarchy preserved.");
    }
    public static void Run() { ImportEquipment(); AuthorNpcBodies(); }
}
