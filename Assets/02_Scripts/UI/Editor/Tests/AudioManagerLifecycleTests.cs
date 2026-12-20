using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class AudioManagerLifecycleTests
{
    GameObject root;
    AudioClip clip;
    AudioManager previous;
    static T Get<T>(AudioManager audio, string name) => (T)typeof(AudioManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(audio);
    static void SetInstance(AudioManager audio) => typeof(AudioManager).GetProperty("Instance").SetValue(null, audio);

    [SetUp] public void Setup()
    {
        previous = AudioManager.Instance;
        Assert.That(previous == null && Object.FindFirstObjectByType<AudioManager>() == null, Is.True, "Run in an isolated batch test scene.");
    }
    [TearDown] public void Cleanup()
    {
        if (AudioManager.Instance != null && AudioManager.Instance != previous) Object.DestroyImmediate(AudioManager.Instance.gameObject);
        if (root != null) Object.DestroyImmediate(root);
        if (clip != null) Object.DestroyImmediate(clip);
        SetInstance(previous);
    }
    AudioManager ExistingManager()
    {
        root = new GameObject("Audio lifecycle test");
        root.SetActive(false);
        var audio = root.AddComponent<AudioManager>();
        SetInstance(audio);
        return audio;
    }
    AudioSource Loop(AudioManager audio, string channel)
    {
        var source = root.AddComponent<AudioSource>();
        clip = clip != null ? clip : AudioClip.Create("Lifecycle loop", 64, 1, 44100, false);
        source.clip = clip;
        Get<Dictionary<string, AudioSource>>(audio, "loopSources").Add(channel, source);
        Get<Dictionary<string, string>>(audio, "loopEventIds").Add(channel, "test");
        return source;
    }

    [TestCase("StopLoop")] [TestCase("StopAllLoops")]
    [TestCase("Modulation")] [TestCase("ReleaseSuppression")]
    public void CleanupAfterManagerDestructionDoesNotRecreateIt(string operation)
    {
        Object.DestroyImmediate(ExistingManager().gameObject);
        if (operation == "StopLoop") AudioManager.StopLoop("gone");
        else if (operation == "StopAllLoops") AudioManager.StopAllLoops();
        else if (operation == "Modulation") Assert.That(AudioManager.SetLoopModulation("gone"), Is.False);
        else AudioManager.SetWorldSfxSuppressed(this, false);
        Assert.That(AudioManager.Instance == null, Is.True, "Cleanup must not resurrect a destroyed manager.");
        Assert.That(Object.FindFirstObjectByType<AudioManager>(), Is.Null);
    }

    [Test] public void StopLoopKeepsOtherChannelsAndCanBeRepeated()
    {
        var audio = ExistingManager(); var first = Loop(audio, "first"); var second = Loop(audio, "second");
        AudioManager.StopLoop("first"); AudioManager.StopLoop("first");
        Assert.That(first.clip, Is.Null); Assert.That(second.clip, Is.SameAs(clip));
        Assert.That(Get<Dictionary<string, string>>(audio, "loopEventIds").ContainsKey("first"), Is.False);
        AudioManager.StopAllLoops();
        Assert.That(second.clip, Is.Null); Assert.That(Get<Dictionary<string, string>>(audio, "loopEventIds"), Is.Empty);
        Assert.That(AudioManager.Instance, Is.SameAs(audio));
    }

    [Test] public void ReleasingSuppressionPreservesOtherOwners()
    {
        var audio = ExistingManager(); object first = new object(), second = new object();
        AudioManager.SetWorldSfxSuppressed(first, true); AudioManager.SetWorldSfxSuppressed(second, true);
        AudioManager.SetWorldSfxSuppressed(first, false); AudioManager.SetWorldSfxSuppressed(first, false);
        Assert.That(Get<HashSet<object>>(audio, "worldSfxSuppressionOwners"), Is.EquivalentTo(new[] { second }));
    }

    [Test] public void SuppressionAcquisitionStillCreatesManagerAndReleaseKeepsIt()
    {
        AudioManager.SetWorldSfxSuppressed(this, true);
        var audio = AudioManager.Instance;
        Assert.That(audio, Is.Not.Null);
        Assert.That(AudioManager.EnsureExists(), Is.SameAs(audio));
        Assert.That(Get<HashSet<object>>(audio, "worldSfxSuppressionOwners"), Does.Contain(this));
        AudioManager.SetWorldSfxSuppressed(this, false);
        Assert.That(AudioManager.Instance, Is.SameAs(audio));
        Assert.That(Get<HashSet<object>>(audio, "worldSfxSuppressionOwners"), Is.Empty);
    }
}
