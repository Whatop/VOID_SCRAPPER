using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Object = UnityEngine.Object;

// Carrier-only scenario. Save isolation, input, recording and teardown stay in the existing runner.
public static class SalvageCarrierQaProbe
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
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static Camera View => (Camera)Q("camera");
    static RaiderSalvageCarrierBossController boss;
    static EnemyHealth health;
    static BossDummyController deathOwner;
    static Transform sourceRoot;
    static CoreObject core;
    static string label, previousStage;
    static float start, stageStart, nextSample, nextDecision;
    static int serial, phaseCycle, shots;
    static bool sampling;
    static Vector2 committedTarget;
    static readonly HashSet<string> captured = new HashSet<string>();
    static readonly List<string> telemetry = new List<string>();
    static void Keys(params Key[] keys) => Call("Keys", (object)keys);
    static void Move(Vector2 direction) { if (direction.sqrMagnitude < .025f) Keys(); else Call("SetMove", direction); }

    public static void Run()
    {
        string group = "Baseline"; var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-carrierQaGroup") group = args[i + 1];
        DefenseOverseerQaProbe.RunScenario(typeof(SalvageCarrierQaProbe), "Logs/SalvageCarrierQA/", group);
    }
    public static string State() => boss != null ? boss.Stage + "-overload" + boss.IsPhase2 + "-cycle" + boss.Cycle + "-cargo" + boss.Cargo : "none";
    public static IEnumerable<float> Check()
    {
        telemetry.Add("case,realtime,time,stage,cycle,overload,escalations,playerHp,bossHp,playerX,playerY,bossX,bossY,cargo,liveSalvage,destroyedSalvage,discharges,bossShots,pullX,pullY,pullVisible,playerDash,control,invincible,floor,aimX,aimY,moveX,moveY,shots,charge,ortho,screenX,screenY,operationVisible,wallet,pickups,laneX,laneY,intakeX,intakeY,hullMinX,hullMinY,hullMaxX,hullMaxY");
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        bool fixtures = Group.StartsWith("Interrupt");
        if (Group.StartsWith("Sniper")) serial = 2; // Recheck the same seed as the failed third attempt.
        var weapons = fixtures ? new[] { WeaponTreeType.MachineGun, WeaponTreeType.MachineGun, WeaponTreeType.MachineGun, WeaponTreeType.MachineGun }
            : Group.StartsWith("Sniper") ? new[] { WeaponTreeType.Sniper }
            : Group.StartsWith("Death") || Group.StartsWith("Edges") ? new[] { WeaponTreeType.MachineGun }
            : new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper };
        foreach (var tree in weapons)
        {
            label = "Carrier-" + tree + "-" + (++serial); captured.Clear(); sampling = false;
            previousStage = ""; shots = phaseCycle = 0; nextSample = nextDecision = 0;
            Set("caseLabel", label); Set("kind", "Carrier"); Set("weaponTree", tree); Set("hitCount", 0); Set("furthest", "");
            Set("autoFire", false); Set("inCombat", false); Set("observing", false); Set("walking", false); Keys();
            PermanentProgress.Instance.LoadFromSave(JsonUtility.FromJson<SaveData>(File.ReadAllText("Logs/SectorAdministrator/fresh-save.json")));
            PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator); PermanentProgress.Instance.TryAuthorizeAnalyzedRegion();
            PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SalvageDevourer);
            if (tree == WeaponTreeType.Sniper)
            {
                Note("SETUP Sniper requires two analyzed parts; allowing the existing Settlement analysis dialogue to complete after seeded B defeat; no direct C authorization call");
                Call("BeginRecording", label + "-analysis-setup");
                SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
                foreach (var d in Steps("Dialogue")) yield return d;
                Capture(label + "-analysis-completed"); yield return .15f; Call("EndRecording");
            }
            var ship = AssetDatabase.FindAssets("t:ShipDefinition").Select(id => AssetDatabase.LoadAssetAtPath<ShipDefinition>(AssetDatabase.GUIDToAssetPath(id))).Single(s => s.DefaultWeaponTree == tree);
            Require(Object.FindFirstObjectByType<SettlementController>().IsShipUnlocked(ship), "matching ship is available under production unlock rules");
            UnityEngine.Random.InitState(61002 + serial);
            RunManager.Instance.StartNewRun(tree, ExpeditionDepth.DeepZone1, ship.ShipId); SceneFlowManager.Instance.LoadExpedition();
            foreach (var d in Steps("Scene", "Expedition")) yield return d;
            Call("Ready"); foreach (var d in Steps("Dialogue")) yield return d;
            core = Object.FindFirstObjectByType<CoreObject>(); Require(core != null, "generated production Core");
            var tracking = Object.FindFirstObjectByType<CoreTrackingSignalController>();
            // Isolated encounter setup only: skip exploration signals without damaging wrecks or granting their rewards.
            if (tracking != null && !tracking.IsCoreRevealed) tracking.GetType().GetMethod("RevealCore", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tracking, null);
            Note("SETUP " + label + " isolated B revisit; A cleared/B authorized and B cleared; analyzedParts=" + PermanentProgress.Instance.AnalyzedEquipmentComponentCount + " C authorized=" + PermanentProgress.Instance.IsDepthUnlocked(ExpeditionDepth.DeepZone2) + "; Core signal reveal only; ship=" + RunManager.Instance.CurrentRun.SelectedShipId + " HP=" + Player.CurrentHp + "/" + Player.MaxHp + " armor=" + Player.GetComponent<PlayerArmor>().CurrentArmor + " weapon=" + tree + " no equipment/health/combat mutation; one precombat relocation");
            File.WriteAllText(Dir + label + "-run.json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
            Call("BeginRecording", label); Call("SetupMove", core.transform.position + Vector3.down * .6f);
            yield return .3f; Capture(label + "-core");
            foreach (var d in Steps("PressInteract")) yield return d;
            foreach (var d in Steps("Until", (Func<bool>)(() => (boss = Object.FindFirstObjectByType<RaiderSalvageCarrierBossController>()) != null), "production repeat Carrier spawned", 80f)) yield return d;
            health = boss.GetComponent<EnemyHealth>(); Set("boss", boss); Set("bossHealth", health);
            deathOwner = boss.GetComponent<BossDummyController>(); sourceRoot = boss.transform;
            Capture(label + "-intro");
            foreach (var d in Steps("Until", (Func<bool>)(() => boss.IsCombatActive), "normal intro handoff", 80f)) yield return d;
            Require(Player.GetComponent<PlayerWeaponController>().CurrentWeaponTree == tree, "requested production weapon equipped");
            start = Time.time; Set("fightStart", start); Set("startHp", Player.CurrentHp); Set("inCombat", true); Set("observing", true); Set("autoFire", true);
            Player.Damaged += Damaged; Player.GetComponent<PlayerWeaponController>().CurrentWeapon.Fired += Fired; sampling = true;
            Note("START " + label + " gameTime=" + start + " playerHP=" + Player.CurrentHp + " bossHP=" + health.CurrentHp + " floor=" + Player.MinimumHealthFloor + " policy=state-aware normal WASD/aim/fire/Dash; observe first collection then deny second; no boss fire until cycle3 in each phase");
            if (fixtures)
            {
                if (serial == 4) foreach (var d in PickupIsolation()) yield return d;
                var stage = serial == 1 ? RaiderSalvageCarrierBossController.CarrierStage.Collection : serial == 2 ? RaiderSalvageCarrierBossController.CarrierStage.Discharge : serial == 3 ? RaiderSalvageCarrierBossController.CarrierStage.OverloadTransition : RaiderSalvageCarrierBossController.CarrierStage.CargoReady;
                foreach (var d in Steps("Until", (Func<bool>)(() => boss.Stage == stage && (serial != 1 || boss.PullVelocity.sqrMagnitude > .1f)), "fixture interruption at " + stage, 160f)) yield return d;
                Capture(label + "-before-interrupt"); yield return .025f;
                var salvageBefore = ((CarrierCombatSalvage[])Get(boss, "salvage")).Where(s => s != null).ToArray();
                var viewsBefore = ((PhaseCombatVfx[])Get(boss, "views")).Where(v => v != null).ToArray();
                float hp = health.CurrentHp; StopInput(); boss.gameObject.SetActive(false); core.gameObject.SetActive(false); yield return 1.2f;
                Cleanup("fixture " + stage); Require(!health.IsDead && health.CurrentHp == hp && !RunManager.Instance.CurrentRun.BossDefeated, "interruption cannot grant victory");
                Require(salvageBefore.All(s => s.Owner == null && s.IsDead && !s.gameObject.activeSelf), "released salvage resets owner/health");
                Require(viewsBefore.All(v => !v.IsVisible && !v.gameObject.activeSelf), "released views inactive");
                Require(!Object.FindObjectsByType<RewardCapsule>(FindObjectsSortMode.None).Any(c => c.PayloadType == RewardCapsulePayloadType.BossReward), "interruption cannot spawn boss reward");
                Capture(label + "-after-interrupt"); Note("FIXTURE disabled boss and Core encounter owner at " + stage + "; no health write, no victory/reward");
                SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
                Require(GameStateManager.Instance.CurrentState == GameState.Settlement && boss == null && core == null, "fixture scene unload retires encounter roots and BossBattle state");
                Require(!Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None).Any(x => x.IsBossEncounterIsolated), "fixture scene unload retires ambient isolation");
                Note("FIXTURE scene unload passed after " + stage + "; Settlement state, encounter roots and ambient isolation released; direct scene load is fixture assistance");
                Call("EndRecording"); continue;
            }
            double deadline = EditorApplication.timeSinceStartup + 300;
            while (!Player.IsDead && health != null && !health.IsDead && EditorApplication.timeSinceStartup < deadline) yield return .05f;
            string outcome = Player.IsDead ? "death" : health == null || health.IsDead ? "victory" : "timeout";
            ((List<string>)Q("results")).Add(label + ",Carrier," + tree + "," + outcome + "," + (Time.time - start).ToString("F3") + "," + Q("startHp") + "," + Player.CurrentHp + "," + Q("hitCount") + "," + (health != null ? health.CurrentHp : 0) + "," + State());
            Note("RESULT " + ((List<string>)Q("results")).Last()); StopInput(); Capture(label + "-" + outcome); yield return 2;
            if (outcome == "victory")
            {
                yield return 6; Cleanup(outcome);
                Require(!(bool)Get(deathOwner, "recoveredStoryPart") && (int)Get(deathOwner, "grantedRegion2CoreAmount") == 0, "repeat does not grant first-clear story/Core reward");
                Note("REWARD actual repeat clear; story part=false guaranteed region2 core=0; portal present=" + (Object.FindFirstObjectByType<WormholePortal>() != null));
                File.WriteAllText(Dir + label + "-post-victory-run.json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
                foreach (var d in RewardFlow()) yield return d;
            }
            else if (outcome == "death")
            {
                Cleanup(outcome); yield return 4; Capture(label + "-death-result");
                foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(Object.FindFirstObjectByType<RunResultPanelUI>(), "continueButton"))) yield return d;
            }
            else { Note("TIMEOUT retained; QA scene-load teardown is not return acceptance"); SceneFlowManager.Instance.LoadSettlement(); }
            foreach (var d in Steps("Scene", "Settlement")) yield return d;
            foreach (var d in Steps("Dialogue")) yield return d;
            Capture(label + "-settlement"); yield return .15f; Call("EndRecording");
            Note("FLOW Settlement reached after " + outcome);
        }
    }
    static IEnumerable<float> RewardFlow()
    {
        var capsule = Object.FindObjectsByType<RewardCapsule>(FindObjectsSortMode.None).Single(c => c.PayloadType == RewardCapsulePayloadType.BossReward);
        foreach (var d in Steps("Until", (Func<bool>)(() => capsule.CanInteract(Player.gameObject)), "capsule landed", 25f)) yield return d;
        foreach (var d in Steps("WalkTo", capsule.transform)) yield return d; foreach (var d in Steps("PressInteract")) yield return d;
        var choices = Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();
        foreach (var d in Steps("Until", (Func<bool>)(() => choices.IsShowing && (bool)Get(choices, "entranceReady")), "reward entrance ready", 20f)) yield return d;
        yield return 1; Capture(label + "-reward-choice");
        var cards = (RunTraitChoiceButtonUI[])Get(choices, "choiceButtons");
        RunTraitChoiceButtonUI readable = null;
        for (int i = 0; i < cards.Length; i++)
        {
            var text = cards[i].GetComponentsInChildren<TextMeshProUGUI>(); foreach (var t in text) t.ForceMeshUpdate();
            bool overflow = text.Any(t => t.isTextOverflowing);
            Note("REWARD CARD " + i + " overflow=" + overflow + " text=" + string.Join(" / ", text.Select(t => t.text.Replace('\n', '|'))));
            if (!overflow && readable == null && ((UnityEngine.UI.Button)Get(cards[i], "button")).IsInteractable()) readable = cards[i];
        }
        Require(readable != null, "P1 reward choice blocker: every available card overflows; no forced selection permitted");
        yield return 2;
        Note("FLOW selecting visible non-overflowing card index=" + Array.IndexOf(cards, readable));
        foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(readable, "button"))) yield return d;
        foreach (var d in Steps("Until", (Func<bool>)(() => !choices.IsShowing), "reward selected", 10f)) yield return d;
        foreach (var d in Steps("Until", (Func<bool>)(() => Object.FindFirstObjectByType<ReturnBeacon>() != null), "Return Beacon", 20f)) yield return d;
        var beacon = Object.FindFirstObjectByType<ReturnBeacon>();
        Note("EXIT after reward: deeper portal=" + (Object.FindFirstObjectByType<WormholePortal>() != null));
        foreach (var d in Steps("Until", (Func<bool>)(() => beacon.PresentationReady), "Beacon reveal", 20f)) yield return d;
        foreach (var d in Steps("WalkTo", beacon.transform)) yield return d; foreach (var d in Steps("PressInteract")) yield return d; yield return .3f;
        var ui = Object.FindFirstObjectByType<ReturnChoiceUI>();
        for (int i = 0; i < 5 && !ui.IsOpen; i++) { yield return .5f; foreach (var d in Steps("PressInteract")) yield return d; }
        Require(ui.IsOpen, "safe return confirmation"); Capture(label + "-beacon-confirm"); yield return .4f;
        foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(ui, "yesButton"))) yield return d; yield return 6;
        Capture(label + "-safe-result"); Note("FLOW actual safe return result reached");
        foreach (var d in Steps("ClickUi", (UnityEngine.UI.Button)Get(Object.FindFirstObjectByType<RunResultPanelUI>(), "continueButton"))) yield return d;
    }
    static void Damaged(float hp, float max) => Call("Damage", hp, max);
    static IEnumerable<float> PickupIsolation()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => boss.Stage == RaiderSalvageCarrierBossController.CarrierStage.PullWarning), "pickup fixture warning", 50f)) yield return d;
        Vector2 intake = ((Transform)Get(boss, "intake")).position, lane = (Vector2)Get(boss, "laneDirection");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup.prefab");
        var pickups = new List<RewardPickup>(); var positions = new List<Vector3>();
        foreach (var currency in new[] { CurrencyType.ScrapParts, CurrencyType.CoreShards, CurrencyType.StabilizedAlloy, CurrencyType.Credits })
        {
            var item = PoolManager.Instance.Get(prefab, intake + lane * (1.4f + pickups.Count), Quaternion.identity).GetComponent<RewardPickup>();
            // Fixture-only production-owned pickup protection isolates Carrier effects from normal player attraction.
            item.InitializeOwnedCurrency(currency, 7, Vector2.zero, 30); pickups.Add(item); positions.Add(item.transform.position);
        }
        string wallet = JsonUtility.ToJson(RunManager.Instance.CurrentRun.Wallet); Capture(label + "-real-pickups-before");
        foreach (var d in Steps("Until", (Func<bool>)(() => boss.Stage == RaiderSalvageCarrierBossController.CarrierStage.CargoReady), "collection completed with real pickups in lane", 15f)) yield return d;
        for (int i = 0; i < pickups.Count; i++) Require(pickups[i].IsAvailable && pickups[i].Amount == 7 && Vector3.Distance(pickups[i].transform.position, positions[i]) < .01f, "Carrier leaves actual pickup position/amount/lifetime intact");
        Require(JsonUtility.ToJson(RunManager.Instance.CurrentRun.Wallet) == wallet, "real wallet and carried resources unchanged during collection");
        Capture(label + "-real-pickups-after"); Note("PICKUP FIXTURE passed: four real production currency pickups within pull lane remained active/unchanged, wallet/cargo unchanged; own player attraction blocked by production pickup protection for 30s");
        foreach (var item in pickups) PoolManager.Instance.Release(item.gameObject);
    }
    static void Fired(PlayerWeaponBase weapon, float value) { shots++; }
    static void StopInput()
    {
        sampling = false; Set("autoFire", false); Set("observing", false); Set("inCombat", false);
        Keys(); Set("desiredFire", false); Set("desiredDash", false); Player.Damaged -= Damaged;
        Player.GetComponent<PlayerWeaponController>().CurrentWeapon.Fired -= Fired;
        File.WriteAllLines(Dir + "carrier.csv", telemetry);
    }
    public static void DriveCombat()
    {
        if (DialogueManager.isConversationActive) { Keys(); Set("desiredFire", false); Set("desiredDash", false); return; }
        if (Time.time < nextDecision) return; nextDecision = Time.time + .1f;
        var tree = (WeaponTreeType)Q("weaponTree"); float age = Time.time - start;
        Vector2 p = Player.transform.position, b = boss.transform.position;
        if (boss.IsPhase2 && phaseCycle == 0) phaseCycle = boss.Cycle;
        int localCycle = boss.Cycle - (boss.IsPhase2 ? phaseCycle : 0);
        bool deny = localCycle == 2;
        bool observe = localCycle < 3;
        var scrap = ((CarrierCombatSalvage[])Get(boss, "salvage")).Where(x => x != null).OrderBy(x => Vector2.Distance(p, x.transform.position)).FirstOrDefault();
        Vector2 aim = deny && scrap != null ? (Vector2)scrap.transform.position : b;
        Set("desiredAim", (Vector2)View.WorldToScreenPoint(aim));
        var stage = boss.Stage;
        if (Group.StartsWith("Death")) { Keys(); Set("desiredFire", false); Set("desiredDash", false); return; }
        float radius = tree == WeaponTreeType.Shotgun ? 2.25f : 3.1f;
        Vector2 radial = p - b; if (radial.sqrMagnitude < .01f) radial = Vector2.down;
        Vector2 direction = new Vector2(-radial.y, radial.x).normalized + radial.normalized * (radius - radial.magnitude);
        Vector2 lane = (Vector2)Get(boss, "laneDirection"); Vector2 origin = ((Transform)Get(boss, "intake")).position;
        if (observe && localCycle <= 1 && (stage == RaiderSalvageCarrierBossController.CarrierStage.PullWarning || stage == RaiderSalvageCarrierBossController.CarrierStage.Collection))
        {
            Vector2 target = origin + lane * 2.6f;
            if (stage == RaiderSalvageCarrierBossController.CarrierStage.PullWarning || Time.time - stageStart < .55f) direction = target - p;
            else
            {
                Vector2 side = new Vector2(-lane.y, lane.x);
                if (Vector2.Dot((Vector2)boss.ArenaBounds.center - origin, side) < 0) side = -side;
                direction = Vector2.Dot(p - origin, side) < 1.7f ? side : Vector2.zero;
            }
        }
        if (Group.StartsWith("Edges") && boss.Cycle < 3)
        {
            if (boss.Cycle == 1 && (stage == RaiderSalvageCarrierBossController.CarrierStage.PullWarning || stage == RaiderSalvageCarrierBossController.CarrierStage.Collection))
                direction = origin + lane * .8f - p;
            else if (boss.Cycle == 2)
            {
                var bounds = boss.ArenaBounds; Vector2 target = new Vector2(bounds.center.x, bounds.min.y + .9f);
                direction = target - p;
            }
        }
        var arena = boss.ArenaBounds;
        if (p.x < arena.min.x + .7f && direction.x < 0) direction.x = 1;
        if (p.x > arena.max.x - .7f && direction.x > 0) direction.x = -1;
        if (p.y < arena.min.y + .7f && direction.y < 0) direction.y = 1;
        if (p.y > arena.max.y - .7f && direction.y > 0) direction.y = -1;
        Move(direction);
        bool cadence = tree == WeaponTreeType.MachineGun || (tree == WeaponTreeType.Shotgun ? age % .85f < .2f : age % 1.85f < 1.25f);
        Set("desiredFire", cadence && (!observe || (deny && scrap != null)));
        Vector2 dashEnd = p + direction.normalized * (Player.GetComponent<PlayerDash>().DashDistance + .5f);
        bool dashRoom = direction.sqrMagnitude > .025f && dashEnd.x > arena.min.x + .8f && dashEnd.x < arena.max.x - .8f && dashEnd.y > arena.min.y + .8f && dashEnd.y < arena.max.y - .8f;
        Set("desiredDash", !Group.StartsWith("Edges") && dashRoom && boss.IsPullActive && Time.time - stageStart > .6f && Time.time - stageStart < .82f);
    }
    public static void SampleCombat()
    {
        // Check physical devices even during setup/reward UI; never retry a cancelled run.
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        {
            Keys(); Set("autoFire", false); Set("desiredFire", false); Set("desiredDash", false);
            Note("USER CANCELLED via physical Escape; automated input stopped; no retry");
            throw new OperationCanceledException("User cancelled Carrier QA with Escape");
        }
        if (!sampling || boss == null || health == null || Time.time < nextSample) return; nextSample = Time.time + .04f;
        string stage = boss.Stage.ToString();
        if (previousStage != stage)
        {
            Note("STATE " + label + " t=" + (Time.time - start).ToString("F3") + " " + State() + " previousDuration=" + (Time.time - stageStart).ToString("F3") + " hp=" + health.CurrentHp + " destroyed=" + boss.DestroyedSalvage + " discharges=" + boss.Discharges);
            stageStart = Time.time; previousStage = stage;
            if (stage == "DischargeWarning") committedTarget = boss.CommittedTarget;
        }
        var pc = Player.GetComponent<PlayerController2D>(); pc.TryGetAimWorldPosition(out var aim);
        var wc = Player.GetComponent<PlayerWeaponController>(); var screen = View.WorldToScreenPoint(Player.transform.position);
        Vector2 p = Player.transform.position, b = boss.transform.position, lane = (Vector2)Get(boss, "laneDirection"), intake = ((Transform)Get(boss, "intake")).position;
        var operation = Object.FindFirstObjectByType<ExpeditionOperationController>();
        var summary = operation != null ? Get(operation, "runOperationLabel") as TextMeshProUGUI : null;
        var views = (PhaseCombatVfx[])Get(boss, "views"); bool visible = views[0] != null && views[0].IsVisible;
        var hull = ((SpriteRenderer)Get(boss, "bodyRenderer")).bounds;
        var hullMin = View.WorldToScreenPoint(hull.min); var hullMax = View.WorldToScreenPoint(hull.max);
        string wallet = JsonUtility.ToJson(RunManager.Instance.CurrentRun.Wallet).Replace('"', '\'').Replace(',', ';');
        telemetry.Add(string.Join(",", label, Time.realtimeSinceStartup, Time.time-start, stage, boss.Cycle, boss.IsPhase2, boss.EscalationCount, Player.CurrentHp, health.CurrentHp, p.x,p.y,b.x,b.y,boss.Cargo,boss.LiveSalvageCount,boss.DestroyedSalvage,boss.Discharges,boss.ShotsFired,boss.PullVelocity.x,boss.PullVelocity.y,visible,Player.GetComponent<PlayerDash>().IsDashing,pc.ControlEnabled,Player.IsInvincible,Player.MinimumHealthFloor,aim.x,aim.y,pc.MoveInput.x,pc.MoveInput.y,shots,wc.CurrentWeapon.ChargeRatio,View.orthographicSize,screen.x,screen.y,summary!=null&&summary.gameObject.activeInHierarchy,wallet,Object.FindObjectsByType<RewardPickup>(FindObjectsSortMode.None).Length,lane.x,lane.y,intake.x,intake.y,hullMin.x,hullMin.y,hullMax.x,hullMax.y));
        Require(Player.MinimumHealthFloor == 0, "no test health floor"); Require(boss.EscalationCount <= 1, "single overload transition");
        if (boss.IsCombatActive) Require(summary == null || !summary.gameObject.activeInHierarchy, "operation summary yields to Carrier HP");
        if (stage == "Discharge") Require(boss.CommittedTarget == committedTarget, "discharge cannot retarget during fire");
        if (stage != "Collection") Require(boss.PullVelocity == Vector2.zero, "no pull outside collection");
        Set("furthest", State());
        string capture = label + "-overload" + boss.IsPhase2 + "-" + stage;
        if (Time.time - stageStart > .12f && captured.Add(capture)) Capture(capture);
        if (boss.PullVelocity.sqrMagnitude > .1f && captured.Add(label + "-active-force")) Capture(label + "-active-force");
        if (boss.IsPullActive && Player.GetComponent<PlayerDash>().IsDashing && captured.Add(label + "-pull-dash")) Capture(label + "-pull-dash");
        if (boss.DestroyedSalvage > 0 && captured.Add(label + "-denial")) Capture(label + "-denial");
        if (telemetry.Count % 100 == 0) File.WriteAllLines(Dir + "carrier.csv", telemetry);
    }
    static void Cleanup(string reason)
    {
        Require(RaiderSalvageCarrierBossController.ActiveEncounter == null, "active Carrier released: " + reason);
        Require(boss.LiveSalvageCount == 0 && !boss.IsPullActive && boss.PullVelocity == Vector2.zero, "salvage/force released: " + reason);
        Require(!((System.Collections.IDictionary)Get(Player.GetComponent<PlayerController2D>(), "ownedPushVelocities")).Contains(boss), "player force ownership released");
        Require(!Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Any(x => ReferenceEquals(x.SourceRoot, sourceRoot)), "source projectiles released");
        Require(!Object.FindObjectsByType<CarrierCombatSalvage>(FindObjectsSortMode.None).Any(x => x.Owner == boss), "pooled salvage released");
        Require(!Object.FindObjectsByType<PhaseCombatVfx>(FindObjectsSortMode.None).Any(x => x.IsVisible), "VFX released");
        Require(!Object.FindObjectsByType<MeteorObstacle>(FindObjectsSortMode.None).Any(x => x.IsSectorEncounterPaused), "meteor isolation restored");
        var camera = Object.FindFirstObjectByType<GungeonStyleCamera2D>();
        Require(!ReferenceEquals(Get(camera, "gameplayFramingOwner"), boss), "camera profile released");
        var hud = Object.FindFirstObjectByType<ExpeditionHUD>(); Require(!hud.IsRegionBossPresentationActive, "HUD scope released");
        if (!reason.StartsWith("fixture"))
            Require(!Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None).Any(x => x.IsBossEncounterIsolated), "ambient isolation released");
        else Note("FIXTURE owner disable leaves GameState=" + GameStateManager.Instance.CurrentState + "; ambient isolation belongs to that state until scene exit");
        var intro = core.GetComponent<CoreBossIntroSequence>();
        Require(((System.Collections.ICollection)Get(intro, "spawnedWallObjects")).Count == 0 && ((System.Collections.ICollection)Get(intro, "spawnedRaiderCarriers")).Count == 0, "containment/deployment objects removed");
        var pc = Player.GetComponent<PlayerController2D>();
        Require(!pc.HasTemporaryWorldBoundsConstraint(intro) && !pc.HasTemporaryWorldBoundsConstraint(boss), "movement containment owners released");
        Require(!camera.IsCinematicFocusOwnedBy(intro) && !camera.IsCinematicFocusOwnedBy(boss), "cinematic focus released");
        var background = Object.FindFirstObjectByType<SpaceBackgroundGenerator2D>();
        foreach (string layer in new[] { "Far", "Nebula", "Detail" })
        {
            var renderer = Get(background, "dynamicLite" + layer + "Renderer") as SpriteRenderer;
            if (renderer != null) Require(Mathf.Abs(renderer.color.a - ((Color)Get(background, "dynamicLite" + layer + "BaseColor")).a) < .02f, "background restored: " + layer);
        }
        Note("CLEANUP " + reason + " passed; walls=" + ((System.Collections.ICollection)Get(intro, "spawnedWallObjects")).Count + " carriers=" + ((System.Collections.ICollection)Get(intro, "spawnedRaiderCarriers")).Count);
    }
}
