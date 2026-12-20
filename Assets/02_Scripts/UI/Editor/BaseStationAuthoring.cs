using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Explicit saved authoring, guarded against dirty scenes/prefab stages.
public static class BaseStationAuthoring
{
    const string Root = "Assets/Art/ApprovedIntegration/BaseStation/";
    const string Pack = "ArtTools/Aseprite/Output/42_BaseStationStates/Exports/";
    const string ShopPath = "Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab";
    static Sprite Import(string source, string name, float ppu = 32)
    {
        string path = Root + name + ".png";
        Directory.CreateDirectory(Root);
        byte[] bytes = File.ReadAllBytes(source);
        if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(bytes))
            throw new InvalidOperationException("Refusing different existing artwork: " + path);
        if (!File.Exists(path)) File.WriteAllBytes(path, bytes);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu; importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 128;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = Vector2.one * .5f; settings.spriteExtrude = 0; settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static Sprite Art(string name, float ppu = 32) => Import(Pack + name + ".png", name, ppu);
    static T Ref<T>(Object owner, string name) where T : Object => (T)new SerializedObject(owner).FindProperty(name).objectReferenceValue;
    static void Set(Object owner, string name, Object value)
    {
        var so = new SerializedObject(owner); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Array(Object owner, string name, Object[] values, bool append = false)
    {
        var so = new SerializedObject(owner); var p = so.FindProperty(name);
        if (append) values = Enumerable.Range(0, p.arraySize).Select(i => p.GetArrayElementAtIndex(i).objectReferenceValue).Concat(values).Distinct().ToArray();
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static SpriteRenderer Child(Transform parent, string name, Sprite sprite, Vector3 position, float scale, int order)
    {
        Transform child = parent.Find(name);
        bool keepPromotedTransform = child != null && parent.root.Find("BlockoutGeometry") != null;
        if (child == null) { child = new GameObject(name).transform; child.SetParent(parent, false); }
        if (!keepPromotedTransform)
        { child.localPosition = position; child.localRotation = Quaternion.identity; child.localScale = Vector3.one * scale; }
        var renderer = child.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite; renderer.sortingOrder = order;
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        return renderer;
    }
    static void Prefab(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    [MenuItem("VOID SCRAPPER/Author Approved Base and Station States")]
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        var available = Art("portal_route_available"); var unavailable = Art("portal_route_unavailable");
        Prefab(ShopPath, root =>
        {
            var shop = root.GetComponent<ShopStructure>();
            var hull = root.transform.Find("Visual").GetComponent<SpriteRenderer>();
            // Keep the floor paint above the station deck but below order-zero pickups.
            hull.sortingOrder = -2;
            var presentation = root.GetComponent<ShopStatePresentation>();
            if (presentation == null) presentation = root.AddComponent<ShopStatePresentation>();
            Set(presentation, "owner", shop); Set(presentation, "hull", hull); Set(presentation, "neutral", hull.sprite);
            float ppu = hull.sprite.pixelsPerUnit;
            Set(presentation, "warning", Import("ArtTools/Aseprite/Output/12_SalvageTradingStation/salvage_trading_station_shield_active.png", "station_warning", ppu));
            Set(presentation, "hostileIntact", Art("station_hostile_shield_intact", ppu));
            Set(presentation, "shieldBroken", Import("ArtTools/Aseprite/Output/12_SalvageTradingStation/salvage_trading_station_hostile_shield_broken.png", "station_shield_broken", ppu));
            var marking = Child(root.transform, "FrontServiceArea", Art("station_front_service_floor"),
                root.transform.InverseTransformPoint(shop.PortalArrivalPoint.position), 1f / .7f, -1);
            marking.gameObject.layer = LayerMask.NameToLayer("Interactable");
            var area = marking.GetComponent<BoxCollider2D>();
            if (area == null) area = marking.gameObject.AddComponent<BoxCollider2D>();
            area.size = new Vector2(3, 2); area.isTrigger = true;
            // Queried by PlayerInteractor, never a physical/projectile hit surface.
            area.excludeLayers = ~0; area.callbackLayers = 0;
            Set(shop, "serviceArea", area); Set(presentation, "serviceMarking", marking);
        });
        Prefab(EnemyRosterAuthoring.BaseA, root =>
        {
            var owner = root.GetComponent<FieldBaseController>();
            var rescuePolicy = new SerializedObject(owner);
            rescuePolicy.FindProperty("lockPlayerDuringNpcPortalCutscene").boolValue = false;
            rescuePolicy.ApplyModifiedPropertiesWithoutUndo();
            var node = root.GetComponentInChildren<FieldBaseSecurityNode>(true);
            var energized = Child(node.transform, "PowerEnergized", Art("base_power_energized_overlay"), Vector3.zero, .32f, 2);
            var offline = Child(node.transform, "PowerOffline", Art("base_power_offline_overlay"), Vector3.zero, .32f, 2);
            Array(node, "activeVisuals", new Object[] { energized.gameObject, node.transform.Find("VisualRoot").gameObject }, true);
            Array(node, "disabledVisuals", new Object[] { offline.gameObject }, true); offline.gameObject.SetActive(false);
            var prison = Ref<HarvestObjectHealth>(owner, "npcPrisonMachine");
            if (prison.GetComponent<FieldBasePrisonStatus>() == null) prison.gameObject.AddComponent<FieldBasePrisonStatus>();
            var protectedView = Child(prison.transform, "ProtectionOnline", Art("base_prison_protected_overlay"), Vector3.zero, .32f, 2);
            var vulnerable = Child(prison.transform, "ProtectionOffline", Art("base_prison_vulnerable_overlay"), Vector3.zero, .32f, 2);
            Array(owner, "npcProtectionOnlineVisuals", new Object[] { protectedView.gameObject }, true);
            Array(owner, "npcProtectionOfflineVisuals", new Object[] { vulnerable.gameObject }, true); vulnerable.gameObject.SetActive(false);
            var badge = Child(prison.transform, "RescueRouteStatus", available, new Vector3(.78125f, .364583f), .20833333f, 3);
            Set(owner, "preRescueRouteBadge", badge); Set(owner, "routeAvailableSprite", available); Set(owner, "routeUnavailableSprite", unavailable);
            var chests = root.GetComponentsInChildren<FieldBaseResourceChest>(true);
            var renderers = chests.Select(c => c.GetComponentInChildren<SpriteRenderer>(true)).ToArray();
            Array(owner, "storageStateRenderers", renderers);
            Set(owner, "storageSealedSprite", renderers[0].sprite);
            Set(owner, "storageUnsealedSprite", Import("ArtTools/Aseprite/Output/13_RaiderBase/raider_storage_active.png", "storage_unsealed", renderers[0].sprite.pixelsPerUnit));
        });
        Prefab("Assets/03_Prefabs/Enemy/PF_FieldBasePortal.prefab", root =>
        {
            var portal = root.GetComponent<FieldBaseTransferPortal>();
            var badge = Child(root.transform, "RouteStatus", available, new Vector3(.875f, .5625f), .5f, 3);
            Set(portal, "routeBadge", badge); Set(portal, "availableBadge", available); Set(portal, "unavailableBadge", unavailable);
        });
        if (!LocalizationContentImporter.Import(LocalizationContentImporter.DefaultSourceAssetPath, LocalizationContentImporter.DefaultCatalogAssetPath, true))
            throw new InvalidOperationException("Localization import failed");
        AssetDatabase.SaveAssets();
        Debug.Log("BASE_STATION_AUTHORING PASS: saved A inheritance, station, portal, additive art, localization.");
    }
}
