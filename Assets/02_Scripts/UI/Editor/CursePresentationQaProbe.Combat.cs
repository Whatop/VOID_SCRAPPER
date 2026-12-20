using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Narrow combat presentation scenario on the established save/input/native recorder.
public static partial class CursePresentationQaProbe
{
    static readonly HashSet<string> combatSeen = new HashSet<string>();
    static int combatSamples;
    public static void RunCombatPresentation() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/PreCurseCombatIntegrationQA/", "Native");
    static void AuditCombatFrames()
    {
        if (!CursePresentation.TryGetState(out bool cursed)) return;
        foreach (var binding in Object.FindObjectsByType<CurseCombatSpritePresentation>(FindObjectsSortMode.None))
        {
            var visual = binding.GetComponent<SpriteRenderer>();
            if (!visual.enabled) continue;
            var pairs = (CursePresentationPalette.Pair[])Get(binding, "frames");
            var pair = pairs.FirstOrDefault(p => visual.sprite == p.pixel || visual.sprite == p.smooth);
            if (pair.pixel == null) throw new Exception("Unmapped live combat frame: " + binding.name);
            if (visual.sprite != (cursed ? pair.pixel : pair.smooth)) throw new Exception("Stale live combat frame: " + binding.name);
            combatSeen.Add(pair.id.Split(':')[0] + (cursed ? ":pixel" : ":smooth")); combatSamples++;
        }
    }
    static IEnumerable<float> CombatPresentation()
    {
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("ASSISTED COMBAT PRESENTATION: isolated fresh Tutorial, Dash checkpoint, existing weapon EquipWeapon, virtual movement/aim/fire/dash, explicit Curse grant/reset, and separately labelled pooled-effect fixtures. No user save, new invulnerability, balance changes or natural-campaign acceptance.");
        foreach (var d in FreshTutorial(WeaponTreeType.MachineGun, "muchingun_ship")) yield return d;
        Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
        foreach (var d in Dialogue()) yield return d;
        Output(480, 270); yield return .4f;
        var weapons = player.GetComponent<PlayerWeaponController>();
        foreach (bool cursed in new[] { false, true })
        {
            if (cursed) PermanentProgress.Instance.TryAcquirePersistentStoryTrait(SpacecraftCurse);
            foreach (WeaponTreeType tree in new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper })
            {
                Require(weapons.EquipWeapon(tree), "existing weapon selection " + tree);
                label = tree + (cursed ? "-pixel" : "-smooth"); H("BeginRecording", label);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4; var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    walking = true; desiredAim = camera.WorldToScreenPoint(player.transform.position + (Vector3)direction * 4);
                    SetMove(i == 0 ? Vector2.up : Vector2.zero);
                    desiredFire = true; desiredDash = i == 1;
                    yield return tree == WeaponTreeType.Sniper ? (i == 0 ? 1.4f : .6f) : tree == WeaponTreeType.MachineGun ? .25f : .08f;
                    desiredFire = desiredDash = false; Keys();
                    if (i == 0) Capture(label + "-shot");
                    yield return tree == WeaponTreeType.Shotgun ? .85f : .16f;
                }
                StopInput(); yield return .25f; H("EndRecording");
            }
        }
        StopInput();
        // Actual pooled prefabs, clocks and expiry; placement is an explicit inspection fixture.
        foreach (var art in PreCurseCombatAuthoring.Read())
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(art.rendererBindings.Single().asset);
            label = art.pairID; H("BeginRecording", label);
            foreach (bool cursed in new[] { false, true })
            {
                if (cursed) PermanentProgress.Instance.TryAcquirePersistentStoryTrait(SpacecraftCurse);
                else PermanentProgress.Instance.ResetProgress();
                var instance = PoolManager.Instance.Get(prefab, player.transform.position + Vector3.right * 2, Quaternion.identity);
                var bullet = instance.GetComponent<Bullet>();
                var muzzle = instance.GetComponent<PooledMuzzleFlash>();
                if (bullet != null) bullet.Initialize(Vector2.up, art.pairID.Contains("Enemy") ? ProjectileOwner.Enemy : ProjectileOwner.Player);
                else if (muzzle != null) muzzle.Play(player.transform, player.gameObject);
                else PoolManager.Instance.ReleaseAfter(instance, art.ownerLifetimeSeconds);
                yield return .025f;
                AuditCombatFrames(); H("Capture", label + (cursed ? "-pixel" : "-smooth"));
                yield return .02f;
                // Keep the same live lease and clock while changing possession.
                if (cursed) PermanentProgress.Instance.ResetProgress();
                else PermanentProgress.Instance.TryAcquirePersistentStoryTrait(SpacecraftCurse);
                AuditCombatFrames(); yield return bullet != null ? 2.2f : .25f;
                Require(!instance.activeInHierarchy, "original lifetime released " + label);
            }
            H("EndRecording");
        }
        Require(combatSeen.Count == 26, "all 13 consumers observed in both styles");
        File.WriteAllLines(Dir + "combat-presentation-summary.txt", new[] { "PASS samples=" + combatSamples, "Consumers/styles=" + combatSeen.Count }.Concat(combatSeen.OrderBy(x => x)));
        StopInput(); InputSystem.onBeforeUpdate -= FeedScan;
        RunManager.Instance.AbandonActiveRunWithoutRewards(); SceneFlowManager.Instance.LoadSettlement();
        foreach (var d in Scene("Settlement")) yield return d;
        yield return .5f;
        Note("COMPLETE scoped combat presentation; normal Settlement teardown before Editor stop.");
    }
}
