using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class RemainingUiEquipmentQaProbe
{
    public static void RunCursor() => DefenseOverseerQaProbe.RunScenario(typeof(RemainingUiEquipmentQaProbe), "Logs/CursorWorldQA/", "Native");
    static void CursorExpect(GameCursorType expected, string reason)
    {
        var actual = (GameCursorType)Get(MouseCursorManager.Instance, "currentCursorType");
        var pointer = (UnityEngine.EventSystems.PointerEventData)Get(MouseCursorManager.Instance, "pointerEventData");
        Note("CURSOR " + reason + " expected=" + expected + " actual=" + actual + " last-game-frame-pointer=" + pointer?.position);
        Call("Require", actual == expected, reason);
    }
    static void CursorWorldAim(Vector3 position) => Set("desiredAim", (Vector2)Camera.main.WorldToScreenPoint(position));
    static TraitPickup CursorPickup(Vector3 position)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/TraitPickup.prefab"), position, Quaternion.identity);
        var pickup = go.GetComponent<TraitPickup>();
        pickup.Initialize(AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Common/01_shared_cargo_bay.asset"), 0);
        return pickup;
    }
    static IEnumerable<float> CheckCursor()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        Call("InstallInputLoop");
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        RunManager.Instance.StartNewRun(WeaponTreeType.Shotgun, "shotgun_ship");
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Steps("Scene", "Expedition")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Call("Ready"); Set("walking", true); StopInput();
        int disabled = 0;
        foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) { ai.gameObject.SetActive(false); disabled++; }
        Note("CURSOR FIXTURE: isolated save, seeded Expedition access, Shotgun selection, disabled " + disabled + " generated AI, two production pickups near the authored player. No combat or campaign acceptance. Runtime ForceSoftware cursor capture, then original Auto restored for a separate physical-input window.");
        var manager = MouseCursorManager.Instance;
        var presets = (List<MouseCursorPreset>)Get(manager, "cursorPresets");
        var modes = presets.Select(p => p.cursorMode).ToArray();
        foreach (var preset in presets) preset.cursorMode = CursorMode.ForceSoftware;
        manager.RebuildPresetsAndApply();
        var interactor = Player.GetComponent<PlayerInteractor>();
        var at = Player.transform.position;
        var near = CursorPickup(at + Vector3.right * .6f);
        var other = CursorPickup(at + Vector3.left * 1.3f);
        ((List<string>)Get(RunManager.Instance.CurrentRun, "preparedEquipmentIds")).Add(near.TraitDefinition.TraitId);
        Note("PICKUP FIXTURE: seed this run's prepared-equipment eligibility for " + near.TraitDefinition.TraitId + "; F still uses the real acquisition service. No manufacture, price or save mutation.");
        Physics2D.SyncTransforms(); yield return .5f;
        Call("Require", ReferenceEquals(interactor.CurrentTarget, near), "Production F selection chooses nearest pickup");
        label = "world-cursor"; Call("BeginRecording", label);
        CursorWorldAim(at + Vector3.up * 3); yield return .5f;
        CursorExpect(GameCursorType.Crosshair, "empty combat space"); Capture("01-empty-crosshair"); yield return .2f;
        CursorWorldAim(other.transform.position); yield return .5f;
        CursorExpect(GameCursorType.Crosshair, "hovering another pickup cannot retarget F"); Capture("02-other-pickup"); yield return .2f;
        CursorWorldAim(near.transform.position); yield return .5f;
        CursorExpect(GameCursorType.Hover, "hover actual F target"); Capture("03-current-F-target"); yield return .2f;
        Call("Require", ReferenceEquals(interactor.CurrentTarget, near), "Hover did not change F owner");
        interactor.SetExternalInputLocked(manager, true); yield return .3f;
        CursorExpect(GameCursorType.Crosshair, "interaction input lock removes actionable cursor");
        interactor.SetExternalInputLocked(manager, false); yield return .3f;
        CursorExpect(GameCursorType.Hover, "unlock reacquires current target");
        near.enabled = false; yield return .3f;
        CursorExpect(GameCursorType.Crosshair, "disabled component cannot advertise F");
        near.enabled = true; yield return .3f;
        CursorExpect(GameCursorType.Hover, "re-enabled pickup");
        near.transform.position = at + Vector3.right * 5; Physics2D.SyncTransforms(); yield return .3f;
        CursorWorldAim(near.transform.position); yield return .3f;
        CursorExpect(GameCursorType.Crosshair, "out-of-range pickup");
        near.transform.position = at + Vector3.right * .6f; Physics2D.SyncTransforms(); CursorWorldAim(near.transform.position); yield return .4f;
        CursorExpect(GameCursorType.Hover, "returned to interaction range");
        foreach (var d in Steps("PressInteract")) yield return d;
        yield return .4f;
        Call("Require", near == null || !near.gameObject.activeInHierarchy, "Actual F input acquired and released the production pickup");
        CursorExpect(GameCursorType.Crosshair, "acquired pickup cannot retain hover"); Capture("04-after-F"); yield return .2f;
        other.gameObject.SetActive(false);
        Call("EndRecording");

        label = "overlapping-UI"; Call("BeginRecording", label);
        var overlay = new GameObject("Cursor overlap fixture", typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = overlay.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30000;
        MouseCursorTarget OverlayButton(string name, GameCursorType type)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(MouseCursorTarget));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(overlay.transform, false); rect.sizeDelta = new Vector2(70, 28);
            var target = go.GetComponent<MouseCursorTarget>();
            typeof(MouseCursorTarget).GetField("hoverCursor", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, type);
            return target;
        }
        var lower = OverlayButton("Lower Upgrade", GameCursorType.Upgrade);
        var upper = OverlayButton("Upper Launch", GameCursorType.Launch);
        Set("desiredAim", new Vector2(240, 135)); yield return .4f;
        lower.OnPointerEnter(null); yield return .4f;
        CursorExpect(GameCursorType.Launch, "frontmost UI wins over stale lower hover"); Capture("overlap-top"); yield return .2f;
        upper.gameObject.SetActive(false); yield return .4f;
        CursorExpect(GameCursorType.Upgrade, "top UI disable exposes underlying action");
        var blocker = new GameObject("Non-action UI blocker", typeof(RectTransform), typeof(Image));
        var blockerRect = blocker.GetComponent<RectTransform>(); blockerRect.SetParent(overlay.transform, false); blockerRect.sizeDelta = new Vector2(80, 36);
        yield return .4f;
        CursorExpect(GameCursorType.Default, "top non-action graphic blocks lower action"); Capture("overlap-blocker"); yield return .2f;
        Object.Destroy(overlay); yield return .4f;
        CursorExpect(GameCursorType.Crosshair, "destroyed overlay releases cursor");
        Call("EndRecording");

        label = "modal-cursor"; Call("BeginRecording", label);
        var confirm = Object.FindFirstObjectByType<ReturnChoiceUI>();
        typeof(ExpeditionTravelConfirmationUI).GetMethod("OpenModal", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(confirm, new object[] { "Safe Return", "Cursor validation fixture", "Cancel", "Return" });
        yield return .6f;
        Call("Require", confirm.IsOpen && GameplayPauseManager.IsPaused, "Production modal owns pause");
        Set("desiredAim", new Vector2(240, 40)); yield return .4f;
        CursorExpect(GameCursorType.Default, "modal backdrop"); Capture("05-modal-backdrop"); yield return .2f;
        var no = (Button)Get(confirm, "noButton");
        Vector2 ButtonPoint(Button b) => RectTransformUtility.WorldToScreenPoint(null, b.GetComponent<RectTransform>().TransformPoint(b.GetComponent<RectTransform>().rect.center));
        Set("desiredAim", ButtonPoint(no)); yield return .5f;
        CursorExpect(GameCursorType.Hover, "real modal cancel button"); Capture("06-modal-hover"); yield return .2f;
        no.interactable = false; yield return .4f;
        CursorExpect(GameCursorType.Disabled, "disabled modal button"); Capture("07-modal-disabled"); yield return .2f;
        no.interactable = true; Set("desiredFire", true); yield return .25f;
        CursorExpect(GameCursorType.Pressed, "pressed modal button"); Capture("08-modal-pressed"); yield return .2f;
        Set("desiredFire", false); yield return .5f;
        Call("Require", !confirm.IsOpen && !GameplayPauseManager.IsPaused, "Actual button release cancelled modal and released pause");
        CursorWorldAim(at + Vector3.up * 3); yield return .4f;
        CursorExpect(GameCursorType.Crosshair, "modal cleanup restores combat cursor"); Capture("09-modal-closed"); yield return .2f;
        Call("EndRecording");
        Invoke(manager, "ApplyCursorForGameState", GameState.ExpeditionLoading); yield return .2f;
        CursorExpect(GameCursorType.Disabled, "manager loading-lock fixture");
        Invoke(manager, "ApplyCursorForGameState", GameState.Expedition); yield return .2f;
        CursorExpect(GameCursorType.Crosshair, "loading release");

        for (int i = 0; i < presets.Count; i++) presets[i].cursorMode = modes[i];
        manager.RebuildPresetsAndApply();
        var hardwarePickup = CursorPickup(at + Vector3.right * .6f);
        yield return .4f; StopInput(); Set("walking", false);
        var virtualMouse = (Mouse)Q("qaMouse"); Set("qaMouse", null); InputSystem.RemoveDevice(virtualMouse);
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        Note("HARDWARE READY: original Auto cursor modes restored; physical pointer over right-hand pickup should show Hover, empty world Crosshair. 90-second window; no screenshot compositing.");
        for (int i = 0; i < 45; i++)
        {
            yield return 2;
            Note("HARDWARE cursor=" + Get(manager, "currentCursorType") + " mouse=" + Mouse.current?.position.ReadValue());
            if (System.IO.File.Exists(Dir + "hardware-complete.txt")) break;
        }
        hardwarePickup.gameObject.SetActive(false);
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Note("PASS cursor scenario complete through normal Settlement cleanup; original cursor preset modes restored.");
        Capture("10-settlement"); yield return .3f;
    }
}
