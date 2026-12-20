using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class EquipmentNpcIntegrationTests
{
    internal static readonly string[] NpcNames = { "FieldNPC_Base", "NPC_Converter", "NPC_BlackMarket", "NPC_RescueContact" };
    internal static GameObject Npc(int i) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/NPC/" + NpcNames[i] + ".prefab");
    internal static SpriteRenderer Body(GameObject root) => root.GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == "NPCSprite");
    static object Get(object o, string field) => EnemyRosterRenderProbe.Get<object>(o, field);
    static void Set(object o, string field, object value) => EnemyRosterRenderProbe.Set(o, field, value);
    static object Call(object o, string method, params object[] values) => EnemyRosterRenderProbe.Call(o, method, values);

    public static IEnumerable<TestCaseData> EquipmentCases() => EquipmentNpcArtAuthoring.ReadEntries().Select(e => new TestCaseData(e.id).SetName("FinalIcon_" + e.id));
    [TestCaseSource(nameof(EquipmentCases))] public void FinalIconMatchesStableIdentityAndImportContract(string id)
    {
        var e = EquipmentNpcArtAuthoring.ReadEntries().Single(row => row.id == id);
        var definition = AssetDatabase.LoadMainAssetAtPath(e.definition);
        Assert.That(AssetDatabase.AssetPathToGUID(e.definition), Is.EqualTo(e.definitionGUID));
        Assert.That(definition is TraitDefinition t ? t.TraitId : ((ReinforcementDefinition)definition).EquipmentId, Is.EqualTo(id));
        var icon = (Sprite)new SerializedObject(definition).FindProperty("icon").objectReferenceValue;
        Assert.That(AssetDatabase.GetAssetPath(icon), Is.EqualTo(e.proposedImport));
        Assert.That(File.ReadAllBytes(e.proposedImport), Is.EqualTo(File.ReadAllBytes(e.export)));
        var importer = (TextureImporter)AssetImporter.GetAtPath(e.proposedImport);
        Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(e.expectedImport.pixelsPerUnit));
        Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
        Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
        Assert.That(importer.spriteBorder, Is.EqualTo(Vector4.zero));
        Assert.That(importer.spritePivot, Is.EqualTo(new Vector2(.5f, .5f)));
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
        Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(importer.mipmapEnabled, Is.False); Assert.That(importer.sRGBTexture && importer.alphaIsTransparency, Is.True);
        Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
        Assert.That(importer.maxTextureSize, Is.EqualTo(e.expectedImport.maxTextureSize));
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) Assert.That(importer.GetPlatformTextureSettings(platform).overridden, Is.False);
        Assert.That(icon.rect.size, Is.EqualTo(new Vector2(64, 64)));
    }

    [Test] public void RelevantAuthoringRepeatsWithoutRestoringOldIconsOrChangingDefinitionData()
    {
        var paths = EquipmentNpcArtAuthoring.ReadEntries().Select(e => e.definition).Concat(NpcNames.Select(n => "Assets/03_Prefabs/NPC/" + n + ".prefab")).ToArray();
        var before = paths.ToDictionary(p => p, File.ReadAllText);
        RemainingUiEquipmentAuthoring.ImportEquipment();
        ApprovedVisualIntegration.AuthorBossTraitIcons();
        StructuralFrameAuthoring.AuthorModules();
        EquipmentNpcArtAuthoring.AuthorNpcBodies();
        AssetDatabase.SaveAssets();
        foreach (var p in paths) Assert.That(File.ReadAllText(p), Is.EqualTo(before[p]), p);
    }

    [Test] public void MissingRoleUsesNeutralFallbackAndKeepsTheServiceSequence()
    {
        var root = new GameObject("Missing-role regression");
        try
        {
            var map = root.AddComponent<ExpeditionMapGenerator>();
            Set(map, "generatedRoot", root.transform); Set(map, "fieldNpcPrefabs", new[] { Npc(0), null });
            Set(map, "fallbackNpcServiceOrder", new[] { FieldNpcServiceType.BlackMarket });
            Assert.That(Call(map, "PickFieldNpcPrefab", FieldNpcServiceType.BlackMarket), Is.Null);
            var fallback = (GameObject)Call(map, "CreateFallbackFieldNpc", Vector2.zero, 0);
            Assert.That(fallback, Is.Not.Null); Call(map, "ConfigureFieldNpc", fallback, 0);
            Assert.That(fallback.GetComponent<FieldNpcObjective>().ServiceType, Is.EqualTo(FieldNpcServiceType.BlackMarket));
            Assert.That(fallback.GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("Runtime_FieldNPC_Fallback_Sprite"));
            Set(map, "fallbackNpcServiceOrder", null);
            Assert.That(Call(map, "ResolveFieldNpcService", 0), Is.EqualTo(FieldNpcServiceType.Technician));
            Assert.That(Call(map, "ResolveFieldNpcService", 1), Is.EqualTo(FieldNpcServiceType.RescueContact));
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
    public void RoleCraftReconfigurationKeepsItsBodyAnchorsAndCollider(int role)
    {
        var root = Object.Instantiate(Npc(role));
        try
        {
            var npc = root.GetComponent<FieldNpcObjective>(); var body = Body(root);
            Assert.That(AssetDatabase.GetAssetPath(body.sprite), Is.EqualTo("Assets/Art/ApprovedIntegration/PlayerWorldArt/NPC_" + ((FieldNpcServiceType)role) + ".png"));
            Assert.That(body.sprite.pixelsPerUnit, Is.EqualTo(32)); Assert.That(body.sortingOrder, Is.EqualTo(2));
            var transforms = root.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => (t.localPosition, t.localRotation, t.localScale));
            var collider = root.GetComponent<CircleCollider2D>(); Assert.That(collider.radius, Is.EqualTo(.5f));
            foreach (bool rescue in new[] { true, false, true })
            {
                root.SetActive(false); root.SetActive(true);
                npc.Configure((FieldNpcServiceType)role, rescue, null, null, null, null, null);
                Assert.That(npc.ServiceType, Is.EqualTo((FieldNpcServiceType)role));
                Assert.That(npc.State, Is.EqualTo(rescue ? FieldNpcState.WaitingForRescue : FieldNpcState.Available));
                foreach (var t in transforms) Assert.That((t.Key.localPosition, t.Key.localRotation, t.Key.localScale), Is.EqualTo(t.Value));
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test] public void ReinforcementReuseDoesNotNormalizeVisualOrPhysicsScale()
    {
        var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/ReinforcementPickup.prefab"));
        try
        {
            var pickup = root.GetComponent<ReinforcementPickup>(); var icon = (SpriteRenderer)Get(pickup, "iconRenderer");
            var scale = icon.transform.localScale; var rootScale = root.transform.localScale;
            foreach (var e in EquipmentNpcArtAuthoring.ReadEntries().Where(e => e.catalog != "TraitCatalog_Main"))
            {
                root.SetActive(false); root.SetActive(true);
                var definition = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(e.definition);
                pickup.Initialize(definition, -1); pickup.Initialize(definition, -1);
                Assert.That(icon.sprite, Is.SameAs(definition.Icon));
                Assert.That(icon.transform.localScale, Is.EqualTo(scale)); Assert.That(root.transform.localScale, Is.EqualTo(rootScale));
                Assert.That(icon.sprite.bounds.size.x * icon.transform.localScale.x, Is.EqualTo(.64f).Within(.0001f), e.id);
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase("rf_repair_drone", false)] [TestCase("rf_guard_drone", true)] [TestCase("rf_mg_guidance_drone", false)]
    public void DroneRebindingPreservesScaleInterceptionAndDisableCleanup(string id, bool intercept)
    {
        var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Reinforcement/PF_PlayerSupportDrone.prefab"));
        var player = new GameObject("Drone owner fixture");
        try
        {
            var e = EquipmentNpcArtAuthoring.ReadEntries().Single(row => row.id == id);
            var definition = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(e.definition);
            var drone = root.GetComponent<PlayerSupportDroneController>();
            Call(drone, "Awake"); Call(drone, "OnEnable"); drone.Configure(player, definition, intercept);
            var renderer = root.GetComponent<SpriteRenderer>();
            Assert.That(renderer.sprite, Is.SameAs(definition.Icon)); Assert.That(root.transform.localScale.x, Is.EqualTo(.42f).Within(.0001f));
            Assert.That(renderer.bounds.size.x, Is.EqualTo(.2688f).Within(.0001f));
            var shield = root.GetComponentInChildren<PlayerProjectileInterceptor2D>();
            Assert.That(shield.InterceptionEnabled, Is.EqualTo(intercept));
            Call(drone, "OnDisable"); Assert.That(shield.InterceptionEnabled, Is.False); Assert.That(renderer.sprite, Is.Null);
            Call(drone, "OnEnable"); drone.Configure(player, definition, intercept);
            Assert.That(renderer.sprite, Is.SameAs(definition.Icon)); Assert.That(shield.InterceptionEnabled, Is.EqualTo(intercept));
        }
        finally { Object.DestroyImmediate(root); Object.DestroyImmediate(player); }
    }

    [Test] public void GeneratedBatchDisplaysTheConfiguredServiceInSequence()
    {
        var scene = AuthoredRuntimeFixture.Open("Expedition");
        var random = UnityEngine.Random.state;
        GameObject generated = new GameObject("NPC generation regression");
        try
        {
            var map = AuthoredRuntimeFixture.Single<ExpeditionMapGenerator>(scene);
            Set(map, "generatedRoot", generated.transform);
            Set(map, "<CameraSafeBounds>k__BackingField", new Bounds(Vector3.zero, new Vector3(500, 500, 1)));
            Set(map, "fallbackNpcServiceOrder", new[] { FieldNpcServiceType.Technician, FieldNpcServiceType.Converter, FieldNpcServiceType.BlackMarket, FieldNpcServiceType.RescueContact });
            UnityEngine.Random.InitState(74211);
            Call(map, "PlaceFieldNpcBatch", 8);
            var npcs = generated.GetComponentsInChildren<FieldNpcObjective>();
            Assert.That(npcs.Length, Is.EqualTo(8));
            for (int i = 0; i < npcs.Length; i++)
            {
                Assert.That(npcs[i].ServiceType, Is.EqualTo((FieldNpcServiceType)(i % 4)));
                Assert.That(Body(npcs[i].gameObject).sprite, Is.SameAs(Body(Npc(i % 4)).sprite), npcs[i].name + " service=" + npcs[i].ServiceType);
            }
        }
        finally { Object.DestroyImmediate(generated); UnityEngine.Random.state = random; AuthoredRuntimeFixture.Close(scene); }
    }
}
