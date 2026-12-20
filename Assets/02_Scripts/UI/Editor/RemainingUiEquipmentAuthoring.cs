using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit saved-state integration of the approved full equipment handoff and reproduced UI defects.
public static class RemainingUiEquipmentAuthoring
{
    public static void Run()
    {
        ImportEquipment(); AuthorRewardUi(); AuthorSlotMarkers();
    }
    public static void AuthorSlotMarkers()
    {
        ApprovedVisualIntegration.Guard();
        const string source = "ArtTools/Aseprite/Output/33_EquipmentSlotUI/UI_EquipmentSlot_64_LockedMarker.png";
        const string path = "Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_LockedMarker.png";
        if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(source))) throw new InvalidOperationException("Different locked marker artwork.");
        if (!File.Exists(path)) File.Copy(source, path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 32; importer.spriteBorder = Vector4.zero;
        importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        const string prefabPath = "Assets/03_Prefabs/TestSlotButton.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var slot = root.GetComponent<BuildStatusSlotButtonUI>();
            var marker = Add<Image>(Child(root.transform, "EquipmentLockedMarker"));
            marker.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); marker.raycastTarget = false; marker.preserveAspect = true;
            Top(marker.rectTransform, 33, 3, 8, 8); marker.enabled = false; Bind(slot, "lockedMarkerImage", marker);
            var equipped = Ref<Image>(slot, "equippedMarkerImage"); Top(equipped.rectTransform, 33, 3, 8, 6);
            equipped.preserveAspect = true; equipped.raycastTarget = false;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets(); Debug.Log("REMAINING UI: reserved separate slot marker space.");
    }
    public static void ImportEquipment() => EquipmentNpcArtAuthoring.ImportEquipment();
    static T Ref<T>(UnityEngine.Object owner, string field) where T : UnityEngine.Object => (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    static void Bind(UnityEngine.Object owner, string field, UnityEngine.Object value)
    { var so = new SerializedObject(owner); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Top(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
    }
    static void Center(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.localScale = Vector3.one;
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
    }
    static void Stretch(RectTransform rect)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f); rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one; }
    static RectTransform Child(Transform parent, string name)
    {
        var found = parent.Find(name) as RectTransform; if (found != null) return found;
        var child = new GameObject(name, typeof(RectTransform)); child.transform.SetParent(parent, false); return (RectTransform)child.transform;
    }
    static T Add<T>(Component component) where T : Component => component.GetComponent<T>() ?? component.gameObject.AddComponent<T>();
    static void Text(TMP_Text text, float size)
    { text.fontSize = size; text.enableAutoSizing = false; text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow; text.margin = Vector4.zero; text.raycastTarget = false; text.alignment = TextAlignmentOptions.TopLeft; }
    public static void AuthorRewardUi()
    {
        ApprovedVisualIntegration.Guard();
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity");
        var ui = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RunLevelTraitSelectionUI>(true)).Single();
        var panel = Ref<GameObject>(ui, "panelRoot").GetComponent<RectTransform>(); Center(panel, 0, 0, 448, 248);
        var title = Ref<TMP_Text>(ui, "titleText"); title.transform.SetParent(panel, false); Top(title.rectTransform, 16, 7, 416, 16); Text(title, 11);
        var body = Ref<TMP_Text>(ui, "bodyText"); body.transform.SetParent(panel, false); Top(body.rectTransform, 16, 25, 416, 18); Text(body, 8);
        var cards = panel.GetComponentsInChildren<RunTraitChoiceButtonUI>(true);
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i]; Center((RectTransform)card.transform, 0, 49 - i * 67, 416, 62);
            Top(Ref<Image>(card, "iconImage").rectTransform, 7, 6, 24, 24);
            var name = Ref<TMP_Text>(card, "titleText"); Top(name.rectTransform, 42, 4, 238, 14); Text(name, 9);
            var level = Ref<TMP_Text>(card, "levelText"); Top((RectTransform)level.transform.parent, 282, 4, 128, 14); Stretch(level.rectTransform); Text(level, 8);
            var category = Ref<TMP_Text>(card, "categoryText"); Top((RectTransform)category.transform.parent, 42, 20, 368, 10); Stretch(category.rectTransform); Text(category, 8);
            var scrollRoot = Child(card.transform, "DetailScroll"); Top(scrollRoot, 42, 32, 368, 26);
            var scroll = Add<ScrollRect>(scrollRoot); scroll.horizontal = false; scroll.vertical = true; scroll.inertia = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 18;
            var viewport = Child(scrollRoot, "Viewport"); Stretch(viewport); viewport.offsetMax = new Vector2(-6, 0);
            Add<RectMask2D>(viewport); var hit = Add<Image>(viewport); hit.color = Color.clear; hit.raycastTarget = true;
            var content = Child(viewport, "Content"); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(0, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = Add<VerticalLayoutGroup>(content); layout.spacing = 3; layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandHeight = false;
            var fitter = Add<ContentSizeFitter>(content); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Effects lead; complete descriptive context remains immediately below in the same bounded scroll.
            foreach (string field in new[] { "effectText", "descriptionText" })
            { var text = Ref<TMP_Text>(card, field); text.transform.SetParent(content, false); text.transform.SetAsLastSibling(); Text(text, 8); text.lineSpacing = 2; }
            var barRoot = Child(scrollRoot, "Scrollbar"); barRoot.anchorMin = new Vector2(1, 0); barRoot.anchorMax = Vector2.one; barRoot.pivot = new Vector2(1, .5f); barRoot.anchoredPosition = Vector2.zero; barRoot.sizeDelta = new Vector2(4, 0);
            Add<Image>(barRoot).color = new Color(.12f, .22f, .27f);
            var bar = Add<Scrollbar>(barRoot); bar.direction = Scrollbar.Direction.BottomToTop;
            var handle = Child(barRoot, "Handle"); Stretch(handle); var thumb = Add<Image>(handle); thumb.color = new Color(.45f, .77f, .85f);
            bar.handleRect = handle; bar.targetGraphic = thumb; scroll.content = content; scroll.viewport = viewport; scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            Bind(card, "detailScrollRect", scroll);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("REMAINING UI: saved reward rows and bounded descriptions.");
    }
    [Serializable] class CursorPack { public CursorEntry[] entries; }
    [Serializable] class CursorEntry { public int @enum; public string state, export, old_texture; public int[] hotspot_texture_top_left; }
    public static void ImportCursors()
    {
        ApprovedVisualIntegration.Guard();
        var pack = JsonUtility.FromJson<CursorPack>("{\"entries\":" + File.ReadAllText("ArtTools/Aseprite/Output/44_CursorEquipmentUI/cursor-delivery.json") + "}");
        if (pack.entries.Length != 8 || !pack.entries.Select(e => e.@enum).OrderBy(i => i).SequenceEqual(Enumerable.Range(0, 8)))
            throw new InvalidOperationException("Expected exactly the eight established cursor identities.");
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Settlement.unity");
        var manager = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MouseCursorManager>(true)).Single();
        var owner = new SerializedObject(manager); var presets = owner.FindProperty("cursorPresets");
        if (presets.arraySize != 8) throw new InvalidOperationException("Unexpected production cursor preset count.");
        const string folder = "Assets/Art/ApprovedIntegration/Cursors";
        foreach (var entry in pack.entries)
        {
            string path = folder + "/" + Path.GetFileName(entry.export);
            var preset = Enumerable.Range(0, presets.arraySize).Select(i => presets.GetArrayElementAtIndex(i))
                .Single(p => p.FindPropertyRelative("cursorType").intValue == entry.@enum);
            string current = AssetDatabase.GetAssetPath(preset.FindPropertyRelative("texture").objectReferenceValue);
            if (!File.Exists(entry.export) || (current != entry.old_texture && current != path))
                throw new InvalidOperationException("Cursor handoff does not match current binding: " + entry.state);
            if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(entry.export)))
                throw new InvalidOperationException("Different cursor artwork: " + path);
        }
        Directory.CreateDirectory(folder);
        foreach (var entry in pack.entries)
        {
            string path = folder + "/" + Path.GetFileName(entry.export);
            if (!File.Exists(path)) File.Copy(entry.export, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Cursor; importer.isReadable = true;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 64;
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" }) importer.ClearPlatformTextureSettings(platform);
            importer.SaveAndReimport();
            var preset = Enumerable.Range(0, presets.arraySize).Select(i => presets.GetArrayElementAtIndex(i))
                .Single(p => p.FindPropertyRelative("cursorType").intValue == entry.@enum);
            preset.FindPropertyRelative("texture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            preset.FindPropertyRelative("hotspot").vector2Value = new Vector2(entry.hotspot_texture_top_left[0], entry.hotspot_texture_top_left[1]);
            preset.FindPropertyRelative("animationFrames").ClearArray();
        }
        owner.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("REMAINING UI: integrated eight static existing-state cursors; preserved enum IDs, target bindings and Auto mode.");
    }
}
