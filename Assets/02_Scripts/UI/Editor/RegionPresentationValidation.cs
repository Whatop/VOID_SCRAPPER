using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

public static class RegionPresentationValidation
{
    static TestRunnerApi api;
    public static void AuthorAndTest() {RegionPresentationAuthoring.Author();Test();}
    public static void Test()
    {
        Directory.CreateDirectory(RegionPresentationAuthoring.Log);
        api=ScriptableObject.CreateInstance<TestRunnerApi>();api.RegisterCallbacks(new Results());
        api.Execute(new ExecutionSettings(new Filter{testMode=TestMode.EditMode,groupNames=new[]{
            "^RegionPresentationTests", "^ExpeditionOperationRouteTests", "^InventoryPresentationTests",
            "^FeedbackPolish3Tests", "^DialogueLifecycleStabilityTests", "^TutorialGuidanceUIAuthoringTests"}}));
    }
    sealed class Results:ICallbacks
    {
        public void RunStarted(ITestAdaptor r){} public void TestStarted(ITestAdaptor t){} public void TestFinished(ITestResultAdaptor r){}
        public void RunFinished(ITestResultAdaptor result)
        {
            TestRunnerApi.SaveResultToFile(result,RegionPresentationAuthoring.Log+"editmode.xml");
            File.WriteAllText(RegionPresentationAuthoring.Log+"test-summary.txt",$"Passed={result.PassCount}; Failed={result.FailCount}; Skipped={result.SkipCount}");
            var active=typeof(TestRunnerApi).GetMethod("IsRunActive",BindingFlags.Static|BindingFlags.NonPublic);
            void Done(){if((bool)active.Invoke(null,null))return;EditorApplication.update-=Done;EditorApplication.Exit(result.FailCount==0?0:1);}
            EditorApplication.update+=Done;
        }
    }
}
