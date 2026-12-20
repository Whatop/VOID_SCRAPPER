using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Encounter adapter only. The existing QA runner owns isolated saves, virtual input,
// unmodified Game View recording, dialogue advance, pointer interaction and teardown.
public static class PhaseGatekeeperQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string name) => Harness.GetField(name, Static).GetValue(null);
    static void Set(string name, object value) => Harness.GetField(name, Static).SetValue(null, value);
    static object Call(string name, params object[] values) => Harness.GetMethod(name, Static).Invoke(null, values);
    static IEnumerable<float> Steps(string name, params object[] values) => (IEnumerable<float>)Call(name, values);
    static object Get(object owner, string name) => Call("Get", owner, name);
    static void Note(string text) => Call("Note", text);
    static void Require(bool condition, string text) { if (!condition) throw new Exception(text); }
    static void Capture(string name) => Call("Capture", name);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static string Group => SessionState.GetString("DefenseOverseerQA.Group", "Baseline");
    static bool EdgePass => Group.StartsWith("Edges") || (Group.StartsWith("Final") && (WeaponTreeType)Q("weaponTree") == WeaponTreeType.MachineGun);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static Camera View => (Camera)Q("camera");
    static PhaseGatekeeperBossController boss;
    static EnemyHealth health;
    static string label, previousStage;
    static float stageStart, start, nextSample, nextDecision, exposureStart, exposureHp;
    static Vector2 dodgeDirection;
    static Vector2 committedTarget, committedEnd;
    static int previousAttack, beamId, serial;
    static int shots, acceptedHits;
    static object lifetime, hitHistory;
    static bool sampling, transferred;
    static readonly HashSet<string> captured = new HashSet<string>();
    static readonly List<string> telemetry = new List<string>();
    static readonly List<string> windows = new List<string>();
    static void Keys(params Key[] keys) => Call("Keys", (object)keys);
    static void Move(Vector2 direction) { if (direction.sqrMagnitude < .025f) Keys(); else Call("SetMove", direction); }

    public static void Run()
    {
        string group = "Baseline"; var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-phaseQaGroup") group = args[i + 1];
        DefenseOverseerQaProbe.RunScenario(typeof(PhaseGatekeeperQaProbe), "Logs/PhaseGatekeeperQA/", group);
    }
    public static string State() => boss != null ? boss.CurrentRouteStage + "-lens" + boss.LensEscalated + "-attack" + boss.RouteAttackCount : "none";
    public static IEnumerable<float> Check()
    {
        telemetry.Add("case,realtime,time,stage,attack,exposed,lens,escalations,playerHp,bossHp,playerX,playerY,bossX,bossY,beamId,redirected,damaging,portals,control,invincible,floor,aimX,aimY,moveX,moveY,shots,acceptedHits,charge,weaponLocked,ortho,playerScreenX,playerScreenY");
        windows.Add("case,attack,start,duration,hpBefore,hpAfter,damage");
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        bool fixtures = Group.StartsWith("Interrupt");
        var weapons = fixtures ? new[] { WeaponTreeType.MachineGun, WeaponTreeType.MachineGun, WeaponTreeType.MachineGun }
            : Group.Contains("Shotgun") ? new[] { WeaponTreeType.Shotgun } : Group.StartsWith("Edges") ? new[] { WeaponTreeType.MachineGun } : new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper };
        foreach (var tree in weapons)
        {
            label = "C-" + tree + "-" + (++serial); captured.Clear(); sampling = false;
            previousStage = ""; previousAttack = -1; beamId = shots = acceptedHits = 0; lifetime = hitHistory = null; nextSample = nextDecision = 0;
            Set("caseLabel", label); Set("kind", "C"); Set("weaponTree", tree); Set("hitCount", 0); Set("furthest", "");
            Set("autoFire", false); Set("inCombat", false); Set("observing", false); Set("walking", false); Keys();
            PermanentProgress.Instance.LoadFromSave(JsonUtility.FromJson<SaveData>(File.ReadAllText("Logs/SectorAdministrator/fresh-save.json")));
            PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator); PermanentProgress.Instance.TryAuthorizeAnalyzedRegion();
            PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SalvageDevourer); PermanentProgress.Instance.TryAuthorizeAnalyzedRegion();
            UnityEngine.Random.InitState(61002 + serial);
            RunManager.Instance.StartNewRun(tree, ExpeditionDepth.DeepZone2); SceneFlowManager.Instance.LoadExpedition();
            foreach (var d in Steps("Scene", "Expedition")) yield return d;
            Call("Ready"); foreach (var d in Steps("Dialogue")) yield return d;
            boss = Object.FindFirstObjectByType<ExpeditionMapGenerator>().CurrentRegion3BossEncounter;
            Require(boss != null && boss.UsesPhaseRoutes, "saved production first-clear Region C routing");
            health = boss.GetComponent<EnemyHealth>(); Set("boss", boss); Set("bossHealth", health);
            Require(Player.GetComponent<PlayerWeaponController>().CurrentWeaponTree == tree, "requested production weapon equipped");
            health.Damaged += BossDamaged; Player.GetComponent<PlayerWeaponController>().CurrentWeapon.Fired += Fired;
            Note("SETUP " + label + " isolated first-clear C; A/B authorization seeded; ship=" + RunManager.Instance.CurrentRun.SelectedShipId + " HP=" + Player.CurrentHp + "/" + Player.MaxHp + " armor=" + Player.GetComponent<PlayerArmor>().CurrentArmor + " weapon=" + tree + " no equipment/health/combat mutation; one precombat relocation");
            File.WriteAllText(Dir + label + "-run.json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
            Call("BeginRecording", label);
            Call("SetupMove", (Vector3)(boss.EncounterAnchor + Vector2.down * 2.5f));
            yield return .3f; Capture(label + "-intro");
            foreach (var d in Steps("Until", (Func<bool>)(() => boss.CurrentRouteStage != PhaseGatekeeperBossController.RouteStage.Stopped), "normal proximity intro handoff", 80f)) yield return d;
            start = Time.time; Set("fightStart", start); Set("startHp", Player.CurrentHp); Set("inCombat", true); Set("observing", true); Set("autoFire", true);
            Player.Damaged += Damaged; sampling = true;
            Note("START " + label + " gameTime=" + start + " playerHP=" + Player.CurrentHp + " bossHP=" + health.CurrentHp + " floor=" + Player.MinimumHealthFloor + " policy=" + (Group.StartsWith("Baseline") ? "orbit" : "committed-line response"));
            if (EdgePass) Note("EDGE INPUT first two cycles seek upper-center containment with ordinary WASD, then resume close-range exposure positioning");
            if (fixtures)
            {
                var stage = serial == 1 ? PhaseGatekeeperBossController.RouteStage.Committed : serial == 2 ? PhaseGatekeeperBossController.RouteStage.Entering : PhaseGatekeeperBossController.RouteStage.Redirected;
                foreach (var d in Steps("Until", (Func<bool>)(() => boss.CurrentRouteStage == stage), "fixture interruption at " + stage, 50f)) yield return d;
                Capture(label + "-before-interrupt"); yield return .025f;
                float hp = health.CurrentHp; StopInput(); boss.gameObject.SetActive(false); yield return .2f;
                Cleanup("fixture " + stage); Require(!health.IsDead && health.CurrentHp == hp && !RunManager.Instance.CurrentRun.BossDefeated, "interruption cannot grant victory");
                Require(!Object.FindObjectsByType<RewardCapsule>(FindObjectsSortMode.None).Any(c => c.PayloadType == RewardCapsulePayloadType.BossReward), "interruption cannot spawn boss reward");
                Capture(label + "-after-interrupt"); Note("FIXTURE disabled at " + stage + "; no health write, no victory/reward");
                yield return 1.2f; CheckBackground(); Capture(label + "-restored-exploration");
                SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
                Call("EndRecording"); continue;
            }
            double deadline = EditorApplication.timeSinceStartup + 300;
            while (!Player.IsDead && health != null && !health.IsDead && EditorApplication.timeSinceStartup < deadline) yield return .05f;
            string outcome = Player.IsDead ? "death" : health == null || health.IsDead ? "victory" : "timeout";
            ((List<string>)Q("results")).Add(label + ",C," + tree + "," + outcome + "," + (Time.time - start).ToString("F3") + "," + Q("startHp") + "," + Player.CurrentHp + "," + Q("hitCount") + "," + (health != null ? health.CurrentHp : 0) + "," + State());
            Note("RESULT " + ((List<string>)Q("results")).Last()); StopInput(); Capture(label + "-" + outcome);
            yield return 2;
            if (outcome == "victory")
            {
                yield return 6; Cleanup(outcome);
                Require(PermanentProgress.Instance.HasBossStoryPart(BossStoryPart.PhaseNavigationLens), "authoritative navigation lens reward");
                Note("REWARD actual Phase Navigation Lens registered; portal present=" + (Object.FindFirstObjectByType<WormholePortal>() != null));
                File.WriteAllText(Dir + label + "-post-victory-run.json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
                foreach (var d in Steps("RewardFlow", false)) yield return d;
            }
            else if (outcome == "death")
            {
                Cleanup(outcome); yield return 4; Capture(label + "-death-result");
                foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(Object.FindFirstObjectByType<RunResultPanelUI>(), "continueButton"))) yield return d;
            }
            else { Note("TIMEOUT retained for diagnosis; QA teardown only, no victory claimed"); SceneFlowManager.Instance.LoadSettlement(); }
            foreach (var d in Steps("Scene", "Settlement")) yield return d;
            foreach (var d in Steps("Dialogue")) yield return d;
            Capture(label + "-settlement"); yield return .15f; Call("EndRecording");
            Note("FLOW actual Settlement reached; permanent progress remains in isolated QA save only");
        }
    }
    static void Damaged(float hp, float max) => Call("Damage", hp, max);
    static void Fired(PlayerWeaponBase weapon, float value) { shots++; }
    static void BossDamaged(EnemyHealth damaged)
    {
        acceptedHits++;
        Require(boss.IsExposed && !boss.RejectsIncomingDamage, "damage is accepted only during exposure");
    }
    static void StopInput()
    {
        sampling = false; Set("autoFire", false); Set("observing", false); Set("inCombat", false);
        Keys(); Set("desiredFire", false); Set("desiredDash", false); Player.Damaged -= Damaged;
        if (health != null) health.Damaged -= BossDamaged;
        Player.GetComponent<PlayerWeaponController>().CurrentWeapon.Fired -= Fired;
        File.WriteAllLines(Dir + "routes.csv", telemetry); File.WriteAllLines(Dir + "exposure.csv", windows);
    }
    public static void DriveCombat()
    {
        if (DialogueManager.isConversationActive) { Keys(); Set("desiredFire", false); Set("desiredDash", false); return; }
        Set("desiredAim", (Vector2)View.WorldToScreenPoint(boss.transform.position));
        if (Time.time < nextDecision) return; nextDecision = Time.time + .12f;
        var tree = (WeaponTreeType)Q("weaponTree"); float age = Time.time - start;
        Vector2 p = Player.transform.position, b = boss.transform.position;
        if (Group.StartsWith("Baseline"))
        {
            float radius = tree == WeaponTreeType.Shotgun ? 2.2f : 3.2f;
            Vector2 radial = p - b; if (radial.sqrMagnitude < .01f) radial = Vector2.down;
            Vector2 tangent = new Vector2(-radial.y, radial.x).normalized;
            Move(tangent + radial.normalized * (radius - radial.magnitude));
            Set("desiredFire", tree == WeaponTreeType.MachineGun || (tree == WeaponTreeType.Shotgun ? age % .9f < .2f : age % 2f < 1.25f));
            Set("desiredDash", age % 3.4f < .15f); return;
        }
        var stage = boss.CurrentRouteStage; bool firing = stage == PhaseGatekeeperBossController.RouteStage.Committed || stage == PhaseGatekeeperBossController.RouteStage.PrecisionFire || stage == PhaseGatekeeperBossController.RouteStage.Entering || stage == PhaseGatekeeperBossController.RouteStage.Redirected;
        if (firing)
        {
            Vector2 origin = boss.PortalPairActive ? boss.RouteExit : (Vector2)Get(boss, "routeOrigin");
            Vector2 ray = (boss.CommittedRouteEnd - origin).normalized;
            float distance = Mathf.Abs((p.x - origin.x) * ray.y - (p.y - origin.y) * ray.x);
            if (distance < 1.05f)
            {
                if (dodgeDirection.sqrMagnitude < .01f)
                {
                    Vector2 normal = new Vector2(-ray.y, ray.x); var bounds = boss.RouteArenaBounds;
                    Vector2 center = bounds.center;
                    dodgeDirection = Vector2.Dot(center - p, normal) >= 0 ? normal : -normal;
                }
                Move(dodgeDirection);
            }
            else Keys();
        }
        else if (stage == PhaseGatekeeperBossController.RouteStage.Acquiring || stage == PhaseGatekeeperBossController.RouteStage.PortalWarning)
        { Keys(); dodgeDirection = Vector2.zero; }
        else
        {
            Vector2 target = b + Vector2.down * (tree == WeaponTreeType.Shotgun ? 1.9f : 2.8f);
            var bounds = boss.RouteArenaBounds;
            if (EdgePass && boss.RouteAttackCount < 6) target = new Vector2(bounds.center.x, bounds.max.y - .5f);
            target.x = Mathf.Clamp(target.x, bounds.min.x + .7f, bounds.max.x - .7f);
            target.y = Mathf.Clamp(target.y, bounds.min.y + .5f, bounds.max.y - .5f);
            Move(Vector2.Distance(target, p) > .28f ? target - p : Vector2.zero);
        }
        float exposureAge = Time.time - exposureStart;
        Set("desiredFire", boss.IsExposed && (tree == WeaponTreeType.MachineGun || (tree == WeaponTreeType.Shotgun ? exposureAge % .85f < .16f : exposureAge % 1.85f < 1.25f)));
        Set("desiredDash", false);
    }
    public static void SampleCombat()
    {
        if (!sampling || boss == null || health == null || Time.time < nextSample) return;
        nextSample = Time.time + .025f;
        string stage = boss.CurrentRouteStage.ToString();
        if (previousStage != stage)
        {
            if (previousStage == "Exposed") windows.Add(label + "," + boss.RouteAttackCount + "," + (exposureStart - start) + "," + (Time.time - exposureStart) + "," + exposureHp + "," + health.CurrentHp + "," + (exposureHp - health.CurrentHp));
            stageStart = Time.time; previousStage = stage;
            if (stage == "Exposed") { exposureStart = Time.time; exposureHp = health.CurrentHp; }
            if (stage == "Committed") { committedTarget = boss.CommittedRouteTarget; committedEnd = boss.CommittedRouteEnd; }
            Note("STATE " + label + " t=" + (Time.time - start).ToString("F3") + " " + State() + " hp=" + health.CurrentHp);
        }
        Set("furthest", State());
        var beam = boss.RouteBeam; var pc = Player.GetComponent<PlayerController2D>(); pc.TryGetAimWorldPosition(out var aim);
        var wc = Player.GetComponent<PlayerWeaponController>(); var screen = View.WorldToScreenPoint(Player.transform.position);
        Vector2 p = Player.transform.position, b = boss.transform.position;
        telemetry.Add(string.Join(",", label, Time.realtimeSinceStartup, Time.time - start, stage, boss.RouteAttackCount, boss.IsExposed, boss.LensEscalated, boss.LensEscalationCount, Player.CurrentHp, health.CurrentHp, p.x, p.y, b.x, b.y, beam != null ? beam.GetInstanceID() : 0, beam != null && beam.HasRedirected, beam != null && beam.IsDamaging, boss.PortalEndpointCount, pc.ControlEnabled, Player.IsInvincible, Player.MinimumHealthFloor, aim.x, aim.y, pc.MoveInput.x, pc.MoveInput.y, shots, acceptedHits, wc.CurrentWeapon.ChargeRatio, wc.ExternalInputLocked, View.orthographicSize, screen.x, screen.y));
        var operation = Object.FindFirstObjectByType<ExpeditionOperationController>();
        var operationLabel = operation != null ? Get(operation, "runOperationLabel") as TMPro.TextMeshProUGUI : null;
        if (boss.CurrentRouteStage != PhaseGatekeeperBossController.RouteStage.Stopped) Require(operationLabel == null || !operationLabel.gameObject.activeInHierarchy, "operation summary cannot overlap boss HP");
        Require(Player.MinimumHealthFloor == 0, "no health floor");
        Require(boss.LensEscalationCount <= 1 && boss.PortalEndpointCount <= 2, "one lens transition and one portal pair");
        if (stage == "Committed" || stage == "Entering" || stage == "Redirected" || stage == "PrecisionFire")
            Require(boss.CommittedRouteTarget == committedTarget && boss.CommittedRouteEnd == committedEnd, "committed aim cannot follow later input");
        if (stage == "Committed")
        {
            var lines = (LineRenderer[])Get(boss, "telegraphLines");
            Require(lines[0].enabled && lines[1].enabled == boss.PortalPairActive, "both portal routes warn before damage");
        }
        foreach (var view in Object.FindObjectsByType<PhaseCombatVfx>(FindObjectsSortMode.None))
            Require(view.GetComponentsInChildren<Collider2D>(true).Length == 0, "portal and transfer views remain passive");
        Require(Object.FindObjectsByType<BossLaserHazard>(FindObjectsSortMode.None).Count(x => x.IsDamaging && x.RuntimeOwner == boss.transform) <= 1, "single damage owner");
        if (previousAttack != boss.RouteAttackCount) { previousAttack = boss.RouteAttackCount; beamId = 0; transferred = false; }
        if (beam != null && beam.IsDamaging)
        {
            if (beamId == 0) { beamId = beam.GetInstanceID(); lifetime = Get(beam, "lifetimeRoutine"); hitHistory = Get(beam, "lastDamageTimes"); }
            Require(beamId == beam.GetInstanceID() && ReferenceEquals(lifetime, Get(beam, "lifetimeRoutine")) && ReferenceEquals(hitHistory, Get(beam, "lastDamageTimes")), "transfer retains same beam, lifetime and hit history");
            Require(beam.RuntimeOwner == boss.transform && beam.DamageAmount == 4 && beam.DamageCooldown == .5f, "beam ownership and values");
            if (beam.HasRedirected && !transferred) { transferred = true; Note("TRANSFER same beam " + beamId + " attack=" + boss.RouteAttackCount); }
            var line = beam.GetComponent<LineRenderer>(); var box = beam.GetComponent<BoxCollider2D>();
            Vector2 a = line.useWorldSpace ? line.GetPosition(0) : line.transform.TransformPoint(line.GetPosition(0));
            Vector2 z = line.useWorldSpace ? line.GetPosition(1) : line.transform.TransformPoint(line.GetPosition(1));
            Require(Mathf.Abs(Vector2.Distance(a, z) - box.size.x) < .005f && Mathf.Abs(line.startWidth - box.size.y) < .001f, "render and collider size agree");
            Require(Vector2.Distance((a + z) * .5f, box.transform.TransformPoint(box.offset)) < .01f, "render and collider center agree");
            if (beam.HasRedirected) Require(Vector2.Distance(a, boss.RouteExit) < .01f && Vector2.Distance(z, boss.CommittedRouteEnd) < .01f, "redirected render endpoints match committed route");
        }
        string capture = label + "-lens" + boss.LensEscalated + "-" + stage + (EdgePass && boss.RouteAttackCount < 6 ? "-" + boss.RouteAttackCount : "");
        if (Time.time - stageStart > (stage == "Entering" ? .025f : .12f) && captured.Add(capture)) Capture(capture);
    }
    static void Cleanup(string reason)
    {
        Require(PhaseGatekeeperBossController.ActivePhaseEncounter == null, "active owner released: " + reason);
        Require(!Object.FindObjectsByType<BossLaserHazard>(FindObjectsSortMode.None).Any(x => x.IsDamaging), "beam cleanup: " + reason);
        Require(!Object.FindObjectsByType<PhaseCombatVfx>(FindObjectsSortMode.None).Any(x => x.IsVisible), "VFX cleanup: " + reason);
        Require(!Object.FindObjectsByType<MeteorObstacle>(FindObjectsSortMode.None).Any(x => x.IsSectorEncounterPaused), "meteor restore: " + reason);
        var pc = Player.GetComponent<PlayerController2D>();
        Require(boss == null || !pc.HasTemporaryWorldBoundsConstraint(boss), "containment release: " + reason);
        var camera = Object.FindFirstObjectByType<GungeonStyleCamera2D>();
        Require(boss == null || !camera.IsCinematicFocusOwnedBy(boss), "camera owner release: " + reason);
        Require(boss == null || !ReferenceEquals(Get(camera, "gameplayFramingOwner"), boss), "camera profile release: " + reason);
        var hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        Require(!hud.IsRegionBossPresentationActive, "HUD scope release: " + reason);
        Require(!((HashSet<object>)Get(Player.GetComponent<PlayerInteractor>(), "externalInputLocks")).Contains(hud), "HUD interaction lock release: " + reason);
        Require(!Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None).Any(x => x.IsBossEncounterIsolated), "ambient isolation release: " + reason);
        if (!reason.StartsWith("fixture")) CheckBackground();
        Note("CLEANUP " + reason + " passed; playerControl=" + pc.ControlEnabled);
    }
    static void CheckBackground()
    {
        var background = Object.FindFirstObjectByType<SpaceBackgroundGenerator2D>();
        foreach (string layer in new[] { "Far", "Nebula", "Detail" })
        {
            var renderer = Get(background, "dynamicLite" + layer + "Renderer") as SpriteRenderer;
            if (renderer != null) Require(Mathf.Abs(renderer.color.a - ((Color)Get(background, "dynamicLite" + layer + "BaseColor")).a) < .02f, "exploration background opacity restored: " + layer);
        }
        Note("BACKGROUND exploration layers restored");
    }
}
