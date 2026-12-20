using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Read-only production inspection and disposable uGUI geometry fixtures.
public sealed class ReplacementNineSliceTests
{
    public const string SpritePath = "Assets/Art/ApprovedIntegration/RegionPresentation/UI_RegionTransition_SharedBackdrop.png";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    [TestCase("Expedition")]
    [TestCase("Tutorial")]
    public void SavedReplacementUsesTheCorrectSlicedPixelDensity(string name)
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/" + name + ".unity");
        try
        {
            var prompt = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<InteractionPromptUI>(true)).Single();
            var panel = (GameObject)typeof(InteractionPromptUI).GetField("lootDetailRoot", Flags).GetValue(prompt);
            var image = panel.GetComponent<Image>();
            Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo(SpritePath));
            Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(image.preserveAspect, Is.False);
            Assert.That(image.sprite.border, Is.EqualTo(Vector4.one * 24));
            Assert.That(image.pixelsPerUnitMultiplier, Is.EqualTo(3.125f));
            Assert.That(image.sprite.pixelsPerUnit, Is.EqualTo(32));
            Assert.That(image.canvas.referencePixelsPerUnit, Is.EqualTo(100));
            Assert.That(image.pixelsPerUnit * image.pixelsPerUnitMultiplier, Is.EqualTo(1).Within(.0001));
            Assert.That(panel.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(panel.GetComponent<LayoutGroup>(), Is.Null);
            Assert.That(panel.GetComponent<ContentSizeFitter>(), Is.Null);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void SpriteImportPreservesAuthoredBorderAndPointPixels()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        Assert.That(importer.spriteBorder, Is.EqualTo(Vector4.one * 24));
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
        Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(importer.mipmapEnabled, Is.False);
        CollectionAssert.AreEqual(System.IO.File.ReadAllBytes(SpritePath),
            System.IO.File.ReadAllBytes("ArtTools/Aseprite/Output/32_RegionTransitionModal/UI_RegionTransition_SharedBackdrop.png"));
    }

    [TestCase(236, 142, .92f)]
    [TestCase(236, 142, .99f)]
    [TestCase(236, 142, 1f)]
    [TestCase(304, 168, 1f)]
    [TestCase(320, 180, 1f)]
    public void SlicedMeshPreservesSquareCornersAcrossSizeAndUniformEntranceScale(float width, float height, float scale)
    {
        var canvas = new GameObject("QA Canvas", typeof(RectTransform), typeof(Canvas));
        var panel = new GameObject("QA Replacement Image", typeof(RectTransform), typeof(Image));
        try
        {
            canvas.GetComponent<Canvas>().referencePixelsPerUnit = 100;
            panel.transform.SetParent(canvas.transform, false);
            var image = panel.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 3.125f;
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.transform.localScale = Vector3.one * scale;
            Vector2 border = MeshBorder(image);
            Assert.That(border.x, Is.EqualTo(24).Within(.001));
            Assert.That(border.y, Is.EqualTo(24).Within(.001));
            Assert.That(border.x * image.transform.lossyScale.x, Is.EqualTo(border.y * image.transform.lossyScale.y).Within(.001));
        }
        finally { Object.DestroyImmediate(panel); Object.DestroyImmediate(canvas); }
    }

    public static Vector2 MeshBorder(Image image)
    {
        using (var helper = new VertexHelper())
        {
            typeof(Image).GetMethod("OnPopulateMesh", Flags, null, new[] { typeof(VertexHelper) }, null).Invoke(image, new object[] { helper });
            var mesh = new Mesh();
            try
            {
                helper.FillMesh(mesh);
                float[] x = mesh.vertices.Select(v => v.x).Distinct().OrderBy(v => v).ToArray();
                float[] y = mesh.vertices.Select(v => v.y).Distinct().OrderBy(v => v).ToArray();
                Assert.That(x.Length, Is.EqualTo(4)); Assert.That(y.Length, Is.EqualTo(4));
                return new Vector2(x[1] - x[0], y[1] - y[0]);
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
