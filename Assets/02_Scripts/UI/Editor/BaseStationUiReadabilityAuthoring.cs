using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Saved production UI and its existing isolated preview copy. No world authoring.
public static class BaseStationUiReadabilityAuthoring
{
    public static void Author()
    {
        ApprovedVisualIntegration.Guard();
        foreach (string path in new[] { "Assets/01_Scenes/Expedition.unity", BaseStationBlockout.ScenePath })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var styles = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TMP_Text>(true))
                    .ToDictionary(t => t, t => new SerializedObject(t).FindProperty("m_TextStyleHashCode").intValue);
                var scrollValues = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Scrollbar>(true))
                    .ToDictionary(b => b, b => b.value);
                var canvas = One<ExpeditionHUD>(scene).GetComponent<Canvas>();
                var rect = (RectTransform)canvas.transform; var size = rect.sizeDelta;
                var mode = canvas.renderMode; var scaler = canvas.GetComponent<CanvasScaler>();
                bool scaling = scaler.enabled;
                // Inactive shop children must resolve against the same reference canvas as active HUD children.
                scaler.enabled = false; canvas.renderMode = RenderMode.WorldSpace; rect.sizeDelta = new Vector2(480, 270);
                Canvas.ForceUpdateCanvases();
                LayoutHud(scene);
                LayoutShop(One<ShopTradeUI>(scene), One<ShopMaintenanceBayUI>(scene));
                canvas.renderMode = mode; rect.sizeDelta = size; scaler.enabled = scaling;
                foreach (var pair in styles)
                {
                    var data = new SerializedObject(pair.Key); data.FindProperty("m_TextStyleHashCode").intValue = pair.Value;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var pair in scrollValues)
                {
                    var data = new SerializedObject(pair.Key); data.FindProperty("m_Value").floatValue = pair.Value;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }

    static T One<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
    static T Ref<T>(Object owner, string field) where T : Object => (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    static void Bind(Object owner, string field, Object value)
    {
        var data = new SerializedObject(owner); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        var canvas = (RectTransform)rect.GetComponentInParent<Canvas>().rootCanvas.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.position = canvas.TransformPoint(new Vector3(x - 240, y - 135));
    }
    static void Text(TMP_Text text, float x, float y, float width, float height, float font, bool wrap = true)
    {
        Place(text.rectTransform, x, y, width, height);
        text.enableAutoSizing = false; text.fontSize = font; text.lineSpacing = 0;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow; text.margin = Vector4.zero;
    }
    static void LayoutHud(Scene scene)
    {
        var hud = One<ExpeditionHUD>(scene);
        var briefing = Ref<GameObject>(hud, "operationRoot").GetComponent<RectTransform>();
        Place(briefing, 240, 200, 220, 40);
        Text(Ref<TextMeshProUGUI>(hud, "operationTitleText"), 242, 211, 208, 14, 8, false);
        Text(Ref<TextMeshProUGUI>(hud, "operationDetailText"), 242, 192, 208, 22, 7);
        var warning = One<WarningMessageUI>(scene);
        var root = (RectTransform)warning.transform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, 0);
        root.anchoredPosition = new Vector2(0, 24); root.sizeDelta = new Vector2(280, 26);
        var message = Ref<TextMeshProUGUI>(warning, "messageText");
        message.enableAutoSizing = false; message.fontSize = 8; message.overflowMode = TextOverflowModes.Overflow;
        var prompt = new SerializedObject(One<InteractionPromptUI>(scene));
        prompt.FindProperty("compactPromptVerticalMargins").vector2Value = new Vector2(54, 104);
        prompt.ApplyModifiedPropertiesWithoutUndo();
    }

    static void LayoutShop(ShopTradeUI shop, ShopMaintenanceBayUI maintenance)
    {
        Detail(shop, "selectedItemLabelText", "itemNameText", "conditionText", "bodyText", "detailIconImage");
        Detail(maintenance, null, "selectedNameText", "selectedTypeText", "selectedDescriptionText", "selectedIconImage");
        foreach (var label in maintenance.GetComponentsInChildren<TMP_Text>(true).Where(t => t.name == "Choice_ItemText"))
        { label.text = label.text.TrimEnd('\r', '\n'); Text(label, 116, 202, 98, 12, 7, false); }

        var data = new SerializedObject(shop);
        Card(Ref<Button>(shop, "repairButton"), Ref<TMP_Text>(shop, "repairButtonNameText"), Ref<TMP_Text>(shop, "repairButtonPriceText"));
        foreach (string prefix in new[] { "reinforcement", "trait" })
        {
            var buttons = data.FindProperty(prefix + "Buttons");
            var names = data.FindProperty(prefix + "ButtonNameTexts");
            var prices = data.FindProperty(prefix + "ButtonPriceTexts");
            for (int i = 0; i < buttons.arraySize; i++)
                Card((Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue,
                    (TMP_Text)names.GetArrayElementAtIndex(i).objectReferenceValue,
                    (TMP_Text)prices.GetArrayElementAtIndex(i).objectReferenceValue);
        }
        Text(Ref<TMP_Text>(shop, "stateText"), 391, 222, 43, 16, 8, false);
        Ref<TMP_Text>(shop, "stateText").alignment = TextAlignmentOptions.Center;
        Text(Ref<TMP_Text>(shop, "currentActiveNameText"), 207, 47, 120, 18, 9);
        Text(Ref<TMP_Text>(shop, "currentActiveTypeText"), 207, 29, 120, 16, 7);
        FooterLabel(Ref<TMP_Text>(shop, "currentActiveNameText").transform.parent, "현재 액티브");
        Text(Ref<TMP_Text>(maintenance, "selectedPreviewNameText"), 179, 47, 62, 18, 8);
        Text(Ref<TMP_Text>(maintenance, "selectedPreviewTypeText"), 179, 29, 62, 16, 7);
        FooterLabel(Ref<TMP_Text>(maintenance, "selectedPreviewNameText").transform.parent, "선택 장비");
        Text(Ref<TMP_Text>(maintenance, "currentEquippedNameText"), 344, 191, 130, 18, 9);
        Text(Ref<TMP_Text>(maintenance, "currentEquippedTypeText"), 344, 175, 130, 14, 7);
    }
    static void FooterLabel(Transform parent, string value)
    {
        var label = parent.Find("Text (TMP) (2)").GetComponent<TMP_Text>();
        label.text = value; Text(label, 87, 37, 46, 20, 7); label.alignment = TextAlignmentOptions.Center;
    }
    static void Card(Button button, TMP_Text name, TMP_Text price)
    {
        var root = (RectTransform)button.transform;
        name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(.5f, .5f);
        name.rectTransform.pivot = new Vector2(.5f, .5f);
        name.rectTransform.anchoredPosition = new Vector2(0, -5); name.rectTransform.sizeDelta = new Vector2(root.rect.width - 8, 24);
        name.enableAutoSizing = false; name.fontSize = 8; name.lineSpacing = 0; name.margin = Vector4.zero;
        name.textWrappingMode = TextWrappingModes.Normal; name.overflowMode = TextOverflowModes.Overflow;
        name.alignment = TextAlignmentOptions.Center;
        price.rectTransform.anchoredPosition = new Vector2(6, -23); price.rectTransform.sizeDelta = new Vector2(54, 14);
        price.enableAutoSizing = false; price.fontSize = 8; price.textWrappingMode = TextWrappingModes.NoWrap; price.alignment = TextAlignmentOptions.Center;
        var currency = (RectTransform)root.Find("Icon"); currency.anchoredPosition = new Vector2(-27, -23); currency.sizeDelta = new Vector2(8, 8);
        var icon = (RectTransform)root.Find("uis (20)"); icon.anchoredPosition = new Vector2(0, 19); icon.sizeDelta = new Vector2(24, 24);
    }
    static void Detail(Object owner, string caption, string name, string type, string body, string icon)
    {
        if (caption != null) Text(Ref<TMP_Text>(owner, caption), 116, 202, 98, 12, 7, false);
        Place(Ref<Image>(owner, icon).rectTransform, 116, 184, 22, 22);
        Text(Ref<TMP_Text>(owner, name), 116, 161, 98, 22, 8);
        Text(Ref<TMP_Text>(owner, type), 116, 141, 98, 16, 7);
        var description = Ref<TextMeshProUGUI>(owner, body);
        var existing = Ref<ScrollRect>(owner, "detailScrollRect");
        var parent = existing != null ? existing.transform.parent : description.transform.parent;
        // Retain the existing TMP object/binding; only add its bounded scroll viewport.
        var scrollRoot = Child(parent, "DetailScroll"); Place(scrollRoot, 116, 108, 98, 48);
        var scroll = Add<ScrollRect>(scrollRoot); scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.inertia = false; scroll.scrollSensitivity = 18;
        var viewport = Child(scrollRoot, "Viewport"); Stretch(viewport); Add<RectMask2D>(viewport);
        var hit = Add<Image>(viewport); hit.color = Color.clear; hit.raycastTarget = true;
        description.transform.SetParent(viewport, false);
        var rect = description.rectTransform;
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(-6, 48);
        description.fontSize = 8; description.enableAutoSizing = false; description.lineSpacing = 3;
        description.alignment = TextAlignmentOptions.TopLeft; description.textWrappingMode = TextWrappingModes.Normal;
        description.overflowMode = TextOverflowModes.Overflow; description.margin = Vector4.zero;
        var fitter = Add<ContentSizeFitter>(rect); fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = rect; scroll.viewport = viewport;
        var barRect = Child(scrollRoot, "Scrollbar"); barRect.anchorMin = new Vector2(1, 0); barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(1, .5f); barRect.anchoredPosition = Vector2.zero; barRect.sizeDelta = new Vector2(4, 0);
        var track = Add<Image>(barRect); track.color = new Color(.12f, .22f, .27f);
        var bar = Add<Scrollbar>(barRect); bar.direction = Scrollbar.Direction.BottomToTop;
        var handle = Child(barRect, "Handle"); Stretch(handle);
        var thumb = Add<Image>(handle); thumb.color = new Color(.45f, .77f, .85f);
        bar.handleRect = handle; bar.targetGraphic = thumb;
        scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        Bind(owner, "detailScrollRect", scroll);
    }
    static RectTransform Child(Transform parent, string name)
    {
        var child = parent.Find(name) as RectTransform;
        if (child != null) return child;
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform;
    }
    static T Add<T>(Component owner) where T : Component => owner.GetComponent<T>() ?? owner.gameObject.AddComponent<T>();
    static void Stretch(RectTransform rect)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
}
