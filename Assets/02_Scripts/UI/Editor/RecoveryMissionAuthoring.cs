using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class RecoveryMissionAuthoring
{
    public const string DefinitionPath = "Assets/02_Scripts/Config/RecoveryMission_Phase1.asset";
    static T Ref<T>(Object o, string field) where T : Object =>
        (T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static void Bind(Object o, string field, Object value)
    {
        var data = new SerializedObject(o); data.FindProperty(field).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o);
    }
    static T Find<T>(UnityEngine.SceneManagement.Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
    static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, Vector2 anchor,
        Vector2 position, Vector2 size)
    {
        var child = parent.Find(name);
        var label = child != null ? child.GetComponent<TextMeshProUGUI>() :
            new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        label.font = font; label.fontSize = 8; label.enableAutoSizing = false;
        label.color = new Color(.75f, .91f, .85f); label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal; label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false; label.text = ""; label.gameObject.SetActive(false);
        return label;
    }
    [MenuItem("VOID SCRAPPER/Author Phase 1 Recovery Mission (Disabled)")]
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        var definition = AssetDatabase.LoadAssetAtPath<RecoveryMissionDefinition>(DefinitionPath);
        if (definition == null)
        {
            definition = ScriptableObject.CreateInstance<RecoveryMissionDefinition>();
            AssetDatabase.CreateAsset(definition, DefinitionPath);
        }
        if (definition.MissionEnabled) throw new InvalidOperationException("Production reward / eligibility approval is still required.");
        if (!LocalizationContentImporter.Import(LocalizationContentImporter.DefaultSourceAssetPath,
            LocalizationContentImporter.DefaultCatalogAssetPath, true)) throw new Exception("Localization import failed.");
        var boot = EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        definition = AssetDatabase.LoadAssetAtPath<RecoveryMissionDefinition>(DefinitionPath);
        if (definition == null) throw new Exception("Recovery mission asset unavailable after scene load.");
        Bind(Find<RunManager>(boot), "recoveryMissionDefinition", definition);
        var result = Find<RunResultPanelUI>(boot);
        var record = Ref<TextMeshProUGUI>(result, "detailText");
        Bind(result, "recoveryMissionResultText", Label(record.transform.parent, "RecoveryMissionResult", record.font,
            new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(180, 36)));
        EditorSceneManager.MarkSceneDirty(boot); EditorSceneManager.SaveScene(boot);
        var expedition = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity");
        var hud = Find<ExpeditionHUD>(expedition);
        var font = hud.GetComponentInChildren<TextMeshProUGUI>(true).font;
        Bind(hud, "recoveryMissionText", Label(hud.transform, "RecoveryMissionSummary", font,
            new Vector2(.5f, 1), new Vector2(0, -52), new Vector2(264, 28)));
        var gauge = Find<EmergencyReturnGaugeUI>(expedition);
        var root = Ref<GameObject>(gauge, "root");
        // The gauge used to have no child TMP. Keep its fallback lookup from adopting
        // the newly authored estimate as a percentage label.
        Bind(Ref<GaugeBarUI>(gauge, "gauge"), "valueText", Ref<TextMeshProUGUI>(gauge, "messageText"));
        Bind(gauge, "recoveryPreviewText", Label(root.transform, "RecoveryMissionEstimate", font,
            new Vector2(.5f, 0), new Vector2(0, -54), new Vector2(270, 36)));
        var report = new System.Collections.Generic.List<string>();
        foreach (var text in expedition.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TextMeshProUGUI>(true)))
            if (text.name.Contains("Operation") || text.name.Contains("Recovery") || text.transform.IsChildOf(root.transform))
                report.Add(text.name + " rect=" + text.rectTransform.rect + " pos=" + text.rectTransform.anchoredPosition + " parent=" + text.transform.parent.name);
        File.WriteAllLines("Logs/RecoveryMissionPhase1QA/authored-layout.txt", report);
        EditorSceneManager.MarkSceneDirty(expedition); EditorSceneManager.SaveScene(expedition);
        AssetDatabase.SaveAssets();
        Debug.Log("RECOVERY MISSION: disabled production definition, Boot settlement and Expedition UI bindings saved.");
    }
}
