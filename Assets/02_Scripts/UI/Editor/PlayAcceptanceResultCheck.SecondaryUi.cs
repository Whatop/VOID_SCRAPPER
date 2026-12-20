using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

public static partial class PlayAcceptanceResultCheck
{
    public static void AuthorSecondaryUi()
    {
        ApprovedVisualIntegration.Guard();
        var changes = new List<string>();
        var boot = EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        var result = boot.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RunResultPanelUI>(true)).Single();
        result.ImproveSecondaryReadabilityForEditor();
        EditorSceneManager.MarkSceneDirty(boot); EditorSceneManager.SaveScene(boot);
        foreach (string name in new[] { "Tutorial", "Expedition" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/" + name + ".unity");
            var hud = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExpeditionHUD>(true)).Single();
            void Apply(Component owner, string field, float fontSize, float minimumHeight)
            {
                var text = (TMP_Text)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
                if (text == null) return;
                changes.Add(name + " " + owner.GetType().Name + "." + field + " " + text.fontSize + " -> " + fontSize);
                text.fontSize = fontSize; text.enableAutoSizing = false; text.fontSizeMin = text.fontSizeMax = fontSize;
                if (text.rectTransform.rect.height < minimumHeight)
                    text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, minimumHeight);
                EditorUtility.SetDirty(text);
            }
            foreach (string field in new[] { "cargoLabelText", "cargoValueText", "armorBonusText", "mapHintText", "inventoryHintText" })
                Apply(hud, field, 8f, 10f);
            var mapHint = Get<TMP_Text>(hud, "mapHintText").rectTransform;
            var inventoryHint = Get<TMP_Text>(hud, "inventoryHintText").rectTransform;
            var inventoryIcon = (RectTransform)inventoryHint.parent.Find("InventoryHintIcon");
            float inventoryX = mapHint.anchoredPosition.x + 46f;
            changes.Add(name + " inventory hint/icon x=" + inventoryX + "; 46px center spacing clears both fonts");
            inventoryHint.anchoredPosition = new Vector2(inventoryX, inventoryHint.anchoredPosition.y);
            inventoryIcon.anchoredPosition = new Vector2(inventoryX, inventoryIcon.anchoredPosition.y);
            EditorUtility.SetDirty(inventoryHint); EditorUtility.SetDirty(inventoryIcon);
            var slot = (ReinforcementSlotUI)new SerializedObject(hud).FindProperty("reinforcementSlotUI").objectReferenceValue;
            if (slot != null)
            {
                // Existing slot artwork stays at its authored scale; only its labels compensate for that scale.
                float scale = Mathf.Abs(slot.transform.lossyScale.y / hud.transform.lossyScale.y);
                Apply(slot, "keyText", 8f / scale, 10f / scale);
                Apply(slot, "chargeText", 8f / scale, 10f / scale);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        File.WriteAllLines("Logs/ResidualUiQA/authoring.txt", changes);
    }
    static bool SecondaryUi => SessionState.GetString(Key + ".SecondaryDir", "").Length > 0;
    static InputSettings.UpdateMode secondaryPreviousInputMode;
    static void SuspendSecondaryUiInput()
    {
        secondaryPreviousInputMode = InputSystem.settings.updateMode;
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
    }
    static void RestoreSecondaryUiInput() => InputSystem.settings.updateMode = secondaryPreviousInputMode;
    public static void RunSecondaryUi()
    {
        ApprovedVisualIntegration.Guard();
        string group = "Native-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"); var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-secondaryUiGroup") group = args[i + 1];
        string directory = (SectorIdentity ? "Logs/SectorIdentityPresentationQA/" : BossIdentity ? "Logs/BossIdentityPresentationQA/" : LegacyReferences ? "Logs/LegacyReferencesQA/" : AudioShutdown ? "Logs/AudioShutdownQA/" : "Logs/ResidualUiQA/") + group + "/";
        if (Directory.Exists(directory)) throw new InvalidOperationException("Preserve existing evidence: " + directory);
        SessionState.SetString(Key + ".SecondaryDir", directory);
        Directory.CreateDirectory(Dir + "Rendered");
        if (!AudioShutdown) typeof(PlayAcceptanceProbe).GetMethod("SetNativeGameView", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        File.Copy("Logs/SectorAdministrator/fresh-save.json", Dir + "probe-save.json");
        File.Copy("Logs/SectorAdministrator/fresh-save.json", Dir + "probe-save.json.bak");
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        var save = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SaveManager>(true)).Single();
        var so = new SerializedObject(save); so.FindProperty("fileName").stringValue = Path.GetFullPath(Dir + "probe-save.json"); so.ApplyModifiedPropertiesWithoutUndo();
        SessionState.SetBool(Key, true); EditorApplication.EnterPlaymode();
    }
    static void SecondaryCapture(string label)
    {
        Canvas.ForceUpdateCanvases();
        var lines = new List<string>();
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            text.ForceMeshUpdate();
            if (text.canvasRenderer.GetInheritedAlpha() < .01f || string.IsNullOrWhiteSpace(text.text)) continue;
            var corners = new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
            lines.Add(AnimationUtility.CalculateTransformPath(text.transform, null) + " font=" + text.fontSize +
                " fontAsset=" + text.font.name + " glyphBounds=" + text.textBounds +
                " overflow=" + text.isTextOverflowing + " ellipsized=" + text.isTextTruncated + " rect=" + text.rectTransform.rect +
                " preferred=" + text.GetPreferredValues() + " corners=" + corners[0] + ".." + corners[2] + " text=" + text.text.Replace('\n', '|'));
        }
        File.WriteAllLines(Dir + "Rendered/" + label + "-layout.txt", lines);
        Capture(label);
    }
    static IEnumerable<float> CheckSecondaryUi()
    {
        Note("NO INPUT AUTOMATION: no mouse/keyboard events, virtual devices, cursor warps or OS controls. Manual InputSystem update mode prevents background physical input; all scenarios call existing presentation APIs. Isolated save; seeded display data only.");
        foreach (var d in Until(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null, "Boot owners")) yield return d;
        yield return 2;
        if (Environment.GetCommandLineArgs().Contains("-secondaryUiHintsOnly"))
        {
            var hintCurse = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
            Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(hintCurse), "Explicit isolated Curse grant for hint spacing recheck");
            foreach (var d in CheckSecondaryHintDisplay()) yield return d;
            SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Scene("Settlement")) yield return d;
            foreach (var d in Dialogue()) yield return d;
            Note("PASS focused pixel-font hint spacing recheck; no input events or gameplay acceptance.");
            yield break;
        }
        var result = Object.FindFirstObjectByType<RunResultPanelUI>();
        var hierarchy = result.GetComponentsInChildren<Transform>(true);
        var parents = hierarchy.ToDictionary(t => t, t => t.parent);
        foreach (var reason in new[] { RunEndReason.SafeReturn, RunEndReason.EmergencyReturn, RunEndReason.Death })
        {
            var data = new RunResultData { endReason = reason, selectedWeaponTree = WeaponTreeType.Shotgun,
                finalDepth = ExpeditionDepth.DeepZone2, objectiveSignalCount = 9, remainingCredits = 12345,
                unusedTuningChips = 123, runExperience = 12345 };
            foreach (var currency in new[] { CurrencyType.ScrapParts, CurrencyType.CoreShards, CurrencyType.StabilizedAlloy })
            {
                int kept = reason == RunEndReason.Death ? 0 : reason == RunEndReason.SafeReturn ? 99999 : 55555;
                data.settledResources.Add(new RunSettlementResourceResult(currency, 99999, kept, 99999 - kept));
            }
            Call(result, "Show", data); yield return .9f;
            Require(hierarchy.All(t => t != null && t.parent == parents[t]), "Result display preserves authored parents: " + reason);
            SecondaryCapture("result-" + reason); yield return .3f;
        }
        Call(result, "Show", new RunResultData { endReason = RunEndReason.SafeReturn }); yield return .9f;
        SecondaryCapture("result-empty"); yield return .3f;
        result.Close(); foreach (var d in Scene("Settlement")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Scene("Expedition")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
        player = Object.FindFirstObjectByType<PlayerHealth>();
        player.GetComponent<PlayerController2D>().enabled = false;
        player.GetComponent<PlayerWeaponController>().enabled = false;
        player.GetComponent<PlayerDash>().enabled = false;
        var hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        RunManager.Instance.CurrentRun.Wallet.Add(CurrencyType.ScrapParts, 10);
        yield return .2f;
        Call(hud, "RefreshHealthAndArmor", 20f, 20f, 999f, 999f);
        SecondaryCapture("hud-secondary"); yield return .3f;
        var missing = new List<string>();
        foreach (var component in Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (component == null) { missing.Add("Missing component"); continue; }
            var it = new SerializedObject(component).GetIterator();
            while (it.NextVisible(true))
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                    missing.Add(AnimationUtility.CalculateTransformPath(component.transform, null) + " " + component.GetType().Name + "." + it.propertyPath);
        }
        File.WriteAllLines(Dir + "unresolved-references.txt", missing);
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Scene("Settlement")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        SceneFlowManager.Instance.LoadTutorial(); foreach (var d in Scene("Tutorial")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
        foreach (var d in Dialogue()) yield return d;
        player = Object.FindFirstObjectByType<PlayerHealth>();
        player.GetComponent<PlayerController2D>().enabled = false;
        player.GetComponent<PlayerWeaponController>().enabled = false;
        player.GetComponent<PlayerDash>().enabled = false;
        hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        RunManager.Instance.CurrentRun.Wallet.Add(CurrencyType.ScrapParts, 10); yield return .2f;
        Call(hud, "RefreshHealthAndArmor", 20f, 20f, 999f, 999f);
        SecondaryCapture("tutorial-secondary-smooth"); yield return .3f;
        var curse = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
        Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(curse), "Explicit isolated Curse grant for alternate font coverage");
        yield return .2f;
        SecondaryCapture("tutorial-secondary-pixel"); yield return .3f;
        foreach (var d in CheckSecondaryHintDisplay()) yield return d;
        var mixed = new RunResultData { endReason = RunEndReason.EmergencyReturn, selectedWeaponTree = WeaponTreeType.Shotgun,
            finalDepth = ExpeditionDepth.DeepZone2, objectiveSignalCount = 9, remainingCredits = 12345,
            unusedTuningChips = 123, runExperience = 12345 };
        foreach (var currency in new[] { CurrencyType.ScrapParts, CurrencyType.CoreShards, CurrencyType.StabilizedAlloy })
            mixed.settledResources.Add(new RunSettlementResourceResult(currency, 99999, 55555, 44444));
        Call(result, "Show", mixed); yield return .9f;
        SecondaryCapture("result-EmergencyReturn-pixel"); yield return .3f;
        result.Close(); foreach (var d in Scene("Settlement")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        Note("PASS direct presentation/transition scenario completed; no normal gameplay or input acceptance claimed.");
    }
    static IEnumerable<float> CheckSecondaryHintDisplay()
    {
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Scene("Expedition")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
        player = Object.FindFirstObjectByType<PlayerHealth>();
        player.GetComponent<PlayerController2D>().enabled = false;
        player.GetComponent<PlayerWeaponController>().enabled = false;
        player.GetComponent<PlayerDash>().enabled = false;
        var hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        RunManager.Instance.CurrentRun.Wallet.Add(CurrencyType.ScrapParts, 50); yield return .2f;
        hud.enabled = false; // Freeze presentation refresh for an explicit charge-count display fixture.
        Call(hud, "RefreshHealthAndArmor", 20f, 20f, 999f, 999f);
        var slot = Get<ReinforcementSlotUI>(hud, "reinforcementSlotUI");
        var reinforcement = AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>("Assets/02_Scripts/Config/ReinforcementDefinition/Sniper/38_rf_sn_scan_marker.asset");
        slot.SetState(reinforcement, 3, 3, 1f, 1f, false, true, false, 0f);
        Note("DISPLAY FIXTURE: HUD refresh frozen; three-charge reinforcement display only, no item granted or used.");
        yield return .2f;
        SecondaryCapture("hud-secondary-pixel"); yield return .3f;
        var map = Get<TMP_Text>(hud, "mapHintText");
        var inventory = Get<TMP_Text>(hud, "inventoryHintText");
        float gap = inventory.transform.TransformPoint(inventory.textBounds.min).x - map.transform.TransformPoint(map.textBounds.max).x;
        Require(gap >= 4f && !map.isTextOverflowing && !inventory.isTextOverflowing, "Pixel hint glyph gap=" + gap + "px; neither label overflows");
    }
}
