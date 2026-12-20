using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class PlayAcceptanceResultCheck
{
    static bool LegacyReferences => SessionState.GetBool(Key + ".LegacyReferences", false);
    static List<string> BrokenReferences(IEnumerable<Component> components)
    {
        var lines = new List<string>();
        foreach (var component in components)
        {
            if (component == null) { lines.Add("Missing component"); continue; }
            var it = new SerializedObject(component).GetIterator();
            while (it.NextVisible(true))
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                    lines.Add(AnimationUtility.CalculateTransformPath(component.transform, null) + " " + component.GetType().Name + "." + it.propertyPath);
        }
        return lines;
    }
    public static void CleanLegacyReferences()
    {
        ApprovedVisualIntegration.Guard();
        var audit = new List<string>();
        var boot = EditorSceneManager.OpenPreviewScene("Assets/01_Scenes/Boot.unity");
        try
        {
            var fader = boot.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ScreenFader>(true)).Single();
            if (!Get<bool>(fader, "dontDestroyOnLoad")) throw new Exception("Expected persistent Boot fader.");
            audit.Add("Boot owns the persistent ScreenFader; no Boot edit.");
        }
        finally { EditorSceneManager.ClosePreviewScene(boot); }
        foreach (string path in new[] { "Assets/01_Scenes/Tutorial.unity", "Assets/01_Scenes/Expedition.unity", "Assets/Development/BaseStationBlockout/Expedition.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
            var thruster = components.OfType<PlayerThrusterVFX>().Single();
            var points = Get<Transform[]>(thruster, "exhaustPoints");
            var animators = points.Select(p => p.GetComponent<Animator>()).ToArray();
            if (points.Length != 2 || animators.Any(a => a == null || a.enabled || a.runtimeAnimatorController != null))
                throw new Exception("Unexpected legacy exhaust state: " + path);
            foreach (var animator in animators)
            {
                foreach (var component in components.Where(c => c != null))
                {
                    var it = new SerializedObject(component).GetIterator();
                    while (it.NextVisible(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == animator)
                            throw new Exception("Animator still referenced: " + component.name + "." + it.propertyPath);
                }
                audit.Add(path + " remove disabled/unreferenced " + animator.name + " Animator; retain Transform " + animator.transform.localPosition);
            }
            audit.AddRange(BrokenReferences(thruster.GetComponentsInChildren<Component>(true)).Select(s => "BEFORE " + path + " " + s));
            foreach (var animator in animators) Object.DestroyImmediate(animator);
            var exit = thruster.GetComponent<EmergencyReturnExitSequence>();
            var so = new SerializedObject(exit); var binding = so.FindProperty("screenFader");
            if (binding.objectReferenceValue != null)
            {
                if (!(binding.objectReferenceValue is ScreenFader local) || local.gameObject.scene != scene)
                    throw new Exception("Unexpected fader ownership: " + path);
                audit.Add(path + " clear scene-local fader link; local fallback Canvas retained; CacheReferences resolves current ScreenFader.Instance.");
                binding.objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo();
            }
            var broken = BrokenReferences(thruster.GetComponentsInChildren<Component>(true));
            if (broken.Count != 0) throw new Exception(string.Join("\n", broken));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            audit.Add("AFTER " + path + " player broken references=0");
        }
        File.WriteAllLines("Logs/LegacyReferencesQA/authoring-audit.txt", audit);
    }

    public static void RunLegacyReferences()
    {
        SessionState.SetBool(Key + ".LegacyReferences", true);
        RunSecondaryUi();
    }
    static IEnumerable<float> CheckLegacyReferences()
    {
        Note("NO INPUT: isolated save, direct scenes/dialogue, Tutorial Dash checkpoint and stationary movement-state fixture. Native recorder runs at real time without input events or time-scale changes.");
        foreach (var d in Until(() => SceneFlowManager.Instance != null && PermanentProgress.Instance != null, "Boot")) yield return d;
        var bootFader = ScreenFader.Instance;
        Require(bootFader != null, "Boot fader exists");
        foreach (string scene in Environment.GetCommandLineArgs().Contains("-legacyExpeditionOnly") ? new[] { "Expedition" } : new[] { "Tutorial", "Expedition" })
        {
            if (scene == "Tutorial") SceneFlowManager.Instance.LoadTutorial();
            else { RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun); SceneFlowManager.Instance.LoadExpedition(); }
            foreach (var d in Scene(scene)) yield return d;
            foreach (var d in Dialogue()) yield return d;
            if (scene == "Tutorial")
            {
                Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
                foreach (var d in Dialogue()) yield return d;
            }
            foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
            player = Object.FindFirstObjectByType<PlayerHealth>();
            var pc = player.GetComponent<PlayerController2D>(); pc.enabled = false;
            player.GetComponent<PlayerWeaponController>().enabled = false;
            player.GetComponent<PlayerDash>().enabled = false;
            var thruster = player.GetComponent<PlayerThrusterVFX>(); var points = Get<Transform[]>(thruster, "exhaustPoints");
            Require(points.Length == 2 && points.All(p => p != null && p.GetComponent<Animator>() == null), scene + " keeps both exhaust transforms without obsolete Animators");
            var exit = player.GetComponent<EmergencyReturnExitSequence>();
            Require(ScreenFader.Instance == bootFader && Get<ScreenFader>(exit, "screenFader") == bootFader, scene + " resolves live Boot fader before any exit request");
            var missing = BrokenReferences(player.GetComponentsInChildren<Component>(true));
            File.WriteAllLines(Dir + scene + "-references.txt", missing);
            Require(missing.Count == 0, scene + " has no broken player references");
            var recorder = new GameObject("Legacy reference QA recorder").AddComponent<DefenseOverseerQaRecorder>();
            recorder.Begin(Dir + "Video/" + scene + "-exhaust");
            Call(pc, "SetMoveInput", Vector2.up); yield return .4f;
            var nearbyParticles = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
                .Where(p => points.Any(point => Vector3.Distance(p.transform.position, point.position) < .08f)).ToArray();
            var poolBindings = Get<Dictionary<GameObject, GameObject>>(PoolManager.Instance, "instanceToPrefab");
            var prefab = Get<GameObject>(thruster, "moveExhaustPrefab");
            GameObject[] ActiveExhaust() => poolBindings.Where(p => p.Key != null && p.Value == prefab && p.Key.activeInHierarchy &&
                points.Any(point => Vector3.Distance(p.Key.transform.position, point.position) < .08f)).Select(p => p.Key).ToArray();
            var particles = ActiveExhaust().SelectMany(r => r.GetComponentsInChildren<ParticleSystem>(true)).ToArray();
            foreach (var point in points)
                Require(particles.Any(p => p.isPlaying && Vector3.Distance(p.transform.position, point.position) < .08f), scene + " live pooled exhaust at " + point.name);
            Capture(scene + "-exhaust"); yield return .3f;
            Call(pc, "SetMoveInput", Vector2.zero); yield return .6f;
            Note("Original nearby particle samples still playing (shared instances may be reused elsewhere): " + string.Join(",", nearbyParticles.Where(p => p != null && p.gameObject.activeInHierarchy && p.isPlaying).Select(p => AnimationUtility.CalculateTransformPath(p.transform, null))));
            Require(ActiveExhaust().Length == 0, scene + " has no live exhaust at either port after movement stops");
            recorder.End(); Object.Destroy(recorder.gameObject);
            if (scene == "Tutorial") { SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Scene("Settlement")) yield return d; foreach (var d in Dialogue()) yield return d; continue; }
            recorder = new GameObject("Emergency fade QA recorder").AddComponent<DefenseOverseerQaRecorder>();
            Object.DontDestroyOnLoad(recorder.gameObject); recorder.Begin(Dir + "Video/emergency-return");
            exit.PlayEmergencyReturn();
            float maximumAlpha = 0f; double deadline = EditorApplication.timeSinceStartup + 15;
            var alpha = new List<string> { "realtime,alpha,isFading,exitPlaying" };
            while (exit.IsPlaying)
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Emergency exit timed out");
                maximumAlpha = Mathf.Max(maximumAlpha, bootFader.Alpha);
                alpha.Add(Time.realtimeSinceStartup + "," + bootFader.Alpha + "," + bootFader.IsFading + "," + exit.IsPlaying);
                yield return .01f;
            }
            File.WriteAllLines(Dir + "fade.csv", alpha);
            Require(maximumAlpha > .99f && bootFader.Alpha < .01f, "Emergency fade reached black and cleared through the persistent owner");
            // The result overlay has its own show delay; the continuous recording includes it.
            Capture("emergency-exit-cleared"); yield return .3f;
            Object.FindFirstObjectByType<RunResultPanelUI>().Close(); foreach (var d in Scene("Settlement")) yield return d;
            foreach (var d in Dialogue()) yield return d;
            recorder.End(); Object.Destroy(recorder.gameObject);
            Require(ScreenFader.Instance == bootFader && bootFader.Alpha < .01f, "Settlement return preserves clear live fader");
        }
    }
}
