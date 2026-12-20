using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed partial class CursePresentationTests
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static T Get<T>(object o, string n) => (T)o.GetType().GetField(n, F).GetValue(o);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
    static void Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, F).Invoke(o, args);
    static CursePresentationPalette Palette => AssetDatabase.LoadAssetAtPath<CursePresentationPalette>(CursePresentationAuthoring.PalettePath);
    static TraitDefinition Curse => AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
    static System.Collections.Generic.IEnumerable<string> Pairs => CursePresentationAuthoring.ReadPairs().Where(p => !string.IsNullOrEmpty(p.nonPixel.export)).Select(p => p.pairID);
    static Sprite Sprite(string id, bool cursed) { var p = Palette.pairs.Single(p => p.id == id); return cursed ? p.pixel : p.smooth; }

    internal sealed class State : IDisposable
    {
        public readonly GameObject root = new GameObject("Isolated presentation state");
        public readonly PermanentProgress progress;
        public readonly GameBootstrap boot;
        readonly PermanentProgress oldProgress;
        readonly GameBootstrap oldBoot;
        public State(bool loaded = true, bool cursed = false)
        {
            root.SetActive(false);
            oldProgress = PermanentProgress.Instance; oldBoot = GameBootstrap.Instance;
            progress = root.AddComponent<PermanentProgress>(); boot = root.AddComponent<GameBootstrap>();
            typeof(PermanentProgress).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, progress);
            typeof(GameBootstrap).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, boot);
            progress.LoadFromSave(new SaveData());
            if (cursed) progress.TryAcquirePersistentStoryTrait(Curse);
            Set(boot, "<IsProgressLoaded>k__BackingField", loaded);
            CursePresentation.Initialize(boot, progress);
        }
        public void Dispose()
        {
            CursePresentation.Shutdown(); Object.DestroyImmediate(root);
            typeof(PermanentProgress).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, oldProgress);
            typeof(GameBootstrap).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, oldBoot);
        }
    }

    [TestCaseSource(nameof(Pairs))]
    public void ExactPairPreservesOriginalAndWorldFootprintWithUnscaledSmoothImport(string id)
    {
        var p = CursePresentationAuthoring.ReadPairs().Single(p => p.pairID == id);
        var pair = Palette.pairs.Single(x => x.id == id);
        Assert.That(pair.pixel, Is.EqualTo(CursePresentationAuthoring.Pixel(p)));
        string path = CursePresentationAuthoring.Destination(p);
        CollectionAssert.AreEqual(File.ReadAllBytes(p.nonPixel.export), File.ReadAllBytes(path));
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(p.nonPixel.ppu));
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
        Assert.That(importer.wrapMode, Is.EqualTo(id.StartsWith("BG_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp));
        Assert.That(importer.mipmapEnabled, Is.False); Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(importer.sRGBTexture && importer.alphaIsTransparency, Is.True);
        Assert.That(pair.smooth.rect.size, Is.EqualTo(new Vector2(p.nonPixel.dimensions[0], p.nonPixel.dimensions[1])));
        Assert.That(pair.smooth.pivot, Is.EqualTo(pair.smooth.rect.size / 2));
        if (pair.pixel != null) Assert.That(Vector3.Distance(pair.pixel.bounds.size, pair.smooth.bounds.size), Is.LessThan(.00001f));
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) Assert.That(importer.GetPlatformTextureSettings(platform).overridden, Is.False);
    }
    [Test]
    public void LoadedPossessionIsAuthoritativeAndFailedGrantResetReloadRemainSynchronized()
    {
        using (var s = new State(false, true))
        {
            Assert.That(CursePresentation.TryGetState(out _), Is.False, "Unknown progress cannot imply absence");
            Set(s.boot, "<IsProgressLoaded>k__BackingField", true);
            CursePresentation.Initialize(s.boot, s.progress);
            Assert.That(CursePresentation.TryGetState(out bool cursed) && cursed, Is.True, "Boot needs no player");
            s.progress.ResetProgress(); Assert.That(CursePresentation.TryGetState(out cursed) && !cursed, Is.True);
            Assert.That(s.progress.TryAcquirePersistentStoryTrait(null), Is.False);
            Assert.That(CursePresentation.TryGetState(out cursed) && !cursed, Is.True);
            Assert.That(s.progress.TryAcquirePersistentStoryTrait(Curse), Is.True);
            var saved = s.progress.CreateSaveData(); s.progress.ResetProgress(); s.progress.LoadFromSave(saved);
            Assert.That(CursePresentation.TryGetState(out cursed) && cursed, Is.True);
            Assert.That(s.progress.TryAcquirePersistentStoryTrait(Curse), Is.False, "Duplicate attempt is not a new grant");
        }
        Assert.That(CursePresentation.TryGetState(out _), Is.False);
    }
    [TestCase("PF_Meteor_Small_1")][TestCase("PF_Meteor_Large_1")][TestCase("PF_SupplyContainer")][TestCase("HighValueWreck")]
    public void FixedBodySwitchPreservesLiveIdentityPhysicsTransformAndVisibility(string name)
    {
        using (var s = new State())
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/" + name + ".prefab"));
            try
            {
                var binding = root.GetComponentInChildren<CurseSpritePresentation>(true);
                var renderer = Get<SpriteRenderer>(binding, "spriteRenderer");
                root.transform.SetPositionAndRotation(new Vector3(3, -4, 2), Quaternion.Euler(0, 0, 37)); root.transform.localScale *= .83f;
                var matrix = root.transform.localToWorldMatrix; int identity = root.GetInstanceID();
                var rb = root.GetComponent<Rigidbody2D>(); if (rb != null) { rb.linearVelocity = new Vector2(1.2f, -.7f); rb.angularVelocity = 12; }
                var meteor = root.GetComponent<MeteorObstacle>(); if (meteor != null) Set(meteor, "currentHp", 2);
                var harvest = root.GetComponent<HarvestObjectHealth>(); if (harvest != null) Set(harvest, "currentHp", 2f);
                renderer.color = new Color(.3f, .4f, .8f, .37f); renderer.enabled = false;
                binding.Refresh(); Assert.That(renderer.sprite, Is.EqualTo(Get<Sprite>(binding, "smoothSprite")));
                s.progress.TryAcquirePersistentStoryTrait(Curse); binding.Refresh();
                Assert.That(renderer.sprite, Is.EqualTo(Get<Sprite>(binding, "pixelSprite")));
                Assert.That(root.GetInstanceID(), Is.EqualTo(identity)); Assert.That(root.transform.localToWorldMatrix, Is.EqualTo(matrix));
                Assert.That(renderer.color.a, Is.EqualTo(.37f)); Assert.That(renderer.enabled, Is.False, "A consumed/destroyed visual must not be resurrected");
                if (meteor != null) Assert.That(Get<int>(meteor, "currentHp"), Is.EqualTo(2));
                if (harvest != null) Assert.That(harvest.CurrentHp, Is.EqualTo(2));
                if (rb != null) { Assert.That(rb.linearVelocity, Is.EqualTo(new Vector2(1.2f, -.7f))); Assert.That(rb.angularVelocity, Is.EqualTo(12)); }
                root.SetActive(false); s.progress.ResetProgress(); root.SetActive(true); binding.Refresh();
                Assert.That(renderer.sprite, Is.EqualTo(Get<Sprite>(binding, "smoothSprite")));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
    [Test]
    public void PickupKindInitializationReuseAndLiveSwitchRetainAmountMotionLifetimeAndPerKindScale()
    {
        using (var s = new State())
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup.prefab"));
            var pickup = root.GetComponent<RewardPickup>(); Call(pickup, "Awake");
            try
            {
                for (int pass = 0; pass < 3; pass++)
                {
                    foreach (var kind in new[] { CurrencyType.Credits, CurrencyType.ScrapParts, CurrencyType.StabilizedAlloy })
                    {
                        Call(pickup, "OnEnable"); pickup.InitializeCurrency(kind, 7, new Vector2(2, 3));
                        var renderer = Get<SpriteRenderer>(pickup, "spriteRenderer"); var visual = Get<Transform>(pickup, "visualRoot");
                        Sprite pixel = pickup.GetCurrencySprite(kind); Assert.That(renderer.sprite, Is.EqualTo(Palette.Resolve(pixel, false)));
                        Set(pickup, "lifeTimer", 11f); visual.localPosition += Vector3.up * .03f;
                        var position = visual.localPosition; var scale = visual.localScale;
                        s.progress.TryAcquirePersistentStoryTrait(Curse);
                        Assert.That(renderer.sprite, Is.EqualTo(pixel)); Assert.That(pickup.Amount, Is.EqualTo(7));
                        Assert.That(Get<float>(pickup, "lifeTimer"), Is.EqualTo(11)); Assert.That(Get<Vector2>(pickup, "currentVelocity"), Is.EqualTo(new Vector2(2, 3)));
                        Assert.That(visual.localPosition, Is.EqualTo(position)); Assert.That(visual.localScale, Is.EqualTo(scale));
                        Call(pickup, "OnDisable"); s.progress.ResetProgress();
                    }
                    Call(pickup, "OnEnable"); pickup.InitializeHeal(3, Vector2.zero);
                    Assert.That(Get<SpriteRenderer>(pickup, "spriteRenderer").sprite, Is.EqualTo(Sprite("PCO_Resource_Heal", false)));
                    Call(pickup, "OnDisable");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
    [Test]
    public void ShieldCellOverrideIsWorldOnlyAndOtherEquipmentKeepsItsIcon()
    {
        using (var s = new State())
        {
            var prefabPath = AssetDatabase.FindAssets("t:Prefab ReinforcementPickup").Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p) == "ReinforcementPickup.prefab");
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            try
            {
                var pickup = root.GetComponent<ReinforcementPickup>();
                var cell = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>("Assets/02_Scripts/Config/ReinforcementDefinition/Common/03_rf_shield_cell.asset");
                var other = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>("Assets/02_Scripts/Config/ReinforcementDefinition/Common/01_rf_emergency_repair_kit.asset");
                Sprite catalogIcon = cell.Icon;
                pickup.Initialize(cell, 2); Assert.That(Get<SpriteRenderer>(pickup, "iconRenderer").sprite, Is.EqualTo(Sprite("PCO_Item_ShieldCell", false)));
                Assert.That(cell.Icon, Is.EqualTo(catalogIcon)); pickup.Initialize(other, 1);
                Assert.That(Get<SpriteRenderer>(pickup, "iconRenderer").sprite, Is.EqualTo(other.Icon));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
    [TestCase("muchingun_ship")][TestCase("shotgun_ship")][TestCase("sniper_ship")][TestCase("missing_ship")]
    public void PlayerResolvesExistingShipAndWeaponIdentityBeforeSelectingEitherCraftStyle(string shipId)
    {
        using (var s = new State())
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Tutorial.unity");
            try
            {
                var visual = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerVisualStateController>(true)).Single();
                var ship = Get<PlayerShipVisualController>(visual, "shipVisualController");
                var definition = AssetDatabase.FindAssets("t:ShipDefinition").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ShipDefinition>).FirstOrDefault(d => d.ShipId == shipId);
                Call(ship, "Awake"); ship.SetShipDefinition(definition, false);
                foreach (WeaponTreeType weapon in Enum.GetValues(typeof(WeaponTreeType)))
                {
                    var authored = ship.GetSprite(weapon); Call(visual, "HandleShipVisualChanged", weapon, authored);
                    var expectedPixel = weapon == WeaponTreeType.MachineGun ? Get<Sprite>(visual, "normalMachineGunSprite") : authored;
                    var renderer = Get<SpriteRenderer>(visual, "baseSpriteRenderer");
                    Assert.That(renderer.sprite, Is.EqualTo(Palette.ResolveBody(expectedPixel, false)));
                    s.progress.TryAcquirePersistentStoryTrait(Curse); Call(visual, "RefreshCurseState"); Call(visual, "ApplyBaseSpriteState");
                    Assert.That(renderer.sprite, Is.EqualTo(Palette.ResolveBody(expectedPixel, true)));
                    s.progress.ResetProgress(); Call(visual, "RefreshCurseState"); Call(visual, "ApplyBaseSpriteState");
                    Assert.That(renderer.sprite, Is.EqualTo(Palette.ResolveBody(expectedPixel, false)));
                }
                Call(visual, "OnDisable");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    [Test]
    public void LateTextMeshEventAppliesFontImmediatelyAndPreservesRoleMaterial()
    {
        using (var s = new State())
        {
            var root = new GameObject("Late runtime-style label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            Material preset = new Material(Palette.pixelFont.material);
            try
            {
                // The existing pixel font uses TMP's bitmap shader, which has no SDF outline.
                var faceColor = new Color(.2f, .4f, .8f, .7f);
                preset.SetColor("_FaceColor", faceColor); preset.SetFloat("_VertexOffsetX", .12f);
                var text = root.GetComponent<TMP_Text>(); text.font = Palette.pixelFont; text.fontSharedMaterial = preset;
                text.fontSize = 9; text.text = "Late 기체 123";
                TMPro_EventManager.ON_TEXT_CHANGED(text);
                var binding = root.GetComponent<CurseTextPresentation>();
                // EditMode does not run MonoBehaviour.Awake; Play Mode first-frame behavior is also captured.
                if (Get<TMP_Text>(binding, "text") == null) { Call(binding, "Awake"); Call(binding, "OnEnable"); }
                TMPro_EventManager.ON_TEXT_CHANGED(text);
                Assert.That(text.font, Is.EqualTo(Palette.ordinaryFont));
                Assert.That(Vector4.Distance(text.fontSharedMaterial.GetColor("_FaceColor"), faceColor), Is.LessThan(.00001f));
                Assert.That(text.fontSharedMaterial.GetFloat("_VertexOffsetX"), Is.EqualTo(.12f));
                s.progress.TryAcquirePersistentStoryTrait(Curse);
                Assert.That(text.font, Is.EqualTo(Palette.pixelFont)); Assert.That(text.fontSharedMaterial, Is.EqualTo(preset));
                Assert.That(text.fontSize, Is.EqualTo(9)); Call(binding, "OnDisable");
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(preset); }
        }
    }
    [Test]
    public void OrdinaryFontDoesNotTruncateAuthoredOneEmHudLabelsOrCounters()
    {
        using (var s = new State())
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Tutorial.unity");
            try
            {
                foreach (string name in new[] { "HPLabel", "CreditsCounter", "ScrapCounter", "StabilizedAlloyCounter" })
                {
                    var text = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true)).Single(t => t.name == name);
                    text.font = Palette.ordinaryFont; text.text = name == "HPLabel" ? "HP" : "123";
                    text.ForceMeshUpdate(true, true);
                    Assert.That(text.fontSize, Is.EqualTo(10)); Assert.That(text.isTextOverflowing, Is.False, name);
                    Assert.That(text.textInfo.characterInfo.Take(text.textInfo.characterCount).Count(c => c.isVisible), Is.EqualTo(text.text.Length), name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    [Test]
    public void FontsKeepExistingSourcesAndRoleLayoutMaterialAcrossBothDirections()
    {
        Assert.That(new SerializedObject(Palette.ordinaryFont).FindProperty("m_SourceFontFileGUID").stringValue, Is.EqualTo("1b9de8dafd479064ba4d7ef871458bf0"));
        Assert.That(new SerializedObject(Palette.pixelFont).FindProperty("m_SourceFontFileGUID").stringValue, Is.EqualTo("0b4a56f266e34a14298f281b40e8fd2b"));
        using (var s = new State())
        {
            var root = new GameObject("Late label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            try
            {
                var text = root.GetComponent<TMP_Text>(); text.font = Palette.pixelFont; text.fontSize = 12;
                text.text = "기체 회복 저주 보급 / Salvage 0123456789 !?:.,+-()%"; text.rectTransform.sizeDelta = new Vector2(420, 80);
                text.alignment = TextAlignmentOptions.Center; var rect = text.rectTransform.rect;
                var binding = root.AddComponent<CurseTextPresentation>(); Call(binding, "Awake"); Call(binding, "OnEnable");
                Assert.That(text.font, Is.EqualTo(Palette.ordinaryFont)); text.ForceMeshUpdate();
                s.progress.TryAcquirePersistentStoryTrait(Curse); Assert.That(text.font, Is.EqualTo(Palette.pixelFont));
                s.progress.ResetProgress(); Assert.That(text.font, Is.EqualTo(Palette.ordinaryFont));
                Assert.That(text.rectTransform.rect, Is.EqualTo(rect)); Assert.That(text.fontSize, Is.EqualTo(12));
                Assert.That(text.alignment, Is.EqualTo(TextAlignmentOptions.Center));
                foreach (char c in text.text.Where(c => !char.IsWhiteSpace(c))) Assert.That(text.font.HasCharacter(c), Is.True, "Missing ordinary glyph " + c);
                foreach (char c in "'·–—…→") Assert.That(text.font.HasCharacter(c, true, true), Is.True, "Existing-font fallback for " + c);
                Call(binding, "OnDisable");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
