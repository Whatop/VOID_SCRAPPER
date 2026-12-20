using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Exercise saved scene owners and their real pre-render entry point, not a copy of the snap formula.
public sealed class ParallaxJitterTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    Scene scene;
    SpaceBackgroundGenerator2D owner;
    Camera camera;
    SpriteRenderer[] layers;
    Action<Camera> render;
    static object Get(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);
    static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Flags).Invoke(obj, args);

    [SetUp] public void OpenProductionOwner()
    {
        scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Expedition.unity");
        owner = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)).Single();
        camera = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Single(c => c.CompareTag("MainCamera"));
        typeof(SpaceBackgroundGenerator2D).GetField("targetCamera", Flags).SetValue(owner, camera);
        Call(owner, "BeginRegionPresentation");
        layers = new[] { "farSpace", "midStars", "nearDebris" }.Select(n => (SpriteRenderer)Get(owner, n)).ToArray();
        render = (Action<Camera>)Delegate.CreateDelegate(typeof(Action<Camera>), owner, typeof(SpaceBackgroundGenerator2D).GetMethod("SyncForCameraRender", Flags));
    }
    [TearDown] public void ClosePreview() { EditorSceneManager.ClosePreviewScene(scene); }
    void Move(float x, float y)
    {
        camera.transform.position = new Vector3(x, y, -10);
        camera.ResetWorldToCameraMatrix();
        render(camera);
    }
    Vector2 Offset(int i) => (Vector2)(layers[i].transform.position - camera.cameraToWorldMatrix.MultiplyPoint3x4(Vector3.zero));
    void AssertGrid()
    {
        for (int i = 0; i < 3; i++)
        {
            Vector2 pixel = Offset(i) * layers[i].sprite.pixelsPerUnit;
            // Float Transform subtraction at kilometre-scale test coordinates has a
            // few thousandths of a source-pixel ULP; this is not an accumulated phase.
            Assert.That(pixel.x, Is.EqualTo(Mathf.Round(pixel.x)).Within(.005f), layers[i].name + " x");
            Assert.That(pixel.y, Is.EqualTo(Mathf.Round(pixel.y)).Within(.005f), layers[i].name + " y");
        }
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)]
    public void SlowCameraTravelDoesNotReverseOrOscillateInsideTheSamePixel(int layer)
    {
        Move(-1.013f, -.617f);
        float previous = Offset(layer).x;
        for (int frame = 1; frame <= 1200; frame++)
        {
            Move(-1.013f + frame * .0013f, -.617f);
            AssertGrid();
            float current = Offset(layer).x;
            Assert.That(current, Is.LessThanOrEqualTo(previous + .00001f), "Monotonic camera motion must not vibrate backwards");
            Assert.That(Mathf.Abs(current - previous), Is.LessThanOrEqualTo(1f / 32f + .00001f));
            previous = current;
        }
    }

    [TestCase(-1f, 0f)] [TestCase(0f, -1f)] [TestCase(-1f, 1f)] [TestCase(1f, -1f)]
    public void NegativeDiagonalAndLongTravelRemainAlignedWithoutAccumulatedDrift(float x, float y)
    {
        Move(.173f, -.281f);
        var initial = layers.Select(l => l.transform.position).ToArray();
        for (int frame = 0; frame < 10000; frame++)
        {
            Move(x * frame * .17313f, y * frame * .11927f);
            AssertGrid();
        }
        Move(.173f, -.281f);
        CollectionAssert.AreEqual(initial, layers.Select(l => l.transform.position).ToArray());
    }

    [Test]
    public void RenderViewOverrideIsRespectedWithoutChangingCameraOrPlayer()
    {
        Move(.013f, .029f);
        Vector3 transform = camera.transform.position;
        camera.worldToCameraMatrix = Matrix4x4.TRS(new Vector3(7.013f, -2.019f, -10), Quaternion.identity, Vector3.one).inverse;
        render(camera);
        AssertGrid();
        Assert.That(camera.transform.position, Is.EqualTo(transform));
        Vector2 before = Offset(0);
        render(camera);
        Assert.That(Offset(0), Is.EqualTo(before));
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)]
    public void ActualRendererWrapHasExactTileDistanceAndNoVisiblePhaseJump(int index)
    {
        float factor = new[] { .08f, .28f, .60f }[index];
        float tile = layers[index].sprite.rect.width / layers[index].sprite.pixelsPerUnit;
        Assert.That(layers[index].sprite.bounds.size.x, Is.EqualTo(tile));
        float wrapCamera = tile * .5f / factor;
        Move(wrapCamera - .03f / factor, -.173f);
        float before = Offset(index).x;
        Move(wrapCamera + .03f / factor, -.173f);
        float after = Offset(index).x;
        AssertGrid();
        Assert.That(Mathf.Abs(after - before - tile), Is.LessThan(.1f));
        Assert.That(layers[index].size.x / tile % 2f, Is.Zero);
    }

    [Test]
    public void RegionSwitchZoomAndReentryPreservePixelPhaseAndReusableHierarchy()
    {
        Move(-57.127f, 23.081f);
        Vector2[] offsets = Enumerable.Range(0, 3).Select(Offset).ToArray();
        int[] ids = layers.Select(l => l.GetInstanceID()).ToArray();
        foreach (var depth in new[] { ExpeditionDepth.DeepZone1, ExpeditionDepth.DeepZone2, ExpeditionDepth.FinalNetwork, ExpeditionDepth.Normal })
        {
            Call(owner, "OnRegionPresentationChanged", ExpeditionDepth.Normal, depth);
            foreach (float zoom in new[] { 4.21875f, 5.137f, 17.613f, 4.21875f })
            {
                camera.orthographicSize = zoom;
                render(camera); AssertGrid();
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(Offset(i), Is.EqualTo(offsets[i]));
                    var layer = layers[i];
                    Assert.That(layer.size.x * 32 % 1, Is.Zero);
                    Assert.That(layer.size.y * 32 % 1, Is.Zero);
                    Assert.That(layer.size.x / layer.sprite.bounds.size.x % 2, Is.Zero);
                    Assert.That(layer.bounds.Contains(new Vector3(camera.transform.position.x + zoom * camera.aspect, camera.transform.position.y + zoom, layer.transform.position.z)), Is.True);
                    Assert.That(layer.transform.lossyScale, Is.EqualTo(Vector3.one));
                    Assert.That(layer.transform.rotation, Is.EqualTo(Quaternion.identity));
                }
            }
        }
        Call(owner, "OnRegionRunEnded", new object[] { null });
        Assert.That(layers.All(l => !l.enabled), Is.True);
        Call(owner, "BeginRegionPresentation"); render(camera); AssertGrid();
        CollectionAssert.AreEqual(ids, layers.Select(l => l.GetInstanceID()).ToArray());
        CollectionAssert.AreEqual(new[] { .08f, .28f, .60f }, new[] { "farSpaceParallax", "midStarsParallax", "nearDebrisParallax" }.Select(n => (float)Get(owner, n)).ToArray());
    }

    [Test]
    public void RenderCallbackDoesNotAllocateOrChangeNonTargetCameras()
    {
        Move(.127f, -.293f);
        for (int i = 0; i < 128; i++) render(camera);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1024; i++) render(camera);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        var position = layers[0].transform.position;
        render(null);
        Assert.That(layers[0].transform.position, Is.EqualTo(position));
    }

    [Test]
    public void SettlementHasNoParallaxOwner()
    {
        var settlement = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Settlement.unity");
        try { Assert.That(settlement.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)), Is.Empty); }
        finally { EditorSceneManager.ClosePreviewScene(settlement); }
    }
}
