using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class DefenseOverseerQaTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    readonly List<GameObject> roots = new List<GameObject>();
    RunManager previousRun;
    FrigateTriadBossController previousEncounter;
    static void Set(object owner, string field, object value) => owner.GetType().GetField(field, Flags).SetValue(owner, value);
    static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method, Flags).Invoke(owner, args);
    GameObject New(string name)
    {
        var root = new GameObject(name);
        root.SetActive(false);
        roots.Add(root);
        return root;
    }
    [SetUp] public void Setup()
    {
        previousRun = RunManager.Instance;
        previousEncounter = FrigateTriadBossController.ActiveDefenseEncounter;
        typeof(FrigateTriadBossController).GetProperty("ActiveDefenseEncounter").SetValue(null, null);
    }
    [TearDown] public void Cleanup()
    {
        for (int i = roots.Count - 1; i >= 0; i--) if (roots[i] != null) Object.DestroyImmediate(roots[i]);
        roots.Clear();
        typeof(RunManager).GetProperty("Instance").SetValue(null, previousRun);
        typeof(FrigateTriadBossController).GetProperty("ActiveDefenseEncounter").SetValue(null, previousEncounter);
    }

    [TestCase(true, false)] [TestCase(true, true)]
    [TestCase(false, false)] [TestCase(false, true)]
    public void OperationSummaryYieldsOnlyToDefenseEncounterAndRestoresWithoutMutatingRun(bool defense, bool completed)
    {
        var manager = New("Run").AddComponent<RunManager>();
        typeof(RunManager).GetProperty("Instance").SetValue(null, manager);
        var run = new RunContext(WeaponTreeType.MachineGun, ExpeditionDepth.DeepZone1);
        run.EstablishRecoveryOperation();
        if (completed) run.CompleteRecoveryOperation();
        Set(manager, "currentRun", run);
        string originalRun = JsonUtility.ToJson(run);
        var operation = New("Operation").AddComponent<ExpeditionOperationController>();
        var label = New("RunOperationSummary").AddComponent<TextMeshProUGUI>();
        Set(operation, "enableRunBriefing", true);
        Set(operation, "runOperationLabel", label);
        Call(operation, "RefreshRunOperationLabel");
        Assert.That(label.gameObject.activeSelf, Is.True);
        string originalText = label.text;

        var owner = New("Encounter").AddComponent<FrigateTriadBossController>();
        Set(owner, "useDefenseOverseerSequence", defense);
        Set(owner, "corridorController", New("Corridor").AddComponent<SalvageDevourerCorridorController>());
        Call(owner, "BeginDefenseArenaIsolation");
        Assert.That(label.gameObject.activeSelf, Is.EqualTo(!defense), "intro entry must refresh the existing label");
        Call(operation, "HandleBriefingLanguageChanged", "en");
        Assert.That(label.gameObject.activeSelf, Is.EqualTo(!defense), "language/state refresh must not resurrect the overlap");

        Call(owner, "EndDefenseArenaIsolation");
        Assert.That(label.gameObject.activeSelf, Is.True, "death/interruption release must restore normal projection");
        Assert.That(label.text, Is.EqualTo(originalText));
        Assert.That(JsonUtility.ToJson(run), Is.EqualTo(originalRun), "no operation, currency, reward or progression mutation");

        Set(manager, "currentRun", null);
        Call(operation, "RefreshRunOperationLabel");
        Assert.That(label.gameObject.activeSelf, Is.False, "no stale summary after the run ends");
    }
}
