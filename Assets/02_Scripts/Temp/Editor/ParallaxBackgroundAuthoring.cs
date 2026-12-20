using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit saved-state migration, never an import callback or runtime factory.
public static class ParallaxBackgroundAuthoring
{
    public const string Art = "Assets/Art/ApprovedIntegration/ParallaxBackground/";
    public static readonly string[] Sources =
    {
        "ArtTools/Aseprite/Output/35_FarSpace/BG_FarSpace.png",
        "ArtTools/Aseprite/Output/36_MidDistanceSpace/BG_MidDistanceSpace.png",
        "ArtTools/Aseprite/Output/37_NearDebris/BG_NearDebris.png"
    };

    public static void Author()
    {
        ApprovedVisualIntegration.Guard();
        Directory.CreateDirectory(Art);
        Directory.CreateDirectory("Logs/ParallaxBackground/Before");
        Sprite[] sprites = Sources.Select(Import).ToArray();
        foreach (string name in new[] { "Tutorial", "Expedition" })
        {
            string path = "Assets/01_Scenes/" + name + ".unity";
            string backup = "Logs/ParallaxBackground/Before/" + name + ".unity";
            if (!File.Exists(backup)) File.Copy(path, backup);
            var scene = EditorSceneManager.OpenScene(path);
            var owner = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)).Single();
            var so = new SerializedObject(owner);
            var plate = (SpriteRenderer)so.FindProperty("regionPlate").objectReferenceValue;
            var root = Child(owner.transform, "RegionParallax");
            string[] names = { "FarSpace", "MidStars", "NearDebris" };
            string[] fields = { "farSpace", "midStars", "nearDebris" };
            for (int i = 0; i < 3; i++)
            {
                var child = Child(root, names[i]);
                var renderer = child.GetComponent<SpriteRenderer>();
                if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[i];
                renderer.sharedMaterial = plate.sharedMaterial;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                renderer.size = sprites[i].bounds.size * 2;
                renderer.sortingLayerID = plate.sortingLayerID;
                renderer.sortingOrder = -120 + i;
                renderer.color = Color.white;
                child.localPosition = new Vector3(0, 0, 10);
                so.FindProperty(fields[i]).objectReferenceValue = renderer;
            }
            so.FindProperty("farSpaceParallax").floatValue = .08f;
            so.FindProperty("midStarsParallax").floatValue = .28f;
            so.FindProperty("nearDebrisParallax").floatValue = .60f;
            so.FindProperty("tutorialRegionPresentation").boolValue = name == "Tutorial";
            so.FindProperty("moveWithFollowTarget").boolValue = true;
            so.FindProperty("syncBeforeCameraRender").boolValue = true;
            so.FindProperty("generateOnStart").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            plate.enabled = false;
            plate.transform.parent.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/ParallaxBackground/authoring.txt", "Authored Tutorial and Expedition only. Imported byte-identical standalone gameplay tiles. No source artwork modified.\n" + string.Join("\n", Sources));
    }
    private static Sprite Import(string source)
    {
        string path = Art + Path.GetFileName(source);
        if (!File.Exists(path)) File.Copy(source, path);
        else if (!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(source)))
            throw new InvalidOperationException("Existing art differs; refusing overwrite: " + path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(.5f, .5f);
        settings.spriteBorder = Vector4.zero;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static Transform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child == null) { child = new GameObject(name).transform; child.SetParent(parent, false); }
        child.localScale = Vector3.one; child.localRotation = Quaternion.identity;
        return child;
    }
}
