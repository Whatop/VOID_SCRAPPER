using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

// Explicit opt-in bridge. Never saves scenes, authors assets, or closes the user's Editor.
[InitializeOnLoad]
public static class PlayerReadabilityValidation
{
    const string Root = "Logs/PlayerReadability/";
    static TestRunnerApi api;
    static bool refreshed;
    static double readyAt;
    [Serializable] class Setup { public Entry[] scenes; }
    [Serializable] class Entry { public string path; public bool loaded, active; }
    static PlayerReadabilityValidation() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(Root + "run.request")) return;
        if (!refreshed) { refreshed = true; readyAt=EditorApplication.timeSinceStartup+3; AssetDatabase.Refresh(); return; }
        if(EditorApplication.timeSinceStartup<readyAt || EditorUtility.scriptCompilationFailed)return;
        refreshed = false;
        string mode = File.ReadAllText(Root + "run.request").Trim();
        File.Delete(Root + "run.request");
        try
        {
            if(mode=="refresh") { AssetDatabase.ImportAsset("Assets/02_Scripts/UI/Editor/Tests/PlayerReadabilityIntegrationTests.cs", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); File.WriteAllText(Root+"discovery.txt", "type="+AssetDatabase.GetMainAssetTypeAtPath("Assets/02_Scripts/UI/Editor/Tests/PlayerReadabilityIntegrationTests.cs")+"\n"+string.Join("\n", UnityEditor.Compilation.CompilationPipeline.GetAssemblies().SelectMany(a=>a.sourceFiles).Where(f=>f.Contains("PlayerReadability")))); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return; }
            ApprovedVisualIntegration.Guard();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            SessionState.SetString("PlayerReadability.Scenes", JsonUtility.ToJson(new Setup { scenes = setup.Select(s => new Entry { path = s.path, loaded = s.isLoaded, active = s.isActive }).ToArray() }));
            if (mode == "author") { PlayerReadabilityAuthoring.Author(); Restore(); return; }
            if (mode != "tests") { PlayerReadabilityProbe.Run(mode); return; }
            api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Results());
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode,
                groupNames = new[] { "^PlayerReadabilityTests", "^CommonPresentationTests", "^RegionPresentationTests", "^ParallaxJitterTests", "^ParallaxBackgroundTests" } }));
        }
        catch (Exception e) { File.WriteAllText(Root + "blocked.txt", e.ToString()); Restore(); }
    }
    public static void Restore()
    {
        string json = SessionState.GetString("PlayerReadability.Scenes", "");
        SessionState.EraseString("PlayerReadability.Scenes");
        if (json.Length == 0) return;
        EditorSceneManager.RestoreSceneManagerSetup(JsonUtility.FromJson<Setup>(json).scenes.Select(s => new SceneSetup { path = s.path, isLoaded = s.loaded, isActive = s.active }).ToArray());
    }
    sealed class Results : ICallbacks
    {
        public void RunStarted(ITestAdaptor test) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
        public void RunFinished(ITestResultAdaptor result)
        {
            TestRunnerApi.SaveResultToFile(result, Root + "editmode.xml");
            File.WriteAllText(Root + "test-summary.txt", $"Passed={result.PassCount}; Failed={result.FailCount}; Skipped={result.SkipCount}");
            void WaitForCleanup()
            {
                if ((bool)typeof(TestRunnerApi).GetMethod("IsRunActive", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null)) return;
                EditorApplication.update -= WaitForCleanup;
                api.UnregisterCallbacks(this);
                UnityEngine.Object.DestroyImmediate(api);
                Restore();
            }
            EditorApplication.update += WaitForCleanup;
        }
    }
}
