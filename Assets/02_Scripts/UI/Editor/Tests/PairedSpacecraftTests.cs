using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class PairedSpacecraftTests
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, F).Invoke(o, args);
    static T Get<T>(object o, string n) => (T)o.GetType().GetField(n, F).GetValue(o);
    static CursePresentationPalette Palette => CursePresentation.Palette;
    static IEnumerable<string> Exports => AllExports().Select(e => Path.GetFileName(e.@export));
    static IEnumerable<PairedSpacecraftAuthoring.Export> AllExports()
    {
        var m = PairedSpacecraftAuthoring.Read();
        return m.pairs.SelectMany(p => new[] { p.styles.Smooth, p.styles.Pixel }).Concat(m.deathFragments);
    }
    [TestCaseSource(nameof(Exports))]
    public void ExactApprovedImportHasUntrimmedCanvasPivotPpuAndFiltering(string filename)
    {
        var e = AllExports().Single(x => Path.GetFileName(x.@export) == filename);
        string path = PairedSpacecraftAuthoring.Destination(e);
        CollectionAssert.AreEqual(File.ReadAllBytes(e.@export), File.ReadAllBytes(path));
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
        Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(e.PPU));
        Assert.That(importer.filterMode.ToString(), Is.EqualTo(e.filter));
        Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(importer.mipmapEnabled, Is.False);
        Assert.That(importer.sRGBTexture && importer.alphaIsTransparency, Is.True);
        Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
        var sprite = PairedSpacecraftAuthoring.Imported(e);
        Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(e.dimensions[0], e.dimensions[1])));
        Assert.That(Vector2.Distance(sprite.pivot, new Vector2(e.pivot[0] * e.dimensions[0], e.pivot[1] * e.dimensions[1])), Is.LessThan(.0001));
        Assert.That(sprite.packed, Is.False);
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) Assert.That(importer.GetPlatformTextureSettings(platform).overridden, Is.False);
    }
    [TestCase("01_basic_ship", WeaponTreeType.MachineGun, "MachineGun")]
    [TestCase("01_basic_ship", WeaponTreeType.Shotgun, "MachineGun")]
    [TestCase("01_basic_ship", WeaponTreeType.Sniper, "MachineGun")]
    [TestCase("02_shotgun_ship", WeaponTreeType.MachineGun, "MachineGun")]
    [TestCase("02_shotgun_ship", WeaponTreeType.Shotgun, "Shotgun")]
    [TestCase("02_shotgun_ship", WeaponTreeType.Sniper, "Shotgun")]
    [TestCase("03_sniper_ship", WeaponTreeType.MachineGun, "MachineGun")]
    [TestCase("03_sniper_ship", WeaponTreeType.Shotgun, "Sniper")]
    [TestCase("03_sniper_ship", WeaponTreeType.Sniper, "Sniper")]
    public void AuthoritativeFallbackResolvesBeforeStyleAndFragments(string asset, WeaponTreeType weapon, string identity)
    {
        using (var state = new CursePresentationTests.State())
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Tutorial.unity");
            try
            {
                var visual = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerVisualStateController>(true)).Single();
                var ship = visual.GetComponent<PlayerShipVisualController>();
                Call(ship, "Awake");
                ship.SetShipDefinition(AssetDatabase.LoadAssetAtPath<ShipDefinition>("Assets/02_Scripts/Settlement/" + asset + ".asset"), false);
                var pair = Palette.craftPairs.Single(p => p.id == identity);
                var body = Get<SpriteRenderer>(visual, "baseSpriteRenderer");
                var scale = body.transform.localToWorldMatrix;
                foreach (bool cursed in new[] { false, true, false, true })
                {
                    if (cursed) state.progress.TryAcquirePersistentStoryTrait(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset"));
                    else state.progress.ResetProgress();
                    Call(visual, "RefreshCurseState");
                    for (int i = 0; i < 4; i++)
                    {
                        Call(visual, "HandleShipVisualChanged", weapon, ship.GetSprite(weapon));
                        ship.ApplyVisual(weapon);
                        Call(visual, "ApplyBaseSpriteState");
                        Assert.That(visual.CanonicalBodySprite, Is.SameAs(pair.canonical));
                        Assert.That(body.sprite, Is.SameAs(cursed ? pair.pixel : pair.smooth));
                        Assert.That(body.transform.localToWorldMatrix, Is.EqualTo(scale));
                    }
                    var parts = Get<Rigidbody2D[]>(visual.GetComponent<ShipDeathBreakup>(), "parts");
                    for (int i = 0; i < 4; i++)
                    {
                        var r = parts[i].GetComponent<SpriteRenderer>();
                        Assert.That(r.sprite, Is.SameAs(Palette.ResolveFragment(pair.canonical, cursed, i)));
                        Assert.That(Vector3.Distance(r.transform.TransformPoint(r.sprite.bounds.center), body.transform.position), Is.LessThan(.0001), "Fragment canvas reconstructs body at the existing rest transform");
                        Assert.That(Vector3.Distance(Vector3.Scale(r.sprite.bounds.size, r.transform.lossyScale), Vector3.Scale(body.sprite.bounds.size, body.transform.lossyScale)), Is.LessThan(.0001));
                    }
                }
                Call(visual, "OnDisable");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    [Test]
    public void UnknownProgressDoesNotReplaceAnAlreadyResolvedBody()
    {
        using (var state = new CursePresentationTests.State(false, true))
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Tutorial.unity");
            try
            {
                var visual = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerVisualStateController>(true)).Single();
                var body = Get<SpriteRenderer>(visual, "baseSpriteRenderer");
                var existing = Palette.craftPairs.Single(p => p.id == "Sniper").pixel;
                body.sprite = existing;
                visual.RefreshVisualState();
                Assert.That(body.sprite, Is.SameAs(existing));
                Call(visual, "OnDisable");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    [TestCase("Tutorial")][TestCase("Expedition")]
    public void EveryFragmentSetReconstructsAtSavedSceneScale(string name)
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/" + name + ".unity");
        try
        {
            var visual = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerVisualStateController>(true)).Single();
            var body = Get<SpriteRenderer>(visual, "baseSpriteRenderer");
            var breakup = visual.GetComponent<ShipDeathBreakup>();
            var parts = Get<Rigidbody2D[]>(breakup, "parts");
            foreach (var pair in Palette.craftPairs.Where(p => p.id != "EnemyBasic"))
            foreach (bool cursed in new[] { false, true })
            {
                breakup.RefreshSprites(pair.canonical, cursed);
                foreach (var part in parts)
                {
                    var sprite = part.GetComponent<SpriteRenderer>().sprite;
                    Assert.That(Vector3.Distance(part.transform.TransformPoint(sprite.bounds.center), body.transform.position), Is.LessThan(.0001));
                    Assert.That(Vector2.Distance(Vector2.Scale(sprite.bounds.size, part.transform.lossyScale), Vector2.Scale(pair.pixel.bounds.size, body.transform.lossyScale)), Is.LessThan(.0001));
                }
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    [Test]
    public void BasicEnemyReenableUsesCurrentPossessionWithoutChangingGeometry()
    {
        using (var state = new CursePresentationTests.State())
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PairedSpacecraftAuthoring.Enemy));
            try
            {
                var binding = root.GetComponent<CurseSpritePresentation>();
                var body = root.GetComponent<SpriteRenderer>(); var matrix = root.transform.localToWorldMatrix;
                var polygon = root.GetComponent<PolygonCollider2D>(); var points = polygon.points;
                var pair = Palette.craftPairs.Single(p => p.id == "EnemyBasic");
                for (int i = 0; i < 3; i++)
                {
                    Call(binding, "OnEnable"); Assert.That(body.sprite, Is.SameAs(pair.smooth));
                    state.progress.TryAcquirePersistentStoryTrait(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset"));
                    Assert.That(body.sprite, Is.SameAs(pair.pixel));
                    Call(binding, "OnDisable"); root.SetActive(false); state.progress.ResetProgress(); root.SetActive(true);
                    Call(binding, "OnEnable"); Assert.That(body.sprite, Is.SameAs(pair.smooth));
                    Call(binding, "OnDisable");
                    Assert.That(root.transform.localToWorldMatrix, Is.EqualTo(matrix)); CollectionAssert.AreEqual(points, polygon.points);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    [Test]
    public void HangarPreviewKeepsEachCraftIdentityInBothLoadedStyles()
    {
        using (var state = new CursePresentationTests.State())
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Settlement.unity");
            try
            {
                var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SettlementHUD>(true)).Single();
                foreach (var pair in Palette.craftPairs.Where(p => p.id != "EnemyBasic"))
                {
                    state.progress.ResetProgress(); Call(hud, "RefreshShipPreview", pair.canonical);
                    Assert.That(Get<UnityEngine.UI.Image>(hud, "shipPreviewImage").sprite, Is.SameAs(pair.smooth));
                    state.progress.TryAcquirePersistentStoryTrait(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset"));
                    Call(hud, "RefreshShipPreview", pair.canonical);
                    foreach (string field in new[] { "curseGhostImage", "curseEdgeImage", "curseBaseImage", "curseAccentImage" })
                        Assert.That(Get<UnityEngine.UI.Image>(hud, field).sprite, Is.SameAs(pair.pixel));
                }
                Call(hud, "OnDisable");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    [Test]
    public void ActiveHitFlashTracksChangedBodyWithoutRestartingItsLifetime()
    {
        var root = new GameObject("Isolated flash regression");
        try
        {
            var body = root.AddComponent<SpriteRenderer>();
            body.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Space Kit/Player/MuchineGun.png").OfType<Sprite>().First();
            var flash = root.AddComponent<SpriteHitFlash2D>();
            // EditMode's deltaTime depends on the preceding Editor work. Keep this
            // isolated test flash alive across both manual coroutine steps.
            typeof(SpriteHitFlash2D).GetField("duration", F).SetValue(flash, 60f);
            Call(flash, "Awake");
            var sequence = (IEnumerator)Call(flash, "FlashRoutine", 1f);
            Assert.That(sequence.MoveNext(), Is.True);
            var overlay = root.GetComponentsInChildren<SpriteRenderer>().Single(r => r != body);
            Assert.That(overlay.enabled, Is.True);
            body.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Space Kit/Player/Sniper.png").OfType<Sprite>().First();
            Assert.That(sequence.MoveNext(), Is.True);
            Assert.That(overlay.sprite, Is.SameAs(body.sprite), "An already-active flash must follow the new body on its next rendered frame.");
            Call(flash, "OnDisable");
            Assert.That(overlay.enabled, Is.False);
        }
        finally { Object.DestroyImmediate(root); }
    }
}
