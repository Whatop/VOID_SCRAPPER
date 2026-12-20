using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BaseStationUiReadabilityTests
{
    Scene scene;
    T One<T>() where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
    static T Ref<T>(Object owner, string field) where T : Object => (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    static Rect Bounds(RectTransform rect)
    {
        var root = rect.GetComponentInParent<Canvas>().rootCanvas.transform;
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var a = root.InverseTransformPoint(corners[0]); var b = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
    [TearDown] public void Close() { if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true); }

    [TestCase("Assets/01_Scenes/Expedition.unity")]
    [TestCase("Assets/Development/BaseStationBlockout/Expedition.unity")]
    public void ShopLabelsStayInsideAuthoredPanels(string path)
    {
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var shop = One<ShopTradeUI>();
        var name = Ref<TMP_Text>(shop, "itemNameText");
        var panel = Bounds((RectTransform)name.transform.parent.Find("Bg"));
        foreach (string field in new[] { "selectedItemLabelText", "itemNameText", "conditionText" })
        {
            var bounds = Bounds(Ref<TMP_Text>(shop, field).rectTransform);
            Assert.That(panel.Contains(bounds.min) && panel.Contains(bounds.max), Is.True, field + " must remain inside the authored detail panel");
        }
        var title = Bounds(name.rectTransform);
        var type = Bounds(Ref<TMP_Text>(shop, "conditionText").rectTransform);
        var viewport = Bounds(Ref<ScrollRect>(shop, "detailScrollRect").viewport);
        Assert.That(title.yMin, Is.GreaterThan(type.yMax));
        Assert.That(type.yMin, Is.GreaterThan(viewport.yMax));
        var current = Bounds(Ref<TMP_Text>(shop, "currentActiveNameText").rectTransform);
        var buy = Bounds((RectTransform)Ref<Button>(shop, "buyButton").transform);
        Assert.That(current.xMax, Is.LessThan(buy.xMin));
        Assert.That(current.yMin, Is.GreaterThanOrEqualTo(Bounds(Ref<TMP_Text>(shop, "currentActiveTypeText").rectTransform).yMax));
        var maintenance = One<ShopMaintenanceBayUI>();
        var icon = Bounds(Ref<Image>(maintenance, "currentEquippedIconImage").rectTransform);
        Assert.That(Bounds(Ref<TMP_Text>(maintenance, "currentEquippedNameText").rectTransform).xMin, Is.GreaterThan(icon.xMax));
        Assert.That(Bounds(Ref<TMP_Text>(maintenance, "currentEquippedTypeText").rectTransform).xMin, Is.GreaterThan(icon.xMax));
    }

    [TestCase("Assets/01_Scenes/Expedition.unity")]
    [TestCase("Assets/Development/BaseStationBlockout/Expedition.unity")]
    public void BriefingTravelStaysBetweenPersistentHudAndPromptBand(string path)
    {
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var hud = One<ExpeditionHUD>(); var op = One<ExpeditionOperationController>();
        // Evaluate saved anchors in the native reference canvas, independent of the Test Runner window.
        foreach (var root in scene.GetRootGameObjects())
        foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas))
        {
            var scaler = canvas.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(480, 270);
        }
        Canvas.ForceUpdateCanvases();
        var brief = Bounds(Ref<GameObject>(hud, "operationRoot").GetComponent<RectTransform>());
        var summary = Bounds(Ref<TextMeshProUGUI>(op, "runOperationLabel").rectTransform);
        float travel = new SerializedObject(hud).FindProperty("operationBriefingSlideDistance").floatValue;
        Assert.That(brief.yMax + travel, Is.LessThan(summary.yMin));
        var prompt = new SerializedObject(One<InteractionPromptUI>());
        var margins = prompt.FindProperty("compactPromptVerticalMargins").vector2Value;
        Assert.That(135 - margins.y, Is.LessThan(brief.yMin - travel));
        var warning = Bounds((RectTransform)One<WarningMessageUI>().transform);
        Assert.That(-135 + margins.x, Is.GreaterThan(warning.yMax));
        Assert.That(warning.yMin - 12, Is.GreaterThanOrEqualTo(-135), "acquisition offset remains on screen");
    }

    static void Fits(TMP_Text label, string value)
    {
        label.text = value;
        var preferred = label.GetPreferredValues(value, label.rectTransform.rect.width, float.PositiveInfinity);
        Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(7), label.name);
        Assert.That(preferred.y, Is.LessThanOrEqualTo(label.rectTransform.rect.height + .1f), label.name + " height: " + value);
        Assert.That(preferred.x, Is.LessThanOrEqualTo(label.rectTransform.rect.width + .1f), label.name + " width: " + value);
    }
    [TestCase("Assets/01_Scenes/Expedition.unity")]
    [TestCase("Assets/Development/BaseStationBlockout/Expedition.unity")]
    public void RealEquipmentNamesTypesAndShopStatesFitSavedFields(string path)
    {
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var shop = One<ShopTradeUI>(); var maintenance = One<ShopMaintenanceBayUI>();
        var names = new SerializedObject(shop).FindProperty("reinforcementButtonNameTexts");
        foreach (var guid in AssetDatabase.FindAssets("t:ReinforcementDefinition"))
        {
            var definition = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            Fits(Ref<TMP_Text>(shop, "itemNameText"), definition.DisplayName);
            Fits((TMP_Text)names.GetArrayElementAtIndex(0).objectReferenceValue, definition.DisplayName);
            Fits(Ref<TMP_Text>(shop, "currentActiveNameText"), definition.DisplayName);
            Fits(Ref<TMP_Text>(shop, "currentActiveTypeText"), "장착 중 · " + definition.GetUseTypeText());
            Fits(Ref<TMP_Text>(maintenance, "selectedPreviewNameText"), definition.DisplayName);
            Fits(Ref<TMP_Text>(maintenance, "selectedPreviewTypeText"), definition.GetUseTypeText());
            Fits(Ref<TMP_Text>(maintenance, "selectedTypeText"), definition.GetUseTypeText() + " / " + definition.GetAvailabilityText());
        }
        foreach (var guid in AssetDatabase.FindAssets("t:TraitDefinition"))
        {
            var definition = AssetDatabase.LoadAssetAtPath<TraitDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            Fits(Ref<TMP_Text>(shop, "itemNameText"), definition.DisplayName);
            Fits((TMP_Text)names.GetArrayElementAtIndex(0).objectReferenceValue, definition.DisplayName);
            var data = new SerializedObject(definition);
            var catalog = (LocalizationCatalog)data.FindProperty("localizationCatalog").objectReferenceValue;
            if (catalog != null)
            foreach (string language in LocalizationLanguageCodes.All)
                if (catalog.TryGetText(data.FindProperty("displayNameKey").stringValue, language, out string title, out _) && !string.IsNullOrEmpty(title))
                {
                    Fits(Ref<TMP_Text>(shop, "itemNameText"), title);
                    Fits((TMP_Text)names.GetArrayElementAtIndex(0).objectReferenceValue, title);
                }
        }
        Fits(Ref<TMP_Text>(shop, "selectedItemLabelText"), "선택된 아이템");
        foreach (var state in new[] { "중립 상태", "경고 상태", "적대 상태" }) Fits(Ref<TMP_Text>(shop, "stateText"), state);
        foreach (var price in new[] { "135C 부족", "판매 완료", "판매 종료" }) Fits(Ref<TMP_Text>(shop, "repairButtonPriceText"), price);
    }

    [Test]
    public void DescriptionScrollKeepsFullTextAndSelectionResetsToTop()
    {
        scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity", OpenSceneMode.Additive);
        var shop = One<ShopTradeUI>(); var maintenance = One<ShopMaintenanceBayUI>();
        foreach (var owner in new Component[] { shop, maintenance })
        {
            var scroll = Ref<ScrollRect>(owner, "detailScrollRect");
            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.content.GetComponent<ContentSizeFitter>().verticalFit, Is.EqualTo(ContentSizeFitter.FitMode.PreferredSize));
            Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(scroll.verticalScrollbar, Is.Not.Null);
            Assert.That(scroll.content.GetComponent<TMP_Text>().fontSize, Is.EqualTo(8));
            Assert.That(scroll.content, Is.EqualTo(Ref<TMP_Text>(owner, owner == shop ? "bodyText" : "selectedDescriptionText").rectTransform));
        }
        var body = Ref<TMP_Text>(shop, "bodyText"); var detail = Ref<ScrollRect>(shop, "detailScrollRect");
        body.text = string.Join("\n", Enumerable.Repeat("효과 · 4초 이동속도 +40%", 20));
        LayoutRebuilder.ForceRebuildLayoutImmediate(detail.content);
        detail.verticalNormalizedPosition = 0;
        typeof(ShopTradeUI).GetMethod("ResetDetailScroll", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(shop, null);
        Assert.That(detail.verticalNormalizedPosition, Is.EqualTo(1).Within(.01));
        Assert.That(body.text, Does.EndWith("4초 이동속도 +40%"));
    }
}
