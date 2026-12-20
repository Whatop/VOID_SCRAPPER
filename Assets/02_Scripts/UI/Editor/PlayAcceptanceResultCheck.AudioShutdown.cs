using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class PlayAcceptanceResultCheck
{
    static bool AudioShutdown => SessionState.GetBool(Key + ".AudioShutdown", false);
    public static void RunAudioShutdown()
    {
        SessionState.SetBool(Key + ".AudioShutdown", true);
        RunSecondaryUi();
    }

    static IEnumerable<float> CheckAudioShutdown()
    {
        Note("HEADLESS LIFECYCLE: isolated save; direct scene/dialogue APIs, no mouse/keyboard or virtual input. Direct Editor stop from Expedition, not normal campaign acceptance.");
        foreach (var d in Until(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null, "Boot owners")) yield return d;
        yield return 1;
        Require(AudioManager.Instance != null, "Boot lazily creates the audio manager");
        var audio = AudioManager.Instance;
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Scene("Settlement")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        Require(AudioManager.Instance == audio, "Normal scene transition preserves the audio owner");
        var args = Environment.GetCommandLineArgs();
        RunManager.Instance.StartNewRun(args.Contains("-audioSniper") ? WeaponTreeType.Sniper : WeaponTreeType.Shotgun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Scene("Expedition")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        Require(AudioManager.Instance == audio, "Expedition uses the same audio owner");
        var loops = Get<Dictionary<string, AudioSource>>(audio, "loopSources");
        Require(loops.Values.Any(s => s != null && s.clip != null), "Production context bound an audio loop before teardown");
        if (args.Contains("-audioSniper"))
            Require(Object.FindFirstObjectByType<PlayerWeaponController>().CurrentWeapon is SniperWeapon, "Production Sniper cleanup consumer is equipped");
        if (args.Contains("-audioManagerFirst"))
        {
            Note("DESTRUCTION-ORDER FIXTURE: destroy only AudioManager immediately before Editor stop, leaving real consumers to execute their production teardown callbacks.");
            Object.DestroyImmediate(audio.gameObject);
        }
        else Note("DIRECT STOP requested while Expedition and production audio consumers remain active; no pre-stop destruction or return-to-Settlement workaround.");
    }
}
