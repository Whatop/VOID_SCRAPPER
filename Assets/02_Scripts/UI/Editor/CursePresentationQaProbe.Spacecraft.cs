using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Pack 50 scenarios reuse the existing recorder/input/save-isolation adapter.
public static partial class CursePresentationQaProbe
{
    public static void RunPairedTutorial() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/PairedSpacecraftIntegrationQA/", "Native");
    public static void RunSpacecraftFixtures() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/PairedSpacecraftIntegrationQA/", "CraftFixtures");
    public static void RunSpacecraftRemainder() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/PairedSpacecraftIntegrationQA/", "CraftFixtures-Remainder");
    public static void RunSpacecraftSaved()
    {
        DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/PairedSpacecraftIntegrationQA/", "SavedPairs");
        foreach (string suffix in new[] { "", ".bak" })
            File.Copy("Logs/PairedSpacecraftIntegrationQA/Native/probe-save.json", Dir + "probe-save.json" + suffix, true);
    }
    static TraitDefinition SpacecraftCurse => AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
    static void Geometry(string name)
    {
        var visual = player.GetComponent<PlayerVisualStateController>();
        var body = (SpriteRenderer)Get(visual, "baseSpriteRenderer");
        var lines = new List<string> { "player=" + player.transform.position + " rotation=" + body.transform.eulerAngles + " bodyScale=" + body.transform.lossyScale.ToString("F6") + " bodyCanvasNative=" + (Vector3.Scale(body.sprite.bounds.size, body.transform.lossyScale) * 32).ToString("F6") };
        foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("FirePoint") || t.name.Contains("Exhaust")))
        {
            var p = body.transform.InverseTransformPoint(t.position);
            lines.Add(t.name + " local=" + t.localPosition.ToString("F6") + " body32=" + new Vector2(16 + 32 * p.x, 16 - 32 * p.y).ToString("F6"));
        }
        foreach (var c in player.GetComponentsInChildren<Collider2D>(true)) lines.Add(c.GetType().Name + " " + c.name + " " + EditorJsonUtility.ToJson(c));
        foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Part_")))
        {
            var r = t.GetComponent<SpriteRenderer>();
            lines.Add(t.name + " local=" + t.localPosition.ToString("F6") + " scale=" + t.lossyScale.ToString("F6") + " sprite=" + (r != null ? AssetDatabase.GetAssetPath(r.sprite) : "none"));
        }
        var particles = (ParticleSystem)Get(visual, "curseStatusParticles");
        lines.Add("curseParticleCount=" + (particles != null ? particles.particleCount : 0) + " boundDerivedBaseRadiusNative=" + (((Vector2)body.bounds.extents).magnitude + .125f) * 32);
        File.WriteAllLines(Dir + name + "-geometry.txt", lines);
    }
    static void CheckBody(string expected)
    {
        var visual = player.GetComponent<PlayerVisualStateController>();
        var pair = CursePresentation.Palette.craftPairs.Single(p => p.id == expected);
        var body = (SpriteRenderer)Get(visual, "baseSpriteRenderer");
        Require(visual.CanonicalBodySprite == pair.canonical, "canonical identity " + expected);
        Require(body.sprite == CursePresentation.ResolveBody(pair.canonical), "paired body " + expected);
        foreach (string field in new[] { "weaponAccentRenderer", "curseEdgeRenderer", "curseAfterimageRenderer" })
            Require(((SpriteRenderer)Get(visual, field)).sprite == body.sprite, "copy follows current body " + field);
        Require(!((SpriteRenderer)Get(visual, "curseEdgeRenderer")).enabled, "legacy outline suppressed");
    }
    static IEnumerable<float> SpacecraftFixtures()
    {
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("ASSISTED PACK 50 FIXTURES: isolated reset, selected ship/weapon and direct production Expedition entry; authoritative Curse grants/resets and labelled forced lethal damage. Firing/movement use virtual normal inputs. No combat-win, naturally-reached campaign or human-feel acceptance claim. No equipment injection, health floor or disabled enemy attacks.");
        int caseIndex = 0;
        foreach (string shipId in new[] { "muchingun_ship", "shotgun_ship", "sniper_ship" })
        foreach (WeaponTreeType weapon in new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper })
        {
            if (Dir.Contains("Remainder") && caseIndex < 7) { caseIndex++; continue; }
            StopInput();
            Require(GameBootstrap.Instance.TryResetProgress(), "isolated reset");
            RunManager.Instance.StartNewRun(weapon, ExpeditionDepth.Normal, shipId);
            SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Scene("Expedition")) yield return d;
            H("Ready"); foreach (var d in Dialogue()) yield return d;
            Output(480, 270); yield return .6f;
            string identity = weapon == WeaponTreeType.MachineGun || shipId == "muchingun_ship" ? "MachineGun" : shipId == "shotgun_ship" ? "Shotgun" : "Sniper";
            string prefix = shipId + "-" + weapon;
            label = prefix;
            var loadout = PermanentProgress.Instance.CreateSaveData();
            File.WriteAllText(Dir + prefix + "-loadout.json", JsonUtility.ToJson(loadout, true));
            Note("PRODUCTION ENTRY " + prefix + " hp=" + player.CurrentHp + " floor=" + player.MinimumHealthFloor);
            CheckBody(identity); Geometry(prefix + "-smooth"); Capture(prefix + "-smooth");
            H("BeginRecording", prefix);
            foreach (bool cursed in new[] { false, true })
            {
                if (cursed)
                {
                    StopInput(); yield return .5f;
                    Capture(prefix + "-before-grant"); Geometry(prefix + "-before-grant");
                    var flash = player.GetComponent<SpriteHitFlash2D>(); flash.Play();
                    Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(SpacecraftCurse), "fixture acquisition during active hit flash");
                    var body = (SpriteRenderer)Get(player.GetComponent<PlayerVisualStateController>(), "baseSpriteRenderer");
                    var overlay = body.GetComponentsInChildren<SpriteRenderer>().First(r => r.name.EndsWith("_HitFlashOverlay"));
                    Require(overlay.sprite == body.sprite && overlay.enabled, "active flash switches immediately without restart");
                    CheckBody(identity); Geometry(prefix + "-after-grant"); Capture(prefix + "-after-grant");
                    yield return .4f;
                    Capture(prefix + "-pixel");
                }
                int directions = shipId == "muchingun_ship" && weapon == WeaponTreeType.MachineGun || shipId == "shotgun_ship" && weapon == WeaponTreeType.Shotgun || shipId == "sniper_ship" && weapon == WeaponTreeType.Sniper ? 8 : 2;
                for (int direction = 0; direction < directions; direction++)
                {
                    Require(!player.IsDead, "fixture player alive before firing stroke");
                    float angle = direction * Mathf.PI / 4; var move = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    walking = true; SetMove(move); desiredAim = camera.WorldToScreenPoint(player.transform.position + (Vector3)move * 4);
                    desiredFire = true; desiredDash = direction == 1; yield return .65f;
                    desiredFire = desiredDash = false; Keys(); yield return .2f;
                }
                StopInput(); yield return .4f;
            }
            H("EndRecording");
            if (caseIndex == 0)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PairedSpacecraftAuthoring.Enemy);
                var enemy = PoolManager.Instance.Get(prefab, player.transform.position + Vector3.right * 2, Quaternion.identity);
                var body = enemy.GetComponent<SpriteRenderer>(); var pair = CursePresentation.Palette.craftPairs.Single(p => p.id == "EnemyBasic");
                Require(body.sprite == pair.pixel, "pooled enemy enters pixel style");
                H("BeginRecording", "enemy-pool-arrival-switch");
                EnemyArrivalSpawnUtility.BeginArrival(enemy, player.transform.position + Vector3.right * 2, player.transform, true, player.transform.position);
                yield return 1; Capture("enemy-pixel-arrival");
                PoolManager.Instance.Release(enemy); PermanentProgress.Instance.ResetProgress();
                var reused = PoolManager.Instance.Get(prefab, player.transform.position + Vector3.left * 2, Quaternion.identity);
                Require(reused == enemy, "same pooled Enemy_Basic instance reused");
                Require(body.sprite == pair.smooth, "pooled enemy restores smooth style");
                EnemyArrivalSpawnUtility.BeginArrival(reused, player.transform.position + Vector3.left * 2, player.transform, true, player.transform.position);
                yield return 1; Capture("enemy-smooth-arrival"); yield return .7f;
                PoolManager.Instance.Release(reused); H("EndRecording");
                Output(1920, 1080); yield return .5f; H("BeginRecording", "actual-output-1920"); Capture("actual-output-smooth"); yield return 1;
                PermanentProgress.Instance.TryAcquirePersistentStoryTrait(SpacecraftCurse); yield return .5f; Capture("actual-output-pixel"); yield return 1; H("EndRecording");
                Output(480, 270); yield return .5f;
            }
            // Six distinct craft/style deaths on the existing production health -> breakup path.
            bool death = caseIndex == 0 || caseIndex == 3 || caseIndex == 4 || caseIndex == 5 || caseIndex == 7 || caseIndex == 8;
            if (death)
            {
                bool pixelDeath = caseIndex == 3 || caseIndex == 5 || caseIndex == 8;
                if (!pixelDeath) PermanentProgress.Instance.ResetProgress();
                yield return .4f; Geometry(prefix + "-death-rest"); Capture(prefix + "-death-rest");
                var parts = (Rigidbody2D[])Get(player.GetComponent<ShipDeathBreakup>(), "parts");
                H("BeginRecording", prefix + "-death"); Note("FORCED LETHAL DAMAGE FIXTURE " + identity + " pixel=" + pixelDeath);
                foreach (var d in Until(() => !player.IsInvincible, "normal damage eligibility", 10)) yield return d;
                player.TakeDamage(99999); Require(player.IsDead, "production death initiated");
                yield return .08f; H("Capture", prefix + "-breakup");
                Require(parts.All(p => p != null && p.transform.parent == null && p.simulated), "four existing rigidbody slots detached and simulated");
                yield return 3; Note("death cleanup before scene exit survivingParts=" + parts.Count(p => p != null) + " timeScale=" + Time.timeScale);
                var result = Object.FindFirstObjectByType<RunResultPanelUI>();
                Require(result != null, "death result panel available");
                foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(result, "continueButton"))) yield return d;
                foreach (var d in Scene("Settlement")) yield return d;
                Require(parts.All(p => p == null), "death fragments cleaned by normal result continuation");
                H("Capture", prefix + "-death-settlement");
                H("EndRecording");
            }
            StopInput(); SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
            Require(Object.FindObjectsByType<ShipDeathBreakup>(FindObjectsSortMode.None).Length == 0, "player/breakup scene teardown");
            caseIndex++;
        }
        Require(PermanentProgress.Instance.HasPersistentStoryTrait(SpacecraftCurse), "cursed progress retained for re-entry");
        SceneFlowManager.Instance.LoadTutorial(); foreach (var d in Scene("Tutorial")) yield return d; H("Ready");
        foreach (var d in Dialogue()) yield return d;
        H("BeginRecording", "saved-cursed-tutorial-entry"); CheckBody("MachineGun"); Geometry("saved-cursed-tutorial"); Capture("saved-cursed-tutorial"); yield return 2; H("EndRecording");
        StopInput(); InputSystem.onBeforeUpdate -= FeedScan;
        SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
        Note("COMPLETE paired spacecraft assisted fixtures; human feel and full campaign remain separate.");
    }
    static IEnumerable<float> SpacecraftSaved()
    {
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("SAVED-STATE FIXTURE: fresh process loads a COPY of this pass's normally earned Tutorial save. Direct Tutorial re-entry, then authoritative isolated reset/reload; no user save writes or equipment grants.");
        Require(CursePresentation.TryGetState(out bool cursed) && cursed, "earned Curse loaded in Boot before player exists");
        Capture("earned-save-boot");
        var saved = PermanentProgress.Instance.CreateSaveData();
        SceneFlowManager.Instance.LoadTutorial(); foreach (var d in Scene("Tutorial")) yield return d; H("Ready");
        foreach (var d in Dialogue()) yield return d;
        Output(480, 270); yield return .5f;
        H("BeginRecording", "saved-reset-reload");
        CheckBody("MachineGun"); Geometry("tutorial-saved-pixel"); Capture("tutorial-saved-pixel"); yield return 1;
        var enemy = PoolManager.Instance.Get(AssetDatabase.LoadAssetAtPath<GameObject>(PairedSpacecraftAuthoring.Enemy), player.transform.position + Vector3.right * 2, Quaternion.identity);
        var enemyBody = enemy.GetComponent<SpriteRenderer>();
        Require(Vector3.Distance(enemyBody.transform.lossyScale, new Vector3(.6f, .6f, 1)) < .0001f, "runtime Basic body retains authored scale .6");
        Note("Basic runtime scale=" + enemyBody.transform.lossyScale + " sprite=" + enemyBody.sprite.name);
        EnemyArrivalSpawnUtility.BeginArrival(enemy, player.transform.position + Vector3.right * 2, player.transform, true, player.transform.position);
        yield return .82f;
        Note("ARRIVAL transition fixture: historical ghosts retain their birth sprite for the existing .22s lifetime; new snapshots must use the current body.");
        Require(GameBootstrap.Instance.TryResetProgress(), "isolated reset while body is live");
        yield return .08f;
        var ghosts = Object.FindObjectsByType<SpriteAfterimageGhost>(FindObjectsSortMode.None).Where(g => g.name == "EnemyArrivalAfterimage").ToArray();
        var ghostBodies = ghosts.SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>()).Where(r => r.name == enemyBody.name + "_Ghost").ToArray();
        Require(ghostBodies.Any(r => r.sprite == enemyBody.sprite), "active arrival produces a new resolved-body ghost after style switch");
        foreach (var r in ghostBodies) Require(Vector3.Distance(r.transform.lossyScale, enemyBody.transform.lossyScale) < .0001f, "arrival ghost copies effective body scale");
        CheckBody("MachineGun"); Geometry("tutorial-reset-smooth"); Capture("tutorial-reset-smooth"); yield return 1;
        Require(ghosts.All(g => g == null), "historical arrival ghosts expire normally");
        PoolManager.Instance.Release(enemy);
        PermanentProgress.Instance.LoadFromSave(saved);
        CheckBody("MachineGun"); Geometry("tutorial-reloaded-pixel"); Capture("tutorial-reloaded-pixel"); yield return 1;
        H("EndRecording");
        StopInput(); InputSystem.onBeforeUpdate -= FeedScan;
        SceneFlowManager.Instance.LoadBoot(); foreach (var d in Scene("Boot")) yield return d;
        Note("COMPLETE saved-state load/reset/re-entry fixture; no campaign completion claim.");
    }
}
