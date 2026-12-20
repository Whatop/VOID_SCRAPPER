using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

public static partial class PlayerMuzzleOrientationQaProbe
{
    static Vector2? fixedShotgunPointer;
    public static void AuthorShotgunCamera()
    {
        ApprovedVisualIntegration.Guard();
        var report = new List<string>();
        foreach (string name in new[] { "Tutorial", "Expedition", "Settlement" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/" + name + ".unity");
            var visual = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerVisualStateController>(true)).Single();
            var so = new SerializedObject(visual);
            var amplitude = so.FindProperty("shotgunCameraAmplitude");
            report.Add(name + " Shotgun camera amplitude " + amplitude.floatValue + " -> 0; hull recoil retained");
            amplitude.floatValue = 0f; so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        File.WriteAllLines("Logs/ShotgunAimQA/authoring.txt", report);
    }

    public static void RunShotgunAim() => DefenseOverseerQaProbe.RunScenario(typeof(PlayerMuzzleOrientationQaProbe), "Logs/ShotgunAimQA/", "Native");
    public static void RunShotgunRangeEdge() => DefenseOverseerQaProbe.RunScenario(typeof(PlayerMuzzleOrientationQaProbe), "Logs/ShotgunAimQA/", "RangeEdge");
    static void ShotgunAimFired(PlayerWeaponBase weapon, float power)
    {
        AttachmentFired(weapon, power);
        Require(!GungeonStyleCamera2D.Instance.IsShakeActive, "Shotgun volley did not start camera shake");
    }
    static IEnumerable<float> CheckShotgunAim()
    {
        Call("InstallInputLoop"); InputSystem.onBeforeUpdate += RefreshAim;
        bool rangeEdgeOnly = Dir.Contains("RangeEdge");
        Note("ASSISTED SHOTGUN PRESENTATION: isolated reset/save, direct production scene entry, selected Shotgun, Tutorial Dash checkpoint, virtual input and explicit Curse grant. Later range/spread/Slug modifiers are labelled display fixtures, reset immediately. No damage, invulnerability or balance overrides; no human/campaign acceptance.");
        var curse = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
        foreach (string scene in rangeEdgeOnly ? new[] { "Expedition" } : new[] { "Tutorial", "Expedition" })
        {
            StopInput(); Set("walking", false);
            SceneFlowManager.Instance.LoadBoot(); foreach (var d in Steps("Scene", "Boot")) yield return d;
            Require(GameBootstrap.Instance.TryResetProgress(), "isolated reset");
            PermanentProgress.Instance.SetLastSelectedWeaponTree(WeaponTreeType.Shotgun); PermanentProgress.Instance.SetSelectedShipId("shotgun_ship");
            if (scene == "Tutorial") SceneFlowManager.Instance.LoadTutorial();
            else { RunManager.Instance.StartNewRun(WeaponTreeType.Shotgun, "shotgun_ship"); SceneFlowManager.Instance.LoadExpedition(); }
            foreach (var d in Steps("Scene", scene)) yield return d;
            foreach (var d in Steps("Dialogue")) yield return d;
            if (scene == "Tutorial")
            {
                Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
                foreach (var d in Steps("Dialogue")) yield return d;
            }
            Call("Ready"); Set("walking", true);
            var wc = Player.GetComponent<PlayerWeaponController>(); Require(wc.EquipWeapon(WeaponTreeType.Shotgun), "Shotgun equipped");
            var shotgun = (ShotgunWeapon)wc.CurrentWeapon;
            var visual = Player.GetComponent<PlayerVisualStateController>();
            Require((float)Get(visual, "shotgunCameraAmplitude") == 0f && (float)Get(visual, "shotgunRecoilDistance") == .11f, "Saved camera-only change");
            shotgun.Fired += ShotgunAimFired;
            foreach (bool cursed in rangeEdgeOnly ? new[] { true } : new[] { false, true })
            {
                if (cursed) Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(curse), "fixture Curse grant");
                string prefix = scene + (cursed ? "-pixel" : "-smooth"); label = prefix; Call("BeginRecording", label);
                foreach (float distance in rangeEdgeOnly ? new[] { 8.7f } : new[] { 1.25f, 4f, 8f, 8.7f })
                {
                    label = prefix + "-distance-" + distance;
                    Aim(distance > 8f ? new Vector2(.8660254f, .5f) : Vector2.right, distance);
                    if (distance > 8f)
                    {
                        fixedShotgunPointer = new Vector2(Screen.width - 10, Screen.height - 10);
                        Set("desiredAim", fixedShotgunPointer.Value);
                    }
                    yield return .6f;
                    var preview = (LineRenderer)Get(shotgun, "aimSpreadLeft");
                    Require(preview.enabled, "Shotgun preview visible");
                    if (distance > 8f)
                    {
                        var pointer = ((Mouse)Q("qaMouse")).position.ReadValue();
                        Require(pointer.x > 6 && pointer.x < Screen.width - 6 && pointer.y > 6 && pointer.y < Screen.height - 6, "Range-edge marker inside native viewport");
                        Require(preview.startColor.r < .6f, "Unreachable range uses gray marker");
                    }
                    Call("Capture", label); yield return .15f;
                    foreach (var d in Fire(WeaponTreeType.Shotgun)) yield return d;
                }
                if (!rangeEdgeOnly)
                {
                    label = prefix + "-moving-diagonal"; Aim(new Vector2(.7071068f, .7071068f), 3f);
                    Call("Keys", (object)new[] { Key.W }); yield return .3f;
                    foreach (var d in Fire(WeaponTreeType.Shotgun)) yield return d;
                }
                StopInput(); yield return .2f; Call("EndRecording");
            }
            shotgun.Fired -= ShotgunAimFired;
            if (rangeEdgeOnly) { Note("PASS visible native range-edge marker and firing without camera shake"); continue; }
            label = scene + "-lifecycle"; Call("BeginRecording", label); Aim(Vector2.right, 3f); yield return .2f;
            var left = (LineRenderer)Get(shotgun, "aimSpreadLeft");
            var pauseOwner = new object(); GameplayPauseManager.Instance.PushPause(pauseOwner, "Shotgun preview fixture");
            yield return .2f; Require(!left.enabled, "Hidden while paused"); Call("Capture", scene + "-paused");
            yield return .15f; // CaptureScreenshot completes at the end of the rendered frame.
            GameplayPauseManager.Instance.PopPause(pauseOwner); yield return .2f; Require(left.enabled, "Restored after pause");
            Require(wc.EquipWeapon(WeaponTreeType.MachineGun), "MG switch"); yield return .2f; Require(!left.enabled, "Hidden after switch");
            Require(wc.EquipWeapon(WeaponTreeType.Shotgun), "Shotgun restore"); yield return .2f; Require(left.enabled, "Same preview reused");
            wc.SetExternalInputLocked(true); yield return .2f; Require(!left.enabled, "Hidden under input lock");
            wc.SetExternalInputLocked(false); yield return .2f; Require(left.enabled, "Restored after input lock");
            var modifiers = Player.GetComponent<PlayerWeaponModifiers>();
            modifiers.MultiplySpread(.6f); modifiers.MultiplyRange(1.5f); modifiers.TryApplyDevelopmentEffect(TraitEffectType.ShotgunSlugCoupler, 3);
            Aim(Vector2.right, 4f); yield return .3f; Call("Capture", scene + "-modified-spread-fixture");
            yield return .15f;
            modifiers.ResetModifiers(); yield return .3f; Call("Capture", scene + "-restored-spread");
            StopInput(); Call("EndRecording");
            Note("PASS " + scene + " both styles, near/far/unreachable aim, moving fire without shot shake, retained muzzle ports, pause/input-lock/weapon-switch cleanup, live modifiers/reset");
        }
        StopInput(); Set("walking", false); InputSystem.onBeforeUpdate -= RefreshAim;
        RunManager.Instance.AbandonActiveRunWithoutRewards(); SceneFlowManager.Instance.LoadSettlement();
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        yield return .5f;
        Require(!Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Any(l => l.name.StartsWith("Runtime_ShotgunSpread")), "Preview destroyed on scene exit");
        Call("Capture", "Settlement-cleanup");
        Note("COMPLETE scoped Shotgun presentation; actual shot count=" + shots + "; normal Settlement teardown");
    }
}
