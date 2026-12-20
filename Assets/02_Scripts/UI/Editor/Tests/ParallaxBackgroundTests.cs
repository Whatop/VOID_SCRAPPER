using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class ParallaxBackgroundTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Get(object owner, string name) => owner.GetType().GetField(name, Flags).GetValue(owner);
    static object Call(object owner, string name, params object[] args) => owner.GetType().GetMethod(name, Flags).Invoke(owner, args);

    [TestCase("Tutorial", 0)] [TestCase("Expedition", 1)]
    public void ProductionHasOneOwnerThreeTiledLayersAndNoActiveFrame(string name, int identity)
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/" + name + ".unity");
        try
        {
            var owner = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)).Single();
            Assert.That(owner.UsesRegionParallax, Is.True);
            var plate = (SpriteRenderer)Get(owner, "regionPlate");
            Assert.That(plate.gameObject.activeInHierarchy, Is.False);
            string[] fields = { "farSpace", "midStars", "nearDebris" };
            string[] factors = { "farSpaceParallax", "midStarsParallax", "nearDebrisParallax" };
            float[] values = { .08f, .28f, .60f };
            for (int i = 0; i < 3; i++)
            {
                var layer = (SpriteRenderer)Get(owner, fields[i]);
                Assert.That(AssetDatabase.GetAssetPath(layer.sprite), Is.EqualTo(ParallaxBackgroundAuthoring.Art + Path.GetFileName(ParallaxBackgroundAuthoring.Sources[i])));
                Assert.That(layer.drawMode, Is.EqualTo(SpriteDrawMode.Tiled));
                Assert.That(layer.tileMode, Is.EqualTo(SpriteTileMode.Continuous));
                Assert.That(layer.transform.localScale, Is.EqualTo(Vector3.one));
                if (name == "Tutorial") Assert.That(layer.GetComponents<MonoBehaviour>().All(c => c is CurseSpritePresentation), Is.True);
                else Assert.That(layer.GetComponents<MonoBehaviour>(), Is.Empty);
                Assert.That((float)Get(owner, factors[i]), Is.EqualTo(values[i]));
                Assert.That(layer.sortingLayerID, Is.EqualTo(plate.sortingLayerID));
                Assert.That(layer.sortingOrder, Is.EqualTo(-120 + i));
            }
            Assert.That(SpaceBackgroundGenerator2D.RegionPlateIndex((bool)Get(owner, "tutorialRegionPresentation"), ExpeditionDepth.Normal), Is.EqualTo(identity));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)]
    public void ProductionPixelsMatchApprovedTileAndOppositeEdgesMatch(int index)
    {
        string source = ParallaxBackgroundAuthoring.Sources[index];
        string path = ParallaxBackgroundAuthoring.Art + Path.GetFileName(source);
        CollectionAssert.AreEqual(File.ReadAllBytes(source), File.ReadAllBytes(path));
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
        Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(importer.mipmapEnabled, Is.False);
        Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(32));
        var texture = new Texture2D(2, 2);
        try
        {
            texture.LoadImage(File.ReadAllBytes(path));
            Color32[] pixels = texture.GetPixels32(); int w = texture.width, h = texture.height;
            for (int y = 0; y < h; y++) Assert.That(pixels[y * w], Is.EqualTo(pixels[y * w + w - 1]), "left/right " + y);
            for (int x = 0; x < w; x++) Assert.That(pixels[x], Is.EqualTo(pixels[(h - 1) * w + x]), "top/bottom " + x);
            if (index > 0) Assert.That(pixels.Count(p => p.a != 0) / (float)pixels.Length, Is.LessThan(.002), "Sparse transparent overlays");
        }
        finally { Object.DestroyImmediate(texture); }
    }

    [TestCase(.08f)] [TestCase(.28f)] [TestCase(.60f)]
    public void ScreenTravelMatchesFactorWithoutAccumulation(float factor)
    {
        var tile = new Vector2(16, 16); var movement = new Vector2(4, -3);
        var phase = SpaceBackgroundGenerator2D.WrappedParallaxOffset(movement, factor, tile, 32);
        Assert.That(Vector2.Distance(phase, movement * factor), Is.LessThan(.023f));
        // Large travel and return to the same world point produce the same phase without any reset.
        SpaceBackgroundGenerator2D.WrappedParallaxOffset(new Vector2(17003, -19001), factor, tile, 32);
        Assert.That(SpaceBackgroundGenerator2D.WrappedParallaxOffset(movement, factor, tile, 32), Is.EqualTo(phase));
        Assert.That(phase.x * 32, Is.EqualTo(Mathf.Round(phase.x * 32)));
    }

    [TestCase(16f)] [TestCase(32f)]
    public void WrappingPreservesPatternAndCoverageAtNegativeCoordinatesAndZoom(float side)
    {
        var tile = Vector2.one * side;
        foreach (float x in new[] { -side * 500, -side - .03125f, -side * .5f, -.03125f, 0, side * .5f, side * 701 })
        {
            var phase = SpaceBackgroundGenerator2D.WrappedParallaxOffset(new Vector2(x, -x), 1, tile, 32);
            var next = SpaceBackgroundGenerator2D.WrappedParallaxOffset(new Vector2(x + side, -x - side), 1, tile, 32);
            Assert.That(next, Is.EqualTo(phase));
            foreach (var halfView in new[] { new Vector2(7.5f, 4.21875f), new Vector2(24, 13.5f), new Vector2(40, 30) })
            {
                var size = SpaceBackgroundGenerator2D.ParallaxCoverage(halfView, tile);
                Assert.That(size.x * .5f - Mathf.Abs(phase.x), Is.GreaterThan(halfView.x));
                Assert.That(size.y * .5f - Mathf.Abs(phase.y), Is.GreaterThan(halfView.y));
                Assert.That(size.x / side % 2, Is.Zero);
                Assert.That(size.y / side % 2, Is.Zero);
            }
        }
    }

    [Test]
    public void RegionEventsReuseRenderersHideOnRunEndAndRestoreWithoutOldFrame()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Expedition.unity");
        try
        {
            var owner = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)).Single();
            var root = ((SpriteRenderer)Get(owner, "farSpace")).transform.parent;
            var ids = root.GetComponentsInChildren<SpriteRenderer>().Select(r => r.GetInstanceID()).ToArray();
            Assert.That((bool)Call(owner, "BeginRegionPresentation"), Is.True);
            var update = (Action)Delegate.CreateDelegate(typeof(Action), owner,
                typeof(SpaceBackgroundGenerator2D).GetMethod("FitRegionPlate", Flags));
            for (int i = 0; i < 128; i++) update();
            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 512; i++) update();
            long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
            Assert.That(allocatedBytes, Is.Zero, "Steady-state background update allocations");
            foreach (var depth in new[] { ExpeditionDepth.Normal, ExpeditionDepth.DeepZone1, ExpeditionDepth.DeepZone2, ExpeditionDepth.FinalNetwork, ExpeditionDepth.Normal })
            {
                Call(owner, "OnRegionPresentationChanged", ExpeditionDepth.Normal, depth);
                int index = SpaceBackgroundGenerator2D.RegionPlateIndex(false, depth);
                Assert.That(owner.CurrentRegionBackgroundIndex, Is.EqualTo(index));
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>())
                    Assert.That(renderer.color, Is.EqualTo(((Color[])Get(owner, "regionParallaxTints"))[index]));
                CollectionAssert.AreEqual(ids, root.GetComponentsInChildren<SpriteRenderer>().Select(r => r.GetInstanceID()));
            }
            owner.ApplyBossEncounterPresentationImmediate();
            Assert.That(((SpriteRenderer)Get(owner, "midStars")).color.a, Is.Zero);
            owner.ApplyExplorationPresentationImmediate();
            Assert.That(((SpriteRenderer)Get(owner, "midStars")).color.a, Is.EqualTo(1));
            Call(owner, "OnRegionRunEnded", new object[] { null });
            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().All(r => !r.enabled), Is.True);
            Call(owner, "BeginRegionPresentation");
            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().All(r => r.enabled), Is.True);
            Assert.That(((SpriteRenderer)Get(owner, "regionPlate")).enabled, Is.False);
            Call(owner, "OnDisable");
            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().All(r => !r.enabled), Is.True);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
