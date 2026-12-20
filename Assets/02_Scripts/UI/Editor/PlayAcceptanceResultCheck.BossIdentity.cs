using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class PlayAcceptanceResultCheck
{
    static bool SectorIdentity => SessionState.GetBool(Key + ".SectorIdentity", false);
    public static void RunSectorIdentity()
    {
        SessionState.SetBool(Key + ".SectorIdentity", true);
        RunSecondaryUi();
    }

    static IEnumerable<float> CheckSectorIdentity()
    {
        Note("NO INPUT: isolated save, generated Region A Core development entry, precombat positioning, disabled ambient actors/player controls, invulnerability and scripted boss/shield damage. Presentation coverage only; no difficulty, natural progression or human acceptance.");
        foreach (var d in Until(() => SceneFlowManager.Instance != null && PermanentProgress.Instance != null, "Boot")) yield return d;
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition();
        foreach (var d in Scene("Expedition")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        ReadyPlayer();
        player.GetComponent<PlayerController2D>().enabled = false;
        player.GetComponent<PlayerWeaponController>().enabled = false;
        player.GetComponent<PlayerDash>().enabled = false;
        foreach (var actor in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) actor.gameObject.SetActive(false);
        var core = Object.FindFirstObjectByType<CoreObject>();
        Require(core != null, "Generated Region A Core");
        Move(core.transform.position + Vector3.down * 2);
        yield return .3f;
        var intro = core.GetComponent<CoreBossIntroSequence>();
        var recorder = new GameObject("Sector identity QA recorder").AddComponent<DefenseOverseerQaRecorder>();
        recorder.Begin(Dir + "Video/intro");
        Require(core.TryStartBossEncounterForDevelopment(out string reason), "Core development entry: " + reason);
        BossPatternController sector = null;
        SectorBossShieldPresentation shield = null;
        var captured = new HashSet<string>();
        double end = EditorApplication.timeSinceStartup + 40;
        void Shot(string name)
        {
            if (captured.Add(name)) Capture(name);
        }
        do
        {
            if (EditorApplication.timeSinceStartup > end) throw new Exception("Sector intro timed out");
            Shot("intro-" + Get<object>(intro, "currentPhase"));
            if (intro.SpawnedBoss != null)
            {
                sector = intro.SpawnedBoss.GetComponent<BossPatternController>();
                shield = Get<SectorBossShieldPresentation>(sector, "sectorShield");
                if (shield.IsProtectedVisualVisible) Shot("intro-protected");
                if (shield.IsReleaseVisible) Shot("intro-shield-release");
                var hull = Get<SpriteRenderer>(intro, "materializingBody");
                if (hull != null && hull.color.a > .2f && hull.color.a < .9f) Shot("intro-materialize");
            }
            yield return .01f;
        } while (sector == null || !Get<bool>(sector, "initialized") || intro.IsPlaying);
        Capture("intro-combat-ready"); yield return .3f;
        recorder.End();
        Require(!shield.IsProtectedVisualVisible && !shield.IsReleaseVisible, "Intro shield clears before combat");
        Require(!Get<bool>(sector, "sectorIntroProtected"), "Intro protection authority releases");
        var health = sector.GetComponent<EnemyHealth>();
        Note("Scripted nonlethal threshold damage: maxHP=" + health.MaxHp);
        health.TakeDamage(health.MaxHp * .55f);
        foreach (var d in Until(() => sector.SectorTransitionRunning, "Existing scheduler starts pending transition", 60)) yield return d;
        recorder.Begin(Dir + "Video/transition");
        float started = Time.time;
        end = EditorApplication.timeSinceStartup + 15;
        while (sector.SectorTransitionRunning)
        {
            if (EditorApplication.timeSinceStartup > end) throw new Exception("Sector transition timed out");
            string state = "transition-" + sector.SectorTransitionState;
            if (!captured.Contains(state)) Note(state + " elapsed=" + (Time.time - started).ToString("F3") + " relays=" + sector.SectorRelayCount + " purple=" + sector.SectorPurpleRelayCount);
            Shot(state);
            RequireNoSectorTransitionDamage(sector);
            yield return .01f;
        }
        Capture("transition-complete");
        Require(sector.SectorRelayCount == 6 && sector.SectorPurpleRelayCount == 6 && sector.SectorEmpowered, "Six purple relays and empowered identity");
        Require(sector.SectorTransitionCount == 1, "Exactly one transition");
        Require(!shield.IsProtectedVisualVisible, "Protection shell clears; finite SH absorption remains");
        Require(Get<bool>(sector, "phase2ShieldDamageEnabled"), "Finite absorption damage enabled after release");
        foreach (var d in Until(() => sector.SectorSpokeCount == 6 && sector.CurrentSectorStage == BossPatternController.SectorStage.Warning, "First six-spoke full warning", 10)) yield return d;
        Capture("first-purple-warning");
        foreach (var d in Until(() => sector.CurrentSectorStage == BossPatternController.SectorStage.Partition, "First purple active rotation", 10)) yield return d;
        Capture("first-purple-active"); yield return .15f;
        float hp = health.CurrentHp;
        health.TakeDamage(3f, sector.transform.position + Vector3.down, Vector2.up);
        yield return .03f; Capture("absorption-hit"); yield return .2f;
        Require(health.CurrentHp == hp, "Absorption hit leaves body HP unchanged");
        health.TakeDamage(health.MaxHp, sector.transform.position + Vector3.down, Vector2.up);
        yield return .04f; Capture("absorption-break"); yield return .4f;
        Require(health.CurrentHp == hp && Get<bool>(sector, "phase2"), "Shield break enters true phase two without body damage");
        Require(!shield.IsProtectedVisualVisible && !shield.IsReleaseVisible && !shield.IsHitVisible, "Transient shield effects expire");
        recorder.End(); Object.Destroy(recorder.gameObject);
        Call(sector, "CancelCombat");
        Require(!shield.IsProtectedVisualVisible && !shield.IsReleaseVisible && !shield.IsHitVisible, "Cancellation clears shield effects");
        SceneFlowManager.Instance.LoadSettlement();
        foreach (var d in Scene("Settlement")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        Capture("settlement-cleanup"); yield return .2f;
        Note("Native presentation sequence and normal scene teardown finished; no boss victory or reward acceptance.");
    }

    static void RequireNoSectorTransitionDamage(BossPatternController sector)
    {
        var lanes = Get<SectorPartitionLane[]>(sector, "sectorLanes");
        if (lanes.Any(l => l != null && l.IsDamaging)) throw new Exception("Damaging spoke during transition");
    }

    static bool BossIdentity => SessionState.GetBool(Key + ".BossIdentity", false);
    public static void RunBossIdentity()
    {
        SessionState.SetBool(Key + ".BossIdentity", true);
        RunSecondaryUi();
    }

    static IEnumerable<float> CheckBossIdentity()
    {
        Note("NO INPUT: production prefab presentation only; disabled combat/controllers/colliders, direct PlayRoutine, isolated save. No boss defeat, reward or campaign acceptance is claimed.");
        foreach (var d in Until(() => SceneFlowManager.Instance != null && PermanentProgress.Instance != null, "Boot")) yield return d;
        RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun);
        SceneFlowManager.Instance.LoadExpedition();
        foreach (var d in Scene("Expedition")) yield return d;
        foreach (var d in Dialogue()) yield return d;
        player = Object.FindFirstObjectByType<PlayerHealth>();
        var movement = player.GetComponent<PlayerController2D>();
        movement.enabled = false;
        var weapon = player.GetComponent<PlayerWeaponController>(); weapon.enabled = false;
        player.GetComponent<PlayerDash>().enabled = false;
        // Clear the generated actors for the staged presentation comparison, not a gameplay run.
        foreach (var actor in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) actor.gameObject.SetActive(false);
        foreach (var actor in Object.FindObjectsByType<HarvestObjectHealth>(FindObjectsSortMode.None)) actor.gameObject.SetActive(false);
        foreach (var actor in Object.FindObjectsByType<MeteorObstacle>(FindObjectsSortMode.None)) actor.gameObject.SetActive(false);
        var focus = player.transform.position + Vector3.up * 1.5f;
        player.transform.position = focus + Vector3.down * 2.5f;
        var hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        var hudOwner = new object(); hud?.SetRegionBossPresentation(hudOwner, true);
        string[] names = { "Boss", "PF_Boss_SalvageDevourer_FrigateTriad", "PF_Boss_PhaseGatekeeper", "PF_Boss_RaiderCommander", "PF_Boss_RaiderSalvageCarrier", "PF_Boss_RaiderSniperCommander", "PF_Boss_NullDispatcher" };
        for (int index = 0; index < names.Length; index++)
        {
            if (Environment.GetCommandLineArgs().Contains("-identityPhaseOnly") && index != 2) continue;
            var staging = new GameObject("Boss identity QA staging"); staging.SetActive(false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Enemy/" + names[index] + ".prefab");
            var root = Object.Instantiate(prefab, staging.transform);
            var death = root.GetComponent<BossDeathPresentation>();
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = behaviour == death;
            foreach (var animator in root.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var collider in root.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
            foreach (var body in root.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
            var hull = (SpriteRenderer)new SerializedObject(death).FindProperty("bodyRenderer").objectReferenceValue;
            Require(hull != null && hull.sprite != null, names[index] + " saved hull binding");
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = renderer == hull;
            root.transform.position = focus - hull.transform.position;
            staging.SetActive(true); hull.gameObject.SetActive(true); hull.enabled = true;
            var phase = root.GetComponent<PhaseGatekeeperBossController>();
            if (phase != null)
            {
                Call(phase, "RestoreRevealedPresentation");
                hull.sprite = (Sprite)new SerializedObject(phase).FindProperty("lensExposedSprite").objectReferenceValue;
                Note("Phase fixture uses authored revealed color and exposed lens; prefab default is cloaked.");
            }
            GungeonStyleCamera2D.Instance.TryBeginOwnedCinematicFocusBlend(hudOwner, focus, 0f, null, out _);
            yield return .35f;
            string label = index + "-" + names[index];
            var recorder = new GameObject("Boss identity QA recorder").AddComponent<DefenseOverseerQaRecorder>();
            recorder.Begin(Dir + "Video/" + label);
            Capture(label + "-before"); yield return .2f;
            float started = Time.realtimeSinceStartup;
            death.StartCoroutine(death.PlayRoutine(focus));
            yield return .22f; Capture(label + "-destabilize");
            yield return .40f; Capture(label + "-breakup");
            yield return .35f; Capture(label + "-separated");
            foreach (var d in Until(() => Get<bool>(death, "completed"), label + " presentation complete", 5)) yield return d;
            Require(!Get<bool>(death, "presentationLocksHeld"), label + " releases player/camera ownership");
            Note(label + " elapsed=" + (Time.realtimeSinceStartup - started).ToString("F3") + " RequiredBossLifetime=" + death.RequiredBossLifetime);
            yield return .7f;
            Require(!Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.name.StartsWith("Boss Fragment ")), label + " fragments expire");
            recorder.End(); Object.Destroy(recorder.gameObject);
            if (Environment.GetCommandLineArgs().Contains("-identityInterruptions") && index == 2)
            {
                foreach (float delay in new[] { .2f, .65f })
                {
                    death.enabled = false; death.enabled = true;
                    death.StartCoroutine(death.PlayRoutine(focus)); yield return delay;
                    root.SetActive(false);
                    Require(!Get<bool>(death, "presentationLocksHeld"), "Phase disable at " + delay + " releases presentation locks");
                    yield return 1.6f;
                    Require(!Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r => r.name.StartsWith("Boss Fragment ")), "Phase interrupted fragments expire at " + delay);
                    root.SetActive(true); yield return .1f;
                }
            }
            Object.Destroy(staging); yield return .1f;
        }
        hud?.SetRegionBossPresentation(hudOwner, false);
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(hudOwner, true);
        Require(!RunManager.Instance.CurrentRun.BossDefeated, "Visual-only fixture never marks a boss defeated");
        Note("Native 480x270 staged prefab sequences finished; original UI/camera rendering and real-time recorder. Natural encounters and subjective review remain unverified.");
    }
}
